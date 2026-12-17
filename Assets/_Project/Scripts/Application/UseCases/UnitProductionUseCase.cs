// ============================================================================
// UnitProductionUseCase.cs
// 배럭별 유닛 생산 큐, 타이머, 자동/수동 모드를 관리하는 핵심 UseCase.
//
// ──────────────────────────────────────────────────────────────────────────
// [재작성 — 2026-04-19]
// 이중 큐 구조(ManualQueue + AutoEntries)를 단일 PendingQueue(List<QueueSlot>)로 통합.
// PendingQueue[0]=슬롯1, PendingQueue[1]=슬롯2 불변식 유지 → isNormalAutoState 제거.
// ──────────────────────────────────────────────────────────────────────────
//
// 생산 흐름:
//   1. 배럭 배치 시 RegisterBarracks() → ProductionState 생성
//   2. 플레이어가 수동 큐 추가(EnqueueUnit) 또는 자동 토글(ToggleAutoProduction)
//   3. Tick(dt) 매 프레임 호출 → TryStartNext로 다음 생산 결정
//   4. 골드/인구 검증 → 골드 차감 → 타이머 시작
//   5. 타이머 완료 → CompleteProduction → 유닛 스폰 + 자동이면 AutoTypes 순환 재추가
//
// 전역 규칙 (5가지 + Rule 2-1):
//   Rule 1   : 슬롯 X 버튼으로 직접 취소하면 항상 전액 환불 (버튼 탭 취소는 환불 없음)
//   Rule 2   : 자동 취소 시 골드 차감된(IsCharged=true) 항목은 수동으로 이관(생산 계속)
//   Rule 3   : 수동 추가 시 자동 모드 전체 해제 (이관 먼저 → AutoTypes 클리어)
//   Rule 4   : 생산 큐 최대 3개 (CurrentProducing + IsCharged=true PendingQueue 합산)
//   Rule 5   : 골드 차감 = 슬롯 표시 시점 (자동 항목). 수동 항목은 등록 시 즉시 차감
//   Rule 2-1 : 자동 등록 타입이 PendingQueue 마지막 수동 항목과 같으면 IsAuto=true로 전환(중복 금지)
//
// [2026-11-16 지원 스킬 새 상태 Task 단계 A — 구현 단위 A-3] 전술 지령 생산 속도(Plan S-9 안 A):
//   생산 진행 시간을 매 틱 「dt × 팀 생산 배율」만큼 늘린다(필요 시간 RequiredTime은 그대로). 그래서 이미 진행 중인 생산도
//   그 순간부터 빨라지고, 효과가 끝나는 순간 정확히 원래 속도로 돌아온다. 배율은 팀 단위라 효과 중 새로 짓거나
//   업그레이드한 생산 건물에도 걸린다. 배율이 없으면(1) 곱하지 않는다 → 기존과 같다.
//     - 서버 · 싱글: SetProductionSpeedSource로 받은 지원 스킬 효과 서비스가 배율을 알려 준다.
//     - 순수 클라이언트: 진행 막대 거울(ProductionSpeedMirror)이 발동 알림으로 같은 배율을 따라 한다(RPC 없음).
//
// Application 레이어 — Domain에 의존.
// ============================================================================

using System.Collections.Generic;
using Hexiege.Domain;

namespace Hexiege.Application
{
    public partial class UnitProductionUseCase
    {
        private readonly HexGrid _grid;
        private readonly UnitSpawnUseCase _unitSpawn;
        private readonly ResourceUseCase _resource;
        private readonly PopulationUseCase _population;
        private readonly BuildingPlacementUseCase _buildingPlacement;

        private object _spawnPreparationOwner;
        private System.Action<UnitData, HexCoord?, int> _spawnPreparation;
        private System.Action<int> _spawnPreparationRelease;
        private readonly System.Action<UnitData> _beforeSpawnPublish;
        private ProductionState _preparingProduction;
        private int? _preparingUnitId;
        private System.Action<UnitData, HexCoord?, int> _scopeSpawnPreparation;
        private System.Action<int> _scopeSpawnRelease;

        public void SetSpawnPreparation(object owner,
            System.Action<UnitData, HexCoord?, int> prepare, System.Action<int> release)
        {
            _spawnPreparationOwner = owner;
            _spawnPreparation = prepare;
            _spawnPreparationRelease = release;
        }

