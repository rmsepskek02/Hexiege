using System;
using System.Collections.Generic;
using System.Text;
using Hexiege.Domain;

namespace Hexiege.Application.Combat.Sequencing
{
    /// <summary>
    /// Legacy 이동이 현재 사용 중인 이동 목표가 어디에서 왔는지 분류한다.
    /// 값은 진단 상관관계에만 사용하며 경로, 타겟 또는 이동 결과를 변경하지 않는다.
    /// </summary>
    public enum UnitMovementIntentReason
    {
        None = 0,
        AStarPath = 1,
        BlockedRepath = 2,
        PendingRepath = 3,
        Chase = 4,
        PostCombatResume = 5,
        HealerResume = 6
    }

    /// <summary>
    /// 서버 권위 이동 판정 단계다. Invalid는 입력을 신뢰할 수 없어 이동을
    /// 허용하지 않았다는 뜻이며, reducer의 마지막 유효 상태를 덮어쓰지 않는다.
    /// </summary>
    public enum UnitMovementPhase
    {
        NoIntent = 0,
        AlignToMove = 1,
        Move = 2,
        Invalid = 3
    }

    /// <summary>순수 서버 이동 reducer 호출 결과다.</summary>
    public enum UnitMovementReducerStatus
    {
        Accepted = 0,
        Duplicate = 1,
        StaleRevision = 2,
        StaleCommandRevision = 3,
        StaleSegmentRevision = 4,
        InvalidInput = 5,
        InvalidTime = 6,
        Exhausted = 7
    }

    /// <summary>
    /// 서버 Simulation Root의 회전 writer 소유자다. 이동과 공격/힐 같은 행동 writer가
    /// 같은 프레임에 root를 쓰지 않도록 값 하나로 배타성을 표현한다.
    /// </summary>
    public enum UnitRootRotationWriter
    {
        None = 0,
        Movement = 1,
        Action = 2
    }

    /// <summary>
    /// 이동→전투 경계의 회전 writer 인계를 담당하는 순수 상태 객체다.
    /// Unity Transform이나 NGO를 모르며 호출자는 현재 owner만 실제 writer gate로 사용한다.
    /// </summary>
    public sealed class UnitRootRotationOwnership
    {
        public UnitRootRotationWriter Owner { get; private set; }
        public bool MovementOwnsRoot => Owner == UnitRootRotationWriter.Movement;
        public bool ActionOwnsRoot => Owner == UnitRootRotationWriter.Action;

        /// <summary>
        /// 행동 writer가 활성 상태가 아닐 때만 이동 writer가 소유권을 얻는다.
        /// 전투 도중 이동 코루틴이 재개되어도 이 호출은 행동 소유권을 덮어쓰지 않는다.
        /// </summary>
        public bool TryAcquireMovement()
        {
            if (ActionOwnsRoot) return false;
            Owner = UnitRootRotationWriter.Movement;
            return true;
        }

        /// <summary>
        /// 현재 이동 소유 여부와 관계없이 서버 행동 경계에서 Action으로 원자 인계한다.
        /// 반환값은 실제로 Movement→Action 인계가 일어났는지 진단할 때 사용한다.
        /// </summary>
        public bool TransferToAction()
        {
            bool transferredFromMovement = MovementOwnsRoot;
            Owner = UnitRootRotationWriter.Action;
            return transferredFromMovement;
        }

        /// <summary>
        /// 행동 종료 후 살아 있는 이동 코루틴이 있으면 Movement로, 아니면 None으로 반환한다.
        /// </summary>
        public void ReleaseAction(bool resumeMovement)
        {
            if (!ActionOwnsRoot) return;
            Owner = resumeMovement
                ? UnitRootRotationWriter.Movement
                : UnitRootRotationWriter.None;
        }

        public void ReleaseMovement()
        {
            if (MovementOwnsRoot)
                Owner = UnitRootRotationWriter.None;
        }

        public void ReleaseAll()
            => Owner = UnitRootRotationWriter.None;
    }

    /// <summary>
    /// 네트워크 전투 타겟 이벤트가 서버 Simulation Root의 행동 타겟을 갱신해도 되는지 결정한다.
    /// 순수 클라이언트는 표시용 타겟을 항상 받을 수 있지만, 서버/Host는 gameplay 경계가 이미
    /// Action 소유권을 연 뒤에 도착한 이벤트만 받아 지연된 Start/Change 이벤트가 이동 회전을
    /// 다시 공격 회전으로 되살리지 못하게 한다.
    /// </summary>
    public static class UnitActionRotationEventPolicy
    {
        public static bool ShouldAcceptTargetEvent(
            bool networkActive,
            bool networkServer,
            bool actionOwnsRoot)
            => !networkActive || !networkServer || actionOwnsRoot;

        /// <summary>
        /// 네트워크 서버의 행동 종료는 gameplay 루프가 직접 확정한다. ClientRpc에서 되돌아온
        /// Stop 이벤트는 순수 클라이언트 표시만 닫으며, 서버의 새 Action 소유권을 해제하지 않는다.
        /// </summary>
        public static bool ShouldAcceptStopEvent(
            bool networkActive,
            bool networkServer)
            => !networkActive || !networkServer;
    }

    /// <summary>
    /// 이동 command/segment revision을 reducer 호출 전에 예약만 하는 순수 정책이다.
    /// 경로/planner preflight가 실패하면 예약을 버리고, reducer가 실제로 판정을 수락한 뒤에만
    /// UnitView가 현재 revision으로 확정한다. 따라서 reducer가 보지 못한 revision gap이 생기지 않는다.
    /// </summary>
    public static class UnitMovementScopePolicy
    {
        public static bool TryPrepare(
            ulong currentCommandRevision,
            ulong currentSegmentRevision,
            bool pendingCommand,
            bool pendingSegment,
            out ulong preparedCommandRevision,
            out ulong preparedSegmentRevision)
        {
            preparedCommandRevision = currentCommandRevision;
            preparedSegmentRevision = currentSegmentRevision;

            if (pendingCommand)
            {
                if (currentCommandRevision == ulong.MaxValue) return false;
                preparedCommandRevision = currentCommandRevision + 1UL;
                preparedSegmentRevision = 1UL;
                return true;
            }

            if (pendingSegment)
            {
                if (currentCommandRevision == 0UL
                    || currentSegmentRevision == 0UL
                    || currentSegmentRevision == ulong.MaxValue)
                    return false;

                preparedSegmentRevision = currentSegmentRevision + 1UL;
                return true;
            }

            return currentCommandRevision != 0UL
                && currentSegmentRevision != 0UL;
        }
    }

    /// <summary>
    /// 서버 이동 결정과 Walk 재생 여부를 연결하는 순수 정책이다. 위치를 전진하지 않는
    /// AlignToMove/NoIntent 결정에서는 Walk 시간을 멈춰 제자리 걷기를 허용하지 않는다.
    /// </summary>
    public static class UnitMovementPresentationPolicy
    {
        public static bool ShouldHoldWalk(
            bool decisionValid,
            bool allowsMovement,
            bool commitsAcquireCandidate,
            bool targetAcquirePriority)
            => decisionValid
                && !allowsMovement
                && !commitsAcquireCandidate
                // 공격 사거리 진입의 NoIntent는 일반 이동 보류가 아니라 Action으로의
                // 원자 handoff다. 여기서 Walk 첫 자세를 고정하면 바로 뒤 provisional
                // Attack 앞에 눈에 보이는 정지 pose가 한 프레임 이상 끼게 된다.
                && !targetAcquirePriority;
    }

    /// <summary>
    /// 공격 사거리 진입 후보가 마지막 이동 위치를 커밋하기 전에 provisional Attack
    /// 전달이 완료됐는지 검사하는 순수 정책이다. 일반 이동 frame에는 영향을 주지 않고,
    /// 공격 진입으로 확정된 frame만 "표현 전달 먼저, Root 정지 나중" 순서를 강제한다.
    /// </summary>
    public static class UnitAttackEntryCommitOrderPolicy
    {
        /// <summary>
        /// Chase가 AcquireTarget으로 끝나는 frame은 direct-in-range와 trajectory 후보 진입
        /// 모두 실제 공격 진입 Root 정지다. 호출부가 callback을 빼먹더라도 이 분류를 통해
        /// commit을 닫아, 표현 handoff 없는 NoIntent가 먼저 공개되지 않게 한다.
        /// PostCombatResume의 후보 획득은 detect-range 재진입일 뿐 공격 시작이 아니므로 제외한다.
        /// </summary>
        public static bool RequiresPresentationHandoff(
            UnitMovementIntentReason intentReason,
            bool commitsAcquireCandidate)
            => intentReason == UnitMovementIntentReason.Chase
                && commitsAcquireCandidate;

        public static bool CanCommitRootStop(
            bool requiresAttackPresentationHandoff,
            bool attackPresentationHandoffCompleted)
            => !requiresAttackPresentationHandoff
                || attackPresentationHandoffCompleted;
    }

    /// <summary>
    /// 공격 진입 handoff 실패를 frame 수가 아니라 해결되지 않은 원인 수명으로 센다.
    /// 같은 유닛의 재시도는 성공 또는 lifecycle 종료가 오기 전까지 한 사건이며,
    /// 성공 뒤 발생한 새 실패만 독립 사건으로 다시 보고한다.
    /// </summary>
    public sealed class UnitAttackEntryHandoffFailureEpisodes
    {
        private readonly HashSet<int> _activeUnits = new HashSet<int>();

        public int ActiveCount => _activeUnits.Count;

        public bool ObserveFailure(int unitId)
            => unitId >= 0 && _activeUnits.Add(unitId);

        public bool ObserveSuccess(int unitId)
            => unitId >= 0 && _activeUnits.Remove(unitId);

        public void Retire(int unitId)
        {
            if (unitId >= 0)
                _activeUnits.Remove(unitId);
        }

        public void Clear()
            => _activeUnits.Clear();
    }

    /// <summary>순수 Client에서 관측한 Root 정지와 Attack 도착 사이의 분류다.</summary>
    public enum ClientAttackEntryGapKind : byte
    {
        None = 0,
        TransportOrInterpolation = 1,
        CausalPause = 2
    }

    /// <summary>서버 공격 진입 표현이 새 적용을 요구하는지 판정한 결과다.</summary>
    public enum AttackEntryHandoffDisposition : byte
    {
        Begin = 0,
        AcknowledgeSatisfied = 1,
        DeferConflict = 2
    }

    /// <summary>완료 receipt와 현재 Host 표현을 함께 확인하는 순수 멱등 정책이다.</summary>
    public static class AttackEntryHandoffPolicy
    {
        public static AttackEntryHandoffDisposition Classify(
            bool presentationMarkedActive,
            bool completedReceiptMatchesTarget,
            bool hostPresentationMatchesReceipt)
        {
            if (!presentationMarkedActive)
                return AttackEntryHandoffDisposition.Begin;
            return completedReceiptMatchesTarget && hostPresentationMatchesReceipt
                ? AttackEntryHandoffDisposition.AcknowledgeSatisfied
                : AttackEntryHandoffDisposition.DeferConflict;
        }
    }

    /// <summary>
    /// 순수 Client 화면에서 Root 이동 종료와 provisional Attack 표시의 실제 frame 순서를
    /// 추적한다. 서버 이동 판정만 보는 기존 observer와 달리, 이동 중이던 Walk가 먼저
    /// 제자리에 멈춘 뒤 Attack이 도착한 경우 그 사이의 렌더 frame 수를 그대로 반환한다.
    /// </summary>
    public sealed class ClientAttackEntryPresentationOrderTracker
    {
        // NGO 상태와 RPC는 서로 다른 복제 통로를 사용하고 NetworkTransform도 보간하므로,
        // 실기에서 1~3 frame 순서 차이는 gameplay 정지와 분리해 증거로만 보존한다.
        public const int MaximumTransportOrInterpolationFrames = 3;

        private bool _hasPreviousPosition;
        private WorldPointXZ _previousPosition;
        private bool _observedMovingWalk;
        private bool _attackEntryScopeOpen;
        private int _stationaryWalkFramesBeforeAttack;
        private UnitMovementPhase _previousPhase;
        private ulong _previousCommandRevision;
        private ulong _previousSegmentRevision;
        private ulong _previousSemanticRevision;

        public void ObserveFrame(
            WorldPointXZ rootPosition,
            bool walkPresentationVisible,
            bool attackPresentationVisible,
            UnitMovementPhase movementPhase,
            ulong commandRevision,
            ulong segmentRevision,
            ulong semanticRevision)
        {
            if (!rootPosition.IsValid
                || commandRevision == 0UL
                || segmentRevision == 0UL
                || semanticRevision == 0UL)
            {
                Reset();
                return;
            }

            if (!_hasPreviousPosition)
            {
                _hasPreviousPosition = true;
                _previousPosition = rootPosition;
                RememberScope(movementPhase, commandRevision, segmentRevision, semanticRevision);
                return;
            }

            double deltaX = rootPosition.X - _previousPosition.X;
            double deltaZ = rootPosition.Z - _previousPosition.Z;
            double tolerance = UnitMovementEvaluationAdapter.PositionTolerance;
            bool rootMoved = deltaX * deltaX + deltaZ * deltaZ
                > tolerance * tolerance;
            _previousPosition = rootPosition;

            bool semanticChanged = semanticRevision != _previousSemanticRevision;
            if (semanticChanged)
            {
                bool exactAttackEntryTransition = commandRevision == _previousCommandRevision
                    && segmentRevision > _previousSegmentRevision
                    && (_previousPhase == UnitMovementPhase.Move
                        || _previousPhase == UnitMovementPhase.AlignToMove)
                    && movementPhase == UnitMovementPhase.NoIntent
                    && _observedMovingWalk;
                _attackEntryScopeOpen = exactAttackEntryTransition;
                _stationaryWalkFramesBeforeAttack = 0;
                if (!exactAttackEntryTransition)
                    _observedMovingWalk = rootMoved && walkPresentationVisible;
            }
            RememberScope(movementPhase, commandRevision, segmentRevision, semanticRevision);

            if (attackPresentationVisible)
            {
                _observedMovingWalk = false;
                _attackEntryScopeOpen = false;
                _stationaryWalkFramesBeforeAttack = 0;
                return;
            }

            if (rootMoved)
            {
                _observedMovingWalk = walkPresentationVisible;
                if (movementPhase != UnitMovementPhase.NoIntent)
                    _attackEntryScopeOpen = false;
                _stationaryWalkFramesBeforeAttack = 0;
                return;
            }

            // 앞선 이동이 확인된 Walk만 센다. 스폰 직후 정지를 공격 진입으로 추측하지 않는다.
            if (_attackEntryScopeOpen && _observedMovingWalk && walkPresentationVisible
                && _stationaryWalkFramesBeforeAttack < int.MaxValue)
            {
                _stationaryWalkFramesBeforeAttack++;
            }
        }

        public ClientAttackEntryGapKind ClassifyAttackPresentationStarted(
            out int stationaryGapFrames)
        {
            stationaryGapFrames = _attackEntryScopeOpen
                ? _stationaryWalkFramesBeforeAttack
                : 0;
            _observedMovingWalk = false;
            _attackEntryScopeOpen = false;
            _stationaryWalkFramesBeforeAttack = 0;
            if (stationaryGapFrames <= 0)
                return ClientAttackEntryGapKind.None;
            return stationaryGapFrames <= MaximumTransportOrInterpolationFrames
                ? ClientAttackEntryGapKind.TransportOrInterpolation
                : ClientAttackEntryGapKind.CausalPause;
        }

        public void Reset()
        {
            _hasPreviousPosition = false;
            _previousPosition = default;
            _observedMovingWalk = false;
            _attackEntryScopeOpen = false;
            _stationaryWalkFramesBeforeAttack = 0;
            _previousPhase = UnitMovementPhase.Invalid;
            _previousCommandRevision = 0UL;
            _previousSegmentRevision = 0UL;
            _previousSemanticRevision = 0UL;
        }

        private void RememberScope(
            UnitMovementPhase phase,
            ulong commandRevision,
            ulong segmentRevision,
            ulong semanticRevision)
        {
            _previousPhase = phase;
            _previousCommandRevision = commandRevision;
            _previousSegmentRevision = segmentRevision;
            _previousSemanticRevision = semanticRevision;
        }
    }

