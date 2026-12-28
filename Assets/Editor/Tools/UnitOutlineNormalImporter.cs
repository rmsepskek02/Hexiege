// ============================================================================
// UnitOutlineNormalImporter.cs
// 유닛 모델을 유니티로 가져올 때, 상태 이펙트 셰이더가 쓸 값 두 가지를 모델에 넣어 두는 에디터 스크립트.
//   1) 테두리 선(StatusOutline.shader)이 쓸 "바깥 방향" → 탄젠트 칸
//   2) 흘러내리는 독(StatusBody.shader)이 쓸 "몸 안에서의 자리" → 넷째 UV 칸 (2026-12-28 추가)
//
// 1) 왜 필요한가(초급자용 설명):
//   테두리는 모델을 바깥으로 살짝 부풀려서 그린다. 그런데 이 게임의 유닛 모델은 각진 느낌을 내려고
//   같은 자리의 점이 면마다 따로 있고 방향(법선)도 제각각이다. 그대로 부풀리면 면 사이가 벌어져 선이 끊긴다
//   (사자 기사는 선의 약 31%가 비었다 — 2026-12-28 계산). 같은 자리의 점들이 한 방향으로 움직이면 벌어지지 않는다.
//
// 어떻게 하나:
//   같은 자리에 있는 점들의 바깥 방향을 하나로 합쳐 탄젠트(tangent) 칸에 적는다. 탄젠트는 노멀 맵을 쓸 때만 필요한 칸인데
//   유닛 재질은 노멀 맵을 쓰지 않는다. 뼈로 움직이는 모델도 탄젠트는 자동으로 함께 돌아가므로 애니메이션 중에도 맞는다.
//   법선 · 모양 · 색은 바꾸지 않으므로 유닛의 원래 모습은 그대로다.
//
// 2) 왜 필요한가:
//   독은 머리와 어깨에서 시작해 아래로 흘러내린다. 셰이더는 점 하나만 보고 그리므로 그 점이 몸의 어디쯤인지 모른다.
//   그래서 기본 자세에서 잰 높이(0 = 발밑, 1 = 꼭대기)와 옆 위치를 점마다 적어 둔다.
//   몸에 붙은 값이라 유닛이 걷거나 공격해도 독이 몸에서 미끄러지지 않는다. 길이를 키로 나눈 값이라 큰 유닛도 작은 유닛도 같은 비율로 덮인다.
//   무기에는 0을 적는다 → 독이 묻지 않는다.
//   ⚠ 뼈 없이 만든 유닛(전차 · 대포 수레)은 파일만 봐서는 무기와 구분할 수 없어 아래 BonelessUnitModels에 이름을 적어 둔다.
//      그런 유닛을 새로 만들면 이 목록에 더해야 독이 보인다(자동 검증 ST-5가 빠진 유닛을 알려 준다).
//
// ⚠ 처음 한 번은 유니티가 프로젝트의 모델을 모두 다시 가져온다(이 스크립트가 생겼기 때문). 시간이 조금 걸릴 수 있다.
// ⚠ 유닛 재질에 노멀 맵을 쓰게 되면 이 방식을 다시 정해야 한다.
// ============================================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hexiege.Editor
{
    /// <summary>유닛 모델의 탄젠트 칸에 "합친 바깥 방향", 넷째 UV 칸에 "몸 안에서의 자리"를 적는 임포트 후처리.</summary>
    public sealed class UnitOutlineNormalImporter : AssetPostprocessor
    {
        /// <summary>이 폴더 아래의 모델만 처리한다. 건물 · 타일 등은 그대로 둔다.</summary>
        public const string UnitModelFolder = "Assets/_Project/Models/Units/";

        /// <summary>몸 안에서의 자리를 적는 UV 칸 번호. 셰이더의 TEXCOORD3과 같은 칸이다.</summary>
        public const int BodyPlaceUvChannel = 3;

        /// <summary>뼈가 없지만 무기가 아니라 유닛 몸인 모델 파일(확장자 뺀 이름).</summary>
        private static readonly HashSet<string> BonelessUnitModels = new HashSet<string> { "Tank", "Cannon" };

        /// <summary>계산 방식을 바꾸면 이 번호를 올린다. 유니티가 모델을 다시 가져온다. (2 = 몸 안에서의 자리 추가)</summary>
        public override uint GetVersion() => 2;

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(UnitModelFolder, System.StringComparison.Ordinal)) return;
            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                WriteOutlineDirections(skinned.sharedMesh);
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                WriteOutlineDirections(filter.sharedMesh);
            WriteBodyPlaces(root, Path.GetFileNameWithoutExtension(assetPath));
        }

        /// <summary>
        /// 모델의 점마다 "몸 안에서의 자리"(x = 옆 위치, y = 높이 0 ~ 1)를 적는다. 무기 파일이면 모두 0을 적는다.
        /// </summary>
        /// <param name="root">가져오는 중인 모델의 최상위 오브젝트.</param>
        /// <param name="fileName">모델 파일 이름(확장자 제외).</param>
        private static void WriteBodyPlaces(GameObject root, string fileName)
        {
            // 1) 파일 안의 모든 모델 조각을 기본 자세로 세워 놓고 위치를 구한다(모델마다 어느 축이 위인지 달라서 필요하다)
            var places = new Dictionary<Mesh, Vector3[]>();
            bool isBody = BonelessUnitModels.Contains(fileName);
            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh == null) continue;
                isBody = true; // 뼈로 움직이는 모델은 유닛 몸이다
                places[skinned.sharedMesh] = StandingPositions(skinned);
            }
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Vector3[] positions = filter.sharedMesh.vertices;
                Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
                for (int i = 0; i < positions.Length; i++) positions[i] = toWorld.MultiplyPoint3x4(positions[i]);
                places[filter.sharedMesh] = positions;
            }

            // 2) 가장 낮은 곳과 높은 곳을 찾는다
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            foreach (Vector3[] positions in places.Values)
                foreach (Vector3 position in positions)
                {
                    bottom = Mathf.Min(bottom, position.y);
                    top = Mathf.Max(top, position.y);
                }
            float height = top - bottom;

            // 3) 키로 나눈 값을 적는다. 옆 위치는 앞에서도 옆에서도 줄기가 나뉘어 보이게 두 방향을 섞는다
            foreach (KeyValuePair<Mesh, Vector3[]> pair in places)
            {
                var uv = new List<Vector2>(pair.Value.Length);
                foreach (Vector3 position in pair.Value)
                    uv.Add(isBody && height > 0f
                        ? new Vector2((position.x + position.z * 0.6f) / height, (position.y - bottom) / height)
                        : Vector2.zero);
                pair.Key.SetUVs(BodyPlaceUvChannel, uv);
            }
        }

        /// <summary>뼈로 움직이는 모델의 점을 기본 자세 그대로 세워 놓은 위치. 뼈마다의 영향(최대 4개)을 섞어 구한다.</summary>
        private static Vector3[] StandingPositions(SkinnedMeshRenderer skinned)
        {
            Mesh mesh = skinned.sharedMesh;
            Vector3[] positions = mesh.vertices;
            Transform[] bones = skinned.bones;
            Matrix4x4[] bindposes = mesh.bindposes;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4 toWorld = skinned.transform.localToWorldMatrix;
            bool usable = bones.Length > 0 && bones.Length == bindposes.Length && weights.Length == positions.Length;
            var move = new Matrix4x4[usable ? bones.Length : 0];
            for (int i = 0; i < move.Length; i++)
                move[i] = bones[i] != null ? bones[i].localToWorldMatrix * bindposes[i] : toWorld;
            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 p = positions[i];
                if (!usable) { positions[i] = toWorld.MultiplyPoint3x4(p); continue; }
                BoneWeight w = weights[i];
                positions[i] = move[w.boneIndex0].MultiplyPoint3x4(p) * w.weight0 + move[w.boneIndex1].MultiplyPoint3x4(p) * w.weight1
                    + move[w.boneIndex2].MultiplyPoint3x4(p) * w.weight2 + move[w.boneIndex3].MultiplyPoint3x4(p) * w.weight3;
            }
            return positions;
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
