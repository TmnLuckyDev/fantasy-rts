# AI-020: First-match visual gate

## Checkpoint

- **Owner:** Game Art Director
- **Status:** In Progress — the corrected opening is recognizable and passes the core Human battlefield read, but the complete gate remains **Revise** pending HUD correction and dynamic evidence.
- **Dependencies:** AI-013 visual correction; AI-018 running Unity Web build; original Phaser match as the visual source of truth.
- **Files owned:** This report only. Optional marked captures may be stored under ignored `unity/Logs/ai020/`.
- **Evidence reviewed:** [original Phaser portrait](../../unity/Logs/ai013/original-phaser-portrait.png) and [corrected Unity candidate opening](../../unity/Logs/ai020-candidate/mobile-opening.png), both 1082 × 2202; earlier graybox at `unity/Logs/ai018-web-final/desktop-real-blocker.png`; `src/client/art.ts`, `src/client/voxel.ts`, `src/client/sprites.ts`, `src/client/portraits.ts`, `src/client/battle.ts`, `src/client/style.css`, and the Unity presentation code.
- **Environment:** Static comparison on Windows of the frozen Unity 6000.6.5f1 Web candidate served locally on port 4174. `unity/Logs/ai004-art-web-build.log` records `Build Finished, Result: Success` and `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6366811`. Candidate commit was pending at review time. AI-020 did not start or modify the build. No device measurement, audio check, or physical Pixel 3 check was performed.

## Frozen candidate retest — 2026-12-01

**Overall: Revise.** This is a substantial correction: at the same 1082 × 2202 portrait scale, the Unity opening now reads as Ash & Iron without labels. The exported grass treatment, cliff edge, resources, Human HQ, workers and Footmen retain the Phaser silhouettes and faction palette. Actor scale is comfortably legible and the battlefield remains the dominant screen region.

| Result | Evidence |
| --- | --- |
| **Pass** | First-glance Human-side identity; textured grass and cliff boundary; differentiated tree, stone and gold landmarks; pale masonry/cobalt Human HQ; pickaxe-led worker silhouette; sword-and-shield Footman silhouette; repeated cobalt Human ownership cues; unit/building value separation and contact shadows; large opening-state touch targets with no visible clipping. |
| **Revise** | HUD identity and information hierarchy. The candidate uses the right dark family and pale text, but lacks the original warm gold framing, resource icons/names, selection portrait/status, minimap/orientation cue, contextual grouping, and clear pressed/disabled styling. The opening grass is also markedly brighter and more uniformly mint-green than the original, weakening the painted value depth around the already bright Human art. |
| **Unverified** | Orc HQ, Peon and Grunt recognition; selected ring; move/gather/attack marker; health and damage state; construction and recruitment progress; attack anticipation/impact; four-unit crowded-fight occlusion; HQ defeat/result; animation at speed; Android safe areas; Pixel 3 frame time, memory and thermal behavior; audio. None appears in the supplied opening still. |

### Highest-value fixes

1. **Restore the Ash & Iron HUD hierarchy.** Add warm gold separators/borders, labeled resource icons, selection portrait and health/status, compact contextual orders, and a minimap or equivalent orientation cue. Retest no-selection, worker-selected and Footman-selected states at this exact viewport.
2. **Deepen the terrain value range without losing legibility.** Bring the meadow closer to the original mid-green range, retain tile variation, and use slightly stronger prop/contact shadows so pale stone, steel and flowers stay highlights rather than sharing the ground's top value.
3. **Prove the enemy and feedback layer in one short capture.** Record the same frozen candidate with Orc HQ/Peon/Grunt, a selected Human unit, visible order marker and health bars, then a four-unit HQ-side clash through impact and outcome. This is primarily missing evidence; revise only the cues that fail at playback speed.

## Baseline gate result — superseded by candidate retest

**Revise.** The earlier graybox preserved a functional match but did not read as the same game at first glance. At normal zoom it was a flat beige field with blue-gray lanes, small primitive blocks, generic gray controls, and weak hierarchy. The original is immediately recognizable through mottled green voxel terrain, illustrated resources and props, a large stone Human HQ with cobalt roofs and banners, equipment-led troop silhouettes, dark blue-green HUD panels, and warm gold trim. The frozen-candidate retest above supersedes this baseline verdict.

This is a presentation blocker, not optional polish. Labels cannot substitute for recognizable terrain, faction, structure, and unit art.

### Capture callouts

In the original portrait capture:

1. The battlefield occupies most of the screen and begins directly below a dark, gold-edged top HUD.
2. The Human HQ is the visual anchor: pale masonry, cobalt pitched roof, battlements, gate, banners, health bar, and a footprint roughly three troop heights wide.
3. Workers read through bent working poses, brown clothing, and pickaxes; infantry read through upright poses, bright steel weapons, cobalt shields or cloth, and distinct weapon profiles.
4. Grass uses several green values plus small flowers and blades. Trees, rocks, quarries, mines, cliffs, shadows, and fog edges make the map legible without a grid overlay.
5. The bottom HUD repeats the battlefield sprites as portraits and combines selection state, troop filters, minimap, contextual orders, and large touch targets.

