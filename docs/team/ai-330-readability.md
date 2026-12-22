# AI-330 Readability follow-ups (AI-325, AI-326, AI-328 art-director reviews)

Presentation only; no sim, footprint or save change. Branch `c/ai-330-readability`.

## Changes

1. Selection ring and cue: the gold stroke (1.0, .82, .2) is now bone white (.97, .96, .92) with the existing dark outer and inner strokes; the boot-dash cue is white (247, 245, 236) with its dark edge. White contrasts with every seat colour (Cobalt, Vermilion, Violet, Marigold, Emerald, Teal). There was no hostile ring distinction, so none was added. Fixture `cue has N white texels` replaces the gold-texel count.
2. Marigold vs gold: the seat colour is only read by unit materials, silhouettes, corpse bars, portraits and minimap actor dots (resource sites and the gold HUD icon never use it). Marigold ramp (shadow / base / light) moved toward orange: before `A8660A / F2B21B / FFE07A` = (168,102,10) / (242,178,27) / (255,224,122); after `9E5A08 / EE9A1A / FFD070` = (158,90,8) / (238,154,26) / (255,208,112). Minimap Marigold dot (base lerped .15 to white): (244,189,60) before, (241,173,60) after; gold tile is (190,160,60). Each minimap actor dot now has a 1 px dark edge so it separates from the gold tiles. Still apart from Vermilion (216,67,46) and from the bronze Orc/Dwarf wood tones.
3. Gold worker stand (atlas art only): while an atlas gold gatherer works (order Gather, resource 0, work > 0, no cargo) the drawn position eases (6 ticks, SmoothStep) to the mine door column, one cell south (`sx`, `min(y, sy - 1.05)`), so the pick swings on the dirt in front of the door against the dark door frame instead of the grey stone flank. Draw position only (`AshAndIronPresentation.UpdateEntity`); the logical cell is untouched. A Peasant drawn half behind a mine roof is the AI-319 occlusion silhouette, not a stuck fade (fade alpha only applies inside the mine for non-atlas art).
4. Delver hood: not done (needs a mask or art change; not a one-line tweak).
5. Occlusion silhouette (partly done): 0.35 alpha (was .55), a 1 texel pale (.97, .94, .82) outline, and the shader clears the stencil it draws on (`Pass Zero`) so overlapping silhouettes cannot stack. Result: in a normal Orc match (units east of the Hall, one Peon behind the roof) the wash is now unit-shaped and light. In the `?cshow=1` scene (three Grunts behind the roof) the roof is still washed over a roof-sized area at about .35 alpha, so a silhouette is still covering more than the unit shape there. The Orc atlas alpha is binary (checked), and `occl=0` removes the wash, so the cause is in the silhouette sprite or its transform, not in the Hall. Root cause NOT found; see next action.
6. Orc Great Hall: `GreatHallScale = .64` (was .71 shared) in `FirstMatchAtlasArt.BuildingSc`; other six Orc buildings stay .71. Human Hall unchanged. The TapPick fixture still uses `BuildingScale` for its generic tolerance.

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: `AI004_OPENING_FIXTURES_SUCCEEDED` printed (no new rule, no new key). Pins: 587 lines, 0 diff vs `.tmp/pins-current.txt`.
- Dev web builds `AI018_WEBGL_BUILD_SUCCEEDED` (ASH_DEV_BUILD=1), served from the worktree; `check-web --mobile ?art=atlas` PASS.
- Captures 412x915 (dpr 2): `unity/Logs/ai330-shots/` (`before-*` from the AI-328 build on port 4250, `after-*` from this branch). Script `unity/scripts/shot-ai330.mjs`.

## Weak spots

- The gold worker spot is a draw offset: the pick still overlaps the lower stone of the mine on tall frames; final judgement by the art director.
- Delver hood still reads Marigold-heavy.
