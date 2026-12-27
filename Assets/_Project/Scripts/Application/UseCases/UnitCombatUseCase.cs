#if UNITY_ANDROID && !UNITY_EDITOR && !DEVELOPMENT_BUILD && HEXIEGE_DETECT_RANGE_COMPARISON
#define DETECT_RANGE_COMPARISON
#endif
// ============================================================================
// UnitCombatUseCase.cs
// 유닛 전투(공격/피격/사망)를 처리하는 UseCase.
//
// 흐름:
//   1. 유닛 이동 완료 후 UnitView가 TryAttack() 호출
//   2. 인접 타일에서 적 유닛 또는 건물을 탐색 (IDamageable)
//   3. 적이 있으면 공격 방향 계산 → 데미지 적용 → 이벤트 발행
//   4. 타겟 HP가 0 이하면 사망 이벤트 발행 (삭제는 각 Manager/UseCase가 처리)
//
// Application 레이어 — Domain에 의존.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using Hexiege.Domain;
using Hexiege.Application.Combat.Sequencing;

namespace Hexiege.Application
{
    /// <summary>
    /// 유닛 전투(공격/피격/사망)를 처리하는 UseCase.
    /// NetworkManager에 직접 의존하지 않고 NetworkContext 정적 홀더를 통해
    /// 멀티플레이 서버 전용 분기를 처리 (Application → Infrastructure 역방향 의존 방지).
    /// </summary>
    public partial class UnitCombatUseCase
    {
#if DETECT_RANGE_COMPARISON
        // 출시 기본 빌드에는 없는 읽기 전용 표본 seam이다. 관측 실패는 원래 반환을 바꾸지 않는다.
        internal static System.Action<UnitCombatUseCase, UnitData, Vector3, bool, bool> DetectComparisonObserver;
        private void ObserveDetectComparison(UnitData unit, Vector3 candidate, bool useOverride, bool detected)
        {
            try { DetectComparisonObserver?.Invoke(this, unit, candidate, useOverride, detected); }
            catch { /* 측정 실패가 이동/공격 판정으로 전파되지 않게 한다. */ }
        }

        internal struct DetectComparisonSample
        {
            public int status, order, units, buildings, captureQueries, baselineQueries, optimizedQueries,
                baselineInspections, optimizedInspections;
            public long captureTicks, baselineTicks, optimizedTicks;
            public bool baseline, optimized, live, snapshotOverflow;
        }

        internal sealed class DetectComparisonSnapshot : IEntityPositionProvider
        {
            private readonly Dictionary<long, Vector3> _positions = new Dictionary<long, Vector3>(2048);
            private IEntityPositionProvider _source;
            private bool _capture;
            internal int Queries, Inspections, SourceReads;
            internal bool Overflow;
            internal void Begin(IEntityPositionProvider source)
            { _positions.Clear(); _source = source; _capture = true; Queries = Inspections = SourceReads = 0; Overflow = false; }
            internal void Replay() { _capture = false; Queries = Inspections = 0; }
            internal void Clear() { _positions.Clear(); _source = null; }
            private Vector3 Read(int id, bool building)
            {
                Queries++;
                long key = ((building ? 1L : 0L) << 32) | (uint)id;
                if (_positions.TryGetValue(key, out Vector3 value)) return value;
                if (!_capture) throw new System.InvalidOperationException("SnapshotMissing");
                if (_positions.Count >= 2048) { Overflow = true; throw new System.InvalidOperationException("SnapshotCapacity"); }
                SourceReads++;
                value = building ? _source.GetBuildingWorldPosition(id) : _source.GetUnitWorldPosition(id);
                _positions.Add(key, value);
                return value;
            }
            public Vector3 GetUnitWorldPosition(int id) => Read(id, false);
            public Vector3 GetBuildingWorldPosition(int id) => Read(id, true);
        }

        internal DetectComparisonSample MeasureDetectComparison(UnitData unit, Vector3 candidate,
            bool useOverride, bool live, bool optimizedFirst, DetectComparisonSnapshot snapshot)
        {
            var result = new DetectComparisonSample { live = live, order = optimizedFirst ? 1 : 0,
                units = _unitSpawn.Units.Count, buildings = _buildingPlacement.Buildings.Count };
            // Hex fallback은 별도 의미이므로 이 월드 좌표 쌍의 시간과 섞지 않는다.
            if (_positionProvider == null) { result.status = 1; return result; }
            try
            {
                snapshot.Begin(_positionProvider);
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                FindFirstEnemyInDetectRange(unit, candidate, useOverride, false, snapshot);
                result.captureTicks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                result.captureQueries = snapshot.SourceReads;
                if (!useOverride && snapshot.GetUnitWorldPosition(unit.Id) == Vector3.zero)
                { result.status = 1; return result; }
                for (int pass = 0; pass < 2; pass++)
                {
                    bool early = pass == 0 ? optimizedFirst : !optimizedFirst;
                    snapshot.Replay();
                    start = System.Diagnostics.Stopwatch.GetTimestamp();
                    bool detected = FindFirstEnemyInDetectRange(unit, candidate, useOverride, early, snapshot) != null;
                    long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                    if (early)
                    { result.optimized = detected; result.optimizedTicks = ticks; result.optimizedQueries = snapshot.Queries; result.optimizedInspections = snapshot.Inspections; }
                    else
                    { result.baseline = detected; result.baselineTicks = ticks; result.baselineQueries = snapshot.Queries; result.baselineInspections = snapshot.Inspections; }
                }
                result.status = result.baseline == result.optimized && result.optimized == live ? 0 : 2;
            }
            catch (System.InvalidOperationException) { result.status = 3; result.snapshotOverflow = snapshot.Overflow; }
            catch { result.status = 4; }
            finally { snapshot.Clear(); }
            return result;
        }
#endif
        // 근접 유닛(AttackRange < 1.0) 전용 판정 거리 상수.
        // 유닛 타겟: 두 유닛 메시가 시각적으로 닿아 보이는 최소 거리.
        // 기존 0.483f(AttackRange 0.5 × TileHeight 0.866)에서는 두 유닛 사이에 시각적 여백이 생기므로,
        // 메시가 실제로 맞닿아 보이는 0.3f로 줄여서 자연스러운 근접 공격 연출을 달성.
        private const float MeleeContactDist = 0.3f;

        // 건물 타겟: 건물 메시가 유닛보다 크므로 유닛 타겟보다 일찍 감지해도 시각적으로 자연스러움.
        // MeleeContactDist + BuildingDetectionRadius = 0.5f 거리에서 건물 공격 시작.
        // 건물 메시가 크기 때문에 0.2f 일찍 감지해도 유닛이 건물 메시에 닿아 보임.
        private const float BuildingDetectionRadius = 0.2f;

        private readonly HexGrid _grid;
        private readonly UnitSpawnUseCase _unitSpawn;
        private readonly BuildingPlacementUseCase _buildingPlacement;
        private readonly IEntityPositionProvider _positionProvider;
        private readonly ICombatUnitCandidateSource _combatCandidates;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private bool _spatialComparing;
        private int _spatialComparisonSamples, _spatialLastInspections;
        private readonly int[] _spatialSampleKinds = new int[8];
        private bool _spatialLastIndexed;
#endif

        // 월드↔헥스 좌표 변환기. Core(HexMetrics / ViewConverter) 의존을 피하기 위한 인터페이스 주입.
        private readonly IHexCoordinateMapper _mapper;

        // 유닛 타입별 특수 공격(범위/파도 등) 핸들러 테이블.
        // 외부 의존이 없는 순수 전략 테이블이므로(정적 스탯 테이블과 같은 성격)
        // composition root를 거치지 않고 여기서 직접 생성한다.
        // 등록되지 않은 일반 유닛은 TryGet이 null → 특수 공격 없음(기존 동작 무변경).
        private readonly SpecialAttackRegistry _specialAttacks = new SpecialAttackRegistry();

        // 특수 공격(도끼병 휩쓸기) 튜닝값 — SpecialAttackConfig(SO)에서 GameBootstrapper가
        // 읽어 float로 주입한다. SO가 없으면 생성자 기본값(0.75 / 120)이 폴백으로 쓰인다.
        //   (2026-11-23 정정 — 직전 「1.0 / 120」. 반경 기본값을 SpecialAttackConfig.asset 의 0.75 에 맞췄다.)
        // Application이 Infrastructure의 SO를 직접 참조하지 않도록 원시값만 보관한다.
        private readonly float _sweepReach;
        private readonly float _sweepArcHalfAngle;

        // 특수 공격(TorrentSpirit 파도) 튜닝값 — 마찬가지로 SO에서 float로 주입(미주입 시 코드 폴백).
        private readonly float _waveWidth;
        private readonly float _waveLength;
        private readonly float _waveTravelTime;
        private readonly float _waveHeal;

        // 특수 유닛(BloomFairy 힐러) 지속 회복(HoT) 튜닝값 — SO에서 float로 주입(미주입 시 코드 폴백).
        // _bloomHealAmount: 지속 회복 총량(HP). _bloomHealDuration: 지속시간(초, 기본 3).
        //   실제 게임 값 = 총 200(SpecialAttackConfig.asset _bloomHealAmount, ×10 스케일) — GameBootstrapper.Setup이 읽어 생성자에 넘긴다.
        //   생성자 기본 인자도 200이다 — 값을 넘기지 않고 생성할 때만 쓰인다.
        //   (2026-11-23 정정 — 직전 「기본 20」, 그다음 「생성자 기본 인자 20은 …」. 같은 날 기본 인자를 에셋 값 200으로 맞췄다.)
        private readonly int _bloomHealAmount;
        private readonly float _bloomHealDuration;

        // 특수 유닛(MushroomBomber 버섯폭격기) 착탄 DoT 튜닝값 — SO에서 float로 주입(미주입 시 코드 폴백).
        // _blastRadius: 착탄 폭발 판정 반경(월드, 기본 1.0 = 인접 1칸 거리, 핸들러가 읽음).
        // _blastDotPerSecond: DoT 초당 피해. _blastDotDuration: DoT 지속시간(초, 기본 3).
        //   실제 게임 값 = 초당 20(SpecialAttackConfig.asset, ×10 스케일) — GameBootstrapper.Setup이 읽어 생성자에 넘긴다.
        //   생성자 기본 인자도 20이다 — 값을 넘기지 않고 생성할 때만 쓰인다.
        //   (2026-11-23 정정 — 직전 「기본 2」, 그다음 「생성자 기본 인자 2는 …」. 같은 날 기본 인자를 에셋 값 20으로 맞췄다.)
        private readonly float _blastRadius;
        private readonly float _blastDotPerSecond;
        private readonly float _blastDotDuration;

        private readonly InfernoBurnEffect _infernoBurnEffect;

        private readonly QuakeAreaEffect _quakeAreaEffect;

        // ====================================================================
        // [Phase 2] 연구소 유닛 강화 — 팀별 강화 레벨 조회 UseCase(생성 후 주입)
        //   데미지(공격보너스·방어감쇄)·이동배율·힐 스케일·자연회복이 이 UseCase를 통해
        //   "기본값 × 팀 연구 레벨"을 실시간으로 반영한다((B) 방식).
        //   GameBootstrapper가 SetUpgradeUseCase로 주입한다(미주입 시 전부 기본값=Lv0 동작 — 하위호환).
        //   Application 내 UseCase 간 참조는 허용된다(레이어 위반 아님).
        // ====================================================================
        private UnitUpgradeUseCase _upgrade;

        // ====================================================================
        // [Phase 2 · 스킬] 상태효과 시스템 — 타입 C 스킬 버프/디버프/제어의 유효 스탯 배율·공격 게이트 조회.
        //   GameBootstrapper가 SetStatusEffectSystem으로 주입한다(미주입 시 전부 무효과 — 기존 전투와 동일).
        //   유효 스탯 접근자(EffectiveAttack/GetUnitMoveSpeedMultiplier)와 CanAttack 게이트가 이 시스템을 참조한다.
        // ====================================================================
        private StatusEffectSystem _statusSystem;

        // C3 완료 묶음은 이 동기 피해 호출 안에서 실제로 적용된 결과만 수집한다.
        // 공격 타임라인이나 Animation Event 개수로 AoE 피해자 수를 추측하지 않는다.
        private const int MaximumPresentationFactsPerImpact = 256;
        private const int SecondaryDamageEffectKind = 2;
        private AppliedPresentationFactCollector _activePresentationFactCollector;
        // 이 UseCase의 동기 scope 사이에서만 재사용하는 대기 슬롯. 전역 pool이나 반환 결과 배열이 아니다.
        private AppliedPresentationFactCollector _idlePresentationFactCollector;

        private sealed class AppliedPresentationFactCollector
        {
            private int _attackerId;
            private AttackResultKey _primaryKey;
            private readonly List<AppliedAttackPresentationFact> _facts =
                new List<AppliedAttackPresentationFact>(8);
            private int _nextSecondaryOrdinal;

            public AttackDamagePresentationBundleStatus Status { get; private set; }
                = AttackDamagePresentationBundleStatus.Complete;

            public AppliedPresentationFactCollector(int attackerId, AttackResultKey primaryKey)
            {
                _attackerId = attackerId;
                _primaryKey = primaryKey;
            }

            // idle에서 빌린 뒤에만 호출한다. active 중첩 호출은 기존 NestedCollection 경로를 사용한다.
            public void BeginReset(int attackerId, AttackResultKey primaryKey)
            {
                _facts.Clear();
                _attackerId = attackerId;
                _primaryKey = primaryKey;
                _nextSecondaryOrdinal = 0;
                Status = AttackDamagePresentationBundleStatus.Complete;
            }

            // ToArray 결과는 별도 소유 배열이다. 내부 버퍼의 값과 scope 식별자만 지운다.
            public void ClearScope()
            {
                _facts.Clear();
                _attackerId = -1;
                _primaryKey = default;
                _nextSecondaryOrdinal = 0;
                Status = AttackDamagePresentationBundleStatus.Complete;
            }

            public void Record(UnitData attacker, IDamageable target, int hpBefore,
                int resultingHp, bool hasImpactPosition, WorldPointXZ impactPosition)
            {
                if (Status != AttackDamagePresentationBundleStatus.Complete) return;
                if (attacker == null || attacker.Id != _attackerId || target == null) return;

                int appliedAmount = Mathf.Max(0, hpBefore - resultingHp);
                // AttackImpactResult의 HitApplied 계약은 양수 실제 적용만 허용한다.
                // 0 피해 이벤트를 성공 결과로 위조하지 않고 C2 주 결과가 원인을 보존하게 둔다.
                if (appliedAmount <= 0) return;

                int victimKind = target is UnitData ? (int)EntityKind.Unit : (int)EntityKind.Building;
                bool isPrimary = victimKind == _primaryKey.VictimKind
                    && target.Id == _primaryKey.VictimId;
                int effectKind = isPrimary ? _primaryKey.EffectKind : SecondaryDamageEffectKind;
                int ordinal = isPrimary ? _primaryKey.ResultOrdinal : _nextSecondaryOrdinal++;
                int victimPresentationType = target is UnitData targetUnit
                    ? (int)targetUnit.Type
                    : target is BuildingData targetBuilding
                        ? (int)targetBuilding.Type
                        : -1;
                var fact = new AppliedAttackPresentationFact(
                    victimKind, target.Id, effectKind, ordinal, appliedAmount, resultingHp,
                    victimPresentationType, (int)target.Team,
                    hasImpactPosition, impactPosition);
                if (!fact.IsValid)
                {
                    Status = AttackDamagePresentationBundleStatus.InvalidFact;
                    return;
                }
                if (_facts.Count >= MaximumPresentationFactsPerImpact)
                {
                    Status = AttackDamagePresentationBundleStatus.CapacityExceeded;
                    return;
                }
                for (int i = 0; i < _facts.Count; i++)
                {
                    AppliedAttackPresentationFact previous = _facts[i];
                    if (previous.VictimKind == fact.VictimKind
                        && previous.VictimId == fact.VictimId
                        && previous.EffectKind == fact.EffectKind
                        && previous.ResultOrdinal == fact.ResultOrdinal)
                    {
                        Status = AttackDamagePresentationBundleStatus.DuplicateKey;
                        return;
                    }
                }
                _facts.Add(fact);
            }

            public AppliedAttackPresentationFact[] ToArray() => _facts.ToArray();
        }

        // 타입 C 상태를 서버 권위로 부여했을 때 발화되는 이벤트(멀티 클라 재현용).
        //   NetworkSkillController(서버)가 구독해 상태 부여를 양 클라에 브로드캐스트한다
        //   (UnitUpgradeUseCase.OnResearchCompleted와 동일한 App→Infra 의존성 역전 패턴).
        //   인자: (대상 팀, 상태 종류, 강도, 지속시간). 회복(HealOverTime)은 HP가 이미 동기화되므로 발화하지 않는다.
        public event System.Action<TeamId, StatusEffectKind, float, float> OnGlobalStatusApplied;

        // 자연회복(초월 전용) 팀별 소수점 누적기 — 매초 정수 HP로 반영(ResourceUseCase 수입 누적과 동일 패턴).
        // 힐(_activeTimedEffects)과 완전히 분리된 독립 채널이다(규칙 7 — 상호 덮어쓰기 금지).
        private float _regenAccumBlue;
        private float _regenAccumRed;
        // 자연회복 적용 대상 선수집 버퍼(순회 중 컬렉션 변경 회피 + GC 절감).
        private readonly List<UnitData> _regenBuffer = new List<UnitData>(16);

        // DoT의 틱 간격(초). "매초 뚝뚝" — 1초마다 discrete하게 피해가 들어간다.
        // (힐(HoT)의 "프레임마다 부드러운 diff"와 대비되는 값. SO 튜닝 대상이 아니라 설계 고정값 1초.)
        // MushroomBomber 착탄 DoT와 InfernoSpirit DoT가 공유하는 규칙 40의 "초 단위 틱" 상수다.
        private const float BlastDotTickInterval = 1.0f;

        /// <summary>
        /// 현재 진행 중인 파도(이동 전선) 목록. TorrentSpirit이 공격할 때 하나씩 추가되고,
        /// TickWaves()가 매 서버 틱마다 전진시키며 닿은 유닛에 효과를 1회 적용한 뒤 완료되면 제거한다.
        /// 서버(싱글=로컬 서버 / 멀티=서버)에서만 채워지고 소비된다.
        /// </summary>
        private readonly List<ActiveWave> _activeWaves = new List<ActiveWave>(4);

        // TickWaves 재사용 버퍼(모바일 GC 절감 + 순회 중 컬렉션 변경 회피).
        // 파도가 닿은 유닛을 먼저 수집한 뒤 일괄 적용한다(피해로 사망 시 Dictionary 변경 예외 방지).
        private readonly List<UnitData> _waveDamageBuffer = new List<UnitData>(8);
        private readonly List<UnitData> _waveHealBuffer = new List<UnitData>(8);
        // 파도가 닿은 "적 건물"을 담는 버퍼(BUG-002 — special-only 유닛도 공성 가능하도록). 유닛과 분리 수집.
        private readonly List<BuildingData> _waveBuildingBuffer = new List<BuildingData>(4);

        /// <summary>
        /// 싱글플레이 전용 전투 상태 추적.
        /// key=유닛Id, value=(타겟Id, 타겟이 유닛인지).
        /// 전투 중이 아닌 유닛은 Dictionary에 없음.
        /// 멀티플레이에서는 NetworkCombatController._unitCombatTargets가 이 역할을 수행.
        /// </summary>
        private readonly Dictionary<int, (int targetId, bool isUnit)> _combatTargets
            = new Dictionary<int, (int targetId, bool isUnit)>();

        /// <summary>
        /// 싱글플레이 전용: 데미지 적용 예약(타격 프레임 딜레이)을 위한 내부 구조체.
        /// 공격 애니메이션 사이클 안의 히트 프레임별로 1개씩 생성된다.
        ///
        /// TryAttack()에서 공격 애니메이션이 시작되는 순간,
        /// 각 HitFrameTimes 원소마다 PendingHit 하나를 _pendingHits 리스트에 등록한다.
        /// TickPendingHits()가 매 프레임 RemainingDelay를 감소시키며,
        /// 0 이하가 되면 데미지(ExecuteAttack)를 적용한 뒤 리스트에서 제거.
        ///
        /// 멀티플레이에서는 이 구조체 대신 MonoBehaviour 기반 코루틴을 사용한다
        /// (NetworkCombatController.DelayedAttackDamage).
        /// </summary>
        private struct PendingHit
        {
            /// <summary>공격자(이 유닛의 Attacker 스탯 기준으로 데미지 적용).</summary>
            public UnitData Attacker;
            /// <summary>타겟 엔티티(유닛 또는 건물)의 Id.</summary>
            public int TargetId;
            /// <summary>타겟이 유닛인지 여부. true=유닛, false=건물.</summary>
            public bool TargetIsUnit;
            /// <summary>남은 딜레이(초). 0 이하가 되면 데미지 적용.</summary>
            public float RemainingDelay;
            public bool AbsoluteSolo;
            public double DueAt;
            public SoloAttackOwner Owner;
            public IDamageable CapturedTarget;
            public ulong Epoch, Sequence;
            public long Loop;
            public int HitIndex;
        }

        /// <summary>
        /// 싱글플레이 전용: 대기 중인 데미지 적용 예약 목록.
        /// TickPendingHits()에서 매 프레임 타이머를 감소시켜 만료된 항목을 실제 데미지로 전환.
        /// </summary>
        private readonly List<PendingHit> _pendingHits = new List<PendingHit>();

        // TickPendingHits가 이번 틱 만료분을 모아 동시 적용하기 위한 재사용 버퍼.
        // 수집 시점에 공격자가 살아 있었는지를 함께 기록한다.
        private readonly List<(PendingHit hit, bool attackerAliveAtCollect)> _dueHits
            = new List<(PendingHit hit, bool attackerAliveAtCollect)>();

        private sealed class SoloAttackOwner
        {
            public UnitData Unit;
            public readonly SoloAttackPlaybackClock Clock = new SoloAttackPlaybackClock();
            public bool Retired, NativeConfirmed;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            public int Lines, Omitted, FormatRejected;
#endif
        }
        private readonly Dictionary<int, SoloAttackOwner> _soloAttackOwners = new Dictionary<int, SoloAttackOwner>();

        private SoloAttackOwner SoloOwner(UnitData unit)
        {
            if (!_soloAttackOwners.TryGetValue(unit.Id, out SoloAttackOwner owner)
                || !ReferenceEquals(owner.Unit, unit) || owner.Retired)
            {
                if (owner != null) RetireSoloOwner(owner);
                _combatTargets.Remove(unit.Id);
                owner = new SoloAttackOwner { Unit = unit };
                _soloAttackOwners[unit.Id] = owner;
            }
            return owner;
        }

        // 실제 CrossFade 시작에서만 호출한다. 타겟 교체/반복 커밋은 이 경계를 호출하지 않는다.
        public void ConfirmSoloAttackPlayback(UnitData unit, double now)
        {
            if (NetworkContext.IsNetworkActive || unit == null || unit.IsHealer || unit.Type == UnitType.TorrentSpirit) return;
            SoloAttackOwner owner = SoloOwner(unit);
            if (!SoloAttackPlaybackClock.Supports(unit.AttackCooldown, unit.HitFrameTimes))
            {
                owner.Clock.Close();
                SoloTimingTrace(owner, "legacy-offset-fallback", now, "UnsupportedOccurrence=true, ExistingTimersPreserved=true");
                return;
            }
            owner.NativeConfirmed = owner.Clock.Restart(now, unit.AttackCooldown);
            SoloTimingTrace(owner, "playback-start", now, "NativeCommand=" + owner.NativeConfirmed);
        }

        // 실제 재생 정지 관측은 미래 신규 occurrence만 이동시킨다. 기존 PendingHit의 DueAt은 불변이다.
        public void ObserveSoloAttackPause(UnitData unit, double now, bool paused)
        {
            if (NetworkContext.IsNetworkActive || unit == null
                || !_soloAttackOwners.TryGetValue(unit.Id, out SoloAttackOwner owner)
                || !ReferenceEquals(owner.Unit, unit) || owner.Retired) return;
            bool changed = owner.Clock.Paused != paused;
            owner.Clock.ObservePause(now, paused);
            if (changed && owner.Clock.Paused == paused)
                SoloTimingTrace(owner, paused ? "playback-pause" : "playback-resume", now, "PendingDueUnchanged=true");
        }

        public void CloseSoloAttackPlayback(UnitData unit, bool terminal)
        {
            if (NetworkContext.IsNetworkActive || unit == null
                || !_soloAttackOwners.TryGetValue(unit.Id, out SoloAttackOwner owner)
                || !ReferenceEquals(owner.Unit, unit)) return;
            // View의 disable/rebind는 Domain 수명 종료가 아니다. 현재 살아 있는 객체의
            // 기예약 HP는 presentation 종료 뒤에도 원래 타겟/시각대로 처리한다.
            if (terminal && (!unit.IsAlive || !ReferenceEquals(_unitSpawn.GetUnit(unit.Id), unit))) RetireSoloOwner(owner);
            else { owner.Clock.Close(); SoloTimingTrace(owner, "playback-close", double.NaN, "PendingDueUnchanged=true"); }
        }

        private void RetireSoloOwner(SoloAttackOwner owner)
        {
            if (owner.Retired) return;
            owner.Retired = true; owner.Clock.Close();
            if (_soloAttackOwners.TryGetValue(owner.Unit.Id, out SoloAttackOwner current)
                && ReferenceEquals(current, owner)) _soloAttackOwners.Remove(owner.Unit.Id);
            SoloTimingTrace(owner, "owner-retired", double.NaN, "FutureOwnerInvalid=true");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameLog.Dev.Info("Combat", nameof(UnitCombatUseCase), "[UAS-SOLO-TIME] 수명 종료",
                $"Stage=end, Unit={owner.Unit.Id}, Detail={owner.Lines}, Omitted={owner.Omitted}, FormatRejected={owner.FormatRejected}, Coverage={(owner.Omitted > 0 || owner.FormatRejected > 0 ? "incomplete" : "bounded")}");
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void SoloTimingTrace(SoloAttackOwner owner, string stage, double now, string detail)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!UnitSoloPursuitStep.TakeEvidence(ref owner.Lines, ref owner.Omitted, out bool firstOmission))
            {
                if (firstOmission) GameLog.Dev.Warn("Combat", nameof(UnitCombatUseCase), "[UAS-SOLO-TIME] 상세 상한 도달",
                    $"Stage=cap, Unit={owner.Unit.Id}, Limit=64, Omitted={owner.Omitted}, Coverage=incomplete");
                return;
            }
            string data = System.FormattableString.Invariant($"Stage={stage}, Unit={owner.Unit.Id}, Type={(int)owner.Unit.Type}, Solo=true, Epoch={owner.Clock.Epoch}, Sequence={owner.Clock.Sequence}, Loop={owner.Clock.LastLoop}, Anchor={owner.Clock.Anchor:G17}, Now={now:G17}, NativeCommand={owner.NativeConfirmed}, Paused={owner.Clock.Paused}, Detail={owner.Lines}, {detail}, Coverage=bounded");
            if (!UnitSoloPursuitStep.FitsEvidence(data))
            {
                owner.FormatRejected++;
                data = $"Stage={stage}, Unit={owner.Unit.Id}, FormatRejected={owner.FormatRejected}, Coverage=incomplete";
            }
            GameLog.Dev.Info("Combat", nameof(UnitCombatUseCase), "[UAS-SOLO-TIME] 권위/표현 시각 관측", data);
#endif
        }

        // marker는 관측만 한다. 이 경계는 예약·HP·회차를 변경하지 않는다.
        public void ObserveSoloAttackMarker(UnitData unit, double now, double marker, double normalized, double rate,
            bool genuineEvent, int stateHash, int clipId)
        {
            if (NetworkContext.IsNetworkActive || unit == null
                || !_soloAttackOwners.TryGetValue(unit.Id, out SoloAttackOwner owner)
                || !ReferenceEquals(owner.Unit, unit) || owner.Retired) return;
            SoloTimingTrace(owner, "native-marker", now,
                System.FormattableString.Invariant($"Marker={marker:G17}, Normalized={normalized:G17}, Rate={rate:G17}, CallbackSource={(genuineEvent ? "event" : "fallback-current-state")}, StateHash={stateHash}, ClipId={clipId}, ReservationJoin=unassigned, ReadOnly=true"));
        }

