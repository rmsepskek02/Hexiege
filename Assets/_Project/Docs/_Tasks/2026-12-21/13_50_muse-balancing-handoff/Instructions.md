# 뮤즈용 지시문 — 밸런싱 측정(AI 대 AI 자동 대전) 실행

## 이 문서는 무엇인가 (먼저 읽어 주세요)

Hexiege 는 지금 종족 밸런스를 다시 맞추는 중입니다. 지난 9회차 밸런싱은 「승률이 맞았다」「경기 길이가 맞았다」고 판정했지만, 다시 검토해 보니 **표본이 너무 작고 지표가 판정을 뒷받침하지 못했습니다.** 그래서 이번에는 숫자를 만지기 전에 **측정 도구(자)를 먼저 고쳤고**, 고친 도구로 현재 상태의 기준선을 한 번 쟀습니다. 자세한 배경은 [Research](../04_35_balancing-measurement-improvement/Research.md) · [Plan](../04_35_balancing-measurement-improvement/Plan.md) 에 있습니다.

이 문서는 그다음 단계에 필요한 **측정(자동 대전 실행)만** 뮤즈에게 맡기는 지시문입니다. 「AI 끼리 자동으로 수십 판을 붙이는 하네스(시험용 자동 실행 도구)」를 정해진 조건으로 돌리고, 나온 결과 파일과 실행 조건을 그대로 보고해 주면 됩니다.

- **뮤즈가 하는 것:** 아래 2절의 측정 M1 → M2 → (시간이 남으면) M3 을 정해진 인자 그대로 실행하고, 결과 파일과 실행 조건을 보고합니다.
- **뮤즈가 하지 않는 것:**
  - **판단 · 수치 결정.** 「밸런스가 맞다/틀리다」, 「8배속과 1배속이 같다/다르다」의 최종 판정, 유닛 수치 조정안은 사용자와 클로드가 정합니다. 뮤즈는 숫자와 관찰을 적고, 판정은 비워 둡니다.
  - **사람이 직접 하는 실기 플레이.** 사용자 결정으로 이번 밸런싱 작업 전체에서 하지 않습니다(Plan 5절).
  - **코드 · 에셋 · 설정 수정.** 하네스가 실패하거나 이상하게 동작해도 **고치지 말고 그대로 보고**해 주세요(4절).
- 읽는 사람: 뮤즈 — 이 프로젝트의 이전 대화를 모르는 작업자.
- 실행 환경(지난 보고 기준): goro PC, Windows, Unity 6000.3.5f2 배치 모드, SSH 무화면([지난 Muse 보고](../16_09_muse-test-report/Testcase.md)).
- 작성: 2026-12-21. 아래 인자 이름 · 기본값 · 결과 파일 이름은 기준 커밋의 하네스 코드(`Assets/_Project/Tests/Editor/BalancingHarness.cs`, `BalancingHarnessStats.cs`)를 직접 읽어 확인한 것입니다. 기준선 수치는 기준 커밋의 결과 파일에서 직접 옮겼습니다. 확인하지 못한 것은 **(미확인)**, 기준선 실측으로 환산한 시간은 **(추정)** 으로 표시했습니다.

---

## 0. 뮤즈가 지킬 것

1. **파일을 고치지 않습니다.** 코드 · 씬 · 프리팹 · `Resources/Config/*.asset` · ProjectSettings 를 수정하거나 새 스크립트를 만들지 않습니다. Unity 가 열면서 스스로 바꾸는 파일(예: `Packages/packages-lock.json`, `.meta`)은 그대로 두고 바뀐 사실만 보고에 적습니다(지난 보고와 같은 방식).
2. **실패하면 고치지 말고 멈춰서 보고합니다.** 4절의 「실패로 보는 것」에 해당하면 다음 항목으로 넘어가지 말고 그 시점까지의 결과와 로그 발췌를 보고합니다.
3. **git 변경 명령(worktree 생성 · fetch · 커밋 · 브랜치 생성 · 푸시 · 병합)은 사용자 승인을 받은 뒤에만** 실행합니다. 읽기(`status` · `log` · `rev-parse`)는 자유롭게 써도 됩니다.
4. **판정하지 않습니다.** 보고서의 판정 칸은 「클로드 판정 대기」로 둡니다. 눈에 띄는 차이를 적고 싶으면 「관찰」이라고 표시하고, 그 숫자를 어떻게 셌는지 함께 적습니다.
5. **미결 결정을 정하지 않습니다.** Plan 10-2 의 D-1 · D-2 · D-5 · D-8 · D-9 · D-10 은 사용자가 정할 항목입니다(5절). 「현재 추천」 열은 결정이 아닙니다. 이 결정이 필요한 측정은 이 지시문에 넣지 않았습니다.
6. **숫자만 남기지 않습니다.** 모든 숫자에 「어떤 실행의 어느 파일, 어느 줄(키 이름)에서 왔는지」를 붙입니다(`.claude/mistakes.md` 「2026-08-19 인계 수치를 여러 번 틀림」 — 숫자만 넘기면 받는 쪽이 재현할 수 없었다).

