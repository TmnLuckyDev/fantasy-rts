# AI-566 — What a mission costs per tick

**Owner** Codex · **Status** In progress · **Base** `5417af39` (includes `int/batch7`)

Campaign triggers repeatedly scanned unit lists and allocated delegates for scripted enemy orders and trigger exclusions. Recovery could walk the entire map for finite deposits. Common simulation work also allocated snapshots and delegates. Mission 4's cold route work was the largest observed spike.

Mission checks now use a reused actor index refreshed once after production, with immediate updates for scripted spawns. Recovery counts finite stock from map tile totals and touched deposits. Shared tick code reuses snapshots, missiles and navigation fields, avoids short-lived search delegates, and reuses a combat approach distance field when its endpoints are open.

The preliminary Release .NET 5 sample had zero median bytes for all eight missions and both normal matches. The 108,009 skirmish trace rows matched `83a220c5` and the incoming branch. The final paired measurements and campaign fixtures are running. Unity 6000.6.5f1 and Android device profiling are pending with the coordinator.

**Next action** Collect the final paired benchmark rows and the `MISSION_OK` line from the running MissionLab command, then record them in this report.
