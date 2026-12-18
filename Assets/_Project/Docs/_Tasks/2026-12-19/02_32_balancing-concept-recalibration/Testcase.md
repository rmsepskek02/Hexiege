# 밸런싱 컨셉 재교정 결과 — 잘못된 교정 되돌리기 + 개선분 유지, 목표 경계 회복 (2026-12-19)

## 목적

컨셉 격차 교정 보고서(`../../2026-12-18/23_50_balancing-concept-gap-tuning/Testcase.md`)의 교정이 잘못됐다는 사용자 지시로 다시 교정해 테스트한 기록이다. **종족 유닛/건물 수치는 건드리지 않았고, 컨셉 데이터(AI 시나리오 `AIScenarioConfig_Human/Spirit/Transcendence.asset`)만 수정했다.** 판정 규칙과 성능 최적화 코드도 건드리지 않았다.

- 브랜치: `codex/balancing` (기준 `1cee5958`, main=origin 동기화 확인 후 시작)
- 측정 조건 공통: AI vs AI 하네스, 8배속, 난이도 Normal, 시작 골드 맵 `InitialGold`(800 − 100 × 중립 광산 수), 체크포인트 600초·강제 판정 720초
- 교차(cross-r9): 종족 쌍 3개 × 컨셉 조합 8개 × 진영 교대 2 × 시드 세트 2 = **96경기**. 첫 48경기는 cross-r8과 동일 스펙(시드 2000/2100/2200대), 나머지 48경기는 신규 시드(8000/8100/8200대)로 같은 구조를 반복했다.
- 미러(mirror-r9): 3종족 × 12경기 = 36경기, 시드 1000~1011, 컨셉 인덱스 i%4 양쪽 동일 (mirror-r8과 동일 조건).
- 결과 원본: `Logs/cross-r9.*`, `Logs/mirror-r9.*` (Logs는 gitignore, 미커밋)
- 스모크 4경기로 동작을 먼저 검증했다(전부 종료, 평균 428.0초, CS 오류 없음).
- **`Assets/_Project/Docs/StatsReference.md`는 이번 라운드에서도 수정하지 않았다.** 종족 수치를 바꾸지 않았으므로 StatsReference와의 어긋남은 7라운드 보고서 2절 기록 그대로다.

## 1. 원인 분석 (cross-r7/r8 재분석)

- Human-SiegeTech 12/16→15/16: TrainingCamp/VehicleBay/WarAcademy 지연을 늘린 것이 오히려 초반 골드 소모를 줄여 CannonCart 26→30기, 경기당 생산 총량 12.8→10.2기로 공성 밀도가 올랐다. 지연으로 템포를 낮추는 방식은 골드 예약·소모 타이밍을 바꿔 강해지는 역효과가 있다.
- Spirit-ElementalRush 6/16→1/16: 싼 패턴 선두(TideSpirit/EmberSpirit)가 골드를 계속 소진해 StreamSpirit 55→6기로 질이 붕괴했고, TideSpirit만 133→170기로 늘었다. 싼 선두는 물량만 늘리고 핵심 유닛 생산을 막는다.
- Spirit-AreaAttrition 3/16→3/16으로 무개선, Trans-MobilityAssassin 11/16→12/16으로 역효과였다. Spirit-TowerElite 13/16→12/16 소폭 개선이었으나 정령 전체가 46.9%→34.4%로 붕괴한 상태에서는 복원이 필요했다.
- 개선이 확인된 것은 Trans-RegenHold 2/16→9/16(성 피해 중앙값 1,190→9,555, MushroomBomber 42→74기)과 Human-MassRush 6/16→8/16뿐이었다.

## 2. 조정 내용 (축별 커밋 분리, 컨셉 데이터만)

7라운드 목표 달성 상태로 되돌리되 RegenHold·MassRush 상향만 남겼다. 검증: 7라운드 커밋 `e1a8f30f` 대비 diff가 Human(MassRush)·Transcendence(RegenHold) 2파일뿐이고 Spirit 파일은 7라운드와 동일하다.

