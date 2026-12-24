using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-304 idle_workers: workers never gather by themselves (a trained worker and a finished builder stay Idle, a resource rally still gathers), ALL IDLE TO WORK
// sends every idle worker and no busy one by the documented split, SPLIT of three is one each, and the computer still runs its economy.
public static partial class FirstMatchFixtureVerifier
{
    static MatchState IdleArena(int gold, int wood, int stone, int idle)
    {
        var s = Skirmish(); s.bank[0] = gold; s.bank[1] = wood; s.bank[2] = stone;
        ExploreStartDeposits(s); // AI-446: on this map the start gold mine is unexplored at the start, and SEND IDLE then leaves gold out
        var hall = FirstMatchSimulation.Find(s, 1); string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Worker);
        foreach (int id in new[] { 2, 3, 4 }) FirstMatchSimulation.Find(s, id).order = id - 2 < idle ? "Idle" : "Move";
        for (int i = 3; i < idle; i++) FirstMatchSimulation.Add(s, 90 + i, 0, kind, hall.x + i - 3, hall.y + 3, FirstMatchRaces.SpawnHp(kind));
        return s;
    }

    static string IdleSplit(MatchState s, int queuedGold = 0, int queuedWood = 0)
    {
        var c = new int[3]; foreach (var o in FirstMatchWorkers.PlanIdle(s, 0, queuedGold, queuedWood)) c[o.Resource]++;
        return c[0] + "/" + c[1] + "/" + c[2];
    }

    static void VerifyIdleWorkers(System.Text.StringBuilder keys)
    {
        // 1. A trained worker stays Idle; a rally on a resource is an explicit order and still gathers.
        var t = Skirmish(); True(TrainWorkerOnce(t).order == "Idle", "idle_workers: a trained worker stays idle");
        var r = Skirmish(); var hall = FirstMatchSimulation.Find(r, 1); FirstMatchSimulation.DepositFor(r, 0, 0, out int gx, out int gy);
        Equal("", FirstMatchRally.TrySet(r, 0, hall.id, gx, gy, out var why), "idle_workers: a gold rally " + why);
        var g = TrainWorkerOnce(r); True(g.order == "Gather" && g.resource == 0, "idle_workers: the rally worker gathers gold");

        // 2. A builder ends Idle, whether it was idle or gathering before.
        foreach (string was in new[] { "Idle", "Gather" })
        {
            var b = BuildArena(1000, 1000); var w = FirstMatchSimulation.Find(b, 2); w.order = was; w.resource = 1;
            int bx = -1, by = -1;
            for (int x = 10; x < 40 && bx < 0; x++) for (int y = 14; y < 30 && bx < 0; y++) if (FirstMatchPlacement.Check(b, FirstMatchRaces.Farm, x, y).Length == 0) { bx = x; by = y; }
            Equal("", BuildTry(b, 2, FirstMatchRaces.Farm, bx, by, out why), "idle_workers: the worker builds " + why);
            for (int i = 0; i < 4000 && b.buildings.Exists(v => v.order == "Building"); i++) FirstMatchSimulation.Step(b, NoThink);
            False(b.buildings.Exists(v => v.order == "Building"), "idle_workers: the Farm is finished");
            True(w.order == "Idle", "idle_workers: a builder that was " + was + " ends idle, got " + w.order);
        }

        // 3. The split. demand (160, 120, 80) - bank - 40 per worker on the resource; ties gold, wood, stone.
        Equal("2/1/1", IdleSplit(IdleArena(45, 55, 20, 4)), "idle_workers: the opening bank");
        Equal("0/3/0", IdleSplit(IdleArena(500, 0, 500, 3)), "idle_workers: only wood is short");
        Equal("0/0/3", IdleSplit(IdleArena(500, 500, 0, 3)), "idle_workers: only stone is short");
        Equal("1/0/0", IdleSplit(IdleArena(160, 120, 80, 1)), "idle_workers: a full tie goes to gold");
        Equal("0/1/0", IdleSplit(IdleArena(160, 120, 80, 1), 0, 50), "idle_workers: queued wood cost raises wood");
        var on = IdleArena(45, 55, 20, 1); foreach (int id in new[] { 3, 4 }) { var w = FirstMatchSimulation.Find(on, id); w.order = "Gather"; w.resource = 0; }
        Equal("0/1/0", IdleSplit(on), "idle_workers: the workers already on gold count (115 - 80 < 65)");
        var q = IdleArena(160, 120, 80, 1); var qh = FirstMatchSimulation.Find(q, 1); q.bank[0] = 160 + 60;
        Equal("", FirstMatchTroops.Train(q, 0, qh.id, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(q, 0), Role.Worker), out _), "idle_workers: a worker is queued");
        q.bank[1] = 121; Equal("1/0/0", IdleSplit(q), "idle_workers: the queued worker's gold cost counts");

        // 4. The button's orders: every idle worker starts gathering, no busy one changes; nothing idle means no button.
        var all = IdleArena(45, 55, 20, 6); var wood = FirstMatchSimulation.Find(all, 4); wood.order = "Gather"; wood.resource = 1; var mover = FirstMatchSimulation.Find(all, 3); mover.order = "Move";
        var plan = FirstMatchWorkers.PlanIdle(all, 0); Equal(4, plan.Count, "idle_workers: the four idle workers are planned");
        string busy = JsonUtility.ToJson(wood) + JsonUtility.ToJson(mover);
        foreach (var c in FirstMatchWorkers.IdleOrders(plan, out _)) Equal("", FirstMatchCommands.Apply(all, c), "idle_workers: the order is accepted");
        foreach (var o in plan) { var w = FirstMatchSimulation.Find(all, o.Worker); True(w.order == "Gather" && w.resource == o.Resource, "idle_workers: worker " + o.Worker + " gathers as planned"); }
        Equal(busy, JsonUtility.ToJson(wood) + JsonUtility.ToJson(mover), "idle_workers: busy workers are left alone");
        Equal(0, FirstMatchWorkers.PlanIdle(all, 0).Count, "idle_workers: nobody is idle afterwards");
        False(FirstMatchHud.ShowIdleWork(0, true), "idle_workers: hidden with no idle worker"); False(FirstMatchHud.ShowIdleWork(2, false), "idle_workers: hidden after the match"); True(FirstMatchHud.ShowIdleWork(1, true), "idle_workers: shown with an idle worker");
        Equal("4 workers: 2 gold, 1 wood, 1 stone", FirstMatchWorkers.SplitText(2, 1, 1), "idle_workers: toast"); Equal("1 worker: 1 wood", FirstMatchWorkers.SplitText(0, 1, 0), "idle_workers: toast for one");
        foreach (var v in new[] { new Vector2Int(412, 915), new Vector2Int(360, 640), new Vector2Int(320, 568) })
        {
            var h = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); var row = FirstMatchHud.AwarenessRow(h); var slot = FirstMatchHud.AwarenessSlot(row, 0);
            True(v.x < 360 || slot.width * h.Scale >= 47.99f && slot.height * h.Scale >= 47.99f, "idle_workers: the button is 48 dp at " + v.x); // AI-433: seven buttons do not fit 320 at 48 dp
            True(v.x < 360 || LabelFits(FirstMatchHud.IdleWorkText(slot.width, FirstMatchHud.FontUnits(h.Scale)), slot, FirstMatchHud.FontUnits(h.Scale)), "idle_workers: the label fits at " + v.x);
            if (v.x == 412) Equal(FirstMatchHud.IdleWorkShortLabel, FirstMatchHud.IdleWorkText(slot.width, FirstMatchHud.FontUnits(h.Scale)), "idle_workers: the short label at 412 px, the row also holds the group places");
            True(!slot.Overlaps(h.Bottom) && !slot.Overlaps(h.AlertBtn) && !slot.Overlaps(h.Toast) && FirstMatchHud.GroupSlot(row, 3).xMax <= row.xMax + .01f, "idle_workers: clear of the card, minimap strip, alert and toast at " + v.x);
        }

        // 5. SPLIT: three workers go one each (was three on gold); the toast counts are the real shares.
        var sp = IdleArena(300, 300, 300, 3); var ids = new[] { 2, 3, 4 };
        Equal("1,1,1", string.Join(",", FirstMatchWorkers.SplitCounts(sp, ids)), "idle_workers: split of three is planned one each");
        Equal("", FirstMatchSimulation.IssueGroup(sp, 0, ids, FirstMatchWorkers.Split, 0, 0, out why), "idle_workers: split accepted " + why);
        for (int i = 0; i < 3; i++) { var w = FirstMatchSimulation.Find(sp, ids[i]); True(w.order == "Gather" && w.resource == i, "idle_workers: worker " + ids[i] + " takes resource " + i + ", got " + w.order + " " + w.resource); }

        // 6. The computer's workers do not depend on the player rule: it grows to 6+ workers and they all gather or build.
        const int computer = FirstMatchRaces.ComputerTeam; var m = Ai135Passive(MatchSetup.Human, MatchSetup.Normal); var home = m.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        List<MatchUnit> Theirs() => m.units.FindAll(u => u.team == computer && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
        while (m.tick < 9000 && m.outcome.Length == 0 && (Theirs().Count < 6 || m.tick % 20 != 1)) { FirstMatchSimulation.Step(m); home.hp = FirstMatchProgression.MaxHp(m, home); }
        var theirs = Theirs(); True(theirs.Count >= 6, "idle_workers: the computer reaches 6 workers, has " + theirs.Count);
        True(theirs.TrueForAll(u => u.order == "Gather" || u.order == "Build" || u.order == "Attack") && theirs.Exists(u => u.order == "Gather"), "idle_workers: and they work: " + string.Join(",", theirs.ConvertAll(u => u.order)));

        keys.Append(" idle_workers=1");
    }
}
