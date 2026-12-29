// ============================================================================
// GameEvents.cs
// 게임 전역 이벤트 허브. UniRx의 Subject를 사용하여 레이어 간 통신을 담당.
//
// 이벤트 허브란?
//   레이어 간에 직접 참조 없이 "이런 일이 일어났다"를 알려주는 중앙 메시지 시스템.
//   발행자(Publisher)는 이벤트를 OnNext()로 보내고,
//   구독자(Subscriber)는 Subscribe()로 받아서 반응.
//
// 흐름 예시 (타일 선택):
//   InputHandler(Presentation) → GridInteractionUseCase(Application)
//     → OnTileSelected.OnNext(coord)  [이벤트 발행]
//     → HexTileView(Presentation)가 Subscribe해서 색상 변경  [이벤트 수신]
//
// Subject<T> vs Event:
//   C# event도 가능하지만 Subject는 구독 해제(Dispose), 필터링, 결합 등
//   리액티브 연산자를 체이닝할 수 있어 유연함.
//   .AddTo(this)로 MonoBehaviour 파괴 시 자동 구독 해제.
//
// 사용 예시:
//   // 발행 (UseCase에서)
//   GameEvents.OnTileSelected.OnNext(coord);
//
//   // 구독 (View에서)
//   GameEvents.OnTileSelected
//       .Subscribe(coord => HighlightTile(coord))
//       .AddTo(this);
//
// Application 레이어 — UniRx 의존.
// ============================================================================

using System;
using UniRx;
using Hexiege.Domain;
using Hexiege.Application.Combat.Sequencing;

namespace Hexiege.Application
{
    /// <summary>Gameplay 예약을 변경하지 않는 원자 공격 표현 값. Provisional에는 Hits/scope가 없다.</summary>
    public struct UnitAttackPhasePresentation
    {
        public ulong Lifetime, EpochId, PresentationRevision, ActionRevision;
        public int UnitId, TargetId;
        public bool TargetIsUnit, Active;
        public double EpochServerTime, Duration, CommitServerTime;
        public AttackPresentationImpactMode Mode;
        public AttackPresentationScope Scope;
        // 발행자가 생성한 배열만 보관하고 wire/View 경계에서는 복사한다.
        public AttackSourceOccurrence[] Hits;
    }

    public struct AttackSourceOccurrence
    {
        public int HitIndex;
        public long Loop;
        public double MarkerOffset, MarkerServerTime, ImpactServerTime;
    }

    /// <summary>
    /// 타일 선택 이벤트 데이터.
    /// </summary>
    public struct TileSelectedEvent
    {
        /// <summary> 선택된 타일의 좌표. </summary>
        public HexCoord Coord;

        /// <summary> 이전에 선택되어 있던 타일 좌표. 없으면 null. </summary>
        public HexCoord? PreviousCoord;

        public TileSelectedEvent(HexCoord coord, HexCoord? previousCoord)
        {
            Coord = coord;
            PreviousCoord = previousCoord;
        }
    }

    /// <summary>
    /// 타일 소유자 변경 이벤트 데이터.
    /// 유닛 이동 시 타일 점령 → 이 이벤트 발행 → HexTileView가 색상 변경.
    /// </summary>
    public struct TileOwnerChangedEvent
    {
        /// <summary> 소유자가 변경된 타일의 좌표. </summary>
        public HexCoord Coord;

        /// <summary> 새로운 소유자 팀. </summary>
        public TeamId NewOwner;

        public TileOwnerChangedEvent(HexCoord coord, TeamId newOwner)
        {
            Coord = coord;
            NewOwner = newOwner;
        }
    }

    /// <summary>
    /// 유닛이 A* 이동 중 새 타일에 진입할 때 발행되는 이벤트 데이터.
    /// 혼잡도(CongestionMap) 누적 등에 사용.
    /// 발행은 서버 전용 — UnitView.MoveAlongPath의 _isAStarMoving 분기에서.
    /// </summary>
    public readonly struct UnitEnteredTileEvent
    {
        /// <summary> 진입한 유닛 Id. </summary>
        public readonly int UnitId;
        /// <summary> 진입한 타일 좌표. </summary>
        public readonly HexCoord Coord;

        public UnitEnteredTileEvent(int unitId, HexCoord coord)
        {
            UnitId = unitId;
            Coord = coord;
        }
    }

    /// <summary>
    /// [스킬 - 빙결] 유닛의 "빙결(이동 정지) 상태 전환"을 알리는 이벤트 데이터.
    /// 서버 전용 이동 코루틴(UnitView)이 빙결 진입/해제 순간에 1회씩 발행한다.
    /// NetworkCombatController(서버)가 구독해 애니메이션 상태를 Frozen/Walk로 레벨 동기화한다
    /// (호스트는 UnitView가 Animator.speed를 직접 제어하므로, 이 이벤트는 순수 클라 동기화가 목적).
    /// </summary>
    public readonly struct UnitFreezeChangedEvent
    {
        /// <summary> 상태가 바뀐 유닛 Id. </summary>
        public readonly int UnitId;
        /// <summary> true=빙결(걷기 정지) 진입, false=빙결 해제(걷기 재개). </summary>
        public readonly bool Frozen;

        public UnitFreezeChangedEvent(int unitId, bool frozen)
        {
            UnitId = unitId;
            Frozen = frozen;
        }
    }

    /// <summary>
    /// 이동 목표는 유지되지만 해당 프레임에 실제 변위가 없어 걷기 모션을 정지해야 함을 알린다.
    /// 빙결과는 원인이 다르며, 서버가 두 상태의 우선순위를 합성해 복제한다.
    /// </summary>
    public readonly struct UnitMovementHeldChangedEvent
    {
        public readonly int UnitId;
        public readonly bool Held;

        public UnitMovementHeldChangedEvent(int unitId, bool held)
        {
            UnitId = unitId;
            Held = held;
        }
    }

    /// <summary>
    /// 유닛 이동 이벤트 데이터.
    /// 유닛이 타일 하나를 이동할 때마다 발행.
    /// </summary>
    public struct UnitMovedEvent
    {
        /// <summary> 이동한 유닛의 Id. </summary>
        public int UnitId;

        /// <summary> 이동 전 좌표. </summary>
        public HexCoord From;

        /// <summary> 이동 후 좌표. </summary>
        public HexCoord To;

        public UnitMovedEvent(int unitId, HexCoord from, HexCoord to)
        {
            UnitId = unitId;
            From = from;
            To = to;
        }
    }

    /// <summary>
    /// 유닛 생성 이벤트 데이터.
    /// UnitSpawnUseCase에서 유닛 생성 시 발행 → UnitFactory가 프리팹 생성.
    /// </summary>
    public struct UnitSpawnedEvent
    {
        /// <summary> 생성된 유닛의 데이터. </summary>
        public UnitData Unit;

        public UnitSpawnedEvent(UnitData unit)
        {
            Unit = unit;
        }
    }

    /// <summary>
    /// 공격 이벤트 데이터. 유닛/건물 모두 포함.
    /// </summary>
    public struct EntityAttackedEvent
    {
        public readonly IDamageable Attacker;
        public readonly IDamageable Target;

        public EntityAttackedEvent(IDamageable attacker, IDamageable target)
        {
            Attacker = attacker;
            Target = target;
        }
    }

    /// <summary>
    /// 피격 이벤트 데이터. 데미지 적용 후 현재 HP 포함.
    /// NetworkHealthSync에서 HP를 모든 클라이언트에 동기화할 때 사용.
    ///
    /// 공격자 정보(AttackerId / AttackerIsUnit)는 피격 표현 큐(HitPresentationQueue)가
    /// "누가 때렸는지"를 알아야 공격자의 로컬 타격 프레임(OnAttackHit) 신호에 맞춰
    /// 피격 연출(HP 텍스트·피격 VFX·타격 반응)을 방출하기 위해 함께 실어 나른다.
    /// (전투 타격 타이밍 동기화 Phase 2 — 축 3)
    /// </summary>
    public readonly struct EntityDamagedEvent
    {
        /// <summary>
        /// 실제 지속 피해 writer가 발행한 독립 DoT 틱인지 표시한다. 공격자 사망으로 Id가 없어져도
        /// 일반 공격 회차와 혼동하지 않도록 HP 동기화 RPC에도 그대로 전달한다.
        /// 기본 false인 일반 피해의 검증과 실제 HP/표현 처리는 바꾸지 않는다.
        /// </summary>
        public readonly bool IsTimedDamage;
        /// <summary> 피격당한 엔티티. </summary>
        public readonly IDamageable Entity;

        /// <summary> 데미지 적용 후 현재 HP. </summary>
        public readonly int CurrentHp;

        /// <summary> 피격 엔티티가 유닛인지 여부. false면 건물. </summary>
        public readonly bool IsUnit;

        /// <summary>
        /// 공격자의 Id. 유닛이면 UnitData.Id, 건물(타워)이면 BuildingData.Id.
        /// 피격 표현 큐가 이 값을 키로 공격자별 FIFO 큐를 관리한다.
        /// </summary>
        public readonly int AttackerId;

        /// <summary>
        /// 공격자가 유닛인지 여부. false면 타워(건물).
        /// 타워 공격은 타격 애니메이션 프레임이 없으므로, 피격 표현 큐가
        /// 보류 없이 즉시 방출하는 분기(안전망 ⓒ)를 타게 하는 판별에 쓰인다.
        /// </summary>
        public readonly bool AttackerIsUnit;

        /// <summary>
        /// "피격 연출을 공격자 타격 프레임(OnLocalAttackHit)에 맞추지 말고 즉시 방출하라"는 신호.
        ///
        /// 왜 필요한가(파도형 AoE 전용 경로 — 규칙 26):
        ///   일반 유닛/휩쓸기 피해는 공격자가 칼을 휘두르는 순간(타격 프레임)에 맞춰 연출을 터뜨린다.
        ///   그러나 TorrentSpirit 파도는 "전선이 각 유닛에 닿는 시점"이 유닛마다 다르고, 그 시점은
        ///   공격자 타격 프레임보다 한참 뒤(파도 이동 시간)일 수 있다. 이 피해를 공격자 큐에 보류하면
        ///   다음 공격 사이클(또는 타임아웃)까지 HP 텍스트가 지연되어 어긋난다.
        ///   → 파도 피해는 이 플래그를 true로 실어, 피격 표현 큐가 보류 없이 즉시 방출하게 한다.
        ///
        /// 기본 생성자(5-인자)는 이 값을 false로 두므로 기존 경로(일반/휩쓸기/타워)는 동작이 완전히 같다.
        /// 멀티플레이에서 클라이언트가 같은 즉시 방출을 하도록 NetworkHealthSync가 이 값을 RPC로 전파한다.
        /// </summary>
        public readonly bool ImmediatePresentation;

        /// <summary>
        /// C3 read-only 표현 비교가 이 피해를 서버 권위 결과와 정확히 연결할 때만 사용하는 키다.
        /// 유효하지 않으면 기존 특수/타워/싱글 경로이며 피해와 표현 동작은 그대로 유지된다.
        /// </summary>
        public readonly AttackResultKey PresentationResultKey;
        /// <summary>writer가 소유하는 독립 파도 표현 키. 유효할 때만 Legacy 텍스트를 억제한다.</summary>
        public readonly WaveDeliveryKey WavePresentationKey;

        /// <summary>
        /// [2026-10-20 서버 권위 투사체] 이 피해가 "서버 투사체 착탄"으로 생겼으면 그 투사체 번호표다.
        /// 유효하면 피격 표현 큐가 공격자별 FIFO(로컬 타격 신호 대기)를 쓰지 않고, 투사체 화면 소비자가
        /// 화면상 착탄 순간에 숫자·피격 반응을 1회 방출하게 한다(Q7). 유효하지 않으면 기존 경로 그대로다.
        /// </summary>
        public readonly ProjectileDeliveryKey ProjectilePresentationKey;

        public EntityDamagedEvent(IDamageable entity, int currentHp, bool isUnit,
            int attackerId, bool attackerIsUnit)
            : this(entity, currentHp, isUnit, attackerId, attackerIsUnit, immediatePresentation: false)
        {
        }

        public EntityDamagedEvent(IDamageable entity, int currentHp, bool isUnit,
            int attackerId, bool attackerIsUnit, bool immediatePresentation)
            : this(entity, currentHp, isUnit, attackerId, attackerIsUnit,
                immediatePresentation, default)
        {
        }

        public EntityDamagedEvent(IDamageable entity, int currentHp, bool isUnit,
            int attackerId, bool attackerIsUnit, bool immediatePresentation,
            AttackResultKey presentationResultKey, WaveDeliveryKey wavePresentationKey = default,
            ProjectileDeliveryKey projectilePresentationKey = default, bool isTimedDamage = false)
        {
            IsTimedDamage = isTimedDamage;
            Entity = entity;
            CurrentHp = currentHp;
            IsUnit = isUnit;
            AttackerId = attackerId;
            AttackerIsUnit = attackerIsUnit;
            ImmediatePresentation = immediatePresentation;
            PresentationResultKey = presentationResultKey;
            WavePresentationKey = wavePresentationKey;
            ProjectilePresentationKey = projectilePresentationKey;
        }
    }

