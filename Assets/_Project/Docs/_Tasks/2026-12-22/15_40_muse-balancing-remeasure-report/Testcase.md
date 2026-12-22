# 뮤즈 밸런싱 재측정 보고 — Red 편향 수정 후

판정: 클로드 판정 대기 (뮤즈는 측정·보고만, 판정·코드 수정 없음)

## 실행 환경
- goro PC, Unity 6000.3.5f2 배치 모드, worktree D:\Projects\Hexiege\Hexiege-bal-1221 (지시문 1-2 방법 ①, 기존 폴더를 기준 커밋으로 맞춤)
- 기준 커밋 0014085f64e23edefa5f75ef80bd2cc33efc20a5, 실행 전후 HEAD 동일 확인, BuildingPlacementUseCase.cs에 if (!neighbor.AcceptsCapture) continue; 존재 확인
- D 드라이브 여유 시작 시점 약 26.7GB, SpaceJunkCleaner GUI 에디터와 겹침
- Unity 원시 로그: D:\Projects\Hexiege\bal-logs\ (커밋 안 함)
- 인코딩 확인: UTF-8 저장 후 Get-Content -Encoding UTF8 첫 줄 한글 확인, 물음표 깨짐 패턴 검색 결과는 보고서 아래 기록

## 실행 목록
```
[rf-mirror36-s1000-sample10] start 2026-12-22T03:20:27.9381650Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-balancingOut rf-mirror36-s1000-sample10 -balancingPreset mirror -balancingPerCombo 12 -balancingSeedBase 1000 -balancingTimeScale 8 -balancingSampleSec 10 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120 -balancingWatchdogSec 43200
[rf-mirror36-s1000-sample10] end 2026-12-22T04:08:32.5748980Z rc=0 wallSec=2885
[rf-mirror36-s5000-sample10] start 2026-12-22T04:08:32.6212945Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-balancingOut rf-mirror36-s5000-sample10 -balancingPreset mirror -balancingPerCombo 12 -balancingSeedBase 5000 -balancingTimeScale 8 -balancingSampleSec 10 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120 -balancingWatchdogSec 43200
[rf-mirror36-s5000-sample10] end 2026-12-22T04:56:05.3755340Z rc=0 wallSec=2853
[cmp-m2-rf-s1000] start 2026-12-22T04:56:05.3780839Z method=Hexiege.Tests.BalancingHarnessCompare.Run args=-balancingCompareA D:\Projects\Hexiege\Hexiege-bal-1221\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m2-mirror36-s1000-sample10.jsonl -balancingCompareB rf-mirror36-s1000-sample10 -balancingOut cmp-m2-rf-s1000 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120
[cmp-m2-rf-s1000] end 2026-12-22T04:59:13.0422499Z rc=0 wallSec=188
[cmp-m2-rf-s5000] start 2026-12-22T04:59:13.0436073Z method=Hexiege.Tests.BalancingHarnessCompare.Run args=-balancingCompareA D:\Projects\Hexiege\Hexiege-bal-1221\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m2-mirror36-s5000-sample10.jsonl -balancingCompareB rf-mirror36-s5000-sample10 -balancingOut cmp-m2-rf-s5000 -balancingSideGapTimes 10,20,30,40,50,60,70,80,90,100,110,120
[cmp-m2-rf-s5000] end 2026-12-22T05:00:21.7017738Z rc=0 wallSec=69
[rf-cross96-s2000] start 2026-12-22T05:00:21.7029697Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-balancingOut rf-cross96-s2000 -balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200
[rf-cross96-s2000] end 2026-12-22T06:35:53.8905705Z rc=0 wallSec=5732
[cmp-m3-rf-cross] start 2026-12-22T06:35:53.9521124Z method=Hexiege.Tests.BalancingHarnessCompare.Run args=-balancingCompareA D:\Projects\Hexiege\Hexiege-bal-1221\Assets\_Project\Docs\_Tasks\2026-12-22\05_10_muse-balancing-report\m3-cross96-s2000.jsonl -balancingCompareB rf-cross96-s2000 -balancingOut cmp-m3-rf-cross
[cmp-m3-rf-cross] end 2026-12-22T06:39:02.0565264Z rc=0 wallSec=188
ALL DONE rc=0
```

