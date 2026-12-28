# VFX presentation — contracts, recipient fitting, tower bolt, caster-owned VFX, charge units, server projectiles, EagleArcher hand arrow, tower attack profile

Lessons verified against the code on branch `claude/vfx-code-followups` (commit `84b6ff2a`, 2026-10-15)
and confirmed by the user's field tests (3 rounds, 2026-10-13~15). Task record:
`Assets/_Project/Docs/_Tasks/2026-10-13/13_53_vfx-code-followups/{Research,Plan}.md` (Research 8~10, Plan 10/12/13).
All of this is presentation only — no server damage / target / HP / RPC path changed.

## 1. SkinnedMeshRenderer.BakeMesh output is in the renderer's LOCAL space

- `smr.BakeMesh(mesh, true)` (useScale = true) returns vertices in the renderer Transform's local space with
  the renderer's (and parents') scale already *undone*. To get world points you must multiply by
  `smr.transform.localToWorldMatrix` (position + rotation + **scale**).
- The bug (editor tool `Assets/Editor/Tools/UnitRecipientFitMeasureTool.cs`, fixed in `84b6ff2a`, old line kept
  commented around line 332): it used `Matrix4x4.TRS(position, rotation, Vector3.one)`. Production unit prefabs put
  the body under `Unit_xxx_Mesh` scaled 0.2~0.3 (Armature lives below it), so skinned heights/radii were recorded
  ~3.3~5x too large (Pistoleer height 1.71 instead of ~0.34). The MeshRenderer path (Tank/CannonCart) already used
  `localToWorldMatrix`, so vehicles looked right — the two paths disagreed silently.
- Guards now in place: tool warns when height > 1.2 m, radius > 0.43 m (half a hex tile ~0.87 m) or height < 0.1 m
  (still writes the row); self-validation `ValidateRecipientFitMeasurement` (`RunUnitActionSelfValidation.VfxConnections.cs`)
  requires Pistoleer 0.2~0.6 m and Tank taller than Pistoleer (cross-checks that both paths share one space).
- **Lesson:** when a tool has two measurement paths (skinned vs static mesh), assert a cross-path relation on real
  prefabs, not just that each path returns "something". A wrong table looked like a prefab/preset problem in the
  field ("poison/heal too big and high") — check the data source before tuning values on top of it.

## 2. Particle contracts are enforced by code — a prefab that violates them never plays

- **Mesh particles must never be flat (VineTower thorns; fixed 2026-12-28, no flash on phone recordings 2026-12-29; was "suspected cause, fix in progress"):** hidden thorns had size-Y 0 but width 0.5, so they were drawn as a flat disc; the broken normals made it extremely bright and Bloom turned it into a 0.03~0.07 s white flash on every attack. When hiding a Mesh-mode particle by size, bring **all** axes to 0 together. Regression check `[THORN T-5]` scans the whole life. Values live in `Tools/AssetGen/vinetower_vines/build_small_thorns.py`; regenerate the prefab from it, do not hand-edit. The small white blob at a unit death is the existing `vfx_unit_death`. Record: `Assets/_Project/Docs/_Tasks/2026-11-02/14_40_vinetower-attack-design/Plan.md` 17-7.
- Bloom heal (`VfxPoolItem.PlayBloomLoop`): rejects only when the prefab has **0** ParticleSystems (old
  `!= 5` check kept commented, R-1). Every system must be loop ON, not unscaled time, Stop Action None, Local
  simulation, burst count 0 — otherwise playback is refused before Play (`BloomHealEffectPresenter` records
  `Fault / RecursivePSContract`; the HoT itself still heals). Logs print the real count (`RecursivePS=<n>`).
- Burn / poison (`VfxPoolItem.PlayTimedDamage`): at least 1 system, each loop ON + Stop Action None, else it throws
  ("Damage loop contract").
- Validator asserts authored count >= 1 and lease count == authored count — never hard-code a particle count
  from one prefab revision (the user removed `Bloom_Ring`, 5 → 4, and the heal VFX silently disappeared).
- *(2026-10-26 added)* An enabled VelocityModule whose x / y / z curves use different `minMaxState` modes logs the engine
  error "Particle Velocity curves must all be in the same mode" **on device only** (12,007 lines in one Android match; the
  Editor RuntimeLog does not capture engine errors). Fix = make all three axes the same mode, keep the values
  (`fb77548c`: Fox / Inferno impact prefabs x · z 0 → 3 to match y). Fixture E-5 in
  `RunUnitActionSelfValidation.ProjectileDeathHold.cs` now checks every enabled VelocityModule in the project.

## 3. Recipient (status VFX) fitting — `UnitEffectConfig` table + presets

- `UnitEffectConfig` `_recipientFits` per UnitType: `radius`, `height`, `footOffset`, `manualScale`.
  Uniform scale = `manualScale` if positive, else `height / RecipientReferenceHeight (1.0)`; clamped; missing row = 1.
- Computed once at play (`PlayTimedDamage`, `PlayBloomLoop`); Follow uses the stored value (no per-frame bounds —
  deterministic, same on Host and Client). Final scale = original × preset `Scale Multiplier` × fit scale;
  position = pose position + pose rotation × (preset `Local Position Offset` + `footOffset`).
- The table is filled only when the user runs `Hexiege/Effects/Measure Unit Recipient Fit` (asset saved on run).
  User then tunes per effect through the presets — confirmed working 2026-10-15; tuning is data work, not code.
  Values at commit `91371e55` (user): re-measured table Pistoleer height 0.342, max height ~0.53, max radius ~0.41,
  `manualScale` 0 everywhere; Heal and Poison `Scale Multiplier` 2, Burn 1; all `Local Position Offset` 0. Tuning continues.
- ⚠️ `manualScale` also changes that unit's RuneSpire chest height (§4) because chest height derives from the same
  uniform scale.
- *(2026-10-26 added)* The timed-damage Play log line prints the applied fit (`FitScale=`; BearGuard 0.53 = its table height) — read it
  before suspecting a per-unit scaling bug. A "hard to see" status VFX can be occlusion (flame narrower/lower than the body), not size
  data; that BearGuard case was handled by the status-effect Task (§10 — burn v2, user-test PASS 2026-10-27). *(2026-10-27 updated; old: "an unverified hypothesis with a pending user choice (server-projectile Research 17-9, Plan U-20)" — the U-20 row in that Task still reads open.)*

