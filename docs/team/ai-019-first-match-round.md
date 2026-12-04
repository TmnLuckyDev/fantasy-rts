# AI-019 First-match architecture and acceptance

**Owner** Game Architect  
**Dependencies** AI-009 rules, AI-012 Android bootstrap, AI-014 runtime and budgets, AI-004 playable scene, AI-018 browser build. The RTS Gameplay Expert and Art Director provide independent checks of the same candidate.  
**Baseline** `origin/main` at `d2362d48db88636f70ef0cadbca3e608cc2c10f1`. Round start `91c35d09090a7d6e2ba65f786e1e88e3a50367c8` on `ai-004-first-unity-match`.

## Decision

Advance the existing `FirstMatch` scene in `fantasy-rts/unity/` with Unity 6000.6.5f1, the built-in renderer and the offline C# tick. Deliver one Human-versus-Orc opening and one smooth fight on `first-land` in portrait. Use the existing Phaser game to identify Ash & Iron on sight. Use Warcraft III for general principles of silhouette, material and feedback readability. Keep the existing Phaser/Node and Render paths operational.

AI-014 verified the separate Quantum prototype at `377a6b7a0df4aeb91e9620c3ac4c897855511020`. It pins Unity 6000.3.25f1 and URP 17.3.0 and describes a manually installed Quantum 3.1.0 SDK, rules exports and opening/economy/movement work. Its pinned documentation provides neither a verified playable scene nor an Android build. Use `Reference/data/rules.json` and its TypeScript provenance as additional read-only rule evidence. A move to Quantum would change the toolchain and simulation before this offline portrait match has device evidence. Revisit runtime and network authority as a separate online architecture decision when there is a verified candidate to compare. [AI-014 reconciliation](ai-014-unity-round-architecture.md)

AI-004 has a built ARM64 APK and executable C# fixtures for opening economy, queue and save recovery. Those fixtures exercise the rule and storage helpers. The player-facing `FirstMatchRuntime` still owns much of its own tick and construction/production behavior. AI-018 records desktop mouse gathering, building, recruitment, combat and same-origin checkpoint reload, plus portrait Chromium emulation startup and gestures. The victory run exposed an outcome save bug. The fix at `e553d79` built successfully and still needs an end-to-end victory/reload retest on the latest candidate. Physical-device touch, frame pacing, memory and Android save/reopen remain pending. [AI-004 evidence](ai-004-unity-gameplay.md) · [AI-018 browser evidence](ai-018-web-playtest.md)

## First-match gates

### Recognizable art in a running build

- Capture the Phaser Human opening and a Human–Orc contact frame before selecting assets. Keep the matched Unity screenshots at default portrait zoom. Preserve the Peasant's blocky proportions, working clothes and tool, the Footman's steel and blue shield silhouette, and the Grunt's broad green figure, weapon and warm banner color. Use the Town Hall's blue pitched roof, sandstone masonry, flanking towers and brass gate, and the Great Hall's red roof, tusks, posts and dark timber/iron. Carry the same visual cues into the first Barracks and Farm. [Phaser entity art](../../src/client/sprites.ts) · [Block shading](../../src/client/voxel.ts)
- Give the fixed land map the same meadow and earth variation, stacked gray-green rock, stepped trees, framed gold mine and pale quarry geometry. Keep route edges, deposit affordances, and silhouettes readable against the terrain and explored fog. Treat props as presentation of the existing simulation cells. [Phaser terrain and props](../../src/client/art.ts)
- Use the Phaser dark charcoal-teal panels, warm brass trim, pale labels, faction-accented selection portrait and distinct resource glyphs. At opening, the viewport shows the worker and HQ together with gold, wood, stone, population and the active contextual action. At contact, the selected unit, destination or target, both teams and passage remain identifiable during an overlap or hit. Adapt action placement to portrait safe areas and preserve the touch targets below. [Phaser HUD styles](../../src/client/style.css)
- Start with the coordinator's 23 original Phaser canvas exports under `unity/Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/`. The exporter samples grass, terrain props, both factions' buildings, and worker and infantry frames from repository code. Use point filtering and retain meaningful sprite proportions and ground footprints in the portrait camera. Keep camera, geometry and HUD viewport changes clear of game-rule authority. Capture in the playable scene under actual game input and record any Unity transforms so the reviewer can reproduce both views. [Reference exporter](../../unity/scripts/export-reference-art.mjs)

### Touch, simulation and persistence

- Start clean through the normal scene launch in airplane mode. Use touch alone for worker selection, gather, build, recruit, scout through the pass, command combat units, fight the Orc response and destroy the full-health enemy HQ. Record first accepted order and recruit, deposit/delivery values, build progress and cost, spawn, first reveal, first strike, outcome and total match duration. Run a second check from a mid-match save and cold reopen the finished match at its victory screen. A desktop browser run can establish the loop locally with its input mapping. AI-011 owns the Android evidence.
- The runtime must preserve cargo on reissue and reject incompatible actor kinds, blocked movement and hidden enemy targets without mutating state. Verify a revealed enemy, retreat to explored fog, and confirm the hidden entity cannot be precisely targeted or seen. Use deterministic AI-009 checkpoints for delivery, construction, spawning, fog, melee and HQ rules where the current player-facing implementation is touched. Use the fixed 20 Hz clock and existing save adapter, and verify any persisted-data changes on both earlier and new save generations. [AI-009 scenarios and tick rules](ai-009-first-slice-rules.md)
- Prioritize visual identity, fog and visible command feedback before group controls or armor parity. A single-unit control route is acceptable for this demonstration if players can win and the Gameplay Expert records its cost in taps or coordination. Fixed legal construction sites are provisionally acceptable if surfaced to the player. Game Coder owns group controls, exact placement, full AI milestones, armor and melee timing, remaining roster and any broad simulation extraction as AI-004 follow-ups. Retest group orders through touch and armor through AI-009 casualty timing. Pull those two follow-ups forward if a single-unit fight cannot be completed or damage timing materially distorts it. AI-004 remains open until its rules obligations are closed or explicitly re-scoped.

