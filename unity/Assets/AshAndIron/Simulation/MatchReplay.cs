using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AshAndIron.Game.Rules
{
    // AI-221 (Q-P3): the lockstep-readiness proof. A recording is a small text file (LF, invariant culture, no seed): the setup, the settings
    // NewMatch reads, the tick count, the hash interval and the (tick, MatchCommand) list. The replayer starts that match, applies the commands
    // of tick N at the START of tick N (before the Step that leaves tick N) and prints MatchHash after every `every` ticks. No computer think.
    //   AIREPLAY 1
    //   setup <playerRace|-> <opponentRace|-> <difficulty|-> [nocomputer]   (AI-222: seat 1 is a second human; absent = the computer seat, as before)
    //   settings <map> <populationCap> <gold,wood,stone> <stock a,b,c> <workers a,b,c> <progression 0|1>
    //   ticks <n>
    //   every <n>
    //   cmd <tick> <seat> <kind> <ids comma|-> <x> <y> <x2> <y2> <target> <extra: rest of the line, may hold spaces or be empty>
    public sealed class MatchRecorder
    {
        readonly MatchSetup setup; readonly MatchSettings settings; readonly int every; readonly List<MatchCommand> list = new List<MatchCommand>();
        public MatchRecorder(MatchSetup setup, MatchSettings settings, int every = 100) { this.setup = setup ?? new MatchSetup(); this.settings = FirstMatchSettings.ResolveForStart(settings); this.every = every < 1 ? 100 : every; }
        public const int CommandLimit = 16384;
        public int Count => list.Count;
        int? truncatedAt;

        public void Record(MatchCommand c)
        {
            if (truncatedAt.HasValue) return;
            if (list.Count < CommandLimit) { list.Add(c); return; }

            // Keep a replayable prefix. The replay applies all commands of a tick together.
            truncatedAt = c.tick;
            list.RemoveAll(command => command.tick == c.tick);
        }

        public string ToText(int ticks)
        {
            var b = new StringBuilder(); var ic = CultureInfo.InvariantCulture;
            if (truncatedAt.HasValue) ticks = Math.Min(ticks, truncatedAt.Value);
            b.Append("AIREPLAY 1\n");
            b.Append("setup ").Append(Dash(setup.playerRace)).Append(' ').Append(Dash(setup.opponentRace)).Append(' ').Append(Dash(setup.difficulty)).Append(setup.computerSeat1 ? "" : " nocomputer").Append('\n');
            b.Append("settings ").Append(Dash(settings.map)).Append(' ').Append(settings.populationCap.ToString(ic)).Append(' ').Append(Join(settings.starting)).Append(' ')
                .Append(Join(settings.stock)).Append(' ').Append(Join(settings.workers)).Append(' ').Append(settings.progression ? '1' : '0').Append('\n');
            b.Append("ticks ").Append(ticks.ToString(ic)).Append('\n').Append("every ").Append(every.ToString(ic)).Append('\n');
            if (settings.heroes.Length == 2) b.Append("heroes ").Append(Join(settings.heroes)).Append('\n'); // AI-459: absent = no starting hero
            Loadout(b, 0, setup.loadout0); Loadout(b, 1, setup.loadout1);
            if (setup.standardKit) b.Append("kit standard\n"); // AI-301i: absent = no Standard kit, so earlier recordings are unchanged
            foreach (var c in list)
            {
                b.Append("cmd ").Append(c.tick.ToString(ic)).Append(' ').Append(c.seat.ToString(ic)).Append(' ').Append(c.kind).Append(' ').Append(c.ids == null || c.ids.Length == 0 ? "-" : Join(c.ids)).Append(' ')
                    .Append(c.x.ToString(ic)).Append(' ').Append(c.y.ToString(ic)).Append(' ').Append(c.x2.ToString(ic)).Append(' ').Append(c.y2.ToString(ic)).Append(' ').Append(c.target.ToString(ic)).Append(' ').Append(c.extra ?? "").Append('\n');
            }
            return b.ToString();
        }

        // AI-301c: `loadout <seat> <hero> <skills> <ranks>`, after the head lines; absent = none, so earlier recordings are unchanged.
        static void Loadout(StringBuilder b, int seat, HeroLoadout l) { if (l != null) b.Append("loadout ").Append(seat).Append(' ').Append(l.Hero.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(Join(l.Skills)).Append(' ').Append(Join(l.Ranks)).Append('\n'); }

        static string Dash(string v) => string.IsNullOrEmpty(v) ? "-" : v;
        static string Join(int[] v) { var b = new StringBuilder(); for (int i = 0; v != null && i < v.Length; i++) { if (i > 0) b.Append(','); b.Append(v[i].ToString(CultureInfo.InvariantCulture)); } return b.ToString(); }
    }

    public static class MatchReplayer
    {
        // Returns "" and fills `lines` ("<tick>:<16 hex>" every N ticks, then "final:<tick>:<16 hex>") or returns the parse error. `accepted` counts commands the rules accepted.
        public static string Run(string text, List<string> lines, out int accepted, out int rejected)
        {
            accepted = 0; rejected = 0; lines.Clear();
            if (text == null) return "no text";
            var rows = text.Replace("\r", "").Split('\n'); var ic = CultureInfo.InvariantCulture;
            if (rows.Length < 5 || rows[0] != "AIREPLAY 1") return "bad header";
            var su = rows[1].Split(' '); var st = rows[2].Split(' ');
            if ((su.Length != 4 && !(su.Length == 5 && su[4] == "nocomputer")) || su[0] != "setup" || st.Length != 7 || st[0] != "settings" || !rows[3].StartsWith("ticks ") || !rows[4].StartsWith("every ")) return "bad head lines";
            if (!int.TryParse(rows[3].Substring(6), NumberStyles.Integer, ic, out int ticks) || !int.TryParse(rows[4].Substring(6), NumberStyles.Integer, ic, out int every) || every < 1 || ticks < 0) return "bad counts";
            var setup = new MatchSetup { playerRace = Undash(su[1]), opponentRace = Undash(su[2]), difficulty = Undash(su[3]), computerSeat1 = su.Length == 4 };
            var set = FirstMatchSettings.Defaults(); set.map = Undash(st[1]);
            if (!int.TryParse(st[2], NumberStyles.Integer, ic, out set.populationCap)) return "bad cap";
            set.starting = Ints(st[3]); set.stock = Ints(st[4]); set.workers = Ints(st[5]); set.progression = st[6] == "1";
            var cmds = new List<MatchCommand>(); int last = 0;
            for (int i = 5; i < rows.Length; i++)
            {
                if (rows[i].Length == 0) continue;
                if (rows[i].StartsWith("heroes ")) // AI-459: `heroes <seat0>,<seat1>`
                {
                    var p = rows[i].Split(' '); var h = p.Length == 2 ? Ints(p[1]) : null;
                    if (h == null || h.Length != 2 || cmds.Count > 0) return "bad heroes line " + (i + 1);
                    set.heroes = h; continue;
                }
                if (rows[i] == "kit standard") { if (cmds.Count > 0) return "bad kit line " + (i + 1); setup.standardKit = true; continue; } // AI-301i
                if (rows[i].StartsWith("loadout ")) // AI-301c
                {
                    var p = rows[i].Split(' ');
                    if (p.Length != 5 || cmds.Count > 0 || p[1] != "0" && p[1] != "1" || !int.TryParse(p[2], NumberStyles.Integer, ic, out int hero)) return "bad loadout line " + (i + 1);
                    var l = new HeroLoadout(hero, Ints(p[3]), Ints(p[4]));
                    if (p[1] == "0") setup.loadout0 = l; else setup.loadout1 = l;
                    continue;
                }
                var f = rows[i].Split(new[] { ' ' }, 11);
                if (f.Length < 10 || f[0] != "cmd") return "bad command line " + (i + 1);
                var c = new MatchCommand();
                if (!int.TryParse(f[1], NumberStyles.Integer, ic, out c.tick) || !int.TryParse(f[2], NumberStyles.Integer, ic, out c.seat) || !Enum.TryParse(f[3], out c.kind)
                    || !int.TryParse(f[5], NumberStyles.Integer, ic, out c.x) || !int.TryParse(f[6], NumberStyles.Integer, ic, out c.y) || !int.TryParse(f[7], NumberStyles.Integer, ic, out c.x2)
                    || !int.TryParse(f[8], NumberStyles.Integer, ic, out c.y2) || !int.TryParse(f[9], NumberStyles.Integer, ic, out c.target)) return "bad command fields " + (i + 1);
                c.ids = f[4] == "-" ? new int[0] : Ints(f[4]); c.extra = f.Length > 10 ? f[10] : "";
                if (c.tick < last) return "commands out of order at line " + (i + 1);
                last = c.tick; cmds.Add(c);
            }
            var s = FirstMatchSimulation.NewMatch(setup, set); int at = 0;
            for (int t = 0; t < ticks; t++)
            {
                while (at < cmds.Count && cmds[at].tick == t) { if (FirstMatchCommands.Apply(s, cmds[at]).Length == 0) accepted++; else rejected++; at++; }
                FirstMatchSimulation.Step(s);
                if ((t + 1) % every == 0) lines.Add((t + 1).ToString(ic) + ":" + MatchHash.Compute(s).ToString("x16"));
            }
            lines.Add("final:" + s.tick.ToString(ic) + ":" + MatchHash.Compute(s).ToString("x16"));
            return "";
        }

        static string Undash(string v) => v == "-" ? "" : v;
        static int[] Ints(string v) { var p = v.Split(','); var r = new int[p.Length]; for (int i = 0; i < p.Length; i++) int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out r[i]); return r; }
    }
}
