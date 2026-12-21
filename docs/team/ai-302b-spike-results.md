# AI-302b phase 1 results: Blender bake spike (Human Footman)

Date: 2026-12-21. Author: Claude game-coder (Sonnet 5.5). Scope: Blender and Python only, no Unity run, no `unity/` change. Branch `c/ai-302b-bake-spike` (worktree `.tmp/ai-302b`). Provenance rows A2-0001..0003 in [art-provenance.md](art-provenance.md). Decisions followed: D-302-05 (own agents make the art), D-302-04 (no AI imagery used at all), original design only.

## 1. What was built

All under `art/` (new top-level folder):

| Path | Purpose |
| --- | --- |
| `art/human/footman/build_footman.py` | Builds the whole Footman from code: 1,116 tris, 616 verts, 16 bones (limit 24), armature `ai_humanoid_m`, actions `idle` 4, `walk` 6, `attack` 5, `death` 5. Saves `footman.blend`. |
| `art/human/footman/footman.blend` | Source model (811 KB). |
| `art/human/footman/bake_config.json` | Spec config (cell 64, pivot 32,56). `bake_config_cell96.json` = 96 px variant (pivot 48,78). |
| `art/pipeline/bake_unit.py` | Runs in Blender. Orthographic camera at 40 degree pitch, 40 px/m, 4x supersample, S/E/N via a `rig_root` empty, 3 passes per frame (albedo, shade, mask), transparent background, `manifest.json`, non-zero exit on missing action or empty frame. |
| `art/pipeline/postprocess.py` | Pillow only (no numpy on this machine). Box downsample, 3-step ramp, rim, outline, trim, shelf pack, PNG8+tRNS colour atlas (32 colours), mask atlas, JSON map. |
| `art/pipeline/checks.py` | Contact sheets, grayscale, 40 px silhouette, seat swap, coverage and animation metrics. |
| `art/pipeline/make_matcap.py`, `matcap_ul.png` | Generates the upper-left light matcap. |
| `art/pipeline/run_bake.ps1` | One command for all of the above (`-Cell96` for the variant). |

Design choices that mattered:

- **Painting:** vertex colours (two colour attributes: `col` albedo, `mask` flat R/G/B) instead of a painted texture. The brief allowed it. Each box carries a bottom-up gradient plus a small per-face wobble. Pro: fully scripted and deterministic. Con: the "hand-painted" look is limited to the shade-ramp and a 32-colour palette.
- **Light:** the Workbench STUDIO light cannot be aimed, so the shade pass uses the brief's matcap fallback (generated grey matcap, key light upper left, fixed to the camera). Because the camera never moves and the model is what rotates, the light is upper-left on S, E and N by construction. It worked first time: pick this one.
- **Mask:** R = tabard, side tassets and sleeves; G = tabard hem and stripe, shield rim; B = ember rune on the crest. Rendered with Workbench flat vertex colour and AA off, so it is exact.
- **Team tint preview** (in `checks.py`) mirrors the bible shader formula: `lerp(base, teamRamp(lum), R)`, G uses the light step, B untouched.
- **Rig axes:** all bones point up in rest, so local X is world X, Y is world Z, Z is world -Y. Negative X rotation swings a hanging limb forward. Documented in the build script.

Timings: build 2 s; bake of 60 frames x 3 passes at 256 px = about 13 s (Blender cold start included); postprocess about 10 s; checks about 15 s. Per unit well under one minute.

## 2. Atlas bytes (gate 160 KB hard, 120 KB target)

| Set | Colour PNG8+tRNS | Mask RGB | Mask PNG8 | Colour + mask (RGB) | Colour + mask (P8) | Per frame |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 64 px cell (spec), 512 x 304 atlas | 26,843 | 15,585 | 11,597 | 42,428 | 38,440 | 640 B |
| 96 px cell variant, 512 x 336 atlas | 28,436 | 16,372 | 11,999 | 44,808 | 40,435 | 673 B |

For comparison the un-quantised RGBA atlas is 106 KB (`*_rgba_ref.png`, git-ignored). **Result: about 38 to 45 KB, roughly one third of the target and a quarter of the hard gate.** The trimmed shelf packing makes the cell size almost irrelevant to bytes.

Race estimate (13 kinds + 2 heroes + 2 ranged variants = 17 sets): soldiers about 40 to 45 KB, workers (24 frames per facing) about 50 KB, heroes (29 frames, 96 cell) about 70 KB, so roughly 0.8 MB per race, well under 1.6 MB. This still has to be confirmed in Unity, where PNG bytes on the wire are not the same as GPU memory (RGBA32 at 512 x 304 = 623 KB per colour atlas, so VRAM is the number to watch in phase 2). Caveat: the Footman is a compact, flat-coloured unit; richer units (beards, fur) may need more than 32 colours.

## 3. Check results (art bible section 13) on the 64 px spec bake

Images (all under `art/out/human/checks/`; 96 px variant in `art/out/human96/checks/`):

- `contact_sheet_cobalt.png` (every frame, S/E/N plus mirrored W, 2x on meadow)
- `contact_sheet_gray.png` (same, Rec 709 gray)
- `silhouette_40px.png` (S, E, N idle 0, black fill, 40 px tall, on white and meadow, shown at 4x)
- `seat_swap.png` (Cobalt, Vermilion, Violet, Marigold x S/E/N, colour above gray)
- `attack_3frame.png` (wind-up, strike, recover for S and E, colour and gray)
- `metrics.json`

