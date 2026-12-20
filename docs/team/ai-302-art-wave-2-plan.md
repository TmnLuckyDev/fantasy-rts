# AI-302 · Art wave 2 plan ("clearly cooler" units and buildings, all races)

Status: plan only, to be executed later. Author: Art Director (Sonnet). Date: 2026-12-20. No code or art was changed.
Builds on AI-265 (terrain, units, buildings, FX, HUD frame; scores 3-4/5). It does not redo it. Style baseline: [AI-040](ai-040-wc3-style-baseline.md). Race data: [AI-161 spec](ai-161-races-spec.md).

## Evidence

- Live build `https://ash-and-iron-unity.onrender.com`, Pixel 7 style viewport 412 x 915, DPR 1, normal touch tap on Play Now, 15 s into a First Land match (Valorian, Normal). Captures: `unity/Logs/ai302-live-1.png` (lobby), `unity/Logs/ai302-live-2.png` (gameplay). Driver `.tmp/ai302-shot.mjs`. The served SHA and wasm hash were not frozen, so scores below are a planning read, not a gate verdict. The live build may predate the AI-265 slices, so the AI-265 scores (units 4, buildings 3, FX 3) are used where the capture cannot contradict them.
- Pipeline today (read only): every unit and building is **procedural pixel art painted in C#** at runtime. `FirstMatchKindArt.cs` (863 lines) plus one file per new race (Dwarf, Elf, Undead, 420-485 lines each) and `FirstMatchStructureArt.cs`, `FirstMatchWorkerArt.cs`, `FirstMatchTerrainArt.cs`. Older kinds still use 32 ppu point-filter PNGs exported from the Phaser generators (`export-reference-art.mjs`, approval-gated, not touched). Animation today is 2-frame walk plus a code-driven lunge, flash, spark and death fade (AI-089), not drawn frames. Terrain is one painted canvas per map.
- Content size: about 12-13 unit rows and 10 building rows per race (Worker, Blade, Polearm, Ranged, Marksman, Heavy, Siege, Scout, Vanguard hero, Pathfinder hero, Transport, Warship, plus Support for Elf and Undead; HQ, Barracks, Range, Farm, Smithy, Tower, Wall, Elite, Settlement, Port), 5 races.

## 1. Honest assessment at gameplay zoom (412 x 915)

In the capture a Hall is about 140 px wide, a unit about 35 px tall. The Hall, mine and trees are the best-looking objects. Units are small clean pixel sprites; two Footmen and three Peasants are easy to tell apart from the Hall but not from each other by anything except a tool or weapon. The black unexplored area is a large share of the screen at match start, and the HUD strip at the top (resource chips) has cramped, partly clipped labels ("STONE", "POP 5/10" touch the chip edges).

| Category | Score | Single biggest weakness |
| --- | --- | --- |
| Units | 3.5 | Tiny, static-looking pixel dolls: 2-frame walk, no readable anticipation, so they feel like tokens not fighters. Workers and soldiers share one body plan. |
| Heroes | 3 | Only about 1.4-1.7x a soldier; a banner and crown but no aura, no distinct idle, no sense of "champion". |
| Buildings | 3.5 | One static image each; no construction stages, no damage states beyond a HP bar and weak fire, no activity (smoke, lit windows, animation while training). Stables and Settlement still similar. |
| Resources | 4 | Mine, trees and rocks are the strongest props; gold seams could glow and be harvested visibly (stock shrinks). |
| Terrain | 3 | Warm and readable after AI-265, but still flat; stepped fog edge, little height, few decals, off-map black fill dominates the first screen. |
| FX | 3 | Contact flash and spark exist, but no projectile trails, no spell glows, no death or collapse spectacle; crowded overlap competes with HP bars. |
| HUD | 3 | Bronze trim is good; text and chips are cramped, the portrait is a rectangle, the command card is flat. (Out of scope for the unit and building wave, but it frames them.) |

Overall about 3.3/5. It is tidy and readable but "clean pixel diorama", not "cool". The gap is life (animation, damage, activity), size of silhouettes and painted depth, not cleanliness.

