# Unity AI VFX / SFX prompt lessons

> Moved verbatim from `MEMORY.md` on 2026-12-09 (index split — user 「3번은 나누자」, the file had grown to 393 lines). Content unchanged; the index `MEMORY.md` lists every topic file.

## Unity AI VFX prompt lessons — unit-attached status effects (2026-10-15)

> **Standing rule source (2026-10-15):** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「Unity AI 프롬프트 작성 규칙 — 코드 계약」 — status effects, one-shot impacts (Looping OFF, Stop Action None, ≤ ~1 s, pooled), impact placement (ground at target, single target ≈ radius 0.3), length-adjustable beams (author over local Z 0→1, code scales Z only). That guide section wins if it differs from the notes below.

Source: `Assets/_Project/Docs/_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md` §2, §4-2, §8-2 T-4, §10;
contracts verified in `VfxPoolItem.cs` / `VfxPoolItem.TimedDamage.cs` at commit `84b6ff2a`.
User-approved prefabs that follow these rules: `vfx_infernospirit_burn`, `vfx_mushroombomber_poison` (remade by the
user with Unity AI, commit `10a38cc0`), `vfx_bloomfairy_heal`.

- **State the particle contract explicitly in the prompt** — the game code refuses to play a prefab that breaks it
  (heal checks Looping / Stop Action / Local / no Burst / not unscaled; burn and poison check Looping + Stop Action):
  every ParticleSystem (root included) Looping ON, Stop Action None, Simulation Space Local, no Burst (rate-over-time
  only), not unscaled time — plus Scaling Mode Hierarchy so the game's uniform fit scale resizes the whole effect.
  Ask for all of them on every status effect. Do not ask for a fixed number of particle systems — the code
  accepts any count >= 1 (the heal VFX once disappeared because an old check required exactly 5).
- **Forbid outward Start Speed for effects that sit on a unit.** The first poison prefab emitted `Poison_Bubbles` from a
  circle at Start Speed 0.55~0.75 with ~1.2 s lifetime, so particles travelled ~0.9 world units — past the next hex
  (~0.87) — and read as "poison spreading to 6 tiles". The user's intent was a marker that "this unit is poisoned",
  gathered on the unit. Ask for near-zero start speed / inward or upward drift only, and a short rise.
- **Keep the pivot at the unit's feet, contained in a radius-0.25 cylinder, ~1.0 tall** (the creation standard). The game
  then scales the whole prefab uniformly to each unit's size and offsets it by a per-unit foot offset; a pivot not at the
  feet or an oversized footprint cannot be corrected by that uniform scale.
- **Avoid long upward velocity-over-lifetime travel** for heal-type effects — the first heal rose too high (1.2~1.5 s of
  upward velocity), and that height is multiplied by the unit fit scale too.
- Size/height fine-tuning after import is data work done by the user through the EffectPreset fields
  (`Local Position Offset`, `Scale Multiplier`) and the `UnitEffectConfig` recipient table — not a reason to regenerate.

## Unity AI VFX prompt lessons — area impacts, ground textures, dust (2026-10-19)

> **Standing rule source:** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「Unity AI 프롬프트 작성 규칙 — 코드 계약」 item 5
> (범위 착탄). That guide section wins if it differs from these notes.

Source: QuakeSpirit attack VFX rework, user-approved 2026-10-19 —
`Assets/_Project/Docs/_Tasks/2026-10-13/13_53_vfx-code-followups/Research.md` §13. Final prefab
`Assets/_Project/Prefabs/VFX/Units/vfx_quakespirit_attack.prefab` (layers Ground_Cracks, Dust_Puffs, Dirt_Streaks,
Dirt_Specks, Rock_Debris, Impact_Flash_Core; all Looping OFF, Stop Action None, 1 s, Scaling Mode Hierarchy).

- **Pin down "one tile range" before sizing.** Hex numbers: tile width ~0.866, neighbour centres ~0.78–0.87, neighbour
  outer edge ~1.3. "Target + all 6 neighbours", "to neighbour centres" and "the damage radius" (Quake `_quakeRadius` 1.0)
  give very different sizes. Quake's final visual reaches ~1.6 by explicit user choice (visual > damage judgement is an
  accepted decision, not a bug) — always ask and record that choice.
