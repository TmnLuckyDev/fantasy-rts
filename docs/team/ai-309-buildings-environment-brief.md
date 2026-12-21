# AI-309 Buildings and environment brief (Art Director, 2026-12-21)

Goal: buildings and surroundings match the approved D unit look (organic blobs, painted Cycles emission, 4x Lanczos, PNG8). Original design, WC3 as a principle only (chunk, big roof, readable team colour). Agent-made Blender bakes to 2D sprites. No commissioned artist, no real-time 3D. Do not touch `unity/scripts/export-reference-art.mjs`.

Evidence: `.tmp/ai-302i-shots/ingame.png` shows the problem. Units are painted and soft; buildings are flat-shaded boxes with hard 2 px outlines; the tree is a big soft blob and the rocks are grey low-poly; the terrain is a flat olive wash with pixelated dark edges. Three different styles in one frame.

## 1. Buildings

**Technique.** Same as units: Cycles emission painted shader (3-step patch ramp, grain, toon light ramp, AO, warm crease highlight), 4x supersample + Lanczos, PNG8 colour (32 colours; 48 allowed for the HQ), RGB seat mask as P8 plus the isolated-pixel clean-up. Organic blob modelling for roofs, tower caps, banners, thatch, chimney tops and awnings. Keep hard-edged (bevelled box) modelling for walls and masonry, but paint them with the same shader so the stone shows 3 value steps, not a flat fill. Reuse the unit shader and post scripts from `c/ai-302h-technique` (`d_unit.py`, `d_post.py`) as a building variant, not a rewrite.

**Pitch and scale.** Pitch 35 (not the old building pitch), 46.667 px per metre, draw scale 0.943, same as units, so a metre of building is the same screen size as a metre of unit. The old buildings used 40 px/m; the footprint in metres is unchanged, so cells grow by 1.167 (new cells are rounded up to a multiple of 4):

| Building | Old cell | New cell | Pivot rule |
| --- | --- | --- | --- |
| Hall (HQ) | 256 | 300 | bottom of plinth at pivot y, 6 px above cell floor |
| Tower | 192x256 | 224x300 | same |
| Barracks, Range, Smithy, Farm | 192 | 224 | same |

Scale check against a unit: Footman is 56x59 px on screen at 0.943 (about 1.25 m tall). Targets, on-screen height of the idle sprite: HQ 2.5-3.2 Footman heights (150-190 px), Tower about 2.4, Barracks 1.8, Smithy and Range 1.5, Farm 1.2. A door must be at least 1.4 Footman heights tall at the HQ (about 1 unit-height door) so a unit visibly walks in. Verify with a Footman in the same capture, not by calculation.

**Reuse from `c/ai-302d-buildings`** (worktree `.tmp/ai-302d`): keep as is, only re-point the shader.
- `art/pipeline/bake_building.py`, `run_bake_building.sh`, `make_bld_cfg.py`: cameras, cfg, ortho; change `pitch_deg` to 35 and `px_per_m` to 46.667, add the painted shader and the 4x supersample step.
- Per-building builders `art/human/{hall,tower,barracks,range,smithy,farm}/` and `common_bld.py`, `tex_bld.py`: reuse geometry and role props; replace roof, cap, banner and thatch meshes with blob shapes.
- **States:** construction C1/C2/C3 + idle + damage (25/50/75 percent) + activity layer (chimney smoke, forge glow, flag). Keep these slots in the atlas JSON unchanged so the runtime hooks need no change. Re-bake all of them; a half-built wall can stay boxy.
- **Gates in `checks_building.py`:** keep mask share >= 26 (style target 30), gray gap >= 20, construction height growth >= 10 percent per step and area growth, footprint fill >= 85 percent, no state within 2 px of the cell edge, content bottom at pivot, dark base line, budget. Change the byte gate (below). Drop or relax the hard-luminance checks as in the unit ruling (replace with luminance std >= 0.15 and no interior pixel below 0.10).
- Style section 24 targets 1-9 and the must-avoid list stay valid. Target 10 becomes: same outline colour `#120D0A`, same light direction, mean luminance within 0.08 of the Footman idle.
- Outline: 1.5-2 px at the new scale, 1 px lighter inner line at top edges only. Contact shadow baked as a separate small PNG (existing `*_shadow.png`).

**Order.** (1) HQ (Hall) as the test, bake idle + C1-C3 + one damage state only. (2) Art director judges it in an in-game capture beside the Footman and Peasant. (3) If it passes: Tower, Barracks, Smithy, Range, Farm, one per assignment, all states. HQ roof is the hero mass: two-tier blob roof with flared eaves, own emblem, seat colour on roof tiles and one banner. Not an Alliance Town Hall copy.

## 2. Environment

**Terrain method: keep the single runtime-painted canvas (one draw call, one texture), change its palette and add a small baked detail atlas.** A full baked ground texture or per-tile sprites would add bytes and draw calls for little gain on a 36 x 20 map; the painter already blends tile types smoothly. Changes in `FirstMatchTerrainArt`:
- New palette and stronger painted look: sample a tileable 128x128 baked grass/dirt/stone detail texture (3 variants each, painted in Blender or Python from the same shader ramp; about 6-10 KB each as PNG8) through the existing painter, instead of the current noise wash. Soft 3-step light ramp from the upper left.
- Edges and cliffs: soft blended edge (no pixelated dark stair-steps), plus baked **edge/cliff sprites** (rock lip, 4 orientations plus corners, drawn as props) so cliffs get volume. Fog-of-war edge fades to the horizon colour with a soft gradient, not a blocky mask.
- Water: flat deep teal with a baked 2-frame highlight shimmer and a light shore ring; bridge uses the plank material.
- Paths and dirt: warm tan, lower contrast than the grass edge, worn-in not outlined.
- Decor props (flowers, stumps, fence segments, grass tufts, small stones): 6-10 tiny baked sprites, 32-48 px cells, in one atlas, placed deterministically (seeded by cell) and sparsely, only on cells with no gameplay meaning.

