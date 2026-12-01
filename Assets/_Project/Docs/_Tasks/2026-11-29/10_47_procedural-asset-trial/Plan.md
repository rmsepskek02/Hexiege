# Plan — 코드로 만드는 에셋 시험 (스킬 아이콘 3 · 사운드 3 · 메테오 예고 · 착탄)

## 이 문서는 무엇인가

이 계획대로 하면 다음처럼 된다.

- Claude가 이 클라우드 환경에서 **프로그램 코드만으로** 그림 · 소리 · 이펙트를 만들어 본다. 다른 AI(Unity AI Assistant · 이미지 AI)는 쓰지 않는다. 목적은 **그 결과물이 게임에 쓸 만한 품질인지 사용자가 보고 듣고 판정하는 것**이다.
- 만드는 것은 여덟 가지다(보조 텍스처 · 재료 제외).
  - **스킬 버튼 아이콘 3개** — 메테오(정령) · 공습(인간) · 숲의 순풍(초월).
  - **효과음 3개** — UI 버튼 클릭 1개, 유닛 공격음 2개(총 한 발 · 긴 칼 베기).
  - **메테오 이펙트 2개** — 바닥에 깔리는 **예고**(1.5초 동안 줄어드는 링)와 운석이 떨어진 순간의 **착탄 폭발**(1.8초). 이미 있는 떨어지는 운석 몸체는 **그대로 둔다**.
- 만든 파일은 프로젝트의 **정해진 폴더에 파일로만** 넣는다. 스킬 버튼 · 사운드 설정 · 스킬 자산의 칸에는 **연결하지 않는다.** 그래서 게임을 실행해도 아직 아무것도 바뀌지 않는다. 사용자가 PC의 Unity에서 직접 보고 듣고, **채택한 것만 다음 작업에서 연결**한다.
- 이 저장소에서 Unity를 직접 켜지 않는다(예전에 자동화 중 씬이 저절로 저장된 사고가 있었다). 작업용 **사본 프로젝트**에서 만들고, **새로 생긴 파일과 그 짝 파일(.meta)만** 골라 저장소로 옮긴다. 이미 있는 파일은 하나도 덮어쓰지 않는다.
- 게임 코드 · 씬 · 기존 에셋은 바꾸지 않는다.

현재 상태와 근거(파일 · 행 · 측정값)는 [Research.md](Research.md)에 있다.

> **기존 로직 제거 · 비활성화 — WORKFLOW [4] 「기존 로직 제거 규칙」에 따라 최상단에 둔다.**
>
> **없음.** 이번 작업은 새 파일을 더하기만 한다. 게임 코드 · 에디터 도구 · 씬 · 스킬 자산 · SoundConfig · 기존 프리팹 · 기존 텍스처 · 기존 재료 · 기존 wav는 **수정 · 주석 처리 · 삭제하지 않는다.**

