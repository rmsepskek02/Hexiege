# Plan — Red 진영 편향 원인 진단 로그 (밸런싱 2단계)

## 이 문서는 무엇인가 (먼저 읽기)

[Research.md](Research.md) 에서 「건물을 지을 때 주변의 막힌 칸까지 자기 땅으로 세는데, 짝 없는 막힌 칸이 Red 쪽에만 있어서 Red 만 땅 1~2칸을 공짜로 얻는다」는 유력한 원인을 찾았다. 하지만 아직 **로그로 직접 본 것이 아니다.** 상위 Plan 은 「원인 확정 전에는 게임 동작 코드를 고치지 않는다」고 정했으므로, 이 문서는 **고치는 계획이 아니라 확인하는 계획**이다.

하는 일은 세 가지다.

1. **진단 로그를 넣는다.** 밸런싱 측정 도구(하네스)로 돌릴 때만 켜지고, 건물 때문에 막힌 칸이 누구 땅이 됐는지, 팀별 땅이 어디서 왔는지(건물·유닛 생산·유닛 점령), 경기 끝 격차 중 막힌 칸 몫이 얼마인지를 남긴다.
2. **확인용 스위치를 하나 둔다.** 측정 도구에서만 「건물 주변 막힌 칸은 점령하지 않기」를 켤 수 있게 한다. 이걸 켰을 때 Red 의 +2 가 사라지면 원인이 확정된다.
3. **정해진 순서로 돌려 본다.** 코드 변경 없이 한 번 → 로그 넣고 한 번 → 스위치 켜고 한 번. 원인이 확정되면 미러 경기를 크게 다시 잰다.

실제 게임 규칙을 바로잡는 수정(막힌 칸 점령 금지)은 **이번에 하지 않는다.** 원인이 확정되면 수정안을 사용자에게 따로 올려 결정받는다(9절).

> **2026-12-22 갱신 — 수정 승인됨.** 진단 뒤 사용자가 원인 C 를 확정하고 9절 ①안 수정을 승인해, 같은 Task 에서 진행한다(11절). 위 「이번에 하지 않는다」 문단과 2절 「하지 않는다」 첫 항목은 진단 단계의 기록으로 남긴다.

- **사용자 지시 원문(2026-12-22, 메인 세션 전달):** 「2단계 진단 로그 task 문서 작성하고 진행해」
- 상위 계획: [`_Tasks/2026-12-21/04_35_balancing-measurement-improvement/Plan.md`](../../2026-12-21/04_35_balancing-measurement-improvement/Plan.md) 3절(2-2 후보별 진단 로그 · 2-3 원인 확정 기준 · 2-4 수정 후 판정)
- 기준: 브랜치 `claude/balancing-measurement`, HEAD `4d2b9179`. **이 문서 작성 단계에서 코드·설정은 바꾸지 않았다.**

> **기존 로직 제거 — 없음.** 이번 변경은 진단 로그와 하네스 전용 확인 스위치 추가뿐이다. 스위치는 하네스 측정 중(`BalancingSideDiag.Enabled`)이 아니면 아무 일도 하지 않으므로 실제 게임 동작은 그대로다. 진단 코드는 임시이며 제거 시점은 8절.

---

## 0. 근거로 읽은 규칙

`GameSystemRules.md` 인덱스를 읽고 아래 원본을 확인했다.

| 문서 · 위치 | 이 Plan 에서 쓰는 곳 |
|---|---|
| `GameSystemRules/GameSystemRules_RandomMap.md` 「무작위 맵 생성 규칙」 5장 「런타임 동작」 `TileKind` 표(`Blocked` 점령 X) | 막힌 칸은 점령할 수 없다 → 현재 `ClaimAdjacentTiles` 가 규칙과 어긋난다는 판단 근거. 확인 스위치(4-4)가 흉내 내는 동작 |
| `GameSystemRules/GameSystemRules_RandomMap.md` 「무작위 맵 생성 규칙」 규칙 10(「완전 차단 지형」)과 짝 없는 6칸 서술 | 짝 없는 6칸이 항상 막힌 칸이라는 근거 |
| `GameSystemRules/GameSystemRules_Map.md` 「맵 공정성 검증 규칙」 규칙 1(정확한 180도 대칭) | 맵 자체가 아니라 「짝이 없는 칸이 한쪽에만 붙는 구조」가 진영 차이를 만든다는 판단의 공정성 기준 |
| `GameSystemRules/GameSystemRules_Network.md` 「네트워크 동작 규칙」 규칙 3(시간 판정 · 12분 강제 판정 타일 → 성 HP → 골드 → 킬) | 타일 1~2칸이 대칭 경기의 승부를 바꾸는 경로(Research 2-3), 5절 확인 실행의 `-balancingForcedSec` |
| `GameSystemRules/GameSystemRules_Network.md` 「🔴 최상위 원칙」(Host/Client 역할 독립) | 9절 후속 수정안 검토 기준 — 이번 진단에는 해당 없음(하네스는 싱글 경로) |
| `LogRules.md` §1.2(존속) · §1.4(형식) · §1.5(이벤트 키) · §1.10(파일 기록) · §1.14 금지 8·10 | 4절 로그 형식, 8절 제거 시점 |
| `WORKFLOW.md` [4] 「테스트 항목 진단 로그 규칙」 | 7절 대응표 |

