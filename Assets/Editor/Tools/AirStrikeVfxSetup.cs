// ============================================================================
// AirStrikeVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 공습(Human, V8) 직선 경고 + 폭격 1회분 VFX를 제작해 Skill_Human_AirStrike 칸에 연결한다.
// 2026-12-13 공습 VFX 제작 (SkillVFXDesign V8, VFXSFXList 공습 행, 코드 계약 15).
//
// 규격: 길이 6 · 폭 2 직선, 경고는 가운데 원점 · 앞 +Z, 길이 방향(Z)만 유효 길이에 맞춰 늘고 줆.
//       폭격 5회(0.4 · 0.6 · 0.8 · 1.0 · 1.2초) 구간(길이 1.2 · 폭 2)마다 원본 크기로 재생.
//       재생·동기화는 SkillActivationVfxPresenter.LineStrike.cs가 이미 담당(확정/수신 두 채널).
//
// 무엇을 하나:
//   · 경고 프리팹 vfx_airstrike_warning: 얇은 경계 테두리(바깥 = 판정 폭 2 · 길이 6) + 옅은 채움
//     (구간 경계선 4줄 + 진행 방향 갈매기 무늬) + 앞으로 흐르는 갈매기 입자. 수명 1.35초
//     (첫 폭격 0.4초 뒤에도 남아 남은 구간을 보여 주고, 마지막 폭격 1.2초 직후 사라진다).
//   · 폭격 프리팹 vfx_airstrike_strike: 기존 포격 vfx_flightfacility_bombardment 파생(원본 미수정).
//     떨어지는 포탄(Shell)과 조준 표시(Target_Marker)를 지우고, 착탄 층 시작 지연을 0.4초 당겨
//     재생 시작 직후 폭발하게 하며, 루트 배율 1.8로 구간 폭 2에 맞는 단일 폭발 크기로 키운다(원본은 포탄 7발 분산 폭발).
//   · 연결: Skill_Human_AirStrike의 _activationVfxPrefab(경고) · _strikeVfxPrefab(폭격) 칸.
//
// 다시 실행하면 같은 경로 프리팹을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 다시 실행한다.
// 방향 주의(2026-12-13 버그 수정): 수평 빌보드(HorizontalBillboard) 쿼드는 루트 Y 회전을 따르지 않아
//   경고가 지정 방향과 무관하게 항상 화면 6시→12시로 보였다. 그래서 경고 레이어는 Billboard + 정렬 Local +
//   레이어 X 90도 회전으로 눕혀 루트 회전·길이 스케일을 그대로 따르게 한다.
// 미리보기 캡처: 격리 씬(밝은 지면 + 길이 6·폭 2 판정 직사각형)에 경고 시작/폭격 중/직전,
// 폭격 순간, 경고+폭격 5회분 합성 시점을 PNG로 저장한다.
// ============================================================================

