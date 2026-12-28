# Research — 재경기 갇힘, 엇갈린 승패, 남은 정리

## 이 문서는 무엇인가 (쉬운 설명)

폰 2대 시험에서 찾은 문제와 미뤄 둔 정리를 한 번에 끝내려고, 코드가 지금 어떻게 돌아가는지 조사한 기록입니다. 고치는 방법은 [Plan.md](Plan.md)에 있습니다.

- **재경기 화면에 갇힙니다.** 재경기를 불러오는 중에 상대 앱이 꺼지면 남은 사람은 앱을 꺼야만 나올 수 있습니다.
- **두 사람이 함께 이기거나 함께 집니다.** 한쪽 연결이 막 끊긴 순간에 성이 무너지거나, 상대가 끊긴 동안 방장이 포기하면 두 폰의 결과가 어긋납니다.
- **점령률 70%를 셀 때 아무도 점령할 수 없는 칸까지 셉니다.**
- **인구가 가득 찼을 때의 빨간 글자에 외곽선이 없습니다.** 빨간 땅에서 안 보일 수 있습니다.
- **못 올린 전적이 로비로 돌아와도 바로 올라가지 않습니다.** 다음 경기가 끝나거나 앱을 다시 켜야 올라갑니다.
- 시험이 끝나 필요 없어진 옛 코드와 임시 기록이 남아 있습니다.
- S22가 와이파이를 껐다 켠 뒤 늦게 돌아와 지던 문제도 조사했습니다. S22만의 고장이라기보다 **끊긴 시간이 길었던 결과**로 보입니다.

**용어:** 「방장」은 방을 만들어 경기를 돌리는 폰(Host), 「참가자」는 들어온 폰(Client)입니다. 「신호」는 두 폰이 0.5초마다 주고받는 「나 여기 있다」 알림입니다.

**조사 기준:** 커밋 `05ca43f9`에 아직 커밋하지 않은 글자·알림 수정이 더해진 작업 폴더(2026-12-27). `Scripts/`는 `Assets/_Project/Scripts/`다. 7절의 폰 측정 말고는 코드를 읽어 확인했고 실행해 보지는 않았다. 추정과 미확인은 따로 표시했다.

---

## 1. 재경기 로딩 중 갇힘

