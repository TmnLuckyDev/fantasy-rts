# AI-010: Prototype restart recovery on Windows

## Handoff

- **Owner:** Game Coder
- **Status:** Implemented; local checks pass
- **Dependencies:** AI-006 review finding
- **Files:** `tests/socket.test.ts`, this report

## Finding and change

The restart test harness used `child.kill('SIGTERM')`. On Windows, that call terminates the child instead of delivering a catchable signal to the server's `SIGTERM` handler. Since the server flushes its final checkpoint from that handler, the test could restart before the save was complete.

The harness now starts the same server entry point with a small inline wrapper and an IPC channel. On `stop`, the wrapper emits the server's in-process `SIGTERM` event and disconnects IPC. This runs the existing graceful shutdown and save path without changing production server, browser or Render behavior. The restart assertion verifies the saved host and guest seats, gold deduction and reserved training queue after restart.

## Evidence

Environment: Windows, Node v24.18.1.

- `node --disable-warning=ExperimentalWarning --test --test-name-pattern "on-disk restart restores both multiplayer seats" tests/socket.test.ts` — passed, 1/1.
- `node --disable-warning=ExperimentalWarning --test tests/socket.test.ts` — passed, 6/6.
- `npm test` — passed, 160/160.
- `npm run check` — passed (`tsc --noEmit`).

Windows behavior is verified locally. CI platform behavior remains to be recorded by the coordinator. No browser, Render or production server changes were made.

## Exact next action

Coordinator: link this report from the AI-010 backlog entry and checkpoint index, then record the scoped commit hash and CI evidence when available.

## Checkpoint 2026-12-23: the hanging CI run

- Status: fixed on branch `c/ai-010-green-ci`, not pushed; CI result on Linux pending.
- Cause: the IPC bridge added in `75725b8` (`tests/socket.test.ts`, `startServer`). The child's `message` listener keeps the IPC channel, and so the child, alive. The cleanup `processServer.kill()` is a forced kill on Windows but a catchable SIGTERM on Linux: the server shut down its listeners and then waited forever, so `npm test` never ended.
- Fix: unref the IPC channel; cleanup waits for the exit and fails the test (SIGKILL after 5 s) if the server does not stop. Added `--test-timeout=60000`, job and step `timeout-minutes`, a concurrency group and `paths-ignore` for `docs/**` and `unity/**`.
- Validation (Windows): with SIGTERM delivery emulated, the old helper passed 6/6 tests and never exited; the fixed helper exits in 5.5 s. `npm test` 160/160 on Node 24.18.1 and on Node 22.24.0; `npm run check` and `npm run build` pass. Chromium browser tests: `battle-qol.spec.ts` and `battle.spec.ts:91` failed locally while Unity was running; they passed in CI on the same Phaser sources (run 51320757479).
- Next action: review the workflow diff, push, and confirm that the `build` job finishes green.
