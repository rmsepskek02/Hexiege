// ============================================================================
// ZoneSkillVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 지원 스킬 VFX A그룹(구역 3종: 연막 V7 · 서리 감옥 V3/V4+발동 · 수액 늪 V9)을
// 코드로 제작하고 스킬 자산 칸에 연결한다. 2026-12-13 기획 승인(사용자).
//
// 무엇을 만드나:
//   · 텍스처 7장(절차 생성): Assets/_Project/Art/VFX/ZoneSkills/
//       tex_vfx_zone_ring.png   (얇은 경계 링 — 가장 진한 선 바깥 = 반폭 96%)
//       tex_vfx_smoke_puff.png  (회색 연기 덩어리)
//       tex_vfx_frost_floor.png (얼음 바닥 — 보로노이 균열)
//       tex_vfx_ice_shard.png   (얼음 결정 가시)
//       tex_vfx_sap_floor.png   (호박색 수액 바닥 — 얼룩·광택)
//       tex_vfx_sap_bubble.png  (수액 거품)
//       tex_vfx_zone_glow.png   (반짝이 빛 점)
//   · 머티리얼 7개: Assets/_Project/Materials/VFX/Mat_VFX_ZoneRing · _SmokePuff ·
//       _FrostFloor · _IceShard · _SapFloor · _SapBubble (알파 블렌드 — PuffCloud 복제,
//       밝은 헥스 타일에서 읽히게 가산이 아닌 알파) · _ZoneGlow (가산 — GlowAdditive 복제)
//   · 프리팹 5개: Assets/_Project/Prefabs/VFX/Skills/
//       vfx_smokebomb_zone.prefab    (V7 연막 구역 — 루프)
//       vfx_frostprison_zone.prefab  (V3 얼음 바닥 구역 — 루프)
//       vfx_frostprison_frozen.prefab(V4 유닛 얼음 상태 — 루프, 입자 상한 합 14 ≤ 16)
//       vfx_frostprison_cast.prefab  (서리 발동 0.7초 — 1회)
//       vfx_sapswamp_zone.prefab     (V9 수액 늪 구역 — 루프)
//   · 연결: Skill_Human_SmokeBomb._zoneVfxPrefab /
//           Skill_Spirit_FrostPrison._activationVfxPrefab(발동) · _zoneVfxPrefab · _statusVfxPrefab /
//           Skill_Trans_SapSwamp._zoneVfxPrefab. (연막·수액 유닛 상태 칸은 기획대로 비움)
//
// 규격 (SkillVFXDesign 2절 공통 · 2-2 크기 규격 · VFXSFXGuide 코드 계약 1·10·13):
//   · 기준 반경 R0 = 2(세 스킬 모두 판정 반경 2 · 기준 반경 2 → 배율 1), 지름 4 원에 맞춰 제작.
//   · 경계 링 가장 진한 선 바깥 가장자리 = 반경 2.0, 흐린 꼬리 ≤ 2.1(R0×1.05).
//     링 텍스처 바깥 가장자리 = 반폭의 96%라 입자 크기 = 지름 4 ÷ 0.96 ≈ 4.1667.
//   · 바닥층은 HorizontalBillboard가 아니라 공습 방식(Billboard + 정렬 Local + 레이어 X 90도)으로
//     눕힌다 — 수평 빌보드는 루트 회전을 안 따르고 보이는 폭이 StartSize/√2가 되는 교훈(2026-12-13).
//     이 방식은 쿼드 크기가 곧 월드 크기다(공습 경고 인게임 확인 완료).
//   · 구역·상태 프리팹은 상태 이펙트 계약: 모든 파티클 Looping ON · Stop Action None ·
//     Simulation Local · Burst 없음(Rate만) · Scaling Hierarchy. 시작 즉시 차 보이게 Prewarm ON.
//   · 발동 프리팹은 1회(Looping OFF) · Hierarchy. 루트 피벗 = 조준점 지면(게임이 +0.06),
//     바닥층 로컬 Y 0 이상, 팀 색 없음, AudioSource 없음.
//   · 연기 퍼프는 스폰 반경 + 퍼프 반지름(성장 포함) ≤ 2.1로 제한(물안개 교훈 — 작게 많이).
//
// 다시 실행하면 같은 경로 에셋을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 재실행.
// 미리보기 캡처(CapturePreview): 격리 씬(밝은 지면 + 반경 2 기준 원판)에 각 구역·발동·유닛 얼음을
// 시뮬레이션해 PNG 6장을 프로젝트 루트에 저장한다.
// ============================================================================

