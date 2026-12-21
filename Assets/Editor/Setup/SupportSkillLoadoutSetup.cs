// ============================================================================
// SupportSkillLoadoutSetup.cs
// [1회성 에디터 스크립트] 확정 지원 스킬 15개의 SkillDefinition 자산을 만들고,
// SkillLoadoutConfig.asset 의 세 종족 로드아웃(슬롯 1~5)을 그 15개로 바꿔 넣는다.
//
// 왜 스크립트로 하나(초급자용 설명):
//   스킬 자산 15개를 Inspector에서 손으로 만들고 값을 채우면 실수(오타 · 순서 틀림)가 나기 쉽다.
//   WORKFLOW [5-2] 규칙대로 "메뉴 한 번 누르면 끝나는" 에디터 스크립트로 만든다.
//   .asset 파일을 텍스트로 직접 쓰지 않고 Unity API(AssetDatabase · SerializedObject)로 만들기 때문에
//   GUID · 직렬화 형식이 Unity가 만든 것과 똑같다.
//
// 실행 방법:
//   Unity 상단 메뉴 → Hexiege → Setup → Skills → Create Support Skill Assets And Replace Loadout
//   Console에 "[SupportSkillSetup] 완료" 줄이 나오면 성공. 오류가 나면 "[SupportSkillSetup] 중단" 줄과
//   그 이유가 나오고, 그 경우 로드아웃은 바꾸지 않는다(자산 검사는 쓰기 전에 모두 끝낸다).
//
// 여러 번 실행해도 결과가 같다(멱등):
//   - 자산이 이미 있으면 새로 만들지 않고 값만 아래 표 값으로 다시 덮어쓴다(GUID 유지).
//   - 로드아웃은 매번 같은 15개 · 같은 순서로 다시 넣는다.
//
// 무엇을 바꾸지 않나:
//   - 기존 임시 스킬 자산 18개(Skill_*_Bomb/Freeze/Buff/Slow/Heal/Dot)는 지우지도 고치지도 않는다.
//     로드아웃에서 참조만 빠진다. 되돌리려면 실행 로그의 "교체 전 GUID" 줄에 찍힌 자산을 다시 넣으면 된다.
//   - 코드 동작은 바꾸지 않는다. 이 스크립트는 데이터만 만든다.
//   - 아이콘 칸(_icon)은 건드리지 않는다(2026-12-02 스킬 아이콘 Task — 사용자 결정 U-3 A). 자산에 연결해 둔
//     아이콘은 이 메뉴를 다시 실행해도 그대로 남는다. 대신 이 도구가 「새로」 만드는 자산에는 아이콘이 자동으로
//     들어가지 않으므로 한 번 따로 연결해야 한다. 확인 로그(교체 후 줄)에 슬롯마다 아이콘 이름이 함께 나온다.
//     Task: Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 3-1절.
//
// 값의 출처:
//   - 슬롯 순서 · 이름: Task Plan 3-5 표 = 상위 Plan(_Tasks/2026-11-02/14_25_race-support-skills-design) 1-1~1-3.
//   - 포격 지원: 사용 가능 = true, 착탄 지연 0.4초, 발동 VFX = vfx_flightfacility_bombardment.prefab,
//     VFX 기준 반경 2.0. 피해 · 반경 · 쿨다운은 기존 Skill_Human_Bomb 값(반경 2 · 피해 150 · 쿨 10).
//   - 나머지 14개: 사용 가능 = false(사용자 결정 Q4 — 이번엔 포격만 사용 가능).
//     수치는 밸런싱 전 "자리표시"다. 조준이 지점이면 기존 Bomb 값(타입 A), 즉시(맵 전체)면
//     상태 종류 None인 타입 C(쿨 15)로 넣었다 — 사용 불가라 실제로는 발동되지 않는다.
//   - [2026-11-04 EMP Task 커밋 4 — 사용자 결정 Q10 「EMP 줄만 새 값으로」] EMP(인간 슬롯 3)는 자리표시에서
//     실제 값으로 바뀌었다: 사용 가능 = true, 타입 = 지점 범위 적 방어탑 무력화(AreaTowerDisable = 3),
//     무력화 시간 5초(Q1 — 시험용 임시 값, 최종 값은 밸런싱), 피해 0, 발동 VFX = vfx_emp_pulse.prefab.
//     반경 2 · VFX 기준 반경 2 · 착탄 지연 0(Q3 동시 시작) · 지점 조준 · 쿨 10은 자리표시 값 그대로 유지.
//     → 이 메뉴를 다시 실행해도 EMP가 자리표시(타입 A · 피해 150 · 사용 불가)로 되돌아가지 않는다(Plan 위험 R-9).
//     따라서 "사용 가능" 스킬은 이제 2개(포격 지원 · EMP)이고, 자리표시는 13개다.
//     Task: Assets/_Project/Docs/_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md 4절 커밋 4 · 7-1.
//   - 실행하면 값을 쓰기 전에 "표와 다른 칸"을 자산마다 로그로 먼저 남긴다(값이 바뀌는 자산 · 그대로인 자산 개수).
//     EMP 줄만 바꾼 뒤 처음 다시 실행하면 Skill_Human_Emp 하나만 "바뀜"으로 나와야 정상이다.
//   - 가칭 이름(화염의 축복 · 대지의 갑주)은 사용자 결정 Q6대로 그대로 쓴다.
//   - [2026-11-25 물결의 가호 Task T-1 — 사용자 결정 D-1 · D-2] 정령 슬롯 4(화면 5번 칸)의 「원소 공명」(이름만 있던 사용 불가 자리표시)을
//     물 원소 아군 강화 스킬 「물결의 가호」(Skill_Spirit_TideBlessing — 유닛 재생 초당 20 · 받는 회복 1.25배 · 8초 · 쿨 15, 모두 임시값)로 바꿨다.
//     파일 이름이 달라 새 자산이 하나 생기고, 옛 Skill_Spirit_ElementalResonance.asset 은 지우지 않는다(로드아웃 참조만 빠진다 — 옛 임시 자산과 같은 처리).
//     Task: Assets/_Project/Docs/_Tasks/2026-11-25/18_35_support-skill-tide-blessing/Plan.md 1-2 · 2절.
//
// 사용 후 정리:
//   실행 · 확인이 끝나면 이 파일(과 .meta)을 지운다(WORKFLOW [5-2] · [4] 절차 — 삭제는 사용자 승인 후).
//   런타임 코드는 이 파일을 참조하지 않는다.
//
// 위치: Assets/Editor/Setup (Assembly-CSharp-Editor). 네임스페이스 Hexiege.EditorTools(셋업 스크립트 관례).
// Task: Assets/_Project/Docs/_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/Plan.md 커밋 2.
// ============================================================================

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Hexiege.Domain;
using Hexiege.Application;
using Hexiege.Infrastructure;

namespace Hexiege.EditorTools
{
    /// <summary>
    /// 확정 지원 스킬 15개 자산 생성 + 세 종족 로드아웃 교체를 수행하는 1회성 에디터 메뉴.
    /// </summary>
    public static class SupportSkillLoadoutSetup
    {
        // ── 경로 상수 ────────────────────────────────────────────────────────
        private const string MenuPath = "Hexiege/Setup/Skills/Create Support Skill Assets And Replace Loadout";
        private const string LogPrefix = "[SupportSkillSetup]";

        // 새 스킬 자산을 두는 폴더(기존 임시 스킬 자산과 같은 곳).
        private const string SkillFolder = "Assets/_Project/Resources/Config/Skills";
        private const string LoadoutPath = SkillFolder + "/SkillLoadoutConfig.asset";

        // 포격 지원 발동 VFX 프리팹과 그 GUID(Research 4-1에서 확인한 값). GUID까지 맞는지 확인해
        // 같은 이름의 다른 파일을 잘못 연결하지 않게 한다.
        private const string BombardmentVfxPath = "Assets/_Project/Prefabs/VFX/Buildings/vfx_flightfacility_bombardment.prefab";
        private const string BombardmentVfxGuid = "8d261a35773d38c449b73148b79cfa01";

        // [EMP 커밋 4] EMP 발동 VFX(V5 — 조준점에서 퍼지는 고리) 프리팹과 그 GUID(vfx_emp_pulse.prefab.meta 에서 확인).
        //   포격 VFX와 같은 이유로 경로 + GUID를 함께 확인한다.
        private const string EmpPulseVfxPath = "Assets/_Project/Prefabs/VFX/Skills/vfx_emp_pulse.prefab";
        private const string EmpPulseVfxGuid = "e246a9e13f016bd4196db7e80a16e362";

