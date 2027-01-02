// ============================================================================
// MistShrinePanelUI.cs
// MistShrine(초월 종족 회복 건물, BuildingType.HealShrine)을 클릭하면 열리는 전용 패널.
//
// 무엇을 하나(유니티 초급자용 설명):
//   내 MistShrine을 누르면 이 창이 뜬다. 창에는 [사용] 버튼과 [철거] 버튼이 있다.
//     · 사용 버튼을 짧게 누르면  → 물안개를 한 번 깐다(수동 시전).
//     · 사용 버튼을 길게 누르면  → 자동 모드를 켜고 끈다(쿨다운이 끝나는 즉시 서버가 알아서 시전).
//     · 자동 모드일 때 짧게 누르면 → 자동 모드가 꺼진다(시전은 하지 않는다).
//   이 조작 규칙은 생산 패널의 유닛 버튼과 똑같이 통일한 것이다
//   (Docs/GameSystemRules/GameSystemRules_BuildingPanelsUI.md 「MistShrine 패널 UI」 절 규칙 5).
//   창이 열려 있는 동안에는 지도 위에 회복 범위가 반투명 원으로 표시된다(규칙 8).
//
// 규칙 번호 읽는 법:
//   이 파일 주석의 「규칙 N」 · 「UI 규칙 N」은 모두 위 문서(GameSystemRules_BuildingPanelsUI.md)의
//   「MistShrine 패널 UI」 절 규칙 번호다. 규칙 본문은 그 문서에만 있다.
//   GameSystemRules_UI.md 에도 같은 번호의 MistShrine 제목이 남아 있지만, 그것은 옛 참조를 위한
//   안내(본문 없음)일 뿐이고, 그 문서의 「공통 UI 규칙」 번호와는 다른 것이니 헷갈리지 않도록 한다.
//   「Buildings 규칙 N」만 예외로 GameSystemRules_Buildings.md 「MistShrine 물안개 힐 시스템」 절 번호다.
//
// 왜 전용 패널인가(규칙 1·2):
//   스킬 패널은 "종족 로드아웃 5슬롯 + 지점 조준"을 전제로 하는데 MistShrine에는 그 전제가 하나도 없다.
//   그래서 스킬 패널을 재사용하지 않고 전용 패널을 만들되, 공통 프레임(헤더 · 닫기[X] · 철거 버튼 + 환불 표시 ·
//   건물 파괴 시 자동 닫힘 · IGameUI 생명주기)은 BuildingPanelBase에서 그대로 물려받는다.
//
// 화면 자리(규칙 10 — 2027-01-03 부터 방어탑 창과 같은 자리를 쓴다):
//   왼쪽 큰 칸 = 건물 그림 / 오른쪽 칸 = 체력 · 초당 회복 · 유지 시간 · 범위 / 왼쪽 아래 넓은 칸 = 사용 / 오른쪽 아래 = 철거.
//   능력치는 씬에 적지 않고 판정이 쓰는 값(MistShrineUseCase)에서 읽는다.
//
// 슬롯 번호(3×3 그리드 9슬롯 — 번호의 뜻은 그대로다. 사용과 철거 두 칸만 그리드 밖으로 옮겼다):
//   슬롯 1 = 사용(시전) 버튼 / 슬롯 2~5 = 예약(숨김) / 슬롯 6 = 철거(베이스 제공, 위치 고정) / 7~9 = 예약(숨김).
//   ⚠️ 안 쓰는 슬롯은 SetActive(false)가 아니라 CanvasGroup.alpha=0으로 숨긴다(규칙 11).
//      SetActive(false)는 슬롯의 자리를 레이아웃 그룹(세로 그룹 안의 가로 행 구조)의 배치 계산에서 빼 버려, 남은 버튼이 앞으로 당겨진다.
//
// ⚠️ 이 클래스에 OnDestroy를 새로 선언하지 말고, 구독이 필요하면 UniRx의 .AddTo(this)를 쓴다:
//   BuildingPanelBase 는 정리를 OnDestroy 에 두지 않고 .AddTo(this) 로 구독을 컴포넌트 수명에 묶는다.
//   그래서 자식이 OnDestroy 를 선언해도 지금 베이스의 구독 해제가 막히지는 않는다(연구 패널이 이미 선언하고 있다).
//   다만 베이스에 OnDestroy 정리를 두는 순간 자식의 선언이 그것을 가려(hide) 실행되지 않게 되므로,
//   같은 방식(.AddTo)으로 통일해 두는 것이다.
//   🔴 그 이유의 단일 소스는 BuildingPanelBase 의 「건물 사망 이벤트를 이미 구독했는지」 깃발 필드에
//   붙은 XML 주석의 「참고」 문단이다(행 번호로 가리키지 않는다 — 코드가 밀리면 그 숫자부터 거짓이 된다).
//
// 사용 버튼 그림(규칙 15):
//   · 슬롯 1 의 IconImage 에 물안개 아이콘(Sprites/UI/Icons/ui_icon_mistshrine.png)이 「씬에서 직접」 연결돼 있다.
//     그림이 하나로 고정이라 코드는 스프라이트를 넣거나 바꾸지 않는다
//     (스킬 패널은 스킬마다 그림이 달라 실행 중에 넣지만, 이 버튼은 언제나 같은 그림이다).
//   · 아이콘은 넓은 사용 칸의 왼쪽에, 쓰는 법(「눌러서 사용 / 길게 누르면 자동」)은 그 오른쪽에 놓인다.
//     쿨다운 덮개와 남은 초는 글자를 가리지 않게 아이콘 위에만 그리고, 그동안 글자는 흐린 회색이 된다.
//   · 예전 임시 글자 라벨(「물안개」, TextMeshPro)은 2026-12-10 아이콘을 달면서 코드 · 씬에서 삭제했다.
//
// 미제작 항목:
//   · 물안개 지속 VFX(Buildings 규칙 26) — 아직 없다. 그래서 물안개 자체는 화면에 보이지 않고,
//     회복이 일어났는지는 회복된 유닛·건물 위에 떠오르는 체력 숫자 텍스트로만 알 수 있다
//     (체력 막대 UI 는 프로젝트에 존재하지 않는다 — 표시 코드 확인).
//
// Presentation 레이어 — Unity MonoBehaviour 의존.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Hexiege.Domain;
using Hexiege.Core;
using Hexiege.Application;
using Hexiege.Infrastructure;

