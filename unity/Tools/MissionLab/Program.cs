using System;
using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static class Program
{
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static void Run(string[] args)
    {
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        if (Array.IndexOf(args, "--trace") >= 0)
        {
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            foreach (string map in new[] { FirstMatchSettings.FirstLand, FirstMatchSettings.AshfordOriginal, FirstMatchSettings.IronbreakPass })
            {
                var settings = FirstMatchSettings.Defaults();
                settings.map = map;
                var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup { difficulty = difficulty }, settings);
                for (int tick = 0; tick <= 12000; tick++)
                {
                    Console.WriteLine($"{difficulty} {map} {tick} {s.tick} {MatchHash.Compute(s):x16}");
                    if (tick < 12000) FirstMatchSimulation.Step(s);
                }
            }
            return;
        }
#if MISSION_FIXTURE
        if (args.Length > 0 && args[0] == "--mission-one") RunMissionOne(args);
        else if (args.Length == 1 && args[0] == "--mission-one-fixture") FirstMatchFixtureVerifier.RunMissionOneFixture();
        else FirstMatchFixtureVerifier.RunMissionFixtures();
#else
        throw new ArgumentException("Trace-only build requires --trace.");
#endif
    }
#if MISSION_FIXTURE
    // Uses the same players as the editor fixture. Times and gaps are simulation seconds.
    static void RunMissionOne(string[] args)
    {
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 100;
        if (seeds < 1) throw new ArgumentOutOfRangeException(nameof(seeds));
        var players = args.Length > 2 ? args[2..] : new[] { "road", "finds", "careless" };
        foreach (string player in players)
        {
            if (player != "road" && player != "finds" && player != "careless")
                throw new ArgumentException("Unknown Mission 1 player: " + player);
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                var route = player == "finds" ? FirstMatchFixtureVerifier.Mission01Player.Finds : FirstMatchFixtureVerifier.Mission01Player.Road;
                int wins = 0, losses = 0, ticks = 0, maxGap = 0, slowest = 0, fastest = int.MaxValue;
                int maxGapAll = 0, overGap = 0;
                for (int seed = 1; seed <= seeds; seed++)
                {
                    var r = FirstMatchFixtureVerifier.PlayMission01(difficulty, seed, player == "careless", route, plain: player == "road");
                    maxGapAll = Math.Max(maxGapAll, r.MaxGap);
                    if (r.MaxGap > 12 * MissionScript.Second) overGap++;
                    if (r.Outcome == "Defeat") losses++;
                    if (r.Outcome != "Victory") continue;
                    wins++;
                    ticks += r.Ticks;
                    fastest = Math.Min(fastest, r.Ticks);
                    slowest = Math.Max(slowest, r.Ticks);
                    maxGap = Math.Max(maxGap, r.MaxGap);
                }
                string time = wins == 0 ? "-" : FormattableString.Invariant($"{ticks / (double)(wins * MissionScript.Second):F1} [{fastest / (double)MissionScript.Second:F1}-{slowest / (double)MissionScript.Second:F1}]");
                Console.WriteLine(FormattableString.Invariant($"{player} {difficulty}: {wins}/{seeds} wins, {losses} losses; mean [range] {time} s; max gap {maxGap / (double)MissionScript.Second:F2} s wins, {maxGapAll / (double)MissionScript.Second:F2} s overall ({overGap} over 12 s)"));
            }
        }
    }
#endif
}

#if MISSION_FIXTURE
public static partial class FirstMatchFixtureVerifier
{
    static void True(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }

    static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected {expected}, got {actual}");
    }

    public static void RunMissionOneFixture()
    {
        var keys = new StringBuilder();
        VerifyMission01(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunMissionFixtures()
    {
        var keys = new StringBuilder();
        VerifyMissionCore(keys);
        VerifyMissionEnemy(keys);
        const int variants = 12;
        foreach (var mission in FirstMatchMissions.All)
        {
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                int wins = 0;
                for (int variant = 0; variant < variants; variant++)
                {
                    string result = mission.id switch
                    {
                        "c1-01" => PlayMission01(difficulty, variant + 1, false, Mission01Player.Road).Outcome,
                        "c1-02" => PlayMission02(difficulty, 2, variant + 1).Outcome,
                        Mission03.Id => PlayMission03(difficulty, Mission03Player.Good(variant)).outcome,
                        _ => throw new InvalidOperationException("No scripted player for " + mission.id)
                    };
                    if (result == "Victory") wins++;
                }
                Console.WriteLine($"{mission.id} {difficulty} Good {wins}/{variants} victories");
                True(wins > 0, mission.id + " " + difficulty);
            }
        }
        VerifyMission01(keys);
        VerifyMission02(keys);
        VerifyMission03(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }
}

namespace AshAndIron.Game
{
    static class FirstMatchMapSource
    {
        // Program already installed the disk-backed map reader.
        public static void Install() { }
    }
}

namespace UnityEngine
{
    static class PlayerPrefs
    {
        public static void Save() => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
    }

    // The real MatchSaveStore runs in this lab. Substitute only Unity's JSON library.
    static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions Options =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true };

        public static string ToJson(object value)
        {
            var fields = new System.Collections.Generic.Dictionary<string, object>();
            foreach (var field in value.GetType().GetFields())
                if (!field.IsStatic && !field.IsNotSerialized) fields.Add(field.Name, field.GetValue(value));
            return System.Text.Json.JsonSerializer.Serialize(fields, Options);
        }

        public static T FromJson<T>(string text) => System.Text.Json.JsonSerializer.Deserialize<T>(text, Options);
    }
}
#endif