## 4. RuneSpire (Spirit AutoTower) bolt — `VfxPoolItem.TowerBolt.cs`

- Target resolved **once** at play (UnitView + UnitData reference + VisualRootProjector); `LateUpdate` re-reads the
  rendered position; on dead / replaced data / inactive / unreadable pose it freezes at the last endpoint and never
  re-tracks (no ID re-lookup — ID reuse safe). Human tower and Mushroom impact never enter this mode.
  *(2026-11-03: the bolt branch and the queue's target resolution are now chosen by the tower attack profile kind
  `Beam` (`EffectManager.TowerAttackNeedsTargetTracking`), not `Race == Spirit` — §12. Behaviour unchanged.)*
- Source = tower + preset offset rotated by **yaw only**, so the offset Y is a world height (RuneSpire preset Y 0.65 =
  crystal). Root aims in **3D** at endpoint; `Bolt` local Z scale = 3D distance (divided by root scale).
  `Impact_Sparks` is a child of `Bolt` at local Z 1 — do not move it separately (distance would apply twice).
- Endpoint = rendered feet + chest height; chest height = `UnitEffectConfig.GetChestHeight` = uniform scale × 1.0 ×
  `ChestHeightRatio` (default 0.6); unit not in table → 0.6 m fallback.
- The first design (4-B: "ignore height, XZ only") matched the written plan but not the user's intent; a preset
  offset cannot fix a horizontal aim. When the user names a visual anchor ("crystal", "chest"), design the aim in 3D.
- **Fixed 2026-11-10 (was OPEN 2026-10-15):** if the target is already dead when the bolt begins, tracking never starts and
  the endpoint is snapshot Impact + chest height (line 172), not the rendered pose — still true; the chest height now comes
  from the type captured at receive time (§4-1). *(2026-10-15 correction — original said the check
  is `TryReadEndpoint` line 76; that line is the mid-flight death check. Dead-at-begin is rejected earlier — see §4-1.)*
  Ordering fact: `TowerCombatUseCase.ExecuteTowerAttack` reads the impact position (223~226), then applies damage
  (241), then builds/publishes the snapshot (245/248) — so a lethal hit always reaches this branch on server/Host/single
  (Client HP ordering not traced). The user sees a slight endpoint offset only in this case. Suspected
  snapshot-vs-rendered mismatch is an **unverified hypothesis** — log both positions at begin before changing code.
  Using the rendered pose here would touch Buildings 「방어 타워 시스템」 rule 12 ("추적 불가로 시작할 때") — ask the
  user before any rule change.

<a id="4-1-bolt-endpoint-when-the-tower-hit-kills-the-target--done-2026-11-10"></a>
## 4-1. Bolt endpoint when the tower hit kills the target — DONE 2026-11-10 (was: HANDOFF, OPEN)

**Result (2026-11-10, `_Tasks/2026-11-09/19_52_runespire-bolt-death-endpoint/` Plan §12):** cause = H0 (fixed 0.6 m chest
height on the untracked branch). Fix F0 `b495ce0`: `HitPresentationQueue.ReceiveAttackEffect` captures the target
`UnitType` per snapshot key (View data if the id matches → domain `_unitSpawn.GetUnit` → none), and
`EffectManager.PlayAttackEffect(…, UnitType? boltCapturedTargetType = null)` uses `GetChestHeight(type)` on the untracked
branch (unknown → 0.6 m). Endpoint position unchanged (snapshot Impact), rule 12 wording unchanged; F1/F2/F3 not done.
User test PASS (one multiplayer match). Old comment blocks (§6 + 2 F0 blocks) deleted in `fa3934c`.
Lessons:
- **Capture what you need at receive time, not at play time.** Play runs on the next `Update`; by then the target is
  gone. Host/single receive runs **synchronously inside the server `ExecuteTowerAttack`** (subscription on
  `OnAttackEffectConfirmed`, HitPresentationQueue ~949), so the capture and diagnostics swallow their own exceptions.
- **Client tower instant kill ⇒ `TargetViewMissing`, Host/single ⇒ `TargetDead`.** On the Client the death RPC destroys
  the object before the next play; the attack-effect RPC still arrived first in this sample (`AliveAtReceive=true`,
  `TypeSource=View` 12/12), so no RPC/schema change (F3) was needed. Sample = 1 match, TideSpirit only.
- **Log verdict keys (`[BOLT-END]`, `Diag=TowerBoltEnd DiagRev=1 Fix=F0`, kept `개발`):** `Begin` lethal rows
  `Branch=Untracked`, `ChestSource=Table`, `ChestDeltamm=0`; `End` `FallbackKnownType=0`, `ChestSourceFallback=0`,
  `TypeUnknownAtReceive=0`, `MaxAbsChestDeltamm`, `MaxHDiffmm`; `Receive` `HDiffmm` (Client 1~66 mm, ≤ ~6.6 cm, user
  saw no problem). `Fault` is the only `Warn` line.
- H4 (snapshot HP > 0 but dead at play) was 0 in this sample — cause still unknown.

*(Below: the 2026-10-15 handoff, kept as written. Line numbers are of `84b6ff2a`.)*

Single source: `Assets/_Project/Docs/_Tasks/2026-10-13/13_53_vfx-code-followups/Plan.md` §13-4 (ROADMAP 「VFX 후속 ①」 — *row deleted 2026-11-10, done*).
Symptom (user, 2026-10-15): endpoint slightly off only when this very hit kills the target; living / moving targets are fine.

Verified code facts (line numbers at `84b6ff2a` — re-read before editing):
1. `Application/UseCases/TowerCombatUseCase.cs` `ExecuteTowerAttack`: reads source/impact 223~226 (`GetUnitWorldPosition`,
   zero → `HexToWorld` hex centre) → `target.TakeDamage` 241 → snapshot `_effectIdentity.Create` 245 → publish 248.
   Lethal hit ⇒ target already dead when the presentation begins (server/Host/single; Client order not traced).
2. `Presentation/Effects/HitPresentationQueue.cs` `ResolveTowerBoltTarget` (267~): line 278 `!data.IsAlive` →
   `TargetDead`, returns `default` (no View/Data). Called at 246.
