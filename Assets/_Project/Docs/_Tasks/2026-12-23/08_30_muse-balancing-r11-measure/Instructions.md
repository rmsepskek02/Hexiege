# 뮤즈용 지시문 — 밸런싱 r11(토끼 공격력 65) 측정

> **실행하지 않아도 됩니다(2026-12-23).** 이 측정은 클로드가 직접 마쳤습니다 — [r11 결과 보고](../11_35_balancing-r11-result/Testcase.md). 아래 지시문은 기록으로 남깁니다.

## 이 문서는 무엇인가 (먼저 읽어 주세요)

지난번 뮤즈가 잰 자료([r10 보고](../00_16_muse-balancing-r10-report/Testcase.md))로 보니, 토끼(RabbitTrickster) 공격력을 70에서 60으로 낮추자 초월 종족의 승률이 56.7%에서 44.5%로 내려갔습니다. 목표(45~55%)보다 조금 낮아서 **가운데 값인 65로 바꿔 다시 잽니다.** 바꾼 것은 이 숫자 하나입니다. 이유는 [Research](../08_30_balancing-r11-rabbit-attack-65/Research.md), 판정 기준은 [Plan](../08_30_balancing-r11-rabbit-attack-65/Plan.md) 3절에 있습니다.

이번에는 **게임 버전(커밋)이 하나뿐**이라 지난번보다 간단합니다. 새로 재는 것은 65뿐이고, 70과 60은 저장소에 있는 지난 결과 파일과 비교만 합니다.

- **뮤즈가 하는 것:** 3절의 측정 2개(192경기, 약 3.5시간)와 비교 4개를 정해진 인자 그대로 실행하고, 결과 파일 · 실행 조건 · 지정된 줄의 원문을 보고합니다.
- **뮤즈가 하지 않는 것:**
  - **판단 · 수치 결정.** 「65 가 좋다/나쁘다」는 클로드가 판정하고 사용자가 정합니다. 판정 칸은 「클로드 판정 대기」로 둡니다.
  - **사람이 직접 하는 실기 플레이.**
  - **코드 · 에셋 · 설정 수정.** 토끼 공격력도 손으로 고치지 않습니다. 이상하면 **고치지 말고 그대로 보고**해 주세요(4절).
- 읽는 사람: 뮤즈 — 이 프로젝트의 이전 대화를 모르는 작업자. [r10 지시문](../../2026-12-22/17_36_muse-balancing-r10-measure/Instructions.md)과 구조 · 규칙이 같고, 바뀐 것은 커밋 1개 · 측정 2개 · 비교 4개 · PC 부하 줄이기(1-5)입니다.
- 실행 환경(지난 보고 기준): goro PC, Windows, Unity 6000.3.5f2 배치 모드, SSH 무화면.
- 작성: 2026-12-23(document-manager). 확인하지 못한 것은 **(미확인)**, 지난 실측으로 환산한 것은 **(추정)** 으로 표시했습니다.

---

## 0. 뮤즈가 지킬 것

