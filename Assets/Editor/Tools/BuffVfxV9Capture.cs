// ============================================================================
// BuffVfxV9Capture.cs  (에디터 전용 — Assets/Editor/Tools/)
// v11 검증 캡처: 문양 5종 확대(정면/비스듬) + 실제 유닛 적용 상태.
// 실제 유닛 프리팹 + 실제 크기 표 배율·발밑 보정(UnitEffectConfig) 적용.
// ============================================================================

using System.IO;
using Hexiege.Domain;
using Hexiege.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class BuffVfxV9Capture
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";

        public static void CaptureBatch()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            GameObject plane = CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f),
                new Vector3(4f, 1f, 4f), new Color(0.72f, 0.74f, 0.70f));
            plane.SetActive(false);

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);

            // ---- 문양 5종 확대: 윗줄 정면, 아랫줄 비스듬한 각도 ----
            (string part, string color)[] symbols =
            {
                ("Sword", "Red"), ("Shield", "Orange"), ("Cross", "Green"),
                ("Wing", "Sky"), ("Gear", "Yellow"),
            };
            for (int i = 0; i < symbols.Length; i++)
            {
                float x = (i - 2) * 0.95f;
                PlaceSymbol(symbols[i].part, symbols[i].color,
                    new Vector3(x, 0.62f, 0f), 180f);
                PlaceSymbol(symbols[i].part, symbols[i].color,
                    new Vector3(x, -0.62f, 0f), 180f - 38f);
            }
            camera.orthographicSize = 1.55f;
            cameraGo.transform.position = new Vector3(0f, 1.2f, -6f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0f));
            Render(camera, "BuffSymbolsV11_Preview.png", 1400, 860);

            // ---- 실제 유닛 적용 상태 7종 ----
            ClearSceneObjects();
            plane.SetActive(true);
            UnitEffectConfig config = AssetDatabase.LoadAssetAtPath<UnitEffectConfig>(
                "Assets/_Project/Resources/Config/UnitEffectConfig.asset");
            config.Initialize();

            (string unit, UnitType type, string status)[] rows =
            {
                ("Transcendence/Unit_FoxMagician_Blue", UnitType.FoxMagician, "vfx_flameblessing_status"),
                ("Transcendence/Unit_RabbitTrickster_Blue", UnitType.RabbitTrickster, "vfx_foresttailwind_status"),
                ("Transcendence/Unit_BearGuard_Blue", UnitType.BearGuard, "vfx_eartharmor_status"),
                ("Transcendence/Unit_MushroomBomber_Blue", UnitType.MushroomBomber, "vfx_rootsofregeneration_status"),
                ("Transcendence/Unit_LionKnight_Blue", UnitType.LionKnight, "vfx_forestroar_status"),
                ("Transcendence/Unit_EagleArcher_Blue", UnitType.EagleArcher, "vfx_tideblessing_status"),
                ("Transcendence/Unit_BloomFairy_Blue", UnitType.BloomFairy, "vfx_tacticalorder_status"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int col = i % 4, row = i / 4;
                var pos = new Vector3((col - 1.5f) * 0.85f, 0f, (0.5f - row) * 0.95f);
                if (row == 1) pos.x += 0.425f;
                PlaceUnitWithStatus(config, rows[i].unit, rows[i].type, rows[i].status, pos);
            }
            camera.orthographicSize = 1.35f;
            cameraGo.transform.position = new Vector3(0f, 6f, -5.1f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.15f, 0.1f));
            Render(camera, "BuffStatusVfxPreviewV11_Actual.png", 1280, 860);
            Debug.Log("[BUFFVFX-V11] 캡처 완료");
        }

        // [2026-12-13 v12] 문양 겹침 검증 — 실제 유닛 하나에 강화 3종을 붙여 가로 배열을 캡처한다.
        // 간격 계산은 UnitBuffVfxPresenter.RefreshSymbolLayout과 같은 식(0.44 × 루트 배율, 폭 상한 0.72).
        public static void CaptureOverlapBatch()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f),
                new Vector3(4f, 1f, 4f), new Color(0.72f, 0.74f, 0.70f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);

            UnitEffectConfig config = AssetDatabase.LoadAssetAtPath<UnitEffectConfig>(
                "Assets/_Project/Resources/Config/UnitEffectConfig.asset");
            config.Initialize();
            config.TryGetRecipientFit(UnitType.BearGuard, out RecipientFit fit);

            GameObject unitPrefab = Load("Assets/_Project/Prefabs/Units/Transcendence/Unit_BearGuard_Blue.prefab");
            Object.Instantiate(unitPrefab, Vector3.zero, Quaternion.identity);

            string[] statuses =
            {
                "vfx_flameblessing_status",      // 검(빨강)
                "vfx_eartharmor_status",         // 방패(주황)
                "vfx_rootsofregeneration_status" // 십자(초록)
            };
            float spacing = Mathf.Min(0.44f * fit.UniformScale, 0.72f / (statuses.Length - 1));
            for (int i = 0; i < statuses.Length; i++)
            {
                GameObject status = Object.Instantiate(
                    Load(PrefabFolder + "/" + statuses[i] + ".prefab"),
                    fit.SafeFootOffset, Quaternion.identity);
                status.transform.localScale = Vector3.one * fit.UniformScale;
                BuffSymbolVfx symbol = status.GetComponentInChildren<BuffSymbolVfx>(true);
                if (symbol != null)
                    symbol.SetLayoutOffsetX((i - (statuses.Length - 1) * 0.5f) * spacing, snap: true);
                Simulate(status, 2.5f);
            }

            camera.orthographicSize = 0.85f;
            cameraGo.transform.position = new Vector3(0f, 3.4f, -3.2f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.35f, 0f));
            Render(camera, "BuffOverlapV12_Preview.png", 1100, 860);
            Debug.Log("[BUFFVFX-V12] 겹침 캡처 완료 spacing=" + spacing);
        }

        private static void PlaceSymbol(string part, string colorName, Vector3 pos, float rotY)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                "Assets/_Project/Art/VFX/BuffSymbol/mesh_buffsymbol_" + part.ToLowerInvariant() + ".asset");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Materials/VFX/Mat_VFX_BuffSymbol" + colorName + ".mat");
            Material outlineMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Materials/VFX/Mat_VFX_BuffSymbol" + colorName + "Outline.mat");
            if (mesh == null || mat == null)
                throw new System.InvalidOperationException("문양 자산 없음: " + part);

            var group = new GameObject("Symbol_" + part);
            group.transform.position = pos;
            group.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            if (outlineMat != null)
            {
                var outline = new GameObject("Outline");
                outline.transform.SetParent(group.transform, false);
                outline.transform.localPosition = new Vector3(0f, 0f, -0.030f);
                outline.transform.localScale = new Vector3(1.07f, 1.07f, 1f);
                outline.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = outline.AddComponent<MeshRenderer>();
                r.sharedMaterial = outlineMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            var body = new GameObject("Body");
            body.transform.SetParent(group.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void PlaceUnitWithStatus(UnitEffectConfig config, string unitPath,
            UnitType type, string statusName, Vector3 pos)
        {
            GameObject unitPrefab = Load("Assets/_Project/Prefabs/Units/" + unitPath + ".prefab");
            Object.Instantiate(unitPrefab, pos, Quaternion.identity);

            config.TryGetRecipientFit(type, out RecipientFit fit);
            GameObject status = Object.Instantiate(
                Load(PrefabFolder + "/" + statusName + ".prefab"),
                pos + fit.SafeFootOffset, Quaternion.identity);
            status.transform.localScale = Vector3.one * fit.UniformScale;
            Simulate(status, 2.5f);
        }

        private static void Simulate(GameObject go, float time)
        {
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Simulate(time, false, true, true);
                ps.Pause(true);
            }
        }

        private static void ClearSceneObjects()
        {
            var roots = new System.Collections.Generic.List<GameObject>();
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go == null || go.transform.parent != null) continue;
                if (go.name == "PreviewLight" || go.name == "PreviewCamera" || go.name == "Plane") continue;
                roots.Add(go);
            }
            foreach (GameObject go in roots)
                if (go != null) Object.DestroyImmediate(go);
        }

        private static GameObject Load(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new System.InvalidOperationException("프리팹 없음: " + path);
            return prefab;
        }

        private static void Render(Camera camera, string fileName, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(UnityEngine.Application.dataPath, "..", fileName), image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(image);
        }

        private static GameObject CreatePrimitive(PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.position = position;
            go.transform.localScale = scale;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            go.GetComponent<Renderer>().material = material;
            return go;
        }
    }
}
