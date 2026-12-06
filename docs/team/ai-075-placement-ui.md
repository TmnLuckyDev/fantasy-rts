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

## ARCHERY RANGE and the contextual build row (user priority, checkpoint 2)

"Click a worker, then place the building yourself": the build buttons exist only while a worker is selected, each only begins placement, and nothing is ever placed on a fixed cell from the HUD. The build row is now chosen by `FirstMatchPlacement.Mode(placing, foundationSelected, workerCount)` (AI-087 can move this one switch into its contextual HUD): `Placing` CONFIRM / CANCEL; `Site` RESUME (span of slots 0-2, only when a worker is selected and `!HasBuilder`) / CANCEL; `Build` BARRACKS / FARM / RANGE (slots 0-2); otherwise `Train` TRAIN FOOTMAN (span of slots 0-2, wider than before) / CANCEL (n). The Range uses `TryBuild` and `PlacementError` with kind `"Archery Range"`, costs from `FirstMatchTroops.BuildWood/BuildStone` (100/40), foundation 98 HP, progress by `BuildTicks`, HP bar by `BuildMaxHp`. Minimal views so it is not drawn as a soldier: the Range reuses the Barracks sprite, size and minimap dot. No Pikeman or Archer views, no TRAIN PIKEMAN or TRAIN ARCHER buttons and no `CancelNewest` swap (those ship in the Runtime follow-up per `ai-081-pikeman-archer.md`).

## Observation for the Architect (not changed)

In the browser, three workers on group WOOD for about 14 s of play then STONE for about 14 s reached WOOD 1035 and STONE 570 at tick 1341 in a first run (WOOD 475, STONE 445 at tick 645 in the final run). Single-worker `first_wood=54` is unchanged, but the group rate looks far above the single-worker rate. `AI077_GROUP_GATHER` is the AI-077 Simulation path; worth a rate check against the Phaser gather time before the 1601 raid balance is relied on.

## Checkpoint 2, 2026-12-05, rebased onto `d19d638`, frozen on 4189

- Commits (staging): contextual row and Range on top of the checkpoint-1 commits; docs-only upstream changes since `8395228`, so the fixture result carries over. Final source SHA is in the handoff.
- `RunOpeningEconomy` exit 0: 183 `=1` keys (176 plus 7), no `Fixture failed`, no `error CS`, `AI027_ORC_MILESTONES ... war_barracks_ready=258 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=` unchanged. New assertions in `placement_confirm_builds` (mode table, three kinds, Range 100/40 and 98 HP, 99 wood short, build buttons only in the Build row, `BeginPlacement` has two call sites) and in `foundation_resume_cancel_hud` (BARRACKS, FARM, RANGE and TRAIN FOOTMAN fit at four viewports).
- `BuildWeb` exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6430802`. `Web.wasm.gz` SHA-256 `f6236560a93784d0fe5e0d32b7932929061ecfa4fd3808cf93c76cfd2325d584`, `Web.data.gz` `35ee0766f3e0f635c5dd5699201106caf8469e872930d6f8c4a318dc28e6eca3`. Port 4189, `check-web --mobile` Pixel 7 PASS (17668 ms).
- Driver at both viewports (Logs `ai075` for 412x915, `ai075-420b` for 420x740; the first 420x740 pass lost two steps to a slow frame and was repeated): all of the earlier steps pass, plus RANGE placed through CONFIRM (`kind=Archery Range reason=ok`) and the row returns to TRAIN FOOTMAN / CANCEL (0) after Escape with no unit selected. 0 console errors.

## Playtester script (4189)

1. Open `http://127.0.0.1:4189/`, tap NEW. With nothing selected the build row shows TRAIN FOOTMAN and CANCEL only. Tap WORKERS (BARRACKS, FARM and RANGE now show), then WOOD; after about 15 s tap STONE and wait about 15 s (the opening bank cannot pay 90 wood and 45 stone).
2. Tap BARRACKS (or FARM or RANGE; workers stay selected). The row becomes CONFIRM / CANCEL. A green ghost shows with "site is clear".
3. Drag the land (touch or mouse): the map pans, nothing is built, the ghost stays. Pinch: zoom, nothing built.
4. Move the ghost beside the Town Hall: red ghost, "Too close to another building.", CONFIRM muted. Tap or click it: rejected, no wood spent.
5. Move to open grass, tap once (ghost moves), tap again on it (or CONFIRM): foundation appears, one worker walks there, wood and stone drop by 90 and 45.
6. Tap FARM, then CANCEL (or Escape): nothing spent. Place a Farm, then tap STOP: the builder leaves. Tap the Farm: RESUME (wide) and CANCEL appear in the build row. RESUME sends a worker, no second charge. CANCEL refunds the unbuilt share.
7. With two finished Barracks: tap one, TRAIN FOOTMAN queues there; deselect and tap TRAIN FOOTMAN: the shorter queue gets it.
8. Check at 420x740 and 412x915: every button 48 dp, no clipped text.

Next action: Playtester replay on 4189 with the script above.

## AI-075 playtest

