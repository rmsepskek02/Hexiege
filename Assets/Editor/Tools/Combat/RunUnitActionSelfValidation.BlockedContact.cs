using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Hexiege.Application;
using Hexiege.Application.Combat.Sequencing;
using Hexiege.Core;
using Hexiege.Domain;
using Hexiege.Infrastructure;
using Hexiege.Presentation;
using Unity.Netcode;
using UnityEngine;

namespace Hexiege.Editor.Combat
{
    public static partial class RunUnitActionSelfValidation
    {
        /// <summary>
        /// [2026-12-28] 건물에 붙어 싸운 유닛이 영원히 멈추던 결함의 재발 방지 검사다.
        ///
        /// 무엇이 문제였나(초급자용 설명):
        ///   건물에 붙으면 몸(Root)은 건물 칸 안에 있고 논리 위치(UnitData.Position)는 앞 칸에 남는다.
        ///   이 "한 칸 차이"는 정상인데, 다음 이동 검사가 치명 오류로 판정해 이동을 포기했다.
        ///
        /// 검사 방법:
        ///   새로 만든 도우미가 아니라 원래부터 있던 실제 이동 메서드(이동 기록, 재탐색, 이동 코루틴)를
        ///   그대로 실행한다. 그래서 수정 전 코드에 이 파일만 넣어 돌리면 실패하는 것도 확인할 수 있다.
        ///   서버 권위 방식(멀티 호스트)과 싱글 방식을 모두 돌리며, 한 건이 실패해도 나머지를 끝까지
        ///   돌려 실패 목록을 한 번에 보고한다.
        /// </summary>
        private static void ValidateBlockedContactRecovery()
        {
            var failures = new List<string>();
            int count = 0, skipped = 0;
            foreach (bool solo in new[] { false, true })
            {
                void Case(string name, Action<BlockedContactFixture> body)
                {
                    count++;
                    string label = (solo ? "SOLO/" : "HOST/") + name;
                    try
                    {
                        using var fixture = new BlockedContactFixture(solo);
                        body(fixture);
                    }
                    catch (Exception exception)
                    {
                        Exception cause = exception is TargetInvocationException && exception.InnerException != null
                            ? exception.InnerException : exception;
                        failures.Add(label + " -> " + cause.Message);
                    }
                }

                // (a) 붙어 있던 건물이 파괴되어 그 칸을 걸을 수 있게 된 경우.
                Case("a1-destroyed-building-closes-and-moves-on", f =>
                {
                    f.EnterContact();
                    f.SetBuilding(f.Contact, false);
                    Vector3 before = f.Root;
                    f.Expect(f.CloseIntent(), "NoIntent must publish after the building is gone.");
                    f.Expect(f.Unit.Position == f.Contact && f.Root == before,
                        "Domain follows Root by one committed tile without moving Root: " + f.State);
                    f.WalkTo(f.Beyond);
                });
                Case("a2-destroyed-building-repath-starts-at-root", f =>
                {
                    f.EnterContact();
                    f.SetBuilding(f.Contact, false);
                    f.WalkTo(f.Beyond);
                });

                // (b) 건물이 아직 서 있고 유닛이 돌아 나와야 하는 경우.
                Case("b1-standing-building-keeps-contact-and-closes", f =>
                {
                    f.EnterContact();
                    f.Expect(f.Step(f.ContactPath, 1) == "Advanced" && f.Unit.Position == f.Front,
                        "Continued contact is accepted without occupying the building tile: " + f.State);
                    f.Expect(f.CloseIntent() && f.Unit.Position == f.Front,
                        "NoIntent must publish while still touching the building: " + f.State);
                });
                Case("b2-standing-building-walks-out-and-around", f =>
                {
                    f.EnterContact();
                    f.WalkTo(f.Beyond);
                });
                Case("b3-standing-building-goal-is-front-tile", f =>
                {
                    f.EnterContact();
                    f.WalkTo(f.Front);
                });
                Case("b4-front-tile-also-blocked-uses-shared-neighbor", f =>
                {
                    f.EnterContact();
                    f.SetBuilding(f.Front, true);
                    f.WalkTo(f.Back);
                });

                // (c) 이동 중에 진행 방향 칸·목적지 칸·지금 선 칸에 건물이 새로 생긴 경우.
                Case("c1-building-on-final-tile-completes-by-contact", f =>
                {
                    // 폰 기록 matchC u32와 같은 모양: 목적지 칸에 이동 중 건물이 지어졌고, 몸이 그 칸에 막 들어섰다.
                    // 여기부터 실제 이동 코루틴에 맡기면 "도착"으로 끝나야 한다(수정 전에는 이동 포기).
                    f.EnterContact();
                    f.RunMoveCoroutine(new List<HexCoord>(f.ContactPath));
                    f.Expect(f.Completed, "Contact with the blocked goal is a normal arrival, not a failed move: " + f.State);
                    f.Expect(f.Unit.Position == f.Front, "The blocked goal is never occupied: " + f.State);
                    f.WalkTo(f.Back);
                });
                Case("c1b-building-on-final-tile-whole-walk", f =>
                {
                    // 출발부터 도착까지 코루틴 전체. 프레임 시간이 0인 배치 실행에서는 걸을 수 없어 건너뛴다.
                    if (Time.deltaTime <= 0f) { skipped++; return; }
                    f.SetBuilding(f.Contact, true);
                    f.RunMoveCoroutine(new List<HexCoord>(f.ContactPath));
                    f.Expect(f.Completed && f.Unit.Position == f.Front, "Whole walk to a blocked goal completes: " + f.State);
                    f.WalkTo(f.Back);
                });
                Case("c2-building-on-tile-already-entered", f =>
                {
                    f.WalkTo(f.Contact);
                    f.SetBuilding(f.Contact, true);
                    f.Expect(f.CloseIntent(), "NoIntent on the newly blocked own tile: " + f.State);
                    f.WalkTo(f.Back, allowStartTile: true);
                });
                Case("c3-building-on-next-tile-while-crossing", f =>
                {
                    // 경계 바로 앞까지 간 순간 다음 칸(목적지 아님)이 막힌다.
                    List<HexCoord> path = f.Path(f.Beyond);
                    f.Expect(path != null && path[1] == f.Contact, "Straight route is expected first.");
                    for (int frame = 0; f.DistanceTo(f.Contact) > .47f; frame++)
                        f.Expect(f.Moves(path, 1) && frame < 200, "Approach must advance: " + f.State);
                    f.SetBuilding(f.Contact, true);
                    string outcome = f.Step(path, 1);
                    f.Expect(outcome != "Rejected" && f.RootTile == f.Front,
                        "A newly blocked middle tile is recoverable and never entered: " + outcome + ", " + f.State);
                    f.WalkTo(f.Beyond);
                });

                // 두 칸 이상 벌어진 진짜 이상은 계속 치명 오류로 거부되어야 한다.
                Case("d1-two-tile-gap-stays-fatal", f =>
                {
                    f.Teleport(f.Beyond);
                    Vector3 before = f.Root;
                    f.Expect(HexCoord.Distance(f.Unit.Position, f.RootTile) == 2, "Fixture gap is two tiles.");
                    f.Expect(!f.CloseIntent() && f.LastOutcome() == "Rejected",
                        "Two-tile gap must stay Fatal: " + f.State);
                    f.Expect(f.Path(f.Back) == null && f.Unit.Position == f.Front && f.Root == before,
                        "Two-tile gap must not be repaired or written: " + f.State);
                });
            }

            ValidateBlockedContactTransitionPolicy(failures, ref count);
            Require(failures.Count == 0, "[CONTACT] " + failures.Count + "/" + count
                + " blocked-contact cases failed:\n" + string.Join("\n", failures));
            Debug.Log("[UAS-DIAG][CONTACT] self-validation PASS: " + count + " blocked-contact recovery cases, skipped (zero frame time)=" + skipped
                + ", deltaTime=" + Time.deltaTime + ".");
        }

