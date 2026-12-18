# AI-265 · Unity graphic overhaul

Status: Audit checkpoint. The overhaul is In Progress. Owner: Game Coder with art direction and review. Base: `445d533`, branch `codex/ai-265-graphic-overhaul`.

The audit uses [AI-040](ai-040-wc3-style-baseline.md) for scores and originality criteria, [AI-197](ai-197-art-review-m13.md) for ranked unit and HUD fixes, [AI-177](ai-177-landmark-polish.md) for landmarks, and [AI-182](ai-182-lobby-and-build-panel-art.md) for Ash & Iron framing.

## Baseline and evidence

Milestone 21, `e99349b`, Unity 6000.6.5f1 WebGL on Windows. The live preview on 4220 serves `.tmp/playtest21-20261217/Builds/Web/`. Its served compressed WASM SHA-256 matches the frozen file, `27c27e8d5fd8db210adb1d1c894f592dd75f195bc6485b9d9fb9d40c2721d8a6`. The four files under `Build/` total 7,991,633 bytes (7.62 MiB). This is an older player than the branch base.

Fresh Playwright Chromium Pixel 7 touch contexts used 412 × 915 portrait and 915 × 412 landscape CSS viewports (2.625 device pixel ratio). The JPGs, capture drivers and JSON logs live in ignored `.tmp/ai-265/`. The scripts reuse `.tmp/ai149-lib.mjs`.

| Scenario | Portrait | Landscape |
| --- | --- | --- |
| First Land | `412x915-firstland-start.jpg` | `915x412-firstland-start.jpg` |
| Ashford Classic | `412x915-ashford-start.jpg` | `915x412-ashford-start.jpg` |
| Fight | `412x915-fight.jpg` | `915x412-fight.jpg` |
| Aldren selected | `412x915-hero.jpg` | Pending. The first tap left the landscape lobby on Normal difficulty. |

First Land and Ashford start through the normal lobby. The save records the chosen map ID. The fight uses the build's D20 dense passage fixture and freezes the strike effect at `fxtick=2`. It establishes that contact sparks and hit flashes are visible at default zoom. It cannot establish the timing of the effects during a normal match. Aldren was seeded at (7,17) in the disposable browser's own First Land save, reloaded through Resume and selected by touch. This checks the production model, selection ring and command card. The displayed HP is a seeded value. Recruitment, other hero types and mirrors remain unverified.

## Visual scores

Scale 0–5, judged at default gameplay zoom. Portrait and landscape share the asset set. The five rows group the seven AI-040 scores. Separate sub-scores preserve the earlier comparison.

| Pillar | AI-040 | Portrait | Landscape | Visible evidence |
| --- | --- | --- | --- | --- |
| Terrain | 2 | 2 | 2 | Meadow has small detail and tonal variation, with repeating squares and hard stepped fog. Ashford dirt reads against grass, with a lightly blended but stepped boundary. The landscape camera exposes a large black strip outside the map. Roads, water and cliff tops need a crossing capture. |
| Units and heroes | Proportions 3, team colour 3 | 4, 4 | 4, 4 | Worker pick and soldier shield read distinctly. Aldren's height, crown and upright sword stand out in portrait. Blue shields and red armour form large ownership blocks in the melee sample. Both scores cover the sampled kinds only. Grayscale and the AI-197 issue kinds need separate retests. |
| Buildings and props | Materials 3, doodads 3 | 3, 4 | 3, 4 | Hall stone, metal and timber separate cleanly, with stronger gradation on boulders and foliage. The large mine mouth, rails, gold seams and tree trunks hold up at gameplay zoom. Repeated cliff rocks still flatten the boundary. |
| Feedback and FX | 1 | 3 | 3 | The selection ring reads clearly in portrait. Melee contacts have white flashes, gold sparks, HP bars and an under-attack notice. The clustered flashes and HP bars compete where units overlap. Projectiles, orders, spells, construction and deaths were outside the sampled frames. |
| HUD framing | 2 | 3 | 3 | Ivory labels, consistent dark panels and bronze trim are legible at the sampled sizes. The lower command card still feels flat beside the detailed landmarks. The portrait uses a rectangular sprite area. The Warden card fits in portrait with a narrow gap above the health bar. The landscape score covers the unselected HUD, which stretches the card across a large empty span. The 14 sp, 48 dp and safe-area gates remain open. |

## Remaining slices

1. **Terrain.** Keep first priority on soft fog and readable walkable ground. Use First Land and an Ashford crossing at the same camera. Compare grass, dirt and road values and cliff boundaries using AI-040's luminance targets. Check the actual map perimeter for off-map fill.
2. **Units and heroes.** Use the AI-197 ranked requests 1–3 and the hero portion of 5. Compare Crossbowman against Archer, Nera and Vesha at default zoom, Aldren against Knight, and stronger ownership patches on Axe Thrower, Ogre, Siege and Warship. Compare both colours and grayscale.
3. **Buildings and props.** Retain the mine, tree and rock landmarks from AI-177. Give Stables and Settlement distinct profile features, check all five races and test shore buildings against real water.
4. **Feedback and FX.** Retest selections and command destinations, then melee, ranged, spells, construction and deaths in a small live fight. Keep contact effects short and reduce overlap with health bars.
5. **HUD frame.** Extend the existing bronze and dark-material palette into the hero portrait and command groups. Apply AI-197 request 4 and verify minimum text size, hit targets and safe areas.

Use the same branch for each slice. Keep presentation code in Runtime and new original assets under AshAndIron. Check the fixture pins and declare any presentation or text diffs. For each implementation slice, serve the candidate on 4243 and verify `check-web.mjs --mobile`, record build size against the 20% limit and compare same-machine frame times, save before/after captures, and update the scores. Keep the report and outbox in Git and captures in the evidence directory.

## Checkpoint

Changed files: this report and the branch outbox. The milestone 21 checkpoint records its mobile startup pass. No fresh Unity fixture or Web build was run by this audit. Browser frame interval sampling overlapped active machine workloads and serves as a diagnostic only. The first map sampling attempt timed out after captures. The D20 browser frame interval median was 600 ms portrait and 550 ms landscape under concurrent load. A quiet, serial baseline is still required. Last measured secondary quota was 89%.

Exact next action: run `node .tmp/ai-265/detail.mjs 915x412 hero` from the main checkout with the corrected landscape Play coordinates. Verify the frame shows Aldren selected, then take serial First Land and D20 timing samples before editing terrain presentation.
