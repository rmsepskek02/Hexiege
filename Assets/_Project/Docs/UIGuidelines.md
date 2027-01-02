# UI 가이드라인 — Hexiege

**문서 역할**
- **목적·질문:** UI 시각·레이아웃·애니메이션을 어떻게 일관되게 작성할지 안내한다.
- **포함:** 화면 분류·표준값·연결 예시와 디자인 원칙.
- **제외·담당:** 필수 동작은 [공통 UI](GameSystemRules/GameSystemRules_UI.md)·화면별 규칙, 제작 절차는 [UIAssetGuide](Assets/UIAssetGuide.md), 구현 현황은 [Status](PROJECT_STATUS.md).
- **원본·참조:** 시각/구현 가이드이며 제품 동작의 규칙 원본을 대체하지 않는다.
- **갱신:** 승인된 시각 기준·공통 구현 관례가 바뀌면 관련 예시와 본문을 함께 갱신한다. 적용 일지는 이력에 둔다.

**최종 수정일:** 2026-10-21
**적용 범위:** 모든 UI 씬 (Game.unity, Lobby.unity)

이 문서는 시각 분류·레이아웃·애니메이션 표준값과 연결 예시를 다룬다. 필수 동작은 [공통 UI 규칙](GameSystemRules/GameSystemRules_UI.md), 패널 조작은 [건물 패널 규칙](GameSystemRules/GameSystemRules_BuildingPanelsUI.md), 경기 화면은 [경기 흐름 UI](GameSystemRules/GameSystemRules_MatchFlowUI.md), 설정은 [설정 UI](GameSystemRules/GameSystemRules_SettingsUI.md)를 따른다.

---

## 1. UI 분류 기준

### 1-1. Context(맥락)별 분류

| 분류 | 설명 | 현재 구현 예시 |
|------|------|--------------|
| **인게임 컨텍스트 패널** | 맵 상호작용으로 열리는 패널 (타일/건물 탭 시 등장) | BuildingPlacementUI, ProductionPanelUI |
| **게임 상태 알림 패널** | 게임 흐름 변화를 알리는 대형 UI | GameEndUI |
| **시스템 팝업** | 사용자 결정이 필요한 오버레이 다이얼로그 | RematchRequestPopup |
| **HUD** | 항상 표시되는 인게임 정보 | GameHudUI (골드, 인구, 타이머) |
| **토스트 알림** | 일시적 피드백 메시지 (자동 사라짐) | ToastUI. 같은 종류의 중복 처리·큐 동작은 [건물 패널 규칙](GameSystemRules/GameSystemRules_BuildingPanelsUI.md) 「생산 패널 UI」 규칙 25 참조 |
| **로비 UI** | 로비 씬 탭/서브뷰 전환 | TabBarView, BattleRootView 서브뷰 |
| **전역 공통 UI** | 씬 전환과 무관하게 항상 사용 가능한 공통 팝업/로딩 | UIManager (ConfirmPopup + LoadingIndicator — Login 씬 1회 생성, DontDestroyOnLoad) |
| **스플래시 오버레이** | 앱 진입 시 초기화 중 표시, 화면을 눌러 주세요 흐름 | SplashOverlayView (Login 씬 전용, SortingOrder 200) |

---

### 1-2. 애니메이션 방향 기준

| 방향 | 의미 | 적용 분류 |
|------|------|---------|
| **하단 슬라이드 업** | "꺼내는" 느낌 — 맵 탭 → 패널 올라옴 | 인게임 컨텍스트 패널 (현재 및 향후 추가 패널 동일) |
| **상단 슬라이드 다운** | "드리우는" 느낌 — 게임 종료 선언 | 게임 상태 알림 패널 |
| **좌/우 슬라이드** | "전환하는" 느낌 — 탭 간 이동 | 로비 탭 전환 (UIAnimator SlideLeft/Right 구현 예정) |
| **DOFade만** | "나타나는" 느낌 — 위치 이동 없이 등장 | 시스템 팝업, 토스트 알림, 로비 서브뷰 전환 |
| **값 변화 애니메이션** | 숫자 증감, 색상 flash — 항상 표시되는 HUD 전용 | HUD |

