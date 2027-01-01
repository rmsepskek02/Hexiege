// ============================================================================
// BuildingPlacementUseCase.cs
// 건물 배치 요청을 처리하는 UseCase.
//
// 흐름:
//   1. GameBootstrapper(Castle 자동 배치) 또는 BuildingPlacementUI(플레이어 배치)가 요청
//   2. 배치 가능 여부 검증 (타일 존재, 타일이 그 건물을 받아들이는가, 팀 소유)
//      ⚠️ 검증에 IsWalkable(이동 가능)을 쓰지 않는다 — 건설 불가 타일(TileKind.NoBuild)은
//         이동은 되지만 일반 건설은 막아야 한다. HexTile.AcceptsGeneralBuilding /
//         AcceptsMiningPost 를 읽는다(판정표 단일 소스는 HexTile.cs 주석).
//   3. BuildingData 인스턴스 생성 (Id 자동 발급)
//   4. 타일 상태 변경: HasBuilding 을 켜고 소유권 설정
//   5. GameEvents.OnBuildingPlaced 이벤트 발행
//   6. BuildingFactory(Infrastructure)가 이벤트를 받아 프리팹 인스턴스 생성
//
// UnitSpawnUseCase 패턴을 따름: Dictionary 관리, 검증, 이벤트 발행.
//
// Application 레이어 — Domain에 의존.
// ============================================================================

using System.Collections.Generic;
using Hexiege.Domain;

namespace Hexiege.Application
{
    public class BuildingPlacementUseCase
    {
        // 타일 조회/상태 변경용 그리드 참조
        private readonly HexGrid _grid;

        // 배치된 모든 건물을 Id로 인덱싱하여 관리.
        private readonly Dictionary<int, BuildingData> _buildings = new Dictionary<int, BuildingData>();

        // ====================================================================
        // 위치 기반 역인덱스 (성능 최적화)
        // ====================================================================
        // 건물은 한 타일에 최대 1개이므로 List 없이 단일 매핑이면 충분하다.
        // 동기화 책임: PlaceBuilding* / DemolishBuilding / RemoveBuilding / UpgradeBuilding* / Clear
        private readonly Dictionary<HexCoord, BuildingData> _buildingsByPosition
            = new Dictionary<HexCoord, BuildingData>();

        /// <summary> 현재 존재하는 모든 건물 목록 (읽기 전용). </summary>
        public IReadOnlyDictionary<int, BuildingData> Buildings => _buildings;

        public BuildingPlacementUseCase(HexGrid grid)
        {
            _grid = grid;
        }

        /// <summary>
        /// 건물 배치 요청.
        ///
        /// 검증:
        ///   - 해당 좌표에 타일이 존재하는지
        ///   - 해당 타일이 일반 건물을 받아들이는지(AcceptsGeneralBuilding)
        ///     = 일반 지형(Normal) + 광산 없음 + 건물 없음.
        ///     🔴 이동 가능(IsWalkable)이 아니다. 건설 불가 타일(NoBuild)은 이동은 되지만
        ///        일반 건설은 막아야 하므로 두 판정은 서로 다르다.
        ///   - Castle이 아닌 건물은 자기 팀 타일에만 배치 가능
        ///
        /// 성공 시: BuildingData 생성 → 타일 상태 변경 → 이벤트 발행 → BuildingData 반환
        /// 실패 시: null 반환
        /// </summary>
        /// <param name="type">건물 종류</param>
        /// <param name="team">소속 팀</param>
        /// <param name="position">건물 배치 좌표</param>
        /// <param name="race">
        /// 해당 팀의 종족. 종족에 따라 건물 HP가 달라짐.
        /// 호출자(BuildingPlacementUI, NetworkBuildingController, GameBootstrapper)가
        /// GameRaceContext에서 조회하여 전달.
        /// </param>
        public BuildingData PlaceBuilding(BuildingType type, TeamId team, HexCoord position,
            RaceId race = RaceId.Human)
        {
            // MiningPost는 전용 메서드로 처리 (금광 타일 = 비이동 + 중립)
            if (type == BuildingType.MiningPost)
                return PlaceMiningPost(team, position, race);

            HexTile tile = _grid.GetTile(position);
            if (tile == null) return null;
            // 🔴 일반 건설 판정 — 이동 판정(IsWalkable)이 아니다.
            //    막혔거나(Blocked) 건설 불가 타일(NoBuild)이거나 광산이거나 이미 건물이 있으면 실패.
            if (!tile.AcceptsGeneralBuilding) return null;

            // Castle이 아닌 건물은 자기 팀 타일에만 배치 가능
            if (type != BuildingType.Castle && tile.Owner != team)
                return null;

            return PlaceBuildingInternal(type, team, position, tile, race);
        }

