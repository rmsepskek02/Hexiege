// ============================================================================
// PlayGamesLoginUseCase.cs
// 「Play 게임즈 → 우리 서버(UGS)」 로그인 전체 순서와 실패 분류를 맡는다.
// (2026-12-23 신설 — Play 게임즈 전용 로그인. Task: _Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [순서 — 초급자용 설명]
//   1) 인터넷 연결 확인. 없으면 시도하지 않고 Offline.
//   2) UGS 초기화.
//   3) 폰에 남아 있는 UGS 세션과 토큰을 지운다.
//        왜? 예전 게스트 계정이나 다른 계정의 토큰이 남아 있으면 그 계정으로 들어가거나 섞일 수 있다.
//        지우기에 실패하면 로그인을 진행하지 않는다(계정 섞임 방지가 먼저다).
//   4) Play 게임즈 로그인 확인 + 서버 인증 코드 받기.
//   5) 인증 코드로 UGS 로그인 → PlayerId.
//   6) 닉네임 확인. 「없음」과 「못 읽음」을 구분한다. 못 읽었으면 로그인하지 않은 것으로 되돌린다.
//   7) 모두 끝난 뒤에만 LoginSessionState 에 성공을 적는다.
//
// [에디터]
//   에디터에서는 Play 게임즈가 동작하지 않으므로 UGS 익명 로그인을 개발용 계정으로 쓴다.
//   토큰을 지우지 않아 껐다 켜도 같은 개발용 계정이 유지된다. MPPM 가상 플레이어는 UGS 프로필이 나뉘어 있어
//   (MppmPlayerProfile) 각자 다른 계정이 된다.
//   🔴 이 갈래는 #if UNITY_EDITOR 안에 있어 폰 빌드에는 들어가지 않는다.
//
// [동시 실행 방지]
//   로그인 씬과 로비가 각각 이 클래스를 만들지만, 로그인은 앱 전체에서 한 번에 하나만 돌아야 한다.
//   그래서 진행 중인 작업을 정적 변수에 둔다.
//
// [진단 로그] 메시지 「[PGS-LOGIN] …」 (LogDiag 참조). 사용자 테스트 뒤 남길지 정한다.
// ============================================================================

