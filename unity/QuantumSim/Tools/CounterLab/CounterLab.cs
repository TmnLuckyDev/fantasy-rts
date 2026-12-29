using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

using R = AshAndIron.Game.Rules.FirstMatchRaces;
using S = AshAndIron.Game.Rules.FirstMatchSimulation;

static partial class CounterLab
{
    static readonly string[] Races = { "human", "orc", "dwarf", "elf", "undead" };
    static readonly Role[][] Mixes =
    {
        new[] { Role.Blade, Role.Heavy }, new[] { Role.Polearm },
        new[] { Role.Ranged, Role.Marksman }, new[] { Role.Siege },
        new[] { Role.Blade, Role.Heavy, Role.Ranged },
        new[] { Role.Polearm, Role.Polearm, Role.Blade },
        new[] { Role.Ranged, Role.Marksman, Role.Blade },
        new[] { Role.Blade, Role.Ranged, Role.Siege },
        new[] { Role.Blade, Role.Polearm, Role.Ranged }
    };
    static readonly int[] Replies = { 1, 2, 0, 0 };
    static int bonus;
    static readonly CounterTable OriginalEdges = new CounterTable("1-1-1");

    static int Group(string kind) => R.RoleOf(kind) switch
    {
        Role.Blade or Role.Heavy => 0,
        Role.Polearm => 1,
        Role.Ranged or Role.Marksman => 2,
        Role.Siege or Role.Support => 3,
        _ => -1
    };

    public static int Adjust(string attacker, string target, int damage)
    {
        if (liveRules) return LiveAdjust(attacker, target, damage);
        if (guardTrials)
            return attacker == trialSoldier && Group(target) == 0 ? (damage * (1000 + trialBonusTenths) + 500) / 1000 : damage;
        if (roundTwo != null)
        {
            int extra = roundTwo.Bonus(Group(attacker), Group(target));
            return extra == 0 ? damage : (damage * (100 + extra) + 50) / 100;
        }
        return bonus != 0 && OriginalEdges.Bonus(Group(attacker), Group(target)) != 0
            ? FirstMatchCombat.Scaled(damage, 100 + bonus)
            : damage;
    }

    static int Cost(string kind) => FirstMatchTroops.GoldCost(kind) + FirstMatchTroops.UnitWood(kind);
    static string[] Army(string race, int mix, int count) =>
        Enumerable.Range(0, count).Select(i => R.Kind(race, Mixes[mix][i % Mixes[mix].Length])).ToArray();

    static string[] BudgetArmy(string race, int mix, int budget)
    {
        var army = new List<string>();
        int total = 0;
        while (true)
        {
            string kind = R.Kind(race, Mixes[mix][army.Count % Mixes[mix].Length]);
            int cost = Cost(kind);
            if (army.Count > 0 && 2 * total + cost > 2 * budget) return army.ToArray();
            total += cost;
            army.Add(kind);
        }
    }

    static MatchState NewMatch(string a, string b, int seat, int scenario)
    {
        var settings = FirstMatchSettings.SkirmishDefaults();
        settings.heroes = seat == 0 ? new[] { scenario % 2, scenario / 2 % 2 } : new[] { scenario / 2 % 2, scenario % 2 };
        return S.NewMatch(new MatchSetup
        {
            playerRace = seat == 0 ? a : b,
            opponentRace = seat == 0 ? b : a,
            computerSeat1 = false,
            standardKit = true
        }, settings);
    }

    static (int x, int y) Arena(MatchState state)
    {
        for (int y = 8; y <= FirstMatchTerrain.Height(state) - 12; y++)
        for (int x = 25; x <= FirstMatchTerrain.Width(state) - 25; x++)
        {
            bool open = true;
            for (int dy = 0; dy < 10 && open; dy++)
            for (int dx = -10; dx <= 10 && open; dx++)
                open = FirstMatchTerrain.IsPassable(state, x + dx, y + dy);
            if (open) return (x, y);
        }
        throw new InvalidOperationException("No open arena.");
    }

    static int Depth(string kind) => Group(kind) switch { 0 or 1 => 0, 2 => 1, _ => 2 };

    static void Deploy(MatchState state, string[] army, int seat, int cx, int cy, int gap)
    {
        int i = 0;
        foreach (var kind in army.OrderBy(Depth))
        {
            int row = i % 10, column = i / 10;
            int x = seat == 0 ? cx - gap / 2 - column : cx + (gap + 1) / 2 + column;
            int y = cy + (seat == 0 ? row : 9 - row);
            S.Add(state, state.nextId++, seat, kind, x, y, R.SpawnHp(kind));
            i++;
        }
    }

    static double Battle(string a, string b, int seat, string[] left, string[] right, int gap) =>
        Battle(a, b, seat, left, right, gap, out _);

    static double Battle(string a, string b, int seat, string[] left, string[] right, int gap, out int eliminated)
    {
        var state = NewMatch(a, b, seat, 0);
        state.units.RemoveAll(u => !S.IsHeadquarters(u));
        state.buildings.Clear();
        var (x, y) = Arena(state);
        Deploy(state, seat == 0 ? left : right, 0, x, y, gap);
        Deploy(state, seat == 0 ? right : left, 1, x, y, gap);
        trace?.Start(state, seat);
        S.Step(state);
        for (int t = 0; t < 1200; t++)
        {
            if (t % 40 == 0)
            {
                var armies = new[] { Alive(state, 0), Alive(state, 1) };
                if (armies.Any(units => units.Length == 0)) break;
                for (int k = 0; k < 2; k++)
                {
                    int team = (k + t / 40) % 2;
                    var idle = armies[team].Where(u => u.fightTarget == 0 && !u.walking).Select(u => u.id).ToArray();
                    var foe = armies[1 - team];
                    if (idle.Length != 0)
                        S.IssueGroup(state, team, idle, "Advance", (int)Math.Round(foe.Average(u => u.x)),
                            (int)Math.Round(foe.Average(u => u.y)), out _);
                }
            }
            S.Step(state);
        }
        double Remaining(int team, string[] army) =>
            Alive(state, team).Sum(u => (double)Cost(u.kind) * u.hp / R.SpawnHp(u.kind)) / army.Sum(Cost);
        double remainingA = Remaining(seat, left), remainingB = Remaining(1 - seat, right);
        eliminated = (remainingA > 0 ? 1 : 0) - (remainingB > 0 ? 1 : 0);
        return remainingA - remainingB;
    }

