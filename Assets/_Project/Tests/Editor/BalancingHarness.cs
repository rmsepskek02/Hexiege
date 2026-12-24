// ============================================================================
// BalancingHarness.cs
// [밸런싱] AI 자동 대전 배치 하네스 — 양쪽 AI 경기 반복 + 지표 수집.
//
// 왜 Editor 폴더인가:
//   게임 코드가 Assembly-CSharp(사전 정의 어셈블리)에 있어 테스트 asmdef에서
//   참조할 수 없다. Assembly-CSharp를 참조하는 Assembly-CSharp-Editor
//   (Editor 폴더)에 두고 배치에서 플레이 모드로 구동한다.
//   (판정 하네스 JudgmentNetworkHarness와 같은 패턴)
//
// 실행:
//   Unity -batchmode -nographics -projectPath <프로젝트>
//     -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run
//     -balancingOut baseline -balancingPreset baseline -balancingPerCombo 10
//     -balancingSeedBase 1000 -balancingTimeScale 8
//   또는 임의 조합:
//     -balancingSpec "Human,Spirit,1000,0,0;Spirit,Human,1000,1,1"
//     (Blue종족,Red종족,맵seed,Blue시나리오,Red시나리오 를 ; 로 연결)
//
// 경기 목록 프리셋 (-balancingPreset):
//   - baseline: 9조합(미러 3 + 방향 있는 쌍 6) × perCombo, seed = seedBase + i, 시나리오 i % 4
//   - mirror  : 미러 3조합 × perCombo, seed = seedBase + i, 시나리오 i % 4
//     (사용자 결정 D-6 의 8배속/1배속 비교 12경기 = mirror, perCombo 4)
//   - cross   : (2026-12-21 사용자 결정 D-3 — 옛 교차 목록 원본이 없어 새로 정의한 재현 규칙)
//       종족 쌍 3개(Human-Spirit, Human-Transcendence, Spirit-Transcendence; enum 순서 앞 = A)
//       × 컨셉 조합 8개 (k=0~3 「같은 번호」 A=k, B=k / k=4~7 「다음 번호」 A=c, B=(c+1)%4, c=k-4)
//       × 반복 perCombo (seed = seedBase + k × perCombo + 반복번호 — 쌍·진영이 바뀌어도 같은 seed 재사용)
//       × 진영 교대 2 (정방향 Blue=A/Red=B → 바로 다음 경기에 교대 Blue=B/Red=A, 컨셉은 종족을 따라감)
//       = 48 × perCombo 경기 (perCombo 2 → 96경기, 종족당 64경기 — 지난 회차와 같은 규모).
//       순서: 쌍 → 컨셉 조합 → 반복 → 진영. 중간에 끊겨도 정방향/교대가 짝으로 남게 교대를 바로 붙였다.
//   모든 경기 기록에 preset · matchKey · specLine · conceptCombo · sideSwapped 가 남고,
//   json 메타의 replaySpec 을 -balancingSpec 에 그대로 넣으면 같은 목록이 다시 돈다.
//
// 측정 지표 인자 (2026-12-21 추가 — 계산은 BalancingHarnessStats.cs):
//   -balancingSampleSec 60            경기 중 샘플 간격(게임 초). 기본 60 = 종전과 같음
//   -balancingSideGapTimes 60         진영 격차(미러 Red−Blue 타일)를 볼 시각 목록 "30,60,120"
//   -balancingReversalTSec 180        역전 후보 A 의 고정 시각 T
//   -balancingReversalTiles 5         역전 후보 B 의 타일 열세 X칸
//   -balancingReversalCastlePct 25    역전 후보 C 의 성 HP 열세 Z%p
//   -balancingDurationBins 300,420,540,600   길이 분포 구간 경계
//   -balancingTargetRange 420,540     목표 길이 구간 [하한, 상한)
//   두 실행 비교는 Hexiege.Tests.BalancingHarnessCompare.Run (BalancingHarnessStats.cs 머리 주석).
//
// 시작 골드 시험 인자 (2026-12-23 추가):
//   -balancingInitialGold 400         모든 경기의 양 팀 시작 골드를 이 값으로 맞춘다(1 이상의 정수).
//     - 넣지 않으면 종전과 같이 맵이 정한 골드(200~700)를 쓴다.
//     - 0 · 음수 · 숫자가 아닌 값 · 값이 빠진 경우는 결과 파일을 비우기 전에 종료 코드 2로 끝낸다.
//     - 결과의 initialGold 는 언제나 「맵의 원래 값」이고, 실제로 준 값은 startingGoldUsed 에 남는다.
//     - 측정 도구에서만 동작하며 실제 게임의 골드 규칙 · 맵 모양 · 맵 해시는 바뀌지 않는다.
//
// 유닛 이동 기록 인자 (2026-12-23 추가 — 구현은 BalancingUnitLog.cs):
//   -balancingUnitLogSec 2            이 게임 시간(초)마다 살아 있는 유닛의 자리를 적는다(0.5 이상의 숫자).
//     - 넣지 않으면 꺼짐이고 종전과 똑같다. 새 파일도 만들지 않는다.
//     - 0.5 미만 · 숫자가 아닌 값 · 값이 빠진 경우는 결과 파일을 비우기 전에 종료 코드 2로 끝낸다.
//     - 기존 jsonl · csv · json · summary 에는 아무것도 더하지 않는다. 켰는지는 시작 로그의 unitLogSec= 로 안다.
//     - 게임 상태를 읽기만 하며 난수를 쓰지 않는다.
//
// 결과 (Logs/ 아래, gitignore):
//   <out>.jsonl  경기별 1줄 JSON (경기 종료마다 즉시 append — 중단돼도 보존)
//   <out>.csv    경기별 요약 행
//   <out>.json   전체 경기 배열 + 실행 조건 메타
//   <out>-summary.txt  조합별 승률/종료사유 요약 + (뒤에) 확장 지표
//   <out>-units.jsonl  유닛 이동 기록(-balancingUnitLogSec 를 넣었을 때만). 형식은 BalancingUnitLog.cs 머리 주석
//   🔴 기존 jsonl 키·csv 열·summary 줄은 그대로 두고 새 값은 「뒤에만」 붙인다
//      (예전 결과·집계 방식과의 비교를 깨지 않기 위해 — Plan 2절 공통 원칙).
//
// 경기 종료 규칙 (시계는 하네스 자체 시계, 판정 함수는 게임의 MatchTimeJudgment):
//   [2026-12-21 정정 — 종전 이 줄의 「main 에는 시간 판정 코드가 없음」은 낡은 설명이었다.
//    MatchTimeJudgment(Scripts/Application/Services/MatchTimeJudgment.cs)가 main 에 있다. 사용자 결정 D-7 ①]
//   - 성 파괴: GameEvents.OnGameEnd 수신 (CastleDestroyed)
//   - 600초 체크포인트: 전체 타일(중립 포함)의 70% 이상 보유 시 승리 (정확히 70%도 승리)
//   - 서든데스(600~720초): 먼저 70%에 도달한 쪽 승리
//   - 720초 강제판정: 타일 수 → 성 HP → 골드 → 킬(상대 유닛 사망 수),
//     전부 동률이면 무승부
//   판정(누가 이겼나)은 MatchTimeJudgment 의 순수 함수(EvaluateCheckpoint · EvaluateForced)를
//   직접 불러 정한다(사용자 결정 D-4) — 실제 멀티 판정 규칙이 바뀌면 하네스에도 자동 반영된다.
//   시계(언제 판정하나)는 하네스 게임 시간(Time.timeAsDouble, 배속 적용)을 그대로 쓴다.
//   실제 게임 시계 MatchTimerClock 은 실시간 기준이라 8배속 측정에 쓰면 시간이 8배 느리게 간다.
//   MatchTimeJudgment.ApplyDebugOverrides(정적 상태)는 쓰지 않는다 — 다른 테스트와 상태가 섞이지 않게.
//   체크포인트/강제 시각은 -balancingCheckpointSec/-balancingForcedSec 로 조정 가능.
//
// 측정 조건 고정:
//   - 양쪽 AI 난이도 Normal (수입 배율 1.0, 생산 배율 1.0)
//   - 시작 골드는 맵 InitialGold (800 - 100 × 중립 광산 수, 200~700)
//     단, -balancingInitialGold 를 주면 모든 경기에서 그 값으로 덮어쓴다
//   - AI는 컨셉 시나리오(스킬 우선순위·랠리·생산 패턴 포함)를 사용한다
//   - preset의 시나리오 인덱스는 i % 4 (종족당 컨셉 4개 순환)
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hexiege.Application;
using Hexiege.Bootstrap;
using Hexiege.Domain;
using UniRx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.Tests
{
    /// <summary>한 경기의 지정 조건.</summary>
    public struct BalancingMatchSpec
    {
        public RaceId BlueRace;
        public RaceId RedRace;
        public ulong MapSeed;
        public int BlueScenarioIndex;
        public int RedScenarioIndex;

        // ── 2026-12-21 추가: 경기 목록 규칙을 결과에 남기기 위한 표지 (D-3) ──
        /// <summary>이 경기를 만든 목록 규칙 이름(baseline / mirror / cross / spec).</summary>
        public string Preset;
        /// <summary>컨셉 조합 표지. 예: same2(양쪽 2번 컨셉) / next1to2(A=1번, B=2번). spec 은 "b{번호}r{번호}".</summary>
        public string ConceptCombo;
        /// <summary>cross 의 진영 교대 경기인가(Blue=B종족, Red=A종족).</summary>
        public bool SideSwapped;
        /// <summary>두 실행을 경기별로 짝짓는 키(조건 + 같은 조건이 반복되면 #순번).</summary>
        public string MatchKey;
    }

    /// <summary>샘플 1개(기본 60초 간격, -balancingSampleSec 로 변경).</summary>
    public struct BalancingSample
    {
        public double T;
        public int TilesBlue, TilesRed;
        public int GoldBlue, GoldRed;
        public int UnitsBlue, UnitsRed;
        public int CastleHpBlue, CastleHpRed;
        // 2026-12-21 추가: 성 최대 HP(역전 후보 C 의 「HP 비율」 계산용). 성이 없으면 0.
        public int CastleMaxHpBlue, CastleMaxHpRed;
    }

    /// <summary>
    /// 정해진 시각(진영 격차 시각·역전 후보 A 의 T)에 한 번 재는 타일 수.
    /// 샘플 간격과 무관하게 그 시각을 넘은 첫 프레임에 잰다(종전 60초 샘플과 같은 방식).
    /// </summary>
    public struct BalancingProbe
    {
        public double T;
        public int TilesBlue, TilesRed;
    }

    /// <summary>한 경기의 수집 결과.</summary>
    public sealed class BalancingMatchRecord
    {
        public int Index;
        public BalancingMatchSpec Spec;
        public float TimeScale;
        public string BlueScenarioName;
        public string RedScenarioName;
        public ulong ActualMapSeed;
        public int NeutralMineCount = -1;
        /// <summary>맵의 원래 시작 골드(광산 수로 정해진 값). 덮어써도 이 값은 바뀌지 않는다.</summary>
        public int InitialGold = -1;
        /// <summary>
        /// 이 경기에서 양 팀에게 실제로 준 시작 골드(2026-12-23 추가). 기록 전이면 -1.
        /// -balancingInitialGold 를 쓰지 않았으면 InitialGold 와 같다.
        /// </summary>
        public int StartingGoldUsed = -1;
        public string Winner = "None";       // Blue / Red / Draw / Timeout / Error
        public string EndReason = "None";    // CastleDestroyed / Checkpoint70 / SuddenDeath70 /
                                             // ForcedTiles / ForcedCastleHp / ForcedGold / ForcedKills /
                                             // Draw / Timeout / Error
        public double DurationGameSec;
        public double DurationRealSec;
        public double FirstCombatSec = -1;
        public double FirstDamageSec = -1;
        public double FirstDeathSec = -1;
        public int ProducedBlue, ProducedRed;
        public int DiedBlue, DiedRed;
        public int BuildingsPlacedBlue, BuildingsPlacedRed;
        public int BuildingsDiedBlue, BuildingsDiedRed;
        public readonly Dictionary<string, int> ProducedByTypeBlue = new Dictionary<string, int>();
        public readonly Dictionary<string, int> ProducedByTypeRed = new Dictionary<string, int>();
        public readonly Dictionary<string, int> DiedByTypeBlue = new Dictionary<string, int>();
        public readonly Dictionary<string, int> DiedByTypeRed = new Dictionary<string, int>();
        public readonly Dictionary<string, int> BuildingsPlacedByTypeBlue = new Dictionary<string, int>();
        public readonly Dictionary<string, int> BuildingsPlacedByTypeRed = new Dictionary<string, int>();
        public int FinalTilesBlue, FinalTilesRed, FinalTilesNeutral, TotalTiles;
        public int FinalGoldBlue, FinalGoldRed;
        public int FinalCastleHpBlue, FinalCastleHpRed;
        public int FinalCastleMaxHpBlue, FinalCastleMaxHpRed;
        public int FinalUnitsBlue, FinalUnitsRed;
        public int FinalPopUsedBlue, FinalPopMaxBlue, FinalPopUsedRed, FinalPopMaxRed;
        public int CheckpointTilesBlue = -1, CheckpointTilesRed = -1;
        public double AvgDeltaTime;
        public long Frames;
        public string Error;
        public readonly List<BalancingSample> Samples = new List<BalancingSample>();

        // ── 2026-12-21 추가 (Task 04_35 1단계) ──
        /// <summary>이 경기에 쓴 샘플 간격(초).</summary>
        public double SampleSec = 60d;
        /// <summary>정해진 시각에 잰 타일 수 목록.</summary>
        public readonly List<BalancingProbe> Probes = new List<BalancingProbe>();
        /// <summary>
        /// 역전 「후보」 값(1=해당, 0=비해당, -1=판정 불가). 정의는 BalancingReversal 주석.
        /// D-1(역전 정의) 미결이라 어느 것도 「역전율」로 부르지 않는다.
        /// </summary>
        public int ReversalA = -1, ReversalAHalf = -1, ReversalB = -1, ReversalC = -1, ReversalD = -1;
        /// <summary>후보 A 근거: T 시각 Blue−Red 타일(+ = Blue 리드).</summary>
        public int ReversalALeadTiles;
        /// <summary>후보 A(절반) 근거: 사용한 샘플 시각(-1 = 없음).</summary>
        public double ReversalAHalfT = -1d;
        /// <summary>후보 B 근거: 이긴 쪽의 최대 타일 열세(칸).</summary>
        public int ReversalBMaxWinnerDeficitTiles;
        /// <summary>후보 C 근거: 이긴 쪽의 최대 성 HP 비율 열세(%p).</summary>
        public double ReversalCMaxWinnerDeficitPct;
        /// <summary>후보 D 근거: 타일 리드가 바뀐 횟수.</summary>
        public int ReversalDLeadChanges;

        /// <summary>두 실행 비교용 경기 키(Spec.MatchKey 를 그대로 돌려준다).</summary>
        public string MatchKey => Spec.MatchKey;
    }

    /// <summary>
    /// 경기 이벤트를 구독해 현재 경기 기록에 누적한다.
    /// Recording이 켜진 구간(경기 시작~종료)의 이벤트만 센다.
    /// 초기 성/채굴소 배치는 LoadMap 안에서 Recording 전에 일어나므로 제외된다.
    /// </summary>
    public sealed class BalancingCollector : IDisposable
    {
        private readonly CompositeDisposable _disposables = new CompositeDisposable();

        public BalancingMatchRecord Current;
        public bool Recording;
        public bool GameStarted;
        public bool CastleGameEndReceived;
        public TeamId CastleWinner;
        public double StartTimeAsDouble;
        public double StartRealtime;
        /// <summary>유닛 이동 기록기(2026-12-23 추가). null = 꺼짐(-balancingUnitLogSec 를 넣지 않음).</summary>
        public BalancingUnitLog UnitLog;

        // ── 건물 값 지불 진단(로그만 남긴다 — 결과 파일 형식은 바뀌지 않는다) ──
        // 건물이 놓이는 순간의 골드를 기억했다가, 같은 팀의 바로 다음 골드 변화와 견준다.
        // 배치와 차감은 한 함수 안에서 연달아 일어나므로 바로 다음 변화가 곧 그 건물 값이어야 한다.
        private sealed class PendingPayment
        {
            public BuildingType Type;
            public int GoldBefore;
            public int Cost;
        }

        private readonly Dictionary<TeamId, PendingPayment> _pendingPayments =
            new Dictionary<TeamId, PendingPayment>();

        /// <summary>건물이 새로 놓인 순간: 골드와 값을 기억한다(업그레이드는 다른 이벤트라 여기로 오지 않는다).</summary>
        private void NotePlacedForPayment(BuildingData building)
        {
            ReportUnpaid(building.Team); // 앞 건물이 아직 값을 안 냈으면 알린다
            RaceId race = building.Team == TeamId.Blue ? Current.Spec.BlueRace : Current.Spec.RedRace;
            _pendingPayments[building.Team] = new PendingPayment
            {
                Type = building.Type,
                GoldBefore = GameServicesLocator.Current.GetResource().GetGold(building.Team),
                Cost = BuildingStats.GetGoldCost(building.Type, race),
            };
        }

        /// <summary>골드가 바뀐 순간: 기다리던 건물 값과 맞는지 한 줄로 남긴다. 음수 골드도 잡는다.</summary>
        private void NoteGoldForPayment(TeamId team, int gold)
        {
            if (gold < 0) Debug.LogError($"[Balancing] PAY NEGATIVE Team={team} Gold={gold}");
            if (!_pendingPayments.TryGetValue(team, out PendingPayment pending)) return;
            _pendingPayments.Remove(team);
            string verdict = pending.GoldBefore - gold == pending.Cost ? "OK" : "MISMATCH";
            Debug.Log($"[Balancing] PAY {verdict} T={ElapsedGameSec():F1} Team={team} Type={pending.Type} " +
                      $"Cost={pending.Cost} Gold={pending.GoldBefore}->{gold}");
        }

        /// <summary>값을 내지 않은 채 남은 건물이 있으면 알린다.</summary>
        private void ReportUnpaid(TeamId team)
        {
            if (!_pendingPayments.TryGetValue(team, out PendingPayment pending)) return;
            _pendingPayments.Remove(team);
            Debug.Log($"[Balancing] PAY UNPAID Team={team} Type={pending.Type} Cost={pending.Cost}");
        }

        public BalancingCollector()
        {
            GameEvents.OnResourceChanged.Subscribe(e =>
            {
                if (Recording && Current != null) NoteGoldForPayment(e.Team, e.Gold);
            }).AddTo(_disposables);

            GameEvents.OnGameStarted.Subscribe(_ => { GameStarted = true; }).AddTo(_disposables);

            GameEvents.OnGameEnd.Subscribe(e =>
            {
                if (!Recording || Current == null) return;
                if (Current.EndReason != "None") return; // 하네스가 먼저 판정한 경우
                CastleGameEndReceived = true;
                CastleWinner = e.Winner;
                Current.Winner = e.Winner == TeamId.Blue ? "Blue"
                    : e.Winner == TeamId.Red ? "Red" : "Draw";
                Current.EndReason = "CastleDestroyed";
                Current.DurationGameSec = ElapsedGameSec();
            }).AddTo(_disposables);

            GameEvents.OnUnitProduced.Subscribe(e =>
            {
                if (!Recording || Current == null || e.Unit == null) return;
                UnitLog?.OnProduced(e.Unit, ElapsedGameSec());
                if (e.Unit.Team == TeamId.Blue)
                {
                    Current.ProducedBlue++;
                    Increment(Current.ProducedByTypeBlue, e.Unit.Type.ToString());
                }
                else if (e.Unit.Team == TeamId.Red)
                {
                    Current.ProducedRed++;
                    Increment(Current.ProducedByTypeRed, e.Unit.Type.ToString());
                }
            }).AddTo(_disposables);

            GameEvents.OnUnitDied.Subscribe(e =>
            {
                if (!Recording || Current == null || e.Unit == null) return;
                UnitLog?.OnDied(e.Unit, ElapsedGameSec());
                if (Current.FirstDeathSec < 0) Current.FirstDeathSec = ElapsedGameSec();
                if (e.Unit.Team == TeamId.Blue)
                {
                    Current.DiedBlue++;
                    Increment(Current.DiedByTypeBlue, e.Unit.Type.ToString());
                }
                else if (e.Unit.Team == TeamId.Red)
                {
                    Current.DiedRed++;
                    Increment(Current.DiedByTypeRed, e.Unit.Type.ToString());
                }
            }).AddTo(_disposables);

            GameEvents.OnBuildingPlaced.Subscribe(e =>
            {
                if (!Recording || Current == null || e.Building == null) return;
                NotePlacedForPayment(e.Building);
                if (e.Building.Team == TeamId.Blue)
                {
                    Current.BuildingsPlacedBlue++;
                    Increment(Current.BuildingsPlacedByTypeBlue, e.Building.Type.ToString());
                }
                else if (e.Building.Team == TeamId.Red)
                {
                    Current.BuildingsPlacedRed++;
                    Increment(Current.BuildingsPlacedByTypeRed, e.Building.Type.ToString());
                }
            }).AddTo(_disposables);

            GameEvents.OnBuildingDied.Subscribe(e =>
            {
                if (!Recording || Current == null || e.Building == null) return;
                if (e.Building.Team == TeamId.Blue) Current.BuildingsDiedBlue++;
                else if (e.Building.Team == TeamId.Red) Current.BuildingsDiedRed++;
            }).AddTo(_disposables);

            GameEvents.OnCombatStarted.Subscribe(_ =>
            {
                if (!Recording || Current == null) return;
                if (Current.FirstCombatSec < 0) Current.FirstCombatSec = ElapsedGameSec();
            }).AddTo(_disposables);

            GameEvents.OnEntityDamaged.Subscribe(_ =>
            {
                if (!Recording || Current == null) return;
                if (Current.FirstDamageSec < 0) Current.FirstDamageSec = ElapsedGameSec();
            }).AddTo(_disposables);
        }

        public double ElapsedGameSec()
        {
            return Time.timeAsDouble - StartTimeAsDouble;
        }

        public double ElapsedRealSec()
        {
            return Time.realtimeSinceStartupAsDouble - StartRealtime;
        }

        public void Begin(BalancingMatchRecord record)
        {
            Current = record;
            CastleGameEndReceived = false;
            StartTimeAsDouble = Time.timeAsDouble;
            StartRealtime = Time.realtimeSinceStartupAsDouble;
            Recording = true;
        }

        public void End()
        {
            ReportUnpaid(TeamId.Blue);
            ReportUnpaid(TeamId.Red);
            Recording = false;
        }

        private static void Increment(Dictionary<string, int> dict, string key)
        {
            dict.TryGetValue(key, out int v);
            dict[key] = v + 1;
        }

        public void Dispose()
        {
            _disposables.Dispose();
        }
    }

    /// <summary>배치 진입점과 경기 반복 구동.</summary>
    public static class BalancingHarnessEntry
    {
        private static string s_outName = "balancing-results";
        private static float s_timeScale = 4f;
        private static double s_checkpointSec = 600d;
        private static double s_forcedSec = 720d;
        private static double s_watchdogSec = 7200d;
        private static double s_matchRealTimeoutSec; // 0 = 자동
        private static readonly List<BalancingMatchSpec> s_specs = new List<BalancingMatchSpec>();

        private static int s_exitCode = 1;
        private static double s_deadline;
        private static Stack<IEnumerator> s_driver;
        private static bool s_prevOptionsEnabled;
        private static EnterPlayModeOptions s_prevOptions;
        private static BalancingCollector s_collector;
        private static readonly List<BalancingMatchRecord> s_records = new List<BalancingMatchRecord>();
        private static string s_runStartedAt;

        // ── 2026-12-21 추가 (Task 04_35 1단계) ──
        /// <summary>측정 지표 설정(샘플 간격·격차 시각·역전 기준·길이 구간).</summary>
        private static BalancingMetricSettings s_metrics = new BalancingMetricSettings();
        /// <summary>프로브(정해진 시각 측정) 시각 목록, 오름차순.</summary>
        private static List<double> s_probeTimes = new List<double>();
        /// <summary>실행 시작 시각(에디터 기동 후 초) — 실행 전체 실제 소요 계산용.</summary>
        private static double s_runStartEditorSec;
        /// <summary>목록 규칙 기록용: 프리셋 이름·perCombo·seedBase.</summary>
        private static string s_presetName = "spec";
        private static int s_perCombo = 10;
        private static ulong s_seedBase = 1000;

        // ── 2026-12-23 추가 (시작 골드 시험 측정) ──
        /// <summary>시작 골드를 덮어쓰는 인자 이름.</summary>
        private const string StartingGoldArg = "-balancingInitialGold";
        /// <summary>모든 경기에 적용할 시작 골드. null = 덮어쓰지 않음(맵 원래 값 사용).</summary>
        private static int? s_startingGoldOverride;

        // ── 2026-12-23 추가 (유닛 이동 기록) ──
        /// <summary>유닛 이동 기록을 켜는 인자 이름.</summary>
        private const string UnitLogArg = "-balancingUnitLogSec";
        /// <summary>유닛 자리를 적는 간격(게임 초). null = 꺼짐.</summary>
        private static double? s_unitLogSec;

        public static void Run()
        {
            s_runStartEditorSec = EditorApplication.timeSinceStartup;

            // 시작 골드 값이 잘못됐으면 여기서 바로 끝낸다.
            // 아래 PrepareOutputFiles() 는 같은 이름의 이전 결과 파일을 비우므로 반드시 그보다 먼저 검사해야
            // 인자를 잘못 적은 실행이 이미 있던 측정 결과를 지우지 않는다.
            if (!TryReadStartingGoldOverride(Environment.GetCommandLineArgs(),
                    out s_startingGoldOverride, out string goldError))
            {
                Debug.LogError("[Balancing] " + goldError);
                EditorApplication.Exit(2);
                return;
            }

            // 유닛 이동 기록 간격도 같은 까닭으로 결과 파일을 비우기 전에 검사한다.
            if (!TryReadUnitLogSec(Environment.GetCommandLineArgs(), out s_unitLogSec, out string unitLogError))
            {
                Debug.LogError("[Balancing] " + unitLogError);
                EditorApplication.Exit(2);
                return;
            }

            ParseArgs();
            if (s_specs.Count == 0)
            {
                Debug.LogError("[Balancing] 경기 목록이 비어 있다. -balancingSpec 또는 -balancingPreset 필요");
                EditorApplication.Exit(2);
                return;
            }

            s_runStartedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            PrepareOutputFiles();

            // 첫 경기 조건을 플레이 진입 전에 건다. Game 씬 Start()가 이 값으로
            // 종족/seed/시나리오를 적용하고 양쪽 AI를 만든다.
            ApplyOverride(s_specs[0], 0);
            s_collector = new BalancingCollector();
            if (s_unitLogSec.HasValue)
                s_collector.UnitLog = new BalancingUnitLog(s_unitLogSec.Value);

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Single);

            s_deadline = EditorApplication.timeSinceStartup + s_watchdogSec;
            s_prevOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            s_prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += Watchdog;
            Debug.Log($"[Balancing] Entering play mode: matches={s_specs.Count} timeScale={s_timeScale} out={s_outName} " +
                      $"preset={s_presetName} {s_metrics.Describe()} startingGoldOverride={StartingGoldOverrideText()} " +
                      $"unitLogSec={(s_unitLogSec.HasValue ? F(s_unitLogSec.Value) : "none")}");
            EditorApplication.EnterPlaymode();
        }

        // ====================================================================
        // 인자 파싱
        // ====================================================================

        /// <summary>
        /// 시작 골드 인자(-balancingInitialGold)를 읽는다.
        /// ParseArgs 의 반복문은 「뒤에 값이 하나 더 있는」 인자만 보므로, 값 없이 맨 끝에 놓인 인자는 조용히 무시된다.
        /// 시작 골드가 조용히 무시되면 측정 전체가 원래 골드로 돌아 버리므로 여기서 따로 끝까지 살펴본다.
        /// </summary>
        /// <param name="args">Unity 실행 인자 전체.</param>
        /// <param name="gold">읽은 값. 인자가 없으면 null(덮어쓰지 않음).</param>
        /// <param name="error">잘못된 값일 때의 설명. 정상이면 null.</param>
        /// <returns>인자가 없거나 올바르면 true, 값이 잘못됐거나 빠졌으면 false.</returns>
        private static bool TryReadStartingGoldOverride(string[] args, out int? gold, out string error)
        {
            gold = null;
            error = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != StartingGoldArg) continue;

                if (i + 1 >= args.Length)
                {
                    error = StartingGoldArg + " 뒤에 값이 없다. 1 이상의 정수가 필요하다.";
                    return false;
                }

                // NumberStyles.None = 숫자(0~9)만 허용한다. 부호 · 공백 · 소수점이 있으면 실패하므로
                // "-5" 나 "abc" 는 물론, 값을 빠뜨려 다음 인자("-balancingOut" 등)가 온 경우도 여기서 걸린다.
                if (!int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value)
                    || value < 1)
                {
                    error = StartingGoldArg + " 값이 잘못됐다: \"" + args[i + 1] + "\". 1 이상의 정수가 필요하다.";
                    return false;
                }
                gold = value;
            }
            return true;
        }

        /// <summary>
        /// 유닛 이동 기록 인자(-balancingUnitLogSec)를 읽는다. 시작 골드 인자와 같은 방식이다 —
        /// 값이 조용히 무시되면 몇 시간짜리 측정이 기록 없이 끝나므로 잘못된 값은 바로 알린다.
        /// </summary>
        /// <param name="args">Unity 실행 인자 전체.</param>
        /// <param name="intervalSec">읽은 간격(초). 인자가 없으면 null(꺼짐).</param>
        /// <param name="error">잘못된 값일 때의 설명. 정상이면 null.</param>
        /// <returns>인자가 없거나 올바르면 true, 값이 잘못됐거나 빠졌으면 false.</returns>
        private static bool TryReadUnitLogSec(string[] args, out double? intervalSec, out string error)
        {
            intervalSec = null;
            error = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != UnitLogArg) continue;

                string need = " " + F(BalancingUnitLog.MinIntervalSec) + " 이상의 숫자(초)가 필요하다.";
                if (i + 1 >= args.Length)
                {
                    error = UnitLogArg + " 뒤에 값이 없다." + need;
                    return false;
                }

                // AllowDecimalPoint = 숫자와 소수점만 허용한다. 부호가 있으면 실패하므로 "-2" 는 물론,
                // 값을 빠뜨려 다음 인자("-balancingOut" 등)가 온 경우도 여기서 걸린다.
                // 숫자가 너무 길어 무한대가 된 값도 막는다.
                if (!double.TryParse(args[i + 1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value)
                    || double.IsNaN(value) || double.IsInfinity(value) || value < BalancingUnitLog.MinIntervalSec)
                {
                    error = UnitLogArg + " 값이 잘못됐다: \"" + args[i + 1] + "\"." + need;
                    return false;
                }
                intervalSec = value;
            }
            return true;
        }

        /// <summary>로그 · 요약에 적을 덮어쓴 시작 골드. 덮어쓰지 않았으면 "none".</summary>
        private static string StartingGoldOverrideText()
        {
            return s_startingGoldOverride.HasValue
                ? s_startingGoldOverride.Value.ToString(CultureInfo.InvariantCulture)
                : "none";
        }

        private static void ParseArgs()
        {
            string[] args = Environment.GetCommandLineArgs();
            string specText = null;
            string preset = null;
            int perCombo = 10;
            ulong seedBase = 1000;
            for (int i = 0; i + 1 < args.Length; i++)
            {
                switch (args[i])
                {
                    case "-balancingOut": s_outName = args[i + 1]; break;
                    case "-balancingTimeScale":
                        float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out s_timeScale);
                        break;
                    case "-balancingCheckpointSec":
                        double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out s_checkpointSec);
                        break;
                    case "-balancingForcedSec":
                        double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out s_forcedSec);
                        break;
                    case "-balancingWatchdogSec":
                        double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out s_watchdogSec);
                        break;
                    case "-balancingMatchRealTimeoutSec":
                        double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out s_matchRealTimeoutSec);
                        break;
                    case "-balancingSpec": specText = args[i + 1]; break;
                    case "-balancingPreset": preset = args[i + 1]; break;
                    case "-balancingPerCombo": int.TryParse(args[i + 1], out perCombo); break;
                    case "-balancingSeedBase": ulong.TryParse(args[i + 1], out seedBase); break;
                }
            }

            // 2026-12-21: 측정 지표 인자(샘플 간격 등)와 목록 규칙 기록값.
            s_metrics = BalancingMetricSettings.FromArgs(args);
            s_probeTimes = s_metrics.ProbeTimes();
            s_perCombo = perCombo;
            s_seedBase = seedBase;

            if (!string.IsNullOrEmpty(specText))
            {
                s_presetName = "spec";
                foreach (string part in specText.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    string[] f = part.Split(',');
                    if (f.Length != 5) continue;
                    int bi = int.Parse(f[3].Trim(), CultureInfo.InvariantCulture);
                    int ri = int.Parse(f[4].Trim(), CultureInfo.InvariantCulture);
                    s_specs.Add(new BalancingMatchSpec
                    {
                        BlueRace = ParseRace(f[0]),
                        RedRace = ParseRace(f[1]),
                        MapSeed = ulong.Parse(f[2].Trim(), CultureInfo.InvariantCulture),
                        BlueScenarioIndex = bi,
                        RedScenarioIndex = ri,
                        Preset = "spec",
                        ConceptCombo = $"b{bi}r{ri}",
                    });
                }
                AssignMatchKeys();
                return;
            }

            if (preset == "cross")
            {
                s_presetName = "cross";
                BuildCrossPreset(perCombo, seedBase);
                AssignMatchKeys();
                return;
            }

            if (preset == "baseline" || preset == "mirror")
            {
                s_presetName = preset;
                var races = new[] { RaceId.Human, RaceId.Spirit, RaceId.Transcendence };
                var combos = new List<(RaceId, RaceId)>();
                if (preset == "mirror")
                {
                    foreach (var r in races) combos.Add((r, r));
                }
                else
                {
                    // 미러 3 + 방향 있는 쌍 6 = 9조합. 같은 seed 집합을 모든 조합에
                    // 재사용해 동일 맵에서 종족만 바꿔 비교할 수 있게 한다.
                    foreach (var b in races)
                        foreach (var r in races)
                            combos.Add((b, r));
                }
                foreach (var (blue, red) in combos)
                {
                    for (int i = 0; i < perCombo; i++)
                    {
                        s_specs.Add(new BalancingMatchSpec
                        {
                            BlueRace = blue,
                            RedRace = red,
                            MapSeed = seedBase + (ulong)i,
                            BlueScenarioIndex = i % 4,
                            RedScenarioIndex = i % 4,
                            Preset = preset,
                            ConceptCombo = "same" + (i % 4),
                        });
                    }
                }
                AssignMatchKeys();
            }
        }

        /// <summary>종족당 컨셉(AI 시나리오) 수. preset 규칙의 「i % 4」와 같은 값.</summary>
        private const int ConceptsPerRace = 4;

        /// <summary>
        /// cross 프리셋(사용자 결정 D-3, 2026-12-21 새로 정의한 교차 경기 목록 규칙).
        /// 규칙 설명은 파일 머리 주석 「경기 목록 프리셋」 참조.
        /// 같은 인자(perCombo·seedBase)면 언제 돌려도 같은 목록·같은 순서가 나온다
        /// (난수를 쓰지 않고 반복문 순서로만 만든다).
        /// </summary>
        private static void BuildCrossPreset(int perCombo, ulong seedBase)
        {
            var races = new[] { RaceId.Human, RaceId.Spirit, RaceId.Transcendence };
            const int comboCount = ConceptsPerRace * 2; // 같은 번호 4 + 다음 번호 4
            for (int a = 0; a < races.Length; a++)
            {
                for (int b = a + 1; b < races.Length; b++)
                {
                    for (int k = 0; k < comboCount; k++)
                    {
                        // k=0~3: 양쪽 같은 번호 / k=4~7: A=c, B=c+1 (4번째 다음은 0번으로 돌아감)
                        int conceptA = k < ConceptsPerRace ? k : k - ConceptsPerRace;
                        int conceptB = k < ConceptsPerRace ? k : (conceptA + 1) % ConceptsPerRace;
                        string comboLabel = k < ConceptsPerRace ? "same" + conceptA : $"next{conceptA}to{conceptB}";
                        for (int rep = 0; rep < perCombo; rep++)
                        {
                            ulong seed = seedBase + (ulong)(k * perCombo + rep);
                            // 정방향: Blue = A 종족, Red = B 종족
                            s_specs.Add(new BalancingMatchSpec
                            {
                                BlueRace = races[a], RedRace = races[b], MapSeed = seed,
                                BlueScenarioIndex = conceptA, RedScenarioIndex = conceptB,
                                Preset = "cross", ConceptCombo = comboLabel, SideSwapped = false,
                            });
                            // 진영 교대: 같은 맵·같은 컨셉을 진영만 바꿔 바로 다음 경기로
                            s_specs.Add(new BalancingMatchSpec
                            {
                                BlueRace = races[b], RedRace = races[a], MapSeed = seed,
                                BlueScenarioIndex = conceptB, RedScenarioIndex = conceptA,
                                Preset = "cross", ConceptCombo = comboLabel, SideSwapped = true,
                            });
                        }
                    }
                }
            }
        }

        /// <summary>경기 조건만으로 만든 기본 키 "Blue-Red-s시드-b컨셉-r컨셉".</summary>
        public static string BaseMatchKey(BalancingMatchSpec spec)
        {
            return $"{spec.BlueRace}-{spec.RedRace}-s{spec.MapSeed}-b{spec.BlueScenarioIndex}-r{spec.RedScenarioIndex}";
        }

        /// <summary>
        /// 모든 경기에 비교용 키를 붙인다. 같은 조건이 목록에 여러 번 있으면 #1, #2… 순번으로 구분한다
        /// (두 실행을 경기별로 짝지을 때 겹치지 않게).
        /// </summary>
        private static void AssignMatchKeys()
        {
            var seen = new Dictionary<string, int>();
            for (int i = 0; i < s_specs.Count; i++)
            {
                var spec = s_specs[i];
                string key = BaseMatchKey(spec);
                seen.TryGetValue(key, out int count);
                seen[key] = count + 1;
                spec.MatchKey = key + "#" + (count + 1);
                s_specs[i] = spec;
            }
        }

        /// <summary>-balancingSpec 형식의 한 경기 문자열(Blue,Red,seed,Blue컨셉,Red컨셉).</summary>
        private static string SpecLine(BalancingMatchSpec spec)
        {
            return $"{spec.BlueRace},{spec.RedRace},{spec.MapSeed},{spec.BlueScenarioIndex},{spec.RedScenarioIndex}";
        }

        /// <summary>전체 목록을 -balancingSpec 에 그대로 넣을 수 있는 문자열로(재현용).</summary>
        private static string ReplaySpec()
        {
            var parts = new string[s_specs.Count];
            for (int i = 0; i < s_specs.Count; i++) parts[i] = SpecLine(s_specs[i]);
            return string.Join(";", parts);
        }

        private static RaceId ParseRace(string text)
        {
            switch (text.Trim())
            {
                case "Spirit": return RaceId.Spirit;
                case "Transcendence": return RaceId.Transcendence;
                default: return RaceId.Human;
            }
        }

        private static void ApplyOverride(BalancingMatchSpec spec, int matchIndex)
        {
            // Unity Random 시드는 경기 조건에서 파생해 재실행 시 같은 순서를 보장한다.
            int unitySeed = unchecked((int)(spec.MapSeed * 2654435761UL)
                ^ (spec.BlueScenarioIndex * 97 + spec.RedScenarioIndex * 389)
                ^ ((int)spec.BlueRace * 17 + (int)spec.RedRace * 131)
                ^ matchIndex);
            BalancingMatchOverride.SetMatch(
                spec.BlueRace, spec.RedRace, spec.MapSeed,
                spec.BlueScenarioIndex, spec.RedScenarioIndex,
                DifficultyLevel.Normal, s_timeScale, unitySeed,
                s_startingGoldOverride);
        }

        // ====================================================================
        // 플레이 모드 구동 (판정 하네스 패턴)
        // ====================================================================

        private static void Watchdog()
        {
            if (EditorApplication.timeSinceStartup > s_deadline)
            {
                EditorApplication.update -= Watchdog;
                WriteFinalFiles("WATCHDOG TIMEOUT");
                Debug.LogError("[Balancing] WATCHDOG TIMEOUT");
                EditorApplication.Exit(2);
            }
        }

        private static void Drive()
        {
            if (s_driver == null || s_driver.Count == 0)
            {
                EditorApplication.update -= Drive;
                return;
            }
            bool moved;
            try
            {
                moved = s_driver.Peek().MoveNext();
            }
            catch (Exception e)
            {
                EditorApplication.update -= Drive;
                Debug.LogError("[Balancing] HARNESS ERROR " + e);
                s_exitCode = 1;
                WriteFinalFiles("HARNESS ERROR " + e.GetType().Name + ": " + e.Message);
                EditorApplication.ExitPlaymode();
                return;
            }
            if (!moved)
            {
                s_driver.Pop();
                return;
            }
            if (s_driver.Peek().Current is IEnumerator nested)
                s_driver.Push(nested);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                QualitySettings.vSyncCount = 0;
                UnityEngine.Application.targetFrameRate = 1000;
                s_driver = new Stack<IEnumerator>();
                s_driver.Push(RunAllMatches());
                EditorApplication.update += Drive;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                EditorApplication.update -= Watchdog;
                EditorSettings.enterPlayModeOptionsEnabled = s_prevOptionsEnabled;
                EditorSettings.enterPlayModeOptions = s_prevOptions;
                BalancingMatchOverride.Disable();
                Time.timeScale = 1f;
                WriteFinalFiles(null);
                Debug.Log($"[Balancing] Finished exitCode={s_exitCode} records={s_records.Count}");
                EditorApplication.Exit(s_exitCode);
            }
        }

        // ====================================================================
        // 경기 반복
        // ====================================================================

        private static IEnumerator RunAllMatches()
        {
            bool allOk = true;
            for (int i = 0; i < s_specs.Count; i++)
            {
                var spec = s_specs[i];
                var record = new BalancingMatchRecord
                {
                    Index = i,
                    Spec = spec,
                    TimeScale = s_timeScale,
                };

                if (i == 0)
                {
                    // 첫 경기는 씬 Start()가 이미 LoadMap을 수행한다. 시작 신호를 기다린다.
                    double waitDeadline = Time.realtimeSinceStartupAsDouble + 180d;
                    while (!s_collector.GameStarted && Time.realtimeSinceStartupAsDouble < waitDeadline)
                        yield return null;
                    if (!s_collector.GameStarted)
                    {
                        record.Winner = "Error";
                        record.EndReason = "Error";
                        record.Error = "OnGameStarted timeout (first match)";
                        FinishRecord(record);
                        allOk = false;
                        break;
                    }
                }
                else
                {
                    ApplyOverride(spec, i);
                    s_collector.GameStarted = false;
                    var bootstrapper = UnityEngine.Object.FindFirstObjectByType<GameBootstrapper>();
                    if (bootstrapper == null)
                    {
                        record.Winner = "Error";
                        record.EndReason = "Error";
                        record.Error = "GameBootstrapper not found";
                        FinishRecord(record);
                        allOk = false;
                        break;
                    }
                    bootstrapper.LoadMap(HexOrientation.FlatTop);
                }

                record.BlueScenarioName = BalancingMatchOverride.LastBlueScenarioName;
                record.RedScenarioName = BalancingMatchOverride.LastRedScenarioName;
                record.ActualMapSeed = BalancingMatchOverride.LastMapSeedUsed;
                var preparation = UnityEngine.Object
                    .FindFirstObjectByType<GameBootstrapper>()
                    ?.GetLastMapPreparation();
                if (preparation != null)
                {
                    record.NeutralMineCount = preparation.NeutralMineCount;
                    record.InitialGold = preparation.InitialGold;
                }
                record.StartingGoldUsed = BalancingMatchOverride.LastStartingGoldUsed;

                // 지정한 시작 골드가 실제로 적용되지 않았다면 이 경기의 결과는 믿을 수 없다.
                // 잘못된 조건으로 나머지 경기까지 돌리지 않도록 오류로 기록하고 실행을 멈춘다.
                if (s_startingGoldOverride.HasValue
                    && record.StartingGoldUsed != s_startingGoldOverride.Value)
                {
                    record.Winner = "Error";
                    record.EndReason = "Error";
                    record.Error = $"Starting gold override not applied (requested={s_startingGoldOverride.Value}, used={record.StartingGoldUsed})";
                    Debug.LogError("[Balancing] " + record.Error);
                    FinishRecord(record);
                    allOk = false;
                    break;
                }

                if (record.BlueScenarioName == null || record.RedScenarioName == null)
                {
                    record.Winner = "Error";
                    record.EndReason = "Error";
                    record.Error = $"AI not created (blue={record.BlueScenarioName ?? "null"}, red={record.RedScenarioName ?? "null"})";
                    FinishRecord(record);
                    allOk = false;
                    break;
                }

                Debug.Log($"[Balancing] Match {i + 1}/{s_specs.Count} " +
                          $"{spec.BlueRace}({record.BlueScenarioName}) vs {spec.RedRace}({record.RedScenarioName}) " +
                          $"seed={spec.MapSeed} timeScale={s_timeScale}");

                yield return RunOneMatch(record);

                if (record.EndReason == "Error") allOk = false;
                FinishRecord(record);

                // 경기 사이 짧은 실시간 대기 (결과 UI/timeScale 정리 여유)
                double until = Time.realtimeSinceStartupAsDouble + 0.3d;
                while (Time.realtimeSinceStartupAsDouble < until)
                    yield return null;
            }

            s_exitCode = allOk ? 0 : 1;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator RunOneMatch(BalancingMatchRecord record)
        {
            s_collector.Begin(record);
            record.SampleSec = s_metrics.SampleSec;
            TakeSample(record, 0d);
            s_collector.UnitLog?.Begin(record); // 유닛 이동 기록(켰을 때만): 0초 표본도 위와 같은 프레임에 적는다
            // [2026-12-21] 샘플 간격을 인자로(기본 60초 = 종전과 같음).
            // double nextSampleAt = 60d;   // 종전: 60초 고정
            double nextSampleAt = s_metrics.SampleSec;
            int nextProbeIndex = 0; // s_probeTimes 중 아직 재지 않은 첫 시각의 번호
            bool checkpointDone = false;
            bool suddenDeath = false;
            double realTimeout = s_matchRealTimeoutSec > 0
                ? s_matchRealTimeoutSec
                : (s_forcedSec / Math.Max(0.1f, s_timeScale)) * 3d + 180d;
            double deltaSum = 0d;
            long frames = 0;

            while (true)
            {
                yield return null;
                frames++;
                deltaSum += Time.deltaTime;
                double elapsed = s_collector.ElapsedGameSec();

                if (s_collector.CastleGameEndReceived)
                    break;

                // [2026-12-21] 종전 `if` 는 한 프레임에 샘플 1개만 찍었다. 간격을 10초처럼 줄이면
                //   느린 프레임 한 번에 두 시각을 넘을 수 있어 `while` 로 밀린 시각을 모두 찍는다.
                //   (60초 간격에서는 한 프레임이 60초를 넘을 일이 없어 종전과 결과가 같다.)
                while (elapsed >= nextSampleAt)
                {
                    TakeSample(record, nextSampleAt);
                    nextSampleAt += s_metrics.SampleSec;
                }

                // [2026-12-23] 유닛 이동 기록(켰을 때만). 위 표본과 같은 프레임에 적어야
                //   60초마다의 유닛 수가 두 파일에서 서로 맞는지 대조할 수 있다. 이 줄의 자리를 옮기지 말 것.
                s_collector.UnitLog?.Tick(elapsed);

                // [2026-12-21] 정해진 시각(진영 격차 시각·역전 후보 A 의 T) 타일 측정.
                while (nextProbeIndex < s_probeTimes.Count && elapsed >= s_probeTimes[nextProbeIndex])
                {
                    TakeProbe(record, s_probeTimes[nextProbeIndex]);
                    nextProbeIndex++;
                }

                var services = GameServicesLocator.Current;
                var grid = services?.GetGrid();
                if (grid != null && !checkpointDone && elapsed >= s_checkpointSec)
                {
                    checkpointDone = true;
                    int blueTiles = grid.CountTilesOwnedBy(TeamId.Blue);
                    int redTiles = grid.CountTilesOwnedBy(TeamId.Red);
                    int total = grid.Tiles.Count;
                    record.CheckpointTilesBlue = blueTiles;
                    record.CheckpointTilesRed = redTiles;
                    // [D-4 2026-12-21] 옛 하네스 자체 판정 — 비활성화(주석). 사용자 테스트 통과 후 삭제
                    //   (WORKFLOW [4] 기존 로직 제거 규칙). 아래 MatchTimeJudgment.EvaluateCheckpoint 가
                    //   같은 규칙(Blue 먼저 검사 → Red, 보유×10 >= 전체×7)이라 결과가 같다.
                    // if (HasTileWinRatio(blueTiles, total))
                    // {
                    //     EndByHarness(record, "Blue", "Checkpoint70", elapsed);
                    //     break;
                    // }
                    // if (HasTileWinRatio(redTiles, total))
                    // {
                    //     EndByHarness(record, "Red", "Checkpoint70", elapsed);
                    //     break;
                    // }
                    TeamId checkpointWinner = MatchTimeJudgment.EvaluateCheckpoint(blueTiles, redTiles, total);
                    if (checkpointWinner != TeamId.Neutral)
                    {
                        EndByHarness(record, TeamName(checkpointWinner), "Checkpoint70", elapsed);
                        break;
                    }
                    suddenDeath = true;
                }
                else if (grid != null && suddenDeath && elapsed < s_forcedSec)
                {
                    int total = grid.Tiles.Count;
                    // [D-4 2026-12-21] 옛 하네스 자체 판정 — 비활성화(주석). 사용자 테스트 통과 후 삭제.
                    // if (HasTileWinRatio(grid.CountTilesOwnedBy(TeamId.Blue), total))
                    // {
                    //     EndByHarness(record, "Blue", "SuddenDeath70", elapsed);
                    //     break;
                    // }
                    // if (HasTileWinRatio(grid.CountTilesOwnedBy(TeamId.Red), total))
                    // {
                    //     EndByHarness(record, "Red", "SuddenDeath70", elapsed);
                    //     break;
                    // }
                    // 서든데스도 「70% 를 먼저 넘은 쪽」이라 체크포인트와 같은 판정 함수(Blue 먼저)를 쓴다.
                    TeamId suddenWinner = MatchTimeJudgment.EvaluateCheckpoint(
                        grid.CountTilesOwnedBy(TeamId.Blue), grid.CountTilesOwnedBy(TeamId.Red), total);
                    if (suddenWinner != TeamId.Neutral)
                    {
                        EndByHarness(record, TeamName(suddenWinner), "SuddenDeath70", elapsed);
                        break;
                    }
                }

                if (elapsed >= s_forcedSec)
                {
                    EvaluateForced(record, elapsed);
                    break;
                }

                if (s_collector.ElapsedRealSec() > realTimeout)
                {
                    record.Winner = "Timeout";
                    record.EndReason = "Timeout";
                    record.DurationGameSec = elapsed;
                    break;
                }
            }

            record.Frames = frames;
            record.AvgDeltaTime = frames > 0 ? deltaSum / frames : 0d;
            record.DurationRealSec = s_collector.ElapsedRealSec();
            if (record.DurationGameSec <= 0d)
                record.DurationGameSec = s_collector.ElapsedGameSec();
            TakeFinalSnapshot(record);
            // 진단: 땅은 준비됐는데 골드가 모자라 채굴소를 미룬 횟수(20초마다 하는 점검 기준).
            var payer = UnityEngine.Object.FindFirstObjectByType<GameBootstrapper>();
            if (payer != null)
                Debug.Log($"[Balancing] MINE-WAIT Blue={payer.GetAiMineGoldWaits(TeamId.Blue)} " +
                          $"Red={payer.GetAiMineGoldWaits(TeamId.Red)}");
            s_collector.End();
        }

        // [D-4 2026-12-21] 옛 하네스 자체 70% 판정 함수 — 비활성화(주석). 사용자 테스트 통과 후 삭제.
        //   대체: MatchTimeJudgment.HasTileWinRatio / EvaluateCheckpoint (분모·경계 동일 — 보유×10 >= 전체×7).
        // /// <summary>전체 타일(중립 포함)의 70% 이상인가. 정확히 70%도 승리.</summary>
        // private static bool HasTileWinRatio(int ownedTiles, int totalTiles)
        // {
        //     if (totalTiles <= 0 || ownedTiles < 0) return false;
        //     return ownedTiles * 10 >= totalTiles * 7;
        // }

        /// <summary>판정 함수가 돌려준 팀을 기록용 문자열로(Blue / Red / 그 밖 = Draw).</summary>
        private static string TeamName(TeamId team)
        {
            return team == TeamId.Blue ? "Blue" : team == TeamId.Red ? "Red" : "Draw";
        }

        private static void EndByHarness(BalancingMatchRecord record, string winner, string reason, double elapsed)
        {
            record.Winner = winner;
            record.EndReason = reason;
            record.DurationGameSec = elapsed;
            // 게임 쪽 상태도 종료로 잠근다 (결과 UI 표시 + timeScale 0).
            // 수집기는 EndReason이 이미 있어 이 이벤트로 덮어쓰지 않는다.
            TeamId winnerTeam = winner == "Blue" ? TeamId.Blue
                : winner == "Red" ? TeamId.Red : TeamId.Neutral;
            GameEvents.OnGameEnd.OnNext(new GameEndEvent(winnerTeam));
        }

        private static void EvaluateForced(BalancingMatchRecord record, double elapsed)
        {
            var services = GameServicesLocator.Current;
            var grid = services?.GetGrid();
            int blueTiles = grid != null ? grid.CountTilesOwnedBy(TeamId.Blue) : 0;
            int redTiles = grid != null ? grid.CountTilesOwnedBy(TeamId.Red) : 0;
            int blueCastleHp = CastleHp(services, TeamId.Blue, out _);
            int redCastleHp = CastleHp(services, TeamId.Red, out _);
            int blueGold = services?.GetResource()?.GetGold(TeamId.Blue) ?? 0;
            int redGold = services?.GetResource()?.GetGold(TeamId.Red) ?? 0;
            int blueKills = record.DiedRed;
            int redKills = record.DiedBlue;

            // [D-4 2026-12-21] 옛 하네스 자체 강제 판정 비교 — 비활성화(주석). 사용자 테스트 통과 후 삭제.
            //   아래 MatchTimeJudgment.EvaluateForced 가 같은 순서(타일 → 성 HP → 골드 → 킬 → 무승부)다.
            // if (blueTiles != redTiles)
            //     EndByHarness(record, blueTiles > redTiles ? "Blue" : "Red", "ForcedTiles", elapsed);
            // else if (blueCastleHp != redCastleHp)
            //     EndByHarness(record, blueCastleHp > redCastleHp ? "Blue" : "Red", "ForcedCastleHp", elapsed);
            // else if (blueGold != redGold)
            //     EndByHarness(record, blueGold > redGold ? "Blue" : "Red", "ForcedGold", elapsed);
            // else if (blueKills != redKills)
            //     EndByHarness(record, blueKills > redKills ? "Blue" : "Red", "ForcedKills", elapsed);
            // else
            //     EndByHarness(record, "Draw", "Draw", elapsed);

            // 비교할 값 모으기는 하네스가 하고(값을 어디서 읽는지는 하네스 사정), 「누가 이겼나」는
            // 게임의 판정 함수가 정한다 — 실제 멀티 규칙이 바뀌면 여기에도 자동으로 반영된다.
            var blueStats = new MatchTimeJudgment.ForcedJudgmentStats(blueTiles, blueCastleHp, blueGold, blueKills);
            var redStats = new MatchTimeJudgment.ForcedJudgmentStats(redTiles, redCastleHp, redGold, redKills);
            TeamId winner = MatchTimeJudgment.EvaluateForced(blueStats, redStats,
                out MatchTimeJudgment.ForcedCriterion criterion);
            EndByHarness(record, TeamName(winner), ForcedReason(criterion), elapsed);
        }

        /// <summary>
        /// 강제 판정 기준을 종전 하네스의 종료 사유 문자열로 바꾼다(결과 파일 형식 유지).
        /// 모든 기준이 동률이면 종전처럼 "Draw".
        /// </summary>
        private static string ForcedReason(MatchTimeJudgment.ForcedCriterion criterion)
        {
            switch (criterion)
            {
                case MatchTimeJudgment.ForcedCriterion.Tiles: return "ForcedTiles";
                case MatchTimeJudgment.ForcedCriterion.CastleHp: return "ForcedCastleHp";
                case MatchTimeJudgment.ForcedCriterion.Gold: return "ForcedGold";
                case MatchTimeJudgment.ForcedCriterion.Kills: return "ForcedKills";
                default: return "Draw";
            }
        }

        // ====================================================================
        // 스냅샷
        // ====================================================================

        private static int CastleHp(IGameServices services, TeamId team, out int maxHp)
        {
            maxHp = 0;
            var placement = services?.GetBuildingPlacement();
            if (placement == null) return 0;
            foreach (var kvp in placement.Buildings)
            {
                var b = kvp.Value;
                if (b.Team == team && b.Type == BuildingType.Castle)
                {
                    maxHp = b.MaxHp;
                    return b.Hp;
                }
            }
            return 0;
        }

        private static int AliveUnits(IGameServices services, TeamId team)
        {
            var spawn = services?.GetUnitSpawn();
            if (spawn == null) return 0;
            int count = 0;
            foreach (var kvp in spawn.Units)
                if (kvp.Value.Team == team && kvp.Value.IsAlive) count++;
            return count;
        }

        private static void TakeSample(BalancingMatchRecord record, double t)
        {
            var services = GameServicesLocator.Current;
            var grid = services?.GetGrid();
            record.Samples.Add(new BalancingSample
            {
                T = t,
                TilesBlue = grid != null ? grid.CountTilesOwnedBy(TeamId.Blue) : 0,
                TilesRed = grid != null ? grid.CountTilesOwnedBy(TeamId.Red) : 0,
                GoldBlue = services?.GetResource()?.GetGold(TeamId.Blue) ?? 0,
                GoldRed = services?.GetResource()?.GetGold(TeamId.Red) ?? 0,
                UnitsBlue = AliveUnits(services, TeamId.Blue),
                UnitsRed = AliveUnits(services, TeamId.Red),
                CastleHpBlue = CastleHp(services, TeamId.Blue, out int maxBlue),
                CastleHpRed = CastleHp(services, TeamId.Red, out int maxRed),
                CastleMaxHpBlue = maxBlue,
                CastleMaxHpRed = maxRed,
            });
        }

        /// <summary>정해진 시각 t 의 양 팀 타일 수를 프로브 목록에 남긴다.</summary>
        private static void TakeProbe(BalancingMatchRecord record, double t)
        {
            var grid = GameServicesLocator.Current?.GetGrid();
            record.Probes.Add(new BalancingProbe
            {
                T = t,
                TilesBlue = grid != null ? grid.CountTilesOwnedBy(TeamId.Blue) : 0,
                TilesRed = grid != null ? grid.CountTilesOwnedBy(TeamId.Red) : 0,
            });
        }

        private static void TakeFinalSnapshot(BalancingMatchRecord record)
        {
            var services = GameServicesLocator.Current;
            var grid = services?.GetGrid();
            record.TotalTiles = grid != null ? grid.Tiles.Count : 0;
            record.FinalTilesBlue = grid != null ? grid.CountTilesOwnedBy(TeamId.Blue) : 0;
            record.FinalTilesRed = grid != null ? grid.CountTilesOwnedBy(TeamId.Red) : 0;
            record.FinalTilesNeutral = grid != null ? grid.CountTilesOwnedBy(TeamId.Neutral) : 0;
            record.FinalGoldBlue = services?.GetResource()?.GetGold(TeamId.Blue) ?? 0;
            record.FinalGoldRed = services?.GetResource()?.GetGold(TeamId.Red) ?? 0;
            record.FinalCastleHpBlue = CastleHp(services, TeamId.Blue, out int blueMax);
            record.FinalCastleMaxHpBlue = blueMax;
            record.FinalCastleHpRed = CastleHp(services, TeamId.Red, out int redMax);
            record.FinalCastleMaxHpRed = redMax;
            record.FinalUnitsBlue = AliveUnits(services, TeamId.Blue);
            record.FinalUnitsRed = AliveUnits(services, TeamId.Red);
            var pop = services?.GetPopulation();
            if (pop != null)
            {
                record.FinalPopUsedBlue = pop.GetUsedPopulation(TeamId.Blue);
                record.FinalPopMaxBlue = pop.GetMaxPopulation(TeamId.Blue);
                record.FinalPopUsedRed = pop.GetUsedPopulation(TeamId.Red);
                record.FinalPopMaxRed = pop.GetMaxPopulation(TeamId.Red);
            }
        }

        // ====================================================================
        // 결과 파일
        // ====================================================================

        private static string LogsDir()
        {
            string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Logs"));
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>결과 폴더(프로젝트/Logs) 경로. 비교 도구(BalancingHarnessCompare)도 같은 폴더를 쓴다.</summary>
        public static string LogsDirPublic()
        {
            return LogsDir();
        }

        private static void PrepareOutputFiles()
        {
            string dir = LogsDir();
            File.WriteAllText(Path.Combine(dir, s_outName + ".jsonl"), "");
            File.WriteAllText(Path.Combine(dir, s_outName + ".csv"),
                "index,blueRace,redRace,mapSeed,neutralMineCount,initialGold,blueScenarioIndex,blueScenario,redScenarioIndex,redScenario," +
                "timeScale,winner,endReason,durationGameSec,durationRealSec,firstCombatSec,firstDamageSec,firstDeathSec," +
                "producedBlue,producedRed,diedBlue,diedRed,buildingsPlacedBlue,buildingsPlacedRed," +
                "finalTilesBlue,finalTilesRed,totalTiles,finalGoldBlue,finalGoldRed,castleHpBlue,castleHpRed" +
                // 2026-12-21 추가 열(기존 열 뒤에만 붙임)
                ",preset,matchKey,conceptCombo,sideSwapped,sampleSec," +
                "reversalA,reversalAHalf,reversalB,reversalC,reversalD,reversalDLeadChanges" +
                // 2026-12-23 추가 열(맨 끝): 실제로 준 시작 골드
                ",startingGoldUsed\n");
            // 유닛 이동 기록 파일은 기록을 켰을 때만 만든다(껐을 때는 새 파일이 생기지 않는다).
            if (s_unitLogSec.HasValue) File.WriteAllText(UnitLogPath(), "");
        }

        /// <summary>유닛 이동 기록 파일 경로(Logs/&lt;out&gt;-units.jsonl).</summary>
        private static string UnitLogPath()
        {
            return Path.Combine(LogsDir(), s_outName + "-units.jsonl");
        }

        private static void FinishRecord(BalancingMatchRecord record)
        {
            // 2026-12-21: 역전 후보 값은 최종 스냅샷까지 끝난 뒤 계산해 파일에 함께 쓴다.
            BalancingReversal.Compute(record, s_metrics);
            s_records.Add(record);
            string dir = LogsDir();
            // 이동 기록을 기존 jsonl 줄보다 먼저 쓴다. 실행이 그 사이에 끊겨도 jsonl 에 있는 판은 이동 기록이 반드시 있다.
            s_collector.UnitLog?.Write(UnitLogPath(), record, SpecLine(record.Spec));
            File.AppendAllText(Path.Combine(dir, s_outName + ".jsonl"), RecordToJson(record) + "\n");
            File.AppendAllText(Path.Combine(dir, s_outName + ".csv"), RecordToCsv(record) + "\n");
            Debug.Log($"[Balancing] Done {record.Index + 1}/{s_specs.Count} " +
                      $"{record.Spec.BlueRace} vs {record.Spec.RedRace} seed={record.Spec.MapSeed} " +
                      $"winner={record.Winner} reason={record.EndReason} " +
                      $"gameSec={record.DurationGameSec:F1} realSec={record.DurationRealSec:F1}");
        }

        private static void WriteFinalFiles(string note)
        {
            try
            {
                string dir = LogsDir();
                var sb = new StringBuilder();
                sb.Append("{\n");
                sb.Append($"  \"runStartedAt\": \"{s_runStartedAt}\",\n");
                sb.Append($"  \"note\": {(note == null ? "null" : "\"" + Escape(note) + "\"")},\n");
                sb.Append($"  \"timeScale\": {F(s_timeScale)},\n");
                sb.Append($"  \"checkpointSec\": {F(s_checkpointSec)},\n");
                sb.Append($"  \"forcedSec\": {F(s_forcedSec)},\n");
                sb.Append("  \"difficulty\": \"Normal\",\n");
                sb.Append("  \"startingGoldNote\": \"Map InitialGold = 800 - 100 * neutralMineCount (200-700)\",\n");
                sb.Append($"  \"plannedMatches\": {s_specs.Count},\n");
                sb.Append($"  \"completedMatches\": {s_records.Count},\n");
                // 2026-12-21 추가 메타: 목록 규칙·지표 설정·판정 함수 출처·재현용 목록
                sb.Append("  \"harnessRev\": 2,\n");
                sb.Append($"  \"preset\": \"{Escape(s_presetName)}\",\n");
                sb.Append($"  \"perCombo\": {s_perCombo},\n");
                sb.Append($"  \"seedBase\": {s_seedBase},\n");
                sb.Append($"  \"listRule\": \"{Escape(ListRuleText())}\",\n");
                sb.Append($"  \"sampleSec\": {F(s_metrics.SampleSec)},\n");
                sb.Append($"  \"metricSettings\": \"{Escape(s_metrics.Describe())}\",\n");
                sb.Append("  \"timeJudgment\": \"MatchTimeJudgment.EvaluateCheckpoint/EvaluateForced (harness game clock)\",\n");
                sb.Append($"  \"runRealSecTotal\": {F(EditorApplication.timeSinceStartup - s_runStartEditorSec)},\n");
                sb.Append($"  \"replaySpec\": \"{Escape(ReplaySpec())}\",\n");
                // 2026-12-23 추가 메타: 덮어쓴 시작 골드(null = 덮어쓰지 않음, 위 startingGoldNote 규칙 그대로).
                sb.Append($"  \"startingGoldOverride\": {(s_startingGoldOverride.HasValue ? StartingGoldOverrideText() : "null")},\n");
                sb.Append("  \"matches\": [\n");
                for (int i = 0; i < s_records.Count; i++)
                {
                    sb.Append("    ").Append(RecordToJson(s_records[i]));
                    sb.Append(i + 1 < s_records.Count ? ",\n" : "\n");
                }
                sb.Append("  ]\n}\n");
                File.WriteAllText(Path.Combine(dir, s_outName + ".json"), sb.ToString());
                File.WriteAllText(Path.Combine(dir, s_outName + "-summary.txt"), BuildSummary(note));
            }
            catch (Exception e)
            {
                Debug.LogError("[Balancing] WriteFinalFiles failed: " + e);
            }
        }

        private static string BuildSummary(string note)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Balancing harness run {s_runStartedAt} timeScale={s_timeScale} " +
                          $"checkpoint={s_checkpointSec}s forced={s_forcedSec}s difficulty=Normal");
            sb.AppendLine("Starting gold: map InitialGold (800-100*neutral mines, 200-700). AI uses concept scenarios with skills.");
            if (note != null) sb.AppendLine("NOTE: " + note);
            sb.AppendLine($"Matches completed {s_records.Count}/{s_specs.Count}");
            sb.AppendLine();

            var combos = new Dictionary<string, int[]>();
            var reasons = new Dictionary<string, int>();
            double durationSum = 0;
            foreach (var r in s_records)
            {
                string key = $"{r.Spec.BlueRace} vs {r.Spec.RedRace}";
                if (!combos.TryGetValue(key, out int[] c))
                {
                    c = new int[5]; // n, blueWins, redWins, draws, other
                    combos[key] = c;
                }
                c[0]++;
                if (r.Winner == "Blue") c[1]++;
                else if (r.Winner == "Red") c[2]++;
                else if (r.Winner == "Draw") c[3]++;
                else c[4]++;
                reasons.TryGetValue(r.EndReason, out int rc);
                reasons[r.EndReason] = rc + 1;
                durationSum += r.DurationGameSec;
            }

            foreach (var kvp in combos)
            {
                int[] c = kvp.Value;
                sb.AppendLine($"{kvp.Key}: n={c[0]} Blue {c[1]} / Red {c[2]} / Draw {c[3]} / Other {c[4]}");
            }
            sb.AppendLine();
            foreach (var kvp in reasons)
                sb.AppendLine($"EndReason {kvp.Key}: {kvp.Value}");
            if (s_records.Count > 0)
                sb.AppendLine($"Avg duration gameSec={durationSum / s_records.Count:F1}");

            // 2026-12-21: 위 기존 줄은 그대로 두고, 새 지표는 뒤에만 붙인다.
            sb.AppendLine();
            sb.AppendLine($"MatchList preset={s_presetName} perCombo={s_perCombo} seedBase={s_seedBase} " +
                          $"planned={s_specs.Count} rule={ListRuleText().Replace(' ', '_')}");
            BalancingStats.AppendExtendedSummary(sb, s_records, s_metrics,
                EditorApplication.timeSinceStartup - s_runStartEditorSec);
            AppendStartingGoldSummary(sb);
            return sb.ToString();
        }

        /// <summary>
        /// 요약 맨 끝에 시작 골드 덮어쓰기 여부와 실제로 준 값을 적는다(2026-12-23 추가).
        /// 요약 앞쪽의 「Starting gold: map InitialGold」 줄은 예전 결과와의 비교를 위해 그대로 두므로,
        /// 덮어쓴 실행에서는 그 줄이 적용되지 않는다는 것을 여기서 분명히 밝힌다.
        /// </summary>
        private static void AppendStartingGoldSummary(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine(s_startingGoldOverride.HasValue
                ? $"StartingGoldOverride: {StartingGoldOverrideText()} (OVERRIDDEN by {StartingGoldArg} - the map InitialGold line above was NOT used)"
                : "StartingGoldOverride: none (map InitialGold used)");

            // 실제로 준 골드별 경기 수. 덮어썼다면 한 값만 나와야 한다.
            var counts = new SortedDictionary<int, int>();
            foreach (var r in s_records)
            {
                counts.TryGetValue(r.StartingGoldUsed, out int n);
                counts[r.StartingGoldUsed] = n + 1;
            }
            foreach (var kvp in counts)
                sb.AppendLine($"startingGoldUsed {kvp.Key}: n={kvp.Value}");
        }

        /// <summary>현재 목록 규칙을 한 줄로 설명한다(결과 파일에 남겨 재현 근거로 쓴다).</summary>
        private static string ListRuleText()
        {
            switch (s_presetName)
            {
                case "cross":
                    return $"cross: pairs(H-S,H-T,S-T) x concept combos(same0..3, next c->(c+1)%4) x perCombo={s_perCombo} " +
                           $"x side swap; seed=seedBase({s_seedBase})+combo*perCombo+rep";
                case "mirror":
                    return $"mirror: 3 mirror races x perCombo={s_perCombo}; seed=seedBase({s_seedBase})+i; concept=i%4";
                case "baseline":
                    return $"baseline: 9 directed race pairs x perCombo={s_perCombo}; seed=seedBase({s_seedBase})+i; concept=i%4";
                default:
                    return "spec: explicit -balancingSpec list (see replaySpec)";
            }
        }

        private static string F(double v)
        {
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string Escape(string s)
        {
            return s == null ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string DictToJson(Dictionary<string, int> dict)
        {
            var sb = new StringBuilder("{");
            bool first = true;
            var keys = new List<string>(dict.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys)
            {
                if (!first) sb.Append(",");
                first = false;
                sb.Append($"\"{k}\":{dict[k]}");
            }
            sb.Append("}");
            return sb.ToString();
        }

        private static string RecordToJson(BalancingMatchRecord r)
        {
            var sb = new StringBuilder();
            sb.Append("{");
            sb.Append($"\"index\":{r.Index},");
            sb.Append($"\"blueRace\":\"{r.Spec.BlueRace}\",\"redRace\":\"{r.Spec.RedRace}\",");
            sb.Append($"\"mapSeed\":{r.Spec.MapSeed},\"actualMapSeed\":{r.ActualMapSeed},");
            sb.Append($"\"neutralMineCount\":{r.NeutralMineCount},\"initialGold\":{r.InitialGold},");
            sb.Append($"\"blueScenarioIndex\":{r.Spec.BlueScenarioIndex},\"blueScenario\":\"{Escape(r.BlueScenarioName)}\",");
            sb.Append($"\"redScenarioIndex\":{r.Spec.RedScenarioIndex},\"redScenario\":\"{Escape(r.RedScenarioName)}\",");
            sb.Append($"\"timeScale\":{F(r.TimeScale)},");
            sb.Append($"\"winner\":\"{r.Winner}\",\"endReason\":\"{r.EndReason}\",");
            sb.Append($"\"durationGameSec\":{F(r.DurationGameSec)},\"durationRealSec\":{F(r.DurationRealSec)},");
            sb.Append($"\"firstCombatSec\":{F(r.FirstCombatSec)},\"firstDamageSec\":{F(r.FirstDamageSec)},\"firstDeathSec\":{F(r.FirstDeathSec)},");
            sb.Append($"\"producedBlue\":{r.ProducedBlue},\"producedRed\":{r.ProducedRed},");
            sb.Append($"\"diedBlue\":{r.DiedBlue},\"diedRed\":{r.DiedRed},");
            sb.Append($"\"buildingsPlacedBlue\":{r.BuildingsPlacedBlue},\"buildingsPlacedRed\":{r.BuildingsPlacedRed},");
            sb.Append($"\"buildingsDiedBlue\":{r.BuildingsDiedBlue},\"buildingsDiedRed\":{r.BuildingsDiedRed},");
            sb.Append($"\"producedByTypeBlue\":{DictToJson(r.ProducedByTypeBlue)},");
            sb.Append($"\"producedByTypeRed\":{DictToJson(r.ProducedByTypeRed)},");
            sb.Append($"\"diedByTypeBlue\":{DictToJson(r.DiedByTypeBlue)},");
            sb.Append($"\"diedByTypeRed\":{DictToJson(r.DiedByTypeRed)},");
            sb.Append($"\"buildingsPlacedByTypeBlue\":{DictToJson(r.BuildingsPlacedByTypeBlue)},");
            sb.Append($"\"buildingsPlacedByTypeRed\":{DictToJson(r.BuildingsPlacedByTypeRed)},");
            sb.Append($"\"finalTilesBlue\":{r.FinalTilesBlue},\"finalTilesRed\":{r.FinalTilesRed},");
            sb.Append($"\"finalTilesNeutral\":{r.FinalTilesNeutral},\"totalTiles\":{r.TotalTiles},");
            sb.Append($"\"finalGoldBlue\":{r.FinalGoldBlue},\"finalGoldRed\":{r.FinalGoldRed},");
            sb.Append($"\"castleHpBlue\":{r.FinalCastleHpBlue},\"castleMaxHpBlue\":{r.FinalCastleMaxHpBlue},");
            sb.Append($"\"castleHpRed\":{r.FinalCastleHpRed},\"castleMaxHpRed\":{r.FinalCastleMaxHpRed},");
            sb.Append($"\"finalUnitsBlue\":{r.FinalUnitsBlue},\"finalUnitsRed\":{r.FinalUnitsRed},");
            sb.Append($"\"popUsedBlue\":{r.FinalPopUsedBlue},\"popMaxBlue\":{r.FinalPopMaxBlue},");
            sb.Append($"\"popUsedRed\":{r.FinalPopUsedRed},\"popMaxRed\":{r.FinalPopMaxRed},");
            sb.Append($"\"checkpointTilesBlue\":{r.CheckpointTilesBlue},\"checkpointTilesRed\":{r.CheckpointTilesRed},");
            sb.Append($"\"avgDeltaTime\":{r.AvgDeltaTime.ToString("0.0000", CultureInfo.InvariantCulture)},\"frames\":{r.Frames},");
            sb.Append($"\"error\":{(r.Error == null ? "null" : "\"" + Escape(r.Error) + "\"")},");
            sb.Append("\"samples\":[");
            for (int i = 0; i < r.Samples.Count; i++)
            {
                var s = r.Samples[i];
                if (i > 0) sb.Append(",");
                sb.Append($"{{\"t\":{F(s.T)},\"tilesBlue\":{s.TilesBlue},\"tilesRed\":{s.TilesRed}," +
                          $"\"goldBlue\":{s.GoldBlue},\"goldRed\":{s.GoldRed}," +
                          $"\"unitsBlue\":{s.UnitsBlue},\"unitsRed\":{s.UnitsRed}," +
                          $"\"castleHpBlue\":{s.CastleHpBlue},\"castleHpRed\":{s.CastleHpRed}," +
                          // 2026-12-21 추가 키(기존 키 뒤)
                          $"\"castleMaxHpBlue\":{s.CastleMaxHpBlue},\"castleMaxHpRed\":{s.CastleMaxHpRed}}}");
            }
            sb.Append("]");

            // ── 2026-12-21 추가 키: 기존 키(samples 까지) 뒤에만 붙인다 ──
            sb.Append($",\"harnessRev\":2,\"preset\":\"{Escape(r.Spec.Preset ?? "spec")}\",");
            sb.Append($"\"matchKey\":\"{Escape(r.Spec.MatchKey)}\",\"specLine\":\"{SpecLine(r.Spec)}\",");
            sb.Append($"\"conceptCombo\":\"{Escape(r.Spec.ConceptCombo)}\",\"sideSwapped\":{(r.Spec.SideSwapped ? "true" : "false")},");
            sb.Append($"\"sampleSec\":{F(r.SampleSec)},");
            sb.Append("\"probes\":[");
            for (int i = 0; i < r.Probes.Count; i++)
            {
                var p = r.Probes[i];
                if (i > 0) sb.Append(",");
                sb.Append($"{{\"t\":{F(p.T)},\"tilesBlue\":{p.TilesBlue},\"tilesRed\":{p.TilesRed}}}");
            }
            sb.Append("],");
            sb.Append($"\"endCategory\":\"{BalancingStats.EndCategory(r.EndReason)}\",");
            sb.Append($"\"reversalA\":{Tri(r.ReversalA)},\"reversalALeadTilesBlueMinusRed\":{r.ReversalALeadTiles},");
            sb.Append($"\"reversalAHalf\":{Tri(r.ReversalAHalf)},\"reversalAHalfSampleT\":{F(r.ReversalAHalfT)},");
            sb.Append($"\"reversalB\":{Tri(r.ReversalB)},\"reversalBMaxWinnerDeficitTiles\":{r.ReversalBMaxWinnerDeficitTiles},");
            sb.Append($"\"reversalC\":{Tri(r.ReversalC)},\"reversalCMaxWinnerDeficitPct\":{F(r.ReversalCMaxWinnerDeficitPct)},");
            sb.Append($"\"reversalD\":{Tri(r.ReversalD)},\"reversalDLeadChanges\":{r.ReversalDLeadChanges}");
            // 2026-12-23 추가 키(맨 뒤): 실제로 준 시작 골드. 앞쪽 initialGold 는 맵의 원래 값이다.
            sb.Append($",\"startingGoldUsed\":{r.StartingGoldUsed}");
            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>1/0/-1 값을 JSON true/false/null 로.</summary>
        private static string Tri(int v)
        {
            return v == 1 ? "true" : v == 0 ? "false" : "null";
        }

        /// <summary>1/0/-1 값을 CSV true/false/NA 로.</summary>
        private static string TriCsv(int v)
        {
            return v == 1 ? "true" : v == 0 ? "false" : "NA";
        }

        private static string RecordToCsv(BalancingMatchRecord r)
        {
            return string.Join(",", new[]
            {
                r.Index.ToString(CultureInfo.InvariantCulture),
                r.Spec.BlueRace.ToString(), r.Spec.RedRace.ToString(),
                r.Spec.MapSeed.ToString(CultureInfo.InvariantCulture),
                r.NeutralMineCount.ToString(CultureInfo.InvariantCulture),
                r.InitialGold.ToString(CultureInfo.InvariantCulture),
                r.Spec.BlueScenarioIndex.ToString(CultureInfo.InvariantCulture),
                Escape(r.BlueScenarioName),
                r.Spec.RedScenarioIndex.ToString(CultureInfo.InvariantCulture),
                Escape(r.RedScenarioName),
                F(r.TimeScale), r.Winner, r.EndReason,
                F(r.DurationGameSec), F(r.DurationRealSec),
                F(r.FirstCombatSec), F(r.FirstDamageSec), F(r.FirstDeathSec),
                r.ProducedBlue.ToString(), r.ProducedRed.ToString(),
                r.DiedBlue.ToString(), r.DiedRed.ToString(),
                r.BuildingsPlacedBlue.ToString(), r.BuildingsPlacedRed.ToString(),
                r.FinalTilesBlue.ToString(), r.FinalTilesRed.ToString(), r.TotalTiles.ToString(),
                r.FinalGoldBlue.ToString(), r.FinalGoldRed.ToString(),
                r.FinalCastleHpBlue.ToString(), r.FinalCastleHpRed.ToString(),
                // 2026-12-21 추가 열(기존 열 뒤)
                Escape(r.Spec.Preset ?? "spec"), Escape(r.Spec.MatchKey), Escape(r.Spec.ConceptCombo),
                r.Spec.SideSwapped ? "true" : "false", F(r.SampleSec),
                TriCsv(r.ReversalA), TriCsv(r.ReversalAHalf), TriCsv(r.ReversalB),
                TriCsv(r.ReversalC), TriCsv(r.ReversalD),
                r.ReversalDLeadChanges.ToString(CultureInfo.InvariantCulture),
                // 2026-12-23 추가 열(맨 끝)
                r.StartingGoldUsed.ToString(CultureInfo.InvariantCulture),
            });
        }
    }
}
