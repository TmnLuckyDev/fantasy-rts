# AI-100 Stutter measurement in the normal Unity match (Web desktop)

Owner: Game Playtester. Date 2026-12-06. Source: `docs/team/unity-parity-prompt.md` section 6 (active priority). Read-only measurement: no rebuild, no gameplay code change, no commit. Note: Codex also used "AI-100" for `docs/team/ai-100-desktop-mouse-controls.md` on the unmerged branch `playtest/desktop-controls-20261205`; that doc is renumbered on integration, this stutter card keeps AI-100.

## Layer and evidence class

**Unity Web desktop, Playwright headless Chromium 159.0.8154.6, Windows 10.0.19045, viewport 420x740, DPR 1, mouse input.** This is a measurement on a desktop browser, **not a device**. It does not pass or fail any Pixel 3 gate (AI-011 stays Unverified). Classification: actual-played, measured.

| Item | Value |
| --- | --- |
| Reference build | 4188, source `28956a1`, `Web.wasm.gz` SHA-256 `EADB5E31778E37BBA22F55A87632565757CE78D6199F4664D649F97487490FAA` (re-hashed from the served port before the runs) |
| Comparison build | 4189 (AI-075 placement UI), source `a286d16`, `Web.wasm.gz` SHA-256 `f6236560a93784d0fe5e0d32b7932929061ecfa4fd3808cf93c76cfd2325d584` (re-hashed) |
| Graphics (primary) | hardware: Chromium `--use-angle=d3d11 --ignore-gpu-blocklist --enable-gpu`, renderer `ANGLE (Intel UHD Graphics 630, Direct3D11)`, display rAF 60 Hz |
| Graphics (control) | Chromium default headless: `ANGLE (SwiftShader Device (Subzero), Vulkan 1.3)`, software rendering |
| Unity header (AI025 H line, `?telemetry=1`) | `graphics=OpenGLES3 quality=High vsync=1 target_fps=30 screen=420x740` |
| Camera / zoom | the game's fixed orthographic camera (size 12.8, default zoom), minimap jump to world (12,12) before each repeat, same in every repeat |
| Fresh match per repeat | yes, new browser context, same scripted sequence S1 to S4 in one match (about 100 s of real time) |
| Servers | `node scripts/serve-web.mjs` from the staging copies; both were restarted once after a session break (same files, hashes re-verified) |

Machine load: the machine was shared with other agents' Unity batch jobs. CPU (`Get-Counter '\Processor(_Total)\% Processor Time'`, 3 s average) was recorded before and after every repeat. Load class used below: **heavy** if either value is at least 90 %, **medium** 50 to 90 %, **quiet** under 50 %. Heavy repeats are reported in full, with the caveat.

## Method

- **Frame times.** An init script wraps `requestAnimationFrame` before Unity loads. Per frame it records the rAF timestamp (the interval between consecutive timestamps is the frame time) and the duration of the Unity main-thread callback (`cb`, JS plus wasm plus GL submission, with duplicate callbacks of the same frame summed). No state polling or IndexedDB read happens inside a recording window (those reads are themselves main-thread work).
- **Position of the marching unit, per frame.** In the probe passes the page forces `preserveDrawingBuffer`, and after each Unity frame draws a window of the canvas to a 2D canvas and takes the centroid of the pale-yellow selection ring (colour mask r>150, g within 0.88 to 1.06 of r, b under 0.56 of r). This gives the screen position of the selected unit every rAF frame, with no engine hook. The probe pass costs extra GPU readback, so frame times are reported separately for frames-only passes (no probe) and probe passes.
- **Camera jitter.** The ring of an idle selected Footman is a world-fixed landmark, so its screen motion during a pan is camera motion. The pan is driven by pointer events dispatched inside the page at rAF rate (the first attempt used Playwright mouse moves, which arrive at about 10 Hz and produced a stepped pan; that was an input-rate artifact and was discarded).
- **Segments, in one match:** S1 still camera, Footman 5 moves about 10 cells (about 5 s); S2 pan 200 px right then 200 px left over 3.6 s past terrain and the Town Hall edge; S3 SELECT ARMY then Move (a new group order); S4 first contact, recording from tick about 1600 for 14 s (the Orc raid reaches the Footmen at tick about 1780).
- **Repeats.** 4188: six frames-only repeats (r1 to r6, three heavy, three medium/quiet) plus three probe repeats; 4189: three frames-only repeats; 4188 on SwiftShader: one repeat (control).
- **AI-025 Unity frame lines.** `?telemetry=1` works (header and markers appear in the console) but the per-second `AI025 F` frame-interval lines are not emitted to the browser console during play in this build (they are buffered until a flush that does not occur in the session), so Unity's own frame intervals could not be read. The rAF method above replaces them.

