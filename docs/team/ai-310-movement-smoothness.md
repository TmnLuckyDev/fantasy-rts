# AI-310 movement smoothness audit (atlas art)

Game Playtester, 2026-12-21. Not committed. Gameplay code untouched.

## Build and environment
- Source: worktree `.tmp/ai-292-web`, branch `c/ai-302b-unity`. HEAD was `eca3a23` when I read the code; a later commit `37919bb` (ai-302j, atlas data only) landed at 16:17:11, 8 s after the wasm mtime, so the measured build is eca3a23 or 37919bb (Unverified which; the runtime C# I cite is the same in both). Code line numbers below are from that tree.
- Served http://127.0.0.1:4259/ ; `Web.wasm.unityweb` mtime 16:17:03, SHA-256 prefix `a1a6bfd87c576991` (taken after the runs; mtime unchanged). Build was not replaced during my runs.
- Layers: Unity Web emulated mobile (Playwright Chromium, SwiftShader software GL, Windows 10.0.19045, 412x839, touch via `touchscreen.tap`, DPR 1 for capture runs and DPR 2 for the first probe). Nothing here is physical Pixel 3.
- Method: wrapped `requestAnimationFrame`, recorded rAF timestamps, and per frame copied the canvas and tracked the unit by blue-pixel centroid (positions in CSS px). Driver `.tmp/ai310-move.mjs`; data and contact sheets in `.tmp/ai-310-shots/{atlas-single,off-single}/` (diag.json, sheet-diag.png). Frame-time runs: `.tmp/ai-310-shots/*dt*`.
- Software GL runs 10-30 fps and is noisy (other agents share the machine), so absolute frame times are not Pixel 3 numbers.

## Facts (sim and render rates)
- Simulation: 20 Hz fixed step, `const float Step=0.05f` (FirstMatchRuntime.cs:14), accumulator loop at :191-192.
- Render: `Application.targetFrameRate=30` (FirstMatchRuntime.cs:73). Observed 29.4-30.0 fps when the machine was unloaded (p50 33.3, p95 50 ms); 17-20 fps under load.
- Positions ARE interpolated between ticks at render rate: RenderUnits computes `progress=(u.movement+accumulator/Step)/Pace` (FirstMatchRuntime.cs:1001) and the lerp is `FirstMatchMotion.Sample` (FirstMatchMotion.cs:22). Measured (n=1 run each, art on and off): a moving unit has a non-zero displacement on every frame (5-11 px/frame at 83-100 ms frames, no zero-displacement frames while walking), not 31 px jumps every 450 ms. Verified played.
- Movement is cell-to-cell: one 8-neighbour step takes `Pace` ticks (Footman 9 = 450 ms, Peasant 8, Knight 7, Scout 5), regardless of step length.

## Findings (ranked by feel impact)

### F1. Diagonal steps are ~1.4x faster than straight steps (speed varies with direction)
- Saw: art off, one footman, SE diagonal then due south: 8.3, 10.6, 9.9, 8.6, 9.2, 9.4 px per ~100 ms frame while diagonal, then 6.6, 7.0, 4.6, 6.2 px per frame while straight. Same on atlas (8.7-10.9 then 5.8-6.6). Ratio about 1.45, i.e. sqrt(2).
- Cause: the sim spends `Pace` ticks per cell step for any of the 8 directions (FirstMatchSimulation.cs:831 `u.movement += ...; if (u.movement < Pace(u)) return;` then step), and the presentation lerps the full cell vector over `Pace` (FirstMatchRuntime.cs:1001, FirstMatchMotion.cs:22).
- Repro: select one Footman, move it to a point down-right of it; watch speed change when the path turns from diagonal to straight.
- Fix options: (a) presentation only: scale `progress` time by 1/step length would change the render-vs-sim agreement (unit would lag or lead logical cell), not recommended; (b) sim: charge `Pace*1.414` (integer 13/9) for diagonal steps. That is a determinism-affecting rules change and needs the specialist and a Quantum parity decision (AI-250 oracle). Needs a decision, not a quick fix.

### F2. Walk cycle is fixed at 600 ms for every kind, not tied to speed or direction
- Cause: `FrameAt(data.clips[clip], now + e.id*.13f)` (FirstMatchAtlasArt.cs:175; FrameAt :133) uses wall clock and the JSON ms list (walk = 6 x 100 ms for Footman, Peasant, Archer, Knight). Unit speed: Footman 2.2 cells/s, Peasant 2.5, Knight 2.9, Scout 4.0, and diagonals x1.41 (F1). So the distance per cycle ranges 1.33 to 2.4 cells (more diagonal). Foot sliding (feet slip against the ground) is certain whenever the speed differs from the speed the bake was drawn for; which speed that is, is for the art owner to confirm (unverified).
- Seen: only that frames advance on time, not distance; foot slide itself is a subjective call and was not judged from pixels at 10-30 fps.
- Also: the phase is not reset when walking starts (offset is `now + id*.13`), so the first walk frame is an arbitrary pose of the cycle. And `e.walking` stays true while a unit waits in a passage queue or is blocked (FirstMatchSimulation.cs:834-841, 868), so it marches in place.
- Fix: drive walk phase by distance, `phase += dist_moved_this_frame / StrideCells`, with StrideCells per kind in the atlas JSON (the art owner tells the number of cells covered by one 6-frame cycle); at minimum scale the clip rate by `Pace` (clipRate = 9/Pace) and hold the idle frame when `rendered` did not move this frame. Reset phase to the contact frame when walking begins.

### F3. Facing flickers on mixed paths, no hysteresis; diagonals always map to E/W
- Cause: `Facing` (FirstMatchAtlasArt.cs:145-152) takes the direction of the single next cell step (`next - logical`, :170) and compares `|sx| >= |sy|` with no memory except the dead zone `sqrMagnitude < .0004` (:147). Camera yaw is 0 (Euler(68,0,0), FirstMatchRuntime.cs:114), so a diagonal step is an exact tie and always goes E/W; an orthogonal vertical step goes N/S. BFS paths mixing diagonal and straight steps (like the SE-then-S path I ran) therefore switch E -> S -> E at every step, every 450 ms, and a unit going up-right then straight up switches E/W <-> N.
- Saw: the south-bound legs showed S-facing frames; the diagonal legs are E facing by code (the contact sheet confirms the S frames; the mixed-path flip was not captured across more than two segments in my runs: partly verified).
- Stop behaviour is good: when `dir` is below the dead zone the previous facing is kept (:147).
- Fix: facing from a smoothed heading, e.g. low-pass the step vectors over the last ~3 steps (about 1.3 s) or the whole remaining path direction, plus hysteresis: keep the current facing unless the new candidate wins by more than 25 degrees (|sx| and |sy| ratio of 1.25) or has held for 150 ms (3 ticks); treat diagonals as the E/W facing and never switch to N/S unless |sy| > 1.25 |sx|.

### F4. Atlas attack clip timing only matches kinds with a 12-tick cooldown
- Cause: `StrikeTicks = 12` is a constant (FirstMatchAtlasArt.cs:25); lines 181-185 assume cooldown jumps to 12 on a hit. Cooldowns in the rules are 17-18 (Archer, heroes), 24 (Crossbowman), 32 (Siege) (FirstMatchRaces.cs rows). For cooldown > 12, `since = Max(0, 12 - cooldown)*50` is 0 so `t = coil` holds the impact frame (wind-up apex) for (cooldown - 12) ticks: 0.3 s to 1 s frozen in the strike pose before recovery plays. Footman (12) is correct. Source-derived; I did not play a ranged fight (Unverified in play).
- Fix: use the kind's cooldown from the rules (`FirstMatchRaces.Of(kind)`'s cooldown) in place of `StrikeTicks`, map clip time to `(cooldownMax - cooldown) / cooldownMax`.