    /// <summary>
    /// 한 번의 서버 이동 판정 결과다. Invalid 판정과 유효한 NoIntent 판정을
    /// 구분할 수 있도록 IsValid와 Phase를 함께 제공한다.
    /// </summary>
    public readonly struct UnitMovementDecision
    {
        public UnitMovementPhase Phase { get; }
        public bool AllowsMovement { get; }
        public bool HasYawError { get; }
        public double YawErrorDegrees { get; }
        public bool IsTargetAcquirePriority { get; }
        public bool IsValid { get; }

        private UnitMovementDecision(
            UnitMovementPhase phase,
            bool hasYawError,
            double yawErrorDegrees,
            bool targetAcquirePriority,
            bool isValid)
        {
            Phase = phase;
            AllowsMovement = isValid && phase == UnitMovementPhase.Move;
            HasYawError = hasYawError;
            YawErrorDegrees = yawErrorDegrees;
            IsTargetAcquirePriority = targetAcquirePriority;
            IsValid = isValid;
        }

        internal static UnitMovementDecision Invalid()
            => new UnitMovementDecision(
                UnitMovementPhase.Invalid, false, 0d, false, false);

        internal static UnitMovementDecision CreateNoIntent(bool targetAcquirePriority)
            => new UnitMovementDecision(
                UnitMovementPhase.NoIntent, false, 0d, targetAcquirePriority, true);

        internal static UnitMovementDecision CreateMovement(
            UnitMovementPhase phase,
            double yawErrorDegrees,
            bool targetAcquirePriority)
            => new UnitMovementDecision(
                phase, true, yawErrorDegrees, targetAcquirePriority, true);
    }

    /// <summary>
    /// 마지막으로 수락한 서버 이동 판정의 순수 값 snapshot이다.
    /// CommandRevision은 외부 이동 명령 회차, SegmentRevision은 같은 명령 안의
    /// 재경로·추격·전투 복귀 구간 회차다.
    /// </summary>
    public readonly struct UnitMovementSnapshot
    {
        public ulong Revision { get; }
        public ulong CommandRevision { get; }
        public ulong SegmentRevision { get; }
        public UnitMovementIntentReason IntentReason { get; }
        public UnitMovementPhase Phase { get; }
        public bool HasIntent { get; }
        public ActionDirectionXZ SimulationFacing { get; }
        public ActionDirectionXZ DesiredMoveDirection { get; }
        public bool HasYawError { get; }
        public double YawErrorDegrees { get; }
        public bool IsTargetAcquirePriority { get; }
        public double LastObservedServerTime { get; }
        public bool HasAcceptedObservation { get; }

        internal UnitMovementSnapshot(
            ulong revision,
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason intentReason,
            UnitMovementPhase phase,
            bool hasIntent,
            ActionDirectionXZ simulationFacing,
            ActionDirectionXZ desiredMoveDirection,
            bool hasYawError,
            double yawErrorDegrees,
            bool targetAcquirePriority,
            double lastObservedServerTime,
            bool hasAcceptedObservation)
        {
            Revision = revision;
            CommandRevision = commandRevision;
            SegmentRevision = segmentRevision;
            IntentReason = intentReason;
            Phase = phase;
            HasIntent = hasIntent;
            SimulationFacing = simulationFacing;
            DesiredMoveDirection = desiredMoveDirection;
            HasYawError = hasYawError;
            YawErrorDegrees = yawErrorDegrees;
            IsTargetAcquirePriority = targetAcquirePriority;
            LastObservedServerTime = lastObservedServerTime;
            HasAcceptedObservation = hasAcceptedObservation;
        }
    }

    /// <summary>
    /// Unity Transform과 무관한 공통 이동 adapter 결과다. B2 observer와 B3 writer가
    /// 같은 endpoint 정규화와 reducer 입력 생성을 사용하도록 단일 구현으로 유지한다.
    /// </summary>
    public readonly struct UnitMovementEvaluation
    {
        public UnitMovementReducerStatus Status { get; }
        public UnitMovementDecision Decision { get; }
        public UnitMovementIntentReason EvaluatedIntentReason { get; }
        public bool EvaluatedHasIntent { get; }
        public ActionDirectionXZ SimulationFacing { get; }
        public ActionDirectionXZ DesiredMoveDirection { get; }
        public bool EndpointNormalized { get; }
        public bool ReducerInvoked { get; }
        public bool CommitsAcquireCandidate { get; }

        internal UnitMovementEvaluation(
            UnitMovementReducerStatus status,
            UnitMovementDecision decision,
            UnitMovementIntentReason evaluatedIntentReason,
            bool evaluatedHasIntent,
            ActionDirectionXZ simulationFacing,
            ActionDirectionXZ desiredMoveDirection,
            bool endpointNormalized,
            bool reducerInvoked,
            bool commitsAcquireCandidate = false)
        {
            Status = status;
            Decision = decision;
            EvaluatedIntentReason = evaluatedIntentReason;
            EvaluatedHasIntent = evaluatedHasIntent;
            SimulationFacing = simulationFacing;
            DesiredMoveDirection = desiredMoveDirection;
            EndpointNormalized = endpointNormalized;
            ReducerInvoked = reducerInvoked;
            CommitsAcquireCandidate = commitsAcquireCandidate;
        }

        internal static UnitMovementEvaluation Invalid()
            => new UnitMovementEvaluation(
                UnitMovementReducerStatus.InvalidInput,
                UnitMovementDecision.Invalid(),
                UnitMovementIntentReason.None,
                false,
                default,
                default,
                false,
                false);
    }

    /// <summary>
    /// reducer가 mutation 없이 준비한 단일 이동 전이다. 게시가 성공한 뒤에만 원본 reducer가
    /// source revision을 재확인하고 PreparedSnapshot을 커밋한다.
    /// </summary>
    public readonly struct UnitMovementPreparedTransition
    {
        public ulong SourceRevision { get; }
        public UnitMovementReducerStatus Status { get; }
        public UnitMovementSnapshot PreparedSnapshot { get; }
        public UnitMovementDecision Decision { get; }
        public bool IsPrepared => PreparedSnapshot.Revision != 0UL
            && (Status == UnitMovementReducerStatus.Accepted
                || Status == UnitMovementReducerStatus.Duplicate);

        internal UnitMovementPreparedTransition(
            ulong sourceRevision,
            UnitMovementReducerStatus status,
            UnitMovementSnapshot preparedSnapshot,
            UnitMovementDecision decision)
        {
            SourceRevision = sourceRevision;
            Status = status;
            PreparedSnapshot = preparedSnapshot;
            Decision = decision;
        }
    }

    /// <summary>
    /// 월드 XZ pose를 reducer 계약으로 변환하는 유일한 production adapter다.
    /// 위치와 예상 이동량이 모두 endpoint tolerance 안일 때만 NoIntent로 정규화한다.
    /// </summary>
    public static class UnitMovementEvaluationAdapter
    {
        public const double PositionTolerance = 0.00001d;

        public static UnitMovementEvaluation Evaluate(
            UnitMovementReducer reducer,
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason sourceIntentReason,
            double positionX,
            double positionZ,
            double facingX,
            double facingZ,
            double desiredTargetX,
            double desiredTargetZ,
            bool targetAcquirePriority,
            double expectedPositionDeltaWorld,
            double serverTime)
        {
            UnitMovementEvaluation evaluation = Prepare(
                reducer, commandRevision, segmentRevision, sourceIntentReason,
                positionX, positionZ, facingX, facingZ,
                desiredTargetX, desiredTargetZ, targetAcquirePriority,
                expectedPositionDeltaWorld, serverTime,
                out UnitMovementPreparedTransition transition);
            if (evaluation.ReducerInvoked && transition.IsPrepared)
                reducer.TryCommitPrepared(transition);
            return evaluation;
        }

        public static UnitMovementEvaluation Prepare(
            UnitMovementReducer reducer,
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason sourceIntentReason,
            double positionX,
            double positionZ,
            double facingX,
            double facingZ,
            double desiredTargetX,
            double desiredTargetZ,
            bool targetAcquirePriority,
            double expectedPositionDeltaWorld,
            double serverTime,
            out UnitMovementPreparedTransition transition)
        {
            transition = default;
            if (reducer == null
                || !IsFiniteNonNegative(expectedPositionDeltaWorld)
                || !IsFinite(positionX)
                || !IsFinite(positionZ)
                || !IsFinite(desiredTargetX)
                || !IsFinite(desiredTargetZ)
                || !ActionDirectionXZ.TryCreate(
                    facingX, facingZ, out ActionDirectionXZ simulationFacing))
            {
                return UnitMovementEvaluation.Invalid();
            }

            double desiredX = desiredTargetX - positionX;
            double desiredZ = desiredTargetZ - positionZ;
            double desiredDistance = Math.Sqrt(desiredX * desiredX + desiredZ * desiredZ);
            if (!IsFiniteNonNegative(desiredDistance))
                return UnitMovementEvaluation.Invalid();

            bool expectedAtEndpoint =
                expectedPositionDeltaWorld <= PositionTolerance;
            bool desiredAtEndpoint = desiredDistance <= PositionTolerance;
            if (desiredAtEndpoint && !expectedAtEndpoint)
                return UnitMovementEvaluation.Invalid();

            bool endpointNormalized = expectedAtEndpoint && desiredAtEndpoint;
            UnitMovementIntentReason evaluatedIntentReason = endpointNormalized
                ? UnitMovementIntentReason.None
                : sourceIntentReason;
            bool evaluatedHasIntent = !endpointNormalized;
            ActionDirectionXZ desiredDirection = default;
            if (evaluatedHasIntent
                && !ActionDirectionXZ.TryCreate(
                    desiredX, desiredZ, out desiredDirection))
            {
                return UnitMovementEvaluation.Invalid();
            }

            UnitMovementReducerStatus status = reducer.Prepare(
                reducer.Snapshot.Revision,
                commandRevision,
                segmentRevision,
                evaluatedIntentReason,
                evaluatedHasIntent,
                simulationFacing,
                desiredDirection,
                targetAcquirePriority,
                serverTime,
                out transition);
            return new UnitMovementEvaluation(
                status,
                transition.Decision,
                evaluatedIntentReason,
                evaluatedHasIntent,
                simulationFacing,
                desiredDirection,
                endpointNormalized,
                true);
        }

        private static bool IsFinite(double value)
            => !double.IsNaN(value) && !double.IsInfinity(value);

        private static bool IsFiniteNonNegative(double value)
            => IsFinite(value) && value >= 0d;
    }

    /// <summary>
    /// 한 서버 틱에 적용할 연속 이동 후보다.
    ///
    /// 이 값은 Unity Transform을 전혀 모르며, 위치 변화 방향과 SimulationFacing으로
    /// 사용할 방향을 하나의 TrajectoryDirection으로 묶는다. 따라서 호출자가 위치만
    /// 먼저 적용하거나 방향만 따로 적용하는 실수를 구조적으로 피할 수 있다.
    /// </summary>
    public readonly struct UnitTrajectoryStep
    {
        public WorldPointXZ CandidatePosition { get; }
        public ActionDirectionXZ TrajectoryDirection { get; }
        public double ConsumedDistanceWorld { get; }
        public bool RequiresStationaryAlignment { get; }
        public bool ReachedCurrentWaypoint { get; }
        public bool IsValid { get; }

        internal UnitTrajectoryStep(
            WorldPointXZ candidatePosition,
            ActionDirectionXZ trajectoryDirection,
            double consumedDistanceWorld,
            bool requiresStationaryAlignment,
            bool reachedCurrentWaypoint,
            bool isValid,
            bool cornerTravelLimited = false,
            double curveParameter = double.NaN)
        {
            CandidatePosition = candidatePosition;
            TrajectoryDirection = trajectoryDirection;
            ConsumedDistanceWorld = consumedDistanceWorld;
            RequiresStationaryAlignment = requiresStationaryAlignment;
            ReachedCurrentWaypoint = reachedCurrentWaypoint;
            IsValid = isValid;
            CornerTravelLimited = cornerTravelLimited;
            CurveParameter = curveParameter;
        }

        internal bool CornerTravelLimited { get; }
        public double CurveParameter { get; }

        internal static UnitTrajectoryStep Invalid()
            => new UnitTrajectoryStep(default, default, 0d, false, false, false);
    }

    /// <summary>
    /// 두 타일 중심을 실제로 통과하는 개발 중인 권위 곡선 계획이다.
    /// 공유 edge의 실제 교차점에서 원래 cubic을 둘로 나눈다. 각 half의 control hull이 해당
    /// convex hex 안에 있으면 곡선 전체가 안전하다. 실제 frame chord의 공간 검사는
    /// 호출자가 별도로 수행한다. 이 객체는 기하/길이 cache만 보존하며 진행 u를 쓰지 않는다.
    /// </summary>
    public sealed class UnitCenterCurvePlan
    {
        public const string Version = "center-curve-v1";
        private const int ArcBins = 32;
        private const int ArcSearchIterations = 20;
        private const int TrialReductions = 12;
        private readonly double[] _upperPrefix = new double[ArcBins * 2 + 1];
        private Cubic _first, _second;
        private double _splitU;
        public double MaximumCurvature { get; private set; }
        private bool _linear;
        private double _turnAngleDegrees;
        public bool IsValid { get; private set; }
        public double UpperLength => _upperPrefix[ArcBins];
        public WorldPointXZ Start { get; private set; }
        public WorldPointXZ End { get; private set; }

        private readonly struct Cubic
        {
            internal readonly WorldPointXZ A, B, C, D;
            internal Cubic(WorldPointXZ a, WorldPointXZ b, WorldPointXZ c, WorldPointXZ d)
            { A = a; B = b; C = c; D = d; }
        }

        public bool TryBuild(WorldPointXZ actualStart, WorldPointXZ fromCenter,
            WorldPointXZ targetCenter, bool hasPrevious, WorldPointXZ previousCenter,
            bool hasNext, WorldPointXZ nextCenter)
        {
            IsValid = false;
            if (!actualStart.IsValid || !fromCenter.IsValid || !targetCenter.IsValid
                || (hasPrevious && !previousCenter.IsValid) || (hasNext && !nextCenter.IsValid))
                return false;
            double length = Distance(fromCenter, targetCenter);
            if (length <= UnitMovementEvaluationAdapter.PositionTolerance) return false;
            if (!Direction(fromCenter, targetCenter, out ActionDirectionXZ edge)) return false;
            ActionDirectionXZ startDirection = edge, endDirection = edge;
            double startLength = length, endLength = length;
            if (hasPrevious)
            {
                if (!Direction(previousCenter, fromCenter, out ActionDirectionXZ incoming)
                    || !SharedTangent(incoming, edge, out startDirection)) return false;
                startLength = Math.Min(length, Distance(previousCenter, fromCenter));
            }
            if (hasNext)
            {
                if (!Direction(targetCenter, nextCenter, out ActionDirectionXZ outgoing)
                    || !SharedTangent(edge, outgoing, out endDirection)) return false;
                endLength = Math.Min(length, Distance(targetCenter, nextCenter));
            }
            // 먼저 원래 중심 통과 cubic을 만든다. 임의 edge 중점/중간 접선을 강제하지 않는다.
            // 같은 중심의 양쪽 Bezier handle 길이는 min(인접 길이)/3로 공유한다.
            Cubic whole = new Cubic(actualStart, Offset(actualStart, startDirection, startLength/3d),
                Offset(targetCenter, endDirection, -endLength/3d), targetCenter);
            WorldPointXZ edgeMidpoint = Lerp(fromCenter, targetCenter, 0.5d);
            double f0 = Projection(whole.A, edgeMidpoint, edge);
            double f1 = Projection(whole.B, edgeMidpoint, edge);
            double f2 = Projection(whole.C, edgeMidpoint, edge);
            double f3 = Projection(whole.D, edgeMidpoint, edge);
            // control projection이 단조이면 공유 edge 교차는 한 번이다. 그 외 입력은 fallback한다.
            double tolerance = UnitMovementEvaluationAdapter.PositionTolerance;
            if (f0 > tolerance || f3 <= 0d || f1 < f0-tolerance
                || f2 < f1-tolerance || f3 < f2-tolerance) return false;
            double lowCross = 0d, highCross = 1d;
            for (int search = 0; search < 40; search++)
            {
                double middle = (lowCross+highCross)*0.5d;
                Split(whole,middle,out Cubic left,out _);
                if (Projection(left.D,edgeMidpoint,edge) <= 0d) lowCross=middle;
                else highCross=middle;
            }
            _splitU = (lowCross+highCross)*0.5d;
            Split(whole,_splitU,out _first,out _second);
            Start = actualStart;
            End = targetCenter;
            _turnAngleDegrees = UnitActionPoseSample.GetYawDegrees(startDirection,edge)
                + UnitActionPoseSample.GetYawDegrees(edge,endDirection);
            _upperPrefix[0] = 0d;
            MaximumCurvature = 0d;
            for (int index = 0; index < ArcBins; index++)
            {
                double from = (double)index/ArcBins, to = (double)(index+1)/ArcBins;
                _upperPrefix[index+1] = _upperPrefix[index] + IntervalUpper(from,to);
                double curvature = CurvatureUpper(from,to);
                _upperPrefix[ArcBins+1+index] = curvature;
                MaximumCurvature = Math.Max(MaximumCurvature, curvature);
            }
            _linear = Math.Abs(Cross(whole.B.X-whole.A.X,whole.B.Z-whole.A.Z,edge.X,edge.Z)) <= 1e-12d
                && Math.Abs(Cross(whole.D.X-whole.C.X,whole.D.Z-whole.C.Z,edge.X,edge.Z)) <= 1e-12d
                && Distance(actualStart,fromCenter) <= UnitMovementEvaluationAdapter.PositionTolerance;
            IsValid = Finite(UpperLength) && UpperLength > 0d;
            return IsValid;
        }

