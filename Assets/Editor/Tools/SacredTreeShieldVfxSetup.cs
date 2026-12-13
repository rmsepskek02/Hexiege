// ============================================================================
// SacredTreeShieldVfxSetup.cs  (에디터 전용 제작 메뉴 — Assets/Editor/Tools/)
// 지원 스킬 VFX D그룹: 신목의 각성 쉴드 V14(유닛 · 건물)를 코드로 제작하고
// Skill_Trans_SacredTreeAwakening 자산의 유닛/건물 상태 VFX 칸에 연결한다.
// 2026-12-13 기획 승인(사용자): 유닛·건물을 감싸는 반투명 청록 돔(잎 무늬 살짝).
//
// 무엇을 만드나:
//   · 텍스처 3장(절차 생성): Assets/_Project/Art/VFX/SacredTreeShield/
//       tex_vfx_shield_dome.png (돔 표면 — 아래 진하고 위 옅은 그라데이션 + 잎 무늬)
//       tex_vfx_shield_ring.png (발밑 경계 링 — 가장 진한 선 바깥 = 반폭 96%)
//       tex_vfx_shield_leaf.png (상승 잎 입자)
//   · 돔 메시: Assets/_Project/Art/VFX/Meshes/mesh_vfx_shield_dome.asset
//       반경 1 · 높이 1 반구(지수 프로파일로 옆면을 부풀림). 입자 크기로 스케일한다.
//   · 머티리얼 3개: Assets/_Project/Materials/VFX/Mat_VFX_ShieldDome · _ShieldRing ·
//       _ShieldLeaf (알파 블렌드 — Mat_VFX_PuffCloud 복제, ZWrite OFF · 뒷면 컬링)
//   · 프리팹 2개: Assets/_Project/Prefabs/VFX/Skills/
//       vfx_sacredtreeawakening_status.prefab          (유닛 — 돔 반경 0.45 · 높이 1.1)
//       vfx_sacredtreeawakening_building_status.prefab (건물 — 돔 반경 0.98 · 높이 1.6)
//   · 연결: Skill_Trans_SacredTreeAwakening._statusVfxPrefab /
//           _buildingStatusVfxPrefab. 배율(1)·보정(0)은 건드리지 않는다.
//
// 돔 방식 선택 — 메시 렌더러가 아니라 "메시 파티클"(ParticleSystem RenderMode.Mesh):
//   상태 계약(VFXSFXGuide 계약 1·12·14)은 프리팹에 파티클 1개 이상 + 전부 Looping ON ·
//   Stop Action None · Local · Burst 없음 · Hierarchy를 요구하고, 게임이 재생 전에 검사해
//   어기면 재생하지 않는다. 메시 렌더러만 두면 파티클 0개로 검사를 통과하지 못하고,
//   더미 파티클을 곁들이면 만료 꼬리(새 입자만 멈춤) 동안 돔만 남는 어긋남이 생긴다.
//   메시 파티클이면 돔 자체가 입자라 쉴드 깨짐 즉시 지움(StopEmittingAndClear)과
//   만료 꼬리(수명만큼 사그라짐)가 코드 기존 동작 그대로 적용되고 풀 반환도 같다.
//   · 연속성: 수명 2초 · 초당 1개 방출로 항상 돔 2장이 겹치고, 알파를 삼각 곡선
//     (0→정점→0)으로 두면 두 장 합이 일정하게 유지돼 깜빡임 없이 이어진다.
//     꼬리 길이는 수명 2초가 상한이지만 알파가 이미 절반 이하로 줄어든 상태로 사그라진다.
//   · 가림 방지: 뒷면 컬링이라 가까운 면 한 겹만 그려지고(먼 쪽 면은 컬링),
//     ZWrite OFF · 낮은 알파(표면 텍스처 그라데이션 × 입자 알파)로 유닛이 비쳐 보인다.
//     경계는 발밑 링 + 돔 하단 진한 띠로 읽히게 하고, 잎 입자 소량이 안에서 상승한다.
//   · 잎 무늬는 시작 Y 회전이 무작위라 개체마다 다르게 보이고, 잎 입자가 안에서 공전한다.
//     (Rotation over Lifetime은 캡처에서 돔이 기울어 굴러 제거했다 — 2026-12-13)
//
// 규격 (SkillVFXDesign 2-1·2-3 · VFXSFXGuide 계약 1·12·14):
//   · 모든 파티클 Looping ON · Stop Action None · Simulation Local · Burst 없음(Rate만) ·
//     Scaling Hierarchy · Prewarm · 커스텀 스크립트·AudioSource 없음.
//   · 루트 피벗 = 발밑(건물은 건물 위치). 유닛 돔은 상태 규격(반경 0.25·높이 1.0)보다
//     크지만 쉴드는 몸을 감싸는 기획이라 반경 0.45·높이 1.1로 둔다(유닛 크기 표 배율 적용).
//   · 건물 돔 반경 0.98은 타일 반경 1 안에 들고, 건물 종류 무관 같은 크기(계약 14).
//   · 바닥 링은 공습 방식(Billboard + 정렬 Local + 레이어 X 90도)으로 눕힌다.
//
// 다시 실행하면 같은 경로 에셋을 덮어써서 갱신한다(멱등). 수치를 바꾸려면 이 파일 상수를 고치고 재실행.
// 미리보기 캡처(CapturePreview): 격리 씬(밝은 지면 + 유닛/건물 자리표시)에 유닛·건물
// 개별 + 합성 PNG를 프로젝트 루트에 저장한다.
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class SacredTreeShieldVfxSetup
    {
        private const string TextureFolder = "Assets/_Project/Art/VFX/SacredTreeShield";
        private const string MeshFolder = "Assets/_Project/Art/VFX/Meshes";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";
        private const string PrefabFolder = "Assets/_Project/Prefabs/VFX/Skills";
        private const string SkillPath =
            "Assets/_Project/Resources/Config/Skills/Skill_Trans_SacredTreeAwakening.asset";

        private const string UnitPrefabName = "vfx_sacredtreeawakening_status";
        private const string BuildingPrefabName = "vfx_sacredtreeawakening_building_status";

        // 돔 크기(월드) — 유닛 몸통 지름 0.36·키 약 0.95를 감싸고, 건물은 타일 반경 1 안에 든다.
        private const float UnitDomeRadius = 0.68f;
        private const float UnitDomeHeight = 1.35f;
        private const float BuildingDomeRadius = 0.46f;
        private const float BuildingDomeHeight = 0.88f;

        // 링 텍스처에서 가장 진한 선 바깥 가장자리의 반폭 비율(아래 MakeRingTexture와 한 쌍).
        private const float RingOuterRatio = 0.96f;

        private static readonly Color DomeColor = new Color(0.10f, 0.75f, 0.72f, 1f);   // 청록
        private static readonly Color RingColor = new Color(0.05f, 0.60f, 0.58f, 1f);   // 짙은 청록
        private static readonly Color LeafColor = new Color(0.30f, 0.88f, 0.62f, 1f);   // 청록빛 잎

        // 돔 한 장 정점 알파(두 장 삼각 곡선 합 = 이 값 × 텍스처 알파로 일정하게 유지).
        private const float DomePeakAlpha = 0.55f;
        private const float RingPeakAlpha = 0.95f;

        [MenuItem("Hexiege/VFX/신목의 각성 쉴드 VFX D그룹 제작·연결 (유닛 · 건물)")]
        public static void Run()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MeshFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            SaveTexture(MakeDomeTexture(), TextureFolder + "/tex_vfx_shield_dome.png");
            SaveTexture(MakeRingTexture(), TextureFolder + "/tex_vfx_shield_ring.png");
            SaveTexture(MakeLeafTexture(), TextureFolder + "/tex_vfx_shield_leaf.png");
            AssetDatabase.Refresh();

            // 돔 텍스처는 U 방향으로 이어져야 하므로 Wrap Repeat를 명시한다.
            var domeImporter = AssetImporter.GetAtPath(TextureFolder + "/tex_vfx_shield_dome.png")
                as TextureImporter;
            if (domeImporter != null && domeImporter.wrapMode != TextureWrapMode.Repeat)
            {
                domeImporter.wrapMode = TextureWrapMode.Repeat;
                domeImporter.SaveAndReimport();
            }

            Texture2D domeTex = LoadTexture("tex_vfx_shield_dome.png");
            Texture2D ringTex = LoadTexture("tex_vfx_shield_ring.png");
            Texture2D leafTex = LoadTexture("tex_vfx_shield_leaf.png");

            // 밝은 타일 위에서 읽히도록 전부 알파 블렌드(PuffCloud 복제). 돔은 뒷면 컬링 유지.
            Material domeMat = MakeMaterial("Mat_VFX_ShieldDome", domeTex);
            Material ringMat = MakeMaterial("Mat_VFX_ShieldRing", ringTex);
            Material leafMat = MakeMaterial("Mat_VFX_ShieldLeaf", leafTex);

            Mesh domeMesh = MakeDomeMesh();

            GameObject unitPrefab = BuildShieldPrefab(UnitPrefabName,
                UnitDomeRadius, UnitDomeHeight, domeMesh, domeMat, ringMat, leafMat, false);
            GameObject buildingPrefab = BuildShieldPrefab(BuildingPrefabName,
                BuildingDomeRadius, BuildingDomeHeight, domeMesh, domeMat, ringMat, leafMat, true);

            ValidateLoopContract(unitPrefab);
            ValidateLoopContract(buildingPrefab);

            AssignToSkill(SkillPath, "_statusVfxPrefab", unitPrefab);
            AssignToSkill(SkillPath, "_buildingStatusVfxPrefab", buildingPrefab);
            Debug.Log("[SHIELD-VFX] 제작·연결: " + UnitPrefabName
                      + " -> Skill_Trans_SacredTreeAwakening._statusVfxPrefab");
            Debug.Log("[SHIELD-VFX] 제작·연결: " + BuildingPrefabName
                      + " -> Skill_Trans_SacredTreeAwakening._buildingStatusVfxPrefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SHIELD-VFX] D그룹 제작·연결 완료 (유닛 · 건물 쉴드 돔)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.SacredTreeShieldVfxSetup.RunBatch </summary>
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
        // 텍스처 절차 생성
        // ====================================================================

        // 돔 표면: U=둘레(이어짐), V=0 하단 ~ 1 꼭대기.
        // 아래로 갈수록 진한 그라데이션 + 하단 띠 + 잎 무늬(결정적 배치) + 옅은 세로 결.
        private static Texture2D MakeDomeTexture()
        {
            const int width = 512;
            const int height = 256;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            // 잎 배치 — (중심 u, 중심 v, 각도, 길이). 길이는 (2u, v) 공간 기준.
            var random = new System.Random(20261213);
            var leaves = new List<(float u, float v, float angle, float length)>();
            for (int i = 0; i < 110; i++)
            {
                float v = 0.06f + 0.86f * (float)random.NextDouble();
                leaves.Add(((float)random.NextDouble(), v,
                    (float)(random.NextDouble() * Math.PI * 2.0),
                    0.10f + 0.07f * (float)random.NextDouble()));
            }

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width;
                float v = (y + 0.5f) / height;

                // 기본 그라데이션: 하단 0.52 → 꼭대기 0.10. 꼭대기 극점 뭉침 방지 페이드.
                float alpha = Mathf.Lerp(0.38f, 0.15f, Smooth01(0f, 1f, v));
                alpha += 0.30f * Mathf.Exp(-v * 16f);                    // 하단 경계 띠
                alpha += 0.03f * (0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 24f)); // 세로 결
                alpha *= 1f - Smooth01(0.93f, 1f, v) * 0.7f;

                // 잎 무늬 — U 이어짐을 위해 중심과의 U 거리를 감싼다.
                float px = u * 2f;
                float py = v;
                foreach (var leaf in leaves)
                {
                    float dx = px - leaf.u * 2f;
                    dx -= Mathf.Round(dx / 2f) * 2f;
                    float dy = py - leaf.v;
                    float cos = Mathf.Cos(leaf.angle);
                    float sin = Mathf.Sin(leaf.angle);
                    float along = dx * cos + dy * sin;      // 잎 길이 방향
                    float across = -dx * sin + dy * cos;    // 잎 폭 방향
                    float t = along / (leaf.length * 0.5f);
                    if (t < -1f || t > 1f) continue;
                    float halfWidth = leaf.length * 0.20f
                        * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * (1f - 0.30f * t);
                    if (halfWidth <= 0f) continue;
                    float edge = 1f - Smooth01(0.65f, 1f, Mathf.Abs(across) / halfWidth);
                    float vein = 1f - Smooth01(0f, 0.006f, Mathf.Abs(across));
                    alpha += edge * 0.38f + vein * edge * 0.20f;
                }

                pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 얇은 경계 링: 가장 진한 선 바깥 가장자리 = 반폭 RingOuterRatio(0.96), 안쪽 옅은 채움.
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
                float fill = 0.05f * (1f - Smooth01(0.70f, 0.95f, r));
                float band = Smooth01(0.895f, 0.94f, r) * (1f - Smooth01(RingOuterRatio, 0.995f, r));
                float alpha = Mathf.Clamp01(fill + band * 0.95f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 상승 잎 입자 한 장 — 대각선 잎 모양 + 중심 맥.
        private static Texture2D MakeLeafTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float angle = Mathf.PI * 0.25f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                float along = u * cos + v * sin;
                float across = -u * sin + v * cos;
                float t = along / 0.42f;
                float alpha = 0f;
                if (t >= -1f && t <= 1f)
                {
                    float halfWidth = 0.16f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t))
                        * (1f - 0.35f * t);
                    if (halfWidth > 0f)
                    {
                        alpha = 1f - Smooth01(0.70f, 1f, Mathf.Abs(across) / halfWidth);
                        float vein = 1f - Smooth01(0f, 0.012f, Mathf.Abs(across));
                        alpha = Mathf.Clamp01(alpha * 0.85f + vein * 0.35f);
                    }
                }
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
        // 돔 메시 — 반경 1 · 높이 1 반구(지수 프로파일로 옆면을 부풀린 캡슐형 돔)
        // ====================================================================

        private static Mesh MakeDomeMesh()
        {
            const int segments = 48;
            const int rings = 18;
            const float maxPhi = Mathf.PI * 0.5f;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float phi = maxPhi * ring / rings; // 0 꼭대기 ~ 적도 아래
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);
                for (int seg = 0; seg <= segments; seg++)
                {
                    float theta = Mathf.PI * 2f * seg / segments;
                    // 지수 프로파일: 높이/반경 비가 커도 꼭대기가 뾰족해지지 않게 옆면을 부풀린다.
                    float radius = Mathf.Pow(sinPhi, 0.55f);
                    var dir = new Vector3(radius * Mathf.Cos(theta), cosPhi,
                        radius * Mathf.Sin(theta));
                    vertices.Add(dir); // 반경 1 · 높이 1 (적도 y=0, 꼭대기 y=1)
                    normals.Add(dir);
                    float v = 1f - Mathf.Clamp01(phi / (Mathf.PI * 0.5f));
                    uvs.Add(new Vector2((float)seg / segments, v));
                }
            }

            var triangles = new List<int>();
            int stride = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            for (int seg = 0; seg < segments; seg++)
            {
                int a = ring * stride + seg;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;
                // 바깥쪽 법선 방향(뒷면 컬링에서 가까운 면만 보이게).
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(d); triangles.Add(c);
            }

            string path = MeshFolder + "/mesh_vfx_shield_dome.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "mesh_vfx_shield_dome" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ====================================================================
        // 머티리얼 · 스킬 자산 연결
        // ====================================================================

        private static Material MakeMaterial(string name, Texture2D texture)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder + "/Mat_VFX_PuffCloud.mat");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = source != null
                    ? new Material(source)
                    : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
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
            // 돔 가림 방지: 깊이 쓰지 않음 + 뒷면 컬링(가까운 면 한 겹만).
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 2f);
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
        // 프리팹 제작 — 돔(메시 파티클) + 발밑 링 + 상승 잎 입자
        // ====================================================================

        private static GameObject BuildShieldPrefab(string prefabName, float domeRadius,
            float domeHeight, Mesh domeMesh, Material domeMat, Material ringMat,
            Material leafMat, bool building)
        {
            var root = new GameObject(prefabName);
            try
            {
                // 발밑 경계 링 — 돔 최대 반경과 같은 자리에서 경계를 읽히게 한다.
                AddGroundLayer(root, "BaseRing", ringMat, 0.012f, 3, ps =>
                {
                    SetLoop(ps, 2f, 2f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = domeRadius * 2f / RingOuterRatio;
                    main.startColor = WithAlpha(RingColor, RingPeakAlpha);
                    main.maxParticles = 3;
                    SetRate(ps, 1f);
                    SetCrossfadeAlpha(ps);
                    SetSizeCurve(ps, new[]
                    {
                        new Keyframe(0f, 0.995f), new Keyframe(0.5f, 1.005f), new Keyframe(1f, 0.995f)
                    });
                });

                // 상승 잎 입자 — 돔 안에서 소량만. 돔보다 먼저 그려 돔 색이 위에 얹힌다.
                float leafScale = building ? 1.9f : 1f;
                AddBillboardLayer(root, "LeafMotes", leafMat, 0.08f * leafScale, 5, ps =>
                {
                    SetLoop(ps, 2f,
                        new ParticleSystem.MinMaxCurve(1.6f, 2.2f));
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(
                        0.07f * leafScale, 0.11f * leafScale);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = Color.white;
                    main.maxParticles = building ? 12 : 8;
                    SetRate(ps, building ? 3.2f : 2.2f);
                    SetDiscShape(ps, domeRadius * 0.72f, 0.35f, false);
                    ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
                    velocity.enabled = true;
                    velocity.space = ParticleSystemSimulationSpace.Local;
                    velocity.y = new ParticleSystem.MinMaxCurve(
                        (building ? 0.42f : 0.34f));
                    velocity.orbitalY = new ParticleSystem.MinMaxCurve(0.55f);
                    SetColorCurve(ps, LeafColor, DomeColor, new[]
                    {
                        new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f),
                        new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f)
                    });
                    ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
                    rotation.enabled = true;
                    rotation.z = new ParticleSystem.MinMaxCurve(0.6f);
                });

                // 돔 본체 — 메시 파티클 2장 교차 페이드로 상시 유지(머리말 근거 참조).
                AddDomeLayer(root, "Dome", domeMat, domeMesh, 6, ps =>
                {
                    SetLoop(ps, 2f, 2f);
                    ParticleSystem.MainModule main = ps.main;
                    main.startSize3D = true;
                    main.startSizeX = domeRadius;
                    main.startSizeY = domeHeight;
                    main.startSizeZ = domeRadius;
                    main.startRotation3D = true;
                    main.startRotationX = 0f;
                    main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startRotationZ = 0f;
                    main.startColor = WithAlpha(DomeColor, DomePeakAlpha);
                    main.maxParticles = 3;
                    SetRate(ps, 1f);
                    SetCrossfadeAlpha(ps);
                    // 주의: Rotation over Lifetime을 켜면 캡처에서 돔이 기울어 굴렀다
                    // (2026-12-13 확인). 잎 무늬 회전은 넣지 않고, 시작 Y 회전 무작위 +
                    // 잎 입자 공전으로만 변화를 준다.
                });

                return SavePrefab(root, PrefabFolder + "/" + prefabName + ".prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 두 장 교차 페이드 알파 — 삼각 곡선이라 겹친 두 장의 합이 일정하다.
        private static void SetCrossfadeAlpha(ParticleSystem ps)
        {
            ParticleSystem.ColorOverLifetimeModule module = ps.colorOverLifetime;
            module.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });
            module.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        // ====================================================================
        // 레이어 공통 도우미 (A·B·C그룹과 같은 방식)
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

        // 돔 메시 레이어 — 메시 파티클 + 정렬 Local(루트 회전을 따라 돔이 선다).
        private static void AddDomeLayer(GameObject root, string name, Material material,
            Mesh mesh, int sortingOrder, Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;
            ParticleSystem ps = CreateParticleSystem(go);
            configure(ps);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            var rendererSo = new SerializedObject(renderer);
            rendererSo.FindProperty("m_RenderAlignment").intValue = 2; // Local
            rendererSo.ApplyModifiedPropertiesWithoutUndo();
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
                throw new InvalidOperationException("[SHIELD-VFX] AudioSource 금지 위반: " + prefab.name);
            ParticleSystem[] systems = prefab.GetComponentsInChildren<ParticleSystem>(true);
            if (systems.Length == 0)
                throw new InvalidOperationException("[SHIELD-VFX] 파티클 0개 계약 위반: " + prefab.name);
            foreach (ParticleSystem ps in systems)
            {
                ParticleSystem.MainModule main = ps.main;
                if (!main.loop || main.stopAction != ParticleSystemStopAction.None
                    || main.simulationSpace != ParticleSystemSimulationSpace.Local
                    || main.scalingMode != ParticleSystemScalingMode.Hierarchy
                    || ps.emission.burstCount != 0)
                {
                    throw new InvalidOperationException(
                        "[SHIELD-VFX] 상태 계약 위반: " + prefab.name + "/" + ps.name);
                }
            }
            Debug.Log("[SHIELD-VFX] 상태 계약 확인: " + prefab.name
                      + " (파티클 " + systems.Length + "개)");
        }

        // ====================================================================
        // 미리보기 캡처 — 격리 씬에서 파티클을 시뮬레이션해 PNG로 저장한다.
        // ====================================================================

        // 캡처 시점(초) — Prewarm 뒤 돔 교차 페이드와 잎 입자가 고루 찬 상태.
        private const float CaptureTime = 2.5f;

        [MenuItem("Hexiege/VFX/신목의 각성 쉴드 VFX D그룹 미리보기 캡처")]
        public static void CapturePreview()
        {
            GameObject unitPrefab = LoadPrefab(PrefabFolder + "/" + UnitPrefabName + ".prefab");
            GameObject buildingPrefab = LoadPrefab(PrefabFolder + "/" + BuildingPrefabName + ".prefab");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("PreviewLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 밝은 지면 — 밝은 헥스 타일에서 돔이 읽히는지, 유닛이 가려지지 않는지 판단용.
            CreatePrimitive(PrimitiveType.Plane, new Vector3(0f, -0.06f, 0f), new Vector3(4f, 1f, 4f),
                new Color(0.72f, 0.74f, 0.70f));

            var cameraGo = new GameObject("PreviewCamera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.55f, 0.63f, 0.68f);

            // 유닛 개별 캡처: 유닛 자리표시(몸통 지름 0.36·키 약 0.95) 위에 돔.
            GameObject[] unitStage = CreateUnitStage(Vector3.zero);
            camera.orthographicSize = 0.95f;
            cameraGo.transform.position = new Vector3(0f, 6f, -5.1f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.25f, 0.15f));
            Capture(camera, new[] { (unitPrefab, Vector3.zero) },
                "ShieldVfxPreview_Unit.png", 720, 720);
            foreach (GameObject go in unitStage) UnityEngine.Object.DestroyImmediate(go);

            // 건물 개별 캡처: 반경 1 타일 원판 + 건물 자리표시 위에 돔.
            GameObject[] buildingStage = CreateBuildingStage(Vector3.zero);
            camera.orthographicSize = 1.50f;
            cameraGo.transform.position = new Vector3(0f, 10f, -8.5f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.35f, 0.3f));
            Capture(camera, new[] { (buildingPrefab, Vector3.zero) },
                "ShieldVfxPreview_Building.png", 960, 720);
            foreach (GameObject go in buildingStage) UnityEngine.Object.DestroyImmediate(go);

            // 합성 캡처: 유닛 돔(왼쪽) + 건물 돔(오른쪽)을 한 장에.
            var unitPos = new Vector3(-1.55f, 0f, 0.15f);
            var buildingPos = new Vector3(1.35f, 0f, -0.10f);
            var stages = new List<GameObject>();
            stages.AddRange(CreateUnitStage(unitPos));
            stages.AddRange(CreateBuildingStage(buildingPos));
            camera.orthographicSize = 1.75f;
            cameraGo.transform.position = new Vector3(0f, 12f, -10.2f);
            cameraGo.transform.LookAt(new Vector3(0f, 0.35f, 0.3f));
            Capture(camera, new[] { (unitPrefab, unitPos), (buildingPrefab, buildingPos) },
                "ShieldVfxPreview_Combined.png", 1280, 800);
            foreach (GameObject go in stages) UnityEngine.Object.DestroyImmediate(go);

            Debug.Log("[SHIELD-VFX] 미리보기 캡처 완료 (프로젝트 루트 ShieldVfxPreview_*.png)");
        }

        /// <summary> 배치 모드 진입점: Unity -executeMethod Hexiege.EditorTools.SacredTreeShieldVfxSetup.CaptureBatch </summary>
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