### F5. Old procedural strike FX still stack on the baked clip
- Cause: `FirstMatchCombatFx.Pose` still applies the lunge (squash/stretch `sx=1+.14*l`, translation) for non-melee-swing kinds (FirstMatchCombatFx.cs:201-206) and the hit jiggle `cos(hit*38)` push (:210); Footman and Grunt also get the procedural sword `MeleeSwing` sprite (:343-348). `AtlasArt.Apply` applies `pose.dx/dy/dz/sx/sy` to the art (FirstMatchAtlasArt.cs:192-193), so a baked attack animation gets a second stretch on top. Not verified visually.
- Fix: when `AtlasKind`, zero the lunge scale and skip the MeleeSwing sprite; keep the hit flash. Then the clip alone carries the strike.

### F6 (lower, source-derived, unverified in play). Preview target can change mid-step, giving a pop
- Cause: `NextCell` is recomputed every frame (FirstMatchRuntime.cs:1000, FirstMatchSimulation.cs:851-863) while `progress` keeps counting, so when the preview cell changes inside one 450 ms step (chase target moved, blocker entered or left the next cell, passage queue flips) the unit jumps from `lerp(A,B,p)` to `lerp(A,C,p)`, up to ~1 cell at p~0.9. Most likely in melee chases and crowded pushes. I could not set up a repeatable chase in this run, so rank it Unverified.
- Fix: latch the destination cell at the start of each step (store `next` in the track when `movement == 0` and keep it until the sim step lands), or ease toward the new `desired` with a short (80 ms) critically damped smoothing in `FirstMatchMotion.Sample`.

