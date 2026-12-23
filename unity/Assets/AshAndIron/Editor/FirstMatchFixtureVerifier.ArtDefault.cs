using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-402 art_default: the painted art is the default for players and ?art=classic turns it off; a missing shader keeps the classic art; every unit and building
// kind of every race draws a sprite in painted mode (the kinds still on classic art are listed here, so a new atlas or a new kind has to update the list);
// the first frame of a match, before any tick, already wears the painted art of both races, whose atlases are then all loaded.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunArtDefault() { var k = new StringBuilder(); VerifyArtDefault(k); Debug.Log("AI402_ART_DEFAULT_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyArtDefault(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; var source = FirstMatchAtlasArt.ShaderSource;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        var measured = new List<string>();
        try
        {
            ArtModeRules();
            ArtShaderMissing();
            ArtEveryKind(measured);
            ArtFirstFrame();
        }
        finally { FirstMatchAtlasArt.ShaderSource = source; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        foreach (var line in measured) Debug.Log("ART402 " + line);
        keys.Append(" art_default=1");
    }

    static void ArtModeRules()
    {
        const string site = "https://example.test/index.html";
        foreach (var (url, painted) in new[] {
            ("", true), (site, true), (site + "?art=atlas", true), (site + "?art=classic", false),
            (site + "?seat=orc,human&backend=quantum", true), (site + "?seat=orc,human&art=classic", false), (site + "?art=classic&d20=1", false),
            (site + "?smart=classic", true), (site + "?art=other", true), (site + "#art=classic", true) })
            Equal(painted, FirstMatchAtlasArt.WantsPainted(url, new string[0]), "art_default: url " + url);
        Equal(false, FirstMatchAtlasArt.WantsPainted("", new[] { "game", "-art", "classic" }), "art_default: -art classic");
        Equal(true, FirstMatchAtlasArt.WantsPainted("", new[] { "game", "-art", "atlas" }), "art_default: -art atlas");
        Equal(true, FirstMatchAtlasArt.WantsPainted(null, null), "art_default: nothing to read");
        FirstMatchAtlasArt.Force(null); Equal(false, FirstMatchAtlasArt.Enabled, "art_default: the Editor outside play mode is classic unless a caller says otherwise");
        FirstMatchAtlasArt.Force(true); Equal(true, FirstMatchAtlasArt.Enabled, "art_default: forced painted");
        FirstMatchAtlasArt.Force(false); Equal(false, FirstMatchAtlasArt.Enabled, "art_default: forced classic");
    }

    static void ArtShaderMissing()
    {
        var source = FirstMatchAtlasArt.ShaderSource;
        try
        {
            FirstMatchAtlasArt.ShaderSource = () => null; FirstMatchAtlasArt.Force(true);
            Equal(false, FirstMatchAtlasArt.Enabled, "art_default: no shader, no painted art");
            True(!FirstMatchAtlasArt.Has("Footman") && !FirstMatchAtlasArt.HasBuilding("Town Hall", "human") && !FirstMatchEnvArt.Available && FirstMatchAtlasArt.OccluderMaterial == null, "art_default: no shader, classic units, buildings and props");
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            using (var stage = new TouchStage(s))
            {
                stage.Frame(ArtHall(s), 12.8f);
                int drawn = 0;
                foreach (var view in stage.P.Get<Dictionary<int, GameObject>>("views").Values)
                {
                    if (!view.activeSelf) continue;
                    var sprite = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>().sprite;
                    True(sprite != null && !sprite.texture.name.EndsWith("_atlas"), "art_default: no shader, classic sprite on " + view.name); drawn++;
                }
                True(drawn > 0, "art_default: no shader, the match is drawn");
            }
        }
        finally { FirstMatchAtlasArt.ShaderSource = source; FirstMatchAtlasArt.Force(null); }
    }

    static MatchState ArtMatch(string player, string opponent) => FirstMatchSimulation.NewMatchOnMap(new MatchSetup { playerRace = player, opponentRace = opponent }, ClassicSettings());
    static MatchUnit ArtHall(MatchState s) => s.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && FirstMatchSimulation.IsHeadquarters(u));

    // The kinds of each race that have no atlas yet and are drawn with the classic art.
    static readonly Dictionary<string, string> ArtClassicKinds = new Dictionary<string, string> {
        { "human", "Harbor,Transport Ship,Warship" },
        { "orc", "Scout,Transport Ship,War Port,Warship" },
        { "dwarf", "Iron Dock,Iron Warship,Siege Cannon,Transport Ship,Tunnel Pathfinder" },
        { "elf", "Grove Warship,Transport Ship,Willow Harbor" },
        { "undead", "Dread Warship,Drowned Pier,Transport Ship" } };

    [Serializable] class ArtClipName { public string name; }
    [Serializable] class ArtClipNames { public ArtClipName[] clips; }

    static void ArtEveryKind(List<string> measured)
    {
        FirstMatchAtlasArt.Force(true);
        var all = new HashSet<Texture>();
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var classic = new List<string>(); var textures = new HashSet<Texture>();
            foreach (Role role in Enum.GetValues(typeof(Role)))
            {
                var kind = FirstMatchRaces.Kind(race, role); var row = FirstMatchRaces.Of(kind);
                if (row.IsUnit && !row.IsTrainable) continue; // the Human, Orc and Dwarf "Support" row: nothing trains it
                True(row.IsUnit || row.IsStructure, "art_default: " + kind + " is a unit or a building");
                bool unit = row.IsUnit && FirstMatchAtlasArt.Has(kind, race), building = row.IsStructure && FirstMatchAtlasArt.HasBuilding(kind, race);
                if (!unit && !building)
                {
                    var old = FirstMatchKindArt.Build(kind, FirstMatchRaces.RaceIndex(race), 0);
                    True(old != null && old.name != "ai095-placeholder", "art_default: classic sprite for " + race + " " + kind);
                    classic.Add(kind); continue;
                }
                var sprite = unit ? FirstMatchAtlasArt.UnitIdle(kind) : FirstMatchAtlasArt.BuildingIdle(kind, race); // the idle south frame
                True(sprite != null && sprite.texture.name.EndsWith("_atlas"), "art_default: atlas sprite for " + race + " " + kind);
                textures.Add(sprite.texture);
                var prefix = sprite.texture.name.Substring(0, sprite.texture.name.Length - "_atlas".Length);
                var names = new HashSet<string>();
                foreach (var c in JsonUtility.FromJson<ArtClipNames>(Resources.Load<TextAsset>(prefix + "_atlas").text).clips) names.Add(c.name);
                foreach (var need in building ? new[] { "idle", "c1", "c2", "c3", "d1", "d2", "rubble" } : new[] { "idle", "walk", "attack", "death" })
                    True(names.Contains(need), "art_default: " + kind + " has the " + need + " clip");
                True(Resources.Load<Texture2D>(prefix + "_atlas_mask") != null && (!building || Resources.Load<Texture2D>(prefix + "_shadow") != null), "art_default: mask and shadow of " + kind);
            }
            classic.Sort(StringComparer.Ordinal);
            Equal(ArtClassicKinds[race], string.Join(",", classic), "art_default: the " + race + " kinds still on classic art");
            long bytes = 0;
            foreach (var t in textures)
            {
                var prefix = t.name.Substring(0, t.name.Length - "_atlas".Length); all.Add(t);
                foreach (var suffix in new[] { "_atlas", "_atlas_mask", "_shadow" }) { var x = Resources.Load<Texture2D>(prefix + suffix); if (x != null) bytes += x.width * (long)x.height * 4; }
            }
            measured.Add("memory race=" + race + " atlases=" + textures.Count + " rgba32_bytes=" + bytes);
        }
        long env = 0;
        foreach (var name in new[] { "trees", "rocks", "sites", "decor" }) foreach (var suffix in new[] { "_atlas", "_shadow" }) { var x = Resources.Load<Texture2D>(name + suffix); env += x.width * (long)x.height * 4; }
        measured.Add("memory env rgba32_bytes=" + env);
        // Ground paint at match start, both modes, same map (Editor Mono: read the ratio).
        var map = FirstMatchTerrain.Of(ArtMatch(MatchSetup.Human, MatchSetup.Orc)).Map;
        var paint = typeof(FirstMatchAtlasArt).Assembly.GetType("AshAndIron.Game.FirstMatchTerrainArt").GetMethod("Paint", new[] { typeof(int), typeof(int), typeof(FirstMatchMapData), typeof(bool) });
        foreach (var painted in new[] { false, true, false, true })
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var texture = (Texture2D)paint.Invoke(null, new object[] { map.Width, map.Height, map, painted });
            measured.Add("ground painted=" + (painted ? 1 : 0) + " ms=" + watch.ElapsedMilliseconds + " size=" + texture.width + "x" + texture.height);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    // Each race in the player's seat, the next one opposite, first render with no tick: atlas sprites wherever an atlas exists, and both races loaded.
    static void ArtFirstFrame()
    {
        var loaded = (IDictionary)typeof(FirstMatchAtlasArt).GetField("loaded", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        var races = FirstMatchRaces.AllRaceIds;
        for (var i = 0; i < races.Length; i++)
        {
            FirstMatchAtlasArt.Force(true); loaded.Clear();
            string player = races[i], opponent = races[(i + 1) % races.Length];
            var s = ArtMatch(player, opponent);
            Equal(player, FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam), "art_default: the " + player + " match starts");
            using (var stage = new TouchStage(s))
            {
                Equal(0, s.tick, "art_default: no tick has run");
                stage.Frame(ArtHall(s), 12.8f);
                var views = stage.P.Get<Dictionary<int, GameObject>>("views");
                int painted = 0;
                var entities = new List<MatchUnit>(s.units); entities.AddRange(s.buildings);
                foreach (var e in entities)
                {
                    var race = FirstMatchRaces.RaceOf(s, e.team);
                    if (!views.TryGetValue(e.id, out var view) || !view.activeSelf || !(FirstMatchAtlasArt.Has(e.kind, race) || FirstMatchAtlasArt.HasBuilding(e.kind, race))) continue;
                    var sprite = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>().sprite;
                    True(sprite.texture.name.EndsWith("_atlas"), "art_default: first frame of " + race + " " + e.kind + " is painted, got " + sprite.texture.name); painted++;
                }
                True(painted >= 2, "art_default: the " + player + " start is drawn painted");
                var expected = new HashSet<string>();
                foreach (var race in new[] { player, opponent })
                    foreach (Role role in Enum.GetValues(typeof(Role)))
                    {
                        var kind = FirstMatchRaces.Kind(race, role);
                        if (FirstMatchAtlasArt.Has(kind, race)) expected.Add(kind); else if (FirstMatchAtlasArt.HasBuilding(kind, race)) expected.Add(race + "/" + kind); // AI-400b: one building kind can have an atlas per race
                    }
                Equal(expected.Count, loaded.Count, "art_default: the atlases of " + player + " and " + opponent + " and no other race are loaded");
            }
        }
    }
}
