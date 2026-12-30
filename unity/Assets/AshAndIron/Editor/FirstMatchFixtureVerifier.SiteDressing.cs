using System.Collections.Generic;
using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEditor;
using UnityEngine;

// AI-440: a painted building site shows its owner and what it will be, and a badly damaged painted building keeps team cloth.
public static partial class FirstMatchFixtureVerifier
{
    static string SiteDressingKeys() { var keys = new StringBuilder(); Timed(VerifySiteDressing, keys); return keys.ToString(); }

    static void VerifySiteDressing(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            FirstMatchAtlasArt.Force(true);
            SiteDressingRaces();
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" site_dressing=1");
        DamagedCloth();
        keys.Append(" damaged_cloth=1");
    }

    static void SiteDressingRaces()
    {
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var other = race == MatchSetup.Human ? MatchSetup.Orc : MatchSetup.Human;
            var s = ArtMatch(other, race); // the race under test sits in the second seat
            var hall = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsHeadquarters(u));
            var mine = ArtHall(s);
            s.units.RemoveAll(u => u != hall && u != mine); s.buildings.Clear();
            var site = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Barracks), mine.x + 6, mine.y, "Building"); site.team = 1; s.buildings.Add(site);
            var watcher = ViewUnit(s, FirstMatchRaces.Kind(other, Role.Worker), site.x, site.y - 3, "Idle"); s.units.Add(watcher); // the enemy site is in sight
            using (var stage = new TouchStage(s))
            {
                var heights = new List<float>();
                for (var stageIndex = 0; stageIndex < 3; stageIndex++)
                {
                    site.order = "Building"; site.work = FirstMatchTroops.BuildTicks(site.kind) * (stageIndex * 2 + 1) / 6; stage.Frame(mine, 25f);
                    var label = "site_dressing: " + race + " stage " + (stageIndex + 1);
                    var body = ViewSprite(stage, site.id); var root = body.transform.Find(FirstMatchAtlasArt.SiteName);
                    True(root != null && root.gameObject.activeSelf && body.sprite.name.StartsWith("c" + (stageIndex + 1)), label + " is dressed, " + body.sprite.name);
                    var outline = root.Find("outline").GetComponent<SpriteRenderer>();
                    True(outline.sprite.name.StartsWith("idle") && outline.color.a < .5f, label + " shows the finished shape faintly");
                    var flag = root.Find("flag").GetComponent<SpriteRenderer>();
                    True(flag.gameObject.activeSelf && flag.sharedMaterial.name == "TeamSprite sitekit seat " + FirstMatchSeatColour.Of(1), label + " carries the seat flag, " + flag.sharedMaterial.name);
                    var post = root.Find("post left"); heights.Add(post.localScale.y);
                    if (stageIndex > 0) True(body.sprite.rect.height < outline.sprite.rect.height, label + " walls are lower than the finished building");
                }
                True(heights[0] < heights[1] && heights[1] < heights[2], "site_dressing: the scaffold rises, " + race);
                site.order = "Ready"; site.work = 0; stage.Frame(mine, 25f);
                var done = ViewSprite(stage, site.id);
                True(done.sprite.name.StartsWith("idle") && !done.transform.Find(FirstMatchAtlasArt.SiteName).gameObject.activeSelf, "site_dressing: a finished " + site.kind + " is bare");
            }
        }
    }

    static void DamagedCloth()
    {
        var weak = new List<string>(); var checkedAtlases = 0;
        foreach (var guid in AssetDatabase.FindAssets("_atlas t:TextAsset", new[] { "Assets/AshAndIron/Art/Wave2" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("/Buildings/Resources/") || path.Contains("_wall_") || path.EndsWith("/wall_atlas.json")) continue;
            var colour = DamagePng(path.Replace(".json", ".png")); var mask = DamagePng(path.Replace(".json", "_mask.png"));
            var data = JsonUtility.FromJson<DamageAtlas>(File.ReadAllText(path));
            int Cloth(string name)
            {
                var f = System.Array.Find(data.clips, c => c.name == name).frames.S[0]; var n = 0;
                for (var y = f.y; y < f.y + f.h; y++) for (var x = f.x; x < f.x + f.w; x++)
                { var i = (colour.height - 1 - y) * colour.width + x; if (colour.pixels[i].a > 200 && mask.pixels[i].r > 127) n++; }
                return n;
            }
            checkedAtlases++;
            var share = Cloth("d2") / (float)Mathf.Max(1, Cloth("idle"));
            if (share < .3f) weak.Add(Path.GetFileNameWithoutExtension(path) + "=" + share.ToString("0.00"));
        }
        True(checkedAtlases >= 40 && weak.Count == 0, "damaged_cloth: " + checkedAtlases + " atlases, without team cloth in d2: " + string.Join(" ", weak));
    }

    [System.Serializable] class DamageFrame { public int x, y, w, h; }
    [System.Serializable] class DamageFacing { public DamageFrame[] S; }
    [System.Serializable] class DamageClip { public string name; public DamageFacing frames; }
    [System.Serializable] class DamageAtlas { public DamageClip[] clips; }

    static (int width, int height, Color32[] pixels) DamagePng(string path)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(path));
        var result = (t.width, t.height, t.GetPixels32());
        Object.DestroyImmediate(t);
        return result;
    }
}
