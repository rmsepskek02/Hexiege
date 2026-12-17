# Research — 로그인 중 인터넷이 없을 때 안내 추가

## 이 문서는 무엇인가

로그인하는 도중에 인터넷이 끊겨 있으면, 지금 게임은 그 사실을 알려 주지 않는다. 화면이 닉네임 설정 화면으로 넘어간 뒤 저장이 계속 실패해서 **멈춘 것처럼 보인다.** 와이파이를 다시 켜면 그제야 진행된다(ROADMAP 「네트워크·경기 흐름」 표, 2026-12-07 등록 행).

이 문서는 그 원인을 코드에서 찾아 적고, 고칠 때 건드려야 하는 곳과 다시 쓸 수 있는 화면(팝업)을 정리한다. 고치는 방법은 [Plan.md](Plan.md)에 있다.

- 사용자 지시: 「로그인 과정중 인터넷 연결이없는경우 안내부족한건 넣어야해」(2026-12-08, ROADMAP 원문) · 「문서 먼저 읽고 보고해줘」 · 「그럼 우선 유니티 씬작업은 놔두고 문서작성진행해」(2026-12-17)
- 기준 코드: `main` `2235c57`(2026-12-16). 경로 머리 `Scripts/` = `Assets/_Project/Scripts/`.
- 이 문서는 코드를 읽어서 쓴 것이다. Unity 컴파일·실행·실기 재현은 하지 않았다(작업 환경에 Unity 없음).

**표기:** **추정** = 코드나 문서로 확인하지 못한 추론.

---

## 1. 결론 먼저

| # | 찾은 것 | 근거 |
|---|---|---|
| R-1 | Firebase 로그인은 됐는데 **UGS 로그인(브릿지)이 인터넷 때문에 실패하면, 오류를 로그로만 남기고 로그인은 성공으로 처리한다.** 사용자에게는 아무것도 안 보인다 | `Scripts/Application/UseCases/LoginUseCase.cs` 510~516행 `BridgeToUGSAsync` 의 catch — `false` 만 돌려준다. 호출부(139~144 · 170~175 · 200~205 · 240~245 · 312~317행)는 경고 로그만 남기고 `Success` 를 돌려준다 |
| R-2 | 그 상태에서 **실계정(Google·이메일)은 「처음 로그인한 사람」으로 잘못 판정돼 닉네임 화면으로 간다.** 이미 닉네임이 있는 사람도 마찬가지다 | `PlayerProfileUseCase.IsFirstLogin()`(97~101행)은 `LoadProfileAsync()` = `LoadProfileAsync(false)` 를 쓴다. 실패하면 `PlayerProfileService.cs` 103~115행이 **빈 프로필을 돌려주고**, 빈 프로필은 `HasNickname = false` → 「처음」 |
| R-3 | 닉네임 화면에서 저장해도 UGS가 연결 안 돼 있어 실패하고, 화면에는 **「닉네임 저장 중 오류가 발생했습니다. 다시 시도하세요.」** 글자만 나온다. 인터넷 문제라는 말이 없다 | `Scripts/Presentation/UI/Views/Login/NicknameSetupView.cs` 211행(직접 입력) · 254행(건너뛰기) |
| R-4 | 게스트(익명) 계정은 닉네임 화면을 건너뛰고 **UGS 없이 로비로 들어간다**(닉네임 준비만 생략) | `LoginBootstrapper.cs` 228행 `isFirst = !IsAnonymous && …` · `GoToNextScene` 의 닉네임 준비는 `LastUgsBridgeSucceeded` 일 때만(423행 부근) |
| R-5 | Firebase 단계에서 나는 인터넷 오류는 **이미 안내한다** — `AuthErrorReason.NetworkError` 이면 기존 「네트워크 오류 팝업」을 띄운다 | `LoginSelectView.cs` 176행 · `EmailLoginView.cs` 211행 · `SignUpView.cs` 225행 · `EmailVerifyView.cs` 300행 · `AnonymousWarningPopup.cs` 169행 · `PasswordResetView.cs` 116행 → `LoginRootView.ShowNetworkErrorPopup()`(341행) |

즉 빈 곳은 **Firebase는 통과했는데 UGS에서 막히는 경우**다. 앱을 다시 켰을 때의 자동 로그인이 대표적이다 — Firebase는 기기에 남은 세션으로 로그인 상태가 되지만, UGS는 서버에 접속해야 해서 인터넷이 없으면 실패한다. ROADMAP의 실기기 로그 원인(「UGS 익명 로그인 단계의 DNS 실패(`Cannot resolve destination host`)」)과 같은 단계다.

> 그 실기기 로그가 자동 로그인이었는지, 어떤 계정 종류였는지는 문서에 없다. 이 문서는 코드 경로로 원인을 설명할 뿐, 그때의 재현 경로를 확정하지 않는다.

---

## 2. 로그인 흐름에서 UGS 실패가 지나가는 자리

