# Game Design Lead Memory — Hexiege

## Standing user decisions (2026-12-28)

- **Balancing means tuning the fun of playing, not only the contest between races (user, 2026-12-28).** User points: long waits for units are less fun; many units are more fun than few and the game was made that way; mine counts differ by map on purpose, to open different strategies and army sizes; **settle the whole frame first instead of sinking into one part**; the user will play it personally, but only after it is roughly tuned (「아무것도 안맞춰놓고 보면 낭비」). About 60 units on screen for both teams is acceptable. Work through five stages together: ① tempo and size ② difference by mine count ③ strategy choice ④ how matches end ⑤ race win rate (last). Check every recommended value against all five and against what the player feels. **Balancing must give battles of real size and room to choose a strategy (user, 2026-12-28; size may differ by map).** Hitting the match-time and win-rate goals while one or two units decide the match does **not** count as reaching the goal. **Intended battle flow (user): fights start one-on-one, then grow into large battles as production buildings are added and the fighting is sustained** (「당연히 처음엔 한기씩 싸우지만 생산건물이 늘고 전투가 유지되면서 대규모전투가되는방식이지」). Early 1 v 1 and units arriving one by one are normal, not a defect. Read GDD 「핵심 게임플레이」 and this flow before setting any size target. No numeric definition yet. Put a battle-size metric in every trial, and re-measure income whenever an economy rule changes. **Plan written (`_Tasks/2026-12-28/04_13_balancing-gold-income/`, now "whole-frame balancing"): start at mining 10 + unit cost ×0.65, production time unchanged; arms A–D (castle 72,000, weak sudden death in D); play request once the stated lines pass. Trial started by the user.** **Exploration done (96 matches, `_Tasks/2026-12-28/12_37_balancing-frame-exploration-result/`):** idle production 88 → 24–29 %, units alive at 4 min 3 → 7–11, but no sustained large battle: matches tip at about 90 s (first gap: losses 25, production 23, land 17, mine count 4 of 69), the castle is first hit at about 2 min, and the losing side's units die beside their own castle. **Castle HP ×3 lengthens matches (median 216 → 305 s) mostly by adding decided time (37 → 60 %); it is not the fix.** Keep mining 10 + unit cost ×0.65 as the trial base; the home-defence trial **failed and stopped** (`_Tasks/2026-12-28/14_29_balancing-home-defense-result/Testcase.md`; plan `12_43_balancing-home-defense/`): 84 of 192 matches, stop rule hit (forced ending 42 % in P1). A trial-only AI behaviour "build a tower when pushed" let the losing side recover more often (28 → 50–57 %) but large battles **shrank** (time with both teams ≥ 6 units 19.7 → 8.7–10.3 %) and matches only got longer (median 310 → 510–714 s, forced ending 17 → 42–50 %); tower HP 2100/3150 showed no clear gain over 1050. **Do not raise tower values.** Why armies do not build up: units die a median 16–22 s after meeting an enemy; units alive ≈ units per minute × lifetime (6.1 × 90 s ≈ 9), so more production alone does not help (the plan assumed 80–150 s, real 58–95 s). **Direction set by the user (2026-12-28): the early leader winning is fine; the losing side must get a comeback chance.** Towers are cost-effective **early** defence and should mean little once late high-tier units appear (「초반 수비용의 역할」). When pushed: build a tower, hold, save gold, then order many units together, or attack a place with no enemy units; producing one by one while pushed is throwing units away. Production should not sit idle and players should get to use many units. **Unit HP raise: not adopted** (`22_30_balancing-unit-durability/`); gold support for the losing side: looked at, not done. **Trial finished, no arm passed, nothing in the game (`_Tasks/2026-12-29/02_47_balancing-tower-value-result/`, plan `_Tasks/2026-12-28/23_49_balancing-tower-value/`; 4 arms × 48; values and AI in the trial copy only):** A1 tower cost 200/300/225, A2 ×0.65 (130/195/145), A3 + mining 12, A4 + empty-place rally; common: unit cost ×0.65, tower HP 1050, castle 24,000, sudden death from 8 min, "tower → hold (≤ 45 s) → save → order together". Comeback lines passed in all arms (recovered 39–51 %, pushed team finally wins 28–45 %), but no arm lacked the behaviour, so it is **not proven** to be the cause. Tower cost: no measurable effect. Mining 12: gold shortage −4.5 pp, but forced ending +8.3 pp and units at 7 min −2.5. Empty places: only more land (+5.3 tiles), no more mines destroyed. **Why battles stay small: the trial AI hardly adds production buildings (2.0 at 1 min → 2.1–2.3 at 10 min, max 3) while gold piles up after 5 min**; before 4 min gold is only 100–140, so more buildings should help late only (estimate). Under 5 min 40–50 %, median 297–356 s. **Mining-income trial done 2026-12-29, 240 matches, no arm passes every line (`_Tasks/2026-12-29/05_50_balancing-more-barracks-result/`, plan `03_19_balancing-more-barracks/`; trial copy only):** arms M10/M15/M20/M25 = 10/15/20/25 gold/s per mining post at castle 48,000, L15 = 15 at castle 24,000; the AI adds production buildings from spare gold in every arm (max 8), so that rule's own effect is unknown. The user was right that one building spends about what one post earns at 10: extra buildings per match 1.1/2.6/4.0/5.1. Recovered 56/57/34/16 %, pushed team finally wins 33/40/30/9 %, both teams ≥ 6 units 16/31/35/40 % of the time, under 5 min 15/35/50/71 %. **More income feeds the winner only** (units at 4 min, winner/loser 9.8/3.2 → 30.2/5.6; split by outcome, not proof of cause). Castle 48,000 vs 24,000 at mining 15: recovered +19.7 pp, final win +20.4 pp, under 5 min −16.7 pp, forced endings not raised. The pushed side cannot spend its savings: no building while behind, and it orders only ~320–350 of 500–965 saved gold. **Behind-gold trial done 2026-12-29, 192 matches (`_Tasks/2026-12-29/11_15_balancing-behind-gold-result/`, plan `06_15_balancing-behind-gold/`; trial copy only; was: being re-implemented):** mining 15, castle 48,000; N15 = rule 1 (release as soon as the bundle is affordable) + rule 2 (build from spare gold while behind), F15 = off. Losers that ever held ≥ 1,000 gold: 20 → 0 of 96 (post-hoc count; medians had hidden it; **rules 1+2 together** — with rule 2 only it was 10 of 96 on other maps, so do not credit rule 2; corrected 2026-12-29, was: probably rule 2). But comebacks did not measurably rise: recovered 57.0 → 53.7 %, final win 38.7 → 33.7 %, both within chance (upper ends +7.8 / +6.2 pp), and released units dead within 15 s rose 29.6 → 36.8 % (cause unknown). Both arms still miss median length (369 / 401 s), under 5 min (28 / 30 %) and late towers falling (38–40 %). **Home-mine rebuild: record study and 192-match trial done (`_Tasks/2026-12-29/17_00_balancing-home-mine-result/`, plan and study `12_30_balancing-home-mine/`; trial copy only; 2026-12-29, was: being prepared):** mining posts are mostly lost because the team is already behind (78–80 % of losses in short matches), but **the AI hardly ever rebuilds its starting mining post (2 of 91 within 45 s; expansions 541 of 633) because `OnBuildingDied` only re-arms the Phase 2/4 targets — same in the real game code.** Trial: B15 off / H15 rebuild on, 96 each, base = mining 15, castle 48,000, rule 2 only, no rally change. The rule worked (first loss rebuilt within 45 s: 0 → 71 %), but all 15 scored metrics stayed within chance: recovered 52.1 → 52.7 %, final win 37.2 → 38.5 %, under 5 min 27.1 → 31.2 %, 12-min forced 5 → 10 matches (7 of the 10 never tried a rebuild). Differences below about ±10 pp cannot be seen, so do not write "no effect". 68 % of rebuilt posts fell again. Losing the start mine looks like a result of being pushed back, not the main cause of short matches (estimate). **Adoption: user decision pending.** **Tower-build trial done 2026-12-30, 192 matches (`_Tasks/2026-12-30/01_20_balancing-tower-build-result/`, plan and study `_Tasks/2026-12-29/23_08_balancing-tower-build/`; trial copy only):** W15 = when no normal tile is left, also build beside own production buildings (keep ≥ 2 exits) + castle-tower cap 2 → 4 (the cap is a trial-AI value, not a game rule); H15 = off. Both rules worked (no tile at first defence 11.7 → 0 % of teams, towers per match 3.7 → 5.3), but all 15 scored metrics stayed within chance: under 5 min 38.5 → 33.3 %, final win 33.3 → 32.3 %, 12-min forced 8.3 → 13.5 % (line 15 %). Towers standing while the losing castle fell: 1.0 → 1.1, so building more did not keep more standing. **Adoption: user decision pending (recommended: no).** **Tower-siege-role trial done 2026-12-30, 192 matches (`_Tasks/2026-12-30/06_08_balancing-tower-siege-role-result/`; trial copy only): do not adopt as is; base stays H15.** G15 = tower HP ×2, Tank ×4 and Bear ×3 vs towers, Bear takes ×0.5 from towers. Late towers destroyed fell 47.7 → 35.7 % (outside chance, wrong way). **Units walk to the castle and hit the nearest enemy in detect range (melee 1 tile, towers shoot 4), so a damage multiplier alone does not create a tower-killer role: only 1 of 65 bears hit a tower.** Next candidate, not approved: Bear/Tank target towers first. *(2026-12-30 — was: next candidate is the tower itself.)* Matches with one neutral mine end short most often (44 % under 5 min); mine counts differ by map on purpose, so ask the user separately. Later candidate: tier-3 damage ×2 to towers. **Lesson: check the tail, not only the median.** Today's game (3.5 gold/s, full unit cost) needs about 4 posts per building (estimate). **Lessons: before testing "build more", check that income can run it; a checker's correction formula must state its assumption and be verified on all collected rows** (see `.claude/mistakes.md`). Stop line for 12-min forced endings was raised 40 → 50 %; the pass line stays 15 %. Not approved: any game value, tier-3 units ×2 damage to towers. Recount of old records: towers built up to 10 s after the tilt paid 6.4×, later than 60 s 1.0×; towers already standing when tier-3 units came fell only 12 % of the time, so "weak late" is **not** true yet (expected miss). Rules to remember: a stop rule should end only the arm that hits it, and a "home-ground advantage" must be **distance from the own castle, not tile owner**, because walking over a tile captures it. "Castle attacks" and "home-ground advantage" come later because they also only prolong. A winner's forward tower is still untested; nothing is in the game. The one-team gold model over-predicted size (7 min 18–24 per team, actual 9–11 on 3–4 mine maps) because it has no fighting. Arms with identical rules (C and D before 8 min) differed by 62 s in median length at 24 matches: compare the same match across arms, not medians. The AI saves only for units costing 200+ gold (fixed constant), so a unit price cut also changes AI behaviour (18 → 10 of 25 types). Limit: with fixed values, growth comes only from taking more mines, and size may shrink after 7 min, where sudden death takes over. When fixing a model input such as mine count at today's record, say so. Today that growth is missing (AI measurement copy, unweighted): from 120 to 480 s production buildings go only 1.6 → 2.6 per team (the earlier "4.0" also counted flight/skill buildings and rebuilds), units per minute 1.9 → 1.6, units alive 2.0 → 2.5. Income (5–7/s) is below what one building needs (15.3 gold/s), and the AI stops at 2–3 production buildings. The earlier recommendation of doubling production time was **withdrawn** (waiting is not fun). Put the growth "production buildings ↔ units per minute ↔ units alive" in the metrics. "Gather at the rally, then leave together" is **not** a needed fix *(2026-12-28 — was: fights may stay 1 v 1 because rally points do not hold units)*.
- **Never design unit control or recall** — units that went out to attack cannot be controlled; this is a founding premise and covers balancing, AI and sudden death alike.
- **Sudden death = acceleration** (both sides' unit attack, move speed and production speed by one shared factor; towers unchanged; 8-min start recommended vs today's 10; 70 % tiles and the 12-min end stay). Raising castle damage was not adopted, so the castle-damage replay figures (forced 13.6 %, ≥ 600 s 21.1 %) are not a forecast for it.
- **Single-player and multiplayer share the same time rules.** Design and trial plan are written (`_Tasks/2026-12-28/03_28_sudden-death-acceleration/`); the trial waits until gold income is settled (user decision); values and implementation await the user.
- **Lessons for the trial design:** gold is the bottleneck, so a production-speed factor alone does little (income factor needs a user decision). A 10-min start cannot lower the ≥ 600 s share by rule. Compare 8- and 10-min arms on one shared denominator (matches that reached 480 s). Unused maps: 289, but unbalanced by type (FullyOpen 34) — at least 55 new ones for 288 balanced maps. "Tactical Order" production is ×1.25, attack ×1.5.

