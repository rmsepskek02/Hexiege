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
// 화면 표시 전용이다 — 경기 규칙과 서버 동작에는 관여하지 않는다.
// ============================================================================

using UnityEngine;

namespace Hexiege.Presentation
{
    /// <summary> 열려 있는 건물 창과, 그 창이 가리키는 땅의 화면용 월드 좌표. </summary>
    public static class BuildingPanelFocus
    {
        private static AnimatedPanel _popup;
        private static Vector3 _viewPoint;

        /// <summary> 창이 새로 열릴 때마다 1씩 커진다. 창이 열린 채 대상만 바뀐 경우를 구분한다. </summary>
        public static int Version { get; private set; }

        /// <summary> 창을 열 때 호출한다. </summary>
        /// <param name="popup"> 방금 연 창. </param>
        /// <param name="viewPoint"> 누른 땅의 뷰 좌표(ViewConverter.ToView 를 거친 값). </param>
        public static void Open(AnimatedPanel popup, Vector3 viewPoint)
        {
            _popup = popup;
            _viewPoint = viewPoint;
            Version++;
        }

        /// <summary> 창이 지금 보이면 true. 씬이 바뀌어 창이 사라진 뒤에는 저절로 false 다. </summary>
        public static bool TryGet(out Vector3 viewPoint)
        {
            viewPoint = _viewPoint;
            return _popup != null && _popup.IsVisible;
        }
    }
}
