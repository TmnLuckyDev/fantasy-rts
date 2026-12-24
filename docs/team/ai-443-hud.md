# AI-443: cleaner HUD on small screens (2026-12-24)

Branch `c/ai-443-hud` from main 61031fd3, code commit 2a01c56f. Presentation only: no change in simulation, Quantum, rules or saves.
Status: built and checked in an emulated browser. No real phone. Not merged.

## What the player sees

1. The small map at the top right has the map's own shape and a thin gold rim: about 117x56 CSS px at 360 wide and 134x64 at 412 (before 87x87 and 99x99, more than half empty). The copy in the bottom bar is gone and the selection panel reaches the right edge. MAP still opens the large view.
2. A mixed selection is a row of framed portraits with counts, the total beside it and "Tap to move" under it. Eight kinds fit from 360 wide; more give a "+N" tile.
3. Empty group slots are dark tiles with a bronze frame, corner rivets, a large number and a "+". Same size and same actions. The first time soldiers are selected (no group saved yet) "Hold a number below to save this army." shows for 6 s beside DESELECT, once per install.
4. A tap on ground that cannot be reached leaves an ember cross on the spot for 0.9 s. The move marker stays a ring with three arrowheads.

## Code

- New: `Runtime/FirstMatchHudTidy.cs` (pure), `Runtime/FirstMatchRuntime.HudTidy.cs` (drawing, including the cross), `Editor/FirstMatchFixtureVerifier.HudTidy.cs`.
- Changed: `FirstMatchHud.cs` (`Minimap*` rects removed, `WithMapShape`), `FirstMatchRuntime.cs`, `.Awareness.cs`, `.CombatHud.cs` (one call draws the cross; `MarkSpot` split out), `.GroupButtons.cs`.
- `FirstMatchCombatFx.cs` and `FirstMatchFxArt.cs` are not touched.

## Evidence

- `RunOpeningEconomy`: AI004_OPENING_FIXTURES_SUCCEEDED with `top_minimap=1 army_tiles=1 empty_groups=1 blocked_spot=1` (the first run failed to compile on a nullable role; fixed). Pins: 790 lines, no difference from `.tmp/pins-current.txt`.
- Fixture assertions changed because the bottom-bar minimap no longer exists: `VerifyHudSafeArea` (selection ends at the right margin), the card-view target and spacing checks and `VerifyCardPanelFits` in `FirstMatchFixtureVerifier.cs`, and the minimap entry in `TouchSize.cs` and `TrainingUx.cs`.
- One Web build, wasm sha256 starts 4a289cf639f0b36b. Headless Chromium with touch, DPR 2, 360x640 and 412x915, served on 127.0.0.1:4292; before pictures from the 4280727f build on 4291. Servers stopped.
- Seen in the browser: tap and drag on the small map move the camera, hold on slot 1 saves 8 units, blocked tap shows the cross.
- Pictures: `c:\projects\Ash and Iron\.tmp\ai-443-shots\` (`before-*`, `after-*`, `s-map-move-group.png`).

## Weak or not verified

- No real phone. Response time of the cross was not measured.
- Portraits are about 24 CSS px at 360; kinds of one race look alike at that size. The tiles take no tap.
- The wider small map reaches about 30 CSS px further left than before; at 320 wide it is about 137 CSS px wide.
- The hint takes no tap, so a tap on it orders the land under it.
- Not seen in the browser: "+N" (fixture only), the cross on open but cut-off ground (fixture: ship on land), the large MAP view, a normal large map, an online seat.

## Playtester acceptance (360x640, then a phone)

1. Tap three corners and drag across the small map: the camera follows each time; no map in the bottom bar.
2. With eight kinds selected: eight portraits, counts add to the total, "Tap to move" is whole.
3. New install: select soldiers, the hint shows once; hold 1, the group is saved.
4. Tap water or forest with soldiers selected: cross on the spot, no ring. Tap open land: ring, no cross.

## Exact next action

Merge `c/ai-443-hud` after AI-444 and run the four steps above on a real phone.
