// ============================================================================
// BalancingUnitLog.cs
// [밸런싱] 유닛 이동 기록 — 경기 중 유닛이 「언제 어느 칸에 있었는지」를 모아 파일로 남긴다.
//
// 왜 필요한가 (2026-12-23):
//   외곽형 맵이 빨리 끝나는 까닭이 「양 팀이 서로 다른 통로로 엇갈려 지나가서」인지 보려면
//   유닛의 자리가 필요하다. 기존 결과 파일에는 유닛 「수」만 있고 「자리」가 없다.
//   계획: Assets/_Project/Docs/_Tasks/2026-12-23/19_10_balancing-outer-map-cause/Plan.md 3절
//
// 켜는 방법: 하네스 인자 -balancingUnitLogSec <초>  (넣지 않으면 꺼짐 — 이 클래스는 만들어지지도 않는다)
//
// 결과: Logs/<실행 이름>-units.jsonl — 한 경기가 한 줄
//   칸 번호 = 행 × 맵 너비(11) + 열, 팀 = "B"(Blue) · "R"(Red), 시각 = 경기 시작 뒤 게임 시간(초)
//   rev        형식 번호(1)
//   matchKey · specLine · mapSeed · sampleSec   어느 판인지(기존 jsonl 과는 matchKey 로 잇는다)
//   castles    [Blue 성 칸, Red 성 칸]
//   units      [번호, 팀, 종류, 힐러 1/0, 처음 본 시각, 처음 본 칸, 생산 알림 1/0]
//   deaths     [시각, 번호, 칸]
//   samples    [시각, [[번호, 칸], ...]] — 살아 있는 유닛만, 번호 순서. 유닛이 없는 시각도 빈 목록으로 적는다
//   rngChanged 기록하는 동안 Unity 난수 상태가 바뀐 횟수(0이어야 정상)
//   error      기록 중 오류. 없으면 null
//
// 🔴 이 클래스가 지키는 약속 — 「재는 도구가 경기를 바꾸면 안 된다」
//   - 게임의 유닛 · 건물 · 격자를 「읽기만」 한다. 값을 쓰거나, 게임 알림을 보내거나, 물체를 만들지 않는다.
//   - 난수를 쓰지 않는다. 정말 그런지는 기록 앞뒤의 난수 상태를 견주어 rngChanged 에 남긴다.
//   - 경기 중에는 메모리에만 모으고, 파일은 경기가 끝난 뒤 한 번만 쓴다.
//   - 기록하다 오류가 나도 경기는 계속한다. 오류는 그 판의 error 에 남긴다.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hexiege.Application;
using Hexiege.Domain;

namespace Hexiege.Tests
{
    /// <summary>한 경기씩 유닛의 자리 · 생산 · 죽음을 모아 -units.jsonl 한 줄로 쓰는 기록기.</summary>
    public sealed class BalancingUnitLog
    {
        /// <summary>파일 형식 번호. 형식을 바꾸면 올린다(분석 스크립트가 이 값을 확인한다).</summary>
        private const int Rev = 1;

        /// <summary>
        /// 허용하는 가장 짧은 기록 간격(초). 8배속에서 한 프레임은 게임 시간 약 0.01초라 0.5초면 넉넉하고,
        /// 이보다 짧으면 파일만 커진다.
        /// </summary>
        public const double MinIntervalSec = 0.5d;

        /// <summary>기록에 한 번이라도 나온 유닛 1기의 정보.</summary>
        private sealed class UnitEntry
        {
            public string Team;        // "B" / "R"
            public string Type;        // 유닛 종류 이름(UnitType)
            public bool IsHealer;      // 힐러면 분석에서 「전투 유닛」에서 뺀다
            public double FirstSeenSec;
            public int FirstTile;
            public bool Produced;      // 생산 알림(OnUnitProduced)을 받았는가
        }

        private readonly double _intervalSec;

