# Plan — 랜덤 매칭의 접속 시간과 로딩 시간을 따로 재기

## 제거(비활성화)되는 기존 로직

**없음.** 접속 30초 제한은 그대로 두고, 그 뒤의 로딩 시간을 따로 잰다.

---

## 이 문서는 무엇인가

랜덤 매칭에서 상대의 로딩이 길다는 이유로 경기가 취소되지 않게 하는 계획입니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

지금은 참가한 쪽이 「접속」과 「방장의 로딩 기다리기」를 합쳐 30초만 기다립니다. 앞으로는 둘을 따로 잽니다.

1. **접속:** 지금처럼 30초. 상대가 오지 않으면 전과 같이 로비로 돌아갑니다.
2. **로딩:** 접속과 맵 확인이 끝나면 그때부터 새로 60초. 방장의 로딩이 30초를 조금 넘어도 경기가 시작됩니다.

60초도 넘으면 지금과 같은 안내를 보고 로비로 돌아갑니다. 화면과 문구는 바뀌지 않습니다.

**현재 상태 (2026-12-25 KST):** 코드 구현, 에디터 컴파일, 폰(Note10 개발 빌드)과 에디터의 실기 시험까지 끝났다. 5절의 여섯 항목이 모두 PASS다. 결과와 한계는 7절에 있다.

**사용자 결정 (2026-12-25 KST):** 「1번, 따로 재기」, 「문서 쓰고 로딩 60초로 고쳐줘」. 접속 30초는 유지하고 로딩 60초를 따로 둔다.

**범위:** 처음에는 문서, 코드, Unity 컴파일까지였고, 이어서 폰 개발 빌드로 실기 시험을 했다.

---

## 1. 바꾸는 파일

