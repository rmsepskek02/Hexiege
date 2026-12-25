// ============================================================================
// LoginBootstrapper.cs
// Login.unity 씬 전용 Composition Root.
//
// 역할:
//   1. 로그 · 사운드 준비, Play 스토어 업데이트 확인
//   2. PlayGamesLoginUseCase · PlayerProfileUseCase 생성
//   3. 모든 View(LoginSelectView, NicknameSetupView 등)에 의존성 주입
//   4. 자동 로그인 시도 → 결과에 맞는 화면으로 이동
//
// 로그인 흐름 (Play 게임즈 전용, 2026-12-23):
//   - 앱을 켜면 화면 없이(Silent) 로그인한다.
//   - 성공          → Tap to Start → 로비(닉네임이 없으면 닉네임 화면)
//   - 인터넷 없음   → 한 번 로그인한 폰이면 Tap to Start → 제한된 로비(AI 대전 가능), 새 설치면 안내 화면
//   - 그 밖의 실패  → 스플래시를 바로 걷고 로그인 선택 화면(LoginSelectPanel)에 이유와 버튼을 보여준다
//   - 계정을 삭제한 뒤 → 자동 로그인하지 않고 「새로 시작하기」 버튼만 보여준다
//   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
//
// GameBootstrapper 와의 관계:
//   - LoginBootstrapper 는 Login 씬에만 존재. GameBootstrapper 는 **Game 씬에만** 존재한다.
//     (Lobby.unity 에는 부트스트래퍼가 아예 없다 — 2026-08-17 씬 파일 실측 결과 참조 0건.
//      "Lobby 에도 GameBootstrapper 가 있다" 고 적혀 있던 예전 주석은 사실이 아니어서 정정했다.)
//   - 두 Bootstrapper 는 완전히 독립적이며, 서로 참조하지 않는다.
//   - 씬 전환 시점(SceneManager.LoadScene) 에 한쪽이 파괴되고 다른 쪽이 새로 생성된다.
//   - 로그 배선만은 두 곳에서 같은 진입점(LogSessionOwner.EnsureInitialized)을 부른다.
//     서로를 참조하는 것이 아니라, Infrastructure 의 정적 소유자를 각자 부르는 방식이다.
//
// 부착 위치: Login.unity 씬의 [Bootstrap] 빈 GameObject.
//
// Bootstrap 레이어 — 모든 레이어에 접근 가능한 유일한 곳.
// ============================================================================

using System.Threading.Tasks;
using UnityEngine;
using Hexiege.Application;
using Hexiege.Infrastructure;
using Hexiege.Presentation;

namespace Hexiege.Bootstrap
{
    /// <summary>
    /// Login 씬 진입점. 의존성 그래프 구성 + 자동 로그인 분기.
    /// </summary>
    public class LoginBootstrapper : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조 — View 들
        // ====================================================================

        [Header("View 참조")]
        [Tooltip("로그인 씬의 루트 View. 패널 전환 및 Back 스택 관리.")]
        [SerializeField] private LoginRootView _rootView;

        [Tooltip("로그인 방식 선택 View.")]
        [SerializeField] private LoginSelectView _loginSelectView;

        [Tooltip("닉네임 설정 View.")]
        [SerializeField] private NicknameSetupView _nicknameSetupView;

        [Tooltip("네트워크 오류 안내 팝업.")]
        [SerializeField] private NetworkErrorPopup _networkErrorPopup;

        [Header("스플래시 오버레이")]
        [Tooltip("Login 씬 진입 시 표시되는 스플래시 오버레이. " +
                 "초기화 중 '로딩 중...' → 완료 후 'Tap to Start' → 탭 시 페이드아웃을 담당한다.")]
        [SerializeField] private SplashOverlayView _splashOverlay;

        [Header("씬 전환 설정")]
        [Tooltip("로그인 성공 후 이동할 씬 이름. 기본값: Lobby")]
        [SerializeField] private string _nextSceneName = "Lobby";

