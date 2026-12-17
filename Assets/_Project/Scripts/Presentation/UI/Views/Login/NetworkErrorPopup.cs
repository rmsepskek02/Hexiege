// ============================================================================
// NetworkErrorPopup.cs
// 네트워크 오류 발생 시 표시되는 안내 전용 팝업.
//
// 역할:
//   - 로그인/인증 과정에서 네트워크 연결 문제(NetworkError)가 감지되면 표시.
//   - 버튼은 두 개(확인 버튼, 우측 상단 닫기 버튼)이며 둘 다 팝업을 닫는다.
//     [2026-12-17] Show(onConfirm)로 「닫은 뒤 할 일」을 받으면 두 버튼 모두 닫은 뒤 그 일을 한다
//     (자동 로그인 다시 시도용). 받지 않으면 종전처럼 닫기만 한다.
//   - [2026-12-17] 본문 글자를 코드에서 넣는다. 씬의 MessageText 는 「메시지」 자리 글자만 있고
//     코드 연결이 없어, 안내 문구가 화면에 나오지 않던 문제를 고친다(씬 연결은 메뉴 스크립트
//     Hexiege/Setup/Login/Wire Network Error Popup).
//     Task: Assets/_Project/Docs/_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md 3-5.
//   - 팝업 외부(반투명 오버레이) 클릭으로는 닫지 않음 — 두 버튼 중 하나를 눌러야 닫힌다.
//
// 구조:
//   AnimatedPanel + BlockingOverlay 패턴은 AnonymousWarningPopup / ConfirmPopup 과 동일.
//   BlockingOverlay 는 UIManager 가 단일 소유하므로,
//   이 팝업은 UIManager.Instance?.ShowBlockingOverlay() / HideBlockingOverlay() 만 호출한다.
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 네트워크 오류 안내 팝업.
    /// 확인 버튼을 누르면 팝업이 닫히기만 한다.
    /// </summary>
    public class NetworkErrorPopup : MonoBehaviour
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("팝업 본체")]
        [Tooltip("팝업 등장/퇴장 애니메이션을 담당하는 AnimatedPanel.")]
        [SerializeField] private AnimatedPanel _panel;

        [Header("버튼")]
        [Tooltip("확인 버튼 → 팝업 닫기만 수행.")]
        [SerializeField] private Button _confirmButton;

        // 팝업 우측 상단의 닫기(X) 버튼.
        // 씬에는 활성 상태로 존재했으나 코드 연결이 없어 클릭해도 무반응이던 버그를 수정한다.
        [Tooltip("닫기(X) 버튼 → 팝업을 닫는다.")]
        [SerializeField] private Button _closeButton;

        [Header("본문")]
        [Tooltip("안내 문구를 넣을 본문 글자(씬의 MessageText).")]
        [SerializeField] private TextMeshProUGUI _messageText;

        // 안내 문구 — AuthSystemRules 「오류 처리」 규칙 1 원문(FirebaseAuthService 의 NetworkError 문구와 같다).
        private const string DefaultMessage = "네트워크 설정을 확인하고 다시 시도하세요.";

        // 팝업을 닫은 뒤 할 일(없으면 닫기만). 한 번 쓰면 비운다.
        private Action _onClosed;

        // ====================================================================
        // 의존성
        // ====================================================================

        // 루트 View 참조. 현재는 직접 사용하지 않지만,
        // 다른 팝업들과 동일한 초기화 시그니처를 유지하고
        // 향후 화면 전환이 필요할 경우를 대비해 보관한다.
        private LoginRootView _rootView;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// LoginRootView 에서 호출. 의존성 주입 + 확인 버튼 콜백 등록.
        /// </summary>
        public void Initialize(LoginRootView rootView)
        {
            _rootView = rootView;

            // 확인 버튼 클릭 시 팝업을 닫는다.
            if (_confirmButton != null)
                _confirmButton.onClick.AddListener(OnConfirmClicked);

            // 닫기(X) 버튼 클릭 시 팝업을 닫는다.
            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        private void OnDestroy()
        {
            // 메모리 누수 방지를 위해 등록한 리스너를 모두 해제한다.
            if (_confirmButton != null) _confirmButton.onClick.RemoveAllListeners();
            if (_closeButton != null) _closeButton.onClick.RemoveAllListeners();
        }

        // ====================================================================
        // 표시 / 숨김
        // ====================================================================

        /// <summary>팝업 표시.</summary>
        /// <param name="onClosed">
        /// 확인 또는 닫기(X)로 팝업을 닫은 뒤 할 일. 생략하면 닫기만 한다(기존 호출부 6곳).
        /// </param>
        public void Show(Action onClosed = null)
        {
            Show(DefaultMessage, onClosed);
        }

        /// <summary>
        /// 본문 글자를 지정해 팝업을 표시한다.
        /// [2026-12-17 — Plan 12절] 자동 로그인 중 예상 못 한 오류가 나면 네트워크 문구 대신
        /// 「로그인 중 문제가 생겼어요」 문구로 같은 팝업을 띄우기 위해 추가했다.
        /// </summary>
        /// <param name="message">본문에 넣을 안내 문구. 비어 있으면 네트워크 안내 문구를 쓴다.</param>
        /// <param name="onClosed">확인 또는 닫기(X)로 팝업을 닫은 뒤 할 일. 생략하면 닫기만 한다.</param>
        public void Show(string message, Action onClosed)
        {
            _onClosed = onClosed;
            if (_messageText != null)
                _messageText.text = string.IsNullOrEmpty(message) ? DefaultMessage : message;

            // UIManager 단일 소유 BlockingOverlay 를 표시(뒤쪽 입력 차단).
            UIManager.Instance?.ShowBlockingOverlay();
            if (_panel != null) _panel.Show();
        }

        /// <summary>팝업 숨김.</summary>
        public void Hide()
        {
            // BlockingOverlay 숨김(중첩 시 참조 카운터로 처리).
            UIManager.Instance?.HideBlockingOverlay();
            if (_panel != null) _panel.Hide();
        }

        // ====================================================================
        // 버튼 콜백
        // ====================================================================

        /// <summary>
        /// 확인 버튼 클릭 → 팝업 닫기만 수행.
        /// </summary>
        private void OnConfirmClicked()
        {
            CloseAndRunCallback();
        }

        /// <summary>
        /// 닫기(X) 버튼 클릭 → 팝업 닫기만 수행.
        /// </summary>
        private void OnCloseButtonClicked()
        {
            CloseAndRunCallback();
        }

        /// <summary>
        /// 팝업을 닫고(오버레이 반납 포함) 받아 둔 「닫은 뒤 할 일」을 한 번 실행한다.
        /// 오버레이 점유 · 반납이 짝을 이루도록 콜백보다 Hide 를 먼저 한다(공통 UI 규칙, Plan W-3).
        /// </summary>
        private void CloseAndRunCallback()
        {
            Action callback = _onClosed;
            _onClosed = null;
            Hide();
            callback?.Invoke();
        }
    }
}