- **Ground decals: state transparency and composition explicitly.** Asking for "one texture with 6 fissures on a
  transparent background" first returned a square cracked stone slab. Ask for fully transparent background (alpha 0),
  N fissures radiating from the centre, empty outer border — then check the PNG really is transparent.
- **Measure the texture before setting Start Size.** Fissure tips sat at ~95% of the texture half-width (measured from
  the PNG alpha), so Start Size 3.4 → tips ~1.6 from centre.
- **Dust = soft smoke-texture puffs of medium size that billow slowly.** A few large particles each carrying a whole
  plume image read as "stamped pictures sliding"; tiny grains read as specks. Approved: Quake `Dust_Puffs` (shared
  `Mat_VFX_Smoke` tinted brown via Start Color, 12 puffs, size 0.6–0.8 growing ~1.3x, Limit Velocity dampen) — same
  material as `vfx_cannon_impact.prefab` `Smoke_Puff`.
- **Tint shared materials via Start Color; never edit them** — `Mat_VFX_Smoke` is referenced by several prefabs.
- **Layers with Scaling Mode Local ignore the root/preset `Scale Multiplier`** — tune them per layer, or set every layer
  to Hierarchy if the whole effect must scale together.
- Attack-slot effects rotate with the attacker's facing, so radial patterns follow the attack direction, not the world
  hex grid.
- Iteration leftovers `Mat_VFX_QuakeDust` + `vfx_quake_dust.png`, `Mat_VFX_GroundCracks` + `vfx_ground_cracks.png`
  (unreferenced as of `d1a994fb`) were **deleted 2026-10-19 by user decision** (`344dfa42`, GUID refs 0). Lesson kept:
  check GUID references before deleting iteration leftovers — `Mat_VFX_QuakeDustGrain` is still in use.

## Unity AI VFX prompt lessons — material texture colour, charge length (2026-10-19)

> **Standing rule source:** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「Unity AI 프롬프트 작성 규칙 — 코드 계약」 items 6–7.
> That guide section wins if it differs from these notes.

Source: `Assets/_Project/Docs/_Tasks/2026-10-19/11_09_charge-unit-launch-timing/` Research §9-3 / Plan §9-2 (user visual check 2026-10-19).

- **The material's texture colour multiplies the particle colour.** Shown colour = Start Color / Color over Lifetime × texture.
  `Mat_VFX_SharpSpark` uses the RuneSpire bolt texture `vfx_sharp_spark.png`, which is **teal** (avg RGB ~89/237/238, handed-over
  figure). InfernoSpirit's orange embers (`Ember_Trail` tracer, `Embers` impact) looked **green** on it; fixed by switching to
  `Mat_VFX_GlowAdditive` (white `vfx_soft_glow.png`) and colouring via the layer. For warm effects (fire, embers, gold) name a
  white-texture material in the prompt; check a shared material's texture colour before picking it by name ("Spark"). Do not edit
  the shared material. `Mat_VFX_SharpSpark` is still on FoxMagician tracer/impact `Sparkles` and RuneSpire attack (user changed
  Inferno only).
- **Charge (wind-up) prefabs must end exactly at launch.** Length = clip `OnAttackHit − OnAttackCharge` (InfernoSpirit 1.3333 s,
  FoxMagician 1.8333 s); the game does not replay or stop the charge at launch, so the prefab must finish on its own. Compute every
  child system's end = start delay + last emission (Duration end if rate over time, else last burst time) + max lifetime — Fox
  `Wisps` had Duration 2 + lifetime 1.0 (tail to ~3 s); fixed to Duration 0.8333 + lifetime 1.0. Build the "gathering" feel with
  normalised curves (Size over Lifetime, rate curve); shortening Duration with the same rate cuts total particle count
  proportionally (Fox Wisps ~2.4x fewer, user accepted). Charge presets keep 「Stop When Caster Dies」 ON.

## Unity AI VFX prompt lessons — burn v2, perimeter flames (2026-10-27)

> **Standing rule source:** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「Unity AI 프롬프트 작성 규칙 — 코드 계약」 item 2. That guide wins.

Source: `Assets/_Project/Docs/_Tasks/2026-10-26/18_34_status-effect-width-fit/` Research §11-4 (prompt gist, values handed over by
the main session) and §13 (user-test PASS 2026-10-27).