namespace Hexiege.Presentation
{
    /// <summary>
    /// MistShrine 전용 패널. 사용(탭=시전 / 롱프레스=자동 토글) · 쿨다운 표시 · 회복 범위 표시를 담당한다.
    /// </summary>
    public sealed class MistShrinePanelUI : BuildingPanelBase
    {
        // ====================================================================
        // 직렬화 필드(Inspector 연결)
        //   이 필드들은 Game 씬(Assets/_Project/Scenes/Game.unity)의 MistShrine 패널 오브젝트 Inspector 에
        //   연결돼 씬 파일에 저장(직렬화)된 값을 그대로 쓴다.
        //   이 패널을 자동으로 배선해 주는 에디터 셋업 스크립트는 없다 — 씬에서 연결이 빠지면 직접 다시 연결해야 한다.
        //   (패널 자체는 GameBootstrapper 의 _mistShrinePanelUI 필드에 역시 씬 Inspector 로 연결된다.)
        // ====================================================================

        [Header("슬롯(3×3 그리드 9개)")]
        [Tooltip("3×3 그리드의 슬롯 버튼 전체(9개). 슬롯 1=사용, 6=철거, 나머지는 CanvasGroup.alpha=0으로 숨긴다.")]
        [SerializeField] private List<Button> _allSlotButtons = new List<Button>(9);

        [Header("사용(시전)")]
        [Tooltip("슬롯 1의 사용(시전) 버튼. 짧은 탭=시전 / 길게 누르기=자동 모드 토글.")]
        [SerializeField] private Button _useButton;

        [Tooltip("사용 버튼 위 쿨다운 표시(시계방향 radial fill + 남은 초). 스킬 패널과 같은 컴포넌트를 재사용한다.")]
        [SerializeField] private SkillCooldownOverlay _useCooldownOverlay;

        // 사용 버튼의 아이콘 Image. 그림(스프라이트)과 켜짐 상태는 씬에 고정돼 있어 코드가 바꾸지 않는다.
        //   이 필드는 「패널을 열었을 때 아이콘이 실제로 들어 있고 켜져 있는가」를 진단 로그([MIST-DIAG] PanelShow)로
        //   남기려고 읽기만 한다 — 아이콘이 보이는지를 눈 말고 로그로도 판정할 수 있게 하는 것이다(WORKFLOW 진단 로그 규칙).
        [Tooltip("슬롯 1 사용 버튼의 아이콘 Image(씬의 Slot1/IconImage). 스프라이트 · 켜짐은 씬 값 그대로이고 코드는 읽기만 한다(진단 로그용). 미배선이어도 패널은 동작한다.")]
        [SerializeField] private Image _useIcon;

        [Header("자동 모드 표시")]
        [Tooltip("자동 모드일 때 사용 버튼에 보이는 테두리 회전 오버레이. " +
                 "⚠️ 오버레이 오브젝트는 '하나만' 두고 단일 경로로만 on/off 한다(UI 규칙 14). " +
                 "표시 수단을 둘로 늘리지 않는다 — 한 오브젝트를 두 가지 방식으로 함께 제어하면 나중에 한쪽만 고쳐 어긋난다.")]
        [SerializeField] private Image _autoBorderOverlay;

        [Header("회복 범위 표시")]
        [Tooltip("패널이 열려 있는 동안 지도에 표시할 회복 범위 원(UI 규칙 8·12). 미배선이어도 패널은 동작한다.")]
        [SerializeField] private MistShrineRangeIndicator _rangeIndicator;

        [Header("건물 그림과 능력치")]
        [Tooltip("건물 그림 목록을 빌려 올 건물 배치 창.")]
        [SerializeField] private BuildingPlacementUI _iconSource;

        [Tooltip("왼쪽 큰 칸에 보여 줄 건물 그림.")]
        [SerializeField] private Image _buildingImage;

        [Tooltip("체력 값 글자. 경기 중 실제 값이 「지금/최대」로 나오고 남은 비율에 따라 색이 바뀐다.")]
        [SerializeField] private TMPro.TextMeshProUGUI _hpText;

        [Tooltip("초당 회복 값 글자.")]
        [SerializeField] private TMPro.TextMeshProUGUI _healText;

        [Tooltip("물안개 유지 시간 값 글자.")]
        [SerializeField] private TMPro.TextMeshProUGUI _durationText;

