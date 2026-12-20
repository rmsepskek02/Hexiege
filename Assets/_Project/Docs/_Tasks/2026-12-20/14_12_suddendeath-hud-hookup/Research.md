# Research — 서든데스 화면 연출 연결 (게이지 · 핀 · 타이머 · 경고 띠 · 테두리)

## 이 작업이 무엇인가요 (쉬운 설명)

서든데스 판정 규칙(10분에 타일 70% 승리, 10~12분 서든데스, 12분 강제 판정)은 2026-12-20 PR #19 로 main 에 들어왔어요(병합 커밋 `38095b96`).
그런데 화면에는 골드 글자 옆에 「서든 09:58」 같은 글자 한 줄만 나오고, 미리 만들어 둔 서든데스 그림(게이지 · 핀 · 경고 띠 · 빨간 테두리)은 아직 어디에도 연결돼 있지 않아요.
이 작업은 그 그림들을 게임 화면에 붙여서, 경기 중에 「지금 누가 얼마나 점령했는지 · 몇 분 지났는지 · 서든데스가 곧 오는지 · 지금 서든데스인지」를 한눈에 보이게 하는 일이에요.
판정 규칙과 승패는 전혀 바꾸지 않아요. 판정 코드가 이미 내놓는 값을 읽어서 보여 주기만 해요.

## 1. 근거

- 사용자 요청 (2026-12-20): 「서든데스 에셋들 연결해보자」, 중간 멈춤 뒤 「2시10분에 이어서 진행해」.
- 확정 그림: `../11_26_ui-art-and-suddendeath-assets/Plan.md` 5절 — 게이지 틀 · 채움, 팀 색 머리 핀 2개, 경고 띠, 서든데스 아이콘, 테두리. 사용자 검토 결정: 핀 머리에 팀 색, 왼쪽 위 표시 대신 타이머, 테두리는 그라데이션 깜빡임.
- GDD 타임라인: 상단 HUD 점유율 게이지(파랑 대 빨강), 「서든데스 30초 전!」 경고, 서든데스 중 화면 테두리 빨간 펄스.
- 판정 규칙: `GameSystemRules_Network.md` 규칙 3 (main).

## 2. 판정 코드에서 읽을 값 (main `38095b96`)

| 값 | 어디서 | 비고 |
|---|---|---|
| 경과 시간 | `MatchClockState.ElapsedSec` | Host 가 재고 0.5초마다 Client 에 전파. Client 는 최대 1초 이어 붙임 |
| 멀티 경기 중인가 | `MatchClockState.IsRunning` | 싱글플레이에서는 false (시간 판정 미적용) |
| 서든데스인가 | `MatchClockState.IsSuddenDeath` | 진입 ClientRpc 로 양쪽에서 켜짐. 되돌리는 곳은 디스폰 시 `Clear()` 뿐 |
| 체크포인트 · 강제 판정 시각 | `MatchTimeJudgment.CheckpointSec` / `ForcedSec` | 기본 600 / 720초. 개발 빌드 단축값 포함 |
| 승리선 비율 | `MatchTimeJudgment.TileWinRatioNumerator / Denominator` | 7 / 10 |
| 팀 타일 수 · 전체 타일 수 | `GameServicesLocator.Current.GetGrid()` → `CountTilesOwnedBy(team)`, `Tiles.Count` | 판정 코드(`TryGetTileCounts`)와 같은 함수. Client 그리드는 `NetworkTileSync` 로 같은 소유 상태를 받음 |
| 경기 종료 | `GameEvents.OnGameEnd`, `NetworkLinkState.IsMatchResultDecided` | |

## 3. 화면 배치 현재 상태 (아트 브랜치 Game.unity)

- Canvas 기준 해상도 1080×1920, 가로 맞춤 → 1080 폭 기기에서 1단위 = 1픽셀.
- `[UI]/SafeAreaContainer/GameHUD`: SafeArea 위쪽에 붙고, AspectRatioFitter(가로 기준 7.11)로 높이 약 152. 자식은 왼쪽 `StatsPanel`(골드 · 인구 · 타일 수)과 오른쪽 `SettingsButton`.
- S22 캡처에서 잰 SafeArea 위 여백은 약 82픽셀(카메라 구멍 영역). 1차 목업의 게이지 위치(y 52)는 이 영역 안이라, 실제로는 HUD 안쪽으로 내려야 함.
- 현재 타이머: `GameHudUI.EnsureTimerText()` 가 런타임에 StatsPanel 아래 글자 한 줄을 만들어 「서든 m:ss」 를 씀.

## 4. 알아 둘 점

- `IsSuddenDeath` 는 재경기에서 다시 false 로 돌아가는 코드가 보이지 않음(디스폰 때만 `Clear`). 화면 쪽에서 「경과 시간이 체크포인트 근처 이상일 때만 서든데스로 보인다」로 막는다. 판정 쪽 수정은 이번 범위 밖(보고만).
- 싱글플레이(AI 대전)에는 지금 시간 판정이 없으므로 이 HUD 도 숨긴다. 적용 여부는 사용자 결정 대기.
- Unity 를 이 환경에서 실행할 수 없어 컴파일 · 화면 확인은 사용자 몫.
