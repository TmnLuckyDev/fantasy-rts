using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-392 hud_polish: a unit hidden behind a building never takes its tap (IDLE still finds it); the camera keeps the land on the map at every zoom and a new
// match opens on the Hall; information toasts are neutral; the STOP BUILDING icon has its own column; the rally line and flag stay on the land; the build info
// names a building once; LAST ATTACK stays inside the header; the training card does not repeat the strip; the build sheet leaves more map.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunHudPolish() { var k = new StringBuilder(); VerifyHudPolish(k); Debug.Log("AI392_HUD_POLISH_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyHudPolish(StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // staged runtime diagnostics stay out of the pins
        try { PolishHiddenUnits(); PolishCamera(); PolishHud(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" hud_polish=1");
    }

    static void PolishHiddenUnits()
    {
        var was = FirstMatchAtlasArt.Forced;
        try
        {
            FirstMatchAtlasArt.Force(true); Equal(true, FirstMatchAtlasArt.Enabled, "hud_polish: atlas art");
            var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
            var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
            var own = s.units.FindAll(u => u.team == 0 && !FirstMatchSimulation.IsHeadquarters(u));
            using (var stage = new TouchStage(s))
            {
                var p = stage.P; float close = Mathf.Max(12.8f, 7f / stage.Cam.aspect);
                stage.Frame(hall, close);
                // The nine Town Hall taps of the AI-391 retest (CSS pixels of 412x839, DPR 2, camera at BASE).
                var taps = new[] { (180, 385), (165, 385), (209, 358), (238, 358), (209, 400), (200, 375), (180, 350), (170, 330), (165, 385) };
                var world = new List<Vector3>(); int onHall = 0;
                for (int i = 0; i < taps.Length; i++)
                {
                    var at = new Vector2(taps[i].Item1 * 2, 1678 - taps[i].Item2 * 2);
                    var ray = stage.Cam.ScreenPointToRay(at); world.Add(ray.GetPoint(-ray.origin.y / ray.direction.y));
                    stage.TapScreen(at);
                    var picked = own.Find(u => u.id == p.Selected); // AI-448: a tap on a hidden unit's outline is that unit's
                    if (p.Selected == hall.id) onHall++;
                    True(p.Selected == hall.id || picked != null && ViewOpaque(stage, ViewSprite(stage, picked.id), at), "hud_polish: retest Hall tap " + i + " selects the Town Hall or the outlined unit under it, got " + p.Selected);
                }
                True(onHall >= 6, "hud_polish: the Town Hall still takes the retest taps beside the outlines, " + onHall + " of " + taps.Length);
                // Real start positions: a unit whose body centre is painted over gives the Hall, every other one gives a unit.
                int hidden = 0, seen = 0; MatchUnit hiddenWorker = null;
                foreach (var u in own)
                {
                    var at = stage.Body(u).center; var cover = (MatchUnit)p.Ret("CoverAt", at);
                    p.Set("armed", FirstMatchCommandCard.ArmAttack); bool covered = (bool)p.Ret("Covered", u, cover); p.Set("armed", ""); // armed: painted over (AI-392); unarmed the outline is tappable (AI-448)
                    bool outlined = ViewOpaque(stage, ViewSprite(stage, u.id), at);
                    stage.TapScreen(at);
                    if (covered) { hidden++; if (FirstMatchSimulation.IsWorker(u)) hiddenWorker = u; True((p.Selected == u.id) == outlined, "hud_polish: a hidden unit wins only on its outline (" + u.kind + " #" + u.id + ")"); }
                    else { seen++; True(p.Selected > 0 && p.Selected != hall.id, "hud_polish: a visible start unit wins on its body (" + u.kind + " #" + u.id + ")"); }
                }
                True(hidden > 0 && seen > 0 && hiddenWorker != null, "hud_polish: the start has hidden workers and visible units (" + hidden + "/" + seen + ")");
                // IDLE still reaches the hidden worker.
                bool found = false;
                for (int i = 0; i < own.Count && !found; i++) { p.Call("SelectIdleWorker"); found = p.Selected == hiddenWorker.id; }
                True(found, "hud_polish: the IDLE button finds the hidden worker");

                // Behind a second building: the building; in front of it: the unit. Armed ATTACK still reaches a hidden enemy.
                var barracks = Producer(s, 900, 0, "Barracks", hall.x + 8, hall.y);
                var soldier = own.Find(u => !FirstMatchSimulation.IsWorker(u));
                int ox = soldier.x, oy = soldier.y;
                foreach (var dy in new[] { 1, -2 })
                {
                    soldier.x = barracks.x; soldier.y = barracks.y + dy; stage.Frame(hall, close);
                    var at = stage.Body(soldier).center; var outlined = ViewOpaque(stage, ViewSprite(stage, soldier.id), at); stage.TapScreen(at);
                    if (dy > 0) True(outlined ? p.Selected == soldier.id : p.Get<int>("siteSel") == barracks.id, "hud_polish: a unit behind the Barracks takes a tap on its outline only (AI-448), got unit " + p.Selected);
                    else Equal(soldier.id, p.Selected, "hud_polish: a unit in front of the Barracks wins on its own body");
                }
                soldier.x = ox; soldier.y = oy;
                var grunt = Unit(s, 901, 1, "Grunt", hiddenWorker.x, hiddenWorker.y, "Stop"); hiddenWorker.x = hall.x + 14;
                s.humanVisibility = new int[FirstMatchTerrain.Width(s) * FirstMatchTerrain.Height(s)]; for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = 2; // the enemy is in sight
                stage.Frame(hall, close);
                var spot = stage.Body(grunt).center;
                p.Select(soldier.id); p.Set("armed", FirstMatchCommandCard.ArmAttack); p.Set("tapScreen", spot);
                True((bool)p.Ret("Covered", grunt, p.Ret("CoverAt", spot)), "hud_polish: the Grunt stands behind the Hall");
                var ground = stage.Cam.ScreenPointToRay(spot); var g = ground.GetPoint(-ground.origin.y / ground.direction.y);
                p.Touch(Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.z));
                Equal("Attack", soldier.order, "hud_polish: an armed ATTACK still hits the enemy behind the own Hall");
            }
        }
        finally { FirstMatchAtlasArt.Force(was); }
    }

    static void PolishCamera()
    {
        foreach (var size in new[] { new Vector2Int(412, 839), new Vector2Int(839, 412) })
        {
            var h = FirstMatchHud.Compute(size.x, size.y, new Rect(0, 0, size.x, size.y));
            var camObject = new GameObject("hud_polish camera"); var cam = camObject.AddComponent<Camera>(); cam.orthographic = true; cam.transform.rotation = Quaternion.Euler(68, 0, 0);
            var target = new RenderTexture(size.x, size.y, 16); cam.targetTexture = target;
            try
            {
                float close = Mathf.Max(12.8f, 7f / cam.aspect), far = FirstMatchRuntime.ZoomFar(close);
                foreach (var map in new[] { new Vector2Int(88, 40), new Vector2Int(FirstMatchPath.Width, FirstMatchPath.Height) })
                    foreach (float zoom in new[] { close, FirstMatchRuntime.ZoomNormal(close), (close + far) * .5f, far })
                        foreach (var corner in new[] { new Vector2(-500, -500), new Vector2(500, -500), new Vector2(-500, 500), new Vector2(500, 500) })
                        {
                            cam.orthographicSize = zoom;
                            cam.transform.position = FirstMatchRuntime.ClampToMap(new Vector3(corner.x, 28, corner.y), 68, zoom, size.x, size.y, h.BottomPixels, h.TopPixels, map.x, map.y);
                            var low = Ground(cam, new Vector2(0, h.BottomPixels)); var high = Ground(cam, new Vector2(size.x, size.y - h.TopPixels));
                            string tag = size.x + "x" + size.y + " map " + map.x + " zoom " + zoom.ToString("0.0") + " corner " + corner;
                            Axis(low.x, high.x, map.x, "x " + tag); Axis(low.z, high.z, map.y, "z " + tag);
                        }
            }
            finally { cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(camObject); }
        }
        // The runtime: panning is clamped each frame and every new match opens on the Hall at the default zoom.
        var stageCam = new GameObject("hud_polish runtime camera"); var c = stageCam.AddComponent<Camera>(); c.orthographic = true; c.transform.rotation = Quaternion.Euler(68, 0, 0);
        var rt = new RenderTexture(412, 839, 16); c.targetTexture = rt;
        try
        {
            using var p = new InputProbe(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings()));
            var h = FirstMatchHud.Compute(412, 839, new Rect(0, 0, 412, 839));
            p.Set("gameCamera", c); p.Set("density", false); p.Set("hud", h); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
            float zoom = Mathf.Max(12.8f, 7f / Mathf.Max(.1f, (float)Screen.width / Screen.height));
            c.orthographicSize = zoom; c.transform.position = new Vector3(-400, 28, -400); p.Call("ClampCamera");
            var onMap = FirstMatchRuntime.ClampToMap(new Vector3(-400, 28, -400), 68, zoom, 412, 839, h.BottomPixels, h.TopPixels, 88, 40); // AI-462: and then onto explored land
            var lit = FirstMatchRuntime.KeepExplored(onMap, 68, zoom, 412, 839, h.BottomPixels, h.TopPixels, p.Get<MatchState>("state").humanVisibility, 88, 40);
            Near(FirstMatchRuntime.ClampToMap(lit, 68, zoom, 412, 839, h.BottomPixels, h.TopPixels, 88, 40), c.transform.position, "hud_polish: the runtime clamps a pan into the black");
            c.orthographicSize = 30f; c.transform.position = new Vector3(60, 28, 20);
            p.Call("NewStateWithoutSaving");
            var s = p.Get<MatchState>("state"); var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
            int w = FirstMatchTerrain.Width(s), height = FirstMatchTerrain.Height(s);
            Equal(zoom, c.orthographicSize, "hud_polish: a new match opens at the default zoom");
            var centred = FirstMatchRuntime.ClampToMap(new Vector3(hall.x, 28, hall.y - 11.3f), 68, zoom, 412, 839, h.BottomPixels, h.TopPixels, w, height);
            True(Vector3.Distance(centred, c.transform.position) <= FirstMatchRuntime.StartReach * 1.5f, "hud_polish: and by the own Hall"); // AI-478: placed to show the explored land
            var tick = s.tick; var framed = c.transform.position; s.tick = FirstMatchRuntime.StartFrameTicks; p.Call("CentreOnHome");
            Near(centred, c.transform.position, "hud_polish: a match that has been played opens on the own Hall");
            s.tick = tick; c.transform.position = framed;
            var sp = c.WorldToScreenPoint(new Vector3(hall.x, 0, hall.y));
            True(sp.x > 0 && sp.x < 412 && sp.y > h.BottomPixels && sp.y < 839 - h.TopPixels, "hud_polish: the Hall is on the land");

            // LAST ATTACK only while there is somewhere to jump to.
            var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
            False((bool)p.Ret("ShowLastAttack", h), "hud_polish: no chip before an attack");
            alert.Observe(s); s.tick++; hall.hp -= 5; alert.Observe(s);
            False((bool)p.Ret("ShowLastAttack", h), "hud_polish: no chip while the spot is on screen");
            c.transform.position = new Vector3(hall.x + 40, 28, hall.y - 11.3f);
            True((bool)p.Ret("ShowLastAttack", h), "hud_polish: the chip shows once the spot is off screen");
        }
        finally { c.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(stageCam); }
        var src = RuntimeSource();
        True(Between(src, "bool LoadSave()", "static void PreserveFile(").Contains("CentreOnHome();") && Between(src, "void SyncWorld()", "void ClampCamera()").Contains("CentreOnHome();"), "hud_polish: a loaded save and a new map centre on the Hall too");
    }

    static void Near(Vector3 expected, Vector3 actual, string label) => True(Vector3.Distance(expected, actual) < .01f, label + " " + expected + " " + actual);

    static Vector3 Ground(Camera cam, Vector2 screen) { var ray = cam.ScreenPointToRay(screen); return ray.GetPoint(-ray.origin.y / ray.direction.y); }

    static void Axis(float low, float high, int cells, string tag)
    {
        if (high - low > cells) True(Mathf.Abs((low + high) * .5f - (cells - 1) * .5f) < .05f, "hud_polish: a small map is centred, " + tag);
        else True(low >= -.55f && high <= cells - .45f, "hud_polish: no black beyond the map, " + tag + " view " + low + ".." + high);
    }

    static void PolishHud()
    {
        var toast = new HudToast();
        toast.Show("no", 1f); True(toast.Bad, "hud_polish: a refusal is red"); toast.Info("3 workers: 3 gold", 1f); True(!toast.Bad && toast.Active(1.5f), "hud_polish: information is neutral");

        var s = ProgressionScene(false);
        var barracks = ReadyBuilding(s, 0, Role.Barracks, 9, 9);
        using (var p = new InputProbe(s))
        {
            var h = FirstMatchHud.Compute(412, 839, new Rect(0, 0, 412, 839));
            p.Set("hud", h); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
            var shown = p.Get<HudToast>("toast");
            foreach (var u in s.units) if (u.team == 0 && FirstMatchSimulation.IsWorker(u)) u.order = "Idle";
            p.Call("SendIdleToWork"); True(shown.Text.Length > 0 && !shown.Bad, "hud_polish: ALL IDLE TO WORK reports neutrally: " + shown.Text);
            p.Call("SendIdleToWork"); True(shown.Bad, "hud_polish: with nobody idle it is a refusal");

            // The card does not repeat the strip.
            p.Set("siteSel", barracks.id); p.Call("RefreshCard"); p.Call("CardTap", FirstMatchCommandCard.TrainFootman); p.Call("CardTap", FirstMatchCommandCard.TrainFootman); p.Call("RefreshCard");
            var card = p.Get<CommandCard>("card");
            True(card.Has(FirstMatchCommandCard.Cancel) && card.Has(FirstMatchCommandCard.Rally) && card.Hint.Contains("Queue 2."), "hud_polish: the card model keeps its slots");
            True((bool)p.Ret("CardSlotHidden", FirstMatchCommandCard.Cancel), "hud_polish: CANCEL (n) is not drawn beside the strip");
            var cancel = h.ToPixels(FirstMatchCommandCard.Rects(h, card)[card.IndexOf(FirstMatchCommandCard.Cancel)]).center;
            False((bool)p.Ret("BeginCardTouch", cancel), "hud_polish: and takes no touch");
            True((bool)p.Ret("BeginCardTouch", h.ToPixels(FirstMatchCommandCard.Rects(h, card)[card.IndexOf(FirstMatchCommandCard.TrainFootman)]).center), "hud_polish: TRAIN keeps its place");
            var hint = (string)p.Ret("CardHint");
            False(hint.Contains("Queue") || hint.Contains("Now "), "hud_polish: no queue hint beside the strip: " + hint);
            p.Set("overviewOpen", true);
            False((bool)p.Ret("CardSlotHidden", FirstMatchCommandCard.Cancel), "hud_polish: with the strip away the card cancels again");
            Equal(card.Hint, (string)p.Ret("CardHint"), "hud_polish: and names the queue");
        }
        Equal("Footman 60g. Level 1/3.", FirstMatchRuntime.HintWithoutQueue("Footman 60g. Queue 3. Now Grove Warden 40%. Level 1/3."), "hud_polish: only the queue words go");

        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Elf, FirstMatchRaces.Dwarf, FirstMatchRaces.Undead })
            foreach (var kind in FirstMatchSheet.BuildKinds(race))
            {
                var info = FirstMatchSheet.TileInfo(s, kind); var role = FirstMatchSheet.RoleText(FirstMatchRaces.RoleOf(kind));
                False(info.Contains(role.Substring(0, role.IndexOf(':') + 1)), "hud_polish: the name is written once: " + info);
            }

        foreach (var v in new[] { new Vector2Int(412, 839), new Vector2Int(360, 640), new Vector2Int(320, 568) })
        {
            var h = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); string at = " at " + v.x;
            var icon = FirstMatchRuntime.StopIconRect(h.Card3[1], true);
            var label = Rect.MinMaxRect(h.Card3[1].x + FirstMatchRuntime.StopIconColumn, h.Card3[1].y, h.Card3[1].xMax - 2, h.Card3[1].yMax);
            True(icon.xMax <= label.x && icon.x >= h.Card3[1].x && icon.yMin >= h.Card3[1].yMin && icon.yMax <= h.Card3[1].yMax, "hud_polish: the wall icon has its own column" + at);
            True(LabelFits("Stop\nBuilding", label, 14), "hud_polish: the words fit beside it" + at);

            float top = h.TopPixels, bottom = v.y - h.BottomPixels;
            Vector2 a = new Vector2(v.x * .5f, v.y * .5f), b = new Vector2(v.x * .7f, -200);
            True(FirstMatchRuntime.ClipToBand(ref a, ref b, top, bottom) && Mathf.Abs(b.y - top) < .01f, "hud_polish: the rally line stops at the header" + at);
            a = new Vector2(10, -50); b = new Vector2(200, -10); False(FirstMatchRuntime.ClipToBand(ref a, ref b, top, bottom), "hud_polish: a line above the land is not drawn" + at);
            a = new Vector2(10, v.y * .5f); b = new Vector2(10, v.y + 300); True(FirstMatchRuntime.ClipToBand(ref a, ref b, top, bottom) && Mathf.Abs(b.y - bottom) < .01f, "hud_polish: nor over the command bar" + at);
            Equal(default(Rect), FirstMatchRuntime.ClipRectToBand(new Rect(5, 0, 10, top - 1), top, bottom), "hud_polish: a flag in the header is not drawn" + at);

            var chip = FirstMatchRuntime.LowAttackChip(h, false, false);
            True(chip.y >= h.Top.yMax && chip.yMax < h.Notice.y, "hud_polish: LAST ATTACK stands under the top bar, clear of the message place" + at);
            True(chip.height * h.Scale >= 47.99f && chip.width * h.Scale >= 47.99f, "hud_polish: 48 dp" + at);

            var sheet = FirstMatchSheet.Compute(h, SheetKind.Build);
            foreach (var r in sheet.Rows) True(r.height * h.Scale >= 47.99f && r.width * h.Scale >= 47.99f && r.yMax <= sheet.Panel.yMax, "hud_polish: build tiles stay 48 dp" + at);
            Equal(FirstMatchSheet.BuildTiles, sheet.Rows.Length, "hud_polish: every building" + at);
            float free = (sheet.Info.y - h.Top.yMax) / (h.Bottom.y - h.Top.yMax);
            float hint = (sheet.Info.yMax - FirstMatchSheet.HintHeight(h) - h.Top.yMax) / (h.Bottom.y - h.Top.yMax);
            if (v.x == 412) True(hint >= .34f && free >= .25f, "hud_polish: a third of the map stays visible with the build sheet, a quarter while a building is described (AI-432), got " + hint + " / " + free);
        }
    }
}