        public void ClearSpawnPreparation(object owner)
        {
            if (!ReferenceEquals(owner, _spawnPreparationOwner)) return;
            _spawnPreparationOwner = null;
            _spawnPreparation = null;
            _spawnPreparationRelease = null;
        }

        private void PrepareUnitBeforePublish(UnitData unit)
        {
            _preparingUnitId = unit.Id;
            try
            {
                _scopeSpawnPreparation?.Invoke(unit,
                    _preparingProduction.RallyPoint, _preparingProduction.BarracksId);
            }
            catch
            {
                ReleaseSpawnPreparation(_scopeSpawnRelease, unit.Id);
                throw; // SpawnUnit가 이 새 준비 실패만 격리하고 원래 Facing으로 생성한다.
            }
        }

        private static void ReleaseSpawnPreparation(System.Action<int> release, int unitId)
        {
            // 정리 실패가 원래 spawn/생산 이벤트의 예외를 바꾸어서는 안 된다.
            try { release?.Invoke(unitId); }
            catch { }
        }

        // 배럭 Id → ProductionState
        private readonly Dictionary<int, ProductionState> _states = new Dictionary<int, ProductionState>();

        // 생산 틱 순회 방향 교대용. _states 순회 순서는 배럭 등록 순서라
        // 먼저 등록된 진영이 매 프레임 먼저 생산 완료·스폰하는 편향이 생긴다.
        private bool _tickReverse;
        private readonly List<ProductionState> _tickBuffer = new List<ProductionState>();

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        // 한 경기의 첫 막힘 해제 Pistoleer만 관측한다. 생산 판단에는 사용하지 않는다.
        private ProductionState _spawnFacingWait;
        private int _spawnFacingBlockedAttempts;
        private UnitData _spawnFacingPendingUnit;
        private int _spawnFacingBarracksId;
        private bool _spawnFacingTargetSelected;
#endif

        // [2026-11-16 A-3] 서버 · 싱글의 팀 생산 속도 배율 창구(지원 스킬 효과 서비스). null이면 배율 1(기존과 같음).
        //   생성자가 아니라 설정자로 받는다 — 생성자를 바꾸면 기존 호출(조합 루트 · 검증 fixture)이 깨진다.
        private IProductionSpeedSource _speedSource;

        // [2026-11-16 A-3] 순수 클라이언트 진행 막대 거울. 이 UseCase가 맵마다 새로 만들어지므로 거울도 경기마다 새것이다.
        private readonly ProductionSpeedMirror _clientSpeedMirror = new ProductionSpeedMirror();

        /// <summary>
        /// 서버 · 싱글의 팀 생산 속도 배율 창구를 주입한다(GameBootstrapper에서 맵마다 1회 — 2026-11-16 전술 지령 생산 속도).
        /// 주입하지 않으면 배율은 항상 1이다(기존 생산과 완전히 같다).
        /// </summary>
        /// <param name="source">같은 경기의 지원 스킬 효과 서비스(IProductionSpeedSource).</param>
        public void SetProductionSpeedSource(IProductionSpeedSource source)
        {
            _speedSource = source;
        }

        /// <summary> 순수 클라이언트 진행 막대 거울(확인 · 검증용). </summary>
        public ProductionSpeedMirror ClientSpeedMirror => _clientSpeedMirror;

        /// <summary>
        /// (순수 클라이언트 전용) 스킬 발동 알림을 받은 순간 부른다. 그 스킬이 생산 속도 효과(팀 대상)를 가지면
        /// 같은 배율 · 지속을 진행 막대 거울에 기록한다(서버의 실제 생산 완료와 무관한 화면 표시용 — Plan S-9).
        /// 서버와 같은 규칙으로 찾는다: SkillData.TryFindEffect(생산 속도) · ResolveTargetTeam(아군/적).
        /// </summary>
        /// <param name="skill">이 빌드의 스킬 데이터(팀 · 슬롯으로 찾은 것).</param>
        /// <param name="casterTeam">시전 팀.</param>
        /// <param name="sequence">발동 순번(진단용).</param>
        /// <param name="slot">슬롯(진단용).</param>
        /// <param name="buildingId">시전 건물(진단용).</param>
        public void MirrorProductionSpeedFromSkill(SkillData skill, TeamId casterTeam, int sequence, int slot, int buildingId)
        {
            if (skill == null || skill.Mechanic != SkillMechanicType.GlobalStatusChange) return;
            if (!skill.TryFindEffect(StatusEffectKind.ProductionSpeedMul, out SkillEffectTarget target, out float magnitude)) return;
            if (target != SkillEffectTarget.Team) return; // 서버도 팀 대상 생산 속도만 받는다(SupportSkillEffectSystem.IsSupported).
            _clientSpeedMirror.Apply(skill.ResolveTargetTeam(casterTeam), magnitude, skill.Duration, sequence, casterTeam, slot, buildingId);
        }

