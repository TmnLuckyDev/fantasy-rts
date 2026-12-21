# AI-265 · Unity graphic overhaul

Status: In Progress. Owner: Codex Game Coder with art direction and review. Current base: `9b19881` (AI-250a/b, AI-253a and the inbox archive), branch `codex/ai-265-graphic-overhaul`.

The audit uses [AI-040](ai-040-wc3-style-baseline.md) for scores and originality criteria, [AI-197](ai-197-art-review-m13.md) for ranked unit and HUD fixes, [AI-177](ai-177-landmark-polish.md) for landmarks, and [AI-182](ai-182-lobby-and-build-panel-art.md) for Ash & Iron framing.

## Baseline and evidence

Milestone 21, `e99349b`, Unity 6000.6.5f1 WebGL on Windows. The live preview on 4220 serves `.tmp/playtest21-20261217/Builds/Web/`. Its served compressed WASM SHA-256 matches the frozen file, `27c27e8d5fd8db210adb1d1c894f592dd75f195bc6485b9d9fb9d40c2721d8a6`. The four files under `Build/` total 7,991,633 bytes (7.62 MiB). This is an older player than the branch base.

Fresh Playwright Chromium Pixel 7 touch contexts used 412 × 915 portrait and 915 × 412 landscape CSS viewports (2.625 device pixel ratio). The JPGs, capture drivers and JSON logs live in ignored `.tmp/ai-265/`. The scripts reuse `.tmp/ai149-lib.mjs`.

| Scenario | Portrait | Landscape |
| --- | --- | --- |
| First Land | `412x915-firstland-start.jpg` | `915x412-firstland-start.jpg` |
| Ashford Classic | `412x915-ashford-start.jpg` | `915x412-ashford-start.jpg` |
| Fight | `412x915-fight.jpg` | `915x412-fight.jpg` |
| Aldren selected | `412x915-hero.jpg` | `915x412-hero.jpg` |

First Land and Ashford start through the normal lobby. The save records the chosen map ID. The fight uses the build's D20 dense passage fixture and freezes the strike effect at `fxtick=2`. It establishes that contact sparks and hit flashes are visible at default zoom. It cannot establish the timing of the effects during a normal match. Aldren was seeded at (7,17) in the disposable browser's own First Land save, reloaded through Resume and selected by touch. This checks the production model, selection ring and command card. The displayed HP is a seeded value. Recruitment, other hero types and mirrors remain unverified.

## Visual scores

Scale 0–5, judged at default gameplay zoom. Portrait and landscape share the asset set. The five rows group the seven AI-040 scores. Separate sub-scores preserve the earlier comparison.

| Pillar | AI-040 | Portrait | Landscape | Visible evidence |
| --- | --- | --- | --- | --- |
| Terrain | 2 | 2 | 2 | Meadow has small detail and tonal variation, with repeating squares and hard stepped fog. Ashford dirt reads against grass, with a lightly blended but stepped boundary. The landscape camera exposes a large black strip outside the map. Roads, water and cliff tops need a crossing capture. |
| Units and heroes | Proportions 3, team colour 3 | 4, 4 | 4, 4 | Worker pick and soldier shield read distinctly. Aldren's height, crown and upright sword stand out in portrait. Blue shields and red armour form large ownership blocks in the melee sample. Both scores cover the sampled kinds only. Grayscale and the AI-197 issue kinds need separate retests. |
| Buildings and props | Materials 3, doodads 3 | 3, 4 | 3, 4 | Hall stone, metal and timber separate cleanly, with stronger gradation on boulders and foliage. The large mine mouth, rails, gold seams and tree trunks hold up at gameplay zoom. Repeated cliff rocks still flatten the boundary. |
| Feedback and FX | 1 | 3 | 3 | The selection ring reads clearly in portrait. Melee contacts have white flashes, gold sparks, HP bars and an under-attack notice. The clustered flashes and HP bars compete where units overlap. Projectiles, orders, spells, construction and deaths were outside the sampled frames. |
| HUD framing | 2 | 3 | 3 | Ivory labels, consistent dark panels and bronze trim are legible at the sampled sizes. The lower command card still feels flat beside the detailed landmarks. The portrait uses a rectangular sprite area. The Warden card fits in both orientations. In landscape the name, health and stats are tightly stacked while the card stretches across a large empty span. The 14 sp, 48 dp and safe-area gates remain open. |