**Props, all baked with the same technique at pitch 35, 46.667 px/m:**
- Trees: 3 variants (broadleaf round, slim conifer, gnarled/dark). Smaller and darker than the current giant canopy: footprint at most 2 x 2 m, height 2.5-3.5 m, so a unit clearly outranks a tree in contrast. Canopy value 10-15 percent darker than the grass.
- Rocks: 3 sizes in warm grey-brown (not blue-grey), cooler shadow, same ramp.
- Gold mine: warm brown stone and timber mouth, gold nuggets as the only saturated yellow in the map (so economy sites pop); mine glow is a small 2-frame loop.
- Stone quarry: pale cut stone blocks and a derrick; it must differ from the mine by silhouette (pale stepped quarry face vs dark mouth), and from the rocks (carved, regular).

**Value and colour rules (so units pop).**
1. Terrain mean luminance at least 0.08 below the unit and building mean (0.44 target for units): grass around 0.30-0.36, forest 0.22-0.28, cliffs 0.25-0.30.
2. Terrain saturation at most 0.45 of the seat-colour saturation (seat at least 0.65, so terrain at most about 0.30); no terrain pixel above 0.40 saturation.
3. Team colour never in the terrain: no blue or red/orange/white-blue accents in ground, trees, props or decor. Terrain hues stay 25-140 degrees, except water (180-200, desaturated). Decor flowers are cream, pale yellow and pale violet at saturation under 0.35.
4. Detail contrast on terrain is lower than on units: luminance std in a 64 px patch at most 0.06. No black outlines on terrain or decor (outlines are for units and buildings).
5. Mines and quarries are neutral-warm; gold is the only saturated terrain colour.
6. Grayscale check: a unit on grass must separate by at least 0.12 luminance.

## 3. Order of work (bounded assignments)

1. **AI-309a (game-coder, start now): HQ test bake.** Port the painted shader to the building pipeline (branch off `c/ai-302d-buildings`), bake the Hall at 300 cell, pitch 35, idle + C1-C3 + one damage state, run gates, produce a Hall-beside-Footman comparison PNG at 1x and 2x. Stop there. Out: `art/out/hall/`, gates JSON, bytes.
2. AI-309b (game-coder): Unity import of the Hall with draw scale 0.943 and the existing building hooks; in-game capture 420x740 with Footman and Peasant. Art director verdict.
3. AI-309c (game-coder): Tower, Barracks, Smithy, Range, Farm, one at a time, same gates. Silhouette lineup at 48 px (6 of 6).
4. AI-309d (game-coder): props atlas: 3 trees, 3 rocks, mine, quarry, edge/cliff set, decor. Silhouette-and-value check per prop.
5. AI-309e (game-coder): terrain painter: new palette, detail atlas sampling, soft edges, water, fog fade, path wear. Capture review, then game-playtester timing.
6. AI-309f (art director): whole-scene review against section 4 below.

## 4. Gates and budgets

- **Bytes:** per building set (all states, colour + P8 mask + shadow) at most 70 KB (up from 60 for the larger cell), HQ at most 110 KB; all six at most 420 KB. Props atlas (trees, rocks, mine, quarry, edges, decor) at most 150 KB. Terrain detail atlas at most 40 KB. New total at most 650 KB, inside the +4 MB plan budget, together with the 10 units (about 0.5 MB).
- **Draw calls:** terrain one canvas, props and buildings batched per atlas (one atlas each); no more than 6 extra draw calls over the current baseline. No new per-frame allocation, no shader change that needs a new variant.
- **Frame time:** First Land median interval no worse than the AI-265 reference (33.4 ms median, 50 ms p95, Pixel 7 emulation 412x915) and within 10 percent; game-playtester measures once, at AIA-309e, not per card.
- **In-game capture (420x740, normal zoom, from the running build, PNG under `unity/Logs/ai309/`):** HQ, one other building, a Footman and a Peasant, both seats, one tree of each kind, rocks, mine, quarry, an edge or cliff, water if present, and the full HUD. Show: no visible seam at pitch 35 vs 40; units readable against grass in grayscale; buildings not heavier in outline than units; team colour only on units and buildings.
- Verdict per criterion: pass, revise or unverified; footage not captured is unverified.

## 5. Must avoid (originality)

- Section 24 must-avoid list in full: no Alliance Town Hall or Keep shape, no central cupola with side towers, no tall blue cone tower roof, no windmill-and-barn farm, no copied blacksmith chimney and anvil sign, no crossed-sword wall emblem, no lion, griffin, wing or crown emblems, no royal blue and gold as the default.
- No Warcraft or Blizzard UI, logo, font; no trace or reference overlay of any Blizzard art in the repo; no Reforged high-detail PBR look.
- Environment: no Ashenvale or Lordaeron-like canopy colour grading, no ruined-wall tileset copy, no recognisable gold mine with the sparkling blue-white roof; use our own mine (dark mouth, timber frame, nugget cluster).
- Do not give trees, rocks or mines the exact WC3 silhouette (stacked round canopy with trunk fork; fanned stone slab mine); invent our own shape family (Human: squares, banners).
- No third-party textures or AI-image textures without a provenance entry; record the Blender scripts, seeds and tools for each new asset in the provenance file.
- Cosmetic variants (when added) keep the roof as the team field and equal visibility; never cosmetic terrain that hides units.
