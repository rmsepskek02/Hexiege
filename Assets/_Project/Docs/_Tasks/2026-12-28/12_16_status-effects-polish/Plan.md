# Plan — 독 · 힐 · 화상 이펙트를 새 모습으로 바꾸기

독에 걸린 유닛은 머리와 어깨에서 끈끈한 독이 흘러내리고, 회복하는 유닛은 입체 잎과 꽃이 몸을 돌며 올라가고, 불에 덴 유닛은 몸이 검게 그을립니다. 셋 다 몸 둘레에 색이 다른 얇은 선이 생겨 누가 걸렸는지 바로 보입니다. 보이는 모습만 바꾸고 피해량, 회복량, 지속 시간은 그대로입니다. 조사 결과는 [Research.md](Research.md)에 있습니다.

**제거하는 기존 로직:** 없다. 옛 프리팹 3개와, 같은 날 먼저 넣었던 독(v2)도 지우지 않았다.

**현재 상태 (2026-12-28 KST):** 브랜치 `claude/status-effects-polish`에 넣었다. main에는 넣지 않았다. **Unity에서 열어 보지 않았다. 컴파일 · 셰이더 · 화면 · 자동 검증 · 휴대폰 성능 모두 확인이 필요하다.**

**사용자 승인 (2026-12-28):** 「추천대로하면될거같아」(화상 · 힐), 「나와 다를 섞는것도 괜찮을거같은데?」(독), 「문서와 함께 넣어줘」(섞은 독 + 문서).

---

## 1. 새 모습

| 이펙트 | 몸 | 몸 둘레 | 테두리 |
|---|---|---|---|
| 독 | 머리 · 어깨가 보라색 독으로 덮이고 아래 끝이 갈라져 흘러내린다 | 방울이 떨어지고, 발밑에 자국이 잠깐 남고, 몸 옆 낮은 곳에서 옅은 김이 난다 | 보라 |
| 힐 | 가장자리에 초록 빛 | 입체 잎과 꽃이 돌며 올라간다 | 초록 |
| 화상 | 얼룩덜룩하게 그을린다 | 몸 위에 작은 불꽃, 연기, 불티 | 끊어졌다 이어지는 잔불 |

- 힐이 독이나 화상과 함께 걸리면 몸과 테두리를 0.8초마다 번갈아 보여 준다.
- 무기에는 독이 묻지 않는다. 테두리는 무기에도 생긴다.

## 2. 바꾸는 파일

경로는 `Assets/_Project/` 기준이다. 근거 규칙은 모두 [유닛 규칙](../../../GameSystemRules/GameSystemRules_Units.md) 규칙 34(지속 효과는 서버가 정하고 화면은 보여 주기만 한다)이고, 독은 규칙 40, 화상은 규칙 41도 따른다.

| # | 파일 | 하는 일 |
|---|---|---|
| A | `Shaders/StatusBody.shader`, `StatusBodyCommon.hlsl` | 유닛 위에 한 번 더 그려 빛 · 그을음 · 흘러내리는 독을 얹는다. 독 계산은 독 재질에서만 한다 |
| B | `Shaders/StatusOutline.shader` | 테두리 선 |
| C | `Shaders/StatusGroundMark.shader` | 바닥 자국. 유닛 몸이 보이는 곳은 피해서 그린다 |
| D | `Scripts/Presentation/Effects/StatusBodyOverlay.cs` | 이펙트가 시작되면 재질을 덧붙이고, 끝나면 뗀다. 원래 재질은 건드리지 않는다 |
| E | `VfxPoolItem.cs`, `VfxPoolItem.TimedDamage.cs`, `EffectManager.cs`, `EffectPreset.cs`, `UnitEffectConfig.cs` · `.asset` | D를 부르고, 파티클이 나오는 자리를 몸통 폭에 맞춘다. 테두리만 끄는 스위치를 둔다 |
| F | `Assets/Editor/Tools/UnitOutlineNormalImporter.cs` | 유닛 모델을 가져올 때 테두리 방향과 몸 안에서의 높이를 적어 둔다 |
| G | `Prefabs/VFX/Units/vfx_mushroombomber_poison_v3`, `vfx_bloomfairy_heal_v2`, `vfx_infernospirit_burn_v3`와 재질 · 그림 · 모델 | 새 파티클. `Tools/AssetGen/status_effects/build_status_effects.py`가 만든다 |
| H | `EffectPreset_MushroomBomber_Poison`, `_BloomFairy_Heal`, `_InfernoSpirit_Burn` | 새 프리팹과 재질을 가리킨다. 독 · 화상은 몸에 가려지지 않게 카메라 쪽으로 1.75 당긴다 |
| I | `Assets/Editor/Tools/Combat/RunUnitActionSelfValidation*.cs` | 자동 검증 `[STATUS ST-1]`~`[STATUS ST-6]`과 바뀐 기대값 |
| J | `Docs/Assets/VFXSFXList.md`, `VFXSFXGuide.md` | 지금 쓰는 프리팹과 만드는 조건 |