        [Header("사운드")]
        [Tooltip("AudioManager에 주입할 BGM/SFX 데이터 묶음(SoundConfig 에셋).")]
        [SerializeField] private SoundConfig _soundConfig;

        // ====================================================================
        // 런타임 인스턴스
        // ====================================================================

        // Play 게임즈 로그인과, 폰에 남기는 표시(한 번 로그인함 · 계정 삭제함).
        private PlayGamesLoginUseCase _playGamesLogin;
        private ILoginFlagStore _loginFlags;
        private bool _loginButtonBusy; // 「로그인 다시 시도」를 연달아 눌러도 한 번만 처리하기 위한 표시

        // 프로필/닉네임 UseCase. 닉네임 저장에 사용한다.
        //   구현체(PlayerProfileService, UGS Cloud Save)는 Infrastructure 이지만,
        //   Bootstrap 은 모든 레이어에 접근 가능한 조합 루트이므로 여기서 생성해 주입한다.
        private PlayerProfileUseCase _playerProfileUseCase;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        /// <summary>
        /// Awake 에서 로그 배선을 수행한다.
        ///
        /// 로그 배선(LogSessionOwner.EnsureInitialized)을 맨 앞에 두는 이유:
        ///   이 씬이 게임 실행 후 가장 먼저 뜨는 씬(Build Index 0)이다.
        ///   로그를 여기서 켜야 업데이트 확인부터 자동 로그인까지
        ///   **그 뒤에 일어나는 모든 일**이 파일에 남는다.
        ///   예전에는 이 배선이 Game 씬 전용인 GameBootstrapper 에만 있어서
        ///   로그인·로비 구간 로그가 파일에 한 글자도 남지 않았다.
        /// </summary>
        private void Awake()
        {
            // [로그] sink 등록 + 파일 세션 시작 + 전역 예외 훅 등록.
            //   멱등이므로 이미 켜져 있으면 아무 일도 하지 않는다.
            //   세션을 닫는 일은 여기서 하지 않는다 — 씬을 벗어날 때 닫으면 로비·전투 로그가 끊긴다.
            //   정리는 LogSessionOwner 가 앱/플레이 모드 종료 시 1회 스스로 수행한다.
            LogSessionOwner.EnsureInitialized();
        }

        /// <summary>
        /// Start 에서 업데이트 확인 → 의존성 주입 → 자동 로그인 시도.
        /// Awake 가 아닌 Start 인 이유: 다른 컴포넌트의 Awake 가 먼저 끝나도록 보장.
        /// </summary>
        private async void Start()
        {
            // 1) 스플래시 오버레이에 "로딩 중..." 상태를 가장 먼저 표시한다.
            //    초기화가 끝날 때까지 배경 이미지 + 상태 문구로 진행 상황을 안내한다.
            //    개발 중 오버레이 미연결 상황을 대비해 ?. 로 안전 처리한다.
            _splashOverlay?.SetStatus("로딩 중...");

            // 2) 사운드 시스템 초기화 — 업데이트 확인 · 로그인보다 먼저 수행하여
            //    Login 씬 진입 직후 곧바로 로그인 BGM이 재생되도록 한다.
            //    AudioManager는 [Audio] 오브젝트에 부착되어 있으며 DontDestroyOnLoad로 이후 씬까지 유지된다.
            //    Instance가 null일 수 있는 개발 중 직접 진입 상황을 대비해 ?. 연산자로 안전 처리한다 (규칙 5).
            AudioManager.Instance?.Initialize(_soundConfig);

            // 3) 전역 UIManager 존재 확인(로그용). UIManager는 이 씬의 루트 오브젝트(다른 오브젝트의 자식이 아님)로 배치되어
            //    Awake에서 Instance 등록 + DontDestroyOnLoad 처리된다.
            //    개발 중 직접 진입 등으로 null일 수 있으므로 경고만 출력하고 진행한다(규칙 5).
            if (UIManager.Instance == null)
            {
                // [개발] 씬 배치 누락 = 설정 오류다(LogRules.md 1.3 분류 원칙 3 의 단서) → Warn + 개발.
                //   ⚠️ 중괄호는 로그가 두 줄이 되어도 if 에 계속 묶이도록 명시적으로 추가한 것이고,
                //      조건과 동작은 전혀 바뀌지 않았다.
                GameLog.Dev.Warn("Bootstrap", nameof(LoginBootstrapper),
                                 "UIManager.Instance 가 null — 이 씬에 UIManager 오브젝트가 배치되어 있는지 " +
                                 "확인할 것. 공통 UI 호출은 무시된다");
            }

            // 4) [2026-12-20 게임 시작 때 업데이트 안내 — Plan 9절] 로그인을 시작하기 전에 Play 스토어에 새 버전이 있는지 본다.
            //    · 필수 업데이트 → 업데이트 팝업만 띄우고 로그인으로 넘어가지 않는다(닫기 버튼 없음).
            //    · 권장 업데이트 → 「업데이트 / 나중에」 팝업. 어느 쪽을 눌러도 로그인은 이어진다.
            //    · 없음 · 확인 불가(에디터 · 직접 설치 빌드 · 시간 초과) → 바로 로그인.
            bool canContinue = await RunStartupUpdateCheckAsync();
            if (!canContinue) return;

            await InitializeAndDispatchAsync();
        }

