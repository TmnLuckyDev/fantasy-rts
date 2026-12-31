using System;
using System.Diagnostics;
using AshAndIron.Game.Rules;

static partial class Program
{
    static void MeasureTickCost()
    {
        foreach (string map in new[] { FirstMatchSettings.FirstLand, FirstMatchSettings.AshfordOriginal })
        {
            var settings = FirstMatchSettings.Defaults();
            settings.map = map;
            MeasureTicks(map, () => FirstMatchSimulation.NewMatchOnMap(new MatchSetup { difficulty = MatchSetup.Normal }, settings));
        }
#if !TICK_COST_BASELINE
        foreach (var mission in FirstMatchMissions.All)
            MeasureTicks(mission.id, () => FirstMatchSimulation.NewMission(mission.id, difficulty: MatchSetup.Normal));
#endif
    }

    static void MeasureTicks(string name, Func<AshAndIron.Game.MatchState> start)
    {
        const int count = 1000;
        var state = start();
        for (int i = 0; i < count; i++) FirstMatchSimulation.Step(state);
        // Some authored openings lose unattended. Warm the code on a separate match in that case.
        if (state.tick != count || state.outcome.Length != 0) state = start();

        var times = new long[count];
        var bytes = new long[count];
        int first = state.tick + 1;
        ulong trace = 14695981039346656037UL;
        for (int i = 0; i < count; i++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            FirstMatchSimulation.Step(state);
            times[i] = Stopwatch.GetTimestamp() - begin;
            bytes[i] = GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (state.tick != first + i) throw new InvalidOperationException(name + " ended inside the sample.");
            trace = unchecked((trace ^ MatchHash.Compute(state)) * 1099511628211UL);
        }

        Array.Sort(times);
        Array.Sort(bytes);
        double us = 1000000.0 / Stopwatch.Frequency;
        Console.WriteLine(FormattableString.Invariant(
            $"{name,-20} {first}-{state.tick}  {(times[499] + times[500]) * us / 2:F2}/{times[999] * us:F2} us  {(bytes[499] + bytes[500]) / 2.0:F0}/{bytes[999]} B  trace {trace:x16}"));
    }
}