        public WorldPointXZ ControlPoint(int half, int index)
        {
            Cubic c = half == 0 ? _first : _second;
            switch (index) { case 0: return c.A; case 1: return c.B; case 2: return c.C; default: return c.D; }
        }

        public WorldPointXZ Evaluate(double u)
        {
            if (u <= 0d) return Start;
            if (u >= 1d) return End;
            Cubic c = u <= _splitU ? _first : _second;
            double t = u <= _splitU ? u/_splitU : (u-_splitU)/(1d-_splitU);
            Split(c, t, out Cubic left, out _);
            return left.D;
        }

        public double ArcUpperBetween(double from, double to)
        {
            if (to <= from) return 0d;
            from = Math.Max(0d, from); to = Math.Min(1d, to);
            int first = Math.Min(ArcBins-1, (int)(from*ArcBins));
            int last = Math.Min(ArcBins-1, (int)(to*ArcBins));
            if (first == last) return IntervalUpper(from, to);
            return IntervalUpper(from, (double)(first+1)/ArcBins)
                + _upperPrefix[last]-_upperPrefix[first+1]
                + IntervalUpper((double)last/ArcBins, to);
        }

        /// <summary>
        /// u 등속이 아니라 실제 subcurve control polygon 길이 상한으로 budget을 역산한다.
        /// 모든 trial은 읽기 전용이다. 호출자는 최종 공간/권위 commit 성공 후에만
        /// 반환된 CurveParameter를 저장한다. 끝점도 남은 arc budget 안일 때만 도달한다.
        /// </summary>
        public bool TryStep(double fromU, WorldPointXZ actualPosition, ActionDirectionXZ facing,
            double distanceBudget, double maximumTurnDegrees, out UnitTrajectoryStep step)
        {
            step = UnitTrajectoryStep.Invalid();
            if (!IsValid || !actualPosition.IsValid || !facing.IsValid || !Finite(fromU)
                || fromU < 0d || fromU > 1d || !Finite(distanceBudget) || distanceBudget < 0d
                || !Finite(maximumTurnDegrees) || maximumTurnDegrees < 0d) return false;
            if (Distance(Evaluate(fromU), actualPosition) > UnitMovementEvaluationAdapter.PositionTolerance)
                return false;
            // float commit은 이미 중심에 도달했는데 수치 u만 1 미만일 수 있다.
            // 위치를 바꾸거나 남은 거리를 스냅하지 않고, 실제 도달한 checkpoint만 완료한다.
            if (actualPosition.Equals(End))
            {
                step = new UnitTrajectoryStep(actualPosition,facing,0d,false,true,true,false,1d);
                return true;
            }
            if (distanceBudget == 0d || fromU == 1d)
            {
                step = new UnitTrajectoryStep(actualPosition, facing, 0d, false, fromU == 1d,
                    true, false, fromU);
                return true;
            }
            // 곡률 k에서 한 틱의 접선 변화는 이동거리*k 이하다. 미리 회전 예산 안으로
            // 진입해 중심 후에야 급격히 trial을 줄이는 현상을 피한다. 새 회전속도는 만들지 않는다.
            // [초기 안전안] MaximumCurvature로 전 구간을 같은 속도로 제한했다.
            // 현재는 현재 bin과 회전 준비 거리(v * turnTime) 안의 보수적 상한만 사용한다.
            double localCurvature = LookAheadCurvature(fromU,distanceBudget,maximumTurnDegrees);
            if (localCurvature > 0d && Finite(localCurvature))
                distanceBudget = Math.Min(distanceBudget, maximumTurnDegrees*Math.PI/180d/localCurvature);
            double endU = 1d;
            if (_linear)
                endU = Math.Min(1d,fromU+distanceBudget/UpperLength);
            else if (ArcUpperBetween(fromU, 1d) > distanceBudget)
            {
                double low = fromU, high = 1d;
                for (int index = 0; index < ArcSearchIterations; index++)
                {
                    double mid = (low+high)*0.5d;
                    if (ArcUpperBetween(fromU, mid) <= distanceBudget) low = mid;
                    else high = mid;
                }
                endU = low;
            }
            double rejectedU = endU;
            for (int trial = 0; trial < TrialReductions; trial++)
            {
                if (TryCandidate(fromU, endU, actualPosition, facing, distanceBudget, maximumTurnDegrees, out step))
                {
                    // 절반 축소의 첫 성공을 그대로 채택하면 속도가 불필요하게 양자화된다.
                    // 실제 float chord가 허용되는 인접 구간의 최대 진행량을 유한 횟수로 찾는다.
                    double low = endU, high = rejectedU;
                    for (int search = 0; search < ArcSearchIterations && high > low; search++)
                    {
                        double mid = (low+high)*0.5d;
                        if (TryCandidate(fromU, mid, actualPosition, facing, distanceBudget, maximumTurnDegrees,
                                out UnitTrajectoryStep candidate))
                        { low = mid; step = candidate; }
                        else high = mid;
                    }
                    return true;
                }
                rejectedU = endU;
                endU = (fromU+endU)*0.5d;
            }
            // 시작 120도/반전/큰 dt 등은 무리한 전진 대신 현재 곡선의 첫 접선으로 안전 정렬한다.
            ActionDirectionXZ tangent = Tangent(fromU);
            ActionDirectionXZ rotated = RotateTowards(facing, tangent, maximumTurnDegrees);
            step = new UnitTrajectoryStep(actualPosition, rotated, 0d, true, false, true, false, fromU);
            return true;
        }

        public ActionDirectionXZ AlignmentDirection(double u) => Tangent(u);

        public UnitTrajectoryCorridorResolution Resolve(double u, WorldPointXZ position,
            ActionDirectionXZ facing, double budget, double turnBudget,
            Func<UnitTrajectoryStep, UnitSpatialCandidateVerdict> validate,
            out UnitTrajectoryStep step, out UnitSpatialCandidateVerdict verdict)
        {
            step = UnitTrajectoryStep.Invalid();
            verdict = UnitSpatialCandidateVerdict.Fatal;
            if (validate == null) return UnitTrajectoryCorridorResolution.Invalid;
            double trialBudget = budget;
            for (int trial = 0; trial < TrialReductions; trial++)
            {
                if (!TryStep(u,position,facing,trialBudget,turnBudget,out step))
                    return UnitTrajectoryCorridorResolution.Invalid;
                verdict = validate(step);
                if (verdict == UnitSpatialCandidateVerdict.Accepted)
                    return step.RequiresStationaryAlignment ? UnitTrajectoryCorridorResolution.StationaryAlignment
                        : trial == 0 ? UnitTrajectoryCorridorResolution.FullSmooth : UnitTrajectoryCorridorResolution.ReducedSmooth;
                if (verdict == UnitSpatialCandidateVerdict.Fatal) return UnitTrajectoryCorridorResolution.Invalid;
                if (verdict == UnitSpatialCandidateVerdict.RouteInvalidated) return UnitTrajectoryCorridorResolution.RepathRequired;
                trialBudget *= 0.5d;
            }
            step = new UnitTrajectoryStep(position,RotateTowards(facing,Tangent(u),turnBudget),
                0d,true,false,true,false,u);
            verdict = validate(step);
            return verdict == UnitSpatialCandidateVerdict.Accepted
                ? UnitTrajectoryCorridorResolution.StationaryAlignment : UnitTrajectoryCorridorResolution.RepathRequired;
        }

        private double LookAheadCurvature(double u,double distanceBudget,double turnBudgetDegrees)
        {
            if (_linear) return 0d;
            int first = Math.Min(ArcBins-1,(int)(u*ArcBins));
            double lookAhead = turnBudgetDegrees > 0d
                ? Math.Max(distanceBudget,distanceBudget*_turnAngleDegrees/turnBudgetDegrees)
                : distanceBudget;
            double until = _upperPrefix[first]+lookAhead;
            double result = 0d;
            // 준비 거리는 품질 계획용이다. 실제 이동은 뒤의 subcurve arc/chord 검사를 다시 통과한다.
            for (int index = first; index < ArcBins; index++)
            {
                result = Math.Max(result,_upperPrefix[ArcBins+1+index]);
                if (_upperPrefix[index+1] >= until) break;
            }
            return result;
        }

        private bool TryCandidate(double fromU, double u, WorldPointXZ actualPosition, ActionDirectionXZ facing,
            double budget, double turnLimit, out UnitTrajectoryStep step)
        {
            step = UnitTrajectoryStep.Invalid();
            WorldPointXZ precise = Evaluate(u);
            // 실제 Unity commit 경계와 같은 float 좌표에서 chord를 만든다.
            WorldPointXZ.TryCreate((float)precise.X, (float)precise.Z, out WorldPointXZ position);
            // endpoint로 조기 양자화되는 후보를 그대로 commit하면 다음 frame의 chord가 0이 된다.
            // 남은 전체 arc도 budget 안인 경우에만 u=1로 완료하고, 아니면 더 작은 후보를 찾는다.
            if (position.Equals(End) && u < 1d)
            {
                if (ArcUpperBetween(fromU,1d) > budget) return false;
                u = 1d;
            }
            double distance = Distance(actualPosition, position);
            if (distance <= 0d || distance > budget
                || !Direction(actualPosition, position, out ActionDirectionXZ chord)
                || UnitActionPoseSample.GetYawDegrees(facing, chord) > turnLimit) return false;
            step = new UnitTrajectoryStep(position, chord, distance, false,
                u == 1d, true, false, u);
            return true;
        }

        private ActionDirectionXZ Tangent(double u)
        {
            Cubic c = u <= _splitU ? _first : _second;
            double t = u <= _splitU ? u/_splitU : (u-_splitU)/(1d-_splitU);
            double a = (1d-t)*(1d-t), b = 2d*(1d-t)*t, d = t*t;
            ActionDirectionXZ.TryCreate(a*(c.B.X-c.A.X)+b*(c.C.X-c.B.X)+d*(c.D.X-c.C.X),
                a*(c.B.Z-c.A.Z)+b*(c.C.Z-c.B.Z)+d*(c.D.Z-c.C.Z), out ActionDirectionXZ result);
            return result;
        }
        private static double Projection(WorldPointXZ p, WorldPointXZ origin, ActionDirectionXZ direction)
            => (p.X-origin.X)*direction.X+(p.Z-origin.Z)*direction.Z;

        private static bool SharedTangent(ActionDirectionXZ a, ActionDirectionXZ b,
            out ActionDirectionXZ tangent)
        {
            tangent = default;
            return UnitActionPoseSample.GetYawDegrees(a,b) < UnitServerTrajectoryPlanner.ReverseAlignmentDegrees
                && ActionDirectionXZ.TryCreate(a.X+b.X, a.Z+b.Z, out tangent);
        }
        private static ActionDirectionXZ RotateTowards(ActionDirectionXZ from, ActionDirectionXZ to, double cap)
        {
            if (!to.IsValid) return from;
            double a = Math.Atan2(from.X, from.Z), b = Math.Atan2(to.X,to.Z);
            double delta = Math.Atan2(Math.Sin(b-a),Math.Cos(b-a));
            double limit = cap*Math.PI/180d;
            double yaw = a+Math.Max(-limit,Math.Min(limit,delta));
            ActionDirectionXZ.TryCreate(Math.Sin(yaw),Math.Cos(yaw),out ActionDirectionXZ result);
            return result;
        }
        private double IntervalUpper(double from, double to)
        {
            if (to <= from) return 0d;
            if (from < _splitU && to > _splitU)
                return IntervalUpper(from,_splitU)+IntervalUpper(_splitU,to);
            Cubic c = to <= _splitU ? _first : _second;
            double a = to <= _splitU ? from/_splitU : (from-_splitU)/(1d-_splitU);
            double b = to <= _splitU ? to/_splitU : (to-_splitU)/(1d-_splitU);
            Split(c,b,out Cubic left,out _);
            if (a > 0d) Split(left,a/b,out _,out left);
            return Distance(left.A,left.B)+Distance(left.B,left.C)+Distance(left.C,left.D);
        }
        private double CurvatureUpper(double from,double to)
        {
            if (from < _splitU && to > _splitU)
                return Math.Max(CurvatureUpper(from,_splitU),CurvatureUpper(_splitU,to));
            Cubic c = to <= _splitU ? _first : _second;
            double a = to <= _splitU ? from/_splitU : (from-_splitU)/(1d-_splitU);
            double b = to <= _splitU ? to/_splitU : (to-_splitU)/(1d-_splitU);
            Split(c,b,out Cubic part,out _);
            if (a > 0d) Split(part,a/b,out _,out part);
            if (!Direction(part.A,part.D,out ActionDirectionXZ axis)) return double.PositiveInfinity;
            double x0=3d*(part.B.X-part.A.X),z0=3d*(part.B.Z-part.A.Z);
            double x1=3d*(part.C.X-part.B.X),z1=3d*(part.C.Z-part.B.Z);
            double x2=3d*(part.D.X-part.C.X),z2=3d*(part.D.Z-part.C.Z);
            double minimum = Math.Min(x0*axis.X+z0*axis.Z,
                Math.Min(x1*axis.X+z1*axis.Z,x2*axis.X+z2*axis.Z));
            if (minimum <= 0d) return double.PositiveInfinity;
            double ax0=2d*(x1-x0),az0=2d*(z1-z0),ax1=2d*(x2-x1),az1=2d*(z2-z1);
            double cross = Math.Max(Math.Abs(Cross(x0,z0,ax0,az0)),Math.Abs(Cross(x0,z0,ax1,az1)));
            cross = Math.Max(cross,Math.Max(Math.Abs(Cross(x1,z1,ax0,az0)),Math.Abs(Cross(x1,z1,ax1,az1))));
            cross = Math.Max(cross,Math.Max(Math.Abs(Cross(x2,z2,ax0,az0)),Math.Abs(Cross(x2,z2,ax1,az1))));
            return cross/(minimum*minimum*minimum);
        }
        private static double Cross(double ax,double az,double bx,double bz) => ax*bz-az*bx;

        private static void Split(Cubic c,double t,out Cubic left,out Cubic right)
        {
            WorldPointXZ a=Lerp(c.A,c.B,t),b=Lerp(c.B,c.C,t),d=Lerp(c.C,c.D,t);
            WorldPointXZ e=Lerp(a,b,t),f=Lerp(b,d,t),g=Lerp(e,f,t);
            left=new Cubic(c.A,a,e,g);right=new Cubic(g,f,d,c.D);
        }
        private static WorldPointXZ Lerp(WorldPointXZ a,WorldPointXZ b,double t)
        { WorldPointXZ.TryCreate(a.X+(b.X-a.X)*t,a.Z+(b.Z-a.Z)*t,out WorldPointXZ p);return p; }
        private static WorldPointXZ Offset(WorldPointXZ a,ActionDirectionXZ d,double length)
        { WorldPointXZ.TryCreate(a.X+d.X*length,a.Z+d.Z*length,out WorldPointXZ p);return p; }
        private static bool Direction(WorldPointXZ a,WorldPointXZ b,out ActionDirectionXZ d)
            => ActionDirectionXZ.TryCreate(b.X-a.X,b.Z-a.Z,out d);
        private static double Distance(WorldPointXZ a,WorldPointXZ b)
        { double x=b.X-a.X,z=b.Z-a.Z;return Math.Sqrt(x*x+z*z); }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>한 코너의 중심·다음 중심과 기하 정보만 보존한다.</summary>
    public struct UnitCornerSpeedProfile
    {
        public bool Valid;
        public bool HasGeometry;
        public WorldPointXZ Corner, Next;
        public double AngleDegrees, Length;
    }

    /// <summary>현재 접근과 직전 코너 회복을 분리해 중심 통과 때 감속이 끊기지 않게 한다.</summary>
    public struct UnitCornerSpeedState
    {
        public UnitCornerSpeedProfile Approach, Outgoing;
        public bool IsActive => Approach.Valid || Outgoing.Valid;
        public UnitCornerSpeedProfile ObservedCorner => Outgoing.Valid ? Outgoing : Approach;
    }

    /// <summary>방향·회전·중심 판정은 바꾸지 않고 코너 전후 실제 이동량만 제한한다.</summary>
    public static class UnitCornerSpeedPolicy
    {
        public const string Version = "corner-speed-v1";
        // 정지/이동 임계가 아니라 정규화 방향의 영각 근처 수치 정밀도(도)다.
        private const double AnglePrecisionDegrees = 0.00001d;