        // ====================================================================
        // 게임 시작 때 업데이트 안내 (2026-12-20 — Plan 9절)
        //
        // [초급자용 설명]
        //   「새 버전이 있나」 · 「필수인가」는 PlayAppUpdate 가 Google Play 에 물어 정한다(그 파일 머리말의 출시 규칙 참조).
        //   여기서는 결과에 맞는 팝업을 띄우고, 로그인을 계속할지만 정한다.
        //   팝업은 전역 UIManager 의 공통 팝업(모달 — 배경을 눌러도 닫히지 않는다, 그리는 순서 250 > 스플래시 200)을 쓴다.
        // ====================================================================

        /// <summary>업데이트 확인을 기다리는 최대 시간(밀리초). 넘으면 업데이트 없음으로 보고 로그인한다.</summary>
        private const int StartupUpdateCheckTimeoutMs = 4000;

        /// <summary>
        /// 게임 시작 때 업데이트를 확인하고 팝업을 띄운다.
        /// </summary>
        /// <returns>로그인을 계속하면 true. 필수 업데이트라 멈추면 false.</returns>
        private async Task<bool> RunStartupUpdateCheckAsync()
        {
            AppUpdateCheckResult result = await PlayAppUpdate.CheckAsync(StartupUpdateCheckTimeoutMs);
            if (this == null) return false;

            switch (result.Kind)
            {
                case AppUpdateKind.Mandatory:
                    ShowMandatoryUpdatePopup();
                    return false;

                case AppUpdateKind.Recommended:
                    return await ShowRecommendedUpdatePopupAsync();

                default:
                    return true;
            }
        }