    /// <summary>
    /// 로컬 Attack Animation Event가 가리키는 정확한 서버 공격 회차다.
    ///
    /// 예전에는 공격자 Id만 전달했기 때문에, 결과보다 marker가 먼저 온 경우 그 신호를
    /// 버렸다가 다음 공격 회차의 결과를 잘못 꺼내는 FIFO 문제가 생겼다. 멀티플레이에서는
    /// 이 DTO의 <see cref="PresentationScope"/>가 결과와 표현을 결합하는 유일한 키다.
    /// 싱글플레이는 서버 회차가 없으므로 scope가 비어 있어도 기존 공격자별 표현 경로를 쓴다.
    /// </summary>
    public readonly struct LocalAttackHitPresentationEvent
    {
        public readonly int AttackerId;
        public readonly AttackPresentationScope PresentationScope;
        public readonly AttackPresentationReplicatedSnapshot ReplicatedSnapshot;

        public bool HasPresentationScope => PresentationScope.IsValid;

        public LocalAttackHitPresentationEvent(
            int attackerId,
            AttackPresentationScope presentationScope = default,
            AttackPresentationReplicatedSnapshot replicatedSnapshot = default)
        {
            AttackerId = attackerId;
            PresentationScope = presentationScope;
            ReplicatedSnapshot = replicatedSnapshot;
        }
    }

    /// <summary>
    /// UnitView가 타겟 변경·사망·Stop으로 닫은 정확한 로컬 공격 회차다.
    /// HitPresentationQueue는 이 값을 받아 결과가 없는 signal-only 상태까지 폐기한다.
    /// </summary>
    public readonly struct LocalAttackPresentationScopeRetiredEvent
    {
        public readonly int AttackerId;
        public readonly AttackPresentationScope PresentationScope;

        public LocalAttackPresentationScopeRetiredEvent(
            int attackerId,
            AttackPresentationScope presentationScope)
        {
            AttackerId = attackerId;
            PresentationScope = presentationScope;
        }
    }

    /// <summary>
    /// 회복(힐) 이벤트 데이터. 회복 적용 후 현재 HP 포함.
    ///
    /// 피격(EntityDamagedEvent)과 별도 채널로 둔 이유(규칙 — 연출/색상 분리):
    ///   힐은 피격과 색상·연출이 달라야 하며(치유 색상), 피격 표현 큐의 "공격자 타격 프레임 동기화"
    ///   대상도 아니다(힐은 파도가 아군에 닿는 서버 시각에 즉시 표시). 부호 섞기(음수 데미지)로
    ///   구현하면 구독 측 분기가 복잡해지므로 전용 이벤트로 분리한다.
    ///
    /// 멀티플레이 동기화: 서버가 힐로 HP를 올린 뒤 NetworkHealthSync가 절대 HP를 클라이언트에 전파하고,
    ///   클라이언트가 이 이벤트를 재발행하여 각 화면에서 치유 텍스트가 뜨게 한다.
    ///
    /// ── 부유 힐 텍스트 표시 제어(2026-07-19 — BloomFairy HoT 정리) ──
    ///   힐은 "HP 적용/동기화"와 "부유 힐 텍스트 표시" 두 가지를 겸해 왔다. HoT(지속 회복)는 3초 동안
    ///   여러 틱으로 나눠 회복하는데, 매 틱 텍스트가 떠서 화면이 지저분해졌다. 그래서 ShowText 플래그를 두어
    ///   "HP 동기화는 매 틱 유지 / 부유 텍스트는 완료 시 1회"로 분리한다.
    ///     - ShowText : false면 FloatingHpTextSpawner가 텍스트를 그리지 않는다(HP 동기화는 그대로).
    ///                  HoT 틱은 false, 즉발/파도/HoT 완료 이벤트는 true.
    ///   ※ 표시 형식은 즉발/파도/HoT 완료 모두 동일하게 "회복 후 현재 HP"(CurrentHp)로 통일한다(GameSystemRules_Units.md 「특수 공격 시스템 규칙」 규칙 37).
    /// </summary>
    public readonly struct EntityHealedEvent
    {
        /// <summary>서버 writer가 확정한 파도 전용 표현 소유권이다.</summary>
        public readonly WaveDeliveryKey WavePresentationKey;
        /// <summary> 회복된 엔티티(유닛 또는 건물). 건물은 MistShrine 물안개 힐에서 사용한다. </summary>
        public readonly IDamageable Entity;

        /// <summary> 회복 적용 후 현재 HP. </summary>
        public readonly int CurrentHp;

        /// <summary> 회복된 엔티티가 유닛인지 여부. false면 건물(MistShrine 물안개 힐이 사용). </summary>
        public readonly bool IsUnit;

        /// <summary> 회복을 시전한 힐러의 Id. 없으면 -1. </summary>
        public readonly int HealerId;

        /// <summary> 힐러가 유닛인지 여부. </summary>
        public readonly bool HealerIsUnit;

        /// <summary>
        /// 부유 힐 텍스트를 표시할지 여부.
        /// false면 FloatingHpTextSpawner가 텍스트를 건너뛴다(HP 적용/동기화는 별개로 그대로 진행).
        /// HoT(지속 회복)의 매 틱 이벤트는 false로 실려 틱마다 텍스트가 뜨는 것을 막는다.
        /// 기본값(하위호환)은 true — 기존 즉발/파도 힐은 종전과 동일하게 텍스트가 뜬다.
        /// </summary>
        public readonly bool ShowText;

        /// <summary>
        /// 하위호환 생성자(5-인자). 기존 호출부는 이 시그니처를 그대로 쓰며,
        /// ShowText=true(텍스트 표시)로 동작이 종전과 완전히 같다.
        /// </summary>
        public EntityHealedEvent(IDamageable entity, int currentHp, bool isUnit,
            int healerId, bool healerIsUnit)
            : this(entity, currentHp, isUnit, healerId, healerIsUnit,
                   showText: true)
        {
        }

        /// <summary>
        /// 전체 생성자(6-인자). 텍스트 표시 여부(showText)를 명시한다.
        /// - HoT 틱:    showText=false → 텍스트 없음, HP만 동기화.
        /// - HoT 완료:  showText=true  → "회복 후 현재 HP" 텍스트 1회.
        /// - 즉발/파도: showText=true  → "회복 후 현재 HP" 텍스트(기존과 동일).
        /// 표시 문자열은 모두 CurrentHp로 통일한다(GameSystemRules_Units.md 「특수 공격 시스템 규칙」 규칙 37 — 형식 통일).
        /// </summary>
        public EntityHealedEvent(IDamageable entity, int currentHp, bool isUnit,
            int healerId, bool healerIsUnit, bool showText, WaveDeliveryKey wavePresentationKey = default)
        {
            Entity = entity;
            CurrentHp = currentHp;
            IsUnit = isUnit;
            HealerId = healerId;
            HealerIsUnit = healerIsUnit;
            ShowText = showText;
            WavePresentationKey = wavePresentationKey;
        }
    }

    /// <summary>
    /// 유닛 사망 이벤트 데이터.
    /// 발행: UnitCombatUseCase(싱글), NetworkCombatController(클라이언트 동기화)
    /// 구독: UnitView(GameObject 파괴), ProductionTicker(siege 목록 정리),
    ///       NetworkCombatController(서버 → EntityDiedClientRpc 전파)
    ///
    /// 유닛 전용 강타입 사망 DTO.
    /// 구독 측에서 매번 is 캐스트로 타입을 확인하지 않아도 되도록,
    /// 유닛 전용 핸들러와 건물 전용 핸들러를 명확히 구분하기 위한 목적이다.
    /// </summary>
    public readonly struct UnitDiedEvent
    {
        /// <summary> 사망한 유닛 데이터. </summary>
        public readonly UnitData Unit;

        public UnitDiedEvent(UnitData unit)
        {
            Unit = unit;
        }
    }

    /// <summary>
    /// 건물 사망 이벤트 데이터.
    /// 발행: UnitCombatUseCase(전투 파괴), BuildingPlacementUseCase.DemolishBuilding(철거),
    ///       NetworkCombatController(클라이언트 동기화)
    /// 구독: BuildingFactory(GameObject 파괴), GameEndUseCase(Castle 파괴 → 게임 종료),
    ///       ProductionTicker(생산건물 해제 + walkable 변경 후처리),
    ///       HexGridRenderer(MiningPost 파괴 시 금광 재표시)
    ///
    /// 건물 전용 강타입 사망 DTO.
    /// UnitDiedEvent와 한 쌍으로 사용되며 구독자는 타입 캐스트 없이 BuildingData에 바로 접근할 수 있다.
    /// </summary>
    public readonly struct BuildingDiedEvent
    {
        /// <summary> 사망한 건물 데이터. </summary>
        public readonly BuildingData Building;

        public BuildingDiedEvent(BuildingData building)
        {
            Building = building;
        }
    }

    /// <summary>
    /// 건물 제거가 끝나 타일과 건물 조회가 모두 최신 상태가 되었음을 알린다.
    /// 사망 직전의 등록 정보를 사용하는 BuildingDiedEvent와 구분하여,
    /// 경로 캐시와 이동 경로는 실제 제거가 완료된 뒤 갱신한다.
    /// </summary>
    public readonly struct BuildingRemovedEvent
    {
        /// <summary> 도메인 목록과 위치 역인덱스에서 제거된 건물 데이터. </summary>
        public readonly BuildingData Building;

        public BuildingRemovedEvent(BuildingData building)
        {
            Building = building;
        }
    }

    /// <summary>
    /// 연구 착수가 서버에서 확정되어 "소유 클라"에게만 진행 표시를 시작하라고 알리는 이벤트.
    /// 멀티플레이 순수 클라이언트(Red)는 진행 상태를 UseCase에 두지 않으므로(서버 권위 틱),
    /// 이 이벤트의 Total로 UI가 로컬 카운트다운을 그린다. 완료는 OnUpgradeChanged(레벨 반영)로 확정.
    /// </summary>
    public readonly struct ResearchStartedLocalEvent
    {
        /// <summary> 착수한 강화 그룹(Regen은 그룹 무시). </summary>
        public readonly UpgradeGroup Group;
        /// <summary> 착수한 강화 스탯. </summary>
        public readonly UnitUpgradeStat Stat;
        /// <summary> 전체 연구 시간(초). UI 진행 바 카운트다운 기준. </summary>
        public readonly float Total;
        /// <summary>
        /// 착수한 연구소 건물 Id.
        /// 멀티플레이 순수 클라이언트는 UseCase에 진행 상태(_active)가 없어 "이 연구소가 연구 중인가"를
        /// 직접 조회할 수 없다. 연구 패널의 매트릭스/진행 레이어 전환을 연구소 단위로 하기 위해
        /// 서버가 착수를 확정할 때 이 Id를 함께 내려보내, 클라가 로컬 진행을 연구소에 귀속시킨다.
        /// </summary>
        public readonly int BuildingId;

        public ResearchStartedLocalEvent(UpgradeGroup group, UnitUpgradeStat stat, float total, int buildingId)
        {
            Group = group;
            Stat = stat;
            Total = total;
            BuildingId = buildingId;
        }
    }

