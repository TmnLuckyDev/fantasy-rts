using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-396 soft_fog: the soft fog of the painted art never shows what is under it. Every texel a bilinear sample inside an unexplored cell can read is opaque
// and has the colour of the never-explored map; explored land out of sight keeps at least the full dimming; repainting only the changed cells gives
// the same picture as painting from scratch; an unchanged grid repaints nothing.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifySoftFog(StringBuilder keys)
    {
        const int w = 24, h = 18, spc = AshAndIron.Game.FirstMatchSoftFog.SamplesPerCell, shade = AshAndIron.Game.FirstMatchSoftFog.SeenShade;
        var blank = new AshAndIron.Game.FirstMatchSoftFog(w, h); True(blank.Paint(null), "soft_fog: the first paint");
        var fog = new AshAndIron.Game.FirstMatchSoftFog(w, h);
        var grid = new int[w * h];
        var random = new System.Random(396);
        for (var step = 0; step < 30; step++)
        {
            // a sight disc appears, what was in sight turns explored
            for (var i = 0; i < grid.Length; i++) if (grid[i] == 2) grid[i] = 1;
            int cx = random.Next(w), cy = random.Next(h), r = 1 + random.Next(4);
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) grid[y * w + x] = 2;
            fog.Paint(grid);
            True(!fog.Paint((int[])grid.Clone()), "soft_fog: an unchanged grid repaints nothing");
            var fresh = new AshAndIron.Game.FirstMatchSoftFog(w, h); fresh.Paint(grid);
            for (var i = 0; i < fog.Pixels.Length; i++) True(Same(fog.Pixels[i], fresh.Pixels[i]), "soft_fog: repainting the changed cells equals a full paint, texel " + i);
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var state = grid[y * w + x];
                if (state == 2) continue;
                // a bilinear sample inside the cell reads its own texels and the ring around them
                for (var ty = Mathf.Max(0, y * spc - 1); ty <= Mathf.Min(fog.Height - 1, y * spc + spc); ty++)
                for (var tx = Mathf.Max(0, x * spc - 1); tx <= Mathf.Min(fog.Width - 1, x * spc + spc); tx++)
                {
                    var i = ty * fog.Width + tx;
                    if (state == 0) True(Same(fog.Pixels[i], blank.Pixels[i]) && fog.Pixels[i].a == 255, "soft_fog: an unexplored cell shows nothing at texel " + tx + "," + ty);
                    else True(fog.Pixels[i].a >= shade, "soft_fog: explored land out of sight stays dimmed at texel " + tx + "," + ty);
                }
            }
        }
        for (var i = 0; i < grid.Length; i++) grid[i] = 2;
        fog.Paint(grid);
        foreach (var p in fog.Pixels) True(p.a == 0, "soft_fog: land in sight is clear");
        keys.Append(" soft_fog=1");
    }

    static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
}
