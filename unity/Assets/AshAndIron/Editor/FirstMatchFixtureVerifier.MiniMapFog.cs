using System.Globalization;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-431 minimap_fog: the maps show what this seat has explored in terrain colours, and nothing gives the enemy base away before that.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyMiniMapFog(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        string cost;
        try { MiniMapColours(); EnemyBaseHidden(); cost = MiniMapCost(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("MINIMAP_COST " + cost); // a timing, not a pin
        keys.Append(" minimap_fog=1");
        logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        string start;
        try { MiniMapWindow(); MiniMapTaps(); CameraLimit(); FogShades(); start = MiniMapRuntime(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("MINIMAP_WINDOW " + start);
        keys.Append(" minimap_window=1 camera_limit=1");
    }

    static void MiniMapColours()
    {
        foreach (MapTile tile in System.Enum.GetValues(typeof(MapTile)))
        {
            var land = FirstMatchMiniMap.Land(tile); var into = new Color32[3];
            FirstMatchMiniMap.Compose(new[] { land, land, land }, new[] { 0, 1, 2 }, 3, into);
            int Sum(Color32 c) => c.r + c.g + c.b;
            int Apart(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            True(into[2].Equals(land), "minimap_fog: land in sight wears its terrain colour " + tile);
            True(Sum(into[1]) < Sum(into[2]) * .8f && Sum(into[1]) > Sum(into[2]) * .65f, "minimap_fog: explored land is the same colour dimmer " + tile);
            True(Apart(into[1], FirstMatchMiniMap.Mist) >= 40 && Apart(into[1], FirstMatchMiniMap.MistFleck) >= 40, "minimap_fog: the mist differs from explored " + tile);
            True(into[0].Equals(FirstMatchMiniMap.Mist) || into[0].Equals(FirstMatchMiniMap.MistFleck), "minimap_fog: unexplored land is mist, whatever lies there " + tile);
        }
    }

    static void EnemyBaseHidden()
    {
        foreach (var map in FirstMatchMaps.Selectable)
        {
            string at = " on " + map;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
            True(!FirstMatchGoal.EnemyFound(s), "minimap_fog: the enemy base is not known at the start" + at);
            var hall = FirstMatchGoal.EnemyHall(s); int width = FirstMatchTerrain.Of(s)?.Map.Width ?? FirstMatchVisibility.Width, cell = hall.y * width + hall.x;
            var online = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s)); online.units.RemoveAll(u => u.team != 0); // a session lists no unit out of sight
            True(!FirstMatchGoal.EnemyFound(online), "minimap_fog: nor online" + at);
            s.humanVisibility[cell] = 2; True(FirstMatchGoal.EnemyFound(s), "minimap_fog: seen, it is known" + at);
            s.humanVisibility[cell] = 1; True(FirstMatchGoal.EnemyFound(s), "minimap_fog: it stays known out of sight" + at);
            True(FirstMatchGoal.EnemyFound(JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s))), "minimap_fog: and after a save" + at);
            FirstMatchGoal.EnemyStart(s, width, out int x, out int y);
            online.humanVisibility[y * width + x] = 1; True(FirstMatchGoal.EnemyFound(online), "minimap_fog: online without the headquarters in the list" + at);
        }
        var fresh = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        FirstMatchTerrain.EnsureFog(fresh); FirstMatchTerrain.RecomputeFog(fresh);
        Equal("Find and destroy the Great Hall", FirstMatchGoal.FindLine(fresh), "minimap_fog: until then the goal line says to find it");
        var goal = new FirstMatchGoal(); goal.Frame(fresh, 0f, true); GoalRun(goal, fresh, FirstMatchGoal.ShowSeconds + 1f);
        var theirs = FirstMatchGoal.EnemyHall(fresh); fresh.humanVisibility[theirs.y * FirstMatchTerrain.Width(fresh) + theirs.x] = 2;
        goal.Frame(fresh, 0f, true); Equal(1f, goal.Alpha, "minimap_fog: finding the base shows the goal once more");
    }

    static readonly Vector2Int[] WindowMaps = { new Vector2Int(88, 40), new Vector2Int(64, 64), new Vector2Int(36, 26), new Vector2Int(160, 88) };

    static int[] Explore(int[] fog, int width, int height, int cx, int cy, int radius)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius) fog[y * width + x] = 1;
        return fog;
    }

    static bool Holds(Rect window, int[] fog, int width)
    {
        for (int i = 0; i < fog.Length; i++)
            if (fog[i] > 0 && (i % width < window.x - .001f || i % width + 1 > window.xMax + .001f || i / width < window.y - .001f || i / width + 1 > window.yMax + .001f)) return false;
        return true;
    }

    // AI-462: the window of the small minimap, for a base on either side.
    static void MiniMapWindow()
    {
        foreach (var size in WindowMaps)
        foreach (bool far in new[] { false, true }) // seat 0 on the left, seat 1 on the right
        {
            int w = size.x, h = size.y, hx = far ? w - 8 : 7; string at = " on " + w + "x" + h + (far ? " seat 1" : " seat 0");
            var fog = new int[w * h];
            Equal(new Rect(0, 0, w, h), FirstMatchMiniMap.Window(default, FirstMatchMiniMap.Known(fog, w, h), w, h), "minimap_window: nothing explored shows the whole map" + at);
            Explore(fog, w, h, hx, h / 2, 7);
            var window = FirstMatchMiniMap.Window(default, FirstMatchMiniMap.Known(fog, w, h), w, h);
            True(Holds(window, fog, w), "minimap_window: it holds everything explored " + window + at);
            True(window.x >= 0 && window.y >= 0 && window.xMax <= w + .001f && window.yMax <= h + .001f, "minimap_window: inside the map " + window + at);
            True(Mathf.Abs(window.width / window.height - w / (float)h) < .001f, "minimap_window: the map's shape " + window + at);
            True(window.width >= FirstMatchMiniMap.MinCells && window.height >= FirstMatchMiniMap.MinCells, "minimap_window: never smaller than a screenful " + window + at);
            if (w >= 64) True(window.width <= w * .66f, "minimap_window: at the start the explored part is at least half again as large " + window + at);
            True(far ? window.center.x > w / 2f : window.center.x < w / 2f, "minimap_window: it lies on the own side " + window + at);
            Explore(fog, w, h, hx + (far ? -2 : 2), h / 2, 3);
            Equal(window, FirstMatchMiniMap.Window(window, FirstMatchMiniMap.Known(fog, w, h), w, h), "minimap_window: it holds still while everything fits" + at);
            float before = window.width;
            for (int step = 1; step <= 8; step++)
            {
                Explore(fog, w, h, far ? hx - step * w / 9 : hx + step * w / 9, h / 2 + (step % 2 == 0 ? h / 3 : -h / 3), 9);
                window = FirstMatchMiniMap.Window(window, FirstMatchMiniMap.Known(fog, w, h), w, h);
                True(Holds(window, fog, w) && window.width >= before - .001f, "minimap_window: it grows and never shrinks " + window + at + " step " + step);
                True(System.Array.Exists(FirstMatchMiniMap.Steps, s => Mathf.Abs(window.width - w * s) < .01f), "minimap_window: in calm steps " + window + at);
                before = window.width;
            }
            for (int i = 0; i < fog.Length; i++) fog[i] = 1;
            Equal(new Rect(0, 0, w, h), FirstMatchMiniMap.Window(window, FirstMatchMiniMap.Known(fog, w, h), w, h), "minimap_window: all explored is the whole map" + at);
        }
    }

    // AI-462: what is drawn under a point is what a tap there means, at every step.
    static void MiniMapTaps()
    {
        foreach (var size in WindowMaps)
        foreach (float s in FirstMatchMiniMap.Steps)
        foreach (float side in new[] { 0f, .5f, 1f })
        {
            int w = size.x, h = size.y; var window = new Rect((w - w * s) * side, (h - h * s) * (1 - side), w * s, h * s);
            var map = new Rect(200, 60, 132, 132f * h / w); string at = " " + window + " on " + w + "x" + h;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = FirstMatchMiniMap.ToMap(map, window, x, y);
                if (!map.Contains(p)) continue;
                var back = FirstMatchMiniMap.ToWorld(map, window, p);
                True(Mathf.Abs(back.x - x) < .01f && Mathf.Abs(back.y - y) < .01f, "minimap_window: a tap reads back the point drawn there " + x + "," + y + " " + back + at);
                Equal(new Vector2Int(x, y), FirstMatchMapOrder.Cell(map, p, window, w, h), "minimap_window: and orders that cell" + at);
            }
            var corner = FirstMatchMiniMap.ToWorld(map, window, new Vector2(map.x, map.yMax));
            True(Mathf.Abs(corner.x - (window.x - .5f)) < .001f && Mathf.Abs(corner.y - (window.y - .5f)) < .001f, "minimap_window: the drawn corner is the window's corner" + at);
        }
    }

    static bool ViewHasExplored(Vector3 camera, float size, float screenW, float screenH, float bottom, float top, int[] fog, int w)
    {
        float sin = Mathf.Sin(68 * Mathf.Deg2Rad), forward = camera.y * Mathf.Cos(68 * Mathf.Deg2Rad) / sin, unit = 2f * size / screenH;
        float left = camera.x - unit * screenW * .5f, right = camera.x + unit * screenW * .5f;
        float near = camera.z + forward + (bottom - screenH * .5f) * unit / sin, far = camera.z + forward + (screenH * .5f - top) * unit / sin;
        for (int i = 0; i < fog.Length; i++)
            if (fog[i] > 0 && i % w > left + 1 && i % w < right - 1 && i / w > near + 1 && i / w < far - 1) return true;
        return false;
    }

    static void CameraLimit()
    {
        const float sw = 412, sh = 839, bottom = 200, top = 60;
        foreach (var size in WindowMaps)
        foreach (float zoom in new[] { 12.8f, 19f, 27f })
        foreach (bool far in new[] { false, true })
        {
            int w = size.x, h = size.y; var fog = Explore(new int[w * h], w, h, far ? w - 8 : 7, h / 2, 7); string at = " zoom " + zoom + " on " + w + "x" + h + (far ? " seat 1" : " seat 0");
            Vector3 Limit(Vector3 p) => FirstMatchRuntime.ClampToMap(FirstMatchRuntime.KeepExplored(FirstMatchRuntime.ClampToMap(p, 68, zoom, sw, sh, bottom, top, w, h), 68, zoom, sw, sh, bottom, top, fog, w, h), 68, zoom, sw, sh, bottom, top, w, h);
            foreach (var corner in new[] { new Vector2(-500, -500), new Vector2(500, -500), new Vector2(-500, 500), new Vector2(500, 500), new Vector2(w / 2f, h / 2f) })
            {
                var got = Limit(new Vector3(corner.x, 28, corner.y));
                True(ViewHasExplored(got, zoom, sw, sh, bottom, top, fog, w), "camera_limit: explored land stays in sight from " + corner + " " + got + at);
                Near(got, Limit(got), "camera_limit: it rests there" + at);
            }
            var home = FirstMatchRuntime.ClampToMap(new Vector3(far ? w - 8 : 7, 28, h / 2f - 11.3f), 68, zoom, sw, sh, bottom, top, w, h);
            Near(home, Limit(home), "camera_limit: over the own base nothing moves" + at);
            var any = new Vector3(-300, 28, 300);
            Equal(any, FirstMatchRuntime.KeepExplored(any, 68, zoom, sw, sh, bottom, top, new int[w * h], w, h), "camera_limit: without an explored cell nothing moves" + at);
            var all = new int[w * h]; for (int i = 0; i < all.Length; i++) all[i] = 1;
            var free = FirstMatchRuntime.ClampToMap(new Vector3(500, 28, 500), 68, zoom, sw, sh, bottom, top, w, h);
            Near(free, FirstMatchRuntime.KeepExplored(free, 68, zoom, sw, sh, bottom, top, all, w, h), "camera_limit: a whole explored map is free" + at);
        }
    }

    // AI-462: remembered land is lighter than it was and still clearly darker than land in sight.
    static void FogShades()
    {
        float ground = 1f - FirstMatchSoftFog.SeenShade / 255f;
        True(ground > .6f && ground < .72f, "minimap_fog: remembered ground " + ground);
        True(Mathf.Abs(FirstMatchEnvArt.Remembered.g - ground) < .08f, "minimap_fog: remembered props match the ground");
    }

    static string MiniMapRuntime()
    {
        var said = new System.Text.StringBuilder();
        foreach (var map in FirstMatchMaps.Selectable)
        {
            string at = " on " + map;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
            int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
            var camObject = new GameObject("minimap camera"); var cam = camObject.AddComponent<Camera>(); cam.orthographic = true; cam.transform.rotation = Quaternion.Euler(68, 0, 0);
            try
            {
                using var p = new InputProbe(s);
                p.Set("gameCamera", cam); p.Set("miniSeen", s.humanVisibility.Clone()); p.Set("miniKnownCells", 1);
                p.Call("UseMiniWindow");
                var window = p.Get<Rect>("miniWindow");
                True(Holds(window, s.humanVisibility, w), "minimap_window: the start fits" + at);
                if (FirstMatchGoal.EnemyStart(s, w, out int ex, out int ey)) foreach (var m in (System.Collections.Generic.List<Vector2Int>)p.Ret("MiniKnownMarks")) True(m != new Vector2Int(ex, ey), "minimap_window: the unfound enemy base is no mark" + at);
                var drawn = new Rect(100, 50, 130, 130f * h / w); var finger = new Vector2(drawn.x + drawn.width * .3f, drawn.y + drawn.height * .6f);
                p.Call("MiniPan", drawn, finger);
                var there = FirstMatchMiniMap.ToMap(drawn, window, cam.transform.position.x, cam.transform.position.z + 11.3f);
                True(Vector2.Distance(there, finger) < .01f, "minimap_window: the camera goes to the place under the finger " + there + " " + finger + at);
                said.Append(map + " " + w + "x" + h + " start=" + window.width.ToString("0") + "x" + window.height.ToString("0") + "; ");
            }
            finally { UnityEngine.Object.DestroyImmediate(camObject); }
        }
        return said.ToString();
    }

    static string MiniMapCost()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSetup.SkirmishFor(FirstMatchSettings.TwinmereBasin));
        FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
        var land = FirstMatchMiniMap.Terrain(s, w, h); var into = new Color32[w * h]; var seen = new int[w * h];
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int times = 100;
        for (int n = 0; n < times; n++)
        {
            for (int i = 0; i < seen.Length; i++) seen[i] = s.humanVisibility[i];
            FirstMatchMiniMap.Compose(land, seen, w, into); texture.SetPixels32(into); texture.Apply(false, false);
        }
        double ms = watch.Elapsed.TotalMilliseconds / times;
        UnityEngine.Object.DestroyImmediate(texture);
        True(ms < 5.0, "minimap_fog: a repaint of Twinmere stays cheap, " + ms);
        return "twinmere cells=" + w * h + " compose_upload_ms=" + ms.ToString("0.000", CultureInfo.InvariantCulture);
    }
}