## Remaining slices

1. **Terrain.** Keep first priority on soft fog and readable walkable ground. Use First Land and an Ashford crossing at the same camera. Compare grass, dirt and road values and cliff boundaries using AI-040's luminance targets. Check the actual map perimeter for off-map fill.
2. **Units and heroes.** Use the AI-197 ranked requests 1–3 and the hero portion of 5. Compare Crossbowman against Archer, Nera and Vesha at default zoom, Aldren against Knight, and stronger ownership patches on Axe Thrower, Ogre, Siege and Warship. Compare both colours and grayscale.
3. **Buildings and props.** Retain the mine, tree and rock landmarks from AI-177. Give Stables and Settlement distinct profile features, check all five races and test shore buildings against real water.
4. **Feedback and FX.** Retest selections and command destinations, then melee, ranged, spells, construction and deaths in a small live fight. Keep contact effects short and reduce overlap with health bars.
5. **HUD frame.** Extend the existing bronze and dark-material palette into the hero portrait and command groups. Apply AI-197 request 4 and verify minimum text size, hit targets and safe areas.

Use the same branch for each slice. Keep presentation code in Runtime and new original assets under AshAndIron. Check the fixture pins and declare any presentation or text diffs. For each implementation slice, serve the candidate on 4243 and verify `check-web.mjs --mobile`, record build size against the 20% limit and compare same-machine frame times, save before/after captures, and update the scores. Keep the report and outbox in Git and captures in the evidence directory.

## Audit checkpoint

Changed files: this report and the branch outbox. The milestone 21 checkpoint records its mobile startup pass. No fresh Unity fixture or Web build was run by this audit. Browser frame interval sampling overlapped active machine workloads and serves as a diagnostic only. The first map sampling attempt timed out after captures. The D20 browser frame interval median was 600 ms portrait and 550 ms landscape under concurrent load. A quiet, serial baseline is still required. Last measured secondary quota was 89%.

## Terrain checkpoint · 2026-12-19

The terrain slice generates one original painted canvas per battlefield. Broad washes and small brush marks distinguish meadow, worn earth, road, shallows, timber and slate. First Land paint follows the pathing grid and the worn track runs through the pass. The perimeter fades into the camera fill. Landmark imports are excluded from the commit.

The fog texture uses a 3 × 3 mask per tile and feathers inside the brighter cell. Undiscovered texels stay opaque. Fog and ground share the same plane. A view with null visibility shows the battlefield and landmarks. Source and live capture reviews covered fog boundaries and landmark separation.

The performance reference for this slice is the frozen M22 player, built from `dba4acb` with Quantum. Its four compressed player files total 14,976,781 bytes. The earlier 7.7 MB target preceded Quantum. The M22 First Land sample at 412 × 915 measured 66.7 ms median and 83.3 ms p95 over 48 Chromium frame intervals at device scale factor 1. Evidence is in `.tmp/ai-265/codex/m22-firstland-412x915-*`. Capture and test scripts stay in the evidence directory.

Unity 6000.6.5f1 on Windows. SDK bootstrap completed with the explicit Quantum 3.1.0 package and forced code generation. The branch rebased onto `1b4f3de` without conflicts. The Windows batch opening fixture passed at terrain commit `13808fa` with all 571 pins matching `.tmp/pins-current.txt`. The updated fixture also reports `online_lobby=1`. See `unity/Logs/ai265-terrain-fixture.log` and `.tmp/ai-265/codex/terrain-gate.out`. `HYGIENE_OK files=1464` passed. The WebGL build succeeded and `check-web.mjs --mobile` passed on port 4243 with the saved match at tick 40. The newer upstream commit `9b19881` changes the inbox and archive only, so the recorded build and fixture cover the same Unity source.

The Ashford before capture now uses a fresh save with a Scout at (39, 8), restored through the lobby. Touch panning placed the camera at (44.0, 9.23) as measured from the minimap dot. The visible bridge, road, shallows and cliff anchor the comparison. Image and camera log are under `.tmp/ai-265/codex/m22-crossing-412x915-*`.

| 412 ? 915 capture | M22 median / p95 | Terrain median / p95 |
| --- | ---: | ---: |
| First Land opening | 66.6 / 66.8 ms | 33.4 / 50.1 ms |
| Ashford Crossing at (44.0, 9.23) | 66.7 / 83.3 ms | 33.3 / 49.9 ms |

