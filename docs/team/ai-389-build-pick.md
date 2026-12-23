# AI-389 One-tap building pick, tapping units beside buildings (retest AI-388 issues 1, 2, 5)

Branch `c/ai-389-build-pick`, merged with ai-004-first-unity-match at 274c27a6 (AI-382). Presentation and input only.

## Checkpoint 2026-12-23 (Game Coder)

- Build flow: one tap on a tile picks it (highlight; description, price and "Tap the map to start placing."). A world tap outside the sheet closes it, is used up and starts placing (`PickTap`). Each following map tap builds one until STOP BUILDING. Another tile switches the pick; the picked tile again is a shortcut; BUILD button or Escape closes and cancels. A locked or unaffordable tile says why and is not picked. The build sheet still has no CLOSE bar (AI-182b); BUILD is its close button.
- With a pick, the outside tap starts placing even when it lands on a unit; without a pick a unit tap still selects the unit.
- Unit vs building: a visible unit whose drawn body (8 dp margin when a building contests, or nothing else is under the finger) holds the tap wins; a building wins when the tap is in its hit area (drawn art or footprint) and misses every unit body, idle or moving.
- Placement: no ghost and no verdict until a spot is tapped, dragged or hovered; the ghost also hides after each placed building.
- Fixture `touch_flow` (staged runtime with camera and drawn views, default and atlas art, default and FAR zoom, Ashford start). `RunOpeningEconomy` 2 runs, both exit 0 with `touch_flow=1`; pins in `ai-389-pins-new.txt`.
- Not verified: a Web build or device (touch event path, the sheet strip's three lines on a phone).

Next: game-playtester replays AI-388 items 1, 4 and new issues 1, 2, 5 on a fresh Web build with `?art=atlas`.
