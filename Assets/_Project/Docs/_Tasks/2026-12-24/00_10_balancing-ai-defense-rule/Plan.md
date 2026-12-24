# Plan — AI 수비 규칙 (측정용 사본 시험)

> **상태(2026-12-24): 측정 끝. 결론은 「3. 필요성 판단 요청」이고, 사용자가 수비 규칙은 넣지 않기로 정했다.** *(종전 「사용자 결정 대기」)* 건물 값을 내게만 해도 300초 미만이 14/240로 목표를 만족했다. 건물 값 지불은 [게임 코드에 넣었다](../06_20_ai-building-payment/Plan.md). 6절 · [결과 보고](../05_10_balancing-ai-defense-result/Testcase.md). 1 ~ 5절의 규칙과 기준은 재기 전에 쓴 그대로다.

## 이 문서는 무엇인가 (먼저 읽기)

AI의 성 근처에 적이 몰려오면 AI가 **수비 상태**가 된다. 그동안 빌드오더(업그레이드 · 연구 · 새 건물)와 광산 확장을 멈추고, 성 옆에 방어타워를 짓고, 새로 뽑는 유닛을 적이 있는 길목으로 보낸다. 적이 물러나면 원래대로 돌아간다. **이미 나간 유닛은 부르지 않는다.**

이 규칙은 **켜고 끄는 스위치**로 만들고 기본은 꺼짐이다. 저장소 밖 측정용 사본에만 넣는다. 실제 게임에는 넣지 않는다.

**2026-12-24 결정(「건물 값 내도록 먼저 고치고 새로 비교 진행해」):** 지금 AI는 건물을 공짜로 짓는다. 사본에서 **값 지불을 먼저 고치고(항상 적용)**, 수비 규칙을 끈 240판과 켠 240판을 새로 붙여 견준다. 근거는 [Research.md](Research.md)에 있다.

---

## 1. 규칙 (보통 난이도)

「전투 유닛」= 살아 있고 힐러가 아닌 유닛(`UnitData.IsHealer == false`). 거리는 헥스 거리다.

| 항목 | 값 |
|---|---|
| 검사 주기 | 게임 시간 1초 |
| 시작 | 성 4칸 안의 적 전투 유닛 ≥ 2 **그리고** 같은 범위의 아군 전투 유닛보다 많음 |
| 끝 | 성 6칸 안의 적 전투 유닛이 0인 상태가 10초 이어짐 |
| 멈추는 것 | 빌드오더(타이머 · 재시도 타이머 동결), 광산 트랙(타이머 동결), R2 |
| 계속하는 것 | 유닛 생산, R1, 생산 재시도, 스킬, 진행 중인 연구 |
| 타워 | 성 3칸 안의 자기 타워가 2개 미만이면 짓는다. **타워 컨셉이 빌드오더로 지은 타워도 센다.** 부서지면 다시 셈 |
| 타워 돈 | 시작할 때 골드 ≥ 값이면 바로. 모자라면 **저금통**: 가진 골드의 50%를 넣고, 그 뒤 들어오는 수입의 50%를 넣는다. 유닛은 저금통 밖의 골드로만 산다 |
| 타워 값 | 골드를 차감한다(2-0의 지불 수정 뒤에는 모든 AI 건물이 같다) |
| 길목 | 성에 가장 가까운 적 전투 유닛의 칸. 3초마다 보고, 지금 길목 2칸 안에 적이 없을 때만 바꾼다 |
| 집결지 우선순위 | 수비 길목 > 광산 의도 > 컨셉 집결지 |
| 난수 | 쓰지 않는다. 동률은 `CompareTeamRelative` |

### 1-1. 초안 ②와 ③의 충돌을 푼 방법

지금 AI는 버는 대로 유닛을 뽑아 골드가 100 안팎이다. 그냥 두면 타워 돈이 안 모이고, 생산을 세우면 ③에 어긋난다. 저금통은 **수입의 절반은 유닛, 절반은 타워**로 나눈다. 생산은 느려지지만 멈추지 않는다. 채굴소 1 · 2 · 3개일 때 200골드가 0에서 차는 시간은 약 114 · 57 · 38초다(산수). 비율 50%는 시험하며 맞추는 값이다.

### 1-2. 예외

