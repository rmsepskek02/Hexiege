// ============================================================================
// UnitOutlineNormalImporter.cs
// 유닛 모델을 유니티로 가져올 때, 테두리 선(StatusOutline.shader)이 쓸 "바깥 방향"을 모델에 넣어 두는 에디터 스크립트.
//
// 왜 필요한가(초급자용 설명):
//   테두리는 모델을 바깥으로 살짝 부풀려서 그린다. 그런데 이 게임의 유닛 모델은 각진 느낌을 내려고
//   같은 자리의 점이 면마다 따로 있고 방향(법선)도 제각각이다. 그대로 부풀리면 면 사이가 벌어져 선이 끊긴다
//   (사자 기사는 선의 약 31%가 비었다 — 2026-12-28 계산). 같은 자리의 점들이 한 방향으로 움직이면 벌어지지 않는다.
//
// 어떻게 하나:
//   같은 자리에 있는 점들의 바깥 방향을 하나로 합쳐 탄젠트(tangent) 칸에 적는다. 탄젠트는 노멀 맵을 쓸 때만 필요한 칸인데
//   유닛 재질은 노멀 맵을 쓰지 않는다. 뼈로 움직이는 모델도 탄젠트는 자동으로 함께 돌아가므로 애니메이션 중에도 맞는다.
//   법선 · 모양 · 색은 바꾸지 않으므로 유닛의 원래 모습은 그대로다.
//
// ⚠ 처음 한 번은 유니티가 프로젝트의 모델을 모두 다시 가져온다(이 스크립트가 생겼기 때문). 시간이 조금 걸릴 수 있다.
// ⚠ 유닛 재질에 노멀 맵을 쓰게 되면 이 방식을 다시 정해야 한다.
// ============================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Hexiege.Editor
{
    /// <summary>유닛 모델의 탄젠트 칸에 "합친 바깥 방향"을 적는 임포트 후처리.</summary>
    public sealed class UnitOutlineNormalImporter : AssetPostprocessor
    {
        /// <summary>이 폴더 아래의 모델만 처리한다. 건물 · 타일 등은 그대로 둔다.</summary>
        public const string UnitModelFolder = "Assets/_Project/Models/Units/";

        /// <summary>계산 방식을 바꾸면 이 번호를 올린다. 유니티가 모델을 다시 가져온다.</summary>
        public override uint GetVersion() => 1;

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(UnitModelFolder, System.StringComparison.Ordinal)) return;
            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                WriteOutlineDirections(skinned.sharedMesh);
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                WriteOutlineDirections(filter.sharedMesh);
        }

        /// <summary>같은 자리에 있는 점들의 바깥 방향을 하나로 합쳐 탄젠트에 적는다.</summary>
        /// <param name="mesh">가져오는 중인 모델.</param>
        public static void WriteOutlineDirections(Mesh mesh)
        {
            if (mesh == null || mesh.vertexCount == 0) return;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            int[] triangles = mesh.triangles;

            // 1) 삼각형마다 바깥 방향을 구해 세 꼭짓점 자리에 더한다. 넓은 면일수록 값이 커서 더 많이 반영된다.
            var sums = new Dictionary<Vector3, Vector3>(vertices.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Vector3 outward = Vector3.Cross(b - a, c - a);
                AddTo(sums, a, outward);
                AddTo(sums, b, outward);
                AddTo(sums, c, outward);
            }

            // 2) 길이를 1로 맞춰 적는다. 방향을 정할 수 없는 점(양쪽 면이 서로 지워진 경우)은 원래 법선을 쓴다.
            var tangents = new Vector4[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                sums.TryGetValue(vertices[i], out Vector3 sum);
                // Vector3.normalized는 아주 짧은 값(0.00001 미만)을 0으로 만든다. 모델 단위가 작으면 여기 걸리므로 직접 나눈다.
                float length = sum.magnitude;
                Vector3 direction = length > 0f ? sum / length : i < normals.Length ? normals[i] : Vector3.up;
                tangents[i] = new Vector4(direction.x, direction.y, direction.z, 1f);
            }
            mesh.tangents = tangents;
        }

        private static void AddTo(Dictionary<Vector3, Vector3> sums, Vector3 position, Vector3 value)
        {
            sums.TryGetValue(position, out Vector3 sum);
            sums[position] = sum + value;
        }
    }
}