| Test | Result |
| --- | --- |
| 13.3 Seat swap, mask share | PASS: 28.7 percent for all four seats (S, E, N idle 0 combined); mean over all 60 frames 26.2 percent. |
| Mask share, per facing at idle 0 | S 30.6, N 33.9 pass; **E 17.0 FAIL** (the model is thin side-on and the tabard is edge-on). |
| 13.1 Grayscale, team shape visible | **FAIL / weak.** Mean luminance gap between team area and the rest of the body is 1.5 (S), 2.0 (E), 8.1 (N), under the 15 needed. The measure is crude (the body average mixes dark leather with bright steel), but the images agree: the Cobalt tabard has about the same luminance as the steel armour, so in gray the tabard reads only by its shape and stripe. Marigold is bright and separates well, Cobalt and Violet do not. See fixes below. |
| 13.2 Silhouette at 40 px | S and N read as a knight with sword and shield. **E reads as a plank** (a 0.3 m deep body seen side-on), a weakness to fix with a deeper body. No Peasant or Archer exist in this art yet, so the 10 of 10 lineup test could not be run. |
| 13.4 Feet jitter in idle | PASS: foot row varies by 1 px (61 to 62 on S, E). |
| 13.4 Loop pop | PASS by pixel diff: wrap-around frame difference (idle 373 px, walk 889) is the same size as ordinary consecutive-frame differences. Not eyeballed at 1x in motion. |
| 13.4 Impact frame has the largest silhouette | **FAIL.** Attack areas S: 1299, 1292, **1144**, 1226, 1271 px; E: 1007, 966, 919, 911, 900. The strike pose is more compact than the wind-up. The strike needs a longer reach and the wind-up a tighter coil. |
| Frames fitting the cell with 2 px padding | **FAIL on 64 px: 28 of 60 frames touch or pass the 2 px margin** (walk strides in S, sword in attack, the lying death frames). On the 96 px variant with pivot (48,78): 9 of 60 (S attack strike, E attack strike with the 1.2 m sword horizontal, death final frames). |
| Poly and bone budget | PASS: 1,116 tris (900 to 1,500), 16 bones (24). |
| Time box | Phase 1 done in about one session. |

Honest look assessment: at 2x on meadow the Footman reads as a chunky knight with a crest, broad pauldrons, a tall tabard and a heater shield, and the team colour is the loudest thing on S and N. It is clean and consistent, but flat and a little generic: surfaces are plain boxes with 3 tones, and there is no painted texture detail, so it is "tidy pixel art" and not yet "hand-painted warm" in the bible's sense. The warm light and ember rune give a hint of the style. I would not claim "clearly cooler than the procedural Footman" without the Unity side-by-side. Side views are the weakest. The walk is stiff and the death fall is readable but clipped.

## 4. Findings for the bible and the next iteration

1. **Foreshortening:** with a 40 degree pitch, a vertical metre is 0.766 x 40 = 30.6 px, not 40. The bible's "1.2 m soldier = 48 px" is only true if px per metre is raised for vertical, so the Footman (1.31 m with crest, 1.6 m with sword) is about 41 px tall on screen. Decide whether the 40 px figure means screen height (then raise model height or px/m) or metres. Game-side scale (AI-302c) can absorb this.
2. **Pivot and cell:** the pivot at `cell_h - 8` leaves only 8 px below the feet, but forward steps and toes reach 9 to 10 px toward the camera. Recommend a 96 px cell for every soldier with pivot (48,78) (about 16 px below, 78 above). Bytes do not change (trimmed packing). Atlas JSON already stores the cell pivot and per-frame trim offsets, so Unity does not care.
3. **Sword length vs cell:** a sword at least 1.0 x body height (about 1.2 m) held horizontal on the strike exceeds 40 px sideways. Either relax to 0.9 x or accept clipping the tip, or angle the strike downward as in the current bake.
4. **Death corpse:** a body lying on its back is 1.3 m along the facing and projects at different extents per facing, so no single root offset centres it on all of S, E and N. Use a crumpled low heap (kneel and slump) or the 96 px cell.
5. **Mask visibility from the side:** add more team cloth that is visible edge-on (a shoulder cape, side tassets that are deeper), and make the body 0.36 m deep or more. Currently sleeves and tassets add about 7 percent.
6. **Grayscale ownership:** make the tabard luminance differ from the armour by at least 15 steps in every seat (darker neutral base for the mask area, or a stronger trim stripe pattern). In the shader the luminance map `l = (lum - 0.18) / 0.62` can be tuned.
7. **`python -I`:** Pillow is in the user site-packages here, so `python -I` (isolated mode) cannot import it. The scripts run with plain `python` or a venv under `art/.venv`. The system Python is 3.9.7 with no numpy; postprocess was therefore written with Pillow only (no per-pixel numpy), which is fast enough at 64 px.
8. Blender action slots (4.4+): `bake_unit.py` assigns the slot explicitly; keep that if the API changes.

## 5. Proposed `.gitattributes` (not applied; no LFS set up)

```
art/**/*.blend filter=lfs diff=lfs merge=lfs -text
art/**/*.psd   filter=lfs diff=lfs merge=lfs -text
art/**/*.kra   filter=lfs diff=lfs merge=lfs -text
art/out/**/*.png !filter
```

The current `.blend` is 811 KB and the outputs total about 0.8 MB, so LFS is not needed yet; it becomes useful once painted textures and more units arrive.

## 6. Precise brief for phase 2 (Unity import, shader, 40-Footman test)