1. **파일을 고치지 않습니다.** 코드 · 씬 · 프리팹 · `Resources/Config/*.asset` · ProjectSettings 를 수정하거나 새 스크립트를 worktree 에 만들지 않습니다. Unity 가 스스로 바꾸는 파일은 그대로 두고 보고에 적습니다.
2. **실패하면 고치지 말고 멈춰서 보고합니다.** 4절 「실패로 보는 것」에 해당하면 다음 항목으로 넘어가지 않습니다.
3. **git 변경 명령(fetch · checkout · 커밋 · 푸시)은 사용자 승인을 받은 뒤에만** 실행합니다. 커밋 전환 1번과 보고 푸시 1번을 한꺼번에 보여 주고 승인받아도 됩니다. 읽기(`status` · `log` · `rev-parse` · `diff` · `show`)는 자유롭게 써도 됩니다.
4. **강제 명령을 쓰지 않습니다.** `checkout -f` · `reset --hard` · `clean` · `stash` · `push --force` 를 쓰지 말고 막히면 보고합니다. 특히 `clean` 은 `Logs\` 의 결과 파일까지 지울 수 있습니다.
5. **남의 프로그램을 스스로 끄지 않습니다.** 측정을 느리게 할 프로그램이 떠 있으면 사용자에게 꺼 달라고 요청합니다(1-5).
6. **판정하지 않습니다.** 눈에 띄는 차이는 「관찰」이라고 표시하고, 어떻게 셌는지 함께 적습니다.
7. **숫자만 남기지 않습니다.** 모든 숫자에 어느 실행의 어느 파일, 어느 줄(키 이름)에서 왔는지 붙입니다.
8. **근거와 추정을 구분합니다.** 직접 확인하지 못한 것은 「(미확인)」, 짐작은 「(추정)」을 붙입니다.

---

## 1. 준비

### 1-1. 기준 커밋 1개

| 이름 | 커밋 | 토끼 공격력 | 재는 것 |
|---|---|---|---|
| **r11** | `a395824e457436fd0bba84137ac4fcfd963db62a` | **65** | `r11-cross96-s2000` · `r11-cross96-s6000` |

- 커밋 칸이 꺾쇠 표시 그대로이면 아직 준비되지 않은 것입니다. 40자리 커밋이 적힌 지시문을 받은 뒤 시작합니다.
- fetch 뒤 커밋이 있는지 `git -C <worktree> rev-parse --verify a395824e457436fd0bba84137ac4fcfd963db62a^{commit}` 로 확인합니다.
- **지난번에 잰 60 커밋과의 차이가 토끼 공격력 한 줄뿐인지 확인**합니다(읽기만). 문서와 `.claude` 를 뺀 차이를 봅니다.

```
git -C <worktree> diff --stat bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 a395824e457436fd0bba84137ac4fcfd963db62a -- . ":(exclude)Assets/_Project/Docs" ":(exclude).claude"
```

  - `Assets/_Project/Resources/Config/UnitStatsConfig.asset` 한 파일, 한 줄 추가 · 한 줄 삭제(60 → 65)여야 합니다. 다른 파일이 나오면 측정하지 말고 보고합니다.

### 1-2. goro 작업 폴더

| 폴더 | 쓰는가 | 이유 |
|---|---|---|
| `D:\Projects\Hexiege\Hexiege-bal-1221` | **여기서 실행**(지난 측정 폴더 재사용) | `Library\` 가 있어 첫 임포트가 짧다(추정) |
| `D:\Projects\Hexiege\Hexiege` · `Hexiege-main` · `Hexiege-qa-1221` · `Hexiege-balancing` | **건드리지 않음** | 사용자 작업 · 빌드 · 다른 테스트 폴더 |

- 새 worktree 는 만들지 않습니다. **측정은 하나씩 차례로** 돌립니다. 같은 worktree 에 Unity 를 두 개 띄울 수 없습니다.

### 1-3. 커밋을 바꾸는 방법 (한 번 — 사용자 승인 후)

1. 이 worktree 를 쓰는 Unity 가 **완전히 끝났는지** 확인합니다.
2. `git -C <worktree> status --short` 결과를 기록합니다.
3. 전환합니다.

```
git -C <worktree> fetch origin
git -C <worktree> checkout --detach a395824e457436fd0bba84137ac4fcfd963db62a
```

4. Unity 가 바꿔 둔 파일이나 남아 있는 보고 파일 때문에 전환이 거부되면 **강제로 넘기지 말고** 거부 문구와 파일 목록을 보고합니다.
5. 전환 뒤 1-4 확인을 합니다.

- 🔴 **`<worktree>\Logs\` 와 `Library\` 를 지우지 않습니다.** 결과 파일은 `Logs\` 에만 생기고 git 이 추적하지 않습니다.
- 각 실행이 끝나면 결과 파일 4개를 worktree 바깥(예: `D:\Projects\Hexiege\bal-logs\r11\`)에 복사해 두면 안전합니다.
- **같은 결과 이름으로 다시 실행하면 앞 결과가 시작하자마자 비워집니다.** 지난번 이름(`r10…`)과 겹치지 않게 합니다.

### 1-4. 🔴 지금 65를 재고 있는지 확인

**(가) 커밋과 파일 값 — 두 측정 모두, 실행 직전과 직후에 기록합니다.**

```
git -C <worktree> rev-parse HEAD
Select-String -Path <worktree>\Assets\_Project\Resources\Config\UnitStatsConfig.asset -Pattern 'unitType: 25$' -Context 0,2
```

- 두 번째 명령은 `unitType: 25`(토끼) · `maxHp: 250` · `attackPower: …` 세 줄을 보여 줍니다. **65 여야 합니다.** 다르면 시작하지 않습니다.

**(나) Unity 가 에셋을 다시 읽었는지 — 첫 실행(`r11-cross96-s2000`)에서 확인합니다.**

Unity 는 `Library\` 에 변환해 둔 사본을 씁니다. 파일은 65 인데 사본이 60 일 수 있으므로 따로 봅니다. 실행을 시작하고 몇 분 뒤 Unity 로그에서 찾습니다.

```
Select-String -Path "<로그 경로>\r11-cross96-s2000.log" -Pattern 'Start importing Assets/_Project/Resources/Config/UnitStatsConfig.asset'
```

- **1줄 이상 나와야 합니다.** 지난번 r10 첫 실행에서는 로그 388행에 이 줄이 있었고 첫 `[Balancing]` 줄은 458행이었습니다.
- 이 줄이 첫 `[Balancing]` 줄보다 **앞에** 있는지 확인해 줄 번호와 함께 보고합니다.
- **경기가 시작됐는데 이 줄이 없으면 「Unity 가 새 값을 읽었는지 확인 불가」입니다.** 그 실행을 결과로 쓰지 말고 로그 앞부분과 함께 보고합니다. `Library\` 삭제나 재임포트를 스스로 하지 않습니다.
- 두 번째 실행(`r11-cross96-s6000`)은 이미 읽은 뒤라 이 줄이 없어도 정상입니다. 나왔는지만 적습니다.

### 1-5. 🔴 PC 를 되도록 비워 두고 잽니다

지난번에는 `Hexiege-main` GUI 에디터가 측정 내내 떠 있었고, 한 경기가 너무 느려져 제한 시간에 걸려 끊겼습니다(Timeout 1건). 원인은 PC 부하로 보입니다(추정).

- **시작 전에** 떠 있는 Unity 에디터와 다른 무거운 작업(빌드 · 게임 · 영상 처리 등)을 확인해 목록을 적습니다.
- 떠 있으면 **스스로 끄지 말고 사용자에게 꺼 달라고 요청**합니다. 저장하지 않은 작업이 있을 수 있습니다.
- 사용자가 켜 둔 채로 진행하라고 하면 그대로 재고, 무엇이 떠 있었는지 보고에 적습니다. 답이 없으면 기다립니다.
- work 브랜치의 두 대 테스트(`Hexiege-qa-1221`)는 **사용자 결정으로 보류 중**입니다. 시작하지 않습니다.

### 1-6. 디스크

- 지난 측정이 끝날 때 D 드라이브 여유는 약 91GB 였습니다. 시작 전에 다시 확인해 적습니다. 여유가 **10GB 아래**이면 시작하지 말고 사용자에게 알립니다. 파일을 스스로 지우지 않습니다.

---

## 2. 실행 방법

### 2-1. 측정 명령 (Windows)

```
"<Unity 6000.3.5f2 의 Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut <결과 이름> <측정 인자> -logFile "<로그 경로>\<결과 이름>.log"
```

- 🔴 **`-quit` 를 붙이지 않습니다.** 하네스가 경기를 모두 돌린 뒤 스스로 Unity 를 종료합니다.
- 🔴 **SSH 세션과 분리해서 실행합니다**(지난번처럼 WMI 분리 실행). 실행용 스크립트와 로그는 worktree 바깥에 둡니다.
- 결과는 `<worktree>\Logs\` 에 생깁니다: `<결과 이름>.jsonl` · `.csv` · `.json` · `-summary.txt`.

### 2-2. 비교 명령 (Compare)

```
"<Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA <A> -balancingCompareB <B> -balancingOut <비교 이름> -logFile "<로그 경로>\<비교 이름>.log"
```

- **`-balancingOut` 을 꼭 붙입니다.** 생략하면 네 비교가 서로 덮어씁니다. `-quit` 와 `-balancingSideGapTimes` 는 붙이지 않습니다.
- 입력 규칙: `.jsonl` 로 끝나는 **절대 경로**는 그대로 읽고(지난번 `cmp-r10-s2000` 의 A 로 실제 동작), 그 밖에는 `<worktree>\Logs\<값>.jsonl` 을 읽습니다.
- 결과: `<worktree>\Logs\<비교 이름>-compare.txt`. 맨 아래 `Agreement` 줄이 `matched=96 onlyInA=0 onlyInB=0` 이어야 합니다.

### 2-3. 실행마다 기록할 것 (`runs.txt`)

```
[<결과 이름>] before HEAD=<sha> rabbitAttack=<65> freeDiskGB=<값>
[<결과 이름>] start <UTC 시각> method=<진입점> args=<넘긴 인자 전부, 순서 그대로>
[<결과 이름>] end <UTC 시각> rc=<Unity 종료 코드> wallSec=<실제 걸린 초>
[<결과 이름>] after HEAD=<sha> rabbitAttack=<65> importLine=<UnitStatsConfig 임포트 줄 개수>
```

끝날 때마다 summary 의 `Matches completed 96/96`, `RunTime … effectiveScale=`(8 근처), Unity 로그의 `[Balancing] Finished exitCode=0 records=96` 을 확인합니다.

---

## 3. 측정 항목 (이 순서대로)

인자는 지난 `r10post-cross96-s2000` · `r10post-cross96-s6000` 과 같고 **결과 이름만 다릅니다.**

| 순서 | 결과 이름 | 인자 | 예상 소요(추정) |
|---|---|---|---|
| 0 | (전환) `a395824e457436fd0bba84137ac4fcfd963db62a` 로 | 1-3 · 1-4 (가) · 1-5 | — |
| **1** | `r11-cross96-s2000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200` — 시작 뒤 1-4 (나) 확인 | 약 1.6시간 |
| **2** | `r11-cross96-s6000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 6000 -balancingTimeScale 8 -balancingWatchdogSec 43200` | 약 1.9시간 |

**비교 4개** — A 는 저장소에 커밋된 지난 결과 파일의 절대 경로, B 는 이번 결과 이름입니다. 각각 1 ~ 4분 걸립니다(지난번 60초 · 240초).

| 순서 | 비교 이름 | A 의 공격력 | A | B |
|---|---|---|---|---|
| **3** | `cmp-r11-s2000-vs70` | 70 | `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\15_40_muse-balancing-remeasure-report\rf-cross96-s2000.jsonl` | `r11-cross96-s2000` |
| **4** | `cmp-r11-s2000-vs60` | 60 | `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-23\00_16_muse-balancing-r10-report\r10post-cross96-s2000.jsonl` | `r11-cross96-s2000` |
| **5** | `cmp-r11-s6000-vs70` | 70 | `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-23\00_16_muse-balancing-r10-report\r10pre-cross96-s6000.jsonl` | `r11-cross96-s6000` |
| **6** | `cmp-r11-s6000-vs60` | 60 | `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-23\00_16_muse-balancing-r10-report\r10post-cross96-s6000.jsonl` | `r11-cross96-s6000` |

- 예상 소요 근거: 지난 `r10post` 두 실행의 `wallSec` 5853 + 6724초 = 약 3.5시간. 전환 뒤 임포트와 비교 시간은 빠져 있습니다.
- **측정 2개와 비교 4개가 모두 필수입니다.** 시간이 끊기면 끝난 것까지 보고하고 나머지는 이어서 합니다.
- 비교 전에 A 파일 4개가 있는지 확인하고, 없으면 보고합니다. 5번(70, 시드 6000)의 A 에는 지난번 Timeout 1건이 들어 있습니다.
- `Agreement` 의 승자 일치율은 공격력이 다른 게임 사이의 값이고, 같은 코드끼리도 승자가 바뀝니다. 숫자만 옮기고 해석하지 않습니다.

---

## 4. 실패했을 때 — 고치지 말고 보고

**실패로 보는 것:**

- HEAD 가 `a395824e457436fd0bba84137ac4fcfd963db62a` 와 다름, 또는 토끼 공격력이 65 가 아님(실행 전 · 후 어느 쪽이든).
- 1-1 의 차이에 `UnitStatsConfig.asset` 한 줄 말고 다른 것이 있음.
- 첫 실행에서 임포트 줄이 없음(1-4 (나)). 커밋 전환이 거부됨.
- Unity 종료 코드가 0 이 아님. summary 가 없거나 `Matches completed` 가 `96/96` 이 아님.
- Unity 로그에 `[Balancing] HARNESS ERROR`, `[Balancing] WATCHDOG TIMEOUT`, `[Balancing] Compare failed`, `error CS` 가 있음.

**계속하되 보고에 적는 것:**

- **경기 결과의 `Timeout` · `Error`** — 개수만이 아니라 그 경기의 `matchKey` 와 `durationGameSec` · `durationRealSec` · `frames` · `avgDeltaTime` 을 `.jsonl` 에서 옮깁니다(예: 지난번 `Transcendence-Human-s6001-b0-r0#1`). 그 시각에 PC 에서 다른 작업이 돌았는지도 적습니다.
- `effectiveScale` 이 6 미만, `Agreement` 의 `onlyInA` · `onlyInB` 가 0 이 아님.

