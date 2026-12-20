# Research — 로그인 씬 정리 · 버전 호환 검사

## 이 문서는 무엇인가

두 가지 일을 한 번에 조사했다.

1. **로그인 씬 정리 (남은 작업 정리 문서 2-1):** 로그인 화면(`Login.unity`)의 `LoginRoot` 아래에 꺼진 채 남아 있는 `test` 버튼을 지운다. 예전에 팝업 동작을 시험하려고 만든 임시 버튼이다.
2. **버전 호환 검사 (같은 문서 2-4, 로드맵 「높음」):** 서로 다른 버전의 게임끼리 한 경기에 들어가지 못하게 막고, 내 게임이 옛 버전이면 「업데이트」 안내를 띄운다.

이 문서는 「지금 코드가 어떻게 되어 있나」만 적는다. 무엇을 어떻게 바꾸는지는 같은 폴더의 [Plan.md](Plan.md)에 있다.

- 기준: GitHub main `0a6ccb4` (2026-12-19). 사용자 요청 원문(2026-12-20): 「2-1 정리해줘 / 2-4 버전 호환 작업 진행하자 … task 문서 작성하고 진행하자」.
- 범위 밖(이번에 손대지 않음): 같은 2-1 절의 「로그인 중 인터넷 없음 안내 테스트」(다른 작업), 2-4 절의 「매칭 404 관찰 · Relay 경로만 끊겼을 때 처리」.
- 경로 머리 `Scripts/` = `Assets/_Project/Scripts/`.
- 클라우드 작업 환경에는 Unity가 없어 **컴파일 · 실행 · 실기 확인을 하지 못했다.** 아래 내용은 코드와 씬 파일을 읽어 확인한 것이다.

---

## 1. 로그인 씬의 `test` 버튼

| 항목 | 확인 내용 (근거: `Scenes/Login.unity` 직접 읽음) |
|---|---|
| 위치 | `LoginRoot` 의 자식. 이름 `test`, **꺼져 있음**(`m_IsActive: 0`) |
| 붙은 것 | RectTransform · Image(Unity 기본 그림 `UISprite`) · Button · `UIManagerTestButtonHandler` 스크립트, 자식 1개(글자 칸) |
| 버튼 클릭 연결 | `m_OnClick` 에 대상만 있고 메서드 이름이 비어 있음 — 눌러도 씬 연결로는 아무 일 없음 |
| 다른 곳에서 이 오브젝트를 가리키나 | 씬 안에서 이 오브젝트를 가리키는 곳은 자기 자신의 버튼 칸뿐(부모 `LoginRoot` 의 자식 목록 제외) |
| `UIManagerTestButtonHandler.cs` 를 쓰는 곳 | 모든 씬 · 프리팹 · 에셋을 GUID로 찾아 **`Login.unity` 의 이 오브젝트 한 곳뿐**. 코드에서 이 클래스를 부르는 곳 0건 |
| 스크립트 머리말 | 「임시 테스트용이다. 테스트 완료 후 씬에서 오브젝트를 삭제하고 이 파일도 제거해도 무방하다」 |

**결론:** 오브젝트를 지워도 게임 동작에 영향이 없다. 이미 꺼져 있어 화면에도 나오지 않는다.

**범위 밖 발견(제안만):** 오브젝트를 지우면 `Scripts/Debug/UIManagerTestButtonHandler.cs` 는 쓰는 곳이 없어진다. 파일 삭제는 요청 범위(씬 정리)를 넘으므로 Plan에 「제안」으로만 적었다.

---

## 2. 버전 호환 — 지금 상태

### 2-1. 「버전」을 나타내는 값

| 값 | 지금 | 근거 |
|---|---|---|
| 앱 버전(`Application.version`) | `0.1.0` (Android 빌드 번호 `1`) | `ProjectSettings/ProjectSettings.asset` `bundleVersion` · `AndroidBundleVersionCode` |
| 게임 통신 규약 버전(GameProtocolVersion) | **없음** | 코드 전체에서 이런 상수 · 검사 0건. `Application.version` 은 진단 로그 5곳에 찍히기만 한다 |
| NGO 「ProtocolVersion」 칸 | 0 | `Lobby.unity` · `Game.unity` NetworkManager |
| 맵 형식 번호 `MapVersion` = 2 | 맵 데이터 형식 식별 전용 | TDD_Network 「무작위 맵 시작 동기화」 — 「matchmaking · 앱 업데이트 · 전역 호환을 대신하지 않는다」 |

로드맵 「네트워크·경기 흐름」 높음 행 원문: 「GameProtocolVersion/build 호환: matchmaking 동일 버전·pre-Relay·NGO 승인/거절·reconnect 검증·업데이트 UX」. TDD_Network도 같은 다섯 갈래를 「별도 작업」이라고 적는다.

### 2-2. 두 사람이 한 경기에 들어가는 길

| 길 | 순서 (코드) |
|---|---|
| **랜덤 매칭** | `NetworkGameManager.StartMatchmakingAsync` → 매칭 티켓 생성 · 대기(`MatchmakerManager`, 큐 `hexiege-random`) → 매칭되면 둘 다 같은 matchId 로 `LobbyManager.CreateOrJoinLobbyByMatchIdAsync` → **먼저 온 쪽 = 방 생성 = Host**, 나중 쪽 = 참가 = Client → Host: Relay 할당 · 참가 코드를 Lobby Data 에 기록 · `StartHost` / Client: Lobby 를 1초마다 최대 15번 다시 읽어 참가 코드를 받고 Relay 참가 · `StartClient` |
| **커스텀 방 만들기** | `HostGameAsync` → Relay 할당 → `CreateLobbyAsync`(Data 에 참가 코드) → `StartHost` → 방 화면에서 상대를 기다림 |
| **코드로 참가** | `JoinGameAsync` → `JoinLobbyByCodeAsync` → Lobby Data 에서 Relay 참가 코드 → Relay 참가 → `StartClient` |

