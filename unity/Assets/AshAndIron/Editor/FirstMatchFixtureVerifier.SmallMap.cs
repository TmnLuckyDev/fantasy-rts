using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-496 small_map: the small minimap always holds the screen's view, the explored land and the seat's own things, moves calmly, and
// does not stay still after a map press whose release was never delivered.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifySmallMap(StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; var said = new StringBuilder();
        try { Debug.unityLogger.logEnabled = false; SmallMaps(said); }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("SMALLMAP " + said);
        keys.Append(" small_map=1");
    }

    static void SmallMaps(StringBuilder said)
    {
        var views = new (int w, int h)[] { (320, 568), (360, 640), (412, 915), (740, 360) };
        foreach (var map in FirstMatchMaps.Selectable)
        foreach (var v in views)
        foreach (bool joiner in new[] { false, true })
        {
            string at = " on " + map + " at " + v.w + "x" + v.h + (joiner ? " seat 1" : " seat 0");
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            if (joiner) { foreach (var u in s.units) u.team = 1 - u.team; foreach (var b in s.buildings) b.team = 1 - b.team; FirstMatchKnownDeposits.SetSeat(s, 1); } // as a room adopts them: own things are team 0, in the other corner
            FirstMatchTerrain.EnsureFog(s); System.Array.Clear(s.humanVisibility, 0, s.humanVisibility.Length); FirstMatchTerrain.RecomputeFog(s);
            int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s); var fog = s.humanVisibility;
            var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
            var camObject = new GameObject("small map camera"); var cam = camObject.AddComponent<Camera>(); var target = new RenderTexture(v.w * 2, v.h * 2, 0);
            cam.orthographic = true; cam.targetTexture = target; cam.transform.rotation = Quaternion.Euler(68, 0, 0);
            cam.orthographicSize = Mathf.Max(12.8f, 7f * v.h / v.w);
            try
            {
                using var p = new InputProbe(s);
                var tall = FirstMatchHud.Compute(v.w * 2, v.h * 2, new Rect(0, 0, v.w * 2, v.h * 2), 2f);
                p.Set("gameCamera", cam); p.Set("hud", tall); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
                var l = (HudLayout)p.Ret("Hud"); float forward = p.Get<float>("CameraGroundForward");
                Vector3 Limit(float x, float z)
                {
                    Vector3 Edge(Vector3 q) => FirstMatchRuntime.ClampToMap(q, 68, cam.orthographicSize, cam.pixelWidth, cam.pixelHeight, tall.BottomPixels, l.TopPixels, w, h);
                    return Edge(FirstMatchRuntime.KeepExplored(Edge(new Vector3(x, 28, z - forward)), 68, cam.orthographicSize, cam.pixelWidth, cam.pixelHeight, tall.BottomPixels, l.TopPixels, fog, w, h));
                }
                Rect Paint() { p.Set("miniSeen", fog); p.Set("miniKnownCells", 1); p.Call("UseMiniWindow"); return p.Get<Rect>("miniWindow"); }
                void Check(Rect window, string how)
                {
                    True(window.x >= -.001f && window.y >= -.001f && window.xMax <= w + .001f && window.yMax <= h + .001f, "small_map: inside the map " + window + how + at);
                    True(System.Array.Exists(FirstMatchMiniMap.Steps, step => Mathf.Abs(window.width - w * step) < .01f), "small_map: in calm steps " + window + how + at);
                    True(Holds(window, fog, w), "small_map: holds everything explored " + window + how + at);
                    foreach (var u in s.units) if (u.team == 0 && u.hp > 0) True(window.Contains(new Vector2(u.x + .5f, u.y + .5f)), "small_map: holds its own units " + window + how + at);
                    var view = (Rect)p.Ret("ViewCells");
                    True(Mathf.Max(0, view.xMin) >= window.xMin - .02f && Mathf.Min(w, view.xMax) <= window.xMax + .02f && Mathf.Max(0, view.yMin) >= window.yMin - .02f && Mathf.Min(h, view.yMax) <= window.yMax + .02f, "small_map: holds the view frame " + view + " in " + window + how + at);
                }

                cam.transform.position = Limit(hall.x, hall.y);
                var window = Paint(); Check(window, " at the start");
                if (w >= 64) True(window.width < w, "small_map: the start is the own corner, not the whole map " + window + at);
                said.Append(map + "@" + v.w + (joiner ? "j" : "") + " start=" + window.width.ToString("0") + "x" + window.height.ToString("0"));

                // bit by bit toward the far side, the camera following: it never shrinks and never jumps inside a step
                float far = hall.x < w / 2 ? w - 1 : 0, dir = far > hall.x ? 1 : -1; int steps = 0;
                for (float x = hall.x; (far - x) * dir >= 0; x += dir)
                {
                    Explore(fog, w, h, Mathf.RoundToInt(x), h / 2 + Mathf.RoundToInt(Mathf.Sin(x * .2f) * h * .3f), 6);
                    cam.transform.position = Limit(x, hall.y + (h / 2f - hall.y) * Mathf.Abs(x - hall.x) / w);
                    var next = Paint(); Check(next, " walking to " + x);
                    True(next.width >= window.width - .001f, "small_map: never shrinks " + next + at);
                    if (next.width - window.width > .01f) steps++;
                    else True(Mathf.Abs(next.x - window.x) <= 4f && Mathf.Abs(next.y - window.y) <= 4f, "small_map: no jump " + window + " to " + next + " at " + x + at);
                    window = next;
                }
                True(steps <= FirstMatchMiniMap.Steps.Length - 1, "small_map: few steps " + steps + at);
                said.Append(" walked=" + window.width.ToString("0") + "x" + window.height.ToString("0") + " steps=" + steps + "; ");

                // every side and corner, and a fresh window there
                foreach (float cx in new[] { -99f, w / 2f, w + 99f })
                foreach (float cz in new[] { -99f, h / 2f, h + 99f })
                {
                    cam.transform.position = Limit(cx, cz);
                    Check(Paint(), " at " + cx + "," + cz);
                    p.Set("miniWindow", default(Rect)); window = Paint(); Check(window, " fresh at " + cx + "," + cz);
                }

                // F1: a press whose release never comes holds the picture only while something is down
                System.Array.Clear(fog, 0, fog.Length); FirstMatchTerrain.RecomputeFog(s); cam.transform.position = Limit(hall.x, hall.y);
                p.Set("miniWindow", default(Rect)); var start = Paint();
                foreach (string stuck in new[] { "mapMousePress", "miniBigDrag", "miniMouseDrag", "mapTouchPress" })
                {
                    p.Set("miniWindow", start); p.Set(stuck, true);
                    var all = new int[fog.Length]; for (int i = 0; i < all.Length; i++) all[i] = 1;
                    System.Array.Copy(all, fog, all.Length);
                    p.Call("ForgetReleasedPresses", true);
                    True((bool)p.Get<bool>(stuck), "small_map: a press that is still down stays " + stuck + at);
                    p.Call("ForgetReleasedPresses", false);
                    True(!p.Get<bool>(stuck), "small_map: a released press is forgotten " + stuck + at);
                    Equal(new Rect(0, 0, w, h), Paint(), "small_map: and the picture follows the explored land again " + stuck + at);
                    System.Array.Clear(fog, 0, fog.Length); FirstMatchTerrain.RecomputeFog(s);
                }

                // a press after the picture changed still means the place drawn under it
                Explore(fog, w, h, w / 2, h / 2, 9); window = Paint();
                var drawn = new Rect(100, 50, 130, 130f * h / w); var finger = FirstMatchMiniMap.ToMap(drawn, window, w / 2, h / 2);
                p.Set("miniView", window); p.Call("MiniPan", drawn, finger);
                True(Vector2.Distance(new Vector2(cam.transform.position.x, cam.transform.position.z + forward), new Vector2(w / 2, h / 2)) < .05f, "small_map: a press goes to the shown place " + window + at);

                // the large MY LAND map holds the view too
                p.Set("overviewOpen", true); p.Set("largeState", null); var large = (Rect)p.Ret("LargeWindow", l); var seen = (Rect)p.Ret("ViewCells");
                True(Holds(large, fog, w) && Mathf.Max(0, seen.xMin) >= large.xMin - 1f && Mathf.Min(w, seen.xMax) <= large.xMax + 1f && Mathf.Max(0, seen.yMin) >= large.yMin - 1f && Mathf.Min(h, seen.yMax) <= large.yMax + 1f, "small_map: MY LAND holds the view " + seen + " in " + large + at);
            }
            finally { cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(camObject); UnityEngine.Object.DestroyImmediate(target); }
        }
    }
}