The four compressed WebGL player files total 14,988,127 bytes, up 11,346 bytes (0.08%) from the Quantum-enabled M22 build. The timing uses Pixel 7 Chromium emulation on the same Windows machine. A physical phone was outside this gate.

The terrain pillar moves from **2/5 to 3/5**. The warm road, olive ground, blue channel and dark rock read separately, and the camera background blends with unexplored ground. Soft fog still follows the underlying cell outline. Narrow revealed tips can look soft, particularly by the bridge. Landmark and unit silhouettes remain legible. The other pillar scores carry forward. The matched captures are `m22-firstland-412x915-match.png`, `terrain-firstland-412x915-match.png`, `m22-crossing-412x915-bridge.png` and `terrain-crossing-412x915-bridge.png` under `.tmp/ai-265/codex/`. Startup evidence is `.tmp/ai-265/codex/mobile/mobile-startup.json`.

Terrain is pushed at `ffd84bd`. The detached AI-265 integration worktree merged that commit into the then-published integration tip. Its Win64 fixture completed successfully on the 571-pin baseline. While it ran, the shared remote advanced to `00cb10a`, with AI-264 and AI-246 and a 572-pin baseline. The terrain merge has yet to be verified against that newer tip or pushed to the shared branch. See `unity/Logs/ai265-terrain-integration-fixture.log` in the detached AI-265 integration worktree.

## Units and heroes checkpoint ? 2026-12-19

Status is In Progress. Owner is Codex Game Coder with art direction from the art agent. Dependency is the passing terrain player at `ffd84bd`. The unit slice redraws the Crossbowman's crossbow and mail, separates the two Pathfinder silhouettes with asymmetric capes and a taller Emberbow quiver, and gives Axe Thrower, Ogre, Siege Engine and Warship stronger seat-driven colour and luminance. The original Knight and Aldren contrast comes from Aldren's tall banner and the Knight's plain profile.

The Unity 6000.6.5f1 Windows batch opening fixture using the WebGL target exited 0, with all 571 pins matching. See `unity/Logs/ai265-units-fixture.log`. Before captures at 412 ? 915 in `.tmp/ai-265/codex/units-before-{roles,owners}-412x915-*` show a role lineup and same-kind ownership pairs in colour and grayscale. These are isolated save-seeded scenes. Unit WebGL build was active at the quota cutoff, and its status is in `unity/Logs/ai265-units-web.log`. The mobile smoke, after captures, frame and size comparison, visual scores and integration remain pending. The build remains local. The performance baseline is the frozen terrain player, which measures 14,988,127 bytes and 33.4/50.1 ms median/p95 at the First Land opening.

The other Codex session recorded the shared primary window at 90% in `00cb10a`. The AI-265 coordinator paused further gates here. Building, FX and HUD drafts are in `.tmp/ai-265/codex/`, with their own runtime and visual gates pending. AI-273, AI-275 and AI-269 await the merged HUD slice.

Exact next action: from the detached `.tmp/codex-ai-265-integration` worktree, merge the latest published `origin/codex/integration-20261219` into the existing local terrain merge and run the opening fixture. Compare the 571 original pins plus the exact published AI-264 addition before pushing the integration tip. Then check the units build marker and run the mobile and visual gates on port 4243.

## Units and heroes verification · 2026-12-19

The Unity 6000.6.5f1 Windows WebGL build completed. The Pixel 7 Chromium startup check passed on port 4243. The four compressed files total 15,004,824 bytes, 0.11% above the frozen terrain player and 0.19% above the Quantum-enabled M22 baseline. The opening fixture at `b58eb37` matched all 571 pins. Evidence is in `unity/Logs/ai265-units-web-resume-host.log`, `unity/Logs/ai265-units-fixture.log` and `.tmp/ai-265/codex/mobile-units-after/mobile-startup.json`.

The matched 412 × 915 images are `.tmp/ai-265/codex/units-{before,after}-{roles,owners}-412x915-{lineup,gray}.png`. The candidate also has the Ashford approach in `units-after-owners-water-412x915-{lineup,gray}.png`. Art review rates role and ownership readability 4/5 in the sampled lineups. The Ogre, Siege Engine and Warship now separate by both hue and lightness. Aldren and the Knight keep distinct profiles. The two cloaked Pathfinders still have similar torso outlines, and the Crossbowman's weapon detail is small at this zoom. Crowded motion and overlapping selection effects remain for the FX slice. These are isolated save-seeded lineups.