| 상황 | 처리 |
|---|---|
| 지을 자리가 없음 | 저금통을 0으로. 돈을 묶지 않는다. 다음 검사에서 다시 찾는다 |
| 적이 성에 붙어 있음 | 적의 칸을 그대로 집결지로. 적이 있는 칸은 이동 가능한 지형이다. 도착 처리는 랠리 규칙 4를 따른다 |
| 집결지를 꽂을 수 없는 칸 | `CanSetRallyPointAt`가 거짓이면 이전 길목 유지 |
| 6칸 안에 적이 없음(끝나기 전 10초) | 마지막 길목 유지 |
| 생산 건물이 없음 | 타워만 시도. 골드 ≥ 값이면 짓는다 |
| 채굴소가 부서짐(수비 중) | R3는 그대로 트랙 · 의도를 켠다. 실제 재건은 수비가 끝난 뒤. 집결지는 길목이 우선 |
| 성이 없음 | 아무것도 안 함 |

### 1-3. 타워 자리

후보: 자기 땅 · `AcceptsGeneralBuilding` · 성에서 1 ~ 3칸 · 자기 생산 건물 인접 아님(기존 규칙) · 유닛이 서 있지 않음 · **막아도 길이 끊기지 않음**(후보의 이동 가능한 이웃끼리 후보를 빼고 서로 닿음).

「덮는다」= 타워 판정과 같은 식: 월드 직선거리 ≤ `GetAttackRange × HexMetrics.TileHeight`, 인간이면 `TowerFrontArc.IsInFrontArc`도 참.

순위(위부터):
1. 가장 가까운 적을 덮는가
2. 성의 이웃 칸(적이 성을 때리는 자리, 이동 가능한 칸) 가운데 덮는 수가 많은가
3. 가장 가까운 적과 가까운가
4. 성과 가까운가
5. `CompareTeamRelative`

1과 2가 모두 0이면 짓지 않는다. 좌표 · 방향은 모두 도메인 좌표라 180도 대칭 위치에서 양 팀이 대칭인 자리를 고른다.

### 1-4. 난이도 (제안 — 시험과 코드는 보통만)

| 값 | 쉬움 | **보통** | 어려움 |
|---|---|---|---|
| 시작 반경 / 최소 적 | 4 / 3 | **4 / 2** | 5 / 2 |
| 끝 대기 | 10초 | **10초** | 10초 |
| 최대 타워 | 1 | **2** | 2 |
| 저금 비율 | 0.3 | **0.5** | 0.6 |
| 검사 / 길목 주기 | 2 / 6초 | **1 / 3초** | 0.5 / 2초 |

## 2. 구현 명세 (측정용 사본에만)

### 2-0. 건물 값 지불 (수비 규칙과 별개의 패치, 스위치 없이 항상)

`Application/Services/AIOpponentController.cs` 두 곳이다.

```
ExecutePlaceBuilding(step):          // 기존 CanAfford · 타일 · PlaceBuilding 그대로
  placed = PlaceBuilding(...); if placed == null: return false
  _resource.SpendGold(AiTeam, cost)  // 성공 뒤 차감

TryCaptureMine(mine):                // 기존의 「이미 채굴소가 있음」 판정 뒤
  cost = BuildingStats.GetGoldCost(BuildingType.MiningPost, GameRaceForAi())
  if !_resource.CanAfford(AiTeam, cost): return 0   // mineCheckInterval 뒤 재시도
  placed = PlaceMiningPost(...); if placed == null: return 0
  _resource.SpendGold(AiTeam, cost); return 1
```

- 성과 시작 채굴소(`PlaceMiningPostDirect`)는 무료 그대로다.
- 업그레이드 · 연구 · 유닛은 이미 내고 있다. 다시 빼지 않는다.
- 골드 예약(`NextStepGoldCost`)은 이미 건설 값을 세므로 바꾸지 않는다. 채굴소 값은 예약하지 않는다.

### 2-0-1. 수비 규칙

| 레이어 | 파일 | 할 일 |
|---|---|---|
| Application | `Services/AIOpponentController.cs` | 규칙 전부. 생성자 끝에 선택 인자 `bool defenseRule = false` |
| Application | (같은 파일 또는 새 파일) | 상수 묶음과 `AIDefenseStats` 구조체 |
| Bootstrap | `BalancingMatchOverride.cs` | `SetMatch`에 선택 인자 `bool aiDefense = false`, `AiDefense` 속성, `Disable`에서 false |
| Bootstrap | `GameBootstrapper.Setup.cs` `CreateAiController` | `defenseRule: BalancingMatchOverride.Enabled && BalancingMatchOverride.AiDefense` |
| Bootstrap | `GameBootstrapper.cs` | `TryGetAiDefenseStats(TeamId, out AIDefenseStats)` |
| Tests/Editor | `BalancingHarness.cs` | `-balancingAiDefense 0|1`. 다른 값 · 값 없음은 결과 파일을 비우기 전에 종료 코드 2(`TryReadUnitLogSec` 방식). 켰을 때만 기록 키 추가 |