- **One large camera-facing flame picture reads as "an object stuck on the unit"**, and random re-spawn positions read as "jumping
  sideways" — code-side width/count/position fitting did not fix that. The approved v2 (`vfx_infernospirit_burn_v2.prefab`) asked
  for small flame tongues rising from the **edge** of a body circle (radius 0.25 / height 1.0 creation standard), embers, a
  ground glow (Horizontal Billboard) and a faint smoke wisp; Looping + Prewarm, Local, Hierarchy, Burst 0, Start Speed 0, Velocity
  over Lifetime x·y·z in the same mode, total max particles 33 across 4 emitting layers (root emits nothing; 5 systems).
- The game turns off width fit and camera-ward pull for this prefab — say in the prompt that the prefab itself must wrap the body.
- User verdict after the follow fix: usable, but burn/poison/heal are all "not very noticeable" → a visibility follow-up is in
  ROADMAP (candidates: colour/brightness contrast, preset scale, ground ring/glow, emphasis at the moment the effect starts).
  Poison/heal v2 remakes are a candidate there (user: consider them if the burn result is good).

## Unity AI VFX prompt lessons — meteor redesign: opaque mesh body, trails (2026-11-02~03)

Source: `Assets/_Project/Docs/_Tasks/2026-11-02/14_25_race-support-skills-design/Plan.md` §7-3 (decisions 27~30). The first
`vfx_meteor_fall` (commit `0e9df53b`) was rejected by the user (「몸체가 네모난 이미지 같은 게 떨어지고 꼬리도 이상하다」); the main
session found the cause in **our prompt**, not the user's work. Lessons for any falling/flying body:

- **`Mat_VFX_Cannonball` is an opaque material** (`_Surface: 0`, blend One/Zero). It works only with Renderer **Mesh** mode +
  built-in **Sphere** mesh (as in `vfx_cannon_tracer.prefab`). On a Billboard it renders as a **square**. Before naming a
  material in a prompt, check whether it is opaque or transparent and which render mode its source prefab uses.
- **Do not stretch a blob texture (fire/smoke puff) onto Trails** — it became a strange band. For a tail, use a separate
  **World**-space particle layer emitting by **Rate over Distance** (the Inferno tracer prefab has three layers with Rate over
  Distance 10 / 6 / 5 — checked in its YAML 2026-11-03).
- **Transparent particles in front of an opaque mesh body:** pull the flame layers toward the camera (the redesign used
  (0, 0.74, -0.52), along the 55° orthographic view direction) so the opaque sphere does not hide them. On the orthographic
  camera this changes depth only, not screen size/position.
- **Units in the Particle System UI** (handed over by the main session, not re-measured here): Trails **Lifetime is a ratio**
  of the particle lifetime (0~1), and **Size over Lifetime is a multiplier** of Start Size — do not write them as seconds /
  world sizes in a prompt.
- Build a new body from an **approved structure** instead of from scratch: the meteor body is the Inferno tracer
  (`vfx_infernospirit_tracer`) scaled ×5 plus a rock sphere (Rock_Core, mesh). Body size is fixed (root scale 1); only the
  warning and impact scale with the skill radius. VFX production is paused (Unity AI credits, decision 30). **`vfx_meteor_body`
  status: made (commits `dd9f577` · `43dbf22`), connected to the falling-body slot (`36f5d60`), no field-check record. Spec gap:
  no Rock_Core and no camera pull — it is 9 flame/smoke particle layers only** (`_Tasks/2026-11-29/10_47_procedural-asset-trial/`
  Research 4-2). Who made it and with what is unknown (commit message 「.」). *(2026-11-30 — was 「prompt delivered, not made yet」)*

## Unity AI VFX prompt lessons — ground height above the tile top, billboard height (2026-11-09)

> **Standing rule source:** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「Unity AI 프롬프트 작성 규칙 — 코드 계약」 item 10
> (「지면 높이 0.06」) and item 11 (tower status VFX). That guide wins if it differs from these notes.

Source: `Assets/_Project/Docs/_Tasks/2026-11-04/03_54_emp-tower-disable/Plan.md` §11-3 (`0d5d43a3`). User: 「발사 이펙트는 타일에
절반이 잘리는 느낌」 on `vfx_emp_pulse`.