## AI race balance with paid buildings (2026-12-24)

Source: `_Tasks/2026-12-24/11_10_balancing-race-paid-buildings-result/Testcase.md`. Verdict "retune"; trial values are not in the game.

- An AI build order that buys a second building and then saves for an expensive unit (SporePatch → 335-gold mushroom) stops producing at 1–3 min once buildings cost gold. Moving it later fixed ForestExpansion (8 → 21/40 vs Human) but not RegenHold (12 → 12/40 with more production), because the gap only moved to 3–6 min and the AI stalls once its single production building dies (`_Tasks/2026-12-24/18_20_balancing-ai-stall-cause/Research.md` §3). *(2026-12-24 — was "another, unknown cause")*
- Spirit Expansion loses to Human SiegeTech in both measurements (9:31, 5:35); the first CannonCart is not killed and later lines starve (same Research §4; correlation, about 20 independent maps). Trial result (2026-12-25, `_Tasks/2026-12-25/13_23_balancing-ai-stall-fix-result/`): order E won 13/40 vs 11 (needs 14 and +8), StreamSpirit appeared in only 27/40, so the "early tower + StreamSpirit" explanation counts as wrong. Order A missed by one win (+7, needs +8). *(2026-12-25 — was "proposals awaiting user approval")*
- Fixing the AI stall alone did not bring units back (RegenHold with no unit after 180 s: 11 → 22/40): saving for the next build step blocks units with no time cap. Alternating one paid job with one unit fixed that (18 → 0/40, 240 matches, `_Tasks/2026-12-25/16_03_balancing-ai-alternate-spend-result/`, measuring copy only), yet Transcendence won only 13/80 and Spirit 6/40 vs Human, and matches under 300 s rose 1 → 32/120. All 21 short ForestExpansion matches were Human wins; all 9 short RegenHold matches were Transcendence wins. Next tuning awaits the user. *(2026-12-25 — was "proposed next lever: cap that saving time")*
- ForestExpansion vs SiegeTech opens by losing 3 rabbits to one CannonCart (38/40 with alternate spending, 39/40 before): detect range 1 vs cart range 3, so units hitting the castle never react. Spirit Expansion does the same (36/40). A fox-first order (X3, `_Tasks/2026-12-25/23_09_balancing-forest-expansion-collapse/`) was run and failed: 2 → 8/80 wins, needed +12 (`_Tasks/2026-12-26/01_00_balancing-forest-fox-first-result/`). At 50 s the AI had 139–140 gold, the fox costs 155, and the mine took 100, so the third fox came at 122 s (median) after the first two were dead. Lesson: test a build-order model at 0.8× income before trusting a timing. Then units hitting a building were made to fight back when hit (plan `_Tasks/2026-12-26/01_24_balancing-retaliation-rule/`): run and failed (`_Tasks/2026-12-26/05_45_balancing-retaliation-result/`), not adopted. Retaliation worked as designed, yet a rabbit needs 10 hits (~20 s) to kill a cart that kills it in 2 shots, so 0 of 176 rabbit retaliations killed one (TideSpirit 1 of 180). The "3 units beat 1 cart" calculation assumed all three engage together, and both trials showed they arrive one by one: calculate the 1-vs-1 and 2-vs-1 cases too before proposing. Next candidate: CannonCart stats (next entry; user forbids recalling units already sent). Mushroom splash is poison only (rule 39), so "splash yes, poison ticks no" leaves poisoned-only units passive; the plan therefore counts the moment poison is applied or refreshed as a hit (approved by the user). *(2026-12-26 — was "proposed, not run", then "running")*
- CannonCart stat calculation (2026-12-26, `_Tasks/2026-12-26/06_05_balancing-cannon-cart-stats/`; trial **passed**, `_Tasks/2026-12-26/11_35_balancing-cannon-cart-result/`; user decision: not put in the game, 124 is the baseline of the next trials) *(2026-12-26 — was "user decision pending")*. Attack is the only lever that changes both kills and castle damage, and it works in steps: a rabbit (250 HP) still dies in 2 shots at 125 and needs 3 at 124; TideSpirit (380 HP) goes 3 → 4 shots at 126. So a cut within ±20 % (149+) changes neither. The cart deals 2× to buildings and about half of the castle damage, and only Human-SiegeTech uses it. The model (real arrival times from logs) predicts longer matches but almost no extra wins, because the human castle keeps about 21,000–22,600 of 24,000 HP: **check how much enemy castle HP is left before expecting a survivability change to win games.** That forecast was **wrong** (2026-12-26 trial): one extra shot of survival gave 2 → 7 and 8 → 25/60 wins, guard opponents 9 → 35/96, and the castle median vs Spirit fell 22,448 → 12,846. The model left out units produced or gathered in the extra time, so do not forecast "no extra wins" from a model that replays fixed arrivals. Human average 46.2 % hides SiegeTech 66.0 % vs the other three concepts 39.6 %; matches without a cart already miss the goals (≥ 600 s 28/80, forced 16/80). One vehicle attack research level (+10) undoes 124 against rabbits.
- Check a spending rule against income before proposing it: one mine gives 3.5 gold/s and base income is 0, so a 25 s cycle brings about 87 gold, less than the cheapest unit (115).
- Long matches and Spirit wins overlap in Spirit-TowerElite (2026-12-26, `_Tasks/2026-12-26/12_05_balancing-spirit-tower-cooldown/`). **Trial result (2026-12-26, `_Tasks/2026-12-26/19_45_balancing-spirit-tower-cooldown-result/`, 384 matches): cooldown 5 → 6 s failed, not adopted** — TowerElite wins 98 → 97/128, ≥ 600 s 77 → 84, shots only −3 %. A tower fires about 10 shots per match (under 1 min of continuous fire), so it idles about 75 % of the time; the direct reason 6 s failed is that 96 % of units surviving the first hit stay and take the next one. With almost no fire: wins 52, ≥ 600 s 49, so firepower is part of the cause. **Per-shot power calculated (2026-12-27, `_Tasks/2026-12-27/01_47_balancing-spirit-tower-damage/`): keep 210 and run no power trial (user decision 2026-12-28).** 168–189 give the same hits-to-kill, the rabbit (35 % of hits) stays at 2 down to 125, estimated win drop at 168 is 0–7/128 (pass line 13). The tower is a strong lever for race balance and a weak one for match length: compute the ceiling from the no-fire arm for all eight goals (< 300 s included, 15.0 → 17.6 %) before picking a value. *(2026-12-27 — was "prefer per-shot power over cooldown", "next: calculate per-shot power")* *(2026-12-26 — was "trial approved, stage 1 being prepared/run")* The proposal had been cooldown 5 → 6 s, because only TowerElite builds Spirit towers and hits-to-kill stay the same. Castle HP alone cannot meet the goals: −5 % fixes ≥ 600 s but forced endings need −20 %, which puts 30 % of matches under 300 s. A weaker tower cannot be replayed from logs; the estimate is carried over from the cart trial (win-rate drop 5–30 %p, weak), and the long-match effect is only an assumption. Before the trial, tower firepower as the cause was only weakly supported by logs: the second tower comes at a median 469 s, i.e. long matches produce it (among matches past 480 s: forced 13/18 with two towers vs 8/17), and TowerElite makes the most units per minute (1.86, mostly Ember and Dust); so the plan adds a no-fire diagnostic arm and two stages. Spirit strength is not confirmed (59.7 % vs 42.2 % on older maps). **Counter-evidence:** in r4–r6 the Spirit tower went from 86 to 42 damage/s and TowerElite stayed 15/16 (other AI, free buildings, several values changed at once); check past rounds before proposing a value.
- Do not assume a defence tower beats a CannonCart: carts deal 2× to buildings (372 per 4 s vs tower HP 1050); 1:1 the tower wins only narrowly by calculation, and placement is unverified.
- Changing an AI build order does not change balance between human players; building costs and unit stats do.