3. `Presentation/Effects/VfxPoolItem.TowerBolt.cs` `BeginTowerBolt`: no reference → `Untracked(TargetDead)`,
   endpoint = `snapshotImpact + up × chestHeight` (~172). Living path ~165 uses `VisualRootProjector.PresentationPosition`.
4. `Presentation/Effects/EffectManager.cs` 550 `ResolveBoltChestHeight(boltTarget.Data)` → 560~563: `Data == null` ⇒
   `UnitEffectConfig.FallbackChestHeight` **0.6 m**, not the table value (Pistoleer height 0.342 → table chest ~0.21 m).
5. `Infrastructure/UnitWorldPositionProvider.cs` `GetUnitWorldPosition` (35~) = unit GameObject **root** position, while the
   living endpoint is the VisualRoot projection — different sources. Client flipped view converts at HitPresentationQueue 235~236.

Hypotheses (ALL unverified): H0 fixed 0.6 m chest height lifts the endpoint (strongest code-level candidate, worst on small
units); H1 snapshot root position ≠ rendered pose; H2 impact not at the feet / hex-centre fallback; H3 only in the flipped
(Red / Client) view.

First diagnostics (approval needed, no behaviour change): in the untracked branch log snapshot Impact, rendered positions
read via `s.TargetId` (Projector + Pose, if the View is still active), chest height used vs `GetChestHeight(type)`, reason —
append to the existing `AttackEffectIdentity.Record` outcome (Dev/Editor only). Collect on Host and Client screens, Blue and
Red views, with a one-shot kill. Do not change behaviour until a hypothesis is confirmed.

