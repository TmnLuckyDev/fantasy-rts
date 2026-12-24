# AI-416, AI-417, AI-418: wall drag, orders on the map, hold to select

Date: 2026-12-23. Role: Game Coder. Branch `c/ai-416-touch-orders`. Presentation and input only; no rule, order-format or save change.

## What the player can now do

- **AI-416 walls.** Pick WALL, drag a line, lift: it is built. A tap builds one piece. STOP BUILDING ends it, as for every building. While drawing, a label shows pieces, stone and how to abandon.
  - Abandon: second finger down, system cancel, lifting over the HUD (top bar, bottom block, minimaps). Mouse: right click or Escape while dragging, or release over the HUD.
  - Partly blocked or short of stone: the Simulation's existing rule builds the legal, affordable cells; the two-line message says "N of M pieces placed" and why. When the next piece is unaffordable, placement ends (AI-370).
  - CONFIRM and the wall card's CANCEL are gone, with their texts.
- **AI-417 map orders.** With MOVE or ATTACK MOVE armed, a tap on the strip minimap, the floating minimap or the large map orders the selection there, pings the maps and disarms. A map drag only moves the camera. Unarmed, and with any other armed command, maps behave as before.
- **AI-418 selection.** Hold still for 0.35 s (`FirstMatchGesture.HoldSeconds`), then drag: a selection box. A frame with "DRAG TO SELECT" appears when the hold registers. A lift without dragging is still a tap up to 0.6 s. Not while placing, with an order armed, with a menu or sheet open, from the HUD or with two fingers. Status line, SELECT-off notice and HOW TO PLAY updated; the runtime no longer rewrites the start text to "Two fingers pan".

## Files

- New: `Runtime/FirstMatchRuntime.WallDrag.cs`, `Runtime/FirstMatchRuntime.MapOrders.cs`, `Editor/FirstMatchFixtureVerifier.TouchOrders.cs`.
- Changed: `Runtime/FirstMatch{Runtime,Runtime.Awareness,Gesture,Placement,CommandCard,Hud,Selection,SetupScreen}.cs`, `Editor/FirstMatchFixtureVerifier.cs`.

## Fixtures changed because they described the old input

- Two-tap placement (`PlaceTap`, `FirstMatchPlacement.Tap`) removed; the two tests that used it now use `MoveTo`.
- Wall card: one STOP BUILDING instead of CONFIRM / STOP BUILDING / CANCEL.
- `ConfirmPlacement()` occurs twice in the runtime (definition and tap), not four times.
- Mouse gesture source check: a left drag is also a box while a wall is picked.
- Start notice and MOVE banner strings.

## Tuning and limits

- 0.35 s hold needs a real thumb. Risk: resting the finger before a pan gives a box.
- A stray tap with WALL picked spends 28 stone, as a stray tap does for other buildings.
- The wall fixtures drive the touch classifier and drag state with scripts that mirror `TouchFrame`; the screen-to-cell step needs a camera and is covered only by the browser run.

## Validation (2026-12-24)

- Code commit `7343cc19`, with ai-004-first-unity-match merged up to AI-399 (`ded85e06`). Later commits on that branch at build time were docs only; AI-419's HOW TO PLAY lines are merged by the coordinator.
- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with all earlier keys plus `wall_release=1 map_orders=1 hold_box=1` (`unity/Logs/ai416-fixtures-final.log`).
- Pins against `.tmp/pins-current.txt` (689 to 710 lines): one changed line, `AI227_START_NOTICE` (new start text). Every other difference is an added line from the new fixtures: map Move and Attack Move orders compared with ground taps (`AI023_ORDER`, `AI087_ARM`, `AI087_ARMED_TAP`, `AI087_ORDER`, `AI417_MAP_ORDER`) and wall releases (`AI123_WALL_LINE`, `AI370_PLACE_SHORT kind=Wall`). No line removed.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18796095`. SHA-256 `Web.wasm.unityweb` `87ce0e8c6868aff7e0f8395236144417f6b5744256ba9f683e9ac01cfc186620`, `Web.data.unityweb` `06347c24f31e94a56ea6603795eea9d346eb01522fd4c27a06ddce3ea559f8b9`.
- Browser: Chromium, 412x915, emulated touch, Easy Human, default map, served on 4273. Screenshots in `.tmp/ai-416/shots/` (not committed), looked at.
  - One drag built 4 pieces on release (`13`, `14`); the label showed pieces and price, and "4 of 6 pieces" with two red cells on a long line (`05`).
  - Second finger, system cancel and lifting over the HUD built nothing, stone stayed 120 (`05` to `10`); two-finger pan and pinch built nothing (`11`).
  - Attack Move by a tap on the large map, the floating minimap and the strip tile ordered all 6 soldiers, with a ping, and disarmed; a drag on the large map gave no order (`18` to `22`).
  - Hold showed the frame, the drag drew a box and selected 6; a plain drag panned (`24` to `27`).
  - Mouse (desktop context): drag shows the line, right click and Escape abandon it, release builds 4 pieces (`28` to `31`).

## Not verified

- A real phone and thumb: hold time, finger covering the line end, real system cancel.
- The quantum/online backend for `BuildWallLine` from a drag, and map orders during an online match.
- Orc, Dwarf, Elf and Undead walls in the browser.

## Weak points found in the browser

- With WALL picked on the build sheet, the first touch must be a tap (the sheet says so, AI-389). A drag made straight from the sheet only closes it and drops the pick.
- Desktop only: the top line keeps the hover text "1 piece · 28 stone. Click to build it." while a longer line is being dragged; the label beside the line is correct.
- The drag label can overlap the lower edge of the floating minimap, and "Lift here to cancel the wall" is drawn over the camera button row.

## Next action

Coordinator: merge `c/ai-416-touch-orders` (resolve HOW TO PLAY with AI-419), then have the hold time and a wall drag tried on a real phone.

## 2026-12-24 follow-up: a drag from the open Build sheet

- With a building picked on the open Build sheet, a one-finger (or left button) drag that starts on the land closes the sheet and keeps the pick. WALL draws its line with that same drag and builds on release; any other building pans. A tap outside behaves as before, and a touch begun on the sheet stays a sheet touch. The closed panel counts as land at once in this case (no 0.3 s guard).
- Desktop: the top line shows the dragged line's pieces and cost, then "Release to build it." (it kept the hover text before).
- Input and presentation only; no simulation or order change. New fixture key `wall_sheet_drag=1` drives the runtime's own `TouchFrame`; the mouse route is checked by source text only.
- Full fixture on this tree: exit 0, all keys. Pins against `.tmp/pins-current.txt`: only `AI227_START_NOTICE` differs; the rest are added lines (689 to 731).
- Not checked in a browser. Next: the coordinator's Web build from the final tree; try WALL pick then drag, by touch and by mouse.
