using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using Rules = AshAndIron.Game.Rules.FirstMatchSimulation;

enum Part { Path, Sight, Targets, Computer, Commands, Count }

static class Meter
{
    internal static readonly long[] Times = new long[(int)Part.Count];
    internal static bool Enabled, External;
    static long children;

    internal static Scope Enter(Part part) => Enabled && (!External || part == Part.Commands) ? new Scope(part) : default;

    // A child's inclusive time is deducted from its parent to avoid double counting.
    internal readonly struct Scope : IDisposable
    {
        readonly Part part;
        readonly long start, parentChildren;

        internal Scope(Part part)
        {
            this.part = part;
            parentChildren = children;
            children = 0;
            start = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            if (start == 0) return;
            long elapsed = Stopwatch.GetTimestamp() - start;
            Times[(int)part] += elapsed - children;
            children = parentChildren + elapsed;
        }
    }
}

static class Program
{
    static readonly string[] Maps =
        { FirstMatchSettings.AshfordOriginal, FirstMatchSettings.AshfordExpanded, FirstMatchSettings.IronbreakPass };
    static readonly string[] Races = { "human", "orc", "dwarf", "elf", "undead" };
    static readonly double ToUs = 1_000_000.0 / Stopwatch.Frequency;

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        using var trace = new StreamWriter(args[0]);
        bool profile = args.Contains("profile");
        bool fightOnly = args.Contains("fight-only");
        var selectedMaps = args.Skip(1).Where(Maps.Contains).ToArray();
        var process = Process.GetCurrentProcess();
        if (OperatingSystem.IsWindows())
        {
            long mask = process.ProcessorAffinity.ToInt64();
            process.ProcessorAffinity = new IntPtr(mask & -mask);
        }