## Support-skill VFX design lessons (2026-11-02~03)

Source: `Assets/_Project/Docs/_Tasks/2026-11-02/14_25_race-support-skills-design/Plan.md` §7-2 · §7-3 (decisions 27~31) and
`_Tasks/2026-11-03/05_24_support-skill-foundation-bombardment/` Plan §10.

- **Meteor redesign:** the first one-prefab `vfx_meteor_fall` failed the user's eye (square body, odd tail). The accepted
  plan (A) splits it into **warning · body · impact** prefabs and bases the body on an **already-approved structure — the
  InfernoSpirit tracer ×5** plus a rock sphere (the user asked for one: 「바위구체가 있는 게 더 메테오스럽지 않을까?」). When a
  skill VFX fails, start the next design from an approved in-game effect rather than a fresh description.
- **Fall time is a code value** (default 1.5 s, decision 29 replaced decision 24's "fixed in the prefab"); the fixed-length
  warning ring is re-timed by code. Body size is fixed; only warning/impact follow the radius. Balancing can change the fall
  time without touching the prefab.
- **Impact timing reuse:** Bombardment shipped with a 0.4 s server-side impact delay (type A, damage at the impact moment to
  whoever is in range then). Meteor is expected to reuse that reservation with a longer delay — design meteor around
  "damage at impact, dodgeable", not "damage at cast".
- **Unavailable slots:** none — **all 15 loadout skills are available** *(2026-11-26 — was "1 of the 15 confirmed skills sits in a loadout with 'available' off (no effect, no cooldown) — Elemental Resonance; the other **14 are available**"; Tide Blessing replaced the placeholder — `_Tasks/2026-11-25/18_35_support-skill-tide-blessing/` Plan §11)* *(2026-11-24 — was "2 of the 15 … Smoke Bomb · Elemental Resonance; the other 13"; Smoke Bomb added — `_Tasks/2026-11-23/15_28_support-skill-smoke-bomb/` Plan §13)*. How an
  unavailable slot looks is a later UI task (decision 16) — do not design it inside a skill task. The skill button shows
  **only the icon** — no name text; the name is not shown in game *(2026-12-10 — user removed the slot name-text feature; was
  "The button **text** is now the skill name (user request 2026-11-11 — icons / description tab stay in the later UI task)";
  Skills rule 7 「아이콘」 · 「이름 · 설명」 rows)*. The description tab is still a later UI task. *(2026-11-18 later — was "3 of the 15 … Smoke Bomb · Meteor · Elemental Resonance; the other 12"; Meteor added — `_Tasks/2026-11-18/03_34_support-skill-meteor/` Plan §14)* *(2026-11-18 updated — was "4 of the 15 … Airstrike · Smoke Bomb · Meteor · Elemental Resonance; the other 11"; Air Strike added — `_Tasks/2026-11-17/09_12_support-skill-air-strike/` Plan §16)* *(2026-11-17 later — was "5 of the 15"; Roots of Regeneration added by new-statuses stage B — Plan §14)* *(2026-11-17 updated — was "6 of the 15"; Sacred Tree Awakening added by new-statuses stage C — Plan §13)* *(2026-11-16 updated — was "7 of the 15"; Earth Armor added and Tactical Order now also has production speed — `_Tasks/2026-11-16/01_00_support-skill-new-statuses/` Plan §12)* *(2026-11-11 updated —
  was "9 of the 15" and, before that, "14 of the 15"; available now = Bombardment · EMP · Tactical Order (attack) · Flame
  Blessing · Frost Prison · Sap Swamp · Forest Roar · Forest Tailwind)*
- **New support statuses — stage A (2026-11-16, `_Tasks/2026-11-16/01_00_support-skill-new-statuses/` Plan S-1~S-17 · §12):** Earth Armor reduces **all** damage a buffed unit takes (unit attacks, enemy skills, towers, DoT) — defense first, then ×0.7, round AwayFromZero, minimum 1; buildings are not covered; units produced during the buff are not covered. Production speed is **team-wide** (in-progress production speeds up at once; new/upgraded production buildings included); required time is unchanged. Values temporary (×0.7, ×1.5, 8 s, cd 15). Decisions were the main session's recommendation, reported to the user with no objection — not an explicit confirmation. Earth Armor (Spirit) and the shield (Transcendence) can never meet on one unit (one race per team). Stage C shield: unit 150 · building 500, replace on re-use, leftover dropped on expiry (Plan §6-1).
- **New support statuses — stage C and stage B done, task complete (2026-11-17, same task Plan §13 · §14)** *(2026-11-17 later — was "stage C done, stage B next … §6-2")*: shield is absorbed after the incoming-damage multiplier and before HP, for all damage; fully absorbed hits still show a hit on both screens; a break removes that target's shield VFX at once. Building status VFX: shield → buildings alive at activation; **Tactical Order → all friendly production buildings, including ones built or upgraded during the effect** (user decision 2026-11-17 「3번 아군 생산건물 전부에 붙어야 좋을거같아」 — matches the team-wide production speed). Design note: buildings appear the moment they are placed (no construction time), so "built during the effect" means placed during it. Stage B Roots of Regeneration: unit regen 20/s · building 40/s · **all received healing ×1.5** (natural regen, MistShrine, BloomFairy, the regen itself; buildings too) for 8 s — independent channel stacking with MistShrine (O-13 stays open for balancing). On the Transcendence side the heals that meet the amplifier are natural regen (needs the Lab regen research ≥ 1), MistShrine and BloomFairy. As built (user test PASS, Plan §14): regen pulses **once per second** (first pulse 1 s after activation, 8 pulses in 8 s), a full-HP target skips that pulse but keeps the effect, re-use replaces, units/buildings created or upgraded during the effect get nothing; each heal is amplified once with a per-target fractional carry (natural 1 → 1 · 2 · 1 · 2); heal text every 3rd pulse. Field: mist 10 → 15 on units and buildings. Balancing items still open: all numbers and O-13 (regen vs MistShrine roles).
- **Tide Blessing (Spirit slot 5) as built (2026-11-26, `_Tasks/2026-11-25/18_35_support-skill-tide-blessing/` Plan D-1 · D-2 · §11):** the water ally buff next to fire (Flame Blessing — attack) and earth (Earth Armor — damage taken). Instant, map-wide, ally **units only** alive at activation (user 「유닛만 적용하기로하고 수치는 임시로 주고 밸런싱할때 맞추자 비슷한 효과를 쓸수도 있지 괜찮을거같아」): regen 20/s + all received healing ×1.25 for 8 s, cd 15 — **temporary**. Same effect kinds as Roots of Regeneration (Trans) but no building line; they never meet on one unit. Spirit has no natural regen / MistShrine / BloomFairy, so the amplifier only grows the skill's own regen (→ 25/s) and **TorrentSpirit wave heals** (kept ×1.25 — U-1, main-session proposal, no objection). Balancing note: the ×1.25 is small on Spirit (R-7). **Elemental Resonance** left the loadout and is on hold until the next skill addition — Skills rule 4 (max 5 per building, slot 6 = demolish) means re-adding needs either a rule change or swapping out another Spirit skill (user decides then; ROADMAP row). **VFX:** fire/earth/water set (same shape grammar, colour only) and numbers V25 · V26 are proposals — user decides at VFX time (U-4).
- **Air Strike (2-L) as built (2026-11-18, `_Tasks/2026-11-17/09_12_support-skill-air-strike/` Plan U-1~U-18 · UI-1 · UI-2a~d · §16, Skills rule 29):** a rectangle (length 6 · width 2) from the touched start point in the dragged direction is bombed **5 times start → end** (first 0.4 s, then every 0.2 s, 150 per strike, cd 10 — all temporary). Enemy units **and** buildings, tile-centre criterion, each strike hits only its own fifth of the line, judged at that strike's moment; **one hit per target per cast** (user decision U-12). Off-map part is cut — the line ends where it first leaves the map, strikes fully outside are skipped (U-14, 「맵 밖으로 나간건 짤라내고 맵안에서만 발동하도록하면될거같아」). Below the minimum drag (0.5 tile) the release does not fire and the aim stays — not a cancel. Buildings currently take the same 150 as units — the building damage ratio is balancing item B-1 (O-1). Camera design change for **all** maps: two fingers = pan + zoom (also outside aiming), PC right-drag = pan (U-11). Aim UI: the air strike opens with a faint ghost rectangle (UI-1 — the user rejected the first build's circle-before-touch screen), every aim highlights the tiles that will be hit and colours by state (red = can fire, grey = below minimum drag, faded = over X). User test PASS; air-strike VFX (V8) still to be made.
- **Meteor (2-D) as built (2026-11-18, `_Tasks/2026-11-18/03_34_support-skill-meteor/` Plan U-1~U-12 · §14, Skills rules 7 · 11 · 25):** circle aim, lands **1.5 s** after release; enemy units **and** buildings inside the circle at the impact moment take 150 (tile centre, radius 2, cd 10 — all temporary); **surviving enemy units** get burn 50/s × 3 s (user picked the value, U-7); buildings never burn (decision 18). Units can dodge by leaving the circle during the fall. Caster building lost before impact → still hits and burns (U-5). The meteor falls **slanted** from one side of the sky; start position/angle are inspector values (U-6 — closes upper Plan O-9). **DoT rule (user, 2026-11-18):** same kind (burn + burn) refreshes regardless of source, different kinds (poison + burn) will stack — the stacking part is a **future extension, not built** (U-4; HoT excluded; schema bump and both effects shown when built); today poison (Transcendence) and burn (Spirit) cannot meet on one unit, so the current one-slot behaviour is invisible in matches. **VFX size rule (user, 2026-11-18):** 「vfx 제작할떄 크기에 맞춰서 진행해보자 피해영역에 맞게 크기를 조절하는게 중요하다고생각해」 — every range-skill VFX shows exactly the damage area (ring outer edge = radius). Skill VFX planning now lives in `Assets/_Project/Docs/Assets/SkillVFXDesign.md`. Balancing open: building damage ratio (B-1) and all numbers. User test PASS; meteor VFX (V2) still to be made.
- **Persistent status zones (2026-11-11, `_Tasks/2026-11-10/16_02_support-skill-persistent-zones/` Plan Z-1~Z-21 · §11-7):**
  a zone hits enemy units **inside it now** (late entrants too, released on exit / expiry); same-skill overlap counts once;
  a zone **multiplies** with other sources of the same kind (tailwind 1.3 × sap 0.4 = 0.52 — user: 「방법 자체는 좋은 것으로
  생각돼」); the zone outlives its caster building; freeze always wins. Still undecided: two **map-wide** skills of the same
  kind overlapping (no such pair exists now). Values temporary (frost r2 · 4 s, sap r2 · ×0.4 · 6 s, cd 15). Frozen units
  cannot walk out, so "exit releases" is only visible with the sap swamp. Smoke Bomb's dodge (E) is built (2026-11-24): the same zone with allies as the target team, allies inside dodge enemy ranged single attacks (6 projectile units minus MushroomBomber, 3 hitscan, all 3 towers) at 50 % — no damage / burn / number, projectile lands beside the target; judged on the **hit ally**, enemies in the smoke get nothing *(was "Smoke Bomb's dodge (E) is not built.")*.
