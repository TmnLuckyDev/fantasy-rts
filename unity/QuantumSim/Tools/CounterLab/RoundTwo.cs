using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using S = AshAndIron.Game.Rules.FirstMatchSimulation;

static partial class CounterLab
{
    sealed class CounterTable
    {
        readonly int[] edges;
        public CounterTable(string spec) => edges = spec.Split('-').Select(int.Parse).ToArray();

        public int Bonus(int attacker, int target) => (attacker, target) switch
        {
            (1, 0) => edges[0],
            (0, 2) or (0, 3) => edges[1],
            (2, 1) => edges[2],
            _ => 0
        };
    }

    static CounterTable roundTwo;
    static bool liveRules;
    static FightTrace trace;

    sealed class FightTrace
    {
        int answerSeat, firstAttacker = -1, firstTarget = -1;
        readonly HashSet<int> soldiers = new HashSet<int>();
        readonly HashSet<int> contacted = new HashSet<int>();
        readonly int[,] firstContacts = new int[4, 4];

        public void Start(MatchState state, int seat)
        {
            answerSeat = seat;
            foreach (var unit in state.units.Where(u => Group(u.kind) >= 0)) soldiers.Add(unit.id);
        }

        public void Hit(int team, string kind, MatchUnit target, int attacker)
        {
            int from = Group(kind), to = Group(target.kind);
            if (from < 0 || to < 0 || !soldiers.Contains(attacker) || !soldiers.Contains(target.id)) return;
            if (firstAttacker < 0)
            {
                firstAttacker = (team == answerSeat ? 0 : 4) + from;
                firstTarget = to;
            }
            if (team == answerSeat && contacted.Add(attacker)) firstContacts[from, to]++;
        }

        public string Csv() =>
            $",{firstAttacker},{firstTarget}," + string.Join(":", firstContacts.Cast<int>());
    }

    public static void RecordHit(int team, string kind, MatchUnit target, int attacker)
    {
        trace?.Hit(team, kind, target, attacker);
    }

    static IEnumerable<string> Tables()
    {
        yield return "0-0-0";
        foreach (int percent in new[] { 10, 15, 20 })
        for (int mask = 1; mask < 8; mask++)
            yield return string.Join("-", Enumerable.Range(0, 3).Select(i => (mask & (1 << i)) != 0 ? percent : 0));
    }

    static Plan SamplePlan(Random random, Plan[] openings) => openings[random.Next(openings.Length)].With(p =>
    {
        p.Workers = Math.Max(3, p.Workers + random.Next(-2, 3));
        p.AttackAt += random.Next(-2, 3);
        p.FloorAt = Math.Max(1, p.FloorAt + random.Next(-1, 2));
        if (p.Ranges > 0) p.Ranges = Math.Max(1, p.Ranges + random.Next(-1, 2));
        if (p.Towers > 0) p.Towers = Math.Max(1, p.Towers + random.Next(-1, 2));
        p.Mix = new Dictionary<Role, int>
        {
            { Role.Blade, random.Next(1, 4) }, { Role.Polearm, random.Next(1, 4) },
            { Role.Ranged, random.Next(1, 4) }
        };
    });

    static string RoundTwoMatch(string a, string b, int seat, int scenario, int panel, int pair)
    {
        var random = new Random(503000 + scenario * 2003 + pair * 101 + panel * 40709);
        var openings = Lab.Families().Values.SelectMany(f => f).ToArray();
        Plan planA = SamplePlan(random, openings), planB = SamplePlan(random, openings);
        int kits = random.Next(4);
        int delayA = random.Next(5) * 20, delayB = random.Next(5) * 20;
        var state = NewMatch(a, b, seat, kits);
        var plans = new[] { seat == 0 ? planA : planB, seat == 0 ? planB : planA };
        var bots = new[] { new Bot(plans[0], 0), new Bot(plans[1], 1) };
        while (state.tick < 18000 && state.outcome.Length == 0)
        {
            if (state.tick % 20 == 0)
            {
                int first = state.tick / 20 % 2;
                for (int i = 0; i < 2; i++)
                {
                    int team = (first + i) % 2;
                    if (state.tick >= (team == seat ? delayA : delayB)) bots[team].Think(state);
                }
            }
            S.Step(state);
        }
        string winner = state.outcome switch
        {
            "Victory" => seat == 0 ? "A" : "B",
            "Defeat" => seat == 0 ? "B" : "A",
            _ => "draw"
        };
        return $"{a},{b},{panel},{scenario},{seat},{planA.Name},{planB.Name},{winner},{state.tick}";
    }

