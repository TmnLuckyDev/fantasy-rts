using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void PracticeExitAndEasyHandoff(StringBuilder keys)
    {
        const string incomeKey = "AshAndIron.Hud.Income.v1", recordKey = "ai.recordSession";
        var income = PlayerPrefs.GetString(incomeKey, "");
        bool hadIncome = PlayerPrefs.HasKey(incomeKey), hadRecorder = PlayerPrefs.HasKey(recordKey);
        int recorder = PlayerPrefs.GetInt(recordKey, 0);
        string directory = Path.Combine(Path.GetTempPath(), "ash-practice-exit-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "solo.json");
        var root = new GameObject("AI-107c practice exit");
        root.SetActive(false);
        try
        {
            PlayerPrefs.SetInt(recordKey, 0);
            var runtime = root.AddComponent<FirstMatchRuntime>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FirstMatchRuntime);
            void Set(string name, object value) => type.GetField(name, flags).SetValue(runtime, value);
            object Get(string name) => type.GetField(name, flags).GetValue(runtime);
            void Call(string name, params object[] args) => type.GetMethod(name, flags).Invoke(runtime, args);
            MatchState State() => (MatchState)Get("state");
            Set("savePathOverride", path);
            var store = new MemorySetupStore();
            var probe = new FileSaveProbe(path);
            bool failLaunch = false;
            var flow = new FirstMatchFlow(store, probe, () => { if (!failLaunch) Call("NewMatch"); }, () => { }, State);
            Set("flow", flow);
            var old = FirstMatchSetup.Start(new MatchSetup(), out _);
            MatchSaveStore.Save(path, old);
            old.tick = 8;
            MatchSaveStore.Save(path, old);
            byte[] current = File.ReadAllBytes(path), previous = File.ReadAllBytes(path + ".previous");
            void SameSaves(string action)
            {
                True(current.SequenceEqual(File.ReadAllBytes(path)), action + " keeps current bytes");
                True(previous.SequenceEqual(File.ReadAllBytes(path + ".previous")), action + " keeps previous bytes");
            }
            void Complete()
            {
                var lesson = State();
                lesson.stats.gathered[0]++;
                lesson.heroes.cry[0] = lesson.tick + 100;
                Producer(lesson, lesson.nextId++, 0, FirstMatchRaces.Barracks, 11, 14);
                for (int i = 0; i < FirstMatchGoal.Practice.FootmenNeeded; i++)
                    FirstMatchSimulation.Add(lesson, lesson.nextId++, 0, FirstMatchRaces.Footman, 12 + i, 15, 50);
                FirstMatchGoal.EnemyHall(lesson).hp = 0;
                Call("Tick");
                True(runtime.PracticeLessonComplete && (bool)Get("pausedState") && flow.Blocking && !flow.ResultVisible,
                    "the last milestone pauses and blocks gameplay without a normal result");
            }

            True(runtime.StartPractice(), "practice starts from lobby");
            var first = State();
            Call("Save");
            Call("OnApplicationPause", true);
            Call("OnApplicationPause", false);
            True((bool)Get("pausedState") && (bool)Get("menuOpen"), "background pauses until RESUME");
            Call("MenuItem", "RESUME");
            True(!(bool)Get("pausedState"), "practice resumes on request");
            Call("PracticePageVisibility", "hidden");
            True((bool)Get("pausedState"), "pagehide pauses practice");
            Call("PracticePageVisibility", "visible");
            SameSaves("background and pagehide");
            Call("MenuItem", "RESTART PRACTICE");
            True(!ReferenceEquals(first, State()) && State().tick == 0, "restart starts a fresh lesson");
            SameSaves("restart");
            Call("MenuItem", "LEAVE PRACTICE");
            True(flow.SetupVisible && !flow.CanReturn && State() == null && flow.HasSave, "leave returns to the lobby");
            SameSaves("leave");

            True(runtime.StartPractice(), "practice restarts from lobby");
            Complete();
            Call("Save");
            SameSaves("completion");
            True(flow.PlayPracticeEasy(1) && flow.ConfirmVisible, "Easy asks before replacing an unfinished save");
            flow.CancelConfirm();
            True(flow.Blocking && !flow.SetupVisible && runtime.PracticeLessonComplete, "keep save returns to completion");
            SameSaves("keep save");
            failLaunch = true;
            True(flow.PlayPracticeEasy(2) && !flow.Confirm(3), "failed launch is reported");
            True(flow.Blocking && !flow.SetupVisible && runtime.PracticeLessonComplete, "failed launch keeps completion");
            SameSaves("failed launch");
            failLaunch = false;
            True(flow.Back(4) && flow.SetupVisible && State() == null, "completion MENU returns to the lobby");
            SameSaves("completion menu");

            File.WriteAllText(path, "invalid current generation");
            current = File.ReadAllBytes(path);
            True(new FileSaveProbe(path).Peek().Valid, "preview can read a valid previous generation");
            True(runtime.StartPractice(), "practice starts with an invalid current generation");
            Complete();
            True(flow.PlayPracticeEasy(5) && flow.ConfirmVisible, "previous generation also gets confirmation");
            flow.CancelConfirm();
            True(flow.Back(6) && flow.HasSave, "lobby can show the previous generation");
            SameSaves("previous generation preview and keep");

            string map = FirstMatchSetup.Maps.First(m => m != FirstMatchSetup.DefaultMap);
            True(flow.SelectMap(map), "select a non-default lobby map");
            foreach (var race in FirstMatchSetup.Choices)
            {
                True(flow.SelectPlayer(race) && flow.SelectDifficulty(MatchSetup.Hard), "set lobby race and hard difficulty");
                flow.SelectHero(1);
                True(runtime.StartPractice(), "start Human practice for " + race);
                var lesson = State();
                Complete();
                True(flow.PlayPracticeEasy(10 + 3 * FirstMatchRaces.RaceIndex(race)) &&
                    flow.Confirm(11 + 3 * FirstMatchRaces.RaceIndex(race)), "confirm Easy for " + race);
                var launched = State();
                True(launched != null && !ReferenceEquals(lesson, launched) && launched.tick == 0 &&
                    !flow.SetupVisible && !flow.ResultVisible && !(bool)Get("pausedState"), "fresh normal match for " + race);
                var setup = FirstMatchRaces.SetupOf(launched);
                Equal(race, setup.playerRace, "Easy keeps the lobby race");
                Equal(MatchSetup.Easy, setup.difficulty, "Easy applies to the new match");
                Equal(map, launched.settings.map, "Easy keeps the lobby map");
                Equal(1, launched.settings.heroes[0], "Easy keeps the lobby hero");
                Equal(MatchSetup.Hard, flow.Choice.difficulty, "live lobby choice remains Hard");
                Equal(MatchSetup.Hard, FirstMatchSetup.Load(store).difficulty, "saved difficulty remains Hard");
                True(MatchSaveStore.TryLoad(path, out var saved, out var loaded) && loaded == MatchSaveLoadResult.Current,
                    "new Easy match is saved through the normal start");
                Equal(race, FirstMatchRaces.SetupOf(saved).playerRace, "saved match belongs to the new race");
                Equal(MatchSetup.Easy, FirstMatchRaces.SetupOf(saved).difficulty, "save keeps the match's Easy difficulty");
                flow.Show();
            }
            keys.AppendLine("PracticeExitAndEasyHandoff=1");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            if (hadIncome) PlayerPrefs.SetString(incomeKey, income); else PlayerPrefs.DeleteKey(incomeKey);
            if (hadRecorder) PlayerPrefs.SetInt(recordKey, recorder); else PlayerPrefs.DeleteKey(recordKey);
            PlayerPrefs.Save();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
