# AI-470 part 2: an online match says when something is wrong

**Status** Code, fixtures, Web build and pictures done. No live room has been run (no online setting here). Branch c/ai-470-connection from a5f45e81. Commits 574c100e and faaea659, plus this report.

## What the player sees

| Situation | Now |
| --- | --- |
| No new confirmed tick for 2 s (8 s before the first) | Banner "Waiting for the connection..." under the minimap. Gone with the next tick. |
| Still stopped 4 s later | Second line "Open MENU to leave." The menu offers RESUME and LEAVE MATCH (one tap) instead of SURRENDER. |
| LEAVE MATCH | NO RESULT, "You left the match. It has no result.", BACK TO MENU. The other player gets the usual "opponent left" victory. |
| Checksum mismatch | NO RESULT, "The two games no longer match. This match has no result.", BACK TO MENU, no rematch. The room is marked (property `desync`), so the other client ends the same way. |
| Peer gone or nothing started within 20 s of both READY | "Room unavailable" with "The other player left before the match started." or "The match did not start. Please try again.", CANCEL back to Play Online. No winner. |
| Old room of a rematch does not close within 20 s | "Could not start the rematch" with BACK TO MENU. |

Neither side now enters an online match alone: the guest writes its seat, the host then writes `on` and enters, the guest enters when it sees `on`. This also applies to rematches.

**Room version should be bumped** (not done here). A client from before this change does not write the seat or `on`, so it and a new client cannot start a match, and an old guest left alone on the field could be given a victory.

## Checked

- Full `RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `online_trouble=1`; 1046 pin lines, identical to `.tmp/pins-current.txt`.
- `online_trouble` (fake clock, stub room): banner rules, menu and LEAVE, solo has none, mismatch on both seats, shutdown limit on the real driver, start limit rule and failed lobby, layout at 320x568, 360x640, 412x915.
- One release Web build of faaea659 (`AI018_WEBGL_BUILD_SUCCEEDED bytes=19187432`). SHA-256: `Web.wasm.unityweb` 8a645f935f843f328b50200dfb725be4b03bbb0a0ffe341d6fb457fcd0d27559, `Web.data.unityweb` 8e758c262ee9e5828f776f04d7d2b80f785aa3588edad3694edd8bff72e9d82d.
- Pictures from that build through the local showcase `?backend=quantum&olshow=stall|mismatch`, in `.tmp-lab/ai470/shots/` (script `.tmp-lab/ai470/shots.mjs`), no console errors.

## Not checked

Anything with two seats: that verified ticks stop and resume as assumed, the new start handshake, the room properties, the checksum callback, the 20 s limits against the real SDK.

## Weak points

- A normal result reached before the checksum report arrives (checked every 60 ticks) stands.
- If the client that detects a mismatch is offline, the mark does not reach the room and the other player can still be given a victory.
- The mismatch result still shows the match numbers, which are this client's own.
- A shutdown that never returns is abandoned, not cancelled.

## Two-browser steps (coordinator)

Build with the real online settings (SessionConfig UpdateFPS 20). A hosts, B joins, both on the same build.

1. **Normal start.** Both READY. Both reach the field; no banner for 60 s. End by surrender, press REMATCH on both: the rematch starts.
2. **Short and long cut on B.** Playwright's `context.setOffline` may leave an open WebSocket working. If the game keeps running while offline, hold the socket instead, set up before `goto`:
   ```js
   let held = false; const queue = [];
   await pageB.routeWebSocket(/./, ws => { const s = ws.connectToServer(); const pass = f => held ? queue.push(f) : f();
     ws.onMessage(m => pass(() => s.send(m))); s.onMessage(m => pass(() => ws.send(m))); });
   // cut: held = true; wait; held = false; queue.splice(0).forEach(f => f());
   ```
   5 s: B shows the banner after about 2 s and it goes when the cut ends; A shows nothing. 30 s: B also gets "Open MENU to leave.", then either LEAVE MATCH works or NO RESULT "Connection lost" appears by itself; A gets "Your opponent left".
3. **Peer leaves during the start.** Both READY, close B at once. A must show the left-before-start sentence, not the field and not VICTORY. Repeat closing A: B likewise.
4. **Start that never finishes.** Hold B's socket just before the second READY. After 20 s A shows "The match did not start." or the left sentence.
5. **Mismatch.** Development build (environment `ASH_DEV_BUILD=1` for `FirstMatchWebBuild.BuildWeb`), B opened with `?fakemismatch=1`. About 10 s into the match both show the mismatch result. B presses BACK TO MENU: A's screen does not turn into a victory. A release build ignores the switch.

**Next action** Coordinator: decide the room version bump, then run steps 1 to 5.