| 커밋 | 축 | 내용 |
|---|---|---|
| `40e4a247` | 강한 컨셉 템포 지연 되돌리기 | TowerElite 타워 지연 90→60초·120→90초, TerraForge 45→30초, FireSpire 60→25초, 땅 패턴 [Boulder×3, Dust]→[Boulder, Boulder, Dust]. SiegeTech TrainingCamp 30→15초, VehicleBay 30→15초, WarAcademy 35→25초. MobilityAssassin PrimalDen 45→30초, 패턴 Rhino/Eagle 비중 복원. RangedHarass FeralDen 60→45초, SporePatch 45→30초, 패턴 Eagle 비중 복원 |
| `3a37314f` | 약한 컨셉 싼 선두 되돌리기 | AreaAttrition Research 15→30초, TidalNexus/OceanicHeart 10→15초, 두 번째 MagicBuilding 15→30초, 패턴 선두 Flame/Inferno/Torrent로 복원. ElementalRush TidalNexus 15→30초, StoneMound 15→25초, 패턴 선두 Flame/Inferno/Stream으로 복원. RegenHold·MassRush 상향은 유지 |

diff는 `AIScenarioConfig` 파일뿐이며 종족 수치·StatsReference 무변경을 확인했다.

## 3. 교차 96경기 결과 (cross-r9)

| 측정 | 인간 | 정령 | 초월 | 중앙값 | 평균 | 종료 사유 |
|---|---|---|---|---|---|---|
| cross-r7 전체 (96경기) | 34/64 (53.1%) | 30/64 (46.9%) | 32/64 (50.0%) | 449.1초 | 464.0초 | 성 파괴 73 + 강제 23 |
| cross-r8 전체 (96경기) | 37/64 (57.8%) | 22/64 (34.4%) | 37/64 (57.8%) | 348.5초 | 429.1초 | 성 파괴 74 + 강제 22 |
| cross-r9 전체 (96경기) | 30/64 (46.9%) | 33/64 (51.6%) | 33/64 (51.6%) | 420.6초 | 469.3초 | 성 파괴 69 + 강제 27 |
| cross-r9 첫 48 (r8 동일 스펙) | 15/32 (46.9%) | 19/32 (59.4%) | 14/32 (43.8%) | 414.4초 | 456.0초 | 성 파괴 36 + 강제 12 |
| cross-r9 신규 48 (신규 시드) | 15/32 (46.9%) | 14/32 (43.8%) | 19/32 (59.4%) | 507.1초 | 482.5초 | 성 파괴 33 + 강제 15 |

쌍별 (96경기 기준):

| 쌍 | 승패 | 중앙값 | 강제 판정 |
|---|---|---|---|
| 인간-정령 | 17-15 | 714.7초 | 15/32 |
| 인간-초월 | 13-19 | 371.3초 | 7/32 |
| 정령-초월 | 18-14 | 411.3초 | 5/32 |

- 경기시간 분포: 300초 미만 30/96, 300~420초 18, **420~540초(목표 구간) 8**, 540~600초 6, 600초 이상 34. 중앙값은 목표 하한에 걸렸지만 이봉형 분포는 그대로다.
- 진영 승패는 Blue 42 / Red 54였다.
- 컨셉별 승률(각 16경기): Human-MassRush 4, Human-RangedFire 5, Human-SiegeTech 10, Human-TowerEconomy 11 / Spirit-TowerElite 11, Spirit-ElementalRush 8, Spirit-AreaAttrition 4, Spirit-Expansion 10 / Trans-ForestExpansion 5, Trans-MobilityAssassin 12, Trans-RangedHarass 10, Trans-RegenHold 6.
- 생산량은 한쪽 기준 경기당 평균 19.0기(양쪽 합산 38.0기)로 cross-r7(37.8기)과 비슷하고 cross-r8(34.6기)보다 회복됐다.
- 공성 생산은 Tank 1, CannonCart 19, InfernoSpirit 2, TorrentSpirit 3이었다.

## 4. 미러 36경기 결과 (mirror-r9)

