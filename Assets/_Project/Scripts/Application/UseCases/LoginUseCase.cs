// ============================================================================
// LoginUseCase.cs
// 로그인 흐름을 조율하는 Application 레이어 클래스.
//
// 역할:
//   - 익명 / Google / 이메일 3가지 로그인 흐름을 통합 API 로 제공
//   - Firebase 로그인 결과를 LoginResult enum 으로 표준화
//   - UGS 브릿지(실계정: Firebase ID Token → UGS OIDC / 익명: UGS 익명 로그인) 수행
//   - 이메일 인증 상태 확인 / 인증 메일 발송 / 비밀번호 재설정 메일 발송
//
// 의존성:
//   - IAuthenticationService (Application) — 사용자 상태와 인증 작업의 계약
//   - IUgsAuthenticationService (Application) — UGS 초기화·세션·인증 작업의 계약
//
// 주의:
//   - 본 클래스는 Firebase SDK 네임스페이스를 직접 import 하지 않는다.
//     인증 서비스 구현체가 Firebase SDK 호출을 담당하고, 본 클래스는 인터페이스를 사용한다.
//   - UGS(Unity Gaming Services) SDK 호출도 주입받은 계약을 통해 수행한다.
//     로그인 분기·실패 처리·로그는 본 클래스가 담당하고, 구현체는 SDK 작업만 전달한다.
//
// Application 레이어 — Task 기반 인증 흐름. 외부 SDK 작업은 주입받은 계약으로 호출.
// ============================================================================

