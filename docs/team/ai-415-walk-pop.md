# AI-415 units walk without popping

## Measure

`FirstMatchFixtureVerifier.WalkPop.cs` steps real matches and draws them through the runtime's own `RenderUnits` with the painted art, at 60 fps and at an uneven 16 to 50 ms frame time (with a 150 ms hitch every 90 frames). Scenes: single units that turn around, stop and walk back; a group that redirects, retreats and gets Troop Speed; fighters chasing runners; a crowd through a gap in a wall of buildings; workers gathering. For every drawn unit the step between two frames is divided by the unit's normal walking step for that frame time.

## Causes, before the fix

All come from drawing `lerp(cell, next cell, progress)` directly. Jumps over 1.5 walking steps at 60 fps, out of 58,958 unit frames (1,389 in all):

| Cause | Frames | Largest step, cells |
| --- | --- | --- |
| Progress jumps within the same cell and next cell (includes the old AI-311 offset decaying) | 980 | 1.34 |
| Unit starts walking | 113 | 0.61 |
| Fan-out or crowd offset moves on top of the walk | 106 | 1.44 |
| Next path cell changes in the middle of a step | 66 | 0.67 |
| Cell step | 61 | 0.38 |
| Gold gatherer's swing spot at the mine ends and the drawing snaps back | 47 | 1.37 |
| Stopped in the middle of a step | 12 | 0.67 |
| Order change halfway | 4 | 0.52 |

At the uneven rate the largest step was 2.50 cells, one case after a slow frame.

## Fix (presentation only)

- `FirstMatchMotion.Glide` is the last step of a unit's placement. The drawn unit walks toward where it should be at no more than 1.45 times its normal walking speed (pace, Troop Speed and speed auras), through the cells it has passed, so it does not cut a corner it walked around. It replaces the AI-311 offset smoothing.
- Placed at once: first sight (spawn at the door, unload from a ship), back out of the fog, a loaded match, a jump of 3 cells or more. Buildings are not touched.
- The walk clip plays while the drawn unit moves, also when it stands in the rules (stopped mid-step, taking a fan-out spot), and the unit then faces the way it goes.
- No simulation change. Tap areas, rings, bars and combat effects follow the drawn spot.

## Before and after

Same scenes, same seeds. "Step" is the largest drawn step in one frame.

| | 60 fps before | 60 fps after | Uneven before | Uneven after |
| --- | --- | --- | --- | --- |
| Step, in walking steps for that frame time (target 1.5) | 36.27 | 1.45 | 28.18 | 1.45 |
| Step, cells | 1.44 | 0.12 | 2.50 | 1.09 (a 150 ms hitch) |
| Frames over 1.5 | 1,389 | 0 | 952 | 0 |
| Farthest behind the interpolated spot, cells | 2.79 | 2.52 | 2.84 | 2.40 |
| Unit frames more than 1.1 cells behind | not measured | 2.4 % | not measured | 2.1 % |
| Drawn in a blocked cell | 802 | 846 | 406 | 423 |
| Moving without the walk clip (painted kinds) | 124 | 108 | 64 | 52 |

The last row counts only painted units drawn moving. After the fix, all of those frames are the faded gold worker described below.

By scene at 60 fps, largest step in walking steps before and after: single units 28.8 and 1.45, group 27.8 and 1.45, chase 36.3 and 1.45, gap in a wall 26.1 and 1.45, workers 34.5 and 1.45.

**Cost, 1,000 walking units** (editor, Mono): the motion step took 0.16 ms a frame before (`Sample`) and 0.29 ms after (`Sample` and `Glide`). The AI-397 crowd pass is unchanged in the code; this run measured 3.56 ms settled.

**Existing fixtures:** `smooth_motion`, `motion_pause`, `motion_fog`, `motion_reset`, `tap_area`, `gather_clip`, `melee_pileup` and `walk_pop` are green. `melee_pileup` live fight: offset jump 0.042 cells as before, half uncovered 87.3 % open and 83.1 % at the Hall.

## What remains

- **The one-cell limit is not met after a turn-around.** A unit is drawn ahead of its cell, up to the next one. If it is sent the other way late in a step, the two are almost 2 cells apart, and a drawing held to 1.45 walking speeds needs about two seconds to close that. The largest gap was 2.52 cells (2.84 before), 2.4 % of unit frames were more than 1.1 cells behind, and the longest such stretch lasted 1.4 s. The limit could only be met by letting the drawing run faster than the 1.5 target when it is behind.
- Buildings: most "drawn in a blocked cell" frames are units whose simulation route itself crosses a building of their own side, as before. 31 of 58,958 frames at 60 fps (11 of 28,784 uneven) had the drawing in a blocked cell while the unit's cell and next cell were free.
- A gold worker coming out of the mine is drawn with the faint classic sprite for a few frames (108 frames at 60 fps). This is older than this card: `WorkerMotion.Paint` returns "inside the mine" while the fade is under 0.35 and the atlas is skipped.
- Transport unload is covered as "a unit that is removed and added again", not by a scripted ferry trip. Online play is covered by the existing online fixtures and a small-correction check, not by a two-client run.
- Not tried on a phone by a person.

## Checkpoint

**Status:** done, not playtested by a person.

**Branch** `c/ai-415-walk-pop` from `8b0a1cb8`: `07d73707` (fix and fixture), `265319b9` (a paused frame keeps the interpolated spot). Merging into `ai-004-first-unity-match` (at `3442b9a4`) gives one conflict, the `var autoKeys = ...` line in `FirstMatchFixtureVerifier.cs`: keep the newer line and add `VerifyWalkPop(autoKeys);` to it. The merged code has not been run.

**Run** on `265319b9`: `FirstMatchFixtureVerifier.RunOpeningEconomy` exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `walk_pop=1`. 689 pins; 0 changed by this card. Two lines differ from `.tmp/pins-current.txt`, both from cards merged after the base: `AI373_HOME_GUARD` (AI-405 removed `direction=east`) and the Dwarf hall atlas size (AI-399).

**Web build** of `265319b9`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18792676`. `Web.wasm.unityweb` SHA-256 `19f41053cb174e307234127638dd45179245b18984e903bacd14738bfdf34c7b`, `Web.data.unityweb` `c461425a7e320b4f32134f3d1b7e43f764ecd8906086cc35a447dcf56513b929`.

**Browser** (headless Chromium, SwiftShader, 412x915, mouse, about 3 screenshots a second): a selected group walking and being redirected moves a little in each frame with walk poses and no jump out and back. Sheets `unity/Logs/shots3/sheet-walk.png` and `sheet-turn.png`. In a longer match the first raid was captured (`unity/Logs/shots4/sheet-c4.png`): raiders walk in and defenders step out to meet them the same way. A long chase of a fleeing target was not captured in the browser; the fixture covers it. This is not a smoothness test on a phone.

**Next:** the game-playtester orders a group back and forth on a phone and judges the turn-around (the drawing trails for up to about a second and a half).
