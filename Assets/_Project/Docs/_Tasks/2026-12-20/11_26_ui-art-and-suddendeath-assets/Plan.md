# Plan — 빈 UI 그림 채우기 + 서든데스 · 원소 공명 에셋

## 이 계획이 하려는 일 (쉬운 설명)

1단계로 그림 18장을 코드로 그려 **미리보기와 적용 전/후 목업**을 보내 드려요. 저장소에는 아직 아무것도 넣지 않아요.
2단계는 사용자가 「이건 써도 좋다」고 고른 그림만 프로젝트에 넣고 화면에 연결하는 일이에요. 화면 연결 중 일부(결과 배너 · 자연회복 아이콘)는 코드도 조금 바꿔야 해서, 그 부분은 그림 확인 뒤 다시 여쭤볼게요.

> 기존 로직 제거 없음. 1단계는 저장소 파일을 바꾸지 않아요.

---

## 1. 만들 그림 (1단계)

모두 1024×1024 · 투명 배경 · PNG (UIAssetGuide 「절대 규칙」). 그리는 방식은 「Claude 코드 제작」(CommonAssetGuide 「제작 경로」 — UI 아이콘 · 단순 UI 이미지는 코드 제작 가능).

### 1-1. 3-C 빈 화면 그림 (11장)

