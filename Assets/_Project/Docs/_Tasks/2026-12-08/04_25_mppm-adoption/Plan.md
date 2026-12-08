# Multiplayer Play Mode 도입 — 계획

> **현재 상태 (2026-12-08):** 단계 1~5 코드 구현 완료(미커밋) · 단계 6 문서 반영 완료 · **Unity 에디터에서의 컴파일·실행 확인과 사용자 테스트(§6)는 대기 중.** 구현 결과와 Plan과 달라진 점은 [§10](#10-구현-결과-2026-12-08)에 있다.

> ## ⚠️ 기존 로직 제거·비활성화 (WORKFLOW [4] 「기존 로직 제거 규칙」)
>
> **제거·비활성화하는 실행 로직: 없음.** 이번 변경은 모두 「추가」 또는 「에디터 가상 플레이어일 때만 갈라지는 분기」다. 메인 에디터와 빌드(Android)의 실행 경로는 그대로 남는다.
>
> 다만 아래 **설명 문장(주석·문서의 전제)** 은 사실이 아니게 되므로 교체한다. 실행 로직이 아니라서 비활성화(주석 보존) 대상은 아니며, 교체할 때 종전 전제를 한 줄로 남긴다(날짜 2026-12-08 + 이유).
>
> | 위치 | 종전 전제 | 바뀌는 이유 |
> |---|---|---|
> | `FileSink.cs` 112~116행 주석 | 「파일을 쓰는 프로세스는 항상 에디터 1개뿐이라 파일이 충돌할 수 없다」 | MPPM 가상 플레이어는 별도 프로세스라 에디터 프로세스가 여러 개가 된다 |
> | `RuntimeLogger.cs` 124~132행 주석과 `const string FileName = "RuntimeLog.txt"` | 「파일명은 항상 `RuntimeLog.txt` 하나다」 | 가상 플레이어는 `RuntimeLog.<PlayerN>.txt`를 쓴다(상수는 남기고 이름 결정 한 단계를 더한다) |
> | [LogRules](../../../LogRules.md) 머리 표 · §1.10 「파일 누적 관리 방침」 | 「하루에 파일 1개」, 「파일 작성 프로세스는 에디터(1개)」 | 위와 같음 |
> | [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 머리말 6행 | 「C 규칙은 검사기 형식에 없어 `규칙` 접두 없이 적는다」 | 검사기가 C 계열을 지원하게 된다 |

## 이 작업은 무엇이고 왜 하는가

멀티플레이 테스트를 빌드나 실제 기기 없이 에디터 하나로 하기 위해 Unity의 「Multiplayer Play Mode(MPPM)」를 들여온다. MPPM은 에디터 한 대에서 플레이어를 최대 4명(메인 에디터 1 + 가상 플레이어 3)까지 띄워 서로 대전시킬 수 있게 해 준다.

그대로 켜면 가상 플레이어들이 같은 UGS 계정(같은 플레이어 번호)으로 들어가서 둘 다 자기가 방장이라고 판단하는 등 대전이 꼬이고, 로그 파일도 하나를 두고 부딪쳐 한 사람 로그만 남는다. 그래서 **가상 플레이어마다 UGS 계정 저장 공간(「프로필」)을 따로 쓰게 하고, 로그 파일 이름도 플레이어마다 따로** 쓰게 한다. 메인 에디터와 실제 빌드는 지금과 똑같이 동작한다.

함께, 문서 검사 도구가 2026-12-07에 생긴 경기 화면 규칙 「C-1~C-7」을 정식 규칙으로 알아보게 고친다. 지금은 도구가 이 형식을 몰라 규칙 문서에 `규칙` 글자를 빼고 적어 두었고, 그래서 이 규칙들은 검사를 받지 못하고 있다.

조사 내용은 [Research](Research.md)에 있다.

---

## 1. 사용자 결정 (2026-12-08 「추천대로 진행해」)

| ID | 결정 |
|---|---|
| D1 | MPPM 패키지는 **2.0.2로 고정**한다 |
| D2 | UGS 프로필 분리: `InitializationOptions().SetProfile(이름)`을 **두 초기화 지점에서 같은 헬퍼**로 쓴다. 이미 초기화돼 있으면 바꾸지 않는다(멱등). **에디터 전용**(`#if UNITY_EDITOR`). **메인 에디터는 기존 기본 프로필 유지.** `SetProfile`이 Authentication 3.6.0에 있는지는 구현 시 확인하고, 없으면 `SwitchProfile` 방식으로 대신한다 |
| D3 | 「몇 번째 플레이어인가」는 **MPPM이 제공하는 API를 우선**(설치 후 확인), 없으면 명령줄 `-name`(`Player1`~`Player4`)으로 판별한다 |
| D4 | Firebase: 가상 플레이어는 **게스트 로그인만** 쓰는 절차로 운영한다. 분리 코드는 넣지 않고, 필요해지면 후속 작업 |
| D5 | 로그 파일 분리를 이번 범위에 포함한다. 가상 플레이어는 `RuntimeLog.<PlayerN>.txt`, 메인 에디터는 기존 `RuntimeLog.txt`. 주석 전제·LogRules §1.10을 갱신하고, ZIP 수집 도구가 새 파일을 포함하는지 확인한다 |
| D6 | EditorPrefs 강제 실패 플래그 4종은 **주의사항만 문서화**(코드 변경 없음) |
| D7 | 검사기는 **안 A** — 문서를 `**규칙 C-n. 제목**`으로 바꾸고 검사기 `RULE_ID`에 `C`, 목록 상속에 `C-`, 형식 통계에 `C`를 더한다 |
| D8 | 문서 곳곳의 맨 `C-n` 참조를 「규칙 C-n」으로 바꾸는 작업은 **이번에 하지 않는다** |

**사용자 사전 확인 요청:** 이 PC의 Unity 에디터에 Android SDK가 연결돼 있는가(Edit → Preferences → External Tools). Android 지원 모듈만 있고 SDK가 연결되지 않으면 MPPM 「Local Instances」 목록이 비고 오류가 난다(Research §1).

## 2. 근거 규칙

이번 작업은 게임 기능이 아니라 **테스트 환경·로그·문서 도구** 변경이라, 게임 규칙(GameSystemRules)에서 직접 근거가 되는 조항은 적다. [GameSystemRules 인덱스](../../../GameSystemRules.md)를 읽고 관련 원본을 확인한 결과는 다음과 같다.

| 수정 항목 | 근거 |
|---|---|
| UGS 프로필 분리(§3 단계 2~3) | [Network](../../../GameSystemRules/GameSystemRules_Network.md) 「🔴 최상위 원칙 — 플레이어는 자신이 Host 인지 Client 인지 알 수 없다」: Host/Client는 로비의 HostId와 자기 PlayerId 비교로 갈린다(Research §2-2). 같은 PlayerId면 이 역할 구분 자체가 무너져, 규칙대로 동작하는지 MPPM으로 검증할 수 없다. 게임 규칙 자체는 바꾸지 않는다 |
| 테스트 절차의 15초 판정 관찰(§6) | [Network](../../../GameSystemRules/GameSystemRules_Network.md) 규칙 1(이탈 시 승패 기록) · 규칙 2(인게임 이탈 처리), [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 「인게임 연결 상태 UI」 C-4 남은 쪽 결과 화면 — 기대 화면의 근거로만 쓴다 |
| 로그 파일 분리(§3 단계 4) | 게임 규칙 해당 없음. [LogRules](../../../LogRules.md) §1.10(에디터 파일 기록·파일 누적 관리 방침·ZIP 보관 도구), §1.6(PlayerId는 해시로) |
| 진단 로그(§5) | [WORKFLOW](../../../WORKFLOW.md) [4] 「테스트 항목 진단 로그 규칙」, [LogRules](../../../LogRules.md) §1.2·§1.4·§1.6·§1.14 |
| 검사기 C 계열 지원(§3 단계 5~6) | 게임 규칙 해당 없음. [WORKFLOW](../../../WORKFLOW.md) [11] 「검사 범위」·「규칙 정의와 참조 형식」(기존 식별자·번호를 재배열하지 않는다). MatchFlowUI C 규칙은 **ID·번호·본문을 바꾸지 않고** 정의 줄의 형식만 바꾼다 |
| 강제 실패 플래그 주의사항(§6) | 게임 규칙 해당 없음. 코드 주석 사실(`ForcedAcceptSendFailure.cs` 80행 — EditorPrefs는 PC 전체 공유) |

## 3. 구현 단계

**순서가 중요하다.** 패키지 설치는 Unity 에디터에서만 해석되므로 단계 1에서 사용자 확인을 받은 뒤 코드 단계로 넘어간다.

### 단계 0 — 사용자 사전 확인
- 에디터의 Android SDK 연결 여부(§1 사전 확인 요청).

### 단계 1 — 패키지 추가 (game-programmer → 사용자)
1. `Packages/manifest.json`에 `"com.unity.multiplayer.playmode": "2.0.2"` 한 줄을 추가한다(D1).
2. **사용자가 Unity를 열어** 패키지 해석을 마친다. Package Manager에 MPPM 2.0.2가 보이고 콘솔에 컴파일 오류가 없어야 한다.
3. `Packages/packages-lock.json`의 변경분을 비교한다(읽기 전용 `git diff`). **기존 패키지(NGO 2.9.2, transport, services.multiplayer 2.0.0, authentication 3.6.0, core 1.16.0)의 버전이 바뀌었으면 멈추고 사용자에게 보고**한다. MPPM과 그 신규 의존만 추가됐으면 진행한다.
4. 설치된 패키지에서 확인할 것: (a) 현재 플레이어 식별 API의 실제 이름·형태(D3), (b) Authentication 3.6.0의 `InitializationOptions` 확장 `SetProfile` 존재(D2). 결과를 구현 보고에 적는다.

### 단계 2 — 프로필 결정 헬퍼 (game-programmer)
- 새 파일 1개, 위치 `Assets/_Project/Scripts/Infrastructure/Auth/`(UGS 인증과 같은 영역 — 이름은 구현 시 정하되 역할은 「MPPM 플레이어 프로필 결정」).
- 하는 일:
  1. 에디터가 아니면 아무것도 하지 않는다(`#if UNITY_EDITOR` 밖에서는 「프로필 없음」 반환).
  2. 메인 에디터면 「프로필 없음」 — 기존 기본 프로필 유지(D2).
  3. 가상 플레이어면 플레이어 이름(`Player2` 등)을 프로필 이름으로 돌려준다. 판별은 MPPM API 우선, 없으면 명령줄 `-name`(D3). UGS 프로필 이름 제약(영숫자·`-`·`_`, 30자 이내 — Research §2-2)을 만족하는지 확인하고, 만족하지 않으면 적용하지 않고 경고 로그를 남긴다.
  4. 결정 결과를 프로세스당 한 번만 계산해 두 초기화 지점이 같은 값을 쓰게 한다.
- 같은 헬퍼가 로그 파일 이름(단계 4)에도 플레이어 이름을 제공한다 — 판별 로직을 둘로 두지 않는다. 단, 로그 쪽은 `Infrastructure/Debug`의 `RuntimeLogger`에서 쓰므로 의존 방향(Domain → … → Infrastructure)을 어기지 않는 위치인지 구현 시 확인한다.
- 주석은 CLAUDE.md 규칙 8 수준으로 「왜 가상 플레이어만 나누는가」(Research §2-2)를 적는다.

### 단계 3 — UGS 초기화 두 곳 (game-programmer)
- `UgsAuthenticationService.cs` 31행 `UnityServices.InitializeAsync()`와 `UnityServicesInitializer.cs` 84행 `UnityServices.InitializeAsync()`를, 헬퍼가 프로필을 돌려줄 때만 `InitializationOptions().SetProfile(프로필)`을 넘기는 호출로 바꾼다. 프로필이 없으면 **지금과 똑같이 옵션 없이** 호출한다.
- **멱등:** 이미 초기화돼 있으면(`UnityServicesInitializer`의 기존 건너뛰기 분기 포함) 프로필을 바꾸지 않고, 그 사실을 로그로 남긴다.
- `SetProfile`이 없으면 대안(D2): 초기화 후 **로그아웃 상태에서** `AuthenticationService.Instance.SwitchProfile(프로필)`을 호출한다(로그인 상태에서는 호출할 수 없다 — Research §2-2). 대안을 쓰면 호출 시점이 로그인 흐름(`LoginUseCase` UGS 연결)과 어떻게 맞물리는지 구현 보고에 적는다.

### 단계 4 — 로그 파일 분리 (game-programmer)
- `RuntimeLogger.BeginSession`의 파일 이름 결정: 메인 에디터는 `RuntimeLog.txt`(불변), 가상 플레이어는 `RuntimeLog.<PlayerN>.txt`(예: `RuntimeLog.Player2.txt`). 같은 날짜 폴더 `_Logs/_editor/yyyy-MM-dd/`에 둔다. 여는 방식(`FileMode.Append`·`FileShare.Read`)은 바꾸지 않는다 — 파일이 갈라지면 충돌이 없다.
- `FileSink.cs`·`RuntimeLogger.cs`의 「에디터 1개 프로세스」 전제 주석을 교체한다(최상단 표).
- 파일을 연 직후 어느 파일을 열었는지 로그 한 줄을 남긴다(§5).
- **ZIP 보관 도구 `Assets/Editor/Tools/LogArchiveZip.cs`:** 조사 결과 현재는 `RuntimeLog.txt` 정확한 이름 하나만 수집하므로(Research §3) **새 파일을 포함하지 않는다.** 에디터 상시 로그 수집(756행)이 같은 날짜 폴더의 `RuntimeLog.Player*.txt`도 고르게 고친다. 진단 세션 로그 경로(749행)는 현재 `FileSink` 외 호출자가 없어(Research §3) 바꾸지 않는다. 안내 문자열(518~519행)과 머리 주석(31행)도 맞춘다.
  - ⚠️ D5는 「포함하는지 확인」까지만 적었다. 확인 결과가 「미포함」이므로 도구 수정이 필요하다 — **이 Plan 승인을 도구 수정 승인으로 보아도 되는지 사용자 확인**이 필요하다(§7 확인 요청 1).
- `.gitignore`는 바꾸지 않는다 — 이미 `_Logs/_editor/` 전체와 `_Logs/**/RuntimeLog*.txt`를 제외한다(Research §3).

### 단계 5 — 문서 검사기 (game-programmer)
- `Tools/check_docs.py`
  - 823행 `RULE_ID`의 `[MDL]-\d+` → `[MDLC]-\d+`.
  - 약 997행 목록 접두사 상속 튜플에 `"C-"` 추가.
  - 1252행 형식별 통계 키에 `'C'` 추가.
  - 44~46행 docstring의 「M/D/L」을 「M/D/L/C」로.
- **맨 `C-n` 전역 검사는 넣지 않는다**(Research §6-3, D8).
- `Tools/tests/test_check_docs.py`에 C 계열 회귀 테스트를 더한다: `**규칙 C-1. 제목**` 정의 등록, `규칙 C-1`·`규칙 C-1~C-3` 참조 확인, 없는 `규칙 C-9` 참조 오류, 맨 `C-1`은 검사하지 않음. 기존 27개 + 새 테스트 모두 통과해야 한다.

### 단계 6 — 문서 (document-manager)
구현 직후 반영(검사기가 C 계열을 알아야 0건이 되므로 단계 5와 같은 회차):
1. [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 「인게임 연결 상태 UI」 정의 7줄(53·59·67·71·75·81·85행): `**C-n. 제목**` → `**규칙 C-n. 제목**`. ID·제목·본문은 그대로.
2. 같은 문서 머리말 6행 「C 규칙은 … `규칙` 접두 없이 적는다」 → 검사기가 C 계열을 지원한다는 현재 상태로 교체(날짜 조각 1개).
3. [WORKFLOW](../../../WORKFLOW.md) [11] 「검사 범위」 370행 「숫자·소번호·M/D/L·R 계열·NET-/U-*」 → C 추가.
4. document-manager 메모리(`.claude/agent-memory/document-manager/MEMORY.md`) 3행 항목 (3)의 「C-n은 검사기가 지원하지 않는다」 상태 도장을 그 자리에서 고친다(공용 메모리 B-5).
5. [LogRules](../../../LogRules.md) 머리 표와 §1.10(에디터 파일 기록 · 「자동 기록과 정리 범위 요약」 Editor 행 · 「파일 누적 관리 방침」 표와 「왜 역할별 파일이 아닌가」 근거 · ZIP 도구 2번 항목의 수집 대상): 메인은 `RuntimeLog.txt`, MPPM 가상 플레이어는 `RuntimeLog.<PlayerN>.txt`. 파일을 나누는 기준은 역할(Host/Client)이 아니라 **프로세스(플레이어)** 라는 점을 적는다. 종전 원문은 [LogHistory](../../../LogHistory.md)에 보존한다(LogRules 머리말 「갱신」 조건).
- 체크: `python Tools/check_docs.py` 0건, 형식별 정의에 `'C': 7`.

테스트 통과 후 [11] 반영 때 검토할 문서(이번 승인 범위 밖 — 그때 따로 확인): PROJECT_STATUS(테스트 환경 현황), MPPM 사용 절차를 어느 상시 문서에 둘지(강제 실패 플래그 주의사항 포함 — D6).

## 4. 수정 파일

| 파일 | 변경 | 담당 | 단계 |
|---|---|---|---|
| `Packages/manifest.json` | MPPM 2.0.2 한 줄 추가 | game-programmer | 1 |
| `Packages/packages-lock.json` | Unity가 자동 갱신(직접 편집 안 함) | 사용자(Unity) | 1 |
| `Assets/_Project/Scripts/Infrastructure/Auth/`(새 헬퍼 1개 + `.meta`는 Unity가 생성) | 플레이어 판별·프로필 결정 | game-programmer | 2 |
| `Assets/_Project/Scripts/Infrastructure/Auth/UgsAuthenticationService.cs` | 초기화 옵션 전달 | game-programmer | 3 |
| `Assets/_Project/Scripts/Infrastructure/Network/UnityServicesInitializer.cs` | 초기화 옵션 전달 · 건너뛰기 분기 로그 | game-programmer | 3 |
| `Assets/_Project/Scripts/Infrastructure/Debug/RuntimeLogger.cs` | 파일 이름 결정 · 주석 전제 | game-programmer | 4 |
| `Assets/_Project/Scripts/Infrastructure/Debug/FileSink.cs` | 주석 전제 · 열린 파일 로그 | game-programmer | 4 |
| `Assets/Editor/Tools/LogArchiveZip.cs` | 가상 플레이어 파일 수집(§7 확인 요청 1) | game-programmer | 4 |
| `Tools/check_docs.py` | C 계열 지원 | game-programmer | 5 |
| `Tools/tests/test_check_docs.py` | C 계열 회귀 테스트 | game-programmer | 5 |
| `Assets/_Project/Docs/GameSystemRules/GameSystemRules_MatchFlowUI.md` | 정의 7줄 형식 · 머리말 | document-manager | 6 |
| `Assets/_Project/Docs/WORKFLOW.md` | [11] 지원 형식 | document-manager | 6 |
| `Assets/_Project/Docs/LogRules.md` (+ `LogHistory.md` 원문 보존) | §1.10 파일 이름 | document-manager | 6 |
| `.claude/agent-memory/document-manager/MEMORY.md` | 3행 상태 도장 | document-manager | 6 |

바꾸지 않는 것: `.gitignore`, `LobbyManager.cs`(Host 판정 로직), `LoginUseCase.cs`, Firebase 코드(D4), 강제 실패 플래그 코드(D6), 빌드 설정, 맨 `C-n` 참조(D8).

## 5. 테스트 항목 ↔ 진단 로그

WORKFLOW [4] 「테스트 항목 진단 로그 규칙」에 따라 테스트 항목마다 로그로 판정할 수 있게 한다. 모든 새 로그는 `GameLog` 경유(LogRules §1.14), `key=value`(§1.4), 상태가 바뀌는 시점에 한 번만(§1.14 금지 8). PlayerId는 반드시 `GameLog.HashId(...)`로 해시해 넣는다(§1.6). 회차 구분용으로 `Diag=mppm-adoption, DiagRev=1`을 붙인다. **존속 제안: `개발`**(테스트 후 유지·삭제는 사용자가 정한다). 로그 이름은 제안이며 실제 이름은 구현 보고가 원본이다.

| 테스트 항목 | 로그 이름(카테고리 · 이벤트) | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| 패키지 설치 | 로그 없음 — Package Manager 화면·콘솔 컴파일 오류 0·lock diff로 판정 | — | 로그로 판정할 수 없다: 패키지 해석은 게임 실행 전 에디터 동작이다 |
| 플레이어 판별 · 프로필 결정 | `[Auth/<헬퍼>] MppmProfile` | 프로필을 처음 결정할 때(프로세스당 1회) | 메인: `Player=Main, Profile=Default, Source=…` / 가상: `Player=Player2, Profile=Player2, Source=MppmApi` 또는 `Source=CommandLine` |
| 프로필 적용(두 초기화 지점) | `[Auth/UgsAuthenticationService] MppmProfileApply` · `[Network/UnityServicesInitializer] MppmProfileApply` | 각 초기화 호출 직전 | 처음 초기화: `Result=Applied`(가상) 또는 `Result=Default`(메인). 이미 초기화: `Result=AlreadyInitialized, Changed=False` |
| 각자 다른 계정 | `[Auth/<헬퍼>] MppmProfileSignedIn` | UGS 로그인 완료 시 | `Player=Player2, Profile=Player2, PlayerIdHash=<해시>` — **메인과 가상의 `PlayerIdHash`가 서로 다름** |
| 한쪽만 Host | 기존 `[Network/LobbyManager] CreateOrJoin 완료`(`HostId=` 해시, `IsHost=`)를 재사용. 커스텀 방 만들기·참가 경로에 같은 정보 로그가 없으면 `MppmLobbyRole`(`Player=, PlayerIdHash=, HostIdHash=, IsHost=`)을 추가 | 방 생성·참가 완료 시 | 방장 쪽만 `IsHost=True`, 참가 쪽 `IsHost=False`. 참가 쪽 `HostIdHash` ≠ 자기 `PlayerIdHash` |
| 로그 파일 2개 생성 | `[Debug/FileSink] MppmLogFile` | 파일을 연 직후 | 메인 `File=RuntimeLog.txt`, 가상 `File=RuntimeLog.Player2.txt`, `Opened=True`. 파일을 열지 못하면 이 줄은 파일에 남지 않으므로 **콘솔 경고 `[FileSink] 로그 세션 시작 실패`가 없는지**도 함께 본다 |
| 경기 진행 | 기존 경기 시작·역할 로그(`Role=`) | 기존 시점 | 메인·가상 로그 각각에 서로 다른 `Role`이 한 번씩 |
| 가상 플레이어 창 닫기 → 남은 쪽 15초 판정 | 기존 인게임 이탈 판정 로그(Network 규칙 2 구현 로그 — 이름은 구현 보고에서 확인) | 판정 시점 | 남은 쪽 로그에 상대 신호 끊김 후 약 15초에 「상대 이탈 → 승리」 판정 1회. 창 닫기가 신호 끊김으로 이어지지 않으면 판정 로그가 없다(Research §5 추정) |

## 6. 사용자 테스트 절차

로그 작업명: **`mppm-adoption`** (ZIP 보관 시 같은 이름 사용).

1. **Android SDK 확인** — Edit → Preferences → External Tools에서 Android SDK 경로가 연결돼 있는지 본다.
2. **패키지 설치 확인** — Window → Package Manager에 Multiplayer Play Mode 2.0.2, 콘솔에 오류 없음.
3. **가상 플레이어 1명 활성화** — Window → Multiplayer → Multiplayer Play Mode 창에서 Player 2만 켜고 창이 뜰 때까지 기다린다.
4. **강제 실패 플래그 확인** — `Hexiege/Debug/Failure/현재 설정 확인` 메뉴로 강제 실패 4종(수락 전송·맵 전송·맵 준비·투영)이 모두 꺼져 있는지 확인한다. ⚠️ 이 플래그는 PC 전체가 공유하므로, 켜 두면 메인·가상 중 **먼저 그 지점에 닿은 쪽이 가져간다**(D6).
5. 메인 에디터에서 Login 씬으로 Play.
6. **메인·가상 모두 게스트 로그인** — 가상 플레이어에서는 이메일 로그인을 쓰지 않는다(D4). 게스트 로그아웃도 이번 테스트에서는 하지 않는다.
7. **커스텀 방** — 한쪽이 방을 만들고 다른 쪽이 참가한다.
8. **계정·Host 확인** — 로그에서 `MppmProfileSignedIn`의 `PlayerIdHash`가 서로 다르고, Host 판정이 한쪽만 `IsHost=True`인지 본다(§5).
9. **경기 진행** — 몇 분 정상 플레이.
10. **가상 플레이어 창 닫기** — 경기 중 가상 플레이어 창을 닫고, 메인 쪽에서 약 15초 뒤 승리 판정·남은 쪽 결과 화면(MatchFlowUI C-4)이 뜨는지 관찰한다.
11. **로그 파일 확인** — `Assets/_Project/Docs/_Logs/_editor/<오늘>/`에 `RuntimeLog.txt`와 `RuntimeLog.Player2.txt` 두 파일이 있고, 각각 자기 플레이어의 `MppmLogFile` 줄이 있는지 본다.
12. (선택) ZIP 도구로 `mppm-adoption` 보관본을 만들어 두 파일이 모두 들어갔는지 확인한다.

## 7. 위험 · 미확인

| 항목 | 내용 | 대응 |
|---|---|---|
| 확인 요청 1 | D5는 ZIP 도구 「포함 확인」까지였고, 확인 결과 미포함이라 도구 수정이 필요하다 | **해소(2026-12-08)** — 메인 세션이 이 Plan 승인(사용자 「추천대로 진행해」 · 「플랜과 도구수정 모두 진행해」) 범위로 도구 수정을 진행, 구현됨(§10-1). *(종전: 「Plan 승인 시 이 수정도 승인하는지 사용자 확인」)* |
| 의존 충돌 | MPPM 의존이 기존 패키지 버전을 올릴 수 있다(미확인) | 단계 1-3 lock diff에서 기존 버전 변화 시 중단·보고 |
| Android SDK 미연결 | Local Instances 빈 목록·`ArgumentNullException`(issuetracker) | 단계 0 사용자 확인 |
| `SetProfile` 부재 | Authentication 3.6.0에 없을 수 있다(미확인) | `SwitchProfile` 대안(로그아웃 상태 필요) |
| MPPM 플레이어 식별 API | 이름·형태 미확인 | 없으면 명령줄 `-name`(D3) |
| 위험의 실재 | 가상 플레이어가 실제로 같은 PlayerId를 받는지는 추정이다 | 프로필 분리는 실재 여부와 관계없이 무해(메인 불변). 테스트에서 해시 비교로 확인 |
| Firebase 공유 | 데스크톱 Firebase 로그인 상태 공유 여부 미확인 | 게스트 로그인만 사용(D4). 문제 시 후속 작업 |
| `Assets` 쓰기 재임포트 | 가상 플레이어의 로그 쓰기가 메인 에디터 재임포트를 일으킬 수 있다(추정) | 테스트 중 메인 에디터의 반복 임포트 여부 관찰. 확인되면 보고 후 별도 결정 |
| 가상 플레이어 `dataPath` | 메인 프로젝트의 같은 실제 폴더로 이어지는지 미확인 | 단계 11에서 실제 파일 위치로 확인 |
| 창 닫기·일시정지 | 신호 중단으로 이어지는지 미확인 | 15초 판정 로그 유무로 판정 |
| 강제 실패 플래그 | PC 공용이라 어느 플레이어가 소비할지 정해지지 않는다(추정) | 절차 4의 주의사항(D6) |
| 검사기 | C 계열 추가로 기존 검사 결과가 바뀔 수 있다 | 사전 조사 시뮬레이션: 새 오류 0·참조 492 불변·테스트 27 통과. 구현 후 재실행으로 확인 |

## 8. 한계 — 실제 기기 테스트로 남는 것

MPPM은 같은 PC·같은 인터넷에서 돌기 때문에 아래는 이번 도입으로 대신할 수 없다(Research §5). 이 항목들은 기존처럼 실기 테스트를 유지한다.

- 자기 인터넷 확인 실패 경로(C-2 덮개 대상 중 인터넷 확인 실패 쪽)
- 와이파이 끊김·전환
- 실제 앱 백그라운드와 13초 규칙(C-3, Network 규칙 2 확정 G)
- 왕복 지연 800ms 이상에서의 C-7 띠
- Google 로그인(Android 전용 경로)과 Firebase 계정별 동작(D4)
- Android 빌드 고유 동작(기기 로그 보관 등)

## 9. 하지 않는 것

- 맨 `C-n` 참조를 「규칙 C-n」으로 바꾸기(D8), 맨 `C-n` 전역 검사.
- Firebase 분리 코드(D4), 강제 실패 플래그 코드 수정(D6).
- Host 판정·로비 로직 변경 — 프로필 분리로 같은 PlayerId가 생기지 않게 할 뿐 판정식은 그대로 둔다.
- 가상 플레이어 2~3명 동시 사용 검증 — 이번 테스트는 가상 1명. 코드는 `Player2`~`Player4` 이름을 모두 처리하되 실행 확인은 1명만 한다.

## 10. 구현 결과 (2026-12-08)

> 근거: 메인 세션이 전달한 구현 요약 + 이 문서 작성 중 `git diff`(읽기 전용)로 코드 확인. Unity 에디터에서의 컴파일·실행은 아직 하지 않았다 — 아래 「구현됨」은 코드가 작성됐다는 뜻이지 동작이 확인됐다는 뜻이 아니다.

### 10-1. 단계별 상태

| 단계 | 상태 | 내용 |
|---|---|---|
| 0 사용자 사전 확인 | 사용자 답변 — 「sdk는 연결되어잇을거고」(메인 세션 전달, 실제 화면 확인은 테스트 절차 1에서) | Android SDK 연결 |
| 1 패키지 | 구현됨 — `Packages/manifest.json`에 `"com.unity.multiplayer.playmode": "2.0.2"`. **Unity 패키지 해석·`packages-lock.json` 비교는 사용자 Unity 실행 대기** | D1 |
| 2 프로필 헬퍼 | 구현됨 — 새 파일 `Assets/_Project/Scripts/Infrastructure/Auth/MppmPlayerProfile.cs`(에디터 전용) | 아래 10-2 |
| 3 UGS 초기화 두 곳 | 구현됨 — `UgsAuthenticationService.cs` · `UnityServicesInitializer.cs`가 같은 헬퍼를 호출 | D2 |
| 4 로그 파일 분리 | 구현됨 — `RuntimeLogger.cs`(이름 결정) · `FileSink.cs`(주석 전제 교체·열린 파일 로그) · `LogArchiveZip.cs`(가상 플레이어 파일 수집) | D5, §7 확인 요청 1은 사용자 「플랜과 도구수정 모두 진행해」로 진행(메인 세션 전달) |
| 5 문서 검사기 | 구현됨 — `RULE_ID`에 `C`, 목록 상속에 `"C-"`, 형식별 통계에 `'C'`, docstring. 맨 `C-n`은 검사하지 않는다. 회귀 테스트 31개 통과(기존 27 + C 계열 4) | D7 · D8 |
| 6 문서 | 완료 — MatchFlowUI 정의 7줄·머리말, WORKFLOW [11], LogRules 머리 표·§1.10(+ LogHistory 원문 보존), document-manager 메모리. `check_docs` 형식별 정의 `'C': 7` | 아래 10-4 |

### 10-2. 구현이 정한 것 (Plan이 「구현 시 정함」으로 남겼던 항목)

- **플레이어 판별 순서:** ① MPPM API — `CurrentPlayer.IsMainEditor`를 **리플렉션**으로 찾아 읽는다(패키지가 없거나 이름이 다르면 다음 단계) → ② 명령줄 `-name` 인자 → ③ 둘 다 없으면 메인 에디터로 본다. `Player1` 또는 인자 없음 = 메인(기본 프로필, `RuntimeLog.txt`).
- **프로필 이름 = 플레이어 이름 그대로**(예: `Player2`). 접두사(`mppm-` 등)를 붙이지 않는다. 이름이 UGS 프로필 규칙(영숫자·`-`·`_` 1~30자)에 맞지 않으면 적용하지 않는다.
- **적용 방법:** `InitializationOptions.SetProfile`을 리플렉션으로 찾아 쓰고, 없으면 기본 초기화 직후 로그인 전에 `SwitchProfile`(리플렉션)로 바꾼다. 이미 초기화됐거나 초기화 중이면 바꾸지 않고 `Result=Skipped`로 남긴다(멱등).
- **빌드(Android)는 종전과 동일**하다 — 판별·프로필·파일 이름 분기는 모두 에디터 전용이다.
- **진단 로그**(`Diag=mppm-adoption, DiagRev=1`, 존속 `개발`): `MppmProfile`(판별 결과·`Source`), `MppmProfileApply`(`Site`·`Result`=Applied/Default/Skipped/Failed·`Method`), `MppmProfileSignedIn`(`PlayerIdHash`·`SdkProfile`), `MppmLobbyRole`(`Path`=Create/JoinByCode·`IsHost`·`HostIdHash`), `MppmLogFile`(`File`·`Opened`·`Path`·`ProjectFolder`). §5의 로그 이름 표는 제안이었고 이 목록이 구현 원본이다.

### 10-3. Plan §4 목록 밖에서 수정한 파일 2개와 이유

| 파일 | 변경 | 이유 |
|---|---|---|
| `Assets/_Project/Scripts/Infrastructure/Debug/LogSessionOwner.cs` | sink 등록 직후 `ReportSessionFile()` 호출 한 줄(+ 종전 전제 주석 교체) | `BeginSession` 안에서 남긴 로그는 sink가 아직 등록되기 전이라 파일에 들어가지 않는다. 「어느 파일을 열었는가」(`MppmLogFile`) 줄이 그 파일 안에 남게 하려면 등록 직후 불러야 한다 |
| `Assets/_Project/Scripts/Infrastructure/Network/LobbyManager.cs` | 커스텀 방 생성·코드 참가 직후 `MppmLobbyRole` 진단 로그 한 줄 | §5 「한쪽만 Host」 행의 조건부 항목 — 기존 「Lobby 생성 완료」·「Lobby 참가 완료 (코드)」 로그에 `HostId`·`IsHost`가 없었다. **Host 판정식(`IsHost`)은 바꾸지 않고 읽기만 한다**(§9) |

§4 「바꾸지 않는 것」의 `LobbyManager.cs(Host 판정 로직)`은 지켜졌다 — 바뀐 것은 진단 로그 추가뿐이다.

### 10-4. 확인하지 못한 것 (Unity 컴파일·실행 전)

이 PC(클라우드 세션)에서는 Unity를 돌릴 수 없어 아래는 **코드만 작성됐고 존재·동작이 확인되지 않았다.** 모두 리플렉션으로 찾으므로 없으면 다음 방법으로 넘어가거나 적용하지 않고 로그를 남긴다.

1. `InitializationOptions.SetProfile` 확장 메서드가 Authentication 3.6.0에 있는가.
2. `IAuthenticationService.SwitchProfile` · `Profile`이 있는가.
3. MPPM 2.0.2의 `CurrentPlayer.IsMainEditor`가 이 이름·형태로 있는가.
4. MPPM이 가상 플레이어에 명령줄 `-name Player2` 형식으로 이름을 넘기는가.
5. Research §8의 나머지(의존 충돌, 같은 PlayerId 위험의 실재, Firebase 공유, 가상 플레이어 `dataPath`·재임포트, 창 닫기→신호 중단).

→ 사용자 테스트(§6) 로그의 `MppmProfile`(`Source=`) · `MppmProfileApply`(`Method=`·`Result=`) · `MppmProfileSignedIn` · `MppmLogFile`(`ProjectFolder=`)로 판정한다.

### 10-5. 알려진 한계

- **ZIP 도구는 에디터 상시 로그 폴더(`_Logs/_editor/날짜/`)의 가상 플레이어 파일만 수집한다** — `RuntimeLog.<이름>.txt`(정규식 `^RuntimeLog\.[A-Za-z0-9_-]{1,30}\.txt$`)를 `kind=editor_daily`로 담는다. 진단 세션 경로(`_Logs/날짜/HH_MM_작업명/`)에 생기는 가상 플레이어 파일은 **수집 대상이 아니다**(그 경로는 종전처럼 `RuntimeLog.txt` 정확한 이름만). 현재 진단 세션 경로의 호출자가 `FileSink` 외에 없어(Research §3) 이번 범위에서 고치지 않았다. LogRules §1.10에 같은 내용을 적었다.
- 가상 플레이어 2~3명 동시 실행은 검증 범위 밖이다(§9).

### 10-6. 남은 일

- **사용자:** Unity를 열어 패키지 해석·컴파일 오류 0 확인 → `packages-lock.json` 변경분 확인(기존 패키지 버전 변동 시 중단) → §6 테스트 절차.
- 테스트 통과 후 [11] 반영 때: 진단 로그 존속 결정, MPPM 사용 절차와 강제 실패 플래그 주의사항(D6)을 어느 상시 문서에 둘지(§3 단계 6 끝 문단).
