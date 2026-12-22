// ============================================================================
// UgsAuthenticationService.cs
// LoginUseCase가 요청한 UGS 작업을 SDK에 전달하는 상태 없는 어댑터.
// SDK 인스턴스를 캐시하거나 생성 시 초기화하지 않으며, 로그인 정책·로그·예외 처리를 추가하지 않는다.
//
// [2026-12-08 — MPPM 도입] 예외 하나: SDK 초기화만 MppmPlayerProfile 을 거친다.
//   MPPM 가상 플레이어(에디터 전용)가 자기 UGS 프로필로 초기화되게 하기 위해서다.
//   빌드·메인 에디터에서는 종전과 똑같이 옵션 없는 UnityServices.InitializeAsync() 가 호출된다.
//   이 경로가 남기는 진단 로그(MppmProfileApply)는 에디터 전용이며 헬퍼 안에 있다.
//   (종전 전제 「로그를 추가하지 않는다」는 에디터 진단 로그 1종에 한해 예외가 됐다.)
//
// [2026-12-17 — 로그인 인터넷 없음 안내] 예외 판정 하나를 더했다(IsNetworkFailure).
//   상태도 로그도 없는 판정 함수일 뿐이며, 예외를 잡거나 바꾸지 않는다.
//   SDK 예외 형식(RequestFailedException · CommonErrorCodes)을 Application 에 드러내지 않으려고 여기 둔다.
//   Task: Assets/_Project/Docs/_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md 3-1.
// ============================================================================

