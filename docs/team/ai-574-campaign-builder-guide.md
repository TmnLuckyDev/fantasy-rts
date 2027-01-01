# AI-574 · Campaign builder guide

**Status** Complete for documentation. Owner Codex. Branch `codex/ai-574-campaign-builder-guide`, based on `ai-004-first-unity-match` at `1f8d208e`, which includes AI-590 and all eight live Human missions. Dependency AI-553 is in the integrated base.

**What was wrong or missing.** The system proposal predated saved talk scenes, cargo landings, prior choices, the current star rule, shared recovery and the top-row message slot. The mission reports also predate changes such as the ready ferry and framed finale. Their time samples measure scripted simulation, while the story targets call for human play. The guide identifies the live behavior by file and mission so builders can still use the earlier reports as historical evidence.

**What changed.** The [three-section builder guide](campaign-builder-guide.md) covers the files, all nine conditions and sixteen actions with examples, approved copy, mission-specific pitfalls and the measurement and handoff checklist. The card changes only documentation. Expected match hashes received no edits. **Hash movements due to this card: none.** No new paired hash trace was sampled. The headless fixtures exercised their existing save/reload equality checks.

**What was measured.** Windows, .NET SDK 5.0.401 Release, guarded MissionLab using the .NET JSON stand-in. Clean build in a scratch directory with zero warnings and errors. The pre-existing generated output collided with the initial redirected build, so the clean run used a copy of the tracked lab project pointed at the live worktree sources. `MISSION_OK` returned all 11 keys. The scripted good-player sample won 214/222, with Hard results of 10/12 in Mission 1, 11/12 in Mission 4 and 7/12 in Mission 6. Strict UTF-8 and link checks passed. `srcchecks.py 1f8d208e` reported no missing source literals. A Roslyn syntax scan found zero duplicate signatures across 37 runtime partials and 1,181 declarations.

**What Unity must still show.** Unity 6000.6.5f1 Editor fixture results and pinned hashes, plus portrait WebGL briefing and top-row paging at both text sizes, touch, fog, art, save/resume, retry and unlock. Headless results measure simulation time. First-time human play measures actual pace.

**Exact next action.** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 at the AI-574 commit and compares the pin lines with the latest live baseline.
