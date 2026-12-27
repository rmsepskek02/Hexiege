#if UNITY_ANDROID && !UNITY_EDITOR && !DEVELOPMENT_BUILD && HEXIEGE_DETECT_RANGE_COMPARISON
#define HOST_BATTLE_CAPTURE
#endif
// ============================================================================
// NetworkCombatController.cs
// 네트워크 모드에서 유닛 전투 처리를 서버 권위로 수행하고 사망을 모든 클라이언트에 동기화.
//
// 역할:
//   - 서버 Update에서 매 프레임 UnitCombatUseCase를 통해 전투 Tick 수행
//     (싱글플레이에서는 UnitView.MoveAlongPath의 코루틴이 TryAttack을 직접 호출)
//     (멀티플레이에서는 UnitCombatUseCase.TryAttack이 클라이언트에서 return false이므로
//      이 컨트롤러가 서버 Update에서 모든 살아있는 유닛에 대해 TryAttack을 호출)
//   - OnUnitDied / OnBuildingDied 이벤트 구독 → EntityDiedClientRpc로 사망 전파
//   - 클라이언트에서 도메인 데이터 정리 + GameEvents.OnUnitDied / OnBuildingDied 재발행
//     → GameEndUseCase가 Castle 파괴 감지 → GameEndUI 반응
//
// 전투 Tick 주기:
//   UnitView.MoveAlongPath에서는 Lerp 이동 중 매 프레임 TryAttack을 호출.
//   멀티플레이에서는 클라이언트가 TryAttack을 호출해도 즉시 return false됨.
//   대신 이 컨트롤러가 서버에서 _attackInterval마다 모든 유닛을 일괄 처리.
//
// 배치:
//   씬에 빈 GameObject "NetworkCombatController" 생성.
//   NetworkObject 컴포넌트 + 이 스크립트를 부착.
//   NetworkManager의 씬 오브젝트로 자동 스폰.
//
// Infrastructure 레이어 — NetworkBehaviour 사용 허용.
// ============================================================================

using System.Collections;
using Unity.Netcode;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Unity.Profiling;
#endif
using UniRx;
using Hexiege.Core;
using Hexiege.Domain;
using Hexiege.Application;
using Hexiege.Application.Combat.Sequencing;
using Hexiege.Presentation;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 전투 네트워크 컨트롤러.
    /// 서버에서 전투를 처리하고 사망 이벤트를 모든 클라이언트에 전파.
    /// </summary>
    public partial class NetworkCombatController : NetworkBehaviour
    {

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 고정 이름으로 동기 호출 구간만 측정한다. 릴리스에는 계측 참조·필드·호출이 남지 않는다.
        private static readonly ProfilerMarker _tickCombatProfilerMarker = new ProfilerMarker("Hexiege.NetworkCombat.TickCombat");
        private static readonly ProfilerMarker _targetQueriesProfilerMarker = new ProfilerMarker("Hexiege.NetworkCombat.TargetQueries");
        private static readonly ProfilerMarker _projectileTickProfilerMarker = new ProfilerMarker("Hexiege.NetworkCombat.TickProjectiles");
#endif
        // ====================================================================
        // Inspector 설정
        // ====================================================================

        [Header("전투 설정")]
        [Tooltip("전투 처리 간격 (초). 0.05 = 초당 20회 전투 판정. 첫 공격까지의 최대 지연을 줄이기 위해 낮게 설정.")]
        [SerializeField] private float _attackInterval = 0.05f;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary>게임 서비스 참조. UseCase 접근에 사용. Bootstrap에 직접 의존하지 않도록 IGameServices로 추상화.</summary>
        private IGameServices _services;
        private System.IDisposable _attackEffectSubscription;
        // [2026-11-23 연막탄 단계 S-4 — Plan P-8 · 메인 기본안 M-12] 탑 공격 표현 RPC 끝에 evaded(연막 회피 여부) 한 칸을 붙였다.
        //   회피면 스냅샷 Impact가 대상 발밑이 아니라 서버가 고정한 「빗나간 지점」이다(빗나간 지점 칸을 따로 두지 않는다 — Impact 한 칸).
        //   Client는 회피를 다시 판정하지 않고 받은 값을 그대로 화면에 넘긴다(스킬 규칙 25). RPC 모양이 바뀌었으므로 스키마 12 묶음
        //   (S-3이 11 → 12로 올렸고, 같은 12 묶음이라 S-4에서 추가로 올리지 않았다 — UnitAttackShadowProfileResolver 주석.
        //    2026-11-24 정정 — 직전 「아직 커밋 전이라 추가 상향 없음」은 커밋 전 작업 때 문구였다.)
        //   (2026-11-24 연막탄 테스트 PASS 뒤 주석으로 남겨 둔 옛 보내기 · 받기(evaded 칸 없음)를 지웠다 — 실기 멀티에서 Host가 이 함수로
        //    탑 공격 표현을 보내고 Client가 받았다(회피 스냅샷 포함 — AttackEffectIdentity Reason=SmokeEvaded).)
        private void PublishAttackEffect(AttackEffectPresentation s)
        {
            if (!IsServer || !IsSpawned || _combatStopped || !s.IsValid) return;
            AttackEffectClientRpc(s.Match, s.Lifetime, s.Sequence, s.AttackerId, s.TargetId, (byte)s.Visual,
                (int)s.Race, s.Source, s.Impact, s.ImpactTime, s.AppliedDamage, s.ResultHp,
                s.ResultKey.AttackerInstanceId.Value, s.ResultKey.SequenceId.Value, s.ResultKey.HitIndex,
                s.ResultKey.VictimKind, s.ResultKey.VictimId, s.ResultKey.EffectKind, s.ResultKey.ResultOrdinal,
                s.Evaded);
            // [연막탄 S-4] 회피 스냅샷이면 기록 사유에 SmokeEvaded를 남긴다(줄 모양은 그대로 — Reason 칸만 다르다).
            AttackEffectIdentity.Record("Publish", s, s.Evaded ? "SmokeEvaded" : "None",
                NetworkManager != null ? NetworkManager.ServerTime.Time : double.NaN);
        }
        [ClientRpc]
        private void AttackEffectClientRpc(ulong match, ulong lifetime, ulong sequence, int attacker, int target,
            byte visual, int race, Vector3 source, Vector3 impact, double time, int applied, int hp,
            ulong resultInstance, ulong resultSequence, int hit, int victimKind, int victimId, int effectKind, int ordinal,
            bool evaded)
        {
            if (IsServer || _combatStopped) return;
            var s = new AttackEffectPresentation { Match = match, Lifetime = lifetime, Sequence = sequence,
                AttackerId = attacker, TargetId = target, Visual = (AttackEffectVisual)visual,
                Race = (Hexiege.Domain.RaceId)race, Source = source, Impact = impact, ImpactTime = time, AppliedDamage = applied, ResultHp = hp,
                ResultKey = new AttackResultKey(new AttackerInstanceId(resultInstance), new AttackSequenceId(resultSequence), hit, victimKind, victimId, effectKind, ordinal),
                Evaded = evaded };
            if (s.IsValid)
            {
                AttackEffectIdentity.Record("Receive", s, s.Evaded ? "SmokeEvaded" : "None",
                    NetworkManager != null ? NetworkManager.ServerTime.Time : double.NaN);
                try { GameEvents.OnAttackEffectReceived.OnNext(s); }
                catch (System.Exception ex) { AttackEffectIdentity.Record("Fault", s, "ReceiveSubscriber:" + ex.Message); }
            }
            else AttackEffectIdentity.Record("Fault", s, "InvalidWireSnapshot");
        }
        private BloomHealEffectChannel _bloomEffectChannel;
        private void OnBloomEffectChanged(BloomHealEffectPresentation value, Hexiege.Domain.UnitData target)
        {
            if (!IsSpawned || !IsServer || _combatStopped) return;
            var go = _services?.GetUnitFactory()?.GetUnitObject(value.TargetId);
            var recipient = go != null ? go.GetComponent<NetworkUnit>() : null;
            recipient?.PublishBloomEffect(value, target);
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>
        /// Read-only multiplayer pose observer. It exists only in development/editor builds,
        /// reuses this controller's RuntimeLogger session, and is stopped before that session.
        /// </summary>
        private UnitRootPoseConsistencyObserver _rootPoseConsistencyObserver;
#endif

        /// <summary>OnUnitDied 구독 해제용 Disposable. 서버 전용(유닛 사망 → 클라이언트 RPC 전파).</summary>
        private System.IDisposable _unitDiedSubscription;

        /// <summary>OnBuildingDied 구독 해제용 Disposable. 서버 전용(건물 사망 → 클라이언트 RPC 전파).</summary>
        private System.IDisposable _buildingDiedSubscription;

        /// <summary>OnUnitWalkStarted 구독 해제용 Disposable. 서버 전용.</summary>
        private System.IDisposable _walkStartedSubscription;

        /// <summary>OnUnitEnteredCombat 구독 해제용 Disposable. 서버 전용.</summary>
        private System.IDisposable _enteredCombatSubscription;

        /// <summary>OnUnitHealCastStarted 구독 해제용 Disposable. 서버 전용(힐러 힐 애니메이션 동기화).</summary>
        private System.IDisposable _healCastSubscription;
        private System.IDisposable _healCastEndedSubscription;

        /// <summary>[스킬 - 빙결] OnUnitFreezeChanged 구독 해제용 Disposable. 서버 전용(빙결 걷기 정지 동기화).</summary>
        private System.IDisposable _freezeChangedSubscription;

        /// <summary>재경로 대기/막힘 중 걷기 모션 정지 상태 구독.</summary>
        private System.IDisposable _movementHeldChangedSubscription;

        private readonly System.Collections.Generic.HashSet<int> _frozenAnimationUnits =
            new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.HashSet<int> _heldMovementUnits =
            new System.Collections.Generic.HashSet<int>();

        /// <summary>
        /// OnGameEnd 구독 해제용 Disposable. 서버 전용(승패 확정 → 전투 틱 정지).
        /// 위 6개와 같은 관례로 OnNetworkDespawn에서 반드시 해제한다.
        /// </summary>
        private System.IDisposable _gameEndSubscription;

        /// <summary>
        /// 유닛별 현재 전투 타겟 추적. key=유닛Id, value=(타겟Id, 타겟이 유닛인지).
        /// 전투 중이 아닌 유닛은 Dictionary에 없음.
        /// TickCombat에서 이전 프레임 상태와 비교하여 상태 변화 시에만 RPC 전송.
        /// </summary>
        private readonly System.Collections.Generic.Dictionary<int, (int targetId, bool isUnit)> _unitCombatTargets
            = new System.Collections.Generic.Dictionary<int, (int targetId, bool isUnit)>();

        /// <summary>
        /// StartCombatClientRpc를 전송한 유닛 Id 집합.
        /// _unitCombatTargets와 분리하여 관리하는 이유:
        ///   TickCombat(Update)이 코루틴(MoveAlongPath)보다 먼저 실행되면,
        ///   같은 프레임 내에서 TickCombat이 _unitCombatTargets에 먼저 등록하고
        ///   OnUnitEnteredCombatHandler의 ContainsKey 가드가 true를 반환하여
        ///   StartCombatClientRpc가 전송되지 않는 경쟁 조건이 발생한다.
        ///   → RPC 전송 여부는 이 Set으로만 판단한다.
        /// </summary>
        private readonly System.Collections.Generic.HashSet<int> _combatAnimationSent
            = new System.Collections.Generic.HashSet<int>();

        /// <summary>
        /// Attack 표현은 유지하지만 다음 서버 권위 공격 회차의 정렬/커밋을 기다리는 유닛.
        /// 이 상태에서는 클라이언트 Animation Event 타격 연출이 억제되며, 커밋 시 같은
        /// Attack 상태라도 T=0 재시작 RPC를 보낸다.
        /// </summary>
        private readonly System.Collections.Generic.HashSet<int> _attackPresentationRestartPending
            = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.Dictionary<int, ulong> _attackPresentationRevisions
            = new System.Collections.Generic.Dictionary<int, ulong>();
        private readonly System.Collections.Generic.Dictionary<int, double> _attackPresentationEpochServerTimes
            = new System.Collections.Generic.Dictionary<int, double>();
        private readonly System.Collections.Generic.Dictionary<int, UnitAttackPhasePresentation> _committedAttackPhases
            = new System.Collections.Generic.Dictionary<int, UnitAttackPhasePresentation>();

        private sealed class CompletedAttackEntryReceipt
        {
            public int TargetId;
            public bool TargetIsUnit;
            public ulong PresentationRevision;
        }

        private readonly System.Collections.Generic.Dictionary<int, CompletedAttackEntryReceipt>
            _completedAttackEntryReceipts =
                new System.Collections.Generic.Dictionary<int, CompletedAttackEntryReceipt>();

        /// <summary>
        /// Legacy 공격 writer가 실제 공격을 시작하기 전에 사용하는 유닛별 정지 표본이다.
        /// 타겟이 바뀌면 이전 위치 표본을 재사용하지 않으며, 첫 표본 다음 서버 Tick부터만
        /// 정지 상태를 증명할 수 있다. 값은 gameplay pose를 쓰지 않고 읽기만 한다.
        /// </summary>
        private sealed class AttackAlignmentSampleState
        {
            public EntityRef Target;
            public WorldPointXZ PreviousAttackerPosition;
            public bool HasPreviousAttackerPosition;
        }

        private readonly System.Collections.Generic.Dictionary<int, AttackAlignmentSampleState>
            _attackAlignmentSamples
                = new System.Collections.Generic.Dictionary<int, AttackAlignmentSampleState>();

        /// <summary>다음 전투 판정까지 남은 시간.</summary>
        private float _attackTimer = 0f;

        /// <summary>
        /// 직전 Tick에서 인터벌(_attackInterval)을 초과하여 다음 Tick으로 넘긴 이월분(초).
        /// TickCombat에 넘길 실제 경과 시간(realElapsed)을 계산할 때 이 값을 빼서
        /// 이월분이 두 번 세어지는 이중 계산을 막는다. (자세한 이유는 Update() 주석 참조.)
        /// </summary>
        private float _lastCarry = 0f;

        // 숫자 ID를 담는 임시 저장소는 비운 뒤 용량을 남겨 다음 틱에서 다시 쓴다.
        // 중첩 호출은 별도 컬렉션을 사용하여 바깥 틱의 순회와 제거 대상을 덮어쓰지 않는다.
        private readonly System.Collections.Generic.List<int> _combatTickUnitIds = new System.Collections.Generic.List<int>();
        private readonly System.Collections.Generic.HashSet<int> _combatTickActiveIds = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.List<int> _combatTickRemoveIds = new System.Collections.Generic.List<int>();
        private bool _combatTickBuffersInUse;

        /// <summary>
        /// Tracer A 진단 로그에만 사용하는 공격 회차 번호 발급기다.
        /// 피해, RPC, 애니메이션, 타겟 선택에는 관여하지 않으며 현재는 SpearMan만 관측한다.
        /// </summary>
        private readonly AttackSequenceAllocator _shadowAttackSequences = new AttackSequenceAllocator();

        /// <summary>
        /// Tracer C Phase 4의 신규 서버 Shadow 경로. true인 동안 기존 SpearMan A2는 삭제하지 않고
        /// 휴면시켜 한 Legacy 공격에 두 개의 sequence 경로가 동시에 번호를 발급하지 못하게 한다.
        /// 이 값은 경기 중 바뀌지 않는 코드 고정값이며 gameplay writer를 선택하지 않는다.
        /// </summary>
        private static readonly bool AttackShadowCoordinatorEnabled = true;
        private readonly UnitAttackShadowCoordinator _attackShadowCoordinator
            = new UnitAttackShadowCoordinator();
        private readonly NetworkAttackPresentationBundleClassifier
            _attackPresentationBundleClassifier =
                new NetworkAttackPresentationBundleClassifier();

        /// <summary>
        /// Tracer A가 서버 프로세스 안에서 관측한 UnitData 참조를 생성 개체 식별자에 연결한다.
        /// UnitData의 일반 Id가 재사용되더라도 이전 공격 결과와 섞이지 않도록 값은 1부터 단조 증가한다.
        /// 현재는 네트워크 복제 계약이 없는 진단용 seam이며, 후속 Tracer에서는 서버가 스폰 시점에 발급해
        /// snapshot으로 전달하는 정식 AttackerInstanceId로 교체해야 한다. 이 매핑은 전투 판정에 사용하지 않는다.
        /// </summary>
        private readonly System.Collections.Generic.Dictionary<UnitData, AttackerInstanceId> _shadowAttackerInstances
            = new System.Collections.Generic.Dictionary<UnitData, AttackerInstanceId>();

        /// <summary>마지막으로 발급한 Tracer A 서버 프로세스 내 생성 개체 번호다. 0은 None으로 비워 둔다.</summary>
        private static ulong _lastShadowAttackerInstanceValue;

        // A2는 SpearMan의 단일 직접 피해 결과 하나만 관측한다. 1은 direct damage 의미이고,
        // ordinal 0은 그 hit에서 유일한 첫 결과라는 명시 값이다. 두 값은 canonical key에 반드시 들어간다.
        private const int PoseDirectDamageEffectKind = 1;
        private const int PoseSingleDirectResultOrdinal = 0;
        private const int MaximumPoseObservationCount = 256;

        /// <summary>Unity interface는 GetComponent&lt;T&gt;의 Component 제약을 만족하지 않으므로 함께 보관할 adapter cache.</summary>
        private sealed class PoseAdapterCacheEntry
        {
            public GameObject Owner;
            public MonoBehaviour Component;
            public IUnitActionPoseSource Source;
        }

        /// <summary>schedule 표본과 A1 one-cycle reducer를 dispatch까지 묶어 두는 bounded 관측 레코드.</summary>
        private sealed class PoseObservation
        {
            public AttackResultKey Key;
            public int AttackerId;
            public UnitActionSequencer Sequencer;
            public UnitActionPoseSample ScheduleSample;
            public double ScheduleServerTime;
            public double ScheduledImpactServerTime;
            public AttackTargetBinding TargetBinding;
            public float AttackRange;
            public bool UsesMeleeContactRange;
            public double MaximumDistanceWorld;
            public UnitActionReducerStatus BeginStatus;
            public UnitActionReducerStatus CommitStatus;
            public string CommitExecutionStatus;
            public bool Committed;
            public bool AttackerDead;
            public UnitActionReducerStatus MarkDeadStatus;
            public string MarkDeadExecutionStatus;
        }

        private readonly System.Collections.Generic.Dictionary<int, PoseAdapterCacheEntry> _poseAdapters
            = new System.Collections.Generic.Dictionary<int, PoseAdapterCacheEntry>();
        private readonly System.Collections.Generic.Dictionary<AttackResultKey, PoseObservation> _poseObservations
            = new System.Collections.Generic.Dictionary<AttackResultKey, PoseObservation>();
        private readonly System.Collections.Generic.Queue<AttackResultKey> _poseObservationOrder
            = new System.Collections.Generic.Queue<AttackResultKey>();

        /// <summary>
        /// 게임 종료(승패 확정) 이후 서버 전투 틱을 멈추기 위한 플래그.
        ///
        /// [초급 개발자용 설명]
        ///   승패가 갈리면 화면에는 승리/패배 팝업이 떠서 사용자에게는 이미 게임이 끝난 것으로 보인다.
        ///   하지만 이 플래그가 없으면 서버는 네트워크가 실제로 꺼질 때까지(실측 약 2.6초)
        ///   아무도 보지 않는 전투를 계속 계산하고 그 결과를 계속 RPC로 전송한다.
        ///   이 플래그가 true가 되면 Update() 진입부에서 곧바로 빠져나가 TickCombat이 아예 실행되지 않는다.
        ///
        /// ⚠️ 이 플래그는 "경기마다 리셋해야 하는 상태"다.
        ///   true인 채로 다음 경기가 시작되면 전투·타워·연구 등이 전부 멈춰 게임이 성립하지 않는다.
        ///   그래서 바로 위의 _attackTimer / _lastCarry 와 똑같이
        ///   OnNetworkSpawn(서버 분기)과 OnNetworkDespawn 양쪽에서 false로 되돌린다.
        /// </summary>
        private bool _combatStopped = false;
        private readonly CommittedTimedImpactQueue _committedTimedImpacts = new();
        private const ulong TimedQueueDiagnosticLimit = 128;

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정 — Plan X-2] 이번 경기 결과(OnGameEnd)를 이미 봤는가 — Host·Client 양쪽.
        /// 디스폰 때 이 값이 false 면 「경기 중 예상 밖 디스폰」(연결이 갑자기 내려감)으로 보고
        /// NetworkContext.Reset 을 Game 씬이 내려갈 때로 미룬다(혼자 진행 모드 입구 막기).
        /// </summary>
        private bool _matchEndObserved;

        /// <summary>[Plan X-2] 위 깃발을 세우는 OnGameEnd 구독(양쪽 공통). 디스폰에서 해제한다.</summary>
        private System.IDisposable _matchEndObservedSubscription;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 게임 종료 뒤 실제 입구 차단을 관측한다. 매 프레임 출력하지 않고 경기당 네 줄만 남긴다.
        private int _refactoringStoppedEntries;
        private bool _refactoringEndReceipted;
#endif

        // ====================================================================
        // NetworkBehaviour 생명주기
        // ====================================================================

        /// <summary>
        /// 네트워크 스폰 시 GameBootstrapper를 탐색하고
        /// 서버라면 OnUnitDied / OnBuildingDied 이벤트를 구독하여 사망 전파 준비.
        /// </summary>
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            _services = GameServicesLocator.Current;
            if (IsServer) _attackEffectSubscription = GameEvents.OnAttackEffectConfirmed.Subscribe(PublishAttackEffect);
            if (IsServer)
            {
                _bloomEffectChannel = _services?.GetCombatUseCase()?.BloomHealEffects;
                if (_bloomEffectChannel != null) _bloomEffectChannel.Changed += OnBloomEffectChanged;
            }
            if (_services == null)
            {
                // [운영] 스폰은 계속되고 아직 요청 전이라 기능이 죽지는 않았다 → 축 A Warn.
                //   NGO 스폰 타이밍은 회선에 좌우돼 플레이어 기기에서만 어긋날 수 있고 통지 경로가
                //   없다 → 축 B 운영. 선행 판정(NetworkBuildingController:58)과 같은 사건 → 같은 키.
                GameLog.Ops.Warn(LogEvent.NetworkControllerSpawnedWithoutGameServices,
                                 "Network", nameof(NetworkCombatController),
                                 "스폰 시점에 GameServicesLocator 에서 IGameServices 를 얻지 못했다");
            }

            // NetworkContext에 네트워크 상태 주입.
            // UnitCombatUseCase가 NetworkManager에 직접 의존하지 않도록
            // Application 레이어용 정적 홀더를 업데이트.
            NetworkContext.Set(isServer: IsServer, isActive: true);

            // ----------------------------------------------------------------
            // [2026-11-26 인게임 이탈 판정 — Plan X-2] 미뤄 둔 Reset 이 남아 있으면 취소한다
            //   (바로 위 Set 이 「멀티 경기 중」을 새로 켰으므로 지난 디스폰의 Reset 이 나중에 이것을 꺼 버리면 안 된다).
            //   그리고 이번 경기 결과를 봤는지 세는 깃발을 새로 시작한다 — Host·Client 양쪽(IsServer 블록 밖).
            //   🔴 블록 본문 람다로 쓴다(안에 로그가 없어도 같은 관례 — LogRules §1.7).
            // ----------------------------------------------------------------
            NetworkContextResetDeferral.CancelForRespawn(nameof(NetworkCombatController));
            _matchEndObserved = false;
            _matchEndObservedSubscription?.Dispose();
            _matchEndObservedSubscription = GameEvents.OnGameEnd.Subscribe(_ => { _matchEndObserved = true; });


            // ⚠️ 아래 한 줄은 "이관"이 아니라 "비활성화" 처리한 자리다. 사용자 승인 대기 중.
            //
            //   왜 지우려 하는가 (LogRules.md 1.14 금지 사항 9 — 같은 사건 두 곳 로깅 금지):
            //     이 줄과 바로 아래 "네트워크 역할 확정" 줄은 **같은 사건(역할 확정)** 을 잇달아
            //     두 번 기록한다. 이 줄은 IsServer= 로, 아래 줄은 Role= 로 같은 값을 찍는다.
            //     LogRules.md 1.13 이 이 중복을 이미 지목해 두었고, 이번 작업 계획서(Plan.md §7-4)가
            //     "이관이 아니라 제거 후보" 로 확정했다.
            //
            //   왜 지우지 않고 주석으로만 두는가:
            //     기존 로직 제거는 사용자 승인 대상이다(WORKFLOW.md [4] · CLAUDE.md 규칙 11).
            //     사용자 테스트에서 로그 흐름에 문제가 없음이 확인되면 이 주석 블록째로 삭제한다.
            //
            //   ⚠️ 함께 사라지는 정보: 원문의 "NetworkContext 설정 완료" 문구.
            //     바로 윗줄이 NetworkContext.Set 이고 아랫줄이 그 결과를 Role= 로 찍으므로
            //     같은 사실이 로그 순서만으로 그대로 읽힌다.
            //
            // Debug.Log($"[Network] NetworkCombatController 스폰. IsServer={IsServer}. NetworkContext 설정 완료.");

            // ── 이 실행이 host 인지 client 인지를 로그 파일에 남긴다 (LogRules.md 1.4 / 1.10) ──
            //
            // 왜 파일명이 아니라 로그 한 줄인가:
            //   LogRules.md 1.4 는 "| key=value" 부분을 "서버 전송 시 그대로 구조화 집계 필드가 되는 부분"
            //   으로 규정한다. Role=Host 는 나중에 집계 축이 되지만, 파일명은 아무것도 되지 않는다.
            //
            // 왜 하필 여기인가:
            //   OnNetworkSpawn 은 NGO 가 연결을 마쳐 IsServer 값이 확정되는 최초 지점이다.
            //   (조합 루트인 GameBootstrapper.Awake 시점에는 아직 알 수 없다.)
            //   바로 위에서 NetworkContext 에 역할을 주입했으므로, 그 결과를 그대로 기록하는 자리이기도 하다.
            //
            // 왜 "Host"/"Client" 로 첫 글자를 대문자로 쓰는가:
            //   같은 Role= 키를 NetworkGameManager 도 쓰고 있고 그쪽이 "Host"/"Client" 표기다.
            //   LogRules.md 1.4 는 표기가 섞이면 "집계가 조용히 둘로 갈라진다" 고 경고한다 —
            //   서버로 보냈을 때 Role=host 와 Role=Host 가 서로 다른 값으로 세어지기 때문이다.
            //   그래서 이미 쓰이고 있는 표기에 맞춘다. (2026-08-17 실기 로그에서 불일치 발견)
            GameLog.Dev.Info("Network", nameof(NetworkCombatController),
                             "네트워크 역할 확정", $"Role={(IsServer ? "Host" : "Client")}");

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // OnNetworkSpawn implies a live NGO multiplayer controller. The process-wide
            // LogSessionOwner session is already open, so observers only append evidence.
            if (NetworkManager != null && NetworkManager.IsListening)
            {
                _rootPoseConsistencyObserver =
                    GetComponent<UnitRootPoseConsistencyObserver>();
                if (_rootPoseConsistencyObserver == null)
                {
                    _rootPoseConsistencyObserver =
                        gameObject.AddComponent<UnitRootPoseConsistencyObserver>();
                }
                _rootPoseConsistencyObserver.Initialize(NetworkManager, IsServer);
            }
            UnitAttackShadowObserver.BeginSession(NetworkManager, IsServer);

            // [진단 DISC-DIAG ⓪ — 2026-11-26, 인게임 끊김 실측] 기록만 하는 관찰자를 시작한다.
            //   여기는 Host·Client 양쪽에서 역할(IsServer)이 확정되는 첫 자리라 「경기 시작 기준점(MatchStart)」으로 쓴다.
            //   관찰자는 NetworkObject 가 아닌 별도 빈 GameObject 에 붙어 이 컴포넌트의 상태·순서를 건드리지 않으며,
            //   BeginMatch 는 안에서 난 예외를 밖으로 내보내지 않는다(아래 초기화가 그대로 이어진다).
            //   이 블록(#if)째로 릴리스 빌드에서는 사라진다.
            InGameDisconnectObserver.BeginMatch(NetworkManager, IsServer, gameObject.scene);
#endif

            // ----------------------------------------------------------------
            // [2026-11-26 인게임 이탈 판정 — Plan 3절 3단계] 인게임 연결 감시기를 시작한다.
            //   🔴 바로 위 개발 빌드 전용 블록(#if) **밖**이다 — 판정은 릴리스 빌드에서도 동작해야 한다(Research 2-10).
            //   여기는 Host·Client 양쪽에서 역할(IsServer)이 확정되는 첫 자리라 「경기 시작」 기준점으로 쓴다
            //   (측정 관찰자 InGameDisconnectObserver 와 같은 자리 선택). 감시기는 NetworkObject 가 아닌 별도 빈
            //   GameObject 에 붙어 디스폰과 무관하게 씬이 내려갈 때까지 살며, BeginMatch 는 예외를 밖으로 내보내지 않는다.
            //   🔴 싱글플레이에서는 이 컴포넌트가 스폰되지 않으므로 감시기도 만들어지지 않는다.
            //   ⚠️ 위치: 측정 관찰자 시작(#if 블록) **뒤**에 둔다 — 관찰자가 진단 공통 키의 Role=Host|Client 를 정하므로,
            //      그보다 먼저 시작하면 LinkWatchStart 줄이 Role=- 로 남는다(개발 빌드의 로그 순서만의 문제다).
            // ----------------------------------------------------------------
            InGameLinkWatch.BeginMatch(NetworkManager, IsServer, gameObject.scene);

            // 완료 묶음의 중복/충돌 기억은 한 경기에만 유효하다. Host와 Client가 각각
            // 자기 수신 경계를 같은 규칙으로 분류할 수 있도록 역할 분기 전에 초기화한다.
            _attackPresentationBundleClassifier.Clear();

            // 서버만 사망/Walk 이벤트를 구독하여 클라이언트에 동기화
            if (IsServer)
            {
                // 전투 Tick 타이머/이월분 초기화 — NGO 씬 오브젝트가 다음 게임에서 재스폰될 때
                // 이전 게임의 잔여 이월분이 남아 첫 Tick의 경과 시간이 부풀지 않도록 리셋.
                _attackTimer = 0f;
                _lastCarry = 0f;

                // 전투 정지 플래그도 같은 이유로 리셋 — 이전 경기에서 true로 세워둔 값이 남아 있으면
                // 이번 경기의 Update()가 진입부에서 곧바로 빠져나가 전투·타워·파도·연구가 전부 멈춘다
                // (= 성이 파괴될 수 없어 게임이 영원히 끝나지 않는다).
                // 위 두 줄과 나란히 두어 "이 자리는 경기마다 리셋하는 자리" 임이 눈에 보이게 한다.
                _combatStopped = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _refactoringStoppedEntries = 0;
                _refactoringEndReceipted = false;
                GameLog.Dev.Info("Network", nameof(NetworkCombatController), "[REFACTOR-VERIFY]",
                    $"Generation=refactor-verify-v1, Case=END, Status=EVIDENCE, Event=server-spawn, Frame={Time.frameCount}");
#endif

                // 사망 이벤트는 OnUnitDied / OnBuildingDied 두 갈래로 분리되었으므로
                // 서버 측에서도 각각 구독한다.
                // 분리 이유: 구독 측에서 매번 is 캐스트로 타입을 분기하지 않도록 강타입 DTO를 사용.
                _unitDiedSubscription = GameEvents.OnUnitDied
                    .Subscribe(OnUnitDied);
                _buildingDiedSubscription = GameEvents.OnBuildingDied
                    .Subscribe(OnBuildingDied);

                // 서버 UnitView의 Walk 시작/정지 이벤트를 수신하여 클라이언트에 전파.
                // UnitView.MoveAlongPath()는 서버에서만 실행되므로,
                // Walk 애니메이션 상태를 ClientRpc로 클라이언트에 동기화.
                // 람다 대신 명명 핸들러(OnUnitWalkStartedHandler)로 분리한 이유:
                //   Walk RPC 전송과 함께 전투 애니메이션 재전송 가드(_combatAnimationSent)를
                //   해제해야 하는데, 이 두 동작을 한 곳에 명확히 모아두기 위함.
                _walkStartedSubscription = GameEvents.OnUnitWalkStarted
                    .Subscribe(OnUnitWalkStartedHandler);

                // MoveAlongPath에서 적 감지 즉시 StartCombatClientRpc 전송 (TickCombat 50ms 대기 없이)
                _enteredCombatSubscription = GameEvents.OnUnitEnteredCombat
                    .Subscribe(OnUnitEnteredCombatHandler);

                // 힐 시전 시작/종료 → 별도 회차 atomic snapshot으로 값 복제.
                // 데미지 유발 없이 클라이언트에 힐 애니메이션만 보여주기 위한 별도 경로.
                _healCastSubscription = GameEvents.OnUnitHealCastStarted
                    .Subscribe(OnUnitHealCastStartedHandler);
                _healCastEndedSubscription = GameEvents.OnUnitHealCastEnded
                    .Subscribe(OnUnitHealCastStartedHandler);

                // [스킬 - 빙결] 서버 이동 코루틴이 빙결 진입/해제 시 발행하는 이벤트를 받아
                // 애니메이션 상태를 Frozen/Walk로 레벨 동기화한다(순수 클라의 "제자리걸음" 제거).
                _freezeChangedSubscription = GameEvents.OnUnitFreezeChanged
                    .Subscribe(OnUnitFreezeChangedHandler);
                _movementHeldChangedSubscription = GameEvents.OnUnitMovementHeldChanged
                    .Subscribe(OnUnitMovementHeldChangedHandler);

                // 게임 종료(승패 확정) 이벤트를 구독하여 서버 전투 틱을 멈춘다.
                //
                // [왜 서버에서만 구독하는가]
                //   전투 틱(Update)은 애초에 IsServer 가드 뒤에서만 돌기 때문에 클라이언트에는 멈출 것이 없다.
                //   구독 위치가 이 블록 밖으로 갈리면 "왜 이것만 밖에 있지" 라는 판단 비용이 생기므로
                //   위의 6개와 같은 자리(= IsServer 블록 안)에 둔다.
                //
                // [이 구독이 덮는 종료 경로 두 가지]
                //   ① 정상 종료 — GameEndUseCase가 Castle 파괴를 감지해 OnGameEnd를 발행한다.
                //   ② 멀티 포기(Forfeit) — NetworkGameEndController.ForfeitServerRpc가 직접 OnGameEnd를 발행한다.
                //   ②는 GameEndUseCase를 거치지 않으므로, GameEndUseCase의 내부 상태를 들여다보는 방식으로는
                //   잡을 수 없다. OnGameEnd를 구독하면 두 경로가 한 번에 덮인다.
                _gameEndSubscription = GameEvents.OnGameEnd
                    .Subscribe(OnGameEndHandler);

                // [개발] 진입 흔적. 구독이 실패하면 이후 사망·애니메이션 동기화가 멈춰 별도로 드러난다.
                GameLog.Dev.Info("Network", nameof(NetworkCombatController),
                                 "서버 측 OnUnitDied/OnBuildingDied/Walk/EnteredCombat/HealCast/FreezeChanged/GameEnd 이벤트 구독 완료");
            }
        }

        /// <summary>
        /// 네트워크 디스폰 시 이벤트 구독 해제.
        /// </summary>
        public override void OnNetworkDespawn()
        {
            _committedTimedImpacts.Clear();
            _attackEffectSubscription?.Dispose(); _attackEffectSubscription = null;
            _services?.GetCombatUseCase()?.TimedDamageEffects.CloseVisuals("ActualNetworkDisconnect");
            if (_bloomEffectChannel != null) _bloomEffectChannel.Changed -= OnBloomEffectChanged;
            _bloomEffectChannel?.CloseVisuals("ActualNetworkDisconnect");
            _bloomEffectChannel = null;
            _committedAttackPhases.Clear();
            if (IsServer) _services?.GetCombatUseCase()?.CloseTorrentLaunches("network-despawn");
            // [2026-10-20] 남은 투사체 예약·비행도 피해 없이 닫는다(Plan 위험 7 — 디스폰 뒤 착탄 피해 금지).
            if (IsServer) _services?.GetCombatUseCase()?.CloseProjectiles("network-despawn");
            DisposeWaveTransport();
            DisposeProjectileTransport();
            base.OnNetworkDespawn();

            // 사망 이벤트 구독을 모두 해제 (Unit/Building 두 종류 모두).
            // 어느 한 쪽이라도 누수되면 다음 게임에서 동일 핸들러가 중복 실행되어
            // EntityDiedClientRpc가 두 번 전송되는 문제로 이어진다.
            _unitDiedSubscription?.Dispose();
            _unitDiedSubscription = null;

            _buildingDiedSubscription?.Dispose();
            _buildingDiedSubscription = null;

            // Walk 이벤트 구독 해제 (서버에서만 구독했으므로 null일 수 있음)
            _walkStartedSubscription?.Dispose();
            _walkStartedSubscription = null;

            // EnteredCombat 이벤트 구독 해제 (서버에서만 구독했으므로 null일 수 있음)
            _enteredCombatSubscription?.Dispose();
            _enteredCombatSubscription = null;

            // HealCast 이벤트 구독 해제 (서버에서만 구독했으므로 null일 수 있음)
            _healCastSubscription?.Dispose();
            _healCastSubscription = null;
            _healCastEndedSubscription?.Dispose();
            _healCastEndedSubscription = null;

            // [스킬 - 빙결] FreezeChanged 이벤트 구독 해제 (서버에서만 구독했으므로 null일 수 있음)
            _freezeChangedSubscription?.Dispose();
            _freezeChangedSubscription = null;
            _movementHeldChangedSubscription?.Dispose();
            _movementHeldChangedSubscription = null;
            _frozenAnimationUnits.Clear();
            _heldMovementUnits.Clear();

            // 게임 종료 이벤트 구독 해제 (서버에서만 구독했으므로 null일 수 있음)
            _gameEndSubscription?.Dispose();
            _gameEndSubscription = null;

            // 전투 상태 초기화 — 씬 전환 시 이전 게임의 상태가 남지 않도록
            _unitCombatTargets.Clear();
            _combatAnimationSent.Clear();
            _attackPresentationRestartPending.Clear();
            _attackPresentationRevisions.Clear();
            _attackPresentationEpochServerTimes.Clear();
            _completedAttackEntryReceipts.Clear();
            _attackAlignmentSamples.Clear();
            _shadowAttackerInstances.Clear();
            _shadowAttackSequences.Clear();
            _poseAdapters.Clear();
            _poseObservations.Clear();
            _poseObservationOrder.Clear();
            _attackShadowCoordinator.Clear();
            _attackPresentationBundleClassifier.Clear();

            // 전투 Tick 타이머/이월분도 초기화 — 다음 게임 스폰 시 깨끗한 상태에서 시작.
            _attackTimer = 0f;
            _lastCarry = 0f;

            // 전투 정지 플래그도 함께 초기화 — 다음 경기에서 전투가 아예 시작되지 않는 사고를 막는다.
            //
            // [왜 OnNetworkSpawn 과 여기 양쪽에서 리셋하는가 — 초급 개발자용 설명]
            //   이 컴포넌트는 씬에 미리 배치된 NetworkObject(씬 오브젝트)다.
            //   NGO 가 다음 경기에서 이 오브젝트를 "새로 만들지" 아니면 "쓰던 것을 다시 스폰할지" 는
            //   NGO 내부 사정이라 코드만 보고 단정할 수 없다.
            //   그래서 어느 쪽이어도 안전하도록 디스폰(경기 끝)과 스폰(경기 시작) 양쪽에서 false로 되돌린다.
            //   바로 위 _attackTimer / _lastCarry 가 이미 정확히 같은 이유로 두 자리에서 리셋되고 있다.
            _combatStopped = false;

            // ----------------------------------------------------------------
            // ⚠️ [2026-11-26 Plan X-2 — 시점 변경] 「경기 중 예상 밖 디스폰」일 때만 Reset 을 Game 씬이 내려갈 때로 미룬다.
            //
            // [초급자용 설명] 왜 미루는가
            //   이 Reset 이 「멀티 경기 중」 표시를 끄는 유일한 자리다. 연결이 갑자기 끊겨 NGO 가 이 컴포넌트를
            //   디스폰하면 여기서 표시가 꺼지고, 그 순간부터 게임 곳곳의 싱글플레이 분기가 켜져 Client 가 **혼자
            //   게임을 진행**했다(직전 측정 문제 2 — Research 2-1). 그래서 경기 결과가 아직 안 났는데 디스폰되면
            //   표시를 켜 둔 채로 연결 판정 → 결과 화면 → 로비로 가게 하고, 씬이 내려갈 때 반드시 끈다.
            //
            // 🔴 정상 경로는 종전과 같은 시점이다 — 결과가 난 뒤의 디스폰(결과 화면 → 로비 · 재경기 · 판정 뒤 연결 종료)은
            //    _matchEndObserved 가 true 라 곧바로 Reset 한다.
            // 🔴 「미룬 사실」과 「실행한 사실」은 진단 로그 SoloModeBlocked / NetworkContextReset 으로 남는다(Plan 6절 T-8).
            //   (종전에는 조건 없이 NetworkContext.Reset() 한 줄이었다 — 지금은 아래 else 갈래가 같은 한 줄을 실행한다.)
            // ----------------------------------------------------------------
            _matchEndObservedSubscription?.Dispose();
            _matchEndObservedSubscription = null;
            if (!_matchEndObserved && NetworkContext.IsNetworkActive)
            {
                NetworkContextResetDeferral.Defer(gameObject.scene, nameof(NetworkCombatController));
            }
            else
            {
                // 연결 해제 시 NetworkContext를 싱글플레이 기본값으로 초기화(종전 그대로)
                NetworkContext.Reset();
            }
            UnitAttackResultPresentationShadowBridge.EndMatch();

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Flush bounded evidence while the process-wide LogSessionOwner session is open.
            // Observers append to that session and never own or replace it.
            UnitMovementShadowObserver.EndSession("network-despawn");
            UnitMovementAuthorityObserver.EndSession("network-despawn");
            UnitAttackShadowObserver.EndSession("network-despawn");
            _rootPoseConsistencyObserver?.StopAndLogSummary();
            _rootPoseConsistencyObserver = null;
#endif

        }

        // ====================================================================
        // 서버 전투 Update
        // ====================================================================

        /// <summary>
        /// 서버 전용 Update: 주기적으로 모든 살아있는 유닛의 전투를 처리.
        ///
        /// 싱글플레이: UnitView.MoveAlongPath의 코루틴이 TryAttack을 직접 호출.
        /// 멀티플레이: TryAttack이 클라이언트에서 false 반환되므로
        ///             이 서버 Update에서 일괄 처리.
        ///
        /// _attackInterval마다 Tick을 발행하여 매 프레임 처리 비용을 줄임.
        ///
        /// 타이밍 정확도 — Tick 발화 주기(cadence)와 경과 시간(elapsed)은 분리한다:
        ///   • Tick 발화 주기: _attackTimer에서 _attackInterval만큼만 빼서 이월분을 다음 Tick으로 넘긴다.
        ///     (0f로 리셋하면 이월분이 버려져 Tick 간격이 평균적으로 길어짐)
        ///   • 경과 시간: TickCombat에 넘기는 elapsed는 "직전 Tick 이후 실제로 새로 흐른 시간"만.
        ///     쿨다운 감소는 이 elapsed로 처리하므로 프레임레이트(30fps/60fps)에 무관하게
        ///     공격 주기가 애니메이션 클립 길이와 일치한다.
        ///
        ///   [과거 버그 — 이월분 이중 계산, 2026-07-11 수정]
        ///     예전에는 elapsed에 _attackTimer(이월분 포함) 전체를 넘기면서 동시에
        ///     _attackTimer에도 이월분을 남겼다. 그 이월분이 이번 elapsed에 들어갔는데
        ///     타이머에도 남아 "다음 Tick elapsed"에 또 포함됐다(같은 시간을 두 번 계산).
        ///     프레임 시간이 인터벌과 어긋날수록 elapsed 합이 실제 경과 시간보다 커져
        ///     쿨다운이 실제보다 빨리 소진됐다(관측: Pistoleer 2.0초 쿨다운이 1.71초 간격으로 발화).
        ///     → 아래처럼 직전 이월분(_lastCarry)을 빼서 순수 경과분만 넘기도록 고쳤다.
        /// </summary>
        private void Update()
        {
            if (IsSpawned && IsServer && !_combatStopped && (_bloomEffectChannel == null || _bloomEffectChannel.IsClosed))
            {
                // 서비스 초기화 지연/맵 교체시에만 재조회. 준비 후 상시 factory/target scan 없음.
                _services = GameServicesLocator.Current;
                var next = _services?.GetCombatUseCase()?.BloomHealEffects;
                if (next != null && !next.IsClosed && !ReferenceEquals(next, _bloomEffectChannel))
                {
                    if (_bloomEffectChannel != null) _bloomEffectChannel.Changed -= OnBloomEffectChanged;
                    _bloomEffectChannel = next; next.Changed += OnBloomEffectChanged;
                    var baseline = new System.Collections.Generic.List<BloomHealEffectChannel.Recipient>();
                    next.CopyCurrent(baseline);
                    foreach (var entry in baseline) OnBloomEffectChanged(entry.Cursor.Current, entry.Target);
                }
            }
            UpdateWaveTransport();
            // [2026-10-20] 서버 투사체 발사·착탄 기록 전송(서버)과 수신 배달(Client). 파도 전송과 같은 자리·같은 방식.
            UpdateProjectileTransport();
            // 멀티플레이 서버만 실행 + **이 오브젝트가 아직 네트워크에 살아 있을 때만** 실행
            //
            // ── 왜 IsSpawned 를 함께 보는가 (초급 개발자용 설명) ──────────────────
            //   IsServer 는 "내가 서버 역할인가" 를 묻는 값이지, "이 오브젝트가 아직 살아 있는가" 가 아니다.
            //   그래서 게임이 끝나 NetworkManager.Shutdown() 이 호출된 뒤에도, 씬이 실제로 바뀌기 전까지
            //   Update 가 한 번 더 돌면 IsServer 는 여전히 참이라 이 가드를 그대로 통과한다.
            //   그 상태로 TickCombat 이 실행되면 아래 두 가지가 겹쳐 오류가 난다.
            //     ① 게임이 끝나면 유닛들이 일제히 타겟을 잃는다 → TickCombat 끝의 정리 목록이 한꺼번에 찬다.
            //     ② 그 정리 과정에서 StopCombatClientRpc 가 무더기로 발신된다.
            //   그런데 NGO 는 이미 정지 상태라
            //   "Rpc methods can only be invoked after starting the NetworkManager!" 오류를 뱉는다
            //   (2026-08-18 실기 테스트에서 [로비로] 경로로 2회 재현).
            //
            //   IsSpawned 는 "이 NetworkObject 가 아직 스폰된 상태인가" 를 묻는 값이라
            //   Shutdown/디스폰 이후에는 거짓이 되어 이 한 줄이 늦은 틱을 막아 준다.
            //
            //   순서(IsSpawned 를 앞에)의 근거:
            //     || 는 앞이 참이면 뒤를 평가하지 않는다(단락 평가).
            //     싱글플레이처럼 스폰되지 않은 상태에서 IsServer 를 건드리지 않고 곧바로 반환하기 위해
            //     IsSpawned 를 먼저 둔다. NetworkUnit.cs 291행이 같은 이유로 같은 순서를 쓴다.
            //
            // ── 왜 _combatStopped 도 함께 보는가 ──────────────────────────────
            //   위 두 값은 "네트워크가 아직 살아 있는가" 만 본다. 승패가 갈린 직후는 네트워크가 아직
            //   멀쩡히 살아 있는 구간이라 두 값만으로는 걸러지지 않는다.
            //   _combatStopped 는 "승패가 이미 확정됐는가" 를 보는 값이라, 결과가 정해진 뒤의
            //   불필요한 계산과 RPC 전송을 여기서 끊는다.
            //
            //   ⚠️ 이 한 줄이 멈추는 범위는 "전투"보다 넓다 — TickCombat 안에는 아래가 모두 들어 있다:
            //     방어 타워 · TorrentSpirit 파도 · BloomFairy 지속 회복(HoT) · 자연회복 ·
            //     연구 진행 · 스킬 글로벌 쿨다운 · MistShrine 물안개 · 상태효과 지속시간.
            //   게임이 끝난 뒤에는 전부 의미가 없는 계산이므로 함께 멈추는 것이 의도된 동작이다.
            //   (멀티 순수 클라이언트의 쿨다운/상태 미러는 GameBootstrapper.Update 가 따로 감소시키므로
            //    이 변경의 영향을 받지 않는다. 여기서 멈추는 것은 서버 쪽 틱뿐이다.)
            if (!IsSpawned || !IsServer || _combatStopped) return;
            // 전투 ticker 간격과 무관하게 매 서버 frame에 원래 primary aim을 갱신한다.
            _services?.GetCombatUseCase()?.TickTorrentLaunches(GetAuthoritativeServerTime());
            if (_combatStopped) return;
            // [2026-10-20 서버 권위 투사체] 발사 예약 검사·발사·비행 추적·착탄 피해도 매 서버 frame에 진행한다.
            //   50ms 전투 틱에 묶으면 착탄이 최대 50ms 늦어진다(Plan 위험 4). 착탄 피해로 게임이 끝날 수 있어 다시 확인한다.
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                using var projectileTickSample = _projectileTickProfilerMarker.Auto();
#endif
                _services?.GetCombatUseCase()?.TickProjectiles(GetAuthoritativeServerTime());
            }
            if (_combatStopped) return;

            _attackTimer += Time.deltaTime;
            if (_attackTimer < _attackInterval) return;

            // ── 경과 시간 계산 (이월분 이중 계산 방지) ──
            // realElapsed = 이번 _attackTimer에서 "직전 Tick이 남긴 이월분(_lastCarry)"을 뺀 값
            //   = 직전 Tick 이후 실제로 새로 흐른 시간.
            // 예) 30fps(프레임 33.3ms), 인터벌 50ms:
            //     Tick A에서 _attackTimer=60ms → 남긴 이월분 10ms(_lastCarry).
            //     다음 프레임 두 번 뒤 _attackTimer=10+33.3+33.3=76.6ms →
            //     realElapsed = 76.6 - 10 = 66.6ms(정확히 프레임 2개분). 이월분 10ms는 중복되지 않음.
            float realElapsed = _attackTimer - _lastCarry;   // 새로 흐른 순수 시간만
            _lastCarry = _attackTimer - _attackInterval;     // 다음 Tick 계산에서 제외할 이월분
            _attackTimer = _lastCarry;                        // 타이머엔 이월분만 남김(발화 주기 유지)

            TickCombat(realElapsed);
        }