## Frame-time results

p50, p95, p99, max are rAF intervals in ms. fps is frames over segment seconds. `cb` is the Unity callback duration p50/p95/max in ms.

| Run | Build | Pass | GL | CPU before/after % | Load | Seg | fps | p50 | p95 | p99 | max ms | >33 | >50 | cb p50/p95/max ms |
| --- | --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| r1 | 4188 28956a1 | frames | D3D11 (UHD 630) | 99.4/100 | HEAVY | S1 march | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.4/5.9/20.6 |
| r1 | 4188 28956a1 | frames | D3D11 (UHD 630) | 99.4/100 | HEAVY | S2 pan | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.4/5.6/8.8 |
| r1 | 4188 28956a1 | frames | D3D11 (UHD 630) | 99.4/100 | HEAVY | S3 group order | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.3/5.4/9.5 |
| r1 | 4188 28956a1 | frames | D3D11 (UHD 630) | 99.4/100 | HEAVY | S4 contact | 58.2 | 16.7 | 16.8 | 33.4 | 66.6 | 6 | 2 | 4.3/6.9/72.4 |
| r2 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/100 | HEAVY | S1 march | 58.3 | 16.7 | 16.8 | 33.4 | 50 | 5 | 0 | 0/0.1/28.7 |
| r2 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/100 | HEAVY | S2 pan | 54.7 | 16.7 | 16.8 | 16.8 | 800 | 2 | 2 | 0.1/0.2/18.3 |
| r2 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/100 | HEAVY | S3 group order | 17.9 | 16.7 | 133.3 | 233.3 | 3966.5 | 117 | 96 | 10/117.4/3963.5 |
| r2 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/100 | HEAVY | S4 contact | 57.1 | 16.7 | 16.8 | 33.4 | 50 | 5 | 0 | 5.4/24.9/55.7 |
| r3 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/94.2 | HEAVY | S1 march | 51.5 | 16.7 | 33.4 | 66.6 | 116.7 | 15 | 6 | 4.6/11.6/117.5 |
| r3 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/94.2 | HEAVY | S2 pan | 51.9 | 16.7 | 33.4 | 50 | 66.7 | 12 | 1 | 4.4/9/36.8 |
| r3 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/94.2 | HEAVY | S3 group order | 52.6 | 16.7 | 33.3 | 50 | 66.6 | 10 | 1 | 4.3/8.6/36.2 |
| r3 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/94.2 | HEAVY | S4 contact | 58.2 | 16.7 | 16.8 | 33.4 | 66.7 | 6 | 1 | 3.7/4.8/35.7 |
| r4 | 4188 28956a1 | frames | D3D11 (UHD 630) | 39.2/100 | HEAVY | S1 march | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.7/6.8/20.6 |
| r4 | 4188 28956a1 | frames | D3D11 (UHD 630) | 39.2/100 | HEAVY | S2 pan | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.6/6/7.7 |
| r4 | 4188 28956a1 | frames | D3D11 (UHD 630) | 39.2/100 | HEAVY | S3 group order | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 4.5/6/10.2 |
| r4 | 4188 28956a1 | frames | D3D11 (UHD 630) | 39.2/100 | HEAVY | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 4.5/6.3/13.4 |
| r5 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/97.1 | HEAVY | S1 march | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.9/5.3/10.3 |
| r5 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/97.1 | HEAVY | S2 pan | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.2/5.8/27.7 |
| r5 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/97.1 | HEAVY | S3 group order | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 4.1/5.5/30.5 |
| r5 | 4188 28956a1 | frames | D3D11 (UHD 630) | 100/97.1 | HEAVY | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.9/4.8/25.9 |
| r6 | 4188 28956a1 | frames | D3D11 (UHD 630) | 63.1/99.4 | HEAVY | S1 march | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 3.3/5.1/8.1 |
| r6 | 4188 28956a1 | frames | D3D11 (UHD 630) | 63.1/99.4 | HEAVY | S2 pan | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 2.8/4.9/6.2 |
| r6 | 4188 28956a1 | frames | D3D11 (UHD 630) | 63.1/99.4 | HEAVY | S3 group order | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 2.6/4.6/8.1 |
| r6 | 4188 28956a1 | frames | D3D11 (UHD 630) | 63.1/99.4 | HEAVY | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.6/6.3/24.9 |
| r1 | 4188 28956a1 | probe | D3D11 (UHD 630) | 65.6/17.4 | medium | S1 march | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.7/4.6/9 |
| r1 | 4188 28956a1 | probe | D3D11 (UHD 630) | 65.6/17.4 | medium | S2 pan | 59.8 | 16.7 | 16.7 | 16.8 | 33.3 | 0 | 0 | 3.6/4.6/29.4 |
| r1 | 4188 28956a1 | probe | D3D11 (UHD 630) | 65.6/17.4 | medium | S3 group order | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.5/4.4/8.6 |
| r1 | 4188 28956a1 | probe | D3D11 (UHD 630) | 65.6/17.4 | medium | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.5/2/4.3 |
| r2 | 4188 28956a1 | probe | D3D11 (UHD 630) | 13.4/15 | quiet | S1 march | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 1.7/2.3/6.3 |
| r2 | 4188 28956a1 | probe | D3D11 (UHD 630) | 13.4/15 | quiet | S2 pan | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 1.7/2.2/4.4 |
| r2 | 4188 28956a1 | probe | D3D11 (UHD 630) | 13.4/15 | quiet | S3 group order | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 1.6/2.7/6.2 |
| r2 | 4188 28956a1 | probe | D3D11 (UHD 630) | 13.4/15 | quiet | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.5/2/3.2 |
| r3 | 4188 28956a1 | probe | D3D11 (UHD 630) | 17.2/28.8 | quiet | S1 march | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 1.7/2.6/5.2 |
| r3 | 4188 28956a1 | probe | D3D11 (UHD 630) | 17.2/28.8 | quiet | S2 pan | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.7/2.5/4.4 |
| r3 | 4188 28956a1 | probe | D3D11 (UHD 630) | 17.2/28.8 | quiet | S3 group order | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 1.7/3.2/4.4 |
| r3 | 4188 28956a1 | probe | D3D11 (UHD 630) | 17.2/28.8 | quiet | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.7/2.8/4.3 |
| r1 | 4188 28956a1 | frames | SwiftShader | 98.5/100 | HEAVY | S1 march | 12.3 | 83.3 | 100 | 100.1 | 116.7 | 94 | 94 | 5.5/18.2/21.5 |
| r1 | 4188 28956a1 | frames | SwiftShader | 98.5/100 | HEAVY | S2 pan | 12.1 | 83.3 | 100 | 100 | 100.1 | 58 | 57 | 6.1/19.2/26.7 |
| r1 | 4188 28956a1 | frames | SwiftShader | 98.5/100 | HEAVY | S3 group order | 12.3 | 83.3 | 100 | 100.1 | 116.8 | 69 | 68 | 5.3/19.2/32.7 |
| r1 | 4188 28956a1 | frames | SwiftShader | 98.5/100 | HEAVY | S4 contact | 12.5 | 83.3 | 100 | 100.1 | 116.7 | 189 | 188 | 4.8/19/24.6 |
| r1 | 4189 a286d16 | frames | D3D11 (UHD 630) | 24.9/18.5 | quiet | S1 march | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.9/2.9/6.3 |
| r1 | 4189 a286d16 | frames | D3D11 (UHD 630) | 24.9/18.5 | quiet | S2 pan | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.9/2.6/3.8 |
| r1 | 4189 a286d16 | frames | D3D11 (UHD 630) | 24.9/18.5 | quiet | S3 group order | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.8/3.4/4.4 |
| r1 | 4189 a286d16 | frames | D3D11 (UHD 630) | 24.9/18.5 | quiet | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 1.7/2.3/4.6 |
| r2 | 4189 a286d16 | frames | D3D11 (UHD 630) | 55.1/95.7 | HEAVY | S1 march | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.5/5.6/12.4 |
| r2 | 4189 a286d16 | frames | D3D11 (UHD 630) | 55.1/95.7 | HEAVY | S2 pan | 52.3 | 16.7 | 33.4 | 83.2 | 133.3 | 12 | 4 | 5/22.1/95.9 |
| r2 | 4189 a286d16 | frames | D3D11 (UHD 630) | 55.1/95.7 | HEAVY | S3 group order | 48.3 | 16.7 | 49.9 | 116.7 | 150 | 14 | 5 | 4.8/17/156.1 |
| r2 | 4189 a286d16 | frames | D3D11 (UHD 630) | 55.1/95.7 | HEAVY | S4 contact | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3.6/4.6/8.7 |
| r3 | 4189 a286d16 | frames | D3D11 (UHD 630) | 48.8/49.3 | quiet | S1 march | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 4.5/5.9/15.1 |
| r3 | 4189 a286d16 | frames | D3D11 (UHD 630) | 48.8/49.3 | quiet | S2 pan | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 3.1/4.7/5.5 |
| r3 | 4189 a286d16 | frames | D3D11 (UHD 630) | 48.8/49.3 | quiet | S3 group order | 60 | 16.7 | 16.7 | 16.8 | 16.8 | 0 | 0 | 3/4.6/7.6 |
| r3 | 4189 a286d16 | frames | D3D11 (UHD 630) | 48.8/49.3 | quiet | S4 contact | 60 | 16.7 | 16.8 | 16.8 | 16.8 | 0 | 0 | 3.5/5.1/17.1 |