| # | 파일 (`Sprites/UI/...`) | 무엇 | 어디에 |
|---|---|---|---|
| 1 | `ui_logo_hexiege.png` (UI/) | 육각 방패 문장 + 금색 「HEXIEGE」 글자 | 로그인 제목 |
| 2 | `Buttons/ui_btn_google_light.png` | Google 표준 밝은 버튼 바탕(흰색, 테두리 #747775), 9-slice | Google 로그인 버튼 |
| 3 | `Icons/ui_icon_google_g.png` | Google 「G」 로고 (모양 · 색 변경 없음) | 같은 버튼 왼쪽 |
| 4 | `Bars/ui_slider_track.png` | 슬라이더 홈(어두운 갈색 홈 + 나무 테), 9-slice | 슬라이더 Background |
| 5 | `Bars/ui_slider_fill.png` | 채움 막대(흰색 명암만 — 코드가 초록/빨강을 입힘), 9-slice | 슬라이더 Fill |
| 6 | `Icons/ui_slider_handle.png` | 금색 육각 손잡이 | 슬라이더 Handle |
| 7 | `Icons/ui_icon_research_attack.png` | 칼 | 연구소 「공격력」 머리글 |
| 8 | `Icons/ui_icon_research_defense.png` | 투구 | 「방어력」 머리글 |
| 9 | `Icons/ui_icon_research_movespeed.png` | 날개 달린 부츠 | 「이동속도」 머리글 |
| 10 | `Icons/ui_icon_research_regen.png` | 잎이 돋은 초록 하트 + 「+」 | 초월 「자연회복」 칸 |
| 11~12 | `Decorations/ui_banner_victory.png`, `ui_banner_defeat.png` | 승리: 금색 리본 + 왕관 · 월계수 / 패배: 짙은 쇠빛 리본 + 금 간 방패 | 결과 화면 ResultText 뒤 |
| 추가 (2026-12-28) | `Decorations/ui_banner_draw.png` | 무승부 전용 띠. 승리 · 패배 배너와 같은 모양 계열 | 무승부 결과 화면 ResultText 뒤. **완료** — `Game.unity`에 연결, 폰에서 확인([재경기 Plan](../../2026-12-27/02_21_rematch-verdict-cleanup/Plan.md) 7-4 · 12절) |

- 연구 아이콘 기호는 스킬 배지 사전(칼 = 공격력 · 투구 = 방어력 · 부츠 = 이동 속도 · 하트 = 체력 회복)과 같은 기호를 써서 뜻을 맞춰요(UIAssetGuide 「스킬 아이콘 효과 배지 사전」 「같은 효과는 같은 배지」).
- 배너 · 로고에는 「승리 · 패배」 글자를 그림에 넣지 않아요. 글자는 지금처럼 TMP가 쓰고(색 = UIColorConfig), 그림은 뒤 배경만 맡아요.

### 1-2. 3-D 서든데스 · 원소 공명 (7장)

| # | 파일 | 무엇 |
|---|---|---|
| 13 | `Bars/ui_gauge_tile_frame.png` | 타일 점유율 게이지 테두리(금속 테), 9-slice |
| 14 | `Bars/ui_gauge_tile_fill.png` | 게이지 채움(흰색 명암 — 코드가 파랑 · 빨강을 입힘), 9-slice |
| 15 | `Icons/ui_gauge_tile_marker.png` | 70% 승리선 표시(금색 삼각 핀) |
| 16 | `Decorations/ui_fx_suddendeath_border.png` | 화면 테두리 빨간 빛(가운데 투명), 9-slice — 코드가 투명도를 오르내려 펄스 |
| 17 | `Decorations/ui_banner_warning.png` | 「서든데스 30초 전!」 경고 띠(빨강 · 검정 줄무늬 끝), 9-slice |
| 18 | `Icons/ui_icon_suddendeath.png` | 불타는 모래시계(경고 띠 · 서든데스 표시용) |
| 19 | `Icons/ui_icon_skill_elementalresonance.png` | 불 · 물 · 땅 구슬 세 개가 가운데 빛을 두고 도는 그림. **배지는 효과 기획이 정해진 뒤** 붙여요(배지 사전에 「효과 미정」 기호가 없어서 — UIAssetGuide 「사전에 없는 효과는 기호를 추가하기 전에 사용자에게 확인」) |

### 1-3. 품질 검사 (UIAssetGuide 「Claude 코드 제작」 품질 기준)

- 4096에 그린 뒤 1024로 축소, 외곽선 #0A0A0A, 주체 3톤 이하 셀 셰이딩, 빛 · 테두리 빛 같은 형체 없는 표현만 블러 · 반투명 허용.
- 48 · 64 · 128px와 실제 화면 크기(연구 머리글 약 56px, 슬라이더 손잡이 약 60px 등)로 줄여 판독 확인.
- 팀 색(순청 · 순적) 피하기 — 단, 점유율 게이지 채움은 흰색이라 코드가 팀 색을 입혀요.

## 2. 미리보기 (1단계 결과물)

- 그림 한 장씩 + 한 장에 모아 보는 시트(어두운 · 밝은 바탕, 실제 크기 축소 줄 포함)
- 적용 전/후 **합성 목업** 5장: 로그인, 로비 사운드 설정, 연구소 패널, 경기 결과(승리 · 패배), 서든데스 HUD.
  - Unity를 켤 수 없어서, 씬 파일의 배치 값을 읽어 다시 그린 그림이에요. 실제 화면과 글자 위치 · 크기가 조금 다를 수 있어요.

## 3. 적용 (2단계 — 사용자가 고른 그림만, 확인 뒤)

CommonAssetGuide 「제작 경로」 공통 절차 4~6을 따라요: 새 PNG + `.meta`(Import 표준 — Sprite Single · 밉맵 끔 · Bilinear · Android 자동 · 9-slice 경계)만 대상이 없을 때 복사 → `git status` 대조. 생성 스크립트는 `Tools/AssetGen/make_ui_assets.py`로 추가(기존 `iconlib.py`는 고치지 않음).

| 항목 | 바꾸는 것 | 근거 규칙 | 코드 변경 |
|---|---|---|---|
| 로고 | Login Title: TMP → Image(`ui_logo_hexiege`, Preserve Aspect), 높이 200 → 약 420 | UI 규칙 1~4(앵커 · Safe Area) | 없음 |
| Google 버튼 | 배경 교체(Sliced), G 로고 자식 Image, Label 색 #1F1F1F · 문구 「Google 계정으로 로그인」 | AuthSystemRules 「Google 로그인」(동작은 그대로) | 없음 |
| 슬라이더 6개 | Background · Fill · Handle 스프라이트, 바 높이 비율 조정 | Sound 규칙 22(두 위치 동일) · 규칙 26(채움 색은 코드 유지) | 없음 |
| 연구 머리글 | Col_Attack · Col_Defense · Col_MoveSpeed 왼쪽에 아이콘 | Upgrade 규칙 13 「헤더 아이콘 후속 보류」 해제 | 없음 |
| 자연회복 아이콘 | 초월 Row_Regen 라벨 옆 아이콘 | Upgrade 규칙 13 | **있음** (`ResearchMatrixView`) |
| 결과 배너 | ResultText 뒤 Image, 승리/패배 그림 전환, C-5에서 숨김 | MatchFlowUI D-·C-5 | **있음** (`GameEndUI`) |
| 서든데스 | 그림만 보관. 연결은 서든데스 기능 작업 때 | GDD 「타임라인」 | (별도 작업) |
| 원소 공명 | 스킬 자산 아이콘 칸만 채움(로드아웃 그대로) | Skills 「추후 데이터로 확정할 항목」 | 없음 |

- 씬 연결은 WORKFLOW [5-2] (A) 메뉴 스크립트 방식을 추천해요 — 이 환경에 Unity가 없어 (B) 배치모드는 쓸 수 없어요. 메뉴 `Hexiege/Setup/Apply UI Art 2026-12-20`(1회성) 실행을 부탁드릴 예정이에요.
- 코드 변경 두 곳은 CLAUDE.md 규칙 11에 따라 그림 확인 뒤 따로 허락을 받고 진행해요.

### 테스트 항목 ↔ 진단 로그 (WORKFLOW [4])

| 테스트 항목 | 로그 이름 | 시점 | 정상 판정 |
|---|---|---|---|
| 결과 배너가 승패에 맞게 바뀜 | `UI.GameEnd` `ResultBanner` | 결과 화면 표시 때 1회 | `banner=victory\|defeat\|hidden` 이 `isWin` · `selfDisconnected` 와 맞음 |
| 초월 자연회복 칸 아이콘 | `UI.Research` `RegenIcon` | 매트릭스 생성 때 1회 | `race=Transcendence icon=set` |
| 로고 · Google 버튼 · 슬라이더 · 머리글 그림 | — | — | 그림 표시는 로그로 판정할 수 없어요(정적 연결). 메뉴 스크립트가 연결 결과를 Console에 `[UIArt] <오브젝트> sprite=<이름>` 으로 남겨요 |

## 4. 위험 요소

- 목업은 근사치예요. 실제 글자 줄바꿈 · 9-slice 모서리 크기는 Unity에서 다를 수 있어요.
- Google 버튼 글꼴: 가이드라인은 Roboto Medium. 프로젝트 글꼴을 그대로 쓰면 화면 통일감은 좋지만 가이드라인과 조금 달라요(선택지는 미리보기 보고서에서 여쭤봐요).
- 로그인 씬은 2-1 작업과 겹칠 수 있어요 — 적용 전에 다른 스레드 커밋을 먼저 받아요.

---

<a id="result"></a>
## 5. 검토 · 적용 결과 (2026-12-20)

### 5-1. 사용자 검토로 바뀐 것

| 항목 | 결정 (사용자 원문) | 결과 |
|---|---|---|
| 로고 | 「로고에서 글자는 좋은데 그 위에 이미지를 교체하자 … 앱아이콘으로 사용된 이미지를 재활용」 | 금색 글자 유지 + 위 그림을 `icon_app1.png` 윗부분(원본 픽셀 축소, 아래 60px 페이드)으로 교체 |
| Google 버튼 | 흰 Google 버튼 · G 배지 모두 「너무 다르다 / 어울리지 않는다」 → 「a안으로 하면되겟네」 | 새 그림 없음. 보라 버튼 그대로, 글자만 「Google 계정으로 로그인」. `ui_btn_google_light` · `ui_icon_google_g` · `ui_icon_google_badge` 는 넣지 않음 |
| 슬라이더 · 승패 배너 | 「아주좋아」 | 1차 그대로 |
| 연구소 아이콘 | 「공간을 좀 만들어야」 → 배치안 「적절한거같아」 | 머리글 줄 40 → 110, 아이콘을 글자 위에 |
| 원소 공명 | 「같은속성을 강화한다는 의미 … 적절한 이미지는 아닌거같아」 → v2 「이상태로 쓰자」 | 같은 모양 결정 3개 + 울림 물결, 배지 없음 |
| 서든데스 | 「핀의 머리부분에 색상을 넣어서 구분」 · 「타이머를 보여주는게 좋을거같아」 | 핀 → `ui_gauge_tile_marker_blue` · `_red`(머리 팀 색). 타이머는 기능 작업 때 배치(목업만) |
| 적용 방식 | 「지금 보여준 캡쳐들대로 적용시켜서 커밋하는건 안돼?」 | 메뉴 스크립트 대신 씬 파일을 직접 고쳐 적용(이 환경에 Unity 없음 — WORKFLOW [5-2] (B) 배치모드도 불가). 새 브랜치 `feature/ui-art-suddendeath-assets` 에 커밋 |

### 5-2. 바꾼 파일

- **그림 18장 + `.meta`** (Import 표준: Sprite Single · 밉맵 끔 · Bilinear · Android override 자동 — `ui_icon_skill_meteor.png.meta` 를 복사해 GUID · spriteID 만 새로, 9-slice 경계만 추가)
  - `Sprites/UI/ui_logo_hexiege.png`
  - `Sprites/UI/Bars/` `ui_slider_track`(경계 300) · `ui_slider_fill`(300) · `ui_gauge_tile_frame`(300) · `ui_gauge_tile_fill`(300)
  - `Sprites/UI/Icons/` `ui_slider_handle` · `ui_icon_research_attack` · `_defense` · `_movespeed` · `_regen` · `ui_icon_skill_elementalresonance` · `ui_gauge_tile_marker_blue` · `_red` · `ui_icon_suddendeath`
  - `Sprites/UI/Decorations/`(새 폴더) `ui_banner_victory` · `ui_banner_defeat` · `ui_fx_suddendeath_border`(256) · `ui_banner_warning`(가로 330 · 세로 230)
- **Login.unity** — LoginSelectPanel/ContentArea/Title: TMP 끔(글자 「HEXIEGE」 는 남겨 둠), LayoutElement 높이 200 → 520, 자식 `LogoImage`(로고, 꽉 채움 · Preserve Aspect · 터치 안 받음). GoogleLoginButton/Label 글자 변경.
- **Lobby.unity · Game.unity** — 볼륨 슬라이더 6개: Background · Fill Area 높이 25~75% → 15~85%, Background = `ui_slider_track`(Sliced, PPU 배수 14, 색 흰색), Fill = `ui_slider_fill`(Sliced, PPU 배수 14 — 색은 지금처럼 코드가 초록/빨강), Handle = `ui_slider_handle`(Preserve Aspect, 크기 30×(+0) → 78×(+18)).
- **Game.unity** — ResearchPanel/MatrixLayer/StatHeader 높이 40 → 110, Col_Attack · Col_Defense · Col_MoveSpeed 글자 아래 정렬 + 자식 `Icon`(68×68, 위쪽 가운데). GameEndPanel 에 `ResultBanner`(ResultText 바로 뒤에 그려지는 형제, 940×940, 기본 꺼짐) + GameEndUI 칸 3개 연결. ResearchMatrixView `_regenIcon` 연결.
- **코드** — `GameEndUI.ApplyResultBanner`(승리/패배 그림 전환, 끊긴 쪽 화면 숨김), `ResearchMatrixView.AttachRegenIcon`(초월 자연회복 행 라벨 위 아이콘). 둘 다 진단 로그 1줄.
- **스킬 자산** — `Skill_Spirit_ElementalResonance.asset` `_icon` 칸만 채움(로드아웃 · 사용 가능 여부 그대로).
- **도구** — `Tools/AssetGen/make_ui_assets.py` + `uiassetlib.py`(iconlib 수정 없음). 18장이 저장소 PNG 와 바이트까지 같게 다시 나오는 것을 확인.
- 서든데스 7장은 파일만 넣고 어디에도 연결하지 않았다.

### 5-3. 확인하지 못한 것 (Unity 실행 불가)

- Unity 컴파일 · 씬 열기 · 실제 화면. 씬은 YAML 을 직접 고쳤고, 바뀐 씬을 다시 읽어 배치 값으로 다시 그려 목업과 같은 자리인지만 확인했다.
- 새 `.meta` 를 Unity 가 그대로 받아들이는지(다시 임포트하며 값이 바뀌면 씬 diff 가 생길 수 있음).
- 9-slice 모서리의 실제 크기(PPU 배수 14 · 경계 300 기준 약 21px), 결과 배너 위치(SafeArea 높이에 따라 달라짐).

### 5-4. 테스트 항목 ↔ 진단 로그

| 항목 | 확인 방법 |
|---|---|
| 결과 배너 | 로그 검색 `[UIART-1220] 결과 배너` → `Banner=victory`(승리) · `defeat`(패배) · `hidden`(끊긴 쪽 화면), `unwired` 면 배선 누락 |
| 자연회복 아이콘 | 초월로 연구소를 열고 로그 검색 `[UIART-1220] 자연회복 아이콘` → `Icon=set` |
| 로고 · 글자 · 슬라이더 · 머리글 아이콘 | 그림 표시라 로그로 판정할 수 없어요 — 화면으로 확인 |
