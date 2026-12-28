# Hexiege - 작업 이력

**문서 역할**
- **목적·질문:** 주요 완료 작업을 날짜와 근거로 찾아가는 마일스톤 인덱스다.
- **포함:** 완료 시점·핵심 결과·당시 확인 범위와 상세 링크.
- **제외·담당:** 현재 판정은 [현황](PROJECT_STATUS.md), 남은 일은 [ROADMAP](ROADMAP.md), 상세 실행은 [이력](History/ImplementationVerificationHistory.md)·기존 Task/Log.
- **원본·참조:** 완료 마일스톤의 이력 인덱스이며 과거 PASS를 현재 전체 수용으로 해석하지 않는다.
- **갱신:** 주요 작업이 완료될 때 짧은 행과 근거 링크를 추가한다. 기존 고유 원문·정정 경위는 보존하고 긴 재인계는 상세 이력으로 연결한다.

## 마일스톤 이력

아래는 해당 시점에 끝난 구현·문서화·분석 단계의 이력이다. 당시 OPEN/실기 대기는 현재 상태가 아니며 최신 수용은 [Status](PROJECT_STATUS.md)·[Matrix](Assets/UnitCombatAssetMatrix.md)를 따른다. 긴 실행 통계·커밋별 과정은 [직전 본문 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory)에 보존했다.