#if HOST_BATTLE_CAPTURE
        internal int HostMeasurementTargetCount => _unitCombatTargets.Count;
#endif
        /// <summary>
        /// 살아있는 모든 유닛에 대해 타겟 탐색 + 상태 변화 감지 + 딜레이 데미지 처리.
        ///
        /// _unitCombatTargets Dictionary로 유닛별 전투 상태(현재 타겟)를 추적하고,
        /// 상태 변화 시에만 3종 RPC(StartCombat/ChangeTarget/StopCombat)를 전송.
        /// 같은 타겟을 계속 공격 중이면 RPC 없이 데미지 코루틴만 실행.
        ///
        /// 이렇게 하면 매 쿨다운 사이클마다 Attack RPC를 반복 전송하지 않아
        /// 클라이언트의 Attack 루프(Loop Time=ON)가 끊기지 않고 자연스럽게 재생됨.
        /// </summary>
        /// <param name="elapsed">이번 Tick의 실제 경과 시간 (초). 쿨다운 감소에 사용.</param>
        private void TickCombat(float elapsed)
        {
#if HOST_BATTLE_CAPTURE
            var measurementTicket = DetectRangePerformanceDiagnostics.BeginHostNccTick(this);
            try
            {
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            using var tickCombatSample = _tickCombatProfilerMarker.Auto();
#endif
            // _services는 OnNetworkSpawn에서 1회 캐시 — 보호적 재탐색은 하지 않음.
            if (_services == null) return;

            UnitSpawnUseCase unitSpawn = _services.GetUnitSpawn();
            UnitCombatUseCase combat = _services.GetCombatUseCase();

            if (unitSpawn == null || combat == null) return;

            // ────────────────────────────────────────────────────────────────
            // 방어 타워 전투(서버 권위 — 방어 타워 시스템 규칙 9).
            // 이 Update()는 진입부에서 IsServer 가드로 클라이언트를 차단하므로,
            // 여기서 타워 Tick을 호출하면 서버에서만 데미지가 적용된다.
            // 타워가 유닛을 처치하면 TowerCombatUseCase가 OnUnitDied를 발행하고,
            // 그 이벤트를 이 컨트롤러가 이미 구독(OnUnitDied)하고 있어
            // EntityDiedClientRpc로 클라이언트에 자동 전파된다.
            // ────────────────────────────────────────────────────────────────
            TowerCombatUseCase tower = _services.GetTowerCombat();

            // [EMP — 2026-11-04 EMP Task 커밋 1] 방어탑 무력화 만료 틱 — 서버 권위, "탑 틱 바로 앞"(Plan 3-2 · 위험 R-12).
            //   이 자리는 Update 진입부 가드(IsSpawned · IsServer · _combatStopped)를 통과한 뒤라 서버에서만 돈다.
            //   싱글은 GameBootstrapper.Update가 같은 순서(만료 → 탑 틱)로 호출한다(이중 감소 금지 — 여기는 멀티 서버 전용).
            //   서비스는 IGameServices에 새 getter를 만들지 않고(Editor fixture 대역 구현 보호) 탑 UseCase에 주입된 것을 읽는다.
            //   미주입이면 null이라 아무것도 하지 않는다.
            tower?.BuildingStatusSystem?.Tick(elapsed);

            tower?.Tick(elapsed);

            // ────────────────────────────────────────────────────────────────
            // TorrentSpirit 파도(이동 전선) 진행 — 서버 권위(규칙 18).
            // IsServer 가드 이후이므로 서버에서만 전선이 전진하고 피해/힐이 적용된다.
            // 데미지는 OnEntityDamaged → NetworkHealthSync가, 힐은 OnEntityHealed → NetworkHealthSync가
            // 각각 클라이언트에 HP를 동기화한다.
            // ────────────────────────────────────────────────────────────────
            combat.TickWaves(elapsed);

            // ────────────────────────────────────────────────────────────────
            // BloomFairy HoT(지속 회복) 등 시간 지속 효과 진행 — 서버 권위(규칙 18/29 계승).
            // IsServer 가드 이후이므로 서버에서만 회복/피해가 적용된다. 회복은 OnEntityHealed →
            // NetworkHealthSync가 클라이언트에 HP를 동기화한다(이중 적용 없음 — 클라는 틱을 돌리지 않음).
            // ────────────────────────────────────────────────────────────────
            combat.TickTimedEffects(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [Phase 3] 자연회복(초월 전용 상시 HoT) — BloomFairy 힐과 분리된 독립 채널. 서버 권위 틱.
            //   회복은 OnEntityHealed → NetworkHealthSync가 HP를 클라에 동기화(이중 적용 없음).
            // ────────────────────────────────────────────────────────────────
            combat.TickNaturalRegen(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [Phase 4] 연구 진행 타이머(연구소 강화) — 서버 권위. 완료 시 UnitUpgradeUseCase가
            //   레벨을 올리고 OnResearchCompleted 훅을 호출하여 NetworkUpgradeController가 양 클라에 브로드캐스트한다.
            // ────────────────────────────────────────────────────────────────
            _services?.GetUpgradeUseCase()?.TickResearch(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [스킬] 건물 글로벌 쿨다운 감소 — 서버 권위(규칙 3·25). 연구 틱 바로 옆.
            //   싱글은 GameBootstrapper.Update, 멀티 서버는 여기서만 감소한다(이중 틱 금지).
            //   멀티 순수 클라의 쿨다운 미러는 GameBootstrapper.Update(클라 분기)가 별도로 감소시킨다.
            // ────────────────────────────────────────────────────────────────
            _services?.GetSkillActivationUseCase()?.TickCooldowns(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [스킬 - 착탄 예약] 착탄 지연이 있는 스킬(포격 0.4초 등)의 지연 피해 — 권위 전용 틱(2026-11-03 포격, Plan D1-d).
            //   쿨다운 틱 바로 뒤. 이 자리는 Update 진입부 가드(IsSpawned · IsServer · _combatStopped)를 통과한 뒤라
            //   서버에서만, 그리고 경기가 끝나기 전까지만 돈다 → 순수 클라이언트 · 경기 종료 뒤에는 피해가 나지 않는다.
            //   싱글은 GameBootstrapper.Update가 호출한다(이중 틱 금지 — 같은 착탄이 두 번 터지지 않게).
            //   착탄 오차: 이 틱은 _attackInterval(씬 값 0.1초) 주기라 착탄 피해가 최대 그만큼 늦을 수 있다(Plan 6절).
            // ────────────────────────────────────────────────────────────────
            _services?.GetSkillActivationUseCase()?.TickPendingImpacts(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [MistShrine] 물안개 진행(1초 회복) + 자동 시전 + 시전 쿨다운 — 서버 권위(규칙 8·18·21·22).
            //   싱글은 GameBootstrapper.Update, 멀티 서버는 여기서만 돈다(이중 틱 금지 — 회복량 2배 방지).
            //   멀티 순수 클라는 회복/자동 시전을 아예 돌리지 않고, 쿨다운 미러만
            //   GameBootstrapper.Update(클라 분기)가 별도로 감소시킨다.
            //   회복 결과 HP는 OnEntityHealed → NetworkHealthSync가 클라에 동기화한다.
            // ────────────────────────────────────────────────────────────────
            MistShrineUseCase mistShrine = _services?.GetMistShrineUseCase();
            if (mistShrine != null)
            {
                mistShrine.TickCooldowns(elapsed);
                mistShrine.TickMists(elapsed);
                mistShrine.TickAutoCast(elapsed);
            }

            // ────────────────────────────────────────────────────────────────
            // [2026-11-11 지속 상태 구역 — 사용자 결정 Z-4] 구역 남은 시간 · 구성원(들어옴 · 나감) 갱신 — 서버 권위.
            //   유닛 상태 틱 바로 앞 · 아래 유닛 전투 루프 앞이라, 같은 틱의 공격 관문(combat.CanAttack)이 이번 구역 결과를 본다.
            //   이 자리는 Update 진입부 가드(IsSpawned · IsServer · _combatStopped)를 통과한 뒤라 서버에서만 돈다.
            //   싱글은 GameBootstrapper.Update가 호출한다(이중 틱 금지). 순수 클라이언트는 구역이 없어 돌리지 않는다.
            //   구성원이 바뀌면 SkillZoneSystem이 「확정」 이벤트를 내고 NetworkSkillController가 클라이언트에 전한다.
            // ────────────────────────────────────────────────────────────────
            _services?.GetSkillActivationUseCase()?.TickZones(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [2026-11-16 지원 스킬 새 상태 Task 단계 A — A-1] 지원 스킬 효과(대지의 갑주 받는 피해 · 전술 지령 생산 속도)
            //   남은 시간 감소 — 서버 권위. 구역 틱 바로 뒤 · 유닛 상태 틱 앞. 이 자리는 Update 진입부 가드(IsSpawned · IsServer ·
            //   _combatStopped)를 통과한 뒤라 서버에서만 돈다. 싱글은 GameBootstrapper.Update가 호출한다(이중 감소 금지 — R-5).
            //   IGameServices에 getter를 늘리지 않고 스킬 UseCase를 거친다(Editor fixture 대역 구현 보호).
            // ────────────────────────────────────────────────────────────────
            _services?.GetSkillActivationUseCase()?.TickSupportEffects(elapsed);

            // ────────────────────────────────────────────────────────────────
            // [스킬 - 타입 C] 상태효과(버프/디버프/제어) 지속시간 감소 — 서버 권위(규칙 13·25).
            //   쿨다운 틱 바로 옆. 싱글은 GameBootstrapper.Update, 멀티 서버는 여기서만 감소한다(이중 틱 금지).
            //   멀티 순수 클라의 상태 미러는 GameBootstrapper.Update(클라 분기)가 별도로 감소시킨다.
            // ────────────────────────────────────────────────────────────────
            _services?.GetStatusEffectSystem()?.Tick(elapsed);

            // 타워·상태효과 콜백이 끝난 기존 위치에서 유닛 ID 목록을 복사한다.
            // 같은 컴포넌트가 처리 중이면 별도 로컬 저장소로 중첩 호출을 끝까지 실행한다.
            bool ownsScratch = !_combatTickBuffersInUse;
            System.Collections.Generic.List<int> unitIds = null;
            System.Collections.Generic.HashSet<int> activeThisTick = null;
            System.Collections.Generic.List<int> toRemove = null;
            try
            {
                if (ownsScratch) _combatTickBuffersInUse = true;
                // Dictionary를 순회하면서 타겟 탐색
                // 전투 중 RemoveUnit이 호출될 수 있으므로 키를 미리 복사
                unitIds = ownsScratch
                    ? _combatTickUnitIds
                    : new System.Collections.Generic.List<int>(unitSpawn.Units.Keys);
                if (ownsScratch)
                {
                    unitIds.Clear();
                    unitIds.AddRange(unitSpawn.Units.Keys);
                }

                // 이번 Tick에서 전투 중인 유닛 Id를 수집 (Tick 후 Dictionary 정리용)
                // HashSet을 사용하여 O(1) Contains 체크
                activeThisTick = ownsScratch
                    ? _combatTickActiveIds
                    : new System.Collections.Generic.HashSet<int>();
                activeThisTick.Clear();

                foreach (int id in unitIds)
                {
                    // 순회 도중 사망 처리로 제거되었을 수 있으므로 재확인
                    if (!unitSpawn.Units.TryGetValue(id, out UnitData unit)) continue;
                    if (!unit.IsAlive) continue;

                    // 쿨다운 감소 — 고정값(_attackInterval)이 아닌 실제 경과 시간(elapsed)으로 감소.
                    // 프레임레이트가 낮아도 공격 주기가 애니메이션 클립 길이와 일치.
                    //
                    // [축 2 — 서버 데미지 타이밍 정밀화]
                    //   TickCombat은 50ms 격자(_attackInterval)에서만 쿨다운 만료를 감지한다.
                    //   실제 쿨다운이 0이 되는 순간은 두 Tick 사이 어딘가일 수 있는데,
                    //   그 만료 순간부터 이번 Tick까지 이미 초과 경과한 시간을 "오버슈트(overshoot)"라 한다.
                    //   이 오버슈트를 뒤에서 ExecuteAttack의 데미지 딜레이(hitTime)에서 빼주면
                    //   격자 오차가 데미지 시점에 누적되는 것을 막을 수 있다(최대 50ms 오차 제거).
                    //
                    //   계산: 차감 전 남은 쿨다운(R)이 이번 elapsed보다 작으면, R만큼 지난 시점에 만료된 것이므로
                    //         만료 후 초과 경과 = elapsed - R (= elapsed 차감 시 0 아래로 내려갔을 크기).
                    //         R >= elapsed(이번 Tick에도 만료 안 됨) 또는 R이 이미 0이면 오버슈트는 0.
                    double overshoot = 0d;
                    if (unit.AttackCooldownRemaining > 0f)
                    {
                        if (unit.AttackCooldownRemaining < elapsed)
                            overshoot = (double)elapsed - unit.AttackCooldownRemaining;

                        unit.AttackCooldownRemaining = Mathf.Max(0f, unit.AttackCooldownRemaining - elapsed);
                    }

                    // ────────────────────────────────────────────────────────────
                    // 힐러(BloomFairy)는 적을 공격하지 않는다 → 여기서 적 전투 흐름을 건너뛴다.
                    //   위의 쿨다운 감소는 반드시 통과시켜야(=continue를 여기 두어야) 힐 루프의 재시전
                    //   타이밍(AttackCooldownRemaining 대기)이 정상 진행된다.
                    //   힐 판정/애니메이션은 서버 UnitView.EnterHealLoopV3 + OnUnitHealCastStarted 경로가,
                    //   회복 틱은 TickTimedEffects(위)가 담당한다. 여기서 healer를 combat.TryFindTarget에
                    //   넣으면 attackRange(4.0)로 적을 잡아 잘못된 공격 전투에 진입하므로 반드시 제외한다.
                    // ────────────────────────────────────────────────────────────
                    if (unit.IsHealer) continue;

                    // TryFindTarget: 쿨다운이 0이고 사거리 내 적이 있을 때만 타겟 반환.
                    // HasEnemyInRange: 쿨다운과 무관하게 사거리 내 적 존재 여부만 체크.
                    //
                    // 두 가지를 분리하는 이유:
                    //   TryFindTarget이 null을 반환하는 원인이
                    //   "적이 없어서"일 수도 있고, "쿨다운 중이어서"일 수도 있음.
                    //   StopCombat은 오직 "적이 없을 때"만 전송해야 하므로
                    //   HasEnemyInRange로 실제 적 존재 여부를 별도 확인.
                    // [스킬] 빙결/기절 상태면 공격 불가(규칙 13) — 타겟을 찾지 않아 데미지를 주지 않는다.
                    //   HasEnemyInRange는 여전히 참일 수 있어 전투 애니메이션(적을 향한 자세)은 유지되지만
                    //   실제 데미지(ExecuteAttack)는 발생하지 않는다. 무상태면 CanAttack=true → 기존과 동일.
                    (int id, bool isUnit)? attackResult;
                    bool hasEnemy;
                    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                        using var targetQueriesSample = _targetQueriesProfilerMarker.Auto();
#endif
                        // [2026-11-15 중복 검색 제거] 아래 기존 결과와 같은 동기 조회에서만 재사용한다.
                        // 기존: attackResult = combat.CanAttack(unit) ? combat.TryFindTarget(unit) : null;
                        // 기존: hasEnemy = attackResult.HasValue || combat.HasEnemyInRange(unit);
                        bool rangeQueryPerformed = false;
                        attackResult = combat.CanAttack(unit)
                            ? combat.TryFindTarget(unit, out rangeQueryPerformed) : null;
                        hasEnemy = attackResult.HasValue
                            || (!rangeQueryPerformed && combat.HasEnemyInRange(unit));
                    }

                    if (hasEnemy)
                    {
                        // 사거리 내 적이 있음 → 전투 상태 유지
                        activeThisTick.Add(id);

                        if (attackResult.HasValue)
                        {
                            // 쿨다운 만료 + 적 있음: 타겟 변경 감지 + 데미지 실행
                            int targetId = attackResult.Value.id;
                            bool isUnit = attackResult.Value.isUnit;
                            UnitAttackDeliveryRoute route = UnitAttackDeliveryPolicy.Resolve(unit.Type, isHealer: false);
                            bool useCommittedRoute = NetworkContext.ActiveCombatPipelineMode == CombatPipelineMode.CommittedRouteCombat;
                            bool committedTargetOwnsRetention = useCommittedRoute
                                || (NetworkContext.RequiresCommittedCombat && route == UnitAttackDeliveryRoute.TimedImpact);
                            EntityRef retainedCandidate = default;
                            if (committedTargetOwnsRetention && _shadowAttackerInstances.TryGetValue(unit, out AttackerInstanceId instance)
                                && _attackShadowCoordinator.TryGetAdmittedCombatTarget(instance, unit, out EntityRef retained, out IDamageable retainedObject))
                            {
                                bool retainedIsUnit = retained.Kind == EntityKind.Unit;
                                if (ReferenceEquals(combat.FindTargetById(retained.Id, retainedIsUnit), retainedObject)
                                    && combat.IsCurrentTargetStillValid(unit, retained.Id, retainedIsUnit))
                                    retainedCandidate = retained;
                            }
                            UnitView committedActionView = useCommittedRoute ? GetUnitView(id) : null;
                            EntityRef actionCandidate = default;
                            if (committedActionView != null
                                && committedActionView.TryGetServerCombatActionTarget(out int actionId, out bool actionIsUnit)
                                && combat.IsCurrentTargetStillValid(unit, actionId, actionIsUnit))
                                actionCandidate = new EntityRef(actionIsUnit ? EntityKind.Unit : EntityKind.Building, actionId);
                            EntityRef selected = UnitAttackDeliveryPolicy.ChooseCommittedActionTarget(
                                retainedCandidate, actionCandidate, new EntityRef(isUnit ? EntityKind.Unit : EntityKind.Building, targetId));
                            targetId = selected.Id;
                            isUnit = selected.Kind == EntityKind.Unit;

                            // 실제 데미지를 적용할 타겟 — 기본값은 TryFindTarget이 반환한 가장 가까운 적.
                            // IsCurrentTargetStillValid가 true이면 기존 타겟으로 덮어씌워짐.
                            int damageTargetId = targetId;
                            bool damageTargetIsUnit = isUnit;

                            // --- 상태 변화 감지: 이전 타겟과 비교하여 RPC 전송 여부 결정 ---
                            if (_unitCombatTargets.TryGetValue(id, out var prev))
                            {
                                if (prev.targetId != targetId || prev.isUnit != isUnit)
                                {
                                    // 현재 타겟이 아직 살아있고 사거리 내에 있으면 교체하지 않는다.
                                    // 새 유닛이 더 가까이 들어왔더라도 현재 타겟을 유지하여 공격 집중도를 보장한다.
                                    // 현재 타겟이 사망했거나 사거리를 벗어난 경우에만 교체를 허용한다.
                                    if (committedTargetOwnsRetention || !combat.IsCurrentTargetStillValid(unit, prev.targetId, prev.isUnit))
                                    {
                                        // 기존 공격 주기가 끝났고 기존 타겟도 무효인 경우에만 다음
                                        // 타겟 후보로 전환한다. 새 타겟은 새 정렬 표본을 거친 뒤 별도의
                                        // 공격 시작 경계에서 커밋된다.
                                        bool attackPresentationActive =
                                            _combatAnimationSent.Contains(id)
                                            || _attackPresentationRestartPending.Contains(id);
                                        _unitCombatTargets[id] = (targetId, isUnit);
                                        ResetAttackAlignmentSample(id);
                                        _combatAnimationSent.Remove(id);
                                        UnitAttackPresentationDecision targetChangeDecision =
                                            UnitAttackPresentationPolicy.Evaluate(
                                                hasEnemyInRange: true,
                                                attackPresentationActive: attackPresentationActive,
                                                attackStartGateReady: false);
                                        if (targetChangeDecision
                                            == UnitAttackPresentationDecision.KeepAttackAndSuppressImpact)
                                        {
                                            // 후보 발견과 표시 타겟 공개는 다른 경계다. Action 소유권이
                                            // 아직 없으면 이전 타격 허가만 닫고 후보를 보류한다.
                                            // pending을 선점하지 않아 다음 OnUnitEnteredCombat이
                                            // provisional Start로 정확한 target을 원자 전달하게 한다.
                                            if (TryPublishCombatTargetChange(id, targetId, isUnit))
                                                _attackPresentationRestartPending.Add(id);
                                            else
                                                PublishAttackImpactSuppression(id);
                                        }
                                        else if (targetChangeDecision
                                            == UnitAttackPresentationDecision.BeginProvisionalAttack)
                                        {
                                            // Start payload가 target을 함께 운반하므로 같은 target의
                                            // Change RPC를 별도로 발행하지 않는다.
                                            BeginProvisionalAttackPresentation(
                                                id, targetId, isUnit,
                                                requireAtomicHandoff: false);
                                        }
                                        else
                                        {
                                            SetUnitAnimState(id, UnitAnimState.Held);
                                        }
                                    }
                                    else
                                    {
                                        // 기존 타겟이 아직 유효 → 애니메이션과 데미지 모두 기존 타겟 유지
                                        // (TryFindTarget이 반환한 가까운 적이 아닌 기존 타겟에게 데미지 적용)
                                        damageTargetId = prev.targetId;
                                        damageTargetIsUnit = prev.isUnit;
                                    }
                                }
                                // else: 같은 타겟 → RPC 없음 (Attack 루프 유지), damageTargetId = targetId (변경 없음)
                            }
                            else
                            {
                                // 이동 이벤트보다 TickCombat이 먼저 후보를 본 경우에도 동일한
                                // provisional Attack 경계를 연다. gameplay cooldown/피해 예약은
                                // 아래 5도 gate 이전에 시작하지 않는다.
                                _unitCombatTargets[id] = (targetId, isUnit);
                                BeginProvisionalAttackPresentation(
                                    id, targetId, isUnit,
                                    requireAtomicHandoff: false);
                            }

                            bool requireCommittedScope = NetworkContext.RequiresCommittedCombat;
                            IDamageable capturedTarget = requireCommittedScope
                                ? combat.FindTargetById(damageTargetId, damageTargetIsUnit) : null;
                            if (requireCommittedScope && (capturedTarget == null || !capturedTarget.IsAlive)) continue;
                            if (useCommittedRoute
                                && (committedActionView == null
                                    || !committedActionView.TryGetServerCombatActionTarget(out int facingTarget, out bool facingTargetIsUnit)
                                    || facingTarget != damageTargetId || facingTargetIsUnit != damageTargetIsUnit))
                            {
                                // Retarget only through the existing Action actuator. The next sample must prove alignment.
                                TryPublishCombatTargetChange(id, damageTargetId, damageTargetIsUnit);
                                ResetAttackAlignmentSample(id);
                                continue;
                            }

                            // Shadow는 비교용 상태를 계속 계산하지만 gameplay 시작 판정은 아래의
                            // 별도 순수 Legacy gate가 담당한다. 두 writer를 섞지 않는다.
                            ObserveAttackShadowIntent(unit, damageTargetId, damageTargetIsUnit);

                            if (!TryPassLegacyAttackStartGate(
                                    unit, damageTargetId, damageTargetIsUnit,
                                    out UnitActionPoseSample attackStartSample,
                                    out bool attackStartTargetAlive,
                                    out bool attackStartTargetValid))
                            {
                                bool attackPresentationActive =
                                    _combatAnimationSent.Contains(id)
                                    || _attackPresentationRestartPending.Contains(id);
                                UnitAttackPresentationDecision deferredDecision =
                                    UnitAttackPresentationPolicy.Evaluate(
                                        hasEnemyInRange: true,
                                        attackPresentationActive: attackPresentationActive,
                                        attackStartGateReady: false);
                                if (deferredDecision
                                    == UnitAttackPresentationDecision.KeepAttackAndSuppressImpact
                                    && _combatAnimationSent.Remove(id))
                                {
                                    _attackPresentationRestartPending.Add(id);
                                    PublishAttackImpactSuppression(id);
                                }
                                continue;
                            }

                            // provisional Attack의 첫 marker를 이미 지났다면 클립을 되감거나 지난
                            // marker를 즉시 소급 승인하지 않는다. 같은 표현의 다음 cycle까지 기다린 뒤
                            // 그 cycle에서 실제로 경과한 시간만 overshoot로 사용한다.
                            bool continuousPresentation =
                                UnitAttackPresentationPolicy.ShouldAlignToPresentationEpoch(
                                    _combatAnimationSent.Contains(id),
                                    _attackPresentationRestartPending.Contains(id));
                            if (continuousPresentation)
                            {
                                if (!_attackPresentationEpochServerTimes.TryGetValue(
                                        id, out double presentationEpoch))
                                {
                                    // Attack clip이 이미 진행 중인데 epoch가 없다면 현재 시각을
                                    // 새 시작점으로 위조할 수 없다. 다음 provisional 시작이 정식
                                    // epoch를 발행할 때까지 gameplay 회차를 fail-closed한다.
                                    continue;
                                }

                                double[] sourceImpactOffsets = unit.HitFrameTimes != null
                                    ? new double[unit.HitFrameTimes.Length]
                                    : null;
                                if (sourceImpactOffsets != null)
                                {
                                    for (int hitIndex = 0;
                                        hitIndex < sourceImpactOffsets.Length;
                                        hitIndex++)
                                    {
                                        sourceImpactOffsets[hitIndex] =
                                            unit.HitFrameTimes[hitIndex];
                                    }
                                }
                                AttackPresentationTimelineWindow window =
                                    UnitAttackPresentationPolicy.ResolveContinuousTimeline(
                                        presentationEpoch,
                                        GetAuthoritativeServerTime(),
                                        unit.AttackCooldown,
                                        sourceImpactOffsets);
                                if (!window.IsValid || !window.ShouldCommit)
                                    continue;
                                overshoot = window.OvershootSeconds;
                            }

                            if (requireCommittedScope
                                && (attackStartSample.Target != new EntityRef(
                                        damageTargetIsUnit ? EntityKind.Unit : EntityKind.Building, damageTargetId)
                                    || !ReferenceEquals(capturedTarget, combat.FindTargetById(damageTargetId, damageTargetIsUnit))))
                                continue;
                            bool requiresTimedAdmission = requireCommittedScope && route == UnitAttackDeliveryRoute.TimedImpact;
                            AttackPresentationScope admittedNativeScope = default;
                            System.Func<UnitData, AttackPresentationScope> allocateNativeScope = useCommittedRoute
                                ? attacker => admittedNativeScope = AllocateNativeAttackScope(attacker)
                                : AllocateNativeAttackScope;
                            // 용량은 cooldown/공격 커밋 전에 확보하며 C3 scope를 위조하지 않는다.
                            if (route == UnitAttackDeliveryRoute.TravelingWave
                                && !combat.TryReserveTorrentLaunch(unit, damageTargetId,
                                    damageTargetIsUnit, GetAuthoritativeServerTime(), overshoot, allocateNativeScope,
                                    requireCommittedScope, capturedTarget, attackStartSample))
                                continue;

                            if (route == UnitAttackDeliveryRoute.ServerProjectile
                                && !combat.TryReserveProjectileAttack(unit, damageTargetId, damageTargetIsUnit,
                                    GetAuthoritativeServerTime(), overshoot, allocateNativeScope,
                                    requireCommittedScope, capturedTarget, attackStartSample))
                                continue;
                            if (admittedNativeScope.IsValid)
                                _attackShadowCoordinator.RetainAdmittedNativeTarget(admittedNativeScope, unit,
                                    attackStartSample.Target, capturedTarget);

                            // 정지+5도와 표현 marker 창이 모두 확인된 경계에서만 gameplay를 시작한다.
                            // 이미 재생 중인 Attack은 commit RPC에서도 절대 restart하지 않는다.
                            if (!requiresTimedAdmission)
                            {
                                _attackPresentationRestartPending.Remove(id);
                                SetUnitAnimState(id, UnitAnimState.Attack);
                            }
                            // 데미지 코루틴 실행 (쿨다운 0일 때만 여기까지 도달)
                            // damageTargetId: 기존 타겟이 유효하면 기존 타겟, 아니면 새 타겟
                            // overshoot: 이번 Tick에서 쿨다운이 만료되며 초과 경과한 시간 → 데미지 딜레이에서 차감(축 2)
                            ulong foxMagicianTimelineCorrelationTicket = 0UL;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                            foxMagicianTimelineCorrelationTicket =
                                UnitAttackShadowObserver.ReserveFoxMagicianTimelineCorrelationTicket(unit.Type);
#endif
                            AttackPresentationScope committedPresentationScope = ExecuteAttack(
                                unit, damageTargetId, damageTargetIsUnit, overshoot,
                                attackStartSample, attackStartTargetAlive, attackStartTargetValid,
                                foxMagicianTimelineCorrelationTicket, route, capturedTarget);
                            if (requiresTimedAdmission)
                            {
                                if (!committedPresentationScope.IsValid) continue;
                                _attackPresentationRestartPending.Remove(id);
                                SetUnitAnimState(id, UnitAnimState.Attack);
                            }

                            UnitAttackShadowProfileResolver.TryResolve(
                                unit.Type, out UnitAttackShadowProfile presentationProfile);
                            AttackPresentationImpactMode impactMode =
                                UnitAttackPresentationPolicy.ResolveImpactMode(
                                    presentationProfile.Support,
                                    committedPresentationScope.IsValid);

                            // Attack 클립의 최초 시작 상태와 서버 공격 회차 scope의 수명은 다르다.
                            // 클립은 전투 동안 계속 루프하지만 ExecuteAttack은 쿨다운마다 새 회차를
                            // 커밋하므로, 이미 Attack 표현 중이어도 정확한 instance/sequence/hit을
                            // Host와 Client에 매번 다시 보내야 한다. 이 발행을 _combatAnimationSent
                            // 안에 넣으면 첫 공격 뒤 marker가 scope 0으로 떨어져 C3 상관이 끊긴다.
                            bool attackPresentationAlreadyActive = !_combatAnimationSent.Add(id);
                            AttackPresentationCommitDispatch presentationDispatch =
                                UnitAttackPresentationPolicy.ResolveCommitDispatch(
                                    attackPresentationAlreadyActive);
                            if (presentationDispatch.ShouldPublishScope)
                            {
                                ulong presentationRevision = NextAttackPresentationRevision(id);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                                UnitAttackShadowObserver.BindFoxMagicianTimelineCorrelationTicket(
                                    foxMagicianTimelineCorrelationTicket,
                                    id,
                                    unit.Type,
                                    presentationRevision,
                                    impactMode);
#endif
                                AttackPresentationScope presentationScope =
                                    impactMode == AttackPresentationImpactMode.Scoped
                                        ? committedPresentationScope
                                        : default;
                                bool nativePublished = TryPublishAttackPhase(unit, damageTargetId, damageTargetIsUnit,
                                    presentationRevision, impactMode, presentationScope, out bool nativeQualified);
                                // OLD native order (RED): TryApplyHostCombatPresentation -> phase publish.
                                // Legacy is selected before publication, never after native failure.
                                bool hostApplied = nativeQualified ? nativePublished : TryApplyHostCombatPresentation(
                                    id,
                                    damageTargetId,
                                    damageTargetIsUnit,
                                    presentationDispatch.RestartAttackCycle,
                                    presentationRevision,
                                    impactMode,
                                    presentationScope);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                                if (!hostApplied)
                                    UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                                        id,
                                        "commit");
#endif
                                if (!nativeQualified) StartCombatClientRpc(
                                    id,
                                    damageTargetId,
                                    damageTargetIsUnit,
                                    restartAttackCycle: presentationDispatch.RestartAttackCycle,
                                    presentationRevision: presentationRevision,
                                    // Supported는 정규 scope를 엄격히 소비하고, Unresolved는
                                    // 지원 성공을 가장하지 않은 채 기존 Legacy VFX/SFX를 보존한다.
                                    impactMode: impactMode,
                                    attackerInstanceId: committedPresentationScope.AttackerInstanceId.Value,
                                    attackSequenceId: committedPresentationScope.SequenceId.Value,
                                    firstHitIndex: committedPresentationScope.HitIndex);
                            }
                        }
                        else
                        {
                            // 쿨다운 중에는 이미 예약된 회차의 표시 타겟을 바꾸지 않는다.
                            // 타겟이 사망하거나 이탈해도 기존 회차를 새 타겟에 이전하지 않고,
                            // 쿨다운이 끝난 다음 공격 시작 경계에서 새 타겟을 선택한다.
                            if (_unitCombatTargets.TryGetValue(id, out var shadowTarget))
                                ObserveAttackShadowIntent(unit, shadowTarget.targetId, shadowTarget.isUnit);
                        }
                    }
                }

                // 이전 Tick에서 전투 중이었지만 이번 Tick에서 타겟을 찾지 못한 유닛 → StopCombat RPC
                // Dictionary 순회 중 수정 방지를 위해 제거할 키를 미리 수집
                toRemove = ownsScratch
                    ? _combatTickRemoveIds
                    : new System.Collections.Generic.List<int>();
                toRemove.Clear();
                foreach (var kvp in _unitCombatTargets)
                {
                    if (!activeThisTick.Contains(kvp.Key))
                    {
                        // [2026-10-20 서버 권위 투사체 — Plan 1-2 구현 주의 · 위험 16]
                        //   커밋된 투사체 회차가 아직 발사 전이고 원래 대상이 살아 있으면(= 대상이 사거리 밖으로 걸어 나간 경우),
                        //   서버는 원래 대상에게 그대로 발사한다(Q5). 그 사이에 StopCombat을 보내 Client 표현(공격 동작·marker 허가)을
                        //   닫으면 화면엔 공격이 끊겼는데 투사체가 날아가는 어긋남이 생기므로, 발사가 끝날 때까지 정지 통보를 미룬다.
                        //   대상이 죽은 경우는 TickProjectiles가 이미 예약을 취소했으므로 여기서 미루지 않는다.
                        if (unitSpawn.Units.TryGetValue(kvp.Key, out UnitData pendingUnit)
                            && combat.HasPendingProjectileLaunch(pendingUnit))
                        {
                            // [2026-10-20 단계 B 진단] 정지 통보를 미룬 사건 수(사거리 이탈 = 원래 대상에게 발사, Q5) — 읽기 전용.
                            DiagProjectileStopDeferred(kvp.Key);
                            continue;
                        }
                        DiagProjectileStopReleased(kvp.Key);
                        toRemove.Add(kvp.Key);
                    }
                }
                foreach (int id in toRemove)
                {
                    RetireLogicalCombatPresentation(id);
                    ResetAttackAlignmentSample(id);
                    if (AttackShadowCoordinatorEnabled
                        && unitSpawn.Units.TryGetValue(id, out UnitData stoppedUnit)
                        && _shadowAttackerInstances.TryGetValue(
                            stoppedUnit, out AttackerInstanceId stoppedInstance))
                    {
                        UnitActionSnapshot stoppedSnapshot = _attackShadowCoordinator.StopCombat(
                            stoppedInstance,
                            GetAuthoritativeServerTime());
                        PublishAttackShadowSnapshot(id, stoppedSnapshot);
                    }
                    StopCombatClientRpc(id);
                }
            }
            finally
            {
                // 예외·종료·중첩 호출이 있어도 이 호출의 저장소만 비운다.
                // 중첩 호출은 바깥 호출이 소유한 잠금과 컬렉션을 건드리지 않는다.
                unitIds?.Clear();
                activeThisTick?.Clear();
                toRemove?.Clear();
                if (ownsScratch) _combatTickBuffersInUse = false;
            }

#if HOST_BATTLE_CAPTURE
            }
            finally { DetectRangePerformanceDiagnostics.EndHostNccTick(this, measurementTicket); }
#endif
        }

        /// <summary>
        /// hitFrameTime만큼 대기 후 실제 데미지를 적용하는 코루틴.
        ///
        /// 서버가 애니메이션 RPC를 전송한 직후 시작되며,
        /// 클라이언트에서 공격 애니메이션의 타격 프레임(OnAttackHit)에 도달할 시점에
        /// 서버에서 데미지를 적용 → HP NetworkVariable 업데이트 → 클라이언트에 HP 감소 전달.
        ///
        /// 딜레이 동안 공격자/타겟 상태가 변할 수 있으므로 타격 순간 서버 권위 pose로
        /// 생존·타겟·사거리·방향을 판정한 뒤, 승인 결과를 단일 피해 writer에 전달한다.
        ///
        /// delay가 0이면 최소 1프레임 대기 (Inspector 미설정 시 안전망).
        /// </summary>
        /// <param name="attacker">공격하는 유닛의 데이터</param>
        /// <param name="targetId">타겟 엔티티의 Id</param>
        /// <param name="targetIsUnit">true=유닛, false=건물</param>
        /// <param name="delay">데미지 적용까지의 대기 시간 (초). Attack.anim의 타격 프레임 시간.</param>
        private IEnumerator DelayedAttackDamage(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            float delay,
            AttackerInstanceId shadowAttackerInstanceId,
            AttackSequenceId shadowSequenceId,
            int shadowHitIndex,
            double shadowScheduledImpactTime,
            AttackResultKey poseObservationKey,
            LegacyAttackToken attackShadowToken,
            double attackShadowDueServerTime,
            ulong foxMagicianTimelineCorrelationTicket)
        {
            // hitFrameTime > 0이면 해당 시간만큼 대기
            // hitFrameTime == 0이면 최소 1프레임 대기 (Inspector 미설정 시 즉시 적용 방지)
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
            else
                yield return null;

            // WaitForSeconds는 Unity의 상대 시간 경계이고 reducer는 NGO 서버 절대 시각을 사용한다.
            // 프레임/float 경계에서 상대 대기가 먼저 끝난 경우 서버 권위 due 시각까지 기다려
            // Legacy 피해가 authorization보다 앞서 실행되는 Applied+NotDue를 막는다.
            if (attackShadowToken.IsValid
                && !double.IsNaN(attackShadowDueServerTime)
                && !double.IsInfinity(attackShadowDueServerTime))
            {
                while (!UnitAttackShadowCoordinator.HasReachedLegacyImpactTime(
                    GetAuthoritativeServerTime(), attackShadowDueServerTime))
                {
                    yield return null;
                }
            }

            DispatchTimedImpact(attacker, targetId, targetIsUnit, shadowAttackerInstanceId, shadowSequenceId,
                shadowHitIndex, shadowScheduledImpactTime, poseObservationKey, attackShadowToken,
                attackShadowDueServerTime, foxMagicianTimelineCorrelationTicket);
        }

        private void LateUpdate()
        {
            if (!IsSpawned || !IsServer || _combatStopped
                || !NetworkContext.RequiresCommittedCombat)
                return;
            double serverTime = GetAuthoritativeServerTime();
            while (IsSpawned && !_combatStopped
                && _committedTimedImpacts.TryTakeDue(serverTime, Time.frameCount, out var dispatch))
                dispatch();
        }

        private void DispatchTimedImpact(UnitData attacker, int targetId, bool targetIsUnit,
            AttackerInstanceId shadowAttackerInstanceId, AttackSequenceId shadowSequenceId, int shadowHitIndex,
            double shadowScheduledImpactTime, AttackResultKey poseObservationKey, LegacyAttackToken attackShadowToken,
            double attackShadowDueServerTime, ulong foxMagicianTimelineCorrelationTicket)
        {
            // 공격자 사망 때 coordinator가 future 비독립 hit를 취소했다면 여기서 끝낸다.
            // 이 확인은 pose 캡처, Legacy 피해 writer, Shadow result와 observer보다 앞에 있어야
            // 취소된 타격이 AuthorizationUnavailable 오류나 0피해 결과로 위조되지 않는다.
            if (attackShadowToken.IsValid
                && _attackShadowCoordinator.TryConsumeLegacyImpactCancellation(
                    attackShadowToken, shadowHitIndex))
            {
                PistoleerTimingDiagnostics.TokenEvent(attacker, "Cancel", attackShadowToken.Value, shadowHitIndex,
                    GetAuthoritativeServerTime(), "reason=coordinator-cancel-consumed");
                return;
            }

            // 딜레이 후 UseCase를 다시 가져와서 데미지 적용
            // _services가 파괴되었을 수 있으므로 null 체크
            UnitCombatUseCase combat = _services?.GetCombatUseCase();
            if (combat == null)
            {
                PistoleerTimingDiagnostics.TokenEvent(attacker, "Unavailable", attackShadowToken.Value, shadowHitIndex,
                    GetAuthoritativeServerTime(), "reason=combat-use-case-missing");
                TryAbandonPoseObservation(poseObservationKey, "combat-use-case-missing");
                return;
            }

            // 서버 권위 Impact 판정을 Legacy 피해 호출 직전에 실행한다. 토큰이 발급된 C2
            // 경로에서는 이 authorization이 실제 writer의 적용/거절 입력이 된다.
            TryDispatchPoseObservation(poseObservationKey);

            UnitActionPoseSample attackShadowSample = default;
            UnitAttackShadowCoordinator.DispatchObservation attackShadowDispatch = default;
            AttackImpactPoseCaptureStatus attackShadowPoseStatus =
                AttackImpactPoseCaptureStatus.InfrastructureFailure;
            bool hasAttackShadowDispatch = TryDispatchAttackShadow(
                attacker, targetId, targetIsUnit, shadowHitIndex, attackShadowToken,
                out attackShadowSample, out attackShadowDispatch,
                out attackShadowPoseStatus);

            if (shadowSequenceId.IsValid)
            {
                // 이 시점은 ApplyAttackDamage 호출 직전의 dispatch 계측이다.
                // ApplyAttackDamage 내부 조건에 따라 피해가 거절될 수 있으므로 피해 성공으로 기록하지 않는다.
                RuntimeLogger.Log(
                    LogLevel.Info,
                    "Combat",
                    "NetworkCombatController",
                    "[UAS-DIAG] Legacy 피해 호출 직전 dispatch",
                    $"event=legacy-impact-dispatch, unit={attacker.Id}, " +
                    $"attackerInstance={shadowAttackerInstanceId.Value}, sequence={shadowSequenceId.Value}, " +
                    $"hit={shadowHitIndex}, targetKind={(targetIsUnit ? "unit" : "building")}, target={targetId}, " +
                    $"scheduledImpact={shadowScheduledImpactTime:F6}, dispatchTime={GetAuthoritativeServerTime():F6}, " +
                    $"aimDirection=unavailable-tracer-a, simulationFacing={attacker.Facing}");
            }

            // Apply 중 타겟 사망 이벤트가 동기적으로 다음 표시 타겟을 설치할 수 있으므로,
            // 현재 공격 회차와 비교할 표시 타겟은 Apply 직전에 고정한다.
            int displayTargetBeforeApply = _unitCombatTargets.TryGetValue(attacker.Id, out var displayBefore)
                ? displayBefore.targetId
                : -1;

            // Legacy writer가 실제로 선택한 종료 경로를 명시 결과로 받는다. HP 전후 차이를
            // observer가 추정하지 않으며, 승인된 Hit만 기존 피해·이벤트 실행 경계를 통과한다.
            AttackDamageApplyStatus writerAuthorization = UnitAttackShadowCoordinator.ResolveTimedWriterInput(
                attackShadowToken, shadowHitIndex, hasAttackShadowDispatch, attackShadowDispatch, out AttackResultKey presentationResultKey);
            PistoleerTimingDiagnostics.TokenEvent(attacker, "Dispatch", attackShadowToken.Value, shadowHitIndex,
                GetAuthoritativeServerTime(), $"due={PistoleerTimingDiagnostics.Number(attackShadowDueServerTime)} authorization={writerAuthorization}");
            AttackDamagePresentationBundleObservation presentationBundleObservation =
                _attackShadowCoordinator.ApplyTimedWriter(combat, attacker,
                    new EntityRef(targetIsUnit ? EntityKind.Unit : EntityKind.Building, targetId),
                    attackShadowToken, shadowHitIndex, writerAuthorization, presentationResultKey);
            PistoleerTimingDiagnostics.TokenEvent(attacker, "WriterResult", attackShadowToken.Value, shadowHitIndex,
                GetAuthoritativeServerTime(), $"status={presentationBundleObservation.PrimaryObservation.Status} due={PistoleerTimingDiagnostics.Number(attackShadowDueServerTime)}");
            AttackDamageObservation legacyObservation =
                presentationBundleObservation.PrimaryObservation;
            AttackDamageApplyStatus legacyResult = legacyObservation.Status;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // StreamSpirit/FoxMagician production은 아직 resolver상 Unresolved/TimerImpact이므로 공통 C3
            // 결과만으로 Animation Event 및 VFX와 같은 공격을 식별할 수 없다. Fox는 이 코루틴에 함께
            // 전달된 개발 진단 전용 ticket을 presentation revision에 결합해 FIFO 추정 없이 exact match한다.
            // ticket은 writer 입력이나 gameplay 상태로 사용하지 않는다.
            // 피해, 쿨다운, 타겟, 코루틴 순서는 전혀 변경하지 않는다.
            UnitAttackShadowObserver.RecordStreamSpiritTimerImpact(
                attacker.Id,
                attacker.Type,
                targetId,
                targetIsUnit,
                legacyResult);
            UnitAttackShadowObserver.RecordFoxMagicianTimerImpact(
                foxMagicianTimelineCorrelationTicket,
                attacker.Id,
                attacker.Type,
                targetId,
                targetIsUnit,
                legacyResult);
#endif

            UnitAttackShadowCoordinator.ResultObservation attackShadowResult = default;
            if (attackShadowToken.IsValid)
            {
                attackShadowResult = _attackShadowCoordinator.CompleteLegacyImpact(
                    attackShadowToken,
                    shadowHitIndex,
                    legacyObservation,
                    GetAuthoritativeServerTime());
                // [2026-11-23 연막탄 S-2 진단 E-L4] 연막 회피한 타격이 C2 결과 「회피」로 닫혔는지 1줄([SKILL-EVADE] EvadeResolved).
                //   진단 전용([Conditional] — 릴리스에서는 이 호출이 사라진다). 피해 · 결과 · 전송 순서는 바꾸지 않는다.
                if (legacyResult == AttackDamageApplyStatus.Evaded)
                    combat.DiagNoteEvadeResolved(
                        attacker.Id,
                        attackShadowResult.HasResult,
                        attackShadowResult.HasResult ? attackShadowResult.Result.Outcome : AttackImpactOutcome.None,
                        attackShadowResult.CompletionStatus,
                        attackShadowResult.Reason,
                        attackShadowResult.HasResult ? attackShadowResult.Result.Key : default);
                if (attackShadowResult.ShouldPublishSnapshot)
                    PublishAttackShadowPublication(attacker.Id, attackShadowResult.Publication);
                if (attackShadowResult.HasResult)
                {
                    PistoleerTimingDiagnostics.TokenEvent(attacker, "Result", attackShadowToken.Value, shadowHitIndex,
                        GetAuthoritativeServerTime(), $"outcome={attackShadowResult.Result.Outcome} impact={PistoleerTimingDiagnostics.Number(attackShadowResult.Result.ImpactServerTime)} revision={attackShadowResult.Result.ActionRevision} victim={attackShadowResult.Result.Key.VictimId} kind={attackShadowResult.Result.Key.VictimKind} effect={attackShadowResult.Result.Key.EffectKind} ordinal={attackShadowResult.Result.Key.ResultOrdinal} amount={attackShadowResult.Result.AppliedAmount} hp={attackShadowResult.Result.ResultingHp}");
                    PublishAttackShadowImpactResult(attacker.Id, attackShadowResult);
                    UnitAttackResultPresentationShadowBridge.ObserveCompletedBundleTransportResult(
                        PublishCompletedAttackPresentationBundle(
                            attacker.Id,
                            attackShadowResult,
                            presentationBundleObservation),
                        "server-completed-bundle-publish-rejected");
                }
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (hasAttackShadowDispatch)
            {
                int displayTargetAfterApply = _unitCombatTargets.TryGetValue(attacker.Id, out var displayAfter)
                    ? displayAfter.targetId
                    : -1;
                UnitAttackShadowObserver.RecordDispatch(
                    attacker.Id,
                    displayTargetBeforeApply,
                    displayTargetAfterApply,
                    new EntityRef(targetIsUnit ? EntityKind.Unit : EntityKind.Building, targetId),
                    attackShadowSample,
                    attackShadowDispatch,
                    legacyResult,
                    GetAuthoritativeServerTime());
            }
            if (attackShadowToken.IsValid)
                UnitAttackShadowObserver.RecordImpactResult(
                    attacker.Id,
                    legacyObservation,
                    attackShadowResult,
                    GetAuthoritativeServerTime());
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogTimedQueue(string stage, ulong serial, UnitData attacker, int targetId, bool targetIsUnit,
            int hit, double due, LegacyAttackToken token, AttackSequenceId sequence)
        {
            if (serial > TimedQueueDiagnosticLimit) return;
            GameLog.Dev.Info("Combat", nameof(NetworkCombatController), "[TIMED-QUEUE]",
                System.FormattableString.Invariant($"stage={stage}, serial={serial}, frame={Time.frameCount}, due={due:G17}, attacker={attacker.Id}, instance={token.AttackerInstanceId.Value}, sequence={sequence.Value}, hit={hit}, targetKind={(targetIsUnit ? "unit" : "building")}, target={targetId}"));
        }

        /// <summary>
        /// 타겟을 향한 데미지를 실행. 쿨다운 리셋 + 데미지 코루틴 시작.
        /// 애니메이션 RPC는 TickCombat의 상태 변화 감지 로직에서 별도로 전송.
        /// </summary>
        /// <param name="unit">공격하는 유닛의 데이터</param>
        /// <param name="targetId">타겟 엔티티의 Id</param>
        /// <param name="targetIsUnit">true=유닛, false=건물</param>
        /// <param name="overshoot">
        /// [축 2] 이번 Tick에서 쿨다운이 만료되며 초과 경과한 시간(초). 두 곳에서 함께 차감된다:
        ///   ① 쿨다운 리셋값(AttackCooldown - overshoot) → 다음 사이클 경계를 애니메이션 루프에 고정(드리프트 방지),
        ///   ② 각 히트 딜레이(hitTime - overshoot) → 이번 사이클 내 타격 시점 보정(50ms 격자 오차 제거).
        /// 첫 공격(OnUnitEnteredCombatHandler)처럼 T=0에 정확히 맞춘 경로는 0f로 호출한다.
        /// </param>
        private AttackPresentationScope ExecuteAttack(
            UnitData unit,
            int targetId,
            bool targetIsUnit,
            double overshoot,
            UnitActionPoseSample attackStartSample,
            bool attackStartTargetAlive,
            bool attackStartTargetValid,
            ulong foxMagicianTimelineCorrelationTicket,
            UnitAttackDeliveryRoute route, IDamageable capturedTarget)
        {
            bool useAbsoluteQueue = route == UnitAttackDeliveryRoute.TimedImpact
                && NetworkContext.RequiresCommittedCombat;
            // 1. 쿨다운 즉시 리셋 — TryFindTarget()은 쿨다운을 건드리지 않으므로 여기서 처리.
            //
            // [축 2 — 사이클 드리프트(누적 밀림) 방지]
            //   쿨다운을 전체 값(AttackCooldown)으로 그냥 리셋하면 문제가 생긴다.
            //   이번 공격은 오버슈트(50ms 격자 지연)만큼 "늦게 감지"되어 실행됐는데,
            //   여기서 전체 값 C로 리셋하면 "다음 공격 사이클의 시작점"도 그 지연만큼 뒤로 밀린다.
            //   이 밀림은 사이클마다 계속 더해지므로(o_1 + o_2 + ...) 서버 공격 사이클이
            //   클라이언트 Attack 애니메이션 루프(StartCombat 시점 T0 기준, 주기 C로 계속 회전)에서
            //   점점 벌어진다 → 장기 전투(성 공격 등)에서 수백 ms까지 어긋나는 "드리프트".
            //
            //   해결: 리셋 값에서도 오버슈트만큼 앞당긴다 → (AttackCooldown - overshoot).
            //   그러면 (감지 시점) + (C - overshoot) = (실제 만료 시점) + C 가 되어,
            //   다음 만료가 항상 애니메이션 루프 경계(T0 + k×C)에 정확히 고정된다.
            //   → 딜레이(hitTime) 차감 = "이번 사이클 내 타격 시점 보정",
            //     이 리셋 보정 = "사이클 경계를 루프에 고정" — 둘이 짝을 이뤄야 격자 오차가 누적되지 않는다.
            //   (OnUnitEnteredCombatHandler의 첫 공격은 overshoot=0f이므로 기존과 동일하게 전체 값 C로 리셋된다.)
            float committedCooldown = Mathf.Max(0f, unit.AttackCooldown - (float)overshoot);
            if (!useAbsoluteQueue) unit.AttackCooldownRemaining = committedCooldown;

            // Torrent만 사전 확보한 gameplay 예약 owner가 dispatch한다.
            // 기본 scope는 기존 Unresolved 의미이며 일반 피해 writer에는 진입하지 않는다.
            if (route == UnitAttackDeliveryRoute.TravelingWave) return default;
            if (route == UnitAttackDeliveryRoute.ServerProjectile)
            {
                _services?.GetCombatUseCase()?.RecordProjectileUnitAttackPath(unit.Type);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                RememberFoxProjectileTimelineTicket(unit, foxMagicianTimelineCorrelationTicket);
#endif
                return default;
            }

            // 신규 coordinator 활성 중에는 기존 SpearMan 일회성 A2를 휴면시킨다.
            // 기존 코드는 사용자 멀티 검증 전까지 보존하지만 두 allocator가 동시에 발급하지 않는다.
            bool traceShadowSequence = !AttackShadowCoordinatorEnabled
                && unit.Type == UnitType.SpearMan;
            AttackerInstanceId shadowAttackerInstanceId = traceShadowSequence
                ? GetOrCreateShadowAttackerInstance(unit)
                : AttackerInstanceId.None;
            AttackSequenceId shadowSequenceId = shadowAttackerInstanceId.IsValid
                ? _shadowAttackSequences.Next(shadowAttackerInstanceId)
                : AttackSequenceId.None;
            double shadowNow = traceShadowSequence ? GetAuthoritativeServerTime() : 0d;
            double shadowCommitTime = shadowNow - overshoot;
            AttackResultKey poseObservationKey = default;
            if (traceShadowSequence)
            {
                poseObservationKey = TrySchedulePoseObservation(
                    unit, targetId, targetIsUnit,
                    shadowAttackerInstanceId, shadowSequenceId,
                    shadowCommitTime, shadowNow);
            }

            LegacyAttackToken attackShadowToken = LegacyAttackToken.None;
            UnitActionSnapshot attackShadowSnapshot = null;
            UnitAttackShadowPublication admittedPublication = default;
            bool hasAdmittedPublication = false;
            if (AttackShadowCoordinatorEnabled
                && UnitAttackShadowProfileResolver.TryResolve(
                    unit.Type, out UnitAttackShadowProfile runtimeShadowProfile)
                && runtimeShadowProfile.CanRunSequencer)
            {
                AttackerInstanceId attackShadowInstance = GetOrCreateShadowAttackerInstance(unit);
                var attackShadowTarget = new AttackTargetBinding(
                    AttackTargetMode.TargetLocked,
                    new EntityRef(targetIsUnit ? EntityKind.Unit : EntityKind.Building, targetId));
                if (useAbsoluteQueue && (capturedTarget == null || !capturedTarget.IsAlive
                    || !ReferenceEquals(capturedTarget, _services.GetCombatUseCase()?.FindTargetById(targetId, targetIsUnit))))
                    return default;
                double legacyScheduledAt = GetAuthoritativeServerTime();
                UnitAttackShadowCoordinator.IntentObservation prepared
                    = _attackShadowCoordinator.PrepareLegacyAttack(
                        attackShadowInstance,
                        unit,
                        attackShadowTarget,
                        attackStartSample,
                        attackStartTargetAlive,
                        attackStartTargetValid,
                        legacyScheduledAt,
                        overshoot);
                if (prepared.ShouldPublish)
                {
                    if (useAbsoluteQueue)
                    {
                        admittedPublication = prepared.Publication;
                        hasAdmittedPublication = true;
                    }
                    else PublishAttackShadowPublication(unit.Id, prepared.Publication);
                }

                attackShadowSnapshot = prepared.Snapshot;
                if (prepared.CommittedNow)
                {
                    attackShadowToken = _attackShadowCoordinator.ScheduleLegacyAttack(
                        attackShadowInstance,
                        attackShadowTarget,
                        unit.HitFrameTimes != null ? unit.HitFrameTimes.Length : 0,
                        legacyScheduledAt,
                        out attackShadowSnapshot, capturedTarget);
                }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                UnitAttackShadowObserver.RecordIntent(
                    unit.Id,
                    unit.Type,
                    attackShadowTarget.Target,
                    attackStartSample,
                    prepared,
                    legacyScheduledAt);
                if (attackShadowToken.IsValid)
                {
                    UnitAttackShadowObserver.RecordLegacySchedule(
                        unit.Id,
                        unit.Type,
                        attackShadowToken,
                        attackShadowTarget.Target,
                        attackShadowSnapshot,
                        legacyScheduledAt);
                }
                else
                {
                    UnitAttackShadowObserver.RecordLegacyCorrelationFailure(
                        unit.Id,
                        unit.Type,
                        attackShadowTarget.Target,
                        prepared,
                        legacyScheduledAt);
                }
#endif
            }

            double[] queuedDeadlines = null;
            ulong[] queuedSerials = null;
            if (useAbsoluteQueue)
            {
                int hitCount = unit.HitFrameTimes?.Length ?? 0;
                bool validDeadlines = _committedTimedImpacts.HasAdmissionSerials(hitCount)
                    && UnitAttackShadowCoordinator.TryBuildTimedDeadlines(
                        attackShadowToken, attackShadowSnapshot, hitCount, out queuedDeadlines);
                if (!validDeadlines)
                {
                    _attackShadowCoordinator.RetireUnscheduledTimedAttack(attackShadowToken);
                    TryAbandonPoseObservation(poseObservationKey, "timed-deadline-invalid");
                    return default;
                }
                queuedSerials = new ulong[hitCount];
                for (int hit = 0; hit < hitCount; hit++)
                {
                    int queuedHit = hit;
                    double due = queuedDeadlines[hit];
                    double nominalImpact = shadowCommitTime + unit.HitFrameTimes[hit];
                    AttackSequenceId queuedSequence = attackShadowSnapshot.SequenceId;
                    ulong serial = 0;
                    if (!_committedTimedImpacts.TrySchedule(due, Time.frameCount, () =>
                        {
                            LogTimedQueue("dispatch", serial, unit, targetId, targetIsUnit, queuedHit, due,
                                attackShadowToken, queuedSequence);
                            DispatchTimedImpact(unit, targetId, targetIsUnit, shadowAttackerInstanceId,
                                shadowSequenceId, queuedHit, nominalImpact, poseObservationKey, attackShadowToken,
                                due, foxMagicianTimelineCorrelationTicket);
                        }, out serial))
                    {
                        _attackShadowCoordinator.RetireUnscheduledTimedAttack(attackShadowToken);
                        TryAbandonPoseObservation(poseObservationKey, "timed-queue-admission-failed");
                        return default;
                    }
                    queuedSerials[hit] = serial;
                }
                unit.AttackCooldownRemaining = committedCooldown;
                _attackShadowCoordinator.RetainAdmittedTimedTarget(attackShadowToken);
                if (hasAdmittedPublication) PublishAttackShadowPublication(unit.Id, admittedPublication);
                if (_combatStopped || !IsSpawned)
                {
                    _attackShadowCoordinator.RetireUnscheduledTimedAttack(attackShadowToken);
                    return default;
                }
            }
            // 2. 각 히트 프레임 시간마다 타격을 예약하여 데미지 타이밍 동기화.
            // 다중 히트도 hit frame마다 한 번만 예약하며, 선택된 경기 모드가 실행 경로를 고정한다.
            for (int hitIndex = 0; hitIndex < unit.HitFrameTimes.Length; hitIndex++)
            {
                float hitTime = unit.HitFrameTimes[hitIndex];
                // [축 2] 오버슈트(격자 만료 지연)만큼 딜레이를 앞당겨 실제 타격 시점을 보정한다.
                // 오버슈트가 hitTime보다 크면 이미 지난 것이므로 하한 0(다음 프레임 즉시 적용).
                float delay = (float)System.Math.Max(
                    0d,
                    (double)hitTime - overshoot);
                double scheduledImpactTime = shadowCommitTime + hitTime;
                double attackShadowDueServerTime = double.NaN;
                if (attackShadowToken.IsValid
                    && attackShadowSnapshot != null
                    && attackShadowSnapshot.Timeline != null
                    && hitIndex < attackShadowSnapshot.Timeline.ImpactCount)
                {
                    attackShadowDueServerTime = attackShadowSnapshot.CommitServerTime
                        + attackShadowSnapshot.Timeline.GetImpactOffset(hitIndex);
                    var timingScope = new AttackPresentationScope(attackShadowSnapshot.AttackerInstanceId,
                        attackShadowSnapshot.SequenceId, hitIndex);
                    // 予約 완료 값의 due를 복사한다. commit + nominal을 재계산하지 않는다.
                    if (_attackPresentationEpochServerTimes.TryGetValue(unit.Id, out double phaseEpoch)
                        && unit.AttackCooldown > 0 && !unit.IsHealer)
                    {
                        if (hitIndex == 0)
                            _committedAttackPhases[unit.Id] = new UnitAttackPhasePresentation
                            {
                                UnitId = unit.Id, Active = true, EpochServerTime = phaseEpoch,
                                EpochId = unchecked((ulong)System.BitConverter.DoubleToInt64Bits(phaseEpoch)),
                                Duration = unit.AttackCooldown, CommitServerTime = attackShadowSnapshot.CommitServerTime,
                                ActionRevision = attackShadowSnapshot.Revision, Scope = timingScope,
                                Hits = new AttackSourceOccurrence[unit.HitFrameTimes.Length]
                            };
                        if (_committedAttackPhases.TryGetValue(unit.Id, out var phase))
                        {
                            long occurrence = (long)System.Math.Floor((attackShadowDueServerTime - phaseEpoch) / unit.AttackCooldown);
                            phase.Hits[hitIndex] = new AttackSourceOccurrence { HitIndex = hitIndex, Loop = occurrence,
                                MarkerOffset = hitTime, MarkerServerTime = attackShadowDueServerTime,
                                ImpactServerTime = attackShadowDueServerTime };
                        }
                    }
                    PistoleerTimingDiagnostics.Register(unit, timingScope, attackShadowSnapshot.Revision, attackShadowToken.Value);
                    PistoleerTimingDiagnostics.Event(unit, "Schedule", timingScope, GetAuthoritativeServerTime(),
                        $"commit={PistoleerTimingDiagnostics.Number(attackShadowSnapshot.CommitServerTime)} due={PistoleerTimingDiagnostics.Number(attackShadowDueServerTime)} nominal={PistoleerTimingDiagnostics.Number(hitTime)} effective={PistoleerTimingDiagnostics.Number(attackShadowSnapshot.Timeline.GetImpactOffset(hitIndex))} overshoot={PistoleerTimingDiagnostics.Number(overshoot)} anchor={PistoleerTimingDiagnostics.Number(_attackPresentationEpochServerTimes.TryGetValue(unit.Id, out double timingAnchor) ? timingAnchor : double.NaN)} cooldown={PistoleerTimingDiagnostics.Number(unit.AttackCooldown)}");
                    // Reliable per-hit intent prevents fast Commit -> Impact transitions from being
                    // lost when NGO coalesces the current-state NetworkVariable. This comparison
                    // input cannot change the existing damage coroutine or its authoritative clock.
                    if (NetworkContext.ActiveCombatPipelineMode == CombatPipelineMode.PresentationShadow
                        || NetworkContext.ActiveCombatPipelineMode == CombatPipelineMode.ResultPresentation
                        || useAbsoluteQueue)
                    {
                        GameObject presentationOwner = _services.GetUnitFactory()?.GetUnitObject(unit.Id);
                        NetworkUnit presentationUnit = presentationOwner != null
                            ? presentationOwner.GetComponent<NetworkUnit>() : null;
                        presentationUnit?.PublishAttackPresentationSchedule(new AttackPresentationSchedule(
                            unit.Id, new AttackPresentationScope(attackShadowSnapshot.AttackerInstanceId,
                                attackShadowSnapshot.SequenceId, hitIndex), attackShadowSnapshot.Revision,
                            attackShadowSnapshot.Delivery, attackShadowDueServerTime,
                            attackShadowSnapshot.SimulationFacing));
                    }
                }

                if (traceShadowSequence)
                {
                    RuntimeLogger.Log(
                        LogLevel.Info,
                        "Combat",
                        "NetworkCombatController",
                        "[UAS-DIAG] 공격 타격 일정 예약",
                        $"event=attack-scheduled, unit={unit.Id}, " +
                        $"attackerInstance={shadowAttackerInstanceId.Value}, sequence={shadowSequenceId.Value}, " +
                        $"phase={UnitActionPhase.Windup}, hit={hitIndex}, " +
                        $"targetKind={(targetIsUnit ? "unit" : "building")}, target={targetId}, " +
                        $"commit={shadowCommitTime:F6}, scheduledImpact={scheduledImpactTime:F6}, " +
                        $"aimDirection=unavailable-tracer-a, simulationFacing={unit.Facing}");
                }

                if (useAbsoluteQueue)
                {
                    LogTimedQueue("enqueue", queuedSerials[hitIndex], unit, targetId, targetIsUnit, hitIndex,
                        queuedDeadlines[hitIndex], attackShadowToken, attackShadowSnapshot.SequenceId);
                    continue;
                }

                StartCoroutine(DelayedAttackDamage(
                    unit,
                    targetId,
                    targetIsUnit,
                    delay,
                    shadowAttackerInstanceId,
                    shadowSequenceId,
                    hitIndex,
                    scheduledImpactTime,
                    poseObservationKey,
                    attackShadowToken,
                    attackShadowDueServerTime,
                    foxMagicianTimelineCorrelationTicket));
            }

            return attackShadowToken.IsValid
                && attackShadowSnapshot != null
                && attackShadowSnapshot.SequenceId.IsValid
                    ? new AttackPresentationScope(
                        attackShadowToken.AttackerInstanceId,
                        attackShadowSnapshot.SequenceId,
                        0)
                    : default;
        }

        /// <summary>
        /// Legacy가 현재 유지하는 타겟을 서버 Simulation Root pose와 함께 신규 coordinator에 전달한다.
        /// 반환 상태는 진단·복제 외에는 사용하지 않으며 실패해도 공격, 쿨다운, RPC 흐름은 계속된다.
        /// </summary>
        private void ObserveAttackShadowIntent(UnitData unit, int targetId, bool targetIsUnit)
        {
            if (!AttackShadowCoordinatorEnabled || !IsServer || unit == null || unit.IsHealer) return;

            try
            {
                if (!UnitAttackShadowProfileResolver.TryResolve(
                        unit.Type, out UnitAttackShadowProfile declaredProfile))
                    return;

                EntityRef target = new EntityRef(
                    targetIsUnit ? EntityKind.Unit : EntityKind.Building,
                    targetId);
                IUnitActionPoseSource source = GetPoseSource(unit.Id);
                UnitActionPoseSample sample = default;
                bool poseCaptured = source != null
                    && source.TryCaptureUnitActionPose(target, out sample)
                    && sample.IsValid;

                if (!declaredProfile.CanRunSequencer)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    UnitAttackShadowObserver.RecordUnsupportedProfile(
                        unit.Id, unit.Type, declaredProfile, declaredProfile.Reason,
                        target, poseCaptured, sample);
#endif
                    return;
                }

                AttackerInstanceId instanceId = GetOrCreateShadowAttackerInstance(unit);
                var binding = new AttackTargetBinding(AttackTargetMode.TargetLocked, target);
                if (!instanceId.IsValid || !poseCaptured)
                    return;

                ReadTargetState(target, out bool targetValid, out bool targetAlive, out string targetState);
                if (targetState == "unobserved")
                {
                    targetValid = false;
                    targetAlive = false;
                }

                double now = GetAuthoritativeServerTime();
                UnitAttackShadowCoordinator.IntentObservation observation
                    = _attackShadowCoordinator.ObserveIntent(
                        instanceId,
                        unit,
                        binding,
                        sample,
                        targetAlive,
                        targetValid,
                        now,
                        allowCommit: false);
                if (observation.ShouldPublish)
                    PublishAttackShadowPublication(unit.Id, observation.Publication);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (observation.Status == UnitActionReducerStatus.UnsupportedDelivery)
                {
                    UnitAttackShadowObserver.RecordUnsupportedProfile(
                        unit.Id, unit.Type, observation.Profile, observation.Reason,
                        target, poseCaptured, sample);
                }
                else
                {
                    UnitAttackShadowObserver.RecordIntent(
                        unit.Id, unit.Type, target, sample, observation, now);
                }
#endif
            }
            catch (System.Exception exception)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                GameLog.Dev.Warn(
                    "Network",
                    nameof(NetworkCombatController),
                    "Tracer C 공격 의도 관측 실패",
                    $"UnitId={unit.Id}, Reason={exception.GetType().Name}");
#endif
            }
        }

        /// <summary>
        /// 현재 서버 Simulation Root pose가 Legacy 공격 시작 계약을 만족하는지 판정한다.
        /// Shadow profile 지원 여부와 무관하게 모든 비힐러 유닛에 같은 정지·5도 규칙을 적용한다.
        /// 첫 표본이나 이동/미정렬 표본은 false이며 쿨다운과 피해 예약을 전혀 소비하지 않는다.
        /// </summary>
        private bool TryPassLegacyAttackStartGate(
            UnitData unit,
            int targetId,
            bool targetIsUnit,
            out UnitActionPoseSample acceptedSample,
            out bool acceptedTargetAlive,
            out bool acceptedTargetValid)
        {
            acceptedSample = default;
            acceptedTargetAlive = false;
            acceptedTargetValid = false;
            if (unit == null || !unit.IsAlive) return false;

            // 위치·방향만 우연히 정렬된 유닛이 이동→공격 gameplay handoff 전에 피해를
            // 시작하지 못하게 한다. 서버 Root의 Action 소유권이 먼저 열려 있어야 한다.
            UnitView serverView = GetUnitView(unit.Id);
            if (serverView == null || !serverView.IsServerCombatActionReady())
                return false;

            EntityRef target = new EntityRef(
                targetIsUnit ? EntityKind.Unit : EntityKind.Building,
                targetId);
            IUnitActionPoseSource source = GetPoseSource(unit.Id);
            UnitActionPoseSample sample = default;
            bool poseCaptured = source != null
                && source.TryCaptureUnitActionPose(target, out sample)
                && sample.IsValid;

            ReadTargetState(target, out bool targetValid, out bool targetAlive, out string targetState);
            if (targetState == "unobserved")
            {
                targetValid = false;
                targetAlive = false;
            }

            if (!_attackAlignmentSamples.TryGetValue(
                    unit.Id, out AttackAlignmentSampleState alignment)
                || alignment.Target != target)
            {
                alignment = new AttackAlignmentSampleState { Target = target };
                _attackAlignmentSamples[unit.Id] = alignment;
            }

            UnitAttackStartGateResult result = UnitAttackStartGate.Evaluate(
                poseCaptured ? sample : default,
                targetAlive,
                targetValid,
                alignment.HasPreviousAttackerPosition,
                alignment.PreviousAttackerPosition);

            if (poseCaptured)
            {
                alignment.PreviousAttackerPosition = sample.AttackerPosition;
                alignment.HasPreviousAttackerPosition = true;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            UnitAttackShadowObserver.RecordProductionStartGate(
                unit.Id,
                unit.Type,
                target,
                result,
                sample);
#endif
            if (result != UnitAttackStartGateResult.Ready)
                return false;

            acceptedSample = sample;
            acceptedTargetAlive = targetAlive;
            acceptedTargetValid = targetValid;
            return true;
        }

        private void ResetAttackAlignmentSample(int unitId)
        {
            _attackAlignmentSamples.Remove(unitId);
        }

        /// <summary>
        /// ApplyAttackDamageObserved가 UnitData.Facing을 덮어쓰기 전에 서버 Root pose를 읽고
        /// 같은 LegacyAttackToken의 Shadow Impact를 평가한다.
        /// </summary>
        private bool TryDispatchAttackShadow(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            int hitIndex,
            LegacyAttackToken token,
            out UnitActionPoseSample sample,
            out UnitAttackShadowCoordinator.DispatchObservation observation,
            out AttackImpactPoseCaptureStatus captureStatus)
        {
            sample = default;
            observation = default;
            captureStatus = AttackImpactPoseCaptureStatus.InfrastructureFailure;
            if (!AttackShadowCoordinatorEnabled || !IsServer || attacker == null || !token.IsValid)
                return false;

            try
            {
                EntityRef target = new EntityRef(
                    targetIsUnit ? EntityKind.Unit : EntityKind.Building,
                    targetId);

                // 타겟이 이미 사망·제거됐다면 그 Transform으로 pose를 만들 수 없는 것이 정상이다.
                // pose adapter를 먼저 호출해 실패를 AuthorizationUnavailable로 잃지 말고,
                // 커밋된 token/hit를 TargetUnavailable Miss로 정확히 한 번 닫는다.
                ReadTargetState(
                    target,
                    out bool targetValid,
                    out bool targetAlive,
                    out string targetState);
                bool targetStateObserved = targetState == "observed";
                bool targetAvailable = targetValid && targetAlive;
                if (targetAvailable && NetworkContext.RequiresCommittedCombat)
                    targetAvailable = _attackShadowCoordinator.IsLockedTimedTargetCurrent(
                        token, _services.GetCombatUseCase()?.FindTargetById(targetId, targetIsUnit));
                captureStatus = AttackImpactPoseCaptureClassifier.Classify(
                    attacker.IsAlive,
                    targetStateObserved,
                    targetAvailable,
                    poseSourceAvailable: true,
                    captureSucceeded: true,
                    sampleValid: true,
                    infrastructureFailure: false);
                if (AttackImpactPoseCaptureClassifier.IsCanonicalUnavailableMiss(
                        captureStatus))
                {
                    AttackDamageApplyStatus unavailableStatus = captureStatus
                            == AttackImpactPoseCaptureStatus.AttackerUnavailable
                        ? AttackDamageApplyStatus.AttackerUnavailable
                        : AttackDamageApplyStatus.TargetUnavailable;
                    observation = _attackShadowCoordinator.DispatchLegacyUnavailableImpact(
                        token,
                        hitIndex,
                        unavailableStatus,
                        GetAuthoritativeServerTime());
                    if (observation.ShouldPublish)
                        PublishAttackShadowPublication(attacker.Id, observation.Publication);
                    return true;
                }

                if (captureStatus != AttackImpactPoseCaptureStatus.Captured)
                    return LogAttackImpactPoseCaptureFailure(
                        attacker.Id, target, token, hitIndex, captureStatus);

                IUnitActionPoseSource source = GetPoseSource(attacker.Id);
                if (source == null)
                {
                    captureStatus = AttackImpactPoseCaptureStatus.PoseSourceUnavailable;
                    return LogAttackImpactPoseCaptureFailure(
                        attacker.Id, target, token, hitIndex, captureStatus);
                }
                if (!source.TryCaptureUnitActionPose(target, out sample))
                {
                    captureStatus = AttackImpactPoseCaptureStatus.CaptureFailed;
                    return LogAttackImpactPoseCaptureFailure(
                        attacker.Id, target, token, hitIndex, captureStatus);
                }
                if (!sample.IsValid)
                {
                    captureStatus = AttackImpactPoseCaptureStatus.InvalidSample;
                    return LogAttackImpactPoseCaptureFailure(
                        attacker.Id, target, token, hitIndex, captureStatus);
                }

                captureStatus = AttackImpactPoseCaptureStatus.Captured;

                observation = _attackShadowCoordinator.DispatchLegacyImpact(
                    token,
                    hitIndex,
                    sample,
                    attacker.IsAlive,
                    targetAlive,
                    targetValid,
                    GetAuthoritativeServerTime());
                if (observation.ShouldPublish)
                    PublishAttackShadowPublication(attacker.Id, observation.Publication);
                return true;
            }
            catch (System.Exception exception)
            {
                captureStatus = AttackImpactPoseCaptureStatus.InfrastructureFailure;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                GameLog.Dev.Warn(
                    "Network",
                    nameof(NetworkCombatController),
                    "Tracer C 공격 Impact 관측 실패",
                    $"UnitId={attacker.Id}, Reason={exception.GetType().Name}");
#endif
                return false;
            }
        }

        private static bool LogAttackImpactPoseCaptureFailure(
            int attackerId,
            EntityRef target,
            LegacyAttackToken token,
            int hitIndex,
            AttackImpactPoseCaptureStatus status)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            GameLog.Dev.Warn(
                "Network",
                nameof(NetworkCombatController),
                "Tracer C 공격 Impact pose 획득 실패",
                $"status={status}, attackerId={attackerId}, targetKind={target.Kind}, " +
                $"targetId={target.Id}, attackerInstanceId={token.AttackerInstanceId.Value}, " +
                $"legacyAttackToken={token.Value}, hitIndex={hitIndex}");
#endif
            return false;
        }

        private void PublishAttackShadowSnapshot(int unitId, UnitActionSnapshot snapshot)
        {
            if (snapshot == null || _services == null || !IsSpawned) return;
            if (!_attackShadowCoordinator.TryCreatePublication(
                    snapshot.AttackerInstanceId, snapshot, out UnitAttackShadowPublication publication))
                return;
            PublishAttackShadowPublication(unitId, publication);
        }

        private void PublishAttackShadowPublication(
            int unitId,
            UnitAttackShadowPublication publication)
        {
            if (!publication.IsValid || _services == null || !IsSpawned) return;
            GameObject owner = _services.GetUnitFactory()?.GetUnitObject(unitId);
            NetworkUnit networkUnit = owner != null ? owner.GetComponent<NetworkUnit>() : null;
            networkUnit?.PublishAttackShadowSnapshot(publication);
        }

        private void PublishAttackShadowImpactResult(
            int unitId,
            UnitAttackShadowCoordinator.ResultObservation observation)
        {
            if (!observation.HasResult || _services == null || !IsSpawned) return;
            GameObject owner = _services.GetUnitFactory()?.GetUnitObject(unitId);
            NetworkUnit networkUnit = owner != null ? owner.GetComponent<NetworkUnit>() : null;
            networkUnit?.PublishAttackShadowImpactResult(
                observation.Result,
                observation.Delivery);
        }

        /// <summary>
        /// 서버의 한 HitIndex 피해 처리가 모두 끝난 뒤에만 완결 manifest를 Reliable 전송한다.
        /// 이 메서드는 이미 적용된 결과를 읽어 표현 입력으로 바꿀 뿐 HP/피해/RPC writer를
        /// 다시 호출하지 않는다. 공격자 NetworkObject가 곧 Despawn되더라도 패킷 소유자가
        /// 사라지지 않도록 경기 수명의 NetworkCombatController가 전송을 소유한다.
        /// </summary>
        private bool PublishCompletedAttackPresentationBundle(
            int attackerUnitId,
            UnitAttackShadowCoordinator.ResultObservation primary,
            AttackDamagePresentationBundleObservation observation)
        {
            if (!IsSpawned || !IsServer || NetworkManager == null
                || !NetworkManager.IsListening || !primary.HasResult)
                return false;
            if (!AttackPresentationBundleAssembler.TryCreate(
                    attackerUnitId, primary.Result, primary.Delivery, observation,
                    out AttackResultPresentationInput[] results)
                || !AttackPresentationBundleAssembler.TryToNetwork(
                    results, out NetworkAttackImpactShadowResult[] payload)
                || !AttackPresentationBundleAssembler.TryFromNetwork(
                    attackerUnitId, payload,
                    out AttackResultPresentationInput[] canonicalWireResults))
                return false;

            NetworkAttackPresentationBundleStatus status =
                _attackPresentationBundleClassifier.Classify(attackerUnitId, payload);
            if (status == NetworkAttackPresentationBundleStatus.Duplicate) return true;
            if (status != NetworkAttackPresentationBundleStatus.Accepted) return false;

            double serverTime = NetworkManager.ServerTime.Time;
            double localTime = UnityEngine.Time.realtimeSinceStartupAsDouble;
            UnitAttackResultPresentationShadowBridge.ObserveCompletedBundle(
                canonicalWireResults, serverTime, localTime);
            // 진단용 발행 시각은 결과/피해 데이터가 아니며, 같은 Reliable 묶음에 동봉한다.
            double publishServerTime = NetworkManager.ServerTime.Time;
            double publishLocalTime = UnityEngine.Time.realtimeSinceStartupAsDouble;
            AttackPresentationCompletedBundleClientRpc(attackerUnitId, payload,
                publishServerTime, publishLocalTime);
            return true;
        }

        [ClientRpc(Delivery = RpcDelivery.Reliable)]
        private void AttackPresentationCompletedBundleClientRpc(
            int attackerUnitId,
            NetworkAttackImpactShadowResult[] payload,
            double publishServerTime,
            double publishLocalTime)
        {
            // Host는 위 서버 발행 경계에서 이미 같은 묶음을 관찰했다. Host의 ClientRpc
            // 재수신까지 처리하면 같은 사건을 두 번 계측하므로 순수 Client만 수락한다.
            if (IsServer || NetworkManager == null || !NetworkManager.IsListening) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            double receiveLocalTime = UnityEngine.Time.realtimeSinceStartupAsDouble;
            double receiveServerTime = NetworkManager.ServerTime.Time;
            int receiveFrame = UnityEngine.Time.frameCount;
            // 이 RPC 호출 자체의 entry ticket이다. accepted decode 뒤에만 실제 key와
            // 연결하며 이전/현재 공격 context로 누락된 identity를 추측하지 않는다.
            ulong clockRpcTicket = UnitAttackShadowObserver.RecordClockRpcEntry(
                attackerUnitId, receiveLocalTime, receiveServerTime, receiveFrame);
#endif
            NetworkAttackPresentationBundleStatus status =
                _attackPresentationBundleClassifier.Classify(attackerUnitId, payload);
            if (status == NetworkAttackPresentationBundleStatus.Duplicate) return;
            if (status != NetworkAttackPresentationBundleStatus.Accepted)
            {
                UnitAttackResultPresentationShadowBridge.ReportCompletedBundleTransportFailure(
                    "client-completed-bundle-" + status);
                return;
            }
            if (!AttackPresentationBundleAssembler.TryFromNetwork(
                    attackerUnitId, payload, out AttackResultPresentationInput[] results))
            {
                UnitAttackResultPresentationShadowBridge.ReportCompletedBundleTransportFailure(
                    "client-canonical-decode-after-accept");
                return;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            UnitAttackShadowObserver.RecordCompletedBundleArrival(results,
                publishServerTime, publishLocalTime,
                receiveServerTime, receiveLocalTime, receiveFrame, clockRpcTicket);
            UnitAttackShadowObserver.RecordCompletedBundleBridgeEntry(results,
                UnityEngine.Time.realtimeSinceStartupAsDouble);
#endif
            UnitAttackResultPresentationShadowBridge.ObserveCompletedBundle(
                results,
                NetworkManager.ServerTime.Time,
                UnityEngine.Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>
        /// 적격 SpearMan 한 공격에 A1 reducer 하나를 만들고 Begin+Commit까지만 shadow 실행한다.
        /// 반환 키는 Legacy 코루틴 correlation 용도이며 유효하지 않으면 observer가 schedule되지 않았다는 뜻이다.
        /// </summary>
        private AttackResultKey TrySchedulePoseObservation(
            UnitData unit,
            int targetId,
            bool targetIsUnit,
            AttackerInstanceId attackerInstanceId,
            AttackSequenceId sequenceId,
            double commitServerTime,
            double observedServerTime)
        {
            // 서버 외 또는 SpearMan 외 경로에서는 로그조차 남기지 않아 A2 실행 횟수를 정확히 0으로 유지한다.
            if (!IsServer || unit == null || unit.Type != UnitType.SpearMan)
                return default;

            try
            {
                if (!attackerInstanceId.IsValid || !sequenceId.IsValid)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "invalid-a0-correlation");
                if (unit.HitFrameTimes == null || unit.HitFrameTimes.Length != 1)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "not-targetlocked-melee-single-hit");
                if (!IsFinite(commitServerTime) || !IsFinite(observedServerTime)
                    || commitServerTime > observedServerTime)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "invalid-server-time");

                EntityRef target = new EntityRef(targetIsUnit ? EntityKind.Unit : EntityKind.Building, targetId);
                var binding = new AttackTargetBinding(AttackTargetMode.TargetLocked, target);
                if (!binding.IsValid)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "invalid-target-binding");

                IUnitActionPoseSource source = GetPoseSource(unit.Id);
                if (source == null)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "pose-adapter-missing");
                if (!source.TryCaptureUnitActionPose(target, out UnitActionPoseSample sample) || !sample.IsValid)
                    return LogPoseScheduleSkip(unit.Id, attackerInstanceId, sequenceId, "invalid-schedule-sample");

                // Commit 입력을 만들기 전에 도메인 컬렉션의 실제 타겟 상태를 읽는다.
                // 조회 자체가 불가능하면 true를 추측하지 않고 Commit을 실행하지 않는다.
                ReadTargetState(target, out bool targetValid, out bool targetAlive, out string targetState);
                bool targetStateObserved = targetState != "unobserved";
                double hitOffset = unit.HitFrameTimes[0];
                double cooldown = unit.AttackCooldown;
                var key = new AttackResultKey(
                    attackerInstanceId, sequenceId, 0, (int)target.Kind, target.Id,
                    PoseDirectDamageEffectKind, PoseSingleDirectResultOrdinal);
                bool timelineValid = AttackTimelinePlan.TryCreate(
                    cooldown, cooldown, new[] { hitOffset }, out AttackTimelinePlan timeline);
                bool rangeValid = AttackRangeProfile.TryCreate(
                    unit.AttackRange, HexMetrics.TileHeight, out AttackRangeProfile range);
                bool factoryValid = UnitActionSequencer.TryCreateShadowCycle(
                    attackerInstanceId, unit.Id, sequenceId, out UnitActionSequencer sequencer);
                UnitActionReducerStatus begin = UnitActionReducerStatus.InvalidInput;
                UnitActionReducerStatus commit = UnitActionReducerStatus.InvalidInput;
                string commitExecutionStatus = "not-run-prerequisite-rejected";
                if (timelineValid && rangeValid && factoryValid)
                {
                    begin = sequencer.BeginAttackAlignment(
                        sequencer.Snapshot.Revision, binding, AttackDeliveryKind.MeleeContact,
                        timeline, range, sample.SimulationFacing, commitServerTime);
                    if (begin == UnitActionReducerStatus.Accepted)
                    {
                        if (targetStateObserved)
                        {
                            commit = sequencer.CommitAttack(
                                sequencer.Snapshot.Revision, binding,
                                unit.IsAlive, targetAlive, targetValid,
                                sample.TargetSquaredDistance, sample.FacingToAimYawDegrees,
                                commitServerTime, observedServerTime);
                            commitExecutionStatus = "executed";
                        }
                        else
                        {
                            commitExecutionStatus = "not-run-target-unobserved";
                        }
                    }
                }

                bool committed = commit == UnitActionReducerStatus.Accepted
                    && sequencer != null && sequencer.Snapshot.SequenceId == sequenceId;
                var observation = new PoseObservation
                {
                    Key = key,
                    AttackerId = unit.Id,
                    Sequencer = sequencer,
                    ScheduleSample = sample,
                    ScheduleServerTime = observedServerTime,
                    ScheduledImpactServerTime = commitServerTime + hitOffset,
                    TargetBinding = binding,
                    AttackRange = unit.AttackRange,
                    UsesMeleeContactRange = rangeValid && range.UsesMeleeContact,
                    MaximumDistanceWorld = rangeValid ? range.GetMaximumDistance(target.Kind) : double.NaN,
                    BeginStatus = begin,
                    CommitStatus = commit,
                    CommitExecutionStatus = commitExecutionStatus,
                    Committed = committed,
                    MarkDeadStatus = UnitActionReducerStatus.NoChange,
                    MarkDeadExecutionStatus = "not-run-attacker-alive"
                };
                AddPoseObservation(observation);
                UnitActionPhase phase = sequencer != null
                    ? sequencer.Snapshot.Phase
                    : UnitActionPhase.Idle;
                ulong revision = sequencer != null ? sequencer.Snapshot.Revision : 0UL;
                LogPose(
                    "schedule", unit.Id, attackerInstanceId, sequenceId,
                    revision, target, 0, sample, unit.AttackRange,
                    observedServerTime, phase, commit, committed ? "accepted" : "commit-rejected",
                    $"effectKind={PoseDirectDamageEffectKind}, resultOrdinal={PoseSingleDirectResultOrdinal}, scheduledImpact={observation.ScheduledImpactServerTime:F6}, rangeMode={(observation.UsesMeleeContactRange ? "fixed-contact" : "scaled-center")}, usesMeleeContact={observation.UsesMeleeContactRange}, maximumDistanceWorld={observation.MaximumDistanceWorld:F6}, beginStatus={begin}, commitStatus={commit}, commitExecutionStatus={commitExecutionStatus}, advanceStatus=not-run-schedule, evaluateStatus=not-run-schedule, targetValid={targetValid}, targetAlive={targetAlive}, targetStateObserved={targetStateObserved}, targetState={targetState}");
                return key;
            }
            catch (System.Exception exception)
            {
                LogPoseSafe($"event=skip, reason=schedule-exception, attackerId={unit.Id}, exception={exception.GetType().Name}");
                return default;
            }
        }

        /// <summary>Legacy ApplyAttackDamage 직전 pose를 같은 key의 schedule 표본과 비교한다.</summary>
        private void TryDispatchPoseObservation(AttackResultKey key)
        {
            if (!IsServer || !key.IsValid) return;
            if (!_poseObservations.TryGetValue(key, out PoseObservation observation)) return;

            try
            {
                double now = GetAuthoritativeServerTime();
                ReadTargetState(
                    observation.TargetBinding.Target,
                    out bool targetValid,
                    out bool targetAlive,
                    out string targetState);
                bool targetStateObserved = targetState != "unobserved";
                IUnitActionPoseSource source = GetPoseSource(observation.AttackerId);
                if (source == null
                    || !source.TryCaptureUnitActionPose(observation.TargetBinding.Target, out UnitActionPoseSample dispatchSample)
                    || !dispatchSample.IsValid)
                {
                    bool attackerDead = observation.AttackerDead;
                    LogPose(
                        "dispatch", observation.AttackerId, key.AttackerInstanceId, key.SequenceId,
                        observation.Sequencer != null ? observation.Sequencer.Snapshot.Revision : 0UL,
                        observation.TargetBinding.Target, 0, observation.ScheduleSample,
                        observation.AttackRange, now,
                        observation.Sequencer != null ? observation.Sequencer.Snapshot.Phase : UnitActionPhase.Idle,
                        attackerDead ? UnitActionReducerStatus.DeadTerminal : UnitActionReducerStatus.InvalidInput,
                        attackerDead ? "attacker-dead" : "invalid-dispatch-sample",
                        $"effectKind={key.EffectKind}, resultOrdinal={key.ResultOrdinal}, facingDeltaDegrees=NaN, aimDeltaDegrees=NaN, targetMoveDistanceWorld=NaN, dispatchDeltaMs={(now - observation.ScheduledImpactServerTime) * 1000d:F3}, maximumDistanceWorld={observation.MaximumDistanceWorld:F6}, beginStatus={observation.BeginStatus}, commitStatus={observation.CommitStatus}, commitExecutionStatus={observation.CommitExecutionStatus}, markDeadStatus={observation.MarkDeadStatus}, markDeadExecutionStatus={observation.MarkDeadExecutionStatus}, advanceStatus={(attackerDead ? "not-run-attacker-dead" : "not-run-invalid-pose")}, evaluateStatus={(attackerDead ? "not-run-attacker-dead" : "not-run-invalid-pose")}, targetValid={targetValid}, targetAlive={targetAlive}, targetStateObserved={targetStateObserved}, targetState={targetState}, dispatchPose=unavailable");
                    return;
                }

                string advanceStatus = observation.AttackerDead
                    ? "not-run-attacker-dead"
                    : observation.Committed
                    ? "not-run"
                    : "not-run-commit-rejected";
                string evaluateStatus = observation.AttackerDead
                    ? "not-run-attacker-dead"
                    : observation.Committed
                    ? "not-run"
                    : "not-run-commit-rejected";
                UnitActionReducerStatus evaluate = observation.AttackerDead
                    ? UnitActionReducerStatus.DeadTerminal
                    : UnitActionReducerStatus.InvalidInput;
                if (!observation.AttackerDead && observation.Committed && observation.Sequencer != null)
                {
                    UnitActionReducerStatus advance = observation.Sequencer.Advance(
                        observation.Sequencer.Snapshot.Revision, now);
                    advanceStatus = advance.ToString();
                    if (advance == UnitActionReducerStatus.Accepted && targetState != "unobserved")
                    {
                        evaluate = observation.Sequencer.EvaluateImpact(
                            observation.Sequencer.Snapshot.Revision, 0,
                            PoseDirectDamageEffectKind, PoseSingleDirectResultOrdinal,
                            observation.TargetBinding, targetAlive, targetValid,
                            dispatchSample.TargetSquaredDistance, dispatchSample.FacingToAimYawDegrees,
                            dispatchSample.TargetAimDirection, now, out ImpactAuthorization authorization);
                        evaluateStatus = evaluate == UnitActionReducerStatus.Accepted
                            && !authorization.Key.Equals(key)
                            ? "ScopeMismatch-canonical-key"
                            : evaluate.ToString();
                    }
                    else if (targetState == "unobserved")
                    {
                        evaluateStatus = "not-run-target-unobserved";
                    }
                    else
                    {
                        evaluateStatus = "not-run-advance-rejected";
                    }
                }

                double facingDelta = UnitActionPoseSample.GetYawDegrees(
                    observation.ScheduleSample.SimulationFacing, dispatchSample.SimulationFacing);
                double aimDelta = UnitActionPoseSample.GetYawDegrees(
                    observation.ScheduleSample.TargetAimDirection, dispatchSample.TargetAimDirection);
                double targetDeltaX = dispatchSample.TargetPosition.X - observation.ScheduleSample.TargetPosition.X;
                double targetDeltaZ = dispatchSample.TargetPosition.Z - observation.ScheduleSample.TargetPosition.Z;
                double targetMoveDistance = System.Math.Sqrt(targetDeltaX * targetDeltaX + targetDeltaZ * targetDeltaZ);
                double dispatchDeltaMs = (now - observation.ScheduledImpactServerTime) * 1000d;
                UnitActionPhase phase = observation.Sequencer != null
                    ? observation.Sequencer.Snapshot.Phase
                    : UnitActionPhase.Idle;
                ulong revision = observation.Sequencer != null
                    ? observation.Sequencer.Snapshot.Revision
                    : 0UL;
                LogPose(
                    "dispatch", observation.AttackerId,
                    key.AttackerInstanceId, key.SequenceId, revision,
                    observation.TargetBinding.Target, 0, dispatchSample, observation.AttackRange,
                    now, phase, evaluate,
                    observation.AttackerDead
                        ? "attacker-dead"
                        : observation.Committed ? "observed" : "commit-rejected-observed",
                    $"effectKind={key.EffectKind}, resultOrdinal={key.ResultOrdinal}, facingDeltaDegrees={facingDelta:F3}, aimDeltaDegrees={aimDelta:F3}, targetMoveDistanceWorld={targetMoveDistance:F6}, dispatchDeltaMs={dispatchDeltaMs:F3}, rangeMode={(observation.UsesMeleeContactRange ? "fixed-contact" : "scaled-center")}, usesMeleeContact={observation.UsesMeleeContactRange}, maximumDistanceWorld={observation.MaximumDistanceWorld:F6}, beginStatus={observation.BeginStatus}, commitStatus={observation.CommitStatus}, commitExecutionStatus={observation.CommitExecutionStatus}, markDeadStatus={observation.MarkDeadStatus}, markDeadExecutionStatus={observation.MarkDeadExecutionStatus}, advanceStatus={advanceStatus}, evaluateStatus={evaluateStatus}, targetValid={targetValid}, targetAlive={targetAlive}, targetStateObserved={targetStateObserved}, targetState={targetState}");
            }
            catch (System.Exception exception)
            {
                LogPoseSafe($"event=skip, reason=dispatch-exception, attackerInstanceId={key.AttackerInstanceId.Value}, sequenceId={key.SequenceId.Value}, exception={exception.GetType().Name}");
            }
            finally
            {
                _poseObservations.Remove(key);
            }
        }

        private IUnitActionPoseSource GetPoseSource(int unitId)
        {
            if (unitId < 0 || _services == null) return null;
            GameObject owner = _services.GetUnitFactory()?.GetUnitObject(unitId);
            if (owner == null)
            {
                _poseAdapters.Remove(unitId);
                return null;
            }

            if (_poseAdapters.TryGetValue(unitId, out PoseAdapterCacheEntry cached)
                && cached.Owner == owner && cached.Component != null && cached.Source != null)
                return cached.Source;

            // Unity의 GetComponent<T>()는 T가 Component여야 하므로 interface generic 호출 대신
            // MonoBehaviour 배열을 한 번 훑고 interface 구현자를 찾는다. 이후 hot path는 위 cache를 사용한다.
            MonoBehaviour[] components = owner.GetComponents<MonoBehaviour>();
            for (int index = 0; index < components.Length; index++)
            {
                MonoBehaviour component = components[index];
                if (component is IUnitActionPoseSource source)
                {
                    _poseAdapters[unitId] = new PoseAdapterCacheEntry
                    {
                        Owner = owner,
                        Component = component,
                        Source = source
                    };
                    return source;
                }
            }

            _poseAdapters.Remove(unitId);
            return null;
        }

        /// <summary>피해 판정 함수를 호출하지 않고 도메인 컬렉션에서 타겟 존재와 생존을 분리해 읽는다.</summary>
        private void ReadTargetState(
            EntityRef target,
            out bool targetValid,
            out bool targetAlive,
            out string targetState)
        {
            targetValid = false;
            targetAlive = false;
            targetState = "unobserved";
            if (_services == null || !target.IsValid) return;

            if (target.Kind == EntityKind.Unit)
            {
                UnitSpawnUseCase spawn = _services.GetUnitSpawn();
                if (spawn == null) return;
                targetState = "observed";
                targetValid = spawn.Units.TryGetValue(target.Id, out UnitData unit) && unit != null;
                targetAlive = targetValid && unit.IsAlive;
                return;
            }

            BuildingPlacementUseCase placement = _services.GetBuildingPlacement();
            if (placement == null) return;
            targetState = "observed";
            targetValid = placement.Buildings.TryGetValue(target.Id, out BuildingData building)
                && building != null;
            targetAlive = targetValid && building.IsAlive;
        }

        private void AddPoseObservation(PoseObservation observation)
        {
            // 완료된 key도 queue에는 순서 표식으로 남을 수 있으므로 Dictionary 개수가 아니라
            // queue 자체를 제한한다. 그래야 정상 dispatch가 계속되는 장기 경기에서도 메모리가 bounded다.
            while (_poseObservationOrder.Count >= MaximumPoseObservationCount)
            {
                AttackResultKey oldest = _poseObservationOrder.Dequeue();
                // 정상 dispatch가 이미 Dictionary에서 제거한 stale queue 표식은 조용히 버린다.
                // 아직 pending인 실제 observation을 용량 때문에 제거할 때는 상관관계가 사라진
                // 이유를 canonical full key와 함께 반드시 terminal skip으로 남긴다.
                if (_poseObservations.TryGetValue(oldest, out PoseObservation evicted))
                {
                    LogPoseTerminalSkip(oldest, evicted, "capacity-evicted");
                    _poseObservations.Remove(oldest);
                }
            }

            _poseObservations[observation.Key] = observation;
            _poseObservationOrder.Enqueue(observation.Key);
        }

        private void TryAbandonPoseObservation(AttackResultKey key, string reason)
        {
            if (!key.IsValid
                || !_poseObservations.TryGetValue(key, out PoseObservation observation))
                return;

            LogPoseTerminalSkip(key, observation, reason);
            _poseObservations.Remove(key);
        }

        private static void LogPoseTerminalSkip(
            AttackResultKey key,
            PoseObservation observation,
            string reason)
        {
            LogPoseSafe(
                $"event=skip, reason={reason}, attackerId={observation.AttackerId}, " +
                $"attackerInstanceId={key.AttackerInstanceId.Value}, sequenceId={key.SequenceId.Value}, " +
                $"hitIndex={key.HitIndex}, targetKind={(EntityKind)key.VictimKind}, targetId={key.VictimId}, " +
                $"effectKind={key.EffectKind}, resultOrdinal={key.ResultOrdinal}");
        }

        private void MarkPoseObservationsDead(AttackerInstanceId attackerInstanceId)
        {
            if (!attackerInstanceId.IsValid || _poseObservations.Count == 0) return;

            // 값은 reference type이므로 Dictionary 열거 중 key를 추가·삭제하지 않고도
            // pending observation의 reducer만 Dead terminal로 전환할 수 있다.
            foreach (PoseObservation observation in _poseObservations.Values)
            {
                if (observation.Key.AttackerInstanceId != attackerInstanceId) continue;

                observation.AttackerDead = true;
                if (observation.Sequencer == null)
                {
                    observation.MarkDeadStatus = UnitActionReducerStatus.InvalidInput;
                    observation.MarkDeadExecutionStatus = "not-run-sequencer-missing";
                    continue;
                }

                try
                {
                    observation.MarkDeadStatus = observation.Sequencer.MarkDead(
                        observation.Sequencer.Snapshot.Revision);
                    observation.MarkDeadExecutionStatus = "executed";
                }
                catch (System.Exception exception)
                {
                    // 진단 observer 예외가 기존 사망·피해 경로를 막아서는 안 된다.
                    observation.MarkDeadStatus = UnitActionReducerStatus.InvalidInput;
                    observation.MarkDeadExecutionStatus = $"exception-{exception.GetType().Name}";
                }
            }
        }

        private AttackResultKey LogPoseScheduleSkip(
            int attackerId,
            AttackerInstanceId instanceId,
            AttackSequenceId sequenceId,
            string reason)
        {
            LogPoseSafe($"event=skip, reason={reason}, attackerId={attackerId}, attackerInstanceId={instanceId.Value}, sequenceId={sequenceId.Value}");
            return default;
        }

        private void LogPose(
            string eventName,
            int attackerId,
            AttackerInstanceId instanceId,
            AttackSequenceId sequenceId,
            ulong revision,
            EntityRef target,
            int hitIndex,
            UnitActionPoseSample sample,
            float attackRange,
            double serverTime,
            UnitActionPhase phase,
            UnitActionReducerStatus status,
            string reason,
            string extra)
        {
            double distance = System.Math.Sqrt(sample.TargetSquaredDistance);
            string desiredDirection = sample.HasDesiredMoveDirection
                ? $"({sample.DesiredMoveDirection.X:F4},{sample.DesiredMoveDirection.Z:F4})"
                : "none";
            LogPoseSafe(
                $"event={eventName}, serverTime={serverTime:F6}, attackerId={attackerId}, attackerInstanceId={instanceId.Value}, sequenceId={sequenceId.Value}, revision={revision}, " +
                $"targetKind={target.Kind}, targetId={target.Id}, delivery={AttackDeliveryKind.MeleeContact}, hitIndex={hitIndex}, " +
                $"attackerPositionXZ=({sample.AttackerPosition.X:F4},{sample.AttackerPosition.Z:F4}), currentFacingXZ=({sample.SimulationFacing.X:F4},{sample.SimulationFacing.Z:F4}), " +
                $"targetPositionXZ=({sample.TargetPosition.X:F4},{sample.TargetPosition.Z:F4}), targetAimDirectionXZ=({sample.TargetAimDirection.X:F4},{sample.TargetAimDirection.Z:F4}), hasDesiredMoveDirection={sample.HasDesiredMoveDirection}, desiredMoveDirectionXZ={desiredDirection}, " +
                $"yawErrorDegrees={sample.FacingToAimYawDegrees:F3}, distanceWorld={distance:F6}, attackRangeStat={attackRange:F4}, phase={phase}, reducerStatus={status}, reason={reason}, {extra}");
        }

        private static void LogPoseSafe(string details)
        {
            try
            {
                RuntimeLogger.Log(
                    LogLevel.Info, "Combat", "NetworkCombatController",
                    "[UAS-POSE] server pose observer", details);
            }
            catch (System.Exception)
            {
                // 진단 writer 실패는 Legacy 공격을 막아서는 안 된다.
            }
        }

        private static bool IsFinite(double value)
            => !double.IsNaN(value) && !double.IsInfinity(value);

        private AttackPresentationScope AllocateNativeAttackScope(UnitData unit)
        {
            AttackerInstanceId instance = GetOrCreateShadowAttackerInstance(unit);
            return _shadowAttackSequences.TryNext(instance, out AttackSequenceId sequence)
                ? new AttackPresentationScope(instance, sequence, 0)
                : default;
        }

        /// <summary>
        /// UnitData 참조에 대응하는 서버 공격 생성 개체 식별자를 반환한다.
        /// 처음 관측한 참조에만 새 번호를 발급하고, 공격 회차·결과 키와 네트워크 표현 scope에 사용한다.
        /// 같은 일반 유닛 Id가 재사용돼도 이전 생성 개체의 공격과 구분한다.
        /// </summary>
        private AttackerInstanceId GetOrCreateShadowAttackerInstance(UnitData unit)
        {
            if (_shadowAttackerInstances.TryGetValue(unit, out AttackerInstanceId existing))
                return existing;

            if (_lastShadowAttackerInstanceValue == ulong.MaxValue)
                return AttackerInstanceId.None;

            var created = new AttackerInstanceId(++_lastShadowAttackerInstanceValue);
            _shadowAttackerInstances.Add(unit, created);
            return created;
        }

        /// <summary>
        /// 서버 공격 예약·Impact 판정·표현 및 진단의 기준 시각을 반환한다.
        /// Editor fixture 시계가 있으면 우선하고, 그 외에는 실행 중인 NGO 서버 시각을 사용한다.
        /// 네트워크가 아직 시작되지 않은 경우에는 Unity 실행 시간을 사용한다.
        /// </summary>
        private double GetAuthoritativeServerTime()
        {
#if UNITY_EDITOR
            if (_attackPresentationFixtureClock != null) return _attackPresentationFixtureClock();
#endif
            return NetworkManager != null && NetworkManager.IsListening
                ? NetworkManager.ServerTime.Time
                : Time.timeAsDouble;
        }

#if UNITY_EDITOR
        private System.Func<double> _attackPresentationFixtureClock;
#endif

        private void ObservePresentationEpoch(int id, string reason, string action, double epoch)
        {
            PistoleerTimingDiagnostics.Event(GetUnitView(id)?.UnitData, "EpochLifetime", default,
                GetAuthoritativeServerTime(), $"reason={reason} action={action} epoch={unchecked((ulong)System.BitConverter.DoubleToInt64Bits(epoch))} epochTime={PistoleerTimingDiagnostics.Number(epoch)}");
        }

        private void RemovePresentationEpoch(int id, string reason)
        {
            if (_attackPresentationEpochServerTimes.TryGetValue(id, out double epoch))
                ObservePresentationEpoch(id, reason, "remove", epoch);
            _attackPresentationEpochServerTimes.Remove(id);
        }

        private void CloseLogicalPresentationEpoch(int id, string reason)
        {
            var view = GetUnitView(id);
            var network = view != null ? view.GetComponent<NetworkUnit>() : null;
            network?.CloseLogicalAttackScope();
            if (network != null && network.TryGetLiveNativeAttackEpoch(out double epoch))
                ObservePresentationEpoch(id, reason, "keep-native", epoch);
            else RemovePresentationEpoch(id, reason);
        }

        private void RetireLogicalCombatPresentation(int id)
        {
            _committedAttackPhases.Remove(id);
            _unitCombatTargets.Remove(id);
            _combatAnimationSent.Remove(id);
            _attackPresentationRestartPending.Remove(id);
            CloseLogicalPresentationEpoch(id, "tick-no-active-target");
            _completedAttackEntryReceipts.Remove(id);
        }

        // ====================================================================
        // 이벤트 핸들러 (서버 전용)
        // ====================================================================

        /// <summary>
        /// 서버 UnitView가 Walk(이동) 애니메이션을 시작했을 때 호출되는 핸들러.
        ///
        /// 하는 일 두 가지:
        ///   1) SetUnitAnimState(unitId, Walk) — 애니메이션 상태를 Walk로 레벨 동기화하여
        ///      모든 클라이언트가 Walk 애니메이션을 재생하도록 한다.
        ///   2) _combatAnimationSent.Remove(unitId) — 전투 애니메이션 재전송 가드를 해제.
        ///
        /// [핵심 — 왜 여기서 가드를 해제하는가 (초급자용 상세 설명)]
        ///   서버 UnitView의 전투 루프는 매 프레임 돌면서, 타겟이 사망해 교체되는 "찰나의 순간"에
        ///   사거리 내 적을 못 본 것으로 착각하고 Walk 경로로 잠깐 빠질 수 있다.
        ///   그 순간 OnUnitWalkStarted가 발행되고, 그 결과 애니메이션 상태가 Walk로 동기화되어
        ///   "클라이언트 애니메이터는 Attack 루프를 벗어나 Walk로 전환"된다.
        ///
        ///   문제는 서버의 전투 판정(TickCombat, 50ms 격자)은 같은 기간 사거리 내 "다른 적"을
        ///   계속 발견하기 때문에 StopCombat을 보내지 않는다는 점이다.
        ///   → StopCombat이 안 나가면 _combatAnimationSent에 이 유닛이 그대로 남는다.
        ///   → 이후 전투에 다시 진입(OnUnitEnteredCombatHandler)할 때
        ///     `_combatAnimationSent.Contains(unitId)` 가드에 걸려 StartCombatClientRpc가
        ///     재전송되지 않는다.
        ///   → 서버는 계속 공격(데미지 정상)하는데, 클라이언트만 Walk 애니메이션에 갇혀
        ///     화면에서 공격 모션 없이 굳어 보이는 버그가 발생한다(유닛 62 사례, 75초 지속).
        ///
        ///   Walk 상태로 전환되는 이 시점은 "클라이언트 애니메이터가 Attack 루프를 벗어난다"는 것을
        ///   서버가 알 수 있는 유일한 지점이다. 바로 이 지점에서 재전송 가드를 풀어두면,
        ///   다음 전투 재진입 시 StartCombatClientRpc가 반드시 다시 전송되어
        ///   클라이언트가 Attack 루프로 정확히 복귀한다.
        ///
        /// [부작용 없음]
        ///   비전투 유닛의 일반 이동에서도 이 핸들러가 호출되지만, 그 유닛은 애초에
        ///   _combatAnimationSent에 없으므로 Remove는 아무 일도 하지 않는(no-op) 안전한 호출이다.
        ///
        /// [_unitCombatTargets는 건드리지 않는다]
        ///   서버 전투 로직(타겟 추적)은 그대로 두고, 오직 애니메이션 재전송 가드만 해제한다.
        ///   서버 데미지 흐름에는 어떤 영향도 주지 않는다.
        ///
        /// [재진입 표현과 실제 공격 시작의 분리]
        ///   OnUnitEnteredCombatHandler는 provisional Attack 표현과 타겟 전달을 준비한다.
        ///   실제 ExecuteAttack은 TickCombat의 정지·정렬 gate와 표현 timeline 확인 뒤 실행한다.
        ///   이미 진행 중인 Attack은 커밋 RPC에서 재시작하지 않는다.
        /// </summary>
        /// <param name="unitId">Walk를 시작한 유닛의 Id</param>
        private void OnUnitWalkStartedHandler(int unitId)
        {
            // 1) [Phase 2] 애니메이션 상태를 Walk로 설정(레벨 동기화).
            //    클라이언트는 값 변경(OnValueChanged) 및 스폰 시 현재 값을 자동 적용하므로
            //    엣지 트리거 Walk RPC와 달리 스폰 레이스로 신호가 유실될 수 없다.
            ApplyMovementAnimationState(unitId);

            // 2) 전투 애니메이션 재전송 가드 해제 — 유지.
            //    _combatAnimationSent는 "애니메이션"이 아니라 OnUnitEnteredCombatHandler의
            //    ExecuteAttack(데미지 재발화)과 StartCombatClientRpc(타겟 전달) 재전송을 게이팅하는
            //    "기능" 가드다. 전투 이탈(Walk) 시 해제해야 다음 전투 재진입에서 첫 공격이 재실행된다.
            //    (Phase 2의 애니메이션 레벨 동기화와는 별개의 목적이므로 그대로 둔다.)
            _combatAnimationSent.Remove(unitId);
            _attackPresentationRestartPending.Remove(unitId);
            _completedAttackEntryReceipts.Remove(unitId);
            ResetAttackAlignmentSample(unitId);
        }

        /// <summary>
        /// 힐러(BloomFairy) 힐 시전 시작 이벤트 핸들러(서버 전용).
        /// 힐 전용 회차·시각·active snapshot을 복제한다. 일반 Attack scalar 정책은 유지한다.
        /// 데미지/타겟 RPC는 전송하지 않는다(힐러는 적 공격 흐름과 분리 — 규칙 28 확장).
        /// 회복 자체는 서버 TickTimedEffects가 처리하고 HP는 NetworkHealthSync가 동기화한다.
        /// </summary>
        /// <param name="unitId">힐 시전을 시작한 힐러 유닛의 Id.</param>
        private void OnUnitHealCastStartedHandler(UnitHealCastPresentation state)
        {
            if (!IsSpawned || !IsServer || _combatStopped || _services == null) return;
            GameObject obj = _services.GetUnitFactory()?.GetUnitObject(state.UnitId);
            if (obj == null) return;
            UnitView view = obj.GetComponent<UnitView>();
            if (view == null || view.Data == null || !view.Data.IsHealer
                || view.HealPresentation.Lifetime != state.Lifetime) return;
            state.Priority = _frozenAnimationUnits.Contains(state.UnitId) ? (byte)3
                : _heldMovementUnits.Contains(state.UnitId) ? (byte)4 : (byte)1;
            obj.GetComponent<NetworkUnit>()?.PublishHealCast(state);
        }

        /// <summary>
        /// [스킬 - 빙결] 서버 이동 코루틴이 빙결 진입/해제를 알릴 때 호출(서버 전용).
        /// 빙결이면 애니메이션 상태를 Frozen(걷기 정지)으로, 해제면 Walk(걷기 재개)로 레벨 동기화한다.
        /// 순수 클라이언트는 이 값을 받아 걷기 애니메이션을 멈추거나(제자리걸음 제거) 재개한다.
        /// 호스트(서버)는 UnitView가 Animator.speed를 직접 제어하므로 별도 처리가 필요 없다.
        /// </summary>
        /// <param name="e">(유닛 Id, 빙결 여부).</param>
        private void OnUnitFreezeChangedHandler(UnitFreezeChangedEvent e)
        {
            if (e.Frozen)
                _frozenAnimationUnits.Add(e.UnitId);
            else
                _frozenAnimationUnits.Remove(e.UnitId);

            ApplyMovementAnimationState(e.UnitId);
        }

        private void OnUnitMovementHeldChangedHandler(UnitMovementHeldChangedEvent e)
        {
            if (e.Held)
                _heldMovementUnits.Add(e.UnitId);
            else
                _heldMovementUnits.Remove(e.UnitId);

            ApplyMovementAnimationState(e.UnitId);
        }

        private void ApplyMovementAnimationState(int unitId)
        {
            UnitAnimState state = _frozenAnimationUnits.Contains(unitId)
                ? UnitAnimState.Frozen
                : _heldMovementUnits.Contains(unitId)
                    ? UnitAnimState.Held
                    : UnitAnimState.Walk;
            SetUnitAnimState(unitId, state);
        }

        /// <summary>
        /// 게임 종료(승패 확정) 이벤트 핸들러(서버 전용). 서버 전투 틱을 멈춘다.
        ///
        /// [무엇을 하는가]
        ///   1) _combatStopped 를 true 로 세워 다음 Update() 부터 TickCombat 이 실행되지 않게 한다.
        ///   2) StopAllCoroutines() 로 이미 떠 있는 데미지 지연 코루틴을 정리한다.
        ///
        /// [왜 구독을 끊지 않고 플래그를 쓰는가 — 초급 개발자용 설명]
        ///   GameEndUseCase 는 OnBuildingDied 를 처리하는 도중에 그 자리에서 곧바로 OnGameEnd 를 발행한다.
        ///   즉 이 핸들러는 "OnBuildingDied 를 모든 구독자에게 전달하는 작업이 아직 끝나기 전에" 실행된다.
        ///   그 안에서 우리 자신의 OnBuildingDied 구독을 해제해 버리면, 전달 도중에 구독자 목록을 바꾸는 셈이 된다.
        ///   구독 순서에 따라서는 게임을 끝낸 바로 그 성(Castle) 파괴의 EntityDiedClientRpc 가 영영 전송되지 않아
        ///   클라이언트 화면에 성이 그대로 남고 클라이언트 쪽 게임 종료 판정도 발동하지 않을 수 있다.
        ///   구독 순서는 설계로 보장된 것이 아니므로, 그 순서에 정합성을 의존시키지 않는다.
        ///   → "틱만 멈추고 구독은 그대로 유지" 하는 플래그 방식이 의도에도 정확히 맞는다.
        ///
        /// [StopAllCoroutines 의 사정거리]
        ///   현재 이 컴포넌트가 시작하는 코루틴은 DelayedAttackDamage 하나뿐이라(StartCoroutine 호출 지점 1곳)
        ///   다른 기능까지 함께 멈출 위험이 없다.
        ///   ⚠️ 앞으로 이 컴포넌트에 다른 코루틴이 추가되면 그것도 함께 멈춘다는 전제를 기억할 것.
        ///   그리고 이것은 "정확성" 이 아니라 "군더더기 제거" 다 — 잔여 코루틴이 유닛을 죽여도
        ///   OnUnitDied 진입부의 IsSpawned 가드가 이미 늦은 전파를 막아 주기 때문이다.
        ///   부작용은 게임 종료 순간 공중에 떠 있던 마지막 타격이 적용되지 않는 것뿐인데,
        ///   승패는 이미 확정이고 화면은 결과 팝업에 가려져 있어 관측 가능한 차이가 없다.
        ///
        /// [두 번 들어와도 안전하다]
        ///   서버에서 OnGameEnd 가 발행되는 경로는 정상 종료와 멀티 포기 두 가지이고 서로 다른 플래그로 관리된다.
        ///   두 번 들어오더라도 플래그를 true 로 세우는 동작과 코루틴 정지는 모두 멱등이므로 무해하다.
        ///   → 별도의 중복 방지 상태를 새로 만들지 않는다.
        /// </summary>
        /// <param name="e">게임 종료 이벤트(승리 팀). 승리 팀은 이 자리에서 사용하지 않는다.</param>
        private void OnGameEndHandler(GameEndEvent e)
        {
            _combatStopped = true;
            _committedTimedImpacts.Clear();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_refactoringEndReceipted)
            {
                _refactoringEndReceipted = true;
                GameLog.Dev.Info("Network", nameof(NetworkCombatController), "[REFACTOR-VERIFY]",
                    $"Generation=refactor-verify-v1, Case=END, Status=EVIDENCE, Event=stopped, Targets={_unitCombatTargets.Count}, Frame={Time.frameCount}");
            }
#endif
            _services?.GetCombatUseCase()?.CloseTorrentLaunches("game-end");
            // [2026-10-20] 게임 종료 직전에 발사된 투사체가 종료 뒤에 피해를 주지 않게 닫는다(테스트 M-3).
            _services?.GetCombatUseCase()?.CloseProjectiles("game-end");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            UnitMovementAuthorityObserver.MarkGameplayEnded();
#endif

            // 이미 예약된 데미지 지연 코루틴 정리(위 요약 참조).
            StopAllCoroutines();

            // [개발] 게임당 1회, 상태 전이 시점에만 남는 줄이라 고빈도 로깅에 해당하지 않는다.
            //   NetworkGameEndController 의 "게임 종료 감지" 는 결과 전파라는 다른 사건이고,
            //   이 줄은 전투 틱 정지라는 별개 사건이다(이 사건을 기록하는 곳은 여기뿐).
            //   승리 팀은 이미 NetworkGameEndController 가 WinnerTeam= 으로 남기고 있어 덧붙이지 않는다.
            GameLog.Dev.Info("Network", nameof(NetworkCombatController),
                             "게임 종료 — 전투 틱 정지");
        }

        /// <summary>
        /// [Phase 2] 유닛 Id로 같은 GameObject의 NetworkUnit을 찾아 애니메이션 상태를 설정한다(서버 전용).
        /// 실제 NetworkVariable 쓰기는 NetworkUnit.SetAnimState가 담당한다(NGO 허용 위치=Infrastructure).
        /// 팩토리 조회 → GetComponent&lt;NetworkUnit&gt;() 패턴은 OnUnitDied의 Despawn 경로와 동일한 관례.
        /// </summary>
        /// <param name="unitId">상태를 설정할 유닛의 Id.</param>
        /// <param name="state">설정할 애니메이션 상태(Walk / Attack).</param>
        private void SetUnitAnimState(int unitId, UnitAnimState state)
        {
            // 이 오브젝트가 아직 네트워크에 살아 있을 때만 진행한다.
            //
            // ── 왜 여기 한 곳에 두는가 (초급 개발자용 설명) ────────────────────
            //   이 메서드는 호출 지점이 5곳이다:
            //     OnUnitWalkStartedHandler / OnUnitHealCastStartedHandler / OnUnitFreezeChangedHandler /
            //     TickCombat / OnUnitEnteredCombatHandler
            //   이 메서드가 하는 일은 NetworkUnit.SetAnimState 를 통한 NetworkVariable 쓰기이고,
            //   NetworkVariable 쓰기도 RPC 와 마찬가지로 "네트워크가 살아 있을 때"를 전제한다.
            //   가드를 5곳에 각각 넣으면 같은 조건이 흩어져 한 곳만 빠뜨리기 쉬우므로
            //   길목인 이 자리 한 곳에서 막는다.
            //
            //   이유 자체는 Update() 진입부 가드와 같다 — Update() 위의 상세 주석 참조.
            //   (요약: IsServer 는 "내가 서버 역할인가" 이지 "이 오브젝트가 아직 살아 있는가" 가 아니다.
            //    위험 구간은 NetworkManager.Shutdown() 과 디스폰 사이이며 실기 로그 실측 27ms 다.)
            //
            //   ⚠️ 이 세 애니메이션 경로는 "오류가 확인된 수정"이 아니라 "같은 구간을 같은 방식으로 막는 예방"이다.
            //      디스폰 이후 NetworkVariable 쓰기가 RPC 와 똑같이 오류를 내는지는 확정하지 못했다.
            //      정상 구간에서는 IsSpawned 가 참이므로 동작이 달라지지 않는다.
            if (!IsSpawned) return;

            if (_services == null) return;

            IUnitFactory unitFactory = _services.GetUnitFactory();
            GameObject unitObj = unitFactory != null ? unitFactory.GetUnitObject(unitId) : null;
            if (unitObj == null) return;

            NetworkUnit networkUnit = unitObj.GetComponent<NetworkUnit>();
            if (networkUnit != null)
                networkUnit.SetAnimState(state);

            // NetworkUnit의 상태 콜백은 순수 클라이언트 전용이다. 호스트는 정렬 대기 동안
            // 이동 코루틴이 멈췄는데 Walk가 계속 재생되는 제자리걸음을 막기 위해 Held만
            // 로컬 UnitView에 직접 적용한다. Attack은 StartCombatClientRpc가 같은 커밋 경계에서,
            // Walk는 기존 이동 코루틴이 각각 담당하므로 여기서 중복 재생하지 않는다.
            if (state == UnitAnimState.Held)
                unitObj.GetComponent<UnitView>()?.HoldMovementAnimation();
        }

        /// <summary>
        /// MoveAlongPath에서 적을 처음 감지했을 때 호출.
        /// TickCombat 인터벌(최대 50ms)을 기다리지 않고 타겟 후보와 Held 상태를 등록한다.
        ///
        /// 실제 Attack 상태, StartCombatClientRpc와 ExecuteAttack은 서버 pose가 정지했고
        /// 타겟 방향 5도 안에 들어온 TickCombat의 단일 경계에서만 시작한다.
        /// </summary>
        private void OnUnitEnteredCombatHandler(UnitEnteredCombatEvent e)
        {
            // 이 오브젝트가 아직 네트워크에 살아 있고 서버일 때만 진행한다.
            //   이 핸들러도 ChangeTargetClientRpc와 NetworkVariable을 쓸 수 있으므로
            //   Update() 진입부와 같은 spawn/server 생명주기 가드를 사용한다.
            //   (요약: IsServer 는 "내가 서버 역할인가" 이지 "이 오브젝트가 아직 살아 있는가" 가 아니다.
            //    위험 구간은 NetworkManager.Shutdown() 과 디스폰 사이이며 실기 로그 실측 27ms 다.)
            //
            //   ⚠️ IsServer 조건이 새로 붙지만 동작은 달라지지 않는다 — 이 이벤트 구독은 OnNetworkSpawn 의
            //      IsServer 블록 안에서만 이루어지므로, 원래도 서버에서만 호출되던 자리다.
            //      같은 파일 안에서 가드 모양이 갈리지 않도록 Update()·OnUnitDied 와 형태를 통일한다.
            // 승패 확정 뒤에도 UnitView 코루틴이 같은 프레임에 진입 이벤트를 보낼 수 있다.
            // 종료된 공격 수명에 타겟과 표현을 다시 등록하지 않도록 전투 정지 상태도 확인한다.
            if (!IsSpawned || !IsServer || _combatStopped)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (IsSpawned && IsServer && _combatStopped)
                {
                    if (_refactoringStoppedEntries < int.MaxValue) _refactoringStoppedEntries++;
                    if (_refactoringStoppedEntries <= 4)
                        GameLog.Dev.Info("Network", nameof(NetworkCombatController), "[REFACTOR-VERIFY]",
                            $"Generation=refactor-verify-v1, Case=END, Status=EVIDENCE, Event=entry-blocked, Unit={e.UnitId}, Target={e.TargetId}, Count={_refactoringStoppedEntries}, Frame={Time.frameCount}");
                }
#endif
                return;
            }

            // _services는 OnNetworkSpawn에서 1회 캐시 — 보호적 재탐색은 하지 않음.
            if (_services == null) return;

            UnitSpawnUseCase unitSpawn = _services.GetUnitSpawn();
            if (unitSpawn == null) return;

            int unitId = e.UnitId;
            if (!unitSpawn.Units.TryGetValue(unitId, out UnitData unit)) return;
            if (!unit.IsAlive) return;

            int targetId = e.TargetId;
            bool targetIsUnit = e.TargetIsUnit;

            // 이 이벤트는 이동 후보 위치에서 이미 확정된 타겟을 운반한다. 현재 Root는 아직
            // 그 후보 위치로 이동하기 전일 수 있으므로, 여기서 사거리 기반 탐색을 다시 하면
            // 근거리 유닛의 타겟이 사라지고 ACK가 반환되지 않는 순환 교착이 생긴다.
            // 전달된 엔티티의 존재와 생존만 확인하고, 무효하면 다른 대상으로 대체하지 않는다.
            // ACK 없이 반환하면 이동 commit이 보류되고 다음 정상 Tick이 새 타겟을 획득한다.
            if (targetIsUnit)
            {
                if (!unitSpawn.Units.TryGetValue(targetId, out UnitData targetUnit)
                    || targetUnit == null
                    || !targetUnit.IsAlive)
                    return;
            }
            else
            {
                BuildingPlacementUseCase buildingPlacement =
                    _services.GetBuildingPlacement();
                if (buildingPlacement == null
                    || !buildingPlacement.Buildings.TryGetValue(
                        targetId, out BuildingData targetBuilding)
                    || targetBuilding == null
                    || !targetBuilding.IsAlive)
                    return;
            }

            // 사거리 진입 이벤트는 타겟 후보 등록과 서버 Action 회전 시작만 의미한다.
            // 공격 표현·쿨다운·피해 예약은 TickCombat의 정지+5도 게이트가 같은 경계에서 시작한다.
            bool targetChanged = !_unitCombatTargets.TryGetValue(unitId, out var current)
                || current.targetId != targetId
                || current.isUnit != targetIsUnit;
            _unitCombatTargets[unitId] = (targetId, targetIsUnit);
            if (targetChanged)
            {
                ResetAttackAlignmentSample(unitId);
            }
            // 전투 진입의 provisional Start가 Host target 적용과 원격 target 전달을
            // 한 payload로 수행한다. 여기서 ChangeTarget을 먼저 공개하지 않는다.
            BeginProvisionalAttackPresentation(
                unitId, targetId, targetIsUnit,
                requireAtomicHandoff: true);
            ObserveAttackShadowIntent(unit, targetId, targetIsUnit);
        }

        /// <summary>
        /// 서버에서 유닛 사망 이벤트를 수신하여 모든 클라이언트에 사망 전파.
        /// 클라이언트에도 동일한 이벤트 체인을 재현하기 위해 ClientRpc로 전파.
        ///
        /// 강타입 DTO(UnitDiedEvent) 사용으로 얻는 이점:
        ///   - is 캐스트 분기 불필요. UnitDiedEvent.Unit이 이미 UnitData 강타입.
        ///   - 알 수 없는 엔티티 타입 분기 불필요 (DTO 자체가 유닛 전용).
        /// </summary>
        /// <param name="e">사망한 유닛 정보가 담긴 이벤트.</param>
        private void OnUnitDied(UnitDiedEvent e)
        {
            // 서버만 클라이언트에 전파한다. 클라이언트에서 도착하는 OnUnitDied는
            // EntityDiedClientRpc → HandleUnitDied 가 재발행한 것이므로 무시.
            //
            // IsSpawned 를 함께 보는 이유는 Update() 진입부 가드와 같다 — Update() 위의 상세 주석 참조.
            //   (요약: IsServer 는 "내가 서버 역할인가" 이지 "이 오브젝트가 아직 살아 있는가" 가 아니다.
            //    위험 구간은 NetworkManager.Shutdown() 과 디스폰 사이이며 실기 로그 실측 27ms 다.)
            // 이 핸들러가 네트워크를 건드리는 자리는 한 곳이 아니라 두 곳이다 —
            //   아래의 EntityDiedClientRpc(사망 전파)와 NetworkObject.Despawn(오브젝트 파괴).
            if (!IsSpawned || !IsServer) return;
            if (e.Unit == null) return;

            int unitId = e.Unit.Id;
            _committedAttackPhases.Remove(unitId);

            // 사망한 유닛의 전투 상태를 Dictionary에서 제거.
            // StopCombatClientRpc는 전송하지 않음 — EntityDiedClientRpc가 사망 처리를 담당.
            // 사망한 타겟을 공격 중이던 유닛들의 전투 상태는 제거하지 않음.
            // → 다음 TickCombat에서 TryFindTarget이 다른 타겟을 찾거나 null을 반환.
            //   ChangeTargetClientRpc 또는 StopCombatClientRpc가 자연스럽게 발행됨.
            _unitCombatTargets.Remove(unitId);
            _combatAnimationSent.Remove(unitId);
            _attackPresentationRestartPending.Remove(unitId);
            _attackPresentationRevisions.Remove(unitId);
            RemovePresentationEpoch(unitId, "attacker-death");
            _completedAttackEntryReceipts.Remove(unitId);
            ResetAttackAlignmentSample(unitId);
            _frozenAnimationUnits.Remove(unitId);
            _heldMovementUnits.Remove(unitId);
            // 죽은 공격자의 adapter와 새 회차 발급 상태만 정리한다.
            //
            // 이미 예약된 A2 observation은 여기서 지우면 안 된다. 피해 지연 코루틴은
            // 이 NetworkCombatController가 소유하므로 공격자 GameObject가 사라져도 계속 실행된다.
            // observation을 먼저 지우면 코루틴의 TryDispatchPoseObservation은 조용히 끝나지만
            // 바로 뒤 A0 Legacy dispatch는 기록되어 같은 공격 회차의 schedule/dispatch 쌍이 깨진다.
            //
            // pending observation은 먼저 reducer를 Dead terminal로 바꾸고, 코루틴이
            // reason=attacker-dead dispatch를 기록한 뒤 finally에서 제거한다. GameObject가
            // 프레임 끝까지 남아 유효한 pose가 읽혀도 Advance/Evaluate는 실행하지 않는다.
            // 실제 Legacy 피해는 기존 ApplyAttackDamage의 attacker.IsAlive 가드가 그대로 차단한다.
            if (_shadowAttackerInstances.TryGetValue(e.Unit, out AttackerInstanceId deadAttackerInstanceId))
            {
                if (AttackShadowCoordinatorEnabled)
                {
                    UnitActionSnapshot deadSnapshot = _attackShadowCoordinator.MarkDead(
                        deadAttackerInstanceId);
                    PublishAttackShadowSnapshot(unitId, deadSnapshot);
                }
                else
                {
                    MarkPoseObservationsDead(deadAttackerInstanceId);
                }
                _shadowAttackSequences.Forget(deadAttackerInstanceId);
                _shadowAttackerInstances.Remove(e.Unit);
            }
            _poseAdapters.Remove(unitId);

            // [개발] 유닛이 죽을 때마다 찍히는 고빈도 로그(LogRules 1.14 금지 8).
            //   Dev 라서 릴리스에서는 호출과 문자열 보간까지 통째로 사라진다(1.7).
            GameLog.Dev.Info("Network", nameof(NetworkCombatController), "서버: 유닛 사망",
                             $"UnitId={unitId}");

            // 모든 클라이언트에 사망 전파. RPC 시그니처는 유지(isUnit=true).
            // EntityDiedClientRpc는 클라이언트의 도메인 데이터 정리 + OnUnitDied 재발행을 담당한다.
            EntityDiedClientRpc(unitId, true);

            // ────────────────────────────────────────────────────────────────
            // [핵심 수정 — 2026-06-08] NGO를 통한 클라이언트 GameObject 파괴.
            //
            // 왜 필요한가:
            //   서버 UnitView의 OnUnitDied 구독자가 Destroy(gameObject)를 호출해도
            //   그 파괴는 서버 로컬에서만 일어나며 NGO를 통해 클라이언트로 전파되지 않는다.
            //   결과적으로 클라이언트 화면에는 죽은 유닛의 GameObject가 그대로 남는다.
            //
            //   NGO에서 클라이언트의 네트워크 오브젝트를 함께 파괴하려면
            //   반드시 서버에서 NetworkObject.Despawn(destroy: true)를 명시적으로 호출해야 한다.
            //   이렇게 하면:
            //     1) NGO가 모든 클라이언트에 Despawn 메시지를 보낸다.
            //     2) 클라이언트에서 NetworkUnit.OnNetworkDespawn()이 호출되어
            //        사망 이펙트를 재생한 뒤 GameObject가 자동으로 파괴된다.
            //     3) 서버(Host)에서도 destroy: true에 의해 GameObject가 파괴되므로
            //        UnitView가 별도로 Destroy를 호출할 필요가 없다.
            //
            // 주의: 이 처리는 Infrastructure 레이어 안에서만 NGO API를 사용하므로
            //       레이어 규칙(Presentation에서 Unity.Netcode 직접 참조 금지)을 위반하지 않는다.
            // ────────────────────────────────────────────────────────────────
            if (_services != null)
            {
                IUnitFactory unitFactory = _services.GetUnitFactory();
                GameObject unitObj = unitFactory != null
                    ? unitFactory.GetUnitObject(unitId)
                    : null;

                if (unitObj != null)
                {
                    NetworkObject netObj = unitObj.GetComponent<NetworkObject>();
                    // 아직 스폰 상태인 NetworkObject만 Despawn 가능.
                    // (이미 다른 경로로 Despawn된 경우 중복 호출 시 NGO가 경고를 출력하므로 가드)
                    if (netObj != null && netObj.IsSpawned)
                    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                        // Retire B2 diagnostic state before NGO changes IsSpawned or recycles
                        // NetworkObjectId. This is read-only observer lifecycle bookkeeping.
                        UnitMovementShadowObserver.RetireUnit(
                            unitId,
                            netObj.NetworkObjectId);
#endif
                        netObj.Despawn(destroy: true);
                    }
                }
            }
        }

        /// <summary>
        /// 서버에서 건물 사망 이벤트를 수신하여 모든 클라이언트에 사망 전파.
        /// GameEndUseCase가 동일한 OnBuildingDied를 구독하므로 서버에서 이미 게임 종료 판정됨.
        /// 클라이언트에서도 EntityDiedClientRpc → HandleBuildingDied → OnBuildingDied 재발행으로
        /// 동일한 이벤트 체인을 재현한다.
        /// </summary>
        /// <param name="e">사망한 건물 정보가 담긴 이벤트.</param>
        private void OnBuildingDied(BuildingDiedEvent e)
        {
            // OnUnitDied 와 완전히 같은 구조다 — 아래에서 EntityDiedClientRpc 로 사망을 전파한다.
            // IsSpawned 를 함께 보는 이유는 Update() 진입부 가드와 같다 — Update() 위의 상세 주석 참조.
            //   (요약: IsServer 는 "내가 서버 역할인가" 이지 "이 오브젝트가 아직 살아 있는가" 가 아니다.
            //    위험 구간은 NetworkManager.Shutdown() 과 디스폰 사이이며 실기 로그 실측 27ms 다.)
            if (!IsSpawned || !IsServer) return;
            if (e.Building == null) return;

            int buildingId = e.Building.Id;
            // [개발] 의도된 흐름. 결과(건물 파괴·게임 종료)가 화면에 즉시 반영된다.
            GameLog.Dev.Info("Network", nameof(NetworkCombatController), "서버: 건물 사망",
                             $"BuildingId={buildingId}");

            // 모든 클라이언트에 사망 전파. RPC 시그니처는 유지(isUnit=false).
            EntityDiedClientRpc(buildingId, false);
        }

        // ====================================================================
        // ClientRpc — 서버 → 모든 클라이언트
        // ====================================================================

        /// <summary>
        /// 서버에서 엔티티 사망 후 모든 클라이언트에 사망 처리 명령 전송.
        /// 클라이언트:
        ///   1. 도메인 데이터(Unit/Building) Dictionary에서 제거
        ///   2. GameEvents.OnUnitDied 또는 GameEvents.OnBuildingDied 발행
        ///      → 유닛 GameObject 파괴는 서버의 NetworkObject.Despawn(destroy:true)가
        ///        NGO를 통해 자동 처리(NetworkUnit.OnNetworkDespawn에서 이펙트 재생).
        ///      → 건물은 BuildingFactory가 OnBuildingDied 구독으로 GameObject 파괴.
        ///      → GameEndUseCase(클라이언트)가 Castle 사망 감지 → GameEndUI 반응
        /// </summary>
        /// <param name="entityId">사망한 엔티티 Id</param>
        /// <param name="isUnit">true=유닛, false=건물</param>
        [ClientRpc]
        private void EntityDiedClientRpc(int entityId, bool isUnit)
        {
            // 서버는 이미 UseCase에서 처리 완료 → 중복 방지
            if (IsServer) return;

            // [개발] RPC 수신 덤프. 결과가 화면(유닛·건물 소멸)에 즉시 나타난다.
            GameLog.Dev.Info("Network", nameof(NetworkCombatController), "EntityDiedClientRpc 수신",
                             $"EntityId={entityId}, IsUnit={isUnit}");

            // _services는 OnNetworkSpawn에서 1회 캐시 — 보호적 재탐색은 하지 않음.
            if (_services == null)
            {
                // [운영] 사망 전파는 "그때 한 번만" 오는 이벤트라 재전송 경로가 없다.
                //   이 클라이언트는 이후 모든 사망 처리를 놓쳐 도메인 상태가 영구히 어긋난다
                //   — "복구되었나?" 가 아니오 → Error. 화면 통지도 없다 → 운영.
                GameLog.Ops.Error(LogEvent.ClientRpcGameServicesMissing, "Network", nameof(NetworkCombatController),
                                  "EntityDiedClientRpc: IGameServices 를 찾을 수 없다 — 사망 처리가 영구히 누락된다",
                                  $"Request=EntityDied, EntityId={entityId}, IsUnit={isUnit}");
                return;
            }

            if (isUnit)
            {
                HandleUnitDied(entityId);
            }
            else
            {
                HandleBuildingDied(entityId);
            }
        }

        // ====================================================================
        // 전투 상태 ClientRpc — 서버 → 모든 클라이언트
        // ====================================================================

        private UnitView GetUnitView(int unitId)
        {
            if (_services == null) return null;
            IUnitFactory unitFactory = _services.GetUnitFactory();
            GameObject unitObject = unitFactory != null
                ? unitFactory.GetUnitObject(unitId)
                : null;
            return unitObject != null ? unitObject.GetComponent<UnitView>() : null;
        }

        /// <summary>
        /// Host의 로컬 표현을 먼저 확정한다. 전용 서버는 표시 화면이 없으므로 로컬 적용
        /// 없이 성공으로 간주하고 원격 Client 전송만 수행한다.
        /// </summary>
        private bool TryApplyHostCombatPresentation(
            int unitId,
            int targetId,
            bool targetIsUnit,
            bool restartAttackCycle,
            ulong presentationRevision,
            AttackPresentationImpactMode impactMode,
            AttackPresentationScope presentationScope)
        {
            UnitView unitView = GetUnitView(unitId);
            if (unitView == null || !unitView.IsServerCombatActionReady())
                return false;
            if (!IsHost) return true;
            return unitView.TryApplyHostCombatPresentation(
                    targetId,
                    targetIsUnit,
                    restartAttackCycle,
                    presentationRevision,
                    impactMode,
                    presentationScope);
        }

        private bool TryPublishCombatTargetChange(
            int unitId,
            int targetId,
            bool targetIsUnit)
        {
            UnitView serverView = GetUnitView(unitId);
            bool serverActionReady = serverView != null
                && serverView.IsServerCombatActionReady();
            CombatTargetPublicationDecision publication =
                UnitAttackPresentationPolicy.ResolveTargetPublication(
                    serverActionReady,
                    provisionalStartCarriesTarget: false);
            if (publication == CombatTargetPublicationDecision.StageCandidateOnly)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                UnitMovementAuthorityObserver.ObserveDeferredCombatTargetChange(
                    unitId,
                    "action-not-ready");
#endif
                return false;
            }

            bool serverTargetApplied = serverView.TryApplyServerCombatTarget(
                targetId,
                targetIsUnit);
            if (!serverTargetApplied)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                    unitId,
                    "target-change");