## R1 원문 — rf-mirror36-s1000-sample10-summary.txt
```
Matches completed 36/36
Settings sampleSec=10 sideGapTimes=10,20,30,40,50,60,70,80,90,100,110,120 reversalTSec=180 reversalTiles=5 reversalCastlePct=25 durationBins=300,420,540,600 targetRange=420_540
SideWinRate scope=mirror side=Blue wins=16 games=29 rate=0.5517 ci95Low=0.3755 ci95High=0.7159 normalHalfWidth=0.1810 excludedDraw=7 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=mirror side=Red wins=13 games=29 rate=0.4483 ci95Low=0.2841 ci95High=0.6245 normalHalfWidth=0.1810 excludedDraw=7 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=36 lt300=13 r300_420=2 r420_540=3 r540_600=1 ge600=17
EndReasonShare reason=CastleDestroyed count=22 n=36 ratio=0.6111
EndReasonShare reason=Draw count=7 n=36 ratio=0.1944
EndReasonShare reason=ForcedTiles count=7 n=36 ratio=0.1944
SideGap t=10 n=36 meanRedMinusBlue=0 sd=0 ci95MeanLow=0 ci95MeanHigh=0 redAhead=0 blueAhead=0 ties=36 notReached=0 redAheadShareExclTies=NA redAheadShareCi95Low=NA redAheadShareCi95High=NA
SideGap t=20 n=36 meanRedMinusBlue=0 sd=0 ci95MeanLow=0 ci95MeanHigh=0 redAhead=0 blueAhead=0 ties=36 notReached=0 redAheadShareExclTies=NA redAheadShareCi95Low=NA redAheadShareCi95High=NA
SideGap t=30 n=36 meanRedMinusBlue=0.194 sd=2.638 ci95MeanLow=-0.667 ci95MeanHigh=1.056 redAhead=3 blueAhead=2 ties=31 notReached=0 redAheadShareExclTies=0.6000 redAheadShareCi95Low=0.2307 redAheadShareCi95High=0.8824
SideGap t=40 n=36 meanRedMinusBlue=0.306 sd=2.352 ci95MeanLow=-0.463 ci95MeanHigh=1.074 redAhead=3 blueAhead=2 ties=31 notReached=0 redAheadShareExclTies=0.6000 redAheadShareCi95Low=0.2307 redAheadShareCi95High=0.8824
SideGap t=50 n=36 meanRedMinusBlue=0.917 sd=4.455 ci95MeanLow=-0.539 ci95MeanHigh=2.372 redAhead=5 blueAhead=2 ties=29 notReached=0 redAheadShareExclTies=0.7143 redAheadShareCi95Low=0.3589 redAheadShareCi95High=0.9178
SideGap t=60 n=36 meanRedMinusBlue=0.806 sd=4.768 ci95MeanLow=-0.752 ci95MeanHigh=2.363 redAhead=7 blueAhead=4 ties=25 notReached=0 redAheadShareExclTies=0.6364 redAheadShareCi95Low=0.3538 redAheadShareCi95High=0.8483
SideGap t=70 n=36 meanRedMinusBlue=0.694 sd=4.996 ci95MeanLow=-0.938 ci95MeanHigh=2.327 redAhead=8 blueAhead=4 ties=24 notReached=0 redAheadShareExclTies=0.6667 redAheadShareCi95Low=0.3906 redAheadShareCi95High=0.8619
SideGap t=80 n=36 meanRedMinusBlue=1.194 sd=4.768 ci95MeanLow=-0.363 ci95MeanHigh=2.752 redAhead=8 blueAhead=4 ties=24 notReached=0 redAheadShareExclTies=0.6667 redAheadShareCi95Low=0.3906 redAheadShareCi95High=0.8619
SideGap t=90 n=36 meanRedMinusBlue=1.556 sd=4.754 ci95MeanLow=0.003 ci95MeanHigh=3.108 redAhead=9 blueAhead=5 ties=22 notReached=0 redAheadShareExclTies=0.6429 redAheadShareCi95Low=0.3876 redAheadShareCi95High=0.8366
SideGap t=100 n=36 meanRedMinusBlue=0.944 sd=5.687 ci95MeanLow=-0.913 ci95MeanHigh=2.802 redAhead=8 blueAhead=6 ties=22 notReached=0 redAheadShareExclTies=0.5714 redAheadShareCi95Low=0.3259 redAheadShareCi95High=0.7862
SideGap t=110 n=36 meanRedMinusBlue=0.389 sd=8.153 ci95MeanLow=-2.274 ci95MeanHigh=3.052 redAhead=8 blueAhead=9 ties=19 notReached=0 redAheadShareExclTies=0.4706 redAheadShareCi95Low=0.2616 redAheadShareCi95High=0.6904
SideGap t=120 n=36 meanRedMinusBlue=0.472 sd=8.048 ci95MeanLow=-2.157 ci95MeanHigh=3.101 redAhead=8 blueAhead=9 ties=19 notReached=0 redAheadShareExclTies=0.4706 redAheadShareCi95Low=0.2616 redAheadShareCi95High=0.6904
RunTime realSecTotal=2347.554 matches=36 sumMatchRealSec=2264.754 avgRealSecPerMatch=62.91 sumGameSec=17905.619 effectiveScale=7.906 overheadSec=82.8 estRealHoursPer100Matches=1.811
```

