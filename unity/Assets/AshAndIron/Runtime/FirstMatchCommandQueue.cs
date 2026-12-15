using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-223 (Q-P4): the single-writer order queue. Every player order the HUD gives is a MatchCommand pushed here; Drain applies them in
    // push order through FirstMatchCommands.Apply at the start of the next tick (before Step), stamped with the issuing seat (LocalSeat) and
    // the tick, and logs each one to the optional MatchRecorder. The UI feedback (notice, marker, toast) runs in the callback with what Apply
    // returned. A callback may submit a follow-up command: it is applied in the same drain, before the Step. Nothing here is serialized:
    // Save drains first, so a queued order is never lost; a new match or a load clears the queue (the orders belonged to the old state).
    public struct CommandResult
    {
        public string text, reason;      // Apply's notice ("" = accepted) and the rule's stable code
        public int gold, wood, stone;    // the bank just before this command (a refund is the difference)
        public int buildings;            // the building count just before this command (a wall line's segments are the difference)
    }

    public sealed class FirstMatchCommandQueue
    {
        struct Item { public MatchCommand[] cmds; public Action<CommandResult[]> done; }
        readonly Queue<Item> items = new Queue<Item>();
        public int LocalSeat = FirstMatchRaces.PlayerTeam;
        public MatchRecorder Recorder;
        public bool Draining { get; private set; }
        public int Pending => items.Count;
        public int Submitted { get; private set; }
        public int Applied { get; private set; }

        public void Submit(MatchCommand c, Action<string, string> done = null)
        {
            SubmitBatch(new[] { c }, done == null ? (Action<CommandResult[]>)null : r => done(r[0].text, r[0].reason));
        }

        public void SubmitBatch(MatchCommand[] cmds, Action<CommandResult[]> done = null)
        {
            if (cmds == null || cmds.Length == 0) return;
            var copy = new MatchCommand[cmds.Length];
            for (int i = 0; i < cmds.Length; i++) { copy[i] = cmds[i]; copy[i].seat = LocalSeat; copy[i].ids = cmds[i].ids == null ? new int[0] : (int[])cmds[i].ids.Clone(); }
            items.Enqueue(new Item { cmds = copy, done = done }); Submitted += copy.Length;
        }

        public void Clear() { items.Clear(); }

        // Applies everything queued (and what the callbacks add) at the state's current tick; returns the number of commands applied.
        public int Drain(MatchState s)
        {
            if (Draining || s == null) return 0;
            Draining = true; int n = 0;
            try
            {
                while (items.Count > 0)
                {
                    var it = items.Dequeue(); var rs = new CommandResult[it.cmds.Length];
                    for (int i = 0; i < it.cmds.Length; i++)
                    {
                        var c = it.cmds[i]; c.tick = s.tick;
                        rs[i].gold = s.bank[0]; rs[i].wood = s.bank[1]; rs[i].stone = s.bank[2]; rs[i].buildings = s.buildings.Count;
                        rs[i].text = FirstMatchCommands.Apply(s, c, out rs[i].reason);
                        Recorder?.Record(c); n++; Applied++;
                    }
                    it.done?.Invoke(rs);
                }
            }
            finally { Draining = false; }
            return n;
        }
    }

    // The command each HUD intent becomes. One factory per rule entry point so the Runtime and the fixture build the same data.
    public static class FirstMatchOrders
    {
        public static MatchCommand Of(MatchCommandKind kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0) =>
            new MatchCommand(0, 0, kind, ids, x, y, target, extra, x2, y2);

        // Button to Simulation (FirstMatchCommandCard.Execute's rule): two or more ids use one IssueGroup, except Attack and Stop, which go to each unit.
        public static MatchCommand[] Plan(string order, int[] ids, int x, int y, int target)
        {
            if (ids == null || ids.Length == 0) return new MatchCommand[0];
            if (ids.Length > 1 && order != "Attack" && order != "Stop") return new[] { Of(MatchCommandKind.IssueGroup, ids, x, y, target, order) };
            var list = new MatchCommand[ids.Length];
            for (int i = 0; i < ids.Length; i++) list[i] = Of(MatchCommandKind.Issue, new[] { ids[i] }, x, y, target, order);
            return list;
        }
    }
}
