using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-382 group_spacing: a group Move gives slots with a free cell between any two (up to 12 units; up to 24 no shared edge), the group arrives spread like that, a move
// into the First Land passage still completes, a single unit ends on the tapped cell and the same input gives the same state. The Quantum mirror (WorldSim.Spaced) is held by world parity.
public static partial class FirstMatchFixtureVerifier
{
    static int[] SpacingIds(int n) { var ids = new int[n]; for (int i = 0; i < n; i++) ids[i] = 100 + i; return ids; }

    // n Footmen in two columns west of the middle, ordered as one group; steps until all are Idle.
    static MatchState SpacingRun(int n, string order, int x, int y, string label)
    {
        var s = Arena(); s.nextId = 200;
        for (int i = 0; i < n; i++) Unit(s, 100 + i, 0, "Footman", 9 + i % 2, 7 + i / 2);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, SpacingIds(n), order, x, y, out var reason), label + ": accepted"); Equal("", reason, label + ": no reason");
        for (int t = 0; t < 900 && s.units.Exists(u => u.id >= 100 && u.order != "Idle"); t++) FirstMatchSimulation.Step(s, NoThink);
        foreach (int id in SpacingIds(n)) Equal("Idle", FirstMatchSimulation.Find(s, id).order, label + ": #" + id + " arrives");
        return s;
    }

    // wide: no two within one cell (diagonals included); otherwise no two share an edge or a cell.
    static void SpacingApart(MatchState s, int n, bool wide, string label)
    {
        for (int i = 0; i < n; i++)
        for (int j = 0; j < i; j++)
        {
            var a = FirstMatchSimulation.Find(s, 100 + i); var b = FirstMatchSimulation.Find(s, 100 + j);
            int dx = Math.Abs(a.x - b.x), dy = Math.Abs(a.y - b.y);
            True(wide ? Math.Max(dx, dy) >= 2 : dx + dy >= 2, label + ": #" + a.id + " " + a.x + "," + a.y + " too close to #" + b.id + " " + b.x + "," + b.y);
        }
    }

    static void VerifyGroupSpacing(System.Text.StringBuilder keys)
    {
        var six = SpacingRun(6, "Move", 23, 13, "group_spacing 6");
        SpacingApart(six, 6, true, "group_spacing 6");
        Equal(JsonUtility.ToJson(six), JsonUtility.ToJson(SpacingRun(6, "Move", 23, 13, "group_spacing 6 again")), "group_spacing: the same input gives the same state");
        SpacingApart(SpacingRun(6, "Advance", 23, 13, "group_spacing advance"), 6, true, "group_spacing advance");
        SpacingApart(SpacingRun(12, "Move", 23, 13, "group_spacing 12"), 12, true, "group_spacing 12");
        SpacingApart(SpacingRun(20, "Move", 23, 13, "group_spacing 20"), 20, false, "group_spacing 20");
        var narrow = SpacingRun(12, "Move", 17, 12, "group_spacing passage");
        var cells = new HashSet<int>(); foreach (int id in SpacingIds(12)) { var u = FirstMatchSimulation.Find(narrow, id); cells.Add(u.y * 100 + u.x); True(FirstMatchPath.Distance(u.x, u.y, 17, 12) <= FirstMatchSimulation.GroupSlotSteps + 1, "group_spacing passage: #" + id + " ends near the passage"); }
        Equal(12, cells.Count, "group_spacing passage: distinct cells");
        var one = SpacingRun(1, "Move", 23, 13, "group_spacing single"); var lone = FirstMatchSimulation.Find(one, 100);
        True(lone.x == 23 && lone.y == 13, "group_spacing: a single unit ends on the tapped cell, got " + lone.x + "," + lone.y);
        keys.Append(" group_spacing=1");
    }
}