        // 표에서 "사용 가능"이어야 하는 스킬 수. [EMP 커밋 4] 1(포격 지원) → 2(포격 지원 · EMP).
        //   표를 고치다 실수로 다른 자리표시가 켜지거나 EMP가 꺼지면 ValidateSpecs 가 쓰기 전에 멈춘다.
        //   [2026-11-10 지원 스킬 1차 강화 Task — 사용자 결정 D10, 메인 세션 승인] 2 → 6.
        //   강화 스킬 네 개(전술 지령 · 화염의 축복 · 숲의 포효 · 숲의 순풍)를 「사용 가능」으로 켠 표(BuildSpecs)와 개수를 맞춘다.
        //   이 값을 그대로 2로 두면 표의 사용 가능 수(6)와 달라 ValidateSpecs 가 쓰기 전에 멈춰 도구를 실행할 수 없다.
        //   (멈추는 것 자체는 안전하다 — 아무 자산도 쓰지 않는다. 그래도 도구를 다시 쓸 수 있게 표와 같은 수로 고친다.)
        //   [2026-11-11 지속 상태 구역 Task — 사용자 결정 Z-20] 6 → 8. 서리 감옥 · 수액 늪을 「사용 가능」으로 켠 표와 개수를 맞춘다.
        //   [2026-11-16 지원 스킬 새 상태 Task 단계 A — 구현 단위 A-4] 8 → 9. 대지의 갑주를 「사용 가능」으로 켠 표와 개수를 맞춘다.
        //   [2026-11-16 지원 스킬 새 상태 Task 단계 C — 구현 단위 C-4] 9 → 10. 신목의 각성을 「사용 가능」으로 켠 표와 개수를 맞춘다.
        //   [2026-11-17 지원 스킬 새 상태 Task 단계 B — 구현 단위 B-4] 10 → 11. 재생의 뿌리를 「사용 가능」으로 켠 표와 개수를 맞춘다.
        //   [2026-11-17 지원 스킬 2-L 공습 Task — Plan L-6] 11 → 12. 공습을 「사용 가능」(직선 연속 폭격 LineStrike)으로 켠 표와 개수를 맞춘다.
        //   [2026-11-18 지원 스킬 2-D 메테오 Task — Plan S2-4 · P-6] 12 → 13. 메테오를 「사용 가능」(타입 A · 착탄 지연 1.5 · 착탄 화상)으로 켠 표와 개수를 맞춘다.
        //   [2026-11-23 지원 스킬 연막탄 Task — Plan S-1(메인 세션 결정: 「사용 가능」을 S-1부터 켬)] 13 → 14.
        //   연막탄을 「사용 가능」(타입 4 지속 상태 구역 · 아군 대상 · 회피 확률 0.5)으로 켠 표와 개수를 맞춘다.
        //   (2026-11-24 연막탄 테스트 PASS 뒤 주석으로 남겨 둔 옛 값 13 줄을 지웠다 — 회귀 스위트 6곳이 이 상수 14를 읽어 통과했다.)
        //   [2026-11-25 물결의 가호 Task T-2] 14 → 15. 원소 공명(사용 불가) 자리에 물결의 가호를 「사용 가능」으로 넣은 표와 개수를 맞춘다.
        //   이제 15개 모두 사용 가능하다(사용 불가 0). 회귀 스위트 6곳이 이 상수를 읽어 15인지 본다(같은 Task T-4에서 함께 바꿨다).
        //   (2026-11-25 물결의 가호 테스트 PASS 뒤 주석으로 남겨 둔 옛 값 14 줄을 지웠다 — 회귀 스위트 6곳이 이 상수 15를 읽어 통과했다.)
        // private const int ExpectedAvailableCount = 8;
        private const int ExpectedAvailableCount = 15;

        // ── SkillDefinition 의 직렬화 칸 이름(private 필드 이름과 같아야 한다) ──
        //   SerializedObject로 private 칸에 값을 넣기 때문에 이름이 틀리면 값이 안 들어간다.
        //   그래서 쓰기 전에 모든 이름이 실제로 있는지 먼저 확인한다(ValidateFieldNames).
        private const string F_Icon = "_icon";
        private const string F_DisplayName = "_displayName";
        private const string F_Description = "_description";
        private const string F_IsAvailable = "_isAvailable";
        private const string F_AimType = "_aimType";
        private const string F_Cooldown = "_cooldown";
        private const string F_Mechanic = "_mechanic";
        private const string F_Radius = "_radius";
        private const string F_Duration = "_duration";
        private const string F_TotalDamage = "_totalDamage";
        private const string F_DamagePerSecond = "_damagePerSecond";
        private const string F_StatusKind = "_statusKind";
        private const string F_Magnitude = "_magnitude";
        private const string F_TargetsAllies = "_targetsAllies";
        private const string F_ImpactDelay = "_impactDelay";
        private const string F_ActivationVfx = "_activationVfxPrefab";
        private const string F_VfxReferenceRadius = "_vfxReferenceRadius";
        // [2026-11-16 A-4] 추가 효과 목록 칸과 그 한 줄의 칸 이름(SkillDefinition.ExtraEffectEntry의 public 필드 이름).
        private const string F_ExtraEffects = "_extraEffects";
        private const string F_ExtraTarget = "target";
        private const string F_ExtraStatusKind = "statusKind";
        private const string F_ExtraMagnitude = "magnitude";
        // [2026-11-18 메테오 Task — Plan P-6] 착탄 화상 칸 두 개(SkillDefinition 「착탄 화상」 머리말). 표가 곧 정답이라 모든 스킬에 쓴다
        //   (메테오 50 · 3, 나머지 0 — 0은 「화상 없음」이라 다른 스킬 동작은 같다).
        private const string F_ImpactBurnDps = "_impactBurnDamagePerSecond";
        private const string F_ImpactBurnDuration = "_impactBurnDuration";

        // [2026-11-16 A-4] 끝에 F_ExtraEffects를 더했다(쓰기 전 칸 이름 확인 대상).
        // [2026-11-18 메테오] 끝에 착탄 화상 두 칸을 더했다. 옛 목록(기록용):
        // private static readonly string[] AllFieldNames =
        // {
        //     F_Icon, F_DisplayName, F_Description, F_IsAvailable, F_AimType, F_Cooldown, F_Mechanic,
        //     F_Radius, F_Duration, F_TotalDamage, F_DamagePerSecond, F_StatusKind, F_Magnitude,
        //     F_TargetsAllies, F_ImpactDelay, F_ActivationVfx, F_VfxReferenceRadius, F_ExtraEffects
        // };
        // [2026-12-02 스킬 아이콘 Task] F_Icon 은 이제 쓰지 않지만 이 목록에는 그대로 둔다 — 이 목록은 ValidateFieldNames 가
        //   「칸 이름이 실제로 있는지」를 쓰기 전에 검사하는 데만 쓰이므로, 남겨도 동작이 같다(Plan 최상단 블록).
        private static readonly string[] AllFieldNames =
        {
            F_Icon, F_DisplayName, F_Description, F_IsAvailable, F_AimType, F_Cooldown, F_Mechanic,
            F_Radius, F_Duration, F_TotalDamage, F_DamagePerSecond, F_StatusKind, F_Magnitude,
            F_TargetsAllies, F_ImpactDelay, F_ActivationVfx, F_VfxReferenceRadius, F_ExtraEffects,
            F_ImpactBurnDps, F_ImpactBurnDuration
        };

        // SkillLoadoutConfig 의 직렬화 칸 이름.
        private const string F_Entries = "_entries";
        private const string F_EntryRace = "race";
        private const string F_EntrySkills = "skills";

        // 종족당 슬롯 수(스킬 규칙 4 — 최대 5).
        private const int SlotsPerRace = 5;

        // VFX 기준 반경 기본값(SkillDefinition 초기값과 같은 2.0 — Plan 3-4).
        private const float DefaultVfxReferenceRadius = 2.0f;

        // ====================================================================
        // 스킬 한 개의 "넣을 값" 묶음
        // ====================================================================

        /// <summary>
        /// 자산 하나에 넣을 값. 아래 BuildSpecs()가 15개를 슬롯 순서대로 만든다.
        /// </summary>
        private sealed class SkillSpec
        {
            public string FileName;        // 자산 파일 이름(확장자 제외).
            public RaceId Race;            // 어느 종족 로드아웃에 들어가나.
            public int Slot;               // 슬롯 번호(0-based, 0~4).
            public string DisplayName;     // 스킬 이름(한글).
            public string Description;     // 스킬 설명(한두 문장).
            public bool IsAvailable;       // 사용 가능 여부.
            public SkillAimType AimType;
            public SkillMechanicType Mechanic;
            public float Cooldown;
            public float Radius;
            public float Duration;
            public int TotalDamage;
            public float DamagePerSecond;
            public int StatusKind;
            public float Magnitude;
            public bool TargetsAllies;
            public float ImpactDelay;      // 착탄 지연(초).
            public bool UseBombardmentVfx; // true면 포격 VFX 프리팹을 연결.
            public bool UseEmpPulseVfx;    // [EMP 커밋 4] true면 EMP 고리 VFX 프리팹을 연결(포격 VFX와 동시에 켜면 ValidateSpecs가 멈춘다).
            // [2026-11-16 A-4] 추가 효과 목록(대상 · 종류 · 강도). 비어 있으면 자산의 목록도 비운다(표가 곧 정답 — 다른 칸과 같은 멱등 규칙).
            public List<SkillExtraEffect> ExtraEffects = new List<SkillExtraEffect>();
            // [2026-11-18 메테오] 착탄 화상(초당 피해 · 지속). 0이면 화상 없음 — 메테오만 값이 있다.
            public float ImpactBurnPerSecond;
            public float ImpactBurnDuration;
        }

        // [2026-11-16 A-4] 표의 한 줄에 추가 효과 한 줄을 붙여 그 줄을 그대로 돌려준다(표 안에서 줄여 쓰기 위한 도우미).
        private static SkillSpec WithExtra(SkillSpec spec, SkillEffectTarget target, StatusEffectKind kind, float magnitude)
        {
            spec.ExtraEffects.Add(new SkillExtraEffect(target, kind, magnitude));
            return spec;
        }

        // 자리표시 값 — 지점 조준 스킬용(기존 Skill_Human_Bomb 값: 타입 A · 반경 2 · 피해 150 · 쿨 10).
        private static SkillSpec PointPlaceholder(string file, RaceId race, int slot, string name, string desc)
        {
            return new SkillSpec
            {
                FileName = file, Race = race, Slot = slot, DisplayName = name, Description = desc,
                IsAvailable = false,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.InstantAreaDamage,
                Cooldown = 10f, Radius = 2f, Duration = 0f, TotalDamage = 150, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = false,
                ImpactDelay = 0f, UseBombardmentVfx = false
            };
        }