        /// <summary>한 칸 차이에서 허용·거부하는 모양을 순수 정책 수준에서 표로 고정한다.</summary>
        private static void ValidateBlockedContactTransitionPolicy(List<string> failures, ref int count)
        {
            HexCoord c = new HexCoord(1, 2), r = new HexCoord(2, 2), shared = new HexCoord(2, 1);
            HexCoord back = new HexCoord(0, 2), far = new HexCoord(3, 2);
            var buffer = new HexCoord[8];
            int localCount = 0;
            void Row(string name, HexCoord[] samples, HexCoord[] path, bool terminal, HexCoord terminalTile,
                UnitSpatialTransitionPlanStatus expected, int transitions)
            {
                localCount++;
                UnitSpatialTransitionPlanStatus status = UnitSpatialTransitionPolicy.TryBuild(
                    c, samples, samples.Length, path, terminal, terminalTile, buffer, out int actual);
                if (status != expected || actual != transitions)
                    failures.Add($"POLICY/{name} -> {status}/{actual}, expected {expected}/{transitions}");
            }
            Row("stay-in-contact", new[] { r, r }, null, false, default, UnitSpatialTransitionPlanStatus.NoTransition, 0);
            Row("keep-touching-goal", new[] { r, r }, new[] { c, r }, true, r, UnitSpatialTransitionPlanStatus.TerminalContact, 0);
            Row("walk-back-to-front-tile", new[] { r, c }, new[] { r, c, back }, false, default, UnitSpatialTransitionPlanStatus.NoTransition, 0);
            Row("walk-back-and-onward", new[] { r, c, back }, new[] { r, c, back }, false, default, UnitSpatialTransitionPlanStatus.Ready, 1);
            Row("leave-through-shared-neighbor", new[] { r, shared }, new[] { r, shared }, false, default, UnitSpatialTransitionPlanStatus.Ready, 1);
            Row("route-without-root-tile", new[] { r, r }, new[] { c, back }, false, default, UnitSpatialTransitionPlanStatus.OutsideLogicalPath, 0);
            Row("leave-to-the-far-side", new[] { r, far }, new[] { r, far }, false, default, UnitSpatialTransitionPlanStatus.NonAdjacentSample, 0);
            Row("two-tile-gap", new[] { far, far }, null, false, default, UnitSpatialTransitionPlanStatus.InvalidInput, 0);
            Row("two-tile-gap-with-route", new[] { far, r }, new[] { far, r, c }, false, default, UnitSpatialTransitionPlanStatus.InvalidInput, 0);
            count += localCount;
        }

