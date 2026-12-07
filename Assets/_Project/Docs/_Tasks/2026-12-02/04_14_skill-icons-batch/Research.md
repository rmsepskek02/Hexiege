# Research — 스킬 아이콘 일괄 제작 · 스킬 자산 연결

## 이 문서는 무엇인가

스킬 건물(인간 비행 시설 · 정령 마법 정령석 · 초월 버드나무 성소)을 누르면 스킬 버튼 5개가 뜬다. 지금 이 버튼에는 **그림이 없고 스킬 이름 글자만** 보인다. 지난 작업(2026-11-29 「코드로 만드는 에셋 시험」)에서 Claude가 프로그램 코드로 스킬 아이콘 3개(메테오 · 공습 · 숲의 순풍)를 그려 봤고, 사용자가 「이 정도면 괜찮다」고 판정했다. 다만 그때는 **그림 파일만 넣고 버튼에는 연결하지 않았다.**

사용자는 2026-12-02에 「스킬아이콘 ui 제작해서 연결하는거 진행하자」 · 「task 문서도 작성하고 바로 구현진행해」라고 했다. 이번 작업은 두 가지다.

1. **아직 그림이 없는 스킬의 아이콘을 같은 방식(코드 그림)으로 모두 만든다.**
2. **만든 아이콘(이미 있는 3개 포함)을 각 스킬 자산의 「아이콘」 칸에 넣어**, 게임 화면의 스킬 버튼에 그림이 뜨게 한다.

그런데 그 전에 확인할 것이 세 가지 있다. 이 문서는 그 사실을 모은 조사다.

- **어떤 스킬이 실제로 쓰이고 있나** — 저장소의 스킬 자산 · 로드아웃(종족별 5칸 목록)과 사용자 PC의 상태가 다를 수 있다(물결의 가호 · 수액 늪).
- **아이콘을 넣어도 지워지는 문제** — 스킬 자산을 만들어 주는 설정 도구가 실행될 때마다 모든 스킬의 아이콘 칸을 비운다.
- **아이콘이 화면에 나오는 경로와 확인 방법** — 어떤 코드가 아이콘을 보여 주고, 무엇으로 확인할 수 있나.

무엇을 어떻게 고칠지는 [Plan.md](Plan.md)에 적었다. 8절 질문은 사용자가 2026-12-02에 모두 답했다(Plan 9절).

> **근거 표기:** 사실마다 파일 · 행 · 명령 · 커밋을 붙였다. 「문서 담당 확인」 = 2026-12-02 이 문서를 쓰며 저장소에서 직접 읽거나 명령으로 잰 것. **추정** = 근거 없는 추론. **미확인** = 확인하지 못한 것. 경로 머리 `_Project/` = `Assets/_Project/`. 저장소 기준 HEAD `697dbb5`(`git log -1`, 문서 담당 확인).

---

## 1. 실제로 쓰이는 스킬 — 「사용 가능」 목록

### 1-1. 저장소 스킬 자산 · 로드아웃 (문서 담당 확인)

- `_Project/Resources/Config/Skills/` 아래 `Skill_*.asset` **33개** + `SkillLoadoutConfig.asset` 1개(`ls *.asset | wc -l` = 34).
- 33개 모두 `_icon: {fileID: 0}`(빈 칸) — 파일마다 `grep -m1 '_icon:'`.
- 로드아웃 `SkillLoadoutConfig.asset`의 `_entries`(race 0 = 인간 · 1 = 정령 · 2 = 초월)를 각 자산 `.meta`의 GUID와 대조한 결과:

| 종족 | 칸 1 | 칸 2 | 칸 3 | 칸 4 | 칸 5 |
|---|---|---|---|---|---|
| 인간 (race 0) | 포격 지원 `Skill_Human_Bombardment` | 공습 `Skill_Human_AirStrike` | EMP `Skill_Human_Emp` | 연막탄 `Skill_Human_SmokeBomb` | 전술 지령 `Skill_Human_TacticalOrder` |
| 정령 (race 1) | 메테오 `Skill_Spirit_Meteor` | 서리 감옥 `Skill_Spirit_FrostPrison` | 화염의 축복 `Skill_Spirit_FlameBlessing` | 대지의 갑주 `Skill_Spirit_EarthArmor` | **원소 공명 `Skill_Spirit_ElementalResonance`** (`_isAvailable: 0`) |
| 초월 (race 2) | 수액 늪 `Skill_Trans_SapSwamp` | 재생의 뿌리 `Skill_Trans_RootsOfRegeneration` | 신목의 각성 `Skill_Trans_SacredTreeAwakening` | 숲의 포효 `Skill_Trans_ForestRoar` | 숲의 순풍 `Skill_Trans_ForestTailwind` |

