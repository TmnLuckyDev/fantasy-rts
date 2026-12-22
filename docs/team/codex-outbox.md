CODEX FINISHED

# Codex outbox

## AI-269/307 / Claude finish - 2026-12-22

- Status: Done on `c/ai-269-finish` (not pushed). Fixture marker green on run 2, 602 pins 0 diff, dev web build on 4266, check-web --mobile PASS, 390x844 touch walkthrough done. Details: `ai-269-finish.md`.
- Weak spot: online fog awaits AI-251.
- Next action: phone playtest, then merge.

## AI-273 / Claude finish - 2026-12-22

- Status: In Progress on `c/ai-273-finish` (not pushed). Codex's command-card branch merged onto main a0b053e; worker ATTACK added; WebGL dev build and 390x844 / 412x915 touch walkthrough done, `check-web --mobile` PASS on port 4260.
- Fixture: not green yet. Both allowed runs stopped on stale assertions (320x568 counts lines, empty-card HintSlots); both are fixed in source plus an Elf slot 3 assertion, but a third run is needed for the marker and the pin diff.
- Details: `docs/team/ai-273-finish.md`.
- Next action: one `RunOpeningEconomy` in `.tmp/ai-273`, pin diff against `.tmp/pins-current.txt`, then merge.

## AI-245 / Claude finish - 2026-12-22

- Status: Done on `c/ai-245-finish` (not pushed). Merged `codex/ai-245-abilities-ferries` onto main 65f55fe.
- Parity: `world-parity.ps1` WORLD_PARITY_OK, 32 scripts, 0 diffs at tolerance 0 (abilities, ferry, five fight replays included).
- Goldens: the six `skirmish-*.golden` regenerated (stale since AI-331 plus new World.qtn fields); golden phase passes.
- Fixture: one `RunOpeningEconomy`, exit 0, marker present, 602 pins, 0 diff. Fixture runs: 1 of 4.
- Details: `docs/team/ai-245-finish.md`.
- Next action: coordinator merges `c/ai-245-finish` into main; then AI-273 and the HUD cards.

## FINISH ONLY handoff - 2026-12-22

Owner: Codex Game Coder. Rebased onto Claude's `origin/ai-004-first-unity-match` at `b4eaa5d`. All blocked card tips below are published on their listed branches.

| Assignment | Status | Checkpoint and evidence | Exact next action |
| --- | --- | --- | --- |
| AI-242 | Done | Rebased integration merge `eb88f2d`. Saved P1 gate matched 17 replays at tolerance zero and the opening fixture passed all 574 pins. | Included in the combined fixture below. |
| AI-243 | Done | Rebased integration merge `3e65b0b`. Saved P1 gate matched 19 scripts and 9,020 checkpoints at tolerance zero and the opening fixture passed all 574 pins. | Included in the combined fixture below. |
| AI-244 | Done | Rebased integration merge `e2a8009`. Saved P1 gate matched 24 scripts and 22,125 checkpoints at tolerance zero and the opening fixture passed all 574 pins. | Included in the combined fixture below. |
| AI-242â€“244 rebased integration fixture | Blocked | Claude's AI-319 and AI-320 Unity fixture processes were active on Unity 6000.6.5f1 Windows. Five saved pre-rebase logs contain the success marker and match the 574 tracked pins in order. | When the shared editor is free, run `FirstMatchFixtureVerifier.RunOpeningEconomy` on this branch and compare against `docs/team/codex-pins-baseline.txt`. |
| AI-245 | Blocked | `codex/ai-245-abilities-ferries` at `8fd69d1`. OracleRunner verified abilities and ferry boarding, pickup, sailing and landing. Depends on AI-239 and AI-244. Shared Unity lane occupied. | Bootstrap with `-SkipParity -ForceCodegen -SdkPackage "c:\projects\Ash and Iron\.tmp\quantum sdk\Photon-Quantum-3.1.0-Stable-2313.unitypackage"`, then run all P1 comparisons at tolerance zero and the 574-pin opening fixture. |
| AI-273 | Blocked | `codex/ai-273-command-card` at `15a60e5`. Shared Unity lane occupied. Opening pins, WebGL/mobile startup and the 412 Ã— 915 portrait interaction checks are pending. | Stage over the rebased integration and run the fixture, then follow the card's player gate. |
| AI-303 | Blocked | `codex/ai-303-training-hud` at `6a86c92`. C# syntax passed. The queue strip can cancel its newest recruit through the shared `CancelNewest` command. Shared Unity lane occupied. | Verify cancellation, then run the opening fixture, mobile WebGL startup and the 390 Ã— 844 training walkthrough. |
| AI-304 | Blocked | `codex/ai-304-worker-hud` at `f28795a`. Headless planner and Oracle checks passed on First Land and Ashford. Shared Unity lane occupied. | Run the opening fixture and mobile WebGL startup, then verify the Workers screen and bulk Gather orders in both backends, including Quantum seat 1. |
| AI-305 | Blocked | `codex/ai-305-combat-feedback` at `1ccf4e3`. Whitespace passed. Shared Unity lane occupied. Enemy damage numbers online require the Quantum visibility grid. | Run the opening fixture and mobile WebGL startup, then verify visible hits, tap-to-jump alerts and ripples at 390 Ã— 844. |
| AI-269 / AI-307 | Blocked | `codex/ai-269-phone-awareness` at `757c574`. Static checks passed. Shared Unity lane occupied. AI-251 owns the Quantum fog grid needed for full online acceptance. | Run the opening fixture and verify minimap drags, fog, follow, centre and zoom steps in a 390 Ã— 844 mobile build. |
| AI-296 | Blocked | `codex/ai-296-review-followups` at `4d4f54d`. Whitespace passed. Shared Unity lane occupied. N-6 affects Claude's fog renderer. | Run `WorldCombatTest`, P1 parity and the opening fixture, then measure p50 and p95 for `Recompute`, computer `Sees` and `PassesAmbush` in the 1,000-unit Skirmish bench. |

AI-303 through AI-305 share the HUD with AI-273 and AI-269/307 and follow those cards. AI-296 follows the AI-295 review. The pending cards remain on their checkpoint branches. No new assignment or graphics work was started.

`check-hygiene.mjs` and the integration whitespace check passed. The named Git stash preserves the pre-rebase uncommitted checkpoint and local Unity import changes. Local Codex quota data was unavailable.


## Integration status â€” 2026-12-21 evening

- Rebased `codex/integration-20261219` onto `origin/ai-004-first-unity-match` at `d051bdf`. AI-287, AI-238 follow-up, AI-265 HUD, AI-282, AI-299 and AI-289 are already upstream.
- Last green fixture: AI-299 on Unity 6000.6.5f1 Windows Standalone, `.tmp/ai-290/unity/Logs/ai299-fixture.log`. Its ordered 574 pins match `.tmp/pins-current.txt` exactly. The tracked baseline now includes the three AI-301 pins and drops the two wall drag-to-cancel pins superseded by AI-299.
- AI-242 is In Progress from draft `98945ed`. The tower and wall P1 scripts, prior world parity and opening fixture gate are pending. AI-243 retains draft `9221bf4`. No new card is integrated. Quota reporting was unavailable.
- Exact next action. Complete AI-242's tower and wall P1 parity and compare the opening fixture to the 574-pin baseline before merging.

## Prior integration status
### AI-269 / Codex mobile UI - 2026-12-21

- **Status** Blocked on full Quantum fog projection and the Unity gate. HUD source work continues on `codex/ai-269-phone-awareness`. The current Quantum match view returns no visibility grid and the shadow state fills it as visible. AI-251 owns the authoritative projection. Avoid using the placeholder for enemy minimap contacts.
- **Blocker** Claude's Unity job still occupies the shared editor budget, so Standalone and WebGL portrait validation are pending even for the oracle HUD path.
- **Exact next action** Complete the local minimap and camera implementation with authoritative fog where present, then test on both backends once the AI-251 projection and the shared Unity lane are available. AI-307 camera controls are scoped into AI-269 by the Wave 8 instruction.

## Coordinator handoff - 2026-12-21

- AI-242, AI-243 and AI-244 are integrated on the Claude base `2284436`. Verified that all three saved opening logs include the success marker and match the 574 tracked pins in order. The post-rebase Unity run remains pending while Claude's editor is active.
- AI-245 is pushed separately at `7c87485` on `codex/ai-245-abilities-ferries`. OracleRunner verified seven active abilities and a ferry replay with boarding, pickup, sailing and landing. The card's outbox records the automatic-review rejection and the pending Quantum bootstrap, replay comparison and opening fixture.
- AI-273 is the active HUD card. AI-275, AI-269, Wave 8, then the Wave 7 buffer follow the inbox order. No new Unity job was started during this handoff.
- Exact next action. When Claude's Unity job exits, run the rebased integration fixture on Unity 6000.6.5f1 Windows Standalone and compare the 574 pins, then run AI-245's card gate.

### AI-273 / Codex mobile UI - 2026-12-21