## Other checks
- Idle -> walk and walk -> idle: no blend. Position starts at full speed on the first frame (progress is linear from 0, FirstMatchMotion.cs:22), the sprite changes clip instantly (FirstMatchAtlasArt.cs:175-187), and arrival stops dead (displacement 4.3 -> 0.6 -> 0.0 in the data). It reads as a snap rather than ease at 20 Hz sim; a short lead-in is a polish item.
- Group jitter: not measured from pixels (two-unit blob tracking was unreliable); source shows there is no separation or steering in presentation, so groups are lerped cell-to-cell and any overlap is the sim's cell logic. Unverified.
- Death clip: `TryDeath`/`PaintDeath` (FirstMatchAtlasArt.cs:220-235) play on a ghost by time (600 ms, 5 x 120 ms) from the facing of the last frame; not captured. Unverified.
- Frame time while moving, same build, 8 s windows, DPR 2 software GL: atlas on p50/p95/p99 = 50/66.7/99.9, 50/66.7/66.8 (19.8-20.4 fps); art off 50/83/100 (19.6-19.8 fps). Later pairs: atlas 33.3/49.9/50 (29.4 fps) and off 33.3/50/50 (29.8 fps), but another off run measured 17.6 fps (p50 50, p95 116.6). Machine load varied between runs more than the art did, so there is no measurable ratio between art on and off; the atlas does not add visible frame time here (not a Pixel 3 result).

## Ranked fix list (feel gain per effort)
1. Facing hysteresis and heading smoothing (F3): small, presentation only, removes the most visible per-step flip.
2. Walk phase tied to distance moved (and held when not moving, reset on start) (F2): presentation only, removes foot slide and in-place marching.
3. Latch the step destination or smooth the rendered position (F6): presentation only, removes pops in chases and crowds.
4. Equalise diagonal speed (F1): biggest visible speed inconsistency but changes sim rules; needs a decision (rules specialist, determinism, Quantum parity).
5. Attack clip from the kind's cooldown (F4) and drop the stacked procedural lunge/swing when atlas is on (F5): fixes ranged/siege/hero strike poses.
6. Short idle-to-walk lead-in (2 frames, ~100 ms ease of the rendered speed) and walk-to-idle settle.

## Pending / unverified
- Pixel 3 or any physical device: all gates Pending. Render pacing with `targetFrameRate=30` on WebGL was only seen under software GL.
- Group movement, attack and death clip alignment, pops in chases: no actual-played evidence.
- Evidence: `.tmp/ai-310-shots/` (sheet-diag.png contact sheets, diag.json rAF + centroid data, sel/after-diag screenshots, `run-*.log`).
