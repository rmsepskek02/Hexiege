// ============================================================================
// BalancingHarnessStats.cs
// [밸런싱] 자동 대전 하네스의 「측정 지표 계산」과 「두 실행 비교」 모음.
// (2026-12-21 밸런싱 측정 방식 개선 1단계 — Task 04_35 Plan 2절 1-1~1-6)
//
// [초급자용 설명 — 이 파일이 왜 따로 있는가]
//   BalancingHarness.cs 는 「경기를 돌리고 숫자를 모으는」 일을 한다.
//   이 파일은 모인 숫자로 「승률의 오차 범위」「경기 길이 분포」「역전 후보
//   지표」「진영 격차」「실행 시간」을 계산해 요약 파일(summary)에 적는다.
//   계산만 하는 코드라 플레이 모드·씬과 무관하고, 같은 계산을 이미 끝난
//   결과 파일(jsonl) 두 개에 다시 적용해 비교할 수도 있다(아래 Compare).
//
// [여기서 쓰는 통계 용어 — 쉬운 말 풀이]
//   - 95% 신뢰구간(오차 범위): 「표본이 우연히 흔들려도 진짜 승률은 대략 이
//     범위 안에 있다」고 보는 구간. 경기 수가 적을수록 넓어진다.
//     · 윌슨(Wilson) 방식: 경기 수가 적거나 승률이 0%·100% 근처여도 구간이
//       0~100% 를 벗어나지 않는 계산법. 기본값으로 쓴다.
//     · 정규근사 반폭: ±1.96×√(p(1−p)/n). 예전 문서들이 쓴 「±12.25%p」 같은
//       값과 바로 비교하려고 함께 적는다(표본이 작으면 부정확).
//   - 분위수 p10/p25/p50/p75/p90: 경기 길이를 짧은 순으로 줄 세웠을 때
//     10%·25%·50%(=중앙값)·75%·90% 위치의 값. 계산법은 선형 보간
//     (엑셀 PERCENTILE.INC · numpy 기본값과 같은 방식)이다.
//
// [분모 규칙 — Plan 1-1, 사용자 결정 D-2 전 기본안]
//   승률은 「승부가 난 경기(Blue 승 또는 Red 승)」만 분모로 쓴다.
//   무승부(Draw)·시간 초과(Timeout)·오류(Error)·그 밖(None 등)은 분모에서
//   빼고 개수를 따로 적는다.
//
// 결과 파일 형식은 key=value 한 줄씩이다(사람도 읽고 스크립트로도 쉽게 자른다).
// Editor 전용(Tests/Editor) — 빌드에 들어가지 않는다. 게임 코드는 바꾸지 않는다.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hexiege.Domain;
using UnityEditor;
using UnityEngine;

namespace Hexiege.Tests
{
    /// <summary>
    /// 측정 지표 계산에 쓰는 설정값 묶음(모두 명령줄 인자로 바꿀 수 있다).
    /// 기본값은 「종전 출력과 같게」(샘플 60초) 또는 Plan 1-3 의 임시값이다.
    /// </summary>
    public sealed class BalancingMetricSettings
    {
        /// <summary>경기 중 상태 샘플 간격(게임 시간 초). -balancingSampleSec, 기본 60(종전과 동일).</summary>
        public double SampleSec = 60d;

        /// <summary>진영 격차(Red−Blue 타일)를 볼 시각 목록(초). -balancingSideGapTimes "30,60,120", 기본 60.</summary>
        public readonly List<double> SideGapTimes = new List<double> { 60d };

        /// <summary>역전 후보 A 의 고정 시각 T(초). -balancingReversalTSec, 기본 180(임시값 — D-1 에서 확정).</summary>
        public double ReversalTSec = 180d;

        /// <summary>역전 후보 B 의 타일 열세 기준 X칸. -balancingReversalTiles, 기본 5(임시값).</summary>
        public int ReversalTiles = 5;

        /// <summary>역전 후보 C 의 성 HP 비율 열세 기준 Z%p. -balancingReversalCastlePct, 기본 25(임시값).</summary>
        public double ReversalCastlePct = 25d;

        /// <summary>경기 길이 구간 경계(초, 오름차순). -balancingDurationBins "300,420,540,600".</summary>
        public readonly List<double> DurationBins = new List<double> { 300d, 420d, 540d, 600d };

        /// <summary>목표 구간 하한(초, 포함). -balancingTargetRange "420,540".</summary>
        public double TargetLowSec = 420d;

        /// <summary>목표 구간 상한(초, 미포함).</summary>
        public double TargetHighSec = 540d;