    /// <summary>
    /// 건물 배치 이벤트 데이터.
    /// BuildingPlacementUseCase에서 건물 배치 시 발행 → BuildingFactory가 프리팹 생성.
    /// </summary>
    public struct BuildingPlacedEvent
    {
        /// <summary> 배치된 건물의 데이터. </summary>
        public BuildingData Building;

        public BuildingPlacedEvent(BuildingData building)
        {
            Building = building;
        }
    }

    /// <summary>
    /// 건물 업그레이드 이벤트 데이터.
    /// BuildingPlacementUseCase.UpgradeBuilding 성공 시 발행 →
    /// BuildingFactory가 새 프리팹을 먼저 만들고 기존 GO를 제거 (빈 타일 방지).
    /// </summary>
    public struct BuildingUpgradedEvent
    {
        /// <summary>
        /// 업그레이드 이전 건물의 Id.
        /// BuildingFactory는 이 Id로 기존 GO를 찾아 제거한다.
        /// </summary>
        public int OldBuildingId;

        /// <summary>
        /// 업그레이드로 새로 생성된 BuildingData.
        /// Id는 보통 기존 Id가 그대로 유지되지만, 네트워크 동기화 시 새 Id가 할당될 수 있다.
        /// BuildingFactory는 NewBuilding.Id로 새 GO를 등록한다.
        /// </summary>
        public BuildingData NewBuilding;

        public BuildingUpgradedEvent(int oldBuildingId, BuildingData newBuilding)
        {
            OldBuildingId = oldBuildingId;
            NewBuilding = newBuilding;
        }
    }

    // ====================================================================
    // 생산 시스템 이벤트 데이터
    // ====================================================================

    /// <summary>
    /// 자원(골드) 변경 이벤트.
    /// ResourceUseCase에서 골드 변동 시 발행 → UI 갱신.
    /// </summary>
    public struct ResourceChangedEvent
    {
        public readonly TeamId Team;
        public readonly int Gold;

        public ResourceChangedEvent(TeamId team, int gold)
        {
            Team = team;
            Gold = gold;
        }
    }

    /// <summary>
    /// 생산 시작 이벤트.
    /// UnitProductionUseCase에서 새 유닛 생산 시작 시 발행.
    /// </summary>
    public struct ProductionStartedEvent
    {
        public readonly int BarracksId;
        public readonly UnitType Type;

        public ProductionStartedEvent(int barracksId, UnitType type)
        {
            BarracksId = barracksId;
            Type = type;
        }
    }

    /// <summary>
    /// 유닛 생산 완료 이벤트.
    /// 생산된 유닛 + 랠리포인트 정보. ProductionTicker가 자동 이동 처리.
    /// </summary>
    public struct UnitProducedEvent
    {
        public readonly UnitData Unit;
        public readonly HexCoord? RallyPoint;

        /// <summary>
        /// 이 유닛을 생산한 배럭(생산 건물)의 Id.
        /// AI 시스템(AIOpponentController)이 이 값으로 _lineProduction을 조회하여
        /// 같은 배럭에 다음 유닛을 EnqueueUnit 재호출하는 "콜백 기반 연속 생산"에 사용한다.
        /// (GameSystemRules_AI.md 규칙 12)
        /// 기존 구독자(ProductionTicker)는 이 필드를 사용하지 않으므로 하위 호환성에 영향 없음.
        /// </summary>
        public readonly int BarracksId;

        public UnitProducedEvent(UnitData unit, HexCoord? rallyPoint, int barracksId)
        {
            Unit = unit;
            RallyPoint = rallyPoint;
            BarracksId = barracksId;
        }
    }

    /// <summary>
    /// 생산 큐 변경 이벤트.
    /// 큐 추가/제거, 생산 완료 등에서 발행 → ProductionPanelUI 갱신.
    /// </summary>
    public struct ProductionQueueChangedEvent
    {
        public readonly int BarracksId;

        public ProductionQueueChangedEvent(int barracksId)
        {
            BarracksId = barracksId;
        }
    }

    // ====================================================================
    // 게임 종료 이벤트 데이터
    // ====================================================================

    /// <summary>
    /// 게임 종료 이벤트. Castle 파괴 시 발행.
    /// </summary>
    public readonly struct GameEndEvent
    {
        /// <summary> 승리한 팀. </summary>
        public readonly TeamId Winner;

        public GameEndEvent(TeamId winner)
        {
            Winner = winner;
        }
    }

    /// <summary>
    /// 랠리포인트 변경 이벤트.
    /// UnitProductionUseCase에서 랠리포인트 설정/해제 시 발행.
    /// </summary>
    public readonly struct RallyPointChangedEvent
    {
        public readonly int BarracksId;
        /// <summary> 설정된 좌표. null이면 해제. </summary>
        public readonly HexCoord? Coord;
        /// <summary> 랠리포인트를 설정한 배럭의 소속 팀. 화면 표시 필터링에 사용. </summary>
        public readonly TeamId Team;

        public RallyPointChangedEvent(int barracksId, HexCoord? coord, TeamId team)
        {
            BarracksId = barracksId;
            Coord = coord;
            Team = team;
        }
    }

    /// <summary>
    /// 전투 시작 이벤트 데이터 (싱글플레이 전용).
    /// UnitCombatUseCase.TryAttack()에서 유닛이 전투 상태에 진입할 때 발행.
    /// UnitView가 구독하여 StartCombatAnimation() 호출.
    /// </summary>
    public struct CombatStartedEvent
    {
        /// <summary> 공격하는 유닛의 Id. </summary>
        public readonly int UnitId;
        /// <summary> 타겟 엔티티의 Id. </summary>
        public readonly int TargetId;
        /// <summary> true=유닛, false=건물. </summary>
        public readonly bool TargetIsUnit;

        public CombatStartedEvent(int unitId, int targetId, bool targetIsUnit)
        {
            UnitId = unitId;
            TargetId = targetId;
            TargetIsUnit = targetIsUnit;
        }
    }

    /// <summary>
    /// 멀티플레이 서버의 이동 루프가 공격 진입을 요청할 때 전달하는 불변 데이터.
    ///
    /// 이동 루프는 "다음 이동 후보 위치"에서 이미 공격할 대상을 확정한다. 이 값을
    /// 유닛 Id만 있는 이벤트로 보내면 수신 측이 이동 확정 전의 현재 위치에서 대상을
    /// 다시 찾아야 하므로, 특히 사거리가 짧은 근거리 유닛이 공격 직전에 멈출 수 있다.
    /// 따라서 공격자와 그 순간 확정한 대상을 하나의 값으로 묶어 끝까지 그대로 전달한다.
    /// </summary>
    public readonly struct UnitEnteredCombatEvent
    {
        /// <summary>공격 진입을 요청한 유닛의 Id.</summary>
        public readonly int UnitId;
        /// <summary>이동 후보 위치에서 확정한 타겟 엔티티의 Id.</summary>
        public readonly int TargetId;
        /// <summary>true면 유닛, false면 건물 타겟.</summary>
        public readonly bool TargetIsUnit;

        public UnitEnteredCombatEvent(int unitId, int targetId, bool targetIsUnit)
        {
            UnitId = unitId;
            TargetId = targetId;
            TargetIsUnit = targetIsUnit;
        }
    }

    /// <summary>
    /// 전투 타겟 변경 이벤트 데이터 (싱글플레이 전용).
    /// UnitCombatUseCase.TryAttack()에서 전투 중 타겟이 바뀔 때 발행.
    /// UnitView가 구독하여 ChangeTarget() 호출 — 회전만 업데이트.
    /// </summary>
    public struct CombatTargetChangedEvent
    {
        /// <summary> 공격하는 유닛의 Id. </summary>
        public readonly int UnitId;
        /// <summary> 새 타겟 엔티티의 Id. </summary>
        public readonly int NewTargetId;
        /// <summary> true=유닛, false=건물. </summary>
        public readonly bool NewTargetIsUnit;

        public CombatTargetChangedEvent(int unitId, int newTargetId, bool newTargetIsUnit)
        {
            UnitId = unitId;
            NewTargetId = newTargetId;
            NewTargetIsUnit = newTargetIsUnit;
        }
    }

    // ====================================================================
    // 멀티플레이 동기화 전용 전투/이동 이벤트 (NetworkCombatController → UnitView)
    // ====================================================================
    //
    // 왜 별도 이벤트인가?
    //   싱글플레이용 OnCombatStarted/등은 UnitView가 `if (!NetworkContext.IsNetworkActive)` 가드로 구독.
    //   멀티플레이에서 같은 이벤트를 재사용하면 가드 분리/이중 구독 관리가 복잡해지므로,
    //   별도 채널(OnNetworkCombatStarted 등)로 발행하고 UnitView가 별도 구독한다.
    //   NetworkCombatController는 UnitView를 직접 GetComponent로 꺼내지 않게 된다.

    /// <summary>
    /// 멀티플레이 전용 전투 시작 이벤트 데이터.
    /// 서버 NetworkCombatController가 StartCombatClientRpc 흐름에서 발행.
    /// UnitView는 OnNetworkCombatStarted 구독으로 StartCombatAnimation() 호출.
    /// </summary>
    public readonly struct NetworkCombatStartedEvent
    {
        /// <summary> 공격하는 유닛의 Id. </summary>
        public readonly int UnitId;
        /// <summary> 타겟 엔티티의 Id. </summary>
        public readonly int TargetId;
        /// <summary> true=유닛, false=건물. </summary>
        public readonly bool TargetIsUnit;
        /// <summary>
        /// 명시적으로 Attack 클립을 처음부터 다시 재생해야 하는지 여부.
        /// 멀티플레이의 정상 후속 공격 회차는 scope만 갱신하고 클립은 이어가므로 false다.
        /// </summary>
        public readonly bool RestartAttackCycle;
        /// <summary>같은 유닛 네트워크 수명 안에서 단조 증가하는 표현 회차 revision.</summary>
        public readonly ulong PresentationRevision;
        /// <summary>
        /// 로컬 Impact/VFX/SFX marker의 상호 배타적 허가 모드.
        /// provisional은 Suppressed, C3 지원 타입은 Scoped, 아직 이관되지 않은 타입은
        /// 기존 표현만 보존하는 LegacyFallback을 전달한다.
        /// </summary>
        public readonly AttackPresentationImpactMode ImpactMode;
        public bool ImpactEnabled => ImpactMode == AttackPresentationImpactMode.Scoped;
        /// <summary>
        /// Scoped 모드와 같은 RPC payload에서 전달된 정확한 서버 권위 공격 회차다.
        /// 별도 NetworkVariable의 도착 순서에 의존하지 않는다.
        /// </summary>
        public readonly AttackPresentationScope PresentationScope;

        public NetworkCombatStartedEvent(
            int unitId,
            int targetId,
            bool targetIsUnit,
            bool restartAttackCycle,
            ulong presentationRevision,
            AttackPresentationImpactMode impactMode,
            AttackPresentationScope presentationScope = default)
        {
            UnitId = unitId;
            TargetId = targetId;
            TargetIsUnit = targetIsUnit;
            RestartAttackCycle = restartAttackCycle;
            PresentationRevision = presentationRevision;
            ImpactMode = impactMode;
            PresentationScope = presentationScope;
        }
    }

    /// <summary>
    /// 멀티플레이 전용 타겟 변경 이벤트 데이터.
    /// 서버 NetworkCombatController가 ChangeTargetClientRpc 흐름에서 발행.
    /// UnitView는 OnNetworkCombatTargetChanged 구독으로 ChangeTarget() 호출 — 회전만 업데이트.
    /// </summary>
    public readonly struct NetworkCombatTargetChangedEvent
    {
        /// <summary> 공격하는 유닛의 Id. </summary>
        public readonly int UnitId;
        /// <summary> 새 타겟 엔티티의 Id. </summary>
        public readonly int TargetId;
        /// <summary> true=유닛, false=건물. </summary>
        public readonly bool TargetIsUnit;

        public NetworkCombatTargetChangedEvent(int unitId, int targetId, bool targetIsUnit)
        {
            UnitId = unitId;
            TargetId = targetId;
            TargetIsUnit = targetIsUnit;
        }
    }

