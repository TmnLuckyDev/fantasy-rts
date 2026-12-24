using System.Globalization;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-431 minimap_fog: the maps show what this seat has explored in terrain colours, and nothing gives the enemy base away before that.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyMiniMapFog(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        string cost;
        try { MiniMapColours(); EnemyBaseHidden(); cost = MiniMapCost(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("MINIMAP_COST " + cost); // a timing, not a pin
        keys.Append(" minimap_fog=1");
    }

    static void MiniMapColours()
    {
        foreach (MapTile tile in System.Enum.GetValues(typeof(MapTile)))
        {
            var land = FirstMatchMiniMap.Land(tile); var into = new Color32[3];
            FirstMatchMiniMap.Compose(new[] { land, land, land }, new[] { 0, 1, 2 }, 3, into);
            int Sum(Color32 c) => c.r + c.g + c.b;
            int Apart(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            True(into[2].Equals(land), "minimap_fog: land in sight wears its terrain colour " + tile);
            True(Sum(into[1]) < Sum(into[2]) * .7f && Sum(into[1]) > Sum(into[2]) * .5f, "minimap_fog: explored land is the same colour dimmer " + tile);
            True(Apart(into[1], FirstMatchMiniMap.Mist) >= 40 && Apart(into[1], FirstMatchMiniMap.MistFleck) >= 40, "minimap_fog: the mist differs from explored " + tile);
            True(into[0].Equals(FirstMatchMiniMap.Mist) || into[0].Equals(FirstMatchMiniMap.MistFleck), "minimap_fog: unexplored land is mist, whatever lies there " + tile);
        }
    }

    static void EnemyBaseHidden()
    {
        foreach (var map in FirstMatchMaps.Selectable)
        {
            string at = " on " + map;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
            True(!FirstMatchGoal.EnemyFound(s), "minimap_fog: the enemy base is not known at the start" + at);
            var hall = FirstMatchGoal.EnemyHall(s); int width = FirstMatchTerrain.Of(s)?.Map.Width ?? FirstMatchVisibility.Width, cell = hall.y * width + hall.x;
            var online = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s)); online.units.RemoveAll(u => u.team != 0); // a session lists no unit out of sight
            True(!FirstMatchGoal.EnemyFound(online), "minimap_fog: nor online" + at);
            s.humanVisibility[cell] = 2; True(FirstMatchGoal.EnemyFound(s), "minimap_fog: seen, it is known" + at);
            s.humanVisibility[cell] = 1; True(FirstMatchGoal.EnemyFound(s), "minimap_fog: it stays known out of sight" + at);
            True(FirstMatchGoal.EnemyFound(JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s))), "minimap_fog: and after a save" + at);
            FirstMatchGoal.EnemyStart(s, width, out int x, out int y);
            online.humanVisibility[y * width + x] = 1; True(FirstMatchGoal.EnemyFound(online), "minimap_fog: online without the headquarters in the list" + at);
        }
        var fresh = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        FirstMatchTerrain.EnsureFog(fresh); FirstMatchTerrain.RecomputeFog(fresh);
        Equal("Find and destroy the Great Hall", FirstMatchGoal.FindLine(fresh), "minimap_fog: until then the goal line says to find it");
        var goal = new FirstMatchGoal(); goal.Frame(fresh, 0f, true); GoalRun(goal, fresh, FirstMatchGoal.ShowSeconds + 1f);
        var theirs = FirstMatchGoal.EnemyHall(fresh); fresh.humanVisibility[theirs.y * FirstMatchTerrain.Width(fresh) + theirs.x] = 2;
        goal.Frame(fresh, 0f, true); Equal(1f, goal.Alpha, "minimap_fog: finding the base shows the goal once more");
    }

    static string MiniMapCost()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), FirstMatchSetup.SkirmishFor(FirstMatchSettings.TwinmereBasin));
        FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
        var land = FirstMatchMiniMap.Terrain(s, w, h); var into = new Color32[w * h]; var seen = new int[w * h];
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int times = 100;
        for (int n = 0; n < times; n++)
        {
            for (int i = 0; i < seen.Length; i++) seen[i] = s.humanVisibility[i];
            FirstMatchMiniMap.Compose(land, seen, w, into); texture.SetPixels32(into); texture.Apply(false, false);
        }
        double ms = watch.Elapsed.TotalMilliseconds / times;
        UnityEngine.Object.DestroyImmediate(texture);
        True(ms < 5.0, "minimap_fog: a repaint of Twinmere stays cheap, " + ms);
        return "twinmere cells=" + w * h + " compose_upload_ms=" + ms.ToString("0.000", CultureInfo.InvariantCulture);
    }
}
