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
