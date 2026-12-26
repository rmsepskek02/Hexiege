# Plan — 서든데스 화면 연출 연결

## 이 계획이 하려는 일 (쉬운 설명)

경기 화면 왼쪽 위 묶음 맨 위에 점유율 게이지 줄과 남은 시간 줄을 놓고, 9분 30초에 「서든데스 30초 전!」 띠를 잠깐 띄우고, 서든데스 동안 화면 가장자리를 빨갛게 깜빡이게 해요.
새 스크립트 하나(`SuddenDeathHudUI`)가 판정 코드의 값을 읽어 이 그림들을 켜고 끄고 움직여요. 판정 규칙은 그대로예요.
씬은 메뉴 스크립트 없이 Game.unity 를 직접 고쳐요. 원래 골드 글자 옆에 붙던 「서든 09:58」 글자는 새 타이머로 대신해요.

> 기존 로직 제거 없음 — `GameHudUI` 의 옛 타이머 함수는 호출만 끄고, 사용자 테스트 통과 뒤 삭제해요.

---

## 1. 화면에 보이는 것

> 2026-12-20 사용자 검토로 바뀐 배치: 처음에는 가운데 위에 큰 게이지 · 경과 시간 타이머를 두었으나, 「hud가 화면을 가리는부분이 좀 걸리는데」 → 가림을 줄이는 3안 중 **C안(왼쪽 합치기)** 선택 → 「바를 제일 위로 돌려서 조금 더 크게」. 그래서 가운데에는 아무것도 두지 않고, 왼쪽 위 묶음 맨 위에 게이지 줄을 크게 둔다. 게이지 아래 경과 시간 타이머는 없앴다.

| # | 무엇 | 언제 | 어떻게 |
|---|---|---|---|
| 1 | 게이지 줄 (왼쪽 위 묶음 맨 위) | 멀티 경기 타이머가 돌 때 | 「파랑 수 · 게이지 · 빨강 수」 한 줄. 파랑은 왼쪽부터, 빨강은 오른쪽부터 「팀 타일 ÷ 중립 포함 전체 타일」 만큼 찬다. 이 줄이 보이는 동안 원래 파랑/빨강 타일 수 두 줄은 숨긴다(싱글플레이에서는 원래 두 줄 그대로) |
| 2 | 70% 핀 2개 + 흰 눈금선 | 게이지와 함께 | 파란 머리 = 왼쪽에서 70%(파랑 승리선), 빨간 머리 = 왼쪽에서 30%(빨강 승리선). 비율은 판정 상수 7/10. 작은 게이지에서도 보이도록 핀(44)을 게이지 높이(38)보다 크게, 게이지 안에 흰 세로선을 함께 |
| 3 | 남은 시간 줄 (게이지 줄 아래, 골드 줄 위, 모래시계 아이콘) | 게이지와 함께 | 서든데스 전: 서든데스(체크포인트)까지 남은 시간(흰색). 서든데스 중: 경기 종료(강제 판정)까지 남은 시간(빨간색). 올림 |
| 4 | 경고 띠 | 체크포인트 30초 전 ~ 체크포인트 사이 처음 들어온 순간, 경기당 1번 | 0.25초 나타나기 · 머물기 · 0.5초 사라지기, 전체 3초. 서든데스 시작 · 경기 종료 때 바로 끔 |
| 5 | 빨간 테두리 | 서든데스 중, 결과가 정해지기 전 | 알파 0.35 ~ 0.9 를 1.6초 주기 사인 곡선으로. 일시정지와 무관하게 unscaledTime |

- 서든데스 표시 조건: `IsSuddenDeath` 이고 경과 시간 ≥ 체크포인트 − 2초 (Client 표시 지연 허용 + 재경기 때 남은 상태 차단).
- 경기 종료(어떤 경로든) 뒤: 경고 띠 · 테두리 끔. 게이지 줄 · 남은 시간 줄은 멈춘 값 그대로 둠.
- 싱글플레이: `IsRunning` 이 false 라 게이지 줄 · 남은 시간 줄을 숨기고 원래 타일 두 줄을 보임(지금 동작 유지, 사용자 결정 대기).

## 2. 씬 배치 (Game.unity 직접 수정)

| 오브젝트 | 부모 · 순서 | 배치 (캔버스 단위) |
|---|---|---|
| `SuddenDeathHud` (+ `SuddenDeathHudUI`, 그림 없음) | `GameHUD`, StatsPanel 바로 뒤 | 부모 전체(크기 0) |
| `TileGaugeRow` (처음 꺼짐) → `BlueCountText` · `Gauge`(`Track` · `FillArea`(BlueFill · RedFill) · `Frame` · `PinArea`(RedTick · BlueTick · RedPin · BluePin)) · `RedCountText` | `StatsPanel` 맨 위 | 줄 330×78. 게이지 220×38(왼쪽 54), 안쪽 칸은 가장자리 7 안쪽. 눈금 폭 4. 핀 44×44, 끝이 안쪽 윗선 8 아래. 숫자 Maplestory Bold 34 |
| `TimerRow` (처음 꺼짐) → `TimerImage` · `TimerCountdownText` | `StatsPanel` 두 번째 | GoldRow 를 그대로 본뜸(140×50, 아이콘 40, 글자 100) |
| `SuddenDeathWarning` (처음 꺼짐, CanvasGroup) → `Icon` · `MessageText` | `SafeAreaContainer`, GameHUD 바로 뒤 | 가운데, 높이 72% 지점, 900×190 |
| `SuddenDeathBorder` (처음 꺼짐) | `[UI]` 바로 아래, SafeAreaContainer 앞 | 화면 전체(SafeArea 밖까지). 다른 UI 보다 먼저 그려져 아무것도 가리지 않음 |

