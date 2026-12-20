# Ash & Iron art bible, wave 2: "Ember-forged fantasy"

Assignment: AI-302a. Author: Art Director (Sonnet). Date: 2026-12-21. Status: draft for art director and user approval. No code or art was changed.
Inputs: [AI-302 plan and user decisions D-302-01..04](ai-302-art-wave-2-plan.md), [AI-265](ai-265-graphic-overhaul.md), [AI-040](ai-040-wc3-style-baseline.md) (watch list stays in force), AI-161 race spec.
Provenance rules live in [art-provenance.md](art-provenance.md). The first toolchain test is [AI-302b](ai-302b-toolchain-spike-brief.md).

Warcraft III-era strategy art is a reference for **qualities only** (instant silhouette, chunky exaggeration, readable team colour). Never name, trace, copy or prompt with its units, icons, buildings, banners or console. Original Ash & Iron shapes only.

## 0. How to use this document

Every number below is a rule, not a suggestion. A deviation needs an art director note in the asset's provenance row. Section 13 is the acceptance test every asset must pass before it is committed.

## 1. Style statement

Chunky, toy-like, hand-painted fighters and buildings, lit from the upper left by a warm key light, with a cool soft shadow and a thin bright rim. The world is warm, slightly desaturated earth, so a single saturated hue, the **team colour**, is always the loudest thing on a unit. Our signature is **ember and ash**: forge glow, drifting embers, soot on stone, orange light from windows and weapons. Ember orange `#FF8A2A` is reserved for light sources and magic, never for body paint or team colour.

Three words to check any asset against: **chunky, warm, glowing**. If it is thin, grey or flat, revise.

## 2. Shape language per race

Each race has one signature shape family. A unit of any race must be recognisable as that race from its silhouette alone.

| Race | Shape family | Top profile rule | Surface language | Signature detail |
| --- | --- | --- | --- | --- |
| Human, Valorian Crown | Squares, rectangles, vertical banners | Flat or squared top (helm with a crest block, banner pole) | Plate and cloth, clean edges, rivets | Tall rectangular tabard and pennant; ember brazier on buildings |
| Orc, Bloodfang Horde | Jagged triangles, spikes, asymmetry | Ragged, one oversized shoulder, spikes or horns | Hide, bone, rough iron, lashings | Bone spikes, one huge weapon, torn banners on poles |
| Dwarf, Ironbound Clans | Circles and heavy rectangles, low and wide | Round helm or hood, wide beard mass | Riveted iron, runed bronze | Round shield, glowing rune lines (ember colour), forge chimneys |
| Elf, Sylvan Covenant | Leaf curves, S-curves, long limbs | Tall, swept-back curve (hair, hood, antler or leaf crest) | Light cloth, wood, pale metal | Long bow or staff above head height, trailing sash |
| Undead, Hollow Legion | Ragged tatters, hanging strips, skeletal gaps | Broken top: cracked crown, torn hood, uneven ribs | Bone, rusted metal, rag | Green soul-fire (`#7CF0A6`) in eyes, weapons and buildings |

Within a race: workers are rounded and small-handed with a tool as the biggest prop; melee soldiers carry the family shape in the shield or armour; ranged units are narrower with the weapon above the head line; heavy units are 1.4x wide; heroes add a unique top profile and a banner, aura prop or oversized trophy.

## 3. Proportions and exaggeration

Reference unit: Footman, 1.0 unit.

| Part | Rule |
| --- | --- |
| Head | 1/3.2 of body height (about 31 percent). Helmets add up to 10 percent over the head. |
| Hands and feet | 1.6x realistic size. |
| Weapon | Length at least 1.0x body height for melee, 1.2x for polearm and bow. Blade or head is 1.5x realistic thickness. |
| Shoulders | 1.5x torso width for soldiers, 1.8x for heavy and heroes (pauldrons, shields). |
| Legs | 25 to 30 percent of body height (short, so the upper body reads). |
| Heroes | 1.35x soldier height, at least 1.8x soldier silhouette area, plus a unique top profile. |
| Workers | 0.85x soldier height, tool is the largest prop, no armour plates. |
| Siege, ships, transports | Cell 96 or 128 (see 7); at least 2.0x soldier area. |

## 4. Palette

Shading uses a **3-step painted ramp** (shadow, base, light) plus a **rim**. Ramps are per material, not per object. Hard rules:

