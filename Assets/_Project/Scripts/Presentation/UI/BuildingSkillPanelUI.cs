// ============================================================================
// BuildingSkillPanelUI.cs
// 스킬 건물(FlightFacility / MagicSpirit / WillowShrine) 클릭 시 표시되는 전용 스킬 패널.
//
// 왜 전용 패널인가(안 B 확정):
//   스킬 건물은 동적 슬롯(종족 로드아웃)·쿨다운 오버레이·지점 조준 연동이 많아, 범용 액션 패널을
//   확장하기보다 전용 패널을 신설하는 편이 응집도·완성도에서 유리하다(절대규칙 7).
//   공통 요소(헤더/닫기/철거/환불/생명주기/IGameUI)는 BuildingPanelBase에서 그대로 재사용한다.
//
// 슬롯 배치(규칙 9):
//   슬롯 1~5 = 스킬 버튼(종족 로드아웃, 최대 5). 슬롯 6 = 철거(베이스 _demolishButton, 고정). 7~9 예약.
//   로드아웃이 5개 미만이면 앞 슬롯부터 채우고 남는 스킬 슬롯은 숨긴다(CanvasGroup alpha).
//
// 발동 흐름:
//   - 지점 지정 스킬(타입 A·B): 스킬 버튼 PointerDown → SkillAimController.BeginAim(조준) →
//     손을 떼면 콜백으로 좌표 확정 → (싱글) SkillActivationUseCase.Activate / (멀티) INetworkSkillController.
//   - 즉시 발동 스킬(타입 C): 버튼 탭 즉시 발동(좌표 없음 = 조준 단계를 건너뛴다).
//     전역 상태변경을 처리하는 실행기도 실행기 조회 테이블에 등록돼 있으므로 그대로 발동된다.
//
// 쿨다운 표시(규칙 3·10):
//   패널이 열려 있는 동안 매 프레임 SkillActivationUseCase에서 남은 쿨다운을 읽어 모든 스킬 슬롯 위
//   오버레이(radial + 숫자)를 갱신한다. 글로벌 쿨다운이므로 슬롯 1~5 전부에 동일 표시.
//
// Presentation 레이어 — Unity MonoBehaviour 의존.
// ============================================================================

