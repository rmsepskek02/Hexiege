// ============================================================================
// JudgmentNetworkPlayModeTests.cs
// [test] 헥시즈 판정 일관성 4단계 — MPPM 대체 자동 검증 (PlayMode 통합 테스트)
//
// [왜 MPPM 이 아닌가]
//   MPPM(com.unity.multiplayer.playmode 2.0.2) 가상 플레이어는 메인 에디터
//   GUI 에서 Play 를 눌러야 뜨는 별도 에디터 프로세스이고, 배치(-batchmode /
//   -runTests)에서 가상 플레이어를 띄우는 공개 API 가 없다(CurrentPlayer 는
//   태그 읽기 전용). 이 워크트리에는 PlayMode Scenario 에셋도 없다.
//   그래서 같은 프로세스 안에 Host NetworkManager 와 Client NetworkManager 를
//   하나씩 만들어 127.0.0.1 UnityTransport(UDP)로 실제 NGO 연결을 맺고,
//   실제 NetworkGameEndController 를 스폰해 판정 전파를 검증한다.
//
// [이 방식의 한계 — 실기기와 다른 점]
//   - GameEvents · LocalPlayerTeam · NetworkLinkState · MatchClockState 같은
//     정적 상태는 Host/Client 가 공유한다. 그래서 "양쪽 화면 값 대조"는
//     클라이언트 인스턴스의 NetworkVariable 값처럼 인스턴스별로 갈리는
//     것만 단언하고, 정적 값은 참고로만 본다.
//   - LocalPlayerTeam.Current 는 Host 팀(Blue)으로 고정한다. Client 포기
//     판정은 Host 쪽 TeamOfClientOnHost 가 발신 ClientId 로 가리므로
//     이 고정으로도 실제 경로 그대로 검증된다.
//   - 백그라운드 정지·와이파이 끊김·Relay 경유·실계정 전적 기록은 이
//     테스트로 검증할 수 없다(실기기 몫으로 남는다).
//
// [왜 테스트 프레임워크가 아닌 Editor 하네스인가]
//   게임 코드가 Assembly-CSharp(사전 정의 어셈블리)에 있어 테스트 asmdef 에서
//   참조할 수 없다(asmdef references 에 "Assembly-CSharp" 를 적어도 Unity 가
//   무시한다 — 2026-12-17 실측). 그래서 Assembly-CSharp 를 참조하는
//   Assembly-CSharp-Editor(Editor 폴더)에 하네스를 두고, 배치에서 플레이
//   모드에 들어가 시나리오를 순서대로 실행한다.
//
// 실행: Unity -batchmode -nographics -projectPath <프로젝트>
//       -executeMethod Hexiege.Tests.JudgmentNetworkHarnessEntry.Run
// 결과: Logs/judgment-harness-results.txt (Temp 는 에디터 종료 시 지워짐), 종료 코드 0=전부 통과 / 1=실패 있음
// 주의: 워크트리에는 gitignore 된 SDK 폴더(Assets/Firebase,
//       Assets/ExternalDependencyManager)가 없어 그대로는 컴파일이 막힌다
//       (Firebase·Google.VersionHandler 참조 없음). 본체 프로젝트에서 그
//       폴더들을 복사해 넣어야 실행된다(2026-12-17 실측).
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Hexiege.Application;
using Hexiege.Domain;
using Hexiege.Infrastructure;
using UniRx;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;
using Object = UnityEngine.Object;

namespace Hexiege.Tests
{
    public class JudgmentNetworkHarness
    {
        // ------------------------------------------------------------------
        // 가짜 게임 서비스 — 그리드/골드/건물은 실제 UseCase 를 그대로 쓴다.
        // ------------------------------------------------------------------
        private sealed class FakeServices : IGameServices
        {
            public HexGrid Grid;
            public ResourceUseCase Resource;
            public BuildingPlacementUseCase Placement;

            public HexGrid GetGrid() => Grid;
            public ResourceUseCase GetResource() => Resource;
            public BuildingPlacementUseCase GetBuildingPlacement() => Placement;
            public UnitProductionUseCase GetUnitProduction() => null;
            public UnitSpawnUseCase GetUnitSpawn() => null;
            public PopulationUseCase GetPopulation() => null;
            public UnitMovementUseCase GetMovement() => null;
            public UnitCombatUseCase GetCombatUseCase() => null;
            public TowerCombatUseCase GetTowerCombat() => null;
            public UnitUpgradeUseCase GetUpgradeUseCase() => null;
            public SkillActivationUseCase GetSkillActivationUseCase() => null;
            public StatusEffectSystem GetStatusEffectSystem() => null;
            public MistShrineUseCase GetMistShrineUseCase() => null;
            public IUnitFactory GetUnitFactory() => null;
            public void StartNetworkGame(TeamId localTeam) { }
            public bool IsNetworkGameStarted => false;
        }

        private sealed class Session
        {
            public NetworkManager HostManager;
            public NetworkManager ClientManager;
            public NetworkGameEndController HostController;
            public NetworkGameEndController ClientController;
            public FakeServices Services;
            public BuildingData BlueCastle;
            public BuildingData RedCastle;
            public List<HexCoord> Coords;
            public readonly List<TeamId> GameEndWinners = new List<TeamId>();
            public int RematchAvailableCount;
            public int SuddenDeathCount;
            public readonly List<IDisposable> Subscriptions = new List<IDisposable>();
            public readonly List<GameObject> Objects = new List<GameObject>();
        }