| 경로 | Firebase 단계 | UGS 실패 시 지금 동작 | 위치 |
|---|---|---|---|
| 자동 로그인(앱 시작) | 기기 세션 — 인터넷 없이도 통과 | `AutoLoginResult.Success` → 실계정은 닉네임 화면(R-2), 게스트는 로비(R-4) | `LoginUseCase.TryAutoLoginAsync` 116~153행, `LoginBootstrapper.InitializeAndDispatchAsync` 225~262행 |
| 게스트 「계속 익명으로 진행」 | 서버 필요 — 인터넷 없으면 Firebase 오류 팝업(R-5) | (Firebase가 통과했을 때만) 로비 | `AnonymousWarningPopup.cs` 156~159행 |
| Google 로그인 | 서버 필요 | 닉네임 화면 또는 로비 | `LoginSelectView.cs` 112~123행 |
| 이메일 로그인 | 서버 필요 | 닉네임 화면 또는 로비 | `EmailLoginView.cs` 147~160행 |
| 이메일 인증 완료 확인 | 서버 필요 | `CheckEmailVerifiedAsync` → 닉네임 화면 또는 로비 | `EmailVerifyView.cs` 151~162행, `LoginUseCase.cs` 302~330행 |

직접 누르는 로그인은 Firebase가 먼저 서버에 접속하므로, 인터넷이 아예 없으면 대개 Firebase에서 먼저 막혀 기존 팝업이 뜬다. Firebase 직후에 끊기거나 DNS만 실패하는 경우에 UGS 단계로 넘어온다(**추정** — 기기에서 재현한 기록 없음).

---

## 3. 문서 규칙과 코드의 차이

| 규칙 | 원문 요지 | 지금 코드 |
|---|---|---|
| [AuthSystemRules](../../../AuthSystemRules.md) 「자동 로그인」 규칙 2 | 네트워크 오류 → 「네트워크 오류 팝업 표시 후 재시도 유도」 | 자동 로그인에는 팝업이 없다. UGS 실패는 Success로 처리된다(R-1) |
| 같은 문서 「오류 처리」 규칙 1 | Firebase 인증 중 네트워크 오류 → 「네트워크 설정을 확인하고 다시 시도하세요」 팝업, 확인 후 현재 화면 유지 | Firebase 오류에는 팝업이 뜬다(R-5). 단, 팝업 본문 글자는 4절 참고 |
| 같은 문서 「오류 처리」 규칙 3 | UGS 연결 실패 → 「멀티플레이 기능이 동작하지 않을 수 있음을 안내」하고 로그인은 성공 처리, Lobby 이동 | **안내 화면이 없다** — 로그만 남긴다(`LoginUseCase.cs` 140~144행 등). 또 이 규칙대로 「성공 처리 후 진행」하면 실계정은 R-2 때문에 닉네임 화면에서 막힌다 |

「오류 처리」 규칙 3은 UGS가 **서버 쪽 사정으로** 실패하는 경우를 생각한 규칙으로 보인다(**추정**). 인터넷이 없을 때는 로비에 들어가도 멀티플레이 · 프로필 저장이 모두 안 되므로, 이번 작업은 이 규칙을 「인터넷 원인」과 「그 밖의 원인」으로 나누는 결정이 필요하다 → Plan U-1.

---

## 4. 다시 쓸 수 있는 화면 — 기존 「네트워크 오류 팝업」

| 항목 | 내용 | 근거 |
|---|---|---|
| 있는 곳 | `Login.unity` 의 `NetworkErrorPopup` 오브젝트(씬 안, 프리팹 아님) | `Login.unity` 135행 `m_Name: NetworkErrorPopup`. 저장소 `.prefab` 검색 0건 |
| 코드 | `Scripts/Presentation/UI/Views/Login/NetworkErrorPopup.cs` — `Show()` · `Hide()`, 확인 버튼 · 닫기(X) 버튼은 둘 다 닫기만 한다. 배경은 `UIManager.ShowBlockingOverlay()`(콜백 없음 = 모달) | 같은 파일 39~95행 |
| 연결 | `LoginBootstrapper` 가 `Initialize(_rootView)` (385~386행), 띄우기는 `LoginRootView.ShowNetworkErrorPopup()` 하나로 모인다 | 위 R-5 |
| 본문 글자 | 씬의 `MessageText` 에 **「메시지」라는 자리 글자만** 있다. 팝업 코드에 본문을 쓰는 필드 · 코드가 없다 | `Login.unity` 를 읽어 `NetworkErrorPopup` 아래 글자를 모두 확인 — `MessageText` = 「메시지」, 버튼 글자 「확인」 · 「취소」. `Scripts/` 에서 `MessageText` · `_messageText` 검색 0건(로그인 폴더) |
| 버튼 글자와 코드 | 씬에는 「확인」 · 「취소」 두 버튼 글자가 있고, 코드 필드는 `_confirmButton` · `_closeButton`(X) 이다. 「취소」 버튼이 `_closeButton` 에 연결돼 있는지는 Inspector 배선을 봐야 안다 | 확인 못 함 — 씬 작업(보류)에서 확인 |
| 공통 UI 규칙 | 확인 버튼 하나로 응답하는 알림은 모달, 배경 탭으로 닫히지 않는다 | [GameSystemRules_UI](../../../GameSystemRules/GameSystemRules_UI.md) 「공통 UI 규칙」 규칙 8 · 9 |