    /// <summary>
    /// 멀티플레이 전용 전투 종료 이벤트 데이터.
    /// 서버 NetworkCombatController가 StopCombatClientRpc 흐름에서 발행.
    /// UnitView는 OnNetworkCombatStopped 구독으로 StopCombatAnimation() 호출.
    /// </summary>
    public readonly struct NetworkCombatStoppedEvent
    {
        /// <summary> 전투를 종료하는 유닛의 Id. </summary>
        public readonly int UnitId;

        public NetworkCombatStoppedEvent(int unitId)
        {
            UnitId = unitId;
        }
    }

    // ====================================================================
    // 멀티플레이 재경기 관련 이벤트
    // ====================================================================

    /// <summary>
    /// 멀티플레이 서버에서 게임 종료 시 재경기 버튼 설정을 알리는 이벤트.
    /// NetworkGameEndController.AnnounceWinnerClientRpc 흐름에서 발행.
    /// GameEndUI는 OnNetworkRematchAvailable 구독으로 SetupRematchButton 호출.
    /// </summary>
    public readonly struct NetworkRematchAvailableEvent
    {
        /// <summary> 랜덤 매칭 여부. true이면 GameEndUI에서 재경기 버튼을 숨길 수 있음. </summary>
        public readonly bool IsRandomMatch;

        public NetworkRematchAvailableEvent(bool isRandomMatch)
        {
            IsRandomMatch = isRandomMatch;
        }
    }

    /// <summary>
    /// 멀티플레이 상대 클라이언트에서 재경기 요청 팝업을 표시하라는 신호.
    /// NetworkGameEndController.NotifyRematchRequestedClientRpc 흐름에서 발행.
    /// RematchRequestPopup이 OnNetworkRematchRequested 구독으로 ShowRequest 호출.
    ///
    /// 응답(수락/거절)은 OnLocalRematchAccepted / OnLocalRematchDeclined로 발행.
    /// </summary>
    public readonly struct NetworkRematchRequestedEvent
    {
        // 현재 추가 데이터 필요 없음 — 단순 신호 역할.
        // 추후 요청자 표시 등이 필요하면 ClientId/PlayerName 등을 추가.
    }

    /// <summary>
    /// 재경기가 성립하지 못한 <b>사유</b>. 결과 화면의 <b>문구를 가르는 데만</b> 쓴다.
    ///
    /// <para>
    /// 🔴 <b>왜 사유를 세 가지로만 두는가</b> —
    /// <c>GameSystemRules_RandomMap.md</c> 규칙 18 이 *"가르는 것은 화면 문구 하나뿐이다"* 라고 정하고,
    /// 그 기준은 <b>「연결 끊김인가 아닌가」 단 하나</b>다. 실패 사유 자체는 전송 계층에
    /// 열 가지 넘게 있지만(미지원 버전 · 용량 초과 · 해시 불일치 · 역직렬화 실패 · 공정성 검증 실패 ·
    /// 응답 없음 …) <b>화면이 달라지는 경계는 하나뿐</b>이므로, 그 열 가지를 여기 그대로 복사하지 않는다.
    /// 복사해 두면 두 곳이 언젠가 어긋나고, 화면은 그 차이를 쓰지도 않는다.
    /// </para>
    ///
    /// <para>
    /// 🔴 <b>왜 전송 계층의 enum(<c>MapTransferErrorCode</c>)을 그대로 쓰지 않는가</b> —
    /// 그 타입은 <b>Infrastructure 레이어</b>에 있고, 이 파일(<c>GameEvents</c>)은
    /// <b>Application 레이어</b>다. Application 이 Infrastructure 의 구체 타입을 노출하면
    /// 의존 방향이 역행한다(<c>.claude/MEMORY.md</c> 「아키텍처 핵심 제약」).
    /// 그래서 <b>경계(Infrastructure)에서 이 값으로 바꿔</b> 실어 보낸다 —
    /// Netcode 타입을 이 채널에 담지 않는 것과 똑같은 이유다.
    /// </para>
    /// </summary>
    public enum RematchMapFailureCause
    {
        /// <summary>
        /// <b>사유를 모른다.</b> 🔴 이 값은 「아무 일도 없었다」가 아니라 <b>「무엇이 실패했는지 통보받지 못했다」</b>는 뜻이다.
        ///
        /// 여기에 해당하는 경로는 둘이다.
        ///   ① 수락을 서버로 <b>아예 보내지 못했다</b>(보내려는 순간 연결이 내려가는 중이었다).
        ///   ② 맵 준비 <b>한도가 만료</b>됐는데 서버로부터 아무 통보도 오지 않았다.
        ///
        /// 🔴 <b>이 값을 <see cref="OpponentDisconnected"/> 로 바꾸지 말 것.</b>
        ///    두 경로 모두 <b>상대가 나갔을 수도 있고 내 회선 문제일 수도 있다</b> —
        ///    둘을 구분할 근거가 없다. 「상대가 나갔다」로 단정하면 사용자에게 거짓을 말할 수 있다
        ///    (<c>CLAUDE.md</c> 규칙 10 — 추정 금지). 모르면 중립적인 기본 문구를 쓴다.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// <b>전송 중 연결이 끊겼다</b>(= 상대가 사라졌다). 🔴 규칙 18 이 문구를 가르는 <b>유일한 기준</b>이다.
        /// 이 경우에만 결과 화면이 「상대가 나갔다」는 뜻의 문구를 쓴다.
        /// </summary>
        OpponentDisconnected = 1,

        /// <summary>
        /// <b>연결 끊김이 아닌, 서버가 알려 준 다른 실패 사유</b>(해시 불일치 · 역직렬화 실패 ·
        /// 공정성 검증 실패 · 미지원 버전 · 용량 초과 · 응답 없음 등).
        ///
        /// ⚠️ 화면에서는 <see cref="Unknown"/> 과 <b>같은 문구</b>를 쓴다(규칙 18 — 기준은 연결 끊김 하나뿐).
        ///    그래도 값을 따로 두는 이유는 <b>「모른다」와 「알지만 연결 끊김은 아니다」가 서로 다른 사실</b>이고,
        ///    그 차이는 나중에 로그·진단을 읽는 사람에게 필요하기 때문이다.
        /// </summary>
        Other = 2
    }

    /// <summary>
    /// 재경기용 새 맵 준비·전송·검증이 실패했음을 결과 화면에 알리는 payload.
    ///
    /// ⚠️ 종전에는 이 채널이 <c>Subject&lt;Unit&gt;</c>(값 없는 신호)이었다.
    ///    규칙 18 이 「사유에 따라 문구를 가른다」고 정해 <b>사유를 실어야</b> 하게 됐고,
    ///    같은 규칙이 *"새 이벤트도 만들지 않는다"* 고 못 박았으므로
    ///    <b>채널을 새로 만들지 않고 기존 채널의 타입만 바꿨다</b>(구독처·발행처 개수는 그대로다).
    ///    모양은 같은 파일의 <see cref="NetworkRematchRequestedEvent"/> 선례를 따른다.
    /// </summary>
    public readonly struct NetworkRematchMapFailedEvent
    {
        /// <summary>실패 사유. 결과 화면은 이 값이 <see cref="RematchMapFailureCause.OpponentDisconnected"/> 인지만 본다.</summary>
        public readonly RematchMapFailureCause Cause;

        public NetworkRematchMapFailedEvent(RematchMapFailureCause cause)
        {
            Cause = cause;
        }
    }

    // OnLocalRematchRequested / OnLocalRematchAccepted / OnLocalRematchDeclined:
    //   UI(GameEndUI 버튼 / RematchRequestPopup 버튼) 측에서 발행하여
    //   NetworkGameEndController가 구독해 ServerRpc를 보내는 흐름이다.
    //   별도 payload가 없으므로 Subject<Unit>으로 발행한다.

    /// <summary>
    /// 게임 전역 이벤트 허브.
    /// 모든 이벤트는 static Subject로, 어디서든 발행/구독 가능.
    /// </summary>
    public static class GameEvents
    {
        public static readonly Subject<AttackEffectPresentation> OnAttackEffectConfirmed = new Subject<AttackEffectPresentation>();
        public static readonly Subject<AttackEffectPresentation> OnAttackEffectReceived = new Subject<AttackEffectPresentation>();

        // ====================================================================
        // 스킬 발동 표현(C-1 발동 연출 동기화 — 2026-11-03 지원 스킬 Task 커밋 3)
        //   위 공격 표현 두 채널(Confirmed / Received)과 같은 방식이다.
        //   - 「확정」: 서버 권위 쪽(싱글 = 로컬 서버, 멀티 = 서버/Host)에서 발동이 성공한 순간 발행.
        //   - 「수신」: 멀티 순수 클라이언트가 서버의 ClientRpc를 받았을 때 발행.
        //   화면 구독자는 두 채널을 모두 구독한다. Host는 「확정」만, 순수 클라이언트는 「수신」만 받으므로
        //   (수신부 ClientRpc의 IsServer 가드) 어떤 화면에서도 같은 발동이 두 번 재생되지 않는다.
        // ====================================================================

        /// <summary>
        /// 서버 권위 쪽에서 스킬 발동이 확정됐을 때 발행(표현 전용 — 피해 · 쿨다운 판정과 무관).
        /// 발행: SkillActivationUseCase.Activate(성공 직후, 쿨다운 설정 뒤)
        /// 구독: NetworkSkillController(멀티 서버 — ClientRpc 브로드캐스트), 화면 VFX 구독자
        /// </summary>
        public static readonly Subject<SkillActivationPresentation> OnSkillActivationConfirmed =
            new Subject<SkillActivationPresentation>();

        /// <summary>
        /// 멀티 순수 클라이언트가 서버의 스킬 발동 알림(ClientRpc)을 받았을 때 발행(표현 전용).
        /// 발행: NetworkSkillController.SkillActivatedClientRpc(IsServer 가드 뒤 — Host는 발행하지 않음)
        /// 구독: 화면 VFX 구독자
        /// </summary>
        public static readonly Subject<SkillActivationPresentation> OnSkillActivationReceived =
            new Subject<SkillActivationPresentation>();

        // ====================================================================
        // EMP 방어탑 무력화 표현(2026-11-04 EMP Task 커밋 2 — Plan 3-4 N1)
        //   바로 위 스킬 발동 표현 두 채널과 같은 「확정 / 수신」 방식이다.
        //   - 「확정」: 서버 권위 쪽(싱글 = 로컬 서버, 멀티 = 서버/Host)에서 EMP가 적 탑을 실제로 멈추게 한 순간 발행.
        //   - 「수신」: 멀티 순수 클라이언트가 서버의 TowersDisabledClientRpc를 받았을 때 발행.
        //   화면 구독자(다음 커밋의 V6 화면)는 두 채널을 모두 구독한다. Host는 「확정」만, 순수 클라이언트는
        //   「수신」만 받으므로(수신부 ClientRpc의 IsServer 가드) 같은 무력화가 한 화면에서 두 번 시작되지 않는다.
        //   종료 이벤트는 없다 — 화면이 Duration으로 스스로 끝낸다(사용자 결정 N1).
        //   대상 탑이 하나도 없던 EMP(원 안에 적 탑 없음)는 두 채널 모두 발행하지 않는다.
        // ====================================================================

        /// <summary>
        /// 서버 권위 쪽에서 EMP가 적 방어탑을 무력화(또는 남은 시간 갱신)했을 때 발행(표현 전용 — 탑 공격 판정과 무관).
        /// 발행: SkillActivationUseCase의 EMP 다리(BuildingStatusEffectSystem에 건 직후, 대상 탑이 1개 이상일 때만)
        /// 구독: NetworkSkillController(멀티 서버 — TowersDisabledClientRpc 브로드캐스트), 화면 V6 구독자(커밋 3)
        /// </summary>
        public static readonly Subject<TowersDisabledPresentation> OnTowersDisabledConfirmed =
            new Subject<TowersDisabledPresentation>();

