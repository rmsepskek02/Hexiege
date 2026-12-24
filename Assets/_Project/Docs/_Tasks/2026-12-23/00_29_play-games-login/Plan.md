# Plan — 로그인을 「Play 게임즈 하나」로 바꾸기

## 제거(비활성화)되는 기존 로직

**현재 상태: 삭제됨(2026-12-23 KST, 사용자 승인).** 처음에는 모두 주석으로만 꺼 두었고([WORKFLOW](../../../WORKFLOW.md) [4] 「기존 로직 제거 규칙」), 폰 테스트 뒤 옛 화면과 Firebase 코드를 지웠다. 지운 것과 남긴 것은 [8절](#8-삭제-단계-2026-12-23-kst)에 있다. 아래 표는 처음에 끈 것과 그 근거다.

| # | 꺼지는 것 | 있는 곳 | 꺼도 되는 근거 |
|---|---|---|---|
| R-1 | 로그인 씬의 Firebase 초기화, 옛 로그인·연동 UseCase 생성 | `LoginBootstrapper` | 로그인 수단이 Play 게임즈 하나가 된다(결정 1·8). 업데이트 확인은 앞 단계라 영향이 없다 |
| R-2 | Firebase 세션이 있을 때만 시작하는 자동 로그인과 이메일 미인증 분기 | `LoginBootstrapper` | Firebase를 부르지 않으면 이 조건은 참이 될 수 없다(Research 1절) |
| R-3 | 자동 로그인 실패 팝업, 「Tap to Start → 로그인 선택」 실패 경로 | `LoginBootstrapper` | LoginSelectPanel 안내가 대신한다(결정 12) |
| R-4 | 로비로 갈 때 게스트 닉네임을 붙이는 분기 | `LoginBootstrapper.GoToNextScene` | 게스트가 없어진다(결정 1) |
| R-5 | Google(Firebase 경유)·이메일·익명 버튼의 옛 동작 | `LoginSelectView` | 앞의 두 버튼은 새 용도로 쓰고 익명 버튼은 숨긴다(결정 12) |
| R-6 | 안 쓰는 화면 5개로 가는 길 | `LoginRootView` | 화면은 숨긴 채 남긴다. 들어가는 길만 끊는다(결정 14) |
| R-7 | 폰에서 세션이 없을 때의 UGS 익명 로그인 | `UnityServicesInitializer` | 폰에는 익명 계정이 없어야 한다(0-2). 에디터에서는 `#if UNITY_EDITOR`로 남긴다(결정 9) |
| R-8 | 닉네임을 건너뛸 때의 "구글" 앞글자 | `NicknameSetupView` | "사용자"로 통일한다(결정 7) |
| R-9 | 프로필·인게임 프로필의 Firebase 로그인 확인, 로그아웃·연동 버튼 | `ProfileView`, `InGameProfileSummaryView` | UGS 로그인으로 확인한다(결정 8). 버튼은 숨긴다(결정 4) |
| R-10 | 계정 삭제의 Firebase 단계와 게스트 전용 순서 | `AccountDeletionUseCase` | 지울 대상이 Cloud Save와 UGS 계정 두 가지가 된다(결정 3·8) |

**처음 단계에서 남긴 것:** Firebase 코드·SDK·설정 파일, `FirebaseAuthService.Google.cs` 원본, Play 게임즈 플러그인 2.1.0(결정 8·15). 이 가운데 Firebase 코드와 설정 파일은 8절에서 지웠다. 플러그인은 계속 쓴다. **이후 바뀜(2026-12-23):** 플러그인은 사용자 결정으로 2.2.1로 올렸다(커밋 `44567d2`).

---

## 이 문서는 무엇인가

로그인을 Play 게임즈 하나로 바꾸는 작업의 구현 계획이다. 조사 결과는 [Research.md](Research.md)에 있다. 화면 순서대로 이렇게 바뀐다.

1. **앱을 켜면** 버튼을 누르지 않아도 로그인되고, 지금처럼 "Tap to Start"를 누르면 로비로 간다. 처음이면 닉네임을 정한다.
2. **인터넷이 없으면** 한 번 로그인했던 폰은 AI 대전과 설정만 되는 로비로 들어간다. 연결되면 나머지 메뉴가 저절로 열린다. 새로 설치한 폰은 "처음에는 인터넷이 필요하다"는 안내를 본다.
3. **로그인에 실패하면** 이유와 "로그인 다시 시도" 버튼이 나온다. 한 번 로그인했던 폰에는 "AI 대전 하기" 버튼도 나온다.
4. **계정을 삭제하면** "계정을 삭제했어요"와 "새로 시작하기"가 나온다. 이 버튼을 누르기 전에는 앱을 껐다 켜도 새 계정이 만들어지지 않는다.

가장 조심할 것은 **계정이 섞이지 않게 하는 것**이다. 폰에서는 익명 계정을 만들지 않고, 로그인할 때마다 옛 로그인 흔적을 먼저 지운다. 계정을 삭제하기 직전에는 지금 계정이 로그인한 그 계정인지 다시 확인한다.

**현재 상태 (2026-12-24 KST):** 코드 구현 완료. A-6까지 넣은 코드 `f5cfbdb`는 Unity 컴파일 오류가 없었고 폰 한 대로 시험했다. 결과와 남은 시험은 [Testcase.md](Testcase.md)에 있다. 그 뒤 옛 화면과 Firebase 코드를 지웠으며(8절), 플러그인을 2.2.1로 올렸다(커밋 `44567d2`). **이 코드로 Unity 컴파일(오류 0건)·Login 씬 열기·개발 빌드를 확인했고 폰과 에디터로 시험했다**(PASS 14개, 일부 PASS 2개, FAIL 0개, 8-4). *(종전 「지운 뒤의 Unity 컴파일·씬 열기·빌드·실기는 모두 미확인이다.」)* 시험에서 찾은 버그를 고친 내용은 9절에 있고, **이 버그 수정도 코드 `6139c000`으로 컴파일·빌드·시험했다**(확인 열 항목 모두 PASS. SINGLE-24는 2026-12-24에 시험했다). *(종전 「PASS 9개, 미실시 1개 SINGLE-24」)* *(종전 「이 버그 수정만 아직 Unity 컴파일·실기 미확인이다.」)* 처음 구현한 작업 환경에는 Unity가 없어 컴파일·빌드·테스트는 goro PC에서 한다. 이 문서는 Plan 작성 뒤 확정한 보완(1-3)과 실제 구현에 맞게 고쳤다. 테스트 절차는 [Testcase.md](Testcase.md)에 있다.

**표기:** `Scripts/`는 `Assets/_Project/Scripts/`다. 「결정 N」은 Research 0-1의 번호, 「0-2」는 Research의 계정 섞임 방지 규칙이다.

---

## 1. 근거

### 1-1. 이번에 더해진 사용자 답변 (2026-12-23 KST)

| # | 답변 |
|---|---|
| A-1 | 제한된 로비에서 **상점 탭도 잠근다.** 안내는 다른 잠긴 메뉴와 같다 |
| A-2 | 로비에서 로그인됐는데 닉네임이 없으면 **닉네임 화면으로 보낸다** |
| A-3 | 웹 클라이언트 ID를 새 값으로 바꾼다(설계 메모 기록: 헥시즈 채널 「id도 바꿔」) |
| A-4 | 닉네임이 비어 있으면 로비 프로필과 인게임 프로필에 「게스트」 대신 **「사용자」**로 표시한다(2026-12-23 KST) |
| A-5 | 새로 설치한 폰의 오프라인 안내는 지금 문구로 **확정**한다(2-4의 문구 표, 2026-12-23 KST) |
| A-6 | 프로필의 계정 이름 칸에는 로그인한 사람의 **Play 게임즈 이름**을 보여준다. 로비와 인게임 프로필 모두다(2026-12-23 KST) |
| A-7 | 계정을 삭제한 폰의 오프라인 AI 대전은 **지금처럼 막는다.** 다시 로그인해야 열린다. 코드 변경은 없다(2026-12-23 KST) |
| A-8 | 예전 Google·이메일 계정은 새 로그인이 폰에서 확인된 뒤 **한꺼번에 정리한다.** 지우기 전에 개수를 보여주고 다시 묻는다. 지금은 아무것도 지우지 않는다(2026-12-23 KST) |

A-6에서 이름을 얻지 못하면 「Play 게임즈 계정」으로 표시한다. 이 대체 표시는 구현 처리이며 사용자 결정이 아니다.

A-8은 이 작업과 다른 **별도 작업**이다. 결정 3의 「서버의 기존 데이터는 지우지 않는다」는 이번 코드 작업의 규칙으로 그대로 유지한다.

### 1-2. 따르는 규칙

| 규칙 | 이 Plan에서 |
|---|---|
| [공통 UI 규칙](../../../GameSystemRules/GameSystemRules_UI.md#공통-ui-규칙) 규칙 5 | 버튼·영역을 숨길 때 `SetActive(false)`가 아니라 CanvasGroup을 쓴다. 숨겨도 자리는 남으므로 배치를 함께 확인한다 |
| 공통 UI 규칙 8·9 | 잠금 안내는 모달이다. `ShowAlert`(버튼 1개)와 `ShowConfirm`(버튼 2개)을 쓴다 |
| 공통 UI 규칙 L-1~L-4 | 로그인·씬 이동 중 로딩은 `UIManager.Instance?.ShowLoading`으로만 켠다. 씬을 옮기면 도착한 씬이 끄고, 옮기지 못하면 켠 쪽이 끈다 |
| [SettingsUI](../../../GameSystemRules/GameSystemRules_SettingsUI.md) 「프로필 서브 패널」 규칙 6 | 인게임 프로필은 보기 전용으로 유지한다 |
| [Network](../../../GameSystemRules/GameSystemRules_Network.md) 최상위 원칙 | 잠금은 로그인·인터넷 상태로만 정하며 Host/Client 역할과 무관하다 |
| [AuthSystemRules](../../../AuthSystemRules.md) | 지금 규칙과 달라지는 부분은 5절대로 개정한다 |
| [LogRules](../../../LogRules.md) 1.4·1.5·1.6·1.14, WORKFLOW [4] | 테스트 항목마다 진단 로그를 둔다. PlayerId는 해시로만 남긴다 |

### 1-3. Plan 작성 뒤 확정한 보완

메인 세션이 정한 것이다. 2절의 내용은 모두 이 보완을 반영했다.

| # | 보완 | 이유 |
|---|---|---|
| J-1 | 전적의 주인은 지금 로그인한 PlayerId, 없으면 이번 실행의 `LoginPlayerId`. **주인이 빈 기록은 어느 계정에도 올리지 않는다** | 누구 것인지 모르는 전적이 새 계정에 섞이지 않게 한다. 종전에는 지금 계정에 넣었다 |
| J-2 | UGS 익명 로그인 SDK 호출은 두 곳(`UnityServicesInitializer`, `UgsAuthenticationService`) 모두 에디터 전용. 폰에서 부르면 예외 | 0-2 |
| J-3 | 제한된 로비에서는 `NetworkGameManager.InitializeAsync()`를 부르지 않고, 풀릴 때 부른다 | 로그인하지 못한 것은 정상 상황이라 초기화 오류를 만들지 않는다 |
| J-4 | 전적 대기열의 기존 동시 쓰기 문제는 고치지 않는다 | 범위 밖(7절) |
| J-5 | 잠금이 저절로 풀려도 떠 있는 안내 창은 닫지 않는다 | 공통 UI 규칙 9. 처음 계획의 「닫기」를 취소했다 |
| J-6 | 폰에 남기는 표시는 Application 인터페이스와 Infrastructure의 PlayerPrefs 구현으로 나눈다 | 계층 구조 |

---

## 2. 파일별 변경

### 2-1. Play 게임즈 인증과 UGS 로그인

| 파일 | 변경 | 근거 |
|---|---|---|
| **새** `Scripts/Application/Interfaces/IPlayGamesService.cs` | 로그인 방식(조용히 `Silent` / 창 띄움 `Interactive`), 결과 5가지(성공·미로그인·시간 초과·실패·미지원), 서버 인증 코드를 돌려주는 계약 | 결정 1·10 |
| **새** `Scripts/Infrastructure/Auth/PlayGamesService.cs` | `FirebaseAuthService.Google.cs`의 제한 시간(로그인 120초, 코드 20초)·예외 처리·운영 로그 키를 옮긴다. `Silent`는 `Authenticate`, `Interactive`는 `ManuallyAuthenticate`를 쓴다. Android가 아니면 「미지원」. `Activate()`는 옛 Social API를 바꾸는 일만 하므로 부르지 않는다(플러그인 소스로 확인). 로그인 씬과 로비가 같이 쓰는 UseCase 조립도 여기에 있다 | 결정 1·10·15 |
| **새** `Scripts/Application/Interfaces/ILoginFlagStore.cs`, `Scripts/Infrastructure/Auth/PlayerPrefsLoginFlagStore.cs`, `Scripts/Application/Services/LoginSessionState.cs` | 폰에 남기는 표시(계약·구현)와 실행 중 상태. 2-2 참고 | 결정 2·5·6·13, 0-2 |
| **새** `PlayGamesLoginUseCase` (`Scripts/Application/UseCases/`) | 2-3 참고 | 결정 1·3·9·10, 0-2 |
| `IUgsAuthenticationService`, `UgsAuthenticationService` | 세 가지 추가: 남은 토큰이 있는지, Play 게임즈로 로그인, Play 게임즈에 연결된 계정인지. SDK 모양을 직접 보지 못했으므로 「컴파일 확인 필요」 주석을 단다. 익명 로그인은 에디터에서만 SDK를 부르고 폰에서는 예외로 끝낸다(J-2) | 결정 3, 0-2 |
| `UnityServicesInitializer` | 익명 폴백은 에디터 전용. 폰에서 세션이 없으면 초기화만 끝내고 로그인하지 않는다. 제한된 로비에서는 정상 상황이므로 운영 오류로 남기지 않는다 | 결정 6·9, 0-2 |
| `Assets/GooglePlayGames/com.google.play.games/Runtime/Scripts/GameInfo.cs`의 `WebClientId`, `ProjectSettings/GooglePlayGameSettings.txt`의 `and.ClientId` | 웹 클라이언트 ID를 아래 새 값으로 바꾼다. Firebase 설정 파일은 바꾸지 않는다. **이후 바뀜(2026-12-23):** 플러그인 2.2.1(커밋 `44567d2`)부터 앱이 쓰는 값은 `Assets/GooglePlayGames/Resources/PlayGamesSettings.asset`의 `mWebClientId`다. ID 값은 그대로다. `GameInfo.cs`는 이 에셋을 읽어 돌려주기만 한다. 파일별 역할은 [AuthSystemRules](../../../AuthSystemRules.md#기술-구성) 「기술 구성」에 있다 | A-3 |

웹 클라이언트 ID:

- 옛 값: `896888428641-8hl0hiov936ccl7mi7gqkrg0h7flgff3.apps.googleusercontent.com`
- 새 값: `896888428641-gpq0tce72f76cvqmpj0tbr73fj4s3596.apps.googleusercontent.com` (Play Console 「웹 클라이언트 2」)

### 2-2. 폰에 남기는 표시와 실행 중 상태

| 값 | 남는 기간 | 뜻 |
|---|---|---|
| `HasLoggedInOnce` | 폰에 저장 | 한 번 로그인에 성공한 폰인가. 계정을 삭제하면 false(결정 A-7) |
| `AccountDeletedPending` | 폰에 저장 | 삭제한 뒤 "새로 시작하기"를 누르기 전인가 |
| `LoginPlayerId` | 앱을 켠 동안 | 로그인한 계정. 삭제 직전에 비교한다. 원본 PlayerId는 폰에 저장하지 않는다 |
| `Access` | 앱을 켠 동안 | `Full`(기본값) / `Offline` / `LoginFailed`. 로비가 변경을 구독한다 |
| `NicknamePending` | 앱을 켠 동안 | 로그인했지만 닉네임이 없는가 |

위의 두 값은 PlayerPrefs에 예/아니오로 저장한다(J-6). 실행 중 상태는 정적 값이라 플레이 시작 때 초기화한다. `Access` 기본값이 `Full`이므로 에디터에서 로비를 바로 실행해도 지금처럼 동작한다.

### 2-3. 로그인 순서 (`PlayGamesLoginUseCase`)

1. 인터넷이 없으면(`NotReachable`) 시도하지 않고 `Offline`으로 끝낸다.
2. UGS를 초기화하고 남은 세션과 토큰을 지운다(0-2).
3. Play 게임즈 인증 → 서버 인증 코드 → UGS 로그인 순으로 진행한다.
4. UGS 로그인이 되면 `HasLoggedInOnce`를 true로 바꾼다.
5. 닉네임을 확인한다. 읽지 못하면 세션을 정리하고 `ServerUnavailable`로 끝낸다. 이때도 4의 표시는 남으므로 「AI 대전 하기」가 보인다.
6. 모두 끝나면 `LoginPlayerId`, `NicknamePending`(닉네임이 없으면 true), `Access=Full`을 한 번에 적는다.

| 결과 | 언제 |
|---|---|
| `Success` | 로그인 성공 |
| `Offline` | 시작할 때 인터넷이 없거나, 실패한 뒤 확인하니 인터넷이 없음 |
| `SignInRequired` | 창을 닫았거나 Play 게임즈에 로그인돼 있지 않음 |
| `ServerUnavailable` | 시간 초과, 인증 코드 없음, UGS 로그인 실패, 닉네임 읽기 실패 |

- 로그인은 동시에 한 번만 실행한다. 진행 중이면 그 결과를 기다리되, 기다린 것이 조용한 로그인이고 실패했는데 이번이 버튼 로그인이면 이어서 창을 띄우는 로그인을 한 번 한다.
- 실패하면 중간에 만들어진 세션을 정리한다.
- 예외는 밖으로 던지지 않고 결과로 바꾼다. 로그인 씬과 로비가 같은 코드를 쓴다.
- **에디터:** 토큰을 지우지 않고 개발용 익명 계정으로 로그인한다. 지우면 매번 새 계정이 생기기 때문이다. 가상 플레이어별 계정 분리는 유지한다(결정 9).
- **폰 빌드:** 익명 로그인 호출이 컴파일되지 않게 한다(0-2).

### 2-4. 로그인 씬

| 상황 | 화면 | 근거 |
|---|---|---|
| 성공 | Tap to Start → 로비. 닉네임이 없으면 닉네임 화면 | 결정 1·7·11 |
| 인터넷 없음, 한 번 로그인한 폰 | Tap to Start → 제한된 로비(`Offline`) | 결정 2·6 |
| 인터넷 없음, 새 설치 | 스플래시를 바로 걷고 안내 | 결정 2·12 |
| 로그인 실패 | 스플래시를 바로 걷고 이유 안내. 팝업과 Tap to Start는 없다 | 결정 10·12 |
| 삭제 뒤 대기 중 | 로그인을 시도하지 않고 "계정을 삭제했어요" + "새로 시작하기" | 결정 5 |
| 예상 못 한 오류 | 운영 로그(`AutoLoginUnexpectedException`)를 남기고 서버 무응답 안내 | 결정 10 |

**안내 문구**

| 경우 | 문구 |
|---|---|
| 창 닫음·프로필 없음 | "Play 게임즈로 로그인하면 시작할 수 있어요." |
| 서버 무응답 | "서버에 연결하지 못했어요. 잠시 뒤 다시 시도해 주세요." |
| 새 설치 + 인터넷 없음 | "처음 로그인할 때는 인터넷이 필요해요. 연결한 뒤 다시 시도해 주세요." (A-5로 확정) |

| 파일 | 변경 |
|---|---|
| `Scripts/Bootstrap/LoginBootstrapper.cs` | 위 표대로 나눈다. 자동 로그인은 `Silent`. 업데이트 확인은 그대로 둔다 |
| `Scripts/Presentation/UI/Views/Login/LoginSelectView.cs` | Google 버튼은 "로그인 다시 시도"(`Interactive`), 이메일 버튼은 "AI 대전 하기"로 쓴다. "AI 대전 하기"는 `HasLoggedInOnce`일 때만 보이고, 누르면 `Access=LoginFailed`로 로비에 간다. 익명 버튼은 숨긴다. 삭제 대기 중에는 AI 버튼도 숨기고, "새로 시작하기"를 누르면 대기 표시를 지운 뒤 `Interactive`로 로그인한다 |
| 〃 | 다시 시도했는데 인터넷이 없으면, 한 번 로그인한 폰은 제한된 로비로 가고 새 설치는 안내를 유지한다 |
| 〃 | `StatusText`의 세로 기준점이 뒤집혀 있으므로(아래 0.9, 위 0.8) 코드에서 화면 위쪽 0.80~0.94로 바로잡고, 줄바꿈과 글자 크기 자동 맞춤(36~54)을 켠다. 문구가 버튼과 떨어져 읽히는지는 눈으로 확인해야 한다 |
| `Scripts/Presentation/UI/Views/Login/LoginRootView.cs` | 안 쓰는 화면 5개로 가는 길을 끊는다. 열려고 하면 열지 않고 개발 로그만 남긴다. 뒤로가기 코드는 바꾸지 않았다 |
| `Scripts/Presentation/UI/Views/Login/NicknameSetupView.cs` | 앞글자를 "사용자"로 통일하고, 저장하거나 건너뛰면 `NicknamePending`을 끈다 |

### 2-5. 로비

제한된 상태에서는 **커스텀 게임·랜덤 매칭 버튼과 상점·프로필·랭킹 탭**을 흐리게 한다. 싱글플레이·전투 탭·설정은 열어 둔다. 흐린 버튼도 눌리며, 누르면 화면을 옮기지 않고 안내를 띄운다(결정 6·13, A-1).

| 상태 | 안내 | 버튼 |
|---|---|---|
| `Offline` | "인터넷에 연결되면 할 수 있어요" | 확인 |
| `LoginFailed` | "로그인하면 할 수 있어요" | 로그인 / 닫기 |

- **"로그인"을 누르면** `Interactive`로 로그인한다. 성공하면 풀리고, 실패하면 2-4와 같은 이유 문구를 보여준다. 인터넷이 없으면 `Offline`으로 바꾼다.
- **저절로 풀리기(`Offline`):** 로비에 있는 동안만 인터넷 상태를 살피다가 돌아오면 `Silent`로 로그인한다. 미로그인이면 `LoginFailed`로 바꾸고, 서버 무응답이면 5→10→20→30초로 간격을 늘려 다시 시도한다. 로비를 떠나면 멈춘다.
- **풀릴 때:** `NetworkGameManager.InitializeAsync()`를 부르고(J-3), 못 올린 전적 올리기를 한 번 부른다. 떠 있는 안내 창은 닫지 않는다(J-5). AI 대전 중에 로그인이 끝났으면 다음 로비에 들어올 때 한다.
- **닉네임(A-2):** 로비가 시작될 때나 풀릴 때 `Full`이면서 `NicknamePending`이면 로그인 씬으로 간다. 자동 로그인 뒤 닉네임 화면이 나온다. 다른 로딩(AI 대전 시작 등)이 진행 중이면 끼어들지 않고 다음 로비에서 처리한다.

잠금·안내·자동 복구는 **새** `Scripts/Presentation/UI/Views/Lobby/LobbyLoginGate.cs`가 맡는다. 씬을 고치지 않고 `LobbyRootView`가 실행 중에 붙인다. 함께 고친 파일: `LobbyRootView`, `TabBarView`, `BattleRootView`, `BattleMainView`, `UIManager`(로딩이 보이는지 확인하는 속성 하나). `LobbyViewModel`은 고치지 않았다. 탭을 누른 자리에서 막으므로 프로필·랭킹이 서버를 읽기 전에 멈춘다.

### 2-6. 프로필·계정 삭제·전적

| 파일 | 변경 | 근거 |
|---|---|---|
| `ProfileView` | Firebase 대신 UGS 로그인과 PlayerId로 확인한다. 로그아웃·연동 버튼은 숨기고 계정 삭제 버튼은 보이게 두며, 숨긴 자리가 비어 보이지 않게 한다. 삭제 버튼은 로그아웃 버튼을 복제해 만들고 배치 코드가 버튼을 다시 보이게 하므로 **배치가 끝난 뒤에** 숨긴다. 계정 이름 칸에는 Play 게임즈 이름을, 얻지 못하면 「Play 게임즈 계정」을 표시한다. 닉네임이 비어 있으면 「사용자」로 표시한다 | 결정 4·8, A-4, A-6, 공통 UI 규칙 5 |
| `InGameProfileSummaryView` | Firebase 대신 UGS 로그인으로 확인한다. 계정 이름 칸은 `ProfileView`와 같게 표시한다. 닉네임이 비어 있으면 「사용자」로 표시한다 | 결정 8, A-4, A-6, SettingsUI 규칙 6 |
| `AccountDeletionUseCase` | 아래 순서로 바꾼다 | 결정 5, 0-2 |
| `MatchRecordService`, `MatchRecordPolicy` | 주인을 J-1대로 정하고, 주인이 비었거나 다른 계정인 기록은 올리지 않는다. 올리는 도중 계정이 바뀌면 멈춘다. 올리기는 기존 잠금으로 한 번에 하나만 돈다 | 0-2, J-1 |

**계정 삭제 순서**

1. **확인:** 지금 PlayerId가 `LoginPlayerId`와 같고 Play 게임즈에 연결된 계정인지 본다. 다르거나 확인하지 못하면 **아무것도 지우지 않는다.**
2. PlayerId를 **다시 확인**하고 **Cloud Save 데이터**를 지운다.
3. PlayerId를 **한 번 더 확인**하고 **UGS 계정**을 지운다.
4. `AccountDeletedPending=true`, `HasLoggedInOnce=false`로 바꾸고 세션·토큰을 정리한 뒤 로그인 씬으로 간다.

도중에 실패하면 다시 눌러 이어 간다. 이때도 1의 확인을 처음부터 다시 하고, 같은 계정이면 이미 지운 Cloud Save를 건너뛴다. 다른 계정이면 이어 가지 않는다. 에디터의 개발용 계정은 Play 게임즈에 연결돼 있지 않으므로 삭제가 막힌다.

---

## 3. 구현 순서

1~7은 마쳤다. 8은 코드 `f5cfbdb`로 컴파일과 폰 테스트 일부를 했고, 삭제 뒤 새 빌드에서 다시 확인해야 한다(8-4). 7의 결과: UGS 익명 로그인 SDK 호출은 두 곳 모두 에디터 전용이고, `new FirebaseAuthService()`를 실행하는 코드는 없다. 이 세션에서는 일반 C# 컴파일러로 수정 전후를 비교해 새 오류가 없었다. 다만 UGS·TextMesh Pro·Unity UI는 임시 대역을 썼으므로 Unity 컴파일을 대신하지 못한다.

1. **기반:** 저장값·실행 상태, `IPlayGamesService`·`PlayGamesService`, UGS 인증 기능 추가, 웹 클라이언트 ID 교체
2. **익명 막기:** `UnityServicesInitializer` 폴백을 에디터 전용으로
3. **로그인 UseCase:** `PlayGamesLoginUseCase`와 에디터 분기
4. **로그인 씬:** `LoginBootstrapper` → `LoginSelectView`·`LoginRootView`·`NicknameSetupView`
5. **로비:** 잠금과 안내 → "로그인" 버튼 → 자동 복구 → 닉네임 이동
6. **프로필·삭제·전적**
7. **정적 확인:** 폰 빌드에서 익명 로그인이나 `new FirebaseAuthService()`로 이어지는 길이 없는지, 4절 로그가 모두 있는지 검색한다
8. **goro PC:** 컴파일 → 에디터 실행 → 폰 테스트

진단 로그는 각 단계에서 함께 넣는다.

---

## 4. 테스트 항목 ↔ 진단 로그

**시작 전 확인:** 진단 로그는 에디터와 개발 빌드에만 남는다. Unity 대시보드의 Google Play Games 제공자에 등록된 클라이언트 ID가 2-1의 새 값과 같은지 본다. 다르면 로그인이 실패할 수 있다.

메시지는 `[PGS-LOGIN] 이벤트`, 데이터는 `Diag=play-games-login, DiagRev=1, ...`로 시작한다. **검색어는 `[PGS-LOGIN]`** 이다. 존속은 `개발`로 제안하며, 테스트 뒤 유지할지는 사용자가 정한다.

| 이벤트 | 남기는 때 | 값 |
|---|---|---|
| `SignIn` | 로그인 시도가 끝남 | `Mode`, `Result`, `PlayerId`(해시), `FirstLogin`(이 폰의 첫 로그인인가) |
| `NextStep` | 로그인 뒤 갈 화면이 정해짐 | `Step`(`Lobby`·`RestrictedLobby`·`NicknameSetup`·`LoginScene`), `From`(`AutoLogin`·`RetryButton`·`AiButton`·`Lobby`) |
| `SessionCleared` | 로그인 전에 옛 세션을 지움(폰에서만) | `HadToken` |
| `OfflineLobby` | 인터넷이 없어 제한된 로비가 됨 | `Entered=True`, `From`(`AutoLogin`·`RetryButton`·`LobbyLogin`) |
| `Reconnected` | 인터넷이 돌아와 저절로 로그인됨 | `Retry`(실패해서 다시 시도한 횟수) |
| `FailScreen` | 실패 안내 화면을 보여줌 | `AiButton` |
| `LockedMenu` | 잠긴 메뉴를 누름 | `Reason`(`Offline`·`LoginFailed`). 어느 메뉴인지는 남지 않는다 |
| `Delete` | 삭제 단계마다 | `Stage`(`Precheck`·`CloudSave`·`UgsAccount`), `Result`(`Ok`·`NotSignedIn`·`AccountMismatch`·`NotLinked`·`Failed`) |
| `AutoSkipped` | 자동 로그인을 건너뜀 | `Reason=AccountDeleted` |
| `LastEndRecorded` | 로그인 상태에서 앱을 내리거나 끔(9절 B-5) | `Reason`(`Pause`·`Quit`), `Recorded`(기기에 적었는가), `PlayerId`(해시), `EndUtc` |
| `LastEndUpload` | 로그인 성공 뒤 「마지막 접속」 올리기가 끝남(9절 B-5) | `Result`(`Saved`·`NoRecord`·`ServerNotOlder`·`FutureTime`·`AccountChanged`·`AccountDeleting`·`Failed`), `PlayerId`(해시), `EndUtc`(기록이 없으면 `(none)`) |

값은 구현 코드에서 확인했다. 항목별 자세한 절차와 판정은 [Testcase.md](Testcase.md)가 기준이다.

| # | 테스트 항목 | 볼 로그 | 정상 판정 값 | 눈으로 볼 것 |
|---|---|---|---|---|
| T1 | 새 설치 로그인 | `SessionCleared` → `SignIn` → `NextStep` | `Mode=Silent, Result=Success, FirstLogin=True`, `Step=NicknameSetup` | 버튼 없이 로그인되고 닉네임 화면이 나온다 |
| T2 | 재실행 | `SignIn` → `NextStep` | `Result=Success, FirstLogin=False`, `PlayerId`가 T1과 같음, `Step=Lobby` | 닉네임 화면이 다시 나오지 않는다 |
| T3 | 비행기 모드와 복구 | `OfflineLobby` → `LockedMenu` → `SignIn` → `Reconnected` | `Reason=Offline`, 복구 때 `Mode=Silent, Result=Success`, `PlayerId`가 T2와 같음 | AI 대전이 끝까지 되고, 연결하면 메뉴가 저절로 밝아진다 |
| T4 | 새 설치 오프라인 | `SignIn` → `FailScreen` | `Result=Offline, FirstLogin=True`, `AiButton=False` | 처음에는 인터넷이 필요하다는 안내가 읽힌다 |
| T5 | 옛 앱 위에 덮어 설치 | `SessionCleared` → `SignIn` | `HadToken=True`, `Result=Success, FirstLogin=True` | 옛 닉네임·전적이 보이지 않는다 |
| T6 | 계정 바꾸기 | `SignIn` | `Result=Success`, `PlayerId`가 바꾸기 전과 **다름** | 앞 계정의 닉네임·전적이 보이지 않는다. 앱을 완전히 껐다 켠 뒤 확인한다 |
| T7 | 계정 삭제 | `Delete` → (앱 재실행) `AutoSkipped` → (새로 시작) `SignIn` | `Precheck`·`CloudSave`·`UgsAccount`가 모두 `Result=Ok`. 재실행 뒤 버튼을 누르기 전에는 `SignIn`이 **없음**. 누른 뒤 `Mode=Interactive, Result=Success`, `PlayerId`가 삭제 전과 다름 | "계정을 삭제했어요"와 "새로 시작하기"가 나온다 |
| T8 | 에디터 실행 뒤 폰과 한 판 | 양쪽 `SignIn`, 기존 로그 「진행 중 경기 표시를 적었다」 | 양쪽 `Result=Success`, `PlayerId`가 서로 다름, `MatchId`가 서로 같음 | 경기가 끝까지 진행된다 |
| T9 | 로그인 창 닫기 | `SignIn` → `FailScreen` | `Mode=Interactive, Result=SignInRequired`. `AiButton`은 한 번 로그인한 폰이면 True, 아니면 False | "Play 게임즈로 로그인하면 시작할 수 있어요." |
| T10 | 다시 시도 | `SignIn` → `NextStep` | T9 뒤에 새 `SignIn`이 한 줄, `Mode=Interactive, Result=Success` | 로비나 닉네임 화면으로 넘어간다 |
| T11 | 로비에서 로그인 | `LockedMenu` → `SignIn` | `Reason=LoginFailed`, `Mode=Interactive, Result=Success` | 흐린 메뉴가 밝아진다. 닉네임이 없으면 닉네임 화면으로 간다 |

**로그만으로 판정할 수 없는 것:** 글자가 읽히는지, 흐린 정도, 버튼 배치는 눈으로 본다.

**공통 판정:** 폰 로그에 `UgsSessionMissingAnonymousFallback`이 한 줄이라도 있으면 실패다. 폰에서 익명 계정이 만들어졌다는 뜻이다.

로그를 올릴 때 작업명은 `play-games-login`을 쓴다.

---

## 5. `AuthSystemRules.md` 개정 범위

**반영함(2026-12-23 KST).** 규칙 번호는 바꾸지 않았다. 쓰지 않는 규칙은 「사용 안 함(2026-12-23)」로 표시했다. 절별 이유는 Research 10절에 있다.

| 구분 | 대상 절 |
|---|---|
| 고쳐 쓰기 | 기술 구성, 화면 흐름 1·3, 자동 로그인 1·2, Google 로그인 1·2, 계정 삭제 1·3·4·5, 세션 및 다기기 동작 1·3, Android 뒤로가기 3, 오류 처리 1~3, UGS 연결 1~4 |
| 「사용 안 함」 표시 | 익명 로그인(에디터 전용), 이메일 로그인·회원가입·인증, 비밀번호 재설정, 계정 연동 1~5(6은 고쳐 씀), 로그아웃, 인증 대기 취소와 재진입의 이메일 부분 |
| 새로 쓰기 | 제한된 로비(결정 2·6·13, A-1·A-2), 삭제 뒤 새로 시작(결정 5), 로그인 전 세션 정리와 삭제 전 계정 확인(0-2), 에디터 개발용 계정(결정 9) |

본문을 고치지 않고 남긴 문서: `GameSystemRules_SettingsUI.md`, `GameSystemRules_CanvasSortingOrder.md`, `TechnicalDesignDocument.md`, `ROADMAP.md`.

---

## 6. 정해진 것과 확인하지 못한 것

### 6-1. 사용자 확인 대기였던 것 — 모두 결정됨 (2026-12-23 KST)

| 질문 | 결정과 처리 |
|---|---|
| 프로필의 계정 이름 칸에 무엇을 보여줄까 | **결정(A-6):** Play 게임즈 이름. 얻지 못하면 「Play 게임즈 계정」(구현 처리). 구현 상태는 문서 첫머리의 「현재 상태」 |
| 예전 Google·이메일 계정을 어떻게 할까 | **결정(A-8):** 새 로그인이 폰에서 확인된 뒤 별도 작업으로 한꺼번에 정리. 지우기 전에 개수를 보여주고 다시 묻는다. 이번 코드에서는 다루지 않음 |
| 계정을 삭제한 폰에서 인터넷 없이 AI 대전을 열어 줄까 | **결정(A-7):** 막음. 다시 로그인해야 열림. 코드 변경 없음 |

### 6-2. 확인하지 못한 것

Research 13-1의 항목이 모두 그대로 남아 있다. 구현에 영향이 큰 것과 새로 생긴 것은 다음과 같다.

| 항목 | 확인할 곳 |
|---|---|
| UGS의 Play 게임즈 로그인·토큰 확인·연결 정보 조회 메서드의 정확한 모양 | goro PC 컴파일 |
| 새 웹 클라이언트 ID로 실제 로그인되는지 | 헥시즈 채널(대시보드), 폰 |
| 창 닫기·프로필 없음·인터넷 없음일 때 플러그인이 돌려주는 값 | 폰 |
| 앱을 켤 때 조용한 로그인이 되는지와 걸리는 시간 | 폰 |
| 인터넷 없이 AI 대전이 끝까지 되는지 | 폰 |

### 6-3. 알려진 한계

- **와이파이는 붙었지만 실제 인터넷이 안 되는 경우:** 앱은 인터넷이 있다고 본다. Play 게임즈가 「취소」로 답하면 "Play 게임즈로 로그인하면 시작할 수 있어요."가 나올 수 있다.
- **폰에서 Play 게임즈 계정을 바꾼 경우:** 앱을 다시 켜야 반영될 수 있다(Research 3-2).

---

## 7. 범위 밖

- 통계(Unity Analytics), 플러그인 버전 변경. **이후 바뀜(2026-12-23):** 플러그인은 이후 사용자 결정으로 2.2.1로 올렸다(커밋 `44567d2`)
- Firebase 코드·설정 파일 삭제와 안 쓰는 화면 5개 삭제(Login 씬 수정 포함): 처음에는 폰 테스트 뒤로 미뤘고, **사용자 승인으로 지웠다(8절).** PC에 설치된 SDK 폴더는 goro PC에서 지워야 한다(8-3)
- 기존 기록을 새 계정으로 옮기기, 서버의 기존 데이터 삭제
- 예전 Google·이메일 계정 정리. 새 로그인이 폰에서 확인된 뒤 별도 작업으로 한다(A-8)
- 전적 대기열의 기존 동시 쓰기 문제(J-4). 서버에 올리는 사이 새 기록이 적히면 그 기록이 사라질 수 있다. 원래 있던 문제이며, 이번에 더한 올리기는 제한이 풀린 뒤 한 번만 부르게 좁혔다
- Research 12절에서 찾은 문제

---

## 8. 삭제 단계 (2026-12-23 KST)

폰 테스트 뒤 사용자 승인을 받아, 꺼 두기만 했던 옛 로그인 화면과 Firebase 코드를 저장소에서 지웠다. 새 로그인·닉네임·계정 삭제의 동작을 바꾸려는 작업은 아니다. 커밋은 `634095c`(코드·씬)와 `8c260d7`(설정 파일)이다.

승인할 때 폰 테스트는 PASS 9개, 일부 PASS 3개, 미실시 4개였다. 남은 테스트는 삭제 뒤 새 빌드에서 한다.

### 8-1. 지운 것

| 구분 | 지운 것 |
|---|---|
| 화면 5개 | `EmailLoginView`, `SignUpView`, `EmailVerifyView`, `PasswordResetView`, `AnonymousWarningPopup`. 코드와 `Login.unity`의 오브젝트 75개(128개 → 53개) |
| 로그인 코드 | `FirebaseAuthService.cs`, `FirebaseAuthService.Google.cs`, `LoginUseCase`, `AccountLinkUseCase`, `IAuthenticationService`, `AuthException` |
| 비활성화한 코드 | 위 표 R-1~R-10으로 꺼 두었던 부분 가운데 `LoginBootstrapper`, `LoginRootView`, `LoginSelectView`, `ProfileView`, `AccountDeletionUseCase` 등에 남아 있던 옛 코드 |
| 설정 파일 | `Assets/google-services.json`, `Assets/StreamingAssets/google-services-desktop.json`, `Assets/Plugins/Android/FirebaseApp.androidlib` |
| 빌드 설정 줄 | `mainTemplate.gradle`의 Firebase 5줄, `AndroidResolverDependencies.xml`의 Firebase 9줄(패키지 5, 파일 4) |

Firebase 콘솔의 프로젝트와 서버의 옛 계정은 **그대로 남아 있다.** 옛 계정 정리는 별도 작업이다(A-8).

### 8-2. 남긴 것과 이유

| 남긴 것 | 이유 |
|---|---|
| `NetworkErrorPopup`(코드와 `Login.unity` 오브젝트) | 지금은 부르는 곳이 없지만 승인받은 삭제 목록에 없다 |
| `ProfileView`의 연동용 연결 칸 | `Lobby.unity`와 묶여 있다. 이번에는 로비 씬을 고치지 않았다 |
| `mainTemplate.gradle`과 `AndroidResolverDependencies.xml`의 `play-services-base` | Play 게임즈나 업데이트 안내에 간접으로 필요한지 확인하지 못했다. 줄 끝 주석의 출처는 `Assets/Firebase/Editor/AppDependencies.xml`이므로, Firebase 폴더를 지우고 Android Resolver를 돌리면 이 줄이 빠질 수 있다 |
| `Tools/cloud_setup.sh` | Firebase 설치 스크립트지만 승인 목록에 없다. 실행하면 `Assets/Firebase`가 다시 생긴다 |
| `Assets/Plugins/iOS/Firebase.meta`, `Assets/Plugins/tvOS/Firebase.meta`, `Assets/Editor Default Resources/Firebase.meta`, `Assets/StreamingAssets.meta` | 폴더용 `.meta`이며 승인 목록에 없다 |

### 8-3. goro PC에서 할 일

**이후 바뀜(2026-12-23): 테스트 폴더(`Hexiege-login-test`)에서는 1~4를 마쳤다.** Firebase 폴더를 지운 뒤 Android Resolver가 성공했다. 다른 PC나 다른 작업 폴더에 남은 Firebase 폴더는 확인하지 않았다. 아래는 처음 적은 순서다.

**순서가 중요하다.** `Assets/Firebase`가 남은 채 Android Resolver를 돌리면 지운 빌드 설정 줄이 되살아날 수 있다.

1. 새 커밋을 받는다.
2. git에 들어 있지 않은 아래 폴더가 있으면 지운다.
   - `Assets/Firebase`와 `Assets/Firebase.meta`
   - `Assets/Editor Default Resources/Firebase`
   - `Assets/Plugins/iOS/Firebase`
   - `Assets/Plugins/tvOS/Firebase`
   - `Assets/GeneratedLocalRepo/Firebase`
3. 그다음 Android Resolver를 돌린다.
4. [Testcase.md](Testcase.md)의 「삭제 뒤 새 빌드에서 확인할 것」을 한다.

**지우지 않는 것:** `Assets/ExternalDependencyManager`(Android Resolver가 들어 있다), `Assets/GeneratedLocalRepo/GooglePlayGames`(Play 게임즈 빌드에 쓴다). **이후 바뀜(2026-12-23):** 플러그인 2.2.1은 이 폴더를 쓰지 않으며, 테스트 폴더에는 `Assets/GeneratedLocalRepo`가 없다.

### 8-4. 확인한 것과 확인하지 못한 것

| 항목 | 상태 |
|---|---|
| 간이 컴파일 검사(Unity가 아님) | 새 오류 0건 |
| `Login.unity` 안의 깨진 내부 참조 | 0건 |
| Unity 컴파일, Login 씬 열기 | 처음 미확인 → **확인(2026-12-23, `44567d2`):** 컴파일 오류 0건, 빠진 스크립트 없음 |
| Firebase 폴더 삭제와 Android Resolver 실행 결과 | 처음 미확인 → **확인(2026-12-23, `44567d2`):** 폴더를 지웠고 Resolver가 성공했다. 두 설정 파일에 Firebase 줄이 없다. 8-2의 `play-services-base` 줄도 빠졌고, `Firebase.meta` 3개는 커밋에서 없어졌다 |
| Android 빌드 | 처음 미확인 → **확인(2026-12-23, `44567d2`):** 개발 빌드 APK를 오류 없이 만들었다 |
| 폰 동작 | 처음 미확인(이전 폰 결과는 모두 삭제 전 코드 `f5cfbdb` 기준) → **확인(2026-12-23, `44567d2`):** 폰과 에디터로 시험했다. 업데이트 안내, 닉네임이 빈 프로필, 긴 이름·특수 글자는 아직 미확인이다 |

8-4의 확인은 모두 테스트 폴더(`Hexiege-login-test`) 기준이다. 자세한 결과는 [Testcase.md](Testcase.md)에 있다.

---

## 9. 발견 버그 수정 (2026-12-23 KST)

폰 시험에서 찾은 버그를 사용자 요청으로 고쳤다. 로그인 변경과는 별개다. 문제를 처음 적은 곳은 [뮤즈 테스트 보고 Testcase](../../2026-12-22/00_19_muse-findings-fixes/Testcase.md) 「발견한 문제」 B~E와 이 작업 [Testcase.md](Testcase.md)의 「QA」다. 계정 삭제 실패 창의 빈 버튼은 이 작업 Testcase 「QA」의 별도 발견 2에 있다.

**상태:** 간이 컴파일 검사에서 새 오류는 없었다. B-5에서 나온 3줄은 검사기에 Cloud Save 패키지가 없어서 생긴 것이라 뺐다. B-5는 가짜 저장소를 쓴 PC 모의 실행도 통과했다. *(종전 「Unity 컴파일과 실기는 모두 미확인이다.」)*

**확인(2026-12-23 KST, 코드 `6139c000`):** Unity 컴파일 오류 0건, 서명된 개발 빌드 성공. 폰(Note10)과 에디터로 시험했다. SINGLE-24만 2026-12-24에 같은 빌드로 시험했고, 이로써 열 항목이 모두 PASS다. 자세한 결과는 [Testcase.md](Testcase.md) 「발견 버그 수정 확인」에 있다.

| # | 시험 결과 |
|---|---|
| B-1 | SINGLE-18 PASS |
| B-2 | SINGLE-19 PASS |
| B-3 | MULTI-2 PASS(방법 「나」만), MULTI-3 PASS(재경기는 포기로 끝냄) |
| B-4 | MULTI-4 PASS |
| B-5 | SINGLE-20~24 PASS. SINGLE-24(계정 삭제 뒤 새로 시작)는 2026-12-24에 시험했다. *(종전 「SINGLE-24는 미실시」)* |

### 9-1. 원인과 고친 것

| # | 증상 | 원인 | 고친 것 | 바꾼 파일 |
|---|---|---|---|---|
| B-1 | 경기를 열 때마다 서든데스 HUD 오류 | 부모가 꺼진 채 시작해 준비되지 않은 글자에 `Awake`에서 외곽선을 넣었다. 예외 때문에 그 뒤의 경기 종료 구독도 걸리지 않았다 | 글자가 켜진 뒤 한 번만 넣는다. 경기 종료 구독도 정상으로 걸린다 | `SuddenDeathHudUI` |
| B-2 | 계정 삭제 실패 창에 글자 없는 버튼이 보임 | 버튼 둘짜리 확인 창에 빈 취소 글자를 넘겼다 | 「확인」 하나짜리 알림 창(`UIManager.ShowAlert`)을 쓴다 | `ProfileView` |
| B-3 | 경기 시작 전에 상대가 나가면 접속 화면에서 멈춤 | Host가 씬 전환을 시작하면 준비 감시가 끝나는데 경기 감시는 아직 없어, 그 사이의 끊김이 버려졌다 | Game 씬이 열린 뒤 로비로 돌아가 기존 「경기를 시작할 수 없습니다.」 안내를 띄운다. 승패·전적은 없다. 커스텀 게임과 Client도 같다 | `NetworkGameManager`, `InGameLinkWatch`, `NetworkLinkState`, `GameBootstrapper`, `BattleViewModel`, `LobbyRootView` (`GameEvents`는 주석만) |
| B-4 | 정상 경기에도 이동 검사가 `verdict=FAIL` | 표본이 0인 것과 경기 종료 뒤의 정상 동작을 실패로 셌다 | 판정을 `FAIL`(위반)·`INSUFFICIENT`(자료 부족)·`EVIDENCE`로 나누고 `END` 줄에 `violations`·`missing`·`observed`를 적는다. `droppedLogs`는 `FAIL` 사유에서 `INSUFFICIENT` 사유로 옮겼다 | `UnitMovementAuthorityObserver` |
| B-5 | 프로필 「마지막 접속」이 항상 「-」 | 값을 읽기만 하고 저장하는 코드가 처음부터 없었다 | 지난번에 **게임을 끈 때**를 보여 준다(사용자 결정). 동작은 아래에 있다 | 새 파일 `LastSessionEndPolicy`, `LastSessionEndService`, `LastSessionEndRecorder`. 수정 `PlayerProfileService`, `PlayGamesLoginUseCase`, `PlayGamesService`, `ProfileView`, `InGameProfileSummaryView` (`PlayerProfileData`는 주석만) |

B-4는 검사의 판정만 바꾼 것이고 유닛 이동은 바꾸지 않았다. 12월 22일 경기의 `FAIL`이 이 경우였는지는 당시 로그의 `terminal-summary` 줄이 있어야 안다.

**B-5 「마지막 접속」의 동작**

사용자 결정(2026-12-23 KST): 「1번, 게임을 끈 때」

1. **적기:** 로그인한 상태에서 앱을 내리거나 끄면 그 시각(UTC)을 폰에 적는다. 앱이 곧 멈춰 통신이 끝난다는 보장이 없으므로 이때 서버로 보내지 않는다. 저장 위치는 PlayerPrefs 키 `Hexiege.Profile.LastSessionEnd.v1`이고, 계정은 해시로 구분한다.
2. **올리기:** 다음 로그인에 성공하면 서버 키 `lastSessionEndAt`에 올린다. 로그인은 이것을 기다리지 않는다. 오프라인이거나 저장에 실패하면 다음 로그인에 다시 올린다.
3. **보여 주기:** 서버 값과 폰에 있는 지난 실행의 기록 중 늦은 쪽을 현지 시각으로 보여 준다. 로비 프로필과 경기 중 설정의 프로필이 같다. 이번 실행 중에 앱을 내렸다 올려도 표시는 바뀌지 않는다. 첫 로그인은 「-」다.
4. **계정 삭제:** 서버 데이터를 지운 뒤 폰의 그 계정 기록도 지운다. 진행 중인 올리기가 있으면 끝난 뒤에 지워, 지운 값이 되살아나지 않게 한다.

알려진 한계:
- 로그인하지 못한 실행(예: 오프라인으로 AI 대전만 한 경우)은 기록하지 않는다.
- 앱을 다시 설치하거나 다른 폰에서 켜면 마지막 한 번 전의 시각이 나올 수 있다. 마지막 시각은 그 폰에서 다시 로그인해야 서버에 올라가기 때문이다.
- 폰 시계를 먼 미래로 맞춘 채 서버에 저장된 값은 그 시각이 지날 때까지 바뀌지 않는다.

### 9-2. 그대로 둔 것과 남은 결정

| 항목 | 상태 |
|---|---|
| 한쪽 로딩이 30초를 넘으면 경기가 취소됨(랜덤 매칭) | 그대로다. **사용자 결정 대기** |
| 상대가 연결된 채 멈춘 경우 | 계속 기다린다. 새 제한 시간은 넣지 않았다 |
| 재경기 씬을 다시 불러오는 중의 이탈 | 같은 빈틈이 있지만 고치지 않고 보고만 했다. [MatchFlow](../../../GameSystemRules/GameSystemRules_MatchFlow.md) 규칙 19가 범위 밖으로 정한 구간이다 |

### 9-3. 테스트 항목 ↔ 진단 로그

절차와 기댓값은 [Testcase.md](Testcase.md) 「발견 버그 수정 확인」에 있다.

| 테스트 | 볼 로그 | 정상 판정 값 |
|---|---|---|
| SINGLE-18 | `[SDHUD-1220]` `Event=Outline` | `Text=BlueCount`·`RedCount`·`Warning`이 한 줄씩, `Rev=2` |
| SINGLE-19 | `[PGS-LOGIN] Delete` | `Stage=Precheck, Result=NotLinked`. 버튼 모양은 로그로 알 수 없어 눈으로 본다 |
| SINGLE-20 | `[PGS-LOGIN] LastEndUpload` | `Result=NoRecord`. 화면은 「-」 |
| SINGLE-21 | `[PGS-LOGIN]` `LastEndRecorded` → (다시 켬) `LastEndUpload` | `Reason=Pause, Recorded=True` → `Result=Saved`, 두 줄의 `EndUtc`가 같음 |
| SINGLE-22 | `[PGS-LOGIN] LastEndRecorded` | 내릴 때마다 한 줄. 화면 값은 그대로여야 하므로 눈으로 본다 |
| SINGLE-23 | `[PGS-LOGIN]` `OfflineLobby` → `Reconnected`, `LastEndUpload` | `Result=Saved`, `EndUtc`가 비행기 모드 전에 내린 시각 |
| SINGLE-24 | `[PGS-LOGIN]` `Delete` → `SignIn`, `LastEndUpload` | 새 `PlayerId`로 `Result=NoRecord`. 화면은 「-」 |
| MULTI-2 | `[DISC-DIAG]` `PreStartWaitBegin` → `PreStartDisconnect` → `PreStartAbort` | `Reason=PeerLeft`(남은 쪽이 Host) 또는 `HostLost`(Client). 연결이 이미 내려갔으면 `NetworkStopped` |
| MULTI-3 | `[DISC-DIAG]` `PreStartWaitBegin` → `PreStartWaitEnd` | `Result=MatchStarted`. `PreStartAbort`는 없음 |
| MULTI-4 | `[UAS-MOVE-AUTH]` `END` | `verdict=EVIDENCE` 또는 `INSUFFICIENT`, `violations=none` |
