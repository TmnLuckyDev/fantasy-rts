# AI-302b brief: 3D-to-sprite toolchain spike (one Human Footman)

Assignment: AI-302b. Brief author: Art Director, 2026-12-21. Implementer: Codex Game Coder or Claude game-coder. Reviewers: Art Director (look), game-playtester (frame time and bytes), game-architect (Unity integration).
Depends on: [art-bible-wave2.md](art-bible-wave2.md) (all numbers), [art-provenance.md](art-provenance.md) (register), D-302-01..04 in [ai-302-art-wave-2-plan.md](ai-302-art-wave-2-plan.md).
Presentation only: no sim, fixture pin or save changes. Hard time-box: 3 working days; stop and report if a gate fails twice.

## 1. Goal

Prove, with one unit, that this chain works and fits the budget:
Blender model and rig (low-poly Human Footman) -> scripted headless bake -> sprite sheet + team mask + metadata -> Unity import as one atlas behind a presentation flag -> 40 Footmen on screen within the frame budget, with the team mask working and the art-bible tests passing.

Out of scope: other units, buildings, FX, final art quality beyond the gates below, real-time 3D, shader work beyond one sprite shader.

## 2. Prerequisites

1. **Install Blender 4.5 LTS** (the 4.5 long-term-support series, supported until mid 2027). Use the latest 4.5.x patch release available from blender.org on install day (do not use 4.4, 5.x or a daily build). Record the exact version string from `blender --version` in the provenance row and in `art-src/TOOLCHAIN.md`. Install the portable ZIP (no installer, no Steam) to `C:\tools\blender-4.5.x\` and call it by full path. Never upgrade mid-wave. Blender is not installed on this machine yet (D-302 notes); the user or coordinator approves the install, the agent must not install software without that approval. I could not verify the exact latest 4.5.x patch number here; the implementer must check blender.org and record it.
2. Python 3.11 or newer on PATH for the post-process step, with Pillow and numpy in a venv under `art-src/.venv` (run with `python -I`).
3. Unity 6000.6.5f1 (current project). Baseline numbers from AI-265: compressed player 15,008,758 bytes, First Land 33.4 ms median / 50.1 ms p95 at 412 x 915 (Pixel 7 emulation, DPR 1).
4. Decide a repo layout (create only these):
   - `art-src/human/footman/` : `footman.blend`, `footman_albedo.png` (hand-painted), `bake_config.json`
   - `art-src/tools/bake_unit.py` (runs inside Blender), `art-src/tools/postprocess.py` (system Python), `art-src/tools/run_bake.ps1`
   - `unity/Assets/AshAndIron/Art/Human/` : `human_atlas.png`, `human_atlas_mask.png`, `human_atlas.json`
   - `unity/Assets/AshAndIron/Runtime/` : new `SpriteAtlasUnitArt.cs` and one sprite shader (names are suggestions).

## 3. Deliverable A: Footman model and rig

Per bible sections 2, 3, 6:
- Human shape family: squared helm with a crest block, big rectangular shoulders, tall rectangular tabard (team mask), rectangular kite or heater shield on the left arm, sword in the right hand. Hands 1.6x, sword at least 1.0x body height, head about 31 percent of height.
- 900 to 1500 tris, one 256 x 256 hand-painted albedo, 3-step ramp painting rule, a second flat "mask id" material (R = tabard, G = tabard trim and shield rim, B = none for the Footman except an ember glow on a small brazier-style crest rune).
- Rig: 24 bones at most, a reusable humanoid-medium armature named `ai_humanoid_m`.
- Actions: `idle` (4 frames), `walk` (6, looping), `attack` (5: wind-up 2, strike 1, recover 2), `death` (5), exact per bible 8. Actions are Blender Actions with frame ranges stored in `bake_config.json`.
- Texture painting: by hand in Blender Texture Paint or an external painter. AI may supply only a concept image or a texture base that is repainted (D-302-04); record everything in the provenance row `A2-0001`.

## 4. Deliverable B: scripted headless bake

Command (PowerShell):

```
& "C:\tools\blender-4.5.x\blender.exe" -b "art-src\human\footman\footman.blend" --python "art-src\tools\bake_unit.py" -- --config "art-src\human\footman\bake_config.json" --out ".tmp\ai302b\raw"
python -I art-src\tools\postprocess.py --in .tmp\ai302b\raw --config art-src\human\footman\bake_config.json --out unity\Assets\AshAndIron\Art\Human
```

### 4.1 `bake_config.json` (shape)

```
{
  "unit": "human_footman",
  "cell": 64, "supersample": 4, "px_per_m": 40,
  "pitch_deg": 40, "facings": [{"name":"S","yaw":0},{"name":"E","yaw":90},{"name":"N","yaw":180}],
  "mirror": {"W": "E"},
  "key_light": {"azimuth_deg": 315, "elevation_deg": 50},
  "pivot_px": [32, 56], "padding": 2,
  "clips": [
    {"name":"idle","action":"idle","frames":4,"ms":[200,200,200,200],"loop":true},
    {"name":"walk","action":"walk","frames":6,"ms":[100,100,100,100,100,100],"loop":true},
    {"name":"attack","action":"attack","frames":5,"ms":[120,120,60,100,140],"loop":false,"impact_frame":2},
    {"name":"death","action":"death","frames":5,"ms":[120,120,120,120,120],"loop":false}
  ],
  "palette_colors": 32, "outline_hex": "#1B1410", "outline_alpha": 0.85
}
```

### 4.2 `bake_unit.py` outline (runs in Blender, deterministic, no UI)

```
1. parse args after "--"; load config; scene = bpy.context.scene
2. scene.render.engine = 'BLENDER_WORKBENCH'  # deterministic, needs no GPU
   scene.render.film_transparent = True; resolution = cell * supersample (256 x 256)
   scene.display.shading: light='FLAT', color_type='TEXTURE', show_shadows=False, show_cavity=False
   scene.view_settings.view_transform = 'Standard'; look = 'None'; dither_intensity = 0
