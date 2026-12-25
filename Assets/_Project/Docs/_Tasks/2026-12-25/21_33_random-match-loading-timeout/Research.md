# Research — 랜덤 매칭에서 상대의 로딩이 길면 경기가 취소되는 문제

랜덤 매칭으로 상대를 찾은 뒤, 경기가 시작되지 못하고 로비로 돌아가는 일이 있습니다. 이 문서는 왜 그런지 조사한 결과입니다. 고치는 방법은 [Plan.md](Plan.md)에 있습니다.

상대를 찾으면 두 기기는 각자 30초를 잽니다. 이 안에 경기 화면으로 넘어가기 시작하지 못하면 「경기를 시작할 수 없습니다.」를 띄우고 로비로 돌아갑니다. 상대가 오지 않을 때 끝없이 기다리지 않게 하려는 것입니다.

그런데 참가한 쪽의 30초에는 **방장 기기가 경기 화면을 불러오는 시간도 들어갑니다.** 참가한 쪽은 방장의 로딩이 끝난 뒤에야 「너도 불러와」라는 신호를 받기 때문입니다. 그래서 방장의 로딩이 길면, 연결에 아무 문제가 없어도 참가한 쪽이 먼저 포기합니다.

**기준:** 커밋 `bc324077`(2026-12-25 KST). **조사 방법:** 코드와 Netcode 패키지 소스, 씬 설정, 지난 시험 기록을 읽었다. Unity와 휴대폰은 조작하지 않았다. 따로 적지 않은 코드는 `Assets/_Project/Scripts/Infrastructure/Network/`에 있다. Host는 방장, Client는 참가한 쪽이다.

---

## 1. 실제로 있었던 일

| 날짜 | Host | Client | 결과 | 출처 |
|---|---|---|---|---|
| 2026-12-22 | 에디터, 첫 게임 화면 로딩 약 33초 | 폰 | 폰이 `PreparationDeadline`으로 로비 복귀 | [뮤즈 시험 Testcase](../../2026-12-22/00_19_muse-findings-fixes/Testcase.md) MULTI-1 1차 |
| 2026-12-25 | 에디터, 첫 Game 씬 로딩 약 32초 | 폰 | 폰의 준비 제한 시간으로 시작 전 취소 | [남은 시간 Plan 7-5](../../2026-12-24/13_30_timer-wrap-lobby-404/Plan.md#7-5-추가-시험-결과-2026-12-25-kst) 1회 |

두 번 모두 에디터가 Host였다. 폰이 Host일 때의 로딩 시간 기록은 찾지 못했다.

## 2. 원인

### 2-1. 30초를 재는 방법 — `NetworkGameManager.cs`

| 위치 | 내용 |
|---|---|
| 170행 `RandomPreparationTimeoutSeconds` | 30초 |
| 953행 `BeginRandomMatchPreparation` | 매칭이 성사되면 두 기기가 각자 마감 시각을 정한다 |
| 973행 `IsPreparationActive` | 마감 시각이 지나면 `PreparationDeadline`으로 실패시킨다 |
| 1954행 `LoadGameScene` | **Host:** 씬 로딩 시작이 받아들여지면 바로 준비를 끝낸다 |
| 1009행 `OnInitialGameSceneEvent` | **Client:** 자기 기기의 Game 씬 Load 이벤트를 받아야 준비를 끝낸다 |

### 2-2. Client가 신호를 받는 때 — Netcode `NetworkSceneManager.cs`

파일은 `Library/PackageCache/com.unity.netcode.gameobjects@02e4aaa4170c/Runtime/SceneManagement/`에 있다.

1. Host가 `LoadScene`(1495행)을 부르면 로딩을 시작하고, 이때는 Host 자신에게만 알린다.
2. Host의 로딩이 끝나면 `OnSessionOwnerLoadedScene`(1814행)이 불리고, 1855행에서 Client에게 Load 메시지를 보낸다.
3. Client는 메시지를 받아 자기 로딩을 시작하면서 Load 이벤트를 받는다(`OnClientSceneLoadingEvent`, 1674행).

그래서 Host는 로딩을 시작할 때 30초에서 벗어나지만, Client는 접속과 맵 확인에 쓴 시간에 **Host의 로딩 시간 전부**를 더해 30초 안에 끝나야 한다.

## 3. 접속과 로딩을 나눌 수 있는 자리

Client가 맵을 다 받아 확인하고 성공 응답을 보내는 때다.

- `NetworkMapTransfer.VerifyAndAnswer`의 1350행에서 `MapReadyServerRpc(success)`를 보낸다.
- Host는 응답을 받아 해시를 다시 대조하고, `NotifyHostOutcomeOnce(true)`(1603행) → `HandleMapTransferSucceeded` → `LoadGameScene`으로 바로 간다. 따라서 이 응답 뒤에 Client가 기다리는 시간은 거의 Host의 로딩 시간이다.
- 프로브(전송 시험)는 1301행에서 따로 갈라져 이 자리에 오지 않는다. 최초 경기인지 재경기인지는 `_clientRoundKind`로 안다.
- 재전송이 일어나면 성공 응답을 두 번 보낼 수 있다.
- `NetworkMapTransfer`가 매니저를 찾아 부르는 방식은 이미 있다. 실패 통보를 받는 `MapPreparationFailedClientRpc`가 `NotifyMapFailureFromHost`(1700행)를 부른다.

## 4. 함께 확인한 것

| 항목 | 내용 |
|---|---|
| 전송 계층 끊김 제한 | `Lobby.unity` `m_DisconnectTimeoutMS: 60000`(60초) |
| Netcode 씬 로딩 제한 | `Lobby.unity` `LoadSceneTimeOut: 120`(120초) |
| 로딩을 기다리다 연결이 끊긴 경우 | Client는 제한 시간을 기다리지 않고 `PeerDisconnected`로 바로 실패한다(318행) |
| Client가 먼저 나간 뒤의 Host | 「경기 시작 전 상대 이탈」 처리(`UpdateFirstMatchStart`)가 Game 씬이 열린 뒤 로비로 돌려보낸다 |
| 실패 사유의 쓰임 | 화면을 가르는 사유는 버전 불일치뿐이다(`BattleViewModel.cs` 370행). 새 사유를 써도 화면은 같다 |
| 커스텀 게임 | 준비 회차(`_randomPreparation`)가 없어 30초 제한도 없다 |
| 경기 프로토콜 번호 | `GameProtocolVersion.Current`는 2(`LobbyManager.cs`) |

## 5. 조사 때 몰랐던 것

두 가지 모두 2026-12-25 실기 시험에서 확인했다([Plan 7-1](Plan.md#7-1-실기-시험-2026-12-25-kst)).

- **폰이 Host일 때의 로딩 시간:** 폰의 첫 Game 씬 로딩이 길어 경기 시작까지 33.0초를 기다린 회차가 한 번 있었다. 에디터가 Host일 때만의 문제가 아니다.
- **Host가 60초 넘게 멈추면 무엇이 먼저 오는지:** 한 번 시험했고, Client의 새 제한(`LoadingDeadline`)이 먼저 왔다.
