// ============================================================================
// GameBootstrapper.cs (메인 파일)
// 씬 진입점. 게임 시작 시 모든 시스템을 초기화하고 연결(와이어링)하는 컴포넌트.
//
// 부착 위치: [Managers]/GameBootstrapper
//
// 역할:
//   1. GameConfig에서 설정 읽기 → HexMetrics에 타일 크기 적용
//   2. HexGrid(Domain) 생성 (7×17, 모바일 9:16 기준)
//   3. UseCase 인스턴스 생성 (GridInteraction, UnitMovement, UnitSpawn)
//   4. HexGridRenderer에 그리드 데이터 전달 → 타일 렌더링
//   5. CameraController에 맵 경계 설정 + 초기 위치
//   6. InputHandler에 UseCase 의존성 주입
//
// "와이어링"이란?
//   각 컴포넌트가 서로 필요한 참조를 연결하는 과정.
//   Clean Architecture에서는 최상위 진입점 하나에서 모든 의존성을 주입.
//   각 레이어는 자신이 필요한 것을 "받기만" 하고 직접 생성하지 않음.
//
// 실행 순서 보장:
//   Awake()가 아닌 Start()에서 초기화. 다른 컴포넌트의 Awake()가 먼저 실행된 후.
//
// Bootstrap 레이어 — 모든 레이어에 의존 (유일하게 전체를 아는 곳).
//
// ── partial class 분할 안내 ─────────────────────────────────────────
// 본 클래스는 1300줄 규모로 커져 가독성을 위해 4개의 partial 파일로 분리되어 있다.
//   - GameBootstrapper.cs        : 본 파일. [SerializeField] 필드 / 런타임 필드 /
//                                   Unity 생명주기(Start, Update) / Getter / 내부 헬퍼
//   - GameBootstrapper.Setup.cs  : 초기화 헬퍼(스탯 주입, UseCase 생성, 카메라 설정,
//                                   입력 연결, 건물/생산 시스템 초기화)
//   - GameBootstrapper.Map.cs    : 맵 로드/전환(LoadMap, ClearAll, Castle/GoldMine 배치)
//   - GameBootstrapper.Network.cs: 네트워크 게임 진입(StartNetworkGame),
//                                   eager 경로 재계산 트리거
//
// 규칙(반드시 지켜야 함):
//   * [SerializeField] 필드는 본 파일에만 추가한다 — Inspector 항목 위치 추적을 위해.
//   * Unity 생명주기 메서드(Start/Update/OnDestroy 등)는 본 파일에만 둔다 — 중복 정의 방지.
//   * partial 파일들은 private 헬퍼만 담는다.
// ============================================================================

using UnityEngine;
using UniRx;
using Hexiege.Domain;
using Hexiege.Core;
using Hexiege.Application;
using Hexiege.Application.Services;
using Hexiege.Infrastructure;
using Hexiege.Presentation;

namespace Hexiege.Bootstrap
{
    // IGameServices를 구현하여 GameServicesLocator에 등록한다.
    // Infrastructure/Network 파일들이 Bootstrap에 직접 의존하는 대신
    // GameServicesLocator.Current(IGameServices)를 통해 접근하도록 한다.
    public partial class GameBootstrapper : MonoBehaviour, IGameServices, IReadOnlyMapPreparationEvidence
    {
        // ====================================================================
        // Inspector에서 설정할 참조
        // ====================================================================

        [Header("Config")]
        [Tooltip("전역 설정 ScriptableObject")]
        [SerializeField] private GameConfig _config;

        [Tooltip("유닛 전투/생산 수치 ScriptableObject. UnitStats / UnitProductionStats의 소스.")]
        [SerializeField] private UnitStatsConfig _unitStatsConfig;

        [Tooltip("건물 HP/골드비용/공격력 ScriptableObject. BuildingStats의 소스.")]
        [SerializeField] private BuildingStatsConfig _buildingStatsConfig;

        [Tooltip("특수 공격(도끼병 휩쓸기 등) 튜닝값 ScriptableObject. 미연결 시 코드 기본값(1.0/120) 사용.")]
        [SerializeField] private SpecialAttackConfig _specialAttackConfig;

        [Tooltip("[2026-10-20 서버 권위 투사체] 투사체 속도·대상 반경 ScriptableObject(서버 판정 전용). "
            + "비워 두면 Resources/Config/ProjectileConfig.asset을 자동으로 찾고, 그것도 없으면 코드 기본값을 쓴다.")]
        [SerializeField] private ProjectileConfig _projectileConfig;

        [Tooltip("스킬 건물 종족별 로드아웃(슬롯 1~5) ScriptableObject. 미연결 시 스킬 발동/패널이 비활성(빈 로드아웃).")]
        [SerializeField] private SkillLoadoutConfig _skillLoadoutConfig;

        [Header("Scene References")]
        [Tooltip("[World]/HexGrid 오브젝트의 HexGridRenderer")]
        [SerializeField] private HexGridRenderer _gridRenderer;

        [Tooltip("Main Camera의 CameraController")]
        [SerializeField] private CameraController _cameraController;

        [Tooltip("[Input]/InputHandler")]
        [SerializeField] private InputHandler _inputHandler;

        [Tooltip("UnitFactory 컴포넌트")]
        [SerializeField] private UnitFactory _unitFactory;

        [Tooltip("BuildingFactory 컴포넌트")]
        [SerializeField] private BuildingFactory _buildingFactory;

        [Tooltip("건물 선택 팝업 UI")]
        [SerializeField] private BuildingPlacementUI _buildingUI;

        [Tooltip("생산 패널 UI")]
        [SerializeField] private ProductionPanelUI _productionUI;

        [Tooltip("비생산 건물 공용 액션 패널 UI (MiningPost / Tower / 특수건물 클릭 시 표시).")]
        [SerializeField] private BuildingActionPanelUI _buildingActionPanelUI;

        [Tooltip("연구소(Research) 강화 패널 UI (연구소 클릭 시 표시). 프리팹/씬 배선은 사용자 Unity 작업.")]
        [SerializeField] private ResearchPanelUI _researchPanelUI;

        [Tooltip("스킬 건물(FlightFacility/MagicBuilding) 전용 스킬 패널 UI. 프리팹/씬 배선은 사용자 Unity 작업.")]
        [SerializeField] private BuildingSkillPanelUI _buildingSkillPanelUI;

        [Tooltip("스킬 지점 조준 컨트롤러(press→드래그→엣지스크롤→release). 프리팹/씬 배선은 사용자 Unity 작업.")]
        [SerializeField] private SkillAimController _skillAimController;

        [Tooltip("MistShrine(HealShrine) 전용 물안개 힐 패널 UI. 프리팹/씬 배선은 에디터 셋업 스크립트가 처리.")]
        [SerializeField] private MistShrinePanelUI _mistShrinePanelUI;

        [Tooltip("생산 티커")]
        [SerializeField] private ProductionTicker _productionTicker;

        [Tooltip("메인 카메라")]
        [SerializeField] private Camera _mainCamera;

        [Tooltip("게임 종료 UI")]
        [SerializeField] private GameEndUI _gameEndUI;

        [Tooltip("골드/인구 HUD")]
        [SerializeField] private GameHudUI _gameHudUI;