- **Map-wide buff skills (2026-11-11, `_Tasks/2026-11-10/04_20_support-buff-skills-status-vfx/` Plan D1~D14 · §11):** a buff
  hits only allies **alive at the activation moment** (units produced during the buff are not buffed — D1, may be revisited
  in balancing); re-use replaces the remaining time, no stacking. Each skill has its **own** buff-status VFX slot, so
  per-race art needs no per-recipient override (D7); the buff VFX shows on **both** screens (D2). Values are temporary
  (attack ×1.5, move ×1.3, 8 s, cd 15). Tactical Order's production-speed half needs new status 2-S *(2026-11-16: done — team-wide ×1.5, in-progress production too; see the new-statuses entry below)*. Whether V12 (tailwind
  wind/leaves) and V21 (tailwind buff state) are one effect is still open for VFX design. User visual note: telling ×1.5
  attack by eye was hard (「강화된 구체적인 수치는 육안으로 비교하기 어려웠어」); the values were judged from logs.

## MistShrine mist heal count — settled (2026-11-25)

- **One mist heals exactly duration ÷ 1 s times (floor) — now 10** (heal every 1 s, 10 per tick, 10 ticks total). User decision verbatim: 「원인 파악하고 기획의도한대로 초당 1회 10포 지속 총 10회 발생으로 알맞게 적용되도록 수정하는게 맞는거같다」. Rule: `GameSystemRules_Buildings.md` 「MistShrine 물안개 힐 시스템」 rule 6 (count clause added 2026-11-25, approved as U-4).
- Written as a **relation, not a number** — heal · duration are temporary values (rule 16); floor (not round) so every mist gets the same count whatever its phase (Plan U-2). If balancing changes the duration, the count follows it.
- Phase alignment (rule 8-1-a) still pulls the first heal of a later mist forward — that no longer adds an 11th heal. A mist ended early (shrine destroyed — rule 12, or game end) stops at the count it reached.
- Source: `_Tasks/2026-11-25/01_19_mistshrine-heal-tick-cap/` Plan §8 · §12 (user test PASS).