        /// <param name="sweepReach">
        ///   도끼병 휩쓸기 전방 부채꼴 판정의 월드 반경. SpecialAttackConfig에서 주입.
        ///   미주입 시 기본값 0.75(코드 폴백, SpecialAttackConfig.asset 값과 같음) 사용. (2026-11-23 정정 — 직전 「1.0」)
        /// </param>
        /// <param name="sweepArcHalfAngle">
        ///   도끼병 휩쓸기 전방 부채꼴의 반각(도 단위). SpecialAttackConfig에서 주입.
        ///   미주입 시 기본값 120(코드 폴백) 사용.
        /// </param>
        /// <param name="waveWidth">TorrentSpirit 파도 가로 폭(월드). 미주입 시 기본값 3.</param>
        /// <param name="waveLength">TorrentSpirit 파도 전방 길이(월드). 미주입 시 기본값 3.</param>
        /// <param name="waveTravelTime">TorrentSpirit 파도 이동 시간(초). 미주입 시 기본값 0.5.</param>
        /// <param name="waveHeal">TorrentSpirit 파도 아군 회복량. 미주입 시 기본값 100(×10 스케일, 에셋 값과 같음). (2026-11-23 정정 — 직전 「10」)</param>
        /// <param name="bloomHealAmount">BloomFairy 지속 회복(HoT) 총량(HP). 미주입 시 기본값 200(×10 스케일, 에셋 값과 같음). (2026-11-23 정정 — 직전 「20」)</param>
        /// <param name="bloomHealDuration">BloomFairy 지속 회복(HoT) 지속시간(초). 미주입 시 기본값 3.</param>
        /// <param name="blastRadius">MushroomBomber 착탄 폭발 판정 반경(월드). 미주입 시 기본값 1.0.</param>
        /// <param name="blastDotPerSecond">MushroomBomber 착탄 DoT 초당 피해(HP/초). 미주입 시 기본값 20(×10 스케일, 에셋 값과 같음). (2026-11-23 정정 — 직전 「2」)</param>
        /// <param name="blastDotDuration">MushroomBomber 착탄 DoT 지속시간(초). 미주입 시 기본값 3.</param>
        /// <param name="infernoDotPerSecond">InfernoSpirit 단일 대상 DoT 초당 피해(HP/초). 미주입 시 기본값 50(×10 스케일, 에셋 값과 같음). (2026-11-23 정정 — 직전 「5」)</param>
        /// <param name="infernoDotDuration">InfernoSpirit 단일 대상 DoT 지속시간(초). 미주입 시 기본값 3.</param>
        /// <param name="quakeRadius">QuakeSpirit 착탄 즉발 스플래시 판정 반경(월드). 미주입 시 기본값 1.0.</param>
        /// <param name="quakeSplashRatio">QuakeSpirit 착탄 스플래시 피해 비율(공격력 대비, 올림 적용). 미주입 시 기본값 0.5.</param>
        public UnitCombatUseCase(
            HexGrid grid,
            UnitSpawnUseCase unitSpawn,
            BuildingPlacementUseCase buildingPlacement,
            IEntityPositionProvider positionProvider,
            IHexCoordinateMapper mapper,
            // [2026-11-23 기본값 정정] 아래 「= 숫자」는 값을 넘기지 않고 이 클래스를 만들 때만 쓰이는 대체값이다.
            //   실제 게임은 GameBootstrapper.Setup 이 SpecialAttackConfig.asset 의 값을 읽어 전부 넘기므로 이 숫자를 쓰지 않는다.
            //   예전 숫자 5개(휩쓸기 반경 1.0 · 파도 회복 10 · 꽃요정 회복 20 · 버섯 독 2 · 지옥불 화상 5)는
            //   ×10 스케일 이전 값이거나 에셋과 달라, 에셋 값(0.75 · 100 · 200 · 20 · 50)으로 맞췄다. 옛 줄은 바로 위 주석에 남긴다.
            // float sweepReach = 1.0f,
            float sweepReach = 0.75f,
            float sweepArcHalfAngle = 120f,
            float waveWidth = 3f,
            float waveLength = 3f,
            float waveTravelTime = 0.5f,
            // float waveHeal = 10f,
            float waveHeal = 100f,
            // float bloomHealAmount = 20f,
            float bloomHealAmount = 200f,
            float bloomHealDuration = 3f,
            float blastRadius = 1.0f,
            // float blastDotPerSecond = 2f,
            float blastDotPerSecond = 20f,
            float blastDotDuration = 3f,
            // float infernoDotPerSecond = 5f,
            float infernoDotPerSecond = 50f,
            float infernoDotDuration = 3f,
            float quakeRadius = 1.0f,
            float quakeSplashRatio = 0.5f)
        {
            _grid = grid;
            _unitSpawn = unitSpawn;
            _buildingPlacement = buildingPlacement;
            _positionProvider = positionProvider;
            _combatCandidates = positionProvider as ICombatUnitCandidateSource;
            _mapper = mapper;
            _sweepReach = sweepReach;
            _sweepArcHalfAngle = sweepArcHalfAngle;
            _waveWidth = waveWidth;
            _waveLength = waveLength;
            _waveTravelTime = waveTravelTime;
            _waveHeal = waveHeal;
            // 회복 총량은 정수 HP로 다룬다(반올림). 지속시간은 초 단위 실수.
            _bloomHealAmount = Mathf.Max(0, Mathf.RoundToInt(bloomHealAmount));
            _bloomHealDuration = bloomHealDuration;
            // 착탄 DoT 튜닝값 — 반경/초당 피해/지속. 실제 계산(총량·틱당 피해)은 ApplyBlastDot에서 수행.
            _blastRadius = blastRadius;
            _blastDotPerSecond = blastDotPerSecond;
            _blastDotDuration = blastDotDuration;
            // InfernoSpirit 단일 대상 DoT 튜닝값(초당 피해/지속). MushroomBomber와 값 분리(회귀 방지).
            _infernoBurnEffect = new InfernoBurnEffect(infernoDotPerSecond, infernoDotDuration);
            // QuakeSpirit 착탄 즉발 스플래시 튜닝값(반경/비율). 실제 피해량은 ApplyQuakeSplash에서 올림 계산.
            _quakeAreaEffect = new QuakeAreaEffect(quakeRadius, quakeSplashRatio);
        }

        // ====================================================================
        // [Phase 2] 연구소 강화 UseCase 주입 및 조회 헬퍼
        // ====================================================================

        /// <summary>
        /// 팀별 강화 레벨 UseCase를 주입한다. GameBootstrapper(조합 루트)에서 게임 시작 시 1회 호출.
        /// 미주입(null) 상태에서는 모든 강화 조회가 기본값(Lv0)으로 동작하여 기존 전투와 동일하다(하위호환).
        /// </summary>
        /// <param name="upgrade">팀별 강화 상태 UseCase.</param>
        public void SetUpgradeUseCase(UnitUpgradeUseCase upgrade)
        {
            _upgrade = upgrade;
        }

        /// <summary>
        /// 타입 C 스킬 상태효과 시스템을 주입한다. GameBootstrapper(조합 루트)에서 게임 시작 시 1회 호출.
        /// 미주입(null) 상태에서는 모든 상태 배율이 1, 공격 게이트가 항상 통과 → 기존 전투와 완전히 동일(하위호환).
        /// </summary>
        /// <param name="statusSystem">유닛별 상태효과 시스템.</param>
        public void SetStatusEffectSystem(StatusEffectSystem statusSystem)
        {
            _statusSystem = statusSystem;
            // [2026-11-10 강화 스킬 진단 [SKILL-BUFF]] 상태 틱마다 만료 · 사망 · 새 유닛을 살피는 진단 감시자를 건다
            //   (에디터 · 개발 빌드 전용 — 릴리스에서는 이 호출이 사라진다. UnitCombatUseCase.SkillBuffDiagnostics.cs).
            DiagAttachSkillBuffTickListener(statusSystem);
        }

        // ====================================================================
        // [2026-11-11 지속 상태 구역] 구역 서비스 — 서리 감옥 · 수액 늪의 유닛별 효과(이동 배율 · 공격 가능) 조회.
        //   GameBootstrapper가 SetSkillZoneSystem으로 주입한다(미주입 · 구역 없음이면 배율 1 · 공격 가능 — 기존 전투와 동일).
        //   접근자 두 곳(GetUnitMoveSpeedMultiplier · CanAttack)만 이 서비스를 읽는다(사용자 결정 Z-1 Z3).
        // ====================================================================
        private SkillZoneSystem _zoneSystem;

        /// <summary>
        /// 지속 상태 구역 서비스를 주입한다. GameBootstrapper(조합 루트)에서 맵마다 1회 호출(SkillActivationUseCase와 같은 인스턴스).
        /// 미주입(null)이면 구역 효과가 없다 → 기존 전투 · 이동과 완전히 동일(하위호환).
        /// </summary>
        /// <param name="zoneSystem">같은 경기의 구역 서비스.</param>
        public void SetSkillZoneSystem(SkillZoneSystem zoneSystem)
        {
            _zoneSystem = zoneSystem;
        }

        // ====================================================================
        // [2026-11-16 지원 스킬 새 상태 Task 단계 A — 구현 단위 A-2] 지원 스킬 효과 서비스 — 대지의 갑주(받는 피해 배율) 조회.
        //   GameBootstrapper가 SetSupportSkillEffectSystem으로 주입한다. 피해 지점 4곳(이 클래스)의 TakeDamage 줄이
        //   단일 헬퍼 IncomingDamage.Apply로 바뀌었고, 헬퍼가 이 서비스에 배율을 묻는다. 미주입(null) · 효과 없음이면 배율을 곱하지 않는다
        //   → 기존 피해와 완전히 같다(회귀 안전). 탑 피해 2곳은 TowerCombatUseCase가 같은 인스턴스를 받는다.
        // ====================================================================
        private SupportSkillEffectSystem _supportEffects;

        /// <summary>
        /// 지원 스킬 효과 서비스를 주입한다(GameBootstrapper에서 맵마다 1회 — SkillActivationUseCase · TowerCombatUseCase와 같은 인스턴스).
        /// 미주입(null)이면 받는 피해 배율이 없다 → 기존 전투와 완전히 동일(하위호환). 생성자는 바꾸지 않는다(Editor fixture 보호).
        /// </summary>
        /// <param name="supportEffects">같은 경기의 지원 스킬 효과 서비스.</param>
        public void SetSupportSkillEffectSystem(SupportSkillEffectSystem supportEffects)
        {
            _supportEffects = supportEffects;
        }

        // [2026-11-16 진단 분류] 지금 처리 중인 피해가 도끼병 휩쓸기(SpecialAttackContext의 2-인자 피해 다리)에서 왔는가.
        //   피해 지점 ①의 진단 Writer=Sweep을 가르는 데만 쓴다(피해 계산 · 판정과 무관). 휩쓸기 경로의 3-인자 오버로드가 켜고 끈다.
        private bool _sweepVictimInProgress;

        // 피해 지점 ①(ApplyDamageToVictim)의 진단 분류 — 파도 > 투사체 착탄 > 휩쓸기 > 직접 공격 순서로 가른다.
        private IncomingDamageWriter ResolveVictimWriter(ActiveWave presentationWave)
        {
            if (presentationWave != null) return IncomingDamageWriter.Wave;
            if (ProjectileImpactInProgress) return IncomingDamageWriter.Projectile;
            if (_sweepVictimInProgress) return IncomingDamageWriter.Sweep;
            return IncomingDamageWriter.Direct;
        }

        // [진단] 구역 이동 표본(에디터 · 개발 빌드 전용 — 계산식에는 관여하지 않는다).
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DiagSampleZoneMove(UnitData unit, float zoneMul, float totalMul)
        {
            try
            {
                float researchMul = _upgrade != null ? _upgrade.GetMoveSpeedMultiplier(unit.Team, unit.Type) : 1f;
                float statusMul = _statusSystem != null ? _statusSystem.GetMoveSpeedMultiplier(unit.Id) : 1f;
                _zoneSystem?.DiagSampleMove(unit, researchMul, statusMul, zoneMul, totalMul, _mapper != null ? _mapper.TileHeight : 0f);
            }
            catch { /* 진단 전용 — 이동을 막지 않는다 */ }
        }

        // [진단 L4] 구역 공격 관문 차단 계수 — "사거리 안에 적이 있어 공격하려던" 경우만 센다(에디터 · 개발 빌드 전용).
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DiagZoneGateBlocked(UnitData unit)
        {
            try
            {
                if (_zoneSystem == null || unit.IsHealer || !HasEnemyInRange(unit)) return;
                _zoneSystem.DiagNoteGateBlocked(unit.Id);
            }
            catch { /* 진단 전용 — 공격 판정을 막지 않는다 */ }
        }

        /// <summary>
        /// 공격자의 "유효 공격력" = 기본 공격력 × 팀 공격 연구 배율 × 상태 공격 배율(곱연산 — 확정 9-4).
        /// _upgrade 미주입 시 기본 공격력, _statusSystem 미주입/무상태 시 상태 배율 1 → 기존과 동일(하위호환).
        /// </summary>
        private int EffectiveAttack(UnitData attacker)
        {
            if (attacker == null) return 0;

            // [2026-10-20 서버 권위 투사체 — Q3 Persist] 투사체 착탄 피해를 적용하는 그 순간에는
            //   "발사 때 저장한 공격력"을 쓴다. 비행 중 공격자가 죽거나(연구 레벨·버프 조회 불가) 상태가 바뀌어도
            //   발사 순간의 공격력으로 맞는다. 같은 공격자 객체일 때만 적용되며, 다른 모든 경로는 아래 기존 계산 그대로다.
            if (_projectileImpactAttacker != null && ReferenceEquals(attacker, _projectileImpactAttacker))
                return _projectileImpactAttackPower;

            int baseAttack = _upgrade != null
                ? _upgrade.GetEffectiveAttack(attacker.Team, attacker.Type)
                : attacker.AttackPower;

            // [스킬] 상태 공격 배율 합성(버프 m>1 / 디버프 m<1). 무상태면 1 → baseAttack 그대로.
            if (_statusSystem == null) return baseAttack;
            float statusMul = _statusSystem.GetAttackMultiplier(attacker.Id);

            // [2026-11-10 강화 스킬 진단 L3 · L5-b] 버프 대상의 첫 공격 표본 1줄을 남기려고 반환 값을 한 번 변수에 담는다.
            //   계산식은 그대로다(진단 호출은 에디터 · 개발 빌드에서만 남는다).
            if (statusMul == 1f) // 무변경 보장(부동소수 개입 없음).
            {
                DiagSampleSkillBuffAttack(attacker, baseAttack, statusMul, baseAttack);
                return baseAttack;
            }
            int effectiveAttack = Mathf.Max(0, Mathf.RoundToInt(baseAttack * statusMul));
            DiagSampleSkillBuffAttack(attacker, baseAttack, statusMul, effectiveAttack);
            return effectiveAttack;
        }

        /// <summary>
        /// 유닛의 이동속도 배율 = 팀 이동 연구 배율 × 상태 이동 배율(곱연산 — 확정 9-4·9-5).
        /// Presentation(UnitView)이 실제 이동 속도 산출에 곱한다. 빙결(Freeze) 상태면 상태 배율이 0 → 완전 정지.
        /// _upgrade 미주입 시 연구 배율 1, _statusSystem 미주입/무상태 시 상태 배율 1 → 기존과 동일(하위호환).
        /// </summary>
        /// <param name="unit">이동 중인 유닛.</param>
        /// <returns>기본 이동속도에 곱할 배율(0 = 빙결, 1.000 ~ 1.320 = 무상태/연구).</returns>
        public float GetUnitMoveSpeedMultiplier(UnitData unit)
        {
            if (unit == null) return 1f;

            float mul = _upgrade != null ? _upgrade.GetMoveSpeedMultiplier(unit.Team, unit.Type) : 1f;

            // [스킬] 상태 이동 배율 합성(둔화 0<m<1 / 빙결 0). 무상태면 1 → 연구 배율 그대로.
            if (_statusSystem != null)
            {
                float statusMoveMul = _statusSystem.GetMoveSpeedMultiplier(unit.Id);
                mul *= statusMoveMul;
                // [2026-11-10 강화 스킬 진단 L4 · L5-b] 버프 대상의 첫 이동 배율 조회 표본 1줄(에디터 · 개발 빌드 전용).
                DiagSampleSkillBuffMove(unit, statusMoveMul, mul);
            }

            // [2026-11-11 지속 상태 구역 — 사용자 결정 Z-1 Z3 · Z-6] 구역 이동 배율 합성(서리 감옥 0 · 수액 늪 0.4).
            //   「연구 × 상태 × 구역」 곱 — 순풍(상태 1.3) 유닛이 수액 늪(구역 0.4)에 들어오면 0.52, 나가면 다시 1.3.
            //   구역 효과를 받지 않는 유닛은 1이 돌아오고, 1이면 곱하지 않는다 → 기존 값과 비트 단위로 같다(회귀 안전).
            //   빙결 정지 애니메이션(UnitView.SetFrozenAnimation)은 이 반환값이 0인 것을 보고 켜진다 — 따로 연결할 것이 없다.
            if (_zoneSystem != null)
            {
                float zoneMoveMul = _zoneSystem.GetMoveSpeedMultiplier(unit.Id);
                if (zoneMoveMul != 1f) mul *= zoneMoveMul;
                // [진단 L5 · L6 · L9] 구역 안 첫 조회 · 걸어 나간 뒤 첫 조회 표본(에디터 · 개발 빌드 전용).
                DiagSampleZoneMove(unit, zoneMoveMul, mul);
            }
            return mul;
        }

        /// <summary>
        /// 유닛이 지금 공격할 수 있는지(신규 게이트 — 규칙 13). 빙결/기절 상태면 false를 반환해 공격을 봉쇄한다.
        /// _statusSystem 미주입/무상태 시 항상 true → 기존 전투와 완전히 동일(하위호환).
        /// </summary>
        /// <param name="unit">공격 시도 유닛.</param>
        /// <returns>공격 가능하면 true, 빙결/기절이면 false.</returns>
        public bool CanAttack(UnitData unit)
        {
            if (unit == null) return false;

            // [2026-11-11 지속 상태 구역 — Z-1 Z3] 서리 감옥 구역 안이면 공격 불가(구역 서비스가 따로 든 빙결).
            //   구역 밖 · 수액 늪 · 구역 없음이면 true라 아래 기존 상태 판정이 그대로 결과를 정한다(회귀 안전).
            if (_zoneSystem != null && !_zoneSystem.CanAttack(unit.Id))
            {
                // [진단 L4] 사거리 안 적이 있는데 구역 때문에 막힌 횟수(줄 없음 — 구역 끝 줄에 합계만).
                DiagZoneGateBlocked(unit);
                return false;
            }

            if (_statusSystem == null) return true;

            return _statusSystem.CanAttack(unit.Id);
        }

        /// <summary>
        /// 자연회복(초월계 전용 상시 HoT)을 서버 틱마다 적용한다. BloomFairy 힐(_activeTimedEffects)과
        /// 완전히 분리된 독립 채널로, 서로 덮어쓰지 않는다(규칙 7).
        ///
        /// 동작: 팀별 회복량(HP/s = 3×레벨)을 소수점 누적(ResourceUseCase 수입 누적과 동일 패턴)하고,
        ///   정수 HP가 쌓일 때마다 그 팀의 살아있는 초월 유닛 전체를 그만큼 회복(MaxHp 클램프)한다.
        ///   레벨 0이면 무동작. 풀피 유닛은 자연 무동작.
        ///
        /// 호출 위치(서버 전용, 이중 틱 금지):
        ///   - 싱글플레이: GameBootstrapper.Update()(!IsNetworkMode).
        ///   - 멀티플레이: NetworkCombatController.TickCombat()(IsServer).
        /// </summary>
        /// <param name="dt">경과 시간(초).</param>
        public void TickNaturalRegen(float dt)
        {
            if (_upgrade == null || _unitSpawn == null) return;
            ApplyTeamRegen(TeamId.Blue, ref _regenAccumBlue, dt);
            ApplyTeamRegen(TeamId.Red, ref _regenAccumRed, dt);
        }

        // 팀 하나의 자연회복 누적·적용. 정수 HP가 쌓이면 그 팀 초월 유닛 전체에 일괄 회복.
        private void ApplyTeamRegen(TeamId team, ref float accum, float dt)
        {
            int perSecond = _upgrade.GetRegenPerSecond(team);
            if (perSecond <= 0)
            {
                accum = 0f; // 레벨 0이면 누적도 리셋(다음 연구 시 깔끔히 시작).
                return;
            }

            accum += perSecond * dt;
            int wholeHp = (int)accum;
            if (wholeHp <= 0) return;
            accum -= wholeHp;

            // 회복 대상(살아있고 풀피 아닌 초월 유닛) 선수집 후 일괄 적용(순회 중 변경 회피).
            _regenBuffer.Clear();
            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (unit == null || !unit.IsAlive) continue;
                if (unit.Team != team) continue;
                if (!UpgradeGroupHelper.IsTranscendence(unit.Type)) continue;
                if (unit.Hp >= unit.MaxHp) continue;
                _regenBuffer.Add(unit);
            }

