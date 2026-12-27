using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-456 ground_detail: the ground detail and the ridge stones are the same for the same map and cell (both seats, every reload), keep to their own
// cells (a ridge is drawn on every rock cell and nowhere else, mines and quarries stay bare), and reading the map leaves what is passable untouched.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunGroundDetail() { var k = new StringBuilder(); VerifyGroundDetail(k); Debug.Log("AI456_GROUND_DETAIL_SUCCEEDED" + k); }

    static void VerifyGroundDetail(StringBuilder keys)
    {
        True(FirstMatchGroundDetail.Seed("ironbreak-pass") == FirstMatchGroundDetail.Seed("ironbreak-pass") && FirstMatchGroundDetail.Seed("a") == 0x640c292c, "ground_detail: the seed is a fixed hash of the map id");
        var atlas = FirstMatchGroundDetail.Atlas();
        var again = FirstMatchGroundDetail.Atlas();
        for (var t = 0; t < FirstMatchGroundDetail.Tiles; t++)
        {
            int painted = 0, ox = t % FirstMatchGroundDetail.Columns * FirstMatchGroundDetail.Tile, oy = t / FirstMatchGroundDetail.Columns * FirstMatchGroundDetail.Tile;
            for (var y = 0; y < FirstMatchGroundDetail.Tile; y++)
            for (var x = 0; x < FirstMatchGroundDetail.Tile; x++)
            {
                var i = (oy + y) * FirstMatchGroundDetail.AtlasSize + ox + x;
                True(atlas[i].Equals(again[i]), "ground_detail: the pictures are painted the same every time");
                if (atlas[i].a > 0) painted++;
                if (x == 0 || y == 0 || x == FirstMatchGroundDetail.Tile - 1 || y == FirstMatchGroundDetail.Tile - 1) True(atlas[i].a == 0, "ground_detail: a picture keeps a clear rim, tile " + t);
            }
            True(painted > 60, "ground_detail: picture " + t + " is not empty");
        }

        var paint = typeof(FirstMatchGroundDetail).Assembly.GetType("AshAndIron.Game.FirstMatchTerrainArt").GetMethod("Pixels");
        foreach (var id in FirstMatchMaps.Selectable)
        {
            if (id == FirstMatchSettings.FirstLand) continue;
            var map = FirstMatchMaps.Get(id).Map;
            int w = map.Width, h = map.Height, seed = FirstMatchGroundDetail.Seed(map.Id), rocks = 0, walkable = 0, after = 0;
            var tiles = new MapTile[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { tiles[y * w + x] = map.TileAt(x, y); if (map.Walkable(x, y)) walkable++; if (map.TileAt(x, y) == MapTile.Rock) rocks++; }

            var decals = FirstMatchGroundDetail.Scatter(map.TileAt, w, h, seed, false);
            var stones = FirstMatchGroundDetail.Ridge(map.TileAt, w, h, seed);
            var decals2 = FirstMatchGroundDetail.Scatter(map.TileAt, w, h, seed, false);
            var stones2 = FirstMatchGroundDetail.Ridge(map.TileAt, w, h, seed);
            True(decals.Count == decals2.Count && stones.Count == stones2.Count, "ground_detail: the same count twice on " + id);
            for (var i = 0; i < decals.Count; i++) True(decals[i].Equals(decals2[i]), "ground_detail: the same detail twice on " + id);
            for (var i = 0; i < stones.Count; i++) True(stones[i].Equals(stones2[i]), "ground_detail: the same stones twice on " + id);
            True(decals.Count > w * h / 4 && decals.Count < w * h * 3, "ground_detail: detail on " + id + " is " + decals.Count);

            foreach (var d in decals)
            {
                var tile = map.TileAt(d.cx, d.cy);
                True(Mathf.Abs(d.x - d.cx) <= .5f && Mathf.Abs(d.z - d.cy) <= .5f, "ground_detail: detail stays in its cell on " + id);
                var reach = d.size * .5f - .001f;
                True(d.x - reach >= -.5f && d.z - reach >= -.5f && d.x + reach <= w - .5f && d.z + reach <= h - .5f, "ground_detail: nothing hangs over the edge of " + id);
                var earth = d.tile >= FirstMatchGroundDetail.Earth;
                True(tile != MapTile.Bridge && earth == (tile == MapTile.Mine || tile == MapTile.Quarry), "ground_detail: bridges stay bare, and mines and quarries have their earth and nothing else on " + id);
                True((d.tile >= FirstMatchGroundDetail.Floor && !earth) == (tile == MapTile.Forest && d.tile >= FirstMatchGroundDetail.Floor), "ground_detail: a wood's floor lies on forest on " + id);
                var rubble = d.tile >= FirstMatchGroundDetail.Rubble && d.tile < FirstMatchGroundDetail.Reeds;
                True(rubble == (tile == MapTile.Rock), "ground_detail: rubble on rock and nowhere else on " + id);
            }
            var bodies = new HashSet<int>();
            foreach (var s in stones)
            {
                True(map.TileAt(s.cx, s.cy) == MapTile.Rock, "ground_detail: a stone belongs to a rock cell on " + id);
                if (!s.filler) True(Mathf.Abs(s.x - s.cx) < .25f && Mathf.Abs(s.z - s.cy) < .25f && bodies.Add(s.cy * w + s.cx), "ground_detail: one body per rock cell on " + id);
                else
                {
                    var east = s.x - s.cx == .5f; var far = east ? map.TileAt(s.cx + 1, s.cy) : map.TileAt(s.cx, s.cy + 1);
                    True(far == MapTile.Rock && Mathf.Abs(s.x - s.cx) <= .5f && Mathf.Abs(s.z - s.cy) <= .5f, "ground_detail: a filler joins two rock cells on " + id);
                }
            }
            Equal(rocks, bodies.Count, "ground_detail: every rock cell of " + id + " has its stone");

            object[] first = { w, h, map, true, 0, 0 }, second = { w, h, map, true, 0, 0 };
            var ground = (Color32[])paint.Invoke(null, first); var ground2 = PaintedByRows(w, h, map); // AI-468: as the menu paints it, a bit at a time
            True(ground2.Length == ground.Length, "ground_ahead: the same size painted a row at a time on " + id);
            int gw = (int)first[4], gh = (int)first[5];
            True(gw <= 1280 && gh <= 1280 && gw == w * (gw / w), "ground_detail: painted ground size of " + id + " is " + gw + "x" + gh);
            for (var i = 0; i < ground.Length; i++) True(ground[i].Equals(ground2[i]), "ground_ahead: the same ground painted in one go and a row at a time on " + id);

            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { True(tiles[y * w + x] == map.TileAt(x, y), "ground_detail: the map is unchanged"); if (map.Walkable(x, y)) after++; }
            Equal(walkable, after, "ground_detail: what is passable is unchanged on " + id);
        }
        keys.Append(" ground_detail=1 ground_ahead=1");
    }

    static Color32[] PaintedByRows(int w, int h, FirstMatchMapData map)
    {
        var type = typeof(FirstMatchGroundDetail).Assembly.GetType("AshAndIron.Game.FirstMatchTerrainArt").GetNestedType("Job", System.Reflection.BindingFlags.NonPublic);
        var job = System.Activator.CreateInstance(type, w, h, map, true);
        var done = type.GetProperty("Done");
        var steps = 0;
        while (!(bool)done.GetValue(job)) { type.GetMethod("Step").Invoke(job, new object[] { 0L }); steps++; }
        var pixels = (Color32[])type.GetField("Pixels").GetValue(job);
        True(steps == (int)type.GetField("Height").GetValue(job), "ground_ahead: a step whose time has passed paints one row");
        return pixels;
    }
}
