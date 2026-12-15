using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-219 (Q-P6, Q-P7): the Simulation/ portability pins. One key: the integer separation order equals the old double order everywhere that matters,
// and two matches on different maps stepped alternately give the same state as stepped alone.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyAi219Portable(System.Text.StringBuilder keys)
    {
        var kinds = new[] { FirstMatchTroops.Pikeman, FirstMatchTroops.Archer, "Footman", "Grunt", FirstMatchRaces.Harbor, FirstMatchTroops.Range };
        int checkedPairs = 0;
        foreach (var k1 in kinds) foreach (var k2 in kinds)
            for (int d1 = 0; d1 <= 90; d1++) for (int d2 = 0; d2 <= 90; d2++)
            {
                double a = Math.Sqrt(d1) * 32 - FirstMatchCombat.Radius(k1), b = Math.Sqrt(d2) * 32 - FirstMatchCombat.Radius(k2);
                Equal(a < b ? -1 : a > b ? 1 : 0, FirstMatchCombat.CompareSeparation(d1, k1, d2, k2), "integer separation order " + d1 + "/" + k1 + " vs " + d2 + "/" + k2);
                checkedPairs++;
            }
        True(checkedPairs > 0, "AI-219: separation pairs compared");

        // Q-P7: alternating two maps in one process equals separate runs.
        MatchState Make(string map) { var set = FirstMatchSettings.SkirmishDefaults(); set.map = map; return FirstMatchSimulation.NewMatch(new MatchSetup { difficulty = MatchSetup.Hard }, set); }
        const int ticks = 900;
        var maps = new[] { FirstMatchSettings.TwinmereBasin, FirstMatchSettings.PinewatchVale, FirstMatchSettings.FirstLand };
        var alone = new string[maps.Length];
        for (int i = 0; i < maps.Length; i++) { var s = Make(maps[i]); for (int t = 0; t < ticks; t++) FirstMatchSimulation.Step(s); alone[i] = JsonUtility.ToJson(s); }
        var mix = new MatchState[maps.Length]; for (int i = 0; i < maps.Length; i++) mix[i] = Make(maps[i]);
        for (int t = 0; t < ticks; t++) for (int i = maps.Length - 1; i >= 0; i--) FirstMatchSimulation.Step(mix[i]);
        for (int i = 0; i < maps.Length; i++) Equal(alone[i], JsonUtility.ToJson(mix[i]), "AI-219: " + maps[i] + " stepped alternately equals stepped alone");
        keys.Append(" sim_portable=1");
    }
}
