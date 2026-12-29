# Research — 전체 회귀 스위트 실패: 낡은 검사 기대값 정리

## 이 문서는 무엇인가 (먼저 읽기)

Unity 에디터 메뉴 「Hexiege/Combat/Run Full Regression Suite」는 이동·전투·스킬의 약속(규칙)이 코드에서 지켜지는지 한 번에 확인하는 자동 점검이다. 2026-12-14 시점에는 통과했는데, 지금 main(`9e242c0a`)에서는 **실패한다.**

원인을 조사해 보니 **게임 코드가 고장 난 것이 아니라, 점검(검사) 쪽이 옛날 값을 기대하고 있었다.** 12-17 ~ 12-18 사이에 세 가지 변경이 들어왔는데, 그때 점검을 함께 고치지 않았다.

1. **진영 대칭화(12-18):** 건물이 막 지어져 유닛이 서 있던 칸이 막히면 유닛은 옆 칸으로 빠져나간다. 빠져나갈 칸 후보가 여럿이고 거리가 같으면, 예전에는 「좌표 번호가 작은 칸」을 골랐다. 이 방식은 맵 위쪽으로 가는 쪽과 아래쪽으로 가는 쪽(= Blue와 Red)에 다르게 작용해 한 진영이 유리했다. 그래서 「목적지 방향을 기준으로 한 방향 순서」로 바꿨고, 점검은 옛 선택(좌표 번호 순)을 그대로 기대하고 있었다.
2. **밸런싱 1·3회차(12-18):** 전술 지령의 생산 속도 배율을 1.5 → 1.25로, 인간 공습·포격 지원 피해를 150 → 100 → 120으로 바꿨다. 점검은 1.5와 150을 고정 숫자로 기대하고 있었다. 또 스킬 설정을 다시 만드는 에디터 메뉴의 표에는 아직 1.5·150이 남아 있어, **그 메뉴를 다시 실행하면 밸런싱 값이 옛 값으로 되돌아간다.**
3. **밸런싱 하네스 연결(12-17):** 연막탄 회피 판정의 seed를 만드는 한 줄이 「하네스 모드면 고정값, 아니면 새로 뽑기」로 바뀌었다. 점검은 그 줄의 옛 글자를 그대로 찾고 있었다. 일반 경기에서는 예전과 똑같이 새로 뽑는다.

이 점검은 **첫 실패에서 멈추는 구조**라, 맨 앞의 1번 실패가 뒤의 2·3번 실패를 가리고 있었다. 이 문서는 무엇이 왜 실패했는지를 코드·커밋으로 직접 대조해 적은 조사 문서다. 고치는 방법은 [Plan.md](Plan.md)에 있다.

> 표기: **[확인]** = 이 문서 작성 중 원본 파일·커밋을 직접 열어 대조함 · **[계산]** = 확인한 값으로 이 문서에서 계산함 · **[전달]** = game-programmer 조사 보고(메인 세션 경유)이며 이 문서에서 재현하지 못함 · **(미확인)** = 근거를 찾지 못함.
> 작성 시점 저장소: 브랜치 `claude/fix-egress-regression`, HEAD `9e242c0a` [확인 — `git log --oneline -1`]. 아래 행 번호는 모두 **HEAD `9e242c0a` 기준**이다(`git show HEAD:<경로>`로 읽음). 같은 시각 game-programmer가 검사 파일을 고치고 있어 작업 트리의 행 번호는 달라질 수 있다.

---

## 1. 실패 구조

