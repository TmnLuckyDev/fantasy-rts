using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static partial class Program
{
    const int MatchCount = 1200, BatchSize = 100;
    static readonly Dictionary<(int Seat, string Order), int> accepted = new();
    static int steps, kills, trained, delivered;
    static ulong sweepHash;

    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static int Run(string[] args)
    {
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        if (args.Length == 2 && args[0] == "--seed")
        {
            RunSeed(int.Parse(args[1]));
        }
        else if (args.Length == 2 && args[0] == "--pins")
        {
            PrintReplayPins(args[1]);
            return 0;
        }
        else if (args.Length == 0)
        {
            for (int seed = 0; seed < MatchCount; seed++)
            {
                RunSeed(seed);
                if ((seed + 1) % BatchSize == 0)
                    Console.WriteLine($"Passed {seed + 1}/{MatchCount} matches, repeated through {steps} ticks per pass");
            }
        }
        else throw new ArgumentException("Expected no arguments, --seed N, or --pins DIRECTORY.");

        Console.WriteLine($"RANDOM_MATCH_OK ticks={steps} hash={sweepHash:x16} kills={kills} trained={trained} delivered={delivered}");
        foreach (var group in accepted.Keys.Select(key => key.Order).Distinct().OrderBy(order => order))
            Console.WriteLine($"  {group}: seat0={accepted.GetValueOrDefault((0, group))} seat1={accepted.GetValueOrDefault((1, group))}");
        return 0;
    }

    static void PrintReplayPins(string directory)
    {
        foreach (string path in Directory.GetFiles(directory, "*.replay").OrderBy(path => path, StringComparer.Ordinal))
        {
            var lines = new List<string>();
            string error = MatchReplayer.Run(File.ReadAllText(path), lines, out int sent, out int rejected);
            if (error != "") throw new InvalidOperationException($"{path}: {error}");
            Console.WriteLine($"{Path.GetFileName(path)} {sent}/{rejected} {string.Join(" ", lines)}");
        }
    }

    static void RunSeed(int seed)
    {
        if (seed < 0 || seed >= MatchCount) throw new ArgumentOutOfRangeException(nameof(seed));
        var random = new Random(seed);
        var races = FirstMatchRaces.AllRaceIds;
        var maps = FirstMatchMaps.Selectable;
        int choice = seed;
        var settings = FirstMatchSettings.Defaults();
        settings.map = maps[choice % maps.Length]; choice /= maps.Length;
        var setup = new MatchSetup { computerSeat1 = false };
        setup.playerRace = races[choice % races.Length]; choice /= races.Length;
        setup.opponentRace = races[choice % races.Length]; choice /= races.Length;
        settings.heroes = new[] { choice % 2, choice / 2 % 2 };
        settings.progression = choice / 4 == 1;
        settings.starting = new[] { random.Next(320, 541), random.Next(250, 431), random.Next(140, 271) };
        settings.stock = Enumerable.Range(0, 3).Select(_ => random.Next(32, 96)).ToArray();
        settings.workers = Enumerable.Range(0, 3).Select(_ => random.Next(1, 4)).ToArray();

        int ticks = random.Next(225, 257);
        var commands = new List<MatchCommand>();
        var hashes = new List<ulong>(ticks);
        try
        {
            var state = NewMatch(setup, settings);
            var first = new Audit(state);
            for (int tick = 0; tick < ticks; tick++)
            {
                for (int seat = 0; seat < 2; seat++)
                    Play(first, seat, tick, random, commands);
                first.Step();
                hashes.Add(MatchHash.Compute(state));
                if (!FirstMatchCombat.CanAcceptGameplay(state.outcome)) break;
            }

            var repeated = new Audit(NewMatch(setup, settings));
            int cursor = 0;
            for (int tick = 0; tick < hashes.Count; tick++)
            {
                while (cursor < commands.Count && commands[cursor].tick == tick)
                    repeated.Apply(commands[cursor++]);
                repeated.Step();
                Require(MatchHash.Compute(repeated.State) == hashes[tick], "replay_hash", repeated.State, "hash differs on repeat");
            }

            steps += hashes.Count;
            kills += state.stats.enemiesKilled.Sum();
            trained += state.stats.unitsTrained.Sum();
            delivered += state.stats.gathered.Sum();
            sweepHash = unchecked((sweepHash ^ hashes[^1]) * 1099511628211UL);
        }
        catch (InvariantFailure failure)
        {
            Console.Error.WriteLine($"Seed {seed}. {failure.Message}");
            var shortest = Shrink(setup, settings, commands, failure);
            var recorder = new MatchRecorder(setup, settings, 1);
            foreach (var command in shortest) recorder.Record(command);
            Console.Error.WriteLine(recorder.ToText(Math.Max(1, failure.Tick)));
            throw;
        }
    }

    static MatchState NewMatch(MatchSetup setup, MatchSettings settings)
    {
        if (settings.map != FirstMatchSettings.FirstLand && FirstMatchMaps.Get(settings.map) == null)
            throw new InvalidOperationException($"Map {settings.map} failed to load: {FirstMatchMaps.LastError}");
        var state = FirstMatchSimulation.NewMatch(setup, settings);
        if (!FirstMatchTwoSeats.Human1(state) || state.settings.map != settings.map ||
            FirstMatchRaces.RaceOf(state, 0) != setup.playerRace || FirstMatchRaces.RaceOf(state, 1) != setup.opponentRace)
            throw new InvalidOperationException("The selected two-seat setup was not used.");
        for (int seat = 0; seat < 2; seat++)
        {
            var role = settings.heroes[seat] == 0 ? Role.Vanguard : Role.Pathfinder;
            if (FirstMatchHeroes.LivingHero(state, seat)?.kind != FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, seat), role))
                throw new InvalidOperationException($"Starting hero missing for seat {seat}.");
        }
        return state;
    }

    static List<MatchCommand> Shrink(MatchSetup setup, MatchSettings settings, List<MatchCommand> commands, InvariantFailure failure)
    {
        if (failure.Code == "replay_hash") return commands;
        var kept = new List<MatchCommand>(commands);
        // Remove contiguous batches first, then single commands. Preserve timing and the original invariant.
        for (int size = Math.Max(1, kept.Count / 2); size >= 1; size /= 2)
        {
            for (int start = 0; start + size <= kept.Count;)
            {
                var candidate = new List<MatchCommand>(kept);
                candidate.RemoveRange(start, size);
                if (Reproduces(setup, settings, candidate, failure)) kept = candidate;
                else start++;
            }
        }
        return kept;
    }

    static bool Reproduces(MatchSetup setup, MatchSettings settings, List<MatchCommand> commands, InvariantFailure failure)
    {
        try
        {
            var audit = new Audit(NewMatch(setup, settings));
            int cursor = 0;
            for (int tick = 0; tick < Math.Max(1, failure.Tick); tick++)
            {
                while (cursor < commands.Count && commands[cursor].tick == tick)
                    audit.Apply(commands[cursor++]);
                audit.Step();
            }
        }
        catch (InvariantFailure replayFailure) { return replayFailure.Code == failure.Code; }
        catch (RejectedCommand) { return false; }
        return false;
    }

    static void Require(bool condition, string code, MatchState s, string detail)
    {
        if (!condition) throw new InvariantFailure(code, s.tick, detail);
    }

    sealed class InvariantFailure : Exception
    {
        public readonly string Code;
        public readonly int Tick;
        public InvariantFailure(string code, int tick, string detail) : base($"{code} at tick {tick}: {detail}")
        { Code = code; Tick = tick; }
    }

    sealed class RejectedCommand : Exception
    {
        public RejectedCommand(string message) : base(message) { }
    }
}
