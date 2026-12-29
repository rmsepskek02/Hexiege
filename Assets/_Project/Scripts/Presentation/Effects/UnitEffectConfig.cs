// ============================================================================
// UnitEffectConfig.cs
// UnitType(유닛 종류)별 공격/사망 이펙트를 Inspector에서 설정하는 ScriptableObject.
//
// 구조:
//   UnitStatsConfig와 동일한 List<Entry> 패턴.
//   각 항목(UnitEffectEntry)은 "유닛 종류 + 공격 프리셋 + 사망 프리셋"을 묶는다.
//
// 조회 성능:
//   런타임에 List를 매번 순회하면 느리므로, Initialize()에서 한 번
//   Dictionary<UnitType, UnitEffectEntry>로 캐싱하여 O(1) 조회를 보장한다.
//
// 사용 흐름:
//   GameBootstrapper가 이 에셋을 EffectManager.Initialize()에 전달 →
//   EffectManager가 Initialize()를 호출해 Dictionary를 빌드 →
//   이후 PlayUnitAttack/PlayUnitDeath에서 GetAttack/GetDeath로 프리셋 조회.
//
// 에셋 경로: Assets/_Project/Resources/Config/UnitEffectConfig.asset
//
// Presentation 레이어 — Unity 의존 허용 (ScriptableObject).
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    // ========================================================================
    // UnitEffectEntry
    // 한 유닛 종류(UnitType)에 대한 공격/사망 이펙트 프리셋을 묶은 구조체.
    // List<UnitEffectEntry> 형태로 UnitEffectConfig에 보관되며 Inspector에서 편집.
    //
    // [System.Serializable]이 있어야 Inspector에 노출됨.
    // ========================================================================
    [System.Serializable]
    public struct UnitEffectEntry
    {
        [Tooltip("이 항목이 적용되는 유닛 타입")]
        public UnitType unitType;

        [Tooltip("공격 시 재생할 이펙트 (VFX). 없으면 비워둠")]
        public EffectPreset attackPreset;

        [Tooltip("실제 Bloom HoT 대상의 지속 힐 표현. 공격 marker와 독립인 슬롯")]
        public EffectPreset healPreset;
        public EffectPreset timedDamagePreset;
        public EffectPreset impactPreset;

        [Tooltip("사망 시 재생할 이펙트 (VFX). 없으면 비워둠")]
        public EffectPreset deathPreset;

        [Tooltip("피격(맞았을 때) 시 재생할 이펙트 (VFX). 없으면 비워둠 — 조용히 스킵됨")]
        public EffectPreset hitPreset;

        [Tooltip("원거리 공격 시 발사할 트레이서(발사체) 이펙트. VfxPrefab 슬롯에 트레이서 프리팹을 연결한다. "
            + "비워두면 트레이서 없이 기존처럼 즉시 피격 연출(폴백). 근접 유닛은 사용하지 않음")]
        public EffectPreset tracerPreset;

        // ────────────────────────────────────────────────────────────────
        // [2026-10-27 서버 권위 투사체 단계 E — 사용자 결정 E-A ②(가) 「팀별 트레이서 프리팹 2개」]
        //   지금까지 트레이서는 파티클(불꽃·물방울 등)이라 팀 색이 없어서 "유닛 종류당 1개"로 충분했다.
        //   EagleArcher 화살은 유닛 손에 든 화살 메시를 그대로 복사한 것이라, 팀마다 머티리얼이 다르다
        //   (Blue 유닛 = mat_eaglearrow_blue, Red 유닛 = mat_eaglearrow_red). 한 프리팹이면 상대 팀 화살이 내 팀 색으로 보인다.
        //   그래서 "Red 팀 전용" 칸을 하나 더 둔다:
        //     · 비워 두면(기본) 예전과 같다 — 두 팀 모두 위 tracerPreset을 쓴다(다른 유닛 행은 모두 비어 있어 동작 무변경).
        //     · 채우면 Red 팀 공격자는 이 프리셋, Blue·중립 공격자는 위 tracerPreset을 쓴다.
        //   왜 Blue 칸을 따로 만들지 않았나: 기존 tracerPreset을 그대로 "기본(=Blue)"로 쓰면 옛 에셋(이 칸이 없는 행)이
        //   그대로 읽히고, 팀 구분이 필요 없는 유닛은 아무것도 바꿀 필요가 없다(가장 적은 변경으로 하위 호환).
        //   EagleArcher 행의 값은 1회성 메뉴 「Hexiege/Effects/Setup/Create EagleArcher Arrow Tracers」로 한 번 채웠고
        //   그 결과가 UnitEffectConfig.asset에 커밋돼 있다(사용자 커밋 be9b6e1a). 메뉴 스크립트는 2026-10-27 삭제했으므로
        //   앞으로 바꿀 때는 Inspector에서 직접 고친다.
        // ────────────────────────────────────────────────────────────────
        [Tooltip("Red 팀 공격자 전용 트레이서. 비워 두면 Red 팀도 위 tracerPreset을 쓴다(팀 색이 없는 파티클 트레이서는 비워 둔다). "
            + "EagleArcher 화살처럼 팀별 머티리얼이 다른 투사체만 채운다")]
        public EffectPreset redTeamTracerPreset;

        // ────────────────────────────────────────────────────────────────
        // [2026-12-18 코드만으로 할 수 있는 남은 작업 — 사용자 결정 D-4 「전부 추천대로」]
        //   트레이서를 일직선이 아니라 위로 솟았다가 떨어지는 포물선으로 날리고 싶을 때 쓰는 "가장 높은 지점의 높이"다.
        //   · 0(기본) = 지금처럼 일직선. 이 칸이 없는 옛 행도 0으로 읽혀 동작이 바뀌지 않는다.
        //   · 0보다 크면 비행 한가운데(진행도 0.5)에서 직선보다 이만큼(월드 단위) 위로 지나간다.
        //     출발점과 착탄 지점에서는 0이라 출발 · 착탄 위치는 그대로다.
        //   · 화면 표현만 바뀐다 — 착탄 시각 · 착탄 지점 · 피해는 서버가 정한 그대로다(NET-DELIVERY-PROJECTILE).
        //   지금은 MushroomBomber 행만 0.9(한 타일 폭 약 0.866 기준)로 채웠다. 실기에서 보고 Inspector에서 고친다.
        //   Task: Assets/_Project/Docs/_Tasks/2026-12-18/09_14_code-only-followups/Plan.md 4-2.
        // ────────────────────────────────────────────────────────────────
        [Tooltip("포물선 최고 높이(월드 단위). 0이면 일직선으로 날아간다. 0보다 크면 비행 한가운데에서 직선보다 이만큼 위로 지나간다. "
            + "출발 · 착탄 위치와 착탄 시각 · 피해는 바뀌지 않는다(화면 표현만). 한 타일 폭은 약 0.866")]
        [Min(0f)]
        public float tracerArcHeight;
    }

    // ========================================================================
    // UnitRecipientFitEntry (2026-10-13 vfx-code-followups C)
    // 화상·독·힐처럼 "유닛 몸에 붙는 상태 이펙트"를 그 유닛 크기에 맞추기 위한 유닛 종류별 크기 표의 한 줄.
    //
    // 값은 처음에 에디터 메뉴 「Hexiege/Effects/Measure Unit Recipient Fit」이 유닛 프리팹을 재서 채운다.
    // 그 뒤에는 Inspector에서 사람이 직접 고쳐도 된다(게임 중에는 이 표만 읽고, 매 프레임 크기를 재지 않는다).
    // 측정 기준 좌표 = 유닛의 VisualRoot(발밑 pivot) 기준, 단위 = 월드 미터.
    // ========================================================================
    [System.Serializable]
    public struct UnitRecipientFitEntry
    {
        [Tooltip("이 크기 값이 적용되는 유닛 타입")]
        public UnitType unitType;

        // [2026-10-26 상태 이펙트 폭 맞춤] 예전 Tooltip은 "배율 계산에는 쓰지 않고 참고·튜닝용"이었다.
        //   크기(배율) 계산에 안 쓰는 것은 지금도 같다(D-3 균등 배율). 다만 이제 「폭 맞춤」이 켜진 프리셋(현재 화상)은
        //   이 반경으로 불꽃이 피어오르는 원판 범위와 불꽃 개수를 정하므로 "참고용"이 더 이상 사실이 아니다.
        [Tooltip("몸통 반경(미터). 측정 도구가 채운다. 크기(배율) 계산에는 쓰지 않는다(D-3 균등 배율). "
            + "EffectPreset의 「폭 맞춤」이 켜진 상태 이펙트(현재 화상)는 이 값으로 불꽃이 퍼지는 범위·개수를 정한다. 0 이하면 폭 맞춤 안 함")]
        public float radius;

        [Tooltip("몸통 키(미터). 자동 배율 = 키 ÷ 1.0(이펙트 제작 기준 키). 0 이하면 이 줄은 무시된다")]
        public float height;

        [Tooltip("VisualRoot 기준 발밑 위치 보정(미터). 측정 도구가 몸통 아래 가운데로 채운다")]
        public Vector3 footOffset;

        [Tooltip("0 이하 = 자동(키 비율). 양수 = 이 값을 배율로 그대로 사용(사람이 직접 덮어쓰기)")]
        public float manualScale;
    }

    // ========================================================================
    // RecipientFit
    // 크기 표에서 계산한 "실제로 적용할 값" 묶음. VfxPoolItem이 재생 시작 때 1번 받는다.
    //
    // 🔴 default(RecipientFit) = Identity = 배율 1, 발밑 보정 0, 몸통 반경 0 → 예전과 완전히 같은 크기·위치.
    //   그래서 표에 없는 유닛이나 크기를 모르는 호출은 아무것도 안 바꾼 것과 같다(안전한 기본값).
    //   [2026-10-26 폭 맞춤] 몸통 반경(Radius)도 함께 들고 다닌다. 반경 0 = "몸 폭을 모름" → 폭 맞춤을 하지 않는다.
    // ========================================================================
    public readonly struct RecipientFit
    {
        /// <summary>표 값이 잘못 들어가도 이펙트가 사라지거나(0) 화면을 덮지(거대) 않게 막는 하한.</summary>
        public const float MinScale = 0.1f;
        /// <summary>배율 상한.</summary>
        public const float MaxScale = 10f;

        /// <summary>원본 배율 값(검증 전). 0·음수·NaN이면 UniformScale은 1이 된다.</summary>
        public readonly float Scale;
        /// <summary>원본 발밑 보정 값(검증 전).</summary>
        public readonly Vector3 FootOffset;
        /// <summary>
        /// 원본 몸통 반경 값(월드 미터, 검증 전). 크기 표의 radius 칸을 그대로 옮긴 값이다.
        /// 배율 계산에는 쓰지 않고, 프리셋 「폭 맞춤」이 켜진 상태 이펙트의 방출 범위·개수 계산에만 쓴다.
        /// </summary>
        public readonly float Radius;

        /// <summary>배율과 발밑 보정으로 맞춤 값을 만든다(몸통 반경 0 = 폭 맞춤 없음). 기존 호출·검증 fixture용.</summary>
        /// <param name="scale">균등 배율(검증 전).</param>
        /// <param name="footOffset">발밑 위치 보정(검증 전).</param>
        public RecipientFit(float scale, Vector3 footOffset) : this(scale, footOffset, 0f) { }

        /// <summary>배율·발밑 보정·몸통 반경으로 맞춤 값을 만든다.</summary>
        /// <param name="scale">균등 배율(검증 전).</param>
        /// <param name="footOffset">발밑 위치 보정(검증 전).</param>
        /// <param name="radius">몸통 반경(월드 미터, 검증 전). 0 이하·NaN·무한대면 SafeRadius가 0이 된다.</param>
        public RecipientFit(float scale, Vector3 footOffset, float radius)
        {
            Scale = scale;
            FootOffset = footOffset;
            Radius = radius;
        }

        /// <summary>크기 맞춤을 하지 않는 값(배율 1, 보정 0, 반경 0). default와 같다.</summary>
        public static RecipientFit Identity => default;

        /// <summary>실제로 쓸 몸통 반경(월드 미터). 0 이하·NaN·무한대면 0(= 몸 폭을 모름 → 폭 맞춤 안 함).</summary>
        public float SafeRadius => Radius > 0f && !float.IsNaN(Radius) && !float.IsInfinity(Radius) ? Radius : 0f;

        /// <summary>실제로 곱할 균등 배율. 유효하지 않으면 1, 유효하면 [MinScale, MaxScale]로 제한.</summary>
        public float UniformScale => Scale > 0f && !float.IsNaN(Scale) && !float.IsInfinity(Scale)
            ? Mathf.Clamp(Scale, MinScale, MaxScale) : 1f;

        /// <summary>실제로 더할 발밑 보정. NaN/무한대가 섞이면 0(보정 없음).</summary>
        public Vector3 SafeFootOffset => IsFinite(FootOffset) ? FootOffset : Vector3.zero;

        private static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
            && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }

    // ========================================================================
    // UnitEffectConfig
    // 모든 UnitType의 UnitEffectEntry를 한곳에 모으는 ScriptableObject.
    // ========================================================================
    [CreateAssetMenu(fileName = "UnitEffectConfig", menuName = "Hexiege/Effects/UnitEffectConfig")]
    public class UnitEffectConfig : ScriptableObject
    {
        [Tooltip("각 유닛 타입별 공격/사망 이펙트 프리셋. Inspector에서 편집")]
        [SerializeField] private List<UnitEffectEntry> _entries = new List<UnitEffectEntry>();

        /// <summary>
        /// 빠른 조회를 위한 캐시. Initialize()에서 빌드.
        /// 중복 키가 있으면 처음 항목만 유지.
        /// </summary>
        private Dictionary<UnitType, UnitEffectEntry> _cache;

        /// <summary>상태 이펙트(화상·독·힐) 프리팹을 만들 때 기준으로 삼은 유닛 키(미터). 이 키면 배율 1.</summary>
        public const float RecipientReferenceHeight = 1.0f;
        /// <summary>
        /// 상태 이펙트 프리팹 제작 기준 반경(미터).
        /// 배율 계산(키 기준 균등)과 2026-10-26 폭 맞춤에는 쓰지 않는다 —
        /// 폭 맞춤은 크기 표의 radius(실측 월드 미터)를 그대로 쓰므로 기준 반경으로 나눌 필요가 없다.
        /// 2026-12-28 둘레 맞춤(EffectPreset 「Recipient Ring Fit」)은 이 값으로 "프리팹 반지름이 몸통의 몇 배인지"를 구한다.
        /// </summary>
        public const float RecipientReferenceRadius = 0.25f;

        // [2026-12-28 상태 이펙트 다듬기] 테두리 선만 따로 끄는 스위치. 끄면 유닛 하나당 덧그리기가 2번에서 1번으로 준다.
        [Header("상태 이펙트 테두리 (화상·독·힐)")]
        [Tooltip("켜면 상태 이펙트에 걸린 유닛의 몸 테두리에 빛나는 선을 그린다. 휴대폰에서 무거우면 끈다. "
            + "꺼도 몸 위 빛 · 그을음과 파티클은 그대로 나온다. 다음에 시작하는 이펙트부터 적용된다.")]
        [SerializeField] private bool _statusOutlineEnabled = true;

        /// <summary>상태 이펙트의 몸 테두리 선을 그릴지. 옛 에셋에 이 칸이 없으면 켜짐이다.</summary>
        public bool StatusOutlineEnabled => _statusOutlineEnabled;

        [Header("상태 이펙트 크기 맞춤 (화상·독·힐)")]
        [Tooltip("유닛 종류별 몸 크기 표. 메뉴 Hexiege/Effects/Measure Unit Recipient Fit 이 채우고, 이후 직접 조정 가능. "
            + "표에 없는 유닛은 배율 1(예전 크기)로 재생된다")]
        [SerializeField] private List<UnitRecipientFitEntry> _recipientFits = new List<UnitRecipientFitEntry>();

        /// <summary>크기 표 조회 캐시. Initialize()에서 빌드.</summary>
        private Dictionary<UnitType, UnitRecipientFitEntry> _fitCache;

        // ── [2026-10-13 R2-2] 정령 타워 번개가 맞는 "가슴 높이" ──
        //   번개 끝점 = 맞은 유닛 발밑 + 위쪽 × (그 유닛 키 × 이 비율).
        //   키는 바로 위 「상태 이펙트 크기 맞춤」 표를 그대로 쓴다(같은 표 하나로 유닛 크기를 관리).

        /// <summary>가슴 높이 비율 기본값. 유닛 키의 60% 높이 ≈ 가슴.</summary>
        public const float DefaultChestHeightRatio = 0.6f;

        /// <summary>크기 표에 그 유닛 줄이 없을 때 쓰는 가슴 높이(월드 미터). 기준 키 1.0 × 0.6과 같은 값.</summary>
        public const float FallbackChestHeight = 0.6f;

        [Header("타워 번개 조준 높이")]
        [Tooltip("정령 타워(RuneSpire) 번개가 맞는 높이 = 맞은 유닛 키(위 크기 표) × 이 비율. 0.6 ≈ 가슴. "
            + "0이면 발밑, 1이면 머리 꼭대기. 크기 표에 없는 유닛은 0.6m 높이를 쓴다")]
        [Min(0f)]
        [SerializeField] private float _chestHeightRatio = DefaultChestHeightRatio;

        /// <summary>
        /// Inspector의 가슴 높이 비율. 음수·NaN·무한대처럼 쓸 수 없는 값이면 기본값 0.6을 돌려준다.
        /// (옛 에셋에 이 필드가 없으면 Unity가 위 초기값 0.6을 그대로 쓴다.)
        /// </summary>
        public float ChestHeightRatio => _chestHeightRatio >= 0f && !float.IsNaN(_chestHeightRatio)
            && !float.IsInfinity(_chestHeightRatio) ? _chestHeightRatio : DefaultChestHeightRatio;

        /// <summary>
        /// 이 유닛 종류의 "가슴 높이"(발밑 기준, 월드 미터)를 돌려준다. 정령 타워 번개 끝점에 쓴다.
        /// = 크기 표 조회(TryGetRecipientFit)가 주는 키(균등 배율 × 기준 키 1.0) × ChestHeightRatio.
        /// 표에 그 유닛이 없거나 값이 쓸 수 없으면 FallbackChestHeight(0.6m).
        /// </summary>
        /// <param name="type">번개를 맞는 유닛 타입.</param>
        public float GetChestHeight(UnitType type)
        {
            if (!TryGetRecipientFit(type, out RecipientFit fit)) return FallbackChestHeight;
            // UniformScale은 이미 [0.1, 10]으로 제한된 값이라 키가 터무니없이 커지지 않는다.
            return fit.UniformScale * RecipientReferenceHeight * ChestHeightRatio;
        }

        // ── [2026-12-28 덩굴 탑 잔가시] 지면 분출(GroundBurst) 이펙트를 큰 유닛에서 키우는 배율 ──
        //   왜 필요한가(초급자 설명):
        //     덩굴 탑의 가시는 유닛 중심에서 약 0.2m 떨어진 둥근 고리 위에서 솟는다. 탱크처럼 몸통이 넓은 유닛(반경 약 0.41m)은
        //     그 고리를 통째로 덮어 가시가 하나도 보이지 않는다. 그래서 몸통이 넓을수록 이펙트 전체를 키워 가시가 몸 밖으로 나오게 한다.
        //   계산: 배율 = 몸통 반경(위 크기 표의 radius) ÷ 0.243, 단 1보다 작아지지 않고 1.75보다 커지지 않는다.
        //     예) 탱크 0.413 → 1.70배, 대포 수레 0.405 → 1.67배, 보통 유닛(0.243 이하) → 1배 그대로.

        /// <summary>
        /// 배율이 1을 넘기 시작하는 몸통 반경(월드 미터). 미리보기에서 탱크를 1.7배로 했을 때 가시가 잘 보여 0.413 ÷ 1.7로 정했다.
        /// </summary>
        public const float GroundBurstReferenceRadius = 0.243f;

        /// <summary>
        /// 지면 분출 배율 상한. 가시가 닿는 반경(약 0.235m) × 1.75 = 약 0.41m로, 이웃 타일로 넘어가지 않는
        /// 한계(타일 중심에서 가장 가까운 변까지 약 0.43m)보다 작다.
        /// </summary>
        public const float GroundBurstMaxScale = 1.75f;

        /// <summary>
        /// 몸통 반경으로 지면 분출 배율을 계산한다. 반경이 0 이하이거나 NaN · 무한대면 「크기를 모름」이라 1배다.
        /// </summary>
        /// <param name="bodyRadius">맞은 유닛의 몸통 반경(월드 미터).</param>
        /// <returns>1 이상 GroundBurstMaxScale 이하의 배율.</returns>
        public static float CalculateGroundBurstScale(float bodyRadius)
            => IsPositiveFinite(bodyRadius) ? Mathf.Clamp(bodyRadius / GroundBurstReferenceRadius, 1f, GroundBurstMaxScale) : 1f;

        /// <summary>
        /// 이 유닛 종류가 맞았을 때 지면 분출 이펙트에 곱할 배율. 크기 표에 그 유닛 줄이 없으면 1배(원래 크기)다.
        /// </summary>
        /// <param name="type">맞은 유닛 타입.</param>
        public float GetGroundBurstScale(UnitType type)
            => TryGetRecipientFit(type, out RecipientFit fit) ? CalculateGroundBurstScale(fit.SafeRadius) : 1f;

        /// <summary>
        /// 이 유닛 종류에 쓸 상태 이펙트 크기 맞춤 값을 반환한다.
        /// 표에 없거나 값이 쓸 수 없으면 false + Identity(배율 1, 보정 0).
        /// 배율 = manualScale(양수일 때) 우선, 아니면 키 ÷ RecipientReferenceHeight (D-3 균등 배율).
        /// 몸통 반경 = 표의 radius 그대로(0 이하·NaN·무한대면 0). 배율에는 영향을 주지 않는다.
        /// </summary>
        /// <param name="type">이펙트가 붙을 대상 유닛 타입.</param>
        /// <param name="fit">적용할 맞춤 값.</param>
        /// <returns>표의 유효한 줄을 찾았으면 true.</returns>
        public bool TryGetRecipientFit(UnitType type, out RecipientFit fit)
        {
            fit = RecipientFit.Identity;
            if (_fitCache == null || !_fitCache.TryGetValue(type, out UnitRecipientFitEntry entry)) return false;
            float scale = IsPositiveFinite(entry.manualScale) ? entry.manualScale
                : IsPositiveFinite(entry.height) ? entry.height / RecipientReferenceHeight : 0f;
            if (scale <= 0f) return false; // 키도 수동 배율도 없는 줄 → 맞춤 없음(배율 1, 반경 0)
            // [2026-10-26 폭 맞춤] 반경은 여기서 "쓸 수 있는 값"으로 걸러 넣는다. 잘못된 값이면 0 = 폭 맞춤 안 함.
            float radius = IsPositiveFinite(entry.radius) ? entry.radius : 0f;
            fit = new RecipientFit(scale, entry.footOffset, radius);
            return true;
        }

        /// <summary>TryGetRecipientFit의 간단판 — 못 찾으면 Identity(배율 1)를 돌려준다.</summary>
        /// <param name="type">이펙트가 붙을 대상 유닛 타입.</param>
        public RecipientFit GetRecipientFit(UnitType type)
        {
            TryGetRecipientFit(type, out RecipientFit fit);
            return fit;
        }

        /// <summary>크기 표에 줄이 하나라도 있는 유닛인지(검증기의 「25종 표 완비」 경고용).</summary>
        /// <param name="type">확인할 유닛 타입.</param>
        public bool HasRecipientFitEntry(UnitType type) => _fitCache != null && _fitCache.ContainsKey(type);

        private static bool IsPositiveFinite(float v) => v > 0f && !float.IsNaN(v) && !float.IsInfinity(v);

        /// <summary>지속 피해를 일으킨 유닛 타입의 VFX 프리셋을 조회한다. 없으면 null.</summary>
        public EffectPreset GetTimedDamage(UnitType sourceType)
        { return _cache != null && _cache.TryGetValue(sourceType, out var entry) ? entry.timedDamagePreset : null; }
        /// <summary>유닛 타입의 착탄 VFX 프리셋을 조회한다. 없으면 null.</summary>
        public EffectPreset GetImpact(UnitType sourceType)
        { return _cache != null && _cache.TryGetValue(sourceType, out var entry) ? entry.impactPreset : null; }
        /// <summary>
        /// List를 Dictionary로 변환하여 O(1) 조회를 준비한다.
        /// EffectManager.Initialize()에서 호출.
        /// 여러 번 호출되어도 안전하도록 매번 새로 빌드한다.
        /// </summary>
        public void Initialize()
        {
            _cache = new Dictionary<UnitType, UnitEffectEntry>(_entries.Count);
            foreach (UnitEffectEntry entry in _entries)
            {
                // 중복 unitType이 들어와도 예외 없이 첫 항목만 유지.
                if (!_cache.ContainsKey(entry.unitType))
                    _cache.Add(entry.unitType, entry);
            }

            // 상태 이펙트 크기 표도 같은 방식(중복은 첫 줄만)으로 캐시한다.
            //   옛 에셋에는 _recipientFits 필드가 없어 null로 읽힐 수 있으므로 방어한다.
            _fitCache = new Dictionary<UnitType, UnitRecipientFitEntry>(_recipientFits?.Count ?? 0);
            if (_recipientFits != null)
                foreach (UnitRecipientFitEntry fit in _recipientFits)
                    if (!_fitCache.ContainsKey(fit.unitType))
                        _fitCache.Add(fit.unitType, fit);
        }

        /// <summary>
        /// 지정한 유닛 타입의 공격 이펙트 프리셋을 반환.
        /// 항목이 없거나 프리셋이 비어있으면 null.
        /// </summary>
        /// <param name="type">조회할 유닛 타입.</param>
        /// <returns>공격 EffectPreset 또는 null.</returns>
        public EffectPreset GetAttack(UnitType type)
        {
            // Initialize() 전에 호출되면 캐시가 없으므로 안전하게 null 반환.
            if (_cache == null) return null;
            return _cache.TryGetValue(type, out UnitEffectEntry entry) ? entry.attackPreset : null;
        }

        public EffectPreset GetHeal(UnitType type) => _cache != null
            && _cache.TryGetValue(type, out UnitEffectEntry entry) ? entry.healPreset : null;

        /// <summary>
        /// 지정한 유닛 타입의 사망 이펙트 프리셋을 반환.
        /// 항목이 없거나 프리셋이 비어있으면 null.
        /// </summary>
        /// <param name="type">조회할 유닛 타입.</param>
        /// <returns>사망 EffectPreset 또는 null.</returns>
        public EffectPreset GetDeath(UnitType type)
        {
            if (_cache == null) return null;
            return _cache.TryGetValue(type, out UnitEffectEntry entry) ? entry.deathPreset : null;
        }

        /// <summary>
        /// 지정한 유닛 타입의 피격 이펙트 프리셋을 반환.
        /// 항목이 없거나 프리셋이 비어있으면 null (호출부에서 조용히 스킵).
        /// </summary>
        /// <param name="type">조회할(피격당한) 유닛 타입.</param>
        /// <returns>피격 EffectPreset 또는 null.</returns>
        public EffectPreset GetHit(UnitType type)
        {
            if (_cache == null) return null;
            return _cache.TryGetValue(type, out UnitEffectEntry entry) ? entry.hitPreset : null;
        }

        /// <summary>
        /// 지정한 유닛 타입의 트레이서(원거리 발사체) 이펙트 프리셋을 반환.
        /// 항목이 없거나 프리셋이 비어있으면 null.
        /// null이면 트레이서 없이 즉시 피격 연출로 폴백한다(호출부에서 처리).
        /// </summary>
        /// <param name="type">조회할(공격하는) 원거리 유닛 타입.</param>
        /// <returns>트레이서 EffectPreset 또는 null.</returns>
        public EffectPreset GetTracer(UnitType type)
        {
            if (_cache == null) return null;
            return _cache.TryGetValue(type, out UnitEffectEntry entry) ? entry.tracerPreset : null;
        }

        /// <summary>
        /// [2026-10-27 서버 권위 투사체 단계 E] 쏜 유닛의 "팀"까지 보고 트레이서 프리셋을 고른다.
        /// Red 팀이고 그 행의 redTeamTracerPreset이 채워져 있으면 그것을, 아니면 기본 tracerPreset을 돌려준다.
        /// (redTeamTracerPreset이 비어 있는 유닛은 GetTracer(type)과 결과가 완전히 같다 — 다른 유닛 동작 무변경.)
        /// 서버 투사체 화면(EffectManager.BeginServerProjectile)이 서버 발사 기록의 Team으로 부른다.
        /// </summary>
        /// <param name="type">쏜 유닛 타입.</param>
        /// <param name="team">쏜 유닛의 팀(서버 발사 기록 값 — 화면 뒤집기와 무관한 실제 팀).</param>
        /// <returns>트레이서 EffectPreset 또는 null(그 유닛 행이 없거나 기본 칸도 비어 있으면).</returns>
        public EffectPreset GetTracer(UnitType type, TeamId team)
        {
            if (_cache == null || !_cache.TryGetValue(type, out UnitEffectEntry entry)) return null;
            if (team == TeamId.Red && entry.redTeamTracerPreset != null) return entry.redTeamTracerPreset;
            return entry.tracerPreset;
        }

        /// <summary>
        /// [2026-12-18] 지정한 유닛 타입 트레이서의 포물선 최고 높이(월드 단위)를 반환한다.
        /// 행이 없거나 값이 0 이하이면 0(= 일직선 — 지금까지와 같은 비행).
        /// 서버 투사체 화면(ProjectilePresentationPresenter)이 투사체를 꺼낼 때 한 번 읽는다.
        /// </summary>
        /// <param name="type">쏜 유닛 타입.</param>
        /// <returns>포물선 최고 높이. 0이면 일직선.</returns>
        public float GetTracerArcHeight(UnitType type)
        {
            if (_cache == null || !_cache.TryGetValue(type, out UnitEffectEntry entry)) return 0f;
            return entry.tracerArcHeight > 0f ? entry.tracerArcHeight : 0f;
        }
    }
}
