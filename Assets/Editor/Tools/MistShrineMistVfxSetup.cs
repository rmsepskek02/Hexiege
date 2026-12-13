// ============================================================================
// MistShrineMistVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// MistShrine 물안개 VFX(cast · loop) 프리팹을 코드로 제작하고 BuildingEffectConfig 칸에 연결한다.
// 2026-12-13 물안개 VFX 제작 (VFXSFXList 「건물 특수 효과 이펙트」).
//
// 무엇을 만드나:
//   · 텍스처 2장(절차 생성): Assets/_Project/Art/VFX/MistShrine/tex_vfx_mist_puff.png (부드러운 안개 덩어리)
//                             Assets/_Project/Art/VFX/MistShrine/tex_vfx_mist_ring.png (경계 링 + 옅은 채움)
//   · 머티리얼 3개: Assets/_Project/Materials/VFX/Mat_VFX_Mist.mat (알파 블렌드 — PuffCloud 복제)
//                   Mat_VFX_MistRing.mat (Ring 복제) · Mat_VFX_MistGlow.mat (GlowAdditive 복제)
//   · 프리팹 2개: Assets/_Project/Prefabs/VFX/Buildings/vfx_mistshrine_mist_cast.prefab (시전 1회)
//                 Assets/_Project/Prefabs/VFX/Buildings/vfx_mistshrine_mist_loop.prefab (지속 루프)
//   · 프리셋 2개: Resources/Config/EffectPresets/EffectPreset_MistShrine_MistCast.asset · _MistLoop.asset
//   · BuildingEffectConfig.asset의 MistShrine 칸(_mistShrineCastPreset · _mistShrineLoopPreset)에 연결.
//
// 규격 (SkillVFXDesign 2절 공통 규격 준용):
//   · 프리팹은 회복 반경 3(SpecialAttackConfig.MistRadius 현재값) 기준으로 제작. 화면이 실제 반경 ÷ 3 배율로 재생.
//   · 보이는 경계 = 판정 반경: loop 바닥 링의 가장 진한 선 바깥 가장자리 = 반경 3, 흐린 꼬리 ≤ 3.15.
//     링 텍스처 바깥 가장자리는 반폭의 96% 지점이라, 수평 빌보드 입자 크기 = 지름 6 ÷ 0.96 × √2 ≈ 8.84.
//   · 루트 피벗 = 건물 중심 지면, 회전 항등, Scaling Mode Hierarchy, 팀 색 구분 없음, AudioSource 없음.
//   · loop는 모든 파티클 Looping ON · Stop Action None (상태 루프 계약 — EffectManager.StartSkillZoneVfx 검사).
//   · 범위 표시 원(MistShrineRangeIndicator)은 패널 열림 때만 보이는 별도 UI라, 지속 중 경계는 loop 바닥 링이 맡는다.
//
// 다시 실행하면 같은 경로의 에셋을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일의 상수를 고치고 다시 실행한다.
// 2026-12-13 조정: 실제 게임 화면 피드백 반영 — 링을 얇고 옅게, 안개는 흰빛 섞인 색으로 크고 짙게.
// 2026-12-13 2차 조정: 안개가 힐 반경 밖으로 번져 경계가 무너짐 — 퍼프 축소 + 스폰 반경 제한(중심+반지름 ≤ 3.1) + 개수 증가로 밀도 유지.
// 미리보기 캡처(CapturePreview): 격리 씬에 프리팹을 띄워 파티클을 시뮬레이션하고 PNG 3장을 프로젝트 루트에 저장한다.
// ============================================================================