        // 자리표시 값 — 즉시(맵 전체) 스킬용(타입 C · 상태 종류 None · 쿨 15 = 기존 Buff 쿨다운).
        //   상태 종류 None이면 실수로 켜져도 UnitCombatUseCase.ApplySkillGlobalStatus가 바로 return해
        //   아무 효과가 없다(Research 4-2). 사용 불가라 원래 발동도 거부된다.
        private static SkillSpec InstantPlaceholder(string file, RaceId race, int slot, string name, string desc, bool allies)
        {
            return new SkillSpec
            {
                FileName = file, Race = race, Slot = slot, DisplayName = name, Description = desc,
                IsAvailable = false,
                AimType = SkillAimType.Instant,
                Mechanic = SkillMechanicType.GlobalStatusChange,
                Cooldown = 15f, Radius = 0f, Duration = 0f, TotalDamage = 0, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = allies,
                ImpactDelay = 0f, UseBombardmentVfx = false
            };
        }

        // [2026-11-10 지원 스킬 1차 강화 Task — 사용자 결정 D4 · D10] 강화 스킬(타입 C — 맵 전체 아군 상태변경) 「사용 가능」 값.
        //   자리표시(InstantPlaceholder)와 다른 점은 사용 가능 · 지속 · 상태 종류 · 강도 네 칸뿐이다(조준 없음 · 타입 C · 쿨 15 · 아군은 같다).
        //   수치는 시험용 임시값이다(D4 — 공격력 1.5배 · 8초 · 쿨 15, 순풍 이동 1.3배 · 8초 · 쿨 15). 밸런싱 단계에서 확정한다.
        //   🔴 새 칸(강화 상태 VFX 프리팹 · 크기 · 위치)은 이 도구가 쓰지 않는다 — 도구를 다시 실행해도 넣은 프리팹이 지워지지 않는다(Research 4-2).
        private static SkillSpec InstantBuff(string file, RaceId race, int slot, string name, string desc,
                                             StatusEffectKind kind, float magnitude, float duration)
        {
            return new SkillSpec
            {
                FileName = file, Race = race, Slot = slot, DisplayName = name, Description = desc,
                IsAvailable = true,
                AimType = SkillAimType.Instant,
                Mechanic = SkillMechanicType.GlobalStatusChange,
                Cooldown = 15f, Radius = 0f, Duration = duration, TotalDamage = 0, DamagePerSecond = 0f,
                StatusKind = (int)kind, Magnitude = magnitude, TargetsAllies = true,
                ImpactDelay = 0f, UseBombardmentVfx = false
            };
        }

        // [2026-11-11 지속 상태 구역 Task — 사용자 결정 Z-10 · Z-16 · Z-20] 지속 상태 구역(서리 감옥 · 수액 늪) 「사용 가능」 값.
        //   타입 4(PersistentStatusZone) · 지점 조준 · 적 대상. 실행기는 반경 · 지속 · 상태 종류 · 강도 · 아군 여부만 읽는다.
        //   [2026-11-23 연막탄 Task S-1 — Plan P-11] 연막탄도 이 함수로 만든다. 연막은 「아군 대상」 구역이라 끝 인자 targetsAllies를 더했다
        //   (기본값 false — 서리 감옥 · 수액 늪 두 줄은 인자를 넘기지 않으므로 값이 그대로다). 연막탄 줄만 targetsAllies: true.
        //   피해 0 — 구역 실행기는 피해 칸을 읽지 않지만, 자산을 보는 사람이 "피해가 있는 스킬"로 오해하지 않게 0으로 둔다(EMP 선례).
        //   수치는 시험용 임시값이다(Z-10). 밸런싱 단계에서 확정한다.
        //   🔴 새 칸(구역 VFX · 유닛 상태 VFX 프리팹 · 크기 · 위치)은 이 도구가 쓰지 않는다 — 다시 실행해도 넣은 프리팹이 지워지지 않는다.
        //   (2026-11-26 주석으로 남겨 둔 옛 머리(아군 인자 없음)와 옛 TargetsAllies = false 줄을 지웠다 — 물결의 가호 테스트에서 이 도구를 다시 실행해 「사용 가능 스킬 15개」 PASS.)
        private static SkillSpec PersistentZone(string file, RaceId race, int slot, string name, string desc,
                                                StatusEffectKind kind, float magnitude, float duration, float radius, float cooldown,
                                                bool targetsAllies = false)
        {
            return new SkillSpec
            {
                FileName = file, Race = race, Slot = slot, DisplayName = name, Description = desc,
                IsAvailable = true,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.PersistentStatusZone,
                Cooldown = cooldown, Radius = radius, Duration = duration, TotalDamage = 0, DamagePerSecond = 0f,
                StatusKind = (int)kind, Magnitude = magnitude, TargetsAllies = targetsAllies,
                ImpactDelay = 0f, UseBombardmentVfx = false
            };
        }