Candidate fixes: F0 chest height from the snapshot target's UnitType even when dead (rule 12 wording seems unaffected —
it already says "table, else 0.6 m"); F1 use the rendered pose at begin if readable (changes rule 12 「추적 불가로 시작할 때」
— user approval before the rule change); F2 correct the snapshot impact source/flip; F3 extend snapshot/RPC (out of this
task's "do not change" scope — separate design). None changes damage/target/HP.

## 5. Caster-owned attack VFX — EffectPreset 「Stop When Caster Dies」

- `EffectPreset.StopWhenCasterDies` (on for `EffectPreset_FoxMagician_Attack`, `EffectPreset_InfernoSpirit_Attack`).
  `EffectManager` binds the item to the caster (`BeginCasterOwnership(caster, caster.Data)`).
- Two layers (`VfxPoolItem.CasterOwned.cs`): UnitView death event / `OnDisable` → `EffectManager.StopCasterOwnedAttackEffects`
  stops only that caster's items; per-item `Update` safety net stops if the caster view is destroyed, inactive,
  holds different data, or is dead. Stop = stop emitting **and clear** particles, then return to pool.
- Does not apply to death / tracer / impact / tower / status VFX. User-confirmed PASS (2026-10-13, 2026-10-15).
- *(2026-10-19 added)* For charge units the same stop is also called on **attack cancel before launch** — see §8.

## 6. Commented-out old logic — DELETED 2026-11-10 in `fa3934c` (was: still present, delete only after §4-1 passes — user decision 2026-10-15)

*(2026-11-10: §4-1 passed, all six below plus the two F0 blocks were deleted — comment lines only, 36 lines, no executable
change. Not in this list and still present: `RunUnitActionSelfValidation.VfxConnections.cs` `[2026-10-13 R2-2 비활성화]`
XZ expectation block (~1645) — deletion not decided.)*

R-1 `VfxPoolItem.cs` ~164 · R-5 `VfxPoolItem.cs` ~210 · R-4 `VfxPoolItem.TimedDamage.cs` ~42 · R-3
`RunUnitActionSelfValidation.cs` ~1385 · R2-X1 `VfxPoolItem.TowerBolt.cs` ~204 · R3 `UnitRecipientFitMeasureTool.cs` ~332
(line numbers as of `84b6ff2a`; search the `[R… 비활성화` / `[버그 — 2026-10-13 주석 처리]` markers).

## 7. Fixture value equality and generation boundaries

- An inactive UnitView fixture can retain default zero Quaternion metadata. Unity Quaternion `==` is orientation comparison and can reject two unchanged zero values; use `Equals` for exact unchanged components, and exercise both zero and valid identity seeds. Do not hide the fixture bug by changing production initialization.
- Assert lease lifetime separately from emission metadata (scope, target, position, rotation), then preserve charge-once/duplicate-no-consumption checks. Metadata stability alone does not prove every emitter was unreachable; retain the production early-return evidence. *(2026-10-19: the Fox hit-marker early return this refers to is now commented out — Fox hit markers launch the tracer; the old fixture asserts are kept commented. See §8.)*
- Re-read the current branch before applying an earlier fix: concurrent main integration may already contain the authored-particle contract. Preserve unrelated recipient-fit/tower work. Refresh scratch compiler inputs against the actual source set before interpreting missing-source failures.
- *(2026-10-26 added)* **Float hit times: tick fixtures with the unit data's own value.** `HitFrameTimes` are `float`; a fixture that
  ticked with a double literal (`.2d` / `.4d`) ran before the due time widened from float (0.2000000030… / 0.4000000060…) and failed
  although production was right. Tick with `HitFrameTimes[0]` (and derive expected impact times from it) — `ac05e189`, test-only.
- User full-suite PASS is a native-menu acceptance report, not an agent native run or every device/role/gameplay/HP acceptance. After authorized obsolete-assertion cleanup, compare active tokens with exact literal text and keep that no-behavior-change evidence separate from the earlier user run. Exact generations remain in the existing `2026-10-19/15_21_regression-suite-contract-fixes` Task.

## 8. Charge units — charge at `OnAttackCharge`, launch at `OnAttackHit` (2026-10-19)

Commit `8330b5d9` (+ material fixes `f899238f`, `609ba447`). Record: `Assets/_Project/Docs/_Tasks/2026-10-19/11_09_charge-unit-launch-timing/`
Research §9 / Plan §9. Rule: `GameSystemRules_Units.md` rule 17 「차지 유닛 typed marker 계약」. User acceptance: single + multi
**visual** check only (no log verification; regression suite counts as PASS on no user mention since 2026-10-27 — WORKFLOW 「[6] 사용자 테스트」; old: "regression-suite result not reported"). Presentation only — server damage timing unchanged.

- **Detection = clip event, not a type list.** `UnitView.EnsureAttackChargeMarkerCache`: the single clip whose name ends in
  `_Attack` (more than one distinct → false) has an `OnAttackCharge` event → `_hasAttackChargeMarker`. Computed once per
  `Initialize` (reset there first for pooled reuse), or at the first marker if the Animator was missing. `AnimationClip.events`
  allocates a new array per read — never read it per marker. Do not reuse `CanUseNativeAttackPhase` for this: its clip selection
  sits inside a condition that excludes FoxMagician. Guard against silent regression: validator T-4 pins the set of `_Attack`
  clips with `OnAttackCharge` to {FoxMagician, InfernoSpirit}.
- 🔴 **Lease: a charge marker must only *check*, never consume.** One server commit arms the source lease for
  `HitFrameTimes.Length` = 1 marker. If the charge consumes it, the real hit marker is Suppressed and **no projectile fires —
  only in multiplayer** (single never uses the lease, so single tests cannot catch it). Also note
  `TryAcquirePresentationShadowMarkerScope` silently consumes the **impact** lease too — both had to be removed from the charge
  path. Check-only = `IsArmed && RemainingMarkerCount > 0 && !IsSourceOnly && revision == _lastAttackPresentationRevision
  && revision != _lastChargePresentedRevision` (once-per-revision flag, because the clip loops and an unconsumed lease would let
  the next loop's charge pass again). Impact lease: `IsArmed` is enough — while Armed at least one HitIndex remains (the last
  consume flips it to Consumed) — so no new read API was needed in `UnitAttackPresentationPolicy`.
- **Hit marker of a charge unit:** skip `PlayUnitAttack` (would respawn the charge after launch); skip the Inferno VFX-attempt
  diagnostic there (an intentional skip would be counted as a playback failure); play `PlayUnitAttackSfx` next to `PlayTracer`
  (and in the no-EffectManager branch) instead of at the attack-VFX line. SourceOnly hit → nothing at all (no VFX/SFX/tracer).
  Fox observer records (`RecordFoxMagicianTimeline*`) are limited to `chargeOnly` so the hit marker does not double-record.
- **Cancel stop placement:** `StopOwnedChargeEffects` lives in `RetireAndCloseAttackPresentationScope` and
  `PreserveCommittedSourceMarkerAndCloseTargetImpact` (`ClearCombatTargetTracking` reaches both). 🔴 Exclude reason
  `presentation-revision-replaced` — it is the **normal per-revision commit** boundary; stopping there cuts every healthy charge.
  Single `ChangeTarget` does not stop: it fires when a new attack starts, not on a cancel. Before stopping VFX at any lifecycle
  boundary, check whether the normal path also passes through it.
- **Charge prefab length = charge window** (`OnAttackHit − OnAttackCharge`; Inferno 1.3333 s, Fox 1.8333 s), because the hit marker
  no longer touches the charge. Validator T-5 computes each system's real end = (start delay + last emission + max lifetime) /
  simulation speed (last emission = duration if rate-over-time/distance, else last burst time) and requires ≤ window and within
  1/30 s of it. "Duration + max lifetime" is only a conservative bound for continuous emitters.
- **Commented-out (still in code, deletion not yet authorised):** R-1 Fox hit early return, R-2 Fox type guard in `OnAttackCharge`,
  R-3 charge-path consume, R-4 unconditional attack SFX line; validator V-1~V-3 plus several old Fox fixture asserts.
- Known limits (not bugs of this change): Client Inferno charge may be skipped when the commit arrives after 0.1667 s [unverified].
  *(2026-10-26 updated — the other two limits of this commit, "Fox damage number before tracer arrival (rule 19 immediate path)" and
  "number-only after a cancel", belong to the old instant-damage path: server projectile stage D `a0a23423` disabled the Fox
  immediate branch (RM-5; device log `foxPrimary` immediate 0) and cancels the launch with no damage when the charge is cut — §9.)*

## 9. Server-authoritative projectiles — damage at impact, presentation waits for the screen (2026-10-20~26)

Task: `Assets/_Project/Docs/_Tasks/2026-10-19/13_30_server-authoritative-projectile/` (Plan = decisions Q/U, stages; Research 12~17 =
per-stage device logs). Stages A `d09cc4a9` StreamSpirit · B `639ac1aa` Tank/CannonCart · B-2 `64b743c8` kill-shot number · C `b819dc51`
human cannon tower · D `a0a23423` InfernoSpirit/FoxMagician · D-2 `fb77548c` death/burn hold. Rules: `GameSystemRules_UnitCombatSynchronization.md`
「7. 전달 방식별 동기화」 `NET-DELIVERY-PROJECTILE`; do not restate them here. Stage E `5b8fb82e` EagleArcher/MushroomBomber → all 7 units +
human tower done (user-test PASS 2026-10-27); P5 cleanup `9cefe80d` · `b73c0993` · `d77b8e68` (Research §20 / Plan §11), user-test PASS 2026-10-28 *(2026-10-28 updated; old: "user check pending")*. EagleArcher hand-arrow follow-ups → §11.
*(2026-10-27 updated; old: "Remaining units: EagleArcher, MushroomBomber.")*

- **Server model** (`UnitCombatUseCase.Projectiles.cs` header is the map): the `OnAttackHit` offset is now the **launch** time. At launch the
  impact time = launch + (centre distance − target radius) ÷ speed is computed **once and fixed**, attack power is stored; flight is
  ticked every frame (not the 50 ms combat tick). Impact calls the **existing single HP writer** once — units `ApplyAttackDamageCore`,
  towers `IBuildingProjectileImpactWriter` — so armour / building ×2 / DoT / splash stay identical. Target gone at impact → result only,
  no damage. Targets and attackers are held by object reference (ID reuse safe). Speeds live in `Resources/Config/ProjectileConfig.asset`,
  not `UnitStatsConfig`.
- **Classification, not a switch (P5-2 `b73c0993`, 2026-10-27):** `ServerProjectileDeliveryPolicy.IsProjectileUnit` /
  `IsProjectileTower` over the code constants `ProjectileUnitTypes` / `ProjectileTowerRaces` (`Application/Combat/ProjectileDeliveryContracts.cs`)
  decide the path. `ManifestToken` is **computed from the classification** (`6,7,12,17,21,24,26;tower:human`, byte-identical to the old
  switch token so pre-P5 builds still match) and goes into the match-start handshake hash — builds with a different classification refuse
  to start (intended). The self-validation pins the token string. When an RPC's shape changes, also bump
  `PresentationContractSchemaRevision` (`UnitAttackShadowProfileResolver.cs`; 4 → 5 late-join snapshot count, 5 → 6 pre-launch cancel RPC; P5 kept 6).
  *(2026-11-03 note: now **7** — 6 → 7 by the skill activation ClientRpc shape, see [skill-system.md](skill-system.md) §1.)*
  *(2026-11-09 note: now **8** — 7 → 8 by the EMP `TowersDisabledClientRpc`, see [skill-system.md](skill-system.md) §2.)*
  *(2026-11-11 note: now **9** — 8 → 9 by the zone `ZoneMembershipChangedClientRpc`, see [skill-system.md](skill-system.md) §4.)*
  *(2026-10-27 replaced; old bullet: "Per-unit switch: `EnabledUnitTypes` → `ManifestToken` (stage D `6,7,12,17,21;tower:human`) goes into the
  handshake hash …" — the switch lists and `IsServerProjectile*` no longer exist.)*
- **Cleanup lesson (P5, 2026-10-27):** a migration plan's "delete in P5" list can name live code. RM-1 (immediate damage `ExecuteAttack` /
  `PendingHit` / `DelayedAttackDamage`) and RM-10 (tower instant path) are the **only** damage paths of non-projectile units and
  RuneSpire/VineTower — only the "projectile unit may go here" branch was removed. `PlayTracer` stays (non-projectile ranged units call it;
  no tracer prefab → instant callback), `AttackEffectVisual.MushroomImpact` stays (DoT origin value), and `UnitView` `if (!_hasAttackChargeMarker)`
  turned out live (Research §20-4 B-2 had it as unreachable). Source-string gates in the self-validation must change in the **same commit**
  as the code; there was a 4th gate the research missed (`immediatePrimaryPresentation` absence check).
- **Dev END diagnostics after P5-3 `d77b8e68`:** `side=server` v=2 (no `switch=`, unit `path=` is `type:sN` only), `side=server-tower` v=1
  (tower `s/l` kept — `l` = RuneSpire/VineTower instant), `side=server-charge` v=2 (no `foxPrimary=`; verdict FAIL on balance mismatch,
  ATTENTION if any charge cancel is `other`/`invalid-launch-geometry`, else PASS — no fixture drives ATTENTION/FAIL), `side=view` v=3
  (no `switch=`, `path=…/l`, `legacyTracer=`). Format history: Research §20-9.
- **Charge units:** cut during the charge (attacker/target dead or replaced, move order) → server cancels the launch (no projectile, SFX
  or damage) and sends a cancel notice so the Client stops the charge VFX for that attack revision; leaving range is **not** a cancel.
- **Display clock:** `ProjectilePresentationPresenter` draws at `serverNow − 0.10 s` on a pure Client and `− 0` on Host/single (constant
  shared with `AuthoritativeAttackPresentationCoordinator.PresentationDelaySeconds`). The Client server clock was already ~0.05 s behind
  the result arrival, so anything **not** held to the projectile's screen impact shows early on Client only — Host/Editor looks fine.
  Always judge "damage before hit" reports on the **Client device**.
- **What waits for the screen impact:** `HitPresentationQueue` holds projectile-keyed hits (number, hit VFX, punch) and releases them at
  the screen finish (`ReleaseProjectileImpact`); if the target view is already gone the number shows at a fallback point (screen impact
  point or the position remembered when held). D-2 added the two channels that did not wait: a lethal keyed hit detaches the VisualRoot
  as a **death ghost** (`DeferredUnitDeathPresenter`, `UnitView.DeathDeferral.cs`) and plays stop-charge → IsDead → death VFX/SFX →
  removal at the screen impact; the burn VFX start waits likewise (`TimedDamageEffectPresenter`). Both are capped by
  `ProjectileKillPresentationSchedule.MaxHoldSeconds = 0.3` so a lost signal never freezes the view. Server judgement, domain removal
  and NGO Despawn timing are unchanged. Measured: Client death lead 0.043~0.168 s before → `deathMinusImpact` 0.000 for 17/17 after.
- **Diagnosing a "too early" report:** split the channels first (number · hit VFX · death presentation · DoT VFX). In stage D the
  numbers were already held (immediate 0); the user was seeing the death presentation. Compare times on one device clock.

## 10. Status-effect width fit, view pull, burn v2 and the flipped-Client follow (2026-10-26~27)

Task: `Assets/_Project/Docs/_Tasks/2026-10-26/18_34_status-effect-width-fit/` (Research §13 / Plan §10-10 = final state).
Commits: width fit `eb660f70` · view pull `7f787d21` · burn v2 hookup `5dd22db7` (prefab `7d1b9855`, user-made) · follow fix
`ec621589`. User-test PASS 2026-10-27 (04:15 multi: visual "no particular problem", logs normal; suite = PASS on no mention).
Merged to `origin/main` `0a47f37f`; Unity compile after the merge is unconfirmed. Presentation only.

- **Width fit (`EffectPreset` 「Recipient Width Fit」, default off).** At play it rewrites, on **every emission-enabled**
  ParticleSystem, Shape (circle, radius from the `UnitEffectConfig` body `radius`, thickness 1) and multiplies rate/maxParticles by
  the flame count (cap 3); originals are captured and restored on pool return (`VfxPoolItem.TimedDamage.cs` 「폭 맞춤」).
  🔴 Do not enable it on a prefab that already emits around the body perimeter (burn v2) — it overwrites the designed Shape
  radius and can triple particles. It suits only the old "one picture from the body centre" structure.
- **View pull (「Recipient View Pull」 ratio, 0 = off, recommended 1.75 = 1/cos 55°).** World-space offset toward the camera of
  ratio × body radius, computed once at play, not rotated with the unit. On the **orthographic** game camera a camera-ward move
  changes depth only, not screen position/size; a perspective camera breaks that (log suffix `@Perspective`). Off for burn v2:
  back flames hidden by the body give the "wrapping" depth cue.
- **Design lesson:** one large camera-facing billboard with Start Speed 0 read as "an object stuck on the unit" whatever its
  size/count/position; many small flames emitted around the body perimeter (v2) read as burning. Visibility of all three status
  effects is still "not very noticeable" (user) — follow-up in ROADMAP.
- **Stored VisualRoot Transform on the flipped Client.** The VisualRoot is a direct child of the Simulation Root; when NGO turns the
  root in `Update`, the child is dragged along an arc of L × 2 sin(Δθ/2) (L = distance between real and mirrored position, up to
  2× the distance to the map centre) until `VisualRootProjector.LateUpdate` calls `ProjectNow()`. LateUpdate order between the
  presenter and the projector is undefined (no `DefaultExecutionOrder`), so a consumer that **caches** the Transform and reads it
  every frame must call `ProjectNow()` itself right before reading (idempotent; identity on Host/single). Done for
  `TimedDamageEffectPresenter` (projector cached per owner next to `Pose`, `ResolveProjector`); `BloomHealEffectPresenter` still
  has the same bypass (no report yet). Precedent: `TowerBoltTarget.Projector`.
- **Diagnostic `PoseCorrected`** (Editor/Development only, flipped Client only): logs the before/after distance when > 0.05 m and
  only when that owner's peak grows (4 per owner, 64 total, then one `DiagnosticLimit`). 04:15: Client 32 records (Start 14 /
  Follow 18), Delta 0.057~0.406 m, Host 0 — consistent with the cause; lower than the 1~2 m estimate (frame rate / L, unmeasured).