In the reviewed Unity capture, the centered player viewport is small relative to the browser page, the terrain is almost one beige value, structures are cuboids, actor detail is too small to parse, the HUD is generic IMGUI, and no strong selection, order, health, hit, or attack feedback is evident. A browser frame is acceptable for desktop testing, but the art comparison must crop to the playable portrait viewport at comparable camera zoom.

## Required normal-zoom scene

The next comparison capture must be from a running build, not an Editor close-up or isolated asset viewer. Use a portrait viewport equivalent to 1080 × 1944 and show, in the playable camera view:

- textured land with at least one hard boundary or cliff and visible tree, stone, and gold landmarks;
- Human and Orc headquarters;
- at least one Human worker and Footman, plus one Orc worker and Grunt;
- selection and an issued move, gather, or attack order;
- visible health/damage state and one combat impact;
- the complete top and bottom HUD at its normal gameplay scale.

Camera framing should keep a standard unit at least 28 captured pixels tall and the HQ approximately 2.5–3.5 unit heights tall. The representative actors must remain recognizable without zooming the image or reading their labels. The original capture is the framing reference; exact pixel-for-pixel composition is not required.

## Acceptance criteria

Each row is judged from the running-build portrait capture at normal zoom. A row is **Pass** only when its visual evidence is present; absent evidence is **Unverified**, not assumed.

| Area | Pass criteria | Graybox baseline |
| --- | --- | --- |
| First-glance identity | In a two-second side-by-side glance, both views read as the same Ash & Iron battlefield and HUD family through palette, voxel/painterly surfaces, proportions, and interface hierarchy. No Warcraft III shapes, insignia, UI layout, or copied assets are introduced. | **Revise** |
| Terrain | Playfield is predominantly layered meadow green, not beige. Tiles use value variation and fine grass/flower marks comparable to `terrainTexture`; cliffs/boundaries use multiple stone values and a readable edge. Tree, stone/quarry, and gold/mine landmarks differ by silhouette and material at normal zoom. Traversable ground stays quieter than actors. | **Revise** |
| Human HQ | Pale sandstone/marble masonry, cobalt pitched roof, battlements, gate, banners, shadow, and health state form one unmistakable headquarters silhouette. It is the strongest friendly landmark and substantially larger than units. | **Revise** |
| Orc HQ | Timber/iron mass, vermilion roof or cloth, spikes/bone horns, heavier irregular silhouette, shadow, and health state distinguish it from the Human HQ even in grayscale or with faction color hidden. | **Unverified** |
| Worker recognition | Human worker reads as worker from brown workwear, compact/bent silhouette, and pickaxe/tool. Orc worker reads through green skin, heavier/rougher shape, tool, and vermilion cue. Both differ from infantry before labels are read. | **Revise / Orc unverified** |
| Infantry recognition | Human Footman is upright with steel sword, broad cobalt shield/cloth, pale armor highlights, and compact disciplined silhouette. Orc Grunt is broader/asymmetric with green skin, tusks, axe and vermilion/iron accents. Side and role remain readable when the two overlap partially. | **Revise** |
| Faction ownership | Cobalt/light-blue repeats on Human roofs, banners, shields/cloth, HUD accents, rings, and portraits. Vermilion/red-orange repeats for Orc equivalents. Team cue covers a meaningful visible area and is reinforced by silhouette; it is not a tiny pennant alone. | **Revise** |
| Material/value separation | Units and buildings have a light/dark range and cast/contact shadows. Pale steel/stone, saturated team cloth, skin, timber, and grass do not collapse into the same value. Friendly and enemy actors remain legible on grass, road, and resource tiles. | **Revise** |
| HUD identity and hierarchy | Dark blue-green textured panels, warm gold edging, pale text, serif display wordmark/headings, resource icons plus tabular values, selection portrait/status, contextual orders, and minimap or equivalent orientation cue match the original hierarchy. Critical resources and selected state can be found before secondary actions. | **Revise** |
| Touch readability | Interactive controls are at least 44 CSS-px-equivalent high in the captured viewport, labels do not clip, and battlefield is not reduced to a narrow strip. Safe areas do not hide controls. Selected/pressed/disabled states differ by more than text alone. | **Revise; device check unverified** |
| Selection and orders | Selected actor has a high-contrast gold/team ring that is not confused with an idle base ring. Issuing move, gather, build, and attack produces an immediate destination/target marker and visible actor response. Marker survives at least long enough to perceive (target 0.35–0.75 s). | **Revise** |
| Economy/build/recruit state | Gathering shows worker/tool motion and resource/carry or delivery feedback. Construction is visibly incomplete and progresses toward the final silhouette. Recruitment exposes queue/progress and produces a recognizable unit without relying only on a notice line. | **Unverified** |
| Attack anticipation and impact | Footman/Grunt has a readable wind-up or pose change before damage. Contact has a restrained flash, slash, dust, or hit reaction plus an immediate health-bar change. HQ damage and defeat are visually stronger than a routine unit hit. | **Unverified** |
| Crowded-fight occlusion | In a fight with at least 4 units and one HQ or resource prop, team cloth/skin, head/weapon silhouette, selection ring, target and health state stay readable. A transient effect may cross an actor but must not hide its silhouette or faction cue for more than 0.5 s. Effects render below HUD and result controls. | **Unverified** |
| Outcome state | HQ defeat is shown by the HQ reaching zero/defeat presentation and a clear result overlay; battlefield cause remains visible behind or immediately before the overlay. Victory cannot look like an arbitrary text modal over an intact HQ. | **Unverified** |
| Performance safety | Any sprite atlases, particles, animation, lighting, or shaders are measured in the Web build and later on the Pixel 3. No pass is claimed until AI-016/AI-011 records frame time and memory under a crowded fight. | **Unverified** |

