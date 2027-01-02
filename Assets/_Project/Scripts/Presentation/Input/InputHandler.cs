// ============================================================================
// InputHandler.cs
// 마우스/터치 입력을 받아 적절한 UseCase로 전달하는 입력 처리기.
//
// 부착 위치: [Input]/InputHandler
//
// 입력 판정 로직:
//   클릭(탭) vs 드래그를 구분해야 함.
//   - 마우스를 누른 채 일정 거리 이상 움직이면 → 드래그 (카메라 팬)
//   - 마우스를 짧게 누르고 떼면 → 클릭 (타일 선택 / 유닛 이동)
//
// 클릭 시 동작:
//   1. 건물 UI가 열려있으면 → 닫기
//   2. 건물이 있는 타일 → 타일 선택
//   3. 자기 팀 빈 타일 → 건물 배치 팝업
//   4. 기타 → 타일 선택 (하이라이트)
//
// 유닛 이동은 AI 전용 — 플레이어 직접 이동 없음.
//
// New Input System 사용:
//   UnityEngine.InputSystem 패키지의 Mouse, Touchscreen 클래스 사용.
//   레거시 Input 클래스 대신 Mouse.current / Touchscreen.current로 접근.
//
// Presentation 레이어 — Unity 의존.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Hexiege.Domain;
using Hexiege.Application;
using Hexiege.Core;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    public class InputHandler : MonoBehaviour
    {
        // ====================================================================
        // 외부 의존성 (GameBootstrapper에서 주입)
        // ====================================================================

        /// <summary> 타일 선택 처리 UseCase. </summary>
        private GridInteractionUseCase _gridInteraction;

        /// <summary> 건물 배치 UseCase. </summary>
        private BuildingPlacementUseCase _buildingPlacement;

        /// <summary> 건물 선택 팝업 UI. </summary>
        private BuildingPlacementUI _buildingUI;

        /// <summary> 생산 패널 UI. </summary>
        private ProductionPanelUI _productionUI;

        /// <summary> 비생산 건물(MiningPost/Tower/특수건물) 클릭 시 표시되는 공용 액션 패널. </summary>
        private BuildingActionPanelUI _actionPanelUI;

        /// <summary> 연구소(Research) 클릭 시 표시되는 유닛 강화(연구) 패널. </summary>
        private ResearchPanelUI _researchPanelUI;

        /// <summary> 스킬 건물(FlightFacility/MagicBuilding) 클릭 시 표시되는 전용 스킬 패널. </summary>
        private BuildingSkillPanelUI _skillPanelUI;

        /// <summary> MistShrine(HealShrine) 클릭 시 표시되는 전용 물안개 힐 패널. </summary>
        private MistShrinePanelUI _mistShrinePanelUI;

        /// <summary> 스킬 지점 조준 컨트롤러. 조준 중이면 타일 선택 입력을 억제한다. </summary>
        private SkillAimController _skillAimController;

        /// <summary> 메인 카메라 참조 (ScreenToWorldPoint 변환용). </summary>
        private Camera _mainCamera;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary> 마우스 버튼을 누른 시점의 스크린 좌표. 클릭/드래그 판정용. </summary>
        private Vector2 _pointerDownPos;
        private bool _ignorePointerUntilReleased;

        // [2026-11-17 공습 Task L-3 — 메인 세션 검토 d · Plan R-12 · R-18]
        //   이번 접촉(첫 손가락이 닿고 ~ 모든 손가락이 떨어질 때까지) 중에 손가락이 두 개 이상 닿은 적이 있는가.
        //   두 손가락은 이제 화면 이동 + 줌 제스처(CameraController — U-11)다. 두 손가락을 거의 움직이지 않고 떼면
        //   아래 「10px 미만 = 클릭」 판정에 걸려 건물 패널이 열리거나 타일이 선택될 수 있으므로, 그런 접촉은 클릭으로 처리하지 않는다.
        //   (첫 손가락을 먼저 떼면 primaryTouch 가 남은 손가락을 가리킬 수 있어 "어느 손가락의 release 인가"로는 가를 수 없다 —
        //    그래서 손가락 하나하나가 아니라 "접촉 전체" 단위로 막는다.)
        private bool _contactHadMultiTouch;

        private System.Func<bool> _gameplayInputBlocked;
        /// <summary>게임 입력 판정은 조합 루트가 주입한다. 없는 경우 기존 동작을 유지한다.</summary>
        public void SetGameplayInputGate(System.Func<bool> isBlocked)
        {
            _gameplayInputBlocked = isBlocked;
        }

        /// <summary>종료/시작 전환의 이전 press와 release를 다음 경기로 넘기지 않는다.</summary>
        public void ResetGameplayPointer()
        {
            _pointerDownPos = default;
            _ignorePointerUntilReleased = true;
        }



        /// <summary>
        /// 클릭으로 인정하는 최대 이동 거리 (픽셀).
        /// 이 이상 움직이면 드래그로 간주하여 클릭 무시.
        /// </summary>
        private const float ClickThreshold = 10f;

        /// <summary> XZ 평면 (Y=0). 스크린 좌표 → 월드 좌표 변환에 사용. </summary>
        private static readonly Plane _xzPlane = new Plane(Vector3.up, Vector3.zero);

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// 외부 의존성 주입. GameBootstrapper에서 호출.
        /// </summary>
        public void Initialize(
            GridInteractionUseCase gridInteraction,
            Camera mainCamera,
            BuildingPlacementUseCase buildingPlacement,
            BuildingPlacementUI buildingUI,
            ProductionPanelUI productionUI,
            BuildingActionPanelUI actionPanelUI,
            ResearchPanelUI researchPanelUI = null,
            BuildingSkillPanelUI skillPanelUI = null,
            SkillAimController skillAimController = null,
            MistShrinePanelUI mistShrinePanelUI = null)
        {
            _gridInteraction = gridInteraction;
            _mainCamera = mainCamera;
            _buildingPlacement = buildingPlacement;
            _buildingUI = buildingUI;
            _productionUI = productionUI;
            // 비생산 건물용 공용 액션 패널 — Castle 제외, MiningPost/Tower/특수건물 클릭 시 표시.
            _actionPanelUI = actionPanelUI;
            // 연구소(Research) 클릭 라우팅용 강화 패널 — 없으면(null) 연구소는 기존 액션 패널로 폴백.
            _researchPanelUI = researchPanelUI;
            // 스킬 건물(FlightFacility/MagicBuilding) 클릭 라우팅용 전용 패널 — 없으면(null) 기존 액션 패널로 폴백.
            _skillPanelUI = skillPanelUI;
            // 스킬 지점 조준 컨트롤러 — 조준 중 타일 선택 억제 가드에 사용.
            _skillAimController = skillAimController;
            // MistShrine(HealShrine) 클릭 라우팅용 전용 패널 — 없으면(null) 기존 액션 패널로 폴백.
            _mistShrinePanelUI = mistShrinePanelUI;
        }

        // ====================================================================
        // 매 프레임 입력 처리
        // ====================================================================

        /// <summary>
        /// 매 프레임 마우스 입력을 확인하여 클릭/드래그를 판정.
        ///
        /// New Input System API:
        ///   Mouse.current          — 현재 마우스 디바이스 (null이면 마우스 미연결)
        ///   .leftButton            — 왼쪽 버튼 컨트롤
        ///   .wasPressedThisFrame   — 이번 프레임에 눌렸는지 (GetMouseButtonDown 대체)
        ///   .wasReleasedThisFrame  — 이번 프레임에 떼졌는지 (GetMouseButtonUp 대체)
        ///   .position.ReadValue()  — 현재 마우스 스크린 좌표 (Input.mousePosition 대체)
        /// </summary>
        private void Update()
        {
            if (_gameplayInputBlocked?.Invoke() == true)
            {
                _pointerDownPos = default;
                _ignorePointerUntilReleased = true;
                return;
            }
            if (_ignorePointerUntilReleased)
            {
                // 결과/재경기 버튼의 release가 새 경기 타일 클릭으로 넘어가지 않도록 버린다.
                bool held = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                    || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
                if (!held) _ignorePointerUntilReleased = false;
                return;
            }
            // 의존성 미주입 상태면 무시
            if (_mainCamera == null) return;

            // [2026-11-17 L-3] 지금 눌려 있는 손가락 수를 세어, 두 개 이상이면 이번 접촉을 "두 손가락 제스처"로 표시한다(위 필드 설명).
            var touchscreen = Touchscreen.current;
            int pressedTouchCount = CountPressedTouches(touchscreen);
            if (pressedTouchCount >= 2) _contactHadMultiTouch = true;

            // 마우스 입력 처리 (에디터/PC)
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _pointerDownPos = mouse.position.ReadValue();
                }

                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    Vector2 currentPos = mouse.position.ReadValue();
                    float dragDist = Vector2.Distance(_pointerDownPos, currentPos);
                    // [2026-11-17 L-3] 두 손가락 제스처였던 접촉이면 클릭으로 처리하지 않는다(터치 기기의 합성 마우스 release 대비).
                    //   PC 마우스만 쓰는 에디터에서는 손가락이 없어 _contactHadMultiTouch 가 늘 false → 옛 동작 그대로.
                    //   옛 줄(기록용): if (dragDist < ClickThreshold) HandleClick(currentPos);
                    if (dragDist < ClickThreshold)
                    {
                        if (_contactHadMultiTouch) LogTapSuppressed("Mouse", dragDist);
                        else HandleClick(currentPos);
                    }
                }
            }

            // 터치 입력 처리 (모바일)
            // [2026-11-17] touchscreen 변수는 위에서 먼저 읽는다(손가락 수 세기). 옛 줄(기록용): var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;

                // 터치 시작 → 위치 기록
                if (primaryTouch.press.wasPressedThisFrame)
                {
                    _pointerDownPos = primaryTouch.position.ReadValue();
                }

                // 터치 끝 → 클릭인지 드래그인지 판정
                if (primaryTouch.press.wasReleasedThisFrame)
                {
                    Vector2 currentPos = primaryTouch.position.ReadValue();
                    float dragDist = Vector2.Distance(_pointerDownPos, currentPos);
                    // [2026-11-17 L-3] 두 손가락 제스처였던 접촉은 클릭으로 처리하지 않는다(R-18 — 두 손가락을 뗀 순간 패널 · 타일 선택 방지).
                    //   옛 줄(기록용): if (dragDist < ClickThreshold) HandleClick(currentPos);
                    if (dragDist < ClickThreshold)
                    {
                        if (_contactHadMultiTouch) LogTapSuppressed("TwoFinger", dragDist);
                        else HandleClick(currentPos);
                    }
                }
            }

            // 모든 손가락이 떨어졌고 마우스 왼쪽 버튼도 눌려 있지 않으면 접촉이 끝난 것 → 표시를 지운다(다음 탭은 정상 클릭).
            //   release 판정(위)보다 "뒤"에 둬야 마지막 손가락을 뗀 프레임의 클릭까지 막는다.
            bool mouseHeld = mouse != null && mouse.leftButton.isPressed;
            if (pressedTouchCount == 0 && !mouseHeld) _contactHadMultiTouch = false;
        }

        /// <summary>
        /// 지금 눌려 있는 손가락 수(2026-11-17 L-3). 터치스크린이 없으면 0.
        /// primaryTouch 가 아니라 손가락 전체(touches)를 센다 — 두 번째 손가락까지 보기 위해서다.
        /// </summary>
        private static int CountPressedTouches(Touchscreen touchscreen)
        {
            if (touchscreen == null) return 0;
            var touches = touchscreen.touches;
            int n = 0;
            for (int i = 0; i < touches.Count; i++)
                if (touches[i].press.isPressed) n++;
            return n;
        }

        /// <summary>
        /// [진단 — [CAM-GESTURE] TapSuppressed] 두 손가락 제스처를 뗀 순간 클릭이 될 뻔한 것을 막았을 때 1줄(L-L30 — 개발 축).
        /// 접촉이 끝날 때만 남으므로 매 프레임 스팸이 아니다.
        /// </summary>
        private static void LogTapSuppressed(string input, float dragDistPx)
        {
            GameLog.Dev.Info("Input", nameof(InputHandler), "[CAM-GESTURE] TapSuppressed",
                System.FormattableString.Invariant(
                    $"Diag=CamGesture, DiagRev=1, Event=TapSuppressed, Input={input}, TapSuppressed=True, DragPx={Mathf.RoundToInt(dragDistPx)}, Aiming={SkillAimController.IsAiming}"));
        }

        // ====================================================================
        // 클릭 처리
        // ====================================================================

        /// <summary>
        /// 클릭된 스크린 좌표를 처리.
        ///
        /// 판정 순서 — GameSystemRules_UI.md 「무작위 맵 타일 선택과 건설 패널」 규칙 5와
        /// 같은 순서이며, 아래 코드도 위에서부터 정확히 이 순서로 읽힌다.
        ///
        ///   (사전 처리) 스킬 조준 중 / 랠리포인트 지정 중 / UI 위 클릭 / 팝업 닫힘 프레임 → 통과 차단
        ///               (랠리포인트 지정 중 지정 불가 칸을 탭하면 토스트만 띄우고 조준을 유지한다)
        ///   (사전 처리 통과 후) 랠리포인트 깃발을 모두 숨긴 다음 아래 분기로 간다
        ///   1. 기존 building action 분기        — 건물이 있는 타일: 종류별 패널 + 타일 선택
        ///   2. MineKind 기반 MiningPost 자격 분기 — 광산 타일: 채굴소 배치 팝업 + 타일 선택
        ///   3. TileKind.Blocked  → 선택 불가. 선택 해제 + 배치 패널 닫기(토스트 없음)
        ///   4. TileKind.NoBuild  → 자기 팀: 선택 + ToastKey.BuildingNotAllowed
        ///                          중립·적: 선택만
        ///   5. TileKind.Normal   → 지금까지와 동일 (자기 팀 빈 타일이면 건물 배치 팝업)
        ///
        /// 🔴 1·2번이 3·4번보다 반드시 먼저다. 광산 위 채굴소는 NoBuild 타일에서도 지을 수 있는
        ///    예외인데, NoBuild 처리가 먼저 오면 그 예외가 통째로 막히기 때문이다.
        /// </summary>
        private void HandleClick(Vector2 screenPos)
        {
            if (_gameplayInputBlocked?.Invoke() == true) return;
            // --------------------------------------------------------
            // 0.5. 랠리포인트 설정 모드 (UI 체크보다 우선)
            //    팝업이 닫힌 상태에서 타일을 선택해야 하므로
            //    IsPointerOverUI보다 먼저 처리해야 함.
            // --------------------------------------------------------
            // 스킬 지점 조준 중에는 타일 선택/건물 팝업을 억제한다(조준 컨트롤러가 입력을 소유).
            // 조준은 SkillAimController가 press/drag/release를 자체 처리하므로 여기서는 통과만 막는다.
            if (SkillAimController.IsAiming)
                return;

            if (_productionUI != null && _productionUI.IsSettingRallyPoint
                && Time.frameCount != _productionUI.RallyPointSetFrame)
            {
                // XZ 평면 레이캐스트 → 뷰 좌표 → 도메인 좌표로 역변환
                Vector3 rallyViewPos = ScreenToXZPlane(screenPos);
                Vector3 rallyWorldPos = ViewConverter.FromView(rallyViewPos);
                HexCoord rallyCoord = HexMetrics.WorldToHex(rallyWorldPos);

                // 깃발을 꽂을 수 없는 칸(맵 바깥 / 화면에 타일이 없는 막힌 타일)이면
                //   안내 토스트만 띄우고 여기서 끝낸다.
                //   - 완료 처리(CompleteRallyPointSetting)를 부르지 않으므로 「조준 중」 상태가 그대로 남는다.
                //     → 생산 창을 다시 열 필요 없이, 다음 탭이 다시 이 분기로 들어와 다른 칸을 고를 수 있다.
                //   - 타일 선택(SelectTileAt)도 부르지 않는다. 고른 칸이 없기 때문이다.
                //   - 토스트는 이 기기 화면에만 뜬다(멀티플레이에서 상대 화면에는 뜨지 않는다).
                //   판정 기준은 서버 RPC가 다시 검사할 때와 같다(생산 패널 → 생산 UseCase의 같은 메서드).
                if (!_productionUI.CanSetRallyPointAt(rallyCoord))
                {
                    ToastUI.Show(ToastKey.RallyPointNotAllowed);
                    return;
                }

                _productionUI.CompleteRallyPointSetting(rallyCoord);
                _gridInteraction?.Deselect(); // 고른 자리는 깃발이 알려 준다. 창이 닫힌 뒤이므로 선택 표시는 남기지 않는다.
                return;
            }

            // --------------------------------------------------------
            // 0. UI 위 클릭이면 게임 입력 무시 (UI EventSystem이 처리)
            //    New Input System에서는 IsPointerOverGameObject()가
            //    불안정하므로 RaycastAll로 직접 판정.
            //    팝업이 같은 프레임에 닫힌 경우에도 클릭 통과 방지.
            // --------------------------------------------------------
            if (IsPointerOverUI(screenPos))
                return;

            int frame = Time.frameCount;
            // 같은 프레임에 팝업이 닫힌 경우, 그 닫힘 클릭이 다시 타일 선택으로 흘러가지 않도록 차단.
            // 비생산 건물 액션 패널도 동일하게 ClosedFrame 가드 적용.
            //
            // ⚠️ 아래 뒤쪽 3항(연구·스킬·MistShrine)은 2026-08-10에 추가되었다.
            //   · 연구 패널·스킬 패널: 필드·주입·열기 호출은 모두 갖춰져 있는데 이 가드에서만 빠져 있던
            //     **기존 결손**이다. 두 패널을 배경 탭으로 닫으면 그 클릭이 같은 프레임에 뒤쪽 타일 선택으로
            //     새어 나갈 수 있었다. TechnicalDesignDocument.md "PopupClosedFrame(팝업 닫힘 프레임 보호)"
            //     패턴은 모든 팝업이 가드에 포함되어야 성립하므로 함께 보정했다(사용자 승인).
            //   · MistShrine 패널: 이번에 새로 추가된 팝업이라 같은 가드가 필요하다(MistShrine UI 규칙 4).
            //   각 항은 != null 가드를 동반하므로, 씬에 배선되지 않은 패널은 기존과 똑같이 무시된다.
            if ((_buildingUI != null && _buildingUI.ClosedFrame == frame)
                || (_productionUI != null && _productionUI.ClosedFrame == frame)
                || (_actionPanelUI != null && _actionPanelUI.ClosedFrame == frame)
                || (_researchPanelUI != null && _researchPanelUI.ClosedFrame == frame)
                || (_skillPanelUI != null && _skillPanelUI.ClosedFrame == frame)
                || (_mistShrinePanelUI != null && _mistShrinePanelUI.ClosedFrame == frame))
                return;

            // --------------------------------------------------------
            // 0.7. 맵을 클릭하면 랠리포인트 깃발을 먼저 모두 숨긴다.
            //    「깃발을 꽂은 뒤 맵의 다른 곳을 누르면 깃발이 바로 사라진다」 동작이다.
            //    - 여기까지 왔다는 것은 스킬 조준·랠리 조준·UI 위 클릭·팝업이 닫힌 프레임이 아니라는 뜻이다
            //      (위에서 모두 먼저 return 했다). 즉 「진짜 맵 클릭」만 이 줄에 닿는다.
            //    - 건물·금광·일반 타일뿐 아니라 빈 곳(막힌 타일)·맵 밖을 눌러도 숨긴다.
            //    - 내 생산 건물을 누른 경우에는 아래 1번 분기에서 생산 패널이 열리고,
            //      패널이 열릴 때 「그 건물의 깃발만」 다시 켠다. 그래서 결과적으로 그 깃발만 보인다.
            //    - 생산 패널은 MonoBehaviour라 이 파일의 다른 패널들처럼 != null 로 검사한다.
            // --------------------------------------------------------
            if (_productionUI != null)
                _productionUI.HideAllRallyMarkers();

            // 스크린 좌표 → XZ 평면 레이캐스트 → 뷰 좌표 → 도메인 월드 좌표로 역변환
            Vector3 viewPos = ScreenToXZPlane(screenPos);
            Vector3 worldPos = ViewConverter.FromView(viewPos);

            // 도메인 월드 좌표 → 헥스 좌표
            HexCoord clickedCoord = HexMetrics.WorldToHex(worldPos);

            // --------------------------------------------------------
            // 1. 기존 building action 분기 (규칙 5의 1번)
            //    건물이 있는 타일 → 종류에 따라 분기
            //    (1) 생산건물(IsProductionBuilding == true)
            //          : 풀스펙 생산 패널(유닛 버튼/큐/업그레이드 등) 표시
            //    (2) 비생산건물 (CanShowActionPanel == true)
            //          : 공용 액션 패널(건물 그림 + 능력치 + 철거) 표시
            //            성(Castle)도 이 창으로 열며, 철거 버튼만 나오지 않는다
            //
            //    자기 팀이 아니거나 사망 상태(IsAlive == false)면 어느 팝업도 띄우지 않는다.
            // --------------------------------------------------------
            if (_buildingPlacement != null)
            {
                BuildingData buildingAtPos = _buildingPlacement.GetBuildingAt(clickedCoord);
                if (buildingAtPos != null)
                {
                    // 자기 팀 건물인지 + 살아있는지 사전 검사. 적 건물 클릭은 기존처럼 팝업 미표시.
                    bool isMine = buildingAtPos.Team == LocalPlayerTeam.Current;
                    bool isAlive = buildingAtPos.IsAlive;

                    if (isMine && isAlive)
                    {
                        if (BuildingTypeHelper.IsProductionBuilding(buildingAtPos.Type)
                            && _productionUI != null)
                        {
                            // (1) 생산 건물 → 생산 패널 (유닛 버튼, 큐, 업그레이드 포함 풀스펙)
                            _productionUI.Show(buildingAtPos);
                        }
                        else if (buildingAtPos.Type == BuildingType.Research
                            && _researchPanelUI != null)
                        {
                            // (2) 연구소(Research) → 유닛 강화(연구) 패널.
                            //   연구는 특정 연구소 종속이 아니라 팀 트랙 단위지만, 착수한 연구소 Id는
                            //   파괴 시 취소·환불 기준으로 기록되므로 클릭한 건물을 그대로 넘긴다.
                            //   (_researchPanelUI 미배선 시엔 아래 액션 패널 분기로 폴백된다.)
                            _researchPanelUI.Open(buildingAtPos);
                        }
                        else if ((buildingAtPos.Type == BuildingType.FlightFacility
                                  || buildingAtPos.Type == BuildingType.MagicBuilding)
                            && _skillPanelUI != null)
                        {
                            // (2b) 스킬 건물(FlightFacility=Human / MagicBuilding=Spirit·Trans 공유) →
                            //   전용 스킬 패널. 종족 로드아웃으로 슬롯 1~5를 동적으로 채운다(규칙 1·6·8·9).
                            //   (_skillPanelUI 미배선 시엔 아래 액션 패널 분기로 폴백된다.)
                            _skillPanelUI.Show(buildingAtPos);
                        }
                        else if (buildingAtPos.Type == BuildingType.HealShrine
                            && _mistShrinePanelUI != null)
                        {
                            // (2c) MistShrine(초월 회복 건물) → 전용 물안개 힐 패널.
                            //   사용(탭=시전 / 롱프레스=자동 토글) + 철거 + 회복 범위 표시를 담당한다.
                            //   범위 표시는 이 분기까지 온 경우(= 내 팀 · 생존)만 켜지므로,
                            //   이 분기를 감싸고 있는 사전 검사(건물을 찾은 직후의 "내 팀 건물인가 +
                            //   살아있는가" 조건문) 덕분에 "적 MistShrine은 범위를 보여주지 않는다"
                            //   (UI 규칙 8)가 추가 코드 없이 성립한다.
                            //   (_mistShrinePanelUI 미배선 시엔 아래 액션 패널 분기로 폴백된다.)
                            _mistShrinePanelUI.Show(buildingAtPos);
                        }
                        else if (BuildingTypeHelper.CanShowActionPanel(buildingAtPos.Type)
                            && _actionPanelUI != null)
                        {
                            // (3) 비생산 건물(성 포함) → 공용 액션 패널 (건물 그림 + 능력치 + 철거. 성은 철거 없음)
                            _actionPanelUI.Show(buildingAtPos);
                        }
                    }
                    // 적 건물 클릭: 어떤 팝업도 띄우지 않음 (기존 동작 유지)

                    // 선택은 같은 땅을 다시 누르면 풀린다. 내 건물을 다시 눌러 창을 여는 경우에는 선택 표시가
                    // 꺼지면 안 되므로, 이미 선택된 내 건물이면 그대로 둔다.
                    bool keepSelection = isMine && isAlive && _gridInteraction != null
                        && _gridInteraction.SelectedCoord.HasValue && _gridInteraction.SelectedCoord.Value == clickedCoord;
                    if (!keepSelection) _gridInteraction?.SelectTileAt(worldPos);
                    return;
                }
            }

            // --------------------------------------------------------
            // 2. MineKind 기반 MiningPost 자격 분기 (규칙 5의 2번)
            //    금광 타일(건물 없음) → 채굴소 건설 팝업
            //
            //    🔴 이 분기가 아래 3·4번(Blocked/NoBuild)보다 먼저 있어야 한다.
            //       채굴소는 NoBuild 타일 위에서도 지을 수 있는 예외이기 때문이다.
            //       순서를 바꾸면 광산이 NoBuild 타일에 놓인 순간 채굴소를 못 짓게 된다.
            // --------------------------------------------------------
            if (_buildingPlacement != null &&
                _buildingPlacement.CanPlaceMiningPost(clickedCoord, LocalPlayerTeam.Current))
            {
                _buildingUI?.Show(clickedCoord, LocalPlayerTeam.Current);
                _gridInteraction?.SelectTileAt(worldPos);
                return;
            }

            // --------------------------------------------------------
            // 3~5. TileKind(지형 종류) 기반 판정 (규칙 5의 3~5번 / 규칙 6·7·8)
            //
            //   "어떤 타일인가"의 판정은 Application 레이어(GridInteractionUseCase)가 하고,
            //   그 결과를 받아 화면 반응(패널 닫기·토스트)만 여기서 처리한다.
            //   선택·하이라이트 이벤트 발행은 SelectTileByKind 안에서 이미 끝난다.
            //
            //   _gridInteraction이 아직 주입되지 않았다면(씬 초기화 전 등) 예전과 똑같이
            //   "선택은 못 하지만 흐름은 계속" 이어지도록 Normal로 간주한다.
            // --------------------------------------------------------
            TileClickOutcome outcome = _gridInteraction != null
                ? _gridInteraction.SelectTileByKind(worldPos, LocalPlayerTeam.Current)
                : TileClickOutcome.Normal;

            // 3. 막힌 타일(Blocked) 또는 격자 밖 빈 공간 → 선택 불가 (규칙 6)
            //    선택은 이미 해제됐고, 여기서는 열려 있던 배치 패널만 닫는다. 토스트는 없다.
            if (outcome == TileClickOutcome.NotSelectable)
            {
                CloseBuildingPlacementPanel();
                return;
            }

            // 4-a. 자기 팀 소유 건설 불가 타일(NoBuild) → 선택은 되지만 건설은 막는다 (규칙 7)
            if (outcome == TileClickOutcome.NoBuildOwnTeam)
            {
                CloseBuildingPlacementPanel();
                ToastUI.Show(ToastKey.BuildingNotAllowed);
                return;
            }

            // 4-b. 중립·적 소유 건설 불가 타일(NoBuild) → 선택만. 건설 의도가 없으니 토스트도 없다 (규칙 8)
            if (outcome == TileClickOutcome.NoBuildOther)
            {
                CloseBuildingPlacementPanel();
                return;
            }

            // --------------------------------------------------------
            // 5. 일반 타일(Normal) → 지금까지와 동일 (규칙 5의 5번)
            //    자기 팀 빈 타일이면 건물 배치 팝업을 연다.
            //    (선택·하이라이트는 위 SelectTileByKind에서 이미 처리됐으므로
            //     예전처럼 SelectTileAt을 다시 부르지 않는다 — 다시 부르면 같은 타일
            //     재클릭으로 간주돼 방금 켠 하이라이트가 즉시 꺼진다.)
            // --------------------------------------------------------
            if (_buildingPlacement != null &&
                _buildingPlacement.CanPlaceBuilding(clickedCoord, LocalPlayerTeam.Current))
            {
                _buildingUI?.Show(clickedCoord, LocalPlayerTeam.Current);
            }
        }

        /// <summary>
        /// 열려 있는 건물 배치 팝업을 닫는다.
        /// 규칙 6·7·8이 공통으로 요구하는 "이전 타일에서 열린 패널이 남아 있으면 닫는다"를 담당.
        ///
        /// IsOpen을 먼저 확인하는 이유:
        ///   BuildingPlacementUI.Close()는 UIManager의 공유 BlockingOverlay도 함께 숨긴다.
        ///   열려 있지도 않은데 호출하면 다른 UI가 쓰고 있는 오버레이까지 꺼질 수 있다.
        /// </summary>
        private void CloseBuildingPlacementPanel()
        {
            if (_buildingUI != null && _buildingUI.IsOpen)
            {
                _buildingUI.Close();
            }
        }

        // ====================================================================
        // UI 히트 판정
        // ====================================================================

        private EventSystem _uiRaycastEventSystem;
        private PointerEventData _uiRaycastEventData;
        private List<RaycastResult> _uiRaycastResults;
        private bool _uiRaycastInUse;

        private void OnEnable() => BuildingPanelFocus.Closed += OnBuildingPanelClosed;

        /// <summary> 건물 창이나 건설 창이 닫히면 그 땅의 선택을 푼다. 그사이 다른 땅을 골랐으면 그대로 둔다. </summary>
        private void OnBuildingPanelClosed(HexCoord coord)
        {
            if (_gridInteraction == null) return;
            if (_gridInteraction.SelectedCoord.HasValue && _gridInteraction.SelectedCoord.Value == coord)
                _gridInteraction.Deselect();
        }

        private void OnDisable()
        {
            BuildingPanelFocus.Closed -= OnBuildingPanelClosed;
            ReleaseUIRaycastCache();
        }

        private void ReleaseUIRaycastCache()
        {
            // 진행 중인 조회는 local 소유권을 유지하고 finally에서 정리한다.
            if (!_uiRaycastInUse) _uiRaycastResults?.Clear();
            _uiRaycastEventData = null;
            _uiRaycastEventSystem = null;
            _uiRaycastResults = null;
        }

        // UGUI PointerEventData.Reset은 used만 비운다. 생성자의 나머지 기본값도 복원한다.
        // selectedObject는 EventSystem 전역 선택 상태이므로 건드리지 않는다.
        private static void ResetUIRaycastEventData(PointerEventData data, Vector2 screenPos)
        {
            data.Reset();
            data.pointerEnter = null;
            data.rawPointerPress = null;
            data.pointerDrag = null;
            data.pointerClick = null;
            data.pointerCurrentRaycast = default;
            data.pointerPressRaycast = default;
            data.hovered.Clear();
            data.eligibleForClick = false;
            data.displayIndex = 0;
            data.pointerId = -1;
            data.position = screenPos;
            data.delta = Vector2.zero;
            data.pressPosition = Vector2.zero;
            // 구형 속성도 별도 backing 상태이므로 새 입력과 같은 0으로 복원한다.
#pragma warning disable CS0618
            data.worldPosition = Vector3.zero;
            data.worldNormal = Vector3.zero;
#pragma warning restore CS0618
            data.clickTime = 0f;
            data.clickCount = 0;
            data.scrollDelta = Vector2.zero;
            data.useDragThreshold = true;
            data.dragging = false;
            data.button = PointerEventData.InputButton.Left;
            data.pressure = data.tangentialPressure = data.altitudeAngle = data.azimuthAngle = data.twist = 0f;
            data.tilt = data.radius = data.radiusVariance = Vector2.zero;
            data.penStatus = default;
            data.fullyExited = data.reentered = false;
        }

        /// <summary>
        /// 스크린 좌표가 UI 요소 위에 있는지 판정.
        /// New Input System에서 IsPointerOverGameObject()가 불안정하므로
        /// EventSystem.RaycastAll을 사용하여 직접 판정.
        /// </summary>
        private bool IsPointerOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null)
            {
                ReleaseUIRaycastCache(); // EventSystem 소멸 시 이전 장면 참조도 해제한다.
                // [개발] Warn + 개발.
                //   축 A: UI 히트 판정을 포기하고 false(=UI 위가 아님)로 계속 진행한다 → 대체 경로 있음 → Warn.
                //   축 B: EventSystem 은 씬에 배치돼야 하는 오브젝트다. 없다면 씬 구성 오류이고
                //         모든 기기에서 똑같이 없다 → 축 B ① 이 "아니오" → 개발(1.3 원칙 3 단서).
                //   ⚠️ 이 메서드는 터치/클릭마다 호출된다. 매 프레임 스팸은 아니지만(입력 시점 한정)
                //      개발 로그라 릴리스에서는 [Conditional] 로 호출 자체가 사라진다(1.7).
                GameLog.Dev.Warn("Input", nameof(InputHandler),
                                 "EventSystem.current 가 null — UI 히트 판정을 건너뛴다");
                return false;
            }

            // 이전 호출별 생성: var eventData = new PointerEventData(EventSystem.current) { position = screenPos };
            // 이전 호출별 생성: var results = new List<RaycastResult>();
            EventSystem eventSystem = EventSystem.current;
            bool temporary = _uiRaycastInUse;
            PointerEventData eventData;
            List<RaycastResult> results;
            if (temporary)
            {
                // Raycast 콜백이 다시 클릭 판정을 요청해도 바깥 입력/결과를 덮지 않는다.
                eventData = new PointerEventData(eventSystem);
                results = new List<RaycastResult>();
            }
            else
            {
                if (!ReferenceEquals(_uiRaycastEventSystem, eventSystem) || _uiRaycastEventData == null)
                {
                    _uiRaycastEventSystem = eventSystem;
                    _uiRaycastEventData = new PointerEventData(eventSystem);
                }
                _uiRaycastResults ??= new List<RaycastResult>();
                eventData = _uiRaycastEventData;
                results = _uiRaycastResults;
                _uiRaycastInUse = true;
            }
            try
            {
                ResetUIRaycastEventData(eventData, screenPos);
                eventSystem.RaycastAll(eventData, results);
                return results.Count > 0;
            }
            finally
            {
                results.Clear();
                // Raycaster가 남긴 장면 참조를 다음 입력까지 붙잡지 않는다.
                eventData.pointerEnter = eventData.rawPointerPress = eventData.pointerDrag = eventData.pointerClick = null;
                eventData.pointerCurrentRaycast = eventData.pointerPressRaycast = default;
                eventData.hovered?.Clear();
                if (!temporary)
                {
                    // lastPress는 private-set이다. 변형된 입력은 재사용하지 않아 새 입력의 의미를 보존한다.
                    if (!ReferenceEquals(eventData.pointerPress, null) || !ReferenceEquals(eventData.lastPress, null)
                        || eventData.hovered == null)
                        _uiRaycastEventData = null;
                    _uiRaycastInUse = false;
                }
            }
        }

        // ====================================================================
        // XZ 평면 레이캐스트
        // ====================================================================

        /// <summary>
        /// 스크린 좌표 → XZ 평면(Y=0) 위의 월드 좌표로 변환.
        /// 카메라 레이를 XZ 평면에 교차시켜 정확한 월드 위치를 얻음.
        /// 기존 ScreenToWorldPoint 방식을 대체 (3D 카메라 대응).
        /// </summary>
        private Vector3 ScreenToXZPlane(Vector2 screenPos)
        {
            Ray ray = _mainCamera.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            if (_xzPlane.Raycast(ray, out float distance))
            {
                return ray.GetPoint(distance);
            }
            // 레이캐스트 실패 시 폴백 (극단적 카메라 각도)
            return Vector3.zero;
        }
    }
}