## Torrent-only approved launch policy and runtime boundary (2026-10-03)

- **Latest tested subset:**415 waves/VFX matched;200 lost-primary launches included37 unit damage/1 building damage/5 heals, confirming real contacts in this match. Client text1 loss does not revoke observed launch/movement acceptance or HPauthority. Clock/text defect and overallmigration remainOPEN; no new design/rule approval.23_45 Research/Plan §9 records evidence; earlier runtime-pending notes are history.

- Server-approved Torrent scheduled launches survive original primary loss/range exit: live original target uses current server aim, lost original uses last-valid aim, never fixed-start direction/new retarget. Provisional is not approval; prelaunch attacker death/gameend/despawn/shutdown cancels. Exactly-one server wave retains real enemy unit/building damage and ally-unit heal. Implemented/integration menus PASS, build attempted/JDK preflight only, runtime OPEN/Unresolved/LegacyFallback. Other units retain existing rules; notify the user BEFORE changing conflicts. Policy source: `GameSystemRules_Units.md` rule29; implementation/limitations:23_45 Research/Plan. No balance/assets changes or rally Fatal/performance fix.

## 2026-09-30 BearGuard strike timing versus cycle decision

- The user accepted BearGuard's corrected 30fps `0:13` strike visually in a focused mixed match, so the strike-timing task is PASS/CLOSED. This does not settle attack-cycle balance: StatsReference still shows design `1:20` (`1.666666…s`) while `UnitStatsConfig.attackCooldown` remains `1.2s`; keep that discrepancy OPEN and do not infer authorization to change cooldown. BearGuard-only marker-to-damage offset and full v2 migration were not established. Source: `Assets/_Project/Docs/_Tasks/2026-09-29/23_28_bearguard-attack-timing-correction/{Research,Plan}.md`.