---

## 1. 준비

### 1-1. 기준 코드 — main 이 아니라 밸런싱 브랜치

- **브랜치 `claude/balancing-measurement`, 커밋 `65bcd978053858110ee64f04be0a2431e38c101d`** (짧게 `65bcd978`).
  - 이 커밋에 개선된 하네스(`BalancingHarness.cs` · `BalancingHarnessStats.cs`)와 기준선 결과(`Assets/_Project/Docs/_Tasks/2026-12-21/04_35_balancing-measurement-improvement/results-baseline/`)가 들어 있습니다.
  - **main 에는 이 하네스 개선분이 없습니다.** main 으로 돌리면 인자 대부분이 무시되고 확장 지표가 나오지 않습니다.
  - 작성 시점 이 저장소의 원격 추적 참조 `origin/claude/balancing-measurement` 도 같은 커밋을 가리켰습니다(`git rev-parse` 확인). goro 쪽에서는 fetch 후 같은 sha 인지 다시 확인해 주세요.
- 실행 전 · 후에 worktree 의 HEAD 가 위 sha 와 같은지 `git -C <worktree> rev-parse HEAD` 로 확인해 보고에 적습니다.

### 1-2. goro 작업 폴더 규칙

| 폴더 | 쓰는가 | 이유 |
|---|---|---|
| `D:\Projects\Hexiege\Hexiege` | **건드리지 않음** | 사용자가 작업 중 |
| `D:\Projects\Hexiege\Hexiege-qa-1221` | **건드리지 않음** | 다른 에이전트가 사용 중 |
| `D:\Projects\Hexiege\Hexiege-main` | **건드리지 않음** | 2026-12-22 AAB 빌드 폴더 |
| `D:\Projects\Hexiege\Hexiege-balancing` (기존) | **쓰지 않음** | 지금 어떤 상태인지 모른다 |
| 새 임시 worktree (예: `D:\Projects\Hexiege\Hexiege-bal-1221`) | **여기서 실행** | 위 커밋을 detached 로 체크아웃 |

- 새 worktree 를 만드는 과정(원격 브랜치 fetch → 위 sha 로 detached worktree 추가)은 **git 변경이므로 사용자 승인 후** 진행합니다. 승인 요청 때 실행할 명령을 그대로 보여 주세요.
- 새 worktree 는 `Library/` 가 비어 있어 **처음 열 때 패키지 받기 · 전체 임포트가 오래 걸립니다.** 지난 보고에서 같은 PC 의 새 worktree 첫 배치 컴파일은 패키지 받기 약 11분, 전체 약 40분이었습니다(다른 빌드와 경합 중). 이 임포트 시간은 첫 실행(M1-a)의 `wallSec` 에 섞입니다. 하네스 자체 시간은 summary 의 `RunTime realSecTotal=` 에 따로 나오므로 둘을 함께 적어 주세요.
- 같은 worktree 에 Unity 를 두 개 동시에 띄울 수 없습니다(프로젝트 잠금). **측정은 하나씩 차례로** 돌립니다. 다른 무거운 작업(빌드 등)과 겹치면 실효 배속(2-4)이 떨어질 수 있으니, 겹쳤다면 보고에 적어 주세요.

### 1-3. 디스크

- Unity 로그(`-logFile`)는 경기 수에 비례해 매우 커집니다. 클라우드 기준선 교차 96경기 로그가 약 600MB 였습니다(메인 세션 전달값, 이 문서에서 재확인하지 않음). M2 · M3 을 모두 돌리면 수 GB 가 될 수 있습니다.
- 지난 보고 시점 D 드라이브 여유는 73.6GB 였습니다. 시작 전에 다시 확인해 보고에 적습니다.
- 결과 파일(`.jsonl` 등)은 작습니다 — 기준선 교차 96경기 `jsonl` 이 약 320KB.

---

## 2. 실행 방법

### 2-1. 명령 형식 (Windows)

한 줄로 실행합니다(`<…>` 는 이 PC 에 맞게 바꿉니다).

```
"<Unity 6000.3.5f2 의 Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut <결과 이름> <측정 인자> -logFile "<로그 경로>\<결과 이름>.log"
```

