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
        // AI-239: test-only extra units at tick 0 (rows `spawn <seat> <Role> <x> <y>` between the header and the first cmd); the oracle runner adds the same units (ids from nextId).
        public struct Spawn { public int Seat, Role, X, Y; }
        public readonly List<Spawn> Spawns = new List<Spawn>();
        // AI-454: test-only rows `defend <tick> <unit> <homeX> <homeY>`: before that step the unit holds a Defend that has just run out, with that home (First Land only).
        public struct Defend { public int Tick, Id, HomeX, HomeY; }
        public readonly List<Defend> Defends = new List<Defend>();
        public int Ticks, Every = 100;
        public bool NoComputer;
        // AI-237: the setup and settings rows (MatchSetup / MatchSettings of the oracle). "-" in the file means the empty string.
        public string PlayerRace = "human", OpponentRace = "", Difficulty = "normal", Map = "first-land";
        public int PopulationCap = 500; public int[] Starting = { 180, 110, 60 }, Stock = { 0, 0, 0 }, Workers = { 0, 0, 0 }; public bool Progression;
        public string Ruleset;
        public int[] Heroes; // AI-459: `heroes <seat0>,<seat1>` row, as RuntimeConfig.WorldHeroes
        public int[] Loadout0, Loadout1; // AI-301c: `loadout <seat> <hero> <skills> <ranks>` rows, as RuntimeConfig.WorldLoadout0/1
        public bool StandardKit; // AI-301i: `kit standard` row, as RuntimeConfig.WorldStandardKit
        int at;

        public static SimScript Parse(string text)
        {
            var ic = CultureInfo.InvariantCulture; var rows = text.Replace("\r", "").Split('\n');
            if (rows.Length < 5 || rows[0] != "AIREPLAY 1") throw new FormatException("bad header");
            var s = new SimScript { NoComputer = rows[1].EndsWith(" nocomputer") };
            s.Ticks = int.Parse(rows[3].Substring(6), ic); s.Every = int.Parse(rows[4].Substring(6), ic);
            var setup = rows[1].Split(' '); var settings = rows[2].Split(' ');
            if (setup.Length >= 4) { s.PlayerRace = Undash(setup[1]); s.OpponentRace = Undash(setup[2]); s.Difficulty = Undash(setup[3]); }
            if (settings.Length == 7 || settings.Length == 8)
            {
                s.Map = Undash(settings[1]); s.PopulationCap = int.Parse(settings[2], ic); s.Starting = Triple(settings[3]); s.Stock = Triple(settings[4]); s.Workers = Triple(settings[5]); s.Progression = settings[6] == "1";
                if (settings.Length == 8) s.Ruleset = settings[7];
            }
            int last = 0;
            for (int i = 5; i < rows.Length; i++)
            {
                if (rows[i].Length == 0) continue;
                if (rows[i].StartsWith("heroes ")) // AI-459
                {
                    var hp = rows[i].Split(' '); var v = hp.Length == 2 ? hp[1].Split(',') : null;
                    if (v == null || v.Length != 2 || s.Rows.Count > 0) throw new FormatException("bad heroes line " + (i + 1));
                    s.Heroes = new[] { int.Parse(v[0], ic), int.Parse(v[1], ic) }; continue;
                }
                if (rows[i] == "kit standard") { if (s.Rows.Count > 0) throw new FormatException("bad kit line " + (i + 1)); s.StandardKit = true; continue; } // AI-301i
                if (rows[i].StartsWith("loadout ")) // AI-301c
                {
                    var lp = rows[i].Split(' ');
                    if (lp.Length != 5 || s.Rows.Count > 0 || lp[1] != "0" && lp[1] != "1") throw new FormatException("bad loadout line " + (i + 1));
                    var skills = lp[3].Split(','); var ranks = lp[4].Split(',');
                    if (skills.Length != 4 || ranks.Length != 4) throw new FormatException("bad loadout line " + (i + 1));
                    var kit = new int[11]; kit[0] = int.Parse(lp[2], ic);
                    for (int k = 0; k < 4; k++) { kit[1 + k] = int.Parse(skills[k], ic); kit[5 + k] = int.Parse(ranks[k], ic); }
                    if (lp[1] == "0") s.Loadout0 = kit; else s.Loadout1 = kit;
                    continue;
                }
                if (rows[i].StartsWith("defend ")) // AI-454
                {
                    var dp = rows[i].Split(' ');
                    if (dp.Length != 5) throw new FormatException("bad defend line " + (i + 1));
                    s.Defends.Add(new Defend { Tick = int.Parse(dp[1], ic), Id = int.Parse(dp[2], ic), HomeX = int.Parse(dp[3], ic), HomeY = int.Parse(dp[4], ic) }); continue;
                }
                if (rows[i].StartsWith("spawn ")) // AI-239
                {
                    var sp = rows[i].Split(' '); int role = Array.IndexOf(WorldSim.RoleNames, sp[2]);
                    if (sp.Length != 5 || role < 0 || s.Rows.Count > 0) throw new FormatException("bad spawn line " + (i + 1));
                    s.Spawns.Add(new Spawn { Seat = int.Parse(sp[1], ic), Role = role, X = int.Parse(sp[3], ic), Y = int.Parse(sp[4], ic) }); continue;
                }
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

        static string Undash(string v) => v == "-" ? "" : v;
        static int[] Triple(string v) { var p = v.Split(','); var r = new int[3]; for (int i = 0; i < 3; i++) r[i] = int.Parse(p[i], CultureInfo.InvariantCulture); return r; }
    }
}