        /// <summary> 경기 종료 시 진행 막대 거울을 닫는다(멱등 — 조합 루트가 OnGameEnd에서 부른다). </summary>
        public void CloseProductionSpeedMirror()
        {
            _clientSpeedMirror.Close();
        }

        // 서버 · 싱글의 지금 팀 생산 배율(창구 없으면 1).
        private float GetAuthoritativeSpeedMultiplier(TeamId team)
        {
            return _speedSource != null ? _speedSource.GetProductionSpeedMultiplier(team) : 1f;
        }

        public UnitProductionUseCase(
            HexGrid grid,
            UnitSpawnUseCase unitSpawn,
            ResourceUseCase resource,
            PopulationUseCase population,
            BuildingPlacementUseCase buildingPlacement)
        {
            _grid = grid;
            _unitSpawn = unitSpawn;
            _resource = resource;
            _population = population;
            _buildingPlacement = buildingPlacement;
            _beforeSpawnPublish = PrepareUnitBeforePublish;
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private void ResetSpawnFacingWait(ProductionState state)
        {
            if (!ReferenceEquals(_spawnFacingWait, state)) return;
            _spawnFacingWait = null;
            _spawnFacingBlockedAttempts = 0;
        }

        private void ObserveBlockedSpawnForFacing(ProductionState state, UnitType type)
        {
            if (NetworkContext.IsNetworkActive || type != UnitType.Pistoleer
                || _spawnFacingTargetSelected) return;
            if (_spawnFacingWait == null) _spawnFacingWait = state;
            if (ReferenceEquals(_spawnFacingWait, state)
                && _spawnFacingBlockedAttempts < int.MaxValue)
                _spawnFacingBlockedAttempts++;
        }

        private void ObserveReleasedSpawnForFacing(ProductionState state, UnitData unit)
        {
            if (NetworkContext.IsNetworkActive || unit.Type != UnitType.Pistoleer
                || _spawnFacingTargetSelected || !ReferenceEquals(_spawnFacingWait, state)) return;
            _spawnFacingTargetSelected = true;
            _spawnFacingPendingUnit = unit;
            _spawnFacingBarracksId = state.BarracksId;
            _spawnFacingWait = null;
        }

        /// <summary>
        /// 실제로 막혔다가 생성된 같은 유닛 참조만 한 번 전달한다. ID 재사용과 구분한다.
        /// </summary>
        public bool TryClaimBlockedSpawnFacingTrace(UnitData unit, out int barracksId, out int attempts)
        {
            barracksId = 0;
            attempts = 0;
            if (NetworkContext.IsNetworkActive || unit == null
                || !ReferenceEquals(_spawnFacingPendingUnit, unit)) return false;
            barracksId = _spawnFacingBarracksId;
            attempts = _spawnFacingBlockedAttempts;
            _spawnFacingPendingUnit = null;
            return true;
        }
#endif

        // ====================================================================
        // 배럭 등록/해제
        // ====================================================================

        /// <summary>
        /// 배럭(생산건물)이 배치될 때 호출. ProductionState를 생성하여 등록.
        /// 종족별 라인의 모든 단계(예: TrainingCamp/WarAcademy/HumanBarracks 등)를
        /// BuildingTypeHelper.IsProductionBuilding으로 일괄 인식한다.
        /// </summary>
        public void RegisterBarracks(BuildingData barracks)
        {
            if (barracks == null || !BuildingTypeHelper.IsProductionBuilding(barracks.Type)) return;
            if (_states.ContainsKey(barracks.Id)) return;

            _states[barracks.Id] = new ProductionState(barracks.Id, barracks.Team, barracks.Position);
        }

        /// <summary>
        /// 배럭이 파괴될 때 호출. ProductionState 제거.
        /// </summary>
        public void UnregisterBarracks(int barracksId)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (_states.TryGetValue(barracksId, out var removedState))
                ResetSpawnFacingWait(removedState);
            if (_spawnFacingBarracksId == barracksId) _spawnFacingPendingUnit = null;
#endif
            _states.Remove(barracksId);
        }

