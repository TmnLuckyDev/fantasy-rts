# AI-432 / AI-433 build placement, calmer screen, and the AI-434 group buttons

Source: the user's playtest of 2026-12-24. Branch `c/ai-432-build-flow`, base 96d61019, with `codex/ai-434-groups` (bd4152e7) merged in. No simulation rule changed.

## What the player gets

- A tap on a building in the build list shows what it does, its cost, what it needs or why it cannot be built, and what it opens. BUILD starts placement and is disabled with a reason.
- Placing: press the map and a see-through silhouette shows above the finger (green or red), slide, lift to build. A red spot builds nothing and says why. Lifting over the HUD cancels. A second finger cancels the silhouette, and two fingers move and zoom. Holding near a screen edge creeps the camera. Placing repeats until STOP BUILDING. Walls keep drag and release.
- Desktop: the silhouette follows the pointer and a click places.
- STOP BUILDING sits on the map just above the command bar with a bright frame.
- DESELECT is a full-width thumb button above the command bar whenever something is selected. The small X is gone.
- FOLLOW and CENTRE are gone, with their code. Follow was never saved, so old saves need nothing.
- Four group buttons stand where FOLLOW and CENTRE were. Tap a filled group to select it, tap again to move the camera there. Tap an empty group with units selected to save them. Hold 0.5 s with units selected to replace.
- A building, silhouette or foundation hidden behind a taller building fades the front one (`FirstMatchRoofFade`). An attacked enemy building stays at 0.85.

## Reserved rectangles (layout units)

`FirstMatchHud.GroupSlot(row, 0..3)`: squares of the row height (48 dp at 360x640), 2 units apart, flush with the right end of the awareness row. `AwarenessSlot(row, 0..2)` shares what is left.

## STOP BUILDING position

Two positions exist. The default is above the awareness row on the right. The other is in the awareness row, reachable only in a development Web build with `?stop=row`.

## Declared pin changes

- `VerifySheetDrag` and its `wall_sheet_drag` pin are removed: dragging on the open sheet no longer starts placement, because BUILD is required.
- Placement and wall hint texts, the ghost "clear" notice and the start notice are new.
- ZOOM's middle label is `ZOOM MID` (NORMAL does not fit a 48 dp slot).
- At 412 wide the idle button reads the short ALL WORK label.
- The described info strip leaves less free map; the fixture threshold for the described strip is .25 of the screen.

## Evidence

See the final report of the assignment for the fixture marker, pin diff, build SHA, port and screenshots.