        /// <summary>
        /// 확정 스킬 15개의 값 표. 순서 = 종족(인간 · 정령 · 초월) × 슬롯 1~5(Plan 3-5 표).
        /// </summary>
        private static List<SkillSpec> BuildSpecs()
        {
            var h = RaceId.Human;
            var s = RaceId.Spirit;
            var t = RaceId.Transcendence;

            // 포격 지원 — 이번 Task에서 유일하게 "사용 가능". 기존 Bomb 수치 + 착탄 지연 0.4 + 포격 VFX.
            var bombardment = new SkillSpec
            {
                FileName = "Skill_Human_Bombardment", Race = h, Slot = 0,
                DisplayName = "포격 지원",
                Description = "지정한 지점에 포탄 7발이 한꺼번에 떨어져, 착탄 순간 범위 안의 적 유닛과 적 건물에 피해를 준다.",
                IsAvailable = true,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.InstantAreaDamage,
                // [2026-12-21] 피해 150 → 120 — 자산 Skill_Human_Bombardment.asset의 현재 값(_totalDamage: 120)에 맞췄다.
                //   밸런싱 커밋이 자산만 바꿔(3c29884d 150 → 100, aaf0276f 100 → 120) 이 표는 옛 150으로 남아 있었다.
                //   이 도구는 실행할 때마다 표 값으로 자산을 덮어쓰므로, 표가 낡으면 재실행 한 번에 밸런싱 값이 되돌아간다.
                //   밸런싱으로 자산 값을 바꾸면 이 줄도 같이 고쳐야 한다. (직전 값 「TotalDamage = 150」)
                Cooldown = 10f, Radius = 2f, Duration = 0f, TotalDamage = 120, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = false,
                ImpactDelay = 0.4f, UseBombardmentVfx = true
            };

            // EMP — [2026-11-04 EMP Task 커밋 4, 사용자 결정 Q10] 자리표시에서 실제 값으로 바꾼 두 번째 "사용 가능" 스킬.
            //   타입 3(AreaTowerDisable): 조준 지점 반경 안의 적 방어탑을 Duration 초 동안 공격 못 하게 한다
            //   (실행기 AreaTowerDisableExecutor 는 Duration ≤ 0 이거나 Radius ≤ 0 이면 아무것도 하지 않으므로 둘 다 0보다 커야 한다).
            //   피해 0 — EMP는 탑을 멈추기만 하고 체력을 깎지 않는다(타입 3 실행기는 피해 칸을 읽지 않지만,
            //   자산을 보는 사람이 "피해가 있는 스킬"로 오해하지 않게 0으로 둔다).
            //   착탄 지연 0 — V5 고리와 V6 탑 무력화를 동시에 시작한다(Q3). 지연 예약은 타입 A만 쓰므로 어차피 영향 없다.
            //   반경 2 · VFX 기준 반경 2 · 지점 조준 · 쿨 10 은 자리표시 시절 값 그대로(자산 GUID도 그대로 — 같은 파일을 갱신).
            var emp = new SkillSpec
            {
                FileName = "Skill_Human_Emp", Race = h, Slot = 2,
                DisplayName = "EMP",
                Description = "지정한 범위 안의 적 방어탑을 잠시 무력화한다.",
                IsAvailable = true,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.AreaTowerDisable,
                Cooldown = 10f, Radius = 2f, Duration = 5f, TotalDamage = 0, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = false,
                ImpactDelay = 0f, UseBombardmentVfx = false, UseEmpPulseVfx = true
            };

            // 공습 — [2026-11-17 지원 스킬 2-L 공습 Task L-6, Plan P-7 · L-L9] 자리표시(타입 A · 사용 불가)에서 실제 값으로 바꿨다.
            //   타입 5(LineStrike — 직선 연속 폭격): 누른 자리 = 시작점, 끈 쪽 = 방향, 직선을 폭격 횟수만큼 나눠 시작점 쪽부터 차례로 폭격한다.
            //   피해 150 = 폭격 1회가 대상 1개에 주는 피해(한 번 시전에 같은 대상은 1회만 — U-12). 착탄 지연 0.4 = 첫 폭격까지의 시간.
            //   반경 2 · VFX 기준 반경 2는 자리표시 값 그대로다 — 공습은 반경으로 판정하지 않고, 조준 표시도 원을 그리지 않는다
            //   (첫 터치 전엔 고스트 직사각형 — L-7 UI-1). BuildingSkillPanelUI가 BeginLineAim에 skill.Radius를 넘기지만
            //   조준 진단 로그(RadiusMilli)에만 남는다. *(2026-11-18 갱신 — 직전 「조준 모드에 들어간 직후(첫 터치 전)
            //   기존 조준과 같은 원 표시에 반경을 쓴다(M-1 — BuildingSkillPanelUI가 BeginLineAim에 skill.Radius를 넘긴다)」)*
            //   수치는 모두 시험용 임시값이다(밸런싱 단계 — Plan O-9).
            //   🔴 직선 칸(길이 6 · 폭 2 · 5회 · 간격 0.2)과 공습 VFX 칸(기준 길이 · 폭격 VFX)은 이 도구가 쓰지 않는다 — 자산 값 그대로 남는다
            //      (칸이 없는 자산은 SkillDefinition 초기값 6 · 2 · 5 · 0.2 · 6 · 없음으로 읽힌다).
            //   ⚠️ 「발동 VFX」 칸은 이 도구가 매번 표 값으로 다시 쓴다(공습은 포격 · EMP VFX가 아니므로 비운다) — 도구를 다시 실행하면
            //      테스트용으로 넣은 직선 경고 임시 프리팹(M-2)이 지워진다. 그때는 자산에 다시 넣는다.
            var airStrike = new SkillSpec
            {
                FileName = "Skill_Human_AirStrike", Race = h, Slot = 1,
                DisplayName = "공습",
                Description = "지정한 방향의 직선 범위를 폭격해 적 유닛과 적 건물에 피해를 준다.",
                IsAvailable = true,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.LineStrike,
                // [2026-12-21] 피해 150 → 120 — 자산 Skill_Human_AirStrike.asset의 현재 값(_totalDamage: 120)에 맞췄다.
                //   밸런싱 커밋이 자산만 바꿔(3c29884d 150 → 100, aaf0276f 100 → 120) 이 표는 옛 150으로 남아 있었다.
                //   재실행 때 밸런싱 값이 150으로 되돌아가지 않게 표를 자산과 같게 둔다(위 설명의 「피해 150」은 L-6 당시 값).
                //   밸런싱으로 자산 값을 바꾸면 이 줄도 같이 고쳐야 한다. (직전 값 「TotalDamage = 150」)
                Cooldown = 10f, Radius = 2f, Duration = 0f, TotalDamage = 120, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = false,
                ImpactDelay = 0.4f, UseBombardmentVfx = false
            };

            // 메테오 — [2026-11-18 지원 스킬 2-D 메테오 Task S2-4, Plan P-1 · P-6 · U-7 · U-8] 자리표시(타입 A · 지연 0 · 사용 불가)에서
            //   실제 값으로 바꿨다. 타입 A(즉발 범위 피해) 그대로 + 착탄 지연 1.5초(포격과 같은 착탄 예약 장치) + 착탄 화상(초당 50 × 3초).
            //   피해 150 · 반경 2 · 쿨 10 · 지점 조준은 자리표시 값 그대로(U-8 「그대로 둡니다」). 모든 수치는 시험용 임시값(밸런싱 B-2).
            //   🔴 착탄 예약 연출 칸(예고 기준 시간 · 몸체 · 착탄 VFX · 몸체 시작 보정 · 회전 보정)은 이 도구가 쓰지 않는다 — 자산 값 그대로 남는다.
            //   ⚠️ 「발동 VFX」(예고) 칸은 이 도구가 매번 표 값으로 다시 쓴다(메테오는 포격 · EMP VFX가 아니므로 비운다) — 예고 칸에
            //      프리팹을 넣은 뒤 도구를 다시 실행하면 그 프리팹이 지워진다(Plan R-5). 그때는 자산에 다시 넣는다.
            //      (테스트 때 넣었던 예고 임시 프리팹 vfx_meteor_fall은 2026-11-18 테스트 PASS 뒤 몸체 · 착탄 임시 프리팹과 함께 비웠다 —
            //      지금 세 칸 모두 비어 있다. 직전 문구 「테스트용으로 넣은 예고 임시 프리팹(vfx_meteor_fall)이 지워진다」)
            var meteor = new SkillSpec
            {
                FileName = "Skill_Spirit_Meteor", Race = s, Slot = 0,
                DisplayName = "메테오",
                Description = "지정한 지점에 운석이 떨어져, 착탄 순간 범위 안의 적에게 피해와 화상을 준다.",
                IsAvailable = true,
                AimType = SkillAimType.PointTarget,
                Mechanic = SkillMechanicType.InstantAreaDamage,
                Cooldown = 10f, Radius = 2f, Duration = 0f, TotalDamage = 150, DamagePerSecond = 0f,
                StatusKind = (int)StatusEffectKind.None, Magnitude = 0f, TargetsAllies = false,
                ImpactDelay = 1.5f, UseBombardmentVfx = false,
                ImpactBurnPerSecond = 50f, ImpactBurnDuration = 3f
            };

            return new List<SkillSpec>
            {
                // ── 인간(race 0) — FlightFacility ──
                bombardment,
                // [2026-11-17 L-6] 공습 자리표시 줄을 위 airStrike(직선 연속 폭격 · 사용 가능)로 바꿨다.
                airStrike,
                emp,
                // [2026-11-23 연막탄 Task S-1 — Plan P-11 · 사용자 결정 U-2] 연막탄 자리표시 줄을 지속 상태 구역(아군 대상 · 회피 확률)으로 바꿨다.
                //   회피 확률 0.5 · 반경 2 · 6초 · 쿨 15 · 피해 0(모두 시험용 임시값 — 밸런싱 O-9). 설명 문구는 그대로(동작과 맞다).
                //   🔴 구역 VFX 칸은 이 도구가 쓰지 않는다 — 칸에 프리팹을 넣은 뒤 다시 실행해도 지워지지 않는다.
                //      (테스트 때 넣었던 임시 프리팹 vfx_emp_disabled는 2026-11-24 연막탄 테스트 PASS 뒤 비웠다 — 지금 칸은 비어 있다.
                //      직전 문구 「구역 VFX 칸(테스트용 임시 프리팹 vfx_emp_disabled 포함)은 …」)
                //   (같은 PASS 뒤 주석으로 남겨 둔 옛 자리표시 줄 PointPlaceholder(…) 를 지웠다 — 아래 줄로 켠 자산이 실기에서 시전됐고,
                //    회귀 스위트 E-T12가 이 표 줄과 자산 계약을 확인한다.)
                PersistentZone("Skill_Human_SmokeBomb", h, 3, "연막탄",
                    "연막 안의 아군 유닛이 원거리 단일 공격을 확률로 피한다.",
                    StatusEffectKind.EvadeChance, 0.5f, duration: 6f, radius: 2f, cooldown: 15f, targetsAllies: true),
                // [2026-11-10 D4 · D5 · D10] 전술 지령 — 공격력만 켬(생산 속도는 2-S 후속). 설명 문구는 그대로(D5 — 불일치는 Plan에 기록).
                // [2026-11-16 지원 스킬 새 상태 Task 단계 A — Plan S-1 · S-9] 주 효과(공격력 1.5배 · 8초 · 쿨 15)는 그대로,
                //   추가 효과 목록에 「팀 · 생산 속도 1.5배」 한 줄. 설명 문구가 이제 실제 동작과 맞는다.
                // [2026-12-21] 추가 효과 「팀 · 생산 속도」 1.5배 → 1.25배 — 자산 Skill_Human_TacticalOrder.asset의 현재 값
                //   (_extraEffects[0].magnitude: 1.25)에 맞췄다. 밸런싱 커밋 3c29884d가 자산만 바꿔 이 표는 옛 1.5로 남아 있었고,
                //   이 도구를 다시 실행하면 1.5로 되돌아갔다. 공격력 1.5배 · 8초는 자산과 같아 그대로다.
                //   밸런싱으로 자산 값을 바꾸면 이 줄도 같이 고쳐야 한다. (직전 값 「ProductionSpeedMul, 1.5f」)
                WithExtra(InstantBuff("Skill_Human_TacticalOrder", h, 4, "전술 지령",
                    "맵 전체 아군의 공격력과 생산 속도를 높인다.", StatusEffectKind.AttackPowerMul, 1.5f, 8f),
                    SkillEffectTarget.Team, StatusEffectKind.ProductionSpeedMul, 1.25f),

                // ── 정령(race 1) — MagicSpirit ──
                // [2026-11-18 메테오 S2-4] 메테오 자리표시 줄을 위 meteor(타입 A · 착탄 지연 1.5 · 착탄 화상 · 사용 가능)로 바꿨다.
                meteor,
                // [2026-11-11 Z-10 · Z-20] 서리 감옥 — 빙결 구역 · 반경 2 · 4초 · 쿨 15.
                PersistentZone("Skill_Spirit_FrostPrison", s, 1, "서리 감옥",
                    "바닥 얼음이 남아 있는 동안 구역 안의 적 유닛을 얼린다.",
                    StatusEffectKind.Freeze, 0f, duration: 4f, radius: 2f, cooldown: 15f),
                // [2026-11-10 D4 · D10] 화염의 축복 — 공격력 1.5배 · 8초.
                InstantBuff("Skill_Spirit_FlameBlessing", s, 2, "화염의 축복",
                    "맵 전체 아군 유닛의 공격력을 높인다.", StatusEffectKind.AttackPowerMul, 1.5f, 8f),
                // [2026-11-16 지원 스킬 새 상태 Task 단계 A — Plan S-1] 대지의 갑주 — 받는 피해 0.7배 · 8초 · 쿨 15(시험용 임시값).
                InstantBuff("Skill_Spirit_EarthArmor", s, 3, "대지의 갑주",
                    "맵 전체 아군 유닛이 받는 피해를 줄인다.", StatusEffectKind.IncomingDamageMul, 0.7f, 8f),
                // [2026-11-25 물결의 가호 Task T-1] 이 칸(정령 슬롯 4)은 원래 원소 공명 자리표시(기능 보류 · 이름만 등록 — 상위 결정 15)였다.
                //   사용자 결정 D-1 「원소 공명은 다음에 추가로 스킬 넣을때 하도록하고 … 물도 하나넣도록하자」 — 원소 공명은 다음 스킬 추가 때로 보류한다.
                //   건물당 칸이 5개뿐이라(스킬 규칙 4 · SlotsPerRace = 5) 다시 넣으려면 규칙을 고치거나 다른 정령 스킬과 바꿔야 한다(Plan 위험 R-5).
                //   (2026-11-25 물결의 가호 테스트 PASS 뒤 주석으로 남겨 둔 옛 자리표시 줄 InstantPlaceholder(…) 를 지웠다 — 아래 줄로 켠 자산이 실기에서 시전됐고,
                //    회귀 스위트 TB-T1 · TB-T2가 이 표 줄과 자산 계약을 확인한다. 다시 넣을 때는 InstantPlaceholder 함수를 그대로 쓸 수 있다.)
                // [2026-11-25 물결의 가호 Task T-1 — 사용자 결정 D-2] 물결의 가호 — 물 원소 아군 강화(불 = 화염의 축복 · 흙 = 대지의 갑주와 짝).
                //   주 효과 = 유닛 재생 초당 20 · 8초 · 쿨 15(InstantBuff 기본값), 추가 효과 = 「유닛 각각 · 받는 회복 배율 1.25」 한 줄.
                //   재생의 뿌리(초월)와 같은 두 효과 종류를 쓰지만 건물 줄이 없어 건물에는 걸리지 않는다(사용자 「유닛만 적용」).
                //   두 스킬은 종족이 달라 한 유닛에 함께 걸리지 않는다(한 플레이어 = 한 종족, 둘 다 아군 대상 — Plan 위험 R-1).
                //   수치는 모두 시험용 임시값이다(사용자 「수치는 임시로 주고 밸런싱할때 맞추자」).
                //   자기 재생도 받는 회복 배율을 받으므로 실제 회복은 1초마다 20 × 1.25 = 25다. TorrentSpirit 파도 회복도 1.25배가 된다(Plan U-1).
                //   🔴 유닛 상태 VFX · 발동 VFX 칸은 이번에 비워 둔다(VFX는 별도 단계 — Plan 9절). 유닛 상태 VFX 칸은 이 도구가 쓰지 않는다.
                WithExtra(InstantBuff("Skill_Spirit_TideBlessing", s, 4, "물결의 가호",
                    "맵 전체 아군 유닛에 체력 재생을 부여하고 받는 회복을 늘린다.", StatusEffectKind.Regen, 20f, 8f),
                    SkillEffectTarget.Unit, StatusEffectKind.HealAmpMul, 1.25f),

                // ── 초월(race 2) — WillowShrine ──
                // [2026-11-11 Z-10 · Z-20] 수액 늪 — 이동 0.4배 구역 · 반경 2 · 6초 · 쿨 15.
                PersistentZone("Skill_Trans_SapSwamp", t, 0, "수액 늪",
                    "지정한 범위 바닥에 수액을 깔아, 안에 있는 적 유닛을 크게 느리게 한다.",
                    StatusEffectKind.MoveSpeedMul, 0.4f, duration: 6f, radius: 2f, cooldown: 15f),
                // [2026-11-17 지원 스킬 새 상태 Task 단계 B — Plan S-1 · 6-2] 재생의 뿌리 — 주 효과 = 유닛 재생 초당 20 · 8초 · 쿨 15,
                //   추가 효과 = 「건물 각각 · 재생 초당 40」 · 「유닛 각각 · 받는 회복 배율 1.5」 · 「건물 각각 · 받는 회복 배율 1.5」 세 줄
                //   (모두 시험용 임시값). 도구를 다시 실행해도 자리표시로 돌아가지 않게 줄을 바꿨다.
                //   🔴 유닛 · 건물 상태 VFX 칸(임시 프리팹 포함)은 이 도구가 쓰지 않는다 — 다시 실행해도 넣은 프리팹이 지워지지 않는다.
                WithExtra(WithExtra(WithExtra(InstantBuff("Skill_Trans_RootsOfRegeneration", t, 1, "재생의 뿌리",
                    "맵 전체 아군 유닛과 건물에 체력 재생을 부여하고 증폭한다.", StatusEffectKind.Regen, 20f, 8f),
                    SkillEffectTarget.Building, StatusEffectKind.Regen, 40f),
                    SkillEffectTarget.Unit, StatusEffectKind.HealAmpMul, 1.5f),
                    SkillEffectTarget.Building, StatusEffectKind.HealAmpMul, 1.5f),
                // [2026-11-16 지원 스킬 새 상태 Task 단계 C — Plan S-1 · 6-1] 신목의 각성 — 주 효과 = 유닛 쉴드 150 · 8초 · 쿨 15,
                //   추가 효과 = 「건물 각각 · 쉴드 500」 한 줄(모두 시험용 임시값). 도구를 다시 실행해도 자리표시로 돌아가지 않게 줄을 바꿨다.
                //   🔴 유닛 · 건물 상태 VFX 칸(임시 프리팹 포함)은 이 도구가 쓰지 않는다 — 다시 실행해도 넣은 프리팹이 지워지지 않는다.
                WithExtra(InstantBuff("Skill_Trans_SacredTreeAwakening", t, 2, "신목의 각성",
                    "맵 전체 아군 유닛과 건물에 쉴드를 씌운다.", StatusEffectKind.Shield, 150f, 8f),
                    SkillEffectTarget.Building, StatusEffectKind.Shield, 500f),
                // [2026-11-10 D4 · D10] 숲의 포효 — 공격력 1.5배 · 8초.
                InstantBuff("Skill_Trans_ForestRoar", t, 3, "숲의 포효",
                    "맵 전체 아군 유닛의 공격력을 높인다.", StatusEffectKind.AttackPowerMul, 1.5f, 8f),
                // [2026-11-10 D4 · D10] 숲의 순풍 — 이동 속도 1.3배 · 8초.
                InstantBuff("Skill_Trans_ForestTailwind", t, 4, "숲의 순풍",
                    "맵 전체 아군 유닛의 이동 속도를 높인다.", StatusEffectKind.MoveSpeedMul, 1.3f, 8f),
            };
        }

