# AI-475: a big map you can use, and calm messages (2026-12-27)

Branch `c/ai-475-map-messages` (from main 2500410c). Presentation only; no simulation change.

## What the player gets

- The large MAP view frames the explored land (plus a margin, the camera and known marks) as large as its place allows. WHOLE MAP / MY LAND switches; an armed Move or Attack Move shows the whole map. This button replaces ZOOM NEAR (a pinch zooms).
- A tap or drag on either map over unexplored land takes the camera to the nearest place where explored land fills about 55% of the view.
- Recruit: a tap anywhere on an available row trains one. A hall with a living or queued hero says "One hero at a time". MENU and BASE are 48 CSS px high.
- One message place under the top bar, beside the small minimap. The attack words stand there; only the arrow stays at the edge. A two-part answer is one box. The goal line waits while a message is up. Under the widened order map the message stands below the map where that clears the Hall; else, and under an open menu or the resource panel, it stays low.
- The lobby opened over a match shows only RESUME, which returns to the match as it is.

## Fixtures changed

`map_messages=1` is new (`FirstMatchFixtureVerifier.MapMessages.cs`). `top_minimap` now explores its map before pressing (a press on unexplored land goes elsewhere by design). The zoom label checks became the map switch label check.

## Evidence

Screenshots (not committed): `.tmp/ai-410/shots/ai475/` (360x640 and 412x915, headless Chromium with touch, local port 4296). Fixture and pin results: see the status below.

## Weak points and not verified

- On a 360x640 screen an armed order's banner is still at the bottom (no room between the wide map and the Hall).
- The zoom button is gone; on a PC the wheel zooms.
- `FirstMatchCombatHud.AlertWithLabel` is now used only by its fixture.
- Not verified: a real phone, the online screens, an attack alert at 360x640.

## Status

Done on the branch, not merged. Full fixture run on the final code: `AI004_OPENING_FIXTURES_SUCCEEDED` with `map_messages=1`, pins 1046 lines with no difference from the baseline (`unity/Logs/full3.log`). Two Web builds (second: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19218721`). The last change (the hold hint gives way to an answer or the armed banner) came after the second build, so it is covered by the fixture source check only.

Next: the game-playtester replays the map, dark-tap, recruit and attack-message steps on a build of the branch head.
