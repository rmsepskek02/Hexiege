// ============================================================================
// UIColorConfig.cs
// 프로젝트 전체 UI에서 공통으로 사용하는 색상 설정 ScriptableObject.
//
// 왜 이런 설정 에셋을 만드는가?
//   기존에는 각 UI 컴포넌트가 Color.red, Color.white, new Color(0.3f, 0.5f, 0.9f) 등
//   하드코딩된 색상을 직접 사용했다. 그 결과:
//     - 색상을 한 곳에서 일관되게 관리할 수 없다 (UX 톤 변경 시 여러 파일 수정 필요).
//     - 디자이너/기획자가 색상만 바꾸려 해도 코드 수정 + 재컴파일이 강제된다.
//     - 같은 의미(골드 부족)인데 파일마다 색상이 미세하게 다를 위험이 있다.
//
//   이 ScriptableObject를 도입하면:
//     - 색상을 에셋 1개에 모아 단일 진실 공급원(SSOT)으로 관리.
//     - 디자이너가 인스펙터에서 즉시 수정 가능, 코드 수정 불필요.
//     - 모든 UI가 같은 색상 토큰을 참조하므로 자동으로 톤이 일치한다.
//
// 사용 방법:
//   1. Project 창에서 Create > Hexiege > Config > UIColorConfig 로 에셋 생성.
//      권장 경로: Assets/Resources/Config/UIColorConfig.asset
//   2. 각 UI 컴포넌트에 [SerializeField] private UIColorConfig _colorConfig; 추가.
//   3. Inspector에서 해당 에셋을 드래그하여 연결.
//   4. 코드에서는 _colorConfig.goldInsufficientColor 처럼 직접 참조.
//
// 안전 가드 패턴 (UI 컴포넌트에서):
//   _text.color = _colorConfig?.goldInsufficientColor ?? Color.red;
//   - _colorConfig가 Inspector에서 연결되지 않은 경우에도 합리적인 폴백 색상을 사용.
//   - null 전파 연산자(?.)와 ?? 조합으로 NullReferenceException 방지.
//
// Infrastructure 레이어 — Unity ScriptableObject 의존.
// 프로젝트 컨벤션에 따라 Hexiege.Infrastructure 네임스페이스에 위치.
// ============================================================================

using UnityEngine;

namespace Hexiege.Infrastructure
{
    /// <summary>
    /// 프로젝트 전체 UI에서 공통으로 사용하는 색상 토큰 모음.
    /// 각 UI 컴포넌트는 이 ScriptableObject를 SerializeField로 참조하여
    /// 일관된 색상 체계를 유지한다. 색상 변경 시 이 에셋만 수정하면 된다.
    /// </summary>
    [CreateAssetMenu(fileName = "UIColorConfig", menuName = "Hexiege/Config/UIColorConfig")]
    public class UIColorConfig : ScriptableObject
    {
        // ====================================================================
        // 기본 텍스트 색상
        // ====================================================================

        [Header("텍스트 — 기본/경고")]
        [Tooltip("일반 상황에서 사용하는 기본 텍스트 색상. " +
                 "빨간색/노란색 등 강조 색상에서 원래 색으로 되돌릴 때 리셋용으로도 사용.")]
        public Color normalTextColor = Color.white;

        [Tooltip("골드가 부족할 때 비용 텍스트를 강조하는 색상. " +
                 "건물 배치/유닛 생산 팝업에서 해당 항목의 비용 표시에 적용된다.")]
        public Color goldInsufficientColor = Color.red;

        [Tooltip("인구가 가득 찼을 때 HUD의 인구 텍스트를 강조하는 색상. " +
                 "사용 인구 >= 최대 인구일 때 적용. " +
                 "노란색인 이유: 땅이 빨간 팀 색으로 바뀌면 빨간 글자는 덜 띈다.")]
        public Color populationFullColor = new Color(1f, 0.84f, 0.25f, 1f);

        // ====================================================================
        // 게임 종료 결과
        // ====================================================================