## 2. Target look

**Style statement ("Ember-forged fantasy").** Chunky, exaggerated, toy-like silhouettes with oversized heads, hands, weapons and shoulders; each race built from one signature shape family (Human: squares and banners; Orc: jagged spikes and hides; Dwarf: round shields and heavy rectangles with rune glow; Elf: leaf curves, long limbs and bows; Undead: ragged tatters, bone and green soul-fire). Saturated team colour on a large, high-contrast mask (cape, tabard, banner, roof), hand-painted materials with a warm key light from the upper left, soft cool shadow, and a warm, slightly desaturated terrain so units pop. Ash-and-ember accents (glowing forge, embers, soot) are our signature, not borrowed. Warcraft III-era readability is a principle reference only: no copied unit designs, icons, names, roof or banner motifs, or console layouts (AI-040 watch items stay in force).

**What "cool" means on a phone (the measurable bar):**

1. **Silhouette**: each unit identifiable in a flat black fill at 40 px tall, 10 of 10 blind; each race's units share a shape family; heroes at least 1.8x soldier area with a unique top profile.
2. **Size**: raise unit on-screen height from about 35 px to about 48-56 px (camera or sprite scale, decided in the slice), keeping tap targets and crowding workable (check with game-rts-gameplay-expert).
3. **Animation** (frames per unit, loop at 8-10 fps): idle 4 frames (breathing, weapon sway, tail or cape), walk 6-8, attack 5 with explicit anticipation (wind-up 2 frames, strike 1, recover 2), hit react 1-2 (reuse flash), death 5-6 (fall, then fade or bone pile). Workers add a gather loop (4-6). Heroes add a cast (5).
4. **Team colour**: a dedicated mask channel (not a tint of the whole sprite), at least 22 percent of the 40 px body area, in a hue that separates from terrain and from other team colours and also differs by pattern (banner shape, trim) so it survives grayscale and colour blindness.
5. **Buildings**: three construction stages (foundation and scaffold, half built, complete) plus 25, 50 and 75 percent damage states (cracks, then fire and smoke, then ruin) and an activity layer (chimney smoke, glowing forge, flag motion, training light). HQ is the largest friendly mass, 2.5-3.5 unit heights.
6. **Impact FX**: projectile with trail per ranged type, ground dust on heavy steps, hit spark in the attacker's flavour, spell glow in the hero's colour, building collapse puff, unit death puff. Caps: at most N concurrent particles on screen, no full-screen overdraw, and a crowded-fight retest (4 plus units) where HP bars stay readable.
7. **Shadows**: a soft contact shadow under every unit and building, consistent light from the upper left.
8. **Materials**: three-step painted ramp (shadow, base, light) plus a rim light on metal, cloth, leather and wood; 1 px dark outline on the outer edge only.

## 3. Production approach options