        // ── 한 경기 동안 쌓이는 값(Begin 에서 비운다) ──
        /// <summary>유닛 번호 → 정보. 번호 순서로 적으려고 정렬된 사전을 쓴다.</summary>
        private readonly SortedDictionary<int, UnitEntry> _units = new SortedDictionary<int, UnitEntry>();
        /// <summary>deaths · samples 배열의 안쪽 글자. 표본마다 작은 물체를 만들지 않으려고 바로 글자로 모은다.</summary>
        private readonly StringBuilder _deaths = new StringBuilder();
        private readonly StringBuilder _samples = new StringBuilder();
        /// <summary>표본 하나를 번호 순서로 정렬할 때 쓰는 임시 목록(매번 새로 만들지 않고 다시 쓴다).</summary>
        private readonly List<UnitData> _alive = new List<UnitData>();
        private BalancingMatchRecord _record; // 지금 기록 중인 경기. null = 아직 시작하지 않음
        private int _blueCastleTile, _redCastleTile;
        private int _nextSampleIndex;         // 다음에 찍을 표본의 순번(시각 = 순번 × 간격)
        private int _rngChanged;
        private string _error;

        /// <param name="intervalSec">유닛 자리를 적는 간격(게임 시간 초).</param>
        public BalancingUnitLog(double intervalSec)
        {
            _intervalSec = intervalSec;
        }

        // ====================================================================
        // 하네스가 부르는 곳
        // ====================================================================

        /// <summary>경기 시작. 앞 경기의 기록을 비우고 성 자리와 0초 표본을 적는다.</summary>
        public void Begin(BalancingMatchRecord record)
        {
            ResetFor(record);
            Guarded(() =>
            {
                var services = GameServicesLocator.Current;
                HexGrid grid = services.GetGrid();
                foreach (var kvp in services.GetBuildingPlacement().Buildings)
                {
                    BuildingData building = kvp.Value;
                    if (building.Type != BuildingType.Castle) continue;
                    int tile = TileIndex(grid, building.Position);
                    if (building.Team == TeamId.Blue) _blueCastleTile = tile;
                    else if (building.Team == TeamId.Red) _redCastleTile = tile;
                }
                if (_blueCastleTile < 0 || _redCastleTile < 0)
                    throw new InvalidOperationException("성을 찾지 못했다.");
            });
            Tick(0d);
        }

        /// <summary>
        /// 매 프레임 부른다. 적을 시각이 되지 않았으면 아무 일도 하지 않는다.
        /// 기존 60초 표본과 같은 방식이다 — 그 시각을 넘은 첫 프레임에 재고, 시각에는 「정해진 시각」을 적는다.
        /// 하네스가 기존 표본을 찍은 바로 뒤에 부르므로, 간격이 60의 약수(예: 2초)면
        /// 60 · 120 · … 초의 두 기록은 같은 프레임에서 센 값이다(기존 기록과 대조할 수 있다).
        /// </summary>
        /// <param name="elapsedSec">경기 시작 뒤 게임 시간(초).</param>
        public void Tick(double elapsedSec)
        {
            // 느린 프레임이 여러 시각을 한 번에 넘으면 밀린 시각을 모두 적는다(기존 표본과 같은 while).
            // 순번 × 간격으로 구해 0.1초 같은 간격을 여러 번 더할 때 생기는 작은 오차를 피한다.
            while (elapsedSec >= _nextSampleIndex * _intervalSec)
            {
                double t = _nextSampleIndex * _intervalSec;
                _nextSampleIndex++; // 기록이 실패해도 같은 시각을 끝없이 되풀이하지 않게 먼저 올린다
                Guarded(() => TakeSample(t));
            }
        }

        /// <summary>유닛 생산 알림(OnUnitProduced)을 받았을 때.</summary>
        public void OnProduced(UnitData unit, double elapsedSec)
        {
            Guarded(() => Remember(unit, elapsedSec, CurrentGrid()).Produced = true);
        }

