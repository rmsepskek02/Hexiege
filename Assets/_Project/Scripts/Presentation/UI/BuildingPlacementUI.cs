// ============================================================================
// BuildingPlacementUI.cs
// 자기 팀 빈 타일을 탭했을 때 건물 선택 팝업을 표시하는 UI 컴포넌트.
//
// 인터랙션 흐름:
//   1. InputHandler가 자기 팀 빈 타일 탭 감지
//   2. BuildingPlacementUI.Show(coord, team) 호출 → 팝업 표시
//   3. 플레이어가 건물 버튼 탭 → PlaceAndClose() → 건물 배치 + 팝업 닫기
//   4. 팝업 바깥(UIManager 공용 막) 터치, CancelButton → Close()
//
// Castle은 게임 시작 시 자동 배치되므로 이 UI에 포함하지 않음.
//
// UI 계층 구조 (전투 씬 실측):
//   [UI] (Canvas — Screen Space Overlay, SortingOrder 0)
//     └─ SafeAreaContainer
//         └─ BuildingPopup (_popup = AnimatedPanel(하단 슬라이드) + 자체 Canvas SortingOrder 200)
//             └─ BuildingPanel
//                 ├─ CancelButton
//                 └─ GridContainer (VerticalLayoutGroup)
//                     └─ Row0 / Row1 / Row2 (각각 HorizontalLayoutGroup, 한 줄에 슬롯 3개)
//                         └─ 슬롯 버튼 9개 고정
//
// 🔴 버튼 수는 종족에 따라 달라지지 않는다 — 항상 9개가 씬에 있고, 종족별 건물 수보다
//    남는 슬롯은 지우지 않고 CanvasGroup.alpha=0 으로 숨긴다. 종족별 건물 수는
//    Human/Spirit = 생산건물 3종 + 비생산건물 3종 + 채굴소 = 7개,
//    Transcendence = 생산건물 3종 + 비생산건물 4종 + 채굴소 = 8개다(직렬화 목록 실측).
//
// ⚠️ 뒤쪽 입력을 막는 전체화면 배경은 이 계층에 없다 — 팝업이 자기 배경을 소유하지 않고,
//    UIManager 가 단일 소유하는 공용 막을 Popup 모드로 잡아 쓴다(막 바깥 탭 → Close).
// ⚠️ 표시/숨김은 래퍼의 SetActive 토글이 아니다 — AnimatedPanel 이 CanvasGroup 으로 제어하므로
//    오브젝트는 항상 active 상태를 유지한다(공통 UI 규칙 5).
//
// Presentation 레이어 — Unity 의존 (MonoBehaviour, UI).
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using UniRx;
using Hexiege.Core;
using Hexiege.Domain;
using Hexiege.Application;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    public class BuildingPlacementUI : MonoBehaviour, IGameUI
    {
        // ====================================================================
        // Inspector에서 설정할 UI 참조
        // ====================================================================

        [Header("UI References")]
        [Tooltip("팝업 래퍼 (AnimatedPanel 부착, Show()/Hide()로 토글)")]
        [SerializeField] private AnimatedPanel _popup;

        [Header("Dynamic Building Buttons")]
[Tooltip("건물 배치 버튼 리스트")]
        [SerializeField] private List<Button> _buildingButtons;

        [Tooltip("버튼 리스트와 1:1 매칭되는 아이콘 Image 컴포넌트")]
        [SerializeField] private List<Image> _buildingButtonIcons;

        [Tooltip("버튼 리스트와 1:1 매칭되는 골드 아이콘 Image 컴포넌트. 버튼 내부 우측 상단에 위치.")]
        [SerializeField] private List<Image> _buildingGoldIcons;

        [Tooltip("버튼 리스트와 1:1 매칭되는 비용 텍스트")]
        [SerializeField] private List<TextMeshProUGUI> _buildingCostTexts;

        [Tooltip("버튼 리스트와 1:1 매칭되는 건물 이름 텍스트 (칸 맨 위). 이름은 BuildingDisplayNames 에서 읽는다.")]
        [SerializeField] private List<TextMeshProUGUI> _buildingNameTexts;

        [Tooltip("취소 버튼")]
        [SerializeField] private Button _cancelButton;

        [System.Serializable]
        public struct BuildingPortraitEntry
        {
            public BuildingType type;
            public Sprite icon;
        }

        [Header("Blue Team — Building Entries")]
        [SerializeField] private List<BuildingPortraitEntry> _blueHumanBuildings;
        [SerializeField] private List<BuildingPortraitEntry> _blueSpiritBuildings;
        [SerializeField] private List<BuildingPortraitEntry> _blueTranscendenceBuildings;

        [Header("Red Team — Building Entries")]
        [SerializeField] private List<BuildingPortraitEntry> _redHumanBuildings;
        [SerializeField] private List<BuildingPortraitEntry> _redSpiritBuildings;
        [SerializeField] private List<BuildingPortraitEntry> _redTranscendenceBuildings;

        [Header("색상 설정")]
        [Tooltip("프로젝트 공용 UI 색상 설정 에셋. Resources/Config/UIColorConfig.asset 을 연결. " +
                 "골드 부족/평상시 비용 텍스트 색상이 이 에셋에서 결정된다.")]
        [SerializeField] private UIColorConfig _colorConfig;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        // 이 타일에 지을 수 없는 건물 칸의 표시색. 칸 테두리는 버튼의 비활성 색이 어둡게 하고,
        // 그림과 글자는 버튼이 바꿔 주지 않으므로 여기서 함께 어둡게 한다.
        private static readonly Color BlockedIconColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        private static readonly Color BlockedTextColor = new Color(0.62f, 0.62f, 0.62f, 1f);

        /// <summary> 건물 배치 UseCase 참조. </summary>
        private BuildingPlacementUseCase _buildingPlacement;

        /// <summary> 자원 UseCase 참조 (골드 차감). </summary>
        private ResourceUseCase _resource;

        /// <summary> 건물 비용 참조. </summary>
        private GameConfig _config;

        /// <summary>
        /// 네트워크 건물 배치 컨트롤러 참조.
        /// 멀티플레이 시 UseCase 직접 호출 대신 ServerRpc를 통해 배치 요청을 서버에 전달.
        /// 싱글플레이 시 null이어도 무방.
        /// </summary>
        private NetworkBuildingController _networkBuildingController;

        /// <summary> 현재 선택된 타일 좌표 (팝업 표시 중). </summary>
        private HexCoord _targetCoord;

        /// <summary> 현재 배치 중인 팀. </summary>
        private TeamId _currentTeam;

        /// <summary> 팝업이 열려있는지 여부. InputHandler에서 확인. </summary>
        public bool IsOpen => _popup != null && _popup.IsVisible;

        /// <summary> 팝업이 닫힌 프레임. 같은 프레임 클릭 통과 방지용. </summary>
        public int ClosedFrame { get; private set; } = -1;

        /// <summary>
        /// 골드 변경 이벤트(OnResourceChanged) 구독 토큰.
        /// 팝업이 열린 동안만 구독을 유지해 비용 텍스트 색상을 실시간으로 재평가하고,
        /// Close() 시 즉시 Dispose하여 불필요한 콜백 호출을 막는다.
        /// </summary>
        private IDisposable _resourceSubscription;

        /// <summary>
        /// 각 건물 버튼에 대응되는 CanvasGroup 캐시 리스트.
        /// _buildingButtons와 1:1로 매칭되며, Initialize()에서 자동으로 채워진다
        /// (Awake()가 아닌 이유는 Initialize()의 주석에 적혀 있다 — 의존성 주입 시점 때문이다).
        ///
        /// 빈 슬롯을 숨길 때 SetActive(false) 대신 CanvasGroup.alpha=0 을 사용하는 이유:
        ///   - HorizontalLayoutGroup은 SetActive(false) 자식을 레이아웃 계산에서 완전히 제외함.
        ///   - 그 결과 9개 슬롯 중 7번만 남으면 Child Force Expand Width=true 설정에 의해
        ///     7번 버튼 하나가 전체 가로폭을 채우는 레이아웃 깨짐이 발생.
        ///   - CanvasGroup은 GameObject가 활성 상태를 유지하므로 RectTransform 크기는 보존되고,
        ///     alpha/interactable/blocksRaycasts만 0으로 만들어 시각적·상호작용적으로 숨김 처리만 함.
        ///
        /// Inspector에는 노출하지 않으며, 버튼에 CanvasGroup이 없으면 Initialize()에서 자동 부착한다.
        /// </summary>
        private List<CanvasGroup> _buttonCanvasGroups;

        private void OnDestroy()
        {
            // 열린 채 파괴돼도 정적 이벤트 구독은 해제한다. 공용 막의 점유는 여기서 건드리지 않는다.
            _resourceSubscription?.Dispose();
            _resourceSubscription = null;
        }

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// GameBootstrapper가 호출하는 초기화 메서드.
        /// UseCase 등 의존성을 주입받고, 버튼별 CanvasGroup 캐시를 함께 구성한다.
        ///
        /// [중요 — 왜 Awake()를 쓰지 않고 Initialize()에서 처리하는가?]
        ///   GameBootstrapper가 UseCase 등 외부 의존성을 주입하는 시점이 Awake() 이후이므로,
        ///   의존성이 필요한 초기화 로직은 GameBootstrapper가 직접 호출하는 Initialize()에 둔다.
        ///   CanvasGroup 캐시 구성도 같은 시점에 함께 처리한다.
        ///
        /// [CanvasGroup 캐시 구성 로직]
        ///   각 건물 버튼 GameObject에 CanvasGroup이 부착되어 있으면 그대로 캐시하고,
        ///   없다면 AddComponent로 자동 부착한다. 그 결과 Inspector에서 별도의 CanvasGroup
        ///   배선 작업을 하지 않아도 빈 슬롯 숨김(alpha=0) 동작이 정상 작동한다.
        ///
        ///   초기 상태는 모두 alpha=0 (숨김)으로 설정해, Show() 호출 전 잔존 표시를 방지한다.
        /// </summary>
        public void Initialize(BuildingPlacementUseCase buildingPlacement,
            ResourceUseCase resource, GameConfig config,
            NetworkBuildingController networkBuildingController = null)
        {
            // ---- 1) 의존성 주입 ----
            _buildingPlacement = buildingPlacement;
            _resource = resource;
            _config = config;
            _networkBuildingController = networkBuildingController;

            // 취소 버튼 클릭 시 팝업을 닫도록 리스너 등록.
            if (_cancelButton != null)
                _cancelButton.onClick.AddListener(Close);

            // ---- 2) 건물 버튼별 CanvasGroup 캐시 구성 ----
            // 버튼 리스트가 비어있으면(에디터에서 미배선) 빈 리스트로 초기화하고 종료.
            // null 체크 후 List 할당으로 NRE 방지.
            if (_buildingButtons == null)
            {
                _buttonCanvasGroups = new List<CanvasGroup>();
                return;
            }

            _buttonCanvasGroups = new List<CanvasGroup>(_buildingButtons.Count);

            for (int i = 0; i < _buildingButtons.Count; i++)
            {
                var button = _buildingButtons[i];
                if (button == null)
                {
                    // 빈 슬롯 자리에는 null을 추가해 인덱스 정합성을 유지.
                    _buttonCanvasGroups.Add(null);
                    continue;
                }

                // 버튼 GameObject에서 CanvasGroup 조회 → 없으면 자동 부착.
                // TryGetComponent는 가비지 할당이 없는 권장 패턴.
                if (!button.TryGetComponent(out CanvasGroup cg))
                {
                    cg = button.gameObject.AddComponent<CanvasGroup>();
                }

                // 초기 상태: 완전히 숨김. Show()에서 필요한 슬롯만 alpha=1로 켠다.
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;

                _buttonCanvasGroups.Add(cg);
            }
        }

        public void Show(HexCoord coord, TeamId team)
        {
            _targetCoord = coord;
            _currentTeam = team;

            // 1. 해당 팀의 현재 종족 조회
            RaceId race = team == TeamId.Blue
                ? GameRaceContext.BlueRace
                : GameRaceContext.RedRace;

            // 2. 종족별 건물 리스트 가져오기
            var list = GetBuildingList(team, race);

            // 3. 버튼 이미지(아이콘) 및 비용 업데이트
            UpdateButtonPortraits(team, race);

            // 4. 버튼 활성화 및 건설 로직 연결
            //
            // 빈 슬롯은 SetActive(false)가 아닌 CanvasGroup으로 숨긴다.
            // (이유: HorizontalLayoutGroup이 SetActive(false) 자식을 레이아웃에서 제외하여
            //  남은 버튼 1개가 전체 가로폭을 채우는 레이아웃 깨짐 발생.
            //  CanvasGroup은 GameObject 활성 상태를 유지하므로 RectTransform 공간은 보존됨.)
            if (_buildingButtons != null)
            {
                for (int i = 0; i < _buildingButtons.Count; i++)
                {
                    // 해당 인덱스의 CanvasGroup 캐시 (Initialize()에서 1:1 매칭으로 구성됨).
                    // 안전을 위해 범위/null 체크 후 사용.
                    CanvasGroup cg = (_buttonCanvasGroups != null && i < _buttonCanvasGroups.Count)
                        ? _buttonCanvasGroups[i]
                        : null;

                    if (i < list.Count)
                    {
                        var entry = list[i];

                        // 슬롯 활성: 시각적으로 보이고 클릭 가능 상태로 전환.
                        if (cg != null)
                        {
                            cg.alpha = 1f;
                            cg.interactable = true;
                            cg.blocksRaycasts = true;
                        }

                        _buildingButtons[i].onClick.RemoveAllListeners();
                        _buildingButtons[i].onClick.AddListener(() => PlaceAndClose(entry.type));

                        // 건설 비용 텍스트 업데이트
                        if (i < _buildingCostTexts.Count && _buildingCostTexts[i] != null)
                        {
                            int cost = BuildingStats.GetGoldCost(entry.type, race);
                            _buildingCostTexts[i].SetText($"{cost}");
                        }

                        // 배치 가능 여부 체크
                        if (_buildingPlacement != null)
                        {
                            _buildingButtons[i].interactable = _buildingPlacement.CanPlaceBuildingType(entry.type, coord, team);
                        }

                        // 건물 이름 표시 + 지을 수 없는 칸은 그림과 이름을 어둡게.
                        // (비용 글자색은 아래 UpdateCostTextColors()가 골드 부족 색과 함께 정한다.)
                        bool placeable = _buildingButtons[i].interactable;
                        if (_buildingNameTexts != null && i < _buildingNameTexts.Count && _buildingNameTexts[i] != null)
                        {
                            _buildingNameTexts[i].text = BuildingDisplayNames.Get(entry.type, race);
                            _buildingNameTexts[i].color = placeable ? Color.white : BlockedTextColor;
                        }
                        if (_buildingButtonIcons != null && i < _buildingButtonIcons.Count && _buildingButtonIcons[i] != null)
                            _buildingButtonIcons[i].color = placeable ? Color.white : BlockedIconColor;
                    }
                    else
                    {
                        // 빈 슬롯: 시각적으로 숨기되 레이아웃 공간은 유지.
                        // GameObject는 SetActive(true) 상태이므로 HorizontalLayoutGroup이
                        // 이 슬롯의 RectTransform 크기를 그대로 계산에 포함시킨다.
                        if (cg != null)
                        {
                            cg.alpha = 0f;
                            cg.interactable = false;
                            cg.blocksRaycasts = false;
                        }
                    }
                }
            }

            _popup?.Show();

            // 지을 땅이 창에 가리지 않게 카메라가 화면을 올리도록 알린다.
            BuildingPanelFocus.Open(_popup, coord);
            // UIManager 공유 BlockingOverlay를 Popup 모드로 표시(터치 시 Close 호출).
            UIManager.Instance?.ShowBlockingOverlay(Close);

            // 팝업이 열리는 순간 현재 보유 골드를 기준으로 비용 텍스트 색상을 즉시 평가.
            // (살 수 없는 건물의 비용은 빨간색, 살 수 있는 건물은 흰색으로 표시)
            UpdateCostTextColors();

            // 팝업이 열려 있는 동안 골드 변동이 발생하면 색상을 실시간으로 재평가하도록 구독.
            // 자기 팀(_currentTeam)에 해당하는 이벤트만 필터링하여 불필요한 갱신을 방지.
            // 이전에 남아있을 수 있는 구독은 안전하게 해제 후 새로 시작.
            _resourceSubscription?.Dispose();
            _resourceSubscription = GameEvents.OnResourceChanged
                .Where(evt => evt.Team == _currentTeam)
                .Subscribe(_ => UpdateCostTextColors());
        }

        /// <summary>
        /// 현재 팀의 보유 골드와 각 건물의 건설 비용을 비교하여 비용 텍스트 색상을 갱신.
        ///
        /// 규칙:
        ///   - 보유 골드 < 비용 → 빨간색 (살 수 없음을 시각적으로 알림)
        ///   - 보유 골드 >= 비용 → 흰색 (정상)
        ///   - 텍스트가 null · 짝이 되는 버튼이 없음 · 🔴 그 버튼의 CanvasGroup 이 숨김 상태
        ///     (alpha 가 0.5 미만 = 종족 건물 수보다 남는 빈 슬롯)이면 건너뜀.
        ///     ⚠️ GameObject 의 활성 여부로는 판정하지 않는다 — 빈 슬롯도 활성 상태로 남아 있어
        ///     그 값은 언제나 참이기 때문이다(아래 본문의 같은 취지 주석 참조).
        ///
        /// 호출 시점:
        ///   1. Show() — 팝업이 열리는 순간 1회
        ///   2. OnResourceChanged 이벤트 — 골드가 변동될 때마다
        /// </summary>
        private void UpdateCostTextColors()
        {
            if (_resource == null || _buildingCostTexts == null) return;

            // 현재 팀의 종족 조회 (Show()에서 _currentTeam이 세팅된 상태)
            RaceId race = _currentTeam == TeamId.Blue
                ? GameRaceContext.BlueRace
                : GameRaceContext.RedRace;

            // 종족별 건물 리스트 조회
            var list = GetBuildingList(_currentTeam, race);

            // 현재 보유 골드 (한 번만 조회 후 재사용)
            int currentGold = _resource.GetGold(_currentTeam);

            for (int i = 0; i < _buildingCostTexts.Count; i++)
            {
                // 텍스트 또는 매칭되는 버튼이 없으면 건너뜀
                if (_buildingCostTexts[i] == null) continue;
                if (_buildingButtons == null || i >= _buildingButtons.Count) continue;
                if (_buildingButtons[i] == null) continue;

                // 빈 슬롯 판별 — 더 이상 GameObject.activeSelf로 판단하지 않는다.
                // (변경 이유: 빈 슬롯도 SetActive(true) 상태이므로 activeSelf는 항상 true.
                //  대신 CanvasGroup.alpha < 0.5 인 슬롯을 "숨겨진 빈 슬롯"으로 간주하여 스킵.)
                if (_buttonCanvasGroups == null
                    || i >= _buttonCanvasGroups.Count
                    || _buttonCanvasGroups[i] == null
                    || _buttonCanvasGroups[i].alpha < 0.5f) continue;

                // 리스트 범위 밖이면 기본(흰색)으로 유지
                if (i >= list.Count)
                {
                    // _colorConfig가 연결되어 있으면 normalTextColor, 미연결 시 Color.white 폴백
                    _buildingCostTexts[i].color = _colorConfig?.normalTextColor ?? Color.white;
                    continue;
                }

                // 이 타일에 지을 수 없는 칸은 골드와 상관없이 회색으로 둔다.
                if (!_buildingButtons[i].interactable)
                {
                    _buildingCostTexts[i].color = BlockedTextColor;
                    continue;
                }

                int cost = BuildingStats.GetGoldCost(list[i].type, race);

                // 보유 골드가 비용보다 적으면 강조 색상(보통 빨강), 충분하면 기본(흰색).
                // _colorConfig 미연결 시에도 동작하도록 ?? 연산자로 합리적 폴백 색 지정.
                bool insufficient = currentGold < cost;
                _buildingCostTexts[i].color = insufficient
                    ? (_colorConfig?.goldInsufficientColor ?? Color.red)
                    : (_colorConfig?.normalTextColor       ?? Color.white);
            }
        }

        private void UpdateButtonPortraits(TeamId team, RaceId race)
        {
            var list = GetBuildingList(team, race);
            if (_buildingButtonIcons != null)
            {
                for (int i = 0; i < _buildingButtonIcons.Count; i++)
                {
                    if (i < list.Count && _buildingButtonIcons[i] != null)
                    {
                        _buildingButtonIcons[i].sprite = list[i].icon;
                    }
                }
            }
        }

        private List<BuildingPortraitEntry> GetBuildingList(TeamId team, RaceId race)
        {
            if (team == TeamId.Blue)
            {
                return race switch
                {
                    RaceId.Spirit        => _blueSpiritBuildings,
                    RaceId.Transcendence => _blueTranscendenceBuildings,
                    _                    => _blueHumanBuildings
                };
            }
            else
            {
                return race switch
                {
                    RaceId.Spirit        => _redSpiritBuildings,
                    RaceId.Transcendence => _redTranscendenceBuildings,
                    _                    => _redHumanBuildings
                };
            }
        }

        /// <summary>
        /// 건물 종류에 맞는 그림을 돌려준다(없으면 null). 방어탑 · 채굴소 창(BuildingActionPanelUI)이
        /// 같은 그림 목록을 따로 들지 않고 이 창의 목록을 빌려 쓴다.
        /// </summary>
        public Sprite GetBuildingIcon(BuildingType type, TeamId team, RaceId race)
        {
            var list = GetBuildingList(team, race);
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].type == type) return list[i].icon;
            }
            return null;
        }

        private void UpdateBuildingStatsText(TeamId team, RaceId race)
        {
            var list = GetBuildingList(team, race);
            if (_buildingCostTexts != null)
            {
                for (int i = 0; i < _buildingCostTexts.Count; i++)
                {
                    if (i < list.Count && _buildingCostTexts[i] != null)
                    {
                        int cost = BuildingStats.GetGoldCost(list[i].type, race);
                        _buildingCostTexts[i].SetText($"{cost}");
                    }
                }
            }
        }

        /// <summary>
        /// 팝업 닫기. 공용 막 바깥 탭 · 취소 버튼 · 건물 배치 후 · 게임 시작/종료 훅 ·
        /// 입력 처리기가 이전 타일의 팝업을 정리할 때 호출된다(코드 검색 기준으로 부르는 자리는 이 경로가 전부다).
        /// 🔴 열려 있었는지 확인하지 않고 항상 공용 막의 점유를 한 번 놓는다 —
        /// 닫힌 상태에서 부르면 다른 화면이 잡은 점유를 깎을 수 있다(입력 처리기는 그래서 열림 여부를 먼저 본다).
        /// </summary>
        public void Close()
        {
            ClosedFrame = Time.frameCount;

            // 골드 변경 이벤트 구독 해제 — 팝업이 닫혀 있는 동안 불필요한 콜백을 막는다.
            _resourceSubscription?.Dispose();
            _resourceSubscription = null;

            // 비용 텍스트 색상을 모두 기본(흰색)으로 초기화.
            // 다음 Show() 호출 시 빨간색이 잔존하지 않은 깨끗한 상태에서 시작하기 위함.
            // _colorConfig 미연결 시 Color.white 폴백으로 안전하게 동작.
            if (_buildingCostTexts != null)
            {
                Color resetColor = _colorConfig?.normalTextColor ?? Color.white;
                for (int i = 0; i < _buildingCostTexts.Count; i++)
                {
                    if (_buildingCostTexts[i] != null)
                        _buildingCostTexts[i].color = resetColor;
                }
            }

            // UIManager 공유 BlockingOverlay 숨김.
            UIManager.Instance?.HideBlockingOverlay();

            _popup?.Hide();
            BuildingPanelFocus.Close(_popup); // 이 땅의 선택 표시(금색 테두리)를 지운다
        }

        // ====================================================================
        // IGameUI 구현
        // ====================================================================

        /// <summary>
        /// 게임 종료 시 호출.
        /// 건물 배치 팝업이 열려있다면 닫아서 게임 종료 화면이 깨끗하게 표시되도록 함.
        /// 팝업이 열려 있었다면 Close() 가 이 팝업이 잡은 UIManager 공용 막의 점유를 놓으므로 막이 남지 않는다.
        /// 🔴 다만 이 훅은 열림 여부를 보지 않고 Close() 를 부르므로, 닫혀 있을 때는 다른 화면의 점유를
        /// 대신 놓게 된다(코드로 확인한 사실이며 아직 고치지 않았다 — 사용자 미승인).
        /// </summary>
        public void OnGameEnded()
        {
            Close();
        }

        /// <summary>
        /// 게임 시작/재시작 시 호출.
        /// 혹시 열려있을 수 있는 팝업을 닫아서 초기 상태 보장.
        /// 재경기(Rematch) 시 이전 게임에서 열린 팝업이 남아있는 것을 방지.
        /// </summary>
        public void OnGameStarted()
        {
            Close();
        }

        // ====================================================================
        // 건물 배치
        // ====================================================================

        /// <summary>
        /// 선택된 건물 타입을 배치하고 팝업 닫기.
        /// 싱글플레이: UseCase 직접 호출 (기존 흐름 유지).
        /// 멀티플레이: NetworkBuildingController.RequestBuild 래퍼를 통해
        ///             서버에 배치 요청을 위임. 골드 차감과 실제 배치는 서버에서 처리.
        /// </summary>
        private void PlaceAndClose(BuildingType type)
        {
            bool isNetworkMode = NetworkContext.IsNetworkActive;

            if (isNetworkMode && _networkBuildingController != null)
            {
                // 멀티플레이: 로컬에서는 골드 확인만 하고, 실제 배치/차감은 서버에 위임
                if (_resource != null && _config != null)
                {
                    int cost = GetBuildingCost(type);
                    if (!_resource.CanAfford(_currentTeam, cost))
                    {
                        // 골드 부족 → 요청 자체를 보내지 않음 (서버에서도 검증하지만 불필요한 RPC 방지)
                        //
                        // 🔴 [실측된 비대칭 — 동작 코드는 고치지 않았다]
                        //    이 멀티 분기는 사용자에게 아무 안내도 띄우지 않고 팝업을 닫는다.
                        //    아래 싱글 분기는 반대로 안내 토스트를 띄우고 팝업을 그대로 열어 둔다.
                        //    즉 멀티에서 골드가 모자란 버튼을 누르면 사용자가 받는 단서는
                        //    「누르기 전에 비용 글자가 빨갰다」 하나뿐이고, 누른 뒤에는 팝업이 닫혀
                        //    그 빨간 글자마저 화면에서 사라진다.
                        //
                        // [개발] Warn + 개발.
                        //   축 A: 요청만 보내지 않고 팝업을 닫으며 게임은 그대로 계속된다 → Warn.
                        //         (원본은 Log(Info) 였지만 "예상 밖이지만 대체 경로로 진행"이 Warn 의 정의다 — 1.2)
                        //   축 B: 개발로 두었다.
                        //         🔴 다만 종전 주석이 적어 둔 근거 — 「화면에 이미 안내가 뜨는 클라이언트
                        //         사전 검증이므로 개발」(로그 규칙 1.3 원칙 2) — 은 위 비대칭 때문에
                        //         이 분기에서 성립하지 않는다. 여기서는 UI 로 알리는 것이 없다.
                        //         🔴 그래서 축 B 값을 다시 정하는 일은 이 자리에서 하지 않고 미결로 남긴다.
                        //         서버가 거부한 경우만 운영이고(클라·서버 상태 불일치 신호),
                        //         그 자리는 NetworkBuildingController 가 이미 운영으로 남긴다.
                        GameLog.Dev.Warn("UI", nameof(BuildingPlacementUI),
                                         "건물 배치 클라이언트 사전 검증 실패 — 골드 부족으로 요청을 보내지 않는다",
                                         $"BuildingType={type}, Team={_currentTeam}");
                        Close();
                        return;
                    }
                }

                // 서버에 배치 요청 전송 — ServerRpc 직접 호출 대신 래퍼 메서드 사용
                _networkBuildingController.RequestBuild(
                    type,
                    _currentTeam,
                    _targetCoord.Q,
                    _targetCoord.R);

                Close();
                return;
            }

            // 싱글플레이: 기존 흐름 그대로 유지 (UseCase 직접 호출)
            if (_resource != null && _config != null)
            {
                int cost = GetBuildingCost(type);
                if (!_resource.CanAfford(_currentTeam, cost))
                {
                    // 골드 부족 시 사용자에게 토스트 메시지로 피드백.
                    // 팝업은 그대로 유지하여, 빨간색으로 표시된 비용 텍스트와 함께
                    // 사용자가 어떤 건물이 부족한지 즉시 인지할 수 있게 한다.
                    ToastUI.Show(ToastKey.GoldInsufficient);
                    return; // 골드 부족 → 배치하지 않음 (팝업 유지)
                }
                _resource.SpendGold(_currentTeam, cost);
            }

            // 싱글플레이: 현재 팀의 종족을 GameRaceContext에서 조회하여 건물 HP 결정에 사용
            RaceId singleRace = _currentTeam == TeamId.Blue
                ? GameRaceContext.BlueRace
                : GameRaceContext.RedRace;
            _buildingPlacement?.PlaceBuilding(type, _currentTeam, _targetCoord, singleRace);
            Close();
        }

        /// <summary>
        /// 건물 타입 + 현재 팀 종족 기준 건설 비용을 반환.
        ///
        /// 조회 흐름:
        ///   1. _currentTeam(TeamId.Blue/Red) → GameRaceContext에서 종족 조회
        ///   2. BuildingStats.GetGoldCost(type, race) 호출 → Dictionary에서 값 반환
        ///
        /// Castle은 자동 배치이므로 BuildingStatsConfig에 0으로 설정되어 있어야 함.
        /// </summary>
        private int GetBuildingCost(BuildingType type)
        {
            // 팝업이 열려있는 팀의 종족을 조회 (Show()에서 _currentTeam이 세팅됨)
            RaceId race = _currentTeam == TeamId.Blue
                ? GameRaceContext.BlueRace
                : GameRaceContext.RedRace;

            return BuildingStats.GetGoldCost(type, race);
        }
    }
}
