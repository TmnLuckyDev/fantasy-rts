# AI-026: Ash & Iron form language (AR-01)

## Checkpoint

- **Owner:** Game Art Director. **Plan card:** [AR-01](../../ash-iron-opgaveplan/kort/AR-01.md). **Acceptance:** [AI-024 §3](ai-024-measurement-budget.md).
- **Status:** Done (specification). Implementation goes to AR-02. Verification stays in [AI-020](ai-020-visual-gate.md).
- **Dependencies:** GR-01 / AI-019 playable scene; AI-020 verdict of 2026-12-01 (Revise).
- **Sources read:** `src/client/sprites.ts`, `art.ts`, `voxel.ts`, `portraits.ts`, `battle.ts` (rings, markers, bars), `style.css`; `unity/scripts/export-reference-art.mjs`; the 23 PNGs in `unity/Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/`; `AshAndIronPresentation.cs` and the HUD styles in `FirstMatchRuntime.cs`; `unity/Logs/ai013/original-phaser-portrait.png`.
- **Captures:** These are ignored local evidence under `unity/Logs/ai026/`.
  - `form-sheet-recognition.png` is rendered directly from `entityTexture()` in `sprites.ts`. It has eight rows: colour, grayscale, solid silhouette and team-colour-hidden, each for Human and then Orc. Its five columns are worker, blade (Footman/Grunt), Vanguard, Pathfinder and HQ, all on the generated meadow. The generator script is `.tmp/ai026-sheet.mjs`.
  - `opening-420x740.png` and `opening-420x740-gray.png` come from the frozen build at `http://127.0.0.1:4178/`: candidate `d264ea7`, WASM SHA-256 `6D85…EFC3`, 420 × 740 Chromium viewport at DPR 1, default camera, tick 60, no page errors. The capture used its own browser context and was read-only. The script is `.tmp/ai026-capture.mjs`, and luminance was measured with `.tmp/ai026-lum.mjs`.
- **Not done:** No source edits, no commit and no changes to the backlog or checkpoint index.

## 1. Three things a player must recognise in any fight

1. **Whose unit is this?** Answer it from the head and the shield or roof shape before colour. Colour then confirms the answer.
2. **What does it do?** A tool means a worker. A weapon and a guard in front mean a soldier. A crest plus an oversized gear piece means a hero. A walled mass with a gate means the HQ.
3. **What is selected, and what is threatening me?** A gold ring under my units. A red-orange notched bracket around a hostile target.

AR-02 must deliver each of these through form and value, so that each one survives the grayscale check in section 6.

## 2. Silhouette rules per role

The grid is the existing Phaser voxel grammar. Units are drawn on a 36 × 35 cell with a top-lit three-face `block()` and a contact `shadow()`. HQs are drawn on 76 × 64. Keep that grid, the 32 ppu point-filtered import and the three-value faces (top, front, side). New art extends these generators or is painted to match them. Do not swap in different packs.

| Role | Shared rule (both factions) | Human (Valorian Crown) | Orc |
| --- | --- | --- | --- |
| **Worker** | Compact and slightly hunched, with the tool head breaking the outline above head height on the right. No shield and no team cloth above the belt. | Brown work cap, oak tunic, a steel pickaxe arc, and pale or brown skin (two variants). | **Must change:** in the sheet, the Orc worker's silhouette is almost identical to the Human worker's. Add a heavier, forward-set head with a jaw and tusk notch of at least 2 px. Replace the pick arc with a straight-hafted mattock or hooked tool, and add a bone or rope bundle on the back. |
| **Soldier** (Footman / Grunt) | Upright and wider than the worker. The weapon is held high on the right and a guard sits on the left or in front. | Kite shield with a cobalt field and a brass boss on the left, a straight steel sword with a crossguard, and a flat-topped helm. The outline is symmetric and disciplined. | Asymmetric mass. An iron axe head is the top-right silhouette breaker, the shoulders are broader, and there is no left shield. Tusks are visible. This pair already passes the silhouette row. |
| **Hero: Vanguard** (melee defender) | About 1.4× the soldier's opaque area (measured: 562–580 px against 391–403). A brass crest crown, big pauldrons on both sides, and a large shield low on the left. | Crown, a round cobalt shield and steel pauldrons. | **Must change:** the Orc Vanguard is currently the Human Vanguard recoloured. Use a horned or bone crest in place of the brass crown and spiked iron pauldrons. Swap the round shield for a tall, notched slab or a wide axe-shield. |
| **Hero: Pathfinder** (ranged scout) | A tall hood peak, a bow arc on the right that reaches past the body's height, and a quiver block on the left. | Pointed cobalt hood and a brass longbow. | **Must change:** same issue as the Vanguard. Use a lower, wider hood or a fur mantle, a recurved bone-tipped bow and visible tusks under the hood. |
| **HQ** | 2.5–3.5 unit heights tall, with a central gate, two flank towers, a roof or flag apex and a contact shadow. It must be the largest friendly mass in view. | Rectangular pale sandstone keep, square battlements, a pitched cobalt roof and hanging banners. | Dark timber and iron keep, battlements of bone spikes, horns on the roof and a vermilion roof. Already distinct in silhouette and grayscale (mean luminance 105 against Human 152). |