## 2026-08-24 동적 건물 재탐색 판정 기준
- 건물로 현재 경로가 무효화돼도 서버 경로 그래프에 우회로가 있으면 같은 목표로 이동을 계속해야 한다. `Blocked`는 현재 environment revision에서 실제 유효 경로가 없을 때만 정상이다.
- 건물로 현재 `path[0]`이 non-walkable이 된 경우 유닛이 이미 서 있는 그 타일에서 인접 walkable 타일로 빠져나가는 첫 구간만 허용한다. 재진입·건물 관통·비인접 점프는 금지한다.

## ⚠️ GIT 명령 절대 금지 (CRITICAL — 예외 없음)
- **`git restore`, `git reset`, `git checkout`, `git commit`, `git push` 등 모든 git 명령은 사용자가 명시적으로 직접 언급하지 않는 한 절대 실행 금지**
- 2026-03-03 사고: git restore 무단 실행 → 커밋 안 된 작업 전체 삭제 (복구 불가)
- **[🔴 2026-10-06 correction — original kept above: the statement above is no longer fully accurate. `CLAUDE.md` rule 5 was revised: a short list of read-only git commands is now allowed without being told, and every other git command still needs the user to name it explicitly. Read `CLAUDE.md` rule 5 for the current list — it is deliberately not copied here (a copy goes stale).]**

