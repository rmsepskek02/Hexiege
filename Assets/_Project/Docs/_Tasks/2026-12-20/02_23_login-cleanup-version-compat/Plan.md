# Plan — 로그인 씬 정리 · 버전 호환 검사

## 이 문서는 무엇인가

화면 순서대로 네 가지를 한다.

0. **게임 시작 — 업데이트 안내 (9절):** 게임을 켜면 Play 스토어에 새 버전이 있는지 본다. 권장 업데이트면 「업데이트 / 나중에」, 필수 업데이트면 「업데이트」만 있는 팝업을 띄우고 로그인으로 넘어가지 않는다.
1. **로그인 화면 정리 (2절):** 로그인 화면에 꺼진 채 남아 있던 임시 시험 버튼(`test`)을 씬 파일에서 직접 지우고, 그 버튼만 쓰던 시험 스크립트도 지운다. 화면에는 원래 안 보였으므로 겉모습은 바뀌지 않는다.
2. **랜덤 매칭 — 버전이 다르면 아예 매칭되지 않게 (10절):** 매칭 큐 이름에 통신 규약 번호를 붙인다(`hexiege-random-v2`). 번호가 다른 게임은 다른 큐에 들어가 서로 만날 수 없다.
3. **경기 직전 안전장치 — 버전이 다른 사람끼리 경기 막기 (3·4절):** 게임에 「통신 규약 번호」를 하나 둔다. 랜덤 매칭이든 방 코드 참가든, **두 사람의 번호가 다르면 경기에 들어가기 전에 멈춘다.** 그때
   - 내 번호가 더 낮으면(내 게임이 옛 버전) → 「새 버전이 나왔어요. 업데이트한 뒤 다시 시도해 주세요.」 + `업데이트` 버튼(스토어 열기) / `닫기`
   - 상대 번호가 더 낮으면 → 「상대방과 게임 버전이 달라 경기를 시작할 수 없습니다.」 + `확인`
   - 어느 경우든 로딩을 끄고 방을 나가 로비 메인으로 돌아간다. **Host · Client 와 관계없이 같은 화면**이다(네트워크 최상위 원칙).

번호는 코드의 상수 한 줄(`GameProtocolVersion.Current`, 지금 1)이다. **네트워크로 주고받는 내용이 바뀌는 업데이트를 낼 때 이 숫자를 1 올리면** 옛 버전과 새 버전이 서로 만나지 않는다.

근거 조사는 [Research.md](Research.md). 사용자 요청(2026-12-20): 「2-1 정리해줘 / 2-4 버전 호환 작업 진행하자 … task 문서 작성하고 진행하자」.

> **2026-12-20 계획 변경(1차 보고 뒤 사용자 피드백):** 원문 「메뉴를 만드는거말고는 방법없나? 이렇게 메뉴가 하나씩 쌓이는건 좋지않은데 / 버전번호가 다르면 애초에 매칭이 안이뤄져야하는거아냐? 그리고 게임 시작할때 업데이트할거있으면 권장팝업이 나와야지」 → 선택지 제시 뒤 원문 「추천대로 하는데 업데이트는 나중으로 미룰수있는 선택지가있어야해 필수업데이트가 있는 경우는 필수로 업데이트 하도록 하고」. 그래서 ① 메뉴 스크립트를 버리고 씬 파일 직접 편집 + 시험 스크립트 삭제(2절) ② 버전별 매칭 큐(10절) ③ 게임 시작 업데이트 안내 — Google Play 인앱 업데이트, 권장은 「나중에」 가능 · 필수는 강제(9절)를 더했다. 1차 구현(3·4절 경기 직전 검사)은 안전장치로 남긴다.

> **기존 로직 제거 — 씬 오브젝트 1개.** 로그인 씬 `LoginRoot/test` 오브젝트를 지운다. 안전한 근거: 이미 꺼져 있어 화면에 나오지 않고, 버튼 클릭 연결이 비어 있으며, 이 오브젝트를 가리키는 곳이 씬 · 코드 어디에도 없다(Research 1절). 오브젝트는 「비활성화」가 이미 된 상태라 이번 단계가 곧 정리다. 되돌릴 때는 git 에서 `Login.unity` 를 되돌리면 된다.
> 코드는 기존 줄을 지우지 않는다. 바꾸는 줄은 옛 줄을 주석으로 남기고, 사용자 테스트 통과 뒤 문서/메모리 업데이트 전에 지운다(WORKFLOW [4]).

