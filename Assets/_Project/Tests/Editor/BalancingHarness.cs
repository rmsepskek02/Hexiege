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
// 결과 (Logs/ 아래, gitignore):
//   <out>.jsonl  경기별 1줄 JSON (경기 종료마다 즉시 append — 중단돼도 보존)
//   <out>.csv    경기별 요약 행
//   <out>.json   전체 경기 배열 + 실행 조건 메타
//   <out>-summary.txt  조합별 승률/종료사유 요약
//
// 경기 종료 규칙 (하네스 자체 시계 — main에는 시간 판정 코드가 없음):
//   - 성 파괴: GameEvents.OnGameEnd 수신 (CastleDestroyed)
//   - 600초 체크포인트: 전체 타일(중립 포함)의 70% 이상 보유 시 승리
//     (판정 브랜치 MatchTimeJudgment와 같은 분모·경계: 정확히 70%도 승리)
//   - 서든데스(600~720초): 먼저 70%에 도달한 쪽 승리
//   - 720초 강제판정: 타일 수 → 성 HP → 골드 → 킬(상대 유닛 사망 수),
//     전부 동률이면 무승부
//   체크포인트/강제 시각은 -balancingCheckpointSec/-balancingForcedSec 로 조정 가능.
//
// 측정 조건 고정:
//   - 양쪽 AI 난이도 Normal (수입 배율 1.0, 생산 배율 1.0)
//   - 시작 골드는 맵 InitialGold (800 - 100 × 중립 광산 수, 200~700)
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
    }

    /// <summary>분 단위 샘플 1개.</summary>
    public struct BalancingSample
    {
        public double T;
        public int TilesBlue, TilesRed;
        public int GoldBlue, GoldRed;
        public int UnitsBlue, UnitsRed;
        public int CastleHpBlue, CastleHpRed;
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
        public int InitialGold = -1;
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

        public BalancingCollector()
        {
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

        public static void Run()
        {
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

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Single);

            s_deadline = EditorApplication.timeSinceStartup + s_watchdogSec;
            s_prevOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            s_prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += Watchdog;
            Debug.Log($"[Balancing] Entering play mode: matches={s_specs.Count} timeScale={s_timeScale} out={s_outName}");
            EditorApplication.EnterPlaymode();
        }

        // ====================================================================
        // 인자 파싱
        // ====================================================================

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

            if (!string.IsNullOrEmpty(specText))
            {
                foreach (string part in specText.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    string[] f = part.Split(',');
                    if (f.Length != 5) continue;
                    s_specs.Add(new BalancingMatchSpec
                    {
                        BlueRace = ParseRace(f[0]),
                        RedRace = ParseRace(f[1]),
                        MapSeed = ulong.Parse(f[2].Trim(), CultureInfo.InvariantCulture),
                        BlueScenarioIndex = int.Parse(f[3].Trim(), CultureInfo.InvariantCulture),
                        RedScenarioIndex = int.Parse(f[4].Trim(), CultureInfo.InvariantCulture),
                    });
                }
                return;
            }

            if (preset == "baseline" || preset == "mirror")
            {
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
                        });
                    }
                }
            }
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
                DifficultyLevel.Normal, s_timeScale, unitySeed);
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
            TakeSample(record, 0d);
            double nextSampleAt = 60d;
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

                if (elapsed >= nextSampleAt)
                {
                    TakeSample(record, nextSampleAt);
                    nextSampleAt += 60d;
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
                    if (HasTileWinRatio(blueTiles, total))
                    {
                        EndByHarness(record, "Blue", "Checkpoint70", elapsed);
                        break;
                    }
                    if (HasTileWinRatio(redTiles, total))
                    {
                        EndByHarness(record, "Red", "Checkpoint70", elapsed);
                        break;
                    }
                    suddenDeath = true;
                }
                else if (grid != null && suddenDeath && elapsed < s_forcedSec)
                {
                    int total = grid.Tiles.Count;
                    if (HasTileWinRatio(grid.CountTilesOwnedBy(TeamId.Blue), total))
                    {
                        EndByHarness(record, "Blue", "SuddenDeath70", elapsed);
                        break;
                    }
                    if (HasTileWinRatio(grid.CountTilesOwnedBy(TeamId.Red), total))
                    {
                        EndByHarness(record, "Red", "SuddenDeath70", elapsed);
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
            s_collector.End();
        }

        /// <summary>전체 타일(중립 포함)의 70% 이상인가. 정확히 70%도 승리.</summary>
        private static bool HasTileWinRatio(int ownedTiles, int totalTiles)
        {
            if (totalTiles <= 0 || ownedTiles < 0) return false;
            return ownedTiles * 10 >= totalTiles * 7;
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

            if (blueTiles != redTiles)
                EndByHarness(record, blueTiles > redTiles ? "Blue" : "Red", "ForcedTiles", elapsed);
            else if (blueCastleHp != redCastleHp)
                EndByHarness(record, blueCastleHp > redCastleHp ? "Blue" : "Red", "ForcedCastleHp", elapsed);
            else if (blueGold != redGold)
                EndByHarness(record, blueGold > redGold ? "Blue" : "Red", "ForcedGold", elapsed);
            else if (blueKills != redKills)
                EndByHarness(record, blueKills > redKills ? "Blue" : "Red", "ForcedKills", elapsed);
            else
                EndByHarness(record, "Draw", "Draw", elapsed);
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
                CastleHpBlue = CastleHp(services, TeamId.Blue, out _),
                CastleHpRed = CastleHp(services, TeamId.Red, out _),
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

        private static void PrepareOutputFiles()
        {
            string dir = LogsDir();
            File.WriteAllText(Path.Combine(dir, s_outName + ".jsonl"), "");
            File.WriteAllText(Path.Combine(dir, s_outName + ".csv"),
                "index,blueRace,redRace,mapSeed,neutralMineCount,initialGold,blueScenarioIndex,blueScenario,redScenarioIndex,redScenario," +
                "timeScale,winner,endReason,durationGameSec,durationRealSec,firstCombatSec,firstDamageSec,firstDeathSec," +
                "producedBlue,producedRed,diedBlue,diedRed,buildingsPlacedBlue,buildingsPlacedRed," +
                "finalTilesBlue,finalTilesRed,totalTiles,finalGoldBlue,finalGoldRed,castleHpBlue,castleHpRed\n");
        }

        private static void FinishRecord(BalancingMatchRecord record)
        {
            s_records.Add(record);
            string dir = LogsDir();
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
            return sb.ToString();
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
                          $"\"castleHpBlue\":{s.CastleHpBlue},\"castleHpRed\":{s.CastleHpRed}}}");
            }
            sb.Append("]}");
            return sb.ToString();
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
            });
        }
    }
}