## 게임 컨셉
- 장르: 헥스 그리드 기반 1v1 실시간 전략 (RTS)
- 플랫폼: 모바일 세로 화면 (9:16, Android/iOS)
- 테마: Clash of Clans 스타일 Orthographic 이소메트릭 (55도 틸트), 3D 메시
- 매칭: P2P Host-Client (Unity Relay NAT 관통)

## 핵심 게임플레이 루프
1. 시작: 양 팀 Castle 자동 배치 + 시작 골드 500
2. 확장: 타일 점령 → 인구 한도 증가 → 건물 건설
3. 생산: 배럭 → 유닛 생산 큐 → 랠리포인트 설정 → 자동 공성
4. 전투: 유닛이 이동 중 인접 적 자동 공격 (IDamageable)
5. 승리: 적 Castle HP = 0이 될 때까지 공성

## 토픽 파일 인덱스

| 토픽 파일 | 내용 |
|---|---|
| [core-systems.md](core-systems.md) | 핵심 시스템별 **확정 설계 상세** — 연구소 유닛 강화·전투 스탯 ×10 / 헥스 그리드 / 유닛 스탯표 / 특수 유닛 AoE 밸런스 / 건물 / 자원 / 인구 / GameSystemRules 요약 / 전투 / 생산 시스템 5규칙 / 승패 조건 |
| [ai-scenarios.md](ai-scenarios.md) | 싱글플레이 AI 시스템(2026-06-10 완료) — 시나리오 에셋 구조, Phase 4단계, 3종족 시나리오 A/B/C와 생산 건물 라인 표 |

> 이 파일에는 **매 기획 작업마다 필요한 것**(컨셉·루프·관점·멀티 기획·완료/미결 목록·비주얼 목표)만 남긴다. 수치와 표가 큰 확정 설계는 2026-08-24에 위 두 토픽으로 옮겼다(삭제 아님 — 원문 그대로 보존).

## 팀별 관점 (확정)
- Blue팀: 자기 Castle 맵 하단 → 화면 하단에 보여야 함 (그대로)
- Red팀: 자기 Castle 맵 상단 → 화면 하단에 보여야 함 (반전 필요)
- 채택 방식: **ViewConverter** (좌표 변환, 메시 뒤집기 없음)
  - `ToView(pos) = 2*mapCenter - pos` (Red팀만, Blue팀은 항등)
  - 유닛 이동 방향도 FlipDirection() 적용
  - 카메라 Z축 180° 회전 방식은 폐기 (메시 뒤집힘 문제)

## 멀티플레이 기획
- Host = Blue팀, Client = Red팀
- 서버(Host) 권위 모델: 모든 행동 서버 검증
- 동기화 대상: 건물 배치, 유닛 생산, 타일 소유권, 자원, HP, 승패
- 클라이언트 예측: 유닛 이동 (로컬 즉시 + 서버 동기화)
- 재접속: 30초 대기 후 남은 플레이어 승리 처리

## 구현 완료 기능
- 헥스 그리드 (PointyTop/FlatTop 듀얼 지원)
- 유닛 이동 + A* 경로탐색
- 유닛 3D Animator 기반 애니메이션 (IsWalking/IsDead/Attack)
- 전투 시스템 (IDamageable, 이동 중 자동 공격)
  - **전투 거리 정밀도 개선 (2026-03-02)**: 월드좌표 기반 거리 체크 (IEntityPositionProvider)
  - FlatTop 인접 타일 거리 = 0.866 world units 균일 → 단일 임계값으로 정밀 판정
- 건물 배치 (Castle/Barracks/MiningPost)
- 자원 시스템 (골드 수입/지출)
- 인구 시스템
- 유닛 생산 (수동/자동 + 랠리포인트 + 공성)
- 승패 판정 (Castle 파괴)
- HUD (골드/인구/타일 카운트)
- 멀티플레이 인프라 (Lobby/Relay/NGO Phase 1~8)
- ViewConverter (팀별 관점 반전, 구현 완료)
- **2D→3D 전환 완료 (2026-02-27~2026-03-01)**
  - XZ 평면 좌표계, Orthographic 55도 틸트 카메라
  - Animator 기반 유닛, sortingOrder 폐기
  - **건물 3D 모델 완료** (Castle/Barracks/MiningPost — Meshy.ai Image-to-3D, Blue/Red 팀별 프리팹)
  - **헥스 타일 3D 모델 완료** (ProBuilder Cylinder + SG_HexTile Shader Graph)
  - **금광 타일 3D 오브젝트 완료** (크리스탈 바위 더미, GoldMineTile.prefab)
  - **랠리포인트 마커 완료** (RallyPointMarker.prefab)
