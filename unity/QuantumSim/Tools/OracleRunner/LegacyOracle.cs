// AI-224 (Q-2): the oracle side of the parity run.
// Usage: OracleRunner <script.txt> <extras.txt> <out.txt>
// Runs the AI-221 replay script on FirstMatchSimulation exactly like MatchReplayer.Run (same parse, same command application tick, same Step) with one
// difference: the computer think is a no-op, because the Quantum slice has no computer player. Writes a summary block every `every` ticks.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static class LegacyOracle
{
    public static int Run(string[] args)
    {
        if (args.Length < 3) { Console.Error.WriteLine("usage: OracleRunner <script> <extras> <out>"); return 2; }
        var ic = CultureInfo.InvariantCulture; var rows = File.ReadAllText(args[0]).Replace("\r", "").Split('\n');
        var su = rows[1].Split(' '); var st = rows[2].Split(' ');
        int ticks = int.Parse(rows[3].Substring(6), ic), every = int.Parse(rows[4].Substring(6), ic);
        var setup = new MatchSetup { playerRace = Undash(su[1]), opponentRace = Undash(su[2]), difficulty = Undash(su[3]) };
        var set = FirstMatchSettings.Defaults(); set.map = Undash(st[1]); set.populationCap = int.Parse(st[2], ic);
        set.starting = Ints(st[3]); set.stock = Ints(st[4]); set.workers = Ints(st[5]); set.progression = st[6] == "1";
        var cmds = new List<MatchCommand>();
        for (int i = 5; i < rows.Length; i++)
        {
            if (rows[i].Length == 0) continue;
            var f = rows[i].Split(new[] { ' ' }, 11); var c = new MatchCommand();
            c.tick = int.Parse(f[1], ic); c.seat = int.Parse(f[2], ic); c.kind = (MatchCommandKind)Enum.Parse(typeof(MatchCommandKind), f[3]);
            c.ids = f[4] == "-" ? new int[0] : Ints(f[4]); c.x = int.Parse(f[5], ic); c.y = int.Parse(f[6], ic); c.x2 = int.Parse(f[7], ic); c.y2 = int.Parse(f[8], ic); c.target = int.Parse(f[9], ic);
            c.extra = f.Length > 10 ? f[10] : ""; cmds.Add(c);
        }
        var s = FirstMatchSimulation.NewMatch(setup, set);
        // Extras (the 30-unit scale): the same file the Quantum side reads. "spawn <team> <Worker|Blade> <x> <y>", ids from nextId.
        foreach (var line in File.ReadAllLines(args[1]))
        {
            var f = line.Split(' '); if (f.Length != 5 || f[0] != "spawn") continue;
            int team = int.Parse(f[1], ic); var role = (Role)Enum.Parse(typeof(Role), f[2]);
            var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role);
            FirstMatchSimulation.Add(s, s.nextId++, team, kind, int.Parse(f[3], ic), int.Parse(f[4], ic), FirstMatchRaces.SpawnHp(kind));
        }
        var o = new StringBuilder(); int at = 0, accepted = 0, rejected = 0;
        o.Append(Summary(s, accepted, rejected));
        for (int t = 0; t < ticks; t++)
        {
            while (at < cmds.Count && cmds[at].tick == t) { var n = FirstMatchCommands.Apply(s, cmds[at]); if (n.Length == 0) accepted++; else rejected++; o.Append("# cmd t=" + t + " " + cmds[at].kind + " " + (cmds[at].ids.Length > 0 ? cmds[at].ids[0] : 0) + " " + cmds[at].extra + " -> " + (n.Length == 0 ? "ok" : "rejected") + "\n"); at++; }
            FirstMatchSimulation.Step(s, think: _ => { });
            if ((t + 1) % every == 0 || t + 1 == ticks) o.Append(Summary(s, accepted, rejected));
        }
        File.WriteAllText(args[2], o.ToString(), new UTF8Encoding(false));
        Console.WriteLine("ORACLE_DONE ticks=" + ticks + " accepted=" + accepted + " rejected=" + rejected + " bytes=" + o.Length);
        return 0;
    }

    // One block per checkpoint; the same text shape as the Quantum side (SliceSummary.Format).
    static string Summary(MatchState s, int accepted, int rejected)
    {
        var b = new StringBuilder(); b.Append("SUMMARY tick=" + s.tick + " accepted=" + accepted + " rejected=" + rejected + "\n");
        for (int team = 0; team < 2; team++)
        {
            int units = s.units.Count(u => u.team == team && u.hp > 0), blds = s.buildings.Count(x => x.team == team && x.hp > 0), ready = s.buildings.Count(x => x.team == team && x.hp > 0 && x.order == "Ready");
            b.Append("team" + team + " units=" + units + " buildings=" + blds + " ready=" + ready + " gold=" + s.bank[team * 3] + " wood=" + s.bank[team * 3 + 1] + " stone=" + s.bank[team * 3 + 2] + "\n");
        }
        foreach (var u in s.units.Where(u => u.hp > 0).OrderBy(u => u.id)) b.Append("U " + u.id + " t" + u.team + " " + FirstMatchRaces.RoleOf(u.kind) + " hp=" + u.hp + " at=" + u.x + "," + u.y + " order=" + u.order + " cargo=" + u.cargo + "\n");
        foreach (var x in s.buildings.Where(x => x.hp > 0).OrderBy(x => x.id)) b.Append("B " + x.id + " t" + x.team + " " + FirstMatchRaces.RoleOf(x.kind) + " hp=" + x.hp + " at=" + x.x + "," + x.y + " state=" + x.order + " work=" + x.work + "\n");
        return b.ToString();
    }

    static string Undash(string v) => v == "-" ? "" : v;
    static int[] Ints(string v) => v.Split(',').Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToArray();
}