        // ====================================================================
        // 메뉴 진입점
        // ====================================================================

        /// <summary>
        /// 메뉴 실행: ① 사전 검사(쓰기 전) → ② 자산 15개 생성/갱신 → ③ 로드아웃 교체 → ④ 다시 읽어 확인.
        /// </summary>
        [MenuItem(MenuPath)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError($"{LogPrefix} 중단 — Play 모드에서는 실행할 수 없다. Play를 끄고 다시 실행하세요.");
                return;
            }

            List<SkillSpec> specs = BuildSpecs();

            // ① 사전 검사 — 하나라도 실패하면 아무것도 쓰지 않는다.
            if (!ValidateSpecs(specs)) return;
            if (!ValidateFieldNames()) return;

            GameObject bombardmentVfx = LoadBombardmentVfx();
            if (bombardmentVfx == null) return;

            // [EMP 커밋 4] EMP 고리 VFX도 쓰기 전에 경로 + GUID 확인.
            GameObject empPulseVfx = LoadEmpPulseVfx();
            if (empPulseVfx == null) return;

            SkillLoadoutConfig loadout = AssetDatabase.LoadAssetAtPath<SkillLoadoutConfig>(LoadoutPath);
            if (loadout == null)
            {
                Debug.LogError($"{LogPrefix} 중단 — 로드아웃 자산을 찾지 못했다: {LoadoutPath}");
                return;
            }

            if (!ValidateTargetPaths(specs)) return;

            // ② 자산 15개 생성 또는 값 갱신.
            int created = 0;
            int updated = 0;
            int changed = 0;   // [EMP 커밋 4] 이미 있던 자산 중 값이 표와 달라 실제로 바뀐 자산 수.
            int unchanged = 0; // [EMP 커밋 4] 이미 있던 자산 중 값이 표와 이미 같았던 자산 수.
            var defsBySpec = new Dictionary<SkillSpec, SkillDefinition>();
            foreach (SkillSpec spec in specs)
            {
                SkillDefinition def = CreateOrLoad(spec, out bool wasCreated);
                if (def == null)
                {
                    Debug.LogError($"{LogPrefix} 중단 — 자산을 만들지 못했다: {AssetPathOf(spec)} (로드아웃은 바꾸지 않았다)");
                    return;
                }
                if (wasCreated) created++; else updated++;

                // [EMP 커밋 4] 쓰기 전에 "지금 값 → 표 값"이 다른 칸을 남긴다. 재실행 때 EMP 외의 자산이
                //   바뀌지 않았다는 것을 Console에서 바로 확인하기 위해서다(Q10 확인 항목).
                if (!wasCreated)
                {
                    string diff = DescribeChanges(def, spec, bombardmentVfx, empPulseVfx);
                    if (diff.Length > 0)
                    {
                        changed++;
                        Debug.Log($"{LogPrefix} 값이 바뀌는 자산: {spec.FileName} — {diff}");
                    }
                    else
                    {
                        unchanged++;
                    }
                }

                // WriteValues(def, spec, bombardmentVfx); // [EMP 커밋 4] EMP VFX 인자 추가로 아래 줄로 대체.
                WriteValues(def, spec, bombardmentVfx, empPulseVfx);
                defsBySpec[spec] = def;
            }
            Debug.Log($"{LogPrefix} 기존 자산 비교 — 값이 바뀐 자산 {changed}개 · 이미 표와 같던 자산 {unchanged}개 · 새로 만든 자산 {created}개.");

