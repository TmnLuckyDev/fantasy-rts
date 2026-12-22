using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-353d computer_soft_target and AI-353e computer_scout: the computer raids a weak remembered structure sector, and scouts when its memory of the approach is stale.
public static partial class FirstMatchFixtureVerifier
{
    const int SoftRaidWork = 8; // FirstMatchSimulation.SoftRaid (internal)
    static int SectorOf(MatchState s, int x, int y) => y / 6 * ((FirstMatchTerrain.Width(s) + 5) / 6) + x / 6;

    static void SeedSector(MatchState s, int sector, long defence, int structures)
    {
        var m = FirstMatchComputerMemory.Writable(s); m.sectors[3 * sector] = (int)defence; m.sectors[3 * sector + 1] = s.tick; m.sectors[3 * sector + 2] = structures;
    }

    // Two flanks: the base sector holds `baseDef`, a remembered structure sector (unseen now) holds `flankDef`; the wave is due through its HoldTicks fallback and launches.
    static MatchState FlankLaunch(string difficulty, long baseDef, long flankDef, out int flank, out int launchTick, int wave = 1)
    {
        var s = WaveSetup(difficulty, 0); var plan = FirstMatchComputer.Of(s); True(MemorySpot(s, out _, out flank), "AI-353d: an unseen flank sector");
        s.tick = plan.FirstWaveTick + plan.HoldTicks; FirstMatchTerrain.Of(s).Base(FirstMatchRaces.PlayerTeam, out int bx, out int by); int bs = SectorOf(s, bx, by);
        True(bs != flank, "AI-353d: the flank is not the base sector");
        FirstMatchComputer.Hall(s).targetX += wave; // AI-373: `wave` waves have already left (the soft target is for the second wave on)
        SeedSector(s, bs, baseDef, 4); SeedSector(s, flank, flankDef, 3); launchTick = -1;
        for (int i = 0; i < 40 && launchTick < 0; i++) { FirstMatchComputer.Think(s); if (RaidCount(s) > 0) launchTick = s.tick; else s.tick += 20; }
        return s;
    }

    static string RaidGoal(MatchState s) { var u = s.units.Find(x => x.team == FirstMatchRaces.ComputerTeam && x.hp > 0 && x.order == "Raid"); return u == null ? "none" : u.targetX + "," + u.targetY + "," + u.work; }