- Upper-left key light. Light step on upward and left-facing faces, shadow step on downward and right-facing faces. Never light from another direction, including on mirrored facings (mirror the bake, not the light; see 7).
- Rim: a 1 px light line on the upper-left outer edge of metal, cloth and wood, colour = light step + 15 percent luminance.
- Outline: 1 px dark outer edge only, colour `#1B1410` at 85 percent alpha. No interior outlines.
- Shadow step hue shifts cool (toward blue-violet), light step hue shifts warm (toward yellow). Never plain black or white inside a body.
- Luminance targets (sRGB, relative): shadow 18 to 30 percent, base 38 to 55, light 62 to 80, rim 82 to 92. Terrain mean luminance stays 125 to 145 on a 0..255 scale (AI-040), so the unit's darkest body step must sit at least 50 below the ground and its brightest at least 40 above, as AI-040 requires.

### Shared material ramps (shadow / base / light / rim)

| Material | Shadow | Base | Light | Rim |
| --- | --- | --- | --- | --- |
| Steel | `#2E3440` | `#6A7585` | `#A9B6C6` | `#DCE6F0` |
| Brass trim (desaturated gold) | `#4A3416` | `#8E6A2C` | `#C79A45` | `#F0D08A` |
| Leather and wood | `#2A1A10` | `#5B3A22` | `#8A5E38` | `#BE9266` |
| Linen cloth | `#4B4338` | `#9B9180` | `#CFC6B0` | `#F2ECD8` |
| Skin, warm | `#5A3028` | `#B9775A` | `#E0A27C` | `#F6C9A8` |
| Stone | `#3A3834` | `#7C776C` | `#B1AA98` | `#D9D2BE` |
| Ash and soot (accent) | `#16120F` | `#2B241F` | `#4A3F36` | n/a |

### Race ramps (body accent materials, avoid seat hues)

| Race | Primary cloth/armour accent (shadow, base, light) | Secondary (shadow, base, light) | Building roof/banner field |
| --- | --- | --- | --- |
| Human | Slate `#2C3646`, `#566A82`, `#8CA2BC` | Ivory `#6E6452`, `#B8AC92`, `#E6DDC4` | Mask (team) roof and banner on stone |
| Orc | Hide brown `#3A2418`, `#7A4C2E`, `#B07848` | Bone `#5C5444`, `#A89C80`, `#D8CCAC` | Mask banners on dark timber `#2E1E16`, `#5A3A26`, `#8A5C3A` |
| Dwarf | Iron `#2B2F38`, `#575F6E`, `#8E98AA` | Bronze `#4A2E18`, `#9A6428`, `#D69A48` | Mask on stone and bronze plates |
| Elf | Moss `#26382A`, `#4F7A52`, `#86B87C` | Birch `#6A5C48`, `#C4B08C`, `#EEDFB8` | Mask on leaf-roof canopy |
| Undead | Rag `#2A2830`, `#5C5A68`, `#908EA0` | Bone-grey `#4A4A40`, `#9A9A88`, `#CECEB8` | Mask on tattered banners over black stone `#24222A`, `#4A4650`, `#7A7484` |

Glow colours (never shaded, never team colour): ember `#FF8A2A`, rune/forge `#FFB347`, soul-fire `#7CF0A6`, arcane (hero spells) `#6FB8FF`.

### Seat (team) colours

Four seat ramps, saturation at least 70 percent, shadow / base / light:
Cobalt `#1D3F9E`, `#2F6DE0`, `#78A8FF`; Vermilion `#9A2418`, `#D8432E`, `#FF8B6E`; Violet `#4E2A8C`, `#8A4FD0`, `#C39BFF`; Marigold `#A8660A`, `#F2B21B`, `#FFE07A`.
These must match the game's existing seat table. Game-architect confirms the table before AI-302c; if it differs, the table wins and this section is updated. Seat hues must stay at least 30 degrees of hue away from terrain greens and the race body accents above; Marigold is only used with brass trim reduced to base `#8E6A2C`.

## 5. Team-colour mask rules

1. **Coverage:** mask area is at least 22 percent of the opaque body pixels at 40 px unit height, for every unit including workers (AI-040 AI-042 rule). Heroes at least 25 percent. Buildings at least 20 percent (roof, banners, awnings).
2. **Where it goes:** one large connected area (cape, tabard, shoulder cloth, banner, roof) plus one trim area. Not only small dots.
3. **Pattern differs, not just colour:** the mask area shape must itself identify ownership in grayscale: a banner or cape shape, with a trim stripe pattern. Test in grayscale and with a seat-swap (section 13).
4. **Mask channel spec** (a separate texture with the same layout as the colour atlas, same cell coordinates, lossless or near-lossless):
   - R = primary team area (0 or 255, soft 1 px edge allowed, values 0..255 as coverage).
   - G = team trim (secondary, brighter variant of the seat ramp).
   - B = glow mask (ember, rune or soul-fire areas that ignore the light step and render additive-lit; used for forge glow, eyes and rune lines).
   - A unused, always 255 inside the sprite and 0 outside.
