// ============================================================================
// AIOpponentController.cs
// 싱글플레이 AI 상대의 두뇌. 빌드오더 스크립트 + 반응 시스템을 구동한다.
// 조종 팀은 생성자 인자로 받는다(기본 Red — 일반 싱글플레이).
// 밸런싱 자동 대전에서는 Blue/Red 양쪽에 하나씩 만들어 AI 대 AI로 돌린다.
//
// 두 계층 구조 (GameSystemRules_AI.md 규칙 3):
//   1) 빌드오더 스크립트 — 사전 정의된 시간표대로 건물 짓고/업글하고/생산 시작 (TickBuildOrder)
//   2) 반응 시스템     — 매 decisionInterval마다 상태 점검 후 보조 행동 (TickReactionSystem)
//   + MiningPost 병행 트랙 — Phase 2/4 진입 시 금광 점령을 독립적으로 처리 (TickMineTrack)
//
// 동작 원칙:
//   - 생성자로 받은 자기 팀만 조종한다(기본 Red). 상대 팀에는 관여하지 않는다 (규칙 2).
//   - UseCase를 통해서만 게임 상태를 변경. Domain을 직접 조작하지 않는다 (규칙 28).
//   - 멀티플레이에서는 절대 동작하지 않는다. GameBootstrapper가 싱글플레이에서만 생성한다 (규칙 1).
//
// 유닛 연속 생산 (규칙 12):
//   StartProduction 단계가 실행되면 라인 생산 패턴(_lineProduction)을 기록하고
//   EnqueueUnit 1회로 시드한다. 패턴이 있으면 목록을 순환하고, 없으면 1종 고정이다.
//   이후 GameEvents.OnUnitProduced 콜백과 주기 재시도(TickProductionRetry)가
//   큐를 채워 생산이 끊기지 않게 유지한다.
//
// 스킬 사용:
//   스킬 건물(FlightFacility/MagicBuilding) 쿨다운이 돌면 시나리오의
//   skillSlotPriority 순서로 발동을 시도한다. 지점 조준 스킬은 가장 밀집한
//   적(또는 아군) 유닛 무리 중심을 노리고, 즉시 버프는 아군 유닛이
//   일정 수 이상일 때 쓴다. HealShrine(MistShrine)은 자동 모드를 켠다.
//
// Application 레이어 — Domain UseCase에 의존.
//   난이도는 Bootstrap이 선택된 설정에서 복사한 Application의 불변 값으로 주입받고,
//   시나리오는 Domain의 BuildOrderStep 목록으로 주입받는다.
//   종족은 GameBootstrapper가 제공한 조회 함수로 필요한 시점마다 읽는다.
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using UniRx;
using Hexiege.Domain;

namespace Hexiege.Application.Services
{
    /// <summary>
    /// 싱글플레이 AI 컨트롤러. 매 프레임 Tick()으로 구동된다.
    /// 조종 팀은 생성자 인자(기본 Red)로 정해진다.
    /// </summary>
    public class AIOpponentController : IDisposable
    {
        // ====================================================================
        // 주입 의존성
        // ====================================================================

        private readonly BuildingPlacementUseCase _buildingPlacement;
        private readonly UnitProductionUseCase _unitProduction;
        private readonly ResourceUseCase _resource;
        private readonly UnitSpawnUseCase _unitSpawn;
        private readonly HexGrid _grid;
        // 종족 값을 생성 시 고정하지 않고, 필요할 때 현재 자기 팀 종족을 조회한다.
        private readonly Func<RaceId> _aiRaceProvider;

        // [Phase 5] 연구소 강화 UseCase(선택 주입). StartResearch 스텝 실행에 사용.
        // null이면 연구 스텝은 조용히 무시(하위호환 — 연구 미도입 빌드에서도 안전).
        private readonly UnitUpgradeUseCase _upgrade;

        // 스킬 발동 UseCase(선택 주입). null이면 AI는 스킬을 쓰지 않는다.
        private readonly SkillActivationUseCase _skillActivation;

        // MistShrine(HealShrine) UseCase(선택 주입). 자동 모드 활성화에 사용.
        private readonly MistShrineUseCase _mistShrine;

        // 헥스 좌표 → 월드 좌표 변환(선택 주입). 스킬 조준 지점 계산에 사용.
        private readonly IHexCoordinateMapper _hexMapper;

        // 시나리오 컨셉의 스킬 슬롯 우선순위와 랠리 경유 방식.
        private readonly IReadOnlyList<int> _skillSlotPriority;
        private readonly AIRallyMode _rallyMode;

        // 난이도 파라미터(값 복사본)와 시나리오 데이터.
        private readonly AIDifficultyParameters _params;
        // 선택된 시나리오의 빌드오더 항목 목록.
        private readonly IReadOnlyList<BuildOrderStep> _scenarioSteps;
        // 선택된 시나리오 이름 (로깅용).
        private readonly string _scenarioName;
        private readonly DifficultyLevel _difficulty;

        // AI가 제어하는 팀. 생성자 인자로 받으며 기본값은 Red(일반 싱글플레이).
        // 밸런싱 자동 대전에서는 Blue 팀 AI도 같은 클래스로 만든다.
        private readonly TeamId AiTeam;

        // 상대 팀. 자기 팀에서 파생하므로 팀을 바꿔도 하드코딩이 남지 않는다.
        private TeamId OpponentTeam => AiTeam == TeamId.Blue ? TeamId.Red : TeamId.Blue;

        /// <summary>이 컨트롤러가 조종하는 팀.</summary>
        public TeamId Team => AiTeam;

        /// <summary>선택된 빌드오더 시나리오 이름(로깅·측정 기록용).</summary>
        public string ScenarioName => _scenarioName;

        /// <summary>
        /// 채굴소를 지을 땅은 준비됐는데 골드가 모자라 미룬 횟수(점검 1회 = 1). 측정 기록용이다.
        /// </summary>
        public int MineGoldWaits { get; private set; }

        // ====================================================================
        // 빌드오더 진행 상태
        // ====================================================================

        // phaseIndex로 그룹핑한 빌드오더. _phases[phase] = 그 Phase의 항목 리스트(순서 보존).
        private readonly List<List<BuildOrderStep>> _phases = new List<List<BuildOrderStep>>();

        // 현재 진행 중인 Phase / 그 Phase 내 항목 인덱스.
        private int _currentPhaseIndex;
        private int _currentStepIndex;

        // 현재 항목까지의 누적 대기 타이머. Phase 시작 후 흐른 시간 누적.
        private float _stepTimer;

        // 현재 항목 실패 후 재시도 대기 타이머 (규칙 21).
        private float _retryTimer;

        // 현재 항목에서 골드 부족 시 수동 생산 취소를 이미 1회 시도했는지 (규칙 22).
        private bool _cancelTriedThisStep;

        // 빌드오더가 모두 끝났는지.
        private bool _buildOrderComplete;

        // 라인 인덱스(0/1/2) → 그 라인의 현재 생산 건물 barracksId.
        // PlaceBuilding/UpgradeBuilding 성공 시 갱신. UpgradeBuilding은 새 Id로 교체된다.
        private readonly Dictionary<int, int> _lineBarracks = new Dictionary<int, int>();

        // ====================================================================
        // 연속 생산 상태 (규칙 12)
        // ====================================================================

        // barracksId → 그 배럭의 연속 생산 패턴 상태.
        private readonly Dictionary<int, LineProduction> _lineProduction =
            new Dictionary<int, LineProduction>();

        /// <summary>
        /// 한 라인의 연속 생산 패턴. 목록을 순환하며, enqueue 성공 시에만 다음으로 넘어간다.
        /// 패턴이 1개면 종전의 1종 고정 생산과 같다.
        /// </summary>
        private sealed class LineProduction
        {
            private readonly List<UnitType> _pattern;
            private int _index;

            public LineProduction(List<UnitType> pattern)
            {
                _pattern = pattern != null && pattern.Count > 0
                    ? new List<UnitType>(pattern)
                    : new List<UnitType> { UnitType.LittleKnight };
            }

            /// <summary>다음에 생산할 유닛 타입(인덱스를 넘기지 않음).</summary>
            public UnitType Peek() => _pattern[_index % _pattern.Count];

            /// <summary>enqueue 성공 후 다음 패턴으로 진행.</summary>
            public void Advance() => _index = (_index + 1) % _pattern.Count;

            /// <summary>패턴 길이.</summary>
            public int Count => _pattern.Count;

            /// <summary>현재 인덱스에서 offset만큼 떨어진 패턴 유닛.</summary>
            public UnitType PeekAt(int offset) => _pattern[(_index + offset) % _pattern.Count];

            /// <summary>offset 위치 유닛을 생산한 것으로 보고 그 다음으로 진행.</summary>
            public void AdvancePast(int offset) =>
                _index = (_index + offset + 1) % _pattern.Count;
        }

        // ====================================================================
        // 반응 시스템 상태
        // ====================================================================

        // decisionInterval 폴링 타이머.
        private float _decisionTimer;

        // R1 / R2 쿨다운 잔여 시간.
        private float _r1CooldownTimer;
        private float _r2CooldownTimer;

        // ====================================================================
        // MiningPost 병행 트랙 상태 (규칙 27)
        // ====================================================================

        // Phase 2 / Phase 4 트랙 활성화 여부.
        private bool _isPhase2MineTrackActive;
        private bool _isPhase4MineTrackActive;

        // mineCheckInterval 폴링 타이머 (트랙 공용).
        private float _mineTrackTimer;

