# Muse ë°¸ëŸ°??ì¸¡ì • ë³´ê³ ??(?´ë¡œ???ì • ?€ê¸?

ì§€?œë¬¸: `Assets/_Project/Docs/_Tasks/2026-12-21/13_50_muse-balancing-handoff/Instructions.md`
ì¸¡ì •ë§??˜í–‰?ˆê³  ë°¸ëŸ°???ì •Â·?˜ì¹˜ ê²°ì •Â·ì½”ë“œ ?˜ì •?€ ?˜ì? ?Šì•˜?? ëª¨ë“  ?ì • ì¹¸ì? **?´ë¡œ???ì • ?€ê¸?*.

## ?¤í–‰ ?˜ê²½
- goro PC, Unity 6000.3.5f2 ë°°ì¹˜ ëª¨ë“œ, worktree `D:\Projects\Hexiege\Hexiege-bal-1221` (detached)
- HEAD ?¤í–‰ ?„Â·í›„: `65bcd978053858110ee64f04be0a2431e38c101d` (claude/balancing-measurement)
- D ?œë¼?´ë¸Œ ?¬ìœ  ?œì‘ ????56GB
- ê²¹ì¹œ ?‘ì—…: ê°™ì? PC??GUI Unity ?ë””??MPPM ?´ë¡  ?¬í•¨)ê°€ ?¤í–‰ ì¤‘ì´?ˆë‹¤. ? íš¨ ë°°ì†?€ ?„ë˜ RunTime ì¤„ë¡œ ?•ì¸ ê°€??
- Unity ?ì‹œ ë¡œê·¸: `D:\Projects\Hexiege\bal-logs\*.log` (ì»¤ë°‹?˜ì? ?ŠìŒ)
- worktree ?ì„± ë°©ì‹ ì°¸ê³ : `git worktree add` ì²´í¬?„ì›ƒ???ìŠ¤ì²?êµ¬ê°„?ì„œ ë§¤ìš° ?ë ¤, ê¸°ì¡´ Hexiege-main ?´ë”ë¥?ë³µì‚¬????main(7c48411b)??5bcd978 diff ?Œì¼ê³?main ë¡œì»¬ ?˜ì • ?Œì¼??HEAD ë²„ì „?¼ë¡œ ë³µì›?˜ê³  main untracked ?Œì¼???œê±°??65bcd978 ?íƒœë¡?ë§ì·„?? HEAD?€ ?µì‹¬ ?Œì¼(BalancingHarnessStats.cs ì¡´ì¬, Instructions.md ë¶€????ê²€ì¦í–ˆ??
- ì²??¤í–‰ ?œë„(14:20Z)??Unity ?°ì²˜ ?¤í… ì¢…ë£Œ ???ì‹ ?„ë¡œ?¸ìŠ¤ê°€ ?¸ì…˜ ì¢…ë£Œë¡??¨ê»˜ ì£½ì–´ ë¡œê·¸ ?†ì´ ì¤‘ë‹¨?ê³ , SSH ?¸ì…˜??? ì??˜ëŠ” ë°©ì‹?¼ë¡œ ?¬ì‹¤?‰í–ˆ??14:32Z ?œì‘). ì¸¡ì • ê²°ê³¼?ëŠ” ?í–¥ ?†ìŒ.

## ?¤í–‰ ëª©ë¡ (runs.txt ?ë¬¸?€ ê°™ì? ?´ë” runs.txt)
- m1-mirror12-x8a: mirror perCombo4 seed1000 sideGap30,60,120 watchdog43200 timeScale8, 14:32:12Z??5:25:05Z, wallSec=3173 (ì²??„í¬???¬í•¨), Matches completed 12/12, RunTime realSecTotal=682.883 effectiveScale=7.998, FrameStats avgDeltaTimeMean=0.0140
- m1-mirror12-x8b: ?™ì¼, 15:25:05Z??5:38:30Z, wallSec=805, 12/12, realSecTotal=671.734 effectiveScale=7.957, avgDeltaTimeMean=0.0144
- m1-mirror12-x1: timeScale1, 15:38:30Z??7:04:12Z, wallSec=5142, 12/12, realSecTotal=5098.055 effectiveScale=1, avgDeltaTimeMean=0.0016
- cmp-m1-x8a-x8b: Compare A=x8a B=x8b sideGap30,60,120, wallSec=123
- cmp-m1-x8a-x1: Compare A=x8a B=x1 sideGap30,60,120, wallSec=33
- m2-mirror36-s1000-sample10: mirror perCombo12 seed1000 timeScale8 sampleSec10 sideGap10..120, wallSec=2214, 36/36, realSecTotal=2179.435 effectiveScale=8.001
- m2-mirror36-s5000-sample10: seed5000, wallSec=2700, 36/36, realSecTotal=2664.386 effectiveScale=8.001
- m3-cross96-s2000: cross perCombo2 seed2000 timeScale8, wallSec=5558, 96/96, realSecTotal=5516.536 effectiveScale=8

ì²´í¬?¬ì¸??20ê²½ê¸° ?¨ìœ„ ?„ì ): M1 ?„ë£Œ 36ê²½ê¸°, M2-a ?„ë£Œ 72ê²½ê¸°, M2-b ?„ë£Œ 108ê²½ê¸°, M3 ?„ë£Œ 204ê²½ê¸°. ??êµ¬ê°„ ?¤íŒ¨Â·TimeoutÂ·Error 0ê±?(summary excludedTimeout/Error=0).

