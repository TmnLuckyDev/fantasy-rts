# AI-502: keep training (2026-12-29)

Branch `c/ai-502-keep-training` (on int/batch4 53ad4210).

## What the player gets
The picture at the left of a RECRUIT row is a 48 px switch: AUTO (off) or ON. The name then says "· AUTO", and the panel of a building that trains it says "AUTO: Footman".

## Rules (the choices)
- One choice per soldier type and seat, not per building. Every finished building that can train it takes part.
- A building starts one when its queue is empty and pays then, like a normal order. Manual orders (+1, +5) always go first.
- Two soldiers switched on take turns, in the order they were switched on.
- Missing population or wood: that soldier is passed over, quietly. Missing only gold: it is saved for; nobody behind it spends gold. This also settles two buildings wanting the same gold.
- Off: the switch; cancelling an order of that soldier (else it would restart at once); the last finished building that trains it is lost. A rematch or new match starts empty; a saved or rejoined match keeps it.
- Heroes never. Workers yes; they stay idle (a rally on a resource still works as before). The computer does not use it; practice does not show it.

## Why the switch is not a third button
A phone screen is 420 units wide. A third 48 px button beside +1 and +5 would leave the words about 137 units (about 104 px) at 320; in the picture's place they keep about 189 (about 144 px). A tap on the picture used to train one; it now switches (the rest of the row and +1 still train).

## Money and seats
- A kept order is an ordinary Train order: the price paid and the refund on cancel come from the same table row, and cancelling switches that soldier off before the next step.
- The seat of a command is the sender's player slot; the order carries only the soldier and on/off, so a guest cannot switch anything for the other seat.

## Files
New: `Simulation/FirstMatchKeepTraining.cs`, `Runtime/FirstMatchRuntime.KeepTraining.cs`, `QuantumSim/Simulation/World/WorldKeep.cs`, `Editor/FirstMatchFixtureVerifier.KeepTraining.cs`, `QuantumSim/Parity/p1-keep-training.replay` and its generator. Small calls in the state, hash, step, command, cancel, view and HUD files. `World.qtn` has a new global (`WKeep`), so a merged tree needs `bootstrap.ps1 -ForceCodegen`. Room version `ai502-1`.

## Checks (2026-12-29)
- Fixtures with quick.sh (not the whole fixture): `unit_lines recruit_sheet unit_names training_ux map_messages recruit_order easy_default match_menu result_best keep_training`, all 1; `keep_training` again after the last change.
- `unit_lines` changed: room for the words is now asked at the normal text size. At 320 px with large text the longest line (24 letters) draws about one point smaller.
- World parity: `WORLD_PARITY_OK scripts=81`, `p1-keep-training` 0 differences.
- State hash: the list enters `MatchHash` only when it is not empty. The Quantum frame checksum changes with the new global.
- Pictures (Web build of d8b01be6, headless Chromium, real touch): `.tmp-lab/ai502/shots/` at 320x568, 360x640, 412x915 and 320 large text. A tap switches on, a Footman starts and is paid, a second tap switches off.

## Not verified and weak
- Not verified: online play, coming back into a match, rematch (rules and view code only), a real phone, the whole fixture and pins.
- The panel line of a damaged building was fixed after the Web build: compiled, not seen in a picture. No picture shows a Barracks panel; the line is seen on the Town Hall.
- Saving for gold can stall the others: a dear soldier in turn keeps a cheap one (also a Peasant) waiting until the gold is there or it is switched off.
- The "AUTO" word is the only explanation of the switch; a new player may tap the picture expecting one soldier.
- The row's "AUTO" looks dim on a greyed row.

Next: join, regenerate the Quantum files, run the whole fixture, goldens and the online match.