        /// <summary>
        /// 명령줄 인자에서 지표 설정을 읽는다. 잘못된 값은 버리고 기본값을 유지하며,
        /// 그 사실을 경고 로그로 남긴다(조용히 이상한 측정을 하지 않게).
        /// </summary>
        /// <param name="args">Environment.GetCommandLineArgs() 결과.</param>
        /// <returns>채워진 설정 객체.</returns>
        public static BalancingMetricSettings FromArgs(string[] args)
        {
            var s = new BalancingMetricSettings();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                string v = args[i + 1];
                switch (args[i])
                {
                    case "-balancingSampleSec":
                        if (TryParseDouble(v, out double sample) && sample > 0d) s.SampleSec = sample;
                        else Debug.LogWarning("[Balancing] -balancingSampleSec 값이 잘못됐다(양수 필요). 기본 60 사용: " + v);
                        break;
                    case "-balancingSideGapTimes":
                        ReplaceWithList(s.SideGapTimes, v, "-balancingSideGapTimes");
                        break;
                    case "-balancingReversalTSec":
                        if (TryParseDouble(v, out double t) && t > 0d) s.ReversalTSec = t;
                        break;
                    case "-balancingReversalTiles":
                        if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int x) && x > 0)
                            s.ReversalTiles = x;
                        break;
                    case "-balancingReversalCastlePct":
                        if (TryParseDouble(v, out double z) && z > 0d && z <= 100d) s.ReversalCastlePct = z;
                        break;
                    case "-balancingDurationBins":
                        ReplaceWithList(s.DurationBins, v, "-balancingDurationBins");
                        break;
                    case "-balancingTargetRange":
                        var range = new List<double>();
                        ReplaceWithList(range, v, "-balancingTargetRange");
                        if (range.Count == 2 && range[0] < range[1])
                        {
                            s.TargetLowSec = range[0];
                            s.TargetHighSec = range[1];
                        }
                        else Debug.LogWarning("[Balancing] -balancingTargetRange 는 \"하한,상한\" 두 값이어야 한다: " + v);
                        break;
                }
            }
            return s;
        }

        /// <summary>쉼표 목록을 읽어 오름차순·중복 제거 목록으로 바꾼다. 하나도 못 읽으면 기존 목록 유지.</summary>
        private static void ReplaceWithList(List<double> target, string text, string argName)
        {
            var parsed = new List<double>();
            foreach (string part in text.Split(','))
            {
                if (TryParseDouble(part.Trim(), out double d) && d > 0d && !parsed.Contains(d)) parsed.Add(d);
            }
            if (parsed.Count == 0)
            {
                Debug.LogWarning($"[Balancing] {argName} 값을 읽지 못했다. 기본값 유지: {text}");
                return;
            }
            parsed.Sort();
            target.Clear();
            target.AddRange(parsed);
        }

        private static bool TryParseDouble(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        /// <summary>
        /// 경기 중 「정확한 시각의 타일 수」를 따로 재야 하는 시각 목록(프로브).
        /// 진영 격차 시각들 + 역전 후보 A 의 T 를 합쳐 오름차순으로 돌려준다.
        /// (샘플 간격과 무관하게 이 시각들은 반드시 한 번씩 잰다.)
        /// </summary>
        public List<double> ProbeTimes()
        {
            var list = new List<double>(SideGapTimes);
            if (!list.Contains(ReversalTSec)) list.Add(ReversalTSec);
            list.Sort();
            return list;
        }

        /// <summary>요약 파일·json 메타에 적을 설정 한 줄 설명.</summary>
        public string Describe()
        {
            return $"sampleSec={BalancingStats.F(SampleSec)} sideGapTimes={JoinList(SideGapTimes)} " +
                   $"reversalTSec={BalancingStats.F(ReversalTSec)} reversalTiles={ReversalTiles} " +
                   $"reversalCastlePct={BalancingStats.F(ReversalCastlePct)} durationBins={JoinList(DurationBins)} " +
                   $"targetRange={BalancingStats.F(TargetLowSec)}_{BalancingStats.F(TargetHighSec)}";
        }

        /// <summary>숫자 목록을 "a,b,c" 로 만든다.</summary>
        public static string JoinList(List<double> list)
        {
            var parts = new string[list.Count];
            for (int i = 0; i < list.Count; i++) parts[i] = BalancingStats.F(list[i]);
            return string.Join(",", parts);
        }
    }

    /// <summary>
    /// 역전 「후보」 지표 계산(Plan 1-3). 「역전」의 정의가 아직 정해지지 않았으므로
    /// (사용자 결정 D-1 미결) 네 가지 후보를 모두 계산한다. 어느 것도 「역전율」로
    /// 부르지 않는다 — 결과를 본 뒤 사용자가 고른다.
    ///
    /// 값 표기: 1 = 해당(예), 0 = 비해당(아니오), -1 = 판정 불가(NA).
    /// 판정 불가 예: 무승부·오류 경기, 경기가 T 전에 끝남, 그 시점에 타일이 동률.
    ///
    /// 「관측 지점」 = 샘플(samples, 샘플 간격마다) + 경기 끝 최종 스냅샷.
    /// 샘플 간격이 길수록 짧은 경기의 판정이 거칠어진다 → -balancingSampleSec 로 줄일 수 있다.
    /// </summary>
    public static class BalancingReversal
    {
        /// <summary>
        /// 한 경기 기록의 역전 후보 A·A(절반)·B·C·D 값을 계산해 기록에 채운다.
        /// 경기 종료 후(최종 스냅샷까지 끝난 뒤) 한 번 부른다. 비교 도구도 같은 함수를 쓴다.
        /// </summary>
        /// <param name="r">계산할 경기 기록.</param>
        /// <param name="s">기준값(T·X·Z) 설정.</param>
        public static void Compute(BalancingMatchRecord r, BalancingMetricSettings s)
        {
            r.ReversalA = r.ReversalAHalf = r.ReversalB = r.ReversalC = r.ReversalD = -1;
            r.ReversalALeadTiles = 0;
            r.ReversalAHalfT = -1d;
            r.ReversalBMaxWinnerDeficitTiles = 0;
            r.ReversalCMaxWinnerDeficitPct = 0d;
            r.ReversalDLeadChanges = 0;

            bool decided = r.Winner == "Blue" || r.Winner == "Red";
            bool blueWon = r.Winner == "Blue";
            List<Observation> obs = BuildObservations(r);

            // ── 후보 D: 타일 리드(앞선 쪽)가 한 번 이상 바뀌었는가 ──
            //   동률(0)인 관측은 건너뛰고, 직전 「앞선 쪽」과 부호가 달라질 때마다 1회로 센다.
            //   승패와 무관한 지표라 오류가 아닌 모든 경기에서 값을 남긴다(집계는 승부 난 경기만).
            if (r.Winner != "Error" && obs.Count > 0)
            {
                int prevSign = 0, changes = 0;
                foreach (var o in obs)
                {
                    int sign = Math.Sign(o.TilesBlue - o.TilesRed);
                    if (sign == 0) continue;
                    if (prevSign != 0 && sign != prevSign) changes++;
                    prevSign = sign;
                }
                r.ReversalDLeadChanges = changes;
                r.ReversalD = changes >= 1 ? 1 : 0;
            }

            if (!decided) return; // A·B·C 는 「누가 이겼는가」가 있어야 계산된다.

            // ── 후보 A: 고정 시각 T 에 타일이 많던 쪽이 졌는가 ──
            //   T 시각 프로브(경기 중 따로 잰 정확한 시각 값)를 쓴다.
            foreach (var p in r.Probes)
            {
                if (Math.Abs(p.T - s.ReversalTSec) > 1e-6) continue;
                int lead = p.TilesBlue - p.TilesRed; // + = Blue 리드
                r.ReversalALeadTiles = lead;
                if (lead != 0) r.ReversalA = (lead > 0) != blueWon ? 1 : 0;
                break;
            }

            // ── 후보 A(절반): 경기 시간 50% 지점에 타일이 많던 쪽이 졌는가 ──
            //   경기 길이는 끝나야 알 수 있으므로, 50% 이하 시각 중 가장 늦은 샘플을 쓴다(t=0 제외).
            double half = r.DurationGameSec * 0.5d;
            BalancingSample? halfSample = null;
            foreach (var smp in r.Samples)
                if (smp.T > 0d && smp.T <= half) halfSample = smp;
            if (halfSample.HasValue)
            {
                int lead = halfSample.Value.TilesBlue - halfSample.Value.TilesRed;
                r.ReversalAHalfT = halfSample.Value.T;
                if (lead != 0) r.ReversalAHalf = (lead > 0) != blueWon ? 1 : 0;
            }

            // ── 후보 B: 이긴 쪽이 한 번이라도 X칸 이상 타일 열세였는가 ──
            // ── 후보 C: 이긴 쪽이 한 번이라도 성 HP 비율이 Z%p 이상 낮았는가 ──
            int maxTileDeficit = 0;
            double maxCastleDeficitPct = 0d;
            foreach (var o in obs)
            {
                int winnerMinusLoser = blueWon ? o.TilesBlue - o.TilesRed : o.TilesRed - o.TilesBlue;
                if (-winnerMinusLoser > maxTileDeficit) maxTileDeficit = -winnerMinusLoser;
                if (o.HasCastleRatio)
                {
                    double winnerPct = blueWon ? o.CastlePctBlue : o.CastlePctRed;
                    double loserPct = blueWon ? o.CastlePctRed : o.CastlePctBlue;
                    if (loserPct - winnerPct > maxCastleDeficitPct) maxCastleDeficitPct = loserPct - winnerPct;
                }
            }
            r.ReversalBMaxWinnerDeficitTiles = maxTileDeficit;
            r.ReversalB = maxTileDeficit >= s.ReversalTiles ? 1 : 0;
            r.ReversalCMaxWinnerDeficitPct = maxCastleDeficitPct;
            r.ReversalC = maxCastleDeficitPct >= s.ReversalCastlePct - 1e-9 ? 1 : 0;
        }

        /// <summary>관측 지점 하나(타일 수와 성 HP 비율%).</summary>
        private struct Observation
        {
            public int TilesBlue, TilesRed;
            public bool HasCastleRatio;
            public double CastlePctBlue, CastlePctRed;
        }

        /// <summary>
        /// 샘플들 + 최종 스냅샷을 관측 지점 목록으로 만든다.
        /// 성이 파괴되면 성 건물이 사라져 최대 HP 가 0 으로 읽히므로,
        /// 「마지막으로 알던 최대 HP」를 이어 써서 비율 0% 로 계산한다.
        /// </summary>
        private static List<Observation> BuildObservations(BalancingMatchRecord r)
        {
            var list = new List<Observation>(r.Samples.Count + 1);
            int lastMaxBlue = 0, lastMaxRed = 0;
            foreach (var smp in r.Samples)
            {
                if (smp.CastleMaxHpBlue > 0) lastMaxBlue = smp.CastleMaxHpBlue;
                if (smp.CastleMaxHpRed > 0) lastMaxRed = smp.CastleMaxHpRed;
                list.Add(MakeObs(smp.TilesBlue, smp.TilesRed, smp.CastleHpBlue, smp.CastleHpRed, lastMaxBlue, lastMaxRed));
            }
            if (r.Winner != "Error")
            {
                if (r.FinalCastleMaxHpBlue > 0) lastMaxBlue = r.FinalCastleMaxHpBlue;
                if (r.FinalCastleMaxHpRed > 0) lastMaxRed = r.FinalCastleMaxHpRed;
                list.Add(MakeObs(r.FinalTilesBlue, r.FinalTilesRed, r.FinalCastleHpBlue, r.FinalCastleHpRed,
                    lastMaxBlue, lastMaxRed));
            }
            return list;
        }

        private static Observation MakeObs(int tb, int tr, int hpB, int hpR, int maxB, int maxR)
        {
            var o = new Observation { TilesBlue = tb, TilesRed = tr };
            if (maxB > 0 && maxR > 0)
            {
                o.HasCastleRatio = true;
                o.CastlePctBlue = 100d * Math.Max(0, hpB) / maxB;
                o.CastlePctRed = 100d * Math.Max(0, hpR) / maxR;
            }
            return o;
        }
    }

    /// <summary>
    /// 확장 요약(summary 뒤에 덧붙는 새 지표 줄들)을 만드는 통계 함수 모음.
    /// </summary>
    public static class BalancingStats
    {
        /// <summary>95% 신뢰구간의 z 값(정규분포 양쪽 2.5%).</summary>
        public const double Z95 = 1.96d;

        /// <summary>
        /// 윌슨 95% 신뢰구간. n=0 이면 false(NA).
        /// </summary>
        /// <param name="k">성공(승리) 수.</param>
        /// <param name="n">시행(경기) 수.</param>
        /// <param name="low">구간 하한(0~1).</param>
        /// <param name="high">구간 상한(0~1).</param>
        public static bool Wilson(int k, int n, out double low, out double high)
        {
            low = high = double.NaN;
            if (n <= 0) return false;
            double p = (double)k / n;
            double z2 = Z95 * Z95;
            double denom = 1d + z2 / n;
            double center = (p + z2 / (2d * n)) / denom;
            double halfWidth = Z95 * Math.Sqrt(p * (1d - p) / n + z2 / (4d * n * n)) / denom;
            low = Math.Max(0d, center - halfWidth);
            high = Math.Min(1d, center + halfWidth);
            return true;
        }

        /// <summary>정규근사 95% 반폭 ±1.96×√(p(1−p)/n). n=0 이면 NaN.</summary>
        public static double NormalHalfWidth(int k, int n)
        {
            if (n <= 0) return double.NaN;
            double p = (double)k / n;
            return Z95 * Math.Sqrt(p * (1d - p) / n);
        }

        /// <summary>
        /// 선형 보간 분위수(엑셀 PERCENTILE.INC · numpy 기본값과 같은 방식).
        /// sorted 는 오름차순 정렬돼 있어야 한다. 비어 있으면 NaN.
        /// </summary>
        public static double Quantile(List<double> sorted, double q)
        {
            if (sorted.Count == 0) return double.NaN;
            if (sorted.Count == 1) return sorted[0];
            double h = (sorted.Count - 1) * q;
            int lo = (int)Math.Floor(h);
            int hi = Math.Min(lo + 1, sorted.Count - 1);
            return sorted[lo] + (h - lo) * (sorted[hi] - sorted[lo]);
        }

        /// <summary>숫자를 짧은 문자열로(소수 셋째 자리까지, NaN 은 "NA").</summary>
        public static string F(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "NA";
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>비율을 소수 넷째 자리까지(NaN 은 "NA").</summary>
        public static string R(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "NA";
            return v.ToString("0.0000", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 승·패·제외 경기 수를 세는 상자. 승률 분모 = Wins + Losses (승부 난 경기).
        /// </summary>
        private sealed class WinTally
        {
            public int Wins, Losses, Draws, Timeouts, Errors, Others;
            public int Games => Wins + Losses;

            /// <summary>한 경기를 이 상자의 관점(관점 팀 = perspective)으로 센다.</summary>
            public void Add(string winner, string perspective)
            {
                if (winner == "Blue" || winner == "Red")
                {
                    if (winner == perspective) Wins++;
                    else Losses++;
                }
                else if (winner == "Draw") Draws++;
                else if (winner == "Timeout") Timeouts++;
                else if (winner == "Error") Errors++;
                else Others++;
            }

            /// <summary>key=value 꼴의 승률 필드(rate·윌슨 구간·정규 반폭·제외 수).</summary>
            public string Fields()
            {
                bool ok = Wilson(Wins, Games, out double lo, out double hi);
                double rate = Games > 0 ? (double)Wins / Games : double.NaN;
                return $"wins={Wins} games={Games} rate={R(rate)} " +
                       $"ci95Low={(ok ? R(lo) : "NA")} ci95High={(ok ? R(hi) : "NA")} " +
                       $"normalHalfWidth={R(NormalHalfWidth(Wins, Games))} " +
                       $"excludedDraw={Draws} excludedTimeout={Timeouts} excludedError={Errors} excludedOther={Others}";
            }
        }

        /// <summary>
        /// 확장 요약 전체를 sb 에 덧붙인다(기존 summary 줄 뒤에 붙는다 — 기존 줄은 그대로).
        /// </summary>
        /// <param name="sb">요약 문자열 버퍼.</param>
        /// <param name="records">완료된 경기 기록들.</param>
        /// <param name="s">지표 설정.</param>
        /// <param name="runRealSecTotal">실행 전체 실제 소요(초). 모르면 NaN(비교 도구).</param>
        public static void AppendExtendedSummary(StringBuilder sb, IList<BalancingMatchRecord> records,
            BalancingMetricSettings s, double runRealSecTotal)
        {
            sb.AppendLine();
            sb.AppendLine("=== Extended metrics (harnessRev=2, 2026-12-21 Task 04_35 stage 1) ===");
            sb.AppendLine("Settings " + s.Describe());
            sb.AppendLine("Denominator rule: win rates use decided matches only (Blue/Red winner); " +
                          "Draw/Timeout/Error/other are excluded and counted separately. CI = Wilson 95%.");
            AppendWinRates(sb, records);
            AppendDurations(sb, records, s);
            AppendReversals(sb, records, s);
            AppendSideGap(sb, records, s);
            AppendRunTime(sb, records, runRealSecTotal);
        }

        // ── 1-1 승률 + 95% 구간 ──────────────────────────────────────────

        private static bool IsMirror(BalancingMatchRecord r) => r.Spec.BlueRace == r.Spec.RedRace;

        private static void AppendWinRates(StringBuilder sb, IList<BalancingMatchRecord> records)
        {
            sb.AppendLine();
            sb.AppendLine("# Win rates (RaceWinRate/PairWinRate/ConceptWinRate use non-mirror matches only)");

            // 종족별: 미러 제외 경기에서 그 종족이 참가한 경기.
            var races = new[] { RaceId.Human, RaceId.Spirit, RaceId.Transcendence };
            foreach (var race in races)
            {
                var t = new WinTally();
                foreach (var r in records)
                {
                    if (IsMirror(r)) continue;
                    if (r.Spec.BlueRace == race) t.Add(r.Winner, "Blue");
                    else if (r.Spec.RedRace == race) t.Add(r.Winner, "Red");
                }
                sb.AppendLine($"RaceWinRate race={race} {t.Fields()}");
            }

            // 진영별: 전체 / 미러만 / 미러 제외. Blue 관점 승률 + Red 관점 승률.
            foreach (string scope in new[] { "all", "mirror", "nonMirror" })
            {
                var blue = new WinTally();
                var red = new WinTally();
                foreach (var r in records)
                {
                    bool m = IsMirror(r);
                    if (scope == "mirror" && !m) continue;
                    if (scope == "nonMirror" && m) continue;
                    blue.Add(r.Winner, "Blue");
                    red.Add(r.Winner, "Red");
                }
                sb.AppendLine($"SideWinRate scope={scope} side=Blue {blue.Fields()}");
                sb.AppendLine($"SideWinRate scope={scope} side=Red {red.Fields()}");
            }

            // 종족 쌍별: 순서 없는 쌍(enum 순서가 앞인 종족 = first) 의 first 승률.
            var pairs = new SortedDictionary<string, WinTally>(StringComparer.Ordinal);
            foreach (var r in records)
            {
                if (IsMirror(r)) continue;
                RaceId first = (int)r.Spec.BlueRace < (int)r.Spec.RedRace ? r.Spec.BlueRace : r.Spec.RedRace;
                RaceId second = first == r.Spec.BlueRace ? r.Spec.RedRace : r.Spec.BlueRace;
                string key = $"pair={first}-{second} firstRace={first}";
                if (!pairs.TryGetValue(key, out var t)) pairs[key] = t = new WinTally();
                t.Add(r.Winner, first == r.Spec.BlueRace ? "Blue" : "Red");
            }
            foreach (var kv in pairs) sb.AppendLine($"PairWinRate {kv.Key} {kv.Value.Fields()}");

            // 컨셉별: (종족, 시나리오 인덱스·이름) 쪽 관점. 미러는 같은 종족끼리라 제외.
            var concepts = new SortedDictionary<string, WinTally>(StringComparer.Ordinal);
            foreach (var r in records)
            {
                if (IsMirror(r)) continue;
                AddConcept(concepts, r.Spec.BlueRace, r.Spec.BlueScenarioIndex, r.BlueScenarioName, r.Winner, "Blue");
                AddConcept(concepts, r.Spec.RedRace, r.Spec.RedScenarioIndex, r.RedScenarioName, r.Winner, "Red");
            }
            foreach (var kv in concepts) sb.AppendLine($"ConceptWinRate {kv.Key} {kv.Value.Fields()}");
        }

        private static void AddConcept(SortedDictionary<string, WinTally> dict, RaceId race, int index,
            string name, string winner, string side)
        {
            string key = $"race={race} conceptIndex={index} concept={(string.IsNullOrEmpty(name) ? "unknown" : name.Replace(' ', '_'))}";
            if (!dict.TryGetValue(key, out var t)) dict[key] = t = new WinTally();
            t.Add(winner, side);
        }

        // ── 1-2 경기 길이 분포 ────────────────────────────────────────────

        /// <summary>종료 사유를 큰 묶음으로: Castle(성 파괴) / Timed(체크포인트·서든데스) / Forced(강제 판정·무승부).</summary>
        public static string EndCategory(string endReason)
        {
            if (endReason == "CastleDestroyed") return "Castle";
            if (endReason == "Checkpoint70" || endReason == "SuddenDeath70") return "Timed";
            if (endReason != null && (endReason.StartsWith("Forced", StringComparison.Ordinal) || endReason == "Draw"))
                return "Forced";
            return "Other";
        }

        private static void AppendDurations(StringBuilder sb, IList<BalancingMatchRecord> records, BalancingMetricSettings s)
        {
            sb.AppendLine();
            sb.AppendLine("# Duration distribution (gameSec; matches with Blue/Red/Draw result; bins are [low, high))");
            foreach (string scope in new[] { "all", "Castle", "Timed", "Forced" })
            {
                var durs = new List<double>();
                foreach (var r in records)
                {
                    if (r.Winner != "Blue" && r.Winner != "Red" && r.Winner != "Draw") continue;
                    if (scope != "all" && EndCategory(r.EndReason) != scope) continue;
                    durs.Add(r.DurationGameSec);
                }
                durs.Sort();
                int n = durs.Count;

                // 구간별 개수: 경계 b0<b1<...<bk → lt{b0}, {b0}_{b1}, ..., ge{bk}
                var edges = s.DurationBins;
                var counts = new int[edges.Count + 1];
                foreach (double d in durs)
                {
                    int bin = 0;
                    while (bin < edges.Count && d >= edges[bin]) bin++;
                    counts[bin]++;
                }
                var dist = new StringBuilder($"DurationDist scope={scope} n={n}");
                for (int b = 0; b < counts.Length; b++)
                    dist.Append(' ').Append(BinLabel(edges, b)).Append('=').Append(counts[b]);
                sb.AppendLine(dist.ToString());
                for (int b = 0; b < counts.Length; b++)
                {
                    bool ok = Wilson(counts[b], n, out double lo, out double hi);
                    sb.AppendLine($"DurationBin scope={scope} bin={BinLabel(edges, b)} count={counts[b]} n={n} " +
                                  $"ratio={R(n > 0 ? (double)counts[b] / n : double.NaN)} " +
                                  $"ci95Low={(ok ? R(lo) : "NA")} ci95High={(ok ? R(hi) : "NA")}");
                }

                int inTarget = 0;
                foreach (double d in durs) if (d >= s.TargetLowSec && d < s.TargetHighSec) inTarget++;
                bool okT = Wilson(inTarget, n, out double tLo, out double tHi);
                sb.AppendLine($"DurationTarget scope={scope} range={F(s.TargetLowSec)}_{F(s.TargetHighSec)} " +
                              $"count={inTarget} n={n} ratio={R(n > 0 ? (double)inTarget / n : double.NaN)} " +
                              $"ci95Low={(okT ? R(tLo) : "NA")} ci95High={(okT ? R(tHi) : "NA")}");

                double mean = 0d;
                foreach (double d in durs) mean += d;
                mean = n > 0 ? mean / n : double.NaN;
                sb.AppendLine($"DurationQuantiles scope={scope} n={n} p10={F(Quantile(durs, 0.10))} " +
                              $"p25={F(Quantile(durs, 0.25))} p50={F(Quantile(durs, 0.50))} " +
                              $"p75={F(Quantile(durs, 0.75))} p90={F(Quantile(durs, 0.90))} mean={F(mean)}");
            }

            // 종료 사유 비율(세부) — 8배속/1배속 비교에서 「종료 사유 구성」을 보기 위함.
            var reasons = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var r in records)
            {
                reasons.TryGetValue(r.EndReason ?? "None", out int c);
                reasons[r.EndReason ?? "None"] = c + 1;
            }
            foreach (var kv in reasons)
                sb.AppendLine($"EndReasonShare reason={kv.Key} count={kv.Value} n={records.Count} " +
                              $"ratio={R(records.Count > 0 ? (double)kv.Value / records.Count : double.NaN)}");
        }

        private static string BinLabel(List<double> edges, int b)
        {
            if (b == 0) return "lt" + F(edges[0]);
            if (b == edges.Count) return "ge" + F(edges[edges.Count - 1]);
            return "r" + F(edges[b - 1]) + "_" + F(edges[b]);
        }

        // ── 1-3 역전 후보 ─────────────────────────────────────────────────

        private static void AppendReversals(StringBuilder sb, IList<BalancingMatchRecord> records, BalancingMetricSettings s)
        {
            sb.AppendLine();
            sb.AppendLine("# Reversal CANDIDATES (D-1 undecided: none of these is \"the reversal rate\"; decided matches only)");
            AppendReversalLine(sb, records, "A", $"leaderAtFixedT tSec={F(s.ReversalTSec)}", r => r.ReversalA);
            AppendReversalLine(sb, records, "AHalf", "leaderAtHalfDuration (last sample <= 50%)", r => r.ReversalAHalf);
            AppendReversalLine(sb, records, "B", $"winnerTileDeficitAtLeast tiles={s.ReversalTiles}", r => r.ReversalB);
            AppendReversalLine(sb, records, "C", $"winnerCastleHpPctDeficitAtLeast pct={F(s.ReversalCastlePct)}", r => r.ReversalC);
            AppendReversalLine(sb, records, "D", "tileLeadChangedAtLeastOnce (not a comeback measure)", r => r.ReversalD);
        }

        private static void AppendReversalLine(StringBuilder sb, IList<BalancingMatchRecord> records, string def,
            string meaning, Func<BalancingMatchRecord, int> get)
        {
            int yes = 0, no = 0, na = 0;
            foreach (var r in records)
            {
                if (r.Winner != "Blue" && r.Winner != "Red") continue;
                int v = get(r);
                if (v == 1) yes++;
                else if (v == 0) no++;
                else na++;
            }
            int n = yes + no;
            bool ok = Wilson(yes, n, out double lo, out double hi);
            sb.AppendLine($"ReversalCandidate def={def} yes={yes} no={no} n={n} na={na} " +
                          $"rate={R(n > 0 ? (double)yes / n : double.NaN)} " +
                          $"ci95Low={(ok ? R(lo) : "NA")} ci95High={(ok ? R(hi) : "NA")} meaning={meaning.Replace(' ', '_')}");
        }

        // ── 1-4 진영 격차 ─────────────────────────────────────────────────

        private static void AppendSideGap(StringBuilder sb, IList<BalancingMatchRecord> records, BalancingMetricSettings s)
        {
            sb.AppendLine();
            sb.AppendLine("# Side gap (mirror matches only; tilesRed - tilesBlue at exact probe time t; " +
                          "definition newly fixed 2026-12-21 — old r4~r9 aggregation script unavailable)");
            foreach (double t in s.SideGapTimes)
            {
                var gaps = new List<double>();
                int mirrors = 0, red = 0, blue = 0, ties = 0;
                foreach (var r in records)
                {
                    if (!IsMirror(r)) continue;
                    mirrors++;
                    foreach (var p in r.Probes)
                    {
                        if (Math.Abs(p.T - t) > 1e-6) continue;
                        int gap = p.TilesRed - p.TilesBlue;
                        gaps.Add(gap);
                        if (gap > 0) red++;
                        else if (gap < 0) blue++;
                        else ties++;
                        break;
                    }
                }
                int n = gaps.Count;
                double mean = 0d;
                foreach (double g in gaps) mean += g;
                mean = n > 0 ? mean / n : double.NaN;
                double sd = double.NaN;
                if (n >= 2)
                {
                    double ss = 0d;
                    foreach (double g in gaps) ss += (g - mean) * (g - mean);
                    sd = Math.Sqrt(ss / (n - 1)); // 표본 표준편차(n−1)
                }
                double se = n >= 2 ? sd / Math.Sqrt(n) : double.NaN;
                bool okShare = Wilson(red, red + blue, out double shLo, out double shHi);
                sb.AppendLine($"SideGap t={F(t)} n={n} meanRedMinusBlue={F(mean)} sd={F(sd)} " +
                              $"ci95MeanLow={F(mean - Z95 * se)} ci95MeanHigh={F(mean + Z95 * se)} " +
                              $"redAhead={red} blueAhead={blue} ties={ties} notReached={mirrors - n} " +
                              $"redAheadShareExclTies={R(red + blue > 0 ? (double)red / (red + blue) : double.NaN)} " +
                              $"redAheadShareCi95Low={(okShare ? R(shLo) : "NA")} redAheadShareCi95High={(okShare ? R(shHi) : "NA")}");
            }
        }

        // ── 1-6 실행 시간 ─────────────────────────────────────────────────

        private static void AppendRunTime(StringBuilder sb, IList<BalancingMatchRecord> records, double runRealSecTotal)
        {
            double realSum = 0d, gameSum = 0d, deltaSum = 0d, framesSum = 0d;
            foreach (var r in records)
            {
                realSum += r.DurationRealSec;
                gameSum += r.DurationGameSec;
                deltaSum += r.AvgDeltaTime;
                framesSum += r.Frames;
            }
            int n = records.Count;
            double avgReal = n > 0 ? realSum / n : double.NaN;
            sb.AppendLine();
            sb.AppendLine("# Run time (real seconds; effectiveScale = sum gameSec / sum match realSec)");
            sb.AppendLine($"RunTime realSecTotal={F(runRealSecTotal)} matches={n} sumMatchRealSec={F(realSum)} " +
                          $"avgRealSecPerMatch={F(avgReal)} sumGameSec={F(gameSum)} " +
                          $"effectiveScale={F(realSum > 0 ? gameSum / realSum : double.NaN)} " +
                          $"overheadSec={F(runRealSecTotal - realSum)} " +
                          $"estRealHoursPer100Matches={F(n > 0 && !double.IsNaN(runRealSecTotal) ? runRealSecTotal / n * 100d / 3600d : avgReal * 100d / 3600d)}");
            sb.AppendLine($"FrameStats avgDeltaTimeMean={(n > 0 ? (deltaSum / n).ToString("0.0000", CultureInfo.InvariantCulture) : "NA")} " +
                          $"framesMean={F(n > 0 ? framesSum / n : double.NaN)}");
        }
    }

    /// <summary>
    /// 두 실행 결과(jsonl)를 같은 자로 비교하는 배치 진입점(Plan 1-5 — 8배속 vs 1배속,
    /// 같은 조건 두 번 실행의 일치율). 플레이 모드 없이 파일만 읽는다.
    ///
    /// 실행:
    ///   Unity -batchmode -nographics -projectPath &lt;프로젝트&gt;
    ///     -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run
    ///     -balancingCompareA mirror-x8 -balancingCompareB mirror-x1 -balancingOut cmp-x8-x1
    ///   (A/B 는 Logs/ 아래 &lt;이름&gt;.jsonl. 절대 경로(.jsonl 로 끝남)도 받는다.)
    ///   지표 인자(-balancingSampleSec 제외 — 샘플은 이미 찍혀 있음)는 하네스와 같다.
    ///
    /// 결과: Logs/&lt;out&gt;-compare.txt — A 요약, B 요약, 경기별 일치(승자·종료 사유·길이 차).
    /// 🔴 표본이 작으면 「차이가 없다」를 증명할 수 없다. 명백한 차이 유무만 본다(Plan 1-5).
    /// </summary>
    public static class BalancingHarnessCompare
    {
        /// <summary>배치 진입점. 성공 시 종료 코드 0, 파일을 못 읽으면 2.</summary>
        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            string a = null, b = null, outName = "balancing-compare";
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-balancingCompareA") a = args[i + 1];
                else if (args[i] == "-balancingCompareB") b = args[i + 1];
                else if (args[i] == "-balancingOut") outName = args[i + 1];
            }
            try
            {
                var settings = BalancingMetricSettings.FromArgs(args);
                List<BalancingMatchRecord> ra = Load(a, settings);
                List<BalancingMatchRecord> rb = Load(b, settings);
                string text = BuildCompare(a, ra, b, rb, settings);
                string dir = BalancingHarnessEntry.LogsDirPublic();
                File.WriteAllText(Path.Combine(dir, outName + "-compare.txt"), text);
                Debug.Log($"[Balancing] Compare written: {outName}-compare.txt A={ra.Count} B={rb.Count}");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Balancing] Compare failed: " + e);
                EditorApplication.Exit(2);
            }
        }

        private static string ResolvePath(string nameOrPath)
        {
            if (string.IsNullOrEmpty(nameOrPath)) throw new ArgumentException("-balancingCompareA/B 가 비어 있다");
            if (nameOrPath.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase) && Path.IsPathRooted(nameOrPath))
                return nameOrPath;
            return Path.Combine(BalancingHarnessEntry.LogsDirPublic(), nameOrPath + ".jsonl");
        }

        /// <summary>jsonl 한 파일을 읽어 경기 기록 목록으로 되살리고 역전 후보를 다시 계산한다.</summary>
        private static List<BalancingMatchRecord> Load(string nameOrPath, BalancingMetricSettings s)
        {
            var list = new List<BalancingMatchRecord>();
            foreach (string line in File.ReadAllLines(ResolvePath(nameOrPath)))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var dto = JsonUtility.FromJson<RecordDto>(line);
                list.Add(dto.ToRecord());
            }
            foreach (var r in list) BalancingReversal.Compute(r, s);
            return list;
        }

        private static string BuildCompare(string nameA, List<BalancingMatchRecord> a, string nameB,
            List<BalancingMatchRecord> b, BalancingMetricSettings s)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Balancing compare A={nameA} (n={a.Count}) vs B={nameB} (n={b.Count})");
            sb.AppendLine("Note: small samples cannot prove \"no difference\"; look only for obvious shifts (Plan 1-5).");
            sb.AppendLine();
            sb.AppendLine("################ A ################");
            BalancingStats.AppendExtendedSummary(sb, a, s, double.NaN);
            sb.AppendLine();
            sb.AppendLine("################ B ################");
            BalancingStats.AppendExtendedSummary(sb, b, s, double.NaN);

            // 경기 키로 짝을 지어 경기별 일치를 본다(같은 목록을 돌렸다는 전제).
            var mapB = new Dictionary<string, BalancingMatchRecord>();
            foreach (var r in b) mapB[r.MatchKey] = r;
            int matched = 0, sameWinner = 0, sameReason = 0;
            var diffs = new List<double>();
            var lines = new StringBuilder();
            var seenA = new HashSet<string>();
            foreach (var ra in a)
            {
                seenA.Add(ra.MatchKey);
                if (!mapB.TryGetValue(ra.MatchKey, out var rb)) continue;
                matched++;
                if (ra.Winner == rb.Winner) sameWinner++;
                if (ra.EndReason == rb.EndReason) sameReason++;
                diffs.Add(Math.Abs(ra.DurationGameSec - rb.DurationGameSec));
                lines.AppendLine($"CompareMatch key={ra.MatchKey} A={ra.Winner}/{ra.EndReason}/{BalancingStats.F(ra.DurationGameSec)} " +
                                 $"B={rb.Winner}/{rb.EndReason}/{BalancingStats.F(rb.DurationGameSec)} " +
                                 $"sameWinner={(ra.Winner == rb.Winner ? 1 : 0)}");
            }
            int onlyB = 0;
            foreach (var r in b) if (!seenA.Contains(r.MatchKey)) onlyB++;
            diffs.Sort();
            bool ok = BalancingStats.Wilson(sameWinner, matched, out double lo, out double hi);
            sb.AppendLine();
            sb.AppendLine("################ Agreement (paired by matchKey) ################");
            sb.AppendLine($"Agreement matched={matched} onlyInA={a.Count - matched} onlyInB={onlyB} " +
                          $"sameWinner={sameWinner} sameWinnerRate={BalancingStats.R(matched > 0 ? (double)sameWinner / matched : double.NaN)} " +
                          $"ci95Low={(ok ? BalancingStats.R(lo) : "NA")} ci95High={(ok ? BalancingStats.R(hi) : "NA")} " +
                          $"sameEndReason={sameReason} absDurationDiffP50={BalancingStats.F(BalancingStats.Quantile(diffs, 0.5))} " +
                          $"absDurationDiffP90={BalancingStats.F(BalancingStats.Quantile(diffs, 0.9))}");
            sb.Append(lines);
            return sb.ToString();
        }

        // ── jsonl 한 줄을 읽기 위한 DTO (JsonUtility 는 필드 이름이 JSON 키와 같아야 한다) ──
        //   jsonl 에 있지만 여기 없는 키(유형별 사전 등)는 JsonUtility 가 무시한다.

        [Serializable]
        private sealed class SampleDto
        {
            public double t;
            public int tilesBlue, tilesRed, goldBlue, goldRed, unitsBlue, unitsRed;
            public int castleHpBlue, castleHpRed, castleMaxHpBlue, castleMaxHpRed;
        }

        [Serializable]
        private sealed class ProbeDto
        {
            public double t;
            public int tilesBlue, tilesRed;
        }

        [Serializable]
        private sealed class RecordDto
        {
            public int index;
            public string blueRace, redRace;
            public long mapSeed;
            public int blueScenarioIndex, redScenarioIndex;
            public string blueScenario, redScenario;
            public float timeScale;
            public string winner, endReason;
            public double durationGameSec, durationRealSec, avgDeltaTime;
            public long frames;
            public int finalTilesBlue, finalTilesRed, totalTiles;
            public int castleHpBlue, castleMaxHpBlue, castleHpRed, castleMaxHpRed;
            public string preset, matchKey, conceptCombo;
            public bool sideSwapped;
            public List<SampleDto> samples = new List<SampleDto>();
            public List<ProbeDto> probes = new List<ProbeDto>();

            public BalancingMatchRecord ToRecord()
            {
                var spec = new BalancingMatchSpec
                {
                    BlueRace = ParseRace(blueRace),
                    RedRace = ParseRace(redRace),
                    MapSeed = (ulong)Math.Max(0L, mapSeed),
                    BlueScenarioIndex = blueScenarioIndex,
                    RedScenarioIndex = redScenarioIndex,
                    Preset = preset,
                    ConceptCombo = conceptCombo,
                    SideSwapped = sideSwapped,
                };
                // 예전 형식(matchKey 없음) 파일도 비교할 수 있게 조건에서 키를 만든다.
                spec.MatchKey = string.IsNullOrEmpty(matchKey) ? BalancingHarnessEntry.BaseMatchKey(spec) + "#" + index : matchKey;
                var r = new BalancingMatchRecord
                {
                    Index = index,
                    Spec = spec,
                    TimeScale = timeScale,
                    BlueScenarioName = blueScenario,
                    RedScenarioName = redScenario,
                    Winner = winner ?? "None",
                    EndReason = endReason ?? "None",
                    DurationGameSec = durationGameSec,
                    DurationRealSec = durationRealSec,
                    AvgDeltaTime = avgDeltaTime,
                    Frames = frames,
                    FinalTilesBlue = finalTilesBlue,
                    FinalTilesRed = finalTilesRed,
                    TotalTiles = totalTiles,
                    FinalCastleHpBlue = castleHpBlue,
                    FinalCastleMaxHpBlue = castleMaxHpBlue,
                    FinalCastleHpRed = castleHpRed,
                    FinalCastleMaxHpRed = castleMaxHpRed,
                };
                if (samples != null)
                    foreach (var smp in samples)
                        r.Samples.Add(new BalancingSample
                        {
                            T = smp.t, TilesBlue = smp.tilesBlue, TilesRed = smp.tilesRed,
                            GoldBlue = smp.goldBlue, GoldRed = smp.goldRed,
                            UnitsBlue = smp.unitsBlue, UnitsRed = smp.unitsRed,
                            CastleHpBlue = smp.castleHpBlue, CastleHpRed = smp.castleHpRed,
                            CastleMaxHpBlue = smp.castleMaxHpBlue, CastleMaxHpRed = smp.castleMaxHpRed,
                        });
                if (probes != null)
                    foreach (var p in probes)
                        r.Probes.Add(new BalancingProbe { T = p.t, TilesBlue = p.tilesBlue, TilesRed = p.tilesRed });
                return r;
            }

            private static RaceId ParseRace(string text)
            {
                return Enum.TryParse(text, out RaceId race) ? race : RaceId.Human;
            }
        }
    }
}