- 승패 Blue 15 / Red 20, 무승부 1 (인간 7-5, 정령 5-6+무1, 초월 3-9). 중앙값 543.3초, 평균 498.2초, 성 파괴 22 + 강제 판정 13(타일 12 + 킬 1) + 무승부 1.
- 종족별 중앙값은 인간 399.2초, 정령 678.6초, 초월 509.6초였다.
- 60초 시점 타일 격차는 Red +2.56칸(표준편차 2.59, Red 우세 30/36)으로 mirror-r8의 +1.78칸보다 커졌다. 양쪽 성 HP 0인 경기 7/36, 생산·사망 수가 양 진영 같은 경기 16/36.
- 공성 생산 Tank 1, CannonCart 9, InfernoSpirit 4, TorrentSpirit 3.

## 5. 평가 — 목표 경계 회복, 컨셉 극단 완화

- **중앙값 420.6초로 길이 목표(420~540초) 하한에 진입했고, 종족 승률 정령 51.6%·초월 51.6%는 목표(47~53%) 안, 인간 46.9%는 1승 차이로 경계 바로 아래다.** cross-r8의 붕괴(중앙값 348.5초, 정령 34.4%)는 해소됐고 7라운드 수준으로 회복됐다. 다만 강제 판정은 23→27건으로 늘었다.
- 컨셉 극단이 완화됐다: 최고 Trans-MobilityAssassin 12/16, 최저 Human-MassRush·Spirit-AreaAttrition 4/16으로 cross-r8(최고 15, 최저 1)과 cross-r7(최고 13, 최저 2)보다 구간이 좁아졌다.
- Human-SiegeTech 15/16→10/16(CannonCart 30→19기), Spirit-ElementalRush 1/16→8/16(StreamSpirit 6→52기)으로 잘못된 교정의 두 축이 모두 정상화됐다. 지연 늘리기와 싼 패턴 선두가 원인이라는 분석이 재현됐다.
- 유지한 상향 중 Trans-RegenHold는 6/16으로 7라운드 2/16보다 개선이 유지됐으나 cross-r8의 9/16보다는 낮다. Human-MassRush는 4/16으로 상향 효과가 재현되지 않았다(표본 변동 또는 ElementalRush 붕괴에 기대던 승리였던 것으로 보인다).
- 첫 48과 신규 48에서 정령·초월 승률이 정반대로 갈려(59.4/43.8 ↔ 43.8/59.4) 시드 표본 변동이 크다. 인간은 두 세트 모두 46.9%로 일관되게 경계 아래다.
- 인간-정령 쌍은 중앙값 714.7초, 강제 판정 15/32로 긴 교착의 중심이다.
- AI 대전 결과이므로 사람 플레이 체감 검증이 별도로 필요하다.

## 6. 다음 제안

1. **현재 상태 유지 검토**: 목표 경계 수준이므로 추가 컨셉 조정보다 사람 체감 검증을 먼저 한다. 지연 늘리기·싼 패턴 선두 방식은 역효과가 확인됐으니 재사용하지 않는다.
2. **인간 소폭 상향이 필요하면**: MassRush/RangedFire(4~5/16)의 빌드오더를 보되, 골드 소모를 줄이는 지연 방식이 아닌 핵심 유닛 비중 조정으로 접근한다.
3. **강제 판정·이봉형**: 인간-정령 교착(강제 15/32)과 공성 생산 부족(Tank 1기)이 원인이라, 예약 해제 창의 공성 선두 예외 같은 구조 축이 컨셉 조정보다 유효하다.
4. **StatsReference 동기화**: 밸런싱 확정 시 6·7라운드 변경분을 한 번에 반영한다(이번 라운드는 종족 수치 무변경).

## 커밋 목록

- `40e4a247` balance(r9-1): revert r8 strong-concept tempo delays - delay cut early gold spend and backfired (SiegeTech 12->15, Mobility 11->12)
- `3a37314f` balance(r9-2): revert r8 AreaAttrition/ElementalRush cheap pattern heads - Elemental collapsed 6->1 (Stream 55->6), Area unchanged 3->3; keep RegenHold/MassRush buffs