        /// <summary>
        /// 멀티 순수 클라이언트가 서버의 방어탑 무력화 알림(TowersDisabledClientRpc)을 받았을 때 발행(표현 전용).
        /// 이 채널의 CasterTeam은 RPC에 팀이 없으므로 항상 TeamId.Neutral이다.
        /// 발행: NetworkSkillController.TowersDisabledClientRpc(IsServer 가드 뒤 — Host는 발행하지 않음)
        /// 구독: 화면 V6 구독자(커밋 3)
        /// </summary>
        public static readonly Subject<TowersDisabledPresentation> OnTowersDisabledReceived =
            new Subject<TowersDisabledPresentation>();

        // ====================================================================
        // MistShrine 물안개 시전 표현 (2026-12-13 물안개 VFX 제작)
        //   위 EMP 두 채널과 같은 「확정 / 수신」 방식이다. 인자는 시전 건물 Id 하나뿐이다
        //   (위치 · 반경 · 지속 시간은 화면이 건물 데이터와 MistShrineUseCase에서 다시 읽는다).
        //   - 「확정」: 서버 권위 쪽(싱글 · 멀티 Host)의 MistShrineUseCase.Activate 성공 직후 발행.
        //   - 「수신」: 멀티 순수 클라이언트가 MistActivatedClientRpc를 받았을 때 발행(Host는 IsServer 가드로 발행하지 않음).
        //   화면(MistShrineMistVfxPresenter)은 두 채널을 모두 구독한다. 종료 알림은 없다 —
        //   화면이 지속 시간 타이머와 건물 사망(OnBuildingDied)으로 스스로 끈다.
        // ====================================================================

        /// <summary>
        /// 서버 권위 쪽에서 MistShrine 물안개 시전이 성공했을 때 발행(표현 전용 — 회복 판정과 무관). 인자 = 시전 건물 Id.
        /// 발행: MistShrineUseCase.Activate / 구독: MistShrineMistVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<int> OnMistActivatedConfirmed = new Subject<int>();

        /// <summary>
        /// 멀티 순수 클라이언트가 서버의 물안개 시전 알림(MistActivatedClientRpc)을 받았을 때 발행(표현 전용). 인자 = 시전 건물 Id.
        /// 발행: NetworkMistShrineController.MistActivatedClientRpc(IsServer 가드 뒤) / 구독: MistShrineMistVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<int> OnMistActivatedReceived = new Subject<int>();

        // ====================================================================
        // 지속 상태 구역 구성원 변경 표현(2026-11-11 지속 상태 구역 Task — 사용자 결정 Z-2 N-B)
        //   위 EMP 두 채널과 같은 「확정 / 수신」 방식이다.
        //   - 「확정」: 서버 권위 쪽(싱글 = 로컬 서버, 멀티 = 서버/Host)의 SkillZoneSystem.Tick이 구역 구성원이 바뀐 틱에 발행.
        //   - 「수신」: 멀티 순수 클라이언트가 서버의 ZoneMembershipChangedClientRpc를 받았을 때 발행.
        //   화면(UnitBuffVfxPresenter 「구역 구성원 구동기」)은 두 채널을 모두 구독한다. Host는 「확정」만, 순수 클라이언트는
        //   「수신」만 받으므로(수신부 ClientRpc의 IsServer 가드) 한 화면에서 같은 변경을 두 번 처리하지 않는다.
        //   구역 생성 · 끝 알림은 따로 없다 — 생성은 스킬 발동 표현(위 OnSkillActivation* 채널), 끝은 화면의 로컬 타이머다.
        // ====================================================================

        /// <summary>
        /// 서버 권위 쪽에서 지속 상태 구역의 구성원이 바뀌었을 때 발행(표현 전용 — 효과 판정과 무관).
        /// 발행: SkillZoneSystem.Tick(서버 권위 틱 — 구성원이 바뀐 구역마다 1건)
        /// 구독: NetworkSkillController(멀티 서버 — ZoneMembershipChangedClientRpc 브로드캐스트), UnitBuffVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<SkillZoneMembershipPresentation> OnSkillZoneMembershipConfirmed =
            new Subject<SkillZoneMembershipPresentation>();

        /// <summary>
        /// 멀티 순수 클라이언트가 서버의 구역 구성원 변경 알림(ZoneMembershipChangedClientRpc)을 받았을 때 발행(표현 전용).
        /// 발행: NetworkSkillController.ZoneMembershipChangedClientRpc(IsServer 가드 뒤 — Host는 발행하지 않음)
        /// 구독: UnitBuffVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<SkillZoneMembershipPresentation> OnSkillZoneMembershipReceived =
            new Subject<SkillZoneMembershipPresentation>();

        // ====================================================================
        // 쉴드 깨짐 표현(2026-11-16 지원 스킬 새 상태 Task 단계 C — 신목의 각성, Plan 6-1-2 「소진 알림」 S-8)
        //   위 구역 두 채널과 같은 「확정 / 수신」 방식이다.
        //   - 「확정」: 서버 권위 쪽(싱글 = 로컬 서버, 멀티 = 서버/Host)의 SupportSkillEffectSystem.Tick 머리에서
        //     지난 틱 사이에 깨진 쉴드가 있을 때 발행(발동 순번마다 1건).
        //   - 「수신」: 멀티 순수 클라이언트가 서버의 ShieldBrokenClientRpc를 받았을 때 발행.
        //   화면(UnitBuffVfxPresenter · BuildingStatusVfxPresenter)은 두 채널을 모두 구독한다. Host는 「확정」만,
        //   순수 클라이언트는 「수신」만 받으므로 한 화면에서 같은 깨짐을 두 번 처리하지 않는다.
        // ====================================================================

        /// <summary>
        /// 서버 권위 쪽에서 쉴드가 깨졌을 때 발행(표현 전용 — 효과 판정과 무관).
        /// 발행: SupportSkillEffectSystem.Tick(서버 권위 틱 머리 — 발동 순번마다 1건)
        /// 구독: NetworkSkillController(멀티 서버 — ShieldBrokenClientRpc 브로드캐스트), UnitBuffVfxPresenter · BuildingStatusVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<ShieldBrokenPresentation> OnShieldBrokenConfirmed =
            new Subject<ShieldBrokenPresentation>();

        /// <summary>
        /// 멀티 순수 클라이언트가 서버의 쉴드 깨짐 알림(ShieldBrokenClientRpc)을 받았을 때 발행(표현 전용).
        /// 발행: NetworkSkillController.ShieldBrokenClientRpc(IsServer 가드 뒤 — Host는 발행하지 않음)
        /// 구독: UnitBuffVfxPresenter · BuildingStatusVfxPresenter(화면)
        /// </summary>
        public static readonly Subject<ShieldBrokenPresentation> OnShieldBrokenReceived =
            new Subject<ShieldBrokenPresentation>();

        // ====================================================================
        // 타일 관련 이벤트
        // ====================================================================

        /// <summary>
        /// 타일이 선택되었을 때 발행.
        /// 발행: GridInteractionUseCase
        /// 구독: HexTileView (선택 하이라이트), InputHandler (유닛 이동 명령)
        /// </summary>
        public static readonly Subject<TileSelectedEvent> OnTileSelected = new Subject<TileSelectedEvent>();

        /// <summary>
        /// 타일 소유자가 변경되었을 때 발행.
        /// 발행: UnitMovementUseCase (유닛 이동 시 점령)
        /// 구독: HexTileView (팀 색상 변경)
        /// </summary>
        public static readonly Subject<TileOwnerChangedEvent> OnTileOwnerChanged = new Subject<TileOwnerChangedEvent>();

        // ====================================================================
        // 유닛 관련 이벤트
        // ====================================================================

        /// <summary>
        /// 유닛이 타일 하나를 이동했을 때 발행.
        /// 발행: UnitMovementUseCase
        /// 구독: UnitView (스프라이트 이동 애니메이션)
        /// </summary>
        public static readonly Subject<UnitMovedEvent> OnUnitMoved = new Subject<UnitMovedEvent>();

        /// <summary>
        /// 유닛이 생성되었을 때 발행.
        /// 발행: UnitSpawnUseCase
        /// 구독: UnitFactory (프리팹 인스턴스 생성)
        /// </summary>
        public static readonly Subject<UnitSpawnedEvent> OnUnitSpawned = new Subject<UnitSpawnedEvent>();

        /// <summary>
        /// 유닛이 A* 이동 중 새 타일에 진입할 때 발행 (서버 전용).
        /// 발행: UnitView (MoveAlongPathV3에서 _isAStarMoving == true인 동안 타일 전환 직후)
        /// 구독: GameBootstrapper → CongestionMap.Increment (혼잡도 누적)
        /// </summary>
        public static readonly Subject<UnitEnteredTileEvent> OnUnitEnteredTile
            = new Subject<UnitEnteredTileEvent>();

        // ====================================================================
        // 전투 관련 이벤트
        // ====================================================================

        /// <summary>
        /// 엔티티(유닛/건물)가 공격했을 때 발행.
        /// 발행: UnitCombatUseCase
        /// 구독: UnitView (공격 애니메이션 재생)
        /// </summary>
        public static readonly Subject<EntityAttackedEvent> OnEntityAttacked = new Subject<EntityAttackedEvent>();

        /// <summary>
        /// 엔티티(유닛/건물)가 피격당하여 HP가 변경되었을 때 발행.
        /// 발행: UnitCombatUseCase (데미지 적용 직후)
        /// 구독: NetworkHealthSync (HP를 모든 클라이언트에 동기화)
        /// </summary>
        public static readonly Subject<EntityDamagedEvent> OnEntityDamaged = new();

        /// <summary>
        /// 엔티티(유닛)가 회복(힐)되어 HP가 증가했을 때 발행.
        /// 발행: UnitCombatUseCase(파도 힐 적용 직후 — 서버/싱글), NetworkHealthSync(클라이언트 재발행).
        /// 구독: NetworkHealthSync(서버 → 힐 HP를 모든 클라이언트에 동기화),
        ///       FloatingHpTextSpawner(치유 색상 텍스트 표시).
        ///
        /// 피격(OnEntityDamaged)과 분리된 별도 채널이다(연출/색상 구분 명확화 — EntityHealedEvent 주석 참조).
        /// </summary>
        public static readonly Subject<EntityHealedEvent> OnEntityHealed = new();

        /// <summary>
        /// 공격자(유닛)의 로컬 타격 프레임(Animation Event OnAttackHit)이 발생했을 때 발행한다.
        /// 멀티플레이는 공격자 Id와 정확한 AttackPresentationScope를 함께 전달한다.
        /// 발행: UnitView.OnAttackHit (모든 클라이언트에서 로컬로 실행되는 Animation Event)
        /// 구독: HitPresentationQueue (해당 공격자의 보류 큐에서 피격 연출 1건을 방출)
        ///
        /// 왜 필요한가:
        ///   데미지·HP는 서버 권위로 즉시 갱신되지만, "맞는 화면"의 연출(HP 텍스트·피격 VFX·타격 반응)은
        ///   공격자가 실제로 칼을 휘두르는 순간(로컬 애니메이션의 타격 프레임)에 맞춰 터뜨려야 자연스럽다.
        ///   이 이벤트가 그 "타격 순간" 신호 역할을 한다. (전투 타격 타이밍 동기화 Phase 2 — 축 3)
        /// </summary>
        public static readonly Subject<LocalAttackHitPresentationEvent> OnLocalAttackHit = new();

        /// <summary>
        /// 멀티플레이 로컬 표현 회차가 타겟 변경·사망·Stop으로 닫힐 때 발행한다.
        /// 서버 공격 writer가 아니라 표현 큐 수명만 닫는 read-only/presentation seam이다.
        /// </summary>
        public static readonly Subject<LocalAttackPresentationScopeRetiredEvent>
            OnLocalAttackPresentationScopeRetired = new();

