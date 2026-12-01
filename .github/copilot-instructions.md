# Ash & Iron team workflow

## Product direction

Ash & Iron is an existing browser RTS prototype planned for a Unity rewrite, with mobile gaming as the primary target. Aim for a more polished, readable and touch-first game while retaining the recognizable RTS loop: gather resources, build, recruit, explore and defeat the opposing faction. "Same-ish gameplay" does not require feature-for-feature parity. The current Phaser/TypeScript game is the reference implementation; do not describe the Unity rewrite as started until Unity project work exists.

Treat mobile performance, portrait ergonomics, safe areas, accessible touch targets, offline/connection behavior and real-device validation as first-class design constraints. Prefer a small playable vertical slice and explicit migration decisions over a broad speculative rewrite.

## Assignment tracking and checkpoints

- Follow `AGENTS.md` and `docs/team/README.md` for the shared `AI-NNN` backlog, assignment ownership and checkpoint workflow.
- The quota hook applies to supported local Codex sessions. In Copilot, checkpoint at milestones, on a client usage warning and before handoff or completion.

## Collaboration and quality

- Agents are on-demand roles, not continuously running workers. The user or Architect invokes them for bounded assignments; do not imply background work will continue unattended.
- Keep changes scoped to the assigned ID. The Reviewer reports findings and does not edit; the Playtester distinguishes automated/emulated checks from physical-device testing; Marketing uses only verified product claims.
- Do not start implementation tasks that depend on an unresolved architecture decision. Preserve working prototype behavior unless the assigned migration task explicitly changes it.
- Report uncertainty plainly. Never claim a test, device run, feature or migration step that was not actually verified.