            for (int i = 0; i < _regenBuffer.Count; i++)
            {
                // healer=null(자연회복은 시전자 없음). showText=false로 매 틱 힐 텍스트 스팸 방지.
                // [2026-11-17 단계 B] 출처 Natural을 넘긴다(받는 회복 배율 진단 Source=Natural — 계산은 같다).
                ApplyHealToUnit(null, _regenBuffer[i], wholeHp, showText: false, ampSource: HealAmpSource.Natural);
            }
        }

        // ====================================================================
        // 사거리 계산 헬퍼
        // ====================================================================

        /// <summary>
        /// 공격자의 사거리 기반으로 유닛/건물 타겟에 대한 최대 판정 거리를 계산.
        ///
        /// FindFirstEnemyTarget, FindFirstEnemyInDetectRange, IsTargetInRange 세 메서드가
        /// 동일한 "근접/원거리 분기 + 건물 여유 거리" 패턴을 공유하므로 단일 메서드로 통합.
        ///
        /// - 공격 판정(isDetect=false): 근접(AttackRange &lt; 1.0)은 MeleeContactDist,
        ///   원거리는 AttackRange × TileHeight. 건물은 +BuildingDetectionRadius.
        /// - 감지 판정(isDetect=true): DetectRange × TileHeight (근접/원거리 동일).
        ///   건물은 +BuildingDetectionRadius.
        /// </summary>
        /// <param name="attacker">공격자 유닛 데이터.</param>
        /// <param name="isDetect">
        ///   true: 감지 사거리(DetectRange) 기준 계산.
        ///   false: 공격 사거리(AttackRange) 기준 계산.
        /// </param>
        /// <returns>
        /// (unitMaxDist, buildingMaxDist) 튜플.
        /// Epsilon(0.05f) 포함 — 부동소수점 경계 오차 방지.
        /// </returns>
        private (float unitMaxDist, float buildingMaxDist) CalculateRangeLimits(
            UnitData attacker, bool isDetect)
        {
            // 부동소수점 오차 방지용 여유값 (Pistoleer 0.866 = FlatTop 인접 거리 경계 케이스)
            const float Epsilon = 0.05f;

            float baseDist;

            if (isDetect)
            {
                // 감지 판정: 근접/원거리 구분 없이 DetectRange × TileHeight 사용.
                // [2026-05-11 통합] 모든 유닛이 동일한 감지 공식 사용.
                baseDist = attacker.DetectRange * _mapper.TileHeight;
            }
            else
            {
                // 공격 판정: 근접 유닛은 MeleeContactDist, 원거리는 AttackRange × TileHeight.
                // 근접 유닛(AttackRange < 1.0)은 두 유닛 메시가 시각적으로 닿는 0.3f 거리 사용.
                bool isMelee = attacker.AttackRange < 1.0f;
                baseDist = isMelee
                    ? MeleeContactDist
                    : attacker.AttackRange * _mapper.TileHeight;
            }

            float unitMaxDist = baseDist + Epsilon;
            // 건물 메시가 유닛보다 크므로 BuildingDetectionRadius만큼 일찍 감지/공격 시작.
            float buildingMaxDist = baseDist + BuildingDetectionRadius + Epsilon;

            return (unitMaxDist, buildingMaxDist);
        }

        /// <summary>
        /// 유닛의 사거리 내에 적이 있으면 공격을 실행.
        /// 이동 완료 후 UnitView에서 호출.
        ///
        /// 멀티플레이 모드에서는 서버만 전투를 처리하여 권위 있는 판정 보장.
        /// 클라이언트는 UnitView 애니메이션(시각 효과)만 처리하고 데미지는 서버에 위임.
        /// </summary>
        /// <returns>공격 성공 시 (타겟 Id, 타겟이 유닛인지 여부) 튜플, 실패 시 null</returns>
        public (int id, bool isUnit)? TryAttack(UnitData attacker)
            => NetworkContext.IsNetworkActive ? null : TryAttack(attacker, Time.timeAsDouble);

        /// <summary>싱글 권위 시각을 명시한다. native 이벤트는 이 시각/피해 writer를 대체하지 않는다.</summary>
        public (int id, bool isUnit)? TryAttack(UnitData attacker, double now)
        {
            if (attacker == null || !attacker.IsAlive) return null;
            if (double.IsNaN(now) || double.IsInfinity(now) || now < 0) return null;

            // 멀티플레이 모드에서는 서버/클라이언트 구분 없이 TryAttack 완전 차단.
            // 네트워크 모드에서 데미지는 NetworkCombatController가 단독으로 처리하며,
            // HitFrameTimes 배열의 각 타이머 후 ApplyAttackDamage를 호출하는 것이 규칙.
            // HOST(서버)도 TryAttack을 통해 즉시 데미지를 주면 규칙 2 위반(이중 데미지 + 타이밍 불일치).
            if (NetworkContext.IsNetworkActive) return null;

            // [스킬] 빙결/기절 상태면 공격 불가(규칙 13). 무상태면 항상 통과 → 기존과 동일.
            if (!CanAttack(attacker)) return null;

            // 이 진입점은 공격 요청을 처리한다. 회복 시전은 별도 진입점에서 처리한다.
            UnitAttackDeliveryRoute route = UnitAttackDeliveryPolicy.Resolve(attacker.Type, isHealer: false);
            bool absoluteSolo = route != UnitAttackDeliveryRoute.TravelingWave && !attacker.IsHealer
                && SoloAttackPlaybackClock.Supports(attacker.AttackCooldown, attacker.HitFrameTimes);
            SoloAttackOwner soloOwner = absoluteSolo ? SoloOwner(attacker) : null;
            if (absoluteSolo && soloOwner.Clock.Active)
                attacker.AttackCooldownRemaining = (float)soloOwner.Clock.Remaining(now);

            // 쿨다운 중이면 공격 불가
            if (attacker.AttackCooldownRemaining > 0f) return null;

            // IDamageable을 구현하는 모든 적을 찾도록 로직 변경
            IDamageable target = FindFirstEnemyTarget(attacker);
            if (target == null) return null;

            int targetId = target.Id;
            bool targetIsUnit = target is UnitData;

            // 싱글도 표시 시작/cooldown 전에 실제 파도 예약을 확보한다.
            bool torrentReserved = route == UnitAttackDeliveryRoute.TravelingWave;
            if (torrentReserved && !TryReserveTorrentLaunch(
                    attacker, targetId, targetIsUnit, now, 0d))
                return null;

            // [2026-10-20 서버 권위 투사체 — RM-1] 투사체 유닛(ServerProjectileDeliveryPolicy 분류 — 7종)은
            //   타격 순간 피해(PendingHit) 대신 "발사 예약"을 만든다. 피해는 착탄 시각에 기존 writer가 준다.
            //   예약 자리(용량)는 전투 이벤트·쿨다운 커밋 전에 먼저 확인한다 — 자리가 없으면 이번 공격을 시작하지 않는다.
            //   🔴 비투사체 유닛(근접·총잡이 등)은 아래 기존 PendingHit 경로를 그대로 탄다 — 그 경로가 비투사체 유닛의 유일한 피해 경로다.
            bool serverProjectile = route == UnitAttackDeliveryRoute.ServerProjectile;
            if (serverProjectile && !CanReserveProjectileLaunches(
                    attacker.HitFrameTimes != null ? attacker.HitFrameTimes.Length : 1))
                return null;

            // --- 싱글플레이 전투 상태 변화 감지 및 이벤트 발행 ---
            // 멀티플레이에서는 NetworkCombatController가 _unitCombatTargets Dictionary와
            // StartCombat/ChangeTarget/StopCombat ClientRpc로 이 역할을 수행.
            if (!NetworkContext.IsNetworkActive)
            {
                if (_combatTargets.TryGetValue(attacker.Id, out var prev))
                {
                    // 이전에 전투 중이었고 타겟이 다르면 → ChangeTarget 이벤트
                    if (prev.targetId != targetId)
                    {
                        _combatTargets[attacker.Id] = (targetId, targetIsUnit);
                        GameEvents.OnCombatTargetChanged.OnNext(
                            new CombatTargetChangedEvent(attacker.Id, targetId, targetIsUnit));
                    }
                    // 같은 타겟이면 이벤트 없음 — Attack 루프가 이미 재생 중
                }
                else
                {
                    // 이전에 전투 중이 아니었으면 → StartCombat 이벤트
                    _combatTargets[attacker.Id] = (targetId, targetIsUnit);
                    GameEvents.OnCombatStarted.OnNext(
                        new CombatStartedEvent(attacker.Id, targetId, targetIsUnit));
                }
            }

            // 다중 히트 예약:
            SoloAttackOccurrence occurrence = default;
            if (absoluteSolo)
            {
                // 정상 View는 위 Start 이벤트의 실제 CrossFade에서 이미 epoch를 열었다.
                // View 부재는 기존 SOLO 피해를 막지 않되 NativeCommand=false로 관측 한계를 기록한다.
                if (!soloOwner.Clock.Active)
                {
                    soloOwner.NativeConfirmed = false;
                    if (!soloOwner.Clock.Restart(now, attacker.AttackCooldown)) return null;
                }
                long previousLoop = soloOwner.Clock.LastLoop;
                if (!soloOwner.Clock.TryCommit(now, attacker.HitFrameTimes, out occurrence)) return null;
                SoloTimingTrace(soloOwner, "commit", now,
                    System.FormattableString.Invariant($"Target={targetId}, TargetIsUnit={targetIsUnit}, FirstHit={occurrence.FirstHit}, Hits={occurrence.Due.Length}, FirstDue={occurrence.Due[0]:G17}, ReadyAt={occurrence.ReadyAt:G17}, SkippedLoops={System.Math.Max(0, occurrence.Loop - previousLoop - 1)}"));
            }
            // 공격 애니메이션 사이클 안의 각 히트 프레임마다 PendingHit을 등록한다.
            // 예) FlameSpirit은 6개 타이머가 예약되어 각각 독립적으로 데미지 적용.
            //
            // HitFrameTimes가 null이거나 비어 있으면 안전망으로 즉시 1회 데미지를 적용한다
            // (Inspector 미설정 대비).
            float[] hitTimes = attacker.HitFrameTimes;
            // [2026-10-20 단계 B 진단] 투사체 유닛 공격 1회(커밋)를 유닛 종류별로 센다(읽기 전용 — END path= 칸).
            //   비투사체 유닛은 세지 않는다.
            if (!torrentReserved) RecordProjectileUnitAttackPath(attacker.Type);
            if (torrentReserved)
            {
                // Torrent는 공통 예약 owner가 실제 wave를 발사한다.
                // 일반 solo PendingHit의 타겟 생존 gate는 유지한다.
            }
            else if (hitTimes == null || hitTimes.Length == 0)
            {
                // [서버 투사체] 타격 시각 설정이 없으면 "지금" 발사한다(옛 동작의 즉시 1회 피해 → 즉시 발사).
                if (serverProjectile)
                    TryReserveProjectileLaunch(attacker, targetId, targetIsUnit, now, 0);
                else
                    // 기존 동작 유지(즉시 1회 데미지)
                    ExecuteAttack(attacker, target);
            }
            else if (serverProjectile)
            {
                // [서버 투사체] 타격 시각(OnAttackHit offset)마다 발사 예약 1개. 시각 계산은 아래 PendingHit과 같다:
                //   절대 시계(absoluteSolo)면 SoloAttackPlaybackClock이 정한 due, 아니면 지금 + 타격 시각.
                int firstHit = absoluteSolo ? occurrence.FirstHit : 0;
                for (int i = firstHit; i < hitTimes.Length; i++)
                {
                    double due = absoluteSolo
                        ? occurrence.Due[i - firstHit]
                        : now + (hitTimes[i] > 0f ? hitTimes[i] : 0.0001f);
                    TryReserveProjectileLaunch(attacker, targetId, targetIsUnit, due, i);
                }
            }
            else
            {
                int firstHit = absoluteSolo ? occurrence.FirstHit : 0;
                for (int i = firstHit; i < hitTimes.Length; i++)
                {
                    _pendingHits.Add(new PendingHit
                    {
                        Attacker = attacker,
                        TargetId = targetId,
                        TargetIsUnit = targetIsUnit,
                        // 타이머는 0 이하에서 실행되므로, 0f인 경우 최소 1프레임 뒤 실행되도록 아주 작은 양수로 보정.
                        RemainingDelay = hitTimes[i] > 0f ? hitTimes[i] : 0.0001f,
                        AbsoluteSolo = absoluteSolo,
                        DueAt = absoluteSolo ? occurrence.Due[i - firstHit] : 0d,
                        Owner = soloOwner,
                        CapturedTarget = absoluteSolo ? target : null,
                        Epoch = occurrence.Epoch, Sequence = occurrence.Sequence,
                        Loop = occurrence.Loop, HitIndex = i
                    });
                }
            }

            // 공격 성공 → 쿨다운 시작 (TryAttack에서 한 번만 리셋)
            attacker.AttackCooldownRemaining = absoluteSolo
                ? (float)soloOwner.Clock.Remaining(now) : attacker.AttackCooldown;

            return (targetId, targetIsUnit);
        }

        /// <summary>
        /// 타겟 탐색만 수행. 데미지 없음, 쿨다운 리셋 없음.
        /// 멀티플레이 서버(NetworkCombatController)가 애니메이션 RPC를 전송하기 전에
        /// 타겟 유효성을 확인하는 용도.
        /// 타겟이 발견되면 (타겟 Id, 타겟이 유닛인지 여부) 튜플을 반환.
        ///
        /// Guard 조건은 TryAttack()과 동일:
        ///   - 공격자가 null이거나 사망 → null
        ///   - 멀티플레이 클라이언트(서버가 아닌 쪽) → null (서버 권위 보장)
        ///   - 공격 쿨다운 중 → null
        /// </summary>
        /// <param name="attacker">공격을 시도하는 유닛</param>
        /// <returns>공격 가능한 타겟이 있으면 (타겟 Id, 타겟이 유닛인지), 없으면 null</returns>
        public (int id, bool isUnit)? TryFindTarget(UnitData attacker)
            => TryFindTarget(attacker, out _);

        // 실제 Root writer가 위치 변경 전/후 호출한다. 원래 provider getter 계약은 불변이다.
        public void CombatPoseChanging(UnitData unit, int rootInstanceId)
            => _combatCandidates?.UnitPoseChanging(unit, rootInstanceId);
        public void CombatPoseChanged(UnitData unit, int rootInstanceId, Vector3 worldPosition)
            => _combatCandidates?.UnitPoseChanged(unit, rootInstanceId, worldPosition);
        public void ObserveCombatSpatialEnd()
        {
            _combatCandidates?.ObserveCombatIndexEnd();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // 같은 경기 종료 진입점만 재사용한다. 힐 진단은 공간 인덱스와 별도 scope/수치다.
            ObserveHealPresenceEnd();
#endif
        }


        /// <summary>
        /// 기존 타겟 검색 결과와 함께, 사거리 검색이 정상 완료되었는지를 돌려준다.
        /// 적이 없어 null이어도 검색은 끝났으므로 같은 동기 호출에서 재검색할 필요가 없다.
        /// 쿨다운·권한·사망 등으로 검색을 생략한 null과 구분하며, 틱 사이에 결과를 캐시하지 않는다.
        /// 기존 1인자 진입점의 검사 순서와 최근접 선택 구현은 이 오버로드에 그대로 유지한다.
        /// </summary>
        public (int id, bool isUnit)? TryFindTarget(UnitData attacker, out bool rangeQueryPerformed)
        {
            rangeQueryPerformed = false;
            if (attacker == null || !attacker.IsAlive) return null;

            // 멀티플레이 모드에서는 서버만 전투 처리.
            // NetworkContext 정적 홀더로 Application → Infrastructure 역방향 의존 방지.
            if (NetworkContext.IsNetworkActive && !NetworkContext.IsNetworkServer) return null;

            // 쿨다운 중이면 공격 불가
            if (attacker.AttackCooldownRemaining > 0f) return null;

            // 사거리 내 가장 가까운 적 탐색 (데미지 미적용)
            IDamageable target = FindFirstEnemyTarget(attacker);
            rangeQueryPerformed = true;
            if (target == null) return null;

            return (target.Id, target is UnitData);
        }

        /// <summary>
        /// 쿨다운과 무관하게 사거리 내 가장 가까운 적을 반환.
        /// 공격 권한(서버/클라이언트) 체크 없이 순수하게 적 탐색만 수행.
        ///
        /// 사용처:
        ///   1. OnUnitEnteredCombatHandler — 쿨다운 중 적 감지 시 타겟 ID 확보 (StartCombatClientRpc 전송)
        ///   2. TickCombat — 쿨다운 중 타겟 변경 감지 (ChangeTargetClientRpc 전송)
        ///
        /// TryFindTarget과의 차이:
        ///   TryFindTarget: 서버 권한 체크 + 쿨다운 체크 포함 → 쿨다운 중이면 null
        ///   FindNearestEnemy: 쿨다운 체크 없음 → 사거리 내 적이 있으면 항상 반환
        /// </summary>
        /// <param name="attacker">탐색 기준이 되는 유닛</param>
        /// <returns>사거리 내 가장 가까운 적이 있으면 (타겟 Id, 타겟이 유닛인지), 없으면 null</returns>
        public (int id, bool isUnit)? FindNearestEnemy(UnitData attacker)
        {
            if (attacker == null || !attacker.IsAlive) return null;

            IDamageable target = FindFirstEnemyTarget(attacker);
            if (target == null) return null;

            return (target.Id, target is UnitData);
        }

        /// <summary>
        /// 실제 데미지를 적용하는 메서드.
        /// 각 히트 프레임(HitFrameTimes의 원소마다) 딜레이가 만료된 시점에 호출된다.
        ///
        /// 호출 경로:
        ///   - 싱글플레이: TickPendingHits()에서 만료된 PendingHit 항목별로 호출.
        ///   - 멀티플레이: NetworkCombatController.DelayedAttackDamage 코루틴(히트 개수만큼)에서 호출.
        ///
        /// 타겟 고정(Target Lock) 설계:
        ///   공격 모션을 시작한 순간 타겟이 확정되지만 명중까지 보장하지는 않는다.
        ///   멀티플레이 경로는 타격 순간 서버 권위 사거리·방향 승인을 받은 경우에만
        ///   아래의 단일 Legacy writer가 피해를 적용한다.
        ///
        /// 쿨다운 리셋 규칙:
        ///   쿨다운은 공격 모션이 시작되는 순간(=TryAttack 또는 NetworkCombatController.ExecuteAttack) 한 번만 리셋.
        ///   다중 히트의 경우 각 히트마다 이 메서드가 여러 번 호출되므로 여기서 리셋하면
        ///   마지막 히트 시점에 쿨다운이 다시 처음으로 돌아가는 문제가 발생한다.
        ///   따라서 이 메서드는 데미지만 적용하고 쿨다운을 건드리지 않는다.
        /// </summary>
        /// <param name="attacker">공격하는 유닛</param>
        /// <param name="targetId">타겟 엔티티의 Id</param>
        /// <param name="targetIsUnit">true=유닛, false=건물</param>
        public void ApplyAttackDamage(UnitData attacker, int targetId, bool targetIsUnit)
        {
            ApplyAttackDamageCore(
                attacker,
                targetId,
                targetIsUnit,
                updateLegacyDomainFacing: true,
                presentationResultKey: default);
        }

        /// <summary>
        /// 기존 피해 writer가 실제로 어느 종료 경로를 탔는지 호출자에게 명시적으로 돌려주는
        /// 관측 오버로드다. HP 전후 값을 바깥에서 추정하지 않으며, 기존 void API와 피해·이벤트
        /// 실행 순서는 완전히 동일하다. Tracer C는 이 결과를 진단에만 사용한다.
        /// </summary>
        public AttackDamageObservation ApplyAttackDamageObserved(
            UnitData attacker,
            int targetId,
            bool targetIsUnit)
            => ApplyAttackDamageObserved(
                attacker, targetId, targetIsUnit, AttackDamageApplyStatus.Applied);

        /// <summary>
        /// 멀티플레이 Impact 경계가 확정한 서버 권위 승인 결과를 받아 실제 피해 적용 여부를
        /// 결정하는 단일 writer 진입점이다. Applied는 "피해 적용을 시도해도 됨"을 뜻하며,
        /// 나머지 상태는 HP와 이벤트를 변경하지 않고 그대로 관측 결과로 반환한다.
        /// </summary>
        public AttackDamageObservation ApplyAttackDamageObserved(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            AttackDamageApplyStatus authorizationStatus)
        {
            if (authorizationStatus != AttackDamageApplyStatus.Applied)
            {
                bool recognizedRejection = authorizationStatus
                        == AttackDamageApplyStatus.AttackerUnavailable
                    || authorizationStatus == AttackDamageApplyStatus.TargetUnavailable
                    || authorizationStatus == AttackDamageApplyStatus.CombatConditionFailed
                    || authorizationStatus == AttackDamageApplyStatus.AuthorizationUnavailable
                    || authorizationStatus == AttackDamageApplyStatus.PoseUnavailable;
                return AttackDamageObservation.Unavailable(
                    recognizedRejection
                        ? authorizationStatus
                        : AttackDamageApplyStatus.AuthorizationUnavailable);
            }

            // 멀티플레이 NetworkCombatController는 서버 Simulation Root 정렬을 이미 완료했으므로
            // 피해 경계에서 타일 기반 Facing을 다시 쓰지 않는다.
            return ApplyAttackDamageCore(
                attacker,
                targetId,
                targetIsUnit,
                updateLegacyDomainFacing: false,
                presentationResultKey: default);
        }

        /// <summary>
        /// C3가 서버 권위 결과와 기존 피격 표현을 정확히 연결할 수 있도록 정규 결과 키를
        /// 이벤트에 싣는 관측 오버로드다. 키는 피해 승인이나 계산에 사용하지 않는다.
        /// </summary>
        public AttackDamageObservation ApplyAttackDamageObserved(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            AttackDamageApplyStatus authorizationStatus,
            AttackResultKey presentationResultKey)
        {
            if (!presentationResultKey.IsValid)
                return ApplyAttackDamageObserved(
                    attacker, targetId, targetIsUnit, authorizationStatus);
            if (authorizationStatus != AttackDamageApplyStatus.Applied)
                return ApplyAttackDamageObserved(
                    attacker, targetId, targetIsUnit, authorizationStatus);
            return ApplyAttackDamageCore(
                attacker,
                targetId,
                targetIsUnit,
                updateLegacyDomainFacing: false,
                presentationResultKey: presentationResultKey);
        }

        /// <summary>
        /// 기존 단일 피해 writer를 그대로 한 번 실행하면서, 그 호출 안에서 실제 적용된 주 대상과
        /// 동기 AoE 피해를 완결된 read-only 목록으로 돌려준다. 수집 실패는 피해를 되돌리지 않으며
        /// 완료 묶음 전송만 fail-closed한다.
        /// </summary>
        public AttackDamagePresentationBundleObservation ApplyAttackDamageObservedWithPresentationBundle(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            AttackDamageApplyStatus authorizationStatus,
            AttackResultKey presentationResultKey,
            IDamageable expectedTarget = null)
        {
            if (!presentationResultKey.IsValid)
            {
                AttackDamageObservation invalidScopeObservation = ApplyAttackDamageObserved(
                    attacker, targetId, targetIsUnit, authorizationStatus);
                return new AttackDamagePresentationBundleObservation(
                    invalidScopeObservation, System.Array.Empty<AppliedAttackPresentationFact>(),
                    AttackDamagePresentationBundleStatus.InvalidScope);
            }

            // 권위 Miss/취소는 적용 피해가 없으므로 빈 manifest가 완결 상태다.
            if (authorizationStatus != AttackDamageApplyStatus.Applied)
            {
                AttackDamageObservation rejected = ApplyAttackDamageObserved(
                    attacker, targetId, targetIsUnit, authorizationStatus);
                return new AttackDamagePresentationBundleObservation(
                    rejected, System.Array.Empty<AppliedAttackPresentationFact>(),
                    AttackDamagePresentationBundleStatus.Complete);
            }

            if (_activePresentationFactCollector != null)
            {
                AttackDamageObservation nested = ApplyAttackDamageCore(
                    attacker, targetId, targetIsUnit,
                    updateLegacyDomainFacing: false,
                    presentationResultKey: presentationResultKey, expectedTarget: expectedTarget);
                return new AttackDamagePresentationBundleObservation(
                    nested, System.Array.Empty<AppliedAttackPresentationFact>(),
                    AttackDamagePresentationBundleStatus.NestedCollection);
            }

            // 기존: 호출마다 collector + List + 초기 backing 배열을 새로 만들었다.
            // var collector = new AppliedPresentationFactCollector(
            //     attacker != null ? attacker.Id : -1, presentationResultKey);
            var collector = _idlePresentationFactCollector;
            _idlePresentationFactCollector = null; // 대여 즉시 비운다. 반환 배열을 만든 뒤까지 로컬이 소유한다.
            if (collector == null)
                collector = new AppliedPresentationFactCollector(
                    attacker != null ? attacker.Id : -1, presentationResultKey);
            try
            {
                collector.BeginReset(attacker != null ? attacker.Id : -1, presentationResultKey);
                _activePresentationFactCollector = collector;
                AttackDamageObservation primary;
                try
                {
                    primary = ApplyAttackDamageCore(
                        attacker, targetId, targetIsUnit,
                        updateLegacyDomainFacing: false,
                        presentationResultKey: presentationResultKey, expectedTarget: expectedTarget);
                }
                finally
                {
                    // 기존과 같이 writer가 끝나는 즉시 active를 해제한다(ToArray보다 먼저).
                    _activePresentationFactCollector = null;
                }

                return new AttackDamagePresentationBundleObservation(
                    primary, collector.ToArray(), collector.Status);
            }
            finally
            {
                // writer/최종 배열 생성이 실패해도 다음 scope에 이전 fact나 상태를 넘기지 않는다.
                collector.ClearScope();
                if (_idlePresentationFactCollector == null)
                    _idlePresentationFactCollector = collector;
            }
        }

        private AttackDamageObservation ApplyAttackDamageCore(
            UnitData attacker,
            int targetId,
            bool targetIsUnit,
            bool updateLegacyDomainFacing,
            AttackResultKey presentationResultKey,
            bool allowInactiveAttacker = false, AttackPresentationScope nativeAttackScope = default,
            IDamageable expectedTarget = null)
        {
            // 딜레이 동안 공격자가 사망했을 수 있으므로 재확인
            // [2026-10-20 서버 권위 투사체 — Q3 · 위험 3] 이미 "발사된" 투사체의 착탄만 allowInactiveAttacker=true로 들어온다.
            //   그때는 공격자가 죽었어도 피해를 준다(PersistsAfterSourceDeath). 그 밖의 모든 호출은 기본값 false라 예전과 같다.
            if (attacker == null || (!attacker.IsAlive && !allowInactiveAttacker))
                return AttackDamageObservation.Unavailable(
                    AttackDamageApplyStatus.AttackerUnavailable);

            // 타겟을 Id로 재탐색 — 딜레이 동안 다른 유닛에게 먼저 처치되었을 수 있음
            IDamageable target = FindTargetById(targetId, targetIsUnit);
            if (target == null || !target.IsAlive
                || (expectedTarget != null && !ReferenceEquals(target, expectedTarget)))
                return AttackDamageObservation.Unavailable(
                    AttackDamageApplyStatus.TargetUnavailable);

            // 멀티플레이 사거리·방향 검증은 이 writer를 호출하기 직전의 서버 권위 Impact
            // 승인 경계에서 끝난다. 이 메서드는 승인 후 생존 상태를 한 번 더 확인하고,
            // 실제 HP/이벤트 변경을 단 한 곳에서 수행한다.

            // 데미지 적용 + 이벤트 발행
            int hpBefore = target.Hp;
            // 사망 이벤트 구독자가 Domain/View를 제거하기 전에 이 writer가 사용할 동일한
            // Impact 스냅샷을 고정한다. 피해 적용 자체는 위치를 바꾸지 않으므로 아래 fact와
            // C2 주 결과가 같은 사건의 좌표를 공유한다.
            Vector3 impactWorld = ResolveWorldPosition(target);
            bool hasImpactPosition = WorldPointXZ.TryCreate(
                impactWorld.x, impactWorld.z, out WorldPointXZ impactPosition);
            int victimPresentationType = target is UnitData targetUnit
                ? (int)targetUnit.Type
                : target is BuildingData targetBuilding
                    ? (int)targetBuilding.Type
                    : -1;

            // [2026-11-23 연막탄 단계 S-2 — Plan P-3 · P-4] 연막 회피 관문(UnitCombatUseCase.Evasion.cs).
            //   총잡이 3종 · 유닛 대상 · 투사체 착탄 중 아님 · 맞을 유닛이 연막 안(확률 > 0)일 때만 서버가 결정적 해시로 판정한다.
            //   피했으면 ExecuteAttack(실제 피해 · 피해 이벤트 · 특수 효과)을 부르지 않고 「회피」 관측을 돌려준다
            //   → HP 그대로 · 피해 숫자 없음(피해 이벤트가 없으니 저절로) · 멀티 C2는 결과 「회피(Evaded)」로 닫는다.
            //   조건이 맞지 않으면(평상시 — 연막 없음) 판정 없이 아래 기존 줄 그대로다.
            bool evadeRolled = TryRollHitscanEvasion(
                attacker, target, presentationResultKey, out HitscanEvadeGate evadeGate);
            if (evadeRolled && evadeGate.Evaded)
            {
                DiagHitscanEvadeRoll(attacker, evadeGate, hpAfter: hpBefore);
                return new AttackDamageObservation(
                    AttackDamageApplyStatus.Evaded,
                    0,
                    Mathf.Max(0, hpBefore),
                    victimPresentationType,
                    (int)target.Team,
                    hasImpactPosition,
                    impactPosition);
            }

            ExecuteAttackWithNativeScope(
                attacker, target, updateLegacyDomainFacing, presentationResultKey, nativeAttackScope);
            int resultingHp = Mathf.Max(0, target.Hp);
            int appliedAmount = Mathf.Max(0, hpBefore - resultingHp);
            // [연막탄 S-2] 판정은 했지만 맞았다 — 피해를 준 뒤 HP로 진단 1줄(Evaded=0).
            if (evadeRolled) DiagHitscanEvadeRoll(attacker, evadeGate, hpAfter: resultingHp);

            // 쿨다운 리셋은 여기서 하지 않음 — 위 주석 참조(다중 히트 호환).
            return new AttackDamageObservation(
                AttackDamageApplyStatus.Applied,
                appliedAmount,
                resultingHp,
                victimPresentationType,
                (int)target.Team,
                hasImpactPosition,
                impactPosition);
        }

        /// <summary>
        /// 싱글플레이 전용 쿨다운 감소.
        /// GameBootstrapper.Update()에서 매 프레임 호출하여 모든 살아있는 유닛의 쿨다운을 감소.
        ///
        /// 멀티플레이에서는 NetworkCombatController.TickCombat()이 서버 Tick 주기로
        /// 직접 쿨다운을 감소시키므로, 이 메서드를 호출하면 안 됨 (이중 감소 발생).
        ///
        /// 기존 UnitView.Update()에 분산되어 있던 쿨다운 감소를 한 곳에서 일괄 처리.
        /// </summary>
        /// <param name="dt">경과 시간 (초). 일반적으로 Time.deltaTime을 전달.</param>
        public void TickCooldowns(float dt)
            => TickCooldowns(dt, Time.timeAsDouble);

        public void TickCooldowns(float dt, double now)
        {
            // View가 없는 수명도 Domain 제거/교체 시 정리한다. PendingHit은 옛 owner를
            // 잠시 보유할 수 있지만 현재 ID의 새 owner를 제거하지 않는다.
            if (!NetworkContext.IsNetworkActive)
            {
                List<SoloAttackOwner> retired = null;
                foreach (SoloAttackOwner owner in _soloAttackOwners.Values)
                    if (!owner.Unit.IsAlive || !ReferenceEquals(_unitSpawn.GetUnit(owner.Unit.Id), owner.Unit))
                        (retired ??= new List<SoloAttackOwner>()).Add(owner);
                if (retired != null) foreach (SoloAttackOwner owner in retired) RetireSoloOwner(owner);
            }
            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (!NetworkContext.IsNetworkActive
                    && SoloAttackPlaybackClock.Supports(unit.AttackCooldown, unit.HitFrameTimes)
                    && _soloAttackOwners.TryGetValue(unit.Id, out SoloAttackOwner owner)
                    && ReferenceEquals(owner.Unit, unit) && !owner.Retired && owner.Clock.Active)
                    unit.AttackCooldownRemaining = (float)owner.Clock.Remaining(now);
                else if (unit.AttackCooldownRemaining > 0f)
                    unit.AttackCooldownRemaining = Mathf.Max(0f, unit.AttackCooldownRemaining - dt);
            }
        }

        /// <summary>
        /// 싱글플레이 전용: 대기 중인 데미지 예약(PendingHit)의 타이머를 감소시키고,
        /// 만료된 항목에 대해 실제 데미지를 적용한다.
        /// GameBootstrapper.Update()에서 TickCooldowns 바로 뒤에 매 프레임 호출.
        ///
        /// 멀티플레이에서는 NetworkCombatController의 코루틴이 같은 역할을 수행하므로
        /// 이 메서드가 호출되어도 _pendingHits가 비어 있어 아무 동작도 하지 않는다
        /// (TryAttack 초입의 NetworkActive 가드로 인해 등록조차 되지 않음).
        ///
        /// 동시 적용(진영 편향 수정):
        ///   예전에는 역순으로 즉시 적용해, 같은 틱에 만료된 맞교환에서 나중 등록 쪽이
        ///   먼저 때리고 그 피해로 죽은 먼저 등록 쪽의 피해는 공격자 사망으로 취소됐다.
        ///   등록 순서는 유닛 생성·틱 순서에 기대므로 한쪽 진영에 체계적으로 유리했다.
        ///   이제 이번 틱 만료분을 먼저 수집하고(생존 판정은 수집 시점 기준),
        ///   수집 시점에 살아 있던 공격자의 주 피해는 배치 안에서 먼저 죽어도
        ///   취소되지 않는다. 수집 전에 이미 죽은 공격자의 피해는 예전처럼 취소되고,
        ///   타겟이 배치 안에서 먼저 죽은 경우의 타겟 사망 게이트도 예전과 같다.
        ///   특수 공격 AoE 핸들러의 공격자 사망 게이트(attackerMayBeInactive)도
        ///   기존 그대로라, 동시 적용 범위는 주 피해까지다.
        /// </summary>
        /// <param name="dt">경과 시간 (초). 일반적으로 Time.deltaTime을 전달.</param>
        public void TickPendingHits(float dt)
            => TickPendingHits(dt, Time.timeAsDouble);

        public void TickPendingHits(float dt, double now)
        {
            if (_pendingHits.Count == 0) return;
            _dueHits.Clear();

            // 1) 수집: 이번 틱 만료분을 분리한다. 역순 순회라 RemoveAt에도
            //    남은 인덱스가 흔들리지 않고, 수집 뒤 등록 순서로 되돌린다.
            for (int i = _pendingHits.Count - 1; i >= 0; i--)
            {
                PendingHit hit = _pendingHits[i];
                if (hit.AbsoluteSolo)
                {
                    if (!hit.Attacker.IsAlive) RetireSoloOwner(hit.Owner);
                    // CC/Stop은 기존 커밋된 피해를 취소/정지하지 않는다. 객체 교체와 사망만 분리한다.
                    if (hit.Owner.Retired || !ReferenceEquals(_unitSpawn.GetUnit(hit.Attacker.Id), hit.Attacker)
                        || !ReferenceEquals(FindTargetById(hit.TargetId, hit.TargetIsUnit), hit.CapturedTarget))
                    {
                        SoloTimingTrace(hit.Owner, "cancel-owner", now,
                            $"Target={hit.TargetId}, TargetIsUnit={hit.TargetIsUnit}, ReservedEpoch={hit.Epoch}, ReservedSequence={hit.Sequence}, Hit={hit.HitIndex}");
                        _pendingHits.RemoveAt(i); continue;
                    }
                    if (double.IsNaN(now) || double.IsInfinity(now) || now < hit.DueAt) continue;
                    _dueHits.Add((hit, true));
                    _pendingHits.RemoveAt(i); continue;
                }
                hit.RemainingDelay -= dt;

                if (hit.RemainingDelay > 0f)
                {
                    // 아직 타이머가 남음 → 감소된 값을 다시 저장(struct는 값 복사이므로 재할당 필수).
                    _pendingHits[i] = hit;
                    continue;
                }

                _dueHits.Add((hit, hit.Attacker.IsAlive));
                _pendingHits.RemoveAt(i);
            }

            // 수집은 역순이었으므로 등록 순서로 적용한다.
            _dueHits.Reverse();

            // 2) 동시 적용: 수집 시점에 살아 있던 공격자는 배치 안에서 먼저 죽어도
            //    주 피해가 취소되지 않는다(allowInactiveAttacker).
            //    쿨다운 리셋은 TryAttack()에서 이미 수행됐으므로 여기서는 하지 않음.
            for (int i = 0; i < _dueHits.Count; i++)
            {
                PendingHit hit = _dueHits[i].hit;
                bool allowInactive = _dueHits[i].attackerAliveAtCollect;
                if (hit.AbsoluteSolo)
                {
                    int hpBefore = hit.CapturedTarget.Hp;
                    AttackDamageObservation applied = ApplyAttackDamageCore(hit.Attacker,
                        hit.TargetId, hit.TargetIsUnit, updateLegacyDomainFacing: true,
                        presentationResultKey: default,
                        allowInactiveAttacker: allowInactive);
                    SoloTimingTrace(hit.Owner, "hp-dispatch", now,
                        System.FormattableString.Invariant($"Target={hit.TargetId}, TargetIsUnit={hit.TargetIsUnit}, ReservedEpoch={hit.Epoch}, ReservedSequence={hit.Sequence}, Loop={hit.Loop}, Hit={hit.HitIndex}, Due={hit.DueAt:G17}, LateMs={(now - hit.DueAt) * 1000:G17}, HpBefore={hpBefore}, HpAfter={applied.ResultingHp}, Status={applied.Status}, Damage={applied.AppliedAmount}"));
                }
                else
                {
                    ApplyAttackDamageCore(hit.Attacker, hit.TargetId, hit.TargetIsUnit,
                        updateLegacyDomainFacing: true,
                        presentationResultKey: default,
                        allowInactiveAttacker: allowInactive);
                }
            }
            _dueHits.Clear();
        }

        /// <summary>
        /// 싱글플레이 전용: 유닛의 전투 상태를 해제하고 OnCombatStopped 이벤트를 발행.
        /// MoveAlongPath에서 HasEnemyInRange가 false가 되어 전투 루프를 탈출할 때 호출.
        /// 멀티플레이에서는 NetworkCombatController가 TickCombat에서 StopCombatClientRpc를 전송하므로 불필요.
        /// </summary>
        /// <param name="unitId">전투를 종료하는 유닛의 Id</param>
        public void ClearCombatState(int unitId)
        {
            // Dictionary에서 제거 성공 = 실제로 전투 중이었음 → 이벤트 발행
            if (_combatTargets.Remove(unitId))
            {
                GameEvents.OnCombatStopped.OnNext(unitId);
            }
        }

        /// <summary>
        /// 사거리 내에 적이 존재하는지 판정만 수행 (데미지 없음, 네트워크 권한 체크 없음).
        /// 클라이언트 측 UnitView Lerp에서 시각적 전투 대기에 사용.
        /// 서버 권위 전투와 무관하게 적 존재 여부만 반환.
        /// </summary>
        public bool HasEnemyInRange(UnitData attacker)
        {
            if (attacker == null || !attacker.IsAlive) return false;
            return FindFirstEnemyTarget(attacker, default, usePositionOverride: false, stopAtFirstMatch: true) != null;
        }

        /// <summary>
        /// 아직 Simulation Root에 적용하지 않은 이동 후보 위치를 기준으로 공격 사거리 진입을
        /// 판정한다. Chase 경로의 마지막 이동과 AcquireTarget을 같은 서버 frame에서 원자적으로
        /// 커밋하기 위한 읽기 전용 seam이며, 현재 Transform이나 UnitData.Position을 변경하지 않는다.
        /// </summary>
        public bool HasEnemyInRangeAt(
            UnitData attacker,
            Vector3 attackerCandidateWorldPosition)
        {
            if (attacker == null || !attacker.IsAlive
                || float.IsNaN(attackerCandidateWorldPosition.x)
                || float.IsInfinity(attackerCandidateWorldPosition.x)
                || float.IsNaN(attackerCandidateWorldPosition.z)
                || float.IsInfinity(attackerCandidateWorldPosition.z))
            {
                return false;
            }

            return FindFirstEnemyTarget(
                attacker,
                attackerCandidateWorldPosition,
                usePositionOverride: true, stopAtFirstMatch: true) != null;
        }

        public (int id, bool isUnit)? FindNearestEnemyAt(UnitData attacker, Vector3 candidatePosition)
        {
            if (attacker == null || !attacker.IsAlive || !ProjectileLaunchPresentation.Finite(candidatePosition))
                return null;
            IDamageable target = FindFirstEnemyTarget(attacker, candidatePosition, usePositionOverride: true);
            return target != null ? (target.Id, target is UnitData) : null;
        }

        /// <summary>
        /// 감지 사거리(DetectRange) 내에 적이 있는지 판정.
        ///
        /// HasEnemyInRange(AttackRange 기준)와의 차이:
        ///   HasEnemyInRange   — 공격 사거리(MeleeContactDist=0.3f) 내 적만 탐지 (실제 공격 성립 조건)
        ///   HasEnemyInDetectRange — 감지 사거리(근접=0.866f) 내 적 탐지 (경로 전환 조건)
        ///
        /// 근접유닛은 DetectRange > AttackRange이므로 두 결과가 다를 수 있다.
        /// 원거리유닛은 DetectRange == AttackRange이므로 두 결과가 항상 동일.
        ///
        /// 사용처: UnitView.MoveAlongPath()에서 이동 중 매 프레임 호출.
        /// 감지 → (공격 사거리 밖이면 접근 이동) → 공격 사거리 진입 → 전투 루프 진입.
        /// </summary>
        /// <param name="attacker">감지 주체 유닛</param>
        /// <returns>감지 사거리 내에 적이 있으면 true</returns>
        public bool HasEnemyInDetectRange(UnitData attacker)
        {
            if (attacker == null || !attacker.IsAlive) return false;
            bool detected = FindFirstEnemyInDetectRange(
                attacker, default, usePositionOverride: false, stopAtFirstMatch: true) != null;
#if DETECT_RANGE_COMPARISON
            ObserveDetectComparison(attacker, default, false, detected);
#endif
            return detected;
        }

        /// <summary>
        /// 서버 이동 writer가 아직 Transform에 쓰지 않은 candidate position을 기준으로
        /// 감지 여부를 계산한다. 현재 pose를 임시로 쓰거나 되돌리지 않으므로 한 틱의
        /// trajectory 후보와 AcquireTarget 판정을 원자적으로 결합할 수 있다.
        /// </summary>
        public bool HasEnemyInDetectRangeAt(
            UnitData attacker,
            Vector3 attackerCandidateWorldPosition)
        {
            if (attacker == null || !attacker.IsAlive
                || float.IsNaN(attackerCandidateWorldPosition.x)
                || float.IsInfinity(attackerCandidateWorldPosition.x)
                || float.IsNaN(attackerCandidateWorldPosition.z)
                || float.IsInfinity(attackerCandidateWorldPosition.z))
            {
                return false;
            }

            bool detected = FindFirstEnemyInDetectRange(
                attacker,
                attackerCandidateWorldPosition,
                usePositionOverride: true,
                stopAtFirstMatch: true) != null;
#if DETECT_RANGE_COMPARISON
            ObserveDetectComparison(attacker, attackerCandidateWorldPosition, true, detected);
#endif
            return detected;
        }

        /// <summary>
        /// 감지 사거리(DetectRange) 내 가장 가까운 적의 (Id, 유닛 여부)를 반환.
        ///
        /// UnitView에서 감지 후 재경로 대상을 특정하기 위해 사용.
        /// 반환된 Id로 UnitSpawnUseCase/BuildingPlacementUseCase에서 Position을 조회하여
        /// HexPathfinder로 해당 타일 근처까지 경로 재계산.
        ///
        /// FindNearestEnemy(AttackRange 기준)와의 차이는 HasEnemyInDetectRange 주석 참조.
        /// </summary>
        /// <param name="attacker">탐색 주체 유닛</param>
        /// <returns>감지 사거리 내 가장 가까운 적이 있으면 (Id, 유닛 여부), 없으면 null</returns>
        public (int id, bool isUnit)? FindNearestEnemyInDetectRange(UnitData attacker)
        {
            if (attacker == null || !attacker.IsAlive) return null;
            IDamageable target = FindFirstEnemyInDetectRange(attacker);
            if (target == null) return null;
            return (target.Id, target is UnitData);
        }

        /// <summary>
        /// 감지 사거리(DetectRange) 내 가장 가까운 적의 HexCoord 위치를 반환.
        ///
        /// UnitView의 MoveAlongPath에서 감지 후 경로 재탐색 시 사용.
        /// FindNearestEnemyInDetectRange는 Id만 돌려주기 때문에 호출자가 Position을 다시 찾아야 하는데,
        /// UnitView는 UnitSpawnUseCase/BuildingPlacementUseCase 참조를 갖지 않으므로
        /// 이 메서드로 HexCoord를 직접 넘겨받아 RequestMove에 그대로 넣는다.
        /// </summary>
        /// <param name="attacker">탐색 주체 유닛</param>
        /// <returns>감지된 적의 HexCoord. 없으면 null.</returns>
        public HexCoord? FindNearestEnemyPositionInDetectRange(UnitData attacker)
        {
            if (attacker == null || !attacker.IsAlive) return null;
            IDamageable target = FindFirstEnemyInDetectRange(attacker);
            if (target == null) return null;

            // target.Position(도메인 위치)은 ProcessStep 이후에만 갱신된다.
            // 적이 타일과 타일 사이(Lerp 중)에 있을 때는 이전 타일 좌표를 가리키므로
            // positionProvider를 통해 실제 transform 위치(뷰 좌표)를 취득하고,
            // FromView 역변환 → WorldToHex로 실제 위치의 타일 좌표를 구한다.
            if (_positionProvider != null)
            {
                Vector3 viewPos = Vector3.zero;

                // IDamageable이 유닛인지 건물인지에 따라 다른 provider 메서드 호출.
                if (target is UnitData unitTarget)
                    viewPos = _positionProvider.GetUnitWorldPosition(unitTarget.Id);
                else
                    viewPos = _positionProvider.GetBuildingWorldPosition(target.Id);

                if (viewPos != Vector3.zero)
                {
                    // 뷰 좌표(Red팀이면 반전 적용됨) → 도메인 월드 좌표 역변환 → HexCoord
                    Vector3 domainPos = _mapper.NormalizeToDomainPosition(viewPos);
                    return _mapper.WorldToHex(domainPos);
                }
            }

            // 폴백: positionProvider가 없거나 GameObject가 미등록 → 도메인 위치 사용
            return target.Position;
        }

        // ====================================================================
        // 부상 아군 탐색 — BloomFairy(힐러) 전용 (규칙: 적 탐색과 팀 필터 반대)
        // ⚠️ 위쪽 적 탐색 메서드들은 이 힐러 경로와 무관하게 무변경(회귀 방지).
        // ====================================================================

        /// <summary>
        /// 힐러(BloomFairy)의 힐 사거리(DetectRange) 안에 회복이 필요한 부상 아군이 있는지 판정한다.
        /// 상태머신(UnitView)이 "적 감지" 대신 이 판정으로 힐 루프 진입 여부를 결정한다.
        /// </summary>
        /// <param name="healer">힐러 유닛.</param>
        /// <returns>사거리 내에 부상 아군(Hp &lt; MaxHp)이 하나라도 있으면 true.</returns>
        public bool HasInjuredAllyInHealRange(UnitData healer)
        {
            if (healer == null || !healer.IsAlive) return false;
            // 이전 존재 판정: return FindInjuredAllyToHeal(healer).HasValue;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return ObserveHealPresence(healer, default, false);
#else
            return FindInjuredAllyToHeal(healer, default, false, stopAtFirstMatch: true).HasValue;
#endif
        }

        /// <summary>힐러의 아직 commit되지 않은 이동 candidate 기준 부상 아군 감지.</summary>
        public bool HasInjuredAllyInHealRangeAt(
            UnitData healer,
            Vector3 healerCandidateWorldPosition)
        {
            if (healer == null || !healer.IsAlive
                || float.IsNaN(healerCandidateWorldPosition.x)
                || float.IsInfinity(healerCandidateWorldPosition.x)
                || float.IsNaN(healerCandidateWorldPosition.z)
                || float.IsInfinity(healerCandidateWorldPosition.z))
            {
                return false;
            }

            // 이전 호출은 usePositionOverride: true만 넘겨 전체 순위 검색을 마쳤다.
            // return FindInjuredAllyToHeal(healer, healerCandidateWorldPosition, usePositionOverride: true).HasValue;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return ObserveHealPresence(healer, healerCandidateWorldPosition, true);
#else
            return FindInjuredAllyToHeal(healer, healerCandidateWorldPosition,
                usePositionOverride: true, stopAtFirstMatch: true).HasValue;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private sealed class HealPresenceProbe { internal int Visits; }
        private readonly HealPresenceProbe _healPresenceProbe = new HealPresenceProbe();
        private readonly string _healPresenceScope = System.Guid.NewGuid().ToString("N");
        private readonly int[] _healPresenceSamples = new int[4];
        private bool _healPresenceBusy, _healPresenceEnded;
        private long _healPresenceCalls, _healPresenceVisits, _healPresenceCandidateUpper, _healPresenceThrows;
        private long _healSampleOptimizedVisits, _healSampleBaselineVisits;
        private int _healCompared, _healMismatches, _healFaults, _healReentrySkipped;

        // 실제 제품 조회는 정확히 한 번 실행한다. 추가 full-ranking 비교만 별도 try로 격리한다.
        private bool ObserveHealPresence(UnitData healer, Vector3 position, bool overridden)
        {
            if (_healPresenceBusy)
            {
                _healReentrySkipped++;
                return FindInjuredAllyToHeal(healer, position, overridden, true).HasValue;
            }
            _healPresenceBusy = true;
            _healPresenceProbe.Visits = 0;
            _healPresenceCalls++;
            try
            {
                bool result = FindInjuredAllyToHeal(healer, position, overridden, true, _healPresenceProbe).HasValue;
                int visits = _healPresenceProbe.Visits;
                try
                {
                    _healPresenceVisits += visits;
                    _healPresenceCandidateUpper += _unitSpawn.Units.Count; // 전체 후보수 상한, 절감량 아님.
                    int category = (overridden ? 2 : 0) + (result ? 1 : 0);
                    if (_healPresenceSamples[category] < 4)
                    {
                        bool first = _healPresenceSamples[category]++ == 0;
                        _healPresenceProbe.Visits = 0;
                        try
                        {
                            bool baseline = FindInjuredAllyToHeal(healer, position, overridden, false, _healPresenceProbe).HasValue;
                            _healCompared++;
                            _healSampleOptimizedVisits += visits;
                            _healSampleBaselineVisits += _healPresenceProbe.Visits;
                            if (result != baseline) _healMismatches++;
                        }
                        catch { _healFaults++; }
                        if (first)
                            GameLog.Dev.Info("Combat", nameof(UnitCombatUseCase), "[HEAL-QUERY] COVERAGE",
                                $"Scope={_healPresenceScope}; Policy=heal-presence-v1; ScopeLifetime=UseCase; Category={category}; Override={overridden}; Found={result}; SampleOptimizedVisits={_healSampleOptimizedVisits}; SampleBaselineVisits={_healSampleBaselineVisits}; Compared={_healCompared}; Mismatches={_healMismatches}; Faults={_healFaults}; Build=ArchiveHeader; Evidence=ReadOnlySample");
                    }
                }
                catch { _healFaults++; }
                return result;
            }
            catch { _healPresenceThrows++; throw; } // 제품 provider/mapper 예외는 그대로 전달한다.
            finally { _healPresenceBusy = false; }
        }

        private void ObserveHealPresenceEnd()
        {
            if (_healPresenceEnded) return;
            _healPresenceEnded = true;
            try
            {
                GameLog.Dev.Info("Combat", nameof(UnitCombatUseCase), "[HEAL-QUERY] SUMMARY",
                    $"Scope={_healPresenceScope}; Policy=heal-presence-v1; ScopeLifetime=UseCase; Calls={_healPresenceCalls}; ProductVisits={_healPresenceVisits}; CandidateUpper={_healPresenceCandidateUpper}; PrimaryThrows={_healPresenceThrows}; " +
                    $"SamplesOrdinaryFalseTrueOverrideFalseTrue={string.Join("|", _healPresenceSamples)}; Compared={_healCompared}; DiagnosticBaselineCalls={_healPresenceSamples[0] + _healPresenceSamples[1] + _healPresenceSamples[2] + _healPresenceSamples[3]}; Limit=16; SampleOptimizedVisits={_healSampleOptimizedVisits}; SampleBaselineVisits={_healSampleBaselineVisits}; " +
                    $"Mismatches={_healMismatches}; Faults={_healFaults}; ReentrySkipped={_healReentrySkipped}; Coverage={(_healCompared > 0 ? "Observed" : "NotExercised")}; Metrics=InspectionsNotMsOrBytes");
            }
            catch { _healFaults++; }
        }
#endif

        /// <summary>
        /// 힐 사거리(DetectRange) 안에서 "가장 회복이 급한" 부상 아군 1명의 Id를 반환한다.
        ///
        /// 적 탐색(FindFirstEnemyInDetectRange 등)과의 차이(팀 필터를 정반대로):
        ///   - 적 탐색: `unit.Team == attacker.Team → 제외`(적만 탐색).
        ///   - 힐 탐색: `unit.Team == healer.Team`인 아군만, 그중 `Hp &lt; MaxHp`(부상)만.
        ///
        /// 규칙(설계 확정):
        ///   1) 대상 = 아군 유닛(건물 제외) + 살아있음 + 부상(Hp &lt; MaxHp).
        ///   2) 본인 포함(자가 회복 허용) — 적 탐색과 달리 self를 제외하지 않는다.
        ///   3) 우선순위 = 잃은 체력 비율((MaxHp-Hp)/MaxHp)이 최대인 대상.
        ///   4) 동률이면 거리(월드 XZ)가 가까운 대상.
        ///
        /// 사거리 판정 소스는 적 감지와 동일(IEntityPositionProvider 월드 좌표, DetectRange×TileHeight).
        /// </summary>
        /// <param name="healer">힐러 유닛(본인도 후보에 포함).</param>
        /// <returns>회복할 부상 아군의 Id. 없으면 null.</returns>
        public int? FindInjuredAllyToHeal(UnitData healer)
            => FindInjuredAllyToHeal(healer, default, usePositionOverride: false);

        private int? FindInjuredAllyToHeal(
            UnitData healer,
            Vector3 healerPositionOverride,
            bool usePositionOverride,
            bool stopAtFirstMatch = false
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , HealPresenceProbe probe = null
#endif
            )
        {
            if (healer == null || !healer.IsAlive) return null;

            // 힐러의 월드 좌표. 미등록(Vector3.zero)이면 도메인 좌표로 폴백해 거리 판정에 사용.
            Vector3 healerPos = usePositionOverride
                ? healerPositionOverride
                : (_positionProvider != null
                    ? _positionProvider.GetUnitWorldPosition(healer.Id)
                    : Vector3.zero);
            if (!usePositionOverride && healerPos == Vector3.zero)
                healerPos = _mapper.HexToWorld(healer.Position);

            // 힐 사거리 = 적 감지와 동일 공식(DetectRange × TileHeight + Epsilon). 유닛 거리만 사용.
            var (healMaxDist, _) = CalculateRangeLimits(healer, isDetect: true);

            UnitData best = null;
            float bestLostRatio = -1f;   // 잃은 체력 비율(클수록 우선)
            float bestDist = float.MaxValue; // 동률 시 거리(작을수록 우선)

            foreach (var unit in _unitSpawn.Units.Values)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (probe != null) probe.Visits++;
#endif
                if (unit == null || !unit.IsAlive) continue;
                if (unit.Team != healer.Team) continue;           // 아군만(적 제외)
                if (unit.Hp >= unit.MaxHp) continue;              // 부상 아군만(풀피 제외)
                // ⚠️ 본인(self) 제외하지 않음 — 자가 회복 허용(적 탐색과 반대).

                // 대상 월드 좌표(미등록이면 도메인 좌표 폴백).
                Vector3 targetPos = _positionProvider != null
                    ? _positionProvider.GetUnitWorldPosition(unit.Id)
                    : Vector3.zero;
                if (targetPos == Vector3.zero)
                    targetPos = _mapper.HexToWorld(unit.Position);

                float dist = Vector3.Distance(healerPos, targetPos);
                if (dist > healMaxDist) continue;                 // 사거리 밖

                // 잃은 체력 비율. MaxHp가 0인 비정상 데이터는 0으로 처리(방어적).
                float lostRatio = unit.MaxHp > 0
                    ? (float)(unit.MaxHp - unit.Hp) / unit.MaxHp
                    : 0f;

                // 우선순위: 잃은 비율 최대 → 동률(거의 같음)이면 거리 최소.
                // 부동소수점 동률 판정에 작은 Epsilon(0.0001)을 사용한다.
                bool better =
                    lostRatio > bestLostRatio + 0.0001f ||
                    (Mathf.Abs(lostRatio - bestLostRatio) <= 0.0001f && dist < bestDist);

                if (better)
                {
                    bestLostRatio = lostRatio;
                    bestDist = dist;
                    best = unit;
                    // 존재 여부는 첫 best 갱신에서 확정된다. NaN 거리/비정상 HP도
                    // 위의 원래 better 판정을 통과해야 하며, 실제 치료 선택(false)은 계속 순회한다.
                    if (stopAtFirstMatch) return unit.Id;
                }
            }

            return best != null ? (int?)best.Id : null;
        }

        /// <summary>
        /// 감지 사거리(DetectRange) 기준으로 가장 가까운 적 엔티티(유닛/건물)를 탐색.
        ///
        /// FindFirstEnemyTarget(AttackRange 기준)의 거리 상수만 DetectRange로 바꾼 버전.
        /// 모든 유닛: DetectRange × TileHeight를 감지 사거리로 사용 (근접/원거리 동일).
        ///
        /// 건물 감지: DetectRange × TileHeight + BuildingDetectionRadius(0.2f)
        ///   (건물 메시가 크므로 조금 더 일찍 감지, 기존 패턴 동일).
        /// </summary>
        private bool TryBeginCombatCandidates(Vector3 center, float radius, out IReadOnlyList<UnitData> candidates)
        {
            candidates = null;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (_spatialComparing) return false;
#endif
            return _combatCandidates != null && _combatCandidates.TryBeginUnitCandidates(
                _unitSpawn.Units, _unitSpawn.CombatRosterRevision, center, radius, out candidates);
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private void CompareSpatialQuery(UnitData attacker, Vector3 position, bool overridden,
            bool first, bool detect, IDamageable indexed)
        {
            if (_spatialComparing || !_spatialLastIndexed || _spatialComparisonSamples >= 16) return;
            int category = (detect ? 4 : 0) + (first ? 2 : 0) + (indexed != null ? 1 : 0);
            if (_spatialSampleKinds[category] >= 2) return;
            _spatialSampleKinds[category]++;
            int indexedInspections = _spatialLastInspections;
            _spatialComparisonSamples++;
            _spatialComparing = true;
            IDamageable baseline = null;
            bool fault = false;
            try
            {
                baseline = detect
                    ? FindFirstEnemyInDetectRangeCore(attacker, position, overridden, first)
                    : FindFirstEnemyTargetCore(attacker, position, overridden, first);
            }
            catch { fault = true; }
            finally
            {
                _spatialComparing = false;
                try { _combatCandidates.RecordQueryComparison(ReferenceEquals(indexed, baseline),
                    indexedInspections, _spatialLastInspections, fault,
                    indexed != null ? indexed.Id : -1, baseline != null ? baseline.Id : -1, category); } catch { }
            }
        }
#endif

        private IDamageable FindFirstEnemyInDetectRange(UnitData attacker)
            => FindFirstEnemyInDetectRange(
                attacker, default, usePositionOverride: false);

        private IDamageable FindFirstEnemyInDetectRange(
            UnitData attacker,
            Vector3 attackerPositionOverride,
            bool usePositionOverride,
            bool stopAtFirstMatch = false
#if DETECT_RANGE_COMPARISON
            , DetectComparisonSnapshot comparisonSnapshot = null
#endif
            )
        {
            IDamageable result = FindFirstEnemyInDetectRangeCore(attacker, attackerPositionOverride, usePositionOverride, stopAtFirstMatch
#if DETECT_RANGE_COMPARISON
                , comparisonSnapshot
#endif
);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
#if DETECT_RANGE_COMPARISON
            if (comparisonSnapshot == null)
#endif
            CompareSpatialQuery(attacker, attackerPositionOverride, usePositionOverride,
                stopAtFirstMatch, true, result);
#endif
            return result;
        }

        private IDamageable FindFirstEnemyInDetectRangeCore(
            UnitData attacker,
            Vector3 attackerPositionOverride,
            bool usePositionOverride,
            bool stopAtFirstMatch = false
#if DETECT_RANGE_COMPARISON
            , DetectComparisonSnapshot comparisonSnapshot = null
#endif
            )
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _spatialLastIndexed = false;
            _spatialLastInspections = 0;
#endif
#if DETECT_RANGE_COMPARISON
            IEntityPositionProvider positions = comparisonSnapshot ?? _positionProvider;
#else
            IEntityPositionProvider positions = _positionProvider;
#endif
            // positions가 없으면 HexCoord 기반 폴백.
            // HexCoord 폴백은 이미 threshold=1로 인접 타일까지 탐색하므로
            // DetectRange(1.0)와 일치 — 별도 폴백 메서드 불필요.
            if (positions == null && !usePositionOverride)
                return FindFirstEnemyTargetByHexCoord(attacker);

            // 공격자 월드 좌표 취득
            Vector3 attackerWorldPos = usePositionOverride
                ? attackerPositionOverride
                : positions.GetUnitWorldPosition(attacker.Id);

            // Vector3.zero = GameObject 미등록 상태 → HexCoord 폴백
            if (!usePositionOverride && attackerWorldPos == Vector3.zero)
                return FindFirstEnemyTargetByHexCoord(attacker);

            // 감지 사거리 기반 판정 거리 계산 (DetectRange × TileHeight + 건물 여유 거리)
            var (unitMaxDist, buildingMaxDist) = CalculateRangeLimits(attacker, isDetect: true);

            IReadOnlyList<UnitData> indexedUnits = null;
            bool ownsCandidates =
#if DETECT_RANGE_COMPARISON
                comparisonSnapshot == null &&
#endif
                TryBeginCombatCandidates(attackerWorldPos, unitMaxDist, out indexedUnits);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int spatialInspections = 0;
#endif
            try
            {
                IDamageable closestTarget = null;
                float minWorldDist = float.MaxValue;

                // 1. 안전 후보군 또는 기존 전체 유닛을 같은 순서/월드 거리 조건으로 탐색
                // 기존: foreach (var unit in _unitSpawn.Units.Values)
                IEnumerable<UnitData> candidateUnits = ownsCandidates ? indexedUnits : _unitSpawn.Units.Values;
                foreach (var unit in candidateUnits)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    spatialInspections++;
#endif
#if DETECT_RANGE_COMPARISON
                    if (comparisonSnapshot != null) comparisonSnapshot.Inspections++;
#endif
                    if (unit.Team == attacker.Team || !unit.IsAlive) continue;

                    Vector3 targetPos = positions != null
                        ? positions.GetUnitWorldPosition(unit.Id)
                        : Vector3.zero;

                    // 미등록 유닛은 HexCoord → 월드 좌표 변환으로 폴백
                    if (targetPos == Vector3.zero)
                        targetPos = _mapper.HexToWorld(unit.Position);

                    float dist = Vector3.Distance(attackerWorldPos, targetPos);

                    if (dist <= unitMaxDist && dist < minWorldDist)
                    {
                        // 존재 여부만 필요하면 나머지 최근접 후보를 읽지 않는다.
                        // 실제 타겟을 고르는 호출은 끝까지 기존 순서로 탐색한다.
                        if (stopAtFirstMatch) return unit;
                        minWorldDist = dist;
                        closestTarget = unit;
                    }
                }

                // 2. 모든 적 건물을 월드 거리 기반으로 탐색
                foreach (var building in _buildingPlacement.Buildings.Values)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    spatialInspections++;
#endif
#if DETECT_RANGE_COMPARISON
                    if (comparisonSnapshot != null) comparisonSnapshot.Inspections++;
#endif
                    if (building.Team == attacker.Team || !building.IsAlive) continue;

                    Vector3 targetPos = positions != null
                        ? positions.GetBuildingWorldPosition(building.Id)
                        : Vector3.zero;

                    if (targetPos == Vector3.zero)
                        targetPos = _mapper.HexToWorld(building.Position);

                    float dist = Vector3.Distance(attackerWorldPos, targetPos);

                    if (dist <= buildingMaxDist && dist < minWorldDist)
                    {
                        if (stopAtFirstMatch) return building;
                        minWorldDist = dist;
                        closestTarget = building;
                    }
                }

                return closestTarget;
            }
            finally
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                _spatialLastIndexed = ownsCandidates;
                _spatialLastInspections = spatialInspections;
