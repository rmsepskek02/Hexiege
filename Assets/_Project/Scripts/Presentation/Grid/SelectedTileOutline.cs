// ============================================================================
// SelectedTileOutline.cs
// 지금 선택한 땅 한 칸에 두르는 금색 테두리.
//
// 왜 필요한가:
//   예전에는 선택한 땅의 색에 노란색을 곱했다. 파란 땅은 탁한 초록, 빨간 땅은 어두운 주황이 되어
//   「선택됨」이 아니라 「다른 팀 땅」처럼 보였다. 이제 땅은 원래 색을 밝히기만 하고(HexTileView),
//   선택했다는 표시는 이 테두리가 맡는다.
//
// 어떻게 그리는가:
//   - 메시(어두운 바깥 띠 · 금색 띠 · 어두운 안쪽 띠)를 코드로 한 번 만들고, 선택이 바뀌면 자리만 옮긴다.
//   - 머티리얼은 지면 데칼 셰이더(Hexiege/SkillAimOverlay)의 복사본이다. 타일에는 파묻히지 않고
//     유닛과 건물에는 가려진다(SkillAimVisualStyle.CreateOverlayMaterial 선례).
//   - HexGridRenderer 가 맵을 그릴 때마다 새로 만든다(옛것은 타일과 함께 지워진다). 씬 배선은 없다.
//
// Presentation 레이어 — 화면 표시 전용.
// ============================================================================

using UniRx;
using UnityEngine;
using Hexiege.Application;
using Hexiege.Core;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary> 선택한 땅의 금색 테두리. 맵에 하나만 있다. </summary>
    public sealed class SelectedTileOutline : MonoBehaviour
    {
        /// <summary> 지면 위 높이. 타일 윗면 0.05 · 사거리 표시 0.06 · 스킬 조준 타일 0.062 보다 조금 위. </summary>
        private const float GroundY = 0.063f;

        /// <summary> 사거리 표시 위, 스킬 조준 표시(6) 아래. </summary>
        private const int SortingOrder = 5;

        // 띠 경계(타일 크기 비율). 바깥에서 안쪽 순서다.
        private static readonly float[] Edges = { 1f, 0.985f, 0.9f, 0.88f };

        private static readonly Color Dark = new Color(0.27f, 0.15f, 0.03f, 1f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.24f, 1f);

        private Mesh _mesh;
        private Material _material;
        private MeshRenderer _renderer;

        /// <summary> parent 아래에 만들고 선택 이벤트를 듣기 시작한다. </summary>
        public static void CreateRuntime(Transform parent)
        {
            var go = new GameObject("SelectedTileOutline (runtime)");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.identity;
            go.AddComponent<SelectedTileOutline>().Build();
        }

        private void Build()
        {
            _material = SkillAimVisualStyle.CreateOverlayMaterial(null, nameof(SelectedTileOutline),
                                                                  "SelectedTileOutlineMaterial (runtime)");
            _mesh = BuildMesh();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.sortingOrder = SortingOrder;
            _renderer.enabled = false;

            GameEvents.OnTileSelected.Subscribe(OnTileSelected).AddTo(this);
        }

        /// <summary> HexTileView 와 같은 규칙: 이전 좌표와 새 좌표가 같으면 선택 해제다. </summary>
        private void OnTileSelected(TileSelectedEvent e)
        {
            bool selected = !(e.PreviousCoord.HasValue && e.PreviousCoord.Value == e.Coord);
            if (_renderer == null) return;
            _renderer.enabled = selected && _material != null;
            if (!selected) return;
            Vector3 p = ViewConverter.ToView(HexMetrics.HexToWorld(e.Coord));
            transform.position = new Vector3(p.x, GroundY, p.z);
        }

        private static Mesh BuildMesh()
        {
            Vector3[] corners = Corners();
            int bands = Edges.Length - 1;
            var vertices = new Vector3[bands * 12];
            var colors = new Color[bands * 12];
            var triangles = new int[bands * 36];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear; // 정점 색은 엔진이 바꿔 주지 않는다
            for (int b = 0; b < bands; b++)
            {
                Color c = b == 1 ? Gold : Dark;
                if (linear) c = c.linear;
                int v = b * 12;
                int t = b * 36;
                for (int k = 0; k < 6; k++)
                {
                    vertices[v + k] = corners[k] * Edges[b];
                    vertices[v + 6 + k] = corners[k] * Edges[b + 1];
                    colors[v + k] = c;
                    colors[v + 6 + k] = c;
                    int n = (k + 1) % 6;
                    triangles[t++] = v + k; triangles[t++] = v + n; triangles[t++] = v + 6 + k;
                    triangles[t++] = v + 6 + k; triangles[t++] = v + n; triangles[t++] = v + 6 + n;
                }
            }
            var mesh = new Mesh { name = "SelectedTileOutline (runtime)" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3[] Corners()
        {
            float w = HexMetrics.TileWidth;
            float h = HexMetrics.TileHeight;
            if (HexMetrics.Orientation == HexOrientation.FlatTop)
                return new[]
                {
                    new Vector3(w * 0.5f, 0f, 0f), new Vector3(w * 0.25f, 0f, -h * 0.5f),
                    new Vector3(-w * 0.25f, 0f, -h * 0.5f), new Vector3(-w * 0.5f, 0f, 0f),
                    new Vector3(-w * 0.25f, 0f, h * 0.5f), new Vector3(w * 0.25f, 0f, h * 0.5f)
                };
            return new[]
            {
                new Vector3(0f, 0f, h * 0.5f), new Vector3(w * 0.5f, 0f, h * 0.25f),
                new Vector3(w * 0.5f, 0f, -h * 0.25f), new Vector3(0f, 0f, -h * 0.5f),
                new Vector3(-w * 0.5f, 0f, -h * 0.25f), new Vector3(-w * 0.5f, 0f, h * 0.25f)
            };
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