- `_isAvailable: 1`인 자산은 **14개**이고, 정확히 위 표에서 원소 공명을 뺀 14칸이다. 나머지 18개는 옛 임시 자산(`*_Bomb/Freeze/Buff/Slow/Heal/Dot` — `_isAvailable` 줄 자체가 없음)이며 로드아웃에 없다.
- 로드아웃 파일이 마지막으로 바뀐 커밋은 `0d5d43a`이다(`git log -3 -- SkillLoadoutConfig.asset`). 그 뒤 로드아웃 칸을 바꾼 커밋은 저장소에 없다.

### 1-2. 🔴 물결의 가호의 정체 — 「저장소에 없는 자산」 (미결 (b) 확정)

| 사실 | 근거 |
|---|---|
| 물결의 가호는 **원소 공명 자산을 재사용한 것이 아니다.** 설정 도구 표가 **새 파일** `Skill_Spirit_TideBlessing`(정령 칸 5 · 재생 20 · 받는 회복 1.25배 · 8초)을 만들도록 바뀌었다 | `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` 머리 주석 43~46행(「파일 이름이 달라 새 자산이 하나 생기고, 옛 Skill_Spirit_ElementalResonance.asset 은 지우지 않는다」) · `BuildSpecs()`의 `WithExtra(InstantBuff("Skill_Spirit_TideBlessing", s, 4, "물결의 가호", …))` 줄. 물결의 가호 Task Plan 1-2 · T-1 · U-2 |
| 그 자산은 **사용자 PC에서 도구를 실행해 만들었다** | 물결의 가호 Task Plan T-3(「자산 재생성(사용자)」) · 268행(「새 `Skill_Spirit_TideBlessing.asset` · 로드아웃 교체 — 사용자 PC에서 생성」) · 16행(「사용자 자산 재생성 · 멀티 실기 · 회귀 스위트 → 다 PASS」) |
| 그 자산과 바뀐 로드아웃은 **저장소에 커밋된 적이 없다** | `git log --oneline --all -- 'Assets/_Project/Resources/Config/Skills/Skill_Spirit_TideBlessing.asset*'` = **출력 없음**. 구현 커밋 `754e3e7`과 마무리 커밋 `fa632b4`의 `--stat`에 스킬 자산 · 로드아웃 파일이 없다(도구 · 회귀 검사 · 문서만). `.gitignore` 제외도 아니다(`git check-ignore` 결과 없음 · 종료 코드 1) |
| 그래서 **저장소 그대로의 게임은 정령 5번 칸이 「원소 공명(사용 불가)」** 이다. 사용자 PC(물결의 가호 PASS 당시)는 「물결의 가호(사용 가능)」 | 1-1 표 · 위 두 줄 |
| 저장소 그대로 회귀 스위트를 돌리면 물결의 가호 자산 검사가 통과하지 못할 수 있다 **(추정)** | `Assets/Editor/Tools/Combat/RunUnitActionSelfValidation.SupportRegen.cs` 37~40행 「TB-T1 · TB-T4는 자산을 읽는다 — 셋업 메뉴를 먼저 한 번 돌려야 자산이 생긴다」. 실제 실행은 하지 않았다 |
| 사용자 PC의 현재 파일 상태(아직 커밋 안 된 채 있는지, GUID가 무엇인지) | **미확인** — 저장소에서 볼 수 없다 |

- **🔴 보완 (2026-12-02, 프로젝트 최신화 중 메인 세션 발견 · 문서 담당 `git show --stat` 재확인):** 자산은 **사용자 커밋 `ec15a340`**(2026-11-26, 메시지 「.」, 부모 `14dc0c2a` — main에 있음)에 들어 있다. 이 커밋은 `origin/claude/vfx-code-followups` 브랜치에만 있고 **main에는 병합되지 않았다**(`git branch -a --contains ec15a340` = 그 원격 브랜치뿐). 28파일:
  - `Skill_Spirit_TideBlessing.asset` + `.meta`(GUID `4f5cb5ada04a1454584dd1df2de1f2f5`).
  - `SkillLoadoutConfig.asset` 정령 칸 5 — 원소 공명 GUID → 물결의 가호 GUID(1줄).
  - 스킬 자산 14개(사용 가능 13 + 수액 늪) Unity 재직렬화 — 새 칸의 기본값 줄 추가(예: 메테오 `_zoneVfxPrefab` · `_statusVfxPrefab` · `_lineLength` 등), 메테오는 `_fallingBodyVfxPrefab` 참조가 한 줄로 합쳐짐. 값 변경은 없다(메인 세션 전달 · 문서 담당이 메테오 diff로 확인).
  - `_Tasks` 폴더 · 문서 `.meta` 등.
  - 위 표의 「커밋된 적이 없다」는 **main 기준으로는 맞고, 저장소 전체 기준으로는 틀렸다** — 처음 조사 때 `git log --all`이 빈 결과였던 것은 그때 로컬에 이 원격 브랜치가 없었기 때문으로 보인다(**추정** — 메인 세션이 최신화하며 받은 뒤 보임).
  - 영향: 병합되면 저장소에서도 정령 5번 칸이 물결의 가호가 된다. → **병합 완료(2026-12-02, 병합 커밋 `ea2a629a` — Plan 14절).** 같은 스킬 자산 파일을 이 커밋이 고쳤으므로, 아이콘 칸 연결은 병합 뒤에 해야 충돌이 없다(Plan D-7 · R-10). 
