using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void PracticeOfferIsNewPlayerOnly(StringBuilder keys)
    {
        var store = new MemorySetupStore();
        var probe = new FakeProbe();
        MatchState state = null;
        bool start = false;
        FirstMatchFlow Cold() => new FirstMatchFlow(store, probe,
            () => { if (start) state = new MatchState(); }, () => { }, () => state,
            () => { if (!start) return false; state = FirstMatchSetup.StartPractice(); return true; });

        var flow = Cold();
        True(flow.PracticeOffered, "a fresh lobby offers practice");
        True(!flow.EnterPractice(1) && flow.PracticeOffered && Cold().PracticeOffered, "failed practice entry leaves the offer");
        True(flow.SelectDifficulty(MatchSetup.Hard) && flow.PracticeOffered, "changing a choice keeps the current offer");
        flow.SkipPractice();
        True(!flow.PracticeOffered && !Cold().PracticeOffered, "Skip persists across cold entry");
        start = true;
        True(flow.EnterPractice(2), "practice stays available after Skip");

        store = new MemorySetupStore();
        flow = Cold();
        True(flow.EnterPractice(3) && !flow.PracticeOffered && !Cold().PracticeOffered, "practice entry persists dismissal");

        store = new MemorySetupStore();
        state = null;
        start = false;
        flow = Cold();
        True(!flow.Play(4) && flow.PracticeOffered && Cold().PracticeOffered, "failed solo start leaves the offer");
        start = true;
        True(flow.Play(5) && !Cold().PracticeOffered, "PLAY starts directly and dismisses");

        store = new MemorySetupStore();
        flow = Cold();
        var room = new HeroStubRoom { Setup = new RoomSetup { Map = FirstMatchSetup.DefaultMap } };
        start = false;
        True(!flow.LaunchRoom(room) && Cold().PracticeOffered, "failed room launch leaves the offer");
        start = true;
        True(flow.LaunchRoom(room) && !Cold().PracticeOffered, "entering a running room persists dismissal");

        foreach (var saved in new[] { new SaveInfo { Valid = true }, new SaveInfo { Valid = true, Terminal = true }, new SaveInfo { Corrupt = true } })
        {
            store = new MemorySetupStore();
            probe.Info = saved;
            True(!Cold().PracticeOffered && probe.Preserved == 0, "any save suppresses the offer without moving files");
        }
        probe.Info = default;
        foreach (var key in new[] { "AshAndIron.Setup.MatchSetup", FirstMatchSetup.MapKey, FirstMatchSetup.SettingsKey,
            FirstMatchMedals.Key, FirstMatchMedals.CorruptKey, FirstMatchFlow.HeroKeyPrefix + MatchSetup.Human,
            FirstMatchComfort.TextKey, FirstMatchComfort.ColoursKey, FirstMatchComfort.CalmKey, FirstMatchSoundRules.PrefsKey,
            FirstMatchResultScreen.BestKey(FirstMatchSetup.DefaultMap, MatchSetup.Easy) })
        {
            store = new MemorySetupStore();
            store.Set(key, "");
            True(!Cold().PracticeOffered, "stored history suppresses the offer: " + key);
        }
        keys.Append(" PracticeOfferIsNewPlayerOnly=1");
    }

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
            True((bool)Get("pausedState") && (bool)Get("menuVisible"), "background pauses until RESUME");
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
                launched.tick = 1200;
                launched.outcome = "Victory";
                True(flow.ResultVisible && flow.MedalsFor(launched).Shown.Count > 0 && flow.Medals.Level(race) == 1, "PLAY EASY uses normal Easy medals");
                flow.TimeText(launched);
                Equal(1200, FirstMatchResultScreen.Best(store, map, MatchSetup.Easy), "PLAY EASY sets the Easy best");
                Equal(0, FirstMatchResultScreen.Best(store, map, MatchSetup.Hard), "PLAY EASY leaves the Hard best untouched");
                flow.Show();
            }

            True(runtime.StartPractice(), "practice starts after a real match");
            Set("menuVisible", true);
            Call("MenuPauseUpkeep");
            float now = Mathf.Max(40, Time.unscaledTime + 1);
            True(flow.OpenComfort(now) && (bool)Get("pausedState"), "COMFORT opens from the paused practice menu");
            True(flow.Back(now + 1) && !flow.ComfortVisible && (bool)Get("menuVisible"), "Back from COMFORT keeps the practice menu");
            True(flow.OpenMatchHow(now + 2), "open in-match help");
            Complete();
            True(!flow.MatchHowVisible && !flow.ComfortVisible, "completion closes the open page");
            var completed = State();
            completed.outcome = "Victory";
            string medalsBefore = store.Get(FirstMatchMedals.Key, "");
            True(flow.MedalsFor(completed).Shown.Count == 0 && store.Get(FirstMatchMedals.Key, "") == medalsBefore, "practice cannot award or write medals");
            FirstMatchResultScreen.TimeLine(store, completed, false, out var practiceBest);
            True(!practiceBest && !store.Has(FirstMatchResultScreen.BestKey(completed.settings.map, MatchSetup.Easy)), "practice cannot set a best time");
            keys.Append(" PracticeExitAndEasyHandoff=1");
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