## M1 ë¹„êµ (?ë¬¸: cmp-*.txt, ê°??¤í–‰ summary)
### cmp-m1-x8a-x8b (8ë°°ì† vs 8ë°°ì†)
- A(x8a) SideWinRate mirror Red wins=9/12 rate=0.7500 ci95 0.4677??.9111 / B(x8b) Red wins=6/12 rate=0.5000 ci95 0.2538??.7462
- DurationDist all: A lt300=6 r300_420=1 r420_540=1 r540_600=0 ge600=4 / B lt300=6 r300_420=1 r420_540=0 r540_600=0 ge600=5
- DurationQuantiles p50: A 334.796 / B 320.102
- EndReasonShare: A CastleDestroyed 8/12, ForcedTiles 4/12 / B CastleDestroyed 7/12, ForcedTiles 5/12
- SideGap meanRedMinusBlue t30/60/120: A 3.25/2.75/1.417 / B 0.917/1.667/-0.75
- Agreement matched=12 sameWinner=5 rate=0.4167 ci95 0.1933??.6805 sameEndReason=11 absDurationDiffP50=8.393 P90=68.541
- ?ì •: ?´ë¡œ???ì • ?€ê¸?

### cmp-m1-x8a-x1 (8ë°°ì† vs 1ë°°ì†)
- A(x8a) Red wins=9/12 rate=0.7500 / B(x1) Red wins=4/12 rate=0.3333 ci95 0.1381??.6094
- DurationDist all: A lt300=6 r300_420=1 r420_540=1 r540_600=0 ge600=4 / B lt300=6 r300_420=1 r420_540=0 r540_600=2 ge600=3
- DurationQuantiles p50: A 334.796 / B 325.16
- EndReasonShare: A CastleDestroyed 8/12, ForcedTiles 4/12 / B CastleDestroyed 9/12, ForcedTiles 3/12
- SideGap meanRedMinusBlue t30/60/120: A 3.25/2.75/1.417 / B 1.167/1.167/-1.5
- Agreement matched=12 sameWinner=3 rate=0.2500 ci95 0.0889??.5323 sameEndReason=11 absDurationDiffP50=10.994 P90=70.942
- ê´€ì°? ê¸¸ì´ ë¶„í¬Â·ì¢…ë£Œ ?¬ìœ  êµ¬ì„±?€ ??ë¹„êµ ëª¨ë‘ ë¹„ìŠ·?˜ê²Œ ë³´ì´???¹ì ?¼ì¹˜?¨ì? ??‹¤. ?ì •?€ ?´ë¡œ???ì • ?€ê¸?

## M2 SideGap ?ë¬¸ (summary ?Œì¼ ì°¸ì¡°)
- m2 s1000: SideWinRate mirror Red wins=19/36 rate=0.5278. SideGap meanRedMinusBlue t10=0.722(redAhead13 blue0 ties23), t20=1.167(21/0/15), t30=1.722, t40=1.944, t50=1.778, t60=1.611, t70=2.25, t80=2.25, t90=2.083, t100=1.639, t110=0.917, t120=1.306
- m2 s5000: Red wins=20/36 rate=0.5556. t10=0.778(14/0/22), t20=1.056(19/0/17), t30=1.361, t40=1.333, t50=0.833, t60=1.667, t70=2.639, t80=2.194, t90=2.111, t100=3.194, t110=3.778, t120=4.139
- ê´€ì°? ???œë“œ ëª¨ë‘ t10ë¶€??redAheadë§??ˆê³  blueAhead=0?´ë©° ?‰ê·  ê²©ì°¨ê°€ ?‘ìˆ˜?? ?ì •: ?´ë¡œ???ì • ?€ê¸?

## M3 (m3-cross96-s2000-summary.txt)
- RaceWinRate Human wins=25/64 rate=0.3906 ci95 0.2806??.5131, Spirit 25/64 0.3906, Transcendence 46/64 0.7188 ci95 0.5987??.8141
- SideWinRate all Red wins=49/96 rate=0.5104, Blue 47/96
- DurationDist all lt300=31 r300_420=18 r420_540=9 r540_600=3 ge600=35; DurationTarget 420_540 count=9/96 ratio=0.0938
- EndReasonShare CastleDestroyed 72/96 ratio=0.7500, ForcedTiles 24/96 ratio=0.2500
- ConceptWinRate: Human-MassRush 3/16, Human-RangedFire 4/16, Human-SiegeTech 9/16, Human-TowerEconomy 9/16, Spirit-ElementalRush 6/16, Spirit-TowerElite 10/16, Spirit-AreaAttrition 2/16, Spirit-Expansion 7/16, Trans-MobilityAssassin 14/16, Trans-RegenHold 11/16, Trans-RangedHarass 11/16, Trans-ForestExpansion 10/16
- ?ì •: ?´ë¡œ???ì • ?€ê¸?

## ì²¨ë? ?Œì¼
ê°™ì? ?´ë”??ê°??¤í–‰??-summary.txt/.csv/.json/.jsonl, cmp-*-compare.txt, runs.txtë¥??£ì—ˆ?? Unity ?ì‹œ ë¡œê·¸??goro `D:\Projects\Hexiege\bal-logs\`???¨ê²¼??

## Unityê°€ ë°”ê¾¼ ?Œì¼
ì¸¡ì • worktree(Hexiege-bal-1221) ?ˆì—?œë§Œ Library/Logs ?±ì´ ?ì„±?ë‹¤. main worktree??ê¸°ì¡´ ë¡œì»¬ ?˜ì •?€ ê±´ë“œë¦¬ì? ?Šì•˜?? ?µì‹¬ ë¬¸ì„œ(PROJECT_STATUS/ROADMAP/StatsReference)??ê°±ì‹ ?˜ì? ?Šì•˜??

