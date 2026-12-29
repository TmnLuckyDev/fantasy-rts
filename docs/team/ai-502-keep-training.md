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