## R1 원문 — rf-mirror36-s5000-sample10-summary.txt
```
Matches completed 36/36
Settings sampleSec=10 sideGapTimes=10,20,30,40,50,60,70,80,90,100,110,120 reversalTSec=180 reversalTiles=5 reversalCastlePct=25 durationBins=300,420,540,600 targetRange=420_540
SideWinRate scope=mirror side=Blue wins=12 games=24 rate=0.5000 ci95Low=0.3143 ci95High=0.6857 normalHalfWidth=0.2000 excludedDraw=12 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=mirror side=Red wins=12 games=24 rate=0.5000 ci95Low=0.3143 ci95High=0.6857 normalHalfWidth=0.2000 excludedDraw=12 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=36 lt300=5 r300_420=5 r420_540=5 r540_600=1 ge600=20
EndReasonShare reason=CastleDestroyed count=17 n=36 ratio=0.4722
EndReasonShare reason=Draw count=12 n=36 ratio=0.3333
EndReasonShare reason=ForcedTiles count=7 n=36 ratio=0.1944
SideGap t=10 n=36 meanRedMinusBlue=0 sd=0 ci95MeanLow=0 ci95MeanHigh=0 redAhead=0 blueAhead=0 ties=36 notReached=0 redAheadShareExclTies=NA redAheadShareCi95Low=NA redAheadShareCi95High=NA
SideGap t=20 n=36 meanRedMinusBlue=0 sd=0 ci95MeanLow=0 ci95MeanHigh=0 redAhead=0 blueAhead=0 ties=36 notReached=0 redAheadShareExclTies=NA redAheadShareCi95Low=NA redAheadShareCi95High=NA
SideGap t=30 n=36 meanRedMinusBlue=-0.056 sd=0.232 ci95MeanLow=-0.131 ci95MeanHigh=0.02 redAhead=0 blueAhead=2 ties=34 notReached=0 redAheadShareExclTies=0.0000 redAheadShareCi95Low=0.0000 redAheadShareCi95High=0.6576
SideGap t=40 n=36 meanRedMinusBlue=-0.306 sd=2.04 ci95MeanLow=-0.972 ci95MeanHigh=0.361 redAhead=1 blueAhead=2 ties=33 notReached=0 redAheadShareExclTies=0.3333 redAheadShareCi95Low=0.0615 redAheadShareCi95High=0.7923
SideGap t=50 n=36 meanRedMinusBlue=-0.917 sd=3.909 ci95MeanLow=-2.194 ci95MeanHigh=0.36 redAhead=1 blueAhead=3 ties=32 notReached=0 redAheadShareExclTies=0.2500 redAheadShareCi95Low=0.0456 redAheadShareCi95High=0.6994
SideGap t=60 n=36 meanRedMinusBlue=-0.722 sd=2.711 ci95MeanLow=-1.608 ci95MeanHigh=0.163 redAhead=0 blueAhead=4 ties=32 notReached=0 redAheadShareExclTies=0.0000 redAheadShareCi95Low=0.0000 redAheadShareCi95High=0.4899
SideGap t=70 n=36 meanRedMinusBlue=-0.889 sd=3.998 ci95MeanLow=-2.195 ci95MeanHigh=0.417 redAhead=1 blueAhead=3 ties=32 notReached=0 redAheadShareExclTies=0.2500 redAheadShareCi95Low=0.0456 redAheadShareCi95High=0.6994
SideGap t=80 n=36 meanRedMinusBlue=0.028 sd=4.018 ci95MeanLow=-1.285 ci95MeanHigh=1.34 redAhead=2 blueAhead=3 ties=31 notReached=0 redAheadShareExclTies=0.4000 redAheadShareCi95Low=0.1176 redAheadShareCi95High=0.7693
SideGap t=90 n=36 meanRedMinusBlue=0.306 sd=2.671 ci95MeanLow=-0.567 ci95MeanHigh=1.178 redAhead=3 blueAhead=2 ties=31 notReached=0 redAheadShareExclTies=0.6000 redAheadShareCi95Low=0.2307 redAheadShareCi95High=0.8824
SideGap t=100 n=36 meanRedMinusBlue=0.472 sd=4.346 ci95MeanLow=-0.947 ci95MeanHigh=1.892 redAhead=3 blueAhead=2 ties=31 notReached=0 redAheadShareExclTies=0.6000 redAheadShareCi95Low=0.2307 redAheadShareCi95High=0.8824
SideGap t=110 n=36 meanRedMinusBlue=0.556 sd=5.135 ci95MeanLow=-1.122 ci95MeanHigh=2.233 redAhead=3 blueAhead=3 ties=30 notReached=0 redAheadShareExclTies=0.5000 redAheadShareCi95Low=0.1876 redAheadShareCi95High=0.8124
SideGap t=120 n=36 meanRedMinusBlue=0.806 sd=5.323 ci95MeanLow=-0.933 ci95MeanHigh=2.544 redAhead=4 blueAhead=3 ties=29 notReached=0 redAheadShareExclTies=0.5714 redAheadShareCi95Low=0.2505 redAheadShareCi95High=0.8418
RunTime realSecTotal=2607.099 matches=36 sumMatchRealSec=2537.271 avgRealSecPerMatch=70.48 sumGameSec=20231.167 effectiveScale=7.974 overheadSec=69.828 estRealHoursPer100Matches=2.012
```

