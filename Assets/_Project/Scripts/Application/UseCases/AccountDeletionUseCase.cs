// ============================================================================
// AccountDeletionUseCase.cs
// 앱 안에서 내 계정을 영구 삭제하는 흐름을 조율한다.
// (2026-12-22 신설 — 뮤즈 테스트 보고 발견 3: Google Play 정책은 앱 안 계정 삭제 경로를 요구한다)
//
// [2026-12-23 변경 — Play 게임즈 전용 로그인. 지금 동작은 이 문단이다]
//   지우는 것은 UGS 쪽 둘뿐이다: ① 확인 → ② Cloud Save 데이터 → ③ UGS 플레이어 계정.
//   Firebase 는 더 이상 로그인에 쓰지 않으므로 부르지 않는다(이전 순서는 아래에 주석으로 남겨 둔다).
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
// ----------------------------------------------------------------------------
// 아래는 2026-12-22 버전(Firebase 포함)의 설명이다. 비활성화한 코드를 읽을 때만 참고한다.
//
// [무엇을 지우나 — 초급자용 설명]
//   우리 게임의 계정은 세 군데에 나뉘어 있다.
//     ① Firebase 사용자   : 로그인 자체(게스트 / Google / 이메일)
//     ② UGS 플레이어 계정  : 멀티플레이·Cloud Save 를 쓰는 계정(PlayerId)
//     ③ Cloud Save 데이터 : 닉네임·전적 등 ②에 딸린 저장 데이터
//   세 군데를 모두 지워야 "계정 삭제"다. Firebase 만 지우면 ②③이 그대로 남는다.
//
// [순서 — 사용자 결정 2026-12-22, Plan D1 추천안]
//   실계정(Google·이메일): ① Firebase → ③ Cloud Save → ② UGS
//     - Firebase 는 오래전에 로그인한 사용자의 삭제를 「최근 로그인 필요」로 거부할 때가 많다.
//       맨 먼저 시도하면, 거부됐을 때 아무것도 지워지지 않은 채로 "다시 로그인한 뒤 삭제"를 안내할 수 있다.
//     - Firebase 를 지운 뒤에도 UGS 세션은 그대로 살아 있으므로 ③② 를 이어서 지울 수 있다.
//   게스트: ③ Cloud Save → ② UGS → ① Firebase(실패해도 계속)
//     - 게스트는 로그아웃하면 다시 들어올 수 없으므로 "다시 로그인" 안내가 불가능하다.
//       그래서 개인 데이터가 있는 ②③ 부터 지운다. 게스트 Firebase 익명 계정에는 개인 데이터가 없다.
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
        /// <summary>세 군데 모두 지웠다(게스트 Firebase 익명 계정만 실패한 경우 포함). 로그인 화면으로 보낸다.</summary>
        Deleted,

        /// <summary>
        /// 실계정에서 Firebase 가 「최근 로그인 필요」로 거부했다. 아무것도 지우지 않았고 로그아웃했다.
        /// 다시 로그인한 뒤 삭제를 한 번 더 눌러야 한다.
        /// </summary>
        NeedsRelogin,

        /// <summary>어느 단계에서 실패했다. <see cref="AccountDeletionUseCase.FailedStage"/> 로 단계를 본다.</summary>
        Failed
    }

    /// <summary>계정 삭제 단계.</summary>
    public enum AccountDeletionStage
    {
        None,
        /// <summary>시작 전 확인(로그인 상태 · 계정 일치 · Play 게임즈 연결).</summary>
        Precheck,
        /// <summary>① Firebase 사용자 삭제. [2026-12-23] 더 이상 쓰지 않는다.</summary>
        Firebase,
        /// <summary>③ Cloud Save 데이터 삭제.</summary>
        CloudSave,
        /// <summary>② UGS 플레이어 계정 삭제.</summary>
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

        // [2026-12-23 비활성화] private readonly IAuthenticationService _authService;
        private readonly IUgsAuthenticationService _ugsService;
        private readonly IPlayerProfileService _profileService;
        private readonly ILoginFlagStore _flags;

        // ====================================================================
        // 진행 상태 — 중간 실패 뒤 다시 누르면 남은 단계부터 잇는다
        // ====================================================================

        // [2026-12-23 비활성화] Firebase 를 함께 지우던 때의 진행 상태.
        // private bool _started;
        // private bool _wasAnonymous;
        // private bool _firebaseDeleted;
        // private bool _ugsDeleted;

        /// <summary>
        /// Cloud Save 까지 지운 계정의 PlayerId. 비어 있으면 아직 아무것도 지우지 않았다.
        /// 다시 눌렀을 때 같은 계정이면 UGS 계정 삭제부터 잇고, 다른 계정이면 이어가지 않고 처음부터 확인한다.
        /// </summary>
        private string _cloudSaveDeletedPlayerId = string.Empty;

        /// <summary>Failed 일 때 실패한 단계.</summary>
        public AccountDeletionStage FailedStage { get; private set; }

        /// <summary>Failed 일 때 원인 예외(로그·문구 선택용). 없으면 null.</summary>
        public Exception LastError { get; private set; }

        // [2026-12-23 비활성화] Play 게임즈 계정만 있으므로 게스트 구분과 Firebase 진행 상태가 없다.
        // public bool WasAnonymous => _wasAnonymous;
        // public bool FirebaseDeleted => _firebaseDeleted;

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

        // ====================================================================
        // [2026-12-23 비활성화] Firebase 를 함께 지우던 2026-12-22 버전
        //   사용자 테스트 통과 뒤 지운다(WORKFLOW [4] 기존 로직 제거 규칙).
        // ====================================================================

        // public AccountDeletionUseCase(IAuthenticationService authService,
        //                               IUgsAuthenticationService ugsService,
        //                               IPlayerProfileService profileService)
        // {
        //     _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        //     _ugsService = ugsService ?? throw new ArgumentNullException(nameof(ugsService));
        //     _profileService = profileService ?? throw new ArgumentNullException(nameof(profileService));
        // }
        //
        // // ====================================================================
        // // 공개 API
        // // ====================================================================
        //
        // /// <summary>
        // /// 계정을 영구 삭제한다. 예외를 밖으로 던지지 않고 결과 코드로 돌려준다.
        // /// 호출자는 확인 창으로 사용자 동의를 받은 뒤에만 부른다(AuthSystemRules 「계정 삭제」 규칙).
        // /// </summary>
        // public async Task<AccountDeletionResult> DeleteAccountAsync()
        // {
        //     FailedStage = AccountDeletionStage.None;
        //     LastError = null;
        //
        //     if (!_started)
        //     {
        //         // 첫 시작 확인 — Firebase 로그인과 UGS 세션이 모두 있어야 세 군데를 지울 수 있다.
        //         //   UGS 세션이 없는데 Firebase 부터 지우면 ②③ 을 지울 길이 사라진다.
        //         if (!_authService.IsLoggedIn || !_ugsService.IsSignedIn)
        //         {
        //             FailedStage = AccountDeletionStage.Precheck;
        //             LogStage(AccountDeletionStage.Precheck, "NotSignedIn",
        //                      $"Firebase={_authService.IsLoggedIn}, Ugs={_ugsService.IsSignedIn}");
        //             return AccountDeletionResult.Failed;
        //         }
        //         _wasAnonymous = _authService.IsAnonymous;
        //         _started = true;
        //     }
        //
        //     return _wasAnonymous ? await DeleteGuestAsync() : await DeleteRealAccountAsync();
        // }
        //
        // // ====================================================================
        // // 실계정 — ① Firebase → ③ Cloud Save → ② UGS
        // // ====================================================================
        //
        // private async Task<AccountDeletionResult> DeleteRealAccountAsync()
        // {
        //     if (!_firebaseDeleted)
        //     {
        //         try
        //         {
        //             await _authService.DeleteCurrentUserAsync();
        //             _firebaseDeleted = true;
        //             LogStage(AccountDeletionStage.Firebase, "Ok");
        //         }
        //         catch (AuthException e) when (e.Reason == AuthErrorReason.RequiresRecentLogin)
        //         {
        //             // 아무것도 지우지 않았다 — 로그아웃시키고 다시 로그인하게 한다.
        //             LogStage(AccountDeletionStage.Firebase, "NeedsRelogin");
        //             await SignOutQuietlyAsync(clearUgsCredentials: false);
        //             _started = false; // 다시 로그인하면 새로 시작한다
        //             return AccountDeletionResult.NeedsRelogin;
        //         }
        //         catch (Exception e)
        //         {
        //             return Fail(AccountDeletionStage.Firebase, e);
        //         }
        //     }
        //
        //     AccountDeletionResult? ugsResult = await DeleteUgsSideAsync();
        //     if (ugsResult.HasValue) return ugsResult.Value;
        //
        //     await SignOutQuietlyAsync(clearUgsCredentials: true);
        //     LogStage(AccountDeletionStage.None, "Deleted", "Account=Real");
        //     return AccountDeletionResult.Deleted;
        // }
        //
        // // ====================================================================
        // // 게스트 — ③ Cloud Save → ② UGS → ① Firebase(실패해도 계속)
        // // ====================================================================
        //
        // private async Task<AccountDeletionResult> DeleteGuestAsync()
        // {
        //     AccountDeletionResult? ugsResult = await DeleteUgsSideAsync();
        //     if (ugsResult.HasValue) return ugsResult.Value;
        //
        //     if (!_firebaseDeleted)
        //     {
        //         try
        //         {
        //             await _authService.DeleteCurrentUserAsync();
        //             _firebaseDeleted = true;
        //             LogStage(AccountDeletionStage.Firebase, "Ok");
        //         }
        //         catch (Exception e)
        //         {
        //             // 게스트 Firebase 익명 계정에는 개인 데이터가 없고, 로그아웃하면 다시 들어올 수 없다.
        //             //   개인 데이터(②③)는 이미 지웠으므로 삭제 완료로 본다(Plan D1).
        //             LogStage(AccountDeletionStage.Firebase, "SkippedGuest", $"Exception={e.GetType().Name}");
        //         }
        //     }
        //
        //     await SignOutQuietlyAsync(clearUgsCredentials: true);
        //     LogStage(AccountDeletionStage.None, "Deleted", "Account=Guest");
        //     return AccountDeletionResult.Deleted;
        // }
        //
        // // ====================================================================
        // // 공통 — ③ Cloud Save → ② UGS
        // // ====================================================================
        //
        // /// <summary>UGS 쪽(데이터 → 계정)을 지운다. 실패하면 Failed 결과, 끝까지 성공하면 null.</summary>
        // private async Task<AccountDeletionResult?> DeleteUgsSideAsync()
        // {
        //     if (!_cloudSaveDeleted)
        //     {
        //         try
        //         {
        //             await _profileService.DeleteAllPlayerDataAsync();
        //             _cloudSaveDeleted = true;
        //             LogStage(AccountDeletionStage.CloudSave, "Ok");
        //         }
        //         catch (Exception e)
        //         {
        //             return Fail(AccountDeletionStage.CloudSave, e);
        //         }
        //     }
        //
        //     if (!_ugsDeleted)
        //     {
        //         try
        //         {
        //             await _ugsService.DeleteAccountAsync();
        //             _ugsDeleted = true;
        //             LogStage(AccountDeletionStage.UgsAccount, "Ok");
        //         }
        //         catch (Exception e)
        //         {
        //             return Fail(AccountDeletionStage.UgsAccount, e);
        //         }
        //     }
        //     return null;
        // }
        //
        // // ====================================================================
        // // 보조
        // // ====================================================================
        //
        // private AccountDeletionResult Fail(AccountDeletionStage stage, Exception e)
        // {
        //     FailedStage = stage;
        //     LastError = e;
        //     LogStage(stage, "Failed", $"Exception={e?.GetType().Name}");
        //     return AccountDeletionResult.Failed;
        // }
        //
        // /// <summary>
        // /// 세션을 정리한다. 이미 지운 계정이라 실패해도 결과를 바꾸지 않는다(로그만 남김).
        // /// </summary>
        // /// <param name="clearUgsCredentials">
        // /// true: UGS 에 저장된 자격도 지운다(삭제 완료 — 다음 로그인이 지운 계정을 다시 찾지 않게).
        // /// false: 기본 로그아웃(재로그인 안내 — 아무것도 지우지 않은 경우).
        // /// </param>
        // private async Task SignOutQuietlyAsync(bool clearUgsCredentials)
        // {
        //     try { _ugsService.SignOutCurrentSession(clearUgsCredentials); }
        //     catch (Exception e)
        //     {
        //         GameLog.Dev.Warn("Auth", nameof(AccountDeletionUseCase), "계정 삭제 후 UGS 세션 정리 실패",
        //                          $"Exception={e.GetType().Name}");
        //     }
        //
        //     try { await _authService.SignOutAsync(); }
        //     catch (Exception e)
        //     {
        //         GameLog.Dev.Warn("Auth", nameof(AccountDeletionUseCase), "계정 삭제 후 Firebase 로그아웃 실패",
        //                          $"Exception={e.GetType().Name}");
        //     }
        // }
        //
        // /// <summary>
        // /// 단계 로그. 잠정 판정: 개발(되돌릴 수 없는 조작이라 계속 남긴다 — Plan 진단 로그 표 T2~T4).
        // /// </summary>
        // private void LogStage(AccountDeletionStage stage, string result, string extra = null)
        // {
        //     string data = $"Stage={stage}, Result={result}, Guest={_wasAnonymous}";
        //     if (!string.IsNullOrEmpty(extra)) data += ", " + extra;
        //     GameLog.Dev.Info("Auth", nameof(AccountDeletionUseCase), "[MUSE-1222] AccountDelete", data);
        // }
    }
}