- **Status** Blocked on the Unity gate. HUD source in `codex/ai-273-command-card` puts Dismiss and Demolish behind MORE, preserves confirmations, moves SELECT beside the selection panel and uses touch wording in battle. See the [AI-273 report](ai-273-command-card-ergonomics.md).
- **Checks** Whitespace passed. Static review restored the original bottom-height calculation and pinned start notice, and updated the obsolete card assertions. The compact selection panel and narrower minimap still need portrait testing.
- **Blocker** Claude's Unity job still occupies the shared editor budget. No code compilation, ordered pin comparison, WebGL/mobile startup, or touch walkthrough yet.
- **Exact next action** Run the Windows Standalone opening fixture against the 574 pins, then verify the WebGL portrait layout and confirmation paths on the mobile viewport.

## Integration checkpoint - 2026-12-21

- Rebased Codex integration onto Claude's `origin/ai-004-first-unity-match` at `2284436`. The rebase preserved AI-242 and AI-243 and resolved conflicts in historical outbox entries. Their source and recorded Unity gates were carried forward.
- Merged AI-244 (`6bedc47`) at `47fc5a7`. Its pre-rebase editor gate matched all 24 P1 scripts and 22,125 checkpoints at tolerance zero. Its opening fixture matched all 574 ordered pins. The rebased card and merge have identical trees. See the [AI-244 report](ai-244-heroes.md).
- The post-rebase opening fixture is pending. Automatic review rejected starting it while Claude's Unity job in `.tmp/ai-301a` was active. No Codex Unity job was started.
- AI-245 is In Progress from `47fc5a7`. It depends on AI-244 heroes and AI-239 movement. The required acceptance is P1 abilities and Board/Unload parity, all earlier P1 scripts, and the 574-pin opening fixture.
- Exact next action. Continue AI-245's source port and run the pending rebased integration fixture when Claude's editor is available.

## AI-244 / Codex game coder - 2026-12-21

- **Status** Done on `codex/ai-244-quantum-heroes` from `117a9b1`. Quantum Train now carries heroes through Hall gating, deterministic production, XP, levels, death, replacement and Undead corpses. Local Quantum skirmish selects `pvp1v1` and the Hall card receives match progression.
- **Checks** Unity 6000.6.5f1 Windows Standalone, 24 P1 scripts and 22,125 checkpoints equal at tolerance zero. One opening fixture passed all 574 ordered pins. See the [assignment report](ai-244-heroes.md).
- **Exact next action** Merge `codex/ai-244-quantum-heroes` into `codex/integration-20261219` for AI-245.

## Integration status - 2026-12-21 evening

- Merged AI-243 at `fecc508` after AI-242. AI-243 passed 19 P1 scripts and 9,020 checkpoints at tolerance zero across seven areas, including the six accepted AI-221 progression rows. Its Windows Standalone opening fixture passed all 574 ordered pins.
- Integrated tip `117a9b1` passed the Unity 6000.6.5f1 Windows Standalone opening fixture, exit 0 and 574 ordered pins unchanged. Evidence: `.tmp/codex-ai-243-unity/unity/Logs/integration-ai243-opening.log` and its `.pins.txt`. The fixture reused the bootstrapped card worktree at the integration commit.
- AI-244 is In Progress from `117a9b1` in `.tmp/codex-ai-244-unity`. Its hero recruitment, XP, levels and corpses use the AI-301 data. AI-251 owns full progression HUD projection.
- Exact next action. Complete AI-244's per-race Quantum hero replays, compare the existing P1 world suite at tolerance zero and check the 574-pin opening fixture.

### AI-243 / Codex game coder (2026-12-21)

- **Status** Done on `codex/ai-243-progression`, implementation `25aef56` on the accepted AI-242 merge `f39cb5c`. Quantum startup, commands and simulation run Hall upgrades and all seven research lines, including PvP Hall 3 hero gating.
- **Checks** Unity 6000.6.5f1 Windows Standalone passed all 19 P1 scenarios and 9,020 checkpoints at tolerance 0 across seven areas, including the six accepted AI-221 progression rows. Opening fixture exited 0 with all 574 ordered pins byte-identical. See the [assignment report](ai-243-progression.md).
- **Exact next action** Merge `codex/ai-243-progression` into `codex/integration-20261219`.

## AI-242 integration checkpoint

- Integration is based on `origin/ai-004-first-unity-match` at `d051bdf`. AI-287, AI-238 follow-up, AI-265 HUD, AI-282, AI-299 and AI-289 are already upstream.
- Merged AI-242 at card tip `4e82f8a`. All 17 P1 replays matched at tolerance zero across six areas. The card's Unity 6000.6.5f1 Windows Standalone fixture passed with 574 ordered pins unchanged.
- Integrated tip `f39cb5c` passed the Windows Standalone opening fixture at the same Unity editor version. Unity exited 0 with all 574 pins byte-identical as ordered lines. Evidence: `.tmp/codex-ai-242-unity/unity/Logs/integration-ai242-opening.log` and its `.pins.txt`. The fixture reused the bootstrapped card worktree at the integration commit.
- AI-243 is In Progress from draft `9221bf4`, rebased onto the passing integration. Its Fortress completion and tower Reach hooks, AI-221 accepted rows and research/Hall P1 gate are pending.
- Exact next action. Complete AI-243's research and Hall P1 replay, verify all earlier world parity and compare the opening fixture to the 574-pin baseline.
- Exact next action. Recheck the integrated tip with the existing card worktree's bootstrapped editor, then continue AI-243 from draft `9221bf4`.

### AI-242 / Codex game coder (2026-12-21)

- **Status** Done. `codex/ai-242-structures-combat`, simulation and replay evidence at `e4fc741` on base `d051bdf`.
- **Changed** Quantum world rules, actor schema, nav, command dispatch and capabilities. Added tower and wall P1 replays. The oracle accepts tower hits against HQ, and the Quantum replay reproduces that behavior.
- **Checks** Unity 6000.6.5f1 Windows batch. All 17 P1 replays match in six areas at tolerance 0. Opening fixture exited 0 with `AI004_OPENING_FIXTURES_SUCCEEDED`. All 574 pins matched in order with zero additions or re-pins. See the [assignment report](ai-242-structures-combat.md) for log paths and checkpoints.
- **Open work** AI-243 owns the Fortress Engineering trigger and tower Reach bonus. Device input and player build capture were outside this simulation gate.
- **Exact next action** Merge `codex/ai-242-structures-combat` into the AI-004 integration branch.

## Prior integration status

- 2026-12-21. AI-287 is integrated at 66fa25d, and the AI-238 follow-up at 7e9c8de. This checkpoint integrates the accepted AI-265 HUD source and report from bcadc1c as a scoped patch on the existing integration base.
- Combined opening fixture passed at eddf435 on Unity 6000.6.5f1 Windows Standalone. Unity exited 0 with `AI004_OPENING_FIXTURES_SUCCEEDED`. All 573 pins matched the updated AI-282 baseline in order. Evidence: `unity/Logs/integration-ai282-hud-20261221.log` and its `.pins.txt` file.
- AI-299 has completed mobile acceptance. Its strict zero-change pin gate remains pending the decision on two wall drag-to-cancel UI logs. AI-282 passed P0 and its Unity opening fixture and is integrated.
- Exact next action. Obtain the AI-299 pin ruling before any merge of that card. AI-242 and AI-243 retain their draft checkpoints. No new cards were started. Local quota reporting was unavailable.

### AI-282 / Codex game coder (2026-12-20)

- Card gate passed. Rebased onto the AI-289 merge at `2bbbf5e`. Changes cover the Oracle table export and export fixture, generated Quantum profile and slice tables, and the generator and P0 checker. The rows use IDs 0/1/2 for First Land, legacy skirmish and PvP. D-268-03 sets 84/96/120 work ticks and 25/25/25 base loads in all three rows. PvP enables progression, requires Hall 3 for heroes and caps gold/stone deposits at five workers.
- The focused .NET 5 export fixture gave 3,382 values at `97610bcbea7c8e39` with the legacy 3,313 values unchanged at `62a2c87200c4ba0c`. Both generators passed `--check`. The P0 compiled comparison passed 2,522 non-map values. All 45 building rows and seven research tables match the TS tiers. Quota data was unavailable.
- Gate passed on Windows Unity 6000.6.5f1 Standalone. `AI004_OPENING_FIXTURES_SUCCEEDED` includes `table_export=1 table_export_legacy=1`. The 573 pins contain only the declared updated export line and the added legacy hash line. Evidence is `unity/Logs/ai282-opening-fixture-resume.log` and its `.pins.txt` file.
- Exact next action. Merge AI-282 into Codex integration, record the 573-pin baseline and run the combined fixture.

### AI-265 HUD / Codex game coder (2026-12-21)