        [Tooltip("회복 범위 값 글자. 방어탑 사거리와 같은 기준의 칸 수다.")]
        [SerializeField] private TMPro.TextMeshProUGUI _rangeText;

        [Tooltip("사용 칸의 쓰는 법 글자. 다시 쓰기까지 기다리는 동안 흐려진다.")]
        [SerializeField] private TMPro.TextMeshProUGUI _useHint;

        private static readonly Color UseHintReady = Color.white;
        private static readonly Color UseHintWaiting = new Color(0.62f, 0.62f, 0.62f, 1f);

        // ⚠️ 반경(_rangeRadius) Inspector 필드는 두지 않는다 — 값이 두 곳에 존재하면 반드시 어긋난다.
        //    화면의 원 크기는 MistShrineUseCase.GetRadius()(= SpecialAttackConfig.asset의 MistRadius를
        //    주입받은 값)에서 그때그때 읽어 쓴다. 밸런싱은 설정 에셋 한 곳만 고치면 된다.
        //    자세한 이유는 MistShrineUseCase.GetRadius()의 주석 참조.

        // ====================================================================
        // 의존성(Initialize 주입)
        // ====================================================================

        /// <summary>물안개 힐 로직(시전·쿨다운·자동 모드). 싱글에서는 여기로 직접 시전한다.</summary>
        private MistShrineUseCase _mistShrine;

        /// <summary>멀티플레이에서 시전/자동 토글 요청을 서버로 중계(싱글은 null).</summary>
        private INetworkMistShrineController _networkMistShrine;

        // ====================================================================
        // 내부 상태
        // ====================================================================

        /// <summary>_allSlotButtons와 1:1로 매칭되는 CanvasGroup 캐시(레이아웃 자리를 보존하는 숨김용).</summary>
        private List<CanvasGroup> _slotCanvasGroups;

        /// <summary>자동 모드 테두리 오버레이의 CanvasGroup 캐시. 이 하나로만 표시를 켜고 끈다(단일 경로 — 규칙 14).</summary>
        private CanvasGroup _autoBorderCanvasGroup;

        /// <summary>
        /// 생산 패널에서 빌려 와 테두리 오버레이에 연결한 머티리얼 복사본(없으면 null). 이 패널 소유가 아니므로 파괴하지 않는다.
        /// 진단 로그(PanelShow)가 「오버레이가 지금 빌린 복사본으로 그려지는가」를 확인할 때만 읽는다.
        /// </summary>
        private Material _borrowedAutoBorderMaterial;

        /// <summary>사용 버튼에 EventTrigger를 이미 붙였는지(중복 등록 방지).</summary>
        private bool _eventsWired;

        // ── 탭 / 롱프레스 판정(생산 패널과 동일한 방식 — UI 규칙 5) ──
        private const float LongPressThreshold = 0.5f;
        private bool _isPointerDown;
        private bool _longPressTriggered;
        private float _pointerDownTime;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// 의존성 주입. GameBootstrapper(조합 루트)에서 호출한다.
        /// </summary>
        /// <param name="buildingPlacement">건물 도메인 상태 제어(철거) UseCase.</param>
        /// <param name="resource">자원(골드) UseCase — 철거 환불에 사용.</param>
        /// <param name="networkBuildingController">멀티플레이 철거 중계 컨트롤러(싱글은 null).</param>
        /// <param name="mistShrine">물안개 힐 UseCase(시전·쿨다운·자동 모드 조회).</param>
        /// <param name="networkMistShrine">멀티플레이 시전·자동 토글 중계 컨트롤러(싱글은 null).</param>
        /// <param name="autoBorderMaterial">
        /// 자동 모드 테두리에 쓸 머티리얼 — 생산 패널이 값(둥글기 · 안쪽 여백 등)을 넣어 만든 복사본을 빌린 것
        /// (<see cref="ProductionPanelUI.GetAutoBorderMaterial"/>). null 이면 씬에 연결된 공용 머티리얼을 그대로 쓰고 경고를 남긴다.
        /// </param>
        public void Initialize(
            BuildingPlacementUseCase buildingPlacement,
            ResourceUseCase resource,
            NetworkBuildingController networkBuildingController,
            MistShrineUseCase mistShrine,
            INetworkMistShrineController networkMistShrine = null,
            Material autoBorderMaterial = null)
        {
            // 베이스(헤더·닫기·철거·환불·건물 파괴 시 자동 닫힘) 의존성과 버튼 이벤트 연결.
            InitializeBase(buildingPlacement, resource, networkBuildingController);

            _mistShrine = mistShrine;
            _networkMistShrine = networkMistShrine;

            BuildSlotCanvasGroups();
            CacheAutoBorderCanvasGroup();
            ApplyAutoBorderMaterial(autoBorderMaterial);
            WireUseButton();
        }

        /// <summary>
        /// 슬롯 버튼별 CanvasGroup을 캐시한다(없으면 자동 부착, 초기 alpha=0).
        /// SetActive(false)를 쓰지 않는 이유는 레이아웃 그룹이 꺼진 슬롯을 배치 계산에서 빼 버려 정렬이 무너지기 때문이다(UI 규칙 11).
        /// </summary>
        private void BuildSlotCanvasGroups()
        {
            _slotCanvasGroups = new List<CanvasGroup>(_allSlotButtons != null ? _allSlotButtons.Count : 0);
            if (_allSlotButtons == null) return;

            for (int i = 0; i < _allSlotButtons.Count; i++)
            {
                Button button = _allSlotButtons[i];
                if (button == null) { _slotCanvasGroups.Add(null); continue; } // 인덱스 정합성 유지.

                if (!button.TryGetComponent(out CanvasGroup cg))
                    cg = button.gameObject.AddComponent<CanvasGroup>();

                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                _slotCanvasGroups.Add(cg);
            }
        }

