#if MISSION_FIXTURE
using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static class FinaleLab
{
    public static void Direct(string[] args)
    {
        int mission = int.Parse(args[1]);
        int player = args.Length > 2 ? int.Parse(args[2]) : 2;
        string difficulty = args.Length > 3 ? args[3] : MatchSetup.Normal;
        int seed = args.Length > 4 ? int.Parse(args[4]) : 15;
        int lines = 0, lastBeat = 0, maxGap = 0, dead = 0, built = 0, trained = 0;
        var cast = new System.Collections.Generic.HashSet<int>();
        bool signature = false;
        void Observe(MatchState state)
        {
            signature |= FirstMatchHeroes.CooldownLeft(state, 0) > 0;
            for (int i = 0; i < FirstMatchKits.Slots; i++)
                if (state.kits.ready[i] > state.tick)
                    cast.Add(state.kits.skill[i]);
            int count = FirstMatchMissions.LineCount(state);
            int kills = state.stats.enemiesKilled[0] + state.stats.buildingsRazed[0];
            if (lines == count && dead == kills && built == state.stats.buildingsBuilt[0] &&
                trained == state.stats.unitsTrained[0]) return;
            maxGap = Math.Max(maxGap, state.tick - lastBeat);
            lastBeat = state.tick;
            string at = FormattableString.Invariant($"{state.tick / (double)MissionScript.Second:F1}s");
            for (; lines < count; lines++)
            {
                var scene = FirstMatchMissions.SceneAt(state, lines);
                if (scene == null)
                {
                    var line = FirstMatchMissions.Line(state, lines);
                    Console.WriteLine($"{at} {line.Speaker}: {line.Text}");
                }
                else
                    foreach (var line in scene)
                        Console.WriteLine($"{at} closing {line.speaker}: {line.text}");
            }
            if (dead != kills) Console.WriteLine($"{at} enemy losses {kills}");
            if (built != state.stats.buildingsBuilt[0] || trained != state.stats.unitsTrained[0])
                Console.WriteLine($"{at} completed {state.stats.buildingsBuilt[0]} buildings and {state.stats.unitsTrained[0]} recruits");
            dead = kills;
            built = state.stats.buildingsBuilt[0];
            trained = state.stats.unitsTrained[0];
        }

        var result = mission switch
        {
            7 => FirstMatchFixtureVerifier.PlayNarrows(difficulty, player, false, null, seed, Observe, director: true),
            8 => FirstMatchFixtureVerifier.PlayIronbreak(difficulty, player, false, seed: seed, tick: Observe, director: true),
            _ => throw new ArgumentOutOfRangeException(nameof(mission))
        };
        maxGap = Math.Max(maxGap, result.tick - lastBeat);
        Console.WriteLine(FormattableString.Invariant(
            $"{result.outcome} at {result.tick / (double)MissionScript.Second:F1}s; longest gap {maxGap / (double)MissionScript.Second:F1}s; signature {signature}; used {string.Join(",", cast.OrderBy(id => id).Select(id => FirstMatchKits.Table.Skill(id).Name))}; triggers {string.Join(",", result.mission.fired)}"));
    }

    public static void Run(string[] args)
    {
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 30;
        if (seeds < 1 || seeds > 30) throw new ArgumentOutOfRangeException(nameof(seeds));
        int[] missions = args.Length > 2 ? new[] { int.Parse(args[2]) } : new[] { 7, 8 };
        foreach (int mission in missions)
        foreach (int player in new[] { 0, 1, 2 })
        foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            int wins = 0, hero = 0, losses = 0, ticks = 0, maxQuiet = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                int lastBeat = 0, said = 0, casualties = 0, built = 0, trained = 0;
                void Observe(MatchState state)
                {
                    int dead = state.stats.enemiesKilled.Sum() + state.stats.buildingsRazed.Sum();
                    if (said == state.mission.said.Count && casualties == dead &&
                        built == state.stats.buildingsBuilt[0] && trained == state.stats.unitsTrained[0]) return;
                    maxQuiet = Math.Max(maxQuiet, state.tick - lastBeat);
                    lastBeat = state.tick;
                    said = state.mission.said.Count;
                    casualties = dead;
                    built = state.stats.buildingsBuilt[0];
                    trained = state.stats.unitsTrained[0];
                }
                var s = mission == 7
                    ? FirstMatchFixtureVerifier.PlayNarrows(difficulty, player, false, null, seed, Observe)
                    : FirstMatchFixtureVerifier.PlayIronbreak(difficulty, player, false, seed: seed, tick: Observe);
                if (s.outcome == "Victory") wins++;
                if (s.units.Exists(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.AldrenTheWarden)) hero++;
                losses += s.stats.unitsLost[0];
                ticks += s.tick;
                maxQuiet = Math.Max(maxQuiet, s.tick - lastBeat);
                if (seed == 15) Console.WriteLine($"{mission} {player} {difficulty} hash={MatchHash.Compute(s):x16} beats={string.Join(",", s.mission.fired)}");
                if (s.outcome != "Victory")
                {
                    var aldren = s.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
                    Console.WriteLine($"{mission} {player} {difficulty} seed={seed} outcome={s.outcome} " +
                        $"hero={aldren?.x},{aldren?.y} order={aldren?.order} aim={aldren?.targetX},{aldren?.targetY} " +
                        $"beats={string.Join(",", s.mission.fired)}");
                }
            }
            Console.WriteLine(FormattableString.Invariant(
                $"{mission} {player} {difficulty} wins={wins}/{seeds} seconds={ticks / (double)(seeds * MissionScript.Second):F1} hero={hero}/{seeds} lost={losses / (double)seeds:F1} quiet={maxQuiet / (double)MissionScript.Second:F1}"));
        }
    }
}
#endif