**Hero tier cue (both factions).** Heroes keep the brass trim (crest, belt and shoulder straps) at full value on every frame. Common units never carry brass above the belt. A hero health bar always shows the dark full-detail frame (the existing `fullDetail` rule in `battle.ts`).

**Not yet in Unity:** the Vanguard and Pathfinder generators exist in `sprites.ts` but are not in the 23-texture export. AR-02 has to add `{human,orc}-{vanguard,pathfinder}-{0,1}` to `export-reference-art.mjs` after the Orc variants above are drawn.

## 3. One rule each (AR-01 DoD)

| Topic | The rule | Measurable check |
| --- | --- | --- |
| **Terrain contrast** | Ground is the quiet middle. The traversable meadow sits at a mean relative luminance of 125–145 (0–255, Rec. 709) with max − min ≤ 130. Every actor has a dark contact shadow and at least one dark edge face (at most 70) against it, plus one highlight face (at least 200). | Phaser grass measures mean 126–139. Unity 4178 grass measures **169–172** (rgb ≈ 127,189,111), so it fails. In grayscale the pale HQ wall and Footman steel almost merge with the ground (`opening-420x740-gray.png`). Fix: multiply the meadow material by about 0.80 and lower saturation slightly. Do not darken the actors. |
| **Team marking** | Each faction has a **shape cue** plus a **colour cue**. Shape: Humans are square, upright and symmetric (flat helms, kite or round shields, square crenels). Orcs are spiked, horned and asymmetric (tusks, bone spikes, notched edges). Colour: cobalt `#387fc8` family against vermilion `#cc5340` family on at least 20% of a unit's opaque pixels (measured: 21–55%). | With team colour replaced by neutral grey (rows 7–8 of the sheet), the faction must still be identifiable. That holds today for soldier and HQ only. It fails for the worker and both heroes until the section 2 changes land. |
| **Selected unit** | Selection is **gold, under the feet and closed**: an ellipse ring in `#ffe89e` over a dark `#182c26` 3.5 px under-stroke (the Phaser `ringTexture`). It is never team-coloured, so it reads the same for colour-blind players and in both factions. An idle or unselected unit shows no ring. | In the 4178 build the idle ring is a dark cylinder and the selected ring turns amber `(.96,.72,.22)`. Keep amber or gold. AR-02 should match the Phaser double stroke so the ring survives on pale ground. |
| **Enemy threat** | Threat is **red-orange, around the target and open**: four notched corner brackets in `#ff846f` with a dark under-stroke, drawn around a hostile unit or building that is being attacked or targeted. An attack order also flashes the same brackets for 0.35–0.75 s. Hostile health bars use vermilion and own bars use cobalt (Phaser `factionColor`). | A ring under the feet always means mine. Brackets around the body always mean a target. Shape alone separates the two, so the check also passes in grayscale. Today Unity shows only a red disc marker on the ground, so this is **revise** for AR-02. |

Order markers keep the Phaser colours (move `#add995`, gather `#6cdac8`, attack `#ff846f`, rally `#b0b1ff`). They also need **distinct shapes** so they are not colour-only: move is a chevron or dot, gather a tool glyph, attack the brackets, reject a crossed circle.

## 4. Materials (the hand-painted set)

Use only the existing palette from `sprites.ts`. Each material is three faces (top, front, side) plus at most one painted accent line (masonry joints, planks, blades of grass).

