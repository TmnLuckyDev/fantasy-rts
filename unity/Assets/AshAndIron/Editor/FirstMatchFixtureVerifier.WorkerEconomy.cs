using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-369 worker_auto_gather (AI-304: a worker trained with no rally stays idle), a rally on a deposit makes a trained worker gather it,
// and SPLIT deals the selected workers over gold, wood and stone by id. Offline sim; the Quantum mirror is held by world parity.
public static partial class FirstMatchFixtureVerifier
{
    static MatchUnit TrainWorkerOnce(MatchState s)
    {
        var hall = FirstMatchSimulation.Find(s, 1); string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Worker);
        s.bank[0] = s.bank[1] = s.bank[2] = 1000; int first = s.nextId;
        Equal("", FirstMatchTroops.Train(s, 0, hall.id, kind, out _), "worker_auto_gather: the worker is queued");
        for (int t = 0; t < 400 && s.nextId == first; t++) FirstMatchSimulation.Step(s, NoThink);
        var made = s.units.Find(u => u.id >= first && u.team == 0 && u.kind == kind); True(made != null, "worker_auto_gather: the worker spawned"); return made;
    }

    static void VerifyWorkerAutoGather(System.Text.StringBuilder keys)
    {
        // 1. AI-304: a trained worker stays Idle whatever the others are doing (user decision 2026-12-20; this replaces the AI-369 spawn auto-gather checks).
        var s = Skirmish(); for (int i = 0; i < 3; i++) { var w = FirstMatchSimulation.Find(s, 2 + i); w.order = "Gather"; w.resource = i < 2 ? 0 : 1; }
        var a = TrainWorkerOnce(s);
        True(a.order == "Idle", "worker_auto_gather: a trained worker stays idle, got " + a.order); // AI-304

        // 2. A rally on a deposit makes a trained worker gather it; any other rally still walks.
        var r1 = Skirmish(); var terrain = FirstMatchTerrain.Of(r1); var hall = FirstMatchSimulation.Find(r1, 1); int fx = -1, fy = -1, bestD = int.MaxValue;
        for (int y = 0; y < terrain.Height; y++) for (int x = 0; x < terrain.Width; x++)
        { if (FirstMatchDeposits.TileResource(r1, x, y) != 1) continue; int d = (x - hall.x) * (x - hall.x) + (y - hall.y) * (y - hall.y); if (d < bestD) { bestD = d; fx = x; fy = y; } }
        True(fx >= 0 && !FirstMatchTerrain.IsPassable(r1, fx, fy), "worker_auto_gather: a tree cell is not walkable");
        Equal("", FirstMatchRally.TrySet(r1, 0, hall.id, fx, fy, out var why), "worker_auto_gather: a deposit rally is accepted " + why);
        var g = TrainWorkerOnce(r1);
        True(g.order == "Gather" && g.resource == 1 && g.cooldown == FirstMatchDeposits.Key(fx, fy) + 1, "worker_auto_gather: the rally worker gathers that tree");
        var r2 = Skirmish(); var hall2 = FirstMatchSimulation.Find(r2, 1); int px = -1, py = -1;
        for (int y = hall2.y - 6; y <= hall2.y + 6 && px < 0; y++) for (int x = hall2.x - 6; x <= hall2.x + 6; x++) if (FirstMatchTerrain.IsPassable(r2, x, y) && FirstMatchWorkers.ResourceAt(r2, 0, x, y, out _) < 0 && (System.Math.Abs(x - hall2.x) > 3 || System.Math.Abs(y - hall2.y) > 3)) { px = x; py = y; break; }
        Equal("", FirstMatchRally.TrySet(r2, 0, hall2.id, px, py, out _), "worker_auto_gather: a plain rally is accepted");
        var m = TrainWorkerOnce(r2); True(m.order == "Move" && m.targetX == px && m.targetY == py, "worker_auto_gather: a plain rally still walks");

        // 3. SPLIT: six workers go 3 gold, 2 wood, 1 stone by id, whatever the order of the ids in the command.
        var sp = Skirmish(); var ids = new List<int> { 2, 3, 4 }; string wk = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(sp, 0), Role.Worker); var h = FirstMatchSimulation.Find(sp, 1);
        for (int i = 0; i < 3; i++) { var nu = FirstMatchSimulation.Add(sp, 90 + i, 0, wk, h.x + 1 + i, h.y + 2, FirstMatchRaces.SpawnHp(wk)); ids.Add(nu.id); }
        var sp2 = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(sp)); var rev = new List<int>(ids); rev.Reverse();
        Equal("", FirstMatchSimulation.IssueGroup(sp, 0, ids.ToArray(), FirstMatchWorkers.Split, 0, 0, out why), "worker_auto_gather: split accepted " + why);
        Equal("", FirstMatchSimulation.IssueGroup(sp2, 0, rev.ToArray(), FirstMatchWorkers.Split, 0, 0, out why), "worker_auto_gather: split accepted in reverse " + why);
        int[] counts = new int[3]; foreach (var id in ids) { var u = FirstMatchSimulation.Find(sp, id); True(u.order == "Gather", "worker_auto_gather: split worker gathers"); counts[u.resource]++; }
        True(counts[0] == 3 && counts[1] == 2 && counts[2] == 1, "worker_auto_gather: 3 gold, 2 wood, 1 stone, got " + counts[0] + "/" + counts[1] + "/" + counts[2]);
        for (int i = 0; i < 6; i++) True(FirstMatchSimulation.Find(sp, ids[i]).resource == (i < 3 ? 0 : i < 5 ? 1 : 2), "worker_auto_gather: the lowest ids take gold first");
        Equal(JsonUtility.ToJson(sp), JsonUtility.ToJson(sp2), "worker_auto_gather: split does not depend on the id order in the command");
        var many = new List<MatchUnit>(); for (int i = 0; i < 10; i++) many.Add(new MatchUnit { id = i + 1 });
        var share = FirstMatchWorkers.Share(many, _ => false, r => FirstMatchWorkers.SplitUseful[r]);
        True(share[0].Count == 4 && share[1].Count == 3 && share[2].Count == 3, "worker_auto_gather: workers beyond 7 go round-robin gold, wood, stone");
        var hard = Skirmish(); FirstMatchSimulation.Add(hard, 99, 0, "Footman", 5, 5, 40); Equal(FirstMatchSimulation.GroupNotWorker, Why(hard, new[] { 2, 99 }), "worker_auto_gather: a soldier in the group refuses the split");
        keys.Append(" worker_auto_gather=1");
    }

    static string Why(MatchState s, int[] ids) { FirstMatchSimulation.IssueGroup(s, 0, ids, FirstMatchWorkers.Split, 0, 0, out var why); return why; }
}