---

## 1. 결정 기록

| 항목 | 내용 | 상태 |
|---|---|---|
| D-10 진단 로그 존속(상위 Plan 10-2) | **하네스 측정 때만 켜짐 · 존속 `임시`** | 상위 Plan 의 추천안대로 진행. 메인 세션이 사용자에게 알리며, 이의가 있으면 바꾼다 — **사용자 명시 승인 아님** |
| 로그 형식 | `GameLog.Dev` + `[RB-DIAG]` 태그 + `Event=` 필드. **`LogEvent` enum 은 추가하지 않는다** | 근거: `LogRules.md` §1.5 「적용 범위 — `운영` 로그만 키를 받는다. `개발`·`임시`는 전송 대상이 아니므로 불필요」. 임시 로그라 enum 을 늘리면 제거 때 enum 정리가 따라붙는다 |
| 확인 스위치 `-balancingDiagSkipNonCapturableClaim` | 하네스가 켜졌을 때만 동작. 상위 Plan 2-3 「원인 확정 기준」(그 처리만 바꾼 진단 전용 토글로 격차가 줄거나 뒤집히는지)을 확인하려고 포함 | 실제 게임 동작 불변 |
| 실제 수정 | **이번 범위 밖** — 원인 확정 후 사용자 승인 대상(9절) | — |

---

## 2. 범위

**한다**
- 4절의 진단 로그 3종과 원천별 카운터
- 하네스 전용 확인 스위치(4-4)
- 5절 확인 실행과 결과 보고

**하지 않는다**
- `ClaimAdjacentTiles` 의 실제 동작 수정(9절 ①·②) — 원인 확정 후 사용자 결정
- 상위 Plan 2-2 의 03_34 후보 1~6 진단 로그 — Research 3절 근거로 이번 증상(유닛 0 · 골드 같음 · t10 +2)을 설명하지 못해 보류. rb1 에서 `ResidualDelta≠0` 경기가 나오면 그 경기에 한해 다시 검토
- 70% 판정 분모 문제(9절 ③) — 규칙 해석 확인만 제안
- 하네스 기존 출력(csv 열 · jsonl 키)의 변경

---

## 3. 예상 변경 파일 (game-programmer)

| 파일 | 변경 |
|---|---|
| 새 `Assets/_Project/Scripts/Application/Services/BalancingSideDiag.cs` (+ `.meta`) | 진단 상태 보관용 정적 클래스. `Enabled` · `SkipNonCapturableClaim` · 팀별 정수 카운터 · `Begin(bool enabled)`(카운터 초기화) |
| `Assets/_Project/Scripts/Application/UseCases/BuildingPlacementUseCase.cs` | `ClaimAdjacentTiles`(208-220)에 Build/NonCap 카운터, `BuildClaimNonCapturable` 로그, 스위치 분기 |
| `Assets/_Project/Scripts/Application/UseCases/UnitSpawnUseCase.cs` | 116 · 279 의 스폰 점령에 Spawn 카운터 |
| `Assets/_Project/Scripts/Application/Services/TileOwnershipService.cs` | 203 점령 성공에 Capture 카운터, 이전 소유가 상대면 상대 Lost 증가 |
| `Assets/_Project/Scripts/Bootstrap/GameBootstrapper.Map.cs` | `LoadMap` 에서 `BalancingSideDiag.Begin(BalancingMatchOverride.Enabled)` 주입 |
| `Assets/_Project/Tests/Editor/BalancingHarness.cs` | `TileSourceAt` · `MatchSideSummary` 출력, 스위치 인자 읽기. **기존 jsonl 키 불변** |

- `BalancingSideDiag` 를 Application 에 두는 이유: Application 은 Bootstrap(`BalancingMatchOverride`)을 참조할 수 없다(CLAUDE.md 아키텍처 방향 Domain → Application → … → Bootstrap). 그래서 켜는 값은 Bootstrap 이 위에서 주입한다.
- 카운터는 정수 증가만 한다 — 게임 상태를 읽기만 하고 바꾸지 않는다(스위치 분기 제외).

---

## 4. 진단 로그 설계 (rb1)

### 4-1. 공통

- 호출: `GameLog.Dev.Info("Balancing", <클래스>, "[RB-DIAG] …", data)`, `key=value`(§1.4), 이벤트 구분은 `Event=` 필드(1절 근거).
- 모든 줄에 `Rev=rb1`(WORKFLOW [4] 회차 구분 · 버전 키).
- 켜는 조건: `BalancingSideDiag.Enabled`(= 하네스 측정 중). **일반 플레이에서는 기록하지 않는다.** 매 프레임 로그 없음(§1.14 금지 8).
- 존속: `임시`(1절 D-10).
- 로그 파일: 에디터 `RuntimeLog.txt` 사본 `Assets/_Project/Docs/_Logs/_editor/<날짜>/RuntimeLog.txt`(`FileSink.cs:63`, `:136-140` — game-programmer 보고). 확인은 `[RB-DIAG]` 로 grep.

### 4-2. 이벤트

