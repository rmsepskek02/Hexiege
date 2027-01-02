// ============================================================================
// BuildingPanelFocus.cs
// 「지금 어느 땅 때문에 아래쪽 건물 창이 열려 있는가」를 카메라에 알려 주는 작은 연락판.
//
// 왜 필요한가:
//   건물 창과 건설 창은 화면 아래 절반을 덮는다. 내 건물은 대개 화면 아래쪽에 있어서
//   건물을 누르면 창이 바로 그 건물과 방어탑 사거리를 가렸다.
//   CameraController 가 이 연락판을 보고, 창이 열려 있는 동안만 화면을 위로 올린다.
//
// 왜 「닫혔다」를 따로 알리지 않는가:
//   창은 닫기 말고도 집결지 지정, 스킬 조준 때 잠시 숨는다. 그때도 화면은 원래대로 돌아와야 한다.
//   그래서 창 애니메이션 컴포넌트(AnimatedPanel)의 IsVisible 을 그대로 읽는다.
//
// 창이 완전히 닫히면(Close) Closed 로 그 땅을 알린다. InputHandler 가 듣고 선택 표시(금색 테두리)를 지운다.
// 집결지 지정과 스킬 조준은 창을 숨기기만 하므로, 그동안은 어느 건물로 하는 일인지 보이게 테두리가 남는다.
//
// 화면 표시 전용이다 — 경기 규칙과 서버 동작에는 관여하지 않는다.
// ============================================================================

using System;
using UnityEngine;
using Hexiege.Core;
using Hexiege.Domain;

namespace Hexiege.Presentation
{
    /// <summary> 열려 있는 건물 창과, 그 창이 가리키는 땅의 화면용 월드 좌표. </summary>
    public static class BuildingPanelFocus
    {
        private static AnimatedPanel _popup;
        private static Vector3 _viewPoint;
        private static HexCoord _coord;

        /// <summary> 창이 닫혔다. 값은 그 창이 가리키던 땅. </summary>
        public static event Action<HexCoord> Closed;

        /// <summary> 창이 새로 열릴 때마다 1씩 커진다. 창이 열린 채 대상만 바뀐 경우를 구분한다. </summary>
        public static int Version { get; private set; }

        /// <summary> 아래쪽 창이 차지하는 기본 높이(세이프 영역 기준). 연구소를 뺀 창의 앵커가 모두 0~0.5 다. </summary>
        private const float DefaultHeightRatio = 0.5f;

        /// <summary>
        /// 마지막으로 연 창의 실제 높이(세이프 영역 기준). 창이 닫혀 화면이 내려오는 동안에도 그 창의 값을 쓴다.
        /// 연구소 창은 폭에 맞춘 비율(1080:960)로 높이가 정해져 긴 화면에서 다른 창보다 낮다.
        /// 모든 창을 절반 높이로 보면 연구소 창 위에 맵 밖의 빈 띠가 드러난다.
        /// </summary>
        public static float HeightRatio { get; private set; } = DefaultHeightRatio;

        /// <summary> 창을 열 때 호출한다. </summary>
        /// <param name="popup"> 방금 연 창. </param>
        /// <param name="coord"> 누른 땅. </param>
        public static void Open(AnimatedPanel popup, HexCoord coord)
        {
            _popup = popup;
            _coord = coord;
            _viewPoint = ViewConverter.ToView(HexMetrics.HexToWorld(coord));
            HeightRatio = MeasureHeightRatio(popup);
            Version++;
        }

        /// <summary>
        /// 창 오브젝트 자체가 판이면 그 높이를 잰다. 건물 창 대부분은 화면 전체를 덮는 오브젝트 안에 절반 높이 판이 있으므로
        /// 기본값을 쓴다. 높이(rect)만 보므로 올라오는 애니메이션 중이어도 값이 같다.
        /// </summary>
        private static float MeasureHeightRatio(AnimatedPanel popup)
        {
            if (popup == null || !(popup.transform is RectTransform rt) || !(rt.parent is RectTransform parent))
                return DefaultHeightRatio;
            float full = parent.rect.height;
            if (full <= 0f) return DefaultHeightRatio;
            float ratio = rt.rect.height / full;
            return ratio > 0.1f && ratio < 0.9f ? ratio : DefaultHeightRatio;
        }

        /// <summary> 창을 닫을 때 호출한다. 마지막으로 연 창이 아니면 아무 일도 하지 않는다. </summary>
        public static void Close(AnimatedPanel popup)
        {
            if (popup == null || _popup != popup) return;
            _popup = null;
            Closed?.Invoke(_coord);
        }

        /// <summary> 창이 지금 보이면 true. 씬이 바뀌어 창이 사라진 뒤에는 저절로 false 다. </summary>
        public static bool TryGet(out Vector3 viewPoint)
        {
            viewPoint = _viewPoint;
            return _popup != null && _popup.IsVisible;
        }
    }
}
