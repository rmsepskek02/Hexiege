// ============================================================================
// GameConfig.cs
// 게임 전역 설정을 담는 ScriptableObject.
//
// ScriptableObject란?
//   Unity의 데이터 컨테이너. MonoBehaviour와 달리 씬에 부착하지 않고,
//   에셋 파일(.asset)로 프로젝트에 저장. Inspector에서 값을 편집 가능.
//   코드 수정 없이 수치를 조정할 수 있어 밸런싱에 유용.
//
// 생성 방법 (Unity 에디터):
//   Assets 폴더에서 우클릭 → Create → Hexiege → GameConfig
//   → Resources/Config/ 폴더에 저장 (코드에서 Resources.Load로 접근)
//
// 이 설정에 포함된 항목:
//   - 그리드: 가로/세로 타일 수, 타일 크기
//   - 팀 색상: Neutral, Blue, Red, 선택 하이라이트
//   - 유닛: 이동 속도
//   - 카메라: 줌 범위
//
// 사용 예시:
//   var config = Resources.Load<GameConfig>("Config/GameConfig");
//   OrientationConfig oc = config.FlatTop;
//   int width = oc.GridWidth;
//
// Infrastructure 레이어 — Unity 의존 (ScriptableObject, Color).
// ============================================================================

using UnityEngine;
using Hexiege.Domain;

namespace Hexiege.Infrastructure
{
    // ========================================================================
    // OrientationConfig
    // 각 Orientation(PointyTop/FlatTop)별 그리드 설정을 묶는 중첩 클래스.
    // GameConfig 내부에서 PointyTop / FlatTop 인스턴스로 사용.
    // ========================================================================

    [System.Serializable]
    public class OrientationConfig
    {
        [Tooltip("그리드 가로 타일 수")]
        public int GridWidth;

        [Tooltip("그리드 세로 타일 수")]
        public int GridHeight;

        [Tooltip("타일 간 가로 간격 (월드 단위)")]
        public float TileWidth;

        [Tooltip("타일 간 세로 간격 (월드 단위)")]
        public float TileHeight;
    }

    [CreateAssetMenu(fileName = "GameConfig", menuName = "Hexiege/GameConfig")]
    public class GameConfig : ScriptableObject
    {
        // ====================================================================
        // 그리드 설정 — Orientation별 분리
        // 런타임에서 LoadMap(orientation)으로 전환 시 해당 config 사용.
        // ====================================================================

        [Header("PointyTop Grid")]
        [Tooltip("PointyTop 방향 그리드 설정 (꼭지점 12시)")]
        public OrientationConfig PointyTop = new OrientationConfig
        {
            GridWidth = 7,
            GridHeight = 17,
            TileWidth = 0.866f,
            TileHeight = 0.82f
        };

        [Header("FlatTop Grid")]
        [Tooltip("FlatTop 방향 그리드 설정 (변 12시)")]
        public OrientationConfig FlatTop = new OrientationConfig
        {
            // 무작위 맵 규격 11x21(규칙 1). 실행에 실제로 쓰이는 값은
            // Resources/Config/GameConfig.asset 에 직렬화된 값이지만,
            // 여기 코드 기본값이 다르면 "세 번째 값"이 계속 존재하게 되므로 함께 맞춘다.
            GridWidth = 11,
            GridHeight = 21,
            TileWidth = 1.0f,
            TileHeight = 0.36f
        };

        // ====================================================================
        // 팀 색상 설정
        // PrototypePlan.md 기준:
        //   Neutral: RGB(178,178,178) 회색
        //   Blue:    RGB(77,128,230) 파랑
        //   Red:     RGB(230,77,77)  빨강
        //   Selected: 기존 색상 × RGB(255,255,128) 노란 틴트
        // ====================================================================

        [Header("Team Colors")]

        /// <summary> 중립 타일 색상. 아무도 점령하지 않은 상태. </summary>
        [Tooltip("중립 타일 색상")]
        public Color NeutralColor = new Color(178f / 255f, 178f / 255f, 178f / 255f, 1f);