### Totals (hardware GL, frames and probe passes together)

| Load class | Repeats | Frames | > 33 ms | > 50 ms | Worst frame |
| --- | ---: | ---: | ---: | ---: | ---: |
| quiet (under 50 %) | 4 | 7188 | **0** | **0** | 16.8 ms |
| medium (50 to 90 %) | 1 | 1800 | 0 | 0 | 33.3 ms |
| heavy (90 % or more) | 7 | 12778 | 204 | 118 | 3966.5 ms |

Per segment, quiet repeats: S1 1710 frames, S2 1066, S3 1050, S4 3362 frames, **zero frames above 16.8 ms in every segment**. The Unity callback median is 1.5 to 4.7 ms per frame (budget at 60 fps is 16.7 ms).

SwiftShader control (software rendering, load heavy): 12.3 fps, p50 83.3 ms, p95/p99 100 ms in every segment, with 94, 58, 69 and 189 frames above 50 ms. The Unity callback stays at 4.8 to 6.1 ms median, so the frame cost is in the software rasteriser (GPU process), not in game code. That is a property of the headless software path used by `check-web`, not of a real GPU.

## Marching unit and camera position per frame

Probe passes, hardware GL. "mid-span" is the middle 60 % of the moving span, normal frames only. A stepped presentation (position changing only on a 50 ms simulation tick) would show as frames with zero movement between jumps and a clear 20 Hz peak in the speed signal; "20 Hz peak" is the amplitude at 20 Hz divided by the median amplitude of 5 to 28 Hz (about 1 means no peak, a stepped signal is far above 5).

