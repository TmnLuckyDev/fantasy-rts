# AI-376: workers hammer, zoom further out, minimap and overview landmarks

## Checkpoint 2026-12-22 (Game Coder)

- Status: code done on branch `c/ai-376-hammer-zoom` (worktree `.tmp/ai-376`), fixtures green, dev Web build checked. Not pushed.
- Part A: `build` and `repair` clips imported for Peasant, Peon, Delver, Tender, Thrall (atlas json, png and mask from `c/ai-375-build-clips` 9a779057). A constructing worker plays `build`, a repairing worker `repair` (fallback to the gather clip if an atlas lacks them), and both face the site (`targetX/Y`). Fixture key `build_clip=1`.
- Part B: CLOSE = AwarenessMinZoom, NORMAL = old mid size, FAR = 1.45x NORMAL (2.1x the area). Pinch and wheel are continuous between CLOSE and FAR; ZOOM button cycles and is labelled with the next state. New 96 px map floating under the top bar at the right (strip tile stays), landmarks on every minimap and the MAP overview: gold mines (gold), quarries (pale), enemy start (red, white ring). Fixture key `zoom_far=1`.
- Dev hooks (editor and development builds only): `?bshow=5` (hammer/repair/crowd showcase), `?zoom=close|normal|far`, `?zoomstats=1` (AI376_ZOOM log).
- Captures: `unity/Logs/ai376-shots/` (not committed).
