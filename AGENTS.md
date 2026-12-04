# Ash & Iron

Ash & Iron is a mobile-first Unity rewrite of the playable Phaser RTS in this repository. Preserve its gather, build, recruit, explore, command and defeat-HQ loop. Use the existing game and its tests as the behavior reference. Favor readable art, touch-first interaction and a small playable slice.

Use Warcraft III as a readability reference for painted materials and expressive silhouettes. Create original Ash & Iron assets, UI, characters, maps and audio. Preserve Phaser and Render. Keep purchases independent of competitive power, progression, visibility and matchmaking, and keep gameplay free of ad breaks.

## Assignments

- Start with [the team workflow](docs/team/README.md), [the backlog](docs/team/backlog.md) and [the checkpoint index](docs/team/checkpoint.md). Use the existing `AI-NNN` assignment ID or allocate the next unused one. Record the owner, dependencies and acceptance evidence.
- The Architect sequences work. The RTS Gameplay Expert and Art Director set and verify their gates with the Architect and Playtester. The Coder implements scoped changes. The Playtester records reproducible evidence, the Reviewer verifies findings and Marketing prepares evidence-based briefs.
- Use the Ash & Iron Expert to establish how the existing Phaser game works, the Mobile UI Expert to improve portrait HUD and touch interactions, and the Warcraft III Expert for visual and tactical readability references.
- Delegate by assignment ID. The coordinator updates the shared backlog and checkpoint index. Each assignment owner writes its own task report or handoff. Preserve other agents' work in the shared checkout.
- Use the model and reasoning settings in each role profile. Match the Architect's effort to the complexity of the decision.
- Resume from the assignment ID, its latest checkpoint and the relevant files. Give agents a short task brief with fresh context, use focused reads and bounded tool output, and return a compact handoff with evidence and the exact next action.
- Use `npm ci`, `npm run check`, `npm test` and focused Playwright tests for the existing prototype as applicable. Record the editor version, build target and test environment for Unity work.

## Checkpoints

- Checkpoint after a meaningful milestone, when handing off and before finishing. Record the assignment ID, status, files and decisions, checks and results, remaining work and one exact next action.
- Check local Codex quota with `node scripts/codex-team-usage.mjs` before dispatching a wave and at milestones during longer work. The local project hook also checks while supported Codex sessions run. At 90% used in a reported quota window, or when the client reports low usage, stop starting assignments and ask every active role to checkpoint and wrap up. Keep unfinished assignments In Progress or Blocked with the reason recorded.
- Keep checkpoints current even when quota data is unavailable. Resume by reading the latest checkpoint, checking the worktree and continuing the recorded next action under the same ID.
