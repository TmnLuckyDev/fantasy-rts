using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-457 and AI-458: recruit order, Easy for new players, the in-match MENU, the end screen
{
    public static void RunQuickWins() { var k = new StringBuilder(); VerifyQuickWins(k); Debug.Log("AI457_QUICK_WINS_SUCCEEDED" + k); } // quick entry

    static void VerifyQuickWins(StringBuilder keys)
    {
        var logged = Debug.unityLogger.filterLogType; // the orders of these stages are not new pins
        var sound = FirstMatchSoundRules.Level;
        try
        {
            Debug.unityLogger.filterLogType = LogType.Warning;
            QuickRecruitOrder(); QuickEasyDefault(); QuickMatchMenu(); QuickResult();
        }
        finally { Debug.unityLogger.filterLogType = logged; FirstMatchSoundRules.Level = sound; }
        keys.Append(" recruit_order=1 easy_default=1 match_menu=1 result_best=1");
    }

    static void QuickRecruitOrder()
    {
        int Group(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r == Role.Vanguard || r == Role.Pathfinder ? 3 : r == Role.Worker || r == Role.Scout || r == Role.Transport || r == Role.Warship ? 2 : r == Role.Siege ? 1 : 0; }
        var views = new[] { FirstMatchHud.Compute(360, 640, new Rect(0, 0, 360, 640)), FirstMatchHud.Compute(720, 1280, new Rect(0, 0, 720, 1280), 2f) };
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race }); s.bank[0] = 5000; s.bank[1] = 5000;
            var rows = FirstMatchRecruit.Rows(s, p => new string[0]);
            for (int i = 1; i < rows.Count; i++)
            {
                var a = rows[i - 1].kind; var b = rows[i].kind;
                True(Group(a) < Group(b) || Group(a) == Group(b) && FirstMatchTroops.GoldCost(a) + FirstMatchTroops.UnitWood(a) <= FirstMatchTroops.GoldCost(b) + FirstMatchTroops.UnitWood(b), "recruit_order: " + a + " before " + b);
            }
            int ranged = rows.FindIndex(r => r.kind == FirstMatchRaces.Kind(race, Role.Ranged));
            foreach (var h in views) True(ranged >= 0 && FirstMatchRecruit.Row(h, ranged, 0).yMax <= FirstMatchRecruit.Layout(h).Body.yMax, "recruit_order: " + race + "'s archer is visible at 360x640 without scrolling (row " + ranged + ")");
        }
        var t = FirstMatchSimulation.NewMatch(); var worker = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Worker);
        string Locked(string kind) => FirstMatchRecruit.Rows(t, p => new string[0]).Find(r => r.kind == kind).locked;
        t.bank[0] = 5000; Equal("", Locked(worker), "recruit_order: a worker can be trained at the start");
        t.bank[0] = 0; Equal("Not enough gold", Locked(worker), "recruit_order: no gold");
        t.bank[0] = 5000; t.used[0] = FirstMatchSimulation.PopulationLimit(t, 0); Equal("Population full", Locked(worker), "recruit_order: no room");
        Equal("Needs " + FirstMatchRaces.Barracks, Locked(FirstMatchRaces.Footman), "recruit_order: the missing building is the reason first");
    }

    static void QuickEasyDefault()
    {
        var store = new MemorySetupStore();
        Equal(MatchSetup.Easy, new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null).Choice.difficulty, "easy_default: a new player starts on Easy");
        foreach (var chosen in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            FirstMatchSetup.Store(store, new MatchSetup { difficulty = chosen });
            Equal(chosen, FirstMatchSetup.Load(store).difficulty, "easy_default: a stored " + chosen + " is kept");
        }
    }

    static void QuickMatchMenu()
    {
        using var p = new InputProbe(FirstMatchSimulation.NewMatch());
        bool Paused() => p.Get<bool>("pausedState");
        void Menu(bool open) { p.Set("menuOpen", open); p.Call("MenuPauseUpkeep"); }
        var flow = new FirstMatchFlow(new MemorySetupStore(), new FakeProbe(), () => p.Call("NewStateWithoutSaving"), () => { }, () => p.Get<MatchState>("state"));
        flow.SetupVisible = false; p.Set("flow", flow);
        Menu(true); True(Paused(), "match_menu: a solo match stands still under MENU");
        p.Call("RefreshCard"); True(p.Get<CommandCard>("card").State != "paused", "match_menu: the card under the menu does not change");
        Menu(false); True(!Paused(), "match_menu: and runs on when the menu closes");
        p.Set("pausedState", true); Menu(true); Menu(false); True(Paused(), "match_menu: a match paused before stays paused");
        Menu(true); p.Call("MenuItem", "RESUME"); True(!Paused() && !p.Get<bool>("menuOpen"), "match_menu: RESUME closes the menu and runs the match");

        FirstMatchSoundRules.Level = FirstMatchSoundRules.Low; Menu(true);
        p.Call("MenuItem", "SOUND"); Equal("SOUND: OFF", FirstMatchSoundRules.SwitchLabel, "match_menu: SOUND switches off");
        p.Call("MenuItem", "SOUND"); Equal(FirstMatchSoundRules.Low, FirstMatchSoundRules.Level, "match_menu: and back to the level it had");
        True(p.Get<bool>("menuOpen") && Paused(), "match_menu: SOUND keeps the menu open");

        p.Call("MenuItem", "HOW"); True(flow.MatchHowVisible && flow.Blocking && Paused(), "match_menu: HOW TO PLAY covers the paused match");
        True(flow.Back(Time.unscaledTime + 1f) && !flow.MatchHowVisible && p.Get<bool>("menuOpen"), "match_menu: Back returns to the menu");
        Equal("MAIN MENU", (string)p.Ret("MenuLabel", "NEW"), "match_menu: the way out is named MAIN MENU");
        Menu(false); p.Call("NewStateWithoutSaving"); True(flow.SetupVisible && flow.CanReturn && !Paused(), "match_menu: leaving shows the main menu and keeps the match"); // the MENU item itself also saves, which a fixture must not

        int steps = 0; foreach (var line in FirstMatchSetupScreen.HowLines) { if (line.Contains("1.") || line.Contains("2.") || line.Contains("3.") || line.Contains("4.")) steps++; True(!line.ToLowerInvariant().Contains("farm"), "match_menu: no farm hint"); }
        Equal(4, steps, "match_menu: a four-line opening order");
        var h = FirstMatchHud.Compute(360, 640, new Rect(0, 0, 360, 640));
        True(FirstMatchSetupScreen.ComputeHow(h).Bottom <= h.Height, "match_menu: HOW TO PLAY fits at 360x640");
    }

    static void QuickResult()
    {
        var store = new MemorySetupStore(); MatchState state = null; FirstMatchFlow flow = null;
        flow = new FirstMatchFlow(store, new FakeProbe(), () => state = FirstMatchSetup.Start(flow.Choice, flow.StartSettings, out _), () => { }, () => state);
        string Line(string outcome, int tick, bool online = false) { state.outcome = outcome; state.tick = tick; return FirstMatchResultScreen.TimeLine(store, state, online, out _); }
        float now = 1f;
        foreach (var map in FirstMatchSetup.Maps)
        {
            True(flow.SelectMap(map), "result_best: " + map); flow.Show(); True(flow.Play(now += 1f), "result_best: start " + map);
            Equal("Time 10:00  ·  New best!", Line("Victory", 12000), "result_best: a first win on standard rules is the best on " + map);
        }
        Equal("Time 11:00  ·  Best win 10:00", Line("Victory", 13200), "result_best: a slower win");
        Equal("Time 1:05  ·  Best win 10:00", Line("Defeat", 1300), "result_best: a defeat never sets it");
        Equal("Time 9:00", Line("Victory", 10800, true), "result_best: online shows the time only");
        Equal("Time 9:00  ·  New best!", Line("Victory", 10800), "result_best: a faster win");
        var key = FirstMatchResultScreen.BestKey(FirstMatchSettings.SettingsOf(state).map, FirstMatchRaces.SetupOf(state).difficulty);
        foreach (var broken in new[] { "abc", "-5", "99999999999999" }) { store.Set(key, broken); Equal("Time 9:00", Line("Defeat", 10800), "result_best: broken data reads as none: " + broken); }
        state.settings.populationCap = 20; Equal("Time 1:00", Line("Victory", 1200), "result_best: changed rules set no best");

        flow.Choice.difficulty = MatchSetup.Hard; flow.Show(); True(flow.Play(now += 1f), "result_best: a Hard match");
        flow.SetupVisible = false;
        state.outcome = "Victory"; True(flow.Easier == null, "result_best: nothing easier is offered after a win");
        state.outcome = "Defeat"; Equal(MatchSetup.Normal, flow.Easier, "result_best: Hard offers Normal");
        True(flow.PlayEasier(now += 1f) && state.outcome == "" && FirstMatchRaces.SetupOf(state).difficulty == MatchSetup.Normal, "result_best: and starts it");
        state.outcome = "Defeat"; flow.SetupVisible = false; True(flow.PlayEasier(now += 1f) && FirstMatchRaces.SetupOf(state).difficulty == MatchSetup.Easy, "result_best: Normal offers Easy");
        state.outcome = "Defeat"; True(flow.Easier == null, "result_best: Easy has no easier step");

        foreach (var px in new[] { new Vector2(360, 640), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y)); var l = FirstMatchResultScreen.Compute(h, false, default, true);
            True(l.Easier.height * h.Scale >= 47.99f && !l.Easier.Overlaps(l.PlayAgain) && !l.Easier.Overlaps(l.Menu) && l.Bottom <= h.Height, "result_best: the easier button fits at " + px);
            True(LabelFits(FirstMatchResultScreen.EasierLabel(MatchSetup.Normal), l.Easier, FirstMatchHud.FontUnits(h.CssScale)) && LabelFits("Time 99:59  ·  Best win 99:59", l.Time, FirstMatchHud.FontUnits(h.CssScale)), "result_best: the labels fit at " + px);
        }
    }
}
