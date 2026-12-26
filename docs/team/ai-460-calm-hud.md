# AI-460: a calmer screen with larger buttons

Branch `c/ai-460-calm-hud` from 8c1d1500, worktree `.tmp/ai-424`. Not pushed, not released.

## Layouts considered (CSS px at 360x640)

A: control row above a panel that shrinks. Rejected: the group buttons would jump when you select.
B (chosen): control row at the very bottom, order rows above, unit info on top, training queue inside the order card, one message place.
C: groups in a side column: less bar, but it covers land.

## Checkpoint

- Step 1: built (b0d6062e). Fixtures: first two runs found old assertions for the 98-unit card and the three-line panel; being updated. Old-build pictures taken (`.tmp-lab/ai460/sheet-old.png`).
