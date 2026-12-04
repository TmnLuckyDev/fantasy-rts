# AI-040: Warcraft III style baseline (WC3 Style Expert, Sonnet)

Date: 2026-12-04. Review only. No code, backlog or checkpoint edits, no Unity run.

## Sources reviewed

- Captures: `unity/Logs/ai023-26400d6/valid-order-4178-420x740.png`, `valid-order-4179-412x915.png`, and `unity/Logs/ai026/form-sheet-recognition-after-ai037.png` (generator sheet, includes the 36x35 colour and grayscale rows). Build SHA is not stated on the images; the ai023 folder name implies `26400d6`.
- Code: `src/client/sprites.ts` (`entityTexture`), `src/client/art.ts` (`terrainTexture`, `propTexture`), `unity/scripts/export-reference-art.mjs`, `unity/Assets/AshAndIron/Runtime/AshAndIronPresentation.cs` (meadow tint `(.58,.72,.50)`, order marker is a flat Unity cylinder disc, `ShowMarker`), HUD style count in `FirstMatchRuntime.cs`.
- Docs: AI-026 form language (sections 10, 12, 13), AI-037 report, backlog AI-040..046.
- No external reference images were used. The reference style is described from knowledge, in words only.

## 1. Pillar scores (0-5)

| Pillar | Score | Evidence |
| --- | --- | --- |
| Materials | 3 | The sheet shows a three-face voxel grammar with top-left light, mortar lines, timber planks and a cast contact shadow. It reads as clean, hand-placed pixel art, not painted: there are no soft gradients, no painted highlights on metal and no rim light. Steel, brass and stone separate well in value. |
| Proportions | 3 | Big heads, hands and weapons are present, and the Vanguard is 1.70x the soldier's area, which is clear hero-tier chunkiness. In the 420x740 capture, units are about 36 px tall against a roughly 100 px HQ. Workers and soldiers are close in scale and there is little ornament on heroes beyond the crest. |
| Team colour | 3 | Cobalt and vermilion shares are 0.19-0.27 on the sheet and the factions separate in shape (AI-034/037). In gameplay the cobalt shield and tabard read, but at about 36 px the mass is a patch rather than a banner or shoulder plate. The Peasant (brown) next to the Footman has no team accent at all. |
| Terrain | 2 | One repeated 8x8 meadow tile with flat green blocks. Tile edges are hard squares; the 412x915 capture shows visible patch seams. Fog is hard-edged black or dark-green squares. Cliffs are the same grey rock repeated in a column down the left edge, and there is a grey off-map strip. There is no road, water or dirt in the sampled view, so value separation of ground types is unproven. Grass is still the brightest large area (AI-026 asked for a mean of 125-145). |
| Doodads | 3 | The forest cluster, rocks and mine have dark contact shadows and chunky silhouettes, and read at a glance. Three forest and three rock variants exist, but the same rock block repeats along the cliff, and the mine and gold pile are small relative to their importance as a resource. |
| UI framing | 2 | Flat dark panels with a thin gold border, tiny square resource chips, a square (not round) portrait slot, and uniform flat rectangular buttons. Text is cramped and clipped ("Idle" is cut off in the portrait box, "TRAIN FOOTMAN" almost fills its button). There is no carved or metal-and-wood feel and no framed round portrait. The tiles are 48 dp-ish, but nothing groups orders from system buttons. This matches the AI-026 HUD revise verdict, pending AI-033. |
| Feedback | 1 | The selection indicator is not visible in either capture. The order marker is a flat yellow disc (about 0.8 units) that pulses; in 412x915 it sits on the HQ roof and obscures a faction cue. Attack is a red disc. There are no brackets, hit flashes, spell glows or projectile trails seen. The AI-026 spec (gold double-stroke ring, notched red brackets) has not been implemented. |

Average about 2.4/5. The sprite layer (units, HQs) is the strongest asset, so the look is "clean voxel diorama", not yet "painted".

## 2. Originality check

Too close to Warcraft III: none found. Human HQ is a square sandstone keep with cobalt roof and flank towers, the Orc HQ is dark timber with bone spikes, and the HUD is a flat dark-teal panel. No gold-on-stone console, no 4x3 command grid, no copied icons, fonts or unit designs.

Watch items for the wave (guards, not findings):
1. AI-044 must not drift toward a bottom console with a large central portrait and a grid of square ability buttons. Keep the touch row layout and a round portrait slot that is ours (diamond-notched or brass-studded, not a stone-and-gold ring).
2. AI-045: no green/yellow/red selection circle trio. Keep gold double-stroke ring (own) and red-orange brackets, as AI-026 section 9 already says.
3. AI-042: any "painted" restyle must keep the square-keep Human and spiky-timber Orc shapes; do not add lion/griffin or tusk-hall motifs.
4. Unit names "Footman" and "Grunt" overlap with the reference. Keep distinct looks (already true).

## 3. Targets per assignment

