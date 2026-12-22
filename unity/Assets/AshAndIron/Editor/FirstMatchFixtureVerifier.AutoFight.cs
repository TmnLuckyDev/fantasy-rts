using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-320 (user 2026-12-22): workers fight at low damage; Idle and Guard combat units acquire, chase within a leash and return;
// a plain Move stays a force move. Prints AI320_ lines (pins) and appends the keys of the new rules.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyAutoFight(System.Text.StringBuilder keys)
    {
        // worker_damage: one value on every race's worker row, applied on an explicit Attack order, armor honoured.
        foreach (var kind in new[] { "Peasant", "Peon", "Delver", FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Worker), FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Worker) })
        {
            var row = FirstMatchRaces.Of(kind);
            Equal(FirstMatchTroops.WorkerDamage, row.Damage, kind + " worker damage");
            Equal(FirstMatchTroops.WorkerRange, row.BaseRange, kind + " worker range");
        }
        {
            var s = Arena(); var w = Unit(s, 12, 0, "Peasant", 10, 10); var foe = Unit(s, 13, 1, "Peon", 11, 10, "Stop"); var tough = Unit(s, 14, 1, "Grunt", 9, 10, "Stop");
            Accept(s, 0, w.id, "Attack", 0, 0, foe.id);
            FirstMatchSimulation.Step(s, NoThink);
            Equal(50, foe.hp, "a Peasant hits a Peon for 5");
            for (int i = 0; i < FirstMatchCombat.StrikeCooldownTicks; i++) FirstMatchSimulation.Step(s, NoThink);
            Equal(45, foe.hp, "the worker strike repeats on the 12-tick cooldown");
            Accept(s, 0, w.id, "Attack", 0, 0, tough.id);
            for (int i = 0; i < 12; i++) FirstMatchSimulation.Step(s, NoThink);
            True(tough.hp < 94 && 94 - tough.hp >= 2 && (94 - tough.hp) % 2 == 0, "a Peasant hits a Grunt for 5 - 3 armor = 2 per strike");
            Debug.Log("AI320_WORKER_DAMAGE damage=" + FirstMatchTroops.WorkerDamage + " range=" + FirstMatchTroops.WorkerRange + " grunt_hp_after_12_ticks=" + tough.hp);
            keys.Append(" worker_damage=1");
        }

        // auto_acquire_radius: an Idle Footman takes an enemy at its radius (4 cells) and fights; at 6 cells it stays put.
        {
            var s = Arena(); var f = Unit(s, 12, 0, "Footman", 10, 10); var foe = Unit(s, 13, 1, "Grunt", 14, 10, "Stop");
            for (int i = 0; i < 120; i++) FirstMatchSimulation.Step(s, NoThink);
            True(foe.hp < 94, "an Idle Footman acquires an enemy 4 cells away and strikes it");
            int hit = s.tick; Debug.Log("AI320_ACQUIRE_IN radius=" + FirstMatchSimulation.AcquireCells("Footman") + " foe_hp=" + foe.hp + " tick=" + hit);
            var s2 = Arena(); var f2 = Unit(s2, 12, 0, "Footman", 10, 10); var far = Unit(s2, 13, 1, "Grunt", 16, 10, "Stop");
            for (int i = 0; i < 120; i++) FirstMatchSimulation.Step(s2, NoThink);
            Equal((10, 10, 94), (f2.x, f2.y, far.hp), "an enemy 6 cells away is outside the acquire radius");
            Equal(4, FirstMatchSimulation.AcquireCells("Footman"), "melee acquire radius");
            Equal(6, FirstMatchSimulation.AcquireCells(FirstMatchRaces.Archer), "Archer acquire radius");
            keys.Append(" auto_acquire_radius=1");
        }

        // auto_leash_return: the target walks away; the Footman gives up after 8 cells and walks home to Idle.
        {
            var s = Arena(); var f = Unit(s, 12, 0, "Footman", 10, 10); var foe = Unit(s, 13, 1, "Grunt", 13, 10, "Idle");
            Accept(s, 1, foe.id, "Move", 29, 10, 0); int far = 0;
            for (int i = 0; i < 400; i++) { FirstMatchSimulation.Step(s, NoThink); far = Math.Max(far, Math.Abs(f.x - 10) + Math.Abs(f.y - 10)); }
            True(far <= FirstMatchSimulation.LeashCells + 1, "the chase stops at the leash (" + far + " cells)");
            True(far >= 3, "the Footman did chase");
            Equal((10, 10, "Idle", 0), (f.x, f.y, f.order, f.fightTarget), "the Footman is back home, Idle, with no fight left");
            Debug.Log("AI320_LEASH max_from_home=" + far + " home_idle=1");
            keys.Append(" auto_leash_return=1");
        }

        // auto_retaliate_idle: a Siege Engine outside the acquire radius hits an Idle Footman; the Footman answers (Defend, closes in).
        {
            var s = Arena(); var f = Unit(s, 12, 0, "Footman", 10, 10); var siege = Unit(s, 13, 1, "Siege Engine", 15, 10, "Stop");
            Accept(s, 1, siege.id, "Attack", 0, 0, f.id);
            for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s, NoThink);
            True(f.x > 10 || f.order == "Defend", "an Idle Footman answers a hit from beyond its acquire radius");
            Debug.Log("AI320_RETALIATE_IDLE footman_x=" + f.x + " order=" + f.order);
            keys.Append(" auto_retaliate_idle=1");
        }

        // worker_retaliation: hit while gathering a worker strikes back, keeps its order and cargo; it never acquires on its own.
        {
            var s = Arena(); var w = Unit(s, 12, 0, "Peasant", 10, 10, "Idle"); var foe = Unit(s, 13, 1, "Grunt", 11, 10, "Stop");
            for (int i = 0; i < 30; i++) FirstMatchSimulation.Step(s, NoThink);
            Equal(94, foe.hp, "an idle worker never acquires an enemy");
            Accept(s, 1, foe.id, "Attack", 0, 0, w.id);
            var s2 = Clone(s); var w2 = FirstMatchSimulation.Find(s2, 12); w2.order = "Gather"; w2.resource = 1; w2.cargo = 25; w2.cargoType = 1;
            for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(s, NoThink);
            int strikes = (94 - foe.hp) / 2; Debug.Log("AI320_WORKER_RETALIATE strikes=" + strikes + " worker_hp=" + w.hp + " order=" + w.order);
            Equal(true, strikes >= 2, "worker retaliation lands at least two strikes in 40 ticks");
            Equal("Idle", w.order, "a retaliating worker keeps its order");
            var foe2 = FirstMatchSimulation.Find(s2, 13); foe2.order = "Stop"; foe2.hp = 94; Accept(s2, 1, foe2.id, "Attack", 0, 0, w2.id);
            for (int i = 0; i < 3; i++) FirstMatchSimulation.Step(s2, NoThink);
            Equal((25, "Gather"), (w2.cargo, w2.order), "a gathering worker keeps its cargo and order while it fights");
            keys.Append(" worker_retaliation=1");
        }

        // move_is_force_move: a plain Move walks past an enemy in range without stopping to chase or fight.
        {
            var s = Arena(); var f = Unit(s, 12, 0, "Footman", 10, 10); var foe = Unit(s, 13, 1, "Grunt", 14, 11, "Stop");
            Accept(s, 0, f.id, "Move", 25, 10, 0);
            for (int i = 0; i < 400; i++) FirstMatchSimulation.Step(s, NoThink);
            Equal((25, 10, 0), (f.x, f.y, f.fightTarget), "a plain Move arrives and never takes an overlay target");
            Debug.Log("AI320_FORCE_MOVE arrived=" + f.x + "," + f.y);
            keys.Append(" move_is_force_move=1");
        }
    }
}
