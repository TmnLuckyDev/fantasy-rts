using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-095: contact sheets of every unit kind for both teams, drawn by the real presentation (MakeEntity/UpdateEntity) on the
// real camera pitch. Developer tool only: writes PNGs under unity/Logs/ai095 and never touches the match or the player path.
public static class FirstMatchKindArtSheet
{
    static readonly string[] Units = { "Footman", "Grunt", "Peasant", "Peon", "Scout", FirstMatchTroops.Pikeman, FirstMatchTroops.Archer };
    static readonly string[] Structures = { "Barracks", FirstMatchTroops.Range, "Farm", "Town Hall", "Great Hall" };

    public static void RenderSheets()
    {
        var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "ai095"); Directory.CreateDirectory(dir);
        var camObject = new GameObject("sheet camera"); var cam = camObject.AddComponent<Camera>();
        cam.orthographic = true; cam.transform.rotation = Quaternion.Euler(68, 0, 0); cam.backgroundColor = new Color(.13f, .16f, .15f); cam.clearFlags = CameraClearFlags.SolidColor;
        var l = new GameObject("key light").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.35f; l.transform.rotation = Quaternion.Euler(48, -32, 0);
        var art = new AshAndIronPresentation(cam, new Dictionary<string, Material>());
        art.BuildWorld();
        var vis = FirstMatchVisibility.Ensure(null); for (var i = 0; i < vis.Length; i++) vis[i] = 2; art.UpdateFog(vis);
        var views = new List<GameObject>(); var id = 100;
        // team 0 (blue) and team 1 (red) unit rows, then the structures. Cell spacing 2 for units, 4 for structures.
        for (var team = 0; team < 2; team++)
            for (var i = 0; i < Units.Length; i++) Place(art, views, id++, team, Units[i], 4 + i * 2, team == 0 ? 20 : 17, i % 2 == 1 && Units[i] != FirstMatchTroops.Archer);
        // one walking frame of each painted unit, below the idle rows
        for (var team = 0; team < 2; team++) { Place(art, views, id++, team, FirstMatchTroops.Pikeman, 4 + team * 4, 14, true); Place(art, views, id++, team, FirstMatchTroops.Archer, 12 + team * 4, 14, true); }
        for (var team = 0; team < 2; team++)
            for (var i = 0; i < Structures.Length; i++) Place(art, views, id++, team, Structures[i], 4 + i * 4, team == 0 ? 10 : 5, false);
        var center = new Vector3(10, 0, 12.5f);
        Shot(cam, center, 12.8f, 420, 740, Path.Combine(dir, "gameplay-420x740.png"));
        Shot(cam, center, 14.45f, 420, 740, Path.Combine(dir, "native36-420x740.png")); // 36 px sprites at 1:1
        Shot(cam, new Vector3(10, 0, 18.5f), 4.3f, 420, 740, Path.Combine(dir, "zoom-units.png"));
        Shot(cam, new Vector3(13, 0, 7.5f), 6f, 740, 740, Path.Combine(dir, "zoom-structures.png"));
        Debug.Log("AI095_SHEETS_WRITTEN " + dir);
    }

    static void Place(AshAndIronPresentation art, List<GameObject> views, int id, int team, string kind, int x, int y, bool walking)
    {
        var e = new MatchUnit { id = id, team = team, kind = kind, x = x, y = y, hp = 50, order = "Idle", movement = walking ? 5 : 0 };
        if (kind == FirstMatchTroops.Pikeman || kind == FirstMatchTroops.Archer || kind == "Footman" || kind == "Grunt") e.hp = FirstMatchTroops.MaxHp(kind) - 20;
        var view = art.MakeEntity(e); views.Add(view);
        art.UpdateEntity(view, e, false, true, new Vector2(x, y), 1f, true);
    }

    static void Shot(Camera cam, Vector3 target, float size, int w, int h, string path)
    {
        cam.orthographicSize = size; cam.transform.position = new Vector3(target.x, 28, target.z - 11.3f);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
    }

    // Native-pixel contact sheet of the painted textures next to the Footman and Barracks references (4x nearest), plus silhouettes.
    public static void RenderSprites()
    {
        var dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "ai095"); Directory.CreateDirectory(dir);
        var cells = new List<Texture2D>();
        var root = Path.GetDirectoryName(Application.dataPath) + "/Assets/AshAndIron/Resources/AshAndIron/ReferenceArt/";
        Texture2D Png(string n) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); ImageConversion.LoadImage(t, File.ReadAllBytes(root + n + ".png")); return t; }
        foreach (var race in new[] { 0, 1 })
        {
            var r = FirstMatchKindArt.RaceName(race);
            cells.Add(Png(r + "-blade-0")); cells.Add(FirstMatchKindArt.Painted("pike", race, 0).texture); cells.Add(FirstMatchKindArt.Painted("pike", race, 1).texture);
            cells.Add(FirstMatchKindArt.Painted("archer", race, 0).texture); cells.Add(FirstMatchKindArt.Painted("archer", race, 1).texture);
            cells.Add(Png(r + "-barracks-0")); cells.Add(FirstMatchKindArt.Painted("range", race, 0).texture);
        }
        const int S = 4, cw = 50, ch = 46, pad = 4;
        var perRow = 7; var w = perRow * (cw * S + pad) + pad; var h = 4 * (ch * S + pad) + pad;
        var sheet = new Texture2D(w, h, TextureFormat.RGBA32, false); var fill = new Color32[w * h];
        for (var i = 0; i < fill.Length; i++) fill[i] = new Color32(86, 118, 84, 255);
        sheet.SetPixels32(fill);
        for (var mode = 0; mode < 2; mode++)
            for (var i = 0; i < cells.Count; i++)
            {
                var t = cells[i]; var px = t.GetPixels32(); var row = (i / perRow) + mode * 2; var col = i % perRow;
                var ox = pad + col * (cw * S + pad) + ((cw - t.width) / 2) * S; var oy = pad + (3 - row) * (ch * S + pad) + 2 * S;
                for (var y = 0; y < t.height; y++) for (var x = 0; x < t.width; x++)
                {
                    var c = px[y * t.width + x]; if (c.a < 128) continue; if (mode == 1) c = new Color32(20, 20, 24, 255);
                    for (var dy = 0; dy < S; dy++) for (var dx = 0; dx < S; dx++) sheet.SetPixel(ox + x * S + dx, oy + y * S + dy, c);
                }
            }
        sheet.Apply(); File.WriteAllBytes(Path.Combine(dir, "sprites-4x.png"), sheet.EncodeToPNG());
        Debug.Log("AI095_SPRITES_WRITTEN " + dir);
    }
}
