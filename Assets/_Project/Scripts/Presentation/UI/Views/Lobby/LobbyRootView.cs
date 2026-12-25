// ============================================================================
// LobbyRootView.cs
// 로비 씬의 루트 View. ViewModel 생성 및 하위 View에 주입.
//
// 역할:
//   - Start()에서 LobbyViewModel + BattleViewModel 생성
//   - 하위 View(TabBarView, BattleRootView)에 ViewModel 바인딩
//   - OnDestroy()에서 ViewModel Dispose 호출 (메모리 누수 방지)
//
// 씬 계층:
//   LobbyRoot (이 스크립트 부착)
//     ├─ TabBar (TabBarView)
//     └─ ContentArea
//          ├─ BattlePanel (BattleRootView)
//          ├─ ShopPanel (스크립트 없음 — 안내 텍스트만 올려 둔 빈 탭이다)
//          ├─ ProfilePanel (ProfileView)
//          ├─ SettingPanel (LobbySettingsView)
//          ├─ RankingPanel (RankingView)
//          └─ NicknameChangePopup (닉네임 변경 모달 — 탭 패널이 아니라 ProfileView 가 여는 오버레이)
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using UnityEngine;
using UniRx;
using Hexiege.Application;      // GameLog — 런타임 로그 파사드(로그 줄 형식·카테고리 규정은 LogRules.md 1.4)
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 로비 씬 루트. ViewModel 생성 및 하위 View에 주입하는 진입점.
    /// </summary>
    public class LobbyRootView : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("하위 View")]
        [Tooltip("탭 바 View")]
        [SerializeField] private TabBarView _tabBarView;

        [Tooltip("전투 탭 루트 View")]
        [SerializeField] private BattleRootView _battleRootView;

        [SerializeField] private ProfileView _profileView;

        [SerializeField] private RankingView _rankingView;

        [Tooltip("이 로비의 종족 미리보기 전용 카메라. 메인 카메라는 연결하지 않는다.")]
        [SerializeField] private Camera _characterPreviewCamera;

        [Header("탭 패널")]
        [Tooltip("전투 탭 패널 (BattleRootView 부착 오브젝트)")]
        [SerializeField] private GameObject _battlePanel;

        [Tooltip("상점 탭 패널")]
        [SerializeField] private GameObject _shopPanel;

        [Tooltip("프로필 탭 패널")]
        [SerializeField] private GameObject _profilePanel;

        [Tooltip("설정 탭 패널 (LobbySettingsView 부착 오브젝트)")]
        [SerializeField] private GameObject _settingPanel;

        [Tooltip("랭킹 탭 패널")]
        [SerializeField] private GameObject _rankingPanel;

        [Header("의존성")]
        [Tooltip("NetworkGameManager (DontDestroyOnLoad). 비워두면 자동 탐색.")]
        [SerializeField] private NetworkGameManager _networkGameManager;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        private LobbyViewModel _lobbyViewModel;
        private BattleViewModel _battleViewModel;
        private LobbyLoginGate _loginGate; // 로그인하지 못한 로비의 메뉴 잠금 담당(실행 중에 붙인다)

        // 각 탭 패널 GameObject에 부착된 CanvasGroup 캐시.
        // 공통 UI 규칙 Rule 5: SetActive(false) 대신 CanvasGroup으로 표시/숨김을 처리해
        // LayoutGroup 안에서 공간이 사라져 레이아웃이 깨지는 현상을 방지한다.
        private CanvasGroup _battlePanelGroup;
        private CanvasGroup _shopPanelGroup;
        private CanvasGroup _profilePanelGroup;
        private CanvasGroup _settingPanelGroup;
        private CanvasGroup _rankingPanelGroup;

        private bool _previewGateReady;
        private bool _previewOriginallyEnabled;
        private bool _previewBoundToTabs;
        private bool _previewBattleSelected = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private const int PreviewTraceLimit = 64;
        private bool _previewTraceSubscribed, _previewTraceReported, _previewVisibleForTrace;
        private bool _previewAwaitingRender;
        private int _previewEnableFrame, _previewTraceLines, _previewRendered, _previewHiddenRendered;
