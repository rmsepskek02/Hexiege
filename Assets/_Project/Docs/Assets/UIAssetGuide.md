# UI 에셋 제작 가이드

> **목적·답하는 질문:** 초상화·아이콘·버튼·패널 등의 UI 이미지를 어떤 조건으로 만들고 Sprite로 가져오는지 안내한다.
> **포함:** AI 이미지 생성 → Unity Sprite Import 흐름, 이미지 생성 시 준수 조건, 3D 모델 기반 초상화 제작, 종류별 조건·Import 설정·명명·폴더 규약, Claude 코드 제작 아이콘의 품질 기준, Android 앱 아이콘(적응형) 구성과 설정 칸 대응을 담는다.
> **제외·담당 문서:** 공통 제작 조건은 [CommonAssetGuide](CommonAssetGuide.md), 화면의 시각·조작 지침은 [UIGuidelines](../UIGuidelines.md), 실제 UI 동작은 [UI 규칙](../GameSystemRules/GameSystemRules_UI.md), 보유 목록은 [AssetList](AssetList.md)가 담당한다. 화면별 구현 이력은 넣지 않는다.
> **권위원본·주요 참조:** UI 이미지 제작·Import 절차의 원본이다. 이미지 존재와 실제 프리팹 배선·화면 수용은 구분하고 실제 연결은 Inspector와 담당 규칙을 대조한다.
> **갱신 조건·방법:** 승인된 제작·Import·명명 방식이 바뀌면 해당 절을 제자리 수정한다. 개별 제작 완료는 에셋 목록에, 적용·검증 과정은 Task/Log에 기록한다.

---

## ⚠️ 절대 규칙 — 모든 AI 도구 공통, 예외 없음

**이미지 생성 규칙**

| 규칙 | 내용 |
|------|------|
| **해상도** | **1024 × 1024** — 아이콘, 버튼, 초상화, 패널 전부 동일 |
| **배경** | **투명 (transparent)** |
| **버튼 비율** | 반드시 **1:1 정사각형**으로 제작 — 가로 비율 조정은 Unity 9-Slice로 처리 |

