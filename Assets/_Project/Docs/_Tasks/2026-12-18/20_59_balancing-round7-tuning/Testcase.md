# 밸런싱 7라운드 결과 — 부분 되돌리기 + 타워 구조 교정 + 재측정 (2026-12-18)

## 목적

6라운드 보고서(`../17_40_balancing-round6-tuning/Testcase.md`) 6절 다음 제안을 사용자 승인으로 실행한 기록이다. 판정 규칙과 성능 최적화 코드는 건드리지 않았다.

- 브랜치: `codex/balancing` (기준 `df8546bc`, origin/main 동기화 확인 후 시작)
- 측정 조건 공통: AI vs AI 하네스, 8배속, 난이도 Normal, 시작 골드 맵 `InitialGold`(800 − 100 × 중립 광산 수), 체크포인트 600초·강제 판정 720초
- 교차(cross-r7): 종족 쌍 3개 × 컨셉 조합 8개 × 진영 교대 2 × 시드 세트 2 = **96경기**. 첫 48경기는 cross-r6과 동일 스펙(시드 2000/2100/2200대), 나머지 48경기는 신규 시드(6000/6100/6200대)로 같은 구조를 반복했다.
- 미러(mirror-r7): 3종족 × 12경기 = 36경기, 시드 1000~1011, 컨셉 인덱스 i%4 양쪽 동일 (mirror-r6과 동일 조건).
- 결과 원본: `Logs/cross-r7.*`, `Logs/mirror-r7.*` (Logs는 gitignore, 미커밋)
- 스모크 4경기로 컴파일·동작을 먼저 검증했다(전부 종료, 평균 634.1초, CS 오류 없음).
- **`Assets/_Project/Docs/StatsReference.md`는 이번 라운드에서 수정하지 않았다.** 밸런싱 확정 후 업데이트로 보류됐으며, 변경 수치는 이 보고서와 진행 기록에 남긴다. StatsReference의 현재 값은 6라운드 기준이므로 아래 조정분만큼 실제 설정과 어긋난다.

## 1. 원인 분석 (cross-r6 재분석)

- 강제 판정 27건은 성 공성 실패가 아니라 타일 교착이었다. 강제 경기 승자의 성 피해 중앙값 288, 패자 성 HP 중앙값 16,052로 성이 거의 안 깎인 채 타일 수로 갈렸다.
- Spirit-TowerElite 15/16은 타워 수치만이 원인이 아니었다. 타워 평균 1.81개 + EmberSpirit 335기·DustSpirit 147기의 싼 유닛 대량생산(경기당 32.6기, 전체 컨셉 1위)으로 타일을 넓혀 강제 판정승 8건을 가져가는 구조였고, 상대 컨셉이 약한 인간 컨셉(Human-RangedFire 4/16, Human-TowerEconomy 5/16 — 둘 다 중앙값 720초, 강제 판정 패배 8/9건)과 페어링돼 있었다.
- 공성 유닛은 Tank 0기, TorrentSpirit 0기로 비용 400의 예약이 해제 창에 밀려 생산 자체가 안 됐다.
- 인간 35.9%·초월 59.4%는 6라운드 인간 하향(비용 상향+공격 −4%)과 초월 상향(공격 +6%+정예 할인)이 겹친 과잉 교정이었다.

## 2. 조정 내용 (축별 커밋 분리, StatsReference 미수정)

