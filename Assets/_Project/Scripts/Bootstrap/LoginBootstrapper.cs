// ============================================================================
// LoginBootstrapper.cs
// Login.unity 씬 전용 Composition Root.
//
// 역할:
//   1. Google Play Games 플러그인 활성화 (게임 전체에서 1회만 호출)
//   2. FirebaseAuthService 인스턴스 생성 및 초기화
//   3. LoginUseCase / AccountLinkUseCase 인스턴스 생성
//   4. 모든 View(LoginSelectView, EmailLoginView 등)에 의존성 주입
//   5. 자동 로그인 시도 → 성공 시 Lobby 씬 이동, 실패 시 LoginRootView 활성화
//
// [2026-12-23 변경 — Play 게임즈 전용 로그인. 지금 동작은 이 문단이 기준이다]
//   위 2·3·5번의 Firebase 초기화 · LoginUseCase · AccountLinkUseCase 는 더 이상 만들지 않는다(주석으로 비활성화).
//   대신 PlayGamesLoginUseCase 하나로 로그인한다.
//     - 앱을 켜면 화면 없이(Silent) 로그인한다.
//     - 성공          → Tap to Start → 로비(닉네임이 없으면 닉네임 화면)
//     - 인터넷 없음   → 한 번 로그인한 폰이면 Tap to Start → 제한된 로비(AI 대전 가능), 새 설치면 안내 화면
//     - 그 밖의 실패  → 스플래시를 바로 걷고 로그인 선택 화면(LoginSelectPanel)에 이유와 버튼을 보여준다
//     - 계정을 삭제한 뒤 → 자동 로그인하지 않고 「새로 시작하기」 버튼만 보여준다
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
#if UNITY_ANDROID && HEXIEGE_ENABLE_FIREBASE_AUTH
using GooglePlayGames;
#endif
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

        [Tooltip("이메일 로그인 View.")]
        [SerializeField] private EmailLoginView _emailLoginView;

        [Tooltip("이메일 회원가입 View.")]
        [SerializeField] private SignUpView _signUpView;

        [Tooltip("이메일 인증 대기 View.")]
        [SerializeField] private EmailVerifyView _emailVerifyView;

        [Tooltip("비밀번호 재설정 View.")]
        [SerializeField] private PasswordResetView _passwordResetView;

        [Tooltip("닉네임 설정 View.")]
        [SerializeField] private NicknameSetupView _nicknameSetupView;

        [Tooltip("익명 로그인 경고 팝업.")]
        [SerializeField] private AnonymousWarningPopup _anonymousWarningPopup;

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

        // [2026-12-23 비활성화] Firebase 로그인은 쓰지 않는다(결정 8 — 코드는 남기고 호출만 끊는다).
        // private FirebaseAuthService _authService;
        // private AccountLinkUseCase _accountLinkUseCase;

        // 옛 이메일 · 게스트 화면(숨겨 둔 화면들)이 컴파일되도록 자리만 남긴다. 항상 null 이고, 그 화면들로 가는 길은 끊겨 있다.
        private readonly LoginUseCase _loginUseCase = null;

        // Play 게임즈 로그인과, 폰에 남기는 표시(한 번 로그인함 · 계정 삭제함).
        private PlayGamesLoginUseCase _playGamesLogin;
        private ILoginFlagStore _loginFlags;
        private bool _loginButtonBusy; // 「로그인 다시 시도」를 연달아 눌러도 한 번만 처리하기 위한 표시

        // 프로필/닉네임 UseCase. IsFirstLogin 판정과 닉네임 저장에 사용한다.
        //   구현체(PlayerProfileService, UGS Cloud Save)는 Infrastructure 이지만,
        //   Bootstrap 은 모든 레이어에 접근 가능한 조합 루트이므로 여기서 생성해 주입한다.
        private PlayerProfileUseCase _playerProfileUseCase;
        // [2026-12-23 비활성화] 게스트 로비 진입용 상태. 게스트 로그인이 없어졌다.
        // private bool _guestEntryPending;
        // private int _guestEntryVersion;
        //
        // private void OnDestroy() => _guestEntryVersion++;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        /// <summary>
        /// Awake 에서 로그 배선 → Google Play Games 활성화 순으로 수행한다.
        /// PlayGamesPlatform.Activate() 는 게임 시작 시 단 한 번만 호출해야 한다(공식 문서 권장).
        ///
        /// 로그 배선(LogSessionOwner.EnsureInitialized)을 맨 앞에 두는 이유:
        ///   이 씬이 게임 실행 후 가장 먼저 뜨는 씬(Build Index 0)이다.
        ///   로그를 여기서 켜야 GPGS 활성화부터 Firebase 초기화·자동 로그인까지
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

            // GPGS 활성화 — 이후 PlayGamesPlatform.Instance 가 정상 동작한다.
            //   GooglePlayGames 플러그인이 설치되지 않은 상태에서 컴파일하면 에러가 나므로,
            //   SDK 설치 후 빌드해야 한다.
