// ============================================================================
// BuffCastVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 지원 스킬 VFX B그룹: 맵 전체 강화 7종의 발동 연출을 코드로 제작하고
// 각 스킬 자산의 발동 VFX 칸(_activationVfxPrefab)에 연결한다. 2026-12-13 기획 승인(사용자).
//
// 무엇을 만드나:
//   · 프리팹 7개: Assets/_Project/Prefabs/VFX/Skills/
//       vfx_tacticalorder_cast.prefab       (전술 지령 V16 — 금색, 육각 링으로 각진 느낌)
//       vfx_flameblessing_cast.prefab       (화염의 축복 V23 — 주황→붉은빛)
//       vfx_eartharmor_cast.prefab          (대지의 갑주 V24 — 황토→갈색)
//       vfx_tideblessing_cast.prefab        (물결의 가호 V25 — 청록→옅은 하늘색)
//       vfx_rootsofregeneration_cast.prefab (재생의 뿌리 V15 — 초록)
//       vfx_forestroar_cast.prefab          (숲의 포효 V13 — 붉은 기운)
//       vfx_foresttailwind_cast.prefab      (숲의 순풍 V12 — 연두/바람, 입자 회전)
//   · 연결: Skill_Human_TacticalOrder / Skill_Spirit_FlameBlessing /
//           Skill_Spirit_EarthArmor / Skill_Spirit_TideBlessing /
//           Skill_Trans_RootsOfRegeneration / Skill_Trans_ForestRoar /
//           Skill_Trans_ForestTailwind 의 _activationVfxPrefab.
//           (유닛·건물 상태 칸은 C그룹 몫이라 건드리지 않는다)
//   · 텍스처 1장 + 머티리얼 1개(전술 지령 육각 링 전용):
//       Assets/_Project/Art/VFX/BuffCast/tex_vfx_buff_hexring.png
//       Assets/_Project/Materials/VFX/Mat_VFX_BuffHexRing.mat (PuffCloud 복제 — 알파 블렌드)
//     나머지 레이어는 A그룹 공통 자산 재사용(읽기만, 수정 없음):
//       Mat_VFX_ZoneRing(얇은 링) · Mat_VFX_SmokePuff(부드러운 덩어리)
//   · v3 보완(사용자 피드백 2026-12-13): 스킬 이름/배지가 아니라 "강화 효과 자체"를
//     모양으로 표현한다. 색은 스킬 색 유지 → 색 + 효과 모양으로 구분.
//     효과 상징 텍스처/머티리얼을 새로 만들어 공유 위치에 둔다(상태 표시 보완에서 재사용 예정):
//       Assets/_Project/Art/VFX/BuffEffect/tex_vfx_buffeffect_icon_<sword|gear|flame|claw|
//         shield|cross|droplet|heart|speed>.png            (입자용 효과 아이콘 9종, 흰색 실루엣)
//       Assets/_Project/Art/VFX/BuffEffect/tex_vfx_buffeffect_sigil_<스킬키>.png
//                                                            (지면 문양 7종: 링 + 효과 상징 조합)
//       Assets/_Project/Materials/VFX/Mat_VFX_BuffEffectIcon<이름>.mat
//       Assets/_Project/Materials/VFX/Mat_VFX_BuffEffectSigil<스킬>.mat
//     실제 효과(스킬 자산 _statusKind/_extraEffects 확인 2026-12-13)와 모양 대응:
//       전술 지령   공격력 1.5배 + 생산 속도 1.5배      → 검 + 톱니
//       화염의 축복 공격력 1.5배                        → 검 + 불꽃
//       대지의 갑주 받는 피해 0.7배(피해 감소)          → 방패
//       물결의 가호 재생 20/초 + 받는 회복 1.25배(유닛) → 물방울 + 십자
//       재생의 뿌리 재생 20/초(건물 40) + 회복 1.5배    → 하트 + 십자 (건물까지·증폭이 더 큼)
//       숲의 포효   공격력 1.5배                        → 검 + 발톱
//       숲의 순풍   이동 속도 1.3배                     → 속도결(겹화살표+속도선)
//     같은 효과(공격 3종·재생 2종)는 공통 상징(검/십자)을 공유하고 부가 상징으로 가른다.
//
// 연출 문법(7종 공통, 색과 입자 성격만 스킬별):
//   시전 건물 발밑에서 얇은 고리가 한 번 퍼지는 약 0.9초 1회 연출.
//   · CastRing  — 주 고리: 반경 약 0.3 → 1.4(건물 타일 반경 1보다 살짝 크게)로 퍼지며 사라짐.
//   · EchoRing  — 0.14초 늦게 따라 퍼지는 옅은 보조 고리(반경 약 1.12).
//   · CenterGlow— 발밑 중심의 옅은 빛 번짐(알파 블렌드 덩어리 텍스처).
//   · SigilBadge— 고리 안쪽 건물 발밑 효과 문양(반경 약 1.0): 고리가 퍼지는 동안
//                 0.05초에 나타나 잠시 머물다 0.85초까지 사라짐. 얇고 옅게 깔아 건물을 가리지 않음.
//   · RisingMotes— 고리 안쪽에서 효과 모양 입자가 떠오름(주 상징 + 부가 상징 2겹).
//
// 규격 (SkillVFXDesign 2절 공통 · VFXSFXGuide 코드 계약: 즉시 발동 = 시전 건물 타일 중심
// 1회, 배율 1, 원하는 화면 크기 그대로):
//   · 일곱 스킬 모두 _radius 0이라 코드 배율이 1이다 — 프리팹을 원하는 월드 크기로 제작한다.
//   · 바닥층은 공습 방식(Billboard + 정렬 Local + 레이어 X 90도)으로 눕힌다 — 쿼드 크기 = 월드 크기.
//   · 링 텍스처 가장 진한 선 바깥 = 반폭 96%(A그룹 tex_vfx_zone_ring와 한 쌍)라
//     입자 크기 = 지름 ÷ 0.96. 육각 링도 같은 비율(꼭짓점 기준).
//   · 모든 파티클 Looping OFF 1회 · Simulation Local · Scaling Hierarchy ·
//     루트 피벗 = 시전 건물 타일 중심 지면(게임이 +0.06), 바닥층 로컬 Y 0 이상,
//     팀 색 없음, AudioSource 없음. 밝은 타일에서 읽히게 알파 블렌드 + 진한 색.
//
// 다시 실행하면 같은 경로 에셋을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 재실행.
// 미리보기 캡처(CapturePreview): 격리 씬(밝은 지면 + 반경 1 타일 원판 + 건물 자리표시)에
// 7종을 각각 + 7종 합성 격자로 시뮬레이션해 PNG 8장을 프로젝트 루트에 저장한다.
// ============================================================================

