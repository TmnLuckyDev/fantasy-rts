using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-390: Easy is winnable for a new player on Ashford Classic. FirstMatchEasyBot plays the Human seat through the command path.
// easy_curve: the short proof of the Easy targets (the new player up to 8 minutes, three average offsets). RunEasyCurve: the full matrix (3 difficulties x 3 skills x 5 start offsets).
public static partial class FirstMatchFixtureVerifier
{
    static string EasyCurveRow(string difficulty, FirstMatchEasyBot.Skill skill, IReadOnlyList<FirstMatchEasyBot.Result> r) =>
        "diff=" + difficulty + " skill=" + skill.ToString().ToLowerInvariant() +
        " won=" + r.Count(x => x.Outcome == "Victory") + " lost=" + r.Count(x => x.Outcome == "Defeat") + " held=" + r.Count(x => x.Outcome == "Hold") + " survived_8min=" + r.Count(x => x.Survived) +
        " end=" + string.Join(",", r.Select(x => x.EndTick)) + " waves=" + string.Join(",", r.Select(x => x.Waves)) + " raiders=" + string.Join(",", r.Select(x => x.Launched)) +
        " hall=" + string.Join(",", r.Select(x => x.HallHp)) + " army=" + string.Join(",", r.Select(x => x.ArmyPeak)) + " trickle=" + string.Join(",", r.Select(x => x.Trickle));

    // Batch entry for the full measurement only; RunOpeningEconomy stays the gate.
    public static void RunEasyCurve()
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        foreach (var d in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        foreach (var skill in new[] { FirstMatchEasyBot.Skill.New, FirstMatchEasyBot.Skill.Average, FirstMatchEasyBot.Skill.Good })
            Debug.Log("AI390_MATRIX " + EasyCurveRow(d, skill, FirstMatchEasyBot.Offsets.Select(o => FirstMatchEasyBot.Play(d, skill, o)).ToList()));
        var keys = new StringBuilder(); var w = System.Diagnostics.Stopwatch.StartNew(); VerifyEasyCurve(keys);
        Debug.Log("AI390_EASY_CURVE_SUCCEEDED" + keys + " fixture_ms=" + w.ElapsedMilliseconds + " total_ms=" + timer.ElapsedMilliseconds);
    }

    static void VerifyEasyCurve(StringBuilder keys)
    {
        var fresh = FirstMatchEasyBot.Offsets.Select(o => FirstMatchEasyBot.Play(MatchSetup.Easy, FirstMatchEasyBot.Skill.New, o, FirstMatchEasyBot.SurviveTicks)).ToList();
        var average = FirstMatchEasyBot.Offsets.Take(3).Select(o => FirstMatchEasyBot.Play(MatchSetup.Easy, FirstMatchEasyBot.Skill.Average, o)).ToList();
        Debug.Log("AI390_EASY_NEW " + EasyCurveRow(MatchSetup.Easy, FirstMatchEasyBot.Skill.New, fresh));
        Debug.Log("AI390_EASY_AVERAGE " + EasyCurveRow(MatchSetup.Easy, FirstMatchEasyBot.Skill.Average, average));
        True(fresh.All(r => r.Waves >= 1) && average.All(r => r.Waves >= 1), "AI-390: the Easy computer still attacks in every run");
        True(fresh.Count(r => r.Outcome != "Defeat") >= 4, "AI-390: a new player is still standing at 8 minutes on Easy in most runs (" + fresh.Count(r => r.Outcome != "Defeat") + " of 5)");
        True(average.Count(r => r.Outcome == "Victory") == 3, "AI-390: an average player wins Easy (" + average.Count(r => r.Outcome == "Victory") + " of 3)");
        keys.Append(" easy_curve=1");
    }
}