- **Sandstone** `#fff3c8/#d8c6a3/#a09481` and **marble** for Human walls, with 1 px mortar lines every 5 px.
- **Timber** `#a88058/#765340/#50352e` and **iron** `#9a9b7e/#596160/#3d464f` for Orc walls, with vertical planks and bone `#fff5ce` spikes.
- **Steel** `#f3f9dc/#9fbac3/#5c758f` for Human blades and armour. **Iron** for Orc weapons. **Brass** `#ffe797/#e3aa57/#a77642` is the hero and trim accent.
- **Cloth:** cobalt `#79cbfa/#387fc8/#254d91` and vermilion `#ff9a6a/#cc5340/#883832`. **Skin:** Human `#ffd8a4…` and Orc green `#bbd566/#82a94f/#587548`.
- **Ground:** the generated meadow with grass blades and flower specks (`terrainTexture`), plus grey cliff stone. Keep it lower in saturation than the cloth colours.

## 5. HUD hierarchy

The order a player should read the HUD in is: (1) resources and population, (2) selection portrait, name and health, (3) contextual orders, (4) minimap, (5) system buttons (Pause, Save, New).

- **Frame:** a dark blue-green panel `#162223` / `#26363a` / `#1b2629` with a 1 px warm gold `#efbd71` edge and an inset `#886e4d` line, as in `style.css` `.war-table`. Use a serif display face only for the wordmark and the selection name.
- **Text:** at least 14 sp for every label and value, and at least 4.5:1 contrast. Pale `#fcf0d3` on `#1b2629` is about 14:1, so it passes. **Unity 4178 fails the size rule:** at 420 × 740 (`HudScale` = 1) resource values are 10 px, the minimap label 9 px, buttons 12 px and the notice 13 px. The wordmark is also clipped at the top edge.
- **Resources:** an icon plus a short label plus a tabular value (gold coin, wood log, stone chip, house for population). In Unity today these are plain coloured squares with no label.
- **Targets:** at least 48 dp tall, with pressed, disabled and selected states that differ in fill or border as well as text (Phaser `.primary` gold fill for the main action, `aria-pressed` gold border).
- **Portraits:** reuse `entityTexture` frame 0, scaled by an integer factor with smoothing off (`portraits.ts`). The portrait border takes the owner's team colour, and heroes get an added brass inner line.
- **System buttons** sit visually below the orders: smaller, outlined only, and separated by a gold rule.
- **Do not show** the Unity template footer bar or the camera background beyond the map edge (the grey strip down the left of `opening-420x740.png`). Fill it with cliff or fog, or clamp the camera.

## 6. Grayscale and silhouette recognition check

**Setup.** Run `.tmp/ai026-sheet.mjs` (generator sheet) for each AR-02 art change. In addition, capture one running-build frame at 420 × 740, normal zoom, with both HQs, one worker, one soldier and one hero per side in a crowded four-unit fight, plus a selected unit and an attack target. Convert to luminance (0.2126 R + 0.7152 G + 0.0722 B).

| # | Check | Pass criterion |
| --- | --- | --- |
| G1 | Role from solid silhouette | Two reviewers who have not seen the labels name worker, soldier, Vanguard, Pathfinder and HQ for each faction from the black silhouette rows. Pass is 10/10 for both reviewers. |
| G2 | Faction from silhouette | The same reviewers name the faction of all 10 silhouettes. Pass is ≥ 9/10 each, with no error on HQ or soldier. **Today about 4/10 is expected**: worker, Vanguard and Pathfinder pairs are the same silhouette. |
| G3 | Faction with team colour hidden | On the team-hidden rows, faction can be identified on 10/10. |
| G4 | Value against ground | In the grayscale running capture, each actor's shadow and darkest face are ≥ 50 luminance below the local ground mean, and its brightest face is ≥ 40 above it. The meadow mean is within 125–145. |
| G5 | Selection and threat without colour | In the grayscale capture, the selected ring and the threat brackets are told apart by shape alone. Both remain visible on meadow, road and resource tiles. |
| G6 | Crowded overlap | With four units overlapping by up to 30%, every unit's head and weapon breaker stays visible. Transient effects never cover a faction cue for more than 0.5 s (the AI-020 row). |
| G7 | Colour-vision simulation | In protanopia and deuteranopia simulation (Chromium DevTools "Emulate vision deficiencies"), cobalt and vermilion stay distinct in value. Shape cues already make faction readable. |

