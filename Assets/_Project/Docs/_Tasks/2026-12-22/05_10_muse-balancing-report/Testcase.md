# Muse 밸런싱 측정 보고서 (클로드 판정 대기)

지시문: `Assets/_Project/Docs/_Tasks/2026-12-21/13_50_muse-balancing-handoff/Instructions.md`
측정만 실행했고 밸런스 판정·수치 결정·코드 수정은 하지 않았다. 모든 판정 칸은 **클로드 판정 대기**.

## 실행 환경
- goro PC, Unity 6000.3.5f2 배치 모드, worktree `D:\Projects\Hexiege\Hexiege-bal-1221` (detached)
- HEAD 실행 전·후: `65bcd978053858110ee64f04be0a2431e38c101d` (claude/balancing-measurement)
- D 드라이브 여유 시작 시점 약 56GB
- 겹친 작업: 같은 PC에서 GUI Unity 에디터(MPPM 클론 포함)가 실행 중이었다. 유효 배속은 아래 RunTime 줄로 확인 가능
- Unity 원시 로그: `D:\Projects\Hexiege\bal-logs\*.log` (커밋하지 않음)
- worktree 생성 방식 참고: `git worktree add` 체크아웃이 디스크 구간에서 매우 느려, 기존 Hexiege-main 폴더를 복사한 뒤 main(7c48411b)과 65bcd978 diff 파일을 main 로컬 수정 파일은 HEAD 버전으로 복원하고 main untracked 파일은 제거해 65bcd978 상태로 맞췄다. HEAD의 핵심 파일(BalancingHarnessStats.cs 존재, Instructions.md 부재)을 검증했다
- 첫 실행 시도(14:20Z)는 Unity 런처 스텁 종료 후 자식 프로세스가 세션 종료와 함께 죽어 로그 없이 중단됐고, SSH 세션과 분리하는 방식으로 재실행했다(14:32Z 시작). 측정 결과에는 영향 없음

## 실행 목록 (runs.txt 원문은 같은 폴더 runs.txt)
- m1-mirror12-x8a: mirror perCombo4 seed1000 sideGap30,60,120 watchdog43200 timeScale8, 14:32:12Z~15:25:05Z, wallSec=3173 (첫 임포트 포함), Matches completed 12/12, RunTime realSecTotal=682.883 effectiveScale=7.998, FrameStats avgDeltaTimeMean=0.0140
- m1-mirror12-x8b: 동일, 15:25:05Z~15:38:30Z, wallSec=805, 12/12, realSecTotal=671.734 effectiveScale=7.957, avgDeltaTimeMean=0.0144
- m1-mirror12-x1: timeScale1, 15:38:30Z~17:04:12Z, wallSec=5142, 12/12, realSecTotal=5098.055 effectiveScale=1, avgDeltaTimeMean=0.0016
- cmp-m1-x8a-x8b: Compare A=x8a B=x8b sideGap30,60,120, wallSec=123
- cmp-m1-x8a-x1: Compare A=x8a B=x1 sideGap30,60,120, wallSec=33
- m2-mirror36-s1000-sample10: mirror perCombo12 seed1000 timeScale8 sampleSec10 sideGap10..120, wallSec=2214, 36/36, realSecTotal=2179.435 effectiveScale=8.001
- m2-mirror36-s5000-sample10: seed5000, wallSec=2700, 36/36, realSecTotal=2664.386 effectiveScale=8.001
- m3-cross96-s2000: cross perCombo2 seed2000 timeScale8, wallSec=5558, 96/96, realSecTotal=5516.536 effectiveScale=8

체크포인트(20경기 단위 누적): M1 완료 36경기, M2-a 완료 72경기, M2-b 완료 108경기, M3 완료 204경기. 전 구간 실패·Timeout·Error 0건(summary excludedTimeout/Error=0).

## M1 비교 (원문: cmp-*.txt, 각 실행 summary)
### cmp-m1-x8a-x8b (8배속 vs 8배속)
- A(x8a) SideWinRate mirror Red wins=9/12 rate=0.7500 ci95 0.4677~0.9111 / B(x8b) Red wins=6/12 rate=0.5000 ci95 0.2538~0.7462
- DurationDist all: A lt300=6 r300_420=1 r420_540=1 r540_600=0 ge600=4 / B lt300=6 r300_420=1 r420_540=0 r540_600=0 ge600=5
- DurationQuantiles p50: A 334.796 / B 320.102
- EndReasonShare: A CastleDestroyed 8/12, ForcedTiles 4/12 / B CastleDestroyed 7/12, ForcedTiles 5/12
- SideGap meanRedMinusBlue t30/60/120: A 3.25/2.75/1.417 / B 0.917/1.667/-0.75
- Agreement matched=12 sameWinner=5 rate=0.4167 ci95 0.1933~0.6805 sameEndReason=11 absDurationDiffP50=8.393 P90=68.541
- 판정: 클로드 판정 대기

