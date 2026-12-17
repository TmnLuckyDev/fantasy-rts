// AI-236: player for AI-221 replay scripts (AIREPLAY 1, see MatchReplay.cs) on the Quantum side. Parses the header and the cmd rows into SimOrders and hands
// the rows of one tick to a sink (a FrameEmulator AddCommand, a session AddCommand or SimCommands.Apply directly). Pure C#, no frame access.
//   cmd <tick> <seat> <kind> <ids comma|-> <x> <y> <x2> <y2> <target> <extra: rest of the line>
namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    public sealed class SimScript
    {
        public struct Row { public int Tick, Seat; public SimOrder Order; }

        public readonly List<Row> Rows = new List<Row>();
        public int Ticks, Every = 100;
        public bool NoComputer;
        int at;

        public static SimScript Parse(string text)
        {
            var ic = CultureInfo.InvariantCulture; var rows = text.Replace("\r", "").Split('\n');
            if (rows.Length < 5 || rows[0] != "AIREPLAY 1") throw new FormatException("bad header");
            var s = new SimScript { NoComputer = rows[1].EndsWith(" nocomputer") };
            s.Ticks = int.Parse(rows[3].Substring(6), ic); s.Every = int.Parse(rows[4].Substring(6), ic);
            int last = 0;
            for (int i = 5; i < rows.Length; i++)
            {
                if (rows[i].Length == 0) continue;
                var f = rows[i].Split(new[] { ' ' }, 11);
                if (f.Length < 10 || f[0] != "cmd") throw new FormatException("bad command line " + (i + 1));
                int kind = SimKind.Parse(f[3]); if (kind < 0) throw new FormatException("unknown kind " + f[3] + " line " + (i + 1));
                int tick = int.Parse(f[1], ic); if (tick < last) throw new FormatException("commands out of order at line " + (i + 1)); last = tick;
                int[] ids = Array.Empty<int>();
                if (f[4] != "-") { var p = f[4].Split(','); ids = new int[p.Length]; for (int k = 0; k < p.Length; k++) ids[k] = int.Parse(p[k], ic); }
                s.Rows.Add(new Row
                {
                    Tick = tick, Seat = int.Parse(f[2], ic),
                    Order = new SimOrder(kind, ids, int.Parse(f[5], ic), int.Parse(f[6], ic), int.Parse(f[9], ic), f.Length > 10 ? f[10] : "", int.Parse(f[7], ic), int.Parse(f[8], ic))
                });
            }
            return s;
        }

        // Feeds every row due at `tick` (in file order) to the sink; call once per tick with rising ticks.
        public int Feed(int tick, Action<int, SimOrder> sink)
        {
            int n = 0;
            while (at < Rows.Count && Rows[at].Tick <= tick) { sink(Rows[at].Seat, Rows[at].Order); at++; n++; }
            return n;
        }

        public void Rewind() { at = 0; }
    }
}
