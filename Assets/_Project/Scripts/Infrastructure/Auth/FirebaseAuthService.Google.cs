// ============================================================================
// FirebaseAuthService.Google.cs
// Google Play Games 로그인과 익명 계정의 Google 연동 흐름을 모아 둔다.
// 초기화와 공통 상태는 FirebaseAuthService.cs의 같은 partial 클래스에서 공유한다.
// ============================================================================

using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
#if UNITY_ANDROID
using GooglePlayGames;
#endif
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    public partial class FirebaseAuthService
    {
        // ====================================================================
        // Google 로그인
        // ====================================================================

        /// <summary>
        /// Google Play Games → Firebase 로 이어지는 로그인 흐름.
        /// 1) Google Play Games 플러그인으로 Google 사용자 인증
        /// 2) Server Auth Code 발급 (Firebase 에게 보낼 자격증명 토큰)
        /// 3) PlayGamesAuthProvider 로 Firebase Credential 생성
        /// 4) Firebase 에 Credential 로 로그인 → Firebase UID 획득
        /// </summary>
        /// <returns>발급된 Firebase UID.</returns>
        public async Task<string> SignInWithGoogleAsync()
        {
            EnsureInitialized();

            // 1) Google Play Games 인증 → 2) Server Auth Code 획득
            //    GPGS 콜백은 비동기 콜백 기반이므로, TaskCompletionSource 로 async/await 화한다.
            string serverAuthCode = await RequestGoogleServerAuthCodeAsync();

            if (string.IsNullOrEmpty(serverAuthCode))
            {
                throw new AuthException(AuthErrorReason.GoogleSignInCancelled,
                    "Google 로그인이 취소되었거나 인증 코드 발급에 실패했습니다.");
            }

            try
            {
                // 3) Firebase 자격증명 생성
                Credential credential = PlayGamesAuthProvider.GetCredential(serverAuthCode);

                // 4) Firebase 에 Credential 로 로그인
                // SignInWithCredentialAsync 는 이 SDK 버전에서 FirebaseUser 를 반환한다.
                // (SignInAnonymouslyAsync 등 다른 메서드는 AuthResult 반환 — 버전별 차이)
                FirebaseUser user = await _auth.SignInWithCredentialAsync(credential);

                // UID 는 개인 식별자라 원본 대신 해시를 남긴다 (LogRules.md 1.6).
                GameLog.Dev.Info("Auth", nameof(FirebaseAuthService), "Google 로그인 성공",
                                 $"Uid={GameLog.HashId(user.UserId)}, DisplayName={user.DisplayName}");
                return user.UserId;
            }
            catch (FirebaseException e)
            {
                throw ConvertException(e, "Google 로그인");
            }
        }

        /// <summary>
        /// Google Play Games 플러그인으로부터 Server Auth Code 를 발급받는다.
        /// 콜백 기반 API 를 Task 로 감싸 async/await 에서 사용할 수 있도록 한다.
        /// </summary>
        /// <returns>Server Auth Code. 실패/취소 시 빈 문자열.</returns>
        private Task<string> RequestGoogleServerAuthCodeAsync()
        {
            // TaskCompletionSource: 콜백 결과를 Task 의 결과로 전달하기 위한 표준 헬퍼.
#if !UNITY_ANDROID
            GameLog.Dev.Warn("Auth", nameof(FirebaseAuthService), "Google Play Games 로그인은 Android 에서만 지원된다");
            return Task.FromResult(string.Empty);
#else
            // [2026-12-22 뮤즈 발견 7-C] 예전에는 GPGS 콜백을 시간 제한 없이 기다려서, 콜백이 오지 않으면
            //   로그인 화면 · 프로필 연동 버튼이 로딩 상태로 영원히 멈췄다. 이제 단계마다 제한 시간을 둔다.
            //   Task: Assets/_Project/Docs/_Tasks/2026-12-22/00_19_muse-findings-fixes/Plan.md 7-C (D4 추천안).
            return RequestGoogleServerAuthCodeWithTimeoutAsync();
#endif
        }

#if UNITY_ANDROID
        /// <summary>
        /// [2026-12-22] 계정 선택(사용자가 화면에서 고르는 단계) 제한 시간(초).
        /// 사람이 계정을 고르는 시간까지 포함하므로 넉넉히 둔다(사용자 결정 D4: 120초).
        /// </summary>
        private const int GpgsSignInTimeoutSec = 120;

        /// <summary>
        /// [2026-12-22] Server Auth Code 발급(화면 없이 서버와 통신하는 단계) 제한 시간(초, 사용자 결정 D4: 20초).
        /// </summary>
        private const int GpgsServerAuthCodeTimeoutSec = 20;

        /// <summary>
        /// GPGS 인증 → Server Auth Code 발급을 단계별 제한 시간 안에서 기다린다.
        /// 제한을 넘기면 빈 문자열을 돌려준다 — 호출자는 「Google 로그인 취소」와 같은 안내를 띄운다.
        ///
        /// 유니티 초급 개발자를 위한 안내:
        ///   - Task.WhenAny(작업, Task.Delay(제한)) 는 "둘 중 먼저 끝나는 쪽"을 돌려준다.
        ///     Delay 가 먼저 끝나면 시간 초과다. 늦게 도착한 콜백은 TrySetResult 가 무시한다.
        ///   - 같은 패턴을 PlayAppUpdate.cs · InternetReachabilityProbe.cs 에서도 쓴다.
        /// </summary>
        /// <returns>Server Auth Code. 실패/취소/시간 초과 시 빈 문자열.</returns>
        private async Task<string> RequestGoogleServerAuthCodeWithTimeoutAsync()
        {
            // RunContinuationsAsynchronously: 콜백 안에서 TrySetResult 할 때 await 뒤 코드가
            //   콜백 스레드에서 바로 이어 달리지 않게 한다(콜백 안에서 다음 단계를 부르는 구조라 안전하게).
            var signInTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            // [2026-12-22 두 브랜치 합침 — release-prep-1222 의 콜백 예외 대비를 함께 넣는다]
            //   콜백(람다) 안에서 예외가 나면 예외는 GPGS 플러그인 쪽으로 날아가고 기다림이 끝나지 않는다.
            //   시간 제한이 결국 풀어 주지만 최대 120초를 기다리게 되므로, 예외는 그 자리에서 실패로 끝낸다.
            //   예: RequestServerSideAccess 는 web client ID 가 설정되지 않았으면 InvalidOperationException 을
            //   던진다(GPGS AndroidClient — release-prep-1222 조사).
            //   이벤트 키는 기존 GooglePlayGamesAuthFailed, 예외로 끝났다는 사실은 Reason=CallbackException 으로 가른다.

            // 1) GPGS 인증 (사용자가 Google 계정을 선택 / 자동 선택)
            try
            {
                PlayGamesPlatform.Instance.ManuallyAuthenticate(signInStatus =>
                {
                    try
                    {
                        if (signInStatus != GooglePlayGames.BasicApi.SignInStatus.Success)
                        {
                            GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                             "GPGS 인증 실패", $"Stage=SignIn, Status={signInStatus}");
                            signInTcs.TrySetResult(false);
                            return;
                        }
                        signInTcs.TrySetResult(true);
                    }
                    catch (System.Exception e)
                    {
                        GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                         "GPGS 인증 콜백 예외 — 실패로 처리한다", e,
                                         "Stage=SignIn, Reason=CallbackException");
                        signInTcs.TrySetResult(false);
                    }
                });
            }
            catch (System.Exception e)
            {
                // ManuallyAuthenticate 호출 자체가 던진 예외 — 실패로 끝낸다.
                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                 "GPGS 인증 호출 예외 — 실패로 처리한다", e,
                                 "Stage=SignIn, Reason=CallbackException");
                return string.Empty;
            }

            if (!await CompletesWithinAsync(signInTcs.Task, GpgsSignInTimeoutSec, "SignIn"))
                return string.Empty;
            if (!signInTcs.Task.Result)
                return string.Empty;

            // 2) Server Auth Code 발급 요청 — 계정 선택이 제한 시간 안에 성공했을 때만 부른다
            //    (시간 초과 뒤 늦게 성공한 인증으로는 요청하지 않는다).
            //    forceRefreshToken: true → 매번 새 토큰을 발급 (서버 측 안전성 위해 권장)
            var codeTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                PlayGamesPlatform.Instance.RequestServerSideAccess(
                    forceRefreshToken: true,
                    authCode =>
                    {
                        try
                        {
                            if (string.IsNullOrEmpty(authCode))
                            {
                                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                                 "GPGS Server Auth Code 발급 실패", "Stage=ServerAuthCode");
                                codeTcs.TrySetResult(string.Empty);
                            }
                            else
                            {
                                GameLog.Dev.Info("Auth", nameof(FirebaseAuthService), "GPGS Server Auth Code 발급 성공");
                                codeTcs.TrySetResult(authCode);
                            }
                        }
                        catch (System.Exception e)
                        {
                            GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                             "GPGS Server Auth Code 콜백 예외 — 실패로 처리한다", e,
                                             "Stage=ServerAuthCode, Reason=CallbackException");
                            codeTcs.TrySetResult(string.Empty);
                        }
                    });
            }
            catch (System.Exception e)
            {
                // RequestServerSideAccess 호출 자체가 던진 예외(예: web client ID 미설정) — 실패로 끝낸다.
                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                                 "GPGS Server Auth Code 요청 예외 — 실패로 처리한다", e,
                                 "Stage=ServerAuthCode, Reason=CallbackException");
                return string.Empty;
            }

            if (!await CompletesWithinAsync(codeTcs.Task, GpgsServerAuthCodeTimeoutSec, "ServerAuthCode"))
                return string.Empty;
            return codeTcs.Task.Result ?? string.Empty;
        }

        /// <summary>
        /// task 가 limitSec 안에 끝나면 true. 넘기면 운영 Warn 을 남기고 false.
        /// </summary>
        private static async Task<bool> CompletesWithinAsync(Task task, int limitSec, string stage)
        {
            Task finished = await Task.WhenAny(task, Task.Delay(limitSec * 1000));
            if (finished == task) return true;

            GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
                             "GPGS 응답 시간 초과 — 로그인 취소와 같은 안내로 돌아간다",
                             $"Stage=Timeout, Step={stage}, LimitSec={limitSec}");
            // 진단 로그(임시 — 사용자 테스트 통과 뒤 삭제). Plan 「테스트 항목 ↔ 진단 로그」 T8.
            GameLog.Dev.Info("Auth", nameof(FirebaseAuthService), "[MUSE-1222] GpgsTimeout",
                             $"Stage={stage}, LimitSec={limitSec}");
            return false;
        }

        // [2026-12-22 이전 본문 — 비활성화] 시간 제한 없이 콜백만 기다리던 원래 구현이다.
        //   위 RequestGoogleServerAuthCodeWithTimeoutAsync 가 같은 순서(인증 → 코드 발급)를 제한 시간 안에서 한다.
        //   사용자 테스트 통과 뒤 지운다(WORKFLOW [4] 기존 로직 제거 규칙).
        // var tcs = new TaskCompletionSource<string>();
        // PlayGamesPlatform.Instance.ManuallyAuthenticate(signInStatus =>
        // {
        //     if (signInStatus != GooglePlayGames.BasicApi.SignInStatus.Success)
        //     {
        //         GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
        //                          "GPGS 인증 실패", $"Stage=SignIn, Status={signInStatus}");
        //         tcs.TrySetResult(string.Empty);
        //         return;
        //     }
        //     PlayGamesPlatform.Instance.RequestServerSideAccess(
        //         forceRefreshToken: true,
        //         authCode =>
        //         {
        //             if (string.IsNullOrEmpty(authCode))
        //             {
        //                 GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(FirebaseAuthService),
        //                                  "GPGS Server Auth Code 발급 실패", "Stage=ServerAuthCode");
        //                 tcs.TrySetResult(string.Empty);
        //             }
        //             else
        //             {
        //                 GameLog.Dev.Info("Auth", nameof(FirebaseAuthService), "GPGS Server Auth Code 발급 성공");
        //                 tcs.TrySetResult(authCode);
        //             }
        //         });
        // });
        // return tcs.Task;