using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class AirStrikeVfxSetup
    {
        private const string TextureFolder = "Assets/_Project/Art/VFX/AirStrike";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";
        private const string WarningPrefabPath = PrefabFolder + "/vfx_airstrike_warning.prefab";
        private const string StrikePrefabPath = PrefabFolder + "/vfx_airstrike_strike.prefab";
        private const string BombardmentPrefabPath = "Assets/_Project/Prefabs/VFX/Buildings/vfx_flightfacility_bombardment.prefab";
        private const string SkillAssetPath = "Assets/_Project/Resources/Config/Skills/Skill_Human_AirStrike.asset";

        // 제작 기준 크기(월드 단위) — Skill_Human_AirStrike._lineLength · _lineWidth 현재값과 같다.
        private const float LineLength = 6f;
        private const float LineWidth = 2f;
        // 경고 수명(초) — 첫 폭격 0.4초 · 마지막 폭격 1.2초(착탄 지연 0.4 + 간격 0.2 × 4) 뒤 0.15초에 사라진다.
        private const float WarningLifetime = 1.35f;
        // 폭격 파생 루트 배율 — 포격 원본(반경 2, 지름 4)을 구간 폭 2 안에 넣는다.
        private const float StrikeScale = 1.8f;
        // 포격 원본의 착탄 시각(포탄 수명 0.4초) — 착탄 층 지연을 이만큼 당겨 재생 시작 직후 폭발시킨다.
        private const float BombardmentImpactTime = 0.4f;

        private static readonly Color WarnColor = new Color(0.95f, 0.22f, 0.08f, 1f);   // 경고 주황-빨강
        private static readonly Color FillColor = new Color(0.98f, 0.32f, 0.12f, 1f);

        [MenuItem("Hexiege/VFX/공습 경고+폭격 VFX 제작·연결")]
        public static void Run()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            Texture2D fill = MakeFillTexture();
            Texture2D bar = MakeBarTexture();
            Texture2D chevron = MakeChevronTexture();
            Texture2D barH = MakeBarTextureH();
            SaveTexture(fill, TextureFolder + "/tex_vfx_airstrike_fill.png");
            SaveTexture(bar, TextureFolder + "/tex_vfx_airstrike_bar.png");
            SaveTexture(chevron, TextureFolder + "/tex_vfx_airstrike_chevron.png");
            SaveTexture(barH, TextureFolder + "/tex_vfx_airstrike_bar_h.png");
            AssetDatabase.Refresh();

            fill = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_airstrike_fill.png");
            bar = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_airstrike_bar.png");
            chevron = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_airstrike_chevron.png");
            barH = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tex_vfx_airstrike_bar_h.png");

            Material fillMat = MakeMaterial("Mat_VFX_AirStrikeFill", "Mat_VFX_Ring", fill);
            Material barMat = MakeMaterial("Mat_VFX_AirStrikeBar", "Mat_VFX_Ring", bar);
            Material chevronMat = MakeMaterial("Mat_VFX_AirStrikeChevron", "Mat_VFX_Ring", chevron);
            Material barHMat = MakeMaterial("Mat_VFX_AirStrikeBarH", "Mat_VFX_Ring", barH);

            GameObject warning = BuildWarningPrefab(fillMat, barMat, barHMat, chevronMat);
            GameObject strike = BuildStrikePrefab();
            AssignToSkill(warning, strike);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AIRSTRIKE-VFX] 공습 경고+폭격 VFX 제작·연결 완료: warning=" + warning.name + ", strike=" + strike.name);
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.AirStrikeVfxSetup.RunBatch </summary>
        public static void RunBatch()
        {
            Run();
        }

        // ====================================================================
        // 텍스처 절차 생성
        // ====================================================================

        // 채움: 옅은 바탕 + 구간 경계선(길이 방향 5등분) + 진행 방향(+V) 갈매기 무늬. 가장자리는 투명하게 끊는다.
        private static Texture2D MakeFillTexture()
        {
            const int width = 256;
            const int height = 768;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;   // 폭 방향 0~1
                float v = (y + 0.5f) / height;  // 길이 방향 0~1 (앞 +Z 쪽이 v=1)
                float alpha = 0.22f;

                // 구간 경계선: v = 0.2 · 0.4 · 0.6 · 0.8에 얇은 선.
                for (int i = 1; i < 5; i++)
                {
                    float d = Mathf.Abs(v - i * 0.2f);
                    alpha += 0.50f * Mathf.Exp(-Mathf.Pow(d / 0.004f, 2f));
                }

                // 갈매기 무늬: 구간마다 하나, 앞쪽을 가리키는 ∧ 모양(가운데가 앞).
                float segV = (v * 5f) % 1f;              // 구간 안 위치 0~1
                float chevCenter = 0.62f - Mathf.Abs(u - 0.5f) * 0.55f;
                float chevDist = Mathf.Abs(segV - chevCenter);
                float chev = Mathf.Exp(-Mathf.Pow(chevDist / 0.045f, 2f)) * (1f - Smooth01(0.38f, 0.5f, Mathf.Abs(u - 0.5f)));
                alpha += 0.45f * chev;

                // 가장자리 페이드 — 경계 테두리 밖으로 번지지 않게 텍스처 끝에서 끊는다.
                float edge = Smooth01(0f, 0.03f, u) * (1f - Smooth01(0.97f, 1f, u))
                           * Smooth01(0f, 0.01f, v) * (1f - Smooth01(0.99f, 1f, v));
                pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha) * edge);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 테두리 막대: 가로 방향으로 부드럽게 사라지는 띠(길이 방향으로 늘여 쓴다).
        private static Texture2D MakeBarTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u) * 2f), 1.4f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 끝변 막대: 세로 방향으로 부드럽게 사라지는 띠(폭 방향으로 늘여 쓴다).
        private static Texture2D MakeBarTextureH()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = (y + 0.5f) / size - 0.5f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v) * 2f), 1.4f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 흐르는 갈매기 입자: 앞(+V)을 가리키는 ∧ 한 개.
        private static Texture2D MakeChevronTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float center = 0.72f - Mathf.Abs(u - 0.5f) * 0.9f;
                float d = Mathf.Abs(v - center);
                float alpha = Mathf.Exp(-Mathf.Pow(d / 0.07f, 2f)) * (1f - Smooth01(0.40f, 0.5f, Mathf.Abs(u - 0.5f)));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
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

        // ====================================================================
        // 경고 프리팹 — 가운데 원점, 앞 +Z로 길이 6 · 폭 2
        // ====================================================================

        private static GameObject BuildWarningPrefab(Material fillMat, Material barMat, Material barHMat, Material chevronMat)
        {
            var root = new GameObject("vfx_airstrike_warning");
            try
            {
                // 채움 판: 판정 직사각형과 같은 크기. Billboard+Local 정렬이라 쿼드 크기가 곧 월드 크기다
                // (수평 빌보드 시절의 √2 보정은 더 이상 필요 없다).
                AddLayer(root, "Warn_Fill", fillMat, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.duration = WarningLifetime;
                    main.loop = false;
                    main.startLifetime = WarningLifetime;
                    main.startSpeed = 0f;
                    SetSize3D(main, new Vector3(LineWidth, 1f, LineLength));
                    main.startColor = WithAlpha(FillColor, 1f);
                    main.maxParticles = 1;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                    SetAlphaOverLifetime(ps, FillColor, new[]
                    {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(0.85f, 0.06f),
                        new GradientAlphaKey(0.85f, 0.88f),
                        new GradientAlphaKey(0f, 1f)
                    });
                });

                // 경계 테두리 4변: 얇은 막대(두께 0.07), 바깥 가장자리 = 판정 경계.
                // 긴 변(길이 방향): x = ±(폭/2 - 두께/2). 막대 텍스처는 가로로 사라지므로 회전 없이 길이로 늘인다.
                AddBar(root, "Warn_BorderLeft", barMat, new Vector3(-(LineWidth * 0.5f - 0.05f), 0.01f, 0f),
                    new Vector3(0.10f, 1f, LineLength), 0f);
                AddBar(root, "Warn_BorderRight", barMat, new Vector3(LineWidth * 0.5f - 0.05f, 0.01f, 0f),
                    new Vector3(0.10f, 1f, LineLength), 0f);
                // 짧은 변(폭 방향): z = ±(길이/2 - 두께/2). 막대를 90도 돌려 폭 방향으로 눕힌다.
                AddBar(root, "Warn_BorderStart", barHMat, new Vector3(0f, 0.01f, -(LineLength * 0.5f - 0.05f)),
                    new Vector3(LineWidth, 1f, 0.10f), 0f);
                AddBar(root, "Warn_BorderEnd", barHMat, new Vector3(0f, 0.01f, LineLength * 0.5f - 0.05f),
                    new Vector3(LineWidth, 1f, 0.10f), 0f);

                // 앞으로 흐르는 갈매기: 시작 쪽에서 생겨 +Z로 흘러가며 사라진다(폭격 진행 방향 표시).
                AddLayer(root, "Warn_Chevrons", chevronMat, ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.duration = WarningLifetime;
                    main.loop = false;
                    main.startLifetime = 0.55f;
                    main.startSpeed = 0f;
                    SetSize3D(main, new Vector3(0.9f, 1f, 0.55f));
                    main.startColor = WithAlpha(WarnColor, 1f);
                    main.maxParticles = 24;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.rateOverTime = 7f;
                    ParticleSystem.ShapeModule shape = ps.shape;
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    // 레이어 로컬 축: +Y = 루트 앞(+Z), -Z = 위. 스폰 박스는 앞뒤로 길게, 살짝 위에 둔다.
                    shape.scale = new Vector3(0.5f, 4.6f, 0.01f);
                    shape.position = new Vector3(0f, -0.5f, -0.02f);
                    ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.space = ParticleSystemSimulationSpace.Local;
                    velocity.y = new ParticleSystem.MinMaxCurve(2.6f); // 로컬 +Y = 루트 앞(+Z)
                    SetAlphaOverLifetime(ps, WarnColor, new[]
                    {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(0.75f, 0.25f),
                        new GradientAlphaKey(0.75f, 0.7f),
                        new GradientAlphaKey(0f, 1f)
                    });
                });

                return SavePrefab(root, WarningPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AddBar(GameObject root, string name, Material material, Vector3 position, Vector3 size3D, float rotationY)
        {
            AddLayer(root, name, material, ps =>
            {
                ps.transform.localPosition = position;
                ParticleSystem.MainModule main = ps.main;
                main.duration = WarningLifetime;
                main.loop = false;
                main.startLifetime = WarningLifetime;
                main.startSpeed = 0f;
                SetSize3D(main, size3D);
                main.startRotationY = rotationY * Mathf.Deg2Rad;
                main.startColor = WithAlpha(WarnColor, 1f);
                main.maxParticles = 1;
                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
                // 처음부터 읽히고, 폭격이 진행될수록 진해졌다가 마지막에 사라진다.
                SetAlphaOverLifetime(ps, WarnColor, new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.05f),
                    new GradientAlphaKey(0.95f, 0.55f),
                    new GradientAlphaKey(1f, 0.9f),
                    new GradientAlphaKey(0f, 1f)
                });
            });
        }

        // ====================================================================
        // 폭격 프리팹 — 포격 파생(원본 미수정)
        // ====================================================================

        private static GameObject BuildStrikePrefab()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(BombardmentPrefabPath);
            if (source == null) throw new InvalidOperationException("원본 프리팹이 없습니다: " + BombardmentPrefabPath);

            GameObject root = UnityEngine.Object.Instantiate(source);
            try
            {
                root.name = "vfx_airstrike_strike";
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one * StrikeScale;

                // 조준 표시는 통째로 빼고, 떨어지는 포탄(Shell)은 착탄 층들의 부모라 노드는 남긴 채
                // 자기 파티클만 끈다 — 폭격은 재생 시작 직후 폭발만 보여 준다(피해 시각과 맞춤).
                Transform marker = root.transform.Find("Target_Marker");
                if (marker != null) UnityEngine.Object.DestroyImmediate(marker.gameObject);
                else Debug.LogWarning("[AIRSTRIKE-VFX] 제거할 레이어를 찾지 못했습니다: Target_Marker");
                Transform shell = root.transform.Find("Shell");
                if (shell != null)
                {
                    ParticleSystem shellPs = shell.GetComponent<ParticleSystem>();
                    if (shellPs != null) UnityEngine.Object.DestroyImmediate(shellPs);
                    ParticleSystemRenderer shellRenderer = shell.GetComponent<ParticleSystemRenderer>();
                    if (shellRenderer != null) UnityEngine.Object.DestroyImmediate(shellRenderer);
                }
                else Debug.LogWarning("[AIRSTRIKE-VFX] Shell 레이어를 찾지 못했습니다.");

                // 착탄 층 시작 지연을 착탄 시각만큼 당긴다. 루트 파티클이 있으면 같은 규칙 적용.
                foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    float delay = main.startDelay.constant;
                    Debug.Log("[AIRSTRIKE-VFX] strike layer=" + ps.name + " delay=" + delay
                              + " duration=" + main.duration + " lifetime=" + main.startLifetime.constant
                              + " size=" + main.startSize.constant + " loop=" + main.loop);
                    main.startDelay = Mathf.Max(0f, delay - BombardmentImpactTime);
                    main.loop = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.stopAction = ParticleSystemStopAction.None;
                    ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
                    if (renderer != null) renderer.maxParticleSize = 1f;
                }
                if (root.GetComponentInChildren<AudioSource>(true) != null)
                    Debug.LogWarning("[AIRSTRIKE-VFX] 폭격 프리팹에 AudioSource가 있습니다.");

                return SavePrefab(root, StrikePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Skill_Human_AirStrike의 경고(발동 VFX) · 폭격 칸에 연결한다.
        private static void AssignToSkill(GameObject warning, GameObject strike)
        {
            UnityEngine.Object skill = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(SkillAssetPath);
            if (skill == null) throw new InvalidOperationException("스킬 자산이 없습니다: " + SkillAssetPath);

            var so = new SerializedObject(skill);
            so.FindProperty("_activationVfxPrefab").objectReferenceValue = warning;
            so.FindProperty("_strikeVfxPrefab").objectReferenceValue = strike;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skill);
        }

        // ====================================================================
        // 공통 도우미
        // ====================================================================

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null) throw new InvalidOperationException("프리팹 저장 실패: " + path);
            return prefab;
        }

        private static void AddLayer(GameObject root, string name, Material material, Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            // 레이어를 X 90도 눕혀 쿼드 면(로컬 XY)이 지면(XZ)과 평행하게 한다.
            // 로컬 +Y가 루트 앞(+Z), 로컬 -Z가 위를 본다.
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            configure(ps);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            // 수평 빌보드는 루트 Y 회전을 따르지 않아 방향이 고정되는 버그가 있었다(2026-12-13).
            // Billboard + 정렬 Local이면 쿼드가 레이어 로컬 면에 붙어 루트 회전·스케일을 그대로 따른다.
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            // 정렬 Local(2): 열거형 이름이 Unity 버전에 따라 달라 직렬화 필드로 직접 넣는다(View 0 · World 1 · Local 2).
            var rendererSo = new SerializedObject(renderer);
            rendererSo.FindProperty("m_RenderAlignment").intValue = 2;
            rendererSo.ApplyModifiedPropertiesWithoutUndo();
            renderer.material = material;
            renderer.maxParticleSize = 1f; // 길이 6 판이 화면 비율 상한에 잘리지 않게
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }


        // 파티클 3D 크기: startSize3D는 켜고 끄는 값이라 축별 곡선(startSizeX/Y/Z)으로 넣는다.
        private static void SetSize3D(ParticleSystem.MainModule main, Vector3 size)
        {
            main.startSize3D = true;
            main.startSizeX = size.x;
            main.startSizeY = size.z; // 쿼드 면 안 축은 X(폭)와 Y(길이)다. 레이어 로컬 +Y = 루트 앞(+Z)
            main.startSizeZ = 1f;
        }

        private static void SetAlphaOverLifetime(ParticleSystem ps, Color color, GradientAlphaKey[] alphaKeys)
        {
            ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                alphaKeys);
            module.color = new ParticleSystem.MinMaxGradient(gradient);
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

        [MenuItem("Hexiege/VFX/공습 VFX 미리보기 캡처")]
        public static void CapturePreview()
        {
            GameObject warning = AssetDatabase.LoadAssetAtPath<GameObject>(WarningPrefabPath);
            GameObject strike = AssetDatabase.LoadAssetAtPath<GameObject>(StrikePrefabPath);
            if (warning == null || strike == null)
            {
                Debug.LogError("[AIRSTRIKE-VFX] 프리팹이 없습니다. 먼저 제작 메뉴를 실행하세요.");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 + 판정 직사각형(길이 6 · 폭 2, 어두운 테두리 포함) — 경계 일치·번짐 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(3f, 1f, 3f),
                new Color(0.72f, 0.74f, 0.70f));
            GameObject refDark = CreatePrimitive(PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f),
                new Vector3(LineWidth + 0.14f, 0.03f, LineLength + 0.14f), new Color(0.20f, 0.22f, 0.24f));
            GameObject refLight = CreatePrimitive(PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f),
                new Vector3(LineWidth, 0.03f, LineLength), new Color(0.78f, 0.76f, 0.72f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0f, 0.3f));

            Capture(camera, new[] { (warning, 0.2f, Vector3.zero, 0f, 1f) }, "AirStrikeVfxPreview_WarningEarly.png");
            Capture(camera, new[] { (warning, 0.8f, Vector3.zero, 0f, 1f) }, "AirStrikeVfxPreview_WarningMid.png");
            Capture(camera, new[] { (warning, 1.25f, Vector3.zero, 0f, 1f) }, "AirStrikeVfxPreview_WarningLate.png");
            Capture(camera, new[] { (strike, 0.06f, Vector3.zero, 0f, 1f) }, "AirStrikeVfxPreview_StrikeEarly.png");
            Capture(camera, new[] { (strike, 0.25f, Vector3.zero, 0f, 1f) }, "AirStrikeVfxPreview_StrikeMid.png");

            // 합성: 경고 0.85초 시점에 3번째 폭격(0.8초)이 터지는 모습 — 구간 중심 z = -3 + 1.2×2 + 0.6 = -0.6.
            Capture(camera, new[]
            {
                (warning, 0.85f, Vector3.zero, 0f, 1f),
                (strike, 0.08f, new Vector3(0f, 0f, -0.6f), 0f, 1f)
            }, "AirStrikeVfxPreview_Combined.png");

            // 방향 검증(2026-12-13 버그 수정): 판정 직사각형과 경고를 같은 각도로 돌려 경계가 겹치는지 본다.
            // 동쪽(요 90도, 길이 축이 화면 가로) · 대각선(요 -45도) · 길이 축소(요 90도 + 길이 배율 0.6, 기준 판도 함께 줄임).
            SetReferencePose(refDark, refLight, 90f, 1f);
            Capture(camera, new[] { (warning, 0.8f, Vector3.zero, 90f, 1f) }, "AirStrikeVfxPreview_WarningEast.png");
            SetReferencePose(refDark, refLight, -45f, 1f);
            Capture(camera, new[] { (warning, 0.8f, Vector3.zero, -45f, 1f) }, "AirStrikeVfxPreview_WarningDiagonal.png");
            SetReferencePose(refDark, refLight, 90f, 0.6f);
            Capture(camera, new[] { (warning, 0.8f, Vector3.zero, 90f, 0.6f) }, "AirStrikeVfxPreview_WarningEastShort.png");
            SetReferencePose(refDark, refLight, 0f, 1f);
            Debug.Log("[AIRSTRIKE-VFX] 미리보기 캡처 완료 (프로젝트 루트 AirStrikeVfxPreview_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.AirStrikeVfxSetup.CaptureBatch </summary>
        public static void CaptureBatch()
        {
            CapturePreview();
        }

        private static void Capture(Camera camera, (GameObject prefab, float time, Vector3 position, float yawDegrees, float zScale)[] items, string fileName)
        {
            var instances = new GameObject[items.Length];
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    instances[i] = UnityEngine.Object.Instantiate(items[i].prefab);
                    instances[i].transform.position = items[i].position;
                    instances[i].transform.rotation = Quaternion.Euler(0f, items[i].yawDegrees, 0f);
                    instances[i].transform.localScale = Vector3.Scale(
                        instances[i].transform.localScale, new Vector3(1f, 1f, items[i].zScale));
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

        // 판정 직사각형 기준 판을 경고와 같은 요 회전·길이 배율로 돌린다(방향 검증 캡처용).
        private static void SetReferencePose(GameObject refDark, GameObject refLight, float yawDegrees, float zScale)
        {
            refDark.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            refDark.transform.localScale = new Vector3(LineWidth + 0.14f, 0.03f, (LineLength + 0.14f) * zScale);
            refLight.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            refLight.transform.localScale = new Vector3(LineWidth, 0.03f, LineLength * zScale);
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
