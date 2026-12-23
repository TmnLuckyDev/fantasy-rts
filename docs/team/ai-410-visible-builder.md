# AI-410 The builder is visible in the painted art

Status: In Progress (2026-12-23).

## Cause

The painted art puts units, buildings and props in one sorting order and sorts them by the foot pivot (the lower on screen, the nearer). A painted
building's pivot is the centre of its ground contact, on its centre cell, and it is about 3.4 cells wide (Barracks). The worker builds from a cell at
distance 1 (repairs from 1.4, the Hall from 2). North of the site it sorts behind the building; east and west it is a tie on the same row. Only the
south side showed. Classic art draws buildings at sorting order 6 under units at 10, so it never had the problem.
A second fault: the construction bar over the middle of the building was the runtime's GUI bar, placed from the world bounds of a tilted sprite.

## Fix (presentation only)

- `Runtime/FirstMatchBuilderView.cs`: a building or repairing worker that stands at its own atlas-drawn site gets a sort depth just in front of it,
  by moving its drawing along the view direction of the orthographic camera. The pixel position, the simulation cell and the rules do not change.
  A building nearer the camera still covers it. Ring, boot cue and contact shadow move with it. Tap tie-break reads the same depth.
- Construction bar in painted art: one world bar above the finished building's height, about 5 CSS px thick; the GUI bar is not drawn. Classic unchanged.