3. camera: new orthographic camera; ortho_scale = cell / px_per_m (1.6 m); rotation_euler.x = radians(90 - pitch_deg)
   position along the camera axis 10 m from the origin target at (0, 0, cell_height_offset) so that world origin (feet) projects to pivot_px
   (compute offset: shift_y = (cell_h/2 - pivot_y) / px_per_m ... verified by a debug render of a 1 m marker cube)
4. for each facing: rotate the root empty "rig_root" by yaw (keep the camera fixed so the key light stays upper left)
   for each clip: set scene.frame_start/end from the action, assign armature.animation_data.action
     for each frame index i (evenly sampled, loop clips exclude the duplicate last frame):
        scene.frame_set(f); render three passes by switching the material override:
          pass "albedo": FLAT + TEXTURE  -> raw/<unit>_<facing>_<clip>_<i>_albedo.png
          pass "shade":  material override = neutral grey, display.light = 'STUDIO' with a custom studio light matching the key (azimuth 315, elevation 50), shadows off -> ..._shade.png
          pass "mask":   swap to mask-id material (R/G/B flat emission), FLAT + 'MATERIAL' colour, no AA (set filter_size = 0) -> ..._mask.png
5. write raw/manifest.json: for every frame: facing, clip, index, ms, filenames, bounding box of alpha, frame hash
6. exit code non-zero on any error (missing action, empty frame, NaN)
```

Notes: Workbench has no real colour-managed light model; the separate shade pass is intentional so `postprocess.py` can quantise lighting into the art bible's 3-step ramp. If Workbench's STUDIO light cannot be aimed (lights are limited to studio presets and a custom `StudioLight`), fallback is to render the shade pass with a matcap whose lighting is baked from upper-left (a 256 x 256 grey matcap image stored in `art-src/tools/matcap_ul.png`), which is deterministic. The spike must pick one and document it.

### 4.3 `postprocess.py` outline (system Python, Pillow and numpy)

```
1. load manifest; for each frame: albedo, shade, mask at 256 -> downsample to 64 (box filter, premultiplied alpha)
2. shade -> quantise luminance to 3 steps (thresholds 0.38 / 0.62) with rim: pixels whose upper-left neighbour (-1,-1) in alpha is empty get the rim step
3. colour = albedo * ramp(shade_step); rim = lighten 15 percent
4. outline: dilate alpha by 1 px; the new ring pixels become outline colour at outline_alpha
5. mask: R, G, B channels from mask pass (threshold 0.5 -> hard, then 1 px soft edge); alpha channel = final sprite alpha
6. edge bleed: transparent pixels adjacent to opaque get the neighbour colour at alpha 0
7. build mirrored W facing metadata only (mirroring happens at runtime via flipX; do not duplicate pixels)
8. quantise colour atlas to config.palette_colors (Pillow Image.quantize, method=FASTOCTREE or median cut, dither off) -> 8-bit PNG with alpha (PNG8 + tRNS) 
9. pack frames: rows by clip, columns by facing x frame; atlas width multiple of 4; 2 px padding between cells; write human_atlas.png, human_atlas_mask.png (RGB, lossless, quantised to 16 levels per channel to compress), human_atlas.json
10. human_atlas.json: unit, cell, pivot_px, atlas size, clips[{name, ms[], loop, impact_frame, frames[{x,y,w,h}] per facing}], mirror map, tool versions, bake script commit hash
11. print a report: frame count, atlas size in px, PNG bytes colour and mask, mean bytes per frame
```

## 5. Deliverable C: Unity import behind a presentation flag

1. Import `human_atlas.png` and `human_atlas_mask.png`: Texture Type Default (not Sprite mode), sRGB for colour, linear for mask, no mipmaps, Point or Bilinear filter (compare both), Read/Write off, compression None for the spike; then try Crunch or WebGL-friendly ASTC/DXT in the size test (section 7).
2. A new unity sprite shader (`AshAndIron/TeamSprite`): samples colour atlas and mask atlas with the same UV; team colour comes from vertex colour (per sprite renderer colour) so a single material keeps batching; formula in bible 5.5; unlit; alpha cutout/blend. 
3. A small `SpriteAtlasUnitArt` component that reads `human_atlas.json`, picks clip and facing from the existing unit state and facing (movement direction snapped to S/E/N/W by dominant axis; W uses flipX on the E frames), plays frame times from the JSON, and anchors the pivot so feet match the sim position.
4. Flag: a presentation flag (query string `?art=atlas` for the WebGL build and a PlayerPrefs/debug toggle in the editor) that replaces **only the Human Footman** art. Default is OFF and the build is byte-identical in behaviour when OFF. Find the existing flag mechanism in `AshAndIronPresentation.cs` and `FirstMatchKindArt.cs` and follow it; ask the architect if there is none. No simulation, fixture or save change (fixture pins stay at the current baseline, 572 pins unless it has advanced).
5. Attack animation driven by the sim's attack events: wind-up begins at attack start; frame 2 plays on the sim hit event (not cosmetic code time) so impact aligns with the flash.
6. Selection ring, health bar and order markers stay as they are, positioned from the same pivot.

## 6. Test scene

A staged save or debug scene with 40 Human Footmen (20 vs 20 mirror, mixed seat colours Cobalt and Vermilion) in a 412 x 915 First Land view: 20 idle, 10 walking, 10 in an attack loop. Run once with the flag OFF (current procedural art, baseline) and once ON.

## 7. Measurements

Run each case serially on a quiet machine, Pixel 7 Chromium emulation, DPR 1, 412 x 915, 60 s warm-up excluded, 300 frame intervals, same procedure as the AI-265 paired runs (`.tmp/ai-265/` drivers). Report median, p95, max, plus draw calls (Unity Frame Debugger or stats), GC allocations per frame (must be 0 in steady state) and JS heap.

| Metric | Gate |
| --- | --- |
| Frame interval, 40 Footmen, flag ON | median at most 1.10 x flag-OFF baseline from the same session and at most 36.7 ms; p95 at most 60 ms |
| Draw calls | no more than +2 versus flag OFF (one atlas material) |
| GC allocation per frame | 0 B steady state added |
| Atlas bytes | colour PNG8 plus mask PNG, in bytes and bytes per frame; target at most 120 KB for the Footman set (colour + mask), at most 160 KB hard gate |
| Estimated race atlas | extrapolate to 13 kinds, 2 heroes and 2 ranged variants: state total estimate; must project at or under 1.6 MB per race |
| Player size | `build compressed total` delta vs the frozen baseline (record it, report; gate is the +4 MB total budget) |
| Import time and load | atlas load time on first use (ms) |

Compare texture format options (PNG8 as RGBA32 in memory, Crunch DXT5, ASTC 6x6): record GPU memory and bytes on the wire for each, and recommend one.

## 8. Quality gates (Art Director review)

Using captures at 412 x 915 (scene from section 6, flag OFF and ON side by side) and the bible 13 tests:
1. 40 px silhouette test: 10 of 10 (Footman vs Peasant vs Archer-from-existing-art lineup).
2. Grayscale test pass, team mask at least 22 percent of body at 40 px, mask visible in grayscale.
3. Seat swap (Cobalt, Vermilion, Violet, Marigold) keeps mask coverage and shape.
4. Animation: wind-up and strike readable in a 3-frame contact sheet; no pop at the loop point; feet jitter at most 1 px.
5. Facings: S, E, N, plus mirrored W all read as one character; weapon-hand flip is acceptable and noted.
6. Crowded fight: four overlapping Footmen with health bars and rings; nothing hidden.
7. Side-by-side vs the live procedural Footman: score at least 4 of 5 for units (the AI-265 baseline is 4 for sampled kinds) and "clearly cooler" is a yes/no judgement recorded with reasons. A no with a fixable cause is allowed one revision.
8. Provenance row `A2-0001` complete (art-provenance.md).

## 9. Pass, revise, stop

- **Pass:** every gate in sections 7 and 8 met -> the coordinator proceeds to AI-302c planning (still needs the open decisions: who makes assets, money and time, unit scale).
- **Revise:** one gate missed by a fixable amount -> one iteration (day 3).
- **Stop:** frame time gate missed with the atlas approach or bytes per Footman over 160 KB after format changes -> report to the architect; fall back options: fewer frames (12 frames per facing), 2 facings plus mirror for idle, or option D from the plan. Do not widen the budget without the user.

## 10. Report (to docs/team, new dated section in the AI-302 plan or a new `ai-302b-report.md`)

Paths of all outputs and logs under `unity/Logs/ai302b-*`; the measurement table; captures (OFF vs ON, grayscale, seat swap, contact sheet) under `unity/Logs/ai302b-*`; the exact Blender version; the bake duration for one unit; known problems; the recommended texture format; the exact next action. Include the provenance row. Do not commit unrelated files (`debug.log` and `two-clients-253a.mjs` are untracked and not yours).

## 11. Risks to watch

- Workbench lighting control is limited; use the matcap fallback early (day 1) rather than late.
- Mirrored W facing puts the light on the upper right; accept for common units, bake W separately for heroes (bible 7).
- Tiny silhouettes at 64 px: do not shrink the model details below 3 px; check at 40 px before painting detail.
- Vertex colour as team colour requires the shader to ignore vertex alpha for fading; use a separate property for the death fade.
- Atlas padding bleed: if halos appear on bilinear, increase padding to 4 px.