#endif
                return false;
            }
            ChangeTargetClientRpc(unitId, targetId, targetIsUnit);
            if (_completedAttackEntryReceipts.TryGetValue(
                    unitId, out CompletedAttackEntryReceipt receipt))
            {
                receipt.TargetId = targetId;
                receipt.TargetIsUnit = targetIsUnit;
            }
            return true;
        }

        private void PublishAttackImpactSuppression(int unitId)
        {
            if (IsHost)
                GetUnitView(unitId)?.SuppressPendingAttackImpactPresentation();
            SuppressAttackImpactClientRpc(unitId);
        }

        private ulong NextAttackPresentationRevision(int unitId)
        {
            _attackPresentationRevisions.TryGetValue(unitId, out ulong current);
            if (current == ulong.MaxValue)
                throw new System.InvalidOperationException(
                    $"Attack presentation revision exhausted for unit {unitId}.");
            ulong next = current + 1UL;
            _attackPresentationRevisions[unitId] = next;
            return next;
        }

        /// <summary>
        /// 최초 AlignToAttack에서 기존 Attack 클립을 선행 표현으로 시작한다.
        /// impact=false가 같은 RPC payload에 들어가므로 Animation Event suppression이
        /// 애니메이션 시작보다 늦게 도착하는 창이 없다. 이 메서드는 표현만 열며 서버
        /// cooldown, Legacy 피해 예약, Shadow sequence는 5도 gate가 통과할 때까지 건드리지 않는다.
        /// </summary>
        private void BeginProvisionalAttackPresentation(
            int unitId,
            int targetId,
            bool targetIsUnit,
            bool requireAtomicHandoff)
        {
            UnitView serverView = GetUnitView(unitId);
            if (serverView == null || !serverView.IsServerCombatActionReady())
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (requireAtomicHandoff)
                    UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                        unitId,
                        "provisional-not-ready");
                else
                    UnitMovementAuthorityObserver.ObserveDeferredCombatTargetChange(
                        unitId,
                        "provisional-action-not-ready");