        /// <summary>
        /// 자동 모드 테두리 오버레이의 CanvasGroup을 확보한다(없으면 자동 부착).
        /// 표시 제어를 이 CanvasGroup "하나"로만 하기 위한 준비다(UI 규칙 14 — 단일 경로).
        /// </summary>
        private void CacheAutoBorderCanvasGroup()
        {
            if (_autoBorderOverlay == null) return;

            GameObject go = _autoBorderOverlay.gameObject;
            if (!go.TryGetComponent(out CanvasGroup cg))
                cg = go.AddComponent<CanvasGroup>();

            // 테두리는 장식이므로 버튼 입력을 절대 가로채지 않는다.
            cg.blocksRaycasts = false;
            cg.interactable = false;
            cg.alpha = 0f;
            _autoBorderCanvasGroup = cg;
        }

        /// <summary>
        /// 자동 모드 테두리 오버레이에 생산 패널과 「같은」 머티리얼 복사본을 연결한다(2026-12-10 버그 수정).
        ///
        /// 무엇이 문제였나(유니티 초급자용 설명):
        ///   테두리를 그리는 셰이더는 「버튼 가장자리에서 얼마나 안쪽에 선을 그릴지(_Inset)」와
        ///   「모서리를 얼마나 둥글게 할지(_Radius)」를 머티리얼 값으로 받는다. 그런데 공용 머티리얼 에셋에는
        ///   이 두 값이 저장돼 있지 않아 셰이더 파일에 적힌 기본값(여백이 아주 작다)이 쓰인다.
        ///   생산 패널은 실행 중에 머티리얼 복사본을 만들어 자기 Inspector 값(씬에 저장된 값 — 여백이 더 크다)을 넣어 쓰고,
        ///   이 패널은 에셋을 그대로 써서 빛이 버튼 맨 바깥 가장자리를 돌았다.
        ///
        /// 왜 값을 따로 두지 않고 생산 패널의 복사본을 빌리나:
        ///   값을 이 패널에도 따로 적어 두면, 나중에 생산 패널 값만 고쳤을 때 두 패널 모양이 조용히 다시 어긋난다.
        ///   같은 복사본 하나를 함께 쓰면 값의 출처가 생산 패널 Inspector 한 곳뿐이라 어긋날 수가 없다.
        ///   (같은 머티리얼을 쓰는 UI 는 그리기 묶음(배칭)에도 유리하다.)
        ///
        /// 정리(파괴)는 하지 않는다: 복사본은 생산 패널이 만든 것이고 생산 패널 소유다.
        ///   빌린 쪽이 파괴하면 생산 패널 테두리까지 사라진다. 그래서 이 클래스에는 OnDestroy 도 필요 없다(파일 머리 경고와도 맞다).
        ///
        /// ⚠️ 오버레이 오브젝트 수 · 켜고 끄는 경로(CanvasGroup 하나 — UI 규칙 14)는 바꾸지 않는다. 그리는 재질만 바꾼다.
        /// </summary>
        /// <param name="autoBorderMaterial">생산 패널에서 빌린 머티리얼 복사본. null 이면 아무것도 바꾸지 않는다.</param>
        private void ApplyAutoBorderMaterial(Material autoBorderMaterial)
        {
            if (_autoBorderOverlay == null) return;

            if (autoBorderMaterial == null)
            {
                // [개발] Warn + 개발.
                //   복사본은 GameBootstrapper 가 생산 패널에서 받아 넘겨준다. null 이면 생산 패널 미배선이거나
                //   생산 패널 Inspector 의 테두리 머티리얼이 비어 있는 것 — 코드/씬 설정 오류다(모든 기기에 같은 배선 → 개발 축).
                //   축 A: 공용 머티리얼(셰이더 기본 여백)로 계속 그려진다 — 테두리가 바깥을 돌 뿐 기능은 정상 → Warn.
                GameLog.Dev.Warn("UI", nameof(MistShrinePanelUI),
                                 "자동 모드 테두리 머티리얼 미주입 — 공용 머티리얼 기본값으로 그려져 테두리가 버튼 바깥 가장자리를 돈다. " +
                                 "GameBootstrapper 의 생산 패널 배선과 생산 패널의 테두리 머티리얼 연결을 확인해야 한다",
                                 "Field=autoBorderMaterial");
                return;
            }

            _autoBorderOverlay.material = autoBorderMaterial;
            _borrowedAutoBorderMaterial = autoBorderMaterial;
        }

        /// <summary>
        /// 사용 버튼에 PointerDown / PointerUp 이벤트를 1회 연결한다(중복 방지).
        /// EventTrigger를 프리팹에 미리 붙일 필요 없이 코드가 런타임에 부착한다
        /// (생산 패널 유닛 버튼과 완전히 같은 방식 — ProductionPanelUI.SetupUnitButtonBySlot).
        /// </summary>
        private void WireUseButton()
        {
            if (_eventsWired || _useButton == null) return;
            _eventsWired = true;

            EventTrigger trigger = _useButton.gameObject.GetComponent<EventTrigger>()
                                   ?? _useButton.gameObject.AddComponent<EventTrigger>();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => OnUsePointerDown());
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => OnUsePointerUp());
            trigger.triggers.Add(up);

