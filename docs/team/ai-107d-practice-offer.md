# AI-107d · Practice offer

**Status** · Implemented and committed in `f99e4491` on `codex/ai-107d-offer`. Game Coder owns implementation. The coordinator owns the Unity gate. Dependencies are AI-107a–c, AI-472 medals and AI-473 COMFORT.

**Changed files** · Runtime edits are in `FirstMatchFlow.cs` and its Practice, Comfort and Medals partials, `FirstMatchSetup.cs`, `FirstMatchSetupScreen.cs`, `FirstMatchRuntime.cs`, `FirstMatchMedals.cs` and `FirstMatchResultScreen.cs`. Fixture edits are in `FirstMatchFixtureVerifier.cs` and its Comfort and PracticeExit partials.

**Decisions** · The lobby places PRACTICE and SKIP below the header. The offer uses space above the race cards to preserve the PLAY NOW and RESUME rectangles in portrait. HOW TO PLAY keeps a single practice entry beside BACK. The flow checks history before loading preferences and keeps that eligibility for the current lobby visit, including when a new player edits a choice. Practice entry, Skip, real solo and room launch, and successful save load persist dismissal. Escape and Android Back use the same runtime input path. COMFORT sound works from the paused practice menu, and practice is excluded from medals and best times.

**Evidence** · The .NET 5 managed harness passed `PracticeOfferIsNewPlayerOnly`, `PracticeScenarioHasNoWavesOrLoss`, `PracticeGoalsFollowAppliedState`, `PracticeExitAndEasyHandoff`, `VerifyComfort` and `VerifyMedals`. The latter two used managed shims for Unity preferences, gamma conversion and texture upload. Portrait geometry passed at 320×568, 360×640 and 412×915 in both text sizes, at 1× and 2× density, with and without RESUME. The new fixture is registered in the main list. The runtime and editor fixture sources compiled with Roslyn against Unity 6000.6.5f1 references for Windows standalone editor, with unrelated Quantum-backed fixtures stubbed for the compile. `git diff --check` passed. Local quota data was unavailable.

**Pending** · Unity rendering and touch, physical Android Back, live room entry and the full Unity fixture suite including its pinned lines.

**Next action** · The coordinator runs the Unity AI-107d acceptance gate on this branch, starting with `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1.