#if UNITY_ANDROID && HEXIEGE_ENABLE_FIREBASE_AUTH
            PlayGamesPlatform.Activate();
            // [개발] 의도된 초기화 완료 통보 → 축 A Info / 축 B 개발.
            //   바로 위 EnsureInitialized() 로 sink 가 이미 등록된 뒤이므로 파일에 남는다.
            GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), "GooglePlayGames 플랫폼 활성화 완료",
                             "Platform=Android");
#else
            // [개발] Android 가 아니면 GPGS 를 켜지 않는 것이 정상 동작이다 → Info + 개발.
            GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper),
                             "Android 가 아니라 GooglePlayGames 활성화를 건너뛴다",
                             "Platform=NonAndroid");
#endif
        }

        /// <summary>
        /// Start 에서 Firebase 초기화 → 의존성 주입 → 자동 로그인 시도.
        /// Awake 가 아닌 Start 인 이유: 다른 컴포넌트의 Awake 가 먼저 끝나도록 보장.
        /// </summary>
        private async void Start()
        {
            // 1) 스플래시 오버레이에 "로딩 중..." 상태를 가장 먼저 표시한다.
            //    초기화가 끝날 때까지 배경 이미지 + 상태 문구로 진행 상황을 안내한다.
            //    개발 중 오버레이 미연결 상황을 대비해 ?. 로 안전 처리한다.
            _splashOverlay?.SetStatus("로딩 중...");

            // 2) 사운드 시스템 초기화 — Firebase 초기화보다 먼저 수행하여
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
        /// [2026-12-23] Firebase 초기화 단계를 뺐다.
        /// </summary>
        private async Task InitializeAndDispatchAsync()
        {
            // [2026-12-23 비활성화] Firebase 초기화와 옛 UseCase 생성.
            // // 1) Firebase SDK 초기화
            // _authService = new FirebaseAuthService();
            // bool fbReady = await _authService.InitializeAsync();
            // if (!fbReady)
            // {
            //     // [개발] 같은 실패를 FirebaseAuthService 가 예외 객체와 함께 이미 운영 로그로 남긴다
            //     //   (LogEvent.FirebaseInitializeFailed / FirebaseDependencyUnavailable).
            //     //   LogRules.md 1.3 「원칙 간 우선순위」①(원칙 1 > 원칙 3)에 따라
            //     //   원인을 쥔 하위 계층을 운영으로 두고, 중복되는 이 호출부는 개발로 내린다.
            //     //   이 자리는 bool 만 받아 "왜" 를 말할 수 없으므로 운영으로 남길 가치도 없다.
            //     GameLog.Dev.Error("Bootstrap", nameof(LoginBootstrapper),
            //                       "Firebase 초기화 실패 — 원인은 FirebaseAuthService 가 운영 로그로 남긴다. " +
            //                       "로그인 선택 화면은 그대로 표시한다");
            //     // 초기화 실패해도 로그인 화면 자체는 표시 — 사용자가 재시도할 수 있도록.
            // }
            //
            // // 2) UseCase 생성
            // _loginUseCase = new LoginUseCase(_authService, new UgsAuthenticationService());
            // _accountLinkUseCase = new AccountLinkUseCase(_authService);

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

            // [2026-12-23 비활성화] Firebase 자동 로그인 분기.
            // // 4) 자동 로그인 시도 ~ 5) 다음 화면 결정
            // //    [2026-12-17] 인터넷 원인 실패 뒤 「다시 시도」가 같은 분기를 다시 타도록 별도 메서드로 옮겼다.
            // //    [2026-12-17 Plan 12절] 예상 못 한 오류로 「로딩 중...」에서 멈추지 않도록 오류 처리로 감싼다.
            // //      Firebase 초기화 결과는 다시 시도 때도 같은 값을 쓰도록 기억해 둔다.
            // // [이전] await DispatchLoginAsync(fbReady, 0);
            // _fbReady = fbReady;
            // await RunAutoLoginDispatchAsync(0);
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
            // 자동 닉네임 앞글자는 이제 경로와 관계없이 「사용자」라 인자는 의미가 없다(NicknameSetupView 참조).
            if (_rootView != null) _rootView.ShowNicknameSetup(isGooglePath: false);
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

        // ====================================================================
        // [2026-12-23 비활성화] Firebase 로그인 시절의 자동 로그인 분기 · 다시 시도 팝업 · 이메일 인증 이동.
        //   위 「Play 게임즈 로그인 결과 → 다음 화면」이 대신한다. 사용자 테스트 통과 뒤 지운다(WORKFLOW [4]).
        // ====================================================================
        // /// <summary>
        // /// 자동 로그인 분기(DispatchLoginAsync)를 실행하고, 예상하지 못한 오류가 나면 안내 팝업을 띄운다.
        // /// 첫 실행(attempt 0)과 팝업 확인 뒤 다시 시도(attempt 1 이상) 모두 이 메서드를 거친다.
        // /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 12절]
        // ///   - 이전에는 오류를 잡는 곳이 없어, 오류가 나면 스플래시 「로딩 중...」에서 화면이 멈췄다.
        // ///   - 오류 원문은 화면에 보이지 않고 운영 로그(AutoLoginUnexpectedException)에만 남는다.
        // /// </summary>
        // /// <param name="attempt">다시 시도 횟수(첫 실행은 0).</param>
        // private async Task RunAutoLoginDispatchAsync(int attempt)
        // {
        //     try
        //     {
        //         await DispatchLoginAsync(_fbReady, attempt);
        //     }
        //     catch (System.Exception e)
        //     {
        //         // 오류 사이에 씬이 바뀌어 이 오브젝트가 사라졌다면 더 할 일이 없다.
        //         if (this == null) return;
        //
        //         // [운영] 화면에는 공통 문구만 나오므로, 실제 원인은 이 기록이 유일하다(LogRules §1.5 — 신설 키).
        //         GameLog.Ops.Error(LogEvent.AutoLoginUnexpectedException, "Bootstrap", nameof(LoginBootstrapper),
        //                           "자동 로그인 중 예상하지 못한 오류 — 안내 팝업을 띄우고 다시 시도하게 한다", e,
        //                           $"Attempt={attempt}");
        //         // [진단] Plan 12-4 T7 — 테스트 뒤 존속 여부를 사용자가 정한다.
        //         GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), "[LOGIN-OFFLINE] UnexpectedError",
        //                          "Diag=login-offline-notice, DiagRev=1, " +
        //                          $"Stage={(attempt == 0 ? "First" : "Retry")}, Attempt={attempt}");
        //
        //         ShowAutoLoginOtherError();
        //     }
        // }
        //
        // /// <summary>
        // /// 자동 로그인 「그 외」 실패 안내. 네트워크 오류 팝업에 공통 문구(「로그인 중 문제가 생겼어요…」)를 띄우고,
        // /// 닫으면(확인 · X) 자동 로그인을 다시 시도한다.
        // /// 쓰는 곳: 예상 못 한 오류(Plan 12절) · 서버 연결 실패나 닉네임 확인 실패(Plan 13절).
        // /// 팝업이 연결돼 있지 않으면(개발 중 직접 진입 등) 종전 실패 경로(Tap to Start → 로그인 선택)로 간다.
        // /// [2026-12-17 Plan 13절] 이름을 ShowAutoLoginUnexpectedError 에서 바꿨다 — 「예상 못 한 오류」만 쓰는 곳이 아니게 돼서다.
        // /// </summary>
        // private void ShowAutoLoginOtherError()
        // {
        //     // 「로딩 중...」 글자와 로딩 표시가 팝업 뒤에 남아 있으면 아직 불러오는 중처럼 보이므로 정리한다.
        //     _splashOverlay?.SetStatus(string.Empty);
        //     UIManager.Instance?.ShowLoading(false);
        //
        //     if (_rootView != null && _rootView.ShowLoginErrorPopup(OnAutoLoginRetryRequested))
        //         return;
        //
        //     ShowTapToStartForLoginSelect();
        // }
        //
        // /// <summary>
        // /// 자동 로그인을 시도하고 결과에 따라 다음 화면(Tap to Start → 로비 · 닉네임 · 인증 · 로그인 선택)을 정한다.
        // /// [2026-12-17] InitializeAndDispatchAsync 에서 옮김 — 내용은 그대로이고,
        // ///   인터넷 원인 실패(NetworkUnavailable) 분기와 다시 시도 진단 로그만 더했다.
        // /// </summary>
        // /// <param name="fbReady">Firebase 초기화 성공 여부.</param>
        // /// <param name="retryAttempt">다시 시도 횟수(첫 시도는 0).</param>
        // private async Task DispatchLoginAsync(bool fbReady, int retryAttempt)
        // {
        //     // 4) 자동 로그인 시도
        //     //    AuthSystemRules.md 규칙:
        //     //      - Firebase 세션이 유효하면 로그인 화면 표시 없이 Lobby 로 즉시 이동.
        //     //      - 익명 로그인 상태도 자동 로그인 대상에 포함.
        //     if (fbReady && _authService.IsLoggedIn)
        //     {
        //         AutoLoginResult autoResult = await _loginUseCase.TryAutoLoginAsync();
        //         if (this == null) return;
        //
        //         if (retryAttempt > 0)
        //         {
        //             // [진단] Plan 6절 T2 · T3 — 테스트 뒤 존속 여부를 사용자가 정한다.
        //             GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), "[LOGIN-OFFLINE] RetryResult",
        //                              "Diag=login-offline-notice, DiagRev=1, " +
        //                              $"Attempt={retryAttempt}, Result={autoResult}");
        //         }
        //
        //         // [2026-12-17 로그인 인터넷 없음 안내 — Plan 3-3 · U-3 ①]
        //         //   UGS 연결이 인터넷 문제로 실패하면 Tap to Start 를 띄우지 않고 네트워크 오류 팝업을 바로 띄운다.
        //         //   닉네임 화면 · 로비로 넘어가지 않으므로 빈 프로필을 「첫 로그인」으로 오판하지 않는다.
        //         if (autoResult == AutoLoginResult.NetworkUnavailable)
        //         {
        //             GameLog.Dev.Warn("Bootstrap", nameof(LoginBootstrapper),
        //                              "자동 로그인: UGS 연결이 인터넷 문제로 실패 — 네트워크 오류 안내 후 다시 시도한다",
        //                              $"AutoLoginResult={autoResult}");
        //             if (ShowAutoLoginNetworkError())
        //                 return;
        //             // 팝업이 연결돼 있지 않으면(개발 중 직접 진입 등) 아래 실패 경로(로그인 선택 화면)로 간다.
        //         }
        //
        //         if (autoResult == AutoLoginResult.Success)
        //         {
        //             // [이전] bool isFirst = !_loginUseCase.IsAnonymous &&
        //             // [이전]                _playerProfileUseCase != null &&
        //             // [이전]                await _playerProfileUseCase.IsFirstLogin();
        //             // [2026-12-17 Plan 13절] 프로필을 못 읽은 기존 유저가 닉네임 화면으로 가지 않도록,
        //             //   서버 연결 · 닉네임을 확인해 「그 외」 실패면 안내 팝업을 띄우고 닫으면 다시 시도한다.
        //             AfterLoginStep step = await DecideNextAfterLoginAsync("AutoLogin");
        //             if (this == null) return;
        //             if (step == AfterLoginStep.Failed)
        //             {
        //                 ShowAutoLoginOtherError();
        //                 return;
        //             }
        //             bool isFirst = step == AfterLoginStep.NicknameSetup;
        //
        //             // [개발] 정상 흐름 통보 → Info + 개발.
        //             //   ⚠️ IsFirstLogin 결과는 닉네임 설정 화면으로 갈지를 가르는 분기값이라 함께 남긴다.
        //             GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper),
        //                              "자동 로그인 성공 — 'Tap to Start' 후 Lobby 씬으로 이동한다",
        //                              $"IsFirstLogin={isFirst}");
        //             // 자동 로그인 성공이라도 곧바로 씬을 이동하지 않고 "Tap to Start"를 거친다.
        //             //   탭 콜백으로 GoToNextScene을 주입한 뒤, 로딩 인디케이터를 끄고 "Tap to Start"를 표시한다.
        //             //   → 사용자가 탭하면 오버레이가 페이드아웃되고 그 완료 콜백(GoToNextScene)으로 Lobby 씬으로 이동한다.
        //             //   오버레이가 없으면(개발 중 직접 진입 등) 곧바로 씬을 이동한다.
        //             if (_splashOverlay != null)
        //             {
        //                 // Lobby 씬으로 넘어갈 때만 FadeOut을 생략한다.
        //                 // Login 씬 안의 닉네임 설정 화면을 보여줄 때는 SplashOverlay가 FadeOut되어야
        //                 // 화면을 가리지 않고 raycast 차단도 해제된다.
        //                 if (isFirst)
        //                     _splashOverlay.SetTapCallback(ShowEmailNicknameSetup);
        //                 else
        //                     _splashOverlay.SetTapCallback(GoToNextScene, skipFade: true);
        //
        //                 // [로딩 인디케이터 끄기] 스플래시가 "Tap to Start" 상태로 화면에 준비되는 시점이다(UI 규칙 L-3).
        //                 UIManager.Instance?.ShowLoading(false);
        //
        //                 _splashOverlay.ShowTapToStart();
        //             }
        //             else
        //             {
        //                 UIManager.Instance?.ShowLoading(false);
        //                 if (isFirst)
        //                     ShowEmailNicknameSetup();
        //                 else
        //                     GoToNextScene();
        //             }
        //             return;
        //         }
        //
        //         if (autoResult == AutoLoginResult.NeedsEmailVerification)
        //         {
        //             // [개발] 규칙대로 인증 화면으로 보내는 정상 분기다 → Info + 개발.
        //             GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper),
        //                              "자동 로그인: 이메일 미인증 계정 — 'Tap to Start' 후 인증 화면으로 이동한다",
        //                              "AutoLoginResult=NeedsEmailVerification");
        //             if (_splashOverlay != null)
        //             {
        //                 _splashOverlay.SetTapCallback(ShowExistingEmailVerification);
        //                 UIManager.Instance?.ShowLoading(false);
        //                 _splashOverlay.ShowTapToStart();
        //             }
        //             else
        //             {
        //                 UIManager.Instance?.ShowLoading(false);
        //                 ShowExistingEmailVerification();
        //             }
        //             return;
        //         }
        //
        //         // [개발] 축 A: 로그인 선택 화면으로 폴백되어 사용자가 그대로 진행할 수 있다 → Warn.
        //         //   축 B: 실패 "사유"는 LoginUseCase.TryAutoLoginAsync 가 이미 남겼다
        //         //         (세션 없음 / UGS 브릿지 실패 등). 여기는 결과만 아는 중복 지점 →
        //         //         LogRules.md 1.3 원칙 1 에 따라 개발.
        //         GameLog.Dev.Warn("Bootstrap", nameof(LoginBootstrapper),
        //                          "자동 로그인 실패 — 'Tap to Start' 후 로그인 선택 화면을 표시한다. " +
        //                          "사유는 LoginUseCase 로그 참조",
        //                          $"AutoLoginResult={autoResult}");
        //     }
        //
        //     // 5) 자동 로그인 실패 또는 세션 없음
        //     //    [2026-12-17 Plan 12절] 아래 내용은 그대로 ShowTapToStartForLoginSelect 로 옮겼다
        //     //      — 예상 못 한 오류 안내 팝업이 연결 안 돼 있을 때도 같은 경로를 쓰기 위해서다.
        //     ShowTapToStartForLoginSelect();
        // }
        //
        // /// <summary>
        // /// 자동 로그인 실패 · 세션 없음 경로: "Tap to Start"를 띄우고, 탭하면 로그인 선택 화면을 보여 준다.
        // /// [2026-12-17 Plan 12절] DispatchLoginAsync 의 5) 단계를 내용 그대로 옮겼다.
        // /// </summary>
        // private void ShowTapToStartForLoginSelect()
        // {
        //     //    "Tap to Start"를 표시하고, 사용자가 탭하면 오버레이가 페이드아웃된 뒤
        //     //    그 완료 콜백(ShowLoginSelect)으로 로그인 선택 화면을 노출한다.
        //     //    → 탭 콜백을 먼저 주입(SetTapCallback)한 다음 ShowTapToStart()를 호출한다.
        //     //    오버레이가 없으면(개발 중 직접 진입 등) 곧바로 로그인 선택 화면을 표시한다.
        //     if (_splashOverlay != null)
        //     {
        //         _splashOverlay.SetTapCallback(ShowLoginSelect);
        //
        //         // [로딩 인디케이터 끄기] 스플래시가 "Tap to Start" 상태로 화면에 준비되는 시점이다.
        //         //   이 시점에는 Login 씬이 이미 사용자에게 보여줄 준비가 끝났으므로,
        //         //   로그아웃 등으로 이전 씬에서 켜둔 전역 로딩 인디케이터를 여기서 끈다(UI 규칙 L-3).
        //         //   (ShowLoginSelect는 사용자가 탭한 뒤에야 실행되므로, 거기서 끄면
        //         //    탭 전까지 로딩 인디케이터가 계속 떠 있는 버그가 발생한다.)
        //         UIManager.Instance?.ShowLoading(false);
        //
        //         _splashOverlay.ShowTapToStart();
        //     }
        //     else
        //     {
        //         // 스플래시가 없으면(개발 중 직접 진입 등) 곧바로 로그인 선택 화면을 표시하기 직전에 끈다.
        //         UIManager.Instance?.ShowLoading(false);
        //         ShowLoginSelect();
        //     }
        // }
        //
        // // ====================================================================
        // // 자동 로그인 — 인터넷 없음 안내와 다시 시도
        // // [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 3-3]
        // // ====================================================================
        //
        // private int _autoLoginRetryAttempt;
        // private bool _autoLoginRetrying;
        //
        // // 첫 실행 때 Firebase 초기화가 성공했는지. 다시 시도 때도 같은 값으로 분기한다(Plan 12절).
        // private bool _fbReady;
        //
        // /// <summary>
        // /// 스플래시 위에 네트워크 오류 팝업을 띄운다. 팝업을 닫으면(확인 · X) 자동 로그인을 다시 시도한다.
        // /// 팝업이 연결돼 있지 않으면 false 를 돌려준다(호출부가 종전 실패 경로로 간다).
        // /// </summary>
        // private bool ShowAutoLoginNetworkError()
        // {
        //     if (_rootView == null) return false;
        //
        //     // 「로딩 중...」 글자가 팝업 뒤에 남아 있으면 아직 불러오는 중처럼 보이므로 비운다.
        //     _splashOverlay?.SetStatus(string.Empty);
        //     UIManager.Instance?.ShowLoading(false);
        //     return _rootView.ShowNetworkErrorPopup(OnAutoLoginRetryRequested);
        // }
        //
        // /// <summary>
        // /// 네트워크 오류 팝업을 닫았을 때 — 자동 로그인을 다시 시도한다.
        // /// 사용자가 누를 때만 다시 시도한다(자동 반복 · 타이머 없음, Plan 3-3).
        // /// </summary>
        // private async void OnAutoLoginRetryRequested()
        // {
        //     if (this == null || _autoLoginRetrying) return;
        //     _autoLoginRetrying = true;
        //     int attempt = ++_autoLoginRetryAttempt;
        //
        //     // [진단] Plan 6절 T2 · T3.
        //     GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), "[LOGIN-OFFLINE] RetryStart",
        //                      $"Diag=login-offline-notice, DiagRev=1, Attempt={attempt}");
        //     _splashOverlay?.SetStatus("로딩 중...");
        //     try
        //     {
        //         // [이전] 이 경로는 Firebase 초기화가 끝나고 세션이 있을 때만 온다(fbReady = true).
        //         // [이전] await DispatchLoginAsync(true, attempt);
        //         // [2026-12-17 Plan 12절] 예상 못 한 오류 팝업에서도 이 메서드로 다시 시도하므로,
        //         //   첫 실행 때 기억한 Firebase 초기화 결과(_fbReady)를 그대로 쓰고 오류 처리도 함께 거친다.
        //         await RunAutoLoginDispatchAsync(attempt);
        //     }
        //     finally
        //     {
        //         _autoLoginRetrying = false;
        //     }
        // }
        //
        // /// <summary>
        // /// 로그인 선택 화면을 노출한다.
        // /// 스플래시 페이드아웃 완료 콜백(탭 이후) 또는 오버레이 미연결 시 직접 호출된다.
        // /// </summary>
        // private void ShowLoginSelect()
        // {
        //     // [주의] 로딩 인디케이터 끄기는 더 이상 여기서 하지 않는다.
        //     //   ShowLoginSelect는 스플래시 "Tap to Start"를 사용자가 탭한 뒤에야 실행되므로,
        //     //   여기서 끄면 탭 전까지 로딩 인디케이터가 계속 떠 있는 버그가 발생한다(TC-04).
        //     //   → 로딩 끄기는 스플래시가 화면에 준비된 시점(InitializeAndDispatchAsync)으로 이동했다.
        //
        //     if (_rootView != null)
        //         _rootView.ShowLoginSelect();
        // }
        //
        // private void ShowExistingEmailVerification()
        // {
        //     if (_rootView == null) return;
        //     _rootView.ShowEmailVerify(
        //         _loginUseCase != null ? _loginUseCase.Email : string.Empty,
        //         EmailVerificationOrigin.ExistingUnverifiedLogin);
        // }
        //
        // private void ShowEmailNicknameSetup()
        // {
        //     if (_rootView == null) return;
        //     _rootView.ShowNicknameSetup(isGooglePath: false);
        // }

        /// <summary>
        /// 모든 View 에 UseCase / 자기 자신(LoginBootstrapper) 참조를 주입한다.
        /// View 는 Inspector 에서 다른 View 를 직접 참조하지 않고, LoginRootView 를 통해서만
        /// 화면 전환을 요청한다 — 의존성 방향 일관성 유지.
        /// </summary>
        private void InjectDependencies()
        {
            if (_rootView != null)
                _rootView.Initialize(this, _loginUseCase, _emailVerifyView);

            if (_loginSelectView != null)
                _loginSelectView.Initialize(_rootView, _loginUseCase, this);

            if (_emailLoginView != null)
                // 로그인 뒤 다음 화면 판단은 DecideNextAfterLoginAsync() 가 하므로 프로필 UseCase 를 넘기지 않는다
                //   (2026-12-17 — 종전에는 _playerProfileUseCase 를 함께 넘겼다).
                _emailLoginView.Initialize(_rootView, _loginUseCase, this);

            if (_signUpView != null)
                _signUpView.Initialize(_rootView, _loginUseCase, this);

            if (_emailVerifyView != null)
                _emailVerifyView.Initialize(_rootView, _loginUseCase, this);

            if (_passwordResetView != null)
                _passwordResetView.Initialize(_rootView, _loginUseCase);

            if (_nicknameSetupView != null)
                _nicknameSetupView.Initialize(_rootView, _playerProfileUseCase, this);

            if (_anonymousWarningPopup != null)
                _anonymousWarningPopup.Initialize(_rootView, _loginUseCase, this);

            if (_networkErrorPopup != null)
                _networkErrorPopup.Initialize(_rootView);
        }

        // ====================================================================
        // 외부 호출 API
        // ====================================================================

        // ====================================================================
        // 로그인 성공 뒤 다음 화면 정하기 (Google · 이메일 계정)
        // [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 13절]
        // ====================================================================

        /// <summary>로그인 성공 뒤 갈 곳.</summary>
        public enum AfterLoginStep
        {
            /// <summary>로비로 간다(GoToNextScene). 게스트는 항상 이것 — 게스트 처리는 GoToNextScene 이 맡는다.</summary>
            Lobby,
            /// <summary>닉네임이 실제로 없다 → 닉네임 설정 화면.</summary>
            NicknameSetup,
            /// <summary>「그 외」 실패(서버 연결 실패 · 닉네임 확인 실패) → 안내 팝업. 화면은 넘기지 않는다.</summary>
            Failed
        }

        /// <summary>
        /// 로그인(자동 · Google · 이메일 · 인증 확인)이 성공한 직후, 다음 화면을 정한다.
        /// 종전에는 프로필을 못 읽어도 「닉네임 없음」으로 처리해 기존 유저도 닉네임 설정 화면으로 갔다.
        /// 이제는 Google · 이메일 계정에 한해 아래 두 가지를 먼저 확인하고, 하나라도 실패하면 Failed 를 돌려준다.
        ///   ① 서버(UGS) 연결이 됐는가 — LoginUseCase.LastUgsBridgeSucceeded.
        ///      인터넷 원인 실패는 이미 앞단계에서 네트워크 팝업으로 멈추므로, 여기 오는 실패는 인터넷이 아닌 원인이다.
        ///   ② 닉네임을 제대로 읽었는가 — PlayerProfileUseCase.CheckNicknameAsync(엄격 조회).
        /// 게스트는 바꾸지 않는다(AuthSystemRules 오류 처리 규칙 3 — 게스트는 서버 연결이 안 돼도 로비로 간다).
        /// </summary>
        /// <param name="path">진단 로그에 남길 경로 이름(AutoLogin · Google · Email · EmailVerified).</param>
        public async Task<AfterLoginStep> DecideNextAfterLoginAsync(string path)
        {
            // 게스트(익명): 종전 그대로 로비로. 닉네임 자동 부여 · 실패 처리는 GoToNextScene 이 한다.
            if (_loginUseCase == null || _loginUseCase.IsAnonymous)
                return AfterLoginStep.Lobby;

            // ① 서버 연결 확인. 실패 원인은 LoginUseCase 가 운영 로그 UgsBridgeFailed(Cause=Other)로 이미 남겼다.
            if (!_loginUseCase.LastUgsBridgeSucceeded)
            {
                LogAfterLoginCheck(path, AfterLoginStep.Failed, "BridgeFailed");
                return AfterLoginStep.Failed;
            }

            // 프로필 UseCase 가 없으면(개발 중 직접 진입 등) 종전처럼 닉네임 확인 없이 로비로 간다.
            if (_playerProfileUseCase == null)
                return AfterLoginStep.Lobby;

            // ② 닉네임 확인. 읽기 실패 원인은 PlayerProfileService 가 운영 로그 CloudSaveOperationFailed 로 이미 남겼다.
            NicknameCheckResult check = await _playerProfileUseCase.CheckNicknameAsync();
            switch (check)
            {
                case NicknameCheckResult.HasNickname:
                    return AfterLoginStep.Lobby;
                case NicknameCheckResult.NeedsNickname:
                    return AfterLoginStep.NicknameSetup;
                default:
                    LogAfterLoginCheck(path, AfterLoginStep.Failed, "ProfileReadFailed");
                    return AfterLoginStep.Failed;
            }
        }

        /// <summary>
        /// 다음 화면 확인 실패를 남긴다.
        /// [개발] 실패 원인은 하위 계층이 운영 로그로 이미 남기므로(LogRules 1.3 원칙 1), 여기는 결과만 개발 로그로 둔다.
        /// [진단] Plan 13-4 — 테스트 뒤 존속 여부를 사용자가 정한다.
        /// </summary>
        private static void LogAfterLoginCheck(string path, AfterLoginStep step, string reason)
        {
            GameLog.Dev.Info("Bootstrap", nameof(LoginBootstrapper), "[LOGIN-OFFLINE] AfterLoginCheck",
                             "Diag=login-offline-notice, DiagRev=1, " +
                             $"Path={path}, Result={step}, Reason={reason}");
        }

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

            // [2026-12-23 비활성화] 게스트의 닉네임을 자동으로 만들어 주던 갈래. 게스트 로그인이 없어졌다.
            // if (_authService != null && _authService.IsLoggedIn && _authService.IsAnonymous)
            // {
            //     if (_guestEntryPending) return;
            //     _guestEntryPending = true;
            //     int version = ++_guestEntryVersion;
            //     string firebaseOwner = _authService.FirebaseUID;
            //     string ugsOwner = Unity.Services.Core.UnityServices.State == Unity.Services.Core.ServicesInitializationState.Initialized &&
            //         Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn
            //         ? Unity.Services.Authentication.AuthenticationService.Instance.PlayerId : null;
            //     bool moving = false;
            //     try
            //     {
            //         // Bridge 미연결은 기존 기능 제한 계약을 유지한다. 다른 UGS 소유자에 쓰지 않는다.
            //         if (_loginUseCase != null && _loginUseCase.LastUgsBridgeSucceeded &&
            //             ugsOwner != null && _playerProfileUseCase != null &&
            //             IsGuestEntryCurrent(version, firebaseOwner, ugsOwner))
            //         {
            //             PlayerProfileData profile = await _playerProfileUseCase.LoadProfileAsync(true);
            //             if (!IsGuestEntryCurrent(version, firebaseOwner, ugsOwner)) return;
            //             if (profile != null && !profile.HasNickname)
            //             {
            //                 // 엄격 조회가 성공하고 실제 값이 없을 때만 기존 자동 저장 API를 사용한다.
            //                 // SDK 제한/재시도를 그대로 사용하며 별도 타이머나 로딩 소유권을 만들지 않는다.
            //                 if (!IsGuestEntryCurrent(version, firebaseOwner, ugsOwner)) return;
            //                 await _playerProfileUseCase.SaveAutoNicknameAsync("게스트");
            //                 if (!IsGuestEntryCurrent(version, firebaseOwner, ugsOwner)) return;
            //             }
            //         }
            //         if (!IsGuestEntryCurrent(version, firebaseOwner, ugsOwner)) return;
            //         moving = true;
            //     }
            //     catch (System.Exception e)
            //     {
            //         // Cloud Save 계층이 운영 실패를 기록한다. 닉네임 준비 실패로 로그인을 막지 않는다.
            //         // 사용자 이름/식별자를 추가 기록하지 않고 현재 소유자만 기존 Lobby 진입을 계속한다.
            //         if (IsGuestEntryCurrent(version, firebaseOwner, ugsOwner))
            //         {
            //             GameLog.Dev.Warn("Bootstrap", nameof(LoginBootstrapper),
            //                 "게스트 닉네임 준비 미완료 — 기존 Lobby 진입 유지",
            //                 $"Operation=PrepareGuestNickname, ExceptionType={e.GetType().Name}");
            //             moving = true;
            //         }
            //     }
            //     finally
            //     {
            //         if (!moving && version == _guestEntryVersion) _guestEntryPending = false;
            //     }
            //     if (moving && IsGuestEntryCurrent(version, firebaseOwner, ugsOwner))
            //         SceneLoader.Load(_nextSceneName);
            //     return;
            // }
            // [기존 직행 경로] 실계정은 닉네임 선행 조건/인증 처리를 그대로 유지한다.
            // SceneLoader.Load 가 내부에서 로딩 인디케이터를 자동 표시한다.
            SceneLoader.Load(_nextSceneName);
        }

        // [2026-12-23 비활성화] 게스트 로비 진입 중 계정이 바뀌지 않았는지 보던 확인.
        // private bool IsGuestEntryCurrent(int version, string firebaseOwner, string ugsOwner)
        // {
        //     if (this == null || version != _guestEntryVersion || _authService == null ||
        //         !_authService.IsLoggedIn || !_authService.IsAnonymous ||
        //         _authService.FirebaseUID != firebaseOwner) return false;
        //     if (Unity.Services.Core.UnityServices.State != Unity.Services.Core.ServicesInitializationState.Initialized)
        //         return ugsOwner == null;
        //     var auth = Unity.Services.Authentication.AuthenticationService.Instance;
        //     return ugsOwner == null ? !auth.IsSignedIn : auth.IsSignedIn && auth.PlayerId == ugsOwner;
        // }

        /// <summary>
        /// 로딩 인디케이터 표시 토글.
        /// 로딩 인디케이터는 전역 UIManager로 이동했으므로, 이 메서드는 UIManager에 위임한다.
        /// (EmailLoginView 등 기존 호출부가 이 시그니처를 그대로 사용하므로 메서드는 유지한다.)
        /// UIManager.Instance가 null일 수 있는 개발 중 직접 진입 상황을 대비해 ?. 로 안전 처리한다.
        /// </summary>
        public void ShowLoading(bool show, string message = "")
        {
            UIManager.Instance?.ShowLoading(show, message);
        }
    }
}
