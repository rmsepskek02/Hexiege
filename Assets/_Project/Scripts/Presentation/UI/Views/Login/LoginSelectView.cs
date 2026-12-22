// ============================================================================
// LoginSelectView.cs
// 로그인 방식 선택 화면.
//
// 역할:
//   - Google 로그인 / 이메일 로그인 / 익명으로 시작 3가지 진입점 제공
//   - Google 로그인 즉시 실행
//   - 이메일 로그인 → EmailLoginView 로 전환
//   - 익명으로 시작 → AnonymousWarningPopup 표시 (즉시 익명 로그인하지 않음)
//   - 비동기 호출 중에는 버튼 비활성화 + 로딩 인디케이터 표시
//
// AuthSystemRules.md 규칙:
//   - 익명 버튼은 즉시 로그인하지 않고 경고 팝업을 먼저 표시한다.
//
// [2026-12-23 변경 — Play 게임즈 전용 로그인. 지금 동작은 이 문단이 기준이다]
//   이제 이 화면은 「로그인하지 못했을 때」와 「계정을 삭제한 뒤」에만 보인다.
//   씬을 고치지 않고 기존 버튼을 다시 쓴다.
//     - Google 버튼 → 「로그인 다시 시도」 또는 「새로 시작하기」
//     - 이메일 버튼 → 「AI 대전 하기」 (한 번 로그인한 폰에서만 보임)
//     - 익명 버튼   → 항상 숨김
//   무엇을 보여줄지와 눌렀을 때의 처리는 LoginBootstrapper 가 정하고, 여기는 표시만 맡는다.
//   Task: Assets/_Project/Docs/_Tasks/2026-12-23/00_29_play-games-login/Plan.md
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
    /// <summary>
    /// 로그인 방식 선택 화면 View.
    /// </summary>
    public class LoginSelectView : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("버튼")]
        [Tooltip("Google 로그인 버튼.")]
        [SerializeField] private Button _googleLoginButton;

        [Tooltip("이메일 로그인 / 회원가입 화면으로 이동하는 버튼.")]
        [SerializeField] private Button _emailLoginButton;

        [Tooltip("익명으로 시작하기 버튼 (경고 팝업 표시).")]
        [SerializeField] private Button _anonymousButton;

        [Header("상태 표시")]
        [Tooltip("오류 / 안내 메시지 표시 텍스트.")]
        [SerializeField] private TextMeshProUGUI _statusText;

        // ====================================================================
        // 의존성
        // ====================================================================

        private LoginRootView _rootView;
        private LoginUseCase _loginUseCase;
        private LoginBootstrapper _bootstrapper;
        // [2026-12-17 삭제] 프로필 UseCase 칸(_profileUseCase)은 지웠다. 로그인 뒤 다음 화면 판단을
        //   LoginBootstrapper.DecideNextAfterLoginAsync() 한 곳이 하게 되면서 아무도 읽지 않게 됐다.
        //   사용자 결정 「바로 삭제」(Plan 13절).

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// LoginBootstrapper 에서 호출. 의존성 + 버튼 리스너 등록.
        /// </summary>
        public void Initialize(
            LoginRootView rootView, LoginUseCase loginUseCase, LoginBootstrapper bootstrapper)
        {
            _rootView = rootView;
            _loginUseCase = loginUseCase;
            _bootstrapper = bootstrapper;

            // [2026-12-23 이전] Google 로그인 · 이메일 화면 열기 · 익명 경고 팝업에 연결돼 있었다.
            // if (_googleLoginButton != null)
            //     _googleLoginButton.onClick.AddListener(OnGoogleLoginClicked);
            //
            // if (_emailLoginButton != null)
            //     _emailLoginButton.onClick.AddListener(OnEmailLoginClicked);
            //
            // if (_anonymousButton != null)
            //     _anonymousButton.onClick.AddListener(OnAnonymousClicked);
            if (_googleLoginButton != null)
                _googleLoginButton.onClick.AddListener(OnLoginButtonClicked);

            if (_emailLoginButton != null)
                _emailLoginButton.onClick.AddListener(OnAiBattleClicked);

            SetButtonVisible(_anonymousButton, false);
            SetButtonVisible(_emailLoginButton, false);
            FixStatusTextLayout();
            ClearStatus();
        }

        private void OnDestroy()
        {
            // 리스너 정리 (씬 전환 시 누수 방지)
            if (_googleLoginButton != null) _googleLoginButton.onClick.RemoveAllListeners();
            if (_emailLoginButton != null) _emailLoginButton.onClick.RemoveAllListeners();
            if (_anonymousButton != null) _anonymousButton.onClick.RemoveAllListeners();
        }

        // ====================================================================
        // 상태별 표시 (2026-12-23 Play 게임즈 전용 로그인)
        // ====================================================================

        /// <summary>로그인 실패 안내를 준비한다. 화면을 여는 일은 LoginRootView.ShowLoginSelect 가 한다.</summary>
        /// <param name="message">실패 이유.</param>
        /// <param name="showAiButton">「AI 대전 하기」 버튼을 보여줄지.</param>
        public void ShowFailure(string message, bool showAiButton)
        {
            SetButtonLabel(_googleLoginButton, "로그인 다시 시도");
            SetButtonLabel(_emailLoginButton, "AI 대전 하기");
            SetButtonVisible(_emailLoginButton, showAiButton);
            SetStatus(message);
        }

        /// <summary>계정 삭제 뒤 안내를 준비한다. 버튼은 「새로 시작하기」 하나뿐이다.</summary>
        public void ShowAccountDeleted()
        {
            SetButtonLabel(_googleLoginButton, "새로 시작하기");
            SetButtonVisible(_emailLoginButton, false);
            SetStatus("계정을 삭제했어요");
        }

        // ====================================================================
        // 버튼 콜백
        // ====================================================================

        /// <summary>「로그인 다시 시도」 · 「새로 시작하기」. 결과 화면은 LoginBootstrapper 가 정한다.</summary>
        private async void OnLoginButtonClicked()
        {
            if (_bootstrapper == null) return;
            SetButtonsInteractable(false);
            try
            {
                await _bootstrapper.RetryLoginAsync();
            }
            finally
            {
                // 로그인에 성공하면 씬이 바뀌어 이 오브젝트가 사라졌을 수 있다.
                if (this != null) SetButtonsInteractable(true);
            }
        }

        /// <summary>「AI 대전 하기」. 로그인하지 않고 제한된 로비로 간다.</summary>
        private void OnAiBattleClicked()
        {
            if (_bootstrapper != null) _bootstrapper.EnterLobbyWithoutLogin();
        }

        // [2026-12-23 비활성화] Firebase Google 로그인 · 이메일 화면 열기 · 익명 경고. 사용자 테스트 통과 뒤 지운다(WORKFLOW [4]).
        // /// <summary>
        // /// Google 로그인 버튼 클릭. 즉시 LoginUseCase.SignInWithGoogleAsync() 실행.
        // /// </summary>
        // private async void OnGoogleLoginClicked()
        // {
        //     ClearStatus();
        //     SetButtonsInteractable(false);
        //     _bootstrapper.ShowLoading(true);
        //
        //     try
        //     {
        //         LoginResult result = await _loginUseCase.SignInWithGoogleAsync();
        //
        //         if (result == LoginResult.Success)
        //         {
        //             // 최초 로그인(Cloud Save 에 닉네임 없음) 여부를 확인해 분기한다.
        //             //   최초  → 닉네임 설정 화면(Google 경로) 표시
        //             //   재로그인 → 곧바로 Lobby 씬 이동
        //             // ⚠️ 이 최초 로그인 분기는 AuthSystemRules.md 에 해당 규칙 조항이 없다.
        //             //    (Google 로그인 절에는 규칙이 두 개뿐이고 닉네임 설정 분기를 다루지 않는다.)
        //             // [이전] bool isFirst = _profileUseCase != null && await _profileUseCase.IsFirstLogin();
        //             // [이전] if (isFirst) _rootView.ShowNicknameSetup(isGooglePath: true);
        //             // [이전] else _bootstrapper.GoToNextScene();
        //             // [2026-12-17 Plan 13절] 서버 연결 · 닉네임을 확인해 다음 화면을 정한다.
        //             //   「그 외」 실패면 안내 팝업만 띄우고 이 화면에 머문다(버튼을 다시 누르면 다시 시도).
        //             LoginBootstrapper.AfterLoginStep step = await _bootstrapper.DecideNextAfterLoginAsync("Google");
        //             if (this == null) return;
        //             if (step == LoginBootstrapper.AfterLoginStep.NicknameSetup)
        //                 _rootView.ShowNicknameSetup(isGooglePath: true);
        //             else if (step == LoginBootstrapper.AfterLoginStep.Lobby)
        //                 _bootstrapper.GoToNextScene();
        //             else if (_rootView != null)
        //                 _rootView.ShowLoginErrorPopup();
        //             return;
        //         }
        //
        //         ShowError(_loginUseCase.LastError);
        //     }
        //     finally
        //     {
        //         _bootstrapper.ShowLoading(false);
        //         SetButtonsInteractable(true);
        //     }
        // }
        //
        // /// <summary>
        // /// 이메일 로그인 버튼 클릭 → EmailLoginView 로 전환.
        // /// </summary>
        // private void OnEmailLoginClicked()
        // {
        //     ClearStatus();
        //     _rootView.ShowEmailLogin();
        // }
        //
        // /// <summary>
        // /// 익명으로 시작 버튼 클릭 → 경고 팝업 표시 (즉시 로그인 X).
        // /// </summary>
        // private void OnAnonymousClicked()
        // {
        //     ClearStatus();
        //     _rootView.ShowAnonymousWarning();
        // }

        // ====================================================================
        // UI 상태 헬퍼
        // ====================================================================

        /// <summary>
        /// 비동기 호출 중에는 모든 버튼을 비활성화 — 중복 호출 방지.
        /// </summary>
        private void SetButtonsInteractable(bool interactable)
        {
            if (_googleLoginButton != null) _googleLoginButton.interactable = interactable;
            if (_emailLoginButton != null) _emailLoginButton.interactable = interactable;
            if (_anonymousButton != null) _anonymousButton.interactable = interactable;
        }

        // [2026-12-23 비활성화] Firebase 로그인 오류 표시.
        // /// <summary>오류 메시지 표시. AuthException 의 Message 를 그대로 사용한다.</summary>
        // private void ShowError(AuthException error)
        // {
        //     if (_statusText == null || error == null) return;
        //     _statusText.text = error.Message;
        //
        //     // 네트워크 오류는 별도 팝업으로도 안내 (AuthSystemRules.md 오류 처리 규칙 1).
        //     if (error.Reason == AuthErrorReason.NetworkError && _rootView != null)
        //         _rootView.ShowNetworkErrorPopup();
        // }

        /// <summary>상태 텍스트 초기화.</summary>
        private void ClearStatus()
        {
            if (_statusText != null) _statusText.text = string.Empty;
        }

        private void SetStatus(string text)
        {
            if (_statusText != null) _statusText.text = text ?? string.Empty;
        }

        /// <summary>버튼 안의 글자를 바꾼다. 같은 버튼을 상태에 따라 다른 이름으로 쓰기 때문이다.</summary>
        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null) return;
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null) text.text = label;
        }

        /// <summary>
        /// 버튼을 보이거나 숨긴다. SetActive 대신 CanvasGroup 을 쓴다(공통 UI 규칙 5 — 배치가 흔들리지 않게).
        /// </summary>
        private static void SetButtonVisible(Button button, bool visible)
        {
            if (button == null) return;
            if (!button.TryGetComponent(out CanvasGroup group))
                group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }

        /// <summary>
        /// 안내 문구 칸의 위치를 바로잡는다.
        /// 씬에는 세로 기준점(앵커)의 아래 · 위 값이 0.9 / 0.8 로 뒤집혀 있어 칸 높이가 음수다.
        /// 문구가 비어 있던 동안에는 드러나지 않았지만, 이제 실패 이유를 항상 여기에 보여주므로
        /// 화면 위쪽의 정상적인 칸(제목 위)으로 고치고, 긴 문구는 줄을 바꾸거나 글자를 조금 줄여 맞춘다.
        /// </summary>
        private void FixStatusTextLayout()
        {
            if (_statusText == null) return;
            RectTransform rect = _statusText.rectTransform;
            rect.anchorMin = new Vector2(0.08f, 0.80f);
            rect.anchorMax = new Vector2(0.92f, 0.94f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _statusText.textWrappingMode = TextWrappingModes.Normal;
            _statusText.enableAutoSizing = true;
            _statusText.fontSizeMin = 36f;
            _statusText.fontSizeMax = 54f;
            _statusText.alignment = TextAlignmentOptions.Center;
            _statusText.raycastTarget = false; // 글자가 버튼 입력을 가로채지 않게
        }
    }
}
