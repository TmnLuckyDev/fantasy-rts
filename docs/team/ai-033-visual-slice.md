# AI-033 First visual slice

Owner: Game Coder. Branch `ai-004-first-unity-match`, base `846a35c`. Staging worktree `.tmp/ai033-unity-20261204`. Unity 6000.6.5f1.

## Checkpoint 2026-12-04 (usage limit reached, handed back before any code)

- Status: In Progress. Analysis and baseline capture are done. No source code has been changed.
- Done:
  - Read the brief, AI-026 section 10, AI-040, AI-036 and both Runtime files.
  - Created the worktree `.tmp/ai033-unity-20261204` at `846a35c` (detached) and copied `Library` into it from `.tmp/ai036-unity-20261204/unity/Library` (robocopy, exit 1 = copied OK). The worktree has no source edits and no build.
  - Captured "before" screenshots from the frozen 4181 build: `unity/Logs/ai033/before-420x740.png` and `before-412x915.png`. Scripts (not committed, in `.tmp/`): `.tmp/ai033-capture.mjs <origin> <tag>` and `.tmp/ai033-lum.mjs <png...>`.
  - Baseline meadow mean luminance (green-dominant pixels, x 180-380, play rows only): 166.4 at 420x740 and 166.5 at 412x915. Target 125-145, so the tint needs about x0.80.
- Not done: every scope item (1 meadow, 2 HUD, 3 safe area, 4 ray-miss notice, 5 selection panel clip), fixtures, Web build, freeze on 4182, after screenshots, wasm SHA-256.
- Uncommitted files: none of mine. Only this doc is committed. The shared checkout still has someone else's `src/client/sprites.ts` and `ReferenceArt` PNG changes; leave them alone.
- Frozen port: none. Ports 4178-4181 are in use by earlier candidates and must not be touched. 4182 is free.
- Checks run: none beyond the two baseline captures above.

## Plan for the next session (all in the worktree)

1. Meadow: in `AshAndIronPresentation.BuildWorld` change the `meadow ground` tint from `(.58,.72,.50)` to about `(.47,.575,.41)` (x0.80, slightly less saturated). Build, measure with `.tmp/ai033-lum.mjs`, adjust until 125-145 with units, paths and rock still separated.
2. New pure file `Runtime/FirstMatchHud.cs` with `Compute(screenW, screenH, safeAreaPx)` returning layout rects in layout units: scale = min(w/420, h/740), insets from `Screen.safeArea` divided by scale, top bar `104 + insetT`, bottom panel `92 + 3*ControlHeight + insetB`, title, four resource cells, notice, selection, minimap, three button rows with explicit `Rect`s, a toast rect, and `IsHud(pixel)`. Replace `ControlH`, `PanelH`, `IsHud` and `HudScale` in `FirstMatchRuntime.cs` with it, and draw buttons with `GUI.Button(rect)` instead of `GUILayout`.
3. HUD text at least 14 px everywhere: title 16 bold, resource label and value 14 bold on two lines, notice 14 (room for 3 lines), buttons 14 bold with 2 px padding, minimap label "MAP" 14.
4. Rows: row 1 = GOLD WOOD STONE MOVE ATTACK STOP (weights 1,1,1,1,1.2,1, STOP in a danger tone); row 2 = BARRACKS FARM TRAIN FOOTMAN CANCEL (weights 1.4,1,1.9,1.4); row 3 = PAUSE/RESUME SAVE NEW in a muted style. Every button at least 48 dp high and at least 48 wide.
5. Selection panel: line 1 `NAME  HP x / y`, line 2 order plus carry, HP bar below at rect y+47. Use `TextClipping.Clip` and no word wrap so nothing reaches the bar.
6. Ray miss: split `static bool GroundHit(Ray, out RaycastHit)`; on a miss call `Reject("Outside the map. Tap the land.", ...)` with no world marker, log `AI023_REJECT`, and show a toast pill above the bottom panel for about 1.2 s (unscaled time).
7. Fixtures in `Editor/FirstMatchFixtureVerifier.cs`, called from `RunOpeningEconomy`, keys appended to the marker: `hud_safe_area` (insets 48 top / 34 bottom at 412x915 and none at 420x740: everything inside the safe rect, no overlap, all targets at least 48 dp, `IsHud` matches the rects), `hud_text_14` (all font sizes at least 14), `selection_no_clip` (line 2 bottom at or above the bar, bar inside the panel), `ray_miss_notice` (a ray off the map misses, a ray at the map centre hits a box collider, toast shows then expires). All earlier keys must stay green.
8. Build: `FirstMatchFixtureVerifier.RunOpeningEconomy`, then `FirstMatchWebBuild.BuildWeb` in the worktree after committing; serve with `node unity/scripts/serve-web.mjs 4182` from the worktree `unity/`; run `check-web.mjs`; capture after screenshots with `node .tmp/ai033-capture.mjs http://127.0.0.1:4182/ after` at both sizes; record wasm SHA-256 of `Build/Web.wasm.gz`.

## Known limits to report