- `StartHost` / `StartClient` 를 부르는 곳은 `NetworkGameManager.StartNetworkHost` · `StartNetworkClient` 두 메서드뿐이고, 이 둘을 부르는 곳은 위 세 길(멀티플레이)뿐이다. 싱글플레이는 NGO 를 켜지 않는다.
- **NGO 연결 승인(Connection Approval)은 꺼져 있다** — 씬 NetworkManager `ConnectionApproval: 0`, 코드에 `ConnectionApprovalCallback` 0건. 즉 지금은 **누가 접속하든 받아들인다**.
- Player Prefab 이 비어 있다(`PlayerPrefab: {fileID: 0}`). 승인을 켜도 「플레이어 오브젝트 만들기」 설정을 바꿀 필요가 없다.
- 재접속(`ReconnectionHandler` 30초 유예)은 주석으로 꺼져 있다(인게임 이탈 판정 1단계). 지금 재접속 경로는 없다.

### 2-3. 실패를 화면에 알리는 길

| 상황 | 알리는 길 | 화면 |
|---|---|---|
| 랜덤 매칭 성사 뒤 준비 실패 | `FailRandomMatchPreparation(reason)` → `OnRandomMatchPreparationFailed` → `BattleViewModel.EnterMapPreparationFailed` | 로딩 끄고 방 나가기 + 알림 「경기를 시작할 수 없습니다.」(규칙 M-2 — 사유 표시 안 함) |
| 준비 상한 | 매칭 성사부터 30초 (`RandomPreparationTimeoutSeconds`) | 위와 같음 |
| 코드로 참가 실패 | `OnError` → `BattleViewModel.JoinGame` 끝의 확인 | 알림 「참가 실패 — 방에 참가하지 못했습니다…」 |
| Client 쪽 연결 끊김 | `HandleClientDisconnected` → `OnServerDisconnected` | 맵 준비 대기 중이면 위 M-2 알림 |
| Host 쪽 상대 끊김(랜덤 준비 중) | `FailRandomMatchPreparation("PeerDisconnected")` | 위 M-2 알림 |

- 공통 팝업: `UIManager.ShowAlert(제목, 본문, 콜백, 버튼)` (버튼 1개), `UIManager.ShowConfirm(본문, 확인 콜백, 취소 콜백, 확인 글자, 취소 글자)` (버튼 2개, 제목 없음). 둘 다 모달 — 배경을 눌러도 닫히지 않는다(공통 UI 규칙 8 · 9).
- `BattleViewModel` 은 엔진 네임스페이스를 쓰지 않는 구조다(파일 머리말). 스토어 열기처럼 엔진 기능이 필요한 일은 다른 층에 둬야 한다.
- 앱 식별자(Android): `com.gorocompany.hexiege`.

### 2-4. 규칙 문서

- [GameSystemRules_Network](../../../GameSystemRules/GameSystemRules_Network.md) 최상위 원칙: 화면 · 승패 · 이탈 처리는 **Host 인지 Client 인지와 관계없이 같아야 한다.** → 버전이 달라 경기를 못 할 때도 양쪽이 각자 알 수 있어야 한다. 한쪽만 알고 다른 쪽은 30초 뒤 일반 실패를 보면 이 원칙에 어긋난다.
- [GameSystemRules_MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 규칙 M-2: 최초 경기 실패는 사유를 표시하지 않는다. → 버전 불일치는 「업데이트하면 해결되는」 다른 종류의 실패라, 사유를 보여 주는 **새 규칙이 필요**하다(Plan에서 제안).
- [GameSystemRules_MatchFlow](../../../GameSystemRules/GameSystemRules_MatchFlow.md) 「매칭 성립 후 최초 접속 준비 상한」 30초: 실패를 먼저 확인하면 30초를 기다리지 않고 바로 정리한다.
- 버전 호환을 직접 정한 규칙은 아직 없다.

### 2-5. 확인하지 못한 것

- **매칭 서버(Matchmaker) 쪽에서 같은 버전끼리만 짝짓기:** 큐 · 풀 · 규칙 설정은 UGS 대시보드에 있고 저장소에 없다. 대시보드에서 티켓 값으로 짝을 나누는 설정이 가능한지, 어떤 형식인지는 이번에 확인하지 못했다(웹 조회는 CLAUDE.md 규칙 9에 따라 하지 않았다). 그래서 이번 작업은 **매칭된 뒤 접속 전에 막는 방식**으로 계획한다.
- **NGO 자체 검사:** NGO 는 접속할 때 양쪽 설정 해시(네트워크 프리팹 목록 등)가 다르면 승인 단계 전에 접속을 끊는 것으로 알고 있으나, 패키지 원본을 이번에 읽지 못해 **확인 필요**다. 그래서 「접속 전에(Relay 전에) 막기」를 첫 번째 방어로 둔다.
- 앱이 Play 스토어에 올라가 있는지(업데이트 버튼이 열 페이지가 있는지)는 저장소로 확인할 수 없다.
