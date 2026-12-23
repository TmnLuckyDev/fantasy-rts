using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-408 seat_fairness: in a mirrored match (same race, mirrored orders, two human seats) neither seat is ahead. On every map, gold, wood and stone, single and group
// orders: the first, third and tenth load arrive within 2 ticks of each other. On the file maps (First Land's roster is not mirrored: seat 1 starts with one Blade,
// seat 0 with two) a group Move and a trained worker with a unit on the door cell also leave both seats on mirrored cells.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifySeatFairness(System.Text.StringBuilder keys)
    {
        string[] resources = { "gold", "wood", "stone" };
        var timing = new System.Text.StringBuilder("AI408_SEATS first/third/tenth load ticks seat0:seat1");
        foreach (var map in FirstMatchMaps.Selectable)
        {
            for (int res = 0; res < 3; res++)
                for (int group = 0; group < 2; group++)
                {
                    var a = SeatLoads(map, 0, res, group == 1); var b = SeatLoads(map, 1, res, group == 1);
                    string at = map + " " + resources[res] + (group == 1 ? " group " : " single ");
                    for (int i = 0; i < 3; i++) True(a[i] > 0 && b[i] > 0 && Math.Abs(a[i] - b[i]) <= 2, "seat_fairness: " + at + "load " + i + " seat 0 " + a[i] + " seat 1 " + b[i]);
                    timing.Append(" " + map + "/" + resources[res] + "/" + (group == 1 ? "group " : "single ") + string.Join("/", a) + ":" + string.Join("/", b));
                }
            if (map == FirstMatchSettings.FirstLand) continue;
            SeatMirror(map, "group move", (s, team) =>
            {
                var hall = StartHall(s, 0); int x = hall.x + 10, y = hall.y + 3; while (!FirstMatchTerrain.IsPassable(s, x, y)) x++;
                var to = SeatPoint(s, team, x, y);
                Equal("", FirstMatchSimulation.IssueGroup(s, team, s.units.Where(u => u.team == team && FirstMatchSimulation.IsCombat(u)).Select(u => u.id).OrderBy(i => i).ToArray(), "Move", to.x, to.y, out _), "seat_fairness: the move is taken");
            });
            SeatMirror(map, "training past a held door", (s, team) =>
            {
                var hall = StartHall(s, team); True(FirstMatchSimulation.TryHeroSlot(s, hall, out var door), "seat_fairness: a door cell");
                var w = s.units.Find(u => u.team == team && FirstMatchSimulation.IsWorker(u)); w.x = w.targetX = door.x; w.y = w.targetY = door.y;
                for (int i = 0; i < 1; i++) Equal("", FirstMatchTroops.Train(s, team, hall.id, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), Role.Worker), out _), "seat_fairness: training is taken");
            });
        }
        Debug.Log(timing.ToString());
        keys.Append(" seat_fairness=1");
    }

    static MatchState SeatMatch(string map)
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { opponentRace = MatchSetup.Human, computerSeat1 = false },
            map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
        s.settings.populationCap = 100; s.bank = new[] { 2000, 2000, 2000, 2000, 2000, 2000 };
        return s;
    }

    // Seat 0's cell for seat 0, its point mirror for seat 1 (the file maps).
    static Cell SeatPoint(MatchState s, int team, int x, int y) =>
        team == 0 ? new Cell(x, y) : new Cell(FirstMatchTerrain.Width(s) - 1 - x, FirstMatchMaps.Get(s.settings.map).Height - 1 - y);

    static void SeatMirror(string map, string what, Action<MatchState, int> order)
    {
        var s = SeatMatch(map); order(s, 0); order(s, 1);
        for (int t = 1; t <= 700; t++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            Equal(SeatSide(s, 0), SeatSide(s, 1), "seat_fairness: " + map + " " + what + " tick " + t);
        }
    }

    static string SeatSide(MatchState s, int team) => string.Join(" ", s.units.Where(u => u.team == team && u.hp > 0).Select(u =>
    { var c = SeatPoint(s, team, u.x, u.y); return (int)FirstMatchRaces.RoleOf(u.kind) + "@" + c.x + "," + c.y; }).OrderBy(v => v, StringComparer.Ordinal));

    static int[] SeatLoads(string map, int team, int resource, bool group)
    {
        var s = SeatMatch(map);
        var ids = s.units.Where(u => u.team == team && FirstMatchSimulation.IsWorker(u)).Select(u => u.id).OrderBy(i => i).ToArray();
        FirstMatchSimulation.DepositFor(s, team, resource, out int gx, out int gy);
        int tapped = map == FirstMatchSettings.FirstLand ? 0 : FirstMatchDeposits.Key(gx, gy) + 1;
        if (group) Equal("", FirstMatchSimulation.IssueGroup(s, team, ids, "Gather", resource, 0, out _, tapped), "seat_fairness: the group gather is taken");
        else foreach (var id in ids) Equal("", FirstMatchSimulation.Issue(s, team, id, "Gather", resource, 0, tapped), "seat_fairness: the gather order is taken");
        var result = new[] { -1, -1, -1 }; int[] want = { 1, 3, 10 }; int loads = 0, last = s.bank[team * 3 + resource];
        for (int t = 1; t <= 1500 && result[2] < 0; t++)
        {
            FirstMatchSimulation.Step(s, NoThink);
            int now = s.bank[team * 3 + resource]; loads += (now - last) / FirstMatchSimulation.GatherAmount[resource]; last = now;
            for (int i = 0; i < 3; i++) if (result[i] < 0 && loads >= want[i]) result[i] = t;
        }
        return result;
    }
}