> **현재 상태 (2026-11-30): 완료 — 생성 · 저장소 반영(커밋 `ce1cd2f`) · 사용자 1차 판정 「괜찮음」 · 문서 반영 끝.** 만든 30개 파일은 **어느 칸에도 연결하지 않았다**(D-1). 메테오 예고는 이번 `vfx_meteor_warning` 대신 **`vfx_meteor_fall` 파생 예고 전용 프리팹을 별도 작업으로** 만들기로 했고, 이번 예고 파일은 삭제하지 않고 보관한다. 결과 · 측정값 · 재현 값은 [13절](#13-result). *(2026-11-30 갱신 — 직전 「Plan 확정 대기 — 사용자 구현 승인 대기」)*

**표기:** `[사용자 결정]` = 사용자 원문이 있는 결정 · `[메인 세션 접근]` = 메인 세션이 정한 방식 · `[제안 — 문서 담당]` = document-manager가 정리 · 덧붙인 것(결정 아님) · `[사용자 확인]` = 10절에서 사용자가 정할 것 · **추정** = 근거 없는 추론. 경로 머리 `_Project/` = `Assets/_Project/`. 「사본」 = scratchpad의 프로젝트 사본 `/tmp/claude-0/-home-user-Hexiege/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/buildcheck/proj`.

---

## 0. 근거로 읽은 규칙

이번 작업은 **런타임 동작을 바꾸지 않는다**(칸 연결 없음 — D-1). 그래서 아래 GameSystemRules 규칙은 「지금 지켜야 할 동작」이 아니라 **만든 파일이 나중에 칸에 연결될 때 그대로 통과해야 할 계약**의 근거로 인용한다. 파일 형식 · 크기 · 이름 규격은 GameSystemRules가 아니라 `Docs/Assets/` 가이드 문서가 원본이다(GameSystemRules 인덱스 「BGM · SFX · 볼륨」 행이 `VFXSFXGuide`를 함께 읽을 문서로 지정).

| 규칙 | 이번 작업에서 걸리는 부분 | 쓰는 곳 |
|---|---|---|
| [스킬 규칙](../../../GameSystemRules/GameSystemRules_Skills.md) 「공통 규칙」 규칙 7 | 아이콘 = 「스킬 버튼에 표시할 스프라이트」 · 「착탄 예약 연출」(예고 기준 시간 · 몸체 · 착탄 VFX) · 「발동 VFX」(메테오 = 바닥 예고, 기준 반경) | 2절 아이콘 · 예고 · 착탄 |
| 스킬 규칙 「스킬 UI 패널」 규칙 9 | 아이콘이 들어갈 자리는 슬롯 1~5 스킬 버튼 | 4-1 |
| 스킬 규칙 「스킬 메커니즘 타입」 규칙 11 · 「멀티플레이 / 서버 권위」 규칙 25 | 메테오는 타입 A — 착탄 순간 피해 · 화상. 예고 1번(재생 속도 = 예고 기준 시간 ÷ 착탄 지연) · 착탄 폭발은 「받은 시각 + 착탄 지연」에 1번, 각 화면이 로컬 재생 | 4-3 · 4-4 |
| 스킬 규칙 규칙 29 · 규칙 13 | 공습 = 직선 연속 폭격, 숲의 순풍 = 이동 속도 1.3배 강화(아이콘 그림 대상의 근거) | 4-1 |
| [사운드 규칙](../../../GameSystemRules/GameSystemRules_Sound.md) 「아키텍처 규칙」 규칙 1 | VFX 프리팹에 AudioSource를 두지 않는다 | 4-3 · 4-4 |
| 사운드 규칙 규칙 4 | UI SFX는 SoundConfig가 아니라 AudioManager 목록 — 이번에는 연결하지 않는다(D-3) | 4-2 |
| 사운드 규칙 「SFX 규칙」 규칙 13 | 묶음 공격음은 여러 유닛이 한 파일을 써서 「같은 클립 동시 3개 · 0.05초」 한도를 함께 쓴다 — 짧고 꼬리가 짧은 소리가 유리 | 4-2 |
| 사운드 규칙 규칙 16 | 클립별 기준 볼륨은 연결 때 항목 칸에서 조정 — 파일은 -26dB 기준으로 만든다 | 4-2 |
| [VFXSFXGuide](../../../Assets/VFXSFXGuide.md) 「SFX 파일」 · 「SFX 프롬프트 추가 원칙」 · 「SFX 카테고리별 가이드」 1 · 5 | 이름 · 폴더 · 모노 44100Hz 16bit · 길이 상한 · -26dB · 음색 | 2절 · 4-2 |
| VFXSFXGuide 「코드 계약」 1 · 5 · 6 · 9 · 10 · 16 · 17 | 1회성 Looping OFF · Stop Action None · 공용 재료 수정 금지(Start Color) · 텍스처 색 곱 · AudioSource 금지 · Hierarchy · 회전 없음 · 지면 0.06 · 메테오 재생 계약 · 범위 크기 규격 | 4-3 · 4-4 |
| [SkillVFXDesign](../../../Assets/SkillVFXDesign.md) 2-1 · 2-2 · V2 | 폴더 · 이름 · 피벗 · 팀 색 없음 · R0 = 2 · ① 예고 · ③ 착탄(1.8초 · ≤ 2.2) | 4-3 · 4-4 |
| [UIAssetGuide](../../../Assets/UIAssetGuide.md) 「절대 규칙」 · 「아이콘」 · 「Unity Sprite Import 설정」 · 「에셋 명명 규칙」 · 「폴더 구조」, [CommonAssetGuide](../../../Assets/CommonAssetGuide.md) 「비주얼 방향」 | 1024² 투명 · 64px 이하 가독 · Sprite Import · `ui_icon_*` · 카툰 · 선명한 색 | 4-1 |
| WORKFLOW [5-2] 「에디터 스크립트 최소 유지 기준」 · CLAUDE 규칙 1 | 생성용 에디터 스크립트를 저장소에 넣지 않는 근거 | 3절 · U-2 |
| `.claude/mistakes.md` 2026-10-07 · 2026-10-12 · 2026-10-10 · 2026-08-24 | 씬 자동 저장 · Unity 로그 머리의 인증 필드 노출 · 늘어나는 로그 무제한 읽기 · 검증 안 된 품질 주장 전파 | 8절 |

---

## 1. 결정

### 1-1. 사용자 결정 (2026-11-29, 메인 세션 질문 응답) `[사용자 결정]`

| # | 질문 | 사용자 답(원문 요지) | 이 Plan에서의 뜻 |
|---|---|---|---|
| D-1 | 반영 범위 | 「파일만 Assets에」 | 아이콘 · 사운드 · 예고 · 착탄 프리팹을 **규약 폴더에 파일로** 넣는다. 스킬 자산 칸 · SoundConfig · AudioManager 목록에 **연결하지 않는다.** 사용자가 PC에서 보고 듣고 채택한 것만 이후 연결. 설정 도구 문제(Research 2-5 · Q-5)는 **연결 단계로 미룬다** |
| D-2 | 메테오 몸체 | 「그대로 두기」 | 기존 `vfx_meteor_body.prefab` 유지, 예고 · 착탄만 만든다. 문서 불일치(「미제작」 — Research 4-2 표)는 **이번 작업 마무리(WORKFLOW [11]) 때 정정** |
| D-3 | UI 클릭음 | 「파일만」 | 게임 안 재생 연결(호출 코드 · Login 씬 목록)은 **별도 작업**으로 미룬다 |
| D-4 | 아이콘 샘플 | 「수액늪은 사용안하는데? 메테오 공습 그리고 순풍으로해줘」 | `Skill_Spirit_Meteor` · `Skill_Human_AirStrike` · `Skill_Trans_ForestTailwind` 3개 |

이전 결정(같은 날 — Research 서두): task 문서 작성, 사운드는 샘플(UI 클릭 1 + 유닛 공격음 1~2), 아이콘 샘플 2~3. 상위 목적: 다른 AI 없이 코드로 만든 에셋이 쓸 만한 품질인지 시험.

### 1-2. Research 7절 질문의 처리

| Research | 처리 |
|---|---|
| Q-1 몸체 · 문서 정정 | D-2로 닫힘 — 몸체 그대로, 정정은 11절 |
| Q-2 아이콘 이름 · 폴더 | **U-1** — 결정됨(a안, 10절) |
| Q-3 샘플 스킬 · 연결 여부 | D-4 · D-1로 닫힘 — 3개 · 파일만 |
| Q-4 사용자 PC 자산 = 저장소? | 이번 작업은 자산을 고치지 않아 영향 없음. 수액 늪 발언 불일치만 **U-8**에 기록 |
| Q-5 설정 도구 | D-1로 연결 단계에 미룸 |
| Q-6 UI 클릭음 재생 | D-3으로 닫힘 — 파일만 |
| Q-7 보정 도구 거칠지 | **U-5** (4-2 제안) |
| Q-8 예고를 사본 수정 / 새로 | **U-6** — 결정됨(새로 구성, 10절) |
| Q-9 링 q 값 | **U-3** — 결정됨(새 텍스처 · q = 0.94, 10절) |
| Q-10 공격음 2개 · 연결 | 메인 세션 접근 C(총기 중 · 날붙이 중) · D-1로 연결 안 함 |
| Q-11 생성물을 처음 어디에 | D-1로 닫힘 — Research 5절 선택지 3(정식 폴더 · 정식 이름, 칸 연결 없음) |
| Q-12 착탄 레이어 구성 | **U-4** — 결정됨(6층 제안안, 10절) |

---

## 2. 산출물 (저장소에 새로 생기는 파일)

이름 열의 「규약」 = 문서가 이름을 이미 정함, 「결정」 = 이 Plan의 제안을 사용자가 고름(10절). 모든 파일은 짝 `.meta`와 함께 들어간다. 새 폴더는 폴더 `.meta`도 함께 들어간다.

| # | 경로 | 이름 근거 | 비고 |
|---|---|---|---|
| A-1 | `_Project/Sprites/UI/Icons/ui_icon_skill_meteor.png` | **결정**(U-1 a안) — `ui_icon_[이름]`(UIAssetGuide 「에셋 명명 규칙」) + 스킬 자산 이름 소문자, 폴더는 UIAssetGuide 「폴더 구조」 그대로 | 새 폴더 없음(기존 `Icons/`) |
| A-2 | `_Project/Sprites/UI/Icons/ui_icon_skill_airstrike.png` | 결정(U-1 a안) | |
| A-3 | `_Project/Sprites/UI/Icons/ui_icon_skill_foresttailwind.png` | 결정(U-1 a안) | |
| S-1 | `_Project/Audio/SFX/UI/sfx_ui_button_click.wav` | **규약** — VFXSFXGuide 「SFX 파일」 예시 · 「5. UI 사운드」 표 | 새 폴더 `UI/` + `UI.meta`(Research 3-1 — 지금 `SFX/`에 `Units/`뿐) |
| S-2 | `_Project/Audio/SFX/Units/sfx_gun_medium_attack.wav` | **규약** — 「공격음 묶음 파일」 · VFXSFXList 「유닛 공격 사운드」 Pistoleer 행 | |
| S-3 | `_Project/Audio/SFX/Units/sfx_blade_medium_attack.wav` | **규약** — 같은 표 SpearMan · LionKnight 행 | |
| V-1 | `_Project/Prefabs/VFX/Skills/vfx_meteor_warning.prefab` | **규약** — SkillVFXDesign V2 ① | |
| V-2 | `_Project/Prefabs/VFX/Skills/vfx_meteor_impact.prefab` | **규약** — SkillVFXDesign V2 ③ | |
| T-1 · T-2 | `_Project/Art/VFX/Meteor/vfx_meteor_warning_ring.png` · `vfx_meteor_warning_fill.png` | **결정**(U-7 · U-3) — 실제 VFX 텍스처가 `Art/VFX/<묶음>/`에 있다(`ls` — Pistoleer · Human · QuakeSpirit 등). 파일 이름은 제안. VFXSFXGuide 「폴더 구조」(`Sprites/Effects/`)와의 불일치는 11절 | 예고 링 · 채움(4-3 — 반드시 만든다). 새 폴더 `Meteor/` + `.meta` |
| T-n | `_Project/Art/VFX/Meteor/vfx_meteor_<용도>.png` (예: `_scorch`) | 결정(U-7) — 폴더 · 형식. 이름은 제안 | 착탄 층에 새 텍스처가 필요할 때만(4-4) |
| M-n | `_Project/Materials/VFX/Mat_VFX_<이름>.mat` (예: `Mat_VFX_MeteorWarnRing` · `Mat_VFX_MeteorWarnFill`) | **결정**(U-7) — 기존 `Mat_VFX_*` 관례. 이름은 제안 | 새 텍스처를 쓰는 레이어에만. 기존 재료는 고치지 않는다(「코드 계약」 5) |

- **저장소에 넣지 않는 것:** 생성용 Python 스크립트 · C# 에디터 스크립트(사본 `Assets/Editor/` 아래에만 둔다 — U-2), 사본 전용 `Assets/Editor/CloudBuildCheck.cs`(+ `.meta`), 사본의 `Library/` · `Logs/` · `Temp/` · `UserSettings/`, 미리보기 PNG · 측정 결과 파일.
- **재현성:** 저장소에 스크립트를 두지 않는 대신 각 에셋의 핵심 파라미터(색 값 · 크기 · 수명 · 파형 구성 · 길이 · 측정값)를 이 Plan의 결과 절에 기록한다.
- *(2026-11-30 — 위 두 줄 중 「생성용 Python 스크립트」는 U-2 결정 변경으로 저장소 `Tools/AssetGen/`에 보관한다(10절 U-2 · 13-6). C# 에디터 스크립트 · 사본 전용 파일 · 미리보기 · 측정 결과 파일을 넣지 않는 것은 그대로다. 결과 절(13절)의 재현용 값 기록도 그대로 한다.)*

---

## 3. 작업 흐름 · 담당 · 순서 `[메인 세션 접근]`

담당은 CLAUDE 규칙 3: 생성 스크립트 · 에디터 스크립트 · 프리팹 구성 = **game-programmer**, 에셋 표현 사양 브리프 = **asset-prompt-crafter**, 조율 · 검토 · 사용자 보고 = **메인 세션**, 문서 = **document-manager**.

| 순서 | 단계 | 담당 | 끝났다는 기준 |
|---|---|---|---|
| 0 | **사전 점검** — ① 저장소에 2절 경로가 하나도 없는지 확인(있으면 그 항목 멈추고 보고). ② 사본이 재사용할 재료 · 텍스처(4-3 · 4-4 표)의 `.meta` GUID가 저장소와 같은지 대조(다르면 사본을 저장소 기준으로 맞춘 뒤 진행 — 사본 쪽만 바꾼다). ③ 사본에서 Unity를 실행할 때 저장소 경로를 `-projectPath`로 쓰지 않는다 | game-programmer | 대조 결과 표(경로 · GUID 일치 여부) |
| 1 | **사양 브리프** — 4-1 · 4-2 · 4-3 · 4-4의 「모양 · 색 · 소리 성격」을 가이드 근거로 짧은 사양표로 만든다(Unity AI 프롬프트가 아니라 코드 생성용 사양) | asset-prompt-crafter | 에셋 8개 × (형태 · 색 값 · 크기/길이 · 근거 문서) 표 |
| 2 | 브리프 검토 · 확정 | 메인 세션 | 규격(2-2 · 길이 상한 등)과 충돌 없음 |
| 3 | **아이콘 3개** 생성(4-1) → 사본에 넣고 Unity가 `.meta` 생성 · Import 값 설정 | game-programmer | 5-1 정적 검사 통과 |
| 4 | **사운드 3개** 생성(4-2) → 사본에 넣고 Unity가 `.meta` 생성 | game-programmer | 5-1 정적 검사 통과 |
| 5 | **예고 · 착탄** — 필요한 텍스처 생성 · 임포트 → 재료 → C# 에디터 스크립트(사본 전용)로 ParticleSystem 프리팹 구성 · 저장(`PrefabUtility.SaveAsPrefabAsset` — Research 4-4 방법 A) | game-programmer | 5-1 정적 검사 통과 |
| 6 | **미리보기** — 아이콘 PNG(원본 · 64px · 128px 축소)를 메인 세션이 이미지로 확인, 사운드는 파형 그림 · 수치, VFX는 Xvfb + 소프트웨어 렌더 캡처 **시도** | game-programmer(캡처) · 메인 세션(확인) | 결과 기록(캡처 실패도 기록 — 작업 실패 아님) |
| 7 | **저장소로 복사** — 2절 목록에 있는 파일 · `.meta` · 새 폴더 `.meta`만, 경로 하나씩 「대상이 없을 때만」 복사(덮어쓰기 금지). 복사 뒤 저장소 `git status --short`로 **2절 목록 + task 폴더 외 변경 0** 확인 | game-programmer · 메인 세션 확인 | 변경 목록 = 2절 목록 |
| 8 | 사용자 PC 확인 안내(7절) | 메인 세션 | 사용자 판정 |
| 9 | 판정 뒤 문서 반영(11절 — WORKFLOW [7] 확인 뒤) | document-manager | `python Tools/check_docs.py` 0건 |

- 1 → 3~5는 브리프가 확정된 뒤 시작한다. 3 · 4 · 5는 서로 독립이라 순서를 바꿔도 된다.
- 사본에서 쓰는 Unity 명령 형태(제안): `-batchmode -projectPath <사본> -executeMethod <사본 전용 메서드> -quit -logFile <scratchpad 경로>`. 화면 캡처 시도(6단계)만 `-nographics` 없이 Xvfb 위에서 실행한다.
- 에디터 스크립트는 **씬을 열거나 저장하지 않는다**(빈 메모리 씬에서 GameObject를 만들고 프리팹으로 저장한 뒤 지운다). 기존 메뉴(`Hexiege/...`)는 부르지 않는다.

---

## 4. 에셋별 사양

### 4-1. 스킬 아이콘 3개

**생성:** Python + Pillow + numpy(Research 1-1 — 설치 확인), 1024 × 1024 RGBA PNG, 배경 알파 0. 4배 크게 그린 뒤 줄여 가장자리를 매끄럽게 하는 방식 등은 프로그래머 선택(결과에 기록).

| 항목 | 규격 | 근거 |
|---|---|---|
| 해상도 · 배경 | 1024 × 1024 · 투명 | UIAssetGuide 「절대 규칙」 |
| 모양 | 외곽선이 굵고 단순, 실루엣 명확 · 64px 이하에서 알아볼 수 있음(가는 선 · 복잡한 무늬 · 강한 그라데이션 피함) | UIAssetGuide 「아이콘」 |
| 비주얼 방향 | 카툰 · 밝고 친근 · 선명하고 진한 색 | CommonAssetGuide 「비주얼 방향」 |
| Import | Sprite (2D and UI) · Single · PPU 100 · Bilinear · ASTC(모바일) · Alpha Is Transparency ON | UIAssetGuide 「Unity Sprite Import 설정」 |

| 아이콘 | 그릴 대상 `[제안 — 문서 담당 · 브리프에서 확정]` | 색 방향 근거 |
|---|---|---|
| 메테오 | 불꼬리를 단 운석 하나(비스듬히 낙하) | Spirit 「마법 파티클 · 빛 에너지」(VFXSFXGuide 「종족별 스타일 가이드」) + 메테오의 불 · 화상(스킬 규칙 11) |
| 공습 | 폭격기 실루엣 + 아래로 떨어지는 폭탄 줄(직선 연속 폭격) | Human 「화약 · 금속 · 연기」, 스킬 규칙 29 |
| 숲의 순풍 | 바람 소용돌이 · 흐름선 + 나뭇잎(이동 속도 강화) | Transcendence 「자연 · 식물」, 스킬 규칙 13 수치 줄(숲의 순풍 이동 속도 1.3배) |

- **기존 그림풍과의 차이는 처음부터 인정한다.** 기존 UI는 AI 생성 그림(금속 질감 · 보석 · 반짝임 — Research 1-2)이다. 코드 그림이 이 풍을 얼마나 따라가는지가 이번 시험의 핵심 질문이며 판정은 사용자다.
- **저장 위치(U-1 결정):** 기존 아이콘과 같은 `Sprites/UI/Icons/` 바로 아래, 이름 `ui_icon_skill_meteor` · `ui_icon_skill_airstrike` · `ui_icon_skill_foresttailwind`.
- **Android ASTC 표기:** 기존 `ui_icon_gold.png.meta`는 Android 덮어쓰기 `overridden: 1` · `textureFormat: -1`(값의 뜻은 미확인 — **추정**: 자동). 가이드대로 ASTC를 명시할지 기존과 같게 둘지 → **U-9**(미결). 정해진 값과 실제 `.meta` 값을 결과에 적는다.
- 슬롯의 「테스트용 임시 라벨」(Research 2-1 · F-5)은 이번에 건드리지 않는다(연결 없음).

### 4-2. 효과음 3개

**생성:** numpy로 파형 합성 → **44100Hz · PCM 16bit · 모노** wav(ffmpeg/표준 wave 모듈로 기록). 보정 도구 입력 조건(Research 3-2 — 44100Hz · PCM16만)과 같다.

| 파일 | 길이 | 음색 | 근거 |
|---|---|---|---|
| `sfx_ui_button_click.wav` | **0.5초 이내** | 「매우 짧고 경쾌하게」 · 「경쾌한 클릭음」 | VFXSFXGuide 「오디오 길이 가이드」 · 「5. UI 사운드」 |
| `sfx_gun_medium_attack.wav` | 상한 **0.40초**(「소리가 들리는 길이」 기준, 하한 없음) | 「화약이 터지는 한 발 + 짧은 꼬리」, 옛날 화약총(Pistoleer — UnitAttackProfile 29 · 84행), 카툰 + 묵직함, **종족 색 없이 중립** | 「1. 유닛 공격 사운드」 상한표 · 「등급별 음색 방향」 · 「종족별 스타일 가이드」 공격음 예외 |
| `sfx_blade_medium_attack.wav` | 상한 **0.45초** | 「긴 날의 휘두름 · 베기, 금속 울림이 조금 더」(SpearMan 창 찌르기 · LionKnight 장검 베기가 함께 씀), 중립 | 같은 표 |

**음량 · 다듬기 — 보정 도구와 같은 기준을 생성 단계에서 맞춘다** (`Assets/Editor/Tools/SfxNormalizeCore.cs` 상수 — 문서 담당 `grep` 확인: `TargetLoudnessDb = -26.0`(59행) · `SoundThresholdDb = -40.0`(68행) · `GainDeadBandDb = 0.1`(96행), 피크 상한 -1dBFS · 앞 5ms · 뒤 30ms 여유 · 끝 10ms 페이드 · 가장 시끄러운 50ms 구간 RMS는 Research 3-2 인용).
- 체감 크기 = 가장 시끄러운 50ms 구간 RMS **-26dB**, 피크 **≤ -1dBFS**. 도구는 피크 상한에 걸리면 게인을 줄여 -26에 못 미친 채 둔다(같은 파일 537~543행) — 생성음도 피크 대 RMS 차이를 그 안에 들게 만들고, 못 맞추면 측정값 그대로 적는다.
- 「소리 구간」 판정은 도구와 같은 정의(피크 대비 -40dB를 넘는 첫 · 마지막 샘플)로 잰다.

**Q-7 처리 → U-5(미결 — 사용자 이의 없으면 아래 순서로 진행):** 먼저 아래 「대안」의 `dotnet` 측정을 **시도**하고, 빌드 · 실행이 안 되면 「추천」(생성 단계에서 같은 기준 + 측정값 기록)으로 진행한다. 어느 경우에도 보정 도구 메뉴는 돌리지 않는다. *(2026-11-29 — 메인 세션 전달 진행 순서)*
- **추천:** 보정 도구를 돌리지 않고, 생성 단계에서 위 기준을 맞춘 뒤 **측정값**(길이 · 소리 구간 길이 · 피크 dBFS · 50ms RMS dB · 채널 · 샘플레이트 · 비트)을 결과에 기록한다.
- **대안(측정 정밀도 강화):** `SfxNormalizeCore.cs`는 `System` 이름공간만 쓴다(`using System;` · `using System.Globalization;` — 40~41행, UnityEngine 참조 없음). 그래서 이 파일을 **scratchpad로 복사**해 작은 콘솔 프로그램으로 컴파일하면 도구와 **같은 계산 코드**로 생성 wav를 재거나 처리할 수 있다. 이 환경에 `dotnet`은 있고 `mcs` · `mono`는 없다(`which`) — 오프라인에서 빌드되는지는 **미확인**. 안 되면 추천안으로 돌아간다.
- **사용자 PC에서 도구 실행:** 언제든 가능(백업 폴더 · git 제외 — VFXSFXGuide). 이번 Plan 범위에는 넣지 않는다.

**Import:** 사본 Unity가 만든 기본 `.meta` 그대로. 문서에 오디오 Import 규격이 없다(Research 3-1). 기존 `sfx_littleknight_attack.wav.meta`(Research 3-1의 값)와 다른 칸이 있으면 결과에 적는다.

### 4-3. 메테오 바닥 예고 `vfx_meteor_warning`

**Q-8 처리 → U-6 결정: 처음부터 새로 구성한다** `[사용자 결정 2026-11-29 — 「새로 + 링 텍스처도 새로 (Recommended)」]`.
- 이유(제안 당시): ① 첫 `vfx_meteor_fall`의 링은 「2를 가운데로 둔 띠」(정점 2.00 · 흐린 꼬리 2.75 — VFXSFXGuide 「코드 계약」 17 조사 수치)라 2-2 규격에 맞추려면 링 크기 · 텍스처를 어차피 다시 정해야 한다. ② 사본 방식은 운석 레이어 3개 제거 + 링 3층 재조정이라 새로 만드는 것과 작업량 차이가 작다(**추정**). ③ 새로 만들면 기존 파일에 손대는 경로가 아예 없다(Research R-2). ④ SkillVFXDesign ①의 「사용자 작업 예정」 방식과 다르므로 사용자 확인이 필요하다.

**규격** (SkillVFXDesign V2 ① · 2-1 · 2-2, 「코드 계약」 1 · 10 · 16 · 17):

| 항목 | 값 |
|---|---|
| 루트 | 위치 0 · 회전 항등 · 배율 1, 피벗 = 조준점 바닥 |
| 모든 ParticleSystem(루트 포함) | **Looping OFF · Stop Action None · Scaling Mode Hierarchy**, Simulation Space Local, 스크립트 · AudioSource 없음, 팀 색 없음 |
| 길이 | **1.5초**(= 자산 `_warningVfxReferenceTime: 1.5` — Research 4-2) 동안 줄어 끝난다. 코드가 재생 속도를 「1.5 ÷ 착탄 지연」으로 맞춘다 |
| 층(결정 23 — 잠정) | ① **고정 링** — 바깥 가장자리 = **2.0**, 흐린 꼬리 ≤ **2.1** ② **수축 링** — 시작 크기 = 고정 링, 1.5초 동안 0으로 ③ **채움 빛** — 반경 **≥ 1.8**, 흐린 끝 ≤ 2.1 |
| 바닥 높이 | 바닥에 눕는 층 로컬 Y ≥ 0(층끼리 겹쳐 깜빡이지 않게 조금씩 다르게 — 값은 결과에 기록) |
| 렌더러 | 바닥에 눕는 방식(첫 `vfx_meteor_fall` 링과 같은 렌더 모드 — Research 4-3 「렌더 모드 2」), **Max Particle Size 상한**이 큰 링을 자르지 않도록 값을 정하고 기록 |
| 색 | Start Color로만 입힌다(공용 재료 수정 금지). 색 방향은 브리프(불 · 경고 계열 — **제안**) |

**Q-9 처리 — 링 텍스처와 q 값 → U-3 결정** `[사용자 결정 2026-11-29 — 「새로 + 링 텍스처도 새로 (Recommended)」]`:
- **채택: 링 · 채움용 텍스처를 코드로 새로 그린다**(T-1 · T-2 · M-n). 띠 바깥 가장자리 **0.94** · 페이드 끝 **0.98**(아래 계산 예)이 구현 기준이다. 링 띠의 바깥 가장자리 비율 q를 **그릴 때 정해** 측정 문제를 없앤다. 계산 예: 띠 바깥 가장자리를 반폭의 0.94에, 알파 0까지 떨어지는 끝을 0.98에 두면 입자 크기 = 2 × 2 ÷ 0.94 ≈ **4.26**, 바깥 가장자리 = 0.94 × 2.13 ≈ **2.00**, 흐린 끝 = 0.98 × 2.13 ≈ **2.09**(≤ 2.1). (문서 담당 계산 — 화면 실측 아님.) 채움 빛도 「반폭 0.9까지 고른 밝기 → 0.98에서 0」처럼 그려 「≥ 1.8」을 정의로 만족시킨다.
- **기각된 대안(2026-11-29 — U-3 결정으로 쓰지 않음, 기록용): 기존 `Mat_VFX_Ring`(`vfx_shock_ring.png`)을 그대로 쓰고 q를 고른다.** 측정(Research 4-3): 정점 0.70~0.75 구간 0.99 · 0.80~0.85 구간 0.57 · 0.95~1.00 구간 0.04. 예: q를 알파 약 0.5 지점(0.80~0.85 구간 안 — 정확한 위치 미측정)으로 잡아 q ≈ 0.83이면 입자 크기 ≈ 4.82 · 반폭 2.41 → R0 × 1.05 = 2.1은 텍스처 반폭 약 0.87에 해당하므로 **0.87 바깥의 알파가 눈에 띄면 흐린 꼬리 규격을 넘는다**(0.85~0.95 구간 알파는 미측정). 쓰려면 이 구간을 먼저 재야 한다. 채움에 쓸 `vfx_soft_glow.png`의 밝기 분포도 미측정.
- 어느 쪽이든 결과 절에 **q · 입자 크기 · 바깥 가장자리 · 흐린 끝**의 계산값과 텍스처 측정값을 적는다.

### 4-4. 메테오 착탄 폭발 `vfx_meteor_impact`

**규격** (SkillVFXDesign V2 ③ · 2-1 · 2-2 「적용 범위」, 「코드 계약」 1 · 5 · 6 · 10 · 16):

| 항목 | 값 |
|---|---|
| 루트 · 공통 | 4-3과 같음(회전 항등 · 배율 1 · Hierarchy · 팀 색 없음 · 스크립트 · AudioSource 없음) |
| 재생 | 1회 — 모든 ParticleSystem **Looping OFF · Stop Action None**, 스스로 파괴하지 않음(풀 재사용 — 「코드 계약」 1) |
| 길이 | **1.8초** — 마지막 입자까지 1.8초 안에 사라진다(풀은 입자가 모두 사라지면 반환 — 「코드 계약」 1). 폭발의 시작은 재생 직후(= 피해 · 화상 시작 순간) |
| 크기 | 결정 25 — 폭발 · 파편이 **≤ 2.2**(R0 × 1.1). 바닥 자국 · 충격파처럼 경계로 읽히는 층도 2.2 안 |
| 높이 | 바닥 층 로컬 Y ≥ 0, 카메라를 보는 빌보드는 **중심 높이 ≥ 0.05 + (크기 ÷ 2) × cos 55°**(「코드 계약」 10) |
| 재료 | 기존 공용 재료를 Start Color로 착색해 재사용, 새 텍스처가 필요한 층만 T-n · M-n. 따뜻한 색 불티는 `Mat_VFX_GlowAdditive`(흰 텍스처) — `Mat_VFX_SharpSpark`(청록) 쓰지 않음(「코드 계약」 6). `Mat_VFX_Cannonball`은 메시 전용이라 평면 입자에 쓰지 않음(SkillVFXDesign V2 「프롬프트 쪽 잘못」) |

**Q-12 처리 — 층 구성 → U-4 결정: 아래 6층** `[사용자 결정 2026-11-29 — 「6층 제안안 (Recommended)」]` (재료 후보는 Research 4-3 표):

| 층 | 역할 | 재료 후보 | 시간(대략 — 브리프 · 구현에서 확정) |
|---|---|---|---|
| Flash | 착탄 순간 하얀 · 노란 섬광 | `Mat_VFX_GlowAdditive` | 0 ~ 0.15초 |
| Fireball | 불덩이가 부풀었다 꺼짐 | `Mat_VFX_Flame` | 0 ~ 0.6초 |
| Shockwave | 바닥을 따라 퍼지는 고리, 2.2에서 멈춤 | 새 링 텍스처(4-3 T-1 재사용) 또는 `Mat_VFX_Ring` | 0 ~ 0.4초 |
| Debris · Embers | 튀었다 떨어지는 불티 · 돌 조각, 2.2 안 | `Mat_VFX_GlowAdditive`(불티) · `Mat_VFX_Smoke`(어두운 조각 — 착색) | 0 ~ 0.9초 |
| Smoke | 천천히 부풀며 감속하는 연기 퍼프(승인된 방식 — 「코드 계약」 5 `Dust_Puffs` · `Smoke_Puff`) | `Mat_VFX_Smoke` · `Mat_VFX_PuffCloud` | 0.15 ~ 1.8초 |
| Scorch | 바닥 그을음 자국이 옅어짐 | 새 텍스처(T-n) 또는 생략 | 0 ~ 1.8초 |

- 화상 표현은 만들지 않는다 — InfernoSpirit 화상 재사용(SkillVFXDesign V2 「화상」 행).

---

## 5. 검증 방법

### 5-1. 정적 검사 (이 환경 — game-programmer 실행 · 메인 세션 확인)

| 대상 | 확인 값 |
|---|---|
| 아이콘 PNG | 1024 × 1024 · RGBA · 네 귀퉁이 · 바깥 테두리 알파 0 · 64px · 128px 축소본 존재 |
| 아이콘 `.meta` | textureType Sprite · spriteMode Single · PPU 100 · filterMode Bilinear · alphaIsTransparency ON · Android 설정(U-9 결과) |
| wav | ffprobe: `pcm_s16le` · 44100Hz · 1채널, 전체 길이 · 소리 구간 길이(-40dB 기준) ≤ 상한, 피크 dBFS ≤ -1, 50ms RMS dB(목표 -26) |
| 프리팹 YAML | ParticleSystem마다 반복 꺼짐 · Stop Action None · 길이 · 크기 조절 모드 · 시뮬레이션 공간, 루트 회전 항등 · 배율 1, AudioSource · MonoBehaviour 0개, 참조 재료 GUID가 저장소에 존재 |
| 크기 계산 | 예고: q · 입자 크기 · 바깥 가장자리(= 2.0) · 흐린 끝(≤ 2.1) · 채움(≥ 1.8) · 수축 시작 = 고정. 착탄: 층별 최대 도달 거리(시작 크기 · 속도 · 수명 · Shape 반경으로 계산) ≤ 2.2 · 마지막 입자 소멸 ≤ 1.8초 |
| 저장소 변경 | 복사 뒤 `git status --short` = 2절 목록 + task 폴더뿐, `Assets/Editor/CloudBuildCheck.cs` 없음 |

- YAML 숫자를 Unity 설정 이름으로 읽는 해석(예: `scalingMode: 0` = Hierarchy)은 Research 4-2 각주의 대조 근거를 따른다. 새 해석이 필요하면 근거를 함께 적는다.

### 5-2. 미리보기 (이 환경)

- 아이콘: 메인 세션이 PNG를 이미지로 열어 보고 사용자에게 보여 준다(원본 + 64px).
- 사운드: Claude는 들을 수 없다(Research 1-2). 파형 그림 · 수치만 보여 준다.
- VFX: Xvfb + Mesa 소프트웨어 렌더로 사본 Unity 화면 캡처를 **시도**한다. 실패해도 작업 실패가 아니며 시도 방법 · 결과를 기록한다. 캡처가 되더라도 「보기 좋음」 판정 근거로 쓰지 않는다(사용자 판정 전 품질 주장 금지 — 8절 R-7).

### 5-3. 사용자 판정 (사용자 PC — 7절)

보기 · 듣기 품질, 기존 그림풍과의 어울림, 채택 여부.

---

## 6. 테스트 항목 ↔ 진단 로그 (WORKFLOW [4] 「테스트 항목 진단 로그 규칙」)

이번 변경에는 게임 코드 · 연결이 없어 **게임 실행 중 로그로 판정할 수 있는 항목이 없다.** 아래 이유를 사용자에게 알린다(메인 세션이 테스트 안내에 옮긴다). 새 진단 로그는 넣지 않는다.

| 테스트 항목 | 로그 이름 | 남기는 시점 | 정상 판정 값 | 로그로 판정 불가 — 이유 |
|---|---|---|---|---|
| 아이콘 3개 모양 · 64px 가독성 · 그림풍 | — | — | — | 스킬 자산 `_icon` 칸에 연결하지 않아(D-1) 게임 화면에 나오지 않는다. Unity 에디터 미리보기 육안 판정 |
| 효과음 3개 음색 · 길이감 · 크기 | — | — | — | SoundConfig · AudioManager 목록에 연결하지 않아(D-1 · D-3) 게임에서 재생되지 않는다. 파일 청취 판정 · 수치는 5-1 |
| 예고 링 모양 · 1.5초 수축 · 끝 시점 | — | — | — | 메테오 「발동 VFX」 칸이 빈 채라(D-1) 게임에서 재생되지 않는다(재생돼도 `[SKILL-METEOR]` 로그는 재생 여부만 남기고 모양은 남기지 않는다). Prefab Mode 육안 판정 · 크기는 5-1 계산 |
| 착탄 폭발 모양 · 1.8초 · 크기 | — | — | — | 같은 이유(「착탄 VFX」 칸 빈 칸). Prefab Mode 육안 판정 · 크기 · 길이는 5-1 계산 |

- **연결 단계에서 쓸 기존 로그(참고):** VFXSFXGuide 「코드 계약」 16의 `[SKILL-METEOR]` `MeteorVfxSkipped`(칸 비면 `Reason=NoPrefab`) · 회귀 스위트 M-T1(채워진 칸의 반복 계약 검사). 이번 작업에서는 해당 없음.

---

## 7. 사용자 PC 확인 절차 (짧게) `[메인 세션이 [6] 안내로 옮긴다]`

1. 저장소 변경을 받은 뒤 Unity를 연다(새 파일 가져오기).
2. 아이콘: Project 창에서 PNG 3개를 골라 Inspector 미리보기로 본다(작게 줄였을 때도).
3. 소리: wav 3개를 골라 Inspector 재생 버튼으로 듣는다.
4. 이펙트: `vfx_meteor_warning` · `vfx_meteor_impact`를 더블 클릭해 Prefab Mode에서 Scene 창의 파티클 재생(Play/Restart)으로 본다. **값을 바꾸지 않는다** — Prefab Mode의 자동 저장이 켜져 있으면 바꾼 값이 프리팹에 저장된다. 씬에 끌어다 놓아 보는 경우 씬을 저장하지 않는다.
5. 각 에셋마다 「채택 / 고쳐서 다시 / 버림」과 이유를 알려 준다.

- 조준 원과의 크기 비교는 칸에 연결해야 게임에서 볼 수 있다 — 이번에는 5-1 계산으로만 확인한다.
- 로그 업로드는 없다(6절 — 판정할 로그가 없다).

---

## 8. 위험

| # | 위험 | 근거 | 대응 |
|---|---|---|---|
| R-1 | 씬 자동 저장 · 저장소 변경 | `.claude/mistakes.md` 2026-10-07 · Research R-1 | 저장소에서 Unity를 실행하지 않는다 · 사본에서도 씬을 열거나 저장하지 않는다 · 기존 `Hexiege/...` 메뉴를 부르지 않는다 · 복사 뒤 `git status`로 변경 목록 대조(3절 7단계) |
| R-2 | 기존 파일 덮어쓰기 | Research R-2, CLAUDE 규칙 1 · 6 | 사전 점검(0단계)과 복사 때 경로마다 「대상 없음」 확인, 있으면 그 항목 멈추고 보고. 폴더 통째 복사 · 동기화 명령을 쓰지 않는다 |
| R-3 | 사본 전용 파일이 저장소로 샘 — `Assets/Editor/CloudBuildCheck.cs`(+ `.meta`) · 생성용 에디터 스크립트 · 사본 Library | 메인 세션 확인(사본에 `CloudBuildCheck.cs` 있음 — 저장소에 없음) | 복사는 2절 목록에 적힌 경로만(허용 목록 방식). 생성용 에디터 스크립트는 사본 `Assets/Editor/` 아래 별도 폴더에 둔다. 복사 뒤 `git status`에 `Assets/Editor/` 경로가 없어야 한다 |
| R-4 | 사본과 저장소의 차이 — 재사용 재료 · 텍스처 GUID가 다르면 저장소에서 참조가 끊김 | 사본은 이전 시점 사본(생성 시점 미확인) | 0단계 GUID 대조. 새 GUID가 저장소의 기존 GUID와 겹치지 않는지도 확인 |
| R-5 | Unity 로그 출력 | `.claude/mistakes.md` 2026-10-12(머리의 인증 필드) · 2026-10-10(늘어나는 로그) | `-logFile`을 scratchpad에 두고, 필요한 줄만 거른 뒤 출력 — 시작 머리 · 명령줄 · token/auth/credential/password/secret 포함 줄은 출력하지 않는다. 끝난 파일만 정해진 크기로 읽는다 |
| R-6 | scratchpad가 지워짐 | 환경 안내(Research 5절) | 검사가 끝나면 바로 복사(7단계). 파라미터는 Plan 결과 절에 기록 |
| R-7 | 검증 안 된 품질 주장 전파 | `.claude/mistakes.md` 2026-08-24 · Research R-4 | 사용자 판정 전에는 「쓸 만하다」를 어떤 상설 문서 · 메모리에도 적지 않는다. 정적 검사 통과 ≠ 보기 · 듣기 좋음 |
| R-8 | 나중 연결 때 설정 도구가 칸을 지움 | Research 2-5 | 이번 해당 없음(D-1). 연결 작업의 Research에서 다룬다 |
| R-9 | 이름을 나중에 바꾸면 GUID 연결이 끊김 | Research R-5 · VFXSFXGuide 「SFX 파일」 마지막 줄 | U-1 · U-7을 생성 전에 정한다. 이번에는 아직 아무 데도 연결되지 않아, 사용자가 Unity 안에서 이름을 바꾸면 GUID가 유지된다 |

---

## 9. 바꾸지 않는 것

- 게임 코드(`Assets/_Project/Scripts/**`) · 에디터 도구(`Assets/Editor/**` — 보정 도구 · 설정 도구 포함) · 씬(`Game.unity` · `Login.unity` 등).
- 스킬 자산 33개(`_icon` · 메테오 VFX 칸 · `_warningVfxReferenceTime` 등) · `SoundConfig.asset` · `SkillLoadoutConfig.asset`.
- 기존 프리팹 `vfx_meteor_fall` · `vfx_meteor_body`, 공용 재료 `Mat_VFX_*`, 기존 텍스처 · 아이콘 · wav.
- 상설 문서(VFXSFXList · SkillVFXDesign · VFXSFXGuide · AssetList 등)와 에이전트 메모리 — 사용자 판정 뒤 11절에서.
- Research.md · Testcase.md(이번에 만들지 않음).
- Research 6절 범위 밖 발견 F-2 · F-3 · F-4 · F-5(F-1은 D-2로 11절에 포함).

---

## 10. 미결 · 사용자 확인 항목 `[사용자 확인]`

사용자 결정(2026-11-29, 메인 세션 질문 응답)을 각 행 「결정」 열에 적었다. 원문은 선택지 이름 그대로다.

| # | 질문 | 추천 · 선택지 | 결정 | 생성 전에 필요? |
|---|---|---|---|---|
| U-1 | 아이콘 이름 · 폴더(Research Q-2) | **a.** `Sprites/UI/Icons/ui_icon_skill_<스킬>.png` — UIAssetGuide 「폴더 구조」(`Icons/ ← ui_icon_*.png`) 그대로, 문서 수정 없음, 대신 스킬 아이콘 33개가 늘면 한 폴더에 섞임. **b.** `Sprites/UI/Icons/Skills/ui_icon_skill_<스킬>.png` — 메인 세션 예시, 스킬 아이콘만 모아 찾기 쉬움, 대신 UIAssetGuide 폴더 표에 하위 폴더를 더해야 함(채택 시 11절). `<스킬>` 토큰 = 스킬 자산 이름의 소문자(`meteor` · `airstrike` · `foresttailwind`) 제안 | **결정: a** — 사용자 「Sprites/UI/Icons/ (Recommended)」. `Sprites/UI/Icons/ui_icon_skill_meteor.png` · `_airstrike` · `_foresttailwind`, UIAssetGuide 폴더 표 그대로(문서 갱신 불필요) | 예 → 닫힘 |
| U-2 | 생성 스크립트 보관 위치 | **추천: scratchpad에만**(CLAUDE 규칙 1 — 요청하지 않은 파일, WORKFLOW [5-2] 「필요할 때 다시 작성」), 핵심 파라미터는 Plan 결과 절에 기록. **대안:** 저장소(예: `Tools/` — 지금 `check_docs.py`가 있는 폴더)에 Python 생성 스크립트를 보관해 그대로 다시 돌릴 수 있게 함. C# 에디터 스크립트를 저장소 `Assets/Editor/`에 두는 것은 [5-2] 진입점 표 등록이 필요해 추천하지 않음. scratchpad는 지워질 수 있다(R-6) | **결정 변경(2026-11-29): 저장소 `Tools/AssetGen/`에 Python 생성 스크립트를 보관한다** — 사용자 「저장소에 보관하자」. 생성 · 측정 중에는 추천안(scratchpad에만)으로 진행했고, 판정 뒤 바꿨다. 바꾼 이유: scratchpad는 지워질 수 있고(R-6) 결과 절의 값만으로는 같은 그림 · 소리를 다시 만들기 어렵다 — 앞으로 UI 아이콘 · 효과음을 같은 방식으로 계속 만들 계획이라(13-1) 스크립트가 재사용 대상이 됐다. 대상 6개(13-6). C# 에디터 스크립트(프리팹 구성)는 저장소에 넣지 않는다 — 이유는 위 「대안」 줄 그대로 | 닫힘 |
| U-3 | 예고 링 q 값(Research Q-9) | **추천: 새 링 · 채움 텍스처를 코드로 그려 q를 정의로 고정**(4-3 계산 예 q = 0.94). 대안: 기존 `vfx_shock_ring.png` + 알파 기준 선택(먼저 0.85~0.95 구간 측정 필요) | **결정: 새 텍스처** — 사용자 「새로 + 링 텍스처도 새로 (Recommended)」(U-6과 한 질문). 바깥 가장자리 0.94 · 페이드 끝 0.98(바깥 ≈ 2.00 · 꼬리 ≤ 2.1). 기존 `Mat_VFX_Ring` 재사용안은 기각된 대안(4-3) | 예 → 닫힘 |
| U-4 | 착탄 층 구성(Research Q-12) | 4-4 표 6층 추천안. 빼거나 더할 층 | **결정: 6층** — 사용자 「6층 제안안 (Recommended)」. 섬광 · 화염구 · 충격파 링 · 파편/불티 · 연기 · 바닥 그을림 | 예 → 닫힘 |
| U-5 | 보정 도구(Research Q-7) | **추천:** 생성 단계에서 같은 기준 + 측정값 기록. **대안:** `SfxNormalizeCore.cs` 사본을 `dotnet`으로 컴파일해 같은 계산으로 측정 · 처리(빌드 가능 여부 미확인) | **닫힘 — `dotnet` 측정 성공.** `SfxNormalizeCore.cs` 사본을 콘솔 프로그램으로 빌드해 건식 실행(파일 쓰기 없음) → 세 파일 모두 `outcome=NoChange`(도구를 돌려도 바뀌지 않음). 값은 13-4 *(2026-11-30 — 직전 「미결 — 사용자 이의 없으면 `dotnet` 측정을 먼저 시도…」)* | 닫힘 |
| U-6 | 예고를 새로 구성(Research Q-8) | **추천: 새로 구성**(4-3 이유). SkillVFXDesign ①의 「`vfx_meteor_fall`에서 운석 레이어 제거 — 사용자 작업 예정」 방식은 쓰지 않음 — 채택 시 11절에서 그 문장 정정 | **결정: 새로 구성** — 사용자 「새로 + 링 텍스처도 새로 (Recommended)」. 11절에서 SkillVFXDesign ① 정정 | 예 → 닫힘 |
| U-7 | 새 텍스처 · 재료의 폴더 · 이름 | 텍스처 `Art/VFX/Meteor/vfx_meteor_<용도>.png`(실제 관례) vs VFXSFXGuide 「폴더 구조」의 `Sprites/Effects/`(문서 규약 — 실제 VFX 텍스처는 그곳에 없음, `Sprites/Effects/`에는 `tex_rally_point_wave.png` 하나 — `ls`). 재료 `Materials/VFX/Mat_VFX_Meteor<용도>.mat` | **결정: `Art/VFX/Meteor/` + `Materials/VFX/`** — 사용자 「Art/VFX/Meteor/ + Materials/VFX/ (Recommended)」. VFXSFXGuide 「폴더 구조」(`Sprites/Effects/` — 52행)와의 불일치는 11절 정정 후보 | 예 → 닫힘 |
| U-8 | 수액 늪 사용 여부 불일치(Research Q-4 관련) — **기록만** | 사용자 「수액늪은 사용안하는데?」(2026-11-29) ↔ 저장소 `Skill_Trans_SapSwamp.asset` 20행 `_isAvailable: 1`(Research 2-4 — 사용 가능 14개에 포함). 사용자 PC 자산 상태 · 로드아웃 의도는 미확인. 이번 작업에 영향 없음 — 정리할지는 별도로 | 기록만(결정 대상 아님) | 아니오 |
| U-9 | 아이콘 Android 압축 표기 | 가이드대로 ASTC 명시 vs 기존 `ui_icon_gold`와 같게(`overridden: 1` · `textureFormat: -1`) | **실제 반영: 기존 `ui_icon_gold`와 같게** — 새 아이콘 3개의 `.meta`는 GUID 줄을 빼면 `ui_icon_gold.png.meta`와 한 글자도 다르지 않다(`diff`, 2026-11-30 문서 담당). 사용자가 따로 고르지 않았으므로 「결정」이 아니라 「기존과 같음」이다. 같은 대조로 **필터가 Point(`filterMode: 0`)** 라는 것도 드러났다 — UIAssetGuide 「Unity Sprite Import 설정」의 Bilinear와 다르다(13-5) *(2026-11-30 — 직전 「미결 — 이 Plan에 추천안이 없다」)* | 아니오(Import만 — 사용자 PC에서도 바꿀 수 있음) |

---

## 11. 테스트 통과 뒤 반영할 문서 `[이번 작업에서는 고치지 않는다 — WORKFLOW [7] 확인 뒤]`

목록만 둔다. 반영 범위는 사용자 판정(채택 · 보류 · 버림)에 따라 정한다.

| 문서 | 반영할 것 |
|---|---|
| `Docs/Assets/VFXSFXList.md` | 「스킬 발동 이펙트」 메테오 행(「칸 준비됨 · 미제작」 → 몸체 있음 · 연결됨, 예고 · 착탄 파일 상태), 「UI 사운드」 버튼 클릭 행, 「유닛 공격 사운드」 Pistoleer · SpearMan · LionKnight 행(파일 있음 · 칸 미연결) |
| `Docs/Assets/SkillVFXDesign.md` | V2 제목 · ① · ② · ③ 행 · 「자산 값」 줄(「세 칸은 비어 있다」 정정 — D-2), ①의 만드는 방법(U-6 결정 — 「`vfx_meteor_fall`에서 운석 레이어 제거 — 사용자 작업 예정」 → 새로 구성 · 새 링 텍스처), 5절 열린 항목 중 Rock_Core 관련(지울 바위 구체가 없음 — Research 4-2) |
| `Docs/Assets/VFXSFXGuide.md` | 「코드 계약」 16 첫 단락 「미제작, 세 칸 모두 비어 있다」 정정(D-2). 「폴더 구조」(52행 `Sprites/Effects/` ← VFX용 텍스처)와 실제 위치(`Art/VFX/<묶음>/` — 이번 `Art/VFX/Meteor/` 포함, U-7 결정)의 불일치 정정 후보 |
| `Docs/Assets/AssetList.md` | UI 「Icons」 행에 스킬 아이콘(채택분) |
| 에이전트 메모리 | asset-prompt-crafter `MEMORY.md` 273~276행 몸체 상태(Research 4-2 표), 코드 생성 방식의 결과(사용자 판정 원문과 함께) — WORKFLOW [9] |
| 이 Plan | 결과 절(파라미터 · 측정값 · 캡처 시도 결과 · 사용자 판정) |

---

## 12. 변경 이력

| 날짜 | 내용 |
|---|---|
| 2026-11-29 | 최초 작성 — 사용자 결정 D-1~D-4 · 메인 세션 접근 A~I 반영, 문서 담당 제안: Q-8 새로 구성 · Q-9 새 텍스처(q 정의 고정) · Q-7 대안(`SfxNormalizeCore.cs` dotnet 측정) · Q-12 6층 추천안 |
| 2026-11-29 | 사용자 결정 반영(메인 세션 질문 응답) — U-1 a안(`Sprites/UI/Icons/` 바로 아래) · U-3 · U-6 새로 구성 + 새 링 · 채움 텍스처(0.94 · 0.98, 기존 `Mat_VFX_Ring` 재사용안 기각) · U-4 6층 · U-7 `Art/VFX/Meteor/` + `Materials/VFX/`. U-2 · U-5는 「이의 없으면 추천안」, U-9는 추천안 없어 미결. 고친 절: 상태 줄 · 1-2 · 2 · 4-1 · 4-2 · 4-3 · 4-4 · 10 · 11(UIAssetGuide 행 삭제 — U-1 a안이라 해당 없음, VFXSFXGuide 폴더 구조 정정 후보 추가) |
| 2026-11-29 | 구현 · 생성 · 저장소 반영(커밋 `ce1cd2f`, 30개 파일) · 사용자 PC 1차 판정. 사용자 판정 원문: 「기존 이미지에 비해서 조금 단순한 느낌은 있지만 이정도면 괜찮을거같아」 · 「사운드도 버튼 사운드정도로는 괜찮고」 · 「메테오도 이정도면 괜찮을거같은데 이미 vfx_meteor_fall이 있어서 이걸 쓰는게 나을거같아」 · 「다음에 다른 vfx는 좀 더 테스트해보고, 사운드나 ui 이미지 정도는 제작해도될거같아」 · 「우선 삭제하지말구 놔둬보자」 · 「bgm 도 나중에 제작해볼거야 특별한 bgm 아니고 단순해도 괜찮으니 제작시도해볼거야」. 결정: 메테오 예고 = `vfx_meteor_fall` 파생 예고 전용 프리팹(별도 작업), 이번 `vfx_meteor_warning` 보관 · 미사용. **U-2 결정 변경** — 「저장소에 보관하자」 → `Tools/AssetGen/`(이유는 10절 U-2). 「Claude 코드 제작용 사양(브리프) 작성」을 asset-prompt-crafter 역할에 넣기 — 「넣어야할거같고」 |
| 2026-11-30 | 문서 반영(WORKFLOW [8]~[11]) — 상태 줄 · 2절 끝 · 10절 U-2 · U-5 · U-9 · 13절(결과) 추가. 상설 문서 · 메모리 반영 목록은 13-8 |

---

<a id="13-result"></a>
## 13. 결과 (2026-11-29 생성 · 판정, 2026-11-30 문서 반영)

**한 줄 요약:** 코드만으로 만든 아이콘 3 · 효과음 3 · 메테오 예고 · 착탄이 규격 검사를 통과했고, 사용자는 Unity에서 보고 듣고 「이 정도면 괜찮다」고 판정했다. 다만 **어느 칸에도 연결하지 않았다** — 게임 화면 · 게임 소리로는 아직 아무것도 바뀌지 않는다. 앞으로 **UI 아이콘 · 단순 UI · 버튼급 효과음은 이 방식으로 만들어도 된다**, VFX는 더 시험한다, BGM은 단순한 것을 나중에 시도한다.

> 근거 표기: 「문서 담당 재측정」 = 2026-11-30 이 문서를 쓰며 저장소 파일을 직접 다시 잰 값. 「메인 세션 전달값」 = 메인 세션 · game-programmer가 scratchpad 로그 · 캡처에서 얻어 넘긴 값(문서 담당이 그 자리에서 다시 재지 못함 — WORKFLOW 「검수·판정 작업과 수치 보고의 절차」 8). scratchpad 근거 파일은 지워질 수 있다(R-6).

### 13-1. 사용자 판정 · 결정 (원문, 2026-11-29)

| 대상 | 원문 | 뜻 |
|---|---|---|
| 아이콘 | 「기존 이미지에 비해서 조금 단순한 느낌은 있지만 이정도면 괜찮을거같아」 | 1차 판정 괜찮음. 기존 AI 그림보다 단순하다는 한계는 인정 |
| 효과음 | 「사운드도 버튼 사운드정도로는 괜찮고」 | UI · 버튼급 효과음으로는 괜찮음. 공격음 2종의 게임 안 채택은 연결 때 다시 듣고 정한다(**미정**) |
| 메테오 | 「메테오도 이정도면 괜찮을거같은데 이미 vfx_meteor_fall이 있어서 이걸 쓰는게 나을거같아」 · 「워닝사인으로 fall을 쓸건데 … 만약 fall을 사용하면 warning은 안쓰겠지」 | 예고는 `vfx_meteor_fall`을 쓴다 → 메인 세션 설명 뒤 결정: **`vfx_meteor_fall`을 복사해 운석 레이어 3개(Meteor_Core · Meteor_Fire · Meteor_Smoke)를 지운 예고 전용 프리팹을 별도 작업으로** 만든다(SkillVFXDesign V2 ① 원래 계획과 같은 방식). 몸체 = `vfx_meteor_body`(유지), 착탄 = 이번 `vfx_meteor_impact`. 이번 `vfx_meteor_warning`과 그 링 · 채움 텍스처 · 재료는 **미사용 · 보관** |
| 앞으로의 범위 | 「다음에 다른 vfx는 좀 더 테스트해보고, 사운드나 ui 이미지 정도는 제작해도될거같아」 · 「bgm 도 나중에 제작해볼거야 특별한 bgm 아니고 단순해도 괜찮으니 제작시도해볼거야」 | UI 이미지 · 효과음 = 이 방식으로 제작 가능, VFX = 추가 시험, BGM = 단순한 것 시도 예정 |
| 보관 | 「우선 삭제하지말구 놔둬보자」 | 이번 30개 파일은 쓰지 않는 것도 지우지 않는다 |
| 생성 스크립트 | 「저장소에 보관하자」 | U-2 결정 변경 → `Tools/AssetGen/`(13-6) |
| 역할 | 「넣어야할거같고」 | asset-prompt-crafter 역할에 「Claude 코드 제작용 사양(브리프) 작성」 추가(AGENTS · 에이전트 정의) |

- 주의: `vfx_meteor_fall`의 링 3층도 바닥에 눕는 방식(렌더 모드 2 — 문서 담당 YAML 확인)이라 아래 13-7의 「보이는 폭 = 크기 ÷ √2」 영향을 받을 수 있다. 예고 전용 프리팹 작업에서 **크기를 다시 잰다**(메인 세션 설명 — 아직 측정하지 않음).

### 13-2. 저장소에 들어간 파일 (커밋 `ce1cd2f`, 30개 — task 문서 2개 제외)

| 묶음 | 파일(짝 `.meta` 포함) | GUID | 상태 |
|---|---|---|---|
| 아이콘 | `Sprites/UI/Icons/ui_icon_skill_meteor.png` | `b2dac164a652f9512b2aaf2a56552d34` | 사용자 1차 판정 괜찮음 · 미연결 |
| | `Sprites/UI/Icons/ui_icon_skill_airstrike.png` | `69dcd718177fea90bb73f36c8dbc3c4f` | 같음 |
| | `Sprites/UI/Icons/ui_icon_skill_foresttailwind.png` | `ba9bdbb92d0c6d5ecb7bd6ad26a3a103` | 같음 |
| 효과음 | `Audio/SFX/UI.meta`(새 폴더) | `8475b59a083841bc0a4eef345b255541` | — |
| | `Audio/SFX/UI/sfx_ui_button_click.wav` | `066a7c76b9120a80b8919ccbdd437b20` | 청취 1차 괜찮음 · 미연결 |
| | `Audio/SFX/Units/sfx_gun_medium_attack.wav` | `66d8b5d89b9b69d30af93a3de4a5c10d` | 생성됨 · 보정 기준 충족 · 미연결 |
| | `Audio/SFX/Units/sfx_blade_medium_attack.wav` | `d4669185c283cb151927945a9fba3ee1` | 같음 |
| 메테오 | `Prefabs/VFX/Skills/vfx_meteor_warning.prefab` | `4647b7d9f3779a209825266225f13513` | **미사용 · 보관**(13-1) |
| | `Prefabs/VFX/Skills/vfx_meteor_impact.prefab` | `374ec923d526d39aab3f96798373c0a9` | 사용자 1차 판정 괜찮음 · 미연결 |
| | `Art/VFX/Meteor.meta`(새 폴더) | `44bf09514d10162c1a916bcde9ca209b` | — |
| | `Art/VFX/Meteor/vfx_meteor_warning_ring.png` | `89438cb700c60416381ab245bdb6c85d` | 예고 · 착탄 충격파가 함께 씀 |
| | `Art/VFX/Meteor/vfx_meteor_warning_fill.png` | `8e113dbd425ebb5c4bf37ac0b3e37d83` | 예고만 씀(보관) |
| | `Art/VFX/Meteor/vfx_meteor_scorch.png` | `12a2adb2f21ef71e0b7986d8fdcb2a12` | 착탄 그을림 |
| | `Materials/VFX/Mat_VFX_MeteorWarningRing.mat` | `03d0ad9d393ecbace9637793d40ea6d3` | 예고 링 · 착탄 충격파 |
| | `Materials/VFX/Mat_VFX_MeteorWarningFill.mat` | `88b32410fe8b6ae76be3c64e839b76b6` | 예고만(보관) |
| | `Materials/VFX/Mat_VFX_MeteorScorch.mat` | `691a90bb45aa9c8f9a911b3ce8d39602` | 착탄 그을림 |

- 경로 머리 `Assets/_Project/` 생략. GUID는 문서 담당이 각 `.meta`의 `guid` 줄을 읽은 값.
- 재료 3개는 알파 블렌드(`_Surface: 1` · `_SrcBlend: 5` · `_DstBlend: 10` — Ring 재료 확인, 브리프의 「알파 블렌드 권장」) · URP 파티클 Unlit. 기존 공용 재료는 고치지 않았다.
- 칸 연결 없음: 스킬 자산 `_icon` · 메테오 「발동 VFX」 · 「착탄 VFX」 · `SoundConfig` · AudioManager 목록 모두 그대로(D-1 · D-3).

### 13-3. 아이콘 — 재현용 핵심 값

- 사양: asset-prompt-crafter 브리프(scratchpad `assettrial/BRIEF.md` 1절 — 메인 세션 전달). **4096에 그려 1024로 축소**, 외곽선 `#0A0A0A` 20~24px, 주체 범위 100~924px, 주체당 3톤 이하 셀 셰이딩 + 위쪽 하이라이트 호 1 + 반짝이 1~2, 128 · 64 · 48px 축소에서 실루엣 구분.
- 메테오: 불꽃 꼬리 운석(머리 왼쪽 아래 · 꼬리 오른쪽 위), 불꽃 `#FF5A1F` · `#FF9A1F` · `#FFE14A`, 암석 `#6B4B7A` · `#43305A`, 정령 표식 `#8FE3FF`. 공습: 폭격기(−15°) + 폭탄 3발, 기체 `#8499AD`, 폭탄 띠 `#FFC93C`(순청색 금지 — Blue 팀 색). 숲의 순풍: 바람 리본 2줄 + 잎 2~3장, 잎 `#5BC236`, 리본 `#EAFBF2`.
- 형식: 1024 × 1024 RGBA, 배경 투명(5-1 정적 검사 — 메인 세션 전달).
- **Import = `ui_icon_gold`와 동일**(13-5).

### 13-4. 효과음 — 재현용 핵심 값 · 측정값

**측정값(문서 담당 재측정 2026-11-30 — numpy, 소리 구간 = 피크 대비 −40dB 기준):**

| 파일 | 형식 | 전체 길이 | 소리 구간 | 피크 | 가장 시끄러운 50ms RMS | 상한 |
|---|---|---|---|---|---|---|
| `sfx_ui_button_click` | 44100Hz · 16bit · 모노 | 0.123초 | **0.088초** | **−10.07 dBFS** | **−26.00 dB** | 0.5초 |
| `sfx_gun_medium_attack` | 같음 | 0.334초 | **0.299초** | **−16.30 dBFS** | **−26.00 dB** | 0.40초 |
| `sfx_blade_medium_attack` | 같음 | 0.406초 | **0.372초** | **−14.94 dBFS** | **−26.00 dB** | 0.45초 |

- **보정 도구 교차 측정:** `Assets/Editor/Tools/SfxNormalizeCore.cs` 사본을 `dotnet` 콘솔로 빌드한 건식 실행(파일 쓰기 없음 — scratchpad `assettrial/scripts/sfxcheck/Program.cs` 머리 주석) → 세 파일 모두 **`outcome=NoChange`** · 걸 게인 0dB · 피크 제한 없음 · 앞뒤 자르기 0, 공격음 2종 길이 경고 없음(`exceeds=False`). 문서 담당이 같은 빌드로 저장소 파일에 다시 실행해 같은 결과를 확인했다(2026-11-30).
- **wav `.meta` = `sfx_littleknight_attack.wav.meta`와 같다** — GUID 줄을 빼면 차이는 기존 파일에만 있는 `labels: - UnityAI` 2줄뿐(`diff`, 문서 담당).

**합성 구성(브리프 2절 기준 + 바꾼 값 — 값은 `Tools/AssetGen/sfx_synth.py`가 원본):**
- 클릭: 흰잡음 트랜지언트(2kHz 고역) + 삼각파 몸통 1800→1200Hz + 3.6kHz 밝기 층. **몸통 감쇠 τ 18 → 24ms**(브리프 대비 변경).
- 총: 크랙 잡음 + 화약 몸통(핑크잡음 150~1200Hz, 120~140ms에서 끊음) + 저음 쿵 160→70Hz(tanh 소프트클립) + 금속 울림 2.3k · 3.1kHz + 꼬리 잡음 + 초기 반사 2개. **꼬리 τ 90 → 140ms**(변경).
- 칼: 휘두름(대역 잡음 900→3500Hz 스윕 120ms) + 접촉 트랜지언트 + 금속 울림 + 저음 쿵. 금속 울림은 기본 1250Hz에 배음 비율 1 · 2.76 · 5.40 · 8.93 · **13.34**, τ **120** · 70 · 50 · 35 · 25ms, 레벨 **1 · 0.5 · 0.3 · 0.2 · 0.1**(변경 — 브리프는 배음 3개에 τ 5개를 적었고, 5번째 τ를 다음 배음 ×13.34에 배정한 것은 프로그래머 해석: `sfx_synth.py` 353~355행 주석. 기본 τ 95 → 120ms).
- 바꾼 이유(메인 세션 전달): 감쇠를 늘려 소리 구간을 목표 길이 근처로 맞추고, 피크 −1dBFS 안에서 RMS −26dB를 동시에 맞추기 위해.
- 청취: Claude는 들을 수 없다 — 파형 그림 · 수치까지만, 듣기 판정은 사용자(13-1).

### 13-5. Import 설정 대조

| 대상 | 실제 `.meta` | 가이드 | 차이 |
|---|---|---|---|
| 아이콘 3개 | `ui_icon_gold.png.meta`와 GUID 외 동일: `textureType: 8`(Sprite) · `spriteMode: 1`(Single) · PPU 100 · `alphaIsTransparency: 1` · **`filterMode: 0`** · Android `overridden: 1` · `textureFormat: -1` | UIAssetGuide 「Unity Sprite Import 설정」: Filter **Bilinear** · Compression **ASTC** | **필터가 Point(Unity 필터 값 0)** — 기존 아이콘과 같게 맞춘 결과 가이드와 다르다. Android `textureFormat: -1`의 뜻은 **미확인**(U-9). 어느 쪽을 표준으로 할지는 **사용자 확인 필요** — 이번에 가이드 문장은 바꾸지 않고 차이만 기록했다 |
| wav 3개 | `sfx_littleknight_attack.wav.meta`와 같음(`UnityAI` 라벨만 없음) | 오디오 Import 규격 없음(Research 3-1) | — |

- *(2026-11-30 후속 결정 — 사용자: 아이콘 Import 표준을 「Sprite · 밉맵 끔 · Bilinear · 압축 Normal · Android 자동(실제 ASTC)」으로 정함(UIAssetGuide 「Unity Sprite Import 설정」 제자리 갱신). 이 아이콘 3개는 Bilinear(`filterMode: 1`)로 전환 — game-programmer 작업, 작업 트리 diff로 3개 모두 `filterMode` 한 줄만 바뀐 것 확인(문서 담당, 미커밋). 위 표의 「사용자 확인 필요」는 이 결정으로 닫힘. 기존 Point UI 14개는 화면 비교 뒤 정하는 별도 작업 — ROADMAP.)*

### 13-6. 생성 스크립트 보관 — `Tools/AssetGen/` (U-2 결정 변경)

- 파일 6개: `iconlib.py` · `make_icons.py` · `preview_icons.py` · `sfx_synth.py` · `sfx_measure.py` · `make_meteor_textures.py`. Python + Pillow + numpy, Windows에서는 `python`으로 실행한다(CLAUDE 「문서 시스템」의 `python3` 주의와 같은 이유).
- 옮기는 작업은 game-programmer 담당이며 이 문서 반영 시점에 **진행 중 · 미커밋**이다(`git status` = `?? Tools/AssetGen/`). 이 문서는 파일 이름만 적고 내용은 검토하지 않았다.
- 저장소에 넣지 않는 것(그대로): 프리팹을 만든 C# 에디터 스크립트(사본 `Assets/Editor/AssetTrial/MeteorVfxBuilder.cs` — 로그의 스택 줄로 확인), 사본 전용 파일, 미리보기 · 측정 결과.

### 13-7. 메테오 — 재현용 핵심 값 · 측정값, 그리고 두 가지 발견

**발견 1 — 바닥에 눕힌 입자(Horizontal Billboard)는 보이는 폭이 Start Size ÷ √2다.** 수평 빌보드에서는 Start Size가 입자 사각형의 **대각선**이 되어, 보이는 폭(한 변) = Start Size ÷ √2 ≈ 0.707배가 된다.
- 근거(메인 세션 전달값 — scratchpad `meteor_logs/sizeprobe.log` · `probe/sizeprobe_*.png` 캡처 판독): Start Size 4.0인 같은 입자가 카메라 빌보드로는 폭 **4.00**, 수평 빌보드로는 **2.82**. 보정(×1.414) 뒤 예고 링 바깥 가장자리 **2.03** vs 같은 캡처의 기준선 **2.02**.
- 그래서 이번 바닥 층은 모두 **Start Size = 설계 크기 × 1.414**: 예고 3층 4.2553 → **6.0179**, 착탄 섬광 바닥 원판 · 그을림 4.0 → **5.6569**, 충격파 끝 4.49 → **6.3498**(문서 담당 YAML 확인 · `static_check.md`).
- 한계: Xvfb + Mesa 소프트웨어 렌더 캡처에서 얻은 값이다. **실기기 GPU에서 같은지는 미확인.** Unity 문서로 확인한 것도 아니다(외부 조회 안 함).
- 영향: 2026-11-18 임시 `vfx_meteor_fall` 링 분석(VFXSFXGuide 「코드 계약」 17 「조사 수치」 — 입자 5.56 × 정점 0.72 = 정점 2.00 · 흐린 꼬리 2.75, 「조준 원보다 커 보였다」)은 **Start Size를 보이는 폭으로 계산했다**. fall 링 3층도 렌더 모드 2(수평)이므로 그 수치는 이 발견을 반영하지 않은 계산값이고 **재검증 필요**다. 사용자가 본 「크기가 조금 다르다」의 원인 판단도 함께 다시 본다 — 지금은 어느 쪽인지 **단정하지 않는다**.

**발견 2 — Limit Velocity over Lifetime의 Drag는 「속도 곱」 설정에 따라 성질이 다르다.**
- 근거(scratchpad `meteor_logs/dragprobe.log` `[METEOR-BUILD] DRAG` 8줄 — 문서 담당 확인): **Multiply by Velocity OFF**면 일정 감속(속도가 매 0.1초 같은 양씩 준다 — 예 k=1 · v0=6: 5.90 → 5.80 → …, 1.2초 뒤 4.80). **ON**이면 빠를 때 크게, 느려지면 작게 줄어 속도² 비례에 가깝다(k=1 · v0=6: 3.56 → 2.57 → 2.02 …, 1.2초 이동 1.94). 「속도² 비례」는 감소 모양에서 읽은 **해석**이다.
- 브리프의 「Drag k=3 → 도달 ≈ 1.87」 계산은 이 차이를 반영하지 않았다. 실제 구현: 불티 · 파편 = **Multiply by Velocity ON · 강도 1**.

**예고 `vfx_meteor_warning`(보관) — 3층 · 입자 3:**

| 층 | 로컬 Y | Start Size | 수명 | 재료 | 렌더 |
|---|---|---|---|---|---|
| `Warn_Fill` | 0 | 6.0179 | 1.5 | `Mat_VFX_MeteorWarningFill` | 수평 · Max Particle Size 100 |
| `Warn_Ring_Fixed` | 0.01 | 6.0179 | 1.5 | `Mat_VFX_MeteorWarningRing` | 같음 |
| `Warn_Ring_Shrink` | 0.02 | 6.0179(수명 동안 축소) | 1.5 | `Mat_VFX_MeteorWarningRing` | 같음 |

- 모든 ParticleSystem Looping 0 · Stop Action 0 · Scaling 0(Hierarchy) · 루트 회전 항등 · 배율 1 · AudioSource · 스크립트 0(`static_check.md` — 클래스 1/4/198/199만).
- 텍스처(문서 담당이 `texture_measure.txt` 확인, 보이는 반폭 2.1277 기준): 링 진한 띠(알파 ≥ 0.99) r 0.87~0.94 → **1.851~2.000**, 알파 0.5 지점 2.043, 마지막 0이 아닌 점 **2.083**(≤ 2.1). 채움 고른 밝기 ~**1.926**(≥ 1.8), 끝 2.080. 네 귀퉁이 알파 0.
- 시간 측정(메인 세션 전달 · `measure3.log`): 마지막 입자 1.50초.

**착탄 `vfx_meteor_impact` — 10 오브젝트(루트 + 9층) · 입자 45:**

| 층 | 로컬 Y | 크기 | 수명 | 방출 | 재료 | 측정 도달(중심 / 가장자리) |
|---|---|---|---|---|---|---|
| `Flash_Core` | 0.68 | 2.4 | 0.15 | 0초 1 | GlowAdditive | 0 / 1.200 |
| `Flash_Ground`(수평) | 0.02 | 5.6569 | 0.12 | 0초 1 | GlowAdditive | 보이는 반경 2.00(표의 2.828 ÷ √2) |
| `Fireball` | 0.8 | 2.8 | 0.45~0.6 | 0초 3 · 0.06초 2, **위쪽 반구에서 생성** | Flame | 0.447 / 1.847 |
| `Shockwave`(수평) | 0.01 | 6.3498 | 0.4 | 0초 1 | MeteorWarningRing | 진한 띠 끝 2.110 · 흐린 끝 2.198 |
| `Embers` | 0.3 | 0.12~0.2 | 0.6~0.9 | 0초 18 | GlowAdditive | 1.749 / 1.817 |
| `Debris` | 0.3 | 0.18~0.3 | 0.5~0.7 | 0초 8 | Smoke | 1.362 / 1.495 |
| `Smoke_Early` | 0.6 | 0.9~1.3 | 1.35~1.65 | 0.15초 6 | Smoke | 1.095 / 2.114 |
| `Smoke_Late` | 0.6 | 0.9~1.3 | 1.3~1.5 | 0.30초 4 | Smoke | 1.069 / 2.080 |
| `Scorch`(수평) | 0 | 5.6569 | 1.75 | 0.05초 1 | MeteorScorch | 보이는 반경 2.00, 알파 0.5 지점 1.57 |

- 측정 도달 = 메인 세션 전달값(`measure3.log` — 수평 층의 「edgeReach」 값은 Start Size ÷ 2라 보이는 크기가 아니다, 그래서 ÷ √2로 다시 적었다 — 문서 담당 계산). **모든 도달 ≤ 2.2**(결정 25), 마지막 입자 **1.80초**(`ALL lastParticleAlive=1.80`).
- 브리프 대비 바꾼 것(메인 세션 전달): 불티 · 파편 Drag = Multiply by Velocity ON · 강도 1(발견 2), **연기는 Drag를 빼고 0.15초 · 0.30초 두 층으로 분리**, 화염구는 위쪽 반구에서 생성, 바닥 층 ×1.414(발견 1).
- 비교(같은 측정): `vfx_infernospirit_impact` 마지막 입자 0.82초 · 최대 도달 0.740.

**미리보기:** Xvfb + Mesa 소프트웨어 렌더로 Unity 캡처가 **됐다**(scratchpad `assettrial/out/preview_meteor_*.png` — 예고 0 · 0.5 · 1.0 · 1.4초, 착탄 0.05 · 0.2 · 0.5 · 1.0 · 1.6초, 게임 화면 구도 1장씩). 캡처는 크기 확인용이며 품질 판정 근거로 쓰지 않았다(R-7) — 품질은 사용자 판정(13-1).

### 13-8. 이 결과로 고친 상설 문서 · 메모리 (2026-11-30)

| 문서 | 고친 것 |
|---|---|
| `Docs/Assets/SkillVFXDesign.md` | 1절 「제작하는 사람」 · V2 제목 · ①(fall 파생판 · 별도 작업 · warning 보관) · ②(몸체 제작됨 · 연결됨 · 규격 차이) · ③(제작됨 · 미연결) · 자산 값 · 열린 항목(Rock_Core 해당 없음) · 2-2(수평 층 ÷ √2) · 3절 V2 행 · 5절 |
| `Docs/Assets/VFXSFXGuide.md` | 머리말 · 폴더 구조(VFX 텍스처 실제 위치) · 「코드 계약」 16(몸체 상태) · 17(수평 층 보정 · 옛 fall 분석 재검증 필요) · 「Claude 코드 제작」 절 신설 |
| `Docs/Assets/VFXSFXList.md` | 메테오 행 · 공격음 Pistoleer · SpearMan · LionKnight 행 · UI 버튼 클릭 행 · 「완성된 SFX」 머리 |
| `Docs/Assets/AssetList.md` | UI 「Icons — 스킬」 행 |
| `Docs/Assets/UIAssetGuide.md` · `CommonAssetGuide.md` | 「Claude 코드 제작」 경로 · 아이콘 품질 기준 · Import 차이 기록 |
| `AGENTS.md` · `.claude/agents/asset-prompt-crafter.md` | `Tools/AssetGen/` 행 · asset-prompt-crafter 역할(브리프) |
| `PROJECT_STATUS.md` · `ROADMAP.md` · `WORK_HISTORY.md` | 에셋 상태 · 남은 일 3건 · 완료 행 |
| 메모리 | `.claude/MEMORY.md` · asset-prompt-crafter · game-programmer(`vfx-presentation.md` 14절) |