---

## 2. 분류별 애니메이션 표준값

> `AnimatedPanel` 컴포넌트 Inspector 기본값 기준.
> 체감이 다르면 Inspector에서 개별 조정 가능.

### 인게임 컨텍스트 패널 (SlideFromBottom)
| 항목 | 값 |
|------|-----|
| AnimationType | `SlideFromBottom` |
| ShowDuration | `0.25f` |
| HideDuration | `0.2f` |
| SlideOffset | `300f` (px) |
| Ease | `OutCubic` (UIAnimator 고정) |
| 배경 오버레이 | 있는 경우 즉시 CanvasGroup 전환 (하단 참조) |

### 게임 상태 알림 패널 (SlideFromTop)
| 항목 | 값 |
|------|-----|
| AnimationType | `SlideFromTop` |
| ShowDuration | `0.25f` |
| HideDuration | `0.2f` |
| SlideOffset | `300f` (px) |
| Ease | `OutCubic` (UIAnimator 고정) |

### 시스템 팝업 / 토스트 알림 (DOFade)
| 항목 | 값 |
|------|-----|
| 구현 방식 | `DOFade` 직접 호출 (AnimatedPanel 미사용) |
| FadeIn Duration | `0.2f` |
| FadeOut Duration | `0.15f` |
| SetUpdate | `true` (timeScale=0 대응) |

### 로비 탭 전환 (SlideLeft/Right) — 구현 예정
| 항목 | 값 |
|------|-----|
| AnimationType | `SlideLeft` / `SlideRight` (UIAnimator 추가 예정) |
| Duration | `0.25f` |
| Ease | `OutCubic` (예정) |

---

## 3. 배경 오버레이 처리 규칙

슬라이드 애니메이션이 있는 패널에 반투명 배경(Overlay)이 필요한 경우:

배경의 CanvasGroup 값·active 유지·오버레이 소유와 입력 차단은 [공통 UI 규칙](GameSystemRules/GameSystemRules_UI.md) 「공통 UI 규칙」 규칙 5가 원본이다. 슬라이드가 끝날 때까지 배경 전환을 지연시키는 별도 사본 규칙을 두지 않는다. 아래는 연결 예시다.

### Inspector 연결 방법
1. 배경 오브젝트에 `CanvasGroup` 컴포넌트 부착
2. `AnimatedPanel` 컴포넌트의 `Background Overlay` 필드에 해당 CanvasGroup 연결
3. 배경 오브젝트는 항상 **active 상태** 유지 (초기 숨김은 CanvasGroup alpha=0이 담당)

> `Background Overlay` 필드가 비어있으면 배경 없이 동작 — 기존 패널에 영향 없음.

### 씬 계층 예시
```
[UI] Canvas
  ├─ Background               ← 공유 배경. CanvasGroup + Button + SharedBackgroundButton 부착, 항상 active
  ├─ ProductionPopup          ← AnimatedPanel 부착, _backgroundOverlay = 공유 Background
  │   └─ ContentPanel         ← 실제 콘텐츠 (자식 Background 없음)
  └─ BuildingPopup            ← AnimatedPanel 부착, _backgroundOverlay = 공유 Background
      └─ ContentPanel
```

> 공유 Background 하나를 모든 패널이 공유 — 한 번에 하나의 패널만 열리는 구조이므로 충분.
> 패널 Show() 시 `SharedBackgroundButton.Register(Close)`, Close() 시 `Unregister()` 호출.

---

## 4. 앵커 & 레이아웃 규칙

> 기기별 해상도 대응의 필수 조건은 [공통 UI 규칙](GameSystemRules/GameSystemRules_UI.md) 「공통 UI 규칙」 규칙 1~4(Canvas Scaler·앵커·자식 이미지·Safe Area)를 따른다. 이 가이드의 연결 예시는 현행 구현 완료 여부를 판정하는 자료가 아니다.

### 반응형 팝업 설정

