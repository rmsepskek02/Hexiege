// ============================================================================
// GemButtonShape.cs
// 보석 틀 버튼(ui_btn_*)의 네 모서리 보석과 테두리를 어느 크기에서나 원래 비율로 그린다.
//
// 왜 필요한가:
//   버튼 그림을 통째로 늘리면(Simple) 납작한 버튼에서는 보석이 옆으로 퍼지고, 좁은 버튼에서는 길쭉해진다.
//   아홉 조각(Sliced)으로 그리면 모서리는 그대로 두고 가운데만 늘어나지만,
//   그림이 버튼보다 훨씬 커서 배율(Pixels Per Unit Multiplier)을 버튼 높이에 맞춰야 한다.
//   버튼 높이는 화면 비율과 레이아웃에 따라 달라지므로, 크기가 바뀔 때마다 여기서 다시 계산한다.
//
// 사용: 보석 틀 그림을 쓰는 버튼의 Image 와 같은 오브젝트에 붙인다. 따로 연결할 것은 없다.
//   그림 쪽 조건: 스프라이트의 border 가 들어 있어야 한다(없으면 아무것도 하지 않는다).
//   실행 중에 복제한 버튼에도 함께 복제되어 그대로 동작한다.
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hexiege.Presentation
{
    /// <summary> 버튼 높이에 맞춰 아홉 조각 그림의 배율을 정한다. </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class GemButtonShape : UIBehaviour
    {
        private Image _image;

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Apply();
        }

        /// <summary> 지금 크기에 맞는 배율을 계산해 넣는다. 그림을 바꾼 뒤에 직접 불러도 된다. </summary>
        public void Apply()
        {
            if (_image == null && !TryGetComponent(out _image)) return;

            Sprite sprite = _image.sprite;
            if (sprite == null) return;

            Vector4 border = sprite.border; // x 왼쪽, y 아래, z 오른쪽, w 위
            if (border.sqrMagnitude <= 0f) return;

            Rect rect = _image.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return; // 배치 계산 전

            // 그림 높이를 버튼 높이에 맞추는 배율. 이때 보석과 테두리가 원래 비율이 된다.
            float byHeight = sprite.rect.height / rect.height;
            // 아주 좁은 버튼에서는 양쪽 보석이 겹치지 않도록 너비에도 맞춘다.
            float byWidth = (border.x + border.z) / rect.width;
            float multiplier = Mathf.Max(byHeight, byWidth) / Mathf.Max(0.01f, _image.pixelsPerUnit);

            if (_image.type != Image.Type.Sliced) _image.type = Image.Type.Sliced;
            if (!Mathf.Approximately(_image.pixelsPerUnitMultiplier, multiplier))
                _image.pixelsPerUnitMultiplier = multiplier;
        }
    }
}