### cmp-m1-x8a-x1 (8배속 vs 1배속)
- A(x8a) Red wins=9/12 rate=0.7500 / B(x1) Red wins=4/12 rate=0.3333 ci95 0.1381~0.6094
- DurationDist all: A lt300=6 r300_420=1 r420_540=1 r540_600=0 ge600=4 / B lt300=6 r300_420=1 r420_540=0 r540_600=2 ge600=3
- DurationQuantiles p50: A 334.796 / B 325.16
- EndReasonShare: A CastleDestroyed 8/12, ForcedTiles 4/12 / B CastleDestroyed 9/12, ForcedTiles 3/12
- SideGap meanRedMinusBlue t30/60/120: A 3.25/2.75/1.417 / B 1.167/1.167/-1.5
- Agreement matched=12 sameWinner=3 rate=0.2500 ci95 0.0889~0.5323 sameEndReason=11 absDurationDiffP50=10.994 P90=70.942
- 관찰: 길이 분포·종료 사유 구성은 두 비교 모두 비슷하게 보이나 승자 일치율은 낮다. 판정은 클로드 판정 대기

## M2 SideGap 원문 (summary 파일 참조)
- m2 s1000: SideWinRate mirror Red wins=19/36 rate=0.5278. SideGap meanRedMinusBlue t10=0.722(redAhead13 blue0 ties23), t20=1.167(21/0/15), t30=1.722, t40=1.944, t50=1.778, t60=1.611, t70=2.25, t80=2.25, t90=2.083, t100=1.639, t110=0.917, t120=1.306
- m2 s5000: Red wins=20/36 rate=0.5556. t10=0.778(14/0/22), t20=1.056(19/0/17), t30=1.361, t40=1.333, t50=0.833, t60=1.667, t70=2.639, t80=2.194, t90=2.111, t100=3.194, t110=3.778, t120=4.139
- 관찰: 두 시드 모두 t10부터 redAhead가 있고 blueAhead=0이며 평균 격차가 양수다. 판정: 클로드 판정 대기

## M3 (m3-cross96-s2000-summary.txt)
- RaceWinRate Human wins=25/64 rate=0.3906 ci95 0.2806~0.5131, Spirit 25/64 0.3906, Transcendence 46/64 0.7188 ci95 0.5987~0.8141
- SideWinRate all Red wins=49/96 rate=0.5104, Blue 47/96
- DurationDist all lt300=31 r300_420=18 r420_540=9 r540_600=3 ge600=35; DurationTarget 420_540 count=9/96 ratio=0.0938
- EndReasonShare CastleDestroyed 72/96 ratio=0.7500, ForcedTiles 24/96 ratio=0.2500
- ConceptWinRate: Human-MassRush 3/16, Human-RangedFire 4/16, Human-SiegeTech 9/16, Human-TowerEconomy 9/16, Spirit-ElementalRush 6/16, Spirit-TowerElite 10/16, Spirit-AreaAttrition 2/16, Spirit-Expansion 7/16, Trans-MobilityAssassin 14/16, Trans-RegenHold 11/16, Trans-RangedHarass 11/16, Trans-ForestExpansion 10/16
- 판정: 클로드 판정 대기

## 첨부 파일
같은 폴더에 각 실행의 -summary.txt/.csv/.json/.jsonl, cmp-*-compare.txt, runs.txt를 넣었다. Unity 원시 로그는 goro `D:\Projects\Hexiege\bal-logs\`에 남겼다.

## Unity가 바꾼 파일
측정 worktree(Hexiege-bal-1221) 안에만 Library/Logs 등이 생성됐다. main worktree의 기존 로컬 수정은 건드리지 않았다. 핵심 문서(PROJECT_STATUS/ROADMAP/StatsReference)는 갱신하지 않았다.

## 인코딩 수정 기록 (2026-12-22)
- 최초 커밋(265ea89a)의 이 파일은 한글 일부가 `?`로 깨져 있었다. 같은 폴더의 summary/csv/json/jsonl/compare/runs 파일은 깨짐이 없어 그대로 두고, 이 파일만 UTF-8로 복원했다. 수치는 원문 그대로 유지했다.