Preconditions: art director has seen the contact sheets and chosen the fixes in section 4 to apply first (suggest one revision pass: 96 px cell, deeper body, more side team cloth, compact death heap, stronger strike reach). Rebake with `run_bake.ps1 -Cell96`.

1. Copy `human96_atlas.png`, `human96_atlas_mask_p8.png` (or the RGB mask if P8 shows banding) and `human96_atlas.json` to `unity/Assets/AshAndIron/Art/Human/`. Import settings: Default texture type, no mipmaps, Read/Write off, sRGB on for colour and off for mask, filter Point, then compare Bilinear; compression None first, then Crunch DXT5 and ASTC 6x6 for the size/VRAM comparison. Because the colour atlas is a 32-colour PNG8, expect DXT5 to show banding on shadows; record it.
2. Shader `AshAndIron/TeamSprite` (unlit, alpha cutout or blend): `final = lerp(base, teamRamp(lum(base)), mask.r)`, G uses the light variant (`lum + 0.25`), B added at 100 percent. Seat colour from per-renderer vertex colour so one material batches. Use the same lum map as `checks.py` (`l = clamp((lum - 0.18) / 0.62)`) and the Cobalt, Vermilion, Violet and Marigold ramps from the bible section 4. Use a separate property for the death fade (not vertex alpha).
3. `SpriteAtlasUnitArt` reads the JSON: per clip, per facing (S, E, N; W = E with flipX), frame rect `x,y,w,h` plus trim offset `ox,oy` inside the cell, pivot `pivot_px` (cell coordinates, from top-left; Unity pivot = ox-adjusted). Play `ms[]`; attack wind-up starts at attack start and frame 2 (`impact_frame`) plays on the sim hit event. Do not write logical cell coordinates (presentation-only).
4. Behind `?art=atlas` (WebGL) and a debug toggle in the editor; default OFF with byte-identical behaviour; Human Footman only. Find the flag mechanism in `AshAndIronPresentation.cs` and `FirstMatchKindArt.cs`.
5. Test scene: 40 Footmen (20 vs 20, Cobalt and Vermilion), 20 idle, 10 walking, 10 attacking, 412 x 915 First Land view. Measure OFF then ON in the same session with the AI-265 drivers: median, p95, max frame interval, draw calls (gate at most +2), GC alloc per frame (0), JS heap, atlas load time, compressed player delta; record GPU memory and wire bytes for PNG8, Crunch DXT5 and ASTC 6x6, and recommend one.
6. Gates: median at most 1.10 x OFF and at most 36.7 ms, p95 at most 60 ms; atlas 160 KB hard (measured 41 KB); art director checks the bible 13 tests on in-engine captures.
7. Stop rule from the brief stands (two failures of the same gate means report to the architect).

Exact next action: art director reviews `art/out/human/checks/contact_sheet_cobalt.png` and `seat_swap.png`, picks which section 4 fixes go into the single revision pass, then game-coder runs phase 2.

## 7. Art director review (2026-12-21)

Reviewer: Art Director (Opus 5.5). Inputs: contact sheets (colour, gray), `silhouette_40px.png`, `seat_swap.png`, `attack_3frame.png`, `metrics.json`, section 4. I viewed the 64 px set; the 96 px variant is judged by the metrics in section 3 and 4 only.

**Verdict: REVISE (one scripted pass, then re-review). The pipeline and the S/N views are approved; the E/W view, the death and the grayscale ownership are not.** Atlas bytes (41 KB) and tri/bone budgets are not a concern.

### 7.1 Scores (1 = fail, 5 = ship)

| Criterion | Score | Note |
| --- | :-: | --- |
| Silhouette S and N at 40 px | 4 | Knight with crest, spike sword and heater shield reads at once. Sword is a 2 px line (below the bible 3 px rule) and drops out. |
| Silhouette E/W at 40 px | 1 | A plank. Cannot be told from a pillar or a worker. |
| Team ownership by shape (S, N) | 4 | Tabard, shield rim and N cape are loud and shaped. |
| Team ownership in E/W | 2 | 17 percent mask, mostly a sliver at the front edge. |
| Grayscale team vs steel | 2 | Cobalt, Vermilion and Violet tabards land at steel luminance; only Marigold separates. Ownership survives only through shape. |
| Value separation vs terrain | 3 | Steel is mid-grey against mid-green meadow; the 1 px dark outline saves it. Crest and shield boss are good value accents. |
| Animation anticipation and impact | 2 | Strike frame (S 1144, E 919 px) is smaller than wind-up. Wind-up on E is a diagonal stick with no mass; S strike hides the sword behind the body. |
| Death | 2 | Readable but spreads 1.3 m and is cut by the cell, fails on S, E and N differently. |
| Walk / idle | 3 | Stable feet, no pop; walk is stiff and S/N strides exceed the cell. |
| Material / painted look | 3 | Clean, consistent, warm light works (matcap approved). Flat; acceptable for 40 px play size. Not yet "clearly better than the procedural Footman"; judge that in Unity. |
| Cell, pivot, padding | 2 | 28 of 60 frames touch the margin at 64 px. |
| Budget (bytes, tris, bones, time) | 5 | 38 to 45 KB, 1,116 tris, 16 bones. |

### 7.2 Decisions

1. **Cell size: adopt the 96 px cell for all soldiers and the 64 px spec is dropped for soldiers.** Pivot (48,78). Keep 128 for heroes (pivot (64,102), see 7.4) and workers at 96. Bytes are unchanged (trimmed packing).
2. **Scale (bible correction, see 7.5):** the unit is sized by on-screen height of the idle S frame (head or crest to feet, no sword), not by metres.
3. **Sword:** keep the Footman sword at 1.0 m (not 1.2 m), blade width 0.07 m (3 px at 40 px/m), so it survives at 40 px. Strike pose is angled 35 to 45 degrees downward and forward, never horizontal.
4. Mask share target stays 22 percent for every facing at idle 0 and for each of E and W individually (mirror).