#endif

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        private void Awake()
        {
            // 각 패널에 에디터에서 미리 부착된 CanvasGroup을 가져온다.
            // 로비 씬의 탭 패널 5개에는 CanvasGroup 이 이미 전부 부착돼 있다.
            // 없으면 여기서 null 이 되고 그 패널은 표시/숨김이 아예 동작하지 않으므로,
            // 패널을 새로 만들면 CanvasGroup 부착을 잊지 말 것(부착을 대신해 주는 전용 스크립트는 없다).
            _battlePanelGroup  = _battlePanel?.GetComponent<CanvasGroup>();
            _shopPanelGroup    = _shopPanel?.GetComponent<CanvasGroup>();
            _profilePanelGroup = _profilePanel?.GetComponent<CanvasGroup>();
            _settingPanelGroup = _settingPanel?.GetComponent<CanvasGroup>();
            _rankingPanelGroup = _rankingPanel?.GetComponent<CanvasGroup>();

            // 카메라는 UI와 별도의 씬 루트다. 잘못 연결된 카메라를 숨기지 않도록
            // 전용 RT와 같은 씬의 소유권, 기존 패널 표시 제어가 모두 있을 때만 관리한다.
            _previewGateReady = _characterPreviewCamera != null && _battlePanelGroup != null
                && _characterPreviewCamera.gameObject.scene == gameObject.scene
                && _characterPreviewCamera.targetTexture != null;
            if (_previewGateReady) _previewOriginallyEnabled = _characterPreviewCamera.enabled;
            else ObservePreviewWiringFailure();
        }

        private void OnEnable()
        {
            SubscribePreviewRenderTrace();
            ApplyPreviewCameraVisibility("enable", true);
        }

        private void OnDisable()
        {
            ApplyPreviewCameraVisibility("disable", false);
            UnsubscribePreviewRenderTrace();
        }

        private void Start()
        {
            long measurementTicket = Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.CaptureAttemptTicket();
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.LobbyStartEntered, measurementTicket);
            // NetworkGameManager 자동 탐색 (DontDestroyOnLoad 오브젝트)
            if (_networkGameManager == null)
                _networkGameManager = FindFirstObjectByType<NetworkGameManager>();

            if (_networkGameManager == null)
            {
                // [개발] Warn + 개발 — LobbyUI 와 같은 판정이다.
                //   FindFirstObjectByType 은 네트워크 스폰 여부와 무관하게 씬의 활성 오브젝트를 찾으므로
                //   null = "씬(또는 DontDestroyOnLoad)에 없다" = 설정 오류다(1.3 원칙 3 단서).
                //   같은 사건에는 같은 축 값을 준다 — 계층마다 판정이 흔들리면 지표가 갈라진다.
                GameLog.Dev.Warn("Network", nameof(LobbyRootView),
                                 "NetworkGameManager 를 찾을 수 없다 — 로비 기능을 초기화하지 못한다");
                // 초기 탭 바인딩이 없어도 현재 표시 중인 Battle 패널의 미리보기는 보존한다.
                ApplyPreviewCameraVisibility("manager-missing", isActiveAndEnabled);
                return;
            }

            // UGS 초기화 (Lobby 씬 진입 시 자동)
            // [2026-12-23 Play 게임즈 전용 로그인] 로그인하지 못한 채 들어온 로비에서는 초기화하지 않는다.
            //   로그인 상태 확인 · 메뉴 잠금 · 자동 복구 · 초기화 시점은 LobbyLoginGate 가 맡는다.
            _loginGate = gameObject.AddComponent<LobbyLoginGate>();
            _loginGate.Initialize(_networkGameManager);

            // ViewModel 생성
            _lobbyViewModel = new LobbyViewModel();
            _battleViewModel = new BattleViewModel(_networkGameManager);

            // 하위 View 바인딩
            if (_tabBarView != null)
                _tabBarView.Bind(_lobbyViewModel);

            if (_battleRootView != null)
                _battleRootView.Bind(_battleViewModel);

            // 잠금 상태 연결 — Bind() 가 이전 구독을 모두 지우므로 반드시 Bind 뒤에 부른다.
            if (_tabBarView != null) _tabBarView.SetLoginGate(_loginGate);
            if (_battleRootView != null) _battleRootView.SetLoginGate(_loginGate);

            // 탭 전환 구독 — 탭에 따라 패널 표시/숨김 (CanvasGroup 기반)
            if (_profileView == null && _profilePanel != null)
                _profileView = _profilePanel.GetComponent<ProfileView>();
            if (_rankingView == null && _rankingPanel != null)
                _rankingView = _rankingPanel.GetComponent<RankingView>();

            _lobbyViewModel.CurrentTab
                .Subscribe(tab =>
                {
                    _previewBoundToTabs = true;
                    _previewBattleSelected = tab == LobbyViewModel.LobbyTab.Battle;
                    // 패널을 보여주기 전에 켠다. 다음 정상 SRP 렌더가 RT를 갱신하며,
                    // 수동 Render/추가 렌더나 캐러셀 재시작은 하지 않는다.
                    ApplyPreviewCameraVisibility("tab", isActiveAndEnabled);
                    SetPanelVisible(_battlePanelGroup, tab == LobbyViewModel.LobbyTab.Battle);
                    SetPanelVisible(_shopPanelGroup, tab == LobbyViewModel.LobbyTab.Shop);
                    SetPanelVisible(_profilePanelGroup, tab == LobbyViewModel.LobbyTab.Profile);
                    SetPanelVisible(_settingPanelGroup, tab == LobbyViewModel.LobbyTab.Setting);
                    SetPanelVisible(_rankingPanelGroup, tab == LobbyViewModel.LobbyTab.Ranking);

                    if (tab == LobbyViewModel.LobbyTab.Profile)
                    {
                        _profileView?.OnProfileTabShown();
                    }
                    else if (tab == LobbyViewModel.LobbyTab.Ranking)
                    {
                        _ = _rankingView?.RefreshAsync();
                    }
                })
                .AddTo(this);

            // [로딩 인디케이터 끄기] Lobby 씬이 준비된 시점이다.
            // 게임 포기(멀티)/로비 복귀/연결 끊김 복귀 등으로 다른 씬에서 켜둔
            // 전역 로딩 인디케이터를 여기서 끈다(UI 규칙 L-3).
            // 어디서 켰든 목적지 씬(Lobby)이 준비되면 자동으로 꺼지도록 책임을 일원화한다.
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.LobbyReady();
            // 닉네임 때문에 로그인 씬으로 돌아가는 중이면 끄지 않는다(도착한 로그인 씬이 끈다).
            if (!_loginGate.IsLeavingToLogin) UIManager.Instance?.ShowLoading(false);

            // [2026-12-23] 경기 시작 전에 상대가 나가 돌아온 경우의 안내. 예약은 한 번 읽으면 비워진다.
            //   로딩을 끈 뒤에 띄운다(로딩에 가려지지 않게).
            if (Hexiege.Application.NetworkLinkState.TakeFirstMatchAbortNotice() && !_loginGate.IsLeavingToLogin)
                _battleViewModel.ShowMatchAbortedBeforeStart();
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.LobbyStartCompleted, measurementTicket);
        }

        private void OnDestroy()
        {
            ApplyPreviewCameraVisibility("destroy", false);
            UnsubscribePreviewRenderTrace();
            // 하위 View 구독 해제
            if (_tabBarView != null)
                _tabBarView.Unbind();

            if (_battleRootView != null)
                _battleRootView.Unbind();

            // ViewModel 정리 (이벤트 구독 해제 + CompositeDisposable)
            _battleViewModel?.Dispose();
            _lobbyViewModel?.Dispose();
        }

        // ====================================================================
        // 헬퍼
        // ====================================================================

        private void ApplyPreviewCameraVisibility(string reason, bool ownerActive)
        {
            if (!_previewGateReady || _characterPreviewCamera == null) return;
            // Start가 초기화에 실패하면 ViewModel의 기본값을 추측하지 않고 실제 패널을 따른다.
            // 원래 Inspector에서 꺼 둔 카메라는 이 최적화가 강제로 켜지 않는다.
            bool visible = _previewBoundToTabs ? _previewBattleSelected : _battlePanelGroup.alpha > 0f;
            bool enabled = _previewOriginallyEnabled && ownerActive && visible;
            bool before = _characterPreviewCamera.enabled;
            if (before != enabled) _characterPreviewCamera.enabled = enabled;
            ObservePreviewGate(reason, before, enabled);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ObservePreviewWiringFailure()
        {
            GameLog.Dev.Warn("UI", nameof(LobbyRootView), "[LOBBY-PREVIEW] gate unavailable; existing camera state preserved",
                "schema=lobby-preview-v1, stage=wiring-invalid, action=fail-open");
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void SubscribePreviewRenderTrace()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_previewGateReady || _previewTraceSubscribed) return;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnPreviewCameraRendered;
            _previewTraceSubscribed = true;
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void UnsubscribePreviewRenderTrace()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_previewTraceSubscribed) return;
            UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnPreviewCameraRendered;
            _previewTraceSubscribed = false;
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ObservePreviewGate(string reason, bool before, bool enabled)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool first = !_previewTraceReported;
            _previewVisibleForTrace = enabled;
            if (enabled && (!before || first))
            {
                _previewEnableFrame = Time.frameCount;
                _previewAwaitingRender = true;
            }
            else if (!enabled) _previewAwaitingRender = false;
            if (!first && before == enabled) return;
            _previewTraceReported = true;
            if (_previewTraceLines++ < PreviewTraceLimit)
                GameLog.Dev.Info("UI", nameof(LobbyRootView), "[LOBBY-PREVIEW] gate",
                    $"schema=lobby-preview-v1, stage=gate, reason={reason}, owner={GetInstanceID()}, camera={_characterPreviewCamera.GetInstanceID()}, battle={_previewBattleSelected}, enabledBefore={before}, enabled={enabled}, rendered={_previewRendered}, hiddenRendered={_previewHiddenRendered}, frame={Time.frameCount}");
            _previewRendered = _previewHiddenRendered = 0;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnPreviewCameraRendered(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
        {
            if (camera != _characterPreviewCamera) return;
            if (_previewRendered < int.MaxValue) _previewRendered++;
            if (!_previewVisibleForTrace && _previewHiddenRendered < int.MaxValue) _previewHiddenRendered++;
            if (!_previewAwaitingRender) return;
            _previewAwaitingRender = false;
            if (_previewTraceLines++ < PreviewTraceLimit)
                GameLog.Dev.Info("UI", nameof(LobbyRootView), "[LOBBY-PREVIEW] resumed render",
                    $"schema=lobby-preview-v1, stage=resume-rendered, owner={GetInstanceID()}, camera={camera.GetInstanceID()}, frameDelta={Time.frameCount - _previewEnableFrame}, frame={Time.frameCount}");
        }
#endif

        /// <summary>
        /// 패널 표시/숨김 처리 (CanvasGroup 기반).
        /// 공통 UI 규칙 Rule 5: SetActive 대신 CanvasGroup의 alpha/blocksRaycasts/interactable을 전환한다.
        ///
        ///   - 표시: alpha=1, blocksRaycasts=true, interactable=true
        ///   - 숨김: alpha=0, blocksRaycasts=false, interactable=false
        ///
        /// null 안전.
        /// </summary>
        /// <param name="group">대상 패널의 CanvasGroup.</param>
        /// <param name="visible">true=표시, false=숨김.</param>
        private static void SetPanelVisible(CanvasGroup group, bool visible)
        {
            if (group == null)
                return;

            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }
    }
}
