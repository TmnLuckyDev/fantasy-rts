using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-136: the computer's play styles. Appends computer_styles (saved choice, default and behaviour) and style_picker (the opponent sheet).
public static partial class FirstMatchFixtureVerifier
{
    static MatchState StyleStart(string style, string difficulty = MatchSetup.Normal, string race = MatchSetup.Orc, string map = null, bool heroes = false)
    {
        var settings = FirstMatchSettings.SkirmishDefaults(); if (map != null) settings.map = map; if (heroes) settings.heroes = new[] { 0, 0 };
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { opponentRace = race, difficulty = difficulty, computerStyle = style }, settings);
        FirstMatchSimulation.IssueGroup(s, 0, new[] { 2, 3, 4 }, "Gather", 0, 0, out _);
        return s;
    }

    struct StyleRun { public int First, Waves, Army, Workers, Towers; }

    // A player who only mines and whose Hall is kept whole; raiders that reach it are taken off the map.
    static StyleRun StyleMeasure(MatchState s, int until)
    {
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        var r = new StyleRun { First = int.MaxValue }; bool live = false;
        while (s.tick < until && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s); home.hp = FirstMatchProgression.MaxHp(s, home);
            bool raid = s.units.Exists(u => u.team == 1 && u.hp > 0 && u.order == "Raid");
            if (raid && !live) { r.Waves++; if (s.tick < r.First) r.First = s.tick; }
            live = raid;
            s.units.RemoveAll(u => u.team == 1 && u.hp > 0 && u.order == "Raid" && (u.x - home.x) * (u.x - home.x) + (u.y - home.y) * (u.y - home.y) < 64);
        }
        r.Army = s.units.FindAll(u => u.team == 1 && u.hp > 0 && FirstMatchSimulation.IsCombat(u)).Count;
        r.Workers = s.units.FindAll(u => u.team == 1 && u.hp > 0 && FirstMatchSimulation.IsWorker(u)).Count;
        r.Towers = DefenceCount(s, Role.Tower);
        return r;
    }

    static void VerifyComputerStyles(StringBuilder keys)
    {
        // The default is the computer as it was: the saved setup says nothing, the Hall keeps the number older builds saved for the map, and only
        // Ironbreak Pass fields the Pathfinder.
        var marks = new[] { (FirstMatchSettings.AshfordOriginal, 4), (FirstMatchSettings.AshfordExpanded, 1), (FirstMatchSettings.IronbreakPass, 3), (FirstMatchSettings.PinewatchVale, 2), (FirstMatchSettings.TwinmereBasin, 0) };
        foreach (var (map, mark) in marks)
        {
            var s = StyleStart("", map: map, heroes: true);
            Equal("", s.seats.computerStyle, "AI-136: the default is stored as empty");
            Equal(mark, FirstMatchComputer.Hall(s).cargoType, "AI-136: the Hall's number on " + map);
            Equal(mark == 3 ? Role.Pathfinder : Role.Vanguard, FirstMatchRaces.RoleOf(s.units.Find(u => u.team == 1 && FirstMatchRaces.IsHero(u.kind)).kind).Value, "AI-136: the default hero on " + map);
        }
        Equal(MatchHash.Compute(StyleStart("")), MatchHash.Compute(StyleStart("nonsense")), "AI-136: an unknown style is the default");

        // Saved with the match; an older save has no style and stays the default whatever number its Hall holds.
        var saved = StyleStart(MatchSetup.Defensive); var loaded = Clone(saved);
        Equal(ComputerStrategy.Defensive, FirstMatchComputer.StyleOf(loaded), "AI-136: the style survives save and load");
        Equal(MatchHash.Compute(saved), MatchHash.Compute(loaded), "AI-136: the loaded match is the saved one");
        True(MatchHash.Compute(saved) != MatchHash.Compute(StyleStart("")), "AI-136: the style is part of the state hash");
        Equal(MatchSetup.Defensive, FirstMatchRaces.SetupOf(loaded).computerStyle, "AI-136: play again keeps the style");
        var old = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(StyleStart("")).Replace(",\"computerStyle\":\"\"", ""));
        FirstMatchComputer.Hall(old).cargoType = (int)ComputerStrategy.Rush;
        Equal(ComputerStrategy.Balanced, FirstMatchComputer.StyleOf(old), "AI-136: an older save is the default");

        // What is offered: nothing on First Land, only Defensive beside the default on Easy, and never for a second human or the practice match.
        foreach (ComputerStrategy style in System.Enum.GetValues(typeof(ComputerStrategy)))
        {
            bool plain = style == ComputerStrategy.Balanced;
            Equal(plain, FirstMatchComputer.Offers(style, MatchSetup.Normal, FirstMatchSettings.FirstLand), "AI-136: First Land " + style);
            Equal(true, FirstMatchComputer.Offers(style, MatchSetup.Hard, FirstMatchSettings.AshfordOriginal), "AI-136: Hard " + style);
            Equal(plain || style == ComputerStrategy.Defensive, FirstMatchComputer.Offers(style, MatchSetup.Easy, FirstMatchSettings.AshfordOriginal), "AI-136: Easy " + style);
        }
        Equal(ComputerStrategy.Balanced, FirstMatchComputer.StyleOf(StyleStart(MatchSetup.Rush, MatchSetup.Easy)), "AI-136: a Rush chosen on Easy plays as the default");
        Equal("", FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false, computerStyle = MatchSetup.Rush }, FirstMatchSettings.SkirmishDefaults()).seats.computerStyle, "AI-136: no style without a computer");

        // Behaviour. The first wave, the army, the workers and the towers after five minutes, for a classic race and a later one.
        var rows = new List<string>();
        foreach (var race in new[] { MatchSetup.Orc, FirstMatchRaces.Undead })
        {
            var run = new Dictionary<string, StyleRun>();
            foreach (var style in new[] { "", MatchSetup.Rush, MatchSetup.Defensive, MatchSetup.Counter, MatchSetup.Expansion })
            {
                var r = run[style] = StyleMeasure(StyleStart(style, race: race), 6000);
                rows.Add(race + ":" + (style == "" ? "balanced" : style) + "=" + r.First + "/" + r.Waves + "/" + r.Army + "/" + r.Workers + "/" + r.Towers);
            }
            var usual = run[""];
            True(run[MatchSetup.Rush].First < usual.First - 500 && run[MatchSetup.Rush].Workers < usual.Workers && run[MatchSetup.Rush].Towers < usual.Towers, "AI-136: Rush strikes earlier with fewer workers and towers, " + race);
            True(run[MatchSetup.Defensive].First > usual.First + 1500 && run[MatchSetup.Defensive].Towers >= usual.Towers + 2, "AI-136: Defensive attacks later behind more towers, " + race);
            True(run[MatchSetup.Counter].First > usual.First + 700, "AI-136: Counter waits, " + race);
            True(run[MatchSetup.Expansion].Workers >= usual.Workers + 5 && run[MatchSetup.Expansion].First > usual.First + 700, "AI-136: Expansion has more workers and attacks later, " + race);
        }

        // Rush raiders go for the workers: the wave walks to open ground beside the player's home gold and takes any worker it sees.
        var rush = StyleStart(MatchSetup.Rush);
        while (rush.tick < 2000 && !rush.units.Exists(u => u.team == 1 && u.order == "Raid")) FirstMatchSimulation.Step(rush);
        var raider = rush.units.Find(u => u.team == 1 && u.order == "Raid");
        FirstMatchSimulation.DepositFor(rush, 0, 0, out int gx, out int gy);
        True(raider != null && (raider.targetX - gx) * (raider.targetX - gx) + (raider.targetY - gy) * (raider.targetY - gy) <= 9, "AI-136: the Rush wave heads for the gold workers");
        True(FirstMatchComputer.HuntsWorkers(rush) && !FirstMatchComputer.HuntsWorkers(StyleStart("")), "AI-136: only a Rush hunts workers on Normal");

        // Counter: its own hero, and a strike shortly after it is attacked.
        var counter = StyleStart(MatchSetup.Counter, heroes: true);
        Equal(Role.Pathfinder, FirstMatchRaces.RoleOf(counter.units.Find(u => u.team == 1 && FirstMatchRaces.IsHero(u.kind)).kind).Value, "AI-136: Counter fields the Pathfinder");
        for (int t = 0; t < 100; t++) FirstMatchSimulation.Step(counter);
        var hall = FirstMatchComputer.Hall(counter); var soldier = counter.units.Find(u => u.team == 0 && FirstMatchSimulation.IsCombat(u));
        True(FirstMatchComputer.NextAssault(counter) > counter.tick + 1000, "AI-136: Counter's first wave is far off");
        soldier.x = hall.x - 3; soldier.y = hall.y; FirstMatchSimulation.ThinkComputer(counter);
        Equal(counter.tick + 200, FirstMatchComputer.NextAssault(counter), "AI-136: an attack on a Counter base brings its wave forward");
        counter.tick += 400; FirstMatchSimulation.ThinkComputer(counter);
        Equal(counter.tick + 200, FirstMatchComputer.NextAssault(counter), "AI-510: while the attacker stays, the delay has not begun");
        soldier.x = 2; soldier.y = 2; int due = FirstMatchComputer.NextAssault(counter); counter.tick += 100; FirstMatchSimulation.ThinkComputer(counter);
        Equal(due, FirstMatchComputer.NextAssault(counter), "AI-510: once it has left, the delay runs out");
        Debug.Log("AI136_STYLES first/waves/army/workers/towers " + string.Join(" ", rows));
        keys.Append(" computer_styles=1");
    }

    static void VerifyStylePicker(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; var large = FirstMatchComfort.LargeText;
        try
        {
            var store = new MemorySetupStore(); var f = MakeFlow(store, false);
            f.MapId = FirstMatchSettings.AshfordOriginal; // the helper opens on First Land, which has no styles
            True(f.SelectDifficulty(MatchSetup.Normal) && f.OpenOpponentPick(1f), "AI-136: the opponent sheet opens");
            Equal(",rush,defensive,counter,expansion", string.Join(",", f.StyleRows), "AI-136: five styles on Normal");
            True(f.SelectStyle(MatchSetup.Rush, 2f) && f.PickVisible && f.StyleCurrent == MatchSetup.Rush, "AI-136: a style is marked and the sheet stays");
            True(f.PickRow(FirstMatchRaces.Elf, 3f) && !f.PickVisible, "AI-136: a race tap still picks and closes");
            Equal(MatchSetup.Rush, FirstMatchSetup.Load(store).computerStyle, "AI-136: the style is remembered");
            Equal(MatchSetup.Rush, MakeFlow(store, false).Choice.computerStyle, "AI-136: and read back");
            var started = FirstMatchSetup.Start(f.Choice, f.StartSettings, out var toast);
            True(toast == "" && FirstMatchComputer.StyleOf(started) == ComputerStrategy.Rush, "AI-136: the match plays the chosen style");
            True(f.SelectDifficulty(MatchSetup.Easy) && f.OpenOpponentPick(5f), "AI-136: the sheet on Easy");
            Equal(",defensive", string.Join(",", f.StyleRows), "AI-136: only Defensive beside Balanced on Easy");
            Equal("", f.StyleCurrent, "AI-136: Balanced is marked while the choice is not offered");
            True(!f.SelectStyle(MatchSetup.Rush, 6f), "AI-136: an unlisted style is refused");
            True(f.ClosePick(7f) && f.SelectMap(FirstMatchSettings.FirstLand) && f.OpenOpponentPick(9f), "AI-136: the sheet on First Land");
            Equal(0, f.StyleRows.Count, "AI-136: no style row on First Land");

            foreach (var big in new[] { false, true })
            {
                FirstMatchComfort.LargeText = big;
                foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915), new Vector2(568, 320), new Vector2(640, 360), new Vector2(915, 412) })
                foreach (var ratio in new[] { 1f, 2f })
                foreach (var count in new[] { 2, 5 })
                {
                    var h = FirstMatchHud.Compute(size.x * ratio, size.y * ratio, new Rect(0, 0, size.x * ratio, size.y * ratio), ratio);
                    var l = FirstMatchPick.Compute(h, PickKind.Opponent, 5, false, count); float fu = FirstMatchHud.FontUnits(h.CssScale), css = h.Scale / ratio;
                    string at = "AI-136: " + size + " @" + ratio + " styles " + count + (big ? " large " : " ");
                    True(l.Panel.y >= -.01f && l.Panel.yMax <= h.Height + .01f, at + "the sheet is on the screen");
                    foreach (var r in l.Rows) True(r.height * css >= 47.9f && r.yMax <= l.Styles[0].y + .01f, at + "a race row is 48 dp and above the styles, " + r.size * css);
                    float lh = Mathf.Min(fu * 1.22f, (l.Rows[0].height - 6) / 3f); True(lh >= fu * 1.1f, at + "the race lines are not squeezed");
                    for (int i = 0; i < count; i++)
                    {
                        var r = l.Styles[i];
                        True(r.height * css >= 47.9f && r.width * css >= 47.9f, at + "a style button is 48 dp, " + r.size * css);
                        True(r.x >= l.Panel.x && r.xMax <= l.Panel.xMax && r.yMax <= l.Panel.yMax + .01f && !r.Overlaps(l.StyleLine), at + "a style button is in its place");
                        for (int j = i + 1; j < count; j++) True(!r.Overlaps(l.Styles[j]), at + "style buttons do not overlap");
                    }
                    True(l.StyleLine.xMax <= l.Panel.xMax && l.StyleLine.yMax <= l.Panel.yMax + .01f, at + "the line is on the sheet");
                    foreach (var style in new[] { "", "rush", "defensive", "counter", "expansion" })
                        True(WrappedLines(FirstMatchPick.StyleLine(style), l.StyleLine.width, fu) * fu * 1.15f <= l.StyleLine.height + .01f, at + "the line about " + style + " fits " + l.StyleLine.size + " at " + fu);
                }
            }
        }
        finally { FirstMatchComfort.LargeText = large; Debug.unityLogger.logEnabled = logged; }
        keys.Append(" style_picker=1");
    }
}
