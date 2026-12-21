using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-308: deterministic hit rate of the old foot-radius tap pick against the painted-body pick
{
    [Serializable] class TapFrame { public int w, h, ox, oy; }
    [Serializable] class TapFacings { public TapFrame[] S; }
    [Serializable] class TapClip { public string name; public TapFacings frames; }
    [Serializable] class TapAtlas { public float draw_scale; public int[] pivot_px; public TapClip[] clips; }

    sealed class TapEntity { public int id, order; public string name; public Vector2 feet; public Rect rect; }

    // Phone portrait: 800 px over the 25.6 world units of the 12.8 ortho camera, ground rows compressed by sin(68 deg).
    const float TapPx = 800f / 25.6f;
    static readonly float TapGround = Mathf.Sin(68f * Mathf.Deg2Rad);

    static TapEntity MakeTapEntity(int id, string name, string atlas, bool building, float fx, float fy)
    {
        var text = Resources.Load<TextAsset>(atlas + "_atlas"); if (text == null) throw new Exception("AI308 atlas json missing: " + atlas);
        var a = JsonUtility.FromJson<TapAtlas>(text.text.TrimStart('\uFEFF'));
        TapClip idle = null; foreach (var c in a.clips) if (c.name == "idle") idle = c;
        var f = idle.frames.S[0];
        float sc = (building ? FirstMatchAtlasArt.BuildingScale : FirstMatchAtlasArt.Scale) * a.draw_scale * TapPx / FirstMatchAtlasArt.Ppu;
        var feet = new Vector2(fx * TapPx, fy * TapPx * TapGround);
        var rect = new Rect(feet.x - (a.pivot_px[0] - f.ox) * sc, feet.y - (f.h - (a.pivot_px[1] - f.oy)) * sc, f.w * sc, f.h * sc);
        return new TapEntity { id = id, name = name, order = building ? (name == "Town Hall" ? 5 : 6) : 10, feet = new Vector2(fx, fy), rect = rect };
    }

    static int TapIntended(List<TapEntity> es, Vector2 p) // the topmost drawn body under the point: order, then the lower foot is in front
    {
        TapEntity top = null;
        foreach (var e in es) if (e.rect.Contains(p) && (top == null || e.order > top.order || (e.order == top.order && e.feet.y < top.feet.y))) top = e;
        return top != null ? top.id : -1;
    }

    static void TapRun(string row, List<TapEntity> es, StringBuilder table, ref int oldAll, ref int newAll, ref int nAll)
    {
        var bodies = new List<TapBody>(); var ids = new List<int>(); var feet = new List<Vector2>();
        foreach (var e in es) { bodies.Add(new TapBody { id = e.id, order = e.order, rect = e.rect, feetY = e.feet.y, feetScreen = new Vector2(e.feet.x * TapPx, e.feet.y * TapPx * TapGround), painted = true }); ids.Add(e.id); feet.Add(e.feet); }
        int n = 0, oh = 0, nh = 0; var seen = new HashSet<long>();
        foreach (var e in es)
            for (var i = 1; i <= 7; i++) for (var j = 1; j <= 9; j++) // a 7x9 grid of fingertips from 12 to 88 percent of each visible body
            {
                var p = new Vector2(e.rect.x + e.rect.width * (.12f + .76f * (i - 1) / 6f), e.rect.y + e.rect.height * (.12f + .76f * (j - 1) / 8f));
                if (!seen.Add(((long)Mathf.RoundToInt(p.x * 4) << 32) ^ (uint)Mathf.RoundToInt(p.y * 4))) continue;
                int want = TapIntended(es, p);
                int cx = Mathf.RoundToInt(p.x / TapPx), cy = Mathf.RoundToInt(p.y / (TapPx * TapGround));
                int oldPick = FirstMatchTapPick.Feet(ids, feet, cx, cy);
                int body = FirstMatchTapPick.Body(bodies, p); int newPick = body >= 0 ? body : oldPick; // TryWorldTap: the body pick, else the foot radius
                n++; if (oldPick == want) oh++; if (newPick == want) nh++;
            }
        oldAll += oh; newAll += nh; nAll += n;
        table.AppendLine(string.Format("AI308_ROW {0,-28} taps={1,3} old={2,3} ({3,5:0.0}%) new={4,3} ({5,5:0.0}%)", row, n, oh, 100f * oh / n, nh, 100f * nh / n));
        if (nh < oh) throw new Exception("AI308 the body pick regressed on " + row + ": old " + oh + " new " + nh);
    }

    public static void RunTapPick() { VerifyTapPickBody(); Debug.Log("AI308_TAP_PICK_SUCCEEDED"); } // quick entry for this card alone

    private static void VerifyTapPickBody()
    {
        var table = new StringBuilder(); int o = 0, w = 0, n = 0;
        foreach (var k in new[] { new[] { "Peasant", "peasant" }, new[] { "Footman", "human" }, new[] { "Pikeman", "pikeman" }, new[] { "Knight", "knight" }, new[] { "Siege Engine", "siege" } })
            TapRun("solo " + k[0], new List<TapEntity> { MakeTapEntity(1, k[0], k[1], false, 10f, 10f) }, table, ref o, ref w, ref n);
        TapRun("overlap 2 Footmen (0.5 apart)", new List<TapEntity> { MakeTapEntity(1, "Footman", "human", false, 10f, 10f), MakeTapEntity(2, "Footman", "human", false, 10.5f, 10.4f) }, table, ref o, ref w, ref n);
        TapRun("overlap Peasant behind Knight", new List<TapEntity> { MakeTapEntity(1, "Peasant", "peasant", false, 10f, 11f), MakeTapEntity(2, "Knight", "knight", false, 10.4f, 10f) }, table, ref o, ref w, ref n);
        TapRun("cluster 4 Footmen (0.7 apart)", new List<TapEntity> { MakeTapEntity(1, "Footman", "human", false, 10f, 10f), MakeTapEntity(2, "Footman", "human", false, 10.7f, 10.15f), MakeTapEntity(3, "Footman", "human", false, 10.35f, 10.7f), MakeTapEntity(4, "Footman", "human", false, 10.35f, 9.3f) }, table, ref o, ref w, ref n);
        TapRun("Footman beside Barracks", new List<TapEntity> { MakeTapEntity(1, "Barracks", "barracks", true, 10f, 10f), MakeTapEntity(2, "Footman", "human", false, 12.3f, 10f) }, table, ref o, ref w, ref n);
        TapRun("Peasant in front of Barracks", new List<TapEntity> { MakeTapEntity(1, "Barracks", "barracks", true, 10f, 10f), MakeTapEntity(2, "Peasant", "peasant", false, 10.5f, 8.3f) }, table, ref o, ref w, ref n);
        TapRun("Knight beside Town Hall", new List<TapEntity> { MakeTapEntity(1, "Town Hall", "hall", true, 10f, 10f), MakeTapEntity(2, "Knight", "knight", false, 12.6f, 9.4f) }, table, ref o, ref w, ref n);
        TapRun("2 Footmen at Farm and Range", new List<TapEntity> { MakeTapEntity(1, "Farm", "farm", true, 10f, 10f), MakeTapEntity(2, "Archery Range", "range", true, 13.5f, 10f), MakeTapEntity(3, "Footman", "human", false, 11.7f, 10.3f), MakeTapEntity(4, "Footman", "human", false, 11.9f, 9f) }, table, ref o, ref w, ref n);
        table.AppendLine(string.Format("AI308_TOTAL taps={0} old={1} ({2:0.0}%) new={3} ({4:0.0}%)", n, o, 100f * o / n, w, 100f * w / n));
        Debug.Log(table.ToString());
        if (n < 300 || w != n || w <= o) throw new Exception("AI308 tap pick: expected every painted-body tap to hit its drawn target and to beat the foot radius, got new " + w + "/" + n + " old " + o);
    }
}
