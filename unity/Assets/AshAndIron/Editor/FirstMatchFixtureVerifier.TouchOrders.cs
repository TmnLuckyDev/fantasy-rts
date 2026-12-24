using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyTouchOrders(System.Text.StringBuilder keys)
    {
        VerifyWallRelease(); keys.Append(" wall_release=1");
        VerifyMapOrders(); keys.Append(" map_orders=1");
        VerifyHoldBox(); keys.Append(" hold_box=1");
        VerifySheetDrag(); keys.Append(" wall_sheet_drag=1");
    }

    // AI-416: a building picked on the open build sheet, then a drag, through the runtime's own TouchFrame.
    private static void VerifySheetDrag()
    {
        var src = RuntimeSource();
        True(src.Contains("if(mouseGesture.Dragging&&PickDrags&&!TakePickByDrag()){mouseGesture.Cancel();return;}"), "wall_sheet_drag: the left button takes the pick the same way");
        var s = BuildArena(1000, 1000);
        var art = NewArt(out var camObject); var cam = camObject.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 8;
        var target = new RenderTexture(Screen.width, Screen.height, 16); cam.targetTexture = target; // screen points and HUD rects agree
        var ground = new GameObject("AI-416 ground"); var box = ground.AddComponent<BoxCollider>(); box.center = new Vector3(20, -.5f, 20); box.size = new Vector3(200, 1, 200);
        Physics.SyncTransforms();
        try
        {
            using (var p = new InputProbe(s))
            {
                p.Set("gameCamera", cam); p.Set("presentation", art); p.Set("touch", new FirstMatchTouch()); p.Set("desktopInput", false);
                var frame = p.Get<System.Collections.Generic.List<TouchSample>>("touchFrame"); var placing = p.Get<FirstMatchPlacement>("placing");
                void Run(System.Collections.Generic.List<TouchSample> f) { frame.Clear(); frame.AddRange(f); p.Call("TouchFrame"); }
                void Pick(string kind) { p.Select(2); p.Call("OpenSheet", SheetKind.Build, -1); p.Call("BuildTileTap", kind); Equal(kind, p.Get<string>("buildPick"), "wall_sheet_drag: picked"); }
                bool Hud(Vector2 at) => (bool)p.Ret("IsHud", at);
                int Count(string kind) => s.buildings.FindAll(b => b.kind == kind).Count;

                // A land point beside the open sheet, with the camera moved so that the drag runs from cell 12,6 to 15,6.
                Pick(FirstMatchRaces.Wall);
                cam.transform.position = new Vector3(12, 28, -5);
                Vector2 a = default, b = default; bool found = false;
                for (int j = 1; j < 20 && !found; j++) for (int i = 1; i < 20 && !found; i++)
                {
                    var at = new Vector2(Screen.width * i / 20f, Screen.height * j / 20f);
                    var ray = cam.ScreenPointToRay(at); cam.transform.position += new Vector3(12, 0, 6) - ray.GetPoint(-ray.origin.y / ray.direction.y);
                    var to = (Vector2)cam.WorldToScreenPoint(new Vector3(15, 0, 6));
                    if (!Hud(at) && !Hud(to) && to.x < Screen.width && Vector2.Distance(at, to) > 40) { a = at; b = to; found = true; }
                }
                True(found, "wall_sheet_drag: there is land beside the sheet"); Physics.SyncTransforms();
                var home = cam.transform.position;

                Run(TS((1, Began, (int)a.x, (int)a.y)));
                Equal(SheetKind.Build, p.Get<SheetKind>("sheet"), "wall_sheet_drag: the finger alone changes nothing");
                Run(TS((1, Moved, (int)b.x, (int)b.y)));
                True(p.Get<SheetKind>("sheet") == SheetKind.None && placing.Active && placing.Kind == FirstMatchRaces.Wall, "wall_sheet_drag: the drag closes the sheet and keeps the pick");
                Equal(home, cam.transform.position, "wall_sheet_drag: a wall drag does not pan"); Equal(0, Count(FirstMatchRaces.Wall), "wall_sheet_drag: nothing before the release");
                p.Set("desktopInput", true); p.Call("PlacementUpkeep");
                var line = p.Get<string>("notice"); True(line.Contains("4 pieces") && line.EndsWith("Release to build it."), "wall_sheet_drag: the desktop top line follows the dragged line: " + line);
                p.Set("desktopInput", false);
                Run(TS((1, Ended, (int)b.x, (int)b.y)));
                Equal(4, Count(FirstMatchRaces.Wall), "wall_sheet_drag: that same drag builds the line on release");
                p.Call("RefreshCard"); p.Call("CardTap", FirstMatchCommandCard.StopBuilding);

                Pick(FirstMatchRaces.Farm);
                int farms = Count(FirstMatchRaces.Farm);
                Run(TS((1, Began, (int)a.x, (int)a.y))); Run(TS((1, Moved, (int)b.x, (int)b.y)));
                True(p.Get<SheetKind>("sheet") == SheetKind.None && placing.Active && placing.Kind == FirstMatchRaces.Farm, "wall_sheet_drag: another pick is kept too");
                True(cam.transform.position != home, "wall_sheet_drag: and the drag pans");
                Run(TS((1, Ended, (int)b.x, (int)b.y)));
                True(Count(FirstMatchRaces.Farm) == farms && Sel(p) == "2" && !placing.Set, "wall_sheet_drag: the pan builds, boxes and places nothing");
                p.Call("RefreshCard"); p.Call("CardTap", FirstMatchCommandCard.StopBuilding); cam.transform.position = home; Physics.SyncTransforms();

                Pick(FirstMatchRaces.Wall);
                var on = p.Get<HudLayout>("hud").ToPixels(FirstMatchSheet.Compute(p.Get<HudLayout>("hud"), SheetKind.Build).Panel).center;
                Run(TS((1, Began, (int)on.x, (int)on.y))); Run(TS((1, Moved, (int)a.x, (int)a.y))); Run(TS((1, Ended, (int)a.x, (int)a.y)));
                True(p.Get<SheetKind>("sheet") == SheetKind.Build && !placing.Active && p.Get<string>("buildPick") == FirstMatchRaces.Wall, "wall_sheet_drag: a touch begun on the sheet stays a sheet touch");
                Equal(4, Count(FirstMatchRaces.Wall), "wall_sheet_drag: and builds nothing");
            }
        }
        finally { cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(ground); DropArt(art, camObject); }
    }

    private static void VerifyHoldBox()
    {
        float hold = FirstMatchGesture.HoldSeconds; bool allowed = true;
        Func<Vector2, bool> ground = p => false; // the drag begins on empty ground
        (bool held, bool boxed, bool tapped, Vector2 pan) Run(params (float time, System.Collections.Generic.List<TouchSample> f)[] frames)
        {
            var t = new FirstMatchTouch(); bool held = false, boxed = false, tapped = false; var pan = Vector2.zero;
            foreach (var (time, f) in frames) { t.Frame(f, time, NoHud, ground, () => allowed); held |= t.Gesture.Held; boxed |= t.Boxed; tapped |= t.Tapped; pan += t.PanPixels; }
            return (held, boxed, tapped, pan);
        }
        var r = Run((0, TS((1, Began, 100, 300))), (hold, TS((1, Still, 100, 300))), (.6f, TS((1, Moved, 200, 380))), (.7f, TS((1, Ended, 200, 380))));
        True(r.held && r.boxed && !r.tapped && r.pan == Vector2.zero, "hold_box: hold, then drag, draws a box from empty ground and does not pan");
        r = Run((0, TS((1, Began, 100, 300))), (.1f, TS((1, Moved, 200, 300))), (hold + .2f, TS((1, Still, 200, 300))), (.9f, TS((1, Ended, 200, 300))));
        True(!r.held && !r.boxed && r.pan != Vector2.zero, "hold_box: a plain drag still pans, also when it rests midway");
        r = Run((0, TS((1, Began, 100, 300))), (hold, TS((1, Still, 100, 300))), (hold + .1f, TS((1, Ended, 101, 300))));
        True(r.tapped && !r.boxed, "hold_box: a short hold without a drag is still a tap");
        r = Run((0, TS((1, Began, 100, 300))), (hold, TS((1, Still, 100, 300))), (1.5f, TS((1, Ended, 100, 300))));
        True(!r.tapped && !r.boxed, "hold_box: a long hold without a drag does nothing");
        r = Run((0, TS((1, Began, 100, 300))), (.1f, TS((1, Still, 100, 300), (2, Began, 250, 400))), (.6f, TS((1, Moved, 200, 300), (2, Moved, 300, 400))), (.7f, TS((1, Ended, 200, 300), (2, Ended, 300, 400))));
        True(!r.held && !r.boxed && !r.tapped, "hold_box: never during a pinch or two-finger pan");
        r = Run((0, TS((1, Began, 100, 30))), (hold, TS((1, Still, 100, 30))), (.7f, TS((1, Ended, 100, 30))));
        True(!r.held && !r.boxed, "hold_box: never from the HUD");
        allowed = false;
        r = Run((0, TS((1, Began, 100, 300))), (hold, TS((1, Still, 100, 300))), (.6f, TS((1, Moved, 200, 380))), (.7f, TS((1, Ended, 200, 380))));
        True(!r.held && !r.boxed && r.pan != Vector2.zero, "hold_box: not while placing or with an order armed; the drag keeps its old meaning");

        var s = CardArena();
        using (var p = new InputProbe(s))
        {
            True((bool)p.Ret("HoldAllowed"), "hold_box: allowed in a plain match");
            p.Set("armed", "advance"); False((bool)p.Ret("HoldAllowed"), "hold_box: not with an order armed"); p.Set("armed", "");
            p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, 12, 9); False((bool)p.Ret("HoldAllowed"), "hold_box: not while placing");
        }
        foreach (var text in new[] { FirstMatchHud.StartNotice, FirstMatchSelection.SelectOffNotice, FirstMatchSetupScreen.HowLines[0] })
            True(text.ToLowerInvariant().Contains("hold"), "hold_box: the text says hold, then drag: " + text);
    }

    private static void VerifyMapOrders()
    {
        Equal(new Vector2Int(0, 0), FirstMatchMapOrder.Cell(new Rect(10, 10, 100, 50), new Vector2(11, 59), 40, 20), "map_orders: the bottom left of the map is cell 0,0");
        Equal(new Vector2Int(39, 19), FirstMatchMapOrder.Cell(new Rect(10, 10, 100, 50), new Vector2(130, 0), 40, 20), "map_orders: the frame reads as the edge cell");
        True(FirstMatchMapOrder.Armed("move") && FirstMatchMapOrder.Armed("advance"), "map_orders: Move and Attack Move take map taps");
        foreach (var arm in new[] { "", "attack", "repair", "rally", "board", "unload" }) False(FirstMatchMapOrder.Armed(arm), "map_orders: '" + arm + "' leaves the map to the camera");
        var drag = new FirstMatchGesture(8f); drag.Down(0, 0, 0, false); drag.Move(30, 0, out _, out _); False(drag.Up(0, 0, .2f), "map_orders: a map drag is never a tap, also when it returns");

        // The map and the ground give the same order, for Move and Attack Move, also into unexplored ground, and reveal nothing.
        foreach (var arm in new[] { "move", "advance" })
        {
            var a = CardArena(); var b = CardArena(); Refog(a); Refog(b); var seen = string.Join(",", a.humanVisibility);
            int x = FirstMatchTerrain.Width(a) - 4, y = FirstMatchTerrain.Height(a) - 4; Equal(0, FirstMatchTerrain.Fog(a, x, y), "map_orders: the target is unexplored");
            using (var pa = new InputProbe(a)) using (var pb = new InputProbe(b))
            {
                pa.Select(5, 6); pa.Set("armed", arm); pa.Call("MapOrderAt", x, y);
                pb.Select(5, 6); pb.Set("armed", arm); pb.Touch(x, y);
                Equal(JsonUtility.ToJson(b), JsonUtility.ToJson(a), "map_orders: " + arm + " from the map is the order of a ground tap");
                Equal("", pa.Get<string>("armed"), "map_orders: and disarms"); Equal("5,6", Sel(pa), "map_orders: keeping the selection");
                Equal(arm == "move" ? "Move" : "Advance", FirstMatchSimulation.Find(a, 5).order, "map_orders: the units have the order");
                Equal(seen, string.Join(",", a.humanVisibility), "map_orders: nothing is revealed by ordering");
            }
        }
        var c = CardArena(); string before = JsonUtility.ToJson(c);
        using (var p = new InputProbe(c)) { p.Select(5); p.Call("MapOrderAt", 20, 12); p.Set("armed", "attack"); p.Call("MapOrderAt", 20, 12); Equal(before, JsonUtility.ToJson(c), "map_orders: unarmed or ATTACK armed, a map tap orders nothing"); }
        True(FirstMatchCommandCard.ArmBanner("move").Contains("map") && FirstMatchCommandCard.ArmBanner("advance").Contains("map"), "map_orders: the banner names the map");
    }

    // One finger scripts through the touch classifier and the wall drag, the way TouchFrame and WallDragLost drive them.
    // "B" = built on release, "C" = the drag was abandoned, "" = neither.
    private static string WallRun(params System.Collections.Generic.List<TouchSample>[] frames)
    {
        var t = new FirstMatchTouch(); var w = new FirstMatchWallDrag(); string got = ""; float time = 0;
        foreach (var f in frames)
        {
            t.Frame(f, time, NoHud); time += .05f;
            if (t.Boxed && !t.Multi) { bool over = NoHud(t.ReleasedBoxEnd); w.Release(); got += over ? "C" : "B"; }
            else if (t.BoxDragging && !t.Multi) w.Update(NoHud(t.Gesture.BoxEnd));
            if (w.Lost()) got += "C";
        }
        if (w.Lost()) got += "C";
        return got;
    }

    private static void VerifyWallRelease()
    {
        Equal("B", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Still, 160, 300)), TS((1, Ended, 220, 300))), "wall_release: one drag builds once, on release");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Still, 160, 300), (2, Began, 250, 400)), TS((1, Ended, 220, 300), (2, Still, 250, 400)), TS((2, Ended, 250, 400))), "wall_release: a second finger cancels the drag");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, TouchPhase.Canceled, 160, 300)), TS()), "wall_release: a system cancel builds nothing");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Moved, 160, 30)), TS((1, Still, 160, 30)), TS((1, Ended, 160, 30))), "wall_release: lifting over the HUD cancels");
        Equal("", WallRun(TS((1, Began, 100, 300), (2, Began, 300, 300)), TS((1, Moved, 60, 300), (2, Moved, 340, 300)), TS((1, Ended, 60, 300)), TS((2, Moved, 380, 300)), TS((2, Ended, 380, 300))), "wall_release: a two-finger pan or pinch never builds");
        Equal("", WallRun(TS((1, Began, 100, 30)), TS((1, Moved, 160, 300)), TS((1, Ended, 160, 300))), "wall_release: a drag begun on the HUD never builds");

        // The runtime: a release founds the whole line at once; a partly blocked or unaffordable line follows the Simulation and says so.
        var s = BuildArena(500, 500);
        using (var p = new InputProbe(s))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Wall, 12, 6);
            p.Call("ReleaseWall", 12, 6, 15, 6);
            Equal(4, s.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count, "wall_release: four pieces on one release, no CONFIRM"); Equal(500 - 112, s.bank[2], "wall_release: 28 stone each");
            True(placing.Active && p.Get<int>("placedCount") == 4, "wall_release: placement stays until STOP BUILDING");
            Func<int> walls = () => s.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count;
            p.Call("ReleaseWall", 14, 6, 17, 6); // two cells already hold a wall and the terrain blocks more
            var toast = p.Get<HudToast>("toast"); True(walls() > 4 && walls() < 8 && toast.Done.Contains(walls() - 4 + " of 4 pieces placed") && toast.Refused.Length > 0, "wall_release: a partly blocked line says what was placed and what was not: " + toast.Text);
            int before = walls(); p.Call("PlacementTap", 12, 16); Equal(before + 1, walls(), "wall_release: a tap builds one piece");
            var card = CardOf(s, new CardContext { Placing = true, PlaceKind = FirstMatchRaces.Wall, Placed = 7 }); True(card.Has(FirstMatchCommandCard.StopBuilding) && !card.Has("CONFIRM"), "wall_release: STOP BUILDING and no CONFIRM");
        }
        var short_ = BuildArena(500, 60);
        using (var p = new InputProbe(short_))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Wall, 12, 6);
            p.Call("ReleaseWall", 12, 6, 15, 6);
            Equal(2, short_.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count, "wall_release: 60 stone pays two pieces"); Equal(4, short_.bank[2], "wall_release: and keeps the rest");
            False(placing.Active, "wall_release: placement ends when the next piece is unaffordable"); True(p.Get<string>("notice").Contains("stone"), "wall_release: and names stone: " + p.Get<string>("notice"));
        }
        foreach (var text in new[] { FirstMatchPlacement.StartNotice(FirstMatchRaces.Wall), FirstMatchCommandCard.PlacingHint })
            False(text.Contains("CONFIRM"), "wall_release: no text mentions CONFIRM for walls: " + text);
    }
}