- Integrated the accepted responsive resource HUD and battle HUD frame from bcadc1c. The scoped patch applied cleanly over AI-287 and the AI-238 queue follow-up.
- Windows Unity 6000.6.5f1 Standalone passed 575 upstream pins and the safe-area, text and touch-target fixtures. WebGL and mobile startup on 4243 passed. The 412 x 915 and 320 x 740 captures show the portrait HUD fitting. The 915 x 412 capture hides the upstream portrait prompt for inspection.
- Evidence: `unity/Logs/ai265-hud-user-stop-fixture-retry.log`, `unity/Logs/ai265-hud-20261221-webgl-gate.log` and `.tmp/ai-265/codex/` on the HUD worktree. Next action is the combined opening fixture.

### AI-299 / Codex game coder (2026-12-21)

- In Progress at bc3087d. Depends on AI-287. Windows Unity 6000.6.5f1 Standalone passed the opening fixture. The 570 remaining pins match, and the strict gate requires a ruling on `AI075_PLACE_CANCEL` and `AI110_PLACE_DRAG_CANCEL` at tick zero, which recorded the old wall drag-to-cancel behavior.
- WebGL, mobile startup on 4246 and the Chromium touch walkthrough at 412 x 915 passed. The walkthrough confirmed an eight-segment straight wall and a seven-segment diagonal wall with one confirmation per line. Evidence is in `.tmp/ai-299/` and the card worktree's `unity/Logs/ai299-opening-gate.log`.
- Exact next action. Seek coordinator approval to retire the two UI pins before integrating.

### AI-238 follow-up / Codex game coder (2026-12-21)

- Card gate passed at implementation d51c215 on q-x/ai-238-build-queue-followup. Depends on AI-238 construction and AI-240 fog. AI-287 consumes the queue projection and worker assignment through the existing sink.
- Unity 6000.6.5f1 Windows Standalone, Quantum 3.1.0 Stable 2313. The rebased P1 gate reported WORLD_PARITY_OK across all 15 scripts and 2,655 checkpoints at tolerance zero in match, units, bank, queues, fog and buildings. The queue follow-up covers 241 of those checkpoints, including capacity, duplicate rejection, cancellation and reassignment.
- Evidence: unity/QuantumSim/Logs/build-queue-followup-20261221/quantum-unity.log and the 15 paired JSONL traces in that directory.
- Exact next action. Merge this passing branch into Codex integration and confirm the combined opening fixture.

### AI-287 / Codex game coder (2026-12-21)

- Card gate passed. Runtime and fixture source at 236adaa, based on the AI-289 merge 2bbbf5e. AI-238 owns Quantum queue parity; this card owns placement, queue and worker assignment UI through the command sink.
- Unity 6000.6.5f1 Windows Standalone opening fixture exited 0 with AI004_OPENING_FIXTURES_SUCCEEDED and all 572 AI-289 pins unchanged. Logs: unity/Logs/ai287-20261221-gate.log and its .pins.txt file. The Windows WebGL build exited 0 at 15,043,850 bytes. Log: unity/Logs/ai287-rebased-web.log.
- Chromium Pixel 7 mobile startup on 4245 passed in 18,103 ms. The 412 x 915 touch run placed four Farms with worker 4, used DONE, cancelled waiting site 15 and transferred site 16 to worker 2. HUD height was 469 of 2402 px. The separate fixture records the 48 dp target check. Touch report and captures: .tmp/ai-287/after.json and .tmp/ai-287/after-*.jpg. The waiting-site assertion follows the live queue because the active site can finish during the walkthrough.
- Exact next action. Merge this passing card into Codex integration and compare the merged opening fixture against the 572-pin baseline.

## Earlier integration checkpoint

- 2026-12-21 user handoff. No new cards started. Confirmed the branch already contains the gated AI-264, AI-246, initial AI-238, AI-240, AI-265 through FX and AI-289 through `2bbbf5e`. Its Unity tree matches that published integration. There are no unresolved merge conflicts or further cards that passed their full gate during this session.
- AI-265 HUD passed the Windows Standalone opening fixture at `5f93674` on Unity 6000.6.5f1 with all 575 current upstream pins identical after explicit Quantum bootstrap. WebGL stalled first at the IL Post Processor and then in Bee's Player stage after a single-worker retry. Host RAM fell to 115 MiB free and the stalled retry was stopped. Logs are `unity/Logs/ai265-hud-user-stop-{fixture-retry,web-clean}.log` in its worktree. The card remains In Progress pending WebGL, startup and visual checks on 4243.
- AI-299 remains In Progress. Local checkpoint `8c444ca` implements eight-direction wall drag preview and sticky placement using the existing Runtime wall command. The source diff passed whitespace checks. Its Unity, mobile and touch checks depend on the AI-287 gate at `236adaa`. AI-282, AI-242 and AI-243 retain their previous checkpoints. The separate AI-238 follow-up is still owned by the other session.
- Exact next action. With enough host memory for a single Codex editor, build AI-265 WebGL from its existing worktree and run its HUD checks on 4243. The 575-pin card fixture is already green. Quota reporting was unavailable.

- 2026-12-21 user handoff. No new cards started. Fetched origin and read the Wave 6 and main-project Quantum instructions at `d22f434`.
- Integrated and upstream via `2bbbf5e`: AI-264, AI-246, initial AI-238, AI-240, AI-265 terrain through FX and AI-289. These passing card tips are already ancestors of the integration branch. The remaining card branches are pending gates and stay separate. There are no unresolved merge conflicts.
- Last green opening fixture: AI-289 on Unity 6000.6.5f1 Windows Standalone, with [572 pins](codex-pins-baseline.txt), including 50 deliberate re-pins. World and slice parity matched 2,414 and 120 checkpoints. The earlier post-merge fixture stopped in Bee. Log: `unity/Logs/integration-ai289-opening.log`.
- Still In Progress: AI-287 `236adaa` needs the opening fixture and WebGL, startup and touch gates. AI-238 follow-up `fcd3c60` needs the rebased P1 suite after its 241-checkpoint queue replay match. AI-282 `0268ea9` passed P0 and needs the opening fixture. AI-242 and AI-243 drafts are on separate branches. AI-265 HUD and AI-299 remain pending.
- 2026-12-21 continuation. Fetched origin and verified that the integration tip contains `2bbbf5e` and that the committed Unity tree matches that merge. The AI-287 retry in `unity/Logs/ai287-rebased-fixture-resume.log` reached `AI097_RATES` and stopped after a Unity Package Manager IPC disconnect, with no fixture success marker. An AI-265 Unity job was still active and its HUD gate was pending. The host reported 330â€“711 MiB free RAM during the checks, which blocked a separate Unity retry. Codex quota reporting was unavailable.
- Exact next action. Once the AI-265 Unity job has exited and the host has memory for a single Codex editor, rerun AI-287's Windows Standalone opening fixture, compare the 572 pins and complete its 4245 WebGL/mobile and 412 Ã— 915 touch gate before integrating.

### AI-242 / Codex game coder (2026-12-21)

- In Progress at `98945ed` on `codex/ai-242-structures-combat`. The checkpoint saves the staged tower, fortification and wall-terrain draft. Hygiene and staged whitespace checks passed. The P1 tower and wall comparisons and Fortress completion integration are pending. See [the assignment report](ai-242-structures-combat.md) on the card branch.
- Exact next action. Add the P1 tower and wall replays and use OracleRunner to confirm the intended checkpoints before running Quantum parity.

### AI-243 / Codex game coder (2026-12-21)

- In Progress at `9221bf4` on `codex/ai-243-progression`. The checkpoint saves the pending progression and OracleRunner draft fixes. Hygiene and staged whitespace checks passed. It depends on AI-282 and on AI-242 for Fortress completion effects. Compilation and parity are pending.
- Exact next action. Add the P1 progression replay and establish the accepted Research and UpgradeHall rows with OracleRunner.

### AI-282 / Codex game coder (2026-12-20)

- Card gate passed. Rebased onto the AI-289 merge at `2bbbf5e`. Changes cover the Oracle table export and export fixture, generated Quantum profile and slice tables, and the generator and P0 checker. The rows use IDs 0/1/2 for First Land, legacy skirmish and PvP. D-268-03 sets 84/96/120 work ticks and 25/25/25 base loads in all three rows. PvP enables progression, requires Hall 3 for heroes and caps gold/stone deposits at five workers.
- The focused .NET 5 export fixture gave 3,382 values at `97610bcbea7c8e39` with the legacy 3,313 values unchanged at `62a2c87200c4ba0c`. Both generators passed `--check`. The P0 compiled comparison passed 2,522 non-map values. All 45 building rows and seven research tables match the TS tiers. Quota data was unavailable.
- Gate passed on Windows Unity 6000.6.5f1 Standalone. `AI004_OPENING_FIXTURES_SUCCEEDED` includes `table_export=1 table_export_legacy=1`. The 573 pins contain only the declared updated export line and the added legacy hash line. Evidence is `unity/Logs/ai282-opening-fixture-resume.log` and its `.pins.txt` file.
- Exact next action. Merge AI-282 into Codex integration, record the 573-pin baseline and run the combined fixture.

### AI-265 HUD / Codex game coder (2026-12-21)

