using System;

using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using R = AshAndIron.Game.Rules.FirstMatchRaces;

static partial class CounterLab
{
    static bool guardTrials;
    static string trialSoldier;
    static int trialBonusTenths;
    static int LiveAdjust(string attacker, string target, int damage) =>
        AshAndIron.QuantumData.SoldierCounters.Adjust(R.RaceIndex(R.OwnerRace(attacker)), (int?)R.RoleOf(attacker) ?? -1, (int?)R.RoleOf(target) ?? -1, damage);

    static void GuardArenas(string[] args)
    {
        var load = FirstMatchMaps.TextSource;
        FirstMatchMaps.TextSource = f => Flat(load(f));
        var shard = args[2].Split('/').Select(int.Parse).ToArray();
        int count = int.Parse(args[5]);
        int seed = int.Parse(args[3]);
        int start = int.Parse(args[4]);

        Console.WriteLine("table,test,raceA,raceB,size,mixA,mixB,seatA,costA,costB,margin,result,scenario");
        foreach (var spec in args[1].Split(','))
        {
            var fields = spec.Split('-');
            string a = fields[0];
            var role = Enum.Parse<Role>(fields[1]);
            trialSoldier = R.Kind(a, role);
            liveRules = fields[2] == "live";
            trialBonusTenths = liveRules ? 0 : (int)(decimal.Parse(fields[2]) * 10);
            foreach (string b in Races)
            foreach ((string test, double ratio) in new[] { ("pure", 1.0), ("larger", 1.25), ("smaller", 0.8) })
            {
                if (args.Length > 6 && test != args[6]) continue;
                var random = new Random(seed + 101 * R.RaceIndex(a) + 2003 * R.RaceIndex(b));
                int accepted = 0;
                while (accepted < start + count)
                {
                    int size = random.Next(8, 24), gap = random.Next(5, 10);
                    var left = Enumerable.Repeat(trialSoldier, size).ToArray();
                    int budget = left.Sum(Cost);
                    var right = BudgetArmy(b, 0, (int)Math.Round(budget * ratio));
                    int rightCost = right.Sum(Cost);
                    double spendRatio = test == "smaller" ? budget / (double)rightCost : rightCost / (double)budget;
                    if (Math.Abs(spendRatio - (test == "pure" ? 1 : 1.25)) > 0.05) continue;
                    int scenario = accepted++;
                    if (scenario < start || scenario % shard[1] != shard[0]) continue;
                    foreach (int seat in new[] { 0, 1 })
                    {
                        double margin = Battle(a, b, seat, left, right, gap, out int result);
                        Console.WriteLine($"{spec},{test},{a},{b},{size},{role},0,{seat},{budget},{rightCost},{margin:F6},{result},{scenario}");
                    }
                }
            }
        }
    }

    static void GuardScripts(string[] args)
    {
        var scripts = new[]
        {
            (MatchSetup.Normal, FirstMatchEasyBot.Skill.Average),
            (MatchSetup.Normal, FirstMatchEasyBot.Skill.Passive),
            (MatchSetup.Hard, FirstMatchEasyBot.Skill.Average),
            (MatchSetup.Hard, FirstMatchEasyBot.Skill.Passive)
        };
        var shard = args[2].Split('/').Select(int.Parse).ToArray();
        Console.WriteLine("table,difficulty,script,offset,winner,ticks");
        foreach (string table in args[1].Split(','))
        {
            liveRules = table == "live";
            roundTwo = liveRules ? null : new CounterTable(table);
            for (int i = shard[0]; i < scripts.Length; i += shard[1])
            foreach (var offset in FirstMatchEasyBot.Offsets)
            {
                var (difficulty, skill) = scripts[i];
                var result = FirstMatchEasyBot.Play(difficulty, skill, offset);
                Console.WriteLine($"{table},{difficulty},{skill},{offset},{result.Outcome},{result.EndTick}");
            }
        }
    }
}
