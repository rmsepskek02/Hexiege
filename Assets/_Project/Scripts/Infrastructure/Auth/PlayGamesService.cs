// ============================================================================
// PlayGamesService.cs
// Google Play 게임즈 플러그인(GPGS 2.1.0)을 IPlayGamesService 계약에 연결한다.
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [어디서 왔나]
//   제한 시간(120초 / 20초) · 콜백 예외 처리 · 호출 예외 처리 · 운영 로그 키(GooglePlayGamesAuthFailed)는
//   옛 Google 로그인 코드(2026-12-23 삭제)에서 검증해 쓰던 것을 그대로 옮겼다.
//   다른 점은 두 가지다.
//     1) 조용한 확인(Silent)과 직접 로그인(Interactive)을 나눴다.
//     2) 실패를 빈 문자열 하나로 뭉치지 않고 종류(PlayGamesAuthStatus)로 돌려준다 — 화면 안내가 달라지기 때문이다.
//
// [PlayGamesPlatform.Activate() 를 부르지 않는 이유]
//   Activate() 는 Unity 의 옛 Social API(Social.Active)를 Play 게임즈로 바꾸는 일만 한다(플러그인 소스로 확인).
//   우리는 Social API 를 쓰지 않고 PlayGamesPlatform.Instance 를 바로 쓰며, Instance 가 스스로 초기화한다.
//
// [#if UNITY_ANDROID] 플러그인 어셈블리는 Android 와 에디터에서만 존재한다. 다른 타깃에서는 Unsupported 를 돌려준다.
// ============================================================================

