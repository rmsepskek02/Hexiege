# 뮤즈 측정 보고 — 밸런싱 r10 (토끼 공격력 70 → 60)

판정: 클로드 판정 대기 (측정과 보고만 했고, 판정·수치 수정은 하지 않았습니다)

## 실행 환경
- goro PC, Unity 6000.3.5f2 배치 모드, SSH 무화면, WMI 분리 실행 (SSH 세션과 분리)
- worktree: D:\Projects\Hexiege\Hexiege-bal-1221
- 시작 시점 D 드라이브 여유: 97.56GB (runs.txt 첫 줄)
- 겹친 작업: Hexiege-main GUI 에디터가 측정 내내 떠 있었습니다 (전투 동기화 두 대 테스트는 아니었습니다). 조정 전 실행 effectiveScale=7.136으로 지난번보다 낮았습니다 (관찰).
- Unity 원시 로그 위치: D:\Projects\Hexiege\bal-logs\r10\*.log (보고 폴더에는 넣지 않음)
- 보고서 UTF-8 확인: 아래 검증 결과를 이 문서 끝에 기록합니다.

## 커밋·값 확인
| 실행 | HEAD (전·후 동일) | 토끼 공격력 (전·후) |
|---|---|---|
| r10pre-cross96-s6000 | 19e2e4a8fa1f82530e7881bbdc1b7d13d269205f | 70 |
| r10post-cross96-s2000 | bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 | 60 |
| r10post-cross96-s6000 | bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 | 60 |
| cmp-r10-s2000 / cmp-r10-s6000 | bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 | 60 |

두 커밋 차이 (문서 제외 diff --stat 원문):
```
 Assets/_Project/Resources/Config/UnitStatsConfig.asset | 2 +-
 1 file changed, 1 insertion(+), 1 deletion(-)
```
차이 내용: unitType 25 (토끼) attackPower 70 → 60 한 줄.

조정 후 첫 실행 임포트 확인 (r10post-cross96-s2000.log):
```
Start importing Assets/_Project/Resources/Config/UnitStatsConfig.asset using Guid(802548ed3a8262149b5e3252a6916407) (NativeFormatImporter) -> (artifact id: '8099e994c39e00ca3746325464756d47') in 0.0883667 seconds
```
- 임포트 줄: 로그 388행, 첫 [Balancing] 줄: 458행. 임포트가 경기 시작보다 앞입니다.

