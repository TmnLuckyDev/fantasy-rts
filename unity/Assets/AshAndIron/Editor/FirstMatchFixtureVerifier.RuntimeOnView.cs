using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-250a: runtime_on_view. The Runtime's reads and orders through the view seam equal the old direct ones, on the oracle:
//  1. orders through IMatchCommandSink (FirstMatchViewBridge.Submit / SubmitBatch of MatchCommand values) keep the state hash of the direct queue at every tick, and the
//     batch results carry the same text, reason and bank readings;
//  2. IdleWorkers / Workers from the view equal FirstMatchSelection's, every 10 ticks of a 400-tick match, after the orders of a Save-style drain (Invalidate);
//  3. TryUnit finds every unit and no other id; Shell(ViewUnit) and Shell(ViewBuilding) carry the state's fields; the oracle view is not "smoothed";
//  4. Supports is true for every kind on the oracle, so the command card is unchanged; a restricted view greys exactly the buttons whose order it cannot apply;
//  5. OrderRejected events become the HUD notice for the local seat only; MatchBackends registers and creates by name.
public static partial class FirstMatchFixtureVerifier
{
    sealed class RestrictedView : IMatchView
    {
        public readonly HashSet<string> Allowed = new HashSet<string>();
        public int Tick => 0; public ViewOutcome Outcome => ViewOutcome.None; public string OutcomeReason => "";
        public int Bank(int seat, int resource) => 0; public int Used(int seat) => 0; public int Reserved(int seat) => 0;
        public int UnitCount => 0; public ViewUnit Unit(int index) => default; public int BuildingCount => 0; public ViewBuilding Building(int index) => default;
        public IReadOnlyList<ViewEvent> Events => new List<ViewEvent>();
        public bool Supports(int orderKind, string extra = "") => Allowed.Contains(orderKind + ":" + extra);
        public int[] Visibility => null; public bool SmoothedPositions => true;
    }