5. **Shader rule (for game-coder):** final = lerp(base, teamRamp(luminance(base)), R) with G using the light step and B added at 100 percent. Team colour comes in as vertex colour or a per-sprite property that does not break batching (one material per race atlas). The mask-painted area in the colour atlas is a neutral mid-grey painted with the same shadow/base/light shape so the cloth still reads its folds.
6. Painters paint the mask in the 3D model as a separate "mask id" material (R, G, B flat emission colours). Never derive the mask by colour keying a painted texture.
7. **No team colour on:** skin, weapons' steel, terrain props, or unowned map objects.
8. Neutral units (mercenaries, critters) have no mask area. They use desaturated race ramps and a visible grey base ring.

## 6. Poly and texture budgets (source 3D models)

| Class | Examples | Tris | Albedo texture (hand-painted) | Mask | Bones |
| --- | --- | ---: | --- | --- | ---: |
| Worker | Worker | 600 to 900 | 256 x 256 | same UV, 128 x 128 | at most 22 |
| Soldier | Blade, Polearm, Ranged, Marksman, Scout, Support | 900 to 1500 | 256 x 256 | 128 x 128 | at most 24 |
| Heavy | Heavy, mounted Scout | 1500 to 2500 | 512 x 512 | 256 x 256 | at most 28 |
| Hero | Vanguard, Pathfinder | 2500 to 4000 | 512 x 512 | 256 x 256 | at most 32 |
| Siege and vessel | Siege, Transport, Warship | 2000 to 3500 | 512 x 512 | 256 x 256 | at most 20 (plus wheel/oar empties) |
| Building (if baked 3D) | all | 1500 to 6000 | 512 x 512 per stage set | 256 x 256 | n/a |

- Each model: one material for albedo, one flat "mask id" material, UV in 0..1, no overlapping UV islands, one texture per model. Textures hand-painted (flat, vertex and baked ambient occlusion allowed as a base but must be painted over). No PBR maps; the bake uses unlit albedo plus a separate shade pass (see 7).
- Naming: `{race}_{kind}_{variant}` lowercase, for example `human_footman_base`, `human_footman_anim_walk`.
- Rigs: shared humanoid rig per size class (small, medium, large), a quadruped rig, a vessel rig. Animations are shared actions retargeted per race.

## 7. Camera and bake spec

| Item | Value |
| --- | --- |
| Projection | Orthographic |
| Camera pitch | 40 degrees down from horizontal (50 degrees from vertical). 40 is a compromise between seeing faces (front) and tops (roof, heads). |
| Yaw | Facing S (toward screen bottom) = model faces camera, yaw 0. Baked facings: S (down), E (right), N (up). W is the horizontal mirror of E. |
| Light | Key light direction from upper left of the screen in all facings (azimuth 315 degrees from facing S, elevation 50 degrees). For the mirrored W facing the bake pipeline is not re-lit: accept that light comes from the upper right after the mirror, unless the unit is flagged `mirror_relight` (then a W facing is baked separately and counts as a 4th facing against the budget). Default: bake W separately for heroes only. |
| Scale | 40 px per metre of model height; soldier 1.2 m model = 48 px tall on screen; worker 1.0 m = 40 px; hero 1.6 m = 64 px. Camera ortho scale is derived: `ortho_scale = cell_px / 40` metres. Game-side scale decision (AI-302c) may multiply sprites by 1.0 to 1.4 without rebaking. |
| Cell sizes | 64 x 64 px for worker, soldier; 96 x 96 for heavy, hero, vessel; 128 x 128 siege; buildings per 8. |
| Feet anchor | The model origin (ground contact centre) maps to pixel (cell_w / 2, cell_h - 8) measured from the top-left. Unity pivot = (0.5, 8/cell_h). Same pivot for all frames of a unit. |
| Padding | 2 px transparent on all sides inside the cell, plus a 1 px edge-bleed (colour extruded into transparent area, alpha 0) to prevent mip or filter halos. Atlas rows padded by 2 px. |
| Filtering | Point or bilinear without mipmaps; sprites are baked at final pixel size so there is no runtime minification. If the sprite is later scaled by a non-integer factor, bilinear is allowed. |
| Render passes | (1) albedo (flat texture colour), (2) shade (grey, single key light plus soft fill, no shadows), (3) mask id (flat R,G,B), (4) alpha. Post-process: apply the 3-step ramp quantisation to the shade pass, multiply onto albedo, add rim and outline, quantise to the race palette. |
| Anti-aliasing | Render at 4x the cell size, downsample by area average, then quantise to palette so edges stay crisp. |
| Shadow | A contact shadow is not baked; it is a runtime ellipse under the sprite (already exists). |