        /// <summary>
        /// 유닛이 사망했을 때 발행.
        /// 발행: UnitCombatUseCase(싱글플레이 전투), NetworkCombatController(클라이언트 동기화).
        /// 구독: UnitView(GameObject 파괴), ProductionTicker(siege 목록 정리),
        ///       NetworkCombatController(서버 → EntityDiedClientRpc 전파).
        ///
        /// 사망 채널은 유닛(OnUnitDied) / 건물(OnBuildingDied) 두 갈래로 분리되어 있으며,
        /// 구독 측이 is 캐스트로 타입을 구분할 필요가 없도록 DTO도 강타입으로 노출한다.
        /// </summary>
        public static readonly Subject<UnitDiedEvent> OnUnitDied = new Subject<UnitDiedEvent>();

        /// <summary>
        /// 건물이 사망(파괴/철거)했을 때 발행.
        /// 발행: UnitCombatUseCase(전투 파괴), BuildingPlacementUseCase.DemolishBuilding(철거),
        ///       NetworkCombatController(클라이언트 동기화).
        /// 구독: BuildingFactory(GameObject 파괴), GameEndUseCase(Castle → 게임 종료),
        ///       ProductionTicker(생산건물 해제 + walkable 변경 후처리),
        ///       HexGridRenderer(MiningPost 파괴 시 금광 재표시).
        ///
        /// OnUnitDied와 짝을 이루는 건물 전용 사망 채널. 구독자는 BuildingData에 바로 접근 가능.
        /// </summary>
        public static readonly Subject<BuildingDiedEvent> OnBuildingDied = new Subject<BuildingDiedEvent>();

        /// <summary>
        /// BuildingPlacementUseCase가 타일 상태와 두 건물 인덱스의 제거를 마친 뒤 발행한다.
        /// FlowFieldService는 경로 캐시를 무효화하고 GameBootstrapper는 살아있는 유닛에
        /// 새 경로를 요청한다. 제거 실패, 업그레이드 교체, 전체 목록 정리는 발행하지 않는다.
        /// </summary>
        public static readonly Subject<BuildingRemovedEvent> OnBuildingRemoved = new Subject<BuildingRemovedEvent>();

        // ====================================================================
        // 건물 관련 이벤트
        // ====================================================================

        /// <summary>
        /// 건물이 배치되었을 때 발행.
        /// 발행: BuildingPlacementUseCase
        /// 구독: BuildingFactory (프리팹 인스턴스 생성)
        /// </summary>
        public static readonly Subject<BuildingPlacedEvent> OnBuildingPlaced = new Subject<BuildingPlacedEvent>();

        /// <summary>
        /// 건물이 업그레이드되어 다음 단계로 교체되었을 때 발행.
        /// 발행: BuildingPlacementUseCase.UpgradeBuilding
        /// 구독: BuildingFactory (새 프리팹 생성 후 기존 GO 제거)
        /// </summary>
        public static readonly Subject<BuildingUpgradedEvent> OnBuildingUpgraded = new Subject<BuildingUpgradedEvent>();

        // ====================================================================
        // 생산 시스템 이벤트
        // ====================================================================

        /// <summary>
        /// 자원(골드) 변경 시 발행.
        /// 발행: ResourceUseCase
        /// 구독: ProductionPanelUI (골드 표시 갱신)
        /// </summary>
        public static readonly Subject<ResourceChangedEvent> OnResourceChanged = new Subject<ResourceChangedEvent>();

        /// <summary>
        /// 연구소 유닛 강화(업그레이드) 상태가 바뀔 때 발행(팀 단위).
        /// 발행: UnitUpgradeUseCase(연구 착수/완료/취소/레벨 동기화 시)
        /// 구독: ResearchPanelUI(트랙 레벨/진행 상태/버튼 활성 갱신)
        /// 값: 상태가 바뀐 팀 Id. 구독자는 이 팀의 트랙 상태를 UseCase에서 다시 읽어 갱신한다.
        /// </summary>
        public static readonly Subject<TeamId> OnUpgradeChanged = new Subject<TeamId>();

        /// <summary>
        /// 멀티플레이에서 서버가 연구 착수를 확정해 "소유 클라"에게 진행 표시를 시작시키는 이벤트.
        /// 발행: NetworkUpgradeController.ResearchStartedClientRpc(요청 클라 한정)
        /// 구독: ResearchPanelUI(로컬 진행 바 카운트다운 시작)
        /// </summary>
        public static readonly Subject<ResearchStartedLocalEvent> OnResearchStartedLocal
            = new Subject<ResearchStartedLocalEvent>();

        /// <summary>
        /// 생산 시작 시 발행.
        /// 발행: UnitProductionUseCase
        /// 구독: ProductionPanelUI (프로그레스 바 시작)
        /// </summary>
        public static readonly Subject<ProductionStartedEvent> OnProductionStarted = new Subject<ProductionStartedEvent>();

        /// <summary>
        /// 유닛 생산 완료 시 발행.
        /// 발행: UnitProductionUseCase
        /// 구독: ProductionTicker (랠리포인트 자동 이동)
        /// </summary>
        public static readonly Subject<UnitProducedEvent> OnUnitProduced = new Subject<UnitProducedEvent>();

        /// <summary>
        /// 생산 큐 변경 시 발행.
        /// 발행: UnitProductionUseCase
        /// 구독: ProductionPanelUI (큐 슬롯 갱신)
        /// </summary>
        public static readonly Subject<ProductionQueueChangedEvent> OnProductionQueueChanged = new Subject<ProductionQueueChangedEvent>();

        /// <summary>
        /// 랠리포인트 변경 시 발행.
        /// 발행: UnitProductionUseCase
        /// 구독: ProductionTicker (마커 생성/이동/제거)
        /// </summary>
        public static readonly Subject<RallyPointChangedEvent> OnRallyPointChanged = new Subject<RallyPointChangedEvent>();

        // ====================================================================
        // 유닛 이동(Walk) 네트워크 동기화 이벤트
        // ====================================================================

        /// <summary>
        /// 유닛이 이동(Walk)을 시작했을 때 발행. 유닛 Id를 전달.
        /// 멀티플레이 서버 전용 — 싱글플레이에서는 발행하지 않음.
        /// 발행: UnitView.MoveAlongPath (서버에서 이동 코루틴 시작/재개 시)
        /// 구독: NetworkCombatController (SetUnitAnimState로 _animState=Walk 레벨 동기화 전파)
        /// </summary>
        public static readonly Subject<int> OnUnitWalkStarted = new Subject<int>();

        /// <summary>
        /// [스킬 - 빙결] 유닛이 빙결(이동 정지) 상태로 들어가거나 빠져나올 때 발행. (UnitId, Frozen).
        /// 멀티플레이 서버 전용 — 서버 이동 코루틴(UnitView)이 빙결 진입/해제 순간에 1회씩 발행한다.
        /// 발행: UnitView.SetFrozenAnimation(상태 전환 시에만)
        /// 구독: NetworkCombatController(서버) → SetUnitAnimState로 Frozen/Walk 레벨 동기화(순수 클라 걷기 정지).
        /// 싱글플레이/호스트는 UnitView가 Animator.speed를 직접 제어하므로 이 이벤트에 의존하지 않는다.
        /// </summary>
        public static readonly Subject<UnitFreezeChangedEvent> OnUnitFreezeChanged = new Subject<UnitFreezeChangedEvent>();

        /// <summary>
        /// 유효한 이동 목표를 유지한 채 재경로를 기다리거나 막혀 실제 변위가 0인 상태를 동기화한다.
        /// </summary>
        public static readonly Subject<UnitMovementHeldChangedEvent> OnUnitMovementHeldChanged =
            new Subject<UnitMovementHeldChangedEvent>();

        // OnUnitWalkStopped 제거 — Idle 상태가 없으므로 Walk 정지 이벤트 불필요.
        // Walk→Attack: StartCombatClientRpc에서 직접 처리.

        // ====================================================================
        // 전투 상태 변화 이벤트 (싱글플레이 전용)
        // 멀티플레이에서는 NetworkCombatController가 ClientRpc로 직접 UnitView 메서드 호출.
        // ====================================================================

        /// <summary>
        /// 멀티플레이 서버에서 유닛이 이동 중 처음으로 사거리 내 적을 감지했을 때 발행.
        /// 이동 후보 위치에서 확정한 공격자와 타겟을 하나의 불변 값으로 전달한다.
        /// MoveAlongPath에서 HasEnemyInRange가 true가 되는 첫 순간에만 발행.
        /// NetworkCombatController가 구독하여 즉시 StartCombatClientRpc를 전송.
        /// TickCombat을 기다리지 않고 공격 애니메이션을 즉시 시작하기 위함.
        /// </summary>
        public static readonly Subject<UnitEnteredCombatEvent> OnUnitEnteredCombat =
            new Subject<UnitEnteredCombatEvent>();

        /// <summary>
        /// 힐러가 시전을 시작할 때 서버 UnitView가 발행하는 회차·시각·aim의 불변 값이다.
        /// NetworkCombatController가 힐 전용 atomic NetworkVariable로 게시한다.
        /// OnUnitEnteredCombat과 달리 데미지(ExecuteAttack)는 유발하지 않는다 — 순수 힐 애니메이션 동기화용.
        /// (싱글플레이에서는 UnitView가 Animator를 직접 CrossFade하므로 이 이벤트를 구독하지 않는다.)
        /// </summary>
        public static readonly Subject<UnitHealCastPresentation> OnUnitHealCastStarted =
            new Subject<UnitHealCastPresentation>();

        /// <summary>같은 힐 회차의 표현 종료다. 부여된 HoT 효과를 취소하지 않는다.</summary>
        public static readonly Subject<UnitHealCastPresentation> OnUnitHealCastEnded =
            new Subject<UnitHealCastPresentation>();

        /// <summary>
        /// 유닛이 전투 상태에 진입했을 때 발행.
        /// 발행: UnitCombatUseCase (싱글플레이에서 TryAttack 성공 시, 이전에 전투 중이 아니었던 경우)
        /// 구독: UnitView (StartCombatAnimation 호출)
        /// </summary>
        public static readonly Subject<CombatStartedEvent> OnCombatStarted = new Subject<CombatStartedEvent>();

        /// <summary>
        /// 전투 중 타겟이 변경되었을 때 발행.
        /// 발행: UnitCombatUseCase (싱글플레이에서 TryAttack 성공 시, 이전 타겟과 다른 경우)
        /// 구독: UnitView (ChangeTarget 호출 — 회전만 업데이트)
        /// </summary>
        public static readonly Subject<CombatTargetChangedEvent> OnCombatTargetChanged = new Subject<CombatTargetChangedEvent>();

        /// <summary>
        /// 유닛이 전투 상태에서 벗어났을 때 발행.
        /// 발행: UnitCombatUseCase (싱글플레이에서 사거리 내 적이 없어진 경우)
        /// 구독: UnitView (StopCombatAnimation 호출)
        /// </summary>
        public static readonly Subject<int> OnCombatStopped = new Subject<int>();

        // ====================================================================
        // 멀티플레이 전용 전투/이동 동기화 이벤트
        // ====================================================================
        // NetworkCombatController가 UnitView를 직접 GetComponent로 잡지 않도록
        // ClientRpc 핸들러 내부에서 본 이벤트를 발행하고, UnitView가 자신의 Id에 해당하는
        // 이벤트만 필터링하여 처리한다. 싱글플레이용 OnCombatStarted/등과 채널을 분리해
        // 가드/구독 관리가 단순해진다.

        /// <summary>
        /// 멀티플레이 서버에서 클라이언트에 전투 시작 명령 전파 시 발행.
        /// 발행: NetworkCombatController.StartCombatClientRpc → ApplyStartCombatWithRetry
        /// 구독: UnitView (자기 Id에 해당하면 StartCombatAnimation 호출)
        /// </summary>
        public static readonly Subject<NetworkCombatStartedEvent> OnNetworkCombatStarted
            = new Subject<NetworkCombatStartedEvent>();

        /// <summary>
        /// 멀티플레이 서버에서 클라이언트에 타겟 변경 명령 전파 시 발행.
        /// 발행: NetworkCombatController.ChangeTargetClientRpc
        /// 구독: UnitView (자기 Id에 해당하면 ChangeTarget 호출 — 회전만 업데이트)
        /// </summary>
        public static readonly Subject<NetworkCombatTargetChangedEvent> OnNetworkCombatTargetChanged
            = new Subject<NetworkCombatTargetChangedEvent>();