#endif
                return;
            }

            bool presentationMarkedActive = _combatAnimationSent.Contains(unitId)
                || _attackPresentationRestartPending.Contains(unitId);
            bool receiptMatches = _completedAttackEntryReceipts.TryGetValue(
                    unitId, out CompletedAttackEntryReceipt receipt)
                && receipt.TargetId == targetId
                && receipt.TargetIsUnit == targetIsUnit
                && receipt.PresentationRevision != 0UL;
            bool hostMatches = receiptMatches
                && (!IsHost || serverView.IsServerCombatPresentationSatisfied(
                    targetId, targetIsUnit, receipt.PresentationRevision));
            AttackEntryHandoffDisposition disposition =
                AttackEntryHandoffPolicy.Classify(
                    presentationMarkedActive,
                    receiptMatches,
                    hostMatches);
            if (disposition == AttackEntryHandoffDisposition.AcknowledgeSatisfied)
            {
                if (!serverView.ConfirmServerAttackEntryHandoff(
                        receipt.PresentationRevision))
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                        unitId,
                        "provisional-idempotent-ack");
#endif
                }
                return;
            }
            if (disposition == AttackEntryHandoffDisposition.DeferConflict)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (requireAtomicHandoff)
                    UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                        unitId,
                        "provisional-conflict");
                else
                    UnitMovementAuthorityObserver.ObserveDeferredCombatTargetChange(
                        unitId,
                        "provisional-conflict");