증상은 [시험 5-1](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md#5-1-재경기-로딩-중-갇힘)에 있다.

### 1-1. 지금 흐름

1. 방장의 `StartRematch`(`Scripts/Infrastructure/Network/NetworkGameEndController.cs` 1792)가 유닛과 건물을 지우고, 양쪽에 재경기 시작을 알리고(`NotifyRematchStartingClientRpc` 1853), Game 씬을 다시 불러온다.
2. 알림을 받은 결과 화면이 가림막 「재경기 준비 중...」을 켠다(`Scripts/Presentation/UI/GameEndUI.cs` 1117~1121).
3. 새 씬에서 두 폰의 준비 신호가 모두 와야 맵을 준비하고 가림막을 끈다. 상대가 꺼지면 이 단계가 오지 않는다.

### 1-2. 첫 경기에는 있는 장치

`Scripts/Infrastructure/Network/NetworkGameManager.cs`에 있다.

| 부분 | 행 | 하는 일 |
|---|---|---|
| `BeginFirstMatchStartWait` | 1098 | 「시작 전」 표시를 켠다 |
| `UpdateFirstMatchStart` | 1126 | 매 프레임 본다. 경기가 시작되면 끝낸다 |
| `FindPreStartLossReason` | 1150 부근 | 연결이 없어졌는지 본다 |
| `AbortFirstMatchBeforeStart` | 1166 | 이탈 판정을 멈추고 안내를 예약한 뒤 로비로 간다 |

재경기는 일부러 뺐다(1086행 주석). 그대로 켜기만 하면 안 되는 이유가 있다.

- **바로 끝나 버린다.** 알림을 받을 때는 지난 경기의 `GameServicesLocator.Current`가 남아 있고 그 값의 `IsNetworkGameStarted`가 true다. `IsWaitingFirstMatchStart`(1117)가 「이미 시작했다」고 본다.
- **표시를 켜지 않으면 AI 대전이 열릴 수 있다.** 연결이 없는 채 새 씬이 열리면 `GameBootstrapper.Start`(`Scripts/Bootstrap/GameBootstrapper.cs` 735)가 싱글플레이로 간다. 첫 경기는 `NetworkLinkState.IsFirstMatchStartPending`으로 막는다.

### 1-3. 로비로 가는 길은 이미 둘 다 있다

`BackToLobby`(2208)는 「로비로 가라」는 신호를 낸다.

| 남은 화면 | 받는 곳 |
|---|---|
| 새 Game 씬 | `GameBootstrapper`의 구독(경기 시작 전일 때만) |
| 옛 Game 씬(결과 화면 + 가림막) | `GameEndUI`의 구독(1117행 옆) |

### 1-4. 방장이 꺼졌을 때

**코드로 확인한 것**

- 참가자가 연결 끊김을 알면 `OnServerDisconnected`가 나간다. Game 씬에서 이것을 화면으로 처리하는 `NetworkStatusUI`는 어느 씬에도 붙어 있지 않다(그 파일의 2026-10-05 주석). 그래서 통보를 받아도 화면이 바뀌지 않는다.
- 지난 경기의 이탈 감시(`InGameLinkWatch`)는 결과가 나올 때 끝난다. 옛 씬에 남았다면 판정이 나오지 않는 것이 맞다.
- 결과 화면에는 30초 무반응 감시가 따로 있지만 네트워크 오브젝트가 사라지면 멈춘다(`StopResultScreenLeaveWatch("네트워크 디스폰")` 789).

**추정:** 참가자에게 씬 전환 명령이 오기 전에 방장이 꺼져, 옛 씬에 가림막만 남았다. 이 저장소의 주석은 방장의 씬 로딩이 끝난 뒤에야 참가자에게 명령이 간다고 적고 있다(`NetworkGameManager.cs` 173). **실제로 어느 씬에 남았는지는 확인하지 못했다.** 그래서 두 경우를 모두 처리해야 한다.

### 1-5. 걸리는 시간

감시는 전송 계층이 「끊겼다」고 알려야 움직인다. 그 제한이 60초이고, 시험에서도 두 경우 모두 약 60초 뒤에 통보가 왔다. 첫 경기와 같은 감시를 쓰면 **로비로 돌아가기까지 약 60초**가 걸린다.

---

## 2. 엇갈린 승패

### 2-1. 두 사례

| 시험 | 상황 | 결과 | 원인 |
|---|---|---|---|
| R12 | 방장이 끊긴 지 약 2초 뒤 참가자 성 파괴 | 양쪽 승리 | 「끊긴 쪽 패배」는 신호가 3.0초 끊긴 뒤부터 적용된다. 그 전에는 방장이 바로 승리를 낸다 |
| R10 | 참가자가 끊긴 동안 방장 포기 | 양쪽 패배 | 방장은 포기로 지고, 참가자는 15초 뒤 자기 이탈로 진다 |

### 2-2. 방장이 결과를 내는 자리

`GameEvents.OnGameEnd`를 내면 방장의 결과 화면, 전적, 전투 정리가 **그 자리에서 함께** 움직인다. 그래서 결과를 붙잡으려면 이 신호를 내기 전이어야 한다. 참가자에게 알리는 `OnGameEndServer`(825)에서 붙잡으면 늦다.

| 결과 | 파일 | 위치 |
|---|---|---|
| 성 파괴 | `Scripts/Application/UseCases/GameEndUseCase.cs` | 129 |
| 10분 70% | `NetworkGameEndController.cs` | `JudgeCheckpoint` 573 |
| 서든데스 70% | 같은 파일 | `OnTileOwnerChangedDuringSuddenDeath` 635 부근 |
| 12분 강제 판정(무승부 포함) | 같은 파일 | `JudgeForced` 657 |
| 연결된 상태의 포기(양쪽 모두) | 같은 파일 | `ForfeitServerRpc` 1207 부근 |

옛 강제 승리 `ForceWin`(995)도 결과를 내지만, 부르는 `ReconnectionHandler`가 끊김 신호를 구독하지 않아(2026-11-26부터) 지금은 실행되지 않는다.

### 2-3. 이미 있는 「끊긴 쪽 패배」

- 성이 무너지면 `NetworkLinkState.TryHandleCastleDestroyed`(364 부근)가 감시기에 먼저 묻는다.
- 감시기(`Scripts/Infrastructure/Network/InGameLinkWatch.cs`)는 신호가 3.0초(`FaultCastleRuleMinSilenceSec` 125) 끊기고 누구 문제인지 정해지면 구간을 연다(`UpdateFaultEpisodes` 1217). 그 구간 안이면 끊긴 쪽 패배로 끝낸다(`OnCastleDestroyed` 1454, `OnPeerFaultCastleDestroyed` 1513).
- **성 파괴만 여기를 지난다.** 시간 판정과 포기는 지나지 않는다.
- 첫 신호를 받기 전에는 신호 끊김으로 구간이 열리지 않는다(`CanOpenFaultCastleEpisode` 1273). 이때 결과를 붙잡으면 풀어 줄 사건이 없을 수 있으므로 그냥 보내야 한다.

### 2-4. 함께 바뀌는 것

- `JudgeForced`는 결과를 내기 **전에** 사유를 무승부로 적는다. 결과를 붙잡는다면 이것도 내보낼 때로 옮겨야 한다. 아니면 그 사이 끊긴 쪽 패배가 났을 때 사유가 섞인다.
- 포기는 참가자에게 알릴 때 `isRandomMatch=false`를 쓴다. 붙잡았다 보낼 때도 지켜야 한다.
- 사유 이름 `SelfFaultCastleVoided`, `PeerFaultCastle`은 성 파괴만 뜻하지만, 결과 화면은 끊김과 상대 이탈 화면을 같이 쓴다(`GameEndUI.cs` 1290 부근). 화면 문구는 고치지 않아도 된다.

---

## 3. 70% 분모

분모가 맵의 모든 칸이다(`grid.Tiles.Count`). 막힌 칸은 점령할 수 없어(`HexTile.AcceptsCapture` 179) 막힌 칸이 많을수록 70%에 닿기 어렵다.

| 쓰는 곳 | 행 |
|---|---|
| `NetworkGameEndController.TryGetTileCounts` | 763 |
| `Scripts/Presentation/UI/SuddenDeathHudUI.cs` `UpdateGauge` | 365 (설명 주석 27) |
| `Assets/_Project/Tests/Editor/BalancingHarness.cs` | 831, 857, 기록용 1048 |
| `Assets/_Project/Tests/Editor/JudgmentNetworkHarness.cs` | 199 (로그만) |

- 지금 맵(11×21, 231칸)에는 플레이에 쓰지 않는 칸이 6칸 있다([Map 규칙](../../../GameSystemRules/GameSystemRules_Map.md)). 이 칸이 코드에서 막힌 칸으로 들어 있는지는 확인하지 않았다. 그렇다면 분모는 최대 225다.
- 지형 종류는 격자를 만든 뒤 맵을 입힐 때 들어간다(`MapProjectionUseCase.cs` 278). 그래서 격자를 만들 때 미리 세면 틀린다.
- 점령 처리는 막힌 칸을 건너뛴다(`TileOwnershipService.cs` 199, `BuildingPlacementUseCase.cs` 240). `HexGrid.SetOwner`(170) 앞부분에서는 막힌 칸을 거르는 검사를 보지 못했다.
- 12분 강제 판정은 두 팀의 칸 수만 비교하므로 분모와 무관하다.

---

## 4. 인구 글자와 색 규칙

- 인구 글자는 `Scripts/Presentation/UI/GameHudUI.cs` 241~250에서 가득 차면 `populationFullColor`, 아니면 흰색이 된다. 에셋 값은 순수한 빨강(1, 0, 0)이다. 외곽선은 없다.
- 이 글자는 뒤에 판이 없이 전장 위에 놓여 있다(`Game.unity`의 부모 오브젝트에 바탕 그림이 없음).
- **골드 글자도 같은 조건**이다. 흰색이고 외곽선이 없다.
- 빨간색은 규칙이다([BuildingPanelsUI](../../../GameSystemRules/GameSystemRules_BuildingPanelsUI.md) 「HUD (골드/인구 상시 표시)」 규칙 16). 팀 색이 아니라 상태를 알리는 색이다.
- 외곽선 방법은 `SuddenDeathHudUI.TryApplyOutline`(563)에 있다. **진한** 외곽선(두께 0.35, 색 0.08/0.04/0.04)이고, 글자가 켜진 뒤 한 번만 넣는다. 꺼진 글자에 넣으면 오류가 난다.

---

## 5. 전적 올리기

- 못 올린 전적은 다음 결과를 저장할 때(`Scripts/Infrastructure/Cloud/MatchRecordService.cs` 246)와 앱을 켤 때(`LoginBootstrapper` → 292, 304) 올라간다.
- 로비에도 부르는 코드가 **이미 있다**(`Scripts/Presentation/UI/Views/Lobby/LobbyLoginGate.cs` 121). 다만 로그인 없이 제한된 로비를 거친 때만 부른다(`s_flushOwed`).
- 그렇게 좁힌 이유는 「올리는 동안 새 기록이 들어오면 덮어써서 사라진다」였다(같은 파일 주석). 2026-12-22에 한 건씩 지우는 방식(`RemoveStoredRecord`)으로 바뀌어 이 이유는 없어졌다.
- 두 번 세지 않게 하는 장치는 그대로 있다: 한 번에 하나만 올리기(`FlushGate`), 올린 건은 바로 빼기, 서버의 마지막 경기 번호 비교, 계정 확인.

---

## 6. 지울 것

| 대상 | 위치 | 근거 |
|---|---|---|
| 옛 타이머 함수 `UpdateMatchTimerDisplay`, `EnsureTimerText`와 전용 값 셋 | `GameHudUI.cs` 96~102, 177~178, 275~336 | [서든데스 Plan](../../2026-12-20/14_12_suddendeath-hud-hookup/Plan.md) 「시험 통과 뒤 삭제」. T7 통과 |
| `[MUSE-1222] MatchRecordFlushSaved` | `MatchRecordService.cs` 383 | [전적·계정 삭제 Plan](../../2026-12-22/00_19_muse-findings-fixes/Plan.md) 「나머지 = 임시」 |
| `[MUSE-1222] ForcedJudgeReadFail` 두 줄 | `NetworkGameEndController.cs` 677, 693 | 같은 Plan |
| `[UIART-1220]` 두 줄 | `GameEndUI.cs` 1251, `Scripts/Presentation/UI/ResearchMatrixView.cs` 268 | 이번 정리 대상(결과 배너와 아이콘 확인용) |
| 주석으로 남긴 옛 저장 줄과 `changed` | `MatchRecordService.cs` 400 부근과 선언 | 같은 Plan 4절 |
| 맞지 않는 주석 | `LobbyLoginGate.cs` 107~116 | 5절 |

- **`[MREC-1226]`은 이미 없다.** 코드 검색 0건이다. [전적 누락 Plan](../../2026-12-26/13_31_won-match-record-loss/Plan.md) 때 지웠다.
- 계정 삭제 단계 로그(`AccountDelete`)는 남기기로 했으므로 지우지 않는다. 12분 판정 실패의 운영 로그(`MatchForcedJudgmentGridUnavailable`)도 별개라 남긴다.
- **지시에 없던 비슷한 것:** 주석으로 남긴 옛 판정 코드가 `NetworkGameEndController.cs` 662~663, `BalancingHarness.cs` 834~846·858~867·901~909 부근에 있다. 사용자 승인(2026-12-27)으로 함께 지운다.

---

## 7. S22가 늦게 돌아오는 문제

와이파이를 짧게 껐다 켰는데도 S22의 게임 신호가 15초까지 돌아오지 않아 진 일이 여러 번 있었다(시험 R11). 메인 세션이 2026-12-27 02:18~02:22에 개발 빌드 `2001-dev-hudnotice`로 다시 쟀다. S22의 와이파이를 끊고 게임의 통신 포트(UDP)와 와이파이 주소를 약 0.5초마다 기록했다.

### 7-1. 측정 결과

| 와이파이 주소를 다시 받은 때 (마지막 신호부터) | 횟수 | 결과 |
|---|---|---|
| 약 5.2초, 7.3초, 10.3초 | 3 | 주소를 받자마자 게임이 이어졌다(`LinkDelayExit`의 `ShownMs` 4152, 6298, 9310. 여기에 약 1.0초를 더한 값이 왼쪽 시간이다) |
| 약 11.5초 | 1 | 인터넷 확인은 성공했지만 게임 신호는 15초까지 돌아오지 않았다. S22 `SelfDisconnected`, Note10 `OpponentLeft`로 두 결과는 맞았다 |
| 판정 전에 받지 못함 | 2 | 와이파이를 5초, 9초 껐던 때다. 게임 연결을 볼 수 없었다 |

- 끈 시간이 같아도 S22가 공유기에 다시 붙는 시간은 매번 달랐다. 켜라는 명령 뒤 약 4초에서 10초 넘게 걸렸다.
- 이어진 때와 막힌 때 모두 통신 포트는 끊기 전과 같았다. 포트가 새로 만들어져서 막힌다는 설명은 이 측정과 맞지 않는다.
- 와이파이 주소가 전과 같았는지는 비교해 남기지 않았다.
- 전날 밤 로그와도 대체로 맞는다. 9.6초까지는 이어진 예가 있고, 인터넷 확인이 약 9~10초에 처음 성공한 때들은 판정까지 이어지지 않았다.

### 7-2. 코드로 확인한 것

통신 패키지 `com.unity.transport` 2.6.0의 `Runtime/Layers/DTLSLayer.cs` `CheckForReconnection`(365)은 2초 동안 받은 것이 없으면 새 연결 요청을 한 번 보낸다. 이미 시도 중이면 다시 보내지 않는다(372행).

### 7-3. 해석 (추론)

**약 10~11초를 넘게 조용하면 중계 서버가 연결을 지우는 것으로 보인다.** 그렇다면 S22만의 고장이 아니라 끊긴 시간이 길어진 결과다. 서버 쪽 제한 시간은 직접 확인하지 못했고, **표본이 6번뿐**이라 경계도 대략적인 값이다.

이 해석에 따른 결정은 [Plan 6절](Plan.md#6-끊김-판정-시간-확정)에 있다.

---

## 8. 확인하지 못한 것

- 방장이 꺼졌을 때 참가자가 어느 씬에 남는지(1-4). → 2026-12-27 시험 한 번에서는 옛 씬이었다([Plan 7-3](Plan.md#7-3-시험-결과-2026-12-27) T1).
- 재경기에서 옛 `GameBootstrapper`의 해제가 새 등록보다 먼저인지. 나중이면 `GameServicesLocator.Current`가 비게 된다. 재경기가 정상으로 되어 왔으므로 문제가 없을 것으로 보이지만 순서를 직접 보지는 않았다.
- 빨간 땅에서 외곽선을 두른 빨간 인구 글자가 읽히는지. → 실제 화면으로는 보지 못했고, 노란색으로 바꾸기로 했다([Plan 4절](Plan.md#4-인구골드-글자와-색-규칙)).
- 막힌 칸이 맵마다 몇 개인지. → 시험한 경기 하나는 231칸 중 60칸이었다(Plan 7-3 T10). 다른 맵은 확인하지 않았다.
- 중계 서버가 연결을 지우는 정확한 시간(7-3).
