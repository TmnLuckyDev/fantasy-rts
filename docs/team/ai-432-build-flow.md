# AI-432 / AI-433 build placement, calmer screen, and the AI-434 group buttons

Source: the user's playtest of 2026-12-24. Branch `c/ai-432-build-flow`, with `codex/ai-434-groups` (bd4152e7), AI-427 points 2 and 3 (from fab3db27) and main up to 86e3f115 merged in. No simulation rule changed by these cards.

## What the player gets

- A tap on a building in the build list shows what it does, its cost, what it needs or why it cannot be built, and what it opens. BUILD starts placement and is disabled with a reason.
- Placing: press the map and a see-through silhouette shows above the finger (green or red), slide, lift to build. A red spot builds nothing and says why. Lifting over the HUD cancels. A second finger cancels the silhouette, and two fingers move and zoom. Holding near a screen edge creeps the camera. Placing repeats until STOP BUILDING or until the funds run out. Walls keep drag and release.
- Desktop: the silhouette follows the pointer and a click places.
- STOP BUILDING sits on the map just above the command bar with a bright frame.
- DESELECT is a thumb button above the command bar whenever something is selected. The small X is gone.
- FOLLOW and CENTRE are gone, with their code. Follow was never saved, so old saves need nothing.
- Four group buttons stand where FOLLOW and CENTRE were. Tap a filled group to select it, tap again to move the camera there. Tap an empty group with units selected to save them. Hold 0.5 s with units selected to replace. A unit belongs to one group.
- A building that hides most of another building or the silhouette is see-through. An attacked enemy building stays at 0.85.
- When a long top line would be cut by LAST ATTACK, the chip stands just under the header.

## Reserved rectangles

Layout units: `FirstMatchHud.GroupSlot(row, 0..3)`, squares of the row height, 2 units apart, flush with the right end of the awareness row. `AwarenessSlot(row, 0..2)` shares what is left.

CSS px measured on the Web build (DPR 2): 360x640 about 40 to 42 px squares at x 183, 227, 270, 312, y 440. 412x915 about 47 px squares centred at x 233, 283, 331, 380, y 709.

## STOP BUILDING position

Two positions were tried at 360x640 and 412x915. "High" (above the awareness row, right) is the default. "Row" (in the awareness row) is reachable only in a development Web build with `?stop=row`. High was chosen: it sits higher, which the user asked for, and keeps MAP and ZOOM. Row covers less land.

## Declared pin and layout changes

Against `.tmp/pins-current.txt` (758 lines): no line added or changed, 21 lines removed (737). They are the AI075, AI087, AI123, AI130J, AI181, AI207 and AI299 lines from the old flow: `VerifySheetDrag` is removed (BUILD is now required) and the tile-tap and outside-tap fixtures are rewritten.

- New texts: placement and wall hints, the "clear" notice, the start notice.
- ZOOM labels are NEAR, MID, FAR (CLOSE and NORMAL do not fit the slot). The open overview button reads HIDE MAP.
- The idle button reads SEND IDLE on phones (IDLE at 320 wide).
- STOP BUILDING is at least 16 em wide and stands outside the card rows. IsHud checks ExitHit.
- The training strip now moves DESELECT, the toast and the attack button up two rows.
- The building strip is up to seven font units high, and the tiles give up height for it.
- Free map while a building is described: fixture threshold .25 of the screen.
- At 320x568 the seven row buttons are below 48 dp wide and the 48 dp and label checks start at 360.
- The old "hint did clip" negative check is removed (the selection panel is wider without the X).

## Evidence

Fixture on 112a83e5: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED`, with `army_groups=1 build_info=1 place_press=1 place_finger=1 deselect_button=1 group_places=1 group_buttons=1 hidden_buildings=1`. Development Web build of the same commit (69319401 bytes). Driven with emulated touch in headless Chromium at 360x640 and 412x915. This is browser emulation, not a phone. Screenshots: `.tmp/ai-432-shots` in the main checkout.

The final browser checks on 112a83e5 were group save, loss of units, save and resume, and the information text. The placement, STOP BUILDING and group recall screenshots are from 478bc714, which differs only in that one information line.
