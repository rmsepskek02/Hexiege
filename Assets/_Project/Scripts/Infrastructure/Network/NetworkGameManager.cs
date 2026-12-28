// ============================================================================
// NetworkGameManager.cs
// 네트워크 게임 세션 전체 흐름을 관리하는 MonoBehaviour.
//
// 역할:
//   - UGS 초기화 (UnityServicesInitializer)
//   - Host 게임 시작: Relay 생성 → Lobby 생성 → NetworkManager.StartHost()
//   - Client 게임 참가: Lobby 참가 → Relay Join Code 추출 → JoinRelay → NetworkManager.StartClient()
//   - 연결 해제: NetworkManager 종료 + Lobby 나가기
//   - Host Heartbeat 코루틴 관리
//
// 배치:
//   씬에 빈 GameObject "NetworkGameManager" 를 만들고 이 컴포넌트 부착.
//   DontDestroyOnLoad 로 씬 전환에도 유지됨.
//
// 아키텍처:
//   Infrastructure 레이어 — 외부 서비스와 Unity 게임 오브젝트의 교차점.
//   NetworkBehaviour 는 아니므로 Presentation 레이어 규칙과 분리됨.
//   다만 MonoBehaviour 로서 코루틴 실행 및 씬 생명주기 관리 담당.
// ============================================================================