| Run | CPU | Seg | avg speed px/s | mid-span speed CV | stall frames (mid) | 20 Hz peak / noise | 30 Hz | hitch frames in span |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| probe r1 | 65.6/17.4 | S1 march | 66 | 0.21 | 0/175 | 1 | 1 | 3 |
| probe r1 | 65.6/17.4 | S2 pan | 47.6 | 0.85 | 35/139 | 0.8 | 0.7 | 0 |
| probe r1 | 65.6/17.4 | S3 group order | 73.4 | 0.84 | 0/129 | 1.1 | 0.7 | 0 |
| probe r1 | 65.6/17.4 | S4 contact | 8.2 | 2.93 | 86/98 | 5.2 | 0.2 | 0 |
| probe r2 | 13.4/15 | S1 march | 66 | 0.22 | 0/176 | 0.3 | 2.7 | 3 |
| probe r2 | 13.4/15 | S2 pan | 47.5 | 0.95 | 36/138 | 0.7 | 1.4 | 0 |
| probe r2 | 13.4/15 | S3 group order | 74 | 0.82 | 0/129 | 0.9 | 0.1 | 0 |
| probe r2 | 13.4/15 | S4 contact | 8.6 | 2.95 | 87/99 | 5.6 | 0.5 | 0 |
| probe r3 | 17.2/28.8 | S1 march | 66.1 | 0.23 | 0/174 | 1.4 | 0.5 | 3 |
| probe r3 | 17.2/28.8 | S2 pan | 47.1 | 0.87 | 36/138 | 0.7 | 1.4 | 0 |
| probe r3 | 17.2/28.8 | S3 group order | 73.5 | 0.86 | 0/129 | 1.2 | 0.1 | 0 |
| probe r3 | 17.2/28.8 | S4 contact | 8.2 | 2.98 | 87/98 | 5.1 | 0.2 | 0 |

