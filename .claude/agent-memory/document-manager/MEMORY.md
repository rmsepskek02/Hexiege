# document-manager 누적 지식

- **Result of a trial with no control arm (2026-12-29, `_Tasks/2026-12-29/02_47_balancing-tower-value-result/`):** when every arm has the new behaviour, say "line passed" and "not proven to be the cause" together. A split by what happened after a trigger (tower built 47 % wins, no tile 23 %) needs the starting state beside it (time, units, castle HP). Check the "only X changed" sentence against every metric outside its range: the brief named three of six for one pair. Hash the scorer against the list frozen before the first match.

- **A new user direction replaces a proposal already in the docs (2026-12-28, `_Tasks/2026-12-28/23_49_balancing-tower-value/`):** quote the user verbatim at the top of both files, and list "approved / not approved" side by side. Mark the dropped plan "not adopted" in place and keep its body. A recommendation section that was not taken needs its own dated note under the heading, not only a changed status line. A user **question** is not a request to fix: write down the goal behind it before turning it into a problem.

- **Writing up a fitted model (2026-12-28, `_Tasks/2026-12-28/22_30_balancing-unit-durability/`):** split findings into "holds under every tuning" and "depends on the tuning", state how far the knobs were bent to fit, and say when a looser variant no longer matches the records. Separate the metric that decides a pass from targets the model already expects to miss. When a new calculation changes a planned next step (castle HP 24,000 → 72,000), sweep every doc that carries it.

- **Reporting a trial stopped by its own rule (2026-12-28, `_Tasks/2026-12-28/14_29_balancing-home-defense-result/`):** arms end with unequal counts, so lead with paired differences and say which matches one arm lacks. When arms change match length, recheck a "share of time" metric in seconds and over a fixed first window before saying it fell. Lifetime of destroyed towers leaves out the survivors. A condition quoted from "the plan" may exist only in the scratchpad draft: grep the pushed doc first.

- **When a finer analysis changes a pushed claim (2026-12-28, `_Tasks/2026-12-28/12_43_balancing-home-defense/`):** "tips at about 2 min" was really the first castle damage, and "loses mines so production drops" described the state after the tip. Name the event a time refers to, and keep before/after apart. Correct the pushed doc in place with date, old wording and reason, then sweep status docs and memory. A gap between two arms (17 vs 43 % recovered) was chance: check whether the arms already differ in rules at that moment.

- **Reporting an exploration trial (2026-12-28, `_Tasks/2026-12-28/12_37_balancing-frame-exploration-result/`):** look for two arms whose rules are identical for part of the match; their gap shows how much is chance. Back a median comparison with same-match pairs. Winner/loser tables are split by outcome, so say they do not prove the cause. Copy only `final/` records (units gzipped, 1–2 MB), never `arm/*.log.gz`.

- **Rewriting an unpushed balancing doc when the recommendation is withdrawn (2026-12-28, `_Tasks/2026-12-28/04_13_balancing-gold-income/`, now "whole-frame balancing"):** (1) Balancing docs open with the user's fun goal and what the player feels, then all five stages; a gold formula alone led to "production time ×2", which was withdrawn. (2) Write the body anew, keep dropped ideas in one table, and mark the old calculation files in their first line. (3) Same-named scripts (`model.py`) go into a subfolder; rerun and `cmp` before adding the mark. (4) The old recommendation sat in ten places: Status ×2, Roadmap, History, 04_35, 03_28 ×2, shared and design-lead memory, mistakes.
- **Turning a rule proposal with a trial plan into task docs (2026-12-28, `_Tasks/2026-12-28/03_28_sudden-death-acceleration/`):** besides line numbers, check the draft's comparisons with existing content against assets ("Tactical Order production ×1.5" was ×1.25), current values against code ("starting gold 5000" is only a fallback; maps give 200–700), and map lists by **type**, not only by count. When arms start at different times, check that every selection metric uses one denominator and that no arm is judged on a metric its rule cannot move. A "pick the smallest" rule also needs an order fixed in advance when two arms are nearly equal (gold trial, mining 10 vs 7 + base 4).
- **Reporting a failed trial with a diagnostic arm (2026-12-26, `_Tasks/2026-12-26/19_45_balancing-spirit-tower-cooldown-result/`):** say both results in the opening ("the value failed" and "the cause is confirmed"), and state that the diagnostic arm is not a game candidate. A pre-trial "unproven" stamp must be swept too, not only "running" (`확인 안 됨|unproven`). Gzip the `-units.jsonl` files (records ≈ 3.5 MB for 384 matches), run the e-mail/token scan on unpacked archives, and rerun the recount on the `records/` copy. When a goal is missed, note whether its 95 % interval still contains the goal.
- **Two counting methods in one draft (2026-12-26, `_Tasks/2026-12-26/12_05_balancing-spirit-tower-cooldown/`):** raw matches (45.5 / 7.5 %) and the 96-cell weight (46.2 / 6.0 %) were side by side; label every table. "Without X the goals are met" must be checked against all six goals (under 300 s was still 20.0 %), and "only two concepts build towers" against the build counts (a third built 3). List draft figures that have no saved output instead of repeating them as checked.
- **Reporting a trial whose first run was void and was seen anyway (2026-12-26, `_Tasks/2026-12-26/11_35_balancing-cannon-cart-result/`):** state the breach in the opening summary, give old and re-run values side by side, and say whether the old values would have changed any verdict. Keep the void run in its own subfolder; quote only the error lines, never the full log (it holds environment variables and an e-mail address). When judge and recount differ by a few samples (196 vs 194), read both counting rules and write the reason. "Passed", "goal missed" and "not in the game" go in the same sentence in every standing doc.
- **Turning a stat-tuning draft into task docs (2026-12-26, `_Tasks/2026-12-26/06_05_balancing-cannon-cart-stats/`):** recompute every "at N or more nothing changes" claim per unit (the draft lumped rabbit 125 and TideSpirit 127 together, against its own table); separate "invalid measurement → fix and re-run" from "criterion failed" in the verdict order; mark which predictions come from the model and which are guesses. The analysis scripts take one folder argument that must hold the scripts and `U.pkl`/`UR.pkl` (`q1.py` makes them): run on a copy.
- **Reporting a trial where the behaviour works and the effect is zero (2026-12-26, `_Tasks/2026-12-26/05_45_balancing-retaliation-result/`):** (1) Two metrics can sound the same: B1 (hit record, 78.9 → 0.1 %) and B2 (distance estimate, 36.0 → 4.8 %); name which one a percentage belongs to. (2) `recount.py`-style scripts run on a copy of `records/` once the `-units.jsonl.gz` files are unpacked; `cmp` with the saved output. (3) A regression log copied into a result folder may predate the change: check its last time stamp against the criteria time, and say so if no post-change run is there. (4) A trial's "running" stamp sits in about ten files (both task docs, earlier result docs, Status ×2, ROADMAP, WORK_HISTORY ×2, shared and game-design memory).
- **Turning a rule design draft into a Plan (2026-12-26, `_Tasks/2026-12-26/01_24_balancing-retaliation-rule/`):** check every reason in the draft against code, not only the line numbers. "Include splash because of the mushroom, exclude poison ticks" contradicted itself: mushroom splash is poison only. Also list outcomes that fall between the pass and fail lines, and where a draft is wider than the user's approved wording.
- **Counting cases behind a "won when X" claim (2026-12-26, `_Tasks/2026-12-26/01_00_balancing-forest-fox-first-result/`):** (1) Compare the times: foxes did gather in 9 matches (8 wins), but always after the first cart was already dead, so gathering did not kill it. (2) Side-swapped matches on the same map are near copies (38 of 40 pairs had the same result), so state the number of maps, not matches. (3) Recheck a rough handed-over number in the log: "about 10 gold short" was 15–16.
- **Checking an analysis handed over with its scripts (2026-12-25, `_Tasks/2026-12-25/23_09_balancing-forest-expansion-collapse/`):** (1) Unit prices in analysis scripts must come from `Resources/Config/UnitStatsConfig.asset`, not `StatsReference.md` (round-7 values never copied there); with the right prices the back-computed income became exactly 7.0 = two mines. Keep the old outputs in a `before-…` subfolder. (2) Before writing "this new rule causes X", look at the same count in the old arm: Tank and Fox were also 0 there. (3) A model that says "3 units by 60 s" needs the spawn times too; the third came 30 s after the second, which weakens the "3 together" argument. (4) Python may reuse a stale `.pyc` when a same-size edit lands within one second; delete `__pycache__` before a rerun.

- **Reporting a trial that passes its criteria but misses the project goal (2026-12-25, `_Tasks/2026-12-25/16_03_balancing-ai-alternate-spend-result/`):** (1) Put "passed" and "goal missed" in the same sentence in every standing doc, and compare the result with the goal table (measurement Plan §4) even when the criteria never asked for it. (2) Split a bad total before explaining it: of 32 short matches, 9 were wins for the weak side, so "it gets overrun early" fits only one matchup. (3) Two maxima (124.7 s and 152 s) can belong to different teams; look them up before writing them as one case. (4) When a recommendation is replaced, keep the old text and put a dated note above it saying why.

- **Reporting a trial where the fix works but the goal fails (2026-12-25, `_Tasks/2026-12-25/13_23_balancing-ai-stall-fix-result/`):** (1) Keep "action passed" and "effect failed" as two verdicts in every standing doc. (2) For a discarded round, give the raw count (24) and the count under the pre-set rule (19) together, and state that its wins were never opened. (3) Check what a log label means before describing totals: `Type=Research` is the lab building, not research cost. (4) Commit the extracted key-line logs with the records; the verdict cannot be recomputed without them.

- **Writing up a cause check from two agent reports (2026-12-24, `_Tasks/2026-12-24/18_20_balancing-ai-stall-cause/`):** (1) The same word ("stalled") had three counting rules with 19 / 19 / 21 matches; put them in one table and name the rule at every number. (2) Recompute quoted medians from raw: "final gold" 735 (match end) and 651 (last 60 s sample) are both right. (3) A target copied into a Plan must name its baseline arm — "21 → 2" was measured with trial A, the unchanged order had 13. (4) Correct an older cause statement with a dated block next to it, and fix the status lines in place.

- **Closing a measurement with an off-plan re-measure (2026-12-24, `_Tasks/2026-12-24/11_10_balancing-race-paid-buildings-result/`):** (1) State the first "stop" verdict and the missing Plan procedure in the opening section, keep the discarded pair in a subfolder with its reason, and reproduce the stop by feeding that pair back to the script. (2) When a user decision closes an earlier "waiting for the user" verdict, the same sentence sits in about ten older Task docs plus Status / ROADMAP / WORK_HISTORY / shared memory — grep 「사용자 결정」 and fix each in place. (3) File names such as `a-s2-b-1` read like the other variant; explain the naming rule.

- **Recording a verdict that means "the user decides" plus a found premise error (2026-12-24, AI defense rule `_Tasks/2026-12-24/05_10_balancing-ai-defense-result/`):** (1) Write the pre-fixed table's own label (「필요성 판단 요청」) and put the main session's recommendation in a separate sentence marked 「추천, 결정 아님」 — never let bad numbers turn it into 「버림」. (2) A premise error found on the way (AI buildings were free) makes older goal statements stale: fix the forward-looking lines in ROADMAP / Status ("needs another method for 15 %") and say the repo still has the old behaviour, since the fix is only a patch file. (3) For stored patches, dry-apply them in order on a scratch copy of HEAD files before writing the order down. (4) Folders that were untracked when first cited as 「작성 중」 need a link pass once they close; `check_docs.py` skips `_Tasks/`, so check those links with a small script.

- **Recording a measurement whose verdict is 「지지」 but whose side check points the other way (2026-12-23, balancing Outer cause `_Tasks/2026-12-23/23_20_balancing-outer-map-cause-result/`):** (1) Every standing doc (Status · ROADMAP · WORK_HISTORY · shared MEMORY) carries 「지지」 **and** 「원인 증명은 안 됨」 in the same sentence — never the verdict alone. (2) A user-approved exception to a pre-fixed criterion is written as 「기준 이탈 — 예외 인정」, not PASS, and the stored script is named as the waived copy. (3) Re-run the stored script on the stored files and `diff` against the stored output; recompute raw counts too — this caught one match of 179 s that broke the Plan's "shortest is 200 s" premise.

- **Closing a task whose diagnostic revision changed during the doc pass (2026-12-10, MistShrine icon Plan §16):** (1) The coordinator finished a code-side `DiagRev` alignment mid-task — re-grep the code (`grep -rn "DiagRev=" … | grep -i mist`) before writing the number, and record how to read old logs (「all 4 = this build; `PanelShow` 3/4 with others 2 = pre-alignment」) in the Plan's log section, not only the result. (2) Memory had two other current-state `DiagRev=2` stamps (`.claude/MEMORY.md` MistShrine line, programmer `gameplay-systems.md`) — fix in place with a dated fragment. (3) A rule title rename (BuildingPanelsUI rule 15 + H3) must be mirrored in the `GameSystemRules_UI.md` redirect stub; old dated fragments under the replaced body get a 「종전 본문에 붙어 있던」 prefix so they don't read as claims about the new text. (4) Capture commands that never reached the docs were recoverable from the scratchpad Unity copy's logs (`COMMAND LINE ARGUMENTS` block) — record them in programmer memory.

- **Writing Research/Plan for a code-drawn asset from a coordinator brief (2026-12-10, MistShrine icon `_Tasks/2026-12-10/08_49_mist-shrine-icon/`):** (1) Re-read every handed-over line number — the brief's header-comment range was off by two (29~30 vs real 31~32); cite symbol + line. (2) Count a scene object's footprint by `grep -c` over all its fileIDs (block + parent `m_Children` + wiring) and write the count; name objects by fileID, never by name (`Slot*`/`IconImage` repeat across panels). (3) Re-measure prototype numbers yourself when the script is reachable (scratchpad `proto5.py` → core bbox / overlap) and label them 「문서 담당 재측정」. (4) A past 「delete it all」 for another target (skill-panel label) is not approval to skip WORKFLOW's comment-out step for a new target — put both options at the Plan head and default to disable-first until the user decides. (5) The working tree carried another task's uncommitted scene edits — record the base as HEAD + uncommitted and warn against overwriting the scene from a Unity copy. (6) `_Tasks` .meta files are left to Unity import (2026-12-08 task folder has none either).

- **Recording a feature removal with 「문서생략」 (2026-12-10, skill-slot name-text label removed):** (1) No new Task doc — the change is one dated row in the owning Task Plan's §13 history (skill icons Plan) + WORK_HISTORY row; the Plan body (3-2, U-4, 16-4) stays as the record. (2) Rule rows replaced in place with one fragment chaining every 종전 wording + date (Skills rule 7 「아이콘」 · 「이름 · 설명」). (3) The caller's grep list missed two current-state claims: game-design-lead `MEMORY.md` 「button text is now the skill name」 and programmer `skill-system.md` 「temporary slot labels overlap the cooldown number」 (known-limit stamp) — grep by meaning (「text」「label」「글자」 near skill/slot), not only by identifiers. (4) A cross-reference inside an out-of-scope rule (BuildingPanelsUI rule 15, MistShrine temp label) got only a dated 「확인」 fragment; the mist rule sentence itself was left. (5) Verify handed-over code facts read-only before writing (`LogSlotIcons`, `DiagRev=3`, `SkillTestLabel` count 0 in Game.unity).
- **Closing a two-round asset task whose decisions kept moving (2026-12-09, skill icons `_Tasks/2026-12-02/04_14_skill-icons-batch/` Plan §16):** (1) Each round's decision table (15-5, 15-12) stays as a dated record with a one-line 「superseded by §16」 note on top; the result section restates only the final dictionary + all decision quotes, so nobody reads a stale table as current. (2) Fix every status stamp left by earlier rounds (「미커밋」, 「임시 교체」, 「다음 단계」) in place with a dated fragment — they were three separate rows. (3) Read the generator's header comment before writing sizes/dates: the code said decision date 2026-12-08 and outline 26 px (guide still said 20~24) — put the new values in the guide as 「skill icons follow this line」 instead of rewriting the 1st-trial criteria. (4) A Plan-listed open choice (rule 7 「아이콘」 row wording) was not decided by me — left unchanged and listed as 「사용자 선택 대기」 in Plan 16-4 + ROADMAP. (5) Handed-over method details I could not see (Xvfb capture commands) were recorded as 「not handed over」, not reconstructed.
- **Closing a task on static QA only, plus a big rule rewrite (2026-12-07, in-game leave judgment `_Tasks/2026-11-26/10_31_ingame-leave-judgment/` Plan §14):** (1) User said 「코드상으로 qa 시켜서 검증하고 넘어가」 — the Testcase 「결과」 cells stay the user's; I added a separate `**판정 (2026-12-07 마무리 — 코드 정적 QA):**` line under every TC pointing to the QA section anchor (script-inserted after each `**결과:**` line, 24 TCs). Never write PASS into a 결과 cell the user did not fill. (2) qa-tester's QA sections are not rewritten; DOC-n findings are fixed where they live (dated fragments in TC/Plan) and summarised in a 「문서 처리 기록」 table appended at the Testcase end. (3) `Tools/check_docs.py` RULE_ID accepts digits / `M|D|L|C-n` / `R n` / `NET-` / `U-` — the C family was added 2026-12-08 (MPPM task, option A), so MatchFlowUI C-1~C-7 are now `**규칙 C-n. 제목**` and checked; only `규칙 C-n` references are checked, bare `C-n` is not (it means other things elsewhere, e.g. support-skill C-1 in TDD_Network); a `규칙 C-n` citation must name the H2 section (「공통 UI 규칙」), not the H3 「인게임 연결 상태 UI」. *(2026-12-08 — was: C not supported, so I had written `**C-1. 제목**` unchecked.)* Lesson kept: extending the checker is a code change → report, don't do it myself. (4) Replacing a rule body (Network rule 1 table, 확정 E t=60) = replace in place + one line keeping the 종전 gist/date, History links kept; old status words in rule titles (「미구현」) are status stamps — fixed in place. (5) Firebase Functions `completeMatch` lived in the **common** `TechnicalDesignDocument.md`, not the network TDD — grep all docs before assuming which file holds a plan. (6) Main-session-only facts with no doc source (「게스트 랭킹 제외」, 「D2」, login-failure nickname UX) were written with 「메인 세션 전달 — 원문 문서 기록 미확인」.

- **Closing an asset/settings task whose U-decisions were never written into the Plan (2026-12-02, adaptive app icon `_Tasks/2026-11-30/09_34_android-adaptive-app-icon/` Plan §14):** (1) The Plan still said 「사용자 확인 대기」 for U-1~U-8 — the only record of which were user decisions was the generator script's header comment (`Tools/AssetGen/make_appicon.py`: 「사용자 선택 시안 A」 · 「사용자 결정」 safe scale). Read the script/commit message before writing a U-table; mark the rest 「구현 결과 · 결정 원문 전달되지 않음」, never 「사용자 승인」. (2) Re-measure the handed-over numbers (Pillow on the four PNGs: fg max visible distance 312.6 ≤ 312.9, bg/legacy RGB) and read the commit's `ProjectSettings.asset` diff to confirm the Kind↔GUID placement yourself. (3) Write the implementation deviations from the Plan explicitly (script name `make_appicon.py` ≠ planned `make_app_icon.py`; `.meta` follows the new Import standard, not the old `icon_app.png.meta`; only `m_Textures` lines filled instead of the planned block swap). (4) A user line that mixes PASS and 「later make it prettier」 = PASS + separate low-priority ROADMAP row, not a conditional verdict. (5) Cause wording: 「결과가 원인 가설과 부합 — 원인 동작 자체는 직접 관측 아님」 (mistakes 2026-08-24). (6) A guide with an 「절대 규칙 — 예외 없음」 heading got a one-line pointer to the exception section rather than a rewritten rule; the heading wording itself was left for the user.

- **New production route recorded across the asset guides (2026-11-30, procedural-asset-trial Plan §13):** (1) Put the cross-domain part (which assets use which route, common procedure, limits) once in `CommonAssetGuide.md` 「제작 경로」 and keep only domain criteria in `UIAssetGuide.md` / `VFXSFXGuide.md` 「Claude 코드 제작」 — avoids three copies. (2) AGENTS.md has **no agent role table** (roles live in CLAUDE.md rule 3, which I do not edit); a role addition goes to the agent definition plus a path row in AGENTS (`Tools/AssetGen/`). (3) Re-measure handed-over numbers before writing: wav stats via numpy and the scratchpad `SfxNormalizeCore` dry-run dll both matched; `diff` of `.meta` against the reference asset exposed a guide mismatch (icon `filterMode: 0` = Point vs guide Bilinear) — recorded, guide sentence left for the user. (4) A finding that undermines an older analysis (Horizontal ÷ √2 vs the 11-18 fall ring numbers) is marked 「재검증 필요」 next to the old text, never as a conclusion. (5) Simulation `edgeReach = size/2` for Horizontal layers is the half-diagonal — divide by √2 before calling it a visible radius.

- **Mid-task scope addition to a small cleanup task (2026-11-26, Tide Blessing follow-up `_Tasks/2026-11-26/08_16_tide-blessing-followup-cleanup/` Plan 2-5~2-7):** (1) User 「같이정리하고 병합해」 pulled Research Q-1 · Q-2 · F-2 in — record the verbatim quote at the Plan head, add new 2-N subsections + file-table rows, strike the old 「하지 않는 것」 lines with a dated fragment, and update the Research 1-5 memo / 1-6 처리 cells and status line too (otherwise the Research still says 「범위에 넣지 않았다」). (2) The coordinator said 「fix」 a memory stamp that sits inside a dated record whose target was already deleted (programmer `skill-system.md` 227) — applied B-7 (original kept + appended correction) instead of overwriting; the grep found the same stamp in a current-state line (347, 「tool never re-run」) — that one is B-5 (fix in place). (3) When a code deletion that a status cell describes is still uncommitted, read it only (`git diff`) and write 「… 삭제 진행(메인 세션 커밋 시 확인)」, never 「삭제됨」.

- **Closing a data-only skill task that also closed a retirement item (2026-11-26, Tide Blessing `_Tasks/2026-11-25/18_35_support-skill-tide-blessing/` Plan §11):** (1) The coordinator said the 「remove the setup tool after all support skills」 item was in ROADMAP — it was actually in PROJECT_STATUS 「작업 완료 후 정리할 항목」 plus stamps in Status rows 26 · 33 · 34, shared MEMORY ×2 and programmer `skill-system.md` ×2; grep the tool name everywhere before closing. Closed in place (「닫힘 (date) — 유지」 + user verbatim + old line quoted), section header adjusted (「두 줄 모두」 → 「남은 줄」). (2) Count stamps: the same 「지금은 14개」 fragment sat in **three** rows (30 · 31 · 32) — my first row-limited scan missed two; scan the whole file and let the helper assert the real count (`apply(path, [(old, new, n)])`). (3) StatsReference has no support-skill value section (none of the 14 earlier skills are there) — wrote 「반영 안 함 — reason」 in the Plan's §10 → result table instead of inventing a section; temp values live in Skills rule 13 「수치」. (4) Decisions the main session carried out as proposed and the user did not object to are written 「제안대로 진행 · 사용자 이의 없음」, never 「사용자 승인」 (coordinator instruction; same as the 2026-11-16 S-decisions). Open user items (VFX V25 · V26) go into the standing doc only as 「제안(미확정)」. (5) Found, not fixed (out of scope, reported): schema is 13 since the 2026-11-25 optimization merge but Skills rule 25 (two 「지금 12」 stamps) and PROJECT_STATUS rows 29 · 33 still say 12. (6) A test-log name with a number suffix (`…tide-blessing1_01`) is the user's known habit — note it, do not ask for a re-upload. (7) mistakes.md: a main-session wrong cause explanation 「자정 넘김 때문」 was recorded from the handoff only — wrote 「확인 경위 세부는 전달되지 않음」 instead of guessing how it was disproved.

- **Closing a fix task that turned a 「record, don't add a rule」 call into a rule (2026-11-25, MistShrine heal count `_Tasks/2026-11-25/01_19_mistshrine-heal-tick-cap/` Plan §12):** (1) The 2026-11-25 diag close had judged the count clause unnecessary (entry below, (3)); this task's Plan put it to the user as U-4 and the user approved — added at the end of Buildings rule 6 as a **relation** (duration ÷ 1 s, floor; 「현재 10회」 only as the temporary value) with the inline `*(date 추가 — 사용자 승인(… U-4 …). 사용자 결정 원문 … 종전 이 규칙은 …뿐이었다)*` fragment the file already uses (rule 2 of 「방어 타워 시스템」). (2) **Closing a ROADMAP row can delete a different open item hidden in its tail**: the 「물안개 10회 고정」 row ended with 「물안개 지속VFX/사용 아이콘 제작은 별도」 — the *only* ROADMAP mention of that work, and Buildings line 267 points there. Moved it into its own row instead of dropping it (grep the doc for the system name after a row deletion). (3) A Plan risk-table line written as 「별도 결함으로 보고」 that was later fixed inside the same task is resolved in the result section with one bullet saying which commit closed it; the old line stays (it already carried a dated addition). (4) Renaming a memory heading whose auto-anchor is linked elsewhere: keep the old `<a id>` and add a new one above the new heading. (5) Merge review of main `25a04c2`: the integration moved the presentation schema to **13** (code constant, TDD_Network) while shared memory said 「now 12」 twice — fixed in place as status stamps; check schema stamps on every merge that touches `UnitAttackShadowProfileResolver.cs`. (6) WORKFLOW [6] task-name wording re-checked against code after the merge — unchanged (`LogArchiveZip.cs` only changed its result dialog).

- **Closing a diagnostics-only task that verified an old task's open items (2026-11-25, MistShrine multi `_Tasks/2026-11-24/11_28_mistshrine-multi-diag/` Plan §6 ↔ old `_Tasks/2026-08-10/14_12_…/` Plan §10-3):** (1) The user explicitly asked to write results into the **old** Task (normally `_Tasks/` is not edited retroactively) — keep its heading 「⚠️ 멀티플레이 — 전 항목 미검증」 and `[ ]` boxes, add one dated blockquote under the heading and a `2026-11-25 → PASS … [근거]` sub-bullet per item. (2) The "multi unverified" stamp lived in **seven** standing places, not only Status/Roadmap: Buildings MistShrine intro line 267, Upgrade 「관련 규칙」 list, StatsReference HealShrine row, VFXSFXList ×2 — sweep with `grep -rnaoE ".{0,80}(MistShrine|물안개).{0,140}" Docs | grep -E "멀티|미검증"`; leave `History/` and guard sentences («과거 싱글 수용을 멀티로 확대하지 않는다») untouched. (3) A confirmed design intent («1 s × 10, 10 ticks total») was **not** written into the Buildings rules: rule 6 「지속 시간 동안 매초 회복」 already excludes the extra tick, and heal/duration are temporary values (rule 16) — say so in the Plan and report instead of adding a rule. (4) Re-read the code before writing a cause (`TickMists` fire step precedes the expiry removal). (5) Merge review of main `17ef4ce`: WORKFLOW [6] says the task name is normalized to 60 chars (old `LogArchiveZip.cs` `MaxTaskNameLength = 60`), but the integrated collector rejects anything outside `^[a-z0-9][a-z0-9\-]{0,39}$` (`AndroidDevelopmentLogArchive.cs` 190) — reported, not edited. (6) A mistake entry whose date was not handed over: write the record date and say it may differ.

- **Closing a five-stage task with a coordinator-given update list (2026-11-24, smoke bomb `_Tasks/2026-11-23/15_28_support-skill-smoke-bomb/` Plan §13):** (1) The coordinator's target list was narrower than the Plan's own §11 (Buildings 「방어 타워 시스템」 rule 12, Units rules 19 · 20 · 41 were in §11 but not in the list) — I did not edit the unlisted ones and wrote each as 「반영 안 함 — reason / where it is covered instead」 in the Plan's §11 → result table, so nothing is silently dropped. (2) A user saying 「회귀는 나중에 해보고 알려줄게」 makes the suite **미보고**, not the WORKFLOW [6] silence-PASS; when the later 「회귀테스트 이상없어」 arrived, the 12-4 stamp was fixed in place with a dated fragment. (3) PROJECT_STATUS count stamps (「지금은 12개, 아래 공습 행」 ×3) had stayed stale through the meteor close — every close must sweep `지금은 1[0-9]개|지금 1[0-9]|now 1[0-9]|available` across PROJECT_STATUS, Skills 19 / 25, TDD_Network 24 / 40 and shared · design-lead memory, not only the new row. (4) A research claim about what the screen shows must be checked against the config asset: VineTower had no tower attack profile row (`BuildingEffectConfig.asset`), so its 「빗나감」 is invisible — that changed the test instructions. (5) For a dozen long-line replacements per file, a scratchpad helper `apply(path, [(old, new, count)])` asserting exact counts kept every edit loud on a miss.

- **Moving planning content out of a task doc into a standing doc (2026-11-18, meteor close + new `Docs/Assets/SkillVFXDesign.md`):** (1) User rule, verbatim: 「task 문서 말고 별도 문서에 정리하는게 좋을거같은데 task 문서는 그때 그때 작업을 진행할떄 참고하기위한 자료이지 추후 참고하기위한 문서는 아니니까」 — content that will be looked up later (VFX planning per V-number, size specs, slot names, open items, order) belongs in a standing doc under `Docs/`, not in `_Tasks/`. (2) Migration shape used: the source Plan keeps its text and gets a blockquote 「상설 문서로 이관됨 (date) — link」 at the head of each moved section (2-1, 7절) plus a change-history row; nothing deleted (WORKFLOW [11] 「이관」). (3) Registration: AGENTS.md 「에셋 문서」 row; check_docs needs no list change (it scans all of `Docs/`); cross-link from both VFXSFXGuide and VFXSFXList headers (「제외·담당」) and from the new doc's header. (4) The new standing doc follows the Docs/Assets header block (목적·포함·제외·원본·갱신) plus an opening plain-language section (CLAUDE.md rule 13 spirit). (5) Unity `.md.meta` is not created by hand — other docs' metas came from the user's Unity commits; report it. (6) A user design rule born in a task (「피해 영역 = VFX 크기」) went into VFXSFXGuide 「코드 계약」 as a new numbered item (17) marked **새로 정한 제작 기준** to separate it from the 「지금 코드가 하는 일」 items. (7) Air-strike Plan O-10 was closed by the meteor coordinator's explicit scope (「해당 행만」) — the same stale stamp in that Plan's §16-8 bullet was left and reported.

- **Closing a task whose Plan §11 lists the rule targets and whose final cleanup is still uncommitted (2026-11-18, air strike `_Tasks/2026-11-17/09_12_support-skill-air-strike/` Plan §16):** (1) A new mechanic rule goes after the last one in 「스킬 메커니즘 타입」 with the next number (29 after 27 · 28) — Plan said 「번호 · 위치는 반영 때 사용자 확인」 but the coordinator's 「기존 문서 확인 후 다음 번호」 settled it; record that in the Plan's 11절 → 반영 table (16-9). (2) Read the code for every VFX-spec sentence before writing it: the warning prefab scales **Z only** (`new Vector3(1f, 1f, zScale)`), and the one-shot · Hierarchy check (LS-T9 ⑥) covers **both** slots, not just the strike slot as the brief implied. (3) The `git diff` of an uncommitted cleanup also changed a suite PASS-message string (`== 10` → `11`) — use `--word-diff` to confirm it is only the count. (4) Schema sweep must use plain `스키마 10` / `스키마는 10` too — `\b10\b` misses Korean particles (`10은`) because Hangul is `\w`. (5) Upper-Plan §6 got a dated 「반영」 blockquote (2-L 몫: R-4 · R-8 · R-9 · R-10 · R-11 계열) in the same shape as the 2026-11-09/11 notes; the new-statuses closures had added none. (6) mistakes.md judged not needed: the programmer implemented M-1's text literally (D-2), so the 「misinterpretation」 framing was wrong — the open question (was M-1 reported to the user before implementation?) went to the main session. (7) Stale stamp found outside scope: programmer MEMORY index §7 「stage B … user test NOT run」 — reported, not edited.

- **Closing the last stage of a multi-stage task (2026-11-17, new statuses Plan §14 stage B — task complete):** (1) Two status lines had been missed in earlier stages — the task Research status line still said 「단계 C 구현 중」 and the upper design Plan change history had no stage C row. On the final close, re-read **every** status line and change-history table the task touches, not only the ones this stage names. (2) Write a **task-wide** unobserved table (item · stage · what covers it instead — self-validation / suite / nothing) instead of repeating each stage's list. (3) Count stamps cascade: when the available-skill count changes, the older PROJECT_STATUS rows each carry 「이 작업 기준 — 지금은 N개」 fragments; sweep them with a Python `re` walk (patterns: 「사용 가능 … N」, 「기능이 붙은 것은 …」, 「나머지 …」, 「… 구현 중」). (4) For many exact replacements inside very long Korean lines, a small Python script with `assert s.count(old) == 1` per replacement is safer than many `Edit` calls (fails loudly, same guarantee). (5) Out-of-scope but related rule (Upgrade rule 7 natural regen ↔ amplifier) — left unchanged and reported, not edited (CLAUDE.md rule 6).

