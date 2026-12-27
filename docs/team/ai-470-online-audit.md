# AI-470 Online failure audit

**Status** Audit complete by reading. Owner Codex. Branch codex/round-20261227c, baseline 2d401306. Opening start depends on AI-467's loading gate. SDK timing, Unity compilation, WebGL and two-client behavior are unverified.

The host selects the map and both races in setup, then shares a five-character code. The guest inherits the assigned race. Each client's saved hero choice for its assigned race is resolved on entry and sent before READY. The room has no race or hero picker. Both ready flags start the host first. Once seated, the host signals the guest to start. Each client sees its own seat as “mine”. Results show HQ loss or surrender, and both stay connected for rematch voting. [Flow 61–112][flow] · [Hero 19–29][hero] · [Driver 211–345][driver] · [Room view 19–36][view] · [Result 55–71][result]

| Case | What each player sees | Stuck? | File and line | Fix |
| --- | --- | --- | --- | --- |
| Checksum mismatch | A client receiving the callback gets no on-screen desync message. B has no dedicated desync UI either. A plugin disconnect takes the ordinary loss path. | Possible. Play can appear to continue or stall without a trustworthy shared result. | [Driver 157–163][checksum] | **M** End an invalid match explicitly for both players and give them a clear exit. |
| Peer leaves during opening start | A taps CANCEL and returns to Play Online. B can return to waiting before starting. Once starting, B can stay on “Both ready. Starting the match…” until the SDK returns or fails. The host can reach the field alone and get victory when the departure is detected. | Yes, the opening room has no game-level seat deadline. CANCEL stays available. | [Driver 274–345][lobby], [Online screen 83][screen] | **M, AI-467 dependency** Coordinate departure handling and a deadline with the loading gate so both can get back to a lobby safely. |
| Page reload | A gets a fresh menu and cannot resume the old seat. B sees play until departure is detected, then VICTORY for unresolved play. B's own connection loss can yield NO RESULT. | Old seat is unrecoverable through the UI. | [Runtime 1130–1132][save], [Driver 216, 282–285][driver], [Room view 26–36][view] | **L** Keep the seat for a timed rejoin so a refresh can recover the match. |
| Background browser tab, 5 min | A may return to the prior screen until updates resume, to ongoing play or to NO RESULT after disconnection. B can keep playing or see VICTORY after detected departure. A captured result stays. | Possible apparent freeze. The code defines no five-minute outcome. | [Driver 124, 282–285][driver], [Online runtime 94–103][latch] | **L**, same rejoin work. Show whether the seat is recoverable. |
| Phone call or screen lock | A loses input during interruption. Focus loss clears gestures when delivered. A may resume if transport survives or see NO RESULT on detected loss. B can keep playing or see VICTORY after detected departure. | Same recovery gap. OS timing varies. | [Runtime 288, 1130–1132, 1163][focus], [Room view 26–36][view] | **L**, same rejoin work. Explain the current state on return from OS suspension. |
| Short network loss | Neither player gets an in-match reconnect banner. Play can resume if transport survives. If A disconnects, A gets NO RESULT for unresolved play and B can get VICTORY once the room count drops. | Can look stalled while still connected. Detected loss is terminal locally. | [Driver 163, 277–285][driver], [Room view 26–36][view] | **M** Show connection trouble and bounded recovery status. A true rejoin shares the **L** work above. |
| Very slow device | A may update late or see a stale field. B can reach the field first at opening start. During play both see ordinary HUDs with no slow-peer message. Disconnects take the loss paths. | Possible apparent stall. Opening start has no seat deadline. | [Driver 328–358][seat], [Quantum runtime 93–101][session] | **M** Show progress at startup and when ticks stall so both know when to wait or leave. |
| Background browser tab, 10 sec | A may return to ongoing play, a temporarily stale field or a loss screen. B stays in live play while A stays connected and can get VICTORY if A is removed. | No automatic pause or status at ten seconds. Browser and transport timing vary. | [Driver 124, 282–285][driver], [Quantum runtime 93–101][session] | **M**, same connection and stalled-tick feedback. |
| Peer leaves during play | A closing the page or app sees no result screen there. B sees VICTORY and “Your opponent left” after fewer than two players for about one second of updates, unless B loses connection or already has a result. In-game SURRENDER gives A DEFEAT and B VICTORY when the result arrives. | No once detected. Departure timing depends on transport. | [Driver 279–285][lobby], [Room view 26–36][view], [Online runtime 55–63][surrender] | **M** Align disconnect outcomes as part of recovery. |
| Both press REMATCH | A and B may briefly see waiting or an invitation. Competing votes retry against the accepted revision. Old seat 0 commits one match. Both see “Starting rematch…”, then swap sides or see failure. | BACK TO MENU stays. New-room peer wait and seating each get about 20 seconds. Old-room shutdown has no app deadline. | [Rematch driver 73–185][rematch], [Shared round 28–50][round], [Flow 557–577][controls] | **M** Bound old-room shutdown so failure reaches the result screen. |
| One votes REMATCH and leaves | A sees “Waiting for your opponent” and can cancel or go back to menu. B can see the invitation briefly, then “Your opponent left”. One accepted vote cannot launch. | No after departure is observed. An already committed two-vote launch follows the startup path above. | [Rematch driver 36–45, 116–152][rematch], [Shared round 30–50][round] | Existing menu exit and vote rules cover this case. |
| Peer leaves on end screen | A returns to setup with BACK TO MENU. B keeps the result, sees “Your opponent left” and loses the rematch offer. | No. B also has BACK TO MENU. | [Quantum runtime 78–89][leave], [Shared round 30–38][round] | Existing exit covers this case. |
| Peer leaves in lobby | A returns to Play Online on CANCEL. If A was the guest, B hosts alone again and READY resets. If A hosted, B is told the host left and can cancel for a new code. | Guest's old room cannot start through the normal flow. CANCEL works. | [Driver 288–292][waiting], [Online screen 75–84][screen] | **S, fixed** Explain the host's departure. |
| Different game version | B joining a reachable room with a different setup version sees the version error and EDIT CODE. A may see a brief join but the rejected seat is released. Builds that cannot see the same rooms take the missing-code path. | No after rejection. A can still accept a compatible guest. | [Shared setup 36–51][setup], [Driver 224–239][reject], [Flow 165–173][edit] | **S, fixed** Release the rejected seat and offer code editing. |
| Full room | B sees “That room is full” or “That room is closed” once play starts, depending on the reply. A and the seated guest continue unaffected. | No. B can edit the code. | [Driver 148–152, 301–302][driver], [Flow 165–173][edit] | **S, fixed** Return directly to the entered code. |
| Wrong or expired code | An incomplete code cannot submit. B with a valid-looking missing code sees “No room with that code”. The intended A sees no join. | No. B can edit or retry. | [Flow 75–79, 143–153][join], [Driver 148–152][errors] | **S, fixed** Keep the typed code available for correction. |

Fix commits **3bbe6428**, **a967a2d1** and **f606cca5**. Static checks covered all 16 cases, 24 source links and Git whitespace. **Next action** Coordinator runs the Unity RunOpeningEconomy fixture on this branch and checks the online_lobby and rematch pins.

[flow]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.Online.cs#L61
[hero]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.Hero.cs#L19
[driver]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs
[view]: ../../unity/Assets/QuantumSim/Driver/RoomMatchView.cs#L19
[result]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchResultScreen.cs#L55
[checksum]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L157
[lobby]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L274
[screen]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchOnlineScreen.cs#L75
[edit]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.Online.cs#L165
[save]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L1130
[latch]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.OnlineMenu.cs#L94
[focus]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs#L288
[seat]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L328
[session]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.Quantum.cs#L93
[surrender]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.OnlineMenu.cs#L55
[rematch]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.Rematch.cs#L36
[round]: ../../unity/Shared/MatchView/RematchRound.cs#L28
[controls]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.cs#L557
[leave]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.Quantum.cs#L78
[waiting]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L288
[setup]: ../../unity/Shared/MatchView/MatchRoom.cs#L36
[reject]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L224
[join]: ../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.Online.cs#L75
[errors]: ../../unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs#L148