| 날짜 | 마일스톤 |
|---|---|
| 2026-12-28 | 수비 타워 시험 점검 8판 · 탐색 84판(게임은 그대로) — P1이 12분 강제 판정 42%로 멈춤 조건에 닿아 192판 중 84판에서 끝남. 통과한 팔 없음. 되찾은 비율 28 → 50 ~ 57%, 양 팀이 모두 6기 이상인 시간 19.7 → 8.7 ~ 10.3%, 길이 중앙 310 → 510 ~ 714초. 타워 체력 2100 · 3150의 효과는 보이지 않아 값은 올리지 않음. 유닛은 적을 만난 뒤 중앙 16 ~ 22초에 죽음. 다음 추천은 유닛 체력 조정안. [결과](_Tasks/2026-12-28/14_29_balancing-home-defense-result/Testcase.md) |
| 2026-12-28 | 수비 타워 조정안 문서 작성(계산만, 게임은 그대로) — 기우는 때는 1분 반 무렵이고 가장 먼저 벌어진 것은 손실 25판 · 생산 23판 · 땅 17판 · 광산 수 4판. 타워 체력 1050 → 2100(대안 3150)과 시험용 AI의 「밀리면 타워를 짓는다」 행동을 제안. 새 지표 「양 팀이 모두 6기 이상인 시간」의 지금 값은 13 ~ 17%(현재 게임 2%). 앞 결과 문서의 「약 2분에 기운다」도 정정. [Plan](_Tasks/2026-12-28/12_43_balancing-home-defense/Plan.md) |
| 2026-12-28 | 「전체 틀 밸런싱」 점검 16판 · 탐색 96판(게임은 그대로) — 채굴 10 · 유닛 값 ×0.65로 생산이 쉰 시간 88 → 24 ~ 29%, 4분 생존 유닛 팀당 3 → 7 ~ 11기. 대규모 전투가 이어지지는 않음: 1분 반 무렵 기운 뒤 진 쪽 유닛이 성 앞에서 바로 죽는다. 성 체력 3배는 길이 중앙을 216 → 305초로 늘리지만 결과가 굳은 채 흐른 몫도 37 → 60%로 늘림. 다음은 수비 타워 조정안. [결과](_Tasks/2026-12-28/12_37_balancing-frame-exploration-result/Testcase.md) |
| 2026-12-28 | 「전체 틀 밸런싱」 계획 문서 작성 — 종족 승률보다 먼저 재미있는 판의 틀을 맞추라는 사용자 말을 기준으로 다섯 단계 성적표(템포 · 규모, 맵별 차이, 전략 선택, 마무리, 종족)를 만듦. 기록 296판에서 팀당 살아 있는 유닛은 내내 2 ~ 3기. 시작값은 채굴소 수입 초당 3.5 → 10골드 + 유닛 값 ×0.65, 생산 시간 그대로(7분에 팀당 18 ~ 24기, 추정). 직접 플레이를 요청할 기준도 정함. 앞 원고의 「생산 시간 2배」는 철회. 시험 시작은 사용자 결정 대기. 새 경기 · 게임 코드 변경 없음. [계획](_Tasks/2026-12-28/04_13_balancing-gold-income/Plan.md) |
| 2026-12-28 | 서든데스 가속 기획안과 시험 계획 문서 작성 — 8분부터 양쪽 유닛의 공격력 · 이동 · 생산을 같은 배율(약 1.25 / 강 1.5)로 높이고 싱글 · 멀티를 같게 하는 안. 기록 296판을 다시 세어 유닛이 적게 나오는 까닭이 골드 부족임을 확인했고, 골드 수입도 올리기를 추천(승인된 틀에 없던 항목). 시험은 4팔 384판으로 고르고 384판으로 확인하는 두 단계. **시험은 골드 수입을 정한 뒤로 미룸(사용자 결정)** — 8분에 살아 있는 유닛이 팀당 평균 약 2.4기뿐이라 골드 수입 조정안을 먼저 계산한다. 밸런싱 목표에 「어느 정도 규모 있는 전투와 전략 선택」을 더함. 규칙값 · 게임 반영은 사용자 결정 대기. 새 경기 · 게임 코드 변경 없음. [계획](_Tasks/2026-12-28/03_28_sudden-death-acceleration/Plan.md) |
| 2026-12-27 | 밸런싱 정령 방어 타워 위력(210) 계산과 추천 문서 작성 — 지난 시험의 발사 기록을 한 발씩 다시 분석(새 측정 없음). 6초가 안 들은 것은 첫 발을 버틴 유닛의 96%가 다음 발도 맞기 때문. 위력도 약속한 폭 안(168 이상)에서는 모자랄 것으로 봄(추정). 210 유지 · 위력 시험 안 함(사용자 결정 2026-12-28). 다음은 서든데스 가속의 기획안과 시험 계획 문서. 게임 코드 · 수치 변경 없음. [계획](_Tasks/2026-12-27/01_47_balancing-spirit-tower-damage/Plan.md) |
| 2026-12-26 | 밸런싱 정령 방어 타워 공격 주기 5 → 6초 시험 — 측정용 사본에서 384경기 비교(세 팔 128경기씩). **어김, 채택하지 않음**: TowerElite의 승 98 → 97(기준 13 감소), 600초 이상 77 → 84판(기준 12 감소). 쏜 횟수가 3%만 줄었다. 진단으로 타워가 거의 쏘지 않게 하면 승 52, 600초 이상 49판이라 타워의 화력이 원인에 들어가는 것은 확인. 계획대로 2단계 320경기는 하지 않음. 게임 코드 · 수치 변경 없음. [결과 보고](_Tasks/2026-12-26/19_45_balancing-spirit-tower-cooldown-result/Testcase.md) |
| 2026-12-26 | 밸런싱 긴 경기 · 정령 강세 원인 계산과 정령 타워 시험 계획 문서 작성 — 이미 있는 392경기 기록을 분석. 타워 중심의 두 전략이 낀 판은 강제 판정이 45.5%, 안 낀 판은 7.5%(타워의 화력이 원인인지는 확인 안 됨). 추천은 정령 방어 타워 공격 주기 5 → 6초를 진단용 비교와 함께 두 단계로 재는 것이고, 시험 결과는 위 행. 게임 코드 · 수치 변경 없음. [계획](_Tasks/2026-12-26/12_05_balancing-spirit-tower-cooldown/Plan.md) |
| 2026-12-26 | 밸런싱 대포 수레 공격력 186 → 124 시험 — 측정용 사본에서 512경기 비교. **통과**: 초월의 300초 미만 순감소 28/60(기준 12), 길이 차 +53 · +80초, 수레 전략은 87 → 61/96승(기준 48). 약한 쪽 승도 초월 2 → 7, 정령 8 → 25/60으로 늘었다. 전체 목표에는 아직 못 미친다. 첫 판정은 개발 도구의 포트 충돌로 측정 무효여서 20경기를 다시 쟀다(실제 실행 532경기). 게임 코드 · 수치 변경 없음. 게임에는 넣지 않고 다음 시험의 기준값으로 쓴다(사용자 결정). [결과 보고](_Tasks/2026-12-26/11_35_balancing-cannon-cart-result/Testcase.md) |
| 2026-12-26 | 밸런싱 대포 수레 수치 계산과 시험 계획 문서 작성 — 이미 있는 216경기 기록으로 수레의 처치 · 성 피해와 값별 효과를 계산. 추천은 공격력 186 → 124(토끼 2 → 3발, 잔물결 정령 3 → 4발). 경기는 길어지지만 수레 수치만으로는 목표에 닿지 않는다는 결론(추정). 시험 결과는 위 행. 게임 코드 · 수치 변경 없음. [계획](_Tasks/2026-12-26/06_05_balancing-cannon-cart-stats/Plan.md) |
| 2026-12-26 | 밸런싱 반격 규칙 시험 — 건물을 치던 유닛이 적 유닛에게 맞으면 그 적과 싸우게 해 측정용 사본에서 432경기를 비교(사전 동작 확인 48경기는 따로). 동작 · 지킴 기준은 통과했지만 승 순증 −2(기준 +15), 300초 미만 33 → 33판(기준 9판 감소)으로 **어김**, 채택하지 않음. 반격한 유닛이 대포 수레를 이기지 못했다(토끼 0/176번 처치). 게임 코드 · 수치 변경 없음. [결과 보고](_Tasks/2026-12-26/05_45_balancing-retaliation-result/Testcase.md) |
| 2026-12-26 | 밸런싱 반격 규칙 기획과 시험 계획 문서 작성 — 건물을 치던 유닛이 적 유닛에게 맞으면 그 적과 싸우는 규칙. 재조정과 별도로 다룬다(사용자 승인). 시험 결과는 위 행. 게임 코드 · 수치 변경 없음. [계획](_Tasks/2026-12-26/01_24_balancing-retaliation-rule/Plan.md) |
| 2026-12-26 | 밸런싱 여우 먼저(X3) 시험 — 초월 ForestExpansion이 여우를 먼저 뽑게 순서를 바꿔 측정용 사본에서 160경기를 비교. 승 2 → 8/80(기준 +12), 300초 미만 36 → 21판(기준 12 이하)으로 **어김**. 여우 셋이 모이지 못하고 하나씩 죽었다. 재조정 2/2회 모두 사용. 다음 후보였던 반격 규칙의 결과는 위 행. 게임 코드 · 수치 변경 없음. [결과 보고](_Tasks/2026-12-26/01_00_balancing-forest-fox-first-result/Testcase.md) |
| 2026-12-25 | 밸런싱 ForestExpansion 원인 조사 — 첫 토끼 3기를 수레 1대에 잃고 그 뒤 유닛이 하나씩 죽는 것을 기존 기록과 코드로 확인(새 측정 없음). 여우를 먼저 뽑는 시험안 X3은 사용자 승인 대기. 게임 코드 · 수치 변경 없음. [원인](_Tasks/2026-12-25/23_09_balancing-forest-expansion-collapse/Research.md) |
| 2026-12-25 | 밸런싱 AI 번갈아 쓰기 시험 — 건설 하나와 유닛 하나를 번갈아 하는 AI를 측정용 사본에서 만들어 지금 AI와 240경기로 비교. 미리 정한 여섯 기준 모두 통과(RegenHold의 180초 뒤 생산 0이 18 → 0/40, 멈춤 0). 밸런스 목표에는 못 미침 — 초월 13/80 · 정령 6/40승, 300초 미만 경기 1 → 32/120, 중앙값 420 → 328초. 확인 측정과 게임 반영은 사용자 승인 대기. 게임 코드 · 수치 변경 없음. [결과 보고](_Tasks/2026-12-25/16_03_balancing-ai-alternate-spend-result/Testcase.md) |
| 2026-12-25 | 밸런싱 AI 멈춤 수정 1차 측정 — 부서진 건물을 다시 짓는 AI를 측정용 사본에서 만들어 다섯 가지 상태를 480경기로 비교. 첫 480경기는 멈춤이 남아 승패를 열지 않고 버리고, 60초 미루기 규칙을 더해 다시 쟀다. 멈춤은 풀렸으나 RegenHold의 180초 뒤 생산 0이 11 → 22/40으로 기준을 어김. 초월 순서 A · 정령 순서 E · 라인 굶주림 수정도 기준 미달이라 확인 측정은 하지 않음. 원인은 다음 단계 값을 모으는 동안 유닛을 미루는 규칙. 게임 코드 · 수치 변경 없음. [결과 보고](_Tasks/2026-12-25/13_23_balancing-ai-stall-fix-result/Testcase.md) |
| 2026-12-24 | 밸런싱 원인 조사 — 정령 Expansion과 초월 RegenHold가 지는 이유를 기존 기록과 코드로 조사(새 측정 없음). AI는 부서진 건물의 업그레이드 · 연구 단계에서 멈춘다. 시험안 A의 RegenHold 40판 중 180초 이후 생산 0이 21판 0승, 나머지 19판 12승. 정령은 인간 첫 CannonCart 1기를 못 잡는다(생존 중앙값 375초). 상관이고 독립 표본은 맵 기준 약 20. 수정 규칙 · 시험 계획은 사용자 승인 대기, 게임 코드 · 수치 변경 없음. [원인](_Tasks/2026-12-24/18_20_balancing-ai-stall-cause/Research.md) · [계획](_Tasks/2026-12-24/18_20_balancing-ai-stall-cause/Plan.md) |
| 2026-12-24 | 밸런싱 종족 균형 조정 1 · 2차 — 건물 값을 내는 상태에서 초월 AI의 버섯 건물 늦추기(A)와 초월 채굴소 값 내리기(B)를 비교해 A를 고르고, 새 맵 60개에서 A 240경기 + 기준 80경기로 확인. 결론 「재조정」(인간 64.4% · 정령 37.5% · 초월 48.1%, 경기 길이는 모두 통과). 초월은 인간전 80경기에서 20 → 33승, 인간 대 정령 56 : 24가 새 문제. 1차 첫 판정은 화면 갱신 간격 차이로 「중단」이라 그 쌍만 다시 잼. A · B는 게임에 넣지 않음, 사람 플레이 · 멀티 미확인. [결과 보고](_Tasks/2026-12-24/11_10_balancing-race-paid-buildings-result/Testcase.md) |
| 2026-12-24 | 싱글플레이 AI가 새 건물과 채굴소 값을 내도록 수정 — 코드 3개 파일. 회귀 PASS 24 · FAIL 0, 자동 대전 12경기에서 지불 이상 0건. 실제 화면 플레이 미확인, 멀티는 AI를 쓰지 않아 해당 없음. [지불 수정](_Tasks/2026-12-24/06_20_ai-building-payment/Plan.md) |
| 2026-12-24 | 밸런싱 AI 수비 규칙 시험 — 측정용 사본에서 AI가 건물 값을 내게 고친 뒤, 수비 규칙을 끈 240경기와 켠 240경기 비교. 결론 「필요성 판단 요청」(이후 사용자가 수비 규칙은 넣지 않기로 결정). 끈 쪽은 5분 미만 5.8% · 중앙값 435초로 경기 길이 목표 5개를 모두 만족했으나 종족 승률이 인간 70.6% · 정령 47.5% · 초월 31.9%로 기움(원인 미확인). 켠 쪽은 5분 미만 14 → 7(p 0.30), 강제 종료 23 → 138. 앞서 쓴 [외곽형 맵 규칙 개선안](_Tasks/2026-12-23/23_30_balancing-outer-map-rule/Plan.md)은 폐기. 게임 코드 · 수치 변경 없음(패치 2개는 기록용), 사람 플레이 · 멀티 미확인. [결과 보고](_Tasks/2026-12-24/05_10_balancing-ai-defense-result/Testcase.md) |
| 2026-12-23 | 밸런싱 외곽형 맵 원인 확인 — 하네스에 유닛 이동 기록(`-balancingUnitLogSec`, `BalancingUnitLog.cs`)을 넣고 r13의 맵 36개에서 144경기. 양 팀이 서로 엇갈려 지나가는 현상 「지지」(외곽형 73.4% · 3갈래형 44.3% · 완전개방형 55.4%). 외곽형 안에서는 엇갈림이 클수록 짧다는 관계가 없어 원인 증명은 안 됨. 빠르기 확인이 기준 10%를 0.1%p 벗어나 사용자가 예외 인정. 회귀 PASS 24 · FAIL 0. 게임 코드 · 수치 변경 없음, 사람 플레이 · 멀티 미확인. [결과 보고](_Tasks/2026-12-23/23_20_balancing-outer-map-cause-result/Testcase.md) |
| 2026-12-23 | 밸런싱 r13 맵 종류 × 광산 수 확인 측정 — 새 맵 60개(다섯 종류 × 광산 2 · 4개)에서 시작 골드 400으로 240경기. 맵 종류 「원인 근거」(최고 − 최저 37.5%p, 보정 p 0.0013), 광산 수 「근거 부족」(−8.3%p). 외곽형의 5분 미만 경기 23/48로 가장 많음. 코드 · 에셋 변경 없음, 사람 플레이 · 멀티 미확인. [r13 보고](_Tasks/2026-12-23/19_00_balancing-r13-result/Testcase.md) |
| 2026-12-23 | 밸런싱 맵 요인 분석 — 경기에 쓴 맵 32개를 다시 만들어 특징 7개를 재고 기존 네 자료와 비교(새 경기 · 코드 · 에셋 변경 없음). 「근거 있음」 0개, 맵 종류만 「약함」(p 0.012, 보정 0.085)이고 광산 수 · 지형 특징과 겹쳐 못 가름. 맵 · 광산 규칙 변경은 제안하지 않고 r13 확인 측정으로 넘김. [분석 결과](_Tasks/2026-12-23/15_00_balancing-map-factor-analysis/Research.md) |
| 2026-12-23 | 밸런싱 r12 시작 골드 시험 — 자동 대전 하네스에 시작 골드 지정 인자(`-balancingInitialGold`)를 넣고 모든 맵을 400으로 맞춰 192경기 측정. 실제 게임의 골드 규칙은 그대로. 원래 500 ~ 700골드 맵의 5분 미만 경기 36 → 26/84로 「불명」, 정령 승률 42.2%도 미달이라 규칙 변경은 제안하지 않음. 회귀 PASS 24 · FAIL 0. 사람 플레이 · 멀티 미확인. [r12 보고](_Tasks/2026-12-23/15_00_balancing-r12-result/Testcase.md) |
| 2026-12-23 | 밸런싱 경기 길이 원인 분석 완료 — 기존 576판 기록만 다시 계산(코드 · 에셋 변경 없음). 짧은 판은 광산이 적은 맵과 휴먼 RangedFire 패배에 많고(둘이 겹쳐 가를 수 없음), 긴 판은 타워 두 컨셉과 MassRush에 몰림. 서든데스가 끝을 앞당긴다는 근거는 약함. 조정 후보 7개(A ~ G)를 정리했고 첫 조정 후보는 사용자 확인 대기. [분석 결과](_Tasks/2026-12-23/12_10_balancing-match-length-analysis/Research.md) |
| 2026-12-23 | 밸런싱 r11 측정과 판정 — 토끼(RabbitTrickster) 공격력 60 → 65(`a395824e`, 브랜치 `claude/balancing-measurement`). 클로드가 클라우드 컨테이너에서 두 시드 192경기를 직접 측정. 초월 50.0% · 인간 55.5% · 정령 44.5%, 중앙값 472초. 미리 정한 판정표로 「65 유지」, 같은 날 사용자 채택(최종 확정은 새 시드 576판 확인이 남음). 인간 · 정령은 1승 차로 목표 밖, 경기 길이 분포는 미달. 사람 플레이 · 실기기 미확인. [결과 보고](_Tasks/2026-12-23/11_35_balancing-r11-result/Testcase.md) |
| 2026-12-23 | 밸런싱 r10 판정 — 토끼(RabbitTrickster) 공격력 70 → 60(`bf4f2117`, 브랜치 `claude/balancing-measurement`). 뮤즈가 조정 전 시드 6000 · 조정 후 시드 2000 · 6000을 재고(`88ef32e9`), 기존 시드 2000과 합쳐 전 · 후 각 192경기 비교. 초월 56.7% → 44.5%, 인간 52.8% → 54.7%, 정령 40.6% → 50.8%. 미리 정한 판정표로 「과하향 가능, 폭 축소 검토」 — 사용자 결정으로 65를 r11로 재측정. 종전 초월 기준선 70.3%는 시드 2000 만의 값이라 합산 56.7%로 정정. 사람 플레이 · 실기기 미확인. [Plan](_Tasks/2026-12-22/17_36_balancing-r10-rabbit-attack/Plan.md) 9절 |
| 2026-12-22 | 밸런싱 2단계 — Red 진영 편향 수정과 해소 판정. 원인: 건물이 주변의 막힌 칸까지 점령했고, 짝 없는 막힌 칸 6개가 Red 성 뒤에만 있어 Red만 땅(과 인구 상한)을 더 얻음. 건물도 막힌 칸은 점령하지 않게 수정(`0014085f`, 싱글 · 멀티 공통). 사본 컴파일 오류 0 · 자가검증 PASS 24. 뮤즈 재측정(`f23f1708`) 미러 72경기: 20초 시점 앞선 경기 Red 40 : Blue 0 → 0 : 0, 승패 Red 39 / Blue 33 → Red 25 / Blue 28 / 무승부 19. 실기기 · 멀티플레이 미확인. 무작위 맵 규칙 · 기술 문서에 예외 반영. [Plan](_Tasks/2026-12-22/10_24_balancing-red-bias-diag/Plan.md) 11절 |
| 2026-12-22 | Play 업로드 준비 — 버전 코드 2001 · 서명 별칭 `hexiege-upload`(키 경로는 비워 두고 빌드 PC에서 지정) · 새 업로드 키 Google 로그인 설정 · 빌드 PC 로컬 수정 반영, Google 로그인 콜백 예외 처리, 강제 판정 맵 읽기 실패 로그(`8f75aeb7`, main 병합 `1418c4ab`). AAB 빌드 · 업로드는 확인된 바 없음. [Plan](_Tasks/2026-12-21/23_30_release-prep-1222/Plan.md) |
| 2026-12-21 | 회귀 스위트 고정 수치 제거 · 셋업 도구 삭제 — 사용자 「회귀테스트는 실제로 유의미하다고하니 고정된 수치에 의해서 실패가 되지 않도록 수정하자」 · 「메뉴스크립트 제거하는데 문서작성은 생략하고 제거해」. 스킬 자산 내용 검사의 밸런스 수치를 의미 범위 검사로, 실행기 검사는 기대값을 스킬 자산에서 읽게, 유닛 쿨다운 · 지속 피해 · 투사체 속도는 0보다 큰지로 바꿈. 「사용 가능 스킬 15개」 검사 6곳을 로드아웃 전 칸 사용 가능 검사 SL-T1 하나로 대체. `SupportSkillLoadoutSetup.cs` 삭제(2026-11-26 「유지」 번복)와 그 파일을 읽던 검사 4곳 삭제, `SkillDefinition.cs`는 주석만 정리. 애니메이션 타격 시각 · 클립 길이 고정은 유지. 에이전트 Unity 사본 exit 0 · PASS 24줄 · 조작 실험으로 검출력 확인(`5982e1a5`, main `151a6192`). [Plan](_Tasks/2026-12-21/14_20_regression-robust-value-checks/Plan.md) 9절 |
| 2026-12-21 | 밸런싱 측정 뮤즈 인계 지시문 — 측정 개선 1단계 하네스(`c392a33c`)로 잰 기준선(`65bcd978`, 브랜치 `claude/balancing-measurement` · main 미병합)을 비교 대상으로, M1 8배속 대 1배속 비교 · M2 Red 격차 시점 · (선택) M3 교차 96경기 새 시드 측정만 뮤즈에게 맡김(판정 · 수치 결정 · 코드 수정은 하지 않음)(`7c48411b`). 진행 흐름: 뮤즈 측정 → 클로드 보완 → 새 지시문 → 재측정. [지시문](_Tasks/2026-12-21/13_50_muse-balancing-handoff/Instructions.md) |
| 2026-12-21 | 회귀 스위트 낡은 기대값 정리 — 밸런싱 · 진영 대칭화 뒤 실패하던 스위트를 게임 코드 수정 없이 맞춤: B3 막힌 칸 탈출이 새 동률 규칙(목적지 방향 기준 방향 순위)을 기대하고 Blue/Red 거울 짝 검사 추가, 전술 지령 · 공습 수치는 스킬 자산 값 기준, 연막탄 seed 배선 검사 갱신. 유닛 규칙에 막힌 칸 탈출 동률 기준 신규 기재, 스킬 규칙 전술 지령 생산 속도 · 공습 피해를 현재 값으로 정정(`95b478ac`, main `98b3bdae`). [Plan](_Tasks/2026-12-21/09_16_regression-suite-stale-checks/Plan.md) |
| 2026-12-21 | 뮤즈 에디터 테스트 결과 회신 — 배치 컴파일 PRE-1 · 판정 하네스 JDG-0(14시나리오) PASS, 정적 확인 MPPM-1 · VER-1 PASS, 화면 · 소리 항목은 무화면 환경이라 관측 불가. 발견 7건(서명 키 · 버전코드 등 업로드 전 확인 2건 포함)은 ROADMAP 머리 목록(`f2bb88d3`). [보고](_Tasks/2026-12-21/16_09_muse-test-report/Testcase.md) |
| 2026-12-21 | 뮤즈용 에디터 테스트 지시문 작성 — ROADMAP의 미검증 항목과 작업 문서상 「구현 완료 · 미검증」 항목 중 PC Unity 에디터(MPPM 포함)로 확인할 수 있는 부분을 항목 ID(PRE · JDG · SD · REC · LEAVE · END · VER · LOGIN · MPPM · FOLLOW · ART)로 정리하고 휴대폰 전용 항목을 따로 모음. 밸런싱 · AI 반응 R1~R3 · 3종족 무작위 선택은 제외(`3553f44a`). 결과 회신 전. [지시문](_Tasks/2026-12-21/04_57_muse-editor-test-instructions/TestInstructions.md) |
| 2026-12-20 | 버전 호환 구현 — 랜덤 매칭 버전별 큐 `hexiege-random-v2`, 게임 시작 Google Play 인앱 업데이트 안내(권장 「업데이트 / 나중에」 · 필수 「업데이트」만), 버전 불일치 팝업을 「내가 옛 버전 / 상대가 옛 버전」으로 구분, 로그인 씬 꺼진 `test` 버튼 · 시험 스크립트 삭제(`0f212bad`, main 병합 `b90078de`). 같은 날 main에 들어온 경기 판정 브랜치의 프로토콜 번호 비교와 겹치는 1차 구현은 버림. **Unity 컴파일 · 실기 미확인(미검증).** [Task Plan 8~12절](<_Tasks/2026-12-20/02_23_login-cleanup-version-compat/Plan.md>) |
| 2026-12-20 | 서든데스 화면 연출 · 빈 UI 그림 — 코드 생성 그림 18장(로그인 로고 · 볼륨 슬라이더 · 연구소 아이콘 · 결과 승리/패배 배너 · 원소 공명 아이콘 · 서든데스 그림 7장, `45dbbaac`)과 멀티 경기 왼쪽 위 점유율 게이지 줄 · 남은 시간 줄 · 「서든데스 30초 전!」 띠 · 빨간 테두리(`SuddenDeathHudUI`, `b284cee5`), main 병합 `6d86834b`. 씬은 Unity 없이 YAML 직접 수정. **Unity 컴파일 · 화면 미확인(미검증).** [UI 그림 Plan 5절](<_Tasks/2026-12-20/11_26_ui-art-and-suddendeath-assets/Plan.md>) · [서든데스 HUD Plan](<_Tasks/2026-12-20/14_12_suddendeath-hud-hookup/Plan.md>) |
| 2026-12-19 | 밸런싱 1차 묶음(2026-12-17~19, 브랜치 `codex/balancing` → main 병합) — AI 대 AI 하네스 · AI 조종 팀 일반화(`0eb4a300` · `1cf9f493`) → 시작 골드를 맵 InitialGold에 연결(`027053df`) · 컨셉 시나리오 12개 · AI 스킬 · 생산 패턴 · 재시도 · 골드 예약 → 진영 대칭화 게임 코드 수정 4건(`08738081` · `57268087` · `ded48508` · `ae903803`) → 조정 9회차 r1~r9. r9 교차 96경기 인간 46.9% · 정령 51.6% · 초월 51.6%, 중앙값 420.6초(`b5621fb5`). 검증은 Unity 배치 컴파일과 AI 대 AI 집계뿐이며, 2026-12-21 재검토에서 이 측정으로는 목표 달성을 판정할 수 없다고 정리돼 측정 방식 개선이 이어짐(ROADMAP 밸런싱 행). StatsReference는 7회차 수치 미반영. [r9 Testcase](_Tasks/2026-12-19/02_32_balancing-concept-recalibration/Testcase.md) · [기준선 Testcase](_Tasks/2026-12-17/21_06_balancing-baseline/Testcase.md) |
| 2026-12-18 | 코드 후속 3건 구현 — 닉네임 저장이 인터넷 원인으로 실패하면 「인터넷 연결을 확인하고 다시 시도하세요.」, 실계정 프로필 읽기 실패 시 로비 · 인게임 프로필에 「닉네임 확인 불가」 · 「-」, 버섯 폭격병 폭탄 포물선(높이 0.9 — 착탄 시각 · 지점 · 피해 그대로)(`aa001ea7`). **Unity 컴파일 · 실기 미확인(미검증).** [Task Plan 9절](_Tasks/2026-12-18/09_14_code-only-followups/Plan.md) |
| 2026-12-17 | 경기 판정 구현(브랜치 `codex/match-judgment-consistency`, main 병합 `38095b96` 2026-12-20) — 서버 확정은 도입하지 않기로 결정하고, Host 동기 경기 타이머 · 10분 70% 체크포인트 · 서든데스(BGM) · 12분 강제 판정(전부 동률이면 무승부), 각 기기의 Cloud Save 전적 기록(경기당 한 번 · 강제 종료는 다음 실행 때 패배 · 무승부/무효 미반영), 끊김 판정 수정 4건, 프로토콜 번호 비교(번호 2), 컴파일 오류 수정, 에디터 판정 자동 하네스 `JudgmentNetworkHarness`(`7db95e9f`). **실행 · 실기 검증 기록 없음(미검증), 하네스 실행 기록 없음.** 규칙 [Network](GameSystemRules/GameSystemRules_Network.md) 규칙 3 · 4 |
| 2026-12-17 | 로그인 실패 안내 구현 — 인터넷 문제면 Firebase · UGS 단계 모두 네트워크 팝업(자동 로그인은 확인 시 다시 시도 · 버튼 로그인은 화면 유지), 팝업 본문 연결 · 그리는 순서 250 메뉴 스크립트(사용자 실행 · Login.unity `956814a`), 자동 로그인 중 예상 못 한 오류 팝업(`db75c55`), Google · 이메일의 「그 외」 실패를 닉네임 화면 대신 오류 팝업으로(`9a413cf`). **Unity 컴파일 · 휴대폰 테스트 미실행(미검증)** — 사용자 지시로 테스트 전 문서 반영. [Task Plan 11~13절](<_Tasks/2026-12-17/11_17_login-offline-notice/Plan.md>) |
| 2026-12-10 | 물안개 사당 사용 버튼 아이콘 완료 — 코드 제작 V2 아이콘(수면 위 연꽃 + 반투명 물안개 + 빨강 하트↑) 씬 연결 · 임시 「물안개」 글자 라벨 삭제 · 진단 `[MIST-DIAG] PanelShow`(`8d3a078a`), 테스트 중 찾은 자동 시전 테두리 위치 수정 — 생산 패널 재질 복사본을 빌려 같은 안쪽 선(`18e7c427`), `[MIST-DIAG]` 4개 파일 `DiagRev=4` 정렬. 사용자 테스트 PASS 「정상작동해」(육안 — 로그 판정 없음). `UIAssetGuide` 코드 제작 규격 완화(형체 없는 표현에 블러 · 그라데이션 · 반투명 허용). [Task Plan 16절](<_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md#16-result>) |
| 2026-12-10 | 스킬 패널 슬롯 이름 글자 라벨 기능 제거 — 사용자 「다 고치고 다 제거해 아이콘 추가된걸 기본값으로 해 문서생략해」(새 Task 문서 없음). 슬롯은 아이콘 그림만 표시(아이콘이 없으면 그림을 끔), 2026-12-02 결정 U-4 L2(아이콘 없으면 이름 글자 대체) 폐지. 스킬 패널 코드의 라벨 필드 · 이름 결정 메서드 삭제, 씬 Slot1~5 아래 글자 오브젝트 5개 삭제, 진단 `[SKILL-PANEL] SlotLabels`(DiagRev=2) → `SlotIcons`(DiagRev=3), 스킬 규칙 7 「아이콘」 · 「이름 · 설명」 행 개정. 커밋 `8d3a078a`, 사용자 확인 2026-12-10 「정상작동해」(main에서 육안) *(같은 날 갱신 — 직전 「코드 · 씬 미커밋 상태에서 기록, 실행 확인 결과는 전달되지 않음」)*. [스킬 아이콘 Task Plan 13절](<_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md>) 변경 이력 |
| 2026-12-09 | 스킬 아이콘 15장 완료 — 세 종족 스킬 패널 15칸에 코드 제작 아이콘 연결 · 아이콘 있는 슬롯 이름 글자 숨김 · 설정 도구가 아이콘 칸을 비우지 않게 수정(`21fe3b98`), 1차 테스트 뒤 슬롯 레이아웃(가운데 80%) 수정 · 「이름 그림 + 효과 배지」 사전으로 15장 재작업(`a94df01f` · `fc34768a`). 사용자 수용 「우선 이대로 써볼게」(사용하며 조정). [Task Plan 16절](<_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md#16-result>) |
| 2026-12-08 | 인게임 이탈 판정 1단계 옛 코드 정리 — 주석으로 남긴 옛 코드(X-1~X-7)와 부르는 곳 없던 1차 호환 코드(`SetPhase` · 이벤트 2인자 생성자 · `LegacyBlockMode` · 감시기 `BlocksPlayerCommands`)를 12개 파일에서 삭제, 실행 코드 차이 0(`ReconnectionHandler` 미사용 코드 · `ForceWin`은 2단계까지 유지). Multiplayer Play Mode 2.0.2 도입 코드 작성 — 가상 플레이어별 UGS 프로필 · 로그 파일 분리, ZIP 수집, 문서 검사기 C 계열 지원(테스트 31개 통과). **Unity 실행·사용자 테스트 전**([MPPM Plan §10](<_Tasks/2026-12-08/04_25_mppm-adoption/Plan.md#10-구현-결과-2026-12-08>) · [이탈 판정 Plan 최상단](_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md)) |
| 2026-12-07 | 인게임 이탈 판정 1단계 마무리 — Host·Client 같은 코드의 신호 감시 · 문제 쪽만 덮개(피해 쪽 Host는 띠) · 15초 인터넷 도달 판정 · 13초 이상 앱 정지 스스로 패배 · 연결 없는 포기 즉시 처리 · 끊긴 쪽 패배(끊긴 동안 성 파괴 포함) · 30초 유예 비활성화 · Client 혼자 진행 차단(측정 `b86b29e` → 1~3차 `faeab3a`·`5d6de82`·`de2a55c`·`61006c4` · 씬 배치 `fcb52e8`·`f8c7d0d` + QA 수정 BUG-1·2). 1차·2차 일부 사용자 실기, 3차·QA 수정은 사용자 결정 「코드상으로 qa 시켜서 검증하고 넘어가」로 정적 QA CONDITIONAL PASS(컴파일·실기 미실행). 서버 결과 확정은 2단계(ROADMAP). [Task Plan 14절](<_Tasks/2026-11-26/10_31_ingame-leave-judgment/Plan.md#14-qa-수정마무리-2026-12-07>) |
| 2026-12-02 | Android 적응형 앱 아이콘 완료 — 홈 화면 아이콘 뒤 흰 바탕 해결. 적응형 배경(코드 생성 · 보라→남색 + 육각 격자) · 전경(기존 그림을 안전 원 안 0.5439배) · Legacy · Round 4장과 Android 아이콘 칸 연결(`d5716ad`, 2026-11-30), 사용자 실기기 PASS 「의도대로 잘됐어」(디자인 개선은 추후 — ROADMAP). [Task Plan 14절](<_Tasks/2026-11-30/09_34_android-adaptive-app-icon/Plan.md#14-result>) |
| 2026-12-02 | rabbit-cooldown-check 실기 분석: 쿨다운105표본 불일치/fault0·숫자format/setter기회1825→65(1760생략) 확인. 토끼는 이번 Root suspect 미검출·사용자 추가 관찰이며 완치 수용 아님. 별도 spatialFatalPreflight2건 원인 미확정으로 분석 당시 조건부 main 통합 보류. 이후 사용자 명시 재승인으로 최신 main pull 뒤 양쪽 이력 보존으로 충돌 해결·합성 SDK4오류0 검증을 거쳐 main18e9f4b3 병합·push·원격 일치 확인 완료(새 native/실기 아님). CPU/GC byte/FPS 미측정. [쿨다운 Task](<_Tasks/2026-11-26/13_57_cooldown-label-update-optimization/Research.md>)·[토끼 Task](<_Tasks/2026-11-26/18_48_rabbit-postcombat-orbit-diagnostics/Research.md>) |
| 2026-11-29 | Claude 코드 제작 에셋 시험 완료 — 다른 AI 없이 코드로 스킬 아이콘 3(메테오 · 공습 · 숲의 순풍) · 효과음 3(UI 클릭 · 총기 중 · 날붙이 중, 모두 RMS −26dB · 보정 도구 건식 `NoChange`) · 메테오 예고 · 착탄 VFX를 만들어 파일만 반영(`ce1cd2f`, 30개 — 칸 연결 없음). 사용자 1차 판정 「이정도면 괜찮을거같아」: UI 이미지 · 버튼급 효과음은 이 경로로 제작 가능, VFX는 추가 시험, BGM은 단순한 것 시도 예정. 메테오 예고는 `vfx_meteor_fall` 파생판(별도 작업) · 코드 예고는 보관. 바닥 층 보이는 폭 = Start Size ÷ √2 · Drag 속도 곱 차이 발견. 생성 스크립트는 `Tools/AssetGen/` 보관(결정 변경) — [Plan 13절](<_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md#13-result>) |
| 2026-11-26 | 지원 스킬 물결의 가호 완료 — 정령 5번 칸(이름만 있던 원소 공명 자리)에 물 원소 아군 강화: 즉시 · 맵 전체 · 발동 순간 아군 **유닛만** 재생 초당 20 + 받는 회복 1.25배 · 8초 · 쿨다운 15(임시값, 실제 회복 25 · 파도 회복도 1.25배). 셋업 표 한 줄 · 사용 가능 수 14 → 15 · 회귀 검사 TB-T1 ~ TB-T4 · 주석 4곳(`754e3e7` — 게임 런타임 실행 줄 · 스키마 무변경) + PASS 뒤 옛 주석 줄 정리. **사용 가능 스킬 15 · 사용 불가 0**, 원소 공명은 다음 스킬 추가 때로 보류. 사용자 테스트 PASS(멀티 1구성 메인 세션 로그 판정 · 회귀 스위트 사용자 「다 PASS였어」). 셋업 도구는 사용자 결정으로 유지(퇴역 항목 닫음). VFX 칸은 빈 채(세트 사양 제안 · 미확정) — [Plan 11절](<_Tasks/2026-11-25/18_35_support-skill-tide-blessing/Plan.md#11-final-result>) |
| 2026-11-25 | 기존 최적화 전체·자연회복 UI·로그 메뉴를 최신 main과 합성 — 연막/DoT 통신과 기존 기능 보존, 합성 source·SDK 검증 뒤 main 반영·push·원격 확인 완료. 새 native·멀티 실기·FPS 수용을 뜻하지 않는다. 수치·커밋은 [통합 Task](<_Tasks/2026-11-24/07_46_combat-search-and-lobby-preview-optimization/Research.md#전체-합성-소스-검증-완료--2026-11-25>)·[UI Task](<_Tasks/2026-11-25/00_04_regen-button-layout/Research.md#전체-합성-소스-검증-완료--2026-11-25>) |
| 2026-11-25 | MistShrine 물안개 1회 회복 횟수 10회 고정 — 물안개별 회복 횟수 상한(지속시간 ÷ 1초 소수점 버림 = 10, `bb2088e`)으로 위상 정렬 때의 11회를 막고, 1초 판정 허용 오차(1e-4초, `efc261a`)로 부동소수 오차의 9회도 막음. 진단 `DiagRev=2`(`TickCap` · `TickCapBlocked`), 회귀 검사 MT-1 ~ MT-5 · MT-2b. 사용자 테스트 PASS(멀티 1판 메인 세션 로그 판정 — 끝까지 간 물안개 18개 전부 10회 · 상한이 11번째를 막은 1건, 회귀 스위트 사용자 PASS). Buildings 「MistShrine 물안개 힐 시스템」 규칙 6에 회복 횟수 조항 추가. 9회 경우는 실기 미관측(회귀 검사 · 시뮬레이션이 근거) — [Plan 12절](<_Tasks/2026-11-25/01_19_mistshrine-heal-tick-cap/Plan.md#12-final-result>) |
| 2026-11-25 | MistShrine 멀티 검증 완료 — 개발 진단 로그 `[MIST-DIAG]` 추가(동작 변경 없음, `091d11b`, 존속 `개발`) 뒤 멀티 3판(Android Host · 에디터 Client)에서 4항목 PASS: Client 시전 서버 재검증·쿨다운 동일 감소, 건물 HP 회복 Client 동기화, Host 이중 틱 없음, 자동 모드 토글 브로드캐스트(메인 세션 로그 판정 · 회귀 스위트 사용자 무언급 PASS). 2026-08-12 싱글 검증 때 남은 멀티 미검증 4항목을 닫음. 같은 테스트에서 「물안개 1개 11회 회복」 결함 발견 → 다음 작업 — [진단 Task 6절](<_Tasks/2026-11-24/11_28_mistshrine-multi-diag/Plan.md#6-multi-result>) |
| 2026-11-24 | 지원 스킬 연막탄 완료 — **지원 스킬 2차 끝(회피)** · 인간 연막탄(아군 대상 지속 구역 반경 2 · 6초 · 쿨다운 15, 연막 안 아군 유닛이 원거리 단일 공격을 50% 회피 — 임시값) 사용 가능, 사용 가능 스킬 14 · 사용 불가 1(원소 공명). 회피 대상 = 투사체 6종(MushroomBomber 제외) · 총잡이 3종 · 방어탑 3종, 피하면 피해 · 화상 · 숫자 없음. 새 상태 종류 「회피 확률」 · 회피 판정 서비스(경기 seed + 공격 열쇠 결정적 해시) · 총잡이 writer 관문 · C2 결과 「회피」(`9e096e4`), 투사체 · 대포탑 발사 순간 판정 · 빗나간 지점 · 착탄 결과 「회피」 · 즉발 탑 회피 · 번개 빗나감 · 발사 / 탑 공격 표현 RPC 회피 칸 · 회피 분류 토큰 해시(스키마 11 → 12, `04236b3`), 확인된 옛 줄 삭제 · 임시 프리팹 비움(후속 커밋). 사용자 테스트 PASS(멀티 로그 2회분 메인 세션 판정 · 사용자 화면 빗나감 확인 · 회귀 스위트 PASS), 싱글은 미관측. 연막 구역 VFX(V7)는 칸만 준비 — 미제작. [Plan 13절](<_Tasks/2026-11-23/15_28_support-skill-smoke-bomb/Plan.md#13-final-result>) |
| 2026-11-23 | 정리 — 특수 공격 코드 기본값을 에셋 값에 맞춤(sweepReach 0.75 · waveHeal 100 · bloomHealAmount 200 · blastDotPerSecond 20 · infernoDotPerSecond 50, 생성자 · `SpecialAttackConfig` · 부트스트랩 폴백), 리팩터링 검증 Editor 메뉴 4개 · 파일 2개 삭제(사용자 「메뉴는 뭔지 잘모르겠으니까 지워 필요하면 만들어서 쓰게」, `NetworkGameEndController` 에디터 seam 주석 처리, 런타임 `[REFACTOR-VERIFY]` 로그 유지). 정리 뒤 재확인 사용자 테스트 PASS(멀티 로그 · 회귀 스위트, `f7b7f5c` — [메테오 Plan 14-10](<_Tasks/2026-11-18/03_34_support-skill-meteor/Plan.md#14-10-recheck>)) |
| 2026-11-18 | 지원 스킬 2-D 메테오 완료 — 정령 메테오(1.5초 뒤 착탄 · 피해 150 · 반경 2 · 쿨다운 10, 살아남은 적 유닛에 화상 초당 50 × 3초 — 임시값) 사용 가능, 사용 가능 스킬 13 · 사용 불가 2. 타입 A 착탄 예약에 착탄 화상 덧붙임(같은 종류 화상은 갱신), 예고 재생 속도 맞춤 · 반복 몸체(비스듬히 · 안전 마감) · 착탄 폭발 칸, 스키마 11 그대로(`0f9b091`), 확인된 옛 줄 삭제 · 임시 프리팹 비움(후속 커밋). 사용자 테스트 PASS(멀티 메테오 4회 로그 메인 세션 판정 · 회귀 스위트 PASS). 메테오 전용 VFX(V2)는 칸만 준비 — 미제작. 범위 스킬 VFX 크기 규격(피해 영역 = VFX 크기, 사용자 결정)과 상설 문서 [스킬 VFX 기획](Assets/SkillVFXDesign.md) 신설. [Plan 14절](<_Tasks/2026-11-18/03_34_support-skill-meteor/Plan.md#14-final-result>) |
| 2026-11-18 | 지원 스킬 2-L 공습 완료 — 인간 공습(직선 길이 6 · 폭 2를 시작점 → 끝점 5회 폭격, 1회 150 · 쿨다운 10 — 임시값) 사용 가능, 사용 가능 스킬 12 · 사용 불가 3. 터치 = 시작점 · 끌기 = 방향(최소 0.5칸), 시전당 대상 1회, 맵 밖 잘라냄, 착탄 예약 재사용 서버 권위 틱, 요청 · 발동 알림 RPC 방향 인자(스키마 10 → 11), 두 손가락 = 화면 이동 + 줌(평소 · 조준 중) · PC 오른쪽 버튼 끌기 · 두 손가락 중 조준 유지와 「한 손가락만 남아야 발동」(`c7280c4`), 조준 UI 개선 — 공습 고스트 직사각형 · 맞는 타일 테두리 · 상태 색 · 그라데이션 · 맥동 링 · 쉐브론 · 폭격 눈금(`5764b9c`), 확인된 옛 줄 삭제 · 임시 프리팹 비움(후속 커밋). 사용자 테스트 PASS(멀티 로그 메인 세션 판정 · 사용자 UI 확인 · 회귀 스위트 PASS). 공습 전용 VFX(V8)는 칸만 준비 — 미제작. [Plan 16절](<_Tasks/2026-11-17/09_12_support-skill-air-strike/Plan.md#16-final-result>) |
| 2026-11-17 | 지원 스킬 새 상태 단계 B 완료 · **새 상태 Task 전체 완료** — 초월 재생의 뿌리(유닛 · 건물 1초마다 재생 20 · 40, 받는 회복 전부 1.5배 · 8초 — 임시값) 사용 가능, 사용 가능 스킬 11 · 사용 불가 4. 독립 재생 채널 · 회복 지점 3곳 증폭 · 대상별 소수 이월 · `Regen` / `HealAmpMul` 종류 · 진단 `[SKILL-REGEN]`(`c0c2ae7`), 자산 켜기 · 셋업 기대 수 11 · 자가 검증 R-T1~R-T9(`9d723b7`), 스위트 fixture를 빈 표에서 시작하도록 수정(`284c8a9` — Play 뒤 static에 남은 실제 건물 표가 원인, 게임 코드 결함 아님), 임시 프리팹 비움 · 주석 정리(후속 커밋). 새 RPC 없음 · 스키마 10 그대로. 사용자 테스트 PASS(멀티 2경기 메인 세션 로그 판정 · 회귀 스위트 PASS). [Plan 14절](<_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#14-stage-b-result>) |
| 2026-11-17 | 지원 스킬 새 상태 단계 C 완료 — 초월 신목의 각성(쉴드 유닛 150 · 건물 500 · 8초 — 임시값) 사용 가능, 피해 순서 방어 감쇄 → 배율 → 쉴드 → HP. 쉴드 저장 · 흡수 · 깨짐 RPC(스키마 9 → 10) · Client HP 차이 0 피격 재발행 · 건물 상태 VFX 칸 · 일반 건물 표현 장치(`1bd5669`), 자산 켜기 · 셋업 기대 수 10 · 자가 검증 Sh-T1~Sh-T9(`f29626a`), 유닛 규칙 44 피해 순서 · 로그 메뉴 문서(`d7d98ac`), 스위트 fixture 스탯 고정(`3b365fd` — 메뉴 실행 때 전역 스탯 표가 비어 있던 것이 원인, 게임 코드 결함 아님), 전술 지령 건물 이펙트 = 아군 생산 건물 전부(`74e8624`, 사용자 결정), 임시 프리팹 비움 · 주석 정리(후속 커밋). 사용자 테스트 PASS(멀티 1경기 + 싱글 2회 메인 세션 로그 판정 · 회귀 스위트 PASS — 단계 A 몫 포함). [Plan 13절](<_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#13-stage-c-result>) |
| 2026-11-16 | 지원 스킬 새 상태 단계 A 완료 — 정령 대지의 갑주(받는 피해 0.7배 · 8초, 모든 피해에 방어 감쇄 → 배율 → HP · 최소 1) 사용 가능, 인간 전술 지령 생산 속도 1.5배(팀 단위 · 진행 중 생산 즉시) 추가로 전술 지령 전체 완료 — 모두 임시값. 추가 효과 칸 · `SupportSkillEffectSystem` · 피해 지점 6곳 단일 헬퍼 · Client 생산 막대 거울 · 진단 `[SKILL-ARMOR]` · `[SKILL-PROD]`(`274311a`), 자산 켜기 · 셋업 기대 수 9 · 자가 검증 S-T1~S-T9(`b11cf4b`), 임시 프리팹 비움 · 확인된 주석 줄 삭제(`ca5ab02`). 스키마 9 그대로. 사용자 테스트 PASS(멀티 1경기 메인 세션 로그 판정 + 사용자 육안) — **회귀 스위트는 사용자 결정으로 다음 단계 뒤 실행(미실행)**. 피해 지점은 직접 공격 · 대포탑 포탄만 실기 확인. [Plan 12절](<_Tasks/2026-11-16/01_00_support-skill-new-statuses/Plan.md#12-stage-a-result>) |
| 2026-11-16 | 중복 target-query 재사용·공격 결과 임시 collector idle1슬롯 구현/자동 비교 완료(36case/232assert·16case/1,170assert, SDK 오류0). eligible warm 임시3개 생성 회피·최종 owned 결과 유지. 실기215bundle reject0/transportFailure0·GameEnd/로비 관측은 정량 절감 측정이 아니며 공격 관측 invalid 상세 상한16·한 유닛 이동 복구 반복62 FAIL과 전체 회귀 미완을 별도 유지. bytes/ms/FPS 미측정 |
| 2026-11-12 | Android 제품 최적화 선별본 준비: 타일 mesh·범위 존재 조회·표현 상태/버퍼·문자열·랭킹 지연 생성·승인 Dev 로그 정책을 선택하고 실험 측정/설정/Task·raw를 제외. 기존 혼합본의 검증과 선별본 검증을 구분하며 분리본 대표4구성 컴파일 오류0. native 회귀는 이전 혼합본 범위이며 분리본 실기 전체·FPS 효과는 미증명이다. main 반영 완료를 뜻하지 않는다. 전체 FPS 효과 보증은 아님. 현재 범위는 [Status](PROJECT_STATUS.md), 로그 계약은 [LogRules](LogRules.md) |
| 2026-11-11 | 지원 스킬 지속 상태 구역 완료 — 정령 서리 감옥(빙결) · 초월 수액 늪(이동 0.4배), 임시값으로 사용 가능. 구역 서비스 · 실행기 · 서버 권위 틱(`0de30f7`), 구성원 변경 RPC · 스키마 8 → 9(`96fbbd1`), 구역 VFX 칸 · 유닛 상태 VFX 공용 장치 재구성(`43c7c16`), 진단 `[SKILL-ZONE]` · 자가 검증 Z-T1~Z-T10 · 자산 켜기(`417feea`), 스킬 버튼 글자 = 스킬 이름(`a4a4465`, 사용자 지시로 범위 추가), 임시 프리팹 비움 · 테스트로 확인된 옛 주석 줄 삭제(`92a1fc8`, 일부 블록은 남김). 규칙 Skills 7 · 13 · 16 · 25 · 28(신설) · 자연어 설명 반영. 사용자 테스트 PASS(3회 — 싱글 + 멀티 로그 판정 + 육안 · 회귀 스위트 PASS(규칙)). 프리팹은 아직 없다. [근거](<_Tasks/2026-11-10/16_02_support-skill-persistent-zones/Plan.md#11-7-final-result>) |
| 2026-11-11 | 지원 스킬 1차 강화 4종 완료 — 전술 지령(공격력만) · 화염의 축복 · 숲의 포효(공격력 1.5배) · 숲의 순풍(이동 1.3배), 8초 · 쿨다운 15 임시값으로 사용 가능. 스킬별 강화 상태 VFX 칸(`06bf59f`), 유닛마다 붙이고 따라가는 공용 장치 · 즉시 발동 발동 VFX를 시전 건물 위로(`e5d7020`), 진단 `[SKILL-BUFF]` · 자가 검증 B-1~B-8 · 자산 켜기(`fbd3ab0`), 임시 힐 프리팹 비움 · 옛 주석 줄 8곳 최종 삭제(`6d0245c`, 주석만 — `NoAim` 블록은 남김). 규칙 Skills 7 · 13 · 25 · 자연어 설명 반영. 사용자 테스트 PASS(멀티 2경기 · 싱글 1경기 로그 판정 + 육안 · 회귀 스위트 PASS(규칙)). 프리팹은 아직 없다. [근거](<_Tasks/2026-11-10/04_20_support-buff-skills-status-vfx/Plan.md#11-implementation-and-user-test>) |
| 2026-11-10 | RuneSpire 번개 — 맞는 순간 대상이 죽으면 끝점이 위로 뜨던 결함 수정 완료: 받는 순간 대상 종류를 잡아 고정 끝점에도 크기 표 가슴 높이(모르면 0.6m) 사용 · 진단 `[BOLT-END]`(개발) · 자가 검증 F0-1~F0-5(`b495ce0`). 규칙 Buildings 「방어 타워 시스템」 12 상태 줄만 갱신(문구 무변경). 사용자 테스트 PASS(멀티 1경기 로그 판정 + 육안 · 회귀 스위트 PASS(규칙) — 싱글은 같은 경로라 생략). 이전 VFX 후속 작업의 옛 주석 블록 6곳 + 이번 2곳 최종 삭제(`fa3934c`, 주석만). [근거](<_Tasks/2026-11-09/19_52_runespire-bolt-death-endpoint/Plan.md#12-implementation-and-user-test>) |
| 2026-11-10 | 인간 대포탑 전방 120° 공격 제한 완료 — 판정(`df3a949`: `TowerFrontArc` · 도메인 정규화 · 회귀 ARC-a~f/R3), 진단 `[TOWER-ARC]`(`07a14c2`), 탑 선택 시 범위 표시(`1e505f3`, 붉은 120° 부채꼴 · 360° 원 `43b7863`, 옛 코드 삭제 `1c13d96`), 싱글이 Red로 시작하던 버그 수정(`5af1ae4`). 규칙 Buildings 「방어 타워 시스템」 2 · 10 · 11 문장 추가 · 14 신설, BuildingPanelsUI 「방어탑 패널 UI」 1~3 신설. 사용자 테스트 PASS(로그 판정 + 육안 · 회귀 스위트 PASS(규칙)). main 병합 전 회귀 스위트 PASS(2026-11-10, 브랜치 HEAD `1210e85`, 사용자 「PASS」 — 결과 파일 없음, Console만) → main 병합(fast-forward, `origin/main` `6e1d316`에 없는 커밋 47개 · 239파일 — 지원 스킬 기반 · EMP · 스킬 VFX 높이 · 이 작업 · 탑 공격 연출 재구성 · 효과음 1단계 포함, 실행은 메인 세션). [근거](<_Tasks/2026-11-09/22_19_cannon-tower-front-arc/Plan.md#12-implementation-and-user-test>) |
| 2026-11-09 | 지원 스킬 EMP 완료 — 판정(`aea11d3a`: 새 타입 · 건물 상태 서비스 · 탑 관문 · 권위 틱), 동기화(`28dfc9a8`: 무력화 탑 목록 RPC · 스키마 7 → 8), 화면(`6c97c6f1`: 탑 상태 VFX · 종족별 프리셋 칸), 자산 메뉴(`d7cce131`), 스킬 VFX 지면 높이 0.06 · 진단 로그(`0d5d43a3`), 사용자 자산 `665174df`, 후속 `0cd23ea7`(프리셋 메뉴 · 옛 EMP 주석 줄 삭제, 포격 착탄층 높이 — 육안 테스트 대기). 규칙 Skills 7 · 14 · 16 · 25 · 27(신설) · Buildings 「방어 타워 시스템」 13(신설) 반영. 사용자 테스트 PASS(메인 세션 로그 · 육안 판정 승인 — Client 시전 · 착탄 전 철거 미관측 · 회귀 스위트 PASS(규칙)). [근거](<_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md#11-implementation-and-user-test>) |
| 2026-11-03 | 지원 스킬 첫 코드 task 완료 — 공통 전제 C-1 · C-4 + 포격 지원: 스킬 데이터 칸(이름 · 설명 · 사용 가능 · 착탄 지연 · 발동 VFX) · 사용 불가 서버 거부 · 패널 가드 · 로드아웃을 확정 스킬 15개로 교체(`03e5551d`, 자산 사용자 푸시 `3ff5ed60` — 포격만 사용 가능), 발동 표현 양쪽 화면 동기화 · 스키마 6 → 7(`56d5ab2a`), 포격 착탄 예약 0.4초 · 권위 틱 · 발동 VFX 연결(`c4cbf8ab`). 규칙 Skills 7 · 11 · 25 · 26 개정 반영. 사용자 테스트 PASS(싱글 · 멀티 — 사용자 종합 판정, 항목별 관측 보고 없음 · 회귀 스위트 PASS(규칙)). 다음 = 탑 높이 측정 메뉴 + EMP(상위 결정 31). [근거](<_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/Plan.md#10-implementation-and-user-test>) |
| 2026-11-03 | 방어 타워 공격 표현·소리 개편 완료: 타워 공격 연출을 종족 분기에서 **타워 공격 프로필**(공격 방식 투사체/번개/지면 분출 · 재생 기준점 · 프리셋)로 바꾸고 Human · RuneSpire 값을 이전(VineTower 행 없음 → 재생 안 함), `SoundConfig` 타워 공격음 칸(건물 종류 + 종족) · `AudioManager.PlayTowerAttackSfx`(「우선」) · 호출 자리 구현(클립 없음 — 무음), 옛 연출 코드 · 1회성 메뉴 최종 삭제, 규칙 Buildings 12 · Sound 3 · 15 · 16 개정 반영. 사용자 테스트 PASS(빌드 멀티 실기 · 회귀 스위트 PASS(삭제 전, 규칙) · 삭제 뒤 재실행 PASS(사용자 명시 보고)). 커밋 `d719fa53`, 지원 스킬 머지(`5669e170`) 뒤 회귀 스위트 PASS · 푸시 `da5c561b`. [근거](<_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/Plan.md#15-implementation-and-user-test>) |
| 2026-11-03 | 유닛 공격 효과음 묶음 재편 1단계 1-B · 1-C 완료: 새 문서 `UnitAttackProfile.md`와 가이드 · 목록 · 사운드 규칙 1 · 13 개정(1-B), SFX 동시 재생 개편(전체 16 · 같은 클립 3개 · 0.05초 · 우선 끊기, `167410e8`) · 보정 도구 길이 경고(`ee7049cd`) · 1회성 메뉴로 VFX 프리팹 AudioSource 4개 끄기 · SoundConfig 「찾을 수 없음」 참조 정리(메뉴 실행 결과 미커밋). 사용자 테스트 PASS(LittleKnight 재생 · 회귀 스위트 PASS(규칙)) — 큰 전투 청취는 사용자 결정으로 연기(실기 미검증). [근거](<_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/Plan.md#17-stage1-user-test>) |
| 2026-10-28 | 서버 권위 투사체 전체 완료 — EagleArcher 손 화살 후속: 수정안 A(`2de0ed28` 프리팹 손 화살 기본 위치 · 회전 = 공격 클립 값, 개발 전용 진단 `[EAGLE-ARROW]`)와 수정안 C(`5510b175` 날아가는 화살이 손 화살 아래 출발 지점 `ArrowLaunchPoint`에서 출발, 출발점을 화면 Root 투영 뒤에 읽음 — 피해 판정 · 착탄 시각 불변) 사용자 테스트 PASS(멀티 로그 정상 scoped · 회귀 스위트 PASS(규칙)). 단계 A~E · P5와 합쳐 투사체 대상 전원 완료. main 병합: 브랜치 전체(사용자 SFX 작업 커밋 포함, 사용자 결정). 확인용 진단은 사용자 결정으로 삭제(`6971072d`), 남은 후속 R-A1~R-A3 · 수정안 B는 진행 안 함(사용자 결정, 현재 상태 유지 — [12-8](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#12-8-closing-decisions>)) *(2026-10-28 갱신 — 직전 「남은 후속 R-A1~R-A3 · 수정안 B · 진단 유지/삭제는 기록만.」)*. [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#12-7-fix-c-result>) |
| 2026-10-28 | 10:36·10:38 새 Android 캡처 정상 저장·개별 프레임 분석. 종료/비활성화 로그 비용이 남고 작업량/역할/APK 동등성 미확정으로 교정 효과를 확정하지 않음. 이번 분석의 코드 수정·파일 삭제 없음. [근거와 한계](History/ImplementationVerificationHistory.md#android-performance-20261028-latest-captures) |
| 2026-10-28 | recovery 진단 Info 호출스택의 선택 생략과 UTF-8 예산 검사 임시 문자열 제거 구현·CLR 확인(누적 10소스). Warning/Error/Exception 보존, Unity 컴파일 확인·File 메뉴 Build And Run 시도, 완료·설치·새 실기는 미확인. [의도 변경·보류 범위](History/ImplementationVerificationHistory.md#android-performance-20261028-disable-log) |
| 2026-10-28 | 최종 최적화 묶음 뒤 사용자 테스트·Android 새 캡처 2개 분석. 표현 Update 0B 표본과 비활성화 로그/GC·로딩/Canvas 지연을 분리하고, 사용자 요청으로 중복/옛 PC 캡처 6파일 정리. 전체 개선율·역할·전체 기능 수용은 미확정. [측정·삭제/보존 범위](History/ImplementationVerificationHistory.md#android-performance-20261028-field-captures) |
| 2026-10-28 | 근거를 확보한 Android 최적화 묶음 총 9소스 구현 단계 마무리. 마지막 sequencing 제거 버퍼/retained scope 집합 재사용·key 검색 predicate 제거의 CLR 동등성 확인, 최종 9소스 Unity 컴파일 확인·Android Build And Run 시도, 완료·설치·새 실기는 미확인. [범위·보류](History/ImplementationVerificationHistory.md#android-performance-20261028-final-bundle) |
| 2026-10-28 | UnitView native 공격 marker 검증의 임시 List 제거 구현·CLR 동등성 확인. 거부 순서·원순서·공격 writer 유지, 이번 추가분 Unity 컴파일 확인, 새 빌드·실기는 미확인. [근거](History/ImplementationVerificationHistory.md#android-performance-20261028-native-markers) |
| 2026-10-28 | UnitFactory 타격 marker 배열의 List·확장 배열·복사 할당을 정확 크기 배열로 줄이는 후속 구현·CLR 동등성 확인. Unity 컴파일 확인·Android Build And Run 시도, 완료·설치·새 실기는 미확인. [범위와 근거](History/ImplementationVerificationHistory.md#android-performance-20261028-hit-markers) |
| 2026-10-27 | 서버 권위 투사체 마무리 정리 P5 코드 · 문서 완료 · 사용자 테스트 PASS(2026-10-28 — 멀티 2경기 로그 정상 · 회귀 스위트 PASS, [실기 기록](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#20-10-p5-field-check-20261028>)) *(2026-10-28 갱신 — 직전 「(사용자 확인 대기)」)*: 결정 P5-A ~ P5-J 추천안 채택 → 닿지 않는 코드 · 주석 블록 삭제(`9cefe80d`), 이행 스위치를 투사체 분류 질문으로 교체 — handshake 토큰 값 · 스키마 6 유지(`b73c0993`), 이행 전용 진단 칸 삭제 · 진단 형식 버전 상향(`d77b8e68`). 규칙 문서 상태 표시 · 적용 범위 문구(Buildings 규칙 12) · 네트워크 TDD 서버 투사체 절 반영. 커밋 당시 정적 확인만이었고, 컴파일 · 회귀 스위트 · 멀티 실기는 2026-10-28 사용자 확인으로 닫혔다 *(2026-10-28 갱신 — 직전 「정적 확인만 — 컴파일 · 회귀 스위트 · 멀티 실기는 사용자 확인 대기.」)*. [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Plan.md#11-9-p5-execution-log>) |
| 2026-10-27 | 서버 권위 투사체 화살 도달 거리 후속 완료 · main 반영: EagleArcher 화살이 대상에 약간 못 미쳐 사라지던 문제를 화살 프리팹 자식 위치 조정(수정안 (c), `33ce4257` — 데이터만, 피해 시각 불변)으로 고쳐 13:45 멀티 실기 로그 정상(scoped)·사용자 「잘 수정된 것 같고」 → 사용자 테스트 PASS(회귀 스위트는 무언급 PASS 기준). 단계 E 전체가 `origin/main`에 fast-forward(`33ce4257`). 스위치 정리(P5)와 후속 후보 R-A1~R-A3은 남음. [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-10-arrow-reach-followup>) |
| 2026-10-27 | Android 표현 경로의 Wave 임시 할당·진단 조립과 Projectile 상태 재사용·표본 뒤 문자열 최적화 구현 및 새 Profiler 캡처 분석 기록. CLR 동등성 확인과 Unity 컴파일·개별 Update 0B 관측 범위이며 전체 성능 향상률은 미확정. 이후 공통 GameLog 중간 문자열 제거도 구현·CLR·Unity 컴파일 확인, 새 실기 전이다. [상세](History/ImplementationVerificationHistory.md#android-performance-20261027-capture-review) |
| 2026-10-27 | 서버 권위 투사체 단계 E 완료: EagleArcher(팀별 화살 tracer Blue · Red — 사용자 메뉴 실행 에셋 `be9b6e1a`, 착탄 이펙트 없음)와 MushroomBomber(옛 서버 writer 스냅샷 발행 끔, Client 독 VFX 시작을 화면 착탄까지 보류)가 서버 투사체로 전환(`5b8fb82e`, 스위치 `6,7,12,17,21,24,26;tower:human` — 투사체 유닛 7종 전원). 회귀 스위트 1차 FAIL은 화상 v2 프리팹의 검사 재현 한계로 검사 코드만 수정(`a5aa781d`) → 재실행 오류 없음. 사용자 육안 「잘 작업된 것으로 보여」·실기 로그 scoped → **단계 E 사용자 테스트 PASS**. 화살 도달 거리 후속·스위치 정리(P5)는 남음. [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#19-stage-e-field-check-20261027>) |
| 2026-10-27 | 상태 이펙트 화상 v2·튐 수정 완료: 몸통 폭 맞춤(`eb660f70`)·카메라 쪽 당김(`7f787d21`) 뒤 사용자가 화상을 v2로 다시 만들어 연결(`5dd22db7`, 앞 두 옵션은 꺼짐), 뒤집힌 Client에서 화상·독이 회전 중 옆으로 튀던 문제를 따라가기 직전 바로잡기로 수정(`ec621589`). 04:15 멀티 실기 사용자 「특별히 문제 발견되지 않음」·로그 정상(scoped) → 사용자 테스트 PASS(회귀 스위트는 같은 날 정한 무언급 PASS 기준), `origin/main` 병합 `0a47f37f`(병합 뒤 Unity 컴파일 미확인). 가시성 강화는 ROADMAP 후속. [근거](<_Tasks/2026-10-26/18_34_status-effect-width-fit/Research.md#13-튐-수정-뒤-멀티-실기-확인과-작업-완료-2026-10-27-0415-로그>) |
| 2026-10-26 | 서버 권위 투사체 중간 단계: 단계 D(`a0a23423` InfernoSpirit·FoxMagician)와 D-2(`fb77548c` Client 사망 표현·화상 VFX를 화면 착탄까지 보류, 기기 파티클 오류 수정)가 서버 투사체로 동작하고, D-2까지 main 병합·원격 반영(`f367cb52`). 실기 로그 scoped·사용자 육안 정상 → **단계 D·D-2 사용자 테스트 PASS**(2026-10-27 정정 — 회귀 스위트는 사용자 FAIL 언급 없음 → PASS 간주, BearGuard 화상 크기 U-20은 화상 v2 Task로 종결, 늦은 접속은 사용자 결정으로 실기 테스트 생략. 종전 「회귀 스위트 미보고라 단계 D 사용자 테스트 PASS가 아니다 — BearGuard 화상 VFX 크기 결정 대기」), EagleArcher·MushroomBomber 남음. `NET-TIME-002` 문장 정리는 같은 날 사용자 결정으로 현재 동작에 맞춰 반영(종전 「… 개정 승인 대기」). [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#17-stage-d2-death-hold-check-20261026>) |
| 2026-10-23 | UI후속 구현/기수용 항목에 이어 최종 랭킹10행 높이·배치 사용자 정상 확인 완료. UI39파일 de2a424b와 통합기록69b5e5c4 로컬main FF 완료·push 없음. 빌드 완료/설치/실행의 에이전트 직접 관측과 구분. [구현과 수용 범위](_Tasks/2026-10-19/15_41_ui-layout-audit/Research.md#ui-layout-implementation-acceptance-20261023) |
| 2026-10-21 | 랜덤 매칭 정상 진입・상대 인터넷 단절 시 Host 30초 실패 복구・복구 후 재매칭 교정 사용자 수용 완료. 인증/취소 경쟁 등 별도 미관측과 원 HTTP 429 미확정은 보존. [근거](_Tasks/2026-10-20/12_19_matchmaking-environment-diagnosis/Research.md#13-랜덤-매칭-세-단계-사용자-수용-완료--2026-10-21) |
| 2026-10-21 | 서버 권위 투사체 중간 단계: 단계 A~C(`d09cc4a9` StreamSpirit · `639ac1aa` Tank·CannonCart · `64b743c8` 사망타 숫자 · `b819dc51` 인간 대포 타워)가 서버 발사 → 착탄 때 피해로 전환. 사용자 육안 확인·회귀 스위트 PASS(Console)·실기 로그 scoped 범위이며 작업 전체 완료가 아님 — 단계 D(InfernoSpirit·FoxMagician) 진행 중, EagleArcher·MushroomBomber 남음. [근거](<_Tasks/2026-10-19/13_30_server-authoritative-projectile/Research.md#15-stage-c-human-cannon-tower-check-20261021>) |
| 2026-10-21 | 로그 보관 ZIP 생성 에디터 도구(`Hexiege/Logs/Create Log Archive ZIP`, 업로드는 사용자) 사용자 실행 ZIP 3회·메인 세션 다운로드 대조 확인. 이후 KST 날짜 기준 변경(`fd4c04cb`)은 실행 확인 기록 없음. [근거](<_Tasks/2026-10-20/12_02_log-archive-zip-tool/Plan.md#8-실행-기록>) |
| 2026-10-20 | 익명 명시 로그아웃 자격 정리・매칭 실패 회차 복구 교정 뒤 원래 새 빌드 기기↔Editor 조합의 매칭 성공을 사용자 수용. 다른 회귀 실기는 별도. [근거](_Tasks/2026-10-20/12_19_matchmaking-environment-diagnosis/Research.md#11-원래-실패-조합의-사용자-매칭-수용) |
| 2026-10-19 | 차지 유닛(InfernoSpirit·FoxMagician) 차지→발사 시점 분리(클립 `OnAttackCharge` = 차지 VFX·lease 확인만, `OnAttackHit` = 투사체+발사음, 취소 시 차지 정지)·Fox tracer/impact 연결·Inferno 불티 재질 교체를 싱글·멀티 사용자 시각 확인 범위에서 수용. 서버 피해 시점 무변경, 로그 검증 없음·회귀 스위트 미보고. [근거](<_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Research.md#9-implementation-result>) |
| 2026-10-19 | QuakeSpirit 공격 VFX 재제작(6갈래 바닥 균열·흙먼지 퍼프·파편, 기존 공격 슬롯) 사용자 승인. 보이는 범위 약 1.6 > 피해 반경 1.0은 사용자 선택이며 피해 규칙 무변경. [근거](<_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md#13-quakespirit-attack-vfx-rework>) |
| 2026-10-19 | Fox marker fixture의 기본 Quaternion 비교 교정 후 전체 회귀 suite 사용자 PASS 수용. production·Bloom 무변경, 기기 플레이/공격 시각·HP 수용과 구분. [근거](<_Tasks/2026-10-19/15_21_regression-suite-contract-fixes/Research.md#6-사용자-전체-suite-pass-수용과-최종-정리>) |
| 2026-10-19 | 결과 화면의 공용 배경·게임 입력 차단/복원과 중첩·재경기·이탈·강제 실패 대응을 안내된 6항목 사용자 정상 확인 범위에서 수용. [근거](<_Tasks/2026-10-19/04_39_game-end-modal-input/Research.md#7-사용자-6항목-정상-확인수용과-후속-정리>) |
| 2026-10-18 | 사용자 승인으로 PR 없이 랠리 작업 `af5ac268`을 로컬 main에 fast-forward 통합. 원격 push 미실행. [근거](<_Tasks/2026-10-13/10_37_rally-point-fix/Research.md#9-10-pr-없는-로컬-main-통합-완료-2026-10-18-메인-수행-인계>) |
| 2026-10-18 | 랠리 사용자 수용 후 승인된 비활성·미참조 코드 정리와 별도 검증 완료. 활성 토큰 동일성 확인과 신규 실기·main 병합은 구분. [근거](<_Tasks/2026-10-13/10_37_rally-point-fix/Research.md#9-9-불필요-코드-정리-완료별도-검증-programmer메인-전달값>) |
| 2026-10-18 | AI 랠리 5번도 사용자 싱글 정상 확인 범위에서 수용. 불필요 코드 정리·main 병합 준비는 승인 후 진행 단계로 구분. [근거](<_Tasks/2026-10-13/10_37_rally-point-fix/Research.md#9-7-ai-5번-사용자-싱글-수용과-코드-정리main-병합-준비>) |
| 2026-10-18 | 이동 도중 랠리 목적지 건설 후속 수정의 싱글·멀티 정상 동작을 사용자 확인 범위에서 수용·종결하고 사양 문서를 동기화. AI 5번·전체 경로 차단 대응은 별도. [근거](<_Tasks/2026-10-13/10_37_rally-point-fix/Research.md#9-6-후속-수정의-사용자-싱글멀티-확인과-수용-2026-10-18>) |
| 2026-10-18 | 랠리 최초 수정 `9aa921f9`의 사용자 싱글 1·2·3·4·6 정상 관찰·멀티 확인 보고 기록. AI는 미확인, 이동 중 건설 문제는 당시 후속 OPEN(후속 수용은 위 행). [근거](<_Tasks/2026-10-13/10_37_rally-point-fix/Research.md#9-2026-10-18-사용자-실기-보고와-후속-조사-범위>) |
| 2026-10-15 | VFX 코드 후속(2026-10-13~15) — Bloom 힐 개수 계약·RuneSpire 번개 크리스털→가슴 조준·상태 이펙트 크기 맞춤·차지 사망 정지·측정 도구 스케일 버그, 사용자 실기 확인. 번개 사망 시 끝점 어긋남 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-1437a37849308e14) |
| 2026-10-15 | SOLO 공통 이동 복귀 사용자2경기·runtime 분석의 focused 수용. 전25종/멀티/global 수용·native 메뉴 PASS와 구분하며 광산·랠리는 제외. [원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-solo-1) |
| 2026-10-15 | 공통 이동 복귀의 공간 정합·endpoint 중복 방지 구현과 controlled 검증. 이후 수용은 같은 날짜 수용 행을 따른다. [원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-solo-2) |
| 2026-10-15 | 원래 승인 교정의 에셋·코드 반영 감사 및 입증된 누락 복원 종결. Fox 원래2:25와 기존 SOLO clock/pursuit를 보존하며 새 전체 실기 수용은 아님. [원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-solo-3) |
| 2026-10-13 | 멀티 최초 경기 맵 준비 실패 안내(규칙 M-2) [상세 원문](History/ImplementationVerificationHistory.md#milestone-3e8fb934896bb20e) |
| 2026-10-04 | BloomFairy §18 최종 자동 gate/빌드 시도 인계 동기화 [상세 원문](History/ImplementationVerificationHistory.md#milestone-0f2c538f07439ea8) |
| 2026-10-04 | BloomFairy §18 최종 코드/정적 인계 문서화 [상세 원문](History/ImplementationVerificationHistory.md#milestone-f00e1ac0a080e387) |
| 2026-10-04 | BloomFairy §18 UnitView 코드 반영 인계 문서화 [상세 원문](History/ImplementationVerificationHistory.md#milestone-5591c357ddf2e01d) |
| 2026-10-04 | BloomFairy 새 두 run·Movie_002 분석 문서 보강 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-639c407b76e22775) |
| 2026-10-03 | 01_03 사용자 경기 분석 문서 반영(추가코드교정 없음) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-03 | 공통 복구·Torrent 승인 발사 교정 구현 및 통합 인계(실기 OPEN) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-02 | 17_05 공통 전투 후 복귀 실기 분석 반영(교정 아님) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-02 | 역할교대 이동 최종 분석 반영(코드 교정 아님) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-02 | TorrentSpirit 역할교대 두 경기 파도 분석 반영(이동 원인 분석 대기) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-02 | TorrentSpirit 최신 실기 분석 반영 [상세 원문](History/ImplementationVerificationHistory.md#milestone-3e4c793b242010db) |
| 2026-10-02 | TorrentSpirit byte/clock 로그 최종 구현·정적 재컴파일 확정 인계(게임 PASS 아님) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-10-02 | TorrentSpirit 전 경기 사건 Dev 로그 구현 인계 [상세 원문](History/ImplementationVerificationHistory.md#milestone-27d7abd7e87de52a) |
| 2026-10-01 (2차) | 규칙↔구현 전수 점검 중 코드 설명 정정 일부 완료. 다른 분류·부분 완료·실기 미확인 경계는 원문을 따른다. [원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-audit-01) |
| 2026-10-01 | 팝업 로그 커버리지 + 「잡은 적 없는 몫을 놓는」 결함 수정이 실기로 확인됐다 [상세 원문](History/ImplementationVerificationHistory.md#milestone-fe2e0cde4e4eb337) |
| 2026-10-01 | TorrentSpirit 두 경기 실기 근거 문서 반영(작업 완료 선언 아님): 관측/display 17→32·HP 변화 45→121·Client heal 4→36 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-09-30 | 「경기 종료 후 UI」 마무리 회차 [상세 원문](History/ImplementationVerificationHistory.md#milestone-d9311030539c1b56) |
| 2026-09-30 | SpearMan 0:25 focused 실기 PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-a1ad88aa498f30c1) |
| 2026-09-30 | SpearMan 0:25 생산 타임라인 저장·Unity 자동 검사 두 메뉴 PASS / focused 실기 OPEN [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-09-30 | LionKnight 두 타격 focused 실기 PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-3319e3d37fcfa1f7) |
| 2026-09-30 | LionKnight 두 타격 설정 저장 및 첫 실기 [상세 원문](History/ImplementationVerificationHistory.md#milestone-1a6842ceac95b683) |
| 2026-09-30 | BearGuard 0:13 focused 실기 PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-ba34c68c61ab7fed) |
| 2026-09-29 (2차) | 싱글 맵 실패 UI 후속의 투영·라벨·상태 줄·강제 실패 수단 구현 및 당시 실기 검증. 남은 멀티 판단·미관측 범위는 원문 참조. [원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-ui-01) |
| 2026-09-29 | 경기 종료 후 UI·프로세스 [상세 원문](History/ImplementationVerificationHistory.md#milestone-1fefe68e7110ff3d) |
| 2026-09-29 | BearGuard 0:13 Unity 두 self-validation PASS·Android 빌드 시작 화면 확인 / 실기 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-0ef0b24052f3d73b) |
| 2026-09-29 | BearGuard 0:13 생산 타격 설정·명시 연결 구현 / Unity 검증·실기 대기 [상세 원문](History/ImplementationVerificationHistory.md#milestone-c3ae42bb416a07ac) |
| 2026-09-29 | TideSpirit 1:15 공격 시각 focused PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-7ee7e8dc4cfc7fa6) |
| 2026-09-29 | TideSpirit 1:15 생산 설정·명시 연결 구현 / Unity 두 메뉴 PASS · 실기 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-b12b1a3fea3762bd) |
| 2026-09-29 | BoulderSpirit 1:10 공격 시각 focused PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-1e58dac98240305b) |
| 2026-09-29 | BoulderSpirit 1:10 Unity 재검증 PASS·Android 빌드 시작 관찰 [상세 원문](History/ImplementationVerificationHistory.md#milestone-5b4dcda15281c399) |
| 2026-09-29 | BoulderSpirit 1:10 저장값 동기화 [상세 원문](History/ImplementationVerificationHistory.md#milestone-0356a038573d3757) |
| 2026-09-29 | BoulderSpirit 1.50초 교정 후 focused 화면 수용 / 별도 LittleKnight MOVE-AUTH FAIL [상세 원문](History/ImplementationVerificationHistory.md#milestone-e957bced01f0bc9b) |
| 2026-09-28 | EmberSpirit 명시 Attack 연결 focused PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-f444c11a2f621684) |
| 2026-09-28 | RabbitTrickster 명시 Attack 연결·0:20 타이밍 focused PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-d46d26d7bcb7cca7) |
| 2026-09-28 | Fox 피해 표시 지연 focused 사용자 수용 / Dust focused 로그 CONDITIONAL PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-58876dfa5687a20e) |
| 2026-09-27 | 경기 종료 후 UI·프로세스 [상세 원문](History/ImplementationVerificationHistory.md#milestone-8ad175733f176b55) |
| 2026-09-24 | 경기 종료 후 UI·프로세스 [상세 원문](History/ImplementationVerificationHistory.md#milestone-681f7d536f25f19c) |
| 2026-09-22 | 경기 종료 후 UI·프로세스 [상세 원문](History/ImplementationVerificationHistory.md#milestone-66f5e991995721f2) |
| 2026-09-22 | InfernoSpirit 이동·방향·VFX focused 교정 PASS/CLOSED [상세 원문](History/ImplementationVerificationHistory.md#milestone-9d59b64f1b5dfc2e) |
| 2026-09-21 | 경기 종료 후 UI·프로세스 [상세 원문](History/ImplementationVerificationHistory.md#milestone-9d34baf316ec5584) |
| 2026-09-20 | BattleAxe production 타격 시점 교정·focused Android 로그 CONDITIONAL PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-c0aaa53474361a6b) |
| 2026-09-15 | 맵 테스트 모드 삭제(T1~T3) + 재경기 랜덤 맵(A~D) [상세 원문](History/ImplementationVerificationHistory.md#milestone-97491641f9c00a6b) |
| 2026-09-14 | 재경기 맵 규칙 개정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-b10aa4a554d6b3ae) |
| 2026-09-14 | 초기 골드 5000 의 정체 확정 · 맵 테스트 모드 삭제 결정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-0a201ccc4bcb7c80) |
| 2026-09-14 | 무작위 맵 3단계 [상세 원문](History/ImplementationVerificationHistory.md#milestone-762ed57de971537b) |
| 2026-09-14 | QuakeSpirit focused Android Host/Client 실기 로그 CONDITIONAL PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-84f6170b1c99d06b) |
| 2026-09-14 | QuakeSpirit production marker/config 정렬·Supported 승격 자동 게이트 CONDITIONAL PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-b1d608aa5910d8bd) |
| 2026-09-14 | RhinoBreaker 실제 Attack marker 교정 추가 실기·로그 CONDITIONAL PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-6b7eb98b9bc38d4b) |
| 2026-09-13 | 공격 진입 production typed target payload seam 교정·동일 범위 실기 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-3e94577c11f97512) |
| 2026-09-09 | 무작위 맵 2단계 결과의 멀티플레이 실기 검증 (처음) · 부분 검증 / 테스트용 임시 seed 1 → 11 [🔴 2026-09-14 갱신 [상세 원문](History/ImplementationVerificationHistory.md#milestone-64f551c38a0be888) |
| 2026-09-08 | 무작위 맵 2단계 K [상세 원문](History/ImplementationVerificationHistory.md#milestone-ff628e859bcbfc3b) |
| 2026-09-08 | 무작위 맵 2단계 [상세 원문](History/ImplementationVerificationHistory.md#milestone-8b83e99a9cc2c632) |
| 2026-09-08 | 토스트 중복 표시 수정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-8cabba420f9d09d9) |
| 2026-09-03 | 무작위 맵 1단계 [상세 원문](History/ImplementationVerificationHistory.md#milestone-a5bc99c0905a3668) |
| 2026-09-02 | C3 v6 exact-scope 표현 수명·복구 의미 교정 및 Unity 자동 gate PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-2e198b89107d24b0) |
| 2026-09-01 | C3 v5 동일 계약 멀티 실기 FAIL 및 C3-only 원인 분리 [상세 원문](History/ImplementationVerificationHistory.md#milestone-b13d6ef1e21286b1) |
| 2026-08-30 | C2 공격 연속성·사망 future-hit 취소 8종 집중 멀티 회귀 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-cd60fb8b16f2e73a) |
| 2026-08-28 | Tracer C2 통합 실기 FAIL 및 원인 분리 [상세 원문](History/ImplementationVerificationHistory.md#milestone-909470064f9f2cc5) |
| 2026-08-27 | Tracer C2 Snapshot·ImpactResult Shadow 구현·Editor 게이트 PASS / 멀티 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-347ef1b9c54b3023) |
| 2026-08-27 | Tracer C1 연속 Attack·독립 회차 결속 집중 멀티 PASS + observer v5 오탐 교정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-ef315767e7d449a7) |
| 2026-08-26 | Tracer C1 v3 독립 공격 회차 상관 교정·자동 검증 PASS / 멀티 실기 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-c37ecba6546db594) |
| 2026-08-26 | Tracer C1 1차 멀티 실기 FAIL 및 2차 교정 착수 [상세 원문](History/ImplementationVerificationHistory.md#milestone-130f947708900f65) |
| 2026-08-26 | Tracer C1 Legacy 공격 타겟·방향 교정 구현·자동 검증 PASS / 멀티 실기 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-6b1f929fbfa8fe2c) |
| 2026-08-25 | RootCrossAudit Android-safe compact terminal 최종 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-f8d4456868ef5b1e) |
| 2026-08-24 | B3 v10 중심 경로·건물 안전 Chase·전방 중심 복귀 집중 멀티 실기 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-63cede23cc58ab58) |
| 2026-08-24 | B3 v9 회전 복제 계측 PASS · 역할교대 실기 MOVE terminal FAIL / 전체 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-be72737cce4a4f82) |
| 2026-08-24 | 네트워크 종료 시점 가드 8곳의 실기 검증 [상세 원문](History/ImplementationVerificationHistory.md#milestone-a34b43345be84a72) |
| 2026-08-24 | 죽은 윈도우 경로 마지막 잔존 제거 + QA 기록 완전 중복 해소 [상세 원문](History/ImplementationVerificationHistory.md#milestone-1a84ba47615600e4) |
| 2026-08-24 | 에이전트 메모리 3개를 「인덱스 + 토픽」 구조로 분산 [상세 원문](History/ImplementationVerificationHistory.md#milestone-4917947b7dd6feb5) |
| 2026-08-23 | RootCrossAudit false-INCONCLUSIVE 진단기 교정 · 공식 재감사 OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-3ef2918686f166e2) |
| 2026-08-23 | B3 v9 최종 통합 정적 코드 게이트 PASS · 전체 FAIL/OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-ba455951f237e77f) |
| 2026-08-23 | B3 v9 pre-merge self-validation PASS · main 통합 진행 중 · 전체 FAIL/OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-b82dde7fd9deeeac) |
| 2026-08-23 | B3 v9 typed 공간 후보/preflight pre-merge 코드 게이트 · 전체 FAIL/OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-01c325a72a872a08) |
| 2026-08-21 | 전제 정정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-641c110f6b0d0435) |
| 2026-08-20 | B3 v8 경로 checkpoint/공간 타일 분리 코드 게이트 PASS · 전체 FAIL/OPEN [상세 원문](History/ImplementationVerificationHistory.md#milestone-0e3ed9947d184731) |
| 2026-08-20 | 네트워크 종료 시점 가드 전수 보강 8곳 [상세 원문](History/ImplementationVerificationHistory.md#milestone-bfeed869492c6763) |
| 2026-08-20 | 에이전트 메모리 손실 사고 [상세 원문](History/ImplementationVerificationHistory.md#milestone-7fdecd60d93d193b) |
| 2026-08-19 | 게임 종료 · 서버 종료 시점의 전투 뒷정리 [상세 원문](History/ImplementationVerificationHistory.md#milestone-a249c79b11d00912) |
| 2026-08-19 | 게임 종료 · 서버 종료 시점의 전투 뒷정리 [상세 원문](History/ImplementationVerificationHistory.md#milestone-f7d5685dae1fd192) |
| 2026-08-19 | 전역 로그 훅의 Error 수집 확대 + 전투 컨트롤러 RPC 가드 + 연구 흐름 로그 보강 [상세 원문](History/ImplementationVerificationHistory.md#milestone-0916935c30ea17e4) |
| 2026-08-18 | B3 재경로·제자리 걷기 목표 단위 교정 구현 [상세 원문](History/ImplementationVerificationHistory.md#milestone-7fbaaa52a7a8462e) |
| 2026-08-18 | B3 유한 재탐색 실기 회귀 진단 및 규칙 재개방 [상세 원문](History/ImplementationVerificationHistory.md#milestone-904a390fe1c87582) |
| 2026-08-18 | B3 최신 main 통합 및 Android Host 유한 재탐색 교정 구현 [상세 원문](History/ImplementationVerificationHistory.md#milestone-198730a7d614cf1c) |
| 2026-08-18 | B3 Android Host 경기 정지 진단 및 최신 main 통합 기준 확정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-24339bd2143512b1) |
| 2026-08-18 | 로그 체계(GameLog) 전환 [상세 원문](History/ImplementationVerificationHistory.md#milestone-7c091b94b90ae75d) |
| 2026-08-17 | 로그 체계(GameLog) 전환 [상세 원문](History/ImplementationVerificationHistory.md#milestone-ee9e038a7c34f4ec) |
| 2026-08-12 | MistShrine(HealShrine) 물안개 힐 시스템 구현 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-87e292342feeb2d4) |
| 2026-08-10 | MistShrine(HealShrine) 물안개 힐 재설계 기획 확정 + 방어 타워 표기 오류 정정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-136c4776060cbfb0) |
| 2026-08-08 | 랠리포인트 조준 시 반투명 오버레이 잔존 버그 수정 완료 (실기 테스트 PASS · 커밋 9a19cd5) [상세 원문](History/ImplementationVerificationHistory.md#milestone-5c6b8f38dd62449c) |
| 2026-08-08 | 건물 파괴 시 열린 패널/조준 UI 원복 구현 완료 (실기 테스트 PASS · 커밋 8c7fa01) [상세 원문](History/ImplementationVerificationHistory.md#milestone-efef73fd490d807e) |
| 2026-08-05 | 스킬 시스템 타입 C(전역 상태변경: 버프/디버프/CC/힐) Phase 2 구현 완료 (실기+멀티(클라) 테스트 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-56187617ca745427) |
| 2026-08-04 | 스킬 건물 시스템 Phase 1 구현 완료 (실기기 테스트 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-b898e915aa61598b) |
| 2026-08-04 | Unit ActionSequence Tracer B3 연속 이동 구현 및 Editor 조건부 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-e5072c1cff7e9aaa) |
| 2026-08-03 | Unit ActionSequence Tracer B2 서버 이동·SimulationFacing Shadow 25/25종 검증 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-eb63f651320b4c2e) |
| 2026-07-31 | 연구소 유닛 강화 시스템 + 전투 스탯 ×10 스케일 개편 + 연구 패널 UI 구현 완료 (기능·멀티플레이 실기 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-62d3c683a2e80148) |
| 2026-07-29 | Unit ActionSequence Tracer B1 양방향 이동 pose 검증 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-fd111e9a8b28caba) |
| 2026-07-29 | Unit ActionSequence B1 잘못된 Collider 진단 가정 제거 [상세 원문](History/ImplementationVerificationHistory.md#milestone-6c2e8d3c60929225) |
| 2026-07-29 | Unit ActionSequence Tracer B1 rollback 검증 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-0322b6b163c65a44) |
| 2026-07-27 | Unit ActionSequence Tracer B1 asset migration·Presentation seam 적용 [상세 원문](History/ImplementationVerificationHistory.md#milestone-473e37d3a4c6c263) |
| 2026-07-27 | Unit ActionSequence Tracer B0 Visual Root migration readiness PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-33a08529f84433f9) |
| 2026-07-27 | Unit ActionSequence Tracer A2 server-authoritative pose seam shadow 구현·멀티플레이 런타임 PASS [상세 원문](History/ImplementationVerificationHistory.md#milestone-079393e95c89efd1) |
| 2026-07-22 | Unit ActionSequence Tracer A1 Pure Application 계약·stateful reducer 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-7f93b9916af2b7b1) |
| 2026-07-22 | Unit ActionSequence Tracer A0 Shadow Melee Sequence 구현·사용자 멀티 계측 통과 [상세 원문](History/ImplementationVerificationHistory.md#milestone-73b3538feee0decb) |
| 2026-07-22 | 최신 main 반영 후 유닛 전투 문서 재감사 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-07-20 | QuakeSpirit(대지의 정령) 착탄형 즉발 범위 딜러 구현 완료 (특수 유닛 5종 마지막 = 5종 전량 + InfernoSpirit DoT까지 전부 완료, QA PASS·멀티플레이 실기 로그 검증 완료) [상세 원문](History/ImplementationVerificationHistory.md#milestone-71da2aa006a17b47) |
| 2026-07-20 | InfernoSpirit(지옥불 정령) 단일 대상 지속 피해(DoT) 구현 완료 (특수 유닛 5종 중 5번째 = 전 5종 완료, QA PASS·사용자 실기 완료) [상세 원문](History/ImplementationVerificationHistory.md#milestone-fd11c55cc62b431d) |
| 2026-07-20 | InfernoSpirit Legacy 특수 공격 반영 — 주 타깃 직접 25 후 적 유닛에만 DoT 5/초×3초(총 15), 건물은 직접 피해만 적용. 사용자 실기 범위에서 기능 확인. 공격 방향 공통 수정은 사용자 결정으로 별도 보류했다. |
| 2026-07-20 | QuakeSpirit Legacy 즉발 AoE 반영 — 주 타깃 20, 반경 내 다른 적 유닛·적 건물 10(50% 올림)을 서버에서 적용하고 Host/Client HP 로그를 확인. 기본 Attack marker와 규칙 v2 sequence/ImpactPoint는 미완료로 유지했다. |
| 2026-07-20 | 멀티플레이 유닛 이동·공격 동기화 규칙 v2 일괄 개정(문서/설계만, 런타임 변경 없음) [상세 원문](History/ImplementationVerificationHistory.md#milestone-5690f7ca4959e3c4) |
| 2026-07-20 | FlatTop 11×21 무작위 대전 맵 구현 계약 문서 동기화 완료(미구현) [상세 원문](History/ImplementationVerificationHistory.md#milestone-11aeb70840fcc8d4) |
| 2026-07-19 | FlatTop 11×21 무작위 대전 맵 기획·규칙 문서화 완료(구현 예정) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-07-19 | MushroomBomber(버섯폭격기) 착탄형 범위 DoT 딜러 구현 완료 (특수 유닛 5종 중 4번째, QA PASS·사용자 실기 완료) [상세 원문](History/ImplementationVerificationHistory.md#milestone-aaff2b80704781de) |
| 2026-07-18 | BloomFairy(꽃요정) 힐러 + HoT/DoT 공용 시간 지속 효과 시스템 구현 완료 (특수 유닛 5종 중 3번째, 사용자 실기 완료) [상세 원문](History/ImplementationVerificationHistory.md#milestone-fdd518f4092fa904) |
| 2026-07-18 | 이메일 인증 플로우 보정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-9d4c5b354eedeb1f) |
| 2026-07-17 | TorrentSpirit(물의 상급 정령) 파도형 이동 AoE + 힐 서브시스템 구현 완료 (특수 유닛 5종 중 2번째) [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-07-17 | 도끼병(BattleAxe) 휩쓸기형 AoE 구현 완료 (특수 유닛 5종 중 첫 구현, 사용자 실기 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-c922bb891dc3ae0e) |
| 2026-07-17 | 매치메이킹 404 수정 [상세 원문](History/ImplementationVerificationHistory.md#milestone-377188e4f82e6688) |
| 2026-07-16 | 로비 프로필/랭킹 클라우드 연동 1차 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-2cd83c4f8c4440e1) |
| 2026-07-15 | Android AAB 빌드 용량 최적화 완료 (main 반영) [상세 원문](History/ImplementationVerificationHistory.md#milestone-c52d481ae51e537d) |
| 2026-07-13 | 코드 정리 3건 완료 (실기 통과, main 반영) [상세 원문](History/ImplementationVerificationHistory.md#milestone-0c80ccbc2a885d50) |
| 2026-07-13 | 이동/Walk 애니메이션 동기화 완료 (레벨 동기화 전환, 실기/로그 검증 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-2a8070298cc90271) |
| 2026-07-12 | 전투 타격 타이밍 동기화 완료 (실기/로그 검증 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-c146c8b45575643f) |
| 2026-07-09 | 인게임/로비 볼륨·음소거·프로필 버튼 UI 로직 연결 완료 (2026-07-10 실기 PASS) [상세 원문](History/ImplementationVerificationHistory.md#milestone-b976ba1378670d94) |
| 2026-07-08 | 사운드 시스템 실기 버그 3종 수정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-2b7306a3df00fc38) |
| 2026-06-27 | Google 로그인 실기 디버깅 완료 (로그인 성공) [상세 원문](History/ImplementationVerificationHistory.md#milestone-7550a7415e58609a) |
| 2026-06-26 | 방 만들기 취소 후 텍스트 잔류 버그 수정 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-26 | 게임포기 시 로딩 인디케이터 미해제 버그 수정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-ebd5e656612c50e9) |
| 2026-06-26 | IUnitFactory 인터페이스 도입 완료 (Bootstrap 의존성 제거 리팩토링) [상세 원문](History/ImplementationVerificationHistory.md#milestone-0c52d0adea14090b) |
| 2026-06-25 | 랜덤 매칭 2회차 실패 버그 수정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-6437b7e96d17018a) |
| 2026-06-25 | RuntimeLogger 유틸리티 생성 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-25 | GameBootstrapper.Setup.cs 하드코딩 배열 파생 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-2447e604bf04ba0e) |
| 2026-06-25 | 코드 구조 개선 Phase 2 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-2a0d3d4ced2b82a5) |
| 2026-06-23 | document-manager 에이전트 신규 생성 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-23 | 코드 정리(클린업) Phase 1 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-1d7b8e656b0aac34) |
| 2026-06-23 | 스플래시 화면 로그인 흐름 개선 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-23 | 로그인 팝업 CloseButton 무반응 수정 완료 — AnonymousWarningPopup / NetworkErrorPopup 두 팝업에 `_closeButton` SerializeField 추가 + Inspector 연결. CloseButton GO가 씬에 활성화 상태로 존재했으나 코드 필드 누락으로 클릭 무반응이던 버그 해결. |
| 2026-06-23 | LoadingIndicator 전수 적용 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | ConfirmPopup z-order 버그 수정 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | BlockingOverlay 씬 전환 버그 수정 완료 — DontDestroyOnLoad 루트 GO 제약. Canvas SO 구조(0/100/200/300) 수립. RuntimeLogWriter [DEBUG-TEMP] 코드 제거. |
| 2026-06-22 | ProfileView 로그아웃 버튼 UI 추가 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | Lobby 탭 패널 CanvasGroup 에디터 사전 부착 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | LoadingIndicator 최소 표시 시간 1초 보장 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | LoadingIndicator 독립 Canvas(300) 추가 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | ConfirmPopup + NetworkErrorPopup 씬 버그 수정 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-22 | BlockingOverlay 씬 전환 후 미표시 버그 수정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-d2698fee035d8188) |
| 2026-06-20 | LogRules.md 작성 완료 — 런타임 로그 + QA-Fix 로그 규칙 통합. 실기기 Logcat 공유 방식 확정. WORKFLOW.md Log.md 섹션 이동. |
| 2026-06-18 | 전역 UI 시스템 도입 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-1d781d78610b2c36) |
| 2026-06-15 | Lobby.unity 규칙 전수 재점검 및 추가 수정 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-24f8e1ed783bcd5e) |
| 2026-06-10 | 전 종족 AI 빌드오더 시나리오 문서 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-10 | AI 시나리오 ScriptableObject 3종족 개편 완료 — 종족별 단일 에셋(3시나리오 내장), Domain 레이어 아키텍처 정리(DifficultyLevel/BuildOrderStep/AIActionType), 종족 분기 로드 구현 |
| 2026-06-10 | 사운드 시스템 코드 구현 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-2e63e82f37cf7085) |
| 2026-06-10 | Firebase-UGS OIDC Bridge 구현 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-08 | 전체 유닛 사망 VFX 적용 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-08 | 멀티플레이 유닛 사망 GO 미파괴 + 이펙트 미재생 버그 수정 (NGO Despawn 패턴 정립) [상세 원문](History/ImplementationVerificationHistory.md#milestone-d9e0b4cd0a5f502f) |
| 2026-06-08 | 유닛 VFX 디테일 개선 3종 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-d9d1fcf0f00f7cd0) |
| 2026-06-06 | NetworkGameManager 고아 필드 + Game씬 중복 NGM 제거 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-05 | 자동생산 재등록 슬롯 중복/누락 버그 구조 개선 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-05 | 자동생산 완료 사이클 슬롯2 깜빡임 버그 수정 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-05 | BuildingView Missing Script 정리 완료 — Spirit/Transcendence 건물 프리팹 8개에서 삭제된 BuildingView 컴포넌트 참조 제거. Editor 스크립트 1회 실행으로 일괄 처리. |
| 2026-06-05 | 신규 유닛 프리팹 컴포넌트 부착 에디터 스크립트 완료 — Human 5종·Spirit 6종·Transcendence 5종 × Blue/Red 총 32개 프리팹에 UnitView/AnimationEventRelay/NetworkUnit 등 컴포넌트 자동 부착. Assets/Editor/Setup/SetupNewUnitPrefabs.cs. 실기 테스트 예정. |
| 2026-06-02 | Human CannonTower 초기 방향 설정 완료 — BuildingFactory.GetInitialRotation() 신규. "내 진영 vs 상대 진영" 기준으로 회전 결정(Blue/Red 팀 색깔 기준 아님). ViewConverter.IsFlipped로 로컬 팀 판별 → 상대 포탑 Y180도, 내 포탑 기본값. 실기 테스트 PASS. |
| 2026-06-02 | UnitStatsConfig 미사용 필드 제거 + 스탯 정비 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-06-01 | 방어 타워(AutoTower) 공격 기능 구현 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-31 | 건물 업그레이드 생산 상태 처리 오류 수정 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-30 | 로비 UI 에셋 제작 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-29 | BuildingActionPanelUI 씬 계층 재설계 + 런타임 슬롯 제어 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-29 | BuildingPlacementUI 씬 계층 재설계 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-121ea22f139df73f) |
| 2026-05-27 | 로비 CanvasGroup Rule 5 전환 실기 테스트 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-26 | 로비 배경 Safe Area 수정 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-25 | 공통 UI 규칙 수립 및 CanvasGroup Rule 5 전환 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-24 | 로그인 시스템 C# 구현 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-9e58370baf7e9556) |
| 2026-05-24 | UGS 401 Unauthorized 버그 수정 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-23 | AuthSystemRules.md 작성 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-19 | 인게임 설정 메뉴 + 게임 포기 기능 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-18 | 건물 스탯 전체 확정 + BuildingStatsConfig 완성 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-18 | ProductionPopup UI 레이아웃 재구성 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-18 | 2/3단계 건물 랠리 마커 미표시 버그 수정 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-18 | 건물 철거 시스템 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-b8d068c65503455b) |
| 2026-05-18 | OnEntityDied 이벤트 분리 리팩토링 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-18~19 | 비생산 건물 공용 액션 패널 UI 완료 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-17 | 건물 생성/파괴 시 유닛 이동 멈춤 수정 완료 — 경로 재계산 시 코루틴을 즉시 재시작하지 않고 _pendingPath 예약 방식으로 교체. 앞 타일이 막힌 경우에만 즉시 재시작. UnitView.cs 단독 수정. |
| 2026-05-17 | 자동 생산 Rule 20 슬롯0 확장 완료 — 슬롯0에서 수동 A 생산 중 A 자동등록 시 슬롯1에 중복 추가 없이 슬롯0을 자동으로 전환(CurrentIsAuto=true). 완료 후 자동 순환 자연 시작. GameSystemRules.md 규칙 20 문구 업데이트. |
| 2026-05-17~18 | 건물 업그레이드 시스템 완성 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-16 | 랠리포인트 깃발 팀별 표시 분리 완료 — 클라이언트 설정 시 호스트에도 깃발이 표시되던 버그 수정. RallyPointChangedEvent에 TeamId 추가, ProductionTicker에 로컬 팀 필터 추가. 싱글플레이 영향 없음. |
| 2026-05-16 | 유닛 생산 실패 피드백 시스템 완료 [상세 원문](History/ImplementationVerificationHistory.md#milestone-d98b855f18ec15ac) |
| 2026-05-16 | 건물 배치 패널 실패 피드백 + UI 개선 완료 — 골드 부족 시 건물 비용 텍스트 빨간색(OnResourceChanged 실시간 갱신) + 토스트 메시지 + 팝업 유지. 비용 텍스트 'G' 접미사 제거(숫자만 표시). ToastUI SetActive 버그 수정(ClearAll/FinishCurrent의 SetActive 제거 → blocksRaycasts+interactable로 대체). |
| 2026-05-15 | 랜덤 매칭 후 캐릭터 잘못 표시 버그 수정 [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-r2-management-workhistory) |
| 2026-05-15 | 혼잡도 기반 유닛 분산 시스템(v2) 완료 — 모든 유닛이 세로 줄지어 이동하는 현상 개선. 타일별 혼잡도 누적(CongestionMap) + 혼잡도 가중 A*(CongestionAwarePathfinder) 도입. CastleApproachManager(v1) 폐기 삭제. 설정값(DecayInterval/CongestionWeight)은 GameConfig에 통합. 사용자 테스트 PASS. |
| 2026-05-14 | 유닛 회전 시스템 전면 개편 완료 — 방향 계산 Atan2 통일 (FacingDirection.FromCoords 제거), A*/정렬/추격 모든 단계 RotateTowards 적용, _rotationSpeed 단일 Inspector 필드로 통일. MovementLogger.cs 삭제. |
| 2026-04-30 | 종족/팀 초상화 및 생산 연동 정비 — UI 스킨 로직 제거, 종족별 Unit/Building Entries 리스트 기반 동적 바인딩 및 프리팹 생성 일치화 완료. 인스펙터 구조 단순화. |
| 2026-04-29 | 유닛 메시 방향 보정 전면 통일 — 전 유닛(9종) Mesh Y=0, _meshYOffset 코드 제거, 이동 anim offset=0, DirectionAngles={60,120,180,240,300,0} (FlatTop 실제 월드 각도로 재계산) |
| 2026-04-19 | 유닛 생산 패널 전면 재작성 완료 — PendingQueue 단일 큐 구조(QueueSlot), 자동/수동 통합, CancelAutoTypeIfNeeded 헬퍼 추가. 싱글 실기 TC-001~018 전체 PASS |
| 2026-04-19 | 생산 슬롯 깜빡임 버그 수정 — 큐 비어있을 때 자동 등록 시 슬롯1→슬롯0 1프레임 이동 버그. ToggleAutoProduction에서 !CurrentProducing.HasValue이면 즉시 TryStartNext 호출로 수정 |
| 2026-04-18 | 타겟 고정(Target Lock) 데미지 불일치 버그 수정 — 멀티플레이에서 바라보는 타겟(B)이 아닌 가까운 유닛(C)에게 데미지가 적용되던 버그. NetworkCombatController.TickCombat() damageTargetId 지역 변수 분리로 수정. 멀티 실기 PASS |
| 2026-04-13 | Spirit Blue ManaRift 초상화 스프라이트 제작 완료 (초상화 세트 전 종목 완성) |
| 2026-04-13 | 유닛/건물 스탯 확정 적용 완료 (Spirit/Transcendence 6종 HP/ATK/생산시간/비용, Transcendence 건물 HP 종족별 분기) |
| 2026-04-13 | 피격 시 부유 HP 텍스트 완료 (FloatingHpText DOTween, 오브젝트 풀, 줌 스케일링, 멀티 클라이언트 표시) |
| 2026-04-13 | 부유 텍스트 팀별 색상 완료 (Blue=연두, Red=노랑, Inspector 조정 가능) |
| 2026-04-12 | 종족+팀별 건물/유닛 초상화 완료 (BuildingRacePortraitSet 6세트, Inspector 연결) |
| 2026-04-11 | UnitType 개편 + 근접 사거리 시스템 완료 (9종 독립 enum, FindPathToNeighbor, ClaimedTile non-walkable 예외) |
| 2026-04-11 | 근접 공격 거리 다듬기 완료 (MeleeContactDist=0.3f, BuildingDetectionRadius=0.2f, 타겟 타입별 분리) |
| 2026-04-11~12 | 원거리 유닛 공격 중 회전 추적 완료 (Transform 참조, RotateTowards 270°/s, 타겟 고착성, 멀티 실기 MULTI-001~007 PASS) |
| 2026-04-07 | 종족 인게임 적용 완료 (UnitFactory/BuildingFactory 종족별 6세트 분기, 에디터 자동 연결 스크립트) |
| 2026-04-06 | 로비 종족 선택 UI 완료 (RaceId enum 3종족, 캐러셀 방식, RenderTexture 캐릭터 미리보기, DOTween 전환) |
| 2026-04-06 | 종족명 자연→초월 변경 (Nature→Transcendence enum 전체 rename) |
| 2026-04-06 | Pistoleer Idle 애니메이션 버그 수정 (Pistoleer.controller Idle m_Speed 0→1) |
| 2026-04-06 | Android URP RenderTexture 잔상 + RenderPass 에러 수정 (RT antiAliasing 2→1, allowMSAA/allowHDR false) |
| 2026-04-04 | 전투 애니메이션 시스템 재정비 완료 (3-신호 RPC, 6가지 규칙, _combatAnimationSent 경쟁조건 수정) |
| 2026-04-04 | 자동생산 BUG-20 수정 (CompleteProduction IsCharged 리셋 누락) |
| 2026-03-27 | 이동 전 회전 선행 완료 (Rotate-then-Move, _isPreRotating 플래그) |
| 2026-03-27 | 공격 타이밍 정밀화 완료 (타격 프레임 데미지, 타겟 고정, 쿨다운 통일) |
| 2026-03-26 | 유닛 NGO NetworkObject 전환 완료 (NetworkTransform 위치 동기화, 클라이언트 예측 제거) |
| 2026-03-24 | Game UI Lifecycle Framework 완료 (IGameUI 인터페이스 + GameUIManager, 멀티플레이 클라이언트 팝업 버그 수정) |
| 2026-03-23 | 자동/수동 생산 하이브리드 시스템 완성 (전역 규칙 5가지, IsCharged 기반 골드 차감, BUG-01~13 수정) |
| 2026-03-20 | 코드 정리 완료 (TeamAssigner.cs 삭제, 주석 정리, IsNetworkMode() 헬퍼 추출) |
| 2026-03-20 | 싱글플레이 ViewConverter 초기화 버그 수정 (Reset() → LocalPlayerTeam 기반 Setup, ApplyConfig() 직후 호출) |
| 2026-03-19 | 카메라 줌 DOTween 보간 완료 (CameraController _targetZoom + DOTween.To Ease.OutCubic) |
| 2026-03-19 | UI DOTween 애니메이션 프레임워크 완료 (UIAnimator + AnimatedPanel, SlideFromTop/Bottom, blocksRaycasts 버그 수정) |
| 2026-03-18 | 랜덤매칭 재경기 지원 완료 (커스텀게임과 동일 흐름) |
| 2026-03-18 | 건물 인근 타일 이동/공격 불가 버그 수정 (HexPathfinder goal blocked 체크 제거, Epsilon=0.05f 추가) |
| 2026-03-17 | 전역 로딩 스크린 완료 (LoadingScreen.cs 싱글턴, Lobby 씬 UI, 씬 전환 자동 Hide) |
| 2026-03-17 | 멀티플레이 로비 복귀 버그 수정 (Inspector _lobbySceneName 값 오류 발견, 로컬 독립 처리로 설계 변경, 30초 자동 복귀 타이머) |
| 2026-03-17 | 커스텀게임 재경기 시스템 완료 (양측 동의 재경기, RematchRequestPopup 신규, 레이스 컨디션 처리) |
| 2026-03-16 | 랜덤 매칭 게임 씬 전환 버그 수정 (GetHashCode 크로스-프로세스 비결정성 → GetStableHash polynomial hash 교체) |
| 2026-03-15 | 로비 씬 분리 MVVM 완료 (Lobby/Game 씬 분리, UniRx 기반 MVVM, 탭 4개 + 전투 서브화면 5개, 씬 빌드 완료) |
| 2026-03-15 | 멀티플레이 게임 시작 버그 수정 (Host OnClientConnectedCallback 누락 → HandleClientConnected 추가) |
| 2026-03-14 | 팀별 초상화 동적 업데이트 완료 (ProductionPanelUI/BuildingPlacementUI — Show() 시 팀별 스프라이트 교체) |
| 2026-03-14 | 전투 범위 임계값 수정 (UnitCombatUseCase epsilon 제거 → 타일 중심 간 정확한 거리 기준) |
| 2026-03-14 | 팀별 프리팹 코드 연동 완료 (UnitFactory 팀+타입별, BuildingFactory 팀별 분기) |
| 2026-03-14 | Assault/Sniper 코드 연동 완료 (UnitType enum, UnitStats, UnitProductionStats, ProductionPanelUI 생산 버튼) |
| 2026-03-14 | 공격 애니메이션-타격 시각 동기화 완료 (AnimationEventRelay + Animation Event + scale punch) |
| 2026-03-14 | 유닛 스탯 재조정 (ATK: Pistoleer=6, Assault=1, Sniper=10 / cooldown=클립 길이 기준 DPS 산출) |
| 2026-03-14 | 유닛 메시 방향 보정 완료 (하위 Mesh Y=30°, Root Motion OFF, _meshYOffset=공격 전용) |
| 2026-03-14 | 유닛 회전 DOTween 보간 완료 (이동/공격 모두 DORotate + Ease.OutQuad, _rotationDuration SerializeField) |
| 2026-03-14 | 공격 후 Walk 복귀 버그 수정 (타겟 소멸 시 Play(StateWalk) 명시 호출, 멀티/싱글 공통) |
| 2026-03-13 | 팀별 피아식별 프리팹 에셋 완료 (Castle/Barracks/Pistoleer/Assault/Sniper Blue+Red) |
| 2026-03-13 | 반응형 팝업 UI 완료 (ProductionPopup/BuildingPopup 앵커 기반 배치) |
| 2026-03-07 | 공격 방향 Transform 기반 구현 완료 (UnitView._meshYOffset=30f, Atan2 기반 방향 계산) |
| 2026-03-07 | 유닛별 AttackCooldown 시스템 완료 (UnitData.AttackCooldown/AttackCooldownRemaining) |
| 2026-03-07 | 자동생산 멀티플레이 지원 완료 (ToggleAutoServerRpc + AutoProductionChangedClientRpc) |
| 2026-03-07 | Siege/AI 이동 서버 권위 동기화 완료 (BroadcastServerMove + BroadcastMoveClientRpc, 클라이언트 화면 불일치 수정) |
| 2026-03-02 | 전투 거리 정밀도 버그 수정 (IEntityPositionProvider) |
| 2026-03-02 | GameConfig 정리 (AnimationFps 제거, TileHeight 수정) |
| 2026-03-01 | 생산 큐 클라이언트 UI 즉시 갱신 수정 (OnProductionQueueChanged → SyncQueueStateClientRpc) |
| 2026-02-27~03-01 | 2D→3D 전환 완료 (XZ 좌표계, 55도 카메라, 3D 모델) |
| 2026-02 이전 | 싱글플레이 코어 루프 완성 (헥스, 전투, 건물, 생산, 승패) |
| 2026-02 | 멀티플레이 Phase 1~8 완성 |

## 상세 관측·인계 찾기

| 기록 | 범위 |
|---|---|
| 2026-10-11 wave·Mushroom/Bloom 관측/인계 | [기존 원문](History/ImplementationVerificationHistory.md#work-history-handoff). 전달·native·빌드 시도·시각/원인 OPEN을 각각 구분 |
| 2026-10-09 Assault clock-history 준비 | [당시 원문](History/ImplementationVerificationHistory.md#role-maintenance-20261016-core-work-assault-01). 자동 gate는 실제 경기·정밀 시각 수용과 별개 |

현재 작업 상태를 이곳에서 다시 판정하지 않으며, 같은 완료 인계를 다른 주요 문서에 복제하지 않는다.

<!-- 기존 문서 참조의 호환 앵커 -->
<a id="2026-10-09-assault-bounded-clock-history-readiness-추가-기록"></a>
<a id="2026-10-11-00_46-최종-근거-mainprogrammer-인계"></a>
<a id="2026-10-11-20_28-mushroombomberbloomfairy-최종-로그-근거"></a>
<a id="2026-10-11-21_50-wave-contact-표현-예외-격리--구현정적-인계"></a>
<a id="2026-10-11-2222-wave-native-pass와-빌드-시도--이전-대기-supersede"></a>
<a id="2026-10-11-23_16-wave-저장-경기--표현-clock-open"></a>
