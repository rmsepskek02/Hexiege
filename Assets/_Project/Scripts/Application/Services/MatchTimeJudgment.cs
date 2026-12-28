// ============================================================================
// MatchTimeJudgment.cs
// 시간 판정(10분 체크포인트 · 서든데스 · 12분 강제 판정)의 순수 로직과
// 경기 타이머 시계. (2026-12-17 판정 2단계 신설)
//
// [초급자용 설명 — 왜 순수 로직으로 따로 두는가]
//   판정 규칙(몇 %면 이기는가, 동률이면 어떻게 가르는가)은 Unity 화면이나
//   네트워크 없이 숫자만으로 정해진다. 그래서 이 파일은 UnityEngine 을
//   참조하지 않는다. 덕분에 경계값(정확히 70%, 전부 동률 등)을 기기 없이
//   단위 테스트로 확인할 수 있다. 실제 경기에 붙이는 일(타이머 전파,
//   승자 발표 RPC, BGM 전환)은 NetworkGameEndController 가 맡는다.
//
// [시간 기준]
//   경기 경과 시간은 Host 가 재서 전파한다. Host 의 시계는 1단계 1-4에서
//   통일한 단조 시계(DisconnectDiag.MonotonicSecNow)를 기준으로 하되,
//   아래 MatchTimerClock 이 프레임마다 그 차이를 누적한다. 기기 벽시계를
//   바꿔도 흔들리지 않고, Host 앱이 멈춰 경기 전체가 멈춘 동안은
//   누적도 멈춘다(멈춘 경기 상태로 시간 판정이 먼저 터지지 않게 하기 위함).
//   생산 큐용 ElapsedTime 과는 별개이며 서로 건드리지 않는다.
//
// [테스트용 시간 단축]
//   실기기에서 10분/12분을 기다리지 않고 판정을 확인하기 위해, 에디터·
//   개발 빌드에서는 PlayerPrefs 값으로 체크포인트/강제 판정 시각을 줄일 수
//   있다(읽는 쪽은 NetworkGameEndController). 릴리스 빌드에서는 읽지 않는다.
//   키: Hexiege.DebugCheckpointSec / Hexiege.DebugForcedSec (초, 0 이하 = 기본값)
//
// Application 레이어 — 순수 C#, Unity 의존 없음.
// ============================================================================

using System;
using Hexiege.Domain;

namespace Hexiege.Application
{
    /// <summary>
    /// 시간 판정 규칙 상수와 순수 판정 함수 모음.
    /// 수치는 기획 확정값이다(평균 10분 / 최대 12분 설계).
    /// </summary>
    public static class MatchTimeJudgment
    {
        /// <summary>10분 체크포인트 시각(초). 이 시점에 타일 점유율 70%를 본다.</summary>
        public const double DefaultCheckpointSec = 600d;

        /// <summary>12분 강제 판정 시각(초). 서든데스는 체크포인트부터 이 시각까지다.</summary>
        public const double DefaultForcedSec = 720d;

        /// <summary>승리에 필요한 타일 점유율 분자(70%). 분모는 <see cref="TileWinRatioDenominator"/>.</summary>
        public const int TileWinRatioNumerator = 7;

        /// <summary>승리에 필요한 타일 점유율 분모(70% = 7/10). 정수 비교로 경계 오차를 없앤다.</summary>
        public const int TileWinRatioDenominator = 10;

        /// <summary>지금 적용 중인 체크포인트 시각(초). 기본값은 <see cref="DefaultCheckpointSec"/>.</summary>
        public static double CheckpointSec { get; private set; } = DefaultCheckpointSec;

        /// <summary>지금 적용 중인 강제 판정 시각(초). 기본값은 <see cref="DefaultForcedSec"/>.</summary>
        public static double ForcedSec { get; private set; } = DefaultForcedSec;

        /// <summary>테스트용 단축값이 적용돼 있는가(진단 로그용).</summary>
        public static bool HasDebugOverrides =>
            CheckpointSec != DefaultCheckpointSec || ForcedSec != DefaultForcedSec;

        /// <summary>
        /// [테스트 전용] 체크포인트/강제 판정 시각을 줄인다.
        /// 에디터·개발 빌드에서만 부른다(호출 쪽에서 조건부 컴파일로 막는다).
        /// 잘못된 값(0 이하, 강제 판정이 체크포인트보다 앞)은 받지 않고 false 를 돌려준다.
        /// </summary>
        /// <param name="checkpointSec">줄인 체크포인트 시각(초).</param>
        /// <param name="forcedSec">줄인 강제 판정 시각(초). 체크포인트보다 뒤여야 한다.</param>
        /// <returns>적용했으면 true.</returns>
        public static bool ApplyDebugOverrides(double checkpointSec, double forcedSec)
        {
            if (double.IsNaN(checkpointSec) || double.IsNaN(forcedSec)) return false;
            if (checkpointSec <= 0d || forcedSec <= checkpointSec) return false;
            CheckpointSec = checkpointSec;
            ForcedSec = forcedSec;
            return true;
        }

