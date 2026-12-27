# AI-475: a big map you can use, and calm messages (2026-12-27)

Branch `c/ai-475-map-messages`. Presentation only; no simulation change.

## What the player gets

- The large MAP view frames the explored land (plus a margin, the camera and known marks) as large as its place allows. WHOLE MAP / MY LAND switches; an armed Move or Attack Move shows the whole map. This button replaces ZOOM NEAR (a pinch zooms).
- A tap or drag on either map over unexplored land takes the camera to the nearest place where explored land fills about 40% of the view.
- Recruit: a tap anywhere on an available row trains one. A hall with a living or queued hero says "One hero at a time". MENU and BASE are 48 CSS px high.
- One message place under the top bar, beside the small minimap. The attack words stand there; only the arrow stays at the edge. A two-part answer is one box. The goal line waits while a message is up. Under an open menu, the resource panel or the widened order map, the message stays low.
- The lobby opened over a match shows only RESUME, which returns to the match as it is.

## Status

In progress: fixtures and browser check.
