# AI-075 Placement UI (build menu, ghost, tap to place) with the AI-077 foundation controls

Owner: Game Coder (Opus). Branch `ai-004-first-unity-match`. Staging worktree `.tmp/ai075-unity-20261205` (from `ba084e8`, rebased onto `8395228`, `Library` copied from `.tmp/ai070-unity-20261205`). Unity 6000.6.5f1, Windows 10. Scope: `Runtime/` (new `FirstMatchPlacement.cs`, `FirstMatchRuntime.cs`, `FirstMatchHud.cs`, `AshAndIronPresentation.cs`) and an `// AI-075` fixture block. No Simulation, save-format or `MatchState` change.

## Behaviour

- **Enter.** With a worker (or a group with workers) selected, BARRACKS and FARM enter placement mode instead of building at a fixed cell. No worker selected: reject notice plus toast "Select a Peasant first, then tap BARRACKS." Refused while paused or after the outcome. The ghost starts at the ground under the centre of the land strip.
- **Ghost.** A translucent building sprite on a footprint disc at the cell, green when legal, red otherwise. Validity is `FirstMatchPlacement.Check` = `PlacementError` then the wood and stone check (`need_wood`, `need_stone`). A label next to the ghost (clamped between the bars, 14 px, wraps) shows the `PlacementNotice` text when invalid, or "BARRACKS site is clear. Tap again or CONFIRM." when valid. The top notice line says the same. Unexplored ground is one code (`unexplored`) whatever is on it (fixture: unexplored grass and rock give the same result), and hidden obstructions stay `blocked_site`, so the tint reveals nothing.
- **Mouse.** The ghost follows the pointer over open land (not over the HUD, not during a pan drag); a click confirms at the hovered cell. Escape or CANCEL aborts.
- **Touch.** A tap on a new cell moves the ghost; a second tap on the ghost cell, or CONFIRM, builds. Pan and pinch run exactly as before and never produce a world tap (`FirstMatchGesture`), so they can neither move nor confirm the ghost. Fixture `placement_pan_no_build` drives the gesture class and checks the call sites in source: `TryBuild` has one call site, in `ConfirmPlacement`, reached only from `PlacementTap` (clean tap) or the CONFIRM button.
- **Confirm.** `TryBuild(state, 0, worker, kind, x, y)` with the nearest selected worker (ties lower id); on "" the ghost ends, the worker walks, `Save()` runs. A rejection keeps placement open, shows the notice, toast and red marker, changes nothing.
- **Cancel.** CANCEL, Escape (before it clears the selection) and DESELECT end placement with no cost. Losing every selected worker or the match also ends it.
- **Limits lifted.** BARRACKS and FARM no longer check for an existing one, and the duplicated 90/45 and 70/20 costs are gone (costs come from `FirstMatchEconomy` through `FirstMatchPlacement`). TRAIN FOOTMAN uses the selected Ready Barracks, else the Ready Barracks with the shortest queue (ties lower id). The queue CANCEL (n) uses the selected Barracks with a queue, else the longest queue. With two Barracks the notice says which one queued.
- **Building selection (presentation only).** A tap on an own Barracks or Farm selects it (ring, panel with HP bar, `Building n%` or queue length). A building under the tap wins over a unit at least as far from the tap, so a builder standing on its foundation does not hide it. A finished building clears the unit selection; a foundation keeps the selected workers. DESELECT shows for a selected building too.
- **AI-077 controls.** Two or more workers selected: GOLD, WOOD, STONE call `IssueGroup("Gather")` once (`AI077_GROUP_GATHER` log), a group with Footmen sends only the workers. A selected foundation replaces TRAIN FOOTMAN and the queue CANCEL in the build row: RESUME (only when a worker is selected and `!HasBuilder`, calls `IssueGroup("Build")`) and CANCEL (calls `CancelFoundation`, notice with the refund). Notices: "FARM foundation 0%. Tap RESUME to send a worker, or CANCEL to refund."
- **Building HP** in the panel uses `FirstMatchTroops.BuildMaxHp` (Barracks 550, Farm 310).

## HUD space

No new row. The build row (index `BuildRow`) changes its contents: normal BARRACKS / FARM / TRAIN FOOTMAN / CANCEL (n); placement CONFIRM (slots 0-1, brass when valid, muted when not) / CANCEL (slots 2-3, danger tone); foundation selected: BARRACKS / FARM / RESUME / CANCEL. New `FirstMatchHud.Span(row, a, b)`. The fixture checks every one of those rects at 420x740, 412x915 with insets, 360x800 and 320x568: at least 48 dp, inside the safe area, no overlap, text at 10 px per character within the width.

## Fixture keys (appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

`placement_ghost_valid_invalid` (valid, terrain, outside, too close, unit, need wood and stone, unexplored grass equals unexplored rock, checks change nothing, ghost wiring), `placement_confirm_builds` (tap rules, worker pick, TryBuild result, cost once, foundation on the cell, build completes, reject changes nothing, source wiring, old buttons and limits gone), `placement_cancel_no_cost`, `placement_pan_no_build`, `two_barracks_train_selected`, `group_gather_hud`, `foundation_resume_cancel_hud`. One existing source assertion was updated: `deselect` now expects `(Has(...)||siteSel>0)&&Btn(rs[2],DeselectLabel` because DESELECT also shows for a selected building. `RuntimeSource()` now normalises CRLF.