using System;
using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>로그인 한 번의 결과.</summary>
    public enum PlayGamesLoginResult
    {
        /// <summary>로그인 성공. 닉네임이 없으면 LoginSessionState.NicknamePending 이 true.</summary>
        Success,

        /// <summary>인터넷에 연결돼 있지 않다.</summary>
        Offline,

        /// <summary>Play 게임즈에 로그인돼 있지 않거나 사용자가 취소했다.</summary>
        SignInRequired,

        /// <summary>그 밖의 실패(시간 초과 · 인증 코드 없음 · 서버 오류 · 닉네임 확인 실패 · 예외).</summary>
        ServerUnavailable
    }

    /// <summary>Play 게임즈 전용 로그인 UseCase. 예외를 밖으로 던지지 않고 결과로 돌려준다.</summary>
    public sealed class PlayGamesLoginUseCase
    {
        // ====================================================================
        // 화면 문구 — 로그인 씬과 로비가 같은 문구를 쓰도록 한곳에 둔다
        // ====================================================================

        /// <summary>SignInRequired 안내 문구.</summary>
        public const string SignInRequiredMessage = "Play 게임즈로 로그인하면 시작할 수 있어요.";

        /// <summary>ServerUnavailable 안내 문구.</summary>
        public const string ServerUnavailableMessage = "서버에 연결하지 못했어요. 잠시 뒤 다시 시도해 주세요.";

        // ====================================================================
        // 의존성
        // ====================================================================

        private readonly IPlayGamesService _playGames;
        private readonly IUgsAuthenticationService _ugs;
        private readonly PlayerProfileUseCase _profiles;
        private readonly ILoginFlagStore _flags;
        private readonly Func<bool> _isInternetReachable;
        private readonly Action _onLoggedIn;

        // 진행 중인 로그인(앱 전체에서 하나).
        private static Task<PlayGamesLoginResult> s_running;
        private static PlayGamesSignInMode s_runningMode;

        /// <summary>필요한 구현체를 받아 만든다.</summary>
        /// <param name="playGames">Play 게임즈 인증.</param>
        /// <param name="ugs">UGS 세션 · 로그인.</param>
        /// <param name="profiles">닉네임 확인.</param>
        /// <param name="flags">폰에 남기는 표시.</param>
        /// <param name="isInternetReachable">지금 네트워크에 연결돼 있으면 true 를 돌려주는 함수.</param>
        /// <param name="onLoggedIn">
        /// 로그인이 끝까지 성공할 때마다 부르는 함수(지난 접속 종료 시각을 서버에 올린다).
        /// 로그인 씬과 로비의 모든 로그인이 여기를 지나므로 한곳에서 부른다. 바로 돌아와야 한다.
        /// </param>
        public PlayGamesLoginUseCase(IPlayGamesService playGames, IUgsAuthenticationService ugs,
                                     PlayerProfileUseCase profiles, ILoginFlagStore flags,
                                     Func<bool> isInternetReachable, Action onLoggedIn)
        {
            _playGames = playGames ?? throw new ArgumentNullException(nameof(playGames));
            _ugs = ugs ?? throw new ArgumentNullException(nameof(ugs));
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _flags = flags ?? throw new ArgumentNullException(nameof(flags));
            _isInternetReachable = isInternetReachable ?? throw new ArgumentNullException(nameof(isInternetReachable));
            _onLoggedIn = onLoggedIn ?? throw new ArgumentNullException(nameof(onLoggedIn));
        }

        // ====================================================================
        // 공개 API
        // ====================================================================

        /// <summary>
        /// 로그인한다. 이미 진행 중인 로그인이 있으면 새로 시작하지 않고 그 결과를 기다린다.
        /// 단, 기다린 것이 조용한 로그인(Silent)이고 실패했는데 이번 요청이 직접 로그인(Interactive)이면,
        /// 사용자가 버튼을 누른 것이므로 이어서 직접 로그인을 한 번 한다.
        /// </summary>
        /// <param name="mode">조용한 로그인인지 직접 로그인인지.</param>
        public async Task<PlayGamesLoginResult> LoginAsync(PlayGamesSignInMode mode)
        {
            while (s_running != null && !s_running.IsCompleted)
            {
                PlayGamesSignInMode joinedMode = s_runningMode;
                PlayGamesLoginResult joined = await s_running;
                if (joined == PlayGamesLoginResult.Success ||
                    mode == PlayGamesSignInMode.Silent ||
                    joinedMode == PlayGamesSignInMode.Interactive)
                    return joined;
                // 여기까지 오면 직접 로그인을 새로 시작해야 한다. 기다리는 사이 다른 요청이 먼저 시작했으면 다시 기다린다.
            }

            s_runningMode = mode;
            s_running = RunAsync(mode);
            return await s_running;
        }

        /// <summary>
        /// 실패 결과에 맞는 화면 문구. Success · Offline 은 화면마다 다르게 처리하므로 빈 문자열을 돌려준다.
        /// </summary>
        /// <param name="result">로그인 결과.</param>
        public static string FailureMessage(PlayGamesLoginResult result)
        {
            switch (result)
            {
                case PlayGamesLoginResult.SignInRequired: return SignInRequiredMessage;
                case PlayGamesLoginResult.ServerUnavailable: return ServerUnavailableMessage;
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Play 게임즈 인증 결과를 로그인 결과로 바꾼다(판정만 하는 함수).
        /// 로그인 안 됨 · 취소만 「로그인하면 시작할 수 있어요」이고, 나머지 실패는 「잠시 뒤 다시」다.
        /// </summary>
        /// <param name="status">Play 게임즈 인증 결과.</param>
        public static PlayGamesLoginResult ClassifyAuthFailure(PlayGamesAuthStatus status) =>
            status == PlayGamesAuthStatus.NotSignedIn
                ? PlayGamesLoginResult.SignInRequired
                : PlayGamesLoginResult.ServerUnavailable;

        // ====================================================================
        // 실행
        // ====================================================================

        private async Task<PlayGamesLoginResult> RunAsync(PlayGamesSignInMode mode)
        {
            // 성공하면 표시가 true 로 바뀌므로 「이 폰의 첫 로그인인가」는 시작할 때 기억해 둔다.
            bool firstLogin = !_flags.HasLoggedInOnce;
            PlayGamesLoginResult result;

            if (!_isInternetReachable())
            {
                result = PlayGamesLoginResult.Offline;
            }
            else
            {
                try
                {
                    result = await LoginCoreAsync(mode);
                }
                catch (Exception e)
                {
                    // 아래 단계에서 잡지 못한 예외. 화면에는 공통 문구만 보이므로 원인은 이 로그가 유일하다.
                    GameLog.Ops.Warn(LogEvent.UgsBridgeUnhandledException, "Auth", nameof(PlayGamesLoginUseCase),
                                     "로그인 중 예상하지 못한 예외 — 서버 연결 실패로 처리한다", e,
                                     $"Mode={mode}");
                    result = PlayGamesLoginResult.ServerUnavailable;
                }

                if (result != PlayGamesLoginResult.Success)
                {
                    // 중간까지 된 세션이 남아 있으면 「로그인 안 됨」 화면과 어긋나므로 정리한다.
                    ClearSessionAfterFailure();

                    // 도중에 인터넷이 끊겨 실패한 것이면 「인터넷 없음」으로 본다.
                    if (!_isInternetReachable()) result = PlayGamesLoginResult.Offline;
                }
            }

            LogDiag("SignIn",
                    $"Mode={mode}, Result={result}, " +
                    $"PlayerId={GameLog.HashId(result == PlayGamesLoginResult.Success ? LoginSessionState.LoginPlayerId : null)}, " +
                    $"FirstLogin={firstLogin}");
            return result;
        }

        private async Task<PlayGamesLoginResult> LoginCoreAsync(PlayGamesSignInMode mode)
        {
            // [1] UGS 초기화
            try
            {
                if (!_ugs.IsInitialized) await _ugs.InitializeAsync();
            }
            catch (Exception e)
            {
                GameLog.Ops.Warn(LogEvent.UnityServicesInitializeFailed, "Auth", nameof(PlayGamesLoginUseCase),
                                 "로그인 전 UGS 초기화 실패", e, $"Mode={mode}");
                return PlayGamesLoginResult.ServerUnavailable;
            }

            // [2] 계정별 로그인 — 에디터와 폰이 갈리는 유일한 자리
#if UNITY_EDITOR
            LoginSessionState.ClearLogin();
            PlayGamesLoginResult signIn = await SignInWithEditorAccountAsync(mode);
#else
            PlayGamesLoginResult signIn = await SignInWithPlayGamesAsync(mode);
#endif
            if (signIn != PlayGamesLoginResult.Success) return signIn;

            string playerId = _ugs.PlayerId;
            if (string.IsNullOrEmpty(playerId))
            {
                GameLog.Ops.Warn(LogEvent.UgsBridgeFailed, "Auth", nameof(PlayGamesLoginUseCase),
                                 "UGS 로그인 뒤 PlayerId 가 비어 있다", "Step=PlayerId");
                return PlayGamesLoginResult.ServerUnavailable;
            }

            // 계정 로그인 자체는 성공했다. 닉네임 확인이 실패하더라도 「한 번 로그인한 폰」은 맞다.
            _flags.HasLoggedInOnce = true;

            // [3] 닉네임 확인. 원인 로그는 PlayerProfileService 가 남긴다.
            NicknameCheckResult nickname = await _profiles.CheckNicknameAsync();
            if (nickname == NicknameCheckResult.ReadFailed)
                return PlayGamesLoginResult.ServerUnavailable;

            // [4] 모두 끝난 뒤에만 상태를 바꾼다.
            LoginSessionState.SetLoggedIn(playerId, nickname == NicknameCheckResult.NeedsNickname);
            NotifyLoggedIn();
            return PlayGamesLoginResult.Success;
        }

        /// <summary>로그인 성공을 알린다. 받는 쪽의 오류가 로그인을 실패로 만들지 않게 여기서 막는다.</summary>
        private void NotifyLoggedIn()
        {
            try { _onLoggedIn(); }
            catch (Exception e)
            {
                GameLog.Dev.Error("Auth", nameof(PlayGamesLoginUseCase), "로그인 성공 뒤 처리 중 예외", e);
            }
        }

#if !UNITY_EDITOR
        /// <summary>폰: 남은 세션 정리 → Play 게임즈 → UGS.</summary>
        private async Task<PlayGamesLoginResult> SignInWithPlayGamesAsync(PlayGamesSignInMode mode)
        {
            // 남은 세션 · 토큰 정리. 예외가 나면 RunAsync 가 잡아 실패로 끝낸다 — 정리하지 못한 채로는 로그인하지 않는다.
            bool hadToken = _ugs.HasSessionToken || _ugs.IsSignedIn;
            LoginSessionState.ClearLogin();
            _ugs.SignOutCurrentSession(clearCredentials: true);
            LogDiag("SessionCleared", $"HadToken={hadToken}");

            PlayGamesAuthResult auth = await _playGames.AuthenticateAsync(mode);
            if (auth.Status != PlayGamesAuthStatus.Success)
                return ClassifyAuthFailure(auth.Status);

            try
            {
                await _ugs.SignInWithGooglePlayGamesAsync(auth.ServerAuthCode);
                return PlayGamesLoginResult.Success;
            }
            catch (Exception e)
            {
                GameLog.Ops.Warn(LogEvent.UgsBridgeFailed, "Auth", nameof(PlayGamesLoginUseCase),
                                 "Play 게임즈 인증 코드로 UGS 로그인 실패", e, "Step=SignInWithGooglePlayGames");
                return PlayGamesLoginResult.ServerUnavailable;
            }
        }
#endif

#if UNITY_EDITOR
        /// <summary>에디터 전용: 개발용(익명) 계정. 토큰을 지우지 않아 같은 계정이 유지된다.</summary>
        private async Task<PlayGamesLoginResult> SignInWithEditorAccountAsync(PlayGamesSignInMode mode)
        {
            try
            {
                if (!_ugs.IsSignedIn) await _ugs.SignInAnonymouslyAsync();
                return PlayGamesLoginResult.Success;
            }
            catch (Exception e)
            {
                GameLog.Ops.Warn(LogEvent.UgsBridgeFailed, "Auth", nameof(PlayGamesLoginUseCase),
                                 "에디터 개발용 계정 로그인 실패", e, $"Step=EditorAccount, Mode={mode}");
                return PlayGamesLoginResult.ServerUnavailable;
            }
        }
#endif

        /// <summary>실패한 로그인이 남긴 세션을 정리한다. 정리 실패는 로그만 남긴다(다음 시도가 맨 앞에서 다시 정리한다).</summary>
        private void ClearSessionAfterFailure()
        {
            LoginSessionState.ClearLogin();
            try
            {
                if (!_ugs.IsInitialized) return;
#if UNITY_EDITOR
                _ugs.SignOutCurrentSession(clearCredentials: false); // 개발용 계정의 토큰은 남긴다
#else
                _ugs.SignOutCurrentSession(clearCredentials: true);
#endif
            }
            catch (Exception e)
            {
                GameLog.Ops.Warn(LogEvent.UgsSignOutFailed, "Auth", nameof(PlayGamesLoginUseCase),
                                 "실패한 로그인의 UGS 세션 정리 실패", e, "Step=AfterFailure");
            }
        }

        // ====================================================================
        // 진단 로그
        // ====================================================================

        /// <summary>
        /// 이 작업의 진단 로그 한 줄. 모든 이벤트가 같은 꼬리표(Diag · DiagRev)를 달도록 한곳에서 만든다.
        /// 개발 로그라 정식 출시 빌드에서는 사라진다.
        /// 🔴 토큰 · 인증 코드 · 원본 PlayerId 를 넣지 않는다.
        /// </summary>
        /// <param name="eventName">이벤트 이름(SignIn · NextStep 등).</param>
        /// <param name="data">「Key=Value, Key=Value」 형식의 값.</param>
        /// <param name="className">남기는 클래스 이름.</param>
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        public static void LogDiag(string eventName, string data, string className = nameof(PlayGamesLoginUseCase))
        {
            GameLog.Dev.Info("Auth", className, $"[PGS-LOGIN] {eventName}",
                             $"Diag=play-games-login, DiagRev=1, {data}");
        }

        /// <summary>에디터의 「도메인 리로드 끄기」에서 지난 플레이의 진행 중 작업이 남지 않게 비운다.</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_running = null;
            s_runningMode = PlayGamesSignInMode.Silent;
        }
    }
}
