# AI-272 online rematch

## Checkpoint

Status **Blocked on the room lifecycle decision**. Owner Codex, branch `codex/ai-272-rematch`, base `6ca50b2f`. Depends on the AI-270 room lifecycle and AI-429 statistics projection. The vote model, result controls, runtime handoff, fixture and coordinator scenario are on the branch. QuantumMatchDriver still uses the original room lifecycle, so the controls cannot offer a live rematch yet.

Photon Quantum 3 supports soft resets inside the original room with the same running session. To fully shut down the old session, Photon directs both players to a new underlying room. That transition can preserve the pairing without requiring either player to enter a code. The coordinator needs to choose which lifecycle to use. [Photon Quantum 3 FAQ](https://doc.photonengine.com/quantum/v3/getting-started/faq#can-i-reuse-the-photon-room-for-new-quantum-sessions-with-the-same-clients)

The branch adopts the AI-429 result-table placement locally. On both target portraits the online table fits above the controls. The layout drops the table when the entire control area would run past the safe area. The offline result follows its original layout.

## State table

| State | Result screen | Event and transition |
| --- | --- | --- |
| Unavailable | Back to menu | The transport enables voting only after the current match ends. |
| Ready | Rematch, Back to menu | A local request yields Waiting. A peer request yields Requested. |
| Waiting | Waiting for your opponent, Cancel, Back to menu | Cancel clears the local vote. The authority may commit once both votes are present. |
| Requested | Your opponent wants a rematch, Rematch, Back to menu | The other player can cancel. A local request supplies the second vote. |
| Starting | Starting rematch, Back to menu | The previous seat 0 commits one match ID and seed. The shared revision orders this against a cancel. The transport must consume that accepted commit once. |
| Opponent left | Your opponent left, Back to menu | Departure ends voting with that opponent. |
| Connection lost | Connection lost, Back to menu | Loss ends voting for the local match. |
| Failed | Could not start the rematch, Back to menu | The transport can report a failed launch after a commit. |

There is no timer in the voting state machine. Waiting ends when the player cancels, either player leaves, the local connection is lost, or the authority commits the start. The next match gets its own vote state. Photon master-client changes confer no authority.

## Evidence and pins

- The Windows .NET SDK 5.0.401 managed harness compiled the shared view, oracle rules, runtime and new fixture against the Unity 6000.6.5f1 managed references. The fixture reported `rematch=1` after testing both vote orders, cancellation, departure and disconnect, authority, duplicate commits, wire round trip, 5,040 full event orders and 48 px control geometry at 360×640 and 412×915.
- `node --check unity/scripts/two-clients-rematch.mjs` passed. The coordinator script has `rematch`, `cancel`, `leave`, `both` and `twice` scenarios. It expects matched IDs, seeds, verified result ticks and per-round checksums, preserved races and maps, and swapped corners, colours and seats. It was not run.
- Expect `rematch=1` appended to `AI004_OPENING_FIXTURES_SUCCEEDED`. Existing offline and gameplay pins are expected to match the branch baseline. The new live probes are `AI272_RESULT_UI`, `AI272_MATCH`, and a round field on `AI253A_CHECKSUM` once the driver is connected.
- The Quantum driver and generated simulation were outside the managed harness. The full Unity Editor pin comparison, WebGL build, on-device rendering and real two-client matches remain unverified. Unity and browsers were not started. Quota data was unavailable.

## Exact next action

After the coordinator chooses the room lifecycle, implement it behind `IRematchSession` in `unity/Assets/QuantumSim/Driver/QuantumMatchDriver.cs`.
