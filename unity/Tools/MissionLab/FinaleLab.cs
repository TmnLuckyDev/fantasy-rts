#if MISSION_FIXTURE
using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static class FinaleLab
{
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
            }
            Console.WriteLine(FormattableString.Invariant(
                $"{mission} {player} {difficulty} wins={wins}/{seeds} seconds={ticks / (double)(seeds * MissionScript.Second):F1} hero={hero}/{seeds} lost={losses / (double)seeds:F1} quiet={maxQuiet / (double)MissionScript.Second:F1}"));
        }
    }
}
#endif