        /// <summary> 배럭의 생산 상태 조회. 없으면 null. </summary>
        public ProductionState GetState(int barracksId)
        {
            _states.TryGetValue(barracksId, out var state);
            return state;
        }

        // ====================================================================
        // 랠리 포인트
        // ====================================================================

        /// <summary>
        /// 이 좌표에 랠리포인트(집결 깃발)를 꽂을 수 있는지 판정한다.
        ///
        /// 꽂을 수 없는 곳(false):
        ///   - 격자(맵)에 그 좌표의 타일이 아예 없다 → 맵 바깥을 누른 경우.
        ///   - 타일은 있지만 지형이 「막힌 타일」이다 → 화면에 타일이 그려지지 않은 빈 곳을 누른 경우.
        /// 꽂을 수 있는 곳(true):
        ///   - 그 밖의 모든 타일. 건물·금광이 있는 칸, 건설 불가 지형 칸도 꽂을 수 있다.
        ///     (건물·금광 칸에 꽂으면 유닛은 그 칸 대신 근처의 걸어갈 수 있는 칸으로 간다 —
        ///      그 처리는 ProductionTicker의 랠리 경로 결정 메서드가 맡는다.)
        ///
        /// 왜 지형만 보나요?
        ///   - 지형 종류는 맵이 만들어질 때 정해지고 경기 중에는 바뀌지 않는다.
        ///     그래서 멀티플레이의 Host와 Client가 같은 좌표에 대해 항상 같은 답을 낸다.
        ///     (유닛·건물처럼 네트워크 동기화가 늦게 도착할 수 있는 상태는 일부러 보지 않는다.)
        ///
        /// 누가 부르나요?
        ///   - 입력 쪽: 생산 패널(ProductionPanelUI)이 조준 중 탭한 칸을 미리 걸러 토스트를 띄울 때.
        ///   - 서버 쪽: 네트워크 생산 컨트롤러의 랠리 설정 RPC가 받은 좌표를 다시 검사할 때.
        ///   - 이 클래스 안: SetRallyPoint가 마지막 방어선으로 한 번 더 검사할 때.
        ///   세 곳이 모두 이 메서드 하나를 쓰므로 기준이 갈라지지 않는다.
        ///
        /// ⚠️ 같은 기준이 두 곳에 있다:
        ///   건물 배치 패널의 타일 클릭 판정(GridInteractionUseCase의 지형별 선택 메서드에서
        ///   「선택 불가」로 돌려주는 조건)과 같은 기준이다. 한쪽 기준을 바꾸면 다른 쪽도 함께 맞춘다.
        ///   (근거: GameSystemRules_UI.md 「건물 배치 패널 UI」 규칙 6 — 막힌 타일·빈 공간은 선택 불가)
        /// </summary>
        /// <param name="coord">랠리포인트를 꽂으려는 도메인 헥스 좌표</param>
        /// <returns>꽂을 수 있으면 true, 맵 밖이거나 막힌 타일이면 false</returns>
        public bool CanSetRallyPointAt(HexCoord coord)
        {
            // 격자가 주입되지 않았다면 판정할 근거가 없으므로 안전하게 「불가」로 본다.
            if (_grid == null) return false;

            // 격자에 없는 좌표 = 맵 바깥.
            HexTile tile = _grid.GetTile(coord);
            if (tile == null) return false;

            // 막힌 지형 = 화면에 타일이 없는 빈 곳.
            if (tile.TileKind == TileKind.Blocked) return false;

            return true;
        }