        /// <summary>유닛 죽음 알림(OnUnitDied)을 받았을 때. 표본 사이에 태어나 죽은 유닛도 빠지지 않게 목록에도 넣는다.</summary>
        public void OnDied(UnitData unit, double elapsedSec)
        {
            Guarded(() =>
            {
                HexGrid grid = CurrentGrid();
                Remember(unit, elapsedSec, grid);
                if (_deaths.Length > 0) _deaths.Append(',');
                _deaths.Append('[').Append(Num(elapsedSec)).Append(',')
                    .Append(Num(unit.Id)).Append(',')
                    .Append(Num(TileIndex(grid, unit.Position))).Append(']');
            });
        }

        /// <summary>
        /// 한 경기의 기록을 파일 끝에 한 줄로 붙인다. 하네스는 기존 jsonl 줄보다 「먼저」 부른다.
        /// 그래서 중간에 실행이 끊겨도 jsonl 에 있는 판은 이동 기록이 반드시 있다.
        /// 경기를 시작하지도 못하고 오류로 끝난 판은 빈 기록에 error 를 적어 줄 수를 맞춘다.
        /// </summary>
        /// <param name="path">-units.jsonl 파일 경로.</param>
        /// <param name="record">방금 끝난 경기.</param>
        /// <param name="specLine">-balancingSpec 형식의 경기 조건 한 줄.</param>
        public void Write(string path, BalancingMatchRecord record, string specLine)
        {
            if (!ReferenceEquals(_record, record))
            {
                ResetFor(record);
                _error = "경기를 시작하지 못해 이동 기록이 없다.";
            }

            try
            {
                File.AppendAllText(path, ToJson(specLine) + "\n");
            }
            catch (Exception e)
            {
                // 파일을 쓰지 못해도 경기 결과까지 잃지 않도록 실행은 계속한다.
                // 이 판은 -units.jsonl 에 줄이 없어 판정 전 확인(줄 수)에서 드러난다.
                UnityEngine.Debug.LogError("[Balancing] unit log write failed: " + e);
            }
            _record = null;
        }

        // ====================================================================
        // 기록 모으기
        // ====================================================================

        private void ResetFor(BalancingMatchRecord record)
        {
            _record = record;
            _units.Clear();
            _deaths.Clear();
            _samples.Clear();
            _alive.Clear();
            _blueCastleTile = -1;
            _redCastleTile = -1;
            _nextSampleIndex = 0;
            _rngChanged = 0;
            _error = null;
        }

        /// <summary>시각 t 에 살아 있는 모든 유닛의 자리를 번호 순서로 적는다.</summary>
        private void TakeSample(double t)
        {
            var services = GameServicesLocator.Current;
            HexGrid grid = services.GetGrid();

            // 먼저 다 읽어 정렬한 뒤 적는다. 도중에 오류가 나도 반쯤 적힌 표본(깨진 JSON)이 남지 않는다.
            _alive.Clear();
            foreach (var kvp in services.GetUnitSpawn().Units)
                if (kvp.Value.IsAlive) _alive.Add(kvp.Value);
            _alive.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (UnitData unit in _alive) Remember(unit, t, grid);

            if (_samples.Length > 0) _samples.Append(',');
            _samples.Append('[').Append(Num(t)).Append(",[");
            for (int i = 0; i < _alive.Count; i++)
            {
                if (i > 0) _samples.Append(',');
                _samples.Append('[').Append(Num(_alive[i].Id)).Append(',')
                    .Append(Num(TileIndex(grid, _alive[i].Position))).Append(']');
            }
            _samples.Append("]]");
            _alive.Clear(); // 죽은 유닛을 붙잡아 두지 않게 비운다
        }

        /// <summary>처음 보는 유닛이면 목록에 넣고, 그 유닛의 정보를 돌려준다.</summary>
        private UnitEntry Remember(UnitData unit, double elapsedSec, HexGrid grid)
        {
            if (_units.TryGetValue(unit.Id, out UnitEntry entry)) return entry;
            entry = new UnitEntry
            {
                Team = unit.Team == TeamId.Blue ? "B" : unit.Team == TeamId.Red ? "R" : "N",
                Type = unit.Type.ToString(),
                IsHealer = unit.IsHealer,
                FirstSeenSec = elapsedSec,
                FirstTile = TileIndex(grid, unit.Position),
            };
            _units.Add(unit.Id, entry);
            return entry;
        }