G1–G3 run from the generator sheet. G4–G7 need the running build and are recorded in AI-020.

## 7. Cosmetic variants

- A variant may change surface pattern, trim motif, accessory **inside** the body outline, or material hue within ±15° of its own family.
- A variant must keep, unchanged: the outline and the silhouette breakers from section 2, team-colour coverage of ≥ 20% in the same family, the luminance ranges in G4, actor scale, ring and bracket size, health bar placement, and effect timing.
- No variant may be darker, smaller, lower in contrast, closer to grass or fog colours, or quieter in audio than the default. Variants must not affect visibility, hitbox, fog or matchmaking. This follows the purchase rule in `AGENTS.md`.
- Each variant passes G1–G4 on its own sheet row before it ships. The opponent may be shown the default skin, and a setting for that must exist.

## 8. Asset provenance

- **Register:** keep a `unity/Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/PROVENANCE.md` (or JSON). AR-02 creates it. Record one line per asset with: file, source (generator function and file, or author), source commit, export script and scale, licence (`repository-original` or the named licence with a URL and copy), date, and owner. Nothing ships without a line.
- **Current state:**
  - The 23 exported PNGs are repository-original from `art.ts` and `sprites.ts` via `export-reference-art.mjs`. The latest `sprites.ts` change is `40f087e`. No register exists yet.
  - `public/ashford-diorama.webp` (lobby, commit `d315f24` "original voxel diorama") is repository-original by its commit message, but how it was made is unrecorded. Record it.
  - Unity fonts are the IMGUI default. If Cinzel or Instrument Sans are adopted, record their OFL licence.
- **Forbidden sources:** ripped, extracted or traced material from Warcraft III or any other Blizzard title, fan packs derived from it, and asset-store packs without a recorded licence. Do not use AI-generated images that were prompted with another game's name or art as input.

## 9. Warcraft III: principles only, and what must stay distinct

**Borrow only these principles:** a strong role silhouette, faction repetition of colour and material, a clear light-to-dark value range, anticipation before an impact, restrained effects, and the HQ as a landmark.

**These must stay distinct from Warcraft III:**

- **Factions:** Ash & Iron's Orcs are short, voxel-blocky, vermilion and timber, with bone spikes. There are no green-skinned muscular Grunts with WC3 proportions, no Horde iconography and no red-on-black Horde banners. Humans are cobalt and sandstone with a brass sun motif. There is no lion crest and no blue-and-gold Alliance heraldry.
- **Units:** no recreations of Peon, Peasant, Footman shield heraldry or Grunt axe designs. Ash & Iron unit names that overlap ("Footman", "Grunt") must keep their own look.
- **Buildings:** no Town Hall or Great Hall shapes. The Human HQ is a square keep with flank towers. The Orc HQ is an iron-banded timber keep with horn spikes, not a WC3 hut-and-tusk hall.
- **HUD:** no ornate bottom console with a 3D portrait centre, no 4 × 3 command card, no WC3 gold-on-stone frame, and no WC3 fonts or cursor art. Ash & Iron uses a flat dark-teal panel with a thin gold rule and a responsive touch row layout.
- **Icons, effects and audio:** icons are our own sprites rendered as portraits, not painted ability icons in WC3 style. No WC3 spell effects, selection circles in its green, yellow and red scheme, unit acknowledgement lines or voice styles.

## 10. AR-02 work list for game-coder (priority order)

1. **P0 — Meadow value.** Bring the meadow mean luminance from about 170 to 125–145 (material tint about ×0.80). Retest G4 on `opening-420x740-gray.png` at the same camera.
2. **P0 — Faction shape cues.** Draw the Orc worker, Vanguard and Pathfinder changes from section 2 in `sprites.ts`, then extend `export-reference-art.mjs` with hero frames. Retest G1–G3 with `.tmp/ai026-sheet.mjs`.
3. **P0 — HUD text and hierarchy.** Text at least 14 px at `HudScale` = 1, labelled resource icons, an uncropped wordmark, and system buttons demoted. Retest with no selection, a worker selected and a Footman selected at 420 × 740.
4. **P1 — Selection and threat.** A double-stroke gold ring, red-orange target brackets, and order markers in distinct shapes. Retest G5 and the AI-020 selection row.
5. **P1 — Provenance register** for all shipped textures, including the diorama.
6. **P1 — Hide the off-map strip and the template footer** in the portrait capture.

