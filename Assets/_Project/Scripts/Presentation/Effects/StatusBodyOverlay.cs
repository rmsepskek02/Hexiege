// ============================================================================
// StatusBodyOverlay.cs
// 상태 이펙트(독 · 힐 · 화상)에 걸린 유닛의 몸에 "덧그리는 재질"을 붙였다 떼는 컴포넌트.
//
// 원리(초급자용 설명):
//   렌더러(모델을 그리는 컴포넌트)의 재질 칸은 원래 1개다. 칸을 더 늘리면 유니티는 같은 모델을 그 재질로 한 번 더 그린다.
//   그래서 유닛의 원래 재질은 그대로 두고 뒤에 「몸 위 빛 · 그을음」과 「테두리 선」 재질을 덧붙이기만 한다.
//   이펙트가 끝나면 덧붙인 칸만 뺀다. 원래 재질은 한 번도 바꾸지 않으므로 팀 색 등이 망가지지 않는다.
//
// 누가 쓰나:
//   VfxPoolItem이 이펙트를 시작할 때 Attach, 끝낼 때 Release를 부른다. 유닛 프리팹에 미리 붙여 둘 필요는 없다.
//
// 두 이펙트가 겹칠 때:
//   한 유닛에 힐과 화상(또는 독)이 함께 걸리면 두 모습을 0.8초마다 번갈아 보여 준다. 덧그리는 횟수는 늘지 않는다.
//
// 화면 표현 전용 — 피해 · 회복 · 서버 판정과 무관하다. Presentation 레이어.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace Hexiege.Presentation
{
    /// <summary>유닛의 렌더러에 상태 이펙트용 덧그리기 재질을 붙이고 뗀다.</summary>
    [DisallowMultipleComponent]
    public sealed class StatusBodyOverlay : MonoBehaviour
    {
        /// <summary>두 이펙트가 겹쳤을 때 한 모습을 보여 주는 시간(초).</summary>
        public const float AlternateSeconds = 0.8f;

        /// <summary>이 번호 이하의 렌더 큐는 불투명 재질이다(유니티 규칙). 글자 · 반투명 표시물을 거르는 데 쓴다.</summary>
        private const int LastOpaqueQueue = 2500;

        private struct Entry
        {
            public int Token;
            public Material Body;
            public Material Outline;
        }

        private readonly List<Entry> _entries = new List<Entry>(2);
        private readonly List<Renderer> _targets = new List<Renderer>(4);
        private Material _shownBody, _shownOutline;
        private int _lastToken;

        // 재질 목록을 읽고 쓸 때 쓰는 공용 그릇. 매번 새 배열을 만들지 않아 메모리 쓰레기가 생기지 않는다.
        private static readonly List<Material> SharedMaterials = new List<Material>(4);
        private static readonly List<Renderer> SharedRenderers = new List<Renderer>(16);

        /// <summary>지금 걸려 있는 이펙트 수(검증용).</summary>
        public int ActiveCount => _entries.Count;

        /// <summary>재질을 덧붙일 모델 렌더러 수(진단 기록용). 0이면 유닛 구조가 바뀌어 모델을 찾지 못한 것이다.</summary>
        public int TargetCount => _targets.Count;

        /// <summary>
        /// 유닛 몸에 덧그리기 재질을 붙인다.
        /// </summary>
        /// <param name="pose">유닛의 VisualRoot Transform. 이 아래의 모델 렌더러를 찾는다.</param>
        /// <param name="body">몸 위 빛 · 그을음 재질. 없으면 null.</param>
        /// <param name="outline">테두리 선 재질. 테두리를 끈 설정이면 null.</param>
        /// <param name="token">Release 때 돌려줄 번호. 붙이지 않았으면 0.</param>
        /// <returns>붙인 컴포넌트. 붙일 것이 없으면 null.</returns>
        public static StatusBodyOverlay Attach(Transform pose, Material body, Material outline, out int token)
        {
            token = 0;
            if (pose == null || (body == null && outline == null)) return null;
            if (!pose.TryGetComponent(out StatusBodyOverlay overlay))
                overlay = pose.gameObject.AddComponent<StatusBodyOverlay>();
            token = overlay.Add(body, outline);
            return overlay;
        }

        private int Add(Material body, Material outline)
        {
            // 첫 이펙트일 때만 렌더러를 찾는다(유닛은 생성 뒤 모델이 바뀌지 않는다).
            if (_entries.Count == 0) CollectTargets();
            _entries.Add(new Entry { Token = ++_lastToken, Body = body, Outline = outline });
            Refresh();
            return _lastToken;
        }

        /// <summary>Attach로 받은 번호의 이펙트를 뗀다. 이미 뗐거나 모르는 번호면 아무 일도 하지 않는다.</summary>
        /// <param name="token">Attach가 준 번호.</param>
        public void Release(int token)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Token != token) continue;
                _entries.RemoveAt(i);
                Refresh();
                return;
            }
        }

        // 이펙트가 2개 이상일 때만 켜져 있다(Refresh가 enabled를 정한다). 1개일 때는 Update가 돌지 않는다.
        private void Update()
        {
            Entry next = _entries.Count > 0 ? Current() : default;
            if (next.Body != _shownBody || next.Outline != _shownOutline) Refresh();
        }

        private Entry Current() => _entries[(int)(Time.time / AlternateSeconds) % _entries.Count];

        /// <summary>지금 보여 줄 재질 한 벌을 모든 렌더러에 맞춘다.</summary>
        private void Refresh()
        {
            Entry next = _entries.Count > 0 ? Current() : default;
            foreach (Renderer target in _targets)
            {
                if (target == null) continue; // 유닛이 사라지는 중이면 렌더러가 먼저 없어질 수 있다
                target.GetSharedMaterials(SharedMaterials);
                // 우리가 붙였던 재질만 골라 뺀다. 원래 재질 칸은 건드리지 않는다.
                for (int i = SharedMaterials.Count - 1; i > 0; i--)
                    if (SharedMaterials[i] != null && (SharedMaterials[i] == _shownBody || SharedMaterials[i] == _shownOutline))
                        SharedMaterials.RemoveAt(i);
                if (next.Body != null) SharedMaterials.Add(next.Body);
                if (next.Outline != null) SharedMaterials.Add(next.Outline);
                target.SetSharedMaterials(SharedMaterials);
            }
            SharedMaterials.Clear();
            _shownBody = next.Body;
            _shownOutline = next.Outline;
            enabled = _entries.Count > 1;
        }

        /// <summary>
        /// 유닛 모델 렌더러만 고른다: 스킨 메시(몸) 또는 메시(무기 · 전차)이고, 불투명 재질 1개 · 서브메시 1개인 것.
        /// 파티클 · 글자 · 반투명 표시물은 빠진다. 서브메시가 여러 개면 덧붙인 재질이 마지막 조각에만 그려져 모양이 깨지므로 뺀다.
        /// </summary>
        private void CollectTargets()
        {
            _targets.Clear();
            GetComponentsInChildren(true, SharedRenderers);
            foreach (Renderer candidate in SharedRenderers)
            {
                Mesh mesh = null;
                if (candidate is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
                else if (candidate is MeshRenderer && candidate.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
                if (mesh == null || mesh.subMeshCount != 1) continue;
                candidate.GetSharedMaterials(SharedMaterials);
                if (SharedMaterials.Count == 1 && SharedMaterials[0] != null && SharedMaterials[0].renderQueue <= LastOpaqueQueue)
                    _targets.Add(candidate);
            }
            SharedRenderers.Clear();
            SharedMaterials.Clear();
        }
    }
}