using System;
using System.IO;
using Hexiege.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class MistShrineMistVfxSetup
    {
        private const string TextureFolder = "Assets/_Project/Art/VFX/MistShrine";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Buildings";
        private const string PresetFolder = "Assets/_Project/Resources/Config/EffectPresets";
        private const string BuildingEffectConfigPath = "Assets/_Project/Resources/Config/BuildingEffectConfig.asset";

        // 제작 기준 반경(월드 단위) — SpecialAttackConfig.MistRadius 현재값과 같다.
        private const float ReferenceRadius = 3f;
        // 링 텍스처에서 가장 진한 선 바깥 가장자리의 반폭 비율(아래 MakeRingTexture와 한 쌍).
        private const float RingOuterRatio = 0.96f;

        private static readonly Color MistColor = new Color(0.75f, 0.95f, 0.97f, 1f); // 흰빛 섞인 옅은 청록 — 청록 일색이면 안개가 아니라 빛으로 보인다
        private static readonly Color RingColor = new Color(0.45f, 0.85f, 0.90f, 1f); // 경계 링 전용 — 안개보다 살짝 진해 경계가 읽힌다
        private static readonly Color HealColor = new Color(0.72f, 1f, 0.86f, 1f);

        [MenuItem("Hexiege/VFX/MistShrine 물안개 VFX 제작")]
        public static void Run()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(PresetFolder);

            Texture2D puff = MakePuffTexture();
            Texture2D ring = MakeRingTexture();
            Texture2D glow = MakeGlowTexture();
            SaveTexture(puff, TextureFolder + "/tex_vfx_mist_puff.png");
            SaveTexture(ring, TextureFolder + "/tex_vfx_mist_ring.png");
            SaveTexture(glow, TextureFolder + "/tex_vfx_mist_glow.png");
            AssetDatabase.Refresh();

            puff = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_mist_puff.png");
            ring = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_mist_ring.png");
            glow = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_mist_glow.png");

            Material mistMat = MakeMaterial("Mat_VFX_Mist", "Mat_VFX_PuffCloud", puff);
            Material ringMat = MakeMaterial("Mat_VFX_MistRing", "Mat_VFX_Ring", ring);
            Material glowMat = MakeMaterial("Mat_VFX_MistGlow", "Mat_VFX_GlowAdditive", glow);

            GameObject castPrefab = BuildCastPrefab(mistMat, ringMat, glowMat);
            GameObject loopPrefab = BuildLoopPrefab(mistMat, ringMat, glowMat);

            EffectPreset castPreset = MakePreset("EffectPreset_MistShrine_MistCast", castPrefab);
            EffectPreset loopPreset = MakePreset("EffectPreset_MistShrine_MistLoop", loopPrefab);
            AssignToConfig(castPreset, loopPreset);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MIST-VFX] MistShrine 물안개 VFX 제작 완료: cast=" + castPrefab.name + ", loop=" + loopPrefab.name);
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.MistShrineMistVfxSetup.RunBatch </summary>
        public static void RunBatch()
        {
            Run();
        }

        // ====================================================================
        // 텍스처 절차 생성
        // ====================================================================

        // 부드러운 안개 덩어리: 무작위 가우시안 덩어리 여러 개를 겹치고 가장자리를 둥글게 자른다(고정 시드 — 재실행해도 같은 모양).
        private static Texture2D MakePuffTexture()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(20261213);
            const int blobCount = 34;
            var blobs = new Vector4[blobCount]; // x, y, sigma, weight
            for (int i = 0; i < blobCount; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = (float)Math.Sqrt(rng.NextDouble()) * 0.34f;
                blobs[i] = new Vector4(
                    0.5f + Mathf.Cos(angle) * dist,
                    0.5f + Mathf.Sin(angle) * dist,
                    0.10f + (float)rng.NextDouble() * 0.15f,
                    0.4f + (float)rng.NextDouble() * 0.55f);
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
                float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f; // 0 중심 ~ 1 가장자리
                float edge = 1f - Smooth01(0.50f, 1f, r);
                float alpha = Mathf.Clamp01(sum * 0.68f) * edge;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 반짝이용 작은 빛 점: 중심에서 부드럽게 사라지는 방사형 그라데이션(네모 블록 방지).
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

        // 경계 링: 가장 진한 선 바깥 가장자리 = 반폭의 RingOuterRatio(0.96), 안쪽은 옅은 채움, 바깥 꼬리는 1.0에서 0.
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
                float fill = 0.02f * (1f - Smooth01(0.55f, 0.92f, r));
                float band = Smooth01(0.918f, 0.948f, r) * (1f - Smooth01(RingOuterRatio, 0.99f, r)); // 밴드 폭 종전의 약 1/3
                float alpha = Mathf.Clamp01(fill + band * 0.55f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // GLSL식 smoothstep(Mathf.SmoothStep은 from~to 보간이라 용도가 다르다).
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
        }

        // ====================================================================
        // 머티리얼 · 프리셋 · 설정 연결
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

        private static EffectPreset MakePreset(string name, GameObject prefab)
        {
            string path = PresetFolder + "/" + name + ".asset";
            EffectPreset preset = AssetDatabase.LoadAssetAtPath<EffectPreset>(path);
            if (preset == null)
            {
                preset = ScriptableObject.CreateInstance<EffectPreset>();
                preset.name = name;
                AssetDatabase.CreateAsset(preset, path);
            }
            var so = new SerializedObject(preset);
            so.FindProperty("_vfxPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static void AssignToConfig(EffectPreset castPreset, EffectPreset loopPreset)
        {
            BuildingEffectConfig config = AssetDatabase.LoadAssetAtPath<BuildingEffectConfig>(BuildingEffectConfigPath);
            if (config == null)
            {
                Debug.LogError("[MIST-VFX] BuildingEffectConfig를 찾지 못했습니다: " + BuildingEffectConfigPath);
                return;
            }
            var so = new SerializedObject(config);
            so.FindProperty("_mistShrineCastPreset").objectReferenceValue = castPreset;
            so.FindProperty("_mistShrineLoopPreset").objectReferenceValue = loopPreset;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        // ====================================================================
        // 프리팹 제작
        // ====================================================================

        private static GameObject BuildLoopPrefab(Material mistMat, Material ringMat, Material glowMat)
        {
            var root = new GameObject("vfx_mistshrine_mist_loop");
            try
            {
                // 1) 경계 링 — 가장 진한 선 바깥 가장자리 = 반경 3. 수평 빌보드라 크기 = 지름 ÷ 링 비율 × √2.
                float ringSize = ReferenceRadius * 2f / RingOuterRatio * Mathf.Sqrt(2f);
                AddLayer(root, "BoundaryRing", ringMat, ParticleSystemRenderMode.HorizontalBillboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = true;
                    main.duration = 4f;
                    main.startLifetime = 4f;
                    main.startSpeed = 0f;
                    main.startSize = ringSize;
                    main.startColor = WithAlpha(RingColor, 0.42f);
                    main.maxParticles = 2;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0.25f; // 수명 4초에 1개 유지
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) }); // 시작 즉시 링 표시(첫 방출까지 4초 대기 방지)
                    SetColorOverLifetime(ps, RingColor, 0.40f, 0.55f, 0.40f);
                });

                // 2) 바닥 안개 — 지면에 눕는 덩어리. 퍼프가 크면 중심이 반경 안이어도 가장자리가 밖으로 번지므로
                //    크기를 줄이고 스폰 반경을 제한한다(중심 반경 + 퍼프 반지름 ≤ 3.1). 안쪽은 짙게, 바깥쪽은 옅게 깔아
                //    경계로 갈수록 옅어지는 느낌을 낸다.
                AddLayer(root, "GroundMist", mistMat, ParticleSystemRenderMode.HorizontalBillboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = true;
                    main.duration = 5f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
                    main.startSpeed = 0.01f;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(MistColor, 0.32f);
                    main.maxParticles = 64;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 9f;
                    SetCircleShape(ps, 0.95f);
                    SetColorOverLifetime(ps, MistColor, 0f, 0.32f, 0f);
                    SetSizeOverLifetime(ps, 0.8f, 1.1f);
                    ParticleSystem.NoiseModule groundNoise = ps.noise;
                    groundNoise.enabled = true;
                    groundNoise.strength = 0.03f;
                    groundNoise.frequency = 0.3f;
                });
                AddLayer(root, "GroundMistOuter", mistMat, ParticleSystemRenderMode.HorizontalBillboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = true;
                    main.duration = 5f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
                    main.startSpeed = 0.01f;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.2f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(MistColor, 0.24f);
                    main.maxParticles = 56;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 9f;
                    SetCircleShape(ps, 1.75f); // 1.75 + 1.1(최대 반지름)×1.1(성장) ≈ 2.96 ≤ 3.1
                    SetColorOverLifetime(ps, MistColor, 0f, 0.24f, 0f);
                    SetSizeOverLifetime(ps, 0.8f, 1.1f);
                    ParticleSystem.NoiseModule groundNoise = ps.noise;
                    groundNoise.enabled = true;
                    groundNoise.strength = 0.03f;
                    groundNoise.frequency = 0.3f;
                });

                // 3) 떠오르는 안개 — 건물 주위에서 천천히 올라가며 흩어진다.
                AddLayer(root, "RisingMist", mistMat, ParticleSystemRenderMode.Billboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = true;
                    main.duration = 5f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.8f);
                    main.startSpeed = 0.02f;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(MistColor, 0.34f);
                    main.maxParticles = 64;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 9f;
                    SetCircleShape(ps, 2.0f); // 2.0 + 0.8(최대 반지름)×1.15(성장) ≈ 2.92 ≤ 3.1
                    ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.space = ParticleSystemSimulationSpace.Local;
                    velocity.y = new ParticleSystem.MinMaxCurve(0.18f);
                    ParticleSystem.NoiseModule noise = ps.noise;
                    noise.enabled = true;
                    noise.strength = 0.08f; // 드리프트가 반경 밖으로 밀지 않게 축소 — 상승은 velocity.y가 맡는다
                    noise.frequency = 0.5f;
                    SetColorOverLifetime(ps, MistColor, 0f, 0.34f, 0f);
                    SetSizeOverLifetime(ps, 0.85f, 1.15f);
                });

                // 4) 회복 반짝이 — 작은 빛 점이 올라가며 힐 범위 안임을 알린다.
                AddLayer(root, "HealSparkles", glowMat, ParticleSystemRenderMode.Billboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = true;
                    main.duration = 5f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
                    main.startSpeed = 0.05f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
                    main.startColor = WithAlpha(HealColor, 0.55f);
                    main.maxParticles = 22;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 7f;
                    SetCircleShape(ps, 2.6f);
                    ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.space = ParticleSystemSimulationSpace.Local;
                    velocity.y = new ParticleSystem.MinMaxCurve(0.45f);
                    SetColorOverLifetime(ps, HealColor, 0f, 0.55f, 0f);
                });

                return SavePrefab(root, PrefabFolder + "/vfx_mistshrine_mist_loop.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildCastPrefab(Material mistMat, Material ringMat, Material glowMat)
        {
            var root = new GameObject("vfx_mistshrine_mist_cast");
            try
            {
                float ringSize = ReferenceRadius * 2f / RingOuterRatio * Mathf.Sqrt(2f);

                // 1) 퍼지는 링 — 건물에서 회복 범위 경계까지 번진다.
                AddLayer(root, "CastRing", ringMat, ParticleSystemRenderMode.HorizontalBillboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = false;
                    main.duration = 0.85f;
                    main.startLifetime = 0.85f;
                    main.startSpeed = 0f;
                    main.startSize = ringSize;
                    main.startColor = WithAlpha(RingColor, 0.5f);
                    main.maxParticles = 2;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                    SetSizeOverLifetime(ps, 0.12f, 1f);
                    SetColorOverLifetime(ps, RingColor, 0.55f, 0.40f, 0f);
                });

                // 2) 바닥 섬광 — 시전 순간 범위 안이 한 번 밝아진다.
                AddLayer(root, "CastGlow", glowMat, ParticleSystemRenderMode.HorizontalBillboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = false;
                    main.duration = 0.7f;
                    main.startLifetime = 0.7f;
                    main.startSpeed = 0f;
                    main.startSize = ReferenceRadius * 2f * Mathf.Sqrt(2f) * 0.92f;
                    main.startColor = WithAlpha(MistColor, 0.12f);
                    main.maxParticles = 2;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                    SetColorOverLifetime(ps, MistColor, 0.12f, 0.07f, 0f);
                });

                // 3) 안개 분출 — 건물에서 바깥으로 덩어리가 퍼진다.
                AddLayer(root, "CastPuffs", mistMat, ParticleSystemRenderMode.Billboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = false;
                    main.duration = 2.2f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = WithAlpha(MistColor, 0.38f);
                    main.gravityModifier = -0.04f; // 살짝 떠오른다
                    main.maxParticles = 40;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) });
                    SetCircleShape(ps, 0.6f);
                    SetColorOverLifetime(ps, MistColor, 0f, 0.38f, 0f);
                    SetSizeOverLifetime(ps, 0.7f, 1.2f);
                });

                // 4) 회복 반짝이 분출.
                AddLayer(root, "CastSparkles", glowMat, ParticleSystemRenderMode.Billboard, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = false;
                    main.duration = 1.4f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                    main.startColor = WithAlpha(HealColor, 0.6f);
                    main.gravityModifier = -0.10f;
                    main.maxParticles = 20;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
                    ParticleSystem.ShapeModule shape = ps.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.5f;
                    SetColorOverLifetime(ps, HealColor, 0f, 0.6f, 0f);
                });

                return SavePrefab(root, PrefabFolder + "/vfx_mistshrine_mist_cast.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null) throw new InvalidOperationException("프리팹 저장 실패: " + path);
            return prefab;
        }

        private static void AddLayer(GameObject root, string name, Material material,
                                     ParticleSystemRenderMode renderMode, Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;

            // 기본 Shape(콘)가 켜져 있으면 링 입자가 중심에서 벗어나 스폰된다. 필요한 레이어만 configure에서 켠다.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            configure(ps);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = renderMode;
            renderer.material = material;
            renderer.maxParticleSize = 0.75f; // 1이면 큰 수평 쿼드가 사라졌고 0.5면 경계 링이 실제 반경보다 작게 잘린다
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // 원형 방출 모양을 지면(XZ 평면)에 눕힌다.
        private static void SetCircleShape(ParticleSystem ps, float radius)
        {
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90f, 0f, 0f);
        }

        private static void SetColorOverLifetime(ParticleSystem ps, Color color, float alphaStart, float alphaMid, float alphaEnd)
        {
            ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(color, 0f),
                    new GradientColorKey(color, 0.5f),
                    new GradientColorKey(color, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(alphaStart, 0f),
                    new GradientAlphaKey(alphaMid, 0.35f),
                    new GradientAlphaKey(alphaEnd, 1f)
                });
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeOverLifetime(ParticleSystem ps, float startScale, float endScale)
        {
            ParticleSystem.SizeOverLifetimeModule module = ps.sizeOverLifetime;
            module.enabled = true;
            module.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, startScale),
                new Keyframe(1f, endScale)));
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
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        [MenuItem("Hexiege/VFX/MistShrine 물안개 VFX 미리보기 캡처")]
        public static void CapturePreview()
        {
            GameObject castPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/vfx_mistshrine_mist_cast.prefab");
            GameObject loopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/vfx_mistshrine_mist_loop.prefab");
            if (castPrefab == null || loopPrefab == null)
            {
                Debug.LogError("[MIST-VFX] 프리팹이 없습니다. 먼저 제작 메뉴를 실행하세요.");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 지면 + 회복 범위 원판 + 신전 자리표시(실제 모델 대신 크기 감각용).
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(3f, 1f, 3f),
                new Color(0.72f, 0.74f, 0.70f)); // 실제 게임의 밝은 타일 위에서 판단할 수 있게
            // 반경 3 원판 아래에 살짝 큰 어두운 테두리를 깔아, 안개가 경계 밖으로 얼마나 나가는지 캡처로 판단할 수 있게 한다.
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f),
                new Vector3((ReferenceRadius + 0.09f) * 2f, 0.025f, (ReferenceRadius + 0.09f) * 2f), new Color(0.16f, 0.30f, 0.36f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f),
                new Vector3(ReferenceRadius * 2f, 0.025f, ReferenceRadius * 2f), new Color(0.62f, 0.74f, 0.82f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.55f, 0.9f),
                new Color(0.35f, 0.65f, 0.62f));
            CreatePrimitive(PrimitiveType.Sphere, new Vector3(0f, 1.35f, 0f), new Vector3(0.7f, 0.7f, 0.7f),
                new Color(0.55f, 0.90f, 0.88f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.2f; // 링(지름 약 8.8)이 maxParticleSize 상한에 잘리지 않게
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));

            Capture(camera, castPrefab, null, 0.4f, "MistVfxPreview_Cast.png");
            Capture(camera, null, loopPrefab, 3.0f, "MistVfxPreview_Loop.png");
            Capture(camera, castPrefab, loopPrefab, 0.4f, "MistVfxPreview_Combined.png");
            Debug.Log("[MIST-VFX] 미리보기 캡처 완료 (프로젝트 루트 MistVfxPreview_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.MistShrineMistVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        private static void Capture(Camera camera, GameObject castPrefab, GameObject loopPrefab, float castTime, string fileName)
        {
            GameObject cast = castPrefab != null ? UnityEngine.Object.Instantiate(castPrefab) : null;
            GameObject loop = loopPrefab != null ? UnityEngine.Object.Instantiate(loopPrefab) : null;
            try
            {
                if (loop != null) Simulate(loop, 3.0f);
                if (cast != null) Simulate(cast, castTime);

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
                if (cast != null) UnityEngine.Object.DestroyImmediate(cast);
                if (loop != null) UnityEngine.Object.DestroyImmediate(loop);
            }
        }

        private static void Simulate(GameObject root, float time)
        {
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Simulate(time, false, true, true);
                ps.Pause(true);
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