Lighting, particle or animation additions from items 4 and 6 must be measured by game-playtester against the AI-024 budget before they pass.

## 11. Gate verdict from this review

These are AI-020 rows checked on the 4178 opening plus the generator sheet. Rows not listed keep their AI-020 status.

| Criterion | Verdict | Evidence |
| --- | --- | --- |
| Human HQ, worker and soldier silhouettes | Pass | Sheet rows 1 and 5; opening capture |
| Orc HQ and Grunt silhouettes (generator) | Pass (generator), unverified (running build) | Sheet rows 2 and 6. Orc actors are fogged in the opening. |
| Faction without colour: worker and heroes | Revise | Sheet rows 5–8 show identical outlines |
| Terrain value | Revise | Meadow mean 169–172 against the 126–139 target |
| HUD text size and hierarchy | Revise | 9–13 px labels and unlabelled resource squares |
| Selection and threat language | Revise (threat), unverified (dynamic) | Only a disc marker exists. No target brackets. |
| Crowded fight, impact, outcome, performance, audio | Unverified | Not captured in this static review |

## 12. Gate recheck for AI-034 (commit 630ecc4), 2026-12-04

Method: Art Director visual review of `unity/Logs/ai026/form-sheet-recognition-before-ai034.png` and `form-sheet-recognition-after-ai034.png` (static sheet, generator output; no code touched, no sheet re-run, no running build). Gameplay-scale and running-build behaviour remain unverified.

| Criterion | Verdict | Evidence |
| --- | --- | --- |
| G2 faction from silhouette | Pass (about 10/10 by eye) | Worker: Orc has a heavy flat-headed mattock and drooping hook against the Human curved pick. Vanguard: horns plus tall slab against crown plus round shield. Pathfinder: no hood peak and a recurved bow against the pointed hood and arc. Soldier and HQ unchanged. A formal two-reviewer blind test is still owed. |
| G3 faction with team colour hidden | Pass | Rows 7-8: every Orc pair differs from its Human pair in shape (the grey-tunic Orc worker, Vanguard and Pathfinder are not confusable with Human ones). |
| G1 role from silhouette | Revise (minor) | Orc worker tool and Grunt axe are now both a flat block at the top right, so worker against soldier relies on posture and the hook tail. Pathfinder is clearly a bow. Vanguard is clearly the largest. |
| Team-colour readability (Orc share about 0.14) | Revise (minor) | Ownership is carried by shape (G2/G3), so faction is not colour-only. But vermilion is now only a small tunic patch: the Vanguard shield hides most of it (one orange stripe), and the Pathfinder hood went from vermilion to brown, so that unit reads as brown at a glance. Cobalt Human units keep large cobalt masses, so the factions are asymmetric in colour weight at 36 px. |
| Orc Vanguard size (about 1.7x Grunt area against 1.4x guide) | Pass with note | The silhouette is the largest in the sheet and still fits the cell, so the hero tier is clear. 1.7x exceeds the guide, and the left slab is a near-flat rectangle that reads as a block rather than a shield. Optional trim below. Gameplay hitbox and selection radius must still come from the sim, not from art size, so equal visibility holds. |

### Shape and colour changes for game-coder (all inside `sprites.ts` Orc generators, P1, not blockers)

1. **Pathfinder hood:** restore vermilion (`#cc5340` family) to the hood or add a 2-cell-tall vermilion band/mantle across the shoulders. Target Orc team-colour share of at least 0.20 on the Pathfinder.
2. **Vanguard:** widen the vermilion tunic or add a vermilion cloth hanging below the belt on the right, since the slab covers the left. Make the slab stripe vermilion (`#cc5340`), not orange. Optional size trim: drop the slab bottom 2 rows and 1 column of width, and notch its top edge to break the rectangle (target about 1.5-1.6x Grunt).
3. **Worker vs Grunt tool:** make the Orc worker tool a hooked pick or mattock with the head pointing down-forward and a thinner head (2 cells tall instead of 3), leaving the flat block head to the Grunt axe.
4. **Gameplay-scale check:** the minimum Orc cue at 420 x 740 is a vermilion area of at least 6 x 5 px on each Orc unit.

### Retest

