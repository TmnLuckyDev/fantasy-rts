using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-221 (Q-P3) replay: a recorded scripted 3,000-tick two-seat match replays through MatchReplayer to the same hash at every checkpoint, twice;
// one command removed changes the hash from its tick on. The second-process half of the gate runs in MatchReplayBatch (two Unity launches).
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyReplay(System.Text.StringBuilder keys)
    {
        var r = MatchReplayBatch.Script();
        int Acc(string k) => r.accepted.TryGetValue(k, out int n) ? n : 0;
        True(Acc("Research") >= 1 && Acc("UpgradeHall") >= 2 && Acc("HeroCast") >= 1 && Acc("Train") >= 8, "replay: the script has accepted research, hall upgrades, a hero cast and training (" + MatchReplayBatch.Summary(r) + ")");
        True(Acc("0:board") == 1 && Acc("0:unload") == 1, "replay: seat 0 boards and unloads a ferry (" + MatchReplayBatch.Summary(r) + ")");
        True(Acc("0:hero") == 1 && Acc("1:cast") == 1 && Acc("0:r1") == 1 && Acc("1:r1") == 1, "replay: both seats research and cast, seat 0 trains a hero");
        True(r.lateIndex >= 0 && r.live.Count == 31, "replay: 30 checkpoints and a final line");
        var a = new List<string>(); string e = MatchReplayer.Run(r.text, a, out int acc, out int rej);
        Equal("", e, "replay: the file parses"); Equal(string.Join("\n", r.live), string.Join("\n", a), "replay: every hash@tick equals the live run");
        var b = new List<string>(); MatchReplayer.Run(r.text, b, out _, out _);
        Equal(string.Join("\n", a), string.Join("\n", b), "replay: a second replay is byte-identical");
        Equal(r.total - r.rejected, acc, "replay: the replayer accepts exactly what the live run accepted");
        var rows = new List<string>(r.text.Split('\n')); int line = 5 + r.lateIndex; True(rows[line].StartsWith("cmd " + r.lateTick + " "), "replay: tamper target " + rows[line]);
        rows.RemoveAt(line); var c = new List<string>(); Equal("", MatchReplayer.Run(string.Join("\n", rows), c, out _, out _), "replay: tampered file parses");
        int first = -1; for (int i = 0; i < a.Count; i++) if (a[i] != c[i]) { first = i; break; }
        True(first >= 0, "replay: the tampered command changes a hash");
        int expect = (r.lateTick / MatchReplayBatch.Every + 1) * MatchReplayBatch.Every; if (expect > MatchReplayBatch.Ticks) expect = MatchReplayBatch.Ticks;
        True(first >= 0 && first <= (expect / MatchReplayBatch.Every) - 1 && a[first].Split(':')[0] == c[first].Split(':')[0], "replay: hashes before tick " + r.lateTick + " are equal and the first difference is at the next checkpoint (index " + first + ")");
        True(first >= 0 && a[a.Count - 1] != c[c.Count - 1], "replay: the final hash differs too");
        ulong chain = 14695981039346656037UL; foreach (var l in a) foreach (char ch in l) { chain ^= ch; chain *= 1099511628211UL; }
        Debug.Log("AI221_REPLAY commands=" + r.total + " accepted=" + acc + " rejected=" + rej + " hashes=" + a.Count + " bytes=" + r.text.Length + " chain=" + chain.ToString("x16") + " final=" + a[a.Count - 1] + " tamper_tick=" + r.lateTick + " first_diff=" + a[first].Split(':')[0]);
        keys.Append(" replay=1");
    }
}
