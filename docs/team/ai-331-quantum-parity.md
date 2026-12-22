# AI-331: Quantum parity for AI-320 and AI-340/341

Status: Done (branch `c/ai-331-quantum-parity`, base 8555827). Claude-owned after Codex stopped (see the note at the top of `codex-inbox.md`). `FirstMatchSimulation` is the reference and is unchanged.

## What the port now does
`unity/Assets/QuantumSim/Simulation/World/`:
- `CombatTargets.cs` (new): AI-320 constants (AcquireCap 7, AcquireEvery 4, LeashCells 8, WorkerLeashCells 4, EngageTicks 160, EngageRefresh 60, WorkerFightTicks 100), `AcquireCells`, `CanFight`, `FightTargetOf`, `EndFight` (plain Move home), `PickAcquire`/`Acquire(force)`, `EngageTick` (re-acquire after a kill, engaged-archer switch off a covered target, refresh), `StartWorkerFight`, `StrikeReady` (worker gate in `Queued`); AI-340 `Outranks`/`TargetClass` (covered-last for ranged, class, separation, hp, id); AI-341 `PendingDamage`/`Covered` over `WMissiles`.
- `CombatRules.cs`: `HitDamage` pulled out of `Damage` (the shared hit terms, the oracle's `HitBonusSum`); ranged `Strike` early return; worker `Queued` cooldown in `Strike`; `Retaliate` starts the worker fight and a worker hits with its own damage (Scouts keep the flat 4); `CallDefenders` switches only to a better-ranked attacker; `IssueAttack` accepts workers; `AttackTick` uses `StrikeReady`; `AutoTarget` and `NearestFoe` (Advance/Raid) rank through `Outranks` over grid candidates (`Gather`, scratch list `Rank` in `CombatGrid.cs`) instead of nearest-by-separation.
- `WorldSim.cs` unit loop: acquire and overlay before the unit's own order, forced `Acquire` after an Attack or Defend ended Idle (`wasChase`).
- `World.qtn`: `WorldUnit.FightTarget/FightHome/FightUntil` (codegen re-run). The Quantum frame checksum covers them; there is no separate hash.
- `Data/RulesTables.g.cs`: regenerated from `rules-export.json` (worker rows damage 5, range 24; five lines).
- Missile list insertion order is untouched (landing and prediction read it).

## Replays (`unity/QuantumSim/Parity/`)
`gen-p1-fight.mjs` writes `p1-fight-acquire`, `-leash`, `-worker`, `-priority`, `-overkill` (First Land, two human seats, orders from tick 3). Register rows are in `Parity/README.md`.

## Results
- `powershell -File unity/QuantumSim/Tools/world-parity.ps1 -Out .tmp/ai-331/out/wp1`: `WORLD_PARITY_OK scripts=29 areas=match,units,bank,buildings` (24 existing p1 scripts plus 5 new), 0 diffs at tolerance 0, 59 s. The extra areas `queues,fog,progression` were compared on the same outputs with `compare-summary.mjs`: all PARITY_EQUAL.
- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` printed (one run). Pins: 600 lines, 0 diff against `.tmp/pins-current.txt` (CR ignored). No `quantum_shadow` line changed (that fixture reads the oracle only).
- `node unity/QuantumSim/Tools/check-hygiene.mjs`: HYGIENE_OK.
- Fixture runs: 1 (of 4 budgeted). Unity launches: bootstrap codegen with `-ForceCodegen`, one world-parity run, one fixture run.

## Weak spots
- The new replays pass first time, so I did not prove they would fail without the port; the oracle traces show the fights happen (acquire, kill chains, retaliation, covered shots), but the worker fight and the home walk are covered by one scenario each.
- Not modelled in the port (not in it before either): the Hard raider worker preference (computer, AI-247), abilities in the arrow prediction (AI-245), so `HitDamage` has no ability terms.
- Candidate queries use the 4x4 target grids with slack 1; a teleport (ferry unload) between grid rebuilds would need a wider slack, as for every other grid query.
- Skirmish nav ruleset goldens (`skirmish-*.golden`) were not regenerated or run: auto-acquire changes combat under Skirmish too, so the goldens are probably stale. Next action for the owner of AI-248: re-run `WorldSkirmishTest -skirmishPhase golden -writeGolden 1` and review.

## Exact next action
Merge `c/ai-331-quantum-parity`; then regenerate the Skirmish goldens (AI-248 owner), and run `world-parity.ps1` again after any further oracle combat change.