using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class BuffCastVfxSetup
    {
        private const string TextureFolder = "Assets/_Project/Art/VFX/BuffCast";
        // 효과 상징 공유 폴더 — 상태 표시(C그룹) 보완에서도 재사용할 위치.
        private const string EffectTextureFolder = "Assets/_Project/Art/VFX/BuffEffect";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";
        private const string SkillFolder = "Assets/_Project/Resources/Config/Skills";

        // 주 고리가 다 퍼졌을 때의 반경(월드) — 건물 타일(반경 1)보다 살짝 크게.
        private const float RingRadius = 0.44f; // v7: v5 크기 복원
        // 보조 고리 반경.
        private const float EchoRadius = 0.34f;
        // 링 텍스처에서 가장 진한 선 바깥 가장자리의 반폭 비율(A그룹 링 텍스처와 한 쌍).
        private const float RingOuterRatio = 0.96f;
        // 전체 연출 길이(초).
        private const float CastDuration = 0.90f;
        // 효과 문양 지름(월드) — 문양 링이 텍스처 반폭 0.90 지점이라 보이는 반경은 약 0.95.
        private const float SigilDiameter = 2.10f;

        // 효과 아이콘 이름(텍스처/머티리얼 파일명에 그대로 쓴다).
        private static readonly string[] EffectIcons =
            { "Sword", "Gear", "Flame", "Claw", "Shield", "Cross", "Droplet", "Heart", "Speed" };

        // 스킬별 정의 — 색 방향(시작→끝)과 입자 성격만 다르고 문법은 같다.
        private sealed class BuffCastDef
        {
            public string PrefabName;
            public string SkillAsset;
            public Color ColorFrom;
            public Color ColorTo;
            public bool HexRing;        // 전술 지령만 육각 링(각진 느낌)
            public string SigilKey;      // 문양 텍스처 파일명 키(소문자 스킬명)
            public string SigilMaterial; // 효과 문양 머티리얼 이름
            public string MoteIcon;      // 주 효과 아이콘 이름(EffectIcons 중 하나)
            public string SubMoteIcon;   // 부가 효과 아이콘 이름(null이면 한 겹만)
            public int MoteCount;
            public float MoteSizeMin;
            public float MoteSizeMax;
            public float MoteRise;      // 떠오르는 속도
            public float MoteAlpha;
            public float MoteOrbit;     // Y축 회전 속도(순풍 바람 느낌, 0이면 없음)
            public float MoteSpread;    // 입자 스폰 반경
        }

        private static readonly BuffCastDef[] Defs =
        {
            new BuffCastDef
            {
                PrefabName = "vfx_tacticalorder_cast",
                SkillAsset = "Skill_Human_TacticalOrder.asset",
                ColorFrom = new Color(0.78f, 0.48f, 0.04f),   // 금색
                ColorTo = new Color(0.95f, 0.68f, 0.15f),
                HexRing = true,
                SigilKey = "tacticalorder", SigilMaterial = "Mat_VFX_BuffEffectSigilTacticalOrder",
                MoteIcon = "Sword", SubMoteIcon = "Gear",
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.70f, MoteAlpha = 0.95f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_flameblessing_cast",
                SkillAsset = "Skill_Spirit_FlameBlessing.asset",
                ColorFrom = new Color(1.00f, 0.45f, 0.08f),   // 주황 → 붉은빛
                ColorTo = new Color(0.85f, 0.12f, 0.05f),
                HexRing = false,
                SigilKey = "flameblessing", SigilMaterial = "Mat_VFX_BuffEffectSigilFlameBlessing",
                MoteIcon = "Sword", SubMoteIcon = "Flame",
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 1.00f, MoteAlpha = 0.95f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_eartharmor_cast",
                SkillAsset = "Skill_Spirit_EarthArmor.asset",
                ColorFrom = new Color(0.72f, 0.48f, 0.16f),   // 황토 → 갈색
                ColorTo = new Color(0.42f, 0.26f, 0.10f),
                HexRing = false,
                SigilKey = "eartharmor", SigilMaterial = "Mat_VFX_BuffEffectSigilEarthArmor",
                MoteIcon = "Shield", SubMoteIcon = null,
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.45f, MoteAlpha = 0.85f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_tideblessing_cast",
                SkillAsset = "Skill_Spirit_TideBlessing.asset",
                ColorFrom = new Color(0.05f, 0.62f, 0.66f),   // 청록 → 옅은 하늘색
                ColorTo = new Color(0.35f, 0.75f, 0.92f),
                HexRing = false,
                SigilKey = "tideblessing", SigilMaterial = "Mat_VFX_BuffEffectSigilTideBlessing",
                MoteIcon = "Cross", SubMoteIcon = "Droplet",
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.60f, MoteAlpha = 0.90f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_rootsofregeneration_cast",
                SkillAsset = "Skill_Trans_RootsOfRegeneration.asset",
                ColorFrom = new Color(0.12f, 0.62f, 0.22f),   // 초록
                ColorTo = new Color(0.45f, 0.85f, 0.35f),
                HexRing = false,
                SigilKey = "rootsofregeneration", SigilMaterial = "Mat_VFX_BuffEffectSigilRootsOfRegeneration",
                MoteIcon = "Cross", SubMoteIcon = "Heart",
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.55f, MoteAlpha = 0.90f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_forestroar_cast",
                SkillAsset = "Skill_Trans_ForestRoar.asset",
                ColorFrom = new Color(0.85f, 0.18f, 0.10f),   // 붉은 기운
                ColorTo = new Color(0.55f, 0.08f, 0.08f),
                HexRing = false,
                SigilKey = "forestroar", SigilMaterial = "Mat_VFX_BuffEffectSigilForestRoar",
                MoteIcon = "Sword", SubMoteIcon = "Claw",
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.85f, MoteAlpha = 0.85f, MoteOrbit = 0f, MoteSpread = 0.32f,
            },
            new BuffCastDef
            {
                PrefabName = "vfx_foresttailwind_cast",
                SkillAsset = "Skill_Trans_ForestTailwind.asset",
                ColorFrom = new Color(0.35f, 0.72f, 0.15f),   // 연두/바람
                ColorTo = new Color(0.75f, 0.95f, 0.45f),
                HexRing = false,
                SigilKey = "foresttailwind", SigilMaterial = "Mat_VFX_BuffEffectSigilForestTailwind",
                MoteIcon = "Speed", SubMoteIcon = null,
                MoteCount = 16, MoteSizeMin = 0.08f, MoteSizeMax = 0.14f,
                MoteRise = 0.50f, MoteAlpha = 0.90f, MoteOrbit = 1.6f, MoteSpread = 0.32f,
            },
        };

        private static string SkillKeyOf(BuffCastDef def)
        {
            switch (def.SigilKey)
            {
                case "tacticalorder": return "TacticalOrder";
                case "flameblessing": return "FlameBlessing";
                case "eartharmor": return "EarthArmor";
                case "tideblessing": return "TideBlessing";
                case "rootsofregeneration": return "RootsOfRegeneration";
                case "forestroar": return "ForestRoar";
                case "foresttailwind": return "ForestTailwind";
                default: throw new System.ArgumentException("알 수 없는 스킬: " + def.SigilKey);
            }
        }

        [MenuItem("Hexiege/VFX/강화 발동 VFX B그룹 제작·연결 (맵 전체 강화 7종)")]
        public static void Run()
        {
            // v9: 3D 문양 메시·통일 색 머티리얼 먼저 제작하고 입자 색도 통일한다.
            BuffSymbolMeshFactory.EnsureAssets();
            foreach (BuffCastDef def in Defs)
            {
                Color main = BuffSymbolMeshFactory.SkillColor(SkillKeyOf(def));
                def.ColorTo = main;
                def.ColorFrom = new Color(main.r * 0.72f, main.g * 0.72f, main.b * 0.72f);
            }
            EnsureFolder(TextureFolder);
            EnsureFolder(EffectTextureFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            // 전술 지령 육각 링 + 효과 상징(아이콘 9종·문양 7종) 텍스처를 절차 생성하고,
            // 나머지 레이어는 A그룹 공통 머티리얼 재사용.
            SaveTexture(MakeHexRingTexture(), TextureFolder + "/tex_vfx_buff_hexring.png");
            SaveTexture(MakeRayTexture(), TextureFolder + "/tex_vfx_buff_lightray.png");
            SaveTexture(MakeGlowDotTexture(), TextureFolder + "/tex_vfx_buff_glowdot.png");
            foreach (string icon in EffectIcons)
                SaveTexture(MakeIconTexture(icon),
                    EffectTextureFolder + "/tex_vfx_buffeffect_icon_" + icon.ToLowerInvariant() + ".png");
            foreach (BuffCastDef def in Defs)
                SaveTexture(MakeSigilTexture(def.SigilKey),
                    EffectTextureFolder + "/tex_vfx_buffeffect_sigil_" + def.SigilKey + ".png");
            AssetDatabase.Refresh();

            Texture2D hexRingTex = LoadTexture(TextureFolder + "/tex_vfx_buff_hexring.png");
            Material hexRingMat = MakeMaterial("Mat_VFX_BuffHexRing", "Mat_VFX_PuffCloud", hexRingTex);
            Material ringMat = LoadMaterial("Mat_VFX_ZoneRing");
            Material puffMat = LoadMaterial("Mat_VFX_SmokePuff");
            Texture2D glowTex = LoadTexture(TextureFolder + "/tex_vfx_buff_glowdot.png");
            Material glowMat = MakeMaterial("Mat_VFX_BuffGlowDot", "Mat_VFX_PuffCloud", glowTex);

            // 효과 아이콘/문양 머티리얼(알파 블렌드 원본 복제 — 흰색 실루엣에 파티클 색이 곱해진다).
            var iconMats = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (string icon in EffectIcons)
            {
                Texture2D tex = LoadTexture(
                    EffectTextureFolder + "/tex_vfx_buffeffect_icon_" + icon.ToLowerInvariant() + ".png");
                iconMats[icon] = MakeMaterial("Mat_VFX_BuffEffectIcon" + icon, "Mat_VFX_PuffCloud", tex);
            }

            foreach (BuffCastDef def in Defs)
            {
                Texture2D sigilTex = LoadTexture(
                    EffectTextureFolder + "/tex_vfx_buffeffect_sigil_" + def.SigilKey + ".png");
                MakeMaterial(def.SigilMaterial, "Mat_VFX_PuffCloud", sigilTex); // 문양 머티리얼은 자산 유지용
                Texture2D rayTex = LoadTexture(TextureFolder + "/tex_vfx_buff_lightray.png");
                Material sigilMat = MakeMaterial("Mat_VFX_BuffLightRay", "Mat_VFX_PuffCloud", rayTex); // 밝은 타일에서도 보이게 알파 블렌드
                Material moteMat = glowMat; // v5: 상징 모양 제거, 추상 빛 입자
                Material subMoteMat = def.SubMoteIcon != null ? glowMat : null;
                GameObject prefab = BuildCastPrefab(def, def.HexRing ? hexRingMat : ringMat, puffMat,
                    sigilMat, moteMat, subMoteMat);
                ValidateOneShot(prefab);
                AssignToSkill(SkillFolder + "/" + def.SkillAsset, "_activationVfxPrefab", prefab);
                Debug.Log("[BUFFCAST-VFX] 제작·연결: " + def.PrefabName + " -> " + def.SkillAsset
                          + "._activationVfxPrefab");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BUFFCAST-VFX] B그룹 제작·연결 완료 (7종)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.BuffCastVfxSetup.RunBatch </summary>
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

        // ====================================================================
        // 텍스처 절차 생성 (육각 링 — 전술 지령의 각진 느낌)
        // ====================================================================

        // 얇은 육각 링: 가장 진한 선 바깥 가장자리(꼭짓점 기준) = 반폭 RingOuterRatio(0.96),
        // 안쪽 옅은 채움, 바깥 꼬리는 반폭 0.995에서 0. A그룹 원형 링과 같은 비율 규격.
        private static Texture2D MakeHexRingTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                // 평평한 위·아래 변을 가진 육각형 거리(꼭짓점 반경 1 기준 0~1).
                float ax = Mathf.Abs(u) * 2f;
                float ay = Mathf.Abs(v) * 2f;
                float d = Mathf.Max(0.8660254f * ax + 0.5f * ay, ay) / 0.8660254f;
                float fill = 0.02f * (1f - Smooth01(0.70f, 0.95f, d));
                float band = Smooth01(0.905f, 0.945f, d) * (1f - Smooth01(RingOuterRatio, 0.995f, d));
                float alpha = Mathf.Clamp01(fill + band * 0.95f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }


        // 빛 광선 한 줄기 — 중심에서 오른쪽(+x)으로 뻗는 부드러운 띠.
        // 입자를 무작위 회전시켜 방사형 광선으로 쓴다.
        // v5 추상 빛 입자: 중심이 밝고 가장자리로 옅어지는 둥근 점.
        private static Texture2D MakeGlowDotTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeRayTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;   // -1..1, 0이 건물 중심
                float v = (y + 0.5f) / size * 2f - 1f;
                float along = u < 0f ? 0f : Mathf.Pow(1f - u, 0.65f) * Smooth01(0f, 0.10f, u);
                float band = Mathf.Exp(-v * v / (2f * 0.12f * 0.12f));
                float alpha = Mathf.Clamp01(along * band);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // ====================================================================
        // 효과 상징 텍스처 절차 생성 (v3 — 흰색 실루엣, 색은 파티클 색이 곱해진다)
        // 좌표계: 텍스처 중심 (0,0), 반폭 1, y 위쪽. SDF(부호 거리) < 0 이 도형 안쪽.
        // 상태 표시(C그룹) 보완에서도 같은 텍스처/머티리얼을 재사용할 수 있게
        // BuffEffect 폴더에 공유 자산으로 둔다.
        // ====================================================================

        // 입자용 효과 아이콘 한 장(256) — 도형이 반폭 약 0.88까지 차게 그린다.
        private static Texture2D MakeIconTexture(string icon)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float alpha = Aa(IconSdf(icon, u, v, 0.88f), 0.016f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 지면 문양 한 장(512) — 바깥 링 + 효과 상징 조합.
        // 공통 상징(검/십자)은 진하게, 부가 상징(톱니/불꽃/발톱/물방울/하트)은 옅게 뒤에 깐다.
        private static Texture2D MakeSigilTexture(string sigilKey)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                const float w = 0.008f;
                float a = Mathf.Max(Aa(Mathf.Abs(r - 0.90f) - 0.035f, w) * 0.95f,
                                    Aa(Mathf.Abs(r - 0.78f) - 0.016f, w) * 0.55f);
                switch (sigilKey)
                {
                    case "tacticalorder": // 공격력 + 생산 속도: 톱니 뒤에 검
                        Layer(ref a, IconSdf("Gear", u, v, 0.80f), 0.75f, w);
                        Cut(ref a, IconSdf("Sword", u, v, 0.74f), w);
                        Layer(ref a, IconSdf("Sword", u, v, 0.74f), 1f, w);
                        break;
                    case "flameblessing": // 공격력: 불꽃 뒤에 검
                        Layer(ref a, IconSdf("Flame", u, v, 0.92f), 0.58f, w);
                        Cut(ref a, IconSdf("Sword", u, v, 0.74f), w);
                        Layer(ref a, IconSdf("Sword", u, v, 0.74f), 1f, w);
                        break;
                    case "eartharmor": // 받는 피해 감소: 방패 + 안쪽 테두리·마름모 홈
                        Layer(ref a, IconSdf("Shield", u, v, 0.82f), 0.92f, w);
                        float band = Mathf.Max(IconSdf("Shield", u, v, 0.72f),
                                               -IconSdf("Shield", u, v, 0.63f));
                        a *= 1f - Aa(band, w) * 0.85f;
                        a *= 1f - Aa(Mathf.Abs(u) + Mathf.Abs(v + 0.02f) - 0.19f, w);
                        break;
                    case "tideblessing": // 재생 + 회복 증폭(유닛): 물방울 안에 십자
                        Layer(ref a, IconSdf("Droplet", u, v, 0.90f), 0.65f, w);
                        Cut(ref a, IconSdf("Cross", u, v, 0.52f), w);
                        Layer(ref a, IconSdf("Cross", u, v, 0.52f), 1f, w);
                        break;
                    case "rootsofregeneration": // 재생 + 회복 증폭(건물까지·더 큼): 하트 안에 십자
                        Layer(ref a, IconSdf("Heart", u, v, 0.88f), 0.68f, w);
                        Cut(ref a, IconSdf("Cross", u, v, 0.50f), w);
                        Layer(ref a, IconSdf("Cross", u, v, 0.50f), 1f, w);
                        break;
                    case "forestroar": // 공격력: 발톱 자국 뒤에 검
                        Layer(ref a, IconSdf("Claw", u, v, 0.80f), 0.62f, w);
                        Cut(ref a, IconSdf("Sword", u, v, 0.74f), w);
                        Layer(ref a, IconSdf("Sword", u, v, 0.74f), 1f, w);
                        break;
                    case "foresttailwind": // 이동 속도: 속도결
                        Layer(ref a, IconSdf("Speed", u, v, 0.94f), 1f, w);
                        break;
                    default:
                        throw new InvalidOperationException("알 수 없는 문양 키: " + sigilKey);
                }
                // 둘레 효과 아이콘 4개(대각선) — 중심 문양이 건물에 가려도 앞·옆 아이콘으로 효과가 읽힌다.
                string rimIcon = sigilKey == "eartharmor" ? "Shield"
                    : sigilKey == "tideblessing" || sigilKey == "rootsofregeneration" ? "Cross"
                    : sigilKey == "foresttailwind" ? "Speed" : "Sword";
                for (int i = 0; i < 4; i++)
                {
                    float ox = (i % 2 == 0 ? -0.52f : 0.52f);
                    float oy = (i < 2 ? -0.52f : 0.52f);
                    Cut(ref a, IconSdf(rimIcon, u - ox, v - oy, 0.20f), w);
                    Layer(ref a, IconSdf(rimIcon, u - ox, v - oy, 0.20f), 0.95f, w);
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static void Layer(ref float a, float sdf, float alpha, float w)
        {
            a = Mathf.Max(a, Aa(sdf, w) * alpha);
        }

        // 앞 도형 둘레에 빈틈을 파서 뒤 도형과 겹쳐도 앞 모양이 읽히게 한다.
        private static void Cut(ref float a, float sdf, float w)
        {
            a *= 1f - Aa(sdf - 0.035f, w);
        }

        private static float Aa(float sdf, float w)
        {
            return 1f - Smooth01(-w, w, sdf);
        }

        // 효과 아이콘 SDF — scale은 도형 전체 배율(1이면 반폭 약 0.74 안에 들어간다).
        private static float IconSdf(string icon, float x, float y, float scale)
        {
            float px = x / scale;
            float py = y / scale;
            float d;
            switch (icon)
            {
                case "Sword": // 공격력
                {
                    float t = Mathf.Clamp01((py + 0.02f) / 0.76f);
                    float half = 0.145f * (1f - Mathf.Pow(t, 1.4f));
                    float blade = Mathf.Max(Mathf.Abs(px) - half,
                                            Mathf.Max(-0.02f - py, py - 0.74f));
                    d = Mathf.Min(blade, Capsule(px, py, -0.36f, -0.10f, 0.36f, -0.10f, 0.06f));
                    d = Mathf.Min(d, Capsule(px, py, 0f, -0.10f, 0f, -0.44f, 0.06f));
                    d = Mathf.Min(d, Circle(px, py, 0f, -0.54f, 0.10f));
                    break;
                }
                case "Gear": // 생산 속도
                {
                    float r = Mathf.Sqrt(px * px + py * py);
                    float ang = Mathf.Atan2(py, px);
                    float sector = Mathf.PI / 4f;
                    float a = Mathf.Abs(((ang + sector / 2f) % sector + sector) % sector - sector / 2f);
                    float tooth = Mathf.Max(r - 0.72f,
                        Mathf.Max(0.40f - r, (a - 0.19f) * Mathf.Max(r, 0.40f)));
                    float ring = Mathf.Abs(r - 0.47f) - 0.14f;
                    d = Mathf.Max(Mathf.Min(ring, tooth), -(r - 0.25f));
                    break;
                }
                case "Flame": // 공격(화염) 부가 상징
                {
                    d = Mathf.Min(FlameDrop(px + 0.03f, py, -0.62f, 0.76f, 0.46f, 0.30f),
                                  FlameDrop(px + 0.34f, py - 0.04f, -0.34f, 0.42f, 0.24f, 0.16f));
                    break;
                }
                case "Claw": // 공격(포효) 부가 상징 — 굽은 발톱 자국 3줄
                {
                    d = float.MaxValue;
                    for (int i = -1; i <= 1; i++)
                    {
                        float ox = i * 0.40f;
                        Vector2 p0 = new Vector2(ox + 0.26f, 0.66f);
                        Vector2 p1 = new Vector2(ox + 0.03f, 0f);
                        Vector2 p2 = new Vector2(ox - 0.24f, -0.66f);
                        Vector2 prev = p0;
                        for (int j = 1; j <= 24; j++)
                        {
                            float t = j / 24f;
                            Vector2 pt = (1f - t) * (1f - t) * p0
                                       + 2f * (1f - t) * t * p1 + t * t * p2;
                            float radius = 0.015f + 0.080f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.8f);
                            d = Mathf.Min(d, Capsule(px, py, prev.x, prev.y, pt.x, pt.y, radius));
                            prev = pt;
                        }
                    }
                    break;
                }
                case "Shield": // 받는 피해 감소(방어)
                {
                    float hw = py > 0.05f
                        ? 0.46f
                        : 0.46f * Mathf.Sqrt(Mathf.Clamp01((py + 0.68f) / 0.73f));
                    d = Mathf.Max(Mathf.Abs(px) - hw, Mathf.Max(py - 0.58f, -0.68f - py));
                    break;
                }
                case "Cross": // 재생/회복
                {
                    d = Mathf.Min(Capsule(px, py, 0f, -0.52f, 0f, 0.52f, 0.17f),
                                  Capsule(px, py, -0.52f, 0f, 0.52f, 0f, 0.17f));
                    break;
                }
                case "Droplet": // 재생(물결) 부가 상징
                {
                    float t = Mathf.Clamp01((py + 0.05f) / 0.75f);
                    float half = 0.38f * Mathf.Pow(1f - t, 0.8f);
                    float tri = Mathf.Max(Mathf.Abs(px) - half,
                                          Mathf.Max(-0.05f - py, py - 0.70f));
                    d = Mathf.Min(Circle(px, py, 0f, -0.22f, 0.40f), tri);
                    break;
                }
                case "Heart": // 회복 증폭(재생의 뿌리) 부가 상징
                {
                    float t = Mathf.Clamp01((py + 0.72f) / 1.08f);
                    float hw = 0.66f * Mathf.Pow(t, 0.60f);
                    float tri = Mathf.Max(Mathf.Abs(px) - hw,
                                          Mathf.Max(-0.72f - py, py - 0.36f));
                    d = Mathf.Min(tri, Circle(px, py, -0.30f, 0.32f, 0.38f));
                    d = Mathf.Min(d, Circle(px, py, 0.30f, 0.32f, 0.38f));
                    d = Mathf.Max(d, -Circle(px, py, 0f, 0.88f, 0.37f));
                    break;
                }
                case "Speed": // 이동 속도 — 겹화살표 + 속도선
                {
                    d = float.MaxValue;
                    foreach (float ox in new[] { -0.05f, 0.38f })
                    {
                        d = Mathf.Min(d, Capsule(px, py, ox - 0.28f, 0.42f, ox + 0.12f, 0f, 0.10f));
                        d = Mathf.Min(d, Capsule(px, py, ox + 0.12f, 0f, ox - 0.28f, -0.42f, 0.10f));
                    }
                    foreach (float[] line in new[]
                             { new[] { 0.34f, 0.34f }, new[] { 0f, 0.44f }, new[] { -0.34f, 0.34f } })
                    {
                        d = Mathf.Min(d, Capsule(px, py, -0.72f, line[0],
                                                 -0.72f + line[1], line[0], 0.065f));
                    }
                    break;
                }
                default:
                    throw new InvalidOperationException("알 수 없는 효과 아이콘: " + icon);
            }
            return d * scale;
        }

        // 불꽃 한 덩어리 — 아래가 둥글고 위로 갈수록 가늘어지며 한쪽으로 기운 물방울형.
        private static float FlameDrop(float x, float y, float y0, float y1, float width, float lean)
        {
            float t = Mathf.Clamp01((y - y0) / (y1 - y0));
            float xc = lean * t * t;
            float hw = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.10f))), 0.75f)
                       * (1f - 0.42f * t);
            float d = Mathf.Max(Mathf.Abs(x - xc) - hw, Mathf.Max(y0 - y, y - y1));
            return hw < 0.02f ? Mathf.Max(d, 0.05f) : d;
        }

        private static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax;
            float py = y - ay;
            float dx = bx - ax;
            float dy = by - ay;
            float t = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float ex = px - dx * t;
            float ey = py - dy * t;
            return Mathf.Sqrt(ex * ex + ey * ey) - r;
        }

        private static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx;
            float dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Smooth01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static void SaveTexture(Texture2D tex, string path)
        {
            string fullPath = Path.Combine(UnityEngine.Application.dataPath, "..", path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Texture2D LoadTexture(string path)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) throw new InvalidOperationException("텍스처를 불러오지 못했습니다: " + path);
            return tex;
        }

        // ====================================================================
        // 머티리얼 · 스킬 자산 연결
        // ====================================================================

        private static Material LoadMaterial(string name)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + name + ".mat");
            if (mat == null)
                throw new InvalidOperationException(
                    "공통 머티리얼이 없습니다(A그룹 제작 먼저 필요): " + name);
            return mat;
        }

        private static Material MakeMaterial(string name, string sourceName, Texture2D texture)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + sourceName + ".mat");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                mat.name = name;
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (source != null)
            {
                mat.CopyPropertiesFromMaterial(source);
                mat.name = name;
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            mat.mainTexture = texture;
            EditorUtility.SetDirty(mat);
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
        // 프리팹 제작 — 7종 공통 문법
        // ====================================================================

        private static GameObject BuildCastPrefab(BuffCastDef def, Material ringMat, Material puffMat,
            Material sigilMat, Material moteMat, Material subMoteMat)
        {
            var root = new GameObject(def.PrefabName);
            try
            {
                // 발밑 중심 빛 번짐: 옅게 퍼지며 사라진다.
                AddGroundLayer(root, "CenterGlow", puffMat, 0.006f, 0, ps =>
                {
                    SetOneShot(ps, CastDuration, CastDuration, 1);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = 0.62f;
                    main.startColor = Color.white;
                    main.maxParticles = 1;
                    SetColorCurve(ps, def.ColorFrom, def.ColorTo, new[]
                    {
                        new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.40f, 0.45f),
                        new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.45f), new Keyframe(0.60f, 1f), new Keyframe(1f, 1.08f)
                    });
                });

                // v9: 링·광선 제거. 건물 위에 같은 3D 문양을 크게 띄우는 연출로 통일한다.
                BuffSymbolMeshFactory.AddSymbol(root, SkillKeyOf(def),
                    new Vector3(0f, 1.05f, 0f), 0.38f, CastDuration, 0.38f);

                // 떠오르는 효과 모양 입자(주 상징): 고리 안쪽에서 솟아 사라진다.
                AddMoteLayer(root, "RisingMotes", def, moteMat, def.MoteCount,
                    def.MoteSizeMin, def.MoteSizeMax, def.MoteAlpha, 0f, 4);
                // 부가 상징 입자: 조금 늦게, 조금 크게, 옅게 따라 오른다(겹치는 효과 구분용).
                if (subMoteMat != null)
                {
                    int subCount = Mathf.Max(4, Mathf.RoundToInt(def.MoteCount * 0.6f));
                    AddMoteLayer(root, "RisingSubMotes", def, subMoteMat, subCount,
                        def.MoteSizeMin * 1.15f, def.MoteSizeMax * 1.15f, def.MoteAlpha * 0.85f, 0.08f, 5);
                }

                // v7 입체감: 서로 다른 높이에서 건물 주변을 감싸 도는 빛 입자 3겹.
                // 지면 고리/광선은 옅게 깔고, 주인공은 높이감 있는 입자 궤도다.
                AddMoteLayer(root, "OrbitMotesLow", def, moteMat, 18,
                    0.13f, 0.20f, def.MoteAlpha * 0.8f, 0f, 7, 0.14f, 0.42f, 2.6f, 0.45f);
                AddMoteLayer(root, "OrbitMotesMid", def, moteMat, 16,
                    0.12f, 0.18f, def.MoteAlpha * 0.75f, 0.06f, 8, 0.42f, 0.36f, -2.0f, 0.38f);
                AddMoteLayer(root, "OrbitMotesHigh", def, moteMat, 14,
                    0.11f, 0.17f, def.MoteAlpha * 0.7f, 0.12f, 9, 0.70f, 0.28f, 3.2f, 0.30f);
                // 부드러운 빛 덩어리(퍼프) 2겹 — 건물 몸통을 감싸는 볼륨감/깊이 페이드.
                AddMoteLayer(root, "VolumeGlowLow", def, puffMat, 7,
                    0.22f, 0.34f, 0.22f, 0f, 3, 0.20f, 0.34f, 1.2f, 0.34f);
                AddMoteLayer(root, "VolumeGlowHigh", def, puffMat, 6,
                    0.18f, 0.30f, 0.20f, 0.10f, 3, 0.55f, 0.26f, -1.0f, 0.30f);

                return SavePrefab(root, PrefabFolder + "/" + def.PrefabName + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 효과 모양 입자 한 겹 — 아이콘 모양이 뒤집히지 않게 회전은 작은 기울기만 준다.
        private static void AddMoteLayer(GameObject root, string name, BuffCastDef def, Material material,
            int count, float sizeMin, float sizeMax, float alpha, float burstTime, int sortingOrder,
            float yOffset = 0.08f, float spread = -1f, float orbit = -1f, float riseScale = 1f)
        {
            AddBillboardLayer(root, name, material, yOffset, sortingOrder, ps =>
            {
                SetOneShot(ps, CastDuration,
                    new ParticleSystem.MinMaxCurve(0.55f, CastDuration), count, burstTime);
                ParticleSystem.MainModule main = ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
                main.startColor = Color.white;
                main.maxParticles = count;
                SetDiscShape(ps, spread > 0f ? spread : def.MoteSpread, 1f, false);
                SetRiseVelocity(ps, def.MoteRise * riseScale, orbit >= 0f ? orbit : def.MoteOrbit);
                SetColorCurve(ps, def.ColorFrom, def.ColorTo, new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.25f),
                    new GradientAlphaKey(alpha, 0.60f), new GradientAlphaKey(0f, 1f)
                });
                SetSizeCurve(ps, new[]
                {
                    new Keyframe(0f, 0.70f), new Keyframe(0.40f, 1f), new Keyframe(1f, 0.85f)
                });
            });
        }


        // 효과 상징 한 장 — 건물 위에서 떠오르며 나타났다 사라진다.
        private static void AddSymbolLayer(GameObject root, string name, BuffCastDef def,
            Material material, float xOffset, float size, float yOffset, int sortingOrder)
        {
            AddBillboardLayer(root, name, material, yOffset, sortingOrder, ps =>
            {
                SetOneShot(ps, CastDuration, 0.85f, 1, 0.03f);
                ParticleSystem.MainModule main = ps.main;
                main.startSize = size;
                main.startColor = Color.white;
                main.maxParticles = 1;
                SetRiseVelocity(ps, 0.55f, 0f);
                SetColorCurve(ps, def.ColorFrom, def.ColorTo, new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f),
                    new GradientAlphaKey(0.95f, 0.65f), new GradientAlphaKey(0f, 1f)
                });
                SetSizeCurve(ps, new[]
                {
                    new Keyframe(0f, 0.70f), new Keyframe(0.30f, 1f), new Keyframe(1f, 0.95f)
                });
            }, xOffset);
        }

        // ====================================================================
        // 레이어 공통 도우미 (A그룹 ZoneSkillVfxSetup와 같은 방식)
        // ====================================================================

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null) throw new InvalidOperationException("프리팹 저장 실패: " + path);
            return prefab;
        }

        // 바닥에 눕는 레이어 — 공습 방식: 레이어 X 90도 회전 + Billboard 정렬 Local.
        // 쿼드가 레이어 로컬 면(XY)에 붙어 루트 회전·배율을 따르고 크기가 곧 월드 크기다.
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
            float yOffset, int sortingOrder, Action<ParticleSystem> configure, float xOffset = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(xOffset, yOffset, 0f);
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
            // 기본 Shape(콘)가 켜져 있으면 링·원판 입자가 중심에서 벗어나 스폰된다. 필요한 레이어만 켠다.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            return ps;
        }

        private static void FinishRenderer(ParticleSystemRenderer renderer, Material material, int sortingOrder)
        {
            renderer.material = material;
            renderer.sortingOrder = sortingOrder;
            renderer.maxParticleSize = 1f; // 지름 약 2.92 고리가 화면 비율 상한에 잘리지 않게(A그룹과 같은 값)
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void SetOneShot(ParticleSystem ps, float duration,
            ParticleSystem.MinMaxCurve lifetime, int burstCount, float burstTime = 0f)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = lifetime;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(burstTime, (short)burstCount) });
        }

        // 원형 방출 모양을 지면에 눕힌다. 바닥 레이어는 레이어 자체가 누워 있어 로컬 XY가 곧 지면이다.
        private static void SetDiscShape(ParticleSystem ps, float radius, float radiusThickness, bool groundLayer)
        {
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = radiusThickness;
            shape.rotation = groundLayer ? Vector3.zero : new Vector3(90f, 0f, 0f);
        }

        private static void SetRiseVelocity(ParticleSystem ps, float ySpeed, float orbitY)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = new ParticleSystem.MinMaxCurve(ySpeed);
            if (orbitY > 0f)
                velocity.orbitalY = new ParticleSystem.MinMaxCurve(orbitY);
        }

        // 시작색(흰색)에 곱해지는 색 그라데이션 — 시작색→끝색 방향과 알파 곡선을 함께 준다.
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ====================================================================
        // 계약 검증 — 1회 재생 · Hierarchy · AudioSource 없음
        // ====================================================================

        private static void ValidateOneShot(GameObject prefab)
        {
            if (prefab.GetComponentInChildren<AudioSource>(true) != null)
                throw new InvalidOperationException("[BUFFCAST-VFX] AudioSource 금지 위반: " + prefab.name);
            foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                if (main.loop || main.scalingMode != ParticleSystemScalingMode.Hierarchy
                    || main.simulationSpace != ParticleSystemSimulationSpace.Local)
                {
                    throw new InvalidOperationException(
                        "[BUFFCAST-VFX] 1회 재생 계약 위반: " + prefab.name + "/" + ps.name);
                }
            }
            Debug.Log("[BUFFCAST-VFX] 1회 계약 확인: " + prefab.name);
        }

        // ====================================================================
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        // 캡처 시점(초) — 고리가 반경 약 1.3까지 퍼지고 입자가 떠오른 중간 장면.
        private const float CaptureTime = 0.50f;

        [MenuItem("Hexiege/VFX/강화 발동 VFX B그룹 미리보기 캡처")]
        public static void CapturePreview()
        {
            var prefabs = new GameObject[Defs.Length];
            for (int i = 0; i < Defs.Length; i++)
                prefabs[i] = LoadPrefab(PrefabFolder + "/" + Defs[i].PrefabName + ".prefab");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 — 밝은 헥스 타일에서 고리가 읽히는지 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(4f, 1f, 4f),
                new Color(0.72f, 0.74f, 0.70f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);

            // 개별 캡처: 반경 1 타일 원판 + 건물 자리표시 위에 한 종씩.
            GameObject[] stage = CreateStage(Vector3.zero);
            camera.orthographicSize = 2.4f;
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));
            string[] suffixes =
            {
                "TacticalOrder", "FlameBlessing", "EarthArmor", "TideBlessing",
                "RootsOfRegeneration", "ForestRoar", "ForestTailwind",
            };
            for (int i = 0; i < prefabs.Length; i++)
            {
                Capture(camera, new[] { (prefabs[i], Vector3.zero) },
                    "BuffCastVfxPreviewV7_" + suffixes[i] + ".png", 960, 720);
            }
            foreach (GameObject go in stage) UnityEngine.Object.DestroyImmediate(go);

            // 합성 캡처: 7종을 4+3 격자로 한 장에(위 줄 전술·화염·대지·물결, 아래 줄 재생·포효·순풍).
            var items = new (GameObject prefab, Vector3 position)[Defs.Length];
            var stages = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < Defs.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                var pos = new Vector3((col - 1.5f) * 3.4f, 0f, (0.5f - row) * 3.6f);
                if (row == 1) pos.x += 1.7f; // 아래 줄 3종 가운데 정렬
                items[i] = (prefabs[i], pos);
                stages.AddRange(CreateStage(pos));
            }
            camera.orthographicSize = 4.3f;
            cameraGo.transform.position = new Vector3(0f, 14f, -11.9f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.4f));
            Capture(camera, items, "BuffCastVfxPreviewV7_Combined.png", 1280, 720);
            foreach (GameObject go in stages) UnityEngine.Object.DestroyImmediate(go);

            Debug.Log("[BUFFCAST-VFX] 미리보기 캡처 완료 (프로젝트 루트 BuffCastVfxPreviewV7_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.BuffCastVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        // 반경 1 타일 원판(어두운 테두리 + 밝은 안쪽) + 건물 자리표시.
        private static GameObject[] CreateStage(Vector3 center)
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