            // 탭/롱프레스를 PointerDown·PointerUp으로 직접 판정하므로 onClick은 쓰지 않는다.
            _useButton.onClick.RemoveAllListeners();
        }

        // ====================================================================
        // Show / Close 훅
        // ====================================================================

        /// <summary>
        /// 베이스 Show()가 헤더·환불 금액을 갱신한 뒤 호출하는 자식 훅.
        /// 슬롯 표시 상태를 정리하고, 지도에 회복 범위 원을 켠다.
        /// </summary>
        /// <param name="building">표시 대상 MistShrine 건물.</param>
        protected override void OnShow(BuildingData building)
        {
            // 포인터 상태 초기화 — 이전에 열렸을 때의 눌림 상태가 남아 오작동하는 것을 막는다.
            _isPointerDown = false;
            _longPressTriggered = false;

            ApplySlotVisibility();
            ShowBuildingInfo(building);

            // 오버레이는 Update가 매 프레임 갱신하므로 여기서는 초기 상태만 정리한다.
            _useCooldownOverlay?.Hide();
            ApplyAutoBorder(building != null && _mistShrine != null && _mistShrine.GetAutoMode(building.Id));

            ShowRangeIndicator(building);

            // [진단 MIST-DIAG] 패널을 열 때 1줄 — 사용 버튼 아이콘이 들어 있고 켜져 있는지(PanelShow). 상태는 읽기만 한다.
            DiagPanelShow(building);
        }

        /// <summary>
        /// 패널이 닫힐 때 회복 범위 원을 즉시 지운다(UI 규칙 8 — 패널을 닫으면 즉시 사라진다).
        /// 눌림 상태도 함께 정리해 다음에 열었을 때 롱프레스가 잘못 발화하지 않게 한다.
        /// </summary>
        protected override void OnBeforeClose()
        {
            _isPointerDown = false;
            _longPressTriggered = false;
            _rangeIndicator?.Hide();
        }

        /// <summary>
        /// 3×3 그리드 슬롯의 표시 상태를 규칙 10대로 적용한다.
        /// 슬롯 1(index 0) = 사용, 슬롯 6(index 5) = 철거만 보이고 나머지는 alpha=0으로 숨긴다.
        /// </summary>
        private void ApplySlotVisibility()
        {
            if (_slotCanvasGroups == null) return;

            for (int i = 0; i < _slotCanvasGroups.Count; i++)
            {
                CanvasGroup cg = _slotCanvasGroups[i];
                if (cg == null) continue;

                // index 0 = 슬롯 1(사용), index 5 = 슬롯 6(철거). 그 외는 예약 슬롯이라 숨긴다.
                bool visible = (i == 0) || (i == 5);
                cg.alpha = visible ? 1f : 0f;
                cg.interactable = visible;
                cg.blocksRaycasts = visible;
            }
        }

        /// <summary>
        /// 건물 그림과 능력치를 채운다. 수치는 모두 판정이 쓰는 값에서 읽어, 밸런싱으로 바뀌면 창도 함께 바뀐다.
        /// </summary>
        private void ShowBuildingInfo(BuildingData building)
        {
            if (building == null) return;

            if (_buildingImage != null)
            {
                RaceId race = building.Team == TeamId.Blue ? GameRaceContext.BlueRace : GameRaceContext.RedRace;
                Sprite icon = _iconSource != null ? _iconSource.GetBuildingIcon(building.Type, building.Team, race) : null;
                _buildingImage.sprite = icon;
                _buildingImage.enabled = icon != null; // 그림이 없으면 하얀 네모 대신 빈 칸으로 둔다
            }

            RefreshHpText(_hpText);

            bool known = _mistShrine != null;
            if (_healText != null) _healText.text = known ? $"{_mistShrine.GetHealPerSecond()}" : string.Empty;
            if (_durationText != null) _durationText.text = known ? $"{_mistShrine.GetDuration():0.#}초" : string.Empty;
            // 반경은 월드 단위다. 방어탑 사거리의 「칸」과 같은 기준(타일 높이)으로 나눠야 두 창의 숫자를 견줄 수 있다.
            if (_rangeText != null)
                _rangeText.text = known ? $"{_mistShrine.GetRadius() / HexMetrics.TileHeight:0.#}칸" : string.Empty;
        }

        /// <summary>
        /// 회복 범위 원을 건물 위치에 표시한다.
        ///
        /// 좌표 주의(중요):
        ///   회복 판정은 "도메인 월드 좌표"로 하지만, 화면에 물체를 놓을 때는 "뷰 좌표"를 써야 한다.
        ///   Red 팀은 맵을 뒤집어 보여 주므로(ViewConverter) 변환을 빠뜨리면 원이 엉뚱한 곳에 뜬다.
        ///
        /// 반경 주의(중요):
        ///   반경은 반드시 MistShrineUseCase.GetRadius()에서 읽는다. 패널이 자체 값을 들고 있으면
        ///   설정 에셋만 바꿨을 때 "보이는 원"과 "실제 회복 범위"가 조용히 어긋난다.
        /// </summary>
        /// <param name="building">범위를 표시할 MistShrine 건물.</param>
        private void ShowRangeIndicator(BuildingData building)
        {
            if (_rangeIndicator == null || building == null) return;

            // 주입 실패(UseCase null) 시에는 반경을 알 수 없다.
            // 이때 임의의 값으로 원을 그리면 "실제 회복 범위"를 잘못 알려 주는 셈이라 오히려 해롭다.
            // → 원을 그리지 않고 확실히 숨긴 뒤, 배선 문제를 알 수 있도록 경고만 남긴다.
            if (_mistShrine == null)
            {
                _rangeIndicator.Hide();
                // [개발] Warn + 개발.
                //   의존성 주입은 GameBootstrapper 의 배선이 결정하므로, null 이면 코드/씬 설정 오류다
                //   (1.3 원칙 3 단서). 모든 기기에 같은 배선이 나가 축 B ① 이 "아니오" → 개발.
                //   축 A: 원을 그리지 않고 확실히 숨기는 대체 경로로 계속 진행된다 → Warn.
                GameLog.Dev.Warn("UI", nameof(MistShrinePanelUI),
                                 "MistShrineUseCase 미주입 — 회복 범위 원을 표시할 수 없다. " +
                                 "GameBootstrapper 의 패널 초기화 배선을 확인해야 한다",
                                 "Field=_mistShrine");
                return;
            }

            Vector3 domainPos = HexMetrics.HexToWorld(building.Position);
            Vector3 viewPos = ViewConverter.ToView(domainPos);
            _rangeIndicator.Show(viewPos, _mistShrine.GetRadius());
        }

        // ====================================================================
        // 매 프레임 — 롱프레스 판정 + 쿨다운/자동 표시 갱신
        // ====================================================================

        private void Update()
        {
            // 롱프레스 판정: 누른 채로 0.5초가 지나면 자동 모드 토글(손을 떼기 전에 발화한다).
            //   Time.unscaledTime을 쓰는 이유는 게임이 일시정지(timeScale=0)여도 UI 조작은 살아 있어야 하기 때문이다.
            if (_isPointerDown && !_longPressTriggered
                && (Time.unscaledTime - _pointerDownTime >= LongPressThreshold))
            {
                _longPressTriggered = true;
                HandleToggleAuto();
            }

            // 창이 열려 있는 동안 공격받거나 회복하면 체력 숫자와 색이 따라 바뀐다.
            if (IsOpen) RefreshHpText(_hpText);

            if (!IsOpen || _currentBuilding == null || _mistShrine == null) return;

            int id = _currentBuilding.Id;

            // 쿨다운 표시(UI 규칙 7) — 남은 시간이 0이면 컴포넌트가 알아서 숨긴다.
            _useCooldownOverlay?.SetCooldown(
                _mistShrine.GetCooldownRemaining(id),
                _mistShrine.GetCooldownTotal(id));
            if (_useHint != null) _useHint.color = _mistShrine.IsOnCooldown(id) ? UseHintWaiting : UseHintReady;

            // 자동 모드 표시(UI 규칙 6·14) — 멀티에서는 서버 브로드캐스트로 상태가 바뀔 수 있으므로 매 프레임 반영한다.
            ApplyAutoBorder(_mistShrine.GetAutoMode(id));
        }

        /// <summary>
        /// 자동 모드 테두리 오버레이 표시를 갱신한다. 표시 제어 경로는 이 메서드 하나뿐이다(UI 규칙 14).
        /// </summary>
        /// <param name="isAuto">자동 모드가 켜져 있는지 여부.</param>
        private void ApplyAutoBorder(bool isAuto)
        {
            if (_autoBorderCanvasGroup == null) return;
            _autoBorderCanvasGroup.alpha = isAuto ? 1f : 0f;
        }

        // ====================================================================
        // 입력 처리(탭 / 롱프레스 — UI 규칙 5)
        // ====================================================================

        /// <summary> 사용 버튼을 누른 순간. 롱프레스 판정을 위한 타이머를 시작한다. </summary>
        private void OnUsePointerDown()
        {
            _pointerDownTime = Time.unscaledTime;
            _isPointerDown = true;
            _longPressTriggered = false;
        }

        /// <summary> 사용 버튼에서 손을 뗀 순간. 롱프레스가 이미 발화했으면 탭으로 치지 않는다. </summary>
        private void OnUsePointerUp()
        {
            if (!_isPointerDown) return;
            _isPointerDown = false;
            if (!_longPressTriggered) HandleTap();
        }

        /// <summary>
        /// 짧은 탭 처리.
        ///   · 자동 모드가 켜져 있으면 → 자동 모드를 끄기만 하고 시전하지 않는다(규칙 5).
        ///   · 쿨다운 중이면 → 아무 일도 하지 않는다. 멀티에서 요청을 보내도 서버가 쿨다운을
        ///     다시 검증해 거부하므로(물안개 힐 시스템의 서버 권위 규칙 · 시전 UseCase 안의 재검증)
        ///     여기서 미리 막는 것은 헛된 왕복을 줄이는 것뿐이다.
        ///   · 그 외 → 수동 시전 1회.
        /// </summary>
        private void HandleTap()
        {
            if (_currentBuilding == null || _mistShrine == null) return;
            int id = _currentBuilding.Id;

            // 자동 모드 중 탭 = 자동 해제(생산 패널의 동일 분기와 같은 형태).
            if (_mistShrine.GetAutoMode(id))
            {
                HandleToggleAuto();
                return;
            }

            // 쿨다운 중에는 시전하지 않는다. (전용 토스트 문구가 아직 없어 조용히 무시한다 —
            //  남은 시간은 버튼 위 쿨다운 오버레이 숫자로 이미 보이고 있다.)
            // [진단 MIST-DIAG] 바로 아래 줄이 탭을 버릴 때(쿨다운 중)만 UseInput Action=IgnoredCooldown 1줄 — 조건을 읽기만 한다.
            DiagUseInputIfCooldown(id);
            if (_mistShrine.IsOnCooldown(id)) return;

            HandleActivate();
        }

        /// <summary>
        /// 실제 시전 요청을 보낸다. 멀티는 서버 RPC로 중계하고, 싱글은 UseCase를 직접 호출한다(서버 권위).
        /// </summary>
        private void HandleActivate()
        {
            if (_currentBuilding == null) return;

            // [진단 MIST-DIAG] 시전 입력 1회 = UseInput Action=Cast 1줄(Path=Rpc|Direct — 아래 분기와 같은 조건을 읽기만 한다).
            DiagUseInput("Cast");

            if (_networkMistShrine != null && NetworkContext.IsNetworkActive)
                _networkMistShrine.RequestActivate(_currentBuilding.Id, _currentBuilding.Team);
            else
                _mistShrine?.Activate(_currentBuilding.Id);
        }

        /// <summary>
        /// 자동 모드를 토글한다. 멀티는 서버가 상태를 바꾸고 양 클라에 브로드캐스트하므로 여기서 로컬 변경을 하지 않는다.
        /// </summary>
        private void HandleToggleAuto()
        {
            if (_currentBuilding == null) return;

            // [진단 MIST-DIAG] 자동 토글 입력 1회 = UseInput Action=ToggleAuto 1줄(LocalAuto = 누르기 전 로컬 상태).
            DiagUseInput("ToggleAuto");

            if (_networkMistShrine != null && NetworkContext.IsNetworkActive)
            {
                _networkMistShrine.RequestToggleAuto(_currentBuilding.Id, _currentBuilding.Team);
            }
            else
            {
                bool on = _mistShrine?.ToggleAutoMode(_currentBuilding.Id) ?? false;
                // 싱글은 즉시 반영(멀티는 브로드캐스트 수신 후 Update가 반영한다).
                ApplyAutoBorder(on);
            }
        }
        // ====================================================================
        // [진단 MIST-DIAG] MistShrine 멀티 검증용 개발 진단 로그 (Diag=MistShrine, DiagRev=4 — 개발 축)
        //   2026-11-24 task `_Tasks/2026-11-24/11_28_mistshrine-multi-diag` Plan 2절 — 「누른 쪽」 입력 1회당 1줄(UseInput).
        //   Input=Tap|LongPress, Action=Cast|ToggleAuto|IgnoredCooldown, Path=Rpc(서버 요청)|Direct(UseCase 직접 — 싱글).
        //   ⚠️ 멀티 Client인데 Path=Direct면 네트워크 컨트롤러 배선이 빠진 것이다(시전이 조용히 막힌다 — CastResult RejectClientGuard와 같이 본다).
        //   모든 메서드에 [Conditional] 두 개 → 릴리스에서는 호출 · 문자열 조립이 통째로 사라진다(LogRules 1.7). 상태는 읽기만 한다.
        //   2026-12-10 추가: 패널을 열 때 1줄(PanelShow) — 사용 버튼 아이콘 확인용(UseIcon · UseIconEnabled).
        //     task `_Tasks/2026-12-10/08_49_mist-shrine-icon` Plan 7절(사용자 결정 U-2 A안).
        //   2026-12-10 같은 날 후속: PanelShow 에 자동 모드 테두리 키 3개(BorderShared · BorderInset · BorderRadius)를 덧붙였다
        //     (같은 task Plan 15절 — 자동 시전 테두리가 버튼 맨 바깥을 돌던 버그).
        //   DiagRev 는 이 파일의 모든 [MIST-DIAG] 줄(PanelShow · UseInput)이 같은 값 4 를 쓴다.
        //     규약(MistShrineUseCase 의 MIST-DIAG 머리 주석): [MIST-DIAG] 줄을 쓰는 4개 파일이 DiagRev 를 함께 올린다 —
        //     한 경기 로그에서 어느 줄을 보더라도 「이 수정이 들어간 빌드인지」를 가를 수 있게.
        //     이날 처음에는 PanelShow 만 3(아이콘) → 4(테두리)로 따로 올리고 UseInput 등은 2 로 두었으나,
        //     규약대로 4개 파일 모두 4 로 맞췄다(3 은 PanelShow 단독 회차로 이미 쓰여 건너뜀 — 이력은 MistShrineUseCase 주석).
        // ====================================================================

        /// <summary>
        /// 진단 로그 — 패널을 열 때 한 번, 사용 버튼 아이콘 Image 에 그림(스프라이트)이 들어 있는지와
        /// Image 가 실제로 켜져 있는지를 남긴다. 검색어 <c>[MIST-DIAG] PanelShow</c>.
        /// 정상: <c>UseIcon=ui_icon_mistshrine, UseIconEnabled=True</c>.
        /// 자동 모드 테두리(DiagRev=4 줄부터 있는 키):<c>BorderShared=True</c> 이고 <c>BorderInset</c> · <c>BorderRadius</c> 가
        /// 생산 패널 Inspector 의 테두리 여백 · 둥글기와 같으면 정상이다. <c>BorderShared=False</c> 면 생산 패널 복사본을 못 받아
        /// 공용 머티리얼(셰이더 기본 여백)로 그려지는 것 — 테두리가 버튼 맨 바깥을 돈다.
        /// 단, 로그는 값만 보여 줄 뿐 화면에서 선이 어디에 그려졌는지는 보여 주지 못한다(그건 눈으로 본다).
        /// 에디터 · 개발 빌드에서만 호출되고, 릴리스에서는 문자열 조립까지 통째로 사라진다(LogRules 1.7).
        /// </summary>
        /// <param name="building">지금 연 MistShrine 건물(없으면 BuildingId=-1 · Team=None 으로 적는다).</param>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DiagPanelShow(BuildingData building)
        {
            try
            {
                // 아이콘 이름 — Image 에 들어 있는 스프라이트 이름. Image 가 미배선이거나 그림이 비어 있으면 None.
                //   값에 쉼표가 들어가면 key=value 구분이 깨지므로 쉼표만 다른 글자로 바꾼다(LogRules 1.4).
                Sprite icon = _useIcon != null ? _useIcon.sprite : null;
                string iconName = icon != null ? icon.name.Replace(',', '/') : "None";

                // 켜짐 여부 — 「켜야 한다」를 다시 계산하지 않고 Image 컴포넌트에 실제로 적용된 enabled 값을 읽는다
                //   (씬 설정이 잘못됐을 때 로그가 그 틀림을 그대로 드러내게 — 스킬 패널 SlotIcons 의 IconShown 과 같은 방식).
                //   미배선이면 화면에 그림이 없으므로 False.
                bool iconEnabled = _useIcon != null && _useIcon.enabled;

                // 자동 모드 테두리 — 「넣었어야 할 값」을 다시 계산하지 않고, 오버레이 Image 가 지금 실제로 쓰는 머티리얼에서 값을 읽는다.
                //   (Image.material 읽기는 렌더러와 달리 복사본을 새로 만들지 않으므로 상태를 바꾸지 않는다.)
                //   BorderShared = 그 머티리얼이 생산 패널에서 빌린 복사본과 같은 물체인가. 오버레이 미배선이면 False · 값은 -1.
                Material borderMat = _autoBorderOverlay != null ? _autoBorderOverlay.material : null;
                bool borderShared = borderMat != null && ReferenceEquals(borderMat, _borrowedAutoBorderMaterial);
                float borderInset = borderMat != null && borderMat.HasProperty("_Inset") ? borderMat.GetFloat("_Inset") : -1f;
                float borderRadius = borderMat != null && borderMat.HasProperty("_Radius") ? borderMat.GetFloat("_Radius") : -1f;

                string role = !NetworkContext.IsNetworkActive ? "Single" : (NetworkContext.IsNetworkServer ? "Host" : "Client");
                GameLog.Dev.Info("UI", nameof(MistShrinePanelUI), "[MIST-DIAG] PanelShow",
                    System.FormattableString.Invariant(
                        $"Diag=MistShrine, DiagRev=4, Event=PanelShow, Role={role}, BuildingId={building?.Id ?? -1}, Team={building?.Team.ToString() ?? "None"}, UseIcon={iconName}, UseIconEnabled={iconEnabled}, BorderShared={borderShared}, BorderInset={borderInset:0.###}, BorderRadius={borderRadius:0.###}"));
            }
            catch (System.Exception)
            {
                // 진단 로그가 게임 동작을 막으면 안 되므로 예외는 삼킨다(같은 파일 DiagUseInput 과 같은 방식).
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DiagUseInputIfCooldown(int buildingId)
        {
            if (_mistShrine != null && _mistShrine.IsOnCooldown(buildingId)) DiagUseInput("IgnoredCooldown");
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void DiagUseInput(string action)
        {
            try
            {
                if (_currentBuilding == null) return;
                int id = _currentBuilding.Id;
                // 롱프레스 판정(Update)이 HandleToggleAuto를 부르기 직전에 _longPressTriggered를 세운다 → 그 값으로 입력 종류를 가른다.
                string input = _longPressTriggered ? "LongPress" : "Tap";
                string path = (_networkMistShrine != null && NetworkContext.IsNetworkActive) ? "Rpc" : "Direct";
                string role = !NetworkContext.IsNetworkActive ? "Single" : (NetworkContext.IsNetworkServer ? "Host" : "Client");
                int cdMs = _mistShrine != null ? Mathf.RoundToInt(_mistShrine.GetCooldownRemaining(id) * 1000f) : -1;
                bool auto = _mistShrine != null && _mistShrine.GetAutoMode(id);
                GameLog.Dev.Info("UI", nameof(MistShrinePanelUI), "[MIST-DIAG] UseInput",
                    System.FormattableString.Invariant(
                        $"Diag=MistShrine, DiagRev=4, Event=UseInput, Role={role}, BuildingId={id}, Team={_currentBuilding.Team}, Input={input}, Action={action}, Path={path}, LocalCdMs={cdMs}, LocalAuto={auto}"));
            }
            catch (System.Exception)
            {
            }
        }
    }
}