        [Header("Network")]
        [Tooltip("네트워크 게임 시작 흐름 총괄 컴포넌트 (씬에 NetworkGameFlow NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkGameFlow _networkGameFlow;

        [Tooltip("네트워크 건물 배치 컨트롤러 (씬에 NetworkBuildingController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkBuildingController _networkBuildingController;

        [Tooltip("네트워크 연구소 강화 컨트롤러 (씬에 NetworkUpgradeController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkUpgradeController _networkUpgradeController;

        [Tooltip("네트워크 스킬 발동 컨트롤러 (씬에 NetworkSkillController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkSkillController _networkSkillController;

        [Tooltip("네트워크 MistShrine 물안개 힐 컨트롤러 (씬에 NetworkMistShrineController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkMistShrineController _networkMistShrineController;

        [Tooltip("네트워크 유닛 생산 컨트롤러 (씬에 NetworkProductionController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkProductionController _networkProductionController;

        [Tooltip("네트워크 유닛 이동 컨트롤러 (씬에 NetworkUnitMovementController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkUnitMovementController _networkUnitMovement;

        [Tooltip("네트워크 전투 컨트롤러 (씬에 NetworkCombatController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkCombatController _networkCombat;

        [Tooltip("네트워크 HP 동기화 컨트롤러 (씬에 NetworkHealthSync NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkHealthSync _networkHealthSync;

        [Tooltip("네트워크 승패 판정 동기화 컨트롤러 (씬에 NetworkGameEndController NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.NetworkGameEndController _networkGameEnd;

        [Tooltip("재접속 대기 + 강제 승리 판정 컨트롤러 (씬에 ReconnectionHandler NetworkObject 배치 후 연결)")]
        [SerializeField] private Hexiege.Infrastructure.ReconnectionHandler _reconnectionHandler;

        [Header("Floating HP Text")]
        [Tooltip("피격 시 남은 HP를 머리 위에 표시하는 스포너 컴포넌트")]
        [SerializeField] private FloatingHpTextSpawner _floatingHpTextSpawner;

        [Tooltip("FloatingHpText 프리팹. TextMeshProUGUI + CanvasGroup 포함.")]
        [SerializeField] private FloatingHpText _floatingHpTextPrefab;

        [Tooltip("부유 텍스트 오브젝트들의 부모 컨테이너 (씬의 FloatingTexts 빈 GameObject)")]
        [SerializeField] private Transform _floatingTextContainer;

        [Header("Effect Manager")]
        [Tooltip("VFX/SFX를 통합 관리하는 이펙트 매니저. 씬에 배치된 EffectManager 오브젝트 연결.")]
        [SerializeField] private EffectManager _effectManager;

        [Tooltip("유닛 타입별 공격/사망 이펙트 설정 ScriptableObject")]
        [SerializeField] private UnitEffectConfig _unitEffectConfig;

        [Tooltip("건물 타입별 파괴/업그레이드 이펙트 설정 ScriptableObject")]
        [SerializeField] private BuildingEffectConfig _buildingEffectConfig;

        [Tooltip("UI 이펙트 설정 ScriptableObject")]
        [SerializeField] private UiEffectConfig _uiEffectConfig;

        [Header("UI Manager")]
        [Tooltip("게임 UI 생명주기 매니저. 게임 시작/종료 시 등록된 모든 UI에 콜백 호출.")]
        [SerializeField] private GameUIManager _uiManager;

        [Header("인게임 설정 메뉴")]
        [Tooltip("인게임 설정 메뉴 팝업 (사운드/포기 버튼).")]
        [SerializeField] private InGameSettingsUI _inGameSettingsUI;

        // ====================================================================
        // UseCase 인스턴스 (런타임 생성)
        // ====================================================================

        private HexGrid _grid;

        // ────────────────────────────────────────────────────────────────────
        // 무작위 맵 2단계 H — 이번 판의 맵 준비/투영 결과.
        //
        //   🔴 준비 결과를 보관하는 이유는 "재현" 때문이다.
        //      root seed 는 경기마다 새로 뽑히므로(GameBootstrapper.Map.cs CreateRootSeed),
        //      여기에 붙들어 두지 않으면 문제가 생긴 맵을 다시 만들어 볼 방법이 없다.
        //      규칙 12 가 요구하는 로그 항목(맵 유형·시도 횟수·해시 등)도 전부 이 안에 있고,
        //      K 단계가 이 값을 꺼내 운영 로그로 내보낸다.
        //
        //   투영 결과는 성·시작 광산의 좌표를 담고 있어 PlaceCastles / PlaceGoldMines 가 읽는다.
        //   둘 다 LoadMap 이 매 판 새로 채운다(실패하면 null 이 아니라 IsSucceeded=false 로 들어온다).
        // ────────────────────────────────────────────────────────────────────
        private MapPreparationResult _mapPreparation;
        private MapProjectionResult _mapProjection;

        // ────────────────────────────────────────────────────────────────────
        // [주석 비활성화] 멀티플레이 임시 고정 root seed (무작위 맵 3단계 I)
        //
        // 🔴 왜 비활성화하는가:
        //    3단계에서 멀티의 맵은 Host 가 **로비에서** 확정해 Client 에게 통째로 보낸다
        //    (Infrastructure/Network/NetworkMapTransfer.cs). 그래서 "양쪽이 각자 같은 고정
        //    seed 로 같은 맵을 만든다"는 임시 방편이 더 이상 필요하지 않고, 실제로 멀티에서는
        //    이 상수를 읽던 분기(GameBootstrapper.Map.cs 의 CreateRootSeed)가 **호출조차
        //    되지 않는다.** 남겨 두면 다음 사람이 "멀티는 고정 seed 구나" 라고 사실과 다르게
        //    읽게 되므로 비활성화한다.
        //
        // 🔴 왜 지우지 않는가:
        //    3단계 I 는 멀티 경로 전체를 한 커밋으로 갈아끼우는 작업이라, 문제가 생기면
        //    임시 고정 seed 로 되돌릴 수 있어야 한다. **이 블록과 CreateRootSeed 안의
        //    두 줄의 주석을 푸는 것**이 되돌리기의 전부가 되도록 원문 그대로 남겨 둔다.
        //    (아래 XML 주석까지 통째로 주석 처리한 이유: 선언을 지운 채 /// 주석만 남기면
        //     "설명이 붙을 대상이 없다"는 컴파일 경고 CS1587 이 난다.)
        // ────────────────────────────────────────────────────────────────────
        //
        // /// <summary>
        // /// 멀티플레이에서 임시로 쓰는 고정 root seed.
        // ///
        // /// 🔴 Host 가 정한 seed 를 클라이언트에 보내는 일은 무작위 맵 3단계 범위다.
        // ///    그전까지 양쪽이 각자 seed 를 뽑으면 서로 다른 맵을 보게 되므로,
        // ///    같은 seed 를 쓰기로 해서 "같은 seed 면 같은 맵"(규칙 12)에 기대어
        // ///    전송 없이 맵을 일치시킨다. 즉 멀티는 당분간 매 판 같은 맵이다.
        // ///    3단계에서 Host 권위 seed 가 들어오면 이 상수는 사라진다
        // ///    (분기 위치: GameBootstrapper.Map.cs 의 IsNetworkMode() 분기).
        // ///
        // /// 🔴 왜 하필 11 인가 — 숫자 자체에는 아무 의미가 없다. 이 값이 만들어 내는 "맵"이
        // ///    테스트에 쓸모 있어서 고른 것이다. 실제로 생성해 확인한 결과는 이렇다.
        // ///      seed=11 → 유형 ThreeLane / 빗금 105칸 / 막힘 28칸 / 중립 광산 5개
        // ///                (그중 1개는 빗금 타일 위에 놓인다)
        // ///    화면의 절반 가까이가 빗금이고 구멍(막힘)도 뚜렷해서, 2단계 I·J 가 만든
        // ///    "빗금 렌더링"과 "빗금 위 건설 판정"을 멀티 실기에서 눈으로 확인할 수 있다.
        // ///    빗금 타일 위 광산이 1개 있어 "빗금이라도 채굴소는 예외로 허용"(규칙 9)까지
        // ///    같은 판에서 함께 확인된다.
        // ///    종전 값 1 은 완전개방형(FullyOpen)이라 빗금이 0칸이었고, 그래서 위 세 가지를
        // ///    멀티에서 확인할 방법이 아예 없었다. 그것이 값을 바꾼 유일한 이유다.
        // ///
        // /// ⚠️ 이 숫자는 "좋은 seed" 가 아니라 "테스트용으로 고른 seed" 다.
        // ///    밸런스가 검증됐다거나 대표적인 맵이라는 뜻이 전혀 아니므로,
        // ///    나중에 보는 사람은 11 에 특별한 의미가 있다고 오해하지 말 것.
        // ///
        // /// ⚠️ 이 값을 바꾸면 멀티에서 나오는 맵이 통째로 바뀐다.
        // ///    "같은 seed = 같은 맵" 이므로 seed 를 바꾸는 것은 곧 맵을 교체하는 것이다.
        // /// </summary>
        // private const ulong NetworkInterimRootSeed = 11UL;

        private GridInteractionUseCase _gridInteraction;
        private UnitMovementUseCase _unitMovement;
        private UnitSpawnUseCase _unitSpawn;
        private UnitCombatUseCase _unitCombat;
        private TowerCombatUseCase _towerCombat;
        private UnitUpgradeUseCase _unitUpgrade;
        private SkillActivationUseCase _skillActivation;
        private StatusEffectSystem _statusEffectSystem;
        // [EMP — 2026-11-04 EMP Task 커밋 1] 건물 상태 서비스(방어탑 무력화 저장소, 서버 권위). 맵마다 Setup에서 새로 만든다.
        //   ⚠️ IGameServices에 getter를 추가하지 않는다(Editor fixture 대역 구현 보호). 멀티 서버 틱은
        //   TowerCombatUseCase.BuildingStatusSystem으로 같은 인스턴스에 닿는다.
        private BuildingStatusEffectSystem _buildingStatusEffectSystem;
        // [2026-11-11 지속 상태 구역 Task] 구역 서비스(서리 감옥 · 수액 늪 저장소, 서버 권위). 맵마다 Setup에서 새로 만든다.
        //   ⚠️ IGameServices에 getter를 추가하지 않는다(Editor fixture 대역 구현 보호). 멀티 서버 틱은
        //   SkillActivationUseCase.TickZones로 같은 인스턴스에 닿는다.
        private SkillZoneSystem _skillZoneSystem;
        // [2026-11-23 연막탄 Task 단계 S-1] 연막 회피 판정 서비스(경기 seed + 연막 확률 조회, 서버 권위). 맵마다 Setup에서 새로 만든다.
        //   ⚠️ IGameServices에 getter를 추가하지 않는다(Editor fixture 대역 구현 보호) — 전투 UseCase에 설정자로 준다.
        private SkillEvasionSystem _skillEvasionSystem;
        // [2026-11-16 지원 스킬 새 상태 Task 단계 A — A-1] 지원 스킬 효과 서비스(대지의 갑주 받는 피해 · 전술 지령 생산 속도, 서버 권위).
        //   맵마다 Setup에서 새로 만든다. ⚠️ IGameServices에 getter를 추가하지 않는다(Editor fixture 대역 구현 보호) —
        //   멀티 서버 틱은 SkillActivationUseCase.TickSupportEffects로 같은 인스턴스에 닿는다.
        private SupportSkillEffectSystem _supportSkillEffects;
        // [MistShrine] 물안개 힐(시전·물안개 수명·회복·쿨다운·자동 모드). 서버 권위 UseCase.
        private MistShrineUseCase _mistShrine;

        private BuildingPlacementUseCase _buildingPlacement;
        private ResourceUseCase _resource;
        private PopulationUseCase _population;
        private UnitProductionUseCase _unitProduction;
        private GameEndUseCase _gameEnd;
        private IEntityPositionProvider _positionProvider;
        private IPresentationPoseProvider _presentationPoseProvider;

        // [피격 표현 큐] 피격 연출(HP 텍스트·VFX·타격 반응)을 공격자의 로컬 타격 프레임에 맞춰 방출.
        // 씬 수동 배치 없이 LoadMap()에서 이 GameObject에 AddComponent 후 Initialize한다.
        // 맵 재로드 시 중복 부착을 막기 위해 참조를 캐시하여 재사용한다. (Phase 2 — 축 3)
        private HitPresentationQueue _hitPresentationQueue;
        private UnitAttackResultPresentationShadow _unitAttackResultPresentationShadow;

        // [AI 시스템] 싱글플레이 AI 컨트롤러(Red 팀). InitializeAI()에서 생성, 매 프레임 Update()에서 Tick.
        // 싱글플레이 + AIConfig.enableAI=true일 때만 생성된다. 멀티플레이에서는 항상 null.
        private AIOpponentController _aiController;

        // [밸런싱] 자동 대전 하네스 모드에서만 생성되는 Blue 팀 AI 컨트롤러.
        // 일반 싱글/멀티에서는 항상 null이라 기존 동작에 영향이 없다.
        private AIOpponentController _blueAiController;

        // [밸런싱] 양쪽 AI를 매 프레임 번갈아 먼저 Tick 하기 위한 토글.
        // 한쪽이 항상 먼저 행동하는 선공 편향을 줄인다(하네스 모드 전용).
        private bool _aiTickBlueFirst;

        // ────────────────────────────────────────────────────────────────────
        // 패스파인딩 인프라 (2026-04-25 플로우 필드 도입)
        //   _flowFieldService: 목적지별 BFS 결과를 캐싱·관리.
        //                       UnitMovementUseCase 생성 시 주입.
        // ────────────────────────────────────────────────────────────────────
        private FlowFieldService _flowFieldService;

        // TileOwnershipService — 매 프레임 모든 유닛의 물리 위치를 확인하여 타일 소유권을 갱신.
        // 유닛 이동 방식(Phase 0 타일 Lerp / Phase 1 월드 좌표 추적 / Phase 2 스냅)과 무관하게
        // "현재 보이는 위치" 기준으로 점령이 반영되도록 한다.
        // 서버(또는 싱글플레이)에서만 Tick을 호출 — 클라이언트는 별도 동기화 경로로 점령 결과 수신.
        private TileOwnershipService _tileOwnership;

        // ────────────────────────────────────────────────────────────────────
        // 혼잡도 기반 분산 시스템 (v2) — 핵심 인스턴스.
        //
        //   _congestionMap          — 타일별 혼잡도 누적/감쇠 데이터.
        //   _congestionPathfinder   — 혼잡도 가중 A* 탐색기.
        //   _congestionSubs         — OnUnitEnteredTile 구독 해제용. ClearAll에서 정리.
        //
        // 튜닝 값(DecayInterval / CongestionWeight)은 별도 ScriptableObject 대신
        // GameConfig(_config)에 통합되어 있다. ProductionTicker가 _config를 통해 직접 읽는다.
        //
        // 생성/소유 정책:
        //   _congestionMap / _congestionPathfinder는 매 LoadMap()마다 새로 만들어 이전 게임의 잔여 혼잡도가
        //   다음 게임으로 새지 않도록 보장한다.
        // ────────────────────────────────────────────────────────────────────
        private CongestionMap _congestionMap;
        private CongestionAwarePathfinder _congestionPathfinder;
        private System.IDisposable _congestionSub;

        // [Phase 4] 연구소 파괴 시 진행 중 연구 취소·환불 구독(서버/싱글 전용). ClearAll에서 정리.
        private System.IDisposable _labDestroyedSub;

        // [MistShrine] 신전 파괴 시 물안개·자동 모드·쿨다운 정리 구독(서버/싱글 전용). ClearAll에서 정리.
        private System.IDisposable _mistShrineDestroyedSub;

        // [EMP — 2026-11-04 EMP Task 커밋 1] 방어탑 파괴 · 철거 시 그 탑의 무력화 기록을 지우는 구독. ClearAll에서 정리.
        private System.IDisposable _towerDisableDestroyedSub;

        // [2026-11-11 지속 상태 구역 Task] 유닛 사망 시 구역 구성원에서 바로 빼는 구독. ClearAll에서 정리.
        private System.IDisposable _skillZoneUnitDiedSub;

        // [2026-11-16 A-1] 유닛 사망 시 지원 스킬 효과(받는 피해 배율)를 바로 지우는 구독. ClearAll에서 정리.
        private System.IDisposable _supportEffectUnitDiedSub;
        // [2026-11-16 A-3] 순수 클라이언트: 스킬 발동 알림 → 생산 진행 막대 거울 기록 구독. ClearAll에서 정리.
        private System.IDisposable _productionMirrorActivationSub;
        // [2026-11-16 단계 C — C-1] 건물 파괴 · 업그레이드 시 지원 스킬 효과(건물 쉴드)를 바로 지우는 구독 2개. ClearAll에서 정리.
        private System.IDisposable _supportEffectBuildingDiedSub;
        private System.IDisposable _supportEffectBuildingUpgradedSub;

        /// <summary>
        /// StartNetworkGame() 중복 호출 방지 플래그.
        /// NetworkGameFlow가 재스폰될 경우 LoadMap이 재실행되는 것을 막음.
        /// </summary>
        private bool _networkGameStarted = false;

        // ────────────────────────────────────────────────────────────────────
        // 로그 시스템 (GameLog) — 배선은 이 클래스가 담당하지 않는다
        //
        //   sink 인스턴스 · 파일 세션 · 전역 예외 훅은 전부
        //   Infrastructure/Debug/LogSessionOwner 가 static 으로 소유한다.
        //
        //   왜 여기서 뺐는가:
        //     이 컴포넌트는 Game.unity 씬에만 붙어 있어서, 여기서 로그를 켜면
        //     Login/Lobby 씬의 로그가 파일에 한 글자도 남지 않았다.
        //     또한 sink 를 인스턴스 필드로 들고 있으면 씬이 바뀔 때 인스턴스가 새로 생겨
        //     "이미 열었는가?" 판단이 씬 경계를 건너가지 못하고, 앞 세션의 파일을
        //     뒤 인스턴스가 닫아 버리는 사고가 난다(자세한 설명은 LogSessionOwner.cs 상단).
        //
        //   이 클래스가 하는 일은 Awake 에서 LogSessionOwner.EnsureInitialized() 를
        //   한 번 부르는 것뿐이다. 이미 켜져 있으면 아무 일도 일어나지 않는다(멱등).
        // ────────────────────────────────────────────────────────────────────

        // ────────────────────────────────────────────────────────────────────
        // 새 규칙 4 — 건물 변경 시 즉시 모든 유닛 경로 재계산(eager).
        //
        //   FlowFieldService가 OnBuildingPlaced / OnBuildingDied 에서 InvalidateAll로
        //   캐시를 비워주지만, 이건 lazy 동작 — 다음 RequestMove 시점에 재계산된다.
        //   새 규칙은 "변경 시점에 모든 살아있는 유닛이 즉시 새 경로로 갱신"을 요구한다.
        //
        //   Application 레이어(UnitMovementUseCase)는 Presentation(UnitView)에 직접 접근할 수
        //   없으므로, composition root(여기 GameBootstrapper)가 이 트리거를 담당한다.
        //
        //   구독은 LoadMap()에서 1회 시작하고 ClearAll()/Dispose 시점에 정리한다.
        // ────────────────────────────────────────────────────────────────────
        private CompositeDisposable _eagerRepathSubscriptions;

        // ────────────────────────────────────────────────────────────────────
        // 화면 켜 두기 — Game 씬에 있는 동안 폰 화면이 저절로 꺼지지 않게 한다
        //
        //   왜 필요한가:
        //     폰은 한동안 만지지 않으면 설정에 따라 화면을 끈다. 경기 중에 화면이 꺼지면
        //     게임이 멈추고, 상대에게는 나간 것으로 보여 그대로 진다.
        //
        //   왜 "마지막으로 켠 주인"을 기억하는가:
        //     재경기는 Game 씬을 다시 불러오므로 이전 GameBootstrapper 가 사라지고 새것이 생긴다.
        //     새것이 화면을 켜 둔 뒤에 이전 것의 OnDestroy 가 늦게 불리면, 이전 것이
        //     새 경기의 설정까지 풀어 버릴 수 있다. 그래서 자기가 주인일 때만 되돌린다.
        //     static 은 인스턴스마다 따로 있지 않고 모두가 함께 쓰는 변수라 이 비교를 할 수 있다.
        //
        //   에디터에서 도메인 리로드(플레이할 때 static 을 비우는 기능)를 꺼도 안전하다:
        //     Awake 가 남아 있던 값을 보지 않고 항상 자기 자신으로 덮어쓰기 때문이다.
        // ────────────────────────────────────────────────────────────────────
        private static GameBootstrapper _screenAwakeOwner;

        // ====================================================================
        // Getter 메서드 — 외부 NetworkBehaviour 등에서 UseCase / 상태 접근용
        // ====================================================================

        /// <summary>
        /// 현재 로드된 HexGrid 반환.
        /// NetworkTileSync에서 클라이언트 측 타일 도메인 상태 동기화에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public HexGrid GetGrid() => _grid;

        /// <summary>
        /// 현재 ResourceUseCase 반환.
        /// NetworkResourceSync에서 클라이언트 측 골드 UI 갱신에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public ResourceUseCase GetResource() => _resource;

        /// <summary>
        /// 현재 BuildingPlacementUseCase 반환.
        /// NetworkBuildingController에서 서버 측 건물 배치 실행 및
        /// 클라이언트 측 건물 재생성에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public BuildingPlacementUseCase GetBuildingPlacement() => _buildingPlacement;

        /// <summary>
        /// GameConfig 반환.
        /// NetworkBuildingController에서 서버 측 건물 비용 검증에 사용.
        /// </summary>
        public GameConfig GetConfig() => _config;

        /// <summary>
        /// 현재 UnitProductionUseCase 반환.
        /// NetworkProductionController에서 서버 측 생산 큐 등록에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public UnitProductionUseCase GetUnitProduction() => _unitProduction;

        /// <summary>
        /// 현재 UnitSpawnUseCase 반환.
        /// NetworkProductionController에서 클라이언트 측 유닛 재생성에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public UnitSpawnUseCase GetUnitSpawn() => _unitSpawn;

        /// <summary>
        /// 현재 PopulationUseCase 반환.
        /// NetworkProductionController에서 서버 측 인구 검증에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public PopulationUseCase GetPopulation() => _population;

        /// <summary>
        /// 현재 UnitMovementUseCase 반환.
        /// NetworkUnitMovementController에서 서버 측 경로 계산 및
        /// 클라이언트 예측 이동에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public UnitMovementUseCase GetMovement() => _unitMovement;

        /// <summary>
        /// 현재 UnitCombatUseCase 반환.
        /// NetworkCombatController에서 서버 측 전투 처리에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public UnitCombatUseCase GetCombatUseCase() => _unitCombat;

        /// <summary>
        /// 현재 TowerCombatUseCase 반환.
        /// NetworkCombatController에서 서버 측 방어 타워 공격 처리에 사용.
        /// 맵 로드 전이면 null 반환.
        /// </summary>
        public TowerCombatUseCase GetTowerCombat() => _towerCombat;

        /// <summary>
        /// 현재 UnitUpgradeUseCase 반환(연구소 강화 팀별 상태).
        /// NetworkUpgradeController에서 서버 측 연구 요청/타이머/브로드캐스트에 사용.
        /// 맵 로드 전이면 null.
        /// </summary>
        public UnitUpgradeUseCase GetUpgradeUseCase() => _unitUpgrade;

        /// <summary>
        /// 현재 SkillActivationUseCase 반환(스킬 발동/글로벌 쿨다운).
        /// NetworkSkillController에서 서버 측 스킬 발동 재검증/실행/쿨다운 브로드캐스트에 사용.
        /// 맵 로드 전이면 null.
        /// </summary>
        public SkillActivationUseCase GetSkillActivationUseCase() => _skillActivation;

        /// <summary>
        /// 현재 StatusEffectSystem 반환(타입 C 스킬 상태효과).
        /// 서버(NetworkCombatController)가 상태 틱 구동에, NetworkSkillController가 멀티 클라 재현에 사용.
        /// 맵 로드 전이면 null.
        /// </summary>
        public StatusEffectSystem GetStatusEffectSystem() => _statusEffectSystem;

        /// <summary>
        /// 현재 MistShrineUseCase 반환(물안개 힐 시전·쿨다운·자동 모드).
        /// NetworkMistShrineController에서 서버 측 시전 재검증·자동 토글·브로드캐스트에 사용.
        /// 맵 로드 전이면 null.
        /// </summary>
        public MistShrineUseCase GetMistShrineUseCase() => _mistShrine;

        /// <summary>
        /// UnitFactory를 IUnitFactory 인터페이스로 반환.
        /// IGameServices 계약 상 IUnitFactory를 반환하므로,
        /// Infrastructure(UnitFactory)에 Application이 직접 의존하지 않는다.
        /// </summary>
        public IUnitFactory GetUnitFactory() => _unitFactory;

        /// <summary>
        /// GameEndUI 반환.
        /// NetworkGameEndController에서 멀티플레이 결과 표시 및 재시작 동작 교체에 사용.
        /// </summary>
        public GameEndUI GetGameEndUI() => _gameEndUI;

        /// <summary>
        /// FlowFieldService 반환.
        /// 외부에서 캐시 무효화 등을 직접 호출할 필요가 있는 경우(예: 디버깅) 사용.
        /// 일반적인 경우 UnitMovementUseCase 내부에서만 사용된다.
        /// </summary>
        public FlowFieldService GetFlowFieldService() => _flowFieldService;

        /// <summary>
        /// 네트워크 게임이 이미 시작되었는지 여부.
        /// NetworkGameFlow.OnNetworkSpawn()에서 재스폰 감지용으로 사용.
        /// </summary>
        public bool IsNetworkGameStarted => _networkGameStarted;

        /// <summary>
        /// 이번 판의 맵 준비 결과(무작위 맵 2단계 H).
        /// root seed · 맵 유형 · 시도 횟수 · 폴백 여부 · 최종 해시 등 규칙 12 의 로그 항목이 들어 있다.
        /// 아직 맵을 로드하지 않았으면 null.
        /// </summary>
        /// <returns>맵 준비 결과. 없으면 null</returns>
        public MapPreparationResult GetLastMapPreparation() => _mapPreparation;

        /// <summary>
        /// 이번 판의 맵 투영 결과(무작위 맵 2단계 H).
        /// 성·시작 광산·중립 광산의 좌표 목록이 들어 있다. 아직 맵을 로드하지 않았으면 null.
        /// </summary>
        /// <returns>맵 투영 결과. 없으면 null</returns>
        public MapProjectionResult GetLastMapProjection() => _mapProjection;

        // ====================================================================
        // Unity 생명주기 — Awake / Start / Update / OnDestroy
        // ====================================================================

        /// <summary>
        /// IGameServices를 Application 계층 로케이터에 등록한다.
        /// Awake()에서 등록하는 이유: NGO가 NetworkObject를 스폰할 때
        /// OnNetworkSpawn()이 호출되는데, 이는 Start()보다 나중에 일어난다.
        /// Awake()에서 미리 등록해 두면 OnNetworkSpawn()에서 바로 꺼낼 수 있다.
        /// 기존 초기화(맵 로드 등)는 Start()에 그대로 두어 순서를 보존한다.
        ///
        /// 로그 초기화(LogSessionOwner.EnsureInitialized)를 맨 앞에 두는 이유:
        ///   로그는 그 뒤에 일어나는 모든 초기화를 관측할 수 있어야 한다.
        ///   기존 초기화 순서를 바꾸지 않고 **앞에 한 줄 덧붙이기만** 한다.
        /// </summary>
        private void Awake()
        {
            // [로그] sink 등록 + 전역 예외 훅 등록. 다른 초기화보다 먼저 살아 있어야 한다.
            //
            //   Login 씬을 거쳐 들어왔다면 LoginBootstrapper 가 이미 켜 두었으므로
            //   이 호출은 첫 줄에서 그대로 되돌아간다(멱등). 세션은 끊기지 않는다.
            //   반대로 에디터에서 Game.unity 를 직접 열고 실행하면 여기서 처음 켜진다 —
            //   그래서 기존 동작(전투 씬 단독 실행 시 로그 기록)이 그대로 유지된다.
            LogSessionOwner.EnsureInitialized();

            // [화면 켜 두기] 로그 다음으로 가장 먼저 켠다. 아래 초기화에서 오류가 나도 이미 켜진 상태로 남는다.
            KeepScreenAwake();

            GameServicesLocator.Register(this);
            // [2026-12-23 경기 시작 전 상대 이탈] 멀티 경기가 시작되기 전의 로비 복귀는 여기서 씬을 바꾼다.
            //   이 신호는 원래 GameEndUI 가 받지만, GameEndUI 의 구독은 맵을 불러올 때(경기 시작) 걸린다.
            //   경기가 시작된 뒤에는 GameEndUI 가 처리하므로 여기서는 아무것도 하지 않는다(두 번 이동 방지).
            GameEvents.OnNetworkBackToLobby.Subscribe(sceneName =>
            {
                if (!_networkGameStarted) SceneLoader.Load(sceneName);
            }).AddTo(this);
            // 싱글/멀티 모두 종료 사건에서 미래 발사 허가를 먼저 닫는다.
            GameEvents.OnGameEnd.Subscribe(_ => _unitCombat?.CloseTorrentLaunches("game-end")).AddTo(this);
            // [2026-10-20 서버 권위 투사체] 게임 종료 뒤에는 남은 투사체 예약·비행이 피해를 주지 않게 닫는다(싱글/멀티 공통).
            GameEvents.OnGameEnd.Subscribe(_ => _unitCombat?.CloseProjectiles("game-end")).AddTo(this);
            // [2026-11-03 포격 지원] 경기가 끝나면 아직 떨어지지 않은 스킬 착탄 예약을 버린다(싱글/멀티 서버 공통 — Plan Q1-b).
            //   람다가 호출 시점의 _skillActivation을 읽으므로 맵을 다시 불러와 UseCase가 바뀌어도 현재 것을 닫는다.
            GameEvents.OnGameEnd.Subscribe(_ => _skillActivation?.ClosePendingImpacts()).AddTo(this);
            // [EMP — 2026-11-04 EMP Task 커밋 1, 사용자 결정 Q5] 경기가 끝나면 남은 방어탑 무력화를 모두 비우고 이후 새로 걸지 않는다.
            //   위 착탄 예약 닫기와 같은 방식 — 람다가 호출 시점의 필드를 읽으므로 맵이 다시 로드돼도 현재 서비스를 닫는다.
            //   (싱글은 경기 종료 뒤에도 탑 틱이 돌므로, 비운 뒤 결과 화면 뒤에서 탑이 다시 쏘는 것은 다른 탑과 같은 기존 동작이다 — R-8.)
            GameEvents.OnGameEnd.Subscribe(_ => _buildingStatusEffectSystem?.Close()).AddTo(this);
            // [2026-11-11 지속 상태 구역 Task — 사용자 결정 Z-8] 경기가 끝나면 모든 구역을 풀고 이후 새 구역을 만들지 않는다.
            //   위 무력화 닫기와 같은 방식 — 람다가 호출 시점의 _skillActivation을 읽으므로 맵이 다시 로드돼도 현재 서비스를 닫는다.
            GameEvents.OnGameEnd.Subscribe(_ => _skillActivation?.CloseZones()).AddTo(this);
            // [2026-11-23 연막탄 S-1] 경기가 끝나면 회피 판정 요약 1줄([SKILL-EVADE] EvadeSummary — 개발 빌드 진단)을 남긴다.
            //   판정 자체는 구역이 위에서 닫혀 확률이 0이 되므로 더 일어나지 않는다. 호출 시점의 필드를 읽는다(위와 같은 방식).
            GameEvents.OnGameEnd.Subscribe(_ => _skillEvasionSystem?.Close()).AddTo(this);
            // [2026-11-16 지원 스킬 새 상태 — A-1] 경기가 끝나면 지원 스킬 효과(대지의 갑주 · 전술 지령 생산 속도)를 모두 지우고
            //   이후 새 효과를 받지 않는다(진단 끝 줄 Reason=GameEnd). 위 구역 닫기와 같은 방식(호출 시점의 필드를 읽는다).
            GameEvents.OnGameEnd.Subscribe(_ => _skillActivation?.CloseSupportEffects()).AddTo(this);
            // [2026-11-16 — A-3] 순수 클라이언트 생산 막대 거울도 닫는다(서버 · 싱글은 거울을 쓰지 않아 아무 일도 없다).
            GameEvents.OnGameEnd.Subscribe(_ => _unitProduction?.CloseProductionSpeedMirror()).AddTo(this);
            // [진단 — 2026-11-09 인간 대포탑 전방 120° [TOWER-ARC] End] 경기가 끝나면 탑 판정 합계 1줄(종족별 발사 · 대기 · Verdict).
            //   싱글 · 멀티 서버 공통으로 이 구독 한 곳에서 부른다(위 무력화 닫기와 같은 자리 — 멀티 Host 에도 이 Bootstrapper 가 있다).
            //   경기당 1회만 남기는 중복 방지와 "Client 에서는 남기지 않음"은 DiagArcWriteEnd 안에서 처리한다.
            //   🔴 반드시 블록 본문 람다({ })로 쓴다 — 식 본문이면 [Conditional] 호출이 릴리스에서 지워지지 않는다(LogRules 1.7).
            GameEvents.OnGameEnd.Subscribe(_ => { _towerCombat?.DiagArcWriteEnd("GameEnd"); }).AddTo(this);
            // [진단 — 2026-11-24 MistShrine 멀티 검증 [MIST-DIAG]] 경기가 끝나면 남은 물안개마다 요약 1줄(MistEnded Reason=GameEnd)을 쓰고
            //   이후 진단 줄을 멈춘다. 멀티 Host는 경기 종료 뒤 전투 틱이 멈춰 물안개가 끝나지 않은 채 남기 때문이다(싱글 · Host · Client 공통 자리).
            //   게임 동작(물안개 · 쿨다운)은 바꾸지 않는다 — 진단 전용 메서드이고 개발 빌드가 아니면 호출째 사라진다.
            //   🔴 반드시 블록 본문 람다({ })로 쓴다 — 식 본문이면 [Conditional] 호출이 릴리스에서 지워지지 않는다(LogRules 1.7).
            GameEvents.OnGameEnd.Subscribe(_ => { _mistShrine?.DiagGameEnd(); }).AddTo(this);
        }

        /// <summary>
        /// 씬이 언로드될 때 로케이터 등록을 해제한다.
        /// 해제하지 않으면 씬 전환 후 파괴된 GameBootstrapper가 Current에 남아
        /// 다음 씬의 NetworkXxx 파일이 stale 참조를 사용하게 된다.
        ///
        /// 로그 정리는 더 이상 여기서 하지 않는다.
        ///   OnDestroy 는 **씬이 언로드될 때마다** 불리므로, 여기서 파일 세션을 닫으면
        ///   Game 씬을 벗어나는 것만으로 로그인·로비까지 이어 오던 파일이 끊긴다.
        ///   정리 시점은 앱/플레이 모드 종료 1회로 옮겼고, 그 배선은
        ///   LogSessionOwner 가 스스로 걸어 둔다(UnityEngine.Application.quitting).
        /// </summary>
        private void OnDestroy()
        {
            // [화면 켜 두기] 맨 앞에서 되돌린다. 아래 정리에서 오류가 나도 로비 화면이 계속 켜져 있지 않게 하기 위함이다.
            ReleaseScreenAwake();

            // 씬을 바로 떠나는 경우에도 정적 건물 이벤트가 이전 Bootstrap을 붙잡지 않도록 정리한다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool hadRepathSubscriptions = _eagerRepathSubscriptions != null;
#endif
            _eagerRepathSubscriptions?.Dispose();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool repathDisposed = _eagerRepathSubscriptions != null && _eagerRepathSubscriptions.IsDisposed;
#endif
            _eagerRepathSubscriptions = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameLog.Dev.Info("Bootstrap", nameof(GameBootstrapper), "[REFACTOR-VERIFY]",
                $"Generation=refactor-verify-v1, Case=BOOTSTRAP, Status=EVIDENCE, Event=destroy-disposed, HadSubscriptions={hadRepathSubscriptions}, Disposed={repathDisposed}, Cleared={_eagerRepathSubscriptions == null}, Calls={_refactoringRepathCalls}, Instance={GetInstanceID()}");
#endif
            _unitCombat?.CloseTorrentLaunches("bootstrap-destroy");
            _unitCombat?.CloseProjectiles("bootstrap-destroy");
            // AI 컨트롤러의 정적 이벤트 구독 정리(씬 언로드 시 잔존 방지).
            _aiController?.Dispose();
            _aiController = null;
            _blueAiController?.Dispose();
            _blueAiController = null;
            GameServicesLocator.Unregister();
        }

        /// <summary>
        /// 폰 화면이 저절로 꺼지지 않게 하고, 자신을 "마지막으로 켠 주인"으로 기록한다.
        /// 전원 버튼으로 직접 끄는 것은 막지 않는다. 에디터에서는 눈에 보이는 효과가 없다.
        /// </summary>
        private void KeepScreenAwake()
        {
            _screenAwakeOwner = this;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        /// <summary>
        /// 화면 자동 꺼짐을 폰 설정대로 되돌린다. 단, 자신이 마지막으로 켠 주인일 때만 한다.
        /// 재경기로 새 GameBootstrapper 가 이미 켜 두었다면 아무것도 하지 않는다.
        /// </summary>
        private void ReleaseScreenAwake()
        {
            // ReferenceEquals 는 "정말 같은 객체인가"만 본다. Unity 의 == 는 파괴된 오브젝트를
            // null 처럼 다루므로, 파괴되는 중인 OnDestroy 안에서는 이 비교가 더 분명하다.
            if (!ReferenceEquals(_screenAwakeOwner, this)) return;

            // 파괴된 오브젝트를 static 변수가 계속 붙잡지 않도록 비운다.
            _screenAwakeOwner = null;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        /// <summary>
        /// 게임 시작 시 기본 맵 로드.
        /// Start()를 사용하는 이유: 다른 컴포넌트의 Awake()가 먼저 실행되도록 보장.
        /// 네트워크 모드(Host/Client)라면 NetworkGameFlow에 맵 로드를 위임하고,
        /// 싱글플레이 모드라면 기존처럼 즉시 로드.
        /// </summary>
        private void Start()
        {
            // ────────────────────────────────────────────────────────────
            // UnitStats / UnitProductionStats를 ScriptableObject 설정값으로 초기화.
            // 이 시점 이후 생성되는 모든 UnitData에 SO 수치가 적용됨.
            // 네트워크 모드/싱글 모드 분기보다 반드시 먼저 실행해야 함 —
            // NetworkGameFlow가 StartNetworkGame()을 늦게 호출하더라도 그 전에
            // 생성되는 유닛이 기본값을 참조하지 않도록.
            // ────────────────────────────────────────────────────────────
            InitializeUnitStatsFromConfig();

            // BuildingStats도 동일 이유로 여기서 초기화.
            // PlaceCastles / PlaceMiningPostDirect 등이 GetMaxHp를 참조하므로
            // 맵 로드 전에 Dictionary가 채워져 있어야 한다.
            InitializeBuildingStatsFromConfig();

            // 네트워크 모드 확인: NetworkManager가 활성화되어 있으면 네트워크 게임
            bool isNetworkMode = IsNetworkMode();

            if (isNetworkMode)
            {
                // 네트워크 모드: NetworkGameFlow가 StartGameClientRpc를 통해
                // StartNetworkGame()을 호출하므로 여기서는 맵 로드를 건너뜀
                // [개발] 의도된 분기이고, 결과(맵이 뜨는지)가 곧바로 화면에 나타난다.
                //   축 A: 정상 흐름 → Info / 축 B: 에디터에서 그대로 재현된다 → 개발.
                GameLog.Dev.Info("Bootstrap", nameof(GameBootstrapper),
                                 "네트워크 모드 감지 — 맵 로드는 NetworkGameFlow 에 위임한다");
            }
            else if (NetworkLinkState.IsFirstMatchStartPending)
            {
                // [2026-12-23] 멀티 경기로 넘어오는 동안 연결이 끊겨 「네트워크 활성」이 켜지지 않았다.
                //   싱글플레이로 오인해 AI 대전을 열지 않는다. 로비 복귀는 NetworkGameManager 가 곧바로 처리한다.
                GameLog.Dev.Warn("Bootstrap", nameof(GameBootstrapper),
                                 "멀티 경기 시작 전에 연결이 끊긴 상태로 씬이 열렸다 — 맵을 불러오지 않는다");
            }
            else
            {
                // 싱글플레이: 로비에서 선택한 종족을 Blue 팀에 적용.
                // Red 팀(AI)은 RaceId에 정의된 모든 종족 중 무작위로 결정한다.
                // 새 종족이 추가되어도 자동으로 후보에 포함됨.
                // UnitFactory.CreateUnitObject()에서 GameRaceContext를 참조하여
                // 종족에 맞는 프리팹 세트를 선택하므로, LoadMap() 호출 전에 반드시 설정해야 함.
                // [밸런싱] 하네스 모드에서는 지정된 종족 쌍을 그대로 쓴다.
                if (BalancingMatchOverride.Enabled)
                {
                    GameRaceContext.Set(
                        BalancingMatchOverride.BlueRace,
                        BalancingMatchOverride.RedRace);
                }
                else
                {
                    RaceId[] allRaces = (RaceId[])System.Enum.GetValues(typeof(RaceId));
                    RaceId opponentRace = allRaces[UnityEngine.Random.Range(0, allRaces.Length)];
                    GameRaceContext.Set(LocalPlayerRace.Current, opponentRace);
                }

                // 싱글플레이 모드: 기존 로직 그대로 실행
                LoadMap(HexOrientation.FlatTop);
            }
        }

        /// <summary>
        /// 싱글플레이 전용: 매 프레임 모든 유닛의 공격 쿨다운을 감소시킴.
        /// 이전에는 각 UnitView.Update()에서 개별적으로 처리했으나,
        /// 쿨다운 관리를 한 곳에서 통일하기 위해 GameBootstrapper로 이동.
        ///
        /// 멀티플레이에서는 NetworkCombatController.TickCombat()이
        /// 서버 Tick 주기(_attackInterval)로 쿨다운을 감소시키므로,
        /// 이 Update()에서는 호출하지 않음 (이중 감소 방지).
        /// </summary>
        private void Update()
        {
            // 싱글플레이에서만 쿨다운 감소 및 다중 히트 예약 타이머 처리.
            // 멀티플레이에서는 NetworkCombatController가 서버 Tick 기반으로 이 역할을 수행.
            if (!IsNetworkMode() && _unitCombat != null)
            {
                double soloNow = Time.timeAsDouble;
                _unitCombat.TickCooldowns(Time.deltaTime, soloNow);
                _unitCombat.TickTorrentLaunches(Time.timeAsDouble);
                // 각 PendingHit의 타이머를 감소시키고 만료된 항목의 데미지를 적용.
                // 다중 히트 유닛(FlameSpirit 6히트, LionKnight 2히트)의 2번째 이후 히트가 여기서 처리됨.
                _unitCombat.TickPendingHits(Time.deltaTime, soloNow);
                // [2026-10-20 서버 권위 투사체] 발사 예약 검사·발사·비행 추적·착탄 피해(매 프레임 — 착탄이 프레임만큼만 늦는다).
                //   싱글플레이 전용 — 멀티플레이에서는 NetworkCombatController.Update가 매 서버 frame에 호출한다(이중 진행 금지).
                _unitCombat.TickProjectiles(soloNow);
                // TorrentSpirit 파도(이동 전선)를 전진시키고 닿은 유닛에 피해/힐을 1회 적용.
                // 싱글플레이 전용 — 멀티플레이에서는 NetworkCombatController가 서버 틱에서 호출한다.
                _unitCombat.TickWaves(Time.deltaTime);
                // BloomFairy HoT(지속 회복) 등 시간 지속 효과를 진행. 파도와 동일하게 서버 권위 틱.
                // 싱글플레이 전용 — 멀티플레이에서는 NetworkCombatController가 호출(이중 틱 금지).
                _unitCombat.TickTimedEffects(Time.deltaTime);
                // [Phase 3] 자연회복(초월 전용 상시 HoT) — BloomFairy 힐과 분리된 독립 채널. 서버 권위 틱.
                _unitCombat.TickNaturalRegen(Time.deltaTime);
            }

            // [Phase 4] 연구 진행 타이머(연구소 강화). 싱글플레이 전용 — 멀티는 NetworkCombatController가 구동.
            //   완료 시 UnitUpgradeUseCase가 레벨을 올리고 OnUpgradeChanged를 발행하여 UI가 갱신된다.
            if (!IsNetworkMode() && _unitUpgrade != null)
            {
                _unitUpgrade.TickResearch(Time.deltaTime);
            }

            // ────────────────────────────────────────────────────────────────
            // [MistShrine] 틱 호출 순서: 쿨다운 감소 → 물안개 진행 → 자동 시전.
            //   이 순서는 멀티 서버(NetworkCombatController.TickCombat)와 **동일**하며, 반드시 지켜야 한다.
            //
            //   왜 쿨다운을 먼저 돌리는가(규칙 18 — "쿨다운이 끝나는 즉시" 자동 시전):
            //     ① 쿨다운을 먼저 깎으면, 이번 프레임에 0이 된 건물은 곧바로 "사용 가능" 상태가 되고
            //        바로 뒤의 TickAutoCast가 그것을 보고 **같은 프레임에** 자동 시전한다.
            //        (반대 순서였다면 TickAutoCast가 감소 이전 값을 보므로 시전이 다음 프레임으로
            //         한 프레임(약 16ms) 밀린다.)
            //     ② TickAutoCast는 내부에서 Activate()를 호출해 **새 쿨다운을 가득 채워 건다**.
            //        만약 쿨다운 감소가 뒤에 있으면, 방금 세운 새 쿨다운을 같은 프레임에 한 번 더
            //        깎아버려(예: 20초 → 19.98초) 시전 주기가 매번 조금씩 짧아진다.
            //        쿨다운을 먼저 돌리면 이 자기 잠식이 원천적으로 사라진다.
            //
            //   ※ 아래 두 블록은 가드 조건이 서로 다르다. 의도된 차이이므로 합치지 말 것.
            // ────────────────────────────────────────────────────────────────

            // [MistShrine ①] 시전 쿨다운 감소.
            //   쿨다운만 가드 형태가 다르다 — 멀티 순수 클라도 쿨다운 오버레이가 서버와 같은 남은 시간을
            //   보여줘야 하므로 "표시용 로컬 미러"로 클라에서도 감소시킨다(스킬 쿨다운과 동일한 검증된 형태).
            //   멀티 서버(호스트)는 NetworkCombatController가 감소시키므로 여기선 스킵한다(이중 틱 금지).
            if (_mistShrine != null &&
                (!IsNetworkMode() || !NetworkContext.IsNetworkServer))
            {
                _mistShrine.TickCooldowns(Time.deltaTime);
            }

            // [MistShrine ②③] 물안개 진행(회복) + 자동 시전 — 서버 권위 틱.
            //   - 싱글: 여기서만 돈다(권위).
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 돌린다 → 여기선 스킵.
            //   - 멀티 순수 클라: 아예 돌지 않는다(HP는 NetworkHealthSync로 받는다).
            //   가드가 !IsNetworkMode() 하나뿐인 이유: 회복은 서버에서만 일어나야 하고,
            //   클라이언트가 함께 돌리면 같은 회복이 두 번 적용되기 때문이다(이중 틱 금지).
            //   MistShrineUseCase 내부에도 NetworkContext 가드가 있어 2중으로 막힌다.
            if (!IsNetworkMode() && _mistShrine != null)
            {
                _mistShrine.TickMists(Time.deltaTime);
                _mistShrine.TickAutoCast(Time.deltaTime);
            }

            // [스킬] 건물 글로벌 쿨다운 감소(규칙 3).
            //   - 싱글: 여기서 감소(권위).
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 감소(권위) → 여기선 스킵.
            //   - 멀티 순수 클라: 서버 전투 틱이 없으므로 오버레이 표시용 로컬 미러를 여기서 감소.
            //   가드: 싱글(!IsNetworkMode) 또는 순수 클라(!IsNetworkServer)일 때만 → 이중 틱 금지.
            if (_skillActivation != null &&
                (!IsNetworkMode() || !NetworkContext.IsNetworkServer))
            {
                _skillActivation.TickCooldowns(Time.deltaTime);
            }

            // [스킬 - 착탄 예약] 착탄 지연이 있는 스킬(포격 0.4초 등)의 지연 피해 — 권위 전용 틱(2026-11-03 포격, Plan D1-d).
            //   - 싱글: 여기서 처리(권위). 매 프레임이라 착탄이 프레임 하나만큼만 늦는다.
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 처리 → 여기선 스킵(이중 착탄 금지).
            //   - 멀티 순수 클라: 절대 돌리지 않는다(피해는 서버에서만 — 스킬 규칙 25. HP는 동기화로 받는다).
            //   ⚠️ 그래서 가드가 바로 위 쿨다운 틱(싱글 "또는 순수 클라")과 다르다 — !IsNetworkMode() 하나뿐이다. 합치지 말 것.
            //   경기 종료 가드: 싱글 Update는 경기가 끝난 뒤에도 돌지만, Awake의 OnGameEnd 구독이
            //   ClosePendingImpacts()로 남은 예약을 버리고 닫으므로 종료 뒤 피해가 들어가지 않는다(Plan Q1-b).
            if (!IsNetworkMode() && _skillActivation != null)
            {
                _skillActivation.TickPendingImpacts(Time.deltaTime);
            }

            // [2026-11-11 지속 상태 구역 — 사용자 결정 Z-4] 구역 남은 시간 · 구성원(들어옴 · 나감) 갱신 — 권위 전용, 유닛 상태 틱 바로 앞.
            //   - 싱글: 여기서 처리(권위). 매 프레임이라 들어오고 나가는 순간이 프레임 하나만큼만 늦다.
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 상태 틱 바로 앞에서 처리 → 여기선 스킵(이중 감소 금지).
            //   - 멀티 순수 클라: 절대 돌리지 않는다(클라에는 구역이 없다 — 구역 효과는 서버만 판정, 스킬 규칙 25).
            //   ⚠️ 그래서 가드가 바로 아래 유닛 상태 틱(싱글 "또는 순수 클라")과 다르다 — !IsNetworkMode() 하나뿐이다(EMP 틱 선례). 합치지 말 것.
            if (!IsNetworkMode() && _skillActivation != null)
            {
                _skillActivation.TickZones(Time.deltaTime);
            }

            // [2026-11-16 지원 스킬 새 상태 — A-1] 지원 스킬 효과(받는 피해 배율 · 생산 속도 배율) 남은 시간 — 권위 전용.
            //   - 싱글: 여기서 처리(권위). 매 프레임이라 8초 끝이 프레임 하나만큼만 늦다.
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 구역 틱 바로 뒤에서 처리 → 여기선 스킵(이중 감소 금지 — R-5).
            //   - 멀티 순수 클라: 돌리지 않는다(클라에는 효과가 없다 — 생산 막대 거울은 UnitProductionUseCase가 따로 센다).
            //   ⚠️ 가드는 구역 틱과 같은 !IsNetworkMode() 하나뿐이다. 아래 상태 틱 가드(싱글 "또는 순수 클라")와 합치지 말 것.
            if (!IsNetworkMode() && _skillActivation != null)
            {
                _skillActivation.TickSupportEffects(Time.deltaTime);
            }

            // [스킬 - 타입 C] 상태효과(버프/디버프/제어) 지속시간 감소.
            //   - 싱글: 여기서 감소(권위).
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 감소(권위) → 여기선 스킵.
            //   - 멀티 순수 클라: 서버 전투 틱이 없으므로 재현된 상태 미러를 여기서 감소(만료 동기화).
            //   가드는 쿨다운 틱과 동일(이중 틱 금지).
            if (_statusEffectSystem != null &&
                (!IsNetworkMode() || !NetworkContext.IsNetworkServer))
            {
                _statusEffectSystem.Tick(Time.deltaTime);
            }

            // [EMP — 2026-11-04 EMP Task 커밋 1] 방어탑 무력화 만료 틱 — 권위 전용, "탑 틱 바로 앞"(Plan 3-2 · 위험 R-12).
            //   - 싱글: 여기서 처리(권위).
            //   - 멀티 서버(호스트): NetworkCombatController.TickCombat이 tower?.Tick 바로 앞에서 처리 → 여기선 스킵(이중 감소 금지).
            //   - 멀티 순수 클라: 절대 돌리지 않는다(클라에는 무력화 상태가 없다 — 탑 공격은 서버만 판정).
            //   ⚠️ 그래서 가드가 바로 위 유닛 상태 틱(싱글 "또는 순수 클라")과 다르다 — !IsNetworkMode() 하나뿐이다. 합치지 말 것.
            //   탑 틱 바로 앞에 두는 이유: 두 모드 모두 "만료 → 관문 판정" 순서가 같아지게(멀티도 탑 틱 바로 앞).
            if (!IsNetworkMode() && _buildingStatusEffectSystem != null)
            {
                _buildingStatusEffectSystem.Tick(Time.deltaTime);
            }

            // ────────────────────────────────────────────────────────────────
            // 방어 타워 전투: 싱글플레이에서만 여기서 Tick.
            // 멀티플레이에서는 NetworkCombatController가 서버 Tick에서 호출하므로
            // 여기서 호출하면 이중 데미지가 발생한다 → IsNetworkMode 가드로 차단.
            // (TowerCombatUseCase.Tick 내부에도 클라이언트 차단 가드가 있지만,
            //  Host에서 이중 호출되는 것을 막기 위해 싱글에서만 호출한다.)
            // ────────────────────────────────────────────────────────────────
            if (!IsNetworkMode() && _towerCombat != null)
            {
                _towerCombat.Tick(Time.deltaTime);
            }

            // ────────────────────────────────────────────────────────────────
            // TileOwnershipService: 유닛 물리 위치 기반 타일 소유권 실시간 갱신.
            // 서버(또는 싱글플레이)에서만 실행 — 클라이언트는 동기화로 점령 결과를 받음.
            //
            // 가드 조건:
            //   - 싱글플레이: NetworkContext.IsNetworkActive == false → 통과
            //   - Host/서버: IsNetworkActive == true && IsNetworkServer == true → 통과
            //   - 순수 Client: IsNetworkActive == true && IsNetworkServer == false → 차단
            // ────────────────────────────────────────────────────────────────
            if (_tileOwnership != null &&
                (!NetworkContext.IsNetworkActive || NetworkContext.IsNetworkServer))
            {
                _tileOwnership.Tick();
            }

            // ────────────────────────────────────────────────────────────────
            // [AI 시스템] 싱글플레이 AI 컨트롤러 구동.
            // _aiController는 싱글플레이 + AIConfig.enableAI일 때만 생성되므로(InitializeAI),
            // 여기서는 null 체크만으로 충분하다 (멀티플레이에서는 항상 null).
            // ────────────────────────────────────────────────────────────────
            // [밸런싱] 하네스 모드에서는 Blue AI도 함께 구동하되, 매 프레임
            // 먼저 Tick 하는 쪽을 번갈아 선공 편향을 줄인다.
            if (_blueAiController != null && _aiController != null)
            {
                _aiTickBlueFirst = !_aiTickBlueFirst;
                if (_aiTickBlueFirst)
                {
                    _blueAiController.Tick(Time.deltaTime);
                    _aiController.Tick(Time.deltaTime);
                }
                else
                {
                    _aiController.Tick(Time.deltaTime);
                    _blueAiController.Tick(Time.deltaTime);
                }
            }
            else
            {
                _blueAiController?.Tick(Time.deltaTime);
                _aiController?.Tick(Time.deltaTime);
            }
        }

        // ====================================================================
        // 유틸리티
        // ====================================================================

        /// <summary>
        /// 현재 네트워크 모드(멀티플레이)로 실행 중인지 확인합니다.
        /// Host 또는 Client로 연결된 경우 true를 반환합니다.
        ///
        /// NetworkContext.IsNetworkActive로 단일화되어 있어 Update 매 프레임 호출 비용이 낮다.
        /// </summary>
        private bool IsNetworkMode()
        {
            return NetworkContext.IsNetworkActive;
        }
    }
}
