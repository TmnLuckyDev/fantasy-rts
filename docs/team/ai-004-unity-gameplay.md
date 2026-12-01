# AI-004: First Unity mobile vertical slice

**Owner:** Game Coder  
**Branch/baseline:** `ai-004-first-unity-match` at `d2362d48db88636f70ef0cadbca3e608cc2c10f1`  
**Status:** In progress; opening rules fixtures pass in Unity batch mode. The playable scene, full simulation, AI and persistence remain in progress.

## Early checkpoint: opening economy rules

The first bounded milestone keeps simulation state free of Unity scene/view dependencies and implements executable fixtures for AI-009's opening checkpoints:

- Human starting bank `45 / 55 / 20`, population `5 / 0 / 10`, workers #2–#4 and next entity ID 12;
- collection carries 30 gold, 35 wood or 25 stone without crediting the bank, followed by one-time delivery to reach `75 / 90 / 45`;
- Barracks spend, 110 HP foundation, 40/140 progress at 235 HP, pause, idle stability, resume by another worker, 550 HP completion, and the 64 wood / 32 stone cancellation refund;
- unfinished-producer rejection, 75-gold Footman reservation, no spawn at 94 ticks, spawn at tick 95, population conversion, insufficient-gold rejection, and full queued-unit cancellation refund.

Implementation is under `unity/Assets/Game/Rules/FirstMatchEconomy.cs`. The Unity editor fixture entry point is `FirstMatchFixtureVerifier.RunOpeningEconomy`; it throws on the first mismatch and emits `AI004_OPENING_FIXTURES_SUCCEEDED` only after all checks pass.

This is deliberately not yet a full real-time match simulation: movement/travel time, map placement, fog, combat, AI, persistence, touch views and stylized presentation remain outside this first quota-safe milestone.

## Opening fixture checkpoint

- **Files saved:** `unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, their Unity metadata, and this report.
- **Code status:** Unity 6000.6.5f1 imported and compiled the moved files. Batch fixture run passed with `AI004_OPENING_FIXTURES_SUCCEEDED start=1 gather=1 construction=1 recruitment=1` in `unity/Logs/ai004-opening-fixtures.log` (ignored generated log).
- **Architecture note received after implementation:** AI-014 directs new game code under `unity/Assets/AshAndIron/`, with pure C# simulation separated from Unity presentation. The current WIP is already UnityEngine-free, but its `Assets/Game/Rules` location should be moved to `Assets/AshAndIron/Simulation` before validation. Keep the existing Smoke scene/build entry point usable and add the match separately.
- **Repository scope:** No Phaser, Render, root package, deployment, scene or build changes were made in this milestone. No APK or long-running Unity process was started.
- **Commit status:** Opening fixture milestone committed separately before scene integration.
- **Quota:** At resume, the local client reported 2% primary and 22% secondary usage; the project threshold is 90%.

### Exact next action

Build the first-land simulation and portrait presentation under `unity/Assets/AshAndIron/`, wire a fresh match through normal Unity startup and touch commands, and checkpoint AI, HQ outcome and save/resume fixtures before producing a playable Android build.