- In Progress at `5f93674` on `codex/ai-265-graphic-overhaul`, rebased onto `d22f434`. The previous Windows WebGL opening fixture matched 572 pins. The 575-pin run and corrected WebGL HUD captures on 4243 remain pending. The prior WebGL run stopped in Bee before the success marker.
- Exact next action. Run the rebased opening fixture against the 575-pin `.tmp/pins-current.txt` baseline, then verify resource text at 320 Ã— 740 and 915 Ã— 412 on port 4243.

### AI-299 / Codex game coder (2026-12-21)

- In Progress at `c004bbb` on `codex/ai-299-drag-wall`. The investigation identifies the placement, touch ownership and existing wall confirmation paths. The implementation and device-sized checks depend on AI-287.
- Exact next action. Add one-finger wall-drag ownership in the existing touch path while preserving two-finger camera control.
### AI-299 / Codex game coder (2026-12-21 mobile gate)

- In Progress pending the strict pin decision. AI-287 is the implementation dependency. Windows Unity 6000.6.5f1 Standalone fixture passed. The 570 remaining pins are byte-identical apart from line endings. Only the obsolete AI075_PLACE_CANCEL and AI110_PLACE_DRAG_CANCEL tick-zero UI events are absent.
- Windows WebGL built 15,048,877 bytes and check-web --mobile on 4246 passed in 14,192 ms. The 412 x 915 Chromium touch run placed eight straight segments and seven diagonal segments with one confirmation per line. DONE logged count=15. The fixture continued to pass the two-finger gesture checks.
- Evidence: unity/Logs/ai299-opening-gate.log, unity/Logs/ai299-webgl-gate.log, and .tmp/ai-299/{before,after}.json with the corresponding JPGs. The before run on AI-287 reproduced a drag exiting placement.
- Exact next action. Integrate after approval to retire the two obsolete UI pin lines. The mobile check is complete.

### AI-299 / Codex game coder (2026-12-21 HUD checkpoint)

- In Progress. Chromium Pixel 7 mobile startup passed at 412 x 915. The 4246 route probe placed eight straight segments from (9,10) to (9,17), then seven stair-stepped diagonal segments from (7,17) to (4,20), each with one confirmation. Evidence: .tmp/ai-299/route-probe.json.
- The probe exposed the old drag-to-cancel hint and absent DONE button. FirstMatchCommandCard.cs now displays a wall segment count, drag instruction and DONE. FirstMatchRuntime.cs uses the existing wall preview notice without the overlapping generic ghost label.
- Unity 6000.6.5f1 Windows Standalone opening fixture passed after the HUD correction. The same two obsolete wall-cancel UI pins are the only differences versus the 572-pin AI-289 baseline. No simulation source changed.
- Exact next action. Complete the updated WebGL and 4246 touch check including DONE. Keep the two-pin baseline decision pending.

### AI-299 / Codex game coder (2026-12-21 continuation)

- In Progress. The branch follows the gated AI-287 Runtime at 236adaa. AI-299 owns wall drag, directional preview and sticky wall placement. The existing editor fixture now checks the new drag ownership and preview path.
- Unity 6000.6.5f1 Windows Standalone reported BOOTSTRAP_OK and AI004_OPENING_FIXTURES_SUCCEEDED. The 570 remaining pins match in order. The strict 572-pin diff removes only AI075_PLACE_CANCEL and AI110_PLACE_DRAG_CANCEL at tick 0, the two UI events from the replaced wall drag-to-cancel behavior. Evidence: unity/Logs/ai299-opening-gate.log and its .pins.txt file. No simulation source changed.
- The 412 x 915 Chromium before run on 4245 reproduced wall placement exiting on drag. Evidence: .tmp/ai-299/before.json and before-drag.jpg.
- Exact next action. Complete WebGL, startup and the wall drag walkthrough on 4246. The strict pin gate still needs a ruling on the two obsolete UI events.

### AI-299 / Codex Game Coder (2026-12-21)

- In Progress on `codex/ai-299-drag-wall`, based on AI-287 at `236adaa`. `FirstMatchGesture.cs` preserves the direction of the one-finger drag. `FirstMatchRuntime.cs` snaps its preview to eight directions and keeps wall placement open after a successful confirmation. The tap-and-confirm path and two-finger camera path are preserved in source.
- `git diff --check` passed. Unity compilation, the unchanged-pin fixture, WebGL/mobile startup, and the 412 Ã— 915 touch walkthrough are pending behind AI-287's gate.
- Exact next action. After AI-287 passes, rebase on its gated tip and verify an eight-segment drag and a diagonal drag, each with one confirmation, plus two-finger camera control.

### AI-287 / Codex game coder (2026-12-20)

- In progress on `codex/ai-287-build-queue-ux` at `a93f2b1`, rebased onto `2bbbf5e`. The scope is sticky placement, worker queue inspection and cancellation, and foundation assignment through the existing command sink. AI-238 owns atomic queued placement and queue-state projection for Quantum.
- Runtime files are `FirstMatchPlacement.cs`, `FirstMatchRuntime.cs`, `FirstMatchCommandCard.cs` and `FirstMatchViewBridge.cs`. Opening fixture changes in `FirstMatchFixtureVerifier.cs` and `FirstMatchFixtureVerifier.Dwarf.cs` follow the new card and dispatch paths. `HYGIENE_OK files=1502` and `git diff --check 2bbbf5e..HEAD` passed.
- Unity 6000.6.5f1 on Windows reused the local SDK import, codegen and licensed ConfigureSim from this worktree. Before captures reproduced automatic exit after one Farm on the AI-265 WebGL baseline in Chromium Pixel 7 emulation at 412 Ã— 915. See `.tmp/ai-287/before.json` with the two JPEGs.
- The licensed fixture stalled in Bee after compiling the Quantum driver. A one-worker retry advanced to 320 of 355 build nodes and stalled with the `Quantum.Unity` compiler active. The host had about 0.55 GB free RAM, with other session editors active. Logs are `unity/Logs/ai287-rebased-fixture.log` and `unity/Logs/ai287-rebased-fixture-single-worker.log`.
- Stopped the two stalled AI-287 editor jobs and released their orphan compiler processes. Preserved the locked generated cache under `unity/Library/Bee.ai287-stalled-20261220`. Host memory remained at 832 MB free, so the cold retry is pending. The 572-pin comparison, WebGL on 4245, mobile startup and the 412x915 touch walkthrough remain unverified.
- Exact next action. Once host memory is available, run `powershell -NoProfile -File ../codex-opening-fixture-20261219.ps1 -Log unity/Logs/ai287-rebased-fixture-resume.log` from the AI-287 worktree and compare with `docs/team/codex-pins-baseline.txt`.

### AI-238 follow-up / Codex game coder

- Status In Progress. Replayed AI-238 implementation `15059bc` on the requested baseline `2bbbf5e`. The branch depends on AI-238 construction and AI-240 fog. AI-287 owns the HUD and touch path.
- `BuildQueued` validates placement and queue capacity before spending in both simulations. Match views project the active and ordered waiting sites for the HUD. Existing assign, cancel and wall commands stay available through the match command sink.
- The previous Windows Unity 6000.6.5f1 Standalone gate with Quantum 3.1.0 Stable 2313 reported `BOOTSTRAP_OK` and 15 P1 scripts, 2,655 checkpoints equal at tolerance zero. The queue replay covers eight sites, duplicate and full rejection, active and waiting cancellation, same-tick append and transfer to an idle worker. It matched 241 checkpoints with 13 accepted and two rejected orders in each simulation.
- The earlier composition is preserved at `q-x/ai-238-build-queue-followup-resume-checkpoint` (`4eb1336`). Both staged AI-287 fixture edits and local Unity churn are saved in stash commit `e03347179b0317f5e3a051d5b90555a7f9c447e1`.
- Rebased implementation `d51c215` is published. OracleRunner wrote all 15 traces. The rebased queue oracle matched the prior Unity trace across all 241 checkpoints at tolerance zero. The licensed Unity retry stalled for more than three minutes during the second Bee compilation pass and emitted no Quantum traces. Only the AI-238 Unity process was stopped to free the host for AI-287. Logs are in `unity/QuantumSim/Logs/build-queue-followup-rebased/`.
- Exact next action. Once the AI-287 Unity gate releases the host, run the six-area P1 gate from this worktree using `powershell -File unity/QuantumSim/Tools/world-parity.ps1 -Areas match,units,bank,queues,fog,buildings`.

### AI-282 / Codex game coder (2026-12-20)

- In Progress. Rebased onto the AI-289 merge at `2bbbf5e`. Changes cover the Oracle table export and export fixture, generated Quantum profile and slice tables, and the generator and P0 checker. The rows use IDs 0/1/2 for First Land, legacy skirmish and PvP. D-268-03 sets 84/96/120 work ticks and 25/25/25 base loads in all three rows. PvP enables progression, requires Hall 3 for heroes and caps gold/stone deposits at five workers.
- The focused .NET 5 export fixture gave 3,382 values at `97610bcbea7c8e39` with the legacy 3,313 values unchanged at `62a2c87200c4ba0c`. Both generators passed `--check`. The P0 compiled comparison passed 2,522 non-map values. All 45 building rows and seven research tables match the TS tiers. Quota data was unavailable.
- Full Windows Unity 6000.6.5f1 Standalone fixture pending host memory. No runtime, Web build, browser or device check for this data-only card.
- Exact next action. Once the coordinator clears the Unity run, execute `../codex-opening-fixture-20261219.ps1 -Log unity/Logs/ai282-opening-fixture.log` and compare against the AI-289 baseline.