### 7.3 Pass 2 revision list (for `build_footman.py`, `bake_config*.json`, `bake_unit.py`, `postprocess.py`, `checks.py`)

**A. Cell and pivot**
- A1. `bake_config.json`: cell 96, pivot (48,78); retire `bake_config.json` 64 px for soldiers (rename the cell96 file to the default).
- A2. Padding gate in `bake_unit.py`/`checks.py`: fail if any frame has opaque pixels within 2 px of the cell edge. Target 0 of 60 frames. If more than 3 frames still fail after the geometry changes below, reduce walk stride, do not enlarge the cell again.
- A3. Walk stride: cap forward foot reach at 0.20 m (about 8 px toward camera), so feet stay above the pivot's 16 px floor.

**B. Body proportions (E/W plank)**
- B1. Torso depth 0.36 m minimum (was 0.30): chest 0.36, hips 0.32. Width stays 0.46 m, so S/E ratio is about 1.3:1.
- B2. Pauldrons: 0.20 m deep, 0.22 m wide, so the shoulder line reads from the side as a bump of 8 px or more.
- B3. Head and helmet: 0.28 m deep with a 0.06 m brow overhang at the front (face direction readable from E) and a 0.05 m neck guard at the back.
- B4. Legs: 0.16 m deep with the front boot toe extending 0.08 m. Stand with a slight stance: front foot forward 0.06 m in idle so E shows a step, not a post.
- B5. Shield: on E (viewed from the sword side if the shield is on the far arm, otherwise the near side) it must be visible: mount the shield on the model's left arm and angle it 15 degrees outward so the E facing, which looks at the model's left side given the current rig, shows a 0.30 m tall shield plate edge-on plus a boss. If E currently shows the right side, rotate the shield 25 degrees open instead. Goal: E silhouette is clearly wider at mid-body than at the legs.
- B6. Target E silhouette bounding box width at 40 px unit height: at least 38 percent of its height (now about 30 percent). Add to `checks.py` as metric `silhouette_aspect_E`.

**C. Side team cloth (mask share >= 22 percent on E)**
- C1. Tabard becomes a full wrap-around surcoat: front panel 0.30 m wide, plus 0.06 m side flaps down to knee, mask R on all faces (front, back and both sides).
- C2. Side tassets: 0.14 m deep and 0.22 m tall (were thin), mask R.
- C3. Shoulder cape on the model's left side: 0.30 m tall, 0.04 m thick, hangs from the pauldron to the elbow, mask R. This also gives N its cape accent.
- C4. Upper-arm sleeves mask R; also a 0.05 m mask G (light) cuff on the forearm for a second tone.
- C5. Add a team-coloured helmet plume base or 0.04 m band under the crest, mask R (keeps the ember crest B).
- C6. Gate: mask share at idle 0 of S >= 26, E >= 22 and N >= 26 percent. Report per facing in `metrics.json`; mean over all frames >= 22.

**D. Grayscale ownership**
- D1. Armour steel luminance range lifted: steel base 0.52 to 0.66 (after shading), so the tabard can sit darker.
- D2. In `checks.py` and in the shader brief, change the team ramp luminance map so that, for R-mask pixels, `l = clamp((lum - 0.18) / 0.62)` is multiplied by 0.80 and offset by -0.04 for Cobalt, Vermilion and Violet (dark ramps), and left unchanged for Marigold (bright). Result target: team area at least 15 luminance steps (0 to 255, Rec 709) darker than the steel mean for Cobalt, Vermilion and Violet; Marigold at least 15 lighter.
- D3. Pass 2 may alternatively darken the tabard base albedo (mask area base luminance 0.30 instead of the current mid value), which is simpler; either way, the gate is the measure.
- D4. Fix the metric: compute team vs steel only (steel = pixels with mask all zero and albedo saturation < 0.15), not "rest of body", so leather and boots do not mask the gap. Report per seat, per facing. Gate: abs gap >= 15 for all four seats on S, E and N.
- D5. Add a tabard stripe (mask G, light step) 0.05 m wide and a hem band so ownership also survives by pattern.

**E. Attack: anticipation and impact (5 frames)**
- E1. Frame timings stay 5 frames. Frame 0 anticipation (wind-up): sword raised overhead and back, body leaning back 8 degrees, shield forward. Make this the second largest silhouette, with the arm and blade clearly vertical-ish and clear of the head.
- E2. Frame 1: hold or small coil (squash 4 percent), blade at its highest.
- E3. Frame 2 (impact): largest silhouette of the five: lean forward 12 degrees, front leg lunge 0.18 m, arm fully extended, blade pointing down-forward at 40 degrees reaching 0.9 m from the shoulder, shield pulled back. Blade must not be hidden behind the body on S: swing in the screen's right side (the sword arm side).
- E4. Frames 3 and 4: recover to idle over 2 frames with smaller silhouettes.
- E5. Add a 1-frame impact accent that the Unity side can use (no sprite): record `impact_frame: 2` in the JSON (already there), and keep a single 3 px bright slash arc as an optional effect mesh only if the largest-silhouette gate still fails. Do not bake effects into the atlas.
- E6. Gate: area(frame 2) is the maximum of the five for S, E and N, with at least 8 percent more pixels than the next largest. Anticipation frame 0 or 1 must be at least 5 percent larger than idle 0 (visible coil).

