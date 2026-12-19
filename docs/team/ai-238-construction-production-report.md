# AI-238 Quantum construction and production

The Codex game coder owns `q-x/ai-238-construction-production` from `dba4acb`. This card builds on AI-237 world dispatch, AI-239 movement and AI-241 combat. AI-240 adds the fog behavior behind the existing placement hook.

- Status is verified on the assignment branch and ready for integration.
- `acd05d3` adds deterministic foundation placement and work, construction queues, recruitment and cancellation, repair, demolition, dismissal, rally, and Settlement drop-off. It also exposes command availability to the shared match UI. The follow-up compile fix qualifies `WorldRules.Range` in `BuildProduction.cs`.
- Shared source files touched are `Simulation/Commands/SimCommands.cs`, `Simulation/World/World.qtn`, `Simulation/World/WorldSim.cs`, `Simulation/World/WorldSummary.cs`, and `View/QuantumCapabilities.cs` under `unity/Assets/QuantumSim`. Construction rules are in the three new `Build*.cs` files.
- Windows Standalone batch editor 6000.6.5f1 with Photon Quantum 3.1.0 Stable 2313 reported `BOOTSTRAP_OK`. The construction and economy gate reported `AI238_BUILD_PARITY_OK scripts=6` with 1,056 exact checkpoints across match, units, bank, queues, and buildings. Construction cases span First Land, Ashford Original and Pinewatch Vale. Ashford exercised seat 1 foundation placement and training. Build cases reported zero `notYet` rejections. Evidence is under `unity/Logs/bootstrap-configure.log` and `unity/QuantumSim/Logs/build-parity/`.
- The legacy AI-224 slice reported `PARITY_EQUAL` and `PARITY_OK` for all 120 checkpoints at zero tolerance, with the established Defend-as-Idle compatibility option. The comparison is in `unity/QuantumSim/Logs/parity/compare.txt`. The staged diff and Quantum hygiene check passed.
- Wave 6 can exercise the Quantum queue and resume paths together with the AI-287 UI. `QueueBuild` and group `Issue Build` already accept explicit workers, while Quantum still needs the `PickIdleBuilder` path. Queue and rally indicators need view wiring. After AI-240 is present, placement can use its visibility and ambush helpers to match the Oracle's redaction for a concealed enemy near a foundation.
- The replay and slice runs use the deterministic command path in the main Unity project. Touch, device and rendered build evidence is pending.

The coordinator's next action is to merge the AI-238 branch, then run `FirstMatchFixtureVerifier.RunOpeningEconomy` against the integration checkout and compare its pins to the current milestone baseline.