`AIConfig` 에셋은 건드리지 않는다. Domain 변경 없음. 멀티는 AI가 없다.

```
// Tick()
if (_defenseEnabled) TickDefense(dt);      // TickBuildOrder 앞
...기존 순서...
if (_active) _lastGold = gold;             // Tick 끝(자기 지출 반영 뒤)

TickDefense(dt):
  _elapsed += dt
  if _active:
     _stats.seconds += dt
     if gold > _lastGold: _saved += (gold - _lastGold) * 0.5
     _saved = min(_saved, gold, towerCost); _lastGold = gold
  _checkTimer += dt; if _checkTimer < 1: return; _checkTimer -= 1
  castle 없으면 return
  e4, f4, e6, nearest = 전투 유닛 한 번 순회
     // nearest = 6칸 안 적 중 성 거리 최소, 동률 CompareTeamRelative
  if !_active:
     if e4 >= 2 && e4 > f4: Start()
     return
  _quiet = (e6 == 0) ? _quiet + 1 : 0
  if _quiet >= 10: End(); return
  UpdateRally(nearest)
  TryBuildTower(nearest ?? _lastThreatPos)

Start():
  _active = true; _stats.starts++; _quiet = 0; _lastGold = gold
  _saved = gold >= towerCost ? towerCost : gold * 0.5
  _rallyAge = 3; UpdateRally(nearest); TryBuildTower(nearest)   // 시작 즉시

End():
  _active = false; _defenseRally = null; _saved = 0
  ApplyEffectiveRallyToAll()

UpdateRally(n):
  _rallyAge += 1                      // 1초 검사 기준
  if n 없음 || _rallyAge < 3: return
  if _defenseRally 있음 && 그 칸 2칸 안에 적 전투 유닛 있음: return
  if !CanSetRallyPointAt(n): return
  _defenseRally = n; _rallyAge = 0; ApplyEffectiveRallyToAll()

EffectiveRally():  return _defenseRally ?? _rallyIntent ?? ResolveConceptRally()   // _defenseRally는 수비 중에만 값이 있음

TryBuildTower(focus):
  if 성 3칸 안 자기 AutoTower(생존) >= 2: _saved = 0; return
  tile = FindDefenseTowerTile(focus)            // 1-3
  if tile 없음: _saved = 0; _stats.noTile++; return
  cost = GetGoldCost(AutoTower, race); if gold < cost: return
  if !(_saved >= cost || 살아 있는 생산 라인 없음 || gold >= cost + 250): return
  if PlaceBuilding(AutoTower, ...) != null:
     SpendGold(cost); _saved = 0; _stats.towers++; 첫 시각이 -1이면 _elapsed
```

`ApplyEffectiveRallyToAll` · `ApplyRallyIntent`는 `EffectiveRally()`를 쓰므로 그대로 둔다.

### 2-1. 기존 코드에 끼우는 자리 (`_active`일 때만 달라짐)

| 메서드 | 변경 |
|---|---|
| `TickBuildOrder`, `TickMineTrack` | 첫 줄에서 `return` |
| `TickReactionSystem` | R2 건너뜀. R1은 그대로 |
| `TickExpensiveReserve` | 두 타이머를 0으로 하고 `return` |
| `ShouldReserveForExpensiveHead`, `ShouldReserveGoldForNextStep` | `false` |
| `TryEnqueuePatternUnit` | 선두 고가 대기(AI:675-677) 건너뜀. 반복문에 `if (gold - 유닛값 < _saved) continue;` |
| `OnUnitProduced` | `_stats.unitsProduced++` (자기 팀) |

### 2-2. 조심할 점

1. **끄면 「2-0 지불 수정만 넣은 상태」와 완전히 같아야 한다.** `_active`는 스위치가 꺼지면 절대 참이 되지 않는다. 기존 조건의 순서와 타이머를 바꾸지 않는다. 기록 · 요약 형식도 그대로.
2. 타워도 `PlaceBuilding` 성공 뒤 `SpendGold`. 2-0은 스위치와 무관하게 적용하고 패치를 따로 남긴다.
3. 인간 대포탑의 정면 판정을 빼먹으면 못 쏘는 타워를 짓는다. 위치는 `_hexMapper.HexToWorld`(도메인). `_hexMapper`가 null이면 타워를 짓지 않는다.
4. 생산 지출 문은 `TryEnqueuePatternUnit` 하나로 모인다(R1 · 콜백 · 재시도). 수비 중에는 빌드오더 시드와 업그레이드 시드가 돌지 않는다.
5. 유닛 · 건물 사전 순회 결과는 순서에 기대지 않는다(동률 비교 필수).