| Event= | 남기는 때 | 필드 | 판별에 쓰는 법 |
|---|---|---|---|
| `BuildClaimNonCapturable` | `ClaimAdjacentTiles` 가 `!AcceptsCapture` 칸을 점령할 때만 | `T=` `Team=` `Building=` `At=col,row` `NonCapAt=c,r\|c,r` `NonCapCount=` `ClaimedTotal=` | 원인 C 를 직접 확인. **Blue 0건이면 비대칭 확정** |
| `TileSourceAt` | 하네스 t=10 · 20 · 60 · 경기 끝, 팀별 1줄(경기당 8줄) | `T=` `Team=` `Tiles=` `BuildClaim=` `BuildClaimNonCap=` `SpawnClaim=` `CaptureClaim=` `LostToEnemy=` `FirstBuildT=` `FirstSpawnT=` `FirstCaptureT=` | 땅의 원천별 분해. 대칭 경기에서 `TilesRed−TilesBlue == NonCapRed−NonCapBlue` 면 확정. 첫 건설·스폰·점령 시각으로 「개시 순서」 후보도 함께 확인 |
| `MatchSideSummary` | 경기 끝 1줄 | `Seed=` `Scenario=` `EndReason=` `Winner=` `TileDelta=` `NonCapDelta=` `ResidualDelta=` | `ResidualDelta≠0` 경기만 다른 원인을 조사 |

### 4-3. 카운터 위치

| 카운터 | 위치 |
|---|---|
| BuildClaim · BuildClaimNonCap | `BuildingPlacementUseCase.ClaimAdjacentTiles` |
| SpawnClaim | `UnitSpawnUseCase.cs` 116 · 279 |
| CaptureClaim · 상대 LostToEnemy | `TileOwnershipService.cs` 203(이전 소유가 상대 팀이면 상대 Lost++) |

### 4-4. 확인 스위치

- 인자 `-balancingDiagSkipNonCapturableClaim` → `BalancingSideDiag.SkipNonCapturableClaim`.
- `Enabled` 일 때만, `ClaimAdjacentTiles` 가 `!AcceptsCapture` 칸을 건너뛴다(규칙 표의 「Blocked 점령 X」 흉내).
- 하네스 밖에서는 `Enabled=false` 라 분기에 들어가지 않는다 → 실제 싱글·멀티 동작 불변.
- 예상: t10 / t20 의 +2 소멸, 대칭 ForcedTiles 경기가 Draw 로 바뀜.

---

## 5. 확인 실행 순서

### 5-1. 공통 인자

- `-balancingSampleSec` 양수 아무 값(`BalancingHarnessStats.cs:88-90`; 누락 시각은 `BalancingHarness.cs:810-815` 의 while 로 보충), `-balancingForcedSec 60`(`:422`, `:867-871`), `-balancingSpec "Blue,Red,seed,b,r;…"`(`:431`, `:444-465`). 행 번호는 game-programmer 보고.
- 경기 7개:
  - 격차가 있던 경기: `Human,Human,1004,0,0` / `Spirit,Spirit,1003,3,3` / `Transcendence,Transcendence,1006,2,2` / `Human,Human,5002,2,2`
  - 대조군: `Spirit,Spirit,1005,1,1` / `Human,Human,5003,3,3` / `Transcendence,Transcendence,5000,0,0`
- 8배속은 다시 돌리면 결과가 달라질 수 있으므로(상위 Plan 1-5) **집계가 아니라 경기별 로그로 판정**한다.
- 실행은 Unity 프로젝트 사본에서 한다. 사본은 HEAD 와 동작이 같다(차이는 SkillDefinition 주석 · TimeManager 재직렬화 · 플러그인 meta 뿐 — game-programmer 보고). rb1 전에 3절 변경 파일 6개 + meta 를 사본에 복사한다.

### 5-2. 순서

| 순서 | 실행 | 코드 | 볼 것 |
|---|---|---|---|
| 1 | **rb0** `-balancingOut rb0-probe` | 변경 없음 | +2 가 생기는 1초와 그 순간의 골드 감소(= 건물 배치)가 겹치는가 |
| 2 | **rb1** `-balancingOut rb1-probe` | 3절 반영 | `RuntimeLog.txt` 의 `[RB-DIAG]` — 4-2 판별 |
| 3 | **rb1-skip** `-balancingOut rb1-skip` + `-balancingDiagSkipNonCapturableClaim` | 3절 반영 | +2 소멸 여부 |
| 4 | 확정 시 **미러 36경기 × 2(시드 1000 · 5000) 재측정** | 스위치 켬 | 상위 Plan 2-4 판정 후보 지표로 「원인 제거 시」 진영 격차를 미리 본다. 정식 판정(D-8)은 실제 수정 후 |

rb0 명령(약 1.5분, 결과 `<사본>/Logs/rb0-probe.*`, `-quit` 없음):

```
xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath <사본> -buildTarget Android -logFile … -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut rb0-probe -balancingTimeScale 8 -balancingSampleSec 1 -balancingForcedSec 60 -balancingSideGapTimes 5,10,15,20,30,60 -balancingWatchdogSec 3600 -balancingSpec "<7경기>"
```

rb1 · rb1-skip 은 `-balancingOut` 만 바꾸고, rb1-skip 에 스위치 인자를 더한다.

---

## 6. 판정 기준

