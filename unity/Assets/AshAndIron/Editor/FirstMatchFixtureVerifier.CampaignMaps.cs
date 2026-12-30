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
        VerifyMissionScenery(keys);
    }

    static void VerifyMissionScenery(StringBuilder keys)
    {
        var maps = new[]
        {
            "c1-reedmarsh", FirstMatchSettings.AshfordOriginal, "twinmere-basin",
            "pinewatch-vale", "c1-delve", "c1-narrows", "ironbreak-pass"
        };
        var counts = new[] { 13, 9, 6, 7, 9, 9, 11 };
        FirstMatchAtlasArt.Force(true);
        try
        {
            for (var i = 0; i < maps.Length; i++)
            {
                var mission = "c1-0" + (i + 2);
                var map = FirstMatchMaps.Get(maps[i]).Map;
                var root = new GameObject(mission + " scenery test");
                try
                {
                    var env = new FirstMatchEnvArt(root.AddComponent<Camera>(), root.transform);
                    env.AddMissionProps(null, map.Id);
                    Equal(0, env.Count, map.Id + " without a mission");
                    env.AddMissionProps(mission, "practice");
                    Equal(0, env.Count, mission + " on the wrong map");
                    env.AddMissionProps(mission, map.Id);
                    Equal(counts[i], env.Count, mission + " scenery loads");
                    Equal(0, root.GetComponentsInChildren<Collider>(true).Length, mission + " has no colliders");
                    var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
                    var fog = new int[map.Width * map.Height];
                    env.Refresh(fog, map.Width, map.Height);
                    foreach (var renderer in renderers) True(!renderer.enabled, mission + " is hidden on unexplored land");
                    if (i == 0)
                    {
                        var tent = root.transform.Find("tent_large env prop").GetComponent<SpriteRenderer>();
                        fog[38 * map.Width + 54] = 2;
                        env.Refresh(fog, map.Width, map.Height);
                        True(!tent.enabled, mission + " tent stays hidden until its full footprint is explored");
                    }
                    for (var cell = 0; cell < fog.Length; cell++) fog[cell] = 1;
                    env.Refresh(fog, map.Width, map.Height);
                    foreach (var renderer in renderers) True(renderer.enabled && renderer.sprite != null, mission + " is drawn on explored land");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
        }
        finally { FirstMatchAtlasArt.Force(false); }
        keys.Append(" mission_scenery=1");
    }
}