- 메뉴 진입점: `Assets/Editor/Tools/Combat/RunUnitActionSelfValidation.cs` 986~987행 `[MenuItem("Hexiege/Combat/Run Full Regression Suite")] public static void Run()` [확인].
- 각 검사는 `Require(조건, 문구)`를 부르고, 조건이 거짓이면 `InvalidOperationException("[UAS-DIAG] self-validation FAIL: …")`을 던진다(같은 파일 11092~11096행) [확인]. 예외를 잡지 않으므로 **첫 실패에서 스위트 전체가 멈춘다** — 뒤 검사는 실행되지 않는다.
- 통과 시에는 `[UAS-DIAG] … self-validation PASS: …` 계열 `Debug.Log`가 찍힌다(같은 파일 1078~1083행 등) [확인].
- 12-14 커밋 `dd420749`에서 PASS, main `9e242c0a`에서 FAIL [전달]. 이 문서에서 Unity를 실행하지 못해 재현하지 않았다.
- game-programmer는 실패를 「4건, 원인 커밋 3개」로 셌다 [전달]. 이 문서가 대조한 **낡은 기대값 자리는 6곳**이다(아래 2~4절: B3 1 · S-T6~8 3 · LS-T9 1 · E-T12 1) [확인]. 「4건」의 세는 기준은 보고에 없어 (미확인).

---

## 2. B3 — 막힌 출발 칸 탈출의 동률 선택 (원인: `57268087` 진영 대칭화)

### 2-1. 검사 내용 (HEAD)

`RunUnitActionSelfValidation.cs` `ValidateB3BlockedAuthoritativeStartEgressPathfinding` (3665행~) [확인]:

- 5×5 FlatTop 격자를 전부 건물로 막고, (0,1)·(1,1)·(2,0)·(2,1)만 연다. 출발 (1,0)은 막힌 채로 둔다.
- 목적지 (2,1)까지 권위 이동 요청(`RequestMove`) 결과가 `[ (1,0), (1,1), (2,1) ]`이어야 한다 — 3706~3711행, 문구 「A blocked authoritative start must egress through the deterministic shortest coordinate-first route.」
- 같은 메서드의 나머지(비권위 요청은 실패 유지, 첫 칸 인접, 중간 칸 이동 가능)는 이번 변경과 무관하다 [확인].

### 2-2. 코드 변경 (`57268087`, 2026-12-18 「fix: symmetrize pathfinding/movement direction order」)

`Assets/_Project/Scripts/Application/UseCases/UnitMovementUseCase.cs` `TryBuildBlockedStartEgressPath` (330행~) [확인 — `git show 57268087 -- <파일>`]:

| | 변경 전 | 변경 후 (HEAD 352~364행) |
|---|---|---|
| 1차 기준 | 인접 이동 가능 칸 중 목적지까지 FlowField 경로가 가장 짧은 칸 | 같음 |
| 동률 기준 | `neighbor.Q`가 작은 칸, 같으면 `neighbor.R`가 작은 칸 (절대 좌표 Q→R) | 출발→목적지 방향 기준 **방향 순위**가 앞선 칸 (`HexDirectionExtensions.DirectionRankToward`) |

`Assets/_Project/Scripts/Domain/Hex/HexDirection.cs` [확인]:
- 방향 순서는 시계 방향 `NE(0) → E(1) → SE(2) → SW(3) → W(4) → NW(5)` (31~38행), 오프셋 NE(+1,−1) · E(+1,0) · SE(0,+1) · SW(−1,+1) · W(−1,0) · NW(0,−1) (57~65행).
- `OrderOffsetToward(from, to)` (154~158행): 목적지가 북쪽(R 작음)이거나 같은 R에서 동쪽(또는 같은 칸)이면 0(NE부터), 남쪽(R 큼)이거나 같은 R에서 서쪽이면 3(SW부터 = 180도 회전).
- `DirectionRankToward(from, to, dir)` (169~172행) = `(dir − OrderOffsetToward + 6) % 6`. 0이 가장 먼저.
- 코드 주석의 의도: 「Q→R은 북행/남행 중 한쪽에만 유리하다」(`UnitMovementUseCase.cs` 352~353행).

### 2-3. 검사 장면에 대입 [계산]