using System.Collections.Generic;
using TMPro;                       // 테스트용 임시 라벨(TMP_Text) — 정식 아이콘 도입 시 제거.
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
    /// 스킬 건물 전용 패널. 종족 로드아웃으로 슬롯 1~5를 동적으로 채우고, 조준/발동/쿨다운을 연동한다.
    /// </summary>
    public sealed class BuildingSkillPanelUI : BuildingPanelBase
    {
        // ====================================================================
        // 직렬화 필드(Inspector 연결)
        // ====================================================================

        [Header("스킬 슬롯(1~5)")]
        [Tooltip("스킬 버튼 5개(슬롯 1~5). 배열 순서 = 슬롯 번호(0-based).")]
        [SerializeField] private List<Button> _skillSlotButtons = new List<Button>(5);

        [Tooltip("각 스킬 슬롯의 아이콘 Image(버튼과 1:1). SkillData.Icon으로 갱신. 비어도 동작한다.")]
        [SerializeField] private List<Image> _skillSlotIcons = new List<Image>(5);

        [Tooltip("각 스킬 슬롯의 쿨다운 오버레이(버튼과 1:1). 글로벌 쿨다운을 표시.")]
        [SerializeField] private List<SkillCooldownOverlay> _skillSlotOverlays = new List<SkillCooldownOverlay>(5);

        // ⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 제거.
        //   플레이스홀더 아이콘(빈 이미지)은 어떤 스킬인지 구분이 안 되므로, 각 슬롯 위에
        //   스킬 종류 이름(폭탄/빙결/버프/둔화/회복 등)을 텍스트로 표시해 실기 테스트를 돕는다.
        //   데이터 모델(SkillData/SkillDefinition)은 건드리지 않고, OnShow에서 메커니즘·상태종류로
        //   이름을 파생해 세팅한다(문자열 하드코딩 — 테스트 후 제거하기 쉽도록).
        //   *(2026-11-11 변경 — 이제는 스킬 자산의 「스킬 이름」 칸을 먼저 띄우고, 비어 있을 때만 위의 파생 이름을
        //    쓴다. 자세한 이유는 OnShow의 라벨 설정 부분과 ResolveSlotLabel 주석 참조.)*
        [Header("테스트용 임시 라벨(슬롯 1~5) — 정식 아이콘 도입 시 제거")]
        [Tooltip("각 스킬 슬롯 위 스킬 종류 텍스트(테스트용). 슬롯 버튼과 1:1. 비어도 동작한다.")]
        [SerializeField] private List<TMP_Text> _skillSlotLabels = new List<TMP_Text>(5);

        // ====================================================================
        // 의존성(Initialize 주입)
        // ====================================================================

        private SkillActivationUseCase _skillActivation;
        private ISkillDataProvider _dataProvider;
        private SkillAimController _skillAimController;
        // 멀티플레이에서 발동 요청을 서버로 중계(싱글은 null).
        private INetworkSkillController _networkSkillController;

        // 현재 표시 중인 건물의 종족 로드아웃(OnShow에서 캐시).
        private IReadOnlyList<SkillData> _currentLoadout;

        // 슬롯 버튼 CanvasGroup 캐시(레이아웃 자리를 보존하는 숨김 — 액션 패널과 동일 패턴).
        private List<CanvasGroup> _slotCanvasGroups;

        private bool _eventsWired;

        // ====================================================================
        // 초기화
        // ====================================================================

        /// <summary>
        /// 의존성 주입. GameBootstrapper에서 호출한다.
        /// </summary>
        /// <param name="buildingPlacement">건물 도메인 상태 제어(철거) UseCase.</param>
        /// <param name="resource">자원(골드) UseCase.</param>
        /// <param name="networkBuildingController">멀티플레이 철거 중계 컨트롤러(싱글은 null).</param>
        /// <param name="skillActivation">스킬 발동/쿨다운 UseCase.</param>
        /// <param name="dataProvider">종족별 스킬 로드아웃 제공자.</param>
        /// <param name="skillAimController">지점 조준 컨트롤러.</param>
        /// <param name="networkSkillController">멀티플레이 발동 중계 컨트롤러(싱글은 null).</param>
        public void Initialize(
            BuildingPlacementUseCase buildingPlacement,
            ResourceUseCase resource,
            NetworkBuildingController networkBuildingController,
            SkillActivationUseCase skillActivation,
            ISkillDataProvider dataProvider,
            SkillAimController skillAimController,
            INetworkSkillController networkSkillController = null)
        {
            // 베이스(헤더/닫기/철거/환불) 의존성·버튼 이벤트 연결.
            InitializeBase(buildingPlacement, resource, networkBuildingController);

            _skillActivation = skillActivation;
            _dataProvider = dataProvider;
            _skillAimController = skillAimController;
            _networkSkillController = networkSkillController;

            BuildSlotCanvasGroups();
            WireSkillButtons();
        }

        /// <summary>
        /// 스킬 슬롯 버튼별 CanvasGroup을 캐시한다(없으면 자동 부착, 초기 alpha=0).
        /// SetActive(false)는 슬롯을 레이아웃 그룹의 배치 계산에서 빼 정렬을 깨므로 CanvasGroup alpha로 숨긴다(액션 패널과 동일 이유).
        /// </summary>
        private void BuildSlotCanvasGroups()
        {
            _slotCanvasGroups = new List<CanvasGroup>(_skillSlotButtons.Count);
            for (int i = 0; i < _skillSlotButtons.Count; i++)
            {
                Button button = _skillSlotButtons[i];
                if (button == null) { _slotCanvasGroups.Add(null); continue; }

                if (!button.TryGetComponent(out CanvasGroup cg))
                    cg = button.gameObject.AddComponent<CanvasGroup>();

                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                _slotCanvasGroups.Add(cg);
            }
        }

        /// <summary>
        /// 각 스킬 슬롯 버튼에 PointerDown 이벤트를 1회 연결한다(중복 방지).
        /// PointerDown 시점의 슬롯 인덱스로 조준/발동을 시작한다(생산 버튼 EventTrigger 패턴과 동일).
        /// </summary>
        private void WireSkillButtons()
        {
            if (_eventsWired) return;
            _eventsWired = true;

            for (int i = 0; i < _skillSlotButtons.Count; i++)
            {
                Button button = _skillSlotButtons[i];
                if (button == null) continue;

                int slotIndex = i; // 클로저 캡처용 지역 복사.
                var trigger = button.gameObject.GetComponent<EventTrigger>()
                              ?? button.gameObject.AddComponent<EventTrigger>();

                var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                down.callback.AddListener(_ => OnSkillPointerDown(slotIndex));
                trigger.triggers.Add(down);

                // 스킬은 조준/발동을 PointerDown에서 시작하므로 onClick은 사용하지 않는다.
                button.onClick.RemoveAllListeners();
            }
        }

        // ====================================================================
        // Show 훅 — 슬롯 동적 채움
        // ====================================================================

        /// <summary>
        /// 베이스 Show()가 헤더/환불을 갱신한 뒤 호출하는 자식 훅.
        /// 건물 종족의 로드아웃으로 슬롯 1~5의 아이콘을 채우고, 스킬 수만큼만 슬롯을 표시한다.
        /// </summary>
        /// <param name="building">표시 대상 스킬 건물.</param>
        protected override void OnShow(BuildingData building)
        {
            _currentLoadout = null;

            // 종족 키 분기(규칙 1·6): 건물 팀 → 종족 → 로드아웃.
            RaceId race = (building.Team == TeamId.Blue)
                ? GameRaceContext.BlueRace
                : GameRaceContext.RedRace;

            if (_dataProvider != null)
                _currentLoadout = _dataProvider.GetLoadout(race);

            int skillCount = _currentLoadout?.Count ?? 0;

            // 슬롯 채움: 스킬이 있는 슬롯만 아이콘 설정 + 표시, 나머지는 숨김.
            for (int i = 0; i < _skillSlotButtons.Count; i++)
            {
                bool hasSkill = i < skillCount;

                // 이 슬롯 스킬의 아이콘(스킬이 없거나 자산의 아이콘 칸이 비어 있으면 null).
                //   *(2026-12-02 — 스킬 아이콘 Task 3-2: 예전에는 아래 if 안에서만 구했다. 이름 글자를 켤지 정할 때도
                //    같은 값을 써야 해서 반복 맨 앞으로 옮겼다 — 「아이콘이 있나」 판단을 한 곳에서 하기 위해서다.)*
                Sprite icon = hasSkill ? _currentLoadout[i].Icon : null;

                // 아이콘 설정.
                if (i < _skillSlotIcons.Count && _skillSlotIcons[i] != null)
                {
                    // Sprite icon = hasSkill ? _currentLoadout[i].Icon : null; // ← 2026-12-02 위로 옮김(같은 식).
                    _skillSlotIcons[i].sprite = icon;
                    _skillSlotIcons[i].enabled = icon != null;
                }

                // 슬롯 표시/숨김(CanvasGroup).
                if (_slotCanvasGroups != null && i < _slotCanvasGroups.Count && _slotCanvasGroups[i] != null)
                {
                    CanvasGroup cg = _slotCanvasGroups[i];
                    cg.alpha = hasSkill ? 1f : 0f;
                    cg.interactable = hasSkill;
                    cg.blocksRaycasts = hasSkill;
                }

                // 오버레이는 매 프레임 Update에서 갱신되므로 여기서는 초기 상태만 정리.
                if (i < _skillSlotOverlays.Count && _skillSlotOverlays[i] != null)
                    _skillSlotOverlays[i].Hide();

                // ⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 제거.
                //   스킬이 있는 슬롯에만 글자를 표시하고, 빈 슬롯은 비운다.
                //   *(2026-12-02 — 스킬 아이콘 Task 3-2: 이제는 「스킬이 있고 아이콘이 없는」 슬롯에만 글자를 켠다.
                //    아이콘이 생긴 뒤에도 이 글자는 아이콘 없는 스킬의 대체 표시로 남는다.)*
                if (_skillSlotLabels != null && i < _skillSlotLabels.Count && _skillSlotLabels[i] != null)
                {
                    // ── 2026-11-11 변경(지속 구역 Task 단위 ⑥ — 사용자 요청 「스킬이름에 맞게 텍스트도 변경」) ──
                    //   예전: 실행 방식(폭탄 · 장판 · 버프 · 둔화 …)으로 지은 글자를 그대로 띄웠다.
                    //         그래서 같은 「버프」가 여러 칸에 떠, 테스트 때 어느 버튼이 숲의 순풍이고
                    //         어느 버튼이 수액 늪인지 알 수 없었다.
                    //   지금: 스킬 자산(SkillDefinition)에 적힌 「스킬 이름」 칸을 먼저 쓰고,
                    //         그 칸이 비어 있을 때만 예전 글자(DeriveSkillLabel)로 돌아간다(ResolveSlotLabel).
                    _skillSlotLabels[i].text = hasSkill ? ResolveSlotLabel(_currentLoadout[i], out _) : string.Empty;

                    // ── 2026-12-02 비활성화(스킬 아이콘 Task — 사용자 결정 U-4 L2) ──
                    //   예전: 스킬이 있는 슬롯이면 무조건 이름 글자를 켰다(아이콘이 없던 시절의 유일한 구분 수단).
                    //   지금: 아이콘이 들어간 슬롯은 그림만으로 구분되므로 글자를 숨기고, 아이콘이 없는 슬롯만
                    //         지금처럼 이름 글자를 보여 준다(아이콘이 없을 때의 대체 표시).
                    //         아이콘이 하나도 없으면 결과가 옛 줄과 똑같다(hasSkill && true).
                    //   글자 「내용」(위 줄)은 그대로 정해 둔다 — 진단 로그의 S{n}Label 이 계속 이름을 보여 주게 하려고.
                    //   최종 삭제는 사용자 테스트 통과 뒤(WORKFLOW [4] 「기존 로직 제거 규칙」).
                    //   Task: Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 최상단 표 · 3-2절.
                    // _skillSlotLabels[i].enabled = hasSkill;
                    _skillSlotLabels[i].enabled = hasSkill && icon == null;
                }
            }

            // 진단 로그 1줄 — 패널을 열 때마다 슬롯별 글자와 그 글자의 출처(이름 칸 / 예전 글자)를 남긴다.
            //   개발 빌드 · 에디터에서만 호출된다(릴리스에서는 호출 자체가 사라진다 — 아래 메서드의 Conditional).
            LogSlotLabels(building, race);
        }

        // 슬롯 글자의 출처를 로그에 적을 때 쓰는 낱말(코드 · 로그에서 같은 값을 쓰도록 상수로 둔다).
        //   Name     = 스킬 자산의 「스킬 이름」 칸을 그대로 띄웠다.
        //   Fallback = 이름 칸이 비어 있어 예전 임시 글자(DeriveSkillLabel)를 띄웠다.
        //   Empty    = 그 슬롯에 스킬이 없다(버튼이 숨겨져 글자도 비운다).
        private const string LabelSourceName = "Name";
        private const string LabelSourceFallback = "Fallback";
        private const string LabelSourceEmpty = "Empty";

        /// <summary>
        /// ⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 함께 정리.
        /// 슬롯 버튼에 띄울 글자를 정한다. 스킬 자산의 「스킬 이름」(SkillData.DisplayName)이 있으면 그것을,
        /// 비어 있거나 공백뿐이면 예전 임시 글자(DeriveSkillLabel — 실행 방식으로 지은 이름)를 돌려준다.
        /// </summary>
        /// <param name="skill">글자를 정할 스킬 값 객체(null이면 빈 문자열).</param>
        /// <param name="source">글자의 출처 — Name / Fallback / Empty 중 하나(진단 로그용).</param>
        /// <returns>슬롯 버튼에 표시할 글자.</returns>
        private static string ResolveSlotLabel(SkillData skill, out string source)
        {
            if (skill == null)
            {
                source = LabelSourceEmpty;
                return string.Empty;
            }

            // 이름 칸이 채워져 있으면 그대로 쓴다. 앞뒤 공백만 있는 값은 「비어 있음」으로 본다
            //   (Inspector에서 실수로 띄어쓰기만 넣은 경우 버튼이 빈칸처럼 보이는 것을 막는다).
            //   SkillData는 null 이름을 빈 문자열로 바꿔 두지만, 혹시 몰라 null도 함께 확인한다.
            string name = skill.DisplayName;
            if (!string.IsNullOrWhiteSpace(name))
            {
                source = LabelSourceName;
                return name.Trim();
            }

            source = LabelSourceFallback;
            return DeriveSkillLabel(skill);
        }

        /// <summary>
        /// 진단 로그 — 패널을 열 때 한 번, 슬롯 1~5 각각의 글자 · 출처 · 사용 가능 여부를 남긴다.
        /// DiagRev 2(2026-12-02 스킬 아이콘 Task)부터 슬롯별 아이콘 이름(S{n}Icon)과 이름 글자 표시 여부(S{n}LabelShown),
        /// 그 합계(IconCount · LabelShownCount)도 함께 남긴다.
        /// 검색어 <c>[SKILL-PANEL]</c>. 슬롯 수와 키 구성은 매번 같다(빈 슬롯도 Src=Empty로 적는다 — LogRules 1.4).
        /// 에디터 · 개발 빌드에서만 호출되고, 릴리스에서는 문자열 조립까지 통째로 사라진다(LogRules 1.7).
        /// </summary>
        /// <param name="building">지금 연 스킬 건물.</param>
        /// <param name="race">그 건물 팀의 종족(로드아웃을 고른 키).</param>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogSlotLabels(BuildingData building, RaceId race)
        {
            int skillCount = _currentLoadout?.Count ?? 0;
            int nameCount = 0;
            int fallbackCount = 0;
            // [2026-12-02 스킬 아이콘 Task — Plan 6절, DiagRev 2] 아이콘이 들어 있는 스킬 슬롯 수와
            //   이름 글자가 실제로 켜진 슬롯 수. 「아이콘이 있으면 글자가 숨는다」(3-2)를 로그만으로 판정하기 위한 값이다.
            int iconCount = 0;
            int labelShownCount = 0;
            var sb = new System.Text.StringBuilder(384);

            for (int i = 0; i < _skillSlotButtons.Count; i++)
            {
                SkillData skill = i < skillCount ? _currentLoadout[i] : null;
                string label = ResolveSlotLabel(skill, out string source);
                if (source == LabelSourceName) nameCount++;
                else if (source == LabelSourceFallback) fallbackCount++;

                // 아이콘 — 스킬 자산의 아이콘 칸에 들어 있는 스프라이트 이름(없으면 None).
                //   화면의 아이콘 Image 는 OnShow 가 같은 값(icon != null)으로 켜고 끄므로, 이 값이 None 이 아니면 켜진 것이다.
                Sprite icon = skill != null ? skill.Icon : null;
                if (icon != null) iconCount++;
                string iconName = icon != null ? icon.name.Replace(',', '/') : "None";

                // 이름 글자 표시 여부 — 「켜기로 한 값」을 다시 계산하지 않고, 글자 컴포넌트에 실제로 적용된 enabled 값을 읽는다
                //   (OnShow 의 판단이 틀렸을 때 로그가 그 틀림을 그대로 드러내게 하려는 것이다). 글자 컴포넌트가
                //   연결돼 있지 않은 슬롯은 화면에 글자가 없으므로 False 로 적는다.
                bool labelShown = _skillSlotLabels != null && i < _skillSlotLabels.Count
                                  && _skillSlotLabels[i] != null && _skillSlotLabels[i].enabled;
                if (labelShown) labelShownCount++;

                // 슬롯 번호는 사람이 보는 번호(1부터)로 적는다. 값에 쉼표가 들어가면 key=value 구분이 깨지므로
                //   스킬 이름 쪽 쉼표만 다른 글자로 바꾼다(현재 15개 이름에는 쉼표가 없다).
                int slotNo = i + 1;
                string safeLabel = string.IsNullOrEmpty(label) ? "None" : label.Replace(',', '/');
                bool available = skill != null && skill.IsAvailable;
                sb.Append(", S").Append(slotNo).Append("Label=").Append(safeLabel)
                  .Append(", S").Append(slotNo).Append("Src=").Append(source)
                  .Append(", S").Append(slotNo).Append("Avail=").Append(available ? "True" : "False")
                  // [DiagRev 2] 슬롯마다 아이콘 이름과 이름 글자 표시 여부(빈 슬롯도 None / False 로 적어 키 구성을 매번 같게 둔다).
                  .Append(", S").Append(slotNo).Append("Icon=").Append(iconName)
                  .Append(", S").Append(slotNo).Append("LabelShown=").Append(labelShown ? "True" : "False");
            }

            string role = !NetworkContext.IsNetworkActive ? "Single"
                        : (NetworkContext.IsNetworkServer ? "Host" : "Client");

            // ── 2026-12-02 DiagRev 1 → 2(스킬 아이콘 Task — Plan 6절) ──
            //   앞부분에 IconCount · LabelShownCount 를 더하고 회차 키를 2로 올렸다(이전 회차 로그와 섞이지 않게).
            //   옛 앞부분(기록용):
            //   $"Diag=SkillPanel, DiagRev=1, Event=SlotLabels, Role={role}, BuildingId={building?.Id ?? -1}, Team={building?.Team.ToString() ?? "None"}, Race={race}, SkillCount={skillCount}, NameCount={nameCount}, FallbackCount={fallbackCount}"
            GameLog.Dev.Info("Skill", nameof(BuildingSkillPanelUI), "[SKILL-PANEL] SlotLabels",
                System.FormattableString.Invariant(
                    $"Diag=SkillPanel, DiagRev=2, Event=SlotLabels, Role={role}, BuildingId={building?.Id ?? -1}, Team={building?.Team.ToString() ?? "None"}, Race={race}, SkillCount={skillCount}, NameCount={nameCount}, FallbackCount={fallbackCount}, IconCount={iconCount}, LabelShownCount={labelShownCount}")
                + sb.ToString());
        }

        /// <summary>
        /// ⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 제거.
        /// 스킬의 메커니즘(A/B/C)과 상태 종류로부터 사람이 읽을 이름을 파생한다(데이터 모델 변경 없음).
        /// 문자열은 전부 하드코딩 — 테스트 후 이 메서드째로 지우면 된다.
        /// </summary>
        /// <param name="skill">라벨을 만들 스킬 값 객체.</param>
        /// <returns>슬롯 버튼에 표시할 한글 스킬 이름(알 수 없으면 "?").</returns>
        private static string DeriveSkillLabel(SkillData skill)
        {
            if (skill == null) return string.Empty;

            switch (skill.Mechanic)
            {
                case SkillMechanicType.InstantAreaDamage: return "폭탄"; // 타입 A
                case SkillMechanicType.AreaDotDamage:     return "장판"; // 타입 B
                case SkillMechanicType.GlobalStatusChange:
                    // 타입 C — 상태 종류(정수 코드)를 StatusEffectKind로 해석해 분기.
                    switch ((StatusEffectKind)skill.StatusKind)
                    {
                        case StatusEffectKind.AttackPowerMul: return "버프";
                        case StatusEffectKind.MoveSpeedMul:   return "둔화";
                        case StatusEffectKind.Freeze:         return "빙결";
                        case StatusEffectKind.HealOverTime:   return "회복";
                        case StatusEffectKind.AttackDisabled: return "기절"; // 대비(현재 로드아웃엔 없음)
                        default:                              return "상태";
                    }
                default: return "?";
            }
        }

        /// <summary>
        /// 패널이 닫힐 때 진행 중인 조준을 취소해 입력 잠금이 남지 않도록 한다.
        /// </summary>
        protected override void OnBeforeClose()
        {
            _skillAimController?.CancelAim();
        }

        // ====================================================================
        // 매 프레임 — 쿨다운 오버레이 갱신
        // ====================================================================

        private void Update()
        {
            if (!IsOpen || _currentBuilding == null || _skillActivation == null) return;

            int id = _currentBuilding.Id;
            float remaining = _skillActivation.GetCooldownRemaining(id);
            float total = _skillActivation.GetCooldownTotal(id);

            // 글로벌 쿨다운 — 슬롯 1~5 전부에 동일 표시(규칙 3·10). 스킬이 없는 슬롯은 숨김이라 무해.
            int skillCount = _currentLoadout?.Count ?? 0;
            for (int i = 0; i < _skillSlotOverlays.Count; i++)
            {
                SkillCooldownOverlay overlay = _skillSlotOverlays[i];
                if (overlay == null) continue;

                if (i < skillCount)
                    overlay.SetCooldown(remaining, total);
                else
                    overlay.Hide();
            }
        }

        // ====================================================================
        // 발동 흐름
        // ====================================================================

        /// <summary>
        /// 스킬 슬롯 버튼을 누른 순간 호출. 쿨다운 중이면 무시하고, 아니면 조준(지점 지정) 또는
        /// 즉시 발동(타입 C)을 시작한다.
        /// </summary>
        /// <param name="slotIndex">누른 슬롯 번호(0-based).</param>
        private void OnSkillPointerDown(int slotIndex)
        {
            if (_currentBuilding == null || _currentLoadout == null) return;
            if (slotIndex < 0 || slotIndex >= _currentLoadout.Count) return;

            int buildingId = _currentBuilding.Id;

            // 「사용 가능」이 꺼진 스킬(기능 미구현 — 이름만 등록)은 아무 반응 없이 끝낸다
            //   (2026-11-03 추가, 사용자 결정 Q3 — 지원 스킬 Task 커밋 1, 규칙 16·25).
            //   조준 모드에 들어가지 않고, 즉시 발동 요청도 보내지 않는다. 서버 발동(SkillActivationUseCase.Activate)도
            //   같은 값으로 거부하므로 이 가드는 "헛조준 화면"을 막는 화면 쪽 편의 장치다.
            //   쿨다운 가드보다 앞에 둔 이유: 다른 스킬의 쿨다운이 돌고 있을 때 사용 불가 버튼을 누르면
            //   "쿨다운 중" 토스트가 떠서, 쿨다운만 끝나면 쓸 수 있는 스킬처럼 보이기 때문이다.
            //   안내 토스트·「준비 중」 표시 방식은 추후 별도 UI 작업 범위라 여기서는 조용히 return한다.
            //   (null 슬롯 처리는 아래 기존 흐름 그대로 둔다 — 이 가드는 null이 아닌 사용 불가 스킬만 본다.)
            SkillData pressedSkill = _currentLoadout[slotIndex];
            if (pressedSkill != null && !pressedSkill.IsAvailable) return;

            // 글로벌 쿨다운 중이면 발동 불가(규칙 3).
            //   🔴 버튼을 누르는 순간 쿨다운 중의 입력을 막는 것은 이 가드 하나뿐이다(화면 쪽 기준).
            //      버튼 위에 얹히는 쿨다운 오버레이는 포인터를 가로채지 못한다 — 전투 씬에 들어가 있는
            //      오버레이 전부에서 채움 이미지와 남은 초 텍스트가 포인터 판정에서 빠져 있어,
            //      그 안에는 탭이 맞을 그래픽이 하나도 없고 탭은 그대로 아래 버튼까지 내려온다
            //      (실측 근거와 주의사항은 쿨다운 오버레이 컴포넌트 쪽 주석에 적혀 있다).
            //      다만 발동 유스케이스(싱글은 직접 호출, 멀티는 서버가 호출)도 쿨다운을 한 번 더 재검증해
            //      거부하므로, 이 가드를 지워도 쿨다운 자체가 무력화되지는 않는다. 대신 안내 토스트 없이
            //      조준 모드에 들어갔다가 확정 시점에 조용히 무시되는 화면이 된다.
            //   조용히 return하지 않고, 사용자가 왜 안 되는지 알 수 있도록 토스트로 안내한다.
            //   이 가드는 즉시발동/지점지정 진입보다 앞에 있으므로 두 스킬 타입 모두를 커버한다.
            if (_skillActivation != null && _skillActivation.IsOnCooldown(buildingId))
            {
                ToastUI.Show(ToastKey.SkillOnCooldown);
                return;
            }

            SkillData skill = _currentLoadout[slotIndex];
            if (skill == null) return;

            if (skill.AimType == SkillAimType.PointTarget)
            {
                // 지점 지정 — 조준 모드 진입. 조준 중 맵이 보이도록 팝업은 숨긴다(랠리 패턴).
                _popup?.Hide();

                // 공유 BlockingOverlay(패널 열릴 때 표시됨)는 "탭하면 Close" 콜백을 갖는다.
                //   조준 중 맵을 드래그/탭하면 이 오버레이가 먼저 먹어 패널을 닫아버리므로,
                //   조준 진입 시 오버레이를 숨겨 조준 입력이 맵으로 전달되게 한다(조준은 HandleClick이 아니라
                //   SkillAimController가 직접 포인터를 읽는다. 생산 패널의 랠리 조준 진입부도 같은 이유로
                //   오버레이를 내린다 — 오버레이가 탭을 먼저 받으면 Close 가 실행되기 때문이다).
                UIManager.Instance?.HideBlockingOverlay();

                if (_skillAimController != null)
                {
                    // fallback = 시전 건물 위치(화면 중앙이 맵 밖일 때 조준 원 기본 위치).
                    //   조준은 연속 도메인 월드 좌표로 다루므로, 건물 타일(HexCoord)을 도메인 월드로 변환해 넘긴다.
                    Vector3 fallbackDomain = HexMetrics.HexToWorld(_currentBuilding.Position);
                    if (skill.Mechanic == SkillMechanicType.LineStrike)
                    {
                        // [2026-11-17 공습 Task L-3] 공습(직선 연속 폭격)은 직선 조준으로 들어간다 — 누른 자리 = 시작점,
                        //   끈 쪽 = 방향, 최소 드래그 미만이면 발사하지 않음(U-2~U-10). 직선 길이 · 폭은 스킬 데이터 값으로 그린다.
                        //   확정 콜백이 시작점 + 방향을 받아 발동 요청에 방향을 실어 보낸다(싱글 · 멀티 모두 — 아래 OnLineAimConfirm).
                        //   다른 지점 지정 스킬(포격 · EMP · 서리 감옥 · 수액 늪)은 아래 else 의 기존 원형 조준 그대로다(R-1).
                        // [2026-11-18 L-7] 폭격 횟수(LineStrikeCount)를 함께 넘긴다 — 조준 표시의 폭격 눈금 · 맞는 타일 하이라이트가
                        //   서버와 같은 구간 기준으로 그려지게(Plan 14절 UI-2a · UI-2c). 조준 판정 · 발사 로직은 그대로다.
                        _skillAimController.BeginLineAim(buildingId, slotIndex, skill.Radius,
                            skill.LineLength, skill.LineWidth, fallbackDomain, OnLineAimConfirm, OnAimCancel,
                            skill.LineStrikeCount);
                    }
                    else
                    {
                        _skillAimController.BeginAim(buildingId, slotIndex, skill.Radius,
                            fallbackDomain, OnAimConfirm, OnAimCancel);
                    }
                }
                else
                {
                    // 조준 컨트롤러가 없으면 조준할 수 없으므로 패널을 닫아 정리(안전장치).
                    Close();
                }
            }
            else
            {
                // 즉시 발동(타입 C). 좌표가 없으므로 조준을 거치지 않고 곧바로 발동 요청을 보낸다.
                ActivateSkill(buildingId, slotIndex, default, false);
                Close();
            }
        }

        /// <summary>
        /// 조준 확정(손을 뗌) 콜백 — 확정 좌표(도메인 월드, 연속)에 스킬을 발동하고 패널을 닫는다.
        /// </summary>
        private void OnAimConfirm(int buildingId, int slotIndex, Vector3 aimWorld)
        {
            ActivateSkill(buildingId, slotIndex, aimWorld, true);
            Close();
        }

        /// <summary>
        /// 공습(직선) 조준 확정 콜백(2026-11-17 L-3) — 시작점(도메인)과 방향(도메인, 정규화)으로 발동하고 패널을 닫는다.
        /// 방향은 조준 컨트롤러가 시작점 · 손가락 위치를 둘 다 도메인으로 바꾼 뒤 구한 값이다(P-10 — 빨강 화면도 서버와 같은 기준).
        /// 서버(싱글은 로컬 UseCase)가 방향 0 · NaN 을 다시 거부하고 시작점 맵 경계도 다시 검사한다(P-11 · 규칙 26).
        /// </summary>
        private void OnLineAimConfirm(int buildingId, int slotIndex, Vector3 startWorld, Vector3 direction)
        {
            ActivateSkill(buildingId, slotIndex, startWorld, true, direction);
            Close();
        }

        /// <summary>
        /// 조준 취소(하단 X/무효 위치) 콜백 — 발동하지 않고 패널을 닫는다.
        /// </summary>
        private void OnAimCancel()
        {
            Close();
        }

        /// <summary>
        /// 실제 발동 요청을 보낸다. 멀티는 서버 RPC 중계, 싱글은 UseCase 직접 호출(서버 권위).
        /// </summary>
        /// <param name="buildingId">스킬 건물 Id.</param>
        /// <param name="slotIndex">슬롯 번호.</param>
        /// <param name="aimWorld">조준 좌표(도메인 월드 Vector3, 지점 지정에서만 유효).</param>
        /// <param name="hasAim">조준 좌표 유효 여부.</param>
        /// <param name="aimDirection">
        /// 조준 방향(도메인 월드 — 2026-11-17 공습 Task L-2 추가, 맨 뒤 선택 인자). 공습(직선 연속 폭격)만 쓴다.
        /// 공습 조준 확정(OnLineAimConfirm — L-3, 2026-11-17)만 이 인자를 넘기고, 그 밖의 호출(원형 조준 · 즉시 발동)은 생략(0 벡터)한다.
        /// 공습 자산은 L-6에서 「사용 가능」으로 켜졌으므로 공습 버튼 → 직선 조준 → 이 경로로 방향이 실제로 전달된다.
        /// *(2026-11-18 갱신 — 직전 「공습 자산은 아직 「사용 불가」(자산 켜기 = Plan L-6)라 지금은 그 경로에 들어가지 않는다」)*
        /// *(2026-11-17 L-3 갱신 — 직전 「지금은 모든 호출이 생략(0 벡터)한다 — … 다음 단계 L-3에서 이 인자로 넘긴다」)*
        /// </param>
        // [2026-11-17 공습 Task L-2] 방향 인자를 덧붙였다.
        private void ActivateSkill(int buildingId, int slotIndex, Vector3 aimWorld, bool hasAim, Vector3 aimDirection = default)
        {
            bool isNetworkMode = _networkSkillController != null && NetworkContext.IsNetworkActive;

            if (isNetworkMode)
            {
                // 서버가 재검증·실행·쿨다운 브로드캐스트를 담당한다(규칙 25·26).
                _networkSkillController.RequestActivateSkill(buildingId, slotIndex, aimWorld, hasAim, aimDirection);
            }
            else
            {
                // 싱글플레이: 로컬 서버 권위로 직접 발동.
                // 옛 줄(기록용): _skillActivation?.Activate(buildingId, slotIndex, hasAim ? aimWorld : (Vector3?)null);
                _skillActivation?.Activate(buildingId, slotIndex, hasAim ? aimWorld : (Vector3?)null, aimDirection);
            }
        }
    }
}