Pipeline reality: `sprites.ts` and `art.ts` are procedural canvas generators (rect, block, poly, shadow) exported by `export-reference-art.mjs` to 32 ppu point-filtered PNGs. A painted feel is reachable inside this pipeline by adding gradient ramps, dithered shading, rim light and blended edges as more generator code; true brush-painted texture (soft noise, hand-drawn highlights) needs new authored assets. The Unity side currently draws sprites as quads on a flat ground; terrain blending and glows are cheaper in generator output than in shaders (AI-024 budget).

### AI-041 Terrain (art.ts `terrainTexture`, export script, `AshAndIronPresentation.cs` meadow material)

1. Value: bring the walkable meadow to a mean luminance of 125-145 in the gameplay capture (now bright, about 170 per AI-026), keeping max-min at most 130. Check with the AI-026 luminance script at 420x740 and 412x915. Pipeline: tint constant in `AshAndIronPresentation.cs` or `grass` colour in `art.ts`. Fully reachable.
2. Break tiling: add at least 4 grass variants plus dirt and road patches so no 8x8 tile repeats visibly; measure with a tile-hash or seam check (no more than 2 adjacent identical tiles). Reachable procedurally; export 4 meadow variants.
3. Blended edges: ground-to-road and ground-to-cliff transitions use a 2-4 px dithered or soft-alpha edge, not a hard square. Measure: edge pixel row has at least 3 distinct intermediate luminance values. Reachable in `terrainTexture`; Unity needs an overlay or transition tile layer (modest code).
4. Separation: grass versus dirt/road mean luminance differ by at least 15, and cliff top versus ground at least 40 (AI-026 G4). Reachable.
5. Fog edge: replace hard black squares with a 1-tile soft falloff or darker-green blend; the map border (grey strip) hidden by cliff or fog fill. Needs a small Unity change (clamp camera or fill); art itself cheap.

Retest: new before/after sheets at 36 px and grayscale, plus the frozen Web capture at 420x740 and 412x915, G4 luminance check, `npm run check`, `npm test`, AI-024 frame budget.

### AI-042 Units and heroes (`sprites.ts` entity generators)

1. Painted shading: add a 3-step ramp with a darker bottom edge and a bright top-left rim on steel, brass, cloth and skin on every unit. Check: at least 5 distinct luminance steps per unit body, rim pixels at least 40 above the body mean. Reachable in generators.
2. Hero ornament: heroes carry extra brass (shoulder straps, crown or crest) and are at least 1.4x soldier area (already 1.7x Orc, check Human); common units carry no brass above the belt. Reachable.
3. Team colour mass: put a team-colour banner or cape or shoulder plate on every unit, at least 0.22 share at 36 px for all, including the Peasant and Orc worker (0.19 now); at least 6x5 px vermilion/cobalt visible in a gameplay capture. Reachable; measure with the AI-037 share script.
4. Exaggeration: enlarge weapons and hands about 10-15% while keeping the 36x35 cell; silhouette must still pass G1/G2 (10/10 blind, ≥9/10 faction). Reachable, watch the cell edges.
5. Dark outline: a 1 px darker outline on the silhouette's outer edge, so units separate from the meadow (G4: shadow plus darkest face at least 50 below ground, brightest at least 40 above). Reachable.

Needs authored art only for expressive animation (walk/attack frames beyond the 2 frames now); out of scope for the wave.

Retest: `.tmp/ai026-sheet-37.mjs` rows plus 36 px colour/grayscale rows, silhouettes G1-G3, crowded fight at 420x740 (AI-020), Phaser tests green.

### AI-043 Buildings and doodads (`sprites.ts` HQ/barracks/farm, `art.ts` `propTexture`)

1. Building shading: same ramp, rim light and mortar/plank detail as AI-042; add a ground contact shadow of at least 6 px and a dark base line. Check: darkest face at most 70 luminance, brightest at least 200 (AI-026). Reachable.
2. Landmark HQ: 2.5-3.5 unit heights tall and clearly the largest friendly mass, with larger banners as team colour (at least 0.20 share). HQ is about 100 px in the capture: check it stays largest and that no marker covers the roof. Reachable.
3. Mine prominence: scale the gold mine up and add a bright gold-pile highlight so it reads at 36 px as a resource (gold luminance at least 40 above its surroundings). Reachable.
4. Doodad variety and outline: at least 5 rock variants and 4 tree variants, each with a dark outline or contact shadow; no more than 2 identical doodads adjacent along cliffs. Reachable in `propTexture`; Unity placement may need variant selection (small code).
5. Barracks and farm get distinct silhouettes (barracks: weapon rack or banner; farm: field strips), checked by the silhouette row. Reachable.

Retest: sheet at 36 px, grayscale, silhouette; frozen build capture showing HQ, mine, trees; G4.

### AI-044 HUD framing (must follow AI-033; `FirstMatchRuntime.cs`, `AshAndIronPresentation.cs` is not involved, new UI textures from a small generator)