- 🔴 **`-quit` 를 붙이지 않습니다.** 하네스는 플레이 모드에 들어가 경기를 모두 돌린 뒤 **스스로 Unity 를 종료**합니다. `-quit` 를 붙이면 경기를 시작하기도 전에 Unity 가 닫힙니다.
- 로그 파일은 **worktree 바깥**(예: `D:\Projects\Hexiege\bal-logs\`)에 둡니다. 크기가 커서 worktree 안에 두면 정리가 번거롭습니다.
- 결과 파일은 `<worktree>\Logs\` 에 생깁니다(코드: 프로젝트 폴더의 `Logs`).
  - `<결과 이름>.jsonl` — 경기 1판마다 1줄(끝날 때마다 즉시 추가 — 중간에 끊겨도 남음)
  - `<결과 이름>.csv` — 경기별 요약 행
  - `<결과 이름>.json` — 전체 경기 + 실행 조건 메타
  - `<결과 이름>-summary.txt` — 조합별 승패 · 종료 사유 요약 + 확장 지표(승률 95% 구간, 길이 분포, 진영 격차, 실행 시간 등)
- 참고 — 클라우드에서 실제로 돌려 본 형식(Linux, 화면 없는 환경용 `xvfb-run` 포함):
  ```
  xvfb-run -a .../Unity -batchmode -nographics -projectPath "$P" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut "$NAME" <args> -logFile "$NAME.log"
  ```
  Windows 에서는 `xvfb-run` 이 필요 없습니다.

### 2-2. 하네스 인자 (코드에서 확인한 이름 · 기본값)

`BalancingHarnessEntry.Run` 이 읽는 것(`BalancingHarness.cs` `ParseArgs`):

| 인자 | 뜻 | 기본값(생략 시) |
|---|---|---|
| `-balancingOut` | 결과 파일 이름 | `balancing-results` |
| `-balancingPreset` | 경기 목록 규칙: `baseline` / `mirror` / `cross` | 없음(`-balancingSpec` 도 없으면 오류 종료) |
| `-balancingPerCombo` | 조합당 반복 수 | 10 |
| `-balancingSeedBase` | 맵 시드 시작값 | 1000 |
| `-balancingTimeScale` | 게임 배속 | **4** — 이 문서의 측정은 항상 명시합니다 |
| `-balancingCheckpointSec` | 체크포인트 시각(게임 초) | 600 — 이번에는 쓰지 않음 |
| `-balancingForcedSec` | 강제 판정 시각(게임 초) | 720 — 이번에는 쓰지 않음 |
| `-balancingWatchdogSec` | 실행 전체 제한 시간(실제 초). 넘으면 그때까지 결과를 쓰고 종료 코드 2 | **7200(2시간)** — 이 문서의 측정은 43200 을 붙입니다 |
| `-balancingMatchRealTimeoutSec` | 경기 1판 실제 시간 제한 | 0 = 자동(강제 판정 시각 ÷ 배속 × 3 + 180초) — 이번에는 쓰지 않음 |
| `-balancingSpec` | 경기를 하나하나 직접 지정 | — 이번에는 쓰지 않음 |

측정 지표 인자(`BalancingHarnessStats.cs` `BalancingMetricSettings.FromArgs`):

| 인자 | 뜻 | 기본값 |
|---|---|---|
| `-balancingSampleSec` | 경기 중 상태(타일 · 골드 · 유닛 · 성 HP)를 찍는 간격(게임 초) | 60 |
| `-balancingSideGapTimes` | 진영 격차(미러 경기의 Red 타일 − Blue 타일)를 잴 시각 목록, 쉼표 구분 | `60` |
| `-balancingReversalTSec` | 역전 후보 A 의 시각 T | 180 (임시값 — D-1 미결) |
| `-balancingReversalTiles` | 역전 후보 B 의 타일 열세 기준 | 5 (임시값) |
| `-balancingReversalCastlePct` | 역전 후보 C 의 성 HP 열세 기준(%p) | 25 (임시값) |
| `-balancingDurationBins` | 경기 길이 구간 경계(초) | `300,420,540,600` |
| `-balancingTargetRange` | 목표 길이 구간 `하한,상한` | `420,540` |

- 역전 · 길이 구간 인자는 **기본값 그대로** 둡니다(바꾸는 것은 D-1 · D-9 결정 사항).
- 경기 목록 규칙(코드 머리 주석): `mirror` = 같은 종족끼리 3조합 × perCombo, 맵 시드 = seedBase + i(i = 0 ~ perCombo−1), 컨셉 = i % 4. `cross` = 종족 쌍 3개 × 컨셉 조합 8개 × perCombo × 진영 교대 2 = 48 × perCombo 경기, 시드 = seedBase + 컨셉조합번호 × perCombo + 반복번호. 같은 인자면 언제 돌려도 같은 목록이 나옵니다.

### 2-3. 두 실행 비교 도구 (Compare)

```
"<Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA <A 결과 이름> -balancingCompareB <B 결과 이름> -balancingOut <비교 이름> -balancingSideGapTimes 30,60,120 -logFile "<로그 경로>\<비교 이름>.log"
```

- 진입점 `Hexiege.Tests.BalancingHarnessCompare.Run`, 인자 `-balancingCompareA` · `-balancingCompareB` · `-balancingOut`(기본 `balancing-compare`). A · B 는 `Logs\` 아래 `<이름>.jsonl` 의 이름(확장자 없이), 또는 `.jsonl` 로 끝나는 절대 경로.
- 측정 지표 인자는 하네스와 같게 읽습니다(샘플 간격은 이미 찍혀 있어 의미 없음). **진영 격차 시각은 원래 실행과 같은 `30,60,120` 을 넘깁니다** — 생략하면 60초 한 줄만 나옵니다.
- 이것도 스스로 종료하므로 `-quit` 를 붙이지 않습니다. 성공 종료 코드 0, 파일을 못 읽으면 2.
- 결과: `<worktree>\Logs\<비교 이름>-compare.txt` — A 의 확장 지표, B 의 확장 지표, 같은 경기끼리(경기 키 `matchKey`) 짝지은 승자 · 종료 사유 · 길이 차, 맨 아래 `Agreement` 한 줄(승자 일치 수 · 비율과 95% 구간, 길이 차 중앙값 · 90% 값).
- 같은 PC 에서 플레이 모드 없이 파일만 읽으므로 수 분 안에 끝날 것으로 봅니다(추정 — 이 PC 에서 잰 적 없음, 첫 임포트가 끝난 뒤 기준).

### 2-4. 실행마다 기록할 것

클라우드 기준선의 `runs.txt` 와 같은 모양으로 실행마다 한 줄씩 남겨 주세요.

```
[<결과 이름>] start <UTC 시각> method=<진입점> args=<넘긴 인자 전부, 순서 그대로>
[<결과 이름>] end <UTC 시각> rc=<Unity 종료 코드> wallSec=<실제 걸린 초>
```

그리고 각 실행의 `-summary.txt` 에서 아래 줄을 확인합니다(판정이 아니라 「제대로 끝났나」 확인용).

- `Matches completed N/N` — 계획한 경기를 모두 끝냈는가
- `RunTime realSecTotal= … effectiveScale= …` — 실제 걸린 시간과 **실효 배속**(게임 시간 합 ÷ 실제 시간 합). 8배속 실행이면 8 근처여야 합니다(클라우드 기준선 8.001 · 8.002).
- Unity 로그의 `[Balancing] Finished exitCode=0 records=N`

---

## 3. 측정 항목 (우선순위순)

아래 셋 모두 **미결 결정 없이 지금 돌릴 수 있는 것**만 골랐습니다. 순서대로 진행하고, 각 항목이 끝날 때마다 결과 파일을 보관해 둡니다.

예상 소요는 클라우드 기준선 실측(미러 36경기 8배속 = 실제 2258초, 교차 96경기 8배속 = 4969초 — `runs.txt` 의 `wallSec`)을 그대로 환산한 값입니다. **goro 는 다른 기계라 실제 시간은 다를 수 있습니다(추정).** 첫 실행의 임포트 시간(1-2)은 빠져 있습니다.

### M1 — 8배속 vs 1배속 소규모 집계 비교 (Plan 1-5, 사용자 결정 D-6 확정)

**왜:** 지금까지 밸런싱은 시간을 아끼려고 전부 8배속으로 측정했습니다. 배속이 결과를 바꾸는지, 그리고 같은 조건을 두 번 돌려도 결과가 흔들리는지(원래 있는 비결정성)를 가려야 8배속 측정을 믿을 수 있습니다. 과거 기록에 **같은 시드 · 같은 8배속 두 번 실행에서도 승자가 갈린 사례**가 있습니다(Research 2-8 — 인간 미러 seed1000, 8배속 Blue 139.3초 / Red 144.0초). 클라우드 스모크에서도 같은 3경기를 8배속으로 두 번 돌린 비교의 승자 일치가 0/3 이었습니다(`results-stage1-smoke/cmp-smoke1-1b-compare.txt` 의 `Agreement` 줄). 그래서 「배속 차이」와 「원래 흔들림」을 구분하려고 8배속을 두 번 돌립니다.

**공통 경기 목록(D-6 확정 — 미러 3종족 × 4경기 = 12경기):** `-balancingPreset mirror -balancingPerCombo 4 -balancingSeedBase 1000 -balancingSideGapTimes 30,60,120 -balancingWatchdogSec 43200`

| 순서 | 결과 이름(제안) | 추가 인자 | 예상 소요(추정) |
|---|---|---|---|
| M1-a | `m1-mirror12-x8a` | `-balancingTimeScale 8` | 약 12분 |
| M1-b | `m1-mirror12-x8b` | `-balancingTimeScale 8` | 약 12분 |
| M1-c | `m1-mirror12-x1` | `-balancingTimeScale 1` | 약 1.5시간 이상 |
| 비교 1 | `cmp-m1-x8a-x8b` | Compare: A=`m1-mirror12-x8a`, B=`m1-mirror12-x8b` | 수 분 |
| 비교 2 | `cmp-m1-x8a-x1` | Compare: A=`m1-mirror12-x8a`, B=`m1-mirror12-x1` | 수 분 |

- 예상 소요 근거: 이 12경기는 기준선 미러 36경기 중 시드 1000~1003 경기와 같은 목록입니다(같은 규칙 · 같은 시드). 기준선에서 그 12경기의 게임 시간 합은 5389.8초, 8배속 실제 시간 합은 673.6초였습니다(`base-mirror36.csv` 에서 `mapSeed` 1000~1003 행의 `durationGameSec` · `durationRealSec` 합). 1배속은 실제 시간 ≈ 게임 시간이라 5390초(약 1.5시간)에 경기 사이 대기가 더해집니다. 단, 경기 길이 자체가 실행마다 달라질 수 있습니다.
- 🔴 **1배속은 반드시 `-balancingWatchdogSec 43200` 을 붙입니다.** 기본 제한 7200초(2시간)는 1배속 12경기에 빠듯해, 끝나기 전에 끊길 수 있습니다.
- 참고: 클라우드 `runs.txt` 마지막 줄에 `d6-m12-x8a` 시작 기록만 있고 종료 기록 · 결과 파일은 기준 커밋에 없습니다. 그 실행은 없는 것으로 보고 M1 세 실행을 모두 돌립니다.

**보고할 것(판정 아님):** 두 비교 파일에서 아래 항목을 A · B 나란히 표로 옮깁니다. 각 칸에 키 이름을 적습니다.

| 비교 항목 | 어느 줄에서 |
|---|---|
| 진영 승률 | `SideWinRate scope=mirror side=Red …` 의 `wins` · `games` · `rate` · `ci95Low` · `ci95High` |
| 길이 분포 | `DurationDist scope=all …` 의 구간별 개수, `DurationQuantiles scope=all …` |
| 종료 사유 | `EndReasonShare reason=… count= n= ratio=` |
| 60초 격차(30 · 120초도) | `SideGap t=60 …` 의 `meanRedMinusBlue` · `sd` · `redAhead` · `blueAhead` · `ties` |
| 프레임 간격 | 각 실행 summary 의 `FrameStats avgDeltaTimeMean=` |
| 경기별 일치 | `Agreement …` 줄 전체(`sameWinner` · `sameEndReason` · `absDurationDiffP50/P90`) |

- 판정 방법은 Plan 1-5 에 정해져 있습니다: **한 판 한 판 승자가 같은지가 아니라 위 집계에 명백한 차이(예: 길이 분포 구간이 크게 이동, 종료 사유 구성이 뒤집힘)가 있는지**를 봅니다. 12경기는 작은 표본이라 「차이가 없다」를 증명할 수 없습니다. 이 판정은 클로드가 합니다 — 뮤즈는 표와 관찰만 적습니다.

### M2 — Red 진영 격차가 언제 생기는지 좁히기 (Plan 2-1)

**왜:** 같은 종족끼리 붙여도 Red 쪽이 미세하게 유리한 현상이 매 회차 남아 있습니다(기준선 미러 60초 격차 평균 +2.389칸, Red 우세 31/36). 원인을 찾으려면 먼저 **격차가 경기 시작 후 몇 초쯤 처음 벌어지는지**를 알아야 합니다. 그래서 상태를 10초마다 찍습니다. 또 지금까지 같은 시드(1000~1011)만 계속 써 왔기 때문에, 시드 탓인지 가르려고 **새 시드 세트**로도 한 번 더 돌립니다.

| 순서 | 결과 이름(제안) | 인자 | 예상 소요(추정) |
|---|---|---|---|
| M2-a | `m2-mirror36-s1000-sample10` | `-balancingPreset mirror -balancingPerCombo 12 -balancingSeedBase 1000 -balancingTimeScale 8 -balancingSampleSec 10 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120 -balancingWatchdogSec 43200` | 약 38분 |
| M2-b | `m2-mirror36-s5000-sample10` | 위와 같고 `-balancingSeedBase 5000` 만 다름(시드 5000~5011) | 약 38분 |

- 예상 소요 근거: 기준선 미러 36경기 8배속 `wallSec=2258`. 샘플 간격을 줄인 영향은 잰 적이 없습니다(미확인).
- `-balancingSideGapTimes` 를 10초 간격으로 넣은 이유: 하네스가 각 시각마다 `SideGap t=…` 줄을 summary 에 직접 계산해 주므로, 0~120초 격차 곡선을 따로 계산하지 않고 그대로 읽을 수 있습니다. 경기별 원자료는 `jsonl` 의 `samples`(10초 간격)에 남습니다. 이 시각 목록은 측정 방법의 선택일 뿐 판정 기준이 아닙니다.
- **보고할 것(판정 아님):** M2-a · M2-b 각각의 `SideGap t=10 … t=120` 12줄을 원문 그대로, 그리고 `SideWinRate scope=mirror` 두 줄. 「처음 벌어지는 시점」은 클로드가 읽습니다 — 뮤즈가 적고 싶으면 「관찰」로 표시하고 어느 줄 어느 값을 보고 그렇게 봤는지 적습니다.

### M3 — (선택) 교차 96경기 새 시드로 한 번 더 (표본 확대)

**왜:** 종족 승률의 오차 범위가 아직 넓습니다(기준선 종족당 64경기 → 95% 구간 폭 약 ±12%p). 새 시드로 같은 규모를 한 번 더 재 두면, 나중에 기준선과 합쳐 구간을 좁히는 재료가 됩니다. 합칠지 · 어떻게 합칠지는 클로드와 사용자가 정합니다.

- **M1 · M2 를 마치고 시간이 남을 때만** 합니다.

| 결과 이름(제안) | 인자 | 예상 소요(추정) |
|---|---|---|
| `m3-cross96-s2000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200` | 약 1시간 23분 |

- 예상 소요 근거: 기준선 교차 96경기 8배속 `wallSec=4969`. 시드는 2000~2015 로 기준선(1000~1015)과 겹치지 않습니다(규칙: seedBase + 컨셉조합번호 0~7 × 2 + 반복 0~1).
- Unity 로그가 가장 큰 실행입니다(기준선 같은 규모 약 600MB — 전달값). 시작 전에 디스크를 확인합니다.

---

## 4. 실패했을 때 — 고치지 말고 보고

**실패로 보는 것:**

- Unity 종료 코드가 0 이 아님. 코드 기준으로 하네스는 모든 경기가 오류 없이 끝나면 0, 오류(`Error`) 경기나 하네스 오류가 있으면 1, 실행 전체 제한 시간 초과 · 경기 목록 없음이면 2 로 종료합니다.
- summary 의 `Matches completed` 가 N/N 이 아님, 또는 summary 가 없음.
- Unity 로그에 `[Balancing] HARNESS ERROR`, `[Balancing] WATCHDOG TIMEOUT`, `[Balancing] Compare failed`, `error CS`(컴파일 오류)가 있음.
- 경기 결과에 `Timeout` · `Error`(경기 1판 실제 시간 초과 · 오류)가 섞임 — 이건 실행은 계속되지만 보고에 개수를 적습니다.
- 8배속 실행의 `effectiveScale` 이 8 에서 크게 벗어남(예: 6 미만) — 실패라기보다 조건 차이라 실행은 계속하되 보고에 적습니다.

**할 것:** 그 실행을 다시 돌리거나 인자를 바꿔 우회하지 말고, 아래를 보고합니다.

- 실행 명령 전문, 종료 코드, 시작 · 끝 시각
- 위 오류 줄과 그 앞뒤 20줄 정도(로그 전문은 너무 크므로 발췌)
- 그때까지 생긴 결과 파일(`jsonl` 은 끊겨도 끝난 경기까지 남습니다)
- 실패가 컴파일 단계라면 첫 번째 `error CS` 전문

같은 실패가 1회성인지(예: 다른 프로그램과 겹침) 판단이 서면 이유와 함께 「재실행해도 되는지」를 사용자에게 묻습니다. 스스로 재실행을 결정하지 않습니다.

---

## 5. 뮤즈가 정하지 않는 결정 (Plan 10-2 미결)

아래는 사용자가 정할 항목입니다. 측정 결과를 보고 「이렇게 정하면 좋겠다」는 의견은 적어도 되지만, 결정처럼 쓰거나 그 결정에 맞춰 인자를 바꾸지 않습니다.

| ID | 결정할 것 | 뮤즈 측정과의 관계 |
|---|---|---|
| D-1 | 「역전」의 정의와 기준값(X칸 · Z%p · T초) | summary 의 `ReversalCandidate def=A/AHalf/B/C/D` 줄은 **후보일 뿐 「역전율」이 아닙니다.** 기준값 인자를 바꾸지 않습니다 |
| D-2 | 승률 목표 폭 ↔ 표본 크기, 무승부 · Timeout 처리 | summary 는 무승부 등을 분모에서 빼는 기본안으로 계산합니다. M3 을 몇 번 더 돌릴지도 D-2 이후 |
| D-5 | 싱글 AI 에 들어간 골드 예약 로직 처리 | 측정과 무관 — 코드를 건드리지 않습니다 |
| D-8 | Red 편향 「해소」 판정 기준 | M2 는 시점을 좁히는 측정이고 해소 판정이 아닙니다 |
| D-9 | 경기 길이 목표의 기준 숫자 | 길이 구간 인자는 기본값(목표 420~540초) 그대로 |
| D-10 | 진단 로그를 하네스 측정 때만 켤지, 존속 값 | 이번 측정에 진단 로그는 없습니다 |

---

## 6. 보고 방식

### 6-1. 보고서 위치

- 지난번처럼 main 쪽 `Assets/_Project/Docs/_Tasks/<보고 날짜 yyyy-MM-dd>/<보고 시각 HH_MM>_muse-balancing-report/` 폴더를 만들고, 보고서 본문은 `Testcase.md` 에 씁니다(시각은 폴더 만들 때의 현재 시각 — WORKFLOW 「폴더 구조」).
- 같은 폴더에 각 실행의 `-summary.txt` · `.csv` · `.json` · `.jsonl` 과 비교 `-compare.txt` 를 넣습니다. **Unity 원시 로그(`.log`)는 넣지 않습니다**(너무 큽니다). 로그는 goro 에 남겨 두고 보고서에 위치만 적습니다.
- 커밋 · 푸시 · main 병합은 git 변경이므로 **사용자 지시를 따릅니다.** 지시 전에는 파일만 만들어 둡니다.

### 6-2. 보고서에 들어갈 것

1. **실행 환경:** goro, Unity 버전, worktree 경로, `git rev-parse HEAD` 결과(실행 전 · 후), 실행 시작 시점 D 드라이브 여유, 다른 무거운 작업과 겹쳤는지.
2. **실행 목록(2-4 형식):** 실행마다 정확한 인자 전문, 시드 범위, 배속, 시작 · 끝(UTC), 종료 코드, `wallSec`, summary 의 `Matches completed` · `RunTime …` · `FrameStats …` 줄.
3. **M1 표(3절 M1 「보고할 것」):** 비교 1 · 비교 2 각각 A/B 나란히, 칸마다 키 이름 표시.
4. **M2 원문:** M2-a · M2-b 의 `SideGap t=10 … t=120` 줄과 `SideWinRate scope=mirror` 줄.
5. **M3(돌렸다면):** `RaceWinRate` 3줄, `SideWinRate scope=all` 2줄, `DurationDist scope=all` · `DurationTarget scope=all` · `EndReasonShare` 줄, `ConceptWinRate` 12줄.
6. **판정 칸:** 모든 항목 「클로드 판정 대기」. 관찰을 적으면 「관찰」 표시 + 근거 줄.
7. **어떻게 셌는지:** summary 줄을 옮긴 숫자는 「하네스 계산값(파일 · 키 이름)」으로 표시합니다. 뮤즈가 직접 다시 센 숫자가 있으면 사용한 파일 · 명령 · 필터를 함께 적습니다.
8. **Unity 가 스스로 바꾼 파일 목록**(`git status` 결과) — 커밋하지 않고 목록만.
9. 실패 · 이상(4절)과 하지 못한 항목(예: 「M3 시간 부족으로 미실행」).

---

## 7. 참고 — 기준선 결과 요약 (r9 수치, 8배속, 클라우드)

M1 ~ M3 결과를 볼 때 비교 대상입니다. 모두 기준 커밋의 `results-baseline/` 파일에서 직접 옮겼습니다. 「이 값과 같아야 한다」는 기댓값이 **아닙니다**.

실행 조건(`runs.txt`):
- 미러 36경기 `base-mirror36`: `-balancingPreset mirror -balancingPerCombo 12 -balancingSeedBase 1000 -balancingTimeScale 8 -balancingSideGapTimes 30,60,120 -balancingWatchdogSec 43200`, rc=0, `wallSec=2258`
- 교차 96경기 `base-cross96`: `-balancingPreset cross -balancingPerCombo 2 -balancingTimeScale 8 -balancingSeedBase 1000 -balancingWatchdogSec 43200`, rc=0, `wallSec=4969`

| 항목 | 값 | 출처(파일 · 줄) |
|---|---|---|
| 교차 종족 승률 — 초월 | 39/64 = 61% (95% 구간 49~72%) | `base-cross96-summary.txt` `RaceWinRate race=Transcendence` (rate 0.6094, ci95 0.4869~0.7194) |
| 교차 종족 승률 — 휴먼 | 26/64 = 41% (29~53%) | 같은 파일 `RaceWinRate race=Human` (0.4063, 0.2946~0.5286) |
| 교차 종족 승률 — 정령 | 31/64 = 48% (37~60%) | 같은 파일 `RaceWinRate race=Spirit` (0.4844, 0.3663~0.6042) |
| Red 승률 — 미러 | 21/36 = 58% (42~73%, 50% 포함) | `base-mirror36-summary.txt` `SideWinRate scope=mirror side=Red` (0.5833, 0.4220~0.7286) |
| Red 승률 — 교차 | 53/96 = 55% (45~65%, 50% 포함) | `base-cross96-summary.txt` `SideWinRate scope=all side=Red` (0.5521, 0.4525~0.6476) |
| 미러 진영 격차(60초) | 평균 Red−Blue +2.389칸, sd 5.222, Red 우세 31 · Blue 우세 5 · 동률 0 (n=36) | `base-mirror36-summary.txt` `SideGap t=60` |
| 교차 경기 길이 — 5분(300초) 미만 | 42/96 = 44% | `base-cross96-summary.txt` `DurationDist scope=all` `lt300=42` |
| 교차 경기 길이 — 목표 7~9분(420~540초) | 13/96 = 14% | 같은 파일 `DurationTarget scope=all` (ratio 0.1354) |
| 교차 경기 길이 — 10분(600초) 이상 | 24/96 = 25% | 같은 파일 `DurationDist scope=all` `ge600=24` |
| 교차 — 12분 강제 판정으로 끝난 경기 | 20/96 = 21% | 같은 파일 `EndReasonShare reason=ForcedTiles` (ratio 0.2083) |
| 컨셉 극단값 | 휴먼-원거리(Human-RangedFire) 0/16 · 휴먼-공성(Human-SiegeTech) 15/16 · 정령-타워엘리트(Spirit-TowerElite) 14/16 | 같은 파일 `ConceptWinRate` 해당 줄 |
| 실효 배속 | 미러 8.001 · 교차 8.002 | 두 summary `RunTime … effectiveScale=` |

- 주의: 「10분 이상 25%」와 「12분 강제 판정 21%」는 다른 값입니다. 10분 이상에는 성 파괴로 600초 넘어서 끝난 4경기가 포함됩니다(`DurationDist scope=Castle` `ge600=4`).
- 퍼센트는 summary 의 비율을 반올림한 것입니다. 승률 분모는 승부가 난 경기만(무승부 · Timeout · Error 제외 — 기준선은 제외 경기 0).

---

## 8. 이 문서가 확인한 것 · 확인하지 못한 것

**작성자가 직접 확인한 것:**
- 기준 커밋 full sha(`git rev-parse 65bcd978`)와 원격 추적 참조가 같은 커밋을 가리킴.
- 하네스 진입점 `Hexiege.Tests.BalancingHarnessEntry.Run`, 비교 진입점 `Hexiege.Tests.BalancingHarnessCompare.Run`, 2-2 · 2-3 의 인자 이름과 기본값, 결과 폴더(`Logs`) · 파일 이름, 스스로 종료하는 코드(`EditorApplication.Exit`), 감시 제한 기본 7200초, 경기 1판 자동 제한식 — 모두 기준 커밋의 두 코드 파일에서.
- 7절의 기준선 수치와 M1 예상 소요 근거(시드 1000~1003 12경기 합) — 기준 커밋의 결과 파일에서.

**(미확인)으로 남긴 것:**
1. goro 에서의 실제 소요 시간 · 실효 배속(3절 시간은 모두 클라우드 실측 환산).
2. goro 의 Unity.exe 경로(지난 보고에 경로가 적혀 있지 않음).
3. 샘플 간격 10초가 실행 시간에 주는 영향(M2).
4. Unity 로그 크기 약 600MB(교차 96)는 메인 세션 전달값이며 이 문서에서 재확인하지 않음. 미러 실행의 로그 크기 기록은 없음.
5. Compare 실행 소요(이 PC 에서 잰 적 없음).
6. `Hexiege-balancing` 폴더의 현재 상태(그래서 쓰지 않음).
