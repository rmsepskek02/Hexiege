# 밸런싱 컨셉 격차 교정 결과 — 컨셉 데이터만 조정, 목표 미달 (2026-12-18)

## 목적

7라운드 보고서(`../20_59_balancing-round7-tuning/Testcase.md`)의 컨셉 격차(Spirit-TowerElite 13/16, Human-SiegeTech 12/16, Trans-RegenHold 2/16, Spirit-AreaAttrition 3/16)를 줄이기 위한 마지막 교정이다. **종족 유닛/건물 수치는 전혀 건드리지 않았고, 컨셉 데이터(AI 시나리오 `AIScenarioConfig_Human/Spirit/Transcendence.asset`)의 빌드오더 지연·생산 패턴만 수정했다.** 판정 규칙과 성능 최적화 코드도 건드리지 않았다.

- 브랜치: `codex/balancing` (기준 `e1a8f30f`, main=origin 동기화 확인 후 시작)
- 측정 조건 공통: AI vs AI 하네스, 8배속, 난이도 Normal, 시작 골드 맵 `InitialGold`(800 − 100 × 중립 광산 수), 체크포인트 600초·강제 판정 720초
- 교차(cross-r8): 종족 쌍 3개 × 컨셉 조합 8개 × 진영 교대 2 × 시드 세트 2 = **96경기**. 첫 48경기는 cross-r7과 동일 스펙(시드 2000/2100/2200대), 나머지 48경기는 신규 시드(7000/7100/7200대)로 같은 구조를 반복했다. 단, 93경기 완료 시점에 Unity 배치 프로세스가 이상 종료돼(exit 기록 없음) 남은 3경기만 cross-r8b로 재실행해 합산했다.
- 미러(mirror-r8): 3종족 × 12경기 = 36경기, 시드 1000~1011, 컨셉 인덱스 i%4 양쪽 동일 (mirror-r7과 동일 조건).
- 결과 원본: `Logs/cross-r8.*`, `Logs/cross-r8b.*`, `Logs/mirror-r8.*` (Logs는 gitignore, 미커밋)
- 스모크 4경기로 동작을 먼저 검증했다(전부 종료, 평균 586.3초, CS 오류 없음).
- **`Assets/_Project/Docs/StatsReference.md`는 이번 라운드에서도 수정하지 않았다.** 종족 수치를 바꾸지 않았으므로 StatsReference와의 어긋남은 7라운드 보고서 2절 기록 그대로다.

## 1. 원인 분석 (cross-r7 재분석)

- 컨셉 페어링은 고정 구조다. 컨셉마다 상대 컨셉 4종과 각 4경기씩 붙으므로 컨셉 승률은 매치업 구성이 크게 좌우한다.
- Spirit-TowerElite 13/16은 타워 평균 1.81개 + EmberSpirit 342기(경기당 21기) 대량생산으로 타일을 넓혀 강제 판정승 9/16을 가져가는 구조였고, 최종 골드 평균 447로 골드가 남아돌았다. Ember 라인은 누적 지연 약 185초에 시작된다.
- Human-SiegeTech 12/16은 CannonCart 26기와 LittleKnight 119기로 중앙값 271.7초의 짧은 성 파괴 승리였다.
- Trans-RegenHold 2/16은 성 피해 중앙값 1,190으로 공성이 사실상 없었고, PrimalDen 누적 지연 약 145초 + 패턴 선두 RhinoBreaker(345골드) 예약 때문에 Rhino/Bear 생산이 0기였다. BloomFairy 46기(경기당 2.9기)로 힐러 비중도 높았다.
- Spirit-AreaAttrition 3/16은 패턴 선두의 비싼 유닛(InfernoSpirit 350, TorrentSpirit 350) 예약에 막혀 StreamSpirit 6기, TorrentSpirit 3기만 생산됐다.

## 2. 조정 내용 (축별 커밋 분리, 컨셉 데이터만)

지연은 Normal 기준이며 Easy/Hard도 같은 비율로 조정했다. 지연은 직전 스텝 성공 후 간격이라 누적 지연이 실제 타이밍을 정한다.