        public static double Evaluate(ref UnitCornerSpeedState state,
            WorldPointXZ current, ActionDirectionXZ facing, WorldPointXZ waypoint,
            bool hasNext, WorldPointXZ next, double nominalTravel, double deltaTime,
            double maximumTurnDegrees, double incomingSegmentLengthWorld = 0d)
        {
            if (!current.IsValid || !facing.IsValid || !waypoint.IsValid
                || !FinitePositive(nominalTravel) || !FinitePositive(deltaTime)
                || !FinitePositive(maximumTurnDegrees))
            { state = default; return nominalTravel; }

            double speed = nominalTravel / deltaTime;
            double degreesPerSecond = maximumTurnDegrees / deltaTime;
            if (state.Approach.HasGeometry && !Same(state.Approach.Corner, waypoint))
            {
                state.Outgoing = state.Approach.Valid && Same(state.Approach.Next, waypoint)
                    ? state.Approach : default;
                state.Approach = default;
            }
            if (state.Outgoing.Valid && !Same(state.Outgoing.Next, waypoint))
                state.Outgoing = default;

            double distance = Distance(current, waypoint);
            if (hasNext && next.IsValid && !Same(waypoint, next)
                && (!state.Approach.HasGeometry || !Same(state.Approach.Next, next)))
            {
                // 직선 판정도 같은 waypoint/next 수명 동안 보존해 반복 정규화·각도 계산을 피한다.
                state.Approach = new UnitCornerSpeedProfile
                    { HasGeometry = true, Corner = waypoint, Next = next };
                if (ActionDirectionXZ.TryCreate(waypoint.X-current.X, waypoint.Z-current.Z, out var incoming)
                    && ActionDirectionXZ.TryCreate(next.X-waypoint.X, next.Z-waypoint.Z, out var outgoing))
                {
                    double angle = UnitActionPoseSample.GetYawDegrees(incoming, outgoing);
                    double incomingLength = incomingSegmentLengthWorld
                        > UnitMovementEvaluationAdapter.PositionTolerance
                        ? incomingSegmentLengthWorld : distance;
                    double length = Math.Min(incomingLength, Distance(waypoint, next));
                    if (angle > AnglePrecisionDegrees
                        && angle < UnitServerTrajectoryPlanner.ReverseAlignmentDegrees
                        && length > UnitMovementEvaluationAdapter.PositionTolerance)
                        state.Approach = new UnitCornerSpeedProfile { Valid=true, HasGeometry=true,
                            Corner=waypoint, Next=next, AngleDegrees=angle, Length=length };
                }
            }
            if (!hasNext) state.Approach = default;

            double factor = 1d;
            if (state.Approach.Valid)
            {
                double turnTime = state.Approach.AngleDegrees / degreesPerSecond;
                double segmentTime = state.Approach.Length / speed;
                double cornerFactor = segmentTime / (segmentTime + turnTime);
                double approach = Smooth(1d - distance / (speed * turnTime));
                factor = 1d - (1d-cornerFactor) * approach;
            }
            if (state.Outgoing.Valid
                && ActionDirectionXZ.TryCreate(waypoint.X-current.X, waypoint.Z-current.Z, out var desired))
            {
                double yaw = UnitActionPoseSample.GetYawDegrees(facing, desired);
                double turnTime = state.Outgoing.AngleDegrees / degreesPerSecond;
                double segmentTime = state.Outgoing.Length / speed;
                double cornerFactor = segmentTime / (segmentTime+turnTime);
                double recovery = Smooth(1d-yaw/state.Outgoing.AngleDegrees);
                factor = Math.Min(factor, cornerFactor+(1d-cornerFactor)*recovery);
                if (yaw <= AnglePrecisionDegrees)
                    state.Outgoing = default;
            }
            return nominalTravel * Math.Max(0d, Math.Min(1d, factor));
        }

        // 절대 이동량 상한이므로 여러 probe와 최종 stage에 같은 값을 적용해도 중복 감속하지 않는다.
        // 원 planner의 capture/회전 판단은 nominal budget을 그대로 사용한다.
        public static UnitTrajectoryStep Limit(UnitTrajectoryStep step, WorldPointXZ current,
            WorldPointXZ waypoint, double cap)
        {
            if (!step.IsValid || double.IsPositiveInfinity(cap)) return step;
            if (double.IsNaN(cap) || cap < 0d || double.IsNegativeInfinity(cap))
                return UnitTrajectoryStep.Invalid();
            if (step.CornerTravelLimited && step.ConsumedDistanceWorld <= cap) return step;
            double dx = step.CandidatePosition.X - current.X;
            double dz = step.CandidatePosition.Z - current.Z;
            double distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance <= cap || distance <= 0d) return step;
            double travel = Math.Max(0d, cap);
            if (!WorldPointXZ.TryCreate(current.X + dx * (travel / distance),
                    current.Z + dz * (travel / distance), out var candidate))
                return UnitTrajectoryStep.Invalid();
            double ex = candidate.X - waypoint.X;
            double ez = candidate.Z - waypoint.Z;
            double tolerance = UnitMovementEvaluationAdapter.PositionTolerance;
            return new UnitTrajectoryStep(candidate, step.TrajectoryDirection, travel,
                step.RequiresStationaryAlignment, ex * ex + ez * ez <= tolerance * tolerance, true, true);
        }

        private static bool Same(WorldPointXZ a, WorldPointXZ b)
            => Distance(a, b) <= UnitMovementEvaluationAdapter.PositionTolerance;

        private static double Distance(WorldPointXZ a, WorldPointXZ b)
        {
            double x = a.X - b.X;
            double z = a.Z - b.Z;
            return Math.Sqrt(x * x + z * z);
        }

        private static bool FinitePositive(double x)
            => !double.IsNaN(x) && !double.IsInfinity(x) && x > 0d;

        private static double Smooth(double x)
        {
            x = Math.Max(0d, Math.Min(1d, x));
            return x * x * (3d - 2d * x);
        }
    }

    /// <summary>
    /// 서버 A*·추격·재경로·전투 복귀가 함께 사용하는 순수 trajectory planner다.
    ///
    /// 중요한 원칙:
    /// 1) 현재 waypoint 중심까지 현재 선분을 따라 진행하고, 다음 선분 방향은 그 중심을 소비한 뒤 적용한다.
    /// 2) 한 틱의 방향 변화는 maximumTurnDegrees를 넘지 않는다.
    /// 3) 위치는 계산된 TrajectoryDirection으로만 진행한다. 이 때문에 이동 벡터와
    ///    SimulationFacing은 부동소수점 정규화 오차 외에는 동일하다.
    /// 4) 150도 이상의 반전은 이동하지 않고 정지 정렬 후보를 반환한다.
    ///
    /// logical path corridor 검사는 맵을 아는 adapter가 이 후보를 받은 뒤 수행한다.
    /// planner 자신은 Collider, HexMetrics, 씬 또는 NGO를 참조하지 않는다.
    /// </summary>
    public static class UnitServerTrajectoryPlanner
    {
        public const double DefaultMaximumTurnDegreesPerSecond = 270d;
        public const double ReverseAlignmentDegrees = 150d;

        public static bool TryPlan(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            out UnitTrajectoryStep step)
        {
            step = UnitTrajectoryStep.Invalid();
            if (!currentPosition.IsValid
                || !currentFacing.IsValid
                || !currentWaypoint.IsValid
                || (hasNextWaypoint && !nextWaypoint.IsValid)
                || !IsFiniteNonNegative(maximumTravelDistanceWorld)
                || !IsFiniteNonNegative(maximumTurnDegrees)
                || !IsFiniteNonNegative(cornerLookAheadDistanceWorld))
            {
                return false;
            }

            double toWaypointX = currentWaypoint.X - currentPosition.X;
            double toWaypointZ = currentWaypoint.Z - currentPosition.Z;
            double distanceToWaypoint = Math.Sqrt(
                toWaypointX * toWaypointX + toWaypointZ * toWaypointZ);
            if (!IsFiniteNonNegative(distanceToWaypoint)) return false;

            // 마지막 목적지에 이미 도착한 호출은 이동 의도가 아니다. endpoint NoIntent는
            // production adapter가 별도로 게시하므로 여기서는 유효한 0거리 후보를 만든다.
            if (distanceToWaypoint <= UnitMovementEvaluationAdapter.PositionTolerance)
            {
                step = new UnitTrajectoryStep(
                    currentPosition,
                    currentFacing,
                    0d,
                    false,
                    true,
                    true);
                return true;
            }

            if (!ActionDirectionXZ.TryCreate(
                toWaypointX, toWaypointZ, out ActionDirectionXZ toWaypoint))
            {
                return false;
            }

            // 기본 A*는 현재 checkpoint 중심을 향하는 center-to-center 선분이다.
            // 다음 선분 방향을 현재 중심 도달 전에 위치 trajectory에 섞으면 안쪽 코너를
            // 잘라 중심을 생략하거나, 중심으로 되돌아오기 위해 역선회/정지하는 문제가 생긴다.
            // nextWaypoint/look-ahead 입력은 adapter 계약 호환과 유효성 검사에 보존하지만,
            // 방향 전환은 현재 중심을 실제 소비한 다음 선분의 첫 frame부터 수행한다.
            ActionDirectionXZ desiredTangent = toWaypoint;

            double rawYawError = UnitActionPoseSample.GetYawDegrees(
                currentFacing, toWaypoint);
            if (!IsFiniteNonNegative(rawYawError)) return false;

            // 중심 바로 앞에서는 남은 거리보다 회전 오차가 큰 상태로 계속 전진하면
            // 작은 원을 그리며 중심 주위를 도는 현상이 생긴다. 최대 두 frame 이동 거리
            // 안에서는 먼저 중심 방향으로 정렬하고, 정렬 가능한 frame에 정확히 중심까지
            // 이동한다. 이는 위치 스냅이 아니라 이동량을 남은 거리로 제한한 권위 이동이다.
            double centerCaptureDistance = Math.Max(
                UnitMovementEvaluationAdapter.PositionTolerance,
                maximumTravelDistanceWorld * 2d);
            bool insideCenterCapture = distanceToWaypoint <= centerCaptureDistance;
            bool requiresStationaryAlignment = rawYawError >= ReverseAlignmentDegrees
                || (insideCenterCapture && rawYawError > maximumTurnDegrees);
            ActionDirectionXZ trajectoryDirection = requiresStationaryAlignment
                ? RotateTowards(currentFacing, toWaypoint, maximumTurnDegrees)
                : insideCenterCapture
                    ? toWaypoint
                    : RotateTowards(currentFacing, desiredTangent, maximumTurnDegrees);
            if (!trajectoryDirection.IsValid) return false;

            double travelDistance = requiresStationaryAlignment
                ? 0d
                : Math.Min(maximumTravelDistanceWorld, distanceToWaypoint);

            WorldPointXZ candidatePosition;
            bool reachesCenterThisStep = !requiresStationaryAlignment
                && insideCenterCapture
                && travelDistance >= distanceToWaypoint
                    - UnitMovementEvaluationAdapter.PositionTolerance;
            if (reachesCenterThisStep)
            {
                candidatePosition = currentWaypoint;
            }
            else if (!WorldPointXZ.TryCreate(
                         currentPosition.X + trajectoryDirection.X * travelDistance,
                         currentPosition.Z + trajectoryDirection.Z * travelDistance,
                         out candidatePosition))
            {
                return false;
            }

            // 기본 A*의 중간·최종 waypoint는 모두 같은 중심 도달 계약을 사용한다.
            // 최근접 통과, pass-plane 교차 또는 다음 선분 방향만으로 checkpoint를 소비하지
            // 않는다. candidate를 중심에 정확히 제한한 frame만 완료로 기록한다.
            double candidateToWaypointX = currentWaypoint.X - candidatePosition.X;
            double candidateToWaypointZ = currentWaypoint.Z - candidatePosition.Z;
            double candidateDistanceSquared =
                candidateToWaypointX * candidateToWaypointX
                + candidateToWaypointZ * candidateToWaypointZ;
            double toleranceSquared = UnitMovementEvaluationAdapter.PositionTolerance
                * UnitMovementEvaluationAdapter.PositionTolerance;
            bool reachedWaypoint = candidateDistanceSquared <= toleranceSquared;

            step = new UnitTrajectoryStep(
                candidatePosition,
                trajectoryDirection,
                travelDistance,
                requiresStationaryAlignment,
                reachedWaypoint,
                true);
            return true;
        }

        private static ActionDirectionXZ RotateTowards(
            ActionDirectionXZ from,
            ActionDirectionXZ to,
            double maximumDegrees)
        {
            if (!from.IsValid || !to.IsValid || !IsFiniteNonNegative(maximumDegrees))
                return default;

            double fromYaw = Math.Atan2(from.X, from.Z);
            double toYaw = Math.Atan2(to.X, to.Z);
            double delta = WrapRadians(toYaw - fromYaw);
            double maximumRadians = maximumDegrees * Math.PI / 180d;
            double applied = Math.Max(-maximumRadians, Math.Min(maximumRadians, delta));
            double resultYaw = fromYaw + applied;
            return ActionDirectionXZ.TryCreate(
                Math.Sin(resultYaw), Math.Cos(resultYaw), out ActionDirectionXZ result)
                ? result
                : default;
        }

        private static double WrapRadians(double radians)
        {
            double twoPi = Math.PI * 2d;
            double wrapped = (radians + Math.PI) % twoPi;
            if (wrapped < 0d) wrapped += twoPi;
            return wrapped - Math.PI;
        }

        private static bool IsFiniteNonNegative(double value)
            => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0d;
    }

    public enum UnitTrajectoryCorridorSampleResult
    {
        OutsideCorridor = 0,
        Blocked = 1,
        Walkable = 2,
        StartTileEgress = 3,
        FinalDestination = 4
    }

    /// <summary>
    /// 이동 중 새 경로가 실제 Root보다 뒤에서 시작할 때 사용할 도착-커밋 경로 합성 정책이다.
    /// 현재 논리 타일에서 앞쪽 인접 타일까지를 첫 segment로 보존하므로, 호출 측은 앞쪽 타일을
    /// 미리 UnitData.Position에 기록할 필요가 없다. 실제 Root 경계 통과는 route checkpoint와
    /// 독립된 공용 spatial transition API가 커밋한다.
    /// </summary>
    public static class UnitPathStartTransitionPolicy
    {
        public static bool TryBuildArrivalCommittedPath(
            HexCoord logicalStart,
            HexCoord stagedStart,
            IReadOnlyList<HexCoord> routeFromStagedStart,
            out List<HexCoord> path)
        {
            path = null;

            // 비인접 타일까지 한 번에 논리 이동시키는 경로는 만들지 않는다.
            if (HexCoord.Distance(logicalStart, stagedStart) != 1)
                return false;
            if (routeFromStagedStart == null || routeFromStagedStart.Count == 0)
                return false;
            if (routeFromStagedStart[0] != stagedStart)
                return false;

            path = new List<HexCoord>(routeFromStagedStart.Count + 1)
            {
                logicalStart
            };
            for (int i = 0; i < routeFromStagedStart.Count; i++)
            {
                HexCoord waypoint = routeFromStagedStart[i];
                if (path[path.Count - 1] != waypoint)
                    path.Add(waypoint);
            }

            if (path.Count < 2)
            {
                path = null;
                return false;
            }

            return true;
        }
    }

    /// <summary>
    /// A* path index와 corridor sample의 walkability 의미를 일치시키는 순수 정책이다.
    /// path[0]은 첫 segment에서 빠져나가는 출발점으로만 non-walkable을 허용한다.
    /// </summary>
    public static class UnitTrajectoryCorridorSamplePolicy
    {
        public static UnitTrajectoryCorridorSampleResult Evaluate(
            int pathCount,
            int waypointIndex,
            int matchedPathIndex,
            bool isWalkable)
        {
            if (pathCount < 2
                || waypointIndex < 1
                || waypointIndex >= pathCount
                || matchedPathIndex < 0
                || matchedPathIndex >= pathCount)
            {
                return UnitTrajectoryCorridorSampleResult.OutsideCorridor;
            }

            int firstAllowed = Math.Max(0, waypointIndex - 1);
            int lastAllowed = Math.Min(pathCount - 1, waypointIndex + 1);
            if (matchedPathIndex < firstAllowed || matchedPathIndex > lastAllowed)
                return UnitTrajectoryCorridorSampleResult.OutsideCorridor;

            if (isWalkable)
                return UnitTrajectoryCorridorSampleResult.Walkable;
            if (waypointIndex == 1 && matchedPathIndex == 0)
                return UnitTrajectoryCorridorSampleResult.StartTileEgress;
            if (matchedPathIndex == pathCount - 1)
                return UnitTrajectoryCorridorSampleResult.FinalDestination;

            return UnitTrajectoryCorridorSampleResult.Blocked;
        }
    }

    /// <summary>
    /// planner 후보를 logical path corridor에 맞추기 위해 선택한 fallback이다.
    /// RepathRequired는 현재 pose 자체도 안전하지 않아 실제 A* 재탐색이 필요하다는 뜻이다.
    /// </summary>
    public enum UnitTrajectoryCorridorResolution
    {
        Invalid = 0,
        FullSmooth = 1,
        ReducedSmooth = 2,
        FullDirect = 3,
        ReducedDirect = 4,
        StationaryAlignment = 5,
        RepathRequired = 6
    }