        /// <summary>
        /// 실제 UnitView·이동 UseCase·FlowField를 가진 작은 전장. 유닛은 Front 칸 중심에서 시작한다.
        /// 배치: Back(0,2) - Front(1,2) - Contact(2,2, 건물이 생기는 칸) - Beyond(3,2).
        /// </summary>
        private sealed class BlockedContactFixture : IDisposable
        {
            private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
            private const float StepLength = .05f;
            private static readonly FieldInfo IdField = typeof(UnitData).GetField("_nextId", BindingFlags.Static | BindingFlags.NonPublic);

            public readonly HexCoord Back = new HexCoord(0, 2), Front = new HexCoord(1, 2),
                Contact = new HexCoord(2, 2), Beyond = new HexCoord(3, 2);
            public readonly UnitData Unit;
            public bool Completed;

            private readonly bool _oldActive = NetworkContext.IsNetworkActive, _oldServer = NetworkContext.IsNetworkServer;
            private readonly object _oldId = IdField.GetValue(null);
            private readonly HexOrientation _oldOrientation = HexMetrics.Orientation;
            private readonly float _oldWidth = HexMetrics.TileWidth, _oldHeight = HexMetrics.TileHeight;
            private readonly HexGrid _grid;
            private readonly FlowFieldService _flow = new FlowFieldService();
            private readonly UnitMovementUseCase _movement;
            private readonly GameObject _go;
            private readonly UnitView _view;
            private object _outcome;

            public List<HexCoord> ContactPath => new List<HexCoord> { Front, Contact };
            public Vector3 Root => _go.transform.position;
            public HexCoord RootTile => HexMetrics.WorldToHex(ViewConverter.FromView(Root));
            public string State => $"domain={Unit.Position}, rootTile={RootTile}, root={Root.ToString("F3")}, outcome={_outcome}";