    static IEnumerable<Func<string>> RoundTwoMatches(int panel, int start, int count, HashSet<string> onlyPairs)
    {
        int pair = 0;
        for (int i = 0; i < Races.Length; i++)
        for (int j = i + 1; j < Races.Length; j++, pair++)
        for (int scenario = start; scenario < start + count; scenario++)
        for (int seat = 0; seat < 2; seat++)
        {
            string a = Races[i], b = Races[j];
            if (onlyPairs != null && !onlyPairs.Contains(a + "/" + b)) continue;
            int index = scenario, racePair = pair, side = seat;
            yield return () => RoundTwoMatch(a, b, side, index, panel, racePair);
        }
    }

    static IEnumerable<Func<string>> RoundTwoArenas(bool choices)
    {
        foreach (string a in Races)
        foreach (string b in Races)
        foreach (int size in new[] { 5, 10, 20 })
        for (int target = 0; target < (choices ? 4 : 3); target++)
        foreach (string test in choices ? new[] { "choice", "balanced" } : new[] { "pure", "larger" })
        foreach (int seat in new[] { 0, 1 })
        {
            int answer = Replies[target] + (choices ? 4 : 0), enemyMix = target + (choices ? 4 : 0);
            var left = Army(a, answer, size);
            int budget = left.Sum(Cost);
            var right = BudgetArmy(b, enemyMix, test == "larger" ? budget * 125 / 100 : budget);
            if (test == "balanced") { answer = 8; left = BudgetArmy(a, answer, budget); }
            if (Math.Abs(right.Sum(Cost) / (double)budget - (test == "larger" ? 1.25 : 1)) > 0.05 ||
                Math.Abs(left.Sum(Cost) / (double)budget - 1) > 0.05) continue;

            int mix = answer;
            yield return () =>
            {
                trace = choices ? new FightTrace() : null;
                string composition = choices ? string.Join(":", Enumerable.Range(0, 4).Select(g => left.Count(k => Group(k) == g))) : "";
                double margin = Battle(a, b, seat, left, right, 7, out int result);
                string row = $"{test},{a},{b},{size},{mix},{enemyMix},{seat},{left.Sum(Cost)},{right.Sum(Cost)},{margin:F6},{result},0";
                return choices ? row + "," + composition + trace.Csv() : row;
            };
        }
    }

    static IEnumerable<Func<string>> PrecisionArenas(int seed, int start, int count)
    {
        foreach (string test in new[] { "pure", "larger" })
        for (int target = 0; target < 3; target++)
        {
            var random = new Random(seed + 101 * target + (test == "larger" ? 2039 : 0));
            int accepted = 0, enemyMix = target, answer = Replies[target];
            while (accepted < start + count)
            {
                string a = Races[random.Next(Races.Length)], b = Races[random.Next(Races.Length)];
                int size = random.Next(8, 24), gap = random.Next(5, 10);
                var left = Army(a, answer, size);
                int budget = left.Sum(Cost);
                var right = BudgetArmy(b, enemyMix, test == "larger" ? budget * 125 / 100 : budget);
                if (Math.Abs(right.Sum(Cost) / (double)budget - (test == "larger" ? 1.25 : 1)) > 0.05)
                    continue;
                int scenario = accepted++;
                if (scenario < start) continue;

                foreach (int seat in new[] { 0, 1 })
                yield return () =>
                {
                    double margin = Battle(a, b, seat, left, right, gap, out int result);
                    return $"{test},{a},{b},{size},{answer},{enemyMix},{seat},{budget},{right.Sum(Cost)},{margin:F6},{result},{scenario}";
                };
            }
        }
    }

    static void RoundTwo(string[] args)
    {
        var shard = args[2].Split('/').Select(int.Parse).ToArray();
        bool matches = args[0] == "round2-matches", choices = args[0] == "round2-choices";
        bool precision = args[0] == "round2-precision";
        if (shard.Length != 2 || shard[1] < 1 || shard[1] > 4 || shard[0] < 0 || shard[0] >= shard[1])
            throw new ArgumentException("Expected shard INDEX/COUNT with at most four shards.");

        if (!matches)
        {
            var load = FirstMatchMaps.TextSource;
            FirstMatchMaps.TextSource = f => Flat(load(f));
        }
        var onlyPairs = matches && args.Length > 6 ? args[6].Split(',').ToHashSet() : null;
        var cases = (matches ? RoundTwoMatches(int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5]), onlyPairs)
            : precision ? PrecisionArenas(int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5]))
            : RoundTwoArenas(choices))
            .Where((_, i) => i % shard[1] == shard[0]).ToArray();

        Console.WriteLine(matches
            ? "table,raceA,raceB,panel,scenario,seatA,planA,planB,winner,ticks"
            : "table,test,raceA,raceB,size,mixA,mixB,seatA,costA,costB,margin,result,scenario"
                + (choices ? ",compositionA,firstAttacker,firstTarget,firstContactsA" : ""));
        foreach (var table in args[1] == "all" ? Tables() : args[1].Split(','))
        {
            liveRules = table == "live";
            roundTwo = liveRules ? null : new CounterTable(table);
            foreach (var run in cases) Console.WriteLine(table + "," + run());
        }
    }
}