- scratchpad Unity 사본(`/tmp/claude-0/-home-user-Hexiege/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/buildcheck/proj`)에도 `Skill_Spirit_TideBlessing.asset`은 없다(`ls | grep -i tide` 결과 없음, 문서 담당 확인).
- 종전 기록과의 관계: 이전 Task [Research 2-4](../../2026-11-29/10_47_procedural-asset-trial/Research.md)가 「저장소에 자산 파일이 없다 · 로드아웃은 원소 공명을 가리킨다」고 적은 것은 **지금도 사실**이다. 「구현 · PASS 기록이 있는데 자산이 없다」는 겉보기 모순은 **사용자 PC에서 만든 결과물이 커밋되지 않았기 때문**이다.

### 1-3. 수액 늪 — 발언과 자산의 불일치 (미결 (a))

| 쪽 | 내용 | 근거 |
|---|---|---|
| 사용자 발언 | 「수액늪은 사용안하는데? 메테오 공습 그리고 순풍으로해줘」(2026-11-29, 아이콘 샘플 고를 때) | 이전 Task [Plan 1-1 D-4](../../2026-11-29/10_47_procedural-asset-trial/Plan.md) · U-8 |
| 저장소 자산 | `Skill_Trans_SapSwamp.asset` 20행 `_isAvailable: 1`, 초월 로드아웃 칸 1 | 문서 담당 확인 |
| 설정 도구 표 | 초월 칸 0(=화면 1번 칸) `PersistentZone("Skill_Trans_SapSwamp", t, 0, "수액 늪", …)` 사용 가능 | `SupportSkillLoadoutSetup.cs` `BuildSpecs()` |
| 규칙 · 상태 문서 | 스킬 규칙 28(지속 상태 구역)에 서리 감옥 · 수액 늪 · 연막탄이 현재 스킬로 적혀 있다 | `GameSystemRules_Skills.md` 210 · 211 · 221행 |
| 그 발언 뒤 로드아웃을 바꾼 기록 | 없다 — 로드아웃 마지막 변경 `0d5d43a`(1-1), 도구 표도 그대로 | 위 |

- 발언이 「수액 늪을 로드아웃에서 뺐다」는 뜻인지, 「샘플로 고르지 말라」는 뜻인지는 문서만으로 정할 수 없다 → **사용자 확인**(Plan U-1).
- **결론 (2026-12-02, 사용자):** 「아 메테오는 정령계스킬인데? 착각했었나보다 수액의늪이 맞는거같고 그거 사용할거야 그것도 제작해서 적용하자 문서는 기존문서에 갱신해서 진행해줘」 — 사용자가 초월 1번 칸을 메테오로 착각했었고, 메인 세션이 원격 전체 브랜치의 로드아웃을 대조해 초월 1번 = 수액 늪, 메테오 = 정령 1번임을 확인했다. **수액 늪은 사용한다.** 2026-11-29 발언도 같은 착각에서 나온 것으로 보인다(**추정**). *(같은 날 앞선 결정 「안 쓴다 — 아이콘 제외」는 이 결정으로 바뀜)*

### 1-4. 정리 — 아이콘이 필요한 스킬

| 묶음 | 스킬 | 개수 |
|---|---|---|
| 이미 아이콘 있음(파일만 · 미연결) | 메테오 · 공습 · 숲의 순풍 | 3 |
| 아이콘 없음 · 저장소에서 사용 가능 | 포격 지원 · EMP · 연막탄 · 전술 지령 · 서리 감옥 · 화염의 축복 · 대지의 갑주 · 재생의 뿌리 · 신목의 각성 · 숲의 포효 · **수액 늪(미결 (a))** | 11 |
| 아이콘 없음 · 사용자 PC에서만 사용 가능 | **물결의 가호(미결 (b) — 자산이 저장소에 없음)** | 1 |
| 아이콘 불필요 | 원소 공명(사용 불가 · 사용자 PC 로드아웃에서 빠짐) · 옛 임시 자산 18개 | — |