#endif
                if (ownsCandidates) _combatCandidates.EndUnitCandidates();
            }
        }

        /// <summary>
        /// 공격자의 사거리 내에서 가장 가까운 적(유닛 또는 건물)을 탐색.
        ///
        /// _positionProvider가 있으면 월드 좌표(Vector3.Distance) 기반으로 판정.
        /// Lerp 중에도 실시간 Transform.position을 사용하므로 HexCoord 갱신 지연 문제 해결.
        /// _positionProvider가 null이면 기존 HexCoord.Distance 폴백.
        /// </summary>
        private IDamageable FindFirstEnemyTarget(UnitData attacker)
            => FindFirstEnemyTarget(
                attacker,
                default,
                usePositionOverride: false);

        /// <summary>
        /// 현재 Root 또는 아직 commit되지 않은 서버 후보 위치를 기준으로 가장 가까운 공격
        /// 가능 대상을 찾는다. 후보 override는 Chase의 이동과 사거리 진입을 같은 frame에
        /// 결정할 때만 사용하며 도메인 위치를 임시 변경하지 않는다.
        /// </summary>
        private IDamageable FindFirstEnemyTarget(
            UnitData attacker,
            Vector3 attackerPositionOverride,
            bool usePositionOverride,
            bool stopAtFirstMatch = false)
        {
            IDamageable result = FindFirstEnemyTargetCore(attacker, attackerPositionOverride, usePositionOverride, stopAtFirstMatch);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            CompareSpatialQuery(attacker, attackerPositionOverride, usePositionOverride,
                stopAtFirstMatch, false, result);
#endif
            return result;
        }

        private IDamageable FindFirstEnemyTargetCore(
            UnitData attacker,
            Vector3 attackerPositionOverride,
            bool usePositionOverride,
            bool stopAtFirstMatch = false)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            _spatialLastIndexed = false;
            _spatialLastInspections = 0;
#endif
            // _positionProvider가 없으면 기존 HexCoord 기반 판정으로 폴백
            if (_positionProvider == null && !usePositionOverride)
                return FindFirstEnemyTargetByHexCoord(attacker);

            // 공격자 월드 좌표 취득
            Vector3 attackerWorldPos = usePositionOverride
                ? attackerPositionOverride
                : _positionProvider.GetUnitWorldPosition(attacker.Id);

            // Vector3.zero는 GameObject 미등록 상태 → HexCoord 폴백
            if (!usePositionOverride && attackerWorldPos == Vector3.zero)
                return FindFirstEnemyTargetByHexCoord(attacker);

            // 공격 사거리 기반 판정 거리 계산 (근접/원거리 + 건물 여유 거리 포함)
            var (unitMaxDist, buildingMaxDist) = CalculateRangeLimits(attacker, isDetect: false);

            IReadOnlyList<UnitData> indexedUnits = null;
            bool ownsCandidates =
                TryBeginCombatCandidates(attackerWorldPos, unitMaxDist, out indexedUnits);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int spatialInspections = 0;
#endif
            try
            {
                IDamageable closestTarget = null;
                float minWorldDist = float.MaxValue;

                // 1. 안전 후보군 또는 기존 전체 유닛 탐색 (원래 월드 거리/순서 보존)
                // 기존: foreach (var unit in _unitSpawn.Units.Values)
                IEnumerable<UnitData> candidateUnits = ownsCandidates ? indexedUnits : _unitSpawn.Units.Values;
                foreach (var unit in candidateUnits)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    spatialInspections++;
#endif
                    if (unit.Team == attacker.Team || !unit.IsAlive) continue;

                    Vector3 targetPos = _positionProvider != null
                        ? _positionProvider.GetUnitWorldPosition(unit.Id)
                        : Vector3.zero;

                    // 미등록 유닛은 HexCoord → 월드 좌표 변환으로 폴백
                    if (targetPos == Vector3.zero)
                        targetPos = _mapper.HexToWorld(unit.Position);

                    float dist = Vector3.Distance(attackerWorldPos, targetPos);

                    if (dist <= unitMaxDist && dist < minWorldDist)
                    {
                        // 존재 판정은 첫 유효 후보에서 끝내고, 최근접 선택은 계속 탐색한다.
                        if (stopAtFirstMatch) return unit;
                        minWorldDist = dist;
                        closestTarget = unit;
                    }
                }

                // 2. 모든 적 건물 탐색 (건물은 이동하지 않으므로 월드 좌표 사용 가능, buildingMaxDist 사용)
                foreach (var building in _buildingPlacement.Buildings.Values)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    spatialInspections++;
#endif
                    if (building.Team == attacker.Team || !building.IsAlive) continue;

                    Vector3 targetPos = _positionProvider != null
                        ? _positionProvider.GetBuildingWorldPosition(building.Id)
                        : Vector3.zero;

                    // 미등록 건물은 HexCoord → 월드 좌표 변환으로 폴백
                    if (targetPos == Vector3.zero)
                        targetPos = _mapper.HexToWorld(building.Position);

                    float dist = Vector3.Distance(attackerWorldPos, targetPos);

                    if (dist <= buildingMaxDist && dist < minWorldDist)
                    {
                        if (stopAtFirstMatch) return building;
                        minWorldDist = dist;
                        closestTarget = building;
                    }
                }

                return closestTarget;
            }
            finally
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                _spatialLastIndexed = ownsCandidates;
                _spatialLastInspections = spatialInspections;
