// ============================================================================
// BuffSymbolMeshFactory.cs  (에디터 전용 — Assets/Editor/Tools/)
// 강화 VFX v11: 3D 메시 문양(검·방패·십자·날개·톱니)을 부품 조합으로
// 절차 생성하고, 효과별 통일 색 머티리얼과 함께 프리팹에 붙이는 공유 도우미.
// BuffStatusVfxSetup(상태)과 BuffCastVfxSetup(발동)이 함께 쓴다.
//
// v11: 윤곽 압출(평면 느낌, 검 옆면이 십자처럼 읽힘)을 버리고 날/가드/
// 손잡이/폼멜, 판/테두리/장식, 막대 2개, 깃털 3단, 원판/이빨/축 같은
// 부품을 조립한 입체 메시로 교체. 밝은 외곽선 복사본을 뒤에 깔아 형태를
// 또렷하게 한다.
// 색 통일(효과별): 공격력 빨강 · 방어력 주황 · 재생 초록 · 이동속도 하늘색 ·
// 생산속도 노랑 · 물결 하늘빛 초록.
// 다시 실행하면 같은 경로 자산을 덮어쓴다(멱등).
// ============================================================================

using System;
using System.Collections.Generic;
using Hexiege.Presentation;
using UnityEditor;
using UnityEngine;

namespace Hexiege.EditorTools
{
    public static class BuffSymbolMeshFactory
    {
        private const string MeshFolder = "Assets/_Project/Art/VFX/BuffSymbol";
        private const string MaterialFolder = "Assets/_Project/Materials/VFX";

        // 효과별 통일 색
        public static readonly Color AttackRed = new Color(0.95f, 0.22f, 0.15f);
        public static readonly Color DefenseOrange = new Color(1.00f, 0.48f, 0.05f);
        public static readonly Color RegenGreen = new Color(0.20f, 0.85f, 0.35f);
        public static readonly Color SpeedSky = new Color(0.25f, 0.75f, 1.00f);
        public static readonly Color ProductionYellow = new Color(1.00f, 0.85f, 0.10f);
        public static readonly Color TideTealGreen = new Color(0.15f, 0.85f, 0.60f);

        private static readonly Dictionary<string, (string part, Color color, string colorName)> Symbols =
            new Dictionary<string, (string, Color, string)>
            {
                { "TacticalOrder", ("Sword", AttackRed, "Red") },
                { "TacticalOrderBuilding", ("Gear", ProductionYellow, "Yellow") },
                { "FlameBlessing", ("Sword", AttackRed, "Red") },
                { "EarthArmor", ("Shield", DefenseOrange, "Orange") },
                { "TideBlessing", ("Cross", TideTealGreen, "TealGreen") },
                { "RootsOfRegeneration", ("Cross", RegenGreen, "Green") },
                { "ForestRoar", ("Sword", AttackRed, "Red") },
                { "ForestTailwind", ("Wing", SpeedSky, "Sky") },
            };

        public static Color SkillColor(string skillKey) => Symbols[skillKey].color;

        /// <summary>문양 메시·머티리얼 자산을 만들고(덮어쓰기) 저장한다.</summary>
        public static void EnsureAssets()
        {
            EnsureFolder(MeshFolder);
            EnsureFolder(MaterialFolder);
            foreach (string part in new[] { "Sword", "Gear", "Shield", "Cross", "Wing" })
            {
                Mesh mesh = BuildSymbolMesh(part);
                string path = MeshFolder + "/mesh_buffsymbol_" + part.ToLowerInvariant() + ".asset";
                Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    EditorUtility.SetDirty(existing);
                }
                else
                {
                    AssetDatabase.CreateAsset(mesh, path);
                }
            }
            MakeSymbolMaterial("Red", AttackRed, false);
            MakeSymbolMaterial("Orange", DefenseOrange, false);
            MakeSymbolMaterial("Green", RegenGreen, false);
            MakeSymbolMaterial("Sky", SpeedSky, false);
            MakeSymbolMaterial("Yellow", ProductionYellow, false);
            MakeSymbolMaterial("TealGreen", TideTealGreen, false);
            MakeSymbolMaterial("Red", AttackRed, true);
            MakeSymbolMaterial("Orange", DefenseOrange, true);
            MakeSymbolMaterial("Green", RegenGreen, true);
            MakeSymbolMaterial("Sky", SpeedSky, true);
            MakeSymbolMaterial("Yellow", ProductionYellow, true);
            MakeSymbolMaterial("TealGreen", TideTealGreen, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 프리팹 루트 아래에 3D 문양 그룹을 붙인다. 회전·흔들림은 BuffSymbolVfx가 맡는다.
        /// </summary>
        public static void AddSymbol(GameObject root, string skillKey, Vector3 localPosition,
            float size, float lifeTime, float riseHeight)
        {
            (string partName, Color _, string colorName) = Symbols[skillKey];
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder + "/Mat_VFX_BuffSymbol" + colorName + ".mat");
            Material outlineMat = AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder + "/Mat_VFX_BuffSymbol" + colorName + "Outline.mat");
            if (mat == null) throw new InvalidOperationException("문양 머티리얼 없음 — EnsureAssets 먼저: " + colorName);
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                MeshFolder + "/mesh_buffsymbol_" + partName.ToLowerInvariant() + ".asset");
            if (mesh == null) throw new InvalidOperationException("문양 메시 없음 — EnsureAssets 먼저: " + partName);

