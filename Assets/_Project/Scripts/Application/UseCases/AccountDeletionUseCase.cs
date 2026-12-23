// ============================================================================
// AccountDeletionUseCase.cs
// 앱 안에서 내 계정을 영구 삭제하는 흐름을 조율한다.
// (2026-12-22 신설 — 뮤즈 테스트 보고 발견 3: Google Play 정책은 앱 안 계정 삭제 경로를 요구한다)
//
// [순서] (Play 게임즈 전용 로그인, 2026-12-23)
//   지우는 것은 UGS 쪽 둘이다: ① 확인 → ② Cloud Save 데이터 → ③ UGS 플레이어 계정.
//
//   삭제는 되돌릴 수 없으므로 「지우려는 계정이 맞는가」를 먼저 확인한다.
//     - 지금 로그인한 PlayerId 가 이번 실행에서 로그인한 PlayerId(LoginSessionState.LoginPlayerId)와 같은가
//     - 그 계정이 Play 게임즈에 연결돼 있는가(서버에 물어 확인)
//   하나라도 다르거나 확인하지 못하면 아무것도 지우지 않는다. PlayerId 는 각 단계 직전에도 다시 비교한다.
//   에디터 개발용 계정은 Play 게임즈에 연결돼 있지 않으므로 여기서 막힌다(정해진 동작).
//
//   다 지우면 폰에 「계정을 삭제했음」 표시를 남긴다. 사용자가 「새로 시작하기」를 누르기 전에는
//   자동 로그인하지 않는다 — 자동 로그인하면 방금 지운 계정 대신 새 계정이 바로 만들어지기 때문이다.
//   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
//
// [중간 실패]
//   지운 단계는 이 객체가 기억한다. 같은 객체로 다시 부르면 남은 단계부터 이어서 지운다
//   (ProfileView 는 화면에 머무는 동안 같은 객체를 쓴다).
//
// 규칙 원본: AuthSystemRules.md 「계정 삭제」 절.
// Task: Assets/_Project/Docs/_Tasks/2026-12-22/00_19_muse-findings-fixes/Plan.md 3절.
//
// Application 레이어 — 순수 C# + Task. SDK 타입을 쓰지 않는다.
// ============================================================================

using System;
using System.Threading.Tasks;

namespace Hexiege.Application
{
    /// <summary>계정 삭제 결과.</summary>
    public enum AccountDeletionResult
    {
        /// <summary>Cloud Save 데이터와 UGS 계정을 모두 지웠다. 로그인 화면으로 보낸다.</summary>
        Deleted,

        /// <summary>어느 단계에서 실패했다. <see cref="AccountDeletionUseCase.FailedStage"/> 로 단계를 본다.</summary>
        Failed
    }

    /// <summary>계정 삭제 단계.</summary>
    public enum AccountDeletionStage
    {
        None,
        /// <summary>시작 전 확인(로그인 상태 · 계정 일치 · Play 게임즈 연결).</summary>
        Precheck,
        /// <summary>② Cloud Save 데이터 삭제.</summary>
        CloudSave,
        /// <summary>③ UGS 플레이어 계정 삭제.</summary>
        UgsAccount
    }

    /// <summary>
    /// 앱 안 계정 삭제 UseCase. ProfileView 의 「계정 삭제」 버튼에서 호출한다.
    /// </summary>
    public class AccountDeletionUseCase
    {
        // ====================================================================
        // 의존성
        // ====================================================================

        private readonly IUgsAuthenticationService _ugsService;
        private readonly IPlayerProfileService _profileService;
        private readonly ILoginFlagStore _flags;

        // ====================================================================
        // 진행 상태 — 중간 실패 뒤 다시 누르면 남은 단계부터 잇는다
        // ====================================================================

        /// <summary>
        /// Cloud Save 까지 지운 계정의 PlayerId. 비어 있으면 아직 아무것도 지우지 않았다.
        /// 다시 눌렀을 때 같은 계정이면 UGS 계정 삭제부터 잇고, 다른 계정이면 이어가지 않고 처음부터 확인한다.
        /// </summary>
        private string _cloudSaveDeletedPlayerId = string.Empty;

        /// <summary>Failed 일 때 실패한 단계.</summary>
        public AccountDeletionStage FailedStage { get; private set; }

        /// <summary>Failed 일 때 원인 예외(로그·문구 선택용). 없으면 null.</summary>
        public Exception LastError { get; private set; }

        /// <summary>필요한 구현체를 받아 만든다.</summary>
        /// <param name="ugsService">UGS 세션 · 계정 삭제.</param>
        /// <param name="profileService">Cloud Save 데이터 삭제.</param>
        /// <param name="flags">폰에 남기는 표시.</param>
        public AccountDeletionUseCase(IUgsAuthenticationService ugsService,
                                      IPlayerProfileService profileService,
                                      ILoginFlagStore flags)
        {
            _ugsService = ugsService ?? throw new ArgumentNullException(nameof(ugsService));
            _profileService = profileService ?? throw new ArgumentNullException(nameof(profileService));
            _flags = flags ?? throw new ArgumentNullException(nameof(flags));
        }

        // ====================================================================
        // 공개 API
        // ====================================================================

