using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-380 touch_flow: a tap that closes the MENU or a sheet never orders; a unit tap with the menu open closes it and selects the unit; the
// double tap is real time (0.35 s, 40 dp) so it holds at 20 and 60 fps; a building body beats an idle unit at its door; a builder goes back to
// its gather job (else auto-gather). Presentation and input rules plus one sim rule (FirstMatchWorkers.FinishBuild, mirrored in WorldSim).
public static partial class FirstMatchFixtureVerifier
{
    static string OrderKey(MatchState s) { var sb = new System.Text.StringBuilder(); foreach (var u in s.units) sb.Append(u.id).Append(u.order).Append(u.targetX).Append(',').Append(u.targetY).Append(';'); return sb.ToString(); }

    public static void RunTouchFlow() { var k = new System.Text.StringBuilder(); VerifyTouchFlow(k); Debug.Log("AI380_TOUCH_FLOW_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyTouchFlow(System.Text.StringBuilder keys)
    {
        // 1. A tap that closes the MENU is used up and orders nothing; the guard also holds the next move for a moment; afterwards a tap orders again.
        var s = CardArena(); var before = OrderKey(s);
        using (var p = new InputProbe(s))
        {
            p.Select(2); p.Set("menuOpen", true);
            True((bool)p.Ret("MenuTapConsumed", false), "touch_flow: a ground tap with the menu open is used up"); False(p.Get<bool>("menuOpen"), "touch_flow: and closes the menu");
            Equal(before, OrderKey(s), "touch_flow: the menu-collapse tap issues no move order");
            p.Call("WorldTapAt", 14, 11, false, false); Equal(before, OrderKey(s), "touch_flow: a move tap right after the collapse is held by the guard");
            p.Set("orderGuardUntil", -1f); p.Call("WorldTapAt", 14, 11, false, false);
            Equal("Move", FirstMatchSimulation.Find(s, 2).order, "touch_flow: once the guard has passed the same tap moves the worker");

            // 2. A unit tap with the menu open closes it and goes on to select that unit, with no order.
            var u = CardArena(); before = OrderKey(u);
            using (var q = new InputProbe(u))
            {
                q.Select(2); q.Set("menuOpen", true);
                False((bool)q.Ret("MenuTapConsumed", true), "touch_flow: a unit tap with the menu open is not used up"); False(q.Get<bool>("menuOpen"), "touch_flow: the menu closes");
                q.Call("WorldTapAt", 8, 12, false, false); Equal(5, q.Selected, "touch_flow: the tapped Footman is selected"); Equal(before, OrderKey(u), "touch_flow: and no order was issued");
                q.Select(2); q.Set("sheet", SheetKind.Hall); q.Set("tapOnOwnUnit", true); False((bool)q.Ret("SheetTap"), "touch_flow: a sheet does the same");
                q.Call("WorldTapAt", 8, 12, false, false); Equal(5, q.Selected, "touch_flow: the sheet unit tap selects it"); Equal(before, OrderKey(u), "touch_flow: with no order");
            }
        }
        var rs = RuntimeSource(); var tile = Between(rs, "void BuildTileTap(", "void ConfirmHallTap()");
        True(tile.Contains("BuildKind(kind);if(placing.Active)CloseSheet();}"), "touch_flow: the build sheet collapses when a card starts placement, so the next map tap places");
        Equal(MenuTap.Swallow, FirstMatchTouchFlow.Menu(true, false), "touch_flow: Menu: ground swallowed"); Equal(MenuTap.CloseAndSelect, FirstMatchTouchFlow.Menu(true, true), "touch_flow: Menu: unit closes and selects"); Equal(MenuTap.Pass, FirstMatchTouchFlow.Menu(false, true), "touch_flow: Menu: closed passes");

        // 3. Double tap in real time at 20 and 60 fps: taps happen at real times, the game sees them on the next frame (slack = one frame).
        foreach (int fps in new[] { 20, 60 })
        {
            float frame = 1f / fps; float Seen(float t) => Mathf.Ceil(t / frame - .0001f) * frame;
            var d = CardArena(); Unit(d, 60, 0, "Footman", 20, 20);
            using (var p = new InputProbe(d))
            {
                p.Set("tapSlack", FirstMatchTouchFlow.Slack(frame)); p.Set("tapPixels", FirstMatchTouchFlow.DoubleTapPixels(420f));
                p.TouchAt(Seen(10.013f), 8, 12); p.TouchAt(Seen(10.013f + .34f), 8, 12); Equal("5,6,60", Sel(p), "touch_flow: a 340 ms double tap selects every Footman at " + fps + " fps");
                p.Call("Deselect"); p.TouchAt(Seen(20.001f), 8, 12); p.TouchAt(Seen(20.001f + .5f), 8, 12); Equal("5", Sel(p), "touch_flow: a 500 ms gap is two single taps at " + fps + " fps");
                p.Select(5); p.TouchAt(Seen(30.02f), 8, 12); p.TouchAt(Seen(30.02f + .25f), 8, 12); Equal("5,6,60", Sel(p), "touch_flow: a double tap on an already selected unit works at " + fps + " fps");
                p.Call("Deselect"); p.TouchAt(Seen(40.02f), 8, 12); p.TouchAt(Seen(40.02f + .3f), 8, 14); Equal("5,6,60", Sel(p), "touch_flow: the second tap on a neighbour of the same kind counts at " + fps + " fps");
            }
        }
        var dt = new FirstMatchDoubleTap(); float px = FirstMatchTouchFlow.DoubleTapPixels(160f); Equal(40f, px, "touch_flow: 40 dp is 40 px at 160 dpi"); Equal(105f, FirstMatchTouchFlow.DoubleTapPixels(420f), "touch_flow: and 105 px at 420 dpi");
        dt.Check(5, new Vector2(100, 300), 1f, "Footman", px); True(dt.Check(5, new Vector2(139, 300), 1.34f, "Footman", px), "touch_flow: 39 px and 340 ms is a double tap");
        dt.Clear(); dt.Check(5, new Vector2(100, 300), 2f, "Footman", px); False(dt.Check(5, new Vector2(141, 300), 2.2f, "Footman", px), "touch_flow: 41 px is not");
        dt.Clear(); dt.Check(5, new Vector2(100, 300), 3f, "Footman", px); False(dt.Check(5, new Vector2(100, 300), 3.4f, "Footman", px), "touch_flow: 400 ms is not");
        dt.Clear(); dt.Check(5, new Vector2(100, 300), 4f, "Footman", px); False(dt.Check(2, new Vector2(100, 300), 4.1f, "Peasant", px), "touch_flow: another kind is not");

        // 4. A tap on a building's body selects the building although an idle unit stands at its door; a moving unit keeps the tap.
        var b = CardArena(); Producer(b, 40, 0, "Barracks", 12, 16); var door = Unit(b, 61, 0, "Footman", 13, 18);
        using (var p = new InputProbe(b))
        {
            p.Touch(13, 17); Equal(40, p.Get<int>("siteSel"), "touch_flow: the Barracks is selected, not the idle Footman at its door"); Equal(-1, p.Selected, "touch_flow: no unit is selected");
            p.Call("Deselect"); door.order = "Move"; p.Touch(13, 17); Equal(61, p.Selected, "touch_flow: a moving unit keeps its tap priority");
            p.Call("Deselect"); door.order = "Idle"; p.Touch(13, 19); Equal(61, p.Selected, "touch_flow: a tap on the unit itself (outside the footprint) selects the unit");
        }
        True(FirstMatchTouchFlow.BuildingOverIdleUnit(b, door, 13, 17)?.id == 40 && FirstMatchTouchFlow.BuildingOverIdleUnit(b, door, 16, 17) == null, "touch_flow: BuildingOverIdleUnit uses the footprint");

        // 5. A builder goes back to its gather job; with none it auto-gathers (not its stale resource).
        var g = BuildArena(1000, 1000); var cells = new List<Vector2Int>();
        for (int x = 10; x < 40 && cells.Count < 2; x += 4) for (int y = 14; y < 30 && cells.Count < 2; y += 4) if (FirstMatchPlacement.Check(g, FirstMatchRaces.Farm, x, y).Length == 0) cells.Add(new Vector2Int(x, y));
        Equal(2, cells.Count, "touch_flow: two legal Farm cells");
        foreach (int id in new[] { 2, 3, 4 }) { var w = FirstMatchSimulation.Find(g, id); w.order = "Gather"; w.resource = 2; w.work = 0; w.cooldown = 0; }
        var w2 = FirstMatchSimulation.Find(g, 2); w2.resource = 1; var w3 = FirstMatchSimulation.Find(g, 3); w3.order = "Idle"; w3.resource = 2; // the Gather workers: 2 on wood, 4 on stone; 3 idle
        Equal("", BuildTry(g, 2, FirstMatchRaces.Farm, cells[0].x, cells[0].y, out _) == "" ? "" : "fail", "touch_flow: the gathering worker builds a Farm");
        Equal("", BuildTry(g, 3, FirstMatchRaces.Farm, cells[1].x, cells[1].y, out _) == "" ? "" : "fail", "touch_flow: the idle worker builds a Farm");
        for (int t = 0; t < 4000 && g.buildings.Exists(v => v.order == "Building"); t++) FirstMatchSimulation.Step(g, NoThink);
        False(g.buildings.Exists(v => v.order == "Building"), "touch_flow: both Farms are finished");
        True(w2.order == "Gather" && w2.resource == 1 && w2.hero == 0, "touch_flow: the worker that was gathering wood goes back to wood");
        True(w3.order == "Gather" && w3.resource != 2 && w3.hero == 0, "touch_flow: the idle builder auto-gathers a less-worked resource, got " + w3.order + " " + w3.resource);

        keys.Append(" touch_flow=1");
    }
}
