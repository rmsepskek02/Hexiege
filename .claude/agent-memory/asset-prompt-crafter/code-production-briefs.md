# Claude code-production briefs and skill icon badges

> Moved verbatim from `MEMORY.md` on 2026-12-09 (index split — user 「3번은 나누자」, the file had grown to 393 lines). Content unchanged; the index `MEMORY.md` lists every topic file.

## Claude code-production briefs (2026-11-29~30, `_Tasks/2026-11-29/10_47_procedural-asset-trial/` Plan §13)

> **Standing source:** `Assets/_Project/Docs/Assets/CommonAssetGuide.md` 「제작 경로」 (which assets, procedure),
> `UIAssetGuide.md` 「Claude 코드 제작」 (icon criteria), `VFXSFXGuide.md` 「Claude 코드 제작」 (SFX/VFX criteria). They win.

- **New role (user 2026-11-29: 「넣어야할거같고」):** besides AI-tool prompts, write a **code-production brief** — a spec table
  (shape, HEX colours, size/length, layers, source guide per value), not a Unity AI prompt. game-programmer runs
  `Tools/AssetGen/` scripts. Route per asset (user verdict): UI icons · simple UI images · UI/button-level SFX = OK by code;
  VFX = trial; BGM = simple attempt planned; textured illustration / realistic sound / 3D = existing AI tools.
- **User verdict on the first batch (verbatim):** icons 「기존 이미지에 비해서 조금 단순한 느낌은 있지만 이정도면 괜찮을거같아」;
  sound 「사운드도 버튼 사운드정도로는 괜찮고」; meteor 「메테오도 이정도면 괜찮을거같은데 이미 vfx_meteor_fall이 있어서 이걸
  쓰는게 나을거같아」. So code art reads **simpler** than the AI-made metal/gem style — say so up front in a brief.
- **Icon brief values that passed:** draw at 4096 → downscale to 1024; near-black outline `#0A0A0A` 20~24 px (existing icons:
  10~18 px near-black, uniform); subject within 100~924 px; ≤ 3 cel-shade tones + 1 top highlight arc + 1~2 sparkles; check at
  48 / 64 / 128 px; no pure team blue/red. Icon import standard = **Bilinear** (user decision 2026-11-30, UIAssetGuide
  「Unity Sprite Import 설정」); `ui_icon_gold.png.meta` is Point (`filterMode: 0`), so don't copy its filter.
  *(2026-11-30 — was "which is standard is a user decision, still open")*
- **SFX brief lessons:** state both targets (loudest-50 ms RMS −26 dB **and** peak ≤ −1 dBFS) — the normalizer lowers gain on
  peak limit and leaves RMS below −26. Brief decay values were too short for the target length: programmer lengthened click
  body τ 18→24 ms, gun tail τ 90→140 ms, blade fundamental τ 95→120 ms. If you list τ values, list the same number of partials
  (the brief had 3 partials and 5 τ; programmer added ×13.34 for the 5th).
- **VFX brief lessons:** (1) a Horizontal Billboard layer shows **Start Size ÷ √2** — write the visible size and let the
  build apply ×1.414 (measured on software render; device GPU unconfirmed). (2) Limit Velocity drag differs by
  「Multiply by Velocity」 (OFF = constant deceleration, ON ≈ speed-squared); a reach computed with one model is wrong for the
  other — the brief's 「k=3 → ≈1.87」 did not match; build used ON, strength 1. (3) Meteor warning: the user prefers a
  **`vfx_meteor_fall` derivative** (copy, remove Meteor_Core · Meteor_Fire · Meteor_Smoke) as a separate task; the code-made
  `vfx_meteor_warning` is kept unused (「우선 삭제하지말구 놔둬보자」).

## Skill icon effect badges — dictionary and legibility (2026-12-02~09, `_Tasks/2026-12-02/04_14_skill-icons-batch/` Plan §15 · §16)

> **Standing source:** `Assets/_Project/Docs/Assets/UIAssetGuide.md` 「Claude 코드 제작」 (anchor `skill-icon-badge`). It wins.

- **Principle (user, verbatim):** 「스킬의 이름과 효과를 정확히 직관적으로 표현하는게 중요해」 — the picture keeps the skill's
  name/race meaning (「각 종족의 특성을 담은 이름의 의미도 어느정도 포함되면좋겠어」), a top-right badge states the effect.
  Picture and badge may share a motif.
- **Grammar:** arrow = stat change; disc colour = **who benefits** (red `#C22F3C` ally buff · blue `#1A5FB4` enemy debuff),
  white symbol. No arrow = special effect, yellow `#F2B90F` disc + dark-brown `#2B1A0C` symbol (white on yellow is 1.8:1).
  No badge = pure damage (bombardment · air strike · meteor).
- **Fixed dictionary:** sword = attack · boots = move speed · helmet = defence · heart = heal / yellow: shield = barrier ·
  snowflake = freeze · tower + bolt = EMP · cloud = smoke. Same effect = same badge. A new effect needs a user-approved symbol.
- **What failed (so don't repeat):** (1) badge bottom-left — user wanted top-right. (2) colour by arrow direction
  (up red / down blue) — replaced by "who benefits", so 「damage taken ↓」 became helmet ↑ red. (3) bespoke per-skill badges
  (chevron for speed vs ↓ for slow) — user: 「수액의늪과 숲의순풍은 서로 반대되는 효과일텐데 배지아이콘도 서로 다르고 일관성이나
  직관성이 너무 떨어지는거같아」 → opposite effects must share the symbol and differ only by arrow/colour. (4) abstract badges for
  smoke etc. — 「배지가 무슨의미인지 사실 파악하기 어려운거같아」 → depict the thing (cloud without canister).
  (5) decorative sparkles on no-badge icons — removed 「불필요한거같으니까 없애자」.
- **Legibility sizes:** 48/64/128 px checks are screening only; the real slot shows the icon at ~175 px (1080 wide) / 117 px
  (720), badge ~65 / 43 px (edit-mode render capture, not Play mode). Answer 「too small?」 questions with these, and say
  plainly whether a capture was Play mode or not (the main session once had to correct that).
- **Sizes that shipped:** disc Ø380 at (783,241) of 1024; badged picture long side ≈ 860 bottom-left (roots-of-regeneration
  820, 5.2% overlap accepted), unbadged 900~910 centred; outline 26 px; no sparkles. Area balance outside ±20% on 4 icons
  (bombardment · air strike · sacred-tree awakening · tide blessing) accepted.
- Show 1~2 drafts first, then the set; the user also asked for a dictionary sheet (each symbol × ↑red/↓blue at real size)
  before the 15-icon pass — do that again for any future badge change.