        /// <summary>테스트용 단축값을 지우고 기획 확정값으로 되돌린다.</summary>
        public static void ResetDebugOverrides()
        {
            CheckpointSec = DefaultCheckpointSec;
            ForcedSec = DefaultForcedSec;
        }

        /// <summary>
        /// 보유 타일이 점령할 수 있는 타일의 70% 이상인가.
        /// 분모에는 중립 타일도 들어가고, 누구도 점령할 수 없는 막힌 타일은 빠진다(HexGrid.CountCapturableTiles).
        /// 정확히 70%도 달성으로 본다(결정 7번). 부동소수 오차를 피하려고
        /// 정수 곱셈으로 비교한다(보유×10 &gt;= 전체×7).
        /// </summary>
        /// <param name="ownedTiles">그 팀이 보유한 타일 수.</param>
        /// <param name="totalTiles">점령할 수 있는 타일 수(중립 포함, 막힌 타일 제외).</param>
        public static bool HasTileWinRatio(int ownedTiles, int totalTiles)
        {
            if (totalTiles <= 0 || ownedTiles < 0) return false;
            return ownedTiles * TileWinRatioDenominator >= totalTiles * TileWinRatioNumerator;
        }

        /// <summary>
        /// 10분 체크포인트 판정. 70% 이상인 쪽이 이기고, 양쪽 모두 미만이면 서든데스로 간다.
        /// 양쪽 모두 70% 이상일 수는 없다(두 팀 보유 합이 전체를 넘지 않으므로).
        /// </summary>
        /// <param name="blueTiles">Blue 보유 타일 수.</param>
        /// <param name="redTiles">Red 보유 타일 수.</param>
        /// <param name="totalTiles">점령할 수 있는 타일 수(중립 포함, 막힌 타일 제외).</param>
        /// <returns>승자 팀. 양쪽 모두 70% 미만이면 TeamId.Neutral(서든데스 진입).</returns>
        public static TeamId EvaluateCheckpoint(int blueTiles, int redTiles, int totalTiles)
        {
            if (HasTileWinRatio(blueTiles, totalTiles)) return TeamId.Blue;
            if (HasTileWinRatio(redTiles, totalTiles)) return TeamId.Red;
            return TeamId.Neutral;
        }

        /// <summary>
        /// 12분 강제 판정에서 비교하는 팀별 값 묶음.
        /// 자원 = 판정 시점 보유 골드, 킬 = 상대 유닛을 처치한 수(건물 파괴·철거 제외)다.
        /// </summary>
        public readonly struct ForcedJudgmentStats
        {
            /// <summary>보유 타일 수.</summary>
            public readonly int Tiles;

            /// <summary>본기지(Castle) 현재 체력.</summary>
            public readonly int CastleHp;

            /// <summary>판정 시점 보유 골드.</summary>
            public readonly int Gold;

            /// <summary>상대 유닛 처치 수.</summary>
            public readonly int Kills;

            public ForcedJudgmentStats(int tiles, int castleHp, int gold, int kills)
            {
                Tiles = tiles;
                CastleHp = castleHp;
                Gold = gold;
                Kills = kills;
            }
        }

        /// <summary>12분 강제 판정에서 승패를 가른 기준(진단 로그용).</summary>
        public enum ForcedCriterion
        {
            Tiles = 0,
            CastleHp = 1,
            Gold = 2,
            Kills = 3,
            Draw = 4
        }

        /// <summary>
        /// 12분 강제 판정. 타일 수 → 본기지 체력 → 보유 골드 → 킬 수 순으로 비교하고,
        /// 전부 동률이면 무승부(TeamId.Neutral)다(결정 8번).
        /// </summary>
        /// <param name="blue">Blue 팀 비교값.</param>
        /// <param name="red">Red 팀 비교값.</param>
        /// <param name="criterion">승패를 가른 기준. 전부 동률이면 Draw.</param>
        /// <returns>승자 팀. 무승부면 TeamId.Neutral.</returns>
        public static TeamId EvaluateForced(ForcedJudgmentStats blue, ForcedJudgmentStats red,
            out ForcedCriterion criterion)
        {
            if (blue.Tiles != red.Tiles)
            {
                criterion = ForcedCriterion.Tiles;
                return blue.Tiles > red.Tiles ? TeamId.Blue : TeamId.Red;
            }
            if (blue.CastleHp != red.CastleHp)
            {
                criterion = ForcedCriterion.CastleHp;
                return blue.CastleHp > red.CastleHp ? TeamId.Blue : TeamId.Red;
            }
            if (blue.Gold != red.Gold)
            {
                criterion = ForcedCriterion.Gold;
                return blue.Gold > red.Gold ? TeamId.Blue : TeamId.Red;
            }
            if (blue.Kills != red.Kills)
            {
                criterion = ForcedCriterion.Kills;
                return blue.Kills > red.Kills ? TeamId.Blue : TeamId.Red;
            }
            criterion = ForcedCriterion.Draw;
            return TeamId.Neutral;
        }

