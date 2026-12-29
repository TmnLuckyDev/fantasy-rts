# AI-487 wall sites read as one unfinished wall

Branch `c/ai-487-wall-sites` from int/heroes 3a130d8b. Drawing only: no rule, state hash, save or online change, and no new art.

## Checkpoint 2026-12-29 (Game Coder)

### What the player sees

- A wall line under construction joins its neighbours, north-south and east-west, at corners and junctions.
- North-south: the baked curtain drawn lower (20, 45, 72 percent per stage), with the faint full curtain behind, earth-dim, a timber tie per cell, and open down the middle until the last stage. A finished stretch is bright beside it.
- Other sites (ends, corners, east-west): the post piece without the arms that lead nowhere; a corner with a wall to the north reaches up to it.
- Wall site flags are smaller (0.8 to 0.55), so they no longer cover the neighbouring cell.
- N-5: First Land painted forest on x 1..3 and 32..34 on y=17, while only x=2 and x=33 hide units. The art now follows the rule.

Cause: a site kept the post-shaped picture whatever its neighbours.

### Evidence

- Pictures (360x640, five races, staged in the browser save on First Land, untracked) in `.tmp-lab/ai487/`: `ba-queued.png`, `ba-lines.png`, `ba-joins.png` (before left, after right), `before/` and `after/` (also `elf-forest.png`, `work-a.png` with three builders hammering, `work-tap.png` with a queued site selected by touch).
- Web build of 6ad05b18: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19375912` (wasm about 16 KB more than the build before this card; no art added). The pictures are from this build.
- Whole fixture on 6ad05b18 failed: `art_release: undead_wall_atlas of undead was not released`. The lowered pieces were cached in a static table that outlived their atlas. Fixed: they live on the atlas and are destroyed with it; the fixture reset also clears the tap-piece table. Rerun of the card methods with art_release after them: `ONE_TEST_OK site_dressing=1 damaged_cloth=1 wall_pieces=1 wall_sites=1 art_release=1`. The coordinator runs the whole fixture on the joined version.
- New key `wall_sites=1`. Pins were not compared, because no whole run has finished on this branch.

### Not verified

Real phone; drag preview in the browser (its code path is unchanged); hammering on an elite or enemy wall; `?art=classic` pictures (the joining code is not reached there).

### Weak

- Going north the wall height barely shows, so the three stages of a north-south run differ mostly by brightness and the open middle.
- A run where every cell has been worked still carries a flag and a bar on each cell.
- East-west sites are the same pictures as before, with ends trimmed.
- The First Land tree clump is still a little wider than its one cell.

## Next action

Coordinator merges `c/ai-487-wall-sites`, runs the whole fixture on the joined version and compares pins (`wall_sites=1` is the only expected new key).