출발 (1,0), 목적지 (2,1). (2,1) − (1,0) = (+1,+1)은 오프셋 표에 없어 두 칸은 인접하지 않는다. 후보:
- E → (2,0): (2,1) − (2,0) = (0,+1) = SE → 목적지와 인접, 경로 길이 2.
- SE → (1,1): (2,1) − (1,1) = (+1,0) = E → 목적지와 인접, 경로 길이 2.
- (0,1)은 SW 방향이며 목적지까지 더 길다(검사의 `longerCoordinateFirst`).

길이 동률 → 목적지 R(1) > 출발 R(0)이므로 오프셋 3. 순위: E = (1−3+6)%6 = **4**, SE = (2−3+6)%6 = **5**. → 새 코드는 **(2,0)** 선택. 옛 Q→R 기준은 Q가 작은 **(1,1)** 선택. 전달 보고(새 코드 (2,0), 검사 기대 (1,1))와 일치한다.

### 2-4. 「좌표 순(Q 먼저)」이 규칙이었는가

- `GameSystemRules_Units.md` 「유닛 이동 시스템」 41행: 현재 서 있는 `path[0]`이 경기 중 건물 생성 등으로 이동 불가가 되면 첫 구간에서 빠져나가는 point sweep을 **허용**한다는 내용뿐이다. 어느 칸으로 나갈지, 동률일 때 무엇을 먼저 고를지는 **정하지 않았다** [확인 — 같은 문서에서 「탈출」「egress」「막힌 시작」 검색 0건].
- 좌표 순 동률 기준과 그 검사 문구는 저장소 이력상 커밋 `0d5d43a3`(2026-11-09)에서 **코드·검사가 함께 처음 나타난다** [확인 — `git log --diff-filter=A`로 두 파일 모두 `0d5d43a3`, `git log -S"coordinate-first route"` 결과도 `0d5d43a3` 한 건]. 이 커밋은 많은 파일이 한꺼번에 추가된 커밋이라 실제 최초 작성 시점은 그 이전일 수 있다(미확인).
- 대칭화 작업의 기록 `_Tasks/2026-12-18/03_34_balancing-faction-symmetry-and-tuning/Testcase.md` 15행은 편향 원인을 「절대 방향 순서와 절대좌표(Q→R) 타이브레이크」로 확정했고, 28행 「2라운드 수정 (`57268087` …)」에서 이동 타이브레이크를 「팀 상대 방향 순위로 교체」했다고 적었다 [확인]. 즉 **좌표 순을 버린 것은 의도된 변경**이다.
- 같은 Testcase 40행의 검증은 「두 라운드 모두 Unity 배치 컴파일 exit 0, CS 오류 없음」과 AI 대 AI 측정이다. 이 회귀 스위트 실행 기록은 그 문서에 없다 [확인].
- 새 기준도 입력(출발·목적지·후보 목록)이 같으면 결과가 같은 **결정적** 규칙이다 — 무작위 요소가 없다 [확인 — 함수 본문].

### 2-5. Host/Client 영향

- 멀티플레이 이동 명령의 경로는 서버가 계산한다: `NetworkUnitMovementController.cs` 196~200행 「4. 서버에서 경로 계산 … `movement.RequestMove(unit, target)`」 [확인].
- 그 밖에 `UnitView.Movement.cs`(221행 `RequestMoveFrom`, 429행 `RequestAuthoritativeRepath`)와 `ProductionTicker.cs` 1010행도 경로 함수를 부른다 [확인 — `grep`]. 이 호출들이 순수 Client에서도 실행되는지는 전수 확인하지 못했다 (미확인). 따라서 「Host/Client 결정성과 무관」은 전달 보고의 판단으로 남긴다 [전달].

---

## 3. S-T6 · S-T7 · S-T8 · LS-T9 — 밸런싱 수치 (원인: `3c29884d` r1, `aaf0276f` r3)

### 3-1. 수치 변경 [확인 — `git show <커밋> -- Assets/_Project/Resources/Config/Skills/`]