using System.Threading.Tasks;
#if UNITY_ANDROID
using GooglePlayGames;
#endif
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>GPGS 로그인 확인과 서버 인증 코드 발급. 실패를 예외로 던지지 않고 결과로 돌려준다.</summary>
    public sealed class PlayGamesService : IPlayGamesService
    {
        /// <summary>
        /// PlayGamesLoginUseCase 를 실제 구현체들로 조립해 돌려준다.
        /// 로그인 씬(LoginBootstrapper)과 로비(LobbyLoginGate)가 같은 조립을 쓰도록 한곳에 뒀다.
        /// </summary>
        public static PlayGamesLoginUseCase CreateLoginUseCase()
        {
            return new PlayGamesLoginUseCase(
                new PlayGamesService(),
                new UgsAuthenticationService(),
                new PlayerProfileUseCase(new PlayerProfileService()),
                new PlayerPrefsLoginFlagStore(),
                IsInternetReachable,
                LastSessionEndService.OnLoggedIn);
        }

        /// <summary>
        /// 폰이 와이파이나 모바일 데이터에 연결돼 있는가.
        /// 연결만 보는 값이라 「연결됐지만 실제로는 인터넷이 안 되는」 경우는 구분하지 못한다.
        /// </summary>
        public static bool IsInternetReachable() =>
            UnityEngine.Application.internetReachability != UnityEngine.NetworkReachability.NotReachable;

        /// <summary>
        /// 로그인한 사람의 Play 게임즈 이름. 얻지 못하면 빈 문자열을 돌려주고, 대신 보여 줄 문구는 화면이 정한다.
        /// 새로 로그인하거나 인터넷에 묻지 않는다. 플러그인이 로그인할 때 받아 메모리에 둔 이름을 읽기만 한다.
        ///
        /// 빈 문자열이 되는 경우: Android 가 아님 · 에디터(플러그인이 항상 「인증 안 됨」으로 답한다) ·
        ///   Play 게임즈 인증 전 · 이름이 비어 있음 · 예외.
        /// 🔴 이름은 개인 정보다. 로그에 남기지 않고, 폰이나 서버에 저장하지 않는다.
        /// </summary>
        public static string GetSignedInDisplayName()
        {
#if !UNITY_ANDROID
            return string.Empty;
#else
            try
            {
                // 인증 전에 이름을 물으면 플러그인이 경고 로그를 남기므로 먼저 확인한다.
                if (!PlayGamesPlatform.Instance.IsAuthenticated()) return string.Empty;

                // 플러그인은 사용자 정보가 없으면 null 을 돌려준다. 공백뿐인 이름도 「없음」으로 본다.
                string displayName = PlayGamesPlatform.Instance.GetUserDisplayName();
                return string.IsNullOrWhiteSpace(displayName) ? string.Empty : displayName;
            }
            catch (System.Exception e)
            {
                // 이름은 표시용이라 실패해도 화면이 멈추면 안 된다. 예외는 종류만 남긴다.
                GameLog.Dev.Warn("Auth", nameof(PlayGamesService), "Play 게임즈 이름 조회 예외 — 이름 없이 표시한다",
                                 $"ExceptionType={e.GetType().Name}");
                return string.Empty;
            }
#endif
        }

        /// <summary>Play 게임즈 로그인을 확인(요청)하고 서버 인증 코드를 받는다.</summary>
        /// <param name="mode">Silent=화면 없이 확인, Interactive=필요하면 로그인 화면 표시.</param>
        public Task<PlayGamesAuthResult> AuthenticateAsync(PlayGamesSignInMode mode)
        {
#if !UNITY_ANDROID
            GameLog.Dev.Warn("Auth", nameof(PlayGamesService), "Play 게임즈 로그인은 Android 에서만 지원된다");
            return Task.FromResult(PlayGamesAuthResult.NotSucceeded(PlayGamesAuthStatus.Unsupported));
#else
            return AuthenticateOnAndroidAsync(mode);
#endif
        }

#if UNITY_ANDROID
        /// <summary>로그인 단계 제한 시간(초). 사람이 계정을 고르는 시간까지 포함한다(기존 값 그대로).</summary>
        private const int SignInTimeoutSec = 120;

        /// <summary>서버 인증 코드 발급 단계 제한 시간(초, 기존 값 그대로).</summary>
        private const int ServerAuthCodeTimeoutSec = 20;

        private static async Task<PlayGamesAuthResult> AuthenticateOnAndroidAsync(PlayGamesSignInMode mode)
        {
            // 1) 로그인 확인
            PlayGamesAuthStatus signIn = await SignInAsync(mode);
            if (signIn != PlayGamesAuthStatus.Success)
                return PlayGamesAuthResult.NotSucceeded(signIn);

            // 2) 서버 인증 코드 발급 — 1)이 제한 시간 안에 성공했을 때만 부른다.
            return await RequestServerAuthCodeAsync();
        }

        /// <summary>
        /// 1단계: Play 게임즈 로그인.
        /// GPGS 는 결과를 콜백으로 알려 주므로, TaskCompletionSource 로 감싸 await 할 수 있게 만든다.
        /// </summary>
        private static async Task<PlayGamesAuthStatus> SignInAsync(PlayGamesSignInMode mode)
        {
            // RunContinuationsAsynchronously: 콜백 안에서 결과를 넣는 순간 await 뒤 코드가
            //   콜백 속에서 바로 이어 달리지 않게 한다.
            var completion = new TaskCompletionSource<PlayGamesAuthStatus>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            void OnSignIn(GooglePlayGames.BasicApi.SignInStatus status)
            {
                try
                {
                    if (status == GooglePlayGames.BasicApi.SignInStatus.Success)
                    {
                        completion.TrySetResult(PlayGamesAuthStatus.Success);
                        return;
                    }
                    GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                     "GPGS 인증 실패", $"Stage=SignIn, Mode={mode}, Status={status}");
                    // Canceled = 로그인 안 됨 · 사용자가 닫음. 나머지(InternalError)는 SDK 쪽 오류다.
                    completion.TrySetResult(status == GooglePlayGames.BasicApi.SignInStatus.Canceled
                        ? PlayGamesAuthStatus.NotSignedIn
                        : PlayGamesAuthStatus.Failed);
                }
                catch (System.Exception e)
                {
                    // 콜백 안의 예외는 플러그인 쪽으로 날아가 기다림이 끝나지 않으므로 여기서 실패로 끝낸다.
                    GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                     "GPGS 인증 콜백 예외 — 실패로 처리한다", e,
                                     "Stage=SignIn, Reason=CallbackException");
                    completion.TrySetResult(PlayGamesAuthStatus.Failed);
                }
            }

            try
            {
                if (mode == PlayGamesSignInMode.Interactive)
                    PlayGamesPlatform.Instance.ManuallyAuthenticate(OnSignIn);
                else
                    PlayGamesPlatform.Instance.Authenticate(OnSignIn);
            }
            catch (System.Exception e)
            {
                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                 "GPGS 인증 호출 예외 — 실패로 처리한다", e,
                                 "Stage=SignIn, Reason=CallbackException");
                return PlayGamesAuthStatus.Failed;
            }

            if (!await CompletesWithinAsync(completion.Task, SignInTimeoutSec, "SignIn"))
                return PlayGamesAuthStatus.TimedOut;
            return completion.Task.Result;
        }

        /// <summary>2단계: 우리 서버가 확인할 수 있는 1회용 인증 코드 발급.</summary>
        private static async Task<PlayGamesAuthResult> RequestServerAuthCodeAsync()
        {
            var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                PlayGamesPlatform.Instance.RequestServerSideAccess(
                    forceRefreshToken: true,
                    authCode =>
                    {
                        try
                        {
                            // 🔴 인증 코드 자체는 로그에 남기지 않는다.
                            if (string.IsNullOrEmpty(authCode))
                            {
                                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                                 "GPGS Server Auth Code 발급 실패", "Stage=ServerAuthCode");
                            }
                            completion.TrySetResult(authCode ?? string.Empty);
                        }
                        catch (System.Exception e)
                        {
                            GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                             "GPGS Server Auth Code 콜백 예외 — 실패로 처리한다", e,
                                             "Stage=ServerAuthCode, Reason=CallbackException");
                            completion.TrySetResult(string.Empty);
                        }
                    });
            }
            catch (System.Exception e)
            {
                // 예: 웹 클라이언트 ID 가 비어 있으면 플러그인이 InvalidOperationException 을 던진다.
                GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                                 "GPGS Server Auth Code 요청 예외 — 실패로 처리한다", e,
                                 "Stage=ServerAuthCode, Reason=CallbackException");
                return PlayGamesAuthResult.NotSucceeded(PlayGamesAuthStatus.Failed);
            }

            if (!await CompletesWithinAsync(completion.Task, ServerAuthCodeTimeoutSec, "ServerAuthCode"))
                return PlayGamesAuthResult.NotSucceeded(PlayGamesAuthStatus.TimedOut);

            string code = completion.Task.Result;
            return string.IsNullOrEmpty(code)
                ? PlayGamesAuthResult.NotSucceeded(PlayGamesAuthStatus.Failed)
                : PlayGamesAuthResult.Succeeded(code);
        }

        /// <summary>
        /// task 가 limitSec 안에 끝나면 true, 넘기면 운영 로그를 남기고 false.
        /// Task.WhenAny 는 둘 중 먼저 끝난 쪽을 돌려준다. 늦게 온 콜백은 TrySetResult 가 조용히 무시한다.
        /// </summary>
        private static async Task<bool> CompletesWithinAsync(Task task, int limitSec, string stage)
        {
            Task finished = await Task.WhenAny(task, Task.Delay(limitSec * 1000));
            if (finished == task) return true;

            GameLog.Ops.Warn(LogEvent.GooglePlayGamesAuthFailed, "Auth", nameof(PlayGamesService),
                             "GPGS 응답 시간 초과",
                             $"Stage=Timeout, Step={stage}, LimitSec={limitSec}");
            return false;
        }
#endif
    }
}