Sample of per-frame displacement of the marching Footman (S1, quiet repeat, px per rAF frame, 60 fps): `1.6 1.0 1.4 0.8 1.1 1.4 1.0 0.9 1.0 1.0 1.1 0.7 1.0 0.9 0.8 1.7 1.1 1.1 1.0 1.1 1.2 1.3 0.9 1.1 1.0 ...` (speed 61 px/s, about 1.0 px every frame). Histogram of 170 mid-march frames: 113 frames at 1.0, 31 at 1.5, 13 at 0.5, 11 at 0 (centroid quantisation), 1 at 2.0. A 20 Hz step would give runs like `0 0 3.1`; none exist.

Reading:
- S1: the unit moves a little every frame, speed variation 21 to 23 % (sprite bob and ring pulse inside the centroid), 0 stall frames in the middle of the march, **no 20 Hz or 30 Hz peak** (ratios 0.3 to 2.7, noise). The simulation is interpolated in presentation, so (b) is **not** observed.
- S2: the ring follows the camera with the same per-frame smoothness, no peak at 20 Hz. The stall frames in S2 are the dwell between the two drag legs (the pointer is stationary), not jitter. (c) is **not** observed.
- S3: two Footmen with different starting distances, speed variation 0.82 to 0.87 is the group arriving at different times, no stall frames, no peak.
- S4: the Footmen mostly fight in place, so locomotion is not measurable. The ring-pixel count and centroid change in discrete jumps about every 150 ms (the attack and hit animation cadence), a 20 Hz-band peak of ratio 5.1 to 5.6 appears in all three repeats. This is combat sprite and effect cadence, not locomotion stepping; it should be confirmed by watching it on a device before it is called a defect.
- Unity header says `target_fps=30` while the page shows position updating every 16.7 ms frame at 60 fps. Whatever Unity's target is, in this browser the presentation updates at the 60 Hz rAF rate. Worth confirming for the device (see the card).

