// ============================================================================
// IPlayGamesService.cs
// Google Play 게임즈(GPGS) 로그인을 SDK 타입 없이 요청하기 위한 계약.
// (2026-12-23 신설 — Play 게임즈 전용 로그인.
//  Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md)
//
// [초급자용 설명]
//   로그인은 두 단계다.
//     1) 폰의 Play 게임즈에게 「이 사람 로그인돼 있나?」를 묻고, 맞으면 「인증 코드」를 받는다. ← 이 파일이 맡는 부분
//     2) 그 인증 코드를 우리 서버(UGS)에 보내 게임 계정(PlayerId)을 받는다. ← IUgsAuthenticationService 가 맡는 부분
//   두 단계를 이어 붙이고 실패를 분류하는 일은 PlayGamesLoginUseCase 가 한다.
//
//   Application 레이어는 외부 SDK 를 직접 부를 수 없으므로(클린 아키텍처 규칙) 여기에는 「무엇을 할 수 있는가」만 적고,
//   실제 SDK 호출은 Infrastructure 의 PlayGamesService 가 구현한다.
// ============================================================================

using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>Play 게임즈 로그인 방식.</summary>
    public enum PlayGamesSignInMode
    {
        /// <summary>조용한 로그인 — 화면을 띄우지 않고, 이미 로그인된 상태인지만 확인한다(앱 시작 · 로비 자동 복구).</summary>
        Silent,

        /// <summary>직접 로그인 — 필요하면 Play 게임즈 로그인 화면을 띄운다(사용자가 버튼을 눌렀을 때만 쓴다).</summary>
        Interactive
    }

    /// <summary>Play 게임즈 인증 결과의 종류.</summary>
    public enum PlayGamesAuthStatus
    {
        /// <summary>성공 — 서버에 보낼 인증 코드까지 받았다.</summary>
        Success,

        /// <summary>Play 게임즈에 로그인돼 있지 않거나, 사용자가 로그인 창을 닫았다.</summary>
        NotSignedIn,

        /// <summary>제한 시간 안에 응답이 오지 않았다.</summary>
        TimedOut,

        /// <summary>그 밖의 실패(SDK 내부 오류 · 인증 코드 없음 · 예외).</summary>
        Failed,

        /// <summary>이 기기 · 빌드에서는 Play 게임즈를 쓸 수 없다(Android 가 아님).</summary>
        Unsupported
    }

    /// <summary>Play 게임즈 인증 결과. 값을 바꿀 수 없는(읽기 전용) 묶음이다.</summary>
    public readonly struct PlayGamesAuthResult
    {
        /// <summary>결과 종류.</summary>
        public PlayGamesAuthStatus Status { get; }

        /// <summary>
        /// 서버(UGS)에 한 번만 쓸 수 있는 인증 코드. 성공이 아니면 빈 문자열.
        /// 🔴 비밀 값이다 — 로그에 남기거나 저장하지 않는다.
        /// </summary>
        public string ServerAuthCode { get; }

        private PlayGamesAuthResult(PlayGamesAuthStatus status, string serverAuthCode)
        {
            Status = status;
            ServerAuthCode = serverAuthCode ?? string.Empty;
        }

        /// <summary>성공 결과를 만든다.</summary>
        /// <param name="serverAuthCode">Play 게임즈가 준 인증 코드.</param>
        public static PlayGamesAuthResult Succeeded(string serverAuthCode) =>
            new PlayGamesAuthResult(PlayGamesAuthStatus.Success, serverAuthCode);

        /// <summary>실패 결과를 만든다(인증 코드는 비어 있다).</summary>
        /// <param name="status">실패 종류.</param>
        public static PlayGamesAuthResult NotSucceeded(PlayGamesAuthStatus status) =>
            new PlayGamesAuthResult(status, string.Empty);
    }

    /// <summary>Play 게임즈 인증을 제공한다. 실패를 예외로 던지지 않고 결과 값으로 돌려준다.</summary>
    public interface IPlayGamesService
    {
        /// <summary>
        /// Play 게임즈 로그인을 확인(또는 요청)하고 서버용 인증 코드를 받는다.
        /// Unity 메인 스레드에서 불러야 한다.
        /// </summary>
        /// <param name="mode">조용히 확인할지, 로그인 화면을 띄울지.</param>
        Task<PlayGamesAuthResult> AuthenticateAsync(PlayGamesSignInMode mode);
    }
}
