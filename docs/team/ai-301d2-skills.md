# AI-301d2 ? Human and Orc hero skills

**In progress** ? Codex ? `codex/ai-301d2-skills` from `c6061191`. Depends on AI-301c/d and the eight rank-1 decisions approved on 2026-12-27.

Both simulations implement Shoulder Charge (22), Spotter?s Flare (27), Caltrop Line (28), Marked Quarry (29), Fire Pot (35), Pace Breaker (37), Raider?s Mark (38) and Hamstring Dart (39). This milestone changes the kit, combat and fog rules, the generated rule table and the OracleRunner summary. Quantum stores Fire Pot?s four victim IDs in two existing ability timer rows per equipped seat. No `.qtn` change.

The baseline OracleRunner build passed on Windows with .NET SDK 5.0.401, with snapshots recorded for 48 loadout-free replays. The modified OracleRunner compiled. Unity 6000.6.5f1 and its editor fixtures and Quantum parity gate remain pending for the coordinator.

**Exact next action** ? Add the eight mirrored skill fixtures and directed parity scripts, then compare the current OracleRunner against the recorded baseline.