#endif
                return;
            }

            ulong presentationRevision = NextAttackPresentationRevision(unitId);
            var nativeOwner = serverView.GetComponent<NetworkUnit>();
            bool nativeQualified = nativeOwner != null && serverView.CanUseNativeAttackPhase(serverView.UnitData);
            bool createdEpoch = false;
            bool nativeApplied = false;
            if (nativeQualified)
            {
                if (nativeOwner.TryGetLiveNativeAttackEpoch(out double continuousEpoch))
                    _attackPresentationEpochServerTimes[unitId] = continuousEpoch;
                else
                {
                    RemovePresentationEpoch(unitId, "native-reentry");
                    _attackPresentationEpochServerTimes[unitId] = GetAuthoritativeServerTime();
                    createdEpoch = true;
                }
                nativeApplied = TryPublishAttackPhase(serverView.UnitData, targetId, targetIsUnit,
                    presentationRevision, AttackPresentationImpactMode.Suppressed, default, out _);
                if (!nativeApplied && createdEpoch) RemovePresentationEpoch(unitId, "native-entry-not-applied");
            }
            // OLD native order: Host Start before E; retained only on prequalified Legacy.
            if (nativeQualified ? !nativeApplied : !TryApplyHostCombatPresentation(
                    unitId,
                    targetId,
                    targetIsUnit,
                    restartAttackCycle: false,
                    presentationRevision: presentationRevision,
                    impactMode: AttackPresentationImpactMode.Suppressed,
                    presentationScope: default))
            {
                // TickCombat이 이동 코루틴보다 먼저 실행된 프레임은 정상적인 defer다.
                // pending/epoch/animState를 선점하지 않아, BeginServerActionRotation 직후의
                // OnUnitEnteredCombatHandler가 같은 전투 진입을 완성할 수 있게 한다.
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (requireAtomicHandoff)
                    UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                        unitId,
                        "provisional-apply");