- **팀별 피아식별 에셋+코드 연동 완료 (2026-03-14)**
  - 유닛 Blue/Red 프리팹: Pistoleer, Assault(돌격소총병), Sniper(저격총병)
  - 건물 Blue/Red 프리팹: Castle, Barracks
  - 반응형 팝업 UI: ProductionPopup/BuildingPopup 앵커 기반 배치 전환
  - 팀별 초상화 동적 업데이트: ProductionPanelUI/BuildingPlacementUI Show() 시 팀별 스프라이트 교체
  - Assault/Sniper 생산 버튼 추가 (ProductionPanelUI) ✅
- **전투 범위 수정 (2026-03-14)**: epsilon +0.1f 제거 → 타일 점령 타이밍 정상화

> 여기 있던 「싱글플레이 AI 시스템 (2026-06-10 완료)」 상세(시나리오 구조 · 3종족 시나리오 A/B/C · 생산 건물 라인 표 3개)는 2026-08-24에 [ai-scenarios.md](ai-scenarios.md) 로 옮겼다.

## Rematch map — settled gameplay rules (2026-09-15, shipped and verified on device)

**Single source for the rules themselves**: `Assets/_Project/Docs/GameSystemRules/GameSystemRules_RandomMap.md`
rule 14 (and its 2026-09-14 revision block). What follows is only what a design decision needs on hand.

- 🔴 **A rematch never offers a map choice. A new random map is drawn every time.** User ruling:
  *"재경기는 「같은 맵 / 새 맵」을 따로 선택하지 않고, 무조건 무작위로 새 맵이 결정된다. 추가 UI나 작업도 필요 없다."*
  This applies to **both singleplayer and multiplayer**. There is **no `SameMap`/`NewMap` option, no
  third button on the result screen, and no condition line in the opponent's rematch popup.**
  Do not re-propose any of those — they were deliberately removed, not forgotten.
- 🔴 **The same map archetype coming up twice in a row is NOT a defect, and no avoidance check is to
  be added.** User ruling: *"무작위로 같은 맵이 연속으로 나오는 것은 문제가 아니다."*
  Device testing on 2026-09-15 produced exactly this (Canyon twice, then ObstacleOpen twice, out of
  9 matches); seed, mine count and hash all differed, so they were **different maps** anyway.
  The old "discard a candidate whose hash equals the previous map's" clause was deleted because it
  **could not do the job it was written for**: the map's seed is part of the hashed bytes, so identical
  terrain with a different seed passes the check, and a normal generation path can never trip it.
  The only path it ever caught was **the fixed fallback template**, and a fallback being used twice is
  something to **surface, not hide** (the warn-level log key for it already exists).
- **What carries over between rematches**: team, race and the rest of the match settings. What is
  re-drawn: map archetype, neutral mine count, starting mine side, terrain detail, mine positions.
- ⚠️ **Balance-relevant gap that is still open** — the map computes an `InitialGold` from its mine
  count and ships it across the wire, but **nothing consumes it**. Actual starting gold still comes
  from `Economy.StartingGold`. 🔴 **The 5000 on screen is a test-phase development value, not a bug**;
  the planned release value is **500**, subject to balancing (user ruling). 🔴 **Changing that one
  number does not satisfy the rule** — the rule's table is per-mine-count (1 mine 700 … 6 mines 200),
  so wiring mine count to starting gold is a **separate job**, scheduled "with balancing".
- ⚠️ **Result-screen UX is still undecided and is the next job** — whether map-prep failure shows a
  popup (rules M-3/M-4 leave it blank on purpose), what is shown during the wait, and how the 30s
  auto-return countdown interacts with it. Those three must be decided **together**; `ROADMAP.md`
  holds the row and is the single source.

## 미구현/미결 기획 항목
- 카메라 각도 최적화 (현재 55도 적용, 테스트 후 조정 가능)
- ~~AI Inspector 에셋 작업 (AIScenarioConfig_Spirit/Transcendence.asset 생성 + 수치 입력)~~ ✅ 완료 (2026-06-10): 3종족 단일 에셋 구조로 완성
- AI 실기 테스트 (빌드오더 동작 확인)
- 사운드/BGM
- 튜토리얼
- 밸런싱 (AI delay 수치는 예비값 — StatsReference.md 확정 후 경제 시뮬레이션 재조정 예정)
- PlayFab 백엔드 연동 (계정/랭킹/인앱결제)
- 멀티플레이 로비 UI 완성

### 2026-07-20 - 유닛 이동·공격 규칙 v2 확정

- 서버 권위를 유지한 공통 행동 단계를 AlignToMove / Move / Acquire·Chase / AlignToAttack / Windup / Impact / Recovery로 확정했다.
- 이동은 10° 이내에서 시작하고 이동 중 15°를 넘으면 재정렬한다. 공격은 5° 진입·8° 유지 기준이며, 커밋 전 취소는 무비용이고 커밋 후에는 쿨다운을 환불하지 않는다.
- 공격 전달 방식은 MeleeContact / Hitscan / ProjectileImpact / TravelingArea로 분리하고 TargetScope·AreaShape·Effect·Schedule은 독립 축으로 둔다.
- BloomFairy의 성공 발동 후 3초, Windup 포함 총 4초 예외는 유지했다. 구체 규칙은 `GameSystemRules_Units.md`와 `GameSystemRules_UnitCombatSynchronization.md`가 권위다.
- 문서 설계만 완료했으며 25종 런타임 구현·멀티 검증은 아직 0/25다.

## 비주얼 목표
- 레퍼런스: Clash of Clans, Clash Royale
- 스타일: 카툰/스타일라이즈드, 밝고 선명한 색상
- 뷰: Orthographic 55도 탑다운 이소메트릭
- 모바일 최적화: 로우~미드폴리 3D 모델
### 2026-07-16 - Profile/ranking UX policy update

- Lobby Profile/Ranking cloud slice is complete from a UX-policy perspective: verified email/Google users should have a nickname code, Profile shows account/profile/stats/rank, and Ranking lists only eligible leaderboard entries.
- Nickname setup remains mandatory for first verified login before entering Lobby; nickname change is available from Profile as a modal flow.
- Next UX decision: email verification abandonment. Fresh sign-up verification and existing unverified-login retry should be treated as separate states so the player understands whether going back cancels sign-up or only exits verification retry.
