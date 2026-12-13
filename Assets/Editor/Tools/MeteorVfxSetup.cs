// ============================================================================
// MeteorVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 메테오(Spirit) 예고(telegraph) VFX를 vfx_meteor_fall 파생으로 제작하고,
// 착탄 vfx_meteor_impact와 함께 Skill_Spirit_Meteor 칸에 연결한다.
// 2026-12-13 메테오 예고 제작 + 착탄 연결 (SkillVFXDesign V2, VFXSFXList 메테오 행).
//
// 무엇을 하나:
//   · 예고 프리팹: Assets/_Project/Prefabs/VFX/Skills/vfx_meteor_telegraph.prefab
//     - 원본 vfx_meteor_fall을 복사해 운석 레이어(Meteor_Core · Meteor_Fire · Meteor_Smoke)를 지운다.
//       원본은 고치지 않는다(2026-11-29 사용자 결정 — fall 파생 예고 전용 프리팹).
//     - 남는 예고 3층: Warn_Outer_Ring(고정 범위 링) · Warn_Countdown_Ring(수축 카운트다운 링) · Warn_Fill(채움 빛).
//     - 규격: 기준 반경 2(링 바깥 가장자리 = 판정 반경 2 — SkillVFXDesign 2-2), 예고 기준 시간 1.5초
//       (자산 _warningVfxReferenceTime과 같음 — 착탄 지연이 바뀌면 코드가 재생 속도를 맞춘다).
//     - 조정: 바깥 링 수명을 1.6 → 1.5초로 맞춰 착탄 순간 끝나게 하고, 알파를 처음부터 읽히게 올리며
//       착탄이 가까울수록 진해지게 한다(긴장감).
//     - 링 텍스처는 전용 얇은 링으로 교체한다(2026-12-13 캡처 판단): 원본 충격 링 텍스처는 밴드가 두껍고
//       부드러워 밝은 타일에서 경계가 반경 2보다 안쪽으로 읽혔다. 쿼드 크기(5.56)는 그대로 두고,
//       텍스처 밴드 중심을 반경 1.93·바깥 가장자리 2.0에 맞춘 얇은 링을 절차 생성해 쓴다. 원본 텍스처·머티리얼은 고치지 않는다.
//   · 착탄 프리팹: 기존 vfx_meteor_impact(제작됨 · 사용자 1차 판정 괜찮음)를 그대로 연결만 한다.
//   · 연결: Skill_Spirit_Meteor.asset의 _activationVfxPrefab(예고) · _impactVfxPrefab(착탄) 칸.
//     몸체 칸(_fallingBodyVfxPrefab)은 건드리지 않는다. 재생·동기화는 SkillActivationVfxPresenter.Meteor.cs가
//     이미 담당한다(확정/수신 두 채널 — 호스트·클라이언트 양쪽 표시).
//
// 다시 실행하면 같은 경로 프리팹을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 다시 실행한다.
// 미리보기 캡처(CapturePreview): 격리 씬(밝은 지면 + 반경 2 원판)에 예고 3시점 · 착탄 3시점을 PNG로 저장한다.
// ============================================================================