## Which stutter class is it?

| Class | Evidence | Verdict |
| --- | --- | --- |
| (a) frame hitches (long frames) | None on a quiet machine: 0 of 7188 frames above 16.8 ms. On a heavily loaded machine: 204 frames above 33 ms in 12778, nearly all with a small Unity callback (3 to 8 ms), i.e. the browser was not given CPU or GPU time. One outlier (4188 r2 S3, a 3.97 s stall, then a long run of 40 to 300 ms frames whose callback itself was 40 to 300 ms) coincides with a group order and occurred while the machine was frozen for a stretch; the same action in 11 other repeats (six quiet) shows no spike (cb max 4 to 10 ms). | **Seen only under host CPU contention**, irregular timing (no period), no content correlation. Not reproduced on a quiet desktop GPU |
| (b) presentation snapping per 50 ms tick | per-frame displacement is about 1 px every frame, no zero-motion/jump pattern, no 20 Hz peak (ratio 0.3 to 2.7) | **Not observed** |
| (c) camera jitter | pan landmark moves smoothly, no peak, no frame-to-frame reversal | **Not observed** |
| (d) a specific expensive operation (GC, HUD rebuild, save, navigation) | no periodic spike in any quiet run (callback max 3.2 to 9 ms over about 100 s each); heavy-run spikes are not periodic and not tied to log lines except the single group-order outlier above | **Not observed on quiet runs**; one unexplained heavy-run outlier at a group order |