- **The ground is not Y 0 for visuals — the hex tile top is Y 0.05 and opaque (ZWrite).** Anything below it is hidden. Skill
  activation VFX are now played with the root at **Y 0.06** by code, so a ground-hugging layer (ring, glow, decal) at local
  Y ≥ 0 shows; the old EMP rings at 0.02~0.04 with the root at 0 were invisible. Tower/building VFX start from the building
  GameObject (already raised), not from Y 0. In prompts, give heights relative to the root and say the root sits just above the tile.
- **Camera-facing billboards need half their height above the tile top.** With the 55° tilted orthographic camera, keep the
  centre ≥ 0.05 + (size ÷ 2) × cos 55° (≈ 0.29 × size above the tile top). `Core_Flash` (size 1.2) was raised from local
  0.05 to 0.35 (0.41 with the root — the formula gives ≈ 0.39; doc-side calculation, not measured in game).
- **Sub-emitters spawn where the parent particle dies, not at their Transform.** Bombardment shells die at the root
  height (0.06) and every impact layer is a Death sub-emitter, so flash/fireball/smoke were clipped. Fix `0cd23ea7`: raise
  them through the sub-emitter **Shape position** (`Impact_Flash` Shape on, Sphere radius 0, Y 0.35; `Fireball` / `Smoke`
  Y 0.45) — user visual test pending, Shape-position effect not yet seen on screen. In prompts for impact layers, state the
  Shape position height (≥ 0.05 + size × 0.287 above the death point's world height), or use a top-level layer.
- **Looping status VFX on towers (`vfx_emp_disabled`):** all particles Looping ON; code stops emission at the end, so the
  visible tail = the max particle lifetime (0.8 s now). Size/height per race is tuned later through EffectPreset Y offset
  and scale only (X/Z offsets are ignored) — tower heights are not measured yet.

## Unity AI SFX prompt lessons — unit / tower attack sounds (2026-11-02~03)

> **Standing rule source:** `Assets/_Project/Docs/Assets/VFXSFXGuide.md` 「SFX 카테고리별 가이드」 → 「1. 유닛 공격 사운드」
> (bundle rule, tier tone table, length caps, and the **「프롬프트 공통 블록」** code block to copy for every attack SFX)
> and 「SFX 프롬프트 추가 원칙」 (normalizer). Bundle / tier per unit: `Assets/_Project/Docs/Assets/UnitAttackProfile.md`.
> Those documents win over this note.

Source: `Assets/_Project/Docs/_Tasks/2026-11-02/13_39_unit-attack-sfx-tiering/` Research §1-3 · §2 · §11, Plan §2~4 · §7 · §17.

- **Unity AI ignores audio specs.** Prompts asked for mono, short length and loudness; the output was stereo, a fixed
  1.045 s with trailing silence, and the frequency hint was not followed. Keep the spec lines in the prompt anyway, but
  tell the user the file must go through `Hexiege/Audio/Normalize Selected SFX` (mono, trim, -26 dB, peak -1 dBFS;
  length-cap warning by file name). Do not promise a length or level the tool has not produced.
- **Attack motion comes only from documents or the user.** Take each unit's motion / weapon / material from
  `UnitAttackProfile.md` (or the combat audit `Assets/_Project/Docs/Assets/UnitCombatAssetMatrix.md`). If the motion is
  not there (「미확인」), **ask the user before writing the prompt** — never infer it from the old per-unit keyword table
  (it was wrong for 6+ units: e.g. EmberSpirit / BoulderSpirit are melee arm slams, not fire / rock throws) and never
  label a guess as "user description" (`.claude/mistakes.md` 2026-10-27 entry).
- **Tone:** "cartoon + weighty" — cartoon visuals but solid, not toy-like, clear when many sounds overlap, short tail.
  BloomFairy heal cast is the exception (clear, soft chimes). **No game names in prompts** — describe the feel by its
  traits. Weapon-bundle sounds are race-neutral.
- **Scope facts:** ranged units get a launch sound only (no impact); charge-up is silent; multi-hit units use the same
  sound per hit. Shared bundle files are used by several units (same-clip limit 3 applies to all of them together).
- Prompt writing (stage 1-D) proceeds after the 2026-11-03 user test; ask the Plan §14 「제작 전」 questions first
  (e.g. Q-7 EagleArcher motion / bowstring focus).