## 8. Animation list, frame counts and timing

Frame counts are per facing; baked facings = 3 (S, E, N) plus the mirrored W.

| Clip | Frames | ms per frame | Loop | Notes |
| --- | ---: | --- | --- | --- |
| Idle | 4 | 200 | yes (800 ms) | Breathing, weapon or cape sway, never a full stillness. |
| Walk | 6 | 100 | yes (600 ms) | Foot contact on frames 0 and 3. Matches movement speed in the sim visually; speed scaling is done by playback rate (0.7x to 1.4x). |
| Attack melee | 5 | 120, 120, 60, 100, 140 | no (540 ms) | Wind-up frames 0 and 1 (anticipation, weapon back and body leaning away), strike frame 2 (impact frame, biggest silhouette), recover 3 and 4. Damage and hit flash fire on frame 2. |
| Attack ranged | 5 | 120, 120, 60, 100, 140 | no | Draw, aim, release (frame 2), follow-through, reset. Projectile spawns on frame 2. |
| Hit react | code-driven | 100 | no | White flash tint only, no extra frames (AI-089). |
| Death | 5 | 120 each, last frame holds then fades over 600 ms | no | Fall or collapse; final frame is a low silhouette or bone pile; no team mask on the corpse frame beyond a small cloth patch. |
| Gather (workers) | 4 | 150 | yes | Chop, mine or build swing; impact on frame 2. |
| Cast (heroes, support) | 5 | 120, 120, 60, 120, 140 | no | Rises with arcane glow on frame 2; glow is B mask channel, plus FX layer. |
| Hero aura idle | 4 | 200 | yes | Idle variant with banner or aura prop moving. |

Per unit, unique baked frames: soldier 20 per facing x 3 = 60; worker 24 x 3 = 72; hero 29 x 3 = 87 (idle 4, walk 6, attack 5, death 5, cast 5, aura 4). Gate: all clips loop-clean (first frame follows last), anchor stable (feet pixel does not jitter more than 1 px in idle).

## 9. Building spec

- Cell sizes (px): small (Farm, Wall, Tower) 128; medium (Barracks, Range, Smithy, Settlement, Port) 192; large (Elite) 224; HQ 256. Pivot: bottom centre of the footprint rectangle, anchored 6 px above the sprite bottom. Same light, bake angle (40 degrees pitch) and palette rules as units; only one facing (S).
- Footprint silhouette: must fill 85 percent of the grid footprint width at gameplay zoom so the player reads where units can stand.
- States per building (images): 
  1. Construction C1 (foundation and scaffold, 0 to 33 percent), C2 (half built, 34 to 66 percent), C3 (nearly complete, scaffolding and ladder, 67 to 99 percent).
  2. Complete.
  3. Damage D1 (below 75 percent HP: soot, cracks), D2 (below 50: fire and smoke), D3 (below 25: broken roof, heavy fire).
  4. Rubble decal (after destruction, fades away after 20 s).
  5. Activity overlays (separate small sheets): smoke loop 4 frames at 200 ms, forge glow 4 frames at 200 ms, training light 4 frames, flag wave 4 frames. All use mask B (ember) and never replace the base.
  6. About 8 stage images + rubble + overlays per building. 40 to 60 KB per building stage set (compressed) is the budget.
- HQ is the largest friendly mass (2.5 to 3.5 unit heights, AI-040), with the largest banner.
- Every building has a dark base line and a contact shadow of at least 6 px.
- Team mask: roof or banner, at least 20 percent of the visible area. No door or window in team colour.
- Every race HQ has a distinct top profile (same shape family as units). Stables and Settlement must differ in outline from the Barracks and Hall.
- Construction art must show progress without the HP bar (silhouette growth, scaffold height).

## 10. FX style rules