- 사용자 PC 기준 로드아웃 15칸 전부 = 3 + 11 + 1. **새로 그릴 아이콘은 최대 12개**(수액 늪을 빼면 11개).
- *(2026-12-02 사용자 결정 반영 — 수액 늪 사용(1-3 결론), 물결의 가호는 `ec15a340` 병합 뒤 연결: **제작 12장**(새 10 + 물결의 가호 1 + 수액 늪 1) · **연결 15개**(세 종족 5칸 전부) — Plan 4-1. 같은 날 앞선 반영값 「제작 11장 · 연결 13개 + 병합 뒤 1(수액 늪 제외)」은 U-1 변경으로 바뀜)*
- **저장소에서 칸을 연결할 수 있는 자산은 14개**(원소 공명 제외 사용 가능 14개 — 기존 3개 아이콘 포함). 물결의 가호는 자산이 저장소에 들어온 뒤에만 연결할 수 있다.

---

## 2. 아이콘이 화면에 나오는 경로

| 단계 | 내용 | 근거 |
|---|---|---|
| 자산 칸 | `SkillDefinition._icon`(Sprite), Inspector 머리 「표시」, 툴팁 「스킬 버튼에 표시할 아이콘(플레이스홀더 가능, 비워도 됨).」 | `_Project/Scripts/Infrastructure/Config/SkillDefinition.cs` 54~56행 |
| 값 전달 | `SkillData.Icon` | `_Project/Scripts/Application/Skill/SkillData.cs` 33 · 338행 |
| 화면 | 스킬 패널 `BuildingSkillPanelUI.OnShow`가 슬롯 1~5마다 `Sprite icon = hasSkill ? _currentLoadout[i].Icon : null;` → `sprite = icon` · **`enabled = icon != null`** | `_Project/Scripts/Presentation/UI/BuildingSkillPanelUI.cs` 199~205행 |

- **아이콘이 비어 있으면(null) 아이콘 Image를 끈다** — 빈 흰 사각형이 뜨지 않는다. 아이콘이 들어오면 켜진다. 코드 변경 없이 칸만 채우면 그림이 보이는 구조다.
- 씬 배선: 이 컴포넌트는 `_Project/Scenes/Game.unity`에만 있고 `_skillSlotIcons` 5칸이 모두 연결돼 있다(이전 Task Research 2-1). 슬롯 아이콘 오브젝트 이름 `IconImage`, `m_PreserveAspect: 1`.
- **🔴 정정 · 보완 (2026-12-02, 1차 테스트 뒤 — game-programmer 읽기 전용 조사, 메인 세션 전달):** 이 문서는 아이콘 칸의 크기를 따로 적지 않고 이전 Task [Research 2-2](../../2026-11-29/10_47_procedural-asset-trial/Research.md)에 기댔는데, 그 절의 「`IconImage`(유연 너비 6)와 `CostContainer`(유연 너비 4)가 너비를 6:4로 나눈다」는 **아이콘이 들어 있을 때 사실이 아니다.** 스프라이트가 들어가면 Image의 희망 너비가 원본 1024가 되어 희망 합(1424)이 가용 너비 157.7(슬롯 283.7 − 좌우 여백 60 · 60 − 간격 6)을 넘고, Unity는 유연 비율 대신 「최소 ~ 희망」 사이 비율(t = 0.0824)로 줄인다 → 아이콘 칸 84.4px · 중심 −39.7px(왼쪽). `CostContainer`는 CanvasGroup alpha 0이라 보이지 않지만 자리를 차지한다(공통 UI 규칙 5). 1차 테스트의 「작고 한쪽으로 치우침」 원인이며, 해결은 [Plan 15절](Plan.md)(아이콘만 레이아웃에서 제외 · 비율 앵커 0.1~0.9). PNG 여백 기여는 크기 손실의 약 28%(레이아웃 약 72%), 치우침은 사실상 전부 레이아웃이다. 문서 담당 확인: `_skillSlotIcons`가 가리키는 `IconImage` 5개는 `Slot1`~`Slot5`의 자식(형제 `CostContainer` · `CooldownOverlay` · `SkillTestLabel`), LayoutElement `m_FlexibleWidth: 6` · `m_IgnoreLayout: 0`(픽셀 수치는 실행 중 계산값이라 다시 재지 않음).
- **이름 글자(임시 라벨)가 아이콘 위에 겹친다:** 슬롯 2의 `SkillTestLabel`은 부모 `Slot2`를 꽉 채우는 RectTransform(앵커 0~1 · 크기 0)이고 TextMeshPro 흰 글자 24pt · 가운데 정렬이다(`Game.unity` 5900 · 5906~5924행, 부모 `&912365984` = `Slot2` — 문서 담당 확인). 코드는 스킬이 있는 슬롯마다 이름 글자를 켠다(`BuildingSkillPanelUI.cs` 230행). 코드 주석은 이 글자를 「⚠️ 테스트용 임시 라벨 — 정식 아이콘 도입 시 제거」로 적고 있다(같은 파일 28 · 58행 등).
  - 규칙 쪽: 스킬 규칙 7 「이름 · 설명」 행 — 「이름은 스킬 패널 버튼(슬롯 1~5, 규칙 9)의 글자로 보인다 … 아이콘 이미지 · 설명 탭 · 「준비 중」 표시 방식은 추후 UI 작업에서 정한다」. 건물 패널 UI 규칙 15 — 「스킬 패널의 임시 텍스트 라벨과 동일한 취급」.
  - 따라서 아이콘을 넣은 뒤 글자를 그대로 둘지 · 아이콘이 있으면 숨길지 · 지울지는 **사용자가 정할 일**이다(Plan U-4). 규칙 7 문장과 맞물린다.