        private static int s_nextPort = 27811;
        private readonly List<Session> _sessions = new List<Session>();

        // PlayerPrefs 원본 보관 (테스트가 사용자 설정을 건드리지 않게 복원)
        private readonly Dictionary<string, string> _savedStringPrefs = new Dictionary<string, string>();
        private readonly Dictionary<string, float> _savedFloatPrefs = new Dictionary<string, float>();
        private static readonly string[] StringPrefKeys =
        {
            "Hexiege.MatchRecord.Pending.v1",
            "Hexiege.MatchRecord.InProgress.v1",
        };
        private static readonly string[] FloatPrefKeys =
        {
            "Hexiege.DebugCheckpointSec",
            "Hexiege.DebugForcedSec",
        };

        public void SetUpPrefs()
        {
            foreach (string key in StringPrefKeys)
                _savedStringPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            foreach (string key in FloatPrefKeys)
                _savedFloatPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : float.NaN;
        }

        public void TearDownPrefs()
        {
            foreach (var kv in _savedStringPrefs)
            {
                if (kv.Value == null) PlayerPrefs.DeleteKey(kv.Key);
                else PlayerPrefs.SetString(kv.Key, kv.Value);
            }
            foreach (var kv in _savedFloatPrefs)
            {
                if (float.IsNaN(kv.Value)) PlayerPrefs.DeleteKey(kv.Key);
                else PlayerPrefs.SetFloat(kv.Key, kv.Value);
            }
            PlayerPrefs.Save();

            MatchTimeJudgment.ResetDebugOverrides();
            NetworkLinkState.ResetForNewRuntime();
            LocalPlayerTeam.Reset();
            NetworkContext.Reset();
            GameServicesLocator.Unregister();
            MatchClockState.Clear();
        }

        // ==================================================================
        // 세션 구성
        // ==================================================================