| 커밋 | 축 | 내용 |
|---|---|---|
| `62915e30` | 강한 컨셉 템포 하향 | TowerElite: 타워 지연 60→90초·90→120초, TerraForge 30→45초, FireSpire(Ember 라인) 25→60초, 땅 패턴 [Boulder, Boulder, Dust]→[Boulder, Boulder, Boulder, Dust]. SiegeTech: TrainingCamp 15→30초, VehicleBay 15→30초, WarAcademy 25→35초. MobilityAssassin: PrimalDen 30→45초, 패턴 [Rhino, Rabbit, Rabbit]→[Rhino, Rhino, Rabbit], [Eagle, Fox]→[Eagle, Eagle, Fox]. RangedHarass: FeralDen 45→60초, SporePatch 30→45초, 패턴 [Eagle, Fox, Fox]→[Eagle, Eagle, Fox] |
| `53a18b92` | 약한 컨셉 상향 | RegenHold: HealShrine 15→10초, FloralNursery 15→10초, MagicBuilding 25→15초, PrimalDen 30→10초, 패턴 [Bloom, Mushroom]→[Bloom, Mushroom, Mushroom], [Rhino, Rabbit]→[Rabbit, Rhino, Rabbit]. AreaAttrition: Research 30→15초, TidalNexus 15→10초, OceanicHeart 15→10초, 두 번째 MagicBuilding 30→15초, 패턴 선두를 싼 유닛으로 교체([Flame, Ember]→[Ember, Flame], [Inferno, Flame, Flame]→[Flame, Inferno, Flame], [Torrent, Stream, Stream]→[Stream, Torrent, Stream]) |
| `a1e2d6f1` | 중하위 컨셉 상향 | MassRush: WarAcademy 25→15초, Armory 25→15초, HumanBarracks 15→10초, WeaponForge 30→20초, 패턴 선두 LittleKnight/SpearMan/Pistoleer로 교체. ElementalRush: TidalNexus 30→15초, StoneMound 25→15초, 패턴 선두 Ember/Flame/Tide로 교체 |

diff는 `AIScenarioConfig` 3파일뿐이며 종족 수치·StatsReference 무변경을 확인했다.

## 3. 교차 96경기 결과 (cross-r8 + cross-r8b)

| 측정 | 인간 | 정령 | 초월 | 중앙값 | 평균 | 종료 사유 |
|---|---|---|---|---|---|---|
| cross-r7 전체 (96경기) | 34/64 (53.1%) | 30/64 (46.9%) | 32/64 (50.0%) | 449.1초 | 464.0초 | 성 파괴 73 + 강제 23 |
| cross-r8 전체 (96경기) | 37/64 (57.8%) | 22/64 (34.4%) | 37/64 (57.8%) | 348.5초 | 429.1초 | 성 파괴 74 + 강제 22 |
| cross-r8 첫 48 (r7 동일 스펙) | 19/32 (59.4%) | 12/32 (37.5%) | 17/32 (53.1%) | 489.1초 | 463.5초 | 성 파괴 37 + 강제 11 |
| cross-r8 신규 48 (신규 시드) | 18/32 (56.2%) | 10/32 (31.2%) | 20/32 (62.5%) | 288.5초 | 394.8초 | 성 파괴 37 + 강제 11 |

쌍별 (96경기 기준):

| 쌍 | 승패 | 중앙값 | 강제 판정 |
|---|---|---|---|
| 인간-정령 | 19-13 | 522.6초 | 12/32 |
| 인간-초월 | 18-14 | 281.6초 | 7/32 |
| 정령-초월 | 9-23 | 312.8초 | 3/32 |

- 경기시간 분포: 300초 미만 42/96, 300~420초 12, **420~540초(목표 구간) 10**, 540~600초 2, 600초 이상 30. 이봉형이 더 심해졌고 짧은 경기가 늘었다.
- 진영 승패는 Blue 44 / Red 52였다.
- 컨셉별 승률(각 16경기): Human-MassRush 8, Human-RangedFire 6, Human-SiegeTech 15, Human-TowerEconomy 8 / Spirit-TowerElite 12, Spirit-ElementalRush 1, Spirit-AreaAttrition 3, Spirit-Expansion 6 / Trans-ForestExpansion 7, Trans-MobilityAssassin 12, Trans-RangedHarass 9, Trans-RegenHold 9.
- 생산량은 한쪽 기준 경기당 평균 17.3기(양쪽 합산 34.6기)로 cross-r7(양쪽 합산 37.8기)보다 줄었다.
- 공성 생산은 Tank 1, CannonCart 30, InfernoSpirit 4, TorrentSpirit 2였다.