삭제된 자동 배치 메뉴에 의존하지 않고 현재 프리팹을 Inspector에서 구성한다. 기존 예시의 VerticalLayoutGroup 패딩20·spacing8, 슬롯 AspectRatioFitter1.5:1, TMP `enableAutoSizing`은 시각 조정용 설정이며 모든 팝업의 강제값이 아니다. 필수 반응형 조건은 위 UI 규칙을 따른다. [이전 메뉴 안내](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-ui-deleted-menu).

---

## 5. 스타일 가이드

### 폰트

폰트 에셋과 역할별 Light/Bold 선택은 [GameSystemRules_UI.md 「공통 UI 규칙」 규칙 6. 기본 폰트](GameSystemRules/GameSystemRules_UI.md#폰트)를 따른다. 제목·조작·항목 이름·상시 HUD·placeholder는 Bold, 실제 정보값·입력값·설명은 Light로 구분하며 세부 역할표와 가독성 보조 조건은 해당 원본만 관리한다.

이 기준은 전체 UI 적용 완료나 실기 가독성 검증 완료를 뜻하지 않는다. 최소 글자 크기는 아직 별도 논의 대상이며, 구체적인 폰트 크기·색상 팔레트·버튼 스타일은 승인된 시각 작업에 따라 기록한다.

### 줄 바꿈

- 한글은 단어 가운데에서 줄을 나누지 않는다. `TMP Settings`의 `Use Modern Line Breaking`(한글)을 켜 두어 모든 글에 적용된다(2027-01-03).
- 한 단어가 한 줄보다 길 때만 글자 단위로 나뉜다.

### 입력창

입력창 배경은 기존 공통 `Assets/_Project/Sprites/UI/ui_input_light.png` 에셋을 동일하게 사용한다. placeholder는 실제 Bold, 입력값은 Light로 두며 위 폰트 원본의 씬/런타임 일치 계약을 따른다. 배경 에셋 정합화 때문에 기존 입력·검증·키보드 동작을 바꾸지 않는다.

---

## 6. Inspector 연결 체크리스트

### AnimatedPanel 부착 시
- [ ] `Animation Type` 설정 (SlideFromBottom / SlideFromTop / PopupFade)
- [ ] `Show Duration` / `Hide Duration` 기본값 확인
- [ ] `Slide Offset` (슬라이드 타입만, 기본 300f)
- [ ] `Background Overlay` — 배경이 있는 패널만 연결 (없으면 비워둠)
- [ ] 배경 오브젝트 active 상태 확인 (초기 숨김은 CanvasGroup alpha=0이 담당)

### CanvasGroup 관련
- [ ] AnimatedPanel이 있는 오브젝트: CanvasGroup 자동 추가됨 (수동 불필요)
- [ ] 배경 오버레이 오브젝트: CanvasGroup 수동 부착 필요
- [ ] 시스템 팝업(DOFade 직접 사용): CanvasGroup 수동 부착 필요

---

## 7. 향후 추가 UI 적용 가이드

### 인게임 컨텍스트 패널 추가 시
1. 패널 오브젝트에 `AnimatedPanel` 부착
2. `AnimationType = SlideFromBottom`
3. 반투명 배경이 필요하면 → 배경 오브젝트 생성 + CanvasGroup + `Background Overlay` 연결
4. 부모 스크립트에서 `_popup.Show()` / `_popup.Hide()` 호출

### 로비 탭 전환 추가 시 (구현 예정)
- `UIAnimator.SlideLeft()` / `SlideRight()` 추가 후 이 가이드 업데이트
- 현재 뷰: SlideOut → 새 뷰: SlideIn (방향에 따라)

### 토스트 알림 추가 시

- 기존 `ToastUI`를 사용한다. 큐·같은 종류 중복 처리는 [건물 패널 규칙](GameSystemRules/GameSystemRules_BuildingPanelsUI.md) 「생산 패널 UI」 규칙 25를 따른다.
- 애니메이션: DOFade (슬라이딩 없음)
- 성공(초록) / 실패(빨강) / 정보(파랑) 색상 구분

토스트의 현재 진입점·큐·중복 처리는 위 원본을 따르며 별도 ToastManager 신설 계획을 유지하지 않는다. [이전 사본 정리 경위](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-ui-toast-history).