The startup run's First Land frame interval was 50.0 ms median and 50.1 ms p95 with the integration fixture running. The same-machine serial First Land comparison measured 33.4 ms median and 50.1 ms p95 on both players. See `.tmp/ai-265/codex/units-paired-{terrain,candidate}-firstland-412x915-metric.json`. The terrain merge also passed all 572 combined pins at `22aab69` and was pushed at `852f9f0`. Exact next action: merge the units slice into the integration tip and run its fixture against the same 572 pins.

## Buildings and landmarks ? 2026-12-19

The shared structure renderer adds a cached contact shadow aligned to each billboard's base. The Stables roof has two vent silhouettes. The original mine and quarry sprites are scaled up slightly. Map objects and resources retain their existing footprints. Changed files are `AshAndIronPresentation.cs`, `FirstMatchKindArt.cs` and `FirstMatchStructureArt.cs` with its Unity metadata. The building-only Runtime was built from `e0bdd7a`.

Unity 6000.6.5f1 Windows WebGL opening fixture passed all 571 pins. `HYGIENE_OK files=1467` and the WebGL build passed. `check-web --mobile` passed in Pixel 7 Chromium on 4243. The four compressed player files total 15,006,177 bytes, 0.01% above the unit player. Paired First Land timing was 33.3/50.0 ms median/p95 before and 33.4/50.0 ms after. Ashford shore timing was 33.4/50.1 ms before and 33.4/50.0 ms after.

Matched 412 ? 915 evidence is under `.tmp/ai-265/codex/` in `units-paired-candidate-buildings-412x915-lineup.png`, `buildings-after-buildings-412x915-lineup.png`, `buildings-before-shore-412x915-lineup.png` and `buildings-after-shore-412x915-lineup.png`. The hall lineup shows Human, Orc, Dwarf, Elf and Undead structures. Ashford uses a seeded Harbor and War Port beside the bridge. The mine mouth is clearer and leaves the nearby worker visible. Land shadows are subtle and the blue dock shadow reads more strongly. The Stables vents are small at gameplay zoom, so the materials and landmarks scores remain 3/5 and 4/5. These pictures cover the featured structures and approaches in isolated saves. The mobile result is `mobile-buildings-after/mobile-startup.json`.

Exact next action: merge this slice into the current integration tip with AI-240 and rerun the integration fixture against the published baseline. Capture the building-only player for the FX comparison.

## Feedback and FX checkpoint · 2026-12-20

AI-265 remains In Progress. Codex Game Coder owns the slice with art review. The Runtime changes are in `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs` and `FirstMatchRuntime.cs`. Distinct ground glyphs show acknowledged actions, an amber track shows construction progress, and a single contact burst represents concurrent hits on the same actor. The reviewed cast glyph needs a crowding check at gameplay zoom.

Unity 6000.6.5f1 Windows WebGL opening fixture passed with all 571 pins unchanged. `HYGIENE_OK files=1467` passed. Logs are `unity/Logs/ai265-effects-fixture.log` and `unity/Logs/ai265-effects-web.log`. The building-only driver succeeded at 412 x 915 in Pixel 7 Chromium with CDP touch. Evidence is `.tmp/ai-265/codex/fx-draft/fx-before-final-*`. The candidate capture, size, timing and feedback score are pending. The building and landmark integration passed all 572 combined pins at `102270a` and was published at `436e1b3`.

Exact next action: after the WebGL success marker, run `.tmp/ai-265/codex/run-effects-visual.ps1` with the candidate commit and inspect the paired FX captures.

## Feedback and FX verification · 2026-12-20

The candidate at `1e33bb1` passed the Unity 6000.6.5f1 Windows WebGL build and Pixel 7 startup check on 4243. The four compressed player files total 15,008,758 bytes, up 2,581 bytes (0.017%) from the frozen building player. Paired First Land median/p95 frame intervals were 33.4/50.0 ms before and 33.4/50.1 ms after. Evidence is in `.tmp/ai-265/codex/effects-paired-{before,after}-firstland-412x915-metric.json` and `mobile-effects-paired-after/mobile-startup.json`.

