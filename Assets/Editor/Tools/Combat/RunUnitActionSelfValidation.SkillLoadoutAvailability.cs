// ============================================================================
// RunUnitActionSelfValidation.SkillLoadoutAvailability.cs
// [2026-12-21 회귀 고정 수치 정리] 스킬 로드아웃 「모든 칸 사용 가능」 공용 검사(SL-T1).
// Task: Assets/_Project/Docs/_Tasks/2026-12-21/14_20_regression-robust-value-checks/
// Run()(메뉴 「Hexiege/Combat/Run Full Regression Suite」)이 함께 돌린다.
//
// [배경 — 초급 개발자용 설명]
//   예전에는 스위트 6곳(공습 LS-T9 · 메테오 M-T8 · 구역 Z-T10 · 새 상태 S-T9 · 재생 R-T9 · 쉴드 Sh-T9)이 에디터 셋업 도구
//   SupportSkillLoadoutSetup의 상수 ExpectedAvailableCount(「사용 가능 스킬 15개」)를 리플렉션으로 읽어 「== 15」인지 확인했다.
//   그 숫자는 「켜진 스킬 개수」라서 스킬을 하나 더하거나 뺄 때마다 6곳을 모두 고쳐야 했고, 2026-12-21 셋업 도구를 지우면서
//   읽을 대상도 사라졌다.
//
//   그래서 개수 대신 "실제 게임이 읽는 로드아웃 자산(SkillLoadoutConfig.asset)의 모든 칸이 비어 있지 않고 「사용 가능」인가"를
//   한 곳에서 본다. 근거는 스킬 규칙 7(GameSystemRules_Skills.md) 「「사용 가능」이 꺼진 칸은 없다」이다.
//   스킬을 더하거나 빼도 이 검사는 고칠 필요가 없고, 개별 자산 검사가 없는 스킬(포격 지원 · EMP 등)도 함께 덮는다.
//
// 무엇을 확인하는가:
//   SL-T1 ① 세 종족(인간 · 정령 · 초월) 각각 로드아웃 항목이 정확히 1개 있다(SkillLoadoutConfig.GetLoadout은 첫 항목만 쓴다).
//         ② 그 항목의 스킬 배열이 비어 있지 않고(1칸 이상), 최대 5칸(스킬 규칙 4 「최대 5개」 — 넘는 칸은 GetLoadout이 버린다)이다.
//            「정확히 5칸」으로 고정하지 않는다 — 규칙은 "최대 5"이고, 칸 수가 바뀌어도 이 검사가 실패하지 않게 하려는 것이다.
//         ③ 모든 칸이 null이 아니다. 🔴 GetLoadout은 빈 칸(null)을 조용히 건너뛰고 뒤 칸을 앞으로 당기므로,
//            GetLoadout 결과만 보면 빈 칸을 못 찾는다. 그래서 직렬화된 원본 배열(_entries)을 SerializedObject로 직접 읽는다.
//         ④ 모든 칸의 자산이 「사용 가능」(SkillData.IsAvailable)이다.
//
// 실행 중(Play)에는 돌지 않는다. 자산을 읽기만 하고 바꾸지 않는다.
// ============================================================================

