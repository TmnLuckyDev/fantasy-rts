using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-468 fog_leak: what is drawn on explored land tells nothing about unexplored land. On all six maps the hidden cell is swapped for grass in what the
// painting reads, and everything drawn must stay the same: the painted ground, the flat pieces, the ridge stones and the decor. Each landmark piece is
// drawn only when every cell its picture lies over is explored.
// AI-478: the same for the ground and the props as the match really draws them, painted and classic: the canvas is painted with unexplored cells as grass
// and repaints what it learns. Whatever is unexplored may be swapped for grass without changing a pixel or a prop, and with all of it explored the ground
// is byte for byte the one painted from the whole map.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunFogLeak() { var k = new StringBuilder(); VerifyFogLeak(k); Debug.Log("AI468_FOG_LEAK_SUCCEEDED" + k); }

    static void VerifyFogLeak(StringBuilder keys)
    {
        FirstMatchAtlasArt.Force(true);
        try
        {
            True(FirstMatchEnvArt.Available, "fog_leak: painted scenery");
            FirstMatchGroundDetail.Atlas(); // the pieces' painted rects, for the meshes
            var sheet = new Texture2D(2, 2);
            sheet.LoadImage(System.IO.File.ReadAllBytes("Assets/AshAndIron/Art/Wave2/Env/Resources/landmarks_atlas.png"));
            var pixels = sheet.GetPixels32();
            var firstLandTile = (Func<int, int, MapTile>)Delegate.CreateDelegate(typeof(Func<int, int, MapTile>),
                typeof(AshAndIronPresentation).GetMethod("FirstLandTile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static));
            foreach (var id in FirstMatchMaps.Selectable)
            {
                var at = "fog_leak " + id + ": ";
                var map = id == FirstMatchSettings.FirstLand ? null : FirstMatchMaps.Get(id).Map;
                int w = map?.Width ?? FirstMatchVisibility.Width, h = map?.Height ?? FirstMatchVisibility.Height, seed = FirstMatchGroundDetail.Seed(id);
                var tiles = new MapTile[w * h];
                for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) tiles[y * w + x] = map == null ? firstLandTile(x, y) : map.TileAt(x, y);
                bool Deposit(MapTile t) => t == MapTile.Mine || t == MapTile.Quarry || t == MapTile.Forest;
                var deposits = Enumerable.Range(0, w * h).Where(i => Deposit(tiles[i])).ToList();
                True(deposits.Count > 0, at + "it has deposits");

                // every deposit hidden at once, then one of each kind alone beside explored ones
                HiddenAsGrass(at + "deposits", tiles, deposits, w, h, seed, map == null, true);
                foreach (var kind in new[] { MapTile.Mine, MapTile.Quarry, MapTile.Forest })
                    foreach (var one in deposits.Where(i => tiles[i] == kind).Take(1))
                        HiddenAsGrass(at + "one " + kind, tiles, new List<int> { one }, w, h, seed, map == null, true);
                // ridge fillers, stone shapes and the edge pieces: rock, water and road cells hidden here and there
                for (var shift = 0; shift < 2; shift++)
                {
                    var here = Enumerable.Range(0, w * h).Where(i => tiles[i] != MapTile.Grass && (i % w + shift) % 3 == 0 && (i / w + shift) % 2 == 0).ToList();
                    True(here.Count > 0, at + "cells to hide");
                    HiddenAsGrass(at + "terrain " + shift, tiles, here, w, h, seed, map == null, false);
                }

                Explored(at, tiles, w, h, seed, map == null);

                // the meshes hold the explored pieces and no others
                var decals = FirstMatchGroundDetail.Scatter((x, y) => tiles[y * w + x], w, h, seed, map == null);
                var fog = Fog(w, h, deposits);
                var holder = new GameObject("fog leak meshes");
                try
                {
                    var layer = new FirstMatchGroundDetail.Layer(holder.transform, decals, w, h, .132f, null);
                    int Vertices() => holder.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh == null ? 0 : f.sharedMesh.vertexCount);
                    layer.Show(new int[w * h], w, h, null);
                    Equal(0, Vertices(), at + "no piece on unexplored land");
                    layer.Show(fog, w, h, null);
                    Equal(4 * decals.Count(d => Shown(d, fog, w)), Vertices(), at + "the pieces of explored cells");
                    layer.Show(null, w, h, null);
                    Equal(4 * decals.Count, Vertices(), at + "every piece without fog");
                }
                finally { FirstMatchGroundDetail.Free(holder); UnityEngine.Object.DestroyImmediate(holder); }

                var root = new GameObject("fog leak landmark"); var camera = root.AddComponent<Camera>();
                try
                {
                    var land = FirstMatchLandmarks.Of(id);
                    var env = new FirstMatchEnvArt(camera, root.transform); env.AddLandmark(land);
                    var bodies = root.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.name.EndsWith(" env prop")).ToList();
                    Equal(land.pieces.Length, bodies.Count, at + "every landmark piece");
                    for (var k = 0; k < land.pieces.Length; k++)
                    {
                        var p = land.pieces[k]; var body = bodies[k];
                        var rect = FirstMatchEnvArt.Covered(body, p.x, p.z);
                        var under = CoveredWalkable(p, body, pixels, sheet.width, (x, y) => true, w, h);
                        True(under.Count > 0 && under.All(c => rect.Contains(c)), at + p.art + " lies inside the cells it waits for");
                        var mixed = Fog(w, h, new List<int>());
                        env.Refresh(mixed, w, h);
                        True(body.enabled, at + p.art + " is seen on explored land");
                        foreach (var cell in under)
                        {
                            mixed[cell.y * w + cell.x] = 0; env.Refresh(mixed, w, h);
                            True(!body.enabled, at + p.art + " is not drawn while " + cell.x + "," + cell.y + " under it is unexplored");
                            mixed[cell.y * w + cell.x] = 1;
                        }
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }
        finally { FirstMatchAtlasArt.Force(false); }
        keys.Append(" fog_leak=1");
    }

    // What is unexplored, in turn: every other cell (both ways round, so every cell is hidden once), blocks wide enough to show decor, and nearly all.
    static List<List<int>> Hidings(int w, int h)
    {
        var all = new List<List<int>>();
        for (var k = 0; k < 2; k++) all.Add(Enumerable.Range(0, w * h).Where(i => (i % w + i / w) % 2 == k).ToList());
        for (var k = 0; k < 2; k++) all.Add(Enumerable.Range(0, w * h).Where(i => (i % w / 9 + i / w / 9) % 2 == k).ToList());
        all.Add(Enumerable.Range(0, w * h).Where(i => i % w > 6 || i / w > 6).ToList());
        return all;
    }

    static void Explored(string at, MapTile[] tiles, int w, int h, int seed, bool firstLand)
    {
        var hidings = Hidings(w, h);
        var decor = 0;
        foreach (var atlas in new[] { true, false })
        {
            var art = at + (atlas ? "painted" : "classic") + ": ";
            var whole = new Canvas(w, h, tiles, firstLand, atlas, false);
            var live = new Canvas(w, h, tiles, firstLand, atlas, true);
            for (var n = 0; n < hidings.Count; n++)
            {
                var hidden = hidings[n];
                var grass = (MapTile[])tiles.Clone();
                foreach (var i in hidden) grass[i] = MapTile.Grass;
                var fog = Fog(w, h, hidden);
                live.Reveal(fog); // one canvas goes from hiding to hiding, so what it forgets is checked too
                var swapped = new Canvas(w, h, grass, firstLand, atlas, true); swapped.Reveal(fog);
                Same(art + "hiding " + n + ", the same ground", live.Pixels, swapped.Pixels);
                if (!atlas) continue;
                var a = SceneryDrawn(tiles, fog, w, h, seed, firstLand); var b = SceneryDrawn(grass, fog, w, h, seed, firstLand);
                True(a.SequenceEqual(b), art + "hiding " + n + ": the same stones and decor (" + a.Count + " and " + b.Count + ")");
                decor += a.Count(s => !s.StartsWith("rock"));
            }
            live.Reveal(null);
            Same(art + "all explored, the ground of the whole map", live.Pixels, whole.Pixels);
        }
        True(decor > 0, at + "some decor was among what was compared");
    }

    static void Same(string at, Color32[] a, Color32[] b)
    {
        True(a.Length == b.Length, at + ": size");
        for (var i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) True(false, at + ": differs at pixel " + i);
    }

    // The ground as the match keeps it: painted once, then block by block as cells are learnt.
    sealed class Canvas
    {
        public readonly Color32[] Pixels;
        readonly object job; readonly Type type; readonly int width;
        public Canvas(int w, int h, MapTile[] tiles, bool firstLand, bool atlas, bool hidden)
        {
            type = typeof(FirstMatchGroundDetail).Assembly.GetType("AshAndIron.Game.FirstMatchTerrainArt").GetNestedType("Job", System.Reflection.BindingFlags.NonPublic);
            var make = type.GetConstructors(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Single(c => c.GetParameters().Length == 6);
            job = make.Invoke(new object[] { w, h, tiles, "fog leak", firstLand, atlas });
            if (hidden) type.GetMethod("HideAll").Invoke(job, null);
            type.GetMethod("Step").Invoke(job, new object[] { long.MaxValue });
            Pixels = (Color32[])type.GetField("Pixels").GetValue(job);
            width = (int)type.GetField("Width").GetValue(job);
        }
        public void Reveal(int[] fog)
        {
            var count = (int)type.GetMethod("Reveal").Invoke(job, new object[] { fog, null });
            var paint = type.GetMethod("PaintDirty"); var block = new Color32[32 * 32];
            for (var n = 0; n < count; n++)
            {
                var args = new object[] { n, block, 0, 0 };
                paint.Invoke(job, args);
                for (var y = 0; y < 32; y++) Array.Copy(block, y * 32, Pixels, ((int)args[3] + y) * width + (int)args[2], 32);
            }
        }
    }

    static List<string> SceneryDrawn(MapTile[] tiles, int[] fog, int w, int h, int seed, bool firstLand)
    {
        var root = new GameObject("fog leak scenery"); var camera = root.AddComponent<Camera>();
        try
        {
            Func<int, int, MapTile> tile = (x, y) => tiles[y * w + x];
            var env = new FirstMatchEnvArt(camera, root.transform);
            foreach (var stone in FirstMatchGroundDetail.Ridge(tile, w, h, seed)) env.AddStone(stone, seed);
            foreach (var spot in AshAndIronPresentation.DecorSpots(w, h, tile, firstLand)) env.AddDecor(spot.x, spot.y, spot.hash);
            env.Refresh(fog, w, h);
            return root.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled)
                .Select(r => r.sprite.name + " " + r.transform.position.ToString("F3") + " " + r.transform.lossyScale.ToString("F3") + " " + r.flipX + " " + r.color.ToString("F3")).ToList();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static int[] Fog(int w, int h, List<int> unexplored)
    {
        var fog = new int[w * h];
        for (var i = 0; i < fog.Length; i++) fog[i] = 2;
        foreach (var i in unexplored) fog[i] = 0;
        return fog;
    }

    static bool Shown(FirstMatchGroundDetail.Decal d, int[] fog, int w) => fog[d.cy * w + d.cx] != 0 && fog[d.oy * w + d.ox] != 0;

    // With the cells of `hidden` unexplored, what is drawn is the same whether they hold what they hold or plain grass.
    static void HiddenAsGrass(string at, MapTile[] tiles, List<int> hidden, int w, int h, int seed, bool firstLand, bool ground)
    {
        var grass = (MapTile[])tiles.Clone();
        foreach (var i in hidden) grass[i] = MapTile.Grass;
        var fog = Fog(w, h, hidden);
        Func<int, int, MapTile> real = (x, y) => tiles[y * w + x], swapped = (x, y) => grass[y * w + x];

        var a = FirstMatchGroundDetail.Scatter(real, w, h, seed, firstLand).Where(d => Shown(d, fog, w)).ToList();
        var b = FirstMatchGroundDetail.Scatter(swapped, w, h, seed, firstLand).Where(d => Shown(d, fog, w)).ToList();
        True(a.Count > 0 && a.SequenceEqual(b), at + ": the same pieces on the ground (" + a.Count + " and " + b.Count + ")");

        var stonesA = StonesDrawn(real, fog, w, h, seed); var stonesB = StonesDrawn(swapped, fog, w, h, seed);
        True(stonesA.SequenceEqual(stonesB), at + ": the same ridge stones (" + stonesA.Count + " and " + stonesB.Count + ")");

        if (!ground) return;
        var spotsA = AshAndIronPresentation.DecorSpots(w, h, real, firstLand).Where(s => fog[Mathf.RoundToInt(s.y) * w + Mathf.RoundToInt(s.x)] != 0).ToList();
        var spotsB = AshAndIronPresentation.DecorSpots(w, h, swapped, firstLand).Where(s => fog[Mathf.RoundToInt(s.y) * w + Mathf.RoundToInt(s.x)] != 0).ToList();
        True(spotsA.SequenceEqual(spotsB), at + ": the same decor");
        var paintA = GroundOf(tiles, w, h, firstLand); var paintB = GroundOf(grass, w, h, firstLand);
        for (var i = 0; i < paintA.Length; i++) True(paintA[i].Equals(paintB[i]), at + ": the same painted ground at pixel " + i);
    }

    static List<string> StonesDrawn(Func<int, int, MapTile> tile, int[] fog, int w, int h, int seed)
    {
        var root = new GameObject("fog leak stones"); var camera = root.AddComponent<Camera>();
        try
        {
            var env = new FirstMatchEnvArt(camera, root.transform);
            foreach (var stone in FirstMatchGroundDetail.Ridge(tile, w, h, seed)) env.AddStone(stone, seed);
            env.Refresh(fog, w, h);
            return root.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled)
                .Select(r => r.sprite.name + " " + r.transform.position.ToString("F3") + " " + r.transform.lossyScale.ToString("F3") + " " + r.flipX + " " + r.color.ToString("F3")).ToList();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Color32[] GroundOf(MapTile[] tiles, int w, int h, bool firstLand)
    {
        var type = typeof(FirstMatchGroundDetail).Assembly.GetType("AshAndIron.Game.FirstMatchTerrainArt").GetNestedType("Job", System.Reflection.BindingFlags.NonPublic);
        var make = type.GetConstructors(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Single(c => c.GetParameters().Length == 6);
        var job = make.Invoke(new object[] { w, h, tiles, "fog leak", firstLand, true });
        type.GetMethod("Step").Invoke(job, new object[] { long.MaxValue });
        return (Color32[])type.GetField("Pixels").GetValue(job);
    }
}