    /// <summary>
    /// 순수 trajectory planner와 맵 adapter의 corridor 판정을 연결한다.
    /// full smooth → 축소 smooth → full direct → 축소 direct → 제자리 정렬 순서로
    /// 안전 후보를 찾고, 현재 pose까지 안전하지 않을 때만 A* 재탐색을 요구한다.
    /// </summary>
    public static class UnitTrajectoryCorridorResolver
    {
        public const int MaximumDistanceReductionAttempts = 8;
        private const double ReductionFactor = 0.5d;

        public static UnitTrajectoryCorridorResolution Resolve(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            Func<UnitTrajectoryStep, bool> isStepInsideCorridor,
            out UnitTrajectoryStep resolvedStep)
        {
            resolvedStep = UnitTrajectoryStep.Invalid();
            if (isStepInsideCorridor == null)
                return UnitTrajectoryCorridorResolution.Invalid;

            bool plannedAny = false;
            if (TryPlan(
                    currentPosition,
                    currentFacing,
                    currentWaypoint,
                    hasNextWaypoint,
                    nextWaypoint,
                    maximumTravelDistanceWorld,
                    maximumTurnDegrees,
                    cornerLookAheadDistanceWorld,
                    out UnitTrajectoryStep smoothStep))
            {
                plannedAny = true;
                if (isStepInsideCorridor(smoothStep))
                {
                    resolvedStep = smoothStep;
                    return UnitTrajectoryCorridorResolution.FullSmooth;
                }
            }

            UnitTrajectoryCorridorResolution reducedSmooth = TryReduced(
                currentPosition,
                currentFacing,
                currentWaypoint,
                hasNextWaypoint,
                nextWaypoint,
                maximumTravelDistanceWorld,
                maximumTurnDegrees,
                cornerLookAheadDistanceWorld,
                isStepInsideCorridor,
                out UnitTrajectoryStep reducedSmoothStep,
                out bool reducedSmoothPlanned);
            plannedAny |= reducedSmoothPlanned;
            if (reducedSmooth == UnitTrajectoryCorridorResolution.ReducedSmooth)
            {
                resolvedStep = reducedSmoothStep;
                return reducedSmooth;
            }

            if (TryPlan(
                    currentPosition,
                    currentFacing,
                    currentWaypoint,
                    false,
                    default,
                    maximumTravelDistanceWorld,
                    maximumTurnDegrees,
                    0d,
                    out UnitTrajectoryStep directStep))
            {
                plannedAny = true;
                if (isStepInsideCorridor(directStep))
                {
                    resolvedStep = directStep;
                    return UnitTrajectoryCorridorResolution.FullDirect;
                }
            }

            UnitTrajectoryCorridorResolution reducedDirect = TryReduced(
                currentPosition,
                currentFacing,
                currentWaypoint,
                false,
                default,
                maximumTravelDistanceWorld,
                maximumTurnDegrees,
                0d,
                isStepInsideCorridor,
                out UnitTrajectoryStep reducedDirectStep,
                out bool reducedDirectPlanned);
            plannedAny |= reducedDirectPlanned;
            if (reducedDirect == UnitTrajectoryCorridorResolution.ReducedDirect)
            {
                resolvedStep = reducedDirectStep;
                return reducedDirect;
            }

            // 이동량 0으로 planner를 호출해 maximumTurnDegrees로 제한된 회전 방향을 얻는다.
            // RequiresStationaryAlignment를 강제하면 reducer는 raw waypoint 방향으로 Align을
            // 판정하고, SimulationFacing은 제한된 방향만 commit한다.
            if (TryPlan(
                    currentPosition,
                    currentFacing,
                    currentWaypoint,
                    false,
                    default,
                    0d,
                    maximumTurnDegrees,
                    0d,
                    out UnitTrajectoryStep zeroDistanceStep))
            {
                plannedAny = true;
                var stationaryStep = new UnitTrajectoryStep(
                    zeroDistanceStep.CandidatePosition,
                    zeroDistanceStep.TrajectoryDirection,
                    0d,
                    true,
                    zeroDistanceStep.ReachedCurrentWaypoint,
                    true);
                if (isStepInsideCorridor(stationaryStep))
                {
                    resolvedStep = stationaryStep;
                    return UnitTrajectoryCorridorResolution.StationaryAlignment;
                }
            }

            return plannedAny
                ? UnitTrajectoryCorridorResolution.RepathRequired
                : UnitTrajectoryCorridorResolution.Invalid;
        }

        /// <summary>
        /// typed 후보 verdict를 사용하는 권위 경로다. RouteInvalidated와 Fatal은 첫 후보에서
        /// 즉시 종료하며 거리 축소로 막힌 경계에 점근하지 않는다.
        /// </summary>
        public static UnitTrajectoryCorridorResolution Resolve(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            Func<UnitTrajectoryStep, UnitSpatialCandidateVerdict> evaluateCandidate,
            out UnitTrajectoryStep resolvedStep,
            out UnitSpatialCandidateVerdict finalVerdict)
        {
            resolvedStep = UnitTrajectoryStep.Invalid();
            finalVerdict = UnitSpatialCandidateVerdict.Fatal;
            if (evaluateCandidate == null)
                return UnitTrajectoryCorridorResolution.Invalid;

            bool plannedAny = false;
            if (TryPlan(
                    currentPosition, currentFacing, currentWaypoint,
                    hasNextWaypoint, nextWaypoint, maximumTravelDistanceWorld,
                    maximumTurnDegrees, cornerLookAheadDistanceWorld,
                    out UnitTrajectoryStep smoothStep))
            {
                plannedAny = true;
                finalVerdict = evaluateCandidate(smoothStep);
                if (finalVerdict == UnitSpatialCandidateVerdict.Accepted)
                {
                    resolvedStep = smoothStep;
                    return UnitTrajectoryCorridorResolution.FullSmooth;
                }
                if (finalVerdict == UnitSpatialCandidateVerdict.RouteInvalidated)
                    return UnitTrajectoryCorridorResolution.RepathRequired;
                if (finalVerdict == UnitSpatialCandidateVerdict.Fatal)
                    return UnitTrajectoryCorridorResolution.Invalid;
            }

            UnitTrajectoryCorridorResolution reducedSmooth = TryReduced(
                currentPosition, currentFacing, currentWaypoint,
                hasNextWaypoint, nextWaypoint, maximumTravelDistanceWorld,
                maximumTurnDegrees, cornerLookAheadDistanceWorld,
                evaluateCandidate, out UnitTrajectoryStep reducedSmoothStep,
                out bool reducedSmoothPlanned, out finalVerdict);
            plannedAny |= reducedSmoothPlanned;
            if (reducedSmooth == UnitTrajectoryCorridorResolution.ReducedSmooth)
            {
                resolvedStep = reducedSmoothStep;
                return reducedSmooth;
            }
            if (finalVerdict == UnitSpatialCandidateVerdict.RouteInvalidated)
                return UnitTrajectoryCorridorResolution.RepathRequired;
            if (finalVerdict == UnitSpatialCandidateVerdict.Fatal)
                return UnitTrajectoryCorridorResolution.Invalid;

            if (TryPlan(
                    currentPosition, currentFacing, currentWaypoint,
                    false, default, maximumTravelDistanceWorld,
                    maximumTurnDegrees, 0d, out UnitTrajectoryStep directStep))
            {
                plannedAny = true;
                finalVerdict = evaluateCandidate(directStep);
                if (finalVerdict == UnitSpatialCandidateVerdict.Accepted)
                {
                    resolvedStep = directStep;
                    return UnitTrajectoryCorridorResolution.FullDirect;
                }
                if (finalVerdict == UnitSpatialCandidateVerdict.RouteInvalidated)
                    return UnitTrajectoryCorridorResolution.RepathRequired;
                if (finalVerdict == UnitSpatialCandidateVerdict.Fatal)
                    return UnitTrajectoryCorridorResolution.Invalid;
            }

            UnitTrajectoryCorridorResolution reducedDirect = TryReduced(
                currentPosition, currentFacing, currentWaypoint,
                false, default, maximumTravelDistanceWorld,
                maximumTurnDegrees, 0d, evaluateCandidate,
                out UnitTrajectoryStep reducedDirectStep,
                out bool reducedDirectPlanned, out finalVerdict);
            plannedAny |= reducedDirectPlanned;
            if (reducedDirect == UnitTrajectoryCorridorResolution.ReducedDirect)
            {
                resolvedStep = reducedDirectStep;
                return reducedDirect;
            }
            if (finalVerdict == UnitSpatialCandidateVerdict.RouteInvalidated)
                return UnitTrajectoryCorridorResolution.RepathRequired;
            if (finalVerdict == UnitSpatialCandidateVerdict.Fatal)
                return UnitTrajectoryCorridorResolution.Invalid;

            if (TryPlan(
                    currentPosition, currentFacing, currentWaypoint,
                    false, default, 0d, maximumTurnDegrees, 0d,
                    out UnitTrajectoryStep zeroDistanceStep))
            {
                plannedAny = true;
                var stationaryStep = new UnitTrajectoryStep(
                    zeroDistanceStep.CandidatePosition,
                    zeroDistanceStep.TrajectoryDirection,
                    0d,
                    true,
                    zeroDistanceStep.ReachedCurrentWaypoint,
                    true);
                finalVerdict = evaluateCandidate(stationaryStep);
                if (finalVerdict == UnitSpatialCandidateVerdict.Accepted)
                {
                    resolvedStep = stationaryStep;
                    return UnitTrajectoryCorridorResolution.StationaryAlignment;
                }
                if (finalVerdict == UnitSpatialCandidateVerdict.RouteInvalidated)
                    return UnitTrajectoryCorridorResolution.RepathRequired;
                if (finalVerdict == UnitSpatialCandidateVerdict.Fatal)
                    return UnitTrajectoryCorridorResolution.Invalid;
            }

            finalVerdict = UnitSpatialCandidateVerdict.CandidateUnsafe;
            return plannedAny
                ? UnitTrajectoryCorridorResolution.RepathRequired
                : UnitTrajectoryCorridorResolution.Invalid;
        }

        private static UnitTrajectoryCorridorResolution TryReduced(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            Func<UnitTrajectoryStep, UnitSpatialCandidateVerdict> evaluateCandidate,
            out UnitTrajectoryStep resolvedStep,
            out bool plannedAny,
            out UnitSpatialCandidateVerdict finalVerdict)
        {
            resolvedStep = UnitTrajectoryStep.Invalid();
            plannedAny = false;
            finalVerdict = UnitSpatialCandidateVerdict.CandidateUnsafe;
            double reducedDistance = maximumTravelDistanceWorld;
            for (int attempt = 0; attempt < MaximumDistanceReductionAttempts; attempt++)
            {
                reducedDistance *= ReductionFactor;
                if (reducedDistance <= UnitMovementEvaluationAdapter.PositionTolerance)
                    break;
                if (!TryPlan(
                        currentPosition, currentFacing, currentWaypoint,
                        hasNextWaypoint, nextWaypoint, reducedDistance,
                        maximumTurnDegrees, cornerLookAheadDistanceWorld,
                        out UnitTrajectoryStep candidate))
                    continue;

                plannedAny = true;
                finalVerdict = evaluateCandidate(candidate);
                if (finalVerdict == UnitSpatialCandidateVerdict.CandidateUnsafe)
                    continue;
                if (finalVerdict != UnitSpatialCandidateVerdict.Accepted)
                    return UnitTrajectoryCorridorResolution.Invalid;

                resolvedStep = candidate;
                return hasNextWaypoint
                    && cornerLookAheadDistanceWorld
                        > UnitMovementEvaluationAdapter.PositionTolerance
                    ? UnitTrajectoryCorridorResolution.ReducedSmooth
                    : UnitTrajectoryCorridorResolution.ReducedDirect;
            }
            return UnitTrajectoryCorridorResolution.Invalid;
        }

        private static UnitTrajectoryCorridorResolution TryReduced(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            Func<UnitTrajectoryStep, bool> isStepInsideCorridor,
            out UnitTrajectoryStep resolvedStep,
            out bool plannedAny)
        {
            resolvedStep = UnitTrajectoryStep.Invalid();
            plannedAny = false;
            double reducedDistance = maximumTravelDistanceWorld;
            for (int attempt = 0;
                attempt < MaximumDistanceReductionAttempts;
                attempt++)
            {
                reducedDistance *= ReductionFactor;
                if (reducedDistance
                    <= UnitMovementEvaluationAdapter.PositionTolerance)
                {
                    break;
                }

                if (!TryPlan(
                        currentPosition,
                        currentFacing,
                        currentWaypoint,
                        hasNextWaypoint,
                        nextWaypoint,
                        reducedDistance,
                        maximumTurnDegrees,
                        cornerLookAheadDistanceWorld,
                        out UnitTrajectoryStep candidate))
                {
                    continue;
                }

                plannedAny = true;
                if (!isStepInsideCorridor(candidate))
                    continue;

                resolvedStep = candidate;
                return hasNextWaypoint
                    && cornerLookAheadDistanceWorld
                        > UnitMovementEvaluationAdapter.PositionTolerance
                    ? UnitTrajectoryCorridorResolution.ReducedSmooth
                    : UnitTrajectoryCorridorResolution.ReducedDirect;
            }

            return UnitTrajectoryCorridorResolution.Invalid;
        }

        private static bool TryPlan(
            WorldPointXZ currentPosition,
            ActionDirectionXZ currentFacing,
            WorldPointXZ currentWaypoint,
            bool hasNextWaypoint,
            WorldPointXZ nextWaypoint,
            double maximumTravelDistanceWorld,
            double maximumTurnDegrees,
            double cornerLookAheadDistanceWorld,
            out UnitTrajectoryStep step)
            => UnitServerTrajectoryPlanner.TryPlan(
                currentPosition,
                currentFacing,
                currentWaypoint,
                hasNextWaypoint,
                nextWaypoint,
                maximumTravelDistanceWorld,
                maximumTurnDegrees,
                cornerLookAheadDistanceWorld,
                out step)
                && step.IsValid;
    }

    /// <summary>
    /// 공간 전이 계획 결과다. 경로 checkpoint 진행과 실제 Root 타일 전이는 별도 계약이다.
    /// </summary>
    public enum UnitSpatialTransitionPlanStatus
    {
        Ready = 0,
        NoTransition = 1,
        TerminalContact = 2,
        InvalidInput = 3,
        NonAdjacentSample = 4,
        OutsideLogicalPath = 5,
        InsufficientCapacity = 6
    }

    public enum UnitSpatialPreflightStatus
    {
        Success = 0,
        InvalidUnitOrDependency = 1,
        InvalidChain = 2,
        MissingTile = 3,
        NonWalkable = 4
    }

    /// <summary>
    /// 공간 전이의 Application 사전검증 결과다. MissingTile/NonWalkable은 새 A* 경로로
    /// 회복할 수 있고, 유닛·의존성·인접 chain 위반은 현재 command를 계속할 수 없는 fatal이다.
    /// </summary>
    public readonly struct UnitSpatialPreflightResult
    {
        public UnitSpatialPreflightStatus Status { get; }
        public HexCoord OffendingTile { get; }
        public int OffendingTransitionIndex { get; }
        public bool IsSuccess => Status == UnitSpatialPreflightStatus.Success;
        public bool IsRecoverable => Status == UnitSpatialPreflightStatus.MissingTile
            || Status == UnitSpatialPreflightStatus.NonWalkable;
        public bool IsFatal => !IsSuccess && !IsRecoverable;

        public UnitSpatialPreflightResult(
            UnitSpatialPreflightStatus status,
            HexCoord offendingTile,
            int offendingTransitionIndex)
        {
            Status = status;
            OffendingTile = offendingTile;
            OffendingTransitionIndex = offendingTransitionIndex;
        }

        public static UnitSpatialPreflightResult Success()
            => new UnitSpatialPreflightResult(
                UnitSpatialPreflightStatus.Success, default, -1);
    }

    public enum UnitSpatialCandidateVerdict
    {
        Accepted = 0,
        CandidateUnsafe = 1,
        RouteInvalidated = 2,
        Fatal = 3
    }

    /// <summary>순수 transition 결과와 Application 결과를 resolver용 의미로 합친다.</summary>
    public static class UnitSpatialCandidatePolicy
    {
        public static UnitSpatialCandidateVerdict Classify(
            UnitSpatialTransitionPlanStatus transitionStatus,
            UnitSpatialPreflightResult preflight)
        {
            if (transitionStatus == UnitSpatialTransitionPlanStatus.Ready
                || transitionStatus == UnitSpatialTransitionPlanStatus.NoTransition
                || transitionStatus == UnitSpatialTransitionPlanStatus.TerminalContact)
            {
                if (preflight.IsSuccess)
                    return UnitSpatialCandidateVerdict.Accepted;
                return preflight.IsRecoverable
                    ? UnitSpatialCandidateVerdict.RouteInvalidated
                    : UnitSpatialCandidateVerdict.Fatal;
            }

            if (transitionStatus == UnitSpatialTransitionPlanStatus.OutsideLogicalPath
                || transitionStatus == UnitSpatialTransitionPlanStatus.NonAdjacentSample)
            {
                return UnitSpatialCandidateVerdict.CandidateUnsafe;
            }

            return UnitSpatialCandidateVerdict.Fatal;
        }
    }

