using System;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-217 (Q-P2) state_hash: MatchHash.Compute is stable. Two runs of one script hash alike at every checkpoint, one hp changes the hash,
// a state loaded from a save hashes like the one saved, and the hash does not read presentation fields. Prints AI217_QHASH lines.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyStateHash(System.Text.StringBuilder keys)
    {
        var scenarios = new (string name, MatchSetup setup, int ticks)[]
        {
            ("first-land-human-normal", Diff(MatchSetup.Normal), 3000),
            ("first-land-orc-hard", Diff(MatchSetup.Hard, true), 3000),
            ("first-land-human-easy-late", Diff(MatchSetup.Easy), 6000),
        };
        foreach (var (name, setup, ticks) in scenarios)
        {
            string a = QHashRun(setup, ticks), b = QHashRun(setup, ticks);
            Equal(a, b, "state_hash: " + name + " is equal across two runs");
            Debug.Log("AI217_QHASH " + name + " " + a);
        }
        var s = FirstMatchSimulation.NewMatch(Diff(MatchSetup.Normal));
        for (int i = 0; i < 1500; i++) FirstMatchSimulation.Step(s);
        ulong before = MatchHash.Compute(s);
        True(before != 0, "state_hash: nonzero");
        True(s.units.Count > 0, "state_hash: scenario has units");
        var u = s.units[0]; int hp = u.hp; u.hp = hp + 1;
        True(MatchHash.Compute(s) != before, "state_hash: one hp changes the hash");
        u.hp = hp; Equal(before, MatchHash.Compute(s), "state_hash: restoring the hp restores the hash");
        u.selected = !u.selected; u.walking = !u.walking; u.harvestSite = 77; u.retaliationTarget = 5;
        Equal(before, MatchHash.Compute(s), "state_hash: presentation fields are not hashed");
        u.selected = !u.selected; u.walking = !u.walking; u.harvestSite = 0; u.retaliationTarget = 0;
        string dir = Path.Combine(Path.GetTempPath(), "ai217-hash-" + Guid.NewGuid().ToString("N")), path = Path.Combine(dir, "match.json");
        try
        {
            MatchSaveStore.Save(path, s);
            True(MatchSaveStore.TryLoad(path, out var loaded, out _), "state_hash: save loads");
            Equal(before, MatchHash.Compute(loaded), "state_hash: a loaded save hashes like the saved state");
            Debug.Log("AI217_QHASH save-roundtrip " + before.ToString("x16") + " " + MatchHash.Compute(loaded).ToString("x16"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        keys.Append(" state_hash=1");
    }

    static string QHashRun(MatchSetup setup, int ticks)
    {
        var s = FirstMatchSimulation.NewMatch(setup); string trace = "";
        for (int i = 1; i <= ticks; i++) { FirstMatchSimulation.Step(s); if (i % 1000 == 0) trace += MatchHash.Compute(s).ToString("x16") + "@" + i + " "; }
        return trace.TrimEnd();
    }
}