## 4. 미러 36경기 결과 (mirror-r8)

- 승패 Blue 17 / Red 19, 무승부 0 (인간 4-8, 정령 6-6, 초월 7-5). 중앙값 496.6초, 평균 473.5초, 성 파괴 26 + 강제 판정 10.
- 종족별 중앙값은 인간 311.1초, 정령 542.7초, 초월 598.9초로 mirror-r7(286.7/720.0/690.5초)보다 교착이 줄었다.
- 60초 시점 타일 격차는 Red +1.78칸(표준편차 3.61, Red 우세 31/36)으로 mirror-r7의 +3.2칸보다 줄었다. 양쪽 성 HP 0인 경기 11/36, 생산·사망 수가 양 진영 같은 경기 18/36.
- 공성 생산 Tank 1, CannonCart 11, InfernoSpirit 4, TorrentSpirit 2.

## 5. 평가 — 목표 미달, 컨셉 격차는 일부만 개선

- **중앙값 348.5초로 길이 목표(420~540초)를 밑돌았고, 종족 승률 인간 57.8%·정령 34.4%·초월 57.8%로 목표(47~53%)를 벗어났다.** 강제 판정은 23→22건으로 거의 그대로다. 7라운드의 수렴 상태를 컨셉 조정만으로 유지하지 못했다.
- 개선된 컨셉: Trans-RegenHold 2/16→9/16(성 피해 중앙값 1,190→9,555, MushroomBomber 42→74기), Human-MassRush 6/16→8/16, Spirit-TowerElite 13/16→12/16(EmberSpirit 342→250기, 강제 판정승 9→5건).
- 악화된 컨셉: Human-SiegeTech 12/16→15/16(CannonCart 26→30기 — TrainingCamp/VehicleBay 지연이 오히려 초반 골드 소모를 줄여 공성 템포를 도운 것으로 보인다), Trans-MobilityAssassin 11/16→12/16, Spirit-ElementalRush 6/16→1/16(싼 패턴 선두가 TideSpirit 133→170기 물량으로 바뀌며 성 피해 중앙값이 무너짐), Spirit-AreaAttrition 3/16 유지, Spirit-Expansion 8/16→6/16.
- 정령 붕괴(46.9%→34.4%)는 TowerElite를 제외한 정령 컨셉 3종이 인간·초월 러시 컨셉에 짧게 무너지는 구조이며, 정령-초월 9-23이 핵심이다.
- 지연을 늘리는 템포 하향은 골드 예약·소모 타이밍을 바꿔 오히려 강해질 수 있고, 싼 패턴 선두는 물량만 늘리고 질을 떨어뜨릴 수 있음을 확인했다. 컨셉 데이터만으로는 강한 컨셉의 핵심 축(CannonCart·Ember 물량 자체)을 꺾기 어렵다.
- AI 대전 결과이므로 사람 플레이 체감 검증이 별도로 필요하다.

## 6. 다음 제안

1. **되돌리기 검토**: 7라운드 상태(e1a8f30f)가 목표 달성 상태였으므로, 이번 컨셉 교정 3커밋 중 RegenHold/MassRush 상향만 남기고 나머지를 되돌리는 선택지를 먼저 검토한다.
2. **컨셉 격차의 본질**: SiegeTech·TowerElite·MobilityAssassin의 강함은 빌드오더가 아니라 핵심 유닛(CannonCart, EmberSpirit, RabbitTrickster)의 비용·생산시간·이동속도 축에 있어, 종족 수치 조정을 허용할 때만 직접 다룰 수 있다.
3. **사람 체감 검증**: 현재 수치로 실제 플레이해 초반 속도·공성 체감·경기 길이를 확인한 뒤 다음 라운드 여부를 정한다.
4. **StatsReference 동기화**: 밸런싱 확정 시 6·7라운드 변경분을 한 번에 반영한다(이번 라운드는 종족 수치 무변경).

## 커밋 목록

- `62915e30` balance(r8-1): temper strong concepts - TowerElite tower/Ember delays, SiegeTech/Mobility/RangedHarass tempo
- `53a18b92` balance(r8-2): buff weak concepts - RegenHold/AreaAttrition earlier upgrades, cheap pattern heads
- `a1e2d6f1` balance(r8-3): buff mid-weak concepts - MassRush/ElementalRush earlier upgrades, cheap pattern heads