### 2-3. 경기 기록 (켰을 때만, 팀별 `Blue` · `Red`)

| 키 | 내용 |
|---|---|
| `aiDefense` | true |
| `aiDefenseStarts*` | 수비 시작 횟수 |
| `aiDefenseSec*` | 수비 시간 합(게임 초) |
| `aiDefenseTowers*` | 수비로 지은 타워 수 |
| `aiDefenseFirstTowerSec*` | 첫 수비 타워 시각, 없으면 -1 |
| `aiDefenseUnits*` | 수비 중 생산된 유닛 수 |
| `aiDefenseNoTile*` | 자리가 없던 검사 횟수 |

## 3. 시험 계획 (재기 전에 고정)

### 3-1. 실행

1. 저장소를 밖에 복사해 사본에만 구현한다. 저장소 코드 · 에셋 변경 0. 지불 수정과 수비 규칙의 변경분을 나눠 결과 폴더에 남긴다.
2. 확인: 컴파일 오류 0, 기존 회귀 통과, 건설 · 채굴소에서 골드가 값만큼 줄고 모자라면 안 지어짐, 시작 건물은 무료, 끄고 1판(기존 키만), 켜고 2판(새 키), 잘못된 값은 종료 코드 2.
3. **480판 = 끈 쪽 240 + 켠 쪽 240.** 둘 다 지불 수정 포함. r13의 `specLine` 240개 그대로, `-balancingInitialGold 400`, 토끼 65, 8배속, 보통, `-balancingUnitLogSec 2`, `-balancingAiDefense 0|1`.

| 사본 | 경기 목록 | 순서 |
|---|---|---|
| a | 목록1 (r13-a의 120판) | 끔 → 켬 |
| b | 목록2 (r13-b의 120판) | 켬 → 끔 |

두 사본을 병렬로 돌린다. 약 4시간(추정). **새 기준선 = 이번에 잰 끈 쪽 240판**이다. 켠 쪽과 끈 쪽의 평균 화면 갱신 간격 차이가 15%를 넘으면 판정을 멈추고 보고한다.

### 3-2. 작동 확인 (효과를 보기 전에)

| ID | 기준 |
|---|---|
| W-1 | 480판 완주, 오류 0 |
| W-2 | 켠 쪽에서 수비가 한 번이라도 시작된 경기 ≥ 90% |
| W-3 | 켠 쪽에서 수비 시간 30초 이상인 팀-경기 가운데 수비 타워 1개 이상 ≥ 40% |
| W-4 | 수비 중 생산 유닛 합 > 0. 수비 시간이 있는데 생산 0인 팀-경기 비율을 보고 |

W-1 · W-2 실패는 구현 오류로 보고 고쳐 다시 돈다(재시험 횟수에 안 셈). W-3 실패는 `aiDefenseNoTile`로 원인(돈 / 자리)을 가려 3-4의 「재시험」으로 간다.

### 3-3. 판정 지표

`B` = 끈 쪽, `T` = 켠 쪽. 판 수는 240판 기준, 외곽형은 48판. 짝은 `specLine`, 자료 단위는 맵(n = 60).

| 기호 | 뜻 |
|---|---|
| `S` | 300초 미만 판 수 |
| `O` | 외곽형의 300초 미만 판 수 |
| `p` | 맵별 300초 미만 비율 차이(T − B)의 부호 뒤집기 순열 검정(양쪽, 10만 회, 시드 20261224). 맵 재표집 95% 구간도 적는다 |

**효과 (짧은 판)**

| ID | 통과 |
|---|---|
| G1 | `T.S < B.S` 그리고 `p < 0.05` 그리고 (`B.S − T.S ≥ 12` 또는 `T.S ≤ 36`) |
| G2 | `B.O > 7`이면 (`B.O − T.O ≥ ceil(0.3 × B.O)` 또는 `T.O ≤ 7`), `B.O ≤ 7`이면 `T.O ≤ B.O + 4` |

**지켜야 할 값** (목표 범위는 절대값. 여유는 기준선도 벗어났을 때만 쓴다)

