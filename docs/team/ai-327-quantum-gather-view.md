# AI-327 Quantum gatherers face their work and swing the right tool

Status: see the checkpoint at the end.

- Approach: no `.qtn` field. The Quantum sim already knows both facts: `WorldUnit.Resource` and the deposit cell it works (`DepositCell`: tapped site, else `Choose`, else the seat deposit). `ViewUnit` (`unity/Shared/MatchView/MatchView.cs`) gains `Resource` and `Site` (deposit cell as `y * 1024 + x + 1`, the same key as the offline `harvestSite`; 0 = none).
- `WorldSim.GatherSite(f, a, u)` (new, read-only, public): returns the key for a `Gather` worker with empty hands, else 0. `QuantumMatchView.Read` fills `Resource` and `Site` from it. No sim state, order or hash changes, so frame checksums and the skirmish goldens are untouched (no parity or golden rerun needed).
- `OracleMatchView` fills the same two fields from `MatchUnit.resource` / `harvestSite`, so both adapters stay equal in shape.
- `FirstMatchViewBridge.Shell(ViewUnit)` copies them into the shell `MatchUnit` (`resource`, `harvestSite`). `FirstMatchAtlasArt` and `AshAndIronPresentation` already read those, so facing, `gather_wood` / `gather_mine` and the AI-330 gold door stand apply online without further presentation code.
- Fixture key `quantum_gather_view=1` (`FirstMatchFixtureVerifier.GatherClip.cs`): a wood and a gold Quantum view unit through `Shell` give `gather_wood` / `gather_mine`, no site keeps `gather`, and the site decodes to the tree cell.
- Weak spots: `GatherSite` calls `Choose` (nearest free-slot deposit, loops cells x actors) once per gatherer per snapshot, a cost to watch at 1000 units (`ViewSeamGate.Bench`, not run). Only the offline-equivalent logic is fixture-checked; no live Quantum capture was taken. A worker's displayed site can flip between two deposits when slots fill, as the sim's own choice does.

## Checkpoint 2026-12-22
- Status: done (committed on c/ai-327-quantum-gather-view, not pushed).
- No `.qtn` change, no sim state change: `world-parity.ps1` and the skirmish goldens not rerun (nothing they hash changed).
- `FirstMatchFixtureVerifier.RunOpeningEconomy` exit 0, marker includes `quantum_gather_view=1`; pins 602 lines, 0 diff vs `.tmp/pins-current.txt` (ignoring CR, BOM, NAV_BUDGET). One valid fixture run (two earlier launches failed on launch mechanics: bare method name, and a second instance).
- Web: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=16850486`, port 4260, `check-web.mjs --mobile` Pixel 7 PASS (startup only). No Quantum skirmish capture taken (no local Quantum browser mode in this build).
- Next: run a PvP/Quantum match with atlas art and watch a wood worker (axe, faces the tree) and a gold worker (door stand); run `ViewSeamGate.Bench` for the `Choose` cost.