**F. Death: compact heap**
- F1. Replace the back-fall with: frame 0 stagger (lean back 10 degrees, sword drops), frame 1 drop to the knees (shield falls forward), frame 2 slump forward (torso rotates 55 degrees), frame 3 collapse onto the side to a heap 0.7 m long, frame 4 the heap, flattened (body height 0.35 m). Sword and shield land on the ground next to the body inside the 0.8 m footprint.
- F2. Final frame bounding box must be at most 1.2 times the idle width and at most 0.5 times the idle height, and fit the 96 px cell with 2 px padding on S, E and N. Team cloth must stay visible (the tabard folded on top; mask share >= 22 percent).
- F3. `death` stays 5 frames at the same ms timings; the last frame holds and is fed to the game's fade (shader property).

**G. Smaller items**
- G1. Silhouette outline: keep the 1 px dark outline; add an outer 1 px light rim only on the upper-left edges (already planned) for contrast against the dark steel on dark terrain.
- G2. Steel vs meadow: shift steel hue 6 degrees cool (slightly blue) so it separates from the green; the crest stays warm orange.
- G3. Raise the contrast of face shadow: dark visor slit 0.16 m wide, 3 px tall at 40 px (identifies the facing in S).
- G4. Walk: add a 2 px body bob (vertical, on the contact frames) and 6 degrees of torso twist; shield arm swings less than the sword arm. Contact frames land on frames 0 and 3.
- G5. `checks.py` additions: `silhouette_aspect_E`, `padding_violations`, per-seat grayscale gaps (D4), attack area ranking (E6), and the death bbox ratio (F2). `contact_sheet_*` at 2x unchanged.
- G6. Lineup test 13.2 stays unverified until a Peasant and an Archer exist; do not claim it. For now require that Footman S, E and N silhouettes differ from each other in bounding aspect by at least 15 percent (S wide with shield, N wide with cape, E narrow but not a plank).

### 7.4 Heroes (preview only)
Hero cell 128 with pivot (64,102), 1.6 m height by the on-screen rule below (hero idle S height 64 px). Not a pass 2 item.

### 7.5 Art bible corrections (to be applied in `art-bible-wave2.md` section 6 and 13)

1. **Pitch maths.** At 40 degrees pitch from the horizon, a vertical metre projects to `cos(40) = 0.766` of the scale, a horizontal depth metre to `sin(40) = 0.643`, and a width metre to 1.0. The table row "40 px per metre; soldier 1.2 m = 48 px" is wrong for vertical. Replace with: **horizontal scale 40 px per metre; heights are specified in on-screen pixels, not metres.** On-screen idle height (crest to feet, no sword): soldier 40 px (a 1.31 m model with crest x 30.6 px/m = 40 px, which is how the Footman is already built, so keep it), worker 36 px (1.18 m), hero 64 px (2.09 m). The "unit height 40 px" used by 13.1 to 13.3 means exactly this on-screen number.
2. **Camera.** Keep `ortho_scale = cell_px / 40` metres, but record that the cell pivot sits at the feet on the ground plane, and that the foot depth range (about -0.2 to +0.25 m toward the camera) needs 16 px below the pivot. Soldier cell 96, pivot (48,78); worker 96, pivot (48,78); hero 128, pivot (64,102).
3. **Mask coverage gate** applies per facing at idle 0 (S, E, N) at least 22 percent, not only to a combined count. Add: and the team area differs from steel by at least 15 luminance steps in gray (steel-only reference, see D4).
4. **Minimum thickness:** parts the player must read (swords, spears, bows) are at least 3 px at 40 px, which is 0.075 m at 40 px/m. The Footman sword is 0.07 m, round up.
5. **Strike rule** (new): the impact frame has the largest silhouette of the attack clip by at least 8 percent, and the anticipation frame is at least 5 percent larger than idle.
6. **Death rule** (new): last death frame is at most 1.2 x idle width, 0.5 x idle height, and keeps at least 22 percent mask.
7. Sword length relaxed from 1.0 x body height to 0.9 x (Footman about 1.2 m model sword is replaced by the 1.0 m blade of C and E).

### 7.6 Provenance
**A2-0001, A2-0002, A2-0003: APPROVED for spike use** (internal, original design, no AI imagery, Blender-scripted, rows complete). Status set to "approved (spike)" in `art-provenance.md`. Not an approval of the art for shipping: A2-0001 gets a new row or an updated hash after the pass 2 bake, and needs re-approval then.

### 7.7 Polish blockers vs optional
- **Blockers for phase 2 (Unity):** B (side body), C (side team cloth), D (grayscale gap), E (impact frame), F (death), A (cell and padding).
- **Optional, may follow later:** G2 hue shift, G4 walk bob, G1 rim, G3 visor slit, hero preview.

### 7.8 Exact next action
game-coder applies A to G in one scripted pass, rebakes with the 96 px config, runs `checks.py` with the new gates, and returns `contact_sheet_cobalt.png`, `contact_sheet_gray.png`, `seat_swap.png`, `attack_3frame.png` and `metrics.json` to the art director. Phase 2 (Unity) starts only after pass 2 passes the gates: mask share S/E/N >= 26/22/26, gray gap >= 15 for all four seats, impact frame largest by 8 percent, 0 padding violations, death bbox ratio. Two failed passes on the same gate go to the architect.

## 8. Pass 2 results (game-coder, 2026-12-21)