| Option | Look | Animation cost | Size and perf | Risk and cost |
| --- | --- | --- | --- | --- |
| A. Hand-authored 2D sprite sheets (pixel or painted), code-painted as today or imported PNG atlases | Crisp, matches current identity, painted look reachable at 64-96 px cells | High: about 25-30 frames per unit, 12 units plus 2 heroes per race; the largest authoring bill | Small if atlas-packed: 70 px cells, 30 frames, about 150-250 KB per unit (PNG 8-bit palette), about 15-25 MB total unoptimised, 5-9 MB with palette, atlas and WebP or Crunch | Needs an artist or very strong tooling. Pure code painting (today's approach) does not scale to animation. |
| B. 3D models (low-poly, hand-painted textures) rendered offline to 8-direction sprite sheets (bake pipeline, e.g. Blender script) | Consistent lighting, easy team-colour mask render pass, volume and shading for free, rotations (8 facings) | Medium: animate once in 3D, bake all frames; cost is dominated by modelling and rigging | Largest textures (8 dirs x 25 frames) so use 4 facings plus mirroring: about 100 frames per unit at 64 px. Needs strict atlas and compression budgets | Best quality-per-hour for a small team. Requires a Blender or similar toolchain, bake script and licensing record. Camera is top-down 3/4 so 4 facings plus flip is enough. |
| C. Real-time 3D (skinned low-poly meshes, URP) | Best lighting and rotation; true shadows | Animation clips are cheap to author | Heavy on WebGL mobile: draw calls, skinning, GPU memory; WASM already near 15 MB; conflicts with 1000-unit flow-field goal (parity prompt) unless GPU-instanced VAT (vertex animation textures) | Highest technical risk; changes the whole renderer and risks the frame budget. Not recommended for this wave. |
| D. Hybrid: 2D hand-painted bodies, FX and buildings; code-driven secondary motion | Cheapest | Low: 6-10 frames per unit, rest procedural | Smallest | Clearly better than now but only 1 to 1.5 points, not "clearly cooler". |

**Recommendation:** B for units and heroes (3D low-poly modelled, hand-painted textures, baked to 4-facing sprite sheets with an extra team-colour mask pass), and A or hand-painted 2D for buildings (3 construction stages and 3 damage states are naturally static or short loops; modelling them in 3D and baking is also fine and keeps light consistent). Keep the existing procedural code painter only as a fallback and for placeholders. Reject C for this wave; revisit later for the 1000-unit VAT path if the product direction demands it.

**Frame budgets (per unit, 4 facings with mirror = 3 unique plus flip, so counts shown are per facing):** idle 4, walk 6, attack 5, death 5, plus gather 4 for workers and cast 5 for heroes: about 20 frames per facing, 60 unique frames at 64 px (the 3 facings), 5 bytes and below per pixel after palette. Target 120-200 KB per unit after atlas and compression, 40-60 KB per building stage set; total new art payload at most **4 MB compressed on top of the build** (decide with AI-290's final size), loaded in per-race atlases so only the two races in a match load (about 1.2-1.6 MB per race) and the rest is streamed or lazy.

**Budgets and gates:** compressed player at most +4 MB over the AI-290 post-shrink baseline (the build is about 15 MB today); First Land median frame interval no worse than the AI-265 reference (33.4 ms median, 50 ms p95 in Pixel 7 emulation) at 412 x 915; sprite batching must keep draw calls flat (one atlas per race, one for FX); no per-frame allocation (FX pools exist, AI-089); `check-web.mjs --mobile` pass; fixture pins unchanged (presentation only).

**How assets get made:**
- *Commissioned artist* (best result): one contract 3D or 2D artist with a style bible and the vertical slice as the test brief; pay per race or per asset set; work-for-hire assignment of copyright in writing.
- *In-house or AI-assisted*: AI image models can produce concept sheets and texture painting bases; allowed only as concept or texture input that a human repaints and cleans, never as shipped final sprites, unless the licence of the tool is recorded as granting commercial use with no third-party style or character claims. Do not prompt with a living artist's name, a franchise, or a Warcraft, Age of Empires or similar unit name; no img2img from third-party art.
- *Procedural* (today's C# painters): fine for terrain and decals, not for animation.

**Provenance rules (apply to every card):**
1. Every shipped image, model, texture, sound and font has an entry in a provenance file (`docs/team/ai-302-provenance.md` or the repo's existing provenance record) with: file path, author or tool, date, source files (.blend, .psd, prompts), licence, and who approved it.
2. Commissioned work: signed work-for-hire or full-assignment agreement stored with the source files; the artist's source files (layered or 3D) are delivered.
3. AI-assisted work: record the tool, version, licence text, the prompt and the seed, the human edits made, and the output used. No AI output goes into the build without a human review for similarity to existing franchises. Prefer not to use AI for final characters if the licence is unclear.
4. Third-party assets only if CC0 or a paid licence that allows commercial redistribution; record the licence URL and a copy of the licence.
5. Originality check by the art director against AI-040's watch list before each card passes: no copied designs, silhouettes, icons or names.
6. No Blizzard, Warcraft, Age or Total War assets, extracted files or traced shapes; no inspiration boards in the repo.

## 4. Race-by-race asset list

Shared per race: 12 unit rows (Worker, Blade, Polearm, Ranged, Marksman, Heavy, Siege, Scout, Vanguard hero, Pathfinder hero, Transport, Warship), 10 building rows (HQ, Barracks, Range, Farm, Smithy, Tower, Wall, Elite, Settlement, Port). Elf adds Druid (Support), Undead adds Necromancer (Support): 13 units each.

| Race | Units | Heroes (inside units) | Buildings | Frame sets (units x about 20 frames per facing) | Building art sets (stages and states, about 9 images each) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Human (Valorian Crown) | 12 | 2 | 10 | 12 | 10 |
| Orc (Bloodfang Horde) | 12 | 2 | 10 | 12 | 10 |
| Dwarf (Ironbound Clans) | 12 | 2 | 10 | 12 | 10 |
| Elf (Sylvan Covenant) | 13 | 2 | 10 | 13 | 10 |
| Undead (Hollow Legion) | 13 | 2 | 10 | 13 | 10 |
| **Total** | **62** | **10** | **50** | **62** | **50** |

Plus shared resources and props: gold mine (full, half, empty), tree variants (4), rock variants (5), stone quarry, wall segments, bridge, about 12 pieces. Plus shared FX sheets: 6 projectile types, 4 spell glows, dust, smoke, fire stages, 2 death puffs, collapse, order and selection glyph polish: about 25 FX sprites or small sheets. Naval units (Transport, Warship, Port) are lower priority within each race because they only matter on water maps. Wall and Farm are low-animation (damage states only).

Rough volume: 62 unit rigs (about 3,700 baked frames) and 50 building sets (about 450 images) plus 12 props and 25 FX. A good artist or team using the 3D-bake pipeline can do the first race at a high bar in about 3-5 weeks; the others reuse rigs and animation clips, which is why a shared humanoid rig, two sizes and a quadruped rig should be built first (Section 5, card b).

## 5. Sequenced cards

Every card needs: art-director score at 412 x 915 (target: the card's category 4 or better, never below the AI-265 baseline), size within the budget above, frame-time check with game-playtester (First Land median at most the reference plus 10 percent, p95 at most 60 ms), a provenance entry, grayscale and silhouette check, fixture pins unchanged (presentation only), and `check-web.mjs --mobile` pass. Gate verdict words: pass, revise, unverified.

| Card | Scope | Gate |
| --- | --- | --- |
| AI-302a | **Decisions and bible.** Decide pipeline (user decisions 1-3 below), write the art bible (style statement, shape families per race, palette per race, team-colour mask rule, light direction, frame budgets, naming), set up the provenance file, and fix the size and frame budgets with AI-290's numbers. | Art director and user approve; no art yet. |
| AI-302b | **Toolchain spike.** One rig and one bake (3D to sprite sheet with team-colour mask), or the chosen 2D equivalent; import into Unity as one atlas; unit swap behind a presentation flag; measure size and frame time with 40 units on screen; test mask in grayscale. | Frame time within budget at 40 units; bytes per frame measured; provenance entry. |
| AI-302c | **Vertical slice: Human, all 12 units and 10 buildings** (plus Aldren and the second hero) with idle, walk, attack, death, construction, damage states; heroes with cast and aura. Include the first-screen composition (camera scale, unit size decision). | Art director at least 4.5 per category at 412 x 915, side-by-side vs the live build, 4-unit crowded fight, blind silhouette test, size under 1.6 MB for the race atlas, frame time. User plays and approves the look. **Hard stop: scale only after the user signs off.** |
| AI-302d | **FX pack**: projectiles, spell glows, dust, death and collapse, fire and smoke, tuned for crowded overlap and HP bars; shared by all races. | Crowded fight retest; particle caps; frame time. |
| AI-302e | **Orc** units and buildings (reuse humanoid rig; hulking variant, boar mount if any). | Per-race gate as c; side-by-side with Human for faction recognition. |
| AI-302f | **Dwarf** units and buildings (short wide rig). | Same. |
| AI-302g | **Elf** units and buildings (tall rig, Druid). | Same. |
| AI-302h | **Undead** units and buildings (skeletal rig, Necromancer). | Same. |
| AI-302i | **Naval and shared**: Transport, Warship, Port art per race (if not covered), siege polish, resources (mine states, trees, rocks), terrain decals and fog edge polish to match the new unit scale. | Shore test against real water. |
| AI-302j | **Cosmetic variants hook** (links AI-301 hero customisation): palette swap and mask-driven variants for heroes with equal gameplay visibility. | Variants keep faction and unit recognition. |
| AI-302k | **Integration, optimisation and release gate**: atlas packing, compression (WebP or Crunch, palette), lazy race loading, size and frame audit on a real phone, all-race mirror captures, provenance audit. | Final art-director gate per criterion in AI-020; size inside budget; physical phone frame time. |

Order of dependency: a, b, c (stop for the user), d, then e-h in parallel if capacity allows, then i, j, k. HUD framing (AI-265 slice 5, AI-273, AI-275) is not part of this wave but its text and target gates must pass before the final art-director verdict.

**Recommended vertical slice:** AI-302c, Human, all 12 units, both heroes, 10 buildings, in one live First Land and one Ashford scene, with a 4-unit fight. Human first because it is the default seat, is already in every test, and the art-director baseline exists. Provenance and pipeline decisions are proven on one race before four more are paid for.

## 6. Decisions the user must make

1. **Production path:** commissioned artist or studio (best quality, cost and schedule risk), in-house with AI-assisted concept and human painting (cheapest, provenance risk), or hybrid (artist makes the Human slice and style bible; in-house scales it).
2. **2D or 3D-baked-to-2D** (recommended: 3D low-poly baked to 4-facing sprites; 2D only if an experienced 2D animator is available). Real-time 3D is not recommended now.
3. **Budget and time:** money and weeks per race; whether to ship race by race or all at once; whether the art wave pauses gameplay work.
4. **Size budget:** accept up to +4 MB over the post-AI-290 build and per-race lazy loading (otherwise the unit frame counts must drop to about 12 frames).
5. **Unit scale on screen:** raise unit size by about 30-40 percent (fewer units visible) or keep the present zoom (smaller detail gain). Needs gameplay sign-off.
6. **AI policy:** whether any AI-generated image may be used in shipped assets, concept only, or not at all.
7. **Race order after Human** and whether the naval units are in the first wave.

## User decisions (2026-12-21)

The user chose to follow the art director's recommendations:

- D-302-01 Production method: units and heroes are low-poly 3D models with hand-painted textures, baked offline to 4-facing sprite sheets (plus mirroring) with a team-colour mask pass. Buildings are hand-painted 2D or baked 3D, with 3 construction stages and 3 damage states. No real-time 3D in this wave.
- D-302-02 Budget gates as recommended: at most +4 MB compressed over the post-AI-290 build, per-race lazy atlases, and frame time within 10% of the AI-265 First Land reference.
- D-302-03 Sequence: AI-302a (art bible, provenance file, budgets), AI-302b (toolchain spike), then the Human vertical slice AI-302c with a hard stop for the user's sign-off before the other races.
- D-302-04 AI policy: follow the plan's provenance rules. AI output may be used only as concept or texture input with a human repaint; the tool licence and the prompt are recorded; no franchise or artist names in prompts.
- D-302-05 (2026-12-21) Who makes the assets: our own agents (Claude and Codex) with Blender, following the art bible and the provenance rules. No commissioned artist.
- D-302-06 (2026-12-21) Time: no deadline; quality gates decide, not the calendar.
- D-302-07 (2026-12-21) Unit on-screen scale: decided by the playtester (game-playtester) from the AI-302b spike, with the art director's and RTS expert's input; the playtester's verdict is final.
- Blender: the user approved installing it with winget (2026-12-21).
- D-302-08 (2026-12-21) Sign-off flow: the art director's approval is enough to continue. When the art director approves the Footman, the agents go on to the other units without waiting for the user; the user reviews and approves them later. This replaces the blocking user sign-off in D-302-03 (the user still sees every approved unit; the coordinator shows captures at the next contact).