Playtester, 2026-12-06. Layer: **Unity Web desktop (mouse)** at 420x740 DPR 1 and 412x915 DPR 1, Playwright headless Chromium 159.0.8154.6 (software GL for this driver), Windows 10.0.19045. Build 4189, source `a286d16`, `Web.wasm.gz` SHA-256 `f6236560a93784d0fe5e0d32b7932929061ecfa4fd3808cf93c76cfd2325d584` (hashed from the served port before the runs; the server was restarted once from the unchanged staging copy `.tmp/ai075-unity-20261205/unity`, hash re-verified). Normal rendered input only, state from `readWebMatch`, 0 console errors. Driver `.tmp/ai075-play.mjs` (lib `.tmp/ai075-lib.mjs`, chain `.tmp/ai075-chain.sh`); evidence `unity/Logs/ai075-play/` (`mouse-420x740.json`, `mouse-412x915.json`, `keep-*.json` earlier complete runs, screenshots `01..22`). n=1 per viewport for the final run, plus two earlier complete runs at 420x740 (same results).

### Results (mouse, both viewports)

| Step | Expected | Actual | Verdict |
| --- | --- | --- | --- |
| 1 Build buttons only with a worker selected | Nothing selected or Footmen selected: row TRAIN FOOTMAN / CANCEL; WORKERS: BARRACKS / FARM / RANGE | Screenshots `01-nosel-row`, `02-army-row`, `03-workers-row`; tapping the old BARRACKS slot with nothing selected starts no placement (no `AI075_PLACE_BEGIN`) | PASS (both) |
| 2 Ghost green or red | Green on free land, red with a reason otherwise | `AI075_PLACE_BEGIN` at the strip centre; green ghost `04b`; red `Not enough wood` / `Not enough stone` / `Blocked by terrain` / `Explore that ground first` / `Too close` seen in rejects | PASS |
| 3 Pan builds nothing | pan out and back: no `AI075_PLACE`, bank unchanged, ghost stays | no placement log, bank unchanged, 0 buildings added | PASS (mouse). Pinch: touch only, pending |
| 4 Site too close is rejected at no cost | `reason=too_close`, notice, bank unchanged | `AI075_PLACE kind=Farm x=5 y=13 / 5,12 / 6,14 / 4,13 reason=too_close` each with `AI023_REJECT Too close to another building.`; bank `[345,475,270]` before and after (420x740), `[375,510,295]` before and after (412x915) | PASS |
| 4b Escape ends placement | `AI075_PLACE_CANCEL`, no cost | yes | PASS |
| 5 Placement and cost | one foundation, a worker walks, Barracks 90 wood and 45 stone | Barracks `reason=ok`, stone 270 to 225 and 295 to 250 (stone has no income, so exact 45); wood minus 90 | PASS |
| 5b Farm with CONFIRM | CONFIRM places, Farm 70 wood 20 stone | `AI075_PLACE kind=Farm ... reason=ok`, stone minus 20, wood minus 70 (gold and wood show small income drift from workers) | PASS |
| 6a/6b Cancelling a Farm costs nothing | CANCEL and Escape both `AI075_PLACE_CANCEL`, bank unchanged | yes, three repeats per viewport | PASS |
| 6c to 6f Foundation RESUME and CANCEL | tap foundation selects it (`AI075_SELECT site=`), row RESUME / CANCEL; RESUME no second charge; CANCEL refunds the unbuilt share | `AI075_SELECT site=18 kind=Farm order=Building`, `AI077_RESUME reason=ok` with the bank unchanged, `AI077_CANCEL reason=ok` with refund wood plus 44 and stone plus 12 (420x740: 225/160 to 269/172), wood plus 37 and stone plus 10 at 412x915 | PASS |
| 6g RANGE builds | `kind=Archery Range` 100 wood 40 stone | `AI075_PLACE kind=Archery Range ... reason=ok` after an `unexplored` reject (placement stayed open, candidate moved), wood minus 100 stone minus 40 | PASS |
| 7 Two Barracks training routing | selected Barracks queues there; none selected: shorter queue, tie to lower id | 420x740 complete run: select lower id gives 15:1, none selected gives the empty one (16:1), tie gives lower id (15:2), select higher id with 16:1 gives 16:2. Latest 420x740 run: select the higher id with both empty gives 16:1 (selection beats the lower-id tie), none selected gives 15:1 (shorter). The tie and select-the-longer-queue steps of that last run were inconclusive (queue unchanged, probably the pop cap or a footman finishing). 412x915: select-high tap missed the Barracks so only the shorter-queue and tie steps are valid (15:1, 17:1, 15:2) | PASS for shorter queue and tie rule, selected-wins PASS (420x740 once); **select the longer queue Unverified** |

Observations:
- A rejected placement keeps placement open with the notice (`need_stone`, `unexplored`, `unit_in_way`, `too_close`, `terrain` all seen), as designed.
- The log flush is late: a placement logged `ok` was missed by the driver twice, producing one stray extra Barracks foundation at 412x915; this is a driver timing issue, not a game fault.
- 48 dp and clipping at 412x915 not re-measured here (AI-084 found TRAIN FOOTMAN clipped at that width); the new build row (BARRACKS / FARM / RANGE and CONFIRM / CANCEL, RESUME / CANCEL) shows no clipped text in screenshots `03-workers-row`, `12-farm-ghost`, `14-site-selected` at either viewport.