        /// <summary>
        /// 랠리 포인트 설정.
        /// 배럭 자신의 타일에 설정하면 랠리포인트 해제 (해제 방법).
        /// 꽂을 수 없는 좌표(맵 밖·막힌 타일 — CanSetRallyPointAt 참조)는 아무 일도 하지 않고 무시한다.
        /// </summary>
        public void SetRallyPoint(int barracksId, HexCoord target)
        {
            if (!_states.TryGetValue(barracksId, out var state)) return;

            // 마지막 방어선 — 꽂을 수 없는 좌표면 조용히 무시한다.
            //   이 메서드를 부르는 곳은 네 군데다(생산 패널 입력, 서버 RPC, AI의 금광 랠리, 업그레이드 후 랠리 복원).
            //   여기서 한 번 막으면 네 경로가 모두 같은 규칙을 따르게 된다.
            //   - 입력 쪽은 이미 미리 걸러 토스트를 띄웠고, 서버 RPC는 거부 로그를 따로 남긴다.
            //     그래서 여기서는 로그·토스트 없이 그냥 돌아간다.
            //   - AI가 노리는 금광 칸은 막힌 지형이 아니므로 통과한다(판정은 지형만 보고 금광·건물은 보지 않는다).
            //   - 업그레이드 복원 좌표는 예전에 이미 통과한 좌표이고 지형은 경기 중 바뀌지 않으므로 다시 통과한다.
            if (!CanSetRallyPointAt(target)) return;

            // 배럭 자신의 타일에 설정 → 랠리포인트 해제
            if (target == state.BarracksPosition)
            {
                ClearRallyPoint(barracksId);
                return;
            }

            state.RallyPoint = target;
            GameEvents.OnRallyPointChanged.OnNext(
                new RallyPointChangedEvent(barracksId, target, state.Team));
        }

        /// <summary> 랠리 포인트 해제. </summary>
        public void ClearRallyPoint(int barracksId)
        {
            if (!_states.TryGetValue(barracksId, out var state)) return;
            state.RallyPoint = null;
            GameEvents.OnRallyPointChanged.OnNext(
                new RallyPointChangedEvent(barracksId, null, state.Team));
        }

        // ====================================================================
        // 매 프레임 업데이트
        // ====================================================================

        /// <summary>
        /// 매 프레임 ProductionTicker에서 호출.
        /// 모든 배럭의 생산 상태를 진행.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_states.Count == 0)
            {
                // 경기 시작 전(배럭 없음)에는 교대 위상을 리셋해 첫 생산 틱이
                // 이전 경기 프레임 수에 좌우되지 않게 한다.
                _tickReverse = false;
                return;
            }

            // 순회 방향을 프레임마다 번갈아, 배럭 등록 순서가 빠른 진영이
            // 매번 먼저 생산 완료·스폰하지 않게 한다(AI Tick 선공 교대와 같은 방식).
            _tickBuffer.Clear();
            foreach (var state in _states.Values)
                _tickBuffer.Add(state);
            _tickReverse = !_tickReverse;
            for (int i = 0; i < _tickBuffer.Count; i++)
            {
                ProductionState state = _tickReverse
                    ? _tickBuffer[_tickBuffer.Count - 1 - i]
                    : _tickBuffer[i];
                if (state.CurrentProducing == null)
                    TryStartNext(state);
                else
                    TickProduction(state, deltaTime);
            }
            _tickBuffer.Clear();
        }

        /// <summary>
        /// 멀티플레이 클라이언트 전용: ElapsedTime만 진행.
        /// 생산 로직(CompleteProduction, TryStartNext)은 실행하지 않음.
        /// 프로그레스 바 시각 갱신 목적. RequiredTime 도달 시 캡 처리.
        /// </summary>
        public void TickProgressOnly(float deltaTime)
        {
            foreach (var state in _states.Values)
            {
                if (state.CurrentProducing == null) continue;

                // [2026-11-16 전술 지령 생산 속도 거울(A-3, Plan S-9)]
                //   거울 배율이 없으면(1) 곱하지 않는다 → 종전과 같다. 막대 표시만 바뀌고 생산 완료는 서버가 정한다.
                float mirrorMul = _clientSpeedMirror.GetMultiplier(state.Team);
                state.ElapsedTime += mirrorMul != 1f ? deltaTime * mirrorMul : deltaTime;
                if (state.ElapsedTime > state.RequiredTime)
                    state.ElapsedTime = state.RequiredTime;
            }

            // 거울의 남은 시간은 막대를 채운 "뒤"에 줄인다(이번 프레임 조각까지는 배율을 적용 — 서버 쪽 판정과 같은 순서 감각).
            _clientSpeedMirror.Tick(deltaTime);
        }