        /// <summary>
        /// 멀티플레이 공격 표현은 유지하되, 서버가 다음 공격 회차를 커밋하기 전까지
        /// Attack Animation Event가 VFX/SFX/로컬 타격 신호를 만들지 않게 한다.
        /// </summary>
        public static readonly Subject<int> OnNetworkCombatImpactSuppressed
            = new Subject<int>();

        /// <summary>
        /// 멀티플레이 서버에서 클라이언트에 전투 종료 명령 전파 시 발행.
        /// 발행: NetworkCombatController.StopCombatClientRpc
        /// 구독: UnitView (자기 Id에 해당하면 StopCombatAnimation 호출)
        /// </summary>
        public static readonly Subject<NetworkCombatStoppedEvent> OnNetworkCombatStopped
            = new Subject<NetworkCombatStoppedEvent>();

        // Walk 시작의 멀티플레이 전파는 별도 엣지 트리거 이벤트가 아니라
        // NetworkUnit._animState(=Walk) 레벨 동기화로 처리한다(스폰 레이스 유실 방지).

        // ====================================================================
        // 멀티플레이 재경기(Rematch) 이벤트
        // ====================================================================
        // NetworkGameEndController가 UI를 직접 호출하지 않도록 이벤트 채널로 분리.
        //   서버 → 클라이언트 방향: OnNetworkRematchAvailable / OnNetworkRematchRequested /
        //                            OnNetworkRematchDeclined / OnNetworkRematchAccepted /
        //                            OnNetworkRematchMapFailed
        //   UI → NetworkGameEndController 방향: OnLocalRematchRequested / OnLocalRematchAccepted / OnLocalRematchDeclined
        //
        // 모두 단순 신호이므로 payload가 거의 없다. Subject<Unit>은 UniRx의 빈 신호 패턴.

        /// <summary>
        /// 게임 종료 시 재경기 버튼 활성화를 알리는 이벤트.
        /// 발행: NetworkGameEndController.AnnounceWinnerClientRpc
        /// 구독: GameEndUI (SetupRematchButton 호출)
        /// </summary>
        public static readonly Subject<NetworkRematchAvailableEvent> OnNetworkRematchAvailable
            = new Subject<NetworkRematchAvailableEvent>();

        /// <summary>
        /// 상대 플레이어로부터 재경기 요청을 받았음을 알리는 이벤트.
        /// 발행: NetworkGameEndController.NotifyRematchRequestedClientRpc
        /// 구독: RematchRequestPopup (ShowRequest 호출)
        /// </summary>
        public static readonly Subject<NetworkRematchRequestedEvent> OnNetworkRematchRequested
            = new Subject<NetworkRematchRequestedEvent>();

        /// <summary>
        /// 상대 플레이어가 재경기를 거절했음을 알리는 이벤트.
        /// 발행: NetworkGameEndController.NotifyRematchDeclinedClientRpc
        /// 구독: RematchRequestPopup (ShowDeclined 호출), GameEndUI (RestoreRematchButton 호출)
        /// </summary>
        public static readonly Subject<Unit> OnNetworkRematchDeclined = new Subject<Unit>();

        /// <summary>
        /// 🔴 <b>서버가 재경기 수락을 접수했음을 양쪽 모두에 알리는 이벤트.</b>
        /// 발행: NetworkGameEndController.NotifyRematchAcceptedClientRpc (서버 → 전체 클라이언트)
        /// 구독: GameEndUI (결과 화면 상태 줄을 「재경기 준비 중...」으로 바꾸고 자동 복귀 타이머를 멈춘다)
        ///
        /// <b>[초급자용 설명] 이 채널이 왜 필요한가 — 받는 사람은 「요청한 쪽」이다</b>
        ///   재경기는 ① 한 쪽이 요청하고 ② 다른 쪽이 수락하면 성립한다. 그런데 지금까지
        ///   <b>요청한 쪽에게는 「상대가 수락했다」가 전혀 전달되지 않았다.</b> 그래서 수락이 됐는데도
        ///   요청자의 자동 로비 복귀 카운트다운(60초)이 그냥 흘러가, 맵을 만드는 중에 혼자
        ///   로비로 나가 버리는 일이 생긴다. 그 「수락됐다」를 요청자 화면까지 나르는 통로가 이 채널이다.
        ///
        /// <b>왜 수락한 쪽은 이 채널을 기다리지 않는가</b> (🔴 이번 수정의 핵심):
        ///   수락한 쪽은 <b>버튼을 누른 즉시</b> 자기 화면을 「재경기 준비 중」으로 바꾼다 —
        ///   이 통보를 기다리지 않는다. 수락자가 Client 이고 Host 가 이미 떠난 상태라면
        ///   수락 ServerRpc 가 받을 서버 자체가 없어 <b>서버 응답이 영영 오지 않기 때문</b>이다.
        ///   기다리게 만들면 <b>수락자가 Host 냐 Client 냐에 따라 화면이 달라진다</b>
        ///   (플레이어는 자기가 Host 인지 알 수 없으므로 그 자체로 결함이다 —
        ///    TechnicalDesignDocument.md 「🔴 최상위 원칙」).
        ///
        /// ⚠️ <b>양쪽 모두</b>에게 간다(거절 알림이 요청자 한 쪽에게만 가는 것과 다르다).
        ///    대상을 좁히지 않는 이유는 아래 OnNetworkRematchMapFailed 와 같다.
        ///    호스트도 ClientRpc 본문이 로컬에서 실행되므로 별도 호출 없이 함께 받는다.
        ///    수락한 쪽은 이미 같은 상태에 들어가 있으므로 두 번째 신호는 무시된다(GameEndUI 쪽 멱등 처리).
        /// </summary>
        public static readonly Subject<Unit> OnNetworkRematchAccepted = new Subject<Unit>();

        /// <summary>
        /// 🔴 <b>재경기용 새 맵 준비·전송·검증이 실패했음을 양쪽 모두에 알리는 이벤트.</b>
        /// 발행: NetworkGameEndController.NotifyRematchMapFailedClientRpc (서버 → 전체 클라이언트)
        /// 구독: GameEndUI (RestoreRematchButton 호출 — 결과 화면의 선택지를 되살린다)
        ///
        /// 🔴 <b>「거절」 이벤트(OnNetworkRematchDeclined)를 재사용하지 않는 이유</b>:
        ///    거절은 <b>상대가 안 하겠다고 한 것</b>이고, 이것은 <b>둘 다 하겠다고 했는데 맵을
        ///    못 만든 것</b>이다. 원인도 다르고 나중에 붙일 안내 문구도 달라진다
        ///    (거절 팝업은 "상대방이 재경기를 거절하였습니다" 를 띄운다 — 실패에 그 문구가
        ///    뜨면 거짓말이 된다). 한 채널로 합쳐 두면 나중에 갈라낼 수 없다.
        ///
        /// ⚠️ <b>양쪽 모두</b>에게 간다(거절 알림이 요청자 한 쪽에게만 가는 것과 다르다).
        ///    수락한 쪽도 "수락했는데 아무 일도 일어나지 않았다" 상태에 놓이기 때문이다.
        ///
        /// ⚠️ 실패를 알리는 <b>팝업·문구·로딩 표시는 이번 범위가 아니다</b>
        ///    (GameSystemRules_UI.md 「공통 UI 규칙」 규칙 M-3 의 "팝업 여부 미정" 표시).
        ///    지금 이 신호가 하는 일은 <b>상태 복원</b>뿐이다.
        ///
        /// 🔴 <b>[2026-09-24 갱신 — 위 ⚠️ 한 줄은 그대로 둔다]</b> 그 줄은 더 이상 전부 참이 아니다.
        ///    규칙 M-3 이 「상태 줄로 알린다」로 개정되면서 <b>문구가 확정</b>됐고(팝업은 여전히 띄우지 않는다),
        ///    규칙 18 이 <b>사유에 따라 그 문구를 가르라</b>고 정했다. 그래서 이 채널의 타입이
        ///    <c>Subject&lt;Unit&gt;</c> → <c>Subject&lt;<see cref="NetworkRematchMapFailedEvent"/>&gt;</c> 로 바뀌었다.
        ///    🔴 <b>바뀐 것은 타입 하나뿐이다</b> — 규칙 18 이 *"새 이벤트도, 새 로그 키도 만들지 않는다"* 고
        ///    했으므로 채널을 새로 파지 않았고, 구독처도 여전히 <c>GameEndUI</c> 한 곳이다.
        /// </summary>
        public static readonly Subject<NetworkRematchMapFailedEvent> OnNetworkRematchMapFailed
            = new Subject<NetworkRematchMapFailedEvent>();

        /// <summary>
        /// 서버가 재경기를 시작(Game 씬 재로드 직전)했음을 모든 클라이언트에 알리는 이벤트.
        /// 발행: NetworkGameEndController.NotifyRematchStartingClientRpc (서버 → 전체 클라이언트)
        /// 구독: GameEndUI (전역 로딩 인디케이터 표시 — "재경기 준비 중...")
        ///
        /// 왜 이벤트로 보내는가:
        ///   재경기 씬 전환은 서버(Infrastructure)에서 일어나지만, 로딩 인디케이터(UIManager)는
        ///   Presentation 레이어 소속이다. Infrastructure가 Presentation을 직접 참조하면
        ///   레이어 방향이 역행하므로, GameEvents(Application)를 경유하여 Presentation의
        ///   GameEndUI가 구독해 로딩을 띄우도록 한다(UI 규칙 L-3, L-4).
        /// </summary>
        public static readonly Subject<Unit> OnNetworkRematchStarting = new Subject<Unit>();

        // ====================================================================
        // 결과 화면에서의 상대 이탈 (GameSystemRules_RandomMap.md 규칙 17)
        // ====================================================================

        /// <summary>
        /// 🔴 <b>결과 화면이 떠 있는 동안 상대가 사라졌음을 알리는 채널.</b>
        ///
        /// 발행: NetworkGameEndController.NotifyOpponentLeftClientRpc (서버 → 남아 있는 쪽 한 명)
        /// 구독: GameEndUI(결과 화면 반영 — 재경기 버튼 비활성화·자동 로비 복귀 카운트다운 재시작) ·
        ///       NetworkGameEndController(이탈 알림이 오면 자체 감시를 멈춘다)
        ///
        /// <b>[초급자용 설명] 이 채널이 왜 필요한가</b>
        ///   경기가 끝나면 결과 화면(GameEndUI)이 뜬다. 이때 상대가 로비로 나가 버려도
        ///   이 채널이 없으면 그 사실이 내 화면에 전혀 전달되지 않는다. 그러면 재경기를 요청해 둔 사람은
        ///   버튼이 잠긴 채 아무 응답도 못 받고, 자동 로비 복귀 카운트다운이 끝나면서
        ///   <b>이유도 모른 채</b> 로비로 끌려 나간다. 그 「이유」를 화면까지 나르는 통로가 이 채널이다.
        ///
        /// <b>왜 채널을 하나만 두는가</b> (규칙 17):
        ///   상대가 사라지는 경우는 ① 로비 복귀 버튼으로 <b>스스로 나가는 정상 퇴장</b> 과
        ///   ② 앱 강제 종료·네트워크 단절 같은 <b>무반응 이탈</b> 두 갈래다.
        ///   갈래마다 「언제 알아채는가」는 다르지만(②는 서버가 무반응을 일정 시간 지켜보고 판정한다),
        ///   🔴 <b>화면이 해야 할 일은 두 경우가 완전히 같다</b> — 「상대가 없어졌다」.
        ///   Host 가 나가는 경우도 마찬가지여서 규칙 17 은 <b>Host 전용 경로를 따로 만들지 말라</b>고 못 박는다.
        ///   경로를 나누면 같은 사건에 화면 처리가 두 벌 생기고, 시간이 지나면 둘이 서로 어긋난다.
        ///
        /// <b>왜 실어 보내는 값(payload)이 없는가</b>:
        ///   1대1 게임이라 「누가 나갔는가」를 보낼 필요가 없다 — 받는 쪽에게 사라질 상대는 한 명뿐이다.
        ///   UniRx 의 <c>Subject&lt;Unit&gt;</c> 은 값 없이 「신호만」 보내는 관용 패턴이며,
        ///   같은 파일의 OnNetworkRematchDeclined · <s>OnNetworkRematchMapFailed</s> 가 같은 모양이다.
        ///   ⚠️ <b>[2026-09-24 정정 — 윗줄은 그대로 둔다]</b> OnNetworkRematchMapFailed 는 더 이상
        ///   <c>Subject&lt;Unit&gt;</c> 이 아니다(규칙 18 이 실패 사유를 문구 분기에 쓰라고 정해
        ///   payload 가 붙었다). 같은 모양의 선례로 남아 있는 것은 <b>OnNetworkRematchDeclined</b> 다.
        ///   🔴 이 채널(OnNetworkOpponentLeft)은 <b>바뀌지 않았다</b> — 위 문단의 이유가 그대로 유효하다.
        ///
        /// 🔴 <b>레이어 경계 — 여기에 Netcode 타입을 담지 않는다</b>:
        ///   이 채널은 Application 레이어에 있고, Application 은 <c>Unity.Netcode</c> 를 직접 참조하지 않는다
        ///   (<c>.claude/MEMORY.md</c> 「아키텍처 핵심 제약」). 그래서 ClientId 같은 Netcode 개념을
        ///   payload 로 싣지 않는다. Netcode 를 아는 범위는 Infrastructure(NetworkGameEndController)까지이고,
        ///   Presentation(결과 화면)에는 이 「신호」만 건너간다.
        /// </summary>
        public static readonly Subject<Unit> OnNetworkOpponentLeft = new Subject<Unit>();