### Touch on the Pixel 7 emulation (tap-tap placement and pan)

**Pending / not completed.** The emulated-touch run (`node .tmp/ai075-play.mjs touch 412 915`, tap then tap on the same cell, pan, pinch) was started as the last item of `.tmp/ai075-chain.sh` and had not written `unity/Logs/ai075-play/touch-412x915.json` when the session was stopped. Tap-tap placement, touch pan and pinch are therefore **Unverified**. The physical Pixel 3 stays Unverified as well.

### Group-gather resource log for AI-097 (3 workers, group gather)

All numbers are from this build in the browser, ticks are simulation ticks (20 per second), bank is `[gold, wood, stone]`. The run that produced the dense series (420x740, software GL, machine under load) printed the following; the saved file for that exact run was overwritten by a later run, so the table below is transcribed from the console output and the saved sparse series of the next run is in `unity/Logs/ai097-group-gather/mouse-420x740-run3.json` (one sample per second, many gaps because state reads were slow).

| Phase | Ticks | Bank before | Bank after | Gain | Rate per tick |
| --- | --- | --- | --- | --- | ---: |
| Single worker (id 2), WOOD | 401 to 580 (179) | wood 55 | wood 125 | +70 | 0.39 |
| Group of 3, WOOD | 728 to 1000 (272) | wood 195 | wood 650 | +455 (gathered counter 140 to 595) | 1.67 |
| Group of 3, STONE | 1160 to 1320 (160) | stone 20 | stone 170 | +150 | 0.94 |
| Group of 3, GOLD | 1380 to 1620 (240) | gold 45 | gold 285 | +240 | 1.00 |

Single-worker wood bank steps are in +35 deliveries (55 to 90 at tick 500, 90 to 125 at 580, cargo type 1), group wood also moves in +35 steps (195, 230, 335, 370, 440, 475, 545, 650 at ticks 728 to 1000). Per worker the group rate is 0.56 per tick against 0.39 for the single worker (the single figure includes the first walk). Whether 35 per delivery is the intended capacity, and how it compares with the Phaser gather time, is for AI-097. The Coder's earlier note (WOOD 1035 and STONE 570 at tick 1341 after about 14 s each) is consistent with these rates.

### Checkpoint (AI-075 playtest, 2026-12-06)

- Status: mouse replay complete at 420x740 and 412x915 for steps 1 to 6; step 7 partial (shorter queue, tie, selected-wins verified at 420x740; select-the-longer-queue Unverified). Touch emulation Pending. No game code touched.
- Files: this section, `.tmp/ai075-play.mjs`, `.tmp/ai075-lib.mjs`, `.tmp/ai075-chain.sh`, `unity/Logs/ai075-play/`, `unity/Logs/ai097-group-gather/`.
- Exact next action: run `SHORT=1 node .tmp/ai075-play.mjs touch 412 915` alone against 4189 (restart `node scripts/serve-web.mjs 4189` from `.tmp/ai075-unity-20261205/unity` if down), keep it on the hardware GL launch args from `.tmp/ai100-run.mjs` so the sim does not outrun the driver, then append the touch rows (tap-tap, pan, pinch) here and add a select-the-longer-queue step to the routing test (use four trains: select high id, none, none, select the lower id when its queue is longer).

### Addendum: touch emulation run finished after the checkpoint (2026-12-06)

Layer: Unity Web emulated mobile, Pixel 7 UA, touch via Playwright and CDP, 412x915, DPR 2.625, software GL, build 4189 `a286d16`. Evidence `unity/Logs/ai075-play/touch-412x915.json`, screenshots `touch-412x915-*`. 0 console errors, n=1.

| Step | Result |
| --- | --- |
| Tap-tap placement | PASS: first tap logs `AI075_PLACE_MOVE x=4 y=17` and builds nothing, the second tap on the same cell logs `AI075_PLACE kind=Barracks x=4 y=17 reason=ok`; wood and stone dropped (90/45 to 0/0) |
| Too close by tap-tap | PASS: `AI075_PLACE_MOVE x=5 y=13` then `reason=too_close`, bank unchanged `[75,90,45]` |
| Pan during placement (drag out and back) | PASS: no `AI075_PLACE` line, bank unchanged |
| Reject keeps placement open | PASS (`terrain`, `need_wood`, `too_close` each followed by a ghost move) |
| Pinch | Run ended before the pinch landed in a useful state: **Unverified** |
| Farm RESUME and CANCEL, Range, two-Barracks routing | **Unverified on touch**: the slow touch run left the economy short (wood 0) and the match ended in Defeat at tick 3742 (passive raid), so steps 6c to 7 did not run |

Next action unchanged: rerun touch alone with a longer economy phase (unset `SHORT`) and hardware GL args so the sim does not outrun the driver.