- **진단 로그(이미 있음):** 패널을 열 때마다 `[SKILL-PANEL] SlotLabels` 한 줄 — `Diag=SkillPanel, DiagRev=1, Event=SlotLabels, Role, BuildingId, Team, Race, SkillCount, NameCount, FallbackCount` + 슬롯별 `S{n}Label · S{n}Src · S{n}Avail`. 개발 빌드 · 에디터 전용(`[Conditional("UNITY_EDITOR")]` · `[Conditional("DEVELOPMENT_BUILD")]`), `GameLog.Dev.Info("Skill", …)` (`BuildingSkillPanelUI.cs` 279~318행). **아이콘 값은 이 로그에 없다** — 아이콘이 들어갔는지를 로그로 판정하려면 이 줄에 아이콘 키를 더해야 한다(Plan 6절).

---

## 3. 🔴 설정 도구가 아이콘 칸을 비운다

### 3-1. 도구가 하는 일

- 파일: `Assets/Editor/Setup/SupportSkillLoadoutSetup.cs`(1035행), 메뉴 `Hexiege/Setup/Skills/Create Support Skill Assets And Replace Loadout`, 진입 메서드 `public static void Run()`(463~464행).
- 실행할 때마다 표(`BuildSpecs()`)의 15개 스킬 자산을 만들거나 값을 다시 쓰고, 세 종족 로드아웃을 표대로 다시 넣는다(머리 주석 12~19행 — 멱등).
- 도구가 **관리하는 칸 목록**은 `AllFieldNames`(148~154행)다. 여기에 없는 칸 — 유닛 상태 VFX · 구역 VFX · 건물 상태 VFX · 폭격 VFX · 떨어지는 몸체 · 착탄 VFX 등 — 은 **건드리지 않는다.** 예: `SkillDefinition.cs` 189행 「일회성 셋업 도구(SupportSkillLoadoutSetup)는 이 칸을 쓰지 않는다 — 도구를 다시 실행해도 넣은 프리팹이 지워지지 않는다」.

### 3-2. 아이콘을 지우는 줄

| 위치 | 내용 |
|---|---|
| 113행 | `F_Icon = "_icon"` — 관리 칸 목록(150행)에 들어 있다 |
| 741 · 747행 | `WriteValues` 주석 「아이콘은 비워 둔다(아이콘 그림은 추후 UI 작업 — 상위 결정 16)」, 코드 `so.FindProperty(F_Icon).objectReferenceValue = null;` — **실행마다 모든 스킬의 아이콘을 비운다** |
| 824행 | `DescribeChanges`의 `CheckRef(F_Icon, null)` — 아이콘이 들어 있으면 「값이 바뀌는 자산」으로 로그에 나온다(쓰기 전 비교 로그) |
| 962~1030행 `VerifyLoadout` | 아이콘은 비교하지 않는다(이름 · 사용 가능 · 발동 VFX · 타입 · 수치만) |

- 회귀 스위트에서 아이콘 칸을 검사하는 곳은 없다 — `Assets/Editor/Tools/Combat/*.cs`에서 `icon` 대소문자 무시 검색 시 코드 줄 0건(문서 담당 확인).

### 3-3. 같은 원리 — 「발동 VFX」 칸도 비운다

- `ResolveActivationVfx`(690~695행)는 포격 지원 → 포격 VFX, EMP → EMP 고리 VFX, **그 밖의 13개 → null**을 고르고, `WriteValues` 765행이 그 값을 쓴다. 즉 메테오의 바닥 예고, 공습의 직선 경고, 연막탄 · 서리 감옥 등의 「발동 VFX」 칸도 **실행마다 비워진다.** `VerifyLoadout`(991 · 995행)과 `DescribeChanges`(839행)도 그 값(null)을 기대한다 — 칸을 채운 뒤 도구를 돌리면 「표와 다르다」 오류가 아니라 **쓰기 단계에서 먼저 비워진 뒤** 일치로 확인된다.
- 지금 그 칸들은 비어 있다(스킬 규칙 7 아래 2026-11-18 메모 「세 VFX 칸에 넣을 프리팹은 아직 없다」). 메테오 예고는 `vfx_meteor_fall` 파생 예고 전용 프리팹을 만드는 **별도 작업**이 ROADMAP 「후속 (2026-11-30 등록)」 (1)에 있다. 그 작업에서 이 문제가 실제로 걸린다.