| ID | 지표 | 목표 범위 | 여유 |
|---|---|---|---|
| G3 | 600초 이상 판 수 | 0 ~ 72 | 12 |
| G4 | 강제 종료 판 수 | 0 ~ 36 | 12 |
| G5 | 중앙값(초) | 420 ~ 540 | 30 |
| G6 | 종족 승(종족마다 160판) | 72 ~ 88 | 8 |
| G7 | Blue 승 | 94 ~ 146 | 12 |

`d(x)` = x가 목표 범위에서 떨어진 거리(안이면 0). 지표마다(G6은 종족마다) 위에서부터 처음 맞는 판정을 붙인다.

1. `d(T) = 0` → **충족**
2. G6이고 `T`가 67 ~ 93 → **보류** (표준오차 약 4%p. 이것만으로 떨어뜨리지 않는다)
3. `d(B) > 0` 이고, `T`와 `B`가 범위의 같은 쪽이며, `d(T) − d(B) ≤ 여유` → **기준선 탓**
4. 그 밖 → **위반**

최종 목표(300초 미만 15% = 36판 이하)의 달성 여부는 `B` · `T` 각각 따로 적는다.

### 3-4. 결론 (위에서부터 처음 맞는 것 하나)

| 순서 | 조건 | 결론 |
|---|---|---|
| 1 | W-1 또는 W-2 실패 | **구현 수정 후 재실행** |
| 2 | `B`의 600초 이상 ≥ 97 또는 강제 종료 ≥ 61 | **판정 보류 — 기준선 과지연.** 건물 값 지불만으로 경기가 너무 늘어진 것이라 수비 규칙의 합격 · 불합격을 내지 않는다. `T − B`만 보고하고, 전체 조정 여부를 사용자에게 묻는다 |
| 3 | `B.S ≤ 36` | **필요성 판단 요청.** 짧은 판 목표가 지불 수정만으로 달성됨. G1 ~ G7을 보고만 하고 채택 여부는 사용자가 정한다 |
| 4 | (`B.S − T.S ≤ 4` 그리고 `B.O − T.O ≤ 2`) 또는 (`T`의 600초 이상 ≥ 97 그리고 `T − B > 12`) 또는 (`T`의 강제 종료 ≥ 61 그리고 `T − B > 12`) | **버림** |
| 5 | W-3 · G1 · G2 통과, G3 ~ G7에 「위반」도 「기준선 탓」도 없음 | **통과** (보류 허용) |
| 6 | W-3 · G1 · G2 통과, 「위반」 없음, 「기준선 탓」이 하나 이상 | **조건부 통과.** 벗어난 지표는 지불 수정 뒤의 게임 상태 문제로 따로 다룬다 |
| 7 | 그 밖 | **숫자 조정 후 재시험.** 한 번만. 같은 기준으로도 5 · 6이 안 되면 버림 |

통과여도 실제 적용(수비 규칙, 지불 수정 각각)은 사용자가 승인해야 한다.

### 3-5. 건물 값 지불의 효과 (판정하지 않고 보고)

r13과 `B`를 견준다: 경기 길이 분포(300초 미만 · 600초 이상 · 강제 종료 · 중앙값), 종족 승률, 채굴소 수(`buildingsPlacedByType`의 채굴소), 생산 수(`produced`). 환경과 날짜가 달라 차이를 지불 수정만의 효과로 단정하지 않는다.

### 3-6. 재시험

`B`는 다시 쓰고 켠 쪽 240판만 돈다. 갱신 간격이 `B`와 15% 넘게 다르면 `B`도 다시 잰다.

재시험에서 바꿀 값(하나의 방향만, 바꾼 것을 먼저 적고 돈다):

| 증상 | 조정 |
|---|---|
| 짧은 판이 덜 줄었거나 타워가 적음 | 저금 비율 0.5 → 0.7, 또는 시작 반경 4 → 5 |
| 긴 판 · 강제 종료 · 중앙값 초과 | 최소 적 2 → 3, 끝 대기 10 → 5초 |
| 중앙값만 420 미만 | 저금 비율 0.5 → 0.7 |

같은 60맵을 두 번 쓰므로 재시험 통과는 첫 통과보다 약한 근거라고 적는다.

## 4. 위험과 한계