**할 것:** 인자를 바꿔 우회하지 말고 실행 명령 전문, 종료 코드, 시작 · 끝 시각, 오류 줄과 앞뒤 20줄, 그때까지 생긴 결과 파일을 보고합니다. 재실행은 이유와 함께 사용자에게 묻고, 재실행 전에 결과 파일을 바깥에 복사합니다.

---

## 5. 뮤즈가 정하지 않는 결정

| 항목 | 상태 |
|---|---|
| 65 유지 · 추가 측정 | 기준은 [Plan](../08_30_balancing-r11-rabbit-attack-65/Plan.md) 3절에 고정. 판정은 클로드, 채택은 사용자 |
| 승률 목표 · 경기 길이 목표 | 정해짐([상위 Plan](../../2026-12-21/04_35_balancing-measurement-improvement/Plan.md) 4절). 인자와 무관 |
| 다음 조정 후보(여우 공격력 · 경기 길이) | 미결정. 이번 측정과 무관 |
| work 브랜치 두 대 테스트 | 사용자 결정으로 보류 |

---

## 6. 보고 방식

### 6-1. 보고서 위치와 올리는 곳

- `Assets/_Project/Docs/_Tasks/<보고 날짜 yyyy-MM-dd>/<보고 시각 HH_MM>_muse-balancing-r11-report/` 폴더를 만들고 본문은 `Testcase.md` 에 씁니다. **날짜 폴더 안에** 넣습니다 — 지난번에는 `2026-12-23-00_16_…` 처럼 한 폴더로 만들어져 다시 옮겼습니다.
- 같은 폴더에 측정 2개의 `-summary.txt` · `.csv` · `.json` · `.jsonl`, 비교 4개의 `-compare.txt`, `runs.txt` 를 넣습니다. **Unity 원시 로그(`.log`)는 넣지 않고** goro 의 위치만 적습니다.
- 보고 폴더는 측정과 비교가 **모두 끝난 뒤** 만듭니다.
- **`claude/balancing-measurement` 브랜치에만 커밋 · 푸시합니다. `main` 에는 올리지 않습니다.** 보고 폴더의 파일만 커밋합니다(Unity 가 바꾼 파일은 넣지 않음).
- 측정한 `a395824e457436fd0bba84137ac4fcfd963db62a` 뒤에 브랜치가 더 나아가 있을 수 있습니다. 푸시 전에 fetch 해서 최신 `origin/claude/balancing-measurement` 위에 보고 커밋을 만듭니다. 푸시가 거부되면 강제하지 말고 보고합니다.

