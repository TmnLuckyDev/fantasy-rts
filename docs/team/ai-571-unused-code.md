# AI-571 · Code nobody calls

**Committed, awaiting the Unity gate.** Owner: Codex. Dependency: AI-553, included in base `1f8d208e` on `ai-004-first-unity-match`.

Superseded private helpers remained after presentation, save recovery and Quantum targeting and navigation moved to their current paths. The audit found 18 removable declarations or nested types across ten C# files.

- **Runtime (`816b6330`).** Removed `FirstMatchRuntime.MakeUnit`, `Part`, `UpdateSelectionRing`, the five-argument `Tile`, `Mat`, `PreserveFile` and `chipStyle`, plus `FirstMatchFlow.DrawCrest`, `FirstMatchFlow.codeFrame` and `FirstMatchAtlasArt.StepSeconds`. The HUD source fixture now ends its `LoadSave()` camera assertion at `PreserveRecoveryFiles()`.
- **Quantum (`c558966f`).** Removed `WorldSim.ReachFilter` and `LiveFilter`, the private `SliceSim.CanStep` and `WorldNav.CanStep` helpers, and `SpikeClient.rbMsSum`, `lastResim` and `profSum`.
- **Editor (`ef5f93f9`).** Removed `VerifyAi095UnknownKindFallback`, which was absent from the runner. The existing pins and fixture output keys are identical in the source diff.

**Retained candidates.** No whole script was certain to be unused. `FirstMatchBuild`, `FirstMatchSceneSetup`, `FirstMatchKindArtSheet`, `FirstMatchElfArtPreview` and `SpikeBuild` expose Editor or batch entry points. `ReferenceArtImportSettings` and `Wave2AtlasImporter` receive Unity import callbacks. `RulesTables.Computer.Plans` is generated public data. `Ai161cListExt.Select4` is used as an extension method. `AttackOwnsHeader` is called by reflection in a fixture. Unity messages, WebGL bridges, and serialized fields and types were checked as possible entry points.

**Evidence.** Roslyn parsed 454 scripts in Windows Editor, WebGL and Android configurations with zero duplicate `FirstMatchRuntime` members. The text and GUID scan covered 908 tracked reference files. `srcchecks.py 1f8d208e` and `git diff --check` passed. The Windows `qc.sh codex-ai-428` compile failed on stale generated Quantum code. A rebuild with the same generated files gave 13 identical diagnostics on the base and the card for missing `Seen`, `WRememberedWalls` and `WKeep`. There were zero new diagnostics. No expected match hash moved in the source diff. Runtime hashes and save round trips are still unmeasured.

**Next action.** Coordinator, run the Unity 6000.6.5f1 Windows batch gate with regenerated Quantum sources for `FirstMatchFixtureVerifier.RunOpeningEconomy` and `AshAndIron.QuantumSpike.Editor.WorldParity.Run`; record the save round-trip results and compare the emitted match hashes with the live baseline. WebGL and Android builds were outside this card’s gate.