            public BlockedContactFixture(bool solo)
            {
                // 실제 경기와 같은 타일 모양·크기를 쓴다. 끝나면 원래 값으로 되돌린다.
                HexMetrics.Orientation = HexOrientation.FlatTop;
                HexMetrics.TileWidth = 1f;
                HexMetrics.TileHeight = .866f;
                NetworkContext.Set(!solo, !solo);
                _grid = new HexGrid(12, 12, HexOrientation.FlatTop);
                _flow.Initialize(_grid);
                var spawn = new UnitSpawnUseCase(_grid);
                _movement = new UnitMovementUseCase(_grid, spawn, _flow, new HexMetricsCoordinateMapper());
                Unit = spawn.SpawnUnit(UnitType.RabbitTrickster, TeamId.Blue, Front);
                _go = new GameObject("BlockedContactFixture");
                _view = _go.AddComponent<UnitView>();
                Set("_unitData", Unit);
                Set("_movementUseCase", _movement);
                // 이 검사는 회전이 아니라 칸 이동을 보므로 회전 속도 한도는 크게 둔다.
                Set("_rotationSpeed", 10000000f);
                if (!solo)
                {
                    // 접속 없이 서버 권위 기록 경로를 끝까지 실행하기 위한 최소 준비:
                    // 서버로 표시한 NetworkUnit에 상태 게시까지 실제로 수행시킨다.
                    _go.AddComponent<NetworkObject>();
                    var networkUnit = _go.AddComponent<NetworkUnit>();
                    typeof(NetworkBehaviour).GetProperty(nameof(NetworkBehaviour.IsServer)).SetValue(networkUnit, true);
                    Set("_movementNetworkUnit", networkUnit);
                    Set("_lockedMovementPipelineMode", UnitMovementPipelineMode.ReducerAuthoritative);
                }
                Teleport(Front);
            }

            public void Expect(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException(message);
            }

            /// <summary>건물 생성/파괴와 실제 게임의 "환경이 바뀌었다" 통지를 함께 재현한다.</summary>
            public void SetBuilding(HexCoord tile, bool exists)
            {
                _grid.GetTile(tile).HasBuilding = exists;
                _flow.InvalidateAll();
                Set("_navigationEnvironmentRevision", _flow.WalkabilityRevision);
            }

            public void Teleport(HexCoord tile) => _go.transform.position = Center(tile);

            public float DistanceTo(HexCoord tile)
            {
                Vector3 delta = Center(tile) - Root;
                delta.y = 0f;
                return delta.magnitude;
            }

            /// <summary>실제 이동 기록으로 건물 칸 안쪽까지 걸어 들어가 접촉 한 칸 차이를 만든다.</summary>
            public void EnterContact()
            {
                SetBuilding(Contact, true);
                for (int frame = 0; frame < 200 && RootTile != Contact; frame++)
                    Expect(Moves(ContactPath, 1), "Fixture must reach the building tile: " + State);
                Expect(RootTile == Contact && Unit.Position == Front, "Fixture must create the one-tile contact offset: " + State);
            }

            /// <summary>한 프레임만큼 실제 이동 기록 메서드를 실행한다.</summary>
            public string Step(List<HexCoord> path, int index)
            {
                Vector3 target = Center(path[index]);
                Vector3 before = Root, direction = target - before;
                HexCoord domainBefore = Unit.Position;
                direction.y = 0f;
                // 프레임 시간이 있으면 회전은 게임 코드가 직접 한다. 0일 때만 검사 도구가 방향을 맞춰 준다.
                bool frozen = Time.deltaTime <= 0f && direction.sqrMagnitude > 1e-8f;
                if (frozen) _go.transform.rotation = Quaternion.LookRotation(direction);
                Vector3 candidate = Vector3.MoveTowards(before, target, StepLength);
                _outcome = Write(target, candidate,
                    index + 1 < path.Count ? (Vector3?)Center(path[index + 1]) : null, path, index);
                // Unity를 배치로 돌리면 한 프레임 시간(Time.deltaTime)이 0이라 "이번 프레임에 돌 수 있는 각도"도
                // 0이 되고, 부드러운 곡선 이동은 제자리 회전만 하며 영원히 기다린다(실제 게임에는 없는 상황).
                // 그때만 게임에 원래 있는 직선 예비 경로로 한 번 더 쓴다. 칸 검사는 두 방식이 똑같이 거친다.
                if (frozen && (_outcome.ToString() == "Advanced" || _outcome.ToString() == "Held")
                    && Root == before && DistanceTo(path[index]) > .003f)
                {
                    _go.transform.rotation = Quaternion.LookRotation(direction);
                    Set("_centerCurveSafe", false);
                    _outcome = Write(target, candidate, null, path, index);
                    // 회전 한도 0에서는 칸 중심 코앞의 아주 작은 방향 오차도 돌지 못해 멈춘다.
                    // 이미 목표 칸 안이고 중심까지 두 걸음 이내일 때만 검사 도구가 남은 거리를 채운다(칸 변화 없음).
                    if (Root == before && _outcome.ToString() == "Advanced" && RootTile == path[index]
                        && Unit.Position == path[index] && DistanceTo(path[index]) <= StepLength * 2f)
                        _go.transform.position = target;
                }
                Expect((Root - before).magnitude <= StepLength + .001f || Root == target, "One frame never teleports Root: " + State);
                Expect(Unit.Position == domainBefore || _movement.IsWalkable(Unit.Position),
                    "Domain never enters a blocked tile: " + State);
                return _outcome.ToString();
            }

