// ============================================================================
// CameraController.cs
// 카메라 팬(드래그 이동)과 줌(스크롤/핀치)을 처리하는 컴포넌트.
//
// 부착 위치: Main Camera
//
// GDD 카메라 사양:
//   - 기본 뷰: 고정 각도 탑다운 (Perspective 또는 Orthographic)
//   - 화면 이동: 한 손가락 드래그 (Pan) — XZ 평면
//   - 확대/축소: 두 손가락 핀치 또는 마우스 스크롤 (Zoom)
//   - [2026-11-17 공습 Task L-3 — 사용자 결정 U-11] 두 손가락 = 화면 이동(두 손가락 가운데 점의 이동) + 줌(손가락 사이 거리 변화).
//     평소와 스킬 조준 중 모두 쓴다. PC(에디터)는 마우스 오른쪽 버튼을 누른 채 끌면 화면 이동(평소 · 조준 중).
//     조준 중에는 한 손가락 · 왼쪽 버튼 팬만 지금처럼 억제한다(한 손가락은 조준 전용).
//     진단 로그 [CAM-GESTURE] GestureBegin · GestureEnd(제스처 시작 · 끝에만 1줄).
//   - 줌 범위: GameConfig에서 설정 (기본 3 ~ 12)
//   - 이동 제한: 맵 경계 내 (XZ 평면)
//   - [2027-01-01 UI 다듬기] 아래쪽 건물 창이 누른 땅을 가리면 창이 열린 동안만 화면을 위로 올린다(창 비켜 올리기).
//
// XZ 평면 기반:
//   카메라는 XZ 평면(Y=고정 높이) 위를 이동.
//   팬 시 스크린 좌표 → XZ 평면 레이캐스트로 월드 좌표 계산.
//   Y축은 카메라 높이로 고정.
//
// 줌 구현:
//   마우스 스크롤 → Camera.orthographicSize 변경
//   모바일 핀치 → 두 터치 사이 거리 변화로 줌 계산
//
// New Input System 사용:
//   Mouse.current  — 마우스 스크롤, 버튼, 위치
//   Touchscreen.current — 모바일 터치 (핀치 줌)
//
// Presentation 레이어 — Unity 의존.
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using Hexiege.Infrastructure;
using Hexiege.Application; // 2026-11-17 — 진단 로그 GameLog([CAM-GESTURE])

namespace Hexiege.Presentation
{
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        // ====================================================================
        // Inspector 설정
        // ====================================================================

        [Header("Config")]
        [Tooltip("GameConfig ScriptableObject (줌 범위, 속도 등)")]
        [SerializeField] private GameConfig _config;

        [Header("3D 카메라 설정")]
        [Tooltip("카메라 X축 틸트 각도 (45~60도 권장). 0이면 수직 탑다운.")]
        [SerializeField] private float _tiltAngle = 55f;

        [Header("줌 보간")]
        [Tooltip("DOTween 줌 보간 지속시간 (초). 낮을수록 빠름.")]
        [SerializeField] private float _zoomDuration = 0.25f;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary> 이 오브젝트의 Camera 컴포넌트. </summary>
        private Camera _cam;

        /// <summary> 드래그 시작 시 마우스/터치의 XZ 평면상 월드 좌표. </summary>
        private Vector3 _dragOrigin;

        /// <summary> 현재 드래그 중인지 여부. </summary>
        private bool _isDragging;
        private bool _ignoreGestureUntilReleased;

        private System.Func<bool> _gameplayInputBlocked;
        /// <summary>게임 입력 판정은 조합 루트가 주입한다. 없는 경우 기존 동작을 유지한다.</summary>
        public void SetGameplayInputGate(System.Func<bool> isBlocked)
        {
            _gameplayInputBlocked = isBlocked;
        }

        /// <summary>사용자 입력의 잔여 드래그/줌만 취소한다. 프로그램 맵 배치는 유지한다.</summary>
        public void ResetGameplayGesture()
        {
            _isDragging = false;
            _dragOrigin = default;
            _zoomTween?.Kill();
            _zoomTween = null;
            if (_cam != null) _targetZoom = _cam.orthographicSize;
            _ignoreGestureUntilReleased = true;
            // [2026-11-17 L-3] 두 손가락 · 오른쪽 버튼 제스처도 함께 끊는다(진단 GestureEnd 는 남기지 않는다 — 정상 종료가 아니라 UI 전환 정리).
            _twoFingerActive = false;
            _isRightDragging = false;
        }



        /// <summary> 맵 경계 (카메라 이동 제한용, XZ 평면). SetBounds()로 설정. </summary>
        private Bounds _mapBounds;

        /// <summary> 맵 경계가 설정되었는지 여부. </summary>
        private bool _hasBounds;

        /// <summary> DOTween 줌 목표값. 입력 시 갱신, Tween이 이 값으로 보간. </summary>
        private float _targetZoom;

        /// <summary> 현재 실행 중인 줌 Tween. 새 입력 시 Kill 후 교체. </summary>
        private Tweener _zoomTween;

        /// <summary> XZ 평면 (Y=0). 스크린 좌표 → 월드 좌표 변환에 사용. </summary>
        private static readonly Plane _xzPlane = new Plane(Vector3.up, Vector3.zero);

