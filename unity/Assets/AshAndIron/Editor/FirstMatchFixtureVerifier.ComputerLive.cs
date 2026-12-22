using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-381: the live path. The menu's "Normal vs computer" (a fresh store, default choice, flow.StartSettings, FirstMatchSetup.Start) must run the
// escalating FirstMatchComputer, not the fixed First Land script (2-unit waves, 3 workers, no scout) the live build played in AI-379.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyComputerLivePath(System.Text.StringBuilder keys)
    {
        const int c = FirstMatchRaces.ComputerTeam;
        liveDefaultMap = true; var f = MakeFlow(new MemorySetupStore(), false); liveDefaultMap = false;
        Equal(MatchSetup.Normal, f.Choice.difficulty, "AI-381: the menu default is Normal");
        var s = AshAndIron.Game.FirstMatchSetup.Start(f.Choice, f.StartSettings, out var toast);
        Equal("", toast, "AI-381: the live start has no toast");
        True(FirstMatchSettings.RulesetOf(s) == Ruleset.Skirmish && FirstMatchTerrain.Of(s) != null, "AI-381: the default menu match runs the skirmish ruleset, so ThinkComputer reaches FirstMatchComputer");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, new[] { 2, 3, 4 }, "Gather", 0, 0, out _), "AI-381: the passive player's workers gather");
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)); var peak = new List<int>(); int prev = 0, workers3600 = 0, scoutAt = 0;
        while (s.tick < 12000 && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s); home.hp = FirstMatchProgression.MaxHp(s, home);
            s.units.RemoveAll(u => u.team == c && u.hp > 0 && u.order == "Raid" && (u.x - home.x) * (u.x - home.x) + (u.y - home.y) * (u.y - home.y) < 64);
            int raiders = s.units.FindAll(u => u.team == c && u.hp > 0 && u.order == "Raid").Count;
            if (raiders > 0 && prev == 0) peak.Add(raiders); else if (raiders > 0 && peak.Count > 0) peak[peak.Count - 1] = System.Math.Max(peak[peak.Count - 1], raiders);
            prev = raiders;
            if (s.tick == 3600) workers3600 = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchSimulation.IsWorker(u)).Count;
            if (scoutAt == 0 && s.tick <= 9600 && s.computerMemory.scoutAt > 0) scoutAt = s.computerMemory.scoutAt;
        }
        Debug.Log("AI381_LIVE_PATH workers_3600=" + workers3600 + " scout_at=" + scoutAt + " waves=" + string.Join(",", peak));
        True(peak.Count >= 3 && peak[2] >= 5, "AI-381: the live Normal match's third wave has 5+ units (" + string.Join(",", peak) + ")");
        True(workers3600 >= 6, "AI-381: the live Normal match has 6+ workers by tick 3600 (" + workers3600 + ")");
        True(scoutAt > 0, "AI-381: the live Normal match sends a scout by tick 9600");
        keys.Append(" computer_live_path=1");
    }
}