**원인 C 확정** — 아래가 **모두** 성립할 때(상위 Plan 2-3 「팀별 차이가 격차 방향과 일치」 + 「진단 전용 토글로 격차가 줄거나 뒤집힘」):

1. rb1 에서 `BuildClaimNonCapturable` 이 Red 에만 나오고 Blue 0건.
2. rb1 의 대칭 경기에서 `TileDelta == NonCapDelta`(= `ResidualDelta` 0).
3. rb1-skip 에서 t10 / t20 의 +2 가 사라진다.

- 1·2 만 성립하고 3 이 안 되면, 또는 3 만 성립하면 → 「후보 유지」로 보고(상위 Plan 2-3).
- `ResidualDelta≠0` 경기가 있으면 그 경기는 다른 원인이 섞인 것으로 보고 따로 조사 대상으로 올린다.

---

## 7. 테스트 항목 ↔ 진단 로그

| 테스트 항목 | 로그 이름 · 위치 | 남기는 시점 | 정상 판정 값 |
|---|---|---|---|
| RB-1 컴파일 · 완주 | Unity 배치 로그 `[Balancing] Finished exitCode=` · summary `Matches completed` | 실행 종료 | `exitCode=0`, `completed 7/7`, `error CS` 0건 |
| RB-2 막힌 칸 건설 점령 | `[RB-DIAG] Event=BuildClaimNonCapturable` | 해당 점령 발생 시 | Red ≥1건(격차 경기), **Blue 0건** |
| RB-3 원천별 분해 | `[RB-DIAG] Event=TileSourceAt` | t=10 · 20 · 60 · 경기 끝 | 경기당 8줄, 팀별 `Tiles=` 가 하네스 jsonl 샘플과 일치 |
| RB-4 잔여 격차 | `[RB-DIAG] Event=MatchSideSummary` | 경기 끝 | 대칭 경기 `ResidualDelta=0` |
| RB-5 스위치 효과 | rb1-skip 의 jsonl `samples[]`(t10 · t20) · `MatchSideSummary` | 샘플 · 경기 끝 | t10 / t20 Red−Blue 0, `NonCapDelta=0` |
| RB-6 일반 플레이 무영향 | 하네스 없이 실행한 `RuntimeLog.txt` 에서 `[RB-DIAG]` grep | 플레이 중 | 0건. **이번 확인 실행에는 포함하지 않았다** — 코드 경로(`Enabled` 조건)로만 보장되며, 필요하면 QA 정적 확인으로 대신한다 |
| RB-7 기존 출력 호환 | csv 헤더 · jsonl 키 | 실행 시작 · 경기 끝 | 기존 열 · 키 변화 없음 |

---

## 8. 진단 로그 제거 시점 (임시)

- 존속 `임시` 이므로 **조사가 끝나면 진단 코드(`BalancingSideDiag.cs` 와 3절의 카운터 · 로그 · 스위치)를 제거한다**(`LogRules.md` §1.14 금지 10).
- 시점: 원인 확정(또는 「후보 유지」 결론) 보고 뒤, 9절 실제 수정 착수 전 또는 그 수정과 같은 작업에서. 정확한 시점은 실제 수정 Plan 에서 사용자가 정한다.
- 원시 로그(`RuntimeLog.txt`, 하네스 출력)는 §1.10 계약대로 보존한다.

---

## 9. 후속 결정 (이번 범위 밖 — 원인 확정 후 사용자 승인 대상)

| 안 | 내용 | 장점 | 단점 · 영향 |
|---|---|---|---|
| ① `ClaimAdjacentTiles` 에 `AcceptsCapture` 확인 추가 | 건물 주변 점령도 유닛 점령처럼 막힌 칸을 건너뜀 | 규칙(RandomMap 5장 표)과 일치 | **실제 싱글 · 멀티 동작 변경.** 짝 있는 막힌 칸 점령도 사라져 양 팀 땅이 대칭으로 조금 줄어든다. Host/Client 는 같은 UseCase 라 역할별 차이는 없을 것 **[추정]** — 수정 Plan 에서 최상위 원칙 확인 |
| ② 짝 없는 칸만 제외 | 짝 없는 6칸만 건너뜀 | 진영 차이만 제거, 기존 영토량 유지 | 「막힌 칸 점령 불가」 규칙과의 불일치가 남는다 |
| ③ (관찰) 70% 판정 분모 | 하네스 분모 `grid.Tiles.Count`(231)에 막힌 칸 포함 | — | 규칙 「중립 포함 전체 타일」에 막힌 칸이 드는지 해석 확인 필요(Research 5절). 제안만 |

- 수정 뒤 판정은 상위 Plan 2-4(D-8 미결)를 따른다.

---

## 10. 위험 · 한계

| 위험 | 대응 |
|---|---|
| 8배속 비결정성으로 rb0 · rb1 · rb1-skip 의 같은 경기가 다른 전개를 보일 수 있음 | 실행 간 비교가 아니라 각 실행 안의 경기별 로그(`TileDelta` vs `NonCapDelta`)로 판정 |
| 7경기는 표본이 작다 | 이번 목적은 원인 확인이고 크기 판정이 아니다. 크기는 5-2 순서 4의 36×2 로 본다 |
| 진단 코드가 남아 실제 빌드에 섞일 위험 | `Enabled` 조건 + 8절 제거 시점 |
| 일반 플레이 무영향(RB-6)을 실행으로 확인하지 않음 | 7절에 명시, 필요 시 정적 확인 |