| 위험 | 내용과 완화 |
|---|---|
| **경제가 오래 묶임** | 조건 시간이 42 ~ 62%라 빌드오더 · 광산이 오래 멈출 수 있다. 팀별 수비 시간 비율 · 최종 타일 · 생산 수를 `B`와 비교해 보고한다. 유닛 생산은 계속되고, 타워 2개 뒤에는 저금하지 않는다. 그래도 G3 · G4가 나빠지면 3-4의 조정 |
| **남는 골드** | 타워 2개가 있으면 업그레이드 · 연구가 멈춘 채 골드가 쌓일 수 있다. 「타워 2개면 멈춤 해제」는 **승인된 초안을 바꾸는 것**이라 넣지 않았다 |
| **채굴소 값이 생산에 밀림** | 채굴소 값(50 · 50 · 100)은 예약하지 않아, 유닛 생산이 골드를 계속 쓰면 점령이 20초 주기로 거듭 미뤄질 수 있다. 특히 초월. 채굴소 수를 r13과 비교해 보고한다 |
| **기준선이 느려짐** | 건물 값을 내면 건설이 늦고 생산이 줄어 `B` 자체가 길어질 수 있다. 3-3의 「기준선 탓」, 3-4의 2 · 3번으로 가른다 |
| 서로 수비 | 양 팀이 동시에 수비에 들어가 경기가 늘어질 수 있다. G3 · G4 |
| 길 막힘 | 타워가 통로를 막지 않게 1-3의 연결 확인. 헥스 거리는 장애물을 돌아가는 길이를 보지 않는다 |
| 한계 | **r13과 그 앞의 AI 대전 측정은 모두 건물이 공짜인 상태였다.** AI끼리의 결과, 타워 컨셉 2종은 목록에 없음, 시작 골드 400 고정. 사람 플레이 · 실기기는 확인 안 함 |

## 5. 우선순위와 분량

구현(game-programmer: 지불 수정 → 수비 규칙) → 확인 → 끔 · 켬 480판 → 작동 확인 → 판정. 경기 시간 약 4시간(추정). 실제 게임 적용과 `GameSystemRules_AI.md` 반영은 이 문서의 범위 밖이다.

## 6. 결과 (2026-12-24)

| 항목 | 끔(건물 값만 냄) | 켬(수비 규칙) | 판정 |
|---|---|---|---|
| W-1 ~ W-4 | — | — | 모두 통과. 480판 오류 0, 갱신 간격 차이 −9.6% |
| G1 300초 미만 | 14 | 7 | 미달(p = 0.30) |
| G2 외곽형 300초 미만 | 8 | 2 | 통과 |
| G3 600초 이상 | 37 | 151 | 위반 |
| G4 강제 종료 | 23 | 138 | 위반 |
| G5 중앙값 | 435초 | 720초 | 위반 |
| G6 인간 · 정령 · 초월 승 | 113 · 76 · 51 | 113 · 56 · 71 | 기준선 탓 · 위반 · 보류 |
| G7 Blue 승 | 116 | 116 | 충족 |

- **3-4절의 결론: 3번 「필요성 판단 요청」.** 끈 쪽의 300초 미만이 14판으로 36판 이하다. G1 ~ G7은 보고만 하고, 4번 이하와 3-6절의 재시험은 해당하지 않는다.
- 끈 쪽은 경기 길이 목표 5개를 모두 만족한다. 대신 종족 승이 인간 70.6% · 초월 31.9%로 크게 기울었다. 원인은 [종족 균형 Research](../06_30_balancing-race-paid-buildings/Research.md)에서 조사했다.
- 수비 규칙 패치는 게임에 적용하지 않았다. 결과 폴더에 기록용으로만 있다.
- **사용자 결정(2026-12-24):** 수비 규칙은 넣지 않는다. 건물 값 지불은 게임에 넣었다([지불 수정](../06_20_ai-building-payment/Plan.md)). 종족 균형 조정은 [1 · 2차 결과](../11_10_balancing-race-paid-buildings-result/Testcase.md)가 「재조정」이다. *(종전 「사용자 결정 대기」)* 자세한 내용은 [결과 보고](../05_10_balancing-ai-defense-result/Testcase.md) 6절에 있다.

## 변경 이력

| 날짜 | 내용 |
|---|---|
| 2026-12-23 | 최초 작성. 사본 시험만 승인. 저장소 코드 변경 없음 |
| 2026-12-24 | 사용자 결정 반영(측정 전): 건물 값 지불 패치 추가, 끔 240 + 켬 240 새 측정, 판정 기준을 새 기준선 대비로 다시 고정, 대조 60판 삭제 |
| 2026-12-24 | 상태 줄과 6절 결과 추가(측정 뒤). 1 ~ 5절은 고치지 않음 |