        // ====================================================================
        // 내부 로직
        // ====================================================================

        /// <summary>
        /// 다음 생산 대상을 결정하고 시작.
        ///
        /// 우선순위:
        ///   1) PendingQueue.Count > 0 : PendingQueue[0]을 꺼내 슬롯0으로 올림.
        ///      IsAuto && !IsCharged이면 이 시점에 골드/인구 검증+차감(자원 부족 시 원상복구하고 대기).
        ///   2) IsAutoMode : AutoTypes[AutoCycleIndex % Count]를 직접 생성하여 시작(순환).
        ///
        /// 생산 시작 후 ChargeVisibleSlots()로 PendingQueue[0]/[1] 차감.
        /// </summary>
        private void TryStartNext(ProductionState state)
        {
            if (state.PendingQueue.Count > 0)
            {
                // PendingQueue의 첫 항목을 꺼내 슬롯0으로 올림
                QueueSlot slot = state.PendingQueue[0];
                state.PendingQueue.RemoveAt(0);

                // 자동 항목이면서 아직 미차감이면 이 시점에 검증+차감
                if (slot.IsAuto && !slot.IsCharged)
                {
                    int cost = UnitProductionStats.GetGoldCost(slot.Type);
                    int popCost = UnitProductionStats.GetPopulationCost(slot.Type);

                    if (!_resource.CanAfford(state.Team, cost)
                        || !_population.HasPopulation(state.Team, popCost))
                    {
                        // 자원 부족 시 자동 생산 즉시 취소.
                        //   - 미차감(IsCharged=false) 항목이므로 환불은 불필요.
                        //   - 해당 타입을 AutoTypes에서 제거하고 잔여 자동 항목도 Rule 2에 따라 정리.
                        //   - 큐 변경 이벤트를 발행해 UI가 즉시 갱신되도록 한다.
                        CancelAutoTypeIfNeeded(state, slot.Type);
                        GameEvents.OnProductionQueueChanged.OnNext(
                            new ProductionQueueChangedEvent(state.BarracksId));
                        return;
                    }

                    _resource.SpendGold(state.Team, cost);
                    slot.IsCharged = true;
                }

                // 생산 시작
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                ResetSpawnFacingWait(state);
#endif
                state.CurrentProducing = slot.Type;
                state.CurrentIsAuto = slot.IsAuto;
                state.ElapsedTime = 0f;
                state.RequiredTime = UnitProductionStats.GetProductionTime(slot.Type);

                // 슬롯이 한 칸 앞으로 당겨졌으므로 새로 슬롯1/슬롯2로 올라온 항목의 차감을 시도
                ChargeVisibleSlots(state);

                GameEvents.OnProductionStarted.OnNext(
                    new ProductionStartedEvent(state.BarracksId, slot.Type));
                GameEvents.OnProductionQueueChanged.OnNext(
                    new ProductionQueueChangedEvent(state.BarracksId));
                return;
            }

            // PendingQueue가 비었지만 자동 모드라면 AutoTypes에서 직접 순환 생성
            if (state.IsAutoMode)
            {
                int count = state.AutoTypes.Count;
                if (count <= 0) return;

                int idx = ((state.AutoCycleIndex % count) + count) % count; // 음수 방지
                UnitType type = state.AutoTypes[idx];

                int cost = UnitProductionStats.GetGoldCost(type);
                int popCost = UnitProductionStats.GetPopulationCost(type);
                if (!_resource.CanAfford(state.Team, cost)
                    || !_population.HasPopulation(state.Team, popCost))
                {
                    // 자원 부족 → 자동 생산 전체 즉시 취소.
                    //   - AutoTypes / AutoCycleIndex 초기화.
                    //   - PendingQueue의 IsCharged=false 자동 항목 제거(미차감이므로 환불 불필요).
                    //   - IsCharged=true 자동 항목은 Rule 2에 따라 IsAuto=false로 수동 이관(이미 차감 → 환불 없이 생산 계속).
                    //   - 큐 변경 이벤트로 UI 즉시 갱신.
                    state.AutoTypes.Clear();
                    state.AutoCycleIndex = 0;

                    for (int i = state.PendingQueue.Count - 1; i >= 0; i--)
                    {
                        QueueSlot s = state.PendingQueue[i];
                        if (!s.IsAuto) continue; // 수동 항목은 건드리지 않음

                        if (s.IsCharged)
                        {
                            // Rule 2: 이미 차감 → 수동으로 이관
                            s.IsAuto = false;
                            state.PendingQueue[i] = s;
                        }
                        else
                        {
                            // 미차감 자동 대기 항목 → 제거
                            state.PendingQueue.RemoveAt(i);
                        }
                    }

                    GameEvents.OnProductionQueueChanged.OnNext(
                        new ProductionQueueChangedEvent(state.BarracksId));
                    return;
                }

                _resource.SpendGold(state.Team, cost);
                state.AutoCycleIndex = (idx + 1) % count;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
                ResetSpawnFacingWait(state);
#endif
                state.CurrentProducing = type;
                state.CurrentIsAuto = true;
                state.ElapsedTime = 0f;
                state.RequiredTime = UnitProductionStats.GetProductionTime(type);

                // AutoTypes가 여러 개면 PendingQueue에 나머지 타입 하나가 들어있을 수 있음.
                // 빈 상태면 이 블록은 아무것도 하지 않음.
                ChargeVisibleSlots(state);

                GameEvents.OnProductionStarted.OnNext(
                    new ProductionStartedEvent(state.BarracksId, type));
                GameEvents.OnProductionQueueChanged.OnNext(
                    new ProductionQueueChangedEvent(state.BarracksId));
            }
        }