        /// <summary>
        /// Host+Client 를 연결하고 NetworkGameEndController 를 스폰한 뒤
        /// OnGameStarted 를 발행해 경기 타이머까지 켠 세션을 만든다.
        /// </summary>
        private IEnumerator CreateSession(
            Session session,
            float checkpointSec,
            float forcedSec,
            int blueTiles,
            int redTiles,
            int blueGoldBonus = 0,
            int redCastleDamage = 0,
            bool startMatch = true)
        {
            _sessions.Add(session);
            // 디버그 단축 PlayerPrefs (실기기 검증과 같은 경로로 읽히는지 포함)
            PlayerPrefs.SetFloat("Hexiege.DebugCheckpointSec", checkpointSec);
            PlayerPrefs.SetFloat("Hexiege.DebugForcedSec", forcedSec);
            PlayerPrefs.Save();

            // --- 가짜 서비스: 10x10=100 타일 그리드 ---
            var grid = new HexGrid(10, 10);
            var coords = new List<HexCoord>();
            for (int r = 0; r < 10; r++)
                for (int c = 0; c < 10; c++)
                    coords.Add(HexGrid.OffsetToCube(c, r));
            session.Coords = coords;
            var placement = new BuildingPlacementUseCase(grid);
            session.BlueCastle = placement.PlaceBuilding(BuildingType.Castle, TeamId.Blue, coords[90]);
            session.RedCastle = placement.PlaceBuilding(BuildingType.Castle, TeamId.Red, coords[91]);
            Check.IsNotNull(session.BlueCastle, "Blue Castle 배치 실패");
            Check.IsNotNull(session.RedCastle, "Red Castle 배치 실패");
            // Castle 배치는 자기 타일+인접 타일을 점령하므로, 배치 뒤에
            // 소유권을 원하는 개수대로 정확히 다시 칠한다.
            for (int i = 0; i < coords.Count; i++)
            {
                TeamId owner = i < blueTiles ? TeamId.Blue
                    : i < blueTiles + redTiles ? TeamId.Red
                    : TeamId.Neutral;
                grid.SetOwner(coords[i], owner);
            }
            Debug.Log($"[JudgmentTest] Tiles Blue={grid.CountTilesOwnedBy(TeamId.Blue)} " +
                $"Red={grid.CountTilesOwnedBy(TeamId.Red)} Total={grid.CountCapturableTiles()} " +
                $"BlueCastleHp={session.BlueCastle.Hp} RedCastleHp={session.RedCastle.Hp}");
            if (redCastleDamage > 0) session.RedCastle.TakeDamage(redCastleDamage);

            var resource = new ResourceUseCase(5000);
            if (blueGoldBonus > 0) resource.AddGold(TeamId.Blue, blueGoldBonus);

            session.Services = new FakeServices { Grid = grid, Resource = resource, Placement = placement };
            GameServicesLocator.Register(session.Services);

            LocalPlayerTeam.Set(TeamId.Blue);          // Host 팀
            NetworkContext.Set(isServer: true, isActive: true);
            NetworkLinkState.BeginMatch();
            NetworkLinkState.SetLinkState(InGameLinkPhase.Normal, false,
                InGameLinkBlockMode.None, InGameLinkBlockReason.None);

            // --- 이벤트 기록 ---
            session.Subscriptions.Add(GameEvents.OnGameEnd.Subscribe(e =>
            {
                session.GameEndWinners.Add(e.Winner);
                Debug.Log($"[JudgmentTest] OnGameEnd Winner={e.Winner} Count={session.GameEndWinners.Count}");
            }));
            session.Subscriptions.Add(GameEvents.OnNetworkRematchAvailable.Subscribe(_ =>
                session.RematchAvailableCount++));
            session.Subscriptions.Add(GameEvents.OnSuddenDeathStarted.Subscribe(_ =>
            {
                session.SuddenDeathCount++;
                Debug.Log($"[JudgmentTest] OnSuddenDeathStarted Count={session.SuddenDeathCount}");
            }));

            // --- NetworkManager 2개 ---
            ushort port = (ushort)s_nextPort++;
            session.HostManager = CreateManager(session, "JudgmentTestHost", port);
            session.ClientManager = CreateManager(session, "JudgmentTestClient", port);

            // 프로토콜 버전 승인 설정은 실제 NetworkGameManager 의 private 메서드를
            // 그대로 호출한다(인스턴스 필드는 쓰지 않는 메서드라 미초기화 객체로 충분).
            var ngm = (NetworkGameManager)FormatterServices.GetUninitializedObject(typeof(NetworkGameManager));
            MethodInfo configure = typeof(NetworkGameManager).GetMethod(
                "ConfigureProtocolVersionApproval", BindingFlags.NonPublic | BindingFlags.Instance);
            Check.IsNotNull(configure, "ConfigureProtocolVersionApproval 를 찾지 못했다");

            session.HostManager.SetSingleton();
            configure.Invoke(ngm, null);
            session.ClientManager.SetSingleton();
            configure.Invoke(ngm, null);
            session.HostManager.SetSingleton();

            // --- 컨트롤러 프리팹 (런타임 생성 + 해시 지정) ---
            var prefab = new GameObject("JudgmentTestControllerPrefab");
            // 프리팹이 비활성이면 스폰된 복제본도 비활성으로 남아 IsSpawned 가
            // 서지 않는다(2026-12-17 실측). 활성 상태로 둔다.
            var prefabObject = prefab.AddComponent<NetworkObject>();
            prefab.AddComponent<NetworkGameEndController>();
            SetNetworkObjectHash(prefabObject, 0x48584A01u);
            session.Objects.Add(prefab);
            bool hostPrefabAdded = session.HostManager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
            bool clientPrefabAdded = session.ClientManager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
            Debug.Log($"[JudgmentTest] PrefabRegistered Host={hostPrefabAdded} Client={clientPrefabAdded}");

            // --- 연결 ---
            Check.IsTrue(session.HostManager.StartHost(), "StartHost 실패");
            Check.IsTrue(session.ClientManager.StartClient(), "StartClient 실패");
            yield return WaitUntil(
                () => session.ClientManager.IsConnectedClient
                      && session.HostManager.ConnectedClientsList.Count >= 2,
                10f, "Client 연결");
            Debug.Log($"[JudgmentTest] Connected Port={port} HostClients={session.HostManager.ConnectedClientsList.Count}");

            // --- 스폰 ---
            var hostObject = session.HostManager.SpawnManager.InstantiateAndSpawn(prefabObject);
            Check.IsNotNull(hostObject, "InstantiateAndSpawn 실패");
            hostObject.name = "JudgmentTestControllerHost";
            session.Objects.Add(hostObject.gameObject);
            session.HostController = hostObject.GetComponent<NetworkGameEndController>();

            float spawnDeadline = Time.realtimeSinceStartup + 10f;
            float nextDiag = Time.realtimeSinceStartup + 2f;
            while (true)
            {
                session.ClientController = FindClientController(session.HostController);
                if (session.ClientController != null && session.ClientController.IsSpawned) break;
                if (Time.realtimeSinceStartup > nextDiag)
                {
                    nextDiag = Time.realtimeSinceStartup + 2f;
                    var all = Object.FindObjectsByType<NetworkGameEndController>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Debug.Log($"[JudgmentTest] SpawnDiag Controllers={all.Length} " +
                        $"HostSpawnedObjects={session.HostManager.SpawnManager.SpawnedObjects.Count} " +
                        $"ClientSpawnedObjects={session.ClientManager.SpawnManager.SpawnedObjects.Count} " +
                        $"ClientConnected={session.ClientManager.IsConnectedClient}");
                    foreach (var c in all)
                        Debug.Log($"[JudgmentTest] SpawnDiag Ctrl Name={c.name} Active={c.gameObject.activeInHierarchy} " +
                            $"IsSpawned={c.IsSpawned} IsServer={c.IsServer} IsClient={c.IsClient}");
                }
                if (Time.realtimeSinceStartup > spawnDeadline)
                    Check.Fail("시간 초과(10초): Client 쪽 컨트롤러 스폰");
                yield return null;
            }
            Debug.Log("[JudgmentTest] Controller spawned on host and client");

            if (startMatch)
            {
                GameEvents.OnGameStarted.OnNext(Unit.Default);
                yield return null;
                Check.AreEqual(checkpointSec, MatchTimeJudgment.CheckpointSec, 0.001,
                    "디버그 단축 체크포인트가 PlayerPrefs 에서 적용되지 않았다");
                Check.AreEqual(forcedSec, MatchTimeJudgment.ForcedSec, 0.001,
                    "디버그 단축 강제 판정 시각이 PlayerPrefs 에서 적용되지 않았다");
            }
        }