            var group = new GameObject("Symbol3D");
            group.transform.SetParent(root.transform, false);
            group.transform.localPosition = localPosition;

            // 밝은 외곽선: 살짝 큰 복사본을 뒤에 깔아 가장자리만 빛나게
            if (outlineMat != null)
            {
                var outline = new GameObject("Symbol_" + partName + "_Outline");
                outline.transform.SetParent(group.transform, false);
                outline.transform.localPosition = new Vector3(0f, 0f, -0.030f * size);
                outline.transform.localScale = new Vector3(size * 1.07f, size * 1.07f, size);
                outline.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer or_ = outline.AddComponent<MeshRenderer>();
                or_.sharedMaterial = outlineMat;
                or_.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                or_.receiveShadows = false;
            }

            var part = new GameObject("Symbol_" + partName);
            part.transform.SetParent(group.transform, false);
            part.transform.localScale = Vector3.one * size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            BuffSymbolVfx anim = group.AddComponent<BuffSymbolVfx>();
            var so = new SerializedObject(anim);
            so.FindProperty("_lifeTime").floatValue = lifeTime;
            so.FindProperty("_riseHeight").floatValue = riseHeight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeSymbolMaterial(string colorName, Color color, bool outline)
        {
            string path = MaterialFolder + "/Mat_VFX_BuffSymbol" + colorName + (outline ? "Outline" : "") + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Material source = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Mat_VFX_BuffGlowDot.mat");
                if (source == null) throw new InvalidOperationException("원본 머티리얼 없음: Mat_VFX_BuffGlowDot");
                mat = new Material(source) { name = "Mat_VFX_BuffSymbol" + colorName + (outline ? "Outline" : "") };
                AssetDatabase.CreateAsset(mat, path);
            }
            Shader lit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null) mat.shader = lit;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            mat.mainTexture = null;
            Color baseColor = outline
                ? Color.Lerp(color, Color.white, 0.38f)
                : color;
            baseColor.a = 0.94f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", outline
                    ? Color.Lerp(color, Color.white, 0.45f) * 2.2f
                    : color * 1.9f);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);
        }

        // ====================================================================
        // 부품 조합 메시 (전체 높이 약 1.0, y 위, 정면 +z)
        // ====================================================================

        private static Mesh BuildSymbolMesh(string part)
        {
            var b = new MeshBuilder();
            switch (part)
            {
                case "Sword": BuildSword(b); break;
                case "Shield": BuildShield(b); break;
                case "Cross": BuildCross(b); break;
                case "Wing": BuildWing(b); break;
                case "Gear": BuildGear(b); break;
                default: throw new ArgumentException("알 수 없는 문양: " + part);
            }
            return b.ToMesh("mesh_buffsymbol_" + part.ToLowerInvariant());
        }

        private static void BuildSword(MeshBuilder b)
        {
            // 날: 마름모 단면(중앙 능선)으로 아래에서 끝까지 가늘어진다
            b.AddBlade(new Vector3(0f, -0.02f, 0f), 0.40f, 0.090f, 0.042f, 0.18f);
            // 가드: 가로 막대 + 양끝 구
            b.AddBox(new Vector3(0f, -0.055f, 0f), new Vector3(0.42f, 0.075f, 0.13f), 0f);
            b.AddSphere(new Vector3(-0.22f, -0.055f, 0f), 0.055f, new Vector3(1f, 1f, 1f));
            b.AddSphere(new Vector3(0.22f, -0.055f, 0f), 0.055f, new Vector3(1f, 1f, 1f));
            // 손잡이 + 감김 고리 2개
            b.AddCylinderY(new Vector3(0f, -0.23f, 0f), 0.046f, 0.28f, 12);
            b.AddCylinderY(new Vector3(0f, -0.16f, 0f), 0.056f, 0.030f, 12);
            b.AddCylinderY(new Vector3(0f, -0.30f, 0f), 0.056f, 0.030f, 12);
            // 폼멜
            b.AddSphere(new Vector3(0f, -0.42f, 0f), 0.078f, new Vector3(1f, 1f, 1f));
        }

        private static void BuildShield(MeshBuilder b)
        {
            // 판: 뒤 테두리 층(크게) + 앞 판(작게, 앞으로) — 테두리가 단차로 읽힌다
            Vector2[] outline =
            {
                new Vector2(-0.34f, 0.42f), new Vector2(0.34f, 0.42f),
                new Vector2(0.34f, 0.10f), new Vector2(0.25f, -0.24f),
                new Vector2(0f, -0.50f), new Vector2(-0.25f, -0.24f),
                new Vector2(-0.34f, 0.10f),
            };
            b.AddExtruded(outline, 1.0f, -0.055f, 0.055f);
            b.AddExtruded(outline, 0.84f, 0.0f, 0.115f);
            // 중앙 장식: 세로 능선 + 보스 구
            b.AddBox(new Vector3(0f, 0.02f, 0.13f), new Vector3(0.075f, 0.66f, 0.05f), 0f);
            b.AddSphere(new Vector3(0f, 0.08f, 0.15f), 0.105f, new Vector3(1f, 1f, 0.55f));
            // 위 가로 장식 막대
            b.AddBox(new Vector3(0f, 0.33f, 0.12f), new Vector3(0.44f, 0.07f, 0.05f), 0f);
        }

        private static void BuildCross(MeshBuilder b)
        {
            // 두 막대 + 앞면 작은 막대로 bevel 단차
            b.AddBox(new Vector3(0f, 0f, 0f), new Vector3(0.27f, 0.92f, 0.19f), 0f);
            b.AddBox(new Vector3(0f, 0.05f, 0f), new Vector3(0.74f, 0.27f, 0.19f), 0f);
            b.AddBox(new Vector3(0f, 0f, 0.10f), new Vector3(0.18f, 0.82f, 0.05f), 0f);
            b.AddBox(new Vector3(0f, 0.05f, 0.10f), new Vector3(0.64f, 0.18f, 0.05f), 0f);
            // 중앙 보석
            b.AddSphere(new Vector3(0f, 0.05f, 0.14f), 0.085f, new Vector3(1f, 1f, 0.6f));
        }

        private static void BuildWing(MeshBuilder b)
        {
            // 깃털 3단: 아래에서 위로 길어지며 부채꼴로 겹친다
            b.AddFeather(new Vector3(-0.32f, -0.36f, -0.03f), 0.72f, 0.21f, 68f);
            b.AddFeather(new Vector3(-0.34f, -0.38f, 0.02f), 0.82f, 0.22f, 48f);
            b.AddFeather(new Vector3(-0.36f, -0.40f, 0.07f), 0.86f, 0.23f, 28f);
            // 어깨
            b.AddSphere(new Vector3(-0.34f, -0.38f, 0.05f), 0.11f, new Vector3(1f, 1f, 0.7f));
        }

        private static void BuildGear(MeshBuilder b)
        {
            // 원판 + 이빨 8개 + 축 (중앙은 단순한 돔 축으로)
            b.AddCylinderZ(new Vector3(0f, 0f, 0f), 0.35f, 0.17f, 28);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                float rad = angle * Mathf.Deg2Rad;
                var center = new Vector3(Mathf.Cos(rad) * 0.40f, Mathf.Sin(rad) * 0.40f, 0f);
                b.AddBox(center, new Vector3(0.17f, 0.15f, 0.17f), angle);
            }
            // 축: 앞뒤로 튀어나온 원통 + 중앙 구멍 느낌의 작은 링
            b.AddCylinderZ(new Vector3(0f, 0f, 0f), 0.15f, 0.25f, 20);
            b.AddSphere(new Vector3(0f, 0f, 0.12f), 0.085f, new Vector3(1f, 1f, 0.55f));
            b.AddSphere(new Vector3(0f, 0f, -0.12f), 0.085f, new Vector3(1f, 1f, 0.55f));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ====================================================================
        // 부품 메시 빌더 — 부품마다 정점을 따로 넣어 면 음영이 살아난다
        // ====================================================================

        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int> _triangles = new List<int>();

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }

            private int AddVertex(Vector3 v)
            {
                _vertices.Add(v);
                return _vertices.Count - 1;
            }

            private void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
            {
                _triangles.Add(AddVertex(a));
                _triangles.Add(AddVertex(b));
                _triangles.Add(AddVertex(c));
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                AddTriangle(a, b, c);
                AddTriangle(a, c, d);
            }

            private static Vector3 RotZ(Vector3 v, float degrees)
            {
                float rad = degrees * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
                return new Vector3(v.x * cos - v.y * sin, v.x * sin + v.y * cos, v.z);
            }

            public void AddBox(Vector3 center, Vector3 size, float rotZDegrees)
            {
                Vector3 h = size * 0.5f;
                Vector3[] c =
                {
                    new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z),
                    new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z),
                    new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z),
                    new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z),
                };
                for (int i = 0; i < c.Length; i++) c[i] = center + RotZ(c[i], rotZDegrees);
                AddQuad(c[4], c[5], c[6], c[7]); // 앞
                AddQuad(c[1], c[0], c[3], c[2]); // 뒤
                AddQuad(c[5], c[1], c[2], c[6]); // 오른쪽
                AddQuad(c[0], c[4], c[7], c[3]); // 왼쪽
                AddQuad(c[7], c[6], c[2], c[3]); // 위
                AddQuad(c[0], c[1], c[5], c[4]); // 아래
            }

            public void AddSphere(Vector3 center, float radius, Vector3 scale)
            {
                const int lon = 14, lat = 10;
                var grid = new Vector3[lat + 1, lon + 1];
                for (int i = 0; i <= lat; i++)
                {
                    float phi = Mathf.PI * i / lat;
                    for (int j = 0; j <= lon; j++)
                    {
                        float theta = Mathf.PI * 2f * j / lon;
                        var dir = new Vector3(
                            Mathf.Sin(phi) * Mathf.Cos(theta),
                            Mathf.Cos(phi),
                            Mathf.Sin(phi) * Mathf.Sin(theta));
                        grid[i, j] = center + Vector3.Scale(dir * radius, scale);
                    }
                }
                for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                    AddQuad(grid[i, j], grid[i, j + 1], grid[i + 1, j + 1], grid[i + 1, j]);
            }

            public void AddCylinderY(Vector3 center, float radius, float height, int segments)
            {
                float y0 = center.y - height * 0.5f, y1 = center.y + height * 0.5f;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = Mathf.PI * 2f * i / segments;
                    float a1 = Mathf.PI * 2f * (i + 1) / segments;
                    var p00 = new Vector3(center.x + Mathf.Cos(a0) * radius, y0, center.z + Mathf.Sin(a0) * radius);
                    var p01 = new Vector3(center.x + Mathf.Cos(a1) * radius, y0, center.z + Mathf.Sin(a1) * radius);
                    var p10 = new Vector3(center.x + Mathf.Cos(a0) * radius, y1, center.z + Mathf.Sin(a0) * radius);
                    var p11 = new Vector3(center.x + Mathf.Cos(a1) * radius, y1, center.z + Mathf.Sin(a1) * radius);
                    AddQuad(p01, p00, p10, p11);
                    AddTriangle(new Vector3(center.x, y1, center.z), p11, p10);
                    AddTriangle(new Vector3(center.x, y0, center.z), p00, p01);
                }
            }

            public void AddCylinderZ(Vector3 center, float radius, float depth, int segments)
            {
                float z0 = center.z - depth * 0.5f, z1 = center.z + depth * 0.5f;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = Mathf.PI * 2f * i / segments;
                    float a1 = Mathf.PI * 2f * (i + 1) / segments;
                    var p00 = new Vector3(center.x + Mathf.Cos(a0) * radius, center.y + Mathf.Sin(a0) * radius, z0);
                    var p01 = new Vector3(center.x + Mathf.Cos(a1) * radius, center.y + Mathf.Sin(a1) * radius, z0);
                    var p10 = new Vector3(center.x + Mathf.Cos(a0) * radius, center.y + Mathf.Sin(a0) * radius, z1);
                    var p11 = new Vector3(center.x + Mathf.Cos(a1) * radius, center.y + Mathf.Sin(a1) * radius, z1);
                    AddQuad(p00, p01, p11, p10);
                    AddTriangle(new Vector3(center.x, center.y, z1), p10, p11);
                    AddTriangle(new Vector3(center.x, center.y, z0), p01, p00);
                }
            }

            // 중앙 구멍 있는 원판 링 (z축)
            public void AddRingZ(Vector3 center, float outerR, float innerR, float depth, int segments)
            {
                float z0 = center.z - depth * 0.5f, z1 = center.z + depth * 0.5f;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = Mathf.PI * 2f * i / segments;
                    float a1 = Mathf.PI * 2f * (i + 1) / segments;
                    Vector3 O(float a, float z) => new Vector3(center.x + Mathf.Cos(a) * outerR, center.y + Mathf.Sin(a) * outerR, z);
                    Vector3 I(float a, float z) => new Vector3(center.x + Mathf.Cos(a) * innerR, center.y + Mathf.Sin(a) * innerR, z);
                    AddQuad(O(a0, z0), O(a1, z0), O(a1, z1), O(a0, z1)); // 바깥 벽
                    AddQuad(I(a1, z0), I(a0, z0), I(a0, z1), I(a1, z1)); // 안쪽 벽
                    AddQuad(O(a0, z1), O(a1, z1), I(a1, z1), I(a0, z1)); // 앞면
                    AddQuad(O(a1, z0), O(a0, z0), I(a0, z0), I(a1, z0)); // 뒷면
                }
            }

            // 검 날: 마름모 단면이 끝으로 갈수록 좁아지고 마지막 구간은 뾰족한 끝
            public void AddBlade(Vector3 baseCenter, float length, float halfWidth, float halfDepth, float tipLength)
            {
                float y0 = baseCenter.y;
                float y1 = baseCenter.y + length;
                float yTip = y1 + tipLength;
                Vector3[] ring0 = Diamond(baseCenter, y0, halfWidth, halfDepth);
                Vector3[] ring1 = Diamond(baseCenter, y1, halfWidth * 0.82f, halfDepth * 0.82f);
                var tip = new Vector3(baseCenter.x, yTip, baseCenter.z);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    AddQuad(ring0[i], ring0[j], ring1[j], ring1[i]);
                    AddTriangle(ring1[i], ring1[j], tip);
                }
                AddQuad(ring0[3], ring0[2], ring0[1], ring0[0]);
            }

            private static Vector3[] Diamond(Vector3 center, float y, float halfWidth, float halfDepth)
            {
                return new[]
                {
                    new Vector3(center.x - halfWidth, y, center.z),
                    new Vector3(center.x, y, center.z + halfDepth),
                    new Vector3(center.x + halfWidth, y, center.z),
                    new Vector3(center.x, y, center.z - halfDepth),
                };
            }

            // 깃털: 밑동에서 끝으로 좁아지는 납작한 마름모 단면 막대, rotZ로 기울임
            public void AddFeather(Vector3 baseCenter, float length, float width, float rotZDegrees)
            {
                // 로컬 +y 방향으로 만들고 기울여 배치
                var local = new MeshBuilder();
                float hw = width * 0.5f;
                Vector3[] r0 = Diamond(Vector3.zero, 0f, hw, 0.035f);
                Vector3[] r1 = Diamond(Vector3.zero, length * 0.72f, hw * 0.78f, 0.028f);
                var tip = new Vector3(0f, length, 0f);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    local.AddQuad(r0[i], r0[j], r1[j], r1[i]);
                    local.AddTriangle(r1[i], r1[j], tip);
                }
                local.AddQuad(r0[3], r0[2], r0[1], r0[0]);
                foreach (Vector3 v in local._vertices)
                    _vertices.Add(baseCenter + RotZ(v, rotZDegrees - 90f) + new Vector3(0f, 0f, 0f));
                int offset = _vertices.Count - local._vertices.Count;
                foreach (int t in local._triangles) _triangles.Add(offset + t);
            }

            // 윤곽 압출 (방패 판 전용, 앞/뒤 면은 중심 부채꼴 — 볼록에 가까운 윤곽)
            public void AddExtruded(Vector2[] outline, float scale, float zBack, float zFront)
            {
                int n = outline.Length;
                var front = new Vector3[n];
                var back = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    front[i] = new Vector3(outline[i].x * scale, outline[i].y * scale, zFront);
                    back[i] = new Vector3(outline[i].x * scale, outline[i].y * scale, zBack);
                }
                int centerF = AddVertex(new Vector3(0f, 0f, zFront));
                int centerB = AddVertex(new Vector3(0f, 0f, zBack));
                var frontIdx = new int[n];
                var backIdx = new int[n];
                for (int i = 0; i < n; i++)
                {
                    frontIdx[i] = AddVertex(front[i]);
                    backIdx[i] = AddVertex(back[i]);
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    _triangles.Add(centerF); _triangles.Add(frontIdx[j]); _triangles.Add(frontIdx[i]);
                    _triangles.Add(centerB); _triangles.Add(backIdx[i]); _triangles.Add(backIdx[j]);
                    AddQuad(back[i], front[i], front[j], back[j]);
                }
            }
        }
    }
}
