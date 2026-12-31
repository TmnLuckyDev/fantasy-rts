using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-373: the computer escalates. A passive Human player whose Hall cannot fall and whose approaching raiders are beaten at its door (every Raid unit within
// 8 cells of that Hall is removed), so the computer keeps living, building and launching waves for 10 minutes. Measured once with the AI-373 plan and once
// with the pre-escalation plan (FirstMatchComputer.Before). Prints the AI373_ pin lines and appends computer_escalation=1.
public static partial class FirstMatchFixtureVerifier
{
    sealed class EscalationRun { public int[] Workers = new int[2], Production = new int[2]; public List<int> Launch = new List<int>(), Peak = new List<int>(); public int SecondAt = -1, ThirdAt = -1, NaturalScoutTick = -1; }

    static string Sizes(FirstMatchComputer.Plan p) => p.WaveSize(0) + "," + p.WaveSize(1) + "," + p.WaveSize(2) + "," + p.WaveSize(3);

    static int ProductionCount(MatchState s)
    {
        int count = 0;
        foreach (var b in s.buildings)
        {
            if (b.team != FirstMatchRaces.ComputerTeam || b.hp <= 0 || b.order != "Ready") continue;
            var role = FirstMatchRaces.RoleOf(b.kind);
            if (role == Role.Barracks || role == Role.Range || role == Role.Elite) count++;
        }
        return count;
    }

    static EscalationRun EscalationMatch(string difficulty, bool before)
    {
        const int c = FirstMatchRaces.ComputerTeam; var run = new EscalationRun(); FirstMatchComputer.Before = before;
        try
        {
            var s = Ai135Passive(MatchSetup.Human, difficulty); var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)); int prev = 0;
            while (s.tick < 12000 && s.outcome.Length == 0)
            {
                StepWithRaidsRepelled(s, home);
                if (!before && s.tick <= NaturalScoutWindow && run.NaturalScoutTick < 0 && s.computerMemory.scoutId != 0)
                    run.NaturalScoutTick = s.tick;
                int raiders = 0;
                foreach (var u in s.units) if (IsLiveRaider(u)) raiders++;
                if (raiders > 0 && prev == 0) { run.Launch.Add(s.tick); run.Peak.Add(raiders); } else if (raiders > 0 && run.Peak.Count > 0) run.Peak[run.Peak.Count - 1] = System.Math.Max(run.Peak[run.Peak.Count - 1], raiders);
                prev = raiders;
                bool checkpoint = s.tick == 6000 || s.tick == 12000;
                if (run.ThirdAt >= 0 && !checkpoint) continue;
                int prod = ProductionCount(s);
                if (prod >= 2 && run.SecondAt < 0) run.SecondAt = s.tick;
                if (prod >= 3 && run.ThirdAt < 0) run.ThirdAt = s.tick;
                if (checkpoint) { int k = s.tick == 6000 ? 0 : 1; run.Workers[k] = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchSimulation.IsWorker(u)).Count; run.Production[k] = prod; }
            }
        }
        finally { FirstMatchComputer.Before = false; }
        return run;
    }

    static void VerifyComputerEscalation(System.Text.StringBuilder keys, Dictionary<string, int> naturalScoutTicks)
    {
        const int c = FirstMatchRaces.ComputerTeam;
        var got = new Dictionary<string, EscalationRun>();
        foreach (var d in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var now = EscalationMatch(d, false); var old = EscalationMatch(d, true); got[d] = now;
            naturalScoutTicks.Add(d, now.NaturalScoutTick);
            Debug.Log("AI373_ESCALATION diff=" + d + " workers_5min=" + now.Workers[0] + " workers_10min=" + now.Workers[1] + " production_5min=" + now.Production[0] + " production_10min=" + now.Production[1] +
                " second_at=" + now.SecondAt + " third_at=" + now.ThirdAt + " launches=" + string.Join(",", now.Launch) + " wave_sizes=" + string.Join(",", now.Peak));
            Debug.Log("AI373_BEFORE diff=" + d + " workers_5min=" + old.Workers[0] + " workers_10min=" + old.Workers[1] + " production_5min=" + old.Production[0] + " production_10min=" + old.Production[1] +
                " second_at=" + old.SecondAt + " third_at=" + old.ThirdAt + " launches=" + string.Join(",", old.Launch) + " wave_sizes=" + string.Join(",", old.Peak));
            True(now.Workers[0] >= old.Workers[0] && now.Workers[1] >= old.Workers[1] && now.Production[1] >= old.Production[1], "AI-373: " + d + " never ends weaker than before");
        }
        var n = got[MatchSetup.Normal]; var e = got[MatchSetup.Easy]; var h = got[MatchSetup.Hard];
        True(n.Workers[0] >= 8 && n.Production[0] >= 2, "AI-373: Normal has 8+ workers and 2 production buildings by 5 minutes (" + n.Workers[0] + ", " + n.Production[0] + ")");
        True(n.Peak.Count >= 3 && n.Peak[2] >= 8, "AI-373: Normal's third wave has 8+ units (" + string.Join(",", n.Peak) + ")");
        True(n.Peak.Count >= 3 && n.Peak[2] > n.Peak[0], "AI-373: Normal's waves grow (" + string.Join(",", n.Peak) + ")");
        True(e.Workers[0] <= 6 && e.Workers[0] < n.Workers[0] && e.Production[0] <= n.Production[0] && (e.Peak.Count < 3 || e.Peak[2] < n.Peak[2]), "AI-373: Easy stays clearly easier (" + e.Workers[0] + " workers, " + e.Production[0] + " production, waves " + string.Join(",", e.Peak) + ")");
        True(h.Workers[0] >= n.Workers[0] && h.Production[1] >= 3 && h.Peak.Count >= 3 && h.Peak[2] >= n.Peak[2], "AI-373: Hard is at least Normal and holds 3 production buildings by 10 minutes (" + h.Workers[0] + ", " + h.Production[1] + ", " + string.Join(",", h.Peak) + ")");
        Equal("4,10,14", // AI-390: Easy keeps its 4 opening workers
             FirstMatchComputer.Easy.Target + "," + (FirstMatchComputer.Normal.Target + 1) + "," + (FirstMatchComputer.Hard.Target + 1), "AI-373: the worker targets (the tier bonus makes Normal 10 and Hard 14)");
        Equal("5,5,5,5|7,9,11,13|10,12,15,18", // AI-390: Easy waves stay at 5
             Sizes(FirstMatchComputer.Easy) + "|" + Sizes(FirstMatchComputer.Normal) + "|" + Sizes(FirstMatchComputer.Hard), "AI-373: the wave schedule");

        // Home guard: an enemy beside a Barracks far from the Hall pulls an idle unit; a wave still near the Hall turns back, one far out keeps going.
        var g = Skirmish(); var hall = FirstMatchComputer.Hall(g); string barracks = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(g, c), Role.Barracks); int fx = -1, fy = -1;
        for (int y = hall.y - 14; y <= hall.y + 14 && fx < 0; y++) for (int x = hall.x - 14; x <= hall.x + 14 && fx < 0; x++)
        {
            int d2 = (x - hall.x) * (x - hall.x) + (y - hall.y) * (y - hall.y);
            if (d2 >= 121 && d2 <= 169 && FirstMatchTerrain.IsPassable(g, x, y) && FirstMatchTerrain.IsPassable(g, x + 4, y)) { fx = x; fy = y; }
        }
        True(fx >= 0, "AI-373: a quiet cell 11 to 13 cells from the Hall");
        g.buildings.Add(new MatchUnit { id = g.nextId++, team = c, kind = barracks, x = fx - 1, y = fy, hp = FirstMatchTroops.BuildMaxHp(barracks), order = "Ready" });
        var watcher = FirstMatchSimulation.Add(g, g.nextId++, c, "Grunt", fx + 4, fy, FirstMatchRaces.SpawnHp("Grunt")); watcher.order = "Idle";
        var foe = FirstMatchSimulation.Add(g, g.nextId++, 0, "Footman", fx, fy, FirstMatchRaces.SpawnHp("Footman"));
        var near = g.units.FindAll(u => u.team == c && FirstMatchSimulation.IsCombat(u) && u != watcher).GetRange(0, 2); var far = new List<MatchUnit>();
        foreach (var u in near) { u.order = "Raid"; u.targetX = 10; u.targetY = 10; }
        for (int i = 0; i < 2; i++) { var u = FirstMatchSimulation.Add(g, g.nextId++, c, "Grunt", hall.x + (hall.x > 40 ? -30 : 30), hall.y, FirstMatchRaces.SpawnHp("Grunt")); u.order = "Raid"; u.targetX = 10; u.targetY = 10; far.Add(u); }
        FirstMatchComputer.Think(g);
        Equal("Advance", watcher.order, "AI-373: a structure under attack pulls the idle unit that sees it");
        Equal("Advance,Advance", near[0].order + "," + near[1].order, "AI-373: the wave within 14 cells of the Hall turns back");
        Equal("Raid,Raid", far[0].order + "," + far[1].order, "AI-373: a wave far from home keeps going");
        Equal(0, FirstMatchComputer.WaveIndex(null), "AI-373: no Hall, no waves yet");

        VerifyNoWaveWarning();
        Debug.Log("AI373_HOME_GUARD watcher=" + watcher.order + " near=" + near[0].order + " far=" + far[0].order);
        keys.Append(" computer_escalation=1");
    }

    // AI-405: a computer wave leaving says nothing (user decision 2026-12-15: no warning before an attack); the alert comes with the first hit.
    static void VerifyNoWaveWarning()
    {
        var w = Skirmish(); var hall = w.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        var r = FirstMatchSimulation.Add(w, w.nextId++, FirstMatchRaces.ComputerTeam, "Grunt", hall.x + (hall.x > 40 ? -20 : 20), hall.y, FirstMatchRaces.SpawnHp("Grunt")); r.order = "Raid"; r.targetX = hall.x; r.targetY = hall.y;
        var logged = Debug.unityLogger.filterLogType; // this stage adds no pins
        try
        {
            Debug.unityLogger.filterLogType = LogType.Warning;
            using var p = new InputProbe(w); p.Set("density", false); // the real tick, not the density driver; no save before tick 20
            var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
            p.Set("notice", "quiet"); p.Call("Tick");
            Equal("Raid", r.order, "AI-373: the computer wave is under way");
            Equal("quiet", p.Get<string>("notice"), "AI-373: a wave that leaves says nothing");
            Equal(0, alert.Visible.Count, "AI-373: no alert before anything is hit");
            hall.hp -= 5; p.Call("Tick");
            True(alert.Visible.Count == 1 && alert.Top.Value.Kind == "base", "AI-373: the alert still appears when the Hall is hit");
        }
        finally { Debug.unityLogger.filterLogType = logged; }
    }
}
