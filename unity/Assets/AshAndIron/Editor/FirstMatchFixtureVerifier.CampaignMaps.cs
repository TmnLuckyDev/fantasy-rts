using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-521 campaign maps: a c1- map loads by its id but no list, setting or room offers it; soldiers reach its named places; closed cells hold; every
// piece of scenery has its picture and follows the fog.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyCampaignMaps(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        const string id = "c1-millbrook", at = "campaign_map: ";
        var terrain = FirstMatchMaps.Get(id);
        True(terrain != null, at + "loads " + FirstMatchMaps.LastError);
        var map = terrain.Map;
        True(!FirstMatchMaps.Known(id) && Array.IndexOf(FirstMatchMaps.Selectable, id) < 0 && FirstMatchMaps.Name(id) == null, at + "in no map list");
        True(FirstMatchMaps.StartError(id) == FirstMatchMaps.UnknownMap, at + "no skirmish start");
        var settings = FirstMatchSettings.Defaults(); settings.map = id;
        True(FirstMatchSettings.Validate(settings, out _) != "", at + "rooms and settings reject it");
        True(FirstMatchSettings.ResolveForStart(settings).map != id, at + "a resolved setting drops it");

        foreach (var name in new[] { "shrine_foes", "village_foes", "bell", "villagers", "camp_foes", "exit" })
            True(map.TryPlace(name, out var p) && terrain.Distance(map.HumanX, map.HumanY, p.X, p.Y) > 0, at + name + " is reached from the start");
        foreach (var name in new[] { "start", "shrine", "crossing", "village", "bell", "pen", "camp", "trail" })
            True(map.TryArea(name, out _), at + "area " + name);
        True(map.TryArea("pen", out var pen) && map.TryPlace("villagers", out var v) && pen.Contains(v.X, v.Y), at + "the villagers are in the pen");
        var closed = 0;
        for (var y = 0; y < map.Height; y++) for (var x = 0; x < map.Width; x++)
            if (map.Blocked(x, y)) { closed++; True(!terrain.IsPassable(x, y) && !map.Walkable(x, y), at + "a closed cell stays closed"); }
        True(closed > 40, at + "houses and fences close cells, got " + closed);

        FirstMatchAtlasArt.Force(true);
        var root = new GameObject("campaign map test"); var camera = root.AddComponent<Camera>();
        try
        {
            True(FirstMatchEnvArt.Available, at + "scenery art loads");
            var env = new FirstMatchEnvArt(camera, root.transform);
            env.AddMapProps(map);
            Equal(map.PropCount, env.Count, at + "every piece of scenery has its picture");
            foreach (var kind in MapProps.All) True(FirstMatchEnvArt.HasMapProp(kind.Art), at + "every prop has its picture: " + kind.Art);
            var bodies = root.GetComponentsInChildren<SpriteRenderer>(true);
            var fog = new int[map.Width * map.Height];
            env.Refresh(fog, map.Width, map.Height);
            foreach (var body in bodies) True(!body.enabled, at + "hidden on unexplored land");
            for (var i = 0; i < fog.Length; i++) fog[i] = 2;
            env.Refresh(fog, map.Width, map.Height);
            foreach (var body in bodies) True(body.enabled && body.sprite != null, at + "drawn when seen");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); FirstMatchAtlasArt.Force(false); }
        keys.Append(" campaign_map=1");
    }
}