        /// <summary>
        /// MiningPost 배치. 금광 타일 전용.
        /// 조건: 막힌 타일 아님(TileKind != Blocked) + 광산 타일(MineKind != None)
        ///       + 건물 없음 + 인접 타일 중 하나 이상 팀 소유.
        /// 🔴 건설 불가 타일(NoBuild)은 여기서 통과시킨다 — 채굴소는 규칙 9의 예외다.
        /// </summary>
        /// <param name="team">소속 팀</param>
        /// <param name="position">배치 좌표</param>
        /// <param name="race">종족 (건물 HP 결정에 사용)</param>
        public BuildingData PlaceMiningPost(TeamId team, HexCoord position,
            RaceId race = RaceId.Human)
        {
            HexTile tile = _grid.GetTile(position);
            if (tile == null) return null;
            // 채굴소 판정: 막힌 타일 아님 + 광산 타일 + 건물 없음.
            if (!tile.AcceptsMiningPost) return null;
            // 위 프로퍼티의 !HasBuilding 과 뜻이 겹치지만, "건물이 있는가"의 권위는
            // 건물 딕셔너리(_buildingsByPosition)이므로 기존 검사도 그대로 남긴다.
            if (GetBuildingAt(position) != null) return null; // 이미 건물 있음

            // 인접 타일 중 하나 이상 팀 소유 필요
            if (!HasAdjacentTeamTile(position, team)) return null;

            return PlaceBuildingInternal(BuildingType.MiningPost, team, position, tile, race);
        }

        /// <summary>
        /// 시작 시 채굴소 직접 배치 (인접 타일 조건 무시).
        /// GameBootstrapper에서 초기 채굴소 설치에 사용.
        /// </summary>
        /// <param name="team">소속 팀</param>
        /// <param name="position">배치 좌표</param>
        /// <param name="race">종족 (건물 HP 결정에 사용)</param>
        public BuildingData PlaceMiningPostDirect(TeamId team, HexCoord position,
            RaceId race = RaceId.Human)
        {
            HexTile tile = _grid.GetTile(position);
            if (tile == null) return null;
            if (tile.MineKind == MineKind.None) return null;

            return PlaceBuildingInternal(BuildingType.MiningPost, team, position, tile, race);
        }

