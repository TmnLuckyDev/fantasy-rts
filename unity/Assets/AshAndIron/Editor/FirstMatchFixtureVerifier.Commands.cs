using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-216 (Q-P1): command_data. One scripted order list runs once through FirstMatchCommands.Apply and once through the direct rule calls;
// the per-tick SHA-256 of the full state JSON must be equal on first-land and on a skirmish map with two non-base races.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyCommandData()
    {
        string a = Ai216Run("first-land", FirstMatchSimulation.NewMatch(), FirstMatchSimulation.NewMatch(), out int ca, out int ra);
        var setup = new MatchSetup { playerRace = FirstMatchRaces.Elf, opponentRace = FirstMatchRaces.Undead, difficulty = MatchSetup.Normal };
        string b = Ai216Run("ashford-original", FirstMatchSimulation.NewMatch(setup, FirstMatchSettings.SkirmishDefaults()), FirstMatchSimulation.NewMatch(setup, FirstMatchSettings.SkirmishDefaults()), out int cb, out int rb);
        True(ca >= 3 && cb >= 3, "command_data: the script has accepted orders (" + ca + ", " + cb + ")");
        Debug.Log("AI216_COMMAND_DATA first_land=" + a + " accepted=" + ca + "/" + ra + " skirmish=" + b + " accepted=" + cb + "/" + rb);
    }

    private static List<MatchCommand> Ai216Script(MatchState s, int tick, int seat)
    {
        var list = new List<MatchCommand>();
        var hall = FirstMatchScout.Hall(s, seat); if (hall == null) return list;
        string race = FirstMatchRaces.RaceOf(s, seat); int sign = seat == 0 ? 1 : -1, hx = hall.x, hy = hall.y;
        var workers = s.units.FindAll(u => u.team == seat && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
        var army = s.units.FindAll(u => u.team == seat && u.hp > 0 && !FirstMatchSimulation.IsWorker(u) && !FirstMatchSimulation.IsHeadquarters(u));
        if (workers.Count < 3 || army.Count < 2) return list;
        int w0 = workers[0].id, w1 = workers[1].id, w2 = workers[2].id, armyIds0 = army[0].id; var armyIds = army.ConvertAll(u => u.id).ToArray();
        MatchCommand C(MatchCommandKind k, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0) => new MatchCommand(seat, tick, k, ids, x, y, target, extra, x2, y2);
        switch (tick)
        {
            case 1: list.Add(C(MatchCommandKind.Issue, new[] { w0 }, 0, 0, 0, "Gather")); list.Add(C(MatchCommandKind.Issue, new[] { w1 }, 1, 0, 0, "Gather")); list.Add(C(MatchCommandKind.Issue, new[] { w2 }, 2, 0, 0, "Gather")); break;
            case 2: list.Add(C(MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, FirstMatchRaces.Kind(race, Role.Worker))); list.Add(C(MatchCommandKind.ScoutTrain)); break;
            case 3: list.Add(C(MatchCommandKind.IssueGroup, armyIds, hx + 6 * sign, hy)); break;
            case 10: list.Add(C(MatchCommandKind.Build, new[] { w1 }, hx + 3 * sign, hy - 4, 0, FirstMatchRaces.Kind(race, Role.Barracks))); break;
            case 12: list.Add(C(MatchCommandKind.Build, new[] { w2 }, hx - 2 * sign, hy + 4, 0, FirstMatchRaces.Kind(race, Role.Farm))); break;
            case 15: list.Add(C(MatchCommandKind.RallySet, new[] { hall.id }, hx + 3 * sign, hy + 2)); break;
            case 20: list.Add(C(MatchCommandKind.ScoutCancel)); break;
            case 25: list.Add(C(MatchCommandKind.CancelNewest, new[] { hall.id })); break;
            case 30: list.Add(C(MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, FirstMatchRaces.Kind(race, Role.Worker))); list.Add(C(MatchCommandKind.RallyClear, new[] { hall.id })); break;
            case 60: list.Add(C(MatchCommandKind.UpgradeHall)); list.Add(C(MatchCommandKind.Research, new[] { hall.id }, 0, 0, 0, FirstMatchProgression.LineIds[0])); break;
            case 80: list.Add(C(MatchCommandKind.HeroCast, new[] { hall.id }, hx, hy)); list.Add(C(MatchCommandKind.AbilityCast, new[] { armyIds0 })); break;
            case 100: list.Add(C(MatchCommandKind.Issue, new[] { w0 }, 0, 0, 0, "Stop")); break;
            case 120: list.Add(C(MatchCommandKind.BuildWallLine, new[] { w1 }, hx + 5 * sign, hy + 6, 0, "", hx + 8 * sign, hy + 6)); break;
            case 150: list.Add(C(MatchCommandKind.UpgradeStructure, new[] { hall.id })); list.Add(C(MatchCommandKind.UpgradeAll, null, 0, 0, (int)Role.Wall)); break;
            case 200: { var site = s.buildings.Find(b => b.team == seat && b.order == "Building"); if (site != null) { list.Add(C(MatchCommandKind.QueueBuild, new[] { w2, site.id })); list.Add(C(MatchCommandKind.CancelFoundation, new[] { site.id })); } list.Add(C(MatchCommandKind.IssueGroup, new[] { w1 }, 0, 0, hall.id, FirstMatchSimulation.RepairOrder)); break; }
            case 300: list.Add(C(MatchCommandKind.Dismiss, new[] { armyIds[armyIds.Length - 1] })); list.Add(C(MatchCommandKind.IssueGroup, new[] { w0, w1, w2 }, 0, 0, 0, FirstMatchSimulation.ReturnOrder)); break;
            case 400: list.Add(C(MatchCommandKind.Demolish, new[] { 9999 })); list.Add(C(MatchCommandKind.Issue, new[] { w0 }, 0, 0, 0, "Gather")); break;
        }
        return list;
    }

    // The oracle: the rule entry points called as the runtime calls them, with no MatchCommand involved.
    private static string Ai216Direct(MatchState s, MatchCommand c)
    {
        int t = c.seat, id = c.ids.Length > 0 ? c.ids[0] : 0;
        switch (c.kind)
        {
            case MatchCommandKind.Issue: return FirstMatchSimulation.Issue(s, t, id, c.extra, c.x, c.y, c.target);
            case MatchCommandKind.IssueGroup: return FirstMatchSimulation.IssueGroup(s, t, c.ids, c.extra, c.x, c.y, out _, c.target);
            case MatchCommandKind.Build: return FirstMatchSimulation.TryBuild(s, t, id, c.extra, c.x, c.y, out _);
            case MatchCommandKind.BuildWallLine: return FirstMatchWalls.TryBuildWallLine(s, t, id, c.x, c.y, c.x2, c.y2, out _, out _);
            case MatchCommandKind.QueueBuild: return FirstMatchBuildQueue.TryQueue(s, t, id, new List<int>(c.ids).GetRange(1, c.ids.Length - 1), out _);
            case MatchCommandKind.CancelFoundation: return FirstMatchSimulation.CancelFoundation(s, t, id, out _);
            case MatchCommandKind.Demolish: return FirstMatchSimulation.TryDemolish(s, t, id, out _);
            case MatchCommandKind.Dismiss: return FirstMatchSimulation.TryDismiss(s, t, c.ids, out _);
            case MatchCommandKind.Train: return FirstMatchTroops.Train(s, t, id, c.extra, out _);
            case MatchCommandKind.CancelNewest: return FirstMatchTroops.CancelNewest(s, t, id, out _);
            case MatchCommandKind.ScoutTrain: return FirstMatchScout.Train(s, t);
            case MatchCommandKind.ScoutCancel: return FirstMatchScout.CancelNewest(s, t);
            case MatchCommandKind.UpgradeHall: return FirstMatchProgression.UpgradeHall(s, t, out _);
            case MatchCommandKind.Research: return FirstMatchProgression.StartResearch(s, t, id, c.extra, out _);
            case MatchCommandKind.UpgradeStructure: return FirstMatchWalls.StartUpgrade(s, t, id, out _);
            case MatchCommandKind.UpgradeAll: return FirstMatchWalls.StartBulkUpgrade(s, t, (Role)c.target, out _);
            case MatchCommandKind.RallySet: return FirstMatchRally.TrySet(s, t, id, c.x, c.y, out _);
            case MatchCommandKind.RallyClear: return FirstMatchRally.Clear(s, t, id, out _);
            case MatchCommandKind.HeroCast: return FirstMatchHeroes.TryCast(s, t, id, c.x, c.y, out _);
            default: return FirstMatchAbilities.TryCast(s, t, id, out _);
        }
    }

    private static string Ai216Run(string label, MatchState viaApply, MatchState direct, out int accepted, out int rejected)
    {
        accepted = 0; rejected = 0; Equal(JsonUtility.ToJson(direct), JsonUtility.ToJson(viaApply), "command_data " + label + ": same start");
        string chain = "";
        for (int tick = 0; tick < 1500; tick++)
        {
            foreach (int seat in new[] { 0, 1 })
                foreach (var c in Ai216Script(direct, tick, seat))
                {
                    string r1 = Ai216Direct(direct, c), r2 = FirstMatchCommands.Apply(viaApply, c);
                    Equal(r1, r2, "command_data " + label + ": notice of " + c.kind + " at tick " + tick);
                    if (r1.Length == 0) accepted++; else rejected++;
                }
            FirstMatchSimulation.Step(direct); FirstMatchSimulation.Step(viaApply);
            // The pin predates two seats and Elf ambush. Project only their default values out of the historical trace.
            string h1 = Sha256Hex(StripDefaultElfAmbush(JsonUtility.ToJson(direct).Replace(Ai136DefaultStyle, "").Replace(Ai222DefaultTwoSeats, "").Replace(Ai353bDefaultMemory, "")));
            string h2 = Sha256Hex(StripDefaultElfAmbush(JsonUtility.ToJson(viaApply).Replace(Ai136DefaultStyle, "").Replace(Ai222DefaultTwoSeats, "").Replace(Ai353bDefaultMemory, "")));
            if (h1 != h2) { True(false, "command_data " + label + ": per-tick SHA-256 differs at tick " + (tick + 1)); break; }
            chain = Sha256Hex(chain + h1);
        }
        return chain.Substring(0, 16);
    }
}
