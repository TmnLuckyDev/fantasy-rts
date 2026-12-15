using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-219 (Q-P6): the engine side of the map loader. Simulation/ asks FirstMatchMaps.TextSource for a map file; this reads it from Resources.
    public static class FirstMatchMapSource
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Install() => FirstMatchMaps.TextSource = file => { var asset = Resources.Load<TextAsset>(FirstMatchMaps.ResourceFolder + file); return asset == null ? null : asset.text; };
    }
}

namespace AshAndIron.Game.Rules
{
    // AI-219: NavGrid's JsonUtility round trip lives here, outside Simulation/ (it was NavGrid.ToJson / NavGrid.FromJson).
    public static class NavGridJson
    {
        public static string ToJson(this NavGrid grid) => JsonUtility.ToJson(grid.ToData());
        public static NavGrid FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return NavGrid.FromData(JsonUtility.FromJson<NavGridData>(json)); } catch (System.ArgumentException) { return null; }
        }
    }
}
