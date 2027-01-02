// ============================================================================
// UIManager.cs
// 전역 공통 UI(확인·알림 팝업 / 로딩 인디케이터 / 모든 팝업이 공유하는 반투명 입력 차단 막)를
// 단 하나의 인스턴스로 관리하는 매니저.
// (무엇을 들고 있는지의 단일 소스는 아래 Inspector 참조 선언부다 — 이 열거를 「전부다」로 믿지 말 것.)
//
// 왜 필요한가:
//   기존에는 공통 UI를 씬마다 따로 두었다. 전역 UIManager 를 도입하기 직전 판(커밋 6fe30d7e 의 부모)의
//   씬 파일을 대조하면, ConfirmPopup 은 Login 씬(2곳)과 Game 씬에 있었고 Lobby 씬에는 없었으며,
//   LoadingIndicator 는 Login 씬에만 있었다(Lobby 씬에는 이것과 다른 별도의 로딩 컴포넌트가 붙어 있었다).
//   → 같은 종류의 UI를 씬마다 따로 만들고 연결해야 했고, 씬마다 연결이 어긋날 위험이 있었다.
//   UIManager를 Login 씬에서 1회만 생성하고 DontDestroyOnLoad로 유지하면,
//   이후 모든 씬에서 동일한 공통 UI를 재사용할 수 있다.
//
// 동작 방식:
//   - SingletonMonoBehaviour<UIManager>를 상속한다.
//     → Awake()에서 자동으로 Instance 등록 + DontDestroyOnLoad 처리(중복 시 자기 파괴).
//   - 외부(View, Bootstrapper)는 UIManager.Instance를 통해 IUIManager 계약 메서드만 호출.
//
// 씬 배치(Login.unity 실측):
//   UIManager (이 컴포넌트)            ← 씬 계층의 "루트"다. 부모가 없다.
//   │                                    (DontDestroyOnLoad 대상은 루트에 두어야 한다 —
//   │                                     다른 오브젝트의 자식이면 부모와 함께 파괴된다.
//   │                                     Canvas SortingOrder 규칙 문서의 배치 규칙 참조.)
//   └─ UIManager Canvas (SortingOrder 100)
//       ├─ BlockingOverlay             ← _blockingOverlay / _blockingOverlayButton 에 연결.
//       │                                 Canvas 직속이다(Safe Area 보정 바깥 — 전체화면을 덮어야 하므로).
//       ├─ SafeAreaContainer (SafeAreaFitter)
//       │   └─ ConfirmPopup            ← _confirmPopup 에 연결(프리팹 인스턴스)
//       └─ LoadingIndicator            ← _loadingIndicator(CanvasGroup) 에 연결(프리팹 인스턴스).
//                                         ⚠️ Safe Area 컨테이너 안이 아니라 Canvas 직속이며,
//                                            자기 프리팹 안에 별도 Safe Area 컨테이너를 따로 들고 있다.
//
// 안전 가드:
//   - 개발 중 Game/Lobby 씬을 직접 열어 테스트하면 UIManager.Instance가 null일 수 있다.
//     → 호출부는 항상 `UIManager.Instance?.ShowConfirm(...)` 처럼 null-safe로 호출한다.
//   - 내부 참조(_confirmPopup, _loadingIndicator)도 null 가드하여 부분 연결 상태에서도 안전.
//
// Presentation 레이어 — MonoBehaviour 의존. SingletonMonoBehaviour는 Core 레이어.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Hexiege.Application;      // GameLog — 런타임 로그 파사드(로그 줄 형식·카테고리 규정은 LogRules.md 1.4)
using Hexiege.Core;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 전역 공통 UI를 관리하는 싱글톤 매니저.
    /// IUIManager 계약을 구현하며, Login 씬에서 1회 생성되어 모든 씬에서 유지된다.
    /// </summary>
    public class UIManager : SingletonMonoBehaviour<UIManager>, IUIManager
    {
        // ====================================================================
        // Inspector 참조
        // ====================================================================

        [Header("공통 UI 참조")]
        [Tooltip("범용 확인/취소 팝업. UIManager Canvas 하위에 배치된 ConfirmPopup을 연결한다.")]
        [SerializeField] private ConfirmPopup _confirmPopup;

        [Tooltip("로딩 인디케이터의 CanvasGroup. alpha/blocksRaycasts로 표시·숨김을 제어한다. " +
                 "SetActive 대신 CanvasGroup을 쓰는 이유: 오브젝트를 항상 active로 유지하기 위함(공통 UI 규칙).")]
        [SerializeField] private CanvasGroup _loadingIndicator;

        [Tooltip("로딩 중 상태 메시지를 표시하는 텍스트. LoadingIndicator 하위의 StatusText를 연결한다. " +
                 "null이면 메시지 표시 없이 스피너만 보인다.")]
        [SerializeField] private TextMeshProUGUI _loadingStatusText;

        [Tooltip("로딩 인디케이터가 표시된 후 최소 유지해야 하는 시간(초). " +
                 "ShowLoading(false)가 이 시간보다 빨리 호출되면 남은 시간만큼 대기 후 숨긴다. " +
                 "너무 빠르게 사라지는 '깜빡임' 현상을 방지한다. 기본값: 1초.")]
        [SerializeField] private float _loadingMinDuration = 1f;

        [Header("반투명 배경 오버레이 (BlockingOverlay)")]
        [Tooltip("모든 팝업이 공유하는 반투명 배경 오버레이의 CanvasGroup. " +
                 "UIManager Canvas 직속(SafeAreaContainer 바깥)에 배치하여 노치/홈바 영향 없이 전체화면을 덮는다. " +
                 "규칙 5에 따라 SetActive 대신 alpha/blocksRaycasts로 표시·숨김을 제어한다. " +
                 "차단이 동작하려면 같은 오브젝트에 붙은 Image의 Raycast Target=true 이어야 한다(자식이 아니다).")]
        [SerializeField] private CanvasGroup _blockingOverlay;

        [Tooltip("BlockingOverlay에 부착된 Button. Popup 모드(터치 시 닫기)에서 onClick에 콜백을 등록한다. " +
                 "Modal 모드(터치 차단만)에서는 onClick에 아무 리스너도 등록하지 않는다.")]
        [SerializeField] private Button _blockingOverlayButton;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary>
        /// 반투명 배경 오버레이의 중첩 참조 카운터.
        /// ShowBlockingOverlay 호출마다 +1, HideBlockingOverlay 호출마다 -1.
        /// 이 수와 보호된 Modal owner 수가 모두 0일 때에만 실제 배경을 숨긴다.
        /// (예: ConfirmPopup이 떠 있는 상태에서 또 다른 모달이 Show되면 2가 되고,
        ///  하나가 Hide되어도 1이 남아 있으므로 오버레이는 유지된다.)
        /// </summary>
        private int _blockingOverlayRefCount;

        // 익명 Show/Hide의 수와 결과 화면의 보호 점유는 서로 다른 장부다.
        // 닫힌 다른 패널이 Hide를 호출해도 결과 화면 token을 반납할 수 없다.
        private readonly HashSet<Guid> _blockingModalOwners = new HashSet<Guid>();
        private Action _legacyOverlayTap;
        private bool _overlayVisible;
        private bool _overlayVisibilityChanged;
        private RematchRequestPopup _resultModalSource;

        /// <summary>배경 점유 또는 로딩의 실제 입력 상태를 바꾼 직후 동기 통보한다.</summary>
        public event Action BlockingUiStateChanged;

        /// <summary>측정 전용 관측자를 명시 opt-in일 때만 잠시 붙인다.</summary>
        public void BeginLobbyReturnPerformanceMeasurement()
        {
            if (Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Enabled)
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Begin(this, ReadReturnPerformanceUi);
        }

        private Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.UiSnapshot ReadReturnPerformanceUi()
        {
            bool hidden = _loadingIndicator != null && _loadingIndicator.alpha <= 0f
                && !_loadingIndicator.blocksRaycasts && !_loadingIndicator.interactable;
            return new Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.UiSnapshot
            {
                LoadingPresent = _loadingIndicator != null,
                LoadingHidden = hidden,
                AllBlockersClear = hidden && !HasForegroundModal && _blockingOverlayRefCount == 0
                    && _blockingModalOwners.Count == 0 && !_overlayVisible
                    && (_blockingOverlay == null || (_blockingOverlay.alpha <= 0f
                        && !_blockingOverlay.blocksRaycasts && !_blockingOverlay.interactable))
            };
        }

        /// <summary>확인/취소 팝업이나 알림 팝업이 지금 떠 있는가.</summary>
        public bool IsConfirmShown => _confirmPopup != null && _confirmPopup.IsOverlayHeld;

        /// <summary>결과 화면 자신을 제외한 상위 모달/로딩의 실제 입력 점유.</summary>
        public bool HasForegroundModal => (_confirmPopup != null && _confirmPopup.IsOverlayHeld)
            || (_resultModalSource != null && _resultModalSource.IsOverlayHeld)
            || (_loadingIndicator != null && _loadingIndicator.blocksRaycasts);

        /// <summary>현재 경기의 요청/거절 팝업 참조. 조합 루트만 갱신한다.</summary>
        public void SetResultModalSource(RematchRequestPopup source)
        {
            _resultModalSource = source;
            BlockingUiStateChanged?.Invoke();
        }

        /// <summary>이전 경기의 소유자가 파괴될 때 자신이 등록한 팝업 참조만 비운다.</summary>
        public void ClearResultModalSource(RematchRequestPopup source)
        {
            if (!ReferenceEquals(_resultModalSource, source)) return;
            _resultModalSource = null;
            BlockingUiStateChanged?.Invoke();
        }

        /// <summary>공용 배경의 보호된 Modal 점유를 하나 획득한다. Dispose는 멱등이다.</summary>
        public IDisposable AcquireBlockingOverlayModal()
        {
            Guid id = Guid.NewGuid();
            _blockingModalOwners.Add(id);
            RefreshBlockingOverlayState();
            return new BlockingOverlayLease(this, id);
        }

        private sealed class BlockingOverlayLease : IDisposable
        {
            private UIManager _owner;
            private readonly Guid _id;
            public BlockingOverlayLease(UIManager owner, Guid id) { _owner = owner; _id = id; }
            public void Dispose()
            {
                UIManager owner = _owner;
                _owner = null;
                if (owner != null && owner._blockingModalOwners.Remove(_id))
                    owner.RefreshBlockingOverlayState();
            }
        }

        private void RefreshBlockingOverlayState()
        {
            bool show = _blockingOverlayRefCount > 0 || _blockingModalOwners.Count > 0;
            bool visible = show && _blockingOverlay != null;
            _overlayVisibilityChanged = visible != _overlayVisible;
            _overlayVisible = visible;
            if (_blockingOverlayButton != null)
            {
                _blockingOverlayButton.onClick.RemoveAllListeners();
                if (show && _blockingModalOwners.Count == 0 && _legacyOverlayTap != null)
                    _blockingOverlayButton.onClick.AddListener(() => _legacyOverlayTap?.Invoke());
            }
            ApplyBlockingOverlayVisibility(show);
            // 보호 점유가 남아 있는 익명 반납은 실제 꺼짐으로 기록하지 않는다.
            LogOverlayTurnedOn();
            LogOverlayTurnedOff();
            BlockingUiStateChanged?.Invoke();
        }


        /// <summary>
        /// ShowLoading(true)가 호출된 시각(Time.realtimeSinceStartup 기준).
        /// ShowLoading(false) 호출 시 최소 표시 시간이 지났는지 판단하는 데 사용한다.
        /// </summary>
        private float _loadingShowTime;

        /// <summary>
        /// ShowLoading(false) 지연 처리 코루틴 참조.
        /// 최소 표시 시간이 남아 있을 때 대기 중인 숨김 코루틴을 추적한다.
        /// 중복 실행 방지 및 조기 취소(show가 다시 호출되는 경우)에 사용한다.
        /// </summary>
        private Coroutine _hideLoadingCoroutine;

        // ====================================================================
        // Unity 생명주기
        // ====================================================================

        /// <summary>
        /// 싱글톤 초기화 + 로딩 인디케이터 초기 상태(숨김) 적용.
        /// 반드시 base.Awake()를 호출해야 Instance 등록 + DontDestroyOnLoad가 동작한다.
        /// </summary>
        protected override void Awake()
        {
            base.Awake();

            // 중복 인스턴스로 파괴 예약된 경우(base.Awake에서 Destroy 호출)에는
            // Instance가 자기 자신이 아니므로 추가 초기화를 건너뛴다.
            if (Instance != this) return;

            // 시작 시 로딩 인디케이터는 항상 숨김 상태로 둔다.
            ApplyLoadingVisibility(false);

            // 시작 시 반투명 배경 오버레이도 숨김 상태로 둔다(참조 카운터=0).
            _blockingOverlayRefCount = 0;
            ApplyBlockingOverlayVisibility(false);
        }

        // ====================================================================
        // IUIManager 구현
        // ====================================================================

        /// <summary>
        /// 확인/취소 팝업을 표시한다. 내부적으로 ConfirmPopup.Show()에 위임한다.
        /// _confirmPopup이 연결되지 않았으면 경고만 출력하고 무시한다.
        /// </summary>
        /// <param name="message">팝업 본문 메시지.</param>
        /// <param name="onConfirm">확인 클릭 콜백.</param>
        /// <param name="onCancel">취소 클릭 콜백(null 허용).</param>
        /// <param name="confirmLabel">확인 버튼 라벨.</param>
        /// <param name="cancelLabel">취소 버튼 라벨.</param>
        /// <param name="destructive">되돌릴 수 없는 동작이면 true(확인 빨강, 취소 은색).</param>
        public void ShowConfirm(string message, System.Action onConfirm,
                                System.Action onCancel = null,
                                string confirmLabel = "확인", string cancelLabel = "취소",
                                bool destructive = false)
        {
            if (_confirmPopup == null)
            {
                // [개발] Warn + 개발 — Inspector 배선 누락(1.3 원칙 3 단서).
                GameLog.Dev.Warn("UI", nameof(UIManager),
                                 "ConfirmPopup 미배선 — 확인 팝업을 표시할 수 없다. Inspector 에서 연결해야 한다",
                                 "Field=_confirmPopup");
                return;
            }

            // ConfirmPopup.Show 시그니처: (message, confirmLabel, cancelLabel, onConfirm, onCancel, destructive)
            _confirmPopup.Show(message, confirmLabel, cancelLabel, onConfirm, onCancel, destructive);
        }

        /// <summary>
        /// 알림 팝업을 표시한다. 내부적으로 ConfirmPopup.ShowAlert()에 위임한다.
        /// _confirmPopup이 연결되지 않았으면 경고만 출력하고 무시한다(ShowConfirm과 같은 방식).
        ///
        /// <para>
        /// 제목 + 본문 + 버튼 1개 구조이며 타입은 <b>모달</b>이다(공통 UI 규칙 D-5 · 8 · 9).
        /// 고를 것이 하나여도 사용자가 반드시 응답해야 하므로 배경을 탭해도 닫히지 않는다.
        /// </para>
        /// </summary>
        /// <param name="title">팝업 제목(예: "알림"). 비어 있으면 제목 자리가 숨는다.</param>
        /// <param name="message">본문 메시지(예: "상대가 떠났어요.").</param>
        /// <param name="onClick">버튼 클릭 시 호출될 콜백. null이면 닫히기만 한다.</param>
        /// <param name="buttonLabel">유일한 버튼의 라벨(기본값 "확인").</param>
        public void ShowAlert(string title, string message, System.Action onClick = null,
                              string buttonLabel = "확인")
        {
            if (_confirmPopup == null)
            {
                // [개발] Warn + 개발 — Inspector 배선 누락(1.3 원칙 3 단서).
                GameLog.Dev.Warn("UI", nameof(UIManager),
                                 "ConfirmPopup 미배선 — 알림 팝업을 표시할 수 없다. Inspector 에서 연결해야 한다",
                                 "Field=_confirmPopup");
                return;
            }

            _confirmPopup.ShowAlert(title, message, buttonLabel, onClick);
        }

        /// <summary>
        /// 지금 떠 있는 공통 팝업을 닫는다(IUIManager 계약 구현).
        /// <b>확인/취소 팝업과 알림 팝업 양쪽</b>이 대상이며, 내부적으로 ConfirmPopup.Hide()에 위임한다.
        /// ConfirmPopup.Hide()는 <b>콜백을 호출하지 않는 시각적 닫기</b>이므로,
        /// 사용자가 누르지도 않은 확인 콜백이 실행될 걱정은 없다.
        ///
        /// <para>
        /// ⚠️ <b>여기서는 일부러 경고 로그를 남기지 않는다.</b>
        /// ShowConfirm/ShowAlert 의 미배선 경고는 「띄우라고 했는데 못 띄웠다」는 설정 오류라 경고가 맞다.
        /// 반면 이 메서드는 「혹시 떠 있으면 닫아라」라는 뜻으로 조건 없이 불리는 자리라
        /// <b>팝업이 없어도 정상</b>이다. 여기에 경고를 넣으면 로비로 복귀할 때마다
        /// 아무 문제도 없는 경고가 로그에 쌓인다.
        /// </para>
        /// </summary>
        public void HideConfirmOrAlert()
        {
            // 배선되지 않았다면 닫을 팝업 자체가 없다 — 조용히 넘어간다(위 주석의 이유).
            if (_confirmPopup == null) return;

            _confirmPopup.Hide();
        }

        /// <summary>
        /// 로딩 인디케이터가 지금 화면에 보이는가. 다른 화면 이동이 진행 중인지 확인할 때 쓴다
        /// (LobbyLoginGate — AI 대전으로 넘어가는 중에 로그인 씬 이동이 끼어들지 않게. 2026-12-23).
        /// </summary>
        public bool IsLoadingVisible => _loadingIndicator != null && _loadingIndicator.alpha > 0f;

        /// <summary>
        /// 로딩 인디케이터 표시 여부를 토글한다.
        /// 로그인 처리, 씬 전환, 매칭 대기 등 로딩 사유에 관계없이 이 메서드 하나로 제어한다.
        ///
        /// 최소 표시 시간 보장:
        ///   ShowLoading(true) 후 _loadingMinDuration(기본 1초)이 지나기 전에
        ///   ShowLoading(false)가 호출되면, 남은 시간 동안 코루틴으로 대기한 뒤 숨긴다.
        ///   이를 통해 로딩 인디케이터가 깜빡이고 사라지는 현상을 방지한다.
        ///   대기 중에 ShowLoading(true)가 다시 호출되면 대기 코루틴을 취소하고 계속 표시 상태를 유지한다.
        /// </summary>
        /// <param name="show">true면 표시, false면 숨김(최소 표시 시간 보장 후).</param>
        /// <param name="message">로딩 중 표시할 상태 메시지. 빈 문자열이면 이전 메시지 유지.</param>
        public void ShowLoading(bool show, string message = "")
        {
            if (show)
            {
                // 대기 중인 숨김 코루틴이 있으면 취소한다.
                // (show → hide(대기중) → show 패턴에서 대기 중 숨김이 실행되지 않도록)
                if (_hideLoadingCoroutine != null)
                {
                    StopCoroutine(_hideLoadingCoroutine);
                    _hideLoadingCoroutine = null;
                }

                // 표시 시각을 기록한다. 이후 ShowLoading(false)에서 최소 표시 시간 계산에 사용한다.
                _loadingShowTime = Time.realtimeSinceStartup;

                if (_loadingStatusText != null && !string.IsNullOrEmpty(message))
                    _loadingStatusText.text = message;

                ApplyLoadingVisibility(true);
            }
            else
            {
                // 중복 숨김 코루틴 방지
                if (_hideLoadingCoroutine != null)
                {
                    StopCoroutine(_hideLoadingCoroutine);
                    _hideLoadingCoroutine = null;
                }

                float elapsed = Time.realtimeSinceStartup - _loadingShowTime;
                if (elapsed >= _loadingMinDuration)
                {
                    // 최소 표시 시간이 이미 지났으면 즉시 숨긴다.
                    if (_loadingStatusText != null)
                        _loadingStatusText.text = string.Empty;
                    ApplyLoadingVisibility(false);
                }
                else
                {
                    // 최소 표시 시간이 남아 있으면 코루틴으로 나머지 시간 대기 후 숨긴다.
                    _hideLoadingCoroutine = StartCoroutine(HideLoadingAfterMinDurationCoroutine());
                }
            }
        }

        /// <summary>
        /// 로딩 인디케이터 최소 표시 시간이 남아 있을 때 대기 후 숨기는 코루틴.
        /// WaitForSecondsRealtime을 사용하여 Time.timeScale=0 상황(씬 전환 등)에도 올바르게 동작한다.
        /// </summary>
        private IEnumerator HideLoadingAfterMinDurationCoroutine()
        {
            float elapsed = Time.realtimeSinceStartup - _loadingShowTime;
            float remaining = _loadingMinDuration - elapsed;

            if (remaining > 0f)
                yield return new WaitForSecondsRealtime(remaining);

            if (_loadingStatusText != null)
                _loadingStatusText.text = string.Empty;

            ApplyLoadingVisibility(false);
            _hideLoadingCoroutine = null;
        }

        /// <summary>
        /// 로딩 인디케이터를 표시하고 1초 대기한 뒤 씬을 전환한다(IUIManager 계약 구현).
        ///
        /// 왜 필요한가:
        ///   ShowLoading(true) 직후 곧바로 씬을 로드하면, 로딩 인디케이터가 화면에
        ///   제대로 그려지기도 전에 씬 전환이 일어나 사용자가 로딩 화면을 인식하지 못한다.
        ///   이 메서드는 코루틴으로 1초 대기를 보장하여 로딩 화면이 확실히 보이도록 한다.
        ///   (SceneLoader는 정적 클래스라 코루틴을 실행할 수 없으므로,
        ///    MonoBehaviour인 UIManager가 이 역할을 대신 맡는다.)
        /// </summary>
        /// <param name="sceneName">전환할 씬 이름.</param>
        /// <param name="message">로딩 중 표시할 상태 메시지.</param>
        public void LoadSceneWithDelay(string sceneName, string message)
        {
            // 로딩 인디케이터를 동기적으로 즉시 표시한다.
            // (코루틴 내부에서 호출하면 StartCoroutine 이후 다음 프레임에 실행되어,
            //  인디케이터 패널은 켜져 있는데 텍스트만 한 박자 늦게 나타나는 문제가 생긴다.
            //  따라서 인디케이터와 텍스트가 같은 프레임에 나타나도록 여기서 직접 호출한다.)
            ShowLoading(true, message);
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        /// <summary>
        /// 1초 대기 → 씬 전환을 순서대로 수행하는 코루틴.
        /// WaitForSecondsRealtime을 사용하여 Time.timeScale=0 상황에서도 올바르게 동작한다.
        /// </summary>
        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            long measurementTicket = sceneName == SceneLoader.Lobby
                ? Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.CaptureAttemptTicket() : 0L;
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.SceneDelayBegin, measurementTicket);
            // 사용자가 로딩 화면을 충분히 인식할 수 있도록 1초 대기한다.
            yield return new WaitForSecondsRealtime(1f);
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.SceneDelayEnd, measurementTicket);
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.SceneLoadCallBegin, measurementTicket);
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Stamp(
                Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.Checkpoint.SceneLoadCallReturned, measurementTicket);
        }

        /// <summary>
        /// 반투명 배경 오버레이를 표시한다(IUIManager 계약 구현).
        ///
        /// 동작:
        ///   1. 참조 카운터를 1 증가시킨다(중첩 표시 지원).
        ///   2. onClick 리스너를 항상 먼저 제거한다(이전 모드의 콜백이 남지 않도록).
        ///   3. 보호 owner가 없고 Popup 모드(onTap != null)일 때만 onClick에 콜백을 등록한다.
        ///      보호 점유 중이거나 Modal 모드(onTap == null)이면 리스너 없이 입력만 차단한다.
        ///   4. CanvasGroup을 표시 상태(alpha=1, 입력 차단)로 만든다.
        ///
        /// 주의: 아래 기존 콜백 복원 결함 설명은 보호 점유가 없는 legacy 경로에 해당한다.
        /// 중첩 시 가장 마지막에 등록된 onTap이 현재 legacy 오버레이 콜백이 된다.
        /// 🔴 그리고 이것은 실제로 문제가 된다 — 이전 주인의 콜백을 되돌려 놓는 코드가 어디에도 없다.
        ///   이 메서드는 막을 다시 잡을 때 기존 리스너를 전부 지우고, 콜백이 넘어온 경우에만 다시 단다.
        ///   legacy 점유가 남으면 배경은 유지되지만 이전 콜백을 복원하지 않는다(HideBlockingOverlay 참조).
        ///   그래서 콜백을 가진 화면 위에 콜백 없는 확인 팝업이 겹쳤다가 그 팝업만 닫히면,
        ///   막은 그대로 떠 있는데 아무 리스너도 달려 있지 않은 상태로 남는다.
        ///
        ///   [재현 경로] 인게임 설정 메뉴를 연다 → 포기 버튼으로 확인 팝업을 띄운다 → 취소를 누른다.
        ///   그러면 설정 메뉴는 떠 있는데 막 바깥을 눌러도 닫히지 않는다.
        ///
        ///   🔴 같은 구조가 다른 화면에도 있다. 막을 탭 콜백과 함께 잡는 자리는 세 곳이고
        ///   (InGameSettingsUI · BuildingPlacementUI · BuildingPanelBase), 그중 마지막 하나가
        ///   건물 패널 5종(생산 · MistShrine · 건물 액션 · 건물 스킬 · 연구)의 공통 베이스다.
        ///   즉 같은 증상을 낼 수 있는 화면은 모두 7개다.
        ///
        ///   ⚠️ 이 결함은 아직 고치지 않았다(별도 작업) — 이 주석은 확인된 사실만 기록한다.
        /// </summary>
        /// <remarks>보호된 Modal 점유 중에는 전달된 최신 콜백을 저장만 하고 배경 탭으로 실행하지 않는다.</remarks>
        /// <param name="onTap">터치 콜백. null이면 Modal 모드(입력 차단만).</param>
        public void ShowBlockingOverlay(Action onTap = null)
        {
            _blockingOverlayRefCount++;
            _legacyOverlayTap = onTap;
            RefreshBlockingOverlayState();
        }

        /// <summary>
        /// 반투명 배경 오버레이를 숨긴다(IUIManager 계약 구현).
        ///
        /// 동작:
        ///   1. 참조 카운터를 1 감소시킨다(0 미만으로는 내려가지 않도록 가드).
        ///   2. 익명 카운터와 보호된 Modal owner가 모두 없을 때에만 실제 배경을 숨긴다.
        ///   3. 보호 owner가 남으면 표시와 배경 탭 금지를 유지한다. 이 메서드는 그 owner를 반납하지 않는다.
        /// </summary>
        public void HideBlockingOverlay()
        {
            if (_blockingOverlayRefCount > 0) _blockingOverlayRefCount--;
            if (_blockingOverlayRefCount == 0) _legacyOverlayTap = null;
            RefreshBlockingOverlayState();
        }

        // ====================================================================
        // 반투명 배경 오버레이 기록 (2026-09-30 추가 · 화면 동작은 바뀌지 않는다)
        //
        // [초급자용 설명] 이 절은 무엇이고 왜 생겼는가
        //   이 막을 잡고 놓는 자리에는 기록이 한 곳도 없었다. 그래서 「막이 제대로 치워졌는가」를
        //   화면을 보는 것 말고는 확인할 방법이 없었고, 막이 남아 다음 화면이 통째로 막히는
        //   문제가 다시 생겨도 기록만 보고는 알아낼 수 없었다.
        //
        //   🔴 특히 **몇 곳이 이 막을 점유하고 있는가**라는 숫자는 이 클래스만 알고 있고,
        //   밖에서 읽을 수단이 없다. 팝업 쪽 기록은 「나는 놓았다」까지만 말해 주고,
        //   「그런데도 막이 안 꺼졌다」는 말해 주지 못한다. 두 기록을 함께 읽어야
        //   「놓았다는데 안 꺼졌다 = 다른 점유자가 남아 있다」까지 판정할 수 있다.
        //
        // 🔴 **켜지고 꺼지는 경계에서만** 남기고 중첩 중의 증감은 남기지 않는다.
        //    이 막은 재경기 팝업만 쓰는 것이 아니라 건물 패널 · 생산 패널 · 스킬 패널 · 배치 UI ·
        //    설정 메뉴 · 로그인 팝업들이 함께 쓴다. 게임 중 건물 창을 열고 닫는 것은 아주 흔한
        //    조작이라, 호출마다 남기면 **정작 필요한 줄이 묻힌다**(로그 규칙 1.14 금지 8 이
        //    막는 바로 그것).
        //
        // ⚠️ 존속 축은 **개발**이다(로그 규칙 1.2) — 에디터에서 그대로 재현되는 화면 상태다.
        //    그래서 운영 축의 이벤트 키를 **새로 만들지 않았다.** 아래 두 컴파일 조건 덕분에
        //    릴리스 빌드에서는 호출도 문자열 조립도 통째로 사라진다(로그 규칙 1.7).
        //
        // 🔴 경계 판별을 부르는 쪽이 아니라 이 메서드들 안에서 하는 이유 — 그 컴파일 조건은
        //    **호출문 전체(인자 계산 포함)** 를 지운다. 판별을 안에 넣으면 릴리스 빌드에는
        //    **조건식조차 남지 않는다.**
        // ====================================================================

        /// <summary>
        /// 막이 <b>꺼져 있다가 실제로 켜지는 경계</b>에서만 그 사실을 남긴다(심각도 <b>정보</b>).
        /// 중첩으로 점유가 늘어난 것뿐이면 아무것도 남기지 않는다.
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogOverlayTurnedOn()
        {
            if (!_overlayVisibilityChanged || !_overlayVisible) return;

            GameLog.Dev.Info("UI", nameof(UIManager),
                             "반투명 배경 오버레이가 켜졌다 — 첫 점유자가 들어왔다",
                             $"RefCount={_blockingOverlayRefCount + _blockingModalOwners.Count}");
        }

        /// <summary>
        /// 막이 <b>켜져 있다가 실제로 꺼지는 경계</b>에서만 그 사실을 남긴다(심각도 <b>정보</b>).
        /// 아직 다른 점유자가 남아 있으면 아무것도 남기지 않는다.
        ///
        /// <para>
        /// ⚠️ <b>이 줄이 없는 것도 판정이다.</b> 팝업 쪽이 「놓았다」를 남겼는데 이 줄이 따라오지
        /// 않으면, 그 시점에 <b>다른 점유자가 남아 있었다</b>는 뜻이다. 🔴 부재로 하는 판정은
        /// 약하므로, 양성 신호는 팝업 쪽 기록이 담당하고 <b>두 줄을 함께 읽는다.</b>
        /// </para>
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogOverlayTurnedOff()
        {
            // 익명 수가 아니라 공용 배경의 실제 가시성 전이를 판정한다.
            if (!_overlayVisibilityChanged || _overlayVisible) return;

            GameLog.Dev.Info("UI", nameof(UIManager),
                             "반투명 배경 오버레이가 꺼진다 — 마지막 점유자가 놓았다",
                             $"RefCount={_blockingOverlayRefCount + _blockingModalOwners.Count}");
        }

        // ====================================================================
        // 내부 로직
        // ====================================================================

        /// <summary>
        /// 로딩 인디케이터 CanvasGroup의 가시성을 적용한다.
        /// SetActive 대신 alpha/blocksRaycasts를 사용해 오브젝트를 항상 active로 유지한다.
        /// _loadingIndicator가 연결되지 않았으면 아무 동작도 하지 않는다(안전 가드).
        /// </summary>
        /// <param name="show">true면 표시(alpha=1, 입력 차단), false면 숨김(alpha=0).</param>
        private void ApplyLoadingVisibility(bool show)
        {
            if (_loadingIndicator == null) return;

            _loadingIndicator.alpha = show ? 1f : 0f;
            // 로딩 중에는 뒤쪽 UI 입력을 막아 사용자가 중복 조작하지 못하게 한다.
            _loadingIndicator.blocksRaycasts = show;
            _loadingIndicator.interactable = show;
            BlockingUiStateChanged?.Invoke();
            Hexiege.Infrastructure.LobbyReturnPerformanceDiagnostics.LoadingChanged(show);
        }

        /// <summary>
        /// 반투명 배경 오버레이 CanvasGroup의 가시성을 적용한다.
        /// SetActive 대신 alpha/blocksRaycasts를 사용해 오브젝트를 항상 active로 유지한다(규칙 5).
        /// _blockingOverlay가 연결되지 않았으면 아무 동작도 하지 않는다(안전 가드).
        /// </summary>
        /// <param name="show">true면 표시(alpha=1, 입력 차단), false면 숨김(alpha=0, 입력 통과).</param>
        private void ApplyBlockingOverlayVisibility(bool show)
        {
            if (_blockingOverlay == null) return;

            _blockingOverlay.alpha = show ? 1f : 0f;
            _blockingOverlay.blocksRaycasts = show;
            _blockingOverlay.interactable = show;
        }
    }
}