        [Header("게임 종료")]
        [Tooltip("승리 결과 텍스트 색상. 로컬 팀이 승리한 경우 적용된다.")]
        public Color winColor = new Color(0.3f, 0.5f, 0.9f);

        [Tooltip("패배 결과 텍스트 색상. 로컬 팀이 패배한 경우 적용된다.")]
        public Color loseColor = new Color(0.9f, 0.3f, 0.3f);

        // ====================================================================
        // 건물 철거
        // ====================================================================

        [Header("건물 철거")]
        [Tooltip("건물 철거 시 환불받을 골드 금액을 표시하는 텍스트 색상. " +
                 "환불은 자원 회수(양의 변화)이므로 초록색 톤을 사용.")]
        public Color demolishRefundColor = Color.green;

        // ====================================================================
        // 건물 창의 체력 숫자 (GameSystemRules_BuildingPanelsUI 「건물 창의 체력 색」)
        //   체력을 보여 주는 모든 건물 창이 GetHpColor 하나만 부른다. 나누는 기준과 색은 이 에셋에서 바꾼다.
        // ====================================================================

        [Header("건물 창 체력 숫자")]
        [Tooltip("하나도 깎이지 않았을 때(100%)의 색.")]
        public Color hpFullColor = Color.white;

        [Tooltip("조금이라도 깎였지만 「주의 기준」보다 많이 남았을 때의 색.")]
        public Color hpHighColor = new Color(0.6f, 0.9f, 0.45f, 1f);

        [Tooltip("체력이 「주의 기준」 이하일 때의 색.")]
        public Color hpMiddleColor = new Color(1f, 0.66f, 0.2f, 1f);

        [Tooltip("체력이 「위험 기준」 이하일 때의 색.")]
        public Color hpLowColor = new Color(1f, 0.36f, 0.34f, 1f);

        [Tooltip("주의 기준. 남은 체력이 최대 체력의 이 비율 이하이면 주의 색이 된다.")]
        [Range(0f, 1f)] public float hpMiddleRatio = 0.5f;

        [Tooltip("위험 기준. 남은 체력이 최대 체력의 이 비율 이하이면 위험 색이 된다.")]
        [Range(0f, 1f)] public float hpLowRatio = 0.25f;

        /// <summary>
        /// 남은 체력에 맞는 글자 색. 반올림한 퍼센트가 아니라 실제 체력으로 가르므로 1이라도 깎이면 흰색이 아니다.
        /// 최대 체력을 모르면(0 이하) 가득 찼을 때의 색을 돌려준다.
        /// </summary>
        public Color GetHpColor(int hp, int maxHp)
        {
            if (maxHp <= 0 || hp >= maxHp) return hpFullColor;
            float ratio = (float)hp / maxHp;
            if (ratio <= hpLowRatio) return hpLowColor;
            return ratio <= hpMiddleRatio ? hpMiddleColor : hpHighColor;
        }

        // ====================================================================
        // 사운드 볼륨 슬라이더 색상 (GameSystemRules_Sound 규칙 26)
        //
        // 인게임/로비 볼륨 조절 UI의 슬라이더는 현재 음소거 여부를 색상으로 구분한다.
        //   - 소리 켜짐 상태  → soundOnColor (초록색)
        //   - 음소거 상태      → soundMutedColor (빨간색)
        // 두 위치(인게임 설정, 로비 설정 패널)가 동일한 색상 토큰을 참조하므로
        // 여기 한 곳만 바꾸면 양쪽 UI 색상이 함께 바뀐다.
        // ====================================================================

        [Header("사운드 볼륨 슬라이더")]
        [Tooltip("소리가 켜져 있을 때(음소거 아님) 볼륨 슬라이더의 색상. " +
                 "GameSystemRules_Sound 규칙 26에 따라 초록색 톤을 사용한다.")]
        public Color soundOnColor = Color.green;

        [Tooltip("음소거 상태일 때 볼륨 슬라이더의 색상. " +
                 "GameSystemRules_Sound 규칙 26에 따라 빨간색 톤을 사용한다.")]
        public Color soundMutedColor = Color.red;
    }
}