    static void VerifyComputerSoftTarget(System.Text.StringBuilder keys)
    {
        long foot = (long)FirstMatchRaces.SpawnHp("Footman") * FirstMatchRaces.Of("Footman").Damage, strong = 12 * foot;
        Equal("0,60,75", FirstMatchComputerMemory.SoftPercent(WaveSetup(MatchSetup.Easy, 0)) + "," + FirstMatchComputerMemory.SoftPercent(WaveSetup(MatchSetup.Normal, 0)) + "," + FirstMatchComputerMemory.SoftPercent(WaveSetup(MatchSetup.Hard, 0)), "AI-353d: SoftPercent per difficulty");
        // Normal: strong base, weak flank -> the raid goal lies inside the flank sector, on the wave units; the Hall keeps AI-373's wave counter.
        var n = FlankLaunch(MatchSetup.Normal, strong, 2 * foot, out int flank, out int nTick); True(nTick > 0, "AI-353d: the Normal wave launches");
        var raiders = n.units.FindAll(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && u.order == "Raid"); var hall = FirstMatchComputer.Hall(n);
        bool inFlank = raiders.Count > 0; foreach (var u in raiders) if (SectorOf(n, u.targetX, u.targetY) != flank || u.work != SoftRaidWork) inFlank = false;
        True(inFlank, "AI-353d: every raider's target lies in the weak flank sector (" + RaidGoal(n) + ", sector " + flank + ")");
        Equal(2, FirstMatchComputer.WaveIndex(hall), "AI-353d: the Hall's wave counter (AI-373) advances as before (soft target on the units only)");
        // The raid keeps walking to the flank (the goal is never overwritten by the base route), and on arrival it joins the base route.
        string goal = RaidGoal(n); for (int i = 0; i < 40; i++) FirstMatchSimulation.Step(n); Equal(goal, RaidGoal(n), "AI-353d: the soft goal stays while the raid walks");
        var lead = raiders[0]; lead.x = lead.targetX; lead.y = lead.targetY; FirstMatchSimulation.Step(n);
        FirstMatchTerrain.Of(n).Base(FirstMatchRaces.PlayerTeam, out int pbx, out int pby); True(lead.work != SoftRaidWork, "AI-353d: on arrival the raid leaves the soft stage (work " + lead.work + ")");
        for (int i = 0; i < 4; i++) FirstMatchSimulation.Step(n); True(lead.targetX == pbx && lead.targetY == pby || lead.order != "Raid", "AI-353d: after the flank the raid heads for the base");
        // Equal defence keeps the base; a flank at 70% of the base is soft for Hard (75) and not for Normal (60).
        var eq = FlankLaunch(MatchSetup.Normal, strong, strong, out _, out int eqTick); FirstMatchTerrain.Of(eq).Base(FirstMatchRaces.PlayerTeam, out int ebx, out int eby);
        Equal(ebx + "," + eby + ",0", RaidGoal(eq), "AI-353d: equal defence keeps the raid on the base");
        var m70 = FlankLaunch(MatchSetup.Normal, strong, strong * 70 / 100, out _, out _); Equal(ebx + "," + eby + ",0", RaidGoal(m70), "AI-353d: 70% is not soft on Normal");
        var h70 = FlankLaunch(MatchSetup.Hard, strong, strong * 70 / 100, out int hflank, out _); True(SectorOf(h70, int.Parse(RaidGoal(h70).Split(',')[0]), int.Parse(RaidGoal(h70).Split(',')[1])) == hflank, "AI-353d: 70% is soft on Hard (" + RaidGoal(h70) + ")");
        var opening = FlankLaunch(MatchSetup.Normal, strong, 2 * foot, out _, out _, 0); Equal(ebx + "," + eby + ",0", RaidGoal(opening), "AI-353d: the opening wave keeps the route to the base");
        var zero = FlankLaunch(MatchSetup.Normal, 0, 0, out _, out _); Equal(ebx + "," + eby + ",0", RaidGoal(zero), "AI-353d: a base with no remembered defence keeps the raid on the base");
        var easy = FlankLaunch(MatchSetup.Easy, strong, 0, out _, out int easyTick); True(easyTick > 0, "AI-353d: the Easy wave launches"); Equal(ebx + "," + eby + ",0", RaidGoal(easy), "AI-353d: Easy never picks a soft target");
        // Save and load mid-raid hashes the same as the run on.
        var b = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(n)); for (int i = 0; i < 100; i++) { FirstMatchSimulation.Step(n); FirstMatchSimulation.Step(b); } Equal(MatchHash.Compute(n), MatchHash.Compute(b), "AI-353d: save, load and run on hashes the same");
        Debug.Log("AI353D_SOFT_TARGET normal_launch=" + nTick + " goal=" + goal + " flank_sector=" + flank + " equal_goal=" + RaidGoal(eq) + " hard70=" + RaidGoal(h70) + " easy_goal=" + RaidGoal(easy));
        keys.Append(" computer_soft_target=1");
    }

    // Stale approach (second wave on): a wave near due and a stale approach send one reserve unit on a plain Move; the id goes to scoutId; no second scout before the minimum gap; Easy never scouts.
    static MatchState ScoutSetup(string difficulty) // WaveSetup plus a surplus of 12 Grunts (scouting only takes a unit the next wave does not need)
    {
        var s = WaveSetup(difficulty, 0); for (int i = 0; i < 12; i++) FirstMatchSimulation.Add(s, s.nextId++, FirstMatchRaces.ComputerTeam, "Grunt", 70 + i % 8, 28 + i / 8, FirstMatchRaces.SpawnHp("Grunt")); return s;
    }

    static void VerifyComputerScout(System.Text.StringBuilder keys)
    {
        const int c = FirstMatchRaces.ComputerTeam;
        Equal("0,2400,1200;0,1200,800", FirstMatchComputerMemory.ScoutGap(WaveSetup(MatchSetup.Easy, 0)) + "," + FirstMatchComputerMemory.ScoutGap(WaveSetup(MatchSetup.Normal, 0)) + "," + FirstMatchComputerMemory.ScoutGap(WaveSetup(MatchSetup.Hard, 0)) + ";" + FirstMatchComputerMemory.StaleTicks(WaveSetup(MatchSetup.Easy, 0)) + "," + FirstMatchComputerMemory.StaleTicks(WaveSetup(MatchSetup.Normal, 0)) + "," + FirstMatchComputerMemory.StaleTicks(WaveSetup(MatchSetup.Hard, 0)), "AI-353e: gap and stale per difficulty");
        foreach (string d in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = ScoutSetup(d); var plan = FirstMatchComputer.Of(s); int gap = FirstMatchComputerMemory.ScoutGap(s), stale = FirstMatchComputerMemory.StaleTicks(s);
            s.tick = plan.FirstWaveTick - 200; FirstMatchComputer.Hall(s).targetX += 1; FirstMatchComputer.Hall(s).work = plan.FirstWaveTick; True(s.tick > stale, "AI-353e: " + d + " the memory is stale by now");
            var army = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchSimulation.IsCombat(u)); army.Sort((a, b) => a.id.CompareTo(b.id));
            True(FirstMatchComputerMemory.StalestApproach(s, c, out int sector, out int age) && age > stale, "AI-353e: " + d + " a stale approach sector (" + sector + ", age " + age + ")");
            FirstMatchComputer.Think(s); var m = s.computerMemory; var scout = s.units.Find(u => u.id == m.scoutId);
            True(scout != null && m.scoutId == army[0].id, "AI-353e: " + d + " the lowest id of the cheapest idle reserve scouts (id " + m.scoutId + ")");
            True(scout.order == "Move" && SectorOf(s, scout.targetX, scout.targetY) == sector, "AI-353e: " + d + " the scout walks a plain Move to the stalest sector (" + scout.targetX + "," + scout.targetY + ")");
            int first = m.scoutAt; Equal(1, m.version, "AI-353e: " + d + " the section turns on with the scout");
            // The scout arrives (and sees the sector); it goes home, and the memory is made stale again so only the gap can hold the next scout back.
            scout.x = scout.targetX; scout.y = scout.targetY; scout.order = "Idle"; s.tick += 20; FirstMatchComputer.Think(s);
            Equal(0, m.scoutId, "AI-353e: " + d + " after arrival the scout is a reserve again"); True(scout.order == "Move", "AI-353e: " + d + " it walks back to the rally cell");
            int early = -1, next = -1;
            for (int t = s.tick; t < first + gap + 200; t += 20)
            {
                s.tick = t; FirstMatchComputer.Hall(s).work = t + 1000; for (int i = 0; i < m.sectors.Length; i += 3) m.sectors[i + 1] = 0; FirstMatchComputer.Think(s);
                if (m.scoutId != 0) { next = t; if (t < first + gap) early = t; break; }
            }
            True(early < 0, "AI-353e: " + d + " no second scout before the minimum gap (early " + early + ")"); True(next >= first + gap && next <= first + gap + 40, "AI-353e: " + d + " the second scout leaves once the gap is over (first " + first + ", second " + next + ", gap " + gap + ")");
            if (d == MatchSetup.Normal) Debug.Log("AI353E_SCOUT normal_first=" + first + " normal_second=" + next + " sector=" + sector + " age=" + age + " scout_id=" + army[0].id);
            else Debug.Log("AI353E_SCOUT hard_first=" + first + " hard_second=" + next + " sector=" + sector + " age=" + age);
        }
        // Easy never scouts, however stale and however near the wave.
        var e = ScoutSetup(MatchSetup.Easy); bool easyScout = false;
        FirstMatchComputer.Hall(e).targetX += 1; for (int t = 1500; t < 6000; t += 20) { e.tick = t; FirstMatchComputer.Hall(e).work = t + 100; FirstMatchComputer.Think(e); if (e.computerMemory.scoutId != 0 || e.computerMemory.scoutAt != 0) easyScout = true; }
        True(!easyScout, "AI-353e: Easy never scouts");
        // Save and load with a scout out hashes the same.
        var g = ScoutSetup(MatchSetup.Normal); g.tick = 1300; FirstMatchComputer.Hall(g).targetX += 1; FirstMatchComputer.Hall(g).work = 1500; FirstMatchComputer.Think(g); True(g.computerMemory.scoutId != 0, "AI-353e: a scout is out");
        var a2 = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(g)); True(MatchSaveStore.IsValid(a2) && a2.computerMemory.scoutId == g.computerMemory.scoutId && a2.computerMemory.scoutAt == g.computerMemory.scoutAt, "AI-353e: scoutId and scoutAt survive a save");
        for (int i = 0; i < 100; i++) { FirstMatchSimulation.Step(g); FirstMatchSimulation.Step(a2); } Equal(MatchHash.Compute(g), MatchHash.Compute(a2), "AI-353e: save, load and run on hashes the same");
        keys.Append(" computer_scout=1");
    }
}
