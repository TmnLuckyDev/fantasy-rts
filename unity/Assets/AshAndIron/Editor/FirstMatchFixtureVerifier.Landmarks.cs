using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-465 landmarks: every map has exactly one; a standing piece has its foot on impassable cells only; the map and what is passable are untouched;
// nothing of it is drawn on unexplored land, and it is dimmed like other scenery on explored land.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunLandmarks() { var k = new StringBuilder(); VerifyLandmarks(k); Debug.Log("AI465_LANDMARKS_SUCCEEDED" + k); }

    static void VerifyLandmarks(StringBuilder keys)
    {
        var names = new HashSet<string>();
        FirstMatchAtlasArt.Force(true);
        try
        {
            True(FirstMatchEnvArt.Available, "landmarks: painted scenery");
            foreach (var id in FirstMatchMaps.Selectable)
            {
                var at = "landmarks " + id + ": ";
                var land = FirstMatchLandmarks.Of(id);
                True(land != null && land.pieces.Length > 0 && names.Add(land.name), at + "its own landmark");
                var map = id == FirstMatchSettings.FirstLand ? null : FirstMatchMaps.Get(id).Map;
                int w = map?.Width ?? FirstMatchPath.Width, h = map?.Height ?? FirstMatchPath.Height;
                bool Passable(int x, int y) => map == null ? FirstMatchPath.IsPassable(x, y) : map.Walkable(x, y);
                string Grid() { var g = new StringBuilder(); for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) g.Append(Passable(x, y) ? '1' : '0').Append(map == null ? 0 : (int)map.TileAt(x, y)); return g.ToString(); }
                var before = Grid();

                var standing = 0;
                foreach (var p in land.pieces)
                {
                    True(p.x >= 0 && p.z >= 0 && p.x <= w - 1 && p.z <= h - 1, at + p.art + " is on the map");
                    if (p.Flat) continue;
                    standing++;
                    for (var y = p.foot.yMin; y < p.foot.yMax; y++) for (var x = p.foot.xMin; x < p.foot.xMax; x++)
                        True(!Passable(x, y), at + p.art + " stands on an impassable cell " + x + "," + y);
                    True(p.x >= p.foot.xMin - .5f && p.x <= p.foot.xMax - .5f && p.z >= p.foot.yMin - .5f && p.z <= p.foot.yMax - .5f, at + p.art + " has its foot on its cells");
                }
                True(standing > 0, at + "something stands up");
                for (var y = land.cleared.yMin; y < land.cleared.yMax; y++) for (var x = land.cleared.xMin; x < land.cleared.xMax; x++)
                    True(!Passable(x, y), at + "scenery is only left out on impassable cells");

                var root = new GameObject("landmarks test"); var camera = root.AddComponent<Camera>();
                try
                {
                    var env = new FirstMatchEnvArt(camera, root.transform); env.AddLandmark(land);
                    Equal(land.pieces.Length, env.Count, at + "every piece has its picture");
                    var bodies = root.GetComponentsInChildren<SpriteRenderer>(true);
                    True(bodies.All(r => r.GetComponent<Collider>() == null && r.GetComponent<Collider2D>() == null), at + "nothing to tap");
                    var fog = new int[w * h];
                    env.Refresh(fog, w, h);
                    True(bodies.All(r => !r.enabled), at + "hidden on unexplored land");
                    for (var i = 0; i < fog.Length; i++) fog[i] = 1;
                    env.Refresh(fog, w, h);
                    var drawn = bodies.Where(r => r.name.EndsWith(" env prop")).ToList();
                    True(drawn.Count == land.pieces.Length && drawn.All(r => r.enabled && r.color == FirstMatchEnvArt.Remembered), at + "dimmed on explored land");
                    for (var i = 0; i < fog.Length; i++) fog[i] = 2;
                    env.Refresh(fog, w, h);
                    True(drawn.All(r => r.enabled && r.color == Color.white), at + "full in sight");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
                Equal(before, Grid(), at + "the map and what is passable are unchanged");
            }
        }
        finally { FirstMatchAtlasArt.Force(false); }
        keys.Append(" landmarks=1");
    }
}