## 실행 목록 (runs.txt 원문)
```
2026-12-22T18:32:39+09:00 r10 sequence start freeDiskGB=97.56 HEAD=f23f17086643e27759876c55ec4b1099279a2926 rabbit=70
2026-12-22T18:32:39+09:00 checkout start target=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f HEAD=f23f17086643e27759876c55ec4b1099279a2926 rabbit=70
2026-12-22T18:32:41+09:00 checkout end target=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f rc=0 HEAD=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f rabbit=70
[r10pre-cross96-s6000] before HEAD=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f rabbitAttack=70 freeDiskGB=97.56
[r10pre-cross96-s6000] start 2026-12-22T09:32:41Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-batchmode -nographics -projectPath D:\Projects\Hexiege\Hexiege-bal-1221 -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut r10pre-cross96-s6000 -balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 6000 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile D:\Projects\Hexiege\bal-logs\r10\r10pre-cross96-s6000.log
[r10pre-cross96-s6000] end 2026-12-22T11:37:22Z rc=0 wallSec=7481
[r10pre-cross96-s6000] after HEAD=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f rabbitAttack=70 importLine=0
2026-12-22T20:37:40+09:00 r10pre-cross96-s6000 summary 96/96 confirmed
2026-12-22T20:37:40+09:00 checkout start target=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 HEAD=19e2e4a8fa1f82530e7881bbdc1b7d13d269205f rabbit=70
2026-12-22T20:37:50+09:00 checkout end target=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rc=0 HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbit=60
[r10post-cross96-s2000] before HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 freeDiskGB=93.53
[r10post-cross96-s2000] start 2026-12-22T11:37:50Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-batchmode -nographics -projectPath D:\Projects\Hexiege\Hexiege-bal-1221 -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut r10post-cross96-s2000 -balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 2000 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile D:\Projects\Hexiege\bal-logs\r10\r10post-cross96-s2000.log
2026-12-22T20:41:51+09:00 IMPORT-OK r10post-cross96-s2000 importLine=1 lineNumber=388 balancingLine=458 text=Start importing Assets/_Project/Resources/Config/UnitStatsConfig.asset using Guid(802548ed3a8262149b5e3252a6916407) (NativeFormatImporter) -> (artifact id: '8099e994c39e00ca3746325464756d47') in 0.0883667 seconds
[r10post-cross96-s2000] end 2026-12-22T13:15:24Z rc=0 wallSec=5853
[r10post-cross96-s2000] after HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 importLine=1
2026-12-22T22:15:32+09:00 r10post-cross96-s2000 summary 96/96 confirmed
[r10post-cross96-s6000] before HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 freeDiskGB=92.25
[r10post-cross96-s6000] start 2026-12-22T13:15:32Z method=Hexiege.Tests.BalancingHarnessEntry.Run args=-batchmode -nographics -projectPath D:\Projects\Hexiege\Hexiege-bal-1221 -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut r10post-cross96-s6000 -balancingPreset cross -balancingPerCombo 2 -balancingSeedBase 6000 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile D:\Projects\Hexiege\bal-logs\r10\r10post-cross96-s6000.log
[r10post-cross96-s6000] end 2026-12-22T15:07:36Z rc=0 wallSec=6724
[r10post-cross96-s6000] after HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 importLine=0
2026-12-23T00:07:53+09:00 r10post-cross96-s6000 summary 96/96 confirmed
[cmp-r10-s2000] before HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 freeDiskGB=91.21
[cmp-r10-s2000] start 2026-12-22T15:07:53Z method=Hexiege.Tests.BalancingHarnessCompare.Run args=-batchmode -nographics -projectPath D:\Projects\Hexiege\Hexiege-bal-1221 -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA D:\Projects\Hexiege\Hexiege-bal-1221\Assets\_Project\Docs\_Tasks\2026-12-22\15_40_muse-balancing-remeasure-report\rf-cross96-s2000.jsonl -balancingCompareB r10post-cross96-s2000 -balancingOut cmp-r10-s2000 -logFile D:\Projects\Hexiege\bal-logs\r10\cmp-r10-s2000.log
[cmp-r10-s2000] end 2026-12-22T15:11:53Z rc=0 wallSec=240
[cmp-r10-s2000] after HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 importLine=0
[cmp-r10-s6000] before HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 freeDiskGB=91.01
[cmp-r10-s6000] start 2026-12-22T15:11:53Z method=Hexiege.Tests.BalancingHarnessCompare.Run args=-batchmode -nographics -projectPath D:\Projects\Hexiege\Hexiege-bal-1221 -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessCompare.Run -balancingCompareA r10pre-cross96-s6000 -balancingCompareB r10post-cross96-s6000 -balancingOut cmp-r10-s6000 -logFile D:\Projects\Hexiege\bal-logs\r10\cmp-r10-s6000.log
[cmp-r10-s6000] end 2026-12-22T15:12:53Z rc=0 wallSec=60
[cmp-r10-s6000] after HEAD=bf4f21179e8758c3c9b5d25b9179a22fb3f6e757 rabbitAttack=60 importLine=0
2026-12-23T00:12:55+09:00 r10 sequence ALL DONE
```

