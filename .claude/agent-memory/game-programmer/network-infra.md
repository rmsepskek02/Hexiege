---
name: network-infra
description: 네트워크 인프라 Phase 1~8 상세 구현 내용 (UGS, NGO, 동기화, UI/UX)
type: project
---

# 네트워크 인프라 상세

## Anonymous credentials and matchmaking attempt ownership

- Unity Authentication parameterless SignOut preserves cached session/player credentials. A Firebase anonymous identity change does not itself bind a new UGS player; anonymous sign-in can restore the cached UGS identity. Clear credentials only at the approved explicit guest-logout boundary; do not recreate guests during ordinary restart/bridge or delete real-account server progress. Product authority: `Assets/_Project/Docs/AuthSystemRules.md`, “로그아웃”.
- Matchmaking failure must reach the owner that ends waiting/timer/loading state. Scope cancellation, ticket creation completion, late results and cleanup to the initiating attempt so an old completion cannot mutate a new attempt. Keep original retired logic until its required acceptance boundaries are exercised.
- A generic SDK Unknown code can hide response-deserialization failure; a null-body stack is not proof of the original HTTP status. Same-identity polling and official per-player limits form a falsifiable hypothesis, not automatic 429 attribution.
- Keep user matching acceptance separate from both-peer identity renewal and every cancellation race. The 2026-10-21 normal admission, disconnected-peer Host deadline recovery and subsequent rematch sequence is accepted; unobserved auth/race/role-swap cases do not reopen that focused closure. Detailed evidence: `Assets/_Project/Docs/_Tasks/2026-10-20/12_19_matchmaking-environment-diagnosis/Research.md`, “랜덤 매칭 세 단계 사용자 수용 완료”; never copy raw IDs, tokens or hashes.

- **Random-match first start has two limits (2026-12-25):** connect 30 s (Host and Client), then loading 60 s (Client only, from its map-ready success answer to its own Game scene load). Reason: NGO tells the Client to load only after the Host's own scene load finishes. `NetworkMapTransfer` calls `NetworkGameManager.BeginRandomMatchLoadingWait()`; the deadline moves once per attempt, so a map resend must not extend it. The Host has no loading limit. Rule: `GameSystemRules_MatchFlow.md` 「매칭 성립 후 최초 접속 준비 상한」; test record: `Assets/_Project/Docs/_Tasks/2026-12-25/21_33_random-match-loading-timeout/Plan.md` 7-1.

- **Match-record queue (2026-12-26, `MatchRecordService`; in main since 2026-12-26):**
  - The server keeps only the **last** recorded match id, so it can reject only one repeat. Remove each item from storage right after it is applied, and keep the upload order.
  - After an `await`, re-read the stored queue and remove only that match (`RemoveStoredRecord`). Writing back the list read before the `await` erases results that arrived meanwhile.
  - The phone's saved file can lag behind the log: after a force-quit it still held an item the log had counted as removed. The last-id check is what skipped it, so do not drop that check.
  - Upload runs at login, at each win/loss conclusion, and **every time a logged-in Lobby opens** (`LobbyLoginGate.Initialize` → `FlushRecords()`), also when a restricted Lobby opens up. So a result that could not be sent during a cut goes up on returning to the Lobby, once, without an app restart (two phones, 2026-12-27, 4 times). *(2026-12-27 updated — was: not uploaded on Lobby return, only after a restricted Lobby via `FlushRecordsIfOwed`)*
  - The old suspicion here (a Client win lost when NGO goes down before the leave verdict) was reproduced and fixed on 2026-12-26; see the next item.

- **Conclusion watch (2026-12-26, `MatchRecordService.OpenConclusionWatch`; in main 2026-12-26; final code PASS on two phones, dev build):**
  - Cause: after a disconnect callback the Client awaits an internet check before it publishes `OnGameEnd`. The controller despawned during that await and dropped its record subscription. The result screen still showed the win, but the in-progress mark stayed: it became a loss at the next launch, or was overwritten by the next match.
  - **Lesson: a subscription tied to a network object's lifetime misses a conclusion that comes after the connection ends.** Put it on an owner that outlives the despawn, and give it its own explicit end.
  - Contract: `NetworkGameEndController.OnNetworkSpawn` only opens the watch; do not close it in `OnNetworkDespawn`. It closes on the first `OnGameEnd` (records), on unload of that match's Game scene, or when a new watch opens (neither records). Compare the scene by `handle`, not name, because a rematch reloads a scene with the same name. The scene close is what keeps the next single-player result out of the record.
  - **Suspicion from code reading; two-phone tries on 2026-12-27 did not reproduce it and found no path to it (code unchanged):** if a match leaves the Game scene without a conclusion and the next match starts in the same run, `BeginMatch` overwrites the in-progress mark. `TryConvertStaleInProgress` skips it because the id equals `_activeMatchId`, so that loss may go missing.
  - Record: `Assets/_Project/Docs/_Tasks/2026-12-26/13_31_won-match-record-loss/Plan.md` §8 (two phones: 8-4).

<a id="match-start-watch-and-result-gate-2026-12-27"></a>

- **Match-start watch covers the rematch too (fixed 2026-12-27, two phones PASS; `NetworkGameManager`):**
  - First match and rematch share one watch: `BeginMatchStartWait(source)` → `UpdateMatchStart` → `AbortBeforeMatchStart(reason, scene)` / `EndMatchStartWait` (names were `FirstMatch…`). `NotifyRematchStartingClientRpc` turns it on for both sides through `BeginRematchStartWait()`.
  - A rematch still has the old match registered, so the watch remembers the old `GameServicesLocator.Current` and counts only a **different** one as started.
  - If this device's Game-scene load has not started, leave from the old scene (`Scene=Old`); if it has, wait for the new scene (`Scene=New`). Restore `Time.timeScale` before going to the Lobby: the result screen had set it to 0.
  - Seen on phones: Host killed → Client `NetworkStopped`, `Scene=Old`; Client killed → Host `PeerLeft`, `Scene=New`. Both take about 60 s (transport timeout).
- **Result gate (`NetworkLinkState.SubmitMatchResult` → `InGameLinkWatch.OnMatchResultSubmitted`, Host only, 2026-12-27):**
  - Callers: `GameEndUseCase` (castle) and `NetworkGameEndController` (checkpoint, sudden death, forced, forfeit). The registration is `SetMatchResultGate` (replaced `SetCastleDestroyedHandler` / `TryHandleCastleDestroyed`).
  - Passes at once when there is no watcher, it has ended, or no peer signal has come yet, because nothing would release it. If a fault episode is already open, the disconnected side loses at once, without holding.
  - Released by a new signal (original result), an opening fault episode (`SelfFault` / `PeerFault`), a leave or app-pause verdict (`Verdict`), or the watch stopping (`WatchStopped`: original result, but dropped on scene unload or when the next match started).
  - Side effects of a result (draw cause, forfeit follow-up) belong in the publish callback, not at submit time. Time verdicts must not be re-evaluated while `IsMatchResultHeld`.
  - Causes `SelfFaultCastleVoided` / `PeerFaultCastle` keep their names but are used for every result now.
  - Forfeit under the overlay, during judging or without a connection skips the gate (`GetOfflineForfeitReason`).
  - Logs: `ResultHoldBegin` (`Source`, `Winner`, `SilenceSec`), `ResultHoldEnd` (`EndBy`, `HeldMs`, `IgnoredCount`). Normal `HeldMs` is under about 500.
  - Record: `Assets/_Project/Docs/_Tasks/2026-12-27/02_21_rematch-verdict-cleanup/Plan.md` 1, 2, 7-3.
- **Why the rematch used to trap the survivor (found 2026-12-27, fixed the same day by the watch above):**
  - If the peer app died right after rematch loading started, the survivor stayed on 「재경기 준비 중…」 forever. Peer = Client: the Host gets `LinkVerdict Invalid` after 60 s and closes the connection, but no `ResultShown`. Peer = Host: the Client only gets the disconnect notice, no verdict; **that cause is not checked in code**.
  - Cause for the Host side: the loading cover is turned off only at the end of `LoadMap`, and `GameEndUI.Initialize()` (its `OnGameEnd` subscription) also runs inside `LoadMap`. `NetworkGameFlow` starts `LoadMap` only when both ready signals arrive, so a published result has no screen to show it.
  - Only the first match had a start watch then; the rematch was excluded on purpose.
  - **Lesson: any conclusion published before `LoadMap` finishes is invisible.** Record: `Assets/_Project/Docs/_Tasks/2026-12-26/21_35_two-phone-remaining-tests/Testcase.md` 5-1.
- **Lag notice layout lives in `Game.unity`, not in code (2026-12-26):** do not re-run the menu `Hexiege/Setup/Network Lag Banner - Place In Game Scene`; it restores the old full-width band. The width fits the current text, so changing the text means setting the width again. `SuddenDeathHudUI` colors and outline width are also scene values: change the scene and the code default together.

