# AI-107b · Practice goals

**Status** Implemented on `codex/ai-107b-goals`. Game Coder owns the card. It depends on AI-107a's offline practice scenario and reserved map.

**Changes** `FirstMatchGoal.cs` tracks all five milestones from applied state after each local tick. `FirstMatchRuntime.Goal.cs` and small hooks in `FirstMatchRuntime.cs` display the earliest unfinished step and up to one outline. The outline uses repaint drawing, so normal input passes through. The camp is eligible for a mark only in current sight. The build marker prefers the clear pad at (11, 14), and the scouting marker follows visible ground toward the camp along the practice road. AI-107c can read `FirstMatchRuntime.PracticeLessonComplete`.

**Evidence** `FirstMatchFixtureVerifier.Practice.cs` and its verifier-list entry add `PracticeGoalsFollowAppliedState=1`. The two practice fixtures passed under .NET SDK 5.0.401 on Windows with a filesystem Resources stand-in. The new fixture covers all milestones, rejected orders, a canceled hire, early actions and both unexplored and explored fog. The runtime compiled with Roslyn against Unity 6000.6.5f1 Windows Standalone references. The solo and two-seat OracleRunner traces matched AI-107a byte for byte, with state hashes `5b450a53e85bb951` and `0a3cfeb1265fc7e8`.

**Pending** The complete Unity editor fixture and the live 360-pixel portrait check for line fit, marker placement and touch pass-through await the coordinator. AI-480 was outside this branch.

**Next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and check for `PracticeGoalsFollowAppliedState=1`.