> **🔴 2026-12-20 03:38 main 변경 반영(PR #19 「match judgment consistency」, 병합 커밋 `38095b96`):** 그 PR 에 경기 프로토콜 버전(`GameProtocolVersion`, `LobbyManager.cs` 안, **Current = 2**) · Lobby 에 Host 버전 기록 · 코드 참가 / 랜덤 참가 쪽 Relay 전 비교 · NGO 연결 승인 비교가 **이미 들어갔다.** 이 문서 3 · 4절의 1차 구현(같은 이름의 `Application/GameProtocolVersion.cs` · 참가자 Player Data · Host 감시 · 승인 처리)은 이름이 겹쳐 컴파일 오류가 나고 하는 일도 겹치므로 **모두 버렸다.** 지금 이 작업이 main 에 더하는 것은 12절(버전 불일치 팝업을 「업데이트 / 상대 옛 버전」으로 나누기) · 9절(게임 시작 업데이트 안내) · 10절(버전별 매칭 큐, 지금 `hexiege-random-v2`) · 2절(로그인 씬 정리)이다. 3 · 4절은 기록으로만 남긴다.

> **현재 상태 (2026-12-20): 구현 완료 — 미검증(Unity 컴파일 · 실기 테스트 필요).** 클라우드 작업 환경에는 Unity가 없어 컴파일 · 실행 · 실기 확인을 하지 못했다. 구현 기록은 [8절](#8-구현-기록-2026-12-20).

**표기:** `[사용자 결정]` = 사용자 원문이 있는 결정 · `[제안]` = 이 문서의 제안(사용자가 바꿀 수 있음) · **확인 필요** = 코드로 확인할 수 없어 실기 · Unity로 확인할 것. 경로 머리 `Scripts/` = `Assets/_Project/Scripts/`.

---

## 0. 근거로 읽은 규칙

[GameSystemRules](../../../GameSystemRules.md) 인덱스를 읽고 아래 원본을 열었다.

| 규칙 | 원문 요지 | 이 Plan에서 |
|---|---|---|
| [Network](../../../GameSystemRules/GameSystemRules_Network.md) 최상위 원칙 | 화면 · 승패 · 이탈 처리는 역할(Host/Client)과 관계없이 같아야 한다. 새 네트워크 처리는 Client에도 판정 경로가 있어야 한다 | 버전 판정을 Host 쪽 · Client 쪽 모두에 둔다(4-2 「Host 쪽 감시」). 팝업은 역할이 아니라 「누가 옛 버전인가」로만 갈린다 |
| [MatchFlowUI](../../../GameSystemRules/GameSystemRules_MatchFlowUI.md) 규칙 M-2 | 최초 경기 실패 — 로딩 끄고 양쪽 즉시 방 나가기 · 로비 메인 · 알림 「경기를 시작할 수 없습니다.」 · 사유 표시 안 함 | 「로딩 끄기 · 방 나가기 · 로비 메인」 순서는 그대로 따른다. **문구만 다르다** — 버전 불일치는 사용자가 업데이트로 풀 수 있는 실패라 사유를 알려야 한다. 새 규칙 M-5 를 제안한다(6절) |
| [MatchFlow](../../../GameSystemRules/GameSystemRules_MatchFlow.md) 「매칭 성립 후 최초 접속 준비 상한」 | 30초 상한. 실패를 먼저 확인하면 기다리지 않고 바로 정리 | 버전 불일치를 확인하면 곧바로 실패 처리한다(Client 쪽은 Host 가 알아챌 수 있게 3초만 머문다 — 4-2) |
| MatchFlowUI 「공통 UI 규칙」 D-5 알림 팝업 · 공통 UI 규칙 8 · 9 | 알림은 `UIManager.ShowAlert`, 모달, 배경 탭으로 안 닫힘, null 안전 호출 | 두 팝업 모두 `UIManager.Instance?.ShowAlert` / `ShowConfirm` (둘 다 모달) |
| WORKFLOW [5-2] | 씬 변경은 메뉴 스크립트 또는 배치모드, 작업 환경을 보고 추천, 사용자가 정함 | 처음엔 메뉴 스크립트로 만들었으나, 사용자 결정 D-8(「메뉴가 하나씩 쌓이는건 좋지않은데」)에 따라 **씬 파일 직접 편집**으로 바꿨다(2절) |
| WORKFLOW [4] 「테스트 항목 진단 로그 규칙」 · [LogRules](../../../LogRules.md) 1.2 · 1.4 · 1.14 | 테스트 항목마다 로그 판정 수단, `key=value`, 상태 변화 시점에만 | 7절 |

---

## 1. 결정

| # | 내용 | 근거 |
|---|---|---|
| D-1 | 2-1 · 2-4 를 task 문서를 쓰고 진행한다 | `[사용자 결정]` 「task 문서 작성하고 진행하자」(2026-12-20) |
| D-2 | 비교 기준은 앱 버전 글자(`0.1.0`)가 아니라 **코드 상수 GameProtocolVersion**(정수, 지금 1)이다 | `[제안]` 로드맵 행이 이 이름을 쓴다. 앱 버전 글자는 지금 한 번도 올린 적이 없어(0.1.0) 기준으로 쓰면 다른 코드끼리도 「같은 버전」이 된다. 상수는 「통신 내용이 바뀔 때만」 올리면 되므로 그래픽만 바뀐 업데이트끼리는 계속 함께 할 수 있다 |
| D-3 | 막는 지점은 세 겹: ① **Relay 접속 전에** Lobby 정보로 비교 ② **NGO 연결 승인**에서 한 번 더 비교(옛 앱처럼 ①을 모르는 상대 대비) ③ 랜덤 매칭 Host 는 Lobby 의 상대 정보를 읽어 알아챈다 | `[제안]` 로드맵 「pre-Relay · NGO 승인/거절」. ③은 최상위 원칙(양쪽이 같은 화면) 때문에 필요하다 |
| D-4 | ~~매칭 서버(대시보드)에서 같은 번호끼리만 짝짓는 설정은 이번에 하지 않는다~~ → **버전별 매칭 큐로 매칭 단계에서 막는다**(10절) | `[사용자 결정]` 「추천대로」(2026-12-20) — 선택지 「A. 버전마다 매칭 큐 따로(추천)」 |
| D-8 | 로그인 씬 정리는 메뉴 스크립트 없이 씬 파일(`Login.unity`)을 직접 고친다. 시험 스크립트 `UIManagerTestButtonHandler.cs` 도 지운다 | `[사용자 결정]` 「메뉴가 하나씩 쌓이는건 좋지않은데」 · 「추천대로」(삭제 추천) |
| D-9 | 게임 시작 업데이트 확인은 **Google Play 인앱 업데이트**. 권장 = 「업데이트 / 나중에」, 필수 = 「업데이트」만 · 로그인 진행 안 함 | `[사용자 결정]` 「추천대로 하는데 업데이트는 나중으로 미룰수있는 선택지가있어야해 필수업데이트가 있는 경우는 필수로」 |
| D-10 | 필수 여부는 **Android 빌드 번호 = 통신 규약 번호 × 1000 + 출시 순번** 규칙으로 가린다. 스토어 최신 빌드 번호 ÷ 1000 > 내 통신 번호면 필수 | `[제안]` Play 는 필수 여부를 알려 주지 않는다. 서버 설정 없이 Play 정보만으로 가리는 방법이다(9-2) |
| D-5 | 팝업 문구 · 버튼은 아래 표대로 | `[제안]` 바꾸고 싶은 문구가 있으면 알려 주세요 |
| D-6 | `업데이트` 버튼은 Play 스토어의 이 게임 페이지(`com.gorocompany.hexiege`)를 연다 | `[제안]` 앱이 스토어에 올라가 있지 않으면 「찾을 수 없음」 페이지가 열린다 — **확인 필요** |
| D-7 | 재접속 버전 검사는 따로 만들지 않는다 | 재접속 경로가 지금 꺼져 있다(Research 2-2). 다시 켜더라도 재접속은 `StartClient` 를 지나므로 ② 승인 검사를 그대로 받는다 |

**팝업 (D-5)**

| 경우 | 모양 | 본문 | 버튼 |
|---|---|---|---|
| 내 게임이 옛 버전 | 확인 팝업(버튼 2개, 제목 없음) | 새 버전이 나왔어요.⏎업데이트한 뒤 다시 시도해 주세요. | `업데이트`(스토어 열기) · `닫기` |
| 상대 게임이 옛 버전(또는 번호를 모르는 옛 앱) | 알림 팝업(버튼 1개) | 제목 `알림` · 상대방과 게임 버전이 달라 경기를 시작할 수 없습니다. | `확인` |

---

## 2. 작업 1 — 로그인 씬 `test` 버튼 정리

| 파일 | 변경 |
|---|---|
| `Scenes/Login.unity` | **씬 파일(YAML)을 직접 고쳤다.** `test` 오브젝트와 그 자식 `Text (TMP)` 의 블록 10개(오브젝트 2 · 컴포넌트 8)를 빼고, 부모 `LoginRoot` 의 자식 목록에서 `test` 한 줄을 뺐다. 다른 줄은 바뀌지 않았다(차이 = 삭제 284줄 · 추가 0줄). 뺀 블록의 번호를 가리키는 곳이 파일에 남아 있지 않음을 확인했다 |
| `Scripts/Debug/UIManagerTestButtonHandler.cs` (+ .meta) · `Scripts/Debug.meta` | **삭제.** 이 오브젝트 말고는 쓰는 곳이 없다(Research 1절). 폴더에 이 파일 하나뿐이라 빈 폴더와 그 .meta 도 지웠다(git 은 빈 폴더를 남기지 않아 .meta 만 남으면 Unity 가 경고한다) |

- WORKFLOW [5-2] 는 씬 변경을 메뉴 스크립트나 배치모드로 하라고 하지만, 사용자 결정 D-8 에 따라 이번에는 씬 파일을 직접 고쳤다. 꺼진 오브젝트 하나를 통째로 빼는 일이라 다른 오브젝트와 얽힌 참조가 없다. 테스트 뒤 [5-2] 에 「직접 편집」을 셋째 방식으로 적을지 사용자에게 묻는다(6절).
- 처음 쓴 메뉴 스크립트(`LoginTestObjectCleanup.cs`)는 저장소에 올리기 전에 지웠다.

---

## 3. 작업 2 — 통신 규약 번호와 비교 규칙 (🔴 main PR #19 로 대체 — 기록만)

| 파일 | 변경 |
|---|---|
| **새 파일** `Scripts/Application/GameProtocolVersion.cs` | `Current = 1` 상수 · Lobby/Player Data 키 이름 `ProtocolVersion` · NGO 접속 데이터 글자 변환(`HXPV:1`) · 두 번호 비교(같음 / 상대가 높음 = 내가 업데이트 필요 / 상대가 낮음 / 상대 번호 모름) · 불일치 정보 묶음(`VersionMismatchInfo`) · 진단 로그 머리 `[VERSION-CHECK]` |

비교 결과 규칙:

| 결과 | 뜻 | 보여 줄 팝업 |
|---|---|---|
| Same | 같다 | 없음(정상 진행) |
| PeerNewer | 상대가 높다 = 내가 옛 버전 | 업데이트 팝업 |
| PeerOlder | 상대가 낮다 | 「상대방과 게임 버전이 달라…」 |
| PeerUnknown | 상대가 번호를 안 보냈다 = 이 기능 이전의 옛 앱 | 「상대방과 게임 버전이 달라…」 |

---

## 4. 작업 2 — 막는 자리 (🔴 main PR #19 로 대체 — 기록만, 12절 참조)

### 4-1. 방에 번호 적기 (`Scripts/Infrastructure/Network/LobbyManager.cs`)

- 방을 만드는 두 곳(`CreateLobbyAsync` · `CreateOrJoinLobbyByMatchIdAsync` 의 생성 옵션)에 Lobby Data `ProtocolVersion = Current` 를 더한다. → 방에 들어오는 사람은 Host 의 번호를 읽을 수 있다.
- 새 메서드
  - `TryGetHostProtocolVersion(out int)` — 현재 방 Data 의 번호 읽기(없으면 false = 옛 앱)
  - `PublishMyProtocolVersionAsync()` — 참가한 쪽이 자기 번호를 **자기 플레이어 Data** 에 적는다(`UpdatePlayerAsync`). Host 가 상대 번호를 읽는 길이다
  - `TryGetPeerPlayerProtocolVersion(out bool peerPresent, out int)` — Host 가 다시 읽은 방에서 상대 플레이어의 번호 읽기

### 4-2. 랜덤 매칭 (`NetworkGameManager.StartMatchmadeGameAsync` 이후)

| 역할 | 처리 |
|---|---|
| 참가한 쪽(Client) | 방 참가 직후 자기 번호를 플레이어 Data 에 적고 → Host 번호와 비교 → **다르면** Host 가 읽을 수 있게 3초 머문 뒤 준비 실패(사유 `VersionMismatch`)로 끝낸다. Relay 에는 접속하지 않는다 |
| 만든 쪽(Host) | 기존 흐름(Relay 할당 → 참가 코드 기록 → StartHost)은 그대로. 옆에서 **상대 번호 감시**를 1.5초마다(최대 20번 ≈ 30초 상한 안) 돈다 — 방을 다시 읽어 상대 번호가 보이면 비교, 같으면 감시 끝, **다르면** 준비 실패(사유 `VersionMismatch`). 준비가 끝나거나 실패하면 감시도 멈춘다 |

준비 실패(`VersionMismatch`)는 기존 `FailRandomMatchPreparation` 을 그대로 지나므로 연결 · 방 정리는 지금 실패와 같다. 다른 것은 화면 문구뿐이다(4-5).

### 4-3. 코드로 참가 (`NetworkGameManager.JoinGameAsync`)

- 방 참가 직후 Host 번호와 비교 → **다르면** 방을 나가고 「버전 불일치」 알림을 보낸 뒤 끝낸다(Relay 접속 안 함). 방을 만든 쪽은 지금처럼 방 화면에서 계속 기다린다(경기 준비가 시작되지 않았으므로 알릴 실패가 없다).

### 4-4. NGO 연결 승인 (`StartNetworkHost` · `StartNetworkClient`)

- 접속하는 쪽: `StartClient` 직전에 접속 데이터에 `HXPV:<번호>` 를 넣는다.
- Host: `StartHost` 직전에 연결 승인을 켜고 승인 처리기를 단다. Host 자신의 접속은 항상 승인. 상대의 번호가 같으면 승인, **다르거나 없으면 거절** — 거절 사유 글자 `VersionMismatch:host=<번호>` 를 상대에게 보낸다.
  - 랜덤 준비 중에 거절했으면 Host 쪽도 준비 실패(`VersionMismatch`).
- 접속하던 쪽: 끊김을 받았을 때 거절 사유가 `VersionMismatch` 로 시작하면, 일반 「연결 끊김」 대신 「버전 불일치」로 처리한다(랜덤 준비 중이면 준비 실패 `VersionMismatch`, 아니면 버전 불일치 알림).
- 싱글플레이는 NGO 를 켜지 않으므로 영향이 없다(Research 2-2).

### 4-5. 화면 (`Scripts/Presentation/UI/ViewModels/BattleViewModel.cs` · 새 파일 `Scripts/Infrastructure/AppStoreLink.cs`)

- 새 진입점 `EnterVersionMismatch(info)`: 로딩 끄기 → 접속 중 표시 내리기 → 방 나가기(기존 `CancelHosting`, 로비 메인) → 1절 표의 팝업. 순서는 규칙 M-2 와 같다.
- 들어오는 길: ① 랜덤 준비 실패의 사유가 `VersionMismatch` 일 때(기존 「경기를 시작할 수 없습니다」 대신) ② 새 알림 `OnVersionMismatch`(코드 참가 · 승인 거절).
- `업데이트` 버튼 → `AppStoreLink.OpenStorePage()` — Android 는 `market://details?id=<앱 식별자>`, 그 밖에는 `https://play.google.com/store/apps/details?id=<앱 식별자>`. `BattleViewModel` 은 엔진 기능을 쓰지 않는 구조라 이 일은 Infrastructure 의 새 파일이 맡는다.

---

## 5. 위험 · 한계

- **컴파일 미확인:** Unity 가 없어 컴파일하지 못했다. 처음 열 때 오류가 나면 Console 첫 오류를 알려 주세요.
- **같은 상대와 다시 매칭:** ~~D-4 때문에 반복될 수 있다~~ → 버전별 큐(10절)로 매칭 단계에서 막혀 생기지 않는다.
- **옛 앱(이 기능 이전 빌드):** 옛 앱은 아무 검사를 하지 않는다. 새 앱이 Host 면 승인에서 거절해 새 앱 쪽에 「상대 버전이 달라」가 뜨고, 옛 앱은 지금처럼 일반 실패를 본다. 새 앱이 참가자면 Host 번호가 없는 것을 보고 Relay 전에 멈춘다(옛 앱 Host 는 30초 상한 뒤 일반 실패).
- **NGO 자체 검사가 먼저 끊는 경우:** 양쪽 네트워크 프리팹 목록이 다르면 NGO 가 승인 전에 끊을 수 있다(**확인 필요**, Research 2-5). 그 경우에도 ① Relay 전 비교가 먼저 막으므로, 이 기능이 들어간 빌드끼리는 영향이 없다.
- **Lobby 요청 횟수:** Host 감시가 1.5초마다 방을 다시 읽는다(최대 20번). 참가한 쪽의 기존 참가 코드 대기(1초마다 최대 15번)보다 촘촘하지 않다.
- **번호 올리기를 잊으면:** 통신 내용이 바뀌었는데 번호를 안 올리면 지금처럼 다른 코드끼리 만난다. `GameProtocolVersion.cs` 주석에 「언제 올리나」를 적었다. 문서 반영 단계에서 TDD_Network 에도 적을 것을 제안한다(6절).

---

## 6. 테스트 뒤 문서 반영 제안 ([7]~[11] 단계에서 사용자 확인 후)

- **WORKFLOW [5-2]:** 씬 파일 직접 편집을 셋째 방식으로 적을지(D-8).
- **출시 절차(11절)를 상시 문서에 둘 곳:** TDD(빌드 · 출시) 또는 PROJECT_STATUS.
- **game-programmer 메모리 `logging.md`:** 지운 `UIManagerTestButtonHandler` 행 정리.

- **MatchFlowUI 새 규칙 M-5 「버전 불일치」:** 1절 팝업 표 · M-2 와 같은 정리 순서 · 역할과 무관(누가 옛 버전인가로만 갈림).
- **TDD_Network:** 「GameProtocolVersion/build 호환은 … 별도 작업이다」 문장을 실제 구조(세 겹 검사 · 번호를 올리는 때)로 바꾼다.
- **ROADMAP:** 높음 행을 「구현 · 미검증」으로, 남은 것(매칭 서버 필터 D-4, 재접속 D-7)을 적는다.
- **PROJECT_STATUS · WORK_HISTORY:** 테스트 결과에 맞춰.

---

## 7. 테스트 항목 ↔ 진단 로그

모든 줄은 개발 로그(`GameLog.Dev`, 축 B = **개발 — 제안**, 테스트 뒤 남길지 사용자가 정함)이고 메시지 머리가 `[VERSION-CHECK]`, 데이터 첫 키가 `DiagRev=1` 이다. 로그 검색어: `[VERSION-CHECK]`.

| # | 테스트 항목 | 로그 이벤트 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|---|
| T1 | 로그인 씬 정리 | (로그 없음 — 씬 파일 직접 편집) | — | Login 씬 Hierarchy 의 `LoginRoot` 아래에 `test` 가 없다 · Console 에 「Missing Script」 경고가 없다 · 로그인 화면이 전과 같다 |
| T2 | 같은 버전끼리 랜덤 매칭 → 정상 경기 | `PeerCompared` (Client) · `PeerCompared` (Host 감시) · `ApprovalDecision` | 비교 · 승인 때 | `Result=Same` 두 줄 + `Approved=True` |
| T3 | 같은 버전끼리 방 코드 참가 → 정상 경기 | `PeerCompared Path=CustomJoin` · `ApprovalDecision` | 같음 | `Result=Same`, `Approved=True` |
| T4 | 버전이 다른 랜덤 매칭(옛 번호 빌드 ↔ 새 번호 빌드) | Client `PeerCompared Result=PeerNewer/PeerOlder` → `MismatchFail` · Host `PeerCompared Path=RandomHostWatch` → `MismatchFail` · 양쪽 `MismatchShown` | 비교 · 실패 · 팝업 | 양쪽 모두 `MismatchShown`, 옛 번호 쪽 `Popup=Update`, 새 번호 쪽 `Popup=PeerOld`. 게임 씬으로 넘어가지 않음 |
| T5 | 버전이 다른 방 코드 참가 | `PeerCompared Path=CustomJoin Result≠Same` → `MismatchShown` | 같음 | 참가한 쪽만 팝업, 방을 만든 쪽은 방 화면 유지 |
| T6 | 업데이트 버튼 | `StoreOpened` | 버튼 누름 | `Url=market://details?id=com.gorocompany.hexiege`(Android) |
| T7 | 승인 검사(①을 거치지 않는 경우) | `ApprovalDecision Approved=False` (Host) · `ApprovalRejectedSeen` (Client) | 승인 · 끊김 | 거절 줄과 팝업 줄. 일반 시험으로는 만들기 어렵다 — ① 이 먼저 막기 때문. 정적 확인으로 대신할 수 있다 |
| T8 | 싱글플레이 영향 없음 | (없음) | — | `[VERSION-CHECK]` 줄이 하나도 없어야 정상 |
| T9 | 버전별 매칭 큐 | (Console · 기존 로그) `매칭 티켓 생성` | 매칭 시작 | 대시보드에 `hexiege-random-v2` 큐를 만든 뒤 티켓이 만들어지고 매칭된다. 번호가 다른 두 빌드는 서로 매칭되지 않고 대기만 한다 |
| T10 | 게임 시작 업데이트 확인(에디터) | `[APP-UPDATE] Checked` | 게임 시작 | `Kind=None, Reason=NotAndroid` · 팝업 없음 · 로그인 그대로 |
| T11 | 권장 업데이트(Play 내부 테스트 트랙) | `[APP-UPDATE] Checked Kind=Recommended` → `PopupShown` → `Choice` | 시작 · 버튼 | 「업데이트 / 나중에」 팝업. 나중에 → 로그인 진행 |
| T12 | 필수 업데이트(Play 내부 테스트 트랙) | `[APP-UPDATE] Checked Kind=Mandatory` → `PopupShown` · `Choice` → `FlowRequested` | 시작 · 버튼 | 「업데이트」만 있는 팝업, 로그인으로 안 넘어감. Play 화면에서 취소해도 같은 팝업이 다시 뜸 |

**Play 업데이트 시험(T11 · T12):** Play Console 내부 테스트 트랙에 빌드 번호가 높은 빌드를 올리고, 기기에는 그보다 낮은 빌드를 **Play 에서** 설치해야 한다(직접 설치한 apk 는 Play 가 업데이트를 알려 주지 않는다). 권장 = 같은 천의 자리(예: 2001 설치 → 2002 업로드), 필수 = 더 높은 천의 자리(예: 2001 설치 → `Current` 를 3 으로 바꾼 3001 업로드). 3001 을 올리면 대시보드에 `hexiege-random-v3` 큐도 필요하다.

**버전이 다른 빌드 만드는 법(T4 · T5):** `GameProtocolVersion.cs` 의 `Current` 를 2 로 바꾼 빌드 하나 + 1 그대로인 에디터(또는 다른 기기). 시험이 끝나면 1 로 되돌린다. MPPM(에디터 가상 플레이어)은 같은 코드를 쓰므로 번호를 다르게 할 수 없다.

---

## 9. 게임 시작 — 업데이트 안내 (2026-12-20 추가)

### 9-1. 바꾸는 것

| 파일 | 변경 |
|---|---|
| **새** `Assets/Editor/AppUpdateDependencies.xml` (+ .meta) | Google Play 인앱 업데이트 라이브러리 `com.google.android.play:app-update:2.1.0` 를 External Dependency Manager 에 등록 |
| `Assets/Plugins/Android/mainTemplate.gradle` | 위 라이브러리 한 줄. Android Resolver 가 만드는 줄과 같은 모양으로 넣었다(Resolve 를 다시 돌려도 같은 줄이 된다) |
| **새** `Scripts/Infrastructure/PlayAppUpdate.cs` (+ .meta) | Play 에 「새 버전이 있나」 묻기(4초 상한) · 권장/필수 가르기 · Play 업데이트 화면 열기(못 열면 스토어 페이지) |
| `Scripts/Bootstrap/LoginBootstrapper.cs` | `Start` 에서 로그인 시작 전에 확인. 필수 → 팝업만 띄우고 멈춤 · 권장 → 팝업(어느 버튼이든 로그인 계속) · 없음/확인 불가 → 바로 로그인 |

### 9-2. 권장과 필수를 가르는 규칙 (D-10)

- Play 는 「이 업데이트가 필수인가」를 알려 주지 않는다. 대신 **스토어 최신 빌드 번호**는 알려 준다.
- 그래서 **Android 빌드 번호(Player Settings → Bundle Version Code) = 통신 규약 번호 × 1000 + 출시 순번**으로 붙인다. 예: 프로토콜 2 의 출시 = 2001, 2002 … / 프로토콜 3 의 첫 출시 = 3001.
- 게임은 스토어 최신 빌드 번호 ÷ 1000 의 몫을 내 통신 번호(`GameProtocolVersion.Current`)와 비교한다. 몫이 크면 **필수**, 아니면 **권장**.
- 번호를 이 규칙대로 붙이지 않으면(1, 2, 3 …) 몫이 0 이라 모든 업데이트가 권장으로만 나온다. 지금 빌드 번호는 **1** 이고 프로토콜은 **2** 라 다음 출시부터 2001 로 붙여야 한다(Play 는 번호가 커지기만 하면 받는다).

### 9-3. 팝업

| 경우 | 모양 | 본문 | 버튼 |
|---|---|---|---|
| 권장 | 확인 팝업(버튼 2개) | 새 버전이 나왔어요.⏎지금 업데이트할까요? | `업데이트`(Play 업데이트 화면) · `나중에`(닫기 — 다음 실행 때 다시 물음) |
| 필수 | 알림 팝업(버튼 1개, 제목 `필수 업데이트`) | 새 버전이 나왔어요.⏎업데이트해야 게임을 계속할 수 있어요. | `업데이트`(Play 업데이트 화면 — 취소하고 돌아와도 같은 팝업이 다시 뜸) |

### 9-4. 한계

- Play 에서 설치한 Android 앱에서만 동작한다. 에디터 · 직접 설치한 빌드는 팝업이 뜨지 않는다(로그 `Reason=NotAndroid` 또는 `NoUpdate`/`Error`).
- Play 의 업데이트 정보는 스토어 반영까지 시간이 걸린다(Play 쪽 동작 — 확인 필요).
- 라이브러리 함수 이름 · 사용법은 Google 라이브러리 2.x 기준으로 기억에 따라 썼다. 컴파일 · 실기 미확인 — **확인 필요**.

---

## 10. 랜덤 매칭 — 버전별 큐 (2026-12-20 추가)

| 파일 | 변경 |
|---|---|
| `Scripts/Infrastructure/Network/MatchmakerManager.cs` | 큐 이름을 `"hexiege-random"` → `"hexiege-random-v" + GameProtocolVersion.Current` (main 의 Current = 2 → `hexiege-random-v2`). 옛 줄은 주석으로 남김 |

- 번호가 다르면 큐가 달라 매칭 서버가 짝을 지을 수 없다. 경기 직전 검사(4절)는 안전장치로 남는다.
- **🔴 UGS 대시보드에 `hexiege-random-v2` 큐가 있어야 한다.** 기존 `hexiege-random` 큐를 복사해 이름만 바꾸면 된다(풀 `default-pool`, 2명). 큐가 없으면 랜덤 매칭이 「매칭을 진행하지 못했습니다」로 실패한다.
- 이 기능 이전 빌드는 계속 `hexiege-random` 을 쓰므로 새 빌드와 만나지 않는다.
- 방 코드 참가는 코드로 바로 들어가는 방식이라 미리 거를 수 없다. 방에 들어간 순간 비교하는 4-3 을 그대로 쓴다.

---

## 11. 출시 때 할 일 (사용자용)

1. **판정 · 동기화 규약이 바뀌었나?** (RPC 인자 · 판정 규칙 · 동기화 데이터 형식 — `LobbyManager.cs` 의 `GameProtocolVersion` 주석 기준) — 바뀌었으면 `GameProtocolVersion.Current` 를 1 올리고, UGS 대시보드에 새 큐 `hexiege-random-v<새 번호>` 를 만든다(기존 큐 복사).
2. **빌드 번호(Bundle Version Code)** = `Current × 1000 + 출시 순번`. 프로토콜을 올렸으면 순번은 1부터 다시(예: 3001).
3. Play 에 올리면, 옛 버전 사용자는 다음 실행 때 — 1번에서 번호를 올렸으면 **필수**, 아니면 **권장** 팝업을 본다.

---

## 12. 버전 불일치 팝업 나누기 — main 위에 더하는 것 (2026-12-20 03:4x)

main(PR #19)은 버전이 다르면 코드 참가에서는 일반 오류(화면에는 「참가 실패 — 방 코드와 방 상태를 확인해주세요」), 랜덤에서는 일반 준비 실패(「경기를 시작할 수 없습니다.」)를 보여 준다. 업데이트하면 풀리는 문제인데 화면이 그 사실을 알려 주지 않는다. 그래서 다음만 더한다.

| 파일 | 변경 |
|---|---|
| **새** `Scripts/Infrastructure/Network/VersionMismatchInfo.cs` (+ .meta) | 불일치 한 건의 정보 — 상대 버전 · 관계(상대가 높음 / 낮음 / 모름) · 진단 머리 `[VERSION-CHECK]` |
| `Scripts/Infrastructure/Network/NetworkGameManager.cs` | `OnVersionMismatch` · `LastVersionMismatch` · `ProtocolMismatchNotice` · `ProtocolMismatchPreparationReason`. 코드 참가 불일치: `OnError` 대신 `OnVersionMismatch`(옛 줄 주석). 랜덤 참가 불일치: 실패 전에 정보 기록. Client 끊김: 거절 사유가 main 의 안내 문구와 같으면 버전 불일치로 처리 |
| `Scripts/Presentation/UI/ViewModels/BattleViewModel.cs` | `EnterVersionMismatch` — 상대가 높음 → 업데이트 팝업(Play 업데이트 화면) · 상대가 낮음 → 「상대방과 게임 버전이 달라…」 · 모름 → main 의 안내 문구 |

- 랜덤 매칭은 10절 버전별 큐 때문에 버전이 다른 상대와 애초에 매칭되지 않으므로, 이 팝업은 주로 **방 코드 참가**에서 보인다.
- `LobbyManager.cs` 는 main 그대로다(이 작업에서 고치지 않음).

---

## 8. 구현 기록 (2026-12-20)

> 🔴 아래 표의 `Application/GameProtocolVersion.cs` · `LobbyManager.cs` · `NetworkGameManager.cs` 1차 내용은 main PR #19 와 겹쳐 버렸다(머리말 참조). 지금 남은 변경은 12 · 9 · 10 · 2절이며, 패치 기준은 main `38095b96` 이다.

클라우드 작업 환경에서 메인 세션이 직접 썼다(Unity 없음 — 컴파일 · 실행 · 실기 미확인). 저장소 커밋은 사용자 지시가 있을 때만 한다(CLAUDE.md 규칙 5).

| 파일 | 내용 |
|---|---|
| `Scenes/Login.unity` · 삭제 `Scripts/Debug/UIManagerTestButtonHandler.cs` (+ .meta, `Scripts/Debug.meta`) | 2절 — 씬 파일 직접 편집(처음 쓴 메뉴 스크립트는 올리기 전에 지움) |
| 새 `Assets/Editor/AppUpdateDependencies.xml` · `Plugins/Android/mainTemplate.gradle` · 새 `Scripts/Infrastructure/PlayAppUpdate.cs` · `Scripts/Bootstrap/LoginBootstrapper.cs` | 9절 게임 시작 업데이트 안내 |
| `Scripts/Infrastructure/Network/MatchmakerManager.cs` | 10절 버전별 큐 |
| 새 `Scripts/Application/GameProtocolVersion.cs` (+ .meta) | 3절 번호 · 비교 · 변환 · `VersionMismatchInfo` · 진단 머리 |
| 새 `Scripts/Infrastructure/AppStoreLink.cs` (+ .meta) | 4-5 스토어 열기 |
| `Scripts/Infrastructure/Network/LobbyManager.cs` | 4-1 — 방 생성 두 곳에 번호 기록, `TryGetHostProtocolVersion` · `PublishMyProtocolVersionAsync` · `FetchPeerProtocolVersionAsync`(🔴 `CurrentLobby` 를 바꾸지 않는다 — 감시가 방 나가기와 겹쳐도 나간 방이 되살아나지 않게) |
| `Scripts/Infrastructure/Network/NetworkGameManager.cs` | 4-2 · 4-3 · 4-4 — `OnVersionMismatch` · `LastVersionMismatch`, 코드 참가 Relay 전 비교, 랜덤 Client 비교(`CheckHostProtocolVersionAsRandomClientAsync`) · Host 감시(`WatchPeerProtocolVersionAsync`), 연결 승인(`ConfigureVersionHandshake` · `HandleVersionApproval`), Client 끊김에서 거절 사유 판별 |
| `Scripts/Presentation/UI/ViewModels/BattleViewModel.cs` | 4-5 — `EnterVersionMismatch`, 랜덤 준비 실패 사유 분기, 구독 · 해제 |

**계획과 달라진 점**
- 연결 승인 켜기를 Host 뿐 아니라 **Client 쪽에도** 한다. NGO 는 접속하는 쪽의 승인 설정이 켜져 있을 때만 접속 데이터를 보내고 양쪽 설정이 같아야 접속을 받아 준다고 알고 있어서다(패키지 원본 미확인 — **확인 필요**). 씬 · Inspector 의 `ConnectionApproval` 칸은 바꾸지 않았다(실행 중 `StartHost` · `StartClient` 직전에 코드로 켠다).
- 기존 줄을 지운 곳은 없다. `CreateOrJoinLobbyByMatchIdAsync` 의 방 정보 목록에 항목을 하나 더하면서 앞 항목 끝에 쉼표만 붙었다.

**정적 확인(직접 한 것):** 새로 쓴 파일과 고친 파일의 중괄호 · 괄호 짝(문자열 · 주석 제외) 0 차이. 새 이름(`GameProtocolVersion` · `VersionMismatchInfo` · `ProtocolVersionRelation` · `AppStoreLink`)이 기존 코드와 겹치지 않음. `StartHost` · `StartClient` 를 부르는 곳이 `StartNetworkHost` · `StartNetworkClient` 두 곳뿐임. 컴파일은 하지 못했다.
