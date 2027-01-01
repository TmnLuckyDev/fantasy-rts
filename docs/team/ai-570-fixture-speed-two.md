# AI-570 Faster Unity fixture checks

**Status** Coder implementation and Windows .NET verification complete. Unity acceptance is pending. The card branch started at `5417af39` from local `codex/gathered` with `int/batch7` already included. Simulation commit `18729d9e` and editor commit `66986709` contain the changes.

The roughly 11-minute Unity suite repeated passive openings, collected unused bot telemetry, and revisited map and visibility work. The reported Unity wall check took 71 seconds. Tower and tuning now share 24,000 opening ticks, with the tower-loss check running on a separate copy. The Normal guard reused four Average results for Passive after observing that those bots stayed home. The fifth ran independently. The outcome-only bot still simulates through the same terminal tick or cap. The parser reuses the resealed Classic result and independently parses each malformed input.

The wall verifier still checks every structure and deposit at all 175 snapshots, using indexed reachability for the same eight-neighbour graph. The simulation's wall-placement guard uses equivalent cardinal connectivity because every legal diagonal has an open cardinal detour. Its second search stops once all surviving reachable cells are found. Fog fills the same integer disk by row and terrain queries reuse the last loaded map.

| AI-505 lab methods | Before (s) | After (s) |
| --- | ---: | ---: |
| VerifyComputerWallsOpen | 29.59 | 26.64 |
| VerifyComputerDifficultyGuard | 18.64 | 14.09 |
| VerifyEasyArmyCap | 18.06 | 16.13 |
| VerifyAi161fMatrix | 6.51 | 6.21 |
| VerifyEasyCurve | 5.99 | 5.34 |
| VerifyComputerEscalation | 5.04 | 4.46 |
| VerifyComputerTuning | 3.29 | 1.14 |
| VerifyComputerTowers | 2.77 | 2.71 |
| VerifyComputerDeterminism | 1.48 | 1.34 |
| VerifyAi135SaveRestore | 0.93 | 0.67 |
| **Total** | **92.29** | **78.71** |

One Release sample per revision with Windows .NET SDK 5.0.401, using the same ten methods from the AI-505 lab and .NET JSON. All 44 non-timing lines matched. No expected match hash edits or measured hash changes. AI353F Normal and resumed both emitted `6f6dd47553501d39`, Easy `7ec9dcf8153e8489`, and Hard `ed078871df382970`. Differential checks matched 3,000 wall placements and 1,000 fog grids. The Classic map checks, five independent Passive comparisons and determinism lint passed.

**Next action** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 Windows Editor batch mode with `ASHIRON_FIXTURE_TIMING=1` and compares the success marker, all pins and timing lines with the matching Unity baseline. That run covers the attack alert callback and Unity serialization.