- **Writing the next stage's detail and closing the previous stage in one call (2026-11-17, new statuses Plan §6-2 stage B · §13 stage C):** (1) Order matters — the programmer starts from the detail section, so write §6-2 first (anchor `6-2-stage-b-detail`) and only then the results. (2) A third results section went in as H2 §13 with the change history moved 13 → 14; check incoming anchors first (`grep -o 'Plan.md#[^)]*'` — none pointed at the history). (3) Verify every coordinator claim against HEAD before writing it: heal points moved (`ApplyHealToUnit` `target.Heal` 2211, callers 681 · 2995 · 3476), `MistShrineUseCase` has no `SupportSkillEffectSystem` setter yet (a new top-table row), natural regen exists only with Lab regen research ≥ 1 and only for Trans units (`UpgradeGroupHelper.IsTranscendence`), BloomFairy = `TransPlant`, `UnitBuffVfxPresenter` skips `HealOverTime` (286~289). (4) The coordinator assumed a "game-rule checklist" already existed in shared MEMORY — it did not; create it under 「공통 중요 교훈」 and report the difference. (5) Sweep with a Python walk for stale present-tense stamps when a count/schema changes (PROJECT_STATUS 「나머지 9개」 had been stale since the zone task; 「지금 스키마 … 9」 qualifiers; Skills rule 25 stage-A item 「스키마 9 그대로」). (6) The cleanup commit had no hash yet — write 「후속 커밋」 and keep the kept-block list owned by that commit's report.

- **Closing one stage of a multi-stage task while the next stage is being coded (2026-11-16, new statuses `_Tasks/2026-11-16/01_00_support-skill-new-statuses/` Plan §12 stage A · §6-1 stage C):** (1) The user postponed the regression suite to after the next stage — write 「PASS (회귀 스위트 미실행)」 everywhere, never PASS by the 2026-10-27 silence rule, because the suite was explicitly not run. (2) Decisions made as 「메인 세션 추천안으로 진행」 and later reported without objection are 「사용자에게 보고됨 · 이견 없음」, not 「확정」 — rewrite the status stamps (Plan head, S-1 cell, Research) in place with dated fragments. (3) Logs came in two uploads of the same match: the first lacked Host lines because Android Development `Dev.Info` no longer reaches Logcat (main `d02da35`); put each verdict under the upload/role it came from and record the new menu `Hexiege/Logs/Collect Device Logs and Create ZIP` in shared MEMORY. WORKFLOW [6] and PROJECT_STATUS 「로그」 row still name the old menu — reported, not edited. (4) A mid-task coordinator message reordered work (write stage C detail first) — add it as subsection 6-1 with its own anchor instead of renumbering; check coordinator counts against HEAD (schema fixtures were 4, not 3; setup-tool line moved 313 → 334). (5) `grep -rn` silently missed a long Korean line in `GameSystemRules_Skills.md` 19 during a stamp sweep — sweep with a small Python `re` walk instead. (6) Programmer-only kept-block reasons not in the handoff: write 「이유는 프로그래머 보고 — 이 문서는 확인하지 않음」 rather than inventing one.