1. Framing: generator-made 9-slice panel with a dark beveled metal-and-wood look (brass corner studs, inset line) in our own palette. Check: panel edge has at least 3 distinct bands and the 1 px gold rule stays. Needs 9-slice textures generated by script (reachable) or authored.
2. Portrait: round or notched slot with a team-colour border, a brass inner line for heroes and `entityTexture` frame 0 at an integer scale; the name never clips (fix the "Idle" clipping). Check: no clipped text in the three AI-026 states.
3. Resources: icon (coin, log, stone chip, house) plus tabular value at least 14 sp, 4.5:1 contrast. Icons are small generated sprites (reachable).
4. Buttons: raised/pressed/disabled/selected states that differ in fill and border, at least 48 dp tall, orders grouped separately from Pause/Save/New with a gold rule. Check with a Playwright tap test on 420x740.
5. Minimap: framed with a title bar that does not overlap the map (the "FIRST LAND" title overlaps the minimap now).

Realistic note: the frames and icons can be generated in the same pipeline, but a carved look with real depth, plus a custom font, needs authored assets; the font licence needs a PROVENANCE line (OFL). Avoid ornament that approaches a WC3 console.

Retest: no-selection, worker and Footman states at 420x740 and 412x915, tap targets ≥48 dp, text ≥14 sp, AI-026 G-checks, 4-way review for resemblance.

### AI-045 Feedback effects (`AshAndIronPresentation.cs` `ShowMarker`, `FirstMatchRuntime.cs`, sprite generators for glyphs)

1. Selection ring: gold `#ffe89e` ellipse on a dark `#182c26` under-stroke, drawn under feet, never team-coloured, no ring when idle. Check: ring visible on meadow, road, in grayscale (G5), and diameter scales with unit size. Reachable via a generated ring sprite on a flat quad; replaces the disc primitive.
2. Order markers: distinct shapes per AI-026 (chevron/dot for move, tool glyph for gather, brackets for attack, crossed circle for reject) in the Phaser colours, 0.35-0.75 s fade, and never covering a faction cue for more than 0.5 s (marker currently sits on the HQ roof). Reachable.
3. Threat brackets: four notched `#ff846f` corners with a dark under-stroke around a targeted hostile. Check G5 by shape alone. Reachable.
4. Hit flash: a 2-frame white or additive tint on the target for 0.1 s, plus a small floating number or spark. Check: no frame budget regressions (AI-024). Reachable with a tint, no shader change.
5. Spell glow: a soft additive radial sprite under or around the caster for 0.4 s, at most 30% of the unit's footprint so it does not hide units. Reachable but must be measured by the Playtester against AI-024; escalate to Opus only if a shader or lighting change is needed.

Retest: frozen Web capture, a four-unit fight at 420x740 (G5, G6), colour-vision emulation (G7), and AI-024 frame timing.

## 4. Biggest gain per effort and order

Biggest likeness gain per effort: **AI-041 (terrain)**. It is the largest area of every frame, currently the weakest hand-painted element (flat, bright, tiled, hard-edged), and fixes are generator-only (value, variants, dithered edges, fog fall-off). It also unblocks AI-026 G4 for every later asset. Second: AI-045 feedback (score 1/5, cheap to fix, and a user-visible quality leap). AI-042 (painted shading plus team colour mass) is third; its changes are large in number but small in code.

Recommended order:
1. AI-041 terrain (first, because the unit shading and outline in AI-042/043 should be tuned against the final ground value).
2. AI-045 feedback (parallel-safe if only one writer touches `AshAndIronPresentation.cs`; schedule it with or right after AI-041, since both edit that file).
3. AI-042 units and heroes.
4. AI-043 buildings and doodads (reuse AI-042's ramp helpers).
5. AI-044 HUD framing, **only after AI-033 HUD fixes land** (so it frames the fixed layout and text sizes).
Then AI-046 gate on a frozen build.

Single-writer note: AI-041 and AI-045 both touch `AshAndIronPresentation.cs`; serialize them. AI-042/043 both edit `sprites.ts`, so serialize or split by function.

## Checkpoint

- Assignment: AI-040
- Status: Done (review). Not committed, no files changed besides this report.
- Files: `docs/team/ai-040-wc3-style-baseline.md` (new).
- Decisions: baseline scores terrain 2, feedback 1, UI 2, materials/proportions/team colour/doodads 3; no originality finding; order AI-041, AI-045, AI-042, AI-043, AI-044 (after AI-033), AI-046.
- Checks: visual review of two gameplay captures and the AI-037 sheet only. No scripts run, no luminance measured in this review (luminance figures are from AI-026). Build SHA not verified on the captures.
- Remaining: coordinator to record the report in backlog/checkpoint; Art Director to confirm scores.
- Exact next action: coordinator dispatches AI-041 (terrain) to the Game Coder with the five targets in section 3, and records this baseline as the AI-046 comparison point.