        /// <summary>
        /// 네트워크 클라이언트 측 건물 재생성 (ID 동기화 전용).
        /// 서버에서 이미 검증·배치 완료된 건물을 클라이언트에서 도메인 상태에 반영.
        /// 검증 없이 직접 등록하고 타일 상태를 변경하며 이벤트를 발행.
        /// 서버가 전달한 buildingId로 BuildingData를 생성하여 양측 ID를 일치시킴.
        /// </summary>
        /// <param name="buildingId">서버에서 발급한 건물 Id</param>
        /// <param name="type">건물 종류</param>
        /// <param name="team">소속 팀</param>
        /// <param name="position">건물 배치 좌표</param>
        /// <param name="race">종족 (건물 HP 결정에 사용)</param>
        /// <returns>생성된 BuildingData. 타일이 없으면 null.</returns>
        public BuildingData PlaceBuildingWithId(int buildingId, BuildingType type,
            TeamId team, HexCoord position, RaceId race = RaceId.Human)
        {
            HexTile tile = _grid.GetTile(position);
            if (tile == null) return null;

            int maxHp = BuildingStats.GetMaxHp(type, race);
            // ID 지정 생성자 사용 — 서버와 동일한 Id로 BuildingData 생성
            var building = new BuildingData(buildingId, type, team, position, maxHp);
            _buildings[building.Id] = building;
            _buildingsByPosition[position] = building; // 위치 역인덱스 동기화

            // 타일 상태 변경 — 건물이 생겼다는 사실만 기록한다.
            // (IsWalkable은 계산 프로퍼티라 직접 대입할 수 없고, 그럴 필요도 없다.)
            tile.HasBuilding = true;
            _grid.SetOwner(position, team);

            // 인접 타일 소유권 설정
            ClaimAdjacentTiles(position, team);

            // 이벤트 발행 → BuildingFactory가 프리팹 생성
            GameEvents.OnBuildingPlaced.OnNext(new BuildingPlacedEvent(building));
            GameEvents.OnTileOwnerChanged.OnNext(new TileOwnerChangedEvent(position, team));

            return building;
        }

        /// <summary>
        /// 건물 배치 공통 로직. 검증 통과 후 호출.
        /// </summary>
        /// <param name="type">건물 종류</param>
        /// <param name="team">소속 팀</param>
        /// <param name="position">배치 좌표</param>
        /// <param name="tile">배치할 타일 참조</param>
        /// <param name="race">종족 (건물 HP 결정에 사용)</param>
        private BuildingData PlaceBuildingInternal(BuildingType type, TeamId team,
            HexCoord position, HexTile tile, RaceId race = RaceId.Human)
        {
            int maxHp = BuildingStats.GetMaxHp(type, race);
            var building = new BuildingData(type, team, position, maxHp);
            _buildings[building.Id] = building;
            _buildingsByPosition[position] = building; // 위치 역인덱스 동기화

            // 타일 상태 변경: 건물 있음 + 소유권 설정
            // HasBuilding 이 켜지면 이동 가능 여부는 자동으로 false로 계산된다.
            tile.HasBuilding = true;
            _grid.SetOwner(position, team);

            // 인접 타일 소유권 설정 (건물 건설 시 주변 영토 확장)
            ClaimAdjacentTiles(position, team);

            // 이벤트 발행 → BuildingFactory가 프리팹 생성, HexTileView가 색상 변경
            GameEvents.OnBuildingPlaced.OnNext(new BuildingPlacedEvent(building));
            GameEvents.OnTileOwnerChanged.OnNext(new TileOwnerChangedEvent(position, team));

            return building;
        }

