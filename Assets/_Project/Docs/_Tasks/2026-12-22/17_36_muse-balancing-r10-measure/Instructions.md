# 뮤즈용 지시문 — 밸런싱 r10(토끼 공격력 70 → 60) 전후 측정

## 이 문서는 무엇인가 (먼저 읽어 주세요)

지난번 뮤즈가 잰 교차 96경기([지난 보고](../15_40_muse-balancing-remeasure-report/Testcase.md))에서 초월 종족이 64판 중 45판(70.3%)을 이겼습니다. 그래서 초월이 가장 많이 만드는 유닛인 **토끼(RabbitTrickster)의 공격력을 70에서 60으로 낮췄습니다.** 바꾼 것은 이 숫자 하나입니다. 이유는 [Research](../17_36_balancing-r10-rabbit-attack/Research.md), 판정 기준은 [Plan](../17_36_balancing-r10-rabbit-attack/Plan.md) 3절에 있습니다.

이 문서는 **바꾸기 전과 바꾼 후를 같은 조건으로 재서 비교할 재료**를 뮤즈에게 맡기는 지시문입니다. 이번에는 **게임 버전(커밋) 두 개를 차례로** 씁니다. 그래서 「지금 어느 버전을 재고 있는지」를 실행마다 확인하는 것이 가장 중요합니다. 버전을 바꿨는데 Unity 가 예전 숫자를 쓰고 있으면 측정 전체가 쓸모없어집니다.

- **뮤즈가 하는 것:** 3절의 측정 3개(288경기, 약 4.8시간)와 비교 2개를 정해진 인자 그대로 실행하고, 결과 파일 · 실행 조건 · 지정된 줄의 원문을 보고합니다.
- **뮤즈가 하지 않는 것:**
  - **판단 · 수치 결정.** 「토끼 하향이 효과 있다/없다」, 「유지/되돌림」은 클로드가 판정하고 사용자가 정합니다. 판정 칸은 「클로드 판정 대기」로 둡니다.
  - **사람이 직접 하는 실기 플레이.** 이번 밸런싱 작업 전체에서 하지 않습니다.
  - **코드 · 에셋 · 설정 수정.** 토끼 공격력도 손으로 고치지 않습니다. 값은 커밋을 바꾸는 것으로만 바뀝니다. 이상하면 **고치지 말고 그대로 보고**해 주세요(4절).
- 읽는 사람: 뮤즈 — 이 프로젝트의 이전 대화를 모르는 작업자. 지난 지시문([`11_36_muse-balancing-remeasure-redfix/Instructions.md`](../11_36_muse-balancing-remeasure-redfix/Instructions.md))과 구조 · 규칙이 같고, 바뀐 것은 기준 커밋 2개 · 측정 항목 · 커밋 전환 확인입니다.
- 실행 환경(지난 보고 기준): goro PC, Windows, Unity 6000.3.5f2 배치 모드, SSH 무화면.
- 작성: 2026-12-22(document-manager). 확인하지 못한 것은 **(미확인)**, 지난 실측으로 환산한 것은 **(추정)** 으로 표시했습니다.

---

## 0. 뮤즈가 지킬 것

