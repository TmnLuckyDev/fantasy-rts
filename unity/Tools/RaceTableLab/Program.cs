using System;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
#if !HISTORICAL
using AshAndIron.QuantumData;
#endif

static class Program
{
#if HISTORICAL
    const int SeedsPerPair = 12;
    static readonly string[] Maps = { FirstMatchSettings.AshfordOriginal };
#else
    const int SeedsPerPair = 24;
    static readonly string[] Maps = { FirstMatchSettings.AshfordOriginal, FirstMatchSettings.PinewatchVale };
#endif
    const int Limit = 30000;
    static readonly Role[] Buildings = { Role.Farm, Role.Barracks, Role.Range, Role.Tower };
    static readonly string[] Races = FirstMatchRaces.AllRaceIds;
    static readonly Plan[][] Plans = Lab.Families().Values.ToArray();

    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    static int Run(string[] args)
    {
        int shard = int.Parse(args[0]), shardCount = int.Parse(args[1]);
        if (shard < 0 || shard >= shardCount) throw new ArgumentOutOfRangeException(nameof(shard));
#if !HISTORICAL
        if (SoldierCounters.Fingerprint != "30fac81e") throw new InvalidOperationException("Expected AI-503 strengths.");
#endif
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        Console.WriteLine("map,policy,raceA,raceB,seed,plan,seatA,phase,heroA,heroB,winner,ticks,attack,hash,farmA,barracksA,rangeA,towerA,troopsA,farmB,barracksB,rangeB,towerB,troopsB");
        int job = 0;
        foreach (string map in Maps)
        foreach (string a in Races)
        foreach (string b in Races)
        {
            int raceOrder = Array.IndexOf(Races, a).CompareTo(Array.IndexOf(Races, b));
#if HISTORICAL
            if (raceOrder >= 0) continue;
#endif
            int firstSeed = raceOrder <= 0 ? 1020 : 1044;
            if (job++ % shardCount != shard) continue;
            Console.Error.WriteLine($"{map} {a}/{b}");
            for (int seed = firstSeed; seed < firstSeed + SeedsPerPair; seed++)
            {
                int layout = seed % 12;
                Plan plan = Plans[layout % 3][layout / 3];
                int phase = new Random(52000 + seed).Next(20);
                int heroA = (layout / 3 % 2) ^ 1, heroB = (layout / 6) ^ 1;
                // Make each mirror pair swap distinct heroes, so its two runs differ.
                if (a == b) heroB = 1 - heroA;
                for (int seat = 0; seat < 2; seat++)
                {
                    Play(map, "standard", a, b, seed, plan, seat, phase, heroA, heroB);
#if !HISTORICAL
                    if (a == "undead" && b != a)
                        Play(map, "range-aware", a, b, seed, plan.With(p => p.SkipUnusedRange = true), seat, phase, heroA, heroB);
#endif
                }
            }
        }
        return 0;
    }

    static void Play(string map, string policy, string a, string b, int seed, Plan plan, int seat, int phase, int heroA, int heroB)
    {
        var settings = FirstMatchSettings.SkirmishDefaults();
        settings.map = map;
        settings.heroes = seat == 0 ? new[] { heroA, heroB } : new[] { heroB, heroA };
        var state = FirstMatchSimulation.NewMatch(new MatchSetup
        {
            playerRace = seat == 0 ? a : b,
            opponentRace = seat == 0 ? b : a,
            computerSeat1 = false
        }, settings);
        if (state.settings.map != map || !FirstMatchTwoSeats.Human1(state))
            throw new InvalidOperationException($"Unexpected setup for {map}.");
        for (int team = 0; team < 2; team++)
        {
            Role expected = settings.heroes[team] == 0 ? Role.Vanguard : Role.Pathfinder;
            var hero = state.units.SingleOrDefault(unit => unit.team == team && unit.hp > 0 && FirstMatchRaces.IsHero(unit.kind));
            if (hero?.kind != FirstMatchRaces.Kind(team == seat ? a : b, expected))
                throw new InvalidOperationException($"Unexpected starting hero for seat {team}.");
        }

        var bots = new[] { new Bot(plan, 0), new Bot(plan, 1) };
        var built = new[] { new int[Buildings.Length], new int[Buildings.Length] };
        var completed = state.buildings.Where(b => b.order == "Ready").Select(b => b.id).ToHashSet();
        int lastBuilt = 0;
        while (state.outcome.Length == 0 && state.tick < Limit)
        {
            if (state.tick % 20 == phase)
            {
                int first = state.tick / 20 % 2;
                bots[first].Think(state);
                bots[1 - first].Think(state);
            }
            FirstMatchSimulation.Step(state);
            int total = state.stats.buildingsBuilt.Sum();
            if (total == lastBuilt) continue;
            foreach (var building in state.buildings)
            {
                if (building.order != "Ready" || !completed.Add(building.id)) continue;
                int role = Array.IndexOf(Buildings, FirstMatchRaces.RoleOf(building.kind) ?? Role.Headquarters);
                if (role < 0) throw new InvalidOperationException($"Unexpected building {building.kind}.");
                built[building.team][role]++;
            }
            lastBuilt = total;
        }
        for (int team = 0; team < 2; team++)
            if (built[team].Sum() != state.stats.buildingsBuilt[team])
                throw new InvalidOperationException($"Building count differs from match stats for {map}/{a}/{b}/{seed}/{seat}.");

        int winningSeat = state.outcome switch { "Victory" => 0, "Defeat" => 1, "" or "Draw" => -1,
            _ => throw new InvalidOperationException($"Unexpected outcome {state.outcome}.") };
        string winner = winningSeat < 0 ? (state.outcome.Length == 0 ? "timeout" : "draw") : winningSeat == seat ? "A" : "B";
        int attack = bots.Select(bot => bot.FirstAttackTick).Where(tick => tick >= 0).DefaultIfEmpty(-1).Min();
        string Counts(int team) => string.Join(",", built[team]) + "," + state.stats.troopsTrained[team];
        Console.WriteLine($"{map},{policy},{a},{b},{seed},{plan.Name},{seat},{phase},{heroA},{heroB},{winner},{state.tick},{attack},{MatchHash.Compute(state):x16},{Counts(seat)},{Counts(1 - seat)}");
    }
}