using System;
using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>
    /// 로그인 결과 코드.
    /// View 측이 결과별 다음 화면 분기에 사용한다.
    /// </summary>
    public enum LoginResult
    {
        /// <summary>로그인 성공 + 후속 단계(UGS 브릿지) 진행 가능.</summary>
        Success,
        /// <summary>로그인은 성공했으나 이메일 인증이 완료되지 않아 차단됨. 인증 화면으로 이동 필요.</summary>
        NeedsEmailVerification,
        /// <summary>로그인 실패 (자격증명 오류 / 네트워크 오류 등).</summary>
        Failed
    }

    public enum AutoLoginResult
    {
        NoSession,
        Success,
        NeedsEmailVerification,
        Failed,
        // [2026-12-17 로그인 인터넷 없음 안내] UGS 연결이 인터넷 문제로 실패했다.
        //   호출부(LoginBootstrapper)는 Tap to Start 대신 네트워크 오류 팝업을 띄우고, 확인 시 다시 시도한다.
        NetworkUnavailable
    }

    /// <summary>
    /// 로그인 흐름 조율 UseCase.
    /// View → UseCase → IAuthenticationService 흐름의 중간 레이어.
    /// </summary>
    public class LoginUseCase
    {
        // ====================================================================
        // 의존성
        // ====================================================================

        private readonly IAuthenticationService _authService;
        private readonly IUgsAuthenticationService _ugsAuthenticationService;

        /// <summary>마지막으로 발생한 인증 예외. View 측에서 메시지 조회용.</summary>
        public AuthException LastError { get; private set; }

        /// <summary>이번 Bridge가 정상 완료되었는지 여부. 게스트 표시 이름 준비의 쓰기 선행 조건이다.</summary>
        public bool LastUgsBridgeSucceeded { get; private set; }

        /// <summary>
        /// 마지막 UGS 브릿지 실패가 인터넷 연결 문제(연결 실패 · 시간 초과)였는지.
        /// 브릿지가 성공했거나 다른 원인으로 실패했으면 false.
        /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 3-2]
        /// </summary>
        public bool LastUgsBridgeFailedByNetwork { get; private set; }

        // 인터넷 원인 실패 시 화면에 보이는 문구. FirebaseAuthService 의 NetworkError 문구와 같다
        // (AuthSystemRules 「오류 처리」 규칙 1 원문).
        private const string NetworkErrorMessage = "네트워크 설정을 확인하고 다시 시도하세요.";

        // ====================================================================
        // 공개 상태 프로퍼티 (인증 서비스에 위임)
        // ====================================================================

        /// <summary>현재 Firebase 로그인 상태.</summary>
        public bool IsLoggedIn => _authService.IsLoggedIn;

        /// <summary>현재 사용자가 익명 계정인지 여부.</summary>
        public bool IsAnonymous => _authService.IsAnonymous;

        /// <summary>현재 Firebase UID.</summary>
        public string FirebaseUID => _authService.FirebaseUID;

        /// <summary>현재 사용자 이메일.</summary>
        public string Email => _authService.Email;

        /// <summary>현재 사용자 표시 이름.</summary>
        public string DisplayName => _authService.DisplayName;

        /// <summary>현재 사용자의 이메일 인증 완료 여부.</summary>
        public bool IsEmailVerified => _authService.IsEmailVerified;

        // ====================================================================
        // 생성자
        // ====================================================================

        /// <summary>
        /// 의존성을 외부에서 주입받는다 — LoginBootstrapper 에서 생성/주입.
        /// </summary>
        /// <param name="authService">현재 사용자 상태와 Firebase 인증 작업의 계약.</param>
        /// <param name="ugsAuthenticationService">UGS 초기화·세션·인증 작업의 계약.</param>
        public LoginUseCase(IAuthenticationService authService, IUgsAuthenticationService ugsAuthenticationService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _ugsAuthenticationService = ugsAuthenticationService ?? throw new ArgumentNullException(nameof(ugsAuthenticationService));
        }

        // ====================================================================
        // 자동 로그인 (세션 복원)
        // ====================================================================

        /// <summary>
        /// 앱 시작 시 Firebase 세션이 남아있는지 확인한다.
        /// 세션이 유효하면 UGS 브릿지까지 자동 수행한다.
        /// </summary>
        /// <returns>자동 로그인 결과.</returns>
        public async Task<AutoLoginResult> TryAutoLoginAsync()
        {
            if (!_authService.IsLoggedIn)
            {
                GameLog.Dev.Info("Auth", nameof(LoginUseCase), "자동 로그인: 세션 없음");
                return AutoLoginResult.NoSession;
            }

            try
            {
                if (!_authService.IsAnonymous &&
                    !string.IsNullOrWhiteSpace(_authService.Email) &&
                    !_authService.IsEmailVerified)
                {
                    GameLog.Dev.Info("Auth", nameof(LoginUseCase), "자동 로그인: 이메일 미인증 계정 — 인증 대기 필요");
                    return AutoLoginResult.NeedsEmailVerification;
                }

                // UID 는 개인 식별자라 원본 대신 해시를 남긴다 (LogRules.md 1.6).
                // 바로 아래 BridgeToUGSAsync 에는 원본 UID 를 그대로 넘긴다 — 해시는 로그 표시용일 뿐이다.
                GameLog.Dev.Info("Auth", nameof(LoginUseCase), "자동 로그인: 세션 발견 — UGS 브릿지 진행",
                                 $"Uid={GameLog.HashId(_authService.FirebaseUID)}");

                // UGS 브릿지 성공 여부를 받아 둔다. false 여도 로그인 자체는 성공 처리(규칙 3).
                bool bridged = await BridgeToUGSAsync(_authService.FirebaseUID);
                // [2026-12-17] 인터넷 원인 실패는 성공으로 넘기지 않는다 — 빈 프로필로 「첫 로그인」 오판을 막는다.
                if (StopForNetworkFailure(bridged, "AutoLogin"))
                    return AutoLoginResult.NetworkUnavailable;
                return AutoLoginResult.Success;
            }
            catch (Exception e)
            {
                GameLog.Ops.Error(LogEvent.UgsBridgeUnhandledException, "Auth", nameof(LoginUseCase),
                                  "자동 로그인 중 UGS 브릿지 실패", e);
                return AutoLoginResult.Failed;
            }
        }

        // ====================================================================
        // 익명 로그인
        // ====================================================================

        /// <summary>
        /// 익명 계정으로 로그인한 후 UGS 브릿지까지 수행한다.
        /// </summary>
        public async Task<LoginResult> SignInAnonymouslyAsync()
        {
            LastError = null;
            try
            {
                string uid = await _authService.SignInAnonymouslyAsync();

                // UGS 미연결이어도 로그인은 성공으로 처리(규칙 3) — 경고만 남긴다.
                bool bridged = await BridgeToUGSAsync(uid);
                // [2026-12-17] 인터넷 원인 실패는 Firebase 인터넷 오류와 같은 모양(NetworkError)으로 알린다.
                //   화면(View)의 기존 「NetworkError → 네트워크 오류 팝업 · 현재 화면 유지」 분기를 그대로 탄다.
                if (StopForNetworkFailure(bridged, "Anonymous"))
                {
                    LastError = new AuthException(AuthErrorReason.NetworkError, NetworkErrorMessage);
                    return LoginResult.Failed;
                }
                return LoginResult.Success;
            }
            catch (AuthException e)
            {
                LastError = e;
                return LoginResult.Failed;
            }
        }

        // ====================================================================
        // Google 로그인
        // ====================================================================

        /// <summary>
        /// Google 계정으로 로그인한 후 UGS 브릿지까지 수행한다.
        /// </summary>
        public async Task<LoginResult> SignInWithGoogleAsync()
        {
            LastError = null;
            try
            {
                string uid = await _authService.SignInWithGoogleAsync();

                // UGS 미연결이어도 로그인은 성공으로 처리(규칙 3) — 경고만 남긴다.
                bool bridged = await BridgeToUGSAsync(uid);
                // [2026-12-17] 인터넷 원인 실패는 Firebase 인터넷 오류와 같은 모양(NetworkError)으로 알린다.
                //   화면(View)의 기존 「NetworkError → 네트워크 오류 팝업 · 현재 화면 유지」 분기를 그대로 탄다.
                if (StopForNetworkFailure(bridged, "Google"))
                {
                    LastError = new AuthException(AuthErrorReason.NetworkError, NetworkErrorMessage);
                    return LoginResult.Failed;
                }
                return LoginResult.Success;
            }
            catch (AuthException e)
            {
                LastError = e;
                return LoginResult.Failed;
            }
        }

        // ====================================================================
        // 이메일 로그인 / 회원가입
        // ====================================================================

        /// <summary>
        /// 이메일 + 비밀번호로 로그인한다.
        /// 이메일 인증이 완료되지 않은 계정은 NeedsEmailVerification 반환 (로그인 차단).
        /// </summary>
        public async Task<LoginResult> SignInWithEmailAsync(string email, string password)
        {
            LastError = null;
            try
            {
                string uid = await _authService.SignInWithEmailAsync(email, password);

                // 이메일 인증이 안된 경우 즉시 로그아웃하지 않고 NeedsEmailVerification 만 반환.
                // 호출자(View)가 EmailVerifyView 로 이동하여 인증 메일 재발송/완료 확인을 진행할 수 있도록.
                if (!_authService.IsEmailVerified)
                {
                    GameLog.Dev.Info("Auth", nameof(LoginUseCase), "이메일 미인증 계정 — NeedsEmailVerification 반환");
                    return LoginResult.NeedsEmailVerification;
                }

                // UGS 미연결이어도 로그인은 성공으로 처리(규칙 3) — 경고만 남긴다.
                bool bridged = await BridgeToUGSAsync(uid);
                // [2026-12-17] 인터넷 원인 실패는 Firebase 인터넷 오류와 같은 모양(NetworkError)으로 알린다.
                //   화면(View)의 기존 「NetworkError → 네트워크 오류 팝업 · 현재 화면 유지」 분기를 그대로 탄다.
                if (StopForNetworkFailure(bridged, "Email"))
                {
                    LastError = new AuthException(AuthErrorReason.NetworkError, NetworkErrorMessage);
                    return LoginResult.Failed;
                }
                return LoginResult.Success;
            }
            catch (AuthException e)
            {
                LastError = e;
                return LoginResult.Failed;
            }
        }

        /// <summary>
        /// 이메일 회원가입을 수행한다.
        /// 성공 시 자동으로 인증 메일이 발송된다 (FirebaseAuthService 내부 처리).
        /// 회원가입 직후의 사용자는 이메일 미인증 상태이므로, View 는 곧바로
        /// EmailVerifyView 로 이동해야 한다(UGS 브릿지는 인증 완료 후 진행).
        /// </summary>
        public async Task<LoginResult> SignUpWithEmailAsync(string email, string password, string displayName)
        {
            LastError = null;
            try
            {
                await _authService.SignUpWithEmailAsync(email, password, displayName);

                // 회원가입 직후 자동 로그인 상태 — 곧바로 인증 메일 발송.
                await _authService.SendEmailVerificationAsync();
                return LoginResult.NeedsEmailVerification;
            }
            catch (AuthException e)
            {
                LastError = e;
                return LoginResult.Failed;
            }
        }

        /// <summary>
        /// 인증 메일 재발송. EmailVerifyView 의 "재발송" 버튼에서 호출.
        /// </summary>
        public async Task<bool> SendEmailVerificationAsync()
        {
            LastError = null;
            try
            {
                await _authService.SendEmailVerificationAsync();
                return true;
            }
            catch (AuthException e)
            {
                LastError = e;
                return false;
            }
        }

        /// <summary>
        /// 이메일 인증 완료 여부를 Firebase 서버에 재쿼리한다.
        /// 완료된 경우 자동으로 UGS 브릿지를 수행한다.
        /// </summary>
        /// <returns>인증 완료 + UGS 브릿지 성공 시 true.</returns>
        public async Task<bool> CheckEmailVerifiedAsync()
        {
            LastError = null;
            try
            {
                bool verified = await _authService.CheckEmailVerifiedAsync();
                if (!verified) return false;

                // 인증 완료 → UGS 브릿지까지 진행.
                // UGS 미연결이어도 인증 완료 흐름 자체는 성공으로 처리(규칙 3) — 경고만 남긴다.
                bool bridged = await BridgeToUGSAsync(_authService.FirebaseUID);
                // [2026-12-17] 인터넷 원인 실패는 false + LastError(NetworkError)로 알린다.
                //   EmailVerifyView 는 LastError 가 있으면 「미인증」 문구 대신 ShowError(팝업)로 간다.
                if (StopForNetworkFailure(bridged, "EmailVerified"))
                {
                    LastError = new AuthException(AuthErrorReason.NetworkError, NetworkErrorMessage);
                    return false;
                }
                return true;
            }
            catch (AuthException e)
            {
                LastError = e;
                return false;
            }
            catch (Exception e)
            {
                GameLog.Ops.Error(LogEvent.UgsBridgeUnhandledException, "Auth", nameof(LoginUseCase),
                                  "이메일 인증 확인 중 UGS 브릿지 실패", e);
                return false;
            }
        }

        /// <summary>
        /// 비밀번호 재설정 메일을 발송한다.
        /// 보안상 가입되지 않은 이메일에도 동일하게 성공 처리한다(이메일 존재 여부 노출 방지).
        /// </summary>
        public async Task<bool> SendPasswordResetEmailAsync(string email)
        {
            LastError = null;
            try
            {
                await _authService.SendPasswordResetEmailAsync(email);
                return true;
            }
            catch (AuthException e)
            {
                // AuthSystemRules.md 규칙: 가입되지 않은 이메일도 동일 메시지("이메일을 확인하세요")
                //   → 호출자(View)가 LastError 무시하고 항상 성공 메시지를 표시.
                LastError = e;
                return false;
            }
        }

        public async Task<bool> DeleteCurrentUnverifiedEmailUserAsync()
        {
            LastError = null;

            if (!_authService.IsLoggedIn)
                return true;

            if (_authService.IsEmailVerified)
            {
                LastError = new AuthException(
                    AuthErrorReason.Unknown,
                    "이미 인증이 완료된 계정은 가입 취소로 삭제할 수 없습니다.");
                return false;
            }

            try
            {
                await _authService.DeleteCurrentUserAsync();
                return true;
            }
            catch (AuthException e)
            {
                LastError = e;
                return false;
            }
        }

        // ====================================================================
        // 로그아웃
        // ====================================================================

        /// <summary>
        /// Firebase 세션을 종료한다.
        /// 호출자(ProfileView)는 이후 SceneManager.LoadScene("Login") 으로 이동해야 한다.
        /// </summary>
        public async Task SignOutAsync()
        {
            // 앱 재실행/자동 로그인과 구분되는 명시적 로그아웃이다.
            // 익명 계정은 여기서만 자격을 지워 다음 익명 로그인이 새 게스트가 되게 한다.
            bool leavingAnonymous = _authService.IsAnonymous;
            try
            {
                _ugsAuthenticationService.SignOutCurrentSession(leavingAnonymous);
            }
            catch (Exception e)
            {
                // 새 게스트를 보장할 수 없으면 Firebase만 먼저 로그아웃하지 않는다.
                // 이 예외는 기존 ProfileView의 최종 catch가 기록하고 사용자에게 안내한다.
                if (leavingAnonymous) throw;
                GameLog.Ops.Warn(LogEvent.UgsSignOutFailed, "Auth", nameof(LoginUseCase),
                                 "UGS SignOut 실패 — 이전 계정 세션이 남을 수 있다", e);
            }

            await _authService.SignOutAsync();
        }

        // ====================================================================
        // UGS 브릿지
        // ====================================================================

        /// <summary>
        /// Firebase 계정을 UGS PlayerId 와 연결한다(OIDC Bridge).
        /// 로그인 방식(익명/Google/이메일) 과 무관하게 동일하게 호출되는 후속 단계지만,
        /// 계정 종류에 따라 내부 처리가 두 갈래로 나뉜다.
        ///
        /// 1) 실계정(Google / 이메일):
        ///    Firebase 가 발급한 ID Token(JWT)을 UGS OIDC Provider("oidc-firebase")에 전달한다.
        ///    동일 Firebase 계정이면 기기를 바꿔도 항상 같은 UGS PlayerId 가 반환되므로,
        ///    랭킹·재화 등 계정 귀속 데이터를 안전하게 저장할 수 있다.
        ///    (AuthSystemRules.md — UGS 연결 규칙 2)
        ///
        /// 2) 익명 계정(Anonymous):
        ///    익명 Firebase 계정은 기기 종속이라 다기기 일관성이 애초에 불필요하고,
        ///    OIDC Provider 가 익명 토큰을 식별 주체로 인정하지 않으므로
        ///    기존대로 UGS 익명 로그인을 사용한다.
        ///    (AuthSystemRules.md — UGS 연결 규칙 3)
        ///
        /// UGS 연결 실패 시: 멀티플레이 기능만 제한되며, 로그인 자체는 성공으로 처리.
        ///   (AuthSystemRules.md 오류 처리 규칙 3 — UGS 실패가 로그인 차단으로 이어지지 않도록)
        ///
        /// 유니티 초급 개발자를 위한 안내:
        ///   - "OIDC(OpenID Connect)" 는 "한 서비스(Firebase)의 로그인 증명을
        ///     다른 서비스(UGS)가 그대로 신뢰하게 해 주는 표준 규약" 이다.
        ///   - 우리는 Firebase ID Token 을 UGS 에 보여 주고 "이 사람 Firebase 가 보증해" 라고 알려,
        ///     UGS 가 같은 사람에게 항상 같은 PlayerId 를 주도록 만든다.
        /// </summary>
        /// <param name="firebaseUID">
        /// 로그인된 사용자의 Firebase UID. 비어 있으면 로그인되지 않은 상태로 간주해 즉시 반환한다.
        /// (실제 인증에 쓰이는 값은 ID Token 이며, UID 는 유효성 가드 + 로그용으로만 사용)
        /// </param>
        /// <returns>
        /// UGS 브릿지 성공 여부(true = UGS 연결 성공 / false = 미연결).
        ///
        /// 유니티 초급 개발자를 위한 안내:
        ///   - 예전에는 이 메서드가 값을 돌려주지 않아(Task), 호출한 쪽에서
        ///     "UGS 연결이 됐는지" 전혀 알 수 없었다.
        ///   - UGS 연결 실패는 로그인 자체를 막지 않으므로(예외를 위로 던지지 않음),
        ///     성공/실패를 구분하려면 반드시 반환값으로 알려 줘야 한다.
        ///   - 그래서 bool 을 반환하도록 바꿔, 호출부가 false 일 때
        ///     "멀티플레이는 제한될 수 있음" 같은 경고를 남길 수 있게 했다.
        ///   - 단, false 라도 로그인 흐름 자체는 계속 성공으로 진행한다
        ///     (AuthSystemRules.md 오류 처리 규칙 3).
        ///   - [2026-12-17] 예외: 실패 원인이 인터넷 연결 문제면 LastUgsBridgeFailedByNetwork 가 true 가 되고,
        ///     로그인 메서드들은 성공 대신 「인터넷 없음」 결과를 돌려준다(오류 처리 규칙 1).
        /// </returns>
        public async Task<bool> BridgeToUGSAsync(string firebaseUID)
        {
            LastUgsBridgeSucceeded = false;
            LastUgsBridgeFailedByNetwork = false;
            if (string.IsNullOrWhiteSpace(firebaseUID))
            {
                GameLog.Ops.Error(LogEvent.UgsBridgeMissingFirebaseUid, "Auth", nameof(LoginUseCase),
                                  "BridgeToUGSAsync 호출 계약 위반 — firebaseUID 가 비어 있다");
                return false;
            }

            try
            {
                // UGS 초기화 (멱등성 — 이미 초기화되어 있으면 즉시 반환)
                if (!_ugsAuthenticationService.IsInitialized)
                {
                    GameLog.Dev.Info("Auth", nameof(LoginUseCase), "UGS 초기화 시작");
                    await _ugsAuthenticationService.InitializeAsync();
                }

                // 이전 세션이 남아 있다면 정리 — 다른 Firebase 계정으로 재바인딩되는 경우 대비.
                // (예: 익명 → 로그아웃 → 다른 Google 계정으로 로그인하는 흐름)
                if (_ugsAuthenticationService.IsSignedIn)
                {
                    _ugsAuthenticationService.SignOut();
                }

                if (_authService.IsAnonymous)
                {
                    // [익명 계정] OIDC 식별 주체가 없으므로 기존 익명 로그인 유지.
                    GameLog.Dev.Info("Auth", nameof(LoginUseCase), "익명 계정 — UGS 익명 로그인 수행");
                    await _ugsAuthenticationService.SignInAnonymouslyAsync();
                }
                else
                {
                    // [실계정] Firebase ID Token 을 UGS OIDC Provider 에 전달 → PlayerId 1:1 연결.
                    //   "oidc-firebase" 는 UGS Dashboard 에 등록한 Provider 이름이며,
                    //   UGS 규약상 OIDC Provider 이름은 "oidc-" 접두사로 시작해야 한다.
                    //   토큰은 캐시 우선(false)으로 발급 — 만료 임박 시 Firebase SDK 가 자동 갱신한다.
                    GameLog.Dev.Info("Auth", nameof(LoginUseCase), "실계정 — Firebase ID Token 으로 UGS OIDC 브릿지 수행");
                    string firebaseToken = await _authService.GetIdTokenAsync(false);
                    await _ugsAuthenticationService.SignInWithOpenIdConnectAsync(
                        "oidc-firebase",
                        firebaseToken);
                }

                // PlayerId 는 개인 식별자라 원본 대신 해시를 남긴다 (LogRules.md 1.6).
                GameLog.Dev.Info("Auth", nameof(LoginUseCase), "UGS 브릿지 완료",
                                 $"PlayerId={GameLog.HashId(_ugsAuthenticationService.PlayerId)}");

                // 익명/OIDC 어느 경로든 위 로그인이 예외 없이 끝났으면 UGS 연결 성공.
                LastUgsBridgeSucceeded = true;
                return true;
            }
            catch (Exception e)
            {
                // 호출부가 "UGS 미연결" 을 인지할 수 있도록 false 를 반환한다.
                // [2026-12-17] 실패 원인을 가른다(Plan 3-2).
                //   - 인터넷 원인: 호출부가 로그인을 멈추고 네트워크 오류 안내를 띄운다(오류 처리 규칙 1).
                //   - 그 밖의 원인: 종전대로 로그인은 성공 처리된다(오류 처리 규칙 3).
                LastUgsBridgeFailedByNetwork = IsNetworkCause(e);
                // [이전] GameLog.Ops.Warn(LogEvent.UgsBridgeFailed, "Auth", nameof(LoginUseCase),
                //                         "UGS 브릿지 실패 — 멀티플레이 제한. 로그인은 성공 처리된다", e);
                GameLog.Ops.Warn(LogEvent.UgsBridgeFailed, "Auth", nameof(LoginUseCase),
                                 LastUgsBridgeFailedByNetwork
                                     ? "UGS 브릿지 실패 — 인터넷 연결 문제. 로그인을 멈추고 안내한다"
                                     : "UGS 브릿지 실패 — 멀티플레이 제한. 로그인은 성공 처리된다",
                                 e,
                                 $"Cause={(LastUgsBridgeFailedByNetwork ? "Network" : "Other")}");
                return false;
            }
        }

        /// <summary>
        /// 브릿지 실패가 인터넷 연결 문제인지 판정한다.
        ///   - Firebase ID Token 발급 단계: FirebaseAuthService 가 인터넷 오류를 AuthException(NetworkError)로 바꿔 던진다.
        ///   - UGS 초기화 · 로그인 단계: SDK 예외 판정은 IUgsAuthenticationService 구현체가 한다.
        /// </summary>
        private bool IsNetworkCause(Exception e)
        {
            if (e is AuthException authError && authError.Reason == AuthErrorReason.NetworkError)
                return true;
            try
            {
                return _ugsAuthenticationService.IsNetworkFailure(e);
            }
            catch (Exception)
            {
                // 판정 자체가 실패하면 종전 동작(규칙 3, 성공 처리)으로 둔다 — 판정 때문에 로그인이 막히지 않게.
                return false;
            }
        }

        /// <summary>
        /// 브릿지 결과를 받아, 인터넷 원인 실패면 true(호출부가 로그인을 멈춤)를 돌려준다.
        /// 그 밖의 실패는 종전 경고를 남기고 false(로그인 계속)를 돌려준다.
        /// </summary>
        /// <param name="bridged">BridgeToUGSAsync 반환값.</param>
        /// <param name="path">로그 구분용 로그인 경로(AutoLogin · Anonymous · Google · Email · EmailVerified).</param>
        private bool StopForNetworkFailure(bool bridged, string path)
        {
            if (bridged) return false;

            // [진단] Plan 6절 T1 · T4 · T5 — 테스트 뒤 존속 여부를 사용자가 정한다.
            GameLog.Dev.Info("Auth", nameof(LoginUseCase), "[LOGIN-OFFLINE] BridgeFailed",
                             "Diag=login-offline-notice, DiagRev=1, " +
                             $"Path={path}, Cause={(LastUgsBridgeFailedByNetwork ? "Network" : "Other")}");

            if (LastUgsBridgeFailedByNetwork)
                return true;

            GameLog.Dev.Warn("Auth", nameof(LoginUseCase), "UGS 미연결 — 멀티플레이 기능이 제한될 수 있다",
                              $"Path={path}");
            return false;
        }
    }
}