> **앱 아이콘(Android)은 배경 투명의 예외다** — 적응형 배경 레이어 · Legacy 한 장은 불투명이어야 한다. 아래 [「앱 아이콘 (Android)」](#app-icon-android) 절. *(2026-12-02 추가)*

**프롬프트를 사용자에게 제공할 때 반드시 포함해야 할 3가지**

**1. Positive / Negative를 하나의 코드 블록 안에 함께 작성**
```
Positive: [영어 프롬프트 내용]
Negative: [제외할 영어 키워드]
```
❌ Positive 코드 블록 + Negative 코드 블록으로 분리 금지

**2. 각 항목의 의미를 한글로 설명**
- 영어 키워드가 어떤 의도인지 한글로 함께 설명

**3. 프로젝트 내 레퍼런스 에셋 언급**
- `Assets/_Project/Sprites/` 하위에 존재하는 기존 에셋과 스타일을 맞춰야 하는 경우, 어떤 에셋을 참고하면 좋은지 명시

---

## UI 에셋 종류

| 카테고리 | 설명 | 예시 |
|---------|------|------|
| **유닛 초상화** | 생산 패널에 표시되는 유닛 대표 이미지 | 피스톨리어 초상화, 스나이퍼 초상화 |
| **아이콘** | HUD 및 패널에 사용하는 소형 이미지 | 골드 아이콘, 인구 아이콘, 타이머 아이콘 |
| **버튼** | 탭, 액션 버튼 배경 | 확인 버튼, 생산 버튼, 탭 버튼 |
| **패널 배경** | 팝업/패널 배경 프레임 | 건물 정보 패널, 생산 패널 |
| **바(Bar)** | HP, 진행 상태 등을 표시하는 막대 프레임 | HP 바 프레임, 생산 진행 바 |
| **슬롯(Slot)** | 유닛 카드, 생산 큐 등의 칸 프레임 | 생산 큐 슬롯, 유닛 아이콘 슬롯 |
| **장식 요소** | 구분선, 테두리, 뱃지 | 섹션 구분선, 알림 뱃지 |

---

## 3D 에셋 제작과의 차이점

| 항목 | 3D 에셋 (유닛/건물) | UI 에셋 |
|------|-------------------|---------|
| **제작 흐름** | Gemini/GPT → Meshy AI → Unity | AI 이미지 생성 → Unity (직접) |
| **Meshy AI 변환** | 필요 | 불필요 |
| **앵글** | 정면 / 55도 이소메트릭 | 정면 플랫 (2D 기준) |
| **포즈 고려** | 필요 (유닛) | 불필요 |
| **배경** | 순수 흰색 (Meshy 분리용) | 투명 |
| **Unity Import** | FBX / GLB | Sprite (PNG) |

---

## 유닛 초상화 제작 흐름

> Meshy AI에서 3D 모델을 만들 때 사용했던 원본 2D 컨셉 이미지를 AI에 첨부하여 초상화를 생성한다.
> 동일한 원본 이미지를 레퍼런스로 사용하기 때문에 3D 모델과 시각적 일관성이 유지된다.

```
[1] Meshy AI 3D 모델 제작 시 사용했던 원본 2D 컨셉 이미지 준비
      ↓
[2] AI에 원본 2D 컨셉 이미지 + 아래 템플릿 프롬포트 전달
      ↓
[3] 2D 카툰 초상화 이미지 생성
      ↓
[4] 팀별 컬러(Red / Blue) 적용 버전 각각 생성
      ↓
[5] Unity에서 Sprite로 Import
      ↓
[6] Assets/_Project/Sprites/Units/[유닛명]/ 폴더에 배치
```

### 팀 컬러 가이드

| 팀 | 컬러 방향 | 주요 적용 부위 |
|----|---------|-------------|
| **Red** | 주황-빨간 계열 (warm red, orange-red) | 갑옷, 어깨 보호대, 무기 장식 |
| **Blue** | 파랑-청록 계열 (royal blue, teal) | 갑옷, 어깨 보호대, 무기 장식 |

> 팀 컬러는 전체 색상을 바꾸는 것이 아니라 포인트 컬러로 적용한다.
> 예: 권총병 피부색/복장 기본 톤 유지 + 어깨 갑옷만 Red 또는 Blue로 변경

---

## 공통 Positive / Negative 키워드

### 공통 Positive
```
cartoon stylized, game UI asset, vibrant colors, clean design,
soft even lighting, mobile game UI, Clash of Clans art style,
sharp details, high quality, flat icon style
```

### 공통 Negative
```
background, shadow on ground, photorealistic, complex background,
3D render, depth of field, motion blur, watermark, text label,
multiple objects in frame, dark gloomy colors, muted colors
```

---

## UI 에셋 종류별 주의사항

### 유닛 초상화
상반신 클로즈업으로, 유닛의 얼굴과 무기가 잘 보여야 한다.
팀 컬러(Red / Blue)를 반드시 구분하여 각각 별도 생성한다.
```
추가 Positive: chest-up portrait, 2D cartoon character portrait,
               expressive face, bold outline, fantasy game character
추가 Negative: full body, action pose, background scenery,
               multiple characters, overly complex armor detail
```

### 아이콘
작은 크기(64px 이하)에서도 알아볼 수 있어야 한다.
외곽선이 단순하고 실루엣이 명확한 디자인이 적합하다.
```
추가 Positive: single icon, bold outline, clear silhouette, flat icon design, recognizable at small size
추가 Negative: fine details, thin lines, complex patterns, heavy gradients
```

### 버튼
텍스트가 들어갈 공간을 고려해 중앙 영역은 단순하게 유지한다.
```
추가 Positive: button frame, rounded corners, cartoon game button, center area clean for text
추가 Negative: text on button, icon on button, overly decorative center
```
> Unity Import 후 Sprite Editor에서 9-Slice 경계선을 잡아주면 모서리 품질을 유지한 채 어떤 비율로도 사용 가능하다.

### 패널 배경
내부에 들어갈 콘텐츠(텍스트, 아이콘)를 가리지 않도록 테두리/프레임 형태로 제작한다.
```
추가 Positive: panel frame, decorative border, game UI panel background, empty center area
추가 Negative: filled solid center, busy pattern inside, text, icons inside panel
```

### 바(Bar / Progress Bar)
HP 바, 생산 진행 바 등 수치를 시각화하는 프레임이다.
내부에 채워지는 색상(채움 이미지)과 외곽 프레임을 별도로 분리하여 제작한다.
```
추가 Positive: progress bar frame, health bar UI, game HUD bar, horizontal bar shape,
               empty inside (fill handled in Unity), rounded ends
추가 Negative: filled color inside bar, text inside, vertical orientation (가로형이 기본)
```
> Unity에서 Image 컴포넌트의 Fill Amount로 채움 비율을 조절하므로
> 프레임(테두리)과 채움(Fill) 이미지를 각각 별도로 만드는 것이 좋다.

### 슬롯(Slot)
유닛 카드, 생산 큐, 자원 슬롯 등 특정 오브젝트가 들어가는 칸 프레임이다.
내부는 비어 있어야 하며 Unity에서 Image를 배치할 공간을 확보해야 한다.
```
추가 Positive: card slot frame, inventory slot, game UI slot, empty inside,
               decorative border, slight inset shadow effect
추가 Negative: item inside slot, filled center, busy pattern, text
```

### 장식 요소 (구분선, 뱃지 등)
게임 전체 테마와 어울리는 소재감(금속, 돌, 나무 등)을 사용한다.
```
추가 Positive: transparent background, decorative divider, fantasy UI ornament
추가 Negative: solid background, plain line, modern flat design
```

---

## Unity Sprite Import 설정

```
Texture Type          : Sprite (2D and UI)
Sprite Mode           : Single
Pixels Per Unit       : 100
Generate Mip Maps     : OFF
Filter Mode           : Bilinear
Compression           : Normal Quality            (.meta textureCompression: 1)
Android (override)    : ON · Format = Automatic   (.meta overridden: 1 · textureFormat: -1 — 실제로는 ASTC 6x6)
Alpha Is Transparency : ON
```

- **표준의 근거 (사용자 결정 2026-11-30):** 프로젝트의 실제 설정을 표준으로 삼았다. `Sprites/**` · `Art/**`의 `.png.meta` 215개 집계(메인 세션 · 문서 담당 재확인, 2026-11-30): 밉맵은 전부 끔, 압축 품질은 전부 `textureCompression: 1`(Normal), 필터는 Bilinear(`filterMode: 1`)가 대부분이다. Android는 `Sprites/**` 아래 전부 override 켜짐 · `textureFormat: -1`(자동)이다(`Art/VFX/**`의 VFX 텍스처 15개는 override 꺼짐). 「자동」이 실제로 ASTC 6x6로 처리된다는 것은 game-programmer 보고(2026-11-30, 새 앱 아이콘 임포트)다.
- **새 아이콘을 기존 `.meta`에서 복사할 때:** 위 표와 같은지 확인한다. `ui_icon_gold.png.meta`는 필터가 Point라 그대로 복사하면 표준과 달라진다(아래 예외).
- **기존 Point 예외 — 기존 유지(2026-12-01 사용자 결정):** UI 스프라이트 14개가 Point(`filterMode: 0`)다 — 아이콘 `ui_icon_gold` · `population` · `rallypoint` · `timer`, 바 프레임 `ui_bar_hp_frame` · `progress_frame` · `alt_frame`, 패널 `ui_panel_dark` · `light`, 슬롯 `ui_slot_queue` · `icon_dark` · `icon_light`, 버튼 `ui_btn_cancel` · `gold_normal`(2026-11-30 집계). 이 14개는 **Point 그대로 두고 Bilinear로 전환하지 않는다.** 표준(위 표 Bilinear)은 앞으로 새로 만드는 UI 스프라이트에 적용한다. 사용자 결정 원문: 「표준만 잡아두고 원래있던건 놔두자」.
  - **판단 근거:** 메인 세션이 14개를 96 · 64 · 48 px로 밉맵 없이 Point · Bilinear 샘플링해 나란히 비교했다(GPU 샘플링 근사, 2026-12-01). 14개는 픽셀 아트풍이고 두 필터의 차이는 작다 — Bilinear는 외곽 계단이 조금 부드럽고 Point는 픽셀감이 또렷하다. Point로 둔 이유는 문서 · 커밋에서 찾지 못했다. 픽셀 아트 스타일에 맞춘 의도된 설정일 수 있다(추정 — 기록 없음).
  - **9-slice 확인:** 14개 중 9-slice 경계(`.meta`의 sprite `border`)가 있는 것은 패널 2개뿐이다 — `ui_panel_dark` 85 · 70 · 85 · 70(좌 · 하 · 우 · 상), `ui_panel_light` 사방 80. 바 프레임 3 · 슬롯 3 · 버튼 2 · 아이콘 4는 경계가 0이다(2026-12-01, 문서 담당 `.meta` 확인).
  - *(2026-12-01 갱신 — 종전 제목 「기존 Point 예외 — 보류」, 종전 문구 「9-slice 프레임은 필터에 따라 테두리 모양이 달라질 수 있어(추정 — 확인 전) **화면 비교 뒤 전환 여부를 정하는 별도 작업**으로 남겼다([ROADMAP](../ROADMAP.md) 「기획·경제·콘텐츠·UI」). 그 결정 전까지 이 14개는 바꾸지 않는다.」 — 비교 뒤 사용자가 유지로 정해 ROADMAP 항목도 닫힘)*

> *(2026-11-30 갱신 — 종전 표는 밉맵 줄 없이 `Filter Mode : Bilinear` · `Compression : ASTC (모바일)`이었고, 그 아래 기록은 「기존 `ui_icon_gold.png.meta`는 Point · Android `textureFormat: -1`(뜻 미확인)이고 코드로 만든 스킬 아이콘 3개도 이와 같게 맞췄다 — 어느 쪽을 표준으로 할지는 사용자 확인 필요」였다. 사용자가 위 표준으로 정했고, 스킬 아이콘 3개는 Bilinear로 전환했다(game-programmer, 2026-11-30 — [코드 생성 에셋 시험 Plan 13-5](../_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result))).*

---

<a id="claude-code-icons"></a>
## Claude 코드 제작 — 아이콘 · 단순 UI 이미지 (2026-11-30 추가)

AI 이미지 생성 대신 Claude가 코드(Python + Pillow + numpy — 저장소 `Tools/AssetGen/`의 `iconlib.py` · `badgelib.py` · `make_icons.py` · `preview_icons.py`)로 그리는 경로다. 어떤 에셋에 쓰는지 · 공통 절차는 [CommonAssetGuide](CommonAssetGuide.md) 「제작 경로」가 원본이다. 위 「절대 규칙」(1024 × 1024 · 투명 배경 등) · 「아이콘」 · 「에셋 명명 규칙」 · 「폴더 구조」는 그대로 적용된다.

**품질 기준 (스킬 아이콘 3개 시험에서 쓴 값 — 사용자 1차 판정 「조금 단순한 느낌은 있지만 이정도면 괜찮을거같아」):**
- **4096 × 4096에 그린 뒤 1024 × 1024로 줄인다**(가장자리를 매끄럽게).
- 외곽선 거의 검정(`#0A0A0A`) **20~24px**(1024 기준) — 기존 아이콘의 두껍고 균일한 검정 외곽선을 따른 값.
- 주체는 캔버스 약 100~924px 안. 주체당 **3톤 이하 셀 셰이딩** + 위쪽 하이라이트 호 1개 + 작은 반짝이 1~2개. 3톤 제한은 실체가 있는 핵심 형태에만 적용하고, 아래 「형체 없는 표현」 부분에는 적용하지 않는다. *(2026-12-10 갱신 — 종전에는 예외 없이 「주체당 3톤 이하」)*
- **48px · 64px · 128px로 줄여 확인**한다 — 실루엣만으로 구분되는지, 아이콘끼리 주색 계열이 겹치지 않는지. 가는 선 · 복잡한 무늬는 쓰지 않고, 강한 그라데이션은 아래 「형체 없는 표현」에만 쓴다(위 「아이콘」 — AI 생성 경로의 Negative 키워드 `heavy gradients` 는 그대로다). *(2026-12-10 갱신 — 종전 「가는 선 · 복잡한 무늬 · 강한 그라데이션은 쓰지 않는다(위 「아이콘」)」)*
- **형체 없는 표현 — 블러 · 그라데이션 · 반투명 허용 (2026-12-10 사용자 결정 「가이드 규칙 자체를 완화」):** 안개 · 빛 · 김 · 물 표면의 반사 · 물결처럼 **형체가 없는 표현**에는 흐린(블러) 가장자리 · 그라데이션 · 반투명을 쓸 수 있다. 그 부분에는 외곽선을 두르지 않고 3톤 제한도 적용하지 않는다. **핵심 형태(꽃 · 무기 · 건물처럼 실체가 있는 것)는 지금처럼 외곽선 · 셀 셰이딩을 유지**하고, 축소 판독 확인(48 · 64 · 128px와 실제 슬롯 크기)도 그대로 한다 — 형체 없는 부분이 옅어져도 핵심 형태만으로 무엇인지 읽혀야 한다. 반투명은 아래 그림과 섞이게 알파 합성으로 칠한다(`iconlib.over` — 불투명 칠하기 `Canvas.paint` 로 칠하면 가장자리가 어두워진다). 첫 적용은 아래 물안개 사당 아이콘이다. *(「물 표면의 반사 · 물결」을 허용 범위에 넣은 것은 메인 세션 판단이다 — 물안개 아이콘의 수면이 4색(기본 · 그늘 · 밝은 테두리 · 잔물결 링)이라 「주체당 3톤 이하」와 어긋나던 점을 이 범위로 해소했다. 결정 경위 → [물안개 아이콘 Task Plan 10절 U-3 · 16-4](../_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md#16-result))*
- 팀 색(순청 · 순적)은 피한다.
- Import는 위 「Unity Sprite Import 설정」 표준(Bilinear 등)을 따른다. 기존 `.meta`를 복사해 시작하면 표준과 다른 값(예: `ui_icon_gold`의 Point 필터)을 고친다. *(2026-11-30 갱신 — 종전 「같은 종류의 기존 아이콘 `.meta`(`ui_icon_gold.png.meta`)와 같게 맞춘다」)*

<a id="skill-icon-badge"></a>
**스킬 아이콘 15장 — 효과 배지 사전 (2026-12-08 사용자 확정 · 2026-12-09 사용자 수용 「우선 이대로 써볼게」, 사용하며 조정 가능):** 스킬 아이콘은 「이름 그림(종족 특성) + 오른쪽 위 효과 배지」로 그린다. 원칙(사용자): 「스킬의 이름과 효과를 정확히 직관적으로 표현하는게 중요해」.
- **배지 문법:** 화살표 **있음** = 능력치 증감 — 디스크 색은 **누구에게 좋은가**(빨강 `#C22F3C` = 아군 강화 · 파랑 `#1A5FB4` = 적 약화), 흰 기호, 화살표 방향 = 실제 증감. 화살표 **없음** = 특수 효과 — 노랑 `#F2B90F` 디스크 + 짙은 갈색 `#2B1A0C` 기호. **배지 없음** = 순수 피해 스킬.
- **기호 사전(고정):** 칼 = 공격력 · 부츠 = 이동 속도 · 투구 = 방어력 · 하트 = 체력 회복 / 노랑: 방패 = 보호막 · 눈꽃 = 빙결 · 포탑 + 번개 = EMP · 구름 = 연막. 같은 효과는 같은 배지를 쓴다. 새 스킬은 이 사전에서 고르고, 사전에 없는 효과는 기호를 추가하기 전에 사용자에게 확인한다. 스킬이 아닌 버튼 아이콘에도 같은 사전을 쓴다 — 물안개 사당 사용 버튼 = 빨강 하트↑(아군 유닛 · 건물 회복, 2026-12-10).
- **크기 · 배치(1024 기준):** 배지 디스크 바깥 지름 380(외곽선 26 포함) · 중심 (783, 241). 배지 있는 그림은 장변 약 860 · 왼쪽 아래 정렬(필요하면 좌우 반전), 배지 없는 그림은 장변 900~910 · 가운데. 그림과 배지는 겹쳐도 되지만 그림의 핵심부는 가리지 않는다. 외곽선은 최종 26px, 반짝이 장식은 쓰지 않는다 — 위 「품질 기준」의 외곽선 20~24px · 「주체 약 100~924px」 · 「반짝이 1~2개」는 1차 시험 값이며 스킬 아이콘은 이 줄을 따른다.
- **판독 확인:** 48 · 64 · 128px 축소는 점검용이다. 실제 스킬 슬롯에서 아이콘은 1080 기준 약 175px · 배지 약 65px, 720 기준 약 117px · 43px(Unity 편집 모드 렌더 캡처 — 플레이 아님)이므로 그 크기로도 본다.
- **매치 · 생성:** 스킬별 배지 표 · 결정 원문은 [스킬 아이콘 Task Plan 16절](../_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md#16-result). 배지는 `Tools/AssetGen/badgelib.py`, 그림 · 합성은 `make_icons.py`(`ICONS` 표 · `build_icon`)가 그린다 — 핵심 값은 두 파일 머리 주석에 있다. 다시 만들 때 같은 경로에 덮어써 `.meta`(GUID)를 유지한다(스킬 자산 `_icon` 연결 유지).

<a id="mistshrine-icon"></a>
**물안개 사당 사용 버튼 아이콘 — 직접 배치 예외 경로 (2026-12-10, 사용자 테스트 PASS):** `Sprites/UI/Icons/ui_icon_mistshrine.png` — 수면 한가운데 연분홍 연꽃을 반투명 물안개가 덮고 뒤로 피어오르는 그림 + 빨강 하트↑ 배지. 위 스킬 아이콘 줄의 크기 · 배치 규칙 대신 아래를 따른다.
- **만드는 길:** `make_icons.py` 의 `DIRECT_ICONS` 표 · `build_direct` — 스킬 아이콘의 `build_icon`(두 번 그려 외곽선 맞춤 · 장변 약 860 왼쪽 아래 정렬)을 거치지 않는다. 그림을 처음부터 **1024 최종 좌표에 직접** 그린다(4096 캔버스 → 1024 한 번 축소). 다시 줄이고 옮기면 사용자가 고른 시안과 달라지기 때문이다.
- **외곽선:** 수면 바깥 **26 고정**(최종 26과 같음) · 부품 사이 12. 안개 부분은 외곽선 없이 반투명(위 「형체 없는 표현」).
- **안전 범위:** 불투명 핵심부(알파 >200)만 51~973 안에 둔다 — 안개는 캔버스 가장자리에서 부드럽게 사라지며 그 밖으로 퍼져도 된다. 세로 그라데이션도 핵심부 위~아래 범위에 건다.
- **배지 겹침:** 그림(알파 >16) 기준 25% 이하 · 핵심부(알파 >200) 기준 **0%** — 안개는 배지 뒤로 흘러도 되지만 실체는 배지에 가리지 않는다. 배지는 `heal_up` 기본 위치(중심 (783, 241) · 지름 380). 생성 스크립트가 핵심부 범위 · 겹침을 검사해 출력한다.
- **이름 · 실행:** 스킬이 아니므로 `ui_icon_skill_` 이 아니라 `ui_icon_mistshrine.png`(아래 「에셋 명명 규칙」). `make_icons.py … mistshrine` 로 한 장만, 이름 없이 실행하면 스킬 15장과 함께 16장. 실제 버튼에서 1080 기준 약 175px · 720 기준 약 117px(편집 모드 렌더 캡처 — 플레이 아님). 시안 경과 · 실측은 [물안개 아이콘 Task Plan 16절](../_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md#16-result).

**한계:** 기존 아이콘의 금속 베벨 · 보석 · 반짝임 같은 그림풍 질감은 코드로 따라가기 어렵다 — 질감이 중요한 그림(초상화 등)은 기존 AI 생성 경로를 쓴다.

---

<a id="app-icon-android"></a>
## 앱 아이콘 (Android) (2026-12-02 추가)

휴대폰 홈 화면 · 앱 목록에 보이는 게임 아이콘이다. 안드로이드 8.0 이후 런처는 아이콘을 **「배경 한 장 + 전경 한 장」(적응형 아이콘)** 으로 받아 겹친 뒤 기기마다 다른 모양(원 · 둥근 사각 등)으로 잘라 보여 준다. 투명한 한 장만 주면 런처가 바깥을 흰 모양으로 감싸 보일 수 있다 — 2026-11-30 흰 바탕 문제는 적응형을 넣은 뒤 사라졌다(사용자 실기기 확인 2026-12-02 · 런처 동작 자체는 직접 관측하지 않음). 작업 경위 · 실측은 [적응형 앱 아이콘 Task Plan 14절](../_Tasks/2026-11-30/09_34_android-adaptive-app-icon/Plan.md#14-result).

**구성 (현재 채택분, 모두 1024 × 1024 · 폴더 `Sprites/UI/` 바로 아래)**

| 파일 | 역할 | 투명 | 만드는 법 |
|---|---|---|---|
| `icon_app_adaptive_bg.png` | 적응형 **배경** 레이어 | **없음 — 캔버스 끝까지 꽉 채움** | 주황 그라데이션 + 금테 보라 육각판 |
| `icon_app_adaptive_fg.png` | 적응형 **전경** 레이어 | 그림 바깥 투명 | 게임 3D 모델로 그린 여우 마법사와 그림자. **얼굴 · 귀 · 모자는 안전 원 안**, 몸은 아래로 이어짐 |
| `icon_app_legacy.png` | Legacy 칸(안드로이드 7.1 이하) — 네모 한 장 | **없음** | 배경 + 전경을 폰에 보이는 가운데 72/108만큼 자름, 모서리 깎지 않음 |
| `icon_app_round.png` | Round 칸(안드로이드 7.1 원형) — 원 한 장 | 원 바깥 투명 | Legacy와 같은 그림을 원으로 자름 |

- **안전 원:** 적응형 캔버스 108 단위 중 어떤 모양으로 잘려도 보이는 범위는 지름 66 단위 원이다(일반 규격 — 외부 문서 미확인). 1024px 캔버스에서 반지름 ≈ 312.9px. 알아보는 데 꼭 필요한 부분(지금 그림은 얼굴 · 귀 · 모자)을 이 원 안에 둔다. 손과 지팡이 끝은 원 모양 런처에서 잘려도 된다. 글자는 작은 크기에서 읽히지 않아 넣지 않는다.
- **투명 규칙 예외:** 위 「절대 규칙」의 배경 투명은 앱 아이콘의 배경 레이어 · Legacy에 적용하지 않는다(불투명이 아니면 런처가 빈 곳을 채운다). 전경 · Round는 투명을 쓴다.
- **이름 · 폴더:** `icon_app_*`(위 「에셋 명명 규칙」의 `ui_icon_*` · `Icons/` 규약 밖). 기존 기본 아이콘 `icon_app.png`(512) · 고해상도판 `icon_app1.png`(1024) 옆에 둔다.
- **Import:** 위 「Unity Sprite Import 설정」 표준과 같다(Sprite Single · 밉맵 끔 · Bilinear · Android 자동).
- **생성 스크립트:** `Tools/AssetGen/appicon_fox/make_appicon_fox.py`(Python + bpy + Pillow + numpy). 기본 출력은 실행한 폴더의 `assetgen_out/`이며 `Assets/`에 바로 쓰지 않는다. 확인 뒤 필요한 파일만 옮기고, 이미 있는 파일의 `.meta`는 그대로 둔다(GUID가 바뀌면 설정 칸 연결이 끊긴다). 예전 아이콘(인물 셋 + 로고)은 `Tools/AssetGen/make_appicon.py`로 다시 만들 수 있다. 바꾼 경위는 [여우 마법사 앱 아이콘 Task](../_Tasks/2026-12-31/17_30_app-icon-fox/Plan.md)에 있다.

**프로젝트 설정 칸 (Player Settings › Android › Icon — `ProjectSettings.asset`의 `m_BuildTargetPlatformIcons` Android 블록)**

| `m_Kind` | 종류 | 칸 크기(px) | 넣는 텍스처 |
|---|---|---|---|
| 0 | Legacy | 192 · 144 · 96 · 72 · 48 · 36 | `icon_app_legacy` |
| 1 | Round | 192 · 144 · 96 · 72 · 48 · 36 | `icon_app_round` |
| 2 | Adaptive | 432 · 324 · 216 · 162 · 108 · 81 | **[배경, 전경]** 순서 2장 — 첫째 = 배경, 둘째 = 전경 |

- 번호 ↔ 종류는 Unity API로 종류 이름을 지정해 넣은 뒤 YAML로 확인한 값이다(2026-11-30). 숫자만 보고 손으로 고치지 않는다.
- 기본 아이콘 칸(`m_BuildTargetIcons` — 플랫폼 이름 없는 칸)은 `icon_app.png` 그대로다.
- Unity 편집기는 Legacy · Round 칸에 「deprecated and will be removed in a future version of Unity」 문구를 보인다 — Unity 6000.3.5f2에서는 동작한다. Unity를 올리면 이 칸이 없어질 수 있다.

---

## 에셋 명명 규칙

| 종류 | 규칙 | 예시 |
|------|------|------|
| 유닛 초상화 | `[유닛명]_portrait_[팀]` | `pistoleer_portrait_red.png`, `sniper_portrait_blue.png` |
| 아이콘 | `ui_icon_[이름]` | `ui_icon_gold.png`, `ui_icon_population.png` |
| 버튼 | `ui_btn_[이름]_[상태]` | `ui_btn_gold_normal.png`, `ui_btn_cancel.png` |
| 패널 배경 | `ui_panel_[스타일]` | `ui_panel_dark.png`, `ui_panel_light.png` |
| 바 | `ui_bar_[이름]_[종류]` | `ui_bar_hp_frame.png`, `ui_bar_progress_frame.png` |
| 슬롯 | `ui_slot_[이름]` | `ui_slot_queue.png`, `ui_slot_icon_dark.png` |
| 장식 | `ui_deco_[이름]` | `ui_deco_divider.png`, `ui_deco_badge.png` |

### 폴더 구조

```
Assets/_Project/Sprites/
  ├── Units/
  │   └── [유닛명]/
  │       ├── [유닛명]_portrait_red.png   ← 유닛 초상화 (Red 팀)
  │       └── [유닛명]_portrait_blue.png  ← 유닛 초상화 (Blue 팀)
  └── UI/
      ├── Icons/       ← ui_icon_*.png
      ├── Buttons/     ← ui_btn_*.png
      ├── Panels/      ← ui_panel_*.png
      ├── Bars/        ← ui_bar_*.png
      ├── Slots/       ← ui_slot_*.png
      └── Decorations/ ← ui_deco_*.png
```
