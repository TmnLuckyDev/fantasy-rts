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
    static readonly HashSet<(int Seat, string Hero)> castHeroes = new();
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
        if (args.Length == 1 && args[0] == "--regressions")
        {
            VerifyWallOverlap();
            VerifyWallRoutes();
            VerifyHeroBuyBack();
            return 0;
        }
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
            VerifyWallOverlap();
            VerifyWallRoutes();
            VerifyHeroBuyBack();
            accepted.Clear();
            for (int seed = 0; seed < MatchCount; seed++)
            {
                RunSeed(seed);
                if ((seed + 1) % BatchSize == 0)
                    Console.WriteLine($"Passed {seed + 1}/{MatchCount} matches, repeated through {steps} ticks per pass");
            }
        }
        else throw new ArgumentException("Expected no arguments, --regressions, --seed N, or --pins DIRECTORY.");

        Console.WriteLine($"RANDOM_MATCH_OK ticks={steps} hash={sweepHash:x16} kills={kills} trained={trained} delivered={delivered}");
        foreach (var group in accepted.Keys.Select(key => key.Order).Distinct().OrderBy(order => order))
            Console.WriteLine($"  {group}: seat0={accepted.GetValueOrDefault((0, group))} seat1={accepted.GetValueOrDefault((1, group))}");
        for (int seat = 0; seat < 2; seat++)
            Console.WriteLine($"  HeroCast kinds seat{seat}: {string.Join(", ", castHeroes.Where(pair => pair.Seat == seat).Select(pair => pair.Hero).OrderBy(kind => kind, StringComparer.Ordinal))}");
        return 0;
    }

    // Seed 1 reduced to two orders. The worker starts gathering on the square where the drag begins.
    static void VerifyWallOverlap()
    {
        var setup = new MatchSetup { playerRace = "human", opponentRace = "human", computerSeat1 = false };
        var settings = FirstMatchSettings.Defaults();
        settings.map = FirstMatchSettings.AshfordOriginal;
        settings.heroes = new[] { 0, 0 };
        settings.starting = new[] { 374, 270, 201 };
        settings.stock = new[] { 81, 74, 59 };
        settings.workers = new[] { 2, 3, 1 };
        var audit = new Audit(NewMatch(setup, settings));
        var state = audit.State;
        audit.Apply(new MatchCommand(1, 0, MatchCommandKind.Issue, new[] { 10 }, 0, 0, 0, "Gather"));
        while (state.tick < 56) audit.Step();
        var worker = FirstMatchSimulation.Find(state, 10);
        Require(worker.x == 83 && worker.y == 22, "wall_fixture_setup", state, "worker on the first drag cell");
        int stone = state.bank[5];
        audit.Apply(new MatchCommand(1, 56, MatchCommandKind.BuildWallLine, new[] { 8 }, 83, 22, 0, "", 82, 21));
        var walls = state.buildings.Where(b => FirstMatchWalls.IsWall(b.kind)).ToArray();
        Require(walls.Length > 0 && state.bank[5] == stone - walls.Length * FirstMatchTroops.BuildStone(FirstMatchRaces.Wall),
            "wall_line_cost", state, "only the placed segments are charged");
        Require(walls.Any(b => b.x == 83 && b.y == 22), "wall_overlap", state, "a wall can be placed under a friendly worker");
        audit.Step();
        Console.WriteLine("WALL_OVERLAP_OK seed=1 orders=2 ticks=57");
    }

    static void VerifyWallRoutes()
    {
        var setup = new MatchSetup { playerRace = "human", opponentRace = "orc", computerSeat1 = false };
        var settings = FirstMatchSettings.Defaults();
        settings.heroes = new[] { 0, 0 };
        var state = NewMatch(setup, settings);
        var worker = FirstMatchSimulation.Find(state, 2);
        worker.x = 12;
        worker.y = 6;
        AddBuilding(Role.Wall, 13, 6);
        var audit = new Audit(state);
        audit.Apply(new MatchCommand(0, 0, MatchCommandKind.Issue, new[] { 2 }, 14, 6, 0, "Move"));
        bool crossed = false;
        for (int tick = 0; tick < 40; tick++)
        {
            audit.Step();
            crossed |= worker.x == 13 && worker.y == 6;
        }
        Require(crossed && worker.x == 14 && worker.y == 6, "wall_passage", state,
            "worker walks through its own wall");

        worker.x = 12;
        worker.y = 6;
        worker.order = "Idle";
        AddBuilding(Role.Farm, 12, 6);
        for (int y = 5; y <= 7; y++)
            for (int x = 11; x <= 13; x++)
                if ((x != 12 || y != 6) && (x != 13 || y != 6)) AddBuilding(Role.Wall, x, y);
        audit.Apply(new MatchCommand(0, state.tick, MatchCommandKind.Issue, new[] { worker.id }, 14, 6, 0, "Move"));
        for (int tick = 0; tick < 40; tick++) audit.Step();
        Require(worker.x == 14 && worker.y == 6, "wall_exit", state,
            "an idle worker can leave its farm and a complete ring of its own walls on order");
        Console.WriteLine("WALL_ROUTES_OK");

        void AddBuilding(Role role, int x, int y)
        {
            state.buildings.Add(new MatchUnit
            {
                id = state.nextId++, team = 0, kind = FirstMatchRaces.Kind("human", role),
                x = x, y = y, hp = 100, order = "Ready"
            });
        }
    }

    static void VerifyHeroBuyBack()
    {
        var setup = new MatchSetup { playerRace = "human", opponentRace = "orc", computerSeat1 = false, standardKit = true };
        var settings = FirstMatchSettings.Defaults();
        settings.heroes = new[] { 0, 0 };
        settings.starting = new[] { 1000, 500, 100 };
        var state = NewMatch(setup, settings);
        var audit = new Audit(state);
        var hero = FirstMatchHeroes.LivingHero(state, 0);
        FirstMatchHeroes.RaiseTo(state, hero, 2);
        const int skill = FirstMatchKits.RallyingHorn;
        audit.Apply(new MatchCommand(0, 0, MatchCommandKind.LearnSkill, target: skill));
        audit.Apply(new MatchCommand(0, 0, MatchCommandKind.SkillCast, new[] { hero.id }, hero.x, hero.y, skill));

        var enemy = FirstMatchHeroes.LivingHero(state, 1);
        FirstMatchSimulation.SkillHit(state, 1, enemy.kind, hero, 1000);
        while (state.tick < 5) audit.Step();
        var orders = new List<MatchCommand>();
        Play(audit, 0, state.tick, new Random(0), orders);
        Require(orders.Count == 1 && orders[0].kind == MatchCommandKind.Train && orders[0].extra == hero.kind,
            "hero_buyback", state, "the random player orders its fallen starting hero back at Hall level 1");
        for (int tick = FirstMatchTroops.TrainTicks(hero.kind); tick > 0; tick--) audit.Step();
        var returned = FirstMatchHeroes.LivingHero(state, 0);
        Require(returned != null && returned.id != hero.id && returned.kind == hero.kind &&
            FirstMatchKits.Learned(state, 0, skill), "hero_buyback", state, "the same hero returns with the learned skill");
        Console.WriteLine("HERO_BUYBACK_OK");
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
        var setup = new MatchSetup { computerSeat1 = false, standardKit = true };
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
            ulong initialHash = MatchHash.Compute(state);
            for (int tick = 0; tick < ticks; tick++)
            {
                for (int seat = 0; seat < 2; seat++)
                    Play(first, seat, tick, random, commands);
                first.Step();
                hashes.Add(MatchHash.Compute(state));
                if (!FirstMatchCombat.CanAcceptGameplay(state.outcome)) break;
            }

            var repeated = new Audit(NewMatch(setup, settings));
            Require(MatchHash.Compute(repeated.State) == initialHash, "replay_hash", repeated.State, "initial hash differs on repeat");
            int cursor = 0;
            for (int tick = 0; tick < hashes.Count; tick++)
            {
                while (cursor < commands.Count && commands[cursor].tick == tick)
                    repeated.Apply(commands[cursor++]);
                repeated.Step();
                Require(MatchHash.Compute(repeated.State) == hashes[tick], "replay_hash", repeated.State, "hash differs on repeat");
            }

            Require(cursor == commands.Count, "replay_commands", repeated.State, "repeat did not consume the full script");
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
            Console.Error.WriteLine(recorder.ToText(Math.Max(failure.Tick, shortest.Count == 0 ? 1 : shortest[^1].tick + 1)));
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
            List<ulong> Replay()
            {
                var audit = new Audit(NewMatch(setup, settings));
                var hashes = new List<ulong> { MatchHash.Compute(audit.State) };
                int cursor = 0;
                for (int tick = 0; tick <= failure.Tick; tick++)
                {
                    while (cursor < commands.Count && commands[cursor].tick == tick)
                        audit.Apply(commands[cursor++]);
                    if (tick == failure.Tick) break;
                    audit.Step();
                    hashes.Add(MatchHash.Compute(audit.State));
                }
                return hashes;
            }
            var first = Replay();
            return failure.Code == "replay_hash" && !first.SequenceEqual(Replay());
        }
        catch (InvariantFailure replayFailure) { return replayFailure.Code == failure.Code; }
        catch (RejectedCommand) { return false; }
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