using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class ZoneSkillVfxSetup
    {
        private const string TextureFolder = "Assets/_Project/Art/VFX/ZoneSkills";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";

        private const string SmokeZonePath = PrefabFolder + "/vfx_smokebomb_zone.prefab";
        private const string FrostZonePath = PrefabFolder + "/vfx_frostprison_zone.prefab";
        private const string FrostFrozenPath = PrefabFolder + "/vfx_frostprison_frozen.prefab";
        private const string FrostCastPath = PrefabFolder + "/vfx_frostprison_cast.prefab";
        private const string SapZonePath = PrefabFolder + "/vfx_sapswamp_zone.prefab";

        private const string SmokeSkillPath = "Assets/_Project/Resources/Config/Skills/Skill_Human_SmokeBomb.asset";
        private const string FrostSkillPath = "Assets/_Project/Resources/Config/Skills/Skill_Spirit_FrostPrison.asset";
        private const string SapSkillPath = "Assets/_Project/Resources/Config/Skills/Skill_Trans_SapSwamp.asset";

        // 제작 기준 반경(월드 단위) — 세 스킬 모두 _radius 2 · _vfxReferenceRadius 2.
        private const float ReferenceRadius = 2f;
        // 링 텍스처에서 가장 진한 선 바깥 가장자리의 반폭 비율(아래 MakeRingTexture와 한 쌍).
        private const float RingOuterRatio = 0.96f;
        // 경계 링 입자 크기(월드) — 바깥 가장자리가 반경 2.0에 오게 한다.
        private static readonly float RingSize = ReferenceRadius * 2f / RingOuterRatio;
        // 바닥 원판(얼음·수액) 입자 크기 — 텍스처 알파 가장자리(반폭 97%)가 반경 약 1.98로 링 안쪽에 든다.
        private const float FloorSize = 4.08f;

        private static readonly Color SmokeRingColor = new Color(0.23f, 0.25f, 0.28f, 1f);
        private static readonly Color SmokeColor = new Color(0.37f, 0.39f, 0.42f, 1f);
        private static readonly Color SmokeCoreColor = new Color(0.29f, 0.31f, 0.34f, 1f);
        private static readonly Color FrostRingColor = new Color(0.10f, 0.55f, 0.85f, 1f);
        private static readonly Color FrostFloorColor = new Color(0.62f, 0.84f, 0.98f, 1f);
        private static readonly Color IceShardColor = new Color(0.58f, 0.84f, 1.00f, 1f);
        private static readonly Color FrostMistColor = new Color(0.85f, 0.95f, 1.00f, 1f);
        private static readonly Color FrostSparkleColor = new Color(0.75f, 0.95f, 1.00f, 1f);
        private static readonly Color SapRingColor = new Color(0.55f, 0.30f, 0.03f, 1f);
        private static readonly Color SapFloorColor = new Color(0.95f, 0.60f, 0.12f, 1f);
        private static readonly Color SapBubbleColor = new Color(1.00f, 0.86f, 0.52f, 1f);
        private static readonly Color SapBlobColor = new Color(0.85f, 0.52f, 0.10f, 1f);

        [MenuItem("Hexiege/VFX/구역 스킬 VFX A그룹 제작·연결 (연막·서리·수액)")]
        public static void Run()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            SaveTexture(MakeRingTexture(), TextureFolder + "/tex_vfx_zone_ring.png");
            SaveTexture(MakePuffTexture(), TextureFolder + "/tex_vfx_smoke_puff.png");
            SaveTexture(MakeFrostFloorTexture(), TextureFolder + "/tex_vfx_frost_floor.png");
            SaveTexture(MakeIceShardTexture(), TextureFolder + "/tex_vfx_ice_shard.png");
            SaveTexture(MakeSapFloorTexture(), TextureFolder + "/tex_vfx_sap_floor.png");
            SaveTexture(MakeBubbleTexture(), TextureFolder + "/tex_vfx_sap_bubble.png");
            SaveTexture(MakeGlowTexture(), TextureFolder + "/tex_vfx_zone_glow.png");
            AssetDatabase.Refresh();

            Texture2D ringTex = LoadTexture("tex_vfx_zone_ring.png");
            Texture2D puffTex = LoadTexture("tex_vfx_smoke_puff.png");
            Texture2D frostFloorTex = LoadTexture("tex_vfx_frost_floor.png");
            Texture2D shardTex = LoadTexture("tex_vfx_ice_shard.png");
            Texture2D sapFloorTex = LoadTexture("tex_vfx_sap_floor.png");
            Texture2D bubbleTex = LoadTexture("tex_vfx_sap_bubble.png");
            Texture2D glowTex = LoadTexture("tex_vfx_zone_glow.png");

            // 밝은 타일 위에서 읽히도록 구역 본체는 알파 블렌드(PuffCloud), 반짝이만 가산(GlowAdditive).
            Material ringMat = MakeMaterial("Mat_VFX_ZoneRing", "Mat_VFX_PuffCloud", ringTex);
            Material puffMat = MakeMaterial("Mat_VFX_SmokePuff", "Mat_VFX_PuffCloud", puffTex);
            Material frostFloorMat = MakeMaterial("Mat_VFX_FrostFloor", "Mat_VFX_PuffCloud", frostFloorTex);
            Material shardMat = MakeMaterial("Mat_VFX_IceShard", "Mat_VFX_PuffCloud", shardTex);
            Material sapFloorMat = MakeMaterial("Mat_VFX_SapFloor", "Mat_VFX_PuffCloud", sapFloorTex);
            Material bubbleMat = MakeMaterial("Mat_VFX_SapBubble", "Mat_VFX_PuffCloud", bubbleTex);
            Material glowMat = MakeMaterial("Mat_VFX_ZoneGlow", "Mat_VFX_GlowAdditive", glowTex);

            GameObject smokeZone = BuildSmokeZonePrefab(ringMat, puffMat);
            GameObject frostZone = BuildFrostZonePrefab(ringMat, frostFloorMat, puffMat, shardMat, glowMat);
            GameObject frostFrozen = BuildFrostFrozenPrefab(frostFloorMat, shardMat, puffMat, glowMat);
            GameObject frostCast = BuildFrostCastPrefab(ringMat, frostFloorMat, shardMat, glowMat);
            GameObject sapZone = BuildSapZonePrefab(ringMat, sapFloorMat, bubbleMat, puffMat, glowMat);

            ValidateLoopContract(smokeZone);
            ValidateLoopContract(frostZone);
            ValidateLoopContract(frostFrozen);
            ValidateLoopContract(sapZone);
            ValidateOneShot(frostCast);

            AssignToSkill(SmokeSkillPath, "_zoneVfxPrefab", smokeZone);
            AssignToSkill(FrostSkillPath, "_activationVfxPrefab", frostCast);
            AssignToSkill(FrostSkillPath, "_zoneVfxPrefab", frostZone);
            AssignToSkill(FrostSkillPath, "_statusVfxPrefab", frostFrozen);
            AssignToSkill(SapSkillPath, "_zoneVfxPrefab", sapZone);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZONE-VFX] A그룹 제작·연결 완료: " + smokeZone.name + ", " + frostZone.name + ", "
                      + frostFrozen.name + ", " + frostCast.name + ", " + sapZone.name);
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.ZoneSkillVfxSetup.RunBatch </summary>
        public static void RunBatch()
        {
            Run();
        }

        /// <summary> v4: 연막만 다시 제작·연결 + 캡처 (서리·수액은 건드리지 않는다).
        /// 기존 링/퍼프 머티리얼을 재사용해 공유 자산을 다시 만들지 않는다. </summary>
        public static void RunSmokeOnlyBatch()
        {
            Material ringMat = AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder + "/Mat_VFX_ZoneRing.mat");
            Material puffMat = AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder + "/Mat_VFX_SmokePuff.mat");
            if (ringMat == null || puffMat == null)
                throw new InvalidOperationException("공통 머티리얼이 없습니다(A그룹 제작 먼저 필요)");
            GameObject smokeZone = BuildSmokeZonePrefab(ringMat, puffMat);
            ValidateLoopContract(smokeZone);
            AssignToSkill(SmokeSkillPath, "_zoneVfxPrefab", smokeZone);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZONE-VFX] 연막만 제작·연결 완료 (v4 밀도 강화)");
            CaptureSmokeOnly();
        }

        private static void CaptureSmokeOnly()
        {
            GameObject smokeZone = LoadPrefab(SmokeZonePath);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f),
                new Vector3(3f, 1f, 3f), new Color(0.72f, 0.74f, 0.70f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f),
                new Vector3((ReferenceRadius + 0.09f) * 2f, 0.025f, (ReferenceRadius + 0.09f) * 2f),
                new Color(0.16f, 0.22f, 0.26f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f),
                new Vector3(ReferenceRadius * 2f, 0.025f, ReferenceRadius * 2f),
                new Color(0.78f, 0.76f, 0.72f));
            // 안이 가려지는지 판단용 유닛 자리표시.
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0.3f, 0.35f, 0.2f),
                new Vector3(0.5f, 0.35f, 0.5f), new Color(0.45f, 0.50f, 0.55f));
            CreatePrimitive(PrimitiveType.Sphere, new Vector3(0.3f, 0.88f, 0.2f),
                new Vector3(0.42f, 0.42f, 0.42f), new Color(0.60f, 0.64f, 0.68f));
            // v6: 외곽 실루엣 가시성 확인용 유닛 2기 추가.
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(1.25f, 0.35f, -0.55f),
                new Vector3(0.5f, 0.35f, 0.5f), new Color(0.45f, 0.50f, 0.55f));
            CreatePrimitive(PrimitiveType.Sphere, new Vector3(1.25f, 0.88f, -0.55f),
                new Vector3(0.42f, 0.42f, 0.42f), new Color(0.60f, 0.64f, 0.68f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(-1.15f, 0.35f, 0.65f),
                new Vector3(0.5f, 0.35f, 0.5f), new Color(0.45f, 0.50f, 0.55f));
            CreatePrimitive(PrimitiveType.Sphere, new Vector3(-1.15f, 0.88f, 0.65f),
                new Vector3(0.42f, 0.42f, 0.42f), new Color(0.60f, 0.64f, 0.68f));
            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));
            Capture(camera, new[] { (smokeZone, 2.5f) }, "ZoneVfxPreviewV6_Smoke.png");
            Debug.Log("[ZONE-VFX] 연막 v6 캡처 완료 (프로젝트 루트 ZoneVfxPreviewV6_Smoke.png)");
        }

        // ====================================================================
        // 텍스처 절차 생성
        // ====================================================================

        // 얇은 경계 링: 가장 진한 선 바깥 가장자리 = 반폭 RingOuterRatio(0.96), 안쪽 옅은 채움,
        // 바깥 꼬리는 반폭 0.995에서 0(꼬리 반경 = 2.0 × 0.995/0.96 ≈ 2.07 ≤ 2.1).
        private static Texture2D MakeRingTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(u * u + v * v) * 2f; // 0 중심 ~ 1 텍스처 가장자리
                float fill = 0.02f * (1f - Smooth01(0.70f, 0.95f, r));
                float band = Smooth01(0.905f, 0.945f, r) * (1f - Smooth01(RingOuterRatio, 0.995f, r));
                float alpha = Mathf.Clamp01(fill + band * 0.95f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 연기 덩어리: 무작위 가우시안 덩어리를 겹치고 가장자리를 둥글게 자른다(고정 시드).
        private static Texture2D MakePuffTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(20261214);
            const int blobCount = 36;
            var blobs = new Vector4[blobCount];
            for (int i = 0; i < blobCount; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)Math.Sqrt(rng.NextDouble()) * 0.32f;
                blobs[i] = new Vector4(
                    0.5f + Mathf.Cos(angle) * dist,
                    0.5f + Mathf.Sin(angle) * dist,
                    0.10f + (float)rng.NextDouble() * 0.15f,
                    0.45f + (float)rng.NextDouble() * 0.55f);
            }

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float sum = 0f;
                for (int i = 0; i < blobCount; i++)
                {
                    float dx = u - blobs[i].x;
                    float dy = v - blobs[i].y;
                    float s = blobs[i].z;
                    sum += blobs[i].w * Mathf.Exp(-(dx * dx + dy * dy) / (2f * s * s));
                }
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                float edge = 1f - Smooth01(0.48f, 1f, r);
                float alpha = Mathf.Clamp01(sum * 0.98f) * edge;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 얼음 바닥: 원판 + 보로노이 셀 경계 균열(밝은 선) + 셀마다 명암 차이.
        // 알파 가장자리는 반폭 0.90~0.97에서 사라진다(FloorSize 기준 반경 약 1.84~1.98).
        private static Texture2D MakeFrostFloorTexture()
        {
            const int size = 384;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(20261215);
            const int seedCount = 30;
            var seeds = new Vector2[seedCount];
            var seedShade = new float[seedCount];
            for (int i = 0; i < seedCount; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)Math.Sqrt(rng.NextDouble()) * 0.46f;
                seeds[i] = new Vector2(0.5f + Mathf.Cos(angle) * dist, 0.5f + Mathf.Sin(angle) * dist);
                seedShade[i] = 0.72f + (float)rng.NextDouble() * 0.28f;
            }

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;

                float nearest = float.MaxValue;
                float second = float.MaxValue;
                int nearestIndex = 0;
                for (int i = 0; i < seedCount; i++)
                {
                    float dx = u - seeds[i].x;
                    float dy = v - seeds[i].y;
                    float d = dx * dx + dy * dy;
                    if (d < nearest)
                    {
                        second = nearest;
                        nearest = d;
                        nearestIndex = i;
                    }
                    else if (d < second)
                    {
                        second = d;
                    }
                }
                float crack = 1f - Smooth01(0f, 0.012f, Mathf.Sqrt(second) - Mathf.Sqrt(nearest));

                float value = Mathf.Clamp01(seedShade[nearestIndex] + crack * 0.45f);
                float disc = 1f - Smooth01(0.90f, 0.97f, r);
                float alpha = disc * (0.78f + crack * 0.22f);
                pixels[y * size + x] = new Color(value, value, value, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 얼음 결정 가시: 아래가 넓고 위로 뾰족한 세로 결정. 왼쪽 면 어둡게, 가운데 능선 밝게,
        // 테두리는 어두운 값으로 윤곽을 살린다(밝은 타일에서 읽히게).
        private static Texture2D MakeIceShardTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f; // -0.5 ~ 0.5
                float v = (y + 0.5f) / size;        // 0 아래 ~ 1 위
                // 반폭 프로파일: 바닥에서 솟아 18% 지점 최대, 끝으로 갈수록 0.
                float halfWidth = 0.20f * (1f - v) * Smooth01(0f, 0.18f, v) + 0.001f;
                float d = Mathf.Abs(u) / halfWidth; // 0 능선 ~ 1 테두리
                float inside = 1f - Smooth01(0.86f, 1f, d);
                float ridge = Mathf.Exp(-Mathf.Pow(u / 0.018f, 2f));
                float facet = u < 0f ? 0.66f : 0.92f;
                float value = facet + ridge * 0.35f;
                value *= 1f - Smooth01(0.78f, 1f, d) * 0.45f; // 테두리 어둡게
                value *= 0.82f + 0.18f * v;                  // 끝쪽 밝게
                float alpha = inside * 0.97f * Smooth01(0f, 0.04f, v);
                pixels[y * size + x] = new Color(Mathf.Clamp01(value), Mathf.Clamp01(value),
                    Mathf.Clamp01(value), alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 수액 바닥: 원판 + 얼룩(어두운 웅덩이) + 작은 광택 점. 가장자리는 얼음 바닥과 같은 규격.
        private static Texture2D MakeSapFloorTexture()
        {
            const int size = 384;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(20261216);
            const int blobCount = 42;
            var blobs = new Vector4[blobCount]; // x, y, sigma, weight(음수=어두운 웅덩이)
            for (int i = 0; i < blobCount; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)Math.Sqrt(rng.NextDouble()) * 0.42f;
                blobs[i] = new Vector4(
                    0.5f + Mathf.Cos(angle) * dist,
                    0.5f + Mathf.Sin(angle) * dist,
                    0.05f + (float)rng.NextDouble() * 0.13f,
                    (float)rng.NextDouble() * 0.80f - 0.42f);
            }
            const int glossCount = 26;
            var gloss = new Vector3[glossCount];
            for (int i = 0; i < glossCount; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)Math.Sqrt(rng.NextDouble()) * 0.44f;
                gloss[i] = new Vector3(0.5f + Mathf.Cos(angle) * dist,
                    0.5f + Mathf.Sin(angle) * dist, 0.012f + (float)rng.NextDouble() * 0.02f);
            }

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;

                float value = 0.92f;
                for (int i = 0; i < blobCount; i++)
                {
                    float dx = u - blobs[i].x;
                    float dy = v - blobs[i].y;
                    float s = blobs[i].z;
                    value += blobs[i].w * Mathf.Exp(-(dx * dx + dy * dy) / (2f * s * s));
                }
                float shine = 0f;
                for (int i = 0; i < glossCount; i++)
                {
                    float dx = u - gloss[i].x;
                    float dy = v - gloss[i].y;
                    float s = gloss[i].z;
                    shine += Mathf.Exp(-(dx * dx + dy * dy) / (2f * s * s));
                }
                value = Mathf.Clamp01(value + Mathf.Clamp01(shine) * 0.5f);
                float disc = 1f - Smooth01(0.90f, 0.97f, r);
                pixels[y * size + x] = new Color(value, value, value, disc * 0.94f);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 거품: 테두리 링 + 옅은 안쪽 + 하이라이트 점.
        private static Texture2D MakeBubbleTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(u * u + v * v) * 2f;
                float rim = Mathf.Exp(-Mathf.Pow((r - 0.80f) / 0.10f, 2f));
                float inside = (1f - Smooth01(0.78f, 0.92f, r)) * 0.16f;
                float highlight = Mathf.Exp(-(Mathf.Pow(u + 0.16f, 2f) + Mathf.Pow(v - 0.18f, 2f))
                                            / (2f * 0.07f * 0.07f));
                float alpha = Mathf.Clamp01(rim * 0.92f + inside + highlight * 0.85f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 반짝이 빛 점: 중심에서 부드럽게 사라지는 방사형 그라데이션.
        private static Texture2D MakeGlowTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(u * u + v * v) * 2f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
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

        private static Texture2D LoadTexture(string fileName)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + fileName);
            if (tex == null) throw new InvalidOperationException("텍스처를 불러오지 못했습니다: " + fileName);
            return tex;
        }

        // ====================================================================
        // 머티리얼 · 스킬 자산 연결
        // ====================================================================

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
        // 프리팹 제작
        // ====================================================================

        // V7 연막 구역: 얇은 경계 링 + 회색 연기 덩어리. 유닛 개별 표시 없음.
        // 퍼프는 작게 많이, 스폰 반경 + 퍼프 반지름(성장 포함) ≤ 2.1로 제한한다.
        private static GameObject BuildSmokeZonePrefab(Material ringMat, Material puffMat)
        {
            var root = new GameObject("vfx_smokebomb_zone");
            try
            {
                AddGroundLayer(root, "BoundaryRing", ringMat, 0.012f, 2, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = RingSize;
                    main.startColor = WithAlpha(SmokeRingColor, 0.90f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                });

                // v5 바닥 채움: 범위 전체를 옅게 덮어 빈 공간을 없앤다(가장자리는 링 안).
                AddGroundLayer(root, "FillSmoke", puffMat, 0.004f, 1, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = 4.40f;
                    main.startColor = WithAlpha(SmokeColor, 0.38f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                    SetAlphaOverLifetime(ps, SmokeColor, 0f, 0.38f, 0f);
                });

                // 바닥에 깔리는 연기 — 경계 안쪽에 머문다(스폰 1.32 + 최대 반지름 0.65×성장 1.08 ≈ 2.02).
                AddGroundLayer(root, "GroundSmoke", puffMat, 0.006f, 1, ps =>
                {
                    SetLoop(ps, 4.5f, new ParticleSystem.MinMaxCurve(3f, 4.5f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.25f, 1.70f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SmokeColor, 0.55f);
                    main.maxParticles = 110;
                    SetRate(ps, 30f);
                    SetDiscShape(ps, 1.55f, 0.60f, true);
                    SetAlphaOverLifetime(ps, SmokeColor, 0f, 0.55f, 0f);
                    SetSizeOverLifetime(ps, 0.85f, 1.08f);
                    SetSlowRotation(ps, 0.10f);
                    SetNoise(ps, 0.04f, 0.4f);
                });

                // 떠오르는 연기 — 스폰 1.42 + 0.425×성장 1.15 ≈ 1.91.
                AddBillboardLayer(root, "RisingSmoke", puffMat, 0.30f, 3, ps =>
                {
                    SetLoop(ps, 3.6f, new ParticleSystem.MinMaxCurve(2.6f, 3.6f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.05f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SmokeColor, 0.58f);
                    main.maxParticles = 110;
                    SetRate(ps, 26f);
                    SetDiscShape(ps, 1.70f, 0.50f, false);
                    SetRiseVelocity(ps, 0.22f);
                    SetAlphaOverLifetime(ps, SmokeColor, 0f, 0.58f, 0f);
                    SetSizeOverLifetime(ps, 0.80f, 1.15f);
                    SetSlowRotation(ps, 0.14f);
                    SetNoise(ps, 0.06f, 0.5f);
                });

                // 중심 짙은 연기 — 안쪽 밀도를 채운다.
                AddBillboardLayer(root, "CoreSmoke", puffMat, 0.22f, 3, ps =>
                {
                    SetLoop(ps, 3f, new ParticleSystem.MinMaxCurve(2.2f, 3f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.50f, 0.75f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SmokeCoreColor, 0.40f);
                    main.maxParticles = 35;
                    SetRate(ps, 8f);
                    SetDiscShape(ps, 1.00f, 1f, false);
                    SetRiseVelocity(ps, 0.16f);
                    SetAlphaOverLifetime(ps, SmokeCoreColor, 0f, 0.40f, 0f);
                    SetSizeOverLifetime(ps, 0.85f, 1.12f);
                    SetSlowRotation(ps, 0.12f);
                });

                // 외곽 연기 — 경계 링 안쪽까지 채운다(스폰 1.55 + 0.375×성장 1.10 ≈ 1.96).
                AddBillboardLayer(root, "OuterSmoke", puffMat, 0.26f, 3, ps =>
                {
                    SetLoop(ps, 3.4f, new ParticleSystem.MinMaxCurve(2.4f, 3.4f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.05f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SmokeColor, 0.65f);
                    main.maxParticles = 150;
                    SetRate(ps, 36f);
                    SetDiscShape(ps, 1.85f, 0.35f, false);
                    SetRiseVelocity(ps, 0.18f);
                    SetAlphaOverLifetime(ps, SmokeColor, 0f, 0.65f, 0f);
                    SetSizeOverLifetime(ps, 0.85f, 1.10f);
                    SetSlowRotation(ps, 0.12f);
                });

                return SavePrefab(root, SmokeZonePath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // V3 서리 감옥 구역: 얼음 바닥 + 경계 링 + 옅은 서리 안개 + 반짝이 + 가장자리 작은 결정.
        private static GameObject BuildFrostZonePrefab(Material ringMat, Material frostFloorMat,
            Material puffMat, Material shardMat, Material glowMat)
        {
            var root = new GameObject("vfx_frostprison_zone");
            try
            {
                AddGroundLayer(root, "IceFloor", frostFloorMat, 0.004f, 0, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = FloorSize;
                    main.startColor = WithAlpha(FrostFloorColor, 0.95f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                });

                AddGroundLayer(root, "BoundaryRing", ringMat, 0.014f, 2, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = RingSize;
                    main.startColor = WithAlpha(FrostRingColor, 0.95f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                });

                // 옅은 서리 안개 — 스폰 1.45 + 0.40×성장 1.10 ≈ 1.89.
                AddBillboardLayer(root, "FrostMist", puffMat, 0.18f, 3, ps =>
                {
                    SetLoop(ps, 3.5f, new ParticleSystem.MinMaxCurve(2.5f, 3.5f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.50f, 0.80f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(FrostMistColor, 0.16f);
                    main.maxParticles = 26;
                    SetRate(ps, 6f);
                    SetDiscShape(ps, 1.45f, 1f, false);
                    SetRiseVelocity(ps, 0.12f);
                    SetAlphaOverLifetime(ps, FrostMistColor, 0f, 0.16f, 0f);
                    SetSizeOverLifetime(ps, 0.85f, 1.10f);
                });

                AddBillboardLayer(root, "FrostSparkles", glowMat, 0.12f, 4, ps =>
                {
                    SetLoop(ps, 2f, new ParticleSystem.MinMaxCurve(1.2f, 2f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
                    main.startColor = WithAlpha(FrostSparkleColor, 0.85f);
                    main.maxParticles = 20;
                    SetRate(ps, 9f);
                    SetDiscShape(ps, 1.75f, 1f, false);
                    SetRiseVelocity(ps, 0.35f);
                    SetAlphaOverLifetime(ps, FrostSparkleColor, 0f, 0.85f, 0f);
                });

                // 가장자리 작은 결정 5개 안팎 — 수명 끝 페이드로 교체가 튀지 않게 한다.
                AddBillboardLayer(root, "EdgeShards", shardMat, 0.20f, 3, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.55f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
                    main.startColor = WithAlpha(IceShardColor, 0.92f);
                    main.maxParticles = 6;
                    SetRate(ps, 1.25f);
                    SetDiscShape(ps, 1.55f, 0.25f, false);
                    SetAlphaCurve(ps, IceShardColor, new[]
                    {
                        new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.12f),
                        new GradientAlphaKey(0.92f, 0.85f), new GradientAlphaKey(0f, 1f)
                    });
                });

                return SavePrefab(root, FrostZonePath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // V4 유닛 얼음 상태: 발밑 피벗, 결정 5개(반경 0.5 · 높이 약 1.0), 입자 상한 합 14 ≤ 16.
        // 크기는 유닛 크기 표 배율이 곱해진다(기준 크기 제작 — 큰 유닛 보정은 프리팹 뒤).
        private static GameObject BuildFrostFrozenPrefab(Material frostFloorMat, Material shardMat,
            Material puffMat, Material glowMat)
        {
            var root = new GameObject("vfx_frostprison_frozen");
            try
            {
                // 발밑 얼음 원판 — 지름 1.04, 텍스처 가장자리 기준 반경 약 0.50.
                AddGroundLayer(root, "BaseIce", frostFloorMat, 0.006f, 0, ps =>
                {
                    SetLoop(ps, 3f, 3f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = 1.04f;
                    main.startColor = WithAlpha(FrostFloorColor, 0.95f);
                    main.maxParticles = 2;
                    SetRate(ps, 1f / 3f);
                });

                // 가시 결정 5개 — 스폰 반경 0.30 + 결정 반폭 약 0.20 = 반경 0.50, 높이 약 1.0.
                AddBillboardLayer(root, "IceShards", shardMat, 0.50f, 2, ps =>
                {
                    SetLoop(ps, 2.6f, new ParticleSystem.MinMaxCurve(2.2f, 2.6f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.05f, 1.25f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
                    main.startColor = WithAlpha(IceShardColor, 0.96f);
                    main.maxParticles = 5;
                    SetRate(ps, 2.08f); // 수명 약 2.4초에 5개 유지
                    SetDiscShape(ps, 0.33f, 0.40f, false);
                    SetAlphaCurve(ps, IceShardColor, new[]
                    {
                        new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.96f, 0.10f),
                        new GradientAlphaKey(0.96f, 0.88f), new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeOverLifetime(ps, 0.92f, 1.0f);
                });

                AddBillboardLayer(root, "ColdMist", puffMat, 0.30f, 3, ps =>
                {
                    SetLoop(ps, 2.8f, new ParticleSystem.MinMaxCurve(2f, 2.8f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.40f, 0.58f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(FrostMistColor, 0.20f);
                    main.maxParticles = 3;
                    SetRate(ps, 1.25f);
                    SetDiscShape(ps, 0.16f, 1f, false);
                    SetRiseVelocity(ps, 0.10f);
                    SetAlphaOverLifetime(ps, FrostMistColor, 0f, 0.20f, 0f);
                });

                AddBillboardLayer(root, "FrostSparkles", glowMat, 0.25f, 4, ps =>
                {
                    SetLoop(ps, 1.7f, new ParticleSystem.MinMaxCurve(1.1f, 1.7f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.11f);
                    main.startColor = WithAlpha(FrostSparkleColor, 0.80f);
                    main.maxParticles = 4;
                    SetRate(ps, 2.8f);
                    SetDiscShape(ps, 0.38f, 1f, false);
                    SetRiseVelocity(ps, 0.30f);
                    SetAlphaOverLifetime(ps, FrostSparkleColor, 0f, 0.80f, 0f);
                });

                return SavePrefab(root, FrostFrozenPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 서리 감옥 발동(0.7초 1회): 바닥에서 서리가 퍼지고 얼음 결정이 솟는다.
        private static GameObject BuildFrostCastPrefab(Material ringMat, Material frostFloorMat,
            Material shardMat, Material glowMat)
        {
            var root = new GameObject("vfx_frostprison_cast");
            try
            {
                AddGroundLayer(root, "CastRing", ringMat, 0.014f, 2, ps =>
                {
                    SetOneShot(ps, 0.7f, 0.7f, 1);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = RingSize;
                    main.startColor = WithAlpha(FrostRingColor, 0.95f);
                    main.maxParticles = 1;
                    SetAlphaCurve(ps, FrostRingColor, new[]
                    {
                        new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.70f, 0.55f),
                        new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.12f), new Keyframe(0.7f, 1f), new Keyframe(1f, 1f)
                    });
                });

                AddGroundLayer(root, "FrostSpread", frostFloorMat, 0.006f, 0, ps =>
                {
                    SetOneShot(ps, 0.7f, 0.7f, 1);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = FloorSize;
                    main.startColor = WithAlpha(FrostFloorColor, 0.90f);
                    main.maxParticles = 1;
                    SetAlphaCurve(ps, FrostFloorColor, new[]
                    {
                        new GradientAlphaKey(0.90f, 0f), new GradientAlphaKey(0.75f, 0.55f),
                        new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.08f), new Keyframe(0.7f, 1f), new Keyframe(1f, 1f)
                    });
                });

                // 바깥 결정 솟음 — 스폰 반경 1.45 안쪽, 크기 성장으로 솟는 느낌을 낸다.
                AddBillboardLayer(root, "ShardsOuter", shardMat, 0.28f, 3, ps =>
                {
                    SetOneShot(ps, 0.7f, new ParticleSystem.MinMaxCurve(0.55f, 0.7f), 14);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
                    main.startColor = WithAlpha(IceShardColor, 0.97f);
                    main.gravityModifier = 0.18f;
                    main.maxParticles = 14;
                    SetDiscShape(ps, 1.45f, 0.30f, false);
                    SetRiseVelocity(ps, 0.70f);
                    SetAlphaCurve(ps, IceShardColor, new[]
                    {
                        new GradientAlphaKey(0.97f, 0f), new GradientAlphaKey(0.97f, 0.65f),
                        new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.30f), new Keyframe(0.45f, 1.05f), new Keyframe(1f, 1f)
                    });
                });

                AddBillboardLayer(root, "ShardsInner", shardMat, 0.22f, 3, ps =>
                {
                    SetOneShot(ps, 0.7f, new ParticleSystem.MinMaxCurve(0.5f, 0.65f), 8);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.40f, 0.70f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
                    main.startColor = WithAlpha(IceShardColor, 0.97f);
                    main.gravityModifier = 0.18f;
                    main.maxParticles = 8;
                    SetDiscShape(ps, 0.65f, 0.60f, false);
                    SetRiseVelocity(ps, 0.60f);
                    SetAlphaCurve(ps, IceShardColor, new[]
                    {
                        new GradientAlphaKey(0.97f, 0f), new GradientAlphaKey(0.97f, 0.65f),
                        new GradientAlphaKey(0f, 1f)
                    });
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.30f), new Keyframe(0.45f, 1.05f), new Keyframe(1f, 1f)
                    });
                });

                AddBillboardLayer(root, "SparkleBurst", glowMat, 0.15f, 4, ps =>
                {
                    SetOneShot(ps, 0.65f, new ParticleSystem.MinMaxCurve(0.40f, 0.65f), 20);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
                    main.startSpeed = 0.30f;
                    main.startColor = WithAlpha(FrostSparkleColor, 0.90f);
                    main.maxParticles = 20;
                    SetDiscShape(ps, 1.60f, 1f, false);
                    SetRiseVelocity(ps, 0.80f);
                    SetAlphaOverLifetime(ps, FrostSparkleColor, 0.90f, 0.90f, 0f);
                });

                return SavePrefab(root, FrostCastPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // V9 수액 늪 구역: 호박색 수액 바닥 + 얇은 경계 링 + 천천히 끓는 거품. 유닛 표시 없음.
        private static GameObject BuildSapZonePrefab(Material ringMat, Material sapFloorMat,
            Material bubbleMat, Material puffMat, Material glowMat)
        {
            var root = new GameObject("vfx_sapswamp_zone");
            try
            {
                AddGroundLayer(root, "SapFloor", sapFloorMat, 0.004f, 0, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = FloorSize;
                    main.startColor = WithAlpha(SapFloorColor, 0.95f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                });

                AddGroundLayer(root, "BoundaryRing", ringMat, 0.014f, 2, ps =>
                {
                    SetLoop(ps, 4f, 4f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = RingSize;
                    main.startColor = WithAlpha(SapRingColor, 0.97f);
                    main.maxParticles = 2;
                    SetRate(ps, 0.25f);
                });

                // 느리게 움직이는 짙은 수액 얼룩 — 정지한 바닥 텍스처에 생기를 준다.
                AddGroundLayer(root, "SapBlobs", puffMat, 0.008f, 1, ps =>
                {
                    SetLoop(ps, 4.5f, new ParticleSystem.MinMaxCurve(3.5f, 4.5f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.70f, 1.10f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SapBlobColor, 0.10f);
                    main.maxParticles = 20;
                    SetRate(ps, 4f);
                    SetDiscShape(ps, 1.20f, 1f, true);
                    SetAlphaOverLifetime(ps, SapBlobColor, 0f, 0.10f, 0f);
                    SetSizeOverLifetime(ps, 0.90f, 1.08f);
                    SetSlowRotation(ps, 0.08f);
                });

                // 바닥 거품 — 부풀어 오르다 터지는 크기 곡선. 스폰 1.50 + 0.22×1.18 ≈ 1.76.
                AddGroundLayer(root, "BubblesFlat", bubbleMat, 0.016f, 3, ps =>
                {
                    SetLoop(ps, 2.8f, new ParticleSystem.MinMaxCurve(1.8f, 2.8f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.44f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(SapBubbleColor, 0.95f);
                    main.maxParticles = 26;
                    SetRate(ps, 8f);
                    SetDiscShape(ps, 1.50f, 1f, true);
                    SetAlphaOverLifetime(ps, SapBubbleColor, 0f, 0.95f, 0f);
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.35f), new Keyframe(0.75f, 1f), new Keyframe(1f, 1.18f)
                    });
                });

                // 살짝 떠오르는 거품.
                AddBillboardLayer(root, "BubblesRise", bubbleMat, 0.06f, 4, ps =>
                {
                    SetLoop(ps, 2.2f, new ParticleSystem.MinMaxCurve(1.4f, 2.2f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                    main.startColor = WithAlpha(SapBubbleColor, 0.55f);
                    main.maxParticles = 14;
                    SetRate(ps, 5f);
                    SetDiscShape(ps, 1.55f, 1f, false);
                    SetRiseVelocity(ps, 0.28f);
                    SetAlphaOverLifetime(ps, SapBubbleColor, 0f, 0.55f, 0f);
                    SetSizeOverLifetime(ps, 0.70f, 1.10f);
                });

                AddBillboardLayer(root, "GlossSparkles", glowMat, 0.10f, 4, ps =>
                {
                    SetLoop(ps, 1.6f, new ParticleSystem.MinMaxCurve(1f, 1.6f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.10f);
                    main.startColor = WithAlpha(SapBubbleColor, 0.70f);
                    main.maxParticles = 12;
                    SetRate(ps, 5f);
                    SetDiscShape(ps, 1.70f, 1f, false);
                    SetRiseVelocity(ps, 0.15f);
                    SetAlphaOverLifetime(ps, SapBubbleColor, 0f, 0.70f, 0f);
                });

                return SavePrefab(root, SapZonePath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // ====================================================================
        // 레이어 공통 도우미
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

        // 카메라를 보는 레이어(연기·결정·반짝이).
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
            // 기본 Shape(콘)가 켜져 있으면 링·원판 입자가 중심에서 벗어나 스폰된다. 필요한 레이어만 켠다.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            return ps;
        }

        private static void FinishRenderer(ParticleSystemRenderer renderer, Material material, int sortingOrder)
        {
            renderer.material = material;
            renderer.sortingOrder = sortingOrder;
            renderer.maxParticleSize = 1f; // 지름 4.17 링이 화면 비율 상한에 잘리지 않게(공습 경고와 같은 값)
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

        private static void SetOneShot(ParticleSystem ps, float duration,
            ParticleSystem.MinMaxCurve lifetime, int burstCount)
        {
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = lifetime;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });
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

        private static void SetRiseVelocity(ParticleSystem ps, float ySpeed)
        {
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = new ParticleSystem.MinMaxCurve(ySpeed);
        }

        private static void SetNoise(ParticleSystem ps, float strength, float frequency)
        {
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
        }

        private static void SetSlowRotation(ParticleSystem ps, float zSpeed)
        {
            ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(zSpeed);
        }

        private static void SetAlphaOverLifetime(ParticleSystem ps, Color color,
            float alphaStart, float alphaMid, float alphaEnd)
        {
            SetAlphaCurve(ps, color, new[]
            {
                new GradientAlphaKey(alphaStart, 0f),
                new GradientAlphaKey(alphaMid, 0.35f),
                new GradientAlphaKey(alphaEnd, 1f)
            });
        }

        private static void SetAlphaCurve(ParticleSystem ps, Color color, GradientAlphaKey[] alphaKeys)
        {
            ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                alphaKeys);
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeOverLifetime(ParticleSystem ps, float startScale, float endScale)
        {
            SetSizeCurve(ps, new[] { new Keyframe(0f, startScale), new Keyframe(1f, endScale) });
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
        // 계약 검증 — 게임이 재생 전에 검사하는 조건을 제작 시점에 확인한다.
        // ====================================================================

        private static void ValidateLoopContract(GameObject prefab)
        {
            foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                if (!main.loop || main.stopAction != ParticleSystemStopAction.None
                    || main.simulationSpace != ParticleSystemSimulationSpace.Local
                    || main.scalingMode != ParticleSystemScalingMode.Hierarchy
                    || ps.emission.burstCount != 0)
                {
                    throw new InvalidOperationException(
                        "[ZONE-VFX] 상태 계약 위반: " + prefab.name + "/" + ps.name);
                }
            }
            Debug.Log("[ZONE-VFX] 루프 계약 확인: " + prefab.name);
        }

        private static void ValidateOneShot(GameObject prefab)
        {
            foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                if (main.loop || main.scalingMode != ParticleSystemScalingMode.Hierarchy)
                {
                    throw new InvalidOperationException(
                        "[ZONE-VFX] 1회 재생 계약 위반: " + prefab.name + "/" + ps.name);
                }
            }
            Debug.Log("[ZONE-VFX] 1회 계약 확인: " + prefab.name);
        }

        // ====================================================================
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        private static GameObject[] s_zoneReference;   // 반경 2 기준 원판(어두운 테두리 + 밝은 안쪽)
        private static GameObject[] s_unitReference;   // 유닛 자리표시 + 반경 0.5 원판

        [MenuItem("Hexiege/VFX/구역 스킬 VFX A그룹 미리보기 캡처")]
        public static void CapturePreview()
        {
            GameObject smokeZone = LoadPrefab(SmokeZonePath);
            GameObject frostZone = LoadPrefab(FrostZonePath);
            GameObject frostFrozen = LoadPrefab(FrostFrozenPath);
            GameObject frostCast = LoadPrefab(FrostCastPath);
            GameObject sapZone = LoadPrefab(SapZonePath);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 + 반경 2 기준 원판(살짝 큰 어두운 테두리) — 경계 일치·번짐 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(3f, 1f, 3f),
                new Color(0.72f, 0.74f, 0.70f));
            s_zoneReference = new[]
            {
                CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f),
                    new Vector3((ReferenceRadius + 0.09f) * 2f, 0.025f, (ReferenceRadius + 0.09f) * 2f),
                    new Color(0.16f, 0.22f, 0.26f)),
                CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f),
                    new Vector3(ReferenceRadius * 2f, 0.025f, ReferenceRadius * 2f),
                    new Color(0.78f, 0.76f, 0.72f))
            };
            // 유닛 자리표시(몸통 + 머리)와 반경 0.5 기준 원판 — 유닛 얼음 크기 판단용.
            s_unitReference = new[]
            {
                CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f),
                    new Vector3(1.18f, 0.025f, 1.18f), new Color(0.16f, 0.22f, 0.26f)),
                CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f),
                    new Vector3(1f, 0.025f, 1f), new Color(0.78f, 0.76f, 0.72f)),
                CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f),
                    new Vector3(0.5f, 0.35f, 0.5f), new Color(0.45f, 0.50f, 0.55f)),
                CreatePrimitive(PrimitiveType.Sphere, new Vector3(0f, 0.88f, 0f),
                    new Vector3(0.42f, 0.42f, 0.42f), new Color(0.60f, 0.64f, 0.68f))
            };
            SetActive(s_unitReference, false);

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.1f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));

            Capture(camera, new[] { (smokeZone, 2.5f) }, "ZoneVfxPreview_Smoke.png");
            Capture(camera, new[] { (frostZone, 2.5f) }, "ZoneVfxPreview_FrostZone.png");
            Capture(camera, new[] { (sapZone, 2.5f) }, "ZoneVfxPreview_Sap.png");
            Capture(camera, new[] { (frostCast, 0.32f) }, "ZoneVfxPreview_FrostCast.png");

            // 유닛 얼음: 반경 2 원판을 끄고 유닛 자리표시 + 반경 0.5 원판으로 바꾼다.
            SetActive(s_zoneReference, false);
            SetActive(s_unitReference, true);
            camera.orthographicSize = 1.7f;
            Capture(camera, new[] { (frostFrozen, 2.5f) }, "ZoneVfxPreview_FrostFrozen.png");
            camera.orthographicSize = 3.1f;

            // 합성: 서리 구역 + 발동 중 + 얼어붙은 유닛.
            SetActive(s_zoneReference, true);
            Capture(camera, new[] { (frostZone, 2.5f), (frostCast, 0.32f), (frostFrozen, 2.5f) },
                "ZoneVfxPreview_FrostCombined.png");

            Debug.Log("[ZONE-VFX] 미리보기 캡처 완료 (프로젝트 루트 ZoneVfxPreview_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.ZoneSkillVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException("프리팹이 없습니다. 먼저 제작 메뉴를 실행하세요: " + path);
            return prefab;
        }

        private static void SetActive(GameObject[] objects, bool active)
        {
            foreach (GameObject go in objects) go.SetActive(active);
        }

        private static void Capture(Camera camera, (GameObject prefab, float time)[] items, string fileName)
        {
            var instances = new GameObject[items.Length];
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    instances[i] = UnityEngine.Object.Instantiate(items[i].prefab);
                    foreach (ParticleSystem ps in instances[i].GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.Simulate(items[i].time, false, true, true);
                        ps.Pause(true);
                    }
                }

                const int width = 960;
                const int height = 720;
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
            material.color = color;
            go.GetComponent<Renderer>().material = material;
            return go;
        }
    }
}
