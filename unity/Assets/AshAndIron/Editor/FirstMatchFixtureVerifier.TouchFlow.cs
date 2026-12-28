using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-380 touch_flow: a tap that closes the MENU or a sheet never orders; a unit tap with the menu open closes it and selects the unit; the
// double tap is real time (0.35 s, 40 dp) so it holds at 20 and 60 fps; a building body beats an idle unit at its door; a finished builder stays
// idle (AI-304). Presentation and input rules.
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
        True(tile.Contains("BuildKind(buildInfoKind);if(placing.Active)CloseSheet();}"), "touch_flow: the build sheet collapses when BUILD starts placement, so the next press places");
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
            p.Call("Deselect"); door.order = "Move"; p.Touch(13, 17); Equal(40, p.Get<int>("siteSel"), "touch_flow: a moving unit missed by the tap does not beat the building"); // AI-389
            p.Call("Deselect"); door.order = "Idle"; p.Touch(13, 19); Equal(61, p.Selected, "touch_flow: a tap on the unit itself (outside the footprint) selects the unit");
        }
        True(FirstMatchTouchFlow.BuildingAtCell(b, 13, 17)?.id == 40 && FirstMatchTouchFlow.BuildingAtCell(b, 16, 17) == null, "touch_flow: BuildingAtCell uses the footprint"); // AI-389

        // 5. AI-304: a builder stays idle when its building is done, whether it was gathering before or not.
        var g = BuildArena(1000, 1000); var cells = new List<Vector2Int>();
        for (int x = 10; x < 40 && cells.Count < 2; x += 4) for (int y = 14; y < 30 && cells.Count < 2; y += 4) if (FirstMatchPlacement.Check(g, FirstMatchRaces.Farm, x, y).Length == 0) cells.Add(new Vector2Int(x, y));
        Equal(2, cells.Count, "touch_flow: two legal Farm cells");
        foreach (int id in new[] { 2, 3, 4 }) { var w = FirstMatchSimulation.Find(g, id); w.order = "Gather"; w.resource = 2; w.work = 0; w.cooldown = 0; }
        var w2 = FirstMatchSimulation.Find(g, 2); w2.resource = 1; var w3 = FirstMatchSimulation.Find(g, 3); w3.order = "Idle"; w3.resource = 2; // the Gather workers: 2 on wood, 4 on stone; 3 idle
        Equal("", BuildTry(g, 2, FirstMatchRaces.Farm, cells[0].x, cells[0].y, out _) == "" ? "" : "fail", "touch_flow: the gathering worker builds a Farm");
        Equal("", BuildTry(g, 3, FirstMatchRaces.Farm, cells[1].x, cells[1].y, out _) == "" ? "" : "fail", "touch_flow: the idle worker builds a Farm");
        for (int t = 0; t < 4000 && g.buildings.Exists(v => v.order == "Building"); t++) FirstMatchSimulation.Step(g, NoThink);
        False(g.buildings.Exists(v => v.order == "Building"), "touch_flow: both Farms are finished");
        True(w2.order == "Idle", "touch_flow: the worker that was gathering wood stays idle after building, got " + w2.order); // AI-304
        True(w3.order == "Idle", "touch_flow: the idle builder stays idle, got " + w3.order); // AI-304

        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // AI-389: the staged runtime logs load times and every tap; keep them out of the pins
        try { VerifyBuildPickFlow(); VerifyUnitOverBuilding(); } finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" touch_flow=1");
    }

    // AI-389: the runtime with a camera and drawn views, so picks, placement and body taps run as in the game.
    sealed class TouchStage : System.IDisposable
    {
        public readonly InputProbe P; public readonly Camera Cam; public readonly MatchState S; readonly GameObject camObject; readonly RenderTexture target; readonly AshAndIronPresentation art;
        public TouchStage(MatchState s)
        {
            S = s; art = NewArt(out camObject); Cam = camObject.GetComponent<Camera>(); Cam.orthographic = true;
            target = new RenderTexture(824, 1678, 16); Cam.targetTexture = target; // the retest phone: 412x839 at DPR 2
            P = new InputProbe(s); P.Set("gameCamera", Cam); P.Set("presentation", art);
        }
        public void Frame(MatchUnit at, float size)
        {
            Cam.orthographicSize = size; Cam.transform.position = new Vector3(at.x, 28, at.y - 11.3f);
            var had = new Dictionary<int, GameObject>(Views); P.Call("RenderUnits");
            // AI-407: the runtime removes the views of gone units with Destroy, which does nothing outside play mode; without this they stay in the scene.
            foreach (var v in had) if (v.Value != null && !Views.ContainsKey(v.Key)) UnityEngine.Object.DestroyImmediate(v.Value);
        }
        Dictionary<int, GameObject> Views => P.Get<Dictionary<int, GameObject>>("views");
        public Rect Body(MatchUnit u)
        {
            var sr = Views[u.id].transform.Find("painted sprite").GetComponent<SpriteRenderer>(); var b = sr.bounds;
            var r = Cam.transform.right * b.extents.x; var up = Cam.transform.up * b.extents.y;
            var a = (Vector2)Cam.WorldToScreenPoint(b.center - r - up); var c = (Vector2)Cam.WorldToScreenPoint(b.center + r + up);
            var body = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
            FirstMatchTapPick.Troop(Cam, sr, u.kind, ref body, out _); return body; // AI-477: as the runtime takes the tap
        }
        public void TapScreen(Vector2 screen)
        {
            var ray = Cam.ScreenPointToRay(screen); var g = ray.GetPoint(-ray.origin.y / ray.direction.y);
            P.Call("Deselect"); P.Set("tapScreen", screen); P.Touch(Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.z));
        }
        // A spot on the building's drawing that no unit body (with its margin) covers, nearest its middle.
        public Vector2 Bare(MatchUnit building)
        {
            var area = Body(building); var units = S.units.FindAll(u => u.hp > 0 && !FirstMatchSimulation.IsHeadquarters(u) && Views.ContainsKey(u.id));
            var taken = units.ConvertAll(u => { var r = Body(u); r.xMin -= 10; r.yMin -= 10; r.xMax += 10; r.yMax += 10; return r; });
            var best = Vector2.zero; float bd = float.MaxValue;
            for (int i = 1; i < 12; i++) for (int j = 1; j < 12; j++)
            {
                var p = new Vector2(area.x + area.width * i / 12f, area.y + area.height * j / 12f);
                if (taken.Exists(r => r.Contains(p))) continue;
                float d = (p - area.center).sqrMagnitude; if (d < bd) { bd = d; best = p; }
            }
            True(bd < float.MaxValue, "touch_flow: the building has a bare spot");
            return best;
        }
        public void Dispose() { foreach (var v in Views.Values) UnityEngine.Object.DestroyImmediate(v); P.Dispose(); Cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(target); DropArt(art, camObject); }
    }

    // One world tap in the order TryWorldTap runs it (HUD presses never get here).
    static void OutsideTap(InputProbe p, int x, int y)
    {
        if ((bool)p.Ret("SheetTap")) return;
        p.Call("WorldTapAt", x, y, false, false);
    }

    static void VerifyBuildPickFlow()
    {
        var src = RuntimeSource(); var world = Between(src, "void TryWorldTap(", "bool MenuTapConsumed(");
        True(world.IndexOf("if(SheetTap())return;") > 0 && !src.Contains("PickTap") && !src.Contains("buildPick"), "touch_flow: nothing but BUILD takes a building off the sheet"); // AI-432
        var s = BuildArena(1000, 1000); var cells = new List<Vector2Int>();
        for (int x = 10; x < 40 && cells.Count < 3; x += 5) for (int y = 14; y < 30 && cells.Count < 3; y += 5) if (FirstMatchPlacement.Check(s, FirstMatchRaces.Farm, x, y).Length == 0) cells.Add(new Vector2Int(x, y));
        Equal(3, cells.Count, "touch_flow: three legal Farm cells");
        using (var stage = new TouchStage(s))
        {
            var p = stage.P; var placing = p.Get<FirstMatchPlacement>("placing");
            int Count() => s.buildings.FindAll(b => b.kind == FirstMatchRaces.Farm).Count;
            bool Moving() => s.units.Exists(u => u.team == 0 && u.order == "Move");
            void Open() => p.Call("OpenSheet", SheetKind.Build, -1);
            void Tile(string kind) => p.Call("BuildTileTap", kind);
            string Info() => p.Get<string>("buildInfoKind");
            int farms = Count(); p.Select(2); Open();
            Tile(FirstMatchRaces.Farm);
            Equal(FirstMatchRaces.Farm, Info(), "touch_flow: a tile tap shows the information"); Equal(SheetKind.Build, p.Get<SheetKind>("sheet"), "touch_flow: the sheet stays"); False(placing.Active, "touch_flow: and nothing is being placed yet");
            var info = FirstMatchSheet.PickInfo(s, FirstMatchRaces.Farm);
            True(info.Contains("+10 population") && info.Contains(FirstMatchTroops.BuildWood(FirstMatchRaces.Farm) + " wood") && info.Contains("Needs a "), "touch_flow: description, cost and need: " + info);
            False((FirstMatchSheet.InfoHint + info).ToLowerInvariant().Contains("again"), "touch_flow: no text asks for a second tap");
            Tile(FirstMatchRaces.Farm); False(placing.Active, "touch_flow: the same tile again is no shortcut");
            Tile(FirstMatchRaces.Barracks); Equal(FirstMatchRaces.Barracks, Info(), "touch_flow: another tile switches the information"); False(placing.Active, "touch_flow: switching places nothing");
            p.Call("RefreshCard"); p.Call("CardTap", FirstMatchCommandCard.Build);
            True(p.Get<SheetKind>("sheet") == SheetKind.None && Info() == "" && !placing.Active, "touch_flow: the card's BUILD button closes the sheet");
            Open(); Tile(FirstMatchRaces.Farm); p.Call("EscapeKey"); True(Info() == "" && !placing.Active, "touch_flow: so does Escape");
            Open(); Tile(FirstMatchRaces.Farm); OutsideTap(p, cells[0].x, cells[0].y);
            True(p.Get<SheetKind>("sheet") == SheetKind.None && !placing.Active && Count() == farms && !Moving(), "touch_flow: a tap outside the sheet only closes it");

            Open(); Tile(FirstMatchRaces.Farm); p.Call("BuildButtonTap");
            True(p.Get<SheetKind>("sheet") == SheetKind.None && placing.Active && placing.Kind == FirstMatchRaces.Farm, "touch_flow: BUILD closes the sheet and starts placing");
            p.Call("PlacementUpkeep"); Equal("", p.Get<string>("ghostReason"), "touch_flow: no error before the first map press"); False(p.Get<string>("notice").Contains("Too close"), "touch_flow: nor in the notice");
            False(placing.Set, "touch_flow: and no silhouette yet");
            for (int i = 0; i < 3; i++)
            {
                OutsideTap(p, cells[i].x, cells[i].y); p.Get<System.Action>("pendingPlacementUpdate")?.Invoke(); p.Call("PlacementUpkeep");
                Equal(farms + i + 1, Count(), "touch_flow: map click " + (i + 1) + " places one Farm"); Equal("", p.Get<string>("ghostReason"), "touch_flow: no verdict on the spot just built"); False(Moving(), "touch_flow: no move order");
            }
            var hall = FirstMatchSimulation.Find(s, 1); OutsideTap(p, hall.x, hall.y); p.Call("PlacementUpkeep");
            True(p.Get<string>("ghostReason").Length > 0, "touch_flow: a clicked bad spot shows why"); Equal(farms + 3, Count(), "touch_flow: and builds nothing");
            p.Call("CardTap", FirstMatchCommandCard.StopBuilding); False(placing.Active, "touch_flow: STOP BUILDING ends it"); False(Moving(), "touch_flow: still no move order");

            var elite = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Elite);
            if (FirstMatchSheet.TileLock(s, elite).Length > 0)
            {
                p.Select(2); Open(); Tile(elite); True(FirstMatchSheet.PickInfo(s, elite).Contains("Requires Town Hall Level"), "touch_flow: a locked building says why");
                p.Call("BuildButtonTap"); True(!placing.Active && p.Get<SheetKind>("sheet") == SheetKind.Build, "touch_flow: and BUILD does nothing"); p.Call("CloseSheet");
            }
            s.bank[1] = 0; p.Select(2); Open(); Tile(FirstMatchRaces.Farm);
            True(FirstMatchSheet.PickInfo(s, FirstMatchRaces.Farm).Contains("Need "), "touch_flow: an unaffordable building says what is missing");
            p.Call("BuildButtonTap"); True(!placing.Active && p.Get<SheetKind>("sheet") == SheetKind.Build, "touch_flow: and BUILD does nothing");
            OutsideTap(p, cells[0].x + 1, cells[0].y); True(!placing.Active && !Moving() && p.Get<SheetKind>("sheet") == SheetKind.None, "touch_flow: the outside tap then only closes the sheet");
        }
    }

    static void VerifyUnitOverBuilding()
    {
        var artWas = FirstMatchAtlasArt.Forced;
        try
        {
            foreach (bool atlas in new[] { false, true })
            {
                FirstMatchAtlasArt.Force(atlas); Equal(atlas, FirstMatchAtlasArt.Enabled, "touch_flow: art set");
                var s = FirstMatchSimulation.NewMatch(new MatchSetup(), ClassicSettings()); // AI-393: the start the player gets
                var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
                var own = s.units.FindAll(u => u.team == 0 && !FirstMatchSimulation.IsHeadquarters(u));
                var worker = own.Find(FirstMatchSimulation.IsWorker); var soldier = own.Find(u => !FirstMatchSimulation.IsWorker(u));
                True(worker != null && soldier != null, "touch_flow: Ashford starts with a worker and a soldier");
                var barracks = Producer(s, 900, 0, "Barracks", hall.x + 12, hall.y); // AI-393: clear of the start soldiers (dx 4 and 6)
                using (var stage = new TouchStage(s))
                {
                    var p = stage.P; float close = Mathf.Max(12.8f, 7f / stage.Cam.aspect);
                    foreach (float size in new[] { close, FirstMatchRuntime.ZoomFar(close) })
                    {
                        string tag = (atlas ? "atlas" : "default") + " art, zoom " + size.ToString("0.0");
                        stage.Frame(hall, size);
                        // every unit of the actual start: a tap on the middle of its body selects a unit, never a building
                        foreach (var u in own)
                        {
                            var centre = stage.Body(u).center;
                            False((bool)p.Ret("Covered", u, p.Ret("CoverAt", centre)), "touch_flow: no start unit is painted over by the Hall (" + u.kind + " #" + u.id + ", " + tag + ")"); // AI-393 (a really hidden unit: hud_polish)
                            stage.TapScreen(centre);
                            Equal(u.id, p.Selected, "touch_flow: a start unit beside the Hall can be tapped (" + u.kind + " #" + u.id + ", " + tag + ")"); // AI-393
                        }
                        // idle soldier, idle worker and moving unit inside the Hall's footprint and at the Barracks door
                        foreach (var (unit, order) in new[] { (soldier, "Idle"), (worker, "Idle"), (soldier, "Move") })
                            foreach (var building in new[] { hall, barracks })
                            {
                                int ox = unit.x, oy = unit.y; var was = unit.order; unit.x = building.x + 1; unit.y = building.y - 1; unit.order = order; stage.Frame(hall, size);
                                var others = own.FindAll(o => o != unit); var saved = others.ConvertAll(o => (o.x, o.y)); for (int i = 0; i < others.Count; i++) { others[i].x = hall.x + 14 + i; others[i].y = hall.y + 14; } stage.Frame(hall, size);
                                string what = order + " " + unit.kind + " at " + building.kind + ", " + tag;
                                var body = stage.Body(unit);
                                foreach (var at in new[] { body.center, new Vector2(body.center.x, body.yMin - 4), new Vector2(body.xMax + 4, body.center.y) })
                                {
                                    stage.TapScreen(at); Equal(unit.id, p.Selected, "touch_flow: the body and its margin give the unit: " + what + " at " + at + " body " + body);
                                }
                                stage.TapScreen(stage.Bare(building));
                                True(building == hall ? p.Selected == hall.id : p.Get<int>("siteSel") == building.id, "touch_flow: a tap on the building away from the unit selects the building: " + what + " (unit " + p.Selected + ", site " + p.Get<int>("siteSel") + ")");
                                // the ground of the footprint right beside the unit, off its body: the foot radius finds the unit, the building takes the tap
                                var grown = stage.Body(unit); grown.xMin -= 10; grown.yMin -= 10; grown.xMax += 10; grown.yMax += 10; int beside = 0;
                                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                                {
                                    var at = (Vector2)stage.Cam.WorldToScreenPoint(new Vector3(building.x + dx, 0, building.y + dy));
                                    if (grown.Contains(at) || ViewOpaque(stage, ViewSprite(stage, unit.id), at) /* AI-411: its drawn feet are the unit */ || Vector2.Distance(new Vector2(building.x + dx, building.y + dy), new Vector2(unit.x, unit.y)) >= FirstMatchTapPick.FootRadiusCells) continue;
                                    beside++; stage.TapScreen(at);
                                    True(building == hall ? p.Selected == hall.id : p.Get<int>("siteSel") == building.id, "touch_flow: ground beside the unit gives the building: " + what + " (" + dx + "," + dy + " unit " + p.Selected + ", site " + p.Get<int>("siteSel") + ")");
                                }
                                True(beside > 0, "touch_flow: such a spot exists: " + what);
                                for (int i = 0; i < others.Count; i++) { others[i].x = saved[i].x; others[i].y = saved[i].y; }
                                unit.x = ox; unit.y = oy; unit.order = was;
                            }
                    }
                }
            }
        }
        finally { FirstMatchAtlasArt.Force(artWas); }
    }
}
