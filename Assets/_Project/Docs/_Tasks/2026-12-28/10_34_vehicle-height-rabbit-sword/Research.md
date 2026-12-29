# Research — 타일에 묻힌 전차 · 대포 수레와 빨강 토끼의 검

전차와 대포 수레는 바퀴 아래쪽이 타일 속에 묻혀 있습니다. 빨강 팀 토끼(RabbitTrickster)는 파랑 팀 검을 들고 있습니다. 이 문서는 왜 그런지 조사한 결과입니다. 고친 방법은 [Plan.md](Plan.md)에 있습니다.

**현재 상태 (2026-12-28 KST):** 파일은 고쳤다. **Unity에서는 아직 아무것도 확인하지 않았다.** 확인할 것은 [Plan 5절](Plan.md)에 있다.

**기준:** 커밋 `b69053b9`. **조사 방법:** 프리팹 · 설정 · 애니메이션 파일을 읽고, 같은 값으로 모델을 게임 카메라 각도(55도)에서 따로 그려 비교했다. Unity 화면이 아니다. 경로는 `Assets/_Project/` 기준이다.

---

## 1. 전차 · 대포 수레 높이

유닛 기준점은 `GameConfig.UnitYOffset` 0.15에 놓이고, 타일 윗면은 0.05다. 그래서 몸통 바닥이 기준점보다 0.10 아래(-0.10)에 있어야 타일에 딱 닿는다.

| 유닛 | 몸통 바닥(`UnitEffectConfig` footOffset y) | 타일 윗면보다 | 키 | 묻힌 비율 |
|---|---|---|---|---|
| Tank | -0.2586546 | 0.1587 아래 | 0.521 | 약 30% |
| CannonCart | -0.2677598 | 0.1678 아래 | 0.530 | 약 32% |
| (비교) Pistoleer | -0.0994428 | 거의 0 | 0.342 | 0% |

- 원인은 프리팹의 몸통(`Unit_*_Mesh`) 높이가 0인 것이다. 모델의 중심이 몸 가운데라서 아래 절반이 기준점 밑으로 내려간다.
- 두 유닛의 공격 애니메이션은 시간 재기용 빈 항목만 움직인다. 몸통 높이를 덮어쓰지 않으므로 프리팹 값을 바꾸면 그대로 보인다.
- 파랑 · 빨강 프리팹의 값은 같다.

### 1-1. 높이와 함께 움직여야 하는 값

| 값 | 쓰는 곳 | 처리 |
|---|---|---|
| 프리팹 `VfxSpawnPoint` | 총구 이펙트와 투사체 출발점(`UnitView`) | 몸통과 같은 만큼 올린다 |
| `UnitEffectConfig` footOffset y | 화상 · 독 · 힐이 붙는 발밑(`EffectManager`, `VfxPoolItem`) | 새 바닥 높이로 맞춘다 |
| `UnitEffectConfig` height · radius | 상태 이펙트 크기, 번개가 닿는 가슴 높이 | 몸 크기는 그대로라 바꾸지 않는다 |

`claude/vinetower-small-thorns` 브랜치(`eba5f9a9`)의 가시 크기 배율은 radius만 읽는다. 이번 변경의 영향을 받지 않고, 바꾸는 파일도 겹치지 않는다.

## 2. 빨강 토끼의 검

- `Unit_RabbitTrickster_Red.prefab`의 검이 `mat_rabbitsword_blue`를 쓴다.
- 빨강 재질 `mat_rabbitsword_red`와 그 그림은 이미 있고, 쓰는 곳이 없었다. 두 재질은 이름과 그림만 다르다.
- 무기를 든 다른 유닛(LionKnight, LittleKnight, BattleAxe, SpearMan, BearGuard, EagleArcher)은 팀별 재질이 맞게 들어 있다.
- 눈에 띄게 다른 곳은 손잡이 보석 색이다. 게임 크기에서는 거의 안 보인다.