### AI-289 / Codex game coder (2026-12-20)

- Status: Ready for integration. Implementation `3246a97` applies D-268-03. The branch includes AI-238 and AI-240.
- Re-pinned raid and opening collection totals in AI-080, four AI-093 default traces and the AI-093 continued-save snapshot. The tick-400 save still continues to the same tick-1000 bytes as the uninterrupted run. Both computer seats first deliver gold/wood/stone at 108/120/368 instead of 66/72/308. Barracks, reinforcement, raid and defeat ticks were unchanged in the measured First Land passive matches.
- Windows Unity 6000.6.5f1 Standalone batch requires the installed license outside the sandbox on this host. Evidence is `unity/Logs/ai289-fixture-licensed.log`, `unity/Logs/ai289-fixture-stats.log` and `unity/Logs/ai289-repin-probe.log`. Standalone determinism lint passed for 36 files after restoring the adjacent justification. The temporary probe was removed.
- Quantum P1 matched all 14 scripts and 2,414 checkpoints at tolerance zero across match, units, bank, queues, fog and buildings. AI-224 slice matched all 120 checkpoints at tolerance zero. Evidence is under `unity/QuantumSim/Logs/world-parity/` and `unity/QuantumSim/Logs/parity/`.
- The standing-army First Land benchmark includes two starting Footmen. At 20 Hz, army 6/12/24 went from 666/983/1564 ticks (33.30/49.15/78.20 s) to 896/1286/2099 ticks (44.80/64.30/104.95 s). The .NET Release probe uses the same policy with computer thinking paused in both variants. Reproduction and logs are in `.tmp/ai-289/army-field-probe/`.
- The opening fixture then identified four changed Ashford Original Hall-hit times. Easy Human/Orc are 3574/3568 and Hard 2337/2324. Normal was unchanged at 2289/2288. All six first raid ticks and Barracks locations match the previous expectations.
- The final Windows Standalone opening fixture passed, including `gather_load_25=1`, `computer_pathfinder=1` and `determinism_lint=1`. All 572 pins retain their order. The 50 intentional changes are listed below. All 25 AI161F combinations reached defeat at ticks 2539â€“5566 after starting the first raid at tick 1501. The AI135 Human and Orc computers kept starts 1501/2061, changed wave sizes from 7/7 to 7/4 and both ended at 2767. The fixture checks the reduced delivery floor while retaining the construction and wave requirements.
- Re-pins (one-based lines in [the new baseline](codex-pins-baseline.txt)):
  - 2 `AI027_ORC_MILESTONES` and 94 `AI093_HUMAN_COMPUTER` record the later first deposits for both computer races.
  - 14â€“15 `AI080_STATS` record lower raid and opening collection totals. 16 `AI097_RATES` covers the lower measured income and later first return for each resource. 17 `AI093_STATE_MOVE` hashes the changed opening economy and its save continuation.
  - 234 `AI117B_GATHER` records later first gold/stone on the file map. 235 `AI117B_RAID` captures the changed Hall-hit timings from the slower economy. 238 `AI143_SKIRMISH_RUN` records the resulting final bank, army size and defeat tick.
  - 495â€“496 `AI135_SKIRMISH_PASSIVE` cover both computer races' lower second-wave recruitment, final banks and defeat times. 506 `AI130_PROGRESSION_BASELINE` covers delayed progression and the resulting defeat time. 518 `AI162_MAP ashford-expanded` counts the buildings the computer can afford in that map's test window.
  - 522â€“523 `AI187_COMPUTER_PASSIVE` record slower heavy recruitment and consequent defeat times for Normal and Hard. 525 `AI205_RETURN_CARGO` records when the slower gather fixture delivers the load.
  - 528 `AI216_COMMAND_DATA` hashes the resulting First Land and skirmish state. 529â€“553 `AI161F_MATRIX` record the changed economy and defeat time in each of the 25 player/computer race combinations.
  - 562â€“565 `AI217_QHASH` cover the changed First Land traces and their matching save/restore traces. 566 `AI220_TABLES` includes the shared work-ticks export.
  - 567 `AI221_REPLAY`, 568 `AI222_TWO_SEATS` and 569 `AI223_QUEUE` record changed replay and command-queue state hashes and timing-dependent acceptance.
- Windows Unity 6000.6.5f1 WebGL, built from `a3bc1b9`, exited 0 with `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=15017159` in `unity/Logs/ai289-web-resume.log`. `Web.wasm.gz` SHA-256 is `01a54130ea4680ac16f6e307a57675ee54bb95f0d2add3721df44e5041ad7bad`. `Web.data.gz` SHA-256 is `db31ef6ffad6dc72dc64563de8d3992dade2dd346cb4761f995e05b2ae63`.
- `node unity/scripts/check-web.mjs http://127.0.0.1:4244/ --mobile --out unity/Logs/ai289-mobile` passed in headless Chromium Pixel 7 emulation in 16,321 ms. `unity/Logs/ai289-mobile/mobile-startup.json` reports one canvas, saved match tick 40, WASM HTTP 200 `application/wasm`, zero page errors and zero failed requests. Chromium reported GPU readback performance warnings and a Unity persistent-data sync deprecation warning.
- Exact next action: Merge `codex/ai-289-half-gathering` into Codex integration and compare the integration opening fixture with the 572 refreshed pins.

### AI-289 / Codex game coder (2026-12-19)

- Status: In progress at the quota cutoff (primary 90%, secondary 45%). Implementation `3246a97` is pushed to `codex/ai-289-half-gathering`. D-268-03 follows AI-238 construction and AI-240 fog. AI-282 can use the generated economy row for the PvP profile.
- Gold, wood, and stone work takes 84/96/120 ticks. Base loads are 25/25/25, Dwarf stone is 29, and Undead loads are 23. The oracle exports the shared row for the Quantum world and slice. Both seats use it in First Land and legacy skirmish, including the computer and two-human games.
- First Land benchmark at 20 Hz. A6/A12/A24 went from 793/1089/1659 ticks (39.65/54.45/82.95 s) to 1083/1403/2230 ticks (54.15/70.15/111.50 s). The .NET probe counts newly trained Human Footmen with computer thinking paused, the first Barracks ordered at tick 0, workers trained to eight (gold, gold, wood, stone, gold, gold, gold, wood), Farms ordered at three free population, and a second Barracks ordered after two trained Footmen and five workers. Logs and the probe are under `.tmp/ai-289` in the assignment worktree.
- The .NET probe's 25 passive AI161F matchups all still ended in Defeat and sent their first wave at 1501. For the AI135 Human and Orc computers, wave starts remain 1501/2061, sizes shift from 7/7 to 7/4, delivery ticks by Defeat move from 115 to 70, and Defeat moves from 2742/2740 to 2767/2767. The fixture lowers the old delivery floor from 100 to 50 for D-268-03 and keeps the existing construction and wave thresholds.
- The oracle regenerated AI-221, AI-222 and all three P1 economy expectations. The First Land and Pinewatch Return commands move from 650 to 690 and 500 to 540 to catch loaded workers. Movement and combat expectations match semantically. Both generated table checks, `P0_RULE_TABLES_EQUAL` (2,453 leaves), `HYGIENE_OK` and `BOOTSTRAP_OK` passed. Unity uses 6000.6.5f1 on Windows with the local Quantum 3.1.0 SDK.
- Opening fixture `unity/Logs/ai289-fixture.log` stopped at `raid scripted stats at AI-188 harvest timing`. The tick-3000 computer gather totals changed from 1000/925/625 to 625/575/400, with the remaining asserted stats equal. Standalone determinism lint flagged `GatherWorkTicks` and `GatherAmount` because the new D-268-03 comment displaced their immediately preceding `det-ok` justification.
- Pending: fix and complete the opening fixture, classify intentional changes against `../codex-integration-20261219/unity/Logs/integration-ai240-fixture.log.pins.txt`, publish `docs/team/codex-pins-baseline.txt`, and run world and slice parity and the WebGL mobile check on 4244.
- Exact next action: Move the D-268-03 comment above the `det-ok` comment on the gather arrays in `FirstMatchSimulation.cs`, and update the raid stats assertion in `FirstMatchFixtureVerifier.cs` to 625/575/400. Then rerun `../codex-opening-fixture-20261219.ps1 -Log unity/Logs/ai289-fixture.log` with the installed Unity licence.

### AI-240 / Codex game coder (2026-12-19)

