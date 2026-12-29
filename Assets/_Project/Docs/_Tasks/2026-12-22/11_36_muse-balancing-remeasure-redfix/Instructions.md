# 뮤즈용 지시문 — Red 편향 수정 후 밸런싱 재측정

## 이 문서는 무엇인가 (먼저 읽어 주세요)

지난번 뮤즈가 잰 측정([지난 보고](../05_10_muse-balancing-report/Testcase.md))에서, 같은 종족끼리 붙인 「미러 경기」인데도 **Red 쪽이 경기 초반부터 땅을 조금 더 갖고 시작하는** 현상이 두 시드 모두에서 나왔습니다(10초 시점부터 Red 우세만 있고 Blue 우세는 0).

원인을 찾아 보니 게임 버그였습니다. **건물을 지으면 주변 6칸이 자기 땅이 되는데, 원래 아무도 가질 수 없는 「막힌 칸」까지 자기 땅으로 세고 있었습니다.** 그런데 짝이 없는 막힌 칸은 맵 구조상 Red 성 쪽 가장자리에만 있어서, 그 근처에 건물을 지은 **Red 만 땅을 1~2칸 공짜로** 얻었습니다. 땅 수는 인구 상한과 12분 강제 판정의 기준이라 승부에도 영향을 줍니다. 이 버그는 고쳤습니다(건물도 막힌 칸은 점령하지 않음). 경위는 [Research](../10_24_balancing-red-bias-diag/Research.md) 7절 · [Plan](../10_24_balancing-red-bias-diag/Plan.md) 11절에 있습니다.

이 문서는 **고친 코드로, 지난번과 같은 조건으로 다시 재서 진영 편향이 사라졌는지 확인할 재료**를 뮤즈에게 맡기는 지시문입니다. 하네스(AI 끼리 자동으로 수십 판을 붙이는 시험용 도구)를 정해진 인자 그대로 돌리고, 지난 결과와 비교 도구로 나란히 놓은 뒤, 결과 파일과 실행 조건을 그대로 보고해 주면 됩니다.

- **뮤즈가 하는 것:** 3절의 R1(필수) → 비교(필수) → (시간이 남으면) R2 를 정해진 인자 그대로 실행하고, 결과 파일 · 실행 조건 · 지정된 줄의 원문을 보고합니다.
- **뮤즈가 하지 않는 것:**
  - **판단 · 수치 결정.** 「편향이 사라졌다/남았다」, 「밸런스가 맞다/틀리다」는 사용자와 클로드가 정합니다. 특히 **편향 「해소」 판정 기준(D-8)은 아직 정해지지 않았습니다**(5절). 뮤즈는 숫자와 관찰을 적고, 판정 칸은 「클로드 판정 대기」로 둡니다.
  - **사람이 직접 하는 실기 플레이.** 이번 밸런싱 작업 전체에서 하지 않습니다.
  - **코드 · 에셋 · 설정 수정.** 하네스가 실패하거나 이상하게 동작해도 **고치지 말고 그대로 보고**해 주세요(4절).
- 읽는 사람: 뮤즈 — 이 프로젝트의 이전 대화를 모르는 작업자. 지난 지시문([`2026-12-21/13_50_muse-balancing-handoff/Instructions.md`](../../2026-12-21/13_50_muse-balancing-handoff/Instructions.md))과 구조 · 규칙이 같고, 바뀐 것은 기준 커밋 · 측정 항목 · 비교 방법입니다.
- 실행 환경(지난 보고 기준): goro PC, Windows, Unity 6000.3.5f2 배치 모드, SSH 무화면.
- 작성: 2026-12-22(document-manager). 인자 이름 · 비교 도구의 입력 경로 규칙 · 결과 폴더는 하네스 코드(`Assets/_Project/Tests/Editor/BalancingHarness.cs`, `BalancingHarnessStats.cs`)를 직접 읽어 확인했고, 지난 측정 수치는 지난 보고 폴더의 결과 파일에서 직접 옮겼습니다. 확인하지 못한 것은 **(미확인)**, 지난 실측으로 환산한 시간은 **(추정)** 으로 표시했습니다.

---

## 0. 뮤즈가 지킬 것

