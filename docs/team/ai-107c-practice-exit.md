# AI-107c Practice exit and Easy handoff

**Status** Implemented with fixture in `codex/ai-107b-goals`. Game Coder owns the card. Depends on AI-107a and AI-107b.

**Changes** Practice partials implement the completion screen, restart, leave, background pause and one-match Easy launch. The runtime exposes `StartPractice()` for AI-107d. Save previews are read-only and accepted replacements use solo save recovery.

**Evidence** Runtime compiled with .NET SDK 5.0.401 against Unity 6000.6.5f1 Windows Standalone references. `PracticeExitAndEasyHandoff` is registered. Validation is in progress.

**Next action** Compile and run the managed checks for practice exit, Easy and save recovery.
