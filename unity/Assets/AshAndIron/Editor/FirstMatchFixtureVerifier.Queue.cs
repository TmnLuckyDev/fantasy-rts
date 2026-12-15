using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-223 (Q-P4): command_queue. The Runtime's order path (FirstMatchCommandQueue + FirstMatchOrders + FirstMatchPlacement.QueueSiteVia) drives a scripted
// 420-tick match: orders are submitted between ticks, drained at the start of the next tick, recorded; the recorded file replays through MatchReplayer
// to the same hash at every checkpoint. A mid-tick flush (what Save does) loses and doubles nothing. No order is left in the queue.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyCommandQueue(System.Text.StringBuilder keys)
    {
        const int ticks = 420, every = 20;
        var setup = new MatchSetup { playerRace = FirstMatchRaces.Elf, opponentRace = FirstMatchRaces.Undead, difficulty = MatchSetup.Normal };
        var set = FirstMatchSettings.SkirmishDefaults(); var s = FirstMatchSimulation.NewMatch(setup, set);
        var q = new FirstMatchCommandQueue { Recorder = new MatchRecorder(setup, set, every) };
        var live = new List<string>(); var notes = new List<string>(); var sites = new List<int>(); int callbacks = 0, flushed = 0, nested = 0;
        for (int t = 0; t < ticks; t++)
        {
            var hall = FirstMatchScout.Hall(s, 0);
            var workers = s.units.FindAll(u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u)); workers.Sort((a, b) => a.id.CompareTo(b.id));
            var army = s.units.FindAll(u => u.team == 0 && u.hp > 0 && !FirstMatchSimulation.IsWorker(u) && !FirstMatchSimulation.IsHeadquarters(u));
            if (hall != null && workers.Count >= 3 && army.Count >= 2)
            {
                string race = FirstMatchRaces.RaceOf(s, 0); int hx = hall.x, hy = hall.y; var armyIds = army.ConvertAll(u => u.id).ToArray();
                if (t == 1) foreach (var w in workers.GetRange(0, 3)) q.SubmitBatch(FirstMatchOrders.Plan("Gather", new[] { w.id }, workers.IndexOf(w), 1, 0), rs => callbacks++);
                else if (t == 3) q.SubmitBatch(FirstMatchOrders.Plan("Move", armyIds, hx + 6, hy, 0), rs => callbacks++);
                else if (t == 10)
                {
                    string bk = FirstMatchRaces.Kind(race, Role.Barracks), fk = FirstMatchRaces.Kind(race, Role.Farm); var cells = new List<int[]>();
                    for (int r = 3; r <= 9 && cells.Count < 2; r++) for (int dx = -r; dx <= r && cells.Count < 2; dx++) for (int dy = -r; dy <= r && cells.Count < 2; dy++)
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && FirstMatchSimulation.PlacementError(s, bk, hx + dx, hy + dy) == "" && (cells.Count == 0 || Math.Abs(cells[0][0] - hx - dx) + Math.Abs(cells[0][1] - hy - dy) >= 4)) cells.Add(new[] { hx + dx, hy + dy });
                    True(cells.Count == 2, "command_queue: two legal cells beside the hall");
                    FirstMatchPlacement.QueueSiteVia(q, s, workers[1].id, bk, cells[0][0], cells[0][1], sites, (text, reason) => { callbacks++; notes.Add("1:" + text + "/" + reason); });
                    FirstMatchPlacement.QueueSiteVia(q, s, workers[1].id, fk, cells[1][0], cells[1][1], sites, (text, reason) => { callbacks++; notes.Add("2:" + text + "/" + reason + " sites=" + sites.Count); if (sites.Count > 1) nested++; });
                }
                else if (t == 20) q.SubmitBatch(FirstMatchOrders.Plan("Attack", armyIds, hx + 8, hy, 0), rs => callbacks++);
                else if (t == 90) { q.SubmitBatch(FirstMatchOrders.Plan("Move", armyIds, hx + 2, hy + 2, 0), rs => callbacks++); q.Submit(FirstMatchOrders.Of(MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, FirstMatchRaces.Kind(race, Role.Worker)), (a, b) => callbacks++); flushed += q.Drain(s); } // Save: the queue drains first
                else if (t != 3 && t != 10 && t != 12 && t != 1) foreach (var c in Ai216Script(s, t, 0)) q.Submit(c, (a, b) => callbacks++);
            }
            int applied = q.Drain(s); True(q.Pending == 0 && !q.Draining, "command_queue: the drain leaves the queue empty at tick " + t);
            FirstMatchSimulation.Step(s);
            if ((t + 1) % every == 0) live.Add((t + 1) + ":" + MatchHash.Compute(s).ToString("x16"));
        }
        live.Add("final:" + s.tick + ":" + MatchHash.Compute(s).ToString("x16"));
        string text = q.Recorder.ToText(ticks);
        var replay = new List<string>(); string err = MatchReplayer.Run(text, replay, out int acc, out int rej);
        Equal("", err, "command_queue: the recorded session parses");
        Equal(string.Join("\n", live), string.Join("\n", replay), "command_queue: the queue's per-tick hashes equal the same commands through MatchReplayer");
        Equal(q.Submitted, q.Applied, "command_queue: nothing submitted is lost");
        Equal(q.Recorder.Count, q.Applied, "command_queue: every applied command is recorded once (none doubled)");
        Equal(acc + rej, q.Applied, "command_queue: the replayer applies exactly the recorded commands");
        True(acc >= 8 && callbacks >= 8 && flushed == 2 && nested >= 1, "command_queue: the script has accepted orders (notes " + string.Join("|", notes) + " acc " + acc + ", callbacks " + callbacks + ", flushed " + flushed + ", nested " + nested + ")");
        True(text.Contains(" QueueBuild ") && text.Contains(" IssueGroup ") && text.Contains(" Issue "), "command_queue: the nested QueueBuild, the group Move and the single orders are in the log");
        foreach (var row in text.Split('\n')) if (row.StartsWith("cmd ")) { True(row.Split(' ')[2] == "0", "command_queue: every command carries the local seat: " + row); break; }
        q.LocalSeat = 1; q.Submit(FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { 1 }, 0, 0, 0, "Stop")); q.Clear(); Equal(0, q.Pending, "command_queue: Clear drops pending orders (new match or load)");
        ulong chain = 14695981039346656037UL; foreach (var l in replay) foreach (char ch in l) { chain ^= ch; chain *= 1099511628211UL; }
        Debug.Log("AI223_QUEUE commands=" + q.Applied + " accepted=" + acc + " rejected=" + rej + " callbacks=" + callbacks + " flushed=" + flushed + " hashes=" + replay.Count + " chain=" + chain.ToString("x16") + " final=" + replay[replay.Count - 1]);
        keys.Append(" command_queue=1");
    }
}