using System;
using System.Collections; // IEnumerator — 한 프레임 뒤에 이벤트를 발행하는 코루틴용
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hexiege.Application; // GameEvents (씬 전환을 Presentation에 위임하는 이벤트 채널)
                           // GameLog / LogEvent (두 축 로그 facade — LogRules.md 1.2)

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 네트워크 게임 세션 전체 흐름 관리 MonoBehaviour.
    /// 씬에 하나만 배치. DontDestroyOnLoad 로 씬 전환 유지.
    /// </summary>
    public class NetworkGameManager : MonoBehaviour
    {
        // ====================================================================
        // Inspector 배선 — 무작위 맵 3단계 I
        // ====================================================================

        [Header("Random Map")]
        [Tooltip("맵 전송 전용 NetworkObject 프리팹. NetworkObject + NetworkMapTransfer 컴포넌트가 " +
                 "부착된 프리팹을 연결한다. Host 가 로비에서 이것을 동적 스폰해 맵을 보낸다. " +
                 "🔴 이 프리팹은 Resources/Config/DefaultNetworkPrefabs.asset 의 네트워크 프리팹 " +
                 "목록에도 반드시 등록되어 있어야 한다(등록되지 않으면 Spawn 이 실패한다).")]
        [SerializeField] private GameObject _mapTransferPrefab;

        /// <summary>[2026-12-17 1-5] 프로토콜 버전이 다를 때 사용자에게 보이는 안내.</summary>
        private const string ProtocolMismatchMessage =
            "상대와 게임 버전이 다릅니다. 최신 버전으로 업데이트한 뒤 다시 시도해주세요.";

        /// <summary>
        /// [2026-12-20 버전 불일치 안내 — Plan 12절] 위 안내 문구를 화면 쪽에서도 쓸 수 있게 연다
        /// (누가 옛 버전인지 모를 때 그대로 보여 준다).
        /// </summary>
        public static string ProtocolMismatchNotice => ProtocolMismatchMessage;

        /// <summary>
        /// [2026-12-20 버전 불일치 안내 — Plan 12절] 버전이 달라 경기에 못 들어갔다 — 랜덤 매칭 준비 <b>바깥</b>
        /// (코드로 참가 · 연결 승인 거절)에서 발행한다. 랜덤 준비 중의 불일치는 기존대로
        /// <see cref="OnRandomMatchPreparationFailed"/>(사유 "ProtocolVersionMismatch")로 알리고, 정보는 <see cref="LastVersionMismatch"/> 에 둔다.
        /// </summary>
        public event Action<VersionMismatchInfo> OnVersionMismatch;

        /// <summary>가장 최근 버전 불일치 정보(화면이 팝업을 고를 때 읽는다).</summary>
        public VersionMismatchInfo LastVersionMismatch { get; private set; }

        /// <summary>랜덤 준비 실패 사유 값 — 버전 불일치(기존 값 그대로).</summary>
        public const string ProtocolMismatchPreparationReason = "ProtocolVersionMismatch";

        // ====================================================================
        // 이벤트 — 외부 UI 가 구독하여 상태 갱신에 활용
        // ====================================================================

        /// <summary>UGS 초기화 완료. playerId 전달.</summary>
        public event Action<string> OnInitialized;

        /// <summary>Host 게임 시작 완료. 로비 코드 전달.</summary>
        public event Action<string> OnHostStarted;

        /// <summary>Client 접속 완료.</summary>
        public event Action OnClientConnected;

        /// <summary>랜덤 최초 경기의 접속·맵 준비가 끝나지 못했음을 로비에 한 번 알린다.</summary>
        public event Action<string> OnRandomMatchPreparationFailed;

        /// <summary>초기화 또는 세션 중 오류 발생. 에러 메시지 전달.</summary>
        public event Action<string> OnError;

        /// <summary>연결 해제 완료.</summary>
        public event Action OnDisconnected;

        /// <summary>
        /// 2명(또는 그 이상) 클라이언트 접속이 완료되어 게임 시작 가능 상태가 되었을 때 발행.
        /// LobbyUI가 로비 패널 숨김 처리를 위해 구독.
        /// 이벤트 매개변수: 현재까지 접속 완료한 클라이언트 수.
        ///
        /// 이전에는 LobbyUI가 NetworkManager.OnClientConnectedCallback을 직접 구독해
        /// ConnectedClientsList.Count로 판정했으나, Presentation 레이어가 Unity.Netcode에 직접 의존하지 않도록
        /// 책임을 Infrastructure 레이어인 본 매니저로 이전.
        /// </summary>
        public event Action<int> OnAllPlayersReady;

        /// <summary>
        /// 클라이언트 측에서 서버 연결이 끊겼을 때 발행.
        /// NetworkStatusUI가 연결 끊김 팝업 표시를 위해 구독.
        ///
        /// 서버 측은 ReconnectionHandler가 별도 처리하므로 이 이벤트는 발행되지 않는다.
        /// (서버는 자신의 LocalClientId 끊김만 인지하므로 이 이벤트와 무관)
        /// </summary>
        public event Action OnServerDisconnected;

        /// <summary>
        /// [무작위 맵 3단계 I] 맵 준비·전송이 실패해 <b>전투 씬으로 넘어가지 않았다.</b>
        /// 인자는 진단용 사유 문자열이다.
        ///
        /// 🔴 구독자(BattleViewModel)가 반드시 해야 하는 일은 <b>로딩 UI 를 내리는 것</b>이다.
        ///    안 내리면 화면이 "게임에 접속하는 중..." 에서 영영 멈춘다.
        /// ✅ [2026-10-12 사양 개정] 구독자는 로딩을 내린 뒤 <b>방을 나가고</b>(연결 종료 · 화면은 로비 메인)
        ///    <b>알림 모달</b>(버튼 하나)을 띄운다(공통 UI 규칙 M-2). 종전의 재시도 · 로비 두 버튼은 없어졌다 —
        ///    다시 하려면 방을 새로 만든다.
        /// ✅ 접속한 쪽(상대방)은 이 이벤트가 아니라 <see cref="OnMapFailureNoticeReceived"/> 나
        ///    <see cref="OnServerDisconnected"/> 로 같은 실패를 안다. 이 이벤트는 호스트 안의 C# 이벤트다.
        /// 🔴 <b>발행 시점은 접속한 쪽에 실패 통보(ClientRpc)를 보낸 다음 프레임이다.</b> 통보를 먼저 보내고
        ///    호스트가 방을 나가야 통보가 나갈 자리가 남기 때문이다(실패 게이트 주석 참조).
        /// ⚠️ 팝업을 띄우는 일은 <b>이 클래스가 하지 않는다.</b> 이 클래스(Infrastructure)가 화면(Presentation)을
        ///    부르는 것은 레이어 역방향이라 금지이고, 그래서 이 이벤트를 받는 쪽(ViewModel)이 띄운다.
        /// ⚠️ 발행되는 것은 <b>최초 경기 회차</b>뿐이다. 재경기 회차의 실패는 이 이벤트가 아니라
        ///    <see cref="BeginRematchMapTransfer"/> 에 넘어온 실패 콜백(결과 화면)으로 간다.
        /// </summary>
        public event Action<string> OnMapTransferFailed;

        /// <summary>
        /// [접속한 쪽 전용] 호스트가 「맵 준비가 실패해 경기를 열 수 없다」고 <b>알려 왔다</b>(2026-10-12).
        /// 인자가 없다 — 사유로 안내 문구를 가르지 않으므로 사유를 나를 이유가 없다.
        ///
        /// [초급자용 설명] 이 이벤트는 호스트가 보낸 네트워크 메시지(<c>NetworkMapTransfer</c> 의 ClientRpc)가
        /// 접속한 쪽에 도착했을 때 발행된다. 호스트 쪽에서는 발행되지 않는다(호스트는 자기 실패를
        /// <see cref="OnMapTransferFailed"/> 로 안다).
        ///
        /// 🔴 <b>발행 시점은 메시지가 도착한 바로 그 호출 안이다(지연 없음, 2026-10-13).</b> 종전에는 한 프레임 뒤에
        ///    발행했으나 그러면 호스트가 통보 직후 방을 닫아 생기는 연결 끊김(<see cref="OnServerDisconnected"/>)이
        ///    그 한 프레임 안에 먼저 도착해, 이 통보 경로가 구조적으로 항상 늦었다.
        ///    근거와 「왜 받는 쪽에는 지연이 필요 없는가」는 <see cref="NotifyMapFailureFromHost"/> 주석에 있다.
        /// ⚠️ 이 통보가 도착하지 않을 수도 있다(확인하지 못했다). 그때는 <see cref="OnServerDisconnected"/>
        ///    가 같은 결론을 낸다 — 구독자(BattleViewModel)는 둘을 하나의 진입점으로 모아 한 번만 처리한다.
        /// </summary>
        public event Action OnMapFailureNoticeReceived;

        // ====================================================================
        // 내부 매니저
        // ====================================================================

        private UnityServicesInitializer _servicesInitializer;
        private LobbyManager _lobbyManager;
        private RelayManager _relayManager;
        private MatchmakerManager _matchmakerManager;

        // Heartbeat 코루틴 추적용
        private Coroutine _heartbeatCoroutine;

        // 매칭 상태 관리
        // 이전에는 ticket/CTS를 공유 필드에 따로 저장해 늦은 응답이 다음 회차와 섞일 수 있었다.
        // private string _currentTicketId;
        // private CancellationTokenSource _matchmakingCts;
        private MatchmakingAttempt _matchmakingAttempt;
        // [접속 구간] Found 부터 Host 는 씬 전환 시작까지, Client 는 맵 확인 성공 응답까지의 제한(초).
        private const double RandomPreparationTimeoutSeconds = 30d;
        // [로딩 구간 — Client 전용] 맵 확인 성공 응답부터 자기 Game 씬 로드 시작까지의 제한(초).
        //   Netcode 는 Host 의 씬 로딩이 끝난 뒤에야 Client 에게 로드 신호를 보낸다. 그래서 Host 의 로딩 시간을
        //   접속 30초에 넣지 않고 따로 잰다(2026-12-25 사용자 결정 — 60초).
        //   전송 계층의 끊김 제한(Lobby.unity 의 m_DisconnectTimeoutMS)도 60초라 더 길게 잡아도 얻는 것이 없다.
        private const double RandomLoadingTimeoutSeconds = 60d;
        private RandomMatchPreparation _randomPreparation;
        // 매니저가 씬 이탈로 교체돼도 이전 SDK 응답/정리를 먼저 기다린다.
        private static Task _preparationCleanup = Task.CompletedTask;

        // ticket의 수명과 달리 Found부터 실제 Game 씬 전환 시작까지 살아 있는 회차다.
        private sealed class RandomMatchPreparation
        {
            public NetworkManager NetworkOwner;
            // 지금 구간의 마감 시각. 처음에는 접속 구간, IsLoadingPhase 가 켜진 뒤에는 로딩 구간의 마감이다.
            public double Deadline;
            // [Client] 로딩 구간으로 넘어갔는가. 한 번 켜지면 끄지 않으므로 마감은 한 회차에 한 번만 다시 잡힌다.
            public bool IsLoadingPhase;
            public bool Settled;
            public bool SceneStarted;
            public readonly TaskCompletionSource<bool> SetupFinished = new TaskCompletionSource<bool>();
            public readonly TaskCompletionSource<bool> ShutdownAllowed = new TaskCompletionSource<bool>();
            public readonly TaskCompletionSource<bool> CleanupFinished = new TaskCompletionSource<bool>();
            public bool CleanupStarted;
            public NetworkSceneManager SceneManager;
            public NetworkSceneManager.VerifySceneBeforeLoadingDelegateHandler PreviousVerifier;
            public NetworkSceneManager.VerifySceneBeforeLoadingDelegateHandler Verifier;
        }

        // 생성 중 취소되더라도 생성 응답을 받은 회차가 자신의 ticket만 정리한다.
        private sealed class MatchmakingAttempt
        {
            public readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
            public readonly TaskCompletionSource<bool> Completed =
                new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            public string TicketId;
            public bool HandedOff;
        }

        // 랜덤 매칭 여부 (커스텀게임 재경기 분기용)
        private bool _isRandomMatchmaking;

        // ── 무작위 맵 3단계 I: 씬 전환 게이트 상태 ───────────────────────────

        /// <summary>
        /// 이번에 스폰한 맵 전송 객체. 결말 구독을 풀 때 필요하다(없으면 null).
        /// </summary>
        private NetworkMapTransfer _activeMapTransfer;

        /// <summary>
        /// 맵 준비·전송이 진행 중인가. 중복 요청으로 전송 객체가 둘이 되는 것을 막는다.
        /// (접속 콜백이 두 번 울리는 상황이 실제로 있을 수 있다.)
        /// </summary>
        private bool _mapTransferInProgress;

        /// <summary>
        /// 이번 회차의 결말(성공 또는 실패)을 바깥에 이미 알렸는가.
        ///
        /// 🔴 <b>"한 번만" 과 "반드시 한 번은" 을 동시에 지키기 위한 깃발이다.</b>
        ///    실패를 알린 뒤 성공이 뒤따라 오면 <b>실패한 판인데 전투 씬으로 넘어간다</b>
        ///    (규칙 16 정면 위반). 반대로 아무것도 알리지 않으면 로비가 로딩 화면에서 멈춘다.
        /// </summary>
        private bool _mapTransferGateSettled;

        // ── 재경기 맵 A 단계: 회차마다 달라지는 「결말에 무엇을 할지」 ─────────

        /// <summary>
        /// 이번 회차가 <b>성공</b>했을 때 할 일.
        ///
        /// 왜 필드로 두는가(초급자용): 맵 준비·전송은 여러 프레임에 걸쳐 일어나고, 결말은
        /// 한참 뒤에 콜백으로 돌아온다. 그래서 "이 회차가 끝나면 무엇을 해야 하는지"를
        /// 회차를 시작한 쪽이 넘겨 주고, 이 클래스가 결말이 올 때까지 들고 있어야 한다.
        ///
        /// 들어가는 값은 두 가지뿐이다.
        ///   · 최초 경기 → <see cref="LoadGameScene"/> (로비에서 전투 씬으로 넘어간다)
        ///   · 재경기   → 부른 쪽(<c>NetworkGameEndController</c>)이 준 콜백
        ///
        /// 🔴 <b>이 클래스가 스스로 "재경기니까 이렇게 하자"를 판단하지 않는다.</b>
        ///    판단을 여기에 넣으면 최초 경기 경로에 if 가 생기고, 그것이 곧 회귀 면적이다.
        /// </summary>
        private Action _mapTransferSuccessAction;

        /// <summary>
        /// 이번 회차가 <b>실패</b>했을 때 알릴 곳. null 이면 기존 <see cref="OnMapTransferFailed"/>
        /// 이벤트로 알린다(= 최초 경기의 기존 동작 그대로).
        ///
        /// 🔴 <b>왜 기존 이벤트를 재경기에 그대로 쓰지 않는가</b>:
        ///    <see cref="OnMapTransferFailed"/> 의 구독자는 로비 화면의 ViewModel
        ///    (<c>BattleViewModel</c>)이다. 재경기 실패는 <b>전투 씬의 결과 화면</b>이 받아야
        ///    하므로 받는 사람이 아예 다르다. 한 통로로 합치면 "로비 로딩을 내리는 코드"가
        ///    결과 화면에서 불리게 되고, 반대로 결과 화면 복원이 로비에서 불리게 된다.
        ///
        /// 🔴 <b>[2026-09-24] 인자가 둘이 됐다 — 진단용 사유 문자열 + 내부 error code.</b>
        ///    <c>GameSystemRules_RandomMap.md</c> 규칙 18 이 *"실패 사유가 연결 끊김인 경우에만
        ///    「상대가 나갔다」는 뜻의 문구를 쓴다"* 고 정했다. 그 판정을 결과 화면이 하려면
        ///    <b>사유가 화면까지 도달해야</b> 한다.
        ///    ⚠️ <b>문자열을 파싱해 가르지 않는다.</b> 종전 사유 문자열은 <c>"MapTransferFailed:Disconnected"</c>
        ///       처럼 코드 이름이 뒤에 붙은 형태라 <c>Contains("Disconnected")</c> 로도 가를 수는 있지만,
        ///       그것은 <b>로그용 문장에 동작을 의존시키는 것</b>이라 문장을 다듬는 순간 조용히 깨진다.
        ///       그래서 <b>타입이 있는 값</b>을 따로 함께 넘긴다.
        ///    ⚠️ 전송이 <b>시작조차 못 한</b> 실패(서버가 아님 · 프리팹 누락 · 중복 요청 등)에는
        ///       <c>MapTransferErrorCode.None</c> 이 들어간다 — 「전송 계층이 판정한 사유가 없다」는 뜻이다.
        /// </summary>
        private Action<string, MapTransferErrorCode> _mapTransferFailureAction;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        private void Awake()
        {
            // 씬 전환 시에도 NetworkGameManager 유지
            DontDestroyOnLoad(gameObject);

            // 의존 객체 생성 (DI 컨테이너 대신 직접 생성 — 단순 구조 유지)
            _servicesInitializer = new UnityServicesInitializer();
            _lobbyManager = new LobbyManager();
            _relayManager = new RelayManager();
            _matchmakerManager = new MatchmakerManager();
        }

        /// <summary>
        /// NetworkManager.OnClientDisconnectCallback 통합 핸들러.
        /// 클라이언트 측에서 서버와의 연결이 끊겼을 때 OnServerDisconnected 이벤트를 발행한다.
        /// 서버(Host) 측에서는 다른 컨트롤러(ReconnectionHandler)가 처리하므로 발행하지 않는다.
        ///
        /// 이전에는 NetworkStatusUI(Presentation)가 OnClientDisconnectCallback을 직접 구독했으나,
        /// Presentation 레이어의 Unity.Netcode 직접 의존 제거를 위해 NGM이 가로채는 구조로 변경.
        /// </summary>
        private void HandleClientDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;

            // [2026-12-20 버전 불일치 안내 — Plan 12절] 접속하던 쪽이 Host 의 연결 승인에서 버전 불일치로 거절당했는가.
            //   Host 의 거절 사유(ApproveConnectionByProtocolVersion 의 response.Reason)는 DisconnectReason 으로 온다.
            //   그렇다면 일반 「연결 끊김」 대신 버전 불일치로 처리한다. 누가 옛 버전인지는 모른다(Relation=Unknown).
            if (!NetworkManager.Singleton.IsServer &&
                NetworkManager.Singleton.DisconnectReason == ProtocolMismatchMessage)
            {
                var rejectedInfo = new VersionMismatchInfo(null, VersionMismatchRelation.Unknown, "ApprovalRejected");
                LastVersionMismatch = rejectedInfo;
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager), $"{VersionMismatchInfo.DiagTag} ApprovalRejectedSeen",
                                 $"Event=ApprovalRejectedSeen, {rejectedInfo.ToLogData()}");
                var rejectedPreparation = _randomPreparation;
                if (rejectedPreparation != null && !rejectedPreparation.Settled)
                    FailRandomMatchPreparation(rejectedPreparation, ProtocolMismatchPreparationReason);
                else
                    OnVersionMismatch?.Invoke(rejectedInfo);
                return;
            }

            var preparation = _randomPreparation;
            if (preparation != null && !preparation.Settled)
            {
                if (!NetworkManager.Singleton.IsServer || clientId != NetworkManager.Singleton.LocalClientId)
                {
                    FailRandomMatchPreparation(preparation, "PeerDisconnected");
                    return;
                }
            }

            // [2026-12-23] 경기 씬 전환(최초 경기 · 재경기) 뒤 ~ 경기 시작 전의 끊김은 Host·Client 모두 UpdateMatchStart 가 처리한다.
            //   여기서는 기록만 남긴다. 종전에는 Host 는 바로 아래 IsServer 줄에서 버려지고, Client 는 구독자(로비 화면)가
            //   이미 사라져, 양쪽 모두 로딩 화면에 남을 수 있었다.
            //   아직 로비 화면이 남아 있는 Client 도 여기서 멈춘다 — 이미 시작된 Game 씬 로딩은 취소할 수 없어서,
            //   로비 쪽이 먼저 안내를 띄우면 그 뒤에 Game 씬이 열려 버린다.
            if (IsWaitingMatchStart())
            {
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " PreStartDisconnect",
                    DisconnectDiag.Keys("PreStartDisconnect", $"ClientId={clientId}, " +
                        $"GameSceneReady={(GameServicesLocator.Current != null ? "True" : "False")}"));
                return;
            }

            // 서버(Host)는 OnServerDisconnected 발행 대상이 아님 (상대 클라 끊김은 ReconnectionHandler 담당)
            // ⚠️ [2026-11-26 정정 — 윗줄 괄호는 옛 사실] ReconnectionHandler 의 구독은 Plan X-1 로 꺼졌고,
            //    경기 중 상대 끊김은 이제 InGameLinkWatch(Host·Client 공통 감시기)가 같은 콜백을 따로 받아 처리한다.
            //    이 줄의 동작(서버면 여기서 끝)은 바뀌지 않았다.
            if (NetworkManager.Singleton.IsServer) return;

            // 클라이언트 측: 서버(=자기 자신 또는 ServerClientId) 끊김 처리
            //
            // ⚠️ 잠정 판정: Warn / 개발 (LogAudit.md §4-3 질의 Q-1).
            //    축 B 는 개발로 확정이다 — OnServerDisconnected 로 UI 통지 경로가 있고,
            //    이 줄에는 "왜 끊겼는지"가 담겨 있지 않다.
            //    축 A 가 확정되지 않은 이유: DisconnectAsync/BackToLobby 가
            //    OnClientDisconnectCallback 을 구독 해제하지 않아 **의도적으로 나갈 때도**
            //    이 핸들러가 호출된다. 즉 정상 종료와 장애가 한 줄을 공유한다.
            //    Error 로 두면 정상 종료마다 거짓 경보가 쌓이고, Info 로 두면 진짜 장애가 묻힌다.
            //    → 중간값인 Warn 으로 두었다. 축 B 가 개발이라 릴리스에는 어차피 남지 않는다.
            //
            // [진단 DISC-DIAG ⑦ — 2026-11-26, 인게임 끊김 실측] 메시지·조건·순서는 그대로 두고
            //   data 앞에 공통 진단 키(Diag=Disconnect, Event=ServerLostRaised, Role, UtcMs, RtMs, MatchSec)만 붙였다.
            //   같은 콜백의 InGameDisconnectObserver 「PeerDisconnected」 줄은 「끊김을 받았다」, 이 줄은 「그래서
            //   OnServerDisconnected 를 발행했다」는 다른 사실이다(맵 준비 중이면 위에서 return 해 이 줄이 없다).
            //   Dev 로그 인자 안에서만 계산되어 릴리스 빌드에서는 함께 사라진다. 원래 키 ClientId 는 그대로 뒤에 이어진다.
            GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                             "클라이언트 측 서버 연결 끊김 감지 — OnServerDisconnected 발행",
                             DisconnectDiag.Keys("ServerLostRaised", $"ClientId={clientId}"));
            OnServerDisconnected?.Invoke();
        }

        // ====================================================================
        // [2026-11-26 U-16] OnClientDisconnectCallback 구독 누적 수정
        //
        // [초급자용 설명] 무엇이 문제였나
        //   이 매니저는 DontDestroyOnLoad 라 앱이 켜져 있는 동안 계속 산다. 방 만들기 · 참가 · 랜덤 매칭마다
        //   HandleClientDisconnected 를 「+=」로 붙이는데, 결과 화면 → 로비 버튼(BackToLobby) 경로는 그것을
        //   떼지 않았다(Research 2-3). 그래서 판을 거듭할수록 같은 처리기가 한 번씩 더 붙어, 끊김 1번에
        //   「서버 연결 끊김 감지」 줄이 2~3번 찍혔다(측정 task 1절).
        //
        // 고친 방법 두 가지(둘 다 필요하다):
        //   ① 붙이기 전에 먼저 뗀다 — C# 이벤트에서 붙지 않은 처리기를 떼는 것은 아무 일도 없는 안전한 동작이고,
        //      「떼고 붙이기」를 하면 몇 번을 불러도 처리기는 정확히 하나만 남는다.
        //   ② 로비 복귀(BackToLobby)에서도 뗀다 — 다음 방에 들어갈 때 ①이 다시 붙인다.
        //
        // 🔴 맵 준비 실패 감지는 영향이 없다: 맵 준비는 방 만들기/참가/매칭 **뒤에** 일어나고, 그 시작 함수들이
        //    StartHost/StartClient 직전에 ①로 처리기를 붙이므로 맵 준비 동안에는 항상 정확히 하나가 붙어 있다.
        //    떼는 자리를 하나 더 만든 BackToLobby 는 경기가 끝나 로비로 돌아가는 길이라 맵 준비 구간이 아니다.
        //
        // ⚠️ 로그의 Count 는 「이 매니저가 붙여 둔 개수」(0 또는 1)다. NGO 이벤트의 실제 구독자 목록은 밖에서 읽을 수
        //    없어(C# event 는 소유 클래스 밖에서 목록을 볼 수 없다) 직접 셀 수 없다. 대신 ①의 「떼고 붙이기」가
        //    1개를 보장하고, 실제 효과는 끊김 1회당 ServerLostRaised 줄 수(최대 1줄)로 확인한다(Plan 6절 T-13).
        // ====================================================================

        /// <summary>HandleClientDisconnected 를 붙여 둔 NetworkManager(없으면 null). Count 로그와 이중 구독 방지용.</summary>
        private NetworkManager _disconnectHandlerOwner;

        /// <summary>
        /// HandleClientDisconnected 를 붙인다 — 먼저 떼고 붙여서 항상 하나만 남게 한다.
        /// </summary>
        /// <param name="network">대상 NetworkManager. null 이면 아무것도 안 한다.</param>
        /// <param name="site">부른 자리 이름(로그용 — CreateRoom 등).</param>
        private void AttachDisconnectHandler(NetworkManager network, string site)
        {
            if (network == null) return;
            // 다른 NetworkManager 에 붙어 있던 것이 있으면 그쪽부터 뗀다(인스턴스가 바뀐 경우의 방어).
            if (_disconnectHandlerOwner != null && _disconnectHandlerOwner != network)
                _disconnectHandlerOwner.OnClientDisconnectCallback -= HandleClientDisconnected;
            network.OnClientDisconnectCallback -= HandleClientDisconnected; // ① 먼저 뗀다(붙어 있지 않으면 아무 일 없음)
            network.OnClientDisconnectCallback += HandleClientDisconnected;
            _disconnectHandlerOwner = network;
            // DisconnectCallbackSub — 구독(Plan 6절 T-13). 정상: 매 판 Count=1.
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " DisconnectCallbackSub",
                DisconnectDiag.Keys("DisconnectCallbackSub", $"Op=Add, Site={site}, Count=1"));
        }

        /// <summary>
        /// HandleClientDisconnected 를 뗀다. 붙어 있지 않아도 안전하다.
        /// </summary>
        /// <param name="network">대상 NetworkManager. null 이면 기억해 둔 대상에서 뗀다.</param>
        /// <param name="site">부른 자리 이름(로그용).</param>
        private void DetachDisconnectHandler(NetworkManager network, string site)
        {
            bool wasAttached = _disconnectHandlerOwner != null;
            if (network != null) network.OnClientDisconnectCallback -= HandleClientDisconnected;
            if (_disconnectHandlerOwner != null && _disconnectHandlerOwner != network)
                _disconnectHandlerOwner.OnClientDisconnectCallback -= HandleClientDisconnected;
            _disconnectHandlerOwner = null;
            // DisconnectCallbackSub — 해제. 붙어 있지 않던 상태에서의 해제(WasAttached=False)도 남긴다(어느 경로가 떼는지 보기 위함).
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " DisconnectCallbackSub",
                DisconnectDiag.Keys("DisconnectCallbackSub",
                    $"Op=Remove, Site={site}, Count=0, WasAttached={(wasAttached ? "True" : "False")}"));
        }

        /// <summary>
        /// UnityTransport의 RTT(왕복 시간, ms)를 조회. Presentation 레이어 표시용.
        /// NetworkManager가 없거나 Transport 가 UnityTransport가 아니면 0 반환.
        /// 호출자(NetworkStatusUI)는 네트워크가 실행 중이 아닐 때만 수치 대신 미연결 표기를 쓴다.
        /// 실행 중이면 이 메서드가 돌려준 0 도 그대로 수치로 표시한다.
        /// </summary>
        public ulong GetCurrentRttMs()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
                return 0UL;

            var transport = NetworkManager.Singleton.NetworkConfig.NetworkTransport
                as Unity.Netcode.Transports.UTP.UnityTransport;
            if (transport == null) return 0UL;

            // Host(서버 자신) / Client(서버를 향한 RTT) 모두 ServerClientId 사용
            return transport.GetCurrentRtt(NetworkManager.ServerClientId);
        }

        /// <summary>
        /// 현재 NGO가 활성 상태이고 Host 또는 Client로 실행 중인지 여부.
        /// NetworkContext.IsNetworkActive와 같지만 NGM 단일 진입점으로 호출하기 위해 추가.
        /// </summary>
        public bool IsNetworkRunning =>
            NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsClient);

        /// <summary>
        /// NetworkManager 종료. NetworkStatusUI 등 외부에서 안전 종료를 위해 호출.
        /// ShutdownNetworkManager는 private이므로 공개 래퍼 메서드를 제공한다.
        /// </summary>
        public void ShutdownNetwork()
        {
            ShutdownNetworkManager();
        }

        private void OnDestroy()
        {
            // Client 접속/끊김 콜백 구독 해제 (누수 방지)
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                DetachDisconnectHandler(NetworkManager.Singleton, "OnDestroy");
            }

            StopHeartbeat();
            EndMatchStartWait(); // [2026-12-23] 지켜볼 매니저가 사라지므로 「시작 전」 표시도 남기지 않는다.
            // 이전 즉시 Dispose는 진행 중 요청이 복귀하여 토큰을 읽는 것과 충돌할 수 있었다.
            // _matchmakingCts?.Dispose();
            _matchmakingAttempt?.Cancellation.Cancel();
            if (_randomPreparation != null && !_randomPreparation.SceneStarted)
            {
                _randomPreparation.Settled = true;
                _randomPreparation.ShutdownAllowed.TrySetResult(true);
                QueuePreparationCleanup(_randomPreparation);
            }

            // 무작위 맵 3단계 I: 맵 전송 객체 구독 해제(누수 방지).
            CleanupMapTransferSubscription();
            // [재경기 맵 A] 회차 결말 콜백도 함께 비운다(위와 같은 이유).
            ClearMapTransferRoundActions();
        }

        // ====================================================================
        // 공개 API
        // ====================================================================

        /// <summary>
        /// Unity Gaming Services 를 초기화하고 익명 로그인.
        /// 게임 시작 시 가장 먼저 호출해야 함.
        /// 완료 시 OnInitialized 이벤트 발행.
        /// </summary>
        public async Task InitializeAsync()
        {
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "초기화 시작");

            await _servicesInitializer.InitializeAsync(
                onSuccess: playerId =>
                {
                    // PlayerId 는 개인 식별자라 원본 대신 해시를 남긴다 (LogRules.md 1.6).
                    // 바로 아래 OnInitialized 이벤트에는 원본 playerId 를 그대로 넘긴다 —
                    // 해시는 로그에 찍히는 문자열에만 적용하고 실제 로직 값은 건드리지 않는다.
                    GameLog.Dev.Info("Network", nameof(NetworkGameManager), "초기화 성공",
                                     $"PlayerId={GameLog.HashId(playerId)}");
                    OnInitialized?.Invoke(playerId);
                },
                onFailure: e =>
                {
                    // ⚠️ 잠정 판정: Error / 개발 (LogAudit.md §4-3 질의 Q-3).
                    //    원칙 3("Error 는 항상 운영")만 보면 운영이지만, 같은 예외를 이미
                    //    UnityServicesInitializer 가 e.Message 와 함께 운영으로 남긴다(원칙 1).
                    //    LogRules.md 1.3 「원칙 간 우선순위」①에 따라 원칙 1이 우선하므로,
                    //    원인을 쥔 하위 계층을 운영으로 두고 중복되는 이 호출부를 개발로 내렸다.
                    //    화면 통지(OnError)는 그대로 유지되므로 잃는 정보는 없다.
                    GameLog.Dev.Error("Network", nameof(NetworkGameManager),
                                      "UGS 초기화 실패 — 원인은 UnityServicesInitializer 가 운영 로그로 남긴다", e);
                    OnError?.Invoke($"초기화 실패: {e.Message}");
                });
        }

        /// <summary>
        /// Host 로 게임을 시작.
        /// 순서: Relay 할당 생성 → Lobby 생성 (Join Code 포함) → NetworkManager.StartHost().
        /// 완료 시 OnHostStarted 이벤트에 Lobby Code 전달.
        /// </summary>
        /// <param name="lobbyName">만들 방 이름.</param>
        public Task HostGameAsync(string lobbyName = "Hexiege Room", string matchId = null)
            => HostGameAsync(lobbyName, matchId, null);

        internal async Task HostGameAsync(string lobbyName, string matchId, CustomRoomCreationDiagnostics diagnostic)
        {
            diagnostic ??= CustomRoomCreationDiagnostics.Create();
            diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.PreparationCleanup, CustomRoomCreationDiagnostics.Outcome.Begin);
            await WaitForPreparationCleanupAsync();
            diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.PreparationCleanup, CustomRoomCreationDiagnostics.Outcome.Done);
            try
            {
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.HostEntry, CustomRoomCreationDiagnostics.Outcome.Begin);
                diagnostic?.RecordHostState(IsInitialized);
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "HostGame 시작",
                                 $"LobbyName={lobbyName}");

                // 1. Relay 서버 할당 생성 + Join Code 발급
                string relayJoinCode = await _relayManager.CreateRelayAsync(diagnostic);
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.RelayReturned, CustomRoomCreationDiagnostics.Outcome.Returned, !string.IsNullOrEmpty(relayJoinCode));
                if (string.IsNullOrEmpty(relayJoinCode))
                {
                    const string errorMsg = "Relay 할당 실패. 네트워크 상태를 확인하세요.";
                    // ✅ 확정 판정: Error / 개발 (LogAudit.md §4-3 질의 Q-2 의 전제가 소멸했다).
                    //
                    //    [무엇이 바뀌었나]
                    //    Q-2 의 잠정 판정("운영 유지")은 오직 하나의 전제 위에 서 있었다 —
                    //    *원인(예외 객체)을 쥔 RelayManager 가 그 task 의 범위 밖이라 GameLog 로 이관되지 않는다.*
                    //    그래서 여기를 개발로 내리면 Relay 실패가 운영 스트림에 한 줄도 남지 않게 되므로,
                    //    "정보를 잃지 않는 쪽"을 기본값으로 두고 잠정적으로 운영을 유지했던 것이다.
                    //    로그 이관 배치 1-A 에서 RelayManager 의 catch 블록이
                    //    GameLog.Ops.Error(LogEvent.RelaySetupFailed, ..., e, "Stage=Allocate") 로 이관되면서
                    //    그 전제가 사라졌다. 이제 원인은 운영 스트림에 예외 객체째로 남는다.
                    //
                    //    [그래서 무엇을 적용하나]
                    //    LogRules 1.3 「원칙 간 우선순위」 ② — 최종 처리 지점은 "예외 객체를 직접 쥔 catch 블록"이고,
                    //    이 자리는 CreateRelayAsync() 에서 null 만 받으므로 원인을 담지 못한다.
                    //    같은 절 ① 과 1.14 금지 9 — 원인을 가진 계층(RelayManager)을 운영으로 두고
                    //    중복되는 상위 호출부(여기)를 개발로 내린다.
                    //    그대로 두면 Relay 실패 1회가 서버 집계에서 2건으로 세어진다.
                    //
                    //    축 A 는 Error 그대로다 — 세션을 열지 못해 기능이 죽고 복구 경로가 없다.
                    //    화면 통지(OnError)도 그대로 유지된다. 축 B 값을 내리는 것이지 통지를 없애는 것이 아니다.
                    GameLog.Dev.Error("Network", nameof(NetworkGameManager),
                                      "Relay 할당 실패 — 원인은 RelayManager 가 운영 로그로 남긴다",
                                      "Stage=Allocate, Flow=Host");
                    OnError?.Invoke(errorMsg);
                    return;
                }

                // 2. Lobby 생성 (Relay Join Code 를 Data 에 포함)
                var lobby = await _lobbyManager.CreateLobbyAsync(lobbyName, maxPlayers: 2, relayJoinCode, matchId, diagnostic);
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.LobbyReturned, CustomRoomCreationDiagnostics.Outcome.Returned, lobby != null);
                if (lobby == null)
                {
                    const string errorMsg = "Lobby 생성 실패. Unity Lobby 서비스를 확인하세요.";
                    // ⚠️ 잠정 판정: Error / 개발 (LogAudit.md §4-3 질의 Q-3).
                    //    LobbyManager 가 catch 안에서 e.Message 와 함께 이미 운영으로 남긴다.
                    //    이 자리는 null 만 받아 고정 문구를 찍으므로 원인을 담지 못한다
                    //    → LogRules.md 1.3 ②의 "최종 처리 지점"이 아니다.
                    GameLog.Dev.Error("Network", nameof(NetworkGameManager),
                                      "Lobby 생성 실패 — 원인은 LobbyManager 가 운영 로그로 남긴다",
                                      $"LobbyName={lobbyName}");
                    OnError?.Invoke(errorMsg);
                    return;
                }

                // 3-1. Client 접속/끊김 감지 콜백 구독 — StartHost() 이전에 등록 (레이스 컨디션 방지)
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.NetworkCallbacks, CustomRoomCreationDiagnostics.Outcome.Begin);
                NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                AttachDisconnectHandler(NetworkManager.Singleton, "CreateRoom");
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.NetworkCallbacks, CustomRoomCreationDiagnostics.Outcome.Done);

                // 3. NetworkManager Host 시작
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.NetworkHost, CustomRoomCreationDiagnostics.Outcome.Begin);
                if (!StartNetworkHost())
                {
                    diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.NetworkHost, CustomRoomCreationDiagnostics.Outcome.Failed, false);
                    // 실패 시 등록한 콜백 해제 후 에러 반환
                    NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                    // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                    DetachDisconnectHandler(NetworkManager.Singleton, "CreateRoomStartHostFailed");
                    OnError?.Invoke("NetworkManager.StartHost() 실패.");
                    return;
                }
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.NetworkHost, CustomRoomCreationDiagnostics.Outcome.Done, true);

                // 4. Host Heartbeat 시작 (Lobby 활성 유지)
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.Heartbeat, CustomRoomCreationDiagnostics.Outcome.Begin);
                StartHeartbeat();
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.Heartbeat, CustomRoomCreationDiagnostics.Outcome.Done);

                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Host 게임 시작 완료",
                                 $"LobbyCode={lobby.LobbyCode}");
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.HostNotified, CustomRoomCreationDiagnostics.Outcome.Begin);
                OnHostStarted?.Invoke(lobby.LobbyCode);
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.HostNotified, CustomRoomCreationDiagnostics.Outcome.Done);
            }
            catch (Exception e)
            {
                diagnostic?.Record(CustomRoomCreationDiagnostics.Stage.HostUnhandled, CustomRoomCreationDiagnostics.Outcome.Failed, error: e);
                // 이 흐름의 최종 catch 이고, 하위 계층이 분류하지 못한 고유 예외만 여기로 온다
                // → 원칙 1의 중복이 아니다. 예외 객체를 그대로 넘겨 타입을 집계 축으로 남긴다.
                GameLog.Ops.Error(LogEvent.GameSessionStartUnhandledException, "Network", nameof(NetworkGameManager),
                                  "HostGame 처리 중 예외", e, "Flow=Host");
                OnError?.Invoke($"Host 시작 오류: {e.Message}");
            }
        }

        /// <summary>
        /// Lobby Code 로 기존 게임에 참가.
        /// 순서: Lobby 참가 → Relay Join Code 추출 → JoinRelay → NetworkManager.StartClient().
        /// 완료 시 OnClientConnected 이벤트 발행.
        /// </summary>
        /// <param name="lobbyCode">Host 가 공유한 Lobby 참가 코드.</param>
        public async Task JoinGameAsync(string lobbyCode)
        {
            await WaitForPreparationCleanupAsync();
            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                OnError?.Invoke("Lobby Code 가 비어 있습니다.");
                return;
            }

            try
            {
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "JoinGame 시작",
                                 $"LobbyCode={lobbyCode}");

                // 1. Lobby 참가
                var lobby = await _lobbyManager.JoinLobbyByCodeAsync(lobbyCode);
                if (lobby == null)
                {
                    const string errorMsg = "Lobby 참가 실패. 코드를 확인하거나 방이 꽉 찼을 수 있습니다.";
                    // ⚠️ 잠정 판정: Error / 개발 (LogAudit.md §4-3 질의 Q-3).
                    //    LobbyManager 가 catch 안에서 e.Message 와 함께 이미 운영으로 남긴다.
                    //    이 자리는 null 만 받아 원인을 담지 못하므로 최종 처리 지점이 아니다.
                    GameLog.Dev.Error("Network", nameof(NetworkGameManager),
                                      "Lobby 참가 실패 — 원인은 LobbyManager 가 운영 로그로 남긴다",
                                      $"LobbyCode={lobbyCode}");
                    OnError?.Invoke(errorMsg);
                    return;
                }

                // [2026-12-17 1-5] Host 프로토콜 버전 대조 — 다르면 경기를 시작하지 않고 안내 후 나간다.
                //   구버전 Host 는 Lobby Data 에 버전 키가 없어 null 로 읽히고, 그것도 불일치로 본다.
                int? hostProtocolVersion = _lobbyManager.GetHostProtocolVersion();
                if (!GameProtocolVersion.IsCompatible(hostProtocolVersion))
                {
                    GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                     "프로토콜 버전 불일치 — 커스텀 참가 중단",
                                     $"HostProtocolVersion={(hostProtocolVersion.HasValue ? hostProtocolVersion.Value.ToString() : "-")}, " +
                                     $"LocalProtocolVersion={GameProtocolVersion.Current}");
                    // [2026-12-20 Plan 12절] 일반 오류(OnError) 대신 버전 불일치 알림으로 보낸다 — 화면이
                    //   「참가 실패 — 방 코드를 확인하세요」 대신 업데이트 / 상대 옛 버전 팝업을 고른다. 옛 줄은 테스트 통과 뒤 지운다.
                    // OnError?.Invoke(ProtocolMismatchMessage);
                    var customInfo = VersionMismatchInfo.FromHostVersion(hostProtocolVersion, "CustomJoin");
                    LastVersionMismatch = customInfo;
                    await _lobbyManager.LeaveLobbyAsync();
                    GameLog.Dev.Warn("Network", nameof(NetworkGameManager), $"{VersionMismatchInfo.DiagTag} MismatchFail",
                                     $"Event=MismatchFail, {customInfo.ToLogData()}");
                    OnVersionMismatch?.Invoke(customInfo);
                    return;
                }

                // 2. Lobby Data 에서 Relay Join Code 추출
                string relayJoinCode = _lobbyManager.GetRelayJoinCode();
                if (string.IsNullOrEmpty(relayJoinCode))
                {
                    const string errorMsg = "Relay Join Code 를 Lobby 에서 찾을 수 없습니다. " +
                                            "Host 가 아직 준비되지 않았을 수 있습니다.";
                    // 하위 계층에 대응 로그가 없다(원칙 1 통과) → 이 줄이 유일한 기록이다.
                    // Host 의 코드 기록이 늦거나 실패한 상태라 플레이어 기기에서만 벌어진다.
                    //
                    // ⚠️ 이 줄은 위/아래 두 곳(Stage=Allocate · Stage=Join)과 달리 개발로 내리지 않는다.
                    //    같은 RelaySetupFailed 키를 쓰지만 사건이 다르기 때문이다 —
                    //    여기서 감지하는 것은 "Lobby Data 에 Relay Join Code 가 아직 없다"이고,
                    //    이 분기는 return 으로 끝나 RelayManager.JoinRelayAsync 를 아예 호출하지 않는다.
                    //    즉 RelayManager 쪽에는 이 사건에 대응하는 로그가 존재할 수 없어 중복이 아니다.
                    //    (RelayManager 의 Stage=CodeMissing 로그는 "JoinRelay 를 빈 코드로 호출한 계약 위반"이라
                    //     이 자리와는 별개의 사건이다.)
                    //    검증 시 "RelaySetupFailed 를 쓰는 Ops 호출은 RelayManager 5곳뿐"이 아니라
                    //    "RelayManager 5곳 + 이 자리 1곳 = 6곳"이 정상 상태다.
                    GameLog.Ops.Error(LogEvent.RelaySetupFailed, "Network", nameof(NetworkGameManager),
                                      "Lobby 에 Relay Join Code 가 없다 — Host 가 아직 기록하지 못했다",
                                      "Stage=CodeMissing, Flow=Join");
                    OnError?.Invoke(errorMsg);
                    return;
                }

                // 3. Relay 서버 참가 + UnityTransport 설정
                bool relayJoined = await _relayManager.JoinRelayAsync(relayJoinCode);
                if (!relayJoined)
                {
                    const string errorMsg = "Relay 참가 실패.";
                    // ✅ 확정 판정: Error / 개발 — 위 HostGameAsync 의 "Relay 할당 실패" 와 같은 사안이다.
                    //    Q-2 의 잠정 판정이 기대고 있던 전제(원인 로그를 가진 RelayManager 가 범위 밖이라
                    //    이관되지 않는다)가 배치 1-A 의 RelayManager 이관으로 소멸했다.
                    //    이제 JoinRelayAsync 의 catch 가 예외 객체와 함께
                    //    Ops.Error(RelaySetupFailed, ..., e, "Stage=Join") 을 남긴다.
                    //    이 자리는 bool false 만 받아 원인을 담지 못하므로 최종 처리 지점이 아니다
                    //    (LogRules 1.3 ②) → 중복 집계를 막기 위해 개발로 내린다(1.14 금지 9).
                    //    축 A 는 Error 유지, OnError 화면 통지도 그대로다.
                    GameLog.Dev.Error("Network", nameof(NetworkGameManager),
                                      "Relay 참가 실패 — 원인은 RelayManager 가 운영 로그로 남긴다",
                                      "Stage=Join, Flow=Join");
                    OnError?.Invoke(errorMsg);
                    return;
                }

                // 4. NetworkManager Client 시작 — 끊김 콜백을 StartClient 이전에 등록 (레이스 컨디션 방지)
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                AttachDisconnectHandler(NetworkManager.Singleton, "JoinRoom");

                if (!StartNetworkClient())
                {
                    // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                    DetachDisconnectHandler(NetworkManager.Singleton, "JoinRoomStartClientFailed");
                    OnError?.Invoke("NetworkManager.StartClient() 실패.");
                    return;
                }

                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Client 게임 참가 완료");
                OnClientConnected?.Invoke();
            }
            catch (Exception e)
            {
                // 최종 catch · 고유 예외. 예외 객체를 그대로 넘긴다(LogRules.md 1.9).
                GameLog.Ops.Error(LogEvent.GameSessionStartUnhandledException, "Network", nameof(NetworkGameManager),
                                  "JoinGame 처리 중 예외", e, "Flow=Join");
                OnError?.Invoke($"참가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 현재 네트워크 세션에서 연결 해제.
        /// NetworkManager 를 종료하고 Lobby 에서도 나감.
        /// 완료 시 OnDisconnected 이벤트 발행.
        /// </summary>
        public async Task DisconnectAsync()
        {
            var preparation = _randomPreparation;
            if (preparation != null && !preparation.SceneStarted)
            {
                preparation.Settled = true;
                QueuePreparationCleanup(preparation);
                // 외부에서 명시적으로 닫는 경로도 다음 프레임 이후에 연결을 정리한다.
                StartCoroutine(AllowPreparationShutdownNextFrame(preparation));
                await preparation.CleanupFinished.Task;
                return;
            }
            await DisconnectSessionAsync();
        }

        private async Task DisconnectSessionAsync(NetworkManager ownedNetwork = null, bool useOwnedNetwork = false)
        {
            var network = useOwnedNetwork ? ownedNetwork : NetworkManager.Singleton;
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Disconnect 시작");

            // Heartbeat 중단
            if (this != null) StopHeartbeat();
            EndMatchStartWait(); // [2026-12-23] 스스로 세션을 닫는다 — 이 뒤의 연결 종료를 상대 이탈로 보지 않는다.

            // Client 접속 콜백 구독 해제 (Host 였을 경우 대비)
            if (network != null)
            {
                network.OnClientConnectedCallback -= HandleClientConnected;
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                DetachDisconnectHandler(network, "DisconnectSession");
            }

            // NetworkManager 종료
            // ShutdownNetworkManager(); // 공유 Singleton 대신 종료할 회차의 NGO만 정리한다.
            if (network != null && network.IsListening) network.Shutdown();

            // 랜덤 매칭 상태 초기화
            _isRandomMatchmaking = false;

            // 무작위 맵 3단계 I: 진행 중이던 맵 준비 상태도 함께 비운다.
            //   🔴 안 비우면 _mapTransferInProgress 가 true 로 굳어, 다음에 다시 방을 만들었을 때
            //      "이미 진행 중"으로 판정되어 맵 준비가 아예 시작되지 않는다(로딩에서 멈춘다).
            //   확정 맵도 폐기한다 — 규칙 14 *"로비 복귀 또는 연결 종료 시 폐기"*.
            //   남겨 두면 다음 판에서 **지난 판 맵이 조용히 재사용**될 여지가 생긴다.
            CleanupMapTransferSubscription();
            _mapTransferInProgress = false;
            // [재경기 맵 A] 회차 결말 콜백도 같은 자리에서 비운다 — 세션이 끝났는데 콜백이
            //   남아 있으면 이미 사라진 화면을 되살리려 드는 코드가 다음 판에서 불린다.
            ClearMapTransferRoundActions();
            MapHandoff.Clear();

            // Lobby 나가기
            await _lobbyManager.LeaveLobbyAsync();

            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Disconnect 완료");
            OnDisconnected?.Invoke();
        }

        // ====================================================================
        // 랜덤 매칭 API
        // ====================================================================

        /// <summary>
        /// 랜덤 매칭 시작.
        /// 순서: 티켓 생성 → 폴링 → 매칭 완료 → Host/Client 역할 결정 → 게임 시작.
        /// </summary>
        /// <param name="onWaitSecond">대기 시간(초) 콜백. UI 타이머용.</param>
        /// <param name="onMatchFound">매칭 성사 직후 콜백. 로딩 스크린 표시 등에 활용.</param>
        public async Task StartMatchmakingAsync(Action<int> onWaitSecond = null, Action onMatchFound = null)
        {
            bool failedPreparationPending = _randomPreparation != null &&
                _randomPreparation.Settled && !_randomPreparation.SceneStarted;
            if (_matchmakingAttempt != null && !_matchmakingAttempt.Cancellation.IsCancellationRequested &&
                !(failedPreparationPending && _matchmakingAttempt.HandedOff))
                throw new InvalidOperationException("이미 매칭을 진행 중입니다.");

            var attempt = new MatchmakingAttempt();
            _matchmakingAttempt = attempt;
            CancellationToken token = attempt.Cancellation.Token;
            RandomMatchPreparation preparation = null;

            try
            {
                await WaitForPreparationCleanupAsync(token);
                _isRandomMatchmaking = true;
                attempt.TicketId = await _matchmakerManager.CreateTicketAsync();
                token.ThrowIfCancellationRequested();
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "매칭 티켓 생성",
                                 $"TicketId={attempt.TicketId}");

                var matchId = await _matchmakerManager.PollUntilMatchedAsync(
                    attempt.TicketId, token, seconds =>
                    {
                        if (ReferenceEquals(_matchmakingAttempt, attempt) && !token.IsCancellationRequested)
                            onWaitSecond?.Invoke(seconds);
                    });
                token.ThrowIfCancellationRequested();

                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "매칭 완료",
                                 $"MatchId={matchId}");

                // 여기부터는 기존 연결/맵 준비 흐름의 소유다. 대기 취소와 섞지 않는다.
                attempt.HandedOff = true;
                preparation = BeginRandomMatchPreparation();
                onMatchFound?.Invoke();

                // [A방식 — 2026-07-17] 호스트를 "계산"하지 않고 Lobby CreateOrJoin 으로 "선점"한다.
                // 기존 DetermineIsHostAsync(매치 결과 조회) 호출은 P2P 환경에서 404 를 유발하여 제거.
                // 모든 플레이어가 동일 matchId 로 CreateOrJoin → 먼저 만든 쪽이 호스트가 된다.
                await StartMatchmadeGameAsync(matchId, preparation);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // 기존에는 정상 취소도 삼켰다. 상위에서 현재 회차의 대기 화면을 정리하게 전달한다.
                // 매칭 취소 — 정상 흐름이므로 별도 처리 없음
                throw;
            }
            catch (Exception) when (token.IsCancellationRequested)
            {
                // 취소 뒤 도착한 SDK 실패도 이미 끝낸 요청의 오류 팝업으로 되살리지 않는다.
                throw new OperationCanceledException(token);
            }
            catch (Exception e)
            {
                if (preparation != null)
                {
                    if (!preparation.Settled)
                        GameLog.Ops.Error(LogEvent.MatchmakingUnhandledException, "Network", nameof(NetworkGameManager),
                                          "랜덤 경기 준비 중 예외", e, "Flow=RandomPreparation");
                    FailRandomMatchPreparation(preparation, "SetupException");
                    return;
                }
                // 기존 로그 한 줄만 남기고 종료하던 처리는 상위 실패 복구를 막았다.
                // 원인 기록은 여기 한 번 유지하고 같은 예외를 UI 요청 경계로 전달한다.
                GameLog.Ops.Error(LogEvent.MatchmakingUnhandledException, "Network", nameof(NetworkGameManager),
                                  "랜덤 매칭 처리 중 예외 — 요청 화면으로 실패를 전달한다", e);
                throw;
            }
            finally
            {
                preparation?.SetupFinished.TrySetResult(true);
                if (ReferenceEquals(_matchmakingAttempt, attempt))
                {
                    _matchmakingAttempt = null;
                    if (!attempt.HandedOff) _isRandomMatchmaking = false;
                }
                // 실패 안내는 서버 삭제 응답을 기다리지 않는다. 정리는 이 회차가 계속 소유한다.
                _ = CompleteMatchmakingAttemptAsync(attempt);
            }
        }

        private async Task CompleteMatchmakingAttemptAsync(MatchmakingAttempt attempt)
        {
            try
            {
                if (!attempt.HandedOff) await CleanupMatchmakingTicketAsync(attempt);
            }
            finally
            {
                try { attempt.Cancellation.Dispose(); }
                finally { attempt.Completed.TrySetResult(true); }
            }
        }

        private async Task CleanupMatchmakingTicketAsync(MatchmakingAttempt attempt)
        {
            if (string.IsNullOrEmpty(attempt.TicketId)) return;
            try
            {
                await _matchmakerManager.CancelTicketAsync(attempt.TicketId);
            }
            catch (Exception e)
            {
                // 정리 실패가 원래 매칭 오류/취소를 바꾸지 않게 기존 경고 책임만 유지한다.
                GameLog.Ops.Warn(LogEvent.MatchmakingTicketDeleteFailed, "Network", nameof(NetworkGameManager),
                                 "매칭 티켓 삭제 실패 (무시하고 계속) — 서버에 티켓이 남을 수 있다", e,
                                 $"TicketId={attempt.TicketId}");
            }
        }

        private RandomMatchPreparation BeginRandomMatchPreparation()
        {
            var preparation = new RandomMatchPreparation
            {
                NetworkOwner = NetworkManager.Singleton,
                Deadline = Time.realtimeSinceStartupAsDouble + RandomPreparationTimeoutSeconds
            };
            _randomPreparation = preparation;
            return preparation;
        }

        /// <summary>
        /// [Client] 맵 확인 성공 응답을 보냈다 → 접속 구간(30초)을 끝내고 로딩 구간(60초)을 새로 잰다.
        /// <c>NetworkMapTransfer</c> 가 최초 경기의 성공 응답을 보낸 직후 부른다.
        ///
        /// 랜덤 매칭의 준비 회차가 없으면(커스텀 게임) 아무 일도 하지 않는다.
        /// 맵이 재전송돼 성공 응답을 두 번 보내도 마감은 처음 한 번만 다시 잡는다.
        /// </summary>
        public void BeginRandomMatchLoadingWait()
        {
            var preparation = _randomPreparation;
            if (preparation == null) return;
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer) return;
            if (preparation.IsLoadingPhase || preparation.Settled || preparation.SceneStarted) return;
            // 🔴 만료 검사가 먼저다. 이미 30초를 넘긴 준비를 여기서 되살리지 않는다(만료면 이 호출이 실패 처리까지 한다).
            if (!IsPreparationActive(preparation)) return;

            double now = Time.realtimeSinceStartupAsDouble;
            // 접속 구간의 마감에서 제한 시간을 빼면 그 구간을 시작한 시각이다(로그용).
            double connectElapsed = now - (preparation.Deadline - RandomPreparationTimeoutSeconds);
            preparation.IsLoadingPhase = true;
            preparation.Deadline = now + RandomLoadingTimeoutSeconds;

            string connectElapsedText = connectElapsed.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "랜덤 최초 경기 로딩 대기 시작",
                             $"Event=LoadingWaitBegin, LimitSec={RandomLoadingTimeoutSeconds}, " +
                             $"ConnectElapsedSec={connectElapsedText}");
        }

        private void Update()
        {
            UpdateMatchStart(); // [2026-12-23] 경기 시작 전 상대 이탈 감시(랜덤·커스텀·재경기, Host·Client 공통)
            var preparation = _randomPreparation;
            if (preparation == null || preparation.Settled) return;
            if (!IsPreparationActive(preparation)) return;
            AttachPreparationSceneEvents(preparation);
        }

        private bool IsPreparationActive(RandomMatchPreparation preparation)
        {
            if (!ReferenceEquals(_randomPreparation, preparation) || preparation.Settled) return false;
            if (!ReferenceEquals(preparation.NetworkOwner, NetworkManager.Singleton))
            {
                FailRandomMatchPreparation(preparation, "NetworkOwnerChanged");
                return false;
            }
            if (Time.realtimeSinceStartupAsDouble < preparation.Deadline) return true;
            // 어느 구간에서 만료됐는지 로그로 가른다. 화면 처리는 두 사유가 같다.
            FailRandomMatchPreparation(preparation,
                                       preparation.IsLoadingPhase ? "LoadingDeadline" : "PreparationDeadline");
            return false;
        }

        private void RequirePreparationActive(RandomMatchPreparation preparation)
        {
            if (!IsPreparationActive(preparation)) throw new OperationCanceledException();
        }

        private void AttachPreparationSceneEvents(RandomMatchPreparation preparation)
        {
            if (preparation.SceneManager != null || NetworkManager.Singleton == null) return;
            var sceneManager = NetworkManager.Singleton.SceneManager;
            if (sceneManager == null) return;
            preparation.SceneManager = sceneManager;
            preparation.PreviousVerifier = sceneManager.VerifySceneBeforeLoading;
            preparation.Verifier = (index, scene, mode) =>
            {
                if (preparation.PreviousVerifier != null && !preparation.PreviousVerifier(index, scene, mode))
                    return false;
                // 만료 뒤 늦게 온 NGO Game 로드도 연결 정리 전까지 거부한다.
                return scene != "Game" || preparation.SceneStarted || IsPreparationActive(preparation);
            };
            sceneManager.VerifySceneBeforeLoading = preparation.Verifier;
            sceneManager.OnSceneEvent += OnInitialGameSceneEvent;
        }

        private void OnInitialGameSceneEvent(SceneEvent sceneEvent)
        {
            var preparation = _randomPreparation;
            if (preparation == null || preparation.Settled || NetworkManager.Singleton == null) return;
            if (NetworkManager.Singleton.IsServer || sceneEvent.ClientId != NetworkManager.Singleton.LocalClientId)
                return;
            if (sceneEvent.SceneEventType != SceneEventType.Load || sceneEvent.SceneName != "Game") return;
            if (IsPreparationActive(preparation)) CompletePreparationForSceneStart(preparation);
        }

        private void CompletePreparationForSceneStart(RandomMatchPreparation preparation)
        {
            preparation.SceneStarted = true;
            preparation.Settled = true;
            DetachPreparationSceneEvents(preparation);
            if (ReferenceEquals(_randomPreparation, preparation)) _randomPreparation = null;
            // [2026-12-23] 준비 시계는 여기서 끝난다. 이 뒤 ~ 경기 시작 전의 상대 이탈은 아래 감시가 이어받는다.
            BeginMatchStartWait("Random");
        }

        // ====================================================================
        // [2026-12-23] 경기 시작 전 상대 이탈 — 안내하고 로비로 돌아가기
        //
        // [초급자용 설명] 무엇이 문제였나
        //   경기에 들어가는 길은 「로비에서 준비 → Game 씬 불러오기 → 두 사람 모두 준비 신호 → 경기 시작」이다.
        //   준비 단계의 이탈은 로비 화면이, 경기 중 이탈은 InGameLinkWatch 가 처리한다. 그런데 그 사이(씬을 불러오는 동안과
        //   준비 신호를 기다리는 동안)의 이탈은 맡은 곳이 없었다. 상대가 이때 나가면 준비 신호 두 개가 영영 모이지 않아
        //   경기가 시작되지 않고, 로딩 화면은 경기가 시작될 때만 꺼지므로 화면이 로딩에서 멈췄다.
        //
        // 어떻게 고쳤나
        //   씬 전환이 시작될 때 「시작 전」 표시를 켜고 경기가 시작되면 끈다. 그 사이 상대가 없어지면
        //   Game 씬이 다 열린 뒤 기존 로비 복귀(BackToLobby)를 부르고, 로비에 도착하면 기존 안내 모달을 띄운다.
        //
        // 왜 끊김 콜백이 아니라 매 프레임 확인하는가
        //   콜백은 씬을 불러오는 도중에 올 수 있는데 그때는 씬을 바꿀 수 없어 어차피 기다려야 한다.
        //   「지금 상대가 있는가」를 직접 보면 콜백이 언제 왔든 결과가 같다.
        //
        // 🔴 새 제한 시간은 없다 — 상대가 접속해 있는 한 얼마나 오래 걸려도 여기서 끝내지 않는다.
        // [2026-12-27] 재경기도 같은 감시를 한다
        //   재경기는 Game 씬을 한 번 더 불러오므로, 그 사이 상대가 사라지면 최초 경기와 똑같이 로딩 화면에 갇혔다.
        //   다른 점은 「지난 경기의 씬이 아직 남아 있다」는 것 하나다. 그래서 두 가지를 더 본다.
        //     ① 지난 경기는 이미 시작된 경기라서, 그것을 「새 경기가 시작됐다」로 착각하면 안 된다.
        //        → 감시를 켤 때의 경기 객체를 기억해 두고, 그것과 다른 객체가 시작돼야 시작으로 본다.
        //     ② 방장이 씬을 바꾸라고 알리기 전에 사라지면 새 씬은 영영 열리지 않는다.
        //        → 이 폰에서 Game 씬 불러오기가 시작되지 않았으면 옛 씬에서 바로 로비로 간다.
        //          이미 시작됐으면 취소할 수 없으므로 새 씬이 열릴 때까지 기다린다.
        // ====================================================================

        // 이 매니저가 이번 경기를 지켜보는가. 매니저가 둘 이상 남아 있어도 세션을 가진 쪽만 로비 복귀를 처리하게 한다.
        private bool _watchingMatchStart;
        // Game 씬이 준비된 것을 본 프레임 번호(-1 = 아직). 그 다음 프레임부터 로비로 돌아간다.
        private int _preStartGameReadyFrame = -1;
        // 씬 전환(또는 재경기 시작 알림)을 본 시각(진단 로그용. 판정에는 쓰지 않는다).
        private double _preStartBeganAt;
        // [재경기 전용] 감시를 켤 때 있던 지난 경기 객체. 최초 경기면 null. 감시가 끝나면 비운다(다음 재경기에 남지 않게).
        private IGameServices _rematchOldServices;
        // [재경기 전용] 이 폰에서 새 Game 씬 불러오기가 시작됐는가.
        private bool _rematchSceneLoadStarted;
        // [재경기 전용] 씬 이벤트를 구독한 대상(뗄 때 같은 대상에서 떼기 위해 보관).
        private NetworkSceneManager _rematchSceneEvents;

        /// <summary>「시작 전」 표시를 켠다. Game 씬 전환이 실제로 시작된 자리(재경기는 시작 알림을 받은 자리)에서만 부른다.</summary>
        /// <param name="source">부른 자리(로그용 — Random / Custom / Rematch).</param>
        private void BeginMatchStartWait(string source)
        {
            _watchingMatchStart = true;
            NetworkLinkState.SetMatchStartPending(true);
            _preStartGameReadyFrame = -1;
            _preStartBeganAt = Time.realtimeSinceStartupAsDouble;
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " PreStartWaitBegin",
                DisconnectDiag.Keys("PreStartWaitBegin", $"Source={source}"));
        }

        /// <summary>
        /// [양쪽에서 실행] 재경기가 시작된다는 알림을 받았다 — 새 경기가 시작될 때까지 상대가 있는지 지켜본다.
        /// NetworkGameEndController.NotifyRematchStartingClientRpc 가 방장과 참가자 모두에서 부른다.
        /// 이미 지켜보는 중이면(씬 불러오기 신호가 알림보다 먼저 온 경우) 아무것도 하지 않는다.
        /// </summary>
        public void BeginRematchStartWait()
        {
            if (_watchingMatchStart) return;

            _rematchOldServices = GameServicesLocator.Current;
            _rematchSceneLoadStarted = false;
            DetachRematchSceneEvents();
            _rematchSceneEvents = NetworkManager.Singleton != null ? NetworkManager.Singleton.SceneManager : null;
            if (_rematchSceneEvents != null) _rematchSceneEvents.OnSceneEvent += OnRematchGameSceneEvent;
            BeginMatchStartWait("Rematch");
        }

        /// <summary>[재경기] 이 폰에서 새 Game 씬 불러오기가 시작됐는지 듣는다(방장은 LoadScene 을 부른 그 자리에서 온다).</summary>
        private void OnRematchGameSceneEvent(SceneEvent sceneEvent)
        {
            NetworkManager network = NetworkManager.Singleton;
            if (network == null || sceneEvent.ClientId != network.LocalClientId) return;
            if (sceneEvent.SceneEventType != SceneEventType.Load || sceneEvent.SceneName != "Game") return;
            _rematchSceneLoadStarted = true;
        }

        /// <summary>재경기용 씬 이벤트 구독을 뗀다. 붙어 있지 않아도 안전하다.</summary>
        private void DetachRematchSceneEvents()
        {
            if (_rematchSceneEvents != null) _rematchSceneEvents.OnSceneEvent -= OnRematchGameSceneEvent;
            _rematchSceneEvents = null;
        }

        /// <summary>「시작 전」 표시를 끈다. 켜져 있지 않아도 안전하다.</summary>
        private void EndMatchStartWait()
        {
            if (!_watchingMatchStart) return;
            _watchingMatchStart = false;
            NetworkLinkState.SetMatchStartPending(false);
            // 재경기용 값을 모두 비운다 — 연속으로 재경기해도 지난 회차 값이 남지 않게.
            DetachRematchSceneEvents();
            _rematchOldServices = null;
            _rematchSceneLoadStarted = false;
        }

        /// <summary>지금이 「씬 전환(재경기는 시작 알림) 뒤 ~ 경기 시작 전」인가.</summary>
        private bool IsWaitingMatchStart()
        {
            if (!_watchingMatchStart) return false;
            // GameServicesLocator.Current 는 Game 씬의 GameBootstrapper 다(로비에서는 null = 아직 시작 전).
            IGameServices services = GameServicesLocator.Current;
            if (services == null) return true;
            // 재경기: 지난 경기 객체는 「이미 시작된」 상태로 남아 있다. 그것은 새 경기의 시작이 아니다.
            if (ReferenceEquals(services, _rematchOldServices)) return true;
            return !services.IsNetworkGameStarted;
        }

        /// <summary>경기 시작을 보면 감시를 끝내고, 시작 전에 상대가 없어졌으면 로비로 돌아간다.</summary>
        private void UpdateMatchStart()
        {
            if (!_watchingMatchStart) return;
            if (!IsWaitingMatchStart())
            {
                // 경기가 시작됐다. 이 뒤의 이탈 판정(승패·전적)은 종전 그대로 InGameLinkWatch 가 맡는다.
                EndMatchStartWait();
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " PreStartWaitEnd",
                    DisconnectDiag.Keys("PreStartWaitEnd", $"Result=MatchStarted, WaitedSec={PreStartWaitedSecText()}"));
                return;
            }

            // Game 씬을 불러오는 도중에는 연결 종료와 씬 전환을 겹치지 않는다. 다 열리고 한 프레임이 지난 뒤에 움직인다.
            // 재경기인데 지난 씬이 아직 남아 있으면: 불러오기가 시작됐으면 새 씬을 기다리고, 시작되지 않았으면 여기서 판단한다.
            IGameServices current = GameServicesLocator.Current;
            bool inOldScene = current != null && ReferenceEquals(current, _rematchOldServices);
            if (current == null || (inOldScene && _rematchSceneLoadStarted))
            {
                _preStartGameReadyFrame = -1; // 새 씬이 열린 프레임부터 다시 센다
                return;
            }
            if (_preStartGameReadyFrame < 0)
            {
                _preStartGameReadyFrame = Time.frameCount;
                return;
            }
            if (Time.frameCount <= _preStartGameReadyFrame) return;

            string reason = FindPreStartLossReason();
            if (reason != null) AbortBeforeMatchStart(reason, inOldScene ? "Old" : "New");
        }

        /// <summary>상대와의 연결이 없어졌으면 그 이유(로그용)를, 아직 이어져 있으면 null 을 돌려준다.</summary>
        private static string FindPreStartLossReason()
        {
            NetworkManager network = NetworkManager.Singleton;
            if (network == null || !network.IsListening) return "NetworkStopped";
            // Host: 접속자 목록에는 Host 자신도 들어 있다. 2명보다 적으면 상대가 없다.
            if (network.IsServer) return network.ConnectedClientsList.Count < 2 ? "PeerLeft" : null;
            return network.IsConnectedClient ? null : "HostLost";
        }

        /// <summary>
        /// 시작하지 못한 경기를 접고 로비로 돌아간다. 결과 화면·승패·전적은 만들지 않는다(시작하지 않은 경기다).
        /// 안내 모달은 로비 화면이 다 열린 뒤 띄운다(LobbyRootView.Start).
        /// </summary>
        /// <param name="reason">진단용 이유. 화면에는 쓰지 않는다.</param>
        /// <param name="scene">진단용 — 어느 씬에서 나가는가(Old = 재경기 전의 씬 그대로, New = 새로 열린 씬).</param>
        private void AbortBeforeMatchStart(string reason, string scene)
        {
            GameLog.Dev.Warn("Network", nameof(NetworkGameManager), DisconnectDiag.MessagePrefix + " PreStartAbort",
                DisconnectDiag.Keys("PreStartAbort", $"Reason={reason}, Scene={scene}, Action=BackToLobby, WaitedSec={PreStartWaitedSecText()}"));

            // 연결을 내리기 전에 이탈 감시를 먼저 끝낸다. 순서가 바뀌면 내가 내린 연결을 「경기 중 끊김」으로 판정할 수 있다.
            InGameLinkWatch.StopBeforeMatchStart();
            // 재경기는 결과 화면이 게임 시간을 멈춘(timeScale=0) 채로 시작되고, 새 경기가 맵을 불러올 때 풀린다.
            //   그 전에 로비로 나가면 로비까지 멈춘 채로 남으므로 여기서 되돌린다(최초 경기는 원래 1 이라 그대로다).
            Time.timeScale = 1f;
            _isRandomMatchmaking = false;
            NetworkLinkState.RequestMatchStartAbortNotice();
            BackToLobby();
        }

        /// <summary>씬 전환 시작부터 지금까지의 시간(초) — 로그용 글자.</summary>
        private string PreStartWaitedSecText() =>
            (Time.realtimeSinceStartupAsDouble - _preStartBeganAt).ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// [커스텀 게임 Client · 재경기 Client] Host 가 시작한 Game 씬 로딩을 받으면 「시작 전」 표시를 켠다.
        /// 랜덤 매칭은 OnInitialGameSceneEvent 가 준비 완료와 함께 켜므로 여기서는 다루지 않는다.
        /// </summary>
        private void OnCustomClientGameSceneEvent(SceneEvent sceneEvent)
        {
            NetworkManager network = NetworkManager.Singleton;
            if (network == null || network.IsServer || _randomPreparation != null) return;
            if (sceneEvent.ClientId != network.LocalClientId) return;
            if (sceneEvent.SceneEventType != SceneEventType.Load || sceneEvent.SceneName != "Game") return;
            // 이미 Game 씬 안이면 재경기다. 보통은 시작 알림(RPC)이 먼저 와서 감시가 켜져 있다.
            //   알림과 씬 신호의 도착 순서에 기대지 않도록, 씬 신호가 먼저 와도 여기서 감시를 켜고 「불러오기 시작됨」을 적는다.
            if (GameServicesLocator.Current != null)
            {
                BeginRematchStartWait();
                _rematchSceneLoadStarted = true;
                return;
            }
            BeginMatchStartWait("Custom");
        }

        private void DetachPreparationSceneEvents(RandomMatchPreparation preparation)
        {
            if (preparation.SceneManager == null) return;
            preparation.SceneManager.OnSceneEvent -= OnInitialGameSceneEvent;
            if (preparation.SceneManager.VerifySceneBeforeLoading == preparation.Verifier)
                preparation.SceneManager.VerifySceneBeforeLoading = preparation.PreviousVerifier;
            preparation.SceneManager = null;
        }

        private void FailRandomMatchPreparation(RandomMatchPreparation preparation, string reason,
                                                NetworkMapTransfer failedTransfer = null)
        {
            if (!ReferenceEquals(_randomPreparation, preparation) || preparation.Settled) return;
            preparation.Settled = true;
            _mapTransferGateSettled = true;
            _mapTransferInProgress = false;
            ClearMapTransferRoundActions();
            QueuePreparationCleanup(preparation);
            // 기존 실패 RPC가 있는 경우만 통보한다. 아직 연결되지 않은 상대에게 전달을 약속하지 않는다.
            var transfer = failedTransfer != null ? failedTransfer : _activeMapTransfer;
            if (preparation.NetworkOwner != null && preparation.NetworkOwner.IsServer && transfer != null)
                NotifyClientsOfFirstRoundFailure(transfer);
            StartCoroutine(AllowPreparationShutdownNextFrame(preparation));
            GameLog.Dev.Warn("Network", nameof(NetworkGameManager), "랜덤 최초 경기 준비 실패",
                             $"Reason={reason}");
            OnRandomMatchPreparationFailed?.Invoke(reason);
        }

        private IEnumerator AllowPreparationShutdownNextFrame(RandomMatchPreparation preparation)
        {
            yield return null;
            preparation.ShutdownAllowed.TrySetResult(true);
        }

        private void QueuePreparationCleanup(RandomMatchPreparation preparation)
        {
            if (preparation.CleanupStarted) return;
            preparation.CleanupStarted = true;
            _preparationCleanup = Task.WhenAll(_preparationCleanup, preparation.CleanupFinished.Task);
            _ = CleanupPreparationSessionAsync(preparation);
        }

        private async Task CleanupPreparationSessionAsync(RandomMatchPreparation preparation)
        {
            Exception failure = null;
            try
            {
                // SDK wrapper가 늦게 쓰는 공유 Lobby/Relay 상태까지 받은 뒤 자신의 세션을 정리한다.
                await preparation.SetupFinished.Task;
                await preparation.ShutdownAllowed.Task;
                await DisconnectSessionAsync(preparation.NetworkOwner, useOwnedNetwork: true);
            }
            catch (Exception e)
            {
                failure = e;
                GameLog.Ops.Error(LogEvent.GameSessionStartUnhandledException, "Network", nameof(NetworkGameManager),
                                  "랜덤 경기 준비 실패 후 연결 정리 실패", e, "Flow=PreparationCleanup");
            }
            finally
            {
                // 완료 신호의 동기 continuation이 새 회차를 시작하기 전에 소유 상태를 모두 비운다.
                DetachPreparationSceneEvents(preparation);
                if (ReferenceEquals(_randomPreparation, preparation)) _randomPreparation = null;
                if (failure == null) preparation.CleanupFinished.TrySetResult(true);
                else
                {
                    preparation.CleanupFinished.TrySetException(failure);
                    // UI는 이미 복구됐다. 정리 실패는 관측하고 다음 SDK 진입도 이 오류로 차단한다.
                    _ = preparation.CleanupFinished.Task.Exception;
                }
            }
        }
        private async Task WaitForPreparationCleanupAsync(CancellationToken token = default)
        {
            var cleanup = _preparationCleanup;
            if (token.CanBeCanceled && !cleanup.IsCompleted)
            {
                var canceled = new TaskCompletionSource<bool>();
                using (token.Register(() => canceled.TrySetCanceled()))
                {
                    if (await Task.WhenAny(cleanup, canceled.Task) != cleanup)
                        throw new OperationCanceledException(token);
                }
            }
            await cleanup;
            token.ThrowIfCancellationRequested();
        }

        // ====================================================================
        // A방식 — Lobby CreateOrJoin 기반 매칭 게임 시작 (2026-07-17 추가)
        // ====================================================================

        /// <summary>
        /// 매칭 성사 후 실제 게임을 시작한다 (A방식: Lobby CreateOrJoin 선점).
        ///
        /// 흐름:
        ///   1) 모든 플레이어가 동일 matchId 를 키로 Lobby 에 CreateOrJoin 요청.
        ///      - 먼저 만든 쪽 → Lobby "생성" → 호스트(IsHost == true)
        ///      - 나중에 온 쪽 → 기존 Lobby "참가" → 클라이언트(IsHost == false)
        ///   2) 호스트/클라이언트 각자 후속 처리로 분기.
        /// </summary>
        /// <param name="matchId">매칭된 Match ID (Lobby 고유 ID 로도 사용).</param>
        private async Task StartMatchmadeGameAsync(string matchId, RandomMatchPreparation preparation)
        {
            // Lobby CreateOrJoin — 서버가 원자적으로 처리하여 정확히 한 명만 호스트가 된다.
            var lobby = await _lobbyManager.CreateOrJoinLobbyByMatchIdAsync(
                matchId, $"match_{matchId}", maxPlayers: 2);
            RequirePreparationActive(preparation);

            if (lobby == null)
            {
                // OnError?.Invoke("매칭 방 생성/참가에 실패했습니다. 다시 시도해주세요.");
                FailRandomMatchPreparation(preparation, "LobbySetupFailed");
                return;
            }

            bool isHost = _lobbyManager.IsHost;
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "CreateOrJoin 으로 역할 확정",
                             $"Role={(isHost ? "Host" : "Client")}, MatchId={matchId}");

            // [2026-12-17 1-5] 참가 쪽은 Host 프로토콜 버전을 대조한다. 다르면 경기를 시작하지 않는다.
            //   Host 쪽은 연결 승인 payload 로 참가자 버전을 대조하므로(ApproveConnectionByProtocolVersion)
            //   구버전 참가자도 여기서 막힌다. 안내는 기존 준비 실패 경로(팝업·로비 복귀)를 그대로 쓴다.
            if (!isHost)
            {
                int? hostProtocolVersion = _lobbyManager.GetHostProtocolVersion();
                if (!GameProtocolVersion.IsCompatible(hostProtocolVersion))
                {
                    GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                     "프로토콜 버전 불일치 — 랜덤 매칭 참가 중단",
                                     $"HostProtocolVersion={(hostProtocolVersion.HasValue ? hostProtocolVersion.Value.ToString() : "-")}, " +
                                     $"LocalProtocolVersion={GameProtocolVersion.Current}");
                    // [2026-12-20 Plan 12절] 화면이 업데이트 / 상대 옛 버전 팝업을 고를 수 있게 정보를 남긴다.
                    LastVersionMismatch = VersionMismatchInfo.FromHostVersion(hostProtocolVersion, "RandomClient");
                    FailRandomMatchPreparation(preparation, "ProtocolVersionMismatch");
                    return;
                }
            }

            if (isHost)
                await HostMatchmadeGameAsync(lobby.LobbyCode, preparation);
            else
                await JoinMatchmadeGameAsync(preparation);
        }

        /// <summary>
        /// 매칭 호스트 후속 처리.
        /// Lobby 는 이미 CreateOrJoin 으로 생성됐으므로, Relay 할당 → JoinCode 를 Lobby 에 기록 →
        /// StartHost → Heartbeat 순으로 진행한다.
        /// (기존 HostGameAsync 의 Relay·Host 로직을 매칭 경로에 맞게 재구성 — Lobby 생성 단계는 제외)
        /// </summary>
        /// <param name="lobbyCode">CreateOrJoin 으로 만든 Lobby 의 참가 코드 (OnHostStarted 전달용).</param>
        private async Task HostMatchmadeGameAsync(string lobbyCode, RandomMatchPreparation preparation)
        {
            try
            {
                // 1. Relay 서버 할당 + Join Code 발급
                string relayJoinCode = await _relayManager.CreateRelayAsync();
                RequirePreparationActive(preparation);
                if (string.IsNullOrEmpty(relayJoinCode))
                {
                    // OnError?.Invoke("Relay 할당 실패. 네트워크 상태를 확인하세요.");
                    FailRandomMatchPreparation(preparation, "RelayAllocationFailed");
                    return;
                }

                // 2. 발급받은 Relay Join Code 를 Lobby Data 에 기록 → 클라이언트가 읽어감
                await _lobbyManager.UpdateRelayJoinCodeAsync(relayJoinCode);
                RequirePreparationActive(preparation);

                // 3. Client 접속/끊김 감지 콜백 — StartHost() 이전에 등록 (레이스 컨디션 방지)
                NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                AttachDisconnectHandler(NetworkManager.Singleton, "RandomHost");

                // 4. NetworkManager Host 시작
                if (!StartNetworkHost())
                {
                    NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                    // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                    DetachDisconnectHandler(NetworkManager.Singleton, "RandomHostStartFailed");
                    // OnError?.Invoke("NetworkManager.StartHost() 실패.");
                    FailRandomMatchPreparation(preparation, "StartHostFailed");
                    return;
                }

                RequirePreparationActive(preparation);
                AttachPreparationSceneEvents(preparation);

                // 5. Host Heartbeat 시작 (Lobby 활성 유지)
                StartHeartbeat();

                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "매칭 Host 게임 시작 완료",
                                 $"LobbyCode={lobbyCode}");
                OnHostStarted?.Invoke(lobbyCode);
            }
            catch (Exception e)
            {
                if (preparation.Settled) return;
                // 최종 catch · 고유 예외. Flow 로 어느 경로였는지 분해한다.
                GameLog.Ops.Error(LogEvent.GameSessionStartUnhandledException, "Network", nameof(NetworkGameManager),
                                  "매칭 Host 시작 처리 중 예외", e, "Flow=MatchHost");
                // OnError?.Invoke($"Host 시작 오류: {e.Message}");
                FailRandomMatchPreparation(preparation, "HostSetupException");
            }
        }

        /// <summary>
        /// 매칭 클라이언트 후속 처리.
        /// Lobby 는 이미 CreateOrJoin 으로 참가된 상태다. 다만 호스트가 Relay 를 할당하고
        /// JoinCode 를 Lobby 에 기록하기까지 시간차가 있으므로, RelayJoinCode 가 채워질 때까지
        /// Lobby 를 폴링하며 대기한 뒤 Relay 참가 → StartClient 를 진행한다.
        /// 이것이 클라이언트가 매칭으로 게임에 들어오는 <b>유일한 경로</b>다.
        /// </summary>
        private async Task JoinMatchmadeGameAsync(RandomMatchPreparation preparation)
        {
            try
            {
                // 1. 호스트가 RelayJoinCode 를 Lobby 에 기록할 때까지 폴링 대기
                const int maxRetries = 15;   // 최대 약 15초 대기
                const int retryDelayMs = 1000;
                string relayJoinCode = null;

                for (int i = 0; i < maxRetries; i++)
                {
                    // 최신 Lobby Data 를 서버에서 다시 받아온 뒤 JoinCode 확인
                    await _lobbyManager.RefreshCurrentLobbyAsync();
                    RequirePreparationActive(preparation);
                    relayJoinCode = _lobbyManager.GetRelayJoinCode();

                    if (!string.IsNullOrEmpty(relayJoinCode))
                        break;

                    // 루프 안 진행 로그는 상태 "전이"가 아니다(LogRules.md 1.14 금지 사항 8).
                    // 개발 판정이라 릴리스에서는 호출과 인자 평가까지 통째로 사라진다(1.7).
                    GameLog.Dev.Info("Network", nameof(NetworkGameManager), "RelayJoinCode 대기 중",
                                     $"Attempt={i + 1}, MaxRetries={maxRetries}");
                    await Task.Delay(retryDelayMs);
                    RequirePreparationActive(preparation);
                }

                if (string.IsNullOrEmpty(relayJoinCode))
                {
                    // OnError?.Invoke("호스트의 Relay 준비를 기다리지 못했습니다. 다시 시도해주세요.");
                    FailRandomMatchPreparation(preparation, "RelayCodeUnavailable");
                    return;
                }

                // 2. Relay 서버 참가 + UnityTransport 설정
                bool relayJoined = await _relayManager.JoinRelayAsync(relayJoinCode);
                RequirePreparationActive(preparation);
                // if (!relayJoined) { OnError?.Invoke("Relay 참가 실패."); return; }
                if (!relayJoined) { FailRandomMatchPreparation(preparation, "RelayJoinFailed"); return; }

                // 3. NetworkManager Client 시작 — 끊김 콜백을 StartClient 이전에 등록
                // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                AttachDisconnectHandler(NetworkManager.Singleton, "RandomClient");

                if (!StartNetworkClient())
                {
                    // [2026-11-26 U-16 구독 누적 수정] 끊김 콜백은 아래 헬퍼로 붙이고 뗀다(중복 구독 방지 + DisconnectCallbackSub 로그).
                    DetachDisconnectHandler(NetworkManager.Singleton, "RandomClientStartFailed");
                    // OnError?.Invoke("StartClient() 실패.");
                    FailRandomMatchPreparation(preparation, "StartClientFailed");
                    return;
                }

                RequirePreparationActive(preparation);
                AttachPreparationSceneEvents(preparation);

                GameLog.Dev.Info("Network", nameof(NetworkGameManager),
                                 "Client 게임 참가 완료 (매칭 — CreateOrJoin)");
                OnClientConnected?.Invoke();
            }
            catch (Exception e)
            {
                if (preparation.Settled) return;
                // 최종 catch · 고유 예외.
                GameLog.Ops.Error(LogEvent.GameSessionStartUnhandledException, "Network", nameof(NetworkGameManager),
                                  "매칭 Client 참가 처리 중 예외", e, "Flow=MatchJoin");
                // OnError?.Invoke($"참가 오류: {e.Message}");
                FailRandomMatchPreparation(preparation, "ClientSetupException");
            }
        }

        /// <summary>
        /// 진행 중인 매칭을 취소.
        /// 폴링 루프를 중단하고 티켓을 삭제.
        /// </summary>
        public async Task CancelMatchmakingAsync()
        {
            // 기존 공유 필드 삭제는 생성 중인 ticket을 놓치므로 소유 회차의 finally에 맡긴다.
            // _matchmakingCts?.Cancel();
            // await _matchmakerManager.CancelTicketAsync(_currentTicketId);
            // _currentTicketId = null;
            // _isRandomMatchmaking = false;
            var attempt = _matchmakingAttempt;
            if (attempt == null || attempt.HandedOff) return;
            attempt.Cancellation.Cancel();
            await attempt.Completed.Task;
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "매칭 취소 완료");
        }

        // ====================================================================
        // 프로퍼티 노출
        // ====================================================================

        /// <summary>현재 참가 중인 Lobby 정보 (null 이면 미참가).</summary>
        public Unity.Services.Lobbies.Models.Lobby CurrentLobby => _lobbyManager?.CurrentLobby;

        /// <summary>UGS 초기화 완료 여부.</summary>
        public bool IsInitialized => _servicesInitializer?.IsInitialized ?? false;

        /// <summary>현재 자신이 Host 인지 여부.</summary>
        public bool IsHost => _lobbyManager?.IsHost ?? false;

        /// <summary>현재 세션이 랜덤 매칭으로 시작되었는지 여부.</summary>
        public bool IsRandomMatchmaking => _isRandomMatchmaking;

        // ====================================================================
        // 씬 전환 — 🔴 게이트(무작위 맵 3단계 I)
        //
        // 여기가 "맵이 준비되기 전에는 전투 씬으로 못 넘어간다"를 실제로 강제하는 자리다.
        // 종전에는 BattleViewModel 이 두 명이 접속한 순간 LoadGameScene() 을 **직접** 불렀다.
        // 이제는 이 메서드를 부르고, 씬 로드는 맵 전송이 성공했을 때만 일어난다.
        //
        // ⚠️ 게이트의 **주인**은 이 클래스가 아니라 NetworkMapTransfer(Infrastructure)다.
        //    이 클래스는 NetworkBehaviour 가 아니라(그래서 RPC 를 직접 쓸 수 없다)
        //    959행짜리 세션 매니저이고 로비 UI 가 직접 참조하므로, NetworkBehaviour 로
        //    승격하면 초기화 순서 전체가 영향권에 든다(계획서 §4-1 후보 C 탈락).
        //    그래서 여기는 **위임 진입점**만 갖는다.
        //
        // 🔴 [재경기 맵 A, 2026-09-15] 진입점이 **하나에서 둘**이 됐다.
        //      · BeginMapTransferAndLoadGameScene() — 최초 경기(로비에서 BattleViewModel 이 부른다)
        //      · BeginRematchMapTransfer(...)       — 재경기(전투 씬에서 NetworkGameEndController 가 부른다)
        //    둘은 **같은 본체**(BeginMapTransferRound)를 쓰고, 다른 것은 「결말에 무엇을 하는가」뿐이다.
        //    규칙 16 이 *"최초 경기와 재경기는 모두 씬에 종속되지 않는 공용 전송 경로를 사용한다"* 고
        //    정하므로, 절차를 복사해 두 벌로 만들지 않고 결말만 밖에서 정하게 했다.
        // ====================================================================

        /// <summary>
        /// [Host 전용] 이번 판의 맵을 준비·전송하고, <b>성공했을 때만</b> 전투 씬으로 넘어간다.
        /// 두 명이 접속 완료한 시점에 BattleViewModel 이 부른다.
        ///
        /// 하는 일 순서(실제 절차는 공용 본체 <see cref="BeginMapTransferRound"/> 에 있다):
        ///   ① 맵 전송용 NetworkObject 를 로비에서 동적 스폰한다(Host 권한).
        ///   ② 그 객체의 결말 이벤트 두 개를 구독한다(성공 → 씬 로드 / 실패 → 로비 유지).
        ///   ③ 이번 판의 root seed 를 뽑아(<see cref="Hexiege.Domain.MapRootSeed.Create"/>) 전송을 시작한다.
        ///
        /// 🔴 <b>실패하면 씬을 절대 넘기지 않는다</b>
        ///    (GameSystemRules_RandomMap.md 규칙 16 — *"어떤 실패에서도 전투 씬으로 전환하지 않는다"*).
        ///    대신 <see cref="OnMapTransferFailed"/> 를 발행해 로딩 UI 를 내리게 한다.
        ///
        /// ⚠️ 왜 로비에서 스폰하는가: 규칙 16 이 *"해시가 같을 때만 전투 씬 전환을 시작한다"* 고
        ///    정하므로 해시 대조가 씬 전환보다 **먼저** 끝나야 한다. 즉 전송은 로비에서 일어난다.
        ///    확정된 맵은 씬 재로드를 넘어야 하므로 이 객체가 아니라
        ///    MapHandoff(Application 정적 홀더)가 들고 넘어간다.
        /// </summary>
        public void BeginMapTransferAndLoadGameScene()
        {
            if (_randomPreparation != null && !IsPreparationActive(_randomPreparation)) return;
            // 🔴 이름과 시그니처를 그대로 둔다 — 호출부(BattleViewModel)가 한 줄도 바뀌지 않아야
            //    최초 경기 경로의 회귀 면적이 0이 된다(계획서 §1 분할-1).
            //    달라진 것은 "본문이 공용 메서드로 옮겨졌다"는 사실뿐이고, 넘기는 값
            //    (성공 → LoadGameScene / 실패 → 기존 이벤트)은 종전과 완전히 같다.
            BeginMapTransferRound(MapTransferRoundKind.First, LoadGameScene, null);
        }

        /// <summary>
        /// [Host 전용] <b>재경기</b>용 진입점. 결과 화면을 띄워 둔 채로 새 맵을 준비·전송하고,
        /// 그 결말을 <b>부른 쪽이 정한 대로</b> 처리한다.
        ///
        /// 최초 경기용 <see cref="BeginMapTransferAndLoadGameScene"/> 와 <b>같은 절차</b>를 쓴다
        /// (GameSystemRules_RandomMap.md 규칙 16 — *"최초 경기와 재경기는 모두 씬에 종속되지 않는
        /// 공용 전송 경로를 사용한다"*). 다른 것은 결말에 무엇을 하는가뿐이다.
        ///
        /// 🔴 <b>씬 재로드는 이 클래스가 하지 않는다.</b> 재경기의 씬 재로드는
        ///    <c>NetworkGameEndController.StartRematch()</c> 가 이미 하고 있고, 그 메서드는
        ///    동적 스폰 NetworkObject 정리까지 함께 한다. 여기서 <see cref="LoadGameScene"/> 을
        ///    부르면 그 정리가 건너뛰어져 지난 판의 유닛·건물이 남는다.
        ///    그래서 성공 시 할 일을 <paramref name="onSucceeded"/> 로 <b>받기만</b> 한다.
        /// </summary>
        /// <param name="onSucceeded">양쪽 검증까지 끝나 새 맵이 확정됐을 때 부를 콜백(필수)</param>
        /// <param name="onFailed">
        /// 준비·전송·검증이 실패했을 때 부를 콜백(필수). 인자는 <b>진단용 사유 문자열</b>과
        /// <b>내부 error code</b> 둘이다. error code 는 규칙 18 의 문구 분기(연결 끊김인가 아닌가)에
        /// 쓰이며, 전송이 시작조차 못 했으면 <c>MapTransferErrorCode.None</c> 이 들어간다.
        /// </param>
        public void BeginRematchMapTransfer(Action onSucceeded, Action<string, MapTransferErrorCode> onFailed)
        {
            if (onSucceeded == null || onFailed == null)
            {
                // [개발] 호출부 실수다. 재경기는 결말 두 갈래가 **둘 다** 배선돼야 성립한다 —
                //   성공 콜백이 없으면 맵만 만들고 아무 일도 일어나지 않고,
                //   실패 콜백이 없으면 결과 화면의 버튼이 잠긴 채 영영 돌아오지 않는다.
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "재경기 맵 준비 요청에 결말 콜백이 빠져 있어 시작하지 않았다",
                                 $"HasSucceeded={onSucceeded != null}, HasFailed={onFailed != null}");
                if (onFailed != null) onFailed("RematchCallbackMissing", MapTransferErrorCode.None);
                return;
            }

            BeginMapTransferRound(MapTransferRoundKind.Rematch, onSucceeded, onFailed);
        }

        /// <summary>
        /// 🔴 <b>최초 경기와 재경기가 공유하는 본체.</b> 스폰 → 결말 구독 → root seed → 전송 시작까지
        /// 한 회차를 여는 절차 전부가 여기에 있다.
        ///
        /// 종전에는 이 본문이 <see cref="BeginMapTransferAndLoadGameScene"/> 안에 그대로 있었다.
        /// 재경기도 같은 절차가 필요해졌으므로 <b>한 벌만 남기고 갈랐다</b>(계획서 §1 분할-1).
        /// 복사해서 두 벌로 두지 않은 이유는 늘 같다 — 두 벌이 되면 언젠가 한쪽만 고쳐진다.
        /// </summary>
        /// <param name="roundKind">
        /// 이번 회차가 최초 경기인가 재경기인가. 🔴 <b>절차를 가르는 값이 아니라 로그 표식이다</b> —
        /// 전송 쪽이 결말 로그에 <c>Round=</c> 로 실어, 문제가 났을 때 어느 경기의 전송이었는지
        /// 로그만 보고 가려낼 수 있게 한다(계획서 §6-B).
        /// </param>
        /// <param name="onSucceeded">성공 시 할 일</param>
        /// <param name="onFailed">
        /// 실패 시 알릴 곳. null 이면 기존 <see cref="OnMapTransferFailed"/> 이벤트로 알린다.
        /// 인자는 진단용 사유 문자열 + 내부 error code 다(규칙 18 의 문구 분기용).
        /// </param>
        private void BeginMapTransferRound(MapTransferRoundKind roundKind,
                                           Action onSucceeded, Action<string, MapTransferErrorCode> onFailed)
        {
            // 🔴 중복 요청 가드가 **가장 앞**이다. 접속 콜백이 두 번 울리는 등으로 두 번 불릴 수
            //    있는데, 두 번 스폰하면 같은 판에 전송 객체가 둘이 되어 결말도 둘이 된다.
            //    가드 자체에는 결말 로그를 남기지 않는다 — 여기서 되돌아가는 것은 정상 흐름이고,
            //    "무엇이 또 오려 했는가"는 개발 축으로만 남긴다(LogRules 1.14 금지 8).
            if (_mapTransferInProgress)
            {
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "맵 준비가 이미 진행 중이라 중복 요청을 무시했다",
                                 $"RejectedRound={roundKind}");

                // 🔴 거절당한 **이번 요청**의 실패 콜백만 부른다(진행 중인 회차의 것이 아니다).
                //    안 부르면 재경기에서 "수락했는데 아무 일도 일어나지 않고 버튼도 잠긴 채"
                //    남는다. 최초 경기는 onFailed 가 null 이라 종전과 완전히 같은 동작이다.
                //   ⚠️ error code 는 None 이다 — 전송 계층이 판정한 실패가 아니라 이 클래스가 거절한 것이다.
                if (onFailed != null) onFailed("MapTransferAlreadyInProgress", MapTransferErrorCode.None);
                return;
            }

            // 여기서부터가 새 회차다. 지난 회차의 "결말을 이미 알렸다" 표시를 지운다.
            // (중복 요청 가드보다 **뒤**에 두는 것이 중요하다 — 앞에 두면 진행 중인 회차의
            //  표시를 중복 요청이 지워 버려 같은 판의 결말이 두 번 나갈 수 있다.)
            _mapTransferGateSettled = false;

            // 이번 회차의 결말에 무엇을 할지 보관한다. 결말 처리 자리(성공/실패)에서 꺼내 쓰고
            // 그 자리에서 곧바로 비운다 — 지난 회차의 콜백이 다음 회차에 남아 있으면
            // 「최초 경기가 성공했는데 결과 화면 복원 코드가 불린다」 같은 사고가 난다.
            _mapTransferSuccessAction = onSucceeded;
            _mapTransferFailureAction = onFailed;

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                // 정상 흐름에서는 올 수 없다 — 이 메서드를 부르는 BattleViewModel.OnClientConnected
                // 는 Host 에서만 발행되기 때문이다. 그래도 막아 둔다(불변식 위반).
                GameLog.Ops.Warn(LogEvent.SceneLoadRequestedByNonServer, "Network", nameof(NetworkGameManager),
                                 "서버가 아닌 쪽에서 맵 준비·씬 전환을 요청했다 — 무시한다",
                                 $"HasSingleton={NetworkManager.Singleton != null}");
                FailMapTransferGate("NotServer");
                return;
            }

            if (_mapTransferPrefab == null)
            {
                // [개발] Inspector 배선 누락 = 설정 오류다. LogRules 1.3 분류 원칙 3 의 단서에 따라
                //   Error 가 아니라 Warn + 개발로 낮춘다 — 모든 기기에서 똑같이 실패하므로
                //   플레이어 빌드에 도달하기 전 에디터 첫 실행에 반드시 드러난다.
                //   (선례: GameBootstrapper.Map.cs 의 "GameConfig 가 Inspector 에 연결되지 않아…")
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "맵 전송 프리팹이 Inspector 에 연결되지 않아 맵을 준비할 수 없다 — " +
                                 "NetworkGameManager 의 Map Transfer Prefab 항목을 확인할 것");
                FailMapTransferGate("MapTransferPrefabMissing");
                return;
            }

            _mapTransferInProgress = true;

            // ── ① 동적 스폰 ────────────────────────────────────────────────
            GameObject instance = Instantiate(_mapTransferPrefab);

            NetworkObject networkObject = instance.GetComponent<NetworkObject>();
            NetworkMapTransfer transfer = instance.GetComponent<NetworkMapTransfer>();

            if (networkObject == null || transfer == null)
            {
                // 프리팹은 연결됐는데 컴포넌트가 빠진 경우다. 위와 같은 이유로 개발 축.
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "맵 전송 프리팹에 필요한 컴포넌트가 없다",
                                 $"HasNetworkObject={networkObject != null}, " +
                                 $"HasMapTransfer={transfer != null}");
                Destroy(instance);
                FailMapTransferGate("MapTransferPrefabMalformed");
                return;
            }

            // 🔴 Spawn() 을 먼저 해야 한다. BeginHostMapTransfer 가 !IsSpawned 면 바로 false 를
            //    돌려주고, RPC 도 스폰된 뒤에만 나갈 수 있기 때문이다.
            networkObject.Spawn();

            _activeMapTransfer = transfer;

            // ── ② 결말 구독 (= 게이트) ─────────────────────────────────────
            transfer.OnHostTransferSucceeded += HandleMapTransferSucceeded;
            transfer.OnHostTransferFailed += HandleMapTransferFailed;

            // ── ③ root seed 를 뽑아 전송 시작 ──────────────────────────────
            // 🔴 seed 를 뽑는 계산은 여기에 적지 않는다. 싱글플레이(GameBootstrapper)와
            //    같은 함수를 쓴다 — 두 벌로 복사하면 언젠가 한쪽만 고쳐져 싱글과 멀티가
            //    서로 다른 방식으로 seed 를 뽑는 상태가 조용히 생긴다.
            // (완전 수식으로 쓴다 — 이 파일은 Unity.Netcode / UGS / UnityEngine 타입을 함께 쓰는 자리라
            //  네임스페이스를 더 열지 않는 편이 이름 충돌 위험이 없다. 같은 이유로
            //  Unity.Services.Lobbies.Models.Lobby 도 이 파일에서 완전 수식으로 쓰고 있다.)
            ulong rootSeed = Hexiege.Domain.MapRootSeed.Create();

            // 🔴 2026-09-14: 종전에는 두 번째 인자로 ReadMapTestModeEnabled() 를 함께 넘겼다.
            //    「맵 테스트 모드」가 규칙에서 삭제돼 인자가 root seed 하나로 줄었다.
            bool started = transfer.BeginHostMapTransfer(rootSeed, roundKind);

            if (!started)
            {
                // 맵 준비 자체가 실패했다(실패 로그는 BeginHostMapTransfer 안에서 이미 운영 축으로
                // 남겼다 — MapPreparationFailed). 여기서 또 운영 로그를 내지 않는다(금지 9).
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "맵 전송을 시작하지 못했다 — 전투 씬으로 넘어가지 않는다",
                                 $"Round={roundKind}, RootSeed={rootSeed}");

                // 🔴 [2026-10-12] 방금 스폰한 전송 객체(transfer)를 함께 넘긴다 — 실패 게이트가
                //    접속한 쪽에 실패 통보를 보내려면 이 객체가 필요하기 때문이다. 스폰 전에 실패하는
                //    위쪽 자리들(서버 아님 · 프리팹 누락 · 컴포넌트 누락)은 보낼 객체가 없어 넘기지 않는다.
                FailMapTransferGate("BeginHostMapTransferRejected", MapTransferErrorCode.None, transfer);
            }
        }

        /// <summary>
        /// [Host] 맵 전송이 성공했다 → <b>이제서야</b> 전투 씬을 로드한다.
        /// 규칙 16 *"해시가 같을 때만 전투 씬 전환을 시작한다"* 가 지켜지는 지점이다.
        /// </summary>
        private void HandleMapTransferSucceeded()
        {
            // 🔴 이번 회차의 결말을 이미 처리했다면 아무것도 하지 않는다.
            //    특히 "실패로 판정해 로비에 남기로 한 뒤" 성공 통보가 늦게 따라오는 경우를 막는다 —
            //    그대로 두면 실패한 판인데 전투 씬으로 넘어간다(규칙 16 정면 위반).
            if (_mapTransferGateSettled) return;
            _mapTransferGateSettled = true;

            GameLog.Dev.Info("Network", nameof(NetworkGameManager),
                             "맵 전송 성공 — 씬 전환 게이트를 통과했다");

            CleanupMapTransferSubscription();
            _mapTransferInProgress = false;

            // 🔴 콜백을 **먼저 꺼내 두고 필드를 비운 뒤** 부른다. 성공 콜백 안에서 씬이 재로드되는 등
            //    무슨 일이 일어날지 모르는데, 그 안에서 이 필드를 다시 읽으면 지난 회차 값이 보인다.
            Action successAction = _mapTransferSuccessAction;
            ClearMapTransferRoundActions();

            if (successAction == null)
            {
                // [개발] 정상 흐름에서는 올 수 없다 — 두 진입점 모두 성공 콜백을 반드시 넘긴다.
                //   🔴 여기서 LoadGameScene() 으로 넘어가지 **않는다.** 누가 시작한 회차인지 모르는
                //      채로 씬을 넘기면, 재경기였을 경우 StartRematch() 의 정리 절차를 건너뛴
                //      전투 씬이 열린다(지난 판의 유닛·건물이 남는다).
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "맵 전송은 성공했는데 이번 회차의 성공 처리 콜백이 없다 — 아무것도 하지 않는다");
                return;
            }

            successAction();
        }

        /// <summary>
        /// [Host] 맵 전송이 실패했다 → <b>씬을 넘기지 않고</b> 로비를 유지한다.
        /// </summary>
        /// <param name="code">전송 쪽이 판정한 내부 error code</param>
        private void HandleMapTransferFailed(MapTransferErrorCode code)
        {
            // 🔴 운영 축 결말 로그(MapTransferFailed / MapHashMismatch / MapClientVerificationFailed)는
            //    NetworkMapTransfer 가 이미 정확히 한 줄 남겼다. 여기서 같은 사건을 운영으로 또
            //    남기면 한 판이 두 번 세어진다(LogRules 1.14 금지 9). 그래서 개발 축으로만 남긴다.
            //    다만 **게이트가 막았다는 사실 자체**는 반드시 기록한다 — 실기에서 "전송이 잘못됐나 /
            //    게이트가 잘못됐나 / 투영이 잘못됐나"를 로그만 보고 가려내야 하기 때문이다.
            GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                             "맵 전송 실패 — 씬 전환 게이트가 전투 씬 전환을 막았다(로비 유지)",
                             $"ErrorCode={code}");

            // 🔴 [2026-10-12] 구독을 풀기 전에 전송 객체 참조를 지역 변수에 잡아 둔다.
            //    아래 정리가 _activeMapTransfer 를 null 로 만들기 때문이다. 실패 게이트가 접속한 쪽에
            //    실패 통보를 보내려면 이 객체가 필요한데, 정리 뒤에 필드를 읽으면 항상 null 이라
            //    통보가 조용히 생략된다(맵 준비 자체가 실패한 경로 — 게이트 직접 호출 — 는 정리를
            //    거치지 않아 필드가 남아 있어, 두 경로가 서로 다르게 동작한다는 점이 함정이다).
            NetworkMapTransfer failedTransfer = _activeMapTransfer;

            CleanupMapTransferSubscription();

            // 🔴 code 를 그대로 함께 넘긴다 — 규칙 18 의 문구 분기(연결 끊김인가 아닌가)가
            //    결과 화면에서 이 값으로 갈린다. 사유 문자열은 종전 그대로 로그·진단용이다.
            FailMapTransferGate("MapTransferFailed:" + code, code, failedTransfer);
        }

        /// <summary>
        /// 게이트가 막았음을 바깥에 알린다. <b>이번 회차를 시작한 쪽</b>이 받는다.
        ///   · 최초 경기 → 접속한 쪽에 실패 통보를 보낸 뒤 <see cref="OnMapTransferFailed"/> 이벤트(로비 UI 가 구독)
        ///   · 재경기   → <see cref="BeginRematchMapTransfer"/> 에 넘어온 실패 콜백(결과 화면)
        ///
        /// 🔴 <b>이 함수를 거치지 않는 실패 경로를 만들면 안 된다.</b> 아무에게도 알리지 않고
        ///    돌아가면 로비가 "게임에 접속하는 중..." 로딩 화면인 채 영영 멈추고,
        ///    재경기라면 결과 화면의 두 버튼이 잠긴 채 영영 돌아오지 않는다.
        /// </summary>
        /// <param name="reason">진단용 사유 문자열(플레이어에게 보이는 문구가 아니다)</param>
        /// <param name="code">
        /// 전송 계층이 판정한 내부 error code. 🔴 규칙 18 의 <b>문구 분기</b>에 쓰인다
        /// (연결 끊김이면 결과 화면이 「상대가 나갔다」는 뜻의 문구를 쓴다).
        /// ⚠️ 기본값 <c>None</c> 은 <b>「전송 계층이 판정한 사유가 없다」</b>는 뜻이다 —
        ///    전송이 시작조차 못 한 실패(서버가 아님 · 프리팹 누락 · 중복 요청)가 그렇다.
        ///    성공을 뜻하는 것이 아니다.
        /// </param>
        /// <param name="failedTransfer">
        /// [2026-10-12] 이번 회차에 스폰한 전송 객체. <b>최초 경기 회차의 실패를 접속한 쪽에 알리는 데만</b> 쓴다.
        /// 스폰 전에 실패한 경우(서버가 아님 · 프리팹 누락 · 컴포넌트 누락)에는 보낼 객체가 없어 null 이다.
        /// 🔴 <b>필드(<c>_activeMapTransfer</c>)를 대신 읽지 않고 호출부가 직접 넘기게 한 이유</b>:
        /// 필드는 어떤 경로에서는 이미 비워져 있고(전송 객체가 알려 온 실패) 어떤 경로에서는 지난 회차 값이
        /// 남아 있을 수 있어(스폰 전 실패), 읽는 시점에 따라 값이 달라진다. 인자로 받으면 그 변동이 없다.
        /// </param>
        private void FailMapTransferGate(string reason, MapTransferErrorCode code = MapTransferErrorCode.None,
                                         NetworkMapTransfer failedTransfer = null)
        {
            // 🔴 한 회차에 한 번만 알린다. 같은 회차의 실패 경로가 두 번 겹칠 수 있기 때문이다.
            //    (예: BeginHostMapTransfer 안에서 이미 실패 통보가 나간 뒤 그 함수가 false 를
            //     돌려주어 호출부가 한 번 더 알리려 하는 경우.)
            if (_mapTransferGateSettled) return;
            _mapTransferGateSettled = true;

            _mapTransferInProgress = false;

            // 위 성공 자리와 같은 이유로 **먼저 꺼내 두고 비운 뒤** 부른다.
            Action<string, MapTransferErrorCode> failureAction = _mapTransferFailureAction;
            ClearMapTransferRoundActions();

            if (failureAction != null)
            {
                // 재경기 회차 — 결과 화면 쪽으로만 알린다. 🔴 로비 UI 이벤트는 발행하지 않는다.
                failureAction(reason, code);
                return;
            }

            if (_randomPreparation != null && !_randomPreparation.SceneStarted)
            {
                FailRandomMatchPreparation(_randomPreparation, "MapPreparationFailed", failedTransfer);
                return;
            }

            // ⚠️ 최초 경기 회차의 로비 UI 이벤트는 사유 문자열 하나만 나른다.
            //    규칙 18 의 문구 분기는 **결과 화면(재경기)** 규정이라 로비 쪽에 적용되지 않으므로,
            //    이 이벤트의 시그니처는 일부러 건드리지 않았다.

            // 최초 경기 회차 — 두 가지를 이 순서로 한다. 🔴 순서가 곧 사양이다(2026-10-12).
            //   ① 접속한 쪽에 실패 통보(ClientRpc)를 먼저 보낸다.
            //   ② 호스트 자신의 처리(로딩 끄기 · 방 나가기 · 알림 모달)는 그 다음 프레임에 한다.
            //
            // [초급자용 설명] 왜 이 순서인가
            //   ②에서 호스트는 연결을 끊고 방을 나간다. 연결을 먼저 끊으면 ①이 나갈 자리가 사라져
            //   접속한 쪽에는 이유 없이 끊긴 화면만 남는다(전송 계층 타임아웃을 30초에서 60초로 올린 이유와
            //   같은 걱정이다 — TechnicalDesignDocument.md 의 연결 타임아웃 절).
            //
            // 🔴 왜 ②를 한 프레임 미루는가 — 아래 이유들은 코드를 읽어서 낸 판단이다.
            //   · ①과 연결 종료를 같은 프레임에 두면 메시지가 실제로 나가는지가 NGO 내부 동작에
            //     달린다. 패키지 소스가 저장소에 없어 확인할 수 없다. 프레임을 갈라 그 의존을 없앴다.
            //   · 이 게이트는 NGO 메시지 처리 안(전송 객체의 ServerRpc · 연결 끊김 콜백)에서 불릴 수 있다.
            //     그 안에서 연결 종료를 직접 부르면 안 된다는 것이 이 프로젝트의 기존 관례다
            //     (BackToLobby 주석 · NetworkGameEndController 의 연결 종료 위임).
            // ⚠️ 미룬다고 ①이 도착한다는 보장은 없다. 도착하지 않아도 접속한 쪽은 연결 끊김으로 같은
            //   결론에 닿는다(BattleViewModel). 호스트가 앱이 죽은 경우도 마찬가지다.
            NotifyClientsOfFirstRoundFailure(failedTransfer);
            StartCoroutine(RaiseMapTransferFailedAfterOneFrame(reason));
        }

        /// <summary>
        /// [Host] 최초 경기의 맵 준비 실패를 접속한 쪽에 알린다(2026-10-12).
        ///
        /// 전송 객체가 없으면(스폰 전 실패) 보낼 수단이 없어 생략한다. 그 경우 접속한 쪽은 호스트가 곧바로
        /// 방을 나가면서 생기는 연결 끊김으로 같은 결론에 닿는다.
        /// 🔴 이 메서드는 <b>최초 경기 회차에서만</b> 불린다 — 실패 게이트가 재경기 회차(실패 콜백이 있는 경우)를
        /// 이미 위에서 돌려보낸 뒤라서 재경기에는 이 길이 열리지 않는다.
        /// </summary>
        /// <param name="failedTransfer">통보를 보낼 전송 객체. 스폰 전 실패면 null.</param>
        private void NotifyClientsOfFirstRoundFailure(NetworkMapTransfer failedTransfer)
        {
            if (failedTransfer == null)
            {
                // 축 A = Warn(통보만 생략되고 접속한 쪽은 연결 끊김으로 안다) · 축 B = 개발(설정 오류에서만 생긴다).
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "접속한 쪽에 맵 준비 실패 통보를 보내지 않았다 — 보낼 전송 객체가 없다(스폰 전 실패)",
                                 "Role=Host");
                return;
            }

            failedTransfer.NotifyClientsOfMapPreparationFailure();
        }

        /// <summary>
        /// 한 프레임 기다린 뒤 최초 경기 실패 이벤트를 발행한다(실패 게이트가 시작한다).
        /// 왜 기다리는지는 실패 게이트 본문의 순서 주석을 본다.
        /// </summary>
        /// <param name="reason">진단용 사유 문자열.</param>
        private IEnumerator RaiseMapTransferFailedAfterOneFrame(string reason)
        {
            yield return null;
            OnMapTransferFailed?.Invoke(reason);
        }

        /// <summary>
        /// [접속한 쪽] 호스트의 맵 준비 실패 통보가 도착했다고 알린다(2026-10-12).
        /// 호출처는 <c>NetworkMapTransfer</c> 의 실패 통보 ClientRpc 수신부다.
        ///
        /// 🔴 이벤트(<see cref="OnMapFailureNoticeReceived"/>)를 <b>지연 없이 곧바로</b> 발행한다(2026-10-13).
        ///
        /// [초급자용 설명] 같은 클래스의 호스트 쪽 실패 게이트(<c>FailMapTransferGate</c>)는 한 프레임을 미루지만,
        /// 그것은 이 메서드와 <b>목적이 다른 지연</b>이다. 호스트 쪽 지연은 「통보를 보내는 것」과 「연결을 끊는 것」을
        /// 같은 프레임에 두지 않으려는 것이고, 그래서 <b>보내는 쪽</b>에서는 지연이 필요하다(없애면 통보가 안 나갈 수 있다).
        /// 이 메서드는 <b>받는 쪽</b>이다.
        ///
        /// 왜 받는 쪽에는 지연이 필요 없는가
        ///   · 이 메서드는 이미 통보 ClientRpc 가 도착해 실행되는 콜백 안에서 불린다. 더 기다린다고 얻는 것이 없다.
        ///   · 구독자(BattleViewModel)가 하는 일은 화면 처리뿐이다 — 로딩 끄기 · 방 나가기 · 알림 모달.
        ///     여기에는 「통보가 나갈 자리를 남겨 두기 위해 기다려야 하는」 사정이 없다(그 사정은 보내는 쪽의 것이다).
        ///   · 방 나가기는 <c>DisconnectAsync</c> 를 결과를 기다리지 않고 부르는 기존 처리다
        ///     (<c>BattleViewModel.CancelHosting</c>). ⚠️ 다만 그 안의 NetworkManager 종료는 첫 await 이전이라
        ///     <b>호출한 그 자리에서 곧바로</b> 실행되고, 뒤로 미뤄지는 것은 로비 퇴장(await 이후)뿐이다.
        ///     같은 방 나가기를 이미 NGO 연결 끊김 콜백(<see cref="OnServerDisconnected"/> 경로) 안에서도 부르고 있다.
        ///   · ⚠️ <b>확인하지 못한 것</b>: 「RPC 콜백 안에서 곧바로 연결을 종료해도 NGO 가 안전한가」는 NGO 내부 동작이라
        ///     패키지 소스가 저장소에 없어 확인하지 못했다. 이 변경은 그 안전성을 새로 증명한 것이 아니다.
        ///     (종전의 한 프레임 지연은 바로 이 걱정에서 넣었던 것이다.)
        ///
        /// 실기 근거(2026-10-13): 통보가 도착하는 것은 확인됐으나(로그의 「맵 준비 실패 통보 수신」), 한 프레임 뒤 발행이라
        /// 약 13ms 뒤의 연결 끊김이 먼저 처리했다(안내 진입 로그의 Origin 이 ConnectionLost). 그래서 지연을 없앴다.
        /// 로그 원본은 <c>_Logs/_editor/2026-10-13/</c> 와 <c>_Logs/2026-10-13/10_59_logcat/</c> 에 있다.
        /// </summary>
        public void NotifyMapFailureFromHost()
        {
            if (_randomPreparation != null && !_randomPreparation.SceneStarted)
            {
                FailRandomMatchPreparation(_randomPreparation, "PeerPreparationFailed");
                return;
            }
            OnMapFailureNoticeReceived?.Invoke();
        }

        /// <summary>
        /// 이번 회차의 결말 콜백 두 개를 비운다. 회차가 결말을 맺었거나(성공·실패)
        /// 세션이 끝났을 때(로비 복귀·연결 종료) 부른다.
        ///
        /// 🔴 <b>비우지 않으면 지난 회차의 콜백이 다음 회차에 그대로 살아 있다.</b>
        ///    예를 들어 재경기 실패 콜백이 남아 있는 채로 다음 판이 시작되면,
        ///    로비에서 실패했을 때 이미 사라진 결과 화면을 복원하려 든다.
        /// </summary>
        private void ClearMapTransferRoundActions()
        {
            _mapTransferSuccessAction = null;
            _mapTransferFailureAction = null;
        }

        /// <summary>
        /// 전송 객체 구독을 푼다. 씬 전환·객체 파괴와 무관하게 반드시 짝을 맞춘다.
        /// </summary>
        private void CleanupMapTransferSubscription()
        {
            if (_activeMapTransfer == null) return;

            _activeMapTransfer.OnHostTransferSucceeded -= HandleMapTransferSucceeded;
            _activeMapTransfer.OnHostTransferFailed -= HandleMapTransferFailed;
            _activeMapTransfer = null;
        }

        // 🔴 2026-09-14 제거: 여기에 private bool ReadMapTestModeEnabled() 가 있었다.
        //    로비 씬에는 GameBootstrapper 가 없어 Inspector 주입 GameConfig 참조가 없으므로
        //    Resources.Load<GameConfig>("Config/GameConfig") 로 같은 에셋을 직접 읽어
        //    맵 테스트 모드 표식을 얻던 함수이고, 유일한 호출부는 BeginHostMapTransfer 였다.
        //    「맵 테스트 모드」가 규칙에서 삭제돼(GameSystemRules_RandomMap.md 규칙 3 아래
        //    2026-09-14 개정 블록) 읽을 설정 자체가 없어졌다.
        //
        //    ✅ 덤: 이 함수가 사라지면서 이 파일의 Resources.Load 직접 호출도 함께 사라졌다.
        //       (「의존성 조합은 GameBootstrapper 한 곳」 제약과의 마찰 2건 중 1건이 해소된 것이며,
        //        나머지 1건 — NetworkMapTransfer.BeginHostMapTransfer 가 MapPreparationUseCase 를
        //        스스로 조립하는 것 — 은 이번 작업으로 달라지지 않았다.)

        /// <summary>
        /// 서버에서 Game 씬을 로드. NGO SceneManager가 모든 클라이언트에 자동 동기화.
        ///
        /// ⚠️ <b>이 메서드를 바깥에서 직접 부르지 말 것</b>(무작위 맵 3단계 I).
        ///    맵이 준비되지 않은 채 씬이 넘어가면 규칙 16 이 깨진다.
        ///    바깥의 진입점은 <see cref="BeginMapTransferAndLoadGameScene"/> 하나다.
        /// </summary>
        public void LoadGameScene()
        {
            var preparation = _randomPreparation;
            if (preparation != null && !IsPreparationActive(preparation)) return;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                // 요청만 무시하고 게임은 계속되므로 Warn.
                // 다만 정상 흐름에서는 발생할 수 없는 불변식 위반이고 통지 경로가 없다 → 운영.
                GameLog.Ops.Warn(LogEvent.SceneLoadRequestedByNonServer, "Network", nameof(NetworkGameManager),
                                 "서버가 아닌 쪽에서 Game 씬 로드를 요청했다 — 무시한다",
                                 $"HasSingleton={NetworkManager.Singleton != null}");
                return;
            }

            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Game 씬 로드 시작");
            // 요청만 성공으로 간주하던 기존 코드는 실패 반환에서도 준비 시계를 끝낼 수 있었다.
            // NetworkManager.Singleton.SceneManager.LoadScene("Game", LoadSceneMode.Single);
            var status = NetworkManager.Singleton.SceneManager.LoadScene("Game", LoadSceneMode.Single);
            if (preparation == null)
            {
                // [2026-12-23] 커스텀 게임에는 준비 시계가 없다. 씬 전환이 시작됐다면 「시작 전」 감시만 켠다.
                if (status == SceneEventProgressStatus.Started) BeginMatchStartWait("Custom");
                return;
            }
            if (status == SceneEventProgressStatus.Started) CompletePreparationForSceneStart(preparation);
            else FailRandomMatchPreparation(preparation, "SceneLoadRejected");
        }

        // ====================================================================
        // NetworkManager 헬퍼
        // ====================================================================

        /// <summary>
        /// NGO Client 접속 콜백. HOST 전용.
        /// Host 자신(LocalClientId)을 제외한 실제 Client 접속 시 OnClientConnected 발행.
        ///
        /// 또한 2명(또는 그 이상) 접속이 완료되었으면 OnAllPlayersReady 이벤트도 발행하여
        /// LobbyUI가 NetworkManager에 직접 의존하지 않고 로비 숨김 처리를 할 수 있도록 한다.
        /// </summary>
        private void HandleClientConnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;
            if (clientId == NetworkManager.Singleton.LocalClientId) return;
            if (_randomPreparation != null && !IsPreparationActive(_randomPreparation)) return;

            GameLog.Dev.Info("Network", nameof(NetworkGameManager),
                             "Client 접속 감지 — OnClientConnected 발행", $"ClientId={clientId}");
            OnClientConnected?.Invoke();

            // 전체 접속 수가 2명 이상이면 OnAllPlayersReady 발행
            // (LobbyUI가 NetworkManager.OnClientConnectedCallback을 직접 구독하지 않도록 책임을 분리)
            int connectedCount = NetworkManager.Singleton.ConnectedClientsList.Count;
            if (connectedCount >= 2)
            {
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "OnAllPlayersReady 발행",
                                 $"ConnectedCount={connectedCount}");
                OnAllPlayersReady?.Invoke(connectedCount);
            }
        }

        /// <summary>
        /// NetworkManager.StartHost() 호출.
        /// NetworkManager.Singleton 이 없으면 에러 반환.
        /// </summary>
        private bool StartNetworkHost()
        {
            if (NetworkManager.Singleton == null)
            {
                // 불변식 위반 — "GameBootstrapper 가 유일한 조합 루트"라는 전제가 깨진 상태다.
                GameLog.Ops.Error(LogEvent.NetworkManagerSingletonMissing, "Network", nameof(NetworkGameManager),
                                  "NetworkManager.Singleton 이 null 이라 Host 를 시작할 수 없다",
                                  "Role=Host");
                return false;
            }

            ConfigureProtocolVersionApproval();
            bool result = NetworkManager.Singleton.StartHost();

            // 중괄호를 명시한다 — 원래 없었는데, 본문이 한 줄일 때 이후 편집에서
            // 문장을 덧붙이면 조건 밖으로 새기 쉽다(동작은 동일하다).
            // 성공 쪽은 개발, 실패 쪽은 운영으로 판정이 갈리므로 조건을 뒤집을 이유가 없다.
            // 릴리스에서는 Dev 호출이 [Conditional] 로 제거돼 if (result) { } 가 되지만
            // 문법·동작 모두 문제없다.
            if (result)
            {
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "NetworkManager.StartHost() 성공");
            }
            else
            {
                // 호스트 시작이 거부되면 게임을 만들 수 없다 — 복구 경로가 없다.
                GameLog.Ops.Error(LogEvent.NetworkSessionStartFailed, "Network", nameof(NetworkGameManager),
                                  "NetworkManager.StartHost() 가 false 를 반환했다", "Role=Host");
            }

            return result;
        }

        /// <summary>
        /// NetworkManager.StartClient() 호출.
        /// NetworkManager.Singleton 이 없으면 에러 반환.
        /// </summary>
        private bool StartNetworkClient()
        {
            if (NetworkManager.Singleton == null)
            {
                // StartNetworkHost 와 같은 사건 유형이므로 같은 키를 쓴다.
                // 키가 갈리면 "조합 루트가 깨진 횟수"라는 지표가 둘로 쪼개진다.
                GameLog.Ops.Error(LogEvent.NetworkManagerSingletonMissing, "Network", nameof(NetworkGameManager),
                                  "NetworkManager.Singleton 이 null 이라 Client 를 시작할 수 없다",
                                  "Role=Client");
                return false;
            }

            ConfigureProtocolVersionApproval();
            bool result = NetworkManager.Singleton.StartClient();

            // 중괄호를 명시한다 — 위 StartNetworkHost 와 같은 이유다.
            if (result)
            {
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "NetworkManager.StartClient() 성공");
                // [2026-12-23] Host 가 Game 씬을 열기 시작한 순간을 알기 위해 듣는다(먼저 떼고 붙여 항상 하나만 남긴다).
                NetworkSceneManager sceneManager = NetworkManager.Singleton.SceneManager;
                if (sceneManager != null)
                {
                    sceneManager.OnSceneEvent -= OnCustomClientGameSceneEvent;
                    sceneManager.OnSceneEvent += OnCustomClientGameSceneEvent;
                }
                else
                {
                    GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                     DisconnectDiag.MessagePrefix + " PreStartWatchUnavailable",
                                     DisconnectDiag.Keys("PreStartWatchUnavailable", "Reason=NoSceneManager"));
                }
            }
            else
            {
                GameLog.Ops.Error(LogEvent.NetworkSessionStartFailed, "Network", nameof(NetworkGameManager),
                                  "NetworkManager.StartClient() 가 false 를 반환했다", "Role=Client");
            }

            return result;
        }

        /// <summary>
        /// [2026-12-17 1-5] NGO 연결 승인으로 프로토콜 버전을 대조할 준비를 한다(Host·Client 공통, 시작 직전).
        /// <para>
        /// [초급자용] 참가하는 쪽은 ConnectionData 에 자기 프로토콜 버전을 실어 보내고, Host 는
        /// ApproveConnectionByProtocolVersion 에서 그 값을 확인해 다르면 연결을 거절한다.
        /// Host 본인도 승인 콜백을 거치므로(자기 ConnectionData 가 payload 로 들어온다) 양쪽 모두 같은 설정을 한다.
        /// </para>
        /// </summary>
        private void ConfigureProtocolVersionApproval()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || manager.NetworkConfig == null) return;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.ConnectionData = GameProtocolVersion.CreateConnectionPayload();
            manager.ConnectionApprovalCallback = ApproveConnectionByProtocolVersion;
        }

        /// <summary>
        /// [2026-12-17 1-5] 연결 승인 콜백 — 참가자 프로토콜 버전이 내 버전과 같을 때만 승인한다.
        /// 구버전 참가자는 payload 가 없거나 형식이 달라 거절된다. 거절 사유는 상대에게 전달된다.
        /// </summary>
        /// <param name="request">연결 요청(ClientNetworkId · Payload).</param>
        /// <param name="response">승인 응답(여기에 결과를 적는다).</param>
        private void ApproveConnectionByProtocolVersion(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            bool parsed = GameProtocolVersion.TryParseConnectionPayload(request.Payload, out int peerVersion);
            bool compatible = parsed && GameProtocolVersion.IsCompatible(peerVersion);

            response.Approved = compatible;
            // PlayerPrefab 이 없는 현재 구성에서는 종전 기본 동작(플레이어 오브젝트 없음)을 그대로 유지한다.
            response.CreatePlayerObject = compatible
                && NetworkManager.Singleton != null
                && NetworkManager.Singleton.NetworkConfig != null
                && NetworkManager.Singleton.NetworkConfig.PlayerPrefab != null;
            response.Pending = false;

            if (!compatible)
            {
                response.Reason = ProtocolMismatchMessage;
                GameLog.Dev.Warn("Network", nameof(NetworkGameManager),
                                 "프로토콜 버전 불일치 — 연결 거절",
                                 $"ClientId={request.ClientNetworkId}, " +
                                 $"PeerProtocolVersion={(parsed ? peerVersion.ToString() : "-")}, " +
                                 $"LocalProtocolVersion={GameProtocolVersion.Current}");
            }
        }

        /// <summary>
        /// NetworkManager 를 안전하게 종료.
        /// </summary>
        private void ShutdownNetworkManager()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "NetworkManager Shutdown 완료");
            }
        }

        // ====================================================================
        // 로비 복귀
        // ====================================================================

        /// <summary>
        /// 게임 종료 후 로비로 안전하게 복귀.
        /// NetworkGameEndController에서 호출. NGO 구독 해제 → Shutdown → 씬 전환.
        /// NetworkBehaviour 내부에서 Shutdown() 직접 호출 시 Despawn 타이밍 문제가 있으므로
        /// DontDestroyOnLoad인 이 매니저에 위임하여 안전하게 처리.
        /// </summary>
        /// <param name="lobbySceneName">전환할 로비 씬 이름.</param>
        public void BackToLobby(string lobbySceneName = "Lobby")
        {
            EndMatchStartWait(); // [2026-12-23] 스스로 나간다 — 아래 연결 종료를 상대 이탈로 보지 않는다.

            // 1. OnClientConnectedCallback 구독 해제
            //    (HandleClientConnected가 BeginMapTransferAndLoadGameScene 을 재트리거하는 것을 막는다)
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            }

            // 1-0. [2026-11-26 U-16 구독 누적 수정] 끊김 처리기도 여기서 뗀다 — 다음 방에 들어갈 때 다시 붙는다.
            //      🔴 4번 ShutdownNetworkManager() **앞**에서 뗀다: 내가 스스로 연결을 내릴 때 NGO 가 보내는 끊김 콜백이
            //         「서버 연결 끊김 감지」(ServerLostRaised)로 잘못 찍히지 않게 하기 위함이다(의도적인 퇴장이다).
            //      ⚠️ 연결 판정으로 이미 연결이 내려간 뒤에 이 메서드가 불려도 안전하다(떼기만 한다).
            DetachDisconnectHandler(NetworkManager.Singleton, "BackToLobby");

            // 1-A. 무작위 맵 3단계 I: 맵 준비 상태와 확정 맵을 함께 비운다.
            //      규칙 14 *"로비 복귀 또는 연결 종료 시 폐기"* — 남겨 두면 다음 판에서
            //      지난 판 맵이 조용히 재사용될 여지가 생긴다.
            CleanupMapTransferSubscription();
            _mapTransferInProgress = false;
            // [재경기 맵 A] 회차 결말 콜백도 같은 자리에서 비운다 — 세션이 끝났는데 콜백이
            //   남아 있으면 이미 사라진 화면을 되살리려 드는 코드가 다음 판에서 불린다.
            ClearMapTransferRoundActions();
            MapHandoff.Clear();

            // 2. Heartbeat 중지
            StopHeartbeat();

            // 3. Lobby 퇴장 (fire-and-forget)
            _ = _lobbyManager?.LeaveLobbyAsync();

            // 3-A. [규칙 17 · 정상 퇴장 통보] "나는 지금 결과 화면에서 나간다" 를 상대에게 알린다.
            //
            //      🔴 왜 하필 이 자리(3번과 4번 사이)인가 — 순서가 곧 동작이다.
            //        바로 아래 4번 ShutdownNetworkManager() 는 NGO 연결 자체를 내린다.
            //        연결이 내려간 뒤에는 RPC 를 실어 보낼 통로가 사라져서, 통보를 4번 뒤에 두면
            //        "Rpc methods can only be invoked after starting the NetworkManager!" 로 터지거나
            //        조용히 버려진다. 즉 통보는 절대 상대에게 닿지 못하고, 상대 화면에서는
            //        정상 퇴장이 「무반응 이탈」처럼 보여 한참을 기다리게 된다(규칙 17 의 두 갈래).
            //        그래서 이 호출은 연결이 아직 살아 있는 지금 자리여야 한다.
            //
            //      왜 1~2번보다 앞으로 당기지는 않는가: 1~2번은 로컬 정리(콜백 구독 해제 · Heartbeat 정지)라
            //        통보와 순서를 다툴 이유가 없고, 3번 Lobby 퇴장은 UGS Lobby 서비스 쪽 작업이라
            //        NGO 연결과 무관하다(fire-and-forget). 통보는 「나가기 직전」에 보내는 것이 의미상 맞다.
            //
            //      ⚠️ 미확인: RPC 송신과 4번 Shutdown 이 같은 프레임에 일어난다. 메시지가 실제로
            //        나가기 전에 연결이 내려가면 상대는 통보를 못 받는다. 이것은 코드만으로는 판별할 수
            //        없고 실기(2인 구성)에서 "정상 퇴장이 즉시 반영되는가" 로 확인해야 한다.
            NotifyOpponentOfNormalLeave();

            // 4. NGO 연결 해제
            ShutdownNetworkManager();

            // 5. 씬 전환 — SceneLoader(Presentation)를 직접 참조하지 않고
            //    GameEvents(Application)를 경유해 GameEndUI(Presentation)가 처리하도록 한다(UI 규칙 L-4).
            //    [2026-12-23] 경기 시작 전에는 GameEndUI 가 아직 구독하지 않아 GameBootstrapper 가 대신 처리한다.
            GameEvents.OnNetworkBackToLobby.OnNext(lobbySceneName);
        }

        /// <summary>
        /// [규칙 17 · 정상 퇴장] 결과 화면에서 스스로 나가기 직전에 상대에게 퇴장을 통보한다.
        ///
        /// <b>왜 이 클래스가 직접 RPC 를 보내지 않는가</b>: 통보는 NGO 의 RPC 로 나가야 하는데
        /// RPC 는 <c>NetworkBehaviour</c> 에서만 선언·호출할 수 있다. 이 매니저는 일반
        /// MonoBehaviour 라서, 같은 Infrastructure 레이어의 <c>NetworkGameEndController</c>
        /// (NetworkBehaviour)에게 송신을 맡긴다.
        ///
        /// <b>컨트롤러를 왜 그때그때 찾는가</b>: 이 매니저는 DontDestroyOnLoad 로 씬을 건너 살아남고,
        /// 컨트롤러는 Game 씬에 놓인 씬 오브젝트다. 서로 다른 씬에 있으므로 Inspector 로 미리
        /// 연결해 둘 수 없다. 반대 방향(NetworkGameEndController → 이 매니저)도 같은 이유로
        /// <c>FindFirstObjectByType</c> 탐색을 쓴다(NetworkGameEndController.OnNetworkSpawn).
        /// 로비 복귀는 한 판에 한 번뿐인 경로라 매 프레임 도는 탐색이 아니다.
        ///
        /// 🔴 싱글플레이나 로비 단계에는 이 컨트롤러가 아예 없다 — 못 찾는 것이 정상이며,
        ///    그때는 아무 일도 하지 않고 로비 복귀 절차를 그대로 계속한다.
        /// </summary>
        private void NotifyOpponentOfNormalLeave()
        {
            // NGO 가 돌고 있지 않으면(싱글플레이 등) 보낼 곳 자체가 없다.
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;

            var endController = FindFirstObjectByType<NetworkGameEndController>();
            if (endController == null)
            {
                GameLog.Dev.Info("Network", nameof(NetworkGameManager),
                    "정상 퇴장 통보 생략 — NetworkGameEndController 를 찾지 못했다");
                return;
            }

            // 실제 송신(및 스폰 여부 가드)은 컨트롤러 쪽이 담당한다.
            endController.NotifyLeavingResultScreen();
        }

        // ====================================================================
        // Heartbeat 관리
        // ====================================================================

        /// <summary>
        /// Host 전용 Heartbeat 코루틴 시작.
        /// </summary>
        private void StartHeartbeat()
        {
            StopHeartbeat(); // 중복 실행 방지
            _heartbeatCoroutine = StartCoroutine(_lobbyManager.HeartbeatCoroutine());
            // 실제 Heartbeat 전송 실패는 LobbyManager 가 운영 로그로 잡는다(원칙 1).
            GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Heartbeat 코루틴 시작");
        }

        /// <summary>
        /// 실행 중인 Heartbeat 코루틴 정지.
        /// </summary>
        private void StopHeartbeat()
        {
            if (_heartbeatCoroutine != null)
            {
                StopCoroutine(_heartbeatCoroutine);
                _heartbeatCoroutine = null;
                GameLog.Dev.Info("Network", nameof(NetworkGameManager), "Heartbeat 코루틴 정지");
            }
        }
    }
}
