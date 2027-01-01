using System;
using System.IO;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static partial class Program
{
    static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static void Run(string[] args)
    {
        FirstMatchMaps.TextSource = file => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Maps", file + ".txt"));
        if (args.Length == 1 && args[0] == "--tick-cost") { MeasureTickCost(); return; }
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
        if (args.Length > 0 && args[0] == "--campaign") FirstMatchFixtureVerifier.RunCampaignCurve(args);
        else if (args.Length == 4 && args[0] == "--hard-run")
            FirstMatchFixtureVerifier.RunHardCampaignCase(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]));
        else if (args.Length == 2 && args[0] == "--keepsakes")
        {
            var keys = new StringBuilder();
            FirstMatchFixtureVerifier.VerifyKeepsakes(keys, Path.GetFullPath(args[1]));
            Console.WriteLine("MISSION_OK" + keys);
        }
        else if (args.Length > 0 && args[0] == "--opening-campaign") OpeningCampaign.Run(args);
        else if (args.Length > 0 && args[0] == "--random-missions") FirstMatchFixtureVerifier.RunRandomMissions(args.Skip(1).ToArray());
        else if (args.Length > 0 && args[0] == "--save-storm") FirstMatchFixtureVerifier.RunSaveStorm(args.Skip(1).ToArray());
        else if (args.Length == 1 && args[0] == "--save-growth") FirstMatchFixtureVerifier.MeasureSaveGrowth();
        else if (args.Length == 1 && args[0] == "--campaign-row")
        {
            var keys = new StringBuilder();
            FirstMatchFixtureVerifier.VerifyCampaignRow(keys);
            Console.WriteLine("MISSION_OK" + keys);
        }
        else if (args.Length > 0 && args[0] == "--opening-fixtures") FirstMatchFixtureVerifier.RunOpeningFixtures();
        else if (args.Length == 1 && args[0] == "--middle-rehearsal") MiddleCampaign.Rehearse();
        else if (args.Length == 1 && args[0] == "--middle-fixtures") FirstMatchFixtureVerifier.RunMiddleFixtures();
        else if (args.Length > 0 && args[0] == "--middle-campaign") OpeningCampaign.Run(args, middle: true);
        else if (args.Length > 0 && args[0] == "--mission-one") RunMissionOne(args);
        else if (args.Length == 1 && args[0] == "--mission-one-fixture") FirstMatchFixtureVerifier.RunMissionOneFixture();
        else if (args.Length > 0 && args[0] == "--finale") FinaleLab.Run(args);
        else if (args.Length > 0 && args[0] == "--finale-director") FinaleLab.Direct(args);
        else if (args.Length == 1 && args[0] == "--finale-fixtures") FirstMatchFixtureVerifier.RunFinaleFixtures();
        else if (args.Length > 0 && args[0] == "--mission-six") FirstMatchFixtureVerifier.RunMissionSix(args);
        else if (args.Length == 1 && args[0] == "--mission-six-fixture") FirstMatchFixtureVerifier.RunMissionSixFixture();
        else if (args.Length == 2 && args[0] == "--stall-search") RunStallSearch(int.Parse(args[1]));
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

    public static void RunOpeningFixtures()
    {
        var keys = new StringBuilder();
        VerifyManyCampaigns(keys);
        VerifyMission01(keys);
        VerifyMission02(keys);
        VerifyMission03(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunFinaleFixtures()
    {
        var keys = new StringBuilder();
        VerifyMission07(keys);
        VerifyMission08(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunMiddleFixtures()
    {
        var keys = new StringBuilder();
        VerifyMission04(keys);
        VerifyMission05(keys);
        VerifyMission06(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunMissionOneFixture()
    {
        var keys = new StringBuilder();
        VerifyMission01(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunMissionSixFixture()
    {
        var keys = new StringBuilder();
        VerifyMission06(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }

    public static void RunMissionSix(string[] args)
    {
        int variants = args.Length > 1 ? int.Parse(args[1]) : 7;
        if (variants < 1) throw new ArgumentOutOfRangeException(nameof(variants));
        foreach (int player in new[] { 0, 1, 2 })
        foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var runs = Enumerable.Range(0, variants).Select(v => PlayMission06(difficulty, player, v, reload: false)).ToArray();
            int wins = runs.Count(r => r.state.outcome == "Victory");
            int stalled = runs.Count(r => r.state.outcome == "");
            string label = new[] { "New", "Average", "Good" }[player];
            Console.WriteLine(FormattableString.Invariant(
                $"{label} {difficulty} {wins}/{variants} ({stalled} stalled), {runs.Average(r => r.state.tick) / MissionScript.Second:F1}s, Nera {runs.Average(r => r.heroPercent):F1}%, soldiers lost {runs.Average(r => r.soldiersLost):F2}, villagers lost {runs.Average(r => r.villagersLost):F2}"));
            if (stalled > 0)
            {
                var s = runs.First(r => r.state.outcome == "").state;
                Console.WriteLine("  Goals " + string.Join(",", s.mission.goals) + " fired " + string.Join(",", s.mission.fired));
                Console.WriteLine("  Party " + string.Join("; ", s.units.Where(u => u.team == 0).Select(u =>
                    $"{u.kind} {u.x},{u.y} -> {u.targetX},{u.targetY} {u.order}")));
            }
        }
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
                int attempts = mission.id == Mission07.Def.id || mission.id == Mission08.Def.id ? 1 : variants;
                for (int variant = 0; variant < attempts; variant++)
                {
                    string result = mission.id switch
                    {
                        "c1-01" => PlayMission01(difficulty, variant + 1, false, Mission01Player.Road).Outcome,
                        "c1-02" => PlayMission02(difficulty, 2, variant + 1).Outcome,
                        Mission03.Id => PlayMission03(difficulty, Mission03Player.Good(variant)).outcome,
                        "c1-04" => PlayLongNight(difficulty, variant),
                        "c1-05" => PlayEmptyCamp(difficulty, variant),
                        Mission06.Id => PlayMission06(difficulty, 2, variant, reload: false).state.outcome,
                        "c1-07" => PlayNarrows(difficulty, 2, reload: false, trace: null).outcome,
                        "c1-08" => PlayIronbreak(difficulty, 2, reload: false).outcome,
                        _ => throw new InvalidOperationException("No scripted player for " + mission.id)
                    };
                    if (result == "Victory") wins++;
                }
                Console.WriteLine($"{mission.id} {difficulty} Good {wins}/{attempts} victories");
                True(wins > 0, mission.id + " " + difficulty);
            }
        }
        VerifyMission01(keys);
        VerifyMission02(keys);
        VerifyMission03(keys);
        VerifyMission04(keys);
        VerifyMission05(keys);
        VerifyMission06(keys);
        VerifyMission07(keys);
        VerifyMission08(keys);
        Console.WriteLine("MISSION_OK" + keys);
    }
    static string PlayLongNight(string difficulty, int variant, Func<MatchState, MatchState> saveCheck = null)
    {
        var match = FirstMatchSimulation.NewMission(Mission04.Def.id, difficulty: difficulty);
        var player = new Mission04Player("good", variant);
        if (saveCheck != null) match = saveCheck(match);
        while (match.outcome == "" && match.tick < 650 * MissionScript.Second)
        {
            player.Tick(match);
            FirstMatchSimulation.Step(match);
            if (saveCheck != null) match = saveCheck(match);
        }
        return match.outcome;
    }

    // One army, public orders, and targets limited to visible enemies.
    public static string PlayEmptyCamp(string difficulty, int variant, Action<MatchState> each = null, bool useSkills = true, Func<MatchState, MatchState> saveCheck = null)
    {
        var match = FirstMatchSimulation.NewMission(Mission05.Def.id, difficulty: difficulty);
        var route = new[] { new Cell(30, 15), new Cell(65, 32), new Cell(92, 54), new Cell(100, 57) };
        int leg = 0;
        int cadence = (useSkills ? 35 : 60) + variant;
        void Step()
        {
            FirstMatchSimulation.Step(match);
            if (saveCheck != null) match = saveCheck(match);
            each?.Invoke(match);
        }
        if (saveCheck != null) match = saveCheck(match);
        each?.Invoke(match);
        for (; match.outcome == "" && match.tick < (useSkills ? 30 : 26) * 60 * MissionScript.Second; Step())
        {
            if (match.tick % cadence != 0) continue;
            var workers = match.units.Where(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsWorker(u.kind)).ToArray();
            foreach (var worker in workers.Where(w => w.order == "Idle"))
                FirstMatchSimulation.Issue(match, 0, worker.id, "Gather", worker == workers[0] ? 1 : 0, 0, 0);

            var army = match.units.Where(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.Of(u.kind).IsUnit && !FirstMatchRaces.IsWorker(u.kind)).ToArray();
            var hero = army.FirstOrDefault(u => u.kind == FirstMatchRaces.AldrenTheWarden);
            var hall = FirstMatchScout.Hall(match, 0);
            if (hero == null && hall != null && hall.queued == 0)
                FirstMatchTroops.Train(match, 0, hall.id, FirstMatchRaces.AldrenTheWarden, out _);
            foreach (var producer in match.buildings.Where(b => b.team == 0 && b.hp > 0 && b.queued == 0).ToArray())
            {
                string kind = producer.kind switch
                {
                    "Barracks" when hero != null && army.Length < 25 => "Footman",
                    "Archery Range" when hero != null && army.Length < 25 => "Archer",
                    _ => null
                };
                if (kind == null) continue;
                FirstMatchTroops.Train(match, 0, producer.id, kind, out string reason);
                if (reason == FirstMatchTroops.TrainPopulation)
                {
                    var builder = workers.FirstOrDefault(w => w.order != "Build");
                    if (builder != null)
                        foreach (var site in new[] { new Cell(10, 4), new Cell(12, 3), new Cell(14, 3), new Cell(16, 3), new Cell(10, 10), new Cell(12, 11) })
                            if (FirstMatchSimulation.TryBuild(match, 0, builder.id, "Farm", site.x, site.y, out _) == "") break;
                }
            }

            bool withdrawing = hero != null && hero.hp * 3 < FirstMatchProgression.MaxHp(match, hero);
            if (withdrawing)
            {
                FirstMatchSimulation.Issue(match, 0, hero.id, "Move", 65, 32, 0);
                army = army.Where(u => u != hero).ToArray();
            }
            var front = withdrawing ? army.FirstOrDefault() : hero ?? army.FirstOrDefault();
            if (front == null) continue;
            int Distance(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));
            var enemy = match.units.Concat(match.buildings)
                .Where(u => u.team == 1 && u.hp > 0 && Distance(front, u.x, u.y) <= 8 && FirstMatchTerrain.Fog(match, u.x, u.y) == 2)
                .OrderBy(u => FirstMatchRaces.Of(u.kind).IsBuilding).ThenBy(u => Distance(front, u.x, u.y)).FirstOrDefault();

            if (enemy != null)
            {
                if (useSkills && hero != null && Distance(hero, enemy.x, enemy.y) <= 3)
                {
                    FirstMatchKits.TryLearn(match, 0, FirstMatchKits.ShoulderCharge, out _);
                    FirstMatchKits.TryLearn(match, 0, FirstMatchKits.RallyingHorn, out _);
                    FirstMatchHeroes.TryCast(match, 0, hero.id, hero.x, hero.y, out _);
                    FirstMatchKits.TryCast(match, 0, hero.id, FirstMatchKits.RallyingHorn, hero.x, hero.y, out _);
                }
                foreach (var soldier in army)
                    if (soldier.order != "Attack" || soldier.work != enemy.id)
                        FirstMatchSimulation.Issue(match, 0, soldier.id, "Attack", enemy.x, enemy.y, enemy.id);
                if (match.mission.goals[0] == (int)MissionGoalState.Done && hero != null)
                    FirstMatchSimulation.Issue(match, 0, hero.id, "Move", 101, 57, 0);
                continue;
            }

            if (leg < route.Length - 1 && Distance(front, route[leg].x, route[leg].y) <= 4 && army.Length >= 15) leg++;
            if (leg == route.Length - 1 && match.mission.goals[0] == (int)MissionGoalState.Done && hero != null)
                FirstMatchSimulation.Issue(match, 0, hero.id, "Move", 101, 57, 0);
            var destination = route[leg];
            var moving = army.Where(u => u.order != "Advance" && Distance(u, destination.x, destination.y) > 1)
                .Select(u => u.id).ToArray();
            if (moving.Length != 0)
                FirstMatchSimulation.IssueGroup(match, 0, moving, "Advance", destination.x, destination.y, out _);
        }
        return match.outcome;
    }
}

namespace AshAndIron.Game
{
    static class FirstMatchOrcShowcase
    {
        public static MatchSetup SeatOverride(MatchSetup setup) => setup;
    }

    static class FirstMatchMapSource
    {
        // Program already installed the disk-backed map reader.
        public static void Install() { }
    }
}

namespace UnityEngine
{
    static class Application
    {
        public static string dataPath => AppContext.BaseDirectory;
    }

    static class PlayerPrefs
    {
        public static void Save() => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
        public static bool HasKey(string key) => throw new NotSupportedException();
        public static string GetString(string key, string fallback = "") => throw new NotSupportedException();
        public static void DeleteKey(string key) => throw new NotSupportedException();
    }

    // The real MatchSaveStore runs in this lab. Substitute only Unity's JSON library.
    static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions Options =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        static readonly System.Text.Json.JsonSerializerOptions WriteOptions =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true, Converters = { new UnitFields() } };

        sealed class UnitFields : System.Text.Json.Serialization.JsonConverter<MatchUnit>
        {
            public override MatchUnit Read(ref System.Text.Json.Utf8JsonReader reader, Type type,
                System.Text.Json.JsonSerializerOptions options) => throw new NotSupportedException();

            public override void Write(System.Text.Json.Utf8JsonWriter writer, MatchUnit value,
                System.Text.Json.JsonSerializerOptions options) =>
                System.Text.Json.JsonSerializer.Serialize(writer, SerializedFields(value), options);
        }

        public static string ToJson(object value) =>
            System.Text.Json.JsonSerializer.Serialize(SerializedFields(value), WriteOptions);

        static System.Collections.Generic.Dictionary<string, object> SerializedFields(object value)
        {
            var fields = new System.Collections.Generic.Dictionary<string, object>();
            foreach (var field in value.GetType().GetFields())
                if (!field.IsStatic && !field.IsNotSerialized) fields.Add(field.Name, field.GetValue(value));
            return fields;
        }

        public static T FromJson<T>(string text) => System.Text.Json.JsonSerializer.Deserialize<T>(text, Options);

        public static void FromJsonOverwrite(string text, object target)
        {
            using var json = System.Text.Json.JsonDocument.Parse(text);
            foreach (var field in target.GetType().GetFields())
                if (!field.IsStatic && !field.IsNotSerialized && json.RootElement.TryGetProperty(field.Name, out var value))
                    field.SetValue(target, System.Text.Json.JsonSerializer.Deserialize(value.GetRawText(), field.FieldType, Options));
        }
    }
}
#endif
