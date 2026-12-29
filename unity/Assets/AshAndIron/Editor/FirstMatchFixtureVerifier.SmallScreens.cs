using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-427 small_screens: the minimap widens while an order is armed, and idle units above each other step sideways. Drawing and layout only.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifySmallScreens(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try { OrderMapFits(); StackedIdle(); PagesFit(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" small_screens=1 pages_fit=1");
    }

    // AI-488: every menu page at the narrow phones and the short wide windows, normal and large text: on the screen, apart, and large enough to tap.
    static void PagesFit()
    {
        var was = FirstMatchComfort.LargeText; unfit.Clear();
        try
        {
            foreach (var large in new[] { false, true })
            {
                FirstMatchComfort.LargeText = large;
                foreach (var px in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915), new Vector2(740, 360), new Vector2(844, 390), new Vector2(915, 412), new Vector2(640, 360), new Vector2(1280, 720) })
                    PagesFitAt(px, large);
            }
        }
        finally { FirstMatchComfort.LargeText = was; }
    }

    static readonly List<string> unfit = new List<string>();
    static void Fit(bool ok, string message) { if (!ok) unfit.Add(message); }

    static void PagesFitAt(Vector2 px, bool large)
    {
        var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
        string at = " at " + px.x + "x" + px.y + (large ? " large" : "");
        bool wide = px.x > px.y && px.y < 500;
        Fit(h.ShortWide == wide, "pages_fit: only a short wide window is widened" + at);
        void Page(string name, float least, params Rect[] targets)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                var r = targets[i]; if (r.width <= 0) continue;
                var p = h.ToPixels(r);
                Fit(p.width >= least && p.height >= least, "pages_fit: " + name + " target " + i + " is large enough, " + p + at);
                Fit(p.xMin >= -.01f && p.yMin >= -.01f && p.xMax <= px.x + .01f && p.yMax <= px.y + .01f, "pages_fit: " + name + " target " + i + " is on the screen, " + p + at);
                for (int j = 0; j < i; j++) Fit(targets[j].width <= 0 || !Overlap(r, targets[j]), "pages_fit: " + name + " targets " + j + " and " + i + " are apart" + at);
            }
        }
        static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - .01f && b.xMin < a.xMax - .01f && a.yMin < b.yMax - .01f && b.yMin < a.yMax - .01f;
        foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true }) foreach (var practice in new[] { false, true })
        {
            if (practice && (back || save)) continue; // the practice offer is for a player with no match yet
            if (save && back) continue;
            var l = FirstMatchSetupScreen.Compute(h, save, back, 5, true, practice);
            var t = new List<Rect>(l.Cards) { l.Hero, l.Play, l.Resume, l.Map, l.Settings, l.Opponent, l.Online, l.Back, l.Practice, l.Skip, l.Help, l.Medals }; t.AddRange(l.Difficulty);
            // The race cards of a full lobby are 44 px high by design (AI-208, AI-459).
            Page("lobby save=" + save + " back=" + back + " practice=" + practice, 43.5f, t.ToArray());
            Fit(l.Panel.y >= -.01f && h.ToPixels(l.Panel).yMin >= -.01f && l.Info.yMax <= h.Height + .01f, "pages_fit: the whole lobby is on the screen " + l.Panel + at);
            Fit(l.Wide == wide, "pages_fit: the two-column lobby stands in a short wide window only" + at);
        }
        var settings = FirstMatchSettingsScreen.Compute(h);
        var st = new List<Rect> { settings.Tiers, settings.Sound, settings.Reset, settings.Save, settings.Close }; st.AddRange(settings.Minus); st.AddRange(settings.Plus); st.AddRange(settings.Values);
        Page("settings", 43.5f, st.ToArray());
        var comfort = FirstMatchComfortScreen.Compute(h); var co = new List<Rect>(comfort.Buttons) { comfort.Back }; Page("comfort", 47.9f, co.ToArray());
        foreach (var lobby in new[] { false, true }) { var how = FirstMatchSetupScreen.ComputeHow(h, lobby); Page("how", 43.5f, how.Back, how.Practice); Fit(how.Lines[how.Lines.Length - 1].yMax <= how.Back.y + .01f || how.TwoColumns, "pages_fit: the lines of how to play are above BACK" + at); }
        var hero = FirstMatchSetupScreen.ComputeHero(h); var he = new List<Rect>(hero.Rows) { hero.Back }; Page("hero", 47.9f, he.ToArray());
        var confirm = FirstMatchSetupScreen.ComputeConfirm(h); Page("confirm", 47.9f, confirm.Keep, confirm.Replace);
        var medals = FirstMatchMedals.ComputeList(h); Page("medals", 47.9f, medals.Back);
        foreach (var third in new[] { false, true })
        {
            var end = FirstMatchResultScreen.Compute(h, false, default, third, 3, true, true);
            Page("result", 47.9f, end.PlayAgain, end.Menu, end.Easier);
            var last = h.ToPixels(end.Rows[7]);
            if (wide) Fit(last.yMin >= -.01f && h.ToPixels(end.Header).yMax <= px.y + .01f, "pages_fit: the whole table of the end screen is on the screen" + at);
        }
        foreach (var step in new[] { OnlineStep.Menu, OnlineStep.Join, OnlineStep.Room })
        {
            var o = FirstMatchOnlineScreen.Compute(h, step);
            var t = new List<Rect> { o.Primary, o.Secondary, o.Map, o.Tertiary, o.Cancel, o.Del, o.Go, o.Copy }; if (o.Keys != null) t.AddRange(o.Keys);
            Page("online " + step, 43.5f, t.ToArray());
        }
        var recruit = FirstMatchRecruit.Row(h, 0, 0);
        var one = FirstMatchRecruit.Plus(h, recruit, false); var five = FirstMatchRecruit.Plus(h, recruit, true);
        Fit(five.xMax <= recruit.xMax - 1f && !Overlap(one, five), "pages_fit: +5 stands inside its row" + at);
    }

    static void OrderMapFits()
    {
        foreach (var px in new[] { new Vector2(360, 640), new Vector2(412, 915), new Vector2(420, 740), new Vector2(320, 693) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
            foreach (var online in new[] { false, true })
                foreach (var (mw, mh) in new[] { (88, 40), (36, 26), (176, 80) })
                {
                    string at = " at " + px + " map " + mw + "x" + mh + " online " + online;
                    var w = FirstMatchHud.WithOrderMap(h, mw, mh, FirstMatchGoal.SlotTop(h, online) + FirstMatchHud.Gap - 2);
                    var m = w.MiniBig; float cell = (m.width - 2 * FirstMatchHud.MiniBigBorder) * w.Scale / mw;
                    Fit(cell >= (h.MiniBig.width - 2 * FirstMatchHud.MiniBigBorder) * h.Scale / mw * 1.7f, "small_screens: an armed order gives a much bigger cell, " + cell + at);
                    Fit(m.xMin >= h.InsetL && m.xMax <= w.Width - h.InsetR && m.yMin >= FirstMatchGoal.SlotTop(h, online) - 2 && m.yMax <= w.AlertBtn.y, "small_screens: the wide map stays in the land above the thumb rows " + m + at);
                    var slot = FirstMatchGoal.Slot(w, true, online, 30);
                    Fit(slot.width >= 200 && !slot.Overlaps(m), "small_screens: the goal line and the enemy HP bar are clear of the wide map " + slot + at);
                    foreach (var p in new[] { new Vector2(-500, 0), new Vector2(900, 0), new Vector2(200, -500), new Vector2(900, -900), new Vector2(200, 2000) })
                        if (FirstMatchCombatHud.PlaceEdgeArrow(p, w, true, out var arrow, out _))
                            Fit(arrow.xMin >= 0 && arrow.xMax <= w.Width && !arrow.Overlaps(m), "small_screens: the alert arrow is on screen and off the wide map " + arrow + " for " + p + at);
                }
        }
    }

    static void StackedIdle()
    {
        var motion = new FirstMatchMotion(); var units = new List<MatchUnit>();
        MatchUnit Put(int id, Role role, int x, int y, string order)
        {
            var u = new MatchUnit { id = id, team = 0, kind = FirstMatchRaces.Kind("undead", role), x = x, y = y, hp = 50, order = order };
            units.Add(u); motion.Sample(id, new Vector2(x, y), new Vector2(x, y), 0f, true, true); return u;
        }
        for (var i = 0; i < 3; i++) Put(10 + i, Role.Worker, 5, 5 + i, "Idle");
        Put(20, Role.Worker, 15, 5, "Idle"); Put(30, Role.Worker, 25, 5, "Idle"); Put(31, Role.Blade, 25, 6, "Idle");
        for (var i = 0; i < 60; i++) motion.Crowd(units, null, .05f);
        for (var i = 0; i < 3; i++) Fit((motion.SpreadOf(10 + i) - new Vector2(FirstMatchMotion.Stagger(5, 5 + i), 0f)).magnitude < .002f, "small_screens: workers above each other step sideways in turn " + motion.SpreadOf(10 + i));
        Fit(motion.TryGetRendered(10, out var seen) && Mathf.Abs(seen.x - 5f - FirstMatchMotion.Stagger(5, 5)) < .002f && units[0].x == 5, "small_screens: taps read the drawn spot, the cell is untouched");
        Fit(motion.SpreadOf(20) == Vector2.zero && motion.SpreadOf(30) == Vector2.zero && motion.SpreadOf(31) == Vector2.zero, "small_screens: a lone unit and two kinds stay on their cells");
    }
}