Re-run `node .tmp/ai026-sheet.mjs` after the change and add a downscaled row at gameplay scale (about 36 x 35 px) plus a grayscale row. Then check the crowded four-unit fight in the running build (AI-020, still unverified). None of these items block the AI-034 landing.

## 13. Gate recheck for AI-037 (commit 489e363), 2026-12-04

Method: Art Director static review of `unity/Logs/ai026/form-sheet-recognition-after-ai034.png` against `form-sheet-recognition-after-ai037.png` (including the new 36x35 colour and grayscale rows) and `docs/team/ai-037-orc-team-colour.md`. No code touched, no running build; gameplay-scale behaviour in a crowded fight remains unverified.

| Criterion | Verdict | Evidence |
| --- | --- | --- |
| G1 Orc worker vs Grunt by tool shape | Pass | Worker tool is now a thin, curved, down-forward hooked pick; the silhouette row shows a slim arc with a tail below the grip. The Grunt keeps the flat block head with a vertical notch. At 36 px the two read differently without relying on posture. |
| Orc team-colour weight vs Human (0.274 / 0.207 / 0.210 / 0.190) | Pass | Pathfinder hood and shoulder band, Vanguard stripe plus hanging cloth, and the tunics read vermilion in the 36 px row, comparable to the cobalt mass on the Human units. Ownership is also carried by shape (G2/G3 unchanged). Pathfinder is now slightly heavier than the Human one; acceptable, do not push further. Worker 0.19 is marginally below the 0.20 target but the tunic patch is large; accepted. The 6x5 px minimum is met by construction on the sheet, not measured in a running build. |
| Vanguard at 1.70x Grunt area (guide 1.4x) | Accepted as-is | Largest silhouette, fits the cell, hero tier clear. The optional 1.5-1.6x trim is dropped; the slab is no longer a plain rectangle (notched top, vermilion stripe). Condition: hitbox and selection radius come from the sim, not art size. |
| Crowded fight, running build | Unverified | Not captured. |

Regressions: none seen. Human art unchanged; grayscale row keeps Orc and Human pairs distinct.

Polish blockers: none. Optional: none carried forward from section 12 items 1-3; item 4 (gameplay-scale colour minimum) stays open for the running-build check.

Retest: crowded four-unit fight at 420x740 in the Unity build (AI-020), checking Orc vermilion visibility and the worker-versus-Grunt tool read under overlapping effects.

## 14. Gate recheck for AI-042 (commit 4fef8a5), 2026-12-04

Method: Art Director static review of `unity/Logs/ai042/sheet-before.png` against `sheet-after.png` (colour, gray, silhouette, 36x35 colour and gray rows) and `docs/team/ai-042-unit-shading.md`. No code touched, no running build, no blind test; crowded-fight behaviour remains unverified.

| Criterion | Verdict | Evidence |
| --- | --- | --- |
| G1 role from silhouette | Pass with note | Worker tool, Footman blade, Grunt block head, Vanguard size and horns all still read in the silhouette row and at 36 px. Note: the 1 px outline plus 4x4 weapon hand fattens every silhouette about 25 percent and fills the gaps between body and tool, so thin tools lose some contrast. Orc Pathfinder is the weak one: in silhouette the bow reads as a diagonal stick with a lower tip, and in colour it is brown-orange, so it can be taken for a club or staff. Human Pathfinder keeps the pointed hood and a clear arc. |
| G2 faction from silhouette | Pass (minor risk) | Human square-keep and pointed hood against Orc horns, hook and notched block still separate. The shared left-hand block now appears on both factions and removes one old difference at worker and soldier level; the tool head and tail still carry the call. A formal blind test is still owed (the coder did not re-run it). |
| G3 faction with team colour hidden | Pass | Gray row: Orc and Human pairs differ in head shape, tool and shoulder mass. Gray values are now more varied (ramp plus outline), which helps. |
| Team-colour readability | Pass | Shoulder plate and tabard add cobalt and vermilion in places a player sees at 36 px. Orc worker, Grunt and Pathfinder show a pale olive-green chest band that competes with vermilion; it is skin or trim, not team colour, so verify it does not read as a third colour in a fight. Orc Pathfinder vermilion is now mostly hood and shoulder strip; acceptable. |
| Painted at 36 px, or noise | Pass, with one hot spot | Outline, upper-left rim and lower-right shade read as one coherent light on 12 of 16 cells and give clear body-to-grass separation, much better than before. It reads as clean pixel art, not yet painterly texture; that is acceptable at this size. Noise: Orc Pathfinder (brown, olive, orange, red and a white bow tip all within about 30 px) and Orc Vanguard (slab, horns, strips and cloth) are busy. Do not add more detail to either. |
| AI-040 originality guards | Pass | Footman is a short, blocky cobalt unit with a plain blade and no lion or Alliance heraldry; Grunt is a squat vermilion block-hammer orc with no WC3 axe, shoulder spikes or Horde mark. Both keep their own look. |
| Crowded fight, running build | Unverified | Not captured. AI-046 still owed. |

