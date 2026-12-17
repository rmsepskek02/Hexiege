// ============================================================================
// EmailVerifyView.cs
// 이메일 인증 대기 화면.
//
// 역할:
//   - 인증 메일이 발송된 이메일 주소 표시
//   - "인증 완료 확인" 버튼: Firebase 서버에 재쿼리 → 인증이 끝났으면
//     저장된 닉네임이 없는 첫 로그인은 닉네임 설정 화면으로, 그 밖에는 Lobby 로 보낸다.
//   - "재발송" 버튼: 인증 메일 재발송
//
// AuthSystemRules.md 규칙:
//   - 인증 미완료 시 Lobby 이동 차단.
//   - 재발송 가능.
//   - 인증 완료 확인 = ReloadAsync() 후 IsEmailVerified 체크 (FirebaseAuthService 내부).
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Hexiege.Application;
using Hexiege.Bootstrap;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    public enum EmailVerificationOrigin
    {
        ExistingUnverifiedLogin,
        SignUpPending
    }

    /// <summary>
    /// 이메일 인증 대기 View.
    /// </summary>
    public class EmailVerifyView : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("표시")]
        [Tooltip("발송된 이메일 주소를 표시할 텍스트.")]
        [SerializeField] private TextMeshProUGUI _emailText;

        [Tooltip("안내 / 오류 메시지.")]
        [SerializeField] private TextMeshProUGUI _statusText;

        [Header("버튼")]
        [Tooltip("인증 완료 확인 버튼 — Firebase 서버에 재쿼리.")]
        [SerializeField] private Button _checkVerifyButton;

        [Tooltip("인증 메일 재발송 버튼.")]
        [SerializeField] private Button _resendButton;

        // ====================================================================
        // 의존성
        // ====================================================================

        private LoginRootView _rootView;
        private LoginUseCase _loginUseCase;
        private LoginBootstrapper _bootstrapper;
        // [2026-12-17 삭제] 프로필 UseCase 칸(_profileUseCase)은 지웠다. 로그인 뒤 다음 화면 판단을
        //   LoginBootstrapper.DecideNextAfterLoginAsync() 한 곳이 하게 되면서 아무도 읽지 않게 됐다.
        //   사용자 결정 「바로 삭제」(Plan 13절).
        private string _pendingEmail = string.Empty;
        private EmailVerificationOrigin _origin = EmailVerificationOrigin.ExistingUnverifiedLogin;

        // ====================================================================
        // 초기화
        // ====================================================================

        public void Initialize(
            LoginRootView rootView,
            LoginUseCase loginUseCase,
            LoginBootstrapper bootstrapper)
        {
            _rootView = rootView;
            _loginUseCase = loginUseCase;
            _bootstrapper = bootstrapper;

            if (_checkVerifyButton != null) _checkVerifyButton.onClick.AddListener(OnCheckVerifyClicked);
            if (_resendButton != null) _resendButton.onClick.AddListener(OnResendClicked);

            ClearStatus();
        }

        private void OnDestroy()
        {
            if (_checkVerifyButton != null) _checkVerifyButton.onClick.RemoveAllListeners();
            if (_resendButton != null) _resendButton.onClick.RemoveAllListeners();
        }

        // ====================================================================
        // Unity 생명주기 — 화면 활성화 시 이메일 주소 갱신
        // ====================================================================

        /// <summary>
        /// 이 오브젝트가 활성화될 때 현재 사용자의 이메일을 표시한다.
        /// ⚠️ 패널 전환으로는 호출되지 않는다 — 로그인 화면들은 CanvasGroup 의 alpha 만 바꿔
        ///    전환하므로 GameObject 는 계속 활성 상태이고, 이 콜백은 씬 진입 시 1회만 발화한다.
        ///    그래서 표시할 이메일은 화면을 여는 쪽이 PrepareForShow 로 명시 전달한다.
        /// </summary>
        private void OnEnable()
        {
            RefreshEmailText();
        }

        public void PrepareForShow(string email, EmailVerificationOrigin origin)
        {
            _pendingEmail = !string.IsNullOrWhiteSpace(email)
                ? email.Trim()
                : (_loginUseCase != null ? _loginUseCase.Email : string.Empty);
            _origin = origin;

            ClearStatus();
            RefreshEmailText();
        }

        public bool TryHandleBack()
        {
            if (_origin == EmailVerificationOrigin.SignUpPending)
            {
                ShowSignUpCancelConfirm();
                return true;
            }

            _ = SignOutAndReturnAsync();
            return true;
        }

        // ====================================================================
        // 인증 완료 확인
        // ====================================================================

        /// <summary>
        /// 인증 완료 확인 버튼 → LoginUseCase.CheckEmailVerifiedAsync().
        /// true 면 UGS 브릿지가 끝난 상태이므로 첫 로그인 여부로 갈라진다 —
        ///   첫 로그인(저장된 닉네임 없음) → 닉네임 설정 화면 / 그 밖 → Lobby 이동.
        /// false 면 안내 메시지만 표시한다.
        /// </summary>
        private async void OnCheckVerifyClicked()
        {
            ClearStatus();
            SetInteractable(false);
            _bootstrapper.ShowLoading(true);

            try
            {
                bool verified = await _loginUseCase.CheckEmailVerifiedAsync();

                if (verified)
                {
                    // [이전] bool isFirst = _profileUseCase != null && await _profileUseCase.IsFirstLogin();
                    // [2026-12-17 Plan 13절] 서버 연결 · 닉네임을 확인해 다음 화면을 정한다.
                    //   「그 외」 실패면 안내 팝업만 띄우고 인증 화면에 머문다(확인 버튼을 다시 누르면 다시 시도).
                    LoginBootstrapper.AfterLoginStep step = await _bootstrapper.DecideNextAfterLoginAsync("EmailVerified");
                    if (this == null) return;
                    if (step == LoginBootstrapper.AfterLoginStep.NicknameSetup)
                    {
                        _rootView.ShowNicknameSetup(isGooglePath: false);
                    }
                    else if (step == LoginBootstrapper.AfterLoginStep.Lobby)
                    {
                        _bootstrapper.GoToNextScene();
                    }
                    else if (_rootView != null)
                    {
                        _rootView.ShowLoginErrorPopup();
                    }
                    return;
                }

                // 인증 미완료 — 오류 또는 미인증 상태.
                if (_loginUseCase.LastError != null)
                    ShowError(_loginUseCase.LastError);
                else
                    SetStatus("아직 이메일 인증이 완료되지 않았습니다. 메일함을 다시 확인하세요.");
            }
            finally
            {
                _bootstrapper.ShowLoading(false);
                SetInteractable(true);
            }
        }

        // ====================================================================
        // 인증 메일 재발송
        // ====================================================================

        /// <summary>
        /// 재발송 버튼 → LoginUseCase.SendEmailVerificationAsync().
        /// </summary>
        private async void OnResendClicked()
        {
            ClearStatus();
            SetInteractable(false);
            _bootstrapper.ShowLoading(true);

            try
            {
                bool ok = await _loginUseCase.SendEmailVerificationAsync();

                if (ok)
                    SetStatus("인증 메일을 다시 발송했습니다. 메일함을 확인하세요.");
                else
                    ShowError(_loginUseCase.LastError);
            }
            finally
            {
                _bootstrapper.ShowLoading(false);
                SetInteractable(true);
            }
        }

        // ====================================================================
        // UI 헬퍼
        // ====================================================================

        private void SetInteractable(bool on)
        {
            if (_checkVerifyButton != null) _checkVerifyButton.interactable = on;
            if (_resendButton != null) _resendButton.interactable = on;
        }

        private void RefreshEmailText()
        {
            if (_emailText == null) return;

            string email = !string.IsNullOrWhiteSpace(_pendingEmail)
                ? _pendingEmail
                : (_loginUseCase != null ? _loginUseCase.Email : string.Empty);

            _emailText.text = string.IsNullOrWhiteSpace(email) ? "Checking email address" : email;
        }

        private void ShowSignUpCancelConfirm()
        {
            if (UIManager.Instance == null)
            {
                _ = DeletePendingUserAndReturnAsync();
                return;
            }

            UIManager.Instance.ShowConfirm(
                message: "이메일 인증을 취소하면 방금 만든 계정이 삭제됩니다. 가입을 취소할까요?",
                onConfirm: () => _ = DeletePendingUserAndReturnAsync(),
                onCancel: null,
                confirmLabel: "가입 취소",
                cancelLabel: "계속 인증");
        }

        private async System.Threading.Tasks.Task DeletePendingUserAndReturnAsync()
        {
            ClearStatus();
            SetInteractable(false);
            _bootstrapper.ShowLoading(true, "가입 취소 중...");

            try
            {
                bool ok = await _loginUseCase.DeleteCurrentUnverifiedEmailUserAsync();
                if (!ok)
                {
                    ShowError(_loginUseCase.LastError);
                    return;
                }

                _rootView.ReturnToPreviousPanelOrLoginSelect();
            }
            finally
            {
                _bootstrapper.ShowLoading(false);
                SetInteractable(true);
            }
        }

        private async System.Threading.Tasks.Task SignOutAndReturnAsync()
        {
            ClearStatus();
            SetInteractable(false);
            _bootstrapper.ShowLoading(true);

            try
            {
                await _loginUseCase.SignOutAsync();
                _rootView.ReturnToPreviousPanelOrLoginSelect();
            }
            finally
            {
                _bootstrapper.ShowLoading(false);
                SetInteractable(true);
            }
        }

        private void SetStatus(string text)
        {
            if (_statusText != null) _statusText.text = text ?? string.Empty;
        }

        private void ClearStatus() => SetStatus(string.Empty);

        private void ShowError(AuthException error)
        {
            if (error == null) return;
            SetStatus(error.Message);
            if (error.Reason == AuthErrorReason.NetworkError && _rootView != null)
                _rootView.ShowNetworkErrorPopup();
        }
    }
}
