# AI-320: worker combat and auto-attack

Request (user, 2026-12-22): workers can attack and be attacked at lower damage, and units fight on their own when an enemy comes close or hits them.

## Sim changed
`unity/Assets/AshAndIron/Simulation/` (`FirstMatchSimulation`, the one `FirstMatchSimulation.Step` the player and the computer both run; the Quantum oracle compares against it). The Quantum port is not edited (Codex owns it); see the follow-up below.

## Rules
- Worker stats (Peasant, Peon, Delver, Grove Tender, Thrall): damage 5 (a third of the Footman 15), melee range 24 (the Footman's, reach 1 cell), the 12-tick strike cooldown, normal HP 55, armor 0. Phaser has 0 damage; this is deviation D-320-01. Research bonuses apply as for any unit; the floor stays 1.
- Explicit Attack order: accepted for workers (units and structures). A worker's cooldown lives in `queued` because `cooldown` belongs to Gather and Repair.
- Acquire: an Idle combat unit takes the nearest visible enemy unit within AcquireCells = min(7, ReachCells + 2): melee and Pikeman 4, Archer 6, Crossbowman and Siege 7. Combat units rank before workers and Scouts, then nearest, then lower id. Checked every 4 ticks by (tick + id), so the reaction is at most 0.2 s. Ships only fight ships.
- Chase and leash: the unit fights as an Attack order (overlay; its order stays Idle). It gives up beyond 8 cells from where it stood, when the target dies or leaves sight, or 160 ticks after acquiring (60 after the last time in reach). It then walks home on a plain Move.
- Guard (the computer's hold marker) never acquires; it strikes what is in reach, as before.
- Retaliation: Idle units answer a hit through the existing Defend (CallDefenders, leash 11, 80 ticks). A unit on Move, Attack, Advance, Raid or Stop keeps its order: a plain Move is a force move. Workers answer only a hit on themselves: while Gather, Idle or Guard, with or without cargo, the worker fights its attacker within 4 cells of where it was hit for at most 100 ticks (refreshed by each hit), then its own order resumes with its cargo. Adjacent attackers get the same-tick counter strike as before, with the worker's own damage (the flat +4 stays for Scouts).
- Workers never acquire. Buildings and towers are unchanged.
- State: `MatchUnit.fightTarget/fightHome/fightUntil` (saved; zero on old saves; hashed only when non-zero).

## Fixture changes
Pin diff against the AI-317 baseline (587 pins, saved at `.tmp/pins-base-ai320.txt`) to `docs/team/ai-320-pins-new.txt` (597 pins): 49 lines changed, 6 new AI320_ lines, 4 AI138_ACCEPTED lines. Reasons:
- AI036/AI027/AI083/AI093/AI117B passive Defeat 5742 -> 6799, hq_attacked 3954 -> 5903: the starting Footmen now acquire the raiders instead of waiting.
- AI094 EASY/HARD (both computer races): same cause (7703/8599 and 2849/3745).
- AI127A_HARD_ORC_WORKER raiders_adjacent 3 -> 1; AI117B_RAID hall hits a few ticks earlier or later; AI143/AI135/AI187/AI211/AI161F/AI221/AI222/AI217: fights now resolve differently from the first contact.
- AI220_TABLES(_LEGACY) hash: the worker damage and range cells (`rules-export.json` regenerated).
- AI138_ACCEPTED x4: the balance guard lists the worker deviation.
- Old fixtures rewritten for the new rule: Archer idle at 8 cells instead of 5; Move arrival check stops on arrival; diagonal Grunt now closes in; Peasant attack on a structure accepted; worker counter strike 2 (5 - 3); Archer-harass Barracks hp 540 and 4 arrows; reach-table worker rows follow the rule; races table and Phaser table corrections for worker damage/range; four races_default_identity hashes; passive Orc cap 9000.
New keys: worker_damage, auto_acquire_radius, auto_leash_return, auto_retaliate_idle, worker_retaliation, move_is_force_move.

## Quantum follow-up (Codex)
The Quantum oracle is `FirstMatchSimulation`, so the port must add: worker rows (damage 5, range 24; regenerate the P0 tables from `rules-export.json`), the worker `queued` strike gate, the overlay (acquire, leash, home walk, worker fight), the changed Attack-order role check, and the extra three fields in the unit state and hash. Re-baseline the replays after pulling AI-320.

## Weak spots
- CallDefenders still limits the computer's responders to its Blade kind (Phaser parity); every seat acquires equally, but the Idle-hit counterattack is not yet seat-symmetric.
- A unit that acquired a target it cannot path to waits until the 160-tick expiry.
- The home walk is a plain Move; Guard is not restored afterwards.
- Selecting only workers has no Attack button; a right click on an enemy orders the attack.