- At 420x740 the default Unity WebGL page template shifts the canvas up about 19 px, so the wordmark top is cropped by the page, not by the HUD. This is the template (AI-026 item 6), not fixable from Runtime. The wordmark is not cropped at 412x915.
- Web `Screen.safeArea` is the full screen, so real insets can only be checked by the fixture until an Android build is run.

## Exact next action

Open `.tmp/ai033-unity-20261204`, implement steps 1-7 above, run the fixtures to the marker, commit, then build and freeze on 4182.

## Checkpoint 2026-12-04 (implementation done, fixtures green)

- Status: In Progress. Steps 1-7 are implemented in worktree commit `70606cf` (rebased onto `2111d01`; not yet on the branch checkout). Tint is a first guess and still needs measuring.
- Files: new `Runtime/FirstMatchHud.cs` (pure `HudLayout`, `FirstMatchHud.Compute`, `HudToast`); `Runtime/FirstMatchRuntime.cs` (layout, explicit-rect buttons, 14 px styles, STOP in row 1, system row muted, selection lines, `GroundHit`, miss toast); `Runtime/AshAndIronPresentation.cs` (meadow tint `(.47,.575,.41)`); `Editor/FirstMatchFixtureVerifier.cs` (`VerifyHudSafeArea`, `VerifyHudText14`, `VerifySelectionNoClip`, `VerifyRayMissNotice`).
- Fixtures: `AI004_OPENING_FIXTURES_SUCCEEDED` printed with every earlier key plus `hud_safe_area=1 hud_text_14=1 selection_no_clip=1 ray_miss_notice=1`, `Exiting batchmode successfully`. Log `.tmp/ai033-unity-20261204/unity/Logs/ai033-fixtures.log`. Note: launch Unity with `Start-Process -Wait`; a bare `&` returns immediately.
- Next: Web build from `70606cf`, measure meadow luminance, adjust tint if outside 125-145 (rebuild), then freeze on 4182.

## Checkpoint 2026-12-04 (frozen candidate on 4182)

- Status: Done for the Coder; awaiting Art Director G1-G5 / HUD / terrain recheck and Playtester replay.
- Source: worktree commit `dde8e39501d6dab5895c25ad9ce9834b67826332` (based on `69df1bd`, contains AI-064 and AI-027), cherry-picked onto `ai-004-first-unity-match`. Worktree `.tmp/ai033-unity-20261204` is clean apart from build churn.
- Fixtures: `AI004_OPENING_FIXTURES_SUCCEEDED` with 77 keys (72 earlier incl. AI-064/AI-027, plus `hud_safe_area hud_text_14 selection_no_clip ray_miss_notice terminal_no_resume`), Unity 6000.6.5f1 batch, `Logs/ai033-fixtures5.log`.
- Build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6411694`. Frozen at `.tmp/ai033-unity-20261204/unity/Builds/Web`, served by `node scripts/serve-web.mjs 4182` from that `unity/`. Do not rebuild over it. `Web.wasm.gz` SHA-256 `34d6543c79d469231b415c0b5cddf10f5c0416297fe5c75432182ad0bfc8f57e`; `Web.data.gz` `82202d90546d03c3ec0c470993f2a4802b1b8f845c453d6ee694727847e2f14f`. `check-web.mjs --mobile`: PASS.
- Meadow luminance (green-dominant pixels, `.tmp/ai033-lum.mjs`): before 166.4 (420x740) / 166.5 (412x915) on 4181; after 138.8 / 138.9 on 4182. Target 125-145 met. Tint is `(.44,.54,.385)`. Min-max of the sampled grass is 50-188. Screenshots: `unity/Logs/ai033/{before,after}-{420x740,412x915}.png`.
- Changes the player sees: all HUD text at 14 px or more; resources two-line with icon and label; STOP (red) in the orders row; PAUSE/SAVE/NEW in a muted row below; selection panel shows `NAME  HP x / y` and order on two lines above the HP bar (no clip); a tap outside the map shows a red toast "Outside the map. Tap the land." for 1.2 s plus the top notice and an `AI023_REJECT` log; HUD layout follows `Screen.safeArea`; a reloaded or finished match shows its outcome and NEW only; HUD population limit now calls `FirstMatchSimulation.PopulationLimit`.
- Not verified in a running build: real safe-area insets (Web reports the full screen; fixture covers the geometry), the terminal NEW-only screen (fixture only; not replayed in the browser), the toast in browser (fixture only). At 420x740 the page template still crops the top of the HUD by about 19 px (AI-026 item 6).
- Next action: Playtester replays 4182 at 420x740 and 412x915 (including Defeat then reload, and tapping the dark void outside the map); Art Director rechecks the HUD and terrain rows.

Addendum: AI-029 (`1b9871e`) landed while 4182 was being frozen, so the frozen 4182 build (`dde8e39`, base `69df1bd`) does not contain AI-029. The merged branch commit `9fdc0a4` (AI-033 on top of AI-029) was run through `RunOpeningEconomy` in the worktree: exit 0, all keys including AI-029's and the five AI-033 keys (`Logs/ai033-fixtures-merged.log`). No Web build of `9fdc0a4` exists; build one before the next playtest of the combined branch.