> ⚠️ 「본문이 화면에 「메시지」로 나온다」고 단정하지 않는다. 다른 경로가 글자를 덮어쓰는지는 실행해 보지 않았다(`.claude/mistakes.md` 2026-09-29 — 값이 있다 ≠ 화면에 나온다). 확인된 것은 **씬 값이 「메시지」이고, 로그인 폴더 코드에 글자를 바꾸는 곳이 없다**는 것까지다.

공통 알림 팝업 `UIManager.ShowAlert(title, message, onClick)` 도 있다(`Scripts/Presentation/UI/UIManager.cs` 280행 — 제목 + 본문 + 버튼 1개 모달, 경기 흐름 UI 규칙 D-5 · 공통 UI 규칙 8 · 9 — 코드 주석 기준). 본문을 코드에서 넣을 수 있어 씬 작업 없이 쓸 수 있는 대안이다. Login 씬에 `UIManager` 의 `_confirmPopup` 이 배선돼 있는지는 확인하지 않았다 → Plan U-2.

---

## 5. 쓸 수 없는 것 — 인게임 인터넷 확인 도구

`Scripts/Infrastructure/Cloud/InternetReachabilityProbe.cs` 는 인게임 이탈 판정용이다. UGS가 초기화되고 **로그인까지 된 상태여야** 확인하고, 아니면 `Skipped` 를 돌려준다(같은 파일 앞부분). 그래서 로그인 전 · UGS 로그인 실패 직후에는 쓸 수 없다. 로그인 버튼을 누르기 전에 따로 인터넷을 확인하려면 새 확인 수단이 필요하다 → Plan에서 이 방식은 쓰지 않는다(Plan 2절).

---

## 6. UGS 실패가 「인터넷 원인」인지 가르는 방법

`UgsAuthenticationService` 는 UGS SDK를 그대로 호출하고 예외를 감싸지 않는다(`Scripts/Infrastructure/Auth/UgsAuthenticationService.cs`). 인터넷 원인을 가르려면 SDK 예외의 종류 · 오류 코드를 봐야 한다.

- 어떤 예외 형식 · 오류 코드가 「연결 실패 · DNS 실패 · 시간 초과」를 뜻하는지는 **이 문서에서 확인하지 못했다.** 저장소에 패키지 캐시(`Library/PackageCache`)가 없어 SDK 소스를 읽을 수 없었다. 구현 때 Unity 프로젝트의 Authentication · Core 패키지 소스로 확인한다(Plan 위험 요소 W-1).
- 실기기 로그 문구 `Cannot resolve destination host` 는 단서지만, 문구 비교로 판정하면 SDK 버전이 바뀔 때 조용히 깨진다. 형식 · 코드로 가르는 것을 우선한다.

---

## 7. 영향 범위

| 레이어 | 파일 | 이번 작업과의 관계 |
|---|---|---|
| Infrastructure | `UgsAuthenticationService.cs` | 인터넷 원인 판정(예외 분류) |
| Application | `IUgsAuthenticationService.cs` · `LoginUseCase.cs` · `AuthException.cs`(`AuthErrorReason`) | 실패 원인을 호출부에 알림 · 결과 값 확장 |
| Bootstrap | `LoginBootstrapper.cs` | 자동 로그인 분기 · 다시 시도 |
| Presentation | `LoginSelectView.cs` · `EmailLoginView.cs` · `EmailVerifyView.cs` · `AnonymousWarningPopup.cs` · `NetworkErrorPopup.cs` · `LoginRootView.cs` · `NicknameSetupView.cs` | 안내 표시 |
| 씬 | `Login.unity` `NetworkErrorPopup` | 본문 글자 연결(**보류** — 사용자 지시 2026-12-17) |

멀티플레이 코드(Lobby · Relay)는 UGS PlayerId만 쓰므로 바꾸지 않는다(AuthSystemRules 「Firebase ↔ UGS 연결 구조」). 인게임 코드와 무관하다.

---

## 8. 작업 중 발견한 부가 사항 (이번 범위 밖 — 제안만)

- 오류 처리 규칙 3의 「멀티플레이 제한 안내」가 서버 사정 실패에도 화면에 없다. 이번에 인터넷 원인만 고치면 서버 사정 실패는 여전히 안내 없이 로비로 간다(CLAUDE 규칙 6 — 범위 밖이면 제안만). Plan U-1에서 함께 정할지 묻는다.
