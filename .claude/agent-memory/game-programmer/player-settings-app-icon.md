# Player Settings — Android app icon

<a id="android-app-icon-slots-2026-11-30"></a>
## Android app icon slots (2026-11-30, user device PASS 2026-12-02)

Task: `Assets/_Project/Docs/_Tasks/2026-11-30/09_34_android-adaptive-app-icon/` (Plan §14), commit `d5716ad`.
Guide (current composition, what goes where): `Assets/_Project/Docs/Assets/UIAssetGuide.md` 「앱 아이콘 (Android)」.

- **Kind number ↔ kind (`ProjectSettings.asset` › `m_BuildTargetPlatformIcons` › Android):**
  `m_Kind` **0 = Legacy · 1 = Round · 2 = Adaptive**. Confirmed by setting each kind by name through the Unity API
  in a scratchpad copy and reading the YAML (the two 6-slot groups 0 and 1 have identical sizes 192~36, so the
  number cannot be read from the file; an earlier recollection of the opposite order was wrong).
  Adaptive sizes are 432 · 324 · 216 · 162 · 108 · 81. `m_SubKind` is empty for all Android slots.
- **Adaptive layer order:** one slot's `m_Textures` holds **two** textures — **[background, foreground]**
  (Unity `customLayerLabels` Background | Foreground).
- **Textures now in the slots:** Legacy `icon_app_legacy` (GUID `bcade59e…`), Round `icon_app_round` (`4d750db0…`),
  Adaptive [`icon_app_adaptive_bg` (`a3cfef72…`), `icon_app_adaptive_fg` (`ccdd0ef2…`)]. Same image in all six sizes
  of a kind. Default icon slot `m_BuildTargetIcons` keeps `icon_app` (`e02918dd…`).
- **How the setting reached the repo:** the scratchpad copy's `ProjectSettings.asset` differs from the repo
  (`androidUseCustomKeystore` repo 1 / copy 0), so never copy the file. Unity in the copy also **reorders the Kind 2
  entries to the front of the block on save**, so even a block-only swap would produce an order diff. What was done:
  keep the repo's original entry order and fill only the 18 `m_Textures` lines; `git diff` = those lines only.
  The user's Unity may reorder the block on its next save (assumption — not observed); content is unchanged.
- **Deprecation:** the editor shows 「Legacy and Round icons are deprecated and will be removed in a future version of
  Unity」 — works in 6000.3.5f2; may disappear on a Unity upgrade.
- **Generator:** `Tools/AssetGen/make_appicon.py` (1024² ×4; foreground = `icon_app1` scaled into the safe circle,
  557 px = 0.5439, max visible-pixel distance 312.6 ≤ 312.9; Legacy/Round art 0.80, Legacy square corners).
  Output goes to `./assetgen_out/`, not `Assets/`; keep existing `.meta` (GUID) when replacing.
- **Import (all four):** Sprite Single · mipmaps off · Bilinear · Android override max 1024 · Automatic (reported
  ASTC 6x6) = UIAssetGuide 「Unity Sprite Import 설정」 standard.
- **Evidence boundary:** user device PASS (「의도대로 잘됐어」); device model / Android version not reported, Android 7.1
  (Legacy/Round) display unobserved, APK not opened. The white-background cause (launcher wrapping a transparent icon)
  is *consistent with* the result, not directly observed. Redesign later = ROADMAP low-priority row.
