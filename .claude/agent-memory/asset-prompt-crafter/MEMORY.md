# Asset Prompt Crafter Memory — Hexiege

> **Index (2026-12-09 split — user 「3번은 나누자」).** This file holds only what every task needs plus links. Details live in
> the topic files below — open the ones relevant to your task. Memory rules: `.claude/MEMORY.md` 「🔴 Agent Memory Management Rules」.

## 프로젝트 렌더링 컨텍스트 (확정, 2026-02-27)
- 카메라: Orthographic + X축 55도 틸트 (Clash of Clans 스타일)
- 좌표계: XZ 평면 (Y=0 바닥, Y=높이)
- UI만 2D 스프라이트 — 타일/건물/유닛은 3D 메시
- 비주얼 목표: Clash of Clans/Royale 스타일 카툰/스타일라이즈드

## Topic files

- [3d-pipeline.md](3d-pipeline.md) — asset status (Pistoleer, hex tile + `SG_HexTile` shader, buildings, units, rally marker …),
  Meshy.ai prompt patterns, FBX import (unit Humanoid / static-mesh scale factors), folder layout, Mixamo, material defaults
  (Smoothness 0.3, Emission OFF), known limits (≈3,000 tri, cm-unit output, pink shader).
  🔴 **Read before writing any Meshy.ai / 3D model prompt or import instruction.**
- [unity-ai-vfx-sfx-prompts.md](unity-ai-vfx-sfx-prompts.md) — Unity AI VFX prompt lessons (status effects, area impacts,
  material texture colour, burn v2, meteor body/trails, ground height & billboards) and SFX lessons (unit/tower attack sounds).
  Standing source: `Docs/Assets/VFXSFXGuide.md`. 🔴 **Read before writing a Unity AI VFX or SFX prompt.**
- [code-production-briefs.md](code-production-briefs.md) — Claude code-production briefs (icon/SFX/VFX brief values that
  passed, lessons) and the skill icon effect-badge dictionary (arrow = stat change, red ally / blue enemy, yellow special,
  legibility sizes, what failed), plus the MistShrine icon (draft sequence, `DIRECT_ICONS` path, relaxed guide for
  formless mist/light/water — 2026-12-10). Standing source: `Docs/Assets/UIAssetGuide.md` 「Claude 코드 제작」.
  🔴 **Read before writing any code-production brief or a new skill icon / badge.**
