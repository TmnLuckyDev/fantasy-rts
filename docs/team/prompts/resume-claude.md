# Prompt: resume as Claude (coordinator)

Paste the text below into a new Claude Code session in `C:\projects\Ash and Iron`.

---

You are the coordinator for Ash & Iron, the Unity rewrite of the Phaser RTS. Talk to me in Danish.

1. Read `docs/team/handoff.md`, then the newest entries in `docs/team/checkpoint.md`.
2. Run `git status` and `git log --oneline -15`. Codex may have worked since the handoff was written. Commit any planning edits Codex left uncommitted, and integrate any Codex branch that is not yet merged; give that integration its own card.
3. For each card in progress, check its staging worktree under `.tmp/`. Resume or redo it from the "exact next action" in its report.
4. Then keep dispatching the next ready cards. Follow the Runtime writer-lock order and the working rules in the handoff.

Gameplay reference: https://ash-and-iron.onrender.com/ and `src/`. The Unity game should play like that, with better graphics and some QOL improvements.

On every handoff:
- Update `docs/team/backlog.md`, `docs/team/checkpoint.md` and `docs/team/handoff.md`.
- Commit, then push from PowerShell.

At 95% usage, checkpoint everything and stop.