- Ember palette: every hit spark, glow and dust uses the race flavour colour in the light step; no pure white except the one-frame impact flash.
- Duration: contact burst 120 to 200 ms; projectile trail 200 to 300 ms; death puff 400 ms; building collapse 800 ms; fire and smoke loop.
- Size: effect at most 60 percent of the unit's footprint; never fully cover a health bar or selection ring; draw order: ground glyphs, shadows, units, FX, health bars on top.
- Caps: at most 40 live particles on screen, at most 6 per unit; no full-screen additive overdraw; additive blending only for glows (B mask colours).
- Selection ring: gold `#FFE89E` on dark `#182C26` under-stroke (AI-040), never team-coloured. Order glyph shapes unchanged from AI-265.
- Projectile per ranged type: arrow (thin line, light trail), bolt (short, heavy), spear/axe (rotates), stone (arc and dust), spell (soft glow orb in the hero's glow colour).
- FX are separate sprites in the shared FX atlas, never baked into unit frames.

## 11. Do and do not (in words)

Do:
- Give each unit one oversized hero part (huge hands, a fat sword, a giant shield) that survives at 40 px.
- Make the team-coloured mass a simple shape: a cape or tabard that you can name.
- Keep a clear dark gap between the legs and between arm and body so the shape reads.
- Paint embers, forge glow and soul-fire as lit-from-inside areas with B mask.
- Make hero silhouettes distinct from soldiers from above the shoulders.
- Use mirror-safe designs: weapon in the right hand is fine, but do not put text, a lopsided crest or an asymmetrical logo on armour that becomes wrong when mirrored.

Do not:
- Do not copy or pastiche another game's units, icons, banners or building outlines, and never put a game's name or a living artist's name in a prompt.
- Do not make thin details (rapier blades, bowstrings, thin staves) under 3 px at 40 px height.
- Do not put saturated blue, red, violet or yellow in body paint outside the team mask.
- Do not use pure black fills or pure white highlights inside a body.
- Do not put any detail at a contrast under 15 luminance steps that you expect the player to read at 40 px.
- Do not light from the right or below, and do not rely on baked cast shadows.
- Do not fill the cell edge to edge; keep padding.
- Do not let one race's roof, banner or tower motif drift into another race's shape family.

## 12. FX and palette sanity table (quick check)

| Check | Pass condition |
| --- | --- |
| Team mask share | at least 22 percent of body (units), 20 percent (buildings) |
| Ember orange in body paint | none outside B mask |
| Shadow step hue | cooler than base |
| Rim | present on upper-left edge of every metal, cloth and wood area |

## 13. Acceptance tests (every asset)

### 13.1 Grayscale test
1. Render the unit at 40 px height on the mid meadow green (`#5E7F3F`) and on road (`#9A7C52`), twice: once in colour and once desaturated using Rec. 709 luminance.
2. Put it beside three other kinds of the same race (a lineup of four).
3. Pass: a viewer who has never seen the units names the role (worker, melee, ranged, heavy, hero) correctly for at least 9 of 10 sprites in grayscale; the team mask area is visible as a bright or dark shape that differs from the body luminance by at least 15 steps.

### 13.2 40 px silhouette test
1. Take the S, E and N facing idle frame 0, fill every opaque pixel with `#000000`, scale to 40 px height (nearest neighbour), place on white and on the meadow colour.
2. A blind observer lists the unit class. Pass: 10 of 10 across five observers or agents given only the class list of that race; no more than 1 confusion between hero and soldier (zero is the goal).
3. Heroes pass if they have a unique top profile (named in the unit's card) and at least 1.8x soldier area.

### 13.3 Ownership test
Swap all four seat colours onto the same sprite: the mask area must remain at least 22 percent of the body and the unit must still be identified by the shape of the mask (cape or banner), also in grayscale and in a deuteranopia simulation.

### 13.4 Animation test
Play each clip at 1x on the meadow; wind-up must be visible as a distinct pose; impact frame must have the largest silhouette; loops must not pop; feet anchor jitter at most 1 px in idle.

### 13.5 Crowd test
Four units overlapping with health bars and selection rings: every health bar and ring remains readable, no FX hides the team mask.

### 13.6 Size and performance
Per-race atlas (colour plus mask plus FX share) at most 1.6 MB compressed; total new art at most 4 MB over the post-AI-290 build; frame time within 10 percent of the AI-265 First Land reference (33.4 ms median, 50 ms p95 in Pixel 7 emulation).

### 13.7 Provenance
A complete row in art-provenance.md with the approver's initials. No row, no merge.
