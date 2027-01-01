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
            var keys = new System.Text.StringBuilder();
            VerifyOldSaves(keys);
            VerifyLegacyRallyCleanup(skirmish);
            VerifyBoundedReplay();
            Console.WriteLine("SAVE_GROWTH_OK" + keys + " legacy_rally_cleanup=1 replay_limit=1");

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

    static void VerifyLegacyRallyCleanup(MatchState state)
    {
        var hall = state.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        state.rally.entries.Add(new RallyEntry { building = state.nextId - 1 });
        state.rally.entries.Add(new RallyEntry { building = hall.id, x = hall.x, y = hall.y });
        string rawState = UnityEngine.JsonUtility.ToJson(state);
        string legacy = rawState.Substring(0, rawState.Length - 1) +
            ",\"armyRally\":{\"on\":true,\"seen\":[" + hall.id + "," + (state.nextId - 1) +
            "," + hall.id + "],\"own\":[" + hall.id + "," + (state.nextId - 1) + "]}}";
        var loaded = MatchSaveStore.Parse(legacy);
        True(MatchSaveStore.IsValid(loaded), "legacy rally loads");
        Equal(hall.id, loaded.armyRally.seen.Single(), "legacy rally keeps the live seen ID once");
        Equal(hall.id, loaded.armyRally.own.Single(), "legacy rally keeps the live override");
        Equal(hall.id, loaded.rally.entries.Single().building, "legacy producer rally keeps the live Hall");
    }

    static void VerifyBoundedReplay()
    {
        var record = new MatchRecorder(new MatchSetup(), FirstMatchSettings.Defaults());
        var command = new MatchCommand { tick = 1 };
        record.Record(command);
        command.tick = 2;
        for (int i = 0; i < MatchRecorder.CommandLimit; i++) record.Record(command);
        command.tick = 3;
        record.Record(command);
        Equal(1, record.Count, "replay keeps only complete ticks at the limit");
        var hashes = new List<string>();
        Equal("", MatchReplayer.Run(record.ToText(4), hashes, out int accepted, out int rejected),
            "bounded replay still runs");
        True(hashes.Last().StartsWith("final:2:") && accepted + rejected == 1, "bounded replay ends before its first omitted tick");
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
            if (label == "skirmish")
            {
                Equal(0, loaded.armyRally.seen.Count + loaded.armyRally.own.Count + loaded.rally.entries.Count,
                    "no rallies retained for previously destroyed producers");
                True(bytes <= firstBytes + 1024, "skirmish save size remains near its initial size");
            }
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
