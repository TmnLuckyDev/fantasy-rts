using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-453 hud_defects: the edge alert stays clear of everything on the land; STOP is never where RECRUIT was; no internal numbers in player text;
// the minimap stands aside while placing; the title shows on a tall phone; a button that is off has a readable label.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunHudDefects() { var k = new System.Text.StringBuilder(); VerifyHudDefects(k); Debug.Log("AI453_HUD_DEFECTS_SUCCEEDED" + k); }

    static void VerifyHudDefects(System.Text.StringBuilder keys)
    {
        AlertClear453();
        StopPlace453();
        NoIds453();
        PlaceUnderMap453();
        foreach (var save in new[] { false, true })
            foreach (var px in new[] { new Vector2(412, 915), new Vector2(824, 1830) })
            {
                var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
                var l = FirstMatchSetupScreen.Compute(h, save, false, 5, true);
                True(l.ShowTitle || l.OneLine && l.TitleA.yMin >= 0 && l.TitleA.yMax <= l.Panel.y && l.TitleFont * h.Scale >= 16f, "hud_453: the title is on the menu at " + px + " save " + save + ": " + l.TitleA + " " + l.Panel);
            }
        { // AI-498: with the PRACTICE row the tall phone still shows the title
            var h = FirstMatchHud.Compute(824, 1830, new Rect(0, 0, 824, 1830), 2f);
            var l = FirstMatchSetupScreen.Compute(h, false, false, 5, true, true);
            True((l.ShowTitle || l.OneLine) && l.TitleA.yMin >= 0 && l.TitleA.yMax <= l.Panel.y && l.TitleFont * h.Scale >= 30f, "hud_453: the title is on the first menu at 412x915: " + l.TitleFont + " " + l.TitleA + " " + l.Panel);
        }
        double Light(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); double Part(float v) => v <= .03928 ? v / 12.92 : System.Math.Pow((v + .055) / 1.055, 2.4); return .2126 * Part(c.r) + .7152 * Part(c.g) + .0722 * Part(c.b); }
        True((Light(FirstMatchFlow.DisabledInk) + .05) / (Light(FirstMatchFlow.DarkFill) + .05) >= 3.0, "hud_453: a disabled lobby label has at least 3:1 on the lighter end of its fill");
        keys.Append(" hud_defects=1");
    }

    static void AlertClear453()
    {
        var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        var worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        using var stage = new TouchStage(s);
        var p = stage.P;
        p.Set("hud", FirstMatchHud.Compute(824, 1678, new Rect(0, 0, 824, 1678))); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
        float close = Mathf.Max(12.8f, 7f / stage.Cam.aspect);
        var theirs = FirstMatchGoal.EnemyHall(s); s.humanVisibility[theirs.y * FirstMatchTerrain.Width(s) + theirs.x] = 1;
        p.Get<FirstMatchGoal>("goal").Frame(s, 0f, true);
        var alert = p.Get<FirstMatchAttackAlert>("attackAlert"); alert.Observe(s); s.tick++; hall.hp -= 5; alert.Observe(s);

        foreach (var state in new[] { "plain", "selected", "placing" })
        {
            if (state == "selected") p.Select(worker.id);
            if (state == "placing") p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, hall.x + 4, hall.y);
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dz == 0) continue;
                stage.Frame(hall, close); stage.Cam.transform.position += new Vector3(40 * dx, 0, 40 * dz);
                string at = " (" + state + ", camera " + dx + "," + dz + ")";
                var h = (HudLayout)p.Ret("Hud");
                var goalArgs = new object[] { h, null, null, null, null }; p.Call("GoalLayout", goalArgs);
                var line = (Rect)goalArgs[1];
                True(line.width > 0, "hud_453: the goal line is up" + at);
                var args = new object[] { h, null, null, null, null, null };
                True((bool)p.Ret("EdgeAlert", args), "hud_453: the alert shows" + at);
                Rect all = (Rect)args[1];
                True(!all.Overlaps(line), "hud_453: the alert is clear of the goal line " + all + " " + line + at);
                True(!all.Overlaps(h.Top) && !all.Overlaps(h.Bottom) && !all.Overlaps(FirstMatchHud.AwarenessRow(h)), "hud_453: and of the bars and the control row " + all + at);
                True(state == "placing" || !all.Overlaps(h.MiniBig), "hud_453: and of the minimap " + all + at);
                True(state != "selected" || !all.Overlaps(h.Deselect), "hud_453: and of DESELECT " + all + at);
                True(state != "placing" || !all.Overlaps(h.Stop), "hud_453: and of STOP BUILDING " + all + at);
            }
        }
    }

    static void StopPlace453()
    {
        var states = CardStates();
        var arena = CardArena(); Unit(arena, 58, 0, "Aldren the Warden", 10, 12, "Idle");
        states.Add(("hero", arena, Ctx(58))); states.Add(("hero mixed", arena, new CardContext { Selection = L(2, 58), Tab = "army" }));
        foreach (var v in CardViews)
        {
            var h = ViewHud(v);
            foreach (var (tag, s, c) in states)
            {
                var k = CardOf(s, c); var r = FirstMatchCommandCard.Rects(h, k);
                for (int i = 0; i < k.Slots.Length; i++)
                {
                    if (k.Slots[i] == FirstMatchCommandCard.Stop)
                        True(r[i] == h.Card4[3] && !r[i].Overlaps(h.Card3[2]), "hud_453: STOP has one place, away from RECRUIT, on " + tag + " at " + v.w);
                    if (k.Slots[i] == FirstMatchCommandCard.Retreat)
                        foreach (var spot in h.Card3) True(!r[i].Overlaps(spot), "hud_453: RETREAT is off ARMY, WORKERS and RECRUIT on " + tag);
                }
            }
        }
        foreach (var sel in new[] { new[] { 5, 6 }, new[] { 2, 3 }, new[] { 2, 5 }, new[] { 50 } })
        {
            var s = CardArena(); string who = string.Join("+", sel);
            using var p = new InputProbe(s);
            HudLayout Hud() => (HudLayout)p.Ret("Hud");
            void Press(Rect r) { var at = Hud().ToPixels(r).center; p.CallBeforeTick("BeginCardTouch", at); p.CallBeforeTick("EndCardTouch", at); p.Call("DrainCardTouches"); p.Call("RefreshCard"); }
            foreach (var id in sel) Accept(s, 0, id, "Move", 20, 12, 0);
            p.Call("RefreshCard"); var recruit = FirstMatchCommandCard.Rects(Hud(), p.Get<CommandCard>("card"))[6];
            True(p.Get<CommandCard>("card").Slots[6] == FirstMatchCommandCard.Recruit, "hud_453: RECRUIT with nothing selected");
            p.Select(sel); p.Call("RefreshCard");
            Press(recruit);
            foreach (var id in sel) Equal("Move", FirstMatchSimulation.Find(s, id).order, "hud_453: a tap where RECRUIT was never stops " + who);
            p.Set("confirm", ""); p.Set("armed", ""); p.Select(sel); p.Set("cardTab", ""); p.Call("RefreshCard");
            var card = p.Get<CommandCard>("card"); int stop = System.Array.IndexOf(card.Slots, FirstMatchCommandCard.Stop);
            Press(FirstMatchCommandCard.Rects(Hud(), card)[stop]);
            True(System.Array.Exists(sel, id => FirstMatchSimulation.Find(s, id).order == "Stop"), "hud_453: STOP still stops " + who);
        }
    }

    static void NoIds453()
    {
        void Clean(string text, string where) => True(!text.Contains("#"), "hud_453: no internal number " + where + ": " + text);
        void Card(MatchState s, CardContext c, string tag)
        {
            var k = CardOf(s, c); Clean(k.Hint ?? "", "in the hint of " + tag);
            foreach (var id in k.Slots) if (id.Length > 0) Clean(FirstMatchCommandCard.Label(s, c, k, id), "on a button of " + tag);
        }
        foreach (var (tag, s, c) in CardStates()) Card(s, c, tag);
        var a = CardArena(); Unit(a, 59, 1, "Grunt", 10, 10, "Stop"); Producer(a, 40, 0, "Barracks", 12, 16); Producer(a, 42, 0, "Farm", 14, 12);
        foreach (var u in a.units) Clean(FirstMatchCommandCard.PanelLine1(u), "in the panel");
        Card(a, new CardContext { Site = 40, Confirm = "demolish" }, "demolish");
        using (var p = new InputProbe(a))
        {
            string Notice() => p.Get<string>("notice");
            foreach (var (x, y, what) in new[] { (8, 12, "a soldier"), (12, 16, "a building"), (10, 10, "an enemy"), (14, 12, "a farm") })
            {
                p.Left(x, y); True(Notice().Length > 0, "hud_453: a notice for " + what); Clean(Notice(), "after tapping " + what);
            }
            var idleCam = new GameObject("AI-453 idle camera");
            try { p.Set("gameCamera", idleCam.AddComponent<Camera>()); a.units.Find(u => u.id == 2).order = "Idle"; p.Call("SelectIdleWorker"); True(Notice().StartsWith("Idle "), "hud_453: the IDLE notice"); Clean(Notice(), "after IDLE"); }
            finally { UnityEngine.Object.DestroyImmediate(idleCam); }
        }
        var b = BuildArena(500, 500);
        var sites = new List<int>();
        foreach (var (x, y) in new[] { (12, 9), (12, 16), (16, 9) }) sites.Add(Producer(b, 40 + sites.Count, 0, "Farm", x, y, "Building").id);
        Equal("", FirstMatchBuildQueue.TryQueue(b, 0, 2, sites, out var why), "hud_453: three sites queued " + why);
        var queue = new CardContext { Selection = L(2), QueueOpen = true };
        var q = CardOf(b, queue); Equal("build-queue", q.State, "hud_453: the queue card"); Card(b, queue, "the queue");
        True(FirstMatchCommandCard.Label(b, queue, q, q.Slots[4]).EndsWith("QUEUE 1") && FirstMatchCommandCard.Label(b, queue, q, q.Slots[5]).EndsWith("QUEUE 2"), "hud_453: waiting sites are told apart by their place in the queue");
        foreach (var id in sites) { var site = b.buildings.Find(v => v.id == id); Clean(FirstMatchPlacement.SiteNotice(b, site, 0), "on a queued site"); Card(b, new CardContext { Site = id, Selection = L(2) }, "a site"); }
    }

    // The runtime's own TouchFrame with a finger on the minimap's place.
    static void PlaceUnderMap453()
    {
        var s = BuildArena(1000, 1000);
        var art = NewArt(out var camObject); var cam = camObject.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 8; cam.transform.position = new Vector3(0, 30, 0);
        var target = new RenderTexture(Screen.width, Screen.height, 16); cam.targetTexture = target;
        var ground = new GameObject("AI-453 ground"); var box = ground.AddComponent<BoxCollider>(); box.center = new Vector3(20, -.5f, 20); box.size = new Vector3(400, 1, 400);
        try
        {
            using var p = new InputProbe(s);
            p.Set("gameCamera", cam); p.Set("presentation", art); p.Set("touch", new FirstMatchTouch()); p.Set("desktopInput", false);
            var frame = p.Get<List<TouchSample>>("touchFrame"); var placing = p.Get<FirstMatchPlacement>("placing");
            void Run(List<TouchSample> f) { frame.Clear(); frame.AddRange(f); p.Call("TouchFrame"); p.Get<System.Action>("pendingPlacementUpdate")?.Invoke(); p.Call("PlacementUpkeep"); }
            HudLayout Hud() => (HudLayout)p.Ret("Hud");
            var corner = Hud().MiniBig; True(corner.width > 0, "hud_453: a minimap on this screen");
            var at = Hud().ToPixels(corner).center; at = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            True((bool)p.Ret("IsHud", at), "hud_453: the minimap takes the finger before placing");
            p.Select(2); p.Call("OpenSheet", SheetKind.Build, -1); p.Call("BuildTileTap", FirstMatchRaces.Farm); p.Call("BuildButtonTap"); p.Set("sheetShut", -10f); p.Set("menuShut", -10f); p.Call("RefreshCard");
            True(placing.Active && !(bool)p.Ret("BigMinimapShown", Hud()) && !(bool)p.Ret("IsHud", at), "hud_453: while placing the minimap is gone and its place is land");
            var cell = new Vector2Int(-1, -1);
            for (int x = 10; x < 40 && cell.x < 0; x += 5) for (int y = 14; y < 30 && cell.x < 0; y += 5) if (FirstMatchPlacement.Check(s, FirstMatchRaces.Farm, x, y).Length == 0) cell = new Vector2Int(x, y);
            var ray = cam.ScreenPointToRay((Vector2)p.Ret("PlaceSpot", at)); cam.transform.position += new Vector3(cell.x, 0, cell.y) - ray.GetPoint(-ray.origin.y / ray.direction.y); Physics.SyncTransforms();
            int before = s.buildings.FindAll(v => v.kind == FirstMatchRaces.Farm).Count;
            Run(TS((1, Began, (int)at.x, (int)at.y))); True(placing.Set, "hud_453: the silhouette stands there");
            Run(TS((1, Ended, (int)at.x, (int)at.y)));
            Equal(before + 1, s.buildings.FindAll(v => v.kind == FirstMatchRaces.Farm).Count, "hud_453: and the lift builds it");
            p.Call("CardTap", FirstMatchCommandCard.StopBuilding); p.Call("RefreshCard");
            True((bool)p.Ret("BigMinimapShown", Hud()), "hud_453: STOP BUILDING brings the minimap back");
        }
        finally { cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(ground); DropArt(art, camObject); }
    }
}