- Status: Done. Branch `q-x/ai-240-fog`, implementation `f8c16d6` and combined build `570855e` with AI-238.
- Changed files are scoped to the Quantum world schema, fog/scout movement, combat and placement, command capabilities, P1 scenario generator and two replays. The simulation tracks explored terrain and live sight per human seat, uses generated sight radii, supports single and group Explore, and applies Elf forest concealment and placement visibility.
- Windows Unity 6000.6.5f1 with Quantum 3.1.0 Stable 2313 reported `BOOTSTRAP_OK`. P1 reported `WORLD_PARITY_OK` with 14 scripts and 2,414 exact checkpoints across match, units, bank, queues, fog and buildings. The concealed Elf attack was refused until detection. A scouting case refused an unexplored site and accepted it once remembered. The AI-224 slice reported `PARITY_EQUAL` across 120 checkpoints.
- `FirstMatchFixtureVerifier.RunOpeningEconomy` passed with `AI004_OPENING_FIXTURES_SUCCEEDED`. All 572 AI-246 baseline pins match with zero additions or changes. AI-251 owns rendered fog and HUD wiring. Rendered build, camera, touch and device checks remain pending at the milestone level.
- Exact next action. Merge `q-x/ai-240-fog` into the Codex integration branch.

## Integration status

- 2026-12-19. AI-264, AI-246, AI-238, AI-265 terrain and AI-240 are integrated. AI-240 passed its branch gates at `47b6df6`. No open Git conflicts.
- Last green integration fixture before AI-240 was the AI-265 terrain fixture at `22aab69`, with all 572 pins matching. AI-238 also passed with all 572 pins in `unity/Logs/integration-ai238-fixture.log.pins.txt`.
- Next action: run the AI-240 integration fixture and compare against those 572 pins. AI-289 follows.

### AI-265 slice 2 / Codex game coder (2026-12-19)