## r10pre-cross96-s6000 summary 원문 줄
```
Matches completed 96/96
RaceWinRate race=Human wins=39 games=63 rate=0.6190 ci95Low=0.4956 ci95High=0.7288 normalHalfWidth=0.1199 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
RaceWinRate race=Spirit wins=29 games=64 rate=0.4531 ci95Low=0.3373 ci95High=0.5743 normalHalfWidth=0.1220 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Transcendence wins=27 games=63 rate=0.4286 ci95Low=0.3140 ci95High=0.5514 normalHalfWidth=0.1222 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
SideWinRate scope=all side=Blue wins=49 games=95 rate=0.5158 ci95Low=0.4167 ci95High=0.6137 normalHalfWidth=0.1005 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
SideWinRate scope=all side=Red wins=46 games=95 rate=0.4842 ci95Low=0.3863 ci95High=0.5833 normalHalfWidth=0.1005 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
PairWinRate pair=Human-Spirit firstRace=Human wins=20 games=32 rate=0.6250 ci95Low=0.4525 ci95High=0.7707 normalHalfWidth=0.1677 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Human-Transcendence firstRace=Human wins=19 games=31 rate=0.6129 ci95Low=0.4382 ci95High=0.7627 normalHalfWidth=0.1715 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
PairWinRate pair=Spirit-Transcendence firstRace=Spirit wins=17 games=32 rate=0.5313 ci95Low=0.3645 ci95High=0.6913 normalHalfWidth=0.1729 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=0 concept=Human-MassRush wins=11 games=15 rate=0.7333 ci95Low=0.4805 ci95High=0.8910 normalHalfWidth=0.2238 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=1 concept=Human-RangedFire wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=2 concept=Human-SiegeTech wins=13 games=16 rate=0.8125 ci95Low=0.5699 ci95High=0.9341 normalHalfWidth=0.1913 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=3 concept=Human-TowerEconomy wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=0 concept=Spirit-ElementalRush wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=1 concept=Spirit-TowerElite wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=2 concept=Spirit-AreaAttrition wins=7 games=16 rate=0.4375 ci95Low=0.2310 ci95High=0.6682 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=3 concept=Spirit-Expansion wins=2 games=16 rate=0.1250 ci95Low=0.0350 ci95High=0.3602 normalHalfWidth=0.1621 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=0 concept=Trans-MobilityAssassin wins=9 games=15 rate=0.6000 ci95Low=0.3575 ci95High=0.8018 normalHalfWidth=0.2479 excludedDraw=0 excludedTimeout=1 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=1 concept=Trans-RegenHold wins=3 games=16 rate=0.1875 ci95Low=0.0659 ci95High=0.4301 normalHalfWidth=0.1913 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=2 concept=Trans-RangedHarass wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=3 concept=Trans-ForestExpansion wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=95 lt300=15 r300_420=15 r420_540=20 r540_600=4 ge600=41
DurationQuantiles scope=all n=95 p10=272.242 p25=376.236 p50=520.033 p75=720.004 p90=720.014 mean=527.043
EndReasonShare reason=CastleDestroyed count=59 n=96 ratio=0.6146
EndReasonShare reason=ForcedGold count=2 n=96 ratio=0.0208
EndReasonShare reason=ForcedTiles count=34 n=96 ratio=0.3542
EndReasonShare reason=Timeout count=1 n=96 ratio=0.0104
RunTime realSecTotal=7255.312 matches=96 sumMatchRealSec=7088.896 avgRealSecPerMatch=73.843 sumGameSec=50584.343 effectiveScale=7.136 overheadSec=166.416 estRealHoursPer100Matches=2.099
FrameStats avgDeltaTimeMean=0.0917 framesMean=29865.188
```
- 무승부: RaceWinRate excludedDraw 값 참조. EndReasonShare reason=Draw 줄이 없으면 0건입니다.