        private NetworkManager CreateManager(Session session, string name, ushort port)
        {
            var go = new GameObject(name);
            session.Objects.Add(go);
            var transport = go.AddComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", port, "127.0.0.1");
            var manager = go.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                EnableSceneManagement = false,
                ForceSamePrefabs = false,
                PlayerPrefab = null,
                NetworkTransport = transport,
            };
            return manager;
        }

        private static void SetNetworkObjectHash(NetworkObject networkObject, uint hash)
        {
            // GlobalObjectIdHash 는 internal 이라 리플렉션으로 지정한다.
            // (에셋 프리팹을 만들지 않고 런타임 프리팹을 양쪽 레지스트리에
            //  같은 해시로 등록하기 위한 테스트 전용 처리)
            foreach (string fieldName in new[] { "GlobalObjectIdHash", "PrefabGlobalObjectIdHash" })
            {
                FieldInfo field = typeof(NetworkObject).GetField(fieldName,
                    BindingFlags.NonPublic | BindingFlags.Instance);
                Check.IsNotNull(field, $"NetworkObject.{fieldName} 필드를 찾지 못했다");
                field.SetValue(networkObject, hash);
            }
        }

        private static NetworkGameEndController FindClientController(NetworkGameEndController hostController)
        {
            foreach (var controller in Object.FindObjectsByType<NetworkGameEndController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (controller != hostController && controller.IsSpawned && !controller.IsServer)
                    return controller;
            }
            return null;
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            Check.IsNotNull(field, $"{target.GetType().Name}.{fieldName} 필드를 찾지 못했다");
            return (T)field.GetValue(target);
        }