One scripted pass (`build_footman.py`, `bake_config.json` now 96 px cell with pivot (48,78); the 64 px config and the `human96` variant are retired), rebaked and checked with the extended `checks.py` (new gates: padding violations, steel-only per-seat gray gaps, attack ranking, death bbox ratio, E aspect, per-facing mask share). Applied: A (96 px, padding gate, stride cap), B (chest 0.46 x 0.36, hips 0.32, pauldrons 0.22 x 0.20, helm with brow and neck guard, 0.16 deep legs with toe, idle stance with the right foot forward, shield angled 20 degrees), C (wrap-around surcoat with side flaps, deep tassets, shoulder capes, mask sleeves, G cuff, mask band under the crest), D (lighter steel, darker team base, per-seat map in the check, steel-only metric), E and F (rewritten attack and death), G2, G3, G4 partly. Sword is 1.05 m by 0.07 m.

Outputs: `art/out/human/` (`human_atlas.png`, `human_atlas_mask.png`, `human_atlas_mask_p8.png`, `human_atlas.json`) and `art/out/human/checks/` (`contact_sheet_cobalt.png`, `contact_sheet_gray.png`, `seat_swap.png`, `attack_3frame.png`, `silhouette_40px.png`, `metrics.json`).

Atlas bytes: colour PNG8 30,906 + mask RGB 22,741 (P8 17,050) = 53,647 (RGB mask) or 47,956 (P8 mask); about 800 B per frame; still far under 120 KB.

### Gate table (verdict: REVISE again, 6 of 11 gates pass)

| Gate | Result | Measured |
| --- | :-: | --- |
| Mask share S >= 26, E >= 22, N >= 26 | PASS | S 32.6, E 32.4, N 41.7 |
| Mask share mean over all frames >= 22 | PASS | 39.6 |
| Mask share each seat >= 22 | PASS | 35.8 for all four seats |
| Gray gap >= 15, steel-only, all seats, S/E/N | PASS | Cobalt -61/-72/-75, Vermilion -71/-87/-87, Violet -65/-76/-80 (darker than steel), Marigold +39/+24/+25 (lighter). Uses the D2 map: dark seats `l*0.8-0.04`, Marigold `l+0.4` (D2 said +0 for Marigold; +0.4 was needed, so the shader brief must carry the per-seat map). |
| E silhouette aspect >= 0.38 | PASS | S 0.865, E 0.489, N 0.957 |
| Idle feet jitter <= 1 px | PASS | 0 to 1 px |
| Padding violations == 0 | **FAIL** | 3 of 60: S attack 2 and 3, E attack 3 (sword tip reaches 96, the cell floor). Was 28 of 60 in pass 1 |
| Facing aspects differ by >= 15 percent | **FAIL** | S-E 43.5, E-N 48.9, S-N 9.6. S and N are near mirror images in width, only depth cues differ |
| Impact frame largest by >= 8 percent over the next frame | **FAIL** (2 of 3) | S 1625 vs 1456 (+11.6, pass), E 1325 vs 1221 (+8.5, pass), N 1512 vs wind-up 1522 (fail) |
| Anticipation >= 5 percent over idle 0 | **FAIL** (2 of 3) | S 1450 vs 1504 (-3.6, fail), E 1184 vs 909 (+30), N 1522 vs 1384 (+10) |
| Death last frame: w <= 1.2, h <= 0.5, mask >= 22 | **FAIL** | S w 1.04 h 0.62, E w 1.96 h 0.79, N w 1.04 h 0.81; mask 28.6/43.3/54.8 pass |

What improved against pass 1: E is no longer a plank (aspect 0.30 to 0.49, a clear torso, capes and tassets from the side); mask share is 32 to 42 percent in every facing; the gray gap is 60+ steps for dark seats; padding violations are down from 28 to 3; the Footman is 1,312 tris, 16 bones.

### Why the remaining gates fail, and the proposed fix

1. **S and N aspects are too alike (9.6 vs 15 percent).** A character is nearly symmetric front to back in width. The only lever is height or an asymmetric prop. Proposed fix: a tall banner pole carried on the back (Human "vertical banner" shape family) that shows above the head on S only as a thin tip and in full on N, or accept 10 percent and change the gate to compare S, E and N pairwise only for E (the real plank risk). Art director decision.
2. **Anticipation (S) and the N ranking** are a trade-off: the wind-up raises the sword (thin, about 120 px) while leaning the body back, which foreshortens it on S. Needs either a visibly wider wind-up pose (shield arm out) or a lower gate; each 1 percent of idle area is only about 15 px. Suggest the gate be 5 percent of the idle silhouette excluding the sword.
3. **Death heap height (h <= 0.5 idle height).** Idle height includes the 1 m sword, so the allowed heap is about 29 px. A body lying on its side is 0.46 m wide plus capes 0.9 m, so it can only be flat by scaling the root along the body width (done: 0.55 at the last frame, which brought S from 0.88 to 0.62). E width ratio 1.96 is structural: E idle is only about 22 px wide while any lying body is at least 40 px. Proposal: measure the death box against the larger of the idle S and E widths and against the idle height without the sword.
4. **Padding:** the three strike frames toward the camera end 18 px under the pivot. Drop the blade angle by 10 more degrees or raise the pivot to (48,74); do not enlarge the cell.

### Notes and deviations

- Shield is swung out, not pulled back, on the strike frame to keep the S and N silhouette large (rule E3); documented here as a deliberate deviation.
- The sword hand sits 0.07 m forward so the E view gets mass and the blade clears the head.
- `checks.py` steel-only: pixels with mask 0, blue >= red, not dark (leather, skin and the dark visor are excluded).
- Provenance A2-0001 needs the pass 2 bake and re-approval (new files are the same paths; the bake commit hash in the JSON refers to the pre-commit HEAD).

