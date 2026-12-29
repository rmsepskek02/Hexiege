# Game System Rules — Canvas SortingOrder

- **목적·답하는 질문:** 겹친 UI가 올바른 순서로 보이도록 Canvas 정렬 책임과 대역을 판단한다.
- **포함:** 전역 SortingOrder 대역, 씬/전역 프리팹 계층, 새 Canvas 추가 기준
- **제외·담당 문서:** 팝업·입력 동작은 [UI](GameSystemRules_UI.md), 색상·레이아웃 지침은 [UIGuidelines](../UIGuidelines.md), 작업 회차는 Task/History
- **권위원본·주요 참조:** Canvas 정렬 구조·대역의 규칙 원본; 실제 씬·프리팹 구성과 대조
- **갱신 조건·방법:** Canvas 추가·계층·정렬값 변경 때 해당 표와 규칙을 함께 갱신하고 일회성 수정·검증 보고를 본문에 쌓지 않는다.

## 이 문서의 목적 (자연어 설명)

Hexiege는 여러 개의 UI가 화면에 겹쳐서 그려집니다. HUD 위에 패널이 뜨고,
패널 위에 확인 팝업이 뜨고, 그 위에 로딩 화면이 뜨는 식입니다.
이렇게 겹쳐 그려지는 UI는 "그리는 순서 번호(SortingOrder, 줄여서 SO)"를 가집니다.
**번호가 클수록 더 앞(위)에 그려집니다.**

문제는 이 번호를 각 UI가 제각각 정하면, 어떤 팝업이 다른 팝업에 가려져
안 보이는 버그가 생긴다는 점입니다. (실제로 인게임 설정 창의 포기 확인 팝업이
설정 창 뒤에 깔려 안 보이던 버그가 있었습니다.)

이 문서는 그런 가림 버그를 막기 위해, **어떤 종류의 UI가 어떤 SortingOrder
대역을 써야 하는지**를 프로젝트 전체 기준으로 정리한 것입니다.
새 Canvas를 추가하거나 기존 UI의 그리기 순서를 바꿀 때는 반드시 이 문서를
기준으로 삼고, 기준을 벗어나는 값을 쓸 경우 이 문서를 함께 갱신해야 합니다.

---

## 목차

