# Plan — 로그인 중 인터넷이 없을 때 안내 추가

## 이 문서는 무엇인가

이 계획대로 하면 다음처럼 된다.

- 로그인하다가 **인터넷 문제로 서버(UGS) 연결이 실패하면, 닉네임 화면이나 로비로 넘어가지 않고 「네트워크 설정을 확인하고 다시 시도하세요」 안내를 띄운다.**
- **앱을 켰을 때의 자동 로그인**이면, 안내의 확인을 누르면 로그인을 **다시 시도**한다. 인터넷이 돌아왔으면 평소처럼 진행된다.
- **직접 누르는 로그인**(Google · 이메일 · 이메일 인증 확인 · 게스트)이면, 안내를 닫은 뒤 **그 화면에 그대로 머문다.** 다시 누르면 다시 시도된다.
- 안내 화면은 새로 만들지 않고 Login 씬에 이미 있는 **네트워크 오류 팝업**을 다시 쓴다.
- 인터넷 문제가 아닌 서버 쪽 실패는 지금 규칙대로 둔다(범위 — U-1).

원인과 근거(파일 · 행)는 [Research.md](Research.md)에 있다. 이 문서는 코드를 읽고 쓴 계획이다. 2026-12-17 구현 내용은 [11절](#11-구현-결과-2026-12-17)에 있다.

> **기존 로직 제거 — 없음.** `LoginUseCase.BridgeToUGSAsync` 의 catch(실패를 로그로 남기고 `false` 반환)는 지우지 않고, 실패 원인을 함께 남기도록 넓힌다. 호출부의 「경고 후 Success 반환」은 **인터넷 원인일 때만** 새 결과로 갈라지고, 그 밖의 원인은 지금 줄을 그대로 탄다. 그래서 WORKFLOW [4] 「기존 로직 제거 규칙」의 비활성화 대상이 없다.

> **현재 상태 (2026-12-17): 구현 완료(11 · 12 · 13절) · main 반영 — 미검증(실기기 · 컴파일 필요).** 메뉴 스크립트는 사용자가 실행했고(「정상완료됐오」) Login.unity는 사용자가 커밋했다(`956814a`). 12 · 13절 코드는 `db75c55` · `9a413cf`. 클라우드 작업 환경에는 Unity가 없어 **컴파일하지 못했고, 휴대폰 테스트(T1~T6 · T10)도 아직이다.** 상시 문서는 사용자 지시 「테스트를 제외하고 문서도갱신해서 병합 푸시해줘」(2026-12-17)로 테스트 전에 반영했다(9절). 진단 로그 존속 결정(6절)은 테스트 뒤로 남긴다.
>
> [이전 상태 원문] **현재 상태 (2026-12-17): 구현 완료 — 사용자 Unity 컴파일 · 메뉴 스크립트 실행 · 실기 테스트 대기.** 8절 결정은 모두 기준안(U-1 ① · U-2 A · U-3 ①)으로 정해졌다. 씬 작업은 메뉴 스크립트 방식으로 진행한다(11-1). 클라우드 작업 환경에는 Unity가 없어 **컴파일하지 못했다.**
>
> [이전 상태 원문] 작성 — 사용자 확인(8절 U-1 · U-2 · U-3)과 구현 승인 대기. 씬 작업(팝업 본문 글자 연결)은 사용자 지시 「그럼 우선 유니티 씬작업은 놔두고 문서작성진행해」(2026-12-17)로 **보류**한다.

**표기:** `[사용자 결정]` = 사용자 원문이 있는 결정 · `[제안]` = 이 문서의 제안(결정 아님) · `[사용자 확인]` = 8절에서 정할 것 · **추정** = 근거 없는 추론. 경로 머리 `Scripts/` = `Assets/_Project/Scripts/`.

---

## 0. 근거로 읽은 규칙

[GameSystemRules](../../../GameSystemRules.md) 인덱스를 읽었다. 로그인 · 인증은 인덱스의 게임 규칙 파일이 아니라 [AuthSystemRules](../../../AuthSystemRules.md)가 원본이다(AGENTS.md 「기획 / 설계 문서」 — 「로그인/인증 시스템 규칙」). 화면 규칙은 [GameSystemRules_UI](../../../GameSystemRules/GameSystemRules_UI.md)를 따른다.

| 규칙 | 원문 요지 | 이 Plan에서 |
|---|---|---|
| AuthSystemRules 「자동 로그인」 규칙 2 | 네트워크 오류 → 네트워크 오류 팝업 표시 후 재시도 유도 | **자동 로그인 안내 + 다시 시도의 직접 근거**(3-3) |
| 같은 문서 「오류 처리」 규칙 1 | 네트워크 오류 → 「네트워크 설정을 확인하고 다시 시도하세요」 팝업, 확인 후 현재 화면 유지 | 안내 문구 · 직접 로그인의 「화면 유지」(3-4). 지금 규칙은 「Firebase 인증 중」으로 한정돼 있어 UGS 단계까지 넓히는 문서 반영이 필요하다(9절) |
| 같은 문서 「오류 처리」 규칙 3 | UGS 연결 실패 → 멀티플레이 제한 안내, 로그인 성공 처리 후 Lobby 이동 | **이번 변경과 충돌한다** — 인터넷 원인일 때는 진행하지 않는다. 규칙을 원인별로 나누는 결정 = U-1 |
| 같은 문서 「Firebase ↔ UGS 연결 구조」 | 흐름 조율 = `LoginUseCase.BridgeToUGSAsync()`, SDK 작업 = Infrastructure `UgsAuthenticationService` | 레이어 배치(3-1 · 3-2) |
| GameSystemRules_UI 「공통 UI 규칙」 규칙 8 · 9 | 버튼으로 응답해야 진행되는 알림은 모달, 배경 탭으로 닫히지 않는다 | 기존 팝업이 이미 모달(`ShowBlockingOverlay()` 콜백 없음) — 유지(4절) |
| GameSystemRules_UI 「공통 UI 규칙」 블로킹 오버레이 항목 | 배경 오버레이는 UIManager 단일 소유, 점유와 반납은 짝 | 다시 시도 경로에서도 `Show` / `Hide` 짝 유지(3-3) |
| WORKFLOW [4] 「테스트 항목 진단 로그 규칙」 · LogRules §1.2 · §1.4 · §1.5 · §1.14 | 테스트 항목마다 로그 판정 수단 · `key=value` · 운영 로그는 `LogEvent` 키 · 상태 변화 시점에만 | 6절 |
| WORKFLOW [5-2](2026-12-17 개정) | 씬 · 프리팹 작업은 메뉴 스크립트 또는 batchmode, 작업 환경에 맞춰 추천 → 사용자 결정 | 4절 씬 작업(보류) |
| CLAUDE.md 규칙 3 · 6 | 구현 = game-programmer, 범위 밖 개선은 제안만 | 5절 · 8절 U-1 |

---

## 1. 결정 · 출발점 `[사용자 결정]`

| # | 내용 | 원문 · 날짜 |
|---|---|---|
| D-1 | 로그인 중 인터넷이 없을 때 안내를 넣는다 | 「로그인 과정중 인터넷 연결이없는경우 안내부족한건 넣어야해」(2026-12-08, ROADMAP) |
| D-2 | 문서를 먼저 읽고 보고 → 이 방향으로 task 문서 작성 | 「문서 먼저 읽고 보고해줘」 · 「그럼 우선 유니티 씬작업은 놔두고 문서작성진행해」(2026-12-17) |
| D-3 | 씬 작업은 보류 | 위 2026-12-17 원문 |
| D-4 | 씬 작업 방식은 메뉴 스크립트 또는 batchmode, 작업 환경을 고려해 추천하고 사용자가 결정 | 「메뉴스크립트 또는 배치모드를 통해서 하는데 작업 환경을 고려하여 사용자에게 추천방식을 제안하고 사용자가 결정하여 진행하는방향으로 하자」(2026-12-17) — WORKFLOW [5-2]에 반영 |
| D-5 | 8절 U-1 ① · U-2 A · U-3 ① (모두 기준안)으로 구현 | 「추천대로 진행」(2026-12-17) |
| D-6 | 씬 작업은 메뉴 스크립트로 한다(클라우드 작업 환경에 Unity 없음 — batchmode 추천 불가) | 「그리고 메뉴스크립트 안내해줘」(2026-12-17) |
| D-7 | 이 Task의 문서 · 코드는 작성 · 완료되는 대로 main에 병합하고 푸시 | 「문서는 작성되는 대로 바로 메인에 병합하고 푸시해줘」 · 「완료되면 바로 메인에 병합하고 푸시도해줘」(2026-12-17) |

---

## 2. 판단 시점 — 실패한 순간에 가른다 `[제안]`

로그인 버튼을 누를 때 따로 인터넷을 확인하지 **않는다.** 이유:

1. 로그인 전에 쓸 수 있는 인터넷 확인 수단이 없다. 인게임 도구 `InternetReachabilityProbe` 는 UGS 로그인 뒤에만 동작한다(Research 5절). 새로 만들면 확인 대상 주소 · 시간 한도라는 새 결정이 생긴다.
2. 미리 확인해도 확인 직후에 끊길 수 있어, 실패한 순간의 처리는 어차피 필요하다.
3. Firebase 단계의 인터넷 오류는 이미 실패한 순간에 팝업을 띄운다(Research R-5). 같은 방식으로 UGS 단계만 메우면 된다.

---

## 3. 파일별 변경 `[제안]`

### 3-1. Infrastructure — 인터넷 원인 판정

- `Scripts/Infrastructure/Auth/UgsAuthenticationService.cs`: UGS SDK 예외 중 **연결 실패 · DNS 실패 · 시간 초과**에 해당하는 것을 가려내는 판정을 둔다. 판정 기준(예외 형식 · 오류 코드)은 구현 때 SDK 소스로 확정한다(W-1).
- 판정 결과를 Application에 알리는 방법: Application의 `IUgsAuthenticationService` 에 판정 메서드(예: 예외를 받아 인터넷 원인인지 돌려주는 메서드)를 추가한다. Application 레이어는 UGS SDK 형식을 직접 참조하지 않는다(AuthSystemRules 「레이어별 구성」).

### 3-2. Application — 실패 원인을 호출부에 전달

- `Scripts/Application/UseCases/LoginUseCase.cs`
  - `BridgeToUGSAsync` 의 catch에서 3-1 판정을 써서 **이번 실패가 인터넷 원인인지**를 기록한다(예: `LastUgsBridgeFailedByNetwork`). 기존 `LastUgsBridgeSucceeded` · 반환값 `bool` · 운영 로그 `UgsBridgeFailed` 는 유지하고, 운영 로그에 `Cause=Network|Other` 필드만 더한다(LogRules §1.4 — 기존 키에 필드 추가, 새 키 없음).
  - 로그인 메서드 5곳(`TryAutoLoginAsync` · `SignInAnonymouslyAsync` · `SignInWithGoogleAsync` · `SignInWithEmailAsync` · `CheckEmailVerifiedAsync`): 브릿지가 **인터넷 원인으로** 실패하면 Success 대신 **새 결과**를 돌려준다.
    - `AutoLoginResult` · `LoginResult` 에 `NetworkUnavailable` 값을 추가한다 `[제안]`. `CheckEmailVerifiedAsync` 는 지금 `bool` 이라, 인터넷 원인을 구분하려면 반환 형식을 바꾸거나 `LastError` 로 알린다 — 구현 때 호출부가 적은 쪽을 고른다(호출부는 `EmailVerifyView` 1곳).
    - 직접 로그인 메서드는 기존 Firebase 오류처럼 `LastError = new AuthException(AuthErrorReason.NetworkError, …)` 로도 알릴 수 있다. 그러면 View의 기존 「NetworkError → 팝업」 분기를 그대로 탄다(Research R-5). 두 방식 중 무엇을 쓸지는 구현 때 game-programmer가 호출부 변경이 적은 쪽으로 정하고 보고한다.
  - 그 밖의 원인 실패는 지금 줄 그대로(경고 후 Success, 오류 처리 규칙 3).

### 3-3. Bootstrap — 자동 로그인 안내와 다시 시도

- `Scripts/Bootstrap/LoginBootstrapper.cs` `InitializeAndDispatchAsync`: `TryAutoLoginAsync()` 가 `NetworkUnavailable` 이면
  1. 로딩 표시를 끄고 네트워크 오류 팝업을 띄운다(4절).
  2. 팝업의 확인을 누르면 자동 로그인을 **다시 시도**한다(스플래시 상태 글자 「로딩 중...」 표시 → `TryAutoLoginAsync()` → 결과에 따라 기존 분기). 다시 실패하면 1로 돌아간다.
     - 앱을 처음 켤 때의 자동 로그인과 같은 모양이다 — 이 단계에서는 도는 로딩 인디케이터(`ShowLoading(true)`)를 켜지 않는다. 도는 인디케이터는 Tap to Start를 누른 뒤 씬 전환(`SceneLoader.Load`)에서 켜진다.
     - [이전 문구] 「로딩 표시 → `TryAutoLoginAsync()` → 결과에 따라 기존 분기」 — 도는 인디케이터로 읽힐 수 있어 실제 동작에 맞춰 고쳤다(2026-12-17, 11절).
  3. 닉네임 화면 · 로비로 넘어가지 않는다. 그래서 Research R-2(빈 프로필을 「처음」으로 오판)는 이 경로에서 생기지 않는다.
- 다시 시도는 사용자가 누를 때만 한다. 자동 반복 · 새 타이머는 두지 않는다 `[제안]`.
- Splash 「Tap to Start」 와의 순서: 지금은 자동 로그인 결과가 나온 뒤 Tap to Start를 띄운다. 인터넷 원인이면 Tap to Start 대신 팝업을 바로 띄운다 `[제안]` — 탭한 뒤에 띄울지는 U-3.

### 3-4. Presentation — 직접 로그인 안내

- `LoginSelectView.cs`(Google) · `EmailLoginView.cs` · `EmailVerifyView.cs` · `AnonymousWarningPopup.cs`: 새 결과(또는 `NetworkError`)이면 네트워크 오류 팝업을 띄우고 **현재 화면에 머문다**(오류 처리 규칙 1 「확인 후 현재 화면 유지」). 버튼은 다시 누를 수 있게 돌려놓는다.
- `NicknameSetupView.cs`: 이번 변경 뒤에는 인터넷 원인으로 이 화면에 오는 길이 없어진다. 화면 안에서 저장할 때 인터넷이 끊기는 경우(저장 실패 글자)는 범위 밖으로 두고 8절에서 묻는다(U-1 ③).

### 3-5. 팝업 — 본문 글자

- `Scripts/Presentation/UI/Views/Login/NetworkErrorPopup.cs`: 본문을 코드에서 넣는 필드(`TMP_Text`)와 `Show(onConfirm)` 처럼 확인 뒤 할 일을 받는 형태를 더한다(자동 로그인 다시 시도용). 콜백이 없으면 지금처럼 닫기만 한다 — 기존 호출부 6곳은 바뀌지 않는다.
- 본문 글자 필드를 씬의 `MessageText` 에 연결하는 일 = **씬 작업(보류)**. 대안은 U-2.

---

## 4. UI 방식

| 항목 | 내용 |
|---|---|
| 다시 쓰는 것 | Login 씬의 기존 `NetworkErrorPopup`(모달, 확인 · 닫기 버튼). 이미 로그인 View 6곳과 Bootstrapper에 연결돼 있다(Research 4절) |
| 새로 필요한 것 | 본문 글자 연결 1개. 씬의 `MessageText` 는 지금 「메시지」라는 자리 글자이고, 코드에 글자를 넣는 곳이 없다(Research 4절) |
| 안내 문구 | 「네트워크 설정을 확인하고 다시 시도하세요」 — AuthSystemRules 「오류 처리」 규칙 1 원문 |
| 씬 작업 방식 | **보류**(D-3). 재개할 때 WORKFLOW [5-2]에 따라 작업 환경을 확인하고 메뉴 스크립트 / batchmode 중 추천을 제안한 뒤 사용자가 정한다. 2026-12-17 현재 이 작업 환경(클라우드)에는 Unity가 없어 batchmode는 쓸 수 없다 |
| 씬에서 같이 확인할 것 | 「취소」 버튼이 코드의 `_closeButton` 에 연결돼 있는지(Research 4절) |

---

## 5. 진행 순서 · 담당

| 순서 | 일 | 담당(CLAUDE 규칙 3) |
|---|---|---|
| 1 | 8절 U-1~U-3 결정 · 구현 승인 | 사용자 |
| 2 | 3-1~3-5 코드 구현 + 6절 진단 로그 | game-programmer |
| 3 | 씬 작업(본문 글자 연결) — 방식 추천 · 사용자 결정 후 | game-programmer(보류 해제 뒤) |
| 4 | Unity 컴파일 · 실기 테스트(7절) | 사용자 |
| 5 | 문서/메모리 업데이트 확인 → 9절 반영 | 메인 세션 → document-manager |

U-2를 B로 정하면 3번(씬 작업)이 없어진다.

---

## 6. 테스트 항목 ↔ 진단 로그 `[제안]`

카테고리 `Auth`, 접두어 `[LOGIN-OFFLINE]`, 공통 필드 `Diag=login-offline-notice, DiagRev=1`. 모두 `GameLog.Dev`(존속 `개발` 제안 — 테스트 뒤 사용자가 정한다). 상태가 바뀌는 순간에만 남긴다(LogRules §1.14 금지 8).

| 테스트 항목 | 로그 이름 · 이벤트 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| T1 자동 로그인 · 인터넷 없음 → 안내 | `[LOGIN-OFFLINE] BridgeFailed` | 브릿지 실패를 판정한 순간 | `Path=AutoLogin, Cause=Network` |
| | `[LOGIN-OFFLINE] PopupShown` | 팝업을 띄운 순간 | `Mode=Retry` |
| T1-b 닉네임 화면 · 로비로 넘어가지 않음 | (기존) `LoginBootstrapper` 자동 로그인 결과 로그 | 분기 순간 | `AutoLoginResult=NetworkUnavailable`, 그 뒤 닉네임 화면 · 씬 이동 로그 없음 |
| T2 인터넷 복구 후 확인 → 다시 시도 성공 | `[LOGIN-OFFLINE] RetryStart` · `RetryResult` | 확인을 누른 순간 · 결과가 나온 순간 | `Attempt=n` · `Result=Success` |
| T3 복구 전 확인 → 다시 안내 | `[LOGIN-OFFLINE] RetryResult` · `PopupShown` | 같음 | `Result=NetworkUnavailable` 다음 `PopupShown` |
| T4 직접 로그인(Google · 이메일 · 인증 확인 · 게스트) · 인터넷 원인 실패 → 안내 + 화면 유지 | `[LOGIN-OFFLINE] BridgeFailed` · `PopupShown` | 같음 | `Path=Google|Email|EmailVerified|Anonymous, Cause=Network` 다음 `PopupShown Mode=Close` |
| T5 서버 쪽 실패는 지금처럼 진행(회귀) | `[LOGIN-OFFLINE] BridgeFailed` | 같음 | `Cause=Other` 이고 `PopupShown` 없음 |
| T6 인터넷 정상 로그인(회귀) | (기존) `UGS 브릿지 완료` | 브릿지 성공 | `[LOGIN-OFFLINE]` 줄 없음 |

- 로그로 판정하기 어려운 것: **팝업 본문 글자가 화면에 제대로 보이는지**는 화면으로 확인한다(씬 작업 뒤).
- T5는 서버 쪽 실패를 일부러 만들 수단이 없어 실기에서 재현하기 어렵다. 인터넷 원인과 섞이지 않는다는 것은 코드 검토로 대신하고, 이 한계를 테스트 안내에 적는다.
- 운영 로그는 새 키를 만들지 않고, 기존 `UgsBridgeFailed` 에 `Cause=` 필드를 더한다(3-2).

---

## 7. 확인 범위

| 어디서 | 확인할 수 있는 것 |
|---|---|
| 클라우드 작업 환경(2026-12-17 기준 Unity 없음) | 코드 정적 검토 · 문서 검사기. **컴파일 · batchmode · 편집 모드 캡처는 할 수 없다** |
| 사용자 Unity | 컴파일 · 씬 작업(재개 시) · 에디터 실행 |
| 실기기(비행기 모드 또는 와이파이 끄기) | T1~T4 · T6. 인터넷 끊김은 MPPM으로 대신할 수 없다(ROADMAP MPPM 행) |

---

## 8. 사용자 확인 `[사용자 확인]`

**U-1. 오류 처리 규칙 3과의 관계 · 범위**
- ① 인터넷 원인일 때만 진행을 멈추고 안내 · 다시 시도, 그 밖의 원인은 지금 규칙 3대로(안내 없이 진행) — **이 Plan의 기준안**
- ② ①에 더해 규칙 3의 「멀티플레이 제한 안내」를 실제로 띄운다(지금 코드에 없음 — Research 8절, 범위 밖 발견)
- ③ ①에 더해 닉네임 화면 저장 실패 글자를 인터넷 원인일 때 「인터넷 연결을 확인하세요」로 바꾼다(Research R-3)

**U-2. 본문 글자를 어떻게 넣을지**
- A — 기존 `NetworkErrorPopup` 에 본문 필드를 더하고 씬에서 연결(씬 작업 필요 — 보류 중) — **기준안**: 기존 연결 6곳을 그대로 쓴다
- B — `UIManager.ShowAlert(제목, 본문, 확인 시 할 일)` 공통 알림 팝업을 쓴다. 씬 작업이 없지만, Login 씬에 공통 팝업이 연결돼 있는지 먼저 확인해야 하고(Research 4절) 로그인 화면의 기존 Firebase 오류 팝업과 모양이 달라진다

**U-3. 자동 로그인 안내를 띄우는 때**
- 「Tap to Start」 전에 바로 띄울지(기준안), 탭한 뒤에 띄울지

---

## 9. 테스트 뒤 문서 반영 (WORKFLOW [7] 확인 후)

- AuthSystemRules 「오류 처리」 규칙 1(UGS 단계 포함) · 규칙 3(원인별 처리, U-1 결과) · 「자동 로그인」 규칙 2(다시 시도 방식)
- ROADMAP 「네트워크·경기 흐름」 2026-12-07 등록 행 → 완료 처리
- PROJECT_STATUS · WORK_HISTORY
- 진단 로그 존속 결정(6절)

> **반영 결과 (2026-12-17 — 테스트 전, 사용자 지시 「테스트를 제외하고 문서도갱신해서 병합 푸시해줘」):** AuthSystemRules 오류 처리 규칙 1 · 3과 자동 로그인 규칙 2, ROADMAP 해당 행(「완료」가 아니라 **구현 완료 · 미검증**으로 갱신 — 실기 테스트가 남아 닫지 않았다), PROJECT_STATUS 인증·프로필 행, WORK_HISTORY 한 줄을 반영했다. 모두 **미검증(실기기 · 컴파일 필요)** 으로 적었다. 진단 로그 존속 결정은 테스트 뒤에 한다. 운영 로그 키 `AutoLoginUnexpectedException` 신설은 LogRules 1.5 기준(키 목록을 본문에 두지 않음)이라 LogRules · LogHistory를 바꾸지 않았다.

---

## 10. 위험 요소

| # | 위험 | 대응 |
|---|---|---|
| W-1 | UGS SDK의 어떤 예외 · 오류 코드가 「인터넷 원인」인지 이 문서에서 확인하지 못했다(Research 6절) | 구현 첫 단계에서 Unity 프로젝트의 Authentication · Core 패키지 소스로 확정해 보고한다. 문구(`Cannot resolve destination host`) 비교에만 기대지 않는다 |
| W-2 | 직접 로그인에서 Firebase는 로그인된 채 UGS만 실패한 상태로 화면에 머문다. 다시 누르면 Firebase 로그인부터 다시 한다 | 지금도 같은 상태가 생긴다(브릿지 실패 시). 다시 누를 때 브릿지 시작부에서 이전 UGS 세션을 정리하는 기존 줄(`LoginUseCase.cs` 478~481행 — `IsSignedIn` 이면 `SignOut()`)이 그대로 동작하는지 구현 때 확인한다 |
| W-3 | 팝업 배경 오버레이를 다시 시도 경로에서 두 번 점유하거나 반납을 빠뜨릴 수 있다 | 공통 UI 규칙 「점유와 반납은 항상 짝」 — 다시 시도 전에 `Hide()` 를 거친다 |
| W-4 | 씬 작업이 보류된 동안 코드만 들어가면 팝업 본문은 씬 값(「메시지」)으로 보일 수 있다(**추정** — 실행 확인 전) | 코드와 씬 작업을 같은 테스트 회차에 묶는다. 또는 U-2 B |

---

## 11. 구현 결과 (2026-12-17)

담당: CLAUDE 규칙 3의 game-programmer 역할을 이 세션이 그 정의대로 수행했다(클라우드 작업 환경에 해당 에이전트 없음). **Unity 컴파일 · 실행은 하지 못했다**(7절).

| 파일 | 변경 |
|---|---|
| `Scripts/Application/Interfaces/IUgsAuthenticationService.cs` | `bool IsNetworkFailure(Exception)` 추가 |
| `Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` | 위 판정 구현 — 예외(안쪽 예외 포함)가 `RequestFailedException` 이고 `ErrorCode` 가 `CommonErrorCodes.TransportError` · `Timeout` 이면 인터넷 원인 |
| `Scripts/Application/UseCases/LoginUseCase.cs` | `AutoLoginResult.NetworkUnavailable` · `LastUgsBridgeFailedByNetwork` 추가. 브릿지 catch에서 원인 판정(Firebase 토큰 단계 `AuthException(NetworkError)` 포함), 운영 로그 `UgsBridgeFailed` 에 `Cause=Network|Other`. 로그인 5곳 — 자동은 `NetworkUnavailable`, 직접 4곳은 `LastError = AuthException(NetworkError)` + 실패 반환 |
| `Scripts/Bootstrap/LoginBootstrapper.cs` | 자동 로그인 분기를 `DispatchLoginAsync` 로 옮김(내용 동일). `NetworkUnavailable` 이면 Tap to Start 대신 팝업, 닫으면 다시 시도 |
| `Scripts/Presentation/UI/Views/Login/NetworkErrorPopup.cs` | `_messageText` 칸 · 안내 문구 · `Show(onClosed)` — 확인과 X 모두 닫은 뒤 콜백 실행 |
| `Scripts/Presentation/UI/Views/Login/LoginRootView.cs` | `ShowNetworkErrorPopup(onClosed)` 추가, 진단 로그 `PopupShown` |
| `Assets/Editor/Setup/LoginNetworkErrorPopupSetup.cs` | 1회성 메뉴 스크립트(11-1) |

- **3-2의 미정 항목 결정:** 직접 로그인은 `LastError = AuthException(NetworkError)` 방식을 골랐다. 화면 4곳(LoginSelect · EmailLogin · EmailVerify · AnonymousWarning)이 이미 「NetworkError → 팝업 · 현재 화면 유지」 분기를 갖고 있어 **화면 코드 변경이 없다.** `LoginResult` 에는 새 값을 더하지 않았다.
- **W-1:** SDK 소스로 확정하지 못했다. 프로젝트에 패키지 캐시가 없고, 외부 조회는 CLAUDE 규칙 9로 하지 않았다. 판정은 SDK 공개 상수 이름(`CommonErrorCodes.TransportError` · `Timeout`)을 쓰므로 이름이 틀리면 컴파일 오류로 드러나고, 인터넷을 끊었을 때 실제로 그 코드가 오는지는 T1의 `Cause=` 값으로 확인한다. `Cause=Other` 로 나오면 운영 로그 `UgsBridgeFailed` 의 예외 내용으로 판정을 고친다.
- **W-2:** 브릿지 시작부의 기존 UGS 세션 정리 줄은 그대로다. 게스트로 다시 누를 때 Firebase가 같은 익명 계정을 돌려주는지는 실기 로그의 `Uid=` 해시로 확인한다(**추정** — SDK 동작 미확인).
- **팝업 그리는 순서:** Login 씬의 스플래시(200)와 팝업(200)이 같은 값이라, 스플래시 위에 띄우는 자동 로그인 팝업이 가려질 수 있다. 메뉴 스크립트가 팝업을 모달 대역 250으로 올린다([CanvasSortingOrder](../../../GameSystemRules/GameSystemRules_CanvasSortingOrder.md) Login 표 갱신). 스플래시 위에서는 배경 어둡게(UIManager 100)가 스플래시 뒤에 그려지므로 어둡게 보이지 않는다.
- **「취소」 버튼:** 코드 연결이 없어 눌러도 반응이 없던 버튼이라 메뉴 스크립트가 끈다.
- **다시 시도 중 화면(2026-12-17 문구 정리):** 다시 시도 동안에는 앱 첫 실행과 똑같이 스플래시 글자 「로딩 중...」만 보이고, 도는 로딩 인디케이터는 켜지 않는다(Tap to Start 뒤 씬 전환 때만 켜진다). 3-3의 「로딩 표시」 문구를 이 동작에 맞췄다 — 사용자 지시 「Plan 문구 맞춰줘」(2026-12-17). 코드 변경 없음.

### 11-1. 메뉴 스크립트

- 메뉴: `Hexiege/Setup/Login/Wire Network Error Popup` (배치모드: `-executeMethod Hexiege.EditorTools.LoginNetworkErrorPopupSetup.Run`)
- 바꾸는 것(Login.unity만 저장): `NetworkErrorPopup._messageText` ← `Panel/MessageText` · `Panel/ButtonContainer/CancelButton` 비활성 · 팝업 Canvas SortingOrder 200 → 250
- 쓰기 전에 대상이 모두 있는지 검사하고, 하나라도 없으면 아무것도 바꾸지 않는다. 여러 번 실행해도 결과가 같다.
- 실행 · 확인 뒤 WORKFLOW [5-2] · [4] 절차로 정리한다(삭제는 사용자 승인 후).


---

## 12. 추가 — 자동 로그인 중 예상 못 한 오류 안내 (2026-12-17)

### 12-1. 무엇을 왜

앱을 켜서 자동 로그인을 하는 동안, 또는 네트워크 오류 팝업의 확인을 눌러 **다시 시도하는 동안** 예상하지 못한 오류가 **만약** 올라오면, 지금 코드로는 화면이 스플래시 「로딩 중...」에서 **그대로 멈춘다.** 팝업도 Tap to Start도 나오지 않아 앱을 껐다 켜야 한다.

- 원인: 자동 로그인 분기(`LoginBootstrapper.DispatchLoginAsync`)를 부르는 두 곳 — 첫 실행(`InitializeAndDispatchAsync`)과 다시 시도(`OnAutoLoginRetryRequested`) — 에 오류를 잡는 처리가 없다.
- ⚠️ **지금 그런 오류를 내는 지점은 코드에서 찾지 못했다(2026-12-17 코드 확인).** 분기 안에서 부르는 것들은 스스로 오류를 잡는다 — `TryAutoLoginAsync` 는 `catch (Exception)` 로 `Failed` 를 돌려주고, `IsFirstLogin` 이 쓰는 `LoadProfileAsync(false)` 는 실패 시 빈 프로필을 돌려준다. 따라서 이 12절은 **앞으로 코드가 바뀌어 오류가 새어 나와도 멈추지 않게 하는 안전장치**다. (처음 보고 때 「`IsFirstLogin` 에서 난 오류」를 예로 들었으나 코드 확인 결과 틀린 예라 지웠다.)
- 이렇게 바뀐다: 두 곳 모두 오류를 잡아 **네트워크 오류 팝업과 같은 팝업**에 「로그인 중 문제가 생겼어요. 잠시 후 다시 시도하세요.」를 띄운다. 확인 · X를 누르면 자동 로그인을 다시 시도한다. 오류 원문(영어 개발용 문장)은 화면에 보이지 않고 로그에만 남는다. 인터넷 원인 실패는 지금 문구(「네트워크 설정을 확인하고 다시 시도하세요.」) 그대로다.

### 12-2. 결정 `[사용자 결정]`

| # | 내용 | 원문 · 날짜 |
|---|---|---|
| D-8 | 다시 시도 중 오류 처리를 이번 작업에 넣는다. 오류가 나면 안내한다 | 「그럼 이번 작업에 추가하자 무슨 오류든 실패하면 해당 오류 안내하는방향으로」(2026-12-17) |
| D-9 | 첫 실행 · 다시 시도 두 곳 모두, 공통 문구로 | 「두군데 다 해」(2026-12-17 — 제안 1번 「두 군데 다, 공통 문구」에 대한 답) |
| D-10 | 팝업은 **진행이 안 되는 경우에만** 띄운다 | 「진행이 안되는 경우에만 해야지」(2026-12-17) |

> D-10 기준으로 판단이 갈리는 두 경우(실계정의 인터넷 아닌 UGS 실패 · 프로필 읽기만 실패 — 둘 다 기존 유저가 닉네임 화면으로 감)는 **사용자 확인 대기**이고 이 12절 구현에 넣지 않는다.

### 12-3. 파일별 변경

| 파일 | 변경 |
|---|---|
| `Scripts/Application/Interfaces/ILogSink.cs` | 운영 로그 키 `AutoLoginUnexpectedException` 신설(LogRules §1.5 — 기존 키 `UgsBridgeUnhandledException` 은 「브릿지에서 새어 나온 예외」 뜻이라 섞지 않는다) |
| `Scripts/Presentation/UI/Views/Login/NetworkErrorPopup.cs` | `Show(message, onClosed)` 추가 — 본문을 지정해 띄운다. 기존 `Show(onClosed)` 는 네트워크 문구 그대로 |
| `Scripts/Presentation/UI/Views/Login/LoginRootView.cs` | `ShowLoginErrorPopup(onClosed)` 추가 — 공통 문구로 같은 팝업을 띄운다. 진단 로그 `PopupShown Mode=RetryOther`(13절에서 이름 변경 — 종전 `RetryUnexpected`) |
| `Scripts/Bootstrap/LoginBootstrapper.cs` | 첫 실행 · 다시 시도의 `DispatchLoginAsync` 호출을 오류 처리로 감싼다. 오류 → 운영 로그(예외 포함) → 로딩 끄기 → 팝업 → 닫으면 다시 시도. 팝업이 연결 안 돼 있으면 종전 실패 경로(Tap to Start → 로그인 선택)로 간다 |

- 다시 시도에 넘기는 Firebase 초기화 결과(`fbReady`)는 첫 실행 값을 기억해 쓴다(종전 다시 시도는 인터넷 원인 팝업에서만 와서 `true` 고정이었다).
- 오류를 잡는 범위는 **자동 로그인 분기**까지다. 그 앞의 Firebase 초기화 실패는 이미 `false` 로 처리돼 로그인 선택 화면으로 가므로(진행 가능) 바꾸지 않는다.

### 12-4. 테스트 항목 ↔ 진단 로그

| 테스트 항목 | 로그 | 정상 판정 값 |
|---|---|---|
| T7 자동 로그인 · 다시 시도 중 예상 못 한 오류 → 공통 문구 팝업, 확인 시 다시 시도 | 운영 `AutoLoginUnexpectedException`(예외 포함) · `[LOGIN-OFFLINE] UnexpectedError` · `PopupShown` | `Stage=First|Retry` 다음 `PopupShown Mode=RetryOther` |

- 실기에서 예상 못 한 오류를 일부러 만들 수단이 없다. 코드 검토로 대신하고, 이 한계를 테스트 안내에 적는다(6절 T5와 같은 처리).


---

## 13. 추가 — 로그인 「그 외」 실패 때 엉뚱한 화면으로 가지 않게 하기 (2026-12-17)

### 13-1. 무엇을 왜

로그인이 성공으로 처리됐는데도 **기존 유저가 닉네임 설정 화면으로 가는** 경우가 코드에 있었다. 실패를 세 가지(인터넷 문제 · 계정 정보 틀림 · 그 외)로 나누고, 「그 외」에 해당하는 아래 세 경우는 화면을 넘기지 않고 안내 팝업을 띄운다.

| # | 경우 (Google · 이메일 계정) | 종전 | 이제 |
|---|---|---|---|
| 1 | 인터넷이 아닌 원인으로 서버(UGS) 연결 실패 | 로그인 성공 처리 → 프로필 읽기 → 못 읽으면 닉네임 화면 | 서버 연결 실패를 먼저 확인해 안내 팝업 |
| 2 | 서버 연결은 됐는데 프로필 읽기만 실패 | 빈 프로필 → 닉네임 화면. 저장 · 건너뛰기를 누르면 기존 닉네임 확인 없이 새 닉네임 · 새 코드 저장 요청 | 게스트가 이미 쓰는 엄격 조회로 「읽기 실패」를 가려 안내 팝업 |
| 5 | (게스트) 인터넷이 아닌 원인으로 게스트 시작 실패 | 경고 팝업이 닫히고 아무 안내 없음 | 안내 팝업 |

- 팝업: 12절과 같은 팝업 · 같은 문구 「로그인 중 문제가 생겼어요. 잠시 후 다시 시도하세요.」
- 닫은 뒤: **자동 로그인**은 다시 시도(12절 · 3-3과 같은 흐름), **버튼 로그인**(Google · 이메일 · 인증 확인 · 게스트)은 그 화면에 머문다 — 버튼을 다시 누르면 다시 시도. 로그아웃하지 않으므로 다음 앱 실행 때 자동 로그인이 그대로 된다.
- 바꾸지 않는 것: 인터넷 문제(네트워크 팝업) · 계정 정보 틀림(그 화면에 글자 안내) · 3번(로비에서 프로필 읽기 실패 시 「게스트」 · 전적 0 표시 — 로비 화면 일) · 4번(게스트의 서버 연결 · 닉네임 준비 실패 시 로비 진입 — 의도된 동작) · 버튼 로그인의 Firebase 쪽 기타 오류(「일시적인 오류가 발생했습니다…」 등 — 지금도 그 화면 글자로 안내).
- 서버 문제가 계속되면 자동 로그인은 확인을 누를 때마다 같은 팝업이 다시 뜬다(네트워크 팝업과 같은 동작, 자동 반복 없음).

### 13-2. 결정 `[사용자 결정]`

| # | 내용 | 원문 · 날짜 |
|---|---|---|
| D-11 | 실패를 인터넷 문제 · 계정 정보 틀림 · 그 외, 세 가지로 나눈다 | 「인터넷문제 계정정보틀림 그외 3가지로 나누면 될거같고」(2026-12-17) |
| D-12 | 「그 외」(1 · 2 · 5번)는 팝업 뒤 지금 화면에서 다시 시도(추천안 1번). 3 · 4번은 제외. 규칙 문서는 Google · 이메일 계정 부분만 바꾸고 게스트는 그대로 | 「그래그럼 추천대로하자」(2026-12-17 — 추천안 「팝업 후 지금 화면에서 다시 시도」에 대한 답) |

### 13-3. 파일별 변경

| 파일 | 변경 |
|---|---|
| `Scripts/Application/UseCases/PlayerProfileUseCase.cs` | `NicknameCheckResult`(HasNickname · NeedsNickname · ReadFailed) · `CheckNicknameAsync()` 추가 — 엄격 조회 `LoadProfileAsync(true)` 를 쓰고 예외는 `ReadFailed` 로 바꾼다. 원인 기록은 `PlayerProfileService` 의 운영 로그 `CloudSaveOperationFailed` 가 이미 맡는다. `IsFirstLogin()` 은 지우지 않았다(호출부는 이제 없음) |
| `Scripts/Bootstrap/LoginBootstrapper.cs` | `AfterLoginStep`(Lobby · NicknameSetup · Failed) · `DecideNextAfterLoginAsync(path)` 추가 — 게스트는 항상 Lobby(종전 그대로), Google · 이메일 계정은 ① `LastUgsBridgeSucceeded` ② `CheckNicknameAsync` 를 확인. 자동 로그인 성공 분기가 이것을 쓰고, Failed 면 `ShowAutoLoginOtherError()`(12절의 `ShowAutoLoginUnexpectedError` 를 이름만 바꿈) |
| `Scripts/Presentation/UI/Views/Login/LoginSelectView.cs` · `EmailLoginView.cs` · `EmailVerifyView.cs` | 로그인 성공 뒤 `IsFirstLogin()` 대신 `DecideNextAfterLoginAsync` 사용. Failed 면 `ShowLoginErrorPopup()`(닫기만) |
| `Scripts/Presentation/UI/Views/Login/AnonymousWarningPopup.cs` | 인터넷이 아닌 실패면 `ShowLoginErrorPopup()` |
| `Scripts/Presentation/UI/Views/Login/LoginRootView.cs` | `ShowLoginErrorPopup(onClosed = null)` — 다시 시도 없이도 부를 수 있게. 진단 `Mode=RetryOther`(다시 시도) · `CloseOther`(닫기만) |
| `Docs/AuthSystemRules.md` | 자동 로그인 규칙 2 표 · 오류 처리 규칙 3 · 인증 대기 절의 닉네임 확인 문장을 Google · 이메일 계정 기준으로 고침. 게스트 문장은 그대로 |

- `AuthSystemRules.md` 오류 처리 규칙 3의 **이전 원문**(2026-12-17 변경 전, 보존):
  > **규칙 3. UGS 연결 오류** — Firebase 로그인 성공 후 UGS PlayerId 발급(OIDC Bridge 또는 익명 로그인)에 실패한 경우 멀티플레이 기능이 동작하지 않을 수 있음을 안내한다. 로그인 자체는 성공으로 처리하고 Lobby 씬으로 이동한다. (`LoginUseCase.BridgeToUGSAsync()` 는 UGS 브릿지 예외를 잡아 경고 로그만 남기고, 로그인 결과를 실패로 바꾸지 않는다.)
  - 참고: 변경 전 코드도 Google·이메일 계정은 프로필을 못 읽으면 Lobby가 아니라 닉네임 화면으로 가서 이 원문과 달랐다(13-1 표 1번).
- 운영 로그 키는 새로 만들지 않는다. 실패 원인은 하위 계층이 이미 운영으로 남긴다(`UgsBridgeFailed` Cause=Other · `CloudSaveOperationFailed` Operation=LoadProfile). 이 분기는 결과만 진단 로그로 남긴다(LogRules 1.3 원칙 1).
- 남은 일(범위 밖, 사용자 확인 전 손대지 않음): 세 화면의 `_profileUseCase` 칸은 이제 읽는 곳이 없다(컴파일 경고 CS0414 가 날 수 있음). `IsFirstLogin()` 도 호출부가 없다.
  - **2026-12-17 처리:** 세 화면(LoginSelectView · EmailLoginView · EmailVerifyView)의 `_profileUseCase` 칸과 `Initialize(...)` 의 `profileUseCase` 인자, `LoginBootstrapper.InjectDependencies()` 에서 넘기던 값을 **지웠다.** 사용자 지시 「지워줘」 · 「바로 삭제」 — WORKFLOW [4] 「기존 로직 제거 규칙」(검증 전에는 주석 처리, 테스트 통과 뒤 삭제)과 다르게 사용자 결정으로 바로 삭제했다. 근거: 세 칸은 9a413cf 이후 값을 받기만 하고 읽는 곳이 없었다(실행 동작 차이 없음). 다른 호출부는 저장소 검색으로 없음을 확인했다. **Unity 컴파일 미실행.** `IsFirstLogin()` 은 사용자 별도 결정 전까지 그대로 둔다.

### 13-4. 테스트 항목 ↔ 진단 로그

| 테스트 항목 | 로그 | 정상 판정 값 |
|---|---|---|
| T8 Google · 이메일 계정, 서버 연결이 인터넷이 아닌 원인으로 실패 → 닉네임 화면 대신 팝업 | 운영 `UgsBridgeFailed`(Cause=Other) · `[LOGIN-OFFLINE] AfterLoginCheck` · `PopupShown` | `Result=Failed, Reason=BridgeFailed` 다음 자동 로그인은 `Mode=RetryOther`, 버튼 로그인은 `Mode=CloseOther` |
| T9 Google · 이메일 계정, 프로필 읽기만 실패 → 닉네임 화면 대신 팝업 | 운영 `CloudSaveOperationFailed`(Operation=LoadProfile) · `AfterLoginCheck` · `PopupShown` | `Reason=ProfileReadFailed` 다음 위와 같은 `Mode` |
| T10 기존 Google · 이메일 계정 정상 로그인 → 로비 · 새 계정 → 닉네임 화면(종전과 같음) | `AfterLoginCheck` 없음 | 화면이 종전과 같다 |
| T11 게스트 시작이 인터넷이 아닌 원인으로 실패 → 팝업 | `PopupShown` | `Mode=CloseOther` |

- T8 · T9 · T11은 실기에서 일부러 만들 수단이 없다(인터넷을 끊으면 인터넷 원인으로 판정돼 네트워크 팝업이 뜬다). 코드 검토로 대신한다. T10은 실기에서 확인한다(회귀 확인).