        private static HexGrid CurrentGrid()
        {
            return GameServicesLocator.Current.GetGrid();
        }

        /// <summary>
        /// 헥스 좌표(Q, R)를 칸 번호(행 × 너비 + 열)로 바꾼다. 게임이 쓰는 FlatTop 배치의
        /// HexGrid.OffsetToCube(q = 열, r = 행 − (열 − 홀짝)/2)를 거꾸로 푼 것이다.
        /// </summary>
        private static int TileIndex(HexGrid grid, HexCoord coord)
        {
            int col = coord.Q;
            int row = coord.R + (col - (col & 1)) / 2;
            return row * grid.Width + col;
        }

        /// <summary>
        /// 기록 작업을 감싸 두 가지를 보장한다.
        /// ① 오류가 나도 경기를 막지 않는다(그 판의 첫 오류만 error 에 남긴다).
        /// ② 작업 앞뒤의 Unity 난수 상태가 같은지 견준다. 난수 상태는 읽기만 하며, 읽는 것은 난수를 쓰는 것이 아니다.
        /// </summary>
        private void Guarded(Action work)
        {
            UnityEngine.Random.State before = UnityEngine.Random.state;
            try
            {
                work();
            }
            catch (Exception e)
            {
                if (_error == null)
                {
                    _error = e.GetType().Name + ": " + e.Message;
                    UnityEngine.Debug.LogError("[Balancing] unit log error: " + e);
                }
            }
            if (!before.Equals(UnityEngine.Random.state)) _rngChanged++;
        }

        // ====================================================================
        // 글자로 바꾸기
        // ====================================================================

        private string ToJson(string specLine)
        {
            var sb = new StringBuilder(_samples.Length + _deaths.Length + _units.Count * 48 + 512);
            sb.Append("{\"rev\":").Append(Num(Rev));
            sb.Append(",\"matchKey\":\"").Append(Escape(_record.MatchKey));
            sb.Append("\",\"specLine\":\"").Append(Escape(specLine));
            sb.Append("\",\"mapSeed\":").Append(_record.Spec.MapSeed.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"sampleSec\":").Append(Num(_intervalSec));
            sb.Append(",\"castles\":[").Append(Num(_blueCastleTile)).Append(',').Append(Num(_redCastleTile));
            sb.Append("],\"units\":[");
            bool first = true;
            foreach (var kvp in _units)
            {
                UnitEntry u = kvp.Value;
                if (!first) sb.Append(',');
                first = false;
                sb.Append('[').Append(Num(kvp.Key)).Append(",\"").Append(u.Team).Append("\",\"")
                    .Append(Escape(u.Type)).Append("\",").Append(u.IsHealer ? '1' : '0').Append(',')
                    .Append(Num(u.FirstSeenSec)).Append(',').Append(Num(u.FirstTile)).Append(',')
                    .Append(u.Produced ? '1' : '0').Append(']');
            }
            sb.Append("],\"deaths\":[").Append(_deaths);
            sb.Append("],\"samples\":[").Append(_samples);
            sb.Append("],\"rngChanged\":").Append(Num(_rngChanged));
            sb.Append(",\"error\":").Append(_error == null ? "null" : "\"" + Escape(_error) + "\"");
            return sb.Append('}').ToString();
        }

        /// <summary>숫자를 지역 설정과 상관없이 점(.) 소수로 적는다(소수 셋째 자리까지).</summary>
        private static string Num(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>JSON 문자열 안에 넣을 수 있게 특수 문자를 바꾼다. 한 판이 한 줄이어야 하므로 줄바꿈은 빈칸으로 바꾼다.</summary>
        private static string Escape(string text)
        {
            if (text == null) return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == '\\' || c == '"') sb.Append('\\').Append(c);
                else sb.Append(c < ' ' ? ' ' : c);
            }
            return sb.ToString();
        }
    }
}
