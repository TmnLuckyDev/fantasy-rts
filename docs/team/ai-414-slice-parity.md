# AI-414: retire the old slice parity check

2026-12-24, branch `c/ai-414-slice-parity`. Status: done, not merged; the full fixture is still to be run.

The check compared the AI-224 prototype (`SliceSim`) with today's rules and failed from tick 20 (new units walk to the default rally). The live online simulation is `WorldSim`, checked by `world-parity.ps1`, which is unchanged.

## Removed
- `unity/QuantumSim/Tools/parity.ps1`: only `bootstrap.ps1` called it.
- `unity/Assets/QuantumSim/Editor/SliceParity.cs` (+ `.meta`): only `parity.ps1` called it; its GUID is referenced nowhere.
- The parity step in `bootstrap.ps1`. It now prints a pointer to `world-parity.ps1`. `-SkipParity` is still accepted and does nothing.

## Kept, and why
- `Simulation/Slice/*`: `WorldSim` and the command layer use `SliceSim`, `SliceUnit` and `SliceCommand`; the spike client, scale bench and local mode run the slice.
- `Data/SliceTables.g.cs`, `import-rules.mjs`, `Parity/ai-224.extras`: `SliceSim` reads the tables, and the importer reads the extras.
- `Tools/compare-slice-legacy.mjs`: `compare-summary.mjs` (world parity's compare tool) calls it for legacy text input.
- `Tools/OracleRunner/LegacyOracle.cs`, `Parity/ai-224.replay`: compiled into the OracleRunner that world parity uses; the replay still plays on the oracle alone.
- Older docs that mention `parity.ps1` or `-SkipParity` are history and are not edited.

## Verification (no Unity)
- PowerShell parser: 0 errors in `bootstrap.ps1`, `world-parity.ps1`, `build-parity.ps1`, `replay-gate.ps1`, `view-ab.ps1`; `bootstrap.ps1` still declares `SkipParity`.
- `dotnet build -c Release` of OracleRunner: 0 warnings, 0 errors.
- `world-parity.ps1` with a non-existent `ASHIRON_UNITY`: `REPLAY_KINDS_OK checked=69`, 34 of 34 oracle outputs, then it stops where Unity would start.
- `check-hygiene.mjs`: `HYGIENE_OK`.
- Not run: Unity (compile, fixture, bootstrap, world parity on the Quantum side).

## Found, not changed
`import-rules.mjs --check` reports `SLICE_TABLES_STALE` (`Rulesets.g.cs` is up to date). Regenerating changes the rules hash and the worker rows (damage 0 to 5, range 0 to 24). Only `SliceSim`'s slice mode reads those rows, so the live world simulation is not affected.