        /// <summary>경과 시간을 HUD 표시용 "분:초" 문자열로 만든다(예: 9:05, 12:00).</summary>
        /// <param name="elapsedSec">경기 경과 시간(초). 음수는 0으로 본다.</param>
        public static string FormatElapsed(double elapsedSec)
        {
            if (double.IsNaN(elapsedSec) || elapsedSec < 0d) elapsedSec = 0d;
            int totalSec = (int)elapsedSec;
            return (totalSec / 60).ToString() + ":" + (totalSec % 60).ToString("00");
        }
    }

    /// <summary>
    /// Host 가 재는 경기 경과 시계. 프레임마다 단조 시계 차이를 누적한다.
    ///
    /// [왜 시작 시각과의 차이로 재지 않는가]
    ///   Host 앱이 백그라운드로 내려가면 Host 기기의 경기 전체가 멈춘다
    ///   (Client 화면도 함께 멈춘다 — P2P 구조 한계, 규칙2 확정 H).
    ///   시작 시각과의 차이로 재면 멈춰 있던 시간까지 경기 시간에 들어가,
    ///   돌아온 순간 멈춰 있던 상태 그대로 체크포인트/강제 판정이 터질 수 있다.
    ///   프레임 차이를 누적하면 멈춘 동안은 누적도 멈춰, 타이머가 경기 진행과
    ///   같은 속도로 간다. 한 프레임 차이는 <see cref="MaxFrameDeltaSec"/> 로
    ///   잘라, 긴 멈춤이 한 번에 경기 시간으로 들어가지 않게 한다.
    ///   (멈춤 자체의 승패는 이탈 판정 13초/3초 규칙이 따로 맡는다.)
    /// </summary>
    public sealed class MatchTimerClock
    {
        /// <summary>한 프레임에 누적할 수 있는 최대 시간(초). 이보다 긴 간격은 멈춤으로 보고 잘라 낸다.</summary>
        public const double MaxFrameDeltaSec = 1d;

        /// <summary>지금까지 누적된 경기 경과 시간(초).</summary>
        public double ElapsedSec { get; private set; }

        /// <summary>시계가 돌고 있는가.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>시계를 0부터 다시 시작한다.</summary>
        public void Start()
        {
            ElapsedSec = 0d;
            IsRunning = true;
        }

        /// <summary>시계를 멈춘다. 누적값은 그대로 남는다.</summary>
        public void Stop()
        {
            IsRunning = false;
        }

        /// <summary>
        /// 프레임 간격만큼 경과 시간을 누적한다.
        /// 음수·NaN 간격은 무시하고, <see cref="MaxFrameDeltaSec"/> 를 넘는 간격은 잘라 낸다.
        /// </summary>
        /// <param name="deltaSec">지난 프레임부터의 단조 시계 차이(초).</param>
        /// <returns>누적 뒤의 경과 시간(초).</returns>
        public double Advance(double deltaSec)
        {
            if (!IsRunning) return ElapsedSec;
            if (double.IsNaN(deltaSec) || deltaSec <= 0d) return ElapsedSec;
            ElapsedSec += Math.Min(deltaSec, MaxFrameDeltaSec);
            return ElapsedSec;
        }
    }

    /// <summary>
    /// 화면 표시용 경기 타이머 상태의 전역 읽기 창구.
    /// 쓰는 쪽은 NetworkGameEndController 하나뿐이다(Host 는 자기 시계값,
    /// Client 는 Host 가 전파한 값을 이어 붙인 값). HUD 는 여기서 읽기만 한다.
    /// 판정 자체는 이 값이 아니라 Host 의 MatchTimerClock 으로 한다.
    /// </summary>
    public static class MatchClockState
    {
        /// <summary>경기 타이머가 돌고 있는가(멀티 경기 중인가).</summary>
        public static bool IsRunning { get; private set; }

        /// <summary>표시용 경기 경과 시간(초, Host 기준).</summary>
        public static double ElapsedSec { get; private set; }

        /// <summary>서든데스 구간인가(HUD 표시용).</summary>
        public static bool IsSuddenDeath { get; private set; }

        /// <summary>표시 상태를 갱신한다(NetworkGameEndController 전용).</summary>
        public static void Set(bool isRunning, double elapsedSec)
        {
            IsRunning = isRunning;
            ElapsedSec = double.IsNaN(elapsedSec) || elapsedSec < 0d ? 0d : elapsedSec;
        }

        /// <summary>서든데스 표시 상태를 바꾼다(NetworkGameEndController 전용).</summary>
        public static void SetSuddenDeath(bool isSuddenDeath)
        {
            IsSuddenDeath = isSuddenDeath;
        }

        /// <summary>경기 밖 상태로 되돌린다(디스폰·씬 종료 시).</summary>
        public static void Clear()
        {
            IsRunning = false;
            ElapsedSec = 0d;
            IsSuddenDeath = false;
        }
    }
}
