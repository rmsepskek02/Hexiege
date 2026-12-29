// ============================================================================
// UnitMovementUseCase.cs
// 유닛 이동 명령을 처리하는 UseCase.
//
// 흐름:
//   1. InputHandler가 "유닛을 선택한 뒤 타일을 클릭"하면 이 UseCase 호출
//   2. FlowFieldService에서 목적지에 해당하는 플로우 필드 조회 (캐시 또는 즉시 계산)
//   3. 플로우 필드의 GetPath(start)로 목적지까지의 경로 리스트를 받는다
//   4. Presentation 레이어(UnitView)가 경로를 받아 시각적 이동 처리
//
// 플로우 필드 도입(2026-04-25):
//   기존: 유닛마다 A* 호출 + 아군 Position/ClaimedTile 차단으로 좁은 통로에서 막힘
//   변경: 같은 목적지로 향하는 유닛들이 하나의 플로우 필드를 공유 (O(1) 조회)
//        아군 점유 타일은 차단하지 않음 → 시각적 겹침은 TileSlotManager가 분산
//
// 이 UseCase는 논리적 이동만 담당 (데이터 변경 + 이벤트 발행).
// 실제 화면상 Lerp 이동 애니메이션은 UnitView(Presentation)가 처리.
//
// Application 레이어 — Domain에 의존, Unity에 직접 의존하지 않음.
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using Hexiege.Domain;
using Hexiege.Application.Combat.Sequencing;

namespace Hexiege.Application
{
    public class UnitMovementUseCase : IDisposable
    {
        // 경로 계산 및 타일 점령에 사용할 그리드 참조
        private readonly HexGrid _grid;

        // 플로우 필드 캐시 서비스 — 목적지별 BFS 결과를 공유한다.
        private readonly FlowFieldService _flowFieldService;

        // 월드↔헥스 좌표 변환기. Core(HexMetrics) 의존을 피하기 위한 인터페이스 주입.
        private readonly IHexCoordinateMapper _mapper;

        // 이동 시 위치 역인덱스 동기화를 위해 UnitSpawnUseCase 참조 보관.
        // ProcessStep에서 unit.Position 갱신 직후 _unitSpawn.NotifyUnitMoved(from, to) 호출.
        private readonly UnitSpawnUseCase _unitSpawn;

        public UnitMovementUseCase(HexGrid grid, UnitSpawnUseCase unitSpawn,
            FlowFieldService flowFieldService, IHexCoordinateMapper mapper)
        {
            _grid = grid;
            _unitSpawn = unitSpawn;
            _flowFieldService = flowFieldService;
            _mapper = mapper;
        }

        /// <summary>
        /// 구독 해제. 게임 종료/재경기 시 GameBootstrapper가 호출.
        /// 현재 구독 대상이 없으므로 본문은 비어 있으나, IDisposable 계약과
        /// 외부 호출부(_unitMovement?.Dispose()) 호환을 위해 메서드는 유지한다.
        /// </summary>
        public void Dispose()
        {
        }

        /// <summary>
        /// 유닛에게 목표 타일로 이동 명령을 내림.
        ///
        /// 동작:
        ///   1) FlowFieldService에서 target에 해당하는 플로우 필드를 가져온다.
        ///      (캐시 미존재 시 BFS 1회 계산, 187타일 기준 1ms 미만)
        ///   2) field.GetPath(unit.Position)로 시작점부터 목적지까지의 경로를 만든다.
        ///   3) 경로가 유효(길이 ≥ 2)하면 그대로 반환.
        ///
        /// 반환:
        ///   이동 경로 리스트 (시작점 포함). 이동 불가 시 null.
        ///   목적지가 non-walkable(성/건물)이라도 GetPath()가 마지막에 목적지를 덧붙여 주므로
        ///   UnitView는 마지막 타일 방향으로 Lerp 이동 → 공격을 시작할 수 있다.
        ///
        /// 차단 목록:
        ///   플로우 필드는 walkable 여부만 본다. 아군 점유 타일을 차단하지 않으므로
        ///   유닛이 많아져도 경로가 막혀 멈추는 현상이 사라진다.
        ///   대신 같은 타일에 여러 유닛이 모일 수 있으므로 TileSlotManager가
        ///   시각적 위치를 분산시킨다.
        /// </summary>
        /// <param name="unit">이동할 유닛 데이터</param>
        /// <param name="target">목표 타일 좌표</param>
        /// <returns>경로 리스트(시작점 포함). 이동 불가 시 null.</returns>
        public List<HexCoord> RequestMove(UnitData unit, HexCoord target)
        {
            if (unit == null) return null;
            return RequestMoveCore(
                unit.Position,
                target,
                allowBlockedAuthoritativeStartEgress: true);
        }