        // 맵의 모든 금광 타일 좌표 (초기화 시 1회 조회).
        private readonly List<HexCoord> _mineTiles = new List<HexCoord>();

        // 금광 정렬 완료 여부. 컨트롤러 생성 시점에는 성이 아직 배치되지 않아
        // (PlaceCastles가 InitializeAI보다 뒤) 거리 기준을 잡을 수 없으므로,
        // 정렬은 성이 존재하는 첫 사용 시점까지 미룬다(EnsureMineTilesSorted).
        private bool _mineTilesSorted;

        // 현재 랠리 의도. 광산 트랙이 설정한 경유지이며, 이후 새로 짓거나
        // 업그레이드한 생산 건물에도 재적용한다. null이면 의도 없음(직행).
        private HexCoord? _rallyIntent;

        // 생산 큐 재시도 폴링 타이머. enqueue 실패(골드 부족 등)로 큐가 비면
        // OnUnitProduced 콜백이 오지 않으므로 주기적으로 다시 채운다.
        private float _productionRetryTimer;

        // 스킬 판단 폴링 타이머와 랠리 유지 폴링 타이머.
        private float _skillTimer;
        private float _rallyTimer;

        // 마지막으로 전 건물에 적용한 유효 랠리(변경 감지용).
        private HexCoord? _lastAppliedRally;
        private bool _rallyAppliedOnce;

        // 현재 트랙이 노리는 금광 타일. 트랙 비활성화 시 default.
        private HexCoord _phase2TargetMine;
        private HexCoord _phase4TargetMine;
        private bool _hasPhase2Target;
        private bool _hasPhase4Target;

        // ====================================================================
        // 이벤트 구독 해제용
        // ====================================================================

        private readonly CompositeDisposable _disposables = new CompositeDisposable();

        // ====================================================================
        // 생성자
        // ====================================================================

        /// <summary>
        /// AI 컨트롤러 생성. GameBootstrapper.InitializeAI()에서 호출.
        /// </summary>
        /// <param name="buildingPlacement">건물 배치/업그레이드 UseCase.</param>
        /// <param name="unitProduction">유닛 생산 큐 UseCase.</param>
        /// <param name="resource">골드 조회/관리 UseCase.</param>
        /// <param name="unitSpawn">유닛 조회용 UseCase (유닛 수 비교에 사용).</param>
        /// <param name="grid">금광 타일 조회용 그리드.</param>
        /// <param name="aiParams">선택된 난이도의 파라미터.</param>
        /// <param name="scenarioSteps">사용할 빌드오더 시나리오의 항목 목록.</param>
        /// <param name="scenarioName">선택된 시나리오 이름 (로깅용).</param>
        /// <param name="difficulty">현재 난이도 단계 (delaySeconds 선택에 사용).</param>
        /// <param name="aiRaceProvider">필요한 시점의 현재 자기 팀 종족을 반환하는 함수. null은 허용하지 않는다.</param>
        /// <param name="upgrade">연구소 강화 UseCase(선택 주입). null이면 연구 스텝을 건너뛴다.</param>
        /// <param name="aiTeam">조종할 팀. 기본 Red(일반 싱글플레이). 밸런싱 자동 대전의 Blue AI는 Blue를 넘긴다.</param>
        /// <param name="skillActivation">스킬 발동 UseCase(선택 주입). null이면 스킬 미사용.</param>
        /// <param name="mistShrine">MistShrine UseCase(선택 주입). HealShrine 자동 모드용.</param>
        /// <param name="hexMapper">헥스→월드 좌표 변환(선택 주입). 스킬 조준용.</param>
        /// <param name="skillSlotPriority">컨셉 스킬 슬롯 우선순위. null/빈 목록이면 0→4 순서.</param>
        /// <param name="rallyMode">컨셉 랠리 경유 방식.</param>
        public AIOpponentController(
            BuildingPlacementUseCase buildingPlacement,
            UnitProductionUseCase unitProduction,
            ResourceUseCase resource,
            UnitSpawnUseCase unitSpawn,
            HexGrid grid,
            AIDifficultyParameters aiParams,
            IReadOnlyList<BuildOrderStep> scenarioSteps,
            string scenarioName,
            DifficultyLevel difficulty,
            Func<RaceId> aiRaceProvider,
            UnitUpgradeUseCase upgrade = null,
            TeamId aiTeam = TeamId.Red,
            SkillActivationUseCase skillActivation = null,
            MistShrineUseCase mistShrine = null,
            IHexCoordinateMapper hexMapper = null,
            IReadOnlyList<int> skillSlotPriority = null,
            AIRallyMode rallyMode = AIRallyMode.None)
        {
            AiTeam = aiTeam;
            _buildingPlacement = buildingPlacement;
            _unitProduction = unitProduction;
            _resource = resource;
            _unitSpawn = unitSpawn;
            _grid = grid;
            _aiRaceProvider = aiRaceProvider ?? throw new ArgumentNullException(nameof(aiRaceProvider));
            _upgrade = upgrade;
            _params = aiParams;
            _scenarioSteps = scenarioSteps;
            _scenarioName  = scenarioName;
            _difficulty = difficulty;
            _skillActivation = skillActivation;
            _mistShrine = mistShrine;
            _hexMapper = hexMapper;
            _skillSlotPriority = skillSlotPriority;
            _rallyMode = rallyMode;

            BuildPhaseGroups();
            CacheMineTiles();

            // 유닛 생산 완료 콜백 구독 — 연속 생산 유지 (규칙 12).
            GameEvents.OnUnitProduced
                .Subscribe(OnUnitProduced)
                .AddTo(_disposables);

            // MiningPost 파괴 감지 — R3 재건 트리거 (규칙 R3).
            GameEvents.OnBuildingDied
                .Subscribe(OnBuildingDied)
                .AddTo(_disposables);
        }

        // ====================================================================
        // 초기화 헬퍼
        // ====================================================================

        /// <summary>
        /// 시나리오의 평탄 리스트를 phaseIndex별로 그룹핑하여 _phases에 채운다.
        /// 같은 Phase 내 순서는 리스트 등장 순서를 그대로 보존한다 (규칙 7).
        /// </summary>
        private void BuildPhaseGroups()
        {
            // Phase는 0~3(4개) 고정. 비어 있어도 인덱스 접근이 안전하도록 미리 채운다.
            for (int i = 0; i < 4; i++)
                _phases.Add(new List<BuildOrderStep>());

            if (_scenarioSteps == null) return;

            foreach (var step in _scenarioSteps)
            {
                int p = step.phaseIndex;
                if (p < 0 || p >= _phases.Count) continue; // 잘못된 phaseIndex는 무시
                _phases[p].Add(step);
            }
        }

        /// <summary>
        /// 맵의 모든 금광 타일을 1회 조회하여 캐시한다 (규칙 27 — 고정 좌표 미사용).
        /// 정렬은 여기서 하지 않는다 — 생성 시점에는 성이 아직 배치되지 않아
        /// 거리 기준이 (0,0) 폴백이 되어 진영 편향이 생기기 때문이다.
        /// </summary>
        private void CacheMineTiles()
        {
            _mineTiles.Clear();
            _mineTilesSorted = false;
            if (_grid == null) return;

            foreach (var kvp in _grid.Tiles)
            {
                if (kvp.Value.MineKind != MineKind.None)
                    _mineTiles.Add(kvp.Key);
            }
        }

        /// <summary>
        /// 금광 목록을 자기 성 거리순으로 정렬한다(최초 1회, 성이 배치된 뒤에만).
        /// 동거리면 팀 상대 좌표(Q→R, Red는 회전 좌표) 순으로 갈라
        /// 회전 대칭 위치의 광산이 양 진영에서 같은 규칙으로 뽑히게 한다.
        /// 성이 아직 없으면 정렬을 미루고 다음 호출에서 다시 시도한다.
        /// </summary>
        private void EnsureMineTilesSorted()
        {
            if (_mineTilesSorted) return;
            if (!TryFindCastlePosition(AiTeam, out HexCoord castle)) return;

            _mineTiles.Sort((a, b) =>
            {
                int byDistance = HexCoord.Distance(a, castle)
                    .CompareTo(HexCoord.Distance(b, castle));
                if (byDistance != 0) return byDistance;
                return HexDirectionExtensions.CompareTeamRelative(AiTeam, a, b);
            });
            _mineTilesSorted = true;
        }