        /// <summary>실시간 대기 (하네스 실행기가 직접 미는 열거자라 WaitForSeconds 대신 쓴다).</summary>
        private static IEnumerator WaitRealtime(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSec, string what)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSec;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Check.Fail($"시간 초과({timeoutSec}초): {what}");
                yield return null;
            }
        }

        private IEnumerator DestroySession(Session session)
        {
            foreach (var sub in session.Subscriptions) sub.Dispose();
            if (session.ClientManager != null && session.ClientManager.IsListening)
                session.ClientManager.Shutdown();
            if (session.HostManager != null && session.HostManager.IsListening)
                session.HostManager.Shutdown();
            yield return null;
            yield return null;
            foreach (var go in session.Objects)
            {
                if (go != null) Object.Destroy(go);
            }
            // Client 쪽 복제본은 Objects 에 없으므로 따로 지운다.
            // (안 지우면 다음 시나리오에서 옛 컨트롤러가 RPC·이벤트를 또 받아
            //  판정이 중복·오염된다 — 2026-12-17 실측)
            foreach (var controller in Object.FindObjectsByType<NetworkGameEndController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.Destroy(controller.gameObject);
            }
            yield return null;
            yield return null;
        }

        /// <summary>
        /// 시나리오가 실패로 끝나 DestroySession 을 못 거친 경우까지 포함해
        /// 남은 매니저·컨트롤러·구독을 전부 정리한다.
        /// </summary>
        private IEnumerator CleanupAll()
        {
            foreach (var session in _sessions)
            {
                foreach (var sub in session.Subscriptions) sub.Dispose();
                session.Subscriptions.Clear();
            }
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (manager.IsListening) manager.Shutdown();
            }
            yield return null;
            yield return null;
            foreach (var controller in Object.FindObjectsByType<NetworkGameEndController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.Destroy(controller.gameObject);
            }
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.Destroy(manager.gameObject);
            }
            yield return null;
            yield return null;
        }

        private static void AssertWinners(Session session, TeamId expected, int minimumCount)
        {
            // 같은 프로세스 다중 NetworkManager 에서는 ClientRpc 가 한 번 더
            // 배달되는 경우가 있어(2026-12-17 실측: AnnounceWinnerClientRpc 가
            // Client 쪽에서 2회 실행돼 OnGameEnd 가 3회 발행) 횟수는 하한으로만
            // 보고, 승자가 전부 같은지를 단언한다. 실기기에서는 기기마다 1회다.
            Check.IsTrue(session.GameEndWinners.Count >= minimumCount,
                $"OnGameEnd 발행 횟수 부족 (실제: {string.Join(",", session.GameEndWinners)})");
            foreach (TeamId winner in session.GameEndWinners)
                Check.AreEqual(expected, winner, "승자 불일치");
        }

        // ==================================================================
        // 포기 판정 전파
        // ==================================================================

        public IEnumerator ClientForfeit_PropagatesBlueWinToBothSides()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 60f, forcedSec: 90f,
                blueTiles: 40, redTiles: 40);

            // Client(Red) 포기 → Host 가 발신 ClientId 로 팀을 가려 Blue 승리 발표
            session.ClientController.RequestForfeit();
            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 5f, "포기 판정 전파");
            yield return WaitRealtime(0.5f);

            // Host 발행 1회 + Client 수신 재발행 1회, 양쪽 모두 Blue
            AssertWinners(session, TeamId.Blue, 2);
            Check.IsTrue(session.RematchAvailableCount >= 2,
                "AnnounceWinnerClientRpc 가 Host/Client 양쪽에서 실행되지 않았다");
            Debug.Log("[JudgmentTest] PASS ClientForfeit -> Blue x2");

            yield return DestroySession(session);
        }

        public IEnumerator HostForfeit_PropagatesRedWinToBothSides()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 60f, forcedSec: 90f,
                blueTiles: 40, redTiles: 40);

            session.HostController.RequestForfeit();
            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 5f, "Host 포기 판정 전파");
            yield return WaitRealtime(0.5f);

            AssertWinners(session, TeamId.Red, 2);
            Check.IsTrue(session.RematchAvailableCount >= 2,
                "AnnounceWinnerClientRpc 가 Host/Client 양쪽에서 실행되지 않았다");
            Debug.Log("[JudgmentTest] PASS HostForfeit -> Red x2");

            yield return DestroySession(session);
        }

        // ==================================================================
        // 성 파괴 판정 전파
        // ==================================================================

        public IEnumerator CastleDestroyed_PropagatesWinner_AndSecondCastleIgnored()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 60f, forcedSec: 90f,
                blueTiles: 40, redTiles: 40);

            using (var gameEndUseCase = new GameEndUseCase())
            {
                // Red 성 파괴 → Blue 승리 (Host GameEndUseCase → 발표 → Client 수신)
                GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(session.RedCastle));
                yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 5f, "성 파괴 판정 전파");
                yield return WaitRealtime(0.5f);
                AssertWinners(session, TeamId.Blue, 2);
                int countAfterFirst = session.GameEndWinners.Count;

                // 확정 뒤 반대 성이 무너져도 판정은 바뀌지 않는다
                GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(session.BlueCastle));
                yield return WaitRealtime(0.7f);
                Check.AreEqual(countAfterFirst, session.GameEndWinners.Count,
                    "확정 뒤 반대 성 파괴로 OnGameEnd 가 또 발행됐다");
                AssertWinners(session, TeamId.Blue, 2);
            }
            Debug.Log("[JudgmentTest] PASS CastleDestroyed -> Blue x2, second castle ignored");

            yield return DestroySession(session);
        }

        // ==================================================================
        // 타이머 동기화
        // ==================================================================

        public IEnumerator MatchTimer_ClientNetworkVariableTracksHostElapsed()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 30f, forcedSec: 45f,
                blueTiles: 40, redTiles: 40);

            yield return WaitRealtime(2.6f);

            var hostSync = GetPrivateField<NetworkVariable<double>>(
                session.HostController, "_matchElapsedSync");
            var clientSync = GetPrivateField<NetworkVariable<double>>(
                session.ClientController, "_matchElapsedSync");
            Debug.Log($"[JudgmentTest] Timer HostSync={hostSync.Value:F2} ClientSync={clientSync.Value:F2} " +
                      $"ClockStateRunning={MatchClockState.IsRunning} ClockElapsed={MatchClockState.ElapsedSec:F2}");

            Check.Greater(hostSync.Value, 1.8, "Host 타이머가 진행하지 않았다");
            Check.Greater(clientSync.Value, 1.3, "Client 가 경과 시간을 전파받지 못했다");
            Check.LessOrEqual(Math.Abs(hostSync.Value - clientSync.Value), 1.1,
                "Host/Client 타이머 오차가 전파 간격(0.5초) 범위를 넘었다");
            Check.IsTrue(MatchClockState.IsRunning, "표시용 타이머 상태가 켜지지 않았다");
            Check.Greater(MatchClockState.ElapsedSec, 1.3, "표시용 경과 시간이 진행하지 않았다");

            yield return DestroySession(session);
        }

        // ==================================================================
        // 시간 판정 — 체크포인트 / 서든데스 / 강제 판정 / 무승부
        // ==================================================================

        public IEnumerator Checkpoint_Exactly70Percent_BlueWinsWithoutSuddenDeath()
        {
            var session = new Session();
            // 전체 100타일 중 Blue 70 = 정확히 70% → 체크포인트 승리 (결정 7번)
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 30f,
                blueTiles: 70, redTiles: 10);

            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 8f, "체크포인트 70% 판정");
            AssertWinners(session, TeamId.Blue, 2);
            Check.AreEqual(0, session.SuddenDeathCount, "70% 달성인데 서든데스로 들어갔다");
            Debug.Log("[JudgmentTest] PASS Checkpoint exactly 70% -> Blue");

            yield return DestroySession(session);
        }

        public IEnumerator Checkpoint_69Percent_EntersSuddenDeath_ThenTile70Wins()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 30f,
                blueTiles: 69, redTiles: 10);

            yield return WaitUntil(() => session.SuddenDeathCount >= 2, 8f, "서든데스 진입 전파");
            Check.AreEqual(0, session.GameEndWinners.Count, "69% 인데 체크포인트에서 경기가 끝났다");
            Check.IsTrue(MatchClockState.IsSuddenDeath, "서든데스 표시 상태가 켜지지 않았다");
            Debug.Log("[JudgmentTest] SuddenDeath entered on both sides");

            // 서든데스 중 70% 달성 → 즉시 승리
            session.Services.Grid.SetOwner(session.Coords[79], TeamId.Blue); // 69 -> 70
            GameEvents.OnTileOwnerChanged.OnNext(
                new TileOwnerChangedEvent(session.Coords[79], TeamId.Blue));
            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 5f, "서든데스 70% 판정");
            AssertWinners(session, TeamId.Blue, 2);
            Debug.Log("[JudgmentTest] PASS SuddenDeath tile 70% -> Blue");

            yield return DestroySession(session);
        }

        public IEnumerator SuddenDeath_CastleDestroyed_WinsImmediately()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 30f,
                blueTiles: 40, redTiles: 40);

            yield return WaitUntil(() => session.SuddenDeathCount >= 2, 8f, "서든데스 진입");

            using (var gameEndUseCase = new GameEndUseCase())
            {
                GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(session.BlueCastle));
                yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 5f, "서든데스 성 파괴 판정");
                AssertWinners(session, TeamId.Red, 2);
            }
            Debug.Log("[JudgmentTest] PASS SuddenDeath castle destroyed -> Red");

            yield return DestroySession(session);
        }

        public IEnumerator ForcedJudgment_AllTied_IsDrawOnBothSides()
        {
            var session = new Session();
            // 타일 40:40, 성 체력 동일, 골드 동일, 킬 0:0 → 전부 동률 무승부
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 2.6f,
                blueTiles: 40, redTiles: 40);

            yield return WaitUntil(() => session.SuddenDeathCount >= 2, 8f, "서든데스 진입");
            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 8f, "강제 판정 무승부 전파");

            AssertWinners(session, TeamId.Neutral, 2);
            Check.AreEqual(MatchEndCause.Draw, NetworkLinkState.MatchEndCause,
                "무승부 사유(MatchEndCause.Draw)가 적히지 않았다");
            Debug.Log("[JudgmentTest] PASS Forced all tied -> Draw (Neutral x2)");

            yield return DestroySession(session);
        }

        public IEnumerator ForcedJudgment_TileCountDecides()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 2.6f,
                blueTiles: 45, redTiles: 40);

            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 10f, "강제 판정(타일)");
            AssertWinners(session, TeamId.Blue, 2);
            Debug.Log("[JudgmentTest] PASS Forced tiles 45:40 -> Blue");

            yield return DestroySession(session);
        }

        public IEnumerator ForcedJudgment_CastleHpDecidesWhenTilesTied()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 2.6f,
                blueTiles: 40, redTiles: 40, redCastleDamage: 100);

            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 10f, "강제 판정(성 체력)");
            AssertWinners(session, TeamId.Blue, 2);
            Debug.Log("[JudgmentTest] PASS Forced castle HP -> Blue");

            yield return DestroySession(session);
        }

        public IEnumerator ForcedJudgment_GoldDecidesWhenTilesAndCastleTied()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 2.6f,
                blueTiles: 40, redTiles: 40, blueGoldBonus: 100);

            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 10f, "강제 판정(골드)");
            AssertWinners(session, TeamId.Blue, 2);
            Debug.Log("[JudgmentTest] PASS Forced gold -> Blue");

            yield return DestroySession(session);
        }

        public IEnumerator ForcedJudgment_KillsDecideWhenAllElseTied()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 1f, forcedSec: 3.2f,
                blueTiles: 40, redTiles: 40);

            // Red 유닛 사망 = Blue 킬 1 (Host 집계)
            var redUnit = new UnitData(UnitType.LittleKnight, TeamId.Red, session.Coords[50],
                maxHp: 100, attackPower: 10, attackRange: 1f, detectRange: 2f);
            GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(redUnit));

            yield return WaitUntil(() => session.GameEndWinners.Count >= 2, 10f, "강제 판정(킬)");
            AssertWinners(session, TeamId.Blue, 2);
            Debug.Log("[JudgmentTest] PASS Forced kills 1:0 -> Blue");

            yield return DestroySession(session);
        }

        // ==================================================================
        // 프로토콜 버전 체크
        // ==================================================================

        public IEnumerator ProtocolVersion_OldVersionClientIsRejected()
        {
            var session = new Session();
            _sessions.Add(session);
            // 세션 구성 중 Client payload 를 구버전(v1)으로 바꿔야 하므로
            // CreateSession 을 쓰지 않고 연결 단계만 직접 구성한다.
            ushort port = (ushort)s_nextPort++;
            session.HostManager = CreateManager(session, "JudgmentTestHost", port);
            session.ClientManager = CreateManager(session, "JudgmentTestClient", port);

            var ngm = (NetworkGameManager)FormatterServices.GetUninitializedObject(typeof(NetworkGameManager));
            MethodInfo configure = typeof(NetworkGameManager).GetMethod(
                "ConfigureProtocolVersionApproval", BindingFlags.NonPublic | BindingFlags.Instance);
            Check.IsNotNull(configure);

            session.HostManager.SetSingleton();
            configure.Invoke(ngm, null);
            session.ClientManager.SetSingleton();
            configure.Invoke(ngm, null);
            // 구버전 빌드가 보내는 payload 로 교체 (HXGP 표식 + 버전 1)
            session.ClientManager.NetworkConfig.ConnectionData = new byte[]
            {
                (byte)'H', (byte)'X', (byte)'G', (byte)'P', 1, 0, 0, 0,
            };
            session.HostManager.SetSingleton();

            Check.IsTrue(session.HostManager.StartHost(), "StartHost 실패");
            Check.IsTrue(session.ClientManager.StartClient(), "StartClient 실패");

            // 거절되면 연결이 성립하지 않고 Host 쪽에도 Client 가 남지 않는다
            yield return WaitRealtime(4f);
            Debug.Log($"[JudgmentTest] OldVersion ClientConnected={session.ClientManager.IsConnectedClient} " +
                      $"HostClients={session.HostManager.ConnectedClientsList.Count} " +
                      $"DisconnectReason={session.ClientManager.DisconnectReason}");
            Check.IsFalse(session.ClientManager.IsConnectedClient,
                "구버전(v1) Client 가 연결 승인됐다");
            Check.AreEqual(1, session.HostManager.ConnectedClientsList.Count,
                "거절된 Client 가 Host 연결 목록에 남아 있다");

            yield return DestroySession(session);
        }

        public IEnumerator ProtocolVersion_SameVersionClientConnectsAndSpawns()
        {
            var session = new Session();
            yield return CreateSession(session, checkpointSec: 60f, forcedSec: 90f,
                blueTiles: 40, redTiles: 40);

            Check.IsTrue(session.ClientManager.IsConnectedClient);
            Check.AreEqual(2, session.HostManager.ConnectedClientsList.Count);
            Check.IsTrue(session.HostController.IsSpawned);
            Check.IsTrue(session.ClientController.IsSpawned);
            Debug.Log($"[JudgmentTest] PASS SameVersion v{GameProtocolVersion.Current} connected + spawned");

            yield return DestroySession(session);
        }

        // ==================================================================
        // 시나리오 실행기 — 실패해도 다음 시나리오를 계속 돌리고 결과를 모은다
        // ==================================================================

        public IEnumerator RunAll(Action<string, int> onFinished)
        {
            var scenarios = new (string Name, Func<IEnumerator> Run)[]
            {
                ("ClientForfeit_PropagatesBlueWinToBothSides", ClientForfeit_PropagatesBlueWinToBothSides),
                ("HostForfeit_PropagatesRedWinToBothSides", HostForfeit_PropagatesRedWinToBothSides),
                ("CastleDestroyed_PropagatesWinner_AndSecondCastleIgnored", CastleDestroyed_PropagatesWinner_AndSecondCastleIgnored),
                ("MatchTimer_ClientNetworkVariableTracksHostElapsed", MatchTimer_ClientNetworkVariableTracksHostElapsed),
                ("Checkpoint_Exactly70Percent_BlueWinsWithoutSuddenDeath", Checkpoint_Exactly70Percent_BlueWinsWithoutSuddenDeath),
                ("Checkpoint_69Percent_EntersSuddenDeath_ThenTile70Wins", Checkpoint_69Percent_EntersSuddenDeath_ThenTile70Wins),
                ("SuddenDeath_CastleDestroyed_WinsImmediately", SuddenDeath_CastleDestroyed_WinsImmediately),
                ("ForcedJudgment_AllTied_IsDrawOnBothSides", ForcedJudgment_AllTied_IsDrawOnBothSides),
                ("ForcedJudgment_TileCountDecides", ForcedJudgment_TileCountDecides),
                ("ForcedJudgment_CastleHpDecidesWhenTilesTied", ForcedJudgment_CastleHpDecidesWhenTilesTied),
                ("ForcedJudgment_GoldDecidesWhenTilesAndCastleTied", ForcedJudgment_GoldDecidesWhenTilesAndCastleTied),
                ("ForcedJudgment_KillsDecideWhenAllElseTied", ForcedJudgment_KillsDecideWhenAllElseTied),
                ("ProtocolVersion_OldVersionClientIsRejected", ProtocolVersion_OldVersionClientIsRejected),
                ("ProtocolVersion_SameVersionClientConnectsAndSpawns", ProtocolVersion_SameVersionClientConnectsAndSpawns),
            };

            string filter = JudgmentNetworkHarnessEntry.ScenarioFilter;
            var report = new StringBuilder();
            int failures = 0;
            int ran = 0;
            foreach (var scenario in scenarios)
            {
                if (!string.IsNullOrEmpty(filter) && !scenario.Name.Contains(filter)) continue;
                ran++;
                SetUpPrefs();
                string failure = null;
                float startedAt = Time.realtimeSinceStartup;
                // yield return 을 try/catch 로 감쌀 수 없어 열거자를 직접 한 프레임씩 민다.
                var stack = new Stack<IEnumerator>();
                stack.Push(scenario.Run());
                float waitUntil = 0f;
                while (stack.Count > 0 && failure == null)
                {
                    if (Time.realtimeSinceStartup < waitUntil)
                    {
                        yield return null;
                        continue;
                    }
                    bool moved;
                    try
                    {
                        moved = stack.Peek().MoveNext();
                    }
                    catch (Exception e)
                    {
                        failure = e.GetType().Name + ": " + e.Message;
                        break;
                    }
                    if (!moved)
                    {
                        stack.Pop();
                        yield return null;
                        continue;
                    }
                    object current = stack.Peek().Current;
                    if (current is IEnumerator nested)
                    {
                        stack.Push(nested);
                    }
                    else if (current is WaitForSeconds wait)
                    {
                        // WaitForSeconds 의 초는 내부 필드라 리플렉션으로 읽는다.
                        var field = typeof(WaitForSeconds).GetField("m_Seconds",
                            BindingFlags.NonPublic | BindingFlags.Instance);
                        float seconds = field != null ? (float)field.GetValue(wait) : 0f;
                        waitUntil = Time.realtimeSinceStartup + seconds;
                        yield return null;
                    }
                    else
                    {
                        yield return null;
                    }
                }
                yield return CleanupAll();
                TearDownPrefs();
                float elapsed = Time.realtimeSinceStartup - startedAt;
                if (failure == null)
                {
                    report.AppendLine($"PASS {scenario.Name} ({elapsed:F1}s)");
                    Debug.Log($"[JudgmentTest] PASS {scenario.Name} ({elapsed:F1}s)");
                }
                else
                {
                    failures++;
                    report.AppendLine($"FAIL {scenario.Name} ({elapsed:F1}s) {failure}");
                    Debug.LogError($"[JudgmentTest] FAIL {scenario.Name}: {failure}");
                }
                yield return WaitRealtime(0.3f);
            }

            report.AppendLine($"TOTAL {ran} PASS {ran - failures} FAIL {failures}");
            onFinished(report.ToString(), failures == 0 ? 0 : 1);
        }
    }

    /// <summary>단언 실패 예외. 하네스 실행기가 잡아 FAIL 로 기록한다.</summary>
    public sealed class JudgmentCheckException : Exception
    {
        public JudgmentCheckException(string message) : base(message) { }
    }

    /// <summary>NUnit 대신 쓰는 최소 단언 모음 (테스트 프레임워크 참조 불가 사유는 파일 머리 참조).</summary>
    public static class Check
    {
        public static void Fail(string message) => throw new JudgmentCheckException(message);

        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition) Fail(message ?? "IsTrue 실패");
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition) Fail(message ?? "IsFalse 실패");
        }

        public static void IsNotNull(object value, string message = null)
        {
            if (value == null) Fail(message ?? "IsNotNull 실패");
        }

        public static void AreEqual<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                Fail($"{message ?? "AreEqual 실패"} (expected={expected}, actual={actual})");
        }

        public static void AreEqual(double expected, double actual, double delta, string message = null)
        {
            if (Math.Abs(expected - actual) > delta)
                Fail($"{message ?? "AreEqual 실패"} (expected={expected}, actual={actual}, delta={delta})");
        }

        public static void Greater(double actual, double expected, string message = null)
        {
            if (!(actual > expected))
                Fail($"{message ?? "Greater 실패"} (actual={actual}, expected>{expected})");
        }

        public static void LessOrEqual(double actual, double expected, string message = null)
        {
            if (!(actual <= expected))
                Fail($"{message ?? "LessOrEqual 실패"} (actual={actual}, expected<={expected})");
        }
    }

    /// <summary>
    /// 배치 진입점. 플레이 모드에 들어가 하네스를 돌리고 결과 파일과
    /// 종료 코드로 결과를 남긴 뒤 에디터를 종료한다.
    /// </summary>
    public static class JudgmentNetworkHarnessEntry
    {
        private static int s_exitCode = 1;
        private static string s_report = "NO RESULT";
        private static double s_deadline;
        private static Stack<IEnumerator> s_driver;
        private static bool s_prevOptionsEnabled;
        private static EnterPlayModeOptions s_prevOptions;

        public static string ScenarioFilter { get; private set; }

        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-judgmentFilter") ScenarioFilter = args[i + 1];
            s_deadline = EditorApplication.timeSinceStartup + 300d;
            s_prevOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            s_prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += Watchdog;
            Debug.Log("[JudgmentTest] Entering play mode");
            EditorApplication.EnterPlaymode();
        }

        private static void Watchdog()
        {
            if (EditorApplication.timeSinceStartup > s_deadline)
            {
                EditorApplication.update -= Watchdog;
                WriteReport("TIMEOUT after 300s\n" + s_report);
                Debug.LogError("[JudgmentTest] TIMEOUT");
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
                s_report = "HARNESS ERROR " + e.GetType().Name + ": " + e.Message;
                s_exitCode = 1;
                Debug.LogError("[JudgmentTest] " + s_report);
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
                // Editor 폴더 스크립트는 MonoBehaviour 컴포넌트로 붙일 수 없어
                // EditorApplication.update 로 열거자를 직접 한 프레임씩 민다.
                var harness = new JudgmentNetworkHarness();
                s_driver = new Stack<IEnumerator>();
                s_driver.Push(harness.RunAll((report, exitCode) =>
                {
                    s_report = report;
                    s_exitCode = exitCode;
                    EditorApplication.ExitPlaymode();
                }));
                EditorApplication.update += Drive;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                EditorApplication.update -= Watchdog;
                EditorSettings.enterPlayModeOptionsEnabled = s_prevOptionsEnabled;
                EditorSettings.enterPlayModeOptions = s_prevOptions;
                WriteReport(s_report);
                Debug.Log($"[JudgmentTest] Finished exitCode={s_exitCode}\n{s_report}");
                EditorApplication.Exit(s_exitCode);
            }
        }

        private static void WriteReport(string report)
        {
            string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Logs",
                "judgment-harness-results.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, report);
        }
    }
}