        /// <summary>
        /// 생산 직후와 이동 중 재경로가 공유하는 랠리 목적지 선택이다.
        /// 원래 깃발 칸을 기준으로 거리 0, 1, 2, 3의 고리를 순서대로 검사하고,
        /// 첫 성공 고리 안에서는 실제 경로가 가장 짧은 이동 가능 칸을 고른다.
        /// 같은 길이는 방향 순서를 유지한다. 건물 접근용 이동 불가 종점은 선택하지 않는다.
        /// Root가 주어지면 모든 후보가 기존 권위 Root/revision 검증을 통과해야 한다.
        /// </summary>
        public UnitRallyPathResult RequestRallyPath(UnitData unit, HexCoord rally,
            Vector3? simulationRootDomain = null, ulong environmentRevision = 0)
        {
            if (unit == null || !unit.IsAlive || _grid == null || _flowFieldService == null)
                return new UnitRallyPathResult(UnitRallyPathStatus.ProviderFailure,
                    new UnitPathRequestResult(UnitPathRequestStatus.ProviderFailure, null,
                        unit != null ? unit.Position : default, default, rally, environmentRevision));

            if (simulationRootDomain.HasValue)
            {
                // 후보가 모두 막혀 있어도 권위 입력 검증은 생략하지 않는다.
                UnitPathRequestResult validation = RequestAuthoritativeRepath(unit,
                    simulationRootDomain.Value, rally, environmentRevision);
                if (validation.Status == UnitPathRequestStatus.ProviderFailure
                    || validation.Status == UnitPathRequestStatus.InvalidStart
                    || validation.Status == UnitPathRequestStatus.InvalidGoal)
                    return new UnitRallyPathResult(UnitRallyPathStatus.ProviderFailure, validation);
            }

            for (int range = 0; range <= 3; range++)
            {
                bool found = false;
                int bestLength = int.MaxValue;
                UnitRallyPathResult best = default;
                // 고리 순회 시작·진행 방향은 팀 상대 순서(Blue 현행, Red 180도 회전).
                // 절대 순서를 양쪽에 쓰면 동길이 후보 중 한쪽 진영만 전방 쪽 칸을 고른다.
                HexCoord candidate = rally;
                for (int k = 0; k < range; k++)
                    candidate += HexDirectionExtensions
                        .DirectionForTeamOrder(unit.Team, 4).Offset();

                int directions = range == 0 ? 1 : HexDirectionExtensions.Count;
                for (int dir = 0; dir < directions; dir++)
                {
                    int steps = range == 0 ? 1 : range;
                    for (int step = 0; step < steps; step++)
                    {
                        if (IsWalkable(candidate))
                        {
                            UnitPathRequestResult request;
                            if (simulationRootDomain.HasValue)
                            {
                                request = RequestAuthoritativeRepath(unit,
                                    simulationRootDomain.Value, candidate, environmentRevision);
                            }
                            else
                            {
                                List<HexCoord> path = RequestMove(unit, candidate);
                                request = new UnitPathRequestResult(
                                    unit.Position == candidate ? UnitPathRequestStatus.EmptySameTile
                                        : path != null ? UnitPathRequestStatus.Success
                                        : UnitPathRequestStatus.Unreachable,
                                    path, unit.Position, unit.Position, candidate, environmentRevision);
                            }

                            // 공급 실패/권위 시작점 오류를 '주변 후보 없음'으로 바꾸지 않는다.
                            if (request.Status == UnitPathRequestStatus.ProviderFailure
                                || request.Status == UnitPathRequestStatus.InvalidStart
                                || request.Status == UnitPathRequestStatus.InvalidGoal)
                                return new UnitRallyPathResult(UnitRallyPathStatus.ProviderFailure, request);

                            // 논리 타일은 아직 이전 칸이고 Root만 다음 칸에 들어간 순간에는
                            // 이전 칸을 '이미 도착'으로 삼지 않는다. 기존 중심 완료 계약이
                            // 실제 같은 타일을 요구하므로 안전하게 접근 가능한 다른 후보를 고른다.
                            bool sameTile = request.Status == UnitPathRequestStatus.EmptySameTile
                                && (!simulationRootDomain.HasValue
                                    || request.RootTile == request.AuthoritativeStart);
                            int length = sameTile ? 1
                                : request.IsSuccess ? request.Path.Count : int.MaxValue;
                            if (length < bestLength)
                            {
                                found = true;
                                bestLength = length;
                                best = new UnitRallyPathResult(length == 1
                                    ? UnitRallyPathStatus.CurrentTileSelected
                                    : UnitRallyPathStatus.PathFound, request);
                            }
                        }
                        if (range > 0)
                            candidate = HexDirectionExtensions
                                .DirectionForTeamOrder(unit.Team, dir).Neighbor(candidate);
                    }
                }
                if (found) return best;
            }
            return new UnitRallyPathResult(UnitRallyPathStatus.NoReachableCandidate,
                new UnitPathRequestResult(UnitPathRequestStatus.Unreachable, null,
                    unit.Position, simulationRootDomain.HasValue && _mapper != null
                        ? _mapper.WorldToHex(simulationRootDomain.Value) : unit.Position,
                    rally, environmentRevision));
        }

