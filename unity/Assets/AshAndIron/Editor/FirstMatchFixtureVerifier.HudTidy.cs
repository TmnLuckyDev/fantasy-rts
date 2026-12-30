using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-443: the tidier phone HUD: the minimap in the map's shape (and none in the bottom bar), a mixed army as portraits,
// empty group slots with a first-time hint, and the mark on ground nobody can reach. Layout and drawing only.
public static partial class FirstMatchFixtureVerifier
{
    // Device pixels and pixels per CSS px: 360x640 and 412x915 at DPR 2, the reference size and a narrow page.
    static readonly (float w, float h, float ratio)[] TidyViews = { (720f, 1280f, 2f), (824f, 1830f, 2f), (420f, 740f, 1f), (320f, 693f, 1f) };
    static HudLayout TidyHud((float w, float h, float ratio) v) => FirstMatchHud.Compute(v.w, v.h, new Rect(0, 0, v.w, v.h), v.ratio);

    private static void VerifyHudTidy(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try { VerifyTopMinimap(); VerifyArmyTiles(); VerifyEmptyGroups(); VerifyBlockedSpot(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" top_minimap=1 army_tiles=1 empty_groups=1 blocked_spot=1");
    }

    static void VerifyTopMinimap()
    {
        foreach (var map in FirstMatchMaps.Selectable)
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            FirstMatchTerrain.EnsureFog(s);
            for (int c = 0; c < s.humanVisibility.Length; c++) s.humanVisibility[c] = 1; // AI-475: a press on unexplored land goes elsewhere (map_messages)
            int mw = FirstMatchTerrain.Width(s), mh = FirstMatchTerrain.Height(s);
            var camObject = new GameObject("AI-443 minimap camera"); var cam = camObject.AddComponent<Camera>(); cam.transform.rotation = Quaternion.Euler(68, 0, 0);
            try
            {
                using (var p = new InputProbe(s))
                {
                    p.Set("gameCamera", cam);
                    foreach (var v in TidyViews)
                    {
                        string at = " at " + v.w + "x" + v.h + " on " + map;
                        var plain = TidyHud(v); var h = FirstMatchHud.WithMapShape(plain, mw, mh);
                        var m = h.MiniBig; float b = 2 * FirstMatchHud.MiniBigBorder, css = h.Scale / v.ratio;
                        True(m.width > 0 && Mathf.Abs((m.width - b) / (m.height - b) - mw / (float)mh) < .01f, "top_minimap: the panel wears the map's shape, no empty band " + m + at);
                        True(Mathf.Abs(m.xMax - plain.MiniBig.xMax) < .01f && m.y == plain.MiniBig.y && m.x > h.SheetRect.xMax, "top_minimap: it stays in the top right corner " + m + at);
                        True(m.width - b >= plain.MiniBig.width - b - .01f || m.height >= plain.MiniBig.height - .01f, "top_minimap: the map is not drawn smaller than before " + m + at);
                        True(m.width * css >= 44f && m.height * css >= 40f, "top_minimap: still a thumb target " + m.width * css + "x" + m.height * css + at);
                        foreach (var rows in new[] { h, FirstMatchHud.Shrunk(h, false) })
                            True(!m.Overlaps(rows.AlertBtn) && !m.Overlaps(rows.Toast) && !m.Overlaps(rows.Deselect) && !m.Overlaps(FirstMatchHud.AwarenessRow(rows)) && !m.Overlaps(rows.Bottom), "top_minimap: clear of every other touch area" + at);

                        // A press on any point of the drawn map puts the camera on that cell.
                        var map2 = (Rect)p.Ret("MiniRect", new Rect(m.x + FirstMatchHud.MiniBigBorder, m.y + FirstMatchHud.MiniBigBorder, m.width - b, m.height - b));
                        True(Mathf.Abs(map2.width - (m.width - b)) < .5f && Mathf.Abs(map2.height - (m.height - b)) < .5f, "top_minimap: the map fills the rim " + map2 + at);
                        foreach (var f in new[] { new Vector2(.02f, .02f), new Vector2(.5f, .5f), new Vector2(.97f, .1f), new Vector2(.1f, .9f) })
                        {
                            p.Call("MiniPan", map2, new Vector2(map2.x + f.x * map2.width, map2.y + f.y * map2.height));
                            const float forward = 11.3f; // FirstMatchRuntime.CameraGroundForward
                            // AI-462: world (x, y) is the centre of cell (x, y), half a cell in from the drawn map's edge.
                            True(Mathf.Abs(cam.transform.position.x - Mathf.Clamp(f.x * mw - .5f, 0, mw - 1)) < .05f && Mathf.Abs(cam.transform.position.z + forward - Mathf.Clamp((1 - f.y) * mh - .5f, 0, mh - 1)) < .05f,
                                "top_minimap: a press at " + f + " moves the camera there " + cam.transform.position + at);
                        }
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(camObject); }
        }
        var src = RuntimeSource();
        True(src.Contains("if(!overviewOpen)return;") && src.Contains("var rect=AwarenessOverviewRect(h);DrawPiece(rect);") && !src.Contains(":h.Minimap;"), "top_minimap: the bottom bar draws no minimap, the large MAP view stays");
    }

    static void VerifyArmyTiles()
    {
        foreach (var v in TidyViews)
        {
            string at = " at " + v.w + "x" + v.h;
            var h = TidyHud(v); int font = FirstMatchHud.FontUnits(h.CssScale);
            foreach (var kinds in new[] { 2, 4, 5, 8, 14 })
            {
                var plan = FirstMatchHudTidy.PlanTiles(h, kinds); string what = " for " + kinds + " kinds" + at;
                if (v.w / v.ratio >= 360 && kinds <= 5) True(!plan.More && plan.Shown == kinds, "army_tiles: five kinds all show" + what + " shown=" + plan.Shown);
                Equal(kinds, plan.Shown + plan.Hidden, "army_tiles: every kind is shown or counted in +N" + what);
                True(plan.More == plan.Hidden > 0, "army_tiles: +N stands for the hidden ones" + what);
                True(FirstMatchHudTidy.Pages(plan) * plan.Shown >= kinds, "army_tiles: the pages reach every kind" + what);
                int slots = plan.Shown + (plan.More ? 1 : 0);
                for (int i = 0; i < slots; i++)
                {
                    var r = FirstMatchHudTidy.Tile(plan, i); var press = FirstMatchHudTidy.TileTarget(h, plan, i);
                    True(r.xMin >= h.Selection.xMin && r.xMax <= h.Selection.xMax && r.yMin >= h.Selection.yMin && r.yMax <= h.Selection.yMax, "army_tiles: a tile inside the panel" + what + " " + r);
                    True(press.width * h.Scale >= h.ControlH * h.Scale - .01f && press.height >= h.ControlH - .01f, "army_tiles: a portrait is at least as large as a button" + what + " " + press);
                    if (i > 0) True(r.x >= FirstMatchHudTidy.Tile(plan, i - 1).xMax, "army_tiles: tiles do not overlap" + what);
                    if (plan.Total.width > 0) True(r.xMax <= plan.Total.xMin + .01f, "army_tiles: clear of the total" + what);
                }
                if (plan.Total.width > 0) True(plan.Total.xMax <= h.Selection.xMax + .01f && LabelFits("units", plan.Total, font), "army_tiles: the total stands beside them" + what + " " + plan.Total);
            }
        }
        var s = CardArena(); var tally = new List<FirstMatchHudTidy.Kind>();
        FirstMatchHudTidy.Tally(s, new List<int> { 2, 5, 6 }, tally);
        True(tally.Count == 2 && tally[0].Combat && tally[0].Count == 2 && !tally[1].Combat && tally[1].Count == 1, "army_tiles: soldiers first, then workers, each with its count");
        True(RuntimeSource().Contains("if(tally.Count>1){DrawArmyTiles(h,group);return;}"), "army_tiles: the panel draws a mixed selection as tiles");
    }

    // AI-306: a tap on a portrait of a mixed selection, through the browser bridge's handlers and the frame that applies it.
    private static void VerifyKindTap(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var s = CardArena(); var camObject = new GameObject("AI-306 camera"); var cam = camObject.AddComponent<Camera>(); cam.transform.rotation = Quaternion.Euler(68, 0, 0);
        try
        {
            FirstMatchSimulation.Add(s, 54, 0, FirstMatchTroops.Archer, 9, 16, FirstMatchTroops.ArcherHp); s.nextId = 60; Refog(s);
            using (var p = new InputProbe(s))
            {
                p.Set("gameCamera", cam);
                p.Set("hud", TidyHud(TidyViews[0])); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea); // a 360x640 phone at DPR 2
                HudLayout Hud() => (HudLayout)p.Ret("Hud");
                Vector2 At(string kind)
                {
                    var tally = new List<FirstMatchHudTidy.Kind>(); FirstMatchHudTidy.Tally(s, p.Group, tally);
                    var h = Hud(); var plan = FirstMatchHudTidy.PlanTiles(h, tally.Count);
                    int i = tally.FindIndex(k => k.Name == kind); True(i >= 0 && i < plan.Shown, "kind_tap: the portrait of " + kind + " is shown");
                    return h.ToPixels(FirstMatchHudTidy.TileTarget(h, plan, i)).center;
                }
                void Release(Vector2 at) { p.Call("EndCardTouch", at); p.Call("ArmyTileFrame"); }
                void Tap(Vector2 at) { True((bool)p.Ret("BeginCardTouch", at), "kind_tap: the portrait takes the press"); Release(at); }
                string archers = "52,54";

                p.Select(2, 51, 52, 54); var archer = At(FirstMatchTroops.Archer);
                True((bool)p.Ret("IsHud", archer), "kind_tap: a press on a portrait never reaches the land");
                Tap(archer); Equal(archers, Sel(p), "kind_tap: a tap keeps only that kind, worker and pikeman drop out");
                False((bool)p.Ret("ArmyTileDown", archer), "kind_tap: a one-kind card has no portrait buttons");
                p.Call("GroupDown", Hud().ToPixels(FirstMatchHud.GroupSlot(FirstMatchHud.AwarenessRow(Hud()), 0)).center);
                p.Call("GroupUp", Hud().ToPixels(FirstMatchHud.GroupSlot(FirstMatchHud.AwarenessRow(Hud()), 0)).center); p.Call("GroupFrame");
                Equal(archers, string.Join(",", s.armyGroups.one), "kind_tap: group 1 saves them");
                p.Call("Deselect"); p.Call("RefreshCard"); p.Call("CardTap", FirstMatchCommandCard.Army); Equal(string.Join(",", FirstMatchGroup.Army(s)), Sel(p), "kind_tap: SELECT ARMY gives the whole army back");

                p.Select(2, 51, 52, 54); var at = At(FirstMatchTroops.Archer);
                p.Call("BeginCardTouch", at); p.Call("MoveCardTouch", at + new Vector2(0, 400)); Release(at);
                Equal(4, p.Group.Count, "kind_tap: sliding off gives the press up");
                p.Set("selectMode", true); Tap(at); Equal(archers, Sel(p), "kind_tap: the same while SELECT is on"); p.Set("selectMode", false);

                p.Select(2, 51, 52, 54); var pike = At(FirstMatchTroops.Pikeman);
                p.Call("BeginCardTouch", pike); FirstMatchSimulation.Find(s, 51).hp = 0; p.Call("SelectionUpkeep"); Release(pike);
                Equal("2,52,54", Sel(p), "kind_tap: a kind that died under the finger changes nothing");
                p.Select(2, 52, 54); var held = At(FirstMatchTroops.Archer);
                p.Call("BeginCardTouch", held); FirstMatchSimulation.Find(s, 54).hp = 0; p.Call("SelectionUpkeep"); Release(held);
                Equal("52", Sel(p), "kind_tap: the survivors of the pressed kind are kept");

                p.Select(2, 52); var paused = At(FirstMatchTroops.Archer); p.Set("pausedState", true); Tap(paused);
                Equal(2, p.Group.Count, "kind_tap: no selecting while paused"); p.Set("pausedState", false);
                p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, 12, 9); False((bool)p.Ret("ArmyTileDown", paused), "kind_tap: no portrait buttons while placing");
                p.Call("FinishPlacement", true);

                // Seven kinds do not fit: the last cell turns the page and comes round again.
                var kinds = new[] { FirstMatchRaces.Footman, FirstMatchRaces.Crossbowman, FirstMatchRaces.SiegeEngine, FirstMatchRaces.Knight };
                for (int i = 0; i < kinds.Length; i++) FirstMatchSimulation.Add(s, 60 + i, 0, kinds[i], 7 + i, 18, 50);
                s.nextId = 70; Refog(s); FirstMatchSimulation.Find(s, 51).hp = FirstMatchTroops.PikemanHp;
                p.Select(2, 50, 51, 52, 60, 61, 62, 63); p.Call("SelectionUpkeep");
                var seven = new List<FirstMatchHudTidy.Kind>(); FirstMatchHudTidy.Tally(s, p.Group, seven);
                var hud = Hud(); var paged = FirstMatchHudTidy.PlanTiles(hud, seven.Count);
                True(paged.More && seven.Count == 8, "kind_tap: eight kinds page");
                var more = hud.ToPixels(FirstMatchHudTidy.TileTarget(hud, paged, paged.Shown)).center;
                var cell = hud.ToPixels(FirstMatchHudTidy.TileTarget(hud, paged, 0)).center;
                Tap(more); Equal(8, p.Group.Count, "kind_tap: +N only turns the page");
                Tap(cell); Equal(seven[paged.Shown].Name, FirstMatchSimulation.Find(s, p.Selected).kind, "kind_tap: the first cell of page two is the next kind");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(camObject); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" kind_tap=1");
    }

    static void VerifyEmptyGroups()
    {
        foreach (var v in TidyViews)
        {
            string at = " at " + v.w + "x" + v.h;
            var plain = TidyHud(v); var h = FirstMatchHud.WithMapShape(plain, 88, 40);
            var row = FirstMatchHud.AwarenessRow(h); float css = h.Scale / v.ratio;
            for (int i = 0; i < FirstMatchHud.GroupSlots; i++)
            {
                var slot = FirstMatchHud.GroupSlot(row, i);
                if (v.w / v.ratio >= 360) True(slot.width * css >= 43.99f && slot.height * css >= 43.99f, "empty_groups: the slot stays 44 CSS px" + at + " " + slot.width * css);
            }
            var hint = FirstMatchHudTidy.HintRect(h); int font = FirstMatchHud.FontUnits(h.CssScale);
            True(!hint.Overlaps(h.Deselect) && !hint.Overlaps(row) && !hint.Overlaps(h.Toast) && !hint.Overlaps(h.AlertBtn) && !hint.Overlaps(h.MiniBig) && hint.xMin >= h.InsetL, "empty_groups: the hint covers no button" + at + " " + hint);
            if (v.w / v.ratio >= 360)
                foreach (var line in FirstMatchHudTidy.HintText.Split('\n')) True(TextW(line, font) + 16f <= hint.width, "empty_groups: the hint fits '" + line + "'" + at);
        }
        bool had = PlayerPrefs.HasKey(FirstMatchHudTidy.HintSeenKey); int old = PlayerPrefs.GetInt(FirstMatchHudTidy.HintSeenKey, 0);
        try
        {
            PlayerPrefs.DeleteKey(FirstMatchHudTidy.HintSeenKey);
            var s = CardArena();
            using (var p = new InputProbe(s))
            {
                p.Select(2); False((bool)p.Ret("HoldHintDue"), "empty_groups: a worker is no army, no hint");
                p.Select(5, 6); False((bool)p.Ret("HoldHintDue"), "empty_groups: ARMY has priority while the selection is partial");
                p.Select(FirstMatchGroup.Army(s)); True((bool)p.Ret("HoldHintDue"), "empty_groups: selecting the full army brings the hint");
                p.Call("SaveGroup", 1); False((bool)p.Ret("HoldHintDue"), "empty_groups: a saved group ends it");
                Equal(FirstMatchGroup.Army(s).Length, p.Runtime.Group(1).Count, "empty_groups: the group is made as before");
            }
            var fresh = CardArena();
            using (var p = new InputProbe(fresh)) { p.Select(FirstMatchGroup.Army(fresh)); False((bool)p.Ret("HoldHintDue"), "empty_groups: it comes only once"); }
        }
        finally
        {
            if (had) PlayerPrefs.SetInt(FirstMatchHudTidy.HintSeenKey, old); else PlayerPrefs.DeleteKey(FirstMatchHudTidy.HintSeenKey);
        }
        var src = System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.GroupButtons.cs");
        True(src.Contains("DrawEmptyGroup(r, n, h.CssScale, groupable);") && src.Contains("DrawHoldHint(h);"), "empty_groups: the runtime draws the tiles and the hint");
    }

    static void VerifyBlockedSpot()
    {
        var s = CardArena();
        int bx = -1, by = -1;
        for (int y = 0; y < FirstMatchTerrain.Height(s) && bx < 0; y++)
            for (int x = 0; x < FirstMatchTerrain.Width(s) && bx < 0; x++)
                if (!FirstMatchTerrain.IsPassable(s, x, y)) { bx = x; by = y; }
        True(bx >= 0, "blocked_spot: the arena has blocked ground");
        True(FirstMatchHudTidy.SpotRefused(FirstMatchSimulation.Issue(CardArena(), 0, 5, "Move", bx, by, 0)), "blocked_spot: the refusal of blocked ground is a spot refusal");
        True(FirstMatchHudTidy.SpotRefused(FirstMatchSimulation.ShipWaterNotice) && FirstMatchHudTidy.SpotRefused(FirstMatchNav.NoPathNotice), "blocked_spot: so are land for a ship and no path");
        False(FirstMatchHudTidy.SpotRefused("Resume before issuing orders.") || FirstMatchHudTidy.SpotRefused("Select a unit first."), "blocked_spot: a pause or no selection is not");
        Unit(s, 61, 0, FirstMatchRaces.Kind("human", Role.Transport), 8, 12, "Idle");
        True(FirstMatchHudTidy.NobodyReaches(s, new[] { 61 }, 14, 11), "blocked_spot: a ship cannot reach dry ground");
        False(FirstMatchHudTidy.NobodyReaches(s, new[] { 61, 5 }, 14, 11) || FirstMatchHudTidy.NobodyReaches(s, new int[0], 14, 11), "blocked_spot: one walker that can is enough");
        var seen = CardArena(); // AI-078: only explored blocked ground refuses; unexplored ground answers like open ground
        seen.humanVisibility = FirstMatchTerrain.EnsureFog(seen); seen.humanVisibility[by * FirstMatchTerrain.Width(seen) + bx] = 1;
        using (var p = new InputProbe(seen))
        {
            p.Select(5);
            p.Call("Issue", "Move", bx, by, 0);
            True(p.Get<float>("blockedUntil") > 0f && p.Get<Vector2>("blockedAt") == new Vector2(bx, by), "blocked_spot: a refused walk leaves the cross on the spot");
            p.Call("Issue", "Move", 14, 11, 0);
            Equal(0f, p.Get<float>("blockedUntil"), "blocked_spot: the next good order takes it away");
        }
        var px = FirstMatchHudTidy.CrossPixels(); int n = FirstMatchHudTidy.BlockedTextureSize;
        True(px[n * (n / 2) + n / 2].a == 255 && px[n * (n / 4) + n / 4].a == 255 && px[n * (n - 4) + n / 2].a == 0 && px[n * (n / 2) + 3].a == 0, "blocked_spot: a cross, not the move ring");
    }
}