            // ③ 로드아웃 교체(교체 전 GUID를 먼저 로그로 남긴다 — 되돌리기용).
            if (!ReplaceLoadout(loadout, specs, defsBySpec)) return;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // ④ 다시 읽어 확인(런타임과 같은 GetLoadout 경로로 읽는다).
            // bool verified = VerifyLoadout(loadout, specs); // [EMP 커밋 4] VFX 프리팹까지 비교하도록 인자 추가 — 아래 줄로 대체.
            bool verified = VerifyLoadout(loadout, specs, bombardmentVfx, empPulseVfx);

            if (verified)
            {
                // [EMP 커밋 4] 사용 가능 스킬 수 문구 1개(포격 지원) → 2개(포격 지원 · EMP).
                // [2026-11-10 D10] 2개 → 6개 — 괄호 안 스킬 이름에 강화 스킬 네 개를 더했다(개수는 위 상수를 그대로 읽는다).
                // [2026-11-11 Z-20] 6개 → 8개 — 괄호 안에 서리 감옥 · 수액 늪을 더했다.
                // [2026-11-16 A-4] 8개 → 9개 — 괄호 안에 대지의 갑주를 더했다.
                // [2026-11-16 단계 C — C-4] 9개 → 10개 — 괄호 안에 신목의 각성을 더했다.
                // [2026-11-17 단계 B — B-4] 10개 → 11개 — 괄호 안에 재생의 뿌리를 더했다(옛 문구는 「… · 대지의 갑주 · 신목의 각성)」).
                // [2026-11-17 공습 L-6] 11개 → 12개 — 괄호 안에 공습을 더했다(옛 문구는 「… · 신목의 각성 · 재생의 뿌리)」).
                // [2026-11-18 메테오 S2-4] 12개 → 13개 — 괄호 안에 메테오를 더했다(옛 문구는 「… · 재생의 뿌리 · 공습)」).
                // [2026-11-23 연막탄 S-1] 13개 → 14개 — 괄호 안에 연막탄을 더했다(옛 문구는 「… · 공습 · 메테오)」).
                // [2026-11-25 물결의 가호 T-2] 14개 → 15개 — 괄호 안에 물결의 가호를 더했다(옛 문구는 「… · 메테오 · 연막탄)」).
                Debug.Log($"{LogPrefix} 완료 — 새로 만든 자산 {created}개 · 값을 다시 쓴 자산 {updated}개 · " +
                          $"로드아웃 3종족 × {SlotsPerRace}슬롯 교체 · 사용 가능 스킬 {ExpectedAvailableCount}개" +
                          "(포격 지원 · EMP · 전술 지령 · 화염의 축복 · 숲의 포효 · 숲의 순풍 · 서리 감옥 · 수액 늪 · 대지의 갑주 · 신목의 각성 · 재생의 뿌리 · 공습 · 메테오 · 연막탄 · 물결의 가호). " +
                          "기존 임시 스킬 자산 18개는 그대로 남아 있다.");
            }
            else
            {
                Debug.LogError($"{LogPrefix} 확인 실패 — 자산은 저장됐지만 다시 읽은 로드아웃이 표와 다르다. 위 오류 줄을 확인하세요.");
            }
        }

        // ====================================================================
        // ① 사전 검사
        // ====================================================================

        // 표 자체가 올바른지(종족마다 슬롯 0~4가 정확히 하나씩, 파일 이름 중복 없음, 사용 가능 1개).
        private static bool ValidateSpecs(List<SkillSpec> specs)
        {
            var fileNames = new HashSet<string>();
            var slotKeys = new HashSet<string>();
            int availableCount = 0;

            foreach (SkillSpec spec in specs)
            {
                if (!fileNames.Add(spec.FileName))
                {
                    Debug.LogError($"{LogPrefix} 중단 — 표에 같은 파일 이름이 두 번 있다: {spec.FileName}");
                    return false;
                }
                if (spec.Slot < 0 || spec.Slot >= SlotsPerRace || !slotKeys.Add($"{(int)spec.Race}:{spec.Slot}"))
                {
                    Debug.LogError($"{LogPrefix} 중단 — 표의 슬롯 번호가 잘못됐다: {spec.FileName} (race {(int)spec.Race}, slot {spec.Slot})");
                    return false;
                }
                if (spec.IsAvailable) availableCount++;

                // [EMP 커밋 4] 발동 VFX 칸은 하나뿐이라 두 VFX를 동시에 고를 수 없다.
                if (spec.UseBombardmentVfx && spec.UseEmpPulseVfx)
                {
                    Debug.LogError($"{LogPrefix} 중단 — 표의 {spec.FileName} 에 포격 VFX와 EMP VFX가 둘 다 켜져 있다(하나만 고를 것).");
                    return false;
                }
            }

            // [EMP 커밋 4] 사용 가능 기대 수를 1 → ExpectedAvailableCount(2)로 바꿨다. 종전 조건은 아래 주석.
            // if (slotKeys.Count != 3 * SlotsPerRace || availableCount != 1)
            if (slotKeys.Count != 3 * SlotsPerRace || availableCount != ExpectedAvailableCount)
            {
                Debug.LogError($"{LogPrefix} 중단 — 표가 3종족 × {SlotsPerRace}슬롯이 아니거나 사용 가능 스킬이 {ExpectedAvailableCount}개가 아니다 " +
                               $"(슬롯 {slotKeys.Count}개, 사용 가능 {availableCount}개).");
                return false;
            }
            return true;
        }

        // SkillDefinition 에 이 스크립트가 쓰려는 칸이 모두 있는지(코드가 컴파일된 최신 상태인지) 확인한다.
        //   임시 인스턴스를 만들어 SerializedObject로 칸 이름을 찾아 보고, 바로 지운다(자산으로 저장되지 않음).
        private static bool ValidateFieldNames()
        {
            SkillDefinition probe = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                var so = new SerializedObject(probe);
                foreach (string field in AllFieldNames)
                {
                    if (so.FindProperty(field) == null)
                    {
                        Debug.LogError($"{LogPrefix} 중단 — SkillDefinition 에 '{field}' 칸이 없다. " +
                                       "스크립트 컴파일이 끝났는지(Console 오류 0) 확인한 뒤 다시 실행하세요.");
                        return false;
                    }
                }

                SkillLoadoutConfig loadoutProbe = ScriptableObject.CreateInstance<SkillLoadoutConfig>();
                try
                {
                    var lso = new SerializedObject(loadoutProbe);
                    if (lso.FindProperty(F_Entries) == null)
                    {
                        Debug.LogError($"{LogPrefix} 중단 — SkillLoadoutConfig 에 '{F_Entries}' 칸이 없다.");
                        return false;
                    }
                }
                finally
                {
                    Object.DestroyImmediate(loadoutProbe);
                }
                return true;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        // 포격 VFX 프리팹을 경로로 읽고, GUID까지 기대값과 같은지 확인한다.
        private static GameObject LoadBombardmentVfx()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BombardmentVfxPath);
            if (prefab == null)
            {
                Debug.LogError($"{LogPrefix} 중단 — 포격 VFX 프리팹을 찾지 못했다: {BombardmentVfxPath}");
                return null;
            }