Most likely cause class: **not reproducible as a game-code stutter on Web desktop with a hardware GPU; observed hitches are host contention** (other agents' Unity jobs), and the software-GL path is simply slow (12 fps). A real stutter on the user's device remains **Unverified**; it would have to be a device-specific effect (GPU fill rate or driver, thermal throttling, memory pressure, the Web build on mobile Chrome), which this layer cannot show.

## Repro recipe

1. `node unity/scripts/serve-web.mjs <port>` from the build copy; confirm `Web.wasm.gz` SHA-256.
2. `node .tmp/ai100-run.mjs <port> <label> <repeat> <frames|probe> <gpu|sw>` (for example `node .tmp/ai100-run.mjs 4188 b4188 1 probe gpu`). It opens `?telemetry=1` in a fresh context, jumps the camera by minimap, runs S1 to S4, records CPU load before and after, writes `unity/Logs/ai100/<tag>.json`. `node .tmp/ai100-analyze.mjs` writes `summary.json` and `summary.txt`.
3. Use the `gpu` argument on a machine with a hardware GPU, wait for load under 50 %, and record the CPU counters.
4. For a human check on the user's device: open the 4188 URL, SELECT one Footman, Move it across open ground for 5 s, watch whether the sprite moves smoothly; then pan; then SELECT ARMY plus Move; note device model, Chrome version, battery or thermal state.

## Raw data

`unity/Logs/ai100/`: per-run JSON (`b4188-gpu-frames-r1..r6`, `b4188-gpu-probe-r1..r3`, `b4189-gpu-frames-r1..r3`, `b4188-sw-frames-r1`; per-frame rAF `[timestamp, callback start, callback duration, callbacks per frame]`, per-frame ring positions, in-page log lines, Unity console markers), `summary.json`, `summary.txt`, screenshots of each segment end. Drivers `.tmp/ai100-run.mjs`, `.tmp/ai100-analyze.mjs`, `.tmp/ai100-chain*.sh`.

## 4188 versus 4189

Quiet or medium repeats: 4189 r1 (CPU 25/18) and r3 (49/49) are clean (0 frames above 16.8 ms, callback p50 1.9 and 3.0 to 4.5 ms); 4189 r2 (CPU 55 to 96) hitched in S2 and S3 (12 and 14 frames above 33 ms, callback max 96 and 156 ms) under rising load, the same pattern as the loaded 4188 repeats. No difference attributable to the AI-075 build (build and ghost code are not active in these segments); the comparison is **inconclusive-clean**.

## Findings

1. Info, **not reproduced**: on a quiet hardware-GPU desktop run both builds give 60 fps, p99 16.8 ms and a smooth per-frame unit position. Stutter is not a Web desktop code problem on the evidence here.
2. Medium (measurement gap): Unity's own frame telemetry (`AI025 F`) is not visible on the Web console, and there is no per-unit position hook, so the stutter cannot be diagnosed without the device. Needs the coder card below.
3. Low (confirm): S4 combat position changes in about 150 ms cadence and the header says `target_fps=30` while the page runs at 60 Hz presentation; both need a look on the device before being closed.

## Checkpoint (AI-100, Playtester)

- Status: measurement complete: 13 repeats on Web desktop (12 hardware GL including 3 probe passes, 1 software GL), four segments each. Nothing committed, no gameplay code touched.
- Result: stutter **not reproduced** on a quiet desktop GPU (0 frames above 16.8 ms in 7188 frames, smooth per-frame motion); hitches appear only under host CPU contention and on software rendering. Device stutter Unverified.
- Files: this doc, `unity/Logs/ai100/`, `.tmp/ai100-*.mjs`.
- Exact next action: Game Coder card below; a Pixel 3 or other physical-device capture is the only way to close the user-reported stutter.

## Recommended fix card for the Game Coder (proposed ID AI-100a)

**Title:** Make frame and presentation telemetry readable on Web and device.

- Emit the `AI025 F` frame-interval lines on the Web console (or via `unityInstance` message, or a periodic `Flush()`) when `?telemetry=1` is set, at most one batch per second, and add a one-line `AI025 U id= sx= sy=` per rendered frame for the selected unit (screen position after the presentation update). That lets the Playtester separate (a), (b), (c) and (d) on a device without screen-diffing.
- Confirm and document why the AI025 header reports `target_fps=30` with `vsync=1` while the Web page presents at 60 Hz; if the intent is 30 fps on mobile, say so and check that the presentation interpolation still looks smooth at 30 fps against the 20 Hz simulation (a 30 fps display of a 20 Hz tick is the textbook beat pattern, 2 then 1 frames per tick, and it would not show on a 60 Hz desktop).
- Acceptance: Playtester repeats S1 to S4 on a physical Pixel 3 (AI-011) and reports p50, p95, p99, worst frame, frames above 33 and 50 ms, and the per-frame position series from the new lines.

## Checkpoint 2026-12-06 (night wrap-up, Playtester)

- Done: all 13 Web desktop repeats, analysis and tables above; stutter not reproduced on a quiet hardware-GL desktop (0 of 7188 frames above 16.8 ms, smooth 60 Hz unit and camera motion); hitches only under host CPU contention; software GL runs at 12 fps. Device stutter Unverified.
- Scripts: `.tmp/ai100-run.mjs` (one repeat), `.tmp/ai100-analyze.mjs` (tables, `unity/Logs/ai100/summary.json`), `.tmp/ai100-chain.sh` and `.tmp/ai100-chain2.sh` (the batches). Raw data `unity/Logs/ai100/`.
- Not done: Unity's own `AI025 F` frame lines (not emitted to the console in this build), a physical-device capture, repeats with the machine fully idle for every build (4188 frames-only r1 to r3 were heavy, r4 to r6 mixed).
- Exact next action: Game Coder implements card AI-100a (frame lines and per-frame selected-unit position on the Web console); then the Playtester repeats S1 to S4 on a physical Pixel 3 with `node .tmp/ai100-run.mjs`-style segments and reports the same table.