- Status: Terrain gate passed. AI-265 remains In Progress on `codex/ai-265-graphic-overhaul`. Dependencies are AI-250a/b and the current upstream AI-253a runtime.
- The original painted terrain covers First Land and loaded maps. Fog feathers within revealed cells and the camera fill meets the map perimeter. Terrain scored 3/5 at 412 ? 915. See [the terrain checkpoint](ai-265-graphic-overhaul.md#terrain-checkpoint--2026-12-19).
- Unity 6000.6.5f1 on Windows. SDK bootstrap, opening fixture, all 571 pins, WebGL build and Pixel 7 mobile startup passed. The compressed player is 14,988,127 bytes (+0.08% versus Quantum-enabled M22). Paired First Land frame intervals improved from 66.6/66.8 ms median/p95 to 33.4/50.1 ms in Chromium.
- Integration fixture passed with 572 pins. Next action: use the frozen terrain player for the unit slice comparison.

### AI-265 / Codex game coder (2026-12-18)

- Status: In Progress. Audit checkpoint on `codex/ai-265-graphic-overhaul` (base `445d533`). Dependencies, scores and evidence are in [the graphic overhaul report](ai-265-graphic-overhaul.md).
- Verified the live milestone 21 baseline and captured First Land, Ashford Classic and D20 melee in both orientations plus Aldren selected in portrait. Landscape hero selection and serial timing remain pending. The docs-only checkpoint cites the existing milestone startup pass.
- Exact next action: rerun `node .tmp/ai-265/detail.mjs 915x412 hero` with the corrected landscape Play tap and verify the selected card.

### AI-264 / Codex game coder

- Card gate passed on `codex/ai-264-computer-pathfinder` at `f813a3e`. AI-261 and AI-228 are the dependencies.
- The Human/Orc skirmish computer saves its map-checksum strategy in the Hall's existing cargo field and can derive it for older saves. Ironbreak Pass selected Pathfinder on all three difficulties. Twinmere Basin selected Vanguard.
- Unity 6000.6.5f1 Windows batch emitted the full fixture success marker and `computer_pathfinder=1`. On Normal with a legal custom bank of 950/500/300, Pathfinder spawned and cast Arrow Storm at tick 1080. All 571 milestone 22 pins matched and the determinism lint passed.
- Integration gate passed. Evidence: `.tmp/codex-ai-264-unity/unity/Logs/ai-264-20261219-fixture-corrected.log` and `unity/Logs/integration-ai264-fixture.log` in the integration worktree.

### AI-246 / Codex game coder

- Card gate passed on `q-x/ai-246-replay-tooling` at `81bfeac` (pushed). Replay editor tooling records verified-frame orders with an AI-221-compatible header and compares tick and component checksums. Dependencies are AI-231, AI-236, AI-237 and AI-250b.
- Unity 6000.6.5f1 Windows Standalone batch with Quantum 3.1.0 produced `AI246_REPLAY_GATE_OK`. All 1,501 rows matched across separate processes, covering 1,500 ticks and 27 commands. A changed Move diverged in `WorldUnit` at result tick 301, immediately after command tick 300.
- Integrated at `467f112`. The opening fixture completed with all 572 pins matching. Replay evidence: `.tmp/quantum-codex-ai-246/unity/Logs/replay-gate/`.

### AI-238 / Codex game coder

- Gate passed on `q-x/ai-238-construction-production` at `75b6ea1` (pushed). Depends on AI-237 and uses the AI-239 movement and AI-241 combat seams. The card adds construction, production and queue rules, and new First Land, Ashford and Pinewatch parity scripts.
- Unity 6000.6.5f1 Windows Standalone batch with Quantum 3.1.0 reported `BOOTSTRAP_OK`, `AI238_BUILD_PARITY_OK scripts=6` (1,056 exact checkpoints, including seat 1 building and training) and `PARITY_EQUAL` for the AI-224 slice at all 120 checkpoints. Evidence is in `.tmp/quantum-codex-ai-238/unity/QuantumSim/Logs/`. The First Land script restores a damaged Hall from 1460 to 1500 HP for two wood and two stone.
- Integration merge `2e7be4f` passed the opening fixture with all 572 pins matching. The Wave 6 follow-up covers `PickIdleBuilder` and queue and rally presentation.

### AI-240 / Codex game coder

- In Progress on `q-x/ai-240-fog` in `.tmp/quantum-codex-ai-240`. Pushed tip `570855e` combines AI-240 with the passing AI-238 port. Uses AI-237 and AI-239. The AI-246 replay gate has passed.
- All 14 Oracle replays ran. The Ashford replay scouts on both seats, preserves fog memory and rejects placement in unknown terrain before accepting it on remembered ground. The forest replay rejects an attack against a concealed Elf and accepts it after Scout detection.
- Exact next action: bootstrap with the explicit SDK path, then run world and slice parity with Unity once the editor slot is free.

### AI-238 / Codex game coder (2026-12-19)

- Status: In Progress. Branch `q-x/ai-238-construction-production`, implementation `acd05d3` at base `dba4acb`. Depends on AI-237 and uses the AI-239 movement, AI-241 combat and AI-240 fog seams.
- Added construction and production rules, frame-owned queue state, command availability and queue output in the shared world summary under `unity/Assets/QuantumSim`. The First Land, Ashford and Pinewatch replays cover seat 1 building and recruiting, plus a successful Hall repair after combat.
- OracleRunner Release builds on Windows with .NET 5.0.401. The Oracle accepted 31 First Land, 13 Ashford and 16 Pinewatch orders. On First Land the Hall fell to 1460 HP and the repair restored it to 1500 for two wood and two stone. Generator syntax and `git diff --check` passed.
- Paused the Unity 6000.6.5f1 bootstrap at SDK import to free memory for serial testing. Verified the previous import used the same SDK package and copied its local SDK files into the new project. Tracked Quantum registration files still contain the Ash & Iron systems. Quantum parity and the opening fixture remain pending. The Quantum HUD has command availability, while queue and rally indicators still need the view bridge to read their state.
- Exact next action: Run `bootstrap.ps1 -SkipParity -ForceCodegen` with the explicit SDK package path when this worktree has the Unity slot, then run `build-parity.ps1`.

### AI-259 finished by Claude (2026-12-17)

- Status: Ready for review. Branch `ai-259-finish` (Codex `db5c6b3` plus one fix commit).
- Fixture: green, marker AI004_OPENING_FIXTURES_SUCCEEDED with `hud_followups=1`; pins identical to `pins-current.txt` apart from the new `AI259_HUD rapid_trains=3 drag_trains=0 upgrade_confirms=1 sheet_closed=1`. Three source-text pins re-declared (group panel label, BUILDING-is-a-label, hero line) because Codex rewrote those lines.
- Fixes on top of Codex: the compile error was already fixed; the narrow top bar was 25 units too tall and squeezed the Build info strip below 30 px at 320 wide (notice band now 2 text lines, no spare); the MENU sheet is excluded from card touches so a menu tap cannot hit the card beneath.
- Web: build OK, check-web --mobile PASS on 4241; three zero-gap Peasant taps at 412x915 queue 3 (gold 180 to 0, pop 8/10). Server stopped.

### AI-259 / Codex game coder (2026-12-17)

- Status: In Progress. Wrapped at 91% primary Codex quota after the initial Unity compilation failed.
- Branch and implementation: `codex/ai-259-hud-followups`, based on `6cf151f`, with implementation commit `5778855` and the compilation fix at this checkpoint.
- Dependencies: AI-225 findings 1â€“3, AI-223 command queue.
- Changed files: Runtime command card, HUD geometry, WebGL card-touch input, and editor fixture.
- Before / after: Burst Peasant taps reached the legacy command card once. On WebGL the card now buffers each complete press and release for the next update. An owned contact is consumed once and canceled on drag or multi-touch. BASE crossed the top notice, toasts clipped, and the selection card clipped cargo and composition text. The notice clears BASE, toasts wrap, group text has three lines, and cargo has its own field. The camera clears to black at map edges. Confirmed Hall upgrades used to leave their sheet open and the progress slot reopened it. A successful confirmation now closes the sheet, and progress displays in an inactive slot.
- Fixture: Unity 6000.6.5f1 on Windows, batch standalone. Exit 1 before the fixture started. `.tmp/codex-ai-259-unity/unity/Logs/ai259-fixture.log` records CS0103 at `FirstMatchRuntime.HudTouch.cs:36` for `FirstMatchProgression`. Added the missing `AshAndIron.Game.Rules` import. The fix is unverified. Expected addition is `AI259_HUD` and key `hud_followups=1`. Existing pin comparison pending.
- Web build and mobile check: Pending. Same-frame browser touch delivery and visual fixes need WebGL verification. Physical devices were outside the available test environment.
- Exact next action: After quota resets, run `FirstMatchFixtureVerifier.RunOpeningEconomy` in this worktree's `unity` project, log to `unity/Logs/ai259-fixture-retry.log`, and compare its pins to `.tmp/pins-current.txt`. On success, build WebGL here using `FirstMatchWebBuild.BuildWeb`, serve on 4241, run `node unity/scripts/check-web.mjs http://127.0.0.1:4241/ --mobile`, and verify Peasant taps with the AI-225 touch driver before stopping the server.

### AI-261 finished by Claude (2026-12-17)

- Root cause of the early fixture stop: not the rule. `VerifyCardEnemyInfoOnly` asserts source text of `FirstMatchRuntime.cs`, and AI-261 correctly moved enemy visibility from `Fog(...)==2` to `FirstMatchSimulation.TeamSees` (fog plus ambush detection). The assertion now expects the new calls. A second stop: the Runtime may not reference `FirstMatchVisibility`, so presentation reads `FirstMatchSimulation.Concealed`.
- Fixture run green with `elf_ambush=1` and `determinism_lint=1`; `AI261_ELF_AMBUSH` pinned; 25-pair AI161F matrix has no stall.
- Only re-pin: `AI223_QUEUE` (Elf player vs Undead; the hash now covers ambush state of Elf units).

### AI-261 / Codex game coder (2026-12-17)

- Status: In Progress. Implementation committed at `285a15c` on `codex/ai-261-elf-ambush`, based on `6cf151f` and the AI-161 Elf roster.
- Implemented cardinal forest cover for Bladedancers, Sylvan Archers and Forest Sentinels, 60-tick combat reveal, and detection at 36 px or 112 px for Scouts. The Woodland Scout retains its rounded 10-cell vision. Enemy visibility gates target acquisition and presentation. Concealed allies use the Phaser body opacity of 62%.
- The oracle persists ambush movement and the reveal timer and hashes them only for eligible Elf units. Historical JSON checks omit the new default fields to preserve their original pinned bytes.
- Validation: `git diff --check` passed. Unity 6000.6.5f1 Windows batch fixture running at `unity/Logs/ai261-fixture.log`. Pins, 25 computer pairings, and the WebGL mobile check on port 4242 are pending.
- Exact next action: Read the strict fixture result and compare its pins to the coordinator's 568-line baseline before building WebGL.

### AI-260 / Codex game coder (2026-12-17)

- Status: Ready for coordinator comparison. The hop-count benchmark passes both targets. A separately launched Codex session owns the original worktree and branch.
- Branch and implementation commit: codex/ai-260-nav-invalidation-repair @ d52d023 (base 6cf151f). The dependency is AI-235 NavCore.
- Scope: NavCore shares an immutable legal-edge graph across goals and repairs each cached goal from changed edges. Unaffected fields reuse their cost array. Extensive changes fall back to a synchronous full build. New hop-count goals use a breadth-first queue. The cache keeps the latest field per goal and class, and returned fields retain their original distances and hash.
- Checks: .NET SDK 5.0.401 Release on Windows x64. NAVCORE_TESTS_SUCCEEDED checks=37 includes all 31 previous checks, 2,499,840 per-cell comparisons against fresh fields across five cost models, and 700 warm-versus-flushed per-tick checksums with zero differences (final d696a925d40d601f, 61 repairs warm and zero cold). The isolated branch build succeeded.
- Benchmark: 500 units per team on 128Ã—128, 2,400 ticks with the first 400 dropped. Hop counts measured 0.433 ms average, 0.456 ms p95, 8.234 ms p99, and 16.742 ms worst. Octile 10/14 measured 0.673 ms average, 0.552 ms p95, 22.398 ms p99, and 42.202 ms worst. The alternate octile costs missed both targets. Unity processes were present during this Windows session and their activity during each sample was unverified.
- Rule dependency: The local AI-262 coordinator ruling selects hop counts for Quantum skirmish and the AI-235 wrapper. At this checkpoint origin still points to 6cf151f and does not contain that local ruling. Only the SDK-free .NET tools were used for this card.
- Evidence: .tmp/codex-ai-260-session-snapshot/ contains the test log and both benchmark logs.
- Exact next action: Compare this branch with the original AI-260 branch, select one implementation, and take that version into the AI-235 Quantum wrapper.


### AI-234 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-234-maps-terrain` @ `a0072f6` (pushed).
- Changed files: `Tools/Data/TerrainMap.cs`, generated map tables and the SDK-free `Tools/MapCheck` generator and gate.
- Completed: First Land and all five file maps preserve base cells, deposits and terrain classes. P0 checked 50,152 cells plus land/water classification, source settings and checksums. First Land canonical checksum is `52081a32`. The 128 Ã— 128 synthetic map loaded and preserved the bridge, water, mine and far-edge cells. .NET SDK 5.0.401 on Windows.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. All 568 pins match this branchâ€™s coordinator base. AI-233â€™s declared re-pin is on its separate branch.
- Web build + check-web: Out of scope.
- Open issues: The map data and terrain reader are staged under `Tools/Data` per Lane Xâ€™s Assets restriction. First Land derives grass and rock classes from the oracleâ€™s passability and maps its six deposits by resource.
- Exact next action: Coordinator merges the Lane X branches and integrates both terrain C# files into `Assets/QuantumSim/Data` beside the AI-233 tables.


### AI-233 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-233-rule-tables` @ `881ad83` (pushed).
- Changed files: Main project table exporter and JSON, SDK-free generator, `Tools/Data/RulesTables.g.cs` and compiled P0 verifier.
- Completed: Added difficulty knobs, computer plans, named constants, composition and build order tables, hero constants and ability rule IDs. Preserved all 3,158 prior export values and added 149 leaves. Generator `--check` passed. .NET 5.0.401 P0 verified 2,447 non-map values across five races, 101 kinds and 10 registered abilities.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. The only pin change was `AI220_TABLES count=3158 sha=b9a10a1f19435818` â†’ `AI220_TABLES count=3307 sha=1073a4eb058a3a6d` for the additive export fields. The other 567 pins match.
- Web build + check-web: Out of scope.
- Open issues: Generated C# is staged under `Tools/Data` per Lane X's Assets restriction. Behavior embedded in computer methods remains rule code for the computer port.
- Exact next action: Coordinator merges the branch and integrates `RulesTables.g.cs` into `Assets/QuantumSim/Data` with AI-231. Lane X starts AI-234 from the coordinator base.


### AI-232 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-232-parity-harness` @ `6ab1bb6` (pushed).
- Changed files: `unity/QuantumSim/Tools/` and `unity/QuantumSim/Parity/`. Added the versioned snapshot contract, area flags, replay oracle, deviation register and AI-221/222 recordings with expected summaries.
- Completed: .NET 5.0.401 on Windows built cleanly. Two runs each produced byte-identical summaries at 31 checkpoints. AI-221 applied 428 orders and ended at `80e48f863b66e609`. AI-222 applied 329 and ended at `6162aa1bc8874472`. Both equal their existing fixture hashes. A planted bank change failed the bank comparison and passed the units/fog comparison. The computer-disabled override and legacy AI-224 invocation ran.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. All 568 lines of the current baseline match. The inbox cites the older 566-line baseline.
- Web build + check-web: Out of scope.
- Open issues: None. AI-231 can integrate these new files independently.
- Exact next action: Coordinator merges `q-x/ai-232-parity-harness`. Lane X starts AI-233 from the coordinator base.


### AI-229 / Codex game coder (2026-12-17)

- Status: In Progress. The 91% primary Codex quota checkpoint arrived before the Unity batch run started.
- Branch and implementation commit: `codex/ai-229-determinism-lint` @ `5012018`, based on `b249292`.
- Owner and dependency: Codex game coder, following AI-219 and its single simulation thread model.
- Changed files: `unity/Tools/DeterminismLint/` contains the Roslyn source check. `FirstMatchDeterminismLint.cs` adds the editor menu and batch entry point. The fixture partial and one `RaceCardKeys()` call add `determinism_lint=1` after the lint passes. Simulation changes are `det-ok` comments.
- Audit: Static tables are populated from fixed data. The two legacy economy dictionary loops are existence checks. `Cell.GetHashCode` hashes integer coordinates only. The Dwarf stone branch still contains a double calculation. Its sole live input is the pinned base load of 25, which rounds to 29 away from the midpoint.
- Findings for the Quantum port: Revisit the Dwarf percentage before generalizing the stone load or translating it to fixed point. `FirstMatchWalls.Scratch`, lazy `firstLandGrid`, wall views and shared `MapTerrain` memo buffers depend on single-threaded rules execution. `FirstMatchMaps.TextSource` must resolve to fixed map bytes before matches start.
- Checks: The bundled .NET SDK lint passed all 36 Simulation C# files. A scratch source probe emitted the expected diagnostics and accepted sorted loops and a justified existence check. Its auxiliary line comparison counted the two independent diagnostics on the same `Math.Sqrt` line separately.
- Fixture: `AI004_OPENING_FIXTURES_SUCCEEDED`, `determinism_lint=1`, and the 566-line comparison against `.tmp/pins-current.txt` remain pending. The intended environment is Unity 6000.6.5f1 in Windows batch mode with the existing standalone target. The lint uses the editor's bundled .NET 8 SDK with no NuGet package dependencies. Unordered iteration detection covers typed collections, local initializers, common LINQ pipelines, and immediate key-list sorts. Sequences returned from opaque helpers require review.
- Web build: Outside the card's scope.
- Exact next action: After the quota window resets, run `FirstMatchFixtureVerifier.RunOpeningEconomy` in `.tmp/codex-ai-229-unity/unity` with output in that worktree's `unity/Logs/ai-229-fixture.log`, then compare the existing pins byte for byte.


### AI-228 / Codex game coder (2026-12-17)

- Status: In progress. The new fixture and all 25 matrix cases passed. The full success marker and final pin diff are pending.
- Branch and commit: `codex/ai-228-computer-hero-casts` @ `866dd2f` (base `b249292`).
- Dependencies: AI-186c hero abilities, AI-161f computer think and matrix, AI-216 command routing.
- Changed files: `FirstMatchComputer.cs`, `FirstMatchHeroes.cs`, and the Computer, Races, and ComputerHeroCasts fixture partials.
- Completed: Classic skirmish computers submit seat-1 HeroCast commands for War Cry in melee and Arrow Storm with at least three eligible targets. The AI-161f later-race cast checks and matrix still run.
- Fixture: `FirstMatchFixtureVerifier.RunOpeningEconomy` is running in Unity 6000.6.5f1 on Windows. The log is at `.tmp/codex-ai-228-unity/ai228-fixture.log`. `AI228_COMPUTER_HERO_CASTS` passed for both races. All 25 `AI161F_MATRIX` pairings ended in Defeat for the passive player. The available log matches the baseline through AI-220 with just the AI-228 addition.
- Open issues: Ordinary Unity skirmish computer recruitment uses Vanguard. A Pathfinder already on seat 1 can cast Arrow Storm. Using it in ordinary games requires a coordinator card for Pathfinder recruitment policy.
- Exact next action: Compare the completed fixture log with the 566-line `.tmp/pins-current.txt` baseline and classify each change against the AI-228 gate.


### AI-227 / Codex game_coder (2026-12-17)

- Status: Partial. Implementation committed. Validation stopped at the 91% Codex quota checkpoint with the fixture still running.
- Branch and commit: `codex/ai-227-touch-followups` @ `2ee65e2` (pushed), from `b249292`.
- Dependencies: AI-212 camera and BASE behavior, and the 566-line fixture baseline.
- Changed files: `FirstMatchGesture.cs`, `FirstMatchHud.cs`, `FirstMatchRuntime.cs`, `FirstMatchFixtureVerifier.cs`.
- Completed: The touch notice names the empty-ground drag and pinch. Live touch uses a 10 dp slop, with 160 DPI as the fallback. BASE is disabled when there is no living player headquarters.
- Fixture: Unity 6000.6.5f1 on Windows, `unity/Logs/ai227-fixture.log`. All 564 existing pins emitted at checkpoint matched the 566-line baseline in order. The only added pin was `AI227_START_NOTICE text=Tap a unit or drag a box to select. Drag empty ground to pan. Pinch to zoom.` Awaiting `AI004_OPENING_FIXTURES_SUCCEEDED` and the final two existing pins.
- Web build and mobile check: Pending. Chromium is available through the checkout's existing Playwright installation.
- Exact next action: From `.tmp/codex-ai-227-unity`, run `rg '^AI004_OPENING_FIXTURES_SUCCEEDED' unity/Logs/ai227-fixture.log` and compare the completed pin list with `../pins-current.txt`. Reuse this fixture run. Then run `FirstMatchWebBuild.BuildWeb`, serve on 4240, run `node unity/scripts/check-web.mjs http://127.0.0.1:4240/ --mobile`, and stop the server.


### AI-289 plan

- Klar til implementering. Ejer: Game Coder. D-268-03 styrer First Land, skirmish, PvP og computeren. AI-282 genbruger de nye skirmish-vÃ¦rdier til `pvp1v1`.
- `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs:607,627â€“628` (D-188-01/D-205-01): guld/trÃ¦/sten 42/48/60 â†’ 84/96/120 work ticks, grundlast 25/25/25. Racejusteringer ligger i `FirstMatchRaces.Dwarf.cs:51` (dvÃ¦rgesten 29, Undead 23).
- `unity/Assets/AshAndIron/Data/rules-export.json` har ingen indsamlingsrÃ¦kker i dag. TilfÃ¸j dem via `Editor/FirstMatchTableExport.cs` (AI-233), og regenerÃ©r `unity/Assets/QuantumSim/Data/RulesTables.g.cs`.
- `unity/Assets/QuantumSim/Data/SliceTables.g.cs:19â€“20` har kun guld, 42 â†’ 84 ticks og last 25. Lad `unity/QuantumSim/Tools/import-rules.mjs:46â€“47` lÃ¦se eksporten, og erstat dubletten i `unity/Assets/QuantumSim/Simulation/World/WorldSim.cs:20,393â€“394` med tabellen.
- Forvent nye Ã¸konomi- og Ã¥bningspins, isÃ¦r `AI117B_GATHER`, `AI211_FIRST_LAND`, `AI135_SKIRMISH_PASSIVE` og `AI161F_MATRIX`. OpdatÃ©r tick-asserts i `FirstMatchFixtureVerifier.cs:4505,4660`, og registrÃ©r de faktiske Ã¦ndringer i `docs/team/codex-pins-baseline.txt`.
- RegenerÃ©r isÃ¦r `unity/QuantumSim/Parity/p1-economy-{ashford,first-land,pinewatch}.expected.jsonl`. Tjek Ã¸vrige P1-filer og slice-baselines `ai-221/222.expected.jsonl` for afledte Ã¦ndringer. KrÃ¦v `PARITY_EQUAL` for world og slice.
- Behold computerens tÃ¦rskler som udgangspunkt. JustÃ©r kun ud fra AI161F's 25 racepar (ingen stall) og AI-135's bÃ¸lgemÃ¥l, hvis byggeri eller angreb gÃ¥r i stÃ¥ eller falder uden for mÃ¥lene. MÃ¥l First Land-tid til 6/12/24 hÃ¦renheder fÃ¸r og efter.
- NÃ¦ste skridt: Ã¦ndr de tre work ticks i simulationen, og kÃ¸r indsamlingsfixtures. Planen er verificeret med git grep.

### AI-299 â€” In Progress

- Owner: Codex Game Coder. Inbox: `7bf68a2`, Wave 6 item 2b. Worktree: `.tmp/codex-ai-299-unity`, branch `codex/ai-299-drag-wall`, base `236adaa` (AI-287 host gates pending).
- Created the isolated worktree. Read the inbox spec and traced the existing wall preview, command sink, and touch arbitration in `FirstMatchPlacement.cs`, `FirstMatchRuntime.cs`, and `FirstMatchGesture.cs`. No gameplay edits or runtime checks completed. Quota data was unavailable.
- The coordinator withheld the Unity slot because of host memory pressure and previous stalls. Before/after captures, one fixture run with zero changed pins, a Web build with `check-web --mobile`, and a 412Ã—915 Playwright walkthrough confirming one eight-segment and one diagonal drag remain pending. Keep captures in `.tmp/ai-299/`. Keep integration behind AI-287 host gates.
- Next action: In the AI-299 worktree, add one-finger wall-drag ownership to `FirstMatchTouch.Frame`, preserving its two-finger camera path, then wire the existing wall preview and confirmation in `FirstMatchRuntime`.
### AI-242 structures in combat (In Progress, 2026-12-21)

[Assignment checkpoint](ai-242-structures-combat.md). Unity parity is pending an editor slot.