        Console.WriteLine("map,phase,ticks,mean_us,p95_us,worst_us,bytes_per_tick,path_us,sight_us,targets_us,cpu_us,commands_us,external_commands_us");
        foreach (string map in selectedMaps.Length == 0 ? Maps : selectedMaps)
        {
            var samples = new[] { new Samples(), new Samples(), new Samples(), new Samples() };
            if (!fightOnly) Play(map, 0, 1000, false, null, null, false);
            Play(map, 0, 200, true, null, null, false);
            if (!fightOnly)
                for (int i = 0; i < 20; i++)
                    Play(map, i, 10000, false, samples, trace, profile);
            for (int i = 0; i < 4; i++)
                Play(map, i, 400, true, samples, trace, profile);
            for (int i = fightOnly ? 3 : 0; i < samples.Length; i++)
                samples[i].Print(map, new[] { "early", "middle", "late", "60v60" }[i]);
        }
    }

    static void Play(string map, int variant, int limit, bool staged, Samples[] samples, TextWriter trace, bool profile)
    {
        var setup = new MatchSetup
        {
            playerRace = Races[variant % Races.Length],
            opponentRace = Races[(variant % Races.Length + 1 + variant / Races.Length) % Races.Length],
            standardKit = true,
            difficulty = new[] { "normal", "hard", "easy" }[variant % 3],
            computerSeat1 = !staged,
        };
        var settings = FirstMatchSettings.SkirmishDefaults();
        settings.map = map;
        settings.heroes = new[] { variant % 2, variant / 2 % 2 };
        settings.progression = variant % 2 == 0;
        var state = Rules.NewMatch(setup, settings);
        var terrain = FirstMatchTerrain.Of(state) ?? throw new InvalidOperationException("Map failed to load: " + map);
        var bot = new FirstMatchEasyBot.Bot(state, (FirstMatchEasyBot.Skill)(variant % 4), variant * 11, -1);
        MatchCommand[] opening = staged ? Stage(state, terrain) : null;

        while (state.tick < limit && state.outcome.Length == 0)
        {
            int tick = state.tick;
            int phase = staged ? 3 : tick >= 200 && tick < 1000 ? 0
                : tick >= 3000 && tick < 4200 ? 1 : tick >= 7200 && tick < 8400 ? 2 : -1;
            var sample = phase < 0 ? null : samples?[phase];
            if (profile && sample != null)
            {
                Array.Clear(Meter.Times, 0, Meter.Times.Length);
                Meter.Enabled = true;
            }
            Meter.External = true;
            if (!staged) bot.Act();
            else if (tick == 0)
            {
                foreach (var command in opening)
                {
                    string message = FirstMatchCommands.Apply(state, command, out string reason);
                    if (reason.Length != 0 || message.Length != 0) throw new InvalidOperationException($"{map}: {reason} {message}");
                }
            }

            Meter.External = false;
            if (Meter.Enabled)
            {
                sample.ExternalCommands += Meter.Times[(int)Part.Commands];
                Array.Clear(Meter.Times, 0, Meter.Times.Length);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            Rules.Step(state);
            long elapsed = Stopwatch.GetTimestamp() - start;
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Meter.Enabled = false;

            if (sample != null) sample.Add(elapsed, allocated, Meter.Times);
            if (state.tick % 100 == 0)
                trace?.WriteLine($"{map},{staged},{variant},{state.tick},{MatchHash.Compute(state):x16}");
        }
        trace?.WriteLine($"{map},{staged},{variant},end:{state.tick},{MatchHash.Compute(state):x16},{state.outcome}");
    }

    static MatchCommand[] Stage(MatchState state, MapTerrain terrain)
    {
        state.units.RemoveAll(unit => !Rules.IsHeadquarters(unit));
        state.buildings.Clear();
        terrain.Base(0, out int x0, out int y0);
        terrain.Base(1, out int x1, out int y1);
        var open = (from y in Enumerable.Range(0, terrain.Height)
                    from x in Enumerable.Range(0, terrain.Width)
                    where terrain.IsPassable(x, y)
                    orderby (2 * x - x0 - x1) * (2 * x - x0 - x1) + (2 * y - y0 - y1) * (2 * y - y0 - y1)
                    select new Cell(x, y)).ToArray();
        Cell center = open[0];
        var commands = new List<MatchCommand>(120);
        for (int team = 0; team < 2; team++)
        {
            var ids = new int[60];
            int i = 0;
            foreach (var cell in open)
            {
                int side = (2 * cell.x - x0 - x1) * (x1 - x0) + (2 * cell.y - y0 - y1) * (y1 - y0);
                if ((side >= 0 ? 1 : 0) != team || terrain.Distance(cell.x, cell.y, center.x, center.y) < 0) continue;
                if (state.units.Any(u => u.x == cell.x && u.y == cell.y)) continue;
                string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, team), i % 3 == 0 ? Role.Ranged : Role.Blade);
                ids[i++] = state.nextId++;
                Rules.Add(state, ids[i - 1], team, kind, cell.x, cell.y, FirstMatchRaces.Of(kind).Hp);
                if (i == ids.Length) break;
            }
            if (i != ids.Length) throw new InvalidOperationException("Could not stage 60 units");
            state.used[team] = ids.Length;
            foreach (int id in ids) commands.Add(new MatchCommand(team, 0, MatchCommandKind.Issue, new[] { id }, center.x, center.y, extra: "Advance"));
        }
        FirstMatchTerrain.RecomputeFog(state);
        return commands.ToArray();
    }

    sealed class Samples
    {
        readonly List<long> ticks = new List<long>();
        readonly long[] parts = new long[(int)Part.Count];
        long allocations;
        internal long ExternalCommands;

        internal void Add(long elapsed, long bytes, long[] times)
        {
            ticks.Add(elapsed);
            allocations += bytes;
            for (int i = 0; i < parts.Length; i++) parts[i] += times[i];
        }

        internal void Print(string map, string phase)
        {
            ticks.Sort();
            int count = ticks.Count;
            if (count == 0) throw new InvalidOperationException($"{map}: no samples for {phase}");
            var split = string.Join(",", parts.Select(part => (part * ToUs / count).ToString("F2")));
            Console.WriteLine($"{map},{phase},{count},{ticks.Average() * ToUs:F2},{ticks[(int)Math.Ceiling(count * .95) - 1] * ToUs:F2},{ticks[count - 1] * ToUs:F2},{(double)allocations / count:F1},{split},{ExternalCommands * ToUs / count:F2}");
        }
    }
}
