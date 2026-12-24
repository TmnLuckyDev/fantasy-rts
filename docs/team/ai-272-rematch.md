# AI-272 online rematch

**Status: implementation committed, awaiting coordinator verification.** Owner Codex on `codex/ai-272-rematch`, based on `6ca50b2f`. Depends on the AI-270 room lifecycle and AI-429 statistics projection. The original interface, result layout and scenarios are in `d5b21e50`. The follow-up implements the coordinator's hidden-room decision.

## Result states

| State | Result screen | Event and transition |
| --- | --- | --- |
| Unavailable | Back to menu | The verified match result enables voting when both players are still connected. |
| Ready | Rematch, Back to menu | A local vote yields Waiting. A peer vote yields Requested. |
| Waiting | Waiting for your opponent, Cancel, Back to menu | Cancel clears the local vote when its update is accepted. |
| Requested | Your opponent wants a rematch, Rematch, Back to menu | The peer can cancel. A local vote supplies the second vote. |
| Starting | Starting rematch, Back to menu | Old seat 0 commits one match ID and seed. Both clients consume the accepted commit once. An observed commit takes precedence over departure or disconnect from the old room. |
| Opponent left | Your opponent left, Back to menu | A departure before commit ends voting. |
| Connection lost | Connection lost, Back to menu | A lost local connection before commit ends voting. |
| Failed | Could not start the rematch, Back to menu | The old result stays visible if the handoff or new session fails. |

Voting has no time limit. Waiting ends when a cancellation is accepted, either player leaves, the local connection is lost, or the start is committed. A vote lasts only for its finished match. The room property starts at revision zero. Photon compares the previous encoded snapshot on each write, and the next update retries a failed write from the latest snapshot. The match seat grants commit authority, regardless of Photon master-client changes.

## Room and presentation

The old runner, driver subscriptions and client shut down before the new client connects. The match ID names a hidden room in a namespace separate from player codes. Old seat 1 hosts, old seat 0 joins, and both are ready automatically. The guest retries while the hidden room is missing. Both sides allow roughly 20 seconds to find their peer and a separate 20-second budget once paired to resolve the session. The host sets `go` after verifying seat 0 and waits for the guest's seat 1 confirmation before exposing gameplay. A slot mismatch fails the launch.

The new setup swaps Race0 and Race1 and copies the map, starting resources and population cap. Each player keeps their race and inherits the other corner and its colour. The normal opening room keeps the existing `RuntimeConfig` default seed. The new room uses the positive seed from the commit on both clients. The world setup has no explicit fixed RNG seed of its own.

The runtime adopts a fresh view and shadow state, rebuilds world presentation, clears selection and feedback through the normal start path, and centres the camera on the new seat's Hall. The old statistics table stays above the result controls whenever the safe area has room. Offline uses its existing layout.

## Evidence and expected pins

- Windows .NET SDK 5.0.401 compiled the shared view, oracle rules, runtime and rematch fixture against Unity 6000.6.5f1 managed references. The targeted fixture printed `rematch=1`. It covers both vote orders, cancellation, authority, duplicate commits, wire format, 5,040 event orders, commit followed by departure or disconnect, room naming, swapped setup and 48 px control geometry.
- Both Quantum driver files and `RoomMatchView` compiled with the desktop and `UNITY_WEBGL` defines against Unity managed references and local Photon/Quantum API stubs. The worktree lacks the actual SDK assemblies and generated simulation, so this check establishes C# compatibility with the modeled API only. The real Quantum view and platform build need the Unity gate.
- `node --check unity/scripts/two-clients-rematch.mjs` passed. The script runs `rematch`, `cancel`, `leave`, `both` and `twice`. It compares seats, races, maps, start corners, colours, match identity, seed, verified result ticks and per-round checksums, and checks for extra launches. The browser and live scripts were not run.
- Expect `rematch=1` on `AI004_OPENING_FIXTURES_SUCCEEDED` and existing offline and simulation pins to match the branch baseline. Look for `AI272_RESULT_UI`, one `AI272_MATCH` per client per round, and the round field on `AI253A_CHECKSUM`. `AI270_OUTCOME` now logs the verified result tick when the simulation decides the result.
- Full Unity fixture pins, SDK-backed driver compilation, WebGL build, on-device rendering and real two-client matches remain unverified. Quota data was unavailable.

## Exact next action

Coordinator: run the Unity 6000.6.5f1 `RunOpeningEconomy` fixture on this branch and compare its pins to the recorded baseline. Then build WebGL and run `node unity/scripts/two-clients-rematch.mjs <build-url>` with no scenario argument to exercise all five scenarios.
