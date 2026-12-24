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
        try { OrderMapFits(); StackedIdle(); }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" small_screens=1");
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
                    True(cell >= (h.MiniBig.width - 2 * FirstMatchHud.MiniBigBorder) * h.Scale / mw * 1.7f, "small_screens: an armed order gives a much bigger cell, " + cell + at);
                    True(m.xMin >= h.InsetL && m.xMax <= w.Width - h.InsetR && m.yMin >= FirstMatchGoal.SlotTop(h, online) - 2 && m.yMax <= w.AlertBtn.y, "small_screens: the wide map stays in the land above the thumb rows " + m + at);
                    var slot = FirstMatchGoal.Slot(w, true, online, 30);
                    True(slot.width >= 200 && !slot.Overlaps(m), "small_screens: the goal line and the enemy HP bar are clear of the wide map " + slot + at);
                    foreach (var p in new[] { new Vector2(-500, 0), new Vector2(900, 0), new Vector2(200, -500), new Vector2(900, -900), new Vector2(200, 2000) })
                        if (FirstMatchCombatHud.PlaceEdgeArrow(p, w, true, out var arrow, out _))
                            True(arrow.xMin >= 0 && arrow.xMax <= w.Width && !arrow.Overlaps(m), "small_screens: the alert arrow is on screen and off the wide map " + arrow + " for " + p + at);
                }
        }
    }

    static void StackedIdle()
    {
        var motion = new FirstMatchMotion(); var units = new List<MatchUnit>();
        MatchUnit Put(int id, Role role, int x, int y, string order)
        {
            var u = new MatchUnit { id = id, team = 0, kind = FirstMatchRaces.Kind(MatchSetup.Undead, role), x = x, y = y, hp = 50, order = order };
            units.Add(u); motion.Sample(id, new Vector2(x, y), new Vector2(x, y), 0f, true, true); return u;
        }
        for (var i = 0; i < 3; i++) Put(10 + i, Role.Worker, 5, 5 + i, "Idle");
        Put(20, Role.Worker, 15, 5, "Idle"); Put(30, Role.Worker, 25, 5, "Idle"); Put(31, Role.Blade, 25, 6, "Idle");
        for (var i = 0; i < 60; i++) motion.Crowd(units, null, .05f);
        for (var i = 0; i < 3; i++) True((motion.SpreadOf(10 + i) - new Vector2(FirstMatchMotion.Stagger(5, 5 + i), 0f)).magnitude < .002f, "small_screens: workers above each other step sideways in turn " + motion.SpreadOf(10 + i));
        True(motion.TryGetRendered(10, out var seen) && Mathf.Abs(seen.x - 5f - FirstMatchMotion.Stagger(5, 5)) < .002f && units[0].x == 5, "small_screens: taps read the drawn spot, the cell is untouched");
        True(motion.SpreadOf(20) == Vector2.zero && motion.SpreadOf(30) == Vector2.zero && motion.SpreadOf(31) == Vector2.zero, "small_screens: a lone unit and two kinds stay on their cells");
    }
}