| # | 파일 | 바꾸는 것 | 근거 규칙 |
|---|---|---|---|
| 1 | `Assets/_Project/Scripts/Infrastructure/Network/NetworkGameManager.cs` | 로딩 60초 값, 로딩 구간으로 바꾸는 메서드, 만료 사유 구분 | [MatchFlow](../../../GameSystemRules/GameSystemRules_MatchFlow.md#매칭-성립-후-최초-접속-준비-상한) 「매칭 성립 후 최초 접속 준비 상한」, [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md#무작위-맵-준비-실패-ui) 규칙 M-2 |
| 2 | `Assets/_Project/Scripts/Infrastructure/Network/NetworkMapTransfer.cs` | 최초 경기의 성공 응답을 보낼 때 위 메서드 부르기 | 위 MatchFlow 절, 같은 문서 규칙 16 |
| 3 | `Assets/_Project/Docs/GameSystemRules/GameSystemRules_MatchFlow.md` | 위 절을 새 동작에 맞게 고침 | 사용자 결정(2026-12-25) |

## 2. 수정 내용

### 2-1. 두 구간

| 구간 | 시작 | 끝 | 제한 |
|---|---|---|---|
| 접속 (Host, Client) | 매칭 성사 | Host: 씬 로딩 시작. Client: 맵 확인 성공 응답 | 30초 |
| 로딩 (Client만) | 맵 확인 성공 응답 | 자기 기기의 Game 씬 로딩 시작 | 60초 |

Client가 기다리는 시간은 가장 길어도 접속 30초와 로딩 60초를 더한 만큼이다.

### 2-2. 동작

- Client가 성공 응답을 보내는 순간 `NetworkMapTransfer`가 `NetworkGameManager`의 새 메서드를 부른다. 매니저를 찾는 방식은 실패 통보가 `NotifyMapFailureFromHost`를 부를 때와 같다.
- **부르는 조건:** 최초 경기(`MapTransferRoundKind.First`)이고 프로브가 아닐 때.
- **마감을 바꾸는 조건:** 진행 중인 랜덤 준비가 있고, Client이고, 아직 만료되지 않았을 때. 만료 검사를 먼저 하므로 이미 끝난 준비를 되살리지 않는다.
- 마감 시각을 「지금 + 60초」로 바꾼다. **한 회차에 한 번만** 바꾸므로, 재전송으로 응답을 두 번 보내도 다시 늘어나지 않는다.
- 60초를 넘기면 기존 실패 처리를 그대로 탄다(로딩 끄기, M-2 안내, 로비 복귀). 로그 사유만 `LoadingDeadline`으로 적어 접속 만료 `PreparationDeadline`과 구분한다.
- 로딩 구간이 시작되면 Client가 `Event=LoadingWaitBegin` 로그를 한 줄 남긴다. 처음 계획에는 없었고, 시험을 로그로 확인하려고 구현하면서 넣었다.
- 이때 Host는 기존 「경기 시작 전 상대 이탈」 처리로 로비에 돌아간다.

### 2-3. 60초인 까닭

값은 사용자가 정했다. 전송 계층의 끊김 제한도 60초라, Host 앱이 완전히 멈추면 그 무렵 연결도 끊긴다. 그래서 더 길게 잡아도 얻는 것이 없다.

### 2-4. 다른 버전과의 호환

새 RPC, RPC 인자, 동기화 데이터가 없다. `GameProtocolVersion`은 2 그대로다.

## 3. 바꾸지 않는 것

- Host의 30초
- 맵 응답 대기 10초와 재전송 뒤 10초
- 씬 전환 뒤, 연결된 채 느린 Client를 Host가 제한 없이 기다리는 것
- 화면과 안내 문구
- 커스텀 게임(준비 회차가 없다)과 재경기

## 4. 위험과 확인할 점

| 항목 | 내용 |
|---|---|
| 더 오래 기다림 | 맵 확인 뒤 Host가 응답 없이 멈추면 Client는 전보다 오래 로딩 화면을 본다. 연결이 끊긴 것을 알면 60초 전이라도 바로 돌아간다 |
| 60초 무렵의 사유 | 전송 계층 제한도 60초라 연결 끊김이 먼저 잡힐 수 있다. 그때 사유는 `PeerDisconnected`이고 화면은 같다 |
| 60초를 넘는 로딩 | 여전히 취소된다 |
| 접속 30초가 끝나기 직전의 성공 응답 | Host는 성공으로 받고 Client는 `PreparationDeadline`으로 끝날 수 있다. 이때 Host는 기존 「경기 시작 전 상대 이탈」 처리로 로비에 돌아간다. 이번에 생긴 것이 아니라 전부터 있던 경계다 |

## 5. 시험 항목 ↔ 로그

**여섯 항목 모두 PASS다(2026-12-25 KST).** 회차별 기록은 [7-1](#7-1-실기-시험-2026-12-25-kst)에 있다. 로그는 개발 빌드나 에디터에서 본다. 이번에 새로 생긴 로그는 다음과 같고, 나머지는 이미 있던 것이다.

- **로딩 대기 시작:** Client 「랜덤 최초 경기 로딩 대기 시작」, `Event=LoadingWaitBegin, LimitSec=60, ConnectElapsedSec=…`. `ConnectElapsedSec`는 매칭 성사부터 맵 확인까지 걸린 초다. 랜덤 최초 경기의 Client에서 한 회차에 1줄 나오고, Host, 커스텀 게임, 재경기에서는 나오지 않는다.
- **로딩 만료 사유:** 「랜덤 최초 경기 준비 실패」의 `Reason=LoadingDeadline`.
- **전달 실패 경고:** Client 「NetworkGameManager 를 찾지 못해 로딩 대기 시작을 전달하지 못했다」. 정상이면 0건이다.

| # | 시험 항목 | 볼 로그 | 정상 값 | 결과 |
|---|---|---|---|---|
| 1 | Unity 컴파일 | 컴파일 로그 | `error CS` 0건 | PASS (2026-12-25 21:39 KST) |
| 2 | 정상 랜덤 매칭. 앱을 끄지 않고 두 번 이상 이어서 한다 | 두 기기 `PreStartWaitBegin`, `PreStartWaitEnd`, `LoadingWaitBegin` | `Source=Random`, `Result=MatchStarted`, 「랜덤 최초 경기 준비 실패」 0건. `LoadingWaitBegin`은 두 번째 이후 매칭에서도 매번 Client 1줄, Host 0줄. 전달 실패 경고 0건 | PASS. 5판 모두 시작 |
| 3 | 매칭 성사부터 Client의 씬 로딩 시작까지 30초를 넘지만, Host 로딩은 60초 안 | Client의 「매칭 완료」, `MapTransferSucceeded`, `LoadingWaitBegin`, `PreStartWaitBegin` 시각 | 「매칭 완료」부터 `PreStartWaitBegin`까지는 30초가 넘고, `LoadingWaitBegin`(1줄)부터 `PreStartWaitBegin`까지는 60초 안. 두 기기 모두 `Result=MatchStarted` | PASS. 매칭부터 시작까지 약 40초와 약 45초 |
| 4 | Host 로딩이 60초를 넘음 | Client 「랜덤 최초 경기 준비 실패」, Host `PreStartAbort` | Client `Reason=LoadingDeadline`, Host `Reason=PeerLeft`. 두 기기 모두 안내 뒤 로비 | PASS. Client는 60.0초에 만료 |
| 5 | 접속 단계에서 상대가 오지 않음 | 기다리던 쪽 「랜덤 최초 경기 준비 실패」 | 매칭 성사 약 30초 뒤 `Reason=PreparationDeadline` | PASS. Host가 30.0초에 만료 |
| 6 | 커스텀 게임과 재경기가 전과 같음 | 커스텀은 `PreStartWaitBegin`, 재경기는 「StartRematch: Game 씬 재로드」, 둘 다 `LoadingWaitBegin` | 커스텀 `Source=Custom`. 둘 다 경기가 시작되고 `LoadingWaitBegin`과 `LoadingDeadline` 0건 | PASS |

- 3번과 4번은 Host의 로딩이 그만큼 길어야 확인된다. 짧게 끝나면 실패가 아니라 「재현 안 됨」으로 적는다.
- 4번에서 Client의 사유가 `PeerDisconnected`이면 연결 끊김이 먼저 잡힌 것이다. 새 제한을 확인한 것으로 치지 않는다.
- 재전송 때 한 번만 늘어나는지는 코드를 읽어 확인했다(7절). 시험 중 재전송이 일어나면 그 회차의 `LoadingWaitBegin`이 1줄인지로도 볼 수 있다.

## 6. 진행 순서

1. 규칙 문서를 고친다.
2. 코드 두 파일을 고친다.
3. `git diff`로 바뀐 내용이 위 범위뿐인지 확인한다.
4. Unity 컴파일을 확인하고 결과를 7절에 적는다.

## 7. 결과

**2026-12-25 KST 기준.**

| 파일 | 바뀐 것 |
|---|---|
| `NetworkGameManager.cs` | 로딩 60초 값(`RandomLoadingTimeoutSeconds`), 로딩 구간 표시(`IsLoadingPhase`), 로딩 구간을 시작하는 `BeginRandomMatchLoadingWait()`, 만료 사유 구분 |
| `NetworkMapTransfer.cs` | 최초 경기의 성공 응답을 보낸 직후 위 메서드를 부르는 `NotifyLoadingWaitBegin()` |

- **컴파일:** 21:39 Unity 6000.3.5f2 에디터(Android 대상)에서 성공, `error CS` 0건.
- **재전송 때 한 번만 늘어남:** 코드로 확인했다. 로딩 구간 표시가 회차마다 새로 만드는 객체에 있고, 한 번 켜면 끄는 곳이 없다.
- **화면:** 만료 사유 문자열을 비교하는 화면 코드가 없어, 새 사유에도 같은 안내가 나온다.
- **계획과 달라진 것:** `LoadingWaitBegin` 로그와 전달 실패 경고를 더 넣었다. 동작은 계획과 같다.
- **실기 시험:** 5절 2~6번 모두 PASS. 자세한 기록은 7-1에 있다.

### 7-1. 실기 시험 (2026-12-25 KST)

Note10 개발 빌드(`hexiege-login-test-2001-dev-loading60`, 22:33 설치)와 에디터로 했다. 시간 초과는 앱이나 에디터 프로세스를 잠시 멈춰서 만들었다.

| # | 시각 | Host | 한 일 | 본 것 |
|---|---|---|---|---|
| 2 | 22:36~22:46 | 폰과 에디터가 각각 맡음 | 랜덤 매칭 5판(연속 매칭 포함) | 모두 시작. `LoadingWaitBegin`(`LimitSec=60`)은 Client에서만 1줄, `ConnectElapsedSec` 4.3~6.0 |
| 3 (가) | 22:36 | 폰 | 일부러 늦추지 않음. 폰의 첫 Game 씬 로딩이 길었다 | Host의 시작 대기 33.0초, 매칭 약 40초 뒤 시작 |
| 3 (나) | 22:42 | 폰 | 로딩을 시작할 때 폰 앱을 38초 멈춤 | 매칭 22:42:53, 시작 22:43:38(약 45초) |
| 4 | 23:20 | 폰 | 폰 앱을 68초 멈춤(23:21:00~23:22:09) | 아래 설명 |
| 5 (가) | 23:24 | 에디터 | 역할이 정해진 직후 에디터를 35초 멈춤 | Host는 다시 움직인 직후 `PreparationDeadline`. Client(폰)는 매칭 약 21초에 `RelayCodeUnavailable`로 먼저 끝났다. 이번에 바꾼 부분이 아니다 |
| 5 (나) | 23:25 | 폰 | Client(에디터)를 38초 멈춤 | 멈추지 않은 Host가 매칭 23:25:19.630부터 30.0초 뒤인 23:25:49.639에 `PreparationDeadline` |
| 6 | 23:27~23:30 | 커스텀은 에디터 | 커스텀 게임과 재경기, 랜덤 매칭과 재경기 | 모두 정상 시작. `LoadingWaitBegin`은 커스텀과 두 재경기에서 0줄, 랜덤 첫 경기에서 1줄. 랜덤은 로딩 대기 시작 60초가 지나도 취소되지 않았다 |

**4번의 흐름:**

- Client(에디터)는 23:21:00.169에 로딩 대기를 시작해 23:22:00.180에 `Reason=LoadingDeadline`으로 끝났다. 로비로 돌아가 「경기를 시작할 수 없습니다.」를 띄웠다.
- Host(폰)는 다시 움직인 뒤에도 약 59초 동안 「게임에 접속하는 중」에 머물렀다. 23:23:09에 `PreStartDisconnect`, `PreStartAbort`(`Reason=PeerLeft, WaitedSec=128.2`)가 나오고 로비에서 같은 안내를 띄웠다.
- Host에는 로딩 제한이 없어 상대가 나간 것을 알아챌 때까지 기다린다. 알아채는 데 약 59초가 걸린 까닭은 확인하지 못했다.
- 22:45의 첫 시도는 앱을 멈추는 도구의 오류로 정상 경기가 되어 무효로 했다.

5번은 두 번 모두 양쪽이 로비로 돌아갔다. 23:20 이후 두 기기의 `[ERROR]`는 0건이다.

**한계:** 4번과 5번의 시간 초과는 프로세스를 멈춰 만든 상황이다. 폰 1대와 에디터로만 했고, 폰 2대는 시험하지 않았다. *(2026-12-27 갱신 — 폰 2대로도 PASS. 방장 앱을 40초 멈추면 경기가 시작됐고, 75초 멈추면 참가자가 60초에 `LoadingDeadline`으로 로비로 돌아갔다. [시험 R15](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md))*