using System;
using System.Collections.Generic;
using Hexiege.Domain;
using Hexiege.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Hexiege.Editor.Combat
{
    public static partial class RunUnitActionSelfValidation
    {
        // 실제 게임이 Resources에서 읽는 로드아웃 자산 경로(다른 스킬 검사들이 쓰는 경로와 같다).
        private const string SkillLoadoutAvailabilityAssetPath = "Assets/_Project/Resources/Config/Skills/SkillLoadoutConfig.asset";

        // 스킬 규칙 4 「종족당 스킬은 최대 5개」. SkillLoadoutConfig.GetLoadout도 5개를 넘는 칸은 버린다.
        //   개수를 고정하는 값이 아니라 "넘으면 안 되는 상한"으로만 쓴다.
        private const int SkillLoadoutMaxSlotsPerRace = 5;

        /// <summary>
        /// SL-T1 — 실제 로드아웃 자산의 세 종족 모든 칸이 비어 있지 않고 「사용 가능」인지 확인한다(스킬 규칙 7).
        /// 켜진 스킬 개수를 고정하지 않으므로 스킬을 더하거나 빼도 고칠 필요가 없다.
        /// </summary>
        private static void ValidateSkillLoadoutAvailability()
        {
            Require(!UnityEngine.Application.isPlaying, "SL-T1 skill loadout availability check must run outside a live match.");
            SkillLoadoutConfig loadout = AssetDatabase.LoadAssetAtPath<SkillLoadoutConfig>(SkillLoadoutAvailabilityAssetPath);
            Require(loadout != null, "SL-T1 SkillLoadoutConfig asset must exist at " + SkillLoadoutAvailabilityAssetPath + ".");

            // 직렬화된 원본 목록(_entries)을 읽는다 — GetLoadout은 null 칸을 건너뛰어 빈 칸을 숨기기 때문이다(위 설명 ③).
            var serialized = new SerializedObject(loadout);
            SerializedProperty entries = serialized.FindProperty("_entries");
            Require(entries != null && entries.isArray,
                "SL-T1 SkillLoadoutConfig must serialize its race entries as the list '_entries' (field renamed? update this check).");

            int totalSlots = 0;
            foreach (RaceId race in (RaceId[])Enum.GetValues(typeof(RaceId)))
                totalSlots += ValidateSkillLoadoutRaceSlots(entries, race);

            Debug.Log("[UAS-DIAG][SKILL-LOADOUT] self-validation PASS: every race (Human / Spirit / Transcendence) has exactly one loadout entry with 1-"
                      + SkillLoadoutMaxSlotsPerRace + " slots, no empty slot and every slot's skill available (SL-T1, skill rule 7; "
                      + totalSlots + " slots checked, count not fixed).");
        }

        /// <summary>
        /// SL-T1 — 한 종족의 로드아웃 항목을 찾아 칸 수 · 빈 칸 · 사용 가능 여부를 확인하고, 확인한 칸 수를 돌려준다.
        /// </summary>
        /// <param name="entries">SkillLoadoutConfig의 직렬화된 _entries 목록.</param>
        /// <param name="race">확인할 종족.</param>
        private static int ValidateSkillLoadoutRaceSlots(SerializedProperty entries, RaceId race)
        {
            // ① 이 종족의 항목이 정확히 1개인지 센다(2개 이상이면 GetLoadout이 첫 항목만 써서 뒤 항목은 무시된다).
            SerializedProperty found = null;
            int matches = 0;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                SerializedProperty raceProp = entry.FindPropertyRelative("race");
                if (raceProp == null || raceProp.intValue != (int)race) continue;
                matches++;
                if (found == null) found = entry;
            }
            Require(matches == 1, "SL-T1 the loadout must have exactly one entry for " + race + " (found " + matches + ").");

            // ② 칸 수: 1칸 이상, 최대 5칸(규칙 4). 정확한 칸 수는 고정하지 않는다.
            SerializedProperty skills = found.FindPropertyRelative("skills");
            Require(skills != null && skills.isArray && skills.arraySize >= 1 && skills.arraySize <= SkillLoadoutMaxSlotsPerRace,
                "SL-T1 the " + race + " loadout must have 1-" + SkillLoadoutMaxSlotsPerRace + " slots (skill rule 4; got "
                + (skills != null && skills.isArray ? skills.arraySize.ToString() : "no array") + ").");

            // ③ · ④ 모든 칸이 비어 있지 않고 「사용 가능」이어야 한다(규칙 7). 실패하면 어느 칸인지 모두 모아 한 번에 알려 준다.
            var problems = new List<string>();
            for (int s = 0; s < skills.arraySize; s++)
            {
                var def = skills.GetArrayElementAtIndex(s).objectReferenceValue as SkillDefinition;
                if (def == null) { problems.Add("slot " + s + " is empty"); continue; }
                if (!def.ToSkillData().IsAvailable) problems.Add("slot " + s + " (" + def.name + ") is not available");
            }
            Require(problems.Count == 0,
                "SL-T1 every " + race + " loadout slot must hold an available skill (skill rule 7): " + string.Join("; ", problems) + ".");
            return skills.arraySize;
        }
    }
}
