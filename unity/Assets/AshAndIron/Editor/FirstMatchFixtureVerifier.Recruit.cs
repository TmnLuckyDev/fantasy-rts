using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEditor;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-125 recruit_sheet and unit_names
{
    public static void RunRecruit() { var k = new StringBuilder(); VerifyRecruit(k); VerifyArmyRally(k); Debug.Log("AI125_RECRUIT_SUCCEEDED" + k); } // quick entry for AI-125 and AI-420 alone

    static void VerifyRecruit(StringBuilder keys)
    {
        var logged = Debug.unityLogger.filterLogType; // the orders of these stages are not new pins
        try
        {
            Debug.unityLogger.filterLogType = LogType.Warning;
            RecruitSheet(); UnitNames();
        }
        finally { Debug.unityLogger.filterLogType = logged; }
        keys.Append(" recruit_sheet=1 unit_names=1");
    }

    static MatchUnit Placed(MatchState s, string kind, int x, int y, string order = "Ready")
    {
        var b = new MatchUnit { id = s.nextId++, team = 0, kind = kind, x = x, y = y, hp = 500, targetX = x, targetY = y, order = order };
        s.buildings.Add(b); return b;
    }

    static void RecruitSheet()
    {
        var s = BuildArena(2000, 2000); s.bank[0] = 5000; s.used[0] = 0; // AI-457: a full population would grey the Peasant
        System.Func<MatchUnit, string[]> queue = p => { var q = new string[p.queued]; for (int i = 0; i < q.Length; i++) q[i] = FirstMatchTroops.KindAt(s, p, i); return q; };
        var rows = FirstMatchRecruit.Rows(s, queue);
        RecruitRow Row(string kind) => FirstMatchRecruit.Rows(s, queue).Find(r => r.kind == kind);
        Equal("Needs " + FirstMatchRaces.Barracks, Row(FirstMatchRaces.Footman).locked, "recruit_sheet: no Barracks");
        Equal("Needs " + FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Range), Row(FirstMatchTroops.Archer).locked, "recruit_sheet: no range");
        True(Row(FirstMatchTroops.Peasant).locked.Length == 0 && (FirstMatchRaces.RoleOf(rows[0].kind) == Role.Ranged || FirstMatchRaces.RoleOf(rows[0].kind) == Role.Blade) && FirstMatchRaces.IsHero(rows[rows.Count - 1].kind), "recruit_sheet: the Hall's units are open, soldiers lead and heroes close the list");
        var a = Placed(s, FirstMatchRaces.Barracks, 14, 10); var b = Placed(s, FirstMatchRaces.Barracks, 14, 16); var site = Placed(s, FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Range), 18, 10, "Building");
        for (int i = 0; i < 4; i++) Placed(s, FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Farm), 20 + 2 * i, 20); // population for every order below
        Equal("Finish the " + site.kind, Row(FirstMatchTroops.Archer).locked, "recruit_sheet: an unfinished producer");
        Equal(2, Row(FirstMatchRaces.Footman).producers.Count, "recruit_sheet: both Barracks train Footmen");
        var ids = new List<int> { a.id, b.id };
        Equal(a.id + "," + b.id + "," + a.id + "," + b.id + "," + a.id, string.Join(",", FirstMatchRecruit.Spread(ids, new List<int> { 0, 0 }, 5)), "recruit_sheet: spread over equal queues");
        Equal(b.id + "," + b.id, string.Join(",", FirstMatchRecruit.Spread(ids, new List<int> { 3, 0 }, 2)), "recruit_sheet: the shortest queue first");

        foreach (var px in new[] { new Vector2(360, 780), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y)); var l = FirstMatchSheet.Compute(h, SheetKind.Recruit);
            True(l.Panel.height <= h.Height * .5f + .01f && l.Panel.yMax <= h.Bottom.y + .01f && l.Panel.y >= h.Top.yMax, "recruit_sheet: at most half the screen, on the command bar at " + px);
            var row = FirstMatchRecruit.Row(h, 0, 0);
            foreach (var five in new[] { false, true })
            {
                var r = h.ToPixels(FirstMatchRecruit.Plus(h, row, five));
                True(r.width >= FirstMatchGesture.MinTargetDp - .01f && r.height >= FirstMatchGesture.MinTargetDp - .01f, "recruit_sheet: 48 dp buttons at " + px);
            }
            True(FirstMatchRecruit.MaxScroll(h, rows.Count) > 0, "recruit_sheet: the list scrolls at " + px);
        }

        using var p = new InputProbe(s);
        var hud = FirstMatchHud.Compute(412, 915, new Rect(0, 0, 412, 915));
        p.Set("hud", hud); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
        hud = (HudLayout)p.Ret("Hud"); // AI-460: nothing selected, the panel is smaller
        p.Call("RefreshCard"); Equal(FirstMatchCommandCard.Recruit, p.Get<CommandCard>("card").Slots[6], "recruit_sheet: RECRUIT on the empty-selection card");
        p.Call("CardTap", FirstMatchCommandCard.Recruit); Equal(SheetKind.Recruit, p.Get<SheetKind>("sheet"), "recruit_sheet: the button opens it");
        p.Call("CardTap", FirstMatchCommandCard.Recruit); Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "recruit_sheet: and closes it");
        p.Call("CardTap", FirstMatchCommandCard.Recruit); p.Call("EscapeKey"); Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "recruit_sheet: Back closes it");
        p.Call("CardTap", FirstMatchCommandCard.Recruit); True((bool)p.Ret("SheetTap") && p.Get<SheetKind>("sheet") == SheetKind.None, "recruit_sheet: a tap outside closes it and is used up");

        // One finger tap on +5 (300 g, no second tap) trains five from two buildings and the sheet stays; a drag scrolls and trains nothing.
        p.Call("CardTap", FirstMatchCommandCard.Recruit);
        var list = FirstMatchRecruit.Rows(s, queue); int at = list.FindIndex(r => r.kind == FirstMatchRaces.Footman);
        var target = hud.ToPixels(FirstMatchRecruit.Plus(hud, FirstMatchRecruit.Row(hud, at, 0), true)).center;
        True(p.Ret("RecruitDown", target) is bool down && down, "recruit_sheet: the panel owns the touch");
        p.Call("RecruitUp", target);
        Equal("3,2", a.queued + "," + b.queued, "recruit_sheet: +5 spreads over the two Barracks"); Equal(SheetKind.Recruit, p.Get<SheetKind>("sheet"), "recruit_sheet: and stays open");
        Equal(5, Row(FirstMatchRaces.Footman).waiting, "recruit_sheet: the row counts the queued units");
        p.Ret("RecruitDown", target); p.Call("RecruitMove", target + new Vector2(0, 200)); p.Call("RecruitUp", target + new Vector2(0, 200));
        True(p.Get<float>("recruitScroll") > 0 && a.queued + b.queued == 5, "recruit_sheet: a drag scrolls and buys nothing");
        s.bank[0] = FirstMatchTroops.GoldCost(FirstMatchRaces.Footman) * 3;
        p.Call("Recruit", FirstMatchRaces.Footman, 5);
        var toast = p.Get<HudToast>("toast");
        Equal("3 of 5 Footmen queued|Not enough gold", toast.Done + "|" + toast.Refused + (toast.Done.Length > 0 ? "" : toast.Text), "recruit_sheet: the two-line message when only some were queued");
        Equal(8, a.queued + b.queued, "recruit_sheet: the affordable part is queued");
        s.bank[0] = 5000; var hero = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Vanguard);
        p.Call("Recruit", hero, 1); Equal(0, Row(hero).waiting, "recruit_sheet: a hero still asks first");
        p.Call("Recruit", hero, 1); Equal(1, Row(hero).waiting, "recruit_sheet: the second tap trains the hero");
        p.Set("selected", 1); p.Call("SelectionUpkeep"); Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "recruit_sheet: selecting a unit closes it");
    }

    // Every unit name of all five races fits its training button and its row in the sheet, at the policy font or larger.
    static void UnitNames()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var style = new GUIStyle { font = font, fontStyle = FontStyle.Bold, padding = new RectOffset(2, 2, 0, 0) };
        var bad = new List<string>(); int names = 0;
        foreach (var px in new[] { new Vector2(360, 780), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y)); int min = FirstMatchHud.FontUnits(h.CssScale);
            float button = h.Card4[0].width, row = FirstMatchRecruit.Plus(h, FirstMatchRecruit.Row(h, 0, 0), false).x - 4 - (FirstMatchRecruit.Row(h, 0, 0).x + 52);
            foreach (var kind in FirstMatchRaces.Kinds)
            {
                var stats = FirstMatchRaces.Of(kind);
                if (!stats.IsTrainable || stats.Producer == null) continue;
                names++;
                style.fontSize = min + 1;
                var text = FirstMatchUnitNames.Fit(FirstMatchUnitNames.ButtonName(kind), button, style, min, out int size);
                float wide = FirstMatchUnitNames.Wide(text, style, size);
                if (wide > button || size < min || text.Split('\n').Length > 2) bad.Add(kind + " button " + size + " " + wide + "/" + button + " at " + px.x);
                if (text.Contains("\n")) // name, name, price: all inside the button
                {
                    var box = h.Card4[0]; var first = FirstMatchUnitNames.Line(box, 0, 3, size); var last = FirstMatchUnitNames.Line(box, 2, 3, size);
                    if (first.center.y - size * .5f < box.y || last.center.y + size * .5f > box.yMax || last.center.y - first.center.y < size * 1.6f) bad.Add(kind + " three lines at " + px.x + " " + box.height + "/" + size);
                }
                float line = FirstMatchUnitNames.Wide(kind, style, min);
                if (line <= 4f || line > row) bad.Add(kind + " row " + line + "/" + row + " at " + px.x);
            }
        }
        True(names >= 100, "unit_names: every race was measured (" + names + ")");
        True(bad.Count == 0, "unit_names: " + string.Join("; ", bad));
    }
}