        /// <summary>지정 팀 성채 위치를 찾는다. 없으면 false.</summary>
        private bool TryFindCastlePosition(TeamId team, out HexCoord position)
        {
            foreach (var kvp in _buildingPlacement.Buildings)
            {
                if (kvp.Value.Team == team && kvp.Value.Type == BuildingType.Castle)
                {
                    position = kvp.Value.Position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        /// <summary>
        /// AI(자기 팀) 성채의 위치를 찾는다. 없으면 (0,0) 폴백.
        /// </summary>
        private HexCoord FindAiCastlePosition()
        {
            return TryFindCastlePosition(AiTeam, out HexCoord position)
                ? position
                : new HexCoord(0, 0);
        }

        // ====================================================================
        // 매 프레임 Tick
        // ====================================================================

        /// <summary>
        /// 매 프레임 GameBootstrapper.Update()에서 호출.
        /// 빌드오더 → MiningPost 트랙 → 반응 시스템 순으로 갱신한다.
        /// </summary>
        /// <param name="deltaTime">직전 프레임과의 시간 간격(초).</param>
        public void Tick(float deltaTime)
        {
            TickBuildOrder(deltaTime);
            TickMineTrack(deltaTime);
            TickProductionRetry(deltaTime);
            TickExpensiveReserve(deltaTime);
            TickRallyMaintenance(deltaTime);
            TickSkill(deltaTime);
            TickReactionSystem(deltaTime);

            // 쿨다운 감소 (음수로 내려가도 무방 — 0 이하면 사용 가능으로 판정).
            if (_r1CooldownTimer > 0f) _r1CooldownTimer -= deltaTime;
            if (_r2CooldownTimer > 0f) _r2CooldownTimer -= deltaTime;
        }

        // ====================================================================
        // 빌드오더 실행 (규칙 6~11, 21~22)
        // ====================================================================

        /// <summary>
        /// 빌드오더 타이머를 진행하고, 현재 항목의 대기 시간이 지나면 실행을 시도한다.
        /// 실패하면 retryInterval 대기 후 재시도(규칙 21). Phase 스킵 없음(규칙 8).
        /// </summary>
        private void TickBuildOrder(float deltaTime)
        {
            if (_buildOrderComplete) return;

            // 현재 Phase의 항목 리스트.
            List<BuildOrderStep> phase = _phases[_currentPhaseIndex];

            // 빈 Phase면 즉시 다음 Phase로.
            if (_currentStepIndex >= phase.Count)
            {
                AdvancePhase();
                return;
            }

            BuildOrderStep step = phase[_currentStepIndex];

            // 재시도 대기 중이면 retryTimer만 소진.
            if (_retryTimer > 0f)
            {
                _retryTimer -= deltaTime;
                return;
            }

            // 대기 시간 누적.
            _stepTimer += deltaTime;
            if (_stepTimer < step.GetDelaySeconds(_difficulty))
                return;

            // 실행 시도.
            bool success = ExecuteStep(step);
            if (success)
            {
                AdvanceStep();
            }
            else
            {
                // 실패 → retryInterval 대기 후 재시도 (규칙 21).
                _retryTimer = _params.retryInterval;
            }
        }

        /// <summary>
        /// 현재 항목 인덱스를 다음으로 진행. Phase 끝이면 Phase를 넘긴다.
        /// 항목/Phase 전환 시 타이머와 1회성 플래그를 초기화한다.
        /// </summary>
        private void AdvanceStep()
        {
            _currentStepIndex++;
            _stepTimer = 0f;
            _retryTimer = 0f;
            _cancelTriedThisStep = false;

            if (_currentStepIndex >= _phases[_currentPhaseIndex].Count)
                AdvancePhase();
        }

        /// <summary>
        /// 다음 Phase로 진행. Phase 2/4 진입 시 MiningPost 병행 트랙을 활성화한다(규칙 27).
        /// 마지막 Phase를 넘기면 빌드오더 완료.
        /// </summary>
        private void AdvancePhase()
        {
            _currentPhaseIndex++;
            _currentStepIndex = 0;
            _stepTimer = 0f;
            _retryTimer = 0f;
            _cancelTriedThisStep = false;

            if (_currentPhaseIndex >= _phases.Count)
            {
                _buildOrderComplete = true;
                return;
            }

            // Phase 2(인덱스 1) 진입 → 첫 금광 트랙 시작.
            if (_currentPhaseIndex == 1)
                ActivatePhase2MineTrack();

            // Phase 4(인덱스 3) 진입 → 두 번째 금광 트랙 시작.
            if (_currentPhaseIndex == 3)
                ActivatePhase4MineTrack();
        }

        /// <summary>
        /// 빌드오더 한 항목을 실행한다.
        /// 성공 시 true. 골드 부족/타일 없음 등으로 실패하면 false(재시도 대상).
        /// </summary>
        private bool ExecuteStep(BuildOrderStep step)
        {
            switch (step.actionType)
            {
                case AIActionType.PlaceBuilding:
                    return ExecutePlaceBuilding(step);
                case AIActionType.UpgradeBuilding:
                    return ExecuteUpgradeBuilding(step);
                case AIActionType.StartProduction:
                    return ExecuteStartProduction(step);
                case AIActionType.StartResearch:
                    return ExecuteStartResearch(step);
                default:
                    return true; // 알 수 없는 액션은 건너뜀(스킵으로 처리)
            }
        }

        /// <summary>
        /// [Phase 5] 연구소 강화 착수 항목 실행. AI가 보유한 연구소에서 지정 트랙을 1레벨 연구한다.
        ///
        /// 성공 조건: 살아있는 AI 소유 연구소가 존재 + 트랙이 연구 가능(최대레벨 미만·진행중 아님) + 골드 충분.
        /// 하나라도 안 되면 false를 반환하여 재시도 대상으로 둔다(예: 연구소 건설 완료 전이면 다음 틱 재시도).
        /// _upgrade 미주입(연구 미도입 빌드)이면 조용히 성공 처리하여 스텝을 넘긴다(하위호환).
        /// </summary>
        private bool ExecuteStartResearch(BuildOrderStep step)
        {
            // 연구 시스템 미주입 빌드에서는 스텝을 소비만 하고 넘어간다(막힘 방지).
            if (_upgrade == null) return true;

            // AI 소유의 살아있는 연구소를 찾는다(연구는 연구소 종속이 아니지만, 취소·환불 기준으로 Id를 기록).
            int labId = FindOwnedResearchLabId();
            if (labId < 0) return false; // 연구소가 아직 없음 → 다음 틱 재시도(선행 PlaceBuilding 필요).

            // 트랙이 연구 가능한지(최대레벨/진행중) + 골드 충분 여부 사전 확인 → 착수.
            if (!_upgrade.CanResearch(AiTeam, step.upgradeGroup, step.upgradeStat)) return true; // 이미 진행중/완료면 스텝 소비.

            int cost = _upgrade.GetNextLevelCost(AiTeam, step.upgradeGroup, step.upgradeStat);
            if (cost < 0) return true;                         // 최대 레벨 → 스텝 소비.
            if (!_resource.CanAfford(AiTeam, cost)) return false; // 골드 부족 → 재시도.

            // 착수(내부에서 골드 검증·차감·타이머 시작). 싱글플레이 서버 권위 흐름과 동일.
            return _upgrade.TryStartResearch(AiTeam, step.upgradeGroup, step.upgradeStat, labId, _resource);
        }

        /// <summary>
        /// AI(Red) 소유의 살아있는 연구소(BuildingType.Research) 하나의 Id를 반환한다. 없으면 -1.
        /// </summary>
        private int FindOwnedResearchLabId()
        {
            foreach (var kvp in _buildingPlacement.Buildings)
            {
                BuildingData b = kvp.Value;
                if (b == null) continue;
                if (b.Team != AiTeam) continue;
                if (b.Type != BuildingType.Research) continue;
                if (!b.IsAlive) continue;
                return b.Id;
            }
            return -1;
        }

        /// <summary>
        /// 건물 배치 항목 실행. BFS로 배치 타일을 찾아 PlaceBuilding을 호출한다(규칙 26).
        /// 골드 부족 시 규칙 22(수동 생산 취소 1회) 적용 후 실패 반환.
        /// </summary>
        private bool ExecutePlaceBuilding(BuildOrderStep step)
        {
            int cost = BuildingStats.GetGoldCost(step.buildingType, GameRaceForAi());

            // 골드 부족 → 규칙 22: 수동 생산 1개 취소 1회 시도 후 실패 처리.
            if (!_resource.CanAfford(AiTeam, cost))
            {
                TryCancelOneManualProduction();
                return false;
            }

            HexCoord? tile = FindPlacementTile();
            if (!tile.HasValue)
                return false; // 타일 없음 → 대기 후 재시도 (규칙 24)

            BuildingData placed = _buildingPlacement.PlaceBuilding(
                step.buildingType, AiTeam, tile.Value, GameRaceForAi());
            if (placed == null)
                return false;

            // 건설 값은 사람과 똑같이 낸다(사람: BuildingPlacementUI.PlaceAndClose, NetworkBuildingController).
            // PlaceBuilding 은 골드를 건드리지 않으므로, 성공한 뒤 부른 쪽인 여기서 딱 한 번 뺀다.
            _resource.SpendGold(AiTeam, cost);

            // 생산 건물이면 라인-배럭 매핑 등록 + ProductionState 등록.
            if (BuildingTypeHelper.IsProductionBuilding(placed.Type))
            {
                _lineBarracks[step.targetBuildingLine] = placed.Id;
                _unitProduction.RegisterBarracks(placed);
                // 새 라인도 현재 랠리 의도(광산 경유 등)를 따르게 한다.
                ApplyRallyIntent(placed.Id);
            }
            return true;
        }

        /// <summary>
        /// 건물 업그레이드 항목 실행. 라인의 현재 배럭을 다음 단계로 업그레이드한다.
        /// 업그레이드 후 새 Id로 라인 매핑과 연속 생산 매핑을 갱신한다.
        /// </summary>
        private bool ExecuteUpgradeBuilding(BuildOrderStep step)
        {
            // 라인에 등록된 배럭이 없으면 (앞선 PlaceBuilding 미완료) 실패 → 재시도.
            if (!_lineBarracks.TryGetValue(step.targetBuildingLine, out int oldId))
                return false;

            BuildingData old = _buildingPlacement.GetBuilding(oldId);
            if (old == null)
                return false;

            // 업그레이드 비용 검증 (규칙 22 — 골드 부족 시 취소 1회 시도).
            int upgradeCost = BuildingStats.GetUpgradeCost(old.Type);
            if (!_resource.CanAfford(AiTeam, upgradeCost))
            {
                TryCancelOneManualProduction();
                return false;
            }

            // 골드 차감은 UseCase 외부 책임(GameSystemRules — UpgradeBuilding 검증은 호출자).
            // AI는 직접 골드를 차감한 뒤 도메인 업그레이드를 실행한다.
            if (!_resource.SpendGold(AiTeam, upgradeCost))
                return false;

            BuildingData upgraded = _buildingPlacement.UpgradeBuilding(oldId, GameRaceForAi());
            if (upgraded == null)
            {
                // 업그레이드 실패 시 차감한 골드 환불.
                _resource.AddGold(AiTeam, upgradeCost);
                return false;
            }

            // 배럭 Id가 바뀌었으므로 생산 상태/매핑을 새 Id로 이전한다.
            MigrateBarracksId(oldId, upgraded);
            _lineBarracks[step.targetBuildingLine] = upgraded.Id;
            return true;
        }

        /// <summary>
        /// 유닛 생산 시작 항목 실행 (규칙 12).
        /// 라인의 배럭에 _lineProduction을 기록하고 EnqueueUnit으로 1회 시드한다.
        /// 시드가 골드 부족으로 실패해도 매핑은 남으므로, 다음 골드 확보 시점에
        /// OnUnitProduced 콜백 또는 R1이 다시 큐를 채운다 → 시드 자체는 성공으로 간주.
        /// </summary>
        private bool ExecuteStartProduction(BuildOrderStep step)
        {
            if (!_lineBarracks.TryGetValue(step.targetBuildingLine, out int barracksId))
                return false; // 해당 라인 배럭이 아직 없음 → 재시도

            // 라인의 연속 생산 패턴 등록/갱신. 패턴이 없으면 unitType 1종 고정.
            var pattern = step.pattern != null && step.pattern.Count > 0
                ? step.pattern
                : new List<UnitType> { step.unitType };
            var line = new LineProduction(pattern);
            _lineProduction[barracksId] = line;

            // 초기 큐 시드 (성공 여부와 무관하게 매핑은 유지된다).
            if (_unitProduction.EnqueueUnit(barracksId, line.Peek()))
                line.Advance();
            return true;
        }

        // 이 비용 이상의 패턴 선두 유닛(2티어 이상/공성/정예)은 싼 유닛으로 건너뛰지 않고
        // 골드를 모아 생산한다. 연속 생산이 수입을 전부 소진해 800골드 공성 유닛이
        // 영원히 생산되지 않던 문제(밸런싱 4라운드 Tank/Inferno/Torrent 0기) 대응.
        private const int ExpensiveUnitReserveCost = 200;

        // 예약 시간 상한: 비싼 선두 저축이 이 시간(초)을 넘기면 싼 생산을 잠시 허용해
        // 전장이 비는 교착(5라운드 약한 컨셉 생산 붕괴)을 막는다.
        private const float ExpensiveReserveMaxBlockSec = 20f;
        private const float ExpensiveReserveReleaseSec = 5f;
        private float _expensiveReserveBlockTimer;
        private float _expensiveReserveReleaseTimer;

        /// <summary>
        /// 패턴의 다음 유닛을 enqueue 시도한다. 성공하면 패턴을 진행시킨다.
        /// 골드 예약(ShouldReserveGoldForNextStep) 중이면 시도하지 않는다.
        /// </summary>
        private bool TryEnqueuePatternUnit(int barracksId, LineProduction line)
        {
            // 비싼 선두 유닛을 살 골드가 없으면 뒤의 싼 유닛으로 건너뛰지 않고 대기한다.
            // 다른 라인의 싼 생산도 ShouldReserveForExpensiveHead로 함께 멈춰 골드를 모은다.
            int headCost = UnitProductionStats.GetGoldCost(line.Peek());
            if (headCost >= ExpensiveUnitReserveCost
                && _resource.GetGold(AiTeam) < headCost)
                return false;

            // 패턴 선두가 비싸서 못 사면 뒤의 싼 유닛으로 건너뛰어
            // 라인이 통째로 멈추지 않게 한다. 골드 예약 판정은 유닛별로 적용한다.
            for (int offset = 0; offset < line.Count; offset++)
            {
                UnitType type = line.PeekAt(offset);
                if (ShouldReserveGoldForNextStep(type)) continue;
                if (ShouldReserveForExpensiveHead(type)) continue;
                if (_resource.GetGold(AiTeam) < UnitProductionStats.GetGoldCost(type))
                    continue;
                if (!_unitProduction.EnqueueUnit(barracksId, type)) return false;
                line.AdvancePast(offset);
                return true;
            }
            return false;
        }

        // ====================================================================
        // 연속 생산 콜백 (규칙 12)
        // ====================================================================

        /// <summary>
        /// 유닛 생산 완료 시 호출. Red 팀 유닛이고 해당 배럭에 연속 생산 타입이 등록돼 있으면
        /// 즉시 같은 타입을 다시 EnqueueUnit하여 생산을 끊김 없이 유지한다.
        /// </summary>
        private void OnUnitProduced(UnitProducedEvent e)
        {
            // 다른 팀(플레이어) 유닛이거나 배럭 미지정(-1)이면 무시.
            if (e.Unit == null || e.Unit.Team != AiTeam) return;
            if (e.BarracksId < 0) return;

            if (_lineProduction.TryGetValue(e.BarracksId, out LineProduction line))
            {
                // 기한이 된 비싼 빌드 스텝을 위해 골드를 모으는 중이면 생산을 잠시 미룬다.
                // 큐가 비어도 TickProductionRetry가 스텝 실행 후 다시 채운다.
                TryEnqueuePatternUnit(e.BarracksId, line);
            }
        }

        /// <summary>
        /// 생산 큐 재시도. enqueue 실패(골드 부족 등)로 큐가 비면 완료 콜백이
        /// 오지 않아 생산이 영구히 멈출 수 있으므로, 2초마다 빈 큐를 다시 채운다.
        /// </summary>
        private void TickProductionRetry(float deltaTime)
        {
            if (_lineProduction.Count == 0) return;
            _productionRetryTimer += deltaTime;
            if (_productionRetryTimer < 2f) return;
            _productionRetryTimer = 0f;

            foreach (var kvp in _lineProduction)
            {
                ProductionState state = _unitProduction.GetState(kvp.Key);
                if (state == null) continue;
                // 대기 큐가 비어 있을 때만 채운다(생산 중 항목 뒤에 1개 예약 유지).
                if (state.PendingQueue.Count > 0) continue;
                TryEnqueuePatternUnit(kvp.Key, kvp.Value);
            }
        }

        /// <summary>
        /// 어느 라인의 패턴 선두가 비싼 유닛(공성/정예)인데 아직 살 골드가 없으면,
        /// 싼 유닛 생산으로 골드를 소진하지 않도록 예약을 건다.
        /// 배럭이 파괴된 라인은 제외한다(영구 예약 교착 방지).
        /// </summary>
        private bool ShouldReserveForExpensiveHead(UnitType unitType)
        {
            int unitCost = UnitProductionStats.GetGoldCost(unitType);
            if (unitCost >= ExpensiveUnitReserveCost) return false;
            // 예약 시간 상한을 넘긴 해제 창에서는 싼 생산을 허용한다.
            if (_expensiveReserveReleaseTimer > 0f) return false;

            int gold = _resource.GetGold(AiTeam);
            foreach (var kvp in _lineProduction)
            {
                BuildingData barracks = _buildingPlacement.GetBuilding(kvp.Key);
                if (barracks == null || !barracks.IsAlive) continue;

                int headCost = UnitProductionStats.GetGoldCost(kvp.Value.Peek());
                if (headCost >= ExpensiveUnitReserveCost
                    && gold < headCost
                    && gold - unitCost < headCost)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 비싼 선두 예약이 싼 생산을 막은 시간을 누적하고, 상한(20초)을 넘기면
        /// 5초간 예약을 해제해 싼 유닛이 전장에 나갈 수 있게 한다.
        /// 비싼 선두를 살 수 있게 되면 타이머를 리셋한다.
        /// </summary>
        private void TickExpensiveReserve(float deltaTime)
        {
            if (_expensiveReserveReleaseTimer > 0f)
            {
                _expensiveReserveReleaseTimer -= deltaTime;
                if (_expensiveReserveReleaseTimer <= 0f)
                    _expensiveReserveBlockTimer = 0f;
                return;
            }
            if (!HasUnaffordableExpensiveHead())
            {
                _expensiveReserveBlockTimer = 0f;
                return;
            }
            _expensiveReserveBlockTimer += deltaTime;
            if (_expensiveReserveBlockTimer >= ExpensiveReserveMaxBlockSec)
                _expensiveReserveReleaseTimer = ExpensiveReserveReleaseSec;
        }

        /// <summary>어느 라인이든 비싼 선두 유닛을 아직 살 골드가 없는지 판정한다.</summary>
        private bool HasUnaffordableExpensiveHead()
        {
            int gold = _resource.GetGold(AiTeam);
            foreach (var kvp in _lineProduction)
            {
                BuildingData barracks = _buildingPlacement.GetBuilding(kvp.Key);
                if (barracks == null || !barracks.IsAlive) continue;
                int headCost = UnitProductionStats.GetGoldCost(kvp.Value.Peek());
                if (headCost >= ExpensiveUnitReserveCost && gold < headCost)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 기한이 된 빌드 스텝(건물/업그레이드/연구) 비용을 모으는 동안
        /// 생산 enqueue를 미뤄야 하는지 판정한다.
        /// 시작 골드가 200~700으로 낮아 연속 생산이 수입을 전부 소진하면
        /// 비싼 스텝이 영원히 실행되지 않으므로, 스텝 기한 도달 후에만
        /// "enqueue하면 스텝 비용 아래로 떨어지는" 경우를 막는다.
        /// 골드가 비용+유닛값을 넘으면(타일 없음 등 다른 사유로 막힌 경우)
        /// 생산을 재개해 교착을 피한다.
        /// </summary>
        private bool ShouldReserveGoldForNextStep(UnitType unitType)
        {
            if (_buildOrderComplete) return false;
            List<BuildOrderStep> phase = _phases[_currentPhaseIndex];
            if (_currentStepIndex >= phase.Count) return false;

            BuildOrderStep step = phase[_currentStepIndex];
            bool due = _retryTimer > 0f
                       || _stepTimer >= step.GetDelaySeconds(_difficulty);
            if (!due) return false;

            int stepCost = NextStepGoldCost(step);
            if (stepCost <= 0) return false;

            int unitCost = UnitProductionStats.GetGoldCost(unitType);
            return _resource.GetGold(AiTeam) < stepCost + unitCost;
        }

        /// <summary>빌드 스텝 실행에 필요한 골드. 골드가 들지 않는 스텝은 0.</summary>
        private int NextStepGoldCost(BuildOrderStep step)
        {
            switch (step.actionType)
            {
                case AIActionType.PlaceBuilding:
                    return BuildingStats.GetGoldCost(step.buildingType, GameRaceForAi());
                case AIActionType.UpgradeBuilding:
                    if (_lineBarracks.TryGetValue(step.targetBuildingLine, out int barracksId))
                    {
                        BuildingData old = _buildingPlacement.GetBuilding(barracksId);
                        if (old != null) return BuildingStats.GetUpgradeCost(old.Type);
                    }
                    return 0;
                case AIActionType.StartResearch:
                    if (_upgrade == null) return 0;
                    int cost = _upgrade.GetNextLevelCost(AiTeam, step.upgradeGroup, step.upgradeStat);
                    return cost > 0 ? cost : 0;
                default:
                    return 0;
            }
        }

        // ====================================================================
        // MiningPost 파괴 감지 (규칙 R3)
        // ====================================================================

        /// <summary>
        /// 건물 파괴 시 호출. AI 소유 MiningPost가 파괴되면 해당 Phase 트랙을 재활성화하여
        /// 금광을 다시 점령하도록 한다.
        /// </summary>
        private void OnBuildingDied(BuildingDiedEvent e)
        {
            BuildingData b = e.Building;
            if (b == null || b.Team != AiTeam || b.Type != BuildingType.MiningPost) return;

            // 어느 트랙의 타겟이 파괴됐는지 확인하여 그 트랙만 재활성화.
            // 재점령 행군을 위해 랠리 의도도 그 광산으로 되돌린다.
            if (_hasPhase2Target && b.Position == _phase2TargetMine)
            {
                _isPhase2MineTrackActive = true;
                SetRallyToMine(_phase2TargetMine);
            }
            else if (_hasPhase4Target && b.Position == _phase4TargetMine)
            {
                _isPhase4MineTrackActive = true;
                SetRallyToMine(_phase4TargetMine);
            }
        }

        // ====================================================================
        // MiningPost 병행 트랙 (규칙 27)
        // ====================================================================

        /// <summary>
        /// Phase 2 금광 트랙을 활성화하고, 가장 가까운 미점령 금광을 타겟으로 정한다.
        /// 모든 생산 건물에 랠리포인트를 설정해 유닛이 금광 방향으로 행군하게 한다.
        /// </summary>
        private void ActivatePhase2MineTrack()
        {
            HexCoord? target = SelectUncapturedMine();
            if (!target.HasValue) return;

            _phase2TargetMine = target.Value;
            _hasPhase2Target = true;
            _isPhase2MineTrackActive = true;

            SetRallyToMine(_phase2TargetMine);
        }

        /// <summary>
        /// Phase 4 금광 트랙을 활성화하고, Phase 2와 다른 미점령 금광을 타겟으로 정한다.
        /// </summary>
        private void ActivatePhase4MineTrack()
        {
            HexCoord? target = SelectUncapturedMine();
            if (!target.HasValue) return;

            _phase4TargetMine = target.Value;
            _hasPhase4Target = true;
            _isPhase4MineTrackActive = true;

            SetRallyToMine(_phase4TargetMine);
        }

        /// <summary>
        /// 활성화된 트랙이 있으면 mineCheckInterval마다 PlaceMiningPost를 시도한다.
        /// 성공하면 랠리포인트를 해제하고 트랙을 비활성화한다.
        /// </summary>
        private void TickMineTrack(float deltaTime)
        {
            if (!_isPhase2MineTrackActive && !_isPhase4MineTrackActive) return;

            _mineTrackTimer += deltaTime;
            if (_mineTrackTimer < _params.mineCheckInterval) return;
            _mineTrackTimer = 0f;

            if (_isPhase2MineTrackActive && _hasPhase2Target)
                TickOneMineTrack(ref _phase2TargetMine, ref _hasPhase2Target,
                    ref _isPhase2MineTrackActive);

            if (_isPhase4MineTrackActive && _hasPhase4Target)
                TickOneMineTrack(ref _phase4TargetMine, ref _hasPhase4Target,
                    ref _isPhase4MineTrackActive);
        }

        /// <summary>
        /// 한 트랙의 점령 시도. 상대가 먼저 채굴소를 세운 광산이면
        /// 다음 미점령 광산으로 타겟을 바꾸고 랠리 의도도 그쪽으로 옮긴다.
        /// </summary>
        private void TickOneMineTrack(ref HexCoord target, ref bool hasTarget,
            ref bool trackActive)
        {
            int result = TryCaptureMine(target);
            if (result == 0) return; // 아직 점령 전 — 다음 주기 재시도

            if (result == 2)
            {
                // 상대 점유 → 재선정. 다른 트랙 타겟과 겹치지 않게 먼저 비운다.
                hasTarget = false;
                HexCoord? next = SelectUncapturedMine();
                if (next.HasValue)
                {
                    target = next.Value;
                    hasTarget = true;
                    SetRallyToMine(target);
                    return;
                }
                // 남은 광산이 없으면 트랙 종료.
            }

            trackActive = false;
            // 다른 트랙이 아직 활성이면 그 타겟 랠리를 유지하고, 아니면 해제한다.
            if (_isPhase2MineTrackActive && _hasPhase2Target)
                SetRallyToMine(_phase2TargetMine);
            else if (_isPhase4MineTrackActive && _hasPhase4Target)
                SetRallyToMine(_phase4TargetMine);
            else
                ClearAllRally();
        }

        /// <summary>
        /// 지정 금광에 MiningPost 배치를 시도한다.
        /// 반환: 0=아직 점령 전이거나 골드 부족(재시도), 1=점령 완료, 2=상대 점유(재선정 필요).
        /// 채굴소 값도 사람과 똑같이 낸다. 모자라면 짓지 않고 다음 주기(mineCheckInterval)에 다시 본다.
        /// </summary>
        private int TryCaptureMine(HexCoord mine)
        {
            BuildingData existing = _buildingPlacement.GetBuildingAt(mine);
            if (existing != null && existing.Type == BuildingType.MiningPost)
            {
                if (existing.Team == AiTeam) return 1;
                if (existing.Team == OpponentTeam) return 2;
            }

            RaceId race = GameRaceForAi();
            int cost = BuildingStats.GetGoldCost(BuildingType.MiningPost, race);
            if (!_resource.CanAfford(AiTeam, cost))
            {
                // 땅은 준비됐는데 골드만 모자란 경우를 따로 센다(측정 도구가 읽는 기록용, 동작에는 영향 없음).
                if (_buildingPlacement.CanPlaceMiningPost(mine, AiTeam)) MineGoldWaits++;
                return 0;
            }

            BuildingData placed = _buildingPlacement.PlaceMiningPost(AiTeam, mine, race);
            if (placed == null) return 0; // 인접 타일 미점령 → 유닛들이 계속 행군하며 자연 점령을 기다린다.
            _resource.SpendGold(AiTeam, cost);
            return 1;
        }

        /// <summary>
        /// AI MiningPost가 아직 없는 금광 중 Red 성채에 가장 가까운 것을 선택한다.
        /// _mineTiles는 이미 성채 거리순 정렬되어 있으므로 앞에서부터 첫 미점령 금광을 고른다.
        /// 이미 다른 트랙이 노리는 타겟은 제외한다.
        /// </summary>
        private HexCoord? SelectUncapturedMine()
        {
            EnsureMineTilesSorted();
            foreach (var mine in _mineTiles)
            {
                // 다른 트랙이 이미 노리는 금광은 제외 (Phase 2/4가 서로 다른 금광을 점령하도록).
                if (_hasPhase2Target && mine == _phase2TargetMine) continue;
                if (_hasPhase4Target && mine == _phase4TargetMine) continue;

                BuildingData b = _buildingPlacement.GetBuildingAt(mine);
                // 채굴소가 이미 있는 광산은 제외한다(자기 것·상대 것 모두).
                // 상대 채굴소를 노리는 것은 점령이 아니라 파괴가 필요해 트랙 목적과 다르다.
                if (b != null && b.Type == BuildingType.MiningPost) continue;

                return mine;
            }
            return null;
        }

        /// <summary>
        /// AI의 모든 생산 건물에 지정 금광을 랠리포인트로 설정한다.
        /// 유닛이 금광 방향으로 행군하며 인접 타일을 점령하도록 유도한다(규칙 27).
        /// </summary>
        private void SetRallyToMine(HexCoord mine)
        {
            _rallyIntent = mine;
            ApplyEffectiveRallyToAll();
        }

        /// <summary>
        /// 광산 트랙 랠리 의도를 해제한다. 컨셉 랠리가 있으면 그쪽으로 돌아간다.
        /// </summary>
        private void ClearAllRally()
        {
            _rallyIntent = null;
            ApplyEffectiveRallyToAll();
        }

        /// <summary>
        /// 현재 유효 랠리 = 광산 트랙 의도(활성 시) 우선, 없으면 컨셉 랠리.
        /// </summary>
        private HexCoord? EffectiveRally()
        {
            return _rallyIntent ?? ResolveConceptRally();
        }

        /// <summary>유효 랠리를 모든 생산 건물에 적용하고 변경 감지 기준을 갱신한다.</summary>
        private void ApplyEffectiveRallyToAll()
        {
            HexCoord? effective = EffectiveRally();
            foreach (var barracksId in CollectAiBarracksIds())
                ApplyRallyValue(barracksId, effective);
            _lastAppliedRally = effective;
            _rallyAppliedOnce = true;
        }

        private void ApplyRallyValue(int barracksId, HexCoord? rally)
        {
            if (rally.HasValue)
                _unitProduction.SetRallyPoint(barracksId, rally.Value);
            else
                _unitProduction.ClearRallyPoint(barracksId);
        }

        /// <summary>
        /// 현재 유효 랠리를 한 생산 건물에 적용한다.
        /// 새 라인 건설·업그레이드 직후 호출해 의도가 끊기지 않게 한다.
        /// 의도가 없으면 기존 랠리를 해제한다(업그레이드 자동 복원된 옛 랠리 포함).
        /// </summary>
        private void ApplyRallyIntent(int barracksId)
        {
            ApplyRallyValue(barracksId, EffectiveRally());
        }

        /// <summary>
        /// 컨셉 랠리 경유지를 현재 맵 상태에서 계산한다.
        /// 광산 점유 상태가 바뀌면 경유지도 바뀌므로 고정하지 않고 매번 계산한다
        /// (TickRallyMaintenance가 변경을 감지해 재적용).
        /// </summary>
        private HexCoord? ResolveConceptRally()
        {
            switch (_rallyMode)
            {
                case AIRallyMode.OwnMine:
                    EnsureMineTilesSorted();
                    return _mineTiles.Count > 0 ? _mineTiles[0] : (HexCoord?)null;

                case AIRallyMode.ExpansionMine:
                {
                    EnsureMineTilesSorted();
                    foreach (var mine in _mineTiles)
                    {
                        BuildingData b = _buildingPlacement.GetBuildingAt(mine);
                        if (b == null || b.Type != BuildingType.MiningPost)
                            return mine;
                    }
                    return _mineTiles.Count > 0 ? _mineTiles[0] : (HexCoord?)null;
                }

                case AIRallyMode.OpponentMine:
                {
                    if (!TryFindCastlePosition(OpponentTeam, out HexCoord opponentCastle))
                        return null;
                    HexCoord? best = null;
                    int bestDistance = int.MaxValue;
                    foreach (var mine in _mineTiles)
                    {
                        int d = HexCoord.Distance(mine, opponentCastle);
                        if (d < bestDistance
                            || (d == bestDistance && best.HasValue
                                && HexDirectionExtensions.CompareTeamRelative(
                                       AiTeam, mine, best.Value) < 0))
                        {
                            best = mine;
                            bestDistance = d;
                        }
                    }
                    return best;
                }

                case AIRallyMode.Center:
                {
                    if (!TryFindCastlePosition(AiTeam, out HexCoord ownCastle)) return null;
                    if (!TryFindCastlePosition(OpponentTeam, out HexCoord opponentCastle)) return null;
                    var center = new HexCoord(
                        (ownCastle.Q + opponentCastle.Q) / 2,
                        (ownCastle.R + opponentCastle.R) / 2);
                    return FindRallyableNear(center);
                }

                default:
                    return null;
            }
        }

        /// <summary>
        /// 랠리를 꽂을 수 있는 가장 가까운 타일을 찾는다(중심이 막힌 타일인 경우 대비).
        /// BFS로 반경 3까지 탐색하고, 없으면 null(직행).
        /// </summary>
        private HexCoord? FindRallyableNear(HexCoord center)
        {
            if (_unitProduction.CanSetRallyPointAt(center)) return center;
            if (_grid == null) return null;

            var visited = new HashSet<HexCoord> { center };
            var queue = new Queue<(HexCoord coord, int depth)>();
            queue.Enqueue((center, 0));
            while (queue.Count > 0)
            {
                var (current, depth) = queue.Dequeue();
                if (depth >= 3) continue;
                // 이웃 탐색 순서는 팀 상대 방향 순서(Blue NE부터, Red SW부터).
                // 절대 순서를 쓰면 회전 대칭 위치에서도 진영마다 다른 타일이 뽑힌다.
                for (int order = 0; order < HexDirectionExtensions.Count; order++)
                {
                    HexCoord nc = HexDirectionExtensions
                        .DirectionForTeamOrder(AiTeam, order).Neighbor(current);
                    if (_grid.GetTile(nc) == null) continue;
                    if (!visited.Add(nc)) continue;
                    if (_unitProduction.CanSetRallyPointAt(nc)) return nc;
                    queue.Enqueue((nc, depth + 1));
                }
            }
            return null;
        }

        /// <summary>
        /// 유효 랠리가 바뀌었으면(광산 점유 변화·성 배치 완료 등) 전 건물에 재적용한다.
        /// 5초 폴링이라 매 프레임 비용은 없다.
        /// </summary>
        private void TickRallyMaintenance(float deltaTime)
        {
            _rallyTimer += deltaTime;
            if (_rallyTimer < 5f) return;
            _rallyTimer = 0f;

            HexCoord? effective = EffectiveRally();
            if (_rallyAppliedOnce && effective.Equals(_lastAppliedRally)) return;
            ApplyEffectiveRallyToAll();
        }

        // ====================================================================
        // 스킬 사용
        // ====================================================================

        /// <summary>
        /// 1초마다 스킬 사용을 판단한다.
        /// - HealShrine이 있으면 MistShrine 자동 모드를 켠다.
        /// - 쿨다운이 돈 스킬 건물마다 컨셉 우선순위 순서로 발동을 시도한다.
        ///   건물별 글로벌 쿨다운이라 건물당 한 번에 하나만 나가며,
        ///   같은 틱에 건물 여러 개가 같은 슬롯을 중복 발동하지 않게 막는다.
        /// </summary>
        private void TickSkill(float deltaTime)
        {
            if (_skillActivation == null && _mistShrine == null) return;
            _skillTimer += deltaTime;
            if (_skillTimer < 1f) return;
            _skillTimer = 0f;

            // MistShrine 자동 모드 — 신전이 새로 지어질 때마다 켜준다.
            if (_mistShrine != null)
            {
                foreach (var kvp in _buildingPlacement.Buildings)
                {
                    BuildingData b = kvp.Value;
                    if (b.Team != AiTeam || b.Type != BuildingType.HealShrine || !b.IsAlive)
                        continue;
                    if (!_mistShrine.GetAutoMode(b.Id))
                        _mistShrine.SetAutoMode(b.Id, true);
                }
            }

            if (_skillActivation == null || _hexMapper == null) return;

            // 쿨다운이 돈 자기 스킬 건물 수집(Id 순 — 결정적 순서).
            var readyBuildings = new List<BuildingData>();
            foreach (var kvp in _buildingPlacement.Buildings)
            {
                BuildingData b = kvp.Value;
                if (b.Team != AiTeam || !b.IsAlive) continue;
                if (b.Type != BuildingType.FlightFacility
                    && b.Type != BuildingType.MagicBuilding) continue;
                if (_skillActivation.GetCooldownRemaining(b.Id) > 0f) continue;
                readyBuildings.Add(b);
            }
            if (readyBuildings.Count == 0) return;
            readyBuildings.Sort((a, b) => a.Id.CompareTo(b.Id));

            var usedSlots = new HashSet<int>();
            foreach (var building in readyBuildings)
            {
                foreach (int slot in SkillSlotOrder())
                {
                    if (usedSlots.Contains(slot)) continue;
                    SkillData skill = _skillActivation.FindSkillData(AiTeam, slot);
                    if (skill == null || !skill.IsAvailable) continue;
                    if (TryActivateSkill(building, slot, skill))
                    {
                        usedSlots.Add(slot);
                        break; // 글로벌 쿨다운 — 이 건물은 이번 틱에 여기까지
                    }
                }
            }
        }

        /// <summary>컨셉 우선순위 슬롯 순서. 비어 있으면 0→4.</summary>
        private IEnumerable<int> SkillSlotOrder()
        {
            if (_skillSlotPriority != null && _skillSlotPriority.Count > 0)
            {
                foreach (int slot in _skillSlotPriority)
                    if (slot >= 0 && slot <= 4) yield return slot;
            }
            else
            {
                for (int slot = 0; slot <= 4; slot++) yield return slot;
            }
        }

        /// <summary>
        /// 한 스킬의 발동 조건을 보고 발동한다. 조건이 안 맞으면 false(다음 슬롯 시도).
        /// 지점 조준: 반경 내 대상 유닛이 3기 이상 모인 가장 밀집한 지점.
        /// 즉시 버프: 아군 유닛 5기 이상일 때(초반 낭비 방지).
        /// </summary>
        private bool TryActivateSkill(BuildingData building, int slot, SkillData skill)
        {
            if (skill.AimType != SkillAimType.PointTarget)
            {
                if (CountAliveUnits(AiTeam) < 5) return false;
                return _skillActivation.Activate(building.Id, slot, null);
            }

            TeamId targetTeam = skill.TargetsAllies ? AiTeam : OpponentTeam;
            float radius = skill.Radius > 0f ? skill.Radius : 2f;
            if (!FindBestCluster(targetTeam, radius, 3, out Vector3 aim))
            {
                // 인간 EMP(슬롯 2)는 유닛 무리가 없어도 적 타워를 노린다.
                if (GameRaceForAi() == RaceId.Human && slot == 2
                    && FindEnemyTowerAim(out aim))
                {
                    return _skillActivation.Activate(
                        building.Id, slot, aim, AimDirectionFromCastle(aim));
                }
                return false;
            }

            return _skillActivation.Activate(
                building.Id, slot, aim, AimDirectionFromCastle(aim));
        }

        /// <summary>공습 등 방향 조준용 — 자기 성에서 조준점 방향.</summary>
        private Vector3 AimDirectionFromCastle(Vector3 aim)
        {
            Vector3 from = _hexMapper.HexToWorld(FindAiCastlePosition());
            Vector3 direction = aim - from;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction : Vector3.forward;
        }

        /// <summary>
        /// 지정 팀 유닛 중 반경 내 이웃이 가장 많은 무리의 중심을 찾는다.
        /// 최소 인원에 못 미치면 false. 동률이면 팀 상대 좌표(Blue Q→R 현행,
        /// Red 회전 좌표)가 작은 쪽을 골라 결정적으로 만든다. 절대 Q→R은
        /// 회전 대칭 위치의 무리 중 한쪽 진영에만 유리한 쪽을 고른다.
        /// 유닛 위치는 타일 좌표 기준이라 조준은 타일 중심 단위다.
        /// </summary>
        private bool FindBestCluster(TeamId team, float radius, int minCount, out Vector3 aim)
        {
            aim = default;
            var positions = new List<(HexCoord coord, Vector3 world)>();
            foreach (var kvp in _unitSpawn.Units)
            {
                UnitData unit = kvp.Value;
                if (unit.Team != team || !unit.IsAlive) continue;
                positions.Add((unit.Position, _hexMapper.HexToWorld(unit.Position)));
            }
            if (positions.Count < minCount) return false;

            float radiusSq = radius * radius;
            int bestCount = 0;
            HexCoord bestCoord = default;
            Vector3 bestAim = default;
            for (int i = 0; i < positions.Count; i++)
            {
                int count = 0;
                Vector3 sum = Vector3.zero;
                for (int j = 0; j < positions.Count; j++)
                {
                    Vector3 delta = positions[j].world - positions[i].world;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > radiusSq) continue;
                    count++;
                    sum += positions[j].world;
                }
                if (count < minCount) continue;
                bool better = count > bestCount
                    || (count == bestCount
                        && HexDirectionExtensions.CompareTeamRelative(
                               AiTeam, positions[i].coord, bestCoord) < 0);
                if (!better) continue;
                bestCount = count;
                bestCoord = positions[i].coord;
                bestAim = sum / count;
            }
            if (bestCount < minCount) return false;
            aim = bestAim;
            return true;
        }

        /// <summary>살아 있는 적 타워 하나의 위치를 조준점으로 반환한다(Id 최소).</summary>
        private bool FindEnemyTowerAim(out Vector3 aim)
        {
            aim = default;
            BuildingData best = null;
            foreach (var kvp in _buildingPlacement.Buildings)
            {
                BuildingData b = kvp.Value;
                if (b.Team != OpponentTeam || b.Type != BuildingType.AutoTower || !b.IsAlive)
                    continue;
                if (best == null || b.Id < best.Id) best = b;
            }
            if (best == null) return false;
            aim = _hexMapper.HexToWorld(best.Position);
            return true;
        }

        private int CountAliveUnits(TeamId team)
        {
            int count = 0;
            foreach (var kvp in _unitSpawn.Units)
                if (kvp.Value.Team == team && kvp.Value.IsAlive) count++;
            return count;
        }

        // ====================================================================
        // 반응 시스템 (규칙 13~20)
        // ====================================================================

        /// <summary>
        /// decisionInterval마다 R1 → R2 순으로 점검하고, 조건+쿨다운을 만족하는
        /// 첫 번째 규칙 하나만 실행한다(규칙 13~14). R3는 OnBuildingDied 콜백이 담당한다.
        /// </summary>
        private void TickReactionSystem(float deltaTime)
        {
            _decisionTimer += deltaTime;
            if (_decisionTimer < _params.decisionInterval) return;
            _decisionTimer = 0f;

            // R1: 유닛 수 열세 시 긴급 보충.
            if (_r1CooldownTimer <= 0f && TryReactionR1())
                return;

            // R2: 골드 과잉 시 빌드오더 가속.
            if (_r2CooldownTimer <= 0f && TryReactionR2())
                return;
        }

        /// <summary>
        /// 규칙 R1 — AI 유닛 수 &lt; 플레이어 유닛 수 × unitCountThreshold이면
        /// _lineProduction에 등록된 모든 배럭에 즉시 EnqueueUnit으로 긴급 보충(규칙 15~17).
        /// 실행하면 productionActivationCooldown 쿨다운을 걸고 true 반환.
        /// </summary>
        private bool TryReactionR1()
        {
            // 이전 팀별 전수 조회: int aiUnits = CountUnits(AiTeam);
            // 이전 팀별 전수 조회: int playerUnits = CountUnits(OpponentTeam);
            CountReactionUnits(out int aiUnits, out int playerUnits);

            if (aiUnits >= playerUnits * _params.unitCountThreshold)
                return false; // 열세 아님

            // 등록된 모든 라인 배럭에 한 개씩 긴급 보충.
            bool acted = false;
            foreach (var kvp in _lineProduction)
            {
                // 골드 예약/큐 가득 참이면 TryEnqueuePatternUnit이 false 반환(규칙 16).
                if (TryEnqueuePatternUnit(kvp.Key, kvp.Value))
                    acted = true;
            }

            // 보충을 시도했으면(매핑이 하나라도 있으면) 쿨다운을 건다.
            // 큐가 모두 가득 차 acted=false여도 쿨다운을 걸어 매 사이클 반복 점검을 막는다.
            if (_lineProduction.Count > 0)
            {
                _r1CooldownTimer = _params.productionActivationCooldown;
                return true;
            }

            return acted;
        }

        /// <summary>
        /// 규칙 R2 — AI 골드 ≥ goldExcessThreshold이고 빌드오더에 대기 항목이 남아있으며
        /// 그 항목의 delay 타이머가 아직 안 찼으면, stepTimer를 즉시 만료시켜 가속한다(규칙 18~20).
        /// 실행하면 buildOrderAccelCooldown 쿨다운을 걸고 true 반환.
        /// </summary>
        private bool TryReactionR2()
        {
            if (_buildOrderComplete) return false;

            // 골드 과잉 조건.
            if (_resource.GetGold(AiTeam) < _params.goldExcessThreshold) return false;

            // 현재 대기 중인 다음 항목이 존재해야 함.
            List<BuildOrderStep> phase = _phases[_currentPhaseIndex];
            if (_currentStepIndex >= phase.Count) return false;

            BuildOrderStep step = phase[_currentStepIndex];

            // delay 타이머가 아직 만료되지 않았고, 재시도 대기 중도 아닐 때만 가속 의미가 있다.
            if (_retryTimer > 0f) return false;
            if (_stepTimer >= step.GetDelaySeconds(_difficulty)) return false;

            // 타이머를 즉시 만료시켜 다음 TickBuildOrder에서 실행되게 한다.
            _stepTimer = step.GetDelaySeconds(_difficulty);

            _r2CooldownTimer = _params.buildOrderAccelCooldown;
            return true;
        }

        // ====================================================================
        // 건물 배치 타일 선택 — BFS (규칙 26)
        // ====================================================================

        // AI 컨트롤러 수명의 배치 탐색 임시 버퍼. 결과나 다른 컨트롤러와 공유하지 않는다.
        private HashSet<HexCoord> _placementReserved, _placementVisited;
        private Queue<HexCoord> _placementQueue;
        private List<HexTile> _placementNeighbors;
        private bool _placementScratchInUse;

        /// <summary>
        /// 자기 팀 성채에서 BFS로 가장 가까운 배치 가능 타일을 찾는다(규칙 26).
        /// 조건:
        ///   - 자기 팀 소유 + 일반 건물을 받아들이는 타일(HexTile.AcceptsGeneralBuilding=true)
        ///     🔴 이동 가능(IsWalkable)이 아니다. 건설 불가 타일(TileKind.NoBuild)은
        ///        이동은 되지만 일반 건설은 막아야 하므로 두 판정은 서로 다르다.
        ///        (2026-09-08 이전에는 IsWalkable 을 봐서 AI 가 빗금 타일에 건물을 지었다.)
        ///   - 기존 자기 팀 생산 건물의 인접 6타일이 아님 (스폰 블로킹 방지)
        /// 조건을 만족하는 첫 번째 타일을 반환. 없으면 null.
        /// </summary>
        private HexCoord? FindPlacementTile()
        {
            HexCoord start = FindAiCastlePosition();
            // 검색 중에는 이벤트를 발행하지 않는다. 예외적 재진입도 별도 local 버퍼로 격리한다.
            bool temporary = _placementScratchInUse;
            var reservedTiles = temporary ? new HashSet<HexCoord>() : (_placementReserved ??= new HashSet<HexCoord>());
            var visited = temporary ? new HashSet<HexCoord>() : (_placementVisited ??= new HashSet<HexCoord>());
            var queue = temporary ? new Queue<HexCoord>() : (_placementQueue ??= new Queue<HexCoord>());
            var neighbors = temporary ? new List<HexTile>(HexDirectionExtensions.Count)
                : (_placementNeighbors ??= new List<HexTile>(HexDirectionExtensions.Count));
            if (!temporary) _placementScratchInUse = true;
            try
            {
                // 기존 자기 팀 생산 건물의 인접 타일 집합 (제외 대상) 구성.
                // 이전 호출별 생성: var reservedTiles = new HashSet<HexCoord>();
                foreach (var kvp in _buildingPlacement.Buildings)
                {
                    BuildingData b = kvp.Value;
                    if (b.Team != AiTeam || !BuildingTypeHelper.IsProductionBuilding(b.Type)) continue;

                    // 이전 호출별 목록: foreach (var neighbor in _grid.GetNeighbors(b.Position))
                    _grid.GetNeighbors(b.Position, neighbors);
                    foreach (var neighbor in neighbors)
                        reservedTiles.Add(neighbor.Coord);
                }

                // BFS 탐색.
                // 이전 호출별 생성: var visited = new HashSet<HexCoord> { start };
                visited.Add(start);
                // 이전 호출별 생성: var queue = new Queue<HexCoord>();
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    HexCoord current = queue.Dequeue();

                    // 시작점(성채 타일) 자체는 배치 후보가 아니므로 이웃만 검사.
                    // 이웃 순서는 팀 상대 방향 순서(Blue NE→E→SE→SW→W→NW 현행,
                    // Red SW→W→NW→NE→E→SE 회전). 절대 순서를 양 진영에 쓰면
                    // Blue는 전방, Red는 후방(내륙)부터 건물을 지어 건물 인접
                    // 점령 타일 수에서 Red가 우세해지는 진영 편향이 생긴다.
                    for (int order = 0; order < HexDirectionExtensions.Count; order++)
                    {
                        HexCoord nc = HexDirectionExtensions
                            .DirectionForTeamOrder(AiTeam, order).Neighbor(current);
                        HexTile neighbor = _grid.GetTile(nc);
                        if (neighbor == null) continue;
                        if (visited.Contains(nc)) continue;
                        visited.Add(nc);

                        // 배치 가능 후보 판정: 자기 팀 소유 + 일반 건설 가능 타일 + 예약 타일 아님.
                        // 🔴 IsWalkable(이동 가능)이 아니라 AcceptsGeneralBuilding 을 본다.
                        bool placeable = neighbor.AcceptsGeneralBuilding
                                         && neighbor.Owner == AiTeam
                                         && !reservedTiles.Contains(nc);

                        if (placeable)
                            return nc;

                        // 탐색 확장: 자기 팀 소유 영역 안에서만 BFS를 넓힌다.
                        // (적/중립 영역으로 새어나가지 않도록 — 거기엔 배치할 수 없으므로)
                        // 🔴 여기를 위의 배치 조건(AcceptsGeneralBuilding)으로 좁히지 말 것.
                        //    건설 불가 타일(NoBuild)도 점령되므로 그 위를 지나 탐색이 이어져야 한다.
                        //    좁히면 빗금 구역 너머의 AI 영토가 탐색에서 통째로 끊긴다.
                        if (neighbor.Owner == AiTeam)
                            queue.Enqueue(nc);
                    }
                }

                return null;

            }
            finally
            {
                reservedTiles.Clear();
                visited.Clear();
                queue.Clear();
                neighbors.Clear(); // HexTile 참조는 호출 종료 때 해제한다.
                if (!temporary) _placementScratchInUse = false;
            }
        }

        // ====================================================================
        // 골드 부족 시 수동 생산 취소 1회 (규칙 22)
        // ====================================================================

        /// <summary>
        /// 현재 빌드오더 항목에서 아직 취소를 시도하지 않았다면,
        /// AI 배럭의 수동 생산 항목(IsCharged=false 슬롯) 1개를 취소해 골드를 확보 시도한다(규칙 22).
        /// 항목당 1회만 허용된다.
        ///
        /// 참고: AI는 자동생산을 사용하지 않으며(규칙 23) StartProduction 시드는 EnqueueUnit으로
        /// 즉시 차감(IsCharged=true)된다. IsCharged=false 미차감 항목은 골드 부족으로 슬롯 승격에
        /// 실패해 대기 중인 항목을 의미하므로, 이를 취소해도 이미 차감된 골드에는 영향이 없다.
        /// </summary>
        private void TryCancelOneManualProduction()
        {
            if (_cancelTriedThisStep) return;
            _cancelTriedThisStep = true;

            foreach (var barracksId in CollectAiBarracksIds())
            {
                ProductionState state = _unitProduction.GetState(barracksId);
                if (state == null) continue;

                // PendingQueue에서 미차감(IsCharged=false) 슬롯을 뒤에서부터 찾아 1개 취소.
                // 슬롯 인덱스: 슬롯1=PendingQueue[0]→CancelQueueAt(.,1), 슬롯2=PendingQueue[1]→CancelQueueAt(.,2).
                for (int i = state.PendingQueue.Count - 1; i >= 0; i--)
                {
                    if (state.PendingQueue[i].IsCharged) continue;

                    // PendingQueue 인덱스 i → 슬롯 번호 (i+1). 슬롯 0(CurrentProducing)은 대상 아님.
                    int slotNumber = i + 1;
                    if (_unitProduction.CancelQueueAt(barracksId, slotNumber))
                        return; // 1회 취소 성공 — 종료
                }
            }
        }

        // ====================================================================
        // 공통 헬퍼
        // ====================================================================

        /// <summary>
        /// AI(자기 팀) 소유의 모든 생산 건물 barracksId 목록을 수집한다.
        /// </summary>
        private List<int> CollectAiBarracksIds()
        {
            var result = new List<int>();
            foreach (var kvp in _buildingPlacement.Buildings)
            {
                BuildingData b = kvp.Value;
                if (b.Team == AiTeam && BuildingTypeHelper.IsProductionBuilding(b.Type))
                    result.Add(b.Id);
            }
            return result;
        }

        /// <summary>
        /// R1 비교에 필요한 두 팀의 살아있는 유닛 수를 같은 목록 한 번 순회로 센다.
        /// </summary>
        private void CountReactionUnits(out int aiUnits, out int playerUnits)
        {
            aiUnits = playerUnits = 0;
            foreach (var kvp in _unitSpawn.Units)
            {
                UnitData unit = kvp.Value;
                TeamId team = unit.Team;
                if (team == AiTeam)
                {
                    if (unit.IsAlive) aiUnits++;
                }
                else if (team == OpponentTeam && unit.IsAlive)
                    playerUnits++;
            }
        }

        // 검증 전 기존 팀별 조회 본문 보존:
        // private int CountUnits(TeamId team)
        // {
        //     int count = 0;
        //     foreach (var kvp in _unitSpawn.Units)
        //     {
        //         if (kvp.Value.Team == team && kvp.Value.IsAlive)
        //             count++;
        //     }
        //     return count;
        // }

        /// <summary>
        /// 업그레이드로 배럭 Id가 바뀌었을 때, 연속 생산 매핑(_lineProduction)을 새 Id로 이전하고
        /// 새 배럭의 ProductionState를 등록한다.
        /// </summary>
        private void MigrateBarracksId(int oldId, BuildingData newBuilding)
        {
            // 연속 생산 패턴 매핑 이전.
            if (_lineProduction.TryGetValue(oldId, out LineProduction line))
            {
                _lineProduction.Remove(oldId);
                _lineProduction[newBuilding.Id] = line;
            }

            // 새 배럭 ProductionState 등록 (업그레이드 시 새 Id로 생성됨).
            _unitProduction.RegisterBarracks(newBuilding);
            // 랠리 의도 재적용(자동 복원된 옛 랠리보다 현재 의도가 우선).
            ApplyRallyIntent(newBuilding.Id);

            // 업그레이드 직후 새 배럭에 연속 생산을 즉시 시드하여 생산이 끊기지 않게 한다.
            if (_lineProduction.TryGetValue(newBuilding.Id, out LineProduction seedLine))
            {
                if (_unitProduction.EnqueueUnit(newBuilding.Id, seedLine.Peek()))
                    seedLine.Advance();
            }
        }

        /// <summary>
        /// AI(자기 팀)의 종족을 반환한다.
        /// 주입받은 함수를 매번 호출하여 건물 비용 조회·배치·업그레이드 시점의 종족을 읽는다.
        /// 생성 시점의 값을 저장하지 않으므로 이후 종족 정보가 바뀌어도 현재 값을 사용한다.
        /// </summary>
        private RaceId GameRaceForAi()
        {
            return _aiRaceProvider();
        }

        // ====================================================================
        // 정리
        // ====================================================================

        /// <summary>
        /// 이벤트 구독을 해제한다. 재경기/씬 전환 시 GameBootstrapper가 호출.
        /// </summary>
        public void Dispose()
        {
            _disposables.Dispose();
            _placementReserved = null;
            _placementVisited = null;
            _placementQueue = null;
            _placementNeighbors = null;
            _expensiveReserveBlockTimer = 0f;
            _expensiveReserveReleaseTimer = 0f;
        }
    }
}
