# Asset Prompt Crafter Memory — Hexiege

## 프로젝트 렌더링 컨텍스트 (확정, 2026-02-27)
- 카메라: Orthographic + X축 55도 틸트 (Clash of Clans 스타일)
- 좌표계: XZ 평면 (Y=0 바닥, Y=높이)
- UI만 2D 스프라이트 — 타일/건물/유닛은 3D 메시
- 비주얼 목표: Clash of Clans/Royale 스타일 카툰/스타일라이즈드

## 에셋 현황

### 완료된 에셋
- **Pistoleer (유닛)**: `Assets/_Project/Models/Units/Pistoleer/Pistoleer.fbx`
  - 프리팹: `Assets/_Project/Prefabs/Units/Human/Unit_Pistoleer_{Blue,Red}.prefab` (애니메이션 작동 확인 완료)
  - 애니메이션 클립: `Assets/_Project/Animations/Units/Pistoleer/Pistoleer_[Walk|Dead|Shoot].anim`
  - Avatar: Pistoleer.fbx 기준 (추가 유닛은 Copy From Other Avatar)
  - Animator Controller: `IsDead`(bool) 파라미터 1개 + `Any State → Dead` 트랜지션만 존재
  - 스테이트 이름 (코드와 반드시 일치): **Walk**, **Attack**, **Dead**
  - Walk = 기본 Entry 스테이트, Loop 재생
  - Attack/Walk 전환은 Animator.Play() 직접 호출 (트랜지션 없음)
- **헥스 타일 (FlatTop)**: ProBuilder Cylinder로 제작 완료
  - 프리팹: `Assets/_Project/Prefabs/Tiles/` 에 저장 (테스트 확인 완료)
  - mat_tile_top: `SG_HexTile` Shader Graph, mat_tile_side: #3A3A3A 단색 Lit

### SG_HexTile 쉐이더 그래프 상세 (경로: Assets/_Project/Materials/ 또는 Shaders/)
**그래프 구조**:
```
Color (TileColor, 기본 #BCBCBC) ──────→ A ──┐
                                             Lerp → Fragment [Base Color]
Color (BorderColor, 고정 #3A3A3A) ──→ B ──┤
                                             T ←── HexBorder.Border(1)

Position (Object Space) ──→ HexBorder.Position(3)
0.02 (float literal) ──────→ HexBorder.BorderSize(1)

Metallic = 0, Smoothness = 0.5, Emission = 0
```

**HexBorder Custom Function HLSL**:
```hlsl
float2 p = abs(float2(Position.x, Position.z));
float d = max(p.y, p.x * 0.866 + p.y * 0.5);
Border = step(0.433 - BorderSize, d);
// Border=1이면 테두리, Border=0이면 중앙 → Lerp(TileColor, BorderColor, Border)
```