Regressions: Orc Pathfinder bow legibility (above). Nothing else.

Polish blockers: none.

Optional, P1 (game-coder, `sprites.ts` Orc Pathfinder only):
1. Leave a 1 px dark gap or a 2-cell light-coloured string line between the bow limbs and the body, and keep the recurved tips outside the outline growth, so the bow reads as an arc not a stick. Colour the bow wood a lighter tan than the brown pack so it separates from the body.
2. Make the Orc chest band the vermilion tabard colour or the dark skin shade, not pale olive, on worker, Grunt and Pathfinder.
3. Keep the hero-to-soldier ratio (Human 1.41, Orc 1.60) as is; do not enlarge further.

Retest: re-run `.tmp/ai042-sheet.mjs` after item 1 and compare the silhouette row; then the crowded four-unit fight at 420x740 in the Unity web rebuild (AI-020 and AI-046), checking Orc Pathfinder bow read and chest-band colour under overlapping effects.

## 15. Gate recheck for AI-033 (frozen 4182, `dde8e39`), 2026-12-04

Method: Art Director review of `unity/Logs/ai033/before-{420x740,412x915}.png` against `after-{420x740,412x915}.png`, plus a luminance sample (Rec.709, PowerShell System.Drawing) on `after-412x915.png`. No code touched and the 4182 build was not recaptured. The after captures show the opening scene with no selection only; the worker and Footman selected states, the toast and the NEW-only terminal screen are not seen here.

### 15.1 Meadow value (section 10 item 1): Pass, with a grayscale Revise