| 자산 | 칸 | 변경 전 | `3c29884d` (12-18, r1) | `aaf0276f` (12-18, r3) | HEAD |
|---|---|---|---|---|---|
| `Skill_Human_TacticalOrder.asset` | 추가 효과 생산 속도 `magnitude` | 1.5 | **1.25** | — | 1.25 |
| `Skill_Human_AirStrike.asset` (공습) | `_totalDamage` | 150 | **100** | **120** | 120 |
| `Skill_Human_Bombardment.asset` (포격 지원) | `_totalDamage` | 150 | **100** | **120** | 120 |

- HEAD 값은 `git show HEAD:<자산>`으로 직접 읽었다: 전술 지령 `_extraEffects` 한 줄 `target: 2 · statusKind: 7 · magnitude: 1.25`, 주 효과 `_statusKind: 2 · _magnitude: 1.5`(공격력 1.5배는 그대로); 공습 `_totalDamage: 120`; 포격 지원 `_totalDamage: 120` [확인].
- 전달 보고는 포격 지원을 「폭격」으로 불렀다. 자산 표시 이름은 「포격 지원」이다(`SupportSkillLoadoutSetup.cs` 303행) [확인].

### 3-2. 낡은 검사 자리 (HEAD)

| 검사 | 파일 · 행 | 기대값 | 현재 자산 |
|---|---|---|---|
| S-T6 | `RunUnitActionSelfValidation.SupportNewStatuses.cs` 474~475행 | 진행 막대 2.5초(= 1 + 1 × **1.5**) · 「×1.5」 | 1.25 |
| S-T7 | 같은 파일 518~520행 | 실행기가 보내는 생산 속도 효과 **1.5** | 1.25 |
| S-T8 | 같은 파일 555~557행 | 자산 추가 효과 생산 속도 **1.5** (공격력 1.5는 맞음) | 1.25 |
| LS-T9 | `RunUnitActionSelfValidation.AirStrike.cs` 649~651행 | 공습 `TotalDamage == 150` | 120 |

[확인 — 각 행 직접 읽음]. S-T6의 「2.5」는 막대 진행 결과값이다: 대지의 갑주 알림 뒤 1초(효과 없음 → 1.0, 469~470행), 전술 지령 알림 뒤 1초(472~473행)를 더한 값이다 [확인]. 배율 1.25이면 1 + 1 × 1.25 = **2.25**가 된다 [계산].

- LS-T9는 전달 보고에서 「코드로만 판단」(실행 실패를 직접 보지 못하고 코드 대조로 판단)이라고 했다 [전달]. 이 문서의 대조로도 150 ≠ 120이므로 실행하면 실패할 자리다 [확인].

### 3-3. 셋업 표의 옛 값 — 되돌림 위험

`Assets/Editor/Setup/SupportSkillLoadoutSetup.cs` (에디터 메뉴로 스킬 자산을 표대로 다시 쓰는 도구) [확인 — HEAD]:
- 308행 포격 지원 `TotalDamage = 150`
- 353행 공습 `TotalDamage = 150`
- 402행 전술 지령 추가 효과 `StatusEffectKind.ProductionSpeedMul, 1.5f` (398~399행 주석도 「생산 속도 1.5배」)

→ 이 메뉴를 다시 실행하면 밸런싱으로 바꾼 자산 값(1.25 · 120 · 120)이 1.5 · 150 · 150으로 덮어써진다. 메뉴가 자산을 실제로 덮어쓰는지는 표 구조로 판단했으며 메뉴를 실행해 보지는 않았다 [전달 + 표 대조].

### 3-4. 규칙 문서의 낡은 값

