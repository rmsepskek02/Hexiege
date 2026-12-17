// ============================================================================
// BalancingMatchOverride.cs
// [밸런싱] AI 자동 대전 하네스 전용 경기 조건 지정 훅.
//
// 역할:
//   배치 하네스(Assets/_Project/Tests/Editor/BalancingHarness.cs)가 경기마다
//   종족 쌍 · 맵 root seed · 시나리오 인덱스 · 난이도 · timeScale 을 명시
//   지정할 수 있게 하는 정적 홀더다. GameBootstrapper 가 싱글플레이 경로에서
//   이 값을 읽는다.
//
// 🔴 기본값(Enabled=false)에서는 아무것도 바꾸지 않는다.
//   - 종족: 기존대로 로컬 플레이어 종족(Blue) + 무작위 상대 종족(Red)
//   - 맵 seed: 기존대로 매 판 새로 뽑음(MapRootSeed.Create)
//   - 시나리오: 기존대로 무작위 선택, AI는 Red 한쪽만 생성
//   - 난이도: 기존대로 LocalPlayerDifficulty.Current
//   즉 하네스를 켜지 않은 일반 싱글/멀티 동작은 종전과 동일하다.
//
// Enabled=true 일 때만:
//   - 양 팀 모두 AI가 조종한다(Blue AI + Red AI, 둘 다 같은 난이도 파라미터).
//   - 종족/seed/시나리오가 지정값으로 고정된다(시나리오 인덱스 -1 = 무작위).
//   - LoadMap 종료 시점에 Time.timeScale 을 지정 배율로 건다.
//   - AIConfig.enableAI 토글을 무시한다(측정 모드에서는 AI가 반드시 있어야
//     하며, 꺼진 채 측정하면 전 경기 타임아웃으로 조용히 망가지기 때문).
//
// Bootstrap 레이어 — 조합 루트(GameBootstrapper)와 Editor 하네스가 함께 읽는다.
// ============================================================================

using Hexiege.Domain;

namespace Hexiege.Bootstrap
{
    /// <summary>
    /// 밸런싱 자동 대전 한 경기의 조건. 하네스가 경기 시작 전에 채우고,
    /// GameBootstrapper 가 LoadMap 과정에서 읽는다.
    /// </summary>
    public static class BalancingMatchOverride
    {
        /// <summary>하네스 모드 여부. false면 모든 지정값을 무시한다(기존 동작).</summary>
        public static bool Enabled { get; private set; }

        /// <summary>Blue 팀 종족.</summary>
        public static RaceId BlueRace { get; private set; } = RaceId.Human;

        /// <summary>Red 팀 종족.</summary>
        public static RaceId RedRace { get; private set; } = RaceId.Human;

        /// <summary>맵 root seed 지정 여부. false면 매 판 새로 뽑는다.</summary>
        public static bool HasMapSeed { get; private set; }

        /// <summary>지정한 맵 root seed. 같은 seed = 같은 맵.</summary>
        public static ulong MapSeed { get; private set; }

        /// <summary>Blue AI 시나리오 인덱스(종족 에셋 scenarios 배열). -1 = 무작위.</summary>
        public static int BlueScenarioIndex { get; private set; } = -1;

        /// <summary>Red AI 시나리오 인덱스. -1 = 무작위.</summary>
        public static int RedScenarioIndex { get; private set; } = -1;

        /// <summary>양쪽 AI 공통 난이도. 기준선 측정은 Normal(수입 배율 1.0).</summary>
        public static DifficultyLevel Difficulty { get; private set; } = DifficultyLevel.Normal;

        /// <summary>경기 timeScale. LoadMap 종료 시점에 적용된다.</summary>
        public static float TimeScale { get; private set; } = 1f;

        /// <summary>
        /// UnityEngine.Random 시드. 경기 시작(LoadMap 앞부분)마다 InitState 하여
        /// 남은 무작위 소비(표현 계층 등)의 순서를 경기 단위로 고정한다.
        /// </summary>
        public static int UnityRandomSeed { get; private set; }

        // ====================================================================
        // 실제 적용 결과 기록 — 하네스가 경기 기록에 남기기 위해 읽는다.
        // 지정값과 실제값이 갈라지면(예: 시나리오 인덱스 범위 초과로 AI 미생성)
        // 여기서 드러나야 한다.
        // ====================================================================

        /// <summary>이번 LoadMap 에서 실제로 쓴 맵 root seed.</summary>
        public static ulong LastMapSeedUsed { get; private set; }

        /// <summary>실제로 선택된 Blue 시나리오 이름. AI 미생성이면 null.</summary>
        public static string LastBlueScenarioName { get; private set; }

        /// <summary>실제로 선택된 Blue 시나리오 인덱스. AI 미생성이면 -1.</summary>
        public static int LastBlueScenarioIndex { get; private set; } = -1;

        /// <summary>실제로 선택된 Red 시나리오 이름. AI 미생성이면 null.</summary>
        public static string LastRedScenarioName { get; private set; }

        /// <summary>실제로 선택된 Red 시나리오 인덱스. AI 미생성이면 -1.</summary>
        public static int LastRedScenarioIndex { get; private set; } = -1;

        /// <summary>한 경기 조건을 지정하고 하네스 모드를 켠다.</summary>
        public static void SetMatch(
            RaceId blueRace,
            RaceId redRace,
            ulong mapSeed,
            int blueScenarioIndex,
            int redScenarioIndex,
            DifficultyLevel difficulty,
            float timeScale,
            int unityRandomSeed)
        {
            Enabled = true;
            BlueRace = blueRace;
            RedRace = redRace;
            HasMapSeed = true;
            MapSeed = mapSeed;
            BlueScenarioIndex = blueScenarioIndex;
            RedScenarioIndex = redScenarioIndex;
            Difficulty = difficulty;
            TimeScale = timeScale > 0f ? timeScale : 1f;
            UnityRandomSeed = unityRandomSeed;
            LastBlueScenarioName = null;
            LastBlueScenarioIndex = -1;
            LastRedScenarioName = null;
            LastRedScenarioIndex = -1;
        }

        /// <summary>하네스 모드를 끈다. 이후 경기는 기존 싱글 동작으로 돌아간다.</summary>
        public static void Disable()
        {
            Enabled = false;
            HasMapSeed = false;
            BlueScenarioIndex = -1;
            RedScenarioIndex = -1;
            TimeScale = 1f;
        }

        /// <summary>GameBootstrapper 가 실제 사용 seed 를 기록한다.</summary>
        internal static void RecordMapSeedUsed(ulong seed)
        {
            LastMapSeedUsed = seed;
        }

        /// <summary>GameBootstrapper 가 실제 선택된 시나리오를 기록한다.</summary>
        internal static void RecordScenario(TeamId team, int index, string name)
        {
            if (team == TeamId.Blue)
            {
                LastBlueScenarioIndex = index;
                LastBlueScenarioName = name;
            }
            else if (team == TeamId.Red)
            {
                LastRedScenarioIndex = index;
                LastRedScenarioName = name;
            }
        }
    }
}
