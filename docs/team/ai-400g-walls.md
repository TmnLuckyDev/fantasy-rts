# AI-400g walls read as one wall, damage shows on a phone

Parts of AI-400: (1) north-south walls read as separate posts, (2) wall damage is hard to see on a phone. Presentation only; no rule, cell, blocking or save change.

## Checkpoint 2026-12-25 (Game Coder)

Branch `c/ai-400g-walls` from aabb1165. Art source and frames on `c/ai-400g-render` (from `c/ai-444-render`, worktree `.tmp/ai-400g-render`): 0b177ca7, 5c838d37.

## Decision

The pictures before showed two things a Unity-only fix could not solve: there was no art for a wall running up the screen, only one "plus" piece repeated. So one new baked piece per race (the north-south curtain: idle, d1, d2) plus presentation:

- `FirstMatchWallPieces.cs`: neighbour mask (own walls; the other seat's only where seen). Walled north and south and neither side: the curtain. Otherwise the old post, with the arm cut off on a side with no neighbour (36 px round the post). A lone wall is unchanged.
- Damage: cracks and darkening below 85, 60 and 35 percent (alpha stays 1), on top of the baked d1 (below 70) and d2 (below 35).
- Ghost line preview uses the same choice. Taps still use the whole piece (`PlainWall`). `?art=classic` is untouched. Walls under construction keep the AI-440 look.
- The five wall atlases gained the clips `ns_idle`, `ns_d1`, `ns_d2`; old frames keep their pixels. `art/pipeline/merge400g.py` does the merge.

## Verdict from the pictures (360x640, normal zoom, all five races)

- North-south runs, the box and the T now read as one wall with posts at corners and ends. Before, they were stacks of posts with arms sticking out.
- The north-south walk is narrower and flatter than an east-west run (only its top shows at this camera). It reads as a wall, but with less height than the front-facing runs.
- Damage: 75 percent now shows a crack (before: only the health bar), 50 percent two cracks and darker, 25 percent holes, dark, rubble and fire. At 25 percent the holes cover much of the team tabard; seat colour is weaker there but still visible.
- There is no gate in the game, so none was pictured.

## Verification

- `RunOpeningEconomy` (Logs/g400-fix3.log): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `wall_pieces=1`; pins 801 against 801, none added or removed. Run before the curtain was widened 25 percent (art pixels only, commit 21fe5d26); not rerun.
- `uncalled.py`: only the existing `VerifyAi095UnknownKindFallback`.
- Web build from 21fe5d26 (Logs/g400-web2.log): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22491464`. wasm SHA-256 1105193dcb995d388224ca9cdb9615a2695c890b59a65c4a6605d6aadc3589e0, data 92f729c459a339b342a2b2d078b731efcd56f6dd4e4e88cc0e5006795b245f6e. Built from an agent worktree: not for release.
- Frame time with 62 walls, headless Chromium on the GPU, 10 s: 16.64 ms average and 16.70 p95 both before (aabb1165 build from .tmp/ai-270) and after. Both are capped at 60 Hz, so this only shows that the budget still holds.
- Pictures (untracked): `.tmp-lab/ai400g/before/` and `after/` (`sheet-shapes.png`, `sheet-damage.png`, `human-box.png`), `zoom-damage.png`. Scenes are staged in the browser save on the first-land map (`stage.mjs`), not built by play.

## Not verified

Real phone; `?art=classic` pictures (the new code is not reached there); ghost line preview, taps and fog joins in the browser (fixture or code only); walls under construction.

## Weak

- Walls under construction keep the post-shaped AI-440 site, also in a north-south run.
- A destroyed curtain cell leaves the post's rubble ghost.
- Cracks are one shared drawing per level.

## Next action

Coordinator merges `c/ai-400g-walls` (and keeps `c/ai-400g-render` with the art sources), runs the fixture on the merged tree, and has the walls looked at on a phone.
