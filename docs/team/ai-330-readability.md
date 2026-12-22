# AI-330 Readability follow-ups (AI-325, AI-326, AI-328 art-director reviews)

Presentation only; no sim, footprint or save change. Branch `c/ai-330-readability`.

## Changes

1. Selection ring and cue: the gold stroke (1.0, .82, .2) is now bone white (.97, .96, .92) with the existing dark outer and inner strokes; the boot-dash cue is white (247, 245, 236) with its dark edge. White contrasts with every seat colour (Cobalt, Vermilion, Violet, Marigold, Emerald, Teal). There was no hostile ring distinction, so none was added. Fixture `cue has N white texels` replaces the gold-texel count.
2. Marigold vs gold: the seat colour is only read by unit materials, silhouettes, corpse bars, portraits and minimap actor dots (resource sites and the gold HUD icon never use it). Marigold ramp (shadow / base / light) moved toward orange: before `A8660A / F2B21B / FFE07A` = (168,102,10) / (242,178,27) / (255,224,122); after `9E5A08 / EE9A1A / FFD070` = (158,90,8) / (238,154,26) / (255,208,112). Minimap Marigold dot (base lerped .15 to white): (244,189,60) before, (241,173,60) after; gold tile is (190,160,60). Each minimap actor dot now has a 1 px dark edge so it separates from the gold tiles. Still apart from Vermilion (216,67,46) and from the bronze Orc/Dwarf wood tones.
3. Gold worker stand (atlas art only): while an atlas gold gatherer works (order Gather, resource 0, work > 0, no cargo) the drawn position eases (6 ticks, SmoothStep) to the mine door column, one cell south (`sx`, `min(y, sy - 1.05)`), so the pick swings on the dirt in front of the door against the dark door frame instead of the grey stone flank. Draw position only (`AshAndIronPresentation.UpdateEntity`); the logical cell is untouched. A Peasant drawn half behind a mine roof is the AI-319 occlusion silhouette, not a stuck fade (fade alpha only applies inside the mine for non-atlas art).
4. Delver hood: not done (needs a mask or art change; not a one-line tweak).
5. Occlusion silhouette: 0.35 alpha (was .55), a 1 texel pale (.97, .94, .82) outline, and the shader clears the stencil it draws on (`Pass Zero`). Root cause (AI-330b): not a bounds, `_MainTex`, scale or per-frame bug. Logged in a dev build for every Orc, Dwarf and Human unit: the silhouette sprite is the unit's current frame, same rect, texture, bounds and lossy scale as the body, with the OcclusionSilhouette shader. The block was the sum of overlapping silhouettes: `?cshow=1` stands three wide Grunt frames (91x70 px, 2.4 u) within one cell behind the roof, and each drew at .55 with `Pass Keep`, so they stacked into one near-opaque roof-sized block. `Pass Zero` plus .35 alpha fixes that; each silhouette now shows only the covered part of its own shape.
6. Orc Great Hall: `GreatHallScale = .64` (was .71 shared) in `FirstMatchAtlasArt.BuildingSc`; other six Orc buildings stay .71. Human Hall unchanged. The TapPick fixture still uses `BuildingScale` for its generic tolerance.

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: `AI004_OPENING_FIXTURES_SUCCEEDED` printed (no new rule, no new key). Pins: 587 lines, 0 diff vs `.tmp/pins-current.txt`.
- Dev web builds `AI018_WEBGL_BUILD_SUCCEEDED` (ASH_DEV_BUILD=1), served from the worktree; `check-web --mobile ?art=atlas` PASS.
- Captures 412x915 (dpr 2): `unity/Logs/ai330-shots/` (`before-*` from the AI-328 build on port 4250, `after-*` from this branch). Script `unity/scripts/shot-ai330.mjs`.

## Weak spots

- The gold worker spot is a draw offset: the pick still overlaps the lower stone of the mine on tall frames; final judgement by the art director.
- Delver hood still reads Marigold-heavy.

## AI-330b

- Capture PNGs untracked (`git rm --cached`); origin/main (bbc0a4f, AI-320) merged without conflicts.
- Merged tree: `RunOpeningEconomy` exit 0 with the marker; pins 597 lines, 0 diff vs `.tmp/pins-current.txt` (CR ignored). Dev build `AI018_WEBGL_BUILD_SUCCEEDED bytes=59268601`, port 4260, `check-web --mobile ?art=atlas` PASS. A temporary diagnostic log was used for the root cause and removed afterwards.