- Later UI follow-up user acceptance confirms saved guest nickname persistence across restart, not explicit-logout new-name behavior or every profile statistic. Use strict profile reads for first-name creation; distinguish missing/explicitly empty from null response/item or parse failure, and require current successful bridge plus owner/lifetime checks. Keep default load behavior and nonblocking valid-owner failure progression. Detailed implementation/evidence remains in the existing UI audit Task and [UI topic](ui-system.md#shared-layout-and-profile-preview-contracts).

---

## 🔴 이 파일이 담는 것 — 색인에서 내려온 상세 목차 (2026-09-29 이동)

> 이 목록은 `MEMORY.md` 「토픽 파일 인덱스」의 **이 파일 항목**에 들어 있던 상세다.
> 색인은 **매 작업마다 읽는 파일**이라 거기에는 한 줄 포인터만 남기고(C-8 · C-11)
> 실측값 · 작업 순서 · 함정 조건을 여기로 내렸다.
> 🔴 **삭제가 아니라 이동이다** — 문장은 그대로 옮겼고, 맨 앞의 자기 파일 링크 한 조각만 덜어냈다
>   (B-6 · E-16 — 폴더 총합 행수가 줄지 않는 것이 이동과 삭제를 가르는 검증법이다).
> ⚠️ 색인의 포인터는 **지우지 않았다** — 링크가 빠진 토픽 파일은 존재하지 않는 파일이 된다(C-10).

- NGO 컨트롤러 구조, 스폰 레이스, **종료(Shutdown) 시점 뒷정리 관례 +
  `_combatStopped`(게임 종료 후 서버 틱 정지) 패턴**, UGS/동기화/팀 할당/승패 Phase 1~8 상세.
  **무작위 맵 3단계 B: `NetworkMapTransfer` 골격 · 순수 C# `MapChunkAssembler`(실행 검증 완료) ·
  조각 크기 「잠정값」 표기 관례 · 프리팹 미생성(사용자 Unity 작업 대기) · `DefaultNetworkPrefabs.asset`
  이 두 벌이고 씬이 쓰는 것은 `Resources/Config` 쪽이다.**
  **3단계 F·G·H: Host 준비·전송·timeout/재전송 · Client 해시 대조 순서 계약 · 결말 1줄(`_outcomeLogged`) ·
  프로브가 운영 지표를 오염시키지 않게 하는 법.**
  🔴 **3단계 I(2026-09-14, 여기서 처음 멀티 동작이 바뀐다): 씬 전환 게이트 ·
  게이트 결말 「한 번만 + 반드시 한 번은」 2겹 깃발 · 로그를 누가 어디서 남기는가 표 ·
  `MapHandoff.Clear()` 폐기 배선 · ⚠️ 프리팹을 어느 필드에 물리는가.**
  🔴 **맵 테스트 모드 삭제 T1~T3(2026-09-15): 직렬화 형식 안에 든 필드를 지우는 일의 연쇄
  (canonical 바이트 필드 → `MapVersion` 1→2 → 폴백 템플릿 5개 재생성 → 🔴 끝난 실기 검증이 무효) ·
  「주석 비활성화 우선」을 지킬 수 없는 이유 · canonical 바이트 수 공식 `315 + 4N` ·
  값이 우연히 같던 두 필드 중 하나만 지울 때의 함정 ·
  🔴 「에디터가 필요하다」고 넘기기 전에 순수 C# 인지 확인할 것(mono 헤드리스로 재생성했다).**
  🔴 **재경기 맵 A~D(2026-09-15, 여기서 재경기 동작이 바뀐다): 「수락 즉시 씬 재로드」 사이에
  맵 준비·전송·검증을 끼워 넣기 · 진입점 분리 시 회귀 면적을 0으로 두는 법(이름·시그니처 유지) ·
  회차 결말 콜백 2개를 들고 있는 자리와 비우는 자리 4곳 · 실패 통보 채널을 왜 새로 파는가 ·
  회차 표식 `Round=` 를 `extraFields` 가 아니라 `BuildTransferLogData` 본문에 넣은 이유 ·
  `mcs`/`mono` 하네스로 확인한 불변식 9가지 ·
  🔴 **2026-09-15 실기 결과(멀티 9판 · 재경기 7연속 PASS / 싱글 2판 PASS)와
  그래도 미검증으로 남은 3가지(실패 복구 · 폴백 · timeout/재전송).**
  🔴 **경기 종료 후 이탈 통보 단계 4·5(2026-09-21): 전송 계층 타임아웃 `m_DisconnectTimeoutMS`
  는 씬 직렬화 값이라 `Game.unity`·`Lobby.unity` 두 곳을 고쳐야 하고(`Login.unity` 에는 없다) ·
  「상대가 나갔다」 채널을 하나만 두는 이유(Host 이탈 흡수) · `BackToLobby()` 안에서 통보가
  `ShutdownNetworkManager()` **앞**이어야 하는 이유 · `NetworkGameManager` 가 컨트롤러를
  `FindFirstObjectByType` 으로 찾는 근거(씬이 달라 Inspector 배선 불가).**
  🔴 **경기 종료 후 이탈 단계 6(2026-09-21): 결과 화면 무반응 이탈 자체 감시 — 🔴 RTT 로는
  「응답 없음」을 판별할 수 없다는 조사 결과와 그 근거(패키지 소스 2곳) · 그래서 결과 화면 전용
  하트비트를 만든 것 · 감시 시작점을 `AnnounceWinnerClientRpc` 끝에 둬서 `IsServer` 가드 없이
  양쪽이 각자 판정하게 하는 법 · 🔴 Host 가 자기 브로드캐스트를 걸러야 하는 이유 ·
  도달 확인기 `InternetReachabilityProbe`(UGS Cloud Save 실요청, 「모르면 끊지 않는다») ·
  대기 값을 `[SerializeField]` 가 아니라 `const` 로 둔 이유(씬 값 우선 함정 회피 → 씬 작업 0) ·
  `Clock=ResultScreenLeaveWatch` 로 30초 시계 두 개를 로그에서 가르는 법 ·
  단계 5 RPC 를 건드리지 않고 중복 판정을 막는 구독 패턴.**
  🔴 **`ForceWin` 이 Host 에서 `OnGameEnd` 를 발행하지 않던 기존 버그(2026-09-21 수정):
  발행 누락의 피해자가 UI 하나가 아니라 **전투 틱 정지**까지 둘이라는 점 ·
  구독자의 로그 한 줄로 「발행이 없었다」를 증명하는 법 · 공유 RPC 의 한 발신자를 고칠 때
  나머지 발신자를 그 자리에서 전수 열거해야 하는 이유(같은 함정 3회째) ·
  `OnGameEnd` 발행과 이탈 감시 켜기는 서로 독립이라는 점.**
  🔴 **결과 화면 재경기의 역할(Host/Client) 비대칭 제거(2026-09-22): 이탈 확정 뒤 재경기 요청·수락을
  서버가 처리하지 않게 막는 깃발을 **두 자리**에 세우는 이유 · 수락 접수 통보 ClientRpc 를
  맵 준비 **앞**에 보내는 이유 · 🔴 구독자가 둘인 UniRx 채널에서 앞 구독자의 예외가 뒤 구독자를
  통째로 막는다는 것과 그것이 하필 고치려는 그 상황에서 터진다는 점 ·
  「진행 중 맵 준비 취소」를 일부러 만들지 않은 근거.**
  🔴 **강제 실패 플래그 ④ 「수락 전송 예외」(2026-09-28, 구현만 · 실기 0회): 「강제 실패 플래그를 하나 더」가
  곧 「기존 플래그에 항목 추가」는 아니라는 판단(담는 값의 종류가 다르면 저장소를 쪼갠다) ·
  🔴 쪼갠 대신 「현재 설정 확인」·「해제」는 반드시 합쳐야 하는 이유 ·
  던질 예외 타입을 「NGO 흉내내기」가 아니라 「로그에서 가려지는 이름」으로 고른 근거 3가지 ·
  `catch` 에서 읽을 표식을 `try` 밖에 선언해야 하는 이유와 그 때문에 **진짜 실패 로그 줄도 바뀐다**는 것 ·
  ✅ `#if` 가 빠졌음을 컴파일 없이 엄격히 증명하는 법(스텁까지 가드 안에 넣는다) ·
  🔴 확인해야 할 것은 「양쪽 화면의 갈림」이고 요청자가 「요청 중...」을 60초 보는 것이 의도인지 미확인.**
  🔴 **강제 실패 플래그 ⑤ 「싱글 맵 준비 실패」(2026-09-29, 실기 2회 발화) — 이것만 네트워크가 아니라
  `Bootstrap/Debug/` 에 있다(찾아오는 자리가 이 절이라 여기 적었다) · 🔴 표식을 **「정상 경로에서 만들어질 수
  없는 조합」**(실패 + 사유 코드 `None`)으로 만들어 **enum 값을 새로 늘리지 않은** 근거.**
  🔴 **Phase 7 절 머리에 2026-09-29 정정 블록이 있다 — 종전의 「멀티 승패 흐름도」 한 줄이 죽은 진입점을
  가리키고 있었다. 멀티 결과 화면 경로를 확인할 일이 있으면 그 블록을 먼저 읽어라.**
  🔴 **강제 실패 플래그 ⑥ 「싱글 맵 투영 실패」(2026-09-29 2차, 실기 2회 발화) — 🔴 저장소를 쪼개는 기준은
  「값의 종류」가 아니라 **「도달 가능성」**이다(같은 파이프라인의 앞뒤 단계가 플래그를 공유하면 앞단이
  `TryConsume` 으로 소비해 뒷단이 죽는다) · 🔴 단락 평가의 **왼쪽**이 설계다(멀티가 예약을 먹어 치우지
  않게 하는 것) · 🔴 「검사가 통과했다」가 아니라 「검사가 실패를 잡는다」를 음성 통제로 확인하는 법 ·
  🔴 도구 사용상 함정 2가지(⑤⑥ 동시 예약 시 준비만 발동 · `Error Pause` 를 끄고 테스트할 것).**
  🔴 **인게임 이탈 판정 1단계(2026-11-26~12-07, 맨 끝 절): `InGameLinkWatch`/`InGameLinkMonitor`/
  `InGameLinkProbeSchedule`/`NetworkLinkState` 구조 · 값(신호 0.5 · 지연 1 · 판정 15 · 확인 반복 4 · 구간 3.0 ·
  정지 2/13초) · 문제 쪽만 차단 · 끊긴 쪽 패배 · 미룬 연결 종료 · 혼자 진행 차단 · 구독 누적 수정 · 조작 도장 ·
  `DiagRev=7` 로그 이름 · Host 정지를 보류한 시계 혼용 이유 · 측정 사실 · 검증 수준(폰 2대 실기 통과 2026-12-27).**
  **네트워크 작업은 여기부터 읽는다.**

## Phase 1 — UGS + NGO 기본 설정
- 패키지: `com.unity.netcode.gameobjects` 2.8.1, `com.unity.services.multiplayer` 2.0.0 (Lobby/Relay/Auth 통합)
- 파일 위치: `Assets/_Project/Scripts/Infrastructure/Network/`
  - `UnityServicesInitializer.cs` — UGS 초기화 + 익명 로그인 (순수 C# 클래스)
  - `LobbyManager.cs` — Lobby CRUD + Heartbeat 코루틴 (순수 C# 클래스)
  - `RelayManager.cs` — Relay 할당/참가 + UnityTransport 설정 (순수 C# 클래스)
  - `NetworkGameManager.cs` — 전체 세션 흐름 관리 (MonoBehaviour, DontDestroyOnLoad)

### 핵심 API 매핑
- LobbyService.Instance: `Unity.Services.Lobbies.LobbyService`
- RelayService.Instance: `Unity.Services.Relay.RelayService`
- AuthenticationService.Instance: `Unity.Services.Authentication.AuthenticationService`
- UnityServices.InitializeAsync(): `Unity.Services.Core.UnityServices`
- Allocation → RelayServerData: `allocation.ToRelayServerData("dtls")`
- UnityTransport.SetRelayServerData(): `Unity.Netcode.Transports.UTP.UnityTransport`
- Relay 프로토콜: 모바일="dtls", WebGL="wss"

### Lobby 데이터 컨벤션
- Relay Join Code 키: `LobbyManager.RelayJoinCodeKey = "RelayJoinCode"`
- DataObject.VisibilityOptions.Public 필수

### NetworkGameManager 흐름
- Host: InitializeAsync → HostGameAsync → [Relay → Lobby → StartHost()]
- Client: InitializeAsync → JoinGameAsync → [Lobby 참가 → RelayJoinCode → JoinRelay → StartClient()]
- 에디터: NetworkManager GameObject + UnityTransport 컴포넌트 씬 배치 필요

## Phase 2 — 팀 할당 + 게임 시작
- `LocalPlayerTeam.cs` — 정적 팀 홀더 (싱글=Blue, 네트워크 시 갱신)
- `TeamAssigner.cs` — NetworkBehaviour, Player Prefab에 부착, Host=Blue/Client=Red
  - NetworkVariable<int> _assignedTeamIndex (Server Write Only)
- `NetworkGameFlow.cs` — 씬 NetworkObject, 모든 플레이어 준비 → StartGameClientRpc
- `GameBootstrapper.StartNetworkGame(TeamId)` — 네트워크 전용 진입점

### 팀 매핑
- TeamId: Neutral=0, Blue=1, Red=2
- Host(OwnerClientId=0)→Blue, Client→Red
- TeamAssigner._assignedTeamIndex: 0=Blue, 1=Red (TeamId와 다름!)
- NetworkBuildingController: TeamId 정수값 직접 전송 (Blue=1, Red=2)

### GameBootstrapper Start() 분기
- NetworkManager null 또는 IsHost/IsClient=false → 싱글플레이 (LoadMap 즉시)
- 네트워크 → 맵 로드 건너뜀, NetworkGameFlow가 StartNetworkGame() 대기

## Phase 3 — 타일/자원 동기화
- `TileOwnershipData.cs` — INetworkSerializable (Q, R, TeamIndex)
- `NetworkTileSync.cs` — 서버: OnTileOwnerChanged → BroadcastTileChangeClientRpc
- `NetworkResourceSync.cs` — NetworkVariable<int> _blueGold/_redGold (Server Write Only)
- `GameBootstrapper` — GetGrid()/GetResource() public 메서드
- 타이밍 주의: 스폰 시 HexGrid/ResourceUseCase null 가능 → null 방어 필수

## Phase 4 — 건물 배치 동기화
- `NetworkBuildingController.cs` — RequestBuildServerRpc → SpawnBuildingClientRpc
- `BuildingData` — ID 지정 생성자 오버로드 (ID 충돌 방지)
- `BuildingPlacementUseCase` — PlaceBuildingWithId (클라이언트 재생성 전용)
- `BuildingPlacementUI` — 멀티플레이 시 RPC, 싱글 시 기존 흐름

## Phase 5 — 유닛 생산 동기화
- `NetworkProductionController.cs` — RequestEnqueueServerRpc → SpawnUnitClientRpc
  - ProductionStartedClientRpc, SyncQueueStateClientRpc
- `UnitData` — ID 지정 생성자 오버로드
- `UnitSpawnUseCase` — SpawnUnitWithId (클라이언트 재생성)
- `ProductionTicker.Update()` — 서버: Tick+TickIncome+TickSiege / 클라이언트: TickProgressOnly+TickSiege

## Phase 6 — 유닛 이동 + 전투
- `NetworkUnitMovementController.cs` — 클라이언트 예측 이동 + 서버 검증
  - BroadcastServerMove (AI 이동 전용, 모든 클라이언트 전파)
- `NetworkCombatController.cs` — 서버 권한 전투, 유닛별 개별 쿨다운
  - OnNetworkSpawn: NetworkContext.Set() / OnNetworkDespawn: Reset() — **경기 중 예상 밖 디스폰이면 Reset 을 Game 씬 언로드까지 미룬다**
    (`NetworkContextResetDeferral`, 2026-12-07 갱신 — 종전 「Despawn 에서 즉시 Reset」. 상세 → 「인게임 이탈 판정 1단계」 절)
- `NetworkHealthSync.cs` — SyncHealthClientRpc (HP 차이 보정)
- AI 이동 서버 권한: ProductionTicker에 _networkMovement 주입, 클라이언트는 BroadcastMoveClientRpc 수신

## Phase 7 — 승패 판정

> ### 🔴 먼저 읽을 것 — 아래 「설계 원칙」의 **멀티 한 줄은 사실과 다르다** (2026-09-29 정정)
>
> 🔴 **아래 멀티 흐름도의 마지막 화살표는 죽은 진입점을 가리킨다.** 그 자리에 적힌 `GameEndUI` 메서드는
> **호출부가 0건이던 죽은 코드**였고 **2026-09-29 회차에 최종 삭제됐다**(52줄). 흐름도만 믿고 따라가면
> **없는 메서드를 찾게 되고, 결과 화면이 뜨는 진짜 경로를 못 본다.**
>
> ✅ **실제 흐름(2026-09-29 코드 실측)** — 마지막 두 칸만 다르다:
> `서버 OnGameEnd` → `NetworkGameEndController.OnGameEndServer()`(`:308`) → `AnnounceWinnerClientRpc`(`:389`)
> → 🔴 **그 RPC 안에서 `if (!IsServer)` 일 때만 `GameEvents.OnGameEnd` 를 다시 발행**(`:406`)
> → **`GameEndUI.OnGameEnd()`**(`GameEndUI.cs:984`, 구독은 `:788`).
> 즉 **싱글과 멀티가 같은 진입점 하나(`GameEndUI.OnGameEnd`)로 모인다** — 갈라지는 것은
> 「누가 그 이벤트를 발행하는가」뿐이다(서버는 이미 발행된 상태, 클라는 RPC 가 발행).
> `localTeam 기준` 보정도 그 메서드가 따로 받는 인자가 아니라 **`LocalPlayerTeam.Current` 를 읽어** 처리된다.
>
> ⚠️ **이 오해가 실제로 값을 물렸다** — 2026-09-29 작업에서 정정 대상을 **세 곳으로 착각**하게 만든 원인이
> 바로 이 줄이다(다른 두 곳은 「언급」인데 이 줄은 **전제**였다).
> 🔴 **그래서 원문을 지우지 않고**(`.claude/MEMORY.md` B-7) **정정을 절 머리로 끌어올렸다.**

- `NetworkGameEndController.cs` — AnnounceWinnerClientRpc + ForceWin()
- 설계 원칙:
  - 싱글: GameEndUseCase → OnGameEnd → GameEndUI.OnGameEnd
  - 멀티: 서버 OnGameEnd → NetworkGameEndController → AnnounceWinnerClientRpc → ShowResult(localTeam 기준)
    **[🔴 2026-09-29 — 이 한 줄은 틀렸다. 절 머리의 정정 블록을 보라. 원문은 B-7 에 따라 남긴다.]**
  - 클라이언트 GameEndUseCase는 OnGameEnd 발행 안 함
- **로비 복귀 설계 (2026-03-17 변경)**:
  - RPC 기반 로비 복귀 제거됨 — 각 클라이언트가 독립 로컬 처리
  - `GameEndUI.ReturnToLobby()`: NetworkManager.Shutdown() → SceneManager.LoadScene("Lobby")
  - `GameEndUI.CountdownCoroutine()`: 30초 자동 복귀, WaitForSecondsRealtime(1f) (timeScale=0 대응)
  - `_countdownText` SerializeField: Inspector 연결 필요 (null 체크 있음)

## Phase 8 — UI/UX 네트워크 대응
- `GameHudUI.cs` — 적팀 골드 표시, LocalPlayerTeam.Current 기준
- `NetworkStatusUI.cs` — RTT 표시 (UnityTransport.GetCurrentRtt)
- `ReconnectionHandler.cs` — **구독 4줄이 주석으로 꺼져 있어 30초 대기·ForceWin 이 돌지 않는다**(`GraceDisabled` 로그 1줄만 남김).
  컴포넌트·`Game.unity` 직렬화 값 `_reconnectWaitSeconds: 30` 은 그대로 남아 있다(최종 삭제는 사용자 승인 대기, Plan X-1).
  역할 무관 판정은 `InGameLinkWatch` 가 대신한다 *(2026-12-07 갱신 — 종전 「30초 대기 후 ForceWin()」)*
- `LobbyUI.cs` — HostGameAsync/JoinGameAsync, 중복 입력 방지

### RTT API
- `UnityTransport.GetCurrentRtt(ulong clientId)` — ulong ms 단위
- `Unity.Netcode.Transports.UTP` 네임스페이스
- NetworkConfig.NetworkTransport as UnityTransport 캐스팅

## NetworkContext 패턴
- 파일: `Application/NetworkContext.cs`
- Application 레이어 → Unity.Netcode 직접 참조 방지 (정적 홀더)
- NetworkCombatController.OnNetworkSpawn() → NetworkContext.Set(IsServer, true)
- 🔴 이 표시가 경기 중에 꺼지면 200곳 넘는 싱글 분기가 켜져 「혼자 진행 모드」가 된다 — 그래서 예상 밖 디스폰의
  Reset 은 `NetworkContextResetDeferral`(`InGameLinkWatch.cs` 하단)로 씬 언로드까지 미룬다 (2026-12-07, 「인게임 이탈 판정 1단계」 절)
- UnitCombatUseCase: `NetworkContext.IsNetworkActive && !NetworkContext.IsNetworkServer` 분기

## GameBootstrapper 공개 접근자 전체
- GetGrid(), GetResource(), GetBuildingPlacement(), GetConfig()
- GetUnitProduction(), GetUnitSpawn(), GetPopulation()
- GetMovement(), GetCombatUseCase(), GetUnitFactory(), GetGameEndUI()

## 동기화 타이밍 주의
- NetworkTileSync/ResourceSync 스폰 시 HexGrid/ResourceUseCase null 가능 → null 방어
- ResourceUseCase 생성자는 OnResourceChanged 미발행 → SyncInitialGold() 필요
- AddGold(team, negativeAmount) = 골드 감소

## 중요 교훈
- `com.unity.services.multiplayer` 2.0.0 은 Lobby+Relay+Auth 통합 패키지
- NetworkBehaviour는 Infrastructure 레이어에만
- LobbyService.Instance 사용 전 UnityServices.InitializeAsync() 완료 필요
- 씬 배치 NetworkObject는 StartHost() 시 자동 스폰
- Domain 최소 수정 원칙: ID 지정 생성자 오버로드 패턴
- 서버 PlaceBuilding() 시 이미 GameEvents 발행 → SpawnBuildingClientRpc에서 IsServer 체크 필수

## 연구소 강화(Research/Upgrade) 네트워크 동기화 — 버그 패턴 (2026-07-31)
- 구조: `NetworkUpgradeController`(Infra) ↔ `UnitUpgradeUseCase`(App, `_active`=진행중, `_levels`=팀별 트랙 레벨).
  - 착수: 클라 `TryResearch`→`RequestResearchServerRpc`→서버 `TryStartResearch`→`ResearchStartedClientRpc`(요청 클라만, `OnResearchStartedLocal` 직접 발행).
  - 완료: 서버 `TickResearch`→`OnResearchCompleted` 훅→`ResearchLevelClientRpc`(양 클라 브로드캐스트)→클라 `SetLevel`→`OnUpgradeChanged`.
  - 취소: `RequestCancelResearchServerRpc`→`CancelResearchByBuilding`(buildingId 기준)→`ResearchCanceledClientRpc`(`OnUpgradeChanged` 직접 발행).
- **핵심 버그(고침)**: MP 클라에서 "완료 후 진행 레이어→매트릭스 복귀 안 됨". 착수/취소 ClientRpc는 `GameEvents`를 **직접** 발행해 서비스 의존이 없지만, 완료(`ResearchLevelClientRpc`)만 `_services.GetUpgradeUseCase().SetLevel()`을 타서 비대칭. `_services`가 스폰 레이스로 null이면 완료만 조용히 조기 반환→패널이 진행 레이어에 갇힘. MP는 데미지가 서버 권위라 클라 `_levels`가 UI 표시에만 쓰여 이 null이 이 버그로만 드러남.
  - 진단 지문: **착수 표시는 되는데 완료만 안 되면** → 그 경로만 `_services`(캐시)에 의존하는지 의심.
  - 수정: `ResolveServices()`(=`_services ??= GameServicesLocator.Current`)로 지연 재조회 + 서비스 끝내 null이어도 `OnUpgradeChanged` 직접 발행(취소 경로와 대칭).
- **씬 NetworkObject 스폰 레이스**: `OnNetworkSpawn`에서 `GameServicesLocator.Current`를 1회만 캐시하면, 컨트롤러가 `GameBootstrapper.Register` 전에 스폰될 때 null로 굳음. 사용 시점 지연 재조회가 안전 패턴.
- **자연회복(Regen)**: 그룹 무관 트랙. `UnitUpgradeUseCase.Key()`가 `stat==Regen`이면 그룹을 `UpgradeGroupHelper.RegenCanonicalGroup(=TransPlant)`로 정규화. UI(`ResearchMatrixView`)도 Regen 셀을 group=RegenCanonicalGroup로 바인딩. 서버가 Regen을 거부하는 별도 경로는 **없음**(공/방/속과 동일). "MP Regen 안 됨"은 위 완료-클리어 버그가 패시브 효과라 "업그레이드 안 됨"처럼 보인 것 + 서버 완료 후 취소 시도라 `_active` 비어 "취소 불가".
- **건물 배치 아이콘(BuildingPlacementUI)**: `_blue/redTranscendenceBuildings` 등 6개 `List<BuildingPortraitEntry>{type,icon}`는 **Inspector 직렬화 데이터**. `UpdateButtonPortraits`가 `icon.sprite=entry.icon` 대입만 함. 아이콘 누락=순수 Inspector(코드 아님). AncientGrove=BuildingType.Research(=4), 초월 연구소도 같은 타입.
- **UI 하베스트 함정(역사적 교훈, 배선 셋업 스크립트는 제거됨)**: 생산 패널에서 앵커를 하베스트해 `SetRect`(sizeDelta=0)로 적용하던 방식은 원본이 포인트 앵커(min==max)면 0×0 무형 요소가 됨 → 스트레치 앵커 여부 가드 필요(철거 버튼/환불 텍스트). 철거 버튼 배선(`_demolishButton`/`_demolishRefundText`)은 `BuildPanel`에 존재하는 런타임 필드 → 씬에서 참조만 연결하면 됨.

## 네트워크 종료(Shutdown) 시점 뒷정리 — 확립된 관례 (2026-08-19)

**`IsServer` 는 "내가 서버 역할인가" 이지 "이 오브젝트가 아직 살아 있는가" 가 아니다.**
`NetworkManager.Shutdown()` 과 씬 NetworkObject 디스폰 사이에 **실측 6~41ms**(4회 표본: 25/27/41/6) 의 창이 있고
(실측 근거: `_Logs/_editor/2026-08-19/RuntimeLog.txt` — 255·692·874·1398행 부근. 코드 주석의 `27ms` 는 그중 한 표본일 뿐이다),
그 구간에서 RPC 를 보내면 `"Rpc methods can only be invoked after starting the NetworkManager!"` 가 난다.

- **관례 형태**: `if (!IsSpawned || !IsServer) return;` — 순서 고정(`IsSpawned` 가 앞).
  단락 평가로 미스폰(싱글플레이) 상태에서 `IsServer` 를 건드리지 않는다.
  선례: `NetworkUnit.cs:291`(`ReapplyAnimStateToView`), `NetworkCombatController.Update`.
- **적용 대상**: ClientRpc 전송 · `NetworkObject.Despawn()` · **NetworkVariable 쓰기**(예방 성격 — 디스폰 후
  NetworkVariable 쓰기가 RPC 와 같은 오류를 내는지는 패키지 소스를 못 열어 미확정).
- **길목이 있으면 길목 한 곳에서 막는다.** `NetworkCombatController.SetUnitAnimState` 에 `if (!IsSpawned) return;`
  한 줄을 두어 호출 지점 5곳(Walk/HealCast/FreezeChanged 핸들러 + `TickCombat` + `OnUnitEnteredCombatHandler`)을 한 번에 덮었다.
- ⚠️ **한 파일에서 한 핸들러만 고치면 같은 버그가 다른 경로로 재발한다.** 구독 목록을 전수로 훑을 것.
- **전수 보강 완료 (2026-08-20, network-guard-sweep)** — 이벤트 구독 진입점 8곳에 같은 형태를 넣었다:
  `NetworkResourceSync.OnResourceChangedOnServer` · `NetworkTileSync.OnTileOwnerChangedOnServer`(둘은 가드 신설) ·
  `NetworkGameEndController.OnGameEndServer` · `NetworkHealthSync.OnEntityDamaged`/`OnEntityHealed` ·
  `NetworkProductionController.OnProductionStarted`/`OnProductionQueueChanged`/`OnUnitProduced`(여섯은 `!IsServer` 대체).
  `Infrastructure/Network/` 21개 파일 중 `GameEvents...Subscribe(` 가 있는 파일은 이 5개뿐이다.
- 🔴 **부호가 반대인 `if (IsServer) return;` 과 혼동 주의.** 그것은 **ClientRpc 수신부**에서 서버의 중복 처리를 막는
  정반대 목적이다. 5파일 합계 10곳(Resource 2 · Tile 1 · Health 3 · Production 4 · GameEnd 0).
  특히 `NetworkTileSync.BroadcastTileChangeClientRpc` 의 것을 잘못 고치면 **클라 타일 색이 통째로 죽는다.**
- 가드에는 **로그를 넣지 않는다** — 가드에 걸리는 것은 정상 종료 흐름이고 상태 *전이* 지점이 아니라
  `LogRules` 1.14 금지 8(매 틱 로깅 금지)에 걸린다.
- 미적용으로 남은 곳(범위 밖, 별도 작업 후보): `NetworkUnit.SetAnimState`(`NetworkUnit.cs:170` — `IsServer` 만 보지만
  유일한 호출부인 `NetworkCombatController.SetUnitAnimState` 가 이미 막혀 중복),
  `NetworkGameEndController` 의 `_localRematch*` 3종(→`ServerRpc`, `IsServer` 블록 **밖** 구독이라 `!IsSpawned` 만 필요),
  `ServerRpc` 계열 전반(호출 주체가 UI 입력이라 성격이 다름),
  `ProductionTicker.Update`(`Presentation` — 종료 가드 없음. 길목으로는 더 근본적이나 동작 변경이라 별도 설계 판단 필요).

#### 실기 결과 (2026-08-24) — **회귀 없음. 단, 8곳 중 2곳만 발화가 확인됐다**

근거 `_Logs/_editor/2026-08-24/RuntimeLog.txt`(13,003행) — **`[ERROR]` 0건 · 3경기 정상 종료 · `게임 종료 — 전투 틱 정지` 1경기에 1회(446행)**.
무작위 매칭이라 **1경기 호스트 → 2·3경기 클라이언트**로 역할이 바뀌어 **클라이언트 쪽 로그를 처음 수집**했다.

- ✅ 서버 발화가 로그에 남은 것: `NetworkGameEndController.OnGameEndServer`(447행 1회) · `NetworkProductionController.OnUnitProduced`(1경기 189회).
- ⚠️ **나머지 6곳은 가드 아래 본문에 호출당 로그가 없어 발화 횟수를 셀 수 없다** — 바로 위 *"가드에는 로그를 넣지 않는다"* 의 **대가**다. 규칙을 바꾸자는 뜻이 아니라, **이 관례를 쓰는 한 「가드가 통과시켰다」는 로그로 증명되지 않는다**는 사실을 알고 있으라는 것.
- 🔴 **`IsServer` 가 새로 붙은 `NetworkResourceSync`·`NetworkTileSync` 의 근거를 섞지 말 것.** 클라 구간의 `클라이언트 골드를 서버 값으로 보정`(6,168건) · `타일 동기화 수신`(733건)은 **상대 호스트가 보낸 것**이라 우리 서버 가드의 근거가 아니다. 서버 근거는 1경기의 `서버 모드로 … 동기화 시작`(37·43행) = **분기 진입·구독 성립**과, `서버 유닛 생산 완료` 189회 + 정상 종료 = **골드가 실제로 흘렀다**는 간접 근거까지다.
- **NGO 스폰 순서 경합은 실재하며 재시도로 흡수된다** — 클라 구간에서 `SpawnUnitClientRpc — UnitView 초기화 지연` **319건**에 `RetryInitializeUnitView — 초기화 성공` **319건**이 1:1 대응하고 **실패 0건**(대기 0.01~0.06초). 호스트 구간에는 **0건**이다. 이 경고는 `bcf45ec1` 과 무관하며 **2026-07-19부터 있던 코드**다(※ `git log -S` = 호출 세션 측정값).

### 게임 종료 후 서버 틱 정지 — `_combatStopped` 패턴

`NetworkCombatController` 가 `GameEvents.OnGameEnd` 를 **서버 전용**으로 구독해 `_combatStopped=true` 로 만들고,
`Update` 진입부가 `if (!IsSpawned || !IsServer || _combatStopped) return;` 로 걸러낸다(+`StopAllCoroutines()`).
수정 전에는 승패 확정(`13:33:58.860`) → `Shutdown`(`13:34:01.467`) 사이 **2.6초**간 전투 틱이 계속 돌았다.

- **구독 해제 방식은 기각**. `GameEndUseCase.cs:79` 가 `OnBuildingDied` **디스패치 도중 동기적으로** `OnGameEnd` 를
  발행하므로, 핸들러 안에서 `Dispose()` 하면 디스패치 중 구독자 목록을 바꾸게 된다 → 구독 순서에 따라
  게임을 끝낸 성의 `EntityDiedClientRpc` 가 영영 안 나갈 수 있다. **틱만 멈추고 구독은 유지**가 정답.
- **`GameEndUseCase.IsGameOver` 폴링도 기각** — `IGameServices` 에 접근자가 없고, 무엇보다
  멀티 포기(`NetworkGameEndController.ForfeitServerRpc:311`)는 `GameEndUseCase` 를 거치지 않는다.
  `OnGameEnd` 구독은 정상 종료·포기 **두 경로를 모두** 덮는다.
- `OnGameEnd` 는 순수 클라에서도 재발행된다(`AnnounceWinnerClientRpc`, `!IsServer` 분기) — 서버 전용 구독이라 무관.
- 서버에서 2회 발행 가능(정상 종료 / 포기 — 별개 플래그) → 플래그 세우기·`StopAllCoroutines()` 모두 멱등이라 무해.
  **별도 중복 가드를 두지 않는다.**
- ⚠️ **`TickCombat` 은 "전투"보다 넓다.** 방어 타워 · 파도 · HoT · 자연회복 · **연구 진행** · 스킬 쿨다운 ·
  물안개 · 상태효과가 전부 그 안에 있다(`TickCombat` 359~415행). 멈추면 이 8개가 함께 멈춘다.
- 🔴 **최대 위험 — 플래그 리셋 누락.** `true` 로 남은 채 재경기가 시작되면 위 8개가 전부 멈추고
  성이 파괴될 수 없어 **게임이 영원히 끝나지 않는다.**
  → **`OnNetworkSpawn`(IsServer 분기) + `OnNetworkDespawn` 양쪽에서 `false` 로 초기화.**
  같은 파일의 `_attackTimer` / `_lastCarry` 가 정확히 그 두 자리에서 리셋되므로 **그 옆줄에 붙인다**
  ("이 자리는 경기마다 리셋하는 자리" 가 눈에 보이게).
- ⚠️ **리셋의 실기 검증은 2026-08-19 「재경기 2회 연속 통과」가 유일하다 — 2026-08-24 세션은 이것을 재확인하지 못했다.**
  그 세션은 **2·3경기에 에디터가 클라이언트**였고, 가드가 `if (!IsSpawned || !IsServer || _combatStopped) return;` 이라
  **`_combatStopped` 를 평가하기 전에 `!IsServer` 에서 반환**된다. 2·3경기 사망 로그는 전부 `EntityDiedClientRpc 수신 → 클라 처리`
  경로였고(`서버: 유닛 사망` 0건) **상대 호스트의 틱이 돈 것**이다. **재확인 조건: 에디터가 호스트로 연속 2경기.**
  > **여기서 얻을 교훈:** 단락 평가로 앞 조건에서 반환되는 가드는, **뒷 조건이 실제로 평가되는 구간이 로그에 있어야만** 검증된다.
- 재경기 경로: `NetworkGameEndController.StartRematch`(432~481행)는 동적 NetworkObject 만 명시 Despawn 하고
  씬 오브젝트(`IsSceneObject==true`)는 건드리지 않은 채 `SceneManager.LoadScene("Game", Single)` 로 맡긴다.
  NGO 가 인스턴스를 재사용하든 새로 만들든 **어느 쪽이어도 안전한 형태**를 택한 것.

---

## 무작위 맵 3단계 B — `NetworkMapTransfer` 골격 (2026-09-14, 동작 무변경)

**이 커밋으로 게임 동작은 한 줄도 바뀌지 않는다.** 신설 2파일은 **호출부 0건**이다.

| 파일 | 성격 | 검증 수단 |
|---|---|---|
| `Infrastructure/Network/MapChunkAssembler.cs` (369행) | 🔴 **일부러 순수 C#** — `using System;` 하나뿐 | **`mcs`/`mono` 로 실제 실행됨** |
| `Infrastructure/Network/NetworkMapTransfer.cs` (536행) | `NetworkBehaviour` | **컴파일 검증 불가 — Unity 에서만** |

### 🔴 왜 재조립기를 `NetworkBehaviour` 밖으로 뺐는가 (이 패턴을 다시 쓸 것)

실전에서 맵 canonical 바이트는 323~343바이트라 **조각이 거의 항상 1개**다. 즉 조각 여러 개·중복·역순
경로는 **실전에서 한 번도 안 도는 코드**가 된다. 그런 코드일수록 최소 한 번은 실제로 돌아 봐야 한다.
Unity 타입을 하나라도 쓰면 이 환경에서 컴파일조차 안 되므로, **계산만 하는 부분을 순수 C# 으로 분리**하면
`mcs`/`mono` 로 입력을 만들어 돌려 볼 수 있다. 2026-09-14 에 6가지 입력 + 경계값으로 **79 assert 전부 통과**했다
(조각 1개 / 여러 개 / 중복 / 역순 / 하나 빠짐 / 길이 불일치, 그리고 매 `Accept` 직후 **부분 데이터 미유출** 확인).
→ ⚠️ **`MapChunkAssembler.cs` 에 `using UnityEngine;` · `using Unity.Netcode;` · `GameLog` 을 넣지 마라.**
  넣는 순간 이 검증 수단이 통째로 사라진다(파일 머리말에도 못 박아 두었다).

> **[🔴 2026-10-05 정정 — 위 문장은 한 글자도 지우지 않고 덧붙인다(`.claude/MEMORY.md` B-7).]**
> 🔴 **위 첫 줄의 바이트 범위는 낡았다.** 상수항을 4 만큼 크게 잡았던 옛 공식에서 나온 값이라
> **위아래 끝이 모두 어긋난다.** 실측 공식은 **`315 + 4N + 20D`**(N = 중립 광산 수 1~6, D = 장식 수,
> 현재 항상 0)이고 **실제 범위는 319~339바이트**다. 저장소의 폴백 맵 파일 5개를 직접 재 보면
> **331바이트 1개 · 339바이트 4개**로 이 범위와 맞는다(파일 크기 실측).
> ✅ **「조각이 거의 항상 1개」라는 결론은 그대로 참이다** — 잠정 조각 크기가 1KB 라 339바이트도 한 조각이다.
> ✅ **낡은 범위를 적고 있던 코드 주석 3자리가 모두 정리됐다** — 전송 컨트롤러 2자리(선행 회차)와
> 재조립기 머리말 1자리(2026-10-05). 🔴 **다만 `Docs/_Tasks/2026-09-08/17_29_random-map-phase3-multiplayer/`
> 의 Research·Plan 에는 옛 범위와 옛 공식이 그대로 남아 있다**(문서 수정 권한 밖이라 보고만 했다).
> ⚠️ 위 표의 재조립기 행수(369행)도 2026-10-05 주석 작업으로 **381행**이 됐다 — 늘어난 12행은 전부 주석이고
> 코드 본문 해시는 두 벌 모두 동일하다.

### 재조립기 계약 (규칙 16 「부분 데이터 사용 금지」를 API 모양으로 강제)

- **완성 전에 바이트를 꺼낼 수 있는 API 가 아예 없다.** `TryGetAssembled` 는 미완성이면 `false` + `null`.
  "지금까지 받은 것만이라도" 류의 접근자·내부 버퍼 노출 프로퍼티를 **추가하지 마라.**
- `IsComplete` 는 **조각 수와 바이트 합계를 둘 다** 본다(규칙 16 "선언된 크기와 일치한 뒤에야").
- `Accept` 의 검사 순서는 **범위 → null/빈 → 길이 → 중복**. 길이를 중복보다 **앞**에 두는 것이 의도다 —
  뒤에 두면 "이미 받은 자리에 길이가 이상한 조각이 왔다"가 그냥 중복으로 삼켜져 이상 징후가 사라진다.
- 중복 조각의 **내용은 비교하지 않는다.** 먼저 온 것을 남긴다(어긋나면 어차피 해시 대조에서 걸린다).
- 넘겨받은 배열을 **반드시 복사**한다(NGO 버퍼는 재사용될 수 있다). 꺼낼 때도 복사본을 준다.

### `NetworkMapTransfer` — 이번 몫과 F 이후 몫의 경계

- **B 에 있는 것**: 스폰/디스폰 수명, `MapTransferState` 6상태 + `SetState` 전이 로그(같은 값이면 무시 —
  금지 8), `_activeNonce`(회차 번호), RPC 3종, 조각 분할·재조립, **더미 바이트 프로브**.
- **F~I 몫**: 진짜 canonical 바이트 싣기, timeout 10초 감시·1회 재전송, 해시 대조, D 방식 검증,
  `MapHandoff` 심기, 씬 전환 게이트, **스폰 주체 배선**. 코드에 `[F 단계]`/`[G 단계]`/`[H 단계]` 주석으로 표시.
- 🔴 **`[ServerRpc(RequireOwnership = false)]` 가 필수다.** 이 객체는 Host 가 스폰하므로 소유자도 Host 다.
  기본값(소유자만 호출)으로 두면 **정작 답을 보내야 할 Client 가 `MapReadyServerRpc` 를 못 부르고 조용히 막힌다.**
- 두 `ClientRpc` 의 첫 줄은 서버 되돌림 가드다(host 는 서버이자 클라라 자기 조각을 자기가 모으게 된다).
  **가드에는 로그를 넣지 않는다**(정상 흐름 + 금지 8).
- 씬 재로드 생존 조건(A 단계)은 **미확정**이라 `DontDestroyOnLoad` 류를 넣지 않았다.

### 🔴 조각 크기는 아직 「잠정값」이다 — 숫자를 확정한 척하지 마라

규칙 16 이 *"근거 없는 숫자를 근거 없는 다른 숫자로 바꾸지 않기 위해 값은 구현 시 NGO 실측으로 확정"*
하라고 지시한다. 그래서 코드가 **이름으로** 그 사실을 드러낸다:
`IsChunkSizeMeasured = false` · `ProvisionalChunkSizeBytes = 1024`(근거 없음을 주석에 명시).
- 못 잰 두 숫자 = ① NGO RPC 한 번의 **실효** 페이로드 상한 ② **Relay 경유** 실효 MTU.
  ⚠️ 씬의 `UnityTransport.m_MaxPayloadSize` = **6144 는 설정값이지 실효 상한이 아니다**(헤더·writer 오버헤드).
  ⚠️ 로컬 127.0.0.1 측정값을 Relay 값으로 삼지 마라.
- 재는 수단 = `RunTransferProbe(probeBytes, chunkSize)` + 인스펙터 컨텍스트 메뉴. **실전과 같은 RPC 경로**로
  더미 바이트를 보낸다(프로브 전용 RPC 를 따로 만들면 정작 쓰는 경로를 잰 것이 아니게 된다).
- `TransferTimeoutSeconds = 10` · `MaxResendCount = 1` 은 **규칙 16 이 정한 값이라 잠정이 아니다**(처리 코드만 F 몫).

### ⚠️ 프리팹은 만들지 않았다 (사용자 Unity 작업 대기)

- `Assets/_Project/Prefabs/Network/` 폴더 자체가 없고, 프로젝트에 **매니저류 `NetworkObject` 프리팹 선례가 0건**이다.
- 손으로 YAML 을 쓰지 않은 이유 2가지(둘 다 실측): ① `NetworkObject` 의 **`GlobalObjectIdHash`** 는 Unity 가
  에셋 GlobalObjectId 에서 계산해 직렬화하는 값이라 사람이 채울 수 없다(유닛 프리팹 실측: `2291559221` 등).
  ② 신설 `.cs` 두 개에 **`.meta` 가 아직 없다** → 스크립트 GUID 가 존재하지 않아 프리팹이 참조할 대상이 없다.
- 🔴 **`DefaultNetworkPrefabs.asset` 은 두 벌 있다.** `Assets/DefaultNetworkPrefabs.asset`(guid `45609a99…`)와
  `Assets/_Project/Resources/Config/DefaultNetworkPrefabs.asset`(guid `abb45d5667d7ce049847712da2b871b1`).
  **씬 두 개(Game·Lobby)의 NetworkManager 가 참조하는 것은 `Resources/Config` 쪽뿐이다**(각각 45430행·7508행).
  루트 쪽에 등록하면 **아무 효과가 없다.**

---

## 무작위 맵 3단계 F·G·H — `NetworkMapTransfer` 알맹이 (2026-09-14, 여전히 동작 무변경)

> 직전 세션이 사용량 한도로 끊겨 메모리를 못 남겼다. 아래는 **F·G·H 커밋(`1ffe0f2` 까지)** 분이며,
> **I 는 그 아래 별도 절**에 적는다. F~H 시점까지도 `BeginHostMapTransfer` 의 호출자는 **0곳**이었다.

- **F(Host)**: `BeginHostMapTransfer(rootSeed, mapTestModeEnabled)` 가 `MapPreparationUseCase` +
  `ResourcesMapFallbackTemplateSource` 를 **스스로 조립**한다(로비에 `GameBootstrapper` 가 없다 —
  Plan §9-마 의 「조합 루트는 하나」와의 마찰은 **아직 사용자 확인 전**이다).
  준비 결과에 **이미 들어 있는** `CanonicalBytes`/`Hash` 를 그대로 package 로 쓴다 —
  🔴 **여기서 바이트를 새로 만들거나 해시를 다시 계산하지 않는다.** 두 번 계산하는 순간
  「어느 쪽이 진짜인가」가 생기고 해시 대조가 의미를 잃는다.
- **timeout/재전송**: `Update` 가 `WaitingReady` 상태에서만 `Time.realtimeSinceStartup` 마감시각을 본다.
  `MaxResendCount = 1`. 재전송은 **들고 있던 package 를 그대로** 다시 보낸다(`SendHostPackage` 를
  최초 전송과 재전송이 **같은 코드**로 공유).
- **G(Client)**: `VerifyAndAnswer` 의 순서가 계약이다 — **해시 대조 → (프로브면 여기서 끝) →
  역직렬화 → 헤더/본문 형식 버전 대조 → D 방식 검증**. 🔴 **원본 32바이트로 대조**한다
  (로그용 16자 문자열로 비교하면 앞 8바이트만 같아도 통과한다).
- **H**: `MapVerificationUseCase.Verify(payload)` 가 Decode 까지 **전부** 한다.
  호출부에서 따로 `Decode` 하지 않는 이유 = 두 번 해석하면 「검증한 정의」와 「실제로 쓰는 정의」가
  다른 객체가 되어 어긋날 길이 생긴다.
- **Host 는 Client 의 "성공" 신고를 그대로 믿지 않는다.** `MapReadyServerRpc` 가 받은 `clientHash` 를
  `_hostHash` 와 **한 번 더** 대조한다. 안 그러면 「Host/Client 해시 비교」가 Client 의 자기 신고가 된다.
- **결말 로그는 회차당 정확히 한 줄** — `_outcomeLogged` 깃발. 두 번째는 **개발 축 Warn 으로만** 남긴다
  (조용히 삼키면 "결말이 두 번 났다"는 버그를 못 찾는다).
  ⚠️ `MapTransferRetried` 는 이 깃발을 **거치지 않는다**(결말이 아니라 중간 전이).
- **프로브는 운영 지표를 오염시키지 않는다** — package 헤더의 `isProbe=true` 로 Client 가
  역직렬화·검증을 건너뛰고, Host 쪽 성공 결말도 `GameLog.Dev` 로만 남긴다.
  (더미 바이트는 반드시 Decode 에 실패하므로, 안 그러면 실측 1회마다 `MapClientVerificationFailed` 가 쌓인다.)

## 무작위 맵 3단계 I — 씬 전환 게이트 (2026-09-14) 🔴 **여기서 처음 동작이 바뀐다**

**바뀐 파일 5개**: `Domain/Map/MapRootSeed.cs`(신설) · `Bootstrap/GameBootstrapper.cs` ·
`Bootstrap/GameBootstrapper.Map.cs` · `Infrastructure/Network/NetworkGameManager.cs` ·
`Infrastructure/Network/NetworkMapTransfer.cs` · `Presentation/UI/ViewModels/BattleViewModel.cs`.

### 게이트의 모양 — 「주인은 Infrastructure, 매니저는 위임 진입점 하나」

```
BattleViewModel.OnClientConnected (2명)
  └─ NetworkGameManager.BeginMapTransferAndLoadGameScene()      ← 종전엔 여기서 LoadGameScene() 직행
       ├─ 프리팹 동적 Spawn → NetworkMapTransfer
       ├─ transfer.OnHostTransferSucceeded → NetworkGameManager.LoadGameScene()
       ├─ transfer.OnHostTransferFailed    → OnMapTransferFailed 발행(로비 유지)
       └─ transfer.BeginHostMapTransfer(MapRootSeed.Create(), GameConfig.MapTestModeEnabled)
BattleViewModel.OnMapTransferFailed → UIManager.ShowLoading(false) + ErrorMessage
```

> **[🔴 2026-09-15 정정 — 위 도식은 3단계 I 시점의 배선이라 그대로 두고 덧붙인다]**
> 🔴 **마지막 줄의 두 번째 인자 `GameConfig.MapTestModeEnabled` 는 사라졌다**(커밋 `8c83317` — 맵 테스트 모드
> 삭제). 그 덕에 `NetworkGameManager.ReadMapTestModeEnabled()` 도 함께 없어져 **조합 루트 마찰 2건 중 신규
> 1건이 자동 해소**됐다(기존 1건 — *"로비에는 `GameBootstrapper` 가 없다"* — 은 그대로 남는다).
> 🔴 **`BeginHostMapTransfer` 는 이제 회차 종류(`MapTransferRoundKind`)를 받는다**(커밋 `20ba0ab`).
> **`BeginMapTransferAndLoadGameScene()` 의 이름·시그니처는 무변경**이라 이 도식의 나머지 줄과 호출부
> `BattleViewModel.OnClientConnected` 는 **전부 그대로 유효하다.** 재경기 쪽 배선은 아래
> 「재경기 맵 A~D」의 도식이 단일 소스다.

- 🔴 **`NetworkGameManager` 를 `NetworkBehaviour` 로 승격하지 않았다**(Plan §4-1 후보 C 탈락).
  959행 매니저 + 로비 UI 직접 참조라 초기화 순서 전체가 영향권이다. **위임 진입점 하나만** 받는다.
- 🔴 **결말 통보는 「한 번만」과 「반드시 한 번은」을 동시에 지켜야 한다.** 깃발이 **두 겹**이다.
  · `NetworkMapTransfer._hostOutcomeNotified` — 전송 쪽 결말 자리 **4곳**(`FailHostRound` ·
    응답=실패 · 응답=해시 불일치 · 응답=성공)에서 `NotifyHostOutcomeOnce` 로 수렴.
  · `NetworkGameManager._mapTransferGateSettled` — 게이트 쪽. 성공/실패 통보 양쪽에 건다.
  **실패 통보 뒤 성공 통보가 따라오면 「실패한 판인데 전투 씬으로 넘어간다」**(규칙 16 정면 위반).
  반대로 아무 통보도 안 가면 **로비가 로딩 화면에서 영영 멈춘다**(실패 팝업이 §10 으로 빠졌으므로
  로딩을 내리는 유일한 통로가 이 이벤트다).
- ⚠️ `_hostOutcomeNotified` 는 `_outcomeLogged` 와 **일부러 별개 깃발**이다. 로그 억제와 게이트 통보가
  서로 다른 이유로 두 번 밟힐 수 있다.
- ⚠️ **프로브 회차는 게이트에 통보하지 않는다**(`NotifyHostOutcomeOnce` 첫 줄 `if (_hostIsProbe) return;`).
  실측 도중 씬이 넘어가면 실측이 끊긴다.
- 🔴 **이때 발견해 함께 고친 것**: `StartHostRound` 의 `PackageTooLarge` 조기 실패 분기가
  `_hostIsProbe` 를 **갱신하지 않아 지난 회차 값이 남았다.** 직전이 프로브면 진짜 맵의 실패가
  프로브로 오인돼 게이트에 통보가 안 가고 로비가 멈춘다. 그 분기에 `_hostIsProbe = isProbe;` 추가.

### 로그 — 누가 어디서 남기는가 (같은 사건을 두 줄로 남기지 않기 위해)

| 사건 | 축 | 남기는 곳 |
|---|---|---|
| 전송 결말 4종(운영 키) | Ops | `NetworkMapTransfer` **한 줄만** |
| 게이트가 막았다 | **Dev/Warn** | `NetworkGameManager.HandleMapTransferFailed` |
| 프리팹 미배선·컴포넌트 누락 | **Dev/Warn** | `NetworkGameManager`(설정 오류 = 개발, LogRules 1.3 원칙 3 단서. 선례: `GameBootstrapper.Map.cs` 의 "GameConfig 가 Inspector 에 연결되지 않아…") |
| 인계 맵 없음(전투 씬) | Ops/Error `MapPreparationFailed` | `GameBootstrapper.ProjectHandedOverMap` |

🔴 **전투 씬에서 `MapTransfer*` 키를 절대 쓰지 않는다.** 그 4종은 「전송 회차 하나는 그중 정확히
하나로 끝난다」는 배타 관계이고 `_outcomeLogged` 가 강제한다. 다른 객체가 같은 키를 한 줄 더
내보내면 그 배타성이 깨져 전송 성공/실패 집계가 조용히 망가진다.

### 폐기(Clear) 배선 — 규칙 14 *"로비 복귀 또는 연결 종료 시 폐기"*

`MapHandoff.Clear()` 의 호출자가 **0건 → 2건**이 됐다: `NetworkGameManager.DisconnectAsync` ·
`NetworkGameManager.BackToLobby`. 같은 자리에서 `_mapTransferInProgress = false` 와
`CleanupMapTransferSubscription()` 도 함께 한다 —
🔴 **`_mapTransferInProgress` 가 true 로 굳으면 다음에 방을 만들어도 "이미 진행 중"으로 판정돼
맵 준비가 아예 시작되지 않고 로딩에서 멈춘다.**

### ⚠️ 프리팹 배선 (사용자 Unity 작업)

- 넣을 자리: **`NetworkGameManager` 의 `_mapTransferPrefab`**(Inspector 표시명 **`Map Transfer Prefab`**,
  헤더 `Random Map`). 그 컴포넌트는 **`Lobby.unity` 의 `NetworkGameManager` 오브젝트**에 붙어 있고
  `Awake` 에서 `DontDestroyOnLoad` 된다.
- 프리팹에는 **`NetworkObject` + `NetworkMapTransfer`** 둘 다 있어야 한다(둘 중 하나라도 없으면
  개발 축 Warn 후 게이트 실패 처리).
- 🔴 **`Assets/_Project/Resources/Config/DefaultNetworkPrefabs.asset` 에 등록**해야 한다.
  루트의 `Assets/DefaultNetworkPrefabs.asset` 은 **씬이 참조하지 않는다** — 거기 등록하면 효과가 없다.
- 배선하지 않으면: 2명 접속 → 로딩이 잠깐 떴다 사라지고 **전투 씬으로 넘어가지 않은 채 로비에 남는다.**
  에디터 콘솔에 「맵 전송 프리팹이 Inspector 에 연결되지 않아…」 개발 Warn 이 뜬다.

---

## Map test mode deletion T1~T3 — deleting a field that lives inside a serialized format (2026-09-15)

> Commits: `0608f85` (T1, docs only) · `8c83317` (T2·T3, code + asset + regenerated templates).
> This ran **before** the rematch-map work below, and it is the reason `MapVersion` is now `2`.

**What actually made this hard**: `TestModeFlag` was a fixed-width int **inside the canonical byte
stream** (`Domain/Map/MapDefinitionCodec.cs`). Removing it shifts every later byte forward, so it is
not a deletion — it is a **format change**. The cascade is fixed and worth memorising:

```
canonical byte field removed
  → every following byte shifts        → every SHA-256 changes
  → MapVersion must be bumped (1 → 2)  → old-format .bytes assets are unreadable
  → regenerate the 5 fallback templates
  → 🔴 the transfer 실기 verification that was already finished becomes void → re-verify
```

- 🔴 **WORKFLOW [4]'s "comment it out first" default cannot be obeyed here.** A serialized format has
  **no half state** — you cannot have the flag both in and out of the byte stream. The revert
  mechanism has to be replaced by **commit splitting** (T1 docs / T2·T3 code) instead.
- **Scope, measured**: 12 code files + `Resources/Config/GameConfig.asset` (the `_mapTestModeEnabled`
  and `_testStartingGold` lines were deleted). 🔴 **`_startingGold: 5000` was NOT touched** — it is
  `Economy.StartingGold`, a **different field whose value merely coincided**. That coincidence is why
  turning test mode on never changed anything on screen, and why the feature rotted unnoticed.
  Deleting one of two coincidentally-equal values creates the mirror-image misreading, so the record
  must **name the survivor** every time.
- **New byte-count formula: `315 + 4N`** (N = neutral mine count), exactly 4 bytes less than before.
  This is a **formula, not a size** — it turns "the file is N bytes" into an assertion you can check
  per match, and the device logs did match it on all 9 multiplayer rounds.
- **Regenerated templates (measured)**: Canyon **335 → 331**; FullyOpen · ObstacleOpen · Outer ·
  ThreeLane **343 → 339** each. `_Reference/MapTemplateSource/*.md` (5 files) are **tool output**, not
  hand-written docs, and were regenerated by the same run.
- 🔴 **The regeneration did not need Unity.** The plan had it down as "user work in the editor", but
  `MapFallbackTemplateFactory` is **pure C#**, so the main session ran it headless under `mono`.
  **Before handing a step to the user because it "needs the editor", check whether the type actually
  touches `UnityEngine`** — this project already keeps `Domain/Map/**` buildable with `mcs`/`mono`
  (see [hex-grid.md](hex-grid.md)).
- **What mono could verify**: validator self-check PASS · fallback factory self-check PASS ·
  **500/500 generate→encode→decode round trips PASS** · **500/500 client-side D-method restore PASS**,
  all at `MapVersion=2`.
- ⚠️ **What mono could NOT verify**: everything touching `UnityEngine`, and the `GameConfig.asset`
  edit. Those were confirmed **only by the device run** — keep the two kinds of evidence separate.
- **Docs went first, on purpose.** Deleting the code first would create "a rule that demands a feature
  the code no longer has", and `Tools/check_docs.py` **cannot see that class of drift** (a rule with
  zero references is still a syntactically fine rule).

## 재경기 맵 A~D — 「수락 즉시 씬 재로드」 사이에 맵 준비를 끼워 넣기 (2026-09-15)

> 3단계 I 가 **최초 경기**의 씬 전환 게이트를 만들었고, 여기서 같은 게이트를 **재경기**에도 쓴다.
> 🔴 **D 커밋 하나에서 처음으로 재경기 동작이 바뀐다(A·B·C 는 동작 무변경).**
> 선행: T1~T3(맵 테스트 모드 삭제)은 이 작업 전에 끝나 있었다.

**바뀐 파일 5개**: `Infrastructure/Network/NetworkGameManager.cs`(A·B) ·
`Infrastructure/Network/NetworkMapTransfer.cs`(B) ·
`Infrastructure/Network/NetworkGameEndController.cs`(C·D) ·
`Application/Events/GameEvents.cs`(C) · `Presentation/UI/GameEndUI.cs`(C).
**신설 파일 0개 · 씬/프리팹/에셋 0건 · 새 `LogEvent` 키 0개.**

### 배선 전체 모양 (재경기 쪽)

```
[결과 화면] 수락 / 양측 동시 요청
  └─ NetworkGameEndController.BeginRematchMapPreparation()      ← 종전엔 여기서 StartRematch() 직행
       └─ NetworkGameManager.BeginRematchMapTransfer(성공콜백, 실패콜백)
            └─ BeginMapTransferRound(Rematch, ...)   ← 최초 경기와 **같은 본체**
                 ├─ 프리팹 동적 Spawn(결과 화면 위) → NetworkMapTransfer
                 └─ BeginHostMapTransfer(MapRootSeed.Create(), Rematch)
       성공 → StartRematch()            (🔴 그 메서드는 한 줄도 안 고쳤다 — despawn 루프 포함)
       실패 → HandleRematchMapFailed()  → _rematchRequesterId 초기화 + NotifyRematchMapFailedClientRpc()
                                          → GameEvents.OnNetworkRematchMapFailed
                                          → GameEndUI.RestoreRematchButton()
```

### 🔴 A — 진입점을 가를 때 지킨 것 (다음에 같은 모양을 또 만들 것이다)

- **`BeginMapTransferAndLoadGameScene()` 의 이름·시그니처를 그대로 뒀다.** 호출부
  `BattleViewModel.OnClientConnected` 가 무변경 = **최초 경기 회귀 면적 0**. 본문만
  `BeginMapTransferRound(roundKind, onSucceeded, onFailed)` 로 옮겼다(3단계의
  `PrepareAndProjectMap` 분할 + 래퍼 유지와 같은 형태).
- **결말에 무엇을 할지는 「필드로 들고 있는 콜백 2개」**(`_mapTransferSuccessAction` ·
  `_mapTransferFailureAction`). 전송은 여러 프레임에 걸쳐 일어나 결말이 한참 뒤에 오므로,
  회차를 시작한 쪽이 넘겨 준 것을 이 클래스가 들고 있어야 한다.
- 🔴 **결말 자리에서 「먼저 꺼내 두고 필드를 비운 뒤 부른다」.** 성공 콜백 안에서 씬이 재로드되는
  등 무슨 일이 일어날지 모르는데, 그 안에서 같은 필드를 다시 읽으면 지난 회차 값이 보인다.
- 🔴 **성공 콜백이 없으면 `LoadGameScene()` 으로 폴백하지 않는다.** 누가 시작한 회차인지 모르는 채
  씬을 넘기면, 재경기였을 경우 `StartRematch()` 의 정리 절차를 건너뛴 전투 씬이 열린다.
- 🔴 **실패는 기존 `OnMapTransferFailed` 이벤트를 재경기에 쓰지 않는다.** 그 이벤트의 구독자는
  **로비 UI(`BattleViewModel`)** 이고 재경기 실패는 **결과 화면**이 받아야 한다.
  → `_mapTransferFailureAction != null` 이면 그쪽으로만, null 이면 종전대로 이벤트로.
- **중복 요청 가드에서도 이번 요청의 실패 콜백은 부른다.** 안 부르면 재경기가 「수락했는데 아무 일도
  안 일어나고 버튼도 잠긴 채」 남는다. 최초 경기는 `onFailed == null` 이라 종전과 완전히 같다.
- **콜백 2개를 비우는 자리 4곳**: 성공 결말 · `FailMapTransferGate` · `OnDestroy` ·
  `DisconnectAsync`/`BackToLobby`(`_mapTransferInProgress = false` · `MapHandoff.Clear()` 와 같은 줄).

### B — 회차 표식 `Round=` (새 로그 키를 만들지 않기 위한 필드)

- 신설 `public enum MapTransferRoundKind { First = 0, Rematch = 1, Probe = 2 }`(`NetworkMapTransfer.cs`).
  🔴 **동작을 가르지 않는다. 로그에만 쓴다.** 결말 키를 나누면 전송 성공/실패 집계가 두 벌로 갈라지므로
  (규칙 16 — 두 경기가 같은 전송 경로), **둘을 가려내는 수단이 이 필드 하나뿐**이다.
- **`BuildTransferLogData` 의 `data` 안에 `Round=` 를 넣었다**(`extraFields` 가 아니라).
  이유: 그 메서드는 이미 `sendCount`·`chunkCount`·`totalBytes`·`mapVersion` 을 `IsServer ? host : client`
  로 갈라 싣는다. 같은 모양으로 한 줄 더 넣으면 **호출부 8곳을 하나도 건드리지 않는다** —
  호출부를 고치는 방식은 「한 자리를 빠뜨린다」는 바로 그 사고(아래)를 다시 부른다.
- 🔴 **`_hostRoundKind` 는 `StartHostRound` 의 두 자리 모두에서 갱신한다**(정상 분기 + 용량 초과
  즉시 실패 분기). `_hostIsProbe` 가 3단계 I 에서 정확히 한 자리를 빠뜨려 고쳐진 전례가 있다.
  **실측 확인 방법**: `grep -n "_hostIsProbe = \|_hostRoundKind = "` 가 **각각 2건**이어야 한다.
- **표식을 시작 통보 RPC 로 Client 에도 보낸다**(`MapPrepareBeginClientRpc(..., int roundKind)`).
  Client 도 자기 결말 로그를 남기므로(성공 · `MapClientVerificationFailed`), Client 로그 파일만 보고도
  어느 경기의 전송이었는지 알 수 있어야 한다. **enum 이 아니라 int 로 싣는다** —
  같은 파일 `MapReadyServerRpc` 가 error code 를 int 로 싣는 것과 같은 이유(기본 타입만 쓴다).
- ⚠️ **`_clientRoundKind` 는 `ResetSession()` 에서 되돌리지 않는다** — 회차마다 시작 통보가 반드시
  덮어쓰므로, `First` 로 되돌리면 모르는 값에 거짓을 채워 넣는 셈이다(`_clientIsProbe` 와 다른 판단).
- ⚠️ **`BuildMapPreparationLogData` 에는 `Round=` 를 넣지 않았다.** 그 필드 집합은
  `Bootstrap/GameBootstrapper.Map.cs` 의 같은 이름 메서드(싱글 경로)와 **반드시 같아야** 하고,
  한쪽만 늘리면 같은 키(`MapPreparationSucceeded` 등)의 집계가 조용히 갈라진다.
  → **결과: `MapPreparation*` 3종 키에는 회차 표식이 없다.** 그 회차가 재경기였는지는 바로 뒤에 오는
  개발 축 「맵 전송 회차 시작」 줄의 `Round=` 로 가린다.

### C — 실패 통보 채널을 새로 판 이유

- 신설 `GameEvents.OnNetworkRematchMapFailed`(`Subject<Unit>`). 🔴 **기존 「거절」 이벤트를 재사용하지
  않았다** — 거절 팝업은 *"상대방이 재경기를 거절하였습니다"* 를 띄운다. 맵 실패에 그 문구가 뜨면 거짓말이고,
  한 채널로 합치면 나중에 갈라낼 수 없다.
- `NotifyRematchMapFailedClientRpc()` 는 **대상 지정 없이 양쪽 모두**에게 간다(거절 알림이 요청자
  한 쪽에만 가는 것과 다르다). 수락한 쪽도 「수락했는데 아무 일도 안 일어난」 상태이기 때문이다.
- **`_rematchRequesterId = ulong.MaxValue` 로 되돌린다**(규칙 M-3 *"rematch pending 상태를 초기화"*).
  🔴 안 되돌리면 다음 요청이 **「상대도 이미 요청했다」 분기**로 빠져 맵 준비 없이 곧바로 시작된다.
- 🔴 **실패 경로에서 `MapHandoff` 를 건드리지 않는다.** 실패 회차는 `Set()` 을 부르지 않으므로
  **아무것도 안 하는 것이 곧 「기존 맵 정의 유지」**다. 지우면 이미 확정된 값까지 날아간다.
- **범위 밖(결함 아님)**: 실패 팝업·문구 · 대기 중 표시 · 자동 로비 복귀 카운트다운 재시작.
  ⚠️ 그래서 **규칙 M-3 세 조항 중 「countdown 전체 길이 재시작」은 미충족으로 남는다.**

### D — 뒤집는 자리와 그때 지킨 것

- `AcceptRematchServerRpc` 와 `RequestRematchServerRpc` 의 **상호 동의 분기 두 곳을 반드시 함께**
  고친다. 한쪽만 고치면 「수락으로 시작한 재경기는 새 맵인데 양측 동시 요청은 빈 맵」이 된다.
  두 자리 모두 `// StartRematch();` 로 **주석 비활성화** + 표식 `[재경기맵 대체 대기]`(grep 2건).
  **[🔴 2026-09-15 correction — the line above is kept as written: those 2 markers were **removed
  later the same day; `grep -rc "재경기맵 대체 대기" Assets/_Project/Scripts --include=*.cs` is now **0**.
  What was deleted is **9 comment lines only, with 0 lines of behavioural diff** (`git diff --numstat`
  = **0 added / 9 deleted**, every one starting with `//`): the marker comments in the two branches
  (4 + 3 lines) plus the disabled `// StartRematch();` in each. `GameLog.Dev.Info(...)` ×2,
  `BeginRematchMapPreparation()` ×2 and the whole `StartRematch()` body incl. the despawn loop are
  unchanged. Basis: `Assets/_Project/Docs/WORKFLOW.md` [4] (delete the commented-out original after
  the user's test passes, before the doc update) — the 2026-09-15 device test met that condition.
  🔴 **Limits — the Unity editor compile was never confirmed** (this file depends on `Unity.Netcode` ·
  `UnityEngine`, so it cannot be built headless) **and no rematch was re-run after the removal.**
  "Only comments were deleted, so behaviour cannot change" is a **judgement, not an executed check**.]**
- **매니저 탐색은 `FindFirstObjectByType<NetworkGameManager>()`** — 이 프로젝트의 관습이다
  (`LobbyUI` · `LobbyRootView` · `GameEndUI` 가 같은 방식). **새 정적 홀더를 만들지 않았다.**
  `NetworkGameEndController` 는 이미 `OnNetworkSpawn`(서버)에서 캐시해 두므로 그것을 먼저 쓴다.
- 🔴 **매니저를 못 찾으면 실패 처리한다. 절대 `StartRematch()` 로 넘어가지 않는다** —
  맵을 만들 주체가 없는데 씬만 재로드하면 정확히 지금 고치려는 그 버그(빈 전장)가 재현된다.
- ✅ **정리 루프가 저절로 맞아떨어진다**: 전송 객체를 **결과 화면 위에서 새로 스폰**하므로
  `StartRematch()` 의 「동적 스폰 `NetworkObject` 전수 Despawn」 루프가 **동적 스폰이라는 이유 하나로**
  그 객체를 정상 정리한다. 🔴 **그 루프에 예외를 파지 않는 것이 이 설계를 고른 이유 자체다.**
- **전투 씬이 꺼내 쓰는 쪽은 신규 작업 0건** — `GameBootstrapper.PrepareAndProjectMap()` 의 멀티 분기
  (`IsNetworkMode()` → `ProjectHandedOverMap()` → `MapHandoff.TryTake`)가 재경기에도 그대로 탄다.

### 검증 — 무엇이 확인됐고 무엇이 안 됐나

- 🔴 **이 환경에서 5개 파일 전부 컴파일 불가**(`UnityEngine` · `Unity.Netcode` 참조).
  확인한 것은 ① 주석·문자열을 걷어낸 **중괄호 개폐 균형** ② 시그니처 변경의 **호출부 전수 grep**
  ③ **`mcs`/`mono` 하네스**로 옮겨 적은 회차 상태 기계(13 assert ALL PASS) 뿐이다.
- 🔴 **하네스가 확인한 불변식**(그대로 다시 쓸 수 있다):
  최초 성공→씬 로드 1회·로비 실패 0회 / 최초 실패→씬 0회·로비 1회 /
  재경기 성공→`StartRematch` 1회·로비 채널 0회·`LoadGameScene` 0회 / 재경기 실패→`StartRematch` 0회 ·
  복원 1회 / **실패 뒤 늦은 성공 통보→재경기 시작 0회**(규칙 14 보존) /
  진행 중 중복 요청→재경기만 통보 1회, 최초는 종전대로 무시 /
  **재경기 회차가 끝난 뒤 최초 경기 회차가 지난 콜백을 쓰지 않는다** /
  프리팹 미배선→재경기도 반드시 통보 / 프로브→게이트 통보 0회.
  하네스 위치: 이 세션의 scratchpad(`RoundGateHarness.cs`) — 리포지토리에 넣지 않았다.
- ⚠️ **실기에서 관측 불가능한 것**: 실패 시 상태 복원(정상 경로에서 실패가 안 난다) · 폴백 템플릿 ·
  timeout/재전송. **체크리스트에 넣지 말 것**(`.claude/mistakes.md` 2026-09-09).

**[🔴 2026-09-15 added — the lines above are kept as written; this block records what the user's device test came back with.]**

- ✅ **The build shipped and ran. Multiplayer 9 matches, all PASS** (2 first-match + **7 consecutive
  rematches**), editor + SM-S901N. All 9: `HashMatch=True` · `ResendCount=0` · `ErrorCode=None` ·
  `UsedFallback=False` · `MapVersion=2` · `ChunkCount=1`. **9 distinct seeds, 9 distinct hashes.**
  Byte counts matched **`315 + 4N`** (N = neutral mine count) on all 9 — see the T1~T3 section above
  for where that formula comes from.
- ✅ **`Round=` landed in all three places it was meant to**: host "맵 전송 회차 시작", client
  "시작 통보 수신", and **both sides'** `MapTransferSucceeded`. This is the direct evidence that
  putting the field in `BuildTransferLogData` (rather than at the call sites) covered every site.
- ✅ **The despawn-loop bet paid off.** Spawning the transfer object on top of the result screen and
  letting `StartRematch()`'s generic dynamic-spawn despawn loop clean it up worked for 7 rematches in
  a row — **no exception carved into that loop, and none needed.**
- ✅ **Team/race survived every rematch** (editor as client: `Team=Red, BlueRace=0, RedRace=1` on all 8).
- ✅ **Cost of the inserted step**: map prep `ElapsedMs=0~3`, spawn → transfer complete **99~134ms**.
  `[ERROR]` **0** across the whole new-build window on both sides.
- ✅ **Singleplayer did not regress**: 2 matches, `[Map/GameBootstrapper]` local path, `MapVersion=2`,
  `AttemptCount=1`, `UsedFallback=False`, distinct hashes, `[ERROR]`/`[WARN]` **0**.
- 🔴 **Still unverified on device, and it must not be written up as done** — the three paths listed
  above never fired: **failure-path state restore · fallback template · timeout/resend.** 11/11
  matches succeeded. The harness proved the state machine; **the device proved only the happy path.**
- ⚠️ **Same map archetype came up back to back twice** (#3·#4 Canyon, #7·#8 ObstacleOpen). Different
  seed, mine count and hash each time, so they are **different maps**. The user has ruled that
  randomness producing a repeat is **not a defect and no avoidance check is to be added** — do not
  "fix" this.
- 🔴 **`[재경기맵 대체 대기]` (2 hits in `NetworkGameEndController.cs`) is still there.** WORKFLOW [4]
  says the commented-out original is deleted **after the user's test passes and before the doc update**;
  the test passed on 2026-09-15 but the doc round touched no code. It is a **leftover chore, not a
  defect** — a roadmap row now tracks it. Verify with `grep -c "재경기맵 대체 대기"` → must reach **0**.
  **[🔴 2026-09-15 correction — the lines above are kept as written: **the chore is done.** Later the
  same day the 2 markers were deleted, so `grep -rc "재경기맵 대체 대기" Assets/_Project/Scripts
  --include=*.cs` now reads **0** and the verification above has reached its target. What went out is
  **9 comment lines only — `git diff --numstat` = 0 added / 9 deleted**, every deleted line starting
  with `//`: the marker comments in both branches (4 + 3) plus the disabled `// StartRematch();` in
  each. **0 lines of behavioural diff**; `GameLog.Dev.Info(...)` ×2, `BeginRematchMapPreparation()` ×2
  and the whole `StartRematch()` body incl. the despawn loop are untouched. Ground for the deletion is
  WORKFLOW [4] itself, whose condition (user test passed) was met on 2026-09-15.
  🔴 **Not yet confirmed: the Unity editor compile.** This file depends on `Unity.Netcode` /
  `UnityEngine`, so it cannot be built headlessly — "comments only, therefore behaviour cannot change"
  is a **judgement from the diff, not something that was executed**. 🔴 **Nor was the rematch re-run on
  a device after the deletion.** Do not read "removal complete" as "recompiled and re-verified".]**

### ⚠️ 이번에 발견했지만 고치지 않은 것 (범위 밖 — 보고만)

- `NetworkGameManager.cs` 에 **raw `Debug.Log` 3건**(매치메이킹 대기·참가 로그). `LogRules` 의
  「raw Debug.Log 금지」에 어긋나지만 이번 작업과 무관한 기존 코드라 손대지 않았다.
- `MapHandoff.cs` 의 *"이 메서드는 현재 호출자가 0건이다"* 주석(계획서 대체-4)은 여전히 사실이 아니다
  (실제 2건). **사용자 승인 대상**이라 고치지 않았다.

---

## Post-game leave notification, steps 4·5 (2026-09-21) — 「상대가 나갔다」 채널 + 정상 퇴장 통보

Rule source: `GameSystemRules/GameSystemRules_RandomMap.md` **규칙 17** (what counts as a leave, when to
tell) · `TechnicalDesignDocument.md` 「결과 화면 이탈 판정·통보 구조」 (the numbers: 판정 30s, 연결
타임아웃 60s). Screen wording/buttons are **not** here — that is `GameSystemRules_UI.md` D-1~D-6.

### Step 4 — transport connect timeout 30000 → 60000, **two scenes**

- `m_DisconnectTimeoutMS` is a **scene-serialized** UnityTransport field, so code defaults are irrelevant:
  `Assets/_Project/Scenes/Game.unity:45473` and `Lobby.unity:7479`. `Login.unity` has **no** UnityTransport
  (0 hits) — do not add one.
- 🔴 The value must stay **longer than the 30s leave verdict**, otherwise the transport kills the
  connection first and the notification has no wire to travel on (규칙 17 fixes the inequality direction,
  the TDD fixes the number).
- `m_HeartbeatTimeoutMS: 500` sits 3 lines above and is a **different knob** — do not touch it.
- Verification that actually proves "only that line moved": copy both scenes aside first, then
  `diff backup/X.unity Assets/_Project/Scenes/X.unity` → must print exactly one `45473c45473` /
  `7479c7479` hunk. A `grep -c` alone cannot show that nothing else changed.
  **[🔴 2026-12-07 correction — original kept: the line numbers `Game.unity:45473` / `Lobby.unity:7479` above were
  true on 2026-09-21 only.]** `grep -n` on 2026-12-07: `m_DisconnectTimeoutMS: 60000` is at **`Game.unity:47001`** and
  **`Lobby.unity:7481`** (`m_HeartbeatTimeoutMS: 500` at 46998 / 7478). Scene line numbers drift with every scene save —
  always re-`grep -n` the key, never trust a stored line number.
- ⚠️ Side effect recorded in the plan (R6): `ReconnectionHandler` only runs once the transport drops the
  connection, so **in-match** force-win now takes ~60+30s instead of ~30+30s. Not fixed here — user call.
  **[🔴 2026-12-07 correction — original kept: measured 2026-11-26 the remaining side noticed at 59.6~59.7s
  (`ProtocolTimeout`) → force-win ≈ 89.6s. The 30s grace is now disabled and the in-match verdict is the own 15s
  self-watch; the 60s transport timeout stays as a safety net only — see 「인게임 이탈 판정 1단계」.]**

### Step 5 — one channel, one notification path

| File | What was added |
|---|---|
| `Application/Events/GameEvents.cs` | `OnNetworkOpponentLeft` (`Subject<Unit>`, +37 lines) |
| `Infrastructure/Network/NetworkGameEndController.cs` | `NotifyLeavingResultScreen()` (public entry) → `NotifyLeavingResultScreenServerRpc()` → `NotifyOpponentLeftClientRpc()` (+104 lines) |
| `Infrastructure/Network/NetworkGameManager.cs` | `NotifyOpponentOfNormalLeave()` helper + its call inside `BackToLobby()` |

- 🔴 **One channel only, on purpose.** 정상 퇴장 and 무반응 이탈 differ in *how the server notices*, not in
  *what the screen must do*; Host leaving is absorbed by the same path (규칙 17 forbids a Host-only route).
  Step 6 (30s self-watch) will reuse `NotifyOpponentLeftClientRpc` as-is.
- **No payload** — 1v1, so "who left" carries no information. Same shape as `OnNetworkRematchDeclined`.
- **Application stays Netcode-free**: the channel carries `Unit`, never a ClientId.
- 🔴 **Placement inside `BackToLobby()` is load-bearing: between 3 (Lobby 퇴장) and 4
  (`ShutdownNetworkManager()`).** After step 4 the NGO connection is down and any RPC either throws
  *"Rpc methods can only be invoked after starting the NetworkManager!"* or is silently dropped — the
  normal exit would then look like an unresponsive leave to the opponent.
- ⚠️ **Unverified (R3)**: send and `Shutdown()` happen in the **same frame**. Whether the message
  actually leaves cannot be decided from code — needs a 2-device run ("does normal exit reflect
  immediately?"). The comment in the file says so; do not upgrade it to "works".

### How `NetworkGameManager` reaches the controller

`NetworkGameManager` is a plain MonoBehaviour (**no RPCs possible**) and is DontDestroyOnLoad, while
`NetworkGameEndController` is a **scene object inside `Game.unity`** — so an Inspector-serialized
reference is impossible (different scenes). Used `FindFirstObjectByType<NetworkGameEndController>()`,
which is the **mirror of the existing lookup** in `NetworkGameEndController.OnNetworkSpawn`
(`FindFirstObjectByType<NetworkGameManager>()`, cached once). It is a once-per-match path, not a tick.
`GameBootstrapper` does hold the controller via `[SerializeField] _networkGameEnd`
(`GameBootstrapper.cs:155`) but Infrastructure must not reach up into Bootstrap.
⚠️ This was a judgement call flagged to the caller for confirmation.

### Logging

All four new lines are **development axis** (`GameLog.Dev.Info/Warn`), so **no new `LogEvent` key** was
added (`ILogSink.cs` untouched). Dev-axis overloads take `(system, className, message, data = null)` —
the `LogEvent` argument only exists on the `GameLog.Ops.*` overloads.

## Post-game leave notification, step 6 (2026-09-21) — 30s self-watch on **both** sides

Rule source: `GameSystemRules/GameSystemRules_RandomMap.md` **규칙 17** — especially the
「2026-09-21 추가 (2차)」 block (①판정 주체 ②도달 확인 선행 ③측정 수단) · `TechnicalDesignDocument.md`
「결과 화면 이탈 판정·통보 구조」 and 「이탈 판정 절차」. Screen reflection is step 7, **not here**.

> **[2026-10-12 pointer — original kept (B-7)]** 「이탈 판정 절차」 was later moved verbatim from the TDD to `Assets/_Project/Docs/GameSystemRules/GameSystemRules_Network.md` 규칙 1. 「결과 화면 이탈 판정·통보 구조」 stayed in the TDD.

### 🔴 RTT cannot detect silence — the 1순위 option is dead, use a heartbeat (investigated, with sources)

The rule left 수단 open: 1순위 `NetworkGameManager.GetCurrentRttMs()` → `UnityTransport.GetCurrentRtt`,
2순위 result-screen heartbeat. **Investigated and chose the heartbeat.** Evidence (the package sources are
**not** in this checkout — no `Library/PackageCache`, and `packages.unity.com` is blocked by the egress
proxy — so they were read through GitHub code search of the mirrors):

- `com.unity.netcode.gameobjects/Runtime/Transports/UTP/UnityTransport.cs` — `GetCurrentRtt()` → private
  `ExtractRtt(NetworkConnection)` → returns `sharedContext->RttInfo.LastRtt` read out of the **reliable
  pipeline's shared buffer**. It is a **stored last measurement, with no timestamp of its own.**
- `com.unity.transport/Runtime/Pipelines/ReliableUtility.cs` — `rttInfo.LastRtt = …` is assigned **only**
  inside `internal static unsafe void StoreReceiveTimestamp(...)`, i.e. only when an **ack for a packet we
  sent** comes back. Nothing decays it, nothing zeroes it, nothing grows it while the peer is silent.
  That writer is `internal` → unreachable from our assembly, so the update time cannot be observed either.
- Therefore, when the opponent goes quiet, `GetCurrentRttMs()` **keeps returning a perfectly normal number**
  for the whole 30s window. (`ExtractRtt` does return 0 once the driver connection leaves `Connected`, but
  that is the transport timeout — `m_DisconnectTimeoutMS: 60000`, i.e. **after** the 30s verdict.)
- A "value stopped changing" heuristic does not work either: `LastRtt` is an int ms and only moves when NGO
  happens to send reliable traffic, so **"frozen because the peer is gone" and "frozen because nothing
  needed acking" are the same observation**. Transport-level heartbeats (`heartbeatTimeoutMS`, a connection
  layer feature) keep the link alive **without** touching the reliable pipeline, which makes it worse.
- 🔴 Reusable lesson: **a getter that returns a cached measurement is not a liveness signal.** Ask "who
  writes it, and can I see *when* it was written" before building a timeout on top of it.

### Shape of what was built (2 files, no scene work)

| File | What |
|---|---|
| `Infrastructure/Cloud/InternetReachabilityProbe.cs` (new) | plain C# class; `CheckAsync()` → `InternetReachabilityResult { Reachable, Unreachable, Skipped }`. One Cloud Save read (`Data.Player.LoadAsync({"nickname"})`), 10s cap via `Task.WhenAny(load, Task.Delay)`. Never throws. |
| `Infrastructure/Network/NetworkGameEndController.cs` | watchdog: `StartResultScreenLeaveWatch()` (called at the **end of `AnnounceWinnerClientRpc`**) → `ResultScreenLeaveWatchLoop()` (1s tick) → `ConfirmOpponentLeftAfterSilence()`; heartbeat pair `ResultScreenHeartbeatServerRpc` / `ResultScreenHeartbeatClientRpc`. |

- 🔴 **No `IsServer` gate on the watch path.** Start hook is `AnnounceWinnerClientRpc`, whose body runs on
  the Host too, so one call site starts the same watch on both peers. The **only** role branch is
  `SendResultScreenHeartbeat()`, because NGO offers just two directions (server→client `ClientRpc`,
  client→server `ServerRpc`). Judgement code is identical on both sides.
- 🔴 **Host must filter its own broadcast**: `ResultScreenHeartbeatClientRpc` starts with
  `if (IsServer) return;`. Without it the Host counts its own signal as the opponent's and **never** times
  out. (`ResultScreenHeartbeatServerRpc` carries the mirror-image `SenderClientId == LocalClientId` guard.)
- **Reachability first, verdict second.** `Reachable` is the *only* value that leads to a verdict;
  `Unreachable`/`Skipped`/faulted task all `continue` **without touching the connection**, and the silence
  timer is deliberately **not** reset (so the verdict lands the moment the internet returns while the
  opponent is still quiet). Retry gate `ResultScreenReachabilityRetryIntervalSeconds = 10f` keeps the probe
  off the per-second tick.
- **Verdict order is 「publish then shutdown」**: `GameEvents.OnNetworkOpponentLeft` → `NetworkGameManager
  .ShutdownNetwork()`. Shutting down first can despawn this component mid-method. The event is local, so
  ordering cannot affect the peer (unlike step 5, where the order guards an actual RPC send).
- **No broadcast on the unresponsive branch, on purpose** — both peers judge independently; the one peer we
  would notify is by definition the one not answering; and the verdict closes the connection anyway.
- **Step 5's RPCs untouched.** To avoid duplicate verdicts the watchdog instead **subscribes** to
  `GameEvents.OnNetworkOpponentLeft` in `OnNetworkSpawn` and stops itself when any notification arrives
  (its own verdict included). Zero edits inside `NotifyLeavingResultScreen*` / `NotifyOpponentLeftClientRpc`.

### Values, clocks, logs

- 🔴 Waiting values are **`private const` in the controller, not `[SerializeField]`** — a serialized field
  is written into `Game.unity` and **the scene value then beats the code default** (the `_autoReturnSeconds`
  30→60 case needed both places). 규칙 17 fixes 30s, so there is nothing to tune in the Inspector.
  ✅ Consequence: **step 6 needs no scene edit at all.**
- They share **no field** with `ReconnectionHandler._reconnectWaitSeconds` (different class, different
  clock, same number 30). Every watchdog log line carries `Clock=ResultScreenLeaveWatch` so the two 30s
  clocks are distinguishable in one file.
- All lines are development axis (`GameLog.Dev.*`) → **no new `LogEvent` key** (`ILogSink.cs` untouched).
  Nothing is logged per tick or per heartbeat; the heartbeat-send failure line is flag-limited to once
  per match.
- ⚠️ **Unverified (no Unity here)**: compilation, and every runtime behaviour. Two specific risks to watch
  on the first 2-device run — ⓐ our own `ShutdownNetwork()` reaches `HandleClientDisconnected`, which still
  fires `OnServerDisconnected` (`BackToLobby` never unsubscribes it), so a "연결이 끊겼습니다" popup may
  appear over the result screen; that belongs to step 7. ⓑ after `ForceWin()` the watchdog also runs and
  will judge at +30s — semantically right (the opponent really is gone) but it will emit a second
  `OnNetworkOpponentLeft`-shaped event path on that screen.

### 🔴 [2026-09-21 correction — the lines above are kept as written] the watch must NOT start on every end path

The section above says the start hook is *"the **end of `AnnounceWinnerClientRpc`**"*. **That was wrong and was
fixed the same day** (user-confirmed). It is kept, not deleted, because the mistake is the reusable part.

- **What broke**: `AnnounceWinnerClientRpc` has **three senders** — `OnGameEndServer` (normal end),
  `ForceWin()` (opponent's connection dropped), `ForfeitServerRpc()` (forfeit). Hooking the watch onto the
  RPC body armed it on **all three**. So a screen that was *already* won *because the opponent vanished*
  would, 30s later, judge "opponent left" **again**. User: *"상대 연결 끊김으로 승리처리했는데 왜
  결과화면에서 또 상대 끊김 처리를 해?"* Forfeit has the same shape (the forfeiter leaves right after).
- 🔴 **`isRandomMatch` cannot discriminate** — normal end in a custom game passes `false`, forfeit passes
  `false`. It means "hide the rematch button", it says nothing about *why* the match ended. Do not reuse it.
- **Fix — a separate ClientRpc, `BeginResultScreenLeaveWatchClientRpc()`, sent only from `OnGameEndServer`.**
  `AnnounceWinnerClientRpc`'s body no longer starts anything; `ForceWin` and the forfeit path simply do not
  send the new RPC (each carries a comment saying why).
- **Why a separate RPC instead of one more parameter**: the method already takes a `bool`, so a second one
  makes every call site read `(winnerTeamIndex, false, true)` — unreadable, and exactly how `isRandomMatch`
  became a trap. An independent message makes "arm the watch" visible **at the call site**, so the two paths
  that deliberately skip it are obvious. Signature of the existing RPC stays untouched (no risk to the
  other two senders).
- ✅ **Both-sides start is preserved**: the new RPC's body runs on the Host too, so one server-side send
  starts the identical watch on Host and Client, and the watch path still has **no `IsServer` guard**
  (per-method audit: the only `IsServer` in that path are the send-direction branch in
  `SendResultScreenHeartbeat` and the host self-filter in `ResultScreenHeartbeatClientRpc`; two more
  occurrences are log *field values*, not guards).
- ⚠️ **Known consequence, not a bug**: after a forfeit both players may sit on the result screen with the
  watch off, so a later unresponsive leave there is not detected. That follows from the user's confirmed
  decision (forfeit = same class as ForceWin) and is recorded here rather than worked around.
- 🔴 Reusable lesson: **before hooking behaviour onto an RPC/event body, enumerate its senders.** A hook on
  a shared message is a hook on every caller, and the flag that happens to be in scope is usually about
  something else entirely.

#### 🔴 [2026-09-21 second correction — same day, the block above is kept word for word] forfeit **does** arm the watch

The block above bundles forfeit with `ForceWin` (*"Forfeit has the same shape (the forfeiter leaves right
after)"*, *"after a forfeit both players may sit on the result screen with the watch off"*). **That judgement
was reversed the same day.** The premise was false, and the code said so already:

```
// 포기에 의한 정상 종료 — 재경기 신청은 가능하도록 isRandomMatch=false 전달.
AnnounceWinnerClientRpc((int)winnerTeam, false);
```

- **Forfeit means "I lose this match", not "I am leaving".** The rematch button is shown after a forfeit, so
  both players can stay on the result screen and trade rematch requests. Turning the watch off there
  recreated exactly what 규칙 17 exists to remove: *rematch requested → opponent force-quits → nobody
  notices → locked out until the auto-return countdown expires.*
- **Final rule — arm on «could the opponent still be there?»**: send
  `BeginResultScreenLeaveWatchClientRpc()` from **`OnGameEndServer` and `ForfeitServerRpc`** (two sites).
  **The only path that does not arm it is `ForceWin`**, because there the opponent's dropped connection *is*
  the reason for the win, so the opponent is certainly gone and a verdict would restate a known fact.
- One-sentence contrast to keep: **`ForceWin` = opponent certainly absent (absence caused the win);
  forfeit = opponent may well still be present.**
- 🔴 Reusable lesson: **do not infer a screen's lifetime from the name of the action that reached it.**
  "Forfeit" sounds like leaving; the code showed a rematch button. The premise was checkable in the same
  method, three lines above the call — check the neighbouring lines before accepting a rationale, including
  one handed down with the task.

#### ✅ [2026-09-30 실기 — 위 블록들은 한 글자도 지우지 않는다(B-7)] 무반응 감시가 **처음으로 실제 판정**을 냈다

Step 6 은 *"Unverified (no Unity here): compilation, and every runtime behaviour."* 로 적혀 있었다.
🔴 **그 미검증 한 줄 중 「판정 경로」가 2026-09-30 실기로 닫혔다.** 나머지(하트비트 전송 실패 로그 ·
위 ⓑ ForceWin 이중 경로)는 **여전히 열려 있다.**

실측 (에디터 = Client 쪽 · 기기 = Host 쪽. 내가 로그 원본에서 재실측했다):

| 시각 | 어디 | 무엇 |
|---|---|---|
| `23:19:16.786` | 에디터(Client) | 재경기 요청 수신 |
| `23:19:47.236` | 에디터 `[WARN]` | 상대 신호 끊김 — **판정 전에 내 인터넷 도달을 먼저 확인** |
| `23:19:47.529` | 에디터 `[WARN]` | **무반응 이탈 확정** · `SilenceSeconds=30.1` · `Clock=ResultScreenLeaveWatch` · `IsServer=False` |
| `23:20:17.638` | 에디터 | 30초 재시작분 만료 → 로비 복귀 (30.109초) |
| `23:19:19.709` | 기기(Host) | 감시 중단 · `Reason=` 은 「네트워크 디스폰」 |

- 🔴 **이전 회차들의 실기는 전부 「정상 퇴장 통보」 경로였다.** 이번 조건은 **앱 강제 종료**라 통보를 보낼 수
  없고, 그래서 **자체 감시가 대신 판정했다.** ✅ 즉 step 5 의 설계 근거(*자체 감시는 통보가 오지 못한 경우를
  받는 그물이며 대체 관계가 아니다*)가 **실측으로 확인됐다** — 두 경로가 서로를 대신한다는 뜻이 아니다.
  🔴 **이 경로는 이번이 첫 발화다**(규칙 D-6 단계 8 도 함께 첫 발화).
- ✅ **「양쪽이 각자 돌린다(서버 전용 금지)」가 여기서 값을 했다**: 판정을 낸 쪽이 **Client(`IsServer=False`)** 다.
  서버 전용 설계였다면 **Host 가 사라진 이 상황에서 아무도 판정하지 못했다.**
- ⚠️ **도달 확인이 판정을 약 0.3초 늦춘다**(`.236` → `.529`). 30초 시계에 비해 무시할 만하고,
  그 0.3초가 **오판을 막는 값**이다(규칙 17 이 「이탈 판정 = 연결 종료」라 오판 비용이 크다).
- 🔴 **이 경로의 화면 쪽(요청 창 자동 닫힘 · 알림 창 · 막이 남지 않음)은 로그가 아니라 육안 등급**이다 —
  상세는 [ui-system.md](ui-system.md) 「경기 종료 후 UI」 마무리 회차 (7).

## `ForceWin` never published `OnGameEnd` on the Host (fixed 2026-09-21) — a pre-existing hole, 3rd instance of one pattern

`NetworkGameEndController.ForceWin(int)` (opponent's connection dropped → forced win) called
`AnnounceWinnerClientRpc` and nothing else. That RPC publishes `GameEvents.OnGameEnd` **inside a
`!IsServer` block**, so on the Host the publish never happened:

| peer | `!IsServer` | result |
|---|---|---|
| Client | true | `OnGameEnd` published → result screen shows |
| Host | false | nothing published → **no result screen, and combat keeps ticking** |

- 🔴 **The missing publish has two victims, not one.** `GameEndUI` is the obvious one; the second is
  `NetworkCombatController`, which *subscribes* to `OnGameEnd` to stop the server combat tick
  (`_combatStopped`, see 「게임 종료 후 서버 틱 정지」 above). So a missing publish is not only a UI bug —
  **the match physically keeps running on the authoritative side.**
- **Log signature of the bug** (how it was proven from a real run, `_Logs/_editor/2026-09-22/RuntimeLog.txt`):
  the line `[Network/NetworkCombatController] 게임 종료 — 전투 틱 정지` is present on the normal-end path and
  **absent** on the `ForceWin` path. A subscriber's own log line is the cheapest proof that a publish
  did or did not happen — cheaper than instrumenting the publisher.
- **Fix**: publish in `ForceWin`, **before** `AnnounceWinnerClientRpc`, exactly as the forfeit path already
  did (`TeamId winnerTeam = (TeamId)winnerTeamIndex;` — the same cast `AnnounceWinnerClientRpc` uses; no new
  conversion helper). `_announced = true` is set earlier in the method, so `OnGameEndServer` receiving this
  publish hits its own `_announced` guard and returns → no double announcement.
- **What the fix deliberately does NOT do**: it does not arm the result-screen leave watch. Publishing
  `OnGameEnd` and arming the watch are **independent** — the watch's only entry point is
  `BeginResultScreenLeaveWatchClientRpc`, still sent from exactly two sites (`OnGameEndServer`,
  `ForfeitServerRpc`). Verified: 0 calls inside `ForceWin`'s body.
- 🔴 **Reusable lesson (the pattern has now bitten three times in this one file: 2026-05-27 forfeit,
  2026-09-21 ForceWin, and the `!IsServer`-guard confusion noted in `MEMORY.md`): when a path bypasses
  `GameEndUseCase` and calls the announce RPC directly, it inherits none of the server-side side effects.**
  So whenever a fix is applied to one sender of a shared RPC, **enumerate the other senders right then** —
  the 2026-05-27 comment already described this exact cause and cure, and the sibling path stayed broken
  anyway because nobody listed the senders at that time. (Same enumeration habit as the step-6 correction
  above, in the opposite direction: there a hook was added to *all* senders when only some wanted it.)
- ⚠️ **Unverified**: compilation (no Unity/`Unity.Netcode` here — this file cannot be built headless) and
  runtime. Static checks only: brace balance 65/65 after stripping comments/strings, publisher count
  4 → 5 repo-wide, watch-RPC send sites unchanged at 2.

---

## 결과 화면 재경기 — 역할(Host/Client) 비대칭 제거 (2026-09-22)

**What was asymmetric.** In the window where the opponent is already gone but this side does not know yet
(up to 30s), pressing *accept rematch* behaved differently by role:
- accepter = **Host** → `AcceptRematchServerRpc` goes **to itself**, so it ran → `BeginRematchMapPreparation()`
  built and started sending a new map **for someone who is no longer there**, failing on response timeout.
- accepter = **Client** (Host already gone) → the ServerRpc **evaporates** → nothing happened at all.

Players cannot tell whether they are Host or Client, so a role-dependent screen is a defect by itself
(`TechnicalDesignDocument.md` 「🔴 최상위 원칙」).

> **[2026-10-12 pointer — original kept (B-7)]** The 「🔴 최상위 원칙」 section cited above was later moved verbatim from the TDD to the first section of `Assets/_Project/Docs/GameSystemRules/GameSystemRules_Network.md` (unnumbered).

### The three mechanisms added

1. **Server-side gate `_opponentLeftJudged`** (`NetworkGameEndController`). Once the server knows the
   opponent left, `RequestRematchServerRpc` and `AcceptRematchServerRpc` return early. **This is what stops
   a Host from preparing a map for an absent opponent.**
   Set in **two** places, on purpose:
   - `OnOpponentLeftSignal()` — the renamed handler of the existing `GameEvents.OnNetworkOpponentLeft`
     subscription (it used to be an inline lambda that only stopped the watch). This one channel already
     absorbs **both** leave branches (normal exit RPC + self-judged silence), so subscribing to it is the
     only place that catches both.
   - `NotifyLeavingResultScreenServerRpc` — the server learns directly, and that path can `return` before
     sending the ClientRpc when `otherClientId == ulong.MaxValue`, so the flag would otherwise never be set
     there. Cleared in `OnNetworkDespawn` next to `_rematchRequesterId` (a rematch reloads the scene, and a
     stale flag would block the *next* match entirely).
2. **New ClientRpc `NotifyRematchAcceptedClientRpc`** → new channel `GameEvents.OnNetworkRematchAccepted`.
   Sent from `AcceptRematchServerRpc` **before** `BeginRematchMapPreparation()` — if preparation fails
   immediately it emits its own failure notice, and a later accept notice would make the screen read
   「실패 → 준비 중」 backwards. Not narrowed to one target, same reason as
   `NotifyRematchMapFailedClientRpc`; Host receives it because ClientRpc bodies run locally on the server.
3. 🔴 **`SendAcceptRematchSafely()` — the non-obvious one.** `OnLocalRematchAccepted` is now the **only
   local rematch channel with two subscribers** (this controller + `GameEndUI`). UniRx `Subject` calls
   observers in sequence and **an exception in an earlier observer stops the later ones**. The exception
   that can occur here (`"Rpc methods can only be invoked after starting the NetworkManager!"`, thrown when
   the connection is already going down) happens in **exactly the scenario being fixed**, so an unguarded
   send would keep the original symptom "accept does nothing". Wrapped in try/catch, logged once.
   Same precedent as `SendResultScreenHeartbeat` in this file. The request/decline channels have a single
   subscriber each, so they are deliberately left unwrapped.

### Deliberately NOT implemented

- **Cancelling an in-flight map preparation.** 2026-09-22 log measurement (handed over by the main session,
  not re-measured here): `무반응 이탈 확정` → `NetworkManager Shutdown 완료` → `맵 전송 객체 디스폰` land
  within 0.01s of each other — the leave judgement tears down the connection and the transfer object with it.
- ~~Notifying acceptance on the **mutual-consent** branch (`RequestRematchServerRpc`'s second request). The
  spec scoped the notice to `AcceptRematchServerRpc` only. That branch stays symmetric between roles
  (both sides pressed *request*), so it does not reintroduce the asymmetry — but the status line is not
  shown there. **Flagged to the main session, not decided here.**~~
  **[🔴 2026-09-22 user decision — original struck through, not deleted]** The user decided the opposite:
  `RequestRematchServerRpc`'s mutual-consent branch **does** send `NotifyRematchAcceptedClientRpc()`, before
  `BeginRematchMapPreparation()`. Reasoning to keep: **the moment the server holds both sides' signals IS the
  "agreed" moment**, and what follows (build, send, verify a map) is identical to the accept-button path — so
  the screen must be identical too. Leaving it out meant the same 「맵 준비 중」 showed a status line on one
  path and not the other, **and the timer never stopped on this path**, so one side could walk to the lobby
  mid-preparation. 🔴 **Reusable rule: two code paths that end in the same state must emit the same notice —
  do not let "the spec only named one of them" leave the other silent; report it instead.**

⚠️ **Unverified**: compilation (this file needs `Unity.Netcode`/`UnityEngine`; cannot be built headless here)
and runtime. Static checks only — brace balance 72/72 after stripping comments/strings.


### Failure now has one screen, not three (2026-09-22, user decision)

There are **three** ways a rematch fails to happen, and the user **cannot tell them apart and does not need
to** — all three mean 「재경기가 안 됐다」. So all three end in **one** screen (see `ui-system.md` for the
UI side). The Infrastructure side contributes one of them:

- 🔴 **`SendAcceptRematchSafely`'s catch no longer swallows silently** — after its Warn it publishes
  `GameEvents.OnNetworkRematchMapFailed` **locally**. No new channel: that channel exists and `GameEndUI`
  already subscribes to it.
- ⚠️ **Why local publish and not the RPC** — the channel's normal producer is
  `NotifyRematchMapFailedClientRpc` (server → all). But the reason control reached this catch is that
  **an RPC could not be sent**, so failure cannot be announced by RPC. The audience is also just this one
  screen; the opponent is unreachable by definition. The comment in the catch says all of this, because the
  next reader will ask "why isn't this an RPC here".
- 🔴 **Infrastructure still never calls Presentation directly** — the existing `GameEvents` channel is what
  keeps the layer direction intact. Do not "simplify" this into a `UIManager`/`GameEndUI` call.

---

## 개발용 강제 실패 플래그 + 실패 사유를 화면까지 나르기 (2026-09-24)

Rule source: `GameSystemRules_RandomMap.md` **규칙 18**(사유에 따라 문구를 가른다 · 새 이벤트/새 로그 키 금지)
· **규칙 16**(재전송은 timeout·조각 불완전 수신뿐). Plan: `_Tasks/2026-09-16/06_27_post-game-leave-ui/Plan.md` §8.

**Files**: `Infrastructure/Debug/ForcedMapTransferFailure.cs`(신규, 파일 전체 `#if UNITY_EDITOR`) ·
`Assets/Editor/Debug/ForceRematchMapFailureMenu.cs`(신규) ·
`Infrastructure/Network/NetworkMapTransfer.cs` · `Infrastructure/Network/NetworkGameManager.cs` ·
`Infrastructure/Network/NetworkGameEndController.cs` · `Application/Events/GameEvents.cs` ·
`Presentation/UI/GameEndUI.cs`. **씬·프리팹·에셋 0건.**

### A. 강제 실패 플래그 — 되풀이해서 쓸 수 있는 형태

- 🔴 **에디터 메뉴 스크립트는 런타임 코드를 참조할 수 있지만 그 반대는 불가능하다.** `Assets/Editor/**` 는
  `Assembly-CSharp-Editor` 로 컴파일되고 그 어셈블리는 `Assembly-CSharp` 를 참조한다 — **역방향 참조는 없다.**
  그래서 플래그의 **저장소는 런타임 어셈블리에 두고**(`Infrastructure/Debug/`, 파일 전체 `#if UNITY_EDITOR`)
  **메뉴만 `Assets/Editor/` 에** 둔다. 이 분리를 모르고 홀더를 `Assets/Editor/` 에 만들면
  전송 계층이 그 타입을 볼 수 없어 컴파일이 깨진다.
- **저장은 `EditorPrefs`**(키 `Hexiege.Debug.ForcedRematchMapFailure.ErrorCode`, 값은 `MapTransferErrorCode` 정수).
  🔴 `[SerializeField]` 로 두지 않은 이유 둘: ① 이 프로젝트에서 **직렬화 값이 코드 기본값을 이겨서 두 번 물렸다**
  (`_autoReturnSeconds` 30→60) ② **켠 채로 커밋되면 다른 사람도 실패를 겪는다.** EditorPrefs 는 씬 파일 밖이다.
- 🔴 **「읽고 지우기」를 한 메서드(`TryConsume`)로 묶었다** — 읽기와 끄기를 나누면 호출부가 끄는 것을 빠뜨려
  **모든 재경기가 계속 실패**하게 된다. 선례는 `MapHandoff` 의 「읽고 비운다」. **자동 해제가 일어나는 자리는
  `TryConsume` 안 하나뿐이다.** 상태를 볼 수단(메뉴 「현재 설정 확인」)을 함께 둔 이유는 **예약이 화면 어디에도
  보이지 않기 때문**이다.
- **주입 지점은 `NetworkMapTransfer.StartHostRound` 의 정상 분기 끝**(회차 로그 다음, `SendHostPackage` 앞).
  그 자리에서는 `_hostRoundKind`·`_hostHash`·`_hostTotalBytes` 가 이미 채워져 있어 **실패 로그 필드가 진짜
  실패와 똑같이 나온다.** 조건은 `!isProbe && roundKind == Rematch` — **최초 경기를 실패시키면 로비에서
  게임이 시작되지 않아 테스트 자체가 불가능해진다.**
- **즉시 실패는 기존 결말 자리(`FailHostRound` + `ToOutcomeKey(code)`)를 그대로 탄다.** 새 실패 경로를 만들면
  「테스트에서 본 화면」과 「실제로 나는 화면」이 달라질 수 있어 도구의 의미가 사라진다.
  ✅ 뒤따르는 `BeginMapTransferRound` 의 `!started` → `FailMapTransferGate` **중복 통보는 이미 막혀 있다**
  (`_mapTransferGateSettled`) — 그 가드의 주석이 정확히 이 경우를 예상해 적혀 있었다.
- 🔴 **`ResponseTimeout` 만 즉시 실패시키지 않는다 — 실제 timeout 경로를 태웠다.** 회차를 정상적으로 보내고
  **Client 의 `MapReady` 응답만 무시**한다(`_forcedTimeoutNonce` 를 그 회차 nonce 로 기억 →
  `MapReadyServerRpc` 가 nonce 일치 시 `return`). 그러면 10초 → 재전송 1회(`MapTransferRetried`) → 다시 10초 →
  `ResponseTimeout` 실패가 **진짜 경로 그대로** 난다. 즉시 실패시키면 **재전송이 한 번도 일어나지 않아**
  결과 화면의 「맵 준비 한도」(`TransferTimeoutSeconds × (MaxResendCount + 1)`)가 두 창을 재는지 확인할 수 없다.
  ✅ Client 쪽 재전송 수신은 이미 구현돼 있어 손댈 것이 없었다(`isResend` 분기가 재조립기를 새로 만들고
  `_outcomeLogged` 를 유지해 결말 로그가 두 줄이 되지 않는다).
- **nonce 로 기억하면 비우는 코드가 필요 없다** — nonce 는 회차마다 1씩 올라가므로 지난 회차 값이 다음 회차에
  우연히 맞을 수 없다(0 은 어떤 회차에도 걸리지 않는다). `_hostIsProbe`/`_hostRoundKind` 가 「갱신 자리를
  빠뜨려」 물렸던 함정을 **구조적으로 회피**한 형태다.
- **로그**: 강제 실패는 `GameLog.Dev.Warn` + `Forced=<code>` 필드를 남긴다 — 나중에 로그를 보는 사람이
  **「진짜 실패」와 「강제 실패」를 구분해야** 한다. 새 `LogEvent` 키는 만들지 않았다(운영 지표는 진짜 실패의 것).
- ⚠️ **§8 확정 블록과 다른 선택 1건**: 확정 블록은 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 였는데
  **`UNITY_EDITOR` 만으로 좁혔다.** 근거 — 조작 수단이 에디터 메뉴뿐이라 실기기에서는 켤 방법이 없고
  (켤 수 없는 코드를 개발 빌드에 넣으면 죽은 코드다), 확정 블록의 의도(*"릴리스에서 통째로 사라진다"*)는
  좁을수록 더 강하게 충족된다. **문서 개정이 필요한 차이이며 문서는 건드리지 않았다.**

### B. 실패 사유를 결과 화면까지 나르기 (규칙 18)

- 🔴 **`GameEvents`(Application)에 `MapTransferErrorCode`(Infrastructure)를 담을 수 없다.** 그래서
  **Application 레이어에 사유 enum 을 따로 뒀다** — `RematchMapFailureCause { Unknown, OpponentDisconnected, Other }`
  + payload `NetworkRematchMapFailedEvent`. 열 가지 넘는 error code 를 **세 개로 접은** 이유는 규칙 18 의
  판정 기준이 **「연결 끊김인가 아닌가」 하나뿐**이기 때문이다. 전송 계층 enum 을 복사하면 두 벌이 언젠가 어긋나고
  화면은 그 차이를 쓰지도 않는다. **경계 변환은 `NetworkGameEndController.ToRematchFailureCause` 한 자리뿐.**
- 🔴 **`Unknown` 과 `Other` 를 굳이 가른 이유**: 「모른다」와 「알지만 연결 끊김은 아니다」는 **다른 사실**이고
  그 차이는 로그를 읽는 사람에게 필요하다. **화면 문구는 둘이 같다**(규칙 18).
  `MapTransferErrorCode.None` → `Unknown` 으로 보내는데, `None` 이 오는 경로는 **전송이 시작조차 못 한** 실패
  (`NotServer` · 프리팹 누락 · 중복 요청 · 매니저 없음)라 **전송 계층이 판정한 사유가 애초에 없다.**
- **Infrastructure 내부 콜백 타입을 `Action<string>` → `Action<string, MapTransferErrorCode>` 로 늘렸다**
  (`_mapTransferFailureAction` · `BeginRematchMapTransfer` · `BeginMapTransferRound` · `FailMapTransferGate`
  (기본값 `None`)). 🔴 **사유 문자열을 파싱해 가르지 않았다** — `"MapTransferFailed:Disconnected"` 를
  `Contains` 로 가를 수는 있지만 **로그용 문장에 동작을 의존시키는 것**이라 문장을 다듬는 순간 조용히 깨진다.
  ✅ **최초 경기용 `OnMapTransferFailed`(`Action<string>`, 구독자 `BattleViewModel`)는 손대지 않았다** —
  규칙 18 은 결과 화면 규정이라 로비에 적용되지 않는다(회귀 면적 0).
- **RPC 인자는 `int`**(`NotifyRematchMapFailedClientRpc(int cause)`). 같은 파일군의 관례
  (`MapReadyServerRpc` 의 error code, `MapPrepareBeginClientRpc` 의 회차 표식)를 따랐다. 🔴 **정의되지 않은
  정수가 오면 `Unknown` 으로 떨어뜨린다**(`ToKnownFailureCause`) — 서로 다른 버전의 빌드가 붙었을 때 모르는 값을
  「상대가 나갔다」로 단정할 위험을 막는다.
- 🔴 **로컬 발행 경로(`SendAcceptRematchSafely` 의 catch)는 `Disconnected` 가 아니라 `Unknown` 을 싣는다.**
  근거(`CLAUDE.md` 규칙 10): **못 보낸 이유를 모른다** — 상대가 나갔을 수도 있지만 **내 회선 문제일 수도 있다.**
  「상대방이 나가서」로 단정하면 **거짓을 말할 수 있다.** 같은 판단으로 **한도 만료 경로도 `Unknown`** 이다
  (무엇이 실패했는지 통보가 오지 않았다는 뜻 그대로다). 이 근거는 코드 주석에도 남겼다.
- ✅ **채널 수는 그대로다** — 발행처 **2곳**(ClientRpc · 로컬 catch) · 구독처 **1곳**(`GameEndUI`).
  규칙 18 의 *"새 이벤트도 만들지 않는다"* 를 지키느라 **타입만** 바꿨다.

### 검증 — 무엇이 확인됐고 무엇이 안 됐나

- 🔴 **Unity 컴파일은 확인 불가**(`UnityEngine`/`Unity.Netcode`/`UniRx`/`TMPro` 참조). 대신 **`mcs -langversion:latest`
  로 7개 파일을 함께 파싱**해 **구문 오류 0건**을 확인했다 — 남은 오류는 전부 `CS0246`/`CS0234`(없는 타입·네임스페이스)
  와 그 결과인 `CS0115` 뿐이다. ⚠️ **타입이 대부분 미해결이라 멤버 단위 검사(인자 개수·변환)는 끝까지 가지 않았다.**
  이 방법은 「구문은 맞다」까지만 증명한다. **되풀이해서 쓸 수 있는 기법이다**(기존 하네스보다 싸다).
  ⚠️ 부산물: `GameEvents.cs` 의 **기존** `= new();` 2줄이 mcs 에서 파싱되지 않는다(C# 9 target-typed new) —
  내 코드 문제가 아니며, 검사할 때는 사본에서 그 두 줄만 치환했다.
- **주석·문자열을 걷어낸 중괄호/괄호 균형** 7개 파일 전부 일치.
- ⚠️ **런타임 동작은 0건 확인.** 강제 실패가 실제로 발동하는지, 문구가 갈리는지 전부 **미검증**이다.
- ⚠️ **관찰(고치지 않음)**: 실패한 회차의 전송 객체는 **디스폰되지 않고 씬에 남는다**(기존 동작 —
  `CleanupMapTransferSubscription` 은 구독만 푼다). 강제 실패를 연속으로 쓰면 그 객체가 쌓인다. 객체마다
  회차 상태가 독립이라 교차 오염은 없고, 재경기가 성공하면 `StartRematch()` 의 despawn 루프가 정리한다.
  또 `ResponseTimeout` 경로에서는 **Client 만 `MapHandoff.Set`** 을 한 상태로 Host 가 실패한다 —
  이것도 진짜 timeout 과 완전히 같은 모양이라 그대로 두었다(**범위 밖**).

---

## 강제 실패 플래그 ④ — 「수락 전송 예외」 (2026-09-28, 구현만 · 실기 0회)

**무엇을 만들었나** — 재경기 실패 3경로 중 **①「서버로 수락을 아예 못 보냈다」만 재현 수단이 0건**이었다.
①이 나는 자리는 `NetworkGameEndController.SendAcceptRematchSafely()` 의 `try/catch` 이고,
🔴 **기존 강제 실패 3종은 「맵을 주고받는 단계」의 것이라 그보다 앞인 이 자리에 닿지 않는다.**

- 새 저장소: `Assets/_Project/Scripts/Infrastructure/Debug/ForcedAcceptSendFailure.cs`
  (`Arm` / `Disarm` / `IsArmed` / `TryConsume` — bool 하나, `EditorPrefs` 키
  `Hexiege.Debug.ForcedAcceptSendFailure.Armed`, 파일 전체 `#if UNITY_EDITOR`).
  같은 파일에 `ForcedAcceptSendException : System.Exception` 도 둔다.
- 메뉴는 **기존 파일에 ④를 추가**: `Assets/Editor/Debug/ForceRematchMapFailureMenu.cs`.
- 주입: `NetworkGameEndController.cs` `SendAcceptRematchSafely()` — `try` **안**,
  `AcceptRematchServerRpc()` **앞**.

### 되풀이해서 쓸 수 있는 판단 5가지

- 🔴 **「강제 실패 플래그를 하나 더」가 곧 「기존 플래그에 항목 추가」는 아니다.**
  `ForcedMapTransferFailure` 가 담는 값은 `MapTransferErrorCode`(**전송 계층 오류 코드**)다.
  이번 것은 전송 오류가 아니라 「RPC 발신 중 예외」이고 **전송이 시작되기도 전의 사건**이다.
  종류가 다른 값을 한 저장소에 섞으면 **「지금 켜진 것이 전송 실패인가 발신 실패인가」를 값만 보고 가를 수 없다.**
  → **저장소는 쪼개고, 패턴(EditorPrefs · 1회용 `TryConsume` · 파일 전체 에디터 가드)만 본뜬다.**
- 🔴 **저장소를 쪼개면 「현재 설정 확인」·「해제」는 반드시 합쳐야 한다.** 따로 켜지고 따로 꺼지면
  사용자는 **껐다고 믿은 채 계속 실패를 겪는다** — 확인 수단이 없는 것보다 나쁘다.
  `ShowCurrent` 는 켜진 것을 **전부** 한 줄씩 나열하고(둘이 동시에 켜질 수 있다),
  `DisarmMenu` 는 조건 없이 **둘 다** 지운다. 사용자가 보는 메뉴 묶음은 하나로 유지한다.
- 🔴 **던질 예외 타입은 「NGO 흉내내기」보다 「로그에서 가려지는 이름」이 낫다.**
  받는 `catch` 가 `e.GetType().Name` 을 로그에 싣기 때문에 **타입 이름이 그대로 로그에 뜬다.**
  전용 `ForcedAcceptSendException` 을 만든 근거 3가지: ① 이름 자체가 강제임을 말한다
  ② 🔴 **NGO 가 그 상황에서 던지는 예외의 정확한 타입을 확인하지 않았다 — 흉내내기는 그 자체가 추정(규칙 10)이고
  틀리면 오히려 덜 진짜 같아진다** ③ 「진짜 같음」은 `Forced=` 표식과 사전 Warn 으로 이미 확보된다.
  🔴 **중요한 것은 예외 타입이 아니라 「기존 catch 경로를 그대로 타는 것」이고, 그건 `try` 안에서 던지는 것으로 달성된다.**
- 🔴 **`catch` 에서 읽을 표식은 `try` 밖에 선언한다.** C# 은 `try` 안에서 선언한 변수를 `catch` 에서 못 본다.
  `string forcedMarker = "None";` 를 메서드 첫 줄에 두고 강제 분기에서만 덮어쓴다 →
  `Forced=None` 이면 진짜 실패, `Forced=ForcedAcceptSendException` 이면 강제.
  ⚠️ **이 한 줄 때문에 「플래그가 꺼져 있어도 로그 문자열이 달라진다」**(진짜 실패 줄에 `, Forced=None` 이 붙는다).
  의도된 변경이며 `NetworkMapTransfer` 의 *「진짜 실패와 강제 실패를 반드시 구분할 수 있어야 한다」* 와 같은 근거다.
- ✅ **`#if` 가 빠진 코드를 컴파일 없이 「엄격하게」 증명하는 법(재사용 가능).**
  스텁 하네스에 메서드 본문을 **그대로** 떼어 오고, 🔴 **에디터 전용 타입 스텁까지 `#if UNITY_EDITOR` 안에 넣는다.**
  그러면 릴리스 모드에서 본문이 그 타입을 **조금이라도 참조하면 `CS0246` 으로 깨진다** →
  깨지지 않으면 「릴리스 본문은 그 타입을 전혀 참조하지 않는다」가 증명된다.
  (이번에 `mcs` 로 두 모드 모두 OK. 스텁을 가드 밖에 두면 이 증명이 성립하지 않는다 — 그때는 그냥 통과한다.)

### 미검증으로 남은 것

- 🔴 **Unity 컴파일 미확인** — `NetworkGameEndController` 는 `Unity.Netcode`/`UniRx`/`UnityEngine` 의존이라
  헤드리스 전체 빌드가 불가하다. 확인한 것은 ① 새 파일 2개의 스텁 컴파일 OK ② 메서드 본문 하네스 두 모드 OK 뿐이다.
- 🔴 **실기 0회** — ④ 로 실패를 실제로 만들어 본 적이 없다. 🔴 **확인해야 하는 것은 「양쪽 화면의 갈림」**이다:
  수락을 누른 쪽엔 기본 실패 문구(사유 `Unknown`)가 뜨고, **요청한 쪽은 아무것도 모른 채 「요청 중...」이 남아
  자기 60초 타이머로 로비에 간다.** ⚠️ **그 요청자 동작이 의도된 것인지는 확인된 바 없다.**
- ⚠️ **`Origin=` 값을 새로 만들지 않았다**(범위 초과 금지). GameEndUI 의 실패 진입 로그는 서버 통보와 로컬 발행
  양쪽에 `Origin=MapFailedNotice` 를 쓴다. 수락자 쪽은 바로 앞의 `catch` Warn 줄로 구별되므로 지금은 충분하다 —
  **테스트해 보고 실제로 구분이 안 되면 그때 넓힌다.**
- ⚠️ **`.meta` 파일 미생성** — 새 스크립트는 Unity 가 다음 임포트에서 GUID 를 만든다(에이전트가 만들지 않았다).

---

## 강제 실패 플래그 ⑤ — 「싱글 맵 준비 실패」 (2026-09-29, 구현 + 실기 2회 발화)

🔴 **이것만 네트워크가 아니다.** 앞의 ①~④ 는 전송/수락 계통이라 `Infrastructure/Debug/` 에 있는데,
이번 것은 **싱글 경로**라 **`Assets/_Project/Scripts/Bootstrap/Debug/ForcedMapPreparationFailure.cs`** 에 있다.
여기 적는 이유는 하나 — **「강제 실패를 하나 더 만든다」는 사람이 찾아오는 자리가 이 절이기 때문**이다
(패턴은 ④ 와 같다: `EditorPrefs` · 1회용 `TryConsume` · 파일 전체 `#if UNITY_EDITOR` · 메뉴 묶음 합침).
주입 자리는 `Bootstrap/GameBootstrapper.Map.cs` 의 `PrepareMap()` 뒤(`:693` 부근),
결과 조립은 같은 파일 `BuildForcedFailureResult()`(`:793`).

### 🔴 되풀어 쓸 판단 — 표식은 「정상 경로에서 만들어질 수 없는 조합」으로 만든다

- **쓴 표식**: `MapPreparationErrorCode.None` **+ 실패**. 즉 `Success=false` 인데 사유 코드가 `None`.
- **왜 그 조합이 안전한가(추정 아님)**: 진짜 실패는 `Application/UseCases/MapPreparationUseCase.cs` 의
  `BuildFailure(...)` 를 통해서만 나오고, 그 **호출부는 `:317` · `:358` 두 곳뿐이며 둘 다 구체 사유 코드를 싣는다.**
  → **「실패 + None」은 정상 경로에서 조립될 수 없다.**
- 🔴 **그래서 enum 값을 새로 추가하지 않았다.** enum 의 숫자 값은 **로그에 그대로 남는 값**이라 함부로 늘리면
  과거 로그의 숫자 의미가 흔들린다. **기존 값의 「빈 칸」을 표식으로 쓰는 쪽이 로그 계약을 건드리지 않는다.**
- ⚠️ **조기 반환하지 않고 결과 객체만 실패로 바꾼다.** 곧바로 돌아가면 **진짜 실패가 남기는 운영 로그 한 줄이 빠져**
  「테스트에서 본 모양」과 「실제로 나는 모양」이 달라진다. 맵 버전·seed·유형 같은 **「어느 판인가」 값은 그대로 옮긴다**
  (비우면 강제 실패 로그만 모양이 달라진다).
- 사유 문장은 별도 `const ForcedFailureReason` 으로 두어 **로그 한 줄만 보고 실제 장애가 아님을 알 수 있게** 한다.

### 검증

- ✅ **실기에서 2회 발화**(로그 원본 확인). 🔴 **그러나 「진짜 실패」 경로는 이번에도 발화 0회** —
  확인된 것은 **강제 표식이 붙은 실패의 화면·로그**뿐이다.
- 🔴 **Unity 에디터 컴파일 미확인**(`GameBootstrapper.Map.cs` 는 `UnityEngine` 의존, 헤드리스 불가).

> 이 플래그가 띄우는 **화면**(최초 경기 모달 / 재경기 상태 줄)과 그 회차의 함정은
> [ui-system.md](ui-system.md) 「🔴 규칙 M-4 — 싱글 맵 준비 실패 안내 (2026-09-29)」 절에 있다.

---

## 강제 실패 플래그 ⑥ — 「싱글 맵 투영 실패」 (2026-09-29 2차, 구현 + 실기 2회 발화)

🔴 **⑤ 와 마찬가지로 네트워크가 아니다** — `Assets/_Project/Scripts/Bootstrap/Debug/ForcedMapProjectionFailure.cs`
(신규, `Arm`/`Disarm`/`IsArmed`/`TryConsume` · `EditorPrefs` 키 `Hexiege.Debug.ForcedMapProjectionFailure.Armed`
· 파일 전체 `#if UNITY_EDITOR`). 메뉴는 기존 묶음에 추가돼 **총 8개**가 됐다
(`Assets/Editor/Debug/ForceRematchMapFailureMenu.cs` — ①~④ 재경기 · ⑤ 싱글 맵 준비 · ⑥ 싱글 맵 투영 ·
현재 설정 확인 · 해제. 실측 `grep -c MenuItem` = 8).
주입 자리는 `Bootstrap/GameBootstrapper.Map.cs` 의 `ProjectMap()` 안(`:993`), 결과는 `MapProjectionResult.Failure`
로 바꾸되 **조기 반환하지 않는다**(⑤ 와 같은 근거 — 진짜 실패가 남기는 운영 로그 한 줄이 빠지면 안 된다).

### 🔴 (1) 저장소를 쪼개는 기준은 「값의 종류」가 아니라 **「도달 가능성」**이다

- ④ 를 쪼갤 때 적어 둔 논거는 **「담는 값의 종류가 다르다」**(전송 오류 코드 vs bool)였다.
  🔴 **이번에는 그 논거가 성립하지 않는다** — ⑤(준비)와 ⑥(투영)은 **둘 다 bool 하나**다.
- 그런데도 쪼개는 것이 **유일하게 동작하는 형태**였다. 성립한 논거는 이것이다:
  🔴 **키를 공유하면 앞 단계가 먼저 `TryConsume()` 으로 예약을 소비해 뒷 단계는 영원히 발동하지 않는다.**
  근거는 `PrepareAndProjectMap()` 의 모양이다 — `PrepareMap()` 이 `null` 을 돌려주면 **그 자리에서 반환**하고
  `ProjectMap` 을 아예 부르지 않는다. 즉 한 예약으로 준비를 실패시키면 투영에는 **구조적으로 닿을 수 없다.**
- 🔴 **일반화(재사용할 것): 같은 파이프라인의 앞뒤 단계에 플래그를 하나로 공유하면, 앞단이 소비해
  뒷단이 죽는다.** 쪼갤지 말지는 **값의 모양을 보고 정하는 것이 아니라 「둘이 같은 실행 경로에서
  앞뒤로 놓이는가」를 보고 정한다.**
- ✅ 대신 ④ 에서 확정한 **「쪼갠 만큼 『현재 설정 확인』·『해제』는 반드시 합친다」** 는 이번에도 지켰다.

### 🔴 (2) 단락 평가의 **왼쪽**이 설계다

주입 조건은 `if (!IsNetworkMode() && ForcedMapProjectionFailure.TryConsume())`(`:993`)이고,
🔴 **`!IsNetworkMode()` 를 왼쪽에 둔 것이 설계의 핵심**이다. `&&` 는 왼쪽이 거짓이면 오른쪽을
**실행하지 않으므로**, 멀티에서는 `TryConsume()` 이 **호출조차 되지 않아 예약이 남는다.**

- 🔴 **순서를 뒤집으면**: 멀티 한 판이 예약을 조용히 **먹어 치우고**, 정작 싱글에서는 아무 일도 일어나지
  않는다. 증상은 「플래그가 동작하지 않는다」로 보이고 원인은 다른 모드에 있다 — 진단이 매우 어렵다.
- 🔴 **「멀티에서 발화하지 않는다」와 「멀티가 예약을 소비하지 않는다」는 서로 다른 요구**이고,
  조건 순서 하나가 그 둘을 **함께** 만든다. 코드 주석에 **「조건 순서를 바꾸지 말 것」**으로 못박아 두었다
  (`:983`).
- 선례와 같은 모양이다 — [MEMORY.md](MEMORY.md) 「NGO 관용구」 의 `if (!IsSpawned || !IsServer)` 에서
  `IsSpawned` 를 앞에 두는 이유가 바로 이것이다. **판단 기준: 오른쪽에 부작용이 있으면 왼쪽이 관문이다.**

### 🔴 (3) 검사가 「통과했다」가 아니라 「**실패를 잡는다**」를 확인한다 (음성 통제)

- `mcs` 스텁 하네스로 **에디터/릴리스 두 모드** 컴파일을 확인한 뒤, 🔴 **가드(`#if UNITY_EDITOR`)를 일부러
  한 겹 벗긴 사본이 릴리스 모드에서 `CS0103` 3건으로 깨지는 것까지 확인**했다.
- 🔴 **「검사가 통과했다」와 「검사가 실패를 잡는다」는 다른 명제**다. 뒤쪽을 확인하지 않으면 그 검사는
  **아무것도 보지 않으면서 늘 통과하는 검사**일 수 있다(④ 에서 「스텁을 가드 밖에 두면 그냥 통과한다」고
  적어 둔 그 함정의 일반형이다). **음성 통제 1회가 그 검사에 값을 만든다.**
- 부산물 근거 1가지: 릴리스 모드의 `CS0246` 이 에디터 모드보다 **정확히 1건 적다** — 가드가 에디터 전용
  타입 참조를 실제로 걷어낸다는 방증이다.
- ⚠️ 이 방법이 증명하는 범위는 ④ 와 같다 — **「구문은 맞다 / 릴리스 본문이 그 타입을 참조하지 않는다」까지**다.
  Unity 실제 컴파일의 대체물이 아니다.

### 🔴 (7) 이 도구의 사용상 함정 2가지 (테스트하는 사람이 반드시 알아야 한다)

- 🔴 **⑤(싱글 맵 준비)와 ⑥(싱글 맵 투영)을 동시에 예약하면 준비만 발동한다.** (1)의 구조 그대로다 —
  투영 예약은 **소비되지 않고 남아 다음 판에 뜬다.** 메뉴의 「현재 설정 확인」이 이 조합일 때 **경고 줄**을
  띄우게 해 두었다. 확인 수단이 없으면 「다음 판이 왜 실패하지」로 시간을 버린다.
- 🔴 **`Error Pause` 를 끄고 테스트해야 한다.** 투영 실패의 결말은 `[ERROR]` 레벨(`MapProjectionFailed`)이라
  켜 두면 **플레이 모드가 그 자리에서 멈추고**, 화면은 「타이머가 안 돈다 / 카운트다운이 멈췄다」로 보인다.
  ⚠️ 이 오독은 **이미 한 번 실제로 일어났다** — 2026-09-27 의 「카운트다운이 만료되지 않는다」 가설이
  Error Pause 때문이었다([ui-system.md](ui-system.md) 의 2026-09-27 정정 블록).

### 검증 — 실기 (로그 원본 실측)

- ✅ **투영 단계에 실제로 도달했다**(기존 ⑤ 로는 구조적으로 닿을 수 없던 자리다):
  `23:29:25.704 맵 준비 완료(성공)` → `.706 [WARN] [강제 실패] … | Forced=ForcedMapProjectionFailure`
  → `.707 [ERROR] 맵 투영 실패 | Event=MapProjectionFailed, GridWidth=11, GridHeight=21`.
- ✅ **2회 발화** (23:29:25.706 최초 경기 · 23:30:08.072 다시하기).
- ✅ **실패 뒤에도 `LoadMap` 이 계속 진행**(23:29:25.819 AI 초기화) — ui-system.md 의 「C-계약」 전제가
  실기로 확인됐다.
- **에디터 `[ERROR]` 2건 = 이 강제 실패 2회분뿐 · 실기기 `[ERROR]` 0건.**

### 🔴 미검증으로 남은 것 (지우지 말 것)

- 🔴 **진짜 투영 실패는 발화 0회.** 격자 크기·헥스 방향이 어긋나야 나는 실패라 **정상 경로에서는 관측
  불가**하다 — 확인된 것은 **강제 표식이 붙은 실패의 화면·로그**뿐이다(⑤ 와 같은 한계).
- 🔴 **`MapProjectionUseCase.Project` 의 실패 지점을 전수로 세지 않았다.** 밖에서는 `IsSucceeded` 하나로
  합쳐지므로 **이번 방식은 실패 지점 개수와 무관하게 동작한다** — 그래서 세지 않았고, 「몇 군데인지 안다」고
  적지 않는다.
- 🔴 **싱글 투영 실패는 에디터에서만 확인됐다** — 실기기 세션에서는 멀티만 돌았다.
- ⚠️ **`.meta` 미생성** — 새 스크립트의 GUID 는 Unity 가 다음 임포트에서 만든다.

> 이 플래그로 띄운 **화면**(투영 실패 모달 / 재경기 상태 줄)과 같은 회차의 UI 변경은
> [ui-system.md](ui-system.md) 「규칙 M-4」 절의 **2026-09-29 2차 블록**에 있다.

### Pre-scene preparation deadline ownership

- The 30-second watch begins when Found enables connection loading, and ends at Host NGO LoadScene Started or Client Game SceneEvent.Load. Host start/RPC request is not scene admission; later game-start time is not preparation duration.
- Immediate failure UI and eventual cleanup completion are separate responsibilities. Await the prior shared Lobby/Relay SDK completion and cleanup before new session creation; capture the original NGO owner, preserve the existing scene verifier, and reject late expired Game loads. Custom host/join inherits only the safety barrier, not a new timeout policy.
- Device cached-guest restoration across a new process and identity renewal after explicit logout are log-confirmed. Guest nickname persistence across restart is later user-confirmed by the UI follow-up. Preserve statistics/real-account progress and explicit-logout new-name acceptance as separate unobserved boundaries, without reopening accepted layout/match work.

## 인게임 이탈 판정 1단계 — 끊긴 쪽 패배, 역할 무관 (2026-11-26 1차 ~ 2026-12-07 3차 + BUG 수정)

- **상태(2026-12-07):** 사용자 승인으로 **1단계 완료 처리**. 당시 검증은 정적 QA + Python 시뮬레이션뿐이었고, **폰 2대 실기는 2026-12-26~27에 통과했다**(공용 `.claude/MEMORY.md` 맨 위 항목). 아래는 2026-12-07 당시의 범위다 —
  3차 변경분과 BUG-1·2 수정분은 **Unity 컴파일도, 실기도 돌리지 않았다**(qa-tester 정적 재QA = CONDITIONAL PASS,
  사용자 지시 「코드상으로 qa 시켜서 검증하고 넘어가」). 실기로 확인된 것은 1차 빌드의 1회차 S1~S4 와 1회차 S5(3차 원인이 된 판) 뿐.
  「완료」를 「실기 PASS」로 옮겨 적지 마라.
- 2단계 = 전적 기록 서버 대조 task(Relay 경로만 끊김 → 양쪽 승리 주장을 여기서 가린다). 별도 = 「멈출 수 있는 게임 시계」 task.
- 근거 문서: `_Tasks/2026-11-26/10_31_ingame-leave-judgment/` Plan 2·12·13절, Testcase 「정적 분석 결과」·「재QA」,
  측정 = `_Tasks/2026-11-26/05_28_ingame-disconnect-measure/Research.md` 8절. 규칙 = `GameSystemRules_Network.md` 「🔴 최상위 원칙」·규칙 1·2.

### 구조 — 네 개 + 보조 (레이어 경계: Application 쪽은 Netcode 참조 0)

| 파일 | 레이어 | 맡은 일 |
|---|---|---|
| `Application/Services/InGameLinkMonitor.cs` | Application(순수 C#) | 상대 신호·RTT·앱 정지로 `InGameLinkPhase`(Inactive/Waiting/Normal/Delayed/Judging/Ended) 전이. 값 상수 전부 여기 |
| `Application/Services/InGameLinkProbeSchedule.cs` | Application | 인터넷 확인(`InternetReachabilityProbe`) 일정·결과 누적(`AnyFailed`, `SelfPauseMarked`, `SelfCauseRecorded = AnyFailed ‖ SelfPauseMarked`) + 같은 파일의 `InGameLinkBlockPolicy.Decide` (차단 방식 결정) |
| `Application/NetworkLinkState.cs` | Application 정적 홀더 | 화면·입구가 읽는 현재 상태(`BlocksPlayerCommands`, `ShowsLagOverlay/Banner`, `IsMatchResultDecided`; 입구용 `TryBlockPlayerCommand` 는 `InGameLinkWatch` 의 public static), enum `InGameLinkBlockMode`(None/Banner/Overlay)·`InGameLinkBlockReason`·`MatchEndCause`(0 Normal · 1 OpponentLeft · 2 SelfDisconnected · 3 SelfPauseDefeat · 4 OfflineForfeit · 5 SelfFaultCastleVoided · 6 PeerFaultCastle), 결과 공통 창구 `SetMatchResultGate`/`SubmitMatchResult`(의존성 역전 — `GameEndUseCase` 가 Infrastructure 를 모른 채 부른다. 2026-12-27, 종전 성 파괴 전용 창구 — [결과 관문](#match-start-watch-and-result-gate-2026-12-27)) |
| `Infrastructure/Network/InGameLinkWatch.cs` (2013행) | Infrastructure MonoBehaviour | 하트비트 송수신·앱 정지 감지(`CheckFreeze`)·확인 펌프(`PumpProbes`)·결론(`Conclude`)·문제 구간(`UpdateFaultEpisodes`)·미룬 연결 종료(`RunDeferredShutdown`). 파일 하단에 `internal static class NetworkContextResetDeferral` |
| 보조 | — | `NetworkGameEndController`(`ConcludeMatchLocally`/`PublishLocalConclusion`(`deferShutdown`)·`ShutdownForLocalConclusion`·`GetOfflineForfeitReason`·`CommandStampServerRpc`), `NetworkGameManager`(`Attach/DetachDisconnectHandler`), `GameEndUI`, `NetworkLagOverlayUI`(정렬 210)·`NetworkLagBannerUI`(205), `DisconnectDiag`(`[DISC-DIAG]`, `DiagRevision`) |

### 값 (모두 `const` — `[SerializeField]` 금지: 씬 값이 코드 값을 이기는 함정, 결과 화면 감시와 같은 이유)

| 값 | 상수 | 뜻 |
|---|---|---|
| 신호 간격 0.5초 | `InGameLinkMonitor.HeartbeatIntervalSec` | 양쪽이 서로에게 보내는 하트비트 |
| 지연 진입 1.0초 | `DelayEnterSilenceSec` | 마지막 상대 신호 뒤 무응답. 신호가 다시 오면 **즉시** 해제(`ExitBy=Signal`) |
| RTT 지연 800ms·3.0초 연속 / 해제 500ms | `DelayEnterRttMs`·`DelayEnterRttHoldSec`·`DelayExitRttMs` | RTT 만 느린 지연은 **띠**(막지 않음), 끊김 구간 아님 |
| 판정 15초 | `JudgeSilenceSec` | 마지막 상대 신호부터. 침묵은 **첫 신호 수신 뒤부터** 잰다 |
| 확인 반복 4.0초 · 최소 쉼 1.0초 | `InGameLinkProbeSchedule.ProbeIntervalSec`·`ProbeMinGapSec` | 끊김 구간 동안 반복, 동시 2개 금지. 15초 판정 확인은 최소 쉼 예외 |
| 확인 결과 대기 2.0초 | `InGameLinkBlockPolicy.PendingProbeBannerMaxSec` | Host 가 결과 없이 2초 넘기면 오버레이(`ProbeTimeout`) |
| 앱 정지 감지 2.0초 | `FreezeDetectSec` | 2초 이상 정지 = **자기 원인 기록**(`MarkSelfPause`, 로그 `SelfFaultFromPause`, `Source=AppPause‖FrameGap`) |
| 자기 패배 13초 | `SelfPauseDefeatSec` | 복귀한 기기가 `UtcNow` 차로 잰 정지가 13초 이상이면 스스로 패배(`SelfPauseDefeat`) |
| 성 규칙 구간 3.0초 | `InGameLinkWatch.FaultCastleRuleMinSilenceSec` | 무응답 3.0초부터 문제 구간을 연다(BUG-2 지터 대책) |
| 「연결 복구 중」 최소 0.5초 | `RecoveringMinShownSec` | 13초 미만 복귀 |

### 규칙 (판정·차단·결론)

- **판정:** 끊김 구간 중 확인이 **한 번이라도 실패**(`Unreachable`·`Skipped`·`Faulted`·시작 실패 모두 실패) **또는 2초 이상 앱 정지 기록**
  → `SelfLeft`(내 이탈). 모두 성공 → `OpponentLeft`. 실패해도 즉시 결론 내지 않고 15초 판정 확인 뒤 결론. 판정 중 신호 회복은 **뒤집지 않는다**.
  지연이 풀리면 구간이 끝나며 실패·정지 기록도 지운다(구간 뒤 도착한 결과는 `Stale=True` 로그만).
- **차단 = 문제 쪽만**(`Decide`, 위에서부터 먼저 맞는 줄): 1 Recovering→오버레이 · 2 RTT만→띠 · 3 자기 원인 기록→오버레이(`SelfProbeFailed`)
  · 4 Client(Host 신호 끊김)→오버레이(`HostLost`) · 5 Host 결과 전→🔴 **표시 없음**(`Mode=None Reason=PendingProbe`, 3차 —
  종전 띠가 0.05초 깜빡여 「상대 탓」 오안내) · 5-보완 2초 초과→오버레이(`ProbeTimeout`) · 6 Host 확인 성공→띠(`PeerSide`).
  조작 차단(월드 입력 `isWorldInputBlocked` 3곳 + 조작 입구 12곳 `TryBlockPlayerCommand`)은 **오버레이일 때만**. 막힌 조작은 버리고 재전송 안 함.
- **끊긴 쪽 패배(3차, Host 기기에서만 판단. 2026-12-27부터 시간 판정·연결된 포기에도 적용):** 문제 구간 중 성이 무너지면 **누구 성이든 끊긴 쪽 패배** —
  Host 자기 문제(`SelfProbeFailed`/`ProbeTimeout`) → Host 패배 `SelfFaultCastleVoided`, Client 쪽 문제(`PeerSide`) → Host 승리 `PeerFaultCastle`.
  구간은 무응답 3.0초부터 연다(예외: 정지 기록이 있는 Host 자기 구간은 3초를 기다리지 않음 — 실제로는 Judging 진입 뒤에만 작동).
  Client 기기에는 성 파괴 처리 코드가 없다(`!_isServer` 면 return) — Client 는 15초 판정으로 수렴.
- **결론 순서:** 중복 깃발 → `OnGameEnd`(멀티 표시 켜진 채) → 사유 → 연결 종료 → 결과 화면 30초 → 로비.
  결론 중복 방지 4겹: `Watch._concluded` · `EndCtl._announced/_localConclusionDone` · `NetworkLinkState.IsMatchResultDecided` · `GameEndUseCase.IsGameOver`(OnGameEnd 구독으로 잠금).
- **미룬 연결 종료:** 성 파괴 결론은 `deferShutdown:true` → `_shutdownPending` → 다음 `Update` 의 「Ended면 return」보다 **앞**에서
  `RunDeferredShutdown`(로그 `DeferredShutdown Found=True`), `OnDestroy` 에서도 보장. 「다음 Update」는 스크립트 순서에 따라 같은 프레임 뒤쪽 또는 다음 프레임.
  성 파괴 이벤트(`OnBuildingDied`) 처리 **도중**에 연결을 내리지 않기 위한 것 — 상세 이유는 `NetworkGameEndController.PublishLocalConclusion` 의 `deferShutdown` 인자 주석이 단일 소스. 다른 결론 경로는 기본값 false(즉시 종료).
- **연결 없는 포기:** `GetOfflineForfeitReason` — 오버레이 지연 또는 Judging 이면 서버 대답 없이 그 기기에서 `OfflineForfeit`. 띠 상태면 일반 `ForfeitServerRpc`(`ForfeitRoute`).
- **혼자 진행 차단:** `NetworkCombatController.OnNetworkDespawn` 이 `!_matchEndObserved && IsNetworkActive` 이면
  `NetworkContextResetDeferral.Defer(scene)` → 씬 언로드 때 Reset(`SoloModeBlocked`, `NetworkContextReset At=SceneUnload`), 재스폰 시 `CancelForRespawn`.
  🔴 흩어진 싱글 분기(Plan X-3 기록 「218줄」, 코드 주석 「200곳 넘는」)를 하나씩 고치지 않고 **입구 하나만 막았다** — 분기는 싱글에서 종전대로 쓰인다.
- **구독 누적 수정:** `NetworkGameManager.AttachDisconnectHandler` 는 **붙이기 전에 항상 먼저 뗀다**(인스턴스가 바뀌었으면 옛 소유자에서도 뗀다),
  8곳 직접 `+=` 를 교체. 로그 `DisconnectCallbackSub` 정상 = 매 판 `Count=1`. `InGameLinkWatch.StartWatching` 도 `Unsubscribe()` 뒤 구독.
- **조작 도장:** 기존 조작 RPC 인자를 바꾸지 않고 별도 `CommandStampServerRpc(seq, sentUtcMs)` 를 조작 RPC **직전**에 보낸다
  (에디터 자체 검증 도구가 기존 RPC 인자·소스 줄에 의존하기 때문). 순서 「차단 검사 → 도장 → RPC」, 보낸 쪽 `CommandSent` ↔ Host `CommandApplied`
  (`Seq`·`RecvSeq`·`DelayMs`·`Phase`·`Clock`, Host 자신은 `Clock=Local`). 두 RPC 도착 순서는 NGO 가정 — `RecvSeq` 로 대조. 관찰만, 동작 불변.
- **옛 코드 정리 (2026-12-08 삭제 완료, 사용자 지시):** X-1/X-2/X-5/X-6/X-7 의 주석 보존 옛 줄을 12개 파일에서 지웠다(실행 코드 차이 0).
  호환 코드도 삭제 — `NetworkLinkState.SetPhase`(상태 변경 창구는 이제 `SetLinkState` 하나), `NetworkLinkStateChangedEvent` 2인자 생성자,
  `LegacyBlockMode`, `InGameLinkMonitor.BlocksPlayerCommands`(읽는 곳 없던 「지연·판정 중인가」). 🔴 조작 차단은 **`NetworkLinkState.BlocksPlayerCommands`**
  (남아 있음, 오버레이일 때만 true) — 이름이 같았던 감시기 쪽은 없다. **유지(2단계까지):** `ReconnectionHandler` 클래스·컴포넌트·미사용 대기 코드,
  X-4 `ForceWin`(호출부 0). Plan 최상단 「[2026-12-08]」 안내. *(2026-12-08 — was 「비활성화(주석, 삭제 없음) … 최종 삭제는 사용자 승인 대기」.)*

### 진단 로그 — `[DISC-DIAG]`, `Diag=Disconnect, DiagRev=7` (2026-12-07 BUG 수정분; 3차=6, 2차=3)

- 현재 값은 `DiagRev=10`(2026-12-27). 이 절의 2026-12-07 회차만 보려면 `DiagRev=7`. 옛 값 이력은 `DisconnectDiag.cs` 의 날짜 주석 한 줄씩만 남아 있다 *(2026-12-08 — 「옛 줄: DiagRevision = N」 주석은 삭제)*.
- 이벤트: `LinkWatchStart`(+`FaultCastleRuleMinSilenceSec=3.0`·`SelfPauseRule=SelfCause`·`SelfFaultCastleRule=Voided`·`PeerFaultCastleRule=PeerLoses`·`PendingProbeBannerMaxSec`) ·
  `LinkWatchStop` · `LinkBlockMode` · `LinkProbe` · `LinkVerdict`(+`SelfPause`·`SelfPauseSec`) · `LinkVerdictSkipped` · `LocalConclusion` ·
  `SelfFaultEpisode`/`PeerFaultEpisode`(`Op=Begin‖End`, `EndBy=Recovered‖Verdict‖CastleVerdict‖PeerSideConfirmed‖SelfFaultDetected‖MatchEnd‖StopWatching`, +`MinSilenceSec`) ·
  `CastleDestroyedDuringSelfFault`/`…PeerFault`(`DestroyedSide=Own‖Opponent`) · `SelfFaultFromPause`(신규, 구간당 1줄) · `DeferredShutdown` · `ResultShown` ·
  `LagBannerShow` · `LinkFreezeIgnored` · `ShortDelayCount` · `ForfeitRoute` · `CommandSent`/`CommandApplied` · `SoloModeBlocked`/`NetworkContextReset` ·
  `GraceDisabled` · `DisconnectCallbackSub`.
- 🔴 함정: `PendingProbeBannerMaxSec` 는 `Sec()`(F1) 라 로그에 `2.0` 으로 찍힌다(문서의 `2.000` 아님). `SelfPauseSec` 는 `LinkWatchStart`(기준 13.0)와
  `LinkVerdict`(기록값)에서 **같은 키 다른 뜻**. 정상: `Verdict=SelfLeft` 인데 `AnyFailed=False` 면 `SelfPause=True` 여야 한다. Client 기기의 구간·성 파괴 로그 0줄이 정상.

### 🔴 Host 게임 정지를 보류한 이유 — 시계 혼용

- 악용(끊긴 Host 쪽 게임만 계속 돈다)을 원천 차단하려면 「Host 가 끊기면 Host 게임도 멈춘다」가 가장 직접적이다. **하지 않았다.**
- 게임이 **Unity 시간**(이동·생산·전투 틱)과 **NGO 서버 시계**(투사체·착탄 예약·파도)를 섞어 쓴다 — Plan 13-3 기록 「10개 파일 50줄」
  (호출 세션 조사 수치, 이 메모리 작성 때 다시 세지 않음). 한쪽만 멈추면 두 시계가 어긋난다 → 「멈출 수 있는 게임 시계」 별도 task.
- 🔴 미확인: NGO `ServerTime` 이 `Time.timeScale` 에 어떻게 반응하는지는 확인하지 않았다(호출 세션 전달 미확인 항목). 시계 task 착수 때 먼저 확인할 것.
- 남는 이득: 성 파괴 없이 15초 안에 복구하면 끊긴 Host 가 그동안 자동 전투로 얻은 것은 남는다.

### 측정 사실 (1차 측정 task 2026-11-26, 실기 로그 — 이것만은 실측이다)

- 남은 쪽이 끊김을 아는 시각 = **모든 판 59.6~59.7초**(`Reason=ProtocolTimeout`, 전송 계층 `m_DisconnectTimeoutMS: 60000`). 더 일찍 알려진 판 0건.
  남은 쪽 자신이 백그라운드였으면 복귀 뒤 60초. → 60초는 판정 시계가 아니라 **안전망**(U-12 유지 — 15초로 줄이면 결과 화면 30초 감시 전제와 충돌).
- 앱 내리기 5.0~39.8초는 **모두 이어졌다**(복귀 때 순간 보정). 70초 이상은 상대가 이미 끊은 뒤라 복구 없음.
- 와이파이 끔 약 6~10초는 복구, **약 11초·19초 표본은 복구되지 않았다** — 원인(주소 변경인지 중계 서버 시간 제한인지)은 로그로 판정 불가.
- 🔴 문서와 실측의 차이: Unity 문서 「Relay 는 10초 무신호 클라이언트를 끊는다」는 **백그라운드 39.8초 판에서 일어나지 않았다.**
- 재접속 시 NGO 는 **새 ClientId** 를 준다(문서) — 옛 `OnClientReconnected` 의 「같은 ClientId 면 취소」는 구조상 성립 불가였고, 측정에서도 재접속 취소 0건.
- 1차 실기에서 와이파이 복구 뒤 15초 시점 단 한 번 확인이 성공해 **양쪽 「승리」** → 2차 「확인 여러 번」의 이유.

### 남은 예외·미확인 (지우지 말 것)

- 미확인: 3차·BUG-1/2 수정분 **Unity 컴파일**, 모든 멀티 TC 실기(1회차 S5~S8·S10·C1, 2회차 전부), NGO `ServerTime`·`timeScale` 관계,
  BUG-1 실기 재현(Client 5초 백그라운드 + Host 성 파괴 → Client `SelfFaultFromPause` → `LinkVerdict SelfLeft SelfPause=True`),
  정지 중 Host 정상 승자 발표를 복귀 뒤 받는지, 도장/조작 RPC 도착 순서, 1차 `UAS-SOLO` 66줄 원인(전용 진단 없음).
- 설계상 남은 창: BUG-3 — 끊김 뒤 1.0~3.0초 사이 성 파괴는 정상 승패(Host 쪽 끊김이면 양쪽 승리, Client 쪽이면 양쪽 패배 가능) — 3.0 을 줄이면 BUG-2 와 맞바꿈, 사용자 판단 대기.
  Relay 경로만 끊김 → 양쪽 승리 주장(2단계). 양쪽 동시 오프라인 → 양쪽 패배. Host 2~13초 정지 중 Client 가 실제로 나가면 Host 도 `SelfLeft`(억울한 패배).
  첫 신호 전 정지는 `LinkFreezeIgnored` 로 기록 안 함(의도).
- 🔴 되풀이할 교훈: **Testcase 기댓값은 구현 값과 실측(1차 확인 실패 57ms)을 대조해 적는다** — 2차 「띠가 먼저 뜨고 2초 안에 오버레이」는 구현과 다른 틀린 기댓값이었다.