Exact next action: art director reviews `art/out/human/checks/contact_sheet_cobalt.png`, `contact_sheet_gray.png`, `attack_3frame.png` and `seat_swap.png`, and decides items 1 to 3 (gate wording versus a further pass); then game-coder applies the padding fix and the chosen items, or phase 2 starts with the current bake as a technical test only (atlas format, shader, frame time do not depend on these art issues).

## 9. Phase 2 results (game-coder, 2026-12-21): atlas Footman in Unity behind `?art=atlas`

Branch `c/ai-302b-unity` (from `origin/ai-004-first-unity-match` 8b24c1b), worktree `.tmp/ai-292-web`. Technical test with the pass 2 bake (the art REVISE items in section 8 are open; nothing here depends on them).

### What exists
- `Assets/AshAndIron/Art/Wave2/Human/Resources/`: `human_atlas.png` (colour, 512x324), `human_atlas_mask.png` (RGB mask), `human_atlas.json`, `TeamSprite.shader`. They sit in a `Resources` folder so a player build carries them without a scene reference; they are loaded only when the flag is on.
- `Editor/Wave2AtlasImporter.cs`: point filter, clamp, no mipmaps, not readable, uncompressed RGBA32 (WebGL override too), sRGB on for colour and off for the mask. Menu `Ash and Iron/Art/Atlas Footman (editor)` toggles the flag in the editor.
- `Runtime/FirstMatchAtlasArt.cs` (new): reads the JSON, builds one sprite per clip, facing and frame (pivot = cell pivot 48,78 relative to the trimmed rect, 40 px per unit, art scale 1.25). Facing S/E/N from the walk or target direction projected on the camera (W = E with flipX around the foot pivot). Idle, walk loop at the bake `ms`; attack is driven by the sim cooldown (12 ticks): impact frame 2 shows on the hit tick, recovery frames follow, wind-up frames 0 and 1 show in the last 5 ticks before the next strike; death plays on the existing ghost (5 frames, last frame holds and fades). Four seat materials (Cobalt, Vermilion, Violet, Marigold, bible section 4 ramps) share one shader; vertex colour is left free for hit flash, concealment and the death fade.
- `TeamSprite.shader`: `final = lerp(base, ramp(lum), mask.r)`, then G with `lum + 0.25`; `l = clamp((lum - 0.18) / 0.62)`; dark seats `l*0.8 - 0.04`, Marigold `l + 0.4` (the section 8 per-seat map).
- Hooks, all guarded by `FirstMatchAtlasArt.Enabled` (false unless `?art=atlas`, `-art atlas`, or the editor toggle): 5 lines in `AshAndIronPresentation.cs` (entity update, hp bar position, per-frame stats), 12 in `FirstMatchCombatFx.cs` (pooled item keeps its default material, ghost death clip). `FirstMatchDensityFixture`: `?d20=1&foot=1` puts Footmen on both sides (developer fixture only). No simulation file changed. Not touched: HUD files.
- `unity/scripts/measure-atlas-art.mjs`, `shot-atlas-art.mjs`: the measurement and screenshot drivers.