1. **파일을 고치지 않습니다.** 코드 · 씬 · 프리팹 · `Resources/Config/*.asset` · ProjectSettings 를 수정하거나 새 스크립트를 만들지 않습니다. Unity 가 열면서 스스로 바꾸는 파일(예: `Packages/packages-lock.json`, `.meta`)은 그대로 두고 바뀐 사실만 보고에 적습니다.
2. **실패하면 고치지 말고 멈춰서 보고합니다.** 4절의 「실패로 보는 것」에 해당하면 다음 항목으로 넘어가지 말고 그 시점까지의 결과와 로그 발췌를 보고합니다.
3. **git 변경 명령(worktree 생성 · fetch · checkout · 커밋 · 브랜치 생성 · 푸시 · 병합)은 사용자 승인을 받은 뒤에만** 실행합니다. 읽기(`status` · `log` · `rev-parse`)는 자유롭게 써도 됩니다.
4. **판정하지 않습니다.** 보고서의 판정 칸은 「클로드 판정 대기」로 둡니다. 눈에 띄는 차이를 적고 싶으면 「관찰」이라고 표시하고, 그 숫자를 어떻게 셌는지 함께 적습니다.
5. **미결 결정을 정하지 않습니다.** D-1 · D-2 · D-8 · D-9 와 70% 판정 분모는 사용자가 정할 항목입니다(5절).
6. **숫자만 남기지 않습니다.** 모든 숫자에 「어떤 실행의 어느 파일, 어느 줄(키 이름)에서 왔는지」를 붙입니다(`.claude/mistakes.md` 「2026-08-19 인계 수치를 여러 번 틀림」).
7. **근거와 추정을 구분합니다.** 파일에서 옮긴 값은 출처를, 직접 확인하지 못한 것은 「(미확인)」, 짐작은 「(추정)」을 붙입니다.

---

## 1. 준비

### 1-1. 기준 코드 — 밸런싱 브랜치의 수정 커밋

- **브랜치 `claude/balancing-measurement`, 커밋 `0014085f64e23edefa5f75ef80bd2cc33efc20a5`.**
  - 이 커밋에 Red 편향 수정(`Assets/_Project/Scripts/Application/UseCases/BuildingPlacementUseCase.cs` 의 `ClaimAdjacentTiles` — 막힌 칸 건너뛰기)과 지난 측정 결과 폴더(`Assets/_Project/Docs/_Tasks/2026-12-22/05_10_muse-balancing-report/`)가 함께 들어 있습니다.
  - **main 에는 이 수정이 없습니다.** main 으로 돌리면 수정 전 코드를 재게 됩니다.
  - goro 쪽에서 fetch 한 뒤 원격 추적 참조 `origin/claude/balancing-measurement` 가 위 sha 를 가리키는지(또는 그 sha 가 존재하는지) `git rev-parse` 로 확인해 주세요.
- 실행 전 · 후에 worktree 의 HEAD 가 위 sha 와 같은지 `git -C <worktree> rev-parse HEAD` 로 확인해 보고에 적습니다.
- 수정이 실제로 들어 있는지 한 번 확인합니다(읽기만): worktree 의 `BuildingPlacementUseCase.cs` 에 `if (!neighbor.AcceptsCapture) continue;` 한 줄이 있어야 합니다. 없으면 실행하지 말고 보고합니다.

### 1-2. goro 작업 폴더 규칙

| 폴더 | 쓰는가 | 이유 |
|---|---|---|
| `D:\Projects\Hexiege\Hexiege` | **건드리지 않음** | 사용자가 작업 중 |
| `D:\Projects\Hexiege\Hexiege-qa-1221` | **건드리지 않음** | 다른 에이전트용(지난 지시문 기준 — 지금 상태 미확인) |
| `D:\Projects\Hexiege\Hexiege-main` | **건드리지 않음** | 빌드 폴더(지난 지시문 기준) |
| `D:\Projects\Hexiege\Hexiege-balancing` | **쓰지 않음** | 지금 어떤 상태인지 모른다 |
| `D:\Projects\Hexiege\Hexiege-bal-1221` (지난 측정 폴더) 또는 새 임시 worktree (예: `D:\Projects\Hexiege\Hexiege-bal-1222`) | **둘 중 하나에서 실행** | 어느 쪽을 쓸지는 아래대로 사용자에게 묻는다 |

