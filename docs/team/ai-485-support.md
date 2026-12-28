# AI-485: Druids and Necromancers march with the army

Branch `c/ai-485-support` (from int/heroes), commit 974e87cc. Interface only: no rule, number, state hash or online protocol change.

**Now.** ARMY, its count, the army shortcut, box select, adding to a saved group and the selection panel count Druids and Necromancers. Workers and scouts are as before. "No ... yet" shows only with no army at all. Move, Retreat, Stop and Attack Move already took them (a plain Move on Attack Move). Changed:
- ATTACK: they are sent by an ordinary Move to 3 cells short of the target, on the fighters' side. A refused attack is still told.
- A lone one on ATTACK MOVE walks instead of being refused. Alone on ATTACK it is still refused. With workers in the selection, the workers still attack.
- Rally Here: Druids already followed. The rules give the Dark Sanctum no rally, so each new Necromancer gets one Move to the army rally (same saved `seen` list).

Fighters only, unchanged: fight motion and crowd scale, attack alerts, rules (auto-acquire, defenders).

**Healing and raising.** Unchanged. For the player they are not automatic today: only the computer casts by itself; the player uses the MEND / RAISE button, which now appears after one tap on ARMY.

**Evidence.** `support_march=1` (Elf and Undead, every order) with army_rally, army_select, recruit_sheet, army_groups and the HUD methods, run together with quick.sh. No Web build and no pictures; whole fixture not run.

**Weak.** The walk on ATTACK is to a fixed cell: they do not follow a moving target, wait for slow fighters or avoid enemy shooters. Loading a save from before this change with the army rally on sends standing Necromancers there once.

**Next.** Merge and run the full fixture once on the merged tree.