### 6-2. 🔴 보고서는 UTF-8 로 저장하고, 저장한 뒤 한글을 확인합니다

보고서 한글이 `?` 로 깨져 다시 고친 일이 두 번 있었습니다.

1. **UTF-8 로 저장합니다.** Windows PowerShell 5.1 의 `Set-Content` · `Add-Content` 에는 `-Encoding utf8` 을 **꼭 붙입니다.**
2. **다시 읽어 확인합니다.** `Get-Content -Encoding UTF8 <Testcase.md> -TotalCount 10` 으로 한글이 제대로 보이는지 봅니다.
3. **물음표 깨짐을 찾습니다.** `Select-String -Path <Testcase.md> -Pattern '\?\?'` 결과가 비어 있어야 합니다. 나온 줄은 원래 물음표인지 깨진 글자인지 확인합니다.
4. 커밋 전에 `git diff --cached` 로 한글을 한 번 더 봅니다.
5. 2 · 3 의 결과를 보고서에 한 줄로 적습니다.

### 6-3. 보고서에 들어갈 것

1. **실행 환경:** goro, Unity 버전, worktree 경로, D 드라이브 여유, 분리 실행 방법, 1-5 의 확인 결과(떠 있던 프로그램, 사용자에게 요청한 것과 답), 6-2 확인 결과.
2. **커밋 · 값 확인표:** 측정마다 실행 전 · 후 HEAD 와 토끼 공격력, 1-1 의 `diff --stat` 원문, 1-4 (나) 임포트 줄 원문과 줄 번호.
3. **실행 목록:** `runs.txt` 원문.
4. **측정 2개 각각의 summary 원문 줄:** `Matches completed` · `RaceWinRate` 3줄 · `PairWinRate` 3줄 · `ConceptWinRate` 12줄 · `SideWinRate scope=all` 2줄 · `DurationDist scope=all` · `DurationQuantiles scope=all` · `EndReasonShare` 전부 · `RunTime` · `FrameStats`. 무승부 줄이 없으면 「줄 없음 = 0건」.
5. **비교 4개:** `Agreement` 줄 전체.
6. **Timeout · Error:** 0건이면 0건, 있으면 4절의 항목.
7. **판정 칸:** 모두 「클로드 판정 대기」. 두 시드 합산과 맵별 비교는 클로드가 합니다.
8. **Unity 가 스스로 바꾼 파일 목록**(`git status` 결과) — 커밋하지 않고 목록만.
9. 실패 · 이상과 하지 못한 항목.