## 비교 Agreement 원문
```
cmp-m2-rf-s1000-compare.txt
Agreement matched=36 onlyInA=0 onlyInB=0 sameWinner=14 sameWinnerRate=0.3889 ci95Low=0.2478 ci95High=0.5514 sameEndReason=26 absDurationDiffP50=9.24 absDurationDiffP90=146.763
cmp-m2-rf-s5000-compare.txt
Agreement matched=36 onlyInA=0 onlyInB=0 sameWinner=11 sameWinnerRate=0.3056 ci95Low=0.1800 ci95High=0.4686 sameEndReason=20 absDurationDiffP50=0.486 absDurationDiffP90=190.769
cmp-m3-rf-cross-compare.txt
Agreement matched=96 onlyInA=0 onlyInB=0 sameWinner=72 sameWinnerRate=0.7500 ci95Low=0.6549 ci95High=0.8259 sameEndReason=81 absDurationDiffP50=18.432 absDurationDiffP90=252.297
```

## R2 교차 96 원문 — rf-cross96-s2000-summary.txt
```
Matches completed 96/96
# Win rates (RaceWinRate/PairWinRate/ConceptWinRate use non-mirror matches only)
RaceWinRate race=Human wins=28 games=64 rate=0.4375 ci95Low=0.3229 ci95High=0.5591 normalHalfWidth=0.1215 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Spirit wins=23 games=64 rate=0.3594 ci95Low=0.2529 ci95High=0.4818 normalHalfWidth=0.1176 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Transcendence wins=45 games=64 rate=0.7031 ci95Low=0.5823 ci95High=0.8010 normalHalfWidth=0.1119 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Blue wins=51 games=96 rate=0.5313 ci95Low=0.4322 ci95High=0.6279 normalHalfWidth=0.0998 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Red wins=45 games=96 rate=0.4688 ci95Low=0.3721 ci95High=0.5678 normalHalfWidth=0.0998 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=0 concept=Human-MassRush wins=5 games=16 rate=0.3125 ci95Low=0.1416 ci95High=0.5560 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=1 concept=Human-RangedFire wins=2 games=16 rate=0.1250 ci95Low=0.0350 ci95High=0.3602 normalHalfWidth=0.1621 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=2 concept=Human-SiegeTech wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=3 concept=Human-TowerEconomy wins=10 games=16 rate=0.6250 ci95Low=0.3864 ci95High=0.8152 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=0 concept=Spirit-ElementalRush wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=1 concept=Spirit-TowerElite wins=8 games=16 rate=0.5000 ci95Low=0.2800 ci95High=0.7200 normalHalfWidth=0.2450 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=2 concept=Spirit-AreaAttrition wins=4 games=16 rate=0.2500 ci95Low=0.1018 ci95High=0.4950 normalHalfWidth=0.2122 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=3 concept=Spirit-Expansion wins=5 games=16 rate=0.3125 ci95Low=0.1416 ci95High=0.5560 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=0 concept=Trans-MobilityAssassin wins=15 games=16 rate=0.9375 ci95Low=0.7167 ci95High=0.9889 normalHalfWidth=0.1186 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=1 concept=Trans-RegenHold wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=2 concept=Trans-RangedHarass wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=3 concept=Trans-ForestExpansion wins=8 games=16 rate=0.5000 ci95Low=0.2800 ci95High=0.7200 normalHalfWidth=0.2450 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=96 lt300=29 r300_420=19 r420_540=3 r540_600=7 ge600=38
EndReasonShare reason=CastleDestroyed count=74 n=96 ratio=0.7708
EndReasonShare reason=ForcedCastleHp count=2 n=96 ratio=0.0208
EndReasonShare reason=ForcedTiles count=20 n=96 ratio=0.2083
RunTime realSecTotal=5680.743 matches=96 sumMatchRealSec=5612.997 avgRealSecPerMatch=58.469 sumGameSec=44838.413 effectiveScale=7.988 overheadSec=67.747 estRealHoursPer100Matches=1.644
```

## 관찰 (판정 아님)
- 관찰: R1 두 시드 모두 SideGap t=10, t=20에서 meanRedMinusBlue=0, redAhead=0, blueAhead=0, ties=36 (각 summary SideGap 줄). 수정 전 t=10 redAhead 13/14, blueAhead 0이었다 (지시문 7절).
- 관찰: R1 무승부 excludedDraw s1000=7, s5000=12 (수정 전 0). EndReasonShare Draw 동일 수치.
- 판정 칸: 전부 클로드 판정 대기.

## 실패·이상
- 없음. 전 실행 rc=0, Matches N/N, Timeout/Error 0, effectiveScale 7.906~7.988.
- 첫 실행 시도는 SSH 세션 종료로 Unity가 죽어 WMI 분리 실행으로 재시작함 (측정 인자 동일).
