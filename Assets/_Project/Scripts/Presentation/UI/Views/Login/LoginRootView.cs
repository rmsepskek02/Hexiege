// ============================================================================
// LoginRootView.cs
// Login.unity 씬의 루트 View. 패널 전환 + Back 스택 관리.
//
// 역할:
//   - 하위 패널 2개(LoginSelect — 실패 · 삭제 안내, NicknameSetup)의 CanvasGroup 을 참조로 보유하고 한 번에 한 패널만 활성화.
//   - 패널 전환 시 이전 패널을 Back 스택에 push.
//   - Android 뒤로가기 입력 처리:
//       하위 화면 → 이전 화면으로 복귀.
//       단, 닉네임 설정 화면은 반드시 통과해야 하는 게이트라 뒤로가기를 아예 무시한다(HandleBack 참조).
//       LoginSelectView 화면(스택 비어있음) → 2회 연속 입력 시 앱 종료 확인 팝업.
//
// 의존성:
//   - LoginBootstrapper (씬 이동 + 로딩 표시)
//
// Presentation 레이어 — MonoBehaviour.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hexiege.Application;
using Hexiege.Bootstrap;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 로그인 씬 루트 View. 화면 전환 조율 + Back 스택 관리.
    /// </summary>
    public class LoginRootView : MonoBehaviour
    {
        // ====================================================================
        // 화면 식별자 열거형
        // ====================================================================

        /// <summary>
        /// 로그인 씬 내에서 표시 가능한 패널 종류.
        /// 패널 전환 시 ShowPanel(LoginPanel) 형태로 사용.
        /// </summary>
        public enum LoginPanel
        {
            None,
            LoginSelect,
            NicknameSetup
        }

        // ====================================================================
        // Inspector 참조 — 패널 CanvasGroups
        // ====================================================================

        [Header("패널 CanvasGroups")]
        [Tooltip("로그인 방식 선택 패널. CanvasGroup으로 표시/숨김 처리.")]
        [SerializeField] private CanvasGroup _loginSelectPanel;

        [Tooltip("닉네임 설정 패널. CanvasGroup으로 표시/숨김 처리.")]
        [SerializeField] private CanvasGroup _nicknameSetupPanel;

        [Tooltip("닉네임 설정 View. 화면을 열기 직전에 입력 칸을 비우기 위해 참조한다.")]
        [SerializeField] private NicknameSetupView _nicknameSetupView;

        [Header("팝업 (오버레이)")]
        [Tooltip("네트워크 오류 안내 팝업.")]
        [SerializeField] private NetworkErrorPopup _networkErrorPopup;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        private LoginBootstrapper _bootstrapper;

        /// <summary>
        /// 화면 이동 이력을 담는 스택. Back 처리 시 pop 한 화면으로 이동.
        /// </summary>
        private readonly Stack<LoginPanel> _backStack = new();

        /// <summary>
        /// 현재 표시 중인 패널.
        /// </summary>
        private LoginPanel _currentPanel = LoginPanel.None;

        /// <summary>
        /// Android 뒤로가기 2회 입력 카운트.
        /// 첫 입력 시간 기록 후 일정 시간(_backDoubleTapWindow) 이내 재입력 시 종료 팝업 표시.
        /// </summary>
        private float _lastBackPressTime = -10f;
        private const float _backDoubleTapWindow = 1.5f;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// LoginBootstrapper 에서 호출. 의존성 주입.
        /// </summary>
        public void Initialize(LoginBootstrapper bootstrapper)
        {
            _bootstrapper = bootstrapper;
            HideAll();
        }

        // ====================================================================
        // 패널 전환 API
        // ====================================================================

        /// <summary>
        /// 로그인 방식 선택 화면을 표시한다.
        /// Back 스택을 초기화 — 이 화면은 로그인 흐름의 최상단.
        /// </summary>
        public void ShowLoginSelect()
        {
            _backStack.Clear();
            SetActivePanel(LoginPanel.LoginSelect);
        }

        /// <summary>
        /// 닉네임 설정 화면을 표시한다.
        /// 입력 칸과 안내 문구를 먼저 비운 뒤 패널을 전환한다.
        /// </summary>
        public void ShowNicknameSetup()
        {
            if (_nicknameSetupView != null)
                _nicknameSetupView.PrepareForShow();

            PushCurrentToStack();
            SetActivePanel(LoginPanel.NicknameSetup);
        }

        /// <summary>
        /// 모든 패널을 숨긴다.
        /// 초기화 시점 또는 로그인 완료 후 씬 이동 직전에 호출.
        /// </summary>
        public void HideAll()
        {
            HideGroup(_loginSelectPanel);
            HideGroup(_nicknameSetupPanel);
            _currentPanel = LoginPanel.None;
        }

        // ====================================================================
        // Back 동작
        // ====================================================================

        /// <summary>
        /// 뒤로가기 처리. 하위 화면이면 이전 화면으로, 최상단이면 앱 종료 확인 팝업.
        /// Android 뒤로가기 버튼 / UI Back 버튼 양쪽에서 호출 가능.
        /// </summary>
        public void HandleBack()
        {
            // UI 뒤로 버튼과 Android 뒤로가기가 동일한 요청 잠금 경계를 따른다.
            foreach (var form in GetComponentsInChildren<InputFormController>(true))
                if (form.IsVisible && form.IsBusy) return;
            // [확정 결정 1] 닉네임 설정 화면은 반드시 통과해야 하는 필수 게이트 화면이다.
            //   Android 백버튼(=Escape)과 UI 백 버튼이 모두 이 HandleBack() 한 곳을 경유하므로,
            //   여기서 최상단에 분기를 두면 두 경로의 뒤로가기를 동시에 완전 차단할 수 있다.
            //   (별도 안내 토스트는 넣지 않는다 — 확정 결정 1은 "무시"만 요구, Plan 1-2.)
            if (_currentPanel == LoginPanel.NicknameSetup)
                return;

            // 스택에 화면이 있으면 이전 화면으로 복귀
            if (_backStack.Count > 0)
            {
                LoginPanel prev = _backStack.Pop();
                SetActivePanel(prev);
                return;
            }

            // 스택이 비어 있음 — 로그인 선택 화면에서의 Back 처리.
            // 2회 연속 입력 시 앱 종료 확인 팝업.
            float now = Time.unscaledTime;
            if (now - _lastBackPressTime <= _backDoubleTapWindow)
            {
                ShowQuitConfirm();
                _lastBackPressTime = -10f;
            }
            else
            {
                _lastBackPressTime = now;
                // 사용자에게 "한 번 더 누르면 종료" 안내가 필요할 경우 토스트 등을 띄울 수 있음(생략).
            }
        }

        /// <summary>
        /// 앱 종료 확인 팝업을 표시한다.
        /// UIManager.ShowConfirm()으로 전역 팝업 사용 — UIManager가 null이면 즉시 종료.
        /// </summary>
        private void ShowQuitConfirm()
        {
            if (UIManager.Instance == null)
            {
                // UIManager 미초기화 상태(씬 직접 진입 등) — 안전을 위해 즉시 종료.
                // [개발] Warn + 개발.
                //   UIManager 는 Login 씬에서 1회 생성되어 DontDestroyOnLoad 되므로, 여기서 null 이라는 것은
                //   Login 을 거치지 않고 씬에 직접 진입했다는 뜻이다 — 즉 개발 편의 경로에서만 나오는 상태다.
                //   축 A: 확인 팝업을 건너뛰고 즉시 종료하는 대체 경로로 계속 진행된다 → Warn.
                //   축 B ①: 플레이어 빌드는 항상 Login 부터 시작하므로 "플레이어 기기에서만" 이 아니다 → 개발.
                GameLog.Dev.Warn("UI", nameof(LoginRootView),
                                 "UIManager 가 없어 종료 확인 팝업을 건너뛰고 즉시 종료한다");
                UnityEngine.Application.Quit();
                return;
            }

            UIManager.Instance.ShowConfirm(
                message: "앱을 종료하시겠습니까?",
                onConfirm: UnityEngine.Application.Quit,
                onCancel: null,
                confirmLabel: "종료",
                cancelLabel: "취소");
        }

        // ====================================================================
        // Update — Android 뒤로가기 입력 감지
        // ====================================================================

        private void Update()
        {
            // 안드로이드 뒤로가기 = Escape 키 (New Input System).
            //   Editor 에서 ESC 키로 동일 흐름을 테스트할 수 있다.
            //   Keyboard.current가 null이면 키보드 장치가 없는 환경(모바일 실기 등)이므로 건너뛴다.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBack();
            }
        }

        // ====================================================================
        // 네트워크 오류 표시
        // ====================================================================

        /// <summary>
        /// 네트워크 오류 팝업을 표시한다.
        /// 지금은 부르는 곳이 없다 — 로그인 실패는 LoginSelectView 의 안내 문구로 알린다.
        /// </summary>
        public void ShowNetworkErrorPopup()
        {
            if (_networkErrorPopup != null)
            {
                _networkErrorPopup.Show();
                // [진단] Plan 6절 T4 — 테스트 뒤 존속 여부를 사용자가 정한다.
                GameLog.Dev.Info("Auth", nameof(LoginRootView), "[LOGIN-OFFLINE] PopupShown",
                                 "Diag=login-offline-notice, DiagRev=1, Mode=Close");
            }
        }

        /// <summary>
        /// 네트워크 오류 팝업을 띄우고, 사용자가 닫으면 onClosed 를 실행한다.
        /// 지금은 부르는 곳이 없다. 팝업이 연결돼 있지 않으면 false.
        /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 3-3]
        /// </summary>
        public bool ShowNetworkErrorPopup(System.Action onClosed)
        {
            if (_networkErrorPopup == null) return false;
            _networkErrorPopup.Show(onClosed);
            // [진단] Plan 6절 T1 · T3.
            GameLog.Dev.Info("Auth", nameof(LoginRootView), "[LOGIN-OFFLINE] PopupShown",
                             "Diag=login-offline-notice, DiagRev=1, Mode=Retry");
            return true;
        }

        // 로그인 「그 외」 실패(인터넷 · 계정 정보 틀림이 아닌 실패)의 안내 문구(Plan 12절 D-9 「공통 문구」, 13절 D-11).
        // 오류 원문은 영어 개발용 문장이라 화면에 보여 주지 않고 로그에만 남긴다.
        private const string LoginErrorMessage = "로그인 중 문제가 생겼어요. 잠시 후 다시 시도하세요.";

        /// <summary>
        /// 로그인 「그 외」 실패 안내 — 같은 네트워크 오류 팝업에 공통 문구를 띄운다. 팝업이 연결돼 있지 않으면 false.
        ///   - onClosed 를 넘기면 닫은 뒤 그 일을 한다. 넘기지 않으면 닫기만 한다.
        ///   - 지금은 부르는 곳이 없다.
        /// [2026-12-17 로그인 인터넷 없음 안내 Task — Plan 12절 · 13절]
        /// </summary>
        public bool ShowLoginErrorPopup(System.Action onClosed = null)
        {
            if (_networkErrorPopup == null) return false;
            _networkErrorPopup.Show(LoginErrorMessage, onClosed);
            // [진단] Plan 12-4 T7 · 13-4. Retry = 닫으면 다시 시도, Close = 닫기만.
            // [이전] "Diag=login-offline-notice, DiagRev=1, Mode=RetryUnexpected"
            GameLog.Dev.Info("Auth", nameof(LoginRootView), "[LOGIN-OFFLINE] PopupShown",
                             "Diag=login-offline-notice, DiagRev=1, " +
                             $"Mode={(onClosed != null ? "RetryOther" : "CloseOther")}");
            return true;
        }

        // ====================================================================
        // 내부 헬퍼
        // ====================================================================

        /// <summary>
        /// 현재 패널을 Back 스택에 push. None 이면 무시.
        /// </summary>
        private void PushCurrentToStack()
        {
            if (_currentPanel != LoginPanel.None)
                _backStack.Push(_currentPanel);
        }

        /// <summary>
        /// 지정 패널만 활성화하고 나머지는 비활성화.
        /// </summary>
        private void SetActivePanel(LoginPanel panel)
        {
            // 먼저 전체 숨김 (_currentPanel이 LoginPanel.None으로 초기화됨)
            HideAll();
            // HideAll() 내부에서 _currentPanel = LoginPanel.None 되므로
            // 여기서 다시 panel 값으로 덮어쓴다.
            _currentPanel = panel;

            // 지정된 패널만 표시
            switch (panel)
            {
                case LoginPanel.LoginSelect:   ShowGroup(_loginSelectPanel);   break;
                case LoginPanel.NicknameSetup: ShowGroup(_nicknameSetupPanel); break;
            }
        }

        /// <summary>
        /// CanvasGroup을 화면에 표시한다.
        /// alpha를 1로, blocksRaycasts와 interactable을 true로 설정하여 완전히 활성화.
        /// </summary>
        private static void ShowGroup(CanvasGroup cg)
        {
            if (cg == null) return;
            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
            foreach (var form in cg.GetComponentsInChildren<InputFormController>(true)) form.Open();
        }

        /// <summary>
        /// CanvasGroup을 화면에서 숨긴다.
        /// alpha를 0으로, blocksRaycasts와 interactable을 false로 설정하여 완전히 비활성화.
        /// SetActive(false)를 쓰지 않아도 렌더링·입력이 차단된다.
        /// </summary>
        private static void HideGroup(CanvasGroup cg)
        {
            if (cg == null) return;
            foreach (var form in cg.GetComponentsInChildren<InputFormController>(true)) form.Close();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
    }
}