- 두 방법 모두 git 변경이므로 **사용자 승인 후** 진행합니다. 승인 요청 때 실행할 명령을 그대로 보여 주세요.
  - **① 지난 측정 폴더 `Hexiege-bal-1221` 을 `0014085f64e23edefa5f75ef80bd2cc33efc20a5` 로 맞춘다.** `Library/` 가 이미 있어 첫 임포트가 짧을 것으로 봅니다(추정). 단 지난 보고에 적힌 대로 이 폴더는 `Hexiege-main` 을 복사한 뒤 파일을 되돌려 맞춘 폴더라, 맞춘 뒤 `git status` 가 깨끗한지 먼저 확인해 보고합니다.
  - **② 새 worktree 를 `0014085f64e23edefa5f75ef80bd2cc33efc20a5` 로 detached 추가한다.** `Library/` 가 비어 첫 임포트가 오래 걸립니다(지난 보고: 첫 실행 `wallSec=3173`, 그중 하네스 자체는 `realSecTotal=682.883`).
- 첫 실행의 `wallSec` 에는 임포트 시간이 섞입니다. 하네스 자체 시간은 summary 의 `RunTime realSecTotal=` 에 따로 나오므로 둘을 함께 적어 주세요.
- 같은 worktree 에 Unity 를 두 개 동시에 띄울 수 없습니다. **측정은 하나씩 차례로** 돌립니다. 다른 무거운 작업(빌드 · GUI 에디터 등)과 겹치면 실효 배속이 떨어질 수 있으니, 겹쳤다면 보고에 적어 주세요(지난번엔 GUI 에디터와 겹쳤습니다).
- 지난번처럼 Unity 런처가 SSH 세션 종료와 함께 죽을 수 있습니다(지난 보고 「첫 실행 시도」). 그때 쓴 「SSH 세션과 분리하는 방식」을 그대로 써도 됩니다 — 실행 방식만 바꾸는 것이고 인자는 바꾸지 않습니다.

### 1-3. 디스크

- Unity 로그(`-logFile`)는 경기 수에 비례해 커집니다. R2(교차 96경기)는 수백 MB 가 될 수 있습니다(지난 지시문의 전달값 약 600MB — 재확인 안 함).
- 지난 보고 시작 시점 D 드라이브 여유는 약 56GB 였습니다. 시작 전에 다시 확인해 보고에 적습니다.

---

## 2. 실행 방법

### 2-1. 명령 형식 (Windows)

한 줄로 실행합니다(`<…>` 는 이 PC 에 맞게 바꿉니다).

```
"<Unity 6000.3.5f2 의 Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut <결과 이름> <측정 인자> -logFile "<로그 경로>\<결과 이름>.log"
```

