### AI-229 / Codex game coder (2026-12-17)

- Status: In Progress. The editor tool, fixture hook, and source audit are ready for validation.
- Branch and commit: `codex/ai-229-determinism-lint` from `b249292`.
- Owner and dependency: Codex game coder, following AI-219 and its single simulation thread model.
- Changed files: `unity/Tools/DeterminismLint/` contains the Roslyn source check. `FirstMatchDeterminismLint.cs` adds the editor menu and batch entry point. The fixture partial and one `RaceCardKeys()` call add `determinism_lint=1` after the lint passes. Simulation changes are `det-ok` comments.
- Audit: Static tables are populated from fixed data. The two legacy economy dictionary loops are existence checks. `Cell.GetHashCode` hashes integer coordinates only. The Dwarf stone branch still contains a double calculation. Its sole live input is the pinned base load of 25, which rounds to 29 away from the midpoint.
- Findings for the Quantum port: Revisit the Dwarf percentage before generalizing the stone load or translating it to fixed point. `FirstMatchWalls.Scratch`, lazy `firstLandGrid`, wall views and shared `MapTerrain` memo buffers depend on single-threaded rules execution. `FirstMatchMaps.TextSource` must resolve to fixed map bytes before matches start.
- Fixture: Pending one Windows batch run in Unity 6000.6.5f1 with the Windows standalone editor target and comparison with `.tmp/pins-current.txt`. The lint uses the editor's bundled .NET 8 SDK. The check has no NuGet package dependencies. Unordered iteration detection covers typed collections, local initializers, common LINQ pipelines, and immediate key-list sorts. Sequences returned from opaque helpers require review.
- Web build: Outside the card's scope.
- Exact next action: Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in the AI-229 worktree once a Unity slot frees up, then compare the existing pins byte for byte.