        /// <summary>
        /// 배치한 건물의 인접 타일을 같은 팀 소유로 바꾸고, 바뀐 타일마다 소유권 변경을 알린다.
        /// 단, 막힌 칸(TileKind.Blocked — 아무도 점령할 수 없는 칸)은 건너뛴다.
        /// </summary>
        private void ClaimAdjacentTiles(HexCoord position, TeamId team)
        {
            var neighbors = _grid.GetNeighbors(position);
            foreach (var neighbor in neighbors)
            {
                // ── 막힌 칸은 점령하지 않는다 (2026-12-22 수정) ──
                //
                // [규칙 근거]
                //   GameSystemRules/GameSystemRules_RandomMap.md 「무작위 맵 생성 규칙」
                //   5장 「런타임 동작」의 TileKind 표 — Blocked 칸은 「점령 X」.
                //   AcceptsCapture 는 HexTile 이 그 표를 코드로 옮긴 값이다
                //   (Blocked 이면 false, 나머지 칸 종류는 true).
                //   유닛이 걸어가며 땅을 칠하는 경로(TileOwnershipService)도 이미 같은 값으로
                //   막힌 칸을 건너뛴다. 이 줄로 건물 경로도 같은 규칙을 따르게 된다.
                //
                // [왜 이제 추가했나 — Red 진영 편향의 원인]
                //   예전에는 이 확인이 없어서, 건물을 지으면 주변 6칸 중 막힌 칸까지 자기 땅으로 셌다.
                //   그런데 맵에는 180° 대칭 짝이 없는 막힌 칸이 Red 성 쪽에만 있어서
                //   (진단 실측: 0행의 (4,0)·(6,0) — 그 사이 (5,0)에 건물을 지으면 둘 다 점령됨),
                //   그 자리에 건물을 지은 Red 만 땅을 1~2칸 공짜로 더 얻었다.
                //   점령 칸 수는 인구 상한(HexGrid.CountTilesOwnedBy)과 하네스의 타일 수 판정에
                //   그대로 들어가므로, 양쪽이 똑같이 플레이한 미러 경기에서도 Red 가 이기는 편향이 생겼다.
                //   밸런싱 하네스 진단(임시 로그 rb1 · 확인 스위치 rb1-skip)으로 원인을 확정한 뒤 고쳤다.
                //   경위·수치: Assets/_Project/Docs/_Tasks/2026-12-22/10_24_balancing-red-bias-diag/
                //   (Research.md 7절 진단 결과 · Plan.md 11절 수정 계획)
                //
                // [영향]
                //   짝이 있는 막힌 칸도 이제 점령되지 않으므로 양 팀 땅이 대칭으로 조금 줄 수 있다.
                //   Host(PlaceBuilding)·Client(PlaceBuildingWithId) 모두 이 메서드를 거치므로 역할별 차이는 없다.
                //   성·시작 채굴소도 같은 경로(PlaceBuildingInternal)를 거치지만, 그 주변은 맵 규칙 2
                //   (시작 영역 보호)로 막힌 칸이 올 수 없어 경기 시작 타일 수(팀당 12)는 그대로다.
                if (!neighbor.AcceptsCapture) continue;

                if (neighbor.Owner != team)
                {
                    _grid.SetOwner(neighbor.Coord, team);
                    GameEvents.OnTileOwnerChanged.OnNext(
                        new TileOwnerChangedEvent(neighbor.Coord, team));
                }
            }
        }

        /// <summary>
        /// 해당 좌표에 건물이 배치 가능한지 확인.
        /// InputHandler에서 건물 배치 팝업 표시 여부 판단에 사용.
        /// </summary>
        public bool CanPlaceBuilding(HexCoord position, TeamId team)
        {
            HexTile tile = _grid.GetTile(position);
            // 🔴 일반 건설 판정(AcceptsGeneralBuilding) + 소유권.
            //    이동 판정(IsWalkable)을 쓰면 건설 불가 타일(NoBuild)이 통과해 버린다.
            return tile != null && tile.AcceptsGeneralBuilding && tile.Owner == team;
        }

        /// <summary>
        /// 특정 건물 타입을 해당 좌표에 배치 가능한지 확인.
        /// MiningPost: 막힌 타일 아님 + 금광 + 건물 없음 + 인접 팀 타일.
        /// 일반 건물: 일반 건설 가능 타일(AcceptsGeneralBuilding) + 팀 소유.
        /// 🔴 어느 쪽도 IsWalkable(이동 가능)을 쓰지 않는다 — 판정이 서로 다르기 때문이다.
        /// </summary>
        public bool CanPlaceBuildingType(BuildingType type, HexCoord position, TeamId team)
        {
            HexTile tile = _grid.GetTile(position);
            if (tile == null) return false;

            if (type == BuildingType.MiningPost)
            {
                // AcceptsMiningPost = 막힌 타일 아님 + 광산 타일 + 건물 없음.
                // GetBuildingAt 은 뜻이 겹치지만 "건물이 있는가"의 권위라 그대로 둔다.
                return tile.AcceptsMiningPost
                    && GetBuildingAt(position) == null
                    && HasAdjacentTeamTile(position, team);
            }

            // 일반 건물: 일반 건설 판정 + 소유권. (IsWalkable 아님 — 위 주석 참조)
            return tile.AcceptsGeneralBuilding && tile.Owner == team;
        }

