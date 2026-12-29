# AI-490 · Private rooms from creation

**Status** Implemented and checked with .NET. Unity and live Photon gates are pending. **Owner** Codex (Game Coder). **Branch** `codex/ai-490-private-rooms` from local `int/heroes2` at `bcffc05c`. **Implementation** `d5bc90c7`. Depends on the AI-470 online flow and the AI-482 room options.

AI-482 sends opening rooms and rematches through `QuantumMatchDriver.RoomOptionsFor`. Its `IsVisible = !rematch` made round 0 visible. Both connection paths now send `IsVisible = false` in the creation options. `IsOpen = true` still allows a guest to join the named room by code. The rematch name and options specific to rematches, the room version handshake (`ai301i-1`), and rejoin behavior stay as before. Rooms start with `PlayerTtl = 0`, the host raises it to 60 s at match start, and `EmptyRoomTtl` keeps its default of 0.

**Evidence** On Windows with .NET SDK 5.0.401, `dotnet build unity/QuantumSim/Tools/OracleRunner/OracleRunner.csproj -v quiet` passed with zero warnings and errors. A temporary .NET harness compiled and ran the new source fixture and printed `private_rooms=1`. The fixture checks that the opening and rematch connection calls receive options with visibility off and is called by `RunOpeningEconomy`. The fixture GUID is 32 hexadecimal characters and occurs once among workspace metadata. Unity target is WebGL on Unity 6000.6.5f1. Editor compilation, the full fixture and pins, and live Photon behavior are pending.

## Two-browser gate

`<…>` denotes a value supplied by the game. Compare the room code across both consoles. The `visible` field comes from the joined Photon room.

1. In a fresh browser session, A hosts its first room. Before B enters the code, A must log `AI253A_ROOM joined code=<CODE> host=1 players=1 region=<REGION> map=<MAP> races=<RACES> round=0 visible=0`. B enters that code and must log the same pattern with `host=0 players=2` and `round=0 visible=0`. Both press READY and reach the field.
2. Surrender, then press REMATCH on both. Both consoles must show `AI253A_ROOM joined` ending in `round=1 visible=0`, one with `host=1` and one with `host=0`. Both must reach the rematch field.
3. Check reload once in the opening match before surrender and once in the rematch. Wait until ticks are advancing and the rejoin record has had time to save. Reload B, select REJOIN MATCH within 60 s, and require `AI481_REJOINED slot=<SLOT> tick=<TICK>` on B and advancing play on both. If testing with a guest build carrying a different room setup version, joining A by code must display “This room was made by a different version of the game.”

**Next action** Coordinator runs the WebGL two-browser gate above and captures A's `round=0 visible=0` line before B joins.
