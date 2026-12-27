using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-465 landmarks: every map has exactly one; a standing piece has its foot on impassable cells only; the map and what is passable are untouched;
// no standing picture is drawn over walkable ground unless it is listed below with the reason;
// nothing of it is drawn on unexplored land, and it is dimmed like other scenery on explored land.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunLandmarks() { var k = new StringBuilder(); VerifyLandmarks(k); Debug.Log("AI465_LANDMARKS_SUCCEEDED" + k); }

    // The standing pictures that may be drawn over walkable ground, and why. Units there show through as behind a tree. Anything else must cover none.
    static readonly Dictionary<string, string> LandmarkOverhangs = new Dictionary<string, string>
    {
        { "wheel", "the paddle tips and the old piles reach out over the banks" },
        { "chain_w", "the hanging chain reaches into the side passage, which is what makes it a chain" },
        { "chain_e", "the hanging chain reaches into the side passage, which is what makes it a chain" },
    };

    // The walkable cells that the opaque pixels of a standing picture lie over on screen, as the pitched camera shows them.
    static List<Vector2Int> CoveredWalkable(FirstMatchLandmarks.Piece p, SpriteRenderer body, Color32[] pixels, int texW, Func<int, int, bool> passable, int w, int h)
    {
        var sprite = body.sprite; var r = sprite.rect; var scale = body.transform.localScale.x; var sin = Mathf.Sin(68f * Mathf.Deg2Rad);
        var count = new Dictionary<Vector2Int, int>();
        for (var j = 0; j < (int)r.height; j++)
            for (var i = 0; i < (int)r.width; i++)
            {
                if (pixels[((int)r.y + j) * texW + (int)r.x + i].a < 128) continue;
                var dx = (i + .5f - sprite.pivot.x) / sprite.pixelsPerUnit * scale * (body.flipX ? -1 : 1);
                var dy = (j + .5f - sprite.pivot.y) / sprite.pixelsPerUnit * scale;
                var cell = new Vector2Int(Mathf.FloorToInt(p.x + dx + .5f), Mathf.FloorToInt((p.z * sin + dy) / sin + .5f));
                if (cell.x < 0 || cell.y < 0 || cell.x >= w || cell.y >= h || !passable(cell.x, cell.y)) continue;
                count[cell] = count.TryGetValue(cell, out var n) ? n + 1 : 1;
            }
        return count.Where(c => c.Value > 24).Select(c => c.Key).ToList(); // a few edge pixels of an outline are not a part of the picture
    }

    static void VerifyLandmarks(StringBuilder keys)
    {
        var names = new HashSet<string>();
        FirstMatchAtlasArt.Force(true);
        try
        {
            True(FirstMatchEnvArt.Available, "landmarks: painted scenery");
            var sheet = new Texture2D(2, 2);
            sheet.LoadImage(System.IO.File.ReadAllBytes("Assets/AshAndIron/Art/Wave2/Env/Resources/landmarks_atlas.png"));
            var pixels = sheet.GetPixels32();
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
                    foreach (var p in land.pieces.Where(p => !p.Flat))
                    {
                        var body = bodies.First(r => r.name == p.art + " env prop");
                        var over = CoveredWalkable(p, body, pixels, sheet.width, Passable, w, h);
                        Debug.Log("AI465_COVER " + id + " " + p.art + " cells=" + over.Count + " " + string.Join(" ", over.Select(c => c.x + "," + c.y)));
                        True(over.Count == 0 || LandmarkOverhangs.ContainsKey(p.art), at + p.art + " is drawn over no walkable cell");
                    }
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