#endif
                return;
            }

            _attackPresentationRestartPending.Add(unitId);
            if (!_attackPresentationEpochServerTimes.ContainsKey(unitId))
                _attackPresentationEpochServerTimes[unitId] = GetAuthoritativeServerTime();
            ObservePresentationEpoch(unitId, "provisional-success", createdEpoch ? "create" : "keep",
                _attackPresentationEpochServerTimes[unitId]);
            SetUnitAnimState(unitId, UnitAnimState.Attack);
            if (!nativeQualified) StartCombatClientRpc(
                unitId,
                targetId,
                targetIsUnit,
                restartAttackCycle: false,
                presentationRevision: presentationRevision,
                impactMode: AttackPresentationImpactMode.Suppressed,
                attackerInstanceId: 0UL,
                attackSequenceId: 0UL,
                firstHitIndex: -1);

            // Subject 발행원(UnitView)의 이동 commit callback은 이 ACK가 돌아와야만 마지막
            // Chase 위치와 NoIntent를 커밋한다. 여기까지 왔으면 Host 로컬 적용과 원격
            // target-in-Start RPC enqueue가 모두 끝났으므로 Root 정지가 먼저 보일 창이 없다.
            if (!serverView.ConfirmServerAttackEntryHandoff(presentationRevision))
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                UnitMovementAuthorityObserver.ObserveCombatPresentationHandoffFailure(
                    unitId,
                    "provisional-ack");