---

## 7. 참고 — 지난 값

[r10 Plan](../../2026-12-22/17_36_balancing-r10-rabbit-attack/Plan.md) 9절에서 옮겼습니다. **「이 값과 같아야 한다 · 달라야 한다」는 기댓값이 아닙니다.**

| 초월 승률 | 토끼 70 | 토끼 60 |
|---|---|---|
| 시드 2000 | 45/64 | 36/64 |
| 시드 6000 | 27/63 (Timeout 1) | 21/64 |
| 합산 | 72/127 = 56.7% | 57/128 = 44.5% |

---

## 8. 이 문서가 확인한 것 · 확인하지 못한 것

**작성자가 직접 확인한 것:**
- 지난 인자 · 소요 시간 · 임포트 줄 번호 · 디스크 여유(r10 보고 `Testcase.md` · `runs.txt`).
- 비교 A 파일 4개가 저장소에 있는 것, 절대 경로 `.jsonl` 을 읽는 하네스 코드(`BalancingHarnessStats.cs`)와 지난 실행의 종료 코드 0.
- `bf4f2117` 뒤로 작성 시점 HEAD(`3b7688e9`)까지 문서 · `.claude` 밖 변경이 없는 것.

**(미확인)으로 남긴 것:**
1. 토끼 값을 65로 바꾼 커밋 자체 — 이 문서를 쓸 때는 아직 없었습니다. 1-1 · 1-4 가 그 확인입니다.
2. `Hexiege-bal-1221` 의 지금 상태(HEAD · 바뀐 파일)와 D 드라이브 현재 여유.
3. `Hexiege-main` GUI 에디터가 지금도 떠 있는지.
4. goro 의 Unity.exe 경로.
