using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-249 (Q-23): match_view_seam. The oracle behind IMatchView (OracleMatchView) and IMatchCommandSink (OracleCommandSink) is a pure read and a pure forward:
//  1. a scripted 600-tick First Land match: after every Step the view equals the state field by field (tick, bank, population, outcome, every living unit, every living
//     structure including the headquarters), ascending by id;
//  2. the same orders through OracleCommandSink + FirstMatchCommandQueue and through FirstMatchCommands.Apply on a twin match keep the same state hash at every tick;
//  3. the FX events of a tick come from the snapshots: a unit that lost hp (Hit, exact amount), a unit that vanished (Death), a cooldown that went up (Shot), a foundation
//     that finished (ConstructionDone); a read of the view never changes the state (hash unchanged).
// The marker line has no AI prefix on purpose, so the pin list of the other fixtures is unchanged.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyMatchViewSeam(System.Text.StringBuilder keys)
    {
        var setup = new MatchSetup(); var set = FirstMatchSettings.Defaults();
        var a = FirstMatchSimulation.NewMatch(setup, set); var b = FirstMatchSimulation.NewMatch(setup, set);
        var q = new FirstMatchCommandQueue(); var sink = new OracleCommandSink(q); var view = new OracleMatchView(() => a);
        int done = 0, compared = 0, submitted = 0;
        for (int t = 0; t < 600; t++)
        {
            var orders = new List<MatchOrder>();
            if (t == 2) foreach (var u in a.units) if (u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u)) orders.Add(new MatchOrder((int)MatchCommandKind.Issue, new[] { u.id }, 0, 1, 0, "Gather"));
            if (t == 5) { var army = a.units.FindAll(u => u.team == 0 && u.hp > 0 && !FirstMatchSimulation.IsWorker(u) && !FirstMatchSimulation.IsHeadquarters(u)); orders.Add(new MatchOrder((int)MatchCommandKind.IssueGroup, army.ConvertAll(u => u.id).ToArray(), 24, 13, 0, "Advance")); }
            if (t == 40) foreach (var u in a.units) if (u.team == 1 && u.hp > 0 && !FirstMatchSimulation.IsHeadquarters(u) && !FirstMatchSimulation.IsWorker(u)) orders.Add(new MatchOrder((int)MatchCommandKind.Issue, new[] { u.id }, 20, 13, 0, "Move"));
            foreach (var o in orders)
            {
                sink.Submit(o, (text, reason) => done++); submitted++;
                var c = OracleCommandSink.Of(o); c.seat = 0; c.tick = b.tick; FirstMatchCommands.Apply(b, c); // the twin: the same order straight into the rules
            }
            Equal(orders.Count, q.Pending, "match_view_seam: Submit only queues at tick " + t);
            q.Drain(a); Equal(0, sink.Pending, "match_view_seam: the drain empties the sink");
            FirstMatchSimulation.Step(a); FirstMatchSimulation.Step(b);
            Equal(MatchHash.Compute(b), MatchHash.Compute(a), "match_view_seam: the sink path equals the direct path at tick " + t);
            var before = MatchHash.Compute(a); view.Refresh();
            SameAsState(a, view, t); compared++;
            Equal(before, MatchHash.Compute(a), "match_view_seam: reading the view changes nothing");
        }
        Equal(submitted, done, "match_view_seam: every submitted order calls back once");

        // events from the snapshots: edit the state between two Refresh calls the way a tick would
        var s = FirstMatchSimulation.NewMatch(setup, set); var v = new OracleMatchView(() => s); v.Refresh(); FirstMatchSimulation.Step(s); v.Refresh();
        Equal(0, v.Events.Count, "match_view_seam: an idle tick has no events");
        var fighter = s.units.Find(u => u.team == 0 && !FirstMatchSimulation.IsWorker(u) && !FirstMatchSimulation.IsHeadquarters(u));
        var victim = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsWorker(u));
        var hall = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsHeadquarters(u));
        var gone = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        s.tick++; fighter.cooldown += 5; victim.hp -= 7; hall.hp -= 30; gone.hp = 0; v.Refresh();
        var ev = v.Events; bool shot = false, hit = false, hallHit = false, death = false;
        foreach (var e in ev)
        {
            if (e.Kind == ViewEventKind.Shot && e.Id == fighter.id) shot = true;
            if (e.Kind == ViewEventKind.Hit && e.Id == victim.id && e.Amount == 7) hit = true;
            if (e.Kind == ViewEventKind.Hit && e.Id == hall.id && e.Amount == 30) hallHit = true;
            if (e.Kind == ViewEventKind.Death && e.Id == gone.id && e.Label == gone.kind) death = true;
        }
        True(shot && hit && hallHit && death && ev.Count == 4, "match_view_seam: Shot, Hit, Hit on the headquarters and Death, nothing else (" + ev.Count + " events)");
        var site = new MatchUnit { id = 900, team = 0, hp = 10, x = 3, y = 3, kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Farm), order = "Building" }; s.buildings.Add(site);
        s.tick++; v.Refresh(); site.order = "Ready"; s.tick++; v.Refresh();
        True(ev.Count == 1 && ev[0].Kind == ViewEventKind.ConstructionDone && ev[0].Id == 900, "match_view_seam: a finished foundation is one ConstructionDone");
        s.tick += 5; v.Refresh(); Equal(0, v.Events.Count, "match_view_seam: a skipped tick range only sets the baseline");
        Debug.Log("MATCH_VIEW_SEAM ticks=" + compared + " orders=" + done + " units=" + view.UnitCount + " buildings=" + view.BuildingCount + " finalHash=" + MatchHash.Compute(a).ToString("x16"));
        keys.Append(" match_view_seam=1");
    }

    private static void SameAsState(MatchState s, OracleMatchView v, int t)
    {
        string at = " at tick " + t;
        Equal(s.tick, v.Tick, "match_view_seam: tick" + at);
        for (int seat = 0; seat < 2; seat++)
        {
            for (int r = 0; r < 3; r++) Equal(s.bank[seat * 3 + r], v.Bank(seat, r), "match_view_seam: bank" + at);
            Equal(s.used[seat], v.Used(seat), "match_view_seam: used" + at); Equal(s.reserved[seat], v.Reserved(seat), "match_view_seam: reserved" + at);
        }
        Equal(s.outcome, v.Outcome == ViewOutcome.None ? "" : v.Outcome.ToString(), "match_view_seam: outcome" + at);
        var units = s.units.FindAll(u => u.hp > 0 && !FirstMatchSimulation.IsHeadquarters(u)); units.Sort((x, y) => x.id.CompareTo(y.id));
        var structs = s.buildings.FindAll(u => u.hp > 0); structs.AddRange(s.units.FindAll(u => u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u))); structs.Sort((x, y) => x.id.CompareTo(y.id));
        Equal(units.Count, v.UnitCount, "match_view_seam: unit count" + at); Equal(structs.Count, v.BuildingCount, "match_view_seam: building count" + at);
        for (int i = 0; i < units.Count; i++)
        {
            var u = units[i]; var w = v.Unit(i);
            True(u.id == w.Id && u.team == w.Seat && u.kind == w.Kind && u.x == w.X && u.y == w.Y && u.hp == w.Hp && u.order == w.Order && u.cargo == w.Cargo && u.cargoType == w.CargoType && u.cooldown == w.Cooldown && w.Fx == u.x && w.Fy == u.y, "match_view_seam: unit " + u.id + at);
        }
        for (int i = 0; i < structs.Count; i++)
        {
            var u = structs[i]; var w = v.Building(i);
            True(u.id == w.Id && u.team == w.Seat && u.kind == w.Kind && u.x == w.X && u.y == w.Y && u.hp == w.Hp && u.order == w.Order && u.work == w.Work, "match_view_seam: building " + u.id + at);
        }
    }
}