#endif
                return;
            }
            _completedAttackEntryReceipts[unitId] = new CompletedAttackEntryReceipt
            {
                TargetId = targetId,
                TargetIsUnit = targetIsUnit,
                PresentationRevision = presentationRevision
            };
        }

        /// <summary>
        /// 유닛이 전투 상태에 진입. 클라이언트에서 Attack 루프 시작 + 타겟 방향 회전.
        /// TickCombat에서 유닛이 처음 타겟을 발견했을 때 전송.
        /// 서버(Host)도 수신하여 동일한 애니메이션 처리.
        ///
        /// GameEvents.OnNetworkCombatStarted를 발행하면 UnitView가 자신의 Id에 해당하는
        /// 이벤트만 구독해 처리한다. 이렇게 하여 Infrastructure → Presentation 역방향 의존을 피한다.
        /// </summary>
        /// <param name="unitId">공격하는 유닛의 Id</param>
        /// <param name="targetId">타겟 엔티티의 Id</param>
        /// <param name="targetIsUnit">true=유닛, false=건물</param>
        private bool TryPublishAttackPhase(UnitData unit, int targetId, bool targetIsUnit,
            ulong revision, AttackPresentationImpactMode mode, AttackPresentationScope scope, out bool qualified)
        {
            qualified = false;
            if (unit == null || unit.IsHealer || mode == AttackPresentationImpactMode.LegacyFallback
                || !_attackPresentationEpochServerTimes.TryGetValue(unit.Id, out double epoch)) return false;
            var owner = _services.GetUnitFactory()?.GetUnitObject(unit.Id);
            var network = owner != null ? owner.GetComponent<NetworkUnit>() : null;
            var view = owner != null ? owner.GetComponent<UnitView>() : null;
            // Decide transport eligibility before replacing StartCombatClientRpc.
            // A queued payload is not evidence of View application success.
            if (network == null || view == null || !view.CanUseNativeAttackPhase(unit)) return false;
            qualified = true;
            UnitAttackPhasePresentation value;
            if (mode == AttackPresentationImpactMode.Scoped)
            {
                if (!_committedAttackPhases.TryGetValue(unit.Id, out value) || !value.Scope.Equals(scope)) return false;
            }
            else value = new UnitAttackPhasePresentation { UnitId = unit.Id, Active = true,
                EpochServerTime = epoch, EpochId = unchecked((ulong)System.BitConverter.DoubleToInt64Bits(epoch)),
                Duration = unit.AttackCooldown };
            value.TargetId = targetId; value.TargetIsUnit = targetIsUnit;
            value.PresentationRevision = revision; value.Mode = mode;
            return network.PublishAttackPhase(value);
        }

        [ClientRpc]
        private void StartCombatClientRpc(
            int unitId,
            int targetId,
            bool targetIsUnit,
            bool restartAttackCycle,
            ulong presentationRevision,
            AttackPresentationImpactMode impactMode,
            ulong attackerInstanceId,
            ulong attackSequenceId,
            int firstHitIndex)
        {
            // Host 표현은 RPC 전송 전에 서버 로컬에서 원자적으로 적용했다. Host가 이
            // 이벤트를 다시 소비하면 늦은 duplicate가 소유권/수명을 흔들 수 있으므로
            // 이 RPC는 순수 원격 Client에만 전달한다.
            if (IsServer) return;
            //
            // 이벤트 발행만 수행. UnitView가 OnNetworkCombatStarted를 구독해 자기 Id에 해당하면
            // StartCombatAnimation을 호출한다. 유닛 생성 직후 RPC가 도착해 UnitView가 아직 구독하지
            // 못한 경우라도, UnitView 측에서 OnEnable/OnNetworkSpawn 시점에 늦게 구독을 등록한 뒤
            // 다음 이벤트부터 처리한다(첫 Combat 이벤트는 다음 TickCombat에서 다시 발행됨).
            GameEvents.OnNetworkCombatStarted.OnNext(
                new NetworkCombatStartedEvent(
                    unitId,
                    targetId,
                    targetIsUnit,
                    restartAttackCycle,
                    presentationRevision,
                    impactMode,
                    impactMode == AttackPresentationImpactMode.Scoped
                        ? new AttackPresentationScope(
                            new AttackerInstanceId(attackerInstanceId),
                            new AttackSequenceId(attackSequenceId),
                            firstHitIndex)
                        : default));
        }

        /// <summary>
        /// Attack 모션은 유지한 채 아직 커밋되지 않은 회차의 Animation Event 연출만 차단한다.
        /// </summary>
        [ClientRpc]
        private void SuppressAttackImpactClientRpc(int unitId)
        {
            if (IsServer) return;
            GameEvents.OnNetworkCombatImpactSuppressed.OnNext(unitId);
        }

        /// <summary>
        /// 전투 중 타겟 변경. 클라이언트에서 회전만 업데이트, 애니메이션 재시작 없음.
        /// TickCombat에서 유닛의 타겟이 이전과 다를 때 전송.
        /// </summary>
        /// <param name="unitId">공격하는 유닛의 Id</param>
        /// <param name="newTargetId">새 타겟 엔티티의 Id</param>
        /// <param name="newTargetIsUnit">true=유닛, false=건물</param>
        [ClientRpc]
        private void ChangeTargetClientRpc(int unitId, int newTargetId, bool newTargetIsUnit)
        {
            if (IsServer) return;
            GameEvents.OnNetworkCombatTargetChanged.OnNext(
                new NetworkCombatTargetChangedEvent(unitId, newTargetId, newTargetIsUnit));
        }

        /// <summary>
        /// 유닛이 전투 상태 종료. 클라이언트에서 Attack → Idle 전환.
        /// TickCombat에서 유닛의 타겟이 사라졌을 때 전송.
        /// Idle로 전환하는 이유: 이동 재개 시 애니메이션 상태(_animState)가 Walk로 동기화되므로.
        /// </summary>
        /// <param name="unitId">전투를 종료하는 유닛의 Id</param>
        [ClientRpc]
        private void StopCombatClientRpc(int unitId)
        {
            if (IsServer) return;
            GameEvents.OnNetworkCombatStopped.OnNext(new NetworkCombatStoppedEvent(unitId));
        }

        // Walk 애니메이션 전파는 엣지 트리거 RPC가 아니라 NetworkUnit._animState 레벨 동기화로 처리한다
        // (스폰 레이스 유실 방지). Walk→Attack 전환은 StartCombatClientRpc가 타겟 정보를 전달하고,
        // Attack CrossFade는 클라이언트에서 _animState=Attack 값 변경으로 재생된다.

        // ====================================================================
        // 사망 처리 헬퍼 (클라이언트 전용)
        // ====================================================================

        /// <summary>
        /// 클라이언트 측 유닛 사망 처리.
        /// UnitData를 Dictionary에서 제거하고 GameEvents.OnUnitDied 발행.
        /// UnitView가 이를 구독하여 GameObject를 파괴.
        ///
        /// 사망 이벤트 채널은 유닛 전용 OnUnitDied / 건물 전용 OnBuildingDied 둘로 나뉜다.
        /// </summary>
        private void HandleUnitDied(int unitId)
        {
            UnitSpawnUseCase unitSpawn = _services.GetUnitSpawn();
            if (unitSpawn == null)
            {
                // [운영] UseCase 부재는 맵 로드 전 상태를 뜻하고, 그때는 제거할 유닛도 없으므로
                //   실질적으로 잃는 것이 없다 → 축 A Warn(레벨 유지).
                //   맵 로드 완료 시점은 기기 성능·회선에 좌우되고 화면 통지가 없다 → 축 B 운영.
                //   같은 배치의 NetworkHealthSync 의 "UseCase 가 null" 판정과 같은 기준을 적용했다.
                GameLog.Ops.Warn(LogEvent.ClientRpcGameServicesMissing, "Network", nameof(NetworkCombatController),
                                 "HandleUnitDied: UnitSpawnUseCase 가 null 이다 — 맵 로드 전일 수 있다",
                                 $"Request=EntityDied, UnitId={unitId}");
                return;
            }

            UnitData unit = unitSpawn.GetUnit(unitId);
            if (unit == null)
            {
                // 이미 처리되었거나 없는 유닛 (조용히 무시)
                return;
            }

            // HP가 0이 아니라면 강제로 0으로 맞춤 (HP 동기화 패킷보다 사망 패킷이 먼저 도착한 경우)
            if (unit.IsAlive)
            {
                unit.TakeDamage(unit.Hp);
            }

            // 도메인 Dictionary에서 제거
            unitSpawn.RemoveUnit(unitId);

            // GameEvents.OnUnitDied 재발행 → UnitView 구독자가 GameObject를 파괴.
            GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(unit));

            // [개발] 유닛이 죽을 때마다 찍히는 고빈도 로그. 결과가 화면에 즉시 나타난다.
            GameLog.Dev.Info("Network", nameof(NetworkCombatController), "클라이언트: 유닛 사망 처리 완료",
                             $"UnitId={unitId}");
        }

        /// <summary>
        /// 클라이언트 측 건물 사망 처리.
        /// BuildingData를 Dictionary에서 제거하고 GameEvents.OnBuildingDied 발행.
        /// BuildingFactory가 이를 구독하여 GameObject를 파괴.
        /// GameEndUseCase도 OnBuildingDied를 구독 → Castle 파괴 시 게임 종료 판정.
        ///
        /// 사망 이벤트 채널은 유닛 전용 OnUnitDied / 건물 전용 OnBuildingDied 둘로 나뉜다.
        /// </summary>
        private void HandleBuildingDied(int buildingId)
        {
            BuildingPlacementUseCase buildingPlacement = _services.GetBuildingPlacement();
            if (buildingPlacement == null)
            {
                // [운영] 위(HandleUnitDied)와 같은 사건 → 같은 키. 대상만 건물로 다르다.
                GameLog.Ops.Warn(LogEvent.ClientRpcGameServicesMissing, "Network", nameof(NetworkCombatController),
                                 "HandleBuildingDied: BuildingPlacementUseCase 가 null 이다 — 맵 로드 전일 수 있다",
                                 $"Request=EntityDied, BuildingId={buildingId}");
                return;
            }

            BuildingData building = buildingPlacement.GetBuilding(buildingId);
            if (building == null)
            {
                // 이미 처리되었거나 없는 건물 (조용히 무시)
                return;
            }

            // HP 강제 소진 (클라이언트 HP 동기화보다 사망 패킷이 먼저 도착한 경우 대비)
            if (building.IsAlive)
            {
                building.TakeDamage(building.Hp);
            }

            // 도메인 Dictionary에서 제거
            buildingPlacement.RemoveBuilding(buildingId);

            // GameEvents.OnBuildingDied 재발행 → BuildingFactory, GameEndUseCase 등 구독자가 후속 처리.
            GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(building));

            // [개발] 의도된 흐름. 결과(건물 소멸·게임 종료 UI)가 화면에 나타난다.
            GameLog.Dev.Info("Network", nameof(NetworkCombatController), "클라이언트: 건물 사망 처리 완료",
                             $"BuildingId={buildingId}");
        }
    }
}
