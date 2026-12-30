using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-475 map_messages: the large MAP view frames the explored land and never a secret, a tap on a map means the cell drawn there and never
// leaves the camera in the dark, one place for messages clear of the Hall and the orders, a row tap trains one, MENU and BASE are 48 px high.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunMapMessages() { var k = new StringBuilder(); VerifyMapMessages(k); Debug.Log("AI475_MAP_MESSAGES_SUCCEEDED" + k); }

    static readonly (int w, int h)[] MapViews = { (320, 568), (360, 640), (412, 915) };

    static void VerifyMapMessages(StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; var said = new StringBuilder();
        try
        {
            Debug.unityLogger.logEnabled = false;
            MapFrames(said); MessagePlace(); RowTap(); TallTopButtons(); OneWayBack();
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("MAPFRAME " + said);
        keys.Append(" map_messages=1");
    }

    // The explored cells of the view round a middle point.
    static int LitInView(Vector2 middle, float halfW, float low, float high, int[] fog, int w, int h)
    {
        int n = 0;
        for (int i = 0; i < fog.Length; i++)
            if (fog[i] > 0 && i % w >= middle.x - halfW && i % w <= middle.x + halfW && i / w >= middle.y + low && i / w <= middle.y + high) n++;
        return n;
    }

    static void MapFrames(StringBuilder said)
    {
        const float forward = 11.3f;
        foreach (var map in FirstMatchMaps.Selectable)
        foreach (var v in MapViews)
        {
            string at = " on " + map + " at " + v.w + "x" + v.h;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
            int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s); var fog = s.humanVisibility;
            var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
            var camObject = new GameObject("map camera"); var cam = camObject.AddComponent<Camera>(); var target = new RenderTexture(v.w * 2, v.h * 2, 0);
            cam.orthographic = true; cam.targetTexture = target; cam.transform.rotation = Quaternion.Euler(68, 0, 0);
            cam.orthographicSize = Mathf.Max(12.8f, 7f * v.h / v.w); cam.transform.position = new Vector3(hall.x, 28, hall.y - forward);
            try
            {
                using var p = new InputProbe(s);
                var tall = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f);
                p.Set("gameCamera", cam); p.Set("hud", tall); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
                p.Set("overviewOpen", true);
                var l = (HudLayout)p.Ret("Hud"); var area = FirstMatchRuntime.OverviewArea(l);
                FirstMatchRuntime.ViewOnGround(68, cam.orthographicSize, cam.pixelWidth, cam.pixelHeight, tall.BottomPixels, l.TopPixels, out float halfW, out float low, out float high);
                foreach (bool whole in new[] { false, true })
                {
                    string how = (whole ? " whole" : " my land") + at;
                    p.Set("mapWhole", whole); p.Set("largeState", null);
                    var window = (Rect)p.Ret("LargeWindow", l); var panel = (Rect)p.Ret("AwarenessOverviewRect", l);
                    var drawn = new Rect(panel.x + 3, panel.y + 3, panel.width - 6, panel.height - 6);
                    True(panel.x >= area.x - .01f && panel.xMax <= area.xMax + .01f && panel.y >= area.y - .01f && panel.yMax <= area.yMax + .01f && !panel.Overlaps(FirstMatchRuntime.ZoomRect(l)) && !panel.Overlaps(l.Bottom), "map_messages: the large map stays in its place " + panel + how);
                    True(Mathf.Abs(panel.width - area.width) < .5f || Mathf.Abs(panel.height - area.height) < .5f, "map_messages: and is as large as the place allows " + panel + " " + area + how);
                    True(Mathf.Abs(drawn.width / window.width - drawn.height / window.height) < .01f, "map_messages: cells stay square" + how);
                    True(window.x >= -.001f && window.y >= -.001f && window.xMax <= w + .001f && window.yMax <= h + .001f, "map_messages: the window is on the map " + window + how);
                    if (whole) Equal(new Rect(0, 0, w, h), window, "map_messages: the switch shows the whole map" + how);
                    else
                    {
                        True(Holds(window, fog, w), "map_messages: everything explored is in the window " + window + how);
                        said.Append(map + "@" + v.w + " window=" + window.width.ToString("0") + "x" + window.height.ToString("0") + " cell_px=" + (drawn.width / window.width * l.Scale / 2f).ToString("0.0") + "; ");
                        // nothing unexplored shapes the frame: a stranger out there changes nothing
                        var stranger = new MatchUnit { id = 9999, team = 1, kind = FirstMatchRaces.Grunt, x = w - 1 - hall.x, y = h - 1 - hall.y, hp = 10 };
                        s.units.Add(stranger); p.Set("largeState", null); Equal(window, (Rect)p.Ret("LargeWindow", l), "map_messages: an unseen enemy does not move the frame" + how); s.units.Remove(stranger);
                    }
                    for (int y = 0; y < h; y += 3)
                    for (int x = 0; x < w; x += 3)
                    {
                        var at2 = FirstMatchMiniMap.ToMap(drawn, window, x, y);
                        if (!drawn.Contains(at2)) continue;
                        Equal(new Vector2Int(x, y), FirstMatchMapOrder.Cell(drawn, at2, window, w, h), "map_messages: a tap means the cell drawn there" + how);
                        cam.transform.position = new Vector3(hall.x, 28, hall.y - forward); p.Set("miniView", window); p.Call("MiniPan", drawn, at2);
                        var went = new Vector2(cam.transform.position.x, cam.transform.position.z + forward);
                        if (fog[y * w + x] > 0) True(Vector2.Distance(went, new Vector2(x, y)) < .05f, "map_messages: an explored spot is where the camera goes " + went + " " + x + "," + y + how);
                        else
                        {
                            int lit = LitInView(went, halfW, low, high, fog, w, h), most = LitInView(new Vector2(hall.x, hall.y), halfW, low, high, fog, w, h);
                            True(lit >= Mathf.Min(FirstMatchRuntime.LitShare * 2 * halfW * (high - low), .8f * most) - 1, "map_messages: the camera never ends in the dark: " + lit + " of " + most + " from " + x + "," + y + " at " + went + how);
                            var pos = cam.transform.position; Vector3 Edge(Vector3 q) => FirstMatchRuntime.ClampToMap(q, 68, cam.orthographicSize, cam.pixelWidth, cam.pixelHeight, tall.BottomPixels, l.TopPixels + FirstMatchRuntime.TopSlack(tall, cam.pixelHeight), w, h);
                            True(Vector3.Distance(pos, Edge(FirstMatchRuntime.KeepExplored(pos, 68, cam.orthographicSize, cam.pixelWidth, cam.pixelHeight, tall.BottomPixels, l.TopPixels, fog, w, h))) < .05f, "map_messages: and the camera rests there" + how);
                        }
                    }
                }
                // an armed order can be aimed anywhere, and the frame holds still under a finger
                p.Set("mapWhole", false); p.Set("largeState", null); var held = (Rect)p.Ret("LargeWindow", l);
                p.Set("miniMouseDrag", true); cam.transform.position += new Vector3(30, 0, 0); p.Set("largeFrame", -1);
                Equal(held, (Rect)p.Ret("LargeWindow", l), "map_messages: the frame holds still under a finger" + at);
                p.Set("miniMouseDrag", false); p.Set("armed", FirstMatchCommandCard.ArmAdvance);
                Equal(new Rect(0, 0, w, h), (Rect)p.Ret("LargeWindow", l), "map_messages: an armed order sees the whole map" + at);
            }
            finally { cam.targetTexture = null; Object.DestroyImmediate(target); Object.DestroyImmediate(camObject); }
        }
    }

    static void MessagePlace()
    {
        var s = BuildArena(2000, 2000);
        using var p = new InputProbe(s);
        foreach (var v in MapViews)
        {
            string at = " at " + v.w + "x" + v.h;
            var tall = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f);
            p.Set("hud", tall); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
            var h = (HudLayout)p.Ret("Hud");
            float three = 3 * FirstMatchHud.FontUnits(h.CssScale) * 1.2f + 12;
            var slot = (Rect)p.Ret("MessageRect", h, three);
            True(slot.y >= h.Top.yMax && slot.xMin >= h.InsetL && slot.xMax <= h.Width - h.InsetR && slot.width >= 200f, "map_messages: the message stands under the top bar " + slot + at);
            True(!slot.Overlaps(h.Bottom) && !slot.Overlaps(h.Deselect) && !slot.Overlaps(h.AlertBtn) && !(h.MiniBig.width > 0 && slot.Overlaps(h.MiniBig)), "map_messages: clear of the orders and the minimap " + slot + at);
            // the opening view holds the Hall in the middle of the screen; its roof starts about 120 CSS px above that
            True(slot.yMax * h.Scale / 2f <= v.h * .5f - 120f, "map_messages: never over the Hall: ends at " + slot.yMax * h.Scale / 2f + at);
            p.Set("menuOpen", true);
            var low = (Rect)p.Ret("MessageRect", h, three);
            True(Mathf.Abs(low.yMax - h.Toast.yMax) < .01f, "map_messages: under an open menu the message stays low" + at);
            p.Set("menuOpen", false);
            if (v.w == 412) // an armed order widens the small map; the banner goes under it, still above the Hall
            {
                p.Set("armed", FirstMatchCommandCard.ArmAdvance);
                var armedView = (HudLayout)p.Ret("Hud"); var banner = (Rect)p.Ret("MessageRect", armedView, three);
                True(banner.y >= armedView.MiniBig.yMax && banner.yMax * armedView.Scale / 2f <= v.h * .5f - FirstMatchRuntime.HallAbove, "map_messages: the armed banner stands under the wide map " + banner + at);
                p.Set("armed", "");
            }
        }
        var view = (HudLayout)p.Ret("Hud");
        p.Set("notice", "Town Hall selected."); p.Set("noticeUntil", float.MaxValue);
        True((bool)p.Ret("MessageUp", view), "map_messages: a notice takes the place from the goal line");
        var toast = p.Get<HudToast>("toast");
        toast.Show("Not enough gold", Time.unscaledTime);
        Equal("Not enough gold", (string)p.Ret("BottomLine", view), "map_messages: an answer comes before the notice");
        True(RuntimeSource().Contains("if(IsPractice||line.Length==0||menuOpen||sheet!=SheetKind.None||overviewOpen||BottomLine(h).Length>0||HoldHintVisible)return;"), "map_messages: and the notice waits for it: one box");
        Equal(FirstMatchAttackAlert.ArmyText, (string)p.Ret("AttackHeaderText", view, new FirstMatchAttackAlert.Entry { Kind = "army" }), "map_messages: the attack words use the message place");
        True(System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.HudTidy.cs").Contains("bool HoldHintEligible => !IsPractice && armed.Length == 0 && !toast.Active(Time.unscaledTime) &&"), "map_messages: the hold hint never stands beside an answer");
        toast.Clear(); p.Set("notice", ""); False((bool)p.Ret("MessageUp", view), "map_messages: then the goal line has it again");
    }

    static void RowTap()
    {
        foreach (var v in MapViews)
        {
            string at = " at " + v.w + "x" + v.h;
            var h = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f); var row = FirstMatchRecruit.Row(h, 0, 0);
            var name = new Vector2(row.x + row.width * .3f, row.center.y);
            Equal(1, FirstMatchRecruit.TapAmount(h, row, name, false), "map_messages: a tap on the name trains one" + at);
            Equal(1, FirstMatchRecruit.TapAmount(h, row, FirstMatchRecruit.Plus(h, row, false).center, false), "map_messages: +1 trains one" + at);
            Equal(FirstMatchRecruit.Batch, FirstMatchRecruit.TapAmount(h, row, FirstMatchRecruit.Plus(h, row, true).center, false), "map_messages: +5 stays" + at);
            Equal(1, FirstMatchRecruit.TapAmount(h, row, FirstMatchRecruit.Plus(h, row, true).center, true), "map_messages: a hero is never five" + at);
        }
        var s = BuildArena(2000, 2000); s.bank[0] = 5000; s.used[0] = 0;
        var barracks = Placed(s, FirstMatchRaces.Barracks, 14, 10); Placed(s, FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Farm), 20, 20);
        using var p = new InputProbe(s);
        var tall = FirstMatchHud.Compute(824, 1830, new Rect(0, 0, 824, 1830), 2f);
        p.Set("hud", tall); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea); p.Set("sheet", SheetKind.Recruit);
        var hud = (HudLayout)p.Ret("Hud");
        var rows = (List<RecruitRow>)p.Ret("RecruitRows"); int n = rows.FindIndex(r => r.kind == FirstMatchRaces.Footman);
        var spot = FirstMatchRecruit.Row(hud, n, 0); spot.width *= .4f;
        var point = hud.ToPixels(spot).center;
        True((bool)p.Ret("RecruitDown", point), "map_messages: the row owns the touch"); p.Call("RecruitUp", point);
        Equal(1, barracks.queued, "map_messages: the row tap queued one Footman");
        int locked = rows.FindIndex(r => r.locked.Length > 0 && FirstMatchRecruit.Layout(hud).Body.Contains(FirstMatchRecruit.Row(hud, rows.IndexOf(r), 0).center));
        if (locked >= 0) { var q = hud.ToPixels(FirstMatchRecruit.Row(hud, locked, 0)).center; p.Ret("RecruitDown", q); p.Call("RecruitUp", q); Equal(1, barracks.queued, "map_messages: a locked row does nothing"); }
        False((bool)p.Ret("HeroTaken"), "map_messages: no hero yet, the hall shows the price");
        s.units.Add(new MatchUnit { id = 7777, team = 0, kind = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Vanguard), x = 5, y = 5, hp = 100 });
        True((bool)p.Ret("HeroTaken"), "map_messages: with a living hero the hall says one at a time");
    }

    static void TallTopButtons()
    {
        foreach (var v in MapViews)
        {
            string at = " at " + v.w + "x" + v.h;
            var h = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f); float css = h.Scale / 2f;
            True(h.Menu.height * css >= 47.9f && h.Base.height * css >= 47.9f, "map_messages: MENU and BASE are 48 px high: " + h.Menu.height * css + at);
            True(h.Menu.yMax <= h.Top.yMax && h.Base.xMax <= h.Resources[0].x && !h.Menu.Overlaps(h.Base) && (h.MiniBig.width <= 0 || h.MiniBig.y >= h.Top.yMax), "map_messages: inside the top bar" + at);
        }
    }

    static void OneWayBack()
    {
        var s = BuildArena(100, 100); int loads = 0;
        var f = MakeFlow(new MemorySetupStore(), true, resume: () => loads++, state: () => s);
        True(f.SetupVisible && f.CanReturn && f.HasSave, "map_messages: a menu opened over a saved match");
        True(f.Continue(10f) && !f.SetupVisible && loads == 0, "map_messages: its one button returns to the match as it is");
        var g = MakeFlow(new MemorySetupStore(), true, resume: () => loads++);
        g.Continue(10f); Equal(1, loads, "map_messages: with no match behind the menu it loads the save");
        foreach (var v in MapViews)
        {
            var h = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f);
            var l = FirstMatchSetupScreen.Compute(h, true, false, 5, true);
            True(l.Back.width == 0 && l.Resume.width > 0, "map_messages: no second way back in the lobby at " + v.w);
        }
    }
}