- Mean grass 131 to 141 in my patches (the Coder's green-dominant sample gives 138.8), inside 125-145. The grass is no longer the brightest mass. It reads as a mid-value ground, and the HQ, blue roof, Footman and Peasant now stand off it.
- Grayscale patch means (0-255):

| Element | Mean | Reading |
| --- | --- | --- |
| Meadow | 131-141 | ground |
| Rock cliff top | about 139 | same as meadow |
| Tree cluster | about 114 | 25 darker than grass, weak |
| HQ roof zone | about 119 | acceptable, the outline and the pale walls carry it |
| Fog | about 18 | very clear, but a hard black field |
| Units | outlined, darkest pixels 25 | separated by the AI-042 outline, not by body value |

- Units, HQ and fog separate well. Two pairs do not: **rock against meadow** is identical in mean value, so in grayscale the cliff blocks and the mine rock separate only by outline and hue. **Trees against meadow** differ by only about 25 against the AI-026 G4 target of at least 40 for the darkest face. This is a G4 Revise, but it is a terrain-pack job.
- Paths and dirt: none exist in the scene, so grass-against-path separation (target at least 15) is unproven, not failed.
- Within-grass range is 113-189 on one patch and the speckle is still a hard square pattern. Visible patch seams remain at the right edge.

### 15.2 HUD hierarchy (section 10 item 3): Pass for hierarchy and size, Revise for framing

What improved (before, after):

- Text: every label is now 14 px or more. Resources have a label (GOLD, WOOD, STONE, POP) above a bold value, and the title is clear. At 412x915 the top bar reads cleanly with no crop.
- Orders against the muted row: row 1 (GOLD WOOD STONE MOVE ATTACK STOP) is a stronger teal tile. STOP carries a danger red. PAUSE, SAVE and NEW sit on a darker, flatter row with dimmer text (mean about 41 against about 65). The two tiers read in under a second. This is the intended hierarchy.
- Minimap: the "FIRST LAND" title no longer overlaps it; it now says MAP. The selection panel text is larger and not clipped.
- Button height is about 48 px, and the labels sit with room except TRAIN FOOTMAN and CANCEL (0), which are within 2-3 px of the edge.

Remaining issues:

1. **420x740 clipping.** The page template still shifts the canvas up. The title is cut off and the resource labels (GOLD, WOOD, STONE, POP) are partly hidden above the crop, so the top bar is only half legible at the primary capture size. The Coder already notes this (AI-026 item 6). It stays a blocker for the 420x740 gate until the template is fixed. It does not affect 412x915.
2. **Resource icons are still plain flat squares** (gold, brown, grey, blue). They are labelled now, so recognition does not rely on colour, but they are not coin, log, stone or house icons. The labels are tight: "STONE 20" and "POP" touch at 412x915.
3. **The system row is muted by fill and text only**, not separated by a gold rule or a gap. Disabled, pressed and selected states are not visible in this capture. Orders are not visually grouped by kind (gather, build, command).
4. **The panel is flat.** Thin gold edge, no 9-slice bevel, no studs, no portrait slot (the left area is a dark empty rectangle with text at the right). Contrast is fine; character is not.
5. The notice line ("Select a unit. Drag open land to pan.") is 14 px but low-key grey-white on dark and sits alone in a tall dark bar that wastes about 35 px of play area.

### 15.3 AI-040 pillar delta

| Pillar | Before (AI-040) | After AI-033 | Delta | Why |
| --- | --- | --- | --- | --- |
| Terrain | 2 | 2.5 (round to 2 for the gate) | +0.5 | Value fixed, so the ground no longer fights the units. Still one flat tile, hard seams, hard fog, repeated cliff blocks, rock equal to grass in value. Tiling, edges, variants and road are untouched. |
| UI framing | 2 | 3 | +1 | Readable 14 px hierarchy, labelled resources, a distinct danger STOP and a demoted system row, MAP label fixed. It is still a flat, uniform panel with no portrait slot, flat resource chips and no state styling, so it cannot go higher before AI-044. |

The other pillars are unchanged. The average moves from about 2.4 to about 2.6.

### 15.4 Verdicts for AI-020

| Criterion | Verdict |
| --- | --- |
| Meadow value (G4, ground) | Pass (125-145 met) |
| G4 grayscale: rock and trees against meadow | Revise (rock equals meadow, trees +25 not 40) |
| HUD text size (at least 14 px) | Pass at 412x915; Unverified at 420x740 because of the template crop |
| HUD hierarchy (orders against system) | Pass |
| HUD framing and resource icons | Revise (move to AI-044) |
| Selected, toast, NEW-only terminal states | Unverified (not in the capture) |

Polish blockers: the 420x740 template crop only. Everything else is optional or moves to a later assignment.

### 15.5 Move to AI-041 (terrain)

1. Darken the tree canopy by 30 to 40 luminance or add a 1 px dark outline, and darken the cliff top (or give the cliff a dark side face) so rock sits at least 40 below or above the meadow in grayscale.
2. Keep the meadow mean as is (131-141). Add 4 variants and a path or dirt tile at least 15 away in value, and soften the seam at the right edge.
3. Fog: replace the hard black with a one-tile falloff, and hide the grey off-map strip.
Retest: `.tmp/ai033-lum.mjs` and the grayscale patch table above at both sizes.

### 15.6 Move to AI-044 (HUD framing)

1. Generated coin, log, stone and house icons in the resource cells, with 4 px of spacing so "STONE 20" and "POP" do not touch.
2. A 9-slice panel with a gold rule between the orders and the system row, plus a gap between the gather, build and command groups.
3. A round or notched portrait slot with a team border, as AI-040 section 3 describes, to fill the empty left of the selection panel.
4. Pressed, disabled and selected button states that differ in fill and border.
5. Tighten the notice bar height to about 1 line plus padding.
Keep AI-040 watch item 1: no stone-and-gold console and no grid of square ability buttons.

### 15.7 Not for AI-044 or AI-041: template crop

The 420x740 top crop (about 19 px) comes from the WebGL page template and is assigned to AI-026 item 6. Ask game-coder for a custom template with no header and a full-viewport canvas; recheck the top bar at 420x740 afterwards.

Retest: capture 4182 (or the next build, since 4182 predates AI-029) with a worker and a Footman selected at both sizes, and then a rejected tap to see the toast.