#endif
                if (ownsCandidates) _combatCandidates.EndUnitCandidates();
            }
        }

        /// <summary>
        /// HexCoord.Distance 기반 폴백 판정.
        /// _positionProvider가 null이거나 공격자 월드 좌표를 얻을 수 없을 때 사용.
        ///
        /// HexCoord.Distance는 정수(int) 반환이므로, AttackRange가 1.0 미만(예: 0.5)인
        /// 근접 유닛은 distance <= 0.5 조건이 항상 false가 되는 버그 발생.
        /// 이를 방지하기 위해 rangeThreshold = Max(1, CeilToInt(AttackRange))로 보정.
        /// range 0.5 → threshold 1 (인접 타일까지 폴백 탐색 가능).
        /// </summary>
        private IDamageable FindFirstEnemyTargetByHexCoord(UnitData attacker)
        {
            // HexCoord.Distance는 정수이므로 float AttackRange를 정수 threshold로 변환.
            // range < 1.0인 근접 유닛도 최소 인접 타일(distance=1)까지 탐색 가능하도록 보정.
            int rangeThreshold = Mathf.Max(1, Mathf.CeilToInt(attacker.AttackRange));

            IDamageable closestTarget = null;
            int minDistance = int.MaxValue;

            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (unit.Team == attacker.Team || !unit.IsAlive) continue;

                int distance = HexCoord.Distance(attacker.Position, unit.Position);

                if (distance <= rangeThreshold && distance < minDistance)
                {
                    minDistance = distance;
                    closestTarget = unit;
                }
            }

            foreach (var building in _buildingPlacement.Buildings.Values)
            {
                if (building.Team == attacker.Team || !building.IsAlive) continue;

                int distance = HexCoord.Distance(attacker.Position, building.Position);

                if (distance <= rangeThreshold && distance < minDistance)
                {
                    minDistance = distance;
                    closestTarget = building;
                }
            }

            return closestTarget;
        }

        /// <summary>
        /// Id와 타입으로 타겟 엔티티를 탐색.
        /// ApplyAttackDamage()에서 딜레이 후 타겟을 재확인하는 데 사용.
        /// targetIsUnit이면 UnitSpawnUseCase의 Units에서, 아니면 BuildingPlacementUseCase의 Buildings에서 탐색.
        /// </summary>
        /// <param name="targetId">찾을 엔티티의 Id</param>
        /// <param name="targetIsUnit">true=유닛 Dictionary 탐색, false=건물 Dictionary 탐색</param>
        /// <returns>해당 Id의 엔티티. 없으면 null.</returns>
        internal IDamageable FindTargetById(int targetId, bool targetIsUnit)
        {
            if (targetIsUnit)
            {
                // 유닛 Dictionary에서 탐색
                _unitSpawn.Units.TryGetValue(targetId, out UnitData unit);
                return unit;
            }
            else
            {
                // 건물 Dictionary에서 탐색
                _buildingPlacement.Buildings.TryGetValue(targetId, out BuildingData building);
                return building;
            }
        }

        /// <summary>
        /// 현재 공격 중인 타겟이 아직 유효한지 확인한다.
        /// '유효하다'는 것은 타겟이 살아있고 사거리 내에 있다는 의미다.
        ///
        /// TickCombat에서 타겟 교체 전에 호출하여,
        /// 현재 타겟이 살아있는 동안 더 가까운 새 유닛이 나타나도 타겟을 유지하도록 한다.
        /// </summary>
        /// <param name="attacker">공격하는 유닛</param>
        /// <param name="targetId">현재 타겟의 Id</param>
        /// <param name="targetIsUnit">true=유닛 타겟, false=건물 타겟</param>
        /// <returns>타겟이 살아있고 사거리 내에 있으면 true, 사망했거나 사거리를 벗어났으면 false</returns>
        public bool IsCurrentTargetStillValid(UnitData attacker, int targetId, bool targetIsUnit)
        {
            // Id로 타겟 도메인 객체 조회 — 이미 사망하여 Dictionary에서 제거됐다면 null 반환
            IDamageable target = FindTargetById(targetId, targetIsUnit);

            // 타겟이 없거나 사망했으면 유효하지 않음
            if (target == null || !target.IsAlive) return false;

            // 타겟이 살아있더라도 사거리를 벗어났으면 유효하지 않음
            return IsTargetInRange(attacker, target);
        }

        /// <summary>
        /// 공격자의 사거리 내에 타겟이 있는지 판정.
        /// ApplyAttackDamage()에서 딜레이 후 사거리 재확인에 사용.
        /// FindFirstEnemyTarget()과 동일한 거리 판정 기준 (월드 좌표 또는 HexCoord 폴백).
        /// </summary>
        /// <param name="attacker">공격하는 유닛</param>
        /// <param name="target">사거리 확인 대상</param>
        /// <returns>사거리 내에 있으면 true</returns>
        private bool IsTargetInRange(UnitData attacker, IDamageable target)
        {
            // 공격 사거리 기반 판정 거리 계산 — 타겟 타입(유닛/건물)에 따라 적합한 거리 선택.
            var (unitMaxDist, buildingMaxDist) = CalculateRangeLimits(attacker, isDetect: false);
            bool targetIsBuilding = target is BuildingData;
            float maxDist = targetIsBuilding ? buildingMaxDist : unitMaxDist;

            // _positionProvider가 있으면 월드 좌표 기반 판정 (Lerp 중에도 정확)
            if (_positionProvider != null)
            {
                Vector3 attackerWorldPos = _positionProvider.GetUnitWorldPosition(attacker.Id);

                // 공격자 월드 좌표를 얻을 수 있으면 월드 거리 판정
                if (attackerWorldPos != Vector3.zero)
                {
                    // 타겟이 유닛이면 유닛 월드 좌표, 건물이면 건물 월드 좌표 사용
                    Vector3 targetPos;
                    if (target is UnitData)
                        targetPos = _positionProvider.GetUnitWorldPosition(target.Id);
                    else
                        targetPos = _positionProvider.GetBuildingWorldPosition(target.Id);

                    // 미등록 엔티티는 HexCoord → 월드 좌표 변환으로 폴백
                    if (targetPos == Vector3.zero)
                        targetPos = _mapper.HexToWorld(target.Position);

                    return Vector3.Distance(attackerWorldPos, targetPos) <= maxDist;
                }
            }

            // 폴백: HexCoord.Distance 기반 판정.
            // HexCoord.Distance는 정수이므로 range < 1.0 근접 유닛도 인접 타일까지 탐색 가능하도록 보정.
            int fallbackThreshold = Mathf.Max(1, Mathf.CeilToInt(attacker.AttackRange));
            return HexCoord.Distance(attacker.Position, target.Position) <= fallbackThreshold;
        }

        /// <summary>
        /// 공격 실행. 단일 피해를 적용한 뒤,
        /// 도끼병 등 특수 공격 유닛이면 등록된 핸들러(범위 공격 등)를 이어서 실행한다.
        ///
        /// 이 메서드는 싱글/멀티 공통 수렴점이므로, 여기에 특수 공격 훅을 걸면
        /// 두 모드 모두에 동일하게 반영된다.
        /// </summary>
        private void ExecuteAttack(
            UnitData attacker,
            IDamageable target,
            bool updateLegacyDomainFacing = true,
            AttackResultKey presentationResultKey = default)
            => ExecuteAttackWithNativeScope(attacker, target, updateLegacyDomainFacing, presentationResultKey, default);

        private void ExecuteAttackWithNativeScope(UnitData attacker, IDamageable target,
            bool updateLegacyDomainFacing, AttackResultKey presentationResultKey, AttackPresentationScope nativeAttackScope)
        {
            // [공격 출처(origin) 값] MushroomBomber의 독 · InfernoSpirit의 화상(지속 피해)은 "어느 공격이 건 상태인가"를
            //   기록해야 한다(AttackMatch · AttackLifetime · AttackSequence). 그 값을 공격 표현 스냅샷 생성기로 만든다.
            //   이 스냅샷은 지속 피해의 출처 기록 전용이며 화면으로 발행하지 않는다 — 두 유닛의 비행 · 착탄 화면은
            //   서버 투사체 기록(ProjectilePresentationPresenter)이 맡는다. 열거형 값 MushroomImpact는 이 출처 값 때문에 남아 있다.
            AttackEffectPresentation damageOrigin = default;
            if (attacker.Type == UnitType.MushroomBomber || attacker.Type == UnitType.InfernoSpirit)
            {
                try
                {
                    damageOrigin = _attackEffects.Create(attacker, target, AttackEffectVisual.MushroomImpact,
                        default, ResolveWorldPosition(attacker), ResolveWorldPosition(target), WaveServerTime);
                    damageOrigin.ResultKey = presentationResultKey;
                }
                catch (System.Exception ex) { TimedDamageEffects.Record("Fault", default, "ImpactSnapshot:" + ex.Message); }
            }
            // 공격 방향의 권위 원본은 서버 Simulation Root다. 피해 시점에 타일 좌표 기반
            // 6방향 Facing을 다시 쓰면 연속 Root 방향과 별도 writer가 생긴다. 특수 공격의
            // 전방 판정은 아래 handler가 공격자→주 타겟 월드 벡터를 직접 사용하므로 유지된다.
            // 싱글플레이는 아직 NetworkCombatController의 pose gate를 사용하지 않으므로 기존
            // 도메인 Facing 갱신을 유지해 이번 멀티플레이 교정이 별도 모드에 회귀를 만들지 않는다.
            if (updateLegacyDomainFacing)
            {
                HexDirection attackDirection =
                    FacingDirection.FromCoords(attacker.Position, target.Position);
                attacker.Facing = attackDirection;
            }

            // 특수 공격 핸들러 조회 — 등록된 유닛(도끼병/물정령 등)만 존재, 일반 유닛은 null.
            ISpecialAttackBehavior special = _specialAttacks.TryGet(attacker.Type);
            bool appliesQuakeArea = attacker.Type == UnitType.QuakeSpirit;

            // special-only 유닛(TorrentSpirit 파도)은 단일 대상 공격이 없다 →
            // 주 타깃 단일 피해를 "건너뛰고" 핸들러(파도)만 실행한다.
            // 그 외(일반/도끼병)는 기존과 동일하게 주 타깃 단일 피해를 먼저 적용한다(무변경).
            bool replacesPrimary = special != null && special.ReplacesPrimaryAttack;
            if (!replacesPrimary)
            {
                // 주 타깃 피해의 숫자는 즉시 표시하지 않는다(immediatePresentation: false) — 모든 유닛 공통.
                //   투사체 유닛(FoxMagician 포함)은 이 피해가 "서버 착탄 순간"에만 일어나고 피해 이벤트에 투사체 번호표가 붙어,
                //   화면 투사체가 닿는 순간 숫자가 1회 나온다(규칙 19 · 20). 예전의 Fox 즉시 표시 예외는 2026-10-21에 없앴다.
                ApplyDamageToVictim(
                    attacker, target, immediatePresentation: false,
                    presentationResultKey: presentationResultKey);
            }

            if (attacker.Type == UnitType.InfernoSpirit
                && _infernoBurnEffect.TrySelectTarget(attacker, target, ProjectileImpactInProgress, out UnitData burnVictim))
            {
                ApplyDamageOverTime(attacker, burnVictim, _infernoBurnEffect.DamagePerSecond,
                    _infernoBurnEffect.Duration, BlastDotTickInterval, TimedDamageVisual.Burn, damageOrigin, nativeAttackScope);
            }

            // 특수 공격 훅.
            //   - 도끼병(ReplacesPrimaryAttack=false): 주 타깃 피해 "직후" 실행 → 핸들러가 주 타깃 중복 제외.
            //   - 물정령(ReplacesPrimaryAttack=true): 주 타깃 피해를 건너뛴 뒤 파도만 실행.
            if (special != null || appliesQuakeArea)
            {
                var ctx = new SpecialAttackContext(
                    attacker, target, _unitSpawn.Units,
                    ApplyDamageToVictim, ResolveWorldPosition, SpawnWave,
                    _sweepReach, _sweepArcHalfAngle,
                    _waveWidth, _waveLength, _waveTravelTime, _waveHeal,
                    (source, victim) => ApplyDamageOverTime(source, victim, _blastDotPerSecond, _blastDotDuration, BlastDotTickInterval, TimedDamageVisual.Poison, damageOrigin), _blastRadius,
                    _buildingPlacement.Buildings,
                    // [2026-10-20 서버 권위 투사체 — Q3] 발사된 투사체의 착탄이면 공격자가 이미 죽었어도
                    //   범위 피해·DoT를 진행하라는 표시. 다른 공격에서는 false라 핸들러 동작이 예전과 같다.
                    attackerMayBeInactive: ProjectileImpactInProgress);
                if (appliesQuakeArea)
                    _quakeAreaEffect.Apply(ctx, ApplyQuakeSplash);
                else
                    special.Apply(ctx);
            }
            // [MushroomBomber 착탄 화면] 이 메서드는 MushroomBomber에게 "서버 착탄 순간"에만 불린다(발사 예약 → 비행 → 착탄).
            //   그 착탄의 화면 표현(포자 비행 · 착탄 이펙트 · 숫자)은 서버 발사/착탄 기록 경로
            //   (ProjectilePresentationPresenter → EffectManager.BeginServerProjectile / PlayServerProjectileImpact)가 맡는다.
            //   그래서 여기서는 공격 표현 스냅샷(OnAttackEffectConfirmed)을 발행하지 않는다 — 발행하면 착탄 이펙트가 두 번 나온다.
            //   (인간 타워가 서버 투사체일 때 Tower 발사 스냅샷을 내지 않는 것과 같은 원칙 — TowerCombatUseCase.ExecuteTowerAttack.)
        }

        /// <summary>
        /// 엔티티(유닛/건물)의 실제 월드 좌표를 반환한다. 특수 공격 핸들러(휩쓸기)의
        /// 월드 좌표 부채꼴 판정에 사용하며, SpecialAttackContext에 델리게이트로 주입된다.
        ///
        /// IsTargetInRange / FindFirstEnemyInDetectRange와 동일한 조회 규칙을 따른다:
        ///   1) _positionProvider로 실제 GameObject 위치(뷰 좌표)를 얻는다(Lerp 중에도 정확).
        ///   2) GameObject가 없어 Vector3.zero면 도메인 좌표(HexToWorld) 폴백을 쓴다.
        /// </summary>
        /// <param name="entity">월드 좌표를 구할 엔티티(유닛 또는 건물).</param>
        /// <returns>엔티티의 월드 좌표. 조회 불가 시 도메인 좌표 폴백값.</returns>
        private Vector3 ResolveWorldPosition(IDamageable entity)
        {
            if (entity == null) return Vector3.zero;

            Vector3 worldPos = Vector3.zero;
            if (_positionProvider != null)
            {
                worldPos = entity is UnitData
                    ? _positionProvider.GetUnitWorldPosition(entity.Id)
                    : _positionProvider.GetBuildingWorldPosition(entity.Id);
            }

            // 미등록(GameObject 없음)이면 도메인 좌표 → 월드 좌표 변환으로 폴백.
            if (worldPos == Vector3.zero)
                worldPos = _mapper.HexToWorld(entity.Position);

            return worldPos;
        }

        /// <summary>
        /// 단일 피해 대상 1명에게 "피해 적용 + 이벤트 발행 + 사망 처리 + 싱글 전투 상태 정리"를
        /// 한 번에 수행하는 재사용 헬퍼.
        ///
        /// 주 타깃 경로(ExecuteAttack)와 AoE 경로(SweepAttackBehavior)가 이 동일 헬퍼를 공유하여,
        /// 멀티플레이 HP 동기화(OnEntityDamaged 발행 형식)의 일관성을 보장한다.
        ///
        /// 주의: 이 헬퍼는 Facing을 갱신하지 않는다(방향은 주 타깃 기준으로 ExecuteAttack에서 1회만 갱신).
        /// </summary>
        /// <param name="attacker">공격자 유닛.</param>
        /// <param name="target">피해를 받을 대상(유닛 또는 건물).</param>
        private void ApplyDamageToVictim(UnitData attacker, IDamageable target)
            => ApplyDamageToVictim(attacker, target, immediatePresentation: false);

        /// <summary>
        /// 최종 피해량 산출 공용 헬퍼. raw 피해에 두 단계를 적용한다:
        ///   ① Tank/CannonCart가 건물을 때리면 데미지 2배(StatsReference 비고 "건물에 2배").
        ///   ② 대상의 방어력으로 감쇄(DamageCalculator.ApplyDefense — 유닛/건물 통일 공식).
        ///
        /// 직격(ApplyDamageToVictim)·스플래시(ApplyFixedDamageToVictim)가 모두 이 헬퍼를 거쳐
        /// 동일한 규칙을 쓰도록 한다. 건물은 방어력 0이라 감쇄는 무의미하고 2배만 적용된다.
        ///
        /// 하위호환: 방어력 0 + 공격자가 Tank/CannonCart가 아니면 결과 = rawDamage(회귀 없음).
        /// ⚠️ DoT 틱은 이 헬퍼를 거치지 않는다(규칙 6 — DoT 무감쇄).
        /// </summary>
        /// <param name="attacker">공격자 유닛(2배 판정에 UnitType 사용).</param>
        /// <param name="target">피격 대상(유닛/건물 — 방어력·건물 판정에 사용).</param>
        /// <param name="rawDamage">감쇄·배수 이전의 원본 피해량(공격력 또는 스플래시 산출값).</param>
        /// <returns>2배·감쇄가 반영된 최종 피해량.</returns>
        private int ComputeFinalDamage(UnitData attacker, IDamageable target, int rawDamage)
        {
            int damage = rawDamage;

            // ① Tank/CannonCart → 건물 대상 2배. 유닛 대상에는 적용하지 않는다.
            if (target is BuildingData &&
                (attacker.Type == UnitType.Tank || attacker.Type == UnitType.CannonCart))
            {
                damage *= 2;
            }

            // ② 대상 방어력으로 감쇄. [Phase 2] 방어력은 "피격 대상 팀"의 연구 레벨로 결정된다(규칙 5).
            //    _upgrade 미주입 시에는 스냅샷 필드(UnitData.Defense — Phase 1: 0)로 폴백한다(하위호환).
            //    건물은 방어 트랙이 없어 항상 0(무감쇄, 2배만 반영).
            int defense = 0;
            if (target is UnitData u)
            {
                defense = _upgrade != null
                    ? _upgrade.GetDefense(u.Team, u.Type)
                    : u.Defense;
            }
            // 건물(BuildingData)은 defense 0 유지.

            return DamageCalculator.ApplyDefense(damage, defense);
        }

        /// <summary>
        /// <see cref="ApplyDamageToVictim(UnitData, IDamageable)"/>의 확장 오버로드.
        /// 피격 연출을 공격자 타격 프레임에 맞출지(false, 일반/휩쓸기) 즉시 방출할지(true, 파도)를 지정한다.
        /// 2-인자 오버로드가 SpecialAttackContext의 피해 델리게이트로 전달되므로(휩쓸기),
        /// 시그니처를 나눠 도끼병 경로는 immediatePresentation=false로 유지된다(회귀 없음).
        /// </summary>
        /// <param name="attacker">공격자 유닛.</param>
        /// <param name="target">피해를 받을 대상(유닛 또는 건물).</param>
        /// <param name="immediatePresentation">
        ///   true면 피격 표현 큐가 공격자 타격 프레임을 기다리지 않고 즉시 방출(파도 전용 경로 — 규칙 26).
        /// </param>
        // [2026-11-16 비활성화 — 휩쓸기 진단 분류 표시를 켜고 끄려고 식 본문을 블록 본문으로 바꿈] 옛 본문:
        //     => ApplyDamageToVictim(
        //         attacker, target, immediatePresentation, default);
        //   이 3-인자 오버로드는 2-인자 오버로드(SpecialAttackContext의 피해 다리 — 도끼병 휩쓸기 전용)에서만 불린다
        //   (grep: SpecialAttackContext.ApplyDamage 사용처 = SweepAttackBehavior 1곳). 피해 호출 자체는 옛 줄과 같다.
        private void ApplyDamageToVictim(UnitData attacker, IDamageable target, bool immediatePresentation)
        {
            bool previousSweep = _sweepVictimInProgress;
            _sweepVictimInProgress = true;
            try
            {
                ApplyDamageToVictim(attacker, target, immediatePresentation, default);
            }
            finally
            {
                _sweepVictimInProgress = previousSweep;
            }
        }

        private void ApplyDamageToVictim(
            UnitData attacker,
            IDamageable target,
            bool immediatePresentation,
            AttackResultKey presentationResultKey,
            ActiveWave presentationWave = null)
        {
            if (attacker == null || target == null) return;

            int hpBefore = target.Hp;
            // 데미지 적용 (인터페이스의 메서드 호출).
            // [Phase 2] raw = 공격자 팀 공격 연구가 반영된 "유효 공격력"(직격 대상).
            //   이후 ComputeFinalDamage가 ① Tank/CannonCart 건물 2배, ② 피격 대상 팀 방어 감쇄를 적용한다.
            //   연구 미적용(Lv0)이면 EffectiveAttack=기본 공격력 → 기존과 정확히 동일(하위호환).
            int rawDamage = EffectiveAttack(attacker);
            int finalDamage = ComputeFinalDamage(attacker, target, rawDamage);
            PistoleerTimingDiagnostics.Event(attacker, "WriterBefore", AttackPresentationScope.FromResultKey(presentationResultKey), double.NaN,
                $"hp={hpBefore} damage={finalDamage} victim={target.Id} kind={(target is UnitData ? 1 : 2)} effect={presentationResultKey.EffectKind} ordinal={presentationResultKey.ResultOrdinal} clock=local-only");
            // [2026-11-16 비활성화 — 피해 지점 ①을 단일 헬퍼로(Plan S-14)] 옛 줄:
            // target.TakeDamage(finalDamage);
            //   헬퍼는 효과가 없으면 finalDamage를 그대로 TakeDamage에 넘긴다(동작 동일). 대지의 갑주가 걸린 유닛이면
            //   방어 감쇄 뒤 값(finalDamage)에 받는 피해 배율을 곱한다. 아래 진단 줄들의 damage= 는 배율 전 값(종전 의미 그대로)이다.
            IncomingDamage.Apply(_supportEffects, target, finalDamage, rawDamage, ResolveVictimWriter(presentationWave));
            int writerAfter = target.Hp;
            PistoleerTimingDiagnostics.Event(attacker, "WriterAfter", AttackPresentationScope.FromResultKey(presentationResultKey), double.NaN,
                $"hp={target.Hp} before={hpBefore} damage={finalDamage} victim={target.Id} kind={(target is UnitData ? 1 : 2)} effect={presentationResultKey.EffectKind} ordinal={presentationResultKey.ResultOrdinal} clock=local-only");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (presentationWave != null)
                WaveWriterDiagnostic(presentationWave, target, hpBefore, target.Hp, rawDamage, finalDamage, false, "writer-applied");
#endif

            Vector3 impactWorld = ResolveWorldPosition(target);
            bool committedWaveContact = presentationWave != null
                && NetworkContext.ActiveCombatPipelineMode == CombatPipelineMode.CommittedRouteCombat;
            WavePresentationContact committedContact = default;
            bool publishCommittedContact = committedWaveContact
                && TryBuildWaveContact(presentationWave, target, impactWorld, hpBefore, writerAfter, false, out committedContact);
            bool hasImpactPosition = WorldPointXZ.TryCreate(
                impactWorld.x, impactWorld.z, out WorldPointXZ impactPosition);
            _activePresentationFactCollector?.Record(
                attacker, target, hpBefore, target.Hp, hasImpactPosition, impactPosition);

            // 일반화된 공격 이벤트 발행
            GameEvents.OnEntityAttacked.OnNext(new EntityAttackedEvent(attacker, target));

            // 피격 이벤트 발행 — NetworkHealthSync가 구독하여 HP를 모든 클라이언트에 동기화
            // 공격자는 유닛이므로 AttackerId=attacker.Id, AttackerIsUnit=true를 함께 실어
            // 피격 표현 큐가 공격자별 큐를 구성할 수 있게 한다. (Phase 2 — 축 3)
            // 파도(immediatePresentation=true)는 공격자 타격 프레임에 종속하지 않고 즉시 방출된다.
            bool targetIsUnit = target is UnitData;
            GameEvents.OnEntityDamaged.OnNext(
                new EntityDamagedEvent(target, target.Hp, targetIsUnit,
                    attackerId: attacker.Id, attackerIsUnit: true,
                    immediatePresentation: immediatePresentation,
                    presentationResultKey: presentationResultKey,
                    wavePresentationKey: presentationWave != null ? presentationWave.Key : default,
                    // [2026-10-20] 투사체 착탄으로 생긴 피해면 그 번호표를 싣는다(아니면 default — 기존 경로).
                    projectilePresentationKey: ProjectileImpactInProgress ? _projectileImpactKey : default));

            // 사망/게임 종료 이벤트 전에 확정 스냅샷을 발행한다. 사라진 View를 재조회하지 않는다.
            if (presentationWave != null)
            {
                WaveWriterDiagnostic(presentationWave, target, hpBefore, target.Hp, rawDamage, finalDamage, false, "writer-event-after");
                if (publishCommittedContact) EmitWaveContact(presentationWave, committedContact, hpBefore);
                else if (!committedWaveContact) PublishWaveContact(presentationWave, target, impactWorld, hpBefore, target.Hp, false);
            }

            // 타겟 사망 처리
            if (!target.IsAlive)
            {
                // 사망 이벤트 발행.
                // 유닛/건물 전용 이벤트 두 가지로 분리되어 있으므로 타겟 타입에 따라 분기 발행.
                //   - UnitData  → OnUnitDied(UnitDiedEvent)
                //   - BuildingData → OnBuildingDied(BuildingDiedEvent)
                // 데이터 정리(_unitSpawn.RemoveUnit / _buildingPlacement.RemoveBuilding) 직전에
                // 발행하여 구독자(UnitView/BuildingFactory/GameEndUseCase 등)가
                // 도메인 Dictionary에 아직 해당 엔티티가 존재하는 상태에서 후속 처리를 할 수 있도록 한다.
                if (target is UnitData diedUnit)
                {
                    GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(diedUnit));
                }
                else if (target is BuildingData diedBuilding)
                {
                    GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(diedBuilding));
                }

                // 싱글플레이: 사망한 유닛의 전투 상태 정리.
                // 사망한 유닛 자체가 전투 중이었다면 Dictionary에서 제거.
                // StopCombat 이벤트는 발행하지 않음 — EntityDiedClientRpc가 사망 처리를 담당.
                if (!NetworkContext.IsNetworkActive && target is UnitData deadUnit)
                {
                    _combatTargets.Remove(deadUnit.Id);
                }

                // 싱글플레이: 사망한 타겟을 공격 중이던 유닛들의 전투 상태는 제거하지 않음.
                // → 다음 TryAttack() 호출 시 새 타겟을 탐색하거나,
                //   HasEnemyInRange가 false가 되어 MoveAlongPath에서 ClearCombatState() 호출.
                // 이렇게 하면 사망 직후 즉시 StopCombat 이벤트가 발행되지 않고,
                // 자연스러운 타이밍(다음 프레임)에 전투 종료/새 타겟 전환이 발생.

                // 데이터 정리 — Dictionary에서 제거
                if (target is UnitData u)
                    _unitSpawn.RemoveUnit(u.Id);
                else if (target is BuildingData b)
                    _buildingPlacement.RemoveBuilding(b.Id);
            }
        }

        // ====================================================================
        // 힐(회복) 적용 — TorrentSpirit 파도 / 향후 BloomFairy 공용
        // ====================================================================

        /// <summary>
        /// 아군 유닛 1명에게 회복을 적용하고 OnEntityHealed 이벤트를 발행한다.
        /// 피해(ApplyDamageToVictim)와 대칭 구조의 "회복 수렴점"이며, 파도/힐 시스템이 공유한다.
        ///
        /// 멀티플레이: 서버에서 도메인 Hp를 즉시 올리고 이벤트를 발행하면, NetworkHealthSync가
        ///   절대 HP를 클라이언트에 전파(SyncHealClientRpc)하여 각 화면의 HP/치유 텍스트가 맞춰진다.
        /// </summary>
        /// <param name="healer">힐을 시전한 유닛(연출이 힐러를 알 수 있게 Id를 실어 보냄).</param>
        /// <param name="target">회복 대상 아군 유닛.</param>
        /// <param name="amount">회복량(양수).</param>
        /// <param name="showText">
        /// 부유 힐 텍스트를 띄울지 여부. 기본 true(즉발/파도 힐은 종전대로 텍스트 표시).
        /// HoT(지속 회복) 틱은 false로 호출하여 매 틱 텍스트가 뜨는 것을 막는다(HP 적용/동기화는 그대로 진행).
        /// </summary>
        /// <param name="presentationWave">파도 회복이면 그 파도(파도 표현 진단 · 소유권 키). 다른 회복은 null.</param>
        /// <param name="ampSource">
        /// [2026-11-17 단계 B 추가 — 맨 뒤 선택 인자] 회복 출처(재생의 뿌리 「받는 회복 배율」 진단의 Source= 값).
        /// 계산에는 쓰지 않는다 — 출처와 관계없이 같은 배율을 한 번 곱한다. 기본값이라 다른 호출부는 바꾸지 않아도 컴파일된다.
        /// </param>
        private void ApplyHealToUnit(UnitData healer, UnitData target, int amount, bool showText = true,
            ActiveWave presentationWave = null, HealAmpSource ampSource = HealAmpSource.Unspecified)
        {
            if (target == null || amount <= 0)
            {
                if (presentationWave != null) WaveWriterDiagnostic(presentationWave, target, target != null ? target.Hp : -1,
                    target != null ? target.Hp : -1, amount, amount, true, "writer-skipped");
                return;
            }
            if (!target.IsAlive)
            {
                if (presentationWave != null) WaveWriterDiagnostic(presentationWave, target, target.Hp, target.Hp,
                    amount, amount, true, "writer-skipped");
                return;
            }

            int hpBefore = target.Hp;
            // [2026-11-17 지원 스킬 새 상태 단계 B — 구현 단위 B-2 · Plan 6-2-4] 회복 지점 ① — 받는 회복 배율(재생의 뿌리).
            //   자연회복 · BloomFairy 힐(지속 회복 틱) · 파도 회복이 모두 이 줄을 지난다. 대상에 「받는 회복 배율」이 걸려 있으면
            //   서비스가 「회복량 × 1.5 + 지난 나머지」의 정수를 돌려주고 1 미만 나머지는 그 유닛 몫으로 모아 둔다(소수 이월).
            //   효과가 없는 유닛 · 서비스 미주입(null)이면 amount 그대로다 → 기존 회복과 정확히 같다(회귀 안전).
            //   파도 진단(WaveWriterDiagnostic)은 기존대로 요청량(amount)을 남긴다.
            //   [2026-11-25 물결의 가호 Task T-5] 정령 「물결의 가호」가 받는 회복 배율을 걸기 때문에 파도 회복도 이 줄에서 배율이 곱해질 수 있다.
            //   그래서 파도 진단의 요청량은 실제로 오른 회복량과 다를 수 있다 — 실제 HP 변화는 같은 진단의 회복 전 · 후 HP(hpBefore · target.Hp)로 본다.
            //   (종전 문구 「파도는 정령 회복이라 초월 효과와 만나지 않는다」는 정령 쪽에도 받는 회복 배율 스킬이 생겨 맞지 않게 됐다.)
            int healAmount = _supportEffects != null ? _supportEffects.AmplifyHeal(target, amount, ampSource) : amount;
            target.Heal(healAmount);
            int writerAfter = target.Hp;
            bool committedWaveContact = presentationWave != null
                && NetworkContext.ActiveCombatPipelineMode == CombatPipelineMode.CommittedRouteCombat;
            WavePresentationContact committedContact = default;
            bool publishCommittedContact = committedWaveContact
                && TryBuildWaveContact(presentationWave, target, ResolveWorldPosition(target), hpBefore, writerAfter, true, out committedContact);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (presentationWave != null)
                WaveWriterDiagnostic(presentationWave, target, hpBefore, target.Hp, amount, amount, true, "writer-applied");
#endif

            int healerId = healer != null ? healer.Id : -1;
            // showText=false여도 이벤트는 발행한다 — NetworkHealthSync가 이 이벤트로 HP를 클라에 동기화하기 때문.
            //   (FloatingHpTextSpawner만 ShowText 플래그를 보고 텍스트 표시를 건너뛴다.)
            GameEvents.OnEntityHealed.OnNext(
                new EntityHealedEvent(target, target.Hp, isUnit: true,
                    healerId: healerId, healerIsUnit: true,
                    showText: showText,
                    wavePresentationKey: presentationWave != null ? presentationWave.Key : default));
            if (presentationWave != null)
            {
                WaveWriterDiagnostic(presentationWave, target, hpBefore, target.Hp, amount, amount, true, "writer-event-after");
                if (publishCommittedContact) EmitWaveContact(presentationWave, committedContact, hpBefore);
                else if (!committedWaveContact) PublishWaveContact(presentationWave, target, ResolveWorldPosition(target), hpBefore, target.Hp, true);
            }
        }

        // ====================================================================
        // HoT/DoT 시간 지속 효과 공용 시스템 [핵심 신규]
        //   "유닛에 붙는 시간 지속 효과"를 서버 권위로 관리한다.
        //   - HoT(회복): BloomFairy가 부상 아군에 3초간 총 200HP 회복 버프를 건다
        //     (SpecialAttackConfig.asset 값, ×10 스케일. 2026-11-23 정정 — 직전 「총 20HP」).
        //   - DoT(피해): 후속 QuakeSpirit·MushroomBomber가 동일 구조를 재사용한다
        //               (이번 작업에서는 Heal만 실제 배선, Damage 분기는 구조로 수용).
        //   서버 틱 진입점: 싱글=GameBootstrapper.Update / 멀티=NetworkCombatController(IsServer).
        //   파도(TickWaves)와 동일한 소유·틱 패턴을 따른다(이중 틱 금지 — 호출부 가드).
        // ====================================================================

        /// <summary>
        /// 시간 지속 효과의 종류. Heal=지속 회복(HoT), Damage=지속 피해(DoT).
        /// 하나의 레코드/틱 로직이 두 종류를 모두 처리하도록 하여 후속 DoT 유닛이 그대로 재사용한다.
        /// </summary>
        public enum TimedEffectKind
        {
            /// <summary>지속 회복(HoT) — 매 틱 대상 Hp를 올린다. </summary>
            Heal,
            /// <summary>지속 피해(DoT) — 매 틱 대상 Hp를 깎는다(후속 유닛용). </summary>
            Damage
        }

        /// <summary>
        /// 진행 중인 시간 지속 효과 목록(대상별·종류별 1개). 서버(싱글=로컬 서버/멀티=서버)에서만
        /// 채워지고 TickTimedEffects()가 소비한다. 파도(_activeWaves)와 동일한 소유 패턴.
        /// </summary>
        private readonly List<ActiveTimedEffect> _activeTimedEffects = new List<ActiveTimedEffect>(8);
        // This channel owns only presentation identity. The existing list remains the sole HP writer.
        public BloomHealEffectChannel BloomHealEffects { get; } = new BloomHealEffectChannel();

        /// <summary>
        /// BloomFairy 힐 시전 진입점. 상태머신(UnitView.EnterHealLoopV3)이 힐 타격 타이밍에 호출한다.
        /// 대상에게 "3초간 총 200HP 회복"(SpecialAttackConfig.asset 값. 2026-11-23 정정 — 직전 「총 20HP」) HoT를 1회 부여(갱신 규칙 적용 — 아래 ApplyTimedEffect 참조).
        ///
        /// 서버 권위: UnitView의 이동/전투 코루틴은 서버(싱글=로컬 서버/멀티=서버)에서만 도므로
        /// 이 메서드도 서버에서만 호출된다. 클라이언트는 HP/치유 텍스트를 NetworkHealthSync로 수신한다.
        /// </summary>
        /// <param name="healer">힐을 시전한 힐러 유닛(연출/이벤트에 healerId로 실림).</param>
        /// <param name="targetId">회복 대상 아군 유닛의 Id.</param>
        public void CastHeal(UnitData healer, int targetId, UnitHealCastPresentation diagnostic = default)
            => CastHealCore(healer, targetId, diagnostic, null);

        public bool TryCastPinnedBloomHeal(UnitData healer, UnitData target, UnitHealCastPresentation cast)
        {
            if (healer == null || !healer.IsAlive || healer.Type != UnitType.BloomFairy
                || target == null || target.Team != healer.Team || !cast.IsValid || !cast.Active
                || cast.UnitId != healer.Id || cast.TargetId != target.Id
                || !ReferenceEquals(FindTargetById(healer.Id, true), healer))
                return false;
            return CastHealCore(healer, target.Id, cast, target);
        }

        private bool CastHealCore(UnitData healer, int targetId, UnitHealCastPresentation diagnostic, UnitData expectedTarget)
        {
            if (healer == null) return false;
            if (!_unitSpawn.Units.TryGetValue(targetId, out UnitData target) || target == null || !target.IsAlive
                || (expectedTarget != null && !ReferenceEquals(target, expectedTarget)))
            {
                UnitHealCastDiagnostics.Event("CastOutcome", diagnostic, "Outcome=TargetUnavailable");
                return false;
            }

            // [이슈 3 수정 — 2026-07-18] 캐스트 대기(HitFrameTimes ≒ 1초) 사이에 대상이 이미
            //   풀피가 됐다면 HoT를 부여하지 않고 조용히 반환한다.
            //   왜 필요한가(초급자용 설명):
            //     힐러는 대상을 정한 뒤 힐 타격 타이밍(약 1초)까지 기다렸다가 이 CastHeal을 호출한다.
            //     그 1초 사이에 다른 힐이 대상을 MaxHp까지 채웠을 수 있는데, 그럼에도 HoT 레코드를
            //     만들면 다음 서버 틱에서 "이미 풀피" 판정으로 곧바로 제거되어 한 힐 사이클이 낭비된다.
            //     (데이터가 깨지지는 않지만 힐이 헛돌게 된다.) 여기서 미리 걸러 두면 상태머신이
            //     다음 재탐색에서 실제로 부상당한 다른 아군을 고르게 된다.
            //   (대상 사망/제거 시 무시하는 기존 동작은 위 IsAlive 가드가 그대로 담당한다.)
            if (target.Hp >= target.MaxHp)
            {
                UnitHealCastDiagnostics.Event("CastOutcome", diagnostic, "Outcome=FullHP");
                return false;
            }

            // [Phase 2] BloomFairy 힐량은 초월 "식물" 그룹의 공격력 트랙 레벨을 따라 스케일한다(규칙 6).
            //   BloomFairy는 순수 힐러(AttackPower 없음)라 AttackPower 경로가 없으므로, 그룹 공격 레벨을 직접 조회한다.
            //   _upgrade 미주입 시 기본 힐량(_bloomHealAmount)으로 폴백(하위호환).
            int healAmount = _upgrade != null
                ? _upgrade.ScaleByGroupAttack(healer.Team, UpgradeGroup.TransPlant, _bloomHealAmount)
                : _bloomHealAmount;

            // 진단 key만 기존 upsert에 붙인다. 총량·지속·diff 틱·HP writer는 동일하다.
            AddOrRefreshTimedEffect(healer, target, TimedEffectKind.Heal, healAmount,
                _bloomHealDuration, tickInterval: 0f, tickAmount: 0, diagnostic: diagnostic,
                bloomProvenance: healer.Type == UnitType.BloomFairy, pinnedHealTarget: expectedTarget);
            UnitHealCastDiagnostics.Event("CastOutcome", diagnostic,
                $"Outcome=Applied, Total={healAmount}, Duration={_bloomHealDuration}, HP={target.Hp}");
            return true;
        }

        /// <summary>
        /// 대상 유닛에 시간 지속 효과(HoT/DoT)를 부여한다.
        ///
        /// 갱신 규칙(중첩 없음 — 설계 확정 8):
        ///   같은 대상에 같은 종류(Heal/Damage) 효과가 이미 있으면 새 레코드를 추가하지 않고
        ///   기존 레코드의 남은 시간·총량·누적량을 리셋(재부여)한다. → 대상별 동종 효과는 항상 1개.
        ///
        /// 총량 정확성(분할 오차 방지):
        ///   틱마다 "지금까지 적용됐어야 할 누적량 − 이미 적용한 량"의 차이(diff)만 적용하므로,
        ///   프레임 수·프레임레이트와 무관하게 지속시간이 끝나면 정확히 totalAmount에 도달한다.
        /// </summary>
        /// <param name="source">효과를 건 유닛(healer/attacker). 연출 attribution에 Id로 사용.</param>
        /// <param name="target">효과가 붙는 대상 유닛.</param>
        /// <param name="kind">Heal(HoT) 또는 Damage(DoT).</param>
        /// <param name="totalAmount">지속시간 동안 적용할 총량(HP, 양수).</param>
        /// <param name="duration">지속시간(초, 양수).</param>
        public void ApplyTimedEffect(UnitData source, UnitData target,
            TimedEffectKind kind, int totalAmount, float duration)
        {
            // 연속(프레임 diff) 모드 — HoT가 쓰는 기존 방식. 틱 간격 0 = "매 프레임 부드럽게" 진행.
            AddOrRefreshTimedEffect(source, target, kind, totalAmount, duration,
                tickInterval: 0f, tickAmount: 0);
        }

        /// <summary>
        /// 대상 유닛에 "초 단위 discrete 틱" DoT(지속 피해)를 부여한다(MushroomBomber 착탄 DoT 등).
        ///
        /// 힐(HoT)의 연속 모드와 다른 점(요구 7):
        ///   - HoT는 매 프레임 조금씩 부드럽게 회복(diff 방식)하고 완료 시 텍스트 1회.
        ///   - DoT는 <b>틱 간격(예: 1초)마다 한 번씩 뚝뚝</b> 피해가 들어가고, 매 틱 데미지 텍스트(남은 체력)가 뜬다.
        ///
        /// 틱당 피해 = 초당 피해 × 틱 간격을 <b>올림</b>(CeilToInt)한다(예: MushroomBomber ceil(20×1)=20).
        /// 총량 = 초당 피해 × 지속을 반올림해 상한으로 두어(예: 20×3=60), 올림 때문에 총 피해가 60을 넘지 않도록 클램프한다.
        /// (MushroomBomber 실제 값 초당 20 · 3초 = SpecialAttackConfig.asset, ×10 스케일.
        ///  2026-11-23 정정 — 직전 예 「ceil(2×1)=2」·「2×3=6」·「6을 넘지 않도록」은 ×10 스케일 이전 값이었다.)
        /// </summary>
        /// <param name="source">DoT를 건 공격자(없으면 null — attribution만 영향).</param>
        /// <param name="target">DoT를 받을 대상 유닛.</param>
        /// <param name="perSecond">초당 피해량(HP/초, 양수).</param>
        /// <param name="duration">지속시간(초, 양수).</param>
        /// <param name="tickInterval">틱 간격(초, 양수). 이 간격마다 한 번씩 피해가 들어간다.</param>
        public void ApplyDamageOverTime(UnitData source, UnitData target,
            float perSecond, float duration, float tickInterval,
            TimedDamageVisual visual = TimedDamageVisual.None, AttackEffectPresentation origin = default, AttackPresentationScope nativeAttackScope = default)
        {
            if (target == null || !target.IsAlive) return;
            if (perSecond <= 0f || duration <= 0f) return;

            // 방어적: 틱 간격이 비정상(0 이하)이면 1초로 보정(0 나눗셈/무한 루프 방지).
            float interval = tickInterval > 0.0001f ? tickInterval : 1f;

            // 총량 상한(올림 초과 방지 클램프) = 초당 피해 × 지속(반올림). 예: MushroomBomber 20×3=60.
            //   (2026-11-23 정정 — 직전 「예: 2×3=6」)
            int totalAmount = Mathf.Max(0, Mathf.RoundToInt(perSecond * duration));
            if (totalAmount <= 0) return;

            // 틱당 피해 = 초당 피해 × 틱 간격(올림). 예: MushroomBomber ceil(20×1)=20. 최소 1 보장.
            //   (2026-11-23 정정 — 직전 「예: ceil(2×1)=2」)
            int tickAmount = Mathf.Max(1, Mathf.CeilToInt(perSecond * interval));

            AddOrRefreshTimedEffect(source, target, TimedEffectKind.Damage, totalAmount, duration,
                tickInterval: interval, tickAmount: tickAmount, damageVisual: visual, damageOrigin: origin, nativeAttackScope: nativeAttackScope);
        }

        /// <summary>
        /// MushroomBomber 착탄 DoT 부여 진입점. SpecialAttackContext.ApplyDot 델리게이트로 주입되어
        /// BlastAttackBehavior가 반경 판정으로 고른 각 적 유닛에 대해 호출한다.
        /// DoT의 초당 피해/지속/틱 간격은 이 UseCase에 캡슐화돼 있으므로 핸들러는 대상만 넘긴다.
        /// </summary>
        /// <param name="attacker">DoT를 건 공격자(버섯폭격기).</param>
        /// <param name="victim">DoT를 받을 적 유닛.</param>
        private void ApplyBlastDot(UnitData attacker, UnitData victim)
        {
            ApplyDamageOverTime(attacker, victim, _blastDotPerSecond, _blastDotDuration, BlastDotTickInterval, TimedDamageVisual.Poison);
        }

        /// <summary>
        /// QuakeAreaEffect가 고른 각 적(유닛/건물)에 기존 스플래시 피해를 적용한다.
        ///
        /// ⚠️ DoT와 달리 "즉발 1회 피해"다.
        ///    스플래시 피해량 = 올림(공격력 × damageRatio). 예: QuakeSpirit 공격력 200 × 0.5 = 100
        ///    (UnitStatsConfig.asset type 15 공격력 200. 2026-11-23 정정 — 직전 「공격력 20 × 0.5 = 10」).
        ///    주 타깃은 이미 ExecuteAttack에서 100%(공격력 그대로)를 받았으므로 여기 스플래시에서 제외된다
        ///    (QuakeAreaEffect가 주 타깃을 제외한다).
        /// </summary>
        /// <param name="attacker">스플래시를 준 공격자(대지의 정령).</param>
        /// <param name="victim">스플래시 피해를 받을 적 유닛 또는 적 건물.</param>
        /// <param name="damageRatio">설정에서 주입된 공격력 대비 피해 비율.</param>
        private void ApplyQuakeSplash(UnitData attacker, IDamageable victim, float damageRatio)
        {
            if (attacker == null || victim == null || !victim.IsAlive) return;

            // 스플래시 피해량 = 올림(유효 공격력 × 비율). 소수점은 항상 올려(예: 15×0.5=7.5 → 8) 최소 손실을 보장.
            // [Phase 2] 공격력 파생 피해(스플래시)도 공격 연구에 따라 커진다 → EffectiveAttack 사용.
            int amount = Mathf.CeilToInt(EffectiveAttack(attacker) * damageRatio);
            if (amount <= 0) return;

            // 즉발 피해(DoT 아님). 도끼병 휩쓸기와 동일하게 immediatePresentation=false로 주어
            // 피격 연출이 공격자 타격 프레임에 맞춰 방출되도록 한다(규칙 26 — AoE 동시 방출은
            // HitPresentationQueue의 단일 타격 프레임 분기가 처리).
            ApplyFixedDamageToVictim(attacker, victim, amount, immediatePresentation: false);
        }

        /// <summary>
        /// 지정한 "임의 량(amount)"의 즉발 피해를 대상(유닛/건물)에 1회 적용하고 사망까지 처리하는 헬퍼.
        ///
        /// <see cref="ApplyDamageToVictim(UnitData, IDamageable, bool)"/>는 피해량이 attacker.AttackPower로
        /// 고정이라 스플래시(공격력의 50%)처럼 "임의 량"에는 쓸 수 없다. 그래서 피해량만 파라미터로 받는
        /// 별도 경로를 둔다(기존 주 타깃 단일 피해 경로는 무변경 — 회귀 방지). 피해 적용 + 이벤트 발행 +
        /// 사망 처리 순서는 <see cref="ApplyDamageToVictim(UnitData, IDamageable, bool)"/>와 동일하게 맞춰
        /// 멀티플레이 HP 동기화(OnEntityDamaged 발행 형식)의 일관성을 보장한다.
        /// </summary>
        /// <param name="attacker">공격자 유닛(피해 attribution).</param>
        /// <param name="target">피해를 받을 대상(유닛 또는 건물).</param>
        /// <param name="amount">이번에 적용할 피해량(양수).</param>
        /// <param name="immediatePresentation">
        ///   true면 피격 표현 큐가 공격자 타격 프레임을 기다리지 않고 즉시 방출(파도/DoT 계열).
        ///   QuakeSpirit 즉발 스플래시는 false(공격자 타격 프레임에 맞춤).
        /// </param>
        private void ApplyFixedDamageToVictim(UnitData attacker, IDamageable target, int amount, bool immediatePresentation)
        {
            if (attacker == null || target == null || amount <= 0) return;

            int hpBefore = target.Hp;
            // 피해 적용(임의 량). 스플래시도 직격과 동일하게 방어력 감쇄(+건물 2배 판정)를 거친다.
            // 방어력 0(Phase 1)이면 ComputeFinalDamage(amount)=amount → 기존과 동일(하위호환).
            // [2026-11-16 비활성화 — 피해 지점 ②를 단일 헬퍼로(Plan S-14)] 옛 줄:
            // target.TakeDamage(ComputeFinalDamage(attacker, target, amount));
            IncomingDamage.Apply(_supportEffects, target, ComputeFinalDamage(attacker, target, amount), amount, IncomingDamageWriter.Splash);

            Vector3 impactWorld = ResolveWorldPosition(target);
            bool hasImpactPosition = WorldPointXZ.TryCreate(
                impactWorld.x, impactWorld.z, out WorldPointXZ impactPosition);
            _activePresentationFactCollector?.Record(
                attacker, target, hpBefore, target.Hp, hasImpactPosition, impactPosition);

            // 일반화된 공격 이벤트 발행(주 타깃 단일 피해 경로와 동일).
            GameEvents.OnEntityAttacked.OnNext(new EntityAttackedEvent(attacker, target));

            // 피격 이벤트 발행 — NetworkHealthSync가 구독해 모든 클라이언트에 HP를 동기화한다.
            bool targetIsUnit = target is UnitData;
            GameEvents.OnEntityDamaged.OnNext(
                new EntityDamagedEvent(target, target.Hp, targetIsUnit,
                    attackerId: attacker.Id, attackerIsUnit: true,
                    immediatePresentation: immediatePresentation,
                    presentationResultKey: default, wavePresentationKey: default,
                    // [2026-10-20] 투사체 착탄 중의 고정량 피해(범위 등)도 같은 번호표로 착탄 순간에 함께 표시한다.
                    projectilePresentationKey: ProjectileImpactInProgress ? _projectileImpactKey : default));

            // 사망 처리 — ApplyDamageToVictim(3-인자)의 사망 경로와 동일 순서(이벤트 → 상태 정리 → 제거).
            if (!target.IsAlive)
            {
                if (target is UnitData diedUnit)
                {
                    GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(diedUnit));
                }
                else if (target is BuildingData diedBuilding)
                {
                    GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(diedBuilding));
                }

                // 싱글플레이: 사망한 유닛 자체의 전투 상태 정리(멀티는 EntityDiedClientRpc가 담당).
                if (!NetworkContext.IsNetworkActive && target is UnitData deadUnit)
                {
                    _combatTargets.Remove(deadUnit.Id);
                }

                // 데이터 정리 — 도메인 Dictionary에서 제거.
                if (target is UnitData u)
                    _unitSpawn.RemoveUnit(u.Id);
                else if (target is BuildingData b)
                    _buildingPlacement.RemoveBuilding(b.Id);
            }
        }

        // ====================================================================
        // 스킬(건물) 출처 범위 피해 — 타입 A(즉발) · 타입 B(장판 DoT) [Phase 1]
        //
        //   스킬 건물이 시전자라 UnitData 공격자가 없다(§9-2). 기존 유닛 공격 경로
        //   (ComputeFinalDamage/ApplyFixedDamageToVictim)는 UnitData attacker를 요구하므로
        //   그대로 쓸 수 없다. → 건물/스킬 출처 전용 피해 경로를 신설한다(기존 경로 무변경 — 회귀 없음).
        //     · Tank/CannonCart 건물 2배는 미적용(§9-2 — 건물 출처).
        //     · 타입 A는 방어 감쇄 O(DamageCalculator.ApplyDefense), 타입 B DoT는 무감쇄(기존 DoT 구조).
        //     · 아군 제외.
        //
        //   좌표계 주의(왜 SpecialAttackContext 헬퍼를 재사용하지 않는가):
        //     기존 CollectEnemyUnitsInRadius(SpecialAttackContext)는 UnitData attacker와
        //     positionProvider(뷰 좌표)를 요구한다. 스킬은 UnitData 공격자가 없고, 조준 중심이
        //     "맵 지점"이라 뷰 좌표 기준이 없다. 그래서 도메인 월드(_mapper.HexToWorld) 기준으로
        //     중심·대상 좌표를 일관 처리하는 전용 수집 헬퍼를 둔다(양 팀 좌표계 정합).
        //     ViewConverter는 위치를 중심 대칭 반전만 하므로 거리 스케일은 뷰/도메인이 동일하다.
        // ====================================================================

        // 스킬 반경 수집용 재사용 버퍼(GC 절감). 서버/싱글 단일 스레드에서만 사용되므로 재사용 안전.
        //   유닛/건물은 Id 카운터가 달라 값이 겹칠 수 있으므로 버퍼를 분리한다(규칙 29 교훈).
        private readonly List<UnitData> _skillUnitVictims = new List<UnitData>(16);
        private readonly List<BuildingData> _skillBuildingVictims = new List<BuildingData>(8);

        /// <summary>
        /// 타입 A — 스킬(건물) 출처 즉발 범위 피해. 조준 중심의 원형 반경 안 적 유닛·적 건물에게
        /// 방어 감쇄를 적용한 1회 피해를 준다(Tank 2배 미적용). 아군 제외.
        /// </summary>
        /// <param name="casterTeam">시전 팀(아군/적 판정 기준).</param>
        /// <param name="center">조준 중심(도메인 월드 좌표, 연속 Vector3, XZ·Y=0).</param>
        /// <param name="radius">원형 반경(월드 단위).</param>
        /// <param name="rawDamage">감쇄 전 원본 피해(×10 스케일).</param>
        /// <param name="sourceBuildingId">시전 건물 Id(피격 연출 attribution).</param>
        public void ApplySkillInstantAreaDamage(TeamId casterTeam, Vector3 center, float radius, int rawDamage, int sourceBuildingId)
        {
            if (rawDamage <= 0 || radius <= 0f) return;

            // 중심(center)은 이미 도메인 월드 좌표(연속 Vector3)이므로 Y=0 정규화만 수행한다.
            Vector3 centerWorld = Flatten(center);
            float radiusSqr = radius * radius;

            // 1) 반경 내 적 유닛/건물 선수집(순회 중 사망 제거로 인한 컬렉션 변경 회피 — 2단계).
            _skillUnitVictims.Clear();
            CollectEnemyUnitsInRadiusDomain(casterTeam, centerWorld, radiusSqr, _skillUnitVictims);
            _skillBuildingVictims.Clear();
            CollectEnemyBuildingsInRadiusDomain(casterTeam, centerWorld, radiusSqr, _skillBuildingVictims);

            // 2) 즉발 피해 적용(방어 감쇄 O, 2배 미적용).
            for (int i = 0; i < _skillUnitVictims.Count; i++)
                ApplySkillInstantDamageToVictim(_skillUnitVictims[i], rawDamage, sourceBuildingId);
            for (int i = 0; i < _skillBuildingVictims.Count; i++)
                ApplySkillInstantDamageToVictim(_skillBuildingVictims[i], rawDamage, sourceBuildingId);
        }

        /// <summary>
        /// 타입 B — 스킬(건물) 출처 범위 지속 피해(장판). 조준 중심의 원형 반경 안 적 유닛에게
        /// 지속시간 동안 DoT(무감쇄, 초 단위 discrete 틱)를 부여한다. 틱은 TickTimedEffects가 소비.
        /// 건물은 대상이 아니다(DoT 시스템은 유닛 대상 — 기존 구조 그대로).
        /// </summary>
        /// <param name="casterTeam">시전 팀(아군/적 판정 기준).</param>
        /// <param name="center">조준 중심(도메인 월드 좌표, 연속 Vector3, XZ·Y=0).</param>
        /// <param name="radius">원형 반경(월드 단위).</param>
        /// <param name="damagePerSecond">초당 피해(×10 스케일).</param>
        /// <param name="duration">지속시간(초).</param>
        public void ApplySkillAreaDot(TeamId casterTeam, Vector3 center, float radius, float damagePerSecond, float duration)
        {
            if (damagePerSecond <= 0f || duration <= 0f || radius <= 0f) return;

            // 중심(center)은 이미 도메인 월드 좌표(연속 Vector3)이므로 Y=0 정규화만 수행한다.
            Vector3 centerWorld = Flatten(center);
            float radiusSqr = radius * radius;

            _skillUnitVictims.Clear();
            CollectEnemyUnitsInRadiusDomain(casterTeam, centerWorld, radiusSqr, _skillUnitVictims);

            for (int i = 0; i < _skillUnitVictims.Count; i++)
            {
                UnitData victim = _skillUnitVictims[i];
                if (victim == null || !victim.IsAlive) continue;
                // 건물 출처라 source=null(UnitData 공격자 없음 — AddOrRefreshTimedEffect가 SourceId=-1로 안전 처리).
                // 무감쇄 DoT — ApplyDamageOverTime은 ComputeFinalDamage를 우회하므로 자동으로 방어 미적용.
                ApplyDamageOverTime(null, victim, damagePerSecond, duration, BlastDotTickInterval);
            }
        }

        /// <summary>
        /// 타입 C — 전역 상태변경(버프/디버프/제어/회복). 지정 팀의 살아있는 유닛 전체에 상태효과를 부여한다.
        /// 조준 없음(전역 즉시). 회복(HealOverTime)은 기존 HoT를 재사용하고, 그 외는 상태 시스템에 담는다.
        ///
        /// 멀티플레이 동기화(규칙 25):
        ///   서버 권위 발동(raiseNetworkEvent=true)이면 상태 부여 후 OnGlobalStatusApplied를 발화한다.
        ///   NetworkSkillController(서버)가 이를 구독해 양 클라에 브로드캐스트하고, 각 클라는
        ///   raiseNetworkEvent=false로 이 메서드를 다시 호출해 자기 유닛에 상태를 재현한다(유효 스탯 재계산).
        ///   회복은 HP가 이미 NetworkHealthSync로 동기화되므로 브로드캐스트하지 않는다(이중 힐 방지).
        /// </summary>
        /// <param name="team">상태를 부여할 대상 팀(실행기가 아군/적 판정을 마친 결과).</param>
        /// <param name="kind">상태 종류(공격 배율/이속 배율/빙결/기절/지속 회복).</param>
        /// <param name="magnitude">강도(배율 또는 회복량 — ×10 스케일).</param>
        /// <param name="duration">지속시간(초).</param>
        /// <param name="raiseNetworkEvent">서버 권위 발동이면 true(멀티 브로드캐스트 트리거). 클라 재현 호출이면 false.</param>
        public void ApplySkillGlobalStatus(TeamId team, StatusEffectKind kind, float magnitude, float duration, bool raiseNetworkEvent)
        {
            if (duration <= 0f || kind == StatusEffectKind.None) return;

            // [2026-11-10 강화 스킬 진단 [SKILL-BUFF]] 이번 적용 1건의 진단 묶음을 시작한다(대상 수 · 재적용 수 · 만료 추적용).
            //   에디터 · 개발 빌드 전용 — 릴리스에서는 아래 Diag 호출 3개가 모두 사라진다. 적용 동작은 바꾸지 않는다.
            DiagBeginSkillBuffBatch(team, kind, magnitude, duration, raiseNetworkEvent);

            // 대상 팀의 살아있는 유닛 전체 순회.
            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (unit == null || !unit.IsAlive) continue;
                if (unit.Team != team) continue;

                if (kind == StatusEffectKind.HealOverTime)
                {
                    // 회복은 기존 HoT 재사용 — 총 회복량 = magnitude(×10 스케일), 지속 = duration.
                    //   HP는 OnEntityHealed → NetworkHealthSync가 동기화하므로 상태 시스템에 담지 않는다.
                    int healAmount = Mathf.Max(0, Mathf.RoundToInt(magnitude));
                    if (healAmount > 0)
                        ApplyTimedEffect(null, unit, TimedEffectKind.Heal, healAmount, duration);
                }
                else
                {
                    // 버프/디버프/제어 — 상태 시스템에 부여(유효 스탯 접근자가 배율/게이트로 합성).
                    //   [진단] 부여 "전에" 대상 1기를 센다(같은 종류가 이미 걸려 있었으면 재적용으로 센다 — L6 RefreshedCount).
                    DiagNoteSkillBuffTarget(unit, kind);
                    _statusSystem?.Apply(unit.Id, new StatusEffect(kind, magnitude, duration, team));
                }
            }

            // [진단 L1 · L9] 적용 직후 1줄 — 서버 권위 발동이면 BuffApplied, 순수 Client 재현이면 BuffStatusReceived.
            DiagEndSkillBuffBatch(raiseNetworkEvent);

            // 멀티 클라 재현용 브로드캐스트 트리거(서버 권위 발동만). 회복은 HP 동기화로 충분해 발화하지 않는다.
            if (raiseNetworkEvent && kind != StatusEffectKind.HealOverTime)
                OnGlobalStatusApplied?.Invoke(team, kind, magnitude, duration);
        }

        /// <summary>
        /// 스킬(건물) 출처 즉발 피해 1회를 대상(유닛/건물)에 적용하고 사망까지 처리하는 전용 헬퍼.
        /// UnitData 공격자가 없다는 점을 빼면 ApplyFixedDamageToVictim과 동일한 순서
        /// (피해 → 이벤트 → 사망 처리)를 따라 멀티플레이 HP 동기화 형식을 일관되게 유지한다.
        ///
        /// 방어 감쇄:
        ///   유닛은 피격 대상 팀 방어 연구(_upgrade.GetDefense) 또는 스냅샷(UnitData.Defense)으로 감쇄.
        ///   건물은 방어 트랙이 없어 0(무감쇄). Tank 2배는 건물 출처라 적용하지 않는다(§9-2).
        /// </summary>
        /// <param name="target">피해를 받을 대상(유닛/건물).</param>
        /// <param name="rawDamage">감쇄 전 원본 피해(양수).</param>
        /// <param name="sourceBuildingId">시전 건물 Id(피격 연출 attribution).</param>
        private void ApplySkillInstantDamageToVictim(IDamageable target, int rawDamage, int sourceBuildingId)
        {
            if (target == null || !target.IsAlive || rawDamage <= 0) return;

            // 방어력 산출 — 유닛만 방어 감쇄, 건물은 0(무감쇄).
            int defense = 0;
            if (target is UnitData u)
            {
                defense = _upgrade != null
                    ? _upgrade.GetDefense(u.Team, u.Type)
                    : u.Defense;
            }

            int finalDamage = DamageCalculator.ApplyDefense(rawDamage, defense);
            // [2026-11-16 비활성화 — 피해 지점 ③을 단일 헬퍼로(Plan S-14)] 옛 줄:
            // target.TakeDamage(finalDamage);
            IncomingDamage.Apply(_supportEffects, target, finalDamage, rawDamage, IncomingDamageWriter.Skill);

            // 피격 이벤트 발행 — NetworkHealthSync가 구독해 모든 클라이언트에 HP를 동기화한다.
            //   공격자가 건물이므로 attackerIsUnit=false(피격 표현 큐의 타워형 즉시 방출 경로),
            //   immediatePresentation=true로 공격자 타격 프레임을 기다리지 않고 즉시 방출한다.
            bool targetIsUnit = target is UnitData;
            GameEvents.OnEntityDamaged.OnNext(
                new EntityDamagedEvent(target, target.Hp, targetIsUnit,
                    attackerId: sourceBuildingId, attackerIsUnit: false,
                    immediatePresentation: true));

            // 사망 처리 — ApplyFixedDamageToVictim의 사망 경로와 동일 순서(이벤트 → 상태 정리 → 제거).
            if (!target.IsAlive)
            {
                if (target is UnitData diedUnit)
                {
                    GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(diedUnit));
                }
                else if (target is BuildingData diedBuilding)
                {
                    GameEvents.OnBuildingDied.OnNext(new BuildingDiedEvent(diedBuilding));
                }

                if (!NetworkContext.IsNetworkActive && target is UnitData deadUnit)
                {
                    _combatTargets.Remove(deadUnit.Id);
                }

                if (target is UnitData ru)
                    _unitSpawn.RemoveUnit(ru.Id);
                else if (target is BuildingData rb)
                    _buildingPlacement.RemoveBuilding(rb.Id);
            }
        }

        /// <summary>
        /// [진단 전용 — 2026-11-09 EMP · 포격 테스트 진단 로그] 스킬 범위 판정과 "같은 기준"으로 원 안의 적 유닛 · 적 건물을 모은다.
        /// 피해 · 상태를 주지 않고 목록만 채운다(읽기 전용). SkillActivationUseCase의 진단 로그 헬퍼(개발 축 [Conditional])만
        /// 부르므로 릴리스 빌드에서는 호출 자체가 사라진다. 판정용 재사용 버퍼(_skillUnitVictims 등)는 건드리지 않는다
        /// — 호출자가 넘긴 목록에만 담는다(판정 중간 상태를 진단이 덮어쓰지 않도록).
        /// </summary>
        /// <param name="casterTeam">시전 팀(이 팀은 제외).</param>
        /// <param name="center">조준 중심(도메인 월드 — Y는 무시).</param>
        /// <param name="radius">원형 반경(월드 단위). 0 이하 · NaN이면 아무것도 담지 않는다.</param>
        /// <param name="units">원 안 살아 있는 적 유닛을 담을 목록(먼저 비운다). null이면 유닛은 건너뛴다.</param>
        /// <param name="buildings">원 안 살아 있는 적 건물을 담을 목록(먼저 비운다). null이면 건물은 건너뛴다.</param>
        public void CollectSkillAreaTargetsForDiagnostics(TeamId casterTeam, Vector3 center, float radius,
                                                          List<UnitData> units, List<BuildingData> buildings)
        {
            units?.Clear();
            buildings?.Clear();
            if (!(radius > 0f)) return;
            Vector3 centerWorld = Flatten(center);
            float radiusSqr = radius * radius;
            if (units != null && _unitSpawn != null) CollectEnemyUnitsInRadiusDomain(casterTeam, centerWorld, radiusSqr, units);
            if (buildings != null && _buildingPlacement != null) CollectEnemyBuildingsInRadiusDomain(casterTeam, centerWorld, radiusSqr, buildings);
        }

        /// <summary>
        /// 조준 중심(도메인 월드)에서 원형 반경 안의 적 유닛을 수집한다(스킬 전용, 도메인 좌표 기준).
        /// 아군/사망 유닛은 제외한다(규칙 16). BlastAttackBehavior.CollectEnemyUnitsInRadius와 같은
        /// 알고리즘이지만, UnitData 공격자·뷰 좌표 대신 TeamId·도메인 좌표(_mapper.HexToWorld)를 쓴다.
        /// </summary>
        private void CollectEnemyUnitsInRadiusDomain(TeamId casterTeam, Vector3 centerWorld, float radiusSqr, List<UnitData> result)
        {
            foreach (var unit in _unitSpawn.Units.Values)
            {
                if (unit == null || !unit.IsAlive) continue;
                if (unit.Team == casterTeam) continue; // 아군 제외(규칙 16).

                Vector3 rel = Flatten(_mapper.HexToWorld(unit.Position)) - centerWorld;
                if (rel.sqrMagnitude <= radiusSqr)
                    result.Add(unit);
            }
        }

        /// <summary>
        /// 조준 중심(도메인 월드)에서 원형 반경 안의 적 건물을 수집한다(스킬 전용, 도메인 좌표 기준).
        /// 아군 건물은 제외한다(규칙 16). QuakeAreaEffect.CollectEnemyBuildingsInRadius와 같은
        /// 알고리즘이지만, TeamId·도메인 좌표 기준이다.
        /// </summary>
        private void CollectEnemyBuildingsInRadiusDomain(TeamId casterTeam, Vector3 centerWorld, float radiusSqr, List<BuildingData> result)
        {
            foreach (var building in _buildingPlacement.Buildings.Values)
            {
                if (building == null || !building.IsAlive) continue;
                if (building.Team == casterTeam) continue; // 아군 건물 제외(규칙 16).

                Vector3 rel = Flatten(_mapper.HexToWorld(building.Position)) - centerWorld;
                if (rel.sqrMagnitude <= radiusSqr)
                    result.Add(building);
            }
        }

        /// <summary>
        /// 시간 지속 효과(HoT/DoT) 1개를 목록에 추가하거나, 같은 대상·종류가 이미 있으면 리셋(갱신)한다.
        /// ApplyTimedEffect(연속 HoT)와 ApplyDamageOverTime(discrete DoT)이 공유하는 내부 upsert.
        ///
        /// 갱신 규칙(중첩 없음 — 설계 확정): 같은 대상에 같은 종류 효과가 있으면 새 레코드를 추가하지 않고
        /// 기존 레코드의 남은 시간·총량·누적량·틱 상태를 전부 리셋한다. → 대상별 동종 효과는 항상 1개.
        /// </summary>
        /// <param name="source">효과를 건 유닛(healer/attacker). 없으면 null.</param>
        /// <param name="target">효과가 붙는 대상 유닛.</param>
        /// <param name="kind">Heal(HoT) 또는 Damage(DoT).</param>
        /// <param name="totalAmount">지속시간 동안 적용할 총량(HP, 양수).</param>
        /// <param name="duration">지속시간(초, 양수).</param>
        /// <param name="tickInterval">틱 간격(초). 0 이하면 연속(프레임 diff) 모드, 양수면 discrete 틱 모드.</param>
        /// <param name="tickAmount">discrete 틱 모드에서 틱당 적용량(올림값). 연속 모드에서는 0.</param>
        private void AddOrRefreshTimedEffect(UnitData source, UnitData target,
            TimedEffectKind kind, int totalAmount, float duration, float tickInterval, int tickAmount,
            UnitHealCastPresentation diagnostic = default, bool bloomProvenance = false,
            TimedDamageVisual damageVisual = TimedDamageVisual.None, AttackEffectPresentation damageOrigin = default,
            AttackPresentationScope nativeAttackScope = default, UnitData pinnedHealTarget = null)
        {
            if (target == null || !target.IsAlive) return;
            if (totalAmount <= 0) return;

            int sourceId = source != null ? source.Id : -1;

            // 연속 Heal은 등록 전 global 틱 시간을 받지 않는다. 등록/재부여가 같은
            // scaled clock 표본을 소유하므로 싱글 일시정지 중에는 진행하지 않는다.
            double registeredLocal = kind == TimedEffectKind.Heal
                ? UnityEngine.Time.timeAsDouble : 0d;

            // 같은 대상 + 같은 종류 효과가 이미 있으면 리셋(중첩 방지).
            for (int i = 0; i < _activeTimedEffects.Count; i++)
            {
                ActiveTimedEffect e = _activeTimedEffects[i];
                if (e.TargetId == target.Id && e.Kind == kind)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    UnitHealCastDiagnostics.Event("HoTResult", e.HealDiagnostic,
                        $"Outcome=Superseded, Elapsed={e.Elapsed:G9}, Duration={e.Duration:G9}, ActualHealed={e.ActualHealed}, HP={target.Hp}, FirstAttempt={e.HealProbeFirstAttempt}, FirstPositive={e.HealProbeFirstGain}");
                    e.HealDiagnostic = diagnostic;
                    e.HealProbeFirstAttempt = false;
                    e.HealProbeFirstGain = false;
                    // 기존: e.HealProbeRegisteredLocal = UnityEngine.Time.timeAsDouble;
                    e.HealProbeRegisteredLocal = registeredLocal;
#endif
                    ObserveNativeBurnComplete(e, ReferenceEquals(e.DamageTarget, target)
                        ? nativeAttackScope.IsValid ? "Refreshed" : "UnscopedOverwrite"
                        : "TargetLifetimeChanged");
                    e.SourceId = sourceId;
                    e.PinnedHealTarget = pinnedHealTarget;
                    e.TotalAmount = totalAmount;
                    e.Duration = duration;
                    e.Elapsed = 0f;
                    e.AppliedAmount = 0;
                    e.ActualHealed = 0;   // 갱신(재부여) → 누적 회복량도 리셋. 다음 완료 시 이 생애의 총량만 표시.
                    e.TickInterval = tickInterval;
                    e.TickAmount = tickAmount;
                    e.TickAccumulator = 0f;
                    e.HealRegisteredAt = registeredLocal;
                    e.HealDeadline = registeredLocal + duration;
                    e.HealLastClock = registeredLocal;
                    ObserveBloomUpsert(e, target, bloomProvenance);
                    ObserveDamageUpsert(e, target, damageVisual, damageOrigin);
                    ObserveNativeBurnUpsert(e, target, damageVisual, nativeAttackScope, refreshed: true);
                    return;
                }
            }

            // 신규 레코드 추가.
            _activeTimedEffects.Add(new ActiveTimedEffect
            {
                TargetId = target.Id,
                SourceId = sourceId,
                PinnedHealTarget = pinnedHealTarget,
                Kind = kind,
                TotalAmount = totalAmount,
                Duration = duration,
                Elapsed = 0f,
                AppliedAmount = 0,
                ActualHealed = 0,
                TickInterval = tickInterval,
                TickAmount = tickAmount,
                TickAccumulator = 0f,
                HealRegisteredAt = registeredLocal,
                HealDeadline = registeredLocal + duration,
                HealLastClock = registeredLocal
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                , HealDiagnostic = diagnostic,
                // 기존: HealProbeRegisteredLocal = UnityEngine.Time.timeAsDouble
                HealProbeRegisteredLocal = registeredLocal
#endif
            });
            ObserveBloomUpsert(_activeTimedEffects[_activeTimedEffects.Count - 1], target, bloomProvenance);
            ObserveDamageUpsert(_activeTimedEffects[_activeTimedEffects.Count - 1], target, damageVisual, damageOrigin);
            ObserveNativeBurnUpsert(_activeTimedEffects[_activeTimedEffects.Count - 1], target, damageVisual, nativeAttackScope, refreshed: false);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ObserveNativeBurnUpsert(ActiveTimedEffect effect, UnitData target, TimedDamageVisual visual,
            AttackPresentationScope scope, bool refreshed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            effect.NativeBurnScope = visual == TimedDamageVisual.Burn ? scope : default;
            effect.NativeBurnTarget = effect.NativeBurnScope.IsValid ? target : null;
            effect.NativeBurnTick = 0;
            effect.NativeBurnActualDamage = 0;
            if (!effect.NativeBurnScope.IsValid) return;
            ulong generation = ++effect.NativeBurnGeneration;
            TimedDamageEffects.Record(refreshed ? "NativeBurnRefresh" : "NativeBurnApply", effect.DamageState,
                $"scope={scope.AttackerInstanceId.Value}:{scope.SequenceId.Value}:{scope.HitIndex};generation={generation}");
#endif
        }

        public TimedDamageEffectChannel TimedDamageEffects { get; } = new TimedDamageEffectChannel();
        private readonly AttackEffectIdentity _attackEffects = new AttackEffectIdentity();
        private void ObserveDamageUpsert(ActiveTimedEffect effect, UnitData target, TimedDamageVisual visual, AttackEffectPresentation origin)
        {
            if (effect.Kind != TimedEffectKind.Damage) return;
            try
            {
                if (effect.DamageTarget != null && !ReferenceEquals(effect.DamageTarget, target))
                {
                    TimedDamageEffects.Stop(ref effect.DamageState, effect.DamageTarget, "LifetimeReplaced");
                    TimedDamageEffects.CloseAttachment(effect.DamageTarget, "LifetimeReplaced");
                }
                effect.DamageTarget = target;
                effect.DamageState = TimedDamageEffects.Upsert(target, effect.SourceId, visual, effect.Duration, origin);
            }
            catch (System.Exception ex) { TimedDamageEffects.Record("Fault", effect.DamageState, ex.GetType().Name + ": " + ex.Message); }
        }
        private void ObserveDamageStop(ActiveTimedEffect effect, string reason)
        {
            ObserveNativeBurnComplete(effect, reason);
            try { TimedDamageEffects.Stop(ref effect.DamageState, effect.DamageTarget, reason); effect.DamageTarget = null; }
            catch (System.Exception ex) { TimedDamageEffects.Record("Fault", effect.DamageState, ex.GetType().Name + ": " + ex.Message); }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ObserveNativeBurnComplete(ActiveTimedEffect effect, string reason)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            AttackPresentationScope scope = effect.NativeBurnScope;
            if (!scope.IsValid) return;
            effect.NativeBurnScope = default;
            effect.NativeBurnTarget = null;
            TimedDamageEffects.Record("NativeBurnComplete", effect.DamageState,
                $"scope={scope.AttackerInstanceId.Value}:{scope.SequenceId.Value}:{scope.HitIndex};generation={effect.NativeBurnGeneration};ticks={effect.NativeBurnTick};delta={effect.NativeBurnActualDamage};outcome={reason}");
#endif
        }

        private void ObserveBloomUpsert(ActiveTimedEffect effect, UnitData target, bool bloom)
        {
            try
            {
                if (effect.BloomState.Active && (!bloom || !ReferenceEquals(effect.BloomTarget, target)))
                    BloomHealEffects.Stop(ref effect.BloomState, effect.BloomTarget,
                        bloom ? BloomHealStopReason.TargetLifetimeChanged : BloomHealStopReason.NonBloomOverwrite);
                if (!bloom) return;
                if (effect.BloomState.Active) BloomHealEffects.Refresh(ref effect.BloomState, target);
                else { effect.BloomTarget = target; effect.BloomState = BloomHealEffects.Grant(target); }
            }
            catch (System.Exception e) { BloomHealEffectChannel.Fault(e, "HoTUpsert"); }
        }
        private void ObserveBloomStop(ActiveTimedEffect effect, BloomHealStopReason reason)
        {
            try
            {
                BloomHealEffects.Stop(ref effect.BloomState, effect.BloomTarget, reason);
                if (reason == BloomHealStopReason.TargetUnavailable || reason == BloomHealStopReason.TargetDead
                    || reason == BloomHealStopReason.TargetLifetimeChanged)
                    BloomHealEffects.CloseAttachment(effect.BloomTarget, reason.ToString());
                if (!effect.BloomState.Active) effect.BloomTarget = null;
            }
            catch (System.Exception e) { BloomHealEffectChannel.Fault(e, "HoTRemoval"); }
        }

        /// <summary>
        /// 연속 HoT는 등록 이후 scaled 시간으로, DoT는 dt로 이번 틱 적용분을 반영한다.
        /// 완료/무효(대상 사망·풀피(HoT)·만료)된 레코드는 목록에서 제거한다.
        ///
        /// 호출 위치(서버 전용, 이중 틱 금지):
        ///   - 싱글플레이: GameBootstrapper.Update()에서 TickWaves 바로 옆에서 매 프레임 호출.
        ///   - 멀티플레이: NetworkCombatController.TickCombat()에서 서버 경과 시간으로 호출.
        /// </summary>
        /// <param name="dt">이번 서버 틱의 경과 시간(초).</param>
        public void TickTimedEffects(float dt)
        {
            if (_activeTimedEffects.Count == 0) return;

            double healNow = UnityEngine.Time.timeAsDouble; // 모든 HoT에 같은 틱 표본 사용.

            // 역순 순회 — 만료/무효 레코드를 그 자리에서 제거해도 인덱스가 흔들리지 않음.
            for (int i = _activeTimedEffects.Count - 1; i >= 0; i--)
            {
                ActiveTimedEffect effect = _activeTimedEffects[i];

                // 대상 재확인 — 지속 도중 다른 원인으로 사망/제거됐을 수 있음.
                if (!_unitSpawn.Units.TryGetValue(effect.TargetId, out UnitData target)
                    || target == null || !target.IsAlive)
                {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    UnitHealCastDiagnostics.Event("HoTResult", effect.HealDiagnostic,
                        $"Outcome=TargetUnavailable, Elapsed={effect.Elapsed:G9}, Duration={effect.Duration:G9}, ActualHealed={effect.ActualHealed}, FirstAttempt={effect.HealProbeFirstAttempt}, FirstPositive={effect.HealProbeFirstGain}");
#endif
                    _activeTimedEffects.RemoveAt(i);
                    ObserveBloomStop(effect, BloomHealStopReason.TargetUnavailable);
                    ObserveDamageStop(effect, "TargetUnavailable");
                    continue;
                }

                if (effect.PinnedHealTarget != null && !ReferenceEquals(effect.PinnedHealTarget, target))
                {
                    _activeTimedEffects.RemoveAt(i);
                    ObserveBloomStop(effect, BloomHealStopReason.TargetLifetimeChanged);
                    continue;
                }

                // ── DoT "초 단위 discrete 틱" 모드 분기 ──────────────────────────
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (effect.NativeBurnScope.IsValid && !ReferenceEquals(effect.NativeBurnTarget, target))
                    ObserveNativeBurnComplete(effect, "TargetLifetimeChanged");
#endif
                if (effect.BloomState.Active && !ReferenceEquals(effect.BloomTarget, target))
                    ObserveBloomStop(effect, BloomHealStopReason.TargetLifetimeChanged);
                if (effect.DamageState.Active && !ReferenceEquals(effect.DamageTarget, target))
                {
                    var oldVisualTarget = effect.DamageTarget;
                    ObserveDamageStop(effect, "TargetLifetimeChanged");
                    TimedDamageEffects.CloseAttachment(oldVisualTarget, "TargetLifetimeChanged");
                }
                //   TickInterval > 0 이면(ApplyDamageOverTime로 부여된 DoT) 힐의 프레임 diff와 완전히 다른
                //   경로를 탄다: 누적 시간이 틱 간격을 넘길 때마다 그 틱 피해를 "한 번에" 적용하고,
                //   매 틱 OnEntityDamaged가 발행되어 남은 체력이 데미지 텍스트로 뜬다(억제하지 않음 — 요구 7).
                //   힐(HoT)은 TickInterval을 설정하지 않으므로 항상 아래 연속 경로로 가서 회귀가 없다.
                if (effect.TickInterval > 0.0001f)
                {
                    if (TickDiscreteDamageEffect(effect, target, dt))
                    {
                        _activeTimedEffects.RemoveAt(i);
                        ObserveDamageStop(effect, target.IsAlive ? "Expired" : "TargetDead");
                    }
                    continue;
                }

                // ── 연속(프레임 diff) 모드 ────────────────────────────────────
                // 기존 공통 진행식은 사용자 실기 수용 전까지 보존한다:
                // effect.Elapsed = Mathf.Min(effect.Duration, effect.Elapsed + dt);
                bool healClockValid = true;
                if (effect.Kind == TimedEffectKind.Heal && !(effect.Duration <= 0f))
                {
                    // float Elapsed는 누적 반올림 계산용이다. 만료 판단에는 사용하지 않는다.
                    // 비유한 표본/역행은 기존 진행을 보류하며 global dt로 대체하지 않는다.
                    healClockValid = !double.IsNaN(healNow) && !double.IsInfinity(healNow)
                        && !double.IsNaN(effect.HealRegisteredAt) && !double.IsInfinity(effect.HealRegisteredAt)
                        && !double.IsNaN(effect.HealDeadline) && !double.IsInfinity(effect.HealDeadline)
                        && healNow >= effect.HealLastClock;
                    if (healClockValid)
                    {
                        effect.HealLastClock = healNow;
                        effect.Elapsed = healNow >= effect.HealDeadline ? effect.Duration
                            : (float)System.Math.Min((double)effect.Duration,
                                System.Math.Max(0d, healNow - effect.HealRegisteredAt));
                    }
                }
                else
                {
                    // continuous Damage 및 duration<=0의 기존 즉시 처리 정책은 유지한다.
                    effect.Elapsed = Mathf.Min(effect.Duration, effect.Elapsed + dt);
                }
                float ratio = effect.Duration > 0.0001f
                    ? effect.Elapsed / effect.Duration
                    : 1f;

                // "지금까지 적용됐어야 할 누적량"(반올림) − "이미 적용한 량" = 이번 틱 적용분.
                // 지속시간 종료 시 ratio=1 → 누적 목표=TotalAmount → 정확히 총량 도달.
                int cumulativeTarget = Mathf.RoundToInt(effect.TotalAmount * ratio);
                int diff = cumulativeTarget - effect.AppliedAmount;
                if (!healClockValid) diff = 0; // fullHP/대상 종료는 아래 기존 경로가 계속 소유.

                if (diff > 0)
                {
                    if (effect.Kind == TimedEffectKind.Heal)
                    {
                        // Heal → 기존 회복 수렴점 재사용(규칙 30). healer는 살아있으면 attribution용으로 전달.
                        _unitSpawn.Units.TryGetValue(effect.SourceId, out UnitData healer);

                        // [힐 텍스트 정리] 틱 회복은 텍스트를 억제(showText:false)한다 — HP 적용/동기화만 수행.
                        //   또한 이 효과가 "실제로 올린 HP"를 누적한다(회복이 MaxHp에서 상한에 걸리면
                        //   실제 증가분은 diff보다 작을 수 있으므로 Heal 전후 Hp 차이로 정확히 잰다).
                        int hpBefore = target.Hp;
                        // [2026-11-17 단계 B] 출처를 넘긴다 — 시전자가 BloomFairy면 Bloom, 아니면(시전자 없음 · 다른 유닛) HoT.
                        //   받는 회복 배율 진단 Source= 값일 뿐 계산은 같다. 증폭되면 실제로 오른 HP(아래 ActualHealed)도 그만큼 커진다
                        //   — 완료 텍스트가 「실제 회복량」 기준이라 그대로 맞는다.
                        ApplyHealToUnit(healer, target, diff, showText: false,
                            ampSource: healer != null && healer.Type == UnitType.BloomFairy ? HealAmpSource.Bloom : HealAmpSource.HoT);
                        effect.ActualHealed += target.Hp - hpBefore;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                        // 실제 writer 뒤 관찰만 한다. 다른 HoT의 default key는 기록하지 않는다.
                        if (effect.HealDiagnostic.IsValid)
                        {
                            int gained = target.Hp - hpBefore;
                            if (!effect.HealProbeFirstAttempt || (!effect.HealProbeFirstGain && gained > 0))
                                UnitHealCastDiagnostics.Event(gained > 0 ? "HoTFirstPositive" : "HoTFirstAttempt",
                                    effect.HealDiagnostic, System.FormattableString.Invariant(
                                        $"RegisteredLocal={effect.HealProbeRegisteredLocal:G17}, SinceRegisteredLocal={healNow - effect.HealProbeRegisteredLocal:F6}, DeadlineLocal={effect.HealDeadline:G17}, EffectElapsed={effect.Elapsed:F6}, Duration={effect.Duration:F6}, Requested={diff}, BeforeHP={hpBefore}, AfterHP={target.Hp}, Gained={gained}, ActualHealed={effect.ActualHealed}"));
                            effect.HealProbeFirstAttempt = true;
                            effect.HealProbeFirstGain |= gained > 0;
                        }
#endif
                    }
                    else
                    {
                        // Damage(DoT) → 후속 유닛용. 임의 량 피해를 적용한다(파도와 동일하게 즉시 연출).
                        _unitSpawn.Units.TryGetValue(effect.SourceId, out UnitData attacker);
                        ApplyTimedDamageToUnit(attacker, target, diff);
                    }
                    effect.AppliedAmount = cumulativeTarget;
                }

                // 종료 판정 — 만료(총량 적용 완료) / 대상 풀피(HoT는 더 회복할 것 없음) / 대상 사망.
                // 기존: bool expired = effect.Elapsed >= effect.Duration;
                // deadline 직전 double→float 반올림만으로 조기 만료/완료 텍스트가 나가지 않는다.
                bool expired = effect.Kind == TimedEffectKind.Heal && !(effect.Duration <= 0f)
                    ? healClockValid && healNow >= effect.HealDeadline
                    : effect.Elapsed >= effect.Duration;
                bool fullyHealed = effect.Kind == TimedEffectKind.Heal && target.Hp >= target.MaxHp;
                bool targetDead = !target.IsAlive; // DoT가 대상을 죽였을 수 있음

                if (expired || fullyHealed || targetDead)
                {
                    ObserveDamageStop(effect, targetDead ? "TargetDead" : "Expired");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                    UnitHealCastDiagnostics.Event("HoTResult", effect.HealDiagnostic,
                        $"Outcome={(targetDead ? "TargetDead" : fullyHealed ? "FullHP" : "Expired")}, Elapsed={effect.Elapsed:G9}, Duration={effect.Duration:G9}, ActualHealed={effect.ActualHealed}, HP={target.Hp}, FirstAttempt={effect.HealProbeFirstAttempt}, FirstPositive={effect.HealProbeFirstGain}, RegisteredLocal={effect.HealRegisteredAt:G17}, DeadlineLocal={effect.HealDeadline:G17}, SinceRegisteredLocal={healNow - effect.HealRegisteredAt:F6}");
#endif
                    // [힐 텍스트 정리] HoT가 "정상 종료"(만료 또는 완전 회복)되고 실제로 회복시킨 양이 있으면
                    //   그 효과의 총 회복량으로 부유 힐 텍스트를 딱 1회 표시한다.
                    //   ⚠️ 회복 도중 대상이 사망(targetDead)한 경우에는 텍스트를 생략한다(요구사항 3).
                    //   ⚠️ 위쪽 "대상 없음/사망" 조기 제거 경로(TryGetValue 실패)도 텍스트 없이 제거되므로 일관된다.
                    if (effect.Kind == TimedEffectKind.Heal && !targetDead && effect.ActualHealed > 0)
                    {
                        _unitSpawn.Units.TryGetValue(effect.SourceId, out UnitData healer);
                        PublishHealCompletionText(healer, target, effect.ActualHealed);
                    }

                    _activeTimedEffects.RemoveAt(i);
                    ObserveBloomStop(effect, targetDead ? BloomHealStopReason.TargetDead
                        : fullyHealed ? BloomHealStopReason.FullHP : BloomHealStopReason.Expired);
                }
            }
        }

        /// <summary>
        /// DoT(지속 피해)의 "초 단위 discrete 틱"을 1 서버 틱(dt)만큼 진행한다.
        /// 힐(HoT)의 "프레임마다 부드러운 diff"와 달리, 누적 시간이 틱 간격(예: 1초)을 넘을 때마다
        /// 그 틱의 피해를 한 번에 적용한다(그때 OnEntityDamaged가 발행되어 남은 체력 텍스트가 뜬다).
        ///
        /// 총량 정확성(요구 7 — 총량 정확, 초과 없음. MushroomBomber 실제 값 기준 총 60 = 초당 20 × 3초, SpecialAttackConfig.asset·×10 스케일.
        ///  2026-11-23 정정 — 직전 「총 6 정확」은 ×10 스케일 이전 값이었다):
        ///   - 정기 틱: 누적 시간이 틱 간격을 넘긴 만큼 TickAmount(올림값)를 적용하되, 남은 총량(TotalAmount−AppliedAmount)을 넘지 않게 클램프.
        ///   - 마지막 정산: 지속시간이 끝났는데 프레임 타이밍상 마지막 틱이 아직 안 들어갔으면(누적 시간이
        ///     틱 간격에 살짝 못 미쳐 정기 틱이 스킵된 경우) 남은 총량을 마지막 한 틱으로 정산한다.
        ///     → 이렇게 하면 프레임레이트와 무관하게 정확히 3틱(1s/2s/3s 부근)·총 60(MushroomBomber 실제 값)이 보장된다.
        ///       (2026-11-23 정정 — 직전 「총 6」)
        /// </summary>
        /// <param name="effect">진행할 DoT 레코드(참조 타입이라 필드 변경이 그대로 반영됨).</param>
        /// <param name="target">DoT 대상 유닛(호출부에서 생존 확인 완료).</param>
        /// <param name="dt">이번 서버 틱의 경과 시간(초).</param>
        /// <returns>이 효과를 목록에서 제거해야 하면 true(지속 만료 / 총량 소진 / 대상 사망).</returns>
        private bool TickDiscreteDamageEffect(ActiveTimedEffect effect, UnitData target, float dt)
        {
            // 경과/누적 시간 진행. Elapsed는 지속시간 상한, TickAccumulator는 틱 발화 판정용(상한 없음).
            effect.Elapsed = Mathf.Min(effect.Duration, effect.Elapsed + dt);
            effect.TickAccumulator += dt;

            // 1) 누적 시간이 틱 간격을 넘긴 만큼 "정기 틱"을 적용한다.
            //    (느린 프레임에서 dt가 커 여러 틱이 밀렸어도 한 번에 따라잡는다.)
            while (effect.TickAccumulator >= effect.TickInterval
                   && effect.AppliedAmount < effect.TotalAmount)
            {
                effect.TickAccumulator -= effect.TickInterval;
                if (!ApplyOneDamageTick(effect, target))
                    return true; // 이 틱으로 대상 사망 → 제거
            }

            // 2) 지속시간이 끝났으면 남은 총량을 마지막 한 틱으로 정산(위 주석의 "마지막 정산").
            bool expired = effect.Elapsed >= effect.Duration;
            if (expired && effect.AppliedAmount < effect.TotalAmount)
            {
                if (!ApplyOneDamageTick(effect, target))
                    return true; // 이 틱으로 대상 사망 → 제거
            }

            // 3) 종료 판정 — 지속시간 만료 또는 총량 소진.
            return expired || effect.AppliedAmount >= effect.TotalAmount;
        }

        /// <summary>
        /// DoT 정기 틱 1회를 적용한다. 이번 틱 피해 = TickAmount(올림값)이되,
        /// 남은 총량(TotalAmount − AppliedAmount)을 넘지 않도록 클램프한다(총량 초과 방지).
        /// </summary>
        /// <param name="effect">진행 중인 DoT 레코드.</param>
        /// <param name="target">DoT 대상 유닛.</param>
        /// <returns>대상이 여전히 살아있으면 true, 이 틱으로 사망했으면 false.</returns>
        private bool ApplyOneDamageTick(ActiveTimedEffect effect, UnitData target)
        {
            int remaining = effect.TotalAmount - effect.AppliedAmount;
            int tickAmount = Mathf.Min(effect.TickAmount, remaining);
            if (tickAmount <= 0) return true; // 더 넣을 것 없음(대상 생존).

            // 공격자(원인 유닛)는 사망했을 수 있으나, attribution용으로만 쓰이므로 null 허용.
            _unitSpawn.Units.TryGetValue(effect.SourceId, out UnitData attacker);
            ApplyTimedDamageToUnitWithScope(attacker, target, tickAmount, effect);
            effect.AppliedAmount += tickAmount;

            return target.IsAlive;
        }

        /// <summary>
        /// 시간 지속 피해(DoT) 1틱 적용 — 후속 특수 유닛(QuakeSpirit·MushroomBomber)이 재사용할
        /// "임의 량 피해" 경로. 주 타깃 단일 피해(ApplyDamageToVictim)는 attackPower 고정이라
        /// DoT의 틱별 임의 량에는 쓸 수 없으므로, 사망 처리까지 포함한 자체 경로를 둔다.
        ///
        /// 파도 피해와 동일하게 즉시 연출(immediatePresentation=true)로 방출한다(대상별 타이밍 상이).
        /// MushroomBomber 착탄 DoT의 매 틱(ApplyOneDamageTick)이 이 경로로 피해를 넣으며,
        /// OnEntityDamaged 발행으로 매 틱 남은 체력이 데미지 텍스트로 표시된다.
        /// </summary>
        /// <param name="attacker">피해 원인 유닛(없으면 null — attribution만 영향).</param>
        /// <param name="target">피해 대상 유닛.</param>
        /// <param name="amount">이번 틱 피해량(양수).</param>
        private int ApplyTimedDamageToUnit(UnitData attacker, UnitData target, int amount)
            => ApplyTimedDamageToUnitWithScope(attacker, target, amount, null);

        private int ApplyTimedDamageToUnitWithScope(UnitData attacker, UnitData target, int amount, ActiveTimedEffect effect)
        {
            if (target == null || !target.IsAlive || amount <= 0) return 0;

            //   지속 피해는 방어 감쇄가 없으므로(유닛 규칙 44) 감쇄 뒤 값 = 원래 틱 값이다. 대지의 갑주가 걸린 유닛이면
            //   그 틱 값에 0.7배를 곱한다(최소 1 — 예: 틱 2 → 1). DoT 총량 장부(AppliedAmount)는 원래 틱 값으로 센다(종전과 같다).
            int hpBefore = target.Hp;
            IncomingDamage.Apply(_supportEffects, target, amount, amount, IncomingDamageWriter.DoT);
            int actualDamage = Mathf.Max(0, hpBefore - target.Hp);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (effect != null && effect.NativeBurnScope.IsValid)
            {
                AttackPresentationScope scope = effect.NativeBurnScope;
                int tick = ++effect.NativeBurnTick;
                effect.NativeBurnActualDamage += actualDamage;
                TimedDamageEffects.Record("NativeBurnTick", effect.DamageState,
                    $"scope={scope.AttackerInstanceId.Value}:{scope.SequenceId.Value}:{scope.HitIndex};generation={effect.NativeBurnGeneration};tick={tick};delta={actualDamage}");
            }
#endif

            int attackerId = attacker != null ? attacker.Id : -1;
            GameEvents.OnEntityDamaged.OnNext(
                new EntityDamagedEvent(target, target.Hp, isUnit: true,
                    attackerId: attackerId, attackerIsUnit: true,
                    // [2026-11-17 DoT 출처] 옛 인자: immediatePresentation: true));
                    // 피해 1틱의 writer만 출처를 표시한다. 공격자 Id의 부재만으로 출처를 추정하지 않는다.
                    immediatePresentation: true, presentationResultKey: default, isTimedDamage: true));

            // 사망 처리 — ApplyDamageToVictim의 유닛 사망 경로와 동일 순서(이벤트 → 상태 정리 → 제거).
            if (!target.IsAlive)
            {
                GameEvents.OnUnitDied.OnNext(new UnitDiedEvent(target));

                if (!NetworkContext.IsNetworkActive)
                    _combatTargets.Remove(target.Id);

                _unitSpawn.RemoveUnit(target.Id);
            }
            return actualDamage;
        }

        /// <summary>
        /// HoT(지속 회복)가 정상 종료될 때, 부유 힐 텍스트를 딱 1회 표시한다.
        /// 표시 형식은 즉발/파도 힐과 동일하게 "회복 후 현재 HP"(절대값)로 통일한다(GameSystemRules_Units.md 「특수 공격 시스템 규칙」 규칙 37).
        ///
        /// 텍스트 전용 경로(중요):
        ///   여기서는 target.Heal()을 호출하지 않는다 — HP는 이미 매 틱 ApplyHealToUnit으로 올려 두었으므로,
        ///   완료 텍스트가 HP를 다시 올리면 이중 회복이 된다. 따라서 OnEntityHealed만 ShowText=true로 발행해
        ///   현재 HP(target.Hp)를 실은 "텍스트만" 뜨게 한다.
        ///
        /// 멀티플레이 경로 일관성:
        ///   서버에서 이 이벤트를 발행하면 → (호스트 화면) FloatingHpTextSpawner가 직접 현재 HP를 그리고,
        ///   → NetworkHealthSync(서버)가 SyncHealClientRpc로 ShowText를 전파하여
        ///   클라이언트도 완료 텍스트를 1회만 그린다(HP가 이미 동기화돼 차이가 0이어도 텍스트는 표시).
        /// </summary>
        /// <param name="healer">힐을 시전한 힐러 유닛(없으면 null — attribution만 영향).</param>
        /// <param name="target">회복 대상 유닛.</param>
        /// <param name="totalHealed">이 효과가 실제로 회복시킨 총 HP(양수). 표시 여부 판정용 가드로만 쓰며, 텍스트에는 현재 HP를 표시한다.</param>
        private void PublishHealCompletionText(UnitData healer, UnitData target, int totalHealed)
        {
            if (target == null || totalHealed <= 0) return;

            int healerId = healer != null ? healer.Id : -1;
            GameEvents.OnEntityHealed.OnNext(
                new EntityHealedEvent(target, target.Hp, isUnit: true,
                    healerId: healerId, healerIsUnit: true,
                    showText: true));
        }

        /// <summary>
        /// 진행 중인 시간 지속 효과 1개의 서버 상태(데이터 전용).
        /// 대상별·종류별로 1개만 유지되며(갱신 규칙), 매 틱 Elapsed/AppliedAmount가 갱신된다.
        /// </summary>
        private sealed class ActiveTimedEffect
        {
            public UnitData PinnedHealTarget;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            public AttackPresentationScope NativeBurnScope;
            public UnitData NativeBurnTarget;
            public ulong NativeBurnGeneration;
            public int NativeBurnTick;
            public int NativeBurnActualDamage;
#endif
            public UnitData DamageTarget;
            public TimedDamageEffectPresentation DamageState;
            public UnitData BloomTarget;
            public BloomHealEffectPresentation BloomState;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            public UnitHealCastPresentation HealDiagnostic;
            public bool HealProbeFirstAttempt, HealProbeFirstGain;
            public double HealProbeRegisteredLocal;
#endif
            /// <summary> 효과가 붙은 대상 유닛 Id. </summary>
            public int TargetId;
            /// <summary> 효과를 건 원인 유닛 Id(연출 attribution용, 없으면 -1). </summary>
            public int SourceId;
            /// <summary> 효과 종류(Heal=HoT / Damage=DoT). </summary>
            public TimedEffectKind Kind;
            /// <summary> 지속시간 동안 적용할 총량(HP). </summary>
            public int TotalAmount;
            /// <summary> 지속시간(초). </summary>
            public float Duration;
            /// <summary> 부여 후 누적 경과 시간(초, 상한=Duration). </summary>
            public float Elapsed;
            /// <summary>연속 HoT의 production scaled 등록 시각·만료 경계·최근 유효 표본. 재부여 시 함께 리셋.</summary>
            public double HealRegisteredAt, HealDeadline, HealLastClock;
            /// <summary> 지금까지 실제로 적용한 누적량(HP). diff 계산 기준. </summary>
            public int AppliedAmount;
            /// <summary>
            /// 이 효과가 실제로 회복시킨 총 HP(HoT 전용). 매 틱 Heal 전후 Hp 차이를 누적한다.
            /// (MaxHp 상한 등으로 실제 증가분이 diff보다 작을 수 있어 AppliedAmount와 별개로 정확히 잰다.)
            /// 정상 종료 시 이 값이 0보다 크면 완료 텍스트(현재 HP)를 1회 표시할지 판정하는 데 쓴다(표시값은 아님). 갱신(재부여) 시 0으로 리셋.
            /// </summary>
            public int ActualHealed;

            /// <summary>
            /// 틱 간격(초). 0 이하면 "연속(프레임 diff)" 모드(HoT), 양수면 "초 단위 discrete 틱" 모드(DoT).
            /// 이 값 하나로 힐(연속)과 착탄 DoT(discrete)의 틱 경로가 갈린다.
            /// </summary>
            public float TickInterval;

            /// <summary> discrete 틱 모드에서 틱당 적용량(올림값). 연속 모드에서는 사용하지 않음(0). </summary>
            public int TickAmount;

            /// <summary>
            /// discrete 틱 모드에서 "다음 틱까지 누적된 시간(초)". 이 값이 TickInterval을 넘을 때마다
            /// 한 틱 피해를 적용하고 그만큼 뺀다. 연속 모드에서는 사용하지 않음. 갱신(재부여) 시 0으로 리셋.
            /// </summary>
            public float TickAccumulator;
        }

        // ====================================================================
        // TorrentSpirit 파도(이동 전선) 서버 시뮬레이션
        // ====================================================================

        /// <summary>
        /// 파도(이동 전선)를 생성해 시뮬레이션 목록에 등록한다.
        /// SpecialAttackContext의 SpawnWave 델리게이트로 TorrentAttackBehavior가 호출한다.
        ///
        /// 서버 권위: 이 메서드는 데미지 판정과 동일한 수렴점(ExecuteAttack)에서만 호출되므로
        /// 싱글=로컬 서버 / 멀티=서버에서만 파도가 등록된다.
        /// </summary>
        /// <param name="req">파도 모양/방향/파라미터.</param>
        private void SpawnWave(WaveSpawnRequest req)
        {
            if (req.Caster == null)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                _waveDiagnostics.Record("spawn-rejected", new WaveDeliveryKey(WaveEpoch, 0), WaveServerTime, detail: $"reason=caster-null");
#endif
                return;
            }

            // 전선 진행 속도 = 전방 길이 / 이동 시간. travelTime이 0 이하(오설정)면 0 나눗셈을 막고 즉시 완주.
            float travelTime = req.TravelTime > 0.0001f ? req.TravelTime : 0.0001f;
            float speed = req.Length / travelTime;

            // 좌우 판정을 위한 우측 벡터(XZ 평면에서 forward에 수직). forward가 정규화돼 있으므로 크기 1.
            Vector3 right = new Vector3(req.Forward.z, 0f, -req.Forward.x);

            // [Phase 2] TorrentSpirit 아군 힐 = 물 "유효 공격력" × 0.5(규칙 6). 물 공격 연구에 따라 커진다.
            //   유효 공격력 = 기본(200) + 물 공격 보너스. Lv0이면 200×0.5=100(= 기본 파도 힐과 동일, 하위호환).
            //   _upgrade 미주입 시 파도 요청에 실린 기본 힐량(req.Heal)으로 폴백.
            int waveHeal = _upgrade != null
                ? Mathf.RoundToInt(EffectiveAttack(req.Caster) * 0.5f)
                : Mathf.RoundToInt(req.Heal);

            var wave = new ActiveWave
            {
                Key = CanIssueWaveDelivery ? new WaveDeliveryKey(WaveEpoch, ++_nextWaveDeliveryId) : default,
                SpawnTime = WaveServerTime,
                Caster = req.Caster,
                AttackScope = req.AttackScope,
                RequiresAttackScope = req.RequiresAttackScope,
                ActionRevision = req.LaunchActionRevision,
                CommittedAim = req.CommittedAim,
                AttackerTeam = req.Caster.Team,
                CasterId = req.Caster.Id,
                Origin = req.Origin,
                Forward = req.Forward,
                Right = right,
                HalfWidth = req.Width * 0.5f,
                Length = req.Length,
                Speed = speed,
                TravelTime = travelTime,
                Heal = waveHeal,
                FrontDistance = 0f,
                Elapsed = 0f
            };
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            wave.DiagnosticLocalId = ++_waveDiagnosticNextId;
            if (req.DiagnosticLaunchReservation != 0)
                GameLog.Dev.Info("Combat", nameof(UnitCombatUseCase), "[TORRENT-LAUNCH] wave-link",
                    System.FormattableString.Invariant($"reservation={req.DiagnosticLaunchReservation}, attackInstance={wave.AttackScope.AttackerInstanceId.Value}, sequence={wave.AttackScope.SequenceId.Value}, epoch={wave.Key.Epoch:x16}, wave={wave.Key.Id}, localWave={wave.DiagnosticLocalId}, caster={wave.CasterId}, primary={req.DiagnosticPrimaryTargetId}, spawn={wave.SpawnTime:G17}, fx={wave.Forward.x:F6}, fz={wave.Forward.z:F6}"));
            if (_waveDiagnosticsEpoch != WaveEpoch) { _waveDiagnostics.Begin(WaveEpoch, wave.SpawnTime); _waveDiagnosticsEpoch = WaveEpoch; }
            _waveDiagnostics.Record("spawn", wave.Key, wave.SpawnTime, detail:
                $"caster={wave.CasterId};team={wave.AttackerTeam};primary={req.DiagnosticPrimaryTargetId};primaryUnit={req.DiagnosticPrimaryTargetIsUnit};spawn={wave.SpawnTime:F6};x={wave.Origin.x:F3};y={wave.Origin.y:F3};z={wave.Origin.z:F3};fx={wave.Forward.x:F3};fz={wave.Forward.z:F3};width={req.Width:F3};length={wave.Length:F3};duration={wave.TravelTime:F3};healRequested={req.Heal};healEffective={wave.Heal};validKey={wave.Key.IsValid}", localWave: wave.DiagnosticLocalId);
