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
        if (Array.IndexOf(args, "--campaign") >= 0) FirstMatchFixtureVerifier.RunCampaignCurve(args);
        else FirstMatchFixtureVerifier.RunMissionFixtures();
#else
        throw new ArgumentException("Trace-only build requires --trace.");
#endif
    }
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

        public static void FromJsonOverwrite(string text, object target) => throw new NotSupportedException();

        public static T FromJson<T>(string text) => System.Text.Json.JsonSerializer.Deserialize<T>(text, Options);
    }
}
#endif