        /// <summary>
        /// [2026-11-26 인게임 이탈 판정] 경기 중 「상대와의 연결 상태」가 바뀌었음을 알린다
        /// (대기 → 정상 → 지연 → 판정 중 → 종료, 「연결 복구 중」 표시 여부).
        /// 발행: NetworkLinkState.SetPhase(1차 — 2026-12-08 삭제, 아래 SetLinkState 로 일원화)(쓰는 쪽은 Infrastructure 감시기 InGameLinkWatch 하나뿐)
        /// 구독: NetworkLagOverlayUI(지연 덮개 표시·문구 전환)
        /// [2026-11-26 2차] 발행처는 <see cref="NetworkLinkState.SetLinkState"/>(차단 방식 BlockMode 까지 함께 — 1차 호환 래퍼 SetPhase 는 부르는 곳이 없어 2026-12-08 삭제)이고,
        ///   구독에 NetworkLagBannerUI(조작을 막지 않는 상단 알림 띠)가 더해졌다. 차단 방식만 바뀌어도(띠 → 덮개) 발행된다.
        ///
        /// 🔴 현재 값은 언제든 <see cref="NetworkLinkState"/> 에서 읽을 수 있다 — 이 채널은 「바뀐 순간」만 알린다.
        ///    늦게 구독한 쪽은 구독 직후 NetworkLinkState 를 한 번 읽어 현재 상태를 맞춘다.
        /// 🔴 Netcode 타입을 싣지 않는다(Application 레이어 — 아키텍처 핵심 제약).
        /// </summary>
        public static readonly Subject<NetworkLinkStateChangedEvent> OnNetworkLinkStateChanged
            = new Subject<NetworkLinkStateChangedEvent>();

        /// <summary>
        /// 네트워크 게임 종료 후 로비로 복귀할 때 발행하는 이벤트.
        /// 발행: NetworkGameManager.BackToLobby (NGO Shutdown 완료 직후)
        /// 구독: GameEndUI (SceneLoader.Load 호출), 경기가 시작되기 전에는 GameBootstrapper 가 대신 호출
        ///
        /// 왜 이벤트로 보내는가:
        ///   BackToLobby는 Infrastructure 레이어지만, 씬 전환(SceneLoader)은 Presentation 소속이다.
        ///   레이어 방향을 보호하기 위해 GameEvents(Application)를 경유한다(UI 규칙 L-4 주석).
        /// </summary>
        public static readonly Subject<string> OnNetworkBackToLobby = new Subject<string>();

        /// <summary>
        /// 로컬에서 재경기 요청 버튼을 눌렀음을 알리는 이벤트.
        /// 발행: GameEndUI (SetupRematchButton 콜백)
        /// 구독: NetworkGameEndController (RequestRematchServerRpc 호출)
        /// </summary>
        public static readonly Subject<Unit> OnLocalRematchRequested = new Subject<Unit>();

        /// <summary>
        /// 로컬에서 재경기 요청 팝업의 "수락" 버튼을 눌렀음을 알리는 이벤트.
        /// 발행: RematchRequestPopup (OnAcceptClicked)
        /// 구독: NetworkGameEndController (AcceptRematchServerRpc 호출)
        /// </summary>
        public static readonly Subject<Unit> OnLocalRematchAccepted = new Subject<Unit>();

        /// <summary>
        /// 로컬에서 재경기 요청 팝업의 "거절" 버튼을 눌렀음을 알리는 이벤트.
        /// 발행: RematchRequestPopup (OnDeclineClicked)
        /// 구독: NetworkGameEndController (DeclineRematchServerRpc 호출)
        /// </summary>
        public static readonly Subject<Unit> OnLocalRematchDeclined = new Subject<Unit>();

        // ====================================================================
        // 싱글플레이 맵 준비 실패 (GameSystemRules_UI.md 「공통 UI 규칙」 규칙 M-4)
        // ====================================================================

        /// <summary>
        /// 🔴 <b>싱글플레이에서 이번 판의 맵을 만들지 못했음을 알리는 채널.</b>
        ///
        /// 발행: GameBootstrapper (맵 준비 실패 지점 — 싱글 전용 경로)
        /// 구독: GameEndUI (결과 화면을 되살릴지 판단하는 <b>깃발만</b> 세운다)
        ///
        /// <para>
        /// <b>[초급자용 설명] 이 채널이 왜 필요한가</b><br/>
        /// 맵을 만드는 함수는 성공했는지 실패했는지를 <b>부르는 쪽에 알려 주지 않는다</b>
        /// (반환형이 <c>void</c> 다). 그래서 결과 화면의 「다시하기」를 눌러 맵 만들기가
        /// 실패해도 결과 화면은 그 사실을 알 수 없고, 화면에는 아무 안내도 남지 않는다.
        /// 그 「실패했다」는 사실 하나를 화면까지 나르는 통로가 이 채널이다.
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>왜 기존 멀티 채널(<see cref="OnNetworkRematchMapFailed"/>)을 재사용하지 않는가</b> —
        /// 사유 두 가지다.
        /// <list type="number">
        ///   <item>그 채널의 구독 핸들러는 <b>자동 로비 복귀 카운트다운을 전체 길이로 다시 시작</b>한다
        ///         (규칙 M-3). 🔴 <b>싱글에는 그 카운트다운 자체가 없다</b>(규칙 D-4 의 싱글 적용 범위)
        ///         — 재사용하면 없애기로 한 타이머를 실패 경로가 되살린다.</item>
        ///   <item>타입 이름에 <c>Network</c> 가 들어 있어, 네트워크가 없는 싱글 사건에 쓰면
        ///         <b>이름과 실체가 어긋난다.</b></item>
        /// </list>
        /// </para>
        ///
        /// <para>
        /// 🔴 <b>「새 이벤트를 만들지 않는다」(<c>GameSystemRules_RandomMap.md</c> 규칙 18)와 어긋나지 않는다.</b>
        /// 그 규칙이 금지하는 것은 <b>「멀티 재경기 실패」라는 한 사건을 사유별로 쪼개는 것</b>이고,
        /// 싱글 맵 준비 실패는 <b>네트워크가 없는 다른 사건</b>이다. 이 프로젝트에는 로컬 전용 채널
        /// 규약이 이미 있으며(<see cref="OnLocalRematchRequested"/> ·
        /// <see cref="OnLocalRematchAccepted"/> · <see cref="OnLocalRematchDeclined"/>),
        /// 이 채널은 그 선례를 따른다.
        /// </para>
        ///
        /// <para>
        /// <b>왜 실어 보내는 값(payload)이 없는가</b> — 규칙 M-4 가 <b>실패 사유를 문구로 구분하지
        /// 않는다</b>고 확정했다. 사유 다섯 가지는 전부 에셋 문제여서 사용자가 취할 행동이 같고,
        /// 화면에 뜨는 문구도 하나뿐이다. 즉 <b>받는 쪽이 사유로 갈라 할 일이 없다.</b>
        /// UniRx 의 <c>Subject&lt;Unit&gt;</c> 은 값 없이 「신호만」 보내는 관용 패턴이며,
        /// 같은 파일의 <see cref="OnNetworkRematchDeclined"/> · <see cref="OnNetworkOpponentLeft"/> 가
        /// 같은 모양이다.
        /// </para>
        ///
        /// 🔴 <b>발행 지점은 구조적으로 싱글 전용이다.</b> 멀티플레이는 맵을 만들지 않고
        ///    로비에서 확정된 것을 받아 새기기만 하므로(규칙 12 · 16) 그 앞에서 갈라져
        ///    이 채널을 <b>발행하지도 구독하지도 않는다.</b>
        /// </summary>
        public static readonly Subject<Unit> OnSingleMapPreparationFailed = new Subject<Unit>();

        // ====================================================================
        // 게임 종료 이벤트
        // ====================================================================

        /// <summary>
        /// 게임 종료 시 발행. Castle 파괴로 승패 결정.
        /// 발행: GameEndUseCase
        /// 구독: GameEndUI (승리/패배 팝업 표시), GameUIManager (열린 UI 일괄 닫기)
        /// </summary>
        public static readonly Subject<GameEndEvent> OnGameEnd = new Subject<GameEndEvent>();

        // ====================================================================
        // 게임 생명주기 이벤트
        // ====================================================================

        // ====================================================================
        // 토스트 메시지 요청 이벤트
        // ====================================================================
        // ToastUI(Presentation)가 본 이벤트를 구독하여 ToastKey에 해당하는 메시지를 큐에 추가한다.
        // Infrastructure 레이어(NetworkBuildingController 등)가 ToastUI 정적 호출 대신 본 이벤트를 발행하면
        // Infrastructure → Presentation 직접 의존이 사라진다.

        /// <summary>
        /// 토스트 메시지 표시 요청.
        /// 발행: NetworkBuildingController(실패 알림), NetworkProductionController(실패 알림) 등
        /// 구독: ToastUI (큐에 키를 추가하고 표시)
        /// </summary>
        public static readonly Subject<ToastKey> OnToastRequested = new Subject<ToastKey>();

        /// <summary>
        /// 게임 시작(또는 재시작) 시 발행. LoadMap() 안에서, 그리드·UseCase·와이어링·Castle/시작 채굴소 배치가 끝난 뒤에 발행한다.
        /// 다만 LoadMap() 의 마지막 줄은 아니다 — 발행한 뒤에 건물 변경 시 경로 즉시 재계산 구독 걸기와
        /// 전역 로딩 표시 끄기가 이어서 실행된다. 그래서 구독자는 "로딩 표시는 이미 꺼졌다"를 전제로 하면 안 된다.
        /// 발행: GameBootstrapper.LoadMap() (마무리 단계 직전)
        /// 구독: GameUIManager (등록된 모든 UI에 OnGameStarted() 호출)
        /// </summary>
        public static readonly Subject<Unit> OnGameStarted = new Subject<Unit>();

        /// <summary>
        /// 서든데스 구간(10분 체크포인트 양쪽 70% 미만 ~ 12분 강제 판정)에 들어갔을 때 발행.
        /// 발행: NetworkGameEndController.EnterSuddenDeathClientRpc (Host·Client 양쪽에서 실행)
        /// 구독: AudioManager (서든데스 BGM 전환)
        /// </summary>
        public static readonly Subject<Unit> OnSuddenDeathStarted = new Subject<Unit>();
    }
}
