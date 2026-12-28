# Plan — 전차 · 대포 수레 높이 맞추기와 빨강 토끼 검 재질 바꾸기

전차와 대포 수레를 타일 위로 올려 바퀴가 다 보이게 하고, 빨강 토끼에게 빨강 팀 검을 쥐여 주는 작업입니다. 값만 바꾸고 코드는 바꾸지 않습니다. 전투 계산, 사거리, 이동 속도도 그대로입니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

**제거하는 기존 로직:** 없다.

**현재 상태 (2026-12-28 KST):** 파일 수정과 main 반영까지 했다. **Unity에서는 컴파일 · 화면 · 휴대폰 모두 아직 확인하지 않았다.**

**사용자 승인 (2026-12-28):** 「1번부터 고치는데 원본은 작업이완료되기전까지 유지할수있어야돼」, 「메인에 올리자」, 「문서도 함께」.

---

## 1. 바꾸는 파일

경로는 `Assets/_Project/` 기준이다.

| # | 파일 | 바꾸는 것 | 근거 |
|---|---|---|---|
| A | `Prefabs/Units/Human/Unit_Tank_Blue.prefab`, `Unit_Tank_Red.prefab` | 몸통 y 0 → 0.1587, `VfxSpawnPoint` y 0.071 → 0.2297 | [전투 동기화 규칙](../../../GameSystemRules/GameSystemRules_UnitCombatSynchronization.md): 모델과 발사점은 모두 `VisualRoot` 아래에 둔다(그 아래 값만 바꾼다) |
| B | `Prefabs/Units/Human/Unit_CannonCart_Blue.prefab`, `Unit_CannonCart_Red.prefab` | 몸통 y 0 → 0.1678, `VfxSpawnPoint` y 0.124 → 0.2918 | A와 같다 |
| C | `Resources/Config/UnitEffectConfig.asset` | footOffset y: Tank -0.2586546 → -0.0999546, CannonCart -0.2677598 → -0.0999598 | 크기 표는 프리팹에서 잰 몸 크기를 담는다(`UnitRecipientFitMeasureTool` 머리말) |
| D | `Prefabs/Units/Transcendence/Unit_RabbitTrickster_Red.prefab` | 검 재질 `mat_rabbitsword_blue` → `mat_rabbitsword_red` | 팀별 재질을 쓰는 다른 무기 유닛과 같게 한다 |

C의 값은 도구로 다시 잰 것이 아니라, 원래 잰 값에 올린 높이를 더한 것이다. Unity에서 `Hexiege/Effects/Measure Unit Recipient Fit`을 돌리면 같은 값이 나와야 한다.

## 2. 바꾸지 않는 것

- 유닛 루트, `VisualRoot`, 네트워크 컴포넌트, 코드, 스탯
- 저격총병과 유닛 초상화
- 규칙 문서. 새 규칙은 없다

## 3. 위험 요소

- 두 유닛의 키가 화면에서 약 0.16 높아 보인다. 뒤에 선 유닛이나 건물을 조금 더 가릴 수 있다.
- 포탄이 더 높은 곳에서 출발한다. 날아가는 시간과 피해 시점은 바꾸지 않았다.

## 4. 되돌리는 방법

전차 · 대포 수레(A~C)와 토끼 검(D)은 커밋이 따로다. 하나만 되돌리려면 그 커밋만 되돌린다.

## 5. Unity 확인 목록 — 모두 아직 안 함

| # | 할 일 | 정상이면 | 결과 |
|---|---|---|---|
| 1 | 전차와 대포 수레를 파랑 · 빨강 팀으로 뽑아 타일 위에 세운다 | 바퀴가 다 보이고, 뜨거나 묻히지 않는다 | |
| 2 | 두 유닛으로 적을 공격한다 | 불꽃과 포탄이 포구에서 나온다 | |
| 3 | 두 유닛이 화상 · 독 · 힐을 받게 한다 | 효과가 바퀴 밑 땅속이 아니라 몸에 붙는다 | |
| 4 | 정령 방어탑(번개)으로 두 유닛을 공격한다 | 번개 끝이 몸통에 닿는다 | |
| 5 | 두 유닛을 이동시키고 방향을 바꾼다 | 앞뒤 유닛 · 건물과 겹쳐 보이는 데가 어색하지 않다 | |
| 6 | 에디터에서 빨강 토끼의 검을 확대한다 | 손잡이 보석이 빨강이다 | |
| 7 | Unity를 열고 한 경기를 한다 | Console에 새 오류가 없다 | |

**진단 로그:** 새로 넣지 않았다. 1~6번은 모양과 색을 보는 항목이라 로그로 판정할 수 없고, 코드를 바꾸지 않는 작업이다. 7번은 Console로 확인한다.
