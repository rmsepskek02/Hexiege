// ============================================================================
// TextOutline.cs
// 글자에 진한 외곽선을 둘러, 밝은 배경이나 색 있는 버튼 위에서도 읽히게 한다.
//
// 왜 컴포넌트인가:
//   공용 글꼴 재질을 고치면 게임 전체 글자가 함께 바뀐다. TMP 의 outlineWidth 는 그 글자만 쓰는
//   재질 사본을 만들므로, 필요한 글자에만 이 컴포넌트를 붙인다.
//   한 번도 켜진 적 없는 TMP 글자는 재질이 준비되지 않아 값을 바꾸면 오류가 난다.
//   그래서 글자가 켜진 뒤에 불리는 Start 에서 넣는다.
// ============================================================================

using TMPro;
using UnityEngine;

namespace Hexiege.Presentation
{
    /// <summary> 같은 오브젝트의 TMP 글자에 외곽선을 한 번 두른다. </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TextOutline : MonoBehaviour
    {
        [Tooltip("외곽선 두께(0~1).")]
        [SerializeField] private float _width = 0.25f;

        [Tooltip("외곽선 색.")]
        [SerializeField] private Color _color = new Color(0.08f, 0.04f, 0.04f, 1f);

        private void Start()
        {
            if (!TryGetComponent(out TextMeshProUGUI label)) return;
            label.outlineWidth = _width;
            label.outlineColor = _color;
        }
    }
}