## Checkpoint 1, 2026-12-05, rebased, green and frozen on 4189

- Commits (staging, rebased onto `8395228`): `51ac3a9` feature, `82ecc4a` building-wins-over-builder tap, `28c9f9d` HP bar. Build from `28c9f9d`.
- `RunOpeningEconomy` exit 0: 183 `=1` keys (176 with AI-081 plus 7), no `Fixture failed`, no `error CS`, `AI027_ORC_MILESTONES ... war_barracks_ready=258 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=` unchanged.
- `FirstMatchWebBuild.BuildWeb` exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6430924`. `Web.wasm.gz` SHA-256 `4efd423255923ad560bb8dd8580428dfa318f5ef0e6b4e2c67fb2e9e1e401638`, `Web.data.gz` `9c921ddfd8306c4209ccfe4fab413bba620a8d5976e656a26077ee3b580ff876`.
- Served `node scripts/serve-web.mjs 4189` from `.tmp/ai075-unity-20261205/unity`. `check-web --mobile`: Pixel 7 emulation PASS (21625 ms).
- Driver `.tmp/ai075-drive.mjs` (Playwright, real mouse, DPR 1, headless Chromium) at 420x740 and 412x915, 0 console errors. Both: WORKERS then WOOD then STONE (group gather, `AI077_GROUP_GATHER reason=ok units=3`), BARRACKS enters placement, a pan drag out and back gives no build (no `AI075_PLACE` line), the ghost next to the Town Hall is red with "Too close to another building." and a click there is rejected (`reason=too_close`, no cost), Escape cancels (`AI075_PLACE_CANCEL`), BARRACKS again then a click on a free cell places it (`reason=ok`), FARM then the CONFIRM button places it, STOP drops the builder, a tap on the foundation selects it (`AI075_SELECT site=16`), RESUME (`AI077_RESUME reason=ok`), CANCEL (`AI077_CANCEL reason=ok`), FARM then CANCEL aborts. Screenshots and `drive.json` in `unity/Logs/ai075/` (both viewports; the 412x915 run was repeated alone in `unity/Logs/ai075-412/` after the Town Hall tap position was corrected in the driver).
- Not covered: real touch on a device (the touch branch uses the same `TryWorldTap` path and gesture classifier; covered by fixtures and source checks only), the "second tap confirms" path with a finger (the mouse click confirms at the hovered cell), Pixel 3 insets.

## Not done: ARCHERY RANGE (AI-081 scope addition)

Skipped. The build row has four slots and no free one: a fifth button narrows TRAIN FOOTMAN, which is already tight at 412x915, and a placed Range has no sprite, no unit view (`Contains("Barracks")` sizing) and no train button until the Runtime follow-up in `ai-081-pikeman-archer.md` ships. The rules side is ready: `FirstMatchPlacement.Check` and `TryBuild` take any kind the simulation accepts; adding the option is a button, a label and cost lookups (`WoodCost`/`StoneCost` currently know Barracks and Farm only), best done in that follow-up card together with the views.

## Observation for the Architect (not changed)

In the browser, three workers on group WOOD for about 14 s of play then STONE for about 14 s reached WOOD 1035 and STONE 570 at tick 1341 in a first run (WOOD 475, STONE 445 at tick 645 in the final run). Single-worker `first_wood=54` is unchanged, but the group rate looks far above the single-worker rate. `AI077_GROUP_GATHER` is the AI-077 Simulation path; worth a rate check against the Phaser gather time before the 1601 raid balance is relied on.

## Playtester script (4189)

1. Open `http://127.0.0.1:4189/`, tap NEW. Tap WORKERS, then WOOD; after about 15 s tap STONE and wait about 15 s (the opening bank cannot pay 90 wood and 45 stone).
2. Tap BARRACKS (workers stay selected). The row becomes CONFIRM / CANCEL. A green ghost shows with "site is clear".
3. Drag the land (touch or mouse): the map pans, nothing is built, the ghost stays. Pinch: zoom, nothing built.
4. Move the ghost beside the Town Hall: red ghost, "Too close to another building.", CONFIRM muted. Tap or click it: rejected, no wood spent.
5. Move to open grass, tap once (ghost moves), tap again on it (or CONFIRM): foundation appears, one worker walks there, wood and stone drop by 90 and 45.
6. Tap FARM, then CANCEL (or Escape): nothing spent. Place a Farm, then tap STOP: the builder leaves. Tap the Farm: RESUME and CANCEL appear in the build row. RESUME sends a worker, no second charge. CANCEL refunds the unbuilt share.
7. With two finished Barracks: tap one, TRAIN FOOTMAN queues there; deselect and tap TRAIN FOOTMAN: the shorter queue gets it.
8. Check at 420x740 and 412x915: every button 48 dp, no clipped text.

Next action: Playtester replay on 4189 with the script above.