    /// <summary>
    /// v9 공간 진단 계수의 순수 의미 계약이다. 후보 stage는 실제 Root/Domain commit 시도가
    /// 아니며, transition 계획량은 Advanced frame의 commit 직전에만 증가한다.
    /// </summary>
    public static class UnitSpatialDiagnosticAccountingPolicy
    {
        public static int PlannedDeltaAtCandidateStage(int transitionCount)
            => 0;

        public static int PlannedDeltaAtCommitAttempt(int transitionCount)
            => transitionCount > 0 ? transitionCount : 0;

        public static int CommittedDeltaAtCommitResult(
            int transitionCount,
            bool succeeded)
            => succeeded && transitionCount > 0 ? transitionCount : 0;

        public static int CommitFailureDelta(bool succeeded)
            => succeeded ? 0 : 1;

        public static bool ClearsRecoverableHistory(
            int transitionCount,
            bool succeeded)
            => succeeded && transitionCount > 0;

        /// <summary>
        /// 살아 있는 유닛의 이동 코루틴이 recoverable 상태를 cleanup으로 버리는 경우만
        /// 진단 실패다. 사망한 유닛은 navigation lifecycle 자체가 종료되므로 observer의
        /// despawn retire 경로로 정리되며 cleanup 위반으로 중복 집계하지 않는다.
        /// </summary>
        public static bool IsUnexpectedRecoverableCleanup(
            bool recoverablePending,
            bool unitAlive)
            => recoverablePending && unitAlive;
    }

    /// <summary>
    /// Root가 한 프레임에 지나간 타일 표본을 실제 인접 타일 전이로 압축한다.
    /// 경로 checkpoint 소비와 무관한 순수 정책이며, 호출자가 제공한 버퍼만 사용한다.
    ///
    /// [접촉 한 칸 차이 — 2026-12-28]
    ///   유닛이 건물에 붙어 싸울 때 실제 위치(Root)는 건물 칸 안으로 조금 들어가지만,
    ///   그 칸은 걸을 수 없으므로 논리 위치(committedTile)는 바로 앞 칸에 남는다.
    ///   즉 "Root 칸과 논리 칸이 이웃한 한 칸 차이"는 고장이 아니라 정상 접촉의 결과다.
    ///   예전에는 다음 프레임의 첫 표본(건물 칸)이 논리 칸과 다르다는 이유만으로
    ///   InvalidInput(치명 오류)을 돌려줘 유닛이 영원히 멈췄다. 이제 이웃 한 칸 차이는
    ///   "가만히 있기 / 접촉 유지 / 논리 칸 쪽으로 돌아 나오기"만 골라서 허용한다.
    ///   두 칸 이상 벌어진 경우는 진짜 이상이므로 계속 InvalidInput이다.
    /// </summary>
    public static class UnitSpatialTransitionPolicy
    {
        public static UnitSpatialTransitionPlanStatus TryBuild(
            HexCoord committedTile,
            IReadOnlyList<HexCoord> sampledTiles,
            int sampleCount,
            IReadOnlyList<HexCoord> logicalPath,
            bool hasNonWalkableTerminalContact,
            HexCoord nonWalkableTerminalTile,
            HexCoord[] transitionBuffer,
            out int transitionCount)
        {
            transitionCount = 0;
            if (sampledTiles == null
                || sampleCount <= 0
                || sampleCount > sampledTiles.Count
                || transitionBuffer == null)
            {
                return UnitSpatialTransitionPlanStatus.InvalidInput;
            }

            // Root가 이미 서 있는 칸. 보통은 논리 칸과 같고, 건물 접촉 뒤에는 한 칸 다를 수 있다.
            HexCoord rootTile = sampledTiles[0];
            bool rootOffset = rootTile != committedTile;
            if (rootOffset && HexCoord.Distance(committedTile, rootTile) != 1)
                return UnitSpatialTransitionPlanStatus.InvalidInput;

            int logicalPathIndex = -1;
            bool continuingContact = false;
            if (logicalPath != null)
            {
                if (logicalPath.Count == 0)
                    return UnitSpatialTransitionPlanStatus.InvalidInput;

                if (rootOffset)
                {
                    // 한 칸 차이에서 인정하는 경로 모양은 두 가지뿐이다.
                    //   (1) [.., 논리 칸, 건물 칸] : 지금 붙어 있는 건물이 그대로 목적지 → 접촉 유지.
                    //   (2) [건물 칸, 이웃 칸, ..] : 건물 칸에서 걸어 나오는 경로 → index 0부터 진행.
                    int last = logicalPath.Count - 1;
                    continuingContact = hasNonWalkableTerminalContact
                        && last >= 1
                        && logicalPath[last] == rootTile
                        && logicalPath[last - 1] == committedTile;
                    if (continuingContact) logicalPathIndex = last;
                    else if (logicalPath[0] == rootTile) logicalPathIndex = 0;
                }
                else
                {
                    for (int index = 0; index < logicalPath.Count; index++)
                    {
                        if (logicalPath[index] == committedTile)
                        {
                            logicalPathIndex = index;
                            break;
                        }
                    }
                }

                if (logicalPathIndex < 0)
                    return UnitSpatialTransitionPlanStatus.OutsideLogicalPath;
            }

            if (hasNonWalkableTerminalContact
                && (logicalPath == null
                    || logicalPath.Count == 0
                    || logicalPath[logicalPath.Count - 1] != nonWalkableTerminalTile))
            {
                return UnitSpatialTransitionPlanStatus.InvalidInput;
            }

            HexCoord previousDistinctTile = rootTile;
            // 접촉을 유지하는 중이면 이미 마지막 칸에 닿은 상태다(더 나아가는 후보는 거부).
            bool terminalReached = continuingContact;
            // 건물 칸에서 처음 빠져나온 칸은 논리 칸과 비교해야 한다. 아직 못 나왔으면 true.
            bool leavingContact = rootOffset && !continuingContact;
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                HexCoord sampledTile = sampledTiles[sampleIndex];
                if (sampledTile == previousDistinctTile)
                    continue;

                if (terminalReached
                    || HexCoord.Distance(previousDistinctTile, sampledTile) != 1)
                {
                    transitionCount = 0;
                    return UnitSpatialTransitionPlanStatus.NonAdjacentSample;
                }

                if (logicalPath != null)
                {
                    int forwardIndex = logicalPathIndex + 1;
                    if (forwardIndex >= logicalPath.Count
                        || logicalPath[forwardIndex] != sampledTile)
                    {
                        transitionCount = 0;
                        return UnitSpatialTransitionPlanStatus.OutsideLogicalPath;
                    }

                    logicalPathIndex = forwardIndex;
                }

                if (leavingContact)
                {
                    leavingContact = false;
                    if (sampledTile == committedTile)
                    {
                        // 논리 칸으로 돌아왔을 뿐이므로 옮길 논리 위치가 없다.
                        previousDistinctTile = sampledTile;
                        continue;
                    }
                    // 다른 칸으로 나왔다면 논리 위치도 이웃 칸으로만 옮길 수 있다(건너뛰기 금지).
                    if (HexCoord.Distance(committedTile, sampledTile) != 1)
                    {
                        transitionCount = 0;
                        return UnitSpatialTransitionPlanStatus.NonAdjacentSample;
                    }
                }

                previousDistinctTile = sampledTile;
                if (hasNonWalkableTerminalContact
                    && sampledTile == nonWalkableTerminalTile)
                {
                    terminalReached = true;
                    continue;
                }

                if (transitionCount >= transitionBuffer.Length)
                {
                    transitionCount = 0;
                    return UnitSpatialTransitionPlanStatus.InsufficientCapacity;
                }

                transitionBuffer[transitionCount++] = sampledTile;
            }

            if (terminalReached)
                return UnitSpatialTransitionPlanStatus.TerminalContact;