---

## 11. 수정 (사용자 승인 2026-12-22, 9절 ①안)

### 쉽게 말하면

진단으로 원인이 확정됐다(Research 7절). 건물을 지으면 주변 6칸이 자기 땅이 되는데, 지금은 원래 아무도 가질 수 없는 「막힌 칸」까지 자기 땅으로 센다. 짝 없는 막힌 칸은 Red 성 쪽에만 있어서 **Red 만 땅을 1~2칸 더 얻는 버그**가 생겼다. 이번 수정은 **건물도 유닛처럼 막힌 칸은 점령하지 않게** 해서 이 버그를 없앤다. 함께, 원인을 찾으려고 임시로 넣었던 진단 코드를 모두 걷어낸다. 고친 뒤 크게 다시 재는 일은 뮤즈가 맡는다.

- **사용자 결정 원문(2026-12-22, 메인 세션 전달):** 「추천대로 원인 확정하고 수정 진행해 테스트는 뮤즈에게 맡길거야」 → 「task 문서 작성하고 진행해」
- 근거 규칙: `GameSystemRules/GameSystemRules_RandomMap.md` 「무작위 맵 생성 규칙」 5장 「런타임 동작」 `TileKind` 표 — `Blocked` 점령 X(0절 첫 행). 수정 후 건물 경로가 유닛 점령 경로(`TileOwnershipService.cs:199`)와 같은 규칙을 따른다.
- 기준: 브랜치 `claude/balancing-measurement`, HEAD `4d2b9179`. 진단 코드(3절)는 **커밋된 적 없이 작업 트리에만 있다** — 이 문서 작성 시 `git status` 로 확인(수정 5개 파일 + 새 `BalancingSideDiag.cs`·`.meta`).

> ⚠️ **기존 로직 제거 — 있음**
>
> | 제거하는 동작 | 근거 | 영향 |
> |---|---|---|
> | 건물 배치 시 인접 칸 점령(`ClaimAdjacentTiles`)이 **막힌 칸(`TileKind.Blocked`)까지 점령하던 동작** | 규칙 RandomMap 5장 `TileKind` 표 「Blocked 점령 X」와 어긋남. 짝 없는 막힌 6칸이 Red 쪽에만 있어 진영 편향의 원인으로 확정(Research 7절) | **실제 싱글 · 멀티 동작 변경.** 짝 없는 칸(Red 전용 +1~2) 점령이 사라지고, **짝 있는 막힌 칸 점령도 사라져 양 팀 타일이 대칭으로 소폭 줄어든다** → 인구 상한(= 보유 타일 수, `HexGrid.cs:236-244`)도 같은 만큼 줄 수 있다. Host/Client 는 같은 UseCase 를 쓰므로 역할별 차이는 없다 **[추정 — 구현 시 호출 경로 확인]** |
>
> 비활성화 우선 원칙과의 관계: 사용자가 승인한 9절 ①안은 「`AcceptsCapture` 확인 추가」 자체이고, 되살리는 스위치는 안에 없다. 제거되는 동작은 규칙 표와 어긋난 동작이므로 스위치를 두지 않고, 되돌림이 필요하면 git 이력(HEAD `4d2b9179`)을 본다. 스위치가 필요하다고 보면 구현 전에 사용자에게 확인한다.

### 11-1. 변경 (game-programmer)

| 파일 | 변경 |
|---|---|
| `Assets/_Project/Scripts/Application/UseCases/BuildingPlacementUseCase.cs` | `ClaimAdjacentTiles` 의 이웃 순회에서 `!neighbor.AcceptsCapture` 칸을 건너뛴다(**이번 수정의 유일한 동작 변경**). 진단용으로 늘린 `BuildingType type` 인자 · 카운터 · 로그 · 스위치 분기는 제거하고 HEAD 시그니처 `ClaimAdjacentTiles(HexCoord position, TeamId team)` 로 되돌린다. 주석은 CLAUDE.md 규칙 8 수준으로 「왜 막힌 칸을 건너뛰는가」(규칙 표 · Red 편향 이력 · 이 Task 경로)를 적는다 |
| `Assets/_Project/Scripts/Application/Services/BalancingSideDiag.cs` (+ `.meta`) | **삭제** |
| `Assets/_Project/Scripts/Application/UseCases/UnitSpawnUseCase.cs` | rb1 진단 카운터 호출 제거 |
| `Assets/_Project/Scripts/Application/Services/TileOwnershipService.cs` | rb1 진단 카운터 호출 제거 |
| `Assets/_Project/Scripts/Bootstrap/GameBootstrapper.Map.cs` | `BalancingSideDiag.Begin(...)` 주입 제거 |
| `Assets/_Project/Tests/Editor/BalancingHarness.cs` | `TileSourceAt` · `MatchSideSummary` 출력과 `-balancingDiagSkipNonCapturableClaim` 인자 읽기 제거. **기존 jsonl 키 · csv 열 불변** |