### Fixtures and build
- `FirstMatchFixtureVerifier.RunOpeningEconomy`: `AI004_OPENING_FIXTURES_SUCCEEDED` printed, all keys green, **0 changed pins** against `.tmp/pins-current.txt` (575 of 575 lines found in the log). No new rule key (presentation only).
- `FirstMatchWebBuild.BuildWeb`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=15147069`. `Web.wasm.unityweb` SHA-256 `055393aa978c91676ba30c6f4b1b4eb4c5cba6ab9b965dbc29fcd198413add6e`, `Web.data.unityweb` (4,590,228 B) `2f7dc4a454b0c60dcb4a81cfbeac4f1e5b7a39219204e486c3217a0b355a3232`. Served on 4256; `check-web.mjs --mobile`: Pixel 7 emulation PASS (15.3 s, only the harmless ReadPixels warning). Source is the commit that carries this section; results are on that commit.

### Measurements (headless Chromium 412x915, touch, software GL via SwiftShader; D20 fixture with `foot=1`: 20 vs 20 Footmen, moving then fighting, 20 s warm-up, 40 s window, order off,on,off,on)
| Metric | OFF (default art) | ON (`?art=atlas`) | Gate |
| --- | --- | --- | --- |
| Frame interval median (render to render) | 33.3 ms (both OFF runs) | 33.3 and 33.4 ms | at most 1.10x OFF and 36.7 ms: PASS (1.00x, 1.003x) |
| p95 | 50.0 ms | 50.0 ms | at most 60 ms: PASS |
| max | 50.1 ms | 50.1 ms | none |
| Draw calls per frame, median (p95, max) | 118 (129, 129) | 110 (121, 121) | at most +2: PASS (-8) |
| Texture memory (`Texture.currentTextureMemory`) | 1,993,053 B | 3,320,157 B (+1,327,104 B = two RGBA32 512x324) | record |
| JS heap | 60 to 64 MB | 60.3 MB | record |
| GC heap (managed, console stat) | about 2.3 to 2.5 MB | about 2.4 to 2.5 MB, flat over the run | 0 per frame: no growth seen, not measured per frame |
| Atlas load time (`AI302B_ATLAS_LOADED`) | n/a | printed once on first use, see console; page load 2.6 to 2.8 s ON vs 2.7 to 3.0 s OFF | record |
| Frames rendered in the window | 1146, 1147 | 1129, 1074 | none |

Caveats, honestly: (1) the game caps at 30 fps (`Application.targetFrameRate=30`) and this renderer keeps up easily, so median and p95 sit on the 33 and 50 ms quantisation steps in both modes; the test proves "no frame-rate regression at 40 units here", not a CPU-cost ratio. A real phone is needed for a true ratio. (2) ON rendered 0 to 6 percent fewer frames in the window in the two runs (1129 and 1074 vs 1146 and 1147); with the median unchanged this looks like machine noise from other Unity processes on the box, but it is a flag for the phone run. (3) Draw calls go down because the default Footman sprites are one texture each and break batching; the atlas batches per seat (two seats = two materials). (4) Only one Web build was made, so a compressed-player delta and an OFF-build size were not measured; the atlases add 53.6 KB of PNG to `Web.data`.

### Compression recommendation (VRAM, not tested in engine)
The single build used uncompressed RGBA32 (0.66 MB per texture, 1.33 MB per unit set). Computed sizes per 512x324 texture: DXT5 or Crunch DXT5 165,888 B, ASTC 6x6 74,304 B. A race of 17 sets would be about 22 MB uncompressed, so compression is needed before more units arrive. Crunch/DXT5/ASTC banding of the 32-colour palette and mask edges was **not** compared (no second build, test budget); recommended next step: ASTC 6x6 for the colour atlas on mobile and keep the mask RGBA32 or ASTC 4x4, compare on the phone in phase 3.

### Screenshots
`.tmp/ai-302b-unity/shots/` (412x915 viewport, DPR 2, headless Chromium, 25 s into the fight): `default-412x915-fight40.png`, `atlas-412x915-fight40.png`, `default-412x915-closeup.png`, `atlas-412x915-closeup.png` (a 188x188 CSS px crop at DPR 2, not a zoomed camera).

### Observations for AI-302c (not fixed here)
- At scale 1.25 and 40 px per unit the atlas Footman is about 1.25 u tall and its sword swings overlap the next file at the fixture's 1 u spacing; the old Footman is shorter. Pick the unit scale with the art director.
- E and W show the narrow side view, so a marching line reads thin; S/N look wider. That follows the art (section 8 aspect gates) and is not a Unity issue.
- The fixture has no idle units (everything attacks), so the idle clip was not in the measured scene; the 20 idle / 10 walk / 10 attack mix in the brief was not built, the scene is "20 vs 20 fighting" with walking and death in it.
- Death uses the existing ghost clock (0.95 s), the clip is 0.6 s, then holds and fades.

### Phase 2 checkpoint 2026-12-21
- Status: phase 2 done as a technical test; all three gates pass on the headless run (median 1.00x, p95 50 ms, draw calls -8). Commit 8348088 on `c/ai-302b-unity`, not pushed.
- Done: atlas import, TeamSprite shader, `?art=atlas` Footman (facing, clips, death), fixture run (0 changed pins), Web build, port 4256 smoke PASS, screenshots.
- Remaining: phone measurement (30 fps cap hides CPU cost), compression comparison (ASTC/DXT5), art REVISE items from section 8, unit scale for AI-302c. The dev server on 4256 is still running.
- Exact next action: art director reviews `.tmp/ai-302b-unity/shots/atlas-412x915-*.png`, then game-coder runs the phone measurement with ASTC 6x6 colour atlas.

## 10. Phase 2b (game-coder, 2026-12-21): scale 1.1 and fight readability, behind `?art=atlas`

- Atlas `Scale` 1.25 -> 1.1 (D-302-07, final); `FirstMatchAtlasArt.ScaleFor(kind)` lookup next to it (all 1.1 now). Default-art 1.25 untouched.
- Atlas only: impact puffs and the order chevrons (command marker, selection cue dashes) drawn 40 percent smaller (`FxShrink` 0.6) and at sorting order 8, under the units (10); unit sprites sorted by foot Y (camera `CustomAxis` (0,0,1), lower on screen in front); hp bar backing is 2 frame widths thicker, opaque dark, on top (bar order 40); a shared pooled 32x16 soft ellipse contact shadow per unit (order 7), built once, nothing allocated per frame (the bake has no ground shadow).
- Fixtures: `AI004_OPENING_FIXTURES_SUCCEEDED` all keys green, 0 changed pins of 575. Web build `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=15147827`; `Web.wasm.unityweb` SHA-256 `f02e6b595bb06077cde7b6c6dfdc6d5191547714cd06a136cc3642ba2e30e95c`, `Web.data.unityweb` `2a776ab8915dd65a0c1c478572bbb3b9f10dab5b4ae3b6517de93af9be852196`. Port 4258 `check-web.mjs --mobile` Pixel 7 emulation PASS (16.0 s). Server stopped.
- Captures (412x915, DPR 2, touch, headless Chromium SwiftShader, `?d20=1&foot=1&art=atlas`, 25 s) in `.tmp/ai-302b-unity/shots2/`: `atlas-412x915-fight40.png`, `atlas-412x915-fight40-gray.png`, `atlas-412x915-overlap4.png` (+ `atlas-overlap4-3x.png`), `seq/f00..f19.png` (20 frames at 250 ms = 5 s), `page@*.webm` video. Driver `unity/scripts/shot-atlas-2b.mjs`.
- Not verified: shadow strength at 110/255 alpha and hp bar backing are judged only by eye in the capture; art director to review. No phone run.