        /// <summary>
        /// 필수 업데이트 팝업. 버튼은 「업데이트」 하나뿐이고, 누르면 Play 업데이트 화면을 연 뒤 같은 팝업을 다시 띄운다
        /// (Play 화면에서 취소하고 돌아와도 게임을 계속할 수 없게). 업데이트가 끝나면 Play 가 앱을 다시 시작한다.
        /// </summary>
        private void ShowMandatoryUpdatePopup()
        {
            if (this == null) return;
            GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), $"{PlayAppUpdate.DiagTag} PopupShown",
                             $"DiagRev={PlayAppUpdate.DiagRev}, Event=PopupShown, Kind=Mandatory");
            UIManager.Instance?.ShowAlert(
                title: "필수 업데이트",
                message: "새 버전이 나왔어요.\n업데이트해야 게임을 계속할 수 있어요.",
                onClick: () =>
                {
                    GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), $"{PlayAppUpdate.DiagTag} Choice",
                                     $"DiagRev={PlayAppUpdate.DiagRev}, Event=Choice, Kind=Mandatory, Choice=Update");
                    _ = PlayAppUpdate.StartUpdateAsync();
                    ShowMandatoryUpdatePopup();
                },
                buttonLabel: "업데이트");
        }

        /// <summary>
        /// 권장 업데이트 팝업. 「업데이트」는 Play 업데이트 화면을 열고, 「나중에」는 닫는다. 어느 쪽이든 로그인은 이어진다.
        /// 「나중에」를 누르면 이번 실행에서는 다시 묻지 않고, 다음에 게임을 켤 때 다시 묻는다.
        /// </summary>
        private Task<bool> ShowRecommendedUpdatePopupAsync()
        {
            if (UIManager.Instance == null) return Task.FromResult(true);

            var choice = new TaskCompletionSource<bool>();
            GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), $"{PlayAppUpdate.DiagTag} PopupShown",
                             $"DiagRev={PlayAppUpdate.DiagRev}, Event=PopupShown, Kind=Recommended");
            UIManager.Instance.ShowConfirm(
                "새 버전이 나왔어요.\n지금 업데이트할까요?",
                onConfirm: () =>
                {
                    GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), $"{PlayAppUpdate.DiagTag} Choice",
                                     $"DiagRev={PlayAppUpdate.DiagRev}, Event=Choice, Kind=Recommended, Choice=Update");
                    _ = PlayAppUpdate.StartUpdateAsync();
                    choice.TrySetResult(true);
                },
                onCancel: () =>
                {
                    GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), $"{PlayAppUpdate.DiagTag} Choice",
                                     $"DiagRev={PlayAppUpdate.DiagRev}, Event=Choice, Kind=Recommended, Choice=Later");
                    choice.TrySetResult(true);
                },
                confirmLabel: "업데이트",
                cancelLabel: "나중에");
            return choice.Task;
        }

        // ====================================================================
        // 초기화 흐름
        // ====================================================================

        /// <summary>
        /// 전체 초기화 + 자동 로그인 분기를 수행한다.
        /// 1) UseCase 인스턴스 생성
        /// 2) View 들에 의존성 주입
        /// 3) Play 게임즈 자동 로그인 → 결과에 맞는 화면으로 이동
        /// </summary>
        private async Task InitializeAndDispatchAsync()
        {
            // 1) UseCase 생성
            _loginFlags = new PlayerPrefsLoginFlagStore();
            _playGamesLogin = PlayGamesService.CreateLoginUseCase();

            // 프로필/닉네임 UseCase 생성.
            //   IPlayerProfileService 구현체는 UGS Cloud Save 기반 PlayerProfileService(Infrastructure).
            //   인터페이스(Application)에 의존하도록 구성해 Application → Infrastructure 역참조를 막는다.
            IPlayerProfileService playerProfileService = new PlayerProfileService();
            _playerProfileUseCase = new PlayerProfileUseCase(playerProfileService);

            // 2) View 의존성 주입
            InjectDependencies();

            // 3) Play 게임즈 자동 로그인
            await RunAutoLoginAsync();
        }

        // ====================================================================
        // Play 게임즈 로그인 결과 → 다음 화면 (2026-12-23)
        // ====================================================================

        // 진단 로그의 From 값 — 어디서 시작한 로그인이었는가.
        private const string FromAutoLogin = "AutoLogin";
        private const string FromRetryButton = "RetryButton";

        /// <summary>새로 설치한 폰에서 인터넷이 없을 때의 안내 문구.</summary>
        private const string FirstLoginOfflineMessage =
            "처음 로그인할 때는 인터넷이 필요해요. 연결한 뒤 다시 시도해 주세요.";

        /// <summary>
        /// 앱을 켰을 때의 자동 로그인. 화면을 띄우지 않는 방식(Silent)으로 한 번 시도한다.
        /// 어떤 오류가 나도 「로딩 중...」에서 멈추지 않도록 전체를 오류 처리로 감싼다.
        /// </summary>
        private async Task RunAutoLoginAsync()
        {
            try
            {
                // 계정을 지운 폰은 사용자가 「새로 시작하기」를 누르기 전에는 로그인하지 않는다.
                //   자동 로그인하면 방금 지운 계정 대신 새 계정이 바로 만들어지기 때문이다.
                if (_loginFlags.AccountDeletedPending)
                {
                    PlayGamesLoginUseCase.LogDiag("AutoSkipped", "Reason=AccountDeleted", nameof(LoginBootstrapper));
                    if (_loginSelectView != null) _loginSelectView.ShowAccountDeleted();
                    ShowLoginSelectPanel();
                    return;
                }

                PlayGamesLoginResult result = await _playGamesLogin.LoginAsync(PlayGamesSignInMode.Silent);
                if (this == null) return; // 기다리는 사이 씬이 바뀌었다
                HandleLoginResult(result, FromAutoLogin);
            }
            catch (System.Exception e)
            {
                if (this == null) return;
                // [운영] 화면에는 공통 문구만 나오므로 실제 원인은 이 기록이 유일하다(LogRules 1.5).
                GameLog.Ops.Error(LogEvent.AutoLoginUnexpectedException, "Bootstrap", nameof(LoginBootstrapper),
                                  "자동 로그인 중 예상하지 못한 오류 — 안내 화면을 띄운다", e,
                                  $"From={FromAutoLogin}");
                ShowLoginFailure(PlayGamesLoginUseCase.ServerUnavailableMessage);
            }
        }

        /// <summary>
        /// 「로그인 다시 시도」 · 「새로 시작하기」 버튼. 필요하면 Play 게임즈 로그인 화면을 띄운다(Interactive).
        /// LoginSelectView 가 부른다.
        /// </summary>
        public async Task RetryLoginAsync()
        {
            if (_loginButtonBusy || _playGamesLogin == null) return;
            _loginButtonBusy = true;
            ShowLoading(true, "로그인 중...");
            try
            {
                // 「새로 시작하기」를 눌렀으므로 삭제 표시를 지운다. 이제부터는 보통 폰과 같이 자동 로그인한다.
                _loginFlags.AccountDeletedPending = false;

                PlayGamesLoginResult result = await _playGamesLogin.LoginAsync(PlayGamesSignInMode.Interactive);
                if (this == null) return;
                HandleLoginResult(result, FromRetryButton);
            }
            catch (System.Exception e)
            {
                if (this == null) return;
                GameLog.Ops.Error(LogEvent.AutoLoginUnexpectedException, "Bootstrap", nameof(LoginBootstrapper),
                                  "버튼 로그인 중 예상하지 못한 오류 — 안내 화면을 띄운다", e,
                                  $"From={FromRetryButton}");
                ShowLoginFailure(PlayGamesLoginUseCase.ServerUnavailableMessage);
            }
            finally
            {
                _loginButtonBusy = false;
            }
        }

        /// <summary>
        /// 「AI 대전 하기」 버튼. 로그인하지 않은 채 제한된 로비로 간다.
        /// 한 번 로그인한 폰에서만 버튼이 보인다. LoginSelectView 가 부른다.
        /// </summary>
        public void EnterLobbyWithoutLogin()
        {
            if (_loginButtonBusy) return;
            LoginSessionState.SetAccess(LobbyAccess.LoginFailed);
            LogNextStep("RestrictedLobby", "AiButton");
            GoToNextScene();
        }

        /// <summary>로그인 결과에 맞는 다음 화면으로 보낸다. 자동 로그인과 버튼 로그인이 같은 규칙을 쓴다.</summary>
        /// <param name="result">로그인 결과.</param>
        /// <param name="from">FromAutoLogin 또는 FromRetryButton.</param>
        private void HandleLoginResult(PlayGamesLoginResult result, string from)
        {
            bool viaSplash = from == FromAutoLogin;
            switch (result)
            {
                case PlayGamesLoginResult.Success when LoginSessionState.NicknamePending:
                    LogNextStep("NicknameSetup", from);
                    ProceedToNickname(viaSplash);
                    return;

                case PlayGamesLoginResult.Success:
                    LogNextStep("Lobby", from);
                    ProceedToLobby(viaSplash);
                    return;

                // 한 번 로그인한 폰은 인터넷이 없어도 제한된 로비에서 AI 대전을 할 수 있다.
                case PlayGamesLoginResult.Offline when _loginFlags.HasLoggedInOnce:
                    LoginSessionState.SetAccess(LobbyAccess.Offline);
                    PlayGamesLoginUseCase.LogDiag("OfflineLobby", $"Entered=True, From={from}", nameof(LoginBootstrapper));
                    LogNextStep("RestrictedLobby", from);
                    ProceedToLobby(viaSplash);
                    return;

                case PlayGamesLoginResult.Offline:
                    ShowLoginFailure(FirstLoginOfflineMessage);
                    return;

                default:
                    ShowLoginFailure(PlayGamesLoginUseCase.FailureMessage(result));
                    return;
            }
        }

        /// <summary>로비로 간다. 스플래시가 떠 있으면 「Tap to Start」를 거친다.</summary>
        private void ProceedToLobby(bool viaSplash)
        {
            if (!viaSplash || _splashOverlay == null)
            {
                GoToNextScene(); // 로딩 표시는 SceneLoader 가 켜고 로비가 끈다(UI 규칙 L-3)
                return;
            }
            // 씬이 바뀌므로 스플래시를 걷지 않는다(skipFade) — 걷으면 빈 로그인 화면이 잠깐 보인다.
            _splashOverlay.SetTapCallback(GoToNextScene, skipFade: true);
            UIManager.Instance?.ShowLoading(false);
            _splashOverlay.ShowTapToStart();
        }

        /// <summary>첫 닉네임 화면으로 간다. 스플래시가 떠 있으면 「Tap to Start」를 거친다.</summary>
        private void ProceedToNickname(bool viaSplash)
        {
            UIManager.Instance?.ShowLoading(false);
            if (!viaSplash || _splashOverlay == null)
            {
                ShowNicknameSetupPanel();
                return;
            }
            // 같은 씬 안의 화면이므로 스플래시를 걷은 뒤 보여준다.
            _splashOverlay.SetTapCallback(ShowNicknameSetupPanel);
            _splashOverlay.ShowTapToStart();
        }

        private void ShowNicknameSetupPanel()
        {
            if (_rootView != null) _rootView.ShowNicknameSetup();
        }

        /// <summary>로그인 선택 화면에 실패 이유를 보여준다. 팝업과 「Tap to Start」는 쓰지 않는다.</summary>
        /// <param name="message">사용자에게 보여줄 이유.</param>
        private void ShowLoginFailure(string message)
        {
            // AI 대전은 한 번이라도 로그인한 폰에서만 연다.
            bool aiButton = _loginFlags != null && _loginFlags.HasLoggedInOnce;
            PlayGamesLoginUseCase.LogDiag("FailScreen", $"AiButton={aiButton}", nameof(LoginBootstrapper));
            if (_loginSelectView != null) _loginSelectView.ShowFailure(message, aiButton);
            ShowLoginSelectPanel();
        }

        /// <summary>로그인 선택 화면을 열고, 스플래시가 덮고 있으면 바로 걷는다.</summary>
        private void ShowLoginSelectPanel()
        {
            if (_rootView != null) _rootView.ShowLoginSelect();
            UIManager.Instance?.ShowLoading(false);

            // 화면을 먼저 준비해 두고 걷어야 빈 배경이 보이지 않는다. 버튼 로그인일 때는 이미 걷혀 있다.
            if (_splashOverlay == null || _splashDismissed) return;
            _splashDismissed = true;
            _splashOverlay.FadeOut(null);
        }

        // 스플래시를 이미 걷었는가(다시 시도할 때 페이드를 반복하지 않기 위한 표시).
        private bool _splashDismissed;

        /// <summary>
        /// 다음 화면 진단 로그.
        /// Step = Lobby · RestrictedLobby · NicknameSetup, From = AutoLogin · RetryButton · AiButton.
        /// (로비가 닉네임 때문에 로그인 씬으로 돌려보낼 때는 LobbyLoginGate 가 Step=LoginScene, From=Lobby 로 남긴다.)
        /// </summary>
        private static void LogNextStep(string step, string from)
        {
            PlayGamesLoginUseCase.LogDiag("NextStep", $"Step={step}, From={from}", nameof(LoginBootstrapper));
        }

        /// <summary>
        /// 모든 View 에 UseCase / 자기 자신(LoginBootstrapper) 참조를 주입한다.
        /// View 는 Inspector 에서 다른 View 를 직접 참조하지 않고, LoginRootView 를 통해서만
        /// 화면 전환을 요청한다 — 의존성 방향 일관성 유지.
        /// </summary>
        private void InjectDependencies()
        {
            if (_rootView != null)
                _rootView.Initialize(this);

            if (_loginSelectView != null)
                _loginSelectView.Initialize(this);

            if (_nicknameSetupView != null)
                _nicknameSetupView.Initialize(_rootView, _playerProfileUseCase, this);

            if (_networkErrorPopup != null)
                _networkErrorPopup.Initialize(_rootView);
        }

        // ====================================================================
        // 외부 호출 API
        // ====================================================================

        /// <summary>
        /// 로그인 성공 후 다음 씬(Lobby)으로 이동한다.
        /// View 들이 로그인 완료 시 호출.
        /// </summary>
        public void GoToNextScene()
        {
            if (string.IsNullOrWhiteSpace(_nextSceneName))
            {
                // [개발] _nextSceneName 은 [SerializeField] 라 Inspector 설정 오류다
                //   (LogRules.md 1.3 분류 원칙 3 의 단서) → Warn + 개발.
                //   기본값이 "Lobby" 이므로 비어 있다는 것은 누군가 Inspector 에서 지운 경우뿐이고,
                //   빌드 전 한 번만 실행해 보면 잡힌다.
                GameLog.Dev.Warn("Bootstrap", nameof(LoginBootstrapper),
                                 "_nextSceneName 이 비어 있어 씬 이동을 진행할 수 없다 — " +
                                 "Inspector 의 '씬 전환 설정' 항목을 확인할 것");
                return;
            }
            // [2026-12-17 판정 3단계 3-1·3-2] 지난 경기 전적 기록이 대기열에 남아 있으면
            //   (기록 실패·기록 중 종료) 로비 진입 전에 반영을 시도하고, 진행 중 표시가
            //   남아 있으면(강제 종료) 패배로 바꿔 기록한다. 기다리지는 않는다 —
            //   실패하면 대기열에 남아 다음 접속 때 다시 시도하고, 화면 표시는 하지 않는다.
            MatchRecordService.RecoverStaleInProgressInBackground();

            // SceneLoader.Load 가 내부에서 로딩 인디케이터를 자동 표시한다.
            SceneLoader.Load(_nextSceneName);
        }

        /// <summary>
        /// 로딩 인디케이터 표시 토글.
        /// 로딩 인디케이터는 전역 UIManager로 이동했으므로, 이 메서드는 UIManager에 위임한다.
        /// (NicknameSetupView 등 기존 호출부가 이 시그니처를 그대로 사용하므로 메서드는 유지한다.)
        /// UIManager.Instance가 null일 수 있는 개발 중 직접 진입 상황을 대비해 ?. 로 안전 처리한다.
        /// </summary>
        public void ShowLoading(bool show, string message = "")
        {
            UIManager.Instance?.ShowLoading(show, message);
        }
    }
}