### 3-4. 도구는 아직 쓰이는가 — 유지 · 재실행 근거

| 질문 | 답 | 근거 |
|---|---|---|
| WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」 진입점 표에 있나 | **없다.** 표는 로그 저장 · 로그 ZIP · 강제 실패 · 전투 검사 2개 · SFX 보정 6행뿐이다 | `WORKFLOW.md` [5-2] 표 |
| 그래도 유지 대상인가 | **예 — 사용자 결정으로 유지.** 「도구는 이번에만사용하는거야? 앞으로도 사용할여지가있나 ? 그럼 남겨두도록하자」(2026-11-26). 앞으로 쓰는 곳: 밸런싱 수치 변경 · 원소 공명 재추가 · 새 지원 스킬 추가 | `PROJECT_STATUS.md` 「작업 완료 후 정리할 항목」 첫 줄(닫힘 2026-11-26) · 물결의 가호 Task Plan 11-4 |
| 다른 유지 대상 도구가 이 파일에 의존하나 | **예.** 회귀 스위트(진입점 표의 `RunUnitActionSelfValidation`)가 이 클래스의 `ExpectedAvailableCount`를 리플렉션으로 읽고 파일 글자를 읽는다 — 6곳 | `RunUnitActionSelfValidation.Meteor.cs` 455 · 461 · 462행(문서 담당 확인), 도구 105행 주석 「회귀 스위트 6곳이 이 상수를 읽어 15인지 본다」 |
| 지금도 재실행되나(문서상 지시) | **예.** 회귀 스위트의 물결의 가호 검사는 「셋업 메뉴를 먼저 한 번 돌려야 자산이 생긴다」고 적혀 있고, 사용자 결정의 「앞으로 쓰는 곳」(밸런싱 등)도 재실행을 전제한다 | `RunUnitActionSelfValidation.SupportRegen.cs` 40행 · 위 결정 |
| [5-2]의 다른 문장 | 「옛 Setup/Apply/Register/Wire를 확인 목적으로 재실행하지 않는다」 | `WORKFLOW.md` [5-2] 본문 — 이 도구는 「옛 도구」가 아니라 유지 결정된 도구지만, 진입점 표에 없어 두 문장의 관계가 문서상 명확하지 않다(범위 밖 발견 F-2) |

- **결론:** 도구는 유지 · 재실행 대상이다. 아이콘을 칸에 넣기만 하면 **다음 재실행 때 사라진다.** 아이콘 연결은 도구 처리와 함께 해야 한다.

---

## 4. 제작 규격 · 기존 3개 · 생성 스크립트

### 4-1. 규격 (원문 위치)

| 항목 | 값 | 출처 |
|---|---|---|
| 해상도 · 배경 | 1024 × 1024 · 투명 | `Docs/Assets/UIAssetGuide.md` 「절대 규칙」 |
| 모양 | 64px 이하에서 알아볼 수 있게 · 외곽선 단순 · 실루엣 명확 · 가는 선 · 복잡한 무늬 · 강한 그라데이션 금지 | UIAssetGuide 「아이콘」 |
| 코드 제작 품질 기준 | 4096에 그려 1024로 축소 · 외곽선 `#0A0A0A` 20~24px · 주체 약 100~924px · 주체당 3톤 이하 셀 셰이딩 + 하이라이트 호 1 + 반짝이 1~2 · **48 · 64 · 128px 축소 확인**(실루엣 구분 · 아이콘끼리 주색 계열 겹침) · 팀 색(순청 · 순적) 피함 | UIAssetGuide 「Claude 코드 제작 — 아이콘 · 단순 UI 이미지」 |
| Import 표준 | Sprite (2D and UI) · Single · PPU 100 · 밉맵 OFF · **Bilinear** · Normal(`textureCompression: 1`) · Android override ON · Automatic(`textureFormat: -1`) · Alpha Is Transparency ON. `ui_icon_gold.png.meta`는 Point라 그대로 복사하면 안 된다 | UIAssetGuide 「Unity Sprite Import 설정」(2026-11-30 사용자 결정 · 2026-12-01 기존 Point 14개 유지 결정) |
| 이름 · 폴더 | `ui_icon_[이름]` · `Sprites/UI/Icons/`. 스킬 아이콘은 `ui_icon_skill_<스킬 자산 이름 소문자>`(이전 Task U-1 결정 a) | UIAssetGuide 「에셋 명명 규칙」 · 「폴더 구조」, 이전 Task Plan U-1 |
| 분담 · 절차 | 표현 사양(브리프) = asset-prompt-crafter, 생성 · 임포트 · 설정 반영 = game-programmer. 사본에서 임포트 · 씬 열기/저장 금지 · 새 파일과 `.meta`만 「대상이 없을 때만」 복사 · 판정은 사용자 | `CLAUDE.md` 규칙 3 · `CommonAssetGuide.md` 「제작 경로」 공통 절차 1~6 |
| 종족 시각 방향 | 인간 = 화약 · 금속 · 연기 · 기계 / 정령 = 마법 파티클 · 빛 · 크리스탈 · 오러 / 초월 = 자연 · 식물 · 흙 · 동물 | `VFXSFXGuide.md` 「종족별 스타일 가이드」 |
| 스킬별 그림 방향 참고 | 스킬마다 VFX 기획(색 · 소재) — 아이콘 브리프의 출발점으로 쓸 수 있다 | `Docs/Assets/SkillVFXDesign.md` 4절 V1~V26 |