        /// <summary>
        /// 전투 추격이 타겟의 현재 타일까지 접근할 때 사용하는 서버 경로다.
        /// 타겟 타일이 건물처럼 이동 불가여도 FlowField의 목적지 인접 seed를 사용해
        /// 마지막 접촉 타일까지 경로를 만들며, 중간의 건물과 완전 차단 지형은 통과하지 않는다.
        /// 실제 이동과 공격 사거리 진입 판정은 UnitView의 단일 Authoritative Locomotion이
        /// 담당하므로 이 메서드는 UnitData나 Root를 변경하지 않는다.
        /// </summary>
        public List<HexCoord> RequestCombatApproachPath(
            UnitData unit,
            HexCoord target)
            => RequestMove(unit, target);

        /// <summary>
        /// 도메인 유닛 상태를 변경하지 않고 명시한 출발 타일에서 목표까지 경로만 계산한다.
        /// 이동 중 Root보다 앞선 타일의 후속 경로를 준비할 때 사용하며, 이 메서드 호출만으로
        /// UnitData.Position, 위치 역인덱스 또는 이동 이벤트가 바뀌어서는 안 된다.
        /// 이 staged 출발점은 권위 위치임을 증명할 수 없으므로 non-walkable start egress를
        /// 허용하지 않는다. 해당 예외는 UnitData.Position을 직접 읽는 RequestMove에만 한정한다.
        /// 실제 위치 커밋은 waypoint 소비와 독립적으로, UnitView가 관측한 Root 경계 통과를
        /// 공용 spatial transition API에 전달해 수행한다.
        /// </summary>
        /// <param name="start">경로 계산에만 사용할 명시적 출발 타일</param>
        /// <param name="target">목표 타일 좌표</param>
        /// <returns>start를 포함한 경로. 이동 불가 또는 이미 도착한 경우 null.</returns>
        public List<HexCoord> RequestMoveFrom(HexCoord start, HexCoord target)
            => RequestMoveCore(
                start,
                target,
                allowBlockedAuthoritativeStartEgress: false);