The matched 412 x 915 captures and live recordings in `.tmp/ai-265/codex/fx-draft/fx-{before,after}-final-*` cover selection, movement, rejection, construction, cast, targeted attack and a kill. Both builds logged the same action outcomes. Feedback scores **3/5**. Move and attack read as different shapes. The cyan cast cue overlaps the selection ring at the caster's feet, while the hero outline and health remain clear. The worker can overlap the construction progress track from this angle. The fight was staged through a disposable local save. The Win64 FX integration fixture at `c5170f2` exited 0 with all 572 pins unchanged. The sampled contact sheets retain visible team ownership and health bars during the small encounter. The samples do not cover a dense battle or establish the worst overlap of short flashes. Exact next action: merge this branch into the published integration tip and compare its fixture pins, then verify the HUD slice.

## HUD frame checkpoint · 2026-12-20

AI-265 remains In Progress. Codex Game Coder owns the HUD slice with art review. `FirstMatchRuntime.cs` gives the battle frame a bronze edge and slate fill, puts a circular frame around portraits, groups adjacent command buttons, and uses one bright text colour for enabled command labels. `FirstMatchHud.cs` gives the selection name 4 CSS px of padding and uses the HUD's internal margin for the extra height. The first fixture caught an overflow at 320 x 568 with a bottom safe inset. The corrected Unity 6000.6.5f1 Windows WebGL opening fixture passed with 571 unchanged pins. See `unity/Logs/ai265-hud-retry-fixture.log`.

The WebGL and mobile visual gate remains in progress. The frozen FX player is the baseline. Exact next action: complete the paired 412 x 915 hero and mixed group captures, check the narrow and landscape samples, and run the integration fixture against the published baseline.

## HUD visual checkpoint · 2026-12-20

The first HUD candidate at `871f420` built with Unity 6000.6.5f1 on Windows and passed the Pixel 7 Chromium startup check on 4243. Its runtime is identical at rebased checkpoint `9703fce`. The WebGL player is 15,008,882 compressed bytes (+124 bytes versus FX). First Land measured 33.4/50.1 ms median/p95, matching the prior frozen FX sample. The matched hero and mixed group captures are `hud-{before,after}-hero-412x915-selected.png` and `hud-{before,after}-mixed-412x915-group.png` under `.tmp/ai-265/codex/`. The group count and both selection rings are visible. Art review keeps the HUD at 3/5. Hero and command text fit the sampled layouts. The portrait is omitted at 320 x 740 to reserve room for selection text.

The 320 x 740 and 915 x 412 captures exposed pre-existing clipping in resource headings. `FirstMatchHud.cs` now sizes the resource column cap in screen units. `FirstMatchRuntime.cs` sizes each text row to the configured font, yields the icon column when needed and wraps a population value if the column is too narrow. The corrected HUD is still In Progress. Exact next action: finish the post-rebase SDK bootstrap and 572-pin opening fixture, then inspect the corrected 320 x 740 and 915 x 412 WebGL captures and publish the verified integration.

## HUD mobile gate ? 2026-12-21

- HUD gate passed at the code from 5f93674, based on d22f434. Dependencies are AI-250a/b and the published runtime. Windows Unity 6000.6.5f1 Standalone passed all 575 upstream pins and the HUD safe-area, text and touch-target fixtures. Evidence: unity/Logs/ai265-hud-user-stop-fixture-retry.log.
- Windows WebGL exited 0 with AI018_WEBGL_BUILD_SUCCEEDED. The Unity editor style catalog logged an EndOfStreamException during import. The built player passed Pixel 7 Chromium startup on 4243 in 13,668 ms. Evidence: unity/Logs/ai265-hud-20261221-webgl-gate.log and .tmp/ai-265/codex/mobile-hud-gate-20261221/mobile-startup.json.
- At 412 x 915, the selected hero, mixed group and resource HUD fit. At 320 x 740, the resource HUD intentionally uses WOO and STO and all sampled values fit. At 915 x 412, the underlying layout renders full resource labels. The upstream Web template requests portrait on coarse-pointer screens under 500 px high. The landscape capture hides only that overlay in the disposable browser test. The shipping template and its portrait requirement are preserved.
- Evidence: .tmp/ai-265/codex/hud-gate-20261221-* captures and metrics. The short frame samples on this host varied across runs and do not establish a performance delta.
- Exact next action. Integrate the HUD slice and run the combined fixture using the d22f434 pins, plus any declared rule-export changes from AI-282.
