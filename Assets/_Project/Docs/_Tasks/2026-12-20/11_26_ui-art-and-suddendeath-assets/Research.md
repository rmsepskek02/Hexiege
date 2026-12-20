# Research — 빈 UI 그림 채우기 + 서든데스 · 원소 공명 에셋

## 이 작업이 무엇인가요 (쉬운 설명)

지금 게임의 몇몇 화면은 그림 없이 글자나 단색 사각형만으로 되어 있어요. 로그인 화면 제목은 검은 「HEXIEGE」 글자, Google 로그인 버튼은 다른 버튼과 똑같은 보라색 버튼, 볼륨 슬라이더는 회색 · 보라 사각형, 연구소 패널의 「공격력 · 방어력 · 이동속도」 머리글은 글자뿐, 경기 결과는 「승리!」 「패배!」 글자뿐이에요.

이번 작업은 이 자리에 들어갈 그림을 기존 아이콘과 같은 화풍(굵은 검정 외곽선 + 만화식 2~3단 명암)으로 **코드로 그려서** 먼저 보여 드리고, 확인을 받은 그림만 게임에 붙이는 일이에요. 아직 게임에 없는 서든데스(10~12분 연장전)와 보류된 원소 공명 스킬에 나중에 쓸 그림도 미리 만들어 둬요.

- 상점 화면과 HP바는 이번 범위가 아니에요(사용자 결정 2026-12-20 「hp 상점 제외 나머지 진행」).
- 서든데스 기능 자체(규칙 · 코드)는 이번 범위가 아니에요. 그림만 만들어요.

---

## 1. 근거 문서

- 정리 문서: `hexiege-status/2026-12-20_남은작업_빈이미지.md` 3-C · 3-D절 (main `0a6ccb4` 기준)
- 제작 규격: `Docs/Assets/UIAssetGuide.md` 「절대 규칙」(1024×1024 · 투명 배경 · 버튼 1:1), 「Claude 코드 제작」(외곽선 · 셀 셰이딩 · 축소 판독), 「스킬 아이콘 효과 배지 사전」, 「Unity Sprite Import 설정」, 「에셋 명명 규칙」 · 「폴더 구조」
- 제작 경로: `Docs/Assets/CommonAssetGuide.md` 「제작 경로」 — UI 아이콘 · 단순 UI 이미지는 Claude 코드 제작 가능, 공통 절차 1~6
- 기획: GDD 「타임라인」 · 「UI 표시」(서든데스 · 타일 점유율 게이지 · 「서든데스 30초 전!」 · 화면 테두리 빨간 펄스)

## 2. 화면별 현재 상태 (씬 파일에서 읽은 값)

| 화면 | 오브젝트 (씬) | 지금 모습 | 그림이 들어갈 자리 |
|---|---|---|---|
| 로그인 제목 | `Login.unity` › LoginSelectPanel/ContentArea/Title | TMP 「HEXIEGE」 68pt 검정, 높이 200 (VerticalLayout) | Title 자리를 로고 Image로 |
| Google 로그인 | 같은 ContentArea/GoogleLoginButton (+Label) | `ui_btn_lavender` (Simple) + 「Google로 로그인」 42pt 검정, 960×160 | 버튼 배경 교체 + G 로고 자식 Image + 글자 색 · 문구 |
| 볼륨 슬라이더 3개 × 2곳 | `Lobby.unity` SoundSubView/SliderContainer/*RowSlider, `Game.unity` InGameSettingsPanel/VolumePanel/SliderContainer | Background · Fill · Handle 모두 스프라이트 없음(단색). 슬라이더 높이 60, 바 25~75%, 손잡이 30×60 | 세 칸에 스프라이트 |
| 연구소 머리글 | `Game.unity` ResearchPanel/MatrixLayer/StatHeader/Col_Attack · Col_Defense · Col_MoveSpeed | TMP 글자만 (규칙 13 「매트릭스 헤더 아이콘은 후속 보류」) | 글자 왼쪽에 아이콘 |
| 연구소 자연회복 칸(초월) | `ResearchMatrixView.cs` 170~180행이 런타임에 CellTemplate로 생성 | 글자 라벨 | 행 라벨 옆 아이콘 — **코드 변경 필요** |
| 경기 결과 | `Game.unity` GameEndPanel/ResultText | TMP 「승리!」/「패배!」(글자색 = UIColorConfig) — `GameEndUI.cs` 1234~1245행 | ResultText 뒤에 배너 Image — **코드 변경 필요**(승패에 맞는 그림, C-5 화면에서는 숨김) |
| 서든데스 | 없음 (`BalancingHarness.cs`에만 규칙) | — | 상단 HUD(StatsPanel 오른쪽~설정 버튼 왼쪽) 게이지, 전체 화면 테두리, 경고 띠 |
| 원소 공명 | `Resources/Config/Skills/Skill_Spirit_ElementalResonance.asset` (로드아웃에서 빠짐, 아이콘 칸 비어 있음) | — | 아이콘 칸 |

## 3. 꼭 알아야 할 제약

- **슬라이더 채움 색은 코드가 정해요.** `VolumeControlBinder.cs` 263~270행이 Fill Image의 색을 켜짐=초록 / 음소거=빨강(규칙 26, `UIColorConfig.soundOnColor` · `soundMutedColor`)으로 칠해요. 그래서 채움 그림은 **흰색 계열 명암만** 넣어야 색이 제대로 입혀져요.
- **결과 화면 C-5(끊긴 쪽)는 승패 글자를 비워요**(`GameEndUI.cs` 1234~1237행, MatchFlowUI 규칙 C-5). 배너도 이때는 숨겨야 해요.
- **Google 로그인 버튼은 Google 브랜드 가이드라인을 따라야 해요.** 흰색(또는 어두운 · 회색) 바탕, 정해진 테두리 색, 원래 모양 · 색 그대로의 「G」 로고, 문구 「Google 계정으로 로그인」 계열. 가이드라인의 글꼴은 Roboto Medium인데 프로젝트 글꼴(메이플스토리)에는 그 글꼴이 없어요 — Plan에서 선택지로 둬요.
- **연구소 칸 · 자연회복 칸은 코드가 런타임에 만들어요.** 머리글 3개는 씬에 있어 씬만 고치면 되지만 자연회복 아이콘은 코드 변경이 필요해요.
- 기존 UI 스프라이트 14개는 Point 필터 유지, 새 스프라이트는 Bilinear 표준(UIAssetGuide 2026-12-01 결정).
- 로그인 씬은 다른 스레드(2-1 스플래시 · 로그인 정리)도 만질 수 있어요 — 적용 단계에서 겹치지 않게 순서를 맞춰야 해요.

## 4. 작업 환경

- Unity 실행 불가(클라우드 환경, 에디터 없음). 그래서 **적용 전/후 화면은 씬 파일의 배치 값(앵커 · 크기 · 레이아웃 그룹)을 읽어 다시 그린 합성 목업**이에요. 실제 Unity 화면과 글자 위치 · 크기가 조금 다를 수 있어요.
- 연구소 패널 · 경기 화면 배경은 저장소에 있는 실제 기기 캡처 `Docs/_Reference/img/S22.jpg`(1080×2340, 개발 빌드)를 썼어요.
- Python 3 · Pillow 13.0.0 · numpy 2.5.3. 기존 `Tools/AssetGen/iconlib.py` 도우미를 고치지 않고 불러 씀.