| 커밋 | 축 | 내용 |
|---|---|---|
| `a0181e4f` | 인간 부분 되돌리기 | 1티어 비용 130→120(Pistoleer·LittleKnight), 2티어 250→240(Assault·SpearMan), 공격 절반 복원(Pistoleer 44→45, Sniper 134→137, LittleKnight 30→31, SpearMan 75→76, BattleAxe 111→113) |
| `168a6a7d` | 초월 부분 되돌리기 | 공격 +6%를 약 +3% 수준으로 환원(BearGuard 43→42, FoxMagician 108→105, LionKnight 65→63, RhinoBreaker 72→70, EagleArcher 43→42, RabbitTrickster 72→70, MushroomBomber 72→70), 정예 비용 할인 일부 환원(BearGuard 440→470, FoxMagician 150→155, LionKnight·RhinoBreaker 330→345, EagleArcher 260→275, MushroomBomber 310→335, BloomFairy 250→265) |
| `88ca9c25` | 타워 구조 | 정령 타워 건설 비용 250→300(인간 200·초월 225 유지), TowerElite 타워 건설 지연 Normal 45→60초·60→90초, 생산 패턴 [BoulderSpirit, DustSpirit]→[BoulderSpirit, BoulderSpirit, DustSpirit]로 정예 비중 상향·싼 유닛 비중 하향. 타워 공격력 210·HP 1050·쿨다운 5초는 유지 |
| `46d9653c` | 공성/강제 판정 | Tank·InfernoSpirit·TorrentSpirit 비용 400→350 (CannonCart 250 유지) |
| `aec5d039` | 약한 컨셉 빌드오더 | RangedFire 패턴 [Assault, Assault, Pistoleer]→[Pistoleer, Assault, Pistoleer], [Assault, Sniper, Assault]→[Pistoleer, Assault, Sniper]; TowerEconomy Gunsmith 지연 Normal 25→15초, 패턴 [Assault, Pistoleer]→[Pistoleer, Assault]; Spirit-Expansion 업그레이드 지연 Normal 15→10초·30→20초 |

길이 축 수치(성 HP 24000, 채굴 3.5골드/초)는 유지했다. 조정 폭은 6라운드 조정보다 작게 잡아 과교정을 피했다.

## 3. 교차 96경기 결과 (cross-r7)

| 측정 | 인간 | 정령 | 초월 | 중앙값 | 평균 | 종료 사유 |
|---|---|---|---|---|---|---|
| cross-r6 (96경기) | 23/64 (35.9%) | 35/64 (54.7%) | 38/64 (59.4%) | 485.6초 | 489.3초 | 성 파괴 69 + 강제 27 |
| cross-r7 전체 (96경기) | 34/64 (53.1%) | 30/64 (46.9%) | 32/64 (50.0%) | 449.1초 | 464.0초 | 성 파괴 73 + 강제 23 |
| cross-r7 첫 48 (r6 동일 스펙) | 17/32 (53.1%) | 15/32 (46.9%) | 16/32 (50.0%) | 408.2초 | 442.6초 | 성 파괴 36 + 강제 12 |
| cross-r7 신규 48 (신규 시드) | 17/32 (53.1%) | 15/32 (46.9%) | 16/32 (50.0%) | 515.4초 | 485.4초 | 성 파괴 37 + 강제 11 |

쌍별 (96경기 기준):

| 쌍 | 승패 | 중앙값 | 강제 판정 |
|---|---|---|---|
| 인간-정령 | 15-17 | 563.0초 | 12/32 |
| 인간-초월 | 19-13 | 397.0초 | 6/32 |
| 정령-초월 | 13-19 | 390.8초 | 5/32 |

- 경기시간 분포: 300초 미만 32/96, 300~420초 13, **420~540초(목표 구간) 12**, 540~600초 6, 600초 이상 33. 중앙값은 목표 구간이지만 분포는 여전히 이봉형이다(짧은 러시와 긴 교착 공존).
- 진영 승패는 Blue 51 / Red 45였다.
- 컨셉별 승률(각 16경기): Human-MassRush 6, Human-RangedFire 8, Human-SiegeTech 12, Human-TowerEconomy 8 / Spirit-TowerElite 13, Spirit-ElementalRush 6, Spirit-AreaAttrition 3, Spirit-Expansion 8 / Trans-ForestExpansion 9, Trans-MobilityAssassin 11, Trans-RegenHold 2, Trans-RangedHarass 10.
- 생산량은 한쪽 기준 경기당 평균 18.9기(양쪽 합산 37.8기)로 cross-r6(양쪽 합산 38.3기)와 비슷하다.
- 공성 생산은 Tank 3, CannonCart 26, InfernoSpirit 5, TorrentSpirit 3으로 Tank/Torrent가 0에서 벗어났으나 여전히 적다.

## 4. 미러 36경기 결과 (mirror-r7)

