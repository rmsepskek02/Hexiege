// ============================================================================
// IUgsAuthenticationService.cs
// 로그인 흐름에서 필요한 UGS 초기화·세션·인증 작업을 SDK 타입 없이 제공하는 계약.
// 로그인 정책과 오류 처리는 LoginUseCase가 담당한다.
// ============================================================================

using System;
using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>
    /// 현재 UGS 상태 조회와 인증 작업을 제공한다.
    /// 구현체는 호출 시점의 SDK 상태를 사용하며, 자체 로그인 정책을 추가하지 않는다.
    /// </summary>
    public interface IUgsAuthenticationService
    {
        /// <summary>현재 UGS 초기화가 완료됐는지 여부.</summary>
        bool IsInitialized { get; }

        /// <summary>현재 UGS 세션의 로그인 상태. 호출할 때마다 현재 상태를 조회한다.</summary>
        bool IsSignedIn { get; }

        /// <summary>현재 UGS PlayerId. SDK 조회에서 발생한 오류는 호출자에게 전달한다.</summary>
        string PlayerId { get; }

        /// <summary>SDK 초기화를 요청한다. 로그인이나 익명 세션 폴백은 수행하지 않는다.</summary>
        Task InitializeAsync();

        /// <summary>현재 세션을 SDK의 기본 자격 보존 방식으로 로그아웃한다.</summary>
        void SignOut();

        /// <summary>
        /// 명시적 로그아웃에 필요한 현재 세션 정리를 수행한다.
        /// 자격 정리가 필요하면 로그인 여부와 관계없이 요청하고, 아니면 로그인된 세션만 종료한다.
        /// </summary>
        /// <param name="clearCredentials">저장된 익명 자격도 정리해야 하면 true.</param>
        void SignOutCurrentSession(bool clearCredentials);

        /// <summary>
        /// 에디터 개발용 계정(익명) 로그인을 요청한다. 저장된 자격의 처리는 SDK에 맡긴다.
        /// 🔴 폰 빌드에서는 SDK 를 부르지 않고 예외를 던진다 — 플레이어가 익명 계정으로 들어가면
        ///    Play 게임즈 계정의 전적과 섞이기 때문이다(2026-12-23 Play 게임즈 전용 로그인).
        /// </summary>
        Task SignInAnonymouslyAsync();

        /// <summary>
        /// 폰에 UGS 세션 토큰이 남아 있는가. 토큰이 있으면 SDK 가 예전 계정으로 다시 들어갈 수 있다.
        /// 초기화가 끝난 뒤에 조회한다(2026-12-23 Play 게임즈 전용 로그인).
        /// </summary>
        bool HasSessionToken { get; }

        /// <summary>Play 게임즈가 준 1회용 인증 코드로 UGS 에 로그인한다(처음이면 계정이 새로 만들어진다).</summary>
        /// <param name="serverAuthCode">IPlayGamesService 가 받은 인증 코드. 로그에 남기지 않는다.</param>
        Task SignInWithGooglePlayGamesAsync(string serverAuthCode);

        /// <summary>
        /// 지금 로그인한 UGS 계정이 Play 게임즈에 연결돼 있는지 서버에 물어 확인한다.
        /// 계정 삭제 전에 「지우려는 계정이 Play 게임즈로 로그인한 그 계정인가」를 확인할 때 쓴다.
        /// 확인하지 못하면 예외를 그대로 전달한다(호출자는 삭제를 멈춘다).
        /// </summary>
        Task<bool> IsLinkedToGooglePlayGamesAsync();

        /// <summary>지정한 OpenID Connect 제공자와 토큰으로 SDK 로그인을 요청한다.</summary>
        /// <param name="providerName">OpenID Connect 제공자 이름.</param>
        /// <param name="idToken">제공자가 발급한 ID Token.</param>
        Task SignInWithOpenIdConnectAsync(string providerName, string idToken);

        /// <summary>
        /// [2026-12-22 뮤즈 발견 3 — 계정 삭제] 지금 로그인한 UGS 플레이어 계정을 영구 삭제한다.
        /// 되돌릴 수 없다. 순서·재시도 정책은 AccountDeletionUseCase 가 정한다.
        /// Task: Assets/_Project/Docs/_Tasks/2026-12-22/00_19_muse-findings-fixes/Plan.md 3절.
        /// </summary>
        Task DeleteAccountAsync();

        /// <summary>
        /// 위 UGS 작업에서 나온 예외가 인터넷 연결 문제(연결 실패 · 시간 초과)로 생긴 것인지 판정한다.
        /// 상태를 바꾸지 않는 판정만 한다. 판정 결과를 어떻게 쓸지는 LoginUseCase가 정한다.
        /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 3-1]
        /// </summary>
        /// <param name="error">UGS 작업에서 잡은 예외.</param>
        bool IsNetworkFailure(Exception error);
    }
}