독의 당김은 2026-10-26에 「끔」으로 정했던 값이다. 그때는 방울이 몸 둘레를 도는 모습이었고, 새 독은 방울이 몸 앞으로 흘러내려야 해서 켰다.

## 3. 바꾸지 않는 것

- 피해 · 회복 · 지속 시간 · 네트워크 · 서버 판정
- 유닛의 원래 재질, 팀 색, 애니메이션
- 피가 줄어든 정도를 보여 주는 표시(유닛 HP 바)는 이 작업에 넣지 않았다

## 4. 위험 요소

- **처음 열 때 오래 걸릴 수 있다.** 유닛 모델에 새 값을 적느라 Unity가 모델을 모두 다시 가져온다. 한 번뿐이다.
- **휴대폰 부담.** 효과가 걸린 유닛은 모델을 2번 더 그린다(테두리를 끄면 1번). 섞은 독은 이 횟수를 늘리지 않는다. 대신 김 · 방울 · 자국이 더해져 한 유닛에 동시에 나오는 조각이 최대 6개에서 20개로 는다(화상은 29개). 실제 프레임은 재 봐야 안다.
- **넓은 유닛이 많이 겹치면** 옅은 김이 포개져 보라색이 짙어 보일 수 있다.
- **걸어가는 유닛의 바닥 자국**은 유닛을 따라 움직인다. 상태 이펙트는 유닛을 따라가게 만드는 것이 규칙이라서다. 1초쯤 만에 사라지지만 거슬리면 조정한다.
- **뼈 없는 새 유닛**을 만들면 F의 목록에 이름을 더해야 독이 보인다. 빠지면 ST-5가 알려 준다.

## 5. 되돌리는 방법

| 하고 싶은 것 | 방법 |
|---|---|
| 셋 다 옛 이펙트로 | `python Tools/AssetGen/status_effects/build_status_effects.py --restore` |
| 독만 먼저 넣었던 방울(v2)로 | `python Tools/AssetGen/status_effects/build_status_effects.py --poison-v2` |
| 다시 새 모습으로 | 같은 명령을 뒤에 아무것도 붙이지 않고 실행 |
| 테두리만 끄기 | `UnitEffectConfig` 「Status Outline Enabled」 끄기 |

되돌린 뒤에는 자동 검증의 독 · 힐 · 화상 항목이 실패하는 것이 정상이다. 새 모습을 기준으로 검사하기 때문이다.

## 6. Unity 확인 목록 — 모두 아직 안 함