## Mobile budgets set before measurement

Use the AI-014 baseline of a physical Pixel 3, stock Android 12/API 31, ARM64 portrait. Record exact SHA, APK hash, editor, build type, graphics API, quality, resolution, thermal state, navigation mode and display/font scale. Collect the normal match in airplane mode and retain the AI-014 scripted stress case with 20 units per side converging on the same passage. Use a developer-only fixture through the ordinary rendering and tick paths if the scripted combat requires it. Record a cold five-minute battle and a twenty-minute session with repeated combat and resume. [AI-014 measurement plan](ai-014-unity-round-architecture.md) · [AI-016 event log](ai-016-first-match-playtest.md)

| Metric | Budget and sampling |
| --- | --- |
| Frame pacing | Cap the minimum-device profile at 30 fps. In steady movement, combat and gestures, p95 frame interval ≤ 36.7 ms, p99 ≤ 50 ms, worst ≤ 100 ms. Use display presentation timestamps or a system trace. Capture Unity CPU/GPU timings separately to locate the cost and verify the 20 Hz simulation clock. |
| App memory | Sample total PSS after warmup, during combat, every two minutes during the sustained run and after returning to the comparable workload. Target sampled peak ≤ 400 MiB and post-warmup growth ≤ 50 MiB. Record OS thermal state and repeat the frame and input checks at the end. |
| Touch | Frequent HUD hit regions ≥ 48 × 48 dp, with ≥ 8 dp between neighboring controls. In 30 scripted taps, targets, pans and pinches, require zero unintended orders and visible feedback on each accepted or rejected order. Measure p95 touch-to-feedback ≤ 100 ms using high-frame-rate capture or paired timestamps. |
| Readability | Essential text ≥ 14 sp equivalent and ≥ 4.5:1 contrast on its HUD background. Check both navigation modes and verify safe-area coverage and clipping. At default zoom, three testers should each identify both teams, selection, passage and fog states without coaching from a grayscale capture. In the color capture also record recognition of the worker, HQ, terrain and active HUD action. |

Editor, browser and emulator observations can inform fixes. Record the environment on every result and keep the physical-device sign-off with AI-011.

## Ownership and sequence

| Owner | File area and evidence |
| --- | --- |
| Game Architect (AI-019) | This report and handoff. Coordinator owns backlog and checkpoint index. |
| RTS Gameplay Expert and Art Director | Each owns their own task report. Use the same candidate and comparable Phaser scenarios. Record expected and observed behavior, screenshot or timestamps, severity, owner and exact retest. Gameplay covers parity, intentional touch adaptations and feel. Art covers identity, zoom, HUD, overlap and hit readability. |
| Game Coder (AI-004, AI-013 for later polish) | Unity `Assets/AshAndIron/` and `Assets/Scenes/FirstMatch.unity`, plus asset metadata. Place new presentation in a dedicated view/asset folder. Keep input glue, save/platform adapter and simulation changes focused where the slice requires them. Use one writer for `FirstMatchRuntime.cs` and scene/asset wiring. Keep Android smoke and local WebGL entry points usable. |
| Game Playtester (AI-016, AI-011) | Own session logs and screenshots. Run the existing fixtures and the full touch or mouse flow on the identified build, then repeat device-specific checks when physical hardware is available. |
| Game Reviewer (AI-017 or assigned review) | Own review report. Independently verify high-impact expert and playtest findings against code and build, including save compatibility, result reload, command legality and any changed authoritative values. |
| Game Marketing | Own draft and estimate evidence in its report. Use the verified build facts for external claims. Preserve the existing fair-monetization boundaries. |

Start with the paired reference views, then wire one visual opening and passage fight through normal gameplay. Run the Unity opening verifier and focused runtime regressions for changed behavior. Build the existing Android and local WebGL targets from one revision and attach the expert evidence from that candidate. Retest blockers through the playtester, then ask the reviewer to check the fixes. If browser reference files are changed in a separately authorized task, follow the repository's `npm ci`, `npm run check`, `npm test` and focused Playwright checks.

## Checkpoint

- **Assignment and status** AI-019 Done. Bounded runtime, visual identity, parity priorities, ownership and pre-measurement budgets documented. The coordinator relayed the Gameplay Expert and Art Director's early criteria and supplied the source assets. Implementation and build verdicts belong to their own assignments.
- **Files and results** This report only. Verified local Git refs and Unity 6000.6.5f1. Read the recorded Android fixture/build and browser results, current runtime and Phaser sprite, terrain and HUD references. No new gameplay or device measurements were run for this architecture handoff.
- **Quota** Local handoff check reported 14% primary and 38% secondary against the 90% wrap threshold.
- **Remaining** Playtester confirms the build acceptance protocol. AI-004, AI-011 and AI-013 retain their own implementation, device and polish status.
- **Exact next action** Playtester checks that the two portrait views, fog/command tests and full HQ/save sequence each have a reproducible procedure before the coordinator hands them to the coder.