- [전역 SortingOrder 대역 규칙](#전역-sortingorder-대역-규칙)
- [씬별 Canvas 구조](#씬별-canvas-구조)
- [전역 프리팹 Canvas](#전역-프리팹-canvas)
- [새 Canvas 추가 시 규칙](#새-canvas-추가-시-규칙)

---

## 전역 SortingOrder 대역 규칙

UI의 성격에 따라 아래 대역을 사용한다. 같은 성격의 UI는 같은 대역 안에 둔다.

| SortingOrder | 대역 이름 | 용도 |
|---|---|---|
| 0 | HUD | 각 씬의 메인 UI 루트 (HUD, 로비 UI, 로그인 UI 등) |
| 100 | UIManager Canvas | 전역 공통 UI 루트. BlockingOverlay(패널 뒤 반투명 배경), ConfirmPopup/LoadingIndicator/BlockingOverlay 소속 |
| 200 | 패널 | 일반 패널 본체 (인게임 설정, 건물/생산 팝업, 게임 종료 패널 등). Canvas Override로 부여 |
| 205 | 연결 지연 알림(가운데 작은 알림) | Game 씬 `NetworkLagBanner` — 패널 위·덮개 아래. 터치를 받지 않는다(입력 통과) |
| 210 | 연결 지연 덮개 | Game 씬 `NetworkLagOverlay` — 패널(200) 위라서 덮개 전에 열려 있던 패널 입력도 막는다 |
| 211 · 212 | 덮개 위 설정 | 덮개가 떠 있는 **동안에만** 설정 여는 버튼(평소 HUD 0)을 211, 설정 창(평소 200)을 212로 올리고 덮개가 내려가면 되돌린다(코드 상수 — 씬 값은 평소 값 그대로) |
| 250 | 모달 팝업 | 패널 위에 떠야 하는 모달(ConfirmPopup 등). Canvas Override로 부여 |
| 300 | 로딩 인디케이터 | 모든 UI보다 위에 떠야 하는 최상위 로딩 화면 |

- 대역 간 우선순위: HUD(0) < UIManager(100) < 패널(200) < 모달(250) < 로딩(300)
- 인게임 연결 상태 UI(2026-12-07 추가): 패널(200) < 띠(205) < 덮개(210) < 덮개 중 설정 버튼(211) < 덮개 중 설정 창(212) < 모달(250). 띠와 덮개는 동시에 뜨지 않는다. 포기 확인 팝업(250)·로딩(300)은 원래 덮개 위라 손대지 않고, 결과 화면(200)은 결과가 나면 덮개를 내리므로 겹치지 않는다. 화면 동작은 [MatchFlowUI](GameSystemRules_MatchFlowUI.md) 「인게임 연결 상태 UI」.
- BlockingOverlay는 SO=100이므로 패널(200)·모달(250)보다 항상 뒤에 그려진다.
  → 반투명 배경이 패널이나 팝업 본체를 덮지 않는다.

---

## 씬별 Canvas 구조

### Login.unity

| GO 이름 | SortingOrder | OverrideSorting | 역할 |
|---|---|---|---|
| Canvas | 0 | false | Login 메인 UI 루트 |
| UIManager Canvas | 100 | false | 전역 공통 UI (ConfirmPopup/LoadingIndicator/BlockingOverlay 소속) |
| SplashOverlay Canvas | 200 | false | 부팅 스플래시 오버레이 |
| NetworkErrorPopup | 250 | true | 네트워크 에러 팝업(모달). 스플래시(200) 위에 떠야 한다 — 2026-12-17 200 → 250, 씬 반영은 메뉴 `Hexiege/Setup/Login/Wire Network Error Popup` 실행으로 한다([로그인 인터넷 없음 안내 Plan](../_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md) 11절) |
| AnonymousWarningPopup | 200 | true | 익명 로그인 경고 팝업 |

### Lobby.unity

| GO 이름 | SortingOrder | OverrideSorting | 역할 |
|---|---|---|---|
| [UI] Canvas | 0 | false | 로비 UI 루트 |

### Game.unity

| GO 이름 | SortingOrder | OverrideSorting | 역할 |
|---|---|---|---|
| [UI] | 0 | false | 인게임 HUD 루트 |
| Panel (InGameSettings 자식) | 200 | true | 인게임 설정 패널 본체 |
| BuildingPopup | 200 | true | 건물 정보 팝업 |
| BuildingActionPanel | 200 | true | 건물 배치/액션 패널 |
| MistShrinePanel | 200 | true | MistShrine(물안개 힐) 전용 패널 — BuildingActionPanel 복제로 생성되어 SO 200을 승계 |
| ProductionPopup | 200 | true | 유닛 생산 팝업 |
| GameEndPanel | 200 | true | 게임 종료 패널 |
| NetworkLagBanner (`[UI]/SafeAreaContainer` 아래) | 205 | true | 연결 지연 알림(가운데 작은 알림). **GraphicRaycaster 없음** — 누를 것이 없고 터치를 뒤로 통과시키기 위한 의도된 구성(규칙 1은 버튼·입력이 있는 Canvas가 대상) |
| NetworkLagOverlay (`[UI]` 아래) | 210 | true | 연결 지연 덮개. GraphicRaycaster 포함 |

---

## 전역 프리팹 Canvas

씬에 종속되지 않고 프리팹 자체에 독립 Canvas를 가진 UI.

| 대상 | SortingOrder | 비고 |
|---|---|---|
| LoadingIndicator.prefab | 300 | 독립 Canvas, OverrideSorting=true |
| ConfirmPopup.prefab | 250 | 독립 Canvas, OverrideSorting=true, GraphicRaycaster 포함 |

기존 추가 예정 표기는 [이전 원문](../History/ImplementationVerificationHistory.md#role-maintenance-20261016-round2-rules-canvassortingorder-01)에 보존한다. 현재 표는 프리팹 직렬화 필드 확인이며 새 실행·실기 수용을 뜻하지 않는다.

---

## 새 Canvas 추가 시 규칙

**규칙 1. Canvas Override 추가 시 GraphicRaycaster 함께 추가**
독립 Canvas(OverrideSorting=true)를 가진 UI 요소는 자체 GraphicRaycaster를
반드시 함께 가져야 한다. Canvas만 추가하고 Raycaster가 없으면 그 UI 안의
버튼·입력이 동작하지 않는다.

**규칙 2. 대역을 벗어나는 값은 이 문서 업데이트 필수**
위 [전역 SortingOrder 대역 규칙](#전역-sortingorder-대역-규칙)에 정의되지 않은
SortingOrder 값을 사용해야 하는 경우, 임의로 값을 정하지 말고 이 문서에
새 대역 또는 항목을 추가한 뒤 적용한다. 문서와 실제 씬 값은 항상 일치해야 한다.

**규칙 3. DontDestroyOnLoad GO는 씬 계층 루트에 배치**
씬 전환에도 살아남아야 하는 GameObject(DontDestroyOnLoad 대상)는 반드시
씬 계층의 **루트**에 배치한다. 다른 GO의 자식으로 두면 씬 전환 시 부모와 함께
파괴되어 DontDestroyOnLoad가 무력화된다.
