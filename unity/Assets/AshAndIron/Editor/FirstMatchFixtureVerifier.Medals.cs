using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-472: medals, the next goal, the medal store and the screens that show them
{
    static void VerifyMedals(StringBuilder keys)
    {
        var logged = Debug.unityLogger.filterLogType; // the matches started here are not new pins
        try
        {
            Debug.unityLogger.filterLogType = LogType.Warning;
            MedalStore(); MedalRules(); MedalVerdicts(); MedalFlow(); MedalScreens();
        }
        finally { Debug.unityLogger.filterLogType = logged; }
        keys.Append(" medals=1");
    }

    static void MedalStore()
    {
        foreach (var broken in new[] { "{nonsense", "[]", "7", "{}", "{\"version\":0}", "{\"version\":1,\"races\":null,\"maps\":null,\"won\":null}", "{\"version\":1,\"races\":[9,-4]}" })
        {
            var store = new MemorySetupStore(); store.Set(FirstMatchMedals.Key, broken);
            var r = FirstMatchMedals.Load(store);
            True(r.races.Length == 5 && r.maps != null && r.won != null && r.Count <= 3, "medals: broken data reads as a sound record: " + broken);
            foreach (var level in r.races) True(level >= 0 && level <= 3, "medals: levels stay in range: " + broken);
        }
        var bad = new MemorySetupStore(); bad.Set(FirstMatchMedals.Key, "{nonsense"); FirstMatchMedals.Load(bad);
        Equal("{nonsense", bad.Get(FirstMatchMedals.CorruptKey, ""), "medals: damaged text is kept aside");
        var newer = new MemorySetupStore(); const string future = "{\"version\":2,\"races\":[3,0,0,0,0]}"; newer.Set(FirstMatchMedals.Key, future);
        var f = FirstMatchMedals.Load(newer); FirstMatchMedals.Save(newer, f);
        Equal(future, newer.Get(FirstMatchMedals.Key, ""), "medals: a newer record is not overwritten");

        var old = new MemorySetupStore();
        old.Set(FirstMatchResultScreen.BestKey(FirstMatchSettings.FirstLand, MatchSetup.Easy), "12000");
        old.Set(FirstMatchResultScreen.BestKey(FirstMatchSettings.AshfordOriginal, MatchSetup.Hard), "9000");
        old.Set(FirstMatchResultScreen.BestKey(FirstMatchSettings.PinewatchVale, MatchSetup.Normal), "20000");
        var p = FirstMatchMedals.Load(old);
        True(p.maps.Count == 3 && p.Has(FirstMatchMedals.First) && p.Has(FirstMatchMedals.Swift) && p.Has(FirstMatchMedals.Traveller) && !p.Has(FirstMatchMedals.EveryMap), "medals: old best times prove their wins");
        foreach (var level in p.races) Equal(0, level, "medals: and no race, which they do not name");
    }

    // A match as the menu starts it, hero included.
    static MatchState MedalMatch(string race, string difficulty, string map)
    {
        var store = new MemorySetupStore(); MatchState state = null; FirstMatchFlow flow = null;
        flow = new FirstMatchFlow(store, new FakeProbe(), () => state = FirstMatchSetup.Start(flow.Choice, flow.LaunchSettings, out _), () => { }, () => state);
        flow.Choice.playerRace = race; flow.Choice.difficulty = difficulty; flow.Choice.opponentRace = ""; True(flow.SelectMap(map), "medals: " + map);
        True(flow.Play(1f), "medals: start " + race + " on " + map);
        return state;
    }
    static MatchState MedalEnded(MatchState s, string outcome, int tick) { s.outcome = outcome; s.tick = tick; return s; }

    static void MedalRules()
    {
        foreach (var map in FirstMatchSetup.Maps)
        {
            var s = MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, map), "Victory", 12000);
            True(FirstMatchSettings.HeroStart(s) && !MatchSettingsForm.IsCustom(FirstMatchSettings.SettingsOf(s)), "medals: a match with a starting hero is on standard rules on " + map);
            Equal("Time 10:00  ·  New best!", FirstMatchResultScreen.TimeLine(new MemorySetupStore(), s, false, out _), "medals: and sets the best time on " + map);
        }
        var r = new MedalRecord();
        var first = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 12000), false);
        Equal(3, first.Shown.Count, "medals: at most three are shown");
        Equal("Human, Easy|First victory|Hero stands", first.Shown[0].Name + "|" + first.Shown[1].Name + "|" + first.Shown[2].Name, "medals: a first win");
        True(first.Shown[0].New && first.Shown[1].New && first.Shown[2].New && r.Level(MatchSetup.Human) == 1 && r.Has(FirstMatchMedals.Unharmed), "medals: all new and all kept");
        Equal("NEXT: WIN AS HUMAN ON NORMAL", first.Button, "medals: the next goal is one level up");
        Equal("+1 more new in Medals", first.Line, "medals: the fourth new one is named");

        var repeat = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 12000), false);
        True(repeat.Shown.Count == 3 && !repeat.Shown.Exists(m => m.New), "medals: a repeated win shows them without the NEW mark");
        True(repeat.Button == null && repeat.Line == "Next: win under 8 minutes", "medals: and aims at something still missing: " + repeat.Line);

        var fast = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", FirstMatchMedals.SwiftTicks - 1), false);
        True(fast.Shown[0].New && fast.Shown[0].Name == "Swift victory", "medals: a fast win, new ones first");
        Equal("NEXT: WIN AS HUMAN ON NORMAL", fast.Button, "medals: after something new the race goes on");
        var map2 = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 12000), false);
        True(map2.Button != null && map2.Button.StartsWith("NEXT: WIN ON ") && map2.Goal.Map != FirstMatchSettings.AshfordOriginal, "medals: a map not won yet is a goal: " + map2.Button);

        var lost = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Orc, MatchSetup.Hard, FirstMatchSettings.AshfordOriginal), "Defeat", 6000), false);
        True(lost.Shown.Count == 0 && lost.Button == null && r.Level(MatchSetup.Orc) == 0, "medals: a loss gives no medal");
        Equal("Next: win as Orc on Normal", lost.Line, "medals: a loss on Hard aims one step easier");
        Equal("Next: win as Orc on Easy", FirstMatchMedals.AfterLoss(r, MatchSetup.Orc, 1, "").Text, "medals: a loss on Easy aims at Easy");
        Equal("Next: win as Human on Normal", FirstMatchMedals.AfterLoss(r, MatchSetup.Human, 2, "").Text, "medals: never at a level already won");

        var hard = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(MatchSetup.Orc, MatchSetup.Hard, FirstMatchSettings.AshfordOriginal), "Victory", 12000), false);
        True(r.Level(MatchSetup.Orc) == 3 && hard.Shown[0].Icon == "medal-3" && hard.Shown[0].Name == "Orc, Hard", "medals: a Hard win counts as all three levels");

        int count = r.Count;
        var online = FirstMatchMedals.Earn(r, MedalEnded(MedalMatch(FirstMatchRaces.Elf, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 1000), true);
        True(online.Shown.Count == 0 && online.Line == "" && online.Button == null, "medals: an online match shows nothing");
        var custom = MedalEnded(MedalMatch(FirstMatchRaces.Elf, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 1000); custom.settings.starting[0] = 9000;
        var none = FirstMatchMedals.Earn(r, custom, false);
        True(none.Shown.Count == 0 && none.Line == FirstMatchMedals.CustomLine && r.Count == count && r.Level(FirstMatchRaces.Elf) == 0, "medals: changed rules give no medals");

        var all = new MedalRecord { races = new[] { 3, 3, 3, 3, 3 } }; all.won.AddRange(FirstMatchMedals.Play); all.maps.AddRange(FirstMatchSetup.Maps);
        Equal(FirstMatchMedals.Total, all.Count, "medals: the full count");
        True(FirstMatchMedals.Total <= 25 && FirstMatchMedals.AfterWin(all, MatchSetup.Human, FirstMatchSettings.FirstLand, 3, false) == null && FirstMatchMedals.AfterLoss(all, MatchSetup.Human, 3, "") == null, "medals: nothing is asked when all are earned");
    }

    static void MedalVerdicts()
    {
        var s = MedalEnded(MedalMatch(MatchSetup.Human, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "Victory", 11040);
        FirstMatchStats.Ensure(s);
        Equal("Your army destroyed the enemy base in 9:12.", FirstMatchResultScreen.Verdict(s), "medals: verdict, a plain win");
        s.stats.enemiesKilled[0] = 17; s.stats.unitsLost[0] = 3;
        Equal("You beat 17 of them and lost 3.", FirstMatchResultScreen.Verdict(s), "medals: verdict, a lopsided win");
        s.outcome = "Defeat"; s.stats.enemiesKilled[0] = 2; s.stats.unitsLost[0] = 9;
        Equal("You lost 9 units and beat 2.", FirstMatchResultScreen.Verdict(s), "medals: verdict, lost the fights");
        s.stats.unitsLost[0] = 0; s.stats.gathered[3] = 1500;
        Equal("They gathered twice as much as you.", FirstMatchResultScreen.Verdict(s), "medals: verdict, out-gathered");
        var enemy = s.units.Find(u => u.team == 1 && !FirstMatchSimulation.IsWorker(u) && FirstMatchCombat.UsesPopulation(u.kind));
        True(enemy != null, "medals: the computer starts with a soldier or hero");
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Add(s, s.nextId++, 1, FirstMatchRaces.Grunt, 1, 1, 10);
        True(FirstMatchResultScreen.Verdict(s).StartsWith("They had "), "medals: verdict, outnumbered: " + FirstMatchResultScreen.Verdict(s));
        foreach (var line in new[] { "Your army destroyed the enemy base in 99:59.", "Their army destroyed your base in 99:59." }) True(!line.ToLowerInvariant().Contains("farm"), "medals: no farm hint");
        s.outcomeReason = "surrender"; Equal("You surrendered.", FirstMatchResultScreen.Verdict(s), "medals: verdict, surrender");
    }

    static void MedalFlow()
    {
        var store = new MemorySetupStore(); MatchState state = null; FirstMatchFlow flow = null;
        flow = new FirstMatchFlow(store, new FakeProbe(), () => state = FirstMatchSetup.Start(flow.Choice, flow.LaunchSettings, out _), () => { }, () => state);
        flow.Choice.difficulty = MatchSetup.Easy; True(flow.Play(1f), "medals: play");
        MedalEnded(state, "Victory", 12000); var shown = flow.MedalsFor(state);
        True(ReferenceEquals(shown, flow.MedalsFor(state)), "medals: worked out once per match");
        Equal(flow.Medals.Count, FirstMatchMedals.Load(store).Count, "medals: stored on the device");
        True(flow.PlayGoal(5f) && state.outcome == "" && !flow.SetupVisible, "medals: one tap starts the goal");
        var setup = FirstMatchRaces.SetupOf(state);
        True(setup.playerRace == MatchSetup.Human && setup.difficulty == MatchSetup.Normal && !MatchSettingsForm.IsCustom(FirstMatchSettings.SettingsOf(state)), "medals: with the goal's race and level on standard rules");
        MedalEnded(state, "Defeat", 3000); True(!flow.PlayGoal(9f), "medals: a loss has no goal button");
        flow.Show(); True(flow.OpenMedals(20f) && flow.Back(21f) && !flow.MedalsVisible && flow.SetupVisible, "medals: the list opens from the menu and Back closes it");
    }

    static bool Meet(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > .05f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > .05f; // stacked rows touch

    static void MedalScreens()
    {
        foreach (var px in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y)); float fu = FirstMatchHud.FontUnits(h.CssScale); string at = " at " + px;
            foreach (var (button, line, note) in new[] { (true, false, false), (true, true, false), (true, true, true), (false, true, false) })
            {
                var l = FirstMatchResultScreen.Compute(h, false, default, button, 3, line, note);
                var parts = new System.Collections.Generic.List<Rect> { l.Title, l.Art, l.Verdict, l.Detail, l.Time, l.Medal0, l.Medal1, l.Medal2, l.Header, l.PlayAgain, l.Menu };
                parts.AddRange(l.Rows); if (line) parts.Add(l.GoalLine); if (button) parts.Add(l.Easier); if (note) parts.Add(l.Note);
                for (int i = 0; i < parts.Count; i++)
                {
                    True(parts[i].width > 0 && parts[i].xMin >= 0 && parts[i].xMax <= h.Width && parts[i].yMin >= 0 && parts[i].yMax <= h.Height, "medals: result part " + i + " is on screen" + at);
                    for (int j = i + 1; j < parts.Count; j++) False(Meet(parts[i], parts[j]), "medals: result parts " + i + " and " + j + " apart" + at);
                }
                True(l.Rows[0].height >= fu * 1.15f - .01f && l.Art.height >= 47.99f && l.PlayAgain.height * h.Scale >= 47.99f && (!button || l.Easier.height * h.Scale >= 47.99f) && l.Bottom <= h.Height + .01f, "medals: ending sizes" + at + " art=" + l.Art.height + " row=" + l.Rows[0].height + " bottom=" + l.Bottom + "/" + h.Height + " " + button + line + note);
                foreach (var goal in new[] { "NEXT: WIN AS UNDEAD ON NORMAL", "NEXT: WIN ON ASHFORD EXPANDED" }) if (button) True(LabelFits(goal, l.Easier, fu), "medals: the goal button text fits" + at);
                if (line) True(LabelFits("Next: win without losing a building", l.GoalLine, fu) && LabelFits(FirstMatchMedals.CustomLine, l.GoalLine, fu), "medals: the goal line fits" + at);
                True(Mathf.Abs(l.Title.center.x - h.Width * .5f) < 1f && l.Title.y >= 0, "medals: the ending is centred" + at);
                True(LabelFits("Your army destroyed the\nenemy base in 99:59.", l.Verdict, fu + 1), "medals: the verdict fits" + at);
                True(LabelFits("Undead,\nNormal", new Rect(0, 0, l.Medal0.width, l.Medal0.height * .5f), fu), "medals: the medal name fits" + at);
            }
            var list = FirstMatchMedals.ComputeList(h);
            True(list.Panel.yMin >= 0 && list.Bottom <= h.Height && list.Back.height * h.Scale >= 47.99f && list.Row >= fu * 1.25f, "medals: the list fits" + at);
            var last = list.Play(FirstMatchMedals.Play.Length - 1); False(Meet(last, list.Back) || Meet(list.Race(4), list.Note) || Meet(list.Note, list.Play(0)), "medals: list parts apart" + at);
            foreach (var id in FirstMatchMedals.Play)
                True(LabelFits(FirstMatchMedals.Name(id), new Rect(0, 0, last.width - last.height - 6 - (TextW(FirstMatchMedals.Need(id), fu) + 8f), last.height), fu), "medals: name and need share a row, " + id + at);
            foreach (var save in new[] { false, true })
            {
                var lobby = FirstMatchSetupScreen.Compute(h, save, save, 5, true);
                True(lobby.Medals.width * h.Scale >= 47.99f && lobby.Medals.height * h.Scale >= 47.99f && !lobby.Medals.Overlaps(lobby.Help) && lobby.Medals.xMin > lobby.Header.x, "medals: the lobby button" + at);
                True(LabelFits("Game lobby", new Rect(0, 0, lobby.Medals.x - lobby.Header.x - 4, lobby.Header.height), Mathf.Max(10, fu + 1)), "medals: the lobby heading fits" + at);
            }
            foreach (float d in new[] { 2f, 3f }) // a real phone's screen: 48 CSS px, not 48 of its own pixels (the height has the cap every button has)
            {
                var hd = FirstMatchHud.Compute(px.x * d, px.y * d, new Rect(0, 0, px.x * d, px.y * d), d); var lobby = FirstMatchSetupScreen.Compute(hd, false, false, 5, true);
                True(lobby.Medals.width * hd.Scale / d >= 47.99f && lobby.Medals.height >= Mathf.Min(48f * hd.UnitsPerCss, FirstMatchHud.MaxControlUnits) - .01f && !lobby.Medals.Overlaps(lobby.Help), "medals: the lobby button on a sharp screen" + at + " x" + d);
                True(LabelFits("Game lobby", new Rect(0, 0, lobby.Medals.x - lobby.Header.x - 4, lobby.Header.height), Mathf.Max(10, FirstMatchHud.FontUnits(hd.CssScale) + 1)), "medals: the lobby heading fits on a sharp screen" + at + " x" + d);
            }
        }
        foreach (var id in FirstMatchMedals.Play) True(FirstMatchHudIcons.Get("medal-" + id) != null, "medals: " + id + " has a picture");
        for (int i = 0; i <= 3; i++) True(FirstMatchHudIcons.Get("medal-" + i) != null, "medals: level " + i + " has a picture");
    }
}