## r10post-cross96-s2000 summary 원문 줄
```
Matches completed 96/96
RaceWinRate race=Human wins=30 games=64 rate=0.4688 ci95Low=0.3518 ci95High=0.5893 normalHalfWidth=0.1223 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Spirit wins=30 games=64 rate=0.4688 ci95Low=0.3518 ci95High=0.5893 normalHalfWidth=0.1223 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Transcendence wins=36 games=64 rate=0.5625 ci95Low=0.4409 ci95High=0.6771 normalHalfWidth=0.1215 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Blue wins=56 games=96 rate=0.5833 ci95Low=0.4834 ci95High=0.6769 normalHalfWidth=0.0986 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Red wins=40 games=96 rate=0.4167 ci95Low=0.3231 ci95High=0.5166 normalHalfWidth=0.0986 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Human-Spirit firstRace=Human wins=14 games=32 rate=0.4375 ci95Low=0.2817 ci95High=0.6067 normalHalfWidth=0.1719 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Human-Transcendence firstRace=Human wins=16 games=32 rate=0.5000 ci95Low=0.3363 ci95High=0.6637 normalHalfWidth=0.1732 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Spirit-Transcendence firstRace=Spirit wins=12 games=32 rate=0.3750 ci95Low=0.2293 ci95High=0.5475 normalHalfWidth=0.1677 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=0 concept=Human-MassRush wins=4 games=16 rate=0.2500 ci95Low=0.1018 ci95High=0.4950 normalHalfWidth=0.2122 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=1 concept=Human-RangedFire wins=5 games=16 rate=0.3125 ci95Low=0.1416 ci95High=0.5560 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=2 concept=Human-SiegeTech wins=10 games=16 rate=0.6250 ci95Low=0.3864 ci95High=0.8152 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=3 concept=Human-TowerEconomy wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=0 concept=Spirit-ElementalRush wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=1 concept=Spirit-TowerElite wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=2 concept=Spirit-AreaAttrition wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=3 concept=Spirit-Expansion wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=0 concept=Trans-MobilityAssassin wins=14 games=16 rate=0.8750 ci95Low=0.6398 ci95High=0.9650 normalHalfWidth=0.1621 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=1 concept=Trans-RegenHold wins=7 games=16 rate=0.4375 ci95Low=0.2310 ci95High=0.6682 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=2 concept=Trans-RangedHarass wins=10 games=16 rate=0.6250 ci95Low=0.3864 ci95High=0.8152 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=3 concept=Trans-ForestExpansion wins=5 games=16 rate=0.3125 ci95Low=0.1416 ci95High=0.5560 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=96 lt300=31 r300_420=11 r420_540=17 r540_600=5 ge600=32
DurationQuantiles scope=all n=96 p10=207.149 p25=270.953 p50=459.582 p75=705.68 p90=720.011 mean=464.602
EndReasonShare reason=CastleDestroyed count=73 n=96 ratio=0.7604
EndReasonShare reason=ForcedCastleHp count=1 n=96 ratio=0.0104
EndReasonShare reason=ForcedTiles count=22 n=96 ratio=0.2292
RunTime realSecTotal=5636.964 matches=96 sumMatchRealSec=5576.381 avgRealSecPerMatch=58.087 sumGameSec=44601.762 effectiveScale=7.998 overheadSec=60.583 estRealHoursPer100Matches=1.631
FrameStats avgDeltaTimeMean=0.0166 framesMean=28782.156
```
- 무승부: RaceWinRate excludedDraw 값 참조. EndReasonShare reason=Draw 줄이 없으면 0건입니다.

