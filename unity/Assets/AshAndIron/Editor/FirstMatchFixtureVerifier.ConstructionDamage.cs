using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyConstructionDamage(StringBuilder keys)
    {
        foreach (string race in FirstMatchRaces.AllRaceIds)
        foreach (Role role in new[] { Role.Farm, Role.Barracks })
        foreach (int attackers in new[] { 0, 1, 2, 4 })
        {
            string label = race + "/" + role + "/" + attackers;
            var expected = ConstructionDamageRun(race, role, attackers, 0, false, false);
            Equal(expected, ConstructionDamageRun(race, role, attackers, 0, true, false), label + " reverse traversal");
            Equal(expected, ConstructionDamageRun(race, role, attackers, 1, false, false), label + " mirrored seat");
            Equal(expected, ConstructionDamageRun(race, role, attackers, 1, true, true), label + " mirrored and resumed");
            Debug.Log("AI436_CONSTRUCTION " + label + " " + expected);
        }
        VerifyFortressDuringConstruction();
        keys.Append(" construction_damage=1");
    }

    static string ConstructionDamageRun(string race, Role role, int count, int seat, bool reverse, bool resume)
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race, opponentRace = race, computerSeat1 = false });
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
        s.used = new int[2];
        s.bank = new[] { 2000, 2000, 2000, 2000, 2000, 2000 };
        int direction = seat == 0 ? 1 : -1;
        int x = seat == 0 ? 16 : FirstMatchTerrain.Width(s) - 1 - 16;
        int y = seat == 0 ? 12 : FirstMatchTerrain.Height(s) - 1 - 12;
        string kind = FirstMatchRaces.Kind(race, role);
        int start = FirstMatchTroops.FoundationHp(kind), max = FirstMatchTroops.BuildMaxHp(kind), duration = FirstMatchTroops.BuildTicks(kind);
        var site = new MatchUnit { id = s.nextId++, team = seat, kind = kind, x = x, y = y, hp = start, order = "Building" };
        s.buildings.Add(site);
        string worker = FirstMatchRaces.Kind(race, Role.Worker);
        var builder = FirstMatchSimulation.Add(s, s.nextId++, seat, worker, x - direction, y, FirstMatchRaces.MaxHp(worker));
        builder.order = "Build"; builder.work = site.id;
        s.used[seat] = FirstMatchTroops.Pop(worker);
        int builderId = builder.id, siteId = site.id, builderHp = builder.hp;
        string blade = FirstMatchRaces.Kind(race, Role.Blade);
        // Start in melee reach to isolate strike timing from approach and pathing.
        var offsets = new[] { new Cell(1, 0), new Cell(0, 1), new Cell(0, -1), new Cell(1, 0) };
        for (int i = 0; i < count; i++)
        {
            var a = FirstMatchSimulation.Add(s, s.nextId++, 1 - seat, blade, x + direction * offsets[i].x, y + direction * offsets[i].y, FirstMatchRaces.MaxHp(blade));
            a.order = "Attack"; a.work = site.id;
            s.used[1 - seat] += FirstMatchTroops.Pop(blade);
        }
        if (reverse) s.units.Reverse();
        FirstMatchTerrain.RecomputeFog(s);
        int scratchHp = max, damage = 0;
        int perHit = FirstMatchCombat.ApplyHit(blade, kind, ref scratchHp);
        int cadence = FirstMatchCombat.CooldownTicks(blade);
        while (site.hp > 0 && site.order == "Building" && s.tick < duration)
        {
            FirstMatchSimulation.Step(s, NoThink);
            if ((s.tick - 1) % cadence == 0) damage += perHit * count;
            int expectedHp = start + (max - start) * s.tick / duration - damage;
            Equal(s.tick, site.work, "the builder works on every tick");
            Equal(Math.Max(0, expectedHp), Math.Max(0, site.hp), race + "/" + role + "/" + count + " tick " + s.tick + " keeps cumulative damage");
            Equal(builderHp, builder.hp, "the builder stays alive and unharmed");
            if (resume && s.tick == 2 && site.hp > 0)
            {
                var copy = MatchSaveStore.Parse(MatchSaveStore.Text(s));
                True(MatchSaveStore.IsValid(copy), "the mid-build save is valid");
                Equal(MatchHash.Compute(s), MatchHash.Compute(copy), "mid-build save preserves the damaged site and orders");
                s = copy;
                site = s.buildings.Find(b => b.id == siteId);
                builder = s.units.Find(u => u.id == builderId);
            }
        }
        int tick = s.tick, hp = Math.Max(0, site.hp);
        Equal(2000, s.bank[seat * 3 + 1], "the build grants no wood refund");
        Equal(2000, s.bank[seat * 3 + 2], "the build grants no stone refund");
        s.units.RemoveAll(u => u.team != seat && !FirstMatchSimulation.IsHeadquarters(u));
        if (hp == 0)
        {
            True(!s.buildings.Contains(site), "the site is removed at zero HP");
            Equal(1, s.stats.buildingsLost[seat], "the site is counted as a building loss");
            FirstMatchSimulation.Step(s, NoThink);
            Equal("Idle", builder.order, "a builder without another site idles");
        }
        else
        {
            Equal(duration, tick, "the site finishes on schedule");
            Equal("Ready", site.order, "the site is usable");
            if (count > 0)
            {
                Equal("", FirstMatchSimulation.TryRepair(s, seat, new[] { builderId }, siteId, out _), "the damaged building can be repaired");
                while (builder.order == FirstMatchSimulation.RepairOrder && s.tick < tick + 1200) FirstMatchSimulation.Step(s, NoThink);
                Equal(max, site.hp, "ordinary repairs restore full HP");
            }
        }
        return (hp > 0 ? "finished" : "razed") + "@" + tick + " hp=" + hp;
    }

    static void VerifyFortressDuringConstruction()
    {
        foreach (Role role in new[] { Role.Wall, Role.Tower })
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Dwarf, computerSeat1 = false });
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
            string kind = FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, role);
            int start = FirstMatchTroops.FoundationHp(kind), max = FirstMatchTroops.BuildMaxHp(kind), duration = FirstMatchTroops.BuildTicks(kind);
            const int damage = 17;
            int progress = duration / 2;
            var site = new MatchUnit
            {
                id = s.nextId++, team = 0, kind = kind, x = 16, y = 12, order = "Building", work = progress,
                hp = start + (max - start) * progress / duration - damage
            };
            var forge = new MatchUnit { id = s.nextId++, team = 0, kind = FirstMatchRaces.Foundry, x = 12, y = 9, order = "Ready", hp = FirstMatchTroops.BuildMaxHp(FirstMatchRaces.Foundry) };
            s.buildings.Add(site);
            s.buildings.Add(forge);
            string worker = FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, Role.Worker);
            var builder = FirstMatchSimulation.Add(s, s.nextId++, 0, worker, 15, 12, FirstMatchRaces.MaxHp(worker));
            builder.order = "Build"; builder.work = site.id;
            FirstMatchProgression.Ensure(s).jobs.Add(new ResearchJob { building = forge.id, kind = FirstMatchProgression.Fortress, left = 1, total = FirstMatchProgression.FortressTicks });

            FirstMatchSimulation.Step(s, NoThink);
            True(FirstMatchProgression.FortressDone(s, 0), "Fortress Engineering completes during construction");
            int fortified = FirstMatchWalls.MaxHp(s, site);
            Equal(start + (fortified - start) * site.work / duration - damage, site.hp, "research credits only the gain earned at the current progress");
            while (s.tick < duration - progress) FirstMatchSimulation.Step(s, NoThink);
            Equal("Ready", site.order, "the fortified site finishes on schedule");
            Equal(fortified - damage, site.hp, "the fortified site finishes with the original damage");
        }
    }
}
