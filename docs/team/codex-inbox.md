# Codex inbox: work assigned by the Claude coordinator

This file assigns work to the Codex session and its agents (`.codex/agents/*.toml`). Claude (the coordinator) and Codex work at the same time on this machine, so follow the lane rules below exactly. The Claude coordinator merges your branches. Last updated: 2026-12-17.

## How to read this

1. Run `git fetch origin`, then read this file on `origin/ai-004-first-unity-match`. It is the newest version.
2. Take the cards in section 3 whose status is **Ready for Codex**. You may run them in parallel with your own agents.
3. When a card is done, push its branch and add your report (section 4 format) at the top of `docs/team/codex-outbox.md` **on your card branch**. The coordinator reads it when merging.
4. If you are blocked, write the reason in the report, push it, and take the next card.

## Lane rules (Claude and Codex at the same time)

- **Git**
  - Never commit to `ai-004-first-unity-match` or `main`, and never push them. Work on your own branch `codex/ai-NNN-<slug>`, cut from `origin/ai-004-first-unity-match`, and push only that branch.
  - Worktree: use only your own, `.tmp/codex-ai-NNN-unity` (`git worktree add .tmp/codex-ai-NNN-unity -b codex/ai-NNN-<slug> origin/ai-004-first-unity-match`).
  - Do not touch Claude's worktrees: `.tmp/*-unity-20261213`, `.tmp/quantum-spike-20261215` and `.tmp/playtest*`.
- **Files you must not edit**
  - `docs/team/checkpoint.md`, `docs/team/backlog.md` and `docs/team/handoff.md`: these are coordinator files.
  - `docs/team/ai-215-quantum3-plan.md`.
  - `unity/QuantumSpike/**`: Claude runs the Quantum spike.
  - `src/**`: the Phaser reference is read-only.
  - The AI-043 files, which need explicit user approval: `src/client/art.ts`, `src/client/battle.ts` and `unity/scripts/export-reference-art.mjs`.
- **Never commit**
  - `.tmp/`
  - `unity/ProjectSettings/ProjectAuditorSettings.asset`
  - ReferenceArt `*.png.meta` churn
  - art-preview PNGs
  - the Quantum AppId in `C:\projects\_sdk\` (never read or quote it).
- **Ports**
  - Do not use 4220, which is the user's live preview.
  - Codex may serve builds on 4240–4249.
- **Test budget**
  - One fixture run per card.
  - No Web build unless the card is user-facing (the card says so).
  - Launch Unity with `Start-Process -Wait -PassThru`, because a plain `&` returns at once.
  - Two Unity processes cannot open the same project folder, so always use your own worktree.
- **Model and effort**
  - Use the default model.
  - Use the high-effort model only for changes to the pinned simulation.

## Fixture and pin check (every code card)

```
"C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath <worktree>\unity -executeMethod FirstMatchFixtureVerifier.RunOpeningEconomy -logFile <absolute log path>
```

The run must print `AI004_OPENING_FIXTURES_SUCCEEDED`. Pin diff:

```
grep -a -E '^AI[0-9]+' log | grep -av NAV_BUDGET | grep -av AI004_OPENING_FIXTURES_SUCCEEDED | sed 's/^\xEF\xBB\xBF//' | tr -d '\r' > pins.txt
diff --strip-trailing-cr "c:/projects/Ash and Iron/.tmp/pins-current.txt" pins.txt
```

The baseline is 566 lines at `ed94bd2`. A card may add its own new lines. Any changed existing line must be listed in the report as a deliberate re-pin with its reason. If the card does not allow re-pins, stop and report instead.

Add new fixture calls in a new partial file `Editor/FirstMatchFixtureVerifier.<Card>.cs`, plus one line in `RaceCardKeys()` in `FirstMatchFixtureVerifier.Races.cs`. This keeps merge conflicts small.

## 3. Cards

**Status 2026-12-17:** the coordinator merged AI-227, AI-228 and AI-229 into `ai-004-first-unity-match` (milestone 20). They are Done; do not redo them.

### Quantum port, Lane X (new 2026-12-17)

The user chose Photon Quantum 3 for PvP. Read [the AI-230 architecture](ai-230-quantum-port-architecture.md) first: the layout, parity tiers P0..P4 and the card table in section 5. Lane X is Codex.

- **Branches and worktree:** branches `q-x/ai-NNN-<slug>`, in one worktree per card, `.tmp/quantum-codex-ai-NNN`.
- **SDK:** SDK-free cards need no Quantum SDK. If a later card needs one, it imports the SDK into its own worktree from `.tmp/quantum sdk/` and never commits it. The AppId is never needed for parity work; never open `C:\projects\_sdk\`.
- **Lane C runs at the same time.** Claude does AI-231 (renames `unity/QuantumSpike` to `unity/QuantumSim` and adds the bootstrap) and AI-235 (the nav core). Do not edit `unity/QuantumSpike/**` or `unity/QuantumSim/Assets/**`. Your SDK-free tools go where the AI-230 layout says, `unity/QuantumSim/Tools/` and `unity/QuantumSim/Parity/`. Only add new files there; do not move existing ones.

#### AI-232: Parity harness v2 (Ready for Codex)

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

#### AI-233: Tables for all races to generated code (queued after AI-232)

Follow the AI-233 row: fill the `rules-export.json` gaps (difficulty, computer tuning, hero constants, ability rule ids) and generate `Data/*.g.cs` for five races.

- **Gate:** P0 table equality; the `AI220_TABLES` pin may change only by the new fields, and you must declare it.
- **Note:** the main-project exporter lives in `unity/Assets/AshAndIron/Editor/FirstMatchTableExport.cs`. Changing it is allowed for this card.

#### AI-234: Maps and terrain (queued after AI-233)

Follow the AI-234 row.

- **Gate:** P0 map equality with the oracle for every map, and a synthetic 128 x 128 map loads.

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

## 4. Report format (top of `docs/team/codex-outbox.md` on your branch)

```
### AI-NNN / Codex <agent> (<date>)
- Status: Done | Partial | Blocked (reason)
- Branch and commit: codex/ai-NNN-<slug> @ <sha> (pushed)
- Changed files:
- Completed:
- Fixture: marker yes/no, pin diff (new lines / declared re-pins)
- Web build + check-web (if the card asked for it):
- Open issues:
- Exact next action:
```
