# AI-107a · Practice scenario

**Status** Implemented and verified under .NET. Unity gate pending. Game Coder owns the card. It follows the AI-107 design and AI-102's in-memory practice decision. Implementation commit `5044754b`.

**Files and decisions** `practice.map.txt` and its Unity metadata add a 36 × 22 map. `FirstMatchTerrain.cs`, `FirstMatchSimulation.cs` and `FirstMatchSetup.cs` load it from Resources and start the offline lesson only through the dedicated setup. The reserved map ID is the single opt-in. The start uses existing two-seat rules to skip thinking and defers HQ outcomes. It spawns one Vanguard directly because the standard hero-start options spawn one for each seat. Standard housing already fits the three workers, hero and five Footmen. `FirstMatchFixtureVerifier.Practice.cs`, its metadata and the normal verifier call add one acceptance key.

**Evidence** The fixture passed on Windows with .NET SDK 5.0.401 using linked game sources and a filesystem-backed Unity Resources stand-in. It advanced 6,000 ticks with idle workers, an unseen camp at startup, no waves and no losses. Ordered workers delivered gold and built the Barracks. Five Footmen trained and reached, scouted and destroyed the camp. Early camp destruction and early player HQ loss kept the lesson active. Ordinary HQ loss still resolved. OracleRunner output matched baseline `ed8b69c7` byte for byte for solo `p1-economy-first-land.replay` (state hash `5b450a53e85bb951`) and two-seat `ai-222.replay` (state hash `0a3cfeb1265fc7e8`).

**Pending** Unity import and the complete editor fixture, including its save and parity gates, await the coordinator. No Unity session was started. The project pins Unity 6000.6.5f1. The target for the later device check is Android portrait.

**Next action** In Unity 6000.6.5f1, run `FirstMatchFixtureVerifier.RunOpeningEconomy` on this branch and check for `PracticeScenarioHasNoWavesOrLoss=1`.