- 8절 제거 시점을 「이 수정과 같은 작업」으로 정한다(사용자 승인 범위).
- **완료 조건(diff):** 최종 `git diff HEAD` 는 `BuildingPlacementUseCase.cs` 의 `ClaimAdjacentTiles` 수정(막힌 칸 건너뛰기 + 주석)만 남아야 한다. 나머지 4개 파일은 HEAD 와 같아지고, `BalancingSideDiag.cs`·`.meta` 는 미추적 목록에서 사라진다. `[RB-DIAG]` · `BalancingSideDiag` grep 0건.
- git 변경(restore · checkout 등)은 쓰지 않는다(CLAUDE.md 규칙 5) — 진단 코드 제거는 편집으로 한다.

### 11-2. 영향 확인 (구현자가 grep 으로 확인해 보고)

| 확인 대상 | 볼 것 |
|---|---|
| `ClaimAdjacentTiles` 결과(건물 주변 점령 수)에 의존하는 코드 · 테스트 | 회귀 스위트 · 자가검증의 **타일 수 기대값**, 인구 상한 관련 기대값이 막힌 칸 점령을 전제로 하는지 |
| 같은 「건물 주변 점령」을 하는 다른 경로 | 성 배치 인접 점령(`GameBootstrapper.Map.cs:654-661`) · 시작 채굴소(`:753-763`) 등이 `ClaimAdjacentTiles` 를 거치는지, 거치지 않으면 막힌 칸 처리가 어떤지 — **보고만** 하고 범위 밖 수정은 하지 않는다(CLAUDE.md 규칙 6) |
| 규칙 · 기획 문서의 「건물 주변 6칸 점령」 서술 | 막힌 칸 예외를 명시해야 하는 곳의 목록 — **문서 반영은 후속 문서 갱신 때** 한다(이번 범위 아님) |

### 11-3. 검증 (구현 직후, game-programmer)

| 항목 | 방법 | 통과 기준 |
|---|---|---|
| FIX-1 컴파일 | Unity 배치 로그 | `error CS` **0건** |
| FIX-2 회귀 스위트 | 회귀 스위트 실행 | self-validation **PASS 24줄** |
| FIX-3 확인 실행 **rb2** | 컨테이너 사본, 5-2 순서 1의 명령에서 `-balancingOut rb2-probe` 만 변경(스위치 인자 없음), 미러 7경기 | 완주 7/7 · `exitCode=0` |
| FIX-4 진영 격차 소멸 | rb2 jsonl `samples[]` 의 t10 / t20 Red−Blue | **7경기 모두 0** |
| FIX-5 막힌 칸 건설 점령 0 | 진단 로그는 제거됐으므로 jsonl 샘플로 확인 — t10 / t20 에 +2 가 없는 것으로 대신 확인 | +2 없음. 짝 없는 칸 소유 여부를 직접 보는 수단은 없다(한계로 보고) |
| FIX-6 기존 출력 호환 | csv 헤더 · jsonl 키 | 기존과 동일 |

- 8배속 비결정성(10절)으로 t20 이후 ±1 은 생길 수 있다 — Research 7-5 의 잡음 범위로 보고, 방향이 Red 로 고정되는지만 본다.

### 11-4. 재측정 (뮤즈에게 위임 — 사용자 지시)

- 사용자 지시: 「테스트는 뮤즈에게 맡길거야」. 미러 **36경기 × 2시드(1000 · 5000)** 재측정(상위 Plan 2-4, 5-2 순서 4를 실제 수정 코드로 실행 — 스위치 없음).
- 뮤즈용 지시문은 **별도로 작성**한다(메인 세션). 담을 것: 기준 커밋 · 실행 명령 · 결과 파일 위치 · 보고 형식(상위 Plan 7절 T14 대응). 예상 소요 **1시간 15분 ~ 2시간**.
- 판정 기준 **D-8(상위 Plan 10-2)은 아직 미결**이다(필요 시점 「2단계 수정 전」). 재측정 결과를 판정하기 전에 사용자 결정이 필요하다. *(2026-12-22 갱신 — 사용자 명시 확정 없이 추천안을 적용해 판정함, 11-7)*

### 11-5. 후속 결정 (유지)

- 9절 ③ **70% 판정 분모**(막힌 칸 6개 포함 여부, Research 5절) — 이번 수정과 별개로 사용자 확인 대상으로 남긴다. 막힌 칸이 점령 불가로 확정된 만큼 분모에서 빼야 하는지 판단이 필요하다.

### 11-6. 구현 · 검증 결과 (2026-12-22, game-programmer 보고)

**쉽게 말하면:** 건물이 막힌 칸을 점령하지 않도록 한 줄을 넣었고, 임시 진단 코드는 모두 걷어냈다. 같은 7경기를 다시 돌려 보니 Red 가 초반에 땅 2칸을 공짜로 얻던 현상이 7경기 모두에서 사라졌다. 크게 다시 재는 일(36경기 × 2)은 뮤즈에게 넘긴다.

**변경 (11-1 완료 조건 충족)**