1. **파일을 고치지 않습니다.** 코드 · 씬 · 프리팹 · `Resources/Config/*.asset` · ProjectSettings 를 수정하거나 새 스크립트를 worktree 에 만들지 않습니다. Unity 가 스스로 바꾸는 파일(예: `Packages/packages-lock.json`, `.meta`)은 그대로 두고 보고에 적습니다.
2. **실패하면 고치지 말고 멈춰서 보고합니다.** 4절 「실패로 보는 것」에 해당하면 다음 항목으로 넘어가지 않습니다.
3. **git 변경 명령(fetch · checkout · worktree 생성 · 커밋 · 브랜치 생성 · 푸시 · 병합)은 사용자 승인을 받은 뒤에만** 실행합니다. 이번에는 커밋 전환이 두 번 있으니 **두 번의 전환 명령을 한꺼번에 보여 주고 승인받아도 됩니다.** 읽기(`status` · `log` · `rev-parse` · `diff` · `show`)는 자유롭게 써도 됩니다.
4. **강제 명령을 쓰지 않습니다.** `checkout -f` · `reset --hard` · `clean` · `stash` 로 막힌 전환을 뚫지 말고 보고합니다. 특히 `clean` 은 `Logs\` 의 결과 파일까지 지울 수 있습니다.
5. **판정하지 않습니다.** 눈에 띄는 차이는 「관찰」이라고 표시하고, 어떻게 셌는지 함께 적습니다.
6. **숫자만 남기지 않습니다.** 모든 숫자에 어느 실행의 어느 파일, 어느 줄(키 이름)에서 왔는지 붙입니다.
7. **근거와 추정을 구분합니다.** 직접 확인하지 못한 것은 「(미확인)」, 짐작은 「(추정)」을 붙입니다.
8. **전투 동기화 두 대 테스트와 동시에 돌리지 않습니다.** 그 테스트(work 브랜치 · `Hexiege-qa-1221` · GUI 에디터 두 클라이언트)가 진행 중이면 끝난 뒤 시작합니다. 서로 PC 성능을 나눠 쓰면 두 결과가 모두 흔들립니다.

---

## 1. 준비

### 1-1. 기준 커밋 2개

| 이름 | 커밋 | 토끼 공격력 | 재는 것 |
|---|---|---|---|
| **조정 전** | `19e2e4a8fa1f82530e7881bbdc1b7d13d269205f` | **70** | `r10pre-cross96-s6000` |
| **조정 후** | `bf4f21179e8758c3c9b5d25b9179a22fb3f6e757` | **60** | `r10post-cross96-s2000` · `r10post-cross96-s6000` |

- 조정 후 커밋 칸이 꺾쇠 표시 그대로이면 아직 준비되지 않은 것입니다. **조정 전 측정은 먼저 해도 되지만**, 조정 후 측정은 40자리 커밋이 적힌 지시문을 받은 뒤 시작합니다.
- fetch 뒤 두 커밋이 모두 있는지 `git -C <worktree> rev-parse --verify <커밋>^{commit}` 로 확인합니다.
- **두 커밋의 차이가 토끼 공격력 한 줄뿐인지 확인**합니다(읽기만). 문서를 뺀 차이를 봅니다.

```
git -C <worktree> diff --stat 19e2e4a8fa1f82530e7881bbdc1b7d13d269205f bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 -- . ":(exclude)Assets/_Project/Docs" ":(exclude).claude"
```

  - `Assets/_Project/Resources/Config/UnitStatsConfig.asset` 한 파일, 한 줄 추가 · 한 줄 삭제여야 합니다. 다른 파일이 나오면 측정하지 말고 보고합니다.
- 시드 2000 의 조정 전 결과는 이미 있습니다(`rf-cross96-s2000`, 커밋 `0014085f`). 그 커밋과 위 조정 전 커밋 사이에는 문서만 바뀌어서(작성자가 `git diff --stat` 로 확인) 다시 재지 않습니다.

### 1-2. goro 작업 폴더

| 폴더 | 쓰는가 | 이유 |
|---|---|---|
| `D:\Projects\Hexiege\Hexiege-bal-1221` | **여기서 실행**(지난 측정 폴더 재사용) | `Library\` 가 있어 첫 임포트가 짧다(추정) |
| `D:\Projects\Hexiege\Hexiege` | **건드리지 않음** | 사용자가 작업 중 |
| `D:\Projects\Hexiege\Hexiege-qa-1221` | **건드리지 않음** | work 브랜치 테스트용 |
| `D:\Projects\Hexiege\Hexiege-main` · `Hexiege-balancing` | **건드리지 않음** | 빌드 폴더 · 상태를 모르는 폴더 |

- 새 worktree 는 만들지 않습니다. 디스크를 아끼고 지난 `Library\` 를 쓰기 위해서입니다.
- **측정은 하나씩 차례로** 돌립니다. 같은 worktree 에 Unity 를 두 개 띄울 수 없습니다. 다른 무거운 작업과 겹쳤으면 보고에 적습니다.

### 1-3. 커밋을 바꾸는 방법 (두 번 — 사용자 승인 후)

1. 이 worktree 를 쓰는 Unity 가 **완전히 끝났는지** 확인합니다.
2. `git -C <worktree> status --short` 결과를 기록합니다.
3. 전환합니다. 첫 번째는 조정 전 커밋, 두 번째는 조정 후 커밋입니다.

```
git -C <worktree> fetch origin
git -C <worktree> checkout --detach 19e2e4a8fa1f82530e7881bbdc1b7d13d269205f
git -C <worktree> checkout --detach bf4f21179e8758c3c9b5d25b9179a22fb3f6e757
```

   (세 줄을 이어서 실행하라는 뜻이 아닙니다. 마지막 줄은 조정 전 측정이 끝난 뒤에 실행합니다.)

4. Unity 가 바꿔 둔 파일 때문에 전환이 거부되면 **강제로 넘기지 말고** 거부 문구와 파일 목록을 보고합니다.
5. 전환 뒤 1-4 확인을 합니다.

- 🔴 **`<worktree>\Logs\` 를 지우지 않습니다.** 결과 파일은 여기에만 생기고 git 이 추적하지 않습니다. 커밋을 바꿔도 그대로 남아야 하며, 비교 2 가 조정 전 결과를 여기서 읽습니다. `Library\` 도 지우지 않습니다.
- 각 실행이 끝나면 결과 파일 4개를 worktree 바깥(예: `D:\Projects\Hexiege\bal-logs\r10\`)에 복사해 두면 안전합니다.
- **같은 결과 이름으로 다시 실행하면 앞 결과가 시작하자마자 비워집니다**(하네스 코드 확인). 이름을 겹치지 않게 합니다.

### 1-4. 🔴 지금 어느 값을 재는지 확인 — 실행마다 앞뒤로

**(가) 커밋과 파일 값 — 세 측정 모두, 실행 직전과 직후에 기록합니다.**

```
git -C <worktree> rev-parse HEAD
Select-String -Path <worktree>\Assets\_Project\Resources\Config\UnitStatsConfig.asset -Pattern 'unitType: 25$' -Context 0,2
```

- 두 번째 명령은 `unitType: 25`(토끼) · `maxHp: 250` · `attackPower: …` 세 줄을 보여 줍니다. **조정 전 실행은 70, 조정 후 실행은 60** 이어야 합니다. 다르면 시작하지 않습니다.

**(나) Unity 가 에셋을 다시 읽었는지 — 조정 후 커밋으로 바꾼 뒤 첫 실행(`r10post-cross96-s2000`)에서 확인합니다.**

Unity 는 에셋을 그대로 쓰지 않고 `Library\` 에 변환해 둔 사본을 씁니다. 파일은 60 인데 사본이 70 일 수 있으므로 따로 봅니다. 실행을 시작하고 몇 분 뒤 Unity 로그에서 찾습니다(실행 중 읽기만 하면 됩니다).

```
Select-String -Path "<로그 경로>\r10post-cross96-s2000.log" -Pattern 'Start importing Assets/_Project/Resources/Config/UnitStatsConfig.asset'
```

- **1줄 이상 나와야 합니다.** 정상 예: `Start importing Assets/_Project/Resources/Config/UnitStatsConfig.asset using Guid(802548ed3a8262149b5e3252a6916407) (NativeFormatImporter) -> …`
- 이 줄이 `[Balancing]` 경기 진행 줄보다 **앞에** 있는지도 확인해 줄 번호와 함께 보고합니다.
- **경기가 시작됐는데 이 줄이 없으면 「Unity 가 새 값을 읽었는지 확인 불가」입니다.** 그 실행을 결과로 쓰지 말고 로그 앞부분과 함께 보고합니다. `Library\` 삭제나 재임포트를 스스로 하지 않습니다.
- 조정 전 측정에서는 이 줄이 없어도 정상입니다(지난 측정 커밋과 값이 같음). 두 번째 조정 후 실행(`r10post-cross96-s6000`)도 이미 읽은 뒤라 없을 수 있습니다. 두 경우 모두 나왔는지만 적습니다.

### 1-5. 디스크

- 지난 측정 **시작 시점** D 드라이브 여유가 약 26.7GB 였습니다. 그 뒤 로그가 더 쌓였으므로 시작 전에 다시 확인해 보고에 적습니다.
- Unity 로그는 교차 96경기 하나에 수백 MB 입니다(전달값 약 600MB — 재확인 안 함). 이번에는 세 번이라 약 2GB 로 봅니다(추정).
- 여유가 **10GB 아래**이면 시작하지 말고 사용자에게 알립니다(이 문서가 넉넉히 잡은 값입니다). 공간을 만들려고 파일을 스스로 지우지 않습니다.

---

## 2. 실행 방법

### 2-1. 측정 명령 (Windows)

```
"<Unity 6000.3.5f2 의 Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut <결과 이름> <측정 인자> -logFile "<로그 경로>\<결과 이름>.log"
```

- 🔴 **`-quit` 를 붙이지 않습니다.** 하네스는 경기를 모두 돌린 뒤 **스스로 Unity 를 종료**합니다. `-quit` 를 붙이면 경기를 시작하기도 전에 닫힙니다.
- 🔴 **SSH 세션과 분리해서 실행합니다.** 지난번 첫 시도는 SSH 세션이 끝나면서 Unity 도 함께 죽었고, WMI 분리 실행으로 다시 시작해 끝까지 돌았습니다. **처음부터 그 방식을 씁니다.** 실행 방식만 다를 뿐 인자는 바꾸지 않습니다. 이를 위한 실행용 스크립트는 worktree 바깥에 둡니다.
- 로그 파일도 **worktree 바깥**(예: `D:\Projects\Hexiege\bal-logs\`)에 둡니다.
- 결과는 `<worktree>\Logs\` 에 생깁니다: `<결과 이름>.jsonl`(경기마다 1줄, 중간에 끊겨도 남음) · `.csv` · `.json` · `-summary.txt`.

### 2-2. 비교 명령 (Compare)

```
"<Unity.exe>" -batchmode -nographics -projectPath "<worktree 경로>" -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA <A> -balancingCompareB <B> -balancingOut <비교 이름> -logFile "<로그 경로>\<비교 이름>.log"
```

- **`-balancingOut` 을 꼭 붙입니다.** 생략하면 이름이 `balancing-compare` 가 되어 두 비교가 서로 덮어씁니다.
- 스스로 종료하므로 `-quit` 를 붙이지 않습니다. 성공 종료 코드 0, 파일을 못 읽으면 2.
- 교차 경기에는 진영 격차 시각이 필요 없으므로 `-balancingSideGapTimes` 를 붙이지 않습니다.
- 입력 규칙: `.jsonl` 로 끝나는 **절대 경로**는 그대로 읽고, 그 밖에는 `<worktree>\Logs\<값>.jsonl` 을 읽습니다.
- 결과: `<worktree>\Logs\<비교 이름>-compare.txt`. 맨 아래 `Agreement` 줄이 `matched=96 onlyInA=0 onlyInB=0` 이어야 합니다.

### 2-3. 실행마다 기록할 것 (`runs.txt`)

```
[<결과 이름>] before HEAD=<sha> rabbitAttack=<70|60> freeDiskGB=<값>
[<결과 이름>] start <UTC 시각> method=<진입점> args=<넘긴 인자 전부, 순서 그대로>
[<결과 이름>] end <UTC 시각> rc=<Unity 종료 코드> wallSec=<실제 걸린 초>
[<결과 이름>] after HEAD=<sha> rabbitAttack=<70|60> importLine=<UnitStatsConfig 임포트 줄 개수>
```

끝날 때마다 summary 의 `Matches completed 96/96`, `RunTime … effectiveScale=`(8 근처, 지난번 7.988), Unity 로그의 `[Balancing] Finished exitCode=0 records=96` 을 확인합니다.

---

## 3. 측정 항목 (이 순서대로)

인자는 지난 `rf-cross96-s2000` 과 같고 **시드(`-balancingSeedBase`)와 결과 이름만 다릅니다.**

| 순서 | 커밋 · 공격력 | 결과 이름 | 인자 | 예상 소요(추정) |
|---|---|---|---|---|
| 0 | — | (전환) 조정 전 커밋으로 | 1-3 · 1-4 (가) | — |
| **1** | 조정 전 · 70 | `r10pre-cross96-s6000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 6000 -balancingTimeScale 8 -balancingWatchdogSec 43200` | 약 1.6시간 |
| — | — | (전환) 조정 후 커밋으로 | 1-3 · 1-4 (가) | — |
| **2** | 조정 후 · 60 | `r10post-cross96-s2000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200` — 시작 뒤 1-4 (나) 확인 | 약 1.6시간 |
| **3** | 조정 후 · 60 | `r10post-cross96-s6000` | `-balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 6000 -balancingTimeScale 8 -balancingWatchdogSec 43200` | 약 1.6시간 |
| **4** | 조정 후 커밋 그대로 | `cmp-r10-s2000` | A = `<worktree 경로>\Assets\_Project\Docs\_Tasks\2026-12-22\15_40_muse-balancing-remeasure-report\rf-cross96-s2000.jsonl` · B = `r10post-cross96-s2000` | 수 분 |
| **5** | 조정 후 커밋 그대로 | `cmp-r10-s6000` | A = `r10pre-cross96-s6000` · B = `r10post-cross96-s6000` | 수 분 |

- 예상 소요 근거: 지난 goro 실측 `rf-cross96-s2000` `wallSec=5732`(약 1시간 36분), 비교 `cmp-m3-rf-cross` `wallSec=188`. 측정 3개 합계 약 4.8시간. 커밋 전환 뒤 임포트 시간은 빠져 있습니다.
- **세 측정과 두 비교가 모두 필수입니다.** 하나라도 빠지면 정해 둔 판정 기준(조정 전 192판 대 조정 후 192판)을 쓸 수 없습니다. 시간이 끊기면 끝난 것까지 보고하고 나머지는 이어서 합니다.
- 4번 A 파일은 저장소에 커밋되어 있습니다. 비교 전에 있는지 확인하고, 없으면 보고합니다.
- `Agreement` 의 승자 일치율은 공격력이 다른 두 게임 사이의 값이고, 같은 코드끼리도 승자가 바뀝니다. 숫자만 옮기고 해석하지 않습니다.

---

## 4. 실패했을 때 — 고치지 말고 보고

**실패로 보는 것:**

- HEAD 가 1-1 의 커밋과 다름, 또는 토끼 공격력이 70/60 표와 다름(실행 전 · 후 어느 쪽이든).
- 1-1 의 두 커밋 차이에 `UnitStatsConfig.asset` 한 줄 말고 다른 것이 있음.
- 조정 후 첫 실행에서 임포트 줄이 없음(1-4 (나)).
- 커밋 전환이 거부됨.
- Unity 종료 코드가 0 이 아님. 하네스는 오류 경기나 하네스 오류가 있으면 1, 전체 제한 시간 초과 · 경기 목록 없음이면 2 로 끝납니다.
- summary 가 없거나 `Matches completed` 가 `96/96` 이 아님.
- Unity 로그에 `[Balancing] HARNESS ERROR`, `[Balancing] WATCHDOG TIMEOUT`, `[Balancing] Compare failed`, `error CS` 가 있음.

**계속하되 보고에 적는 것:** 경기 결과의 `Timeout` · `Error` 개수, `effectiveScale` 이 6 미만, `Agreement` 의 `onlyInA` · `onlyInB` 가 0 이 아님.

**할 것:** 인자를 바꿔 우회하지 말고 아래를 보고합니다.

- 실행 명령 전문, 종료 코드, 시작 · 끝 시각
- 오류 줄과 앞뒤 20줄 정도(로그 전문은 너무 큽니다). 컴파일 단계라면 첫 번째 `error CS` 전문
- 그때까지 생긴 결과 파일

재실행은 이유와 함께 사용자에게 묻습니다. 스스로 정하지 않습니다. 재실행할 때는 앞 결과가 비워지지 않게 결과 파일을 먼저 바깥에 복사합니다.

---

## 5. 뮤즈가 정하지 않는 결정

| 항목 | 상태 | 뮤즈 측정과의 관계 |
|---|---|---|
| r10 유지 · 되돌림 · 추가 측정 | 기준은 [Plan](../17_36_balancing-r10-rabbit-attack/Plan.md) 3절에 고정. 판정은 클로드, 채택은 사용자 | 뮤즈는 숫자만 옮깁니다 |
| D-2 승률 목표 · D-9 경기 길이 목표 | 2026-12-22 정해짐([상위 Plan](../../2026-12-21/04_35_balancing-measurement-improvement/Plan.md) 4절) | 인자와 무관. 길이 구간 인자는 기본값 그대로 |
| D-1 역전의 정의 | 이번에는 미룸 | `ReversalCandidate` 줄은 후보일 뿐입니다 |
| D-5 싱글 AI 골드 예약 · D-8 편향 해소 기준 · 70% 분모 | 사용자 확정 없음 | 이번 측정과 무관 |

---

## 6. 보고 방식

### 6-1. 보고서 위치

- `Assets/_Project/Docs/_Tasks/<보고 날짜 yyyy-MM-dd>/<보고 시각 HH_MM>_muse-balancing-r10-report/` 폴더를 만들고 본문은 `Testcase.md` 에 씁니다.
- 같은 폴더에 측정 3개의 `-summary.txt` · `.csv` · `.json` · `.jsonl`, 비교 2개의 `-compare.txt`, `runs.txt` 를 넣습니다. **Unity 원시 로그(`.log`)는 넣지 않고** goro 의 위치만 적습니다.
- 보고 폴더는 측정과 비교가 **모두 끝난 뒤** 만듭니다. 커밋 전환 중에 파일이 섞이지 않게 하기 위해서입니다.
- 커밋 · 푸시와 어느 브랜치에 올릴지는 **사용자 지시를 따릅니다.**

### 6-2. 🔴 보고서는 UTF-8 로 저장하고, 저장한 뒤 한글을 확인합니다

보고서 한글이 `?` 로 깨져 다시 고친 일이 이미 두 번 있었습니다(`265ea89a` · `5422a06b`).

1. **UTF-8 로 저장합니다.** Windows PowerShell 5.1 의 `Set-Content` · `Add-Content` 는 기본이 UTF-8 이 아닙니다. `-Encoding utf8` 을 **꼭 붙입니다.**
2. **다시 읽어 확인합니다.** `Get-Content -Encoding UTF8 <Testcase.md> -TotalCount 10` 으로 한글이 제대로 보이는지 봅니다.
3. **물음표 깨짐을 찾습니다.** `Select-String -Path <Testcase.md> -Pattern '\?\?'` 결과가 비어 있어야 합니다. 나온 줄은 원래 물음표인지 깨진 글자인지 확인합니다.
4. 커밋을 지시받았다면 커밋 전에 `git diff --cached` 로 한글을 한 번 더 봅니다.
5. 2 · 3 의 결과를 보고서 「실행 환경」 아래에 한 줄로 적습니다.

### 6-3. 보고서에 들어갈 것

1. **실행 환경:** goro, Unity 버전, worktree 경로, 시작 시점 D 드라이브 여유, 다른 무거운 작업과 겹쳤는지, 분리 실행 방법, 6-2 확인 결과.
2. **커밋 · 값 확인표:** 측정마다 실행 전 · 후 HEAD 와 토끼 공격력, 1-1 의 `diff --stat` 원문, 1-4 (나) 임포트 줄 원문과 줄 번호.
3. **실행 목록:** `runs.txt` 원문과 측정마다 `Matches completed` · `RunTime …` · `FrameStats …` 줄.
4. **측정 3개 각각의 summary 원문 줄:**

   | 항목 | 줄 |
   |---|---|
   | 종족 승률 | `RaceWinRate` 3줄 |
   | 상대별 승률 | `PairWinRate` 3줄 |
   | 컨셉별 승률 | `ConceptWinRate` 12줄 |
   | 진영 승률 | `SideWinRate scope=all` 2줄 |
   | 경기 길이 | `DurationDist scope=all` · `DurationQuantiles scope=all` |
   | 종료 사유 | `EndReasonShare` 줄 전부 |
   | 무승부 | `RaceWinRate` 의 `excludedDraw` 와 `EndReasonShare reason=Draw`(없으면 「줄 없음 = 0건」) |

5. **비교 2개:** `Agreement` 줄 전체.
6. **판정 칸:** 모두 「클로드 판정 대기」. 두 시드를 합친 승률 계산은 클로드가 합니다.
7. **Unity 가 스스로 바꾼 파일 목록**(`git status` 결과) — 커밋하지 않고 목록만.
8. 실패 · 이상(4절)과 하지 못한 항목.

---

## 7. 참고 — 조정 전 시드 2000 값

[지난 보고](../15_40_muse-balancing-remeasure-report/Testcase.md)의 `rf-cross96-s2000-summary.txt` 에서 옮겼습니다. **「이 값과 달라야 한다」는 기댓값이 아닙니다.**

| 항목 | 값 |
|---|---|
| `RaceWinRate` | Transcendence 45/64 (0.7031) · Human 28/64 (0.4375) · Spirit 23/64 (0.3594) |
| `DurationDist scope=all` | lt300=29 r300_420=19 r420_540=3 r540_600=7 ge600=38 |
| `DurationQuantiles scope=all` | p50=421.401 |
| `EndReasonShare` | CastleDestroyed 74 · ForcedTiles 20 · ForcedCastleHp 2 |
| `RunTime` | effectiveScale=7.988 · estRealHoursPer100Matches=1.644 |

---

## 8. 이 문서가 확인한 것 · 확인하지 못한 것

**작성자가 직접 확인한 것:**
- 조정 전 커밋에서 토끼(`unitType: 25`) 공격력이 70 인 것, `0014085f` 와 조정 전 커밋 사이에 문서 밖 변경이 없는 것.
- 지난 인자 · 소요 시간(지난 보고 `runs.txt`), 7절 값.
- 결과 폴더가 프로젝트의 `Logs` 이고 `.gitignore` 에 들어 있는 것, 같은 이름으로 실행하면 `jsonl` · `csv` 를 비우고 시작하는 것(`BalancingHarness.cs`).
- 임포트 로그 문구의 형식 — 같은 Unity 버전의 클라우드(리눅스) 로그에 남은 다른 `.asset` 의 임포트 줄로 확인.

**(미확인)으로 남긴 것:**
1. goro 에서 커밋을 바꾼 뒤 `UnitStatsConfig.asset` 임포트 줄이 실제로 찍히는지 — 1-4 (나)가 그 확인입니다.
2. `Hexiege-bal-1221` 의 지금 상태(HEAD · 바뀐 파일)와 D 드라이브 현재 여유.
3. 전투 동기화 두 대 테스트가 언제 진행되는지.
4. goro 의 Unity.exe 경로, 교차 96경기 로그 크기(전달값).