using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Hexiege.Application;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// Application의 인증 계약을 Unity Gaming Services SDK에 연결한다.
    /// 각 조회와 작업은 기존 코드와 같은 시점에 SDK 상태를 읽는다.
    /// </summary>
    public class UgsAuthenticationService : IUgsAuthenticationService
    {
        /// <summary>현재 SDK 초기화 상태를 조회한다.</summary>
        public bool IsInitialized => UnityServices.State == ServicesInitializationState.Initialized;

        /// <summary>현재 SDK 인증 인스턴스의 로그인 상태를 조회한다.</summary>
        public bool IsSignedIn => AuthenticationService.Instance.IsSignedIn;

        /// <summary>현재 SDK 인증 인스턴스의 PlayerId를 조회한다.</summary>
        public string PlayerId => AuthenticationService.Instance.PlayerId;

        /// <summary>
        /// SDK 초기화 Task를 그대로 반환한다. 별도 로그인이나 실패 처리를 수행하지 않는다.
        /// 에디터의 MPPM 가상 플레이어만 자기 UGS 프로필로 초기화된다(MppmPlayerProfile 참조).
        /// </summary>
        // [2026-12-08 이전] public Task InitializeAsync() => UnityServices.InitializeAsync();
        //   MppmPlayerProfile 은 빌드·메인 에디터에서 위와 같은 호출을 그대로 수행한다.
        public Task InitializeAsync() =>
            MppmPlayerProfile.InitializeUnityServicesAsync("Auth", nameof(UgsAuthenticationService));

        /// <summary>SDK의 매개변수 없는 로그아웃을 호출하여 기본 자격 보존 동작을 유지한다.</summary>
        public void SignOut() => AuthenticationService.Instance.SignOut();

        /// <summary>
        /// 명시적 로그아웃의 SDK 인스턴스를 한 번만 조회해 기존 세션 정리 조건을 적용한다.
        /// 자격 정리가 필요한데 인스턴스를 얻지 못하면 호출자에게 실패를 전달한다.
        /// </summary>
        /// <param name="clearCredentials">저장된 익명 자격도 정리해야 하면 true.</param>
        public void SignOutCurrentSession(bool clearCredentials)
        {
            // 기존 처리는 SignedIn일 때만 기본 SignOut()을 호출해 cached 자격이 남았다.
            // if (AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
            //     AuthenticationService.Instance.SignOut();
            var authentication = AuthenticationService.Instance;
            if (clearCredentials && authentication == null)
                throw new InvalidOperationException("익명 계정 로그아웃을 완료하지 못했습니다.");
            if (authentication != null && (clearCredentials || authentication.IsSignedIn))
            {
                // SDK는 SignedOut 상태에서도 이 호출을 허용하므로 남아 있는 익명 자격도 정리한다.
                // 실계정은 기본 자격 보존과 이후 OIDC 복원을 그대로 유지한다.
                authentication.SignOut(clearCredentials: clearCredentials);
            }
        }

        /// <summary>
        /// 에디터 개발용 계정 로그인. 에디터에서만 SDK 익명 로그인을 부른다.
        /// [2026-12-23 Play 게임즈 전용 로그인] 폰 빌드에서는 SDK 호출이 컴파일되지 않고 예외만 던진다.
        ///   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
        /// </summary>
        // [이전] public Task SignInAnonymouslyAsync() => AuthenticationService.Instance.SignInAnonymouslyAsync();
        public Task SignInAnonymouslyAsync()
        {
#if UNITY_EDITOR
            return AuthenticationService.Instance.SignInAnonymouslyAsync();
#else
            return Task.FromException(new InvalidOperationException("폰 빌드에서는 익명 로그인을 쓰지 않습니다."));
#endif
        }

        /// <summary>
        /// 폰에 저장된 UGS 세션 토큰이 있는지 조회한다.
        /// ⚠️ 컴파일 확인 필요: com.unity.services.authentication 3.6.0 의 SessionTokenExists —
        ///    패키지 소스가 저장소에 없어 이 환경에서 직접 보지 못했다.
        /// </summary>
        public bool HasSessionToken => AuthenticationService.Instance.SessionTokenExists;

        /// <summary>
        /// Play 게임즈 인증 코드로 UGS 에 로그인한다.
        /// ⚠️ 컴파일 확인 필요: SignInWithGooglePlayGamesAsync(string authCode, 선택 인자) — 위와 같은 이유.
        /// </summary>
        /// <param name="serverAuthCode">Play 게임즈가 준 1회용 인증 코드.</param>
        public Task SignInWithGooglePlayGamesAsync(string serverAuthCode) =>
            AuthenticationService.Instance.SignInWithGooglePlayGamesAsync(serverAuthCode);

        /// <summary>
        /// 서버에서 계정 정보를 새로 받아 Play 게임즈 연결이 있는지 확인한다.
        /// ⚠️ 컴파일 확인 필요: GetPlayerInfoAsync() 와 PlayerInfo.GetGooglePlayGamesId() — 위와 같은 이유.
        /// </summary>
        public async Task<bool> IsLinkedToGooglePlayGamesAsync()
        {
            PlayerInfo info = await AuthenticationService.Instance.GetPlayerInfoAsync();
            return info != null && !string.IsNullOrEmpty(info.GetGooglePlayGamesId());
        }

        /// <summary>SDK OpenID Connect 로그인 Task를 그대로 반환한다.</summary>
        /// <param name="providerName">OpenID Connect 제공자 이름.</param>
        /// <param name="idToken">제공자가 발급한 ID Token.</param>
        public Task SignInWithOpenIdConnectAsync(string providerName, string idToken) =>
            AuthenticationService.Instance.SignInWithOpenIdConnectAsync(providerName, idToken);

        /// <summary>
        /// [2026-12-22 계정 삭제] SDK 의 계정 삭제 Task 를 그대로 반환한다(되돌릴 수 없음).
        /// ⚠️ 컴파일 확인 필요: com.unity.services.authentication 3.6.0 의
        ///    AuthenticationService.Instance.DeleteAccountAsync() 시그니처를 이 환경에서 직접 보지 못했다
        ///    (패키지 소스가 저장소에 없음). Task: …/2026-12-22/00_19_muse-findings-fixes/Plan.md 3절.
        /// </summary>
        public Task DeleteAccountAsync() => AuthenticationService.Instance.DeleteAccountAsync();

        public bool IsNetworkFailure(Exception error)
        {
            // [2026-12-18] 판정 기준을 UgsRequestFailure.IsNetwork 한 곳으로 옮겼다 — 닉네임 저장(PlayerProfileService)도
            //   같은 기준을 쓰게 하기 위해서다. 판정 내용은 아래 주석으로 남긴 옛 본문과 같다.
            //   Task: Assets/_Project/Docs/_Tasks/2026-12-18/09_14_code-only-followups/Plan.md 2-2.
            //   옛 본문은 사용자 테스트 통과 뒤 지운다(WORKFLOW [4] 기존 로직 제거 규칙).
            return UgsRequestFailure.IsNetwork(error);

            // [옛 본문 — 2026-12-18 이전]
            // UGS SDK 는 요청 실패를 RequestFailedException(AuthenticationException 의 부모)로 던지고,
            // 연결 자체가 안 된 경우와 시간 초과를 공통 오류 코드로 구분한다.
            //   TransportError = 서버에 닿지 못함(인터넷 끊김 · DNS 실패 등), Timeout = 응답 시간 초과.
            // 비동기 호출이 예외를 감싸서 올려 보낼 수 있으므로 안쪽 예외까지 따라가며 본다.
            // ⚠️ 실기 확인 전(Plan W-1): 인터넷을 끊었을 때 실제로 이 두 코드가 오는지는
            //    진단 로그 [LOGIN-OFFLINE] BridgeFailed 의 Cause 값과 운영 로그 UgsBridgeFailed 의 예외로 확인한다.
            // for (Exception e = error; e != null; e = e.InnerException)
            // {
            //     if (e is RequestFailedException requestFailed &&
            //         (requestFailed.ErrorCode == CommonErrorCodes.TransportError ||
            //          requestFailed.ErrorCode == CommonErrorCodes.Timeout))
            //     {
            //         return true;
            //     }
            // }
            // return false;
        }
    }
}