- `Assets/_Project/Scripts/Application/UseCases/BuildingPlacementUseCase.cs` `ClaimAdjacentTiles` — 이웃 순회 맨 앞에 `if (!neighbor.AcceptsCapture) continue;` 와 「왜 막힌 칸을 건너뛰는가」 주석(규칙 근거 · Red 편향 경위 · 영향 · 이 Task 경로). `git diff HEAD --stat` **1파일 +29 / −0**, 시그니처는 HEAD 의 `ClaimAdjacentTiles(HexCoord position, TeamId team)` 그대로.
- 진단 코드 전부 제거 — `BalancingSideDiag.cs` · `.meta` 삭제, 나머지 4개 파일은 HEAD 와 같아짐. 코드 grep(`BalancingSideDiag` · `[RB-DIAG]`) **0건**.
- 문서 담당 재확인(읽기 전용, 이 절 작성 시): `git diff --stat HEAD` 1파일 +29, 위 grep 0건, `Application/Services/` 에 `BalancingSideDiag` 없음을 직접 확인했다.

**영향 (11-2 확인 결과)**

| 대상 | 결과 |
|---|---|
| 자가검증 · 회귀 스위트 | 건물 주변 타일 수 · 인구 기대값을 검사하는 항목 없음 |
| 인구 | 인구 상한 = 보유 타일 수라, 막힌 칸 옆에 지은 건물만큼 인구가 줄어든다 — **의도된 변화** |
| `HasAdjacentTeamTile`(건설 가능 판정) | 「점령된 막힌 칸만 이웃인 자리」에 건설하던 경로가 사라진다 — **보고만**(범위 밖, 규칙 6) |
| 성 · 시작 채굴소 | 같은 `ClaimAdjacentTiles` 경로를 거치지만 경기 시작 타일 수 **팀당 12/12 불변** — RandomMap 규칙 2(즉시 건설 10타일 보호)로 그 주변에 막힌 칸이 올 수 없다 |
| 네트워크 | 서버 `PlaceBuilding`(`NetworkBuildingController.cs:246`) · 클라이언트 `PlaceBuildingWithId`(`:328`) 모두 같은 UseCase 경로 → Host/Client 차이 없음(11절 상단 표의 **[추정]** 은 호출 경로 확인으로 해소). 행 번호는 문서 담당이 직접 확인 |

**문서 반영 필요** — 위 두 문서는 2026-12-22 반영 완료, (선택) 항목은 미반영 *(종전 「후속 문서 갱신 때(이번에는 하지 않음)」)*

| 문서 | 위치 | 고칠 것 |
|---|---|---|
| `TechnicalDesignDocument.md` | 899–910행 「영토 확장(건물 건설 시)」 코드 예시 | 막힌 칸 건너뛰기 줄이 빠져 있음 |
| `GameSystemRules/GameSystemRules_RandomMap.md` | 381행 「인접 6타일 전부를 자기 팀 소유로 만든다」 | 막힌 칸 예외 명시 |
| (선택) `GameDesignDocument.md` | 283행 「건물 주변 확장으로 영토를 넓히고」 | 필요 시 막힌 칸 예외 한 구절 |

**검증 (11-3)**

| 항목 | 결과 |
|---|---|
| FIX-1 컴파일 | `error CS` **0건** — PASS |
| FIX-2 회귀 스위트 | self-validation **PASS 24 · FAIL 0** — PASS |
| FIX-3 rb2 | 미러 7경기 **7/7 완주**, 약 89초 — PASS |
| FIX-4 진영 격차 | t10 · t20 Red−Blue **7경기 모두 0** — PASS (비교: rb1 은 t20 +2 가 4경기, t10 +2 가 2경기) |
| FIX-5 막힌 칸 건설 점령 0 | t10 · t20 에 +2 없음 — 통과 기준 충족. 짝 없는 칸 소유를 직접 보는 수단은 진단 제거로 없다(한계) |
| FIX-6 기존 출력 호환 | csv 헤더 md5 · jsonl 키가 rb0 과 동일 — PASS |

- rb2 결과: **Draw 4 · Red 2 · Blue 1.** Red 2경기는 모두 전투가 비대칭(사망 수가 다름)이었던 경기, Blue 1경기는 대칭 경기에서 −1.
- 대칭 경기의 ±1 이 이번에는 Blue 쪽으로 나왔다 → Research 7-5 의 「방향이 고정되지 않는 잡음」 해석과 맞는다 **[추정]**.
- 8배속 비결정성 사례: rb2 #1(1003)은 rb1-skip 에서 Draw 였으나 이번에는 비대칭 경기가 되어 Red 승.

**남은 것**

- 뮤즈 재측정(11-4) — 완료, 결과와 판정은 11-7. 지시문: [`_Tasks/2026-12-22/11_36_muse-balancing-remeasure-redfix/Instructions.md`](../11_36_muse-balancing-remeasure-redfix/Instructions.md). *(2026-12-22 갱신 — 종전 「지시문 작성됨 · D-8 은 여전히 미결」)*
- 실기(사람 플레이) 미확인.
- 70% 판정 분모(11-5) 미결.

### 11-7. 재측정 결과와 판정 (2026-12-22, 뮤즈 측정 · 메인 세션 판정)

**쉽게 말하면:** 고친 게임으로 같은 종족끼리 72경기를 다시 붙여 봤다. 시작 20초까지 Red 만 땅을 앞서던 현상이 한 경기도 나오지 않았고, 이긴 횟수도 Red 25 · Blue 28 로 비슷해졌다. **Red 쪽으로 기울던 문제는 해소된 것으로 판정한다.** 대신 초월 종족이 강한 것과 경기 길이가 목표와 다른 것은 그대로 남아 있어 다음 단계에서 다룬다.

