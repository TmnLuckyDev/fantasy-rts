using System.Collections.Generic;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-432 build_flow: a tile shows information, BUILD starts placing, a press shows a silhouette above the finger and lifting places it.
// AI-433: DESELECT, no FOLLOW or CENTRE, the reserved group places. Presentation and input only.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunBuildFlow() { var k = new System.Text.StringBuilder(); VerifyBuildFlow(k); Debug.Log("AI432_BUILD_FLOW_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyBuildFlow(System.Text.StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // the staged runtime logs taps; keep them out of the pins
        try { VerifyBuildInfo(); VerifyPlacePress(); VerifyPlaceFinger(); VerifyHudLayout432(); VerifyDeselectButton(); VerifyGroupButtons(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" build_info=1 place_press=1 place_finger=1 deselect_button=1 group_places=1 group_buttons=1");
    }

    // Lines a text takes in a box, wrapping at spaces; rich text tags are not drawn.
    static int WrappedLines(string text, float width, float font)
    {
        int lines = 0;
        foreach (var part in System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "").Split('\n'))
        {
            var line = ""; lines++;
            foreach (var word in part.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (TextW(next, font) <= width || line.Length == 0) line = next; else { lines++; line = word; }
            }
        }
        return lines;
    }

    static void VerifyBuildInfo()
    {
        var s = BuildArena(1000, 1000);
        var farm = FirstMatchSheet.PickInfo(s, FirstMatchRaces.Farm);
        True(farm.StartsWith(FirstMatchRaces.Farm + " \u00b7 ") && farm.Contains("+10 population") && farm.Contains("Needs a ") && !farm.Contains("Opens"), "build_info: a Farm opens nothing: " + farm);
        var barracks = FirstMatchSheet.PickInfo(s, FirstMatchRaces.Barracks);
        True(barracks.Contains(" Opens ") && barracks.Contains(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Blade)), "build_info: the Barracks names what it trains: " + barracks);
        var tower = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Tower);
        True(!FirstMatchSheet.PickInfo(s, tower).Contains("Town Hall Level"), "build_info: with tiers off no Town Hall level is asked for");
        var tiers = ProgressionScene(true); tiers.bank[1] = tiers.bank[2] = 1000;
        True(FirstMatchSheet.PickInfo(tiers, tower).Contains("Requires Town Hall Level 2."), "build_info: a locked building says why");
        s.bank[1] = 0; True(FirstMatchSheet.PickInfo(s, FirstMatchRaces.Farm).Contains("<color=" + FirstMatchSheet.Short + ">Need "), "build_info: so does an unaffordable one, tinted");
        foreach (var v in new[] { new Vector2Int(412, 915), new Vector2Int(360, 640), new Vector2Int(320, 568) })
        {
            var h = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); var l = FirstMatchSheet.Compute(h, SheetKind.Build); float font = FirstMatchHud.FontUnits(h.Scale); string at = " at " + v.x;
            True(l.Build.width * h.Scale >= 47.99f && l.Build.height * h.Scale >= 47.99f, "build_info: BUILD is 48 dp" + at + ": " + l.Build.height * h.Scale);
            True(l.Build.xMax <= l.Info.xMax && l.Build.y >= l.Info.y && l.Build.yMax <= l.Info.yMax && l.InfoText.xMax <= l.Build.x, "build_info: BUILD stands beside the text inside the strip" + at);
            True(l.Info.y >= h.Top.yMax && l.Info.yMax <= l.Panel.y, "build_info: the strip is between the header and the tiles" + at);
            True(LabelFits(FirstMatchSheet.BuildLabel, l.Build, font), "build_info: the word fits" + at);
            True(WrappedLines(FirstMatchSheet.InfoHint, l.Info.width - 12, font) <= 2, "build_info: the hint takes two lines" + at);
            if (v.x < 360) continue;
            foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Elf, FirstMatchRaces.Dwarf, FirstMatchRaces.Undead })
            {
                var r = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race }, null); r.bank[1] = r.bank[2] = 0;
                foreach (var kind in FirstMatchSheet.BuildKinds(race))
                {
                    int lines = WrappedLines(FirstMatchSheet.PickInfo(r, kind), l.InfoText.width - 4, font);
                    True(lines * font * 1.15f <= l.InfoText.height + .01f, "build_info: " + kind + " takes " + lines + " lines in " + l.InfoText.height + " wide " + l.InfoText.width + at + ": " + FirstMatchSheet.PickInfo(r, kind).Replace("\n", " / "));
                }
            }
        }
        // The wall and the place texts are whole in the header at 412x915 and 360x640, also while LAST ATTACK takes its right end.
        foreach (var v in new[] { new Vector2Int(412, 915), new Vector2Int(360, 640) })
        {
            var h = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); float font = FirstMatchHud.FontUnits(h.Scale);
            foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Elf, FirstMatchRaces.Dwarf, FirstMatchRaces.Undead })
                foreach (var kind in FirstMatchSheet.BuildKinds(race))
                {
                    var text = FirstMatchPlacement.StartNotice(kind); int lines = WrappedLines(text, h.Notice.width - 128 - 4, font);
                    True(lines <= 2, "build_info: '" + text + "' takes " + lines + " header lines at " + v.x);
                }
        }
    }

    static void VerifyPlacePress()
    {
        System.Func<Vector2, bool> hud = p => p.y < 60f;
        string Run(params List<TouchSample>[] frames)
        {
            var press = new FirstMatchPlacePress(); var got = "";
            foreach (var f in frames) { var e = press.Frame(f, hud); if (e != PlacePressEvent.None) got += e.ToString().Substring(0, 1); }
            return got;
        }
        Equal("HHHR", Run(TS((1, Began, 100, 300)), TS((1, Still, 100, 300)), TS((1, Moved, 200, 300)), TS((1, Ended, 200, 300))), "place_press: a press, a drag and a lift");
        Equal("HR", Run(TS((1, Began, 100, 300)), TS((1, Ended, 100, 300))), "place_press: a quick tap");
        Equal("HD", Run(TS((1, Began, 100, 300)), TS((1, Still, 100, 300), (2, Began, 200, 300)), TS((1, Still, 100, 300), (2, Ended, 200, 300)), TS((1, Ended, 100, 300))), "place_press: a second finger drops it, and the first finger does not start again");
        Equal("HD", Run(TS((1, Began, 100, 300)), TS((1, TouchPhase.Canceled, 100, 300))), "place_press: a system cancel drops it");
        Equal("", Run(TS((1, Began, 100, 30)), TS((1, Moved, 100, 300)), TS((1, Ended, 100, 300))), "place_press: a finger that began on the HUD never places");
        Equal("", Run(TS((1, Began, 100, 300), (2, Began, 200, 300)), TS((1, Ended, 100, 300)), TS((2, Ended, 200, 300))), "place_press: two fingers at once never place");
    }

    // The runtime's own TouchFrame: camera, rules and card as in a match.
    static void VerifyPlaceFinger()
    {
        var s = BuildArena(1000, 1000);
        var art = NewArt(out var camObject); var cam = camObject.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 8; cam.transform.position = new Vector3(0, 30, 0); // above the land, so a screen ray meets it
        var target = new RenderTexture(Screen.width, Screen.height, 16); cam.targetTexture = target; // screen points and HUD rects agree
        var ground = new GameObject("AI-432 ground"); var box = ground.AddComponent<BoxCollider>(); box.center = new Vector3(20, -.5f, 20); box.size = new Vector3(400, 1, 400);
        try
        {
            using (var p = new InputProbe(s))
            {
                p.Set("gameCamera", cam); p.Set("presentation", art); p.Set("touch", new FirstMatchTouch()); p.Set("desktopInput", false);
                var frame = p.Get<List<TouchSample>>("touchFrame"); var placing = p.Get<FirstMatchPlacement>("placing");
                void Run(List<TouchSample> f) { frame.Clear(); frame.AddRange(f); p.Call("TouchFrame"); p.Get<System.Action>("pendingPlacementUpdate")?.Invoke(); p.Call("PlacementUpkeep"); }
                int Count(string kind) => s.buildings.FindAll(b => b.kind == kind).Count;
                HudLayout Hud() => (HudLayout)p.Ret("Hud");
                bool IsHud(Vector2 at) => (bool)p.Ret("IsHud", at);
                void Start(string kind) { p.Select(2); p.Call("OpenSheet", SheetKind.Build, -1); p.Call("BuildTileTap", kind); p.Call("BuildButtonTap"); True(placing.Active, "place_finger: placing " + kind); p.Set("sheetShut", -10f); p.Set("menuShut", -10f); p.Call("RefreshCard"); } // batch time stands still, so the closing grace never ends by itself
                // The camera is moved so that the silhouette of a finger at `finger` stands on the given cell.
                void Aim(Vector2 finger, int cx, int cy)
                {
                    var spot = (Vector2)p.Ret("PlaceSpot", finger); var ray = cam.ScreenPointToRay(spot);
                    cam.transform.position += new Vector3(cx, 0, cy) - ray.GetPoint(-ray.origin.y / ray.direction.y); Physics.SyncTransforms();
                }
                var mid = new Vector2(Mathf.Round(Screen.width * .5f), Mathf.Round(Screen.height * .45f));
                var cells = new List<Vector2Int>();
                for (int x = 10; x < 40 && cells.Count < 3; x += 5) for (int y = 14; y < 30 && cells.Count < 3; y += 5) if (FirstMatchPlacement.Check(s, FirstMatchRaces.Farm, x, y).Length == 0) cells.Add(new Vector2Int(x, y));
                Equal(3, cells.Count, "place_finger: three legal Farm cells");

                Start(FirstMatchRaces.Farm);
                Aim(mid, cells[0].x, cells[0].y);
                True(((Vector2)p.Ret("PlaceSpot", mid)).y > mid.y + 30, "place_finger: the silhouette stands above the finger");
                True(!IsHud(mid) && !IsHud((Vector2)p.Ret("PlaceSpot", mid)), "place_finger: the test finger is on the land");
                int before = Count(FirstMatchRaces.Farm);
                Run(TS((1, Began, (int)mid.x, (int)mid.y)));
                True(placing.Set && placing.X == cells[0].x && placing.Y == cells[0].y, "place_finger: the press shows the silhouette there, at " + placing.X + "," + placing.Y);
                Equal("", p.Get<string>("ghostReason"), "place_finger: and it is green"); Equal(before, Count(FirstMatchRaces.Farm), "place_finger: nothing is built on the press");
                for (int i = 0; i < 40; i++) Run(TS((1, Still, (int)mid.x, (int)mid.y))); // a long rest is still a placement
                Run(TS((1, Ended, (int)mid.x, (int)mid.y)));
                Equal(before + 1, Count(FirstMatchRaces.Farm), "place_finger: the lift builds it, with no second tap");
                True(placing.Active && !placing.Set, "place_finger: placement stays, the silhouette is gone");

                Aim(mid, cells[1].x, cells[1].y);
                float slop = FirstMatchGesture.TouchSlopFromDpi(Screen.dpi); var from = new Vector2(mid.x - Mathf.Ceil(slop) - 20, mid.y);
                Run(TS((1, Began, (int)from.x, (int)from.y))); var home = cam.transform.position;
                Run(TS((1, Moved, (int)mid.x, (int)mid.y)));
                Equal(home, cam.transform.position, "place_finger: one finger does not pan while placing");
                True(placing.X == cells[1].x && placing.Y == cells[1].y, "place_finger: the silhouette follows the finger");
                Run(TS((1, Ended, (int)mid.x, (int)mid.y)));
                Equal(before + 2, Count(FirstMatchRaces.Farm), "place_finger: the second Farm");

                var hall = FirstMatchSimulation.Find(s, 1); Aim(mid, hall.x, hall.y);
                Run(TS((1, Began, (int)mid.x, (int)mid.y)));
                True(p.Get<string>("ghostReason").Length > 0, "place_finger: red on the Town Hall");
                Run(TS((1, Ended, (int)mid.x, (int)mid.y)));
                Equal(before + 2, Count(FirstMatchRaces.Farm), "place_finger: lifting on red builds nothing");
                var toast = p.Get<HudToast>("toast"); True(toast.Bad && toast.Text.Length > 0 && !placing.Set && placing.Active, "place_finger: and says why: " + toast.Text);

                Aim(mid, cells[2].x, cells[2].y);
                var stop = Hud().ToPixels(Hud().Stop).center;
                True(IsHud(stop), "place_finger: STOP BUILDING is HUD");
                Run(TS((1, Began, (int)mid.x, (int)mid.y))); Run(TS((1, Moved, (int)stop.x, (int)stop.y)));
                True(!placing.Set && p.Get<bool>("pressOverHud"), "place_finger: over the HUD the silhouette goes");
                Run(TS((1, Ended, (int)stop.x, (int)stop.y)));
                Equal(before + 2, Count(FirstMatchRaces.Farm), "place_finger: lifting there builds nothing"); Equal(FirstMatchRuntime.PlaceCanceled, p.Get<string>("notice"), "place_finger: and says so");
                True(placing.Active, "place_finger: placement stays");

                // A second finger drops the silhouette; the two then move the camera, and the one left does nothing.
                Aim(mid, cells[2].x, cells[2].y);
                int ax = (int)mid.x, ay = (int)mid.y;
                Run(TS((1, Began, ax, ay))); True(placing.Set, "place_finger: silhouette up");
                Run(TS((1, Still, ax, ay), (2, Began, ax + 60, ay))); True(!placing.Set, "place_finger: the second finger cancels it");
                home = cam.transform.position;
                Run(TS((1, Moved, ax, ay + 40), (2, Moved, ax + 60, ay + 40))); Run(TS((1, Moved, ax, ay + 80), (2, Moved, ax + 60, ay + 80)));
                True(cam.transform.position != home, "place_finger: two fingers pan while placing");
                Run(TS((1, Still, ax, ay + 80), (2, Ended, ax + 60, ay + 80))); Run(TS((1, Ended, ax, ay + 80)));
                Equal(before + 2, Count(FirstMatchRaces.Farm), "place_finger: and nothing is built by that gesture"); True(placing.Active, "place_finger: still placing");

                // Near the edge of the land a dragged silhouette creeps the camera; a tap there does not.
                int ex = 8;
                Run(TS((1, Began, ex, ay))); True(p.Get<float>("creepSince") < 0f, "place_finger: a press at the edge does not creep");
                Run(TS((1, Still, ex, ay))); True(p.Get<float>("creepSince") < 0f, "place_finger: nor a rest there");
                Run(TS((1, Ended, ex, ay)));
                Run(TS((1, Began, ax, ay))); Run(TS((1, Moved, ex, ay))); True(p.Get<float>("creepSince") >= 0f, "place_finger: a drag to the edge arms the creep");
                Run(TS((1, TouchPhase.Canceled, ex, ay)));

                p.Call("CardTap", FirstMatchCommandCard.StopBuilding); False(placing.Active, "place_finger: STOP BUILDING ends it");

                // Walls keep their rule: the drag draws the line, the lift builds it.
                Start(FirstMatchRaces.Wall);
                cam.transform.position = new Vector3(12, 28, -5);
                Vector2 a = default, b = default; bool found = false;
                for (int j = 1; j < 20 && !found; j++) for (int i = 1; i < 20 && !found; i++)
                {
                    var at = new Vector2(Mathf.Round(Screen.width * i / 20f), Mathf.Round(Screen.height * j / 20f));
                    var ray = cam.ScreenPointToRay(at); cam.transform.position += new Vector3(12, 0, 6) - ray.GetPoint(-ray.origin.y / ray.direction.y);
                    var to = (Vector2)cam.WorldToScreenPoint(new Vector3(15, 0, 6));
                    if (!IsHud(at) && !IsHud(to) && to.x < Screen.width && Vector2.Distance(at, to) > 40) { a = at; b = to; found = true; }
                }
                True(found, "place_finger: there is land for a wall drag"); Physics.SyncTransforms();
                int walls = Count(FirstMatchRaces.Wall); home = cam.transform.position;
                Run(TS((1, Began, (int)a.x, (int)a.y))); Run(TS((1, Moved, (int)b.x, (int)b.y)));
                Equal(walls, Count(FirstMatchRaces.Wall), "place_finger: no wall before the lift"); Equal(home, cam.transform.position, "place_finger: a wall drag does not pan");
                Run(TS((1, Ended, (int)b.x, (int)b.y)));
                Equal(walls + 4, Count(FirstMatchRaces.Wall), "place_finger: the line is built on the lift");
                p.Call("CardTap", FirstMatchCommandCard.StopBuilding); False(placing.Active, "place_finger: and STOP BUILDING ends it");
            }
        }
        finally { cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(ground); DropArt(art, camObject); }
    }

    static void VerifyHudLayout432()
    {
        foreach (var v in new[] { new Vector2Int(412, 915), new Vector2Int(360, 640), new Vector2Int(320, 568) })
        {
            var plain = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); string at = " at " + v.x; float font = FirstMatchHud.FontUnits(plain.Scale);
            var row = FirstMatchHud.AwarenessRow(plain);
            var places = new List<Rect>();
            for (int i = 0; i < FirstMatchHud.GroupSlots; i++)
            {
                var g = FirstMatchHud.GroupSlot(row, i); places.Add(g);
                True(g.width * plain.Scale >= 47.99f && g.height * plain.Scale >= 47.99f && g.x >= row.x && g.xMax <= row.xMax + .01f, "group_places: " + i + " is 48 dp in the row" + at);
                Debug.Log("AI433_GROUP_PLACE " + v.x + "x" + v.y + " " + i + " px=" + plain.ToPixels(g));
            }
            for (int i = 0; i < FirstMatchHud.AwarenessSlots; i++)
            {
                var slot = FirstMatchHud.AwarenessSlot(row, i);
                True(v.x < 360 || slot.width * plain.Scale >= 47.99f, "group_places: the row button " + i + " stays 48 dp" + at + ": " + slot.width * plain.Scale);
                foreach (var g in places) False(g.Overlaps(slot), "group_places: clear of the row buttons" + at);
            }
            for (int level = 0; level < 3; level++) True(v.x < 360 || LabelFits(FirstMatchRuntime.ZoomLabel(level), FirstMatchHud.AwarenessSlot(row, 2), font), "group_places: the zoom label " + level + " fits" + at);
            True(v.x < 360 || LabelFits("HIDE\nMAP", FirstMatchHud.AwarenessSlot(row, 1), font), "group_places: the map label fits" + at);

            foreach (var h in new[] { FirstMatchHud.WithExitRow(plain), FirstMatchHud.WithTrainStrip(plain) })
            {
                True(!h.Toast.Overlaps(h.Deselect) && !h.AlertBtn.Overlaps(h.Deselect) && !h.Deselect.Overlaps(row) && !h.Deselect.Overlaps(h.Bottom), "deselect_button: clear of the toast, the alert, the row and the bar" + at + " d=" + h.Deselect + " toast=" + h.Toast + " alert=" + h.AlertBtn + " row=" + row + " bar=" + h.Bottom + " strip=" + (h.Deselect.y < plain.Deselect.y));
                True(!h.Deselect.Overlaps(h.MiniBig) && !h.AlertBtn.Overlaps(h.MiniBig), "deselect_button: clear of the minimap" + at);
            }
            True(!FirstMatchHud.WithTrainStrip(plain).Deselect.Overlaps(FirstMatchHud.TrainStrip(plain)), "deselect_button: above the training strip" + at);
            foreach (var r in new[] { plain.Deselect, plain.Stop, plain.StopRow })
                True(r.width * plain.Scale >= 47.99f && r.height * plain.Scale >= 47.99f && r.x >= plain.InsetL && r.xMax <= plain.Width - plain.InsetR && r.yMax <= plain.Bottom.y, "deselect_button: a 48 dp button on the land above the bar" + at);
            True(LabelFits("DESELECT", plain.Deselect, font), "deselect_button: the word fits" + at);
            var icon = FirstMatchRuntime.StopIconRect(plain.Stop, false);
            True(TextW("STOP BUILDING", font) + 2 * (icon.xMax - plain.Stop.x) <= plain.Stop.width, "deselect_button: STOP BUILDING is whole beside its picture" + at);
        }
    }

    // AI-434: tap, second tap, tap on an empty place and hold, through the runtime's own press handlers.
    static void VerifyGroupButtons()
    {
        var s = CardArena(); var camObject = new GameObject("AI-434 buttons camera"); var cam = camObject.AddComponent<Camera>(); cam.transform.rotation = Quaternion.Euler(68, 0, 0);
        try
        {
            using (var p = new InputProbe(s))
            {
                p.Set("gameCamera", cam);
                HudLayout Hud() => (HudLayout)p.Ret("Hud");
                Vector2 At(int n) => Hud().ToPixels(FirstMatchHud.GroupSlot(FirstMatchHud.AwarenessRow(Hud()), n - 1)).center;
                int Count(int n) => p.Runtime.Group(n).Count;
                void Tap(int n) { True((bool)p.Ret("GroupDown", At(n)), "group_buttons: the press is taken"); p.Call("GroupUp", At(n)); p.Call("GroupFrame"); }
                void Hold(int n) { p.Call("GroupDown", At(n)); p.Set("groupPressTime", -10f); p.Call("GroupFrame"); p.Call("GroupUp", At(n)); p.Call("GroupFrame"); }

                True((bool)p.Ret("IsHud", At(1)), "group_buttons: a press on a place never reaches the land");
                Tap(1); Equal(0, Count(1), "group_buttons: an empty place with nothing selected stays empty"); Equal(FirstMatchRuntime.GroupHow, p.Get<string>("notice"), "group_buttons: and says how");
                p.Select(5, 6); Tap(1); Equal(2, Count(1), "group_buttons: a tap on an empty place saves the selection");
                p.Select(2); Tap(2); Equal(1, Count(2), "group_buttons: group 2");
                Tap(1); Equal("5,6", Sel(p), "group_buttons: a tap on a group selects it, also with other units selected"); Equal(1, Count(2), "group_buttons: and overwrites nothing");
                var home = cam.transform.position; Tap(1); True(cam.transform.position != home, "group_buttons: the second tap moves the camera there");
                p.Select(2); Hold(1); Equal("2", string.Join(",", s.armyGroups.one), "group_buttons: holding replaces the group"); Equal("2", Sel(p), "group_buttons: the release after a hold is no tap");
                p.Call("Deselect"); Hold(1); Equal("2", Sel(p), "group_buttons: a long press with nothing selected is an ordinary tap"); Equal(1, Count(1), "group_buttons: and changes no group");
                p.Call("GroupDown", At(1)); p.Call("GroupMove", At(3)); p.Call("GroupUp", At(3)); p.Call("GroupFrame"); Equal(0, Count(3), "group_buttons: sliding off gives the press up");
                p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, 12, 9); False((bool)p.Ret("GroupDown", At(1)), "group_buttons: no group buttons while placing"); False((bool)p.Ret("IsHud", At(1)), "group_buttons: their places are land then");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(camObject); }
    }

    static void VerifyDeselectButton()
    {
        var s = CardArena();
        using (var p = new InputProbe(s))
        {
            bool Shown() => (bool)p.Prop("DeselectShown");
            Vector2 Button() { var h = (HudLayout)p.Ret("Hud"); return h.ToPixels(h.Deselect).center; }
            False(Shown(), "deselect_button: nothing selected, no button");
            p.Select(5); True(Shown(), "deselect_button: a unit"); True((bool)p.Ret("IsHud", Button()), "deselect_button: a press on it never reaches the land");
            p.Call("Deselect"); False(Shown(), "deselect_button: one tap drops it"); Equal(-1, p.Selected, "deselect_button: the unit");
            p.Select(2, 3, 5); True(Shown(), "deselect_button: a group"); p.Call("Deselect"); Equal(0, p.Group.Count, "deselect_button: one tap drops the whole group");
            p.Set("siteSel", 40); True(Shown(), "deselect_button: a building"); p.Call("Deselect"); Equal(-1, p.Get<int>("siteSel"), "deselect_button: dropped");
            p.Select(2); p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, 12, 9); False(Shown(), "deselect_button: STOP BUILDING stands there while placing");
        }
        foreach (var file in Directory.GetFiles("Assets/AshAndIron/Runtime", "FirstMatch*.cs"))
        {
            var src = File.ReadAllText(file);
            True(!src.Contains("\"FOLLOW") && !src.Contains("\"CENTRE\"") && !src.Contains("followSelection"), "deselect_button: no FOLLOW or CENTRE left in " + file);
        }
    }
}