| # | 할 일 | 정상이면 | 결과 |
|---|---|---|---|
| 1 | Unity로 열고 모델을 다시 가져오는 동안 기다린다 | Console에 빨간 오류가 없다. 특히 StatusBody · StatusOutline · StatusGroundMark | |
| 2 | 메뉴 `Hexiege/Combat/Run Full Regression Suite`를 돌린다 | `[STATUS ST-1]`~`[STATUS ST-6]`과 독 · 힐 · 화상 항목이 통과한다. ST-5만 실패하면 `Models/Units`를 Reimport하고 다시 돌린다 | |
| 3 | 버섯 폭탄병으로 적을 맞힌다 | 머리와 어깨에서 보라색 독이 흘러내리고, 방울이 떨어지고, 발밑에 자국이 남는다. 김은 몸 옆에서 옅게 나고 머리 위에 구름처럼 뭉치지 않는다 | |
| 4 | 독에 걸린 유닛이 걷고, 돌고, 공격하게 한다 | 몸의 독이 미끄러지지 않는다. 바닥 자국이 발 위에 그려지지 않는다 | |
| 5 | 꽃요정으로 회복시킨다 | 잎과 꽃이 돌며 올라가고 초록 선이 있다 | |
| 6 | 화염 정령으로 적을 맞힌다 | 몸이 그을리고 위에 작은 불꽃과 연기가 있다. 오라처럼 보이지 않는다 | |
| 7 | 토끼 · 사자 · 곰 · 전차 · 대포 수레에 걸어 본다 | 모두 잘 보이고 테두리가 끊기지 않는다. 전차 · 대포 수레에도 독이 묻는다 | |
| 8 | 파랑 팀과 빨강 팀에 각각 걸어 본다 | 팀이 구분된다 | |
| 9 | 힐과 독, 힐과 화상을 함께 건다 | 두 모습이 0.8초마다 번갈아 보인다 | |
| 10 | 효과가 끝나거나, 유닛이 죽거나, 게임을 다시 시작한다 | 독 · 빛 · 그을음 · 선이 남지 않는다 | |
| 11 | 멀티에서 참가한 쪽(화면이 뒤집힌 쪽)을 본다 | 같은 자리에 나온다 | |
| 12 | 휴대폰에서 20명쯤 엉켜 싸우며 걸리게 하고 프레임을 잰다. 독만 걸렸을 때(김 포함), 화상만 걸렸을 때, 테두리를 껐을 때를 견준다 | 독이 화상보다 느리지 않다. 눈에 띄게 끊기지 않는다 | |
| 13 | 휴대폰에서 선 굵기와 김을 본다 | 선이 거칠지 않고, 김이 얼룩져 보이지 않는다 | |

## 7. 테스트 항목 ↔ 진단 로그

독 · 화상은 `TimedDamageEffectChannel`, 힐은 Bloom 진단 로그에 남는다. 원래 있던 로그이고, 이번에 `RingFit`, `ViewPull`(독), `Stage=BodyOverlay`를 더했다. 에디터와 개발용 빌드에서만 나온다. 존속 제안은 `개발`이다.

| 항목 | 검색어 | 남기는 때 | 정상 판정 값 |
|---|---|---|---|
| 3, 6, 7 | `Stage=Play` | 이펙트 시작 때 1번 | `Visual=Poison`이면 `RecursivePS=3`, `Visual=Burn`이면 `RecursivePS=5`. 둘 다 `ViewPull=숫자`와 `RingFit=숫자`가 있다 |
| 3, 5, 6, 7 | `Stage=BodyOverlay` | 재질을 붙인 순간 1번 | `Renderers=1` 이상. 독은 `Body=Mat_VFX_StatusBody_PoisonDrip`. 테두리를 켰으면 `Outline=True` |
| 9 | `Stage=BodyOverlay` | 두 번째 효과가 붙은 순간 | `Stacked=2` |
| 10 | `Stage=StopEmitting` | 효과가 끝난 순간 | 시작한 수만큼 나온다. 재질을 뗀 결과는 자동 검증 ST-3 · ST-4가 본다 |
| 2 | `[STATUS ST-` | 자동 검증 때 | 실패 줄이 없다 |
| 4, 8, 11, 13 | 없음 | | 모양과 색을 눈으로 보는 항목이라 로그로 판정할 수 없다 |
| 12 | 없음 | | Unity Profiler나 휴대폰 프레임 표시로 잰다 |