            string guid = AssetDatabase.AssetPathToGUID(BombardmentVfxPath);
            if (guid != BombardmentVfxGuid)
            {
                Debug.LogError($"{LogPrefix} 중단 — 포격 VFX 프리팹의 GUID가 기대값과 다르다 " +
                               $"(기대 {BombardmentVfxGuid}, 실제 {guid}). 다른 파일일 수 있어 연결하지 않는다.");
                return null;
            }
            return prefab;
        }

        // [EMP 커밋 4] EMP 고리 VFX 프리팹을 경로로 읽고, GUID까지 기대값과 같은지 확인한다(LoadBombardmentVfx 와 같은 방식).
        private static GameObject LoadEmpPulseVfx()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EmpPulseVfxPath);
            if (prefab == null)
            {
                Debug.LogError($"{LogPrefix} 중단 — EMP VFX 프리팹을 찾지 못했다: {EmpPulseVfxPath}");
                return null;
            }

            string guid = AssetDatabase.AssetPathToGUID(EmpPulseVfxPath);
            if (guid != EmpPulseVfxGuid)
            {
                Debug.LogError($"{LogPrefix} 중단 — EMP VFX 프리팹의 GUID가 기대값과 다르다 " +
                               $"(기대 {EmpPulseVfxGuid}, 실제 {guid}). 다른 파일일 수 있어 연결하지 않는다.");
                return null;
            }
            return prefab;
        }

        // [EMP 커밋 4] 표의 VFX 선택을 실제 프리팹으로 바꾼다(포격 · EMP · 없음). 쓰기와 확인이 같은 규칙을 쓰게 한 곳에 둔다.
        private static GameObject ResolveActivationVfx(SkillSpec spec, GameObject bombardmentVfx, GameObject empPulseVfx)
        {
            if (spec.UseBombardmentVfx) return bombardmentVfx;
            if (spec.UseEmpPulseVfx) return empPulseVfx;
            return null;
        }

        // 만들 자리에 "SkillDefinition 이 아닌 다른 파일"이 이미 있으면 덮어쓰지 않고 멈춘다.
        private static bool ValidateTargetPaths(List<SkillSpec> specs)
        {
            foreach (SkillSpec spec in specs)
            {
                string path = AssetPathOf(spec);
                Object existing = AssetDatabase.LoadMainAssetAtPath(path);
                if (existing != null && !(existing is SkillDefinition))
                {
                    Debug.LogError($"{LogPrefix} 중단 — {path} 에 SkillDefinition 이 아닌 자산({existing.GetType().Name})이 있다. " +
                                   "덮어쓰지 않는다.");
                    return false;
                }
            }
            return true;
        }

        // ====================================================================
        // ② 자산 생성 · 값 쓰기
        // ====================================================================

        private static string AssetPathOf(SkillSpec spec)
        {
            return $"{SkillFolder}/{spec.FileName}.asset";
        }

        // 자산이 있으면 그대로 불러오고(GUID 유지 — 멱등), 없으면 새로 만든다.
        private static SkillDefinition CreateOrLoad(SkillSpec spec, out bool wasCreated)
        {
            string path = AssetPathOf(spec);
            SkillDefinition def = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (def != null)
            {
                wasCreated = false;
                return def;
            }

            def = ScriptableObject.CreateInstance<SkillDefinition>();
            AssetDatabase.CreateAsset(def, path);
            wasCreated = true;
            return AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
        }

        // 표의 값을 자산의 private 칸에 써 넣는다(SerializedObject — Inspector에서 입력한 것과 같은 효과).
        //   표가 정하는 칸은 매번 모두 다시 쓰므로 멱등이다.
        //   아이콘 칸은 쓰지 않는다 — 유닛 상태 · 구역 VFX 칸처럼 이 도구가 관리하지 않는 표시용 칸이라,
        //   자산에 연결해 둔 아이콘이 그대로 남는다(2026-12-02 스킬 아이콘 Task 결정 U-3 A).
        //   [EMP 커밋 4] empPulseVfx 인자 추가 — 발동 VFX 칸을 ResolveActivationVfx 로 고른다.
        private static void WriteValues(SkillDefinition def, SkillSpec spec, GameObject bombardmentVfx, GameObject empPulseVfx)
        {
            var so = new SerializedObject(def);

            // 아이콘 칸(F_Icon)은 이 도구가 관리하지 않는다 — 여기서 쓰지 않는다.
            //   이 칸을 비우면 밸런싱 등으로 메뉴를 다시 돌릴 때마다 연결해 둔 아이콘이 모두 사라지기 때문이다.
            //   (2026-12-02 결정 U-3 A, 2026-12-09 아이콘 칸을 비우던 옛 줄 최종 삭제.
            //    Task: Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 3-1절.)
            so.FindProperty(F_DisplayName).stringValue = spec.DisplayName;
            so.FindProperty(F_Description).stringValue = spec.Description;
            so.FindProperty(F_IsAvailable).boolValue = spec.IsAvailable;
            // 열거형 칸은 정수 값으로 넣는다(enum 정의 순서가 아니라 "값"이 저장되도록 intValue 사용).
            so.FindProperty(F_AimType).intValue = (int)spec.AimType;
            so.FindProperty(F_Cooldown).floatValue = spec.Cooldown;
            so.FindProperty(F_Mechanic).intValue = (int)spec.Mechanic;
            so.FindProperty(F_Radius).floatValue = spec.Radius;
            so.FindProperty(F_Duration).floatValue = spec.Duration;
            so.FindProperty(F_TotalDamage).intValue = spec.TotalDamage;
            so.FindProperty(F_DamagePerSecond).floatValue = spec.DamagePerSecond;
            so.FindProperty(F_StatusKind).intValue = spec.StatusKind;
            so.FindProperty(F_Magnitude).floatValue = spec.Magnitude;
            so.FindProperty(F_TargetsAllies).boolValue = spec.TargetsAllies;
            so.FindProperty(F_ImpactDelay).floatValue = spec.ImpactDelay;
            // so.FindProperty(F_ActivationVfx).objectReferenceValue = spec.UseBombardmentVfx ? bombardmentVfx : null;
            //   ↑ [EMP 커밋 4] 포격 VFX만 고르던 종전 줄. EMP VFX도 고를 수 있게 아래 줄로 대체(포격 결과는 같다).
            so.FindProperty(F_ActivationVfx).objectReferenceValue = ResolveActivationVfx(spec, bombardmentVfx, empPulseVfx);
            so.FindProperty(F_VfxReferenceRadius).floatValue = DefaultVfxReferenceRadius;
            // [2026-11-16 A-4] 추가 효과 목록 — 표의 줄 수만큼 배열 크기를 맞추고 줄마다 정수 코드 · 강도를 쓴다(빈 표면 빈 배열).
            SerializedProperty extras = so.FindProperty(F_ExtraEffects);
            extras.arraySize = spec.ExtraEffects.Count;
            for (int i = 0; i < spec.ExtraEffects.Count; i++)
            {
                SerializedProperty row = extras.GetArrayElementAtIndex(i);
                row.FindPropertyRelative(F_ExtraTarget).intValue = (int)spec.ExtraEffects[i].Target;
                row.FindPropertyRelative(F_ExtraStatusKind).intValue = (int)spec.ExtraEffects[i].Kind;
                row.FindPropertyRelative(F_ExtraMagnitude).floatValue = spec.ExtraEffects[i].Magnitude;
            }
            // [2026-11-18 메테오] 착탄 화상 두 칸(메테오 50 · 3, 나머지 0 = 화상 없음).
            so.FindProperty(F_ImpactBurnDps).floatValue = spec.ImpactBurnPerSecond;
            so.FindProperty(F_ImpactBurnDuration).floatValue = spec.ImpactBurnDuration;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def); // 저장 대상으로 표시(빠지면 SaveAssets가 파일에 쓰지 않는다).
        }

        // [EMP 커밋 4] 자산의 지금 값과 표 값을 칸마다 비교해, 다른 칸만 "칸: 지금 → 표" 목록 문자열로 만든다(로그용).
        //   아무것도 다르지 않으면 빈 문자열. 값을 쓰지 않는다(읽기만) — WriteValues 바로 앞에서 부른다.
        //   실수 비교는 Mathf.Approximately(아주 작은 반올림 차이는 같은 값으로 본다).
        private static string DescribeChanges(SkillDefinition def, SkillSpec spec, GameObject bombardmentVfx, GameObject empPulseVfx)
        {
            var so = new SerializedObject(def);
            var sb = new StringBuilder();

            void Note(string field, string before, string after)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append($"{field} {before} → {after}");
            }
            void CheckFloat(string field, float expected)
            {
                float v = so.FindProperty(field).floatValue;
                if (!Mathf.Approximately(v, expected)) Note(field, v.ToString("0.###"), expected.ToString("0.###"));
            }
            void CheckInt(string field, int expected)
            {
                int v = so.FindProperty(field).intValue;
                if (v != expected) Note(field, v.ToString(), expected.ToString());
            }
            void CheckBool(string field, bool expected)
            {
                bool v = so.FindProperty(field).boolValue;
                if (v != expected) Note(field, v ? "1" : "0", expected ? "1" : "0");
            }
            void CheckString(string field, string expected)
            {
                string v = so.FindProperty(field).stringValue ?? string.Empty;
                if (v != (expected ?? string.Empty)) Note(field, $"'{v}'", $"'{expected}'");
            }
            void CheckRef(string field, Object expected)
            {
                Object v = so.FindProperty(field).objectReferenceValue;
                if (v != expected) Note(field, v != null ? v.name : "(없음)", expected != null ? expected.name : "(없음)");
            }

            // 아이콘 칸(F_Icon)은 비교하지 않는다 — WriteValues 가 이 칸을 쓰지 않으므로(쓰기와 비교는 같은 규칙),
            //   비교하면 바뀌지도 않을 값을 「바뀐다」고 잘못 알리게 된다.
            //   (2026-12-02 결정 U-3 A, 2026-12-09 아이콘 비교 옛 줄 최종 삭제.)
            CheckString(F_DisplayName, spec.DisplayName);
            CheckString(F_Description, spec.Description);
            CheckBool(F_IsAvailable, spec.IsAvailable);
            CheckInt(F_AimType, (int)spec.AimType);
            CheckFloat(F_Cooldown, spec.Cooldown);
            CheckInt(F_Mechanic, (int)spec.Mechanic);
            CheckFloat(F_Radius, spec.Radius);
            CheckFloat(F_Duration, spec.Duration);
            CheckInt(F_TotalDamage, spec.TotalDamage);
            CheckFloat(F_DamagePerSecond, spec.DamagePerSecond);
            CheckInt(F_StatusKind, spec.StatusKind);
            CheckFloat(F_Magnitude, spec.Magnitude);
            CheckBool(F_TargetsAllies, spec.TargetsAllies);
            CheckFloat(F_ImpactDelay, spec.ImpactDelay);
            CheckRef(F_ActivationVfx, ResolveActivationVfx(spec, bombardmentVfx, empPulseVfx));
            CheckFloat(F_VfxReferenceRadius, DefaultVfxReferenceRadius);
            // [2026-11-16 A-4] 추가 효과 목록 — 줄 수와 줄마다 값을 비교한다.
            SerializedProperty extras = so.FindProperty(F_ExtraEffects);
            if (extras.arraySize != spec.ExtraEffects.Count)
            {
                Note(F_ExtraEffects, extras.arraySize + "줄", spec.ExtraEffects.Count + "줄");
            }
            else
            {
                for (int i = 0; i < spec.ExtraEffects.Count; i++)
                {
                    SerializedProperty row = extras.GetArrayElementAtIndex(i);
                    SkillExtraEffect e = spec.ExtraEffects[i];
                    if (row.FindPropertyRelative(F_ExtraTarget).intValue != (int)e.Target
                        || row.FindPropertyRelative(F_ExtraStatusKind).intValue != (int)e.Kind
                        || !Mathf.Approximately(row.FindPropertyRelative(F_ExtraMagnitude).floatValue, e.Magnitude))
                        Note(F_ExtraEffects + "[" + i + "]", "다름", $"{e.Target}/{e.Kind}/{e.Magnitude:0.###}");
                }
            }
            // [2026-11-18 메테오] 착탄 화상 두 칸.
            CheckFloat(F_ImpactBurnDps, spec.ImpactBurnPerSecond);
            CheckFloat(F_ImpactBurnDuration, spec.ImpactBurnDuration);

            return sb.ToString();
        }

        // ====================================================================
        // ③ 로드아웃 교체
        // ====================================================================

        // 세 종족 항목의 skills 배열을 표의 5개로 바꾼다. 종족 항목이 없으면 새로 추가한다.
        private static bool ReplaceLoadout(SkillLoadoutConfig loadout, List<SkillSpec> specs,
            Dictionary<SkillSpec, SkillDefinition> defsBySpec)
        {
            var so = new SerializedObject(loadout);
            SerializedProperty entries = so.FindProperty(F_Entries);
            if (entries == null || !entries.isArray)
            {
                Debug.LogError($"{LogPrefix} 중단 — 로드아웃의 '{F_Entries}' 칸을 읽지 못했다. (스킬 자산은 이미 만들어졌다 — 다시 실행하면 된다)");
                return false;
            }

            RaceId[] races = { RaceId.Human, RaceId.Spirit, RaceId.Transcendence };
            foreach (RaceId race in races)
            {
                SerializedProperty entry = FindOrAddRaceEntry(entries, race);
                SerializedProperty skills = entry.FindPropertyRelative(F_EntrySkills);
                if (skills == null || !skills.isArray)
                {
                    Debug.LogError($"{LogPrefix} 중단 — race {(int)race} 항목의 '{F_EntrySkills}' 칸을 읽지 못했다.");
                    return false;
                }

                // 되돌리기용 — 교체 전 참조를 GUID와 경로로 남긴다.
                Debug.Log($"{LogPrefix} race {(int)race} ({race}) 교체 전 GUID: {DescribeRefs(skills)}");

                skills.arraySize = SlotsPerRace;
                for (int slot = 0; slot < SlotsPerRace; slot++)
                {
                    SkillSpec spec = FindSpec(specs, race, slot);
                    skills.GetArrayElementAtIndex(slot).objectReferenceValue = defsBySpec[spec];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(loadout);

            // 에디터에서는 ScriptableObject 가 Play 사이에도 메모리에 남아, 예전에 만든 로드아웃 캐시가
            //   남아 있을 수 있다. 다음 Play에서 새 로드아웃을 읽도록 캐시를 비운다.
            loadout.ClearCache();
            return true;
        }

        // entries 배열에서 race 값이 같은 항목을 찾는다. 없으면 맨 뒤에 추가한다.
        private static SerializedProperty FindOrAddRaceEntry(SerializedProperty entries, RaceId race)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty e = entries.GetArrayElementAtIndex(i);
                SerializedProperty r = e.FindPropertyRelative(F_EntryRace);
                if (r != null && r.intValue == (int)race) return e;
            }

            int index = entries.arraySize;
            entries.arraySize = index + 1;
            SerializedProperty added = entries.GetArrayElementAtIndex(index);
            added.FindPropertyRelative(F_EntryRace).intValue = (int)race;
            Debug.LogWarning($"{LogPrefix} race {(int)race} ({race}) 항목이 없어 새로 추가했다.");
            return added;
        }

        private static SkillSpec FindSpec(List<SkillSpec> specs, RaceId race, int slot)
        {
            foreach (SkillSpec spec in specs)
            {
                if (spec.Race == race && spec.Slot == slot) return spec;
            }
            return null; // ValidateSpecs가 종족 × 슬롯을 모두 확인했으므로 여기 오지 않는다.
        }

        // skills 배열의 참조를 "슬롯:GUID(경로)" 목록 문자열로 만든다(로그용).
        private static string DescribeRefs(SerializedProperty skills)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < skills.arraySize; i++)
            {
                Object o = skills.GetArrayElementAtIndex(i).objectReferenceValue;
                string path = o != null ? AssetDatabase.GetAssetPath(o) : "(비어 있음)";
                string guid = o != null ? AssetDatabase.AssetPathToGUID(path) : "-";
                if (i > 0) sb.Append(" | ");
                sb.Append($"{i + 1}:{guid}({path})");
            }
            return sb.Length > 0 ? sb.ToString() : "(빈 배열)";
        }

        // ====================================================================
        // ④ 다시 읽어 확인
        // ====================================================================

        // 런타임이 쓰는 GetLoadout(SkillDefinition → SkillData 변환)으로 다시 읽어 표와 비교한다.
        //   [EMP 커밋 4] 두 VFX 프리팹 인자를 받아, 발동 VFX가 "있다/없다"가 아니라 "표가 고른 바로 그 프리팹"인지 본다.
        //   또 타입 · 조준 · 쿨다운 · 반경 · 지속 · 피해 · 착탄 지연도 표와 같은지 본다(재실행 때 15개 값이 그대로인지 확인).
        private static bool VerifyLoadout(SkillLoadoutConfig loadout, List<SkillSpec> specs,
            GameObject bombardmentVfx, GameObject empPulseVfx)
        {
            bool ok = true;
            loadout.ClearCache();

            RaceId[] races = { RaceId.Human, RaceId.Spirit, RaceId.Transcendence };
            foreach (RaceId race in races)
            {
                IReadOnlyList<SkillData> list = loadout.GetLoadout(race);
                var line = new StringBuilder();
                line.Append($"{LogPrefix} race {(int)race} ({race}) 교체 후: ");

                if (list == null || list.Count != SlotsPerRace)
                {
                    Debug.LogError($"{LogPrefix} race {(int)race} 로드아웃 개수가 {SlotsPerRace}가 아니다: {list?.Count ?? 0}");
                    ok = false;
                    continue;
                }

                for (int slot = 0; slot < SlotsPerRace; slot++)
                {
                    SkillSpec spec = FindSpec(specs, race, slot);
                    SkillData data = list[slot];
                    // 종전 비교(포격 VFX 유무만 봤다 — EMP VFX가 생겨 그대로 두면 EMP 슬롯이 틀렸다고 나온다):
                    // bool match = data != null
                    //              && data.DisplayName == spec.DisplayName
                    //              && data.IsAvailable == spec.IsAvailable
                    //              && (data.ActivationVfxPrefab != null) == spec.UseBombardmentVfx;
                    GameObject expectedVfx = ResolveActivationVfx(spec, bombardmentVfx, empPulseVfx);
                    bool match = data != null
                                 && data.DisplayName == spec.DisplayName
                                 && data.IsAvailable == spec.IsAvailable
                                 && data.ActivationVfxPrefab == expectedVfx
                                 && data.Mechanic == spec.Mechanic
                                 && data.AimType == spec.AimType
                                 && Mathf.Approximately(data.Cooldown, spec.Cooldown)
                                 && Mathf.Approximately(data.Radius, spec.Radius)
                                 && Mathf.Approximately(data.Duration, spec.Duration)
                                 && data.TotalDamage == spec.TotalDamage
                                 && Mathf.Approximately(data.ImpactDelay, spec.ImpactDelay)
                                 // [2026-11-16 A-4] 추가 효과 목록 줄 수도 표와 같아야 한다.
                                 && data.ExtraEffects.Count == spec.ExtraEffects.Count;
                    // [2026-11-18 메테오] 착탄 화상 값도 표와 같아야 한다(위 식에 끼워 넣지 않고 따로 더한다 — 위 식은 그대로).
                    match = match
                            && Mathf.Approximately(data.ImpactBurnDamagePerSecond, spec.ImpactBurnPerSecond)
                            && Mathf.Approximately(data.ImpactBurnDuration, spec.ImpactBurnDuration);
                    if (!match)
                    {
                        Debug.LogError($"{LogPrefix} race {(int)race} 슬롯 {slot + 1} 이 표와 다르다 " +
                                       $"(기대 '{spec.DisplayName}', 사용 가능 {spec.IsAvailable}, 타입 {spec.Mechanic}).");
                        ok = false;
                    }

                    if (slot > 0) line.Append(" | ");
                    line.Append($"{slot + 1}:{data?.DisplayName}({(data != null && data.IsAvailable ? "사용 가능" : "사용 불가")}");
                    // [EMP 커밋 4] 타입 3(탑 무력화)이면 무력화 시간도 보여 준다.
                    if (data != null && data.Mechanic == SkillMechanicType.AreaTowerDisable)
                        line.Append($", 탑 무력화 {data.Duration:0.##}초");
                    if (data != null && data.ImpactDelay > 0f) line.Append($", 착탄 지연 {data.ImpactDelay:0.##}초");
                    // [2026-11-18 메테오] 착탄 화상이 있으면 그 값도 보여 준다.
                    if (data != null && data.HasImpactBurn) line.Append($", 착탄 화상 {data.ImpactBurnDamagePerSecond:0.##}/초 × {data.ImpactBurnDuration:0.##}초");
                    if (data != null && data.ActivationVfxPrefab != null) line.Append($", VFX {data.ActivationVfxPrefab.name}");
                    // [2026-12-02 스킬 아이콘 Task — Plan 3-1 A · 6절 T-4] 아이콘이 연결돼 있으면 그 스프라이트 이름도 보여 준다.
                    //   이 도구는 아이콘 칸을 쓰지 않으므로, 다시 실행한 뒤에도 아이콘이 그대로 남아 있는지를
                    //   이 줄(Console)만 보고 판정할 수 있게 하려는 것이다. 표와의 비교(match)에는 넣지 않는다 —
                    //   아이콘은 표가 정하는 값이 아니기 때문이다(비어 있어도 오류가 아니다).
                    if (data != null && data.Icon != null) line.Append($", 아이콘 {data.Icon.name}");
                    line.Append(")");
                }
                Debug.Log(line.ToString());
            }

            // 확인용으로 만든 캐시를 비워, 다음 Play가 처음부터 다시 읽게 한다.
            loadout.ClearCache();
            return ok;
        }
    }
}