        /// <summary> 블루 팀 타일 색상. </summary>
        [Tooltip("블루 팀 타일 색상")]
        public Color BlueTeamColor = new Color(77f / 255f, 128f / 255f, 230f / 255f, 1f);

        /// <summary> 레드 팀 타일 색상. </summary>
        [Tooltip("레드 팀 타일 색상")]
        public Color RedTeamColor = new Color(230f / 255f, 77f / 255f, 77f / 255f, 1f);

        /// <summary>
        /// 선택한 타일의 팀 색을 밝히는 배수(1=그대로). 색을 섞지 않고 곱하기만 해서 팀 색이 그대로 남는다.
        /// 선택했다는 표시는 금색 테두리(SelectedTileOutline)가 맡는다.
        /// </summary>
        [Tooltip("선택한 타일의 팀 색을 밝히는 배수(1=그대로)")]
        [Range(1f, 2f)]
        public float SelectedBrightness = 1.3f;

        // ====================================================================
        // 경제 설정
        // ====================================================================

        [Header("Economy")]

        /// <summary>
        /// 시작 골드 폴백. 실제 시작 골드는 맵 준비 결과의 InitialGold
        /// (800 - 100 × 중립 광산 수, 200~700)이며, 이 값은 맵 준비 실패 등으로
        /// InitialGold를 얻을 수 없을 때만 쓰인다(GameBootstrapper.CreateUseCases).
        /// </summary>
        [Tooltip("게임 시작 골드 폴백 (맵 준비 실패 시에만 사용)")]
        [SerializeField] private int _startingGold = 500;
        public int StartingGold => _startingGold;

        /// <summary> 매 초 자동으로 수급되는 기본 골드 수입. </summary>
        [Tooltip("기본 초당 골드 수입 (채굴소 없이)")]
        [SerializeField] private float _baseGoldPerSecond = 0f;
        public float BaseGoldPerSecond => _baseGoldPerSecond;

        /// <summary> 채굴소 1개당 초당 골드 수입. </summary>
        [Tooltip("채굴소 초당 골드 수입")]
        [SerializeField] private float _miningGoldPerSecond = 10f;
        public float MiningGoldPerSecond => _miningGoldPerSecond;

        /// <summary> 배럭 건설 비용. </summary>
        [Tooltip("배럭 건설 비용")]
        [SerializeField] private int _barracksCost = 100;
        public int BarracksCost => _barracksCost;

        /// <summary> 채굴소 건설 비용. </summary>
        [Tooltip("채굴소 건설 비용")]
        [SerializeField] private int _miningPostCost = 50;
        public int MiningPostCost => _miningPostCost;

        // ====================================================================
        // 🔴 2026-09-14 제거: 여기에 「무작위 맵 테스트 모드」 설정 한 덩어리가 있었다.
        //
        //    무엇이 있었나:
        //      [Header("Random Map Test Mode")]
        //      bool _mapTestModeEnabled (접근자 MapTestModeEnabled)
        //      int  _testStartingGold   (접근자 TestStartingGold, 기본값 5000)
        //    무슨 일을 했나:
        //      켜면 무작위 맵의 초기 골드가 중립 광산 수와 무관하게 5000 으로 고정되는
        //      개발용 스위치였다(맵의 "경제"만 빠르게 확인하려는 용도).
        //    왜 없앴나:
        //      사용자가 "현재 특별히 사용하고 있지 않아 불필요하다"고 확정해 규칙에서 먼저
        //      삭제했고(GameSystemRules/GameSystemRules_RandomMap.md 규칙 3 아래
        //      2026-09-14 개정 블록 — 무엇을 왜 지웠는지의 단일 소스), 코드가 그 뒤를 따랐다.
        //      이제 초기 골드는 규칙 3의 광산 수 표 하나만을 따른다.
        //
        // 🔴🔴 위쪽 Economy 의 _startingGold(에셋 값 5000)는 이 삭제와 **아무 관계가 없다.**
        //      값이 우연히 같았을 뿐 완전히 다른 필드이며, 그대로 살아 있다.
        //      (에셋에서도 _startingGold: 5000 은 그대로 두고 아래 두 키만 지웠다.)
        //      단, 2026-12-18부터 실제 시작 골드는 맵 준비 결과 InitialGold(200~700)를 쓰고
        //      _startingGold는 맵 준비 실패 시 폴백으로만 쓰인다.
        // ====================================================================