    private static void VerifyRuntimeOnView(System.Text.StringBuilder keys)
    {
        var setup = new MatchSetup(); var set = FirstMatchSettings.Defaults();
        var a = FirstMatchSimulation.NewMatch(setup, set); var b = FirstMatchSimulation.NewMatch(setup, set);
        var qa = new FirstMatchCommandQueue(); var sink = new OracleCommandSink(qa); var qb = new FirstMatchCommandQueue();
        var view = new OracleMatchView(() => a);
        int batches = 0, selChecked = 0, found = 0;
        for (int t = 0; t < 400; t++)
        {
            if (t == 3 || t == 120)
            {
                var ws = a.units.FindAll(u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u)); var ids = ws.ConvertAll(u => u.id).ToArray();
                var hall = a.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
                var cmds = t == 3 ? FirstMatchOrders.Plan("Stop", ids, 0, 0, 0) : FirstMatchOrders.Plan("Move", ids, hall.x + 4, hall.y + 2, 0);
                OrderResult[] viaSink = null; CommandResult[] direct = null;
                sink.SubmitBatch(cmds, rs => viaSink = rs); qb.SubmitBatch(cmds, rs => direct = rs); batches++;
                sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { ids[0] }, 0, 1, 0, "Gather"), (text, reason) => { }); qb.Submit(FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { ids[0] }, 0, 1, 0, "Gather"));
                qa.Drain(a); view.Invalidate(); qb.Drain(b);
                Equal(direct.Length, viaSink.Length, "runtime_on_view: batch result count at tick " + t);
                for (int i = 0; i < direct.Length; i++)
                    True(direct[i].text == viaSink[i].Text && direct[i].reason == viaSink[i].Reason && direct[i].gold == viaSink[i].Gold && direct[i].wood == viaSink[i].Wood && direct[i].stone == viaSink[i].Stone && direct[i].buildings == viaSink[i].Buildings, "runtime_on_view: batch result " + i + " at tick " + t);
                Equal(MatchHash.Compute(b), MatchHash.Compute(a), "runtime_on_view: sink path equals direct path after the drain at tick " + t);
                // a drain outside a Step changes orders without moving the tick: the view must show them after Invalidate
                Equal(Join(FirstMatchSelection.IdleWorkers(a)), Join(FirstMatchViewBridge.IdleWorkers(view)), "runtime_on_view: idle workers after the drain at tick " + t);
            }
            FirstMatchSimulation.Step(a); FirstMatchSimulation.Step(b);
            if (t % 10 == 0)
            {
                view.Refresh();
                Equal(Join(FirstMatchSelection.IdleWorkers(a)), Join(FirstMatchViewBridge.IdleWorkers(view)), "runtime_on_view: idle workers at tick " + t);
                Equal(Join(FirstMatchSelection.Workers(a)), Join(FirstMatchViewBridge.Workers(view)), "runtime_on_view: workers at tick " + t);
                selChecked++;
                for (int i = 0; i < view.UnitCount; i++)
                {
                    var vu = view.Unit(i); var su = a.units.Find(u => u.id == vu.Id);
                    True(FirstMatchViewBridge.TryUnit(view, vu.Id, out var got) && got.Id == vu.Id, "runtime_on_view: TryUnit " + vu.Id);
                    var shell = FirstMatchViewBridge.Shell(vu);
                    True(shell.id == su.id && shell.team == su.team && shell.kind == su.kind && shell.x == su.x && shell.y == su.y && shell.hp == su.hp && shell.order == su.order && shell.cargo == su.cargo && shell.cargoType == su.cargoType && shell.cooldown == su.cooldown, "runtime_on_view: unit shell " + vu.Id);
                    found++;
                }
                for (int i = 0; i < view.BuildingCount; i++)
                {
                    var vb = view.Building(i); var sb = a.buildings.Find(u => u.id == vb.Id) ?? a.units.Find(u => u.id == vb.Id); var shell = FirstMatchViewBridge.Shell(vb);
                    True(shell.id == sb.id && shell.team == sb.team && shell.kind == sb.kind && shell.hp == sb.hp && shell.order == sb.order && shell.work == sb.work, "runtime_on_view: building shell " + vb.Id);
                }
                True(!FirstMatchViewBridge.TryUnit(view, 987654, out _), "runtime_on_view: an unknown id is not found");
                True(!FirstMatchViewBridge.TrySmoothedPosition(view, view.UnitCount > 0 ? view.Unit(0).Id : 0, out _, out _), "runtime_on_view: the oracle view is not smoothed");
            }
        }
        True(ReferenceEquals(view.Visibility, a.humanVisibility) && !view.SmoothedPositions, "runtime_on_view: the fog grid is the state's");
        for (int k = 0; k < 20; k++) True(view.Supports(k, "x") && view.Supports(k), "runtime_on_view: the oracle supports kind " + k);
        var any = new[] { FirstMatchCommandCard.Move, FirstMatchCommandCard.Gold, FirstMatchCommandCard.TrainPeasant, FirstMatchCommandCard.Barracks, FirstMatchCommandCard.Build, FirstMatchCommandCard.Upgrade, FirstMatchCommandCard.Rally, FirstMatchCommandCard.WarCry, FirstMatchCommandCard.Army, FirstMatchCommandCard.TabArmy, FirstMatchCommandCard.Cancel, "" };
        foreach (var id in any) True(FirstMatchViewBridge.CardAllowed(view, id, ""), "runtime_on_view: the oracle card keeps " + id);

        // a restricted rule set: only Move (single and group) and Gather
        var rv = new RestrictedView();
        rv.Allowed.Add((int)MatchCommandKind.Issue + ":Move"); rv.Allowed.Add((int)MatchCommandKind.Issue + ":Gather");
        True(FirstMatchViewBridge.CardAllowed(rv, FirstMatchCommandCard.Move, "") && FirstMatchViewBridge.CardAllowed(rv, FirstMatchCommandCard.Gold, ""), "runtime_on_view: Move and Gather stay enabled");
        foreach (var id in new[] { FirstMatchCommandCard.Barracks, FirstMatchCommandCard.TrainPeasant, FirstMatchCommandCard.Build, FirstMatchCommandCard.Attack, FirstMatchCommandCard.Rally, FirstMatchCommandCard.WarCry, FirstMatchCommandCard.Upgrade, FirstMatchCommandCard.Wall, FirstMatchCommandCard.Dismiss })
            True(!FirstMatchViewBridge.CardAllowed(rv, id, ""), "runtime_on_view: " + id + " is greyed on the restricted view");
        foreach (var id in new[] { FirstMatchCommandCard.Army, FirstMatchCommandCard.TabArmy, FirstMatchCommandCard.Cancel, FirstMatchCommandCard.Select, "" })
            True(FirstMatchViewBridge.CardAllowed(rv, id, ""), "runtime_on_view: " + (id.Length == 0 ? "(empty)" : id) + " sends no order and stays enabled");
        True(!FirstMatchViewBridge.CardAllowed(rv, "FIREBALL", "FIREBALL") && FirstMatchViewBridge.CardAllowed(rv, "FIREBALL", ""), "runtime_on_view: the unit ability slot is an AbilityCast");
        True(FirstMatchViewBridge.OrderOfCard(FirstMatchCommandCard.TrainFootman, "", out var tk, out var te) && tk == MatchCommandKind.Train && te == FirstMatchCommandCard.TrainKind(FirstMatchCommandCard.TrainFootman), "runtime_on_view: a train id names its unit kind");

        // OrderRejected as HUD text, local seat only, the last one wins
        var evs = new List<ViewEvent>
        {
            new ViewEvent { Kind = ViewEventKind.OrderRejected, Seat = 1, Label = "foreign_id" },
            new ViewEvent { Kind = ViewEventKind.Hit, Seat = 0, Label = "not_yet" },
            new ViewEvent { Kind = ViewEventKind.OrderRejected, Seat = 0, Label = "not_yet" },
        };
        Equal(FirstMatchViewBridge.NotAvailableNotice, FirstMatchViewBridge.RejectionNotice(evs, 0), "runtime_on_view: a not_yet rejection of the local seat is the HUD notice");
        Equal("That is not your unit.", FirstMatchViewBridge.RejectionNotice(evs.GetRange(0, 1), 1), "runtime_on_view: a foreign_id rejection text");
        Equal("", FirstMatchViewBridge.RejectionNotice(evs.GetRange(0, 2), 0), "runtime_on_view: another seat's rejection and a Hit show nothing");
        True(FirstMatchViewBridge.ReasonText("r0000ff").Contains("r0000ff"), "runtime_on_view: an unknown reason is named");

        // the backend registry
        MatchBackends.Register("fixture", () => null); True(MatchBackends.Has("fixture") && !MatchBackends.Has("oracle") && MatchBackends.Create("oracle") == null, "runtime_on_view: backends by name, the oracle is the default");
        Debug.Log("RUNTIME_ON_VIEW ticks=400 batches=" + batches + " selection_checks=" + selChecked + " units_found=" + found + " finalHash=" + MatchHash.Compute(a).ToString("x16"));
        keys.Append(" runtime_on_view=1");
    }

    private static string Join(int[] ids) => string.Join(",", ids);
}