- 승패 Blue 15 / Red 21, 무승부 0 (인간 7-5, 정령 2-10, 초월 6-6). 중앙값 598.0초, 평균 509.6초, 성 파괴 19 + 강제 판정 17.
- 종족별 중앙값은 인간 286.7초, 정령 720.0초, 초월 690.5초로 정령·초월 미러 교착이 구조적으로 남았다.
- 60초 시점 타일 격차는 Red +3.2칸(표준편차 4.74, Red 우세 30/36)으로 mirror-r6의 +2.39칸보다 커졌다. 양쪽 성 HP 0인 경기 9/36, 생산·사망 수가 양 진영 같은 경기 19/36으로 거울상 성격은 유지되나, 정령 미러 Blue 2-10처럼 진영 잔존 편향이 표본에 다시 드러났다.
- 공성 생산 Tank 2, CannonCart 9, InfernoSpirit 5, TorrentSpirit 4.

## 5. 평가 — 목표 달성, 컨셉 격차는 잔존

- **중앙값 449.1초로 길이 목표(420~540초) 유지, 강제 판정 27→23건 감소, 종족 승률 인간 53.1%·정령 46.9%·초월 50.0%로 목표(47~53%) 경계에 진입했다.** 부분 되돌리기 폭이 적절해 반대 방향 과교정 없이 수렴했다. 첫 48과 신규 48의 종족 승률이 완전히 같아(53.1/46.9/50.0) 표본 안정성도 확인됐다.
- Spirit-TowerElite는 15/16→13/16으로 내려왔으나 여전히 지배적이다. 타워 2개 건설과 EmberSpirit 342기 대량생산(경기당 31.7기)은 구조 조정 후에도 유지됐고, 강제 판정 9/16이 여전히 승리의 절반 이상이다. 타워 비용·지연·패턴 조정만으로는 싼 유닛 물량 자체를 꺾지 못했다.
- 반대로 Human-SiegeTech가 7/16→12/16으로 급등했다. CannonCart 26기 생산과 인간 상향이 겹친 결과로, 중앙값 271.7초의 짧은 경기로 이긴다. Trans-RegenHold 2/16, Spirit-AreaAttrition 3/16은 여전히 약하다.
- 분포 이봉형(300초 미만 32, 600초 이상 33)과 인간-정령 중앙값 563.0초·강제 12/32가 긴 꼬리의 중심이다.
- AI 대전 결과이므로 사람 플레이 체감 검증이 별도로 필요하다. StatsReference는 밸런싱 확정 시점에 이 보고서 2절 수치로 일괄 동기화해야 한다.

## 6. 다음 제안

1. **컨셉 격차 정리**: TowerElite는 EmberSpirit 비용/생산시간 또는 타워 개수 상한 같은 물량 축 조정, SiegeTech는 CannonCart 비용/공격 소폭 하향, RegenHold·AreaAttrition은 빌드오더/패턴 재점검으로 컨셉 승률을 6~10/16 구간으로 모은다. 종족 수치는 이번 라운드 수준을 유지한다.
2. **이봉형 분포**: 짧은 경기(러시)와 긴 교착을 분리해, 초반 러시 억제와 후반 마무리(공성 생산 조건)를 따로 본다. Tank/Torrent 생산이 여전히 한 자릿수라 예약 해제 창의 공성 선두 예외를 검토한다.
3. **사람 체감 검증**: 현재 수치로 실제 플레이해 초반 속도·공성 체감·경기 길이를 확인한 뒤 다음 라운드 여부를 정한다.
4. **StatsReference 동기화**: 밸런싱 확정 시 6·7라운드 변경분을 한 번에 반영한다.

## 커밋 목록

- `a0181e4f` balance(r7-1): human partial revert - tier1 130->120 tier2 250->240 attack half restore
- `168a6a7d` balance(r7-2): transcendence partial revert - attack +6% to +3% level, elite cost partly back
- `88ca9c25` balance(r7-3): tower structure - spirit tower cost 250->300, TowerElite tower delays, elite pattern share up
- `46d9653c` balance(r7-4): siege cost 400->350 (Tank/Inferno/Torrent) to cut forced judgments
- `aec5d039` balance(r7-5): weak concept build orders - RangedFire/TowerEconomy pattern heads, Expansion upgrades faster
