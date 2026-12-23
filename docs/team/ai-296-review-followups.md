# AI-296: follow-ups from the AI-295 review (Quantum)

## Checkpoint 2026-12-23

- **Status:** code done on `c/ai-296-review-followups` (not pushed).
- **I-1:** `WorldSim.Step` decides the outcome, then collects the dead refs, then destroys. A probe showed Quantum's `Destroy` does not move other components (in the editor, FrameEmulator), so the old order was not an observed bug. Parity scripts `p1-outcome-hall` (Hall + mid-array Peasant, Victory, tick 241) and `p1-outcome-draw` (both Halls + mid-array Peasant, Draw, tick 195) equal the offline rules. `WorldCombatTest` had been stale since AI-240/AI-320 and is green again (2127 checks).
- **I-3:** skirmish bench, 1,000 units, editor Mono, one other Unity process (opening fixture) running. p95 of the fog sum is 0.94 ms (human:orc), 0.84 ms (elf:elf), 0.77 ms (computer seat). Below 2 ms, so nothing was optimised. No device figure.
- **N-3:** `WorldFog.Initialize` clears both bitsets at match start. **N-6:** already fixed on the base.
- **world-parity:** a compare with no verdict is now retried once and reported with exit code and stderr as an error, not a difference; old Quantum outputs are deleted first. The cause of AI-303's flake is not proven: its files were written before the compare and no stderr was printed, which points to `node` ending before it ran, not to a half-written file.
- **Gates:** `WORLD_PARITY_OK scripts=34`; skirmish golden verify `AI248A_SKIRMISH_OK checks=4206`; goldens unchanged.
- **Fixture (merged with a44d3e57):** exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED`, 684 pins with 0 differences from `.tmp/pins-current.txt`. Parity, golden and bench ran before that merge, which brought no Quantum change.
- **Exact next action:** merge `c/ai-296-review-followups` into `ai-004-first-unity-match` before AI-393 changes start positions.
