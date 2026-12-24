using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-439: see friend, foe and orders in a fight. Presentation only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyFightFeedback(System.Text.StringBuilder keys)
    {
        VerifyFriendFoeBars(); keys.Append(" friend_foe_bars=1");
        VerifyFewNumbers(); keys.Append(" few_numbers=1");
        VerifyOrderMarks(); keys.Append(" order_marker=1");
        VerifyQuietDeposits(); keys.Append(" minimap_quiet_deposits=1");
    }

    static void VerifyFriendFoeBars()
    {
        float Luma(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        foreach (var painted in new[] { false, true })
        {
            FirstMatchAtlasArt.Force(painted);
            var art = NewArt(out var cam);
            try
            {
                var s = Arena();
                foreach (var u in new[] { Unit(s, 60, 0, "Footman", 10, 10), Unit(s, 61, 1, "Footman", 11, 10), Unit(s, 62, 0, "Grunt", 12, 10), Unit(s, 63, 1, "Grunt", 13, 10) })
                {
                    bool enemy = u.team != 0;
                    u.hp = Mathf.Max(1, FirstMatchCombatFx.MaxHp(u) / 5);
                    var view = art.MakeEntity(u); art.UpdateEntity(view, u, false, true, new Vector2(u.x, u.y), 0, false);
                    var bar = view.transform.Find("hp bar");
                    for (int i = 3; i <= 4; i++) Equal(enemy, bar.GetChild(i).GetComponent<SpriteRenderer>().enabled, "friend_foe_bars: only an enemy bar has end diamonds (" + u.kind + " " + u.team + ")");
                    True(bar.GetChild(3).localPosition.x < 0 && bar.GetChild(4).localPosition.x > 0 && bar.GetChild(3).localScale.y > bar.GetChild(0).localScale.y, "friend_foe_bars: the diamonds sit at both ends and stand out of the bar");
                    var fill = bar.GetChild(2).GetComponent<SpriteRenderer>().color;
                    Equal(AshAndIronPresentation.BarColour(enemy, .2f), fill, "friend_foe_bars: colour by side");
                    if (painted) { var px = bar.GetChild(0).localScale.y * 29.5f; True(enemy ? px >= 3f && px <= 4f : px >= 4.5f && px <= 5.5f, "friend_foe_bars: at 412x915 an own painted bar is about 5 px high, an enemy bar stays thinner: " + px); } // AI-444
                    UnityEngine.Object.DestroyImmediate(view);
                }
            }
            finally { DropArt(art, cam); FirstMatchAtlasArt.Force(false); }
        }
        foreach (var f in new[] { 1f, .6f, .4f, .1f })
        {
            var own = AshAndIronPresentation.BarColour(false, f); var foe = AshAndIronPresentation.BarColour(true, f);
            True(own.g > .6f && foe.g < .35f && Luma(own) - Luma(foe) > .2f, "friend_foe_bars: own never red, enemy red, apart in grayscale at " + f);
        }
    }

    static void VerifyFewNumbers()
    {
        var hud = new FirstMatchCombatHud();
        List<ViewEvent> Hits(int tick, int seat, int first, int count) { var list = new List<ViewEvent>(); for (int i = 0; i < count; i++) list.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = tick, Seat = seat, Id = first + i, X = i, Y = 5, Amount = 6 }); return list; }
        hud.Ingest(Hits(1, 1, 100, 10), 0f, null);
        Equal(4, hud.ActiveNumbers(.01f), "few_numbers: ten hits show four numbers");
        hud.Ingest(Hits(2, 1, 100, 1), .1f, null);
        True(hud.ActiveNumbers(.11f) == 4 && System.Array.Exists(hud.Numbers, n => n.Id == 100 && n.Text == "12"), "few_numbers: hits on one target add up");
        hud.Ingest(Hits(3, 0, 200, 2), .2f, null);
        int own = 0; foreach (var n in hud.Numbers) if (n.Own && n.End > .21f) own++;
        True(own == 2 && hud.ActiveNumbers(.21f) == 4, "few_numbers: hits on the own side push out the others");
        hud.Ingest(Hits(4, 1, 300, 5), .25f, null);
        True(!System.Array.Exists(hud.Numbers, n => n.Id >= 300), "few_numbers: a full screen drops further enemy hits");
        foreach (var scale in new[] { 1f, 2f }) { int u = FirstMatchHud.FontUnits(scale); True(FirstMatchRuntime.NumberFont(u, false) < FirstMatchRuntime.NumberFont(u, true) && FirstMatchRuntime.NumberFont(u, true) < u, "few_numbers: smaller than HUD text, own side a little larger"); }
    }

    static void VerifyOrderMarks()
    {
        var s = OrderArena();
        using (var p = new InputProbe(s))
        {
            var hud = p.Get<FirstMatchCombatHud>("combatHud");
            bool Shows(int x, int y, bool attack) => hud.Marks[0].End > 0f && hud.Marks[0].X == x && hud.Marks[0].Y == y && hud.Marks[0].Attack == attack;
            p.Touch(14, 11); Equal(0f, hud.Marks[0].End, "order_marker: a tap with nothing selected shows none");
            p.Select(5); p.Touch(14, 11); True(Shows(14, 11, false), "order_marker: a move marks the tapped cell");
            hud.ClearMarks(); p.Select(5, 6); p.Touch(14, 13); True(Shows(14, 13, false), "order_marker: a group move marks the tap, not a formation place");
            hud.ClearMarks(); p.Touch(10, 10); True(Shows(10, 10, true), "order_marker: an attack is marked red on the enemy");
            hud.ClearMarks(); p.Set("pausedState", true); p.Touch(14, 11); Equal(0f, hud.Marks[0].End, "order_marker: a refused tap shows none"); p.Set("pausedState", false);
        }
    }

    static void VerifyQuietDeposits()
    {
        float Luma(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        // A diamond has half the area of its box.
        float deposit = FirstMatchRuntime.MiniDepositSize * FirstMatchRuntime.MiniDepositSize * .5f;
        float unit = FirstMatchRuntime.MiniSize("Footman"), building = FirstMatchRuntime.MiniSize("Farm");
        True(unit >= 4f && building > unit && deposit <= building * building * .5f, "minimap: units at least 4 px, deposits smaller than buildings");
        foreach (var c in new[] { FirstMatchRuntime.MiniGold, FirstMatchRuntime.MiniStone }) True(Luma(c) < .65f, "minimap: deposits are dull");
        True(Luma(FirstMatchMiniMap.Land(MapTile.Mine)) < .55f, "minimap: deposit ground is dull");
    }
}