using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class MeteorVfxSetup
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";
        private const string FallPrefabPath = PrefabFolder + "/vfx_meteor_fall.prefab";
        private const string TelegraphPrefabPath = PrefabFolder + "/vfx_meteor_telegraph.prefab";
        private const string ImpactPrefabPath = PrefabFolder + "/vfx_meteor_impact.prefab";
        private const string SkillAssetPath = "Assets/_Project/Resources/Config/Skills/Skill_Spirit_Meteor.asset";
        private const string RingTexturePath = "Assets/_Project/Art/VFX/Meteor/tex_vfx_meteor_ring.png";
        private const string RingMaterialPath = "Assets/_Project/Materials/VFX/Mat_VFX_MeteorRing.mat";
        private const string SourceRingMaterialPath = "Assets/_Project/Materials/VFX/Mat_VFX_Ring.mat";
        private const string BodyPrefabPath = PrefabFolder + "/vfx_meteor_body.prefab";

        // 제작 기준 반경(월드 단위) — Skill_Spirit_Meteor._radius · _vfxReferenceRadius 현재값과 같다.
        private const float ReferenceRadius = 2f;
        // 예고 기준 시간(초) — 자산 _warningVfxReferenceTime · _impactDelay 현재값과 같다.
        private const float WarningReferenceTime = 1.5f;

        [MenuItem("Hexiege/VFX/메테오 예고 VFX 제작 + 착탄 연결")]
        public static void Run()
        {
            GameObject telegraph = BuildTelegraphPrefab();
            GameObject impact = AssetDatabase.LoadAssetAtPath<GameObject>(ImpactPrefabPath);
            if (impact == null) throw new InvalidOperationException("착탄 프리팹이 없습니다: " + ImpactPrefabPath);
            ValidateImpact(impact);
            AssignToSkill(telegraph, impact);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[METEOR-VFX] 메테오 예고 제작 + 착탄 연결 완료: telegraph=" + telegraph.name + ", impact=" + impact.name);
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.MeteorVfxSetup.RunBatch </summary>
        public static void RunBatch()
        {
            Run();
        }

        // ====================================================================
        // 예고 프리팹 — vfx_meteor_fall 파생
        // ====================================================================

        private static GameObject BuildTelegraphPrefab()
        {
            GameObject fall = AssetDatabase.LoadAssetAtPath<GameObject>(FallPrefabPath);
            if (fall == null) throw new InvalidOperationException("원본 프리팹이 없습니다: " + FallPrefabPath);

            GameObject root = UnityEngine.Object.Instantiate(fall);
            try
            {
                root.name = "vfx_meteor_telegraph";
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;

                // 운석 레이어 제거 — 예고 전용으로 남긴다. 원본 fall은 고치지 않는다.
                foreach (string meteorLayer in new[] { "Meteor_Core", "Meteor_Fire", "Meteor_Smoke" })
                {
                    Transform child = root.transform.Find(meteorLayer);
                    if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
                }

                // 루트에 붙은 빈 파티클(크기 0)은 정리한다.
                ParticleSystem rootPs = root.GetComponent<ParticleSystem>();
                if (rootPs != null) UnityEngine.Object.DestroyImmediate(rootPs);
                ParticleSystemRenderer rootRenderer = root.GetComponent<ParticleSystemRenderer>();
                if (rootRenderer != null) UnityEngine.Object.DestroyImmediate(rootRenderer);

                // 캡처 실측: 지면 쿼드는 크기 수치보다 약 0.75배로 그려져 링이 반경 1.46으로 읽혔다.
                // 경계 링 바깥이 판정 반경 2에 닿도록 크기를 1.37배 보정한다(채움 빛은 1.30배).
                TuneLayer(root, "Warn_Outer_Ring", alphaStart: 0.9f, alphaEnd: 1f, sizeScale: 1.37f);
                TuneLayer(root, "Warn_Countdown_Ring", alphaStart: 0.7f, alphaEnd: 1f, sizeScale: 1.37f);
                TuneLayer(root, "Warn_Fill", alphaStart: 0.12f, alphaEnd: 0.30f, sizeScale: 1.30f);

                // 얇은 링 텍스처 머티리얼을 바깥 링·카운트다운 링에 입힌다(채움 빛은 원본 유지).
                Material ringMaterial = BuildRingMaterial();
                AssignMaterial(root, "Warn_Outer_Ring", ringMaterial);
                AssignMaterial(root, "Warn_Countdown_Ring", ringMaterial);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TelegraphPrefabPath);
                if (prefab == null) throw new InvalidOperationException("프리팹 저장 실패: " + TelegraphPrefabPath);
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 예고 한 층 조정: 지속·수명을 예고 기준 시간에 맞추고, 알파가 처음부터 읽히며 착탄 쪽으로 진해지게 한다.
        private static void TuneLayer(GameObject root, string layerName, float alphaStart, float alphaEnd, float sizeScale)
        {
            Transform child = root.transform.Find(layerName);
            if (child == null)
            {
                Debug.LogWarning("[METEOR-VFX] 예고 레이어를 찾지 못했습니다: " + layerName);
                return;
            }

            ParticleSystem ps = child.GetComponent<ParticleSystem>();
            if (ps == null) return;

            ParticleSystem.MainModule main = ps.main;
            main.duration = WarningReferenceTime;
            main.loop = false;
            main.startLifetime = WarningReferenceTime;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.startSize = main.startSize.constant * sizeScale;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(alphaStart, 0f),
                    new GradientAlphaKey(Mathf.Lerp(alphaStart, alphaEnd, 0.6f), 0.7f),
                    new GradientAlphaKey(alphaEnd, 1f)
                });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                // 큰 지면 쿼드(지름 5.56)가 화면 높이 비율 상한에 걸려 실제보다 작게 그려지지 않게 한다.
                renderer.maxParticleSize = 1f;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        // 얇은 링 텍스처를 절차 생성하고, 원본 링 머티리얼을 복제한 전용 머티리얼에 입힌다(원본은 고치지 않음).
        // 쿼드 지름 5.56(반지름 2.78) 기준: 밴드 중심 반경 1.93 = 텍스처 정규화 반경 0.694, 바깥 가장자리 2.0.
        private static Material BuildRingMaterial()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float band = Mathf.Exp(-Mathf.Pow((r - 0.694f) / 0.020f, 2f));
                    float glow = 0.18f * Mathf.Exp(-Mathf.Pow((r - 0.694f) / 0.055f, 2f));
                    float alpha = Mathf.Clamp01(band + glow);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            string folder = Path.GetDirectoryName(RingTexturePath);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = Path.GetDirectoryName(folder);
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
            File.WriteAllBytes(Path.Combine(UnityEngine.Application.dataPath, "..", RingTexturePath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(RingTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(RingTexturePath);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();

            Material source = AssetDatabase.LoadAssetAtPath<Material>(SourceRingMaterialPath);
            if (source == null) throw new InvalidOperationException("원본 링 머티리얼이 없습니다: " + SourceRingMaterialPath);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(RingMaterialPath);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, RingMaterialPath);
            }
            else
            {
                material.CopyPropertiesFromMaterial(source);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexturePath));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AssignMaterial(GameObject root, string layerName, Material material)
        {
            Transform child = root.transform.Find(layerName);
            if (child == null) return;
            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        // 착탄 프리팹 계약 확인만 한다(수정하지 않음): 1회 재생 · Hierarchy 스케일 · AudioSource 없음.
        private static void ValidateImpact(GameObject impact)
        {
            foreach (ParticleSystem ps in impact.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.main.loop)
                    Debug.LogWarning("[METEOR-VFX] 착탄 레이어가 Looping입니다(1회 계약 위반): " + ps.name);
                if (ps.main.scalingMode != ParticleSystemScalingMode.Hierarchy)
                    Debug.LogWarning("[METEOR-VFX] 착탄 레이어 스케일 모드가 Hierarchy가 아닙니다: " + ps.name);
            }
            if (impact.GetComponentInChildren<AudioSource>(true) != null)
                Debug.LogWarning("[METEOR-VFX] 착탄 프리팹에 AudioSource가 있습니다.");
        }

        // Skill_Spirit_Meteor의 예고(발동 VFX) · 착탄 칸에 연결한다. 몸체 칸은 건드리지 않는다.
        private static void AssignToSkill(GameObject telegraph, GameObject impact)
        {
            UnityEngine.Object skill = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(SkillAssetPath);
            if (skill == null) throw new InvalidOperationException("스킬 자산이 없습니다: " + SkillAssetPath);

            var so = new SerializedObject(skill);
            so.FindProperty("_activationVfxPrefab").objectReferenceValue = telegraph;
            so.FindProperty("_impactVfxPrefab").objectReferenceValue = impact;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skill);
        }

        // ====================================================================
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        [MenuItem("Hexiege/VFX/메테오 VFX 미리보기 캡처")]
        public static void CapturePreview()
        {
            GameObject telegraph = AssetDatabase.LoadAssetAtPath<GameObject>(TelegraphPrefabPath);
            GameObject impact = AssetDatabase.LoadAssetAtPath<GameObject>(ImpactPrefabPath);
            if (telegraph == null || impact == null)
            {
                Debug.LogError("[METEOR-VFX] 프리팹이 없습니다. 먼저 제작 메뉴를 실행하세요.");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 + 반경 2 원판(어두운 테두리 포함) — 링이 판정 반경에 맞는지, 밖으로 번지는지 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(3f, 1f, 3f),
                new Color(0.72f, 0.74f, 0.70f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f),
                new Vector3((ReferenceRadius + 0.07f) * 2f, 0.025f, (ReferenceRadius + 0.07f) * 2f),
                new Color(0.20f, 0.22f, 0.24f));
            CreatePrimitive(PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f),
                new Vector3(ReferenceRadius * 2f, 0.025f, ReferenceRadius * 2f), new Color(0.78f, 0.76f, 0.72f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.5f; // 큰 지면 쿼드가 화면 비율 상한에 걸리지 않게 넉넉히 잡는다(실제 게임 화면 비율과 비슷).
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));

            Capture(camera, telegraph, 0.2f, "MeteorVfxPreview_TelegraphEarly.png");
            Capture(camera, telegraph, 0.75f, "MeteorVfxPreview_TelegraphMid.png");
            Capture(camera, telegraph, 1.35f, "MeteorVfxPreview_TelegraphLate.png");
            Capture(camera, impact, 0.15f, "MeteorVfxPreview_ImpactEarly.png");
            Capture(camera, impact, 0.5f, "MeteorVfxPreview_ImpactMid.png");
            Capture(camera, impact, 1.2f, "MeteorVfxPreview_ImpactLate.png");

            // 몸체 착탄 순간: 프리젠터가 멈추는 높이(지면 0.06 + 몸체 반지름 보정 0.8)에서 화구가 타일에 닿는지 확인.
            GameObject body = AssetDatabase.LoadAssetAtPath<GameObject>(BodyPrefabPath);
            if (body != null) CaptureAt(camera, body, 0.5f, new Vector3(0f, 0.86f, 0f), "MeteorVfxPreview_BodyImpact.png");
            Debug.Log("[METEOR-VFX] 미리보기 캡처 완료 (프로젝트 루트 MeteorVfxPreview_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.MeteorVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        private static void Capture(Camera camera, GameObject prefab, float time, string fileName)
        {
            CaptureAt(camera, prefab, time, Vector3.zero, fileName);
        }

        private static void CaptureAt(Camera camera, GameObject prefab, float time, Vector3 position, string fileName)
        {
            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.transform.position = position;
            try
            {
                foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Simulate(time, false, true, true);
                    ps.Pause(true);
                    var particles = new ParticleSystem.Particle[ps.particleCount];
                    int count = ps.GetParticles(particles);
                    for (int i = 0; i < count; i++)
                        Debug.Log("[METEOR-VFX] capture particle " + fileName + " layer=" + ps.name + " size=" + particles[i].GetCurrentSize(ps) + " pos=" + particles[i].position);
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
                UnityEngine.Object.DestroyImmediate(instance);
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