## Smallest high-fidelity implementation path

Reuse the original project's deterministic art as the source, rather than approximating it with more Unity primitives.

1. Export lossless PNG snapshots or atlases from the existing canvas generators: terrain chunks and props from `src/client/art.ts`; Human and Orc HQ, worker, blade/Footman and Orc blade/Grunt frames from `src/client/sprites.ts`; selection portraits from the same entity textures. Keep a small provenance manifest naming source file, faction/kind/frame, export scale, and commit.
2. Import with point filtering, no lossy compression or mip blur for the normal mobile scale, and use camera-facing sprites or a 2D orthographic layer. Preserve the existing simulation entities and input; replace only their presentation views. Avoid a TypeScript/browser dependency at Unity runtime.
3. Start with one authored grass/cliff/resource composition and the six representative entity views. Reuse the Phaser proportions, shadows, palettes and silhouettes exactly enough to establish continuity before adding new animation frames or effects.
4. Recreate the Phaser HUD hierarchy using Unity UI with the existing palette from `style.css` (`#162223`, `#26363a`, `#1b2629`, `#efbd71`, pale text) and the existing generated portraits. Keep touch layout responsive rather than copying the browser DOM structure literally.
5. Add only the minimum feedback needed for the gate: selected ring, order marker, health bars, two-frame walk/tool/attack anticipation, restrained impact, construction progress, and HQ defeat state. Then capture the required crowded scene before expanding content.

This path keeps Ash & Iron's original, repository-owned look and avoids both generic asset-store substitution and visual borrowing from Warcraft III. Warcraft III is only a readability reference for strong silhouette, faction repetition, material separation, anticipation, and controlled effects.

## Priority findings and retest

### P0 — Restore the project-owned battlefield and actor art

**Finding:** Current primitives and flat terrain fail first-glance continuity.

**Fix:** Export/integrate the existing generated terrain, props, HQs, workers, and infantry as Unity views while leaving rules intact.

**Retest:** Produce the required portrait scene and a cropped side-by-side with the original at comparable unit scale. Run the first-glance, terrain, HQ, worker, infantry, faction, and material rows.

### P0 — Restore the HUD hierarchy and feedback

**Finding:** IMGUI buttons and notice text do not carry the original game's identity or state hierarchy.

**Fix:** Use the dark blue-green/gold Ash & Iron frame, icons, portraits, contextual selection state, health, and order feedback with touch-size controls.

**Retest:** Capture no selection, worker selected/gather order, Footman selected/attack order, queued recruit, and result states at the same viewport.

### P1 — Prove combat impact without losing tactical readability

**Finding:** Anticipation, impact, health response, and effect occlusion are not visible in current evidence.

**Fix:** Add small pose changes and bounded effects, retaining visible faction surfaces, rings, and health bars.

**Retest:** Record a 10–15 second normal-zoom clip with at least four units fighting beside an HQ or prop. Review frame-by-frame only after confirming the clip reads at playback speed.

### P1 — Measure the final representative scene

**Finding:** Pixel 3 cost is unknown.

**Fix:** After the visual gate passes in Web, hand the exact crowded scene to AI-016 and AI-011 for frame-time, memory, touch, thermal, and safe-area evidence. Reduce particles, overdraw, texture residency, or animation layers based on measurements rather than removing identity cues.

## Missing checks

- The corrected opening still verifies only the static Human opening; dynamic and enemy-side rows remain pending.
- No Orc HQ opening capture, construction/recruitment sequence, combat clip, crowded-effects capture, or HQ-defeat footage was reviewed.
- No color-vision simulation or grayscale comparison was run.
- No Android browser, physical Pixel 3, safe-area, frame-time, memory, thermal, or long-session check was run.
- No new asset export/provenance manifest was available to verify import settings or source tracking.
- No audio was reviewed; unit acknowledgement, attack impact, construction, warning, and HQ defeat audio remain outside this visual gate until a running clip is supplied.

## Remaining work and exact next action

**Remaining:** Retest the HUD correction and the dynamic enemy/combat scene from this same frozen candidate lineage, then incorporate AI-016/AI-011 mobile evidence.

**Exact next action:** Coder restores the gold-trimmed icon/portrait/status HUD hierarchy, then supplies one matched portrait capture with a selected unit and one short normal-zoom clip showing both factions, order feedback, a four-unit HQ-side clash and the outcome.