        // ====================================================================
        // 유닛 설정
        // ====================================================================

        [Header("Unit")]

        /// <summary>
        /// 유닛 이동 속도 기본값 (칸/초). 높을수록 빠름.
        /// UnitStats.GetMoveSpeed()가 우선 적용되며, 이 값은 fallback용.
        /// </summary>
        [Tooltip("타일 이동 속도 (칸/초). 높을수록 빠름")]
        public float UnitMoveSpeed = 1.0f;

        /// <summary>
        /// 유닛을 타일 중심보다 위로 올리는 Y 오프셋 (월드 단위).
        /// 양수 = 위쪽. 유닛이 타일 "위에 서 있는" 느낌을 주기 위한 값.
        /// 레퍼런스 이미지처럼 유닛이 타일 표면 위에 위치하도록 조정.
        /// </summary>
        [Tooltip("유닛 Y 오프셋 (양수=위). 타일 위에 서있는 느낌을 줌")]
        public float UnitYOffset = 0.15f;

        // ====================================================================
        // 건물 설정
        // ====================================================================

        [Header("Building")]

        /// <summary>
        /// 건물 스프라이트 Y축 오프셋 (월드 단위).
        /// 타일 중심보다 위에 배치하여 타일 위에 건물이 서있는 느낌을 줌.
        /// </summary>
        [Tooltip("건물 Y 오프셋 (양수=위). 타일 위에 건물이 서있는 느낌을 줌")]
        public float BuildingYOffset = 0.1f;

        // ====================================================================
        // 스킬 발동 VFX 설정 (2026-11-09 EMP 발사 이펙트 잘림 수정)
        // ====================================================================

        [Header("Skill VFX")]

        /// <summary>
        /// 스킬 발동 VFX(포격 · EMP 등 조준 지점에 1회 재생하는 이펙트)의 루트를 올리는 높이(월드 단위).
        ///
        /// 왜 필요한가(초급자용 설명):
        ///   조준 좌표는 땅(XZ 평면, Y = 0)의 점이다. 그런데 타일 메시의 윗면은 Y = +0.05에 있고(HexTile 프리팹 정점 실측),
        ///   불투명 + 깊이 기록(ZWrite)이라 그보다 낮은 입자는 타일에 가려진다.
        ///   그래서 Y = 0에서 재생하면 바닥에 눕는 고리 · 빛은 통째로, 카메라를 보는 섬광은 아래 절반이 잘려 보였다.
        ///   기본값 0.06 = 타일 윗면 0.05 + 여유 0.01(금지 빗금 표시가 같은 이유로 쓰는 높이 — HexGridRenderer 선례).
        ///
        /// 적용 범위: 모든 스킬 발동 VFX(SkillActivationVfxPresenter 한 곳에서 더한다). 판정 · 피해 · 동기화와 무관한 화면 전용 값이다.
        /// 이 칸이 아직 없는 기존 GameConfig 자산은 Unity가 이 초기값(0.06)을 그대로 쓴다 — 자산을 손으로 고칠 필요가 없다.
        /// Inspector에서 값을 바꾸면 그 값이 우선한다.
        /// </summary>
        [Tooltip("스킬 발동 VFX 루트 높이 (월드). 타일 윗면(0.05)보다 높아야 이펙트가 타일에 잘리지 않음. 기본 0.06")]
        public float SkillVfxGroundYOffset = 0.06f;

        // ====================================================================
        // 혼잡도 기반 경로 분산 설정
        // 유닛이 지나간 타일에 혼잡도가 쌓이고, 다음 유닛은 혼잡한 타일을
        // 더 비싼 경로로 인식해 자연스럽게 분산 이동하게 한다.
        // ====================================================================