- 보고: [뮤즈 재측정 보고](../15_40_muse-balancing-remeasure-report/Testcase.md)(커밋 `f23f1708`, 기준 커밋 `0014085f`, 8배속). 비교 대상은 [수정 전 측정](../05_10_muse-balancing-report/Testcase.md). 아래 수치는 두 폴더의 원시 jsonl 로 재계산했다.

**미러 72경기(시드 1000 · 5000, 각 36경기)**

| 항목 | 수정 전 | 수정 후 |
|---|---|---|
| 타일이 앞선 경기 Red : Blue — 10초 | 27 : 0 | 0 : 0 |
| 〃 20초 | 40 : 0 | 0 : 0 |
| 〃 30초 | 55 : 5 | 3 : 4 |
| 〃 60초 | 57 : 8 | 7 : 8 |
| 〃 120초 | 62 : 10 | 12 : 12 |
| 60초 격차 평균(Red−Blue), 95% 구간 | +1.64 (+1.00 ~ +2.28) | +0.04 (−0.87 ~ +0.95) |
| 강제 판정 타일 승 Red : Blue | 26 : 8 | 7 : 7 |
| 승패 | Red 39 · Blue 33 · 무승부 0 | Red 25 · Blue 28 · 무승부 19 |
| Red 승률(무승부 제외), 95% 구간 | 39/72 = 54.2% | 25/53 = 47.2% (34.4 ~ 60.3%) |

- 시드별 60초 격차 평균(수정 후): 1000 은 +0.806(−0.752 ~ +2.363), 5000 은 −0.722(−1.608 ~ +0.163).
- 무승부 19건은 모두 양 팀의 생산 · 사망 · 최종 타일 수가 같은 대칭 경기다.

**판정 — Red 편향 해소**

| 기준(상위 Plan 10-2 D-8 의 추천안) | 결과 |
|---|---|
| 미러 진영 승률의 95% 구간이 50% 를 포함 | 충족(34.4 ~ 60.3%) |
| 60초 격차 평균의 95% 구간이 0 을 포함 | 충족(−0.87 ~ +0.95) |

- 보조 근거: 10초 · 20초에 앞선 경기가 양쪽 모두 0건.
- **D-8 기준은 사용자가 명시적으로 확정한 것이 아니다.** 메인 세션이 추천안을 적용해 판정했고, 사용자는 이 판정을 문서에 반영하는 것을 승인했다(「응 문서 업데이트하고 메인에 병합해」). 기준을 바꾸면 위 수치로 다시 판정한다.
- 구간이 넓다(승률 약 ±13%p). 「치우침이 보이지 않는다」는 뜻이며 정확히 50:50 이라는 증명은 아니다.

**교차 96경기(시드 2000) — 참고**

| 항목 | 수정 전 | 수정 후 |
|---|---|---|
| 초월 승률 | 46/64 = 71.9% | 45/64 = 70.3% (95% 구간 58.2 ~ 80.1%) |
| 인간 승률 | 25/64 = 39.1% | 28/64 = 43.8% |
| 정령 승률 | 25/64 = 39.1% | 23/64 = 35.9% |
| 420~540초에 끝난 경기 | 9 | 3 |
| 600초 이상 경기 | 35 | 38 |

- 컨셉별(16경기씩) 양 끝: Trans-MobilityAssassin 15승, Human-RangedFire 2승, Spirit-AreaAttrition 4승.

**남은 것**

- 초월 강세 · 경기 길이 → 상위 Plan 3단계 목표 결정(D-2 · D-9)이 다음 작업이다.
- 70% 판정 분모(11-5 — 231칸에 막힌 칸 포함)의 규칙 확인은 미결.
- 사람 플레이 · 실기기 · 멀티플레이 미확인.

## 변경 이력

| 날짜 | 내용 |
|---|---|
| 2026-12-22 | 최초 작성(document-manager). 코드·설정 변경 없음. D-10 은 추천안(하네스 전용 · 임시)대로 진행하며 사용자 이의 시 변경. |
| 2026-12-22 | 11절 추가(document-manager) — 사용자 승인 9절 ①안 수정 계획(막힌 칸 점령 제거 · 기존 로직 제거 표 · rb1 진단 코드 전부 제거 · 검증 rb2 · 뮤즈 재측정 위임 · D-8 미결 · ③ 유지). 서두에 수정 승인 갱신 한 줄. 코드 변경은 아직 없음. |
| 2026-12-22 | 11-6 추가(document-manager) — 구현 · 검증 결과(1파일 +29/−0, 진단 코드 제거, 영향 확인, FIX-1~6, rb2 결과), 후속 문서 반영 대상 3곳(이번엔 미반영), 뮤즈 재측정 지시문 링크. |
| 2026-12-22 | 11-7 추가(document-manager) — 뮤즈 재측정 결과(`f23f1708`)와 판정(Red 편향 해소, D-8 추천 기준 적용 · 사용자 명시 확정 아님). 11-6 의 「남은 것」 · 「문서 반영 필요」 상태 갱신(RandomMap 규칙 · TechnicalDesignDocument 반영). |
