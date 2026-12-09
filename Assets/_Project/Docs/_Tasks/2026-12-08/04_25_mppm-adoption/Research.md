# Multiplayer Play Mode 도입 — 조사

> **현재 상태 (2026-12-08):** 조사 결과대로 구현 완료(미커밋) · 문서 반영 완료 · Unity 컴파일·실행 확인과 사용자 테스트 대기. 아래 §8 미확인 항목의 처리 결과는 [§9](#9-구현-후-미확인-항목의-처리-2026-12-08)에 있다. 이 위의 본문은 구현 전 조사 원문이다.

## 이 작업은 무엇이고 왜 하는가

지금 멀티플레이(1대1) 테스트를 하려면 앱을 빌드해 실제 기기에 깔거나, 에디터와 빌드를 하나씩 띄워야 한다. 한 번 고칠 때마다 빌드를 다시 해야 해서 오래 걸린다.

Unity에는 「Multiplayer Play Mode(MPPM)」라는 공식 도구가 있다. 에디터 한 대 안에서 플레이어를 최대 4명(메인 에디터 1 + 「가상 플레이어」 창 3)까지 동시에 띄워, 빌드 없이 서로 대전시켜 볼 수 있다. 이 작업은 그 도구를 프로젝트에 들여온다.

그런데 그대로 켜면 두 가지가 문제다.

1. **계정이 겹친다.** 가상 플레이어들이 같은 PC의 같은 로그인 기록을 나눠 써서, 둘 다 「같은 사람」으로 서버에 들어갈 수 있다. 그러면 둘 다 자기가 방장(Host)이라고 판단하는 등 정상 대전이 되지 않는다.
2. **로그 파일이 부딪친다.** 테스트 로그는 하루에 파일 하나에 이어 쓰는데, 두 번째 플레이어는 이미 열려 있는 그 파일을 열지 못해 로그가 한 사람 것만 남는다.

이 두 가지를 고쳐야 MPPM으로 의미 있는 멀티 테스트를 할 수 있다. 함께, 문서 검사 도구가 2026-12-07에 새로 생긴 경기 화면 규칙 「C-1~C-7」을 정식 규칙으로 알아보고 검사할 수 있게 고친다.

이 문서는 현재 상태와 영향 범위를 정리한다. 무엇을 어떻게 고칠지는 [Plan](Plan.md)에 있다.

> **근거 표기.** 「코드 확인」은 이 문서를 쓰면서 해당 파일을 직접 읽어 확인한 것이다. 「사전 조사」는 game-programmer의 2026-12-08 읽기 전용 사전 조사(웹 출처 포함)를 메인 세션이 전달한 내용이며, 웹 출처는 이 문서 작성 중 다시 열어 보지 않았다(CLAUDE.md 규칙 9 — 외부 호출 금지). 「추정」은 실제 실행으로 확인되지 않은 것이다.

---

## 1. MPPM 패키지와 버전 호환

| 항목 | 현재 상태 | 근거 |
|---|---|---|
| Unity 버전 | `6000.3.5f2` | 코드 확인 — `ProjectSettings/ProjectVersion.txt` |
| MPPM 설치 여부 | 미설치(`Packages/manifest.json`에 `com.unity.multiplayer.playmode` 없음) | 코드 확인 — manifest / 사전 조사(lock 파일) |
| MPPM 요구 버전 | 2.0.1 이상은 Unity `6000.3.0b10` 이상 → 현재 버전과 호환 | 사전 조사(웹) |
| MPPM 최신 | 2.0.2 (changelog 2026-03-12) | 사전 조사(웹) |
| 관련 설치 패키지 | `com.unity.multiplayer.center` 1.0.1, `com.unity.netcode.gameobjects` 2.9.2, `com.unity.services.multiplayer` 2.0.0 | 코드 확인 — manifest |
| 간접 의존 | transport 2.6.0, authentication 3.6.0, core 1.16.0 | 사전 조사(lock) |

- **의존 충돌:** MPPM이 끌어오는 의존 패키지가 기존 패키지 버전과 충돌하는지는 이 PC(클라우드 세션)에서 Unity 패키지 해석을 돌릴 수 없어 확인하지 못했다. 사전 조사의 판단은 「충돌 가능성 낮음(추정)」이다. → 설치 후 `Packages/packages-lock.json` 변경분을 비교해 확인해야 한다.
- **알려진 문제:** 에디터에 Android 지원 모듈은 설치돼 있는데 Android SDK가 에디터에 연결돼 있지 않으면, MPPM 창의 「Local Instances」 목록이 비어 보이고 `ArgumentNullException`이 난다(Unity issuetracker — 사전 조사 웹 출처). 이 프로젝트는 Android 빌드를 하므로 해당 여부를 **설치 전에 사용자가 확인**해야 한다.
- **웹 출처(사전 조사, 재확인 안 함):**
  - MPPM 매뉴얼 `https://docs.unity3d.com/Packages/com.unity.multiplayer.playmode@2.0/manual/index.html` (같은 매뉴얼의 changelog · virtual-players-enable · play-mode-scenario-req 페이지)
  - issuetracker `https://issuetracker.unity3d.com/issues/multiplayer-play-mode-local-instances-list-appears-empty-and-throws-an-argumentnullexception-when-android-support-is-installed-but-android-sdk-is-not-linked-to-the-unity-editor`
  - UGS 프로필 관리 `https://docs.unity.com/en-us/authentication/profile-management` 및 FAQ

## 2. 로그인 흐름과 「계정이 겹치는」 문제

### 2-1. 현재 흐름 (사전 조사 + 코드 확인)

1. `LoginBootstrapper.InitializeAndDispatchAsync` → `FirebaseAuthService.InitializeAsync`(`FirebaseAuth.DefaultInstance`) → `LoginUseCase.TryAutoLoginAsync` → UGS 연결(`BridgeToUGSAsync`) — 사전 조사.
2. UGS 연결은 기존 자격을 보존한 채 로그아웃한 뒤 익명 로그인(`SignInAnonymouslyAsync`) 또는 OIDC 로그인을 한다 — 사전 조사.
3. **UGS 초기화 지점은 두 곳이다.**
   - `Assets/_Project/Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` 31행 — `UnityServices.InitializeAsync()`를 **옵션 없이** 호출한다(코드 확인).
   - `Assets/_Project/Scripts/Infrastructure/Network/UnityServicesInitializer.cs` 77~94행 — 아직 초기화되지 않았을 때만 `UnityServices.InitializeAsync()`를 **옵션 없이** 호출하고, 이미 초기화돼 있으면 건너뛴다. 이후 세션이 없으면 익명 로그인으로 대체한다(165·169행)(코드 확인).
4. 에디터에서 쓸 수 있는 로그인은 게스트와 이메일이다. Google 로그인은 Android 전용 경로다(사전 조사 — `FirebaseAuthService.Google.cs` 별도 파일 존재는 코드 확인).

### 2-2. 위험 — 가상 플레이어가 같은 UGS 계정으로 들어간다 (추정)

UGS 익명 로그인 토큰은 PC 단위 저장소(PlayerPrefs)에 캐시된다. MPPM 가상 플레이어들이 이 캐시를 함께 쓰면 **모두 같은 PlayerId**로 로그인된다(사전 조사의 추정 — 실행 확인 없음). UGS 매뉴얼의 「프로필」 기능은 이 캐시를 프로필 이름별로 나누기 위한 것이다(사전 조사 웹: `SwitchProfile`은 로그아웃 상태에서만 가능, 프로필 이름은 영숫자·`-`·`_` 30자 이내).

같은 PlayerId일 때 생기는 일(사전 조사, 코드 위치는 확인):

| 영향 | 위치 | 설명 |
|---|---|---|
| 양쪽 모두 Host 판정 | `LobbyManager.cs` 58~60행 `IsHost` = `CurrentLobby.HostId == AuthenticationService.Instance.PlayerId` (코드 확인) | 방에 들어간 쪽도 자기 PlayerId가 HostId와 같아 Host로 판단한다 |
| 무작위 매칭 | `StartMatchmadeGameAsync` (사전 조사) | 양쪽이 모두 Host 경로로 들어간다 |
| 커스텀 방 | `LeaveLobbyAsync` (사전 조사, 405행 `if (IsHost)` 코드 확인) | 참가자(Client)가 `IsHost=true`라서 나갈 때 로비를 **삭제**한다 |
| 닉네임·리더보드 | Cloud Save · Leaderboards | 두 플레이어가 같은 저장 데이터를 공유한다 |
| 게스트 로그아웃 | `LoginUseCase.cs` 396행 → `UgsAuthenticationService.SignOutCurrentSession(clearCredentials)` (코드 확인) | 한쪽이 게스트 로그아웃하면 공유 캐시가 지워져 다른 쪽에 영향 |

- **Firebase:** 데스크톱 Firebase SDK의 로그인 상태가 가상 플레이어 사이에 공유되는지는 **미확인**이다(사전 조사). 사용자 결정 D4로 이번에는 코드로 분리하지 않고, 가상 플레이어는 게스트 로그인만 쓰는 절차로 대응한다.

## 3. 로그 파일 충돌

| 항목 | 내용 | 근거 |
|---|---|---|
| 파일 경로 | `Application.dataPath` + `_Project/Docs/_Logs/_editor/yyyy-MM-dd/RuntimeLog.txt` | 코드 확인 — `FileSink.cs` 126~142행, `RuntimeLogger.cs` 132행 `const string FileName = "RuntimeLog.txt"` |
| 여는 방식 | `FileMode.Append`, `FileAccess.Write`, `FileShare.Read` | 코드 확인 — `RuntimeLogger.cs` 323행 |
| 주석의 전제 | 「파일을 쓰는 프로세스는 항상 에디터 1개뿐이라 파일이 충돌할 수 없다」 | 코드 확인 — `FileSink.cs` 112~116행, `RuntimeLogger.cs` 124~130행 |
| 실패 시 동작 | 예외를 잡고 콘솔 경고만 남긴 채 계속 진행 | 코드 확인 — `FileSink.cs` 145~150행 |
| 호출 지점 | `RuntimeLogger.BeginSession`을 부르는 곳은 `FileSink` 하나뿐 | 코드 확인 — grep |

MPPM 가상 플레이어는 별도 프로세스다. 두 번째 프로세스가 같은 파일을 쓰기 모드로 열면, 첫 프로세스가 `FileShare.Read`(읽기만 공유)로 열어 두었기 때문에 공유 위반으로 실패하고, 그 예외는 위 경고로 삼켜진다. 결과적으로 **먼저 연 플레이어의 로그만 남는다**(사전 조사 — 동작은 코드에서 도출, 실행 확인 없음). 또 가상 플레이어가 `Assets` 아래에 파일을 쓰면 메인 에디터가 재임포트를 시도할 수 있다(추정).

관련 규칙·도구의 현재 내용(코드·문서 확인):

- [LogRules](../../../LogRules.md) 머리 표와 §1.10 「파일 누적 관리 방침」은 「하루에 파일 1개」, 「파일명에 역할을 넣지 않는다 — 파일 작성 프로세스는 에디터」라고 적고 있다. 이 전제가 MPPM에서는 깨진다.
- `.gitignore` 806·825·829행은 `_Logs/_editor/` 전체와 `_Logs/**/RuntimeLog*.txt`를 제외한다 → `RuntimeLog.Player2.txt` 같은 새 이름도 이미 제외 대상이다(코드 확인). `.gitignore` 변경은 필요 없다.
- **ZIP 보관 도구(`Assets/Editor/Tools/LogArchiveZip.cs`)는 새 파일을 포함하지 않는다.** 에디터 상시 로그와 진단 세션 로그를 `EditorLogFileName = "RuntimeLog.txt"`(94행) **정확한 이름 하나로만** 찾는다(749·756행)(코드 확인). 가상 플레이어 파일을 보관하려면 이 도구도 고쳐야 한다.
- 수동 정리 메뉴(`Clean Old Editor Logs`)는 날짜 폴더 단위로 지우므로 새 파일도 함께 정리된다(LogRules §1.10 표 확인).

## 4. 씬과 디버그 플래그

- 씬 흐름은 Login → Lobby → Game이며, 메인 에디터에서 Login 씬으로 Play한다(사전 조사).
- **EditorPrefs 강제 실패 플래그 4종** — `ForcedAcceptSendFailure`, `ForcedMapTransferFailure`, `ForcedMapPreparationFailure`, `ForcedMapProjectionFailure`(파일 존재 코드 확인). `ForcedAcceptSendFailure.cs` 80행 주석이 「EditorPrefs는 이 PC의 Unity 전체가 공유」라고 적고 있다(코드 확인). 따라서 MPPM에서 플래그를 켜면 **먼저 그 지점에 도달한 플레이어가 소비**할 수 있다(추정). 사용자 결정 D6으로 코드 수정 없이 주의사항만 문서화한다.

## 5. MPPM으로 테스트할 수 있는 범위

| 가능 | 불가(실기 유지) |
|---|---|
| 정상 경기 진행 | 인터넷 확인 실패 경로(같은 PC는 인터넷이 같다) |
| 지연 표시(C-1) | 와이파이 끊김·전환 |
| 한쪽 일시정지(추정 — 가상 플레이어 창의 일시정지로 신호가 멈추는지 미확인) | 실제 앱 백그라운드(C-3, 13초 규칙) |
| 창 닫기로 남은 쪽 15초 판정 관찰(추정 — 창 닫기가 프로세스 종료처럼 동작하는지 미확인) | 왕복 지연 800ms 이상 C-7 띠(같은 PC라 지연이 생기지 않음) |

근거: 사전 조사. 규칙 원문은 [MatchFlowUI 「인게임 연결 상태 UI」](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md)와 [Network](../../../GameSystemRules/GameSystemRules_Network.md) 규칙 1·규칙 2.

## 6. 문서 검사 도구와 C-n 규칙

### 6-1. 현재 상태 (코드 확인)

- [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 「인게임 연결 상태 UI」 절(H3, 상위 H2 「공통 UI 규칙」)의 C-1~C-7 정의는 `**C-1. 제목**` 형식(53·59·67·71·75·81·85행)이다. 머리말 6행이 「C 규칙은 문서 검사기의 규칙 ID 형식(M/D/L)에 아직 없어 `규칙` 접두 없이 적는다」고 적고 있다.
- `Tools/check_docs.py`
  - 823행 `RULE_ID` — 지원 문자 계열은 `[MDL]-\d+`뿐이다.
  - 약 997행(목록 확장) — 범위·나열에서 앞 ID의 접두사를 물려받는 목록이 `("NET-", "U-", "M-", "D-", "L-")`이다.
  - 1252행 — 형식별 통계 출력 키가 `'숫자', '소번호', 'M', 'D', 'L', 'NET', 'U'`와 R 계열이다.
  - 44~46행 docstring — 「숫자·소번호, M/D/L, R, NET-/U-* ID를 구분한다」.
- 회귀 테스트 `Tools/tests/test_check_docs.py` — `def test_` 27개.
- [WORKFLOW](../../../WORKFLOW.md) [11] 「검사 범위」(370행)가 「숫자·소번호·M/D/L·R 계열·NET-/U-* 식별자를 지원한다」라고 적고 있다.
- document-manager 메모리 3행 항목 (3)이 「C-n은 검사기가 지원하지 않아 `**C-1. 제목**`으로 썼다」는 상태 도장을 갖고 있다.

### 6-2. 사전 조사의 시뮬레이션 (안 A)

문서를 `**규칙 C-n. 제목**`으로 바꾸고, 검사기의 `RULE_ID`에 `C`를 더하고(`[MDLC]`), 목록 상속에 `C-`를, 통계에 `C`를 더한 상태를 사전 조사에서 시뮬레이션했다. 결과: 형식별 정의에 `'C': 7` 등록, 새 오류 0건, 검사한 참조 수 492 변동 없음, 테스트 27개 통과(사전 조사 — 이 문서 작성 중 재실행하지 않음).

### 6-3. 하지 않는 것 — 맨 `C-n` 전역 검사

`규칙` 접두 없는 맨 `C-1` 같은 문자열을 전역 ID로 검사하면 안 된다. 다른 문서에서 다른 뜻으로 `C-` 표기를 쓰고 있다(사전 조사: `TechnicalDesignDocument_Network.md` 48행, `WORK_HISTORY.md` 38행 등). 사용자 결정 D8로 기존의 맨 `C-n` 참조를 「규칙 C-n」으로 바꾸는 작업도 이번에는 하지 않는다. 따라서 이번 변경으로 검사되는 것은 **정의(7개)와 「규칙 C-n」으로 적힌 참조뿐**이다.

## 7. 영향 범위 요약

| 영역 | 파일 | 영향 |
|---|---|---|
| 패키지 | `Packages/manifest.json`, `Packages/packages-lock.json`(Unity가 갱신) | MPPM 2.0.2 추가 |
| UGS 초기화 | `UgsAuthenticationService.cs`, `UnityServicesInitializer.cs`, 새 헬퍼 1개 | 가상 플레이어만 프로필 분리. 빌드·메인 에디터 동작 불변 |
| 로그 | `RuntimeLogger.cs`, `FileSink.cs`(주석), `LogArchiveZip.cs` | 가상 플레이어만 파일 이름 분리 |
| 검사기 | `Tools/check_docs.py`, `Tools/tests/test_check_docs.py` | C 계열 지원 |
| 문서 | MatchFlowUI, WORKFLOW, LogRules, document-manager MEMORY | 형식·전제 갱신 |

빌드(Android) 동작은 바뀌지 않는다 — 프로필·로그 변경은 모두 에디터 전용(`#if UNITY_EDITOR`)으로 둔다(사용자 결정 D2·D5).

## 8. 미확인 목록

1. MPPM 2.0.2 설치 시 의존 패키지 충돌 여부(설치 후 lock 비교).
2. 이 PC 에디터의 Android SDK 연결 여부(사용자 사전 확인 요청).
3. 가상 플레이어가 실제로 같은 UGS PlayerId를 받는지(위험의 실재 여부 — 현재는 추정).
4. `InitializationOptions().SetProfile(...)`이 현재 설치된 Authentication 3.6.0에 있는지(구현 시 확인, 없으면 `SwitchProfile` 대안 — D2).
5. MPPM이 「지금 몇 번째 플레이어인지」 알려 주는 API의 실제 이름·형태(설치 후 패키지에서 확인 — D3).
6. Firebase 데스크톱 로그인 상태 공유 여부.
7. 가상 플레이어의 `Application.dataPath`가 메인 프로젝트의 같은 실제 폴더로 이어지는지, `Assets` 쓰기가 재임포트를 일으키는지.
8. 가상 플레이어 창 닫기·일시정지가 신호 중단으로 이어지는지.

## 9. 구현 후 미확인 항목의 처리 (2026-12-08)

구현 결과 전체는 [Plan §10](Plan.md#10-구현-결과-2026-12-08)에 있다. 여기서는 §8 목록이 구현으로 어떻게 됐는지만 적는다. **Unity 에디터 실행 전이라 아래 어느 것도 실행으로 확인되지 않았다.**

| §8 번호 | 처리 |
|---|---|
| 1 의존 충돌 | 미확인 그대로 — 사용자가 Unity에서 패키지를 해석한 뒤 `packages-lock.json` 비교 |
| 2 Android SDK 연결 | 사용자 답변 「sdk는 연결되어잇을거고」(메인 세션 전달). 화면 확인은 테스트 절차 1 |
| 3 같은 PlayerId 위험의 실재 | 미확인 그대로 — 프로필 분리는 실재 여부와 관계없이 넣었다. 테스트에서 `MppmProfileSignedIn`의 `PlayerIdHash` 비교로 확인 |
| 4 `SetProfile` 존재 | **코드는 양쪽 다 대비** — `InitializationOptions.SetProfile`을 리플렉션으로 찾고, 없으면 초기화 직후 `SwitchProfile`(리플렉션). `IAuthenticationService.SwitchProfile` · `Profile`의 존재도 미확인. 실제 사용된 방법은 `MppmProfileApply`의 `Method=`로 판정 |
| 5 MPPM 플레이어 API | **코드는 양쪽 다 대비** — `CurrentPlayer.IsMainEditor`를 리플렉션으로 찾고, 없으면 명령줄 `-name`. MPPM이 `-name Player2` 형식으로 이름을 넘기는지도 미확인. 실제 판별 경로는 `MppmProfile`의 `Source=`로 판정 |
| 6 Firebase 공유 | 미확인 그대로 — 게스트 로그인만 쓰는 절차(D4) |
| 7 가상 플레이어 `dataPath` · 재임포트 | 미확인 그대로 — `MppmLogFile`의 `ProjectFolder=`(프로젝트 폴더 이름)와 실제 파일 위치로 판정 |
| 8 창 닫기·일시정지 → 신호 중단 | 미확인 그대로 — 15초 판정 로그 유무로 판정 |

§3의 「ZIP 보관 도구는 새 파일을 포함하지 않는다」는 구현으로 바뀌었다 — 에디터 상시 로그 폴더의 `RuntimeLog.<이름>.txt`를 `kind=editor_daily`로 수집한다. 진단 세션 경로(`_Logs/날짜/HH_MM_작업명/`)의 가상 플레이어 파일은 여전히 수집하지 않는다(알려진 한계 — Plan §10-5).

구현이 정한 이름 규칙: **UGS 프로필 이름 = MPPM 플레이어 이름 그대로**(예: `Player2`, 접두사 없음), 로그 파일 `RuntimeLog.Player2.txt`. `Player1`이나 이름 없음은 메인 에디터(기본 프로필, `RuntimeLog.txt`).