        [Header("Congestion Spread")]

        /// <summary>
        /// 혼잡도가 1 감소하는 간격(초).
        /// 작을수록 혼잡도가 빠르게 사라져 분산 효과가 약해지고,
        /// 클수록 오래 유지되어 분산 효과가 강해진다.
        /// </summary>
        [Tooltip("혼잡도가 1 감소하는 간격(초). 작을수록 빠르게 사라짐.")]
        public float CongestionDecayInterval = 5f;

        /// <summary>
        /// 혼잡도 1당 A* 경로 비용에 추가되는 가중치.
        /// 클수록 혼잡한 타일을 더 강하게 회피해 분산 효과가 강해진다.
        /// </summary>
        [Tooltip("혼잡도 1당 경로 비용 추가량. 클수록 혼잡 타일을 더 강하게 회피.")]
        public float CongestionWeight = 3f;

        // ====================================================================
        // 랠리포인트 설정
        // ====================================================================

        [Header("Rally Point")]

        /// <summary> 랠리포인트 마커 프리팹. 타일 위에 표시되는 아이콘. </summary>
        [Tooltip("랠리포인트 마커 프리팹")]
        [SerializeField] private GameObject _rallyPointPrefab;
        public GameObject RallyPointPrefab => _rallyPointPrefab;

        /// <summary> 랠리포인트 마커 위치 오프셋 (타일 월드 좌표 기준). </summary>
        [Tooltip("랠리포인트 마커 위치 오프셋 (타일 월드 좌표 기준)")]
        [SerializeField] private Vector3 _rallyMarkerOffset = new Vector3(0.05f, 0.15f, 0f);
        public Vector3 RallyMarkerOffset => _rallyMarkerOffset;

        /// <summary> 랠리포인트 마커 회전 (Euler 각도). </summary>
        [Tooltip("랠리포인트 마커 회전 (Euler 각도)")]
        [SerializeField] private Vector3 _rallyMarkerEuler = Vector3.zero;
        public Vector3 RallyMarkerEuler => _rallyMarkerEuler;

        // ====================================================================
        // 카메라 설정
        // ====================================================================

        [Header("Camera")]

        /// <summary>
        /// 카메라 Orthographic Size 최소값 (최대 줌인).
        /// 모바일 세로(9:16)에서 orthoSize=2이면 세로 4유닛 보임.
        /// </summary>
        [Tooltip("최대 줌인 시 Orthographic Size")]
        public float CameraZoomMin = 2f;

        /// <summary> 카메라 Orthographic Size 최대값 (최대 줌아웃). </summary>
        [Tooltip("최대 줌아웃 시 Orthographic Size")]
        public float CameraZoomMax = 7f;

        /// <summary>
        /// 카메라 기본 Orthographic Size.
        /// 모바일 세로(9:16) 기준:
        ///   orthoSize=5 → 세로 10유닛 → 그리드 높이(12.75)의 ~78% 보임.
        ///   그리드 전체를 한눈에 보기보다 적절한 줌 레벨.
        /// </summary>
        [Tooltip("기본 카메라 줌 레벨 (모바일 세로 기준 5 권장)")]
        public float CameraZoomDefault = 5f;

        /// <summary> 스크롤/핀치 줌 감도. </summary>
        [Tooltip("줌 속도 배율")]
        public float CameraZoomSpeed = 2f;

        /// <summary> 드래그 팬 감도. </summary>
        [Tooltip("드래그 팬 속도 배율")]
        public float CameraPanSpeed = 1f;

        // ====================================================================
        // 유틸리티 메서드
        // ====================================================================

        /// <summary>
        /// TeamId에 해당하는 색상을 반환.
        /// HexTileView에서 타일 색상 설정 시 사용.
        /// </summary>
        public Color GetTeamColor(Domain.TeamId team)
        {
            switch (team)
            {
                case Domain.TeamId.Blue: return BlueTeamColor;
                case Domain.TeamId.Red: return RedTeamColor;
                default: return NeutralColor;
            }
        }
    }
}