#endif
            _activeWaves.Add(wave);
            if (wave.Key.IsValid)
                WaveSpawned?.Invoke(new WavePresentationSpawn(wave.Key, wave.CasterId, wave.Origin,
                    wave.Forward, req.Width, wave.Length, wave.TravelTime, wave.SpawnTime, wave.AttackScope));
        }

        /// <summary>
        /// 진행 중인 모든 파도의 전선을 dt만큼 전진시키고, 이번 틱에 새로 닿은(아직 안 맞은) 유닛에
        /// 효과를 1회 적용한다. 완주한 파도는 목록에서 제거한다.
        ///
        /// 호출 위치(서버 전용):
        ///   - 싱글플레이: GameBootstrapper.Update()에서 매 프레임 Time.deltaTime으로 호출.
        ///   - 멀티플레이: NetworkCombatController.TickCombat()에서 서버 경과 시간으로 호출.
        ///   (클라이언트는 파도를 시뮬레이션하지 않는다 — 데미지/힐은 서버 권위, HP는 동기화로 수신.)
        ///
        /// 판정(월드 좌표 직사각형 + hit-set):
        ///   유닛의 공격자 기준 상대 벡터를 전방 성분 p / 좌우 성분 lateral로 분해하여,
        ///   0 ≤ p ≤ Length(직사각형 안) AND |lateral| ≤ HalfWidth(폭 안) AND p ≤ FrontDistance(전선이 지남)
        ///   이면 닿은 것으로 본다. 이미 맞은 유닛(hit-set)은 제외해 "각 유닛 1회"를 보장한다(D-5).
        ///   전선이 지난 유닛만 즉시 처리하므로, 파도 도중 진입/이동한 유닛도 다음 틱에 자연히 반영된다.
        /// </summary>
        /// <param name="dt">이번 서버 틱의 경과 시간(초).</param>
        public void TickWaves(float dt)
        {
            if (_activeWaves.Count == 0) return;

            // 역순 순회 — 완주한 파도를 그 자리에서 제거해도 남은 인덱스가 흔들리지 않음.
            for (int w = _activeWaves.Count - 1; w >= 0; w--)
            {
                ActiveWave wave = _activeWaves[w];

                wave.Elapsed = (float)System.Math.Max(0d, WaveServerTime - wave.SpawnTime);
                // 전선 전진(전방 길이를 넘지 않도록 상한).
                wave.FrontDistance = Mathf.Min(wave.Length, wave.Speed * wave.Elapsed);

                // 1) 닿은 유닛 선수집(피해로 사망 시 Dictionary 변경 예외 방지 — 수집/적용 2단계 분리).
                _waveDamageBuffer.Clear();
                _waveHealBuffer.Clear();
                _waveBuildingBuffer.Clear();

                foreach (var unit in _unitSpawn.Units.Values)
                {
                    if (unit == null || !unit.IsAlive)
                    {
                        WaveDiagnostic(wave, 0, "Unit", unit, false, default, 0f, 0f);
                        continue;
                    }
                    if (unit.Id == wave.CasterId)
                    {
                        WaveDiagnostic(wave, 1, "Unit", unit, false, default, 0f, 0f);
                        continue;
                    }
                    if (wave.Hit.Contains(unit.Id))
                    {
                        WaveDiagnostic(wave, 2, "Unit", unit, false, default, 0f, 0f);
                        continue;
                    }

                    // 공격자 기준 상대 위치를 XZ 평면에서 전방/좌우 성분으로 분해.
                    Vector3 unitWorld = Flatten(ResolveWorldPosition(unit));
                    Vector3 rel = unitWorld - wave.Origin;
                    float p = Vector3.Dot(rel, wave.Forward);        // 전방 성분(진행 방향 거리)
                    if (p < 0f)
                    {
                        WaveDiagnostic(wave, 3, "Unit", unit, true, unitWorld, p, 0f);
                        continue;
                    }
                    if (p > wave.Length)
                    {
                        WaveDiagnostic(wave, 4, "Unit", unit, true, unitWorld, p, 0f);
                        continue;
                    }
                    if (p > wave.FrontDistance)
                    {
                        WaveDiagnostic(wave, 5, "Unit", unit, true, unitWorld, p, 0f);
                        continue;
                    }

                    float lateral = Vector3.Dot(rel, wave.Right);    // 좌우 성분
                    if (Mathf.Abs(lateral) > wave.HalfWidth)
                    {
                        WaveDiagnostic(wave, 6, "Unit", unit, true, unitWorld, p, lateral);
                        continue;
                    }

                    // 닿음 확정 → 1회만 적용되도록 hit-set에 기록하고 팀에 따라 버퍼 분류.
                    wave.Hit.Add(unit.Id);
                    WaveDiagnostic(wave, 7, "Unit", unit, true, unitWorld, p, lateral);
                    if (unit.Team == wave.AttackerTeam)
                        _waveHealBuffer.Add(unit);   // 아군 → 힐
                    else
                        _waveDamageBuffer.Add(unit); // 적 → 피해
                }

                // 적 건물도 파도 경로에 들어오면 피해 대상(BUG-002 — special-only 공성 가능).
                // 건물은 정적이라 유닛과 동일한 직사각형/전선 판정을 적용한다. 단 힐 대상은 아니다(적 건물만 피해).
                foreach (var building in _buildingPlacement.Buildings.Values)
                {
                    if (building == null || !building.IsAlive)
                    {
                        WaveDiagnostic(wave, 0, "Building", building, false, default, 0f, 0f);
                        continue;
                    }
                    if (building.Team == wave.AttackerTeam)
                    {
                        WaveDiagnostic(wave, 8, "Building", building, false, default, 0f, 0f);
                        continue;
                    }
                    if (wave.HitBuildings.Contains(building.Id))
                    {
                        WaveDiagnostic(wave, 2, "Building", building, false, default, 0f, 0f);
                        continue;
                    }

                    Vector3 buildingWorld = Flatten(ResolveWorldPosition(building));
                    Vector3 relB = buildingWorld - wave.Origin;
                    float pB = Vector3.Dot(relB, wave.Forward);             // 전방 성분
                    if (pB < 0f)
                    {
                        WaveDiagnostic(wave, 3, "Building", building, true, buildingWorld, pB, 0f);
                        continue;
                    }
                    if (pB > wave.Length)
                    {
                        WaveDiagnostic(wave, 4, "Building", building, true, buildingWorld, pB, 0f);
                        continue;
                    }
                    if (pB > wave.FrontDistance)
                    {
                        WaveDiagnostic(wave, 5, "Building", building, true, buildingWorld, pB, 0f);
                        continue;
                    }

                    float lateralB = Vector3.Dot(relB, wave.Right);         // 좌우 성분
                    if (Mathf.Abs(lateralB) > wave.HalfWidth)
                    {
                        WaveDiagnostic(wave, 6, "Building", building, true, buildingWorld, pB, lateralB);
                        continue;
                    }

                    wave.HitBuildings.Add(building.Id);
                    WaveDiagnostic(wave, 7, "Building", building, true, buildingWorld, pB, lateralB);
                    _waveBuildingBuffer.Add(building);
                }

                // 2) 적용 — 피해는 파도 전용 즉시 연출(immediatePresentation=true)로 방출.
                //    공격자(시전자)가 파도 도중 사망했을 수 있으나, AttackPower/Id는 유효하므로 그대로 사용.
                for (int i = 0; i < _waveDamageBuffer.Count; i++)
                {
                    UnitData victim = _waveDamageBuffer[i];
                    if (victim == null || !victim.IsAlive || !IsCurrentWaveContact(wave, victim, true))
                    {
                        WaveDiagnostic(wave, 9, "Unit", victim, false, default, 0f, 0f);
                        continue;
                    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    int before = victim.Hp;
#endif
                    ApplyDamageToVictim(wave.Caster, victim, true, default, wave);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    WaveDiagnosticApplied(wave, "Unit", victim.Id, before, victim.Hp, "damage");
#endif
                }
                for (int i = 0; i < _waveHealBuffer.Count; i++)
                {
                    UnitData ally = _waveHealBuffer[i];
                    if (ally == null || !ally.IsAlive || !IsCurrentWaveContact(wave, ally, true))
                    {
                        WaveDiagnostic(wave, 9, "Unit", ally, false, default, 0f, 0f);
                        continue;
                    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    int before = ally.Hp;
#endif
                    // [2026-11-17 단계 B] 출처 Wave를 넘긴다(진단 값 — 회복 계산에는 쓰지 않는다).
                    //   [2026-11-25 물결의 가호 Task T-5] 정령 「물결의 가호」가 걸린 아군이면 이 파도 회복에도 받는 회복 배율이 곱해진다
                    //   (종전 괄호 문구 「정령 파도는 초월 효과와 만나지 않는다」는 맞지 않게 됐다). 옛 줄(기록용):
                    // ApplyHealToUnit(wave.Caster, ally, wave.Heal, presentationWave: wave);
                    ApplyHealToUnit(wave.Caster, ally, wave.Heal, presentationWave: wave, ampSource: HealAmpSource.Wave);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    WaveDiagnosticApplied(wave, "Unit", ally.Id, before, ally.Hp, "heal");
#endif
                }
                // 적 건물 피해 — 유닛 피해와 동일하게 즉시 연출(immediatePresentation=true)로 방출.
                for (int i = 0; i < _waveBuildingBuffer.Count; i++)
                {
                    BuildingData bVictim = _waveBuildingBuffer[i];
                    if (bVictim == null || !bVictim.IsAlive || !IsCurrentWaveContact(wave, bVictim, false))
                    {
                        WaveDiagnostic(wave, 9, "Building", bVictim, false, default, 0f, 0f);
                        continue;
                    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    int before = bVictim.Hp;
#endif
                    ApplyDamageToVictim(wave.Caster, bVictim, true, default, wave);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    WaveDiagnosticApplied(wave, "Building", bVictim.Id, before, bVictim.Hp, "damage");
#endif
                }

                // 3) 완주 판정 — 전선이 끝까지 갔고 이동 시간도 지났으면 제거.
                //    (FrontDistance가 Length에 도달하면 p ≤ Length 유닛은 모두 커버됨.)
                if (wave.FrontDistance >= wave.Length && wave.Elapsed >= wave.TravelTime)
                {
                    WaveDiagnosticEnd(wave);
                    _activeWaves.RemoveAt(w);
                }
            }
        }

        private bool IsCurrentWaveContact(ActiveWave wave, IDamageable victim, bool isUnit)
            => !wave.RequiresAttackScope || (wave.AttackScope.IsValid
                && ReferenceEquals(FindTargetById(victim.Id, isUnit), victim));

        // 개발 전용 사건 관측. 동일 제외 이유는 대상별 상태 전이에서만 기록한다.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void WaveDiagnostic(ActiveWave wave, int reason, string kind,
            IDamageable target, bool hasPosition, Vector3 position, float p, float lateral)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _waveDiagnostics.Transition(wave.Key, wave.DiagnosticLocalId, WaveDiagnosticClock, target != null ? target.Id : -1,
                kind == "Unit", reason, _waveDiagnosticReasonNames[reason], target != null && target.IsAlive,
                target != null ? (int)target.Team : -1, target != null ? target.Hp : -1,
                hasPosition, position, p, lateral, wave.FrontDistance, wave.HalfWidth, wave.Length);
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void WaveDiagnosticApplied(ActiveWave wave, string kind, int id,
            int before, int after, string effect)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _waveDiagnostics.Record("apply-return", wave.Key, WaveDiagnosticClock, target: id,
                kind: kind == "Unit" ? "unit" : "building",
                detail: $"attackInstance={wave.AttackScope.AttackerInstanceId.Value};sequence={wave.AttackScope.SequenceId.Value};effect={effect};outerBefore={before};eventAfter={after};delta={after - before};noDelta={before == after};front={wave.FrontDistance:F3}", localWave: wave.DiagnosticLocalId);
#endif
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void WaveDiagnosticEnd(ActiveWave wave)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _waveDiagnostics.Record("server-end", wave.Key, WaveDiagnosticClock,
                detail: $"attackInstance={wave.AttackScope.AttackerInstanceId.Value};sequence={wave.AttackScope.SequenceId.Value};reason=travel-complete;elapsed={wave.Elapsed:F6};front={wave.FrontDistance:F3};length={wave.Length:F3};hitUnits={wave.Hit.Count};hitBuildings={wave.HitBuildings.Count};publishedOrdinals={wave.ContactOrdinal}", localWave: wave.DiagnosticLocalId);
            if (wave.AttackScope.IsValid)
            {
                if (wave.ActionRevision != 0) wave.ActionRevision++;
                int accepted = wave.Hit.Count + wave.HitBuildings.Count;
                int withoutWriterObservation = accepted - wave.NativePositiveContacts - wave.NativeNoChangeContacts;
                _waveDiagnostics.Record("native-wave-retire", wave.Key, WaveDiagnosticClock,
                    detail: $"attackInstance={wave.AttackScope.AttackerInstanceId.Value};sequence={wave.AttackScope.SequenceId.Value};revision={wave.ActionRevision};accepted={accepted};positive={wave.NativePositiveContacts};noPositiveDelta={wave.NativeNoChangeContacts};withoutWriterObservation={withoutWriterObservation};presentationOrdinals={wave.ContactOrdinal}",
                    localWave: wave.DiagnosticLocalId);
            }
            _waveDiagnostics.Retire(wave.Key, WaveDiagnosticClock, localWave: wave.DiagnosticLocalId);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static long _waveDiagnosticNextId;
        private ulong _waveDiagnosticsEpoch;
        private WavePresentationDiagnostics _waveDiagnostics = new WavePresentationDiagnostics("server");
        private static readonly string[] _waveDiagnosticReasonNames =
        {
            "null-or-dead", "caster", "already-hit", "behind", "beyond-length",
            "not-yet-front", "outside-width", "collected", "ally-building",
            "dead-before-apply", "applied", "no-hp-delta"
        };
#endif

        /// <summary>
        /// 벡터의 Y 성분을 0으로 눌러 XZ 평면 벡터로 만든다(높이 무시). 파도 판정 공용.
        /// </summary>
        private static Vector3 Flatten(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        /// <summary>
        /// 진행 중인 파도 1개의 서버 상태(데이터 전용).
        /// 전선 위치(FrontDistance)와 이미 맞은 유닛 집합(Hit)을 들고 매 틱 갱신된다.
        /// </summary>
        private sealed class ActiveWave
        {
            public Combat.Sequencing.AttackPresentationScope AttackScope;
            public bool RequiresAttackScope;
            public ulong ActionRevision;
            public ActionDirectionXZ CommittedAim;
            public WaveDeliveryKey Key;
            public double SpawnTime;
            public int ContactOrdinal;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            public long DiagnosticLocalId;
            public int NativePositiveContacts;
            public int NativeNoChangeContacts;
#endif
            /// <summary> 시전자(피해 공격자/힐 시전자). 사망해도 AttackPower/Id는 유효. </summary>
            public UnitData Caster;
            /// <summary> 시전자 팀(적/아군 구분 기준). </summary>
            public TeamId AttackerTeam;
            /// <summary> 시전자 Id(시전자 자신 제외 판정). </summary>
            public int CasterId;
            /// <summary> 전선 시작 지점(월드 XZ). </summary>
            public Vector3 Origin;
            /// <summary> 진행 방향(정규화된 XZ). </summary>
            public Vector3 Forward;
            /// <summary> 좌우 판정용 우측 벡터(정규화된 XZ, Forward에 수직). </summary>
            public Vector3 Right;
            /// <summary> 폭의 절반(좌우 각각 허용 거리). </summary>
            public float HalfWidth;
            /// <summary> 전방 길이. </summary>
            public float Length;
            /// <summary> 전선 진행 속도(Length / TravelTime). </summary>
            public float Speed;
            /// <summary> 이동 시간(초). </summary>
            public float TravelTime;
            /// <summary> 아군 회복량. </summary>
            public int Heal;
            /// <summary> 현재 전선이 시작 지점에서 나아간 거리. </summary>
            public float FrontDistance;
            /// <summary> 생성 후 누적 경과 시간(초). </summary>
            public float Elapsed;
            /// <summary> 이미 효과를 받은 유닛 Id 집합(중복 방지 — 각 유닛 1회). </summary>
            public readonly HashSet<int> Hit = new HashSet<int>();
            /// <summary>
            /// 이미 피해를 받은 "건물" Id 집합(중복 방지 — 각 건물 1회).
            /// 유닛 Id와 건물 Id는 서로 다른 카운터라 값이 겹칠 수 있으므로 유닛 Hit과 분리한 집합을 쓴다.
            /// </summary>
            public readonly HashSet<int> HitBuildings = new HashSet<int>();
        }
    }
}
