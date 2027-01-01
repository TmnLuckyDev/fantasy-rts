#if MISSION_FIXTURE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    public static void MeasureSaveGrowth()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ashiron-save-growth-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "skirmish.json");
            var warmup = FirstMatchSimulation.NewMatch();
            for (int i = 0; i < 10; i++) MatchSaveStore.Save(path, warmup);
            var settings = FirstMatchSettings.Defaults();
            settings.map = FirstMatchSettings.IronbreakPass;
            var skirmish = FirstMatchSimulation.NewMatchOnMap(new MatchSetup { computerSeat1 = false }, settings);
            var match = new GrowthSamples("skirmish", path);
            match.Visit(skirmish);
            while (skirmish.tick < 40 * 60 * Second && skirmish.outcome.Length == 0)
            {
                if (skirmish.tick % (10 * Second) == 0)
                {
                    var worker = skirmish.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
                    string error = FirstMatchSimulation.Issue(skirmish, 0, worker.id, "Move",
                        worker.x, worker.y, 0);
                    Equal("", error, "repeated player order succeeds");

                    // Keep the live roster steady while repeatedly destroying rallied producers.
                    var b = new MatchUnit
                    {
                        id = skirmish.nextId++, team = 0, kind = FirstMatchRaces.Barracks,
                        order = "Ready", hp = 100, x = worker.x, y = worker.y,
                    };
                    skirmish.buildings.Add(b);
                    skirmish.armyRally.on = true;
                    skirmish.armyRally.seen.Add(b.id);
                    skirmish.armyRally.own.Add(b.id);
                    skirmish.rally.version = FirstMatchRally.Version;
                    skirmish.rally.entries.Add(new RallyEntry { building = b.id, x = worker.x, y = worker.y });
                    b.hp = 0;
                }
                FirstMatchSimulation.Step(skirmish);
                match.Visit(skirmish);
            }
            Equal(40 * 60 * Second, skirmish.tick, "40 minutes of simulated skirmish");
            match.Finish(skirmish);

            foreach (var mission in FirstMatchMissions.All)
            {
                var samples = new GrowthSamples(mission.id, Path.Combine(folder, mission.id + MatchSaveStore.MissionSuffix));
                MatchState last = null;
                MatchState Visit(MatchState state) => last = samples.Visit(state);
                const string difficulty = MatchSetup.Hard;
                switch (mission.id)
                {
                    case "c1-01": PlayMission01(difficulty, 1, false, Mission01Player.Road, saveCheck: Visit); break;
                    case "c1-02": PlayMission02(difficulty, 2, 1, saveCheck: Visit); break;
                    case "c1-03": PlayMission03(difficulty, Mission03Player.Good(0), saveCheck: Visit); break;
                    case "c1-04": PlayLongNight(difficulty, 0, Visit); break;
                    case "c1-05": PlayEmptyCamp(difficulty, 0, saveCheck: Visit); break;
                    case "c1-06": PlayMission06(difficulty, 2, 1, reload: false, saveCheck: Visit); break;
                    case "c1-07": PlayNarrows(difficulty, 2, reload: false, trace: null, saveCheck: Visit); break;
                    case "c1-08": PlayIronbreak(difficulty, 2, reload: false, saveCheck: Visit); break;
                    default: throw new InvalidOperationException("No scripted player for " + mission.id);
                }
                samples.Finish(last);
                Equal("Victory", last.outcome, mission.id + " reaches victory");
            }
        }
        finally { Directory.Delete(folder, true); }
    }

    sealed class GrowthSamples
    {
        readonly string label, path;
        readonly List<double> timings = new List<double>();
        int lastTick = -1, firstBytes, lastBytes, maxBytes, samples;

        public GrowthSamples(string label, string path) { this.label = label; this.path = path; }

        public MatchState Visit(MatchState state)
        {
            if (state.tick % (30 * Second) == 0 && state.tick != lastTick) Sample(state);
            return state;
        }

        void Sample(MatchState state)
        {
            lastTick = state.tick;
            for (int i = 0; i < 5; i++)
            {
                var clock = Stopwatch.StartNew();
                MatchSaveStore.Save(path, state);
                timings.Add(clock.Elapsed.TotalMilliseconds);
            }
            int bytes = checked((int)new FileInfo(path).Length);
            if (samples++ == 0) firstBytes = bytes;
            lastBytes = bytes;
            maxBytes = Math.Max(maxBytes, bytes);
            True(MatchSaveStore.TryLoad(path, out var loaded, out var result) && result == MatchSaveLoadResult.Current,
                label + " loads the current generation");
            Equal(MatchHash.Compute(state), MatchHash.Compute(loaded), label + " preserves the state hash");
        }

        public void Finish(MatchState state)
        {
            if (lastTick != state.tick) Sample(state);
            timings.Sort();
            Console.WriteLine(FormattableString.Invariant(
                $"{label} tick={state.tick} outcome={state.outcome} samples={samples} bytes={firstBytes}/{lastBytes}/{maxBytes} ms={timings[timings.Count / 2]:F3}/{timings[(timings.Count * 95 - 1) / 100]:F3}/{timings.Last():F3} rally={state.armyRally.seen.Count}/{state.armyRally.own.Count}/{state.rally.entries.Count} hash={MatchHash.Compute(state):x16}"));
        }
    }
}
#endif
