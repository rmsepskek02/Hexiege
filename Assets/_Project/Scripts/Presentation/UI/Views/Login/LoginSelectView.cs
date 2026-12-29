// ============================================================================
// LoginSelectView.cs
// 로그인 안내 화면 — 「로그인하지 못했을 때」와 「계정을 삭제한 뒤」에만 보인다.
//
// 버튼 (Play 게임즈 전용 로그인, 2026-12-23):
//   씬의 기존 버튼을 다시 쓰므로 필드 이름과 실제 쓰임이 다르다.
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
using Hexiege.Bootstrap;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 로그인 안내 화면 View.
    /// </summary>
    public class LoginSelectView : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("버튼")]
        [Tooltip("「로그인 다시 시도」 · 「새로 시작하기」 버튼.")]
        [SerializeField] private Button _googleLoginButton;

        [Tooltip("「AI 대전 하기」 버튼. 한 번 로그인한 폰에서만 보인다.")]
        [SerializeField] private Button _emailLoginButton;

        [Tooltip("쓰지 않는 버튼. 항상 숨긴다.")]
        [SerializeField] private Button _anonymousButton;

        [Header("상태 표시")]
        [Tooltip("오류 / 안내 메시지 표시 텍스트.")]
        [SerializeField] private TextMeshProUGUI _statusText;

        // ====================================================================
        // 의존성
        // ====================================================================

        private LoginBootstrapper _bootstrapper;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// LoginBootstrapper 에서 호출. 의존성 + 버튼 리스너 등록.
        /// </summary>
        public void Initialize(LoginBootstrapper bootstrapper)
        {
            _bootstrapper = bootstrapper;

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
