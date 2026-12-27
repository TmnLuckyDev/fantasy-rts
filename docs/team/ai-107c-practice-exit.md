# AI-107c Practice exit and Easy handoff

**Status** Implemented on `codex/ai-107b-goals` in `2628f959` and the follow-up verification commit. Game Coder owns the card. Depends on AI-107a and AI-107b.

**Changes** `FirstMatchFlow.Practice.cs` and `FirstMatchRuntime.Practice.cs` add completion, restart, leave, background pause and the one-match Easy handoff. Small runtime, flow and WebGL template hooks route those transitions. Save previews are read-only, and accepted replacements use solo save recovery. `StartPractice()` is the entry for AI-107d. The main menu has no practice button yet.

**Evidence** `PracticeExitAndEasyHandoff=1`, `PracticeScenarioHasNoWavesOrLoss=1` and `PracticeGoalsFollowAppliedState=1` passed on Windows with .NET SDK 5.0.401, a two-thread cap and managed stand-ins for Unity APIs and presentation. The exit fixture checks both generations byte for byte, failed launch, KEEP SAVE, page hiding and fresh Easy starts for Human, Orc, Dwarf, Elf and Undead using the lobby map and hero. The saved Hard preference stays intact. The runtime and new fixture compiled against Unity 6000.6.5f1 Windows Standalone references. Node verified WebGL visibility event dispatch. The three new meta GUIDs are unique and 32 hexadecimal characters long.

**Pending** The full Unity fixture, live portrait layout and touch input, and actual browser hide and close behavior await the coordinator. No Unity or browser was launched for the card.

**Next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and check for `PracticeExitAndEasyHandoff=1`.