### 4-2. 기존 아이콘 3개 (문서 담당 확인)

| 파일 | GUID | 크기 · 모드 | `filterMode` | `textureCompression` |
|---|---|---|---|---|
| `Sprites/UI/Icons/ui_icon_skill_meteor.png` | `b2dac164a652f9512b2aaf2a56552d34` | 1024 × 1024 RGBA | 1 (Bilinear) | 1 |
| `…/ui_icon_skill_airstrike.png` | `69dcd718177fea90bb73f36c8dbc3c4f` | 같음 | 1 | 1 |
| `…/ui_icon_skill_foresttailwind.png` | `ba9bdbb92d0c6d5ecb7bd6ad26a3a103` | 같음 | 1 | 1 |

- 세 파일은 이미 Import 표준(Bilinear)이다 — 새 아이콘 `.meta`의 비교 기준으로 쓸 수 있다(`ui_icon_gold.png.meta`는 아님).
- 사용자 1차 판정 「기존 이미지에 비해서 조금 단순한 느낌은 있지만 이정도면 괜찮을거같아」(이전 Task Plan 13-1).
- 재현용 값(외곽선 · 색 HEX · 구도)은 이전 Task Plan 13-3.

### 4-3. 생성 스크립트 `Tools/AssetGen/` (구조만 확인)

- `iconlib.py` — 공용 도구: 4배 캔버스(`K = 4`, `S = 4096`), 외곽선색 `OUTLINE = #0A0A0A`, 모양 마스크(다각형 · 타원 · 합집합 · 차집합 · 팽창/침식 · 선 · 호 · 반짝이), `Canvas`(칠하기 · 축소 마무리), `subject_bbox`(주체 범위 측정).
- `make_icons.py` — 아이콘별 그리기 함수(`draw_meteor` · `draw_airstrike` · `draw_foresttailwind`)와 이름 → (파일 이름, 함수) 표 `DRAWERS`(377행), `main()`(382행). 공통 그리기 순서(바깥 외곽선 `OUTER_W = 24` · 부품 경계선 `INNER_W = 12` · 셀 셰이딩 · 반짝이 · 축소)가 머리 주석에 있다. 명령줄에서 일부 아이콘만 고를 수 있다.
- **재현성:** 머리 주석 「난수를 쓰지 않으므로 … 2026-11-29 확인: Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 에서 커밋 ce1cd2f 의 아이콘 3장과 sha256 까지 같았다」. 새 그리기 함수를 더해도 기존 3장이 바이트 단위로 같게 나와야 한다(공용 함수를 바꾸면 기존 그림이 달라질 수 있음 — 위험).
- `preview_icons.py` — 미리보기(축소 · 배경 확인). 이 문서는 내용을 검토하지 않았다.
- 기본 출력은 실행 폴더의 `assetgen_out/`(저장소 `Assets/`에 바로 쓰지 않도록) — 머리 주석 「출력 폴더 주의」.

---

## 5. 작업 환경 — scratchpad Unity 사본

- 사본: `/tmp/claude-0/-home-user-Hexiege/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/buildcheck/proj`(Library 포함). Unity 실행 파일은 `/opt/unity`에 있다(`ls /opt`).
- **저장소와의 차이(문서 담당 `diff -rq`, 2026-12-02):** 이번 작업과 관계된 폴더 — `Resources/Config/Skills` · `Sprites/UI/Icons` — 는 **완전히 같다.** `Assets/Editor`는 사본에만 `AssetTrial/`(이전 Task 프리팹 생성용) · `CloudBuildCheck.cs`가 더 있고, `Assets/_Project/Scripts`는 사본에만 `.meta` 2개(`InGameLinkProbeSchedule.cs.meta` · `NetworkLagBannerUI.cs.meta`)와 빈 폴더 `Presentation/Building`이 있다. 저장소에만 있는 파일은 이 네 폴더 안에 없었다. 나머지 폴더(씬 · 프리팹 등)는 비교하지 않았다(**미확인** — 착수 전 동기화 단계에서 다시 본다).
- 사본 전용 파일은 저장소로 옮기지 않는다(이전 Task Plan 13-6).