## 11. EagleArcher hand arrow — Write Defaults jump and launch point (2026-10-28)

Task: `Assets/_Project/Docs/_Tasks/2026-10-19/13_30_server-authoritative-projectile/` Plan §12 (12-5 fix A result, 12-7 fix C result).
Fix A `2de0ed28` · fix C `5510b175`, both user-test PASS 2026-10-28. Presentation only — server damage and impact time unchanged.

- **Weapon child defaults must equal the clip value.** The hand arrow `EagleArrow` (child of the right-hand bone, inactive by default)
  had a prefab default ~0.98 m away from the pose the attack clip writes; with Write Defaults ON (`EagleArcher.controller`), the
  0.08 / 0.1 s walk ↔ attack blends crossed between the two and the arrow looked like it jumped. Fix A set the prefab default
  position/rotation to the attack clip's 0 s value. The cause stays a **hypothesis** — the probe shipped in the same commit, so there
  is no before-fix measurement; the evidence is "no jump after the fix". Check this whenever a clip animates a child the prefab also places.
- **Launch point under the hand arrow.** Fix C added an empty child `ArrowLaunchPoint` under `EagleArrow` at local x `0.0042666667`
  (× arrow scale 75 × mesh 0.25 = 0.08 m toward the tip = the tracer prefab's `Arrow` child z −0.08), wired to `UnitView._vfxSpawnPoint`
  on both team prefabs, so the flying arrow starts overlapping the held one. Self-validation E1-2 `RequireArrowLaunchPoint` pins it.
- **Read `_vfxSpawnPoint` only after `ProjectNow()`.** `UnitView.ProjectileLaunchPoint` now reads `PresentationTransform` first (its
  getter projects the VisualRoot) and only then `_vfxSpawnPoint.position`; reading the child first returns last frame's dragged pose on
  the flipped Client (same cause as §10 「Stored VisualRoot Transform」). Shared property: it also corrects the flipped-Client start
  point of every projectile unit with a wired spawn point (Tank, CannonCart, InfernoSpirit, StreamSpirit, FoxMagician); single/Host
  unchanged. Any new VisualRoot-child reader needs the same order.
- **Log diagnostics in place of eyeballing.** `EagleArrowPoseProbe` (`Presentation/Unit/`, Editor/Development only, read-only) printed
  one `[EAGLE-ARROW] side=view v=1 … verdict=` line per view per match, sampling only frames where the arrow is active, in hand-local
  space (unit movement and the Red flip do not leak in); thresholds 0.05 m / 10°, step 0.05 m. Fix A: 4 views PASS, offPose/step 0;
  fix C match: Host 22502 / Client 146092 samples, 0 / 0. **The probe code is deleted** — `6971072d` removed `EagleArrowPoseProbe.cs` + `.meta` and the 3-line `UnitView` call (user decision 2026-10-28: 「투사체 관련 작업이 완료됐으니 로그는 남길 필요 없을 것 같다」). The lesson stays: a read-only, hand-local probe can replace eyeballing for a pose jump; rebuild it if needed (see server-projectile Plan §12-5 for the old format). *(2026-10-28 updated — old: "Keep/delete is a pending user decision (LogRules 「1.2 두 축」 `임시` question).")*
- **Not covered:** the end point height is still at the feet (Plan 10-11 R-A2) and fix B (hide the held arrow at launch) is not done —
  both, with R-A1 / R-A3, will not be done by user decision 2026-10-28 (「됐어 이대로 유지하도록 하자」, Plan §12-8; old: "follow-up
  candidate only"), and no log line records the launch coordinate — "starts at the hand" is the user's visual verdict.

## 12. Tower attack profile — presentation chosen by attack kind, not race (2026-11-03)

Task: `Assets/_Project/Docs/_Tasks/2026-11-02/15_48_tower-attack-presentation-restructure/` (Plan §3 design, §15 result).
User test PASS 2026-11-03 (build multiplayer: Human cannon tower and RuneSpire unchanged on both screens, VineTower damage
only; regression suite PASS before the final deletion and again after it — user report 2026-11-03, no result file).
*(2026-11-03 updated — old: "the re-run after deletion was not yet reported")* Presentation and
sound only — server damage path, `ProjectileDeliveryContracts` tower classification, handshake token and the C-6 source
gate strings are unchanged. Rules: Buildings 「방어 타워 시스템」 rule 12 (rewritten 2026-11-03), Sound rules 3 · 15 · 16.

- **Data:** `Presentation/Effects/TowerAttackProfile.cs` — `TowerAttackKind { Unset=0, Projectile=1, Beam=2, GroundBurst=3 }`,
  `TowerAttackAnchor { Source=0, Impact=1, Muzzle=2 }`, struct `TowerAttackProfile { race, kind, anchor, launchPreset,
  tracerPreset, impactPreset }`; `IsEmpty` = all three presets null. `BuildingEffectConfig._towerAttackProfiles`
  (first row per race wins) with `TryGetTowerProfile(race, out profile)` (false when empty) and `GetTowerAttackKind(race)`.
  The old public lookups `GetAttack(BuildingType, RaceId)` · `GetTowerTracer` · `GetTowerImpact` kept their signatures
  (the editor validation and the server-projectile presenter call them) — only their bodies read the profile.
- **Asset:** three rows — race 0 Human = Projectile / Muzzle / launch+tracer+impact (Pistoleer attack, Cannon tracer, Cannon
  impact); race 1 Spirit = Beam / Source / launch only; race 2 Transcendence = GroundBurst / Impact / launch only
  (`EffectPreset_VineTower_Attack`, added 2026-12-28 — was "No Transcendence row"). A preset in another slot makes a row non-empty
  without a launch preset → `MissingConfiguredPreset` (counted as failure).
- **Snapshot path (`EffectManager.PlayAttackEffect`):** no profile → `TowerProfileEmpty` (not a failure —
  `HitPresentationQueue` excludes it; old token `UnspecifiedTranscendence`, so old and new logs differ); presets but
  `kind == Unset` → `UnsetAttackKind` (failure, programmer's own call); config asset null → `MissingConfiguredPreset`.
  Play position = `ResolveSnapshotAnchor` (Source → tower, Impact → snapshot Impact once, never re-read, Muzzle → tower
  because the snapshot has no muzzle). Rotation = tower→target horizontal for every kind. Only `Beam` calls
  `BeginTowerBolt`. GroundBurst = VineTower since 2026-12-28 (scaled 1~1.75 for wide
  bodies by `UnitEffectConfig.GetGroundBurstScale`); an evaded snapshot puts it at the miss point (both phones 2026-12-29).
- **Keep the two Beam checks on one predicate.** The queue decides whether to resolve the original target and the
  manager decides whether to start the bolt; both call `TowerAttackNeedsTargetTracking` (risk K-1 in the Plan).
- **Server-projectile path:** `BeginServerTowerProjectile` · `PlayServerTowerLaunchCue` · `PlayServerTowerProjectileImpact`
  names/arguments are pinned by the C-6 source-string gate (`RunUnitActionSelfValidation.ServerProjectiles.cs`) — the
  presenter only got **added** lines.
- **Tower attack sound:** `SoundConfig.TowerAttackSoundEntry { buildingType, race, attackClip, attackVolume }`,
  `_towerAttackSoundEntries` (empty; the asset has no key line yet), `GetTowerAttackClip/Volume` (missing → null / 1.0).
  `AudioManager.PlayTowerAttackSfx(BuildingType, RaceId)` → `PlaySfxClip(..., SfxPriority.High)` always. Call sites
  (Sound rule 1: `EffectManager` has no audio, so the caller pairs it): `ProjectilePresentationPresenter` right under the
  tower launch cue (`!launch.AttackerIsUnit && !midFlight`) and `HitPresentationQueue.EmitAttackEffects` right under
  `PlayAttackEffect` (Tower snapshots); both regardless of VFX success, like unit launch SFX. No double play: the Human
  tower does not publish a snapshot when the projectile launcher is wired. No impact SFX (comment, Sound rule 15).
  When adding rows, enter clip **and** volume — a new row's volume is 0 → silent.
- **One-time migration menu:** `TowerAttackProfileOneTimeSetup.cs` moved the asset values and was deleted after the user
  test **without ever being committed** — `git log --all` has no trace of it. The old fields (`_autoTowerAttacks`,
  `_autoTowerProjectiles`, `RaceAttack`, `RaceProjectile`), their asset YAML, `attackPreset`, `PlayBuildingAttack` and
  `PlayTowerAttackVfx` are gone; old asset values remain in commit `7368d7f1`.


## 13. Skill VFX ground height and diagnostic logs (2026-11-09)

Source: `Assets/_Project/Docs/_Tasks/2026-11-04/03_54_emp-tower-disable/` Plan §11-3 (`0d5d43a3`). Contract text:
`Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「코드 계약」 10 · 11 (wins over this note).

- **Symptom → cause:** user: 「발사 이펙트는 타일에 절반이 잘리는 느낌」. Skill aim points are Y 0, the hex tile mesh top is
  Y +0.05 (programmer measured the HexTile vertices) and the tile is opaque with ZWrite, so ground rings at local 0.02~0.04
  vanished and camera-facing flashes lost their lower half. Fix in one place: `SkillActivationVfxPresenter` adds
  `GameConfig.SkillVfxGroundYOffset` (default 0.06 = tile top + 0.01, same height as the forbidden-hatch overlay in
  `HexGridRenderer`); passed in by `GameBootstrapper.Map.cs`, NaN/∞ → default. Applies to **every** skill activation VFX
  (Bombardment too). Presentation only.
- Prefab side: `vfx_emp_pulse` `Core_Flash` local Y 0.05 → 0.35 (billboard size 1.2), `Static_Sparks` shape Y 0.05 → 0.1.
  Bombardment impact layers are Death sub-emitters of the shells (they spawn where the shell dies, at the root 0.06), so
  they were lifted via the sub-emitter **Shape position** (`0cd23ea7`: `Impact_Flash` Shape on · Sphere r 0 · Y 0.35,
  `Fireball` / `Smoke` Y 0.45; billboard bottom = size × ~0.287 below centre on the 55° camera). User visual test pending;
  unverified: Shape position really applies to sub-emitters, shell may die up to ~0.17 lower in one 60 fps frame.
- **Check any new ground-level VFX against Y 0.05**, not against Y 0 — tower / building VFX sit on the building GO
  (which already carries `BuildingYOffset`), skill VFX on the aim point.
- **Diagnostic log pattern (WORKFLOW [4], user rule 2026-11-09):** `GameLog.Dev`, one line per state change, prefix
  `[SKILL-VFX]` / `[EMP-DIAG]`, keys `Diag=…, DiagRev=1, Event=…`, millimetre ints (`RootYmm`, `TileTopYmm`,
  `AboveTileTop`), counters for per-tick events. This let the main session judge 55 activation plays, 23 sent/received
  list matches, 5001~5005 ms durations and `Restarted=False` from logs alone. Kept as `개발` by user decision.

## 14. Code-built particle prefabs — Horizontal Billboard size, Limit Velocity drag (2026-11-29)

Source: `Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/` Plan §13-7 (commit `ce1cd2f`). Standing text:
`Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「코드 계약」 17 and 「Claude 코드 제작」 (wins over this note).

- **Horizontal Billboard shows Start Size ÷ √2.** Start Size becomes the quad's diagonal, so the visible side is ×0.707.
  Probe (Unity batchmode on the scratchpad copy, Xvfb + Mesa capture): Start Size 4.0 → Billboard width 4.00, Horizontal 2.82;
  after ×1.414 the warning ring outer edge read 2.03 vs a 2.02 reference line. So ground layers use Start Size = designed size
  × 1.414 (warning 4.2553 → 6.0179, scorch/ground flash 4.0 → 5.6569, shockwave end 4.49 → 6.3498). Software render only —
  **device GPU not confirmed**. A simulation "edgeReach = centre + size/2" for a Horizontal layer is the nominal half-diagonal,
  not the visible radius.
- Consequence: the 2026-11-18 `vfx_meteor_fall` ring analysis (Start Size 5.56 × peak 0.72) treated Start Size as visible width;
  fall's three ring layers are render mode 2, so that analysis needs re-checking — not settled either way.
- **Limit Velocity over Lifetime drag:** `Multiply by Velocity` OFF = constant deceleration (k=1, v0=6: speed 5.90, 5.80 … 4.80
  at 1.2 s); ON = large when fast, small when slow (k=1, v0=6: 3.56, 2.57, 2.02 … 0.70 at 1.2 s) — close to speed-squared
  (reading of the curve). Pick the model before computing reach. Meteor embers/debris use ON, strength 1; smoke has no drag
  and is split into two burst layers (0.15 s · 0.30 s).
- Build method that worked: editor script in the scratchpad copy only (`Assets/Editor/AssetTrial/MeteorVfxBuilder.cs`,
  never in the repo), empty in-memory scene, `PrefabUtility.SaveAsPrefabAsset`, then a measure pass (per-layer max reach,
  last live particle) and copy of new files only. Generation scripts kept in the repo: `Tools/AssetGen/` (Python).
- **Code-made UI icons — batch of 11 skill icons (2026-12-02, `_Tasks/2026-12-02/04_14_skill-icons-batch/`, files only,
  skill-asset `_icon` wiring deferred to after the `ec15a340` merge).** What held:
  - `make_icons.py` = one `draw_<x>` + one `DRAWERS` row per icon; new shape helpers go to the **end** of `iconlib.py`
    (append-only — `regular_poly_pts` · `round_rect_pts` · `star_pts` · `plus_pts`), never change existing constants. Check
    with sha256 of the 3 trial icons vs the repo PNG (Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 matched). 14 icons ≈ 1 min.
  - Running the scripts creates `Tools/AssetGen/__pycache__/` (gitignored) — delete it after.
  - Keep every coordinate so the outline-inclusive bbox stays 100~924: the brief's numbers ignored the 24 px outer outline
    several times (hex R 400, drop near the edge, flag knob). `subject_bbox` printout catches it.
  - Look at each icon (contact sheet on grey) before trusting a brief: a thin ring curl read as a 「?」 hook, a leaf-maned face
    read as a flower until ears were added, cream sparkles vanished on a cream dome (gold + outline fixed it).
  - `.meta` for a new UI sprite: Unity's own default for a new PNG here is Sprite with `spriteMode: 2` — not the standard. Let
    batchmode import create the GUID, then rewrite the file as `ui_icon_skill_meteor.png.meta` with only line 2 (guid) kept;
    a second batchmode import left the metas byte-identical. The 3 trial metas already differ only in the GUID
    (`spriteID: 5e97eb03825dee720800000000000000` is the fixed single-sprite value, safe to share).
  - Overlap check (brief criterion): 48 px alpha, bbox-normalised IoU, then CIE76 ΔE of main colours. Compact shapes
    (square chip, hexagon, shield, dome) score IoU 0.80~0.85 against each other even when they look different, so ΔE decides
    those; a measured "dominant colour" can be a shading tone (dark steel on three human icons), so report brief HEX too.
  - Wiring (same day, after the `ec15a340` merge): a copy-only editor script (`Assets/Editor/AssetTrial/SkillIconLinker.cs`
    in the scratchpad copy) set `_icon` via `SerializedObject` + `SaveAssets`; the saved line is
    `_icon: {fileID: 21300000, guid: <png guid>, type: 3}` (single-sprite PNG) and nothing else in the asset changed, so the
    repo got exactly 14 × 1 line. Re-running `SupportSkillLoadoutSetup.Run` in batchmode afterwards left the Skills folder
    byte-identical and its 「교체 후」 lines print `아이콘 ui_icon_skill_…`. Sync the Skills folder into the copy first — the
    merge had re-serialised 14 assets and added TideBlessing.
    **[2026-12-21 note — original kept above: `SupportSkillLoadoutSetup` was deleted 2026-12-21 (skill-system.md §12), so the
    re-run check above can no longer be repeated; skill `_icon` lines are edited on the assets directly.]**
  **[🔴 2026-12-09 correction — original kept: the batch above was redrawn in round 2 (`a94df01f` · `fc34768a`); the
  「sha256 of the 3 trial icons」 check and `draw_<x>`/`DRAWERS` structure no longer apply.]** Current structure: `make_icons.py`
  = `pic_<x>` picture functions + `ICONS` table + `build_icon` (two-pass draw so the final outline is 26 px; no-badge picture long
  side 900~910 centred, badged picture ≈ 860 bottom-left, optional mirror) + `badgelib.py` (new — badge disc Ø380 incl. 26 px
  outline at (783,241), drawn at ×4 then LANCZOS). All 15 use `deco=False`. Reproducibility: the script's 15 PNGs matched the
  final drafts byte-for-byte (header comment, 2026-12-08). Replace PNGs in place so `.meta`/GUID and skill `_icon` lines stay.
  Badge dictionary and sizes: `Docs/Assets/UIAssetGuide.md` 「Claude 코드 제작」 (anchor `skill-icon-badge`). Layout trap of the
  slot that shows them: [ui-system.md](ui-system.md) 「Skill-slot icon trap」.