- `GameSystemRules_Skills.md` 188행 「수치」 항목: 「전술 지령 생산 속도 **1.5배**(공격력과 같은 8초)」 — 현재 자산 1.25와 다르다 [확인]. 같은 항목은 이 수치들을 **시험용 임시 값**(밸런싱 단계에서 확정)이라고 이미 적고 있다.
- **추가 발견:** 같은 문서 248행 규칙 29(공습) 「수치」: 「1회 피해 **150**」 — 현재 자산 `_totalDamage: 120`과 다르다 [확인]. 전달 보고·메인 세션 수정 계획에는 없던 자리다. *(2026-12-21 추가 — 메인 세션 지시로 같은 작업에서 정정함, [Plan.md](Plan.md) 9절 1. 포격 지원 쪽 규칙(규칙 11)에는 피해 수치가 적혀 있지 않다 [확인].)*
- `StatsReference.md`에는 「포격 지원」「공습」「전술 지령」 검색 결과가 없다 [확인 — `grep`].

---

## 4. E-T12 — 연막탄 회피 seed 배선 (원인: `1cf9f493` 밸런싱 override 훅)

- 검사: `RunUnitActionSelfValidation.SmokeBomb.cs` 461~466행이 `GameBootstrapper.Setup.cs` 소스 문자열에 `_skillEvasionSystem = new SkillEvasionSystem(_skillZoneSystem, MapRootSeed.Create());`가 **글자 그대로** 있는지 본다 [확인].
- 코드 변경 `1cf9f493`(2026-12-17 「feat: generalize AI controller team and add balancing match override hooks」): 그 한 줄이 아래로 바뀌었다 [확인 — `git show 1cf9f493 -- GameBootstrapper.Setup.cs`]. HEAD 500~505행:
  ```
  ulong skillEvasionSeed = BalancingMatchOverride.Enabled && BalancingMatchOverride.HasMapSeed
      ? BalancingMatchOverride.MapSeed ^ 0x9E3779B97F4A7C15UL
      : MapRootSeed.Create();
  _skillEvasionSystem = new SkillEvasionSystem(_skillZoneSystem, skillEvasionSeed);
  ```
- 일반 경기: `BalancingMatchOverride.Enabled`는 기본 `false`(`BalancingMatchOverride.cs` 11행 주석 「기본값(Enabled=false)에서는 아무것도 바꾸지 않는다」, 39행)이고, 켜는 곳은 `SetMatch`(103행)뿐이며 이를 부르는 곳은 `Assets/_Project/Tests/Editor/BalancingHarness.cs` 하나다 [확인 — `grep`]. 따라서 일반 경기는 `MapRootSeed.Create()` 분기로 가 **동작은 변경 전과 같다** [확인].
- 같은 검사의 나머지 두 조건(`_unitCombat.SetSkillEvasionSystem(_skillEvasionSystem);`, `GameBootstrapper.cs`의 경기 종료 `Close`)은 HEAD에도 그대로 있다 [확인 — 506행].

---

## 5. 사본 실행 결과 [전달]

- game-programmer가 클라우드 사본에서 검사 6줄만 고쳐 3회 실행 → 3차에 exit 0, PASS 23줄(12-14와 같은 마지막 PASS 5줄 포함). 검사 도구 안에서 추가 실패는 없었다.
- 이 문서에서 Unity를 실행하지 못해 재현하지 않았다.

---

## 6. 영향 범위 요약

| 영역 | 영향 |
|---|---|
| 게임 코드(`Scripts/`) | 고칠 필요 없음 — 세 변경 모두 의도된 동작이다(2-4, 3-1, 4) |
| 회귀 검사(`Assets/Editor/Tools/Combat/RunUnitActionSelfValidation*.cs`) | 낡은 기대값 6곳 |
| 셋업 표(`Assets/Editor/Setup/SupportSkillLoadoutSetup.cs`) | 옛 값 3곳 — 메뉴 재실행 시 밸런싱 값 되돌림 위험 |
| 규칙 문서 | `GameSystemRules_Units.md` 탈출 동률 기준 없음 · `GameSystemRules_Skills.md` 188행(전술 지령 1.5배) 낡음 · 248행(공습 150) 낡음(추가 발견 — 같은 작업에서 정정) |
| 작업 절차 | 대칭화·밸런싱 커밋 뒤 회귀 스위트를 돌리지 않아 실패가 나흘간 드러나지 않았다(2-4) |