## r10post-cross96-s6000 summary 원문 줄
```
Matches completed 96/96
RaceWinRate race=Human wins=40 games=64 rate=0.6250 ci95Low=0.5025 ci95High=0.7333 normalHalfWidth=0.1186 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Spirit wins=35 games=64 rate=0.5469 ci95Low=0.4257 ci95High=0.6627 normalHalfWidth=0.1220 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
RaceWinRate race=Transcendence wins=21 games=64 rate=0.3281 ci95Low=0.2257 ci95High=0.4500 normalHalfWidth=0.1150 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Blue wins=48 games=96 rate=0.5000 ci95Low=0.4019 ci95High=0.5981 normalHalfWidth=0.1000 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
SideWinRate scope=all side=Red wins=48 games=96 rate=0.5000 ci95Low=0.4019 ci95High=0.5981 normalHalfWidth=0.1000 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Human-Spirit firstRace=Human wins=17 games=32 rate=0.5313 ci95Low=0.3645 ci95High=0.6913 normalHalfWidth=0.1729 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Human-Transcendence firstRace=Human wins=23 games=32 rate=0.7188 ci95Low=0.5463 ci95High=0.8444 normalHalfWidth=0.1558 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
PairWinRate pair=Spirit-Transcendence firstRace=Spirit wins=20 games=32 rate=0.6250 ci95Low=0.4525 ci95High=0.7707 normalHalfWidth=0.1677 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=0 concept=Human-MassRush wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=1 concept=Human-RangedFire wins=8 games=16 rate=0.5000 ci95Low=0.2800 ci95High=0.7200 normalHalfWidth=0.2450 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=2 concept=Human-SiegeTech wins=12 games=16 rate=0.7500 ci95Low=0.5050 ci95High=0.8982 normalHalfWidth=0.2122 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Human conceptIndex=3 concept=Human-TowerEconomy wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=0 concept=Spirit-ElementalRush wins=10 games=16 rate=0.6250 ci95Low=0.3864 ci95High=0.8152 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=1 concept=Spirit-TowerElite wins=11 games=16 rate=0.6875 ci95Low=0.4440 ci95High=0.8584 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=2 concept=Spirit-AreaAttrition wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Spirit conceptIndex=3 concept=Spirit-Expansion wins=5 games=16 rate=0.3125 ci95Low=0.1416 ci95High=0.5560 normalHalfWidth=0.2271 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=0 concept=Trans-MobilityAssassin wins=9 games=16 rate=0.5625 ci95Low=0.3318 ci95High=0.7690 normalHalfWidth=0.2431 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=1 concept=Trans-RegenHold wins=4 games=16 rate=0.2500 ci95Low=0.1018 ci95High=0.4950 normalHalfWidth=0.2122 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=2 concept=Trans-RangedHarass wins=2 games=16 rate=0.1250 ci95Low=0.0350 ci95High=0.3602 normalHalfWidth=0.1621 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
ConceptWinRate race=Transcendence conceptIndex=3 concept=Trans-ForestExpansion wins=6 games=16 rate=0.3750 ci95Low=0.1848 ci95High=0.6136 normalHalfWidth=0.2372 excludedDraw=0 excludedTimeout=0 excludedError=0 excludedOther=0
DurationDist scope=all n=96 lt300=15 r300_420=13 r420_540=21 r540_600=9 ge600=38
DurationQuantiles scope=all n=96 p10=283.072 p25=400.758 p50=537.698 p75=720.004 p90=720.012 mean=529.248
EndReasonShare reason=CastleDestroyed count=65 n=96 ratio=0.6771
EndReasonShare reason=ForcedTiles count=31 n=96 ratio=0.3229
RunTime realSecTotal=6487.55 matches=96 sumMatchRealSec=6408.938 avgRealSecPerMatch=66.76 sumGameSec=50807.804 effectiveScale=7.928 overheadSec=78.611 estRealHoursPer100Matches=1.877
FrameStats avgDeltaTimeMean=0.0224 framesMean=30394.073
```
- 무승부: RaceWinRate excludedDraw 값 참조. EndReasonShare reason=Draw 줄이 없으면 0건입니다.

## 비교 Agreement 원문
```
cmp-r10-s2000 Agreement matched=96 onlyInA=0 onlyInB=0 sameWinner=75 sameWinnerRate=0.7813 ci95Low=0.6886 ci95High=0.8522 sameEndReason=77 absDurationDiffP50=30.092 absDurationDiffP90=288.749
cmp-r10-s6000 Agreement matched=96 onlyInA=0 onlyInB=0 sameWinner=66 sameWinnerRate=0.6875 ci95Low=0.5891 ci95High=0.7715 sameEndReason=77 absDurationDiffP50=37.085 absDurationDiffP90=229.547
```

## 판정 칸
- r10 유지·되돌림·추가 측정: 클로드 판정 대기
- 두 시드 합산 승률 계산: 클로드 판정 대기

## 이상·특이 사항 (관찰)
- r10pre-cross96-s6000: Timeout 1건 (EndReasonShare reason=Timeout count=1, summary 원문 참조). Error 0건.
- r10post 두 실행: Timeout·Error·Draw 0건 (summary 원문 참조).
- effectiveScale: pre 7.136, post-s2000 7.998, post-s6000 7.928 (각 summary RunTime 줄). 6 미만 없음.
- Agreement onlyInA/onlyInB: 두 비교 모두 0.
- 실패 항목 없음. 측정 3개와 비교 2개 모두 rc=0, Matches completed 96/96.

## Unity가 스스로 바꾼 파일 (커밋하지 않음, 목록만)
```
 M .vscode/settings.json
 M "Assets/_Project/Fonts/Maplestory Bold SDF.asset"
 M ProjectSettings/Packages/com.unity.probuilder/Settings.json
 M ProjectSettings/TimeManager.asset
```
(그 외 untracked .meta 다수는 목록에서 제외했습니다.)

UTF-8 검증: 엄격 디코딩 성공, '??' 깨짐 0 건, SHA-256 1D2EF4F326B3F22E79C477F28FE1EB654D2D8E7F48C850CA4BA7C55D40FA33F9 (검증 시점 기준, 이 줄 추가 전)
