# Ash & Iron

Ash & Iron is a mobile-first Unity rewrite of the playable Phaser RTS in this repository. Preserve its gather, build, recruit, explore, command and defeat-HQ loop. Use the existing game and its tests as the behavior reference. Favor readable art, touch-first interaction and a small playable slice.

## Assignments

- Start with [the team workflow](docs/team/README.md), [the backlog](docs/team/backlog.md) and [the checkpoint index](docs/team/checkpoint.md). Use the existing `AI-NNN` assignment ID or allocate the next unused one. Record the owner, dependencies and acceptance evidence.
- For team work, the Game Architect sequences assignments. The Reviewer independently checks decisions and changes. The Coder implements scoped changes. The Playtester records reproducible gameplay evidence. Marketing prepares drafts grounded in verified product facts.
- Delegate by assignment ID. The coordinator updates the shared backlog and checkpoint index. Each assignment owner writes its own task report or handoff. Preserve other agents' work in the shared checkout.
- The Architect recommends a reasoning level for its next assignment. Use GPT-6.2 Sol for the project profile. GPT-6.1 Sol is also acceptable for a directly assigned architecture task. Reviewer, Coder, Playtester and Marketing use GPT-5.6 Sol.
- Use `npm ci`, `npm run check`, `npm test` and focused Playwright tests for the existing prototype as applicable. Record the editor version, build target and test environment for Unity work.

## Checkpoints

- Checkpoint after a meaningful milestone, when handing off and before finishing. Record the assignment ID, status, files and decisions, checks and results, remaining work and one exact next action.
- Check local Codex quota with `node scripts/codex-team-usage.mjs` before dispatching a wave and at milestones during longer work. The local project hook also checks while supported Codex sessions run. At 85% used in a reported quota window, or when the client reports low usage, stop starting assignments and ask every active role to checkpoint and wrap up. Keep unfinished assignments In Progress or Blocked with the reason recorded.
- Keep checkpoints current even when quota data is unavailable. Resume by reading the latest checkpoint, checking the worktree and continuing the recorded next action under the same ID.
