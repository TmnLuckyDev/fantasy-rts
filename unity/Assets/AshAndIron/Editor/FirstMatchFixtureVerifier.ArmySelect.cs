using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyArmySelect(StringBuilder keys)
    {
        VerifyArmySelectSeat(-1);
        VerifyArmySelectSeat(0);
        VerifyArmySelectSeat(1);
        keys.Append(" army_select=1");
    }

    static void VerifyArmySelectSeat(int seat)
    {
        var world = CardArena();
        int owner = Math.Max(seat, 0), other = 1 - owner;
        var troop = owner == 0 ? FirstMatchRaces.Footman : FirstMatchRaces.Grunt;
        var worker = owner == 0 ? FirstMatchRaces.Peasant : FirstMatchRaces.Peon;
        Unit(world, 60, owner, troop, 11, 12, "Stop");
        Unit(world, 61, owner, troop, 12, 12, "Stop");
        Unit(world, 62, owner, troop, 13, 12, "Stop");
        Unit(world, 63, owner, worker, 10, 12, "Idle");
        Unit(world, 64, other, troop, 10, 13, "Stop");
        Producer(world, 65, owner, owner == 0 ? FirstMatchRaces.Barracks : FirstMatchRaces.WarBarracks, 14, 14);
        var oracle = new OracleMatchView(() => world);
        var room = seat < 0 ? null : new RoomMatchView(oracle, seat, () => false);
        var state = room == null ? world : new MatchState();
        void RefreshView()
        {
            oracle.Invalidate();
            if (room != null) FirstMatchRuntime.FillShadow(state, room);
        }
        RefreshView();

        using var p = new InputProbe(state);
        if (room != null) p.Set("matchView", room);
        else p.Set("matchView", oracle);

        HudLayout Hud() => (HudLayout)p.Ret("Hud");
        int Shortcut() => (int)p.Ret("ArmyShortcutCount");
        CommandCard Card() { p.Call("RefreshCard"); return p.Get<CommandCard>("card"); }
        void TapCard(Vector2 point)
        {
            True((bool)p.Ret("BeginCardTouch", point), "army_select: the HUD owns the press");
            p.Call("EndCardTouch", point);
            p.Call("DrainCardTouches");
        }

        var expected = FirstMatchGroup.Army(state);
        string all = string.Join(",", expected);
        True(expected.Length >= 3 && Array.IndexOf(expected, 63) < 0 && Array.IndexOf(expected, 64) < 0,
            "army_select: roster excludes the worker and opponent, seat " + seat);
        string opening = JsonUtility.ToJson(world);
        var bare = Card();
        True(bare.Has(FirstMatchCommandCard.Army) && bare.Has(FirstMatchCommandCard.Workers) && Shortcut() == 0 &&
            !(bool)p.Prop("DeselectShown"), "army_select: empty card keeps its shortcuts");
        var bareHud = Hud();
        TapCard(bareHud.ToPixels(FirstMatchCommandCard.Rects(bareHud, bare)[bare.IndexOf(FirstMatchCommandCard.Army)]).center);
        Equal(all, Sel(p), "army_select: empty card selects the army");

        void Expand(string label)
        {
            var card = Card();
            True(!card.Has(FirstMatchCommandCard.Army) && !card.Has(FirstMatchCommandCard.Workers) &&
                (bool)p.Prop("DeselectShown") && Shortcut() == expected.Length, "army_select: contextual shortcut for " + label);
            var h = Hud();
            var point = h.ToPixels((Rect)p.Ret("ArmyShortcutRect", h)).center;
            True((bool)p.Ret("ExitHit", point), "army_select: no world input under the shortcut");
            TapCard(point);
            Equal(all, Sel(p), "army_select: one tap from " + label + ", seat " + seat);
            Equal(-1, p.Get<int>("siteSel"), "army_select: building selection clears");
            Equal("", p.Get<string>("armed"), "army_select: old armed command clears");
            Equal(0, Shortcut(), "army_select: no shortcut when the full army is selected");
            True((bool)p.Prop("DeselectShown"), "army_select: DESELECT remains available");
        }

        p.Select(60); p.Set("armed", FirstMatchCommandCard.ArmMove); Expand("one troop");
        p.Select(60, 61); Expand("part of the army");
        p.Call("Deselect");
        bare = Card(); bareHud = Hud();
        TapCard(bareHud.ToPixels(FirstMatchCommandCard.Rects(bareHud, bare)[bare.IndexOf(FirstMatchCommandCard.Workers)]).center);
        Equal(string.Join(",", FirstMatchSelection.Workers(state)), Sel(p), "army_select: WORKERS still selects workers");
        Expand("workers");
        p.Select(60, 63); Expand("mixed troops and workers");
        p.Call("Deselect"); p.Set("siteSel", 65); Expand("building");
        p.Call("Deselect");
        Equal("-1", Sel(p), "army_select: DESELECT still clears");
        Equal(opening, JsonUtility.ToJson(world), "army_select: selection issues no orders");

        foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(size.x * 2, size.y * 2, new Rect(0, 0, size.x * 2, size.y * 2), 2f);
            var rect = (Rect)p.Ret("ArmyShortcutRect", h);
            float target = size.x == 320 ? 42f : 48f; // AI-460 uses 42 CSS px at 320 wide.
            True(rect.width * h.Scale / 2 >= target - .05f && rect.height * h.Scale / 2 >= target - .05f &&
                !rect.Overlaps(h.Deselect) && !rect.Overlaps(h.SelectMode),
                "army_select: same exit row and touch target policy at " + size.x);
        }

        Rect Slot(int n)
        {
            var h = Hud();
            return h.ToPixels(FirstMatchHud.GroupSlot(FirstMatchHud.AwarenessRow(h), n - 1));
        }
        void GroupGesture(int n, Vector2 releaseOffset, bool hold = false)
        {
            var point = Slot(n).center;
            True((bool)p.Ret("BeginCardTouch", point), "army_select: group press is owned");
            if (hold)
            {
                p.Set("groupPressTime", Time.unscaledTime - FirstMatchRuntime.GroupHoldSeconds - 1);
                p.Call("GroupFrame");
            }
            p.Call("EndCardTouch", point + releaseOffset);
            p.Call("GroupFrame");
        }

        p.Select(60, 61); GroupGesture(4, Vector2.zero);
        Equal("60,61", string.Join(",", state.armyGroups.Members(4)), "army_select: tap still saves into an empty slot");
        p.Select(62); GroupGesture(1, Vector2.zero);
        FirstMatchSimulation.Find(world, 61).hp = 0;
        RefreshView();
        string afterLoss = JsonUtility.ToJson(world);
        var swipe = new Vector2(0, Slot(4).height * 1.1f);
        p.Select(60, 61, 62, 63, 64, 65);
        GroupGesture(4, swipe * .6f);
        Equal(1, p.Runtime.Group(4).Count, "army_select: a short slide cancels");
        GroupGesture(4, swipe + new Vector2(Slot(4).width, 0));
        Equal(1, p.Runtime.Group(4).Count, "army_select: a diagonal slide cancels");
        GroupGesture(3, swipe);
        Equal(0, p.Runtime.Group(3).Count, "army_select: a swipe never creates a group");
        GroupGesture(4, swipe);
        Equal("60,62", string.Join(",", state.armyGroups.Members(4)),
            "army_select: retain survivor, prune dead member, add new troop once and reject worker, opponent and building");
        Equal(0, p.Runtime.Group(1).Count, "army_select: new member moves from its old slot");
        Equal("60,61,62,63,64,65", Sel(p), "army_select: adding keeps the active selection");
        GroupGesture(4, swipe);
        Equal(2, p.Runtime.Group(4).Count, "army_select: repeated swipe does not duplicate members");
        GroupGesture(4, Vector2.zero);
        Equal("60,62", Sel(p), "army_select: occupied tap still recalls");
        Equal(GroupSelectResult.Centre, p.Runtime.Select(4), "army_select: repeat recall still requests centering");
        p.Select(63); GroupGesture(4, Vector2.zero, hold: true);
        Equal("63", string.Join(",", state.armyGroups.Members(4)), "army_select: hold still replaces, including workers");
        Equal(afterLoss, JsonUtility.ToJson(world), "army_select: group gestures issue no orders");
    }
}