        // ====================================================================
        // 초기화
        // ====================================================================

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _targetZoom = _cam.orthographicSize;
        }

        /// <summary>
        /// 카메라 X축 틸트 적용.
        /// Awake 이후 실행되어 Camera 캐시 완료 보장.
        /// </summary>
        private void Start()
        {
            ApplyTilt();
        }

        /// <summary>
        /// Inspector에서 설정한 틸트 각도를 카메라 X축 회전으로 적용.
        /// Y, Z 회전은 0으로 유지 (팬 시 방향 왜곡 방지).
        /// </summary>
        public void ApplyTilt()
        {
            transform.rotation = Quaternion.Euler(_tiltAngle, 0f, 0f);
        }

        /// <summary>
        /// 현재 설정된 틸트 각도 반환. 외부에서 Z 오프셋 계산 시 사용.
        /// </summary>
        public float TiltAngle => _tiltAngle;

        /// <summary>
        /// 맵 경계를 설정. GameBootstrapper에서 그리드 생성 후 호출.
        /// 카메라가 이 경계를 벗어나지 않도록 제한.
        /// </summary>
        /// <param name="center">맵 중심 월드 좌표</param>
        /// <param name="size">맵 크기 (가로, 세로)</param>
        /// <param name="bottomMargin"> 경계 아래쪽에 들어 있는 빈 여유(월드 단위). 창 비켜 올리기가 맵 밖을 드러내지 않게 쓴다. </param>
        public void SetBounds(Vector3 center, Vector3 size, float bottomMargin = 0f)
        {
            _mapBounds = new Bounds(center, size);
            _bottomMargin = bottomMargin;
            _hasBounds = true;
        }

        /// <summary>
        /// 카메라를 특정 XZ 위치로 즉시 이동. 초기 카메라 위치 설정에 사용.
        /// Y(높이)는 카메라의 현재 높이를 유지.
        /// </summary>
        public void SetPosition(Vector3 pos)
        {
            transform.position = new Vector3(pos.x, transform.position.y, pos.z);
            // 새 경기의 시작 위치다 — 직전 경기에서 얹혀 있던 값은 버린다.
            _appliedLiftZ = 0f;
            _panelLift = 0f;
            _panelLiftVelocity = 0f;
        }

        // ====================================================================
        // 매 프레임 입력 처리
        // ====================================================================

        private void Update()
        {
            // 창 비켜 올리기는 「원래 카메라 위치」 위에 얹은 값이다. 잠시 걷어 내고 팬 · 줌 · 경계 보정을
            // 원래 위치로 계산한 뒤 다시 얹는다. 그래서 창이 열린 채 손으로 화면을 밀거나 확대해도 서로 다투지 않는다.
            RemovePanelLift();
            UpdateFromInput();
            UpdatePanelLift();
        }

        /// <summary> 팬 · 줌 입력과 경계 보정. 창 비켜 올리기를 걷어 낸 원래 위치에서만 호출한다. </summary>
        private void UpdateFromInput()
        {
            if (_gameplayInputBlocked?.Invoke() == true)
            {
                ResetGameplayGesture();
                return;
            }
            if (_ignoreGestureUntilReleased)
            {
                bool held = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                    || UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count > 0;
                if (!held) _ignoreGestureUntilReleased = false;
                return;
            }
            HandleZoom();
            HandlePan();
            ClampPosition(); // 줌/팬 후 항상 즉시 보정 — 순간이동 방지
        }

        // ====================================================================
        // 줌 (스크롤 / 핀치)
        // ====================================================================

        /// <summary>
        /// 마우스 스크롤 또는 모바일 핀치로 줌 처리.
        ///
        /// Orthographic Size가 작을수록 줌인(확대), 클수록 줌아웃(축소).
        /// GameConfig에서 설정한 min~max 범위로 클램프.
        ///
        /// New Input System API:
        ///   Mouse.current.scroll.ReadValue() — 스크롤 휠 델타 (Vector2)
        ///     .y 값이 양수면 위로 스크롤 (줌인), 음수면 아래로 스크롤 (줌아웃)
        ///     레거시 Input.mouseScrollDelta.y와 동일한 의미.
        ///     단, New Input System의 scroll 값은 120 단위 (Windows notch 기준)이므로
        ///     /120f로 정규화하여 레거시와 동일한 스케일로 변환.
        ///
        ///   Touchscreen.current — 모바일 터치스크린 디바이스
        ///     .touches — 현재 활성 터치 목록
        ///     개별 터치의 .position.ReadValue()로 위치 읽기
        ///     개별 터치의 .delta.ReadValue()로 이전 프레임 대비 이동량 읽기
        /// </summary>
        private void HandleZoom()
        {
            float zoomSpeed = _config != null ? _config.CameraZoomSpeed : 2f;
            float zoomMin = _config != null ? _config.CameraZoomMin : 3f;
            float zoomMax = _config != null ? _config.CameraZoomMax : 12f;

            float zoomDelta = 0f;

            // --- 마우스 스크롤 ---
            var mouse = Mouse.current;
            if (mouse != null)
            {
                // New Input System의 scroll.y 값은 플랫폼마다 스케일이 다름:
                //   Windows: ~120 per notch (raw WM_MOUSEWHEEL)
                //   일부 환경: ~1.0 per notch (이미 정규화)
                // 자동 감지: 절대값이 10 초과면 raw(120단위)로 간주하여 /120f 정규화.
                // 아니면 이미 정규화된 값으로 사용.
                float rawScroll = mouse.scroll.ReadValue().y;
                float scroll = Mathf.Abs(rawScroll) > 10f ? rawScroll / 120f : rawScroll;

                if (Mathf.Abs(scroll) > 0.01f)
                {
                    // 스크롤 위 = 줌인(Size 감소), 스크롤 아래 = 줌아웃(Size 증가)
                    zoomDelta = -scroll * zoomSpeed;
                }
            }

            // --- 모바일 핀치 ---
            // [2026-11-17 공습 Task L-3 — U-11] 두 손가락 핀치 줌은 「두 손가락 = 화면 이동(중점) + 줌(거리)」 한 처리로 옮겼다
            //   (HandleTwoFingerGesture — HandlePan 안). 줌 계산식(거리 변화 × 줌 속도 × 0.01)은 그대로 옮겼으므로 줌 크기는 같다(R-13).

            // [2026-11-17] 줌 적용(목표 줌 + DOTween 보간)은 두 손가락 제스처도 함께 쓰도록 ApplyZoomDelta 로 옮겼다(같은 코드).
            ApplyZoomDelta(zoomDelta, zoomMin, zoomMax);
        }

        /// <summary>
        /// 줌 변화량을 목표 줌에 더하고(min~max 범위로 자름) DOTween 으로 부드럽게 보간한다.
        /// (2026-11-17 — 옛 HandleZoom 끝 블록을 그대로 옮긴 것. 휠 줌과 두 손가락 줌이 함께 쓴다.)
        /// </summary>
        /// <param name="zoomDelta">orthographicSize 변화량(+ = 줌아웃, − = 줌인).</param>
        /// <param name="zoomMin">최소 orthographicSize.</param>
        /// <param name="zoomMax">최대 orthographicSize.</param>
        private void ApplyZoomDelta(float zoomDelta, float zoomMin, float zoomMax)
        {
            if (Mathf.Abs(zoomDelta) > 0.001f)
            {
                _targetZoom = Mathf.Clamp(_targetZoom + zoomDelta, zoomMin, zoomMax);
                _zoomTween?.Kill();
                _zoomTween = DOTween.To(
                    () => _cam.orthographicSize,
                    x => _cam.orthographicSize = x,
                    _targetZoom,
                    _zoomDuration
                ).SetEase(Ease.OutCubic);
            }
        }

        // ====================================================================
        // 팬 (드래그 이동)
        // ====================================================================

        /// <summary>
        /// 마우스/터치 드래그로 카메라 팬.
        ///
        /// 원리:
        ///   1. 드래그 시작 시 마우스/터치의 월드 좌표를 기록 (dragOrigin)
        ///   2. 매 프레임 현재 마우스/터치의 월드 좌표와의 차이 계산
        ///   3. 차이만큼 카메라를 이동 (드래그 방향의 반대)
        ///   → 마우스/손가락 아래의 맵 위치가 고정되어 "맵을 끌고 다니는" 느낌
        ///
        /// 2터치(핀치) 중에는 팬을 비활성화하여 줌과 충돌 방지.
        ///   → [2026-11-17 U-11 갱신] 이제 2터치 = 팬(가운데 점) + 줌(거리)을 함께 처리한다(HandleTwoFingerGesture).
        ///     PC 는 오른쪽 버튼 끌기도 팬이다(HandleRightDragPan). 조준 중에는 이 둘만 통과하고 한 손가락 · 왼쪽 버튼 팬은 억제한다.
        ///
        /// InputHandler와의 충돌 방지:
        ///   - InputHandler는 터치 release 시 drag 거리 &lt; 10px이면 클릭 처리
        ///   - CameraController는 터치 시작부터 드래그를 추적하여 카메라 이동
        ///   - 드래그하면 → CameraController가 팬, InputHandler는 거리 >= 10px이므로 클릭 무시
        ///   - 탭하면 → CameraController 미세 이동(무시 수준), InputHandler가 클릭 처리
        ///
        /// New Input System API:
        ///   mouse.leftButton.wasPressedThisFrame  — 드래그 시작 감지
        ///   mouse.leftButton.isPressed            — 드래그 중 감지
        ///   mouse.leftButton.wasReleasedThisFrame — 드래그 종료 감지
        ///   mouse.position.ReadValue()            — 현재 마우스 스크린 좌표
        ///   EnhancedTouch.Touch.activeTouches     — 모바일 터치 (1터치 팬, 2터치 핀치)
        /// </summary>
        private void HandlePan()
        {
            // [2026-11-17 공습 Task L-3 — U-11] 아래 조준 중 가드를 "뒤로" 옮겼다.
            //   조준 중에도 두 손가락(화면 이동 + 줌)과 마우스 오른쪽 버튼 끌기(화면 이동)는 통과시키고,
            //   한 손가락 · 왼쪽 버튼 팬만 지금처럼 억제한다(한 손가락은 조준 전용 — U-9).

            // [2026-11-17 — U-11] 「2터치 중에는 팬 비활성화」 가드를 없앴다. 이제 두 손가락 = 화면 이동(중점) + 줌(거리)이다
            //   (아래 HandleTwoFingerGesture — 평소 · 조준 중 모두).
            var activeTouches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
            bool aiming = SkillAimController.IsAiming;

            float panSpeed = _config != null ? _config.CameraPanSpeed : 1f;

            // 지금 "눌려 있는"(이번 프레임에 끝나지 않은) 손가락 수. activeTouches 에는 이번 프레임에 뗀 손가락도 들어 있어
            //   그대로 세면 손을 뗀 프레임에 손가락 수가 하나 많게 보인다.
            int pressedTouches = CountPressedTouches(activeTouches);

            // --- 두 손가락 = 화면 이동 + 줌 (평소 · 조준 중 공통 — 2026-11-17 U-11) ---
            if (Touchscreen.current != null && pressedTouches >= 2)
            {
                HandleTwoFingerGesture(activeTouches, aiming, panSpeed);
                return;
            }
            if (_twoFingerActive)
            {
                // 두 손가락 → 한 손가락 / 0 손가락으로 줄었다 → 제스처 끝(1줄 진단).
                //   한 손가락이 남으면 아래 한 손가락 팬이 _isDragging == false 를 보고 기준점을 "지금 손가락 위치"로 다시 잡는다(R-17 — 튐 방지).
                EndTwoFingerGesture(pressedTouches, aiming);
            }

            // --- 마우스 오른쪽 버튼 끌기 = 화면 이동 (PC · 에디터, 평소 · 조준 중 공통 — 2026-11-17 U-11) ---
            var mouse = Mouse.current;
            if (mouse != null && activeTouches.Count == 0)
                HandleRightDragPan(mouse, aiming, panSpeed);

            // 조준 중에는 한 손가락 · 왼쪽 버튼 팬을 억제한다(옛 맨 위 가드와 같은 동작 — 한 손가락은 조준 전용, U-9).
            if (aiming)
            {
                _isDragging = false;
                return;
            }

            // --- 마우스 팬 (에디터 및 데스크톱) ---
            // activeTouches.Count == 0: 모바일에서 Mouse.current가 null이 아닐 수 있으므로
            // 터치가 없을 때만 마우스 팬 처리 (터치 팬과 충돌 방지)
            // [2026-11-17] `!_isRightDragging` 을 더했다 — 오른쪽 버튼으로 끄는 중에는 왼쪽 버튼 팬이 같은 프레임에 겹쳐 움직이지 않게.
            if (mouse != null && activeTouches.Count == 0 && !_isRightDragging)
            {
                // 드래그 시작 (마우스 왼쪽 버튼)
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    Vector2 mousePos = mouse.position.ReadValue();
                    _dragOrigin = ScreenToXZPlane(mousePos);
                    _isDragging = true;
                }

                // 드래그 중
                if (mouse.leftButton.isPressed && _isDragging)
                {
                    Vector2 mousePos = mouse.position.ReadValue();
                    Vector3 currentPos = ScreenToXZPlane(mousePos);
                    Vector3 diff = _dragOrigin - currentPos;
                    // XZ 평면에서의 차이만 적용 (Y 높이는 유지)
                    transform.position += new Vector3(diff.x, 0f, diff.z) * panSpeed;
                }

                // 드래그 종료
                if (mouse.leftButton.wasReleasedThisFrame)
                    _isDragging = false;
            }

            // --- 터치 팬 (실제 모바일 디바이스) ---
            // Touchscreen.current != null: 실제 터치스크린 기기에서만 처리
            // (mouse == null 조건은 Android에서 가상 마우스 때문에 항상 false가 될 수 있음)
            // [2026-11-17 공습 Task L-3 — 메인 세션 검토 c · R-17] 한 손가락 팬을 아래처럼 고쳤다.
            //   옛 코드는 기준점(_dragOrigin)을 터치 Began 에서만 잡아서, 두 손가락 → 한 손가락으로 돌아오면 남은 손가락은 Began 이 아니라
            //   예전 기준점으로 계산되어 화면이 튀었다. 또 activeTouches.Count == 1 조건은 "손을 뗀 프레임의 손가락"까지 세어
            //   두 손가락 중 하나를 뗀 프레임에는 한 손가락 팬이 돌지 않았다. 그래서 "지금 눌려 있는" 손가락 수로 세고,
            //   팬이 꺼져 있다가 한 손가락이 되면 그 순간의 손가락 위치를 기준점으로 다시 잡는다.
            if (Touchscreen.current != null)
            {
                if (pressedTouches == 1 && TryGetFirstPressedTouch(activeTouches, out var touch))
                {
                    if (!_isDragging)
                    {
                        // 한 손가락 팬 시작 — 새 터치(Began)든, 두 손가락에서 한 손가락으로 돌아온 경우든
                        //   "지금 손가락 위치"를 기준점으로 잡는다(기준점 재설정 — 튐 방지, R-17).
                        _dragOrigin = ScreenToXZPlane(touch.screenPosition);
                        _isDragging = true;
                    }
                    else
                    {
                        // 터치 이동 — XZ 평면상 월드 좌표 차이만큼 카메라 이동(옛 코드와 같은 계산)
                        Vector3 currentPos = ScreenToXZPlane(touch.screenPosition);
                        Vector3 diff = _dragOrigin - currentPos;
                        transform.position += new Vector3(diff.x, 0f, diff.z) * panSpeed;
                    }
                }
                else if (pressedTouches == 0)
                {
                    // 터치 종료(모든 손가락이 떨어짐)
                    _isDragging = false;
                }
            }
        }

        // ====================================================================
        // [2026-11-17 공습 Task L-3 — U-11] 두 손가락 화면 이동 + 줌 · 오른쪽 버튼 끌기 팬
        // ====================================================================

        // 두 손가락 제스처가 진행 중인가.
        private bool _twoFingerActive;
        // 마우스 오른쪽 버튼 끌기 팬이 진행 중인가 + 그 기준점(XZ 평면 월드).
        private bool _isRightDragging;
        private Vector3 _rightDragOrigin;
        // 제스처 하나 동안 카메라가 움직인 거리 합(월드) · 시작 때 목표 줌 — 진단 로그 GestureEnd 1줄용(매 프레임 남기지 않는다).
        private float _gesturePanWorld;
        private float _gestureZoomBefore;

        /// <summary> 이번 프레임에 끝나지 않은(눌려 있는) 손가락 수. Ended · Canceled 단계는 세지 않는다. </summary>
        private static int CountPressedTouches(
            UnityEngine.InputSystem.Utilities.ReadOnlyArray<UnityEngine.InputSystem.EnhancedTouch.Touch> touches)
        {
            int n = 0;
            for (int i = 0; i < touches.Count; i++)
                if (IsPressedPhase(touches[i].phase)) n++;
            return n;
        }

        private static bool IsPressedPhase(UnityEngine.InputSystem.TouchPhase phase)
        {
            return phase == UnityEngine.InputSystem.TouchPhase.Began
                || phase == UnityEngine.InputSystem.TouchPhase.Moved
                || phase == UnityEngine.InputSystem.TouchPhase.Stationary;
        }

        /// <summary> 눌려 있는 첫 손가락을 찾는다(손을 뗀 프레임의 손가락은 건너뛴다). </summary>
        private static bool TryGetFirstPressedTouch(
            UnityEngine.InputSystem.Utilities.ReadOnlyArray<UnityEngine.InputSystem.EnhancedTouch.Touch> touches,
            out UnityEngine.InputSystem.EnhancedTouch.Touch touch)
        {
            for (int i = 0; i < touches.Count; i++)
            {
                if (IsPressedPhase(touches[i].phase))
                {
                    touch = touches[i];
                    return true;
                }
            }
            touch = default;
            return false;
        }

        /// <summary>
        /// 두 손가락 = 화면 이동(두 손가락 가운데 점의 이동) + 줌(두 손가락 사이 거리 변화) — 지도 앱 방식(U-11).
        ///   · 줌: 옛 핀치 줌과 같은 식(이전 거리 − 지금 거리) × 줌 속도 × 0.01 → 평소 두 손가락 줌 크기는 전과 같다(R-13).
        ///   · 이동: "지난 프레임 가운데 점 아래의 지도 지점"이 "지금 가운데 점" 아래로 오도록 카메라를 옮긴다.
        ///     각 손가락의 이번 프레임 이동량(delta)으로 지난 프레임 위치를 구하므로, 손가락이 바뀌어도(세 번째 손가락 등) 튀지 않는다.
        /// 눌려 있는 손가락이 3개 이상이면 앞의 2개만 쓴다. 조준 중에도 같다 — 조준 컨트롤러는 첫 손가락 아래 지점을 따라가고
        /// 엣지 스크롤을 끈다(U-15 · U-18).
        /// </summary>
        private void HandleTwoFingerGesture(
            UnityEngine.InputSystem.Utilities.ReadOnlyArray<UnityEngine.InputSystem.EnhancedTouch.Touch> touches,
            bool aiming, float panSpeed)
        {
            // 눌려 있는 앞의 두 손가락.
            int found = 0;
            UnityEngine.InputSystem.EnhancedTouch.Touch t0 = default, t1 = default;
            for (int i = 0; i < touches.Count && found < 2; i++)
            {
                if (!IsPressedPhase(touches[i].phase)) continue;
                if (found == 0) t0 = touches[i]; else t1 = touches[i];
                found++;
            }
            if (found < 2) return;

            if (!_twoFingerActive)
            {
                // 제스처 시작 — 한 손가락 팬 · 오른쪽 버튼 팬은 멈춘다(두 손가락이 끝나면 한 손가락 팬은 기준점을 새로 잡는다).
                _twoFingerActive = true;
                _isDragging = false;
                _isRightDragging = false;
                _gesturePanWorld = 0f;
                _gestureZoomBefore = _targetZoom;
                LogGestureBegin("TwoFinger", aiming);
            }

            Vector2 p0 = t0.screenPosition, p1 = t1.screenPosition;
            Vector2 q0 = p0 - t0.delta, q1 = p1 - t1.delta; // 지난 프레임 위치

            // 줌(옛 핀치 줌과 같은 계산).
            float zoomSpeed = _config != null ? _config.CameraZoomSpeed : 2f;
            float zoomMin = _config != null ? _config.CameraZoomMin : 3f;
            float zoomMax = _config != null ? _config.CameraZoomMax : 12f;
            float prevDist = Vector2.Distance(q0, q1);
            float currDist = Vector2.Distance(p0, p1);
            ApplyZoomDelta((prevDist - currDist) * zoomSpeed * 0.01f, zoomMin, zoomMax);

            // 이동(가운데 점 아래 지도 지점을 손가락에 붙인다 — 한 손가락 팬과 같은 "지도를 끌고 다니는" 느낌).
            Vector2 prevMid = (q0 + q1) * 0.5f;
            Vector2 mid = (p0 + p1) * 0.5f;
            Vector3 diff = ScreenToXZPlane(prevMid) - ScreenToXZPlane(mid);
            Vector3 move = new Vector3(diff.x, 0f, diff.z) * panSpeed;
            transform.position += move;
            _gesturePanWorld += move.magnitude;
        }

        /// <summary> 두 손가락 제스처 끝(손가락이 1개 이하로 줄었다) — 진단 1줄. </summary>
        private void EndTwoFingerGesture(int pressedTouches, bool aiming)
        {
            _twoFingerActive = false;
            bool nextOneFinger = pressedTouches == 1;
            // 조준 중이 아니고 한 손가락이 남으면 다음 한 손가락 팬이 기준점을 새로 잡는다(_isDragging 은 제스처 시작 때 false 로 둠).
            bool originReset = nextOneFinger && !aiming;
            LogGestureEnd("TwoFinger", aiming, nextOneFinger ? "OneFinger" : "None", originReset);
        }

        /// <summary>
        /// 마우스 오른쪽 버튼을 누른 채 끌면 화면 이동(PC · 에디터 — U-11). 왼쪽 버튼 팬과 같은 계산(지도를 끌고 다니는 느낌).
        /// 조준 중에도 동작한다(조준 컨트롤러는 왼쪽 버튼만 읽으므로 조준점 · 시작점은 움직이지 않는다).
        /// </summary>
        private void HandleRightDragPan(Mouse mouse, bool aiming, float panSpeed)
        {
            var right = mouse.rightButton;
            if (right.wasPressedThisFrame && !_twoFingerActive)
            {
                _rightDragOrigin = ScreenToXZPlane(mouse.position.ReadValue());
                _isRightDragging = true;
                _gesturePanWorld = 0f;
                _gestureZoomBefore = _targetZoom;
                LogGestureBegin("RightDrag", aiming);
            }

            if (_isRightDragging && right.isPressed)
            {
                Vector3 currentPos = ScreenToXZPlane(mouse.position.ReadValue());
                Vector3 diff = _rightDragOrigin - currentPos;
                Vector3 move = new Vector3(diff.x, 0f, diff.z) * panSpeed;
                transform.position += move;
                _gesturePanWorld += move.magnitude;
            }

            if (_isRightDragging && !right.isPressed)
            {
                // 오른쪽 버튼을 뗐다(또는 포커스 이동 등으로 눌림이 풀렸다) → 끝.
                _isRightDragging = false;
                LogGestureEnd("RightDrag", aiming, "None", false);
            }
        }

        // ── 진단 로그 [CAM-GESTURE] — 개발 축(GameLog.Dev = [Conditional]). 제스처 시작 · 끝에만 1줄(매 프레임 금지) ──

        private static int Milli(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0;
            return Mathf.RoundToInt(v * 1000f);
        }

        private static string AimModeLabel(bool aiming)
        {
            if (!aiming) return "None";
            return SkillAimController.IsLineAim ? "Line" : "Circle";
        }

        private void LogGestureBegin(string input, bool aiming)
        {
            GameLog.Dev.Info("Input", nameof(CameraController), "[CAM-GESTURE] GestureBegin",
                System.FormattableString.Invariant(
                    $"Diag=CamGesture, DiagRev=1, Event=GestureBegin, Input={input}, Aiming={aiming}, AimMode={AimModeLabel(aiming)}, ZoomMilli={Milli(_targetZoom)}"));
        }

        private void LogGestureEnd(string input, bool aiming, string nextMode, bool originReset)
        {
            GameLog.Dev.Info("Input", nameof(CameraController), "[CAM-GESTURE] GestureEnd",
                System.FormattableString.Invariant(
                    $"Diag=CamGesture, DiagRev=1, Event=GestureEnd, Input={input}, Aiming={aiming}, AimMode={AimModeLabel(aiming)}, PanMilli={Milli(_gesturePanWorld)}, ZoomBefore={Milli(_gestureZoomBefore)}, ZoomAfter={Milli(_targetZoom)}, NextMode={nextMode}, OriginReset={originReset}"));
        }

        /// <summary>
        /// 카메라 위치를 맵 경계 내로 제한 (XZ 평면).
        ///
        /// 핵심 원리:
        ///   55도 틸트 카메라는 transform.position.z ≠ 화면 중심이 바라보는 지면 Z.
        ///   카메라 높이 H에서 tiltAngle로 기울어지면,
        ///   화면 중심 지면 좌표 = camera.z + H / tan(tiltAngle).
        ///   → 카메라 위치를 직접 클램프하면 지면 기준으로는 오프셋이 생겨 엣지 타일을 볼 수 없음.
        ///
        /// 해결:
        ///   1. 카메라 위치 → 지면 look-at 좌표로 변환
        ///   2. look-at 좌표를 타일 경계 내로 클램프 (줌 레벨 반영)
        ///   3. 다시 카메라 위치로 역변환
        ///
        /// 줌 레벨(orthographicSize)에 따라 화면이 표시하는 영역이 달라지므로
        /// halfW/halfH만큼 여유를 두어 타일 끝까지 볼 수 있도록 허용 범위를 동적으로 계산.
        /// → 줌인 시 더 넓은 범위로 이동 가능, 줌아웃 시 맵 중앙 고정.
        /// </summary>
        private void ClampPosition()
        {
            if (!_hasBounds) return;

            // 화면이 표시하는 절반 너비/높이 (월드 단위, 지면 기준)
            float halfW = _cam.orthographicSize * _cam.aspect;
            float sinTilt = Mathf.Sin(_tiltAngle * Mathf.Deg2Rad);
            float halfH = sinTilt > 0.001f ? _cam.orthographicSize / sinTilt : _cam.orthographicSize;

            // 카메라 위치 → 화면 중심이 바라보는 지면 좌표(look-at)로 변환
            float cameraHeight = transform.position.y;
            float tanTilt = Mathf.Tan(_tiltAngle * Mathf.Deg2Rad);
            float zOffset = tanTilt > 0.001f ? cameraHeight / tanTilt : 0f;

            Vector3 pos = transform.position;
            float lookAtX = pos.x;
            float lookAtZ = pos.z + zOffset;

            // 지면 좌표를 타일 경계 내로 클램프
            lookAtX = Mathf.Clamp(lookAtX, _mapBounds.min.x + halfW, _mapBounds.max.x - halfW);
            lookAtZ = Mathf.Clamp(lookAtZ, _mapBounds.min.z + halfH, _mapBounds.max.z - halfH);

            // 다시 카메라 위치로 역변환
            pos.x = lookAtX;
            pos.z = lookAtZ - zOffset;
            transform.position = pos;
        }

        // ====================================================================
        // 엣지 스크롤 (스킬 조준 시 화면 가장자리 자동 팬 — 규칙 18·23)
        // ====================================================================

        /// <summary>
        /// 조준점(스크린 좌표)이 화면 가장자리 여백 안에 들어오면 그 방향으로 카메라를 팬한다.
        /// 이동 후 기존 <see cref="ClampPosition"/>이 맵 경계 정지를 그대로 처리한다(규칙 23 자동 충족).
        ///
        /// 방향 규약:
        ///   카메라는 X축 틸트만 있고 Y 회전이 없으므로 화면-오른쪽=월드 +X, 화면-위=월드 +Z다.
        ///   따라서 오른쪽 가장자리 → +X, 위쪽 가장자리 → +Z로 이동한다.
        /// </summary>
        /// <param name="screenPos">현재 조준점의 스크린 좌표.</param>
        /// <param name="dt">경과 시간(초). 프레임레이트 무관 이동을 위해 곱한다.</param>
        /// <param name="edgeMarginPx">화면 가장자리에서 이 픽셀 여백 안이면 스크롤 발동.</param>
        /// <param name="speed">스크롤 속도(월드 단위/초).</param>
        public void EdgeScroll(Vector2 screenPos, float dt, float edgeMarginPx, float speed)
        {
            if (_gameplayInputBlocked?.Invoke() == true) return;
            if (edgeMarginPx <= 0f || speed <= 0f || dt <= 0f) return;

            float w = Screen.width;
            float h = Screen.height;

            float dirX = 0f;
            float dirZ = 0f;

            if (screenPos.x < edgeMarginPx) dirX = -1f;           // 왼쪽 가장자리 → -X
            else if (screenPos.x > w - edgeMarginPx) dirX = 1f;    // 오른쪽 가장자리 → +X

            if (screenPos.y < edgeMarginPx) dirZ = -1f;            // 아래쪽 가장자리 → -Z
            else if (screenPos.y > h - edgeMarginPx) dirZ = 1f;    // 위쪽 가장자리 → +Z

            if (dirX == 0f && dirZ == 0f) return; // 가장자리 밖 — 이동 없음.

            // 창이 막 닫혀 화면이 내려오는 중일 수 있다 — 얹은 값을 걷고 계산한 뒤 그대로 되돌린다.
            float lift = _appliedLiftZ;
            RemovePanelLift();
            transform.position += new Vector3(dirX, 0f, dirZ) * speed * dt;

            // 맵 경계 정지(규칙 23) — 팬/줌과 동일하게 즉시 보정.
            ClampPosition();
            ApplyPanelLift(lift);
        }

        // ====================================================================
        // 창 비켜 올리기 (건물 창 · 건설 창이 누른 땅을 가리지 않게)
        // ====================================================================

        /// <summary> 아래쪽 창이 차지하는 높이(세이프 영역 기준). 창 여섯 개의 앵커가 모두 0~0.5 다. </summary>
        private const float PanelHeightRatio = 0.5f;

        /// <summary> 창 위로 이만큼(창 위 빈 곳 높이의 비율)은 나와 있어야 「보인다」고 친다. </summary>
        private const float PanelClearRatio = 0.12f;

        /// <summary> 가려진 땅을 올려놓을 자리(창 위 빈 곳 높이의 비율). 방어탑 사거리도 함께 보이는 높이다. </summary>
        private const float PanelRestRatio = 0.35f;

        /// <summary> 올라가고 내려오는 데 걸리는 느낌의 시간(초). 작을수록 빠르다. </summary>
        private const float PanelLiftSmoothSec = 0.1f;

        /// <summary> 지금 올려 둔 양(화면 높이 비율). 비율이라 창이 열린 채 확대 · 축소해도 화면 위 자리가 그대로다. </summary>
        private float _panelLift;
        private float _panelLiftVelocity;
        private float _panelLiftGoal;
        private int _panelFocusVersion = -1;
        private bool _panelFocused;

        /// <summary> transform 에 실제로 얹어 둔 Z 이동량(월드). </summary>
        private float _appliedLiftZ;
        private float _bottomMargin;

        private void RemovePanelLift()
        {
            if (_appliedLiftZ == 0f) return;
            transform.position += new Vector3(0f, 0f, _appliedLiftZ);
            _appliedLiftZ = 0f;
        }

        private void ApplyPanelLift(float worldZ)
        {
            _appliedLiftZ = worldZ;
            if (worldZ != 0f) transform.position -= new Vector3(0f, 0f, worldZ); // 카메라가 아래(-Z)로 가면 화면 속 땅은 올라간다
        }

        /// <summary> 창이 열려 있으면 목표 높이로, 닫히면 0 으로 부드럽게 옮긴다. 얹은 값을 걷어 낸 상태에서 호출한다. </summary>
        private void UpdatePanelLift()
        {
            bool focused = BuildingPanelFocus.TryGet(out Vector3 point);
            if (focused && (!_panelFocused || _panelFocusVersion != BuildingPanelFocus.Version))
            {
                // 열릴 때 한 번만 정한다. 열린 뒤 손으로 화면을 밀면 민 대로 따라가고 되돌리지 않는다.
                _panelLiftGoal = PanelLiftFor(point);
                _panelFocusVersion = BuildingPanelFocus.Version;
            }
            _panelFocused = focused;

            float goal = focused ? _panelLiftGoal : 0f;
            _panelLift = Mathf.SmoothDamp(_panelLift, goal, ref _panelLiftVelocity, PanelLiftSmoothSec,
                                          Mathf.Infinity, Time.unscaledDeltaTime);
            _panelLift = Mathf.Min(_panelLift, MaxPanelLift());
            if (Mathf.Abs(_panelLift - goal) < 0.0005f) _panelLift = Mathf.Min(goal, MaxPanelLift());
            if (_panelLift <= 0f)
            {
                _panelLift = 0f;
                return;
            }
            ApplyPanelLift(_panelLift * WorldZPerScreenHeight());
        }

        /// <summary> 화면 높이 1 만큼이 지면 Z 로 몇 월드 단위인가(기울어진 직교 카메라). </summary>
        private float WorldZPerScreenHeight()
        {
            float sinTilt = Mathf.Sin(_tiltAngle * Mathf.Deg2Rad);
            return 2f * _cam.orthographicSize / Mathf.Max(0.001f, sinTilt);
        }

        /// <summary> 창 위쪽 끝과 그 위 빈 곳의 높이(둘 다 화면 높이 비율). </summary>
        private static void GetPanelEdges(out float panelTop, out float free)
        {
            Rect safe = Screen.safeArea;
            float h = Mathf.Max(1f, Screen.height);
            panelTop = (safe.yMin + safe.height * PanelHeightRatio) / h;
            free = safe.yMax / h - panelTop;
        }

        /// <summary> 이 땅이 창에 가려지지 않으려면 화면을 얼마나 올려야 하는가. 이미 보이면 0. </summary>
        private float PanelLiftFor(Vector3 viewPoint)
        {
            GetPanelEdges(out float panelTop, out float free);
            float y = _cam.WorldToScreenPoint(viewPoint).y / Mathf.Max(1f, Screen.height);
            if (y >= panelTop + free * PanelClearRatio) return 0f;
            return panelTop + free * PanelRestRatio - y;
        }

        /// <summary> 맵 아래쪽 끝이 창 위쪽 끝보다 위로 올라오지 않는 한도. 맵 밖 빈 곳은 창 뒤에만 있게 한다. </summary>
        private float MaxPanelLift()
        {
            if (!_hasBounds) return 1f;
            GetPanelEdges(out float panelTop, out _);
            float edgeY = _cam.WorldToScreenPoint(new Vector3(_mapBounds.center.x, 0f, _mapBounds.min.z + _bottomMargin)).y
                          / Mathf.Max(1f, Screen.height);
            return Mathf.Max(0f, panelTop - edgeY);
        }

        // ====================================================================
        // XZ 평면 레이캐스트
        // ====================================================================

        /// <summary>
        /// 스크린 좌표 → XZ 평면(Y=0) 위의 월드 좌표로 변환.
        /// 카메라 레이를 XZ 평면에 교차시켜 정확한 월드 위치를 얻음.
        /// </summary>
        private Vector3 ScreenToXZPlane(Vector2 screenPos)
        {
            Ray ray = _cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            if (_xzPlane.Raycast(ray, out float distance))
            {
                return ray.GetPoint(distance);
            }
            // 레이캐스트 실패 시 (카메라가 평면과 평행한 극단적 경우) 폴백
            return transform.position;
        }

        // ====================================================================
        // EnhancedTouch 활성화/비활성화
        // ====================================================================

        /// <summary>
        /// New Input System의 EnhancedTouch를 활성화.
        /// EnhancedTouch.Touch.activeTouches를 사용하려면 반드시 Enable 필요.
        /// OnEnable/OnDisable에서 짝을 맞춰 호출해야 함 (참조 카운트 방식).
        /// </summary>
        private void OnEnable()
        {
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
        }

        private void OnDestroy()
        {
            _zoomTween?.Kill();
        }
    }
}