**팀 색상 연동 (중요)**:
- Blackboard에 `_BaseColor` (Color, Reference: `_BaseColor`, Default: #BCBCBC) 프로퍼티 추가 필요
- 상단 Color 노드(TileColor)를 `_BaseColor` 프로퍼티 노드로 교체해야 `material.color = teamColor` 동작
- 미수정 시 `HexTileView.UpdateColor()`가 호출돼도 색 변화 없음 (하드코딩 상태)
- `HexTileView.cs`에서 `material.color` 대신 `material.SetColor("_BaseColor", ...)` 사용 필요
  - `material.color`는 내부적으로 `_Color`를 변경하므로 커스텀 Shader Graph에는 동작 안 함 (확인됨)

**Border 색상 커스터마이징**:
- 하단 Color 노드(#3A3A3A)도 `_BorderColor` Blackboard 프로퍼티로 교체 가능 (선택 사항)

### 완료된 건물 에셋 (2026-03-01 확정)
- **모든 건물/오브젝트는 헥스 타일 1칸 안에 배치 — XZ 풋프린트 1.0 unit 이내 (공통)**
- 건물 간 크기 차이는 높이(Y축)로만 표현
- 프리팹 구조: 빈 루트(0,0,0) + 자식 FBX 메시(회전/Y 보정)
- 건물 프리팹 저장: `Assets/_Project/Prefabs/Buildings/Building_[Name].prefab`
- 머티리얼 저장: `Assets/_Project/Materials/Buildings/mat_[buildingname].mat`
- 텍스처 저장: `Assets/_Project/Texture/Buildings/tex_[name]_albedo.png`

| 건물 | Scale Factor | 자식 Y Position | 자식 Y Rotation |
|------|-------------|----------------|----------------|
| Castle | 50 | 0.43 | 45° |
| Barracks | 40 | 0.33 | -135° |
| MiningPost | 35 | 0.24 | 45° |
| GoldMineTile | 35 | 0.14 | 0° |

### 완료된 기타 에셋
- **금광 타일 오브젝트** (2026-03-01 완료): 크리스탈 바위 더미
  - 프리팹 경로: `Assets/_Project/Prefabs/Tiles/GoldMineTile.prefab`
  - 건물이 아닌 타일 오버레이 — HexGridRenderer에서 생성, MiningPost 건설 시 숨김
- **랠리포인트 마커** (2026-03-01 확정)
  - 프리팹 경로: `Assets/_Project/Prefabs/Misc/RallyPointMarker.prefab`
  - 구조: FBX 단일 루트 (빈 루트 불필요 — GameConfig에서 코드로 위치/회전 제어)
  - Scale Factor: 25
  - 위치/회전 보정: `GameConfig.RallyMarkerOffset`, `GameConfig.RallyMarkerEuler`로 Inspector에서 조정

### 유닛 프리팹 보정값 (확정)
| 유닛 | Scale Factor | 자식 Y Position | 자식 Y Rotation |
|------|-------------|----------------|----------------|
| Pistoleer | 0.25 | -0.1 | 30° |
| Pistol(무기 FBX) | 0.25 | - | - |

- 유닛 프리팹 구조: 빈 루트(UnitView 부착) + 자식 FBX(보정값 설정)
- Y Position 보정: 자식 FBX 로컬 Y (GameConfig.UnitYOffset에 더해짐)
- Y Rotation 보정: 자식 FBX 로컬 Y (ApplyDirection() Y 회전에 더해짐)

## Meshy.ai 프롬프트 패턴

### 스타일 기본 키워드 (모든 에셋 공통)
```
Clash of Clans style, stylized cartoon, isometric game asset, mobile game,
colorful, clean geometry, low-poly to mid-poly, orthographic top-down view
```

### 유닛 프롬프트 구조
```
[스타일] humanoid character, [직업/설명], T-pose, rigged humanoid,
Mixamo compatible, [색상/재질], game ready
```

### 건물 프롬프트 구조
```
[스타일] [건물 타입], isometric building, static mesh, [크기 힌트],
[색상/재질 특징], game asset, clean silhouette
```

### 타일 프롬프트 구조
```
[스타일] flat hexagonal tile, FlatTop orientation, 1.0 unit width,
0.1-0.2 unit height, [바이옴/재질], game terrain tile
```

## FBX 임포트 설정 (Unity)

### 유닛 (리깅 있음)
- Scale Factor: 1.0
- Rig Type: Humanoid
- Avatar: Copy From Other Avatar (Pistoleer Avatar 사용)
- Animation: Extract animations from FBX OR 별도 .anim 파일 사용
- 애니메이션 네이밍: `[UnitName]_[State].anim` (예: Pistoleer_Attack.anim)

### 건물/타일 (Static Mesh)
- Scale Factor: 모델마다 개별 설정 (Castle=50, Barracks=40, MiningPost=35 — Meshy.ai cm 단위 출력 기준)
- Rig Type: None
- Animation: None
- Read/Write: Off (최적화)

## 에셋 폴더 구조
```
Assets/_Project/
├── Models/Units/[UnitName]/[UnitName].fbx
├── Models/Buildings/[BuildingName]/[BuildingName].fbx
├── Models/Tiles/HexTile/HexTile_[Type].fbx
├── Animations/Units/[UnitName]/[UnitName]_[State].anim
├── Textures/ → tex_[name]_albedo.png
├── Materials/ → mat_[name].mat
└── Prefabs/Units/, Buildings/, Tiles/
```

## Mixamo 연동 (Pistoleer 기준)
- FBX 업로드 → Auto Rigger → Humanoid 리깅
- 다운로드: FBX for Unity, Without Skin (애니메이션만)
- 애니메이션 클립 이름: Unity에서 `[UnitName]_[State].anim`으로 명명
- Attack 클립: "Firing Pistol" 또는 유사한 사격 애니메이션 선택

## 머티리얼 공통 설정 (확정)
- **Smoothness 기본값: 0.3** — Roughness 맵 대신 슬라이더로 통일 (모든 Meshy.ai 모델 기본)
- **예외: 금속 오브젝트(권총 등) → 0.5** (실제 테스트 기준, 반사감이 더 자연스러움)
- **Emission: OFF** — Meshy.ai FBX에서 _EmissionColor=(1,1,1,1)로 추출될 수 있음 → 반드시 제거 (흰색 버그)
- Metallic 맵: sRGB 체크 해제 (선형 색공간)
- Normal 맵: 파란색 단색이면 사용 가능, 흰/회색 단색이면 사용 금지
- Roughness 맵: URP 미지원 → 무시 (Smoothness 슬라이더로 대체)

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

## 알려진 제약사항
- **Meshy.ai 생성 모델은 리메시 후 약 3,000 tri로 제작** (건물/오브젝트 공통 기준)
- 모바일 최적화: 3,000 tri 이하 유지 (유닛 포함 동일 기준)
- 텍스처: 2의 거듭제곱 해상도 (1024×1024 권장, 모바일이면 512×512 고려)
- Albedo만 사용 (노말맵/스페큘러 필요 시 별도 언급)
- 폴리카운트 초과 시: Blender Decimate Modifier (Ratio 0.7~0.8) 사용
- MiningPost는 금색/랜턴 요소로 인해 Emission 버그 발생 위험이 Castle/Barracks보다 높음
- Meshy.ai가 cm 단위로 출력하면 Scale Factor 0.01 또는 Blender에서 재출력
- Shader가 Standard로 잘못 설정되면 URP에서 핑크색 — Import 후 Lit으로 교체 필수