#endif

        /// <summary>
        /// 현재 익명 계정을 Google 계정에 연동한다.
        /// 익명 계정의 Firebase UID 가 그대로 유지되므로 UGS 재연결 불필요.
        /// </summary>
        public async Task LinkWithGoogleAsync()
        {
            EnsureInitialized();
            if (_auth.CurrentUser == null || !_auth.CurrentUser.IsAnonymous)
                throw new AuthException(AuthErrorReason.NotAnonymous,
                    "익명 계정만 연동할 수 있습니다.");

            string serverAuthCode = await RequestGoogleServerAuthCodeAsync();
            if (string.IsNullOrEmpty(serverAuthCode))
                throw new AuthException(AuthErrorReason.GoogleSignInCancelled,
                    "Google 인증이 취소되었거나 실패했습니다.");

            try
            {
                Credential credential = PlayGamesAuthProvider.GetCredential(serverAuthCode);
                await _auth.CurrentUser.LinkWithCredentialAsync(credential);
                // UID 는 개인 식별자라 원본 대신 해시를 남긴다 (LogRules.md 1.6).
                GameLog.Dev.Info("Auth", nameof(FirebaseAuthService), "Google 연동 성공", $"Uid={GameLog.HashId(FirebaseUID)}");
            }
            catch (FirebaseException e)
            {
                throw ConvertException(e, "Google 연동");
            }
        }

    }
}
