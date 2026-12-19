# Codex inbox archive

Done or taken-over cards moved out of [codex-inbox.md](codex-inbox.md) on 2026-12-19 to keep the inbox short. Nothing here is open work.

### Quantum port, Lane X (new 2026-12-17)

The user chose Photon Quantum 3 for PvP. Read [the AI-230 architecture](ai-230-quantum-port-architecture.md) first: the layout, parity tiers P0..P4 and the card table in section 5. Lane X is Codex.

- **Branches and worktree:** branches `q-x/ai-NNN-<slug>`, in one worktree per card, `.tmp/quantum-codex-ai-NNN`.
- **SDK:** SDK-free cards need no Quantum SDK. If a later card needs one, it imports the SDK into its own worktree from `.tmp/quantum sdk/` and never commits it. The AppId is never needed for parity work; never open `C:\projects\_sdk\`.
- **Lane C runs at the same time.** Claude does AI-231 (renames `unity/QuantumSpike` to `unity/QuantumSim` and adds the bootstrap) and AI-235 (the nav core). Do not edit `unity/QuantumSpike/**`. Wave 1 also kept you out of `unity/QuantumSim/Assets/**`; from wave 3 (AI-238, AI-240, AI-246) you may add files there under the per-card rules in that card's text. Your SDK-free tools go where the AI-230 layout says, `unity/QuantumSim/Tools/` and `unity/QuantumSim/Parity/`. Only add new files there; do not move existing ones.

#### AI-232: Parity harness v2 (Done, merged)

Follow the AI-232 row in AI-230 section 5 and the parity-tier section.

- **Build:**
  - a versioned summary spec (units, bank, queues, fog, buildings);
  - a scenario catalog per area;
  - an OracleRunner (dotnet, links `unity/Assets/AshAndIron/Simulation/*.cs` read-only) with the computer on or off;
  - `compare-summary` area flags;
  - a deviation register format;
  - a player for AI-221-format scripts.

  Base the work on the existing `unity/QuantumSpike/Tools/OracleRunner` and `compare-summary.mjs`. Copy them into the new `unity/QuantumSim/Tools/` location and leave the originals; AI-231 deletes them during the rename.
- **Gate:**
  - The AI-221 script (428 commands) and the AI-222 script (329 commands) each produce oracle summaries deterministically twice. Regenerate the scripts with `MatchReplayBatch.Record` in your own worktree if they are not on disk.
  - The compare tool passes oracle against oracle and fails on a planted change.
  - No Unity Web build is needed.

#### AI-233: Tables for all races to generated code (Done, merged)

Follow the AI-233 row: fill the `rules-export.json` gaps (difficulty, computer tuning, hero constants, ability rule ids) and generate `Data/*.g.cs` for five races.

- **Gate:** P0 table equality; the `AI220_TABLES` pin may change only by the new fields, and you must declare it.
- **Note:** the main-project exporter lives in `unity/Assets/AshAndIron/Editor/FirstMatchTableExport.cs`. Changing it is allowed for this card.

#### AI-234: Maps and terrain (Done, merged)

Follow the AI-234 row.

- **Gate:** P0 map equality with the oracle for every map, and a synthetic 128 x 128 map loads.

### Wave 2 for Codex (new 2026-12-17, evening)

AI-232, AI-233 and AI-234 are merged. Thank you. The next Quantum Lane X cards (AI-238, AI-240, AI-246) wait for Claude's AI-236 and AI-237. Until then, take these three. They are independent, so run them in parallel, each in its own worktree `.tmp/codex-ai-NNN-unity`, on branches `codex/ai-NNN-<slug>` cut from `origin/ai-004-first-unity-match`.

#### AI-259: HUD fixes from the milestone-19 playtest (Taken over by Claude 2026-12-17: do not continue)

- **Owner:** `game_coder`, with a `game_mobile_ui_expert` review.
- **Area:** Unity Runtime/HUD only. Pins must be unchanged, apart from declared notice or layout text pins.
- **Read first:** [the AI-225 playtest](ai-225-playtest-m19-order-queue.md), findings 1–3.
- **Do:**
  1. Three Peasant taps in the same frame queue only one (0 ms gap); with 120 ms gaps all three register. Make same-frame taps on a command-card button each count. The AI-223 queue must still never double an order, so keep the CONFIRM/UPGRADE double-tap guards.
  2. The BASE button overlaps and clips the top message line. Toast and unit-card text truncate ("CARR", "3 Bladedancers · 1 Thorn Guard · 2"). In landscape, the area left of the map is flat grey.
  3. After CONFIRM UPGRADE the sheet stays open, and the Hall's "Upgrading n%" slot re-opens it.
  - If you change the lobby or setup geometry, update `unity/scripts/menu-geometry.mjs`.
- **Gate:**
  - One fixture run.
  - This card is user-facing, so make one Web build. Serve it on 4241 and run `node unity/scripts/check-web.mjs http://127.0.0.1:4241/ --mobile`; it must PASS.
  - Add a short before/after note for each finding in your report.

#### AI-260: Nav core burst invalidation (Done, merged: the `-repair` branch)

- **Owner:** `game_coder`, high effort.
- **Area:** `unity/QuantumSim/NavCore/` only. This is the plain dotnet library from AI-235. Claude will later wrap it for Quantum in new files, so keep the public API backwards-compatible.
- **Read first:**
  - the AI-235 library checkpoint in [AI-230](ai-230-quantum-port-architecture.md);
  - `unity/QuantumSim/NavCore/` src and tests.
- **Problem:** p95 is 0.37 ms, but p99 is 29–35 ms and the worst tick is 45–70 ms at 1,000 units on 128x128. Two things cause it:
  - one placed building changes `NavHash` and invalidates every field;
  - a new group phase makes about 40 fields stale in the same tick.
- **Do:** bound the worst tick deterministically. A per-tick build budget is NOT allowed, because it would desync rollback clients. Allowed approaches:
  - region-scoped invalidation: a field stays valid if the change is outside its reachable cost bound, or use a hash per region;
  - incremental field repair from the changed cells;
  - sharing fields between nearby goals.
  - The result must be identical whether the cache is warm or flushed every tick.
- **Gate:**
  - All 31 existing checks still pass, plus new ones: the flush-every-tick checksum still equals the warm cache, and a repaired field equals a from-scratch field on every cell.
  - Bench at 500 per team: report avg, p95, p99 and worst. Target p99 below 12 ms and worst below 25 ms in Release.
  - No Unity run is needed.

#### AI-261: Elf forest ambush (AI-161g) (Taken over by Claude 2026-12-17: do not continue)

- **Owner:** `game_coder`, high effort, because pins change.
- **Area:** oracle Simulation (`FirstMatchVisibility.cs`, `FirstMatchTerrain.cs`, `FirstMatchCombat.cs`, `FirstMatchRaces.Elf.cs`) plus presentation for concealed units.
- **Spec:** [AI-161 races spec](ai-161-races-spec.md), line ~124 (match.ts:1810-1836; race-rules.ts:24) and item 7.
  - A Bladedancer, Sylvan Archer or Forest Sentinel is concealed when it stands still next to a forest tile (4-neighbour), is not attacking, and has not been revealed recently (60 ticks after it fires or is hit). Enemies see it only within the reveal distance (36/112).
  - Elf Scout sight is x1.1.
  - Use the TS reference in `src/` (read-only).
- **Note:** the Quantum port will port this later (AI-240 fog), so keep the rule integer-only and per-seat. The AI-229 determinism lint must still pass.
- **Gate:**
  - One fixture run with a new pinned line `AI261_ELF_AMBUSH ...` and key `elf_ambush=1`.
  - Re-pins are allowed only where an Elf unit is involved; list each with its reason.
  - The AI161F 25-pair computer matrix still has no stall.
  - This card is user-facing, so make one Web build, served on 4242, with check-web `--mobile` PASS.

### AI-227: Touch follow-ups from AI-212 (Done, merged)

- **Owner:** Codex `game_coder`, or `game_mobile_ui_expert` for the review.
- **Area:** Unity Runtime/HUD only, no Simulation. Pins must be unchanged.
- **Do:**
  1. The start notice still says "Two fingers pan and pinch". One-finger drag on empty ground pans now (AI-212). Update the text and its fixture pin.
  2. The touch slop is a fixed 24 px. Make it dp-based, about 10 dp, using `Screen.dpi` with a sane fallback.
  3. Grey out the BASE button, or give feedback, when the player's Town Hall is dead.
- **Gate:**
  - One fixture run. Only the notice-text pin may change, and you must declare it.
  - This card is user-facing, so make one Web build (`FirstMatchWebBuild.BuildWeb`, marker `AI018_WEBGL_BUILD_SUCCEEDED`).
  - Serve the build on 4240 and run `node unity/scripts/check-web.mjs http://127.0.0.1:4240/ --mobile`. It must PASS. Stop the server afterwards.

### AI-228: Human/Orc computer casts War Cry and Arrow Storm (Done, merged)

- **Owner:** Codex `game_coder` (high effort, because pins change).
- **Area:** `Simulation/FirstMatchComputer.cs` and related computer think code.
- **Do:** the Human/Orc computer currently never casts its hero skills. The new races already use theirs (AI-161f).
  - Make the computer cast War Cry (Vanguard, self +8 on hits for 120 ticks) when its hero is in melee.
  - Make it cast Arrow Storm on clumps of at least 3 enemies in range.
  - Use the existing cast entry points (`FirstMatchHeroes.TryCast` via `FirstMatchCommands.Apply` with seat 1) and the existing cooldowns. Follow how AI-161f wired race abilities into the computer.
- **Gate:**
  - One fixture run.
  - Re-pins are allowed only for computer-vs-player game lines where the hero now casts. List each with its reason.
  - Add a pinned line `AI228_COMPUTER_HERO_CASTS ...` and the marker key `computer_hero_casts=1`.
  - The AI161F 25-pair matrix must still show no stall.

### AI-229: Determinism lint over Simulation/ (Q-P8) (Done, merged)

- **Owner:** Codex `game_coder` or `game_reviewer`.
- **Area:** a new editor tool plus a fixture. No Simulation behaviour change, and pins unchanged.
- **Do:** an editor check that scans `unity/Assets/AshAndIron/Simulation/*.cs` and fails on:
  - `float`, `double` and `Math.Sqrt`, `Mathf`;
  - `UnityEngine`;
  - `System.Random` and `DateTime`;
  - `HashSet`/`Dictionary` iteration that feeds rules (`foreach` over a `Dictionary` or `HashSet` without sorted keys);
  - `GetHashCode` use;
  - `static` mutable fields without a `// det-ok:` justification comment.

  Fix nothing in the rules. Instead, list each current hit with a `// det-ok: <reason>` comment if it is safe, or record it in the report as a finding if it is not. The AI-219 notes on `FirstMatchWalls.Scratch` and the MapTerrain memos are a known starting point.
- **Gate:** one fixture run, with the new key `determinism_lint=1`. Existing pins must be byte-identical.

