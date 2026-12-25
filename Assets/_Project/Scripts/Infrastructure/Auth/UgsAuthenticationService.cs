// ============================================================================
// UgsAuthenticationService.cs
// PlayGamesLoginUseCase · AccountDeletionUseCase가 요청한 UGS 작업을 SDK에 전달하는 상태 없는 어댑터.
// SDK 인스턴스를 캐시하거나 생성 시 초기화하지 않으며, 로그인 정책·로그·예외 처리를 추가하지 않는다.
//
// [2026-12-08 — MPPM 도입] 예외 하나: SDK 초기화만 MppmPlayerProfile 을 거친다.
//   MPPM 가상 플레이어(에디터 전용)가 자기 UGS 프로필로 초기화되게 하기 위해서다.
//   빌드·메인 에디터에서는 종전과 똑같이 옵션 없는 UnityServices.InitializeAsync() 가 호출된다.
//   이 경로가 남기는 진단 로그(MppmProfileApply)는 에디터 전용이며 헬퍼 안에 있다.
//   (종전 전제 「로그를 추가하지 않는다」는 에디터 진단 로그 1종에 한해 예외가 됐다.)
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
                // false 로 부르면 세션만 끝내고 저장된 자격은 그대로 둔다.
                authentication.SignOut(clearCredentials: clearCredentials);
            }
        }

        /// <summary>
        /// 에디터 개발용 계정 로그인. 에디터에서만 SDK 익명 로그인을 부른다.
        /// [2026-12-23 Play 게임즈 전용 로그인] 폰 빌드에서는 SDK 호출이 컴파일되지 않고 예외만 던진다.
        ///   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
        /// </summary>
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

        /// <summary>
        /// [2026-12-22 계정 삭제] SDK 의 계정 삭제 Task 를 그대로 반환한다(되돌릴 수 없음).
        /// ⚠️ 컴파일 확인 필요: com.unity.services.authentication 3.6.0 의
        ///    AuthenticationService.Instance.DeleteAccountAsync() 시그니처를 이 환경에서 직접 보지 못했다
        ///    (패키지 소스가 저장소에 없음). Task: …/2026-12-22/00_19_muse-findings-fixes/Plan.md 3절.
        /// </summary>
        public Task DeleteAccountAsync() => AuthenticationService.Instance.DeleteAccountAsync();
    }
}
