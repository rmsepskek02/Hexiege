// ============================================================================
// BuffStatusVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 지원 스킬 VFX C그룹: 맵 전체 강화 7종의 강화 상태 표시(유닛 7종 + 건물 2종)를
// 코드로 제작하고 각 스킬 자산의 상태 VFX 칸에 연결한다. 2026-12-13 기획 승인(사용자).
//
// 무엇을 만드나:
//   · 유닛 프리팹 7개: Assets/_Project/Prefabs/VFX/Skills/
//       vfx_tacticalorder_status.prefab        (전술 지령 — 금색, 검+톱니)
//       vfx_flameblessing_status.prefab        (화염의 축복 — 주황→적, 검+불꽃)
//       vfx_eartharmor_status.prefab           (대지의 갑주 — 황토→갈색, 방패)
//       vfx_tideblessing_status.prefab         (물결의 가호 — 청록, 십자+물방울)
//       vfx_rootsofregeneration_status.prefab  (재생의 뿌리 유닛 몫 — 초록, 십자+하트)
//       vfx_forestroar_status.prefab           (숲의 포효 — 어두운 적색, 검+발톱)
//       vfx_foresttailwind_status.prefab       (숲의 순풍 — 연두, 속도결)
//   · 건물 프리팹 2개(건물 종류 무관 같은 크기, 문양 반경 약 0.9):
//       vfx_tacticalorder_building_status.prefab       (톱니 중심 + 검 — 생산 속도 강조)
//       vfx_rootsofregeneration_building_status.prefab (십자+하트)
//   · 연결: 위 7개 스킬 자산의 _statusVfxPrefab,
//           전술 지령·재생의 뿌리의 _buildingStatusVfxPrefab.
//           배율(_statusVfxScale/_buildingStatusVfxScale=1)·보정(0)은 건드리지 않는다.
//           물결의 가호 건물 칸은 기획상 비워 둔다.
//   · v3 보완(사용자 피드백 2026-12-13): 스킬 이름/배지가 아니라 "강화 효과 자체"를
//     모양으로 표현한다(B그룹 발동 v3와 같은 대응, 색은 스킬 색 유지).
//     발밑 문양·입자 모두 B그룹이 만든 공유 효과 자산을 재사용한다(읽기만, 수정 없음):
//       Assets/_Project/Art/VFX/BuffEffect/tex_vfx_buffeffect_icon_<...>.png
//       Assets/_Project/Art/VFX/BuffEffect/tex_vfx_buffeffect_sigil_<스킬키>.png
//       Assets/_Project/Materials/VFX/Mat_VFX_BuffEffectIcon<이름>.mat
//       Assets/_Project/Materials/VFX/Mat_VFX_BuffEffectSigil<스킬>.mat
//     효과 대응: 전술 지령 공격력+생산속도=검+톱니(건물은 톱니 중심) / 화염의 축복
//       공격력=검+불꽃 / 대지의 갑주 피해 감소=방패 / 물결의 가호 재생+회복증폭=
//       십자+물방울 / 재생의 뿌리 재생+회복증폭=십자+하트 / 숲의 포효 공격력=검+발톱 /
//       숲의 순풍 이동속도=속도결. 같은 효과는 공통 상징(검/십자)을 공유하고 부가
//       상징으로 가른다. (구 배지 문양/입자 텍스처·머티리얼은 더 이상 만들지 않는다.)
//
// 연출 문법(공통): 유닛 발밑 얇은 원형 문양(반경 약 0.27) + 작은 입자가 천천히 상승(높이 약 1.0).
//   · Sigil — 바닥 효과 문양 1장. 살짝 맥동(크기 ±2%)만 하고 회전하지 않는다(모양을 읽게).
//   · Motes/SubMotes — 주/부가 효과 아이콘 입자가 몸통 둘레 껍질(반경 0.23)에서
//     나선으로 감아 오른다(v2 가시성 유지). 아이콘이 뒤집히지 않게 시작 기울기만
//     ±0.22rad로 제한하고 자체 회전은 주지 않는다. 속도결은 오른쪽을 향한 모양이라
//     옆 흐름(+X)과 같은 방향으로 세워 기울기를 ±0.12rad로 더 좁힌다.
//     유닛당 동시 입자 약 9~13개(문양 포함).
//
// 규격 (SkillVFXDesign 2-3 · VFXSFXGuide 코드 계약 1·2·12·14):
//   · 모든 파티클 Looping ON · Stop Action None · Simulation Local · Burst 없음(Rate만) ·
//     Scaling Hierarchy · Prewarm(붙자마자 차 보이게) · 커스텀 스크립트·AudioSource 없음.
//   · 루트 피벗 = 유닛 발밑(건물은 건물 위치). 입자는 반경 0.25 원기둥·높이 약 1.0 안에 머문다
//     (Start Speed로 바깥으로 내보내지 않고 Velocity over Lifetime만 쓴다).
//   · 바닥층은 공습 방식(Billboard + 정렬 Local + 레이어 X 90도)으로 눕힌다 — 쿼드 크기 = 월드 크기.
//   · 공유 문양 텍스처 바깥 링 = 반폭 93.5%라 입자 크기 = 지름 ÷ 0.935.
//
// 다시 실행하면 같은 경로 에셋을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 재실행.
// 미리보기 캡처(CapturePreview): 격리 씬(밝은 지면 + 유닛 자리표시)에 7종 개별 + 7종 합성 +
// 건물 2종 개별·합성 PNG를 프로젝트 루트에 저장한다.
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class BuffStatusVfxSetup
    {
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";
        private const string SkillFolder = "Assets/_Project/Resources/Config/Skills";

        // 문양 반경(월드) — 유닛 약 0.25 규격에 몸 밖으로 살짝 보이게 0.27, 건물은 흔한 건물 기준 0.9.
        private const float UnitSigilRadius = 0.27f;
        private const float BuildingSigilRadius = 0.90f;
        // 공유 효과 문양 텍스처에서 바깥 링의 반폭 비율.
        private const float SigilOuterRatio = 0.935f;

        private sealed class BuffStatusDef
        {
            public string Suffix;           // 캡처 파일명 조각
            public string PrefabName;
            public string BuildingPrefabName; // null이면 건물 칸 없음
            public string SkillAsset;
            public string MoteIcon;         // 주 효과 아이콘(B그룹 공유 자산 이름)
            public string SubMoteIcon;      // 부가 효과 아이콘(null이면 한 겹만)
            public string BuildingMoteIcon; // 건물 주 아이콘(null이면 유닛과 같음)
            public string BuildingSubMoteIcon;
            public Color ColorFrom;
            public Color ColorTo;
            public float Rate;              // 초당 방출 수 (Rate × 수명 ≈ 동시 입자 수)
            public float LifetimeMin;
            public float LifetimeMax;
            public float SizeMin;
            public float SizeMax;
            public float Rise;              // 상승 속도
            public float Orbit;             // Y축 회전 속도 (0이면 없음)
            public float DriftX;            // 옆 흐름 (순풍)
            public float MoteAlpha;
            public float SpawnRadius;
            public float SpawnY;
        }

        private static readonly BuffStatusDef[] Defs =
        {
            new BuffStatusDef
            {
                Suffix = "TacticalOrder",
                PrefabName = "vfx_tacticalorder_status",
                BuildingPrefabName = "vfx_tacticalorder_building_status",
                SkillAsset = "Skill_Human_TacticalOrder.asset",
                MoteIcon = "Sword", SubMoteIcon = "Gear",
                BuildingMoteIcon = "Gear", BuildingSubMoteIcon = "Sword",
                ColorFrom = new Color(0.72f, 0.42f, 0.02f),   // 금색
                ColorTo = new Color(0.95f, 0.65f, 0.10f),
                Rate = 5f, LifetimeMin = 1.3f, LifetimeMax = 1.7f,
                SizeMin = 0.10f, SizeMax = 0.14f,
                Rise = 0.45f, Orbit = 0.8f, DriftX = 0f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.06f,
            },
            new BuffStatusDef
            {
                Suffix = "FlameBlessing",
                PrefabName = "vfx_flameblessing_status",
                BuildingPrefabName = null,
                SkillAsset = "Skill_Spirit_FlameBlessing.asset",
                MoteIcon = "Sword", SubMoteIcon = "Flame",
                ColorFrom = new Color(0.95f, 0.38f, 0.04f),   // 주황 → 적
                ColorTo = new Color(0.80f, 0.10f, 0.03f),
                Rate = 8f, LifetimeMin = 1.0f, LifetimeMax = 1.4f,
                SizeMin = 0.11f, SizeMax = 0.16f,
                Rise = 0.58f, Orbit = 0.7f, DriftX = 0f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.05f,
            },
            new BuffStatusDef
            {
                Suffix = "EarthArmor",
                PrefabName = "vfx_eartharmor_status",
                BuildingPrefabName = null,
                SkillAsset = "Skill_Spirit_EarthArmor.asset",
                MoteIcon = "Shield", SubMoteIcon = null,
                ColorFrom = new Color(0.62f, 0.40f, 0.14f),   // 황토 → 갈색
                ColorTo = new Color(0.40f, 0.25f, 0.10f),
                Rate = 5f, LifetimeMin = 1.7f, LifetimeMax = 2.2f,
                SizeMin = 0.10f, SizeMax = 0.14f,
                Rise = 0.24f, Orbit = 0.9f, DriftX = 0f,
                MoteAlpha = 0.95f, SpawnRadius = 0.52f, SpawnY = 0.05f,
            },
            new BuffStatusDef
            {
                Suffix = "TideBlessing",
                PrefabName = "vfx_tideblessing_status",
                BuildingPrefabName = null,   // 기획상 건물 칸 비움
                SkillAsset = "Skill_Spirit_TideBlessing.asset",
                MoteIcon = "Cross", SubMoteIcon = "Droplet",
                ColorFrom = new Color(0.02f, 0.55f, 0.62f),   // 청록
                ColorTo = new Color(0.15f, 0.70f, 0.85f),
                Rate = 6f, LifetimeMin = 1.4f, LifetimeMax = 1.7f,
                SizeMin = 0.09f, SizeMax = 0.13f,
                Rise = 0.40f, Orbit = 0.8f, DriftX = 0f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.05f,
            },
            new BuffStatusDef
            {
                Suffix = "RootsOfRegeneration",
                PrefabName = "vfx_rootsofregeneration_status",
                BuildingPrefabName = "vfx_rootsofregeneration_building_status",
                SkillAsset = "Skill_Trans_RootsOfRegeneration.asset",
                MoteIcon = "Cross", SubMoteIcon = "Heart",
                ColorFrom = new Color(0.08f, 0.55f, 0.18f),   // 초록
                ColorTo = new Color(0.35f, 0.80f, 0.28f),
                Rate = 5f, LifetimeMin = 1.7f, LifetimeMax = 2.2f,
                SizeMin = 0.09f, SizeMax = 0.13f,
                Rise = 0.34f, Orbit = 0.7f, DriftX = 0f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.05f,
            },
            new BuffStatusDef
            {
                Suffix = "ForestRoar",
                PrefabName = "vfx_forestroar_status",
                BuildingPrefabName = null,
                SkillAsset = "Skill_Trans_ForestRoar.asset",
                MoteIcon = "Sword", SubMoteIcon = "Claw",
                ColorFrom = new Color(0.72f, 0.10f, 0.08f),   // 어두운 적색 (화염의 주황과 구분)
                ColorTo = new Color(0.45f, 0.05f, 0.06f),
                Rate = 6f, LifetimeMin = 1.4f, LifetimeMax = 1.8f,
                SizeMin = 0.11f, SizeMax = 0.15f,
                Rise = 0.40f, Orbit = 0.6f, DriftX = 0f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.08f,
            },
            new BuffStatusDef
            {
                Suffix = "ForestTailwind",
                PrefabName = "vfx_foresttailwind_status",
                BuildingPrefabName = null,
                SkillAsset = "Skill_Trans_ForestTailwind.asset",
                MoteIcon = "Speed", SubMoteIcon = null,
                ColorFrom = new Color(0.30f, 0.68f, 0.12f),   // 연두 (재생의 깊은 초록과 구분)
                ColorTo = new Color(0.65f, 0.92f, 0.35f),
                Rate = 6f, LifetimeMin = 1.3f, LifetimeMax = 1.7f,
                SizeMin = 0.10f, SizeMax = 0.14f,
                Rise = 0.30f, Orbit = 1.4f, DriftX = 0.10f,
                MoteAlpha = 1f, SpawnRadius = 0.52f, SpawnY = 0.10f,
            },
        };

        // v9 색 통일(효과별): 공격력 빨강·방어력 주황·재생 초록·이동속도 하늘색.
        // 입자 색도 문양과 같은 통일 색으로 맞춘다(시작은 살짝 어둡게).
        private static void ApplyUnifiedColors()
        {
            foreach (BuffStatusDef def in Defs)
            {
                Color main = BuffSymbolMeshFactory.SkillColor(def.Suffix);
                def.ColorTo = main;
                def.ColorFrom = new Color(main.r * 0.72f, main.g * 0.72f, main.b * 0.72f);
            }
        }

        [MenuItem("Hexiege/VFX/강화 상태 VFX C그룹 제작·연결 (유닛 7종 + 건물 2종)")]
        public static void Run()
        {
            // v9: 3D 문양 메시·통일 색 머티리얼 먼저 제작.
            BuffSymbolMeshFactory.EnsureAssets();
            ApplyUnifiedColors();
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            // v5: 상징 모양 제거 — B그룹이 만든 추상 빛 입자 머티리얼 하나만 쓴다.
            Material glowMat = LoadMaterial("Mat_VFX_BuffGlowDot");
            var iconMats = new Dictionary<string, Material>();
            foreach (string icon in new[]
                     { "Sword", "Gear", "Flame", "Claw", "Shield", "Cross", "Droplet", "Heart", "Speed" })
                iconMats[icon] = glowMat;

            foreach (BuffStatusDef def in Defs)
            {
                Material sigilMat = LoadMaterial("Mat_VFX_BuffEffectSigil" + def.Suffix);

                GameObject unitPrefab = BuildStatusPrefab(def, sigilMat, iconMats, false);
                ValidateLoopContract(unitPrefab);
                AssignToSkill(SkillFolder + "/" + def.SkillAsset, "_statusVfxPrefab", unitPrefab);
                Debug.Log("[BUFFSTATUS-VFX] 제작·연결: " + def.PrefabName + " -> "
                          + def.SkillAsset + "._statusVfxPrefab");

                if (def.BuildingPrefabName != null)
                {
                    GameObject buildingPrefab = BuildStatusPrefab(def, sigilMat, iconMats, true);
                    ValidateLoopContract(buildingPrefab);
                    AssignToSkill(SkillFolder + "/" + def.SkillAsset,
                        "_buildingStatusVfxPrefab", buildingPrefab);
                    Debug.Log("[BUFFSTATUS-VFX] 제작·연결: " + def.BuildingPrefabName + " -> "
                              + def.SkillAsset + "._buildingStatusVfxPrefab");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BUFFSTATUS-VFX] C그룹 제작·연결 완료 (유닛 7종 + 건물 2종)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.BuffStatusVfxSetup.RunBatch </summary>
        public static void RunBatch()
        {
            Run();
        }

        /// <summary> 배치 모드 진입점: 제작·연결 후 미리보기 캡처까지 한 번에. </summary>
        public static void RunAndCaptureBatch()
        {
            Run();
            CapturePreview();
        }

        /// <summary> v7: 적용 건물 상태 2종만 재생성(유닛 상태는 건드리지 않음). </summary>
        public static void RunBuildingOnlyBatch()
        {
            BuffSymbolMeshFactory.EnsureAssets();
            ApplyUnifiedColors();
            Material glowMat = LoadMaterial("Mat_VFX_BuffGlowDot");
            var iconMats = new Dictionary<string, Material>();
            foreach (string icon in new[]
                     { "Sword", "Gear", "Flame", "Claw", "Shield", "Cross", "Droplet", "Heart", "Speed" })
                iconMats[icon] = glowMat;
            foreach (BuffStatusDef def in Defs)
            {
                if (def.BuildingPrefabName == null) continue;
                Material sigilMat = LoadMaterial("Mat_VFX_BuffEffectSigil" + def.Suffix);
                GameObject buildingPrefab = BuildStatusPrefab(def, sigilMat, iconMats, true);
                ValidateLoopContract(buildingPrefab);
                AssignToSkill(SkillFolder + "/" + def.SkillAsset,
                    "_buildingStatusVfxPrefab", buildingPrefab);
                Debug.Log("[BUFFSTATUS-VFX] v7 건물 상태 재생성: " + def.BuildingPrefabName);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void RunBuildingAndCaptureBatch()
        {
            RunBuildingOnlyBatch();
            CapturePreview();
        }

        // ====================================================================
        // 프리팹 제작 — 공통 문법 (문양 + 입자), 건물은 크기만 키운다
        // ====================================================================

        private static GameObject BuildStatusPrefab(BuffStatusDef def, Material sigilMat,
            Dictionary<string, Material> iconMats, bool building)
        {
            string prefabName = building ? def.BuildingPrefabName : def.PrefabName;
            float sigilRadius = building ? BuildingSigilRadius : UnitSigilRadius;
            // 건물은 문양 3.3배, 입자 스폰·크기 2.6배, 상승 1.5배, 개수 약 1.7배.
            float moteScale = building ? 1.30f : 1.90f;
            float rateScale = building ? 2.00f : 3.20f;
            // 전술 지령 건물은 생산 속도(톱니)를 중심으로, 나머지는 유닛과 같은 대응.
            string moteIcon = building && def.BuildingMoteIcon != null
                ? def.BuildingMoteIcon : def.MoteIcon;
            string subMoteIcon = building && def.BuildingMoteIcon != null
                ? def.BuildingSubMoteIcon : def.SubMoteIcon;

            var root = new GameObject(prefabName);
            try
            {
                // v4: 발밑 큰 문양 제거 — 힐/중독 상태처럼 몸 주변 작은 입자만 남긴다.

                // v9: 링 제거(건물 실드만 링 유지). 머리 위 3D 메시 문양이 주인공이다.
                // 유닛은 크기 표 배율(키 0.3~0.53)이 곱해지므로 제작 기준(키 1.0)에서 크게 잡는다.
                // 건물은 배율이 없어 실제 건물 높이(0.4~0.77) 위에 띄운다.
                BuffSymbolMeshFactory.AddSymbol(root, building && def.Suffix == "TacticalOrder" ? "TacticalOrderBuilding" : def.Suffix,
                    new Vector3(0f, building ? 1.05f : 1.48f, 0f),
                    building ? 0.34f : 0.40f, 0f, 0f);

                // 효과 아이콘 입자: 주 상징 + 부가 상징 두 겹(B그룹 발동과 같은 대응).
                // 세부 묘사가 있는 아이콘이라 v2 배지 입자보다 크기를 키우되, 채워진
                // 부가 상징(톱니·불꽃 등)이 가는 주 상징(검)을 덮지 않게 주를 더 많고
                // 크게, 부가는 적고 옅게 둔다. 총 방출량은 v2와 비슷하게 나눠 가진다.
                bool hasSub = subMoteIcon != null;
                // v10: tactical building status uses production yellow motes
                Color savedFrom = def.ColorFrom, savedTo = def.ColorTo;
                if (building && def.Suffix == "TacticalOrder")
                {
                    Color main = BuffSymbolMeshFactory.ProductionYellow;
                    def.ColorTo = main;
                    def.ColorFrom = new Color(main.r * 0.72f, main.g * 0.72f, main.b * 0.72f);
                }
                AddMoteLayer(root, "Motes", def, iconMats[moteIcon], moteIcon,
                    def.Rate * (hasSub ? 0.60f : 0.70f) * rateScale,
                    (hasSub ? 1.00f : 1.05f) * IconSizeScale(moteIcon) * moteScale,
                    def.MoteAlpha, building, 3);
                if (hasSub)
                    AddMoteLayer(root, "SubMotes", def, iconMats[subMoteIcon], subMoteIcon,
                        def.Rate * 0.35f * rateScale,
                        0.90f * IconSizeScale(subMoteIcon) * moteScale,
                        def.MoteAlpha * 0.75f, building, 4);

                def.ColorFrom = savedFrom; def.ColorTo = savedTo;
                return SavePrefab(root, PrefabFolder + "/" + prefabName + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 아이콘별 크기 보정 — 검은 가늘어 같은 크기에서 십자처럼 작게 읽히므로 크게,
        // 십자도 살짝 키운다. 채워진 모양(톱니·하트 등)은 그대로 둔다.
        private static float IconSizeScale(string icon)
        {
            return 1f; // v5 추상 입자
        }

        // 효과 아이콘 입자 한 겹 — 몸통 둘레 껍질에서 나선으로 감아 오른다.
        // 아이콘이 뒤집히지 않게 시작 기울기만 제한하고 자체 회전은 주지 않는다.
        private static void AddMoteLayer(GameObject root, string name, BuffStatusDef def,
            Material material, string icon, float rate, float sizeScale, float alpha,
            bool building, int sortingOrder)
        {
            float moteScale = building ? 1.30f : 1.90f;
            AddBillboardLayer(root, name, material, building ? 0.10f : def.SpawnY, sortingOrder, ps =>
            {
                SetLoop(ps, 2f, new ParticleSystem.MinMaxCurve(def.LifetimeMin * (building ? 0.55f : 1f), def.LifetimeMax * (building ? 0.55f : 1f)));
                ParticleSystem.MainModule main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(
                    def.SizeMin * sizeScale, def.SizeMax * sizeScale);
                // 속도결은 오른쪽(+X 흐름 방향)을 향한 모양이라 기울기를 더 좁힌다.
                float tilt = 0f;
                main.startRotation = new ParticleSystem.MinMaxCurve(-tilt, tilt);
                main.startColor = Color.white;
                main.maxParticles = Mathf.CeilToInt(rate * def.LifetimeMax) + 1;
                SetRate(ps, rate);
                SetDiscShape(ps, def.SpawnRadius * (building ? 0.62f : 0.60f), 0.35f, false); // 몸통 주변으로 모은다 // 몸통 둘레 껍질에서 나선 상승
                SetMoteVelocity(ps, def, building ? 0.35f : 1f);
                SetColorCurve(ps, def.ColorFrom, def.ColorTo, new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.12f),
                    new GradientAlphaKey(alpha, 0.80f), new GradientAlphaKey(0f, 1f)
                });
                SetSizeCurve(ps, new[]
                {
                    new Keyframe(0f, 0.75f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0.8f)
                });
            });
        }

        private static void SetMoteVelocity(ParticleSystem ps, BuffStatusDef def, float riseScale)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            // 물결도 상수 상승으로 둔다 — 상승→낙하 속도 곡선은 캡처에서 입자가
            // 발밑에만 머물러 나선 상승이 읽히지 않았다(v2부터 있던 문제).
            velocity.y = new ParticleSystem.MinMaxCurve(def.Rise * riseScale);
            if (def.DriftX > 0f)
                velocity.x = new ParticleSystem.MinMaxCurve(def.DriftX * riseScale);
            if (def.Orbit > 0f)
                velocity.orbitalY = new ParticleSystem.MinMaxCurve(def.Orbit);
        }

        // ====================================================================
        // 공유 머티리얼 불러오기 · 스킬 자산 연결
        // ====================================================================

        private static Material LoadMaterial(string name)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + name + ".mat");
            if (mat == null)
                throw new InvalidOperationException(
                    "공유 효과 머티리얼이 없습니다(B그룹 제작 먼저 필요): " + name);
            return mat;
        }

        private static void AssignToSkill(string skillAssetPath, string propertyName, GameObject prefab)
        {
            UnityEngine.Object skill = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(skillAssetPath);
            if (skill == null) throw new InvalidOperationException("스킬 자산이 없습니다: " + skillAssetPath);

            var so = new SerializedObject(skill);
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException("스킬 자산에 칸이 없습니다: " + skillAssetPath + " " + propertyName);
            property.objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skill);
        }

        // ====================================================================
        // 레이어 공통 도우미 (A·B그룹과 같은 방식)
        // ====================================================================

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null) throw new InvalidOperationException("프리팹 저장 실패: " + path);
            return prefab;
        }

        // 바닥에 눕는 레이어 — 공습 방식: 레이어 X 90도 회전 + Billboard 정렬 Local.
        private static void AddGroundLayer(GameObject root, string name, Material material,
            float yOffset, int sortingOrder, Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem ps = CreateParticleSystem(go);
            configure(ps);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            // 정렬 Local(2): 열거형 이름이 Unity 버전에 따라 달라 직렬화 필드로 직접 넣는다(View 0 · World 1 · Local 2).
            var rendererSo = new SerializedObject(renderer);
            rendererSo.FindProperty("m_RenderAlignment").intValue = 2;
            rendererSo.ApplyModifiedPropertiesWithoutUndo();
            FinishRenderer(renderer, material, sortingOrder);
        }

        // 카메라를 보는 레이어(떠오르는 입자).
        private static void AddBillboardLayer(GameObject root, string name, Material material,
            float yOffset, int sortingOrder, Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            ParticleSystem ps = CreateParticleSystem(go);
            configure(ps);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            FinishRenderer(renderer, material, sortingOrder);
        }

        private static ParticleSystem CreateParticleSystem(GameObject go)
        {
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.startSpeed = 0f;
            // 기본 Shape(콘)가 켜져 있으면 입자가 중심에서 벗어나 스폰된다. 필요한 레이어만 켠다.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            return ps;
        }

        private static void FinishRenderer(ParticleSystemRenderer renderer, Material material, int sortingOrder)
        {
            renderer.material = material;
            renderer.sortingOrder = sortingOrder;
            renderer.maxParticleSize = 1f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // 상태 이펙트 계약의 루프 설정 — Burst 없이 Rate만, 시작 즉시 차 보이게 Prewarm.
        private static void SetLoop(ParticleSystem ps, float duration, ParticleSystem.MinMaxCurve lifetime)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = duration;
            main.startLifetime = lifetime;
            SetRate(ps, 1f); // configure에서 덮어쓴다
        }

        private static void SetRate(ParticleSystem ps, float rate)
        {
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = rate;
        }

        // 원형 방출 모양을 지면에 눕힌다.
        private static void SetDiscShape(ParticleSystem ps, float radius, float radiusThickness, bool groundLayer)
        {
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = radiusThickness;
            shape.rotation = groundLayer ? Vector3.zero : new Vector3(90f, 0f, 0f);
        }

        private static void SetColorCurve(ParticleSystem ps, Color from, Color to, GradientAlphaKey[] alphaKeys)
        {
            ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                alphaKeys);
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeCurve(ParticleSystem ps, Keyframe[] keys)
        {
            ParticleSystem.SizeOverLifetimeModule module = ps.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ====================================================================
        // 계약 검증 — 상태 이펙트 계약(계약 1·12·14)
        // ====================================================================

        private static void ValidateLoopContract(GameObject prefab)
        {
            if (prefab.GetComponentInChildren<AudioSource>(true) != null)
                throw new InvalidOperationException("[BUFFSTATUS-VFX] AudioSource 금지 위반: " + prefab.name);
            foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                if (!main.loop || main.stopAction != ParticleSystemStopAction.None
                    || main.simulationSpace != ParticleSystemSimulationSpace.Local
                    || main.scalingMode != ParticleSystemScalingMode.Hierarchy
                    || ps.emission.burstCount != 0)
                {
                    throw new InvalidOperationException(
                        "[BUFFSTATUS-VFX] 상태 계약 위반: " + prefab.name + "/" + ps.name);
                }
            }
            Debug.Log("[BUFFSTATUS-VFX] 상태 계약 확인: " + prefab.name);
        }

        // ====================================================================
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        // 캡처 시점(초) — Prewarm 뒤 입자가 고루 찬 상태.
        private const float CaptureTime = 2.5f;

        [MenuItem("Hexiege/VFX/강화 상태 VFX C그룹 미리보기 캡처")]
        public static void CapturePreview()
        {
            var unitPrefabs = new GameObject[Defs.Length];
            for (int i = 0; i < Defs.Length; i++)
                unitPrefabs[i] = LoadPrefab(PrefabFolder + "/" + Defs[i].PrefabName + ".prefab");
            var buildingDefs = new List<BuffStatusDef>();
            var buildingPrefabs = new List<GameObject>();
            foreach (BuffStatusDef def in Defs)
            {
                if (def.BuildingPrefabName == null) continue;
                buildingDefs.Add(def);
                buildingPrefabs.Add(LoadPrefab(PrefabFolder + "/" + def.BuildingPrefabName + ".prefab"));
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 — 밝은 헥스 타일에서 문양·입자가 읽히는지 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(4f, 1f, 4f),
                new Color(0.72f, 0.74f, 0.70f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);

            // 개별 캡처: 유닛 자리표시(몸통 지름 0.36·키 약 0.95) 위에 한 종씩.
            GameObject[] unitStage = CreateUnitStage(Vector3.zero);
            camera.orthographicSize = 0.95f;
            cameraGo.transform.position = new Vector3(0f, 6f, -5.1f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.25f, 0.15f));
            for (int i = 0; i < unitPrefabs.Length; i++)
            {
                Capture(camera, new[] { (unitPrefabs[i], Vector3.zero) },
                    "BuffStatusVfxPreviewV7_" + Defs[i].Suffix + ".png", 720, 720);
            }
            foreach (GameObject go in unitStage) UnityEngine.Object.DestroyImmediate(go);

            // 합성 캡처: 7종을 4+3 격자로 한 장에(위 줄 전술·화염·대지·물결, 아래 줄 재생·포효·순풍).
            var items = new (GameObject prefab, Vector3 position)[Defs.Length];
            var stages = new List<GameObject>();
            for (int i = 0; i < Defs.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var pos = new Vector3((col - 1.5f) * 1.45f, 0f, (0.5f - row) * 2.0f);
                if (row == 1) pos.x += 0.725f; // 아래 줄 3종 가운데 정렬
                items[i] = (unitPrefabs[i], pos);
                stages.AddRange(CreateUnitStage(pos));
            }
            camera.orthographicSize = 2.45f;
            cameraGo.transform.position = new Vector3(0f, 12f, -10.2f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.2f, 0.3f));
            Capture(camera, items, "BuffStatusVfxPreviewV7_Combined.png", 1280, 860);
            foreach (GameObject go in stages) UnityEngine.Object.DestroyImmediate(go);

            // 겹침 캡처: 같은 상태(화염의 축복 — 방출량 최다) 유닛 6기가 붙어 있을 때.
            var overlapItems = new (GameObject prefab, Vector3 position)[6];
            var overlapStages = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                var pos = new Vector3((i % 3 - 1) * 0.55f, 0f, (0.5f - i / 3) * 0.7f);
                overlapItems[i] = (unitPrefabs[1], pos);
                overlapStages.AddRange(CreateUnitStage(pos));
            }
            camera.orthographicSize = 1.55f;
            cameraGo.transform.position = new Vector3(0f, 8f, -6.8f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.2f, 0.2f));
            Capture(camera, overlapItems, "BuffStatusVfxPreviewV7_Overlap.png", 1280, 860);
            foreach (GameObject go in overlapStages) UnityEngine.Object.DestroyImmediate(go);

            // 건물 개별 캡처: 반경 1 타일 원판 + 건물 자리표시.
            GameObject[] buildingStage = CreateBuildingStage(Vector3.zero);
            camera.orthographicSize = 2.2f;
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.2f, 0.3f));
            for (int i = 0; i < buildingPrefabs.Count; i++)
            {
                Capture(camera, new[] { (buildingPrefabs[i], Vector3.zero) },
                    "BuffStatusVfxPreviewV7_" + buildingDefs[i].Suffix + "Building.png", 960, 720);
            }
            foreach (GameObject go in buildingStage) UnityEngine.Object.DestroyImmediate(go);

            // 건물 합성 캡처: 전술·재생 건물 상태를 나란히.
            var buildingItems = new (GameObject prefab, Vector3 position)[buildingPrefabs.Count];
            var buildingStages = new List<GameObject>();
            for (int i = 0; i < buildingPrefabs.Count; i++)
            {
                var pos = new Vector3((i - 0.5f) * 3.0f, 0f, 0f);
                buildingItems[i] = (buildingPrefabs[i], pos);
                buildingStages.AddRange(CreateBuildingStage(pos));
            }
            camera.orthographicSize = 2.5f;
            cameraGo.transform.position = new Vector3(0f, 12f, -10.2f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.2f, 0.3f));
            Capture(camera, buildingItems, "BuffStatusVfxPreviewV7_BuildingCombined.png", 1280, 720);
            foreach (GameObject go in buildingStages) UnityEngine.Object.DestroyImmediate(go);

            Debug.Log("[BUFFSTATUS-VFX] 미리보기 캡처 완료 (프로젝트 루트 BuffStatusVfxPreviewV7_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.BuffStatusVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        // 유닛 자리표시: 반경 0.5 기준 원판 + 몸통 + 머리.
        private static GameObject[] CreateUnitStage(Vector3 center)
        {
            return new[]
            {
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, -0.05f, 0f),
                    new Vector3(1.09f, 0.025f, 1.09f), new Color(0.16f, 0.22f, 0.26f)),
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, -0.04f, 0f),
                    new Vector3(1f, 0.025f, 1f), new Color(0.78f, 0.76f, 0.72f)),
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, 0.32f, 0f),
                    new Vector3(0.36f, 0.32f, 0.36f), new Color(0.45f, 0.50f, 0.55f)),
                CreatePrimitive(PrimitiveType.Sphere, center + new Vector3(0f, 0.80f, 0f),
                    new Vector3(0.34f, 0.34f, 0.34f), new Color(0.60f, 0.64f, 0.68f)),
            };
        }

        // 건물 자리표시: 반경 1 타일 원판 + 건물 몸통·지붕.
        private static GameObject[] CreateBuildingStage(Vector3 center)
        {
            return new[]
            {
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, -0.05f, 0f),
                    new Vector3(2.18f, 0.025f, 2.18f), new Color(0.16f, 0.22f, 0.26f)),
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, -0.04f, 0f),
                    new Vector3(2f, 0.025f, 2f), new Color(0.78f, 0.76f, 0.72f)),
                CreatePrimitive(PrimitiveType.Cube, center + new Vector3(0f, 0.40f, 0f),
                    new Vector3(0.85f, 0.80f, 0.85f), new Color(0.45f, 0.50f, 0.55f)),
                CreatePrimitive(PrimitiveType.Cylinder, center + new Vector3(0f, 0.95f, 0f),
                    new Vector3(0.55f, 0.30f, 0.55f), new Color(0.60f, 0.64f, 0.68f)),
            };
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException("프리팹이 없습니다. 먼저 제작 메뉴를 실행하세요: " + path);
            return prefab;
        }

        private static void Capture(Camera camera, (GameObject prefab, Vector3 position)[] items,
            string fileName, int width, int height)
        {
            var instances = new GameObject[items.Length];
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    instances[i] = UnityEngine.Object.Instantiate(items[i].prefab);
                    instances[i].transform.position = items[i].position;
                    foreach (ParticleSystem ps in instances[i].GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.Simulate(CaptureTime, false, true, true);
                        ps.Pause(true);
                    }
                }

                var rt = new RenderTexture(width, height, 24);
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                string path = Path.Combine(UnityEngine.Application.dataPath, "..", fileName);
                File.WriteAllBytes(path, image.EncodeToPNG());
                camera.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally
            {
                foreach (GameObject instance in instances)
                    if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static GameObject CreatePrimitive(PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.position = position;
            go.transform.localScale = scale;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader);
            go.GetComponent<Renderer>().material = material;
            material.color = color;
            return go;
        }
    }
}
