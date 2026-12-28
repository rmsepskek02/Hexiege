// ============================================================================
// EffectManager.cs
// 게임 전체의 VFX(시각 이펙트)를 통합 관리하는 핵심 매니저.
//
// [SOUND_SYSTEM_REFACTOR] SFX는 AudioManager로 분리됨 — 이제 VFX 전용이다.
//   SFX가 필요한 호출부는 EffectManager.Instance?.PlayXxx() 바로 아래 줄에서
//   AudioManager.Instance?.PlayXxxSfx()를 짝지어 호출한다 (GameSystemRules_Sound 규칙 15).
//
// 역할:
//   1. VFX Object Pool — 파티클을 미리 만들어 재사용 (개수 제한 없음).
//   2. Config(유닛/건물/UI) 참조 — 어떤 상황에 어떤 VFX를 재생할지 조회.
//   3. 외부 API — PlayUnitAttack/PlayUnitDeath/... 한 줄 호출로 VFX 재생.
//
// 왜 static Instance인가:
//   UnitView.OnAttackHit()는 유닛 프리팹의 Animation Event에서 호출되므로
//   GameBootstrapper를 통한 의존성 주입(DI) 없이 EffectManager.Instance로
//   직접 접근하는 것이 가장 단순하고 일관성 있다.
//   SingletonMonoBehaviour는 DontDestroyOnLoad가 포함되어 Game씬 전용에
//   부적합하므로, static field를 직접 관리한다.
//   (Game씬을 벗어나면 OnDestroy에서 Instance를 null로 정리한다.)
//
// 최적화 방침:
//   - VFX: Pool, 개수 제한 없음 (눈에 보여서 일부만 재생되면 어색함).
//   - SFX: Pool + 동시 8개 제한 (소리는 겹쳐도 자연스럽고, 제한해도 어색하지 않음).
//
// 부착 위치: Game씬의 EffectManager GameObject (GameBootstrapper에서 Initialize 호출).
//
// Presentation 레이어 — Unity 의존 (MonoBehaviour, VFX Pool).
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary>
    /// 유닛 공격 VFX가 어느 경계까지 진행됐는지 나타내는 읽기 전용 결과.
    /// 기존 재생 흐름을 바꾸지 않고 InfernoSpirit 간헐 누락 진단에만 사용한다.
    /// </summary>
    public enum UnitAttackVfxPlaybackStatus
    {
        Started = 0,
        PresetUnavailable = 1,
        PrefabUnavailable = 2,
        PoolItemUnavailable = 3,
        ParticleSystemUnavailable = 4,
        PlaybackInactive = 5,
    }

    /// <summary>
    /// [2026-11-10 [BOLT-END] 진단] 정령 타워 번개 1회 시작의 읽기 전용 기록.
    /// EffectManager.PlayAttackEffect가 번개 분기를 탈 때 채우고, HitPresentationQueue가 진단 로그(Begin)에 옮겨 적는다.
    /// 화면 동작에는 쓰이지 않는다(이미 정해진 값을 남겨 둘 뿐이다).
    /// </summary>
    public readonly struct TowerBoltBeginInfo
    {
        /// <summary>어느 스냅샷의 기록인지(공격 표현 식별 키 3개). 읽는 쪽이 자기 스냅샷의 기록인지 확인한다.</summary>
        public readonly ulong Match, Lifetime, Sequence;
        /// <summary>BeginTowerBolt가 돌려준 끝점 상태 — "Tracked" 또는 "Untracked(사유)". 번개 분기를 안 탔으면 null.</summary>
        public readonly string EndpointState;
        /// <summary>실제로 끝점에 더한 가슴 높이(월드 미터, BeginTowerBolt와 같은 정리 규칙 적용 후 값).</summary>
        public readonly float ChestHeight;
        /// <summary>가슴 높이를 고를 때 쓴 유닛 종류. 종류를 몰라 0.6m를 썼으면 null.</summary>
        public readonly UnitType? ChestType;
        /// <summary>끝점 값이 있는가(Bolt를 못 찾은 프리팹이면 false).</summary>
        public readonly bool HasEndpoint;
        /// <summary>번개 시작 순간의 끝점(화면 좌표 — 발밑 + 가슴 높이).</summary>
        public readonly Vector3 Endpoint;

        /// <summary>번개 시작 기록을 만든다.</summary>
        public TowerBoltBeginInfo(ulong match, ulong lifetime, ulong sequence, string endpointState, float chestHeight,
            UnitType? chestType, bool hasEndpoint, Vector3 endpoint)
        {
            Match = match; Lifetime = lifetime; Sequence = sequence; EndpointState = endpointState;
            ChestHeight = chestHeight; ChestType = chestType; HasEndpoint = hasEndpoint; Endpoint = endpoint;
        }

        /// <summary>번개 분기를 실제로 탔는가(default면 false).</summary>
        public bool Started => EndpointState != null;

        /// <summary>이 기록이 주어진 스냅샷 키의 것인가.</summary>
        public bool IsFor(ulong match, ulong lifetime, ulong sequence)
            => Started && Match == match && Lifetime == lifetime && Sequence == sequence;
    }

    /// <summary>유닛 공격 VFX 1회 재생 시도의 불변 진단 결과.</summary>
    public readonly struct UnitAttackVfxPlaybackResult
    {
        public UnitAttackVfxPlaybackStatus Status { get; }
        public int ParticleSystemCount { get; }
        public bool PlaybackActive { get; }

        public UnitAttackVfxPlaybackResult(
            UnitAttackVfxPlaybackStatus status,
            int particleSystemCount,
            bool playbackActive)
        {
            Status = status;
            ParticleSystemCount = particleSystemCount;
            PlaybackActive = playbackActive;
        }
    }

    /// <summary>
    /// 게임 전체 VFX를 관리하는 매니저. 오디오는 AudioManager가 별도로 담당한다.
    /// Game씬 전용 static Instance (DontDestroyOnLoad 없음).
    /// </summary>
    public class EffectManager : MonoBehaviour
    {
        // ====================================================================
        // static Instance — 외부에서 EffectManager.Instance로 접근
        // ====================================================================

        /// <summary>
        /// 전역 접근점. UnitView 등 프리팹 컴포넌트에서 DI 없이 직접 사용.
        /// Instance가 null일 수 있으므로 호출 측은 항상 ?. 연산자로 안전 처리해야 함.
        /// </summary>
        public static EffectManager Instance { get; private set; }

        // ====================================================================
        // Inspector 설정
        // ====================================================================

        [Header("References")]
        [Tooltip("재생된 VFX 오브젝트들의 부모 컨테이너. 씬의 빈 GameObject 연결.")]
        [SerializeField] private Transform _vfxContainer;

        // SOUND_SYSTEM_REFACTOR: SFX 컨테이너/동시 재생 제한은 AudioManager로 이전 완료. 검증 후 삭제 예정.
        // [Tooltip("SFX용 AudioSource 오브젝트들의 부모 컨테이너. 씬의 빈 GameObject 연결.")]
        // [SerializeField] private Transform _sfxContainer;
        //
        // [Header("SFX 제한")]
        // [Tooltip("동시에 재생 가능한 최대 SFX 개수. 초과 시 새 SFX는 무시됨.")]
        // [SerializeField] private int _maxConcurrentSfx = 8;

        [Header("VFX Pool 초기 크기")]
        [Tooltip("프리팹 종류마다 미리 생성해 둘 VFX 인스턴스 수. (현재는 lazy 생성이라 미사용 — 향후 사전 워밍업용)")]
        [SerializeField] private int _initialPoolSizePerType = 5;

        // ====================================================================
        // Config 참조 (Initialize()에서 주입)
        // ====================================================================

        private UnitEffectConfig _unitConfig;
        private BuildingEffectConfig _buildingConfig;
        private UiEffectConfig _uiConfig;

        // ====================================================================
        // Pool 내부 상태
        // ====================================================================

        /// <summary>
        /// VFX Pool — 원본 프리팹별로 별도의 Queue를 둔다.
        /// 같은 프리팹끼리만 같은 Queue에서 재사용해야 하므로 Dictionary 구조.
        /// </summary>
        private readonly Dictionary<GameObject, Queue<VfxPoolItem>> _vfxPools
            = new Dictionary<GameObject, Queue<VfxPoolItem>>();

        /// <summary>
        /// 트레이서(원거리 발사체) Pool — VFX Pool과 동일하게 원본 프리팹별로 Queue를 둔다.
        /// 트레이서는 파티클 소멸이 아니라 "착탄"으로 수명이 끝나므로 별도 풀로 관리한다.
        /// </summary>
        private readonly Dictionary<GameObject, Queue<TracerProjectile>> _tracerPools
            = new Dictionary<GameObject, Queue<TracerProjectile>>();

        /// <summary>
        /// [2026-10-13 R2-1] 지금 재생 중인 "시전자 귀속" 공격 이펙트 목록(기 모으기 charge 등).
        /// 시전자 사망·제거 시 그 시전자의 이펙트만 골라 즉시 끄기 위해 기억해 둔다.
        /// 아이템이 풀로 돌아오면(OnVfxReturn) 목록에서 빠진다. 귀속 이펙트는 몇 개뿐이라 순회 비용이 작다.
        /// </summary>
        private readonly HashSet<VfxPoolItem> _casterOwnedItems = new HashSet<VfxPoolItem>();

        // [2026-12-13 v9] 지금 재생 중인(풀에서 나가 있는) VFX 항목 전부.
        // 재시작(맵 재로드) 때 꼬리 정지 중이던 입자·발동 연출이 다음 경기에 남지 않게
        // Initialize에서 한 번에 반환하기 위해 추적한다.
        private readonly HashSet<VfxPoolItem> _activeVfxItems = new HashSet<VfxPoolItem>();

        /// <summary>StopCasterOwnedAttackEffects에서 순회 중 목록 변경을 피하려고 재사용하는 임시 버퍼(매번 new 하지 않음).</summary>
        private readonly List<VfxPoolItem> _casterStopBuffer = new List<VfxPoolItem>();

        // SOUND_SYSTEM_REFACTOR: SFX 풀 상태는 AudioManager로 이전 완료. 검증 후 삭제 예정.
        // /// <summary> SFX Pool — 모든 사운드가 공유하는 AudioSource 큐. </summary>
        // private readonly Queue<AudioSource> _sfxPool = new Queue<AudioSource>();
        //
        // /// <summary> 현재 재생 중인 SFX 개수. _maxConcurrentSfx와 비교하여 제한. </summary>
        // private int _activeSfxCount = 0;

        // ====================================================================
        // Unity 생명주기 — static Instance 관리
        // ====================================================================

        /// <summary> 씬 진입 시 Instance 등록. </summary>
        private void Awake()
        {
            Instance = this;
        }

        /// <summary>
        /// 파괴 시 Instance 정리.
        /// 다른 EffectManager가 이미 Instance를 차지한 경우(중복 배치 등)는 건드리지 않음.
        /// </summary>
        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            // 씬 정리 중에는 귀속 이펙트도 함께 파괴되므로 참조만 놓아 준다.
            _casterOwnedItems.Clear();
        }

        // ====================================================================
        // 초기화 — GameBootstrapper에서 호출
        // ====================================================================

        /// <summary>
        /// 매니저 초기화. Config를 연결하고 각 Config의 조회 Dictionary를 빌드한다.
        /// GameBootstrapper의 게임 시작 흐름에서 호출.
        /// </summary>
        /// <param name="unitConfig">유닛 이펙트 Config (null 허용).</param>
        /// <param name="buildingConfig">건물 이펙트 Config (null 허용).</param>
        /// <param name="uiConfig">UI 이펙트 Config (null 허용).</param>
        public void Initialize(
            UnitEffectConfig unitConfig,
            BuildingEffectConfig buildingConfig,
            UiEffectConfig uiConfig)
        {
            // [2026-12-13 v9] 이전 경기의 이펙트가 남아 있으면 먼저 전부 지운다(재시작 잔류 방지).
            ClearAllActiveVfx();

            _unitConfig = unitConfig;
            _buildingConfig = buildingConfig;
            _uiConfig = uiConfig;

            // 각 Config의 List → Dictionary 변환 (null이면 건너뜀).
            _unitConfig?.Initialize();
            _buildingConfig?.Initialize();
            _uiConfig?.Initialize();

            // SOUND_SYSTEM_REFACTOR: SFX 풀 사전 생성은 AudioManager로 이전 완료. 검증 후 삭제 예정.
            // // SFX Pool 사전 생성 — 동시 재생 한도만큼 AudioSource를 미리 만들어 둔다.
            // for (int i = 0; i < _maxConcurrentSfx; i++)
            // {
            //     AudioSource src = CreateSfxSource();
            //     src.gameObject.SetActive(false);
            //     _sfxPool.Enqueue(src);
            // }
        }

        // ====================================================================
        // 외부 API — 상황별 이펙트 재생
        // ====================================================================

        /// <summary>
        /// 유닛 공격 이펙트 재생. UnitView.OnAttackHit()(Animation Event)에서 호출.
        /// 피스톨러처럼 방향성이 있는 VFX를 위해 회전(rot)을 함께 받는다.
        /// </summary>
        /// <param name="type">공격한 유닛의 타입.</param>
        /// <param name="pos">재생할 월드 좌표 (보통 총구 또는 유닛 위치).</param>
        /// <param name="rot">재생할 월드 회전 (VFX 발사 방향). 방향성이 없는 VFX는 영향 없음.</param>
        /// <param name="caster">
        /// [2026-10-13 R2-1] 공격한 유닛의 UnitView. 프리셋의 StopWhenCasterDies가 켜져 있으면(기 모으기 charge 등)
        /// 이 유닛이 죽거나 제거될 때 이펙트를 즉시 멈춘다. null이면(에디터 테스트 스포너 등) 예전처럼 끝까지 재생.
        /// </param>
        public UnitAttackVfxPlaybackResult PlayUnitAttack(UnitType type, Vector3 pos, Quaternion rot, UnitView caster = null)
        {
            EffectPreset preset = _unitConfig?.GetAttack(type);
            if (preset == null)
            {
                return new UnitAttackVfxPlaybackResult(
                    UnitAttackVfxPlaybackStatus.PresetUnavailable,
                    0,
                    false);
            }

            if (preset.VfxPrefab == null)
            {
                return new UnitAttackVfxPlaybackResult(
                    UnitAttackVfxPlaybackStatus.PrefabUnavailable,
                    0,
                    false);
            }

            VfxPoolItem item = GetOrCreateVfx(preset.VfxPrefab);
            if (item == null)
            {
                return new UnitAttackVfxPlaybackResult(
                    UnitAttackVfxPlaybackStatus.PoolItemUnavailable,
                    0,
                    false);
            }

            item.Play(
                pos,
                rot,
                preset.LocalPositionOffset,
                preset.EulerRotationOffset,
                preset.ScaleMultiplier,
                preset.ForwardTravelDistance,
                preset.ForwardTravelDuration);

            // [R2-1] 시전자 귀속 프리셋(현재 FoxMagician·InfernoSpirit 기 모으기)만 시전자에게 묶는다.
            //   반드시 Play() 뒤에 묶는다 — Play가 이전 재생의 귀속 상태를 먼저 지우기 때문이다.
            //   진단 결과(status·개수·재생 여부) 계산은 아래 기존 코드 그대로다.
            if (preset.StopWhenCasterDies && caster != null && item.BeginCasterOwnership(caster, caster.Data))
                _casterOwnedItems.Add(item);

            int particleSystemCount = item.ParticleSystemCount;
            bool playbackActive = item.IsPlaybackActive;
            UnitAttackVfxPlaybackStatus status = particleSystemCount <= 0
                ? UnitAttackVfxPlaybackStatus.ParticleSystemUnavailable
                : playbackActive
                    ? UnitAttackVfxPlaybackStatus.Started
                    : UnitAttackVfxPlaybackStatus.PlaybackInactive;
            return new UnitAttackVfxPlaybackResult(status, particleSystemCount, playbackActive);
        }

        /// <summary>
        /// [2026-10-13 R2-1] 이 시전자에게 귀속된 공격 이펙트(기 모으기 charge 등)를 모두 즉시 멈추고 풀에 반환한다.
        /// UnitView가 사망 이벤트와 OnDisable(파괴·디스폰)에서 호출한다. Host·Client 각자 자기 화면에서 실행된다.
        /// [P4 — 2026-10-19 차지 유닛 발사 시점] 「공격 취소」 경계에서도 호출된다: 차지 도중 공격이 끊기면
        /// UnitView.StopOwnedChargeEffects가 이 함수로 차지 VFX를 즉시 끈다(사용자 결정 D2 — 화면 표현 전용, 피해·lease 무변경).
        /// 사망 이펙트·트레이서·착탄·타워 번개·지속 이펙트처럼 귀속되지 않은 이펙트는 건드리지 않는다.
        /// </summary>
        /// <param name="caster">사망·제거되는 유닛의 UnitView(파괴 중이어도 같은 객체 참조로 찾는다).</param>
        /// <param name="reason">정지 사유(진단용 짧은 토큰).</param>
        /// <returns>실제로 정지한 이펙트 수.</returns>
        public int StopCasterOwnedAttackEffects(UnitView caster, string reason)
        {
            if (caster is null || _casterOwnedItems.Count == 0) return 0;
            // 정지하면 Return → OnVfxReturn이 목록에서 빼므로, 순회 중 변경을 피하려고 먼저 버퍼에 골라 담는다.
            _casterStopBuffer.Clear();
            foreach (VfxPoolItem item in _casterOwnedItems)
            {
                // 파괴된 아이템(씬 정리 등)은 건드리면 예외가 나므로 제외한다(아래에서 목록에서도 정리).
                if (item != null && item.IsOwnedByCaster(caster)) _casterStopBuffer.Add(item);
            }
            int stopped = 0;
            for (int i = 0; i < _casterStopBuffer.Count; i++)
                if (_casterStopBuffer[i].StopCasterOwned(reason)) stopped++;
            _casterStopBuffer.Clear();
            // 파괴된 아이템 참조가 남아 있으면 정리한다(사망 시점에만 실행되므로 비용 무시 가능).
            _casterOwnedItems.RemoveWhere(owned => owned == null);
            return stopped;
        }

        /// <summary>
        /// [2026-10-26 수정안 (a)] 이 시전자에게 귀속된 공격 이펙트(차지 등)를 사망 대역(ghost)으로 넘긴다.
        /// 시전자의 사망 표현이 투사체 화면 착탄까지 미뤄질 때 UnitView가 부른다 — 차지 VFX도 사망 표현과 같은 순간에 멈추게 하려는 것이다.
        /// </summary>
        /// <param name="caster">사망한 시전자 UnitView.</param>
        /// <param name="ghost">사망 대역 GameObject(떼어 낸 Visual Root).</param>
        /// <returns>넘긴 이펙트 수.</returns>
        public int HandOverCasterOwnedAttackEffects(UnitView caster, GameObject ghost)
        {
            if (caster is null || ghost == null || _casterOwnedItems.Count == 0) return 0;
            int moved = 0;
            foreach (VfxPoolItem item in _casterOwnedItems)
                if (item != null && item.HandOverCasterOwnershipToGhost(caster, ghost)) moved++;
            return moved;
        }

        /// <summary>
        /// [2026-10-26 수정안 (a)] 사망 대역에 귀속된 공격 이펙트를 모두 즉시 멈추고 풀에 반환한다(미뤄 둔 사망 표현을 진행할 때).
        /// </summary>
        /// <param name="ghost">사망 대역 GameObject(이미 파괴 중이어도 같은 참조로 찾는다).</param>
        /// <param name="reason">정지 사유(진단용 짧은 토큰).</param>
        /// <returns>정지한 이펙트 수.</returns>
        public int StopGhostOwnedAttackEffects(GameObject ghost, string reason)
        {
            if (ghost is null || _casterOwnedItems.Count == 0) return 0;
            _casterStopBuffer.Clear();
            foreach (VfxPoolItem item in _casterOwnedItems)
                if (item != null && item.IsOwnedByGhost(ghost)) _casterStopBuffer.Add(item);
            int stopped = 0;
            for (int i = 0; i < _casterStopBuffer.Count; i++)
                if (_casterStopBuffer[i].StopCasterOwned(reason)) stopped++;
            _casterStopBuffer.Clear();
            _casterOwnedItems.RemoveWhere(owned => owned == null);
            return stopped;
        }

        /// <summary>서버에서 실제 생성된 파도만 재생한다. 기존 marker 공격 API와 소유권을 섞지 않는다.</summary>
        public bool WavePresentationReady => _unitConfig?.GetAttack(UnitType.TorrentSpirit)?.VfxPrefab != null;

        public bool BloomPresentationReady => _unitConfig?.GetHeal(UnitType.BloomFairy)?.VfxPrefab != null;
        /// <summary>
        /// 화상(InfernoSpirit)·독(MushroomBomber) 지속 이펙트를 대상 유닛에 붙여 시작한다.
        /// </summary>
        /// <param name="state">서버가 정한 지속 피해 표현 상태.</param>
        /// <param name="pose">대상 유닛 VisualRoot Transform.</param>
        /// <param name="channel">진단 기록 채널.</param>
        /// <param name="recipientType">
        /// 이펙트가 붙을 "맞은 유닛"의 타입. 있으면 UnitEffectConfig 크기 표로 크기·발밑 위치를 맞춘다.
        /// null이면(또는 표에 없으면) 배율 1 — 예전과 같은 크기.
        /// </param>
        public VfxPoolItem StartTimedDamageEffect(Hexiege.Application.TimedDamageEffectPresentation state, Transform pose,
            Hexiege.Application.TimedDamageEffectChannel channel, UnitType? recipientType = null)
        {
            if (!state.IsValid || !state.Active || (state.Visual != Hexiege.Application.TimedDamageVisual.Burn
                && state.Visual != Hexiege.Application.TimedDamageVisual.Poison)) return null;
            var type = state.Visual == Hexiege.Application.TimedDamageVisual.Burn ? UnitType.InfernoSpirit : UnitType.MushroomBomber;
            var preset = _unitConfig?.GetTimedDamage(type);
            if (pose == null || preset?.VfxPrefab == null) return null;
            var item = GetOrCreateVfx(preset.VfxPrefab);
            // 크기 맞춤은 재생 시작 때 1번만 표에서 읽는다(매 프레임 렌더러 크기를 재지 않음 — D-1).
            RecipientFit fit = ResolveRecipientFit(recipientType);
            try
            {
                item.PlayTimedDamage(state, pose, preset, channel, fit);
                item.AttachStatusBody(pose, preset, _unitConfig.StatusOutlineEnabled); // [2026-12-28] 몸 빛 · 그을음 · 테두리
            }
            catch { item.RejectTimedDamageAcquire(); throw; }
            // Sound15: recipient poison/burn SFX is not authored; no invented sound fallback.
            return item;
        }

        /// <summary>
        /// BloomFairy 힐 지속 이펙트를 대상에 붙여 시작한다(크기 맞춤 없음 — 배율 1).
        /// 대상 타입을 아는 호출은 아래 recipientType 오버로드를 쓴다.
        /// </summary>
        public VfxPoolItem StartBloomEffect(Hexiege.Application.BloomHealEffectPresentation state, Transform pose
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , Hexiege.Application.BloomHealEffectDiagnostics diagnostics
#endif
            )
        {
            return StartBloomEffectCore(state, pose, RecipientFit.Identity
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                , diagnostics
#endif
                );
        }

        /// <summary>
        /// BloomFairy 힐 지속 이펙트를 대상에 붙여 시작하고, 대상 유닛 크기에 맞춘다(D-2: 화상과 같은 방식).
        /// </summary>
        /// <param name="state">서버가 정한 힐 표현 상태.</param>
        /// <param name="pose">대상 유닛 VisualRoot Transform.</param>
        /// <param name="recipientType">힐을 받는 유닛 타입. 크기 표에 없으면 배율 1.</param>
        public VfxPoolItem StartBloomEffect(Hexiege.Application.BloomHealEffectPresentation state, Transform pose,
            UnitType recipientType
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , Hexiege.Application.BloomHealEffectDiagnostics diagnostics
#endif
            )
        {
            return StartBloomEffectCore(state, pose, ResolveRecipientFit(recipientType)
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                , diagnostics
#endif
                );
        }

        /// <summary>대상 유닛 타입으로 크기 표를 조회한다. 타입을 모르거나 표가 없으면 Identity(배율 1).</summary>
        private RecipientFit ResolveRecipientFit(UnitType? recipientType)
        {
            if (!recipientType.HasValue || _unitConfig == null) return RecipientFit.Identity;
            return _unitConfig.GetRecipientFit(recipientType.Value);
        }

        private VfxPoolItem StartBloomEffectCore(Hexiege.Application.BloomHealEffectPresentation state, Transform pose,
            RecipientFit fit
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            , Hexiege.Application.BloomHealEffectDiagnostics diagnostics
#endif
            )
        {
            var preset = _unitConfig?.GetHeal(UnitType.BloomFairy);
            if (pose == null || preset?.VfxPrefab == null) return null;
            var item = GetOrCreateVfx(preset.VfxPrefab);
            try
            {
                if (!item.BeginBloomAcquire()) throw new System.InvalidOperationException("Bloom pool checkout already owned");
                if (item.PlayBloomLoop(state, pose, preset, fit
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                , diagnostics
#endif
                    ) == 0) { item.RejectBloomAcquire(); return null; }
                item.AttachStatusBody(pose, preset, _unitConfig.StatusOutlineEnabled); // [2026-12-28] 몸 빛 · 테두리
            }
            catch { item.RejectBloomAcquire(); throw; } // 최종 운영 예외 기록은 presenter 경계에서 수행한다.
            // Sound15: Bloom heal SFX는 미제작이다. current/refresh 복구에서 임의 사운드를 만들지 않는다.
            return item;
        }

        public VfxPoolItem PlayWave(Hexiege.Application.WavePresentationSpawn spawn, System.Func<double> clock)
        {
            var preset = _unitConfig?.GetAttack(UnitType.TorrentSpirit);
            if (preset == null || preset.VfxPrefab == null || !spawn.IsValid) return null;
            var item = GetOrCreateVfx(preset.VfxPrefab);
            if (item == null) return null;
            item.PlayWave(spawn, clock, preset.LocalPositionOffset, preset.EulerRotationOffset,
                preset.ScaleMultiplier, WaveVisualCalibration.Production);
            return item;
        }

        /// <summary>
        /// 유닛 사망 이펙트 재생. UnitView의 OnUnitDied 처리에서 호출.
        /// </summary>
        /// <param name="type">사망한 유닛의 타입.</param>
        /// <param name="pos">재생할 월드 좌표.</param>
        public void PlayUnitDeath(UnitType type, Vector3 pos)
        {
            // 사망 VFX는 방향성이 없으므로 회전 없이(identity) 재생.
            Play(_unitConfig?.GetDeath(type), pos, Quaternion.identity);
        }

        /// <summary>
        /// 유닛 피격 이펙트 재생. HitPresentationQueue가 피격 연출 방출 시점에 호출.
        /// 피격 VFX는 방향성이 없으므로 회전 없이(identity) 재생 — PlayUnitDeath와 동일 패턴.
        /// 프리셋이 미설정(GetHit == null)이면 Play(null)이 조용히 스킵한다.
        /// </summary>
        /// <param name="type">피격당한 유닛의 타입.</param>
        /// <param name="pos">재생할 월드 좌표 (보통 피격 유닛 위치).</param>
        public void PlayUnitHit(UnitType type, Vector3 pos)
        {
            TryPlayUnitHit(type, pos);

            // 피격 SFX 없음 — SoundConfig에 피격 SFX 엔트리가 아직 없어 이번 작업에서 추가하지 않는다.
            //   추후 피격 효과음 에셋 확보 시, 이 줄 바로 아래에 AudioManager.Instance?.PlayUnitHitSfx(type)
            //   짝을 추가한다 (GameSystemRules_Sound 규칙 15 — VFX+SFX 쌍).
        }

        /// <summary>
        /// 유닛 피격 VFX가 실제로 설정되어 재생을 시작했는지 반환한다. 확정 결과 표현기는
        /// 이 반환값으로 "API를 호출했지만 프리셋이 없어 화면에는 아무것도 없었던 경우"를
        /// 성공으로 잘못 집계하지 않는다.
        /// </summary>
        public bool TryPlayUnitHit(UnitType type, Vector3 pos)
        {
            EffectPreset preset = _unitConfig?.GetHit(type);
            if (preset == null || preset.VfxPrefab == null) return false;
            Play(preset, pos, Quaternion.identity);
            return true;
        }

        /// <summary>피격 VFX 프리팹이 실제로 배선되어 있는지 재생 전에 확인한다.</summary>
        public bool CanPlayUnitHit(UnitType type)
        {
            EffectPreset preset = _unitConfig?.GetHit(type);
            return preset != null && preset.VfxPrefab != null;
        }

        /// <summary>
        /// 건물 파괴 이펙트 재생.
        /// </summary>
        /// <param name="type">파괴된 건물의 타입.</param>
        /// <param name="pos">재생할 월드 좌표.</param>
        public void PlayBuildingDestroy(BuildingType type, Vector3 pos)
        {
            // 건물 파괴 VFX는 방향성이 없으므로 회전 없이(identity) 재생.
            Play(_buildingConfig?.GetDestroy(type), pos, Quaternion.identity);
        }

        /// <summary>
        /// 건물 업그레이드 이펙트 재생.
        /// </summary>
        /// <param name="type">업그레이드된 건물의 타입.</param>
        /// <param name="pos">재생할 월드 좌표.</param>
        public void PlayBuildingUpgrade(BuildingType type, Vector3 pos)
        {
            // 건물 업그레이드 VFX는 방향성이 없으므로 회전 없이(identity) 재생.
            Play(_buildingConfig?.GetUpgrade(type), pos, Quaternion.identity);
        }

        // (옛 PlayBuildingAttack은 호출처가 없어 2026-11-03 타워 공격 표현 개편에서 삭제 — 타워 발사 이펙트는
        //  PlayAttackEffect(즉발 타워 스냅샷)와 PlayServerTowerLaunchCue(투사체 타워 발사 기록) 두 경로만 낸다.)

        // ====================================================================
        // [2026-11-03 지원 스킬 커밋 4] 스킬 발동 VFX
        //   SkillActivationVfxPresenter가 발동 표현 이벤트(확정 · 수신)를 받으면 이 메서드로 재생한다.
        //   프리팹 · 반경은 스킬 데이터(SkillDefinition 자산)에 있다 — EffectPreset/Config를 거치지 않는다(Plan P1).
        //   피해 · HP와 무관한 화면 표현 전용이다.
        // ====================================================================

        /// <summary>
        /// 스킬 발동 VFX를 화면 좌표에 1회 재생한다(회전 없음 · 루트 균일 배율).
        /// 프리팹이 원형(포격 착탄 링 등)이라 회전은 항등이다. 오프셋 · 전진 이동도 쓰지 않는다.
        /// 스킬 SFX는 아직 없다(Plan Q5 ① — 효과음을 받으면 이 호출 바로 아래에서 짝으로 부른다, 사운드 규칙 15).
        /// </summary>
        /// <param name="prefab">재생할 VFX 프리팹(스킬 데이터의 발동 VFX). null이면 아무것도 하지 않고 false.</param>
        /// <param name="viewPosition">재생 위치(화면 좌표 — 호출 측이 ViewConverter.ToView로 변환한 값).</param>
        /// <param name="uniformScale">루트에 곱할 균일 배율(X · Y · Z 같은 값). <see cref="ComputeSkillVfxScale"/>로 구한다.</param>
        /// <returns>프리팹이 있어 재생했으면 true.</returns>
        public bool PlaySkillActivationVfx(GameObject prefab, Vector3 viewPosition, float uniformScale)
        {
            if (prefab == null) return false;
            // 잘못된 배율(0 이하 · NaN · 무한대)이면 원본 크기로 재생한다 — 안 보이는 것보다 낫다.
            if (!(uniformScale > 0f) || float.IsInfinity(uniformScale)) uniformScale = 1f;

            VfxPoolItem item = GetOrCreateVfx(prefab);
            // VfxPoolItem.Play는 루트 localScale = 프리팹 원본 스케일 × 배율로 매번 다시 세팅한다(풀 재사용 잔여 없음).
            //   포격 프리팹의 파티클은 scalingMode = Hierarchy라 루트 배율이 파티클 크기 · 위치에 함께 먹는다(Research 4-1).
            item.Play(
                viewPosition,
                Quaternion.identity,
                Vector3.zero,
                Vector3.zero,
                Vector3.one * uniformScale,
                0f,
                0f);
            return true;
        }

        /// <summary>
        /// 스킬 VFX 배율 = 판정 반경 ÷ VFX 기준 반경(프리팹이 만들어진 반경).
        /// 기준 반경이 0 이하(또는 NaN)면 1. 판정 반경이 0 이하(또는 NaN)여도 1(지점 피해가 없는 스킬 방어).
        /// 예) 포격: 반경 2.0 ÷ 기준 2.0 = 1.0(원본 크기). 반경을 3.0으로 바꾸면 1.5배로 커진다.
        /// </summary>
        /// <param name="radius">스킬 판정 반경(월드 단위).</param>
        /// <param name="referenceRadius">VFX 기준 반경(월드 단위).</param>
        /// <returns>루트에 곱할 균일 배율(항상 0보다 큼).</returns>
        public static float ComputeSkillVfxScale(float radius, float referenceRadius)
        {
            if (!(referenceRadius > 0f)) return 1f;
            if (!(radius > 0f)) return 1f;
            float scale = radius / referenceRadius;
            return float.IsInfinity(scale) ? 1f : scale;
        }

        // ====================================================================
        // [2026-11-17 지원 스킬 2-L 공습 Task L-5] 공습 VFX(직선 경고 · 폭격 1회분) — 회전 · 축별 배율 재생
        //   위 PlaySkillActivationVfx는 "회전 없음 · 균일 배율"이라 원형 이펙트(포격 · EMP)에만 맞는다.
        //   공습은 직선 방향으로 돌리고 길이 방향만 늘여야 해서 회전 · 축별(벡터) 배율을 받는 메서드를 따로 덧붙였다.
        //   기존 메서드는 그대로다(포격 · EMP 재생 경로 무변경 — Plan 최상단 표 「EffectManager」 행).
        //   VfxPoolItem.Play가 이미 회전 · 벡터 배율을 받으므로 그대로 넘기기만 한다(Research 11절).
        // ====================================================================

        /// <summary>
        /// 스킬 VFX를 화면 좌표 · 회전 · 축별 배율로 1회 재생한다(공습 직선 경고 · 폭격 1회분 — 2026-11-17 L-5).
        /// 루트 localScale = 프리팹 원본 스케일 × scaleMultiplier(축마다 곱). 오프셋 · 전진 이동은 쓰지 않는다.
        /// </summary>
        /// <param name="prefab">재생할 VFX 프리팹. null이면 아무것도 하지 않고 false.</param>
        /// <param name="viewPosition">재생 위치(화면 좌표 — 호출 측이 ViewConverter.ToView로 바꾼 값, 지면 높이 포함).</param>
        /// <param name="viewRotation">재생 회전(화면 기준). 프리팹의 앞(로컬 +Z)이 이 회전의 앞을 본다.</param>
        /// <param name="scaleMultiplier">축별 배율(X = 옆, Y = 높이, Z = 길이 방향). 0 이하 · NaN · 무한대인 축은 1로 고쳐 재생한다.</param>
        /// <returns>프리팹이 있어 재생했으면 true.</returns>
        public bool PlaySkillVfxOriented(GameObject prefab, Vector3 viewPosition, Quaternion viewRotation, Vector3 scaleMultiplier)
        {
            if (prefab == null) return false;
            // 잘못된 축 배율은 1로 — 한 축이 0이면 이펙트가 납작하게 사라지고, NaN이면 Transform이 깨진다(안 보이는 것보다 원본 크기가 낫다).
            scaleMultiplier = new Vector3(
                SanitizeAxisScale(scaleMultiplier.x),
                SanitizeAxisScale(scaleMultiplier.y),
                SanitizeAxisScale(scaleMultiplier.z));

            VfxPoolItem item = GetOrCreateVfx(prefab);
            if (item == null) return false;
            // VfxPoolItem.Play는 위치 · 회전 · localScale(= 원본 × 배율)을 매번 다시 세팅한다(풀 재사용 잔여 없음).
            item.Play(
                viewPosition,
                viewRotation,
                Vector3.zero,
                Vector3.zero,
                scaleMultiplier,
                0f,
                0f);
            return true;
        }

        // 축 배율 하나를 검사한다 — 0보다 크고 유한하면 그대로, 아니면 1.
        private static float SanitizeAxisScale(float v)
        {
            return v > 0f && !float.IsInfinity(v) ? v : 1f;
        }

        // ====================================================================
        // [2026-11-18 지원 스킬 2-D 메테오 Task — Plan P-4 · P-5 · P-15 · U-6 · U-10] 착탄 예약 연출(예고 · 떨어지는 몸체)
        //   SkillActivationVfxPresenter(메테오 부분 — SkillActivationVfxPresenter.Meteor.cs)가 부른다.
        //   위 PlaySkillActivationVfx(원형 1회 재생)는 그대로 두고, 「재생 속도」를 받는 판과 「반복 몸체 이동」 시작 · 정지를 덧붙였다.
        //   착탄 폭발(1회)은 기존 PlaySkillActivationVfx를 그대로 쓴다. 피해 · 화상 판정과 무관한 화면 표현 전용이다.
        // ====================================================================

        /// <summary>
        /// 스킬 발동 VFX를 1회 재생하되 파티클 재생 속도에 배율을 곱한다(메테오 예고 — 기준 시간 ÷ 착탄 지연, U-10).
        /// 위치 · 회전 · 크기 규칙은 PlaySkillActivationVfx와 같다(회전 없음 · 루트 균일 배율). 바꾼 속도는 풀 반환 때 원래대로 돌아간다.
        /// </summary>
        /// <param name="prefab">재생할 VFX 프리팹. null이면 아무것도 하지 않고 false.</param>
        /// <param name="viewPosition">재생 위치(화면 좌표, 지면 높이 포함).</param>
        /// <param name="uniformScale">루트 균일 배율(ComputeSkillVfxScale). 0 이하 · NaN · 무한대면 1.</param>
        /// <param name="playbackSpeed">재생 속도 배율(1이면 원래 속도). 0 이하 · NaN · 무한대면 1.</param>
        /// <param name="appliedSpeed">실제로 적용된 배율(바꾸지 않았으면 1) — 진단 로그용.</param>
        /// <returns>프리팹이 있어 재생했으면 true.</returns>
        public bool PlaySkillActivationVfx(GameObject prefab, Vector3 viewPosition, float uniformScale, float playbackSpeed,
                                           out float appliedSpeed)
        {
            appliedSpeed = 1f;
            if (prefab == null) return false;
            if (!(uniformScale > 0f) || float.IsInfinity(uniformScale)) uniformScale = 1f;

            VfxPoolItem item = GetOrCreateVfx(prefab);
            if (item == null) return false;
            item.Play(viewPosition, Quaternion.identity, Vector3.zero, Vector3.zero, Vector3.one * uniformScale, 0f, 0f);
            // Play "뒤에" 속도를 바꾼다(Play가 시작할 때 이전 재생의 속도를 먼저 되돌린다 — VfxPoolItem.PlaybackSpeed.cs).
            item.SetPlaybackSpeed(playbackSpeed);
            appliedSpeed = item.PlaybackSpeedMultiplier;
            return true;
        }

        /// <summary>
        /// 반복(Looping) VFX를 출발점에서 도착점까지 duration초 동안 곧게(선형) 옮기며 재생하고 확인 번호(lease)를 돌려준다(메테오 몸체).
        /// 회전 = 앞(로컬 +Z)이 이동 방향을 본 뒤 eulerOffset만큼 더 돈다. 크기 = 프리팹 원본(루트 배율 1 — 상위 결정 28).
        /// 정지는 부르는 쪽이 착탄 시각에 StopSkillTravelLoopVfx로 하고, 그걸 못 하면 safetySeconds 뒤 항목이 스스로 꼬리 정지한다(R-6).
        /// 항목은 VFX 컨테이너 아래에 둔다(다른 상태 VFX와 같다).
        /// </summary>
        /// <param name="prefab">몸체 프리팹(「상태 이펙트 계약」 — 모든 파티클 Looping ON · Stop Action None).</param>
        /// <param name="startView">출발 위치(화면 좌표).</param>
        /// <param name="endView">도착 위치(화면 좌표 — 착탄 지점 + 지면 높이).</param>
        /// <param name="eulerOffset">회전 보정(도).</param>
        /// <param name="duration">이동 시간(초 — 착탄 지연). 0 이하면 시작하지 않는다.</param>
        /// <param name="safetySeconds">안전 마감까지의 시간(초 — 착탄 지연 + 0.5). 0 이하면 마감을 걸지 않는다.</param>
        /// <param name="deadlineTag">안전 마감 진단 줄 꼬리표(예: "Seq=3").</param>
        /// <param name="lease">시작한 재생의 확인 번호. 시작하지 못했으면 0.</param>
        /// <param name="failReason">시작하지 못한 이유(성공이면 null). NoPrefab · LoopContract · ZeroTravel · NotStarted.</param>
        /// <returns>시작한 풀 항목. 시작하지 못했으면 null.</returns>
        public VfxPoolItem StartSkillTravelLoopVfx(GameObject prefab, Vector3 startView, Vector3 endView, Vector3 eulerOffset,
                                                   float duration, float safetySeconds, string deadlineTag,
                                                   out ulong lease, out string failReason)
        {
            lease = 0;
            failReason = null;
            if (prefab == null) { failReason = "NoPrefab"; return null; }
            // 반복 재생 계약 — 유닛 상태 VFX · 구역 VFX와 같은 검사 함수(기준 한 곳, 결과는 프리팹별 캐시).
            if (!IsUnitBuffLoopContractSatisfied(prefab)) { failReason = "LoopContract"; return null; }
            Vector3 travel = endView - startView;
            float distance = travel.magnitude;
            if (!(duration > 0f) || float.IsInfinity(duration) || !(distance > 0.0001f) || float.IsInfinity(distance))
            {
                failReason = "ZeroTravel";
                return null;
            }

            VfxPoolItem item = GetOrCreateVfx(prefab);
            if (item == null) { failReason = "NotStarted"; return null; }

            // 앞(+Z)이 이동 방향을 보는 회전. Play의 전진 이동은 이 회전의 앞 방향으로 distance만큼 duration초 동안 곧게 옮긴다
            //   (VfxPoolItem.UpdateForwardTravel — 회전 보정 eulerOffset은 모양만 돌리고 이동 방향에는 섞이지 않는다).
            Quaternion facing = Quaternion.LookRotation(travel / distance, Vector3.up);
            item.Play(startView, facing, Vector3.zero, eulerOffset, Vector3.one, distance, duration);

            // Play 뒤에 상태 루프로 표시하고 확인 번호를 받는다(순서 규칙 — VfxPoolItem.StatusLoop.cs).
            lease = item.BeginStatusLoop();
            if (lease == 0)
            {
                item.Return();
                failReason = "NotStarted";
                return null;
            }
            if (safetySeconds > 0f) item.SetStatusLoopDeadline(lease, safetySeconds, deadlineTag);
            return item;
        }

        /// <summary>
        /// 반복 몸체 VFX를 멈춘다. 확인 번호가 맞을 때만 멈춘다(이미 풀로 돌아가 다른 재생에 쓰이는 항목은 건드리지 않는다).
        /// </summary>
        /// <param name="item">StartSkillTravelLoopVfx가 돌려준 풀 항목(파괴됐으면 아무 일도 하지 않는다).</param>
        /// <param name="lease">StartSkillTravelLoopVfx가 돌려준 확인 번호.</param>
        /// <param name="immediate">true = 즉시 정지(재초기화 · 파괴). false = 꼬리 정지(착탄 · 경기 종료).</param>
        /// <returns>실제로 멈췄으면 true.</returns>
        public bool StopSkillTravelLoopVfx(VfxPoolItem item, ulong lease, bool immediate)
        {
            if (item == null) return false;
            return item.StopStatusLoop(lease, immediate);
        }

        // ====================================================================
        // [2026-11-04 EMP Task 커밋 3] 방어탑 상태 VFX(무력화 V6) — 시작 · 정지
        //   TowerDisableVfxPresenter가 무력화 표현 이벤트(확정 · 수신)를 받으면 탑마다 이 메서드로 시작하고,
        //   지속 시간이 끝나거나(꼬리 정지) 탑이 사라지면(즉시 정지) 아래 정지 메서드를 부른다.
        //   프리셋은 BuildingEffectConfig._towerDisabledPresets(종족 한 줄씩)에 있다.
        //   지금까지 건물 VFX는 1회성(파괴 · 업그레이드)뿐이었다 — 이것이 첫 "건물 지속 VFX" 경로다.
        //   탑 공격 판정과 무관한 화면 표현 전용이다. EMP SFX는 없다(사용자 결정 Q7).
        // ====================================================================

        /// <summary>
        /// 이 종족 방어탑 위에 무력화 상태 VFX(반복 재생)를 시작하고 확인 번호(lease)를 돌려준다.
        /// 위치 = 탑 위치 + 프리셋 높이 보정(Y만), 회전 = 항등, 크기 = 프리팹 원본 × 프리셋 배율.
        /// 항목은 VFX 컨테이너 아래에 둔다(탑의 자식으로 붙이지 않는다 — 탑 파괴 때 함께 파괴되지 않도록).
        /// </summary>
        /// <param name="race">방어탑 종족(프리셋 줄 선택).</param>
        /// <param name="towerViewPosition">탑 위치(이 화면 좌표 — 탑 GameObject 위치를 그대로 넘긴다. 빨강 화면 변환이 이미 끝난 값).</param>
        /// <param name="lease">시작한 재생의 확인 번호. 시작하지 못했으면 0.</param>
        /// <returns>시작한 풀 항목. 프리셋 · 프리팹이 비어 있으면 null(재생 없음 — 다른 종족으로 대체하지 않는다).</returns>
        public VfxPoolItem StartTowerStatusVfx(RaceId race, Vector3 towerViewPosition, out ulong lease)
        {
            lease = 0;
            EffectPreset preset = _buildingConfig?.GetTowerDisabled(race);
            if (preset == null || preset.VfxPrefab == null) return null;

            VfxPoolItem item = GetOrCreateVfx(preset.VfxPrefab);
            if (item == null) return null;

            // 위치 보정은 높이(Y)만 쓴다 — 상대 인간 대포탑은 Y축 180° 회전돼 있어 X · Z 보정은 모델과 어긋난다
            //   (「방어 타워 시스템」 규칙 11 · 위험 R-6). 회전도 항등이라 Play의 "회전 × 보정"은 보정 그대로다.
            //   프리셋의 회전 보정 · 전진 이동은 쓰지 않는다(상태 VFX는 탑 위에 가만히 있는 원형 이펙트다).
            Vector3 heightOnly = new Vector3(0f, preset.LocalPositionOffset.y, 0f);
            item.Play(
                towerViewPosition,
                Quaternion.identity,
                heightOnly,
                Vector3.zero,
                preset.ScaleMultiplier,
                0f,
                0f);

            // Play 뒤에 상태 루프로 표시하고 확인 번호를 받는다(순서 규칙 — VfxPoolItem.StatusLoop.cs).
            lease = item.BeginStatusLoop();
            if (lease == 0)
            {
                // 재생이 시작되지 않은 비정상 상황 — 반복 재생이 원점에 남지 않게 즉시 지우고 돌려보낸다.
                item.Return();
                return null;
            }
            return item;
        }

        /// <summary>
        /// 방어탑 상태 VFX를 멈춘다. 확인 번호가 맞을 때만 멈춘다(이미 풀로 돌아가 다른 재생에 쓰이는 항목은 건드리지 않는다).
        /// </summary>
        /// <param name="item">StartTowerStatusVfx가 돌려준 풀 항목(파괴됐으면 아무 일도 하지 않는다).</param>
        /// <param name="lease">StartTowerStatusVfx가 돌려준 확인 번호.</param>
        /// <param name="immediate">
        /// true = 즉시 정지(남은 입자까지 지움 — 탑 파괴 · 철거, 사용자 결정 Q4).
        /// false = 꼬리 정지(새 입자만 멈춤 — 입자 최대 수명 0.8초 안에 사라지고 스스로 풀에 반환. 무력화 끝 · 경기 종료).
        /// </param>
        /// <returns>실제로 멈췄으면 true.</returns>
        public bool StopTowerStatusVfx(VfxPoolItem item, ulong lease, bool immediate)
        {
            // Unity 오브젝트는 파괴되면 == null 이 참이 된다(씬 정리 중 늦은 정지 방어).
            if (item == null) return false;
            return item.StopStatusLoop(lease, immediate);
        }

        // ====================================================================
        // [2026-11-10 강화 상태 VFX — 지원 스킬 1차 강화 Task 구현 단위 ②] 유닛 상태 VFX(강화 스킬) — 시작 · 정지
        //   UnitBuffVfxPresenter가 강화 스킬 발동 표현(확정 · 수신)을 받으면 대상 유닛마다 이 메서드로 시작하고,
        //   매 프레임 VfxPoolItem.FollowStatusLoop로 몸을 따라가게 하며, 효과가 끝나면 꼬리 정지 · 유닛이 죽으면 즉시 정지한다.
        //   프리팹 · 크기 배율 · 위치 보정은 스킬 데이터(SkillDefinition 자산 → SkillData)에 있다 — EffectPreset을 거치지 않는다
        //   (스킬 데이터는 Application 타입이라 Presentation의 EffectPreset을 참조할 수 없다 — 레이어 규칙).
        //   크기 · 발밑 보정은 화상 · 독 · 힐과 같은 유닛 크기 표(UnitEffectConfig 「상태 이펙트 크기 맞춤」)를 쓴다.
        //   서버 판정 · 피해 · HP와 무관한 화면 표현 전용이다. 스킬 SFX는 없다(경로 없음 — 포격 · EMP와 같음).
        // ====================================================================

        // 프리팹별 「상태 이펙트 계약」 검사 결과 캐시(같은 프리팹을 매번 GetComponentsInChildren 하지 않게 — 할당 방지).
        //   true = 통과, false = 위반(재생 거부). 프리팹은 런타임에 바뀌지 않으므로 처음 1번만 검사한다.
        private readonly Dictionary<GameObject, bool> _unitBuffLoopContract = new Dictionary<GameObject, bool>();

        // 이 매니저가 지금까지 새로 만든(Instantiate) VFX 인스턴스 수. 풀에서 꺼낸 것이 아니라 "새로 만든" 것을 셀 때만 쓴다
        //   (강화 상태 VFX 진단 L15 「PoolCreated」 — 첫 발동 멈칫의 근거). 동작에는 쓰지 않는다.
        private int _vfxInstancesCreated;

        /// <summary>
        /// 강화 상태 VFX 프리팹이 「상태 이펙트 계약」을 지키는지 검사한다(결과는 프리팹별로 캐시).
        /// </summary>
        /// <param name="prefab">검사할 프리팹.</param>
        /// <returns>계약을 지키면 true.</returns>
        public bool IsUnitBuffLoopContractSatisfied(GameObject prefab)
        {
            if (prefab == null) return false;
            if (_unitBuffLoopContract.TryGetValue(prefab, out bool cached)) return cached;
            bool ok = CheckUnitBuffLoopContract(prefab);
            _unitBuffLoopContract[prefab] = ok;
            return ok;
        }

        /// <summary>
        /// 「상태 이펙트 계약」 실제 검사(캐시 없음 — VFXSFXGuide 「코드 계약」 1). Editor 자가 검증도 같은 함수를 부른다(기준 한 곳).
        /// 파티클 시스템이 1개 이상이고, 모두 Looping ON · Stop Action None이어야 한다.
        /// (Looping이 꺼져 있으면 효과가 끝나기 전에 저절로 사라지고, Stop Action이 Destroy/Disable이면 풀 항목이 망가진다.)
        /// </summary>
        /// <param name="prefab">검사할 프리팹.</param>
        /// <returns>계약을 지키면 true.</returns>
        public static bool CheckUnitBuffLoopContract(GameObject prefab)
        {
            if (prefab == null) return false;
            ParticleSystem[] systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            if (systems.Length == 0) return false;
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                if (!main.loop || main.stopAction != ParticleSystemStopAction.None) return false;
            }
            return true;
        }

        /// <summary>
        /// 대상 유닛 몸에 강화 상태 VFX(반복 재생)를 시작하고 확인 번호(lease)를 돌려준다.
        /// 크기 = 프리팹 원본 × scaleMultiplier × 유닛 크기 표 균등 배율, 위치 = 몸 발밑 + 몸 회전 × (localOffset + 크기 표 발밑 보정).
        /// 항목은 VFX 컨테이너 아래에 둔다(유닛의 자식으로 붙이지 않는다 — 유닛 파괴 때 풀 항목이 함께 파괴되지 않도록).
        /// </summary>
        /// <param name="prefab">스킬 데이터의 강화 상태 VFX 프리팹.</param>
        /// <param name="pose">대상 유닛의 보이는 몸(Visual Root) Transform — 부르기 직전에 ProjectNow()로 바로잡은 것.</param>
        /// <param name="recipientType">대상 유닛 타입(크기 표 조회). 표에 없으면 배율 1 · 보정 0.</param>
        /// <param name="scaleMultiplier">스킬 데이터의 크기 배율(SkillData가 이미 0 이하 · NaN을 1로 고친 값).</param>
        /// <param name="localOffset">스킬 데이터의 위치 보정(몸 회전 기준 로컬).</param>
        /// <param name="lease">시작한 재생의 확인 번호. 시작하지 못했으면 0.</param>
        /// <param name="fitFound">크기 표에 이 유닛 줄이 있었는가(진단 FitMissing 계수용).</param>
        /// <param name="createdNew">풀에 남은 항목이 없어 새로 만들었는가(진단 PoolCreated 계수용).</param>
        /// <param name="failReason">시작하지 못한 이유(성공이면 null). NoPrefab · NoPose · LoopContract · NotStarted.</param>
        /// <returns>시작한 풀 항목. 시작하지 못했으면 null.</returns>
        public VfxPoolItem StartUnitBuffVfx(GameObject prefab, Transform pose, UnitType recipientType,
            float scaleMultiplier, Vector3 localOffset,
            out ulong lease, out bool fitFound, out bool createdNew, out string failReason)
        {
            lease = 0;
            fitFound = false;
            createdNew = false;
            failReason = null;
            if (prefab == null) { failReason = "NoPrefab"; return null; }
            if (pose == null) { failReason = "NoPose"; return null; }
            // 계약 위반 프리팹은 재생 전에 거부한다(화상 · 독 · 힐과 같은 원칙 — 잘못 만든 프리팹은 아예 재생하지 않는다).
            if (!IsUnitBuffLoopContractSatisfied(prefab)) { failReason = "LoopContract"; return null; }

            int createdBefore = _vfxInstancesCreated;
            VfxPoolItem item = GetOrCreateVfx(prefab);
            createdNew = _vfxInstancesCreated != createdBefore;
            if (item == null) { failReason = "NotStarted"; return null; }

            // 크기 표는 재생 시작 때 1번만 읽는다(매 프레임 재지 않는다 — 화상 · 독과 같은 D-1 원칙, Host · Client 같은 값).
            fitFound = _unitConfig != null && _unitConfig.TryGetRecipientFit(recipientType, out _);
            RecipientFit fit = ResolveRecipientFit(recipientType);
            Vector3 offset = localOffset + fit.SafeFootOffset;
            float scale = scaleMultiplier * fit.UniformScale;
            if (!(scale > 0f) || float.IsInfinity(scale)) scale = 1f; // 잘못된 배율이면 원본 크기(안 보이는 것보다 낫다).

            // 첫 자리 = 몸 발밑 + 몸 회전 × 보정. 회전 보정 · 전진 이동은 쓰지 않는다.
            item.Play(pose.position, pose.rotation, offset, Vector3.zero, Vector3.one * scale, 0f, 0f);

            // Play 뒤에 상태 루프로 표시하고 확인 번호를 받는다(순서 규칙 — VfxPoolItem.StatusLoop.cs).
            lease = item.BeginStatusLoop();
            if (lease == 0)
            {
                // 재생이 시작되지 않은 비정상 상황 — 반복 재생이 원점에 남지 않게 즉시 돌려보낸다(EMP 탑 VFX와 같은 처리).
                item.Return();
                failReason = "NotStarted";
                return null;
            }
            item.SetStatusLoopFollowOffset(lease, offset);
            return item;
        }

        /// <summary>
        /// 강화 상태 VFX를 멈춘다. 확인 번호가 맞을 때만 멈춘다(이미 풀로 돌아가 다른 재생에 쓰이는 항목은 건드리지 않는다).
        /// </summary>
        /// <param name="item">StartUnitBuffVfx가 돌려준 풀 항목(파괴됐으면 아무 일도 하지 않는다).</param>
        /// <param name="lease">StartUnitBuffVfx가 돌려준 확인 번호.</param>
        /// <param name="immediate">true = 즉시 정지(입자까지 지움 — 유닛 사망 · 재경기). false = 꼬리 정지(효과 끝 · 경기 종료).</param>
        /// <returns>실제로 멈췄으면 true.</returns>
        public bool StopUnitBuffVfx(VfxPoolItem item, ulong lease, bool immediate)
        {
            if (item == null) return false;
            return item.StopStatusLoop(lease, immediate);
        }

        // ====================================================================
        // [2026-11-11 지속 상태 구역 Task 구현 단위 ③] 구역 VFX(서리 감옥 V3 · 수액 늪 V9 — 바닥에 깔리는 반복 이펙트) — 시작 · 정지
        //   SkillZoneVfxPresenter가 구역 스킬 발동 표현(확정 · 수신)을 받으면 조준 지점에 이 메서드로 시작하고,
        //   구역 지속 시간이 끝나거나 경기가 끝나면 꼬리 정지, 재경기면 즉시 정지한다(사용자 결정 Z-8).
        //   방어탑 상태 VFX(StartTowerStatusVfx)와 같은 "Play → BeginStatusLoop → 확인 번호" 순서다. 위치는 따라가지 않는다(바닥 고정).
        //   프리팹은 스킬 데이터(SkillDefinition 「구역 VFX」 칸)에 있다. 크기 = 반경 ÷ 기준 반경(ComputeSkillVfxScale — 발동 VFX와 같다).
        //   구역 효과 판정과 무관한 화면 표현 전용이다.
        // ====================================================================

        /// <summary>
        /// 조준 지점 바닥에 구역 VFX(반복 재생)를 시작하고 확인 번호(lease)를 돌려준다.
        /// 회전 = 항등(원형 바닥 이펙트), 크기 = 프리팹 원본 × uniformScale. 항목은 VFX 컨테이너 아래에 둔다.
        /// </summary>
        /// <param name="prefab">스킬 데이터의 구역 VFX 프리팹.</param>
        /// <param name="viewPosition">재생 위치(이 화면 좌표 — 호출 측이 ViewConverter.ToView + 지면 높이를 더한 값).</param>
        /// <param name="uniformScale">루트 균일 배율(ComputeSkillVfxScale). 0 이하 · NaN · 무한대면 1.</param>
        /// <param name="lease">시작한 재생의 확인 번호. 시작하지 못했으면 0.</param>
        /// <param name="failReason">시작하지 못한 이유(성공이면 null). NoPrefab · LoopContract · NotStarted.</param>
        /// <returns>시작한 풀 항목. 시작하지 못했으면 null.</returns>
        public VfxPoolItem StartSkillZoneVfx(GameObject prefab, Vector3 viewPosition, float uniformScale,
                                             out ulong lease, out string failReason)
        {
            lease = 0;
            failReason = null;
            if (prefab == null) { failReason = "NoPrefab"; return null; }
            // 반복 재생 계약(Looping ON · Stop Action None) — 유닛 상태 VFX와 같은 검사 함수(기준 한 곳, 결과는 프리팹별 캐시).
            if (!IsUnitBuffLoopContractSatisfied(prefab)) { failReason = "LoopContract"; return null; }
            if (!(uniformScale > 0f) || float.IsInfinity(uniformScale)) uniformScale = 1f;

            VfxPoolItem item = GetOrCreateVfx(prefab);
            if (item == null) { failReason = "NotStarted"; return null; }

            item.Play(viewPosition, Quaternion.identity, Vector3.zero, Vector3.zero, Vector3.one * uniformScale, 0f, 0f);

            // Play 뒤에 상태 루프로 표시하고 확인 번호를 받는다(순서 규칙 — VfxPoolItem.StatusLoop.cs).
            lease = item.BeginStatusLoop();
            if (lease == 0)
            {
                // 재생이 시작되지 않은 비정상 상황 — 반복 재생이 남지 않게 즉시 돌려보낸다(탑 상태 VFX와 같은 처리).
                item.Return();
                failReason = "NotStarted";
                return null;
            }
            return item;
        }

        /// <summary>
        /// 구역 VFX를 멈춘다. 확인 번호가 맞을 때만 멈춘다(이미 풀로 돌아가 다른 재생에 쓰이는 항목은 건드리지 않는다).
        /// </summary>
        /// <param name="item">StartSkillZoneVfx가 돌려준 풀 항목(파괴됐으면 아무 일도 하지 않는다).</param>
        /// <param name="lease">StartSkillZoneVfx가 돌려준 확인 번호.</param>
        /// <param name="immediate">true = 즉시 정지(재경기 · 파괴). false = 꼬리 정지(구역 끝 · 경기 종료).</param>
        /// <returns>실제로 멈췄으면 true.</returns>
        public bool StopSkillZoneVfx(VfxPoolItem item, ulong lease, bool immediate)
        {
            if (item == null) return false;
            return item.StopStatusLoop(lease, immediate);
        }

        // ====================================================================
        // [2026-11-16 지원 스킬 새 상태 Task 단계 C] 일반 건물 상태 VFX(신목의 각성 건물 쉴드 등) — 시작 · 정지
        //   BuildingStatusVfxPresenter가 건물 대상 효과가 있는 스킬의 발동 표현(확정 · 수신)을 받으면 대상 건물마다 이 메서드로 시작하고,
        //   효과 시간 끝 · 경기 종료면 꼬리 정지, 쉴드 깨짐 · 파괴 · 업그레이드 · 재경기면 즉시 정지한다(Plan 6-1-3).
        //   EMP 탑 무력화 VFX(StartTowerStatusVfx)와 같은 "Play → BeginStatusLoop → 확인 번호" 순서 · 같은 높이 보정(Y만) 규칙이지만,
        //   프리팹 · 배율은 종족 프리셋이 아니라 스킬 데이터(「건물 상태 VFX」 칸)에서 온다 — 탑 장치와 분리(EMP 판정과 얽히지 않게).
        //   건물은 움직이지 않으므로 따라가기는 없다. 효과 판정과 무관한 화면 표현 전용이다.
        // ====================================================================

        /// <summary>
        /// 건물 위에 건물 상태 VFX(반복 재생)를 시작하고 확인 번호(lease)를 돌려준다.
        /// 위치 = 건물 위치 + 높이 보정(Y만), 회전 = 항등, 크기 = 프리팹 원본 × uniformScale. 항목은 VFX 컨테이너 아래에 둔다
        /// (건물의 자식으로 붙이지 않는다 — 건물 파괴 · 업그레이드 때 풀 항목이 함께 파괴되지 않게).
        /// </summary>
        /// <param name="prefab">스킬 데이터의 건물 상태 VFX 프리팹.</param>
        /// <param name="buildingViewPosition">건물 위치(이 화면 좌표 — 건물 GameObject 위치. 빨강 화면 변환이 이미 끝난 값).</param>
        /// <param name="uniformScale">루트 균일 배율(스킬 데이터 — 0 이하 · NaN · 무한대면 1).</param>
        /// <param name="offsetY">높이 보정(월드 단위, Y만).</param>
        /// <param name="lease">시작한 재생의 확인 번호. 시작하지 못했으면 0.</param>
        /// <param name="createdNew">풀에 남은 항목이 없어 새로 만들었는가(진단 PoolCreated용).</param>
        /// <param name="failReason">시작하지 못한 이유(성공이면 null). NoPrefab · LoopContract · NotStarted.</param>
        /// <returns>시작한 풀 항목. 시작하지 못했으면 null.</returns>
        public VfxPoolItem StartBuildingStatusVfx(GameObject prefab, Vector3 buildingViewPosition, float uniformScale, float offsetY,
                                                  out ulong lease, out bool createdNew, out string failReason)
        {
            lease = 0;
            createdNew = false;
            failReason = null;
            if (prefab == null) { failReason = "NoPrefab"; return null; }
            // 반복 재생 계약(Looping ON · Stop Action None) — 유닛 상태 VFX와 같은 검사 함수(기준 한 곳, 결과는 프리팹별 캐시).
            if (!IsUnitBuffLoopContractSatisfied(prefab)) { failReason = "LoopContract"; return null; }
            if (!(uniformScale > 0f) || float.IsInfinity(uniformScale)) uniformScale = 1f;
            if (float.IsNaN(offsetY) || float.IsInfinity(offsetY)) offsetY = 0f;

            int createdBefore = _vfxInstancesCreated;
            VfxPoolItem item = GetOrCreateVfx(prefab);
            createdNew = _vfxInstancesCreated != createdBefore;
            if (item == null) { failReason = "NotStarted"; return null; }

            // 높이(Y)만 보정한다 — 회전이 항등이라 Play의 "회전 × 보정"은 보정 그대로다(EMP 탑 VFX와 같은 규칙).
            item.Play(buildingViewPosition, Quaternion.identity, new Vector3(0f, offsetY, 0f), Vector3.zero,
                      Vector3.one * uniformScale, 0f, 0f);

            // Play 뒤에 상태 루프로 표시하고 확인 번호를 받는다(순서 규칙 — VfxPoolItem.StatusLoop.cs).
            lease = item.BeginStatusLoop();
            if (lease == 0)
            {
                // 재생이 시작되지 않은 비정상 상황 — 반복 재생이 남지 않게 즉시 돌려보낸다(탑 상태 VFX와 같은 처리).
                item.Return();
                failReason = "NotStarted";
                return null;
            }
            return item;
        }

        /// <summary>
        /// 건물 상태 VFX를 멈춘다. 확인 번호가 맞을 때만 멈춘다(이미 풀로 돌아가 다른 재생에 쓰이는 항목은 건드리지 않는다).
        /// </summary>
        /// <param name="item">StartBuildingStatusVfx가 돌려준 풀 항목(파괴됐으면 아무 일도 하지 않는다).</param>
        /// <param name="lease">StartBuildingStatusVfx가 돌려준 확인 번호.</param>
        /// <param name="immediate">true = 즉시 정지(입자까지 지움 — 깨짐 · 파괴 · 업그레이드 · 재경기). false = 꼬리 정지(효과 끝 · 경기 종료).</param>
        /// <returns>실제로 멈췄으면 true.</returns>
        public bool StopBuildingStatusVfx(VfxPoolItem item, ulong lease, bool immediate)
        {
            if (item == null) return false;
            return item.StopStatusLoop(lease, immediate);
        }

        public System.Func<double> AttackEffectClock = () => Time.timeAsDouble;
        /// <summary>
        /// 서버가 확정한 공격 표현 스냅샷(즉발 타워 발사 — Spirit RuneSpire 번개 등)을 이 화면에서 재생한다.
        /// 피해·HP와 무관한 화면 표현 전용이다.
        /// MushroomBomber 착탄은 이 스냅샷이 아니라 서버 투사체 기록(PlayServerProjectileImpact)이 재생한다.
        ///
        /// [2026-11-03 타워 공격 표현 개편] 재생 방법은 종족이 아니라 그 종족 타워의 「공격 프로필」(BuildingEffectConfig)의
        /// 공격 방식으로 고른다(Plan 3-3 (가)):
        ///   - 프로필 비어 있음 → 재생하지 않음. outcome = "TowerProfileEmpty"(실패로 세지 않는다)
        ///   - 번개(Beam)       → 기준점에서 발사 프리셋 재생 + 번개 길이 맞춤 · 원래 맞은 유닛 추적(정령 룬 첨탑)
        ///   - 지면 분출(GroundBurst) → 기준점(보통 공격 순간 대상 발밑)에 한 번 재생. 추적하지 않는다(초월 덩굴 타워).
        ///                        [2026-12-28] 받는 순간 잡아 둔 대상 종류를 알면 몸통이 넓은 유닛에서 크기를 키운다
        ///   - 투사체(Projectile) → 타워 위치에서 발사 프리셋 재생(서버 투사체 발사기가 연결되지 않은 경우에만 이 경로로 온다)
        /// </summary>
        /// <param name="s">서버 확정 스냅샷.</param>
        /// <param name="source">시작점(화면 좌표).</param>
        /// <param name="impact">공격 순간 대상 위치(화면 좌표).</param>
        /// <param name="outcome">진단 기록용 결과 문자열.</param>
        /// <param name="boltTarget">
        /// [2026-10-13 B] 번개 타워가 따라갈 "원래 맞은 유닛". 공격 방식이 번개(Beam)일 때만 쓰인다.
        /// default(해석 실패)면 추적 없이 공격 순간 위치까지 길이만 맞춘다. 다른 공격 방식은 무시한다.
        /// </param>
        /// <param name="boltUntrackedReason">boltTarget이 default인 이유(진단용). null 허용.</param>
        /// <param name="boltCapturedTargetType">
        /// [2026-11-10 F0 — runespire-bolt-death-endpoint Plan 3절] 스냅샷을 "받는 순간" 화면 쪽이 미리 알아 둔 대상 유닛 종류.
        /// 번개 고정 갈래(boltTarget에 대상 데이터가 없음 — 이미 죽음 · 오브젝트 없음)에서만 가슴 높이를 정하는 데 쓴다.
        /// null이면 종류를 모른다는 뜻이며, 그때는 예전처럼 0.6m 대체값을 쓴다. 추적 갈래(대상 데이터 있음)는 이 값을 보지 않는다.
        /// [2026-12-28 덩굴 탑 잔가시] 지면 분출(GroundBurst)도 이 값을 쓴다 — 큰 유닛에서 이펙트를 키우는 배율을 정한다. null이면 원래 크기다.
        /// </param>
        public bool PlayAttackEffect(Hexiege.Application.AttackEffectPresentation s, Vector3 source, Vector3 impact, out string outcome,
            TowerBoltTarget boltTarget = default, string boltUntrackedReason = null, UnitType? boltCapturedTargetType = null)
        {
            outcome = "InvalidSnapshotOrVisual";
            // [2026-11-10 [BOLT-END] 진단] 직전 재생의 번개 시작 기록이 이번 재생에 섞이지 않게 먼저 비운다.
            //   (아래 번개 분기를 타지 않으면 Started=false로 남는다 — 읽는 쪽이 "번개 시작 없음"으로 판단한다.)
            LastTowerBoltBegin = default;
            // 화면으로 발행되는 스냅샷은 Tower(타워 발사)뿐이다. MushroomImpact 값은 지속 피해 출처 기록 전용이라 여기 오지 않는다
            //   (UnitCombatUseCase.ExecuteAttack — 발행하지 않음). 혹시 오더라도 재생하지 않고 false로 돌려준다.
            if (!s.IsValid || s.Visual != Hexiege.Application.AttackEffectVisual.Tower) return false;
            // 설정 에셋 자체가 없으면 옛 코드와 같이 「설정된 프리셋 없음」 실패로 센다(빈 프로필과 구분).
            if (_buildingConfig == null) { outcome = "MissingConfiguredPreset"; return false; }
            // 이 종족 타워의 프로필이 비어 있으면(줄 없음 · 세 프리셋 모두 비어 있음) 공격 표현을 재생하지 않는다.
            //   다른 종족 프로필로 대체(fallback)하지 않는다. 진단 토큰은 TowerProfileEmpty(Plan 13절 A-12) —
            //   HitPresentationQueue는 이 토큰을 실패로 세지 않는다(옛 UnspecifiedTranscendence와 같은 취급).
            if (!_buildingConfig.TryGetTowerProfile(s.Race, out TowerAttackProfile profile)) { outcome = "TowerProfileEmpty"; return false; }
            // 프리셋은 있는데 공격 방식이 비어 있는(Unset) 줄은 「어떻게 재생할지 모르는」 설정 오류다 → 실패로 센다.
            if (profile.kind == TowerAttackKind.Unset) { outcome = "UnsetAttackKind"; return false; }
            EffectPreset preset = profile.launchPreset;
            if (preset?.VfxPrefab == null) { outcome = "MissingConfiguredPreset"; return false; }
            // 회전은 공격 방식과 무관하게 「타워 → 대상」 수평 방향이다(옛 코드와 같은 계산).
            Vector3 direction = impact - source; direction.y = 0f;
            var rotation = direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            var item = GetOrCreateVfx(preset.VfxPrefab);
            // 이전 발사별 재조회: var systems = item.GetComponentsInChildren<ParticleSystem>(true);
            var systems = item.GetTowerParticleSystems();
            if (systems.Length == 0) { outcome = "ParticleSystemUnavailable"; item.RejectTimedDamageAcquire(); return false; }
            foreach (var ps in systems) { var main = ps.main; main.stopAction = ParticleSystemStopAction.None; }
            // 재생 위치는 프로필의 기준점(anchor)으로 정한다: 타워 위치(번개 · 투사체) 또는 공격 순간 대상 발밑(지면 분출).
            //   지면 분출은 스냅샷 Impact에 한 번 놓고 끝이다 — 이후 대상의 화면 위치를 다시 읽지 않는다.
            Vector3 playAt = ResolveSnapshotAnchor(profile.anchor, source, impact);
            // [2026-12-28 덩굴 탑 잔가시] 지면 분출만: 몸통이 넓은 유닛이 가시를 가리지 않게 이펙트 전체를 키운다(1 ~ 1.75배).
            //   번개 · 투사체는 늘 1배라 예전과 같다. 피해 · 위치 · 시각은 바꾸지 않는 화면 표현 전용 값이다.
            float burstScale = profile.kind == TowerAttackKind.GroundBurst ? ResolveGroundBurstScale(boltCapturedTargetType) : 1f;
            item.Play(playAt, rotation,
                preset.LocalPositionOffset, preset.EulerRotationOffset, preset.ScaleMultiplier * burstScale, preset.ForwardTravelDistance, preset.ForwardTravelDuration);
            bool started = false; foreach (var ps in systems) started |= ps.isPlaying;
            outcome = started ? "AuthoritySnapshotStarted" : "PlaybackInactive";
            // [2026-12-28] 진단 기록(개발 빌드 · 에디터 전용 로그)에 어떤 유닛에게 몇 배로 나왔는지 덧붙인다.
            //   대상 종류를 모르면 덧붙이지 않는다 → 로그에 BurstScale이 없으면 「종류 모름 · 1배」라는 뜻이다.
            //   BurstRev는 이 기록의 버전이다(이펙트 크기 규칙을 바꾸면 올려서 옛 로그와 구분한다).
            if (profile.kind == TowerAttackKind.GroundBurst && boltCapturedTargetType.HasValue)
                outcome += System.FormattableString.Invariant($"; BurstRev=1; BurstScale={burstScale:0.00}; TargetType={boltCapturedTargetType.Value}");
            // [2026-10-13 B] 번개 타워만: 번개 길이를 실제 거리에 맞추고 원래 맞은 유닛을 끝점으로 추적한다.
            //   다른 공격 방식(투사체 · 지면 분출)은 이 분기를 타지 않는다.
            // [R2-2] 끝점 높이 = 맞은 유닛의 가슴 높이(UnitEffectConfig 크기 표의 키 × 비율, 표에 없으면 0.6m).
            //   대상 데이터를 모르면(해석 실패) 같은 대체값 0.6m를 쓴다. 화면 표현 전용 값이다.
            // 공격 방식이 번개면 번개. HitPresentationQueue가 「대상을 해석할지」 정할 때도 같은 판단
            //   (TowerAttackNeedsTargetTracking = 프로필 공격 방식 Beam)을 쓰므로 두 곳이 어긋나지 않는다(Plan 10절 K-1).
            //   번개 시작점 인자(source)는 옛 호출 그대로다.
            if (profile.kind == TowerAttackKind.Beam)
            {
                // [F0] 가슴 높이를 정하는 순서(초급자 설명):
                //   ① 추적 갈래 — 대상 데이터(boltTarget.Data)가 있으면 지금까지와 똑같이 그 유닛 종류로 표를 찾는다.
                //   ② 고정 갈래 — 대상 데이터가 없으면(이미 죽음 · 오브젝트 없음) "받는 순간 알아 둔 종류"로 표를 찾는다.
                //   ③ 그 종류도 모르면 0.6m 대체값(예전과 같다). 종류를 알아도 표에 그 유닛 줄이 없으면 0.6m(GetChestHeight 규칙).
                //   끝점의 "수평 위치"는 바꾸지 않는다 — 고정 갈래는 여전히 서버 스냅샷 Impact다(규칙 12 「추적 불가로 시작할 때」).
                UnitType? chestType = boltTarget.Data != null ? boltTarget.Data.Type : boltCapturedTargetType;
                float chestHeight = boltTarget.Data != null
                    ? ResolveBoltChestHeight(boltTarget.Data)
                    : ResolveCapturedBoltChestHeight(boltCapturedTargetType);
                string endpointState = item.BeginTowerBolt(s, source, impact, preset.LocalPositionOffset,
                    preset.EulerRotationOffset, boltTarget, boltUntrackedReason, chestHeight);
                outcome += "; Endpoint=" + endpointState;
                LastTowerBoltBegin = DescribeTowerBoltBegin(s, impact, boltTarget, endpointState, chestHeight, chestType);
            }
            // [2026-11-03 정리] 옛 주석 「Sound15: impact and tower SFX are unspecified, no additional sound fallback.」
            //   EffectManager는 오디오를 모른다(사운드 규칙 1). 타워 공격음은 이 메서드를 부르는 쪽
            //   (HitPresentationQueue.EmitAttackEffects)이 바로 아래 줄에서 짝으로 호출한다(사운드 규칙 15).
            //   착탄음은 지정되지 않았다.
            return started;
        }

        /// <summary>
        /// [2026-11-03 타워 공격 표현 개편] 스냅샷 경로에서 프로필 기준점(anchor)을 실제 재생 위치로 바꾼다.
        /// 타워 위치 → source, 대상 발밑 → impact, 서버 포구 → source(스냅샷에는 포구 값이 없어 타워 위치로 대신한다).
        /// </summary>
        /// <param name="anchor">프로필의 재생 기준점.</param>
        /// <param name="source">스냅샷 Source(타워 위치, 화면 좌표).</param>
        /// <param name="impact">스냅샷 Impact(공격 순간 대상 발밑, 화면 좌표).</param>
        /// <returns>재생 위치(화면 좌표).</returns>
        private static Vector3 ResolveSnapshotAnchor(TowerAttackAnchor anchor, Vector3 source, Vector3 impact)
        {
            switch (anchor)
            {
                case TowerAttackAnchor.Impact: return impact;
                case TowerAttackAnchor.Muzzle: return source;
                default: return source;
            }
        }

        /// <summary>
        /// [2026-11-03 타워 공격 표현 개편] 이 종족 타워의 공격 표현이 「원래 맞은 유닛을 따라가야 하는가」.
        /// 공격 방식이 번개(Beam)일 때만 true. HitPresentationQueue가 재생 전에 대상 유닛을 해석할지 정할 때 쓴다.
        /// PlayAttackEffect의 번개 분기와 같은 판단이라 두 곳이 어긋나지 않는다.
        /// </summary>
        /// <param name="race">타워 종족.</param>
        /// <returns>번개 타워면 true. 설정이 없거나 다른 공격 방식이면 false.</returns>
        public bool TowerAttackNeedsTargetTracking(RaceId race)
            => _buildingConfig != null && _buildingConfig.GetTowerAttackKind(race) == TowerAttackKind.Beam;

        /// <summary>
        /// [2026-12-28 덩굴 탑 잔가시] 이 종족 타워의 공격 표현이 「맞은 유닛의 종류」를 알아야 하는가.
        /// 번개(Beam)는 가슴 높이를, 지면 분출(GroundBurst)은 크기 배율을 유닛 종류로 정한다.
        /// HitPresentationQueue가 스냅샷을 받는 순간 종류를 잡아 둘지 정할 때 쓴다(죽은 뒤에는 종류를 알 수 없기 때문이다).
        /// </summary>
        /// <param name="race">타워 종족.</param>
        /// <returns>번개 또는 지면 분출 타워면 true.</returns>
        public bool TowerAttackUsesTargetType(RaceId race)
        {
            if (_buildingConfig == null) return false;
            TowerAttackKind kind = _buildingConfig.GetTowerAttackKind(race);
            return kind == TowerAttackKind.Beam || kind == TowerAttackKind.GroundBurst;
        }

        /// <summary>
        /// [2026-12-28 덩굴 탑 잔가시] 지면 분출 이펙트에 곱할 배율. 대상 종류를 모르거나 설정이 없으면 1배(원래 크기)다.
        /// </summary>
        /// <param name="targetType">받는 순간 잡아 둔 대상 유닛 종류. 모르면 null.</param>
        private float ResolveGroundBurstScale(UnitType? targetType)
            => targetType.HasValue && _unitConfig != null ? _unitConfig.GetGroundBurstScale(targetType.Value) : 1f;

        /// <summary>
        /// [2026-10-13 R2-2] 타워 번개가 맞을 가슴 높이(발밑 기준 월드 미터)를 정한다.
        /// 대상 유닛 타입을 알면 UnitEffectConfig.GetChestHeight, 모르거나 설정이 없으면 0.6m 대체값.
        /// </summary>
        /// <param name="target">원래 맞은 유닛의 Domain 데이터. 해석 실패면 null.</param>
        private float ResolveBoltChestHeight(UnitData target)
        {
            if (target == null || _unitConfig == null) return UnitEffectConfig.FallbackChestHeight;
            return _unitConfig.GetChestHeight(target.Type);
        }

        /// <summary>
        /// [2026-11-10 F0] 번개 고정 갈래(대상 데이터 없음)의 가슴 높이를 "받는 순간 알아 둔 유닛 종류"로 정한다.
        /// 종류를 알면 크기 표의 가슴 높이(표에 그 유닛 줄이 없으면 GetChestHeight가 0.6m를 돌려준다),
        /// 종류를 모르거나 설정이 없으면 0.6m 대체값 — 규칙 12 「끝점 높이」 문구(「표에 그 유닛이 없으면 0.6m」) 그대로다.
        /// </summary>
        /// <param name="capturedType">받는 순간 잡아 둔 대상 유닛 종류. 모르면 null.</param>
        /// <returns>끝점에 더할 가슴 높이(발밑 기준 월드 미터).</returns>
        private float ResolveCapturedBoltChestHeight(UnitType? capturedType)
        {
            if (!capturedType.HasValue || _unitConfig == null) return UnitEffectConfig.FallbackChestHeight;
            return _unitConfig.GetChestHeight(capturedType.Value);
        }

        // ====================================================================
        // [2026-11-10 [BOLT-END] 진단 — runespire-bolt-death-endpoint Plan 2절] 번개 시작 기록 (읽기 전용)
        //   HitPresentationQueue가 PlayAttackEffect 직후 이 기록을 읽어 진단 로그 한 줄(Begin)을 남긴다.
        //   이 기록은 화면 표현에 쓰이지 않는다(값을 남겨 둘 뿐 — 번개 동작은 위 BeginTowerBolt가 이미 정했다).
        // ====================================================================

        /// <summary>
        /// 가장 최근 PlayAttackEffect 호출의 번개 시작 기록. 번개 분기를 타지 않았으면 default(Started=false).
        /// 진단 · 자가 검증 전용 읽기 값이다.
        /// </summary>
        public TowerBoltBeginInfo LastTowerBoltBegin { get; private set; }

        /// <summary>
        /// [진단] 이 유닛 종류의 "크기 표 가슴 높이"를 읽는다. 표에 그 유닛 줄이 없거나 설정이 없으면 false.
        /// (GetChestHeight와 달리 0.6m 대체값을 돌려주지 않는다 — 「표 값」과 「대체값」을 로그에서 구분하기 위해서다.)
        /// </summary>
        /// <param name="type">유닛 종류.</param>
        /// <param name="chestHeight">표 가슴 높이(월드 미터). 실패면 0.</param>
        /// <returns>표에 쓸 수 있는 줄이 있으면 true.</returns>
        public bool TryGetTableChestHeight(UnitType type, out float chestHeight)
        {
            chestHeight = 0f;
            if (_unitConfig == null || !_unitConfig.TryGetRecipientFit(type, out _)) return false;
            chestHeight = _unitConfig.GetChestHeight(type);
            return true;
        }

        /// <summary>
        /// 번개 시작 직후의 상태를 기록용 값으로 묶는다. 끝점은 BeginTowerBolt와 같은 식으로 계산한다
        /// (추적 = 지금 화면 위치 + 가슴 높이, 고정 = 스냅샷 Impact + 가슴 높이, Bolt 없음 = 끝점 없음).
        /// </summary>
        private static TowerBoltBeginInfo DescribeTowerBoltBegin(Hexiege.Application.AttackEffectPresentation s, Vector3 impact,
            TowerBoltTarget boltTarget, string endpointState, float chestHeight, UnitType? chestType)
        {
            // BeginTowerBolt가 쓰는 것과 같은 정리 규칙(0 이상 유한한 값만, 아니면 0 = 발밑).
            float usedChest = chestHeight > 0f && !float.IsInfinity(chestHeight) ? chestHeight : 0f;
            bool tracked = endpointState == "Tracked";
            bool boltMissing = endpointState == "Untracked(BoltMissing)";
            Vector3 endpoint = default;
            bool hasEndpoint = false;
            if (tracked && boltTarget.TryReadEndpoint(out Vector3 live, out _))
            { endpoint = live + Vector3.up * usedChest; hasEndpoint = true; }
            else if (!tracked && !boltMissing)
            { endpoint = impact + Vector3.up * usedChest; hasEndpoint = true; }
            return new TowerBoltBeginInfo(s.Match, s.Lifetime, s.Sequence, endpointState, usedChest, chestType, hasEndpoint, endpoint);
        }

        /// <summary>
        /// UI VFX 재생. 위치 개념이 없으므로 Vector3.zero에서 재생한다.
        /// </summary>
        /// <param name="key">재생할 UI 이펙트 키.</param>
        public void PlayUi(UiEffectKey key)
        {
            // UI VFX는 원점에서 회전 없이(identity) 재생한다. UI SFX는 AudioManager가 별도로 담당한다.
            Play(_uiConfig?.Get(key), Vector3.zero, Quaternion.identity);
        }

        /// <summary>
        /// 원거리 유닛의 트레이서(발사체)를 발사한다. UnitView.OnAttackHit()(원거리 분기)에서 호출.
        /// 발사 지점(start)에서 타겟 지점(target)까지 직선 비행 후, 착탄 순간 onArrive를 1회 호출한다.
        ///
        /// 착탄 콜백(onArrive)의 역할:
        ///   호출부(UnitView)가 여기에 "OnLocalAttackHit 발행"을 넣어, 피격 연출(HP 텍스트·피격 VFX·
        ///   타격 반응) 방출을 트레이서 착탄 시점에 맞춘다. 즉 트레이서 비행 시간이 곧 피격 연출 지연이 된다.
        ///
        /// 폴백:
        ///   해당 유닛 타입에 트레이서 프리셋이 없으면(GetTracer == null) 비행 연출 없이
        ///   onArrive를 즉시 호출한다 → 기존처럼 "즉시 피격 연출"로 동작한다(트레이서 미설정 유닛 대비).
        /// </summary>
        /// <param name="type">공격하는 원거리 유닛의 타입.</param>
        /// <param name="start">발사 지점(월드). 보통 유닛의 총구/발사점.</param>
        /// <param name="target">도착 지점(월드). 발사 시점의 타겟 위치(값 복사).</param>
        /// <param name="onArrive">착탄 시 1회 호출할 콜백. 피격 연출 방출을 트리거한다. null 허용.</param>
        /// <param name="authoritativeDuration">서버 표시 시점까지 남은 비행 시간(초). 음수면 프리팹 속도(_speed)를 쓴다.</param>
        public void PlayTracer(UnitType type, Vector3 start, Vector3 target, Action onArrive,
            float authoritativeDuration = -1f)
        {
            EffectPreset preset = _unitConfig?.GetTracer(type);
            GameObject prefab = preset != null ? preset.VfxPrefab : null;

            // 트레이서 프리팹 미설정 → 비행 연출 없이 즉시 착탄 콜백 실행(폴백).
            //   이 경우 호출부의 피격 연출은 지연 없이 기존처럼 즉시 방출된다.
            //   이 로컬 트레이서는 착탄 이펙트를 내지 않는다 — 착탄 이펙트는 서버 투사체 경로(PlayServerProjectileImpact)만 낸다.
            if (prefab == null)
            {
                onArrive?.Invoke();
                return;
            }

            // Pool에서 트레이서를 꺼내(또는 새로 만들어) 발사.
            TracerProjectile tracer = GetOrCreateTracer(prefab);
            tracer.Launch(start, target, onArrive, authoritativeDuration);
        }

        // ====================================================================
        // [2026-10-20 서버 권위 투사체] 서버 발사 기록으로 그리는 투사체 · 착탄 이펙트
        //   투사체 유닛(ServerProjectileDeliveryPolicy 분류)의 화면 투사체 · 착탄 이펙트는 모두 이 경로로 그린다.
        //   (2026-10-19의 R5 임시 경로 — 로컬 트레이서 도착 순간 착탄 이펙트 — 는 P5 정리에서 삭제했다.)
        //   위치·시각은 화면 소비자(ProjectilePresentationPresenter)가 서버 기록으로 정하고, 여기서는
        //   기존 트레이서/착탄 프리셋(UnitEffectConfig의 tracerPreset·impactPreset)을 재사용해 꺼내 주기만 한다.
        // ====================================================================

        /// <summary>
        /// 서버 투사체 1발의 화면 오브젝트(트레이서)를 외부 구동 모드로 꺼낸다.
        /// 트레이서 프리셋이 없는 유닛이면 null(투사체 없이 착탄 이펙트·숫자만 착탄 순간에 나온다).
        /// </summary>
        /// <param name="attackerType">쏜 유닛 종류(트레이서 프리셋 선택).</param>
        /// <param name="attackerTeam">
        /// [2026-10-27 단계 E] 쏜 유닛의 팀(서버 발사 기록의 Team). 팀별 트레이서(EagleArcher 화살 Blue/Red 머티리얼)를 고른다.
        /// Red 전용 칸이 비어 있는 유닛은 팀과 무관하게 같은 트레이서가 나온다(예전과 같음).
        /// </param>
        /// <param name="start">발사 지점(화면 좌표).</param>
        /// <param name="facingPoint">
        /// [2026-10-27 단계 E] 처음 바라볼 지점(화면 좌표 — 보통 대상 표면점). 메시 화살처럼 "모양에 앞뒤가 있는" 투사체가
        /// 첫 프레임에 이전 사용 때의 방향(풀 재사용)으로 한 번 보이는 것을 막는다. 시작점과 같으면 방향을 바꾸지 않는다.
        /// </param>
        /// <returns>외부 구동 중인 트레이서. 없으면 null.</returns>
        public TracerProjectile BeginServerProjectile(UnitType attackerType, TeamId attackerTeam, Vector3 start, Vector3 facingPoint)
        {
            EffectPreset preset = _unitConfig?.GetTracer(attackerType, attackerTeam);
            GameObject prefab = preset != null ? preset.VfxPrefab : null;
            if (prefab == null) return null;
            TracerProjectile tracer = GetOrCreateTracer(prefab);
            tracer.BeginDriven(start, facingPoint);
            return tracer;
        }

        /// <summary>
        /// [2026-12-18 코드만으로 할 수 있는 남은 작업 — Plan 4-2] 서버 투사체 트레이서의 포물선 최고 높이(월드 단위).
        /// UnitEffectConfig 의 그 유닛 행 「tracerArcHeight」 칸을 그대로 돌려준다. 설정이 없거나 0이면 0(= 일직선).
        /// </summary>
        /// <param name="attackerType">쏜 유닛 종류.</param>
        /// <returns>포물선 최고 높이. 0이면 일직선.</returns>
        public float GetServerProjectileArcHeight(UnitType attackerType)
        {
            return _unitConfig != null ? _unitConfig.GetTracerArcHeight(attackerType) : 0f;
        }

        /// <summary>외부 구동 트레이서를 거둔다(null·이미 파괴된 경우 무시).</summary>
        /// <param name="tracer">BeginServerProjectile이 돌려준 트레이서.</param>
        public void EndServerProjectile(TracerProjectile tracer)
        {
            if (tracer != null) tracer.EndDriven();
        }

        /// <summary>
        /// 서버 착탄 지점에서 쏜 유닛의 착탄 이펙트(impactPreset)를 1회 재생한다(명중·대상 소실 공통 — Q4).
        /// 착탄 이펙트가 설정되지 않은 유닛이면 아무것도 하지 않고 false.
        /// </summary>
        /// <param name="attackerType">쏜 유닛 종류(착탄 프리셋 선택).</param>
        /// <param name="point">착탄 지점(화면 좌표 — 대상 표면점).</param>
        /// <param name="flightDirection">날아온 방향(수평 회전 계산용).</param>
        /// <returns>재생할 프리셋이 있었으면 true.</returns>
        public bool PlayServerProjectileImpact(UnitType attackerType, Vector3 point, Vector3 flightDirection)
        {
            EffectPreset impact = _unitConfig?.GetImpact(attackerType);
            if (impact == null || impact.VfxPrefab == null) return false;
            // 높이 차이는 무시하고 땅 위에서 본 방향만 쓴다(물보라 등 착탄 이펙트가 기울어지지 않도록).
            flightDirection.y = 0f;
            Quaternion rotation = flightDirection.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(flightDirection)
                : Quaternion.identity;
            Play(impact, point, rotation);
            // Sound15: 착탄 SFX는 아직 지정되지 않아 추가하지 않는다(PlayAttackEffect와 동일).
            return true;
        }

        // ====================================================================
        // [2026-10-21 서버 권위 투사체 단계 C] 투사체 타워(인간 CannonTower) 화면 표현
        //   ProjectilePresentationPresenter가 서버 발사 기록(건물 공격자)을 꺼낼 때·착탄할 때 부른다.
        //   프리셋은 BuildingEffectConfig의 그 종족 「타워 공격 프로필」에서 고른다(2026-11-03 개편 — 옛 종족별 목록 2개에서 옮김):
        //   발사(총구) = launchPreset(EffectPreset_HumanAutoTower_Attack),
        //   투사체·착탄 = tracerPreset · impactPreset(CannonCart의 EffectPreset_Cannon_Tracer / _Impact 재사용 — Q10 ①).
        //   아래 세 메서드의 이름·인자는 서버 투사체 검증(C-6 소스 게이트)이 문자열로 확인하므로 바꾸지 않는다.
        //   피해·HP와 무관한 표현 전용이다.
        // ====================================================================

        /// <summary>
        /// [단계 C] 투사체 타워의 서버 투사체 화면 오브젝트(트레이서)를 외부 구동 모드로 꺼낸다.
        /// 트레이서 프리셋이 없으면 null(투사체 없이 착탄 이펙트·숫자만 착탄 순간에 나온다 — 유닛과 같은 규칙).
        /// </summary>
        /// <param name="towerType">타워 건물 종류(AutoTower).</param>
        /// <param name="race">타워 종족.</param>
        /// <param name="start">발사 지점(화면 좌표 — 포구).</param>
        /// <returns>외부 구동 중인 트레이서. 없으면 null.</returns>
        public TracerProjectile BeginServerTowerProjectile(BuildingType towerType, RaceId race, Vector3 start)
        {
            EffectPreset preset = _buildingConfig?.GetTowerTracer(towerType, race);
            GameObject prefab = preset != null ? preset.VfxPrefab : null;
            if (prefab == null) return null;
            TracerProjectile tracer = GetOrCreateTracer(prefab);
            tracer.BeginDriven(start);
            return tracer;
        }

        /// <summary>
        /// [단계 C] 투사체 타워의 "발사 신호"(포구 발사 이펙트)를 포구 위치에서 1회 재생한다.
        /// 사용자 결정 「발사 이펙트도 대포 입구 위치로」 — 위치는 서버가 보낸 포구(발사 기록 Source)를 그대로 쓴다.
        /// 회전은 기존 타워 발사 이펙트(PlayAttackEffect)와 같이 "타워 → 대상" 수평 방향이다.
        /// 프리셋의 Local Position Offset은 회전된 정면 기준으로 더해진다(지금 값 0,0,0 — 포구 그 자리).
        /// 공격음은 이 메서드를 부르는 쪽(ProjectilePresentationPresenter의 발사 신호 자리)에서 짝으로 호출한다
        /// (사운드 규칙 1 · 15 — EffectManager는 오디오를 모른다). 2026-11-03 갱신, 옛 문장: 「타워 발사 SFX는 아직 지정되지 않았다」.
        /// </summary>
        /// <param name="towerType">타워 건물 종류.</param>
        /// <param name="race">타워 종족.</param>
        /// <param name="muzzle">포구 위치(화면 좌표).</param>
        /// <param name="towardTarget">포구 → 대상 방향(수평 회전 계산용).</param>
        /// <returns>발사 프리셋이 있어 재생했으면 true.</returns>
        public bool PlayServerTowerLaunchCue(BuildingType towerType, RaceId race, Vector3 muzzle, Vector3 towardTarget)
        {
            EffectPreset preset = _buildingConfig?.GetAttack(towerType, race);
            if (preset == null || preset.VfxPrefab == null) return false;
            towardTarget.y = 0f;
            Quaternion rotation = towardTarget.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(towardTarget)
                : Quaternion.identity;
            Play(preset, muzzle, rotation);
            return true;
        }

        /// <summary>
        /// [단계 C] 투사체 타워의 착탄 이펙트를 서버 착탄 지점(대상 표면)에서 1회 재생한다(명중·대상 소실 공통 — Q4).
        /// </summary>
        /// <param name="towerType">타워 건물 종류.</param>
        /// <param name="race">타워 종족.</param>
        /// <param name="point">착탄 지점(화면 좌표).</param>
        /// <param name="flightDirection">날아온 방향(수평 회전 계산용).</param>
        /// <returns>착탄 프리셋이 있어 재생했으면 true.</returns>
        public bool PlayServerTowerProjectileImpact(BuildingType towerType, RaceId race, Vector3 point, Vector3 flightDirection)
        {
            EffectPreset impact = _buildingConfig?.GetTowerImpact(towerType, race);
            if (impact == null || impact.VfxPrefab == null) return false;
            flightDirection.y = 0f;
            Quaternion rotation = flightDirection.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(flightDirection)
                : Quaternion.identity;
            Play(impact, point, rotation);
            return true;
        }

        // ====================================================================
        // 내부 — 실제 재생 로직
        // ====================================================================

        /// <summary>
        /// 프리셋을 받아 VFX를 재생하는 핵심 메서드.
        /// preset이 null이면 아무것도 하지 않는다 (이펙트 미설정 유닛/건물 대비).
        /// </summary>
        /// <param name="preset">재생할 이펙트 프리셋. null이면 조기 반환.</param>
        /// <param name="pos">재생할 월드 좌표.</param>
        /// <param name="rot">재생할 월드 회전. 방향성 있는 VFX(피스톨러 등)에 사용. 방향 무관 호출은 identity 전달.</param>
        private void Play(EffectPreset preset, Vector3 pos, Quaternion rot)
        {
            // preset이 null이면 이펙트 미설정 유닛/건물이므로 아무것도 하지 않는다.
            if (preset == null) return;

            // ── VFX ── 프리팹이 있으면 Pool에서 꺼내 재생 (개수 제한 없음).
            if (preset.VfxPrefab != null)
            {
                VfxPoolItem item = GetOrCreateVfx(preset.VfxPrefab);
                item.Play(
                    pos,
                    rot,
                    preset.LocalPositionOffset,
                    preset.EulerRotationOffset,
                    preset.ScaleMultiplier,
                    preset.ForwardTravelDistance,
                    preset.ForwardTravelDuration);
            }

            // SOUND_SYSTEM_REFACTOR: SFX 재생은 AudioManager로 이전 완료. 검증 후 삭제 예정.
            //   이제 EffectManager는 VFX 전용. SFX는 호출부에서 AudioManager.Instance?.PlayXxxSfx()로
            //   같은 줄 바로 아래에서 짝지어 호출한다 (GameSystemRules_Sound 규칙 15).
            // // ── SFX ── 클립이 있고 동시 재생 한도 미만일 때만 재생.
            // if (preset.SfxClip != null && _activeSfxCount < _maxConcurrentSfx)
            // {
            //     AudioSource src = GetOrCreateSfx();
            //     src.transform.position = pos;
            //     src.clip = preset.SfxClip;
            //     src.volume = preset.SfxVolume;
            //     src.gameObject.SetActive(true);
            //     src.Play();
            //
            //     _activeSfxCount++;
            //     // 클립 길이 후 자동 반환.
            //     StartCoroutine(ReturnSfxAfterPlay(src, preset.SfxClip.length));
            // }
        }

        // ====================================================================
        // 내부 — VFX Pool 관리
        // ====================================================================

        /// <summary>
        /// 지정 프리팹의 VFX 인스턴스를 Pool에서 꺼내거나, 없으면 새로 만든다.
        /// </summary>
        /// <param name="prefab">원본 VFX 프리팹 (Pool 키).</param>
        /// <returns>재생 준비된 VfxPoolItem.</returns>
        private VfxPoolItem GetOrCreateVfx(GameObject prefab)
        {
            // 이 프리팹 전용 Queue 확보 (없으면 새로 생성).
            if (!_vfxPools.TryGetValue(prefab, out Queue<VfxPoolItem> queue))
            {
                queue = new Queue<VfxPoolItem>();
                _vfxPools.Add(prefab, queue);
            }

            // Queue에 대기 항목이 있으면 재사용, 없으면 새 인스턴스 생성.
            // Unity에서 GameObject가 Destroy되면 C# 참조는 남아있지만
            // Unity의 == 연산자가 null로 평가하므로 반드시 null 체크가 필요하다.
            // (씬 정리, 딜레이 코루틴 재개 등으로 Queue 안에 파괴된 항목이 남을 수 있음)
            while (queue.Count > 0)
            {
                VfxPoolItem item = queue.Dequeue();
                if (item != null)   // 파괴되지 않은 항목만 반환
                {
                    _activeVfxItems.Add(item);
                    return item;
                }
                // 파괴된 항목은 버리고 다음 항목 시도
            }

            VfxPoolItem created = CreateVfxInstance(prefab);
            if (created != null) _activeVfxItems.Add(created);
            return created;
        }

        /// <summary>
        /// VFX 인스턴스를 프리팹에서 생성하고 VfxPoolItem 컴포넌트를 보장한다.
        /// </summary>
        /// <param name="prefab">원본 VFX 프리팹.</param>
        /// <returns>생성된 VfxPoolItem (비활성 상태).</returns>
        private VfxPoolItem CreateVfxInstance(GameObject prefab)
        {
            GameObject go = Instantiate(prefab, _vfxContainer);
            // [2026-11-10 강화 상태 VFX] 새로 만든 개수만 센다(진단 PoolCreated 전용 — 동작에는 쓰지 않는다).
            _vfxInstancesCreated++;

            // 프리팹에 VfxPoolItem이 없으면 자동 부착 (프리팹 사전 준비 불필요).
            VfxPoolItem item = go.GetComponent<VfxPoolItem>();
            if (item == null)
                item = go.AddComponent<VfxPoolItem>();

            // 재생 완료 시 OnVfxReturn으로 돌아오도록 콜백 연결.
            item.Setup(prefab, OnVfxReturn);

            go.SetActive(false);
            return item;
        }

        /// <summary>
        /// [2026-12-13 v9] 재생 중인 VFX를 전부 즉시 풀에 반환한다(재시작·맵 재로드 정리).
        /// 꼬리 정지 중이라 프리젠터 기록에서 이미 빠진 항목까지 포함한다.
        /// </summary>
        public void ClearAllActiveVfx()
        {
            if (_activeVfxItems.Count == 0) return;
            var buffer = new List<VfxPoolItem>(_activeVfxItems);
            _activeVfxItems.Clear();
            _casterOwnedItems.Clear();
            foreach (VfxPoolItem item in buffer)
            {
                if (item == null) continue;
                // Return이 OnVfxReturn을 불러 풀 큐에 넣는다. _activeVfxItems는 이미 비웠으므로 안전하다.
                item.ForceReturnForRestart();
            }
        }

        /// <summary>
        /// VfxPoolItem이 재생을 마치고 호출하는 반환 콜백.
        /// 해당 원본 프리팹의 Queue에 다시 넣어 재사용 가능 상태로 만든다.
        /// </summary>
        /// <param name="item">반환되는 VfxPoolItem.</param>
        private void OnVfxReturn(VfxPoolItem item)
        {
            if (item == null || item.SourcePrefab == null) return;

            // [R2-1] 풀로 돌아온 아이템은 더 이상 어떤 시전자에게도 귀속돼 있지 않다(자연 종료든 강제 정지든).
            _casterOwnedItems.Remove(item);
            _activeVfxItems.Remove(item);

            if (!_vfxPools.TryGetValue(item.SourcePrefab, out Queue<VfxPoolItem> queue))
            {
                // 비정상: 키가 사라진 경우 새 Queue를 만들어 안전하게 보관.
                queue = new Queue<VfxPoolItem>();
                _vfxPools.Add(item.SourcePrefab, queue);
            }

            queue.Enqueue(item);
        }

        // ====================================================================
        // 내부 — 트레이서(발사체) Pool 관리 (VFX Pool과 동일 패턴)
        // ====================================================================

        /// <summary>
        /// 지정 프리팹의 트레이서 인스턴스를 Pool에서 꺼내거나, 없으면 새로 만든다.
        /// </summary>
        /// <param name="prefab">원본 트레이서 프리팹 (Pool 키).</param>
        /// <returns>발사 준비된 TracerProjectile.</returns>
        private TracerProjectile GetOrCreateTracer(GameObject prefab)
        {
            // 이 프리팹 전용 Queue 확보 (없으면 새로 생성).
            if (!_tracerPools.TryGetValue(prefab, out Queue<TracerProjectile> queue))
            {
                queue = new Queue<TracerProjectile>();
                _tracerPools.Add(prefab, queue);
            }

            // Queue에 대기 항목이 있으면 재사용, 없으면 새 인스턴스 생성.
            // Unity의 == 연산자는 Destroy된 GameObject를 null로 평가하므로 반드시 null 체크한다.
            // (씬 정리 등으로 Queue 안에 파괴된 항목이 남을 수 있음)
            while (queue.Count > 0)
            {
                TracerProjectile item = queue.Dequeue();
                if (item != null)   // 파괴되지 않은 항목만 반환
                    return item;
                // 파괴된 항목은 버리고 다음 항목 시도
            }

            return CreateTracerInstance(prefab);
        }

        /// <summary>
        /// 트레이서 인스턴스를 프리팹에서 생성하고 TracerProjectile 컴포넌트를 보장한다.
        /// </summary>
        /// <param name="prefab">원본 트레이서 프리팹.</param>
        /// <returns>생성된 TracerProjectile (비활성 상태).</returns>
        private TracerProjectile CreateTracerInstance(GameObject prefab)
        {
            GameObject go = Instantiate(prefab, _vfxContainer);

            // 프리팹에 TracerProjectile이 없으면 자동 부착 (프리팹 사전 준비 불필요).
            // 단, 비행 속도(_speed)를 프리팹별로 조정하려면 프리팹에 미리 붙여 값을 지정한다.
            TracerProjectile item = go.GetComponent<TracerProjectile>();
            if (item == null)
                item = go.AddComponent<TracerProjectile>();

            // 착탄 후 OnTracerReturn으로 돌아오도록 콜백 연결.
            item.Setup(prefab, OnTracerReturn);

            go.SetActive(false);
            return item;
        }

        /// <summary>
        /// TracerProjectile이 착탄을 마치고 호출하는 반환 콜백.
        /// 해당 원본 프리팹의 Queue에 다시 넣어 재사용 가능 상태로 만든다.
        /// </summary>
        /// <param name="item">반환되는 TracerProjectile.</param>
        private void OnTracerReturn(TracerProjectile item)
        {
            if (item == null || item.SourcePrefab == null) return;

            if (!_tracerPools.TryGetValue(item.SourcePrefab, out Queue<TracerProjectile> queue))
            {
                // 비정상: 키가 사라진 경우 새 Queue를 만들어 안전하게 보관.
                queue = new Queue<TracerProjectile>();
                _tracerPools.Add(item.SourcePrefab, queue);
            }

            queue.Enqueue(item);
        }

        // ====================================================================
        // SOUND_SYSTEM_REFACTOR: 아래 SFX Pool 관리 코드는 AudioManager로 이전 완료.
        //   검증(실기 테스트) 통과 후 이 주석 블록 전체를 최종 삭제할 예정.
        //   (WORKFLOW.md "기존 로직 제거" 규칙 — 검증 전까지 비활성화 유지)
        // ====================================================================

        // /// <summary>
        // /// SFX용 AudioSource를 Pool에서 꺼내거나, 없으면 새로 만든다.
        // /// </summary>
        // /// <returns>재생 준비된 AudioSource.</returns>
        // private AudioSource GetOrCreateSfx()
        // {
        //     if (_sfxPool.Count > 0)
        //         return _sfxPool.Dequeue();
        //
        //     return CreateSfxSource();
        // }
        //
        // /// <summary>
        // /// SFX용 AudioSource를 담은 GameObject를 새로 생성한다.
        // /// 2D 사운드(공간감 없음)로 설정하여 위치와 무관하게 일정하게 들리도록 한다.
        // /// </summary>
        // /// <returns>생성된 AudioSource.</returns>
        // private AudioSource CreateSfxSource()
        // {
        //     GameObject go = new GameObject("SfxSource");
        //     go.transform.SetParent(_sfxContainer, false);
        //
        //     AudioSource src = go.AddComponent<AudioSource>();
        //     src.playOnAwake = false;
        //     // spatialBlend 0 = 완전 2D. UI/전투 효과음은 거리감 없이 일정하게 들려야 자연스럽다.
        //     src.spatialBlend = 0f;
        //     return src;
        // }
        //
        // /// <summary>
        // /// 클립 재생이 끝난 뒤 AudioSource를 Pool에 반환하는 코루틴.
        // /// 정확한 종료 시점을 잡기 어려우므로 클립 길이 + 0.1초 여유를 둔다.
        // /// </summary>
        // /// <param name="src">반환할 AudioSource.</param>
        // /// <param name="duration">클립 길이(초).</param>
        // private IEnumerator ReturnSfxAfterPlay(AudioSource src, float duration)
        // {
        //     yield return new WaitForSeconds(duration + 0.1f);
        //
        //     _activeSfxCount--;
        //     if (_activeSfxCount < 0) _activeSfxCount = 0; // 방어적 하한 보정.
        //
        //     if (src != null)
        //     {
        //         src.Stop();
        //         src.clip = null;
        //         src.gameObject.SetActive(false);
        //         _sfxPool.Enqueue(src);
        //     }
        // }
    }
}
