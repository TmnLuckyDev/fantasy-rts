using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

static class Program
{
    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static int Run(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        string viewOut = null; // AI-249: --view=<file> also writes the IMatchView text of every tick (tick 0 and after each step) for the A/B gate
        bool stats = false;
        var rest = new List<string>();
        foreach (var a in args)
        {
            if (a.StartsWith("--view=", StringComparison.Ordinal)) viewOut = a.Substring(7);
            else if (a == "--stats") stats = true;
            else rest.Add(a);
        }
        args = rest.ToArray();
        try
        {
            // Keep the AI-224 slice invocation available until its Quantum producer migrates.
            if (args.Length == 3 && !args[2].StartsWith("--", StringComparison.Ordinal))
                return LegacyOracle.Run(args);
            if (args.Length < 2)
                throw new FormatException("Usage: OracleRunner <replay> <summary.jsonl> [--computer=script|on|off] [--stats]");
            string mode = args.Length == 2 ? "--computer=script" : args[2];
            if (args.Length > 3 || (mode != "--computer=script" && mode != "--computer=on" && mode != "--computer=off"))
                throw new FormatException("Expected --computer=script|on|off.");
            Play(File.ReadAllLines(args[0]), args[1], mode, viewOut, stats);
            return 0;
        }
        catch (Exception ex) when (ex is IOException || ex is FormatException || ex is ArgumentException || ex is OverflowException)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    static void Play(string[] rows, string output, string mode, string viewOut, bool stats)
    {
        if (rows.Length < 5 || rows[0] != "AIREPLAY 1") throw new FormatException("Expected AIREPLAY 1.");
        var setup = Fields(rows[1], "setup", 4, 5);
        var settings = Fields(rows[2], "settings", 7, 8);
        int ticks = Number(Fields(rows[3], "ticks", 2, 2)[1]);
        int every = Number(Fields(rows[4], "every", 2, 2)[1]);
        if (ticks < 0 || every < 1 || (setup.Length == 5 && setup[4] != "nocomputer")
            || (settings[6] != "0" && settings[6] != "1") || (settings.Length == 8 && (settings[7] != "pvp1v1" || settings[6] != "1")))
            throw new FormatException("Invalid replay counts, seat mode or progression flag.");

        var config = new MatchSetup
        {
            playerRace = Undash(setup[1]), opponentRace = Undash(setup[2]), difficulty = Undash(setup[3]),
            computerSeat1 = setup.Length == 4
        };
        // An override disables thinking without changing the replay's seat and fog rules.
        if (mode == "--computer=on" && !config.computerSeat1)
            throw new FormatException("This replay reserves seat 1 for a human.");
        bool computer = config.computerSeat1 && mode != "--computer=off";
        var rules = FirstMatchSettings.Defaults();
        rules.map = Undash(settings[1]);
        if (!string.IsNullOrEmpty(rules.map) && rules.map != FirstMatchSettings.FirstLand && FirstMatchMaps.Get(rules.map) == null)
            throw new FormatException(FirstMatchMaps.LastError);
        rules.populationCap = Number(settings[2]);
        rules.starting = Triple(settings[3]); rules.stock = Triple(settings[4]); rules.workers = Triple(settings[5]);
        rules.progression = settings[6] == "1";

        var commands = new List<MatchCommand>();
        var spawns = new List<string[]>(); // AI-239: `spawn <seat> <Role> <x> <y>` extra units at tick 0
        var defends = new List<int[]>(); // AI-454: `defend <tick> <unit> <homeX> <homeY>`, a Defend that has just run out (First Land only)
        int previous = 0;
        for (int i = 5; i < rows.Length; i++)
        {
            if (rows[i].Length == 0) continue;
            if (rows[i].StartsWith("heroes ")) // AI-459: `heroes <seat0>,<seat1>`, the starting heroes
            {
                var p = rows[i].Split(' '); if (p.Length != 2 || commands.Count > 0 || Ints(p[1]).Length != 2) throw new FormatException("Invalid heroes on line " + (i + 1));
                rules.heroes = Ints(p[1]); continue;
            }
            if (rows[i] == "kit standard") { if (commands.Count > 0) throw new FormatException("Invalid kit row on line " + (i + 1)); config.standardKit = true; continue; } // AI-301i
            if (rows[i].StartsWith("loadout ")) // AI-301c: `loadout <seat> <hero> <skills> <ranks>`
            {
                var p = rows[i].Split(' '); if (p.Length != 5 || commands.Count > 0 || p[1] != "0" && p[1] != "1") throw new FormatException("Invalid loadout on line " + (i + 1));
                var l = new HeroLoadout(Number(p[2]), Ints(p[3]), Ints(p[4]));
                if (p[1] == "0") config.loadout0 = l; else config.loadout1 = l;
                continue;
            }
            if (rows[i].StartsWith("defend ")) { var dp = rows[i].Split(' '); if (dp.Length != 5) throw new FormatException("Invalid defend on line " + (i + 1)); defends.Add(new[] { Number(dp[1]), Number(dp[2]), Number(dp[3]), Number(dp[4]) }); continue; }
            if (rows[i].StartsWith("spawn ")) { var sp = rows[i].Split(' '); if (sp.Length != 5 || commands.Count > 0 || !Enum.TryParse(sp[2], out Role _)) throw new FormatException("Invalid spawn on line " + (i + 1)); spawns.Add(sp); continue; }
            var f = rows[i].Split(new[] { ' ' }, 11);
            if (f.Length < 10 || f[0] != "cmd" || !Enum.TryParse(f[3], out MatchCommandKind kind)
                || !Enum.IsDefined(typeof(MatchCommandKind), kind))
                throw new FormatException("Invalid command on line " + (i + 1));
            int tick = Number(f[1]);
            if (tick < previous || tick >= ticks) throw new FormatException("Invalid command tick on line " + (i + 1));
            previous = tick;
            commands.Add(new MatchCommand(Number(f[2]), tick, kind, f[4] == "-" ? Array.Empty<int>() : Ints(f[4]),
                Number(f[5]), Number(f[6]), Number(f[9]), f.Length == 11 ? f[10] : "", Number(f[7]), Number(f[8])));
        }

        var state = FirstMatchSimulation.NewMatch(config, rules);
        foreach (var sp in spawns) { string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, Number(sp[1])), Enum.Parse<Role>(sp[2])); FirstMatchSimulation.Add(state, state.nextId++, Number(sp[1]), kind, Number(sp[3]), Number(sp[4]), FirstMatchRaces.SpawnHp(kind)); }
        int at = 0, accepted = 0, rejected = 0;
        Action<MatchState> think = computer ? null : (Action<MatchState>)(_ => { });
        var view = new OracleMatchView(() => state); var viewText = new StringBuilder();
        using (var viewWriter = viewOut == null ? null : new StreamWriter(viewOut, false, new UTF8Encoding(false)) { NewLine = "\n" })
        using (var writer = new StreamWriter(output, false, new UTF8Encoding(false)) { NewLine = "\n" })
        {
            if (viewWriter != null) { view.Refresh(); viewWriter.WriteLine(MatchViewText.Line(view, viewText)); }
            writer.WriteLine(JsonSerializer.Serialize(new { format = "ash-and-iron-summary", version = 2,
                map = state.settings.map, computer, soldierCounters = AshAndIron.QuantumData.SoldierCounters.Fingerprint, computerSeat1 = config.computerSeat1, ticks, every }));
            writer.WriteLine(Snapshot(state, 0, accepted, rejected, stats));
            for (int tick = 0; tick < ticks; tick++)
            {
                while (at < commands.Count && commands[at].tick == tick)
                {
                    if (FirstMatchCommands.Apply(state, commands[at++]).Length == 0) accepted++;
                    else rejected++;
                }
                foreach (var d in defends) if (d[0] == tick) { var u = FirstMatchSimulation.Find(state, d[1]); u.order = "Defend"; u.work = 0; u.cargo = u.y * 64 + u.x; u.queued = tick; u.fightHome = d[3] * 64 + d[2] + 1; }
                FirstMatchSimulation.Step(state, think);
                if (viewWriter != null) { view.Refresh(); viewWriter.WriteLine(MatchViewText.Line(view, viewText)); }
                int checkpoint = tick + 1;
                if (checkpoint % every == 0 || checkpoint == ticks)
                    writer.WriteLine(Snapshot(state, checkpoint, accepted, rejected, stats));
            }
        }
        Console.WriteLine($"ORACLE_DONE ticks={ticks} commands={at} accepted={accepted} rejected={rejected} stateHash={MatchHash.Compute(state):x16}");
    }

    static string Snapshot(MatchState state, int tick, int accepted, int rejected, bool stats)
    {
        var units = state.units.Where(u => u.hp > 0 && !FirstMatchRaces.IsHeadquarters(u.kind)).OrderBy(u => u.id);
        var buildings = state.buildings.Concat(state.units.Where(u => FirstMatchRaces.IsHeadquarters(u.kind))).Where(b => b.hp > 0).OrderBy(b => b.id);
        var row = JsonSerializer.Serialize(new
        {
            tick,
            match = new { stateTick = state.tick, accepted, rejected, state.outcome, state.outcomeReason,
                outcomeTick = string.IsNullOrEmpty(state.outcome) ? (int?)null : state.tick },
            units = units.Select(u => new { u.id, u.team, u.kind, u.x, u.y, u.hp, u.order, u.cargo, u.cargoType }),
            bank = new { state.bank, state.used, state.reserved },
            queues = new
            {
                producers = buildings.Where(b => b.queued > 0)
                    .Select(b => new { b.id, remainingTicks = b.cooldown,
                        kinds = Enumerable.Range(0, b.queued).Select(index => FirstMatchTroops.KindAt(state, b, index)) }),
                workers = state.buildQueue.entries.OrderBy(e => e.worker).Select(e => new { e.worker, e.active, e.sites })
            },
            fog = new[] { FogCounts(state.humanVisibility), FogCounts(state.twoSeats.fog1) },
            buildings = buildings.Select(b => new { b.id, b.team, b.kind, b.x, b.y, b.hp, b.order, b.work }),
            heroes = Heroes(state),
            corpses = state.corpses.list.Select(c => new { c.id, c.x, c.y, c.expiresAt }),
            progression = new
            {
                hall = Enumerable.Range(0, 2).Select(team => FirstMatchProgression.HallLevel(state, team)),
                state.progression.hallLeft, state.progression.hallTotal,
                research = Enumerable.Range(0, 2).Select(team => FirstMatchProgression.LineIds.Append(FirstMatchProgression.Fortress)
                    .Select(line => FirstMatchProgression.Level(state, team, line))),
                jobs = state.progression.jobs.Select(j => new { j.building, j.kind, j.left, j.total })
            }
        });
        if (!stats) return row;
        var m = FirstMatchStats.Ensure(state);
        var totals = JsonSerializer.Serialize(new { m.gathered, m.unitsTrained, m.troopsTrained, m.buildingsBuilt,
            m.buildingsRazed, m.enemiesKilled, m.unitsLost, m.buildingsLost });
        return row.Substring(0, row.Length - 1) + ",\"stats\":" + totals + "}";
    }

    // AI-301d: a match with a loadout also compares the kits themselves (learned skills, cooldowns, windows); without one the row is as before.
    static object Heroes(MatchState state)
    {
        var heroes = new Dictionary<string, object> { ["xp"] = state.heroes.xp, ["levels"] = state.heroes.xp.Select(FirstMatchHeroes.Level), ["recover"] = state.heroes.recover };
        var k = state.kits;
        if (k != null && k.version != 0) heroes["kits"] = k.burn == null ? (object)new { k.hero, k.skill, k.learned, k.ready, k.until, k.data } :
            new { k.hero, k.skill, k.learned, k.ready, k.until, k.data, k.burn };
        return heroes;
    }

    static int[] FogCounts(int[] cells)
    {
        var counts = new int[3];
        foreach (int value in cells) counts[value]++;
        return counts;
    }

    static string[] Fields(string line, string key, int min, int max)
    {
        var fields = line.Split(' ');
        if (fields[0] != key || fields.Length < min || fields.Length > max)
            throw new FormatException("Invalid " + key + " line.");
        return fields;
    }

    static string Undash(string value) => value == "-" ? "" : value;
    static int Number(string value) => int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
    static int[] Ints(string value) => value.Split(',').Select(Number).ToArray();
    static int[] Triple(string value)
    {
        var items = Ints(value);
        return items.Length == 3 ? items : throw new FormatException("Expected three settings values.");
    }
}