            return transitionCount > 0
                ? UnitSpatialTransitionPlanStatus.Ready
                : UnitSpatialTransitionPlanStatus.NoTransition;
        }
    }

    /// <summary>
    /// A* waypoint의 route 진행만 순서대로 소비하는 순수 checkpoint다.
    /// 도메인 위치, 위치 인덱스, 이동 이벤트 또는 실제 공간 타일을 변경하지 않는다.
    /// 중복·건너뛰기·미도달 호출은 상태를 바꾸지 않는다.
    /// </summary>
    public sealed class UnitPathCheckpointTracker
    {
        public int NextWaypointIndex { get; private set; }

        public UnitPathCheckpointTracker(int firstWaypointIndex = 1)
        {
            Reset(firstWaypointIndex);
        }

        public bool TryConsume(int waypointIndex, bool reachedWaypoint)
        {
            if (!reachedWaypoint || waypointIndex != NextWaypointIndex)
                return false;
            if (NextWaypointIndex == int.MaxValue)
                return false;

            NextWaypointIndex++;
            return true;
        }

        public void Reset(int firstWaypointIndex = 1)
        {
            NextWaypointIndex = firstWaypointIndex > 0
                ? firstWaypointIndex
                : 1;
        }
    }

    /// <summary>
    /// 싱글 Legacy 추격의 XZ 후보와 실제 도착을 같은 경계에서 계산한다.
    /// Root 높이, Domain 위치 및 멀티 Reducer는 호출자가 그대로 보존한다.
    /// </summary>
    public static class UnitSoloPursuitStep
    {
        public static void Plan(double x, double z, double goalX, double goalZ,
            double distanceBudget, out double nextX, out double nextZ)
        {
            double dx = goalX - x, dz = goalZ - z;
            double distance = Math.Sqrt(dx * dx + dz * dz);
            nextX = x;
            nextZ = z;
            if (!Finite(x) || !Finite(z) || !Finite(goalX) || !Finite(goalZ)
                || !Finite(distanceBudget) || distanceBudget <= 0d || !Finite(distance)) return;
            // 남은 거리보다 큰 frame budget도 waypoint를 지나치지 않는다.
            // 도착 frame은 목표 좌표를 그대로 돌려 부동소수점 누적 왕복을 막는다.
            if (distance <= distanceBudget)
            {
                nextX = goalX;
                nextZ = goalZ;
                return;
            }
            nextX = x + dx / distance * distanceBudget;
            nextZ = z + dz / distance * distanceBudget;
        }

        public static bool Reached(double x, double z, double goalX, double goalZ,
            double distanceBudget)
        {
            if (!Finite(x) || !Finite(z) || !Finite(goalX) || !Finite(goalZ)
                || !Finite(distanceBudget) || distanceBudget <= 0d) return false;
            double dx = goalX - x, dz = goalZ - z;
            return dx * dx + dz * dz <= 0.000001d;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        // 태그/한글 메시지/GameLog envelope에 180 byte를 예약한다. 원문을 잘라 정상처럼 내지 않는다.
        public static bool FitsEvidence(string data) => data != null && Encoding.UTF8.GetByteCount(data) <= 600;

        public static bool TryConsume(UnitPathCheckpointTracker checkpoint, int index,
            bool advanced, bool reached, bool acquired, bool direct, bool routeCurrent)
            => advanced && reached && !acquired && !direct && routeCurrent
                && checkpoint.TryConsume(index, reachedWaypoint: true);

        /// <summary>유닛 수명당 상세 상한. 누락은 숨기지 않고 첫 초과를 따로 표시한다.</summary>
        public static bool TakeEvidence(ref int emitted, ref int omitted, out bool firstOmission)
        {
            firstOmission = false;
            if (emitted < 64) { emitted++; return true; }
            if (omitted < int.MaxValue) omitted++;
            firstOmission = omitted == 1;
            return false;
        }
    }

    public enum UnitRepathDecision
    {
        AcceptedNextFrame = 0,
        RejectedInvalidPath = 1,
        RejectedRepeatedPath = 2,
        RejectedCycle = 3,
        RejectedFrameBudget = 4,
        RejectedNoProgressBudget = 5,
        RejectedMissingCurrentPosition = 6
    }

    /// <summary>
    /// 랠리 경유의 정책 결과다. 현재 타일 선택과 후보 소진을 경로 공급 실패와 구별한다.
    /// </summary>
    public enum UnitRallyPathStatus : byte
    {
        ProviderFailure = 0,
        PathFound = 1,
        CurrentTileSelected = 2,
        NoReachableCandidate = 3
    }

    /// <summary>
    /// 랠리 정책의 결과다. 현재 권위 타일이 가장 가까운 후보인 경우와, 주변에 갈 수 있는
    /// 후보가 아예 없는 경우를 경로 실패와 구별한다. 두 경우 모두 랠리 경유를 끝내지만,
    /// ProviderFailure는 실제 경로 공급 실패이므로 정상 도착으로 처리하면 안 된다.
    /// </summary>
    public readonly struct UnitRallyPathResult
    {
        public UnitRallyPathStatus Status { get; }
        public UnitPathRequestResult Request { get; }
        public bool EndsRally => Status == UnitRallyPathStatus.CurrentTileSelected
            || Status == UnitRallyPathStatus.NoReachableCandidate;

        public UnitRallyPathResult(UnitRallyPathStatus status, UnitPathRequestResult request)
        {
            Status = status;
            Request = request;
        }
    }

    /// <summary>
    /// 서버 경로 제공자가 이동 요청을 종료한 원인이다. null 하나로 같은 타일·잘못된 입력·
    /// 실제 도달 불가·provider 실패를 섞지 않도록 production과 진단이 함께 사용한다.
    /// </summary>
    public enum UnitPathRequestStatus : byte
    {
        Success = 0,
        EmptySameTile = 1,
        InvalidStart = 2,
        InvalidGoal = 3,
        Unreachable = 4,
        ProviderFailure = 5
    }

    /// <summary>
    /// 최신 walkability 환경에서 권위 타일과 Simulation Root를 함께 확인한 경로 결과다.
    /// Path는 Success일 때만 2개 이상의 타일을 가지며 첫 항목은 AuthoritativeStart다.
    /// </summary>
    public readonly struct UnitPathRequestResult
    {
        public UnitPathRequestStatus Status { get; }
        public IReadOnlyList<HexCoord> Path { get; }
        public HexCoord AuthoritativeStart { get; }
        public HexCoord RootTile { get; }
        public HexCoord Goal { get; }
        public ulong EnvironmentRevision { get; }

        public bool IsSuccess => Status == UnitPathRequestStatus.Success
            && Path != null && Path.Count >= 2;

        public UnitPathRequestResult(
            UnitPathRequestStatus status,
            IReadOnlyList<HexCoord> path,
            HexCoord authoritativeStart,
            HexCoord rootTile,
            HexCoord goal,
            ulong environmentRevision)
        {
            Status = status;
            Path = path;
            AuthoritativeStart = authoritativeStart;
            RootTile = rootTile;
            Goal = goal;
            EnvironmentRevision = environmentRevision;
        }
    }

    /// <summary>
    /// 일반 path 재평가와, 방금 unsafe로 판정된 spatial candidate의 회복을 구분한다.
    /// 후자는 같은 환경의 동일 active path를 다시 실행해도 같은 후보만 재현하므로
    /// 환경 변경 전까지 Blocked로 보류해야 한다.
    /// </summary>
    public enum UnitRepathEvaluationContext
    {
        General = 0,
        SpatialRecoverable = 1
    }

    /// <summary>
    /// 하나의 최종 목적지에 대한 서버 navigation 목표 상태다.
    /// 코루틴이나 segment가 바뀌어도 같은 목적지의 진행성 이력을 보존하기 위한 순수 계약이다.
    /// </summary>
    public enum UnitNavigationObjectiveState
    {
        Navigating = 0,
        WaitingRepath = 1,
        Blocked = 2,
        Completed = 3,
        Cancelled = 4
    }

    /// <summary>
    /// 경로 길이와 순서가 있는 HexCoord 전체로 만든 결정적 서명이다.
    /// 런타임 객체 identity나 플랫폼별 GetHashCode에 의존하지 않는다.
    /// </summary>
    public readonly struct UnitPathSignature : IEquatable<UnitPathSignature>
    {
        public int WaypointCount { get; }
        public ulong OrderedHash { get; }
        public bool IsValid { get; }

        private UnitPathSignature(int waypointCount, ulong orderedHash)
        {
            WaypointCount = waypointCount;
            OrderedHash = orderedHash;
            IsValid = true;
        }

        public static bool TryCreate(
            IReadOnlyList<HexCoord> path,
            out UnitPathSignature signature)
        {
            signature = default;
            if (path == null || path.Count < 2)
                return false;

            unchecked
            {
                const ulong offset = 14695981039346656037UL;
                const ulong prime = 1099511628211UL;
                ulong hash = offset;
                hash = (hash ^ (uint)path.Count) * prime;

                for (int index = 0; index < path.Count; index++)
                {
                    HexCoord coord = path[index];
                    if (index > 0 && coord == path[index - 1])
                        return false;

                    hash = (hash ^ (uint)coord.Q) * prime;
                    hash = (hash ^ (uint)coord.R) * prime;
                }

                signature = new UnitPathSignature(path.Count, hash);
                return true;
            }
        }

        public bool Equals(UnitPathSignature other)
            => IsValid == other.IsValid
                && WaypointCount == other.WaypointCount
                && OrderedHash == other.OrderedHash;

        public override bool Equals(object obj)
            => obj is UnitPathSignature other && Equals(other);

        public override int GetHashCode()
            => unchecked((WaypointCount * 397) ^ OrderedHash.GetHashCode());

        public static bool operator ==(UnitPathSignature left, UnitPathSignature right)
            => left.Equals(right);

        public static bool operator !=(UnitPathSignature left, UnitPathSignature right)
            => !left.Equals(right);
    }

    /// <summary>
    /// 재탐색이 수렴하지 않아 한 Unity frame 또는 여러 frame을 무한 점유하지 않도록 하는
    /// 순수 진행성 guard다. path를 직접 적용하지 않고 수락/거부만 결정한다.
    /// </summary>
    public sealed class UnitRepathProgressGuard
    {
        public const int MaximumAcceptedWithoutProgress = 8;

        private UnitPathSignature _previousPath;
        private UnitPathSignature _currentPath;
        private long _frameToken = long.MinValue;
        private int _acceptedInFrame;
        private int _acceptedWithoutProgress;

        public UnitPathSignature PreviousPath => _previousPath;
        public UnitPathSignature CurrentPath => _currentPath;
        public int AcceptedInFrame => _acceptedInFrame;
        public int AcceptedWithoutProgress => _acceptedWithoutProgress;

        public UnitRepathProgressGuard(IReadOnlyList<HexCoord> initialPath)
        {
            UnitPathSignature.TryCreate(initialPath, out _currentPath);
        }

        public UnitRepathDecision Evaluate(
            long frameToken,
            IReadOnlyList<HexCoord> candidatePath,
            UnitRepathEvaluationContext context =
                UnitRepathEvaluationContext.General)
        {
            if (frameToken < 0
                || !UnitPathSignature.TryCreate(candidatePath, out UnitPathSignature candidate))
            {
                return UnitRepathDecision.RejectedInvalidPath;
            }

            // 일반 A* 재평가에서는 같은 path도 여러 frame에 걸쳐 유효할 수 있다. 하지만
            // spatial preflight가 방금 이 active path의 candidate를 recoverable unsafe로
            // 판정한 경우, 동일 path를 즉시 다시 실행하는 것은 재평가가 아니라 실패 재생이다.
            // 건물 생성/파괴는 UnitNavigationObjective.NotifyEnvironmentChanged가 별도로
            // guard를 reset하고 blocked loop를 깨우므로 여기서 허용 오차나 예산을 늘리지 않는다.
            if (context == UnitRepathEvaluationContext.SpatialRecoverable
                && _currentPath.IsValid
                && candidate == _currentPath)
            {
                return UnitRepathDecision.RejectedRepeatedPath;
            }

            if (frameToken != _frameToken)
            {
                _frameToken = frameToken;
                _acceptedInFrame = 0;
            }

            if (_acceptedInFrame >= 1)
                return UnitRepathDecision.RejectedFrameBudget;
            if (_acceptedWithoutProgress >= MaximumAcceptedWithoutProgress)
                return UnitRepathDecision.RejectedNoProgressBudget;

            // 같은 logical path가 한 번 반환됐다는 사실만으로 navigation 목표를 종료하지 않는다.
            // corridor planner와 A* pathfinder는 서로 다른 안전 기준을 사용하므로, 최신 pose에서도
            // 같은 최선 경로가 다시 나오는 정상적인 재평가가 가능하다. A→B→A 역시 즉시 terminal이
            // 아니라 bounded no-progress 관측으로 누적하고 여러 frame의 상한에서만 차단한다.
            if (!_currentPath.IsValid || candidate != _currentPath)
            {
                _previousPath = _currentPath;
                _currentPath = candidate;
            }
            _acceptedInFrame++;
            _acceptedWithoutProgress++;
            return UnitRepathDecision.AcceptedNextFrame;
        }

        public bool ObserveProgress(IReadOnlyList<HexCoord> committedPath)
        {
            if (!UnitPathSignature.TryCreate(
                    committedPath, out UnitPathSignature signature))
            {
                return false;
            }

            _currentPath = signature;
            _previousPath = default;
            _acceptedWithoutProgress = 0;
            return true;
        }

        /// <summary>
        /// 건물 생성·파괴처럼 walkability가 바뀌면 과거 path 반복은 더 이상 같은 환경의
        /// 무진전 증거가 아니다. 현재 signature는 보존하고 반복/예산 이력만 초기화한다.
        /// </summary>
        public void ResetForEnvironmentChange()
        {
            _previousPath = default;
            _frameToken = long.MinValue;
            _acceptedInFrame = 0;
            _acceptedWithoutProgress = 0;
        }
    }

    /// <summary>
    /// 최종 목적지 하나의 진행 상태와 재탐색 guard를 함께 보유한다.
    /// Presentation 코루틴은 이 객체를 소유할 수 있지만 판단 자체는 Unity/NGO와 무관하다.
    /// </summary>
    public sealed class UnitNavigationObjective
    {
        private HexCoord _destination;
        private ulong _environmentRevision;
        private readonly UnitRepathProgressGuard _repathGuard;
        private UnitNavigationObjectiveState _state;

        public HexCoord Destination => _destination;
        public ulong EnvironmentRevision => _environmentRevision;
        public UnitRepathProgressGuard RepathGuard => _repathGuard;
        public UnitNavigationObjectiveState State => _state;
        public bool IsActive => _state == UnitNavigationObjectiveState.Navigating
            || _state == UnitNavigationObjectiveState.WaitingRepath
            || _state == UnitNavigationObjectiveState.Blocked;

        public UnitNavigationObjective(
            HexCoord destination,
            IReadOnlyList<HexCoord> initialPath,
            ulong environmentRevision)
        {
            _destination = destination;
            _environmentRevision = environmentRevision;
            _repathGuard = new UnitRepathProgressGuard(initialPath);
            _state = UnitNavigationObjectiveState.Navigating;
        }

        public bool Matches(HexCoord destination)
            => destination == _destination;

        /// <summary>
        /// 랠리의 실제 도착 칸만 바뀔 때 기존 명령과 무진전 guard를 유지한다.
        /// 호출자는 새 경로를 수용한 경계에서만 사용해야 하며, 질의만으로 호출하지 않는다.
        /// 환경 변화에 따른 예산 갱신은 기존 NotifyEnvironmentChanged가 담당한다.
        /// </summary>
        public void RetargetRallyEndpoint(HexCoord destination)
        {
            if (IsActive)
                _destination = destination;
        }

        /// <summary>
        /// 같은 환경에서 같은 목적지로 들어온 외부 MoveTo는 새 command가 아니다.
        /// 완료·취소됐거나 목적지가 달라야 새 objective를 만들 수 있다.
        /// </summary>
        public bool SuppressesDuplicateCommand(
            HexCoord destination,
            ulong environmentRevision)
            => IsActive
                && Matches(destination)
                && environmentRevision <= _environmentRevision;

        /// <summary>
        /// 같은 환경의 중복 명령은 command로 승격하지 않되, Navigating/WaitingRepath에서는
        /// 현재 코루틴이 안전한 경계에서 pending path를 소비할 수 있다. Blocked는 오직
        /// 더 최신 environment revision만 깨워야 하므로 stale path 예약을 금지한다.
        /// </summary>
        public bool CanQueueSuppressedPath(
            HexCoord destination,
            ulong environmentRevision)
            => SuppressesDuplicateCommand(destination, environmentRevision)
                && _state != UnitNavigationObjectiveState.Blocked;

        public void MarkWaitingRepath()
        {
            if (IsActive)
                _state = UnitNavigationObjectiveState.WaitingRepath;
        }

        public void MarkNavigating()
        {
            if (IsActive)
                _state = UnitNavigationObjectiveState.Navigating;
        }

        public void MarkBlocked()
        {
            if (IsActive)
                _state = UnitNavigationObjectiveState.Blocked;
        }

        public bool ObserveProgress(IReadOnlyList<HexCoord> committedPath)
        {
            if (!IsActive || !_repathGuard.ObserveProgress(committedPath))
                return false;

            _state = UnitNavigationObjectiveState.Navigating;
            return true;
        }

        public bool NotifyEnvironmentChanged(ulong environmentRevision)
        {
            if (!IsActive || environmentRevision <= _environmentRevision)
                return false;

            _environmentRevision = environmentRevision;
            _repathGuard.ResetForEnvironmentChange();
            _state = UnitNavigationObjectiveState.WaitingRepath;
            return true;
        }

        public void Complete()
        {
            if (IsActive)
                _state = UnitNavigationObjectiveState.Completed;
        }

        public void Cancel()
        {
            if (IsActive)
                _state = UnitNavigationObjectiveState.Cancelled;
        }
    }

    /// <summary>
    /// 전투 후 복귀 중 대상을 다시 발견했을 때 호출자가 수행할 다음 행동이다.
    /// Unity 코루틴이나 Transform을 직접 알지 않는 순수 값이므로, 실제 화면 구현이
    /// 바뀌더라도 "추격 재진입 뒤 새 복귀 계산"이라는 상태 전이 계약을 검증할 수 있다.
    /// </summary>
    public enum UnitPostCombatReentryAction : byte
    {
        Invalid = 0,
        RecalculateRecovery = 1,
        EnterPursuit = 2,
        DeferRecoveryUntilNextFrame = 3,
        RepathBeforeRecovery = 4,
        Stop = 5
    }

    /// <summary>전투 후 복귀와 재추격 사이의 공개 상태 전이 결과다.</summary>
    public readonly struct UnitPostCombatReentryResult
    {
        public UnitPostCombatReentryAction Action { get; }
        public ulong RecoveryGeneration { get; }
        public bool AllowsObjectiveCompletion { get; }

        public UnitPostCombatReentryResult(
            UnitPostCombatReentryAction action,
            ulong recoveryGeneration,
            bool allowsObjectiveCompletion)
        {
            Action = action;
            RecoveryGeneration = recoveryGeneration;
            AllowsObjectiveCompletion = allowsObjectiveCompletion;
        }
    }

    /// <summary>
    /// PostCombatResume의 복귀→재추격→새 복귀 수명을 관리하는 순수 상태기계다.
    /// 재추격이 끝난 같은 frame에는 새 복귀 계산을 허용하지 않으므로, 대상이 바로
    /// 사라지는 상황에서도 재귀 호출이나 한 frame 무한 반복이 생기지 않는다.
    /// </summary>
    public sealed class UnitPostCombatReentryFlow
    {
        private enum FlowPhase : byte
        {
            Idle = 0,
            Recovering = 1,
            Pursuing = 2,
            AwaitingNextFrame = 3,
            Completed = 4,
            RepathRequired = 5,
            Stopped = 6
        }

        private FlowPhase _phase;
        private ulong _recoveryGeneration;
        private long _pursuitCompletedFrame = long.MinValue;

        public UnitPostCombatReentryResult BeginRecovery(long frameToken)
        {
            if (frameToken < 0)
                return Invalid();

            if (_phase == FlowPhase.AwaitingNextFrame)
            {
                if (frameToken <= _pursuitCompletedFrame)
                {
                    return new UnitPostCombatReentryResult(
                        UnitPostCombatReentryAction.DeferRecoveryUntilNextFrame,
                        _recoveryGeneration,
                        false);
                }
            }
            else if (_phase != FlowPhase.Idle)
            {
                return Invalid();
            }

            if (_recoveryGeneration == ulong.MaxValue)
                return Invalid();

            _recoveryGeneration++;
            _phase = FlowPhase.Recovering;
            return new UnitPostCombatReentryResult(
                UnitPostCombatReentryAction.RecalculateRecovery,
                _recoveryGeneration,
                false);
        }

        public UnitPostCombatReentryResult ObserveTargetAcquired(long frameToken)
        {
            if (frameToken < 0 || _phase != FlowPhase.Recovering)
                return Invalid();

            _phase = FlowPhase.Pursuing;
            return new UnitPostCombatReentryResult(
                UnitPostCombatReentryAction.EnterPursuit,
                _recoveryGeneration,
                false);
        }

        public UnitPostCombatReentryResult ObservePursuitCompleted(
            long frameToken,
            bool unitAlive,
            bool isHealer,
            bool combatPursuitRequiresRepath)
        {
            if (frameToken < 0 || _phase != FlowPhase.Pursuing)
                return Invalid();

            if (!unitAlive)
            {
                _phase = FlowPhase.Stopped;
                return new UnitPostCombatReentryResult(
                    UnitPostCombatReentryAction.Stop,
                    _recoveryGeneration,
                    false);
            }

            // 이 플래그는 적을 직선 추격하는 일반 공격 경로에서만 발생한다.
            // 힐러의 역할별 루프에는 적용하지 않아 서로 다른 이동 계약을 섞지 않는다.
            if (!isHealer && combatPursuitRequiresRepath)
            {
                _phase = FlowPhase.RepathRequired;
                return new UnitPostCombatReentryResult(
                    UnitPostCombatReentryAction.RepathBeforeRecovery,
                    _recoveryGeneration,
                    false);
            }

            _pursuitCompletedFrame = frameToken;
            _phase = FlowPhase.AwaitingNextFrame;
            return new UnitPostCombatReentryResult(
                UnitPostCombatReentryAction.DeferRecoveryUntilNextFrame,
                _recoveryGeneration,
                false);
        }

        /// <summary>
        /// 현재 복귀 계산이 실제로 끝났을 때만 objective 완료를 허용한다.
        /// 재추격 중이거나 다음 frame을 기다리는 상태에서는 false다.
        /// </summary>
        public bool TryCompleteRecovery()
        {
            if (_phase != FlowPhase.Recovering)
                return false;

            _phase = FlowPhase.Completed;
            return true;
        }

        private UnitPostCombatReentryResult Invalid()
            => new UnitPostCombatReentryResult(
                UnitPostCombatReentryAction.Invalid,
                _recoveryGeneration,
                false);
    }

    /// <summary>
    /// 전투 위치에서 기존 이동 경로로 돌아갈 때의 한 단계 결과다. 첫 경로 실패와
    /// 모든 결정적 후보의 반복 소진을 구분하여 Presentation 코루틴이 단 한 번의
    /// <c>Unreachable</c>을 영구 정지로 바꾸지 않게 한다.
    /// </summary>
    public enum UnitPostCombatRecoveryStatus : byte
    {
        Waiting = 0,
        DeferredSameFrame = 1,
        Recovered = 2,
        ConfirmedBlocked = 3,
        Invalid = 4
    }

    /// <summary>경로 복귀 probe의 typed 결과다. 성공 경로는 아직 commit되지 않은 staged 값이다.</summary>
    public readonly struct UnitPostCombatRecoveryResult
    {
        public UnitPostCombatRecoveryStatus Status { get; }
        public IReadOnlyList<HexCoord> Path { get; }
        public HexCoord Candidate { get; }
        public int CompletedSweeps { get; }

        public UnitPostCombatRecoveryResult(
            UnitPostCombatRecoveryStatus status,
            IReadOnlyList<HexCoord> path,
            HexCoord candidate,
            int completedSweeps)
        {
            Status = status;
            Path = path;
            Candidate = candidate;
            CompletedSweeps = completedSweeps;
        }
    }

    /// <summary>
    /// 전투 후 복귀 후보를 기존 route의 앞쪽 중심부터 최종 목표까지 결정적인 순서로
    /// 한 frame에 하나씩 평가하는 순수 상태기계다. 이 객체는 pathfinder를 소유하거나
    /// Root를 쓰지 않는다. 호출자가 넘긴 질의 결과를 staged 경로로 돌려줄 뿐이므로
    /// 기존 서버 단일 이동 writer와 corridor preflight를 우회할 수 없다.
    /// </summary>
    public sealed class UnitPostCombatRecoveryPlanner
    {
        private const int RequiredCompleteSweeps = 2;

        private HexCoord _goal;
        private HexCoord _root;
        private ulong _environmentRevision;
        private UnitPathSignature _routeSignature;
        private int _nextCandidateOrdinal;
        private int _completedSweeps;
        private long _lastProbeFrame = long.MinValue;
        private bool _hasContext;
        private bool _hasStagedCandidate;
        private int _stagedCandidateCount;

        public UnitPostCombatRecoveryResult Evaluate(
            long frameToken,
            ulong environmentRevision,
            HexCoord authoritativeRoot,
            IReadOnlyList<HexCoord> activeRoute,
            int nextWaypointIndex,
            HexCoord finalGoal,
            Func<HexCoord, IReadOnlyList<HexCoord>> requestPath)
        {
            if (frameToken < 0
                || activeRoute == null
                || activeRoute.Count < 2
                || nextWaypointIndex < 1
                || nextWaypointIndex >= activeRoute.Count
                || requestPath == null
                || !UnitPathSignature.TryCreate(activeRoute, out UnitPathSignature routeSignature))
            {
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.Invalid,
                    null,
                    default,
                    _completedSweeps);
            }

            bool contextChanged = !_hasContext
                || finalGoal != _goal
                || environmentRevision != _environmentRevision
                || authoritativeRoot != _root
                || routeSignature != _routeSignature;
            if (contextChanged)
            {
                _goal = finalGoal;
                _root = authoritativeRoot;
                _environmentRevision = environmentRevision;
                _routeSignature = routeSignature;
                _nextCandidateOrdinal = 0;
                _completedSweeps = 0;
                _lastProbeFrame = long.MinValue;
                _hasContext = true;
                _hasStagedCandidate = false;
                _stagedCandidateCount = 0;
            }

            if (frameToken == _lastProbeFrame)
            {
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.DeferredSameFrame,
                    null,
                    default,
                    _completedSweeps);
            }
            _lastProbeFrame = frameToken;

            // 성공한 A* prefix도 실제 corridor/route 조합 검증 전에는 확정이 아니다.
            // 호출자는 AcceptStagedPath 또는 RejectStagedPath로 결과를 반드시 닫아야 한다.
            if (_hasStagedCandidate)
            {
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.Invalid,
                    null,
                    default,
                    _completedSweeps);
            }

            int candidateCount = activeRoute.Count - nextWaypointIndex;
            if (candidateCount <= 0)
            {
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.Invalid,
                    null,
                    default,
                    _completedSweeps);
            }

            // activeRoute의 nextWaypoint부터 마지막까지가 이미 finalGoal을 포함한다.
            // 동일 목표를 별도 후보로 다시 추가하지 않아 한 sweep 안에서 중복 A* 질의를
            // 만들지 않는다. route가 다른 목표로 끝나는 비정상 입력은 fail-closed한다.
            if (activeRoute[activeRoute.Count - 1] != finalGoal)
            {
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.Invalid,
                    null,
                    default,
                    _completedSweeps);
            }

            int routeIndex = nextWaypointIndex + _nextCandidateOrdinal;
            HexCoord candidate = activeRoute[routeIndex];
            IReadOnlyList<HexCoord> recoveredPath = requestPath(candidate);
            if (recoveredPath != null
                && recoveredPath.Count >= 2
                && recoveredPath[recoveredPath.Count - 1] == candidate)
            {
                _hasStagedCandidate = true;
                _stagedCandidateCount = candidateCount;
                return new UnitPostCombatRecoveryResult(
                    UnitPostCombatRecoveryStatus.Recovered,
                    recoveredPath,
                    candidate,
                    0);
            }

            _nextCandidateOrdinal++;
            if (_nextCandidateOrdinal >= candidateCount)
            {
                _nextCandidateOrdinal = 0;
                _completedSweeps++;
            }

            UnitPostCombatRecoveryStatus status = _completedSweeps
                    >= RequiredCompleteSweeps
                ? UnitPostCombatRecoveryStatus.ConfirmedBlocked
                : UnitPostCombatRecoveryStatus.Waiting;
            return new UnitPostCombatRecoveryResult(
                status,
                null,
                candidate,
                _completedSweeps);
        }

        /// <summary>기존 corridor 검증과 writer가 staged 경로를 수락한 뒤 호출한다.</summary>
        public void AcceptStagedPath()
        {
            if (!_hasStagedCandidate)
                return;
            _hasStagedCandidate = false;
            _stagedCandidateCount = 0;
            _nextCandidateOrdinal = 0;
            _completedSweeps = 0;
        }

        /// <summary>
        /// A* prefix는 있었지만 조합 route가 동일/unsafe였을 때 다음 후보로 진행한다.
        /// staged 성공을 공간 진전으로 오인해 소진 이력을 초기화하지 않는다.
        /// </summary>
        public void RejectStagedPath()
        {
            if (!_hasStagedCandidate)
                return;
            _hasStagedCandidate = false;
            int candidateCount = _stagedCandidateCount;
            _stagedCandidateCount = 0;
            _nextCandidateOrdinal++;
            if (candidateCount > 0 && _nextCandidateOrdinal >= candidateCount)
            {
                _nextCandidateOrdinal = 0;
                _completedSweeps++;
            }
        }

        public void Reset()
        {
            _goal = default;
            _root = default;
            _environmentRevision = 0UL;
            _routeSignature = default;
            _nextCandidateOrdinal = 0;
            _completedSweeps = 0;
            _lastProbeFrame = long.MinValue;
            _hasContext = false;
            _hasStagedCandidate = false;
            _stagedCandidateCount = 0;
        }
    }

    /// <summary>Android terminal evidence용 순수 lossless chunk/preflight 계약.</summary>
    public static class UnitMovementManifestChunker
    {
        public static bool TryBuild(
            IReadOnlyList<string> entries,
            int payloadUtf8Limit,
            int maximumChunks,
            int reservedTerminalLines,
            int nonManifestTerminalLines,
            out IReadOnlyList<string> chunks)
        {
            chunks = Array.Empty<string>();
            if (entries == null || payloadUtf8Limit <= 0 || maximumChunks < 0
                || reservedTerminalLines <= 0 || nonManifestTerminalLines < 1)
                return false;

            var result = new List<string>();
            var current = new StringBuilder();
            for (int index = 0; index < entries.Count; index++)
            {
                string entry = entries[index];
                if (string.IsNullOrEmpty(entry)
                    || Encoding.UTF8.GetByteCount(entry) > payloadUtf8Limit)
                    return false;

                string candidate = current.Length == 0
                    ? entry
                    : current.ToString() + ";" + entry;
                if (Encoding.UTF8.GetByteCount(candidate) > payloadUtf8Limit)
                {
                    result.Add(current.ToString());
                    current.Clear();
                    current.Append(entry);
                }
                else
                {
                    if (current.Length > 0) current.Append(';');
                    current.Append(entry);
                }
            }
            if (current.Length > 0) result.Add(current.ToString());

            if (result.Count > maximumChunks
                || result.Count + nonManifestTerminalLines > reservedTerminalLines)
                return false;

            chunks = result;
            return true;
        }
    }

    /// <summary>
    /// 서버 이동·SimulationFacing을 결정하는 production-grade 순수 reducer다.
    /// B2에서는 Shadow observer가 읽기 전용으로 사용하고, B3에서는 단일 권위 writer가
    /// 같은 결정을 소비한다. Unity, NGO, Transform과 무관하며 writer를 직접 호출하지 않는다.
    /// </summary>
    public sealed class UnitMovementReducer
    {
        public const int ContractSchemaRevision = 1;
        public const string ContractSchemaVersion = "b2-movement-reducer-v1";

        private ulong _revision;
        private ulong _commandRevision;
        private ulong _segmentRevision;
        private UnitMovementIntentReason _intentReason;
        private UnitMovementPhase _phase;
        private bool _hasIntent;
        private ActionDirectionXZ _simulationFacing;
        private ActionDirectionXZ _desiredMoveDirection;
        private bool _hasYawError;
        private double _yawErrorDegrees;
        private bool _targetAcquirePriority;
        private double _lastObservedServerTime;
        private bool _hasAcceptedObservation;

        public UnitMovementSnapshot Snapshot => new UnitMovementSnapshot(
            _revision,
            _commandRevision,
            _segmentRevision,
            _intentReason,
            _phase,
            _hasIntent,
            _simulationFacing,
            _desiredMoveDirection,
            _hasYawError,
            _yawErrorDegrees,
            _targetAcquirePriority,
            _lastObservedServerTime,
            _hasAcceptedObservation);

        public UnitMovementReducer()
            : this(1UL)
        {
        }

        private UnitMovementReducer(ulong initialRevision)
        {
            _revision = initialRevision;
            _phase = UnitMovementPhase.NoIntent;
        }

        /// <summary>revision 고갈 경계를 Unity 없이 검증하기 위한 생성 진입점이다.</summary>
        public static UnitMovementReducer CreateForValidation(ulong initialRevision)
            => new UnitMovementReducer(initialRevision);

        /// <summary>
        /// 같은 서버 pose 입력을 신규 이동 규칙으로 판정한다.
        /// targetAcquirePriority는 이동 의도보다 우선하며, 이 경우 유효한 의도가 있어도
        /// NoIntent와 이동 금지를 반환한다.
        /// </summary>
        public UnitMovementReducerStatus Evaluate(
            ulong expectedRevision,
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason intentReason,
            bool hasIntent,
            ActionDirectionXZ simulationFacing,
            ActionDirectionXZ desiredMoveDirection,
            bool targetAcquirePriority,
            double observedServerTime,
            out UnitMovementDecision decision)
        {
            UnitMovementReducerStatus status = Prepare(
                expectedRevision,
                commandRevision,
                segmentRevision,
                intentReason,
                hasIntent,
                simulationFacing,
                desiredMoveDirection,
                targetAcquirePriority,
                observedServerTime,
                out UnitMovementPreparedTransition transition);
            decision = transition.Decision;
            if (transition.IsPrepared)
                TryCommitPrepared(transition);
            return status;
        }

        public UnitMovementReducerStatus Prepare(
            ulong expectedRevision,
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason intentReason,
            bool hasIntent,
            ActionDirectionXZ simulationFacing,
            ActionDirectionXZ desiredMoveDirection,
            bool targetAcquirePriority,
            double observedServerTime,
            out UnitMovementPreparedTransition transition)
        {
            transition = default;

            if (expectedRevision != _revision)
                return RejectPrepared(UnitMovementReducerStatus.StaleRevision, out transition);
            if (_revision == ulong.MaxValue)
                return RejectPrepared(UnitMovementReducerStatus.Exhausted, out transition);
            if (!IsFiniteNonNegative(observedServerTime))
                return RejectPrepared(UnitMovementReducerStatus.InvalidTime, out transition);
            if (commandRevision == 0UL || segmentRevision == 0UL)
                return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);
            if (!Enum.IsDefined(typeof(UnitMovementIntentReason), intentReason))
                return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);

            UnitMovementReducerStatus scopeStatus =
                ValidateScope(commandRevision, segmentRevision);
            if (scopeStatus != UnitMovementReducerStatus.Accepted)
                return RejectPrepared(scopeStatus, out transition);

            if (!simulationFacing.IsValid)
                return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);
            if (hasIntent)
            {
                if (intentReason == UnitMovementIntentReason.None
                    || !desiredMoveDirection.IsValid)
                    return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);
            }
            else if (intentReason != UnitMovementIntentReason.None
                || desiredMoveDirection.IsValid)
            {
                return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);
            }

            if (_hasAcceptedObservation)
            {
                if (observedServerTime < _lastObservedServerTime)
                    return RejectPrepared(UnitMovementReducerStatus.InvalidTime, out transition);

                if (observedServerTime == _lastObservedServerTime)
                {
                    if (IsExactDuplicate(
                        commandRevision,
                        segmentRevision,
                        intentReason,
                        hasIntent,
                        simulationFacing,
                        desiredMoveDirection,
                        targetAcquirePriority))
                    {
                        UnitMovementDecision duplicateDecision = CreateCurrentDecision();
                        transition = new UnitMovementPreparedTransition(
                            _revision,
                            UnitMovementReducerStatus.Duplicate,
                            Snapshot,
                            duplicateDecision);
                        return UnitMovementReducerStatus.Duplicate;
                    }
                }
            }

            bool scopeChanged = !_hasAcceptedObservation
                || commandRevision != _commandRevision
                || segmentRevision != _segmentRevision;
            bool wasMovingInSameSegment =
                !scopeChanged && _phase == UnitMovementPhase.Move;

            UnitMovementDecision acceptedDecision;
            if (targetAcquirePriority || !hasIntent)
            {
                acceptedDecision =
                    UnitMovementDecision.CreateNoIntent(targetAcquirePriority);
            }
            else
            {
                double yawError = UnitActionPoseSample.GetYawDegrees(
                    simulationFacing, desiredMoveDirection);
                if (!IsFiniteNonNegative(yawError))
                    return RejectPrepared(UnitMovementReducerStatus.InvalidInput, out transition);

                bool allowsMovement = UnitActionAngleHysteresis.AllowsMovement(
                    yawError, wasMovingInSameSegment);
                acceptedDecision = UnitMovementDecision.CreateMovement(
                    allowsMovement
                        ? UnitMovementPhase.Move
                        : UnitMovementPhase.AlignToMove,
                    yawError,
                    false);
            }

            var preparedSnapshot = new UnitMovementSnapshot(
                _revision + 1UL,
                commandRevision,
                segmentRevision,
                intentReason,
                acceptedDecision.Phase,
                hasIntent,
                simulationFacing,
                desiredMoveDirection,
                acceptedDecision.HasYawError,
                acceptedDecision.YawErrorDegrees,
                targetAcquirePriority,
                observedServerTime,
                true);
            transition = new UnitMovementPreparedTransition(
                _revision,
                UnitMovementReducerStatus.Accepted,
                preparedSnapshot,
                acceptedDecision);
            return UnitMovementReducerStatus.Accepted;
        }

        public bool CanCommitPrepared(UnitMovementPreparedTransition transition)
        {
            if (!transition.IsPrepared || transition.SourceRevision != _revision)
                return false;
            if (transition.Status == UnitMovementReducerStatus.Duplicate)
                return transition.PreparedSnapshot.Revision == _revision;
            return _revision != ulong.MaxValue
                && transition.PreparedSnapshot.Revision == _revision + 1UL;
        }

        public bool TryCommitPrepared(UnitMovementPreparedTransition transition)
        {
            if (!CanCommitPrepared(transition)) return false;
            if (transition.Status == UnitMovementReducerStatus.Duplicate)
                return true;

            UnitMovementSnapshot snapshot = transition.PreparedSnapshot;
            _revision = snapshot.Revision;
            _commandRevision = snapshot.CommandRevision;
            _segmentRevision = snapshot.SegmentRevision;
            _intentReason = snapshot.IntentReason;
            _phase = snapshot.Phase;
            _hasIntent = snapshot.HasIntent;
            _simulationFacing = snapshot.SimulationFacing;
            _desiredMoveDirection = snapshot.DesiredMoveDirection;
            _hasYawError = snapshot.HasYawError;
            _yawErrorDegrees = snapshot.YawErrorDegrees;
            _targetAcquirePriority = snapshot.IsTargetAcquirePriority;
            _lastObservedServerTime = snapshot.LastObservedServerTime;
            _hasAcceptedObservation = snapshot.HasAcceptedObservation;
            return true;
        }

        private UnitMovementReducerStatus RejectPrepared(
            UnitMovementReducerStatus status,
            out UnitMovementPreparedTransition transition)
        {
            transition = new UnitMovementPreparedTransition(
                _revision,
                status,
                Snapshot,
                UnitMovementDecision.Invalid());
            return status;
        }

        private UnitMovementReducerStatus ValidateScope(
            ulong commandRevision,
            ulong segmentRevision)
        {
            if (!_hasAcceptedObservation)
            {
                return commandRevision == 1UL && segmentRevision == 1UL
                    ? UnitMovementReducerStatus.Accepted
                    : UnitMovementReducerStatus.InvalidInput;
            }

            if (commandRevision < _commandRevision)
                return UnitMovementReducerStatus.StaleCommandRevision;

            if (commandRevision == _commandRevision)
            {
                if (segmentRevision < _segmentRevision)
                    return UnitMovementReducerStatus.StaleSegmentRevision;
                if (segmentRevision == _segmentRevision)
                    return UnitMovementReducerStatus.Accepted;
                if (_segmentRevision == ulong.MaxValue
                    || segmentRevision != _segmentRevision + 1UL)
                    return UnitMovementReducerStatus.InvalidInput;
                return UnitMovementReducerStatus.Accepted;
            }

            if (_commandRevision == ulong.MaxValue
                || commandRevision != _commandRevision + 1UL
                || segmentRevision != 1UL)
                return UnitMovementReducerStatus.InvalidInput;

            return UnitMovementReducerStatus.Accepted;
        }

        private bool IsExactDuplicate(
            ulong commandRevision,
            ulong segmentRevision,
            UnitMovementIntentReason intentReason,
            bool hasIntent,
            ActionDirectionXZ simulationFacing,
            ActionDirectionXZ desiredMoveDirection,
            bool targetAcquirePriority)
        {
            return commandRevision == _commandRevision
                && segmentRevision == _segmentRevision
                && intentReason == _intentReason
                && hasIntent == _hasIntent
                && simulationFacing.Equals(_simulationFacing)
                && desiredMoveDirection.Equals(_desiredMoveDirection)
                && targetAcquirePriority == _targetAcquirePriority;
        }

        private UnitMovementDecision CreateCurrentDecision()
        {
            if (_phase == UnitMovementPhase.NoIntent)
                return UnitMovementDecision.CreateNoIntent(_targetAcquirePriority);
            if (_phase == UnitMovementPhase.Move
                || _phase == UnitMovementPhase.AlignToMove)
            {
                return UnitMovementDecision.CreateMovement(
                    _phase, _yawErrorDegrees, _targetAcquirePriority);
            }

            return UnitMovementDecision.Invalid();
        }

        private static bool IsFiniteNonNegative(double value)
            => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0d;
    }
}