        /// <summary>
        /// 금광 타일에 채굴소 건설 가능한지 확인.
        /// InputHandler에서 금광 클릭 시 팝업 표시 여부 판단에 사용.
        /// </summary>
        public bool CanPlaceMiningPost(HexCoord position, TeamId team)
        {
            return CanPlaceBuildingType(BuildingType.MiningPost, position, team);
        }

        /// <summary>
        /// 인접 타일 중 하나 이상 해당 팀 소유인지 확인.
        /// </summary>
        private bool HasAdjacentTeamTile(HexCoord position, TeamId team)
        {
            var neighbors = _grid.GetNeighbors(position);
            foreach (var neighbor in neighbors)
            {
                if (neighbor.Owner == team)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Id로 건물 조회.
        /// NetworkHealthSync에서 클라이언트 측 HP 동기화 시 사용.
        /// </summary>
        public BuildingData GetBuilding(int buildingId)
        {
            _buildings.TryGetValue(buildingId, out BuildingData building);
            return building;
        }

        /// <summary>
        /// 좌표에 있는 건물 조회.
        /// 위치 역인덱스(_buildingsByPosition)로 O(n) → O(1)로 단축.
        /// </summary>
        public BuildingData GetBuildingAt(HexCoord position)
        {
            _buildingsByPosition.TryGetValue(position, out var building);
            return building;
        }

        /// <summary>
        /// 플레이어 철거 요청으로 건물을 제거한다.
        /// RemoveBuilding과 달리 OnBuildingDied 이벤트를 먼저 발행하여
        /// BuildingFactory(프리팹 관리)가 GameObject를 파괴할 수 있도록 한다.
        ///
        /// 처리 순서:
        ///   1) 건물 존재 확인
        ///   2) OnBuildingDied 이벤트 발행 → BuildingFactory가 _buildingObjects에서 GO를 찾아 Destroy
        ///   3) RemoveBuilding 호출 → 도메인 딕셔너리 제거 + 타일 상태 복구
        ///
        /// 근거: UnitCombatUseCase에서 건물 HP=0 파괴 시 동일 패턴 사용.
        ///   (ExecuteAttack 사망 분기: OnBuildingDied 발행 → RemoveBuilding 호출)
        ///
        /// 사망 이벤트 채널은 유닛(OnUnitDied) / 건물(OnBuildingDied) 둘로 분리되어 있어
        /// 건물 철거에서는 OnBuildingDied만 발행하면 된다.
        /// </summary>
        /// <param name="buildingId">철거할 건물 Id</param>
        /// <returns>성공 시 true, 건물이 없으면 false</returns>
        public bool DemolishBuilding(int buildingId)
        {
            // 건물 조회 — 없으면 즉시 false 반환
            if (!_buildings.TryGetValue(buildingId, out var building))
                return false;

            // Castle은 어떤 경로로 불려도 철거되지 않는다(건물 철거 시스템 규칙 1).
            //   철거는 OnBuildingDied 를 발행하므로, 막지 않으면 경기가 그대로 끝난다.
            if (!BuildingTypeHelper.CanDemolish(building.Type))
                return false;

            // OnBuildingDied 이벤트 발행 → BuildingFactory가 자신의 GameObject를 Destroy.
            // UnitCombatUseCase의 건물 HP=0 파괴 경로와 동일한 패턴(분리된 이벤트 사용).
            GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(building));

            // 도메인 딕셔너리에서 제거 + 타일 상태(HasBuilding, 소유권) 복구
            return RemoveBuilding(buildingId);
        }

        /// <summary>
        /// 건물을 목록에서 제거하고 타일을 이동 가능 상태로 복구.
        /// UnitCombatUseCase에서 건물 HP가 0 이하가 되었을 때 호출.
        /// 철거 시에는 OnBuildingDied 발행이 포함된 DemolishBuilding을 사용할 것.
        /// </summary>
        public bool RemoveBuilding(int buildingId)
        {
            if (_buildings.TryGetValue(buildingId, out var building))
            {
                HexTile tile = _grid.GetTile(building.Position);
                if (tile != null)
                {
                    // 건물이 사라졌다는 사실만 기록한다.
                    // 예전에는 "금광 타일이면 되돌리지 않는다"는 가드가 필요했지만,
                    // 이제 IsWalkable 계산식이 MineKind == None을 이미 요구하므로
                    // 광산 타일은 HasBuilding을 false로 내려도 계속 이동 불가로 계산된다.
                    // (막힌 지형 TileKind.Blocked도 같은 이유로 자동 유지된다.)
                    tile.HasBuilding = false;

                    // 채굴소(MiningPost)가 파괴된 경우:
                    // 해당 타일의 소유권을 Neutral로 되돌려서 타일 색상이 중립으로 복귀하도록 처리.
                    // Castle/Barracks는 파괴 시 영토 변화가 필요 없으므로 MiningPost만 처리한다.
                    // HexTileView가 OnTileOwnerChanged 이벤트를 구독하고 있어,
                    // 이벤트 발행만으로 싱글/멀티 양쪽 클라이언트에서 색상이 자동 갱신된다.
                    if (building.Type == BuildingType.MiningPost)
                    {
                        _grid.SetOwner(building.Position, TeamId.Neutral);
                        GameEvents.OnTileOwnerChanged.OnNext(
                            new TileOwnerChangedEvent(building.Position, TeamId.Neutral));
                    }
                }

                // 위치 역인덱스에서도 동기 제거 — 동일 인스턴스인 경우에만 제거 (업그레이드 도중 안전성)
                if (_buildingsByPosition.TryGetValue(building.Position, out var indexed) &&
                    ReferenceEquals(indexed, building))
                {
                    _buildingsByPosition.Remove(building.Position);
                }
                if (!_buildings.Remove(buildingId)) return false;

                // 사망 이벤트는 등록된 건물을 조회하는 구독자를 위해 제거 전에 발행된다.
                // 경로 갱신은 HasBuilding과 두 인덱스의 변경이 모두 끝난 이 시점에 알린다.
                // 그래야 사망 콜백에서 계산된 이전 지형의 캐시를 다시 사용하지 않는다.
                GameEvents.OnBuildingRemoved.OnNext(new BuildingRemovedEvent(building));
                return true;
            }
            return false;
        }

        /// <summary>
        /// 모든 건물 제거. 맵 전환 시 호출.
        /// </summary>
        public void Clear()
        {
            _buildings.Clear();
            _buildingsByPosition.Clear();
        }

        // ====================================================================
        // 업그레이드
        // ====================================================================

        /// <summary>
        /// 서버/싱글플레이 측 건물 업그레이드 실행.
        /// 기존 BuildingData를 제거하고 다음 단계의 BuildingData로 교체한다.
        /// 타일의 IsWalkable·소유권은 그대로 유지된다(건물이 계속 존재).
        ///
        /// 검증 항목 (외부 골드 검증은 호출자 책임):
        ///   - 건물 존재 여부
        ///   - 다음 단계 존재 여부 (CanUpgrade)
        ///
        /// 흐름:
        ///   1) 기존 BuildingData 조회
        ///   2) NextStage 타입 결정
        ///   3) 기존 BuildingData를 _buildings에서 제거
        ///   4) 새 BuildingType + 새 HP로 BuildingData 생성 (새 Id 자동 발급)
        ///   5) GameEvents.OnBuildingUpgraded 발행 → BuildingFactory가 GO 교체
        /// </summary>
        /// <param name="buildingId">업그레이드 대상 건물 Id.</param>
        /// <param name="race">건물 소유 종족 (새 단계 HP 결정에 사용).</param>
        /// <returns>업그레이드 후 생성된 새 BuildingData. 실패 시 null.</returns>
        public BuildingData UpgradeBuilding(int buildingId, RaceId race = RaceId.Human)
        {
            // 1) 기존 건물 조회
            if (!_buildings.TryGetValue(buildingId, out var oldBuilding))
                return null;

            // 2) 다음 단계 타입 결정
            BuildingType? nextOpt = BuildingTypeHelper.GetNextStage(oldBuilding.Type);
            if (!nextOpt.HasValue) return null;
            BuildingType nextType = nextOpt.Value;

            // 3) 기존 BuildingData 제거. 타일 IsWalkable/Owner는 그대로 유지.
            _buildings.Remove(buildingId);

            // 4) 새 BuildingData 생성. 새 HP 적용. Id는 자동 발급.
            int newMaxHp = BuildingStats.GetMaxHp(nextType, race);
            var newBuilding = new BuildingData(nextType, oldBuilding.Team, oldBuilding.Position, newMaxHp);
            _buildings[newBuilding.Id] = newBuilding;
            // 위치 역인덱스 교체 — 같은 타일에 새 인스턴스 매핑
            _buildingsByPosition[newBuilding.Position] = newBuilding;

            // 5) 이벤트 발행 → BuildingFactory가 새 프리팹 생성 후 기존 GO 제거 (빈 타일 방지)
            GameEvents.OnBuildingUpgraded.OnNext(new BuildingUpgradedEvent(buildingId, newBuilding));

            return newBuilding;
        }

        /// <summary>
        /// 네트워크 클라이언트 측 업그레이드 적용 (서버에서 생성된 새 BuildingId를 그대로 사용).
        /// 서버가 검증·실행한 결과를 클라이언트에 동기화할 때 사용.
        /// 검증 없이 직접 도메인 상태를 변경하고 이벤트를 발행.
        /// </summary>
        /// <param name="oldBuildingId">업그레이드 이전 건물 Id (제거 대상).</param>
        /// <param name="newBuildingId">서버가 새로 발급한 건물 Id.</param>
        /// <param name="newType">새 BuildingType (다음 단계).</param>
        /// <param name="race">건물 소유 종족 (HP 결정에 사용).</param>
        /// <returns>생성된 새 BuildingData. 위치 정보가 없으면 null.</returns>
        public BuildingData UpgradeBuildingWithId(int oldBuildingId, int newBuildingId,
            BuildingType newType, RaceId race = RaceId.Human)
        {
            // 위치/팀 정보를 알기 위해 기존 BuildingData가 필요.
            if (!_buildings.TryGetValue(oldBuildingId, out var oldBuilding))
                return null;

            TeamId team = oldBuilding.Team;
            HexCoord position = oldBuilding.Position;

            // 기존 BuildingData 제거. 타일 상태는 그대로 유지.
            _buildings.Remove(oldBuildingId);

            // 서버와 동일한 Id로 새 BuildingData 생성.
            int newMaxHp = BuildingStats.GetMaxHp(newType, race);
            var newBuilding = new BuildingData(newBuildingId, newType, team, position, newMaxHp);
            _buildings[newBuilding.Id] = newBuilding;
            // 위치 역인덱스 교체
            _buildingsByPosition[position] = newBuilding;

            // 이벤트 발행 — BuildingFactory가 새 프리팹 생성 후 기존 GO 제거
            GameEvents.OnBuildingUpgraded.OnNext(new BuildingUpgradedEvent(oldBuildingId, newBuilding));

            return newBuilding;
        }
    }
}
