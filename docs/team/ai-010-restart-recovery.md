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