- 🔴 **`-quit` 를 붙이지 않습니다.** 하네스는 경기를 모두 돌린 뒤 **스스로 Unity 를 종료**합니다. `-quit` 를 붙이면 경기를 시작하기도 전에 닫힙니다.
- 로그 파일은 **worktree 바깥**(예: `D:\Projects\Hexiege\bal-logs\`)에 둡니다.
- 결과 파일은 `<worktree>\Logs\` 에 생깁니다(코드: `BalancingHarness.cs` `LogsDir()` — 프로젝트 폴더의 `Logs`).
  - `<결과 이름>.jsonl` — 경기 1판마다 1줄(끝날 때마다 즉시 추가 — 중간에 끊겨도 남음)
  - `<결과 이름>.csv` — 경기별 요약 행
  - `<결과 이름>.json` — 전체 경기 + 실행 조건 메타
  - `<결과 이름>-summary.txt` — 조합별 승패 · 종료 사유 요약 + 확장 지표
- 하네스 인자의 뜻과 기본값은 지난 지시문 2-2절과 같습니다(이번 수정은 하네스 코드를 바꾸지 않았습니다 — Plan 11-6 FIX-6, csv 헤더 · jsonl 키 동일).

### 2-2. 두 실행 비교 도구 (Compare)

```
"<Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA <A> -balancingCompareB <B> -balancingOut <비교 이름> -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120 -logFile "<로그 경로>\<비교 이름>.log"
```

- 🔴 **`-balancingOut` 을 꼭 붙입니다.** 생략하면 결과 이름이 기본값 `balancing-compare` 가 되어 두 비교가 서로 덮어씁니다(코드: `BalancingHarnessStats.cs` `BalancingHarnessCompare.Run`, `outName = "balancing-compare"`).
- **진영 격차 시각은 원래 실행과 같은 `10,20,…,120` 을 넘깁니다** — 생략하면 60초 한 줄만 나옵니다.
- 스스로 종료하므로 `-quit` 를 붙이지 않습니다. 성공 종료 코드 0, 파일을 못 읽으면 2.
- 결과: `<worktree>\Logs\<비교 이름>-compare.txt` — A 의 확장 지표, B 의 확장 지표, 같은 경기끼리(경기 키 `matchKey`) 짝지은 승자 · 종료 사유 · 길이, 맨 아래 `Agreement` 줄.

**A/B 입력 경로 규칙(코드 확인 — `BalancingHarnessStats.cs` `ResolvePath`):**

- 값이 **`.jsonl` 로 끝나고 절대 경로**이면 그 파일을 그대로 읽습니다.
- 그 밖에는 `<worktree>\Logs\<값>.jsonl` 로 읽습니다(확장자 없이 이름만).
- 그러므로 **지난 결과 파일을 `Logs\` 에 복사할 필요는 없습니다.** 지난 결과는 기준 커밋의 worktree 안에 이미 있으므로 **절대 경로로** 넘깁니다:
  - `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m2-mirror36-s1000-sample10.jsonl`
  - `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m2-mirror36-s5000-sample10.jsonl`
  - `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m3-cross96-s2000.jsonl` (R2 비교 때)
  - 실행 전에 이 세 파일이 worktree 에 있는지 확인합니다. 없으면 실행하지 말고 보고합니다. 경로에 공백이 생기면 큰따옴표로 감쌉니다.
  - 이름만 넘기는 방식을 쓰고 싶다면 `Logs\` 에 복사해도 동작은 같습니다. 그 경우 이름을 새 결과와 겹치지 않게(예: `prev-m2-s1000.jsonl`) 하고, 복사했다는 사실을 보고에 적습니다.
- 짝짓기는 경기 키로 합니다. 같은 preset · perCombo · seedBase 로 돌리면 같은 경기 목록이 나오므로(지난 지시문 2-2 「경기 목록 규칙」) 36경기가 모두 짝지어져야 합니다(`Agreement matched=36 onlyInA=0 onlyInB=0`). 아니면 보고합니다.
- `Agreement` 의 승자 일치율은 **코드가 바뀐 두 실행 사이의 값**입니다. 지난번 같은 코드 두 번 실행(8배속 대 8배속)에서도 12경기 중 5경기만 승자가 같았습니다(지난 보고 `cmp-m1-x8a-x8b` `sameWinner=5`). 숫자만 옮기고 해석은 하지 않습니다.

### 2-3. 실행마다 기록할 것

지난번 `runs.txt` 와 같은 모양으로 실행마다 줄을 남겨 주세요.

```
[<결과 이름>] start <UTC 시각> method=<진입점> args=<넘긴 인자 전부, 순서 그대로>
[<결과 이름>] end <UTC 시각> rc=<Unity 종료 코드> wallSec=<실제 걸린 초>
```

그리고 각 실행의 `-summary.txt` 에서 아래 줄을 확인합니다(판정이 아니라 「제대로 끝났나」 확인용).

- `Matches completed N/N`
- `RunTime realSecTotal= … effectiveScale= …` — 8배속이면 8 근처(지난번 8.001)
- Unity 로그의 `[Balancing] Finished exitCode=0 records=N`

---

## 3. 측정 항목 (우선순위순)

예상 소요는 **지난번 goro 실측**(`05_10_muse-balancing-report/runs.txt` 의 `wallSec`)을 그대로 옮긴 값입니다. 첫 실행의 임포트 시간은 빠져 있습니다.

### R1 (필수) — 지난 M2 와 같은 조건으로 미러 36경기 × 2시드

**왜:** 지난 M2 에서 Red 우세가 10초 시점부터 보였습니다. 같은 인자로 다시 돌려야 「수정 전 · 후」를 같은 자로 비교할 수 있습니다. 인자는 지난 M2 와 **글자 하나 다르지 않게** 넣습니다(결과 이름만 다름).

| 순서 | 결과 이름 | 인자 | 예상 소요(추정) |
|---|---|---|---|
| R1-a | `rf-mirror36-s1000-sample10` | `-balancingPreset mirror -balancingPerCombo 12 -balancingSeedBase 1000 -balancingTimeScale 8 -balancingSampleSec 10 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120 -balancingWatchdogSec 43200` | 약 38분 ~ 55분 |
| R1-b | `rf-mirror36-s5000-sample10` | 위와 같고 `-balancingSeedBase 5000` 만 다름 | 약 38분 ~ 55분 |

- 예상 소요 근거: 지난 M2 goro 실측 `wallSec` s1000 = 2214(약 37분), s5000 = 2700(약 45분). 상한을 더 넉넉히 잡은 이유: 수정으로 양쪽 땅이 같아지는 경기가 늘면 12분(720초) 강제 판정까지 가는 경기가 늘어 실행이 길어질 수 있습니다(추정 — 수정 직후 7경기 확인 실행에서 60초 강제 판정 기준 무승부가 7경기 중 4경기였지만, 720초 기준에서 어떨지는 잰 적이 없음).
- 결과 이름 앞의 `rf` 는 「Red 편향 수정(red fix) 후」라는 뜻입니다.

### 비교 (필수) — 지난 M2 와 A/B 비교

R1 이 둘 다 끝난 뒤 실행합니다. A = 지난 결과(수정 전), B = 새 결과(수정 후).

| 순서 | 비교 이름 | A | B | 예상 소요(추정) |
|---|---|---|---|---|
| 비교 1 | `cmp-m2-rf-s1000` | `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m2-mirror36-s1000-sample10.jsonl` | `rf-mirror36-s1000-sample10` | 수 분 |
| 비교 2 | `cmp-m2-rf-s5000` | `…\05_10_muse-balancing-report\m2-mirror36-s5000-sample10.jsonl`(위와 같은 폴더) | `rf-mirror36-s5000-sample10` | 수 분 |

- 예상 소요 근거: 지난번 goro Compare 실측 `wallSec` 123 · 33.
- 명령은 2-2 형식 그대로, `-balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120` 을 붙입니다.

### R2 (선택) — 교차 96경기, 지난 M3 와 같은 조건

**왜:** 이번 수정은 Red 쪽 땅만이 아니라 **양 팀 모두 막힌 칸 옆 건물의 땅 · 인구가 조금 줄어드는** 변화입니다. 그래서 종족 승률에도 영향이 있었는지 지난 M3 와 같은 조건으로 봅니다.

- **R1 과 비교를 마치고 시간이 남을 때만** 합니다.

| 결과 이름 | 인자 | 예상 소요(추정) |
|---|---|---|
| `rf-cross96-s2000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200` | 약 1.5시간 |

- 예상 소요 근거: 지난 M3 goro 실측 `wallSec=5558`(약 1시간 33분).
- (선택) R2 를 돌렸다면 같은 방법으로 비교 `cmp-m3-rf-cross` (A = `…\05_10_muse-balancing-report\m3-cross96-s2000.jsonl`, B = `rf-cross96-s2000`)도 돌려도 됩니다. 교차 실행은 진영 격차 시각을 쓰지 않았으므로 이 비교에는 `-balancingSideGapTimes` 를 붙이지 않습니다.

---

## 4. 실패했을 때 — 고치지 말고 보고

**실패로 보는 것:**

- Unity 종료 코드가 0 이 아님. 하네스는 모든 경기가 오류 없이 끝나면 0, 오류(`Error`) 경기나 하네스 오류가 있으면 1, 실행 전체 제한 시간 초과 · 경기 목록 없음이면 2 로 종료합니다. 비교 도구는 성공 0, 파일을 못 읽으면 2.
- summary 의 `Matches completed` 가 N/N 이 아님, 또는 summary 가 없음.
- Unity 로그에 `[Balancing] HARNESS ERROR`, `[Balancing] WATCHDOG TIMEOUT`, `[Balancing] Compare failed`, `error CS`(컴파일 오류)가 있음.
- 1-1 의 수정 확인 줄이 없음, 또는 2-2 의 지난 결과 파일이 없음 — 실행 전에 멈춥니다.
- 경기 결과에 `Timeout` · `Error` 가 섞임 — 실행은 계속되지만 보고에 개수를 적습니다.
- 8배속 실행의 `effectiveScale` 이 8 에서 크게 벗어남(예: 6 미만) — 실행은 계속하되 보고에 적습니다.
- 비교의 `Agreement` 줄에서 `onlyInA` · `onlyInB` 가 0 이 아님 — 보고에 적습니다.

**할 것:** 그 실행을 다시 돌리거나 인자를 바꿔 우회하지 말고, 아래를 보고합니다.

- 실행 명령 전문, 종료 코드, 시작 · 끝 시각
- 위 오류 줄과 그 앞뒤 20줄 정도(로그 전문은 너무 크므로 발췌)
- 그때까지 생긴 결과 파일(`jsonl` 은 끊겨도 끝난 경기까지 남습니다)
- 실패가 컴파일 단계라면 첫 번째 `error CS` 전문

같은 실패가 1회성인지 판단이 서면 이유와 함께 「재실행해도 되는지」를 사용자에게 묻습니다. 스스로 재실행을 결정하지 않습니다.

---

## 5. 뮤즈가 정하지 않는 결정

아래는 사용자가 정할 항목입니다. 의견은 적어도 되지만, 결정처럼 쓰거나 그 결정에 맞춰 인자를 바꾸지 않습니다.

| ID | 결정할 것 | 뮤즈 측정과의 관계 |
|---|---|---|
| D-8 | Red 편향 「해소」 판정 기준 | **이번 측정의 판정 기준이지만 아직 미결**입니다. 뮤즈는 숫자만 옮기고 「해소됐다/안 됐다」를 쓰지 않습니다 |
| D-2 | 승률 목표 폭 ↔ 표본 크기, 무승부 · Timeout 처리 | summary 는 무승부를 분모에서 빼고 계산합니다(`excludedDraw`). 그래서 무승부 수를 꼭 함께 적습니다 |
| D-1 | 「역전」의 정의와 기준값 | `ReversalCandidate` 줄은 후보일 뿐입니다. 기준값 인자를 바꾸지 않습니다 |
| D-9 | 경기 길이 목표의 기준 숫자 | 길이 구간 인자는 기본값 그대로 |
| 70% 분모 | 하네스 「70% 점령」 판정의 분모(전체 타일 수)에 막힌 칸을 넣을지 — [Research](../10_24_balancing-red-bias-diag/Research.md) 5절 | 이번 측정 인자와 무관 — 코드를 건드리지 않습니다 |

---

## 6. 보고 방식

### 6-1. 보고서 위치

- 지난번처럼 `Assets/_Project/Docs/_Tasks/<보고 날짜 yyyy-MM-dd>/<보고 시각 HH_MM>_muse-balancing-remeasure-report/` 폴더를 만들고, 보고서 본문은 `Testcase.md` 에 씁니다(시각은 폴더 만들 때의 현재 시각).
- 같은 폴더에 각 실행의 `-summary.txt` · `.csv` · `.json` · `.jsonl`, 비교 `-compare.txt`, `runs.txt` 를 넣습니다. **Unity 원시 로그(`.log`)는 넣지 않습니다**(너무 큽니다). 로그는 goro 에 남겨 두고 보고서에 위치만 적습니다.
- 커밋 · 푸시 · 병합과 **어느 브랜치에 올릴지**(지난번은 main)는 git 변경이므로 **사용자 지시를 따릅니다.** 지시 전에는 파일만 만들어 둡니다.

### 6-2. 🔴 보고서는 UTF-8 로 저장하고, 저장한 뒤 한글을 확인합니다

지난 보고서는 처음 커밋됐을 때 한글 일부가 `?` 로 깨져 있었고, 나중에 따로 복구해야 했습니다(커밋 `31728842` — 지난 보고서 맨 아래 「인코딩 수정 기록」). 같은 사고를 막으려고 아래를 지킵니다.

1. **UTF-8 로 저장합니다.** Windows PowerShell 5.1 의 `Set-Content` · `Add-Content` 는 기본이 UTF-8 이 아니라 시스템 코드 페이지라 한글이 깨질 수 있습니다. PowerShell 로 쓸 때는 `Out-File -Encoding utf8` 또는 `Set-Content -Encoding utf8` 처럼 **인코딩을 명시**합니다. 편집기를 쓴다면 저장 인코딩이 UTF-8 인지 확인합니다.
2. **저장한 뒤 다시 읽어 확인합니다.** `Get-Content -Encoding UTF8 <Testcase.md> -TotalCount 10` 으로 제목 줄의 한글이 제대로 보이는지 봅니다.
3. **물음표 깨짐을 찾습니다.** `Select-String -Path <Testcase.md> -Pattern '\?\?'` 결과가 비어 있어야 합니다. 나온 줄이 있으면 원래 물음표인지 깨진 글자인지 확인합니다.
4. 커밋을 지시받았다면 커밋 전에 `git diff --cached` 로 보고서의 한글이 보이는지 한 번 더 봅니다.
5. 이 확인을 했다는 사실과 결과(2 · 3 의 출력)를 보고서 「실행 환경」 아래에 한 줄로 적습니다.

### 6-3. 보고서에 들어갈 것

1. **실행 환경:** goro, Unity 버전, worktree 경로와 1-2 의 ①/② 중 어느 방법을 썼는지, `git rev-parse HEAD` 결과(실행 전 · 후), 1-1 수정 확인 줄 존재 여부, 실행 시작 시점 D 드라이브 여유, 다른 무거운 작업과 겹쳤는지, 6-2 인코딩 확인 결과.
2. **실행 목록(2-3 형식):** 실행마다 정확한 인자 전문, 시드 범위, 배속, 시작 · 끝(UTC), 종료 코드, `wallSec`, summary 의 `Matches completed` · `RunTime …` · `FrameStats …` 줄.
3. **R1 원문 — 실행마다(R1-a · R1-b 각각) 아래 줄을 summary 에서 그대로 옮깁니다:**

   | 항목 | 어느 줄에서 |
   |---|---|
   | 진영 승률 | `SideWinRate scope=mirror side=Blue …` · `side=Red …` 두 줄 전체(`wins` · `games` · `rate` · `ci95Low` · `ci95High` · **`excludedDraw`** 포함) |
   | 진영 격차 | `SideGap t=10 …` ~ `SideGap t=120 …` **12줄 원문** |
   | 종료 사유 | `EndReasonShare reason=…` 줄 전부 |
   | 길이 분포 | `DurationDist scope=all …` 줄 |
   | 무승부 수 | 위 `SideWinRate` 줄의 `excludedDraw` 값(무승부는 승률 분모에서 빠집니다) |

4. **비교 원문:** 비교 1 · 비교 2 의 `-compare.txt` 에서 `Agreement …` 줄 전체. 그리고 A(수정 전) · B(수정 후)를 나란히 놓은 표 — 위 3 의 항목들을 A 열 · B 열로, 칸마다 키 이름 표시.
5. **R2(돌렸다면):** `RaceWinRate` 3줄, `ConceptWinRate` 12줄, `SideWinRate scope=all` 2줄, `EndReasonShare` · `DurationDist scope=all` 줄, 무승부 수(`excludedDraw`). 비교 `cmp-m3-rf-cross` 를 돌렸다면 그 `Agreement` 줄.
6. **판정 칸:** 모든 항목 「클로드 판정 대기」. 관찰을 적으면 「관찰」 표시 + 근거 줄.
7. **어떻게 셌는지:** summary 줄을 옮긴 숫자는 「하네스 계산값(파일 · 키 이름)」으로 표시합니다. 뮤즈가 직접 다시 센 숫자가 있으면 사용한 파일 · 명령 · 필터를 함께 적습니다.
8. **Unity 가 스스로 바꾼 파일 목록**(`git status` 결과) — 커밋하지 않고 목록만.
9. 실패 · 이상(4절)과 하지 못한 항목(예: 「R2 시간 부족으로 미실행」).

---

## 7. 참고 — 지난 측정(수정 전) 값

비교할 때 보는 수정 전 값입니다. 모두 [`05_10_muse-balancing-report/`](../05_10_muse-balancing-report/Testcase.md) 의 summary 파일에서 직접 옮겼습니다. **「이 값과 달라야 한다」는 기댓값이 아닙니다.**

| 항목 | m2 s1000 (`m2-mirror36-s1000-sample10-summary.txt`) | m2 s5000 (`m2-mirror36-s5000-sample10-summary.txt`) |
|---|---|---|
| `SideWinRate scope=mirror side=Red` | wins=19 games=36 rate=0.5278 (ci95 0.3701~0.6801) | wins=20 games=36 rate=0.5556 (ci95 0.3958~0.7046) |
| `excludedDraw` | 0 | 0 |
| `SideGap t=10` | meanRedMinusBlue=0.722 · redAhead=13 · blueAhead=0 · ties=23 | 0.778 · 14 · 0 · 22 |
| `SideGap t=20` | 1.167 · 21 · 0 · 15 | 1.056 · 19 · 0 · 17 |
| `SideGap t=60` | 1.611 · 27 · 6 · 3 | 1.667 · 30 · 2 · 4 |
| `SideGap t=120` | 1.306 · 27 · 9 · 0 | 4.139 · 35 · 1 · 0 |
| `EndReasonShare` | CastleDestroyed 22/36 · ForcedTiles 14/36 | CastleDestroyed 16/36 · ForcedTiles 20/36 |
| `DurationDist scope=all` | lt300=14 r300_420=2 r420_540=4 r540_600=2 ge600=14 | lt300=4 r300_420=3 r420_540=5 r540_600=2 ge600=22 |
| `RunTime effectiveScale` | 8.001 | 8.001 |

교차(`m3-cross96-s2000-summary.txt`): `RaceWinRate` Human 25/64 (0.3906) · Spirit 25/64 (0.3906) · Transcendence 46/64 (0.7188), `SideWinRate scope=all side=Red` 49/96 (0.5104), `EndReasonShare` CastleDestroyed 72/96 · ForcedTiles 24/96, `excludedDraw=0`.

- 참고(뮤즈가 할 일 아님): 수정 직후 클로드 쪽에서 같은 7경기를 짧게(60초 강제 판정) 돌린 확인 실행에서는 10초 · 20초 진영 격차가 7경기 모두 0 이었습니다([Plan](../10_24_balancing-red-bias-diag/Plan.md) 11-6). 표본이 7경기 · 60초라 R1 의 대신이 되지 않습니다.

---

## 8. 이 문서가 확인한 것 · 확인하지 못한 것

**작성자가 직접 확인한 것:**
- 비교 도구의 입력 경로 규칙(`.jsonl` 로 끝나는 절대 경로는 그대로, 그 밖은 `Logs\<이름>.jsonl`)과 `-balancingOut` 기본값 `balancing-compare` — `BalancingHarnessStats.cs` `BalancingHarnessCompare`.
- 결과 폴더가 프로젝트의 `Logs` 인 것 — `BalancingHarness.cs` `LogsDir()`.
- 지난 결과 파일(`m2-…-s1000`, `m2-…-s5000`, `m3-cross96-s2000` 의 `.jsonl`)이 밸런싱 브랜치에 커밋되어 있는 것 — 작성 시점 브랜치 HEAD `4d2b9179` 기준 `git ls-files`.
- R1 · R2 인자가 지난 M2 · M3 과 같은 것 — 지난 지시문 3절과 `05_10_muse-balancing-report/runs.txt`.
- 7절 값 — 지난 보고 폴더의 summary 파일.

**(미확인)으로 남긴 것:**
1. 기준 커밋 `0014085f64e23edefa5f75ef80bd2cc33efc20a5` 를 goro 에서 받을 수 있는지 — fetch 후 같은 sha 인지 직접 확인해 주세요. 1-1 · 2-2 의 「지난 결과 파일이 worktree 에 있다」는 기준 커밋이 `4d2b9179` 의 후손이기 때문입니다.
2. goro 에서의 실제 소요 시간 — 3절 시간은 지난 goro 실측 환산이며, 수정 후 경기 길이 변화는 잰 적이 없습니다.
3. goro 의 Unity.exe 경로(지난 보고에 경로가 적혀 있지 않음).
4. `Hexiege-bal-1221` · `Hexiege-qa-1221` · `Hexiege-main` 의 현재 상태.
5. 교차 96경기 Unity 로그 크기(전달값).