        /// <summary>
        /// 재탐색 시 권위 논리 타일, 현재 Simulation Root 타일, 호출자가 관측한 최신
        /// walkability revision을 한 경계에서 검증한다. 성공 경로의 첫 타일은 항상
        /// UnitData.Position이며 Root가 현재/인접 진행 구간을 벗어나면 스냅 없이 거부한다.
        /// </summary>
        public UnitPathRequestResult RequestAuthoritativeRepath(
            UnitData unit,
            Vector3 simulationRootDomain,
            HexCoord target,
            ulong environmentRevision)
        {
            HexCoord authoritativeStart = unit != null ? unit.Position : default;
            HexCoord rootTile = _mapper != null
                ? _mapper.WorldToHex(simulationRootDomain)
                : default;
            if (unit == null || !unit.IsAlive || _grid == null || _mapper == null)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.ProviderFailure, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }
            if (!_grid.HasTile(authoritativeStart)
                || !_grid.HasTile(rootTile)
                || HexCoord.Distance(authoritativeStart, rootTile) > 1)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.InvalidStart, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }
            if (!_grid.HasTile(target))
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.InvalidGoal, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }
            if (authoritativeStart == target)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.EmptySameTile, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }
            if (_flowFieldService == null)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.ProviderFailure, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }

            HexFlowField field = _flowFieldService.GetOrComputeAtRevision(
                target, environmentRevision);
            if (field == null)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.ProviderFailure, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }

            List<HexCoord> path = field.GetPath(authoritativeStart);
            if (path == null)
                path = TryBuildBlockedStartEgressPath(field, authoritativeStart);
            if (path == null || path.Count < 2)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.Unreachable, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }
            if (path[0] != authoritativeStart)
            {
                return new UnitPathRequestResult(
                    UnitPathRequestStatus.ProviderFailure, null,
                    authoritativeStart, rootTile, target, environmentRevision);
            }

            return new UnitPathRequestResult(
                UnitPathRequestStatus.Success, path,
                authoritativeStart, rootTile, target,
                _flowFieldService.WalkabilityRevision);
        }

        private List<HexCoord> RequestMoveCore(
            HexCoord start,
            HexCoord target,
            bool allowBlockedAuthoritativeStartEgress)
        {
            // FlowFieldService 미주입 방어 — Bootstrap 와이어링 누락 시 명시적 null 반환.
            if (_flowFieldService == null) return null;

            HexFlowField field = _flowFieldService.GetOrCompute(target);
            if (field == null) return null;

            List<HexCoord> path = field.GetPath(start);

            // 건물 생성으로 유닛이 현재 점유 중인 권위 타일만 non-walkable이 될 수 있다.
            // FlowField는 walkable 타일만 키로 가지므로 일반 조회는 이 경우 null이지만,
            // 현재 타일에서 인접 walkable 타일로 빠져나가는 첫 edge는 이동 규칙상 허용된다.
            // 중간 차단 타일을 허용하지 않도록 인접 타일부터는 기존 FlowField 경로만 사용한다.
            if (path == null && allowBlockedAuthoritativeStartEgress)
                path = TryBuildBlockedStartEgressPath(field, start);

            // 경로가 없거나 1칸짜리(이미 도착)라면 이동 불가로 처리.
            // 단, target이 non-walkable이고 경로 끝에 target이 덧붙여진 경우(길이 2 이상)는 정상.
            if (path == null || path.Count < 2) return null;

            return path;
        }

        private List<HexCoord> TryBuildBlockedStartEgressPath(
            HexFlowField field,
            HexCoord start)
        {
            if (_grid == null)
                return null;

            HexTile startTile = _grid.GetTile(start);
            if (startTile == null || startTile.IsWalkable)
                return null;

            List<HexCoord> neighbors = _grid.GetWalkableNeighborCoords(start);
            List<HexCoord> bestPath = null;
            int bestRank = int.MaxValue;

            for (int index = 0; index < neighbors.Count; index++)
            {
                HexCoord neighbor = neighbors[index];
                List<HexCoord> candidate = field.GetPath(neighbor);
                if (candidate == null || candidate.Count == 0)
                    continue;

                // 동길이 타이브레이크는 절대 좌표(Q→R)가 아니라 목적지 방향
                // 상대 순서 순위다. Q→R은 북행/남행 중 한쪽에만 유리하다.
                HexDirection? dir = HexDirectionExtensions.DirectionBetween(start, neighbor);
                int rank = dir.HasValue
                    ? HexDirectionExtensions.DirectionRankToward(start, field.Destination, dir.Value)
                    : int.MaxValue;
                bool isShorter = bestPath == null
                    || candidate.Count < bestPath.Count;
                bool isRankFirst = bestPath != null
                    && candidate.Count == bestPath.Count
                    && rank < bestRank;
                if (!isShorter && !isRankFirst)
                    continue;

                bestPath = candidate;
                bestRank = rank;
            }

            if (bestPath == null)
                return null;

            var egressPath = new List<HexCoord>(bestPath.Count + 1)
            {
                start
            };
            egressPath.AddRange(bestPath);
            return egressPath;
        }

        /// <summary>
        /// 유닛의 실제 위치(Root)가 건물 칸 안에 붙어 있을 때, 경로 맨 앞에 그 건물 칸을 넣어
        /// "건물 칸 → 걸을 수 있는 이웃 칸 → 목적지" 순서로 걸어 나오게 한다.
        ///
        /// 왜 필요한가(초급자용 설명):
        ///   경로 계산은 논리 칸(unit.Position)에서 시작한다. 그런데 건물과 싸운 유닛의 몸은
        ///   건물 칸 안에 살짝 들어가 있어, 논리 칸에서 시작하는 경로에는 "지금 서 있는 칸"이 없다.
        ///   이동 검사는 경로에 없는 칸을 모두 거부하므로 유닛이 한 발도 떼지 못한다.
        ///   지금 서 있는 칸을 경로의 출발점으로 적어 주면 기존 "막힌 출발 칸에서 빠져나오기"
        ///   규칙이 그대로 적용된다. 논리 위치와 타일 점유는 여기서 바꾸지 않는다.
        ///
        /// 반환: 접촉 상태가 아니면 받은 경로 그대로. 나올 이웃 칸이 하나도 없으면 null.
        /// </summary>
        /// <param name="unit">이동할 유닛</param>
        /// <param name="rootTile">실제 위치가 속한 타일</param>
        /// <param name="target">경로의 최종 목적지</param>
        /// <param name="path">논리 칸에서 시작하는 경로(같은 칸·실패면 null)</param>
        public List<HexCoord> AttachBlockedContactStart(
            UnitData unit,
            HexCoord rootTile,
            HexCoord target,
            List<HexCoord> path)
        {
            if (unit == null || _grid == null || !_grid.HasTile(rootTile)
                || HexCoord.Distance(unit.Position, rootTile) != 1
                || IsWalkable(rootTile))
                return path;

            // 붙어 있는 건물이 목적지면 나올 이유가 없다. 접촉을 유지하는 두 칸 경로를 쓴다.
            if (target == rootTile)
                return new List<HexCoord> { unit.Position, rootTile };
            if (path != null && path.Count > 0 && path[0] == rootTile)
                return path;

            List<HexCoord> route;
            if (IsWalkable(unit.Position))
            {
                // 가장 흔한 경우: 원래 서 있던 앞 칸으로 되돌아 나온 뒤 기존 경로를 이어 간다.
                route = target == unit.Position
                    ? new List<HexCoord> { unit.Position }
                    : path;
            }
            else
            {
                route = FindSharedNeighborRoute(unit.Position, rootTile, target);
            }
            if (route == null || route.Count == 0)
                return null;

            var attached = new List<HexCoord>(route.Count + 1) { rootTile };
            attached.AddRange(route);
            return attached;
        }

        /// <summary>
        /// 원래 서 있던 논리 칸에도 건물이 생긴 드문 경우의 탈출구를 찾는다.
        /// 몸이 있는 칸과 논리 칸 양쪽에 모두 이웃한 걸을 수 있는 칸만 후보다. 그래야 몸도
        /// 논리 위치도 한 칸씩만 움직인다(순간이동·건너뛰기 없음). 짧은 경로가 우선이다.
        /// </summary>
        private List<HexCoord> FindSharedNeighborRoute(
            HexCoord authoritativeTile,
            HexCoord rootTile,
            HexCoord target)
        {
            List<HexCoord> best = null;
            int bestRank = int.MaxValue;
            for (int direction = 0; direction < HexDirectionExtensions.Count; direction++)
            {
                var hexDirection = (HexDirection)direction;
                HexCoord neighbor = hexDirection.Neighbor(rootTile);
                if (HexCoord.Distance(neighbor, authoritativeTile) != 1 || !IsWalkable(neighbor))
                    continue;

                List<HexCoord> candidate = neighbor == target
                    ? new List<HexCoord> { neighbor }
                    : RequestMoveFrom(neighbor, target);
                if (candidate == null)
                    continue;

                // 길이가 같으면 다른 경로 선택과 똑같이 목적지 방향 상대 순위로 정한다.
                int rank = HexDirectionExtensions.DirectionRankToward(rootTile, target, hexDirection);
                if (best == null || candidate.Count < best.Count
                    || (candidate.Count == best.Count && rank < bestRank))
                {
                    best = candidate;
                    bestRank = rank;
                }
            }
            return best;
        }

        /// <summary>
        /// 특정 좌표의 타일이 이동 가능(walkable)한지 확인.
        /// UnitView에서 경로 마지막 타일이 건물 타일인지 판단하는 데 사용.
        /// 그리드에 존재하지 않는 좌표는 false 반환 (이동 불가).
        /// </summary>
        /// <param name="coord">확인할 타일 좌표</param>
        /// <returns>타일이 존재하고 walkable이면 true, 아니면 false</returns>
        public bool IsWalkable(HexCoord coord)
        {
            HexTile tile = _grid.GetTile(coord);
            return tile != null && tile.IsWalkable;
        }

        /// <summary>
        /// 호출자 버퍼에 담긴 공간 전이가 현재 커밋 타일부터 끊김 없이 인접하는지 검사한다.
        /// 컬렉션을 생성하거나 유닛 상태를 변경하지 않는 순수 검증 seam이다.
        /// </summary>
        public static bool IsValidSpatialTransitionChain(
            HexCoord committedTile,
            IReadOnlyList<HexCoord> transitions,
            int transitionCount)
        {
            if (transitions == null
                || transitionCount < 0
                || transitionCount > transitions.Count)
            {
                return false;
            }

            HexCoord previous = committedTile;
            for (int index = 0; index < transitionCount; index++)
            {
                HexCoord next = transitions[index];
                if (HexCoord.Distance(previous, next) != 1)
                    return false;

                previous = next;
            }

            return true;
        }

        /// <summary>
        /// 공간 전이 전체를 커밋 전에 검사한다. 실패하거나 성공해도 이 단계에서는
        /// UnitData, 위치 인덱스, 이동 이벤트를 변경하지 않는다.
        /// </summary>
        public bool TryPreflightSpatialTransitions(
            UnitData unit,
            IReadOnlyList<HexCoord> transitions,
            int transitionCount)
            => PreflightSpatialTransitions(
                unit, transitions, transitionCount).IsSuccess;

        public UnitSpatialPreflightResult PreflightSpatialTransitions(
            UnitData unit,
            IReadOnlyList<HexCoord> transitions,
            int transitionCount)
        {
            if (unit == null || !unit.IsAlive || _grid == null || _unitSpawn == null)
            {
                return new UnitSpatialPreflightResult(
                    UnitSpatialPreflightStatus.InvalidUnitOrDependency,
                    default,
                    -1);
            }
            if (transitions == null
                || transitionCount < 0
                || transitionCount > transitions.Count)
            {
                return new UnitSpatialPreflightResult(
                    UnitSpatialPreflightStatus.InvalidChain,
                    default,
                    -1);
            }

            HexCoord previous = unit.Position;
            for (int index = 0; index < transitionCount; index++)
            {
                HexCoord next = transitions[index];
                if (HexCoord.Distance(previous, next) != 1)
                {
                    return new UnitSpatialPreflightResult(
                        UnitSpatialPreflightStatus.InvalidChain,
                        next,
                        index);
                }
                previous = next;
            }

            for (int index = 0; index < transitionCount; index++)
            {
                HexTile tile = _grid.GetTile(transitions[index]);
                UnitSpatialPreflightResult tileResult = ClassifySpatialTile(
                    tile != null,
                    tile != null && tile.IsWalkable,
                    transitions[index],
                    index);
                if (!tileResult.IsSuccess)
                    return tileResult;
            }

            return UnitSpatialPreflightResult.Success();
        }

        /// <summary>
        /// grid 조회 자체와 typed 의미를 분리한 순수 seam이다. Missing/NonWalkable의
        /// offending tile/index 보존을 Unity scene 없이 결정적으로 검증할 수 있다.
        /// </summary>
        public static UnitSpatialPreflightResult ClassifySpatialTile(
            bool tileExists,
            bool tileWalkable,
            HexCoord tile,
            int transitionIndex)
        {
            if (!tileExists)
            {
                return new UnitSpatialPreflightResult(
                    UnitSpatialPreflightStatus.MissingTile,
                    tile,
                    transitionIndex);
            }
            if (!tileWalkable)
            {
                return new UnitSpatialPreflightResult(
                    UnitSpatialPreflightStatus.NonWalkable,
                    tile,
                    transitionIndex);
            }
            return UnitSpatialPreflightResult.Success();
        }

        /// <summary>
        /// 바로 앞에서 성공한 preflight 결과를 커밋한다. 모든 Position/위치 역인덱스를 먼저
        /// 순서대로 반영한 뒤 OnUnitMoved 이벤트를 두 번째 순회에서 발행한다.
        /// 입력 실패 반환 경로는 없으며 예상 밖 예외는 호출자가 기록하고 다시 던진다.
        /// </summary>
        public void CommitPreflightedSpatialTransitionsPreservingFacing(
            UnitData unit,
            IReadOnlyList<HexCoord> transitions,
            int transitionCount)
        {
            HexCoord source = unit.Position;
            HexDirection preservedFacing = unit.Facing;
            try
            {
                for (int index = 0; index < transitionCount; index++)
                {
                    HexCoord from = index == 0
                        ? source
                        : transitions[index - 1];
                    HexCoord to = transitions[index];
                    unit.Position = to;
                    _unitSpawn.NotifyUnitMoved(unit, from, to);
                }

                for (int index = 0; index < transitionCount; index++)
                {
                    HexCoord from = index == 0
                        ? source
                        : transitions[index - 1];
                    HexCoord to = transitions[index];
                    GameEvents.OnUnitMoved.OnNext(
                        new UnitMovedEvent(unit.Id, from, to));
                }
            }
            finally
            {
                unit.Facing = preservedFacing;
            }
        }

        /// <summary>
        /// Legacy waypoint 의미로 경로 상의 타일 하나를 이동 처리한다.
        /// ReducerAuthoritative 경로는 이 메서드가 아니라 공간 전이 preflight/commit API를 사용한다.
        ///
        /// 처리 내용:
        ///   1. 이동 방향 계산 → UnitData.Facing 업데이트
        ///   2. UnitData.Position 업데이트
        ///   3. 이동 이벤트 발행
        ///
        /// 타일 소유권 갱신은 TileOwnershipService.Tick()이 매 프레임 물리 위치 기반으로 처리한다.
        /// </summary>
        /// <param name="unit">이동 중인 유닛</param>
        /// <param name="from">출발 타일 좌표</param>
        /// <param name="to">도착 타일 좌표</param>
        public void ProcessStep(UnitData unit, HexCoord from, HexCoord to)
        {
            // 이동 방향 계산 → 스프라이트 방향 전환에 사용
            HexDirection dir = FacingDirection.FromCoords(from, to);
            unit.Facing = dir;

            // 유닛 위치 업데이트
            unit.Position = to;

            // 위치 역인덱스 동기화 — UnitSpawnUseCase._unitsByPosition을 from→to로 갱신.
            // GetUnitAt(coord) O(1) 조회를 위해 두 자료구조의 무결성을 보장한다.
            _unitSpawn?.NotifyUnitMoved(unit, from, to);

            // 이벤트 발행 → UnitView가 스프라이트 이동
            // 타일 소유권 갱신은 TileOwnershipService.Tick()이 매 프레임 물리 위치 기반으로 처리한다.
            GameEvents.OnUnitMoved.OnNext(new UnitMovedEvent(unit.Id, from, to));
        }

        // ====================================================================
        // 새 규칙 11/15 — 전투 종료 후 "앞쪽 가장 가까운 타일" 찾기
        // ====================================================================

        /// <summary>
        /// 유닛의 현재 월드 위치를 기준으로 finalTarget 방향 앞쪽(=목적지 쪽)에서
        /// 가장 가까운 walkable 타일을 반환한다. 근접 유닛이 공격 슬롯을 풀고 A*를 재개할 때 사용.
        ///
        /// 동작:
        ///   1) 현재 월드 좌표(unitWorldPosDomain)에서 가장 가까운 타일을 nearestTile로 잡는다.
        ///      (HexMetrics.WorldToHex 사용 — 도메인 좌표 기준)
        ///   2) HexCoord.Distance(nearestTile, finalTarget) 보다 더 가까운(또는 같은) walkable 타일을
        ///      6방향 인접 후보 중에서 찾는다.
        ///   3) 후보가 있으면 그 중 unitWorldPosDomain에서 가장 가까운 타일(중심간 거리)을 반환.
        ///   4) 없으면 nearestTile 그대로 반환 (이미 앞쪽이거나, 그리드 끝).
        ///
        /// 좌표 인자는 도메인 좌표(ViewConverter.FromView로 미리 변환된 값)를 받는다.
        /// 이 메서드 내부에선 ViewConverter를 호출하지 않으므로, 호출 측에서 적절히 변환할 것.
        /// </summary>
        /// <param name="unitWorldPosDomain">유닛의 현재 도메인 월드 좌표 (XZ 평면, Y 무시).</param>
        /// <param name="finalTarget">최종 목적지 좌표 (예: 적 성).</param>
        /// <returns>앞쪽 가장 가까운 walkable 타일 좌표.</returns>
        public HexCoord FindForwardClosestTile(Vector3 unitWorldPosDomain, HexCoord finalTarget)
        {
            // 1) 현재 위치에서 가장 가까운 타일.
            HexCoord nearestTile = _mapper.WorldToHex(unitWorldPosDomain);

            // 그리드에 존재하지 않는 좌표인 경우 (스폰 직후 등 극단적인 상황) 안전하게 폴백.
            if (_grid == null || !_grid.HasTile(nearestTile))
            {
                return nearestTile;
            }

            int currentDist = HexCoord.Distance(nearestTile, finalTarget);

            // 2) 6방향 인접 후보 중 forward(같은 거리 또는 더 가까운) walkable 타일 후보 수집.
            //    HexMetrics.GetNeighbors는 부재 → HexDirectionExtensions로 직접 순회.
            HexCoord bestTile = nearestTile;
            float bestDistSq = float.MaxValue;
            bool foundForward = false;

            // 동거리 후보는 먼저 본 쪽이 남으므로(엄격한 < 비교) 순회 순서를
            // 목표 방향 상대 순서로 돌린다(북행 현행, 남행 회전).
            int orderOffset = HexDirectionExtensions.OrderOffsetToward(nearestTile, finalTarget);
            for (int i = 0; i < HexDirectionExtensions.Count; i++)
            {
                HexCoord neighbor = HexDirectionExtensions
                    .DirectionForOrder(orderOffset, i).Neighbor(nearestTile);

                // 그리드 밖이거나 walkable이 아니면 후보 제외.
                if (!_grid.HasTile(neighbor)) continue;
                HexTile tile = _grid.GetTile(neighbor);
                if (tile == null || !tile.IsWalkable) continue;

                // 새 규칙 15: 뒤쪽 타일 절대 금지 → "현재 거리 미만"만 허용 (strict less).
                // HexCoord.Distance는 정수 도메인 거리이므로 부동소수점 오차 없음.
                int neighborDist = HexCoord.Distance(neighbor, finalTarget);
                if (neighborDist >= currentDist) continue;

                // 후보 중 unitWorldPosDomain에서 가장 가까운 타일 우선 (XZ 평면 거리).
                Vector3 neighborWorld = _mapper.HexToWorld(neighbor);
                float dx = neighborWorld.x - unitWorldPosDomain.x;
                float dz = neighborWorld.z - unitWorldPosDomain.z;
                float distSq = dx * dx + dz * dz;

                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestTile = neighbor;
                    foundForward = true;
                }
            }

            // 3) forward 후보 없으면 nearestTile 그대로 (이미 앞쪽이거나 그리드 끝).
            return foundForward ? bestTile : nearestTile;
        }

        /// <summary>
        /// 전투로 중심 경로를 벗어난 유닛이 복귀할 안전한 전방 중심을 찾는다.
        /// 단순히 가까운 타일을 반환하지 않고, walkable·전방성·현재 권위 타일에서의
        /// 실제 경로 도달 가능성을 모두 확인한다. 후보가 없으면 false를 반환하여 호출자가
        /// 현재 타일을 성공으로 오인하거나 위치를 스냅하지 못하게 한다.
        /// </summary>
        public bool TryFindReachableForwardRejoinTile(
            UnitData unit,
            Vector3 unitWorldPosDomain,
            HexCoord finalTarget,
            out HexCoord rejoinTile,
            IReadOnlyList<HexCoord> authoritativeRoute = null)
        {
            rejoinTile = default;
            if (unit == null || !unit.IsAlive || _grid == null || _mapper == null)
                return false;

            HexCoord nearestTile = _mapper.WorldToHex(unitWorldPosDomain);
            if (!_grid.HasTile(nearestTile))
                return false;

            // 전투 종료 시 논리 위치(UnitData.Position)는 이미 finalTarget이지만 Simulation
            // Root만 타일 중심 밖에 남을 수 있다. 이때 A*의 null/빈 경로는 도달 불가가
            // 아니라 "추가 logical tile 전이가 필요 없음"을 뜻한다. walkable 권위 타일을
            // 그대로 반환하면 호출자는 기존 corridor/sweep preflight를 거쳐 중심까지 걷고,
            // 실제 중심 도달 뒤 정상 완료한다. 차단 타일은 아래 분기로 우회시키지 않고
            // fail-closed하여 기존 WaitingRepath/Blocked 생명주기를 보존한다.
            if (finalTarget == unit.Position)
            {
                HexTile authoritativeTile = _grid.GetTile(unit.Position);
                if (authoritativeTile != null && authoritativeTile.IsWalkable)
                {
                    rejoinTile = unit.Position;
                    return true;
                }
                return false;
            }

            // 기존 A*의 전방 hop은 목표 거리가 동률이어도 유효한 우회다.
            // 여기서는 중심 후보만 제공하며 실제 이동은 기존 corridor writer가 검증한다.
            if (authoritativeRoute != null && nearestTile == unit.Position)
            {
                for (int index = 0; index + 1 < authoritativeRoute.Count; index++)
                {
                    if (authoritativeRoute[index] != unit.Position) continue;
                    HexCoord next = authoritativeRoute[index + 1];
                    HexTile nextTile = _grid.GetTile(next);
                    if (HexCoord.Distance(unit.Position, next) == 1
                        && nextTile != null && nextTile.IsWalkable)
                    {
                        rejoinTile = next;
                        return true;
                    }
                    break;
                }
            }

            int currentDistanceToGoal = HexCoord.Distance(nearestTile, finalTarget);
            var candidates = new List<(HexCoord coord, float distanceSquared)>();
            // [2026-11-13 인접 조회] 기존 전체 타일 순회 대신 같은 인접 6칸만 조회한다. 아래 정렬·도달 검사는 유지한다.
            // foreach (KeyValuePair<HexCoord, HexTile> pair in _grid.Tiles)
            // {
            //     HexTile tile = pair.Value;
            //     if (tile == null || !tile.IsWalkable)
            //         continue;
            //     if (HexCoord.Distance(nearestTile, pair.Key) != 1)
            //         continue;
            //     if (HexCoord.Distance(pair.Key, finalTarget) >= currentDistanceToGoal)
            //         continue;
            //
            //     Vector3 center = _mapper.HexToWorld(pair.Key);
            //     float dx = center.x - unitWorldPosDomain.x;
            //     float dz = center.z - unitWorldPosDomain.z;
            //     candidates.Add((pair.Key, dx * dx + dz * dz));
            // }
            for (int direction = 0; direction < HexDirectionExtensions.Count; direction++)
            {
                HexCoord neighbor = ((HexDirection)direction).Neighbor(nearestTile);
                HexTile tile = _grid.GetTile(neighbor);
                if (tile == null || !tile.IsWalkable)
                    continue;
                if (HexCoord.Distance(neighbor, finalTarget) >= currentDistanceToGoal)
                    continue;

                Vector3 center = _mapper.HexToWorld(neighbor);
                float dx = center.x - unitWorldPosDomain.x;
                float dz = center.z - unitWorldPosDomain.z;
                candidates.Add((neighbor, dx * dx + dz * dz));
            }

            candidates.Sort((left, right) =>
            {
                int distanceOrder = left.distanceSquared.CompareTo(
                    right.distanceSquared);
                if (distanceOrder != 0) return distanceOrder;
                // 동거리 타이브레이크는 절대 좌표(Q→R)가 아니라 목표 방향 상대 순위.
                HexDirection? leftDir = HexDirectionExtensions
                    .DirectionBetween(nearestTile, left.coord);
                HexDirection? rightDir = HexDirectionExtensions
                    .DirectionBetween(nearestTile, right.coord);
                int leftRank = leftDir.HasValue
                    ? HexDirectionExtensions.DirectionRankToward(
                        nearestTile, finalTarget, leftDir.Value)
                    : int.MaxValue;
                int rightRank = rightDir.HasValue
                    ? HexDirectionExtensions.DirectionRankToward(
                        nearestTile, finalTarget, rightDir.Value)
                    : int.MaxValue;
                return leftRank.CompareTo(rightRank);
            });

#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
            // 후보 순서만 비교한다. A*·경로 writer는 재실행하지 않는다.
            CombatOptimizationDiagnostics.ObserveMovement(_grid, _mapper, nearestTile,
                finalTarget, unitWorldPosDomain, candidates);
#endif

            for (int index = 0; index < candidates.Count; index++)
            {
                HexCoord candidate = candidates[index].coord;
                List<HexCoord> route = RequestMoveCore(
                    unit.Position,
                    candidate,
                    allowBlockedAuthoritativeStartEgress: true);
                // 이 반환값은 호출자가 Root에서 후보 중심까지 한 개 corridor segment로
                // 사용할 수 있어야 한다. 우회가 필요한 후보(route.Count > 2)를 direct-safe로
                // 오인하지 않으며, 그런 경우 호출자는 최종 objective의 서버 A*로 복구한다.
                if (candidate == unit.Position
                    || (route != null
                        && route.Count == 2
                        && route[0] == unit.Position
                        && route[1] == candidate))
                {
                    rejoinTile = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
