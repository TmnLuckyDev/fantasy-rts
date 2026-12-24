using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-370 hud_flow: fixed core slots (Move, Stop, Attack never move), the 300 g purchase confirm, multi-placement with STOP BUILDING and the
// out-of-resource end, double-tap by kind, and a unit tap that closes an open building menu. Presentation and input only; every build is one sim command.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHudFlow(System.Text.StringBuilder keys)
    {
        // 1. Core slots: ATTACK 4, MOVE 6 and STOP 7 on workers, army and both mixed tabs; slot 3 is the contextual slot (tab, SPLIT, REPAIR, MORE).
        var s = CardArena(); string A = FirstMatchCommandCard.Attack, M = FirstMatchCommandCard.Move, S = FirstMatchCommandCard.Stop;
        void Core(CommandCard k, string tag) { Equal(A + "|" + M + "|" + S, k.Slots[4] + "|" + k.Slots[6] + "|" + k.Slots[7], "hud_flow: core slots on " + tag); }
        Core(CardOf(s, Ctx(2)), "one worker"); Core(CardOf(s, Ctx(2, 3, 4)), "three workers"); Core(CardOf(s, Ctx(5, 6, 51, 52)), "army");
        var mixed = new CardContext { Selection = L(2, 3, 5, 6) }; var mk = CardOf(s, mixed); Core(mk, "mixed (" + mk.Tab + " tab)");
        mixed.Tab = FirstMatchCommandCard.TabType(mk.Slots[3]); Core(CardOf(s, mixed), "mixed (flipped tab)");
        var scout = CardOf(s, Ctx(50)); Equal(M + "|" + S + "|", scout.Slots[6] + "|" + scout.Slots[7] + "|" + scout.Slots[4], "hud_flow: a scout keeps MOVE and STOP in 6 and 7 and has no ATTACK");
        var two = CardOf(s, Ctx(2, 3)); Equal("MORE", two.Slots[3], "hud_flow: MORE is always slot 3 for two workers"); True(two.MoreMark && FirstMatchCommandCard.Label(s, Ctx(2, 3), two, "MORE") == "MORE •", "hud_flow: MORE carries a mark when SPLIT applies");
        var one = CardOf(s, Ctx(2)); Equal("MORE", one.Slots[3], "hud_flow: one worker keeps MORE in slot 3"); False(one.MoreMark, "hud_flow: and no mark with nothing contextual");
        var page2 = CardOf(s, new CardContext { Selection = L(2, 3), Confirm = "more" }); Equal("SPLIT", page2.Slots[0], "hud_flow: SPLIT is in the first slot of the MORE page"); True(page2.Has("DISMISS") && !page2.Has(A), "hud_flow: DISMISS stays, ATTACK is not on the page");
        s.units.Find(u => u.id == 1).hp = 1000; var rep = CardOf(s, Ctx(2));
        Equal("MORE", rep.Slots[3], "hud_flow: REPAIR never takes slot 3"); True(rep.MoreMark, "hud_flow: MORE is marked for REPAIR"); Core(rep, "a worker with REPAIR up");
        var rp = CardOf(s, new CardContext { Selection = L(2, 3), Confirm = "more" }); Equal("REPAIR,SPLIT", rp.Slots[0] + "," + rp.Slots[1], "hud_flow: REPAIR and SPLIT fill the first MORE slots in order");
        var hallU = FirstMatchSimulation.Find(s, 1); var smart = FirstMatchPointer.Resolve(s, L(2), hallU.x, hallU.y, hallU, false); Equal(PointerOrderKind.Repair, smart.Kind, "hud_flow: a tap on the damaged Hall with a worker selected repairs it directly");

        // 2. The 300 g confirm: the first tap names the price, the second inside 2 s buys, a later one asks again; cheap units never ask.
        string hero = FirstMatchRaces.AldrenTheWarden, pend = ""; float until = -1f;
        True(FirstMatchTroops.GoldCost(hero) >= 300 && FirstMatchCommandCard.NeedsConfirm(hero) && !FirstMatchCommandCard.NeedsConfirm(FirstMatchRaces.Footman), "hud_flow: a hero needs the confirm, a Footman does not");
        False(FirstMatchCommandCard.BuyTap(hero, 10f, ref pend, ref until), "hud_flow: the first tap only asks");
        Equal("Tap again to buy Aldren the Warden (" + FirstMatchTroops.GoldCost(hero) + "g)", FirstMatchCommandCard.ConfirmText(hero), "hud_flow: the confirm text names the unit and price");
        True(FirstMatchCommandCard.BuyTap(hero, 11.9f, ref pend, ref until), "hud_flow: the second tap inside 2 s buys");
        False(FirstMatchCommandCard.BuyTap(hero, 20f, ref pend, ref until), "hud_flow: it asks again after a buy"); False(FirstMatchCommandCard.BuyTap(hero, 22.1f, ref pend, ref until), "hud_flow: the confirm expires after 2 s");
        True(FirstMatchCommandCard.BuyTap(FirstMatchRaces.Footman, 30f, ref pend, ref until), "hud_flow: a cheap unit buys on one tap");
        var hs = BuildArena(500, 500); hs.bank[0] = 2000; var hall = FirstMatchSimulation.Find(hs, 1); hall.order = "Ready"; // the Runtime path: a Train through the card needs no Hall level for the first tap
        using (var p = new InputProbe(hs))
        {
            p.Set("selected", 1); p.Call("RefreshCard"); int gold = hs.bank[0], queued = hall.queued;
            p.Call("Train", hero); Equal(hero, p.Get<string>("buyPending"), "hud_flow: Train arms the confirm"); Equal(gold, hs.bank[0], "hud_flow: the first tap spends nothing"); Equal(queued, hall.queued, "hud_flow: and queues nothing");
            p.Set("buyUntil", -1f); p.Call("Train", hero); Equal(hero, p.Get<string>("buyPending"), "hud_flow: an expired confirm asks again");
            p.Call("Train", hero); Equal("", p.Get<string>("buyPending"), "hud_flow: the second tap goes through to the rules");
            p.Call("Train", FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(hs, 0), Role.Worker)); Equal("", p.Get<string>("buyPending"), "hud_flow: a worker never asks"); True(hs.bank[0] < gold || hall.queued > queued, "hud_flow: the worker is bought on one tap");
        }

        // 3. Multi-placement: three taps place three Farms with no confirm, the card stays on STOP BUILDING, then STOP ends it.
        var bs = BuildArena(1000, 1000); var cells = new List<Vector2Int>();
        for (int x = 10; x < 40 && cells.Count < 5; x += 4) for (int y = 14; y < 30 && cells.Count < 5; y += 4) if (FirstMatchPlacement.Check(bs, FirstMatchRaces.Farm, x, y).Length == 0) cells.Add(new Vector2Int(x, y));
        Equal(5, cells.Count, "hud_flow: five legal Farm cells found");
        using (var p = new InputProbe(bs))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Farm, cells[0].x, cells[0].y);
            int farms0 = bs.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm).Count, wood = bs.bank[1];
            var hallCell = FirstMatchSimulation.Find(bs, 1); p.Call("PlacementTap", hallCell.x, hallCell.y); // the Hall's own cell: invalid, nothing is placed and placement stays up
            Equal(farms0, bs.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm).Count, "hud_flow: an invalid cell places nothing"); True(placing.Active && p.Get<string>("ghostReason") != null, "hud_flow: placement stays up after an invalid tap");
            for (int i = 0; i < 3; i++) { p.Call("PlacementTap", cells[i].x, cells[i].y); (p.Get<Action>("pendingPlacementUpdate"))?.Invoke(); }
            Equal(farms0 + 3, bs.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm).Count, "hud_flow: three taps place three Farms with no confirm tap"); Equal(3, p.Get<int>("placedCount"), "hud_flow: the counter reads 3"); True(placing.Active, "hud_flow: placement is still active");
            True(bs.bank[1] == wood - 3 * FirstMatchTroops.BuildWood(FirstMatchRaces.Farm), "hud_flow: each Farm is paid once");
            p.Call("RefreshCard"); var card = p.Get<CommandCard>("card");
            Equal("placing", card.State, "hud_flow: the card is the placing card"); Equal(FirstMatchCommandCard.StopBuilding, card.Slots[4], "hud_flow: STOP BUILDING"); Equal(1, card.LowerCols, "hud_flow: one wide button");
            Equal("Placing Farm · 3 placed · press, drag, lift to build. Two fingers move the map.", card.Hint, "hud_flow: the status line");
            var owners = new HashSet<int>(); foreach (var b in bs.buildings) if (b.kind == FirstMatchRaces.Farm && b.order == "Building") owners.Add(FirstMatchPlacement.WaitingBuilder(bs, b.id) > 0 ? FirstMatchPlacement.WaitingBuilder(bs, b.id) : bs.units.Find(u => u.order == "Build" && u.work == b.id)?.id ?? 0);
            True(owners.Contains(2) && !owners.Contains(0), "hud_flow: the selected worker builds the placed Farms (active or queued)");
            p.Call("CardTap", FirstMatchCommandCard.StopBuilding); False(placing.Active, "hud_flow: STOP BUILDING ends placement"); Equal(farms0 + 3, bs.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm).Count, "hud_flow: and keeps the Farms");
        }
        var src = RuntimeSource(); True(Between(src, "void BuildTileTap(", "void ConfirmHallTap()").Contains("buildInfoKind=kind;"), "hud_flow: a tile tap only opens the information"); // AI-432

        // 4. Out of a resource: the placement that spends the last Farm's wood ends at once, and a tap with too little ends it with the hint.
        int farmWood = FirstMatchTroops.BuildWood(FirstMatchRaces.Farm);
        var ls = BuildArena(farmWood * 2, 1000);
        using (var p = new InputProbe(ls))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Farm, cells[0].x, cells[0].y);
            p.Call("PlacementTap", cells[0].x, cells[0].y); (p.Get<Action>("pendingPlacementUpdate"))?.Invoke(); True(placing.Active, "hud_flow: one Farm paid, one more is affordable, placement stays");
            p.Call("PlacementTap", cells[1].x, cells[1].y); (p.Get<Action>("pendingPlacementUpdate"))?.Invoke();
            False(placing.Active, "hud_flow: placement ends when the next Farm is unaffordable"); Equal(2, ls.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm && b.order == "Building").Count, "hud_flow: both Farms stand"); True(p.Get<string>("notice").Contains("Need") && p.Get<string>("notice").Contains("wood"), "hud_flow: the hint names the missing resource: " + p.Get<string>("notice"));
        }
        var ns = BuildArena(farmWood - 1, 1000);
        using (var p = new InputProbe(ns))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Farm, cells[0].x, cells[0].y); string before = JsonUtility.ToJson(ns);
            p.Call("PlacementTap", cells[0].x, cells[0].y); False(placing.Active, "hud_flow: a tap with too little wood ends placement"); Equal(before, JsonUtility.ToJson(ns), "hud_flow: and spends nothing"); True(p.Get<string>("notice").Contains("Need 1 wood"), "hud_flow: the hint reads Need 1 wood: " + p.Get<string>("notice"));
        }

        // 5. Double-tap: the second tap on a unit selects every own unit of its kind in view (never the off-screen ones) and issues no order.
        var ds = CardArena(); FirstMatchSimulation.Add(ds, 70, 0, "Footman", 30, 30, FirstMatchRaces.SpawnHp("Footman")); Refog(ds);
        Equal("5,6", string.Join(",", FirstMatchSelection.SameKind(ds, FirstMatchSimulation.Find(ds, 5), u => u.x < 20)), "hud_flow: same-kind in view leaves the off-screen Footman out");
        Equal("5,6,70", string.Join(",", FirstMatchSelection.SameKind(ds, FirstMatchSimulation.Find(ds, 5), u => true)), "hud_flow: and takes it when it is in view");
        using (var p = new InputProbe(ds))
        {
            var f5 = FirstMatchSimulation.Find(ds, 5); string before = JsonUtility.ToJson(ds);
            p.TouchAt(40f, f5.x, f5.y); Equal("5", Sel(p), "hud_flow: a single tap keeps today's behaviour: one unit"); p.TouchAt(40.1f, f5.x, f5.y);
            True(p.Group.Contains(5) && p.Group.Contains(6), "hud_flow: the double-tap selects the Footmen"); Equal(before, JsonUtility.ToJson(ds), "hud_flow: and issues no order");
            var w = FirstMatchSimulation.Find(ds, 2); p.Call("Deselect"); p.TouchAt(50f, w.x, w.y); string beforeW = JsonUtility.ToJson(ds); p.TouchAt(50.1f, w.x, w.y);
            True(p.Group.Contains(2) && p.Group.Contains(3) && p.Group.Contains(4), "hud_flow: a double-tap on a selected worker selects every worker, not an order"); Equal(beforeW, JsonUtility.ToJson(ds), "hud_flow: and the worker takes no Gather, Repair or Return from it");
        }

        // 6. A unit tap closes an open building menu: the sheet, the MORE page, the build sub-card and the site card all give way to the tap.
        var us = CardArena(); Producer(us, 40, 0, "Barracks", 12, 16);
        using (var p = new InputProbe(us))
        {
            p.Set("sheet", SheetKind.Hall); p.Set("tapOnOwnUnit", true); False((bool)p.Ret("SheetTap"), "hud_flow: a sheet tap on a unit goes on to select it"); Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "hud_flow: and the sheet is closed");
            p.Set("sheet", SheetKind.Research); p.Set("tapOnOwnUnit", false); True((bool)p.Ret("SheetTap"), "hud_flow: a tap on the ground only closes the sheet"); Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "hud_flow: ground tap closes it too");
            p.Set("siteSel", 40); p.Set("confirm", "more"); p.Touch(8, 12); Equal(5, p.Selected, "hud_flow: a unit tap with a building's MORE page open selects the unit"); Equal(-1, p.Get<int>("siteSel"), "hud_flow: the building card is gone"); Equal("", p.Get<string>("confirm"), "hud_flow: and the MORE page is closed");
            p.Select(2); p.Set("selected", 2); p.Set("confirm", "more"); p.Set("buildOpen", true); p.Set("workerQueueOpen", true); var w = FirstMatchSimulation.Find(us, 2); p.Touch(w.x, w.y);
            Equal("", p.Get<string>("confirm"), "hud_flow: re-tapping the selected worker closes its MORE page"); False(p.Get<bool>("buildOpen") || p.Get<bool>("workerQueueOpen"), "hud_flow: and its build and queue pages");
            p.Set("sheet", SheetKind.Hall); p.Set("placementSession", 1); var pl = p.Get<FirstMatchPlacement>("placing"); pl.Begin(FirstMatchRaces.Farm, 14, 14); p.Set("tapOnOwnUnit", true); p.Call("SheetTap"); False(pl.Active, "hud_flow: a unit tap with the build sheet open ends the placement it started");
        }
        keys.Append(" hud_flow=1");
    }
}
