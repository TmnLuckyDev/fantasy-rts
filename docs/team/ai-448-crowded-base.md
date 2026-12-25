# AI-448 A crowded base stays readable

## Checkpoint 2026-12-25 (Game Coder)

**Status: In Progress.** Code is committed and the fixtures are green. The pictures of the final code have not been taken.

Branch `c/ai-448-crowded-base`: `4cd1fed2` (first pass), `a367d217` (contact rule). Presentation only.

### What the player gets (painted art; `?art=classic` unchanged)

- A building fades only for own soldiers with a visible enemy within 2 cells, or because it mostly hides another building or the placement ghost. Walls never fade. The Headquarters never fades for another building. Two buildings whose drawings overlap are never both see-through. Alpha is .5 (was .4).
- Every unit behind a building, tree or rock has an outline in its seat colour (fill .3, was .13; no halo outside the shape).
- A selecting tap on an outlined unit's painted pixels selects it. Armed orders keep AI-392.
- Reduced motion: the fade snaps.

### Changed files

`unity/Assets/AshAndIron/`: `Runtime/` FirstMatchRoofFade, FirstMatchMotion, FirstMatchAtlasArt, FirstMatchEnvArt, FirstMatchRuntime.HudPolish, FirstMatchRuntime, AshAndIronPresentation, FirstMatchOrcShowcase (dev `?base448=1|100`, `?crowd448=0` shows the old look); `Art/Wave2/Human/Resources/OcclusionSilhouette.shader`; `Editor/` FirstMatchFixtureVerifier.CrowdedBase (new), .HudPolish, .cs.

### Tests

- `RunOpeningEconomy` on the content of `a367d217`: exit 0, `crowded_base=1`, `hud_polish=1`, `melee_pileup=1`; 795 pins, no changes (baseline c8a1838f; not run against feb168d0 with 801).
- HudPolish expectations changed on purpose: a hidden unit now wins a tap on its outline; at least 6 of the 9 retest Hall taps must still select the Hall.
- Cost, editor, 129 units and 8 buildings: frame 3.95/3.77 ms before, 4.13/3.86 ms after; roof pass about .02 ms, heap growth 0 per 1000 passes; see-through buildings 5 before, 2 after.
- Browser rAF (first pass `4cd1fed2`, headless, shared machine, noisy): 89/89 ms before, 102/93 ms after. Not repeated on `a367d217`.
- Development Web build of `a367d217`: `AI018_WEBGL_BUILD_SUCCEEDED`, `unity/Builds/Web/Build/Web.wasm` SHA-256 `ba6973fd566a9594cb1592e396ab62f8177a1b035d493fc62ce87b5f8523a4f0`.

### Open issues

- The pictures in `.tmp-lab/ai448/shots/` are of `4cd1fed2`, NOT the final code. Its "after" still showed the Town Hall and several buildings see-through, which led to `a367d217`. The 360x640 ones are the lobby (the script missed PLAY; `shot.mjs` now clicks 180,356).
- Whether the final look is better is not verified by eye.
- In the first-pass pictures, outlines over farms look like coloured patches; judge this again.
- Not checked: online seats in a browser, a phone, outline readability for all five races.
- The coordinator's extra scene (crowded Orc computer base) is not done.

### Exact next action

Serve the existing build (`node unity/scripts/serve-web.mjs 4291` in this worktree), run `.tmp-lab/ai448/shot.mjs http://127.0.0.1:4291/ <new out dir>`, and add the Orc computer base: copy `.tmp/ai-443-shots/base360b.mjs` into `.tmp-lab/ai448/` (it loads `.tmp/ai-445-shots/state.json`, needs AI_URL) and shoot it before (`crowd448=0`) and after; then judge the pictures.