---

## 6. 영향 범위

| 바뀌는 것 | 영향 |
|---|---|
| 새 PNG + `.meta`(최대 12쌍) | 새 파일만. 다른 자산 영향 없음 |
| 스킬 자산 `_icon` 한 줄(14개) | 스킬 패널 슬롯에 그림이 켜진다(2절). 서버 판정 · 네트워크 전송에는 영향 없음 — 아이콘은 화면 표시용 칸이고 Presentation에서만 읽는다(`.Icon` 사용처 = 위 세 파일뿐, 이전 Task Research 2-1) |
| 설정 도구(Editor) | 아이콘 칸 처리 방식. 회귀 스위트가 이 파일을 읽으므로(3-4) 상수 · 표 줄 · 클래스 이름은 바꾸지 않아야 한다 |
| 스킬 패널 진단 로그(개발 전용) | 로그 한 줄에 키가 늘어난다. 릴리스 빌드에서는 호출이 사라진다 |
| 사용자 PC | 저장소 자산 파일과 사용자 PC 파일이 다르면(예: 도구를 PC에서 다시 돌려 생긴 차이) 받을 때 충돌할 수 있다 — **미확인**(1-2) |

---

## 7. 범위 밖 발견 (제안만 — 이번 작업에서 하지 않는다)

| # | 발견 | 근거 | 제안 |
|---|---|---|---|
| F-1 | 물결의 가호 자산 · 바뀐 로드아웃이 main에 없다 — main 그대로의 게임 · 빌드는 정령 5번 칸이 원소 공명(사용 불가) | 1-2 | *(2026-12-02 갱신 — 자산은 사용자 커밋 `ec15a340`에 있었고 이 브랜치에 병합됨(`ea2a629a`). 종전 제안 「사용자 PC의 두 파일을 저장소에 넣는다」)* |
| F-2 | 유지 결정된 설정 도구가 WORKFLOW [5-2] 진입점 표에 없다. 회귀 스위트의 내부 의존이기도 하다. 「옛 Setup … 재실행하지 않는다」 문장과의 관계가 문서상 불명확 | 3-4 | 진입점 표에 행 추가(사용자 승인 뒤 문서 담당) |
| F-3 | 설정 도구가 포격 · EMP 밖 13개 스킬의 「발동 VFX」 칸을 실행마다 비운다 | 3-3 | 메테오 예고(fall 파생) 작업에서 같은 원리로 처리(Plan U-3) |
| F-4 | 이전 Task Research 2-1 · 이 문서 2절의 「임시 라벨」 처리 — 규칙 7 · 건물 패널 UI 규칙 15 문장과 맞물림 | 2절 | Plan U-4 결정(L2 — 아이콘 있으면 글자 숨김)에 따라 테스트 뒤 규칙 문장 갱신(개정안 Plan 3-2) |
| F-5 | 수액 늪은 사용자 결정으로 「안 쓴다」(2026-12-02)인데 자산 `_isAvailable: 1` · 초월 로드아웃 칸 1 · 설정 도구 표 · 스킬 규칙 28은 사용 중으로 되어 있다 | 1-3 · Plan U-1 | ~~로드아웃 · 자산 · 도구 표 · 규칙 정리를 별도 작업으로~~ **철회(2026-12-02)** — 사용자가 착각이었다며 수액 늪을 쓴다고 정정(1-3 결론). 자산 · 로드아웃 · 도구 표 · 규칙이 이미 맞다 |

---

## 8. 미결 · 사용자 확인 필요 (Plan 9절에서 추천안과 함께 묻는다)

*(2026-12-02 — 모두 결정됨: Q-1 사용 · 제작 · 연결(같은 날 「제외」에서 변경) · Q-2 그림만 · 연결은 `ec15a340` 병합 뒤 · Q-3 A · Q-4 L2 · Q-5 이번엔 안 함. 원문은 Plan 9절)*

| # | 질문 |
|---|---|
| Q-1 | 수액 늪을 지금도 쓰는가(1-3) — 아이콘을 만들고 연결할지 |
| Q-2 | 사용자 PC에 `Skill_Spirit_TideBlessing.asset`(+ `.meta`)과 바뀐 `SkillLoadoutConfig.asset`이 커밋 안 된 채 남아 있는가, 그것을 저장소에 넣을 수 있는가(1-2) |
| Q-3 | 설정 도구의 아이콘 처리 방식(3절) |
| Q-4 | 아이콘을 넣은 뒤 이름 글자(임시 라벨)를 어떻게 할지(2절) |
| Q-5 | 「발동 VFX」 칸 비움(3-3)을 이번에 같이 고칠지 |