        /// <summary>
        /// 생산 타이머 진행. 완료 시 유닛 스폰.
        /// ElapsedTime은 RequiredTime을 초과하지 않도록 캡 처리.
        /// (스폰 타일이 없으면 생산 완료 상태에서 대기, Progress가 1.0 유지)
        /// </summary>
        private void TickProduction(ProductionState state, float deltaTime)
        {
            // [2026-11-16 전술 지령 생산 속도(A-3, Plan S-9 안 A)]
            //   팀 생산 배율이 없으면(1) 곱하지 않는다 → 종전과 같다. 필요 시간(RequiredTime)은 바꾸지 않는다.
            float speedMul = GetAuthoritativeSpeedMultiplier(state.Team);
            DiagProductionTickBegin(state);
            state.ElapsedTime += speedMul != 1f ? deltaTime * speedMul : deltaTime;
            DiagProductionTickEnd(state, deltaTime, speedMul);
            if (state.ElapsedTime > state.RequiredTime)
                state.ElapsedTime = state.RequiredTime;

            if (state.ElapsedTime >= state.RequiredTime)
            {
                CompleteProduction(state);
            }
        }

        /// <summary>
        /// 생산 완료 처리.
        /// 유닛 스폰 + 자동 순환 재추가(PendingQueue 끝) + 슬롯 차감 재적용.
        /// 스폰 실패 시 현재 상태 유지(다음 프레임에 재시도).
        /// </summary>
        private void CompleteProduction(ProductionState state)
        {
            ProductionState savedProduction = _preparingProduction;
            int? savedUnit = _preparingUnitId;
            var savedPrepare = _scopeSpawnPreparation;
            var savedRelease = _scopeSpawnRelease;
            _preparingProduction = state;
            _preparingUnitId = null;
            _scopeSpawnPreparation = _spawnPreparation;
            _scopeSpawnRelease = _spawnPreparationRelease;
            try
            {
                UnitType type = state.CurrentProducing.Value;
                bool wasAuto = state.CurrentIsAuto;

                // 스폰 위치 결정 (배럭 인접 이동 가능 타일)
                HexCoord? spawnTile = FindSpawnTile(state.BarracksPosition, state.Team);
                if (!spawnTile.HasValue)
                {
                    // 스폰 불가 시 대기 (다음 프레임에 재시도)
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    ObserveBlockedSpawnForFacing(state, type);
#endif
                    return;
                }

                // 유닛 생성
                UnitData unit = _unitSpawn.SpawnUnit(type, state.Team, spawnTile.Value,
                    _scopeSpawnPreparation != null ? _beforeSpawnPublish : null);
                if (unit == null)
                {
                    // 스폰 실패 시 대기
                    return;
                }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
                ObserveReleasedSpawnForFacing(state, unit);
#endif
                // [2026-11-16 진단 [SKILL-PROD] ProdCompleteSample] 생산 1건 완료 표본(효과 중 · 효과 직후만 — 개발 빌드 전용).
                DiagProductionCompleted(state, type);
                // 생산 상태 초기화
                state.CurrentProducing = null;
                state.CurrentIsAuto = false;
                state.ElapsedTime = 0f;
                state.RequiredTime = 0f;

                // 자동 항목이 완료된 경우: 같은 타입을 PendingQueue 끝에 재추가하여 순환을 이어감.
                // AutoTypes에 해당 타입이 아직 남아있을 때만 재추가(자동 취소된 경우 재추가 안 함).
                // 이때 미차감(IsCharged=false)으로 넣어서 슬롯에 올라오는 시점에 차감되도록 함.
                if (wasAuto && state.AutoTypes.Contains(type))
                {
                    state.PendingQueue.Add(new QueueSlot(type, true, false));
                }

                // [2026-06-05 깜빡임 수정] AddNewAutoSlot의 2026-04-19 수정과 동일한 패턴.
                // 기존 코드는 여기서 ChargeVisibleSlots + OnProductionQueueChanged를 발행하고,
                // 실제 다음 항목을 슬롯0으로 올리는 TryStartNext는 다음 프레임에야 실행됐다.
                // 그 결과 "슬롯1=비어있음, 슬롯2=대기유닛" 상태가 한 프레임 동안 UI에 노출되어
                // 슬롯2가 1프레임 깜빡이는 버그가 발생했다.
                //
                // 해결: CompleteProduction 직후 TryStartNext를 즉시 호출하여 같은 프레임 안에
                // 슬롯 상태를 정착시킨다.
                //  - ChargeVisibleSlots는 TryStartNext 내부에서 호출되므로 여기서 제거한다.
                //  - OnProductionQueueChanged도 TryStartNext 내부에서 발행되므로 여기서 직접 발행하지 않는다.
                //  - 단, OnUnitProduced(랠리포인트 이동 처리용)는 TryStartNext와 무관하므로 그대로 발행한다.
                // BarracksId를 함께 전달 — AI(AIOpponentController)가 이 값으로
                // 어느 배럭에서 유닛이 나왔는지 식별하여 다음 유닛을 재등록한다(규칙 12).
                GameEvents.OnUnitProduced.OnNext(
                    new UnitProducedEvent(unit, state.RallyPoint, state.BarracksId));

                TryStartNext(state);

                // TryStartNext가 아무것도 시작하지 않은 경우(큐 비어있음 + 자동 모드 아님)에는
                // 내부에서 이벤트를 발행하지 않으므로, 여기서 수동으로 발행해 UI를 갱신한다.
                // (생산이 시작됐다면 CurrentProducing에 값이 들어가고 이벤트도 이미 발행된 상태다.)
                if (!state.CurrentProducing.HasValue)
                {
                    GameEvents.OnProductionQueueChanged.OnNext(
                        new ProductionQueueChangedEvent(state.BarracksId));
                }

            }
            finally
            {
                int? completedUnit = _preparingUnitId;
                var release = _scopeSpawnRelease;
                _preparingProduction = savedProduction;
                _preparingUnitId = savedUnit;
                _scopeSpawnPreparation = savedPrepare;
                _scopeSpawnRelease = savedRelease;
                if (completedUnit.HasValue) ReleaseSpawnPreparation(release, completedUnit.Value);
            }
        }

        /// <summary>
        /// 배럭 인접 6타일 중 이동 가능하고 유닛이 없는 빈 타일을 찾아 반환.
        /// 탐색 순서는 팀 상대 방향 순서(Blue NE→E→SE→SW→W→NW 현행,
        /// Red SW→W→NW→NE→E→SE 회전) — 절대 순서를 쓰면 Blue는 전방,
        /// Red는 후방 타일에 스폰되는 진영 편향이 생긴다.
        /// </summary>
        private HexCoord? FindSpawnTile(HexCoord barracksPos, TeamId team)
        {
            for (int order = 0; order < HexDirectionExtensions.Count; order++)
            {
                HexCoord coord = HexDirectionExtensions
                    .DirectionForTeamOrder(team, order).Neighbor(barracksPos);
                HexTile tile = _grid.GetTile(coord);
                if (tile == null || !tile.IsWalkable) continue;
                if (_unitSpawn.GetUnitAt(coord) == null)
                    return coord;
            }
            return null;
        }

    }
}