        /// <summary>
        /// 계정을 영구 삭제한다. 예외를 밖으로 던지지 않고 결과 코드로 돌려준다.
        /// 호출자는 확인 창으로 사용자 동의를 받은 뒤에만 부른다(AuthSystemRules 「계정 삭제」 규칙).
        /// </summary>
        public async Task<AccountDeletionResult> DeleteAccountAsync()
        {
            FailedStage = AccountDeletionStage.None;
            LastError = null;

            // ① 확인 — 여기서 멈추면 아무것도 지워지지 않는다.
            string targetId = LoginSessionState.LoginPlayerId;
            string blocked = DescribeMismatch(CurrentPlayerId(), targetId);
            if (blocked != null) return Block(AccountDeletionStage.Precheck, blocked);

            try
            {
                if (!await _ugsService.IsLinkedToGooglePlayGamesAsync())
                    return Block(AccountDeletionStage.Precheck, "NotLinked");
            }
            catch (Exception e)
            {
                // 확인하지 못한 것도 「확인 실패」다 — 지우지 않는다.
                return Fail(AccountDeletionStage.Precheck, e);
            }
            LogStage(AccountDeletionStage.Precheck, "Ok");

            // ② Cloud Save — 서버 응답을 기다리는 사이 계정이 바뀌었을 수 있어 직전에 다시 비교한다.
            if (!string.Equals(_cloudSaveDeletedPlayerId, targetId, StringComparison.Ordinal))
            {
                blocked = DescribeMismatch(CurrentPlayerId(), targetId);
                if (blocked != null) return Block(AccountDeletionStage.CloudSave, blocked);
                try
                {
                    await _profileService.DeleteAllPlayerDataAsync();
                }
                catch (Exception e)
                {
                    return Fail(AccountDeletionStage.CloudSave, e);
                }
                _cloudSaveDeletedPlayerId = targetId;
                LogStage(AccountDeletionStage.CloudSave, "Ok");
            }

            // ③ UGS 계정 — 되돌릴 수 없는 마지막 단계라 여기서도 다시 비교한다.
            blocked = DescribeMismatch(CurrentPlayerId(), targetId);
            if (blocked != null) return Block(AccountDeletionStage.UgsAccount, blocked);
            try
            {
                await _ugsService.DeleteAccountAsync();
            }
            catch (Exception e)
            {
                return Fail(AccountDeletionStage.UgsAccount, e);
            }

            // 표시를 세션 정리보다 먼저 저장한다 — 정리 도중 앱이 꺼져도 다음 실행이 자동 로그인하지 않게.
            _flags.AccountDeletedPending = true;
            _flags.HasLoggedInOnce = false;
            _cloudSaveDeletedPlayerId = string.Empty;
            LogStage(AccountDeletionStage.UgsAccount, "Ok");

            LoginSessionState.ClearLogin();
            SignOutQuietly();
            return AccountDeletionResult.Deleted;
        }

        // ====================================================================
        // 보조
        // ====================================================================

        /// <summary>지금 로그인한 PlayerId. 초기화 전이거나 로그인하지 않았으면 빈 문자열.</summary>
        private string CurrentPlayerId()
        {
            try
            {
                return _ugsService.IsInitialized && _ugsService.IsSignedIn
                    ? _ugsService.PlayerId ?? string.Empty
                    : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty; // 확인하지 못함 → 아래 판정에서 삭제를 막는다
            }
        }

        /// <summary>
        /// 지금 계정이 지우려는 계정과 다르면 그 이유를, 같으면 null 을 돌려준다(판정만 하는 함수).
        /// </summary>
        /// <param name="currentPlayerId">지금 로그인한 PlayerId.</param>
        /// <param name="targetPlayerId">이번 실행에서 로그인한 PlayerId.</param>
        public static string DescribeMismatch(string currentPlayerId, string targetPlayerId)
        {
            if (string.IsNullOrEmpty(currentPlayerId) || string.IsNullOrEmpty(targetPlayerId)) return "NotSignedIn";
            return string.Equals(currentPlayerId, targetPlayerId, StringComparison.Ordinal) ? null : "AccountMismatch";
        }

        /// <summary>계정이 맞지 않아 더 지우지 않고 멈춘다.</summary>
        private AccountDeletionResult Block(AccountDeletionStage stage, string reason)
        {
            FailedStage = stage;
            LogStage(stage, reason);
            return AccountDeletionResult.Failed;
        }

        private AccountDeletionResult Fail(AccountDeletionStage stage, Exception e)
        {
            FailedStage = stage;
            LastError = e;
            LogStage(stage, "Failed");
            return AccountDeletionResult.Failed;
        }

        /// <summary>
        /// 삭제 뒤 세션과 저장된 토큰을 정리한다. 이미 지운 계정이라 실패해도 결과를 바꾸지 않는다
        /// (남은 토큰은 다음 로그인이 맨 앞에서 다시 정리한다).
        /// </summary>
        private void SignOutQuietly()
        {
            try { _ugsService.SignOutCurrentSession(clearCredentials: true); }
            catch (Exception e)
            {
                GameLog.Ops.Warn(LogEvent.UgsSignOutFailed, "Auth", nameof(AccountDeletionUseCase),
                                 "계정 삭제 후 UGS 세션 정리 실패", e, "Step=AfterAccountDelete");
            }
        }

        /// <summary>
        /// 단계 로그. Result 값: Ok · NotSignedIn · AccountMismatch · NotLinked · Failed.
        /// </summary>
        private static void LogStage(AccountDeletionStage stage, string result)
        {
            PlayGamesLoginUseCase.LogDiag("Delete", $"Stage={stage}, Result={result}", nameof(AccountDeletionUseCase));
        }
    }
}