- StatsPanel 의 세로 정렬은 꺼진 줄을 건너뛰므로, 줄을 켜고 끄는 대로 자리가 잡힌다.
- 모든 새 Image · 글자: 터치 받지 않음(raycastTarget 0).
- 9-slice 배율(PixelsPerUnitMultiplier): 게이지 틀 300/(22×38/56), 채움 300/(14×38/56), 경고 띠 230/60, 테두리 2.4.
- 글자 외곽선: 스크립트가 Awake 에서 게이지 줄 숫자 · 경고 문구에 outlineWidth 0.25 를 줌(글자마다 재질 사본).

## 3. 바꾸는 파일

| 파일 | 무엇 |
|---|---|
| `Scripts/Presentation/UI/SuddenDeathHudUI.cs` (+ .meta) | 새 스크립트 |
| `Scripts/Presentation/UI/GameHudUI.cs` | `UpdateMatchTimerDisplay()` 호출만 주석 처리(옛 「서든 09:58」 글자 끔) |
| `Scenes/Game.unity` | 위 2절 오브젝트 추가 · 연결 |
| 이 task 문서 | |

## 4. 테스트 항목 ↔ 진단 로그 (WORKFLOW [4])

테스트용 시간 단축: 에디터 · 개발 빌드에서 PlayerPrefs `Hexiege.DebugCheckpointSec` = 60, `Hexiege.DebugForcedSec` = 120 (main 기존 기능).

| # | 확인할 것 | 로그 (`[SDHUD-1220]`, `Rev=1`) |
|---|---|---|
| T1 | 멀티 경기 시작 때 왼쪽 위 맨 위에 게이지 줄 · 그 아래 남은 시간 줄이 양쪽에 보이고 원래 타일 두 줄은 숨음. 싱글에서는 원래대로 | `Event=HudVisible Visible=True` |
| T2 | 게이지가 타일 수와 맞게 참, 핀이 70% · 30% 지점 | `Event=Gauge First=True BlueTiles= RedTiles= TotalTiles=` |
| T3 | 체크포인트 30초 전에 경고 띠가 3초 떴다 사라짐(경기당 1번) | `Event=Warning ElapsedSec=` |
| T4 | 서든데스 진입 때 남은 시간이 빨간 종료까지 남은 시간으로 바뀜, 테두리 깜빡임 | `Event=SuddenDeathShown On=True`, `Event=Border On=True` |
| T5 | 결과가 나면 테두리 · 경고가 꺼짐 | `Event=GameEndCleanup`, `Event=Border On=False Ended=True` |
| T6 | 재경기 때 남은 시간 · 게이지가 처음부터, 테두리 없음 | `Event=HudVisible` 또는 `Event=Gauge First=True` 다시 |
| T7 | 「서든 09:58」 글자가 더 이상 안 생김 | (화면 확인) |
| T8 | 남은 시간이 체크포인트까지 줄어들고(00:00 = 서든데스 시작), 서든데스 때 빨간 종료까지 남은 시간으로 바뀜 | `Event=Countdown Target=Checkpoint`, `Event=Countdown Target=Forced` |

### 4-1. 결과 (2026-12-26, 폰 2대)

Note10(Android 12)과 S22(Android 16), main `4bd347a4` 개발 빌드. **시간을 60초/120초로 줄인 시험**이다. 줄이지 않은 10분/12분 경기는 아직 하지 않았다. 판정은 메인 세션이 했다.

| # | 결과 |
|---|---|
| T1 | PASS. 싱글플레이에서는 게이지와 남은 시간 줄 없이 원래 표시 |
| T2 | PASS |
| T3 | PASS |
| T4 | PASS |
| T5 | PASS |
| T6 | PASS |
| T7 | PASS. 옛 「서든 mm:ss」 글자가 나오지 않음 |
| T8 | PASS |

- **아쉬운 점:** 빨간 글자(빨강 타일 수, 서든데스 남은 시간)가 빨간 땅 위에서 잘 안 보인다. S22에서 뚜렷했다. 양 팀 타일 수는 흰색, 서든데스 남은 시간은 노란색으로 바꾸고 둘 다 진한 외곽선을 두르기로 했다(사용자 결정 2026-12-26, 구현 전).
- **남은 것:** 위 글자, 줄이지 않은 경기, 배경음악. [남은 시험](../../2026-12-26/21_35_two-phone-remaining-tests/Testcase.md) R1 · R5 · R6.

## 5. 위험 요소

- Unity 컴파일 · 씬 로드: 폰 2대에 설치한 빌드로 확인함(4-1). *(2026-12-26 갱신 — 종전 「미확인(이 환경에서 실행 불가)」)*
- 9-slice 가 아주 짧을 때(타일 수가 매우 적을 때) 채움 끝 모양이 눌려 보일 수 있음 — Unity 가 모서리를 줄여 그림.
- 기기마다 SafeArea 위 여백이 달라 게이지 높이가 조금씩 다름(항상 카메라 구멍 아래에 붙음).
- 판정 쪽 `IsSuddenDeath` 재경기 미초기화는 화면에서만 막음 — 판정 수정은 범위 밖.