- **Closing a code task whose own Plan §9 holds the rule list and whose scope grew mid-test (2026-11-11, persistent zones `_Tasks/2026-11-10/16_02_support-skill-persistent-zones/` Plan §11-7~11-9 ↔ upper `_Tasks/2026-11-02/14_25_…/` Plan):** (1) Add an 11-9 "9절 행 → 반영" table so each approved row shows applied / unchanged-with-reason (rule 26 covered by its last sentence; TDD has no skill-service section — say so, don't invent one). (2) A renamed Inspector header (`강화 상태 VFX` → `유닛 상태 VFX`, `SkillDefinition.cs` 142) means renaming the rule-7 row with the old name kept in the dated fragment, plus one-line notes in VFXSFXGuide 12 / VFXSFXList so grep for the old name still lands. (3) A rule-doc status stamp inside a dated fragment (rule 13 「다른 출처 … 아직 정하지 않았다」) is still a status stamp — move the answer into the body and replace the stamp sentence in place with the old text quoted. (4) Do not over-claim in a new rule: freeze's animation stop is not reliable in in-place combat (Z-11) — leave it to rule 13 instead of repeating it. (5) Verify "only a tooltip changed" with `git diff A~1 A -- Scripts Editor | grep -E '^[-+][^-+]' | grep -vE '^[-+]\s*//'`. (6) Sweep stamps: `grep -E "기능이 붙은 것은|나머지 아홉|9 of the 15|now 8|= \*\*8\*\*"` — shared MEMORY ×2, design-lead, programmer dated notes ×2, TDD_Network, Skills intro. (7) ROADMAP had no row for 2-Z; kept-disabled-block follow-ups go to the PROJECT_STATUS limit cell + Task Plan (previous-task convention), not ROADMAP.

- **Closing a "slot ready, no prefab" code task (2026-11-11, support buff skills `_Tasks/2026-11-10/04_20_support-buff-skills-status-vfx/` Plan §11 ↔ upper `_Tasks/2026-11-02/14_25_…/` Plan 2-1 · 3-1 · 3-2 · 4절):** (1) The task Plan had no 「구현 후 규칙」 table but §9 「테스트 통과 뒤 반영할 문서」 — use it as the approved list (Skills 7 · 13 · 25 · natural-language paragraph, VFXSFXGuide, VFXSFXList, upper Plan). (2) Sweep sentences the work **falsified** beyond the brief: VFXSFXGuide 「코드 계약」 10 「즉시 발동은 재생하지 않는다」, PROJECT_STATUS bombardment row 「나머지 13개」, shared MEMORY 「available: Bombardment + EMP」, design-lead MEMORY 「14 of the 15」 (`grep -E "기능이 붙은|나머지 13개|재생 위치 미정|available: Human"`). (3) Check a scale claim against code before writing it: radius-0 instant skills get `ComputeSkillVfxScale` = 1 — I first wrote the opposite and fixed it. (4) A programmer memory note can be wrong about its **own commit** (「ExpectedAvailableCount is still 2」 while `fbd3ab0` set 6) — `git show <commit>:<path> | grep` before trusting a state note. (5) A kept disabled block that a suite check depends on (B-8 `Contains("// if (!p.HasAim)")`) is recorded in Plan · PROJECT_STATUS limit cell · memory, not ROADMAP. (6) User's go-ahead was 「문서 갱신하고 푸시해줘…」 without the word PASS — write PASS as the main-session log verdict + visual and quote the user's words as they are. (7) StatsReference has no skill-value table (EMP 5 s isn't there either) — leave it and report instead of creating a new section. (8) Use the `<a id="11-implementation-and-user-test"></a>` anchor convention so other docs can link the result section.

- **Closing a bug task whose test also unlocked a deferred deletion (2026-11-10, RuneSpire bolt `_Tasks/2026-11-09/19_52_runespire-bolt-death-endpoint/` Plan §12 ↔ old `_Tasks/2026-10-13/13_53_vfx-code-followups/` Plan 13-4):** (1) Verify a "comments only" deletion commit yourself: `git diff HEAD~1 HEAD | grep '^+'` must be empty and every `^-` line a `//` comment (36/36 here). (2) The Plan's ① "what gets disabled" guess was wrong in kind (validator vs two call sites) — record it in 「계획과 달라진 것」. (3) The handoff mixed Host-only `End` values with Client facts; when writing a per-role verdict table, put each figure under the role it was reported for and write 「전달된 판정에 없음」 for the other. (4) A line number the main session quoted (`HitPresentationQueue.cs` 533~534) was from the Research's base commit — re-grep at HEAD (949~950) and cite both. (5) A leftover disabled block outside the agreed list → Task Plan + PROJECT_STATUS limit cell + memory, **not** ROADMAP (uninstructed). (6) Sweep `grep -rnaiE "bolt.{0,60}OPEN"` over `.claude/agent-memory` too — the qa-tester `patterns.md` stamp was outside the brief but inside WORKFLOW [9] (bug fix → qa-tester). (7) Cross-check a logged mm value against the asset (206 = TideSpirit height 0.3433 × 0.6).

- **Closing a code task that grew mid-test (2026-11-10, cannon front arc `_Tasks/2026-11-09/22_19_cannon-tower-front-arc/` Plan §12):** (1) The Plan's "where to put the new UI rule" was undecided («BuildingPanelsUI 또는 Buildings — 반영 때 사용자 확인»); the coordinator's fallback («없으면 BuildingPanelsUI») decided it — record that in the Plan, add a new H2 (「방어탑 패널 UI」, rules from 1) and update the doc header 포함 line + AGENTS / GameSystemRules index rows. (2) Check diagnostic names against the code, not the Plan: planned `[TOWER-RANGE-UI]`/`RadiusMatch` shipped as `[TOWER-RANGE]`/`JudgeRange`+`DisplayRadius`; the planned two-path End line became one `OnGameEnd` subscription. (3) A "report only" item (Q14 `LocalPlayerTeam.Reset`) became an in-task fix after the test logs reproduced it — fix the Q-row/「하지 않는 것」 lines with dated fragments and put the new fact where readers look (TDD 「ViewConverter 시스템」), not in a rule. (4) The user's log archive names differed from the Plan's task name (`vfx-test3/4`) — quote the user and note it at the Plan's closing line. (5) A stale code comment found while reading (`BuildingActionPanelUI.cs` header) is reported, not edited. (6) A programmer memory line («LoadMap 싱글만 ViewConverter.Reset()») was stale since 2026-03 — fixed in place with a dated fragment. (7) ROADMAP row deleted (finished); pointers in the older Task (F-120 cell, Research 15-9 heading and its open-list item) got dated status fragments.

- **Closing a code task with a log-based user verdict and mid-round decisions (2026-11-09, EMP `_Tasks/2026-11-04/03_54_emp-tower-disable/` Plan §11 ↔ upper `_Tasks/2026-11-02/14_25_…/` Plan §6):** (1) The user approved the main session's **log + visual** verdict — map every Plan §5 scenario to its evidence and write 「전달된 판정에 없음」 for scenarios the handoff did not cover (here single EMP, units unaffected, first shot after expiry) instead of folding them into PASS; keep 「이번 회차 미관측」 items outside the PASS. (2) Log receipts (Release tag, archive name, ZIP/manifest SHA prefixes) go into the Task Plan only (WORKFLOW [11] 「완료 반영」 — no copies in Status/History). (3) A new rule for a new concept goes at the end of its section with the next number (Skills 27, Buildings 「방어 타워 시스템」 13); do not invent a letter name («타입 D») the code does not use. (4) The user's asset commit (`665174df`) landed mid-round — always re-run `git log` before citing HEAD and verify asset values/GUIDs against the commit. (5) Two coordinator messages arrived mid-round (user decisions, then "deleted"): while uncommitted, rewrite your own new status wording in place to the latest fact (keep dated fragments only for pre-existing lines). (6) Sweep schema copies again (`grep -E "now 7|스키마[^|]{0,15}\b7\b|6 → 7"` over `.claude/` + Docs): shared MEMORY ×2 stamps fixed, programmer `vfx-presentation.md` / `skill-system.md` dated records got appended notes. (7) ROADMAP untouched — no instructed row, existing 「수치는 임시값」 row still true.

- **Closing a code task whose upper design Plan holds the rule-change list (2026-11-03, support-skill foundation `_Tasks/2026-11-03/05_24_…/` Plan §10 ↔ `_Tasks/2026-11-02/14_25_…/` Plan §6):** (1) Apply only the rule items the code task's own "구현 후 규칙 문서 반영" table names (Skills 7 · 11) plus sentences the implementation **falsified** (Skills 19 placeholder line = upper R-1's fact part, TDD_Network schema value 6 → 7); leave the upper Plan's other R-items untouched and say so in a dated note under its §6 table. (2) Keep a rule **title** that other docs quote by name (「타입 A — 즉발 범위 피해」) and revise only the body. (3) Sweep schema-number copies across `.claude/` too (`grep -E "스키마[^|]{0,15}\b6\b|now 6|5 → 6"`): shared MEMORY "now 6" was a status stamp (fixed), programmer `vfx-presentation.md` "P5 kept 6" was a dated record (note appended). (4) A user's one-line overall test verdict ("특별히 문제없는 것으로 확인했어") → write PASS plus "no per-scenario observations", and keep the Research 「미확인」 list unchanged. (5) The coordinator's "다음 후보(아래)" had no list — use the already-recorded decision (31) instead of inventing one.

- **Applying pre-approved rule drafts at [11] (2026-11-03, tower attack profile task `_Tasks/2026-11-02/15_48_…/` Plan §15):** apply each approved draft (B-1~B-4 · S-1~S-3) verbatim with a dated fragment quoting the old sentence; keep still-true clauses the draft's 「…」 left ambiguous (RuneSpire VFX clause). A dated history paragraph naming a removed field (`_autoTowerProjectiles`) gets an appended move note, not a rewrite. Another Plan's deferred G-items: apply only the part this round makes true (old line number / vanished branch) and say in that Plan which parts remain. A one-time menu deleted before any commit leaves no git trace — record that (`git log --all` empty). Don't put a decided user fact (EagleArcher sound) into ROADMAP unless instructed.

- **New doc `Assets/_Project/Docs/Assets/UnitAttackProfile.md` (2026-11-02, SFX tiering task `_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/`):** source for each unit/tower's visible attack (motion · weapon · material · size basis) and its SFX bundle/tier; no numbers (StatsReference link only); 「미확인」 cells filled only from user answers. Production state lives in VFXSFXList 「유닛 공격 사운드」, rules in Sound rule 13. 2026-11-03 close-out lessons: the coordinator's "fix the old path in docs" had 0 hits (`SfxTiering` grep) — say so instead of inventing edits; a user-deferred field test (big-battle listening) stays unverified everywhere and moves the final-delete step after it; a short editor RuntimeLog (gitignored) can show which decision paths actually ran.

- **A coordinator correction reversed twice in one round (2026-10-28, server-authoritative projectile Plan §12-8, 22nd round):** the brief said "reopen four closed follow-ups"; two mid-task corrections then made one item normal behaviour and finally kept all four closed (the user's 「문제가 있었으면 고쳐야지」 had answered a misleading explanation of the near-target flash). Lessons: (1) while the round is uncommitted, revert your own new wording to the HEAD line instead of stacking dated fragments — restore by reading `git show HEAD:<path>` in Python and replacing the exact lines (no shell redirect into the repo, no `git restore`); confirm with `git diff --stat` that untouched files (ROADMAP) show no diff. (2) Record the misunderstanding briefly in the decision section (quotes in order, who explained what) — it is a fact, not a to-do. (3) Before writing a reopen, check the user quote is actually about those items; ask if unclear. (4) Verify coordinator numbers against assets (32 building radii all 0.35 — `ProjectileConfig.asset`).

- **ROADMAP clean-up and uninstructed rows (2026-10-28, server-authoritative projectile closing, Plan §12-8):** (1) ROADMAP is not a history document (user: 「로드맵은 이력을 적는 문서로 사용하고 있지 않으니 정리하는 게 맞을 것 같아」) — when an item is finished, **delete its row**; do not keep a `✅ 완료` row with stacked dated fragments. Before deleting, confirm the history is in WORK_HISTORY / the Task, then grep for prose that names the row ("C 방식 행", "「결정 필요 · 보안」 행") — an anchor-only link still resolves, so `check_docs.py` will not flag it; append a dated note at each such pointer (here: vfx-code-followups Plan 18-5 / 18-6, projectile Plan 11-7, Research 19-10). Mixed rows that still hold an open boundary (ROADMAP 「별도 미관측」 / 「별도 경계」) are reported, not deleted. (2) Never add a user-uninstructed item (a main-session observation or your own suggestion) to a to-do list — report it only (user: 「이런 걸 지시한 적 없는데?」 about a keystore row). Task-doc incident records of the same fact stay: they are facts, not to-dos. (3) A deleted diagnostic leaves its old file/line citations in Task docs — add a dated "file deleted in <hash>, line numbers are of <old range>" note instead of erasing the format record.

- **Closing a whole multi-stage Task with a last follow-up (2026-10-28, server-authoritative projectile fix C — Plan §12-7 / Research §20-11, HEAD `74fe19be`):** (1) A shared code-property change can falsify the Plan's own "하지 않는 것" line: fix C's `ProjectileLaunchPoint` reorder also moved the flipped-Client start point of five other projectile units — confirm by `grep "_vfxSpawnPoint: {fileID: [1-9]"` over prefabs and record it as a dated note on that line plus a "계획과 달라진 것" bullet. (2) The previous round (19차, `4fb85804`) left no row in Plan §8 change history and did not update shared MEMORY line 12 or programmer §9 ("user check pending") although the Plan said PASS — sweep the history table and every memory stamp each round; back-fill a missing row marked "사후 기록" with its `git show --stat` source. (3) When a user commit on the branch is "in progress" work (SFX `74fe19be`), record only the merge scope the user decided ("브랜치 전체(사용자 SFX 작업 커밋 포함, 사용자 결정)") — never describe or judge that work, and do not touch its files (`.claude/mistakes.md` was in it). (4) In a long ROADMAP status cell, a "**원문:**" label in front of an existing `**…**` span breaks the bold pairing — put the label outside: `원문: **…**`.

- **Closing a migration's cleanup stage (2026-10-27, server-authoritative projectile P5 — Research §20 / Plan §11 · §12, HEAD `e64a77a3`):** (1) Check a plan's "delete in cleanup" table against the code before writing the cleanup plan: Plan 10-9 listed RM-1 (immediate damage), RM-10 (tower instant path) and `PlayTracer` for deletion, but all three are live paths for non-projectile units / RuneSpire / VineTower — only the branch condition was dead. Ask "who else uses the false side?" per call site (Research 20-2 S-table column). (2) Even after that, "unreachable by data" claims need the implementer's re-check: `UnitView` `if (!_hasAttackChargeMarker)` was live, and the self-validation had a 4th source-string gate the research missed — record such corrections as dated notes under the original research rows, not by rewriting them. (3) A switch → classification rename sweeps beyond the rule docs: StatsReference, Matrix 90/117, VFXSFXList status line, VFXSFXGuide, PROJECT_STATUS/ROADMAP/WORK_HISTORY, shared + programmer memory — `grep -rnao "[^.]{0,120}(스위치|R5 임시|주석 처리)[^.]{0,120}"` then filter by unit names. (4) Diagnostic-line format/version changes had no home in LogRules (`grep PROJECTILE` 0) — record them in the Task Research (20-9), the TDD summary and qa-tester patterns. (5) A TDD section must quote the code, not the coordinator's summary: the brief said "3 RPCs" but the transport also has an epoch RPC and a snapshot-request ServerRpc. (6) Changing a TDD's 포함 line → update its one-line AGENTS.md row too (WORKFLOW [11] 의미 검토).

- **Closing a presentation Task with a mid-round verdict rule change (2026-10-27, `_Tasks/2026-10-26/18_34_status-effect-width-fit/` Research §13 / Plan §10-10, HEAD `0a47f37f`):** (1) User rule 2026-10-27: the regression suite is PASS unless the user reports a failure — written into WORKFLOW 「[6] 사용자 테스트」 with the verbatim quote; record every such PASS with "no result file (Console only), not agent-observed" and apply it to that axis only. (2) Sweeping old "회귀 스위트 미보고 — PASS 아님" stamps: re-label only items whose sole blocker was the suite; stage D/D-2 (U-20 row still "결정 대기" in the server-projectile Plan, late-join unobserved) and the 2026-10-19 charge-unit task (no log verification, Client charge skip unverified) stay — listed for the user, not flipped. Grep with `grep -rnaE "(회귀|스위트|suite)[^|]{0,60}(미보고|보고되지 않|not reported|unreported)"`; a narrower pattern missed half. (3) "main fast-forwarded" from the main session meant `origin/main`; the local `main` ref here was an older ancestor (`f14fe56f`) — say which ref. (4) Confirm "4 files changed on both sides" with `comm -12` of `git diff --name-only <merge-base> <parent>` per parent, plus a conflict-marker grep. (5) Map log `FitScale=` values to unit types through the `UnitEffectConfig.asset` heights (0.53 is ambiguous: BearGuard/CannonCart). (6) Deferred "update later" tables in a Plan get a dated "반영 완료 → 10-10" fragment, not deletion.

- **Closing a multi-stage cycle across standing docs (2026-10-26, server-authoritative projectile stages A~D-2, HEAD `42134e31`):** (1) PROJECT_STATUS/ROADMAP were current, but the per-unit lines still said "단계 D 구현 진행 중": `StatsReference.md` 49/50, `UnitCombatAssetMatrix.md` Inferno/Fox rows (third column still "TimerImpact" while the Tank/Stream rows read "**서버 투사체**(단계 … — 종전 TimerImpact)"), `VFXSFXList.md` 10. Sweep `grep -rna` for the stage's old stamp across `Docs/` (excluding `_Tasks`/`_Logs`) after every stage, not just the files the coordinator names. (2) New partials of an existing validation class (`RunUnitActionSelfValidation.ServerProjectiles/ProjectileDeathHold.cs`) falsify the internal-dependency sentence under the WORKFLOW [5-2] table — check `git log --diff-filter=A` on `Assets/Editor` per cycle. (3) A "number vs death presentation" lead resolved in a later stage: cite the exact Research figure (16-4 `foxPrimary` projectileKeyed 126 · immediate 0) and say when a later section has no such figure. (4) The same option letter can mean different things in one Task (16-9 (a) = "A안" in the main session ≠ 13-7 A안) — always name the section. (5) Old Task status stamps found stale by `git show` (log ZIP Plan §8 "미커밋" though `c3218c85`/`fd4c04cb` are committed) are reported, not edited, unless the user asks. Other agents' memory stamps (logging.md "default constant", charge-unit known limits) were fixed in place under explicit user approval.

- **Closing that tool's pre-run stamp while a newer change is still unrun (2026-10-21, same Task Plan §4-2/§8, LogRules block):** Split the head stamp into what ran (menu/window, 3 ZIPs, download match) and what did not (the KST change, uncommitted). Record a user decision reversal as a new §4-2 "before/after" table and append a dated pointer to the original §4-1 sentence instead of rewriting it. A default-value change can leave a residual mismatch elsewhere (raw log date folders still use PC-local `DateTime.Now` in `FileSink.cs` 129 / `LogcatCapture.cs`) — state it as a 🔴 remaining gap. Other agents' memory with the stale claim (game-programmer `logging.md` "default constant") is reported, not edited.

- **Documenting a tool before it exists (2026-10-20, `_Tasks/2026-10-20/12_02_log-archive-zip-tool/`, LogRules 「원시 테스트 로그 공유·보관」 + WORKFLOW [5-2]):** (1) A standing-doc usage block for code still being written gets a status stamp at its head ("구현·메뉴 실행 확인 전", pointing to the Task Plan's execution table) so the procedure is not read as verified; list that stamp in the Plan as a "fix after test" spot. (2) Adding a row to the [5-2] tool table also falsifies the purpose enumeration in the sentence above it — fix both. (3) A narrow `.gitignore` exception that touches folder metadata collides with LogRules' "folder metadata stays in Git" clause — write it as a path-limited exception in the same section, never edit the general clause. (4) Check whether dedup "against existing manifests" can see earlier archives: the 2026-10-12 legacy manifest lives outside the new `_zip/` folder (made by `Tools/archive_runtime_logs.py` into `Temp/log-archive/`, schema `entries[].path/sha256`), so first runs re-include archived logs — raise as a user question, do not pick. Also compare the new target list with the legacy tool's 5 basenames.

- **Writing a decision-pending Research/Plan pair from a programmer report (2026-10-19, `_Tasks/2026-10-19/13_30_server-authoritative-projectile/`):** (1) When two older Tasks reuse the same item labels (charge-task R-1~R-4 vs vfx-followups R-1/R-3/R-4, plus "R5" = a rework round name), give the new removal items a fresh prefix (`RM-`) and always cite old labels with the source Task. (2) Grep the rule docs for every sentence the change falsifies, not only the report's list: Units 419 (Mushroom "replaces rule 20" blockquote) and rule 17's charge-contract bullet "no projectile if cancelled before fire" were missing from the report. (3) A "user decision" relayed by the main session that no doc records yet (charge-task comment cleanup after C) is tagged [전달 — 메인 세션] and contrasted with the older Task's current line (Plan 9-1 "미실행 — 사용자 지시 없었다"), without editing that Task. (4) Re-sampling caught small citation drifts (schema constant read at `NetworkGameFlow.cs` 83, not 82; R5 methods at 600/621/653/669) — note them inline.

- **Recording user decisions into that decision-pending Plan (2026-10-20, same Task, HEAD `a11b5381`):** (1) Keep the Q-table verbatim and add a separate decision table with a "maps to which option" column; where the decision wording does not pin an option (Homing fixed vs re-computed flight time, Mushroom lock moment), mark [추정] and open a numbered confirmation item (U-n) instead of choosing. (2) When the main session says "the exact boundary needs confirming", lay the boundary out as a situation table and star the rows the wording cannot decide. (3) Replace the "revision direction" table with an "approval-pending amendment" table that quotes each current sentence verbatim (rule-doc bodies untouched); point the superseded draft to its commit (`e5958406`). (4) A user asset commit can falsify docs outside the task's list: removing EagleArcher Attack2 from the controller made `StatsReference.md` 87/118 and `UnitCombatAssetMatrix.md` 133 stale — grep the asset name across docs and report, do not fix without instruction. Also grep sibling rules the decision touches (rule 39 was missing from the main's 38/40 list).

- **Syncing docs after an asset deletion commit (2026-10-19, `344dfa42`, 11 unreferenced VFX assets):** `grep -rn` without `-a` silently skipped matching lines in `VFXSFXList.md` (only line 35 of 35/46/52 showed) — use `grep -rna` for doc sweeps. Fix only current-state lines in place with the commit hash (VFXSFXList, agent-memory status stamp); History/_Tasks/_Logs/mistakes and shared MEMORY past entries stay. A chore deletion with no Task gets no WORK_HISTORY milestone row.

- **Post-test round for a presentation task with visual-only acceptance (2026-10-19, `_Tasks/2026-10-19/11_09_charge-unit-launch-timing/` Research §9 / Plan §9):** (1) A one-line user verdict ("VFX 정상") does not cover the Plan's per-item tests — add a result table with rows for log verification ("없음" + why: `git check-ignore -v` showed `.gitignore` 814 hides the RuntimeLog body), regression suite ("미보고", never PASS — *superseded 2026-10-27: now PASS unless the user reports a failure, with a "no result file" note; see the first entry*) and "which S-/M- items it covers: unconfirmed". (2) Revising a rule paragraph: replace the current text, keep the old name inside the dated 개정 fragment (so a grep for the old label still lands), and when no History fence holds the *current condensed* sentence, preserve it verbatim in a ````markdown fence in the Task Plan and link both that and the older History anchor. (3) Grep the **claim** being retired, not just the lines the coordinator named: `StatsReference.md` 100 repeated "source VFX/SFX" outside the instructed 49/71/83 lines — fixed and reported. (4) To name the layer that uses a material GUID in a prefab, resolve the renderer's `m_GameObject` fileID to its `--- !u!1 &<id>` block's `m_Name`; the nearest `m_Name` line is often a different object. (5) Status stamps inside an older Task (`(기록만, 미착수)` in a heading, a table header 「모두 제안, 미착수」) are fixed in place with a dated fragment, while the old proposal cells stay.

- **Writing a Plan from a Research after user decisions (2026-10-19, `_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Plan.md`):** Record the decisions in the Research as a dated block under the original question table (never rewrite the table), and fix the Research header status stamp in place. Before writing a "consume vs check-only" plan item, open every helper called on that path: here `TryAcquirePresentationShadowMarkerScope` silently consumed a *second* lease (impact lease) that the Research did not mention — flag such finds as "Plan 작성 중 추가 확인" in the removal table and the change-history row. Also check whether the needed read-only getters already exist before planning a new API (source lease had them; impact lease did not). When a user overrides the main session's recommendation (D3 YAML by programmer), say so explicitly and move the risk into the Plan's risk table.

- **Turning a programmer read-only report into a Research (2026-10-19, `_Tasks/2026-10-19/11_09_charge-unit-launch-timing/Research.md`):** Put the user-decision items (D1~D3, with the main session's recommendation) right after the plain-language intro; tag every value [확인] only for the lines you re-sampled, everything else [전달]/[추정]/[미확인]. Sampling found a mislabeled citation: `UnitAttackShadowProfileResolver.cs` 22~27 is `CanUseNativeAttackPhase`, not the Unresolved→LegacyFallback mapping (that is 64·66) — note such corrections inline instead of silently swapping. Do not create the `.meta` (Unity makes it), and leave the older Task's section (15-6 / Plan 18-6) untouched; link to it.

- **Recording a new user standard as a deferred follow-up (2026-10-19, charge-unit fire timing → vfx-code-followups Research §15-6 / Plan §18-6):** Before writing a user-decided behaviour standard, grep the rule docs for the exact event/contract names (`OnAttackCharge`): Units rule 17 「FoxMagician typed marker 계약」 says the OnAttackHit callback plays no VFX, which conflicts with "Fox fires the projectile at OnAttackHit" — record it as a 🔴 notify-before-change item, do not edit the rule. Also check that adding an animation event cannot shift damage timing (`UnitFactory` extracts only `OnAttackHit`) and which self-validations count events by name versus total `events.Length`.

- **Recording user-made asset work inside an existing Task (2026-10-19, QuakeSpirit VFX → vfx-code-followups Research §13 / Plan §16):** (1) A coordinator's "the earlier plan listed it" can be wrong — grep the Task first; here Quake appeared 0 times, so the section says so instead of pretending to close a plan item. (2) On a branch with merges, `git diff A^..B` drags in the whole merge; build the [12] file list from `git show --name-status` of each relevant commit, and list incidental co-committed files (fonts, ProjectSettings, log metas) separately as "not reviewed". Intermediate non-listed commits can hold related assets (`575eee3f` added `vfx_cannon_impact.prefab`). (3) "Which iteration materials are still used" = GUID search over prefab/mat/asset/unity; a "dust" material dropped from the dust layer (`Mat_VFX_QuakeDustGrain`) was still used by two other layers, so "replaced in layer X" does not mean "unused". (4) Re-read particle values from the prefab YAML (`scalingMode` 0 = Hierarchy, renderMode 1 Stretch / 2 HorizontalBillboard) and tag each value [직접]/[전달]; image measurements you cannot redo (no PIL here) stay [전달]. (5) Newest WORK_HISTORY rows link straight to a Task anchor (`<path#anchor>`); add an explicit `<a id>` before the new heading so the link is stable.

- **Merging a branch into the role-restructured main (2026-10-19, vfx-code-followups ← `0978d908`):** Since `0a676aca`, main keeps current state in the source docs and moves dated originals into `History/ImplementationVerificationHistory.md` as **SHA256-hashed ````markdown fences**. Resolve each conflict by diffing `:1:` vs `:2:` (what the branch really changed) and `:1:` vs `:3:` (what main moved): (1) take main's structure; (2) branch facts that update a *current* line → fix main's current sentence in place with a dated fragment (Matrix 「시각 확인 후보」, VFXSFXList rows, Units 34, Buildings 12 pointer); (3) branch edits to text main moved into a fence → a `**[🔴 date 병합 정정 — 위 fence 원문은 그대로 보존]**` note *after* the fence, never inside it (hash); (4) branch-only rows go into main's new table shape (ROADMAP 4-col → 3-col 「전투·유닛 후속」, STATUS new row); (5) branch-written WORK_HISTORY rows are kept byte-identical (their milestone anchor hashes the History original row, not the short row). `_baseline.json`: take `:3:` verbatim, then `--update-baseline` after everything else.

- **Post-test record with an OPEN defect and checkout lag (2026-10-15, vfx-code-followups — Research §10, Plan §13):** (1) When the user reports re-measured/tuned values, check whether the pushed commit actually contains them (`git log -- <asset>` + read the value); here `UnitEffectConfig.asset` still held the inflated table and the presets had no commits — write "not in this checkout, looks like uncommitted local work" and never copy numbers you cannot see. *(Same day the user pushed them as `91371e55`; a commit not yet in the work tree can still be read with `git show <hash>:<path>` — check that first, then correct every place the "missing" claim was copied to: Research, Plan, VFXSFXList, PROJECT_STATUS, history row (correction placed outside the hashed row), shared MEMORY.)* (1b) Re-read the call chain before handing a line number over: the coordinator's "dead-at-begin = `TowerBolt.cs` ~76" was the mid-flight check; the real gate was `HitPresentationQueue.cs` 278, and following it exposed a second fact (chest height falls back to 0.6 m because `Data` is null). (2) Record an open defect as three separate blocks: code facts with file:line (re-read), the hypothesis labelled **unverified**, and next steps marked "proposal — not executed"; if a proposed fix would change a rule sentence, name that sentence and say "user approval before the rule change". (3) No Testcase.md → say so in Research and Plan ([8] N/A), do not create one. (4) WORK_HISTORY milestone = one short row + full original under `History/ImplementationVerificationHistory.md` 「마일스톤 상세 원문」, anchor `milestone-<first 16 hex of SHA256 of the row line incl. newline>` — hash the line **as inserted** (I hashed a draft first; the later-added links changed the hash). (5) Status stamps fixed in place this round: Buildings rule 12 status line, VFXSFXList header/status rows, Matrix "남은 시각 확인 후보", Units rule 34 Bloom block (dated fragment only — its other OPEN axes stay).

- **Converging older list Plans after later work touched the same table (2026-10-13, VFXSFXList heal/Mushroom plans):** Re-run each old Plan's own check table, keep the list in its *current* truth (later approved rows such as Inferno burn stay; row counts follow the latest plan that foresaw them), and record every expectation-vs-reality difference in a dated top note of the old Plan instead of bending the list to stale expectations. Verify "connected" by the two-hop GUID chain prefab→EffectPreset→config asset, not by prefab existence. Handed-over per-unit figures can carry swapped labels (Tank/CannonCart) — always key them by the enum value in the asset.

- **Private archive receipt boundary:** Keep source-of-truth policy in LogRules §1.10 and operational names/hashes/gates in the current archive Task. [doc-conventions.md](doc-conventions.md#normative-history-separation-and-archive-custody) distinguishes verified custody/index state from commit/main publication and immutable initial manifests.

- **Delivery versus pending recovery:** A successful full-key receive/text join can pass that match's scoped delivery while a zero-pending natural recovery branch stays unexecuted/OPEN. Keep anomaly recovery and normal teardown separate; current wave Research owns the figures. Durable boundary: [doc-conventions.md](doc-conventions.md#preventive-exception-isolation-and-staged-validation-evidence).

- **Normative/history custody:** [doc-conventions.md](doc-conventions.md#normative-history-separation-and-archive-custody) records immutable block comparison and policy-versus-execution boundaries. Live authority: `Assets/_Project/Docs/LogRules.md`; dated originals: `Assets/_Project/Docs/LogHistory.md`.

- **Wave saved-match precision:** Exact keyed rounded log fields are not binary/full-snapshot/replica-HP equality; equal totals are not key-set equality. Server HP completion, Client clock drops and native injection/natural runtime recovery remain independent. Current21_50 Research23_16 is the numeric/raw source; durable guidance: [doc-conventions.md](doc-conventions.md#preventive-exception-isolation-and-staged-validation-evidence). No whole-wave PASS or log-policy change.

- **Wave native/build-attempt handoff:** Latest actual Main native PASS and one build click supersede prior pending stages, not runtime/visual acceptance or build completion. Preserve Release NOT RUN/blocked CLR and warnings50 as distinct axes. Current exact times and Editor.log anchor live in the21_50 wave Research; durable guidance: [doc-conventions.md](doc-conventions.md#preventive-exception-isolation-and-staged-validation-evidence). No completion monitoring or log-policy edits.

- **Preventive isolation / staged validation:** Applied source and independent hashes plus actual static checks do not prove prepared fixture execution or runtime closure. Preserve prior acceptance, USER STOP/later retry authorization, and explicit Release/blocked-CLR/native/build boundaries. Durable guidance: [doc-conventions.md](doc-conventions.md#preventive-exception-isolation-and-staged-validation-evidence); complete manifest: `Assets/_Project/Docs/_Tasks/2026-10-11/21_50_wave-contact-authority-isolation/Research.md`. No log archival/policy change.

- **Timed-recipient versus keyed delivery evidence:** Preserve recorded End, dt/exhaustion stop, natural Drain/Return and forced Teardown as separate axes. A closed post-GameEnd snapshot Skip is not an ordinary missing attack, and LateResultNoFlight with ImpactPlay is not lost impact. Death Drop/NotStarted Unknown is not cast/heal-loss proof. Explicit payload comparisons apply only to their keyed population; first-positive HP aggregates are not total healing or all Client HP. Latest numeric handoff: `Assets/_Project/Docs/WORK_HISTORY.md`, “2026-10-11 20_28”; visual acceptance and overall diagnostic verdict remain separate.

- **Final audited roster evidence (2026-10-11):** The programmer/Main handoff resolves the implementation hold: five prior corrections confirmed; EagleArcher existing hookup/testing confirmed, latest dedicated attack correction/Supported promotion not confirmed. LittleKnight common-task evidence counts as actual work without a dedicated Task. Keep historical implementation evidence separate from saved presence and human acceptance; no automatic retest/global promotion. Six-row source and Task anchors: `Assets/_Project/Docs/Assets/UnitCombatAssetMatrix.md`, “6종 실제 구현 감사 최종 근거”.

- **Acceptance is not implementation verification (earlier audit-hold stage; superseded above):** Explicit human test completion can correct a roster immediately, while final source/config/clip implementation verdict remains pending a separate read-only programmer audit. Keep that hold explicit in current status; do not manufacture implementation completion from acceptance.


- **Individual acceptance versus migration backlog (2026-10-11):** Do not classify tested units as untested from stale MigrationRequired/conditional rows. Compare explicit human acceptance and latest connection handoffs first; keep new-VFX visual checks, restoration regressions, shared issues and global migration separate. The six-unit acceptance and retracted LittleKnight recommendation are indexed by `Assets/_Project/Docs/Assets/UnitCombatAssetMatrix.md`, “현행 개별 테스트·후속 목록”; incident: `.claude/mistakes.md`. Preserve old evidence without claiming precision or all-25 closure.


- **Shadow diagnostic scope versus presentation evidence (2026-10-11):** An invalid legacy attacker/default key can fail the overall Shadow aggregate while the independent ResultPresentation axis has zero failures. Do not infer gameplay HP/text/VFX malfunction, a specific originating unit, exact payload equality from count agreement, or prior-expiry resolution from a clean role-reversed match. Stage/peer duplicates are not independent damage errors; suppressedNormal is not Expired. Current handoff and raw/source anchors: `Assets/_Project/Docs/_Tasks/2026-10-08/10_55_assault-attack-timing-correction/Research.md`, “2026-10-11 19_07”. Preserve old history and keep scope/aggregation review proposal-only OPEN.

- **Source-freeze handoff:** Preserve complete path/hash inventory and static artefact limitations in the current Task; prepared menu fixtures are not native PASS and incomplete capacity/mode/deadline/forced/wire assertions remain OPEN. Current evidence: `Assets/_Project/Docs/Assets/VFXSFXList.md`, “2026-10-10 현재 source freeze — 정적/native/수용 경계”; durable guidance: [doc-conventions.md](doc-conventions.md#recipient-effect-lifecycle-and-frozen-task-history-2026-10-09). Main hash-match is a separate evidence axis from particle/visual acceptance.

- **Scoped Task override / approval-stage synchronization:** The 2026-10-10 user approval lifts the prior freeze only for Mushroom and the new Inferno/tower Task. Approval/dispatched implementation is not verified source completion, native gate or runtime acceptance. Current specifications live in `Assets/_Project/Docs/Assets/VFXSFXList.md`; durable guidance: [doc-conventions.md](doc-conventions.md#recipient-effect-lifecycle-and-frozen-task-history-2026-10-09). The older freeze entry below is dated history, not the current scope.

- **Recipient-effect evidence / frozen Task override:** For this follow-up, old Task files remain immutable and no new Task is created. Keep the live evidence in important documents with one detailed inventory/count source, separating prefab existence, binding, native automation, observed playback, natural drain, forced teardown and visual acceptance. See [doc-conventions.md](doc-conventions.md#recipient-effect-lifecycle-and-frozen-task-history-2026-10-09); existing memory/history is preserved.

## Common recovery analysis pointer (2026-10-02)

- **Latest tested match (2026-10-03):**23_45 Research/Plan §9 separates415 complete launch/VFX and this-match movement acceptance from Clienttext319/320 clock defect with HP intact. Preserve old history; no overallPASS/universal fix/C3 promotion. Earlier runtime-pending prose is dated history; user-built artifact does not retroactively prove observed Codex build completion.

- **2026-10-03 current integration boundary:**23_45 Research/Plan records implementation/static errors0, changed Unity menus PASS00:19:46/00:20:28, Console compile warnings20/post-validation total25 and attempted JDK preflight, not build completion or runtime fix PASS. Earlier proposal/GUI-pending notes are history. Full code/meta/document inventory is in Research; preserve permanent notify-before-rule-change preference.

- **Permanent user preference:** Read full relevant rules before proposing changes; other units retain existing contracts. Inform the user of rule problems/conflicts BEFORE changing them, and never generalize a narrow safety exception. The23_45 Torrent policy approval supersedes the earlier proposal boundary as design only, not implementation/PASS.

- Existing common recovery Research/Plan latest17_05 analysis separates complete emitted dumps from absent fallback/later-capture evidence, shared-code findings from non-Torrent runtime proof, and launch-aim proposals from approved permanent rules. Preserve prior match/build history and wave-calibration verdicts; see `Assets/_Project/Docs/_Tasks/2026-10-02/15_25_common-post-combat-recovery-diagnosis/{Research,Plan}.md`.

## 2026-09-30 LionKnight evidence boundary

- Current user verdict supersedes the historical FAIL/OPEN instruction below: the later `a8134504…c3aacb5b` focused LionKnight 0:18/1:13 test is **PASS/CLOSED** after visual acceptance and zero C3 failure in that match. Keep the first match's seven Client `Expired` as a **separate unresolved C3 defect**, tracked by `12_37_attack-presentation-expiry-diagnosis`; only diagnostics were added, so root cause and fix remain unproved. Preserve prior evidence as dated history; do not erase it or mark full migration/formal CrossAudit complete.
- Historical first-match instruction: the asset-matrix row was corrected from stale 0.22/1.08s to saved 0.6/1.4333333s, with `MigrationRequired` retained; at that point the task was FAIL/OPEN. Host C2/C3 224/0 and Client C2 224 accepted/0 rejected did not override Client C3 7 Expired, ready/released 217/224. Client required visuals 192/192 described the ready subset, not all accepted results. The current focused task verdict is the later PASS/CLOSED noted above.
- The first Expired attacker instance maps to LionKnight unitId 2; the remaining six failures are not all proven LionKnight. User visual acceptance under severe lag cannot certify exact contact, and logs have no FPS/frame-time to establish cause. Local ROOT PASS is not formal CrossAudit. Preserve the pre-implementation Research/Plan and dated prior-status prose as history; append the outcome and keep full migration open. Source: `Assets/_Project/Docs/_Tasks/2026-09-30/01_21_lionknight-attack-timing-correction/{Research,Plan}.md`.
- Follow-up `a8134504…c3aacb5b` is a separate Editor Host/Android Client 2/25 match (LionKnight 8, LittleKnight 22). Both C3 runs had 226 schedules, 216 results/ready, zero pending/failures, 216/216 bundles released and 188/188 required visuals; Client accepted 216/0 rejected and its expiry diagnostic recorded 216 arrivals, overflow/pending 0, no Expired. Both local ROOT runs passed. Only diagnostic instrumentation changed, and no expiry recurred, so there is no failure detail to determine the prior cause. The user's earlier severe lag was not assessed in this run. Keep the earlier 7 Expired as separate C3 defect OPEN; do not turn this clean match or visual acceptance into proof of a fix, exact contact timing, formal CrossAudit, or full migration. Source: `Assets/_Project/Docs/_Tasks/2026-09-30/12_37_attack-presentation-expiry-diagnosis/{Research,Plan}.md`.

## 2026-09-22 InfernoSpirit current documentation state

- The historical 0.50s marker / 1.15s config mismatch is resolved; current production marker/config is 0.50/0.50. Past history entries remain unchanged, while active status and the asset matrix must use the current values.
- Focused movement, attack orientation, VFX placement, and Stop-before-marker source VFX preservation are PASS/CLOSED after user visual confirmation and Host/Client actual starts 64/64.
- Keep `LegacyFallback` migration and full 25-unit role-swap/rollback as open P0 scope; never turn this focused closure into ActionSequence completion.

## 2026-09-14 QuakeSpirit automatic-gate documentation boundary

- Current facts supersede stale live-status prose: production marker and runtime config are both 1.667s, Quake is Supported/MeleeContact/Impact1/secondary, and the partition is 16/8/1. Preserve dated old placeholder/missing-marker records as history rather than rewriting them as if they were never true.
- The exact second menu path is `Hexiege → Combat → Diagnostics → Self Validate Unit Root Pose Cross Audit`; omitting `Combat` is a documentation defect.
- Both Unity menus are automatic code gates with errors 0. Android only reached the build-start screen around 01:20, so status is CONDITIONAL PASS/OPEN until user device evidence.
- The durable regression contract is production prefab/controller/exact Attack state clip/marker/config read together and fail-closed before Supported promotion; resolver/fixture-only evidence is insufficient.

## 2026-09-14 RhinoBreaker conditional-pass documentation boundary

- Record Blue/Red Rhino unit attacks, the Blue Rhino building attack, Host/Client 724-result convergence, and 692/692 required presentation as focused PASS evidence.
- Keep the task CONDITIONAL PASS/OPEN because user-observed contact timing and one individual post-death target transition were not explicitly reported. Do not close it or expand it to all 25 units, complete role-swap, Legacy rollback, or ActionSequence completion.
- UnitView delay 107/107 completion and root-pose maxUnits=64 are separate limitations/observations, not Rhino marker failures.
- The latest run used the old APK. Document U+27F3 as pre-build evidence and defer validation of the plain `새로고침` source change to the next integrated build.
- Roadmap wording keeps Rhino final confirmation plus unit-by-unit continuation; the next unit remains unselected until user approval, while full roster/role-swap/rollback stays the final integrated gate.

## 2026-09-13 Attack-entry seam focused PASS documentation verdict

- The prior failure and corrected match intentionally used the same 9/25-unit scope. Do not describe 9/25 as incomplete for this Task; retain full roster, role-swap, and Legacy rollback as a separate P0 integrated regression.
- Preserve historical FAIL text and append a correction. Current-state documents may mark the typed target payload seam PASS/CLOSED, but must not expand that verdict to full ActionSequence completion or Legacy removal.
- Core before/after evidence is handoff 87→0, accepted shadow commits for the six previously failing melee types, C2 2,703/0, C3 2,410/2,410, spatial mismatch 0, and stationary-Walk/ignored/error/drop 0. Two deferred target changes are expected holds.
- Use “full 25-unit + Host/Client role-swap + Legacy rollback integrated regression” consistently for the next P0.

## 2026-08-24 B3 역할교대 FAIL 문서 판정
- self-validation/계측 완전성 PASS와 실기 전체 판정을 분리한다. MOVE terminal FAIL 세션의 read-only 회전 대조는 원인 분리 근거이지 공식 RootCrossAudit 판정이 아니다.
- 현행 수치: Android Host endpoint/evidence 54/54, Editor Client 53/53, overlap 48, 같은 revision 회전 잔차 7(`0.11~0.15°`), Unit 30 adapter failure 6·repeated recoverable 1.
- 다음 문서 갱신은 Unit 30 교정과 새 역할교대 공식 CrossAudit 뒤에 수행하며, 그 전 B3는 FAIL/OPEN으로 유지한다.
## Topic files (index — an unlinked topic file does not exist)

| Topic | What is in it |
|---|---|
| [doc-conventions.md](doc-conventions.md) | ① Citing rule numbers in the two docs whose numbering restarts per section (`GameSystemRules_Buildings.md` · `GameSystemRules_UI.md`) + the repeated misreading of a two-section line ② Which document carries implementation status — `GameDesignDocument.md` is a **design** document, and the `밸런싱 미확정`(design) vs `✅ 구현 완료`(implementation) split, with the standard replacement block ③ What `check_docs.py` accepts as a rule definition (`**규칙 N. 제목**` bold only, never `## 규칙 N.`), the one-H2-per-document rule that keeps `per_section` off, and the `규칙 11-1` regex case ④ How to restructure a rule document into chapters without touching rule numbers (H3 chapters inside the one H2, reorder freely, never split a rule, moved content takes the receiving document's next number, copy-verify-then-delete), which change-history tables are descending vs ascending, and how to word a deprecation note so the "grep must return 1 hit" check can still pass ⑤ Why replacing a structure leaves self-contradicting sentences behind — grep for the *claim* the old structure made rather than its name, `check_docs.py` is blind to this class, how to word the substitution as an explicit spec, and why a stale count in a tool description gets deleted rather than corrected ⑥ Terminology unification — removing the banned word is only half of "done" (the other half is using an official name *verbatim*, which grep cannot check), auditing an index document for summaries that silently narrow the rule they point at, count copies in index bullets, marking an API that a design contract will replace later **without** pre-applying the rename **and (2026-09-03) actually cashing that marker in once the code moved** — why the same rule produces the opposite action, why the marker note itself must be updated or it becomes the misinformation it prevented, that one marker can cover sites which do **not** move together (one file ended up with a converted and an unconverted site), that a surviving marker's stated *reason* goes stale before its conclusion does, and that the enclosing heading is part of the marker — the procedure for renaming a state so it stops colliding with a tile state, and which bare enum members are convention rather than leftovers ⑦ Closing a half-rename in the second document's own vocabulary (plain language + one pointer line, never the identifier), why a count copy survives in a second section of the same index document, and the recurring prefix-scan classifications (archetype short names / parallel definition lists / pathfinding prose) ⑧ Pinning "undecided" into a document — the project's existing `⚠️ **… 미정 — 구현 시 확정한다.**` marker form, marker in the owning doc only + a pointer line elsewhere, and never filling the slot while marking it; **`.claude/mistakes.md` is inside the checker's scan set** (and quoting a bad citation as an example trips `[4]` a second time); what `check_docs.py` cannot see (intra-document citations, TDD/GDD as rule sources, a wrong-but-existing rule number); the method and the two-plus-one classes for auditing the index for summaries that narrow — or overstate — the rule they point at; and how to close a deferred item when the handed-over rationale fails measurement ⑨ Actually repairing those index summaries — the one correct repair per class (narrowing / value copy / overstatement / whole block missing) and the reusable pointer wording, why a pre-existing number in a bullet you are widening is not automatically a copy to delete (check the source's own "undecided" list first), the index's **two** reachability paths so a repaired summary can still leave the file-list row unreached, the five regex traps in `check_docs.py` reference parsing that pass or fail silently, and how to fix a wrong pointer inside a change-history row without creating a new entry ⑩ Auditing the index's **other** path — the file-list table: the H2-list 1:1 method that makes it decidable, why H2 granularity also settles what counts as an omission, the rows that are singly-reachable (no section summary of their own), the one-trailing-pointer form for deleting a count from a one-line row, why a number inside a cited section title is a name rather than a copy, and the two cases where you must measure the sibling path before editing (a count the summary repair deliberately kept / two paths that omit the same thing) ⑪ Writing a `_Tasks/` Research document — why `check_docs.py` says nothing about the file you just wrote (`_Tasks/`·`_Logs/` are outside its scan set) and how to word that in the report, why every cited code line number must be re-read after drafting (6 were off in one round) and when to cite a range vs a single line, how to judge whether two handed-over coordinate notations mean the same thing (convert with the project's own function; a figure can be right and still not mean what the sender thought) plus proving a `.asset` value is the live one by its GUID in the `.unity`, and the five-row symmetric table shape for presenting options without concluding ⑫ Recording the *results* of a multi-stage Plan — the `§9 실행 기록` row-plus-detail-section shape and why the table keeps the plan's letter order even when execution swapped two stages, the four-part note that marks a superseded design without deleting the plan text (and why the knock-on description goes in the note rather than being edited), why **「도달 불가」 is a different verdict from 「미검증」** and the three places it must be pinned, how to tell a stage-scoped count from a wrong figure before "correcting" it, what each of the three status documents does when a phase is *partly* done (narrow the roadmap row, never take it down) plus checking the *later* phase's row for items this phase absorbed, where the deferred-item list belongs, and the three role-dependent repairs for a stale description — including the row that is not stale and takes a pointer with **no count copied into it** ⑬ Closing a phase that the *same day's* records call unfinished — the four documents take four different repairs (fill the `⏳` row / swap the heading and strike the "unfinished" caveat *and* the `현재 단계:` sentence / **take the roadmap row down** per that document's own rule / new history row + a marker appended to the old row's title), 🔴 **re-home whatever the deleted roadmap row was the only pin for (「도달 불가」, the deferred-item pointer) before deleting it**, how to split a 「부분 실기 검증」 verdict so both halves stay visible in the status cell itself, how to retract a paragraph of an already-pushed commit message (put it where a reader of that commit lands — the Plan stage detail and the history row that name the hash — with *why* it was wrong plus a residual-risk note whose general-knowledge parts are labelled as unmeasured), and recording an unexamined observation as 「배제된 경로 + 정체 미확인」 which then earns a roadmap row rather than only a caveat ⑭ A Research document whose value is **measurement** — decoding a binary asset with the codec's own field order so an `offset == length` assertion upgrades a file size into a size *formula*, why a configured transport limit is not an effective limit, recomputing (never quoting) an existing design document's arithmetic and reporting **which conclusion survives** the corrected number, presenting an undecided-item count as 「N건 + 조건부 M건」 paired with whether existing UI assets can even express each answer, splitting a handed-over 「어느 문서에도 없다」 claim in half by re-grepping it, and answering 「what is scene-bound?」 from `.unity` files (`NetworkObject` counts, script GUID from the `.meta`) plus a lifetime classification of the whole folder ⑮ Replacing a 「미검증」 claim when the run came back **partial** — the ✅/⚠️ boundary sentence is the artifact (negation first, structural impossibility is not a missed test, never upgrade an eyeball check into a comparison, quote the user's own downgrade), one document owns it and the rest point at it; the four role-decided repairs extended to a *partial* resolution (heading marker / struck 과대표기 item reading 「부분 해소」 / roadmap row of the **next** phase narrowed to what verification now remains / new history row plus title markers); a 「correct behaviour that looks like a bug」 recorded exactly like 「도달 불가」 and linked to the finding it shares a cause with; 🔴 why a side finding the user neither included nor excluded gets a fact paragraph but **no roadmap row** (a row is itself a scoping decision) and must be paired with the rule it leaves unmet; and the four sentences a test-only constant change needs — including the one that guards the single-random / multi-fixed distinction ⑯ Closing a phase whose execution table was still **all-⬜** — a stage that was never started and was **downgraded from blocker to observation item** (keep `⬜`, write why the condition never applied + where it *will* apply + close the plan's "ask the user then" slot), a stage that shipped and ran in 실기 while **its own 실측 항목 were never measured** (read the new source: a `Provisional*` constant or an `Is…Measured = false` flag is the code saying the stage is unfinished — no handoff will), why a fact that makes a gap harmless does not close it, structural non-firing written as a ratio, **where a new phase's deferred items go when the old list is a dated snapshot** (new section in the current Plan + markers only on the rows whose state changed + one pointer line under the old table + a kind column), 🔴 why leftovers **you** found are folded into the phase's narrowed roadmap row instead of new rows (and why items the user said to record as 보류 stay out of the roadmap entirely), and the third class of handed-over fact that is **unverifiable in this checkout** — Unity artifacts with no `.meta` → 「확인 불가」 not 「없다」, with the indirect evidence named ⑰ A round that records **facts and decisions only** (no implementation) and corrects the previous round's own wording — the correction whose target sentence was **true but invited the wrong reading** (nothing to strike, append the missing *source*; spot it by asking whether a 「X is wrong」 sentence says where X came from, and lead the repair with the negation), two fields whose values are **coincidentally equal** (record what the coincidence hides *now* and which scheduled change *breaks* it, or the note is trivia), a decision **deliberately not executed** where the impact scope is the artifact (a file list is not a scope — the cascade is: canonical byte field → format version bump → regenerate old-format binaries → 🔴 **an already-closed verification becomes void**; and a rule document that *defines* the thing is a **precondition**, not a follow-up), 🔴 overturning a roadmap row a previous round **refused in writing** (add the row, append the overturn to the refusal, say why it is justified now — §15's no-row rule read forwards), why 「확인했고 문제없음」 earns a Plan item but **never** a roadmap row (and must state what it does *not* resolve when a ✅ and a 🔴 item share a subject), appending lettered subsections **after** the meta 근거-구분 section instead of renumbering, and the third handed-over-count variant — **the unit was wrong, not the number** ⑱ Recording a defect that is **out of scope of the task that found it** — placement is decided by **what the defect is about** (one home picked by subject + pointers that say 「the row is the single source」, never a copy), why 「보류로 기록하라」 and 「나중에 작업할 사항으로 기록하라」 are **different instructions** that land in different documents (and that a missing 보류 list is part of the rationale), severity you cannot determine belongs **in the record and in the priority cell** with what each unchecked item would change, why a handed-over fix direction stays a suggestion and must be paired with the neighbouring 미정 it shares machinery with, the **fourth handed-over-mismatch class — the count is right but the labels are not** (and that the previous round being **your own** changes nothing about B-7), and how to append an item to a closed numbered 요약 list without letting a neighbouring count silently grow ⑲ Revising a rule on the user's order and repairing every document it falsified — 🔴 **grep for who depends on a clause before deleting it** (half of a paragraph marked for deletion was the rule basis of shipped code and was quoted verbatim in two `.claude/` memory files; **the unit of deletion is a claim, not a paragraph**, and a deviation from the instruction is marked in the document *and* led with in the report), a removed clause that makes existing code **compliant** (write it into the removal rationale, then close the violation wherever it was recorded), the removal-record block as the single home (clause → reason table, the hardest reason getting its own negation-first sub-block), the **four kinds of document and their four different repairs** (rule doc rewritten / a doc with a 개정 이력 table rewritten plus a **new** version row, past rows never touched / status docs marked in place / a `_Tasks/` research record given a top 「전제가 바뀌었다」 section with a per-section valid-invalid table that says what **survives**), why the 「해소된 것」 list matters as much as the 「제거한 것」 list (and why 「규칙을 현실에 맞춘 것이지 새 사양이 아니다」 is its own sentence), renaming a rule **title** that contains the removed identifier (grep the title string; `check_docs.py` `[5]` is blind to letter-numbered rules; the ⚠️ 미정 markers inside it survive), fixing a stale header version inside the row you are adding, and grouping findings that share one coroutine into a single roadmap row with **two-way** pointers to the row that already exists ⑳ Extending an existing Plan when the user folds a **second, oppositely-shaped** job into it — never re-letter the existing stages (give the new block its own prefix; the old letters are referenced by name in seven sections and shifting them breaks every pointer silently), why a deletion inside a **serialized format** cannot obey WORKFLOW [4]'s disable-first default and what replaces the revert mechanism, turning §17-3's *"a finished verification becomes void"* bullet into an actual **gate stage** (plus the sentence that justifies it: a skipped gate leaves a failure with candidate causes from two different jobs), giving a risk the normal path cannot catch a **non-test** completion criterion, how the original document's own **absolutes** (`한 줄도` · `0건` · `없다`) go half-true and get scoped corrections rather than edits — including the one that went false **in the good direction**, why five `.md` files turned out to be tool **outputs** and therefore moved from the document stage to the regeneration stage, the fifth handed-over-mismatch class (**right as far as it went, but incomplete** — and why widening scope is still a user-confirm item), and how to record a decision that came from the user's **silence** ㉑ Deleting a whole **feature** from the rule documents (not a clause) — 🔴 the hard half is prose that depends on the feature **without naming it**, and the two classes a grep never produces (an **authority clause whose only referent was the deleted field**, decided by reading the code's *input list* rather than the prose; and a **「현재 지원 값은 N이다」** that a later version bump falsifies while 「초기값 N」 survives — grep the modifier, not the number), the **opposite treatments** a docs-before-code stage applies in one commit (delete the clauses now, leave the value and attach a stage marker, and say in the document which half is which), the removal-record table whose 자리 column names the **sub-section** and whose hardest row carries the measurement that justified **re-aiming instead of deleting**, why the format cascade goes only in the two spots that define the byte layout, 🔴 why deleting one of **two coincidentally equal values** creates the mirror-image misreading and the deletion note must **name the survivor**, the second sighting of §20-7 (**the handed list was right where it went and short in a second document** — 5 → 8 sites, both misses being a *phase scope list* and a *"what is NOT replaced" clause* rather than definitions), why **「0건이었다」 is itself a result to report**, and why a scope list of a **finished** phase is a record that gets a marker, never a deletion ㉒ Widening a **type definition** and closing pinned 「미정」 markers in one round — a new widget that fits neither branch of a two-type taxonomy is handled by widening the definition by **one word** (never a third type) plus a 개정 block that names what did **not** change, why widening leaves a **stale enumeration in the neighbouring rule** (a concrete list goes stale where a criterion does not), closing an ⚠️ 미정 marker by appending a 확정 block that answers **only what was pinned** and re-pins the rest (문구·버튼 라벨 stay 미정 — filling them invents a spec), why a singleplayer rule needs an explicit **non-applicability** line when the same round writes opponent-dependent rules, how to pick a rule-number prefix in a per-section-numbered document (`L-`/`M-` are topic initials → new feature area takes a **new** prefix; 🔴 `check_docs.py` cannot see letter-prefixed rules **at all**, so 0건 says nothing about them), pointing at the owner of a value whose **document does not exist yet** (⚠️ 가리킬 문서명 미정 — never guess a filename or rule number), 🔴 why a hand-off item saying "this is already written down" is **a claim to verify** (same mechanism + different trigger ≠ same rule — the 30초/전체 길이 countdown case), measuring the live value in **both** code and `.unity` before calling a decision a change, and the unescaped-pipe-per-row table check run over the whole file ㉓ 실기가 **기능은 확인하고 버그를 찾아낸** 회차 — 상태 칸은 `✅ 완료` 가 아니라 **`⚠️ 실기 확인 · 버그 N건 발견`** 이고 옛 표기는 비고에 남긴다(옛 상세 절은 날짜 스냅샷이라 무수정, 「현재 상태의 단일 소스는 이 행」 문장만 덧붙인다), 🔴 **새 단계가 드러낸 결함과 새 단계가 만든 결함의 판별법**(「왜 아무도 못 봤나」에 「그 경로의 호출처가 0건이었다」로 답하면 구멍이 더 오래된 것이다) + 「규칙 X 보다 범위가 넓다」를 반드시 한 문장으로 적는 이유, 뿌리는 같고 **증상이 정반대**인 결함 2건을 한 건으로 오독시키지 않는 3행 증상표(근거 등급 행이 잠복 쪽을 관측으로 승격시키지 않는 장치), 🔴 **결론 없이 미결 논의를 적는 법**(공통 뿌리 먼저 → 건별로 현재 동작·갇히는가·남는 흠 → 번호 매긴 「아직 정해지지 않았다」 + 「안건이지 선택지 목록이 아니다」 한 줄), 인계 불일치 2종 추가 — **가리킨 절 이름·날짜가 실재하지 않음**(주장으로 grep 해 실재하는 절로 가리키고 불일치를 주석으로) 과 **멤버 열거는 짧았으나 결론은 살아남음**, 순서 제약은 취향이 아니라 **두 번째 호출에 관한 사실**이므로 기전을 함께 적을 것, 그리고 **다른 에이전트가 같은 코드를 병렬 수정 중일 때**의 표기(근거 등급 블록에 한 번 명시 + 수정은 끝까지 「방향」 시제) ㉔ **미결 논의를 사용자 확정으로 닫는 회차** — 🔴 「새 규칙이냐 기존 규칙의 확장이냐」를 가르는 **검증 가능한 질문 4가지**(사양이 흩어지는가 · 기존 규칙이 그 **동사**를 아는가(재시작만 알던 규칙에 **정지**가 들어온다) · **계기**가 같은가 · 덧붙이면 깨지는 참조가 있는가)와 **그 판단 근거를 보고서가 아니라 규칙 문서 안에 적는** 이유, 한 화면에 시계가 셋이 되면 기존 규칙의 「섞어 읽지 않는다」 경고를 **새 규칙 안의 3행 표로 확장**하는 법, 🔴 **아무것도 판정하지 않는 시계**는 부정문 + 멈추는 자리 **전수 열거**로 적고 「이 문장의 목적은 나중에 판정을 얹는 것을 막는 것」까지 쓸 것, **숫자 대신 상수를 가리키면 그 상수를 정한 규칙까지 읽어야 한다**(10초가 「응답 대기 한 창」이라 재전송 포함 두 창보다 먼저 만료될 수 있다는 어긋남을 찾은 경위 — 추정해 넓히지 말고 기록·보고), **한 상태로 들어가는 경로가 둘인 사양**은 표의 세 번째 칸(왜)이 본체라는 것, **「구현하지 않는다 — 이미 저절로 된다」**는 로그 3줄을 시각 표로 적어야 검증 가능해진다는 것, 미결 목록은 **번호별 대응표**로 닫고 **닫히지 않은 항목은 「상태를 바꾸지 않았다」고 명시**(침묵은 종결로 읽힌다) + 제목 아래 포인터 블록, 기각안은 **결정 문서에 전문 · 규칙 문서에는 규칙 수준의 한 줄만**(그리고 같은 위젯이 옳은 자리를 함께 적기), 지난 회차의 「바뀐 파일」 절은 고치지 않고 **새 번호로 추가**, 그리고 **글자 접두사 규칙 회차의 검증**(검사기 0건은 내 규칙에 대해 아무 말도 하지 않는다 — 손으로 상호참조·링크·표 파이프 수 확인) ㉕ **과거 확정을 뒤집는 개정** — 🔴 **원인이 「그때는 없던 새 규칙」이면 오판이 아니라 충돌**이라고 못 박을 것(그리고 개정 표에 **「그대로」 행까지** 넣어 파급 범위를 정의), 🔴 **미정 표시의 세 번째 결말 = 「무효 — 가리킬 대상이 없어졌다」**(닫혔다고 쓰면 정해졌다는 뜻이 되어 거짓 · 형제 규칙 쪽 미정은 살아 있다고 명시), 🔴 **의존 규칙은 개정을 자동 상속하지 않는다** — 사유를 항목별로 갈라 표로 판정하고 미정은 pin, **두 규칙이 서로 다른 수단을 갖게 됐다는 사실 자체를 적을 것**(「찾지 못했다」≠「없다」), **같은 결과면 같은 화면** — 실패 경로 N개를 세어 위젯을 고르는 논거, 이미 적어 둔 **기각안은 사유가 늘어 더 강해질 수 있다**(원문 무수정 · 결론 동일), 🔴 **지난 회차에 내가 쓴 ⚠️ 경고가 사양 정정으로 해소됐을 때**(내 경고는 「정정 전 기록」으로 남기고 · 정정이 산 것은 길이가 아니라 **역할 무관 일관성** · 표의 한 칸만 틀렸으면 표를 고치지 말고 「그 칸은 이 블록이 단일 소스」로 덧붙일 것), 네 번째 상태에는 **우선순위와 그 이유**가 함께 있어야 한다, 🔴 **다른 에이전트가 지금 고치는 중인 파일을 읽었을 때**는 관측에 시점을 박고 「결함 주장이 아니다」를 명시(몇 분 사이에 같은 파일의 행 번호와 히트가 달라졌다), 그리고 **세션이 날을 넘겼으면 결정일과 편집일을 따로** 적을 것 ㉖ **승인받은 것보다 좁게 구현된 회차 · 「도구 사용법」을 둘 자리를 고르는 회차** (🔴 **구현이 확정보다 좁으면 그것도 편차**다 — 원문 보존 + 1행 표 + **「의도가 뒤집힌 게 아니라 더 좁게 지켜졌다」를 먼저** 쓰고 **되돌리기 비용**까지 적으며, 확정 문자열을 인용한 **현황 문서 두 곳도 grep 해 마커**를 단다 · 🔴 **절차 문서의 자리는 주제가 아니라 「닿을 수 있는가」가 정한다** — `_Tasks/` 는 `AGENTS.md` 인덱스에 없으므로 상시 도구의 절차는 **색인된 상시 참조 문서**로 가고(선례 `LogRules.md` 의 Logcat 메뉴 절), 새 행이 아니라 **기존 행 설명**을 고치며, **자리를 고른 이유를 Plan 에 적는다** · **기존 상태의 문구가 둘로 갈리는 것은 상태 추가가 아니다** — 「상태는 그대로 넷」을 글자 그대로 쓰고 옛 문구 표는 §33-6 식 칸 단위 덧붙이기 · 🔴 **「모르면 중립 문구」는 규칙급 판단**이라 「왜 알 수 없는가」 칸이 있는 표 + 「단정하면 거짓을 말한다」 + **앞으로도 이 기준** 한 줄 · **디버그 도구 문서의 본체는 「진짜와 구별하는 법」과 「그 옵션만이 관측할 수 있는 수치」** (진짜 경로를 타는 사유는 **운영 로그에 강제 표식이 없다**) · 🔴 **`grep -c` 가 1인데 선언은 0** — 금지 토큰의 합법적 자리는 **「쓰지 않은 이유」 주석**이다(2026-08-26 실수의 거울상) · **같은 회차의 미검증 2건이 구성을 공유하면 그 동일성도 §30-2 만큼 분명히** 적을 것 · **상태 칸은 맞고 설명이 낡은 행**의 3부분 수선(§29-1 의 반대) · **커밋 해시를 적지 않기로 한 판단도 기록**이다) ㉗ **회차 전체의 주제가 「직전 회차의 1순위 가설이 실기로 반증됐다」인 경우 · 「실기 검증 0건」을 문서 전체에서 지우는 회차** (→ §35. 🔴 **반증된 가설의 기록이 인계가 가리킨 자리에 없었다** — 주장(`용의자`)으로 grep 해 찾은 자리는 **다른 에이전트의 메모리**였고, 정정은 **그 독자가 만나는 자리**에 덧붙인다(서명 + 「사실 최신화이며 새로 정한 것 없다」 + 원문 무삭제. 커밋 메시지는 규칙 5 로 **판정하지 않는다**) · 🔴 **반증은 「절차가 옳게 작동한 사례」이기도 하다** — 세 문장(가설을 세운 것은 옳았다 / 고치지 않고 관측만 넣어 멀쩡한 코드를 수술하지 않았다 / **그 회차가 스스로 적은 유보 한 줄이 이번 결과를 정정이 아니라 확인으로 만들었다**)을 쓰고 **`mistakes.md` 의 목차 줄에도 그 좋은 절반을 적는다** · 🔴 **원인이 테스트 환경이면 고칠 자리는 코드가 아니라 절차**이고 **로드맵 행을 세우지 않는다**(「앞으로 할 일이 아니라 쓰는 법」이라고 그 자리에 적는다) — 환경 사실은 **로그에 남지 않으므로 사용자 보고**이고 내가 잰 것은 **레벨(`[ERROR]`)** 까지다 · 🔴 **「실기 검증 0건」을 지우는 회차의 본체는 항목별 등급 표**(실기 확인 / 실기 사용 확인 / 사용자 화면 확인 / 재현 수단 없음 / 미해결 다섯 등급 + 「이번 근거」 칸. **일괄 완료 금지 · 낡은 머리말도 마커 대상**) · ✅ **이번엔 로그가 이 체크아웃에 있어 내가 「재측정 못 했다」고 적어 둔 옛 행 2개를 내가 닫았다**(§29-6 후속. 「바뀐 것은 근거의 강도뿐」) · 인계 수치 **8번째 부류 = 기준 줄이 달라 재현되지 않는 값**(내 기준을 명시하고 인계값은 고치지 않는다) · 🔴 **인계 ✅ 목록의 항목 이름이 로그가 보여 줄 수 있는 것과 달랐다** — 「로그에 자리가 없는 규칙은 로그로 검증되지 않는다」를 근거로 **미검증을 닫지 않고 보고** · **문구 형태(개행) 확정은 상태 추가가 아니라 형태 규정**이라 4행 표 한 곳 + 세 자리 **칸 단위 포인터**(§33-6·§34-3 3번째 사례)이고, ⚠️ **제외 대상은 「왜 제외인지」를 코드로 재고**, 🔴 **지시를 글자 그대로 적용할 수 없는 항목(평시 문구 = 앞 문장이 없다)은 두 읽기와 함께 미정으로 못 박는다** · 🔴 **기전은 규칙대로이고 「그 사이에 끼어드는 것」이 결함인 버그**는 「경로가 둘이라 결함」이라고 쓰지 않고, 내 로그는 **코드 진단과 일치한다까지**만 적으며(회차 비교 표), **강제 실패 전용이 아님을 간격 숫자(12ms)로** 쓰고 **같은 로그의 무해한 닮은꼴에 「이것은 버그가 아니다」를 붙인다**) ㉘ **못 박힌 「⚠️ 미정」 한 자리를 사용자 확정으로 닫는 회차 · 「씬 파일 실측」과 「실기 화면 확인」을 등급으로 갈라 적는 법** (→ §36. 🔴 **pin 을 지우지 않고 닫는 3부분** = 표 칸에 **확정값 + 취소선 pin + 확정 블록 포인터**를 함께 두고 · 「왜 미정인가」 소절은 **무수정**으로 두고 그 **아래에** 확정 블록을 붙이고 · 확정 블록은 **채택된 읽기와 함께 기각된 읽기의 근거가 왜 성립하지 않는지**까지 적는다 · 🔴 **씬 파일 실측 ≠ 실기 화면 확인** — 위험 항목을 지우지 않고 「밀린다 쪽은 해소」 + **2행 등급 표**(개행된 문구 = 사용자 화면 확인 / 새로 정한 형태 = **이 변경 뒤 화면 미확인**)를 붙이며, 뒤이어 코드가 확정값이 돼도 **「코드가 확정값이 된 것과 화면으로 본 것은 다른 사실」** 한 줄로 등급을 지킨다 · **`.unity` 로 레이아웃 주장을 판정하는 4가지 실측**(대상의 컴포넌트 목록 + **부모의 컴포넌트 목록** + 앵커·`m_SizeDelta` + fontSize·auto sizing·정렬) — **부모까지 보지 않으면 「성립하지 않는다」를 쓸 수 없다** · **선언이 다음 줄로 이어지는 상수는 한 줄 grep 으로 세면 놓친다**(`-A1` 로 세고 그 사실을 문서 칸에 적는다) · **단일 소스 블록은 문구를 인용해야 하므로 히트 수는 늘 수밖에 없다** → 검증 가능한 주장은 「히트 수가 같다」가 아니라 **「새 히트 전부가 단일 소스 블록 안이다 · 다른 자리 새 사본 0건」** · **코드 쪽 사본 정리(`[Tooltip]`)는 「사본을 늘리지 않는다」를 정한 절에 적고** 「상수 4개뿐」에는 **「문자열 리터럴로 담는 자리」 한정어**를 붙인다 · **확정 마무리는 실행 기록 표를 건드리지 않으며, 「어긋나는 칸이 없음을 전 행 확인했다」는 한 줄 자체가 산출물**이다) ㉙ **화면이 한 가지를 말하면서 동시에 그 반대를 권하는 결함 · 버튼 활성 조건을 「단일 소스」로 못 박는 회차** (→ §37. 🔴 **네 규칙이 나눠 가질 수 있는 조건은 집 하나 + 포인터**이고 **개정 블록 첫 줄이 「여기가 단일 소스」를 이름까지 들어 선언**한다 · 포인터는 「안 바뀌었다」에서 멈추지 말고 🔴 **「이 규칙이 그 개정의 전제다」**까지 적을 것 · 🔴 **좁혀진 규칙에는 문서에 「AND」라는 낱말을 쓴다**(대체로 읽히면 본문을 지우고 싶어진다) + 판정 칸 3값 표로 파급 범위를 결정 가능하게 · 🔴 **「테스트 전용이 아니다」는 관측이 아니라 구조 추론**이므로 근거 등급을 따로 만들고(관측된 사유가 전부 강제 실패 플래그 산물이었다) **창의 길이는 한 기기 안에서 잰다**(인계값은 두 기기 시각을 섞은 것) + **더 긴 사례를 먼저 찾아야 「약 30초」가 하한임을 알 수 있다** · 🔴 **채택안보다 「왜 새 규칙이 아닌가」가 본체**이고 **기각안의 사유 (2) 는 기존 경고를 인용**해야 재사용된다 + **대가를 적지 않은 확정은 다시 열린다** · 🔴 **실행 기록 표의 칸은 거짓이 아닌데도 과대 독해될 수 있다** → 행 추가 금지 · **칸 안 범위 마커 + 「거짓이 된 것이 아니라 범위가 좁아진 것」** + 점검 결과 한 줄 · 🔴 **인계 ✅ 가 개수에서 끌어낸 결론은 개수가 맞아도 틀릴 수 있다**(가드가 실패보다 2~4ms 먼저 걸려 원래 순서가 재현되지 않았다 — 「증상 0건」으로 좁혀 적는다) + **인계 불일치 10번째 부류 = 기준의 이름이 틀렸고 분기 자체는 실재** · 🔴 **테스트 환경에 대한 추정 철회는 「로그가 보여 줄 수 있는 것」 목록으로 대체**한다(Error Pause 는 런타임 로그에 안 남는다 · 사용자 보고는 정지의 확인이지 원인 특정이 아니다) · **사용자가 의심했던 정상 동작은 번호 붙인 「결함이 아닌 것」 목록으로** · 🔴 **미결은 두 문서에 같은 문장으로 두어도 안전하다**(열린 질문은 낡을 내용이 없다) · **글자 접두사 규칙 회차의 검증** = 검사기 0건은 아무 말도 하지 않으므로 **경로 해석 · `(?<!\\)\|` 로 파이프 수 · 무수정이어야 할 문장 `grep -cF` = 1건**) ㉚ **§37 이 화면 미확인으로 남겨 둔 모든 것이 같은 날 두 차례 실기 세션으로 닫히는 회차**(→ §38. 🔴 **「⚠️ 미정」 pin 에는 세 번째 결말이 있다 — 「무효, 전제가 없어졌다」**(사용자가 고른 답이 아니라 질문의 전제 자체가 코드 구조상 불가능해져 안건이 사라진 것이며, 「정했다」로 적으면 거짓이다. 무효 판정의 범위도 좁혀 적는다 — 이번엔 실패 사유가 「연결 끊김」인 경우에 한한다) · 🔴 **「로그에 자리가 있는가」가 가르는 4등급을 섞지 않는다** — 직접 관측 / **간접 근거**(요청이 갔는가로 버튼 상태를 추론 — 「눌리지 않았다」≠「눌릴 수 없었다」) / 사용자 화면 확인 / 구조 근거(코드·씬 실측), 그리고 구조 근거와 사용자 화면 확인은 **같은 방향을 가리켜도 합치지 않는다** · **스스로 적어 둔 닫는 조건이 다음 회차의 실측으로 충족돼 닫히지만, 닫히는 범위는 그 조건이 말한 것까지다**(「이 코드의 문제가 아니다」≠「원인이 Error Pause 였다」 — 그 설정은 로그에 없다) · 🔴 **호출 세션(메인 세션)이 테스트 절차에 쓴 「~일 수 있습니다」가 검증해 보니 틀렸다**(양쪽 다 비활성이 맞다 — 대상 지정 없는 `[ClientRpc]` 구조가 근거) — 확인 안 된 값을 절차에 **단정형 헤지**로 적는 것이 가장 위험한 형태라고 못 박는다 · **로그 파일의 두 가지 반대되는 증식 방식**을 구분한다 — 에디터 로그는 **누적**(이번에 359→718행, 행 범위를 함께 적어야 함)되고 실기기 로그는 **회차마다 새 폴더**이되 뒤 폴더가 앞 폴더의 구간을 포함하는 상위집합일 수 있어 겹침 여부를 확인해야 한다 · 🔴 **두 기기 시각을 섞어 간격을 재는 함정에 두 번째로 걸렸다 — 이번엔 인계값이 아니라 직전 절에서 내가 스스로 만든 값**(「통보 전송 → 반영 349ms」가 받은 시각이 보낸 시각보다 149ms 이르다는 모순으로 드러나 **같은 기기 안에서 잰 4ms**로 정정. 원문은 지우지 않고 정정만 덧붙였다)) ㉛ **반영이 밀려 있던 「⚠️ 미정」 여러 건과 「🔴 현재 코드는 이렇다」 스냅샷 하나를 같은 날 사용자 확정으로 한꺼번에 닫는 회차 · 다른 에이전트가 지금 만들고 있는 것을 관측하는 법** (→ §39. 🔴 **「현재 코드는 이렇다」 서술도 유통기한이 있다** — 다시 그 규칙을 만질 때는 서술을 믿지 말고 코드를 다시 읽는다(이번에 2026-09-22 기록이 이미 갈라져 있음을 재확인으로 찾았다) · **같은 「미확인」 문장이 검증 블록 3곳에 복제돼 있으면 각각에 짧은 갱신 포인터만 달고 단일 소스는 확정 블록 하나에 둔다** · **미정 pin 여럿이 한 사용자 턴에서 함께 닫히면 확정 블록 하나로 묶되 「이것이 정하는 것은 이 항목들뿐이고 구체적 설계는 아니다」라는 경계 문장을 명시**해 다음 담당자(다른 역할)의 몫과 섞이지 않게 한다 · 🔴 **다른 에이전트가 지금 고치는 중인 파일에서 완성도 높아 보이는 코드(신규 파일 포함)를 봐도 「닫혔다」로 적지 않는다** — 완성도가 아니라 「이 회차에 검증했는가」로 판정하고 「진행 중」이라 적는다 · **인계 enum 개수가 맞아도 「어느 부분집합을 가리키는가」까지 확인**한다(폴백 실패 5종과 그 앞의 다른 층 2종을 섞지 않은 사례)) |

## 이 프로젝트의 문서 관습 (실측으로 확인된 것만)

### 원문 보존 방침 (2026-10-12 개정 — 상태 도장은 고치고, 이력 기록 안의 정정은 덧붙인다)
Rule text is `.claude/MEMORY.md` B-5 / B-6 / B-7 — **do not copy it here; this section only says which side of the boundary each case falls on.** The earlier blanket policy ("never delete an existing sentence; keep it as strikethrough + an `[이전 기록]` quote block and append the present") contradicted B-5 for status lines and is withdrawn; it survives only in the second bullet.
- **A line that declares the *current* status** ("미정", "미구현", "코드 미반영", "실기 검증 0건", "미착수 …뿐이다" — any status stamp) is a claim about the present, not a record of the past: **fix that line in place.** Never leave the stale line standing and stack a "now done" block under it (readers stop at the top line). Leave one short dated fragment at the line (date + why; quoting the old stamp inside the fragment is fine). Before fixing, find the resolving block or confirm in code — no evidence, no change (list it instead). (B-5)
- **Inside a history record** (a past round's entry, a dated block) a correction to a figure or statement *in that record* is **appended**, original sentence kept: `**[🔴 YYYY-MM-DD 정정 — 원문 유지: …]**`; strikethrough only when the whole entry is invalid. (B-7) **Not for status stamps.**
- **Never write "this line is never deleted" under a status stamp.** That promise made stale stamps pile up. When you fix a stamp that an older pointer block promised to keep ("한 글자도 지우지 않는다"), **amend that promise in the same edit** ("단 상태 표시 줄은 현재 사실로 고쳤다") — otherwise the pointer becomes false.
- Deleting still needs a confirmed reason, recorded (B-6). "Tidying" is not a reason.
- `LogRules.md` 는 문서 상단에 **개정 이력 표**를 두고 **시간 오름차순**으로 행을 추가한다(맨 아래가 최신). 순서 주의.
- **[2026-10-12 correction — original kept]** The dated revision table now lives in LogHistory. LogRules holds current obligations; preserve original historical claims without treating them as new execution evidence.

### 상시 참조 3문서의 갱신 형태
> **2026-10-15 current shape (measured; the table below is the pre-2026-10-13 shape, kept for old rounds):** after the 2026-10-13 document reorganisation, PROJECT_STATUS and ROADMAP open with a `### 현행 진행 경계 (…)` bullet list — add one bullet there (and extend the heading date) instead of prepending a `**구현 완료 …**` paragraph; long dated originals now live in `History/ImplementationVerificationHistory.md`. ROADMAP's 「우선순위 요약」 table is still where new open rows go. WORK_HISTORY's 「마일스톤 이력」 rows are **short** one-liners ending in a 「상세 원문」 link to the `milestone-…` anchor in `Assets/_Project/Docs/History/ImplementationVerificationHistory.md` — the multi-thousand-character row now goes into the history document, not the table.

| 문서 | 형태 |
|---|---|
| `PROJECT_STATUS.md` | 상단 `**최종 수정일:**` 갱신 + 그 아래에 `**구현 완료 (날짜) — 검증 상태:**` 문단을 **맨 앞에 prepend**. `**현재 단계:**` 문단 맨 앞에도 한 줄 추가 |
| `ROADMAP.md` | 상단 문단 prepend + **우선순위 요약 표**의 해당 행을 `🔴 높음 (미착수)` → `✅ 완료 (날짜, 검증상태)` 로 교체. 새로 생긴 잔여 항목은 표에 행 추가 |
| `WORK_HISTORY.md` | **마일스톤 표**(날짜 역순)의 맨 위에 행 1개 추가. 한 행이 매우 길다(수천 자) — 그게 이 파일의 관습이다 |

「미검증」이 **부분적으로만** 해소된 회차의 갱신(경계 문장을 어디에 두고 나머지는 어떻게 가리키는가 · 완료 문단 머리/과대표기 항목/다음 단계 로드맵 행/이력 행의 서로 다른 4가지 수선 · 사용자가 범위에 넣지도 빼지도 않은 곁가지에 **로드맵 행을 세우지 않는** 이유 · 테스트용 임시 상수 변경의 기록 4요소)
→ [doc-conventions.md](doc-conventions.md) §15.

### 과대 표기 금지 (CLAUDE.md 규칙 10)가 문서에 나타나는 형태
- 완료 항목 옆에 **`⚠️ 과대 표기 금지 — 아직 완료가 아닌 것:`** 목록을 반드시 병기한다.
- "컴파일 통과"와 "실기 검증 PASS"는 **명확히 구분**해서 적는다. 확인받지 않은 커밋은 "통과했다"고 쓰지 않는다.
- 사용자가 범위 밖으로 결정한 항목은 **"미해결 결함이 아니라 범위 밖 확정 항목"** 이라고 명시한다.

### 규칙 번호
- **절대 재배열·신설하지 않는다.** 코드 주석과 과거 Task 문서가 번호를 참조한다.
- 해석을 명문화할 때는 **새 번호 대신 기존 규칙 본문에 문장을 추가**한다.
- `GameSystemRules_UI.md` · `GameSystemRules_Buildings.md` 는 섹션마다 번호가 1부터 반복 → 참조 시 **섹션명(H2) 병기 필수**.
  섹션 목록·번호 범위는 외우지 말 것 — **`python Tools/check_docs.py` 의 `[4]` 블록 출력이 권위 소스**다.
  한 줄에 섹션이 둘 나오는 참조의 오독 사례와 판정 절차 → [doc-conventions.md](doc-conventions.md) §1.
- 구현 진행 상태를 어느 문서에 적는가(기획 상태 vs 구현 상태 구분, 표준 대체 문구) → [doc-conventions.md](doc-conventions.md) §2.
- **규칙 제목은 `**규칙 N. 제목**`(굵은 글씨)로 적는다.** `## 규칙 N.` H2 로 적으면 검사기가 규칙이 아니라 **섹션**으로 읽어
  그 문서의 규칙이 **0개로 등록**되고 [3]·[4]·[5] 가 전부 공허하게 통과한다. 규칙 블록을 감싸는 H2 는 **문서당 하나**로 둘 것
  (여러 개로 쪼개도 `per_section` 은 안 켜지지만 [4] 출력이 무의미해진다) → [doc-conventions.md](doc-conventions.md) §3.

## Task Plan.md 사후 갱신 패턴
계획 본문(§1~§10)은 **원문 그대로 두고**, 문서 끝에 `# 11. 구현 결과 (날짜 추가)` 절을 append 한다.
포함 항목: 자연어 요약 / 실적표 / 계획과 달라진 점 / **⚠️ 미완 단서** / **변경 파일 리스트업**(WORKFLOW [12]).
Plan 이 **단계별 실행 기록 표**를 이미 갖고 있으면 새 절을 만들지 말고 **그 표의 행을 채우고 `### <단계> 단계 상세 (날짜)` 를 문서 끝에 append** 한다
(상태 라벨 구분 · 계획과 실행 순서가 다를 때의 표기 · 폐기된 설계를 지우지 않고 표시하는 법 · 「도달 불가」 표기 · 부분 완료 시 현황 3문서 처리)
→ [doc-conventions.md](doc-conventions.md) §12.

**표가 통째로 ⬜ 인 채로 한 회차에 A~I 를 전부 채우는 경우**(미착수인 채 **강등된 단계**를 어떻게 적는가 ·
단계가 스스로 내건 **실측 항목이 안 끝난 것을 코드에서 찾아내는 법**(`Provisional*` · `Is…Measured = false`) ·
새 보류 항목을 **지난 단계의 날짜 박힌 표에 섞지 않는** 이유와 대신 하는 4가지 ·
**내가 찾아낸 잔여는 새 로드맵 행이 아니라 그 단계 행을 좁혀 담는다** · 인계값 불일치 2건과 **이 체크아웃에서 확인 불가한 Unity 산출물**)
→ [doc-conventions.md](doc-conventions.md) §16.

**구현 없이 「사실·결정만」 기록하는 회차**(직전 회차 **자기 서술**의 정정 — 문장이 **참인데 오독을 부르는** 부류는 취소선 없이 **빠진 출처**를 덧붙인다 ·
**값이 우연히 같은 두 필드**는 「지금 무엇을 가리는가」와 「예정된 어떤 변경이 그 우연을 깨는가」를 함께 적어야 한다 ·
**일부러 실행하지 않은 결정**은 **영향 범위가 곧 산출물**이고 파일 목록이 아니라 **연쇄**(직렬화 필드 → 형식 버전 → 옛 형식 바이너리 재생성 → 🔴 **끝난 검증이 무효화**)를 적는다 ·
**로드맵 행을 「세우지 않는다」고 적어 둔 과거 판단을 뒤집을 때**는 그 문장에 뒤집힌 사유를 덧붙인다 ·
「확인했고 문제없음」은 Plan 항목은 되어도 **로드맵 행은 안 된다** · 글자 붙은 소절은 **메타 절 뒤에 append**해 기존 글자를 건드리지 않는다 · 인계 수치 불일치 3번째 부류 = **세는 기준이 달랐다**)
→ [doc-conventions.md](doc-conventions.md) §17.

**찾은 작업의 범위 밖인 결함을 「나중에 작업할 사항」으로 기록하는 회차**(어디에 적을지는 **결함의 주제**가 정한다 — 집 하나 + 포인터 ·
「보류로 기록하라」와 「나중에 작업할 사항으로 기록하라」는 **서로 다른 지시**라 문서도 달라진다 ·
**확정 못 한 심각도는 기록의 일부**이고 우선순위 칸에도 적는다 · 인계 불일치 4번째 부류 = **개수는 맞고 이름이 틀렸다** ·
직전 회차가 **내 문서**여도 B-7 은 그대로 적용된다 · 닫힌 번호 목록에 항목을 덧붙일 때 이웃 항목의 개수가 조용히 늘지 않게 하는 법)
→ [doc-conventions.md](doc-conventions.md) §18.

**사용자 지시로 규칙을 개정하고 그 때문에 거짓이 된 문서를 전수 수선하는 회차**
(🔴 **조항을 지우기 전에 그 조항에 기대는 곳을 grep 한다** — 지우라고 지시받은 문단의 **절반이 이미 구현된 코드의 근거**였고
`.claude/` 의 메모리 파일 2개가 그 문장을 **인용**하고 있었다. 문단이 아니라 **주장이 삭제 단위**다 ·
🔴 **조항이 사라져서 기존 코드가 오히려 규칙에 맞게 되는 경우**는 제거 근거에 적고 **위반이라 적어 둔 문서를 전부 찾아가 해소를 덧붙인다** ·
**제거 조항 → 근거 표를 개정 블록 한 곳에 두고 나머지는 전부 포인터** ·
**문서 종류 4가지가 서로 다른 수선을 받는다**(규칙 문서=본문 교체 / 이력 표 있는 기획·기술서=본문 교체 + **새 버전 행**, 과거 행 무수정 /
현황 문서=제자리 갱신 표시 / `_Tasks/` 조사 기록=맨 위 「전제가 바뀌었다」 절 + **절별 유·무효 표**) ·
**「해소된 것」 목록이 「제거한 것」 목록만큼 중요하다** · 규칙 **제목**에 든 식별자를 바꿀 때 그 제목 문자열을 grep 해 포인터를 고친다 ·
머리말 버전이 이력 표보다 낡았으면 **행을 추가하는 김에 그 행 안에서 고친다** · 같은 코루틴을 건드리는 발견들을 **한 행으로 묶고 기존 행과 양방향 포인터**)
→ [doc-conventions.md](doc-conventions.md) §19.

**이미 있는 Plan 에 사용자가 「성격이 반대인 두 번째 작업」을 끼워 넣으라고 한 회차**
(🔴 **기존 단계의 알파벳을 다시 매기지 않는다** — 새 덩어리에 **별도 접두사**를 준다. 기존 글자는 7개 절에서 **이름으로 참조**되므로 밀면 조용히 어긋난다 ·
**직렬화 형식 안에 든 필드의 삭제는 「주석 비활성화 우선」(WORKFLOW [4])을 지킬 수 없다** — 중간 상태가 없으므로 되돌리기 수단을 **커밋 분할 + 문서 취소선**으로 대체하고 **편차 자체를 사용자 확인 항목으로 올린다** ·
§17-3 의 *"끝난 검증이 무효가 된다"* 를 **게이트 단계**로 세우는 법과 그것을 정당화하는 한 문장(건너뛰면 **서로 다른 두 작업의 원인이 섞인다**) ·
**정상 경로가 못 잡는 위험에는 실기가 아닌 기계적 완료 조건**(파일 크기)을 준다 ·
원문의 **절대 표현**(`한 줄도` · `0건` · `없다`)이 절반만 참이 되므로 **grep 으로 찾아 범위 한정 정정을 덧붙인다** — 그중 하나는 **좋은 방향으로** 거짓이 됐다(순수 C# 8파일 + 기존 자체 점검 진입점) ·
`.md` 5개가 **도구 생성물**이라 문서 단계가 아니라 재생성 단계로 옮겨진다 — **문서를 목록에 넣기 전에 그 경로를 `.cs` 에서 grep 한다** ·
인계 불일치 5번째 부류 = **맞는데 덜 적혀 있었다**(규칙 3·12·14 → 실측 3·12·13·14·16) ·
**사용자의 침묵에서 나온 결정**은 판정이 아니라 **절차**로 적고 **되돌리기가 비싸지는 시점**을 못 박는다)
→ [doc-conventions.md](doc-conventions.md) §20.

**규칙 문서에서 「조항」이 아니라 「기능」 하나를 통째로 지우는 회차**
(🔴 **낱말 없이 그 기능에 기대는 서술이 어려운 절반이다** — grep 이 절대 못 만드는 두 부류 =
**사라지는 필드가 유일한 지시 대상이던 권위 조항**(산문이 아니라 **코드의 인자 목록**을 읽어 판정한다)과
**「현재 지원 값은 N이다」**(「초기값 N」 은 버전 상향 후에도 참이므로 **숫자가 아니라 수식어를 grep 한다**) ·
문서가 코드보다 먼저 가는 단계는 **한 커밋에 정반대 처리 두 가지**를 담는다(조항은 지금 지우고, 값은 두고 단계 표식만 단다 — 어느 쪽이 어느 쪽인지 문서에 적는다) ·
제거 기록 표의 자리 칸은 **소절까지** 적고, 가장 어려운 행에는 **지우지 않고 방향만 돌린 근거가 된 실측**을 싣는다 ·
🔴 **값이 우연히 같은 두 필드 중 하나를 지우면 거울상 오독이 생기므로 삭제 주석이 「남는 쪽」을 지목해야 한다** ·
§20-7 두 번째 사례 = **인계 목록이 간 데까지는 맞고 다른 문서에서 짧았다**(5자리 → 실측 8자리, 빠진 둘은 **단계 범위 목록**과 **「대체 대상이 아니다」 조항**이라 정의문처럼 생기지 않았다) ·
**「0건이었다」도 보고해야 하는 결과다** · **끝난 단계의 범위 목록은 기록이므로 표시만 하고 지우지 않는다**)
→ [doc-conventions.md](doc-conventions.md) §21.

**확정된 설계를 규칙 문서 한 곳에 써 넣는 회차**(두 타입 분류 어디에도 안 들어가는 새 위젯은 **세 번째 타입을 만들지 말고 정의를 넓힌다** —
개정 블록에 **「바뀌지 않은 것」**(판정 기준)을 반드시 적어야 기존 분류를 재감사하지 않는다 · 정의를 넓히면 **이웃 규칙의 열거가 낡는다** ·
「미정」을 닫을 때는 **못 박혀 있던 질문만** 닫는다 · 멀티 규칙은 **어디에 적용되지 않는지**를 말해야 한다 ·
섹션마다 번호가 1부터 다시 시작하는 문서에서 **접두사를 고르는 법** · **아직 존재하지 않는 값의 주인을 가리키는 법** ·
*"기존 조항이 이미 커버한다"* 고 넘겨받은 숫자는 **그 조항을 열어 읽는다** · 「변경」이라고 부르기 전에 **현재 값을 먼저 잰다** ·
표 칸 안의 `|` 를 세는 기계적 점검)
→ [doc-conventions.md](doc-conventions.md) §22.

**여러 단계 계획의 「첫 코드 회차」를 기록하는데 정작 만든 것이 아직 화면에 안 보이는 경우**
(🔴 **「API 가 있다」와 「누가 본 적 있다」는 다른 주장이고 뒤쪽은 개수다** — 실호출처를 세되 **같은 이름의 무관한 메서드**에 속지 말 것 ·
2/3 만 확인된 회귀 점검은 **2/3 로 적고 나머지 하나는 「판정이지 관측이 아니다」**라고 적는다 ·
🔴 **산출물이 이 체크아웃에 없는 커밋에 들어 있을 수 있다** — Unity 산출물을 인용하기 전에 **추가됐어야 할 식별자를 grep** 해 트리가 뒤처졌는지 본다(§16-6 의 새 원인) ·
계획의 「주석 비활성화 후 삭제」와 현재 코드가 맞는지는 **git 없이는 판정 불가**이므로 **끝 상태(실측)와 경로(미확인)를 갈라 적는다** ·
🔴 **「사용자 판단 대기」 2건은 규칙 수정이 아니라 로드맵 행**이고 규칙 문서는 **그 행을 가리키기만** 한다 ·
부분 완료 회차는 현황 3문서가 **서로 다른 모양의 수선**을 받고 머리말을 **`✅` 가 아니라 `⚠️ 부분 구현`** 으로 연다 ·
`Testcase.md` 가 없는 작업은 **만들지 말고** WORKFLOW [8] 을 건너뛴 사실과 실기 결과를 둔 자리를 적는다 ·
Research 문서의 append 는 **「낡은 것 / 해소된 것 / 🔴 그대로 유효한 것」 셋으로 가른다**)
→ [doc-conventions.md](doc-conventions.md) §23.

**결론이 뒤집힌 회차 · 규칙 번호보다 위에 있는 원칙을 기록하는 회차**
(🔴 **옛 진단이 틀린 게 아니라 전제가 달라진 경우**는 §17-1·§17-4 와 또 다른 세 번째 부류다 — 선택지와 문장을 **한 글자도 지우지 말고**
「바뀐 것은 판단 하나」라고 적고 **다른 목적으로는 여전히 유효**함을 못 박는다(「폐기」라고 쓰지 않는다) ·
규모 칸도 덧붙이되 **재지 않은 규모는 미측정**으로 둔다 ·
🔴 **모든 규칙 위에 서는 원칙은 새 `규칙 N` 이 아니라 규칙보다 위 계층(TDD 절)에 두고** 규칙 문서에는 **섹션 머리말 포인터**만 넣는다 ·
원칙 본문에 **충돌 시 어느 쪽을 고치는지**를 적어야 tie-breaker 가 된다 ·
🔴 「기존 규칙과 충돌하는지 확인하고 본문은 고치지 마라」는 지시에서는 **「대조 확인, 충돌 없음」이라는 판정 자체가 산출물**이다 ·
**같은 숫자 다른 시계**는 합치지 말고 「어느 시계인지 미확정」으로 적고 **보고에서도 묻는다**(규칙 12) ·
🔴 **없다는 코드 실측은 「찾지 못했다」로 적고 탐색 범위를 함께 남기며 직접 재측정**한다 ·
확정됐지만 미구현인 규칙 집합은 **사양(TDD) + 작업 항목(ROADMAP)** 으로 쪼개고 표는 한 곳에만 둔다 ·
🔴 **방금 내가 쓴 문장을 같은 회차에 정정할 때도 B-7 은 그대로 적용**되고 **이미 추가한 변경 이력 행도 고쳐 쓰지 말고 덧붙인다** ·
「X 는 알 수 없다」를 쓰기 전에 **기기가 닿을 수 있는 다른 곳**을 먼저 따진다 ·
구멍이 줄면 **몇 개가 남았고 각각 어느 작업 항목 소속인지** 적고 **인프라 장애를 위조 방지와 묶지 않는다** ·
**확정 옆에 나란히 놓인 제안은 제안으로 표시**하고 **이 프로젝트 실측 vs 일반 기술 사실**을 갈라 적는다 ·
내가 올린 「미확정」을 닫을 때는 **「어느 화면 · 어느 값 · 무엇을 하는가」 표**로 닫고 원문은 취소선으로 남긴다 —
그 답이 **다른 낡은 서술 하나를 함께 드러내는** 일이 잦다)
→ [doc-conventions.md](doc-conventions.md) §24.

**확정이 「이미 발표된 구조 표의 한 칸」만 뒤집는 회차 · 작업 항목 사이를 옮겨 다니는 하위 항목**
(🔴 **「누가 하는가」가 뒤집히면 표가 아니라 칸 하나가 뒤집힌다** — 「바뀌는 것은 『감지 주체』 한 칸」이라고 **글자 그대로** 적지 않으면 독자가 표 전체를 내려 읽는다 ·
🔴 **기존 RPC 를 대체하는 것처럼 보이는 새 장치는 대개 보완**이다 — 판별 기준은 「기존 것이 이미 처리하는 경우에도 새것이 발화하는가」이고, **대체가 아님을 규칙·TDD·Plan 세 곳 모두에** 적는다 ·
🔴 **하위 항목의 소속은 개념이 아니라 「오판의 결과가 어디에 떨어지는가」로 정한다** — 옮길 때 **옛 행에서 그 항목을 지우지 말고** 「순서만 바뀌었다 · 재사용한다」를 덧붙인다 ·
🔴 **순위표는 결정이 아니다** — 「1순위로 한다」를 확정으로 적지 말고 **미확인 질문과 그 답이 나올 시점**을 함께 적는다 ·
🔴 「완료 판정이 새 설계와 어긋나는지 확인하라」는 지시에서는 **어긋난 자리 자체가 산출물**이고, 수선은 **칸 안에 마커 덧붙이기 + 줄 보존 + 뒤집힘의 한계 명시** 3종이다 ·
단계 번호가 여러 절에서 참조되면 새 내용은 **`§N-1` 소절 + 표마다 포인터 한 줄** ·
🔴 **글자 붙은 규칙은 검사기에 안 보인다** — 다이어그램 안의 `규칙 D-n` 은 **바로 아래 줄에 문서명 + H2 섹션명**을 붙인다 ·
**인계받은 행 번호는 직접 재측정하고 고치는 대신 메서드 이름으로 가리킨다** ·
구현 0줄 회차는 **TDD 개정 이력 + ROADMAP 상단 블록**만 건드리고 **PROJECT_STATUS · WORK_HISTORY 는 그대로 둔다**)
→ [doc-conventions.md](doc-conventions.md) §25.

**같은 주제의 「확정만 기록하는」 회차가 두 번째로 올 때 — 1차에는 코드가 없었고 2차에는 이미 있다**
(🔴 **「같은 결정, 두 번째 자리」는 복사 회차가 아니라 포인터 회차**다 — 새 절은 **차이분만** 갖고
*"구조 자체의 단일 소스는 앞 절이고, 이 절은 「같은 구조가 여기에도 걸린다」를 정한다"* 한 문장을 반드시 쓴다 ·
🔴 **회차 전체를 가르는 질문은 「코드가 이미 있는가」** — 1차는 되돌릴 비용이 0이라 계획만 고치면 됐고,
2차는 `WORKFLOW.md` [4] 가 걸려 **주석 비활성화 → [6] 통과 후 삭제**가 된다. **그 대비를 문서 안에 표로** 넣고
**같은 사이클에서 그 규칙이 깨진 `.claude/mistakes.md` 항목**을 나란히 가리킨다 ·
**바뀔 예정인 타임라인은 「현재 구조 표 + 결정 한 줄」**로 적고 미래 표로 바꿔 쓰지 않는다(가장 센 행은 **아무 시계도 안 도는 구간**) ·
**제거 목록은 덩어리라고 적고 「남는 동작」 한 줄을 반드시 붙인다** ·
**지울 상수는 「어느 Phase 가 넣었는가 · 논의 기록은 찾지 못했다(없다가 아니다) · 씬 직렬화 값」 셋을 적는다** ·
🔴 **같은 기능에 붙은 두 숫자를 갈라 두는 양방향 수선**(새 절엔 「이 절이 닫지 않는 것」, 옛 항목엔 「다른 행이 바꾼다 + 미정은 살아 있다」) ·
**자기 절 안에서만 설명되던 숫자를 코드 자리와 이어 붙이는 한 줄** ·
**「없어질 예정」 표시는 「아직 코드가 그대로라 표는 현재로서 참」과 함께** 적고 **무관한 이웃 행을 지목**한다 ·
**직전 회차가 쓴 행 번호를 재측정해 어긋나면 B-7 로 덧붙이고 「앞으로는 메서드 이름으로」를 함께 적되 — 같은 문서 안에서 그 방침을 곧바로 어기지 않는지 다시 본다** ·
🔴 **`PROJECT_STATUS.md` 를 「손대지 않기로 한 판단」 자체가 산출물**이다 — 현황은 여전히 참이고 「예정」은 ROADMAP 의 역할이다)
→ [doc-conventions.md](doc-conventions.md) §26.

**🔴 검사기가 볼 수 없는 실수 부류 — 「확정」과 「현재 코드」가 한 문서에 함께 있을 때 그것을 인용하는 법**
(회차 관습이 아니라 **읽는 법**에 관한 절이다. `check_docs.py` **0건은 「문서가 정확한가」만 보증하고 「기록한 쪽이 그 문서를 읽었는가」는 보증하지 않는다** ·
인용할 때는 **한 문장 안에 「지금 코드는 X, 확정은 Y, 아직 반영 전」** 세 절을 넣는다 — 코드 쪽만 말하면 **확정이 번복된 것으로 들린다** ·
🔴 **같은 원인으로 두 번째인데 증상이 정반대**라서(`.claude/mistakes.md` 2026-09-03 = 확정을 미결로 되돌림 ↔ 2026-09-21 = 확정을 현재 동작으로 설명)
**목차를 제목의 증상으로 훑으면 같은 부류로 보이지 않는다** → 「이 부류는 **무엇을 읽지 않아서** 생겼나」로 찾는다 ·
문서 쪽은 결함이 없었고 **그 양방향 표시 형태가 수선을 0건으로 만든 근거**다 — 확정 블록엔 「구현 N줄」, 현재 상태 행엔 「이것을 바꿀 확정」)
→ [doc-conventions.md](doc-conventions.md) §27.

**회차 전체의 주제가 「직전 진단이 거짓이었다」인 경우 · 대화가 흐려 놓은 범위 경계를 못 박는 회차**
(🔴 **거짓이 된 진단은 코드 제거 근거가 아니다** — 거짓인 것은 **현재 시제로 읽은 문장 하나**이고 그 위에서 넣은 가드는 **유효한 예방**이라
「가드는 지우지 않는다 · 코드는 한 줄도 건드리지 않았다」를 **같은 블록에** 적는다(§17-1·§19·§24-1 에 이은 네 번째 부류 = **전제가 애초에 참이 아니었는데 그 위에서 한 행동은 옳다**) ·
🔴 **「파일이 있다」와 「씬에 놓여 있다」를 가르는 실측 2종**(`.meta` guid 로 `*.unity`·`*.prefab` 검색 0건 + 그날 로그에 `Start()` 문자열 0건)을 **둘 다** 적고, 헤더 주석의 *"씬 구조"* 는 **전제이지 사실이 아니다**라고 못 박는다 ·
**어떤 값의 유일한 독자를 무력화한 사실은 못 박힌 「미정」의 답이 아니다** — 「답이 아니라 사정」이라고 적고 순위표가 있는 **두 자리 모두**에 적는다 ·
✅ **예측이 실기로 재현된 회차의 산출물은 「근거의 강도만 바뀌었다」**이고 🔴 **역할 구성을 함께 적어야** 이웃한 수정이 그 테스트로 검증됐는지 갈린다(반대 구성이면 여전히 미검증) · **로드맵 행은 새로 세우지 않는다** ·
🔴 **범위 경계의 산출물은 「질문 → 답」 표**다 — 첫 행이 *"인게임 판정은 단계 몇 번인가?"* → 「어느 단계도 아니다」여야 하고, 단계를 한 줄로 열거해 **부재를 점검 가능하게** 만든다. 집은 Plan(`§2-2`), 표에는 포인터 한 줄, 「범위 밖」 표에는 행 하나 ·
🔴 **어느 파일과도 맞지 않는 인계 행수는 「틀렸다」가 아니라 「이 체크아웃에서 재측정 못 했다」**로 적는다(상시 append 로그 = 이 트리가 뒤처진 파일. 인계값 6번째 부류) ·
실수 항목은 **증상이 아니라 원인 층으로 목차에 색인**하고 「어느 과거 항목과 다른가」를 본문에 적는다 ·
🔴 **이미 낡아 있던 `PROJECT_STATUS.md` 를 반만 고치지 않고 손대지 않기로 한 판단**과 그 사실을 **「앞으로」를 맡은 문서 쪽에** 적는 이유)
→ [doc-conventions.md](doc-conventions.md) §28.

**구현 없이 「낡은 기록만」 고치는 회차 — 묶인 `✅` 한 칸을 쪼개고 「완료」에 등급을 매긴다**
(🔴 **여러 부품을 한 칸에 묶은 상태 셀이 낡음의 단위다** — 상태 칸 값만 `⚠️ 부분 완료` 로 고치고 내용 칸은 무수정,
**행을 늘리지 말고 표 바로 뒤에 인용 블록 + 부품별 표**를 두며 **이번에 안 본 부품도 「확인 대상 아님」으로 행을 준다**.
한 행의 두 결함이 **같은 문서의 서로 다른 절**을 단일 소스로 가질 수 있다 ·
**코드로는 참이고 동작으로는 거짓인 문장**은 취소선 없이 「서술은 맞고 그 읽기는 틀린다」를 한 문장으로 적는다(§17-1 두 번째 사례) ·
🔴 **「완료」는 등급이다** — `로그 확인` / `실기 확인` 을 상태 칸에 붙이고 **「왜 로그까지만인가(그 단계는 화면을 바꾸지 않는다) · 화면 검증은 어느 단계가 대신했는가」**를 반드시 함께 적는다 ·
**단계 번호 없는 부수 수정은 행을 세우고 그 행의 본체는 「검증 방법 = 역할 구성」**이다(지난 실기가 반대 구성이라 그 경로를 타지 않았다 + 판정 기준을 로그 문자열로) ·
**「단계 N~M 미착수」 요약의 수선은 3부분**(더 이상 참이 아닌 것 + 🔴 **그래도 살아 있는 결론** + 새로 생긴 미검증)이고 **이웃 불릿은 확정 못 하면 고치지 않고 보고**한다 ·
🔴 **§28-8 에서 「다른 회차의 일」로 넘긴 그 한 줄이 이번 회차였다** — 넘길 때 누가 고칠지 적어 둔 것이 값을 했다 ·
인계 근거를 **재측정 가능 / 로그 발췌(메인 세션 귀속) / 커밋 해시(전달값)** 셋으로 갈라 적는다)
→ [doc-conventions.md](doc-conventions.md) §29.

**여러 단계 계획의 한 단계가 「구현·푸시됐는데 실기는 0건」인 회차**
(🔴 **`⚠️ 구현 완료 · 실기 미검증` 은 §29-3 의 두 등급보다 아래 칸**이고, 산출물은 라벨이 아니라 **같은 칸에 적는 재현 조건**이다 —
**무관한 것(역할 Host/Client)도 이유와 함께** 적지 않으면 다음 사람이 다시 따진다 ·
🔴 **미검증 2건의 실기 구성이 서로 다르면 한 번의 테스트로 함께 검증되지 않는다**고 **양쪽 자리에 모두** 적는다 ·
**결론은 살아 있는데 이유가 바뀐 문장**은 취소선 없이 **「바뀐 것은 이유뿐」**을 덧붙이고, 기능 이름이 아니라 **주장(`실호출처.*0건`)을 grep** 해 4개 문서를 찾는다 ·
🔴 **직전 회차가 「내 범위가 아니다」라고 적어 넘긴 낡은 줄은 그것을 범위에 가진 첫 회차가 닫고, 닫았다는 사실을 넘긴 자리에 적는다**(§29-5 의 후속) ·
**「씬·인스펙터 작업 0건」도 기록할 발견**이다 — guid 검색으로 배치를 먼저 증명하고 「`NetworkStatusUI` 와 같은 상태가 아니다」를 못 박는다 ·
**diff 로만 잴 수 있는 완료 판정은 git 없이 재측정 불가**하므로 **끝 상태 측정으로 바꿔 적고 둘을 갈라 표기**한다(인계 7번째 부류 = **측정 수단 자체가 내게 없다**) ·
**같은 이름의 무관한 메서드** 두 번째 사례 · **계획의 파일 표가 틀린 파일을 적고 바뀐 파일을 빠뜨린 경우**는 표를 고치지 않고 「계획과 달라진 점」에 적는다)
→ [doc-conventions.md](doc-conventions.md) §30.

**규칙의 「값」이 아니라 「적용 범위」를 좁히는 회차 — 「두 모드 모두」라는 전제가 박힌 자리를 전수 조사하는 법**
(🔴 **범위 조항이 없는 규칙은 이미 가장 넓은 범위를 주장하고 있다** — 좁히는 것은 정리가 아니라 **개정**이고, 개정 블록 첫 줄은 **「바뀌지 않은 것(값)」**을 먼저 말해야 한다 ·
🔴 **가장 찾기 어려운 자리는 「한 항목이 빠진 제외 목록」**이다 — 열거된 것은 전부 맞는데 **빠뜨린 것에 대해 긍정 주장**을 하고 있었다. 수선은 항목별로 「종전 그대로」와 「이번에 갈린 것」을 가르는 표 ·
**낱말 grep 은 언급을 찾고, 「멀티인데 느슨하게 쓴 문장」과 「두 모드 모두」는 문장을 읽어야 갈린다** — 같은 문장이 **이웃 불릿 덕에 멀티**인 자리와 **섹션 제목 때문에 모호**해진 자리로 판정이 갈렸고, **코드 관측인 문장은 정정 대상이 아니다** ·
🔴 **구현 공백을 같은 블록 안에 실측으로 적는다** — 「살아 있는 시작 자리를 센다」가 추론을 관측으로 바꾼다(호출부 0건인 정의에 속지 말 것) ·
**문서의 `(N차)` 서수가 하루 회차 공용이면 지어내지 말고 주제로 이름 붙인다** ·
**내 편집 때문에 낡은 행 번호는 고쳐 쓰지 않고 「개정 전 값」이라 적고 이름으로 가리킨다** ·
**판단 항목이 단계로 승격되면 글자를 뒤에 더하고 기각 분기 행은 남긴다**(그것이 승인의 근거였다) ·
**여러 조각이 섞인 낡은 문장에서 한 조각만 판정하라고 했으면 「다른 조각은 판정하지 않았다」를 문서 안에 적는다**)
→ [doc-conventions.md](doc-conventions.md) §41.

## 도구
- `python Tools/check_docs.py` — 리포지토리 루트에서 실행. 읽기 전용. **0건 확인 후 보고.**
  ⚠️ **`_Tasks/`·`_Logs/` 는 검사 범위 밖**이므로 방금 쓴 Task 문서는 이 0건이 검증한 대상이 아니다 — 보고에 그렇게 적을 것 → [doc-conventions.md](doc-conventions.md) §11.
  ⚠️ **0건은 「내가 편집한 문서」에 대한 것이고 「내가 말한 주장」에 대한 것이 아니다** — 문서가 정확한데 그것을 읽지 않아 생긴 실수는 이 도구가 영원히 0건을 낸다 → [doc-conventions.md](doc-conventions.md) §27-1.
- Keyed heal delivery versus visual continuity: observer-run identity despite shared keys, cross-clock/revision boundaries, server-only completed subsets, sparse ROOT/MOVE versus facing, payload Aim versus expected yaw, and source limitation versus observed cause → [doc-conventions.md](doc-conventions.md) §11, “Keyed heal delivery versus visual continuity”. Match details remain in the existing task. (2026-10-13 merge note: in `doc-conventions.md` that sub-section now sits at the very end of the file, after §58, because both branches appended at the same spot; it was written as the tail of §11 on main.)
- **git 명령 금지**(규칙 5). 변경 파일 목록은 `grep`/코드 실측으로 재구성한다.
  **[🔴 2026-10-06 correction — original kept: the line above is no longer accurate.** `CLAUDE.md` rule 5 was revised: a short list of read-only git commands is now allowed without being told (read the rule for the list — not copied here); every other git command still needs the user to name it. **Scope of this correction:** notes elsewhere in this folder that say "cannot be determined without git" / "I must not run git" / "cannot be re-measured without git" describe the situation *before* this date and are **not re-marked one by one** — what changed is that a read-only command can now measure those things. 🔴 **What did not change:** the lesson of the 2026-10-06 entry in `.claude/mistakes.md` — when it is ambiguous whether something is allowed, **ask first**; and a value handed over by another session is still quoted as handed over until I have re-measured it myself.**]**

## 자주 쓰는 실측 명령 (숫자를 문서에 적기 전 반드시 재확인)
```
grep -rn "Debug\.Log" Assets/_Project/Scripts --include=*.cs | wc -l     # 잔존(주석 포함)
grep -rn "LogEvent\.Unknown" Assets/_Project/Scripts --include=*.cs      # 0건 유지 확인
```
`GameLog` 호출은 **여러 줄에 걸치는 경우가 있어** 한 줄 정규식 grep 으로 세면 누락된다 →
파이썬으로 `GameLog\.(Ops|Dev)\.(Info|Warn|Error)\s*\(` 매치 후 뒤쪽 300자에서 인자를 읽어야 정확하다.

- 톤: 모든 프로젝트 문서는 **한국어 + 굵게 강조 + 근거 파일/라인/커밋 해시 명기**. 추정 표현 금지(CLAUDE.md 규칙 10).
- "과대 표기 금지" 관례 — 미검증 항목은 반드시 "미검증"/"보류"/"범위 밖"으로 라벨링한다.

### 2026-08-23 - Unit ActionSequence B3 v9 코드 게이트 문서 동기화

- v8 Android recoverable preflight 반복 뒤 v9 typed 후보/preflight, 동일 probe/final-stage seam, staged accounting과 lifecycle retire 보강이 구현됐다. Runtime/Editor Roslyn PASS, 독립 정적 QA P0~P2 없음.
- `planned`는 실제 commit attempt 직전, `committed`는 success 뒤에만 증가하고 END equality를 강제한다. recoverable history는 positive successful spatial commit에서만 clear한다.
- 후속으로 pre-merge Unity 메뉴 self-validation은 PASS했다. main 통합 뒤 재실행과 Android v9는 미실행이므로 B3는 `FAIL / OPEN`. `spatialFinalRecoverableRepaths`는 0 강제가 아니라 resolved/nonrepeat/no-cleanup coverage다. 영구 규칙과 Testcase는 변경하지 않는다.

### 2026-08-23 - B3 v9/main 문서 conflict 통합

- HEAD의 B3 v9 이력과 main의 `GameLog`·씬 무관 로그·종료 안전 이력은 모두 보존한다. pre-merge Unity self-validation PASS는 기록하되 통합 뒤 compile/self-validation/최종 QA와 Android v9 전까지 B3 `FAIL / OPEN`이다.
- 신규 증거는 Editor `_Logs/_editor/{date}/RuntimeLog.txt`, device `_Logs/{date}/{HH_mm}_logcat/RuntimeLog_device*.txt`; match 직전 buffer clear/종료 뒤 save, `Role=Host/Client + sharedSessionKey + schema` 결합, ambiguity fail-closed를 따른다.

### 2026-08-23 - B3 v9 최종 통합 정적 코드 게이트 동기화

- `origin/main` 60개 commit과 B3 v9 의미 병합 완료, unmerged 0·staged 최신 해결본 일치. main `GameLog`·`LogSessionOwner`·combat shutdown·`IsSpawned`·research 수정과 B3 이력을 모두 보존한다.
- post-merge Runtime/Editor Roslyn PASS와 독립 QA P0~P3 0만 코드 게이트 PASS로 기록한다. pre-merge `[UAS-DIAG]` PASS를 post-merge 결과로 재사용하지 않는다.
- 감사 계약은 최신 device anchor + Editor daily, role/shared key/production schema exact/전체 BEGIN·END identity/EVIDENCE·FAIL/source gate다. Android-safe terminal 26+5+1=32줄·최대 968 UTF-8 byte와 manifest 27개/초과 길이 fail-closed, adapter stateful 64/65·release `Conditional` 경계를 보존한다.
- 이 코드 게이트 기록 당시에는 post-merge 메뉴와 Android v9가 미실행이었다. 후속 실제 경기와 RootCrossAudit false-INCONCLUSIVE 교정 상태는 아래 항목으로 갱신하며, 공식 재감사 전 B3는 `FAIL / OPEN`이다. 영구 Unit 규칙은 계약 변화가 없어 수정하지 않는다.

### 2026-08-23 - RootCrossAudit false-INCONCLUSIVE 문서화

- 실제 `a0e690...8d8` Editor Host·Android Client는 MOVE full EVIDENCE·ROOT PASS, 수동 pose 49/49 match다. ROOT bucket 14/17 cross-peer equality가 false-INCONCLUSIVE를 만들었고 MOVE `startedAt` delta는 `.733149초`다.
- 진단기만 ROOT peer bucket equality 제거 + run 내부 invariant 유지 + validated MOVE `startedAt <=2.000초`로 교정했다. `2.000/2.001`, stable overlap, fail-closed, Play Mode 차단과 read/`IOException` INCONCLUSIVE를 함께 기록한다.
- Editor Roslyn PASS와 사용자 Unity SelfValidate/Analyze 미실행을 분리한다. 공식 실제 재감사는 OPEN이며 게임·서버 권위·로그 포맷·영구 규칙 변경 없음.

### 2026-08-20 - Unit ActionSequence B3 v8 코드 게이트 문서 동기화

- 완료 표현은 “v8 구현·Runtime/Editor Roslyn·독립 QA 코드 게이트 PASS”로 제한한다. Unity 메뉴 self-validation과 Android 실기가 미실행이므로 B3 전체는 `FAIL / OPEN`이다.
- 불변식은 `checkpoint 소비 ≠ 공간 타일 도착`이다. sampled Root 경계 전이 전체를 preflight한 뒤 staged `Prepare → publish → commit`으로 원자 반영하고, ReducerAuthoritative 직접 `ProcessStep`은 금지하며 Legacy rollback은 보존한다.
- 규칙 문서는 이미 이 계약으로 정정돼 추가 변경하지 않았다. Task Research/Plan, Log Round 8, 상태 3문서와 관련 MEMORY만 동기화하고 Testcase는 생성하지 않는다.

---

## Testcase.md 규칙 (자주 헷갈림)
- WORKFLOW.md [5-1]: **사용자가 명시적으로 지시했을 때만 작성.** 먼저 제안하는 것도 금지.
- 따라서 문서 갱신 요청을 받아도, TC를 지시받은 적 없으면 **Testcase.md를 새로 만들지 않는다.**
  대신 Plan/Research 하단 결과 섹션에 "Testcase 미작성 — 사용자 미지시" 사유를 남긴다.

- Completion update pattern: append task `Plan.md` completion result, add PASS results to task `Testcase.md`, update `PROJECT_STATUS.md`/`ROADMAP.md` progress sections from in-progress to complete, and replace the `WORK_HISTORY.md` in-progress entry with completed device verification results.
- Keep stale unverified account cleanup as a long-term policy item, not part of the completed client flow slice.

### 2026-07-20 - 유닛 전투 규칙 문서 구조 개정

- `GameSystemRules_Units.md`는 게임플레이 불변 조건, 신규 `GameSystemRules_UnitCombatSynchronization.md`는 멀티플레이 복제·시간·순서 계약, 신규 `Assets/UnitCombatAssetMatrix.md`는 25종 구현·에셋 감사 상태를 담당한다.
- `GameSystemRules.md`, `AGENTS.md`, `CONTEXT.md`, TDD, StatsReference, PROJECT_STATUS, ROADMAP, WORK_HISTORY와 작업 Research/Plan을 한 배치로 동기화했다.
- 과거 완료 기록은 삭제하지 않고 Legacy 이력으로 보존하되 현재 상태 표에서는 v2 재검증으로 명시한다. 문서 설계 완료와 런타임 완료를 혼동하지 않는다.
- 신규 문서 링크와 변경 문서의 로컬 Markdown 링크를 검사했고 `git diff --check`를 통과했다.

### 2026-07-22 - main 반영 후 유닛 전투 문서 재동기화

- InfernoSpirit·QuakeSpirit의 Legacy 구현 사실과 규칙 v2 완성도를 반드시 분리한다. 피해 기능/로그 PASS를 ActionSequence·표현 동기화 Complete로 승격하지 않는다.
- QuakeSpirit 스탯은 25번째 항목으로 추가됐지만 기본 Attack marker는 여전히 없고 1.00초 값은 placeholder다. Inferno는 marker 0.50초/설정 1.15초 불일치가 남는다.
- 상태 문서의 오래된 “Quake/Inferno 미구현”, “Quake UnitStats 누락” 문구를 현재 상태로 교정하고 과거 기록은 날짜가 있는 Legacy 이력으로만 보존한다.

### 2026-07-27 - Unit ActionSequence A2 완료 문서 동기화

- A2 완료는 “서버 권위 pose 관측 seam PASS”로만 기록하고 이동/공격/Impact 세 증상 해결이나 v2 권위 전환 완료로 확대하지 않는다.
- 로그 종료 당시 Impact 전 in-flight 회차는 누락으로 세지 않는다. 이번 Host 수치는 schedule 429 / dispatch 428, in-flight 1이며 완료 회차 누락·중복 0이다.
- 규칙·TDD의 계약 변경은 없었다. 기존 서버 권위와 Legacy writer/emitter를 유지한 구현·검증 상태 변경이므로 Task Research/Plan, PROJECT_STATUS, ROADMAP, WORK_HISTORY와 관련 에이전트 MEMORY만 갱신했다. 사용자 요청으로 생성된 Testcase.md가 없어 새로 만들지 않았다.

### 2026-07-27 - Unit ActionSequence B0 완료 문서 동기화

- B0는 “read-only Visual Root migration readiness PASS”로만 기록한다. 50개 프리팹의 실제 migration, Presentation seam, writer 전환이나 세 동기화 증상 해결 완료로 확대하지 않는다.
- 결정성 근거는 연속 두 dry-run의 50/50, errors 0, assetsModified 0과 동일 aggregate manifest SHA-256이다. 최초 불안정 해시는 임시 native bookkeeping을 포함한 진단기 문제였고 NGO 의미 설정 allowlist로 교정했다.
- 계약·게임플레이 수치 변경이 없어 GameSystemRules/TDD/GDD는 무수정이다. Task Research/Plan, PROJECT_STATUS, ROADMAP, WORK_HISTORY와 game-programmer/project-orchestrator/qa-tester/document-manager MEMORY를 갱신했다. Testcase는 사용자 요청이 없어 생성하지 않았다.
- 다음 상태는 B1 50개 프리팹 원자적 migration이며, 완료 문구에는 NetworkObject/NetworkTransform 식별자 보존·부분 저장 0·rollback·2회차 diff 0 검증 전까지 “Root 분리 완료”를 쓰지 않는다.

### 2026-07-27 - Unit ActionSequence B1 문서 동기화

- 2026-07-27 당시 B1은 `asset migration + journal completed + Apply 재실행 NO-OP`까지만 PASS로 기록했다. 후속 rollback 판정은 아래 2026-07-29 항목을 따른다.
- 신규·교체 프리팹 영구 계약은 `GameSystemRules_UnitCombatSynchronization.md`의 `NET-ROOT-004`, 실무 체크리스트는 `Assets/UnitCombatAssetMatrix.md`, 구현 검증은 `ValidateUnitCombatSetup.cs`가 담당한다.
- 기존 50개용 `SetupUnitVisualRoots.Apply`는 일회성 migration이다. 신규 프리팹은 migrated 템플릿으로 만들고 UnitType/Blue·Red pair/Matrix/validator 고정 roster·종족·VFX 기준선을 함께 갱신한다.
- 현행 validator 계약에는 파일명, direct identity VisualRoot, root projector, root Animator/Renderer 0, Animator Root Motion off와 Animator별 동일 GO relay가 포함된다. Collider는 B1 검증 범위가 아니다.
- ROADMAP의 과거 `SetupNewUnitPrefabs.cs` 참조는 실제 파일이 없으므로 Legacy 이력으로 표시하고 현행 authoring 권위를 명시한다.

### 2026-07-29 - Unit ActionSequence B1 rollback 문서 동기화

- B1 rollback은 graceful index 0/24/49와 crash index 24 별도 복구를 구분해 기록한다. graceful 공통 근거는 `JournalRecovered=true`, `VerifiedFileCount=100`, `InitialAnalyzerPassed=true`이고 crash는 복구 전 mismatch/VisualRoot/projector 25건과 복구 후 100/100을 함께 남긴다.
- primary Unity compile Tundra success와 `[UAS-DIAG]` self-validation PASS는 보조 검증으로 기록한다.
- Android 1대와 Unity Editor counterpart의 역할교대 Host/Client `[UAS-ROOT-POSE]` runtime smoke와 Blue/Red 교차 감사가 pending이므로 B1 overall은 OPEN, B2 시작 금지 문구를 유지한다.
- Task Plan, PROJECT_STATUS, ROADMAP, WORK_HISTORY와 project-orchestrator/game-programmer/qa-tester/document-manager MEMORY를 동기화했다. 규칙·코드·프리팹 계약은 변경하지 않았다.

### 2026-07-29 - Unit ActionSequence B1 Collider 가정 제거 재교정

- 2026-07-27 B1에서 근거 없이 추가된 Collider 존재·배치 가정은 B1 범위가 아니다. optional/root-only 같은 대체 계약도 만들지 않고 Rule/TDD/AssetMatrix/상태 문서와 MEMORY에서 제거한다.
- B1 권위는 network component placement, identity VisualRoot, root Animator/Renderer 0, projector/ref, Root Motion off, Animator별 relay, 서버 single-writer와 client Simulation Root write 금지다.
- 최종 실기 권위는 Android 1대와 같은 코드 리비전의 Unity Editor counterpart가 역할교대하는 두 경기다. Match A는 Editor Host Blue file + Android Client Red Logcat, Match B는 Android Host Blue Logcat + Editor Client Red file을 짝지어 분석한다.
- 각 경기에서 sharedSessionKey 동일·available, role/isFlipped, 180초 내 Blue/Red·2 types·2 moved units·3초 stable, 양쪽 END coverage PASS/errors 0과 외부 stable cross-audit를 확인한다. Windows/Standalone build는 사용하지 않으며 Android 2대는 release E2E·성능·호환성 권장 항목이지 B1 필수는 아니다.

### 2026-07-30 - Unit ActionSequence B1 최종 문서 동기화

- Match A/B 역할교대 root-pose 교차 감사에서 pose mismatch 0과 양쪽 로컬 PASS를 확인해 B1을 COMPLETE로 전환했다. 다음 구현 게이트는 B2 서버 이동·SimulationFacing Shadow다.
- 규칙·TDD·Asset Matrix의 현행 NetworkTransform 계약은 서버 권위/canonical world-space, `Interpolate=true`, `PositionLerpSmoothing=false`다. 전체 보간 비활성화로 기록하지 않는다.
- B1 완료는 Simulation/Visual Root, migration·멱등성·rollback과 안정 pose 수렴 범위다. 공격 방향·Impact/피해 시점·result seam·권위 전환·25종 멀티 QA는 미완료다.
---

## 문서 정합성 검사기 `Tools/check_docs.py` (2026-08-13 등록)
- 문서 수정을 마치면 리포지토리 루트에서 `python Tools/check_docs.py` 실행 → **0건 확인 후 보고**. 읽기 전용이라 문서를 고치지 않는다. 이 스크립트 자체는 수정 대상이 아니다.
- 검사 5종: 규칙 번호 결번 / 깨진 파일 링크 / 실재하지 않는 규칙 번호 / **섹션명 없는 모호한 참조** / 괄호 병기 내용과 규칙 제목 불일치.
- `GameSystemRules_UI.md`·`GameSystemRules_Buildings.md`는 **섹션마다 규칙 번호가 1부터 반복**된다. 참조할 때는 **H2 제목 전체**를 그대로 붙여야 검사 [4]를 통과한다
  (`MistShrine 규칙 21` ✗ → `MistShrine 물안개 힐 시스템 규칙 21` ✓ / `랠리포인트 규칙 2` ✗ → `랠리포인트 시스템 규칙 2` ✓).
- **규칙 번호 자체는 절대 재배열 금지** — 코드 주석 519곳·과거 Task 문서 1,102곳이 참조 중. 고칠 대상은 항상 참조하는 쪽.
- 검사 [4]는 같은 줄에 섹션명이 있기만 하면 통과하므로 **엉뚱한 섹션명도 통과한다.** 통과가 목적이 아니라 정확한 섹션 지정이 목적 — 문맥으로 확정 못 하면 손대지 말고 보고(CLAUDE.md 규칙 10).
- 등록 위치: `CLAUDE.md`(문서 시스템 절) · `WORKFLOW.md` [11]-③ · `AGENTS.md`(작업 사이클 표) · `.claude/agents/document-manager.md`(담당 표 + "문서 정합성 검사" 절 + 완료 체크리스트).

---

## GameSystemRules 문서 수정 판단 기준
- 버그 수정이 **기존 규칙을 코드가 다시 준수하도록 맞춘 것**이면 → **규칙 문서 변경 불필요.**
  대신 상태 문서(PROJECT_STATUS/WORK_HISTORY)에 "규칙 문서 변경 없음(코드가 규칙을 다시 준수)"를 명시해 다음 사람이 재검토하지 않게 한다.
- 규칙 자체가 없거나 틀렸을 때만 규칙 신설/수정 → 이는 **설계 결정**이므로 사용자 승인 필요(CLAUDE.md 규칙 6·12). 임의로 새 규칙 번호를 추가하지 말 것.

---

## 알려진 문서 간 정합성 함정
- `AGENTS.md` 체크리스트는 "항상 PROJECT_STATUS/ROADMAP/WORK_HISTORY"를 요구하지만,
  호출 에이전트가 전달하는 대상 목록에서 `.claude/MEMORY.md`(공용)가 누락되는 경우가 있다.
  → 범위 밖 문서는 임의로 고치지 말고 **최종 보고에서 누락 가능성을 지적**한다.
- `.claude/MEMORY.md`와 project-orchestrator MEMORY의 경로 표기는 Windows 절대경로(`d:/Dmain/...`)로 되어 있다.
  실제 작업 환경 경로와 다를 수 있으나 **사용자 로컬 기준 표기이므로 임의 수정 금지.**
- game-programmer `MEMORY.md`는 이미 200줄을 넘어섰다(2026-08-08 기준 300줄+).
  새 항목은 **"최근 작업" 맨 위에 5줄 이내로** 넣고, 상세는 토픽 파일(`gameplay-systems.md` 등)로 보낼 것.
  토픽 파일에 이미 "구조적 취약점" 목록이 있으면 **중복 서술 대신 해당 항목을 취소선+"수정 완료"로 갱신**한다.

---

## 작업 이력(문서 관점)
- 2026-08-08 랠리포인트 BlockingOverlay 잔존 버그 — 문서 갱신 7건 수행. 규칙 문서(UI 규칙 5 / 건물 랠리 규칙 2)는 변경 불필요로 판정.
  후속 제안(미반영): UI 규칙 5에 "조준 모드 진입으로 팝업만 숨기는 경로는 `HideBlockingOverlay()` 짝 호출 필수 + `Close()` 우회 경로는 참조 카운터 직접 반납" 문장 추가 — 동일 결함이 스킬 패널·랠리 2회 발생했으므로 규칙 명문화 가치 있음(사용자 승인 필요).
## 인계받은 수치가 실측과 어긋난 사례 (2026-08-18)
- 인계 메모의 **`system` 문자열 분포**(Network 163 등, 합 262)가 실측(Network 273 · Auth 46 · Bootstrap 26 · UI 22 · Cloud 11 · Factory 7 · Audio 4 · HexGrid 1 · Input 1, 합 391)과 **달랐다.**
  → **문서에 옮겨 적지 않고 사용자에게 보고**했다. 인계 수치는 항상 재실측한다.
- 인계 메모의 *"클래스명이 계획과 달라졌다"* 는 항목은 Plan 이 언급한 클래스 13종을 전수 조회해도 **특정할 수 없었다** → 추정하지 않고 그대로 두고 보고.

## 🔴 죽은 경로는 문서가 아니라 **설정 파일**에 숨어 있었다 (2026-08-20 후속)
에이전트 정의 6개(`.claude/agents/*.md`)를 고치고 *"잔존 0건"* 이라고 적었지만, **`.claude/settings.json` 8행 `SessionStart` 훅**이
`cat "d:/Dmain/dev/Portfolio/Hexiege/Hexiege/CLAUDE.md"` 였다 — **매 세션 시작마다 실패해 절대 규칙 자동 로딩이 죽어 있었다.**
> **교훈:** `.md` 만 grep 하고 "정리 끝"이라고 쓰지 말 것. **`.claude/` 전체를 확장자 구분 없이** 훑는다 — `grep -rn "Dmain\|C:.Users\|D:/dev" .claude/`
- **JSON 을 고친 뒤엔 반드시 파싱 검증**: `python -c "import json;json.load(open('.claude/settings.json'))"`
- `Edit` 의 `old_string` 끝에 **공백을 흘리면 본문 공백이 지워진다**(실제로 `-c \"import` 의 공백 1칸을 날렸다가 복구). 문자열 경계는 공백까지 확인할 것.
- **의도적으로 남기는 `Dmain` 2건**: ① `project-orchestrator/MEMORY.md` 239행의 **금지 예시** ② 이 파일의 사고 기록. `_Tasks/` 의 `D:/Projects/...` 는 **과거 기록이라 소급 수정하지 않는다.**
- 서브에이전트 위임 규약처럼 **"다른 에이전트에게 넘길 형식"을 지시하는 문장**은 죽은 경로의 **증식원**이다. 경로 표기 규약이 적힌 자리를 따로 찾아볼 것.

## 과거 기록의 수치를 정정할 때 (2026-08-20 확립)
**원문 보존 방침과 「정정 반영」 요구가 충돌한다.** 해법은 **삭제·수정이 아니라 덧붙이기**다.
과거 항목의 문장은 **그대로 두고**, 바로 뒤에 `**[🔴 YYYY-MM-DD 수치 정정 — 원문은 그대로 두고 덧붙인다: …]**` 를 붙인다.
취소선은 **항목 전체가 무효가 됐을 때만** 쓰고, 숫자 하나가 정밀해진 경우에는 쓰지 않는다.
- 실사례: 종료~디스폰 위험 구간을 **`27ms` 단일값**으로 적어 온 3문서(`PROJECT_STATUS`·`ROADMAP`·`WORK_HISTORY`)에
  **6~41ms**(4회 실측 25/27/41/6) 정정을 덧붙였다. 근거 `_Logs/_editor/2026-08-19/RuntimeLog.txt` 255·692·874·1398행 부근.
- **코드 주석의 같은 표기는 고치지 않는다** — 코드는 문서 작업의 범위가 아니다(규칙 6). 남아 있다는 사실만 문서에 적는다.

## 「실기 미검증」을 완료 항목에 붙이는 형태 (2026-08-20)
`✅ 완료` 와 `⚠️ 실기 PASS` 는 **다른 말**이다. 정적 확인만 한 작업은 **`⚠️ 코드 적용 완료 · 실기 미검증`** 으로 적는다.
그리고 **재현 0회인 예방 수정**은 아래 3가지를 반드시 병기한다 —
① 재현 횟수(0회)와 비교 대상(같은 부류가 2회 터진 사례) ② **그럼에도 고친 이유** ③ **고쳐졌음을 적극적으로 보일 수 없다**는 사실과, 대신 실기에서 볼 것(**「멀쩡하던 것이 망가지지 않았는가」**).

## 실측 명령 추가 (2026-08-20)
```
grep -c "\.Subscribe(" Assets/_Project/Scripts/Infrastructure/Network/*.cs   # 이벤트 구독 파일 특정
tr -cd '{' < <파일> | wc -c ; tr -cd '}' < <파일> | wc -c                     # 중괄호 균형(전후 비교)
```
`LogEvent` 멤버 수는 **한 줄 grep 으로 세지 말고** `Application/Interfaces/ILogSink.cs` 의 `public enum LogEvent` 본문을
파이썬으로 파싱해 센다(주석 제거 후 쉼표 분할). 2026-08-20 실측 **37개**.
**[🔴 2026-09-14 추가 — 원문 유지]** 같은 방법으로 재측정: 2026-09-08 **41개** → 2026-09-14 **46개**(무작위 맵 3단계 E 의 맵 전송 키 5종). 수치는 **덮어쓰지 말고 이렇게 덧붙인다**(`.claude/MEMORY.md` B-7).
`LogRules.md` **1.5 끝의 개정 블록은 누적**된다(37 → 41 → 46). 규약: **앞 블록의 숫자는 그 시점의 값이라 그대로 두고, 현재 개수는 맨 마지막 블록이 답한다** — 새 블록에 그 한 줄을 이어 적는다. 머리말 형태는 `> **<무엇> 신설 — 멤버 ~~N개~~ → M개 (날짜 · 커밋 \`해시\`)**` 이고, **커밋 전 작업 트리라 해시가 없으면 지어내지 말고 단계 표기(예: `3단계 E`)로 대신한다**(CLAUDE.md 규칙 10 · 규칙 5 로 git 실행 불가).
- **`return` 문 개수 비교는 오탐이 난다** — 주석이 인용한 `` `if (IsServer) return;` `` 문자열까지 잡힌다(`NetworkTileSync` 2→4). 숫자를 그대로 옮기기 전에 해당 줄을 눈으로 확인할 것.

### 이 부류 작업의 안전 절차 (실제로 이렇게 했다)
1. `Read` 로 **전체를 먼저 읽는다**(그래야 무손상 판정의 기준선이 생긴다).
2. `Edit` **순수 삽입** — 기존 줄은 한 줄도 손대지 않는다. `Write` 금지.
3. `wc -l` 로 **작업 전후 행수**를 보고하고, **삽입 구간을 제거하면 원문과 완전 일치**함을 파이썬으로 증명한다:
   `rest = lines[:31] + lines[44:]` → 길이와 양 끝 줄이 원문과 같은지 확인. (`.claude/MEMORY.md` 108 → 121행, 삽입 13행)
- **위치**: 상단부(`## 절대 규칙 참조` 앞). 다만 **기존 절 순서를 재배치하지 않는다**(재배치는 순수 삽입이 아니다).

### git 결과를 문서에 옮길 때 (규칙 5 + 규칙 10 동시 충족)
나는 git 을 실행할 수 없으므로 **커밋 해시·증감 행수는 호출 세션이 전달한 값**이다.
**[🔴 2026-10-06 correction — original kept: 「git 을 실행할 수 없으므로」 is no longer accurate** (`CLAUDE.md` rule 5 now allows a short list of read-only git commands). **A commit hash or a line-count delta may now be re-measured with a read-only command; once re-measured it is a value I measured, not one handed over.** Until I do, it stays 「전달받은 값」 and the 「`※ 근거 구분`」 line is still required.**]**
→ 문서에 **`※ 근거 구분(규칙 10):` 한 줄**을 붙여 **내가 직접 실측한 값**(행수·파일 수·링크 상태)과 **전달받은 값**을 갈라 적는다. 섞어 적으면 나중에 재검증할 자리를 못 찾는다.

## 🔴 소실분 복구는 "되돌리기"가 아니라 "유일본 고르기"다 (2026-08-21 실행)

2026-08-17 `-378행` 을 복구할 때, **457행 원문을 통째로 되돌리지 않았다.** 되돌리면 같은 내용이
여러 문서에 갈라져 **다음 정리 때 또 지워진다**(그게 애초의 손실 원인이다).
- **항목별 판정 절차**: 핵심 식별자(클래스명·에셋 경로·상수·메뉴 경로)를 뽑아
  `Assets/_Project/Docs/**` · `.claude/**` · `CLAUDE.md` · 토픽 파일 전부에 grep →
  **어디에도 없으면 유일본만 복구**, 있으면 **복구하지 않고 그 위치를 보고에 적는다.**
- **실적: 457행 중 유일본은 7건뿐이었다.** 나머지는 전부 다른 문서에 살아 있었다.
- **`_Tasks/` · `_Logs/` 는 원본으로 치지 않는다** — 이력 아카이브라 에이전트가 찾아가지 못한다.
  grep 할 때 `grep -v "_Tasks/\|_Logs/"` 로 **살아 있는 출처만** 센다(이 구분이 판정을 가른다).
- **유일본은 `MEMORY.md` 가 아니라 토픽 파일로 보낸다**(`.claude/MEMORY.md` 「Agent Memory Management Rules」 C-8 인덱스 원칙). 그리고
  **어느 토픽에 넣었는지 인덱스 한 줄 설명에 반영**한다 — 안 하면 방금 고친 고아 토픽 문제를 재생산한다.
- **한 블록에 유일본과 중복이 섞여 있으면** 맥락 유지를 위해 블록째 복구하되
  **어느 줄이 유일본인지 주석으로 명시**한다(판정을 확신 못 하면 복구 쪽 — 중복은 지울 수 있지만 소실은 못 되돌린다).
> **검증 한 줄:** 복구 후 **폴더 총 행수가 늘어야** 한다. 2,411 → **2,517행(+106)**, `MEMORY.md` 92 → 132행.

### 인덱스 복원 시 설명 문구 병합 (2026-08-21)
옛 인덱스를 되살릴 때 **현행 설명이 더 정확한 항목이 있다.** 기계적으로 옛 문구로 덮지 말고 **병합**한다.
- 실사례: `network-infra.md` — 현행의 `_combatStopped`(종료 시 서버 틱 정지) 설명 **+** 원문의 "Phase 1~8 범위"를 합쳤다.
- 옛 인덱스보다 **나중에 생긴 토픽**은 목록에 없다 → 복원 후 **폴더 실물과 대조**해 누락을 채운다
  (이번엔 `logging.md`·`skill-aim-coordinate.md` 2개가 그랬다: 16 → 18).

## 🔴 「분산」 작업의 진짜 목적은 행수가 아니라 **오해 제거**다 (2026-08-24 실행)

`qa-tester` 502 · `project-orchestrator` 325 · `game-design-lead` 254 를 「인덱스 + 토픽」으로 나눴다.
**착수해 보니 행수는 부차적이었다.** `project-orchestrator/MEMORY.md` 에 **「프로젝트 현재 상태」라는 똑같은 제목의 절이 7개**
(2026-08-08 / 07-31 / 06-23 / 04-13 / 04-06 / 03-26 / 「이전 상태 (2026-03-19)」)나 있었고,
**에이전트가 2026-03-19 를 현재로 읽을 수 있었다.** 총괄이 위임 시 「현재 상태 요약」을 넘기므로 오해가 전파된다.
- **판단 기준: 제목이 시간에 대해 거짓말하는가.** 「현재 상태 (과거 날짜)」·「Current branch: …」 같은 문구가 그것이다.
- **남기는 절은 제목에 기준일을 박는다** — `프로젝트 현재 상태 — 기준일 2026-08-08 (이 절만이 현재 상태다)`.
- **아카이브 파일 서두에 "현재 상태는 `MEMORY.md` 를 보라"를 반드시 쓴다.** 날짜 역순 정렬.
- 옮길 때 **본문은 한 글자도 고치지 않고**, 바꾼 것은 **오독되던 절 제목뿐**이라고 보고에 명시한다.

### 대량 이동의 안전 절차 (2026-08-24 확립 — 2026-08-17 `-378행` 과 같은 모양의 작업)
1. **작업 전에 `python Tools/check_docs.py` 로 기준선(0건/EXIT=0)을 먼저 찍는다.**
2. 목적지 파일은 **새 파일이면 생성, 기존 파일이면 append 전용**. `MEMORY.md` 는 **`Read`→`Edit` 만**.
3. **이관 직후 파이썬으로 대조**: 원본의 비어 있지 않은 모든 행이 목적지에 있는가 → 누락 0건 확인.
   `miss=[i for i in moved if L[i-1].strip() and L[i-1] not in set(dst.split('\n'))]`
   이걸 **삭제 Edit 을 시작하기 전에** 돌린다(원본이 아직 온전할 때만 기준선이 성립한다).
4. 삭제는 `Edit` 의 `old_string` 에 지울 블록 **전문**을 넣는다. 오타가 나면 **Edit 이 실패할 뿐 손실은 없다** —
   그래서 스크립트로 파일을 통째로 다시 쓰는 것보다 안전하다. 350행이면 350행을 그대로 옮겨 적는다.
5. **`---` 구분선·빈 줄은 아카이브로 안 따라가므로 폴더 총합이 조금 줄 수 있다.** 실제로 qa-tester 가 -7행이 됐고
   **인덱스 절(+11행)을 넣어 +4 로 돌려놨다.** 검사 `[7]` 은 임계값 0이라 이 -7 도 실패로 잡힌다 — 인덱스를 **마지막에** 넣고 재확인할 것.
6. 실적: qa-tester 756 → 760 · project-orchestrator 549 → 592 · game-design-lead 254 → 285(본체 502→167 · 325→115 · 254→97).

### 검사기는 5종 → 7종 (커밋 `3370daf4`)
`[6]` 인덱스 미링크 토픽(고아) / `[7]` 에이전트 폴더 총합 행수 감소(임계값 0, 기준값 `.claude/agent-memory/_baseline.json`).
- **`_baseline.json` 은 직접 편집하지 않는다.** 갱신은 `--update-baseline` 뿐이고 **증가 방향일 때만**. 감소 반영은 사용자 승인 + 사유.
- 「검사 5종」이라 적힌 자리는 **3곳**이었다: `WORKFLOW.md` [11]③ · `AGENTS.md` 도구 표 · `.claude/agents/document-manager.md`.
  → **도구를 고치면 그 도구를 서술한 문서를 전부 grep 한다**(`grep -rn "5종\|검사 항목\|check_docs"`). `CLAUDE.md` 100행은 항목 수를 안 적어서 낡지 않았다.
- `[6]` 의 `known_orphans` 에 있던 `project-orchestrator/roadmap-3d.md` 는 인덱스에 링크해 해소했다.
  **예외 목록에서 뺄지는 내가 정하지 않고 보고한다**(그 파일은 내 편집 대상이 아니다).

### 🔴 죽은 윈도우 경로 — 마지막 잔존은 `.claude/` 밖에 있었다 (2026-08-24)
2026-08-20 에 `.claude/agents/*.md` 6개 + `settings.json` + `.claude/MEMORY.md` 를 정리하고 *"잔존 0건"* 이라 적었는데,
**`AGENTS.md` 116행 · 155행에 2건이 더 남아 있었다**(116행 「에이전트 메모리」 표 마지막 행 = 행 전체가 `C:\Users\rmsep\.claude\projects\...\memory\`,
155행 「완료 후 업데이트 체크리스트」 마지막 행의 경로). 못 찾은 이유는 두 가지다 —
① **찾던 문자열이 달랐다**: 그동안 `Dmain`·`D:/dev` 로만 훑었는데 이 둘은 `C:\Users\rmsep` / `C:/Users/rmsep` 였다.
② **찾던 위치가 달랐다**: `.claude/` 하위만 봤는데 `AGENTS.md` 는 **리포지토리 루트**다.
> **전수 명령(둘 다 필요):** `grep -rn "Dmain\|D:/dev\|C:.\\\\Users\|C:/Users\|c:/Users" . --exclude-dir=Build_BackUpThisFolder_ButDontShipItWithYourGame --exclude-dir=.git`
- **행 전체가 죽은 경로면 삭제, 조건은 살아 있고 경로만 죽었으면 교체.** 116행은 삭제(내용이 경로뿐), 155행은 `.claude/MEMORY.md`(공용)로 **교체**했다 — 「모든 작업 완료 후 갱신」이라는 조건 자체는 유효하므로 지우면 지시가 사라진다(갱신 규칙 3).
- `WORK_HISTORY.md` · `ROADMAP.md` · `_Tasks/` 의 `C:\Users` 매치는 **"이 경로를 지웠다"고 적은 기록**이라 그대로 둔다.

### 🔴 검사 [7] 은 감소를 실제로 잡아낸다 — 그리고 기준값 갱신이 수동인 것이 요점이다 (2026-08-24 실증)
`qa_history.md` 중복 절 12행을 지우자 `[7]` 이 **qa-tester 756 → 754 (-2행), 파일 3개 → 3개**로 **즉시 실패(EXIT=1)** 시켰다.
- **자동 갱신이었다면 이 감소가 조용히 새 기준이 됐을 것**이다. `--update-baseline` 로만 내려가므로 **"이 삭제는 의도된 것"이라는 판단을 사람이 하도록 강제**된다.
- ⚠️ **기준값이 낡아 있으면 감소 폭이 왜곡된다**: baseline 은 2026-08-21 의 756 인데 직전 라운드 이관으로 실제는 **760** 이었다(증가분 미반영). 그래서 실제 삭제는 **-6행**인데 `[7]` 은 **-2행**으로 보고했다. → **증가 방향 갱신을 미루지 말 것.**
- `--update-baseline` 은 **`change_log` 에 사유를 자동으로 쓰지 않는다** — 감소 반영 시 사유가 필요하면 그 사실을 보고한다(이 파일은 내 편집 대상이 아니다).

## 🔴 「미검증 해소」 작업은 **해소 범위를 갈라 적는 것이 본체다** (2026-08-24 확립)

커밋 `bcf45ec1`(가드 8곳)의 「⚠️ 실기 미검증」을 해소하라는 요청이었다. **인계문은 「통과」였지만 실측하니 부분 해소였다.**
- **8곳 중 서버 발화가 로그에 남은 것은 2곳뿐**이었다 — 나머지 6곳은 *가드에 로그를 0건 추가한다*(Plan §6-4)는 설계 때문에 **호출당 로그가 없어 셀 수 없다.** 결함이 아니라 **그 설계의 대가**이므로 그렇게 적는다.
- 그래서 표기를 **`✅ 실기 PASS` 가 아니라 `✅ 회귀 없음 · ⚠️ N곳 발화 확인 불가`** 로 했다. 「해소」와 「완전 해소」는 다른 말이다.
> **절차:** 「미검증」을 지우기 전에 **그 항목이 주장하던 것을 한 줄씩 세로로 늘어놓고**, 이번 근거가 **어느 줄까지 닿는지** 표로 만든다. 닿지 않는 줄은 **원문의 경고를 그대로 살려 둔다.**

### 🔴 인계 수치는 **논지까지 틀릴 수 있다** — 숫자만 고치고 끝내면 안 된다 (2026-08-24)
2026-08-18 사례는 *숫자가 틀린* 경우였는데, 이번엔 **숫자가 맞는 문단의 결론이 틀렸다.**
인계문의 「재경기 — `_combatStopped` 리셋 정상」은 경기별 건수(137/129/359)가 맞았는데도 **결론이 성립하지 않았다** —
가드가 `if (!IsSpawned || !IsServer || _combatStopped) return;` 이고 **2·3경기 에디터가 클라이언트**라 `!IsServer` 에서 먼저 반환된다.
즉 **그 플래그는 평가된 적이 없다.** 문서에는 「검증됨」이 아니라 **「미검증 유지 + 재확인 조건」**으로 적고 `ROADMAP` 에 항목을 새로 세웠다.
- **판별법:** 인계문이 *"X 가 정상 동작했다"* 고 하면 **X 를 실행하는 코드 경로를 열어 조건문을 읽는다.** 로그 건수는 **그 경로가 돌았다는 뜻이 아닐 수 있다.**
- 이것은 `.claude/MEMORY.md` MistShrine 교훈 ①(*"판정 로직은 그 로직이 실제로 실행되는 조건까지 확인할 것"*)의 **문서 작업판**이다.
- 실측이 어긋난 3건(유닛 사망 건수 · 재시도 대기 *"30ms"* → 0.01~0.06초 · 로그 문자열의 `| IsServer=True` 접미 유무)은 **실측값으로 쓰고 「인계값 → 실측값」 대조표**를 문서에 남겼다.

### 로그 회차끼리 비교할 때 — **역할 구성을 먼저 맞춘다** (2026-08-24)
`[WARN]` 1,099건이 08-24 로그에만 있고 08-19 로그에 0건이라 *"이번에 생겼다"* 로 읽혔지만,
**08-19 는 3경기 내내 호스트**(`IsServer=False` 스폰 0건)였고 그 경고는 **클라이언트 전용 경로**의 것이었다.
**차이는 "코드가 바뀐 것"이 아니라 "기록한 쪽이 바뀐 것"이다.** → 회차 비교 전에 `grep -c "네트워크 스폰 | IsServer=False"` 로 구성을 센다.
- 이런 발견은 **「알려진 현상(정상 동작)」 성격으로** 적고, **다음 사람이 같은 오판을 하지 않도록 함정 자체를 문단으로 남긴다**(사용자 지시).
- 실측 명령: `grep "\[WARN\]" <로그> | sed 's/^\[[0-9:.]*\] \[WARN\] //' | sed 's/|.*//' | sort | uniq -c | sort -rn` — **문구별 분류가 먼저**다.

### `_Tasks/Plan.md` 사후 갱신 — §13 다음은 §14 (2026-08-24)
「§13-4 실기 미검증」 절이 있는 Plan 에 결과를 반영할 때는 **본문을 지우지 않고**
① §13-4 **맨 앞에 `> [✅ 날짜 해소 …]` 인용 블록**으로 해소 표시만 덧붙이고(범위가 부분이면 **어디까지인지 그 블록에 적는다**)
② 문서 끝에 **`## 14. 실기 검증 결과 (날짜 추가)`** 를 append 한다. 서두는 **자연어 설명**(규칙 13), 이어서 세션 구성표 · 핵심 지표 · **인계값 대조표** · **해소되지 않은 것**.

## 🔴 `.claude/mistakes.md` — AI 실수 누적 기록 신설 (2026-08-24)

**자동 주입되는 문서에는 포인터만, 무제한 누적은 별도 파일에.** 이것이 이 파일의 설계 이유다 —
실수는 계속 쌓여 길어지므로 `CLAUDE.md` 같은 상시 로드 문서에 넣으면 매 세션 비용이 무한히 커진다.
도달 경로: `CLAUDE.md` 체크리스트 [1] → `WORKFLOW.md` 「작업 시작 전 확인」 → `AGENTS.md` · `.claude/mistakes.md`.
- **한 파일에 목차(위) + 본문(아래).** 목차/본문을 두 파일로 나누면 **목차만 고치고 본문은 안 고치는 어긋남**이 생긴다.
- 목차 줄은 **`- YYYY-MM-DD  제목`** 로 통일(목차만 기계적으로 뽑아 쓸 수 있어야 한다). 기간 사건은 **최초 발생일**을 목차 날짜로, 전체 기간은 본문에.
- 항목 4칸 = **무엇을 틀렸나 / 왜 그랬나 / 어떻게 드러났나 / 교훈**. **교훈은 실행 가능한 행동으로** — "조심한다"는 아무것도 바꾸지 못한다.
- **시간 오름차순**(`LogRules.md` 개정 이력 표와 같은 관습) → 새 항목은 목차·본문 **양쪽 맨 아래**에 append. 두 곳을 함께 고치는 것이 이 파일의 유일한 주의점.
- 교훈이 검사기로 승격돼도 **항목은 남긴다**(도구는 되돌려질 수 있고, 그때 왜 생겼는지 아는 건 이 기록뿐).
- **`.claude/agent-memory/` 밖이라 검사 `[6]`·`[7]` 집계에 안 걸린다** — 기준값 갱신 불필요(실측 확인).
- 마크다운 링크 대신 **백틱 경로 표기**를 썼다 — 이 프로젝트 문서의 관습이고 검사 `[2]`에 걸릴 여지도 없다.

### 인덱스 등록 위치를 고른 근거 (2026-08-24)
`AGENTS.md` 「에이전트 메모리」 절이 아니라 **「작업 사이클 (Task)」 절**에 넣었다. 이유 3가지 —
① 이 파일을 읽게 만드는 규칙이 `WORKFLOW.md`(그 절의 문서)에 있다 ② **특정 에이전트의 메모리가 아니라 메인 세션·전 에이전트 공용**이라 per-agent 소유로 오해될 자리를 피했다 ③ 그 절의 인용 블록(`Read`→`Edit`/`Write` 금지)은 **`MEMORY.md` 갱신 규칙**이라 이 파일에 적용되지 않으며, 검사 `[6]`·`[7]` 대상 목록과 섞이면 혼선이 생긴다.
`.claude/MEMORY.md` 는 **「주요 문서 경로」 표에 한 줄** — 그 표가 `AGENTS.md`·`WORKFLOW.md` 처럼 **「자동 주입 없음」 주석을 단 포인터**들의 기존 자리이고, 표 행 하나면 순수 삽입 1줄로 끝난다.

### 「완료 후 업데이트 체크리스트」에는 넣지 않았다 — 타이밍이 충돌한다 (규칙 12)
그 표는 **「작업 완료 시」** 갱신 대상인데 `mistakes.md` 의 운영 규칙은 **「인지 즉시, 미루지 말 것」**이다.
그대로 행을 넣으면 **문서 세트 안에 타이밍 모순**이 박힌다 → **추가하지 않고 사용자에게 보고**했다.

### `CLAUDE.md` 는 문서 작업 대상이 아니다 (2026-08-21 사용자 확정)
*"`CLAUDE.md` 는 사용자와 메인 세션이 소통하기 위한 문서, 에이전트 지식은 메모리 파일에 기록한다."*
→ 에이전트 운영 규칙을 명문화할 자리는 **`.claude/MEMORY.md`**(공용, 모든 에이전트가 작업 전 읽음)이고 `AGENTS.md` 는 **참조만** 건다.

### 못 박아 둔 「⚠️ 미정」 을 사용자 확정으로 닫을 때 (2026-09-27 (2차) 확립)
pin 은 **지우지 않는다.** 표 칸 = **확정값 + `~~취소선 pin~~` + 확정 블록 포인터**, 「왜 미정인가」 소절은 **무수정**으로 두고
**그 아래에** `**[✅ 날짜 확정 — 읽기 ②(…)]**` 블록을 붙인다. 🔴 **채택된 쪽만 쓰지 말고 기각된 읽기의 근거가 왜 성립하지 않는지**까지 적는다.
- 🔴 **「씬 파일 실측」과 「실기 화면 확인」은 등급이 다르다** — 위험 항목을 지우지 않고 「밀린다 쪽은 해소」 + **2행 등급 표**를 붙인다.
  뒤이어 코드가 확정값이 되어도 **「코드가 확정값이 된 것과 화면으로 본 것은 다른 사실」** 한 줄로 화면 미확인 등급을 지킨다.
- `.unity` 로 레이아웃 주장을 판정하려면 **대상 + 🔴 부모의 컴포넌트 목록 · 앵커·`m_SizeDelta` · fontSize·auto sizing·정렬** 4가지를 다 읽는다.
- **선언이 다음 줄로 이어지는 상수는 한 줄 grep 으로 놓친다** → `-A1` 로 세고 **그 사실을 문서 칸에 적는다**(다음 사람이 문서에서 다시 센다).
- **단일 소스 블록은 문구를 인용하므로 히트 수는 늘 수밖에 없다** → 보고할 주장은 **「새 히트 전부가 단일 소스 블록 안 · 다른 자리 새 사본 0건」**.
- 🔴 **인계 불일치 9번째 부류 = 인용 문구는 실재했고 「무엇에 대한 보고인가」가 틀렸다** — 호출 세션이 *"사용자가 화면으로 확인했다"* 고 준 인용이 **개행 전(한 줄이던 빌드) 화면**의 보고였다. **문구를 grep 해 실재를 확인하는 것만으로는 절대 잡히지 않는다.**
  판별: **그 변경이 코드에 들어온 커밋과 사용자 보고의 선후**를 본다 — `git show`/`git log` 는 **내가 돌리지 않고 메인 세션에 요청**한다(규칙 5).
  **[🔴 2026-10-06 correction — original kept: 「내가 돌리지 않고 메인 세션에 요청한다」 is no longer required.** `CLAUDE.md` rule 5 now allows read-only `show`/`log`, so I can read the commit order myself. **The distinction itself is unchanged:** the order of commit vs report is evidence only for what the commit actually contains, not for which build the user looked at.**]**
  수선 3부분: 등급 칸 취소선 + 정정값 / 정정 블록에 **「호출 세션이 전달했고 내가 검증 없이 인용했다」**(2026-08-21 사건의 재현) / 🔴 **그 보고가 유효하게 확인한 것은 무엇인지**(여기서는 「문구 분기」이고 「개행」이 아니다)를 적어 다른 문서의 같은 근거를 건드리지 않는다.
  ⚠️ **형태(개행·정렬·색)에 「사용자가 화면으로 확인했다」를 쓰기 전에 「어느 빌드를 봤는가」를 먼저 묻는다.**
→ 상세 [doc-conventions.md](doc-conventions.md) §36.

### 버튼·문구처럼 **한 화면의 두 위젯이 같은 판단을 따라야 하는** 조건을 규칙에 못 박을 때 (2026-09-27 (3차) 확립)
조건은 **규칙 하나에만** 두고 나머지에는 포인터만 둔다. 개정 블록의 **첫 줄**이 *「이 블록이 단일 소스다 — 다른 규칙 N개와 다른 문서에는 조건을 옮겨 적지 않는다」* 로 시작하고 그 N개를 **이름으로 열거**한다.
- **포인터는 세 문장**: 조건이 좁아졌다 / **이 규칙은 바뀌지 않았다** / 🔴 **이 규칙이 그 개정을 성립시킨다(또는 전제다)**.
- 🔴 **좁혀진 규칙은 「AND 로 좁혀졌을 뿐 제거되지 않았다」를 글자 그대로** 쓰고, 활성/비활성을 **두 줄 표**로 갈라 적는다.
- 🔴 **「테스트 전용 결함이 아니다」를 쓰려면 근거 등급을 「구조 추론(관측 아님)」으로 따로 만든다** — 관측된 사유가 전부 디버그 플래그 산물이면 그 문장은 관측이 아니다.
- 🔴 **모순 화면이 떠 있던 시간은 「그 화면을 본 기기」 안에서만 잰다.** 두 기기 시각을 섞은 인계값은 고치지 않고 내 기준을 명시한다(인계 불일치 — 기준이 두 기기에 걸쳐 있었다).
- 🔴 **실행 기록 표에 「거짓은 아니지만 과대 독해될 칸」이 있으면 행을 늘리지 말고 그 칸에 범위 마커**를 달고 **`✅ 거짓이 된 것이 아니라 범위가 좁아진 것이다`** 로 닫는다. 그리고 **점검 결과 한 줄은 따로 적는다.**
- 🔴 **인계 ✅ 가 「개수 → 결론」으로 적혀 있으면 개수가 맞아도 결론을 검증한다** — 이번에는 **가드가 실패보다 2~4ms 먼저 걸려 원래 경쟁 순서가 재현되지 않았다.** 「수정이 작동한다」가 아니라 **「증상 0건」**으로 좁혀 적고 재현 조건을 남긴다.
- 🔴 **글자 접두사 규칙만 고친 회차는 `check_docs.py` 0건이 아무것도 보증하지 않는다** — 손으로 ① 링크 경로 해석 ② **`(?<!\\)\|` 로 표 파이프 수**(escape 된 `\|` 를 세면 오탐) ③ **무수정이어야 할 문장 `grep -cF` = 1건** 을 확인한다.
→ 상세 [doc-conventions.md](doc-conventions.md) §37.

### 같은 기능의 화면 검증이 두 번째·세 번째 실기 세션에서 전부 닫히는 회차 — 「미정」의 세 번째 결말과 「로그에 자리가 있는가」로 가르는 근거 등급 (2026-09-28 확립)

🔴 **「⚠️ 미정」 pin 이 닫히는 길은 둘이 아니라 셋이다** — ① 사용자가 정해서 닫힌다(§36 그대로, 확정값 + `~~취소선~~` pin) ② 🔴 **전제가 성립하지 않아 「무효」가 된다** — 질문이 가정한 상황 자체가 코드 구조상 일어날 수 없어 안건이 사라진다(*"상대가 새 요청을 보내오면 되돌릴 것인가"* → 실패 사유가 연결 끊김이면 **양쪽 버튼이 동시에 꺼지므로 요청을 보낼 쪽이 아무도 없다**). **②를 「정했다」로 적으면 거짓이다** — 「어느 쪽으로 정한 것이 아니라 전제가 성립하지 않아 무효가 됐다」고 글자 그대로 쓰고, **무효 판정의 범위도 좁혀 적는다**(이번엔 사유가 `OpponentDisconnected` 인 경우에 한한다).
- 🔴 **「로그에 자리가 있는가」가 근거 등급을 가른다.** 버튼 색·활성 상태·글자 줄 수·에디터의 Error Pause 설정은 로그에 없다. 그 대신 **직접 관측 / 간접 근거(요청이 갔는가로 버튼 상태를 추론 — 「눌리지 않았다」≠「눌릴 수 없었다」) / 사용자 화면 확인 / 구조 근거(코드·씬 실측)** 넷을 **표로 갈라** 적는다. 🔴 **구조 근거와 사용자 화면 확인이 같은 방향을 가리켜도 합치지 않는다** — 한쪽은 다른 회차·다른 질문의 답이다.
- **닫는 조건을 미리 적어 두면 다음 회차가 그 조건으로 실제로 닫을 수 있다** — *"강제 실패 ①을 2~3회 반복해 매번 60초를 채운다"* 가 이번에 **2회 완주**로 충족돼 닫혔다. 🔴 **닫히는 범위는 조건이 말한 것까지다** — 이번 조건은 「이 코드의 문제가 아니다」까지였고 「원인이 Error Pause 였다」는 아니다(그 설정은 로그에 없다). **닫는 조건 자체에 「무엇을 닫는지」를 적어 둘 것.**
- 🔴 **호출 세션(메인 세션)이 절차에 적은 사실 주장도 검증 대상이다** — *"실기기 쪽은 활성일 수 있습니다"* 가 틀렸다(양쪽 다 비활성이 맞다 — 대상 지정 없는 `[ClientRpc]` 구조라 사유가 양쪽에 동일하게 전달된다). 🔴 **"~일 수 있습니다"는 절차 문장에서 가장 위험한 형태다** — 모르면 「확인되지 않았다, 어느 쪽이든 보고해 달라」로 적는다(§37 의 「강제 실패 전용이 아니다」 항목과 같은 부류의 재발이며, 이번엔 상태 문서가 아니라 **테스트 절차 문장**에서 났다).
- **같은 로그 파일이 회차마다 늘어난다** — 에디터 `RuntimeLog.txt` 는 덮어쓰지 않고 **누적**된다(이번에 359행 → 718행, 새 세션 시작 줄로 구간을 가른다). **「그 파일을 읽었다」만으로는 어느 구간을 읽었는지 알 수 없으므로 행 범위를 함께 적는다.** 실기기 로그는 반대로 **회차마다 새 폴더**다(`02_01_logcat` / `02_38_logcat`) — 다만 **뒤 폴더가 앞 폴더의 구간을 포함하는 상위집합일 수 있으므로** 겹침 여부를 확인하고 적을 것.
- 🔴 **두 기기의 시각을 섞어 간격을 재지 않는다 — 같은 함정에 두 번째로 걸렸다(이번엔 인계값이 아니라 내가 만든 값).** 「통보 전송(기기 A) → 반영(기기 B) = 349ms」로 적었던 것이, **받은 시각이 보낸 시각보다 149ms 더 이른** 모순으로 드러나(두 기기 시계가 최소 149ms 어긋나 있다), **같은 기기 안에서 잰 4ms**로 정정했다. 원문은 지우지 않고 정정만 덧붙였다(B-7).
→ 상세 [doc-conventions.md](doc-conventions.md) §38.

### 반영이 밀려 있던 「⚠️ 미정」·「🔴 현재 코드는 이렇다」 여러 건을 같은 날 사용자 확정으로 한꺼번에 닫는 회차 — 다른 에이전트가 지금 만들고 있는 것을 관측하는 법 (2026-09-28 (3차) 확립)

🔴 **「현재 코드는 이렇다」 서술은 태생적으로 유통기한이 있다** — 쓸 때 이미 날짜를 박아 두었어도, **다음에 그 규칙을 만지는 사람은 그 서술을 믿지 말고 코드를 다시 읽어 확인해야 한다.** 이번에 실제로 그렇게 해서, 「가드가 문구와 버튼을 한 덩어리로 묶고 있다」던 2026-09-22 기록이 **이미 갈라져 있음**(코드 주석 자체가 그 수정을 밝히고 있었다)을 확인했다. **앞으로 이런 서술을 쓸 때마다 이 절을 떠올릴 것.**
- 🔴 **같은 「미검증」·「미확인」 문구가 검증 블록마다 복제돼 있으면 grep 으로 전부 찾아 각각에 짧은 갱신 포인터를 달아야 한다.** 단일 소스는 규칙 끝의 확정 블록 하나에 두고, 나머지는 **원문 무삭제 + 한 줄 포인터**만 붙인다(이번에 같은 「규칙 D-8 미확인」 문장이 서로 다른 실기 검증 블록 3곳에 복제돼 있었다).
- **미정 pin 이 여럿(문구 · loading UI · 버튼 라벨)이고 이번 회차에 전부 한 번에 정해지면, 확정 블록 하나로 묶되 「이 확정이 정하는 것은 이 항목들뿐이고 구체적 배치는 아니다」를 명시해 다음 설계 단계(다른 담당자)로 넘길 항목과 섞이지 않게 한다.**
- 🔴 **다른 에이전트가 지금 작업 중인 파일에서 이미 상당히 완성돼 보이는 코드(신규 파일 포함)를 봤다고 「닫혔다」로 적지 않는다** — 완성도와 무관하게 **그 시점의 관측**으로만 적고 「진행 중」이라고 부른다. 호출 세션의 작업 지시가 그렇게 못 박았고, 이 회차 범위에 실기 검증도 없었다.
- **인계값 재확인은 값이 여러 층으로 섞인 자리(예: enum)에서 「개수는 맞는가」뿐 아니라 「어느 부분집합을 가리키는가」까지 확인한다** — 폴백 실패 사유 5종과 그 앞의 다른 층 오류 2종을 섞지 않은 사례.
→ 상세 [doc-conventions.md](doc-conventions.md) §39.

### 개발용 도구(강제 실패 플래그)가 실기에서 작동해 재현 수단을 닫으면서 동시에 새 버그를 여는 회차 — 「최종 결과가 맞으면 중간의 거짓 상태는 화면으로 안 잡힌다」(2026-09-28 (4차) 확립)

🔴 **최종 결과가 맞으면 중간에 있던 거짓 상태는 화면 확인만으로는 절대 잡히지 않는다 — 로그가 잡는다.** 사용자가 *"예상되는 화면 대로 나왔다"* 고 보고해도, 그 사이 20초 동안 화면이 다른 상태(「재경기 준비 중」)를 잘못 보여 주고 있었을 수 있다. **사용자 화면 확인이 「이상 없음」을 뜻하지 않는 사례**이므로, 최종 상태만 맞으면 되는 게 아니라 **그 경로 전체(로그)를 훑어야** 이런 결함을 잡는다.
- 🔴 **같은 버그가 순서만 바뀌어 재발할 수 있다** — 지난 회차(원인: 「수락 처리 → 그 사이 실패가 끼어든다」)와 이번 회차(원인: 「실패 처리 → 그 뒤 뒤늦은 수락 신호가 끼어든다」)는 **증상이 완전히 같고 뿌리도 같은데 사건의 순서만 뒤집혔다.** 한쪽 순서를 막는 수정이 반대 순서까지 막는지는 **따로 확인해야 한다** — 이번 사례는 그 반대 순서가 **아직 안 막혀 있었다.**
- 🔴 **코드 주석이 「이 가드를 넣으면 왜 안 되는가」를 스스로 적어 둔 경우, 그 이유가 이번 수정의 전제 조건을 미리 알려 준다** — 단순히 가드 하나만 추가하면 다른 정상 경로를 막을 수 있다는 경고가 코드에 이미 있었고, 그 경고를 읽는 것이 「두 줄짜리 수정이 왜 한 줄이 아니라 두 줄이어야 하는가」의 근거가 됐다.
- **개발용 도구(강제 실패 플래그)에 새 사유가 추가되면, 그 도구를 「사유 N종」으로 인용한 모든 문서가 동시에 낡는다** — 이번엔 §10 표 2칸 · `TechnicalDesignDocument.md` · `GameSystemRules_UI.md` 규칙 D-7 블록까지 같은 문장(「사유 3종」)이 네 자리에 복제돼 있었다. **grep 으로 전부 찾되, 이번 지시의 「고칠 자리」에 없는 자리는 고치지 않고 보고만 한다**(범위 초과 금지) — Plan.md 의 §10 표 2칸만 갱신하고 TDD·규칙 문서는 낡음만 보고했다.
→ 상세 [doc-conventions.md](doc-conventions.md) §40.

### 사용자 최종 승인으로 **계획서의 한 단계를 전면 재기술**하는 회차 — 「전면 재기술」과 B-7 의 양립, 그리고 **타이밍 계약**을 적는 법 (2026-09-28 (5차) 확립)

🔴 **「전면 재기술하라」와 「원문을 지우지 마라」(B-7)는 충돌하지 않는다 — 그 단계를 **세 소절로 쪼갠다.** `C-신`(현행) → `C-계약`(타이밍) → `C-구(폐기 — 원문 보존)`. 🔴 **단계의 글자(`C`)는 그대로 둔다** — 일곱 절이 그 글자를 이름으로 참조한다.
- 🔴 **이 회차의 본체는 「무엇을」이 아니라 「언제」였다 — 설계 표는 타이밍을 빼먹는다.** 실패 통보를 받은 자리에서 화면을 켜면 **같은 호출 안에서 두 번 도로 꺼진다**(`LoadMap()` 이 실패 뒤에도 끝까지 진행한다). 계약은 **① 실측 자리를 순서 표로** ② 🔴 **자연스러운 오독을 죽이는 문장**(*「동기인 것은 맞다 — 동기이기 때문에 그 자리에서 반응하면 안 된다」*) ③ **행위자별 번호 명령** ④ 🔴 **「방식 선택으로 피할 수 있는 것이 아니다」** 로 적는다.
- 🔴 **검토 소견이 채택되면 고치는 자리는 셋이다** — 판정 칸(취소선+포인터) · 확정 블록(표 뒤) · **제목 안의 `(🔴 검토 대기)`**. 제목을 빼면 **목차가 본문과 반대 말을 한다.** 확정 블록에는 **결정이 아니라 대가**를 반드시 싣는다.
- 🔴 **채택된 방향과 채택되지 않은 수단을 갈라 적는다** — *「이미 있는 채널을 쓰자」*로 논증된 안이 **방향만** 채택될 수 있다. 실격 사유는 **규칙 이름이 아니라 호출 연쇄를 읽어** 증명한다.
- 🔴 **늦게 추가된 제거 항목은 §0 의 머리말(「1건뿐이다」)을 거짓으로 만들고, 기존 1번 행이 이미 폐기됐을 수 있다.** 행 추가 + 「이제 2건 · 2번이 실질적 첫 항목 · WORKFLOW [4] 일정 · 판정 기준(주석 기호만 떼면 돌아오는가)」 블록. **주석 정정은 제거가 아니므로 비활성화 대상이 아니라는 것까지 행에 적는다.**
- 🔴 **검증 기준선은 「착수 전」과 「구현 뒤 기대값」을 갈라 적고 「언제 판정하는가」를 쓴다** — 주석 비활성화 구간에는 grep 이 주석 안의 코드까지 세므로 같은 기준선이 **한 국면에서는 거짓 경보, 다른 국면에서는 거짓 통과**가 된다.
- **「없는 것을 확인하는 테스트」에는 숫자와 그 숫자의 도출을 함께** 적는다(90초 = 멀티 최악 60+30 보다 길어야 구별된다).
→ 상세 [doc-conventions.md](doc-conventions.md) §42.

### 계획이 **구현·실기 검증·주석 비활성화 코드의 최종 삭제까지** 끝나는 회차 — 「완료」에 등급을 매기는 법과 🔴 **실기 로그를 믿기 전에 빌드를 가르는 법** (2026-09-29 확립)

🔴 **코드가 바뀌어서 낡은 개수와, 애초에 오기였던 개수는 수선이 정반대다 — 그리고 한 블록에 둘이 함께 있을 수 있다.** 같은 숫자가 한 번은 취소선 없이 고쳐졌고(같은 날 같은 세션의 오기) 이번엔 **날짜 블록으로 덧붙인다**(삭제 때문에 거짓이 됐다). **그 차이를 새 블록에 한 문장으로 적지 않으면** 독자가 둘 중 하나를 잘못됐다고 읽는다.
- 🔴 **「코드 미반영(미구현)」은 대개 여러 블록에 복제돼 있다** — 문구를 grep 해 전부 찾고, **해소는 규칙 끝 블록 하나에 두고 나머지엔 한 줄 포인터**만 단다(§39 형태). 같은 상태를 세 번 해소하지 않는다.
- 🔴 **없어진 기능의 가장 강한 증거는 「0건」이 아니라 「지속 시간」이다** — 「코루틴 시작 0건」은 「기록되지 않았다」로도 읽히지만 **실패 화면이 약 315.9초 유지된 것**은 반박이 안 된다. **0건에 「무엇과 비교한 시간인가」를 붙여야** 부정 테스트에 등급을 줄 수 있다.
- 🔴 **한 로그 파일 = 한 빌드가 아니다.** logcat 한 파일에 **PID 다른 두 세션**이 있었고 앞 세션은 **싱글인데 60초를 시작**해 사양 위반으로 보였다. 가른 수단은 **코루틴의 컴파일러 생성 클래스 번호**(`<CountdownCoroutine>d__49` ↔ **`d__59`**) — **번호가 다르면 다른 어셈블리**다. ⚠️ **한계를 함께 적을 것 — 「같으면 같은 빌드」는 성립하지 않는다.**
- **주석만 지운 삭제의 「동작 무변경」은 줄 수가 아니라 코드 본문 해시로 증명한다**(주석·문자열 리터럴 제거 + 공백 제거 후 SHA-256 동일). 🔴 **그 해시는 내가 낼 수 없는 값이라 전달값으로 표시**한다.
- 🔴 **미뤄 둔 판정은 즉시 판정보다 값이 크다 — 값을 확정할 때 그 이유를 함께 적는다.** 주석 비활성화 구간에는 grep 이 주석 안의 코드까지 세므로 같은 기준선이 **거짓 통과**를 낸다. 확정 결과는 **「grep 3 = 실행 3 으로 처음 일치」**이고 그 전에는 **grep 4 · 실행 3** 이었다.
- **정당하게 늘어난 기준선은 「다음 회차의 기준선」을 명시**한다(`LoadMap` 호출부 3 → 4). **원문 명령줄은 고치지 않는다 — 그것은 착수 전 값**이다.
- 🔴 **상태 칸을 「코드 적용 완료」와 「실기 검증」으로 가르는 것 자체가 산출물**이고 **단계마다 등급이 다르다.** 「회귀가 없다」가 아니라 **「증상 0건」**으로 적는다.
- 🔴 **로드맵 행을 내릴지는 그 행이 스스로 적은 잔여를 하나씩 따라가고, 「이 행만이 가리키는 항목」이 있는지 확인해 판정한다.** 「찾지 못했다」와 「없다」를 구분하고, 남은 것이 **「단계」가 아니라 「검증과 판단 대기」**임을 글자 그대로 적는다.
- 🔴 **범위 질문 자체가 미결인 항목은 「판단 필요」 행으로 세우고 그 질문을 적는다**(수정 방향이 아니다). 심각도를 확정 못 하면 **그 사실과 「구조 추론이지 관측이 아니다」**를 함께 적는다.
- 🔴 **방법론의 예시가 대상보다 먼저 사라질 수 있다** — 방법은 남기고 **예시를 「과거 사례」로 표시**하며 **현재 시제 인용을 금지**한다(이름이 아니라 **모양**으로 가리킨다).
- 🔴 **주석 사본 함정이 5회째가 됐고 이제 「식별자」까지 포함된다**(문구 → 대입문·로그 키=값 → 식별자). **그 에이전트가 이 기록을 읽고 시작했는데도 밟았다** — 「지식이 아니라 절차」가 다섯 번째로 재현됐다. ⚠️ **「사본을 제거했다」를 그대로 받지 말고 끝 상태를 직접 재라** — 이번엔 **2건 중 1건만 제거**돼 있었다. **[🔴 2026-09-29 정정 — 원문은 지우지 않되 결론이 틀렸으니 함께 읽어라: 728행 주석은 **착수 전부터 있던 것**이고 **이번 작업이 만든 사본 1건은 제거됐다(잔존 0건)**. 🔴 **틀린 원인이 교훈의 본체다 — 기준선이 「코드 4곳」을 센 값인데 내 측정은 「주석 포함 총 줄 수」였다. 세는 대상이 다른 두 숫자를 빼면 없는 사본이 생긴다.** ✅ **그래서 규칙은 「끝 상태를 직접 재라」 + 「기준선이 무엇을 세었는지까지 맞춰 보라」 둘이다.**]**
- **한 회차에 메인 세션 실수 4건**(씬 값을 화면으로 단정 · grep 히트를 「반영됨」으로 읽음 · 목록 개수 오전달 · 두 세션 로그). 🔴 **넷째는 「하마터면」으로 분류**하고 **「오진하지 않았다」를 제목 줄에** 적으며, 그럼에도 남기는 근거(이 파일은 커밋 전에 잡힌 사건도 남긴다 · 다만 그쪽은 「실수는 났고 결과만 막혔다」로 성질이 다르다)를 적는다.
→ 상세 [doc-conventions.md](doc-conventions.md) §43.

### 끝난 계획서에 **후속 항목 한 묶음**을 끼워 넣는 회차 — 「판단 필요」 행을 답으로 닫는 법과 🔴 **「확인 후 정한다」로 두면서도 실측은 하는 법** (2026-09-29 (2차) 확립)

🔴 **구현·실기 검증이 끝난 계획서의 §4 는 이제 「기록」이다 — 후속 항목을 그 안에 넣지 않고 새 번호 절(`§15`)로 append 하고 글자도 `H` 부터 뒤에 더한다**(§4 의 단계 `G` 가 같은 사유로 뒤에 더해진 선례가 있어 그것을 따라 §4 안에 넣고 싶어지지만, `⬜ 미착수` 행을 그 절에 섞으면 **반은 기록 반은 계획**이 된다). **발견 경로는 §5 · §11 · §12 세 곳의 포인터로 충분하며 §4 를 「도와주려고」 고치는 것은 기록에 대한 범위 초과다.**
- 🔴 **한 묶음으로 넘어온 항목이 위험 등급이 다르면 행을 쪼갠다**(문자열 소유 판정 ↔ 실기 검증 끝난 멀티 코드 수정) — 「한 행에 묶으면 한쪽만 끝났을 때 상태 칸이 거짓이 된다」를 그 자리에 적는다.
- 🔴 **§0 제거 판정은 「0건」이어도 표로 적고 「판정 보류」 행이 본체다** — 추가 / **직렬화 「값」 변경**(필드 삭제가 아니라 형식 무변경. ⚠️ **씬 값에는 주석 비활성화의 중간 상태가 없어 되돌리기 수단이 「원래 값을 문서에 적어 두는 것」으로 대체된다**) / 문장 수정 / **교체** 네 모양이 서로 다르고, **판정 자체가 항목의 내용인 것**은 「합치기로 판정되면 그때 §0 으로 올린다」는 승격 계기까지 적는다(미리 올리지 않는다). 그리고 **절 머리말의 절대 표현(「1건뿐」·「이제 2건」)이 여전히 참임을 확인한 것 자체가 산출물**이다.
- 🔴 **「판단 필요」 행은 그 행이 적어 둔 질문에 답해서 닫는다** — 규칙 문서 블록의 **첫 줄이 「바뀌지 않은 것」**(값·문구·라벨·정책·규칙 번호)을 먼저 말하고 **「언제 실패하는가 → 적용되는가」 3행 표**로 이번에 정해진 칸을 표시한다. ⚠️ **범위 확대는 새 규칙 번호가 아니다.** 🔴 **행이 달고 있던 아직 참인 단서(심각도 미확정 · 발생 0건 · 「구조 추론이고 관측이 아니다」)는 다시 참이라고 적고 행은 내리지 않는다.**
- 🔴 **넓힌 규칙의 범위 한정이 어려운 절반이고, 그것이 자동이 아님을 코드가 말해 준다** — 투영 함수가 **싱글·멀티 두 경로 공용**이라 「싱글 한정」은 구조가 보장하는 것이 아니라 **구현이 지켜야 하는 것**이다. 멀티를 이미 규정한 형제 규칙을 **이름으로** 적어 그쪽 확대가 별건임을 보이게 한다.
- 🔴 **「확인 후 정한다」는 「재지 말라」가 아니다** — 실측하고 **「✅ 실측된 것 / ⚠️ 미확인」 두 칸 표**로 적으면 문서는 사실을 얻고 **설계 결정은 열린 채로** 남는다. ⚠️ **실측이 닿지 못한 하위 질문(안에서 부르는 use-case 가 예외를 던질 수 있는가)을 함께 적지 않으면 완전한 답으로 읽힌다.**
- 🔴 **인계 불일치 11번째 부류 = 「측정 도구의 이름이 틀렸다」** — 인용 문구는 실재하고 오염도 실재했지만 **오염되는 것은 파일 한 개로 범위가 좁혀진 grep 이 아니라 리포지토리 전체 grep** 이었다. 12번째는 **개수가 짧았던 부류의 재발**(2곳 → 실측 3곳, 세 번째가 **다른 모드 경로**라 범위인지부터 판정 대상이다).
- 🔴 **접두사만 같은 문자열은 사본이 아니다**(「로비로」 ↔ `"로비로 이동 중..."`) — 제외 사실을 표 칸에 적지 않으면 다음 사람이 개수를 부풀린다.
- 🔴 **마침표 하나만 다른 두 사본은 중복이 아니라 사양일 수 있다** — 상태 줄은 **문장**(그 규칙의 문구 표가 전부 마침표로 끝난다)이고 모달 본문은 **규칙이 확정한 표기**(마침표 없음)다. 그러므로 계획서는 **「합칠 대상인지부터 판정하라」**고 적고 **「합친다」 판정 자체가 사용자 승인 사항**이라고 못 박는다. 🔴 **두 규칙을 이름으로 적어야 그 주의가 검증 가능해진다.**
- 🔴 **닫힌 위험 항목을 되돌리는 후속 항목은 「예상이 틀렸다」가 아니라 「범위가 늘었다」로 적는다**(그 위험 칸은 무수정 · 「그 단계들이 씬을 건드리지 않았다는 사실은 그대로 참」을 함께).
- 🔴 **실기 검증 끝난 코드를 건드리는 항목의 완료 조건은 「개수 전이」로 적는다**(setter 호출부 3 → 5 · 위젯 직접 대입 → 0 + **「대입만 센다」는 제외 규정**), 판정 문구는 **「회귀가 없다」가 아니라 「증상 0건」**.
- ⚠️ **지시와 달라진 것 2건은 보고에서 먼저 말한다** — ① 지시가 **로드맵 행 3개**를 지목했으나 **4번째 행이 승인 항목 하나의 유일한 자리**여서 함께 갱신했다(🔴 계획서가 「범위 안」이라 적은 항목의 행을 「미착수」로 두면 **알면서 거짓인 행**을 남기는 것이다) ② **WORKFLOW [4]** 가 항목별 규칙 근거를 요구하고 §4 머리말이 §5 를 단일 소스로 못 박아, 지시에 없던 3항목의 근거 행도 더했다(🔴 네 건 모두 「규칙이 아니라 …」로 시작 — **칸을 채우려고 규칙을 지어내지 않았다**).
- **검증** — 검사기 0건은 규칙 문서·로드맵에 대한 것이고 **`_Tasks/` 의 계획서는 검사 범위 밖**이다. 손으로 ① 두 파일의 표 파이프 수(`(?<!\\)\|`) ② 밖에서 참조한 `§15-x` 앵커가 제목으로 실재하는가 ③ 무수정이어야 할 문장 `grep -cF` = 1건(계획서 7 · 규칙 문서 3 · 로드맵 5). 🔴 **메모리 폴더 행수가 늘었으므로 증가 방향 `--update-baseline` 이 필요하다 — 이번 회차는 실행이 금지돼 보고로 넘겼다**(미루면 다음 감소폭이 실제보다 작게 보인다).
→ 상세 [doc-conventions.md](doc-conventions.md) §44.

### 후속 항목 한 묶음이 **구현·실기 검증까지 끝나고 로드맵 행이 처음으로 「내려가는」 회차** — 그리고 도구 서술이 **두 항목 뒤처져 있던 것**을 메우는 법 (2026-09-29 (2차) 확립)

🔴 **로드맵 행을 내릴지는 한 묶음 안에서도 행마다 답이 다르다 — 이번엔 2개 내리고 2개 남겼다.** 판정법은 §43-9 를 네 번 적용하는 것이며, 남긴 두 행은 **둘 다 「구현이 안 끝나서」가 아니라 「판단이 남아서」** 남았다(한 행은 *「멀티까지 넓힐 것인가」*의 **유일한 작업 항목 자리**다 — 규칙 문서는 「정하지 않았다」고 적을 뿐 항목을 세우지 않는다). 🔴 **내릴 행에만 적혀 있던 사실은 먼저 그 회차의 상단 갱신 블록으로 옮긴다**(여기서는 「자리표시 문자열은 한 자리가 아니라 두 자리였다」).
- 🔴 **「구조적으로 닿을 수 없던 자리에 도달했다」가 이런 회차의 가장 강한 산출물이고, 왜 닿을 수 없었는지를 함께 적어야 성립한다** — 앞 단계가 실패하면 부르는 쪽이 **돌아가서 뒷 단계를 아예 부르지 않는다.** 증거는 실패 줄 하나가 아니라 **한 판 안의 「앞 단계 성공 → 뒷 단계 실패」 순서**다. 그래서 새 도구의 **저장소를 나눈 근거도 「값의 종류」가 아니라 「도달 불가」**이며, 형제 항목의 근거와 **대비해서** 적는다.
- 🔴 **도구 서술은 두 항목이나 뒤처질 수 있고, 메우는 일의 본체는 「기존 항목과 무엇이 다른가」다** — 새 두 항목은 그 절이 ①~④ 에 대해 세워 둔 전제 두 개를 깬다(**최초 경기에도 걸린다** · **싱글 전용**). 🔴 **`Error Pause` 주의는 절 단위가 아니라 항목 단위**이고(①②③ 끈다 / ④ 안 꺼도 된다 / ⑤⑥ 끈다), **「둘을 동시에 예약하면 앞 것만 발동한다」는 코드 경고가 아니라 문서에도** 적는다.
- 🔴 **「Unity 컴파일 미확인」은 Unity 를 돌리지 않고도 두 산출물로 닫을 수 있다 — 딱 거기까지다**: `.cs.meta` 실재(= 임포트됨) + 그 코드의 실기 발화(= 컴파일 성공). ⚠️ **「경고 0건」은 로그에 자리가 없어 남는다 — 「오류 없이 돌았다」와 「경고가 없다」는 다른 주장이다.**
- 🔴 **직전 회차가 잰 개수는 「찾은 범위까지는 맞고 세상에 대해서는 짧을」 수 있다** — 수선은 「숫자가 틀렸다」가 아니라 **「탐색이 한 자리까지 닿았다」**이고, **되돌리기 값이 두 자리에서 같으면 「어떻게 가르는가」(fileID)를 반드시 적는다.**
- 🔴 **「합칠 대상인지 판정하라」 항목은 「합치지 않는다」로 닫힐 수 있고 그것은 결론이다**(마침표가 사양이다). 상태 칸에 **「종결」**로 적고 사유는 **코드 주석 두 자리**에 남기며, **다른 모드 경로의 세 번째 사본이 그 행을 살려 둔다.**
- 🔴 **합쳐진 라벨에 대해 쓸 가치가 있는 문장은 「상수로 모았다」가 아니라 「참조 방향이 허용 방향이고 그 참조가 이미 있어 새 의존 간선 0개」**다.
- 🔴 **주석 사본 함정이 6회째가 됐고 세는 대상이 한 회차에 두 번 더 넓어졌다** — **마크업 토큰**(grep 이 아니라 **구조 균형 검사**를 깨뜨렸다)과 **금지 판정의 대상이 되는 타입 이름**(오탐 방향이 5회째와 **반대** — 위반이 아닌 것이 위반으로 잡힌다). 🔴 **「이름으로 가리키면 안전하다」가 또 좁혀졌다 — 금지 대상은 「성격」으로 가리킨다.** ⚠️ **회차의 실수 개수를 늘리지 않는다**(6회째로 덧붙이고 새 항목을 만들지 않았다).
- **누적되는 에디터 로그는 숫자와 같은 문장에 구간을 적는다**(한 파일에 두 회차가 들어 있었다). **호출 세션이 이름만 준 테스트 항목은 지어내지 않고 「내용으로」 적고 「항목별 대응표가 아니다」를 한 줄로 밝힌다.**
- **검증** — 🔴 **내 편집이 「원래 칸 뒤에 새 칸을 끼워 넣어」 표 파이프가 조용히 하나 늘었고 5행을 수선했다** — `(?<!\)\|` 로 행마다 세는 것이 이 부류 작업의 필수 점검이다. **기준값이 증가 방향으로 낡았고 이번 회차는 실행이 금지돼 보고로 넘겼다.**
→ 상세 [doc-conventions.md](doc-conventions.md) §45.

### 한 문서 세 규칙의 「미구현」 머리 표기를 닫고, 「합치지 않는다」 판정을 규칙 블록으로 못 박고, 로드맵 상태 칸에서 **조각 하나만** 내리는 회차 (2026-09-29 (4차) 확립)

🔴 **규칙 맨 위의 `> **[… 미구현 …]**` 블록 바로 뒤에 포인터를 덧붙이면 빈 줄이 없으면 그 날짜 블록에 흡수된다** — 세 자리 모두 걸렸다. 빈 줄이 곧 「새 날짜 블록」이라는 표시다.
- 🔴 **한 줄이 두 가지를 주장하면 포인터는 닫힌 절반을 이름으로 말하고 나머지를 거부한다** — 「판정할 수 있게 됐다」와 「판정했다」는 다른 사실이다.
- 🔴 **마커를 닫는 근거는 대개 같은 문서 안에 있다 — 주제가 아니라 「미구현」이라는 주장으로 grep** 해 같은 주장을 이미 닫은 형제 규칙을 찾고 **블록 이름으로만** 가리킨다(이번엔 3건 전부 그렇게 닫았고 새 사실 0건).
- 🔴 **「사본 N개를 합치지 않는다」 판정은 사본을 써서 적으면 자기가 N+1번째 사본이 된다** — 규칙 이름과 **「마침표 유무」**로만 적고, 검증은 「히트 수가 같다」가 아니라 **「모든 히트가 새 블록 시작 행보다 앞이다」**로 한다. 🔴 **「셋이 따로 있는 것이 이 판정이 뜻하는 상태다」를 명시**해야 다음 사람이 같은 「중복」 보고를 다시 하지 않는다.
- 🔴 **미정 2건을 닫을 때는 원래 블록의 번호로 짝짓고, 어려운 절반은 「번지지 않은 것」**이다 — 「상태 줄 + **타이머 없음**」이며 형제 규칙의 「전체 길이 재시작」은 **재시작할 시계가 없어** 번지지 않는다. **범위도 같은 호흡에 좁힌다**(재경기 쪽만 · 최초 경기는 여전히 모달) → 옛 문장은 **절반만 참**이 되므로 삭제가 아니라 범위 한정 정정이다. 옛 「찾지 못했다」는 철회가 아니라 **「없어서 만들었다」**로 잇는다.
- 🔴 **상태 칸에서 조각 하나를 내리는 것은 행을 내리는 것과 다른 작업이다** — `~~A~~ → ~~B~~ → C` 에 **한 단을 더한다**(파일 총행수 무변경 · 파이프 수 재확인). **행이 남는 이유는 다른 조각이 그 항목의 유일한 자리라는 것**이고, 그 규모의 코드 실측을 같은 블록에 적는다. 🔴 **「발화 0건」을 「없다」로 바꾸지 않는다 — 「빈도 미확정」 + 감시 수단의 이름**이다.
- 🔴 **감시 수단을 가리킬 때 로그 키를 적지 않는다**(「진짜 실패에도 찍히는가」 grep 이 오염된다) — **파일과 절**로 가리키고, 식별자 대신 **독자가 실제로 필요한 구조 사실**(강제 실패 수단을 만드는 컴파일 분기 밖이다)을 적는다.
- 🔴 **인계받은 근거를 다른 축으로 바꿔 쓰면 조용한 사양 변경이다** — 「전투 씬에 들어가기 전 vs 안」(때)을 「보내고 받는 단계 vs 만들고 새기는 단계」(단계)로 바꿔 썼다가 코드(*「구독자는 로비 화면의 ViewModel」*)를 보고 되돌렸다. **축이 틀렸다고 생각되면 바꾸지 말고 보고한다.**
- **다른 에이전트가 같은 파일을 동시에 고치는 중이면** 관측에 시점을 박고 실행 기록 칸에 **「참고 관측(판정 아님)」**으로 적는다.
- **검증** — 검사기 0건은 `M-`·`D-`·`L-` 규칙에 대해 아무 말도 하지 않는다. 손으로 ① 인용한 블록 **이름**이 실재하는가(5건) ② 새 표 행의 파이프 수 ③ 무수정이어야 할 문장 `grep -cF` = 1건 ④ **새 히트가 전부 내 블록 안인가** ⑤ 빈 줄 수선 **뒤에** 블록 행 범위를 다시 재기(5개 중 3개가 1행씩 어긋났다). 🔴 **기준값이 증가 방향으로 낡았고 `--update-baseline` 은 금지돼 보고로 넘겼다.**
- 🔴 **한글을 `\uXXXX` 이스케이프로 쓰지 않는다 — 원문 UTF-8 로 쓰고 넣은 줄을 다시 출력해 눈으로 본다.** 이스케이프 한 자리가 틀리면 **다른 유효 음절**이 되어 **아무것도 실패하지 않은 채 문서가 다른 말을 한다**(이번에 규칙 문서에 5음절 오염 — 갱신→갱슱 · 셌다→셀다 · 날을→닠을 · 옮겨→옜길 · 투영→툼영). ⚠️ **같은 실수가 앵커 매칭에서는 소리 내어 실패했다(규칙→귀칙) — 시끄러운 실패가 운 좋은 쪽이다.**
- 🔴 **한 불릿을 닫는 포인터는 「이웃 불릿은 닫지 않는다」를 말해야 한다** — 같은 주제의 바로 위 불릿이 아직 참이면 독자가 함께 내린다(「세었다」와 「실제로 난 적이 없다」는 다른 사실). 검증은 「히트 1건」이 아니라 **「원문 한 건 + 내 포인터의 거부 한 건」**이다.
- 🔴 **자기 편집 위에 한 줄을 더하면 이미 계획서에 적어 둔 행 번호가 전부 밀린다**(포인터 1줄이 블록 범위 5개를 +1). **마지막 삽입 뒤에 한 번에 다시 재고**, 「행 번호는 작업 직후 값」 단서는 그대로 둔다.
- **세션이 날을 넘기면 회차 날짜는 그대로 두고 편집일만 괄호에 적는다**(§25) — 🔴 **회차 번호를 다시 매기지 않는다**(이미 그 번호를 인용한 블록들과 갈라진다).
- **회차 마무리 훑기는 문서별이 아니라 「회차가 만든 사실별」로 한다** — 사실의 **부정문**을 grep 하고 결과를 세 가지로 갈라 보고한다: 정면으로 어긋남 / 🔴 **거짓은 아니고 불완전함**(범위가 다른 「완료」 · 개수가 늘어난 기록 — **왜 아직 참인지 함께 적어야** 다음 사람이 기록을 「고치지」 않는다) / 🔴 **어긋나는 문장은 0건인데 기록이 0건**(규칙 본문이 전제하는 것을 깨던 결함을 보완했는데 그 사실이 아무 문서에도 없다. ⚠️ **실기 미검증이면 「고쳤다」로 쓸 수 없으므로 「테스트 뒤 판단 항목」으로 보고만 한다**).
- 🔴 **같은 회차에 내가 쓴 문장을 내가 고친 것도 「변경」이라 보고에 넣는다** — B-7 위반은 아니다(같은 회차의 **초안**이지 기록이 아니며, 앞 커밋에 없는 것으로 확인된다). ⚠️ **「1줄」로 보고했는데 diff 는 2줄이었고 호출 세션이 찾아냈다 — 의도가 아니라 diff 를 센다.** 그리고 **이중부정(「A가 B가 아니었던 것이 아니라」)은 규칙 문서에서 반대로 읽히므로 쓰기 전에 푼다.**
- **`.claude/mistakes.md` 항목의 본체는 실수가 아니라 「무엇도 잡지 못한 이유」다** — 검사기 0건이 왜 통과했는지 · 무삭제 `grep -cF` 가 왜 통과했는지를 적고, **기존 도구가 덮지 못하는 절차**를 교훈으로 낸다. ⚠️ **같은 뿌리가 과거에 시끄럽게 실패한 적이 있으면 대조로 적고**, 오염 글자는 **「쓰려던 글자 → 들어간 글자」 표**로만 적는다.
→ 상세 [doc-conventions.md](doc-conventions.md) §46.

### 코드를 **읽어서** 찾은 버그의 실기 결과를 적는 회차 — 「로그에 자리가 있는가」로 등급을 가르고, **빌드 자체를 판별할 수 없을 때** 무엇을 쓸 수 있는가 (2026-09-30, 규칙 D-6)

🔴 **규칙 문서가 「보장한다」고 적어 둔 전제를 코드가 깨고 있었으면, 고치는 것은 규칙이 아니라 코드다 — 규칙 문장은 한 글자도 건드리지 않는다.** 덧붙이는 블록은 ⓐ 보장을 **자리로 가리키고 풀어 써서**(사본을 만들지 않는다) ⓑ 구멍은 **성격으로만** 적고 구현 상세는 계획서를 가리키며 ⓒ 🔴 **「보장을 깨던 자리가 바로 그 보장이 말한 경로였다」를 한 문장으로 적는다** — ⓒ 가 없으면 규칙이 틀린 건지 코드가 틀린 건지 알 수 없다.
- 🔴 **코드를 읽어서 찾았고 실기로 본 적 없는 버그는 「증상 0건」으로만 닫힌다 — 「고쳤다」가 아니다.** 세 부분을 순서대로: **착수 전에도 관측 기록이 0건이었다 / 이번에 누수 경로를 의도적으로 재현했다 / 증상이 관측되지 않았다.** 🔴 **첫 부분이 없으면 셋째가 「알려진 버그의 회귀 확인」으로 읽힌다.** ✅ **문구를 못 박은 계획서 문장을 그대로 인용**해 나중에 넓혀지지 않게 한다.
- 🔴 **빌드를 판별할 수 없으면 그 사실과 함께 「그것이 무효로 만들지 않는 것」을 적는다** — 「한계가 판정을 무효로 만들지 않지만 「증상 0건」의 강도를 그만큼 낮춘다」. ⚠️ **§43 의 거울상** — 거기선 코루틴 클래스 번호가 한 파일 안의 두 세션을 **갈랐고**, 이번엔 같은 번호가 두 빌드를 **가르지 못했다**(그 번호는 **선언한 파일 자신의 메서드 순서**를 따르므로 다른 파일의 수정에 대해 아무 말도 하지 않는다).
- 🔴 **등급은 「이 주장을 담을 자리가 로그에 있는가」로 가른다** — 로그 직접 관측 / 사용자 화면 확인 / **미실시** / **확인 불가**. 🔴 **「미실시」는 「실패」가 아니다**(계획서가 *「완료 조건이 아니다」* 라고 적은 문장을 인용하고 실측을 함께 적는다). ⚠️ **「로그로 볼 것 / 육안으로 볼 것」은 테스트 **전에** 갈라야 한다** — 이번엔 대상 팝업 둘에 **로그 호출이 0개**라 체크리스트 3항목이 애초에 육안 등급뿐이었는데 그것이 **결과를 적으면서** 드러났다. **대상 UI 소스의 로그 호출을 세는 것은 명령 한 줄짜리 사전 점검**이다.
- 🔴 **인계받은 「처음 발화했다」는 재야 하는 주장이고, 재는 법은 과거 로그 폴더 전체 grep** 이다 — 같은 판정 줄이 **이전 로그 5개 파일**에 있어 「처음」을 쓸 수 없었다. 🔴 **그러나 반박도 그 방향으로 가지 않는다**(팝업에 로그가 없어 과거 짝들이 정말 그 조건이었는지 알 수 없다) → **양쪽을 다 적고 판정을 올린다**(규칙 12). 인계 불일치 **11번째 부류 = 숫자가 아니라 「처음」이라는 주장이 틀렸다** · **12번째 = 기준 줄이 달라 재현되지 않는 값**(내 기준을 밝히고 인계값은 고치지 않는다).
- 🔴 **로드맵 행을 내릴지는 인계 목록이 아니라 「행이 스스로 적어 둔 잔여」를 따라간다** — 행 안의 날짜 블록들은 앞 블록을 **명시적으로 은퇴시키므로** 인계 잔여 하나가 **이미 행 안에서 닫혀 있을 수 있다**(이번에 4개 중 1개). 🔴 **「하나만으로도 행이 남는다」를 쓰고 그 하나를 이름으로 지목**하며, **인계 불일치도 행 안에** 적는다(다음에 이 행을 판정할 사람이 보는 자리다). 표기는 **우선순위 칸 뒤 마커 + 작업 칸 앞 블록**, 파이프 수 재확인.
- **날을 넘긴 회차는 회차 날짜·번호를 그대로 두고**(§25) **`WORK_HISTORY.md` 만 완료일로 행을 만든다** — 두 날짜가 모순으로 읽히지 않게 **한 절로 갈라 적는다**.
- **다른 에이전트 몫의 실행 기록 행은 비워 두고 그 사실을 표 **아래**에 적는다**(행을 더하면 항목 수가 조용히 는다) · 내가 코드에서 잰 것은 **「참고 관측(판정 아님)」**으로만.
- 🔴 **설계 문서를 손대지 않은 것도 판정이며, 「불필요」는 *이번 회차*에 대한 주장이지 「그 문서가 최신이다」가 아니다** — 판정하다가 **다른 이유로 낡은 곳**을 찾으면 범위 밖 발견으로 보고하고 두 주장을 섞지 않는다.
- **검증** — 검사기 0건은 글자 접두사 규칙과 `_Tasks/`·`_Logs/` 에 대해 아무 말도 하지 않는다. 손으로 **빈 줄로 분리된 새 날짜 블록**(§46-1) · **상위 폴더로 올라가는 상대 링크** · **행별 미이스케이프 파이프 수** · 🔴 **넣은 줄 전부 다시 출력해 눈으로 확인**.
→ 상세 [doc-conventions.md](doc-conventions.md) §47.

### 끝난 계획서에 **후속 절**을 더하는 회차 — 다른 결함이 가려 주어 증상이 0건인 결함, 🔴 **「관측 불가(구조적)」이라는 등급** (2026-09-30 (2차), 팝업 로그 커버리지 §12-3 후속)

🔴 **인계받은 「따옴표 안의 문장」은 원문에 실재하는지 `grep -cF` 로 확인한 뒤에만 인용한다** — 이번에 인계문이 계획서 문장을 **요약해 인용처럼** 넘겼고 그 문장은 없었다. 실재하는 문구로 바꿔 가리키고 인계는 고치지 않는다(인계 불일치 **13번째 부류 = 요약을 인용으로 넘김**).
- 🔴 **인계 개수는 결론 방향이 같아도 전수로 다시 센다** — 2건→**3건** · 3건→**5건**(인계가 로그 파일 하나를 빠뜨렸다). 🔴 **같은 결론을 강화하는 불일치는 스스로 드러나지 않는다.**
- **분모를 숫자 옆에 못 박는다** — 「에디터 201행」은 파일(792행)이 아니라 **첫 플레이 세션 구간**이었다. 실기기 logcat 은 앱 로그 줄마다 **호출 스택**이 붙고 `WARN` 줄은 **우선순위 문자가 달라** 1줄이 빠진다.
- **넣을 자리가 없으면 문서 끝에 새 `§N`** 을 붙이고 기존 번호는 건드리지 않는다(§25) · 대신 **포인터 한 줄씩**(발견 자리 + 그 사실로 못 지키게 된 완료 조건 2곳).
- 🔴 **다른 결함이 뒤처리를 대신해 주어 증상이 0건인 결함**은 **3열 순서 표**(지금 / ②만 고치면 / ②와 그물이 함께)로 적고, 요지는 「고칠 만하다」가 아니라 **「지금이 아니면 순서가 뒤집힌다」**다. ⚠️ **무해한 이유와 잠복인 이유를 한 호흡에** — 「호출처가 1곳」은 오늘의 사실이고 사양이 아니다.
- 🔴 **「관측 불가(구조적)」은 「미검증」이 아니라 별도 등급**이다(로그 직접 관측 / 코드 판독 / **관측 불가** / 예상). 🔴 **호출 세션이 설계한 테스트 절차 둘이 구조적으로 불가였던 것을 그대로 적고**(규칙 10), **못 지키게 된 완료 관문은 내리지 않고 마커만** 단다. ⚠️ 등급 블록 안에 **등급이 다른 한 줄**이 섞이면 옮기지 말고 그 자리에 예외 표시를 하고, 잴 수 없는 부분은 **잴 수 있는 것으로 교체**한다.
- 🔴 **「`--update-baseline` 금지」는 「메인 세션이 마지막에 돌린다」는 뜻**이다 — 메모리 갱신을 미룰 이유가 아니다(이번에 충돌로 읽고 올려 한 번 왕복했다). 남의 폴더 기준값 낡음 **안내**는 종료 코드와 무관하며 보고 대상이다.
- **검증** — `_Tasks/` 는 검사 범위 밖이라 검사기 0건이 내 파일에 대해 아무 말도 하지 않는다. 실제 검증 4가지: 🔴 **금지 토큰 grep 을 「내가 더한 행 범위」로 한정**(기존 히트는 행 번호로 내 것이 아님을 증명) · 행별 미이스케이프 파이프 수 · 🔴 **넣은 줄 전부 다시 출력해 눈으로 확인** · 무수정 앵커 `grep -cF` = 1.
- 🔴 **같은 회차에 내가 쓴 문장을 내가 고친 것도 보고에 넣는다**(이번 3건 — 분모 착오 · 등급 오표기 · 확인하지 않은 조작 주장). §46 의 후속이며 **의도가 아니라 diff 를 센다.**
→ 상세 [doc-conventions.md](doc-conventions.md) §48.

### 🔴 「관측 불가(구조적)」 판정이 **수정으로 뒤집히는** 회차 — 「두 결함이 서로를 가려 증상이 0건」을 기록하는 법과 빌드 판별 3번째 수단 (2026-10-01, 팝업 로그 커버리지 §14-10)

🔴 **「관측 불가」가 뒤집혀도 그때 판정이 틀린 것이 아니다 — 「정정이 아니라 전제 변경에 따른 갱신」이라고 글자로 적는다.** 그 문장을 쓸 수 있었던 이유는 지난 회차가 그 등급에 **범위 문장**(「지금 있는 수단으로는 볼 수 없다는 것까지가 결론이다」)을 함께 적어 두었기 때문이다. 🔴 **등급에 범위를 달아 두면 다음 회차가 그것을 철회가 아니라 승급으로 처리할 수 있다 — 그것이 그 한 줄의 실익이다.** ⚠️ **이유가 둘인 등급은 한 번에 하나씩 닫힌다**(이번에 닫힌 것은 「다른 결함이 가린다」뿐이고 「에디터 Play 정지로는 못 본다」는 그대로다).
- 🔴 **「결함 둘이 서로를 가려 증상이 0건이던 상태」는 세 문서가 같은 한 문장을 공유해야 한다** — 「각자 자기 몫을 책임지는 구조로 바뀌었다」를 현황 문단 **머리** · 이력 행 **제목** · 로드맵 행 **날짜 블록**에 모두 넣는다. 🔴 **「증상 0건 ≠ 정상」을 암시하지 말고 낱말로 쓴다**(§48 의 순서 표는 *고치는 순서*를 논증하는 다른 산출물이다).
- 🔴 **인계가 「수정 전에는 이렇게 보였다」고 적은 대조 구도는 수정 전 로그에서 다시 잰다.** 이번에 결론은 맞았으나 **대조 구도 자체가 실재하지 않았고**(막 꺼짐 줄은 양쪽 다 없다 — 점유 수가 이미 0 이라 가드가 삼켰다), 그래서 **「무엇이 수정 전후를 가르는가」가 통째로 달라졌다**(닫기 줄에 실린 값의 수 · 그 시점의 점유 수). 인계 불일치 **14번째 부류 = 결론은 맞고 대조군이 틀렸다** · 같은 인계의 또 한 건 = **가리킨 「정정」이 그 절에 아예 없었다**(§48-1 의 한 겹 바깥).
- ✅ **빌드 판별 3번째 수단 = 로그 줄의 필드 구성 변화**(§43 는 코루틴 번호가 두 세션을 **갈랐고** · §47 은 같은 번호가 두 빌드를 **못 갈랐다**). 🔴 **묻는 질문을 먼저 정하고 수단을 고른다** — 필드 구성은 **그 줄을 찍는 파일의 변경만** 드러내므로 「그 표시가 들어간 빌드였다」까지만 증명한다.
- 🔴 **「증상 0건」은 전제를 재면 강해진다** — 「없었다」가 아니라 **「위험 전제가 처음 성립한 자리에서 작동했다」**(그 시점 카운터 = 1, 과거 사례는 전부 0). ⚠️ **「수정 전 빌드였다면 가져갔을 것」은 구조 추론이라 등급을 가른다.**
- ✅ **완료 관문의 두 결말 — 「내린다」와 「충족됐다」는 다르다.** 지난 회차가 「이 절차로는 채울 수 없다」로 마커만 달고 남겨 둔 관문이 이번에 **충족**돼, 보류했던 「내릴지」 판단이 **「내릴 필요가 없다」**로 끝났다(각 절에 한 줄씩 · 원문 무수정).
- **분모 재확인 3회째** — 인계 `[WARN]` 7 은 **파일 전체(세 세션 합)** 기준이고 이번 구간은 **2**다. 🔴 **에디터 로그 세션 수는 조용히 는다**(§48 이 적은 「세션 2개」가 같은 파일에서 이미 낡았다).
- 🔴 **다른 에이전트 몫의 실행 기록 행은 「승인 대기」여도 내가 채우지 않는다** — 로그에 그 일이 들어간 흔적이 보여도 **승인 상태는 내 판정 대상이 아니다.** 표 **아래**에 「참고 관측(판정 아님)」으로만 적는다(행을 더하면 항목 수가 조용히 는다).
- 🔴 **내 편집이 다른 블록의 행 번호 참조를 낡게 만든다** — 내 문장은 **이름으로** 가리키고, 낡은 번호 표기에는 「이 블록이 더해지면서 밀렸다」를 덧붙이되 **그 블록을 고치지 않는다**(§41-6 의 바깥 방향).
- 🔴 **인계의 사실 오류를 `mistakes.md` 에 적을지는 사용자 승인 사항으로 올린다** — 사용자가 미리 「불필요」로 판단했으나 **그 전제가 그 오류를 모른 상태**였다(규칙 12). 기록의 집은 계획서의 **인계 어긋남 표**다. 설계 문서도 같은 모양 — **「이번에 고칠 것이 없다」 ≠ 「그 문서가 최신이다」**(§47-9).
→ 상세 [doc-conventions.md](doc-conventions.md) §49.

## 🔴 인계받은 발견 5건 중 2건이 재실측에서 서지 않았다 (2026-10-01 (2차), rules-implementation-audit §12)

- 🔴 **인계된 「실측 완료」 발견은 측정의 입력이고 결과가 아니다** — 이번에 **방향이 반대**인 것 1건(문서가 맞고 코드 주석이 낡았다 → 분류 4 가 아니라 **5** 로 넣었고 지목된 문서 2개는 **무접촉**)과 **이미 그 표에 번호가 있던** 것 1건이 나왔다. 🔴 **같은 조사에서 「이미 있는 번호를 추가하라」는 지시가 두 번째다** — 내가 쓴 표에 행을 더하기 전에 **제안된 번호가 아니라 그 주장 문장으로** 표를 훑는다.
- 🔴 **공식·수치 주장은 문서를 세지 말고 「그 공식이 설명하는 물건」을 잰다** — 생성물 파일 크기 + 그 생성물의 매개변수 표를 가져와 **후보 공식 둘을 각각 대입**하면 한쪽은 전부 맞고 한쪽은 전부 틀린다. 이 부류는 항상 이렇게 끝난다.
- 🔴 **같은 거짓의 「사본」이 늘어 개수가 커졌으면 제목 자리에 그 말을 적는다** — 「6 → 10」만 쓰면 「거짓이 10가지」로 읽힌다. 쓸 말은 **「종류는 늘지 않았고 고칠 자리가 늘었다」**이며, 사본을 따로 세는 근거는 **그 표가 이미 쓰던 선례**로 댄다.
- 🔴 **「부분 완료」는 남은 것과 그 항목 번호를 같은 줄에 적는다.** 범위를 알려진 2자리로 좁힌 수정이 **한 파일 안에서 앞뒤가 반대인 상태**를 세 파일에 남겼다 — ✅ 로 적으면 **고치기 전보다 나쁜 상태**가 숨는다.
- 🔴 **「읽기 어려운 한 칸」이 원인으로 기록된 사안의 추적은 분류별 짧은 행 N개로 세운다.** 한 칸에 몰아넣으면 기록하려는 그 기전을 그대로 재현한다.
- 🔴 **검사기의 범위는 「사실」로 적고 「문제였다」로 적지 않는다** — `check_docs.py` 7종은 제 몫을 정확히 했고 둘은 실제 손실에서 나왔다. 틀린 것은 **0건을 범위보다 넓은 보증으로 전달한 보고 방식**이다.
- **행 번호 인계는 한 번 정정된 것도 다시 센다** — 5자리 중 **한 자리가 한 줄 어긋났고**(문장이 받은 번호보다 한 줄 위) 인계가 「정정」한 다른 한 자리는 **정정값이 맞았다**. 여러 줄에 걸친 주석 블록은 **번호 두 개를 집지 말고 범위로** 적는다.
- 🔴 **「그 이름은 코드에서 0건」이 한 줄의 두 이름 중 한쪽에만 해당할 수 있다** — 다른 쪽은 스크립트 7건·씬 1건으로 살아 있었다. 그대로 고치면 **규칙이 실제 구조를 잃는다.** 가리키는 법은 **설명 + 행 번호**이고, 쓴 뒤 **내가 쓴 범위만** grep 해 0건을 보인다.
→ 상세 [doc-conventions.md](doc-conventions.md) §50.

### 🔴 The round that recorded the **first comment audit** (162 false comments / 89 files) — insertion-only, and a four-way "could not judge" (2026-10-06, rules-implementation-audit §12-6-2 ~ §12-6-9 + new Plan)

- 🔴 **Earlier "class 5" rows were caught sideways, not by an inspection — write that sentence before extending the class**, and do **not** add the new population into the old class total (put the summing question on the user's list).
- 🔴 **Insertion-only is checkable**: back the file up first, diff by lines, count original lines that are deleted/changed (must be 0). A pointer glued onto the end of an existing table row is a **changed line** — put it on a new line beside the row. Anchor mid-file inserts on a unique heading and re-emit the anchor unchanged.
- 🔴 **Hand-over figures can disagree *with each other***: a column summing to 90 under a stated 89 (find the double-counted row by location) · a component listed twice inside a folder already listed · two files on both the "0 false, unmodified" list and the "literal changed" list (**write the only reading that satisfies both, labelled as a reading**) · a "correction" that is really a **scope split** (re-measure reproduces both numbers — split, don't replace) · a status-table row (wrong claim) vs a **dated history row** (a record) · a "remaining" list that omits leftovers of earlier open rows (re-measure every earlier row's current state) · a classification column that mixes class numbers and item numbers.
- 🔴 **Do not copy the false sentences you are recording** — paraphrase and cite the place; use a real identifier (not the discarded claim) when a search term is needed.
- 🔴 **"Judged and true" ≠ "not judged"** — keep the unmodified-file list so the next round does not re-read it.
- 🔴 **The could-not-judge set is split by "what makes it resolvable"** (past: never, version history is forbidden · engine internals: package sources absent, plant a log line · screen: screenshot/profiler → test-case file · field observation: one reproduction). If per-set counts are not known, **say so and make assigning them step 0** — never apportion the total. Field tests confirm behaviour, not the *why* a comment claims.
- 🔴 **A permission question can decide a whole set** (read-only version-control access ↔ the "past" set): link both ways, never edit `CLAUDE.md`.
- **Own mistake**: I ran a read-only `status` command as step one (reading rule 5 of `CLAUDE.md` narrowly) — recorded in `.claude/mistakes.md` and put on the user's list. Use `wc -l` / `ls` instead.
- **Long round**: one section per write, line count + zero-deleted check after each (research 1,815 → 2,096; new Plan 180; `mistakes.md` 1,294 → 1,314).
→ Details [doc-conventions.md](doc-conventions.md) §51.

### 🔴 The round that **moved three network-rule sections** out of the TDD into a new rule document (2026-10-12, network-rules-migration)

- Sorting criterion = *user-confirmed behaviour rule* vs *structure / implementation*; ambiguous → do not move, report. A section that already names its rule-side single source stays (row-by-row verdict table); a mixed section is moved whole and the split goes on the user's list.
- New rule document: the outranking principle stays **unnumbered**; the rule sets get numbers 1, 2 so `check_docs.py` can see the file at all (zero numbered rules = invisible).
- Write the new copy first, prove it verbatim with `diff` of exact ranges (only 3 `../` link fixes + title format differ), delete from the source last.
- 🔴 The handed pointer list covered one title; the move falsified pointers by **three**. Grep every moved title and sub-title; triage acting pointer / name-only / inside moved text / history / code.
- Pointer repair by place: rule text in place + dated fragment · ROADMAP rows B-5 · dated blocks and `.claude/` records **append only (B-7)**, proven with a `difflib` prefix check.
→ Details [doc-conventions.md](doc-conventions.md) §53.

### 🔴 The round that **removed a ground from a standing "do not merge" verdict** (2026-10-12, full stops on the three map-failure strings)

- A user decision removed one of the two grounds for a dated "do not merge three places" verdict. The verdict stays; the dead ground's table row is fixed in place (strike + 「소멸」 + old cell quoted in a dated fragment); the pointer paragraph I wrote the round before is **rewritten** because it was a status claim; the pointer now names the surviving ground, cites same-day evidence measured with `git diff` hunks against the rule's line range, and says the pressure to merge grew.
- Hand-over "exactly one string has no full stop" → recount found the same phrase at two code sites + two parenthesis-ending sentences + one scene placeholder; conclusion survives with a qualifier. Survey single source = the Plan (§13), rule document gets one clause.
- Closing a pin that held two claims → the ✅ block closes both. Pointers quoting the old spec that I wrote earlier are current-state claims → update values.
- Another agent's memory carried the same false ground → insertion-only pointer lines.
→ Details [doc-conventions.md](doc-conventions.md) §54–§55.

### 🔴 The implementation-close round for rule M-2 (2026-10-13, multi first-match map-failure UI — field-verified; the "one of two logs missing" state of this round ended the same day, see the §57 / §58 blocks below)

- The hand-over list of stale places was **short again**: grep the *claims* (`미구현` · `구현 0줄` · `0건` · `코드에 없다` · `아직 코드` · `다음 단계`) next to the rule number → UI rule doc 6 spots, RandomMap summary + its "four remaining" head count, **TDD 4**, PROJECT_STATUS 3, Plan ~12. A head count that counts the closed item is a stamp; a pointer I wrote the round before ("code is still the old string") is a stamp too.
- Handed-over "close these §11 items" named items that **did not exist** in §11 → record values in a "decided during implementation" table, no invented numbers, say so in the report.
- Roadmap sub-row count: rule M-2's old text = **two** audit items; one closed by implementation, one by **spec withdrawal** — separately labelled; 10 → 8; the alternative count is a user decision; no new "heaviest remaining" claim.
- Field result with one log missing: round 2 = hand-over values in every cell; never subtract times across devices; "14 ms" vs 13/14 ms = anchor-line difference; compile evidence = the new code's own log lines (warnings not in the log).
- Traps: raw `|` in log excerpts inside table cells (3 rows broke); an explicit "don't touch row X" beats B-5 for a stale sentence inside X → report it, don't fix it.
→ Details [doc-conventions.md](doc-conventions.md) §56.

### 🔴 Follow-up rounds the same day (2026-10-13 (2nd, 3rd) — the missing logs arrived; sweep by claim, not by spot)

- 2nd round: relabel "hand-over value" → "직접 관측" only after **opening the log and counting inside the round's own range** (the device file holds two processes). Every bullet under an upgraded heading is re-read against the source — one line (`rematch regression in the same log`) did **not** survive and was struck through with a correction marker instead of being promoted. Screen-only items stay "hand-over".
- A "do not merge" verdict whose stated ground died: body untouched, pointer appended with the dead ground / the surviving ground / the single source. A roadmap sentence that must change inside a row that must stay: replace the sentence only, quote the old one, "implemented ≠ everything confirmed".
- 3rd round: the caller's scope was drawn too narrowly three times, so the method became **sweep the kind** — search by claim over the whole set minus `_Logs/`, classify each hit (promote / leave as screen-only or unobservable / past-round pointer / unrelated word), and add **new table rows** for new evidence instead of only relabelling. Host log is an accumulating file: count from the second session header; name unrelated warnings.
- Index check: later sections have per-section blocks; only §52, §57, §58 were missing → added.
→ Details [doc-conventions.md](doc-conventions.md) §57 · §58.

### 🔴 The round that merged non-class-5 findings into the six classes (2026-10-06 (4th), rules-implementation-audit §12-13) — block added 2026-10-13 (it was missing from this index)

- A hold list instead of a seventh class: when the instruction is "no new class" and "report, do not decide", doubtful rows go to a hold list; re-sum both ways and keep the old tables with a dated correction line.
- Re-measure hand-over claims by **running** them (pure-C# domain folders compile with `mcs` as a scratch copy); count with the pattern and state the folder and notations searched; do not "fix" hand-over arithmetic — record both figures under "needs confirmation".
- Verify "the rule is violated" against the rule document's own later dated blocks before classifying.
→ Details [doc-conventions.md](doc-conventions.md) §52.

## 2026-10-01 TorrentSpirit current evidence boundary

- **2026-10-02 final movement superseding boundary:** Spatial mismatch→Fatal→rejected closure→cancelled follow-up movement is confirmed; building-rally TerminalContact Root/domain contract conflict is probable, not complete runtime causal proof without the prior successful frame/reproduction. Both server MOVE FAIL14/30; ROOT PASS does not certify progress. Recommendations are not implementation approval. Cause-pending notes below are history. Details: [doc-conventions.md](doc-conventions.md), TorrentSpirit implementation handoff note, and existing Research/Plan latest final movement analysis.

- **2026-10-02 role-swapped superseding summary:** Two latest matches establish exact-key wave/contact delivery without loss, not complete timeliness or exact visual acceptance. Second Client residual delays349.511ms/249.849ms exclude the existing100ms delay; other290 max21.834ms. Both server MOVE terminals FAIL14/30; local ROOT PASS is pose consistency, not movement progress. Preserve previous match records and defer cause prose until main's final approval. Details: [doc-conventions.md](doc-conventions.md), TorrentSpirit implementation handoff note, and existing TorrentSpirit Research/Plan latest role-swapped section.

- Production X=.78, FrontAnchor=.928406, Hierarchy=true passed the limited Blue/Red × five yaw directions (0/90/+45/-45/180), eight-seed geometric measurement at 17:59:49 KST. This is baked geometry, not alpha silhouette or arbitrary-direction/network role-swap/device acceptance. Source: `Library/TorrentWaveMeasurements/directions-20261001-085949-284.csv`; existing `Assets/_Project/Docs/_Tasks/2026-10-01/01_00_torrentspirit-wave-contact-diagnosis/{Research,Plan}.md`.
- Preserve launch `2:10@30fps=70/30 seconds` and cycle 4 seconds. Original source assets remain unchanged (all four hashes confirmed by main). Final two Unity menu reruns and build attempt are approved remaining work but were not executed because Unity was busy; overall OPEN and Unresolved/LegacyFallback retained. Preserve earlier history; do not substitute prior menu PASS for final-value validation.

- **2026-10-01 follow-up (original kept):** Two device matches now have evidence, not exact visual acceptance/C3 closure. Earlier busy/menu/build observations are history. Latest 32 is a cap; 11 noHpDelta cases are not confirmed errors or full-HP contacts. See [doc-conventions.md](doc-conventions.md), bounded evidence note.

- **2026-10-02 implementation handoff (original kept):** The 32 diagnostic cap was removed, not the limitations of old captured matches. Overall/exact visual acceptance remain OPEN/C3 Unresolved; new Unity/build/device validation was not performed. Explicit preference: detailed logs every test, evidence-based iteration, retain Dev diagnostics until task closure. See [doc-conventions.md](doc-conventions.md), implementation handoff note.

- **2026-10-02 final handoff:** Byte-format implementation/static compilation is complete, not Unity/device/gameplay acceptance. Keep main658 separate from conservative static fixture max699/fallback400 and preserve 944 correction history. Details: [doc-conventions.md](doc-conventions.md).