    static MatchUnit[] Alive(MatchState state, int team) => state.units
        .Where(u => u.team == team && u.hp > 0 && !S.IsHeadquarters(u)).ToArray();

    static IEnumerable<Func<string>> Arenas(bool choices)
    {
        for (int i = 0; i < Races.Length; i++)
        for (int j = 0; j < Races.Length; j++)
        foreach (int count in new[] { 5, 10, 20 })
        for (int target = 0; target < Replies.Length; target++)
        foreach (string test in choices ? new[] { "choice", "balanced" } : new[] { "pure", "mixed", "larger" })
        foreach (int seat in new[] { 0, 1 })
        {
            string a = Races[i], b = Races[j];
            int answer = Replies[target], enemyMix = target;
            if (test == "mixed") { answer += 4; enemyMix += 4; }
            if (choices) { answer += 4; enemyMix += 4; }
            var left = Army(a, answer, count);
            int budget = left.Sum(Cost);
            if (test == "balanced") { answer = 8; left = BudgetArmy(a, answer, budget); }
            var right = BudgetArmy(b, enemyMix, test == "larger" ? budget * 125 / 100 : budget);
            yield return () => $"{test},{a},{b},{count},{answer},{enemyMix},{seat},{left.Length},{right.Length},{left.Sum(Cost)},{right.Sum(Cost)},{Battle(a, b, seat, left, right, 7):F6}";
        }
    }

    static string Match(string a, string b, int seat, int scenario)
    {
        var state = NewMatch(a, b, seat, scenario);
        var available = Lab.Families().Values.ToArray();
        var plans = new[] { available[scenario % available.Length][scenario / 3], available[scenario % available.Length][scenario / 3] };
        var bots = new[] { new Bot(plans[0], 0), new Bot(plans[1], 1) };
        while (state.tick < 18000 && state.outcome.Length == 0)
        {
            if (state.tick % 20 == scenario)
            {
                int first = state.tick / 20 % 2;
                bots[first].Think(state);
                bots[1 - first].Think(state);
            }
            S.Step(state);
        }
        string winner = state.outcome switch
        {
            "Victory" => seat == 0 ? "A" : "B",
            "Defeat" => seat == 0 ? "B" : "A",
            _ => "draw"
        };
        return $"{a},{b},{seat},{scenario},{plans[0].Name},{winner},{state.tick}";
    }

    static IEnumerable<Func<string>> Matches()
    {
        for (int i = 0; i < Races.Length; i++)
        for (int j = i + 1; j < Races.Length; j++)
        foreach (int scenario in Enumerable.Range(0, 6))
        foreach (int seat in new[] { 0, 1 })
        {
            string a = Races[i], b = Races[j];
            yield return () => Match(a, b, seat, scenario);
        }
    }

    static string Flat(string text)
    {
        var lines = text.Replace("\r", "").TrimEnd('\n').Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var p = lines[i].Split(' ');
            if (p.Length != 3 || p[0] != "row" || int.Parse(p[1]) < 8 || int.Parse(p[1]) > 31) continue;
            lines[i] = "row " + p[1] + " " + new string(p[2].Select((c, x) => x >= 3 && x <= 84 && c != 'm' && c != 'q' ? 'g' : c).ToArray());
        }
        var body = string.Join("\n", lines.Take(lines.Length - 1)) + "\n"; uint h = 2166136261;
        foreach (var c in System.Text.Encoding.UTF8.GetBytes(body)) h = unchecked((h ^ c) * 16777619);
        var flat = body + "checksum fnv1a32 " + h.ToString("x8") + "\n";
        var parsed = FirstMatchMapData.Parse(flat); if (!parsed.Ok) Console.WriteLine("flat map: " + parsed.Error);
        return flat;
    }

    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        FirstMatchMaps.TextSource = f => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", f + ".txt"));
        if (args[0] == "round2-guards")
        {
            guardTrials = true;
            GuardArenas(args);
            return;
        }
        if (args[0] == "round2-scripts")
        {
            GuardScripts(args);
            return;
        }
        if (args[0].StartsWith("round2-"))
        {
            RoundTwo(args);
            return;
        }
        bool choices = args[0] == "choices";
        bool arena = args[0] == "arena" || choices;
        if (arena) { var load = FirstMatchMaps.TextSource; FirstMatchMaps.TextSource = f => Flat(load(f)); }
        var shard = args[2].Split('/').Select(int.Parse).ToArray();
        var cases = (arena ? Arenas(choices) : Matches()).Where((_, i) => i % shard[1] == shard[0]).ToArray();
        Console.WriteLine(arena
            ? "bonus,test,raceA,raceB,size,mixA,mixB,seatA,countA,countB,costA,costB,margin"
            : "bonus,raceA,raceB,seatA,scenario,plan,winner,ticks");
        foreach (int variant in args[1].Split(',').Select(int.Parse))
        {
            bonus = variant;
            foreach (var run in cases) Console.WriteLine($"{bonus},{run()}");
        }
    }
}
