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
        // AI-404: the computer's army per minute over 25 minutes (all three levels), and late attacks on Easy.
        foreach (var d in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        foreach (var skill in new[] { FirstMatchEasyBot.Skill.New, FirstMatchEasyBot.Skill.Average, FirstMatchEasyBot.Skill.Passive })
            foreach (var o in FirstMatchEasyBot.Offsets)
                Debug.Log("AI404_MATRIX " + EasyArmyRow(d, skill, o, FirstMatchEasyBot.Play(d, skill, o, 30000)));
        foreach (var at in new[] { 9600, 14400, 24000 })
            foreach (var o in FirstMatchEasyBot.Offsets)
                Debug.Log("AI404_LATE attack=" + at + " " + EasyArmyRow(MatchSetup.Easy, FirstMatchEasyBot.Skill.Passive, o, FirstMatchEasyBot.Play(MatchSetup.Easy, FirstMatchEasyBot.Skill.Passive, o, at + 12000, at)));
        var keys = new StringBuilder(); var w = System.Diagnostics.Stopwatch.StartNew(); VerifyEasyCurve(keys); VerifyEasyArmyCap(keys);
        Debug.Log("AI390_EASY_CURVE_SUCCEEDED" + keys + " fixture_ms=" + w.ElapsedMilliseconds + " total_ms=" + timer.ElapsedMilliseconds);
    }

    static string EasyArmyRow(string difficulty, FirstMatchEasyBot.Skill skill, int offset, FirstMatchEasyBot.Result r) =>
        "diff=" + difficulty + " skill=" + skill.ToString().ToLowerInvariant() + " off=" + offset + " outcome=" + r.Outcome + " end=" + r.EndTick + " waves=" + r.Waves +
        " enemy=" + string.Join(",", r.Fighters) + " own=" + string.Join(",", r.Own);

    // AI-404: the Easy computer does not stockpile. One match: the player builds up to 20 fighters, stays home for 20 minutes, then attacks and wins.
    // Over those 20 minutes the computer never has more than its home cap plus one wave alive.
    // The scripted match from all five start times; `first` is the one already played at offset 0. One after another: a map's route memos are not locked.
    static FirstMatchEasyBot.Result[] FiveStarts(FirstMatchEasyBot.Result first, string difficulty, FirstMatchEasyBot.Skill skill, int limit = FirstMatchEasyBot.LimitTicks, int attackAt = -1)
    {
        var rows = new FirstMatchEasyBot.Result[FirstMatchEasyBot.Offsets.Length]; rows[0] = first;
        for (int i = 1; i < rows.Length; i++) rows[i] = FirstMatchEasyBot.Play(difficulty, skill, FirstMatchEasyBot.Offsets[i], limit, attackAt);
        return rows;
    }

    static void VerifyEasyArmyCap(StringBuilder keys)
    {
        const int attack = 24000;
        var r = FirstMatchEasyBot.Play(MatchSetup.Easy, FirstMatchEasyBot.Skill.Passive, 0, attack + 12000, attack);
        Debug.Log("AI404_EASY_ARMY " + EasyArmyRow(MatchSetup.Easy, FirstMatchEasyBot.Skill.Passive, 0, r));
        int peak = r.Fighters.Take(attack / 1200).Max(), limit = FirstMatchComputer.Easy.HomeCap + FirstMatchComputer.Easy.WaveCap;
        True(peak <= limit, "AI-404: the Easy army stays within the home cap plus one wave over 20 minutes (peak " + peak + ", limit " + limit + ")");
        True(peak >= FirstMatchComputer.Easy.HomeCap && r.Waves >= 10, "AI-404: the Easy computer still fills its cap and keeps sending waves (peak " + peak + ", waves " + r.Waves + ")");
        // One start time says little: the same rules win at some offsets and hold at others (AI-497: 4 of 5 before, 3 of 5 after, the wins sooner).
        var late = FiveStarts(r, MatchSetup.Easy, FirstMatchEasyBot.Skill.Passive, attack + 12000, attack); string all = string.Join(" ", late.Select(x => x.Outcome + "@" + x.EndTick));
        True(late.Count(x => x.Outcome == "Victory") >= 3 && late.All(x => x.Outcome != "Defeat"), "AI-404: an attack at 20 minutes with a modest army wins Easy from most start times and never loses (" + all + ")");
        keys.Append(" easy_army_cap=1");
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