            /// <summary>전진(Advanced) 또는 제자리에서 방향을 맞추는 중(Held)이면 정상 진행이다.</summary>
            public bool Moves(List<HexCoord> path, int index)
            {
                string outcome = Step(path, index);
                return outcome == "Advanced" || outcome == "Held";
            }

            private object Write(Vector3 target, Vector3 candidate, Vector3? next, List<HexCoord> path, int index)
                => Call("ApplyMovementAuthorityFrame", target, candidate, _go.transform.rotation,
                    UnitMovementIntentReason.AStarPath, false, next, StepLength, path, index, null, null);

            public string LastOutcome() => Call("ApplyMovementAuthorityFrame", Root, Root, _go.transform.rotation,
                UnitMovementIntentReason.AStarPath, false, null, -1f, null, -1, null, null).ToString();

            public bool CloseIntent()
                => (bool)Call("TryCloseMovementAuthorityIntent", UnitMovementIntentReason.AStarPath, "contact-fixture");

            public List<HexCoord> Path(HexCoord goal)
                => (List<HexCoord>)Call("RequestLatestAuthoritativeRepath", goal, false);

            /// <summary>재탐색으로 받은 경로를 끝까지 걷는다. 시작 건물 칸 외의 막힌 칸은 밟으면 실패다.</summary>
            public void WalkTo(HexCoord goal, bool allowStartTile = false)
            {
                List<HexCoord> path = Path(goal);
                Expect(path != null && path.Count > 0, "Repath must return a route to " + goal + ": " + State);
                string route = string.Join(">", path);
                HexCoord start = RootTile;
                bool left = false;
                for (int index = 1; index < path.Count; index++)
                    for (int frame = 0; DistanceTo(path[index]) > .003f; frame++)
                    {
                        Expect(Moves(path, index) && frame < 200,
                            $"Route {route} stopped at index {index}: {State}");
                        left |= RootTile != start;
                        Expect(_movement.IsWalkable(RootTile) || (!left && RootTile == start),
                            $"Route {route} walked through a building: {State}");
                    }
                Expect(Unit.Position == goal && RootTile == goal, $"Route {route} must finish at {goal}: {State}");
                Expect(CloseIntent(), $"Route {route} must close normally: {State}");
            }

            /// <summary>실제 이동 코루틴을 한 프레임씩 끝까지 돌린다. 정상 완료면 Completed가 켜진다.</summary>
            public void RunMoveCoroutine(List<HexCoord> path)
            {
                Completed = false;
                _view.OnMoveComplete = () => Completed = true;
                var routine = (IEnumerator)Call("MoveAlongPathV3", path);
                for (int frame = 0; routine.MoveNext(); frame++)
                    Expect(frame < 2000, $"Movement coroutine never finished (deltaTime={Time.deltaTime}): {State}");
            }

            private static Vector3 Center(HexCoord tile)
            {
                Vector3 center = ViewConverter.ToView(HexMetrics.HexToWorld(tile));
                center.y += HexMetrics.UnitYOffset;
                return center;
            }

            private object Call(string name, params object[] arguments)
                => typeof(UnitView).GetMethod(name, Flags).Invoke(_view, arguments);

            private void Set(string name, object value)
                => typeof(UnitView).GetField(name, Flags).SetValue(_view, value);

            public void Dispose()
            {
                Set("_unitData", null);
                Set("_movementNetworkUnit", null);
                UnityEngine.Object.DestroyImmediate(_go);
                _flow.Dispose();
                IdField.SetValue(null, _oldId);
                HexMetrics.Orientation = _oldOrientation;
                HexMetrics.TileWidth = _oldWidth;
                HexMetrics.TileHeight = _oldHeight;
                NetworkContext.Set(_oldServer, _oldActive);
            }
        }
    }
}
