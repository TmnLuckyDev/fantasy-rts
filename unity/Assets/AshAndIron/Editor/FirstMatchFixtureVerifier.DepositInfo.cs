using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-078 deposit_info: with nothing selected a tap on a known mine, quarry or forest shows it (what is left, who gathers
// there); unknown ground answers as empty ground, a number out of sight is the remembered one, and selections keep their taps.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunDepositInfo() { var k = new System.Text.StringBuilder(); VerifyDepositInfo(k); Debug.Log("AI078_DEPOSIT_OK" + k); }

    static void VerifyDepositInfo(System.Text.StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            foreach (var map in FirstMatchMaps.Selectable) { DepositTaps(map); DepositAmounts(map); }
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" deposit_info=1");
    }

    static bool Shows(InputProbe p, int x, int y)
    {
        if (!p.Get<bool>("DepositShown")) return false;
        var pick = p.Get<FirstMatchDepositInfo.Pick>("depositPick");
        return pick.X == x && pick.Y == y;
    }

    static void DepositTaps(string map)
    {
        string at = "deposit_info " + map + ": ";
        var s = DepositMatch(map);
        var blank = BlankCell(s);
        var sites = FirstMatchDepositInfo.Sites(s);
        foreach (int r in new[] { 0, 2 })
        {
            True(FirstMatchWorkers.StartDeposit(s, 0, r, out int sx, out int sy), at + "a start deposit");
            True(FirstMatchDepositInfo.TryPick(s, sites, sx, sy, out var own) && own.Resource == r && own.X == sx && own.Y == sy, at + "the own start deposit is known from the first frame " + r);
        }
        FirstMatchWorkers.StartDeposit(s, 0, 0, out int mx, out int my);
        var worker = s.units.First(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        using (var p = new InputProbe(s))
        {
            var before = JsonUtility.ToJson(s);
            p.Touch(mx, my); True(Shows(p, mx, my) && p.Get<bool>("DeselectShown"), at + "a tap with nothing selected shows the mine, with DESELECT");
            Equal(before, JsonUtility.ToJson(s), at + "and writes nothing");
            p.Touch(blank.x, blank.y); True(!p.Get<bool>("DepositShown"), at + "a tap elsewhere ends it");
            p.Left(mx, my); True(Shows(p, mx, my), at + "a left click shows it too");
            p.Call("Deselect"); True(!p.Get<bool>("DepositShown"), at + "DESELECT ends it");
            p.Touch(mx, my); p.Select(worker.id); p.Call("DepositUpkeep"); True(!p.Get<bool>("DepositShown"), at + "selecting a unit ends it");
            p.Touch(mx, my); True(worker.order == "Gather" && !p.Get<bool>("DepositShown"), at + "a worker tapped onto it gathers as before, " + worker.order);
            var mine = new FirstMatchDepositInfo.Pick(mx, my, 0);
            Equal(1, FirstMatchDepositInfo.Gatherers(s, mine), at + "one own worker gathers there");
            var soldier = FirstMatchSimulation.Add(s, 900, 0, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Blade), worker.x, worker.y, 100);
            p.Select(soldier.id); p.Touch(mx, my); True(!p.Get<bool>("DepositShown"), at + "a soldier's tap shows no deposit");
            Equal(1, FirstMatchDepositInfo.Gatherers(s, mine), at + "soldiers do not count");
        }

        // Unknown ground gives nothing away; explored, it answers. A tap up on the painted art reaches the cell under it.
        var k = DepositMatch(map);
        foreach (int r in new[] { 0, 1, 2 })
        {
            var far = sites.Where(d => d.Resource == r && !FirstMatchDepositInfo.Known(k, d)).ToList();
            True(far.Count > 0, at + "an unexplored deposit " + r);
            var d0 = far[0];
            True(!FirstMatchDepositInfo.TryPick(k, sites, d0.X, d0.Y, out var none) || none.X != d0.X || none.Y != d0.Y, at + "an unexplored deposit is not picked " + r);
            using var p = new InputProbe(k);
            p.Touch(d0.X, d0.Y); True(!Shows(p, d0.X, d0.Y), at + "nor shown " + r);
            k.humanVisibility[d0.Y * FirstMatchTerrain.Width(k) + d0.X] = 1;
            p.Touch(d0.X, d0.Y); True(Shows(p, d0.X, d0.Y), at + "explored, it is shown " + r);
            True(FirstMatchDepositInfo.TryPick(k, sites, d0.X, d0.Y - 1, out var above) && above.Resource == r, at + "also from its art above " + r);
            k.humanVisibility[d0.Y * FirstMatchTerrain.Width(k) + d0.X] = 0;
        }

        // The second player of a room knows the start deposits of the other corner.
        var two = DepositMatch(map); FirstMatchKnownDeposits.SetSeat(two, 1);
        True(FirstMatchWorkers.StartDeposit(two, 1, 0, out int ex, out int ey) && FirstMatchDepositInfo.TryPick(two, sites, ex, ey, out var other) && other.X == ex && other.Y == ey, at + "seat 1 knows its own start mine");
    }

    static void DepositAmounts(string map)
    {
        string at = "deposit_info " + map + ": ";
        var s = DepositMatch(map);
        FirstMatchWorkers.StartDeposit(s, 0, 0, out int x, out int y);
        var mine = new FirstMatchDepositInfo.Pick(x, y, 0); int cell = y * FirstMatchTerrain.Width(s) + x;
        var memory = new FirstMatchDepositInfo.Memory(); var sites = FirstMatchDepositInfo.Sites(s);
        Equal(FirstMatchDepositInfo.Unlimited, FirstMatchDepositInfo.Amount(s, mine, memory).full, at + "unlimited stock does not run out");

        s.settings.stock = new[] { 500, 500, 500 };
        s.humanVisibility[cell] = 0; FirstMatchDeposits.Take(s, 0, x, y, 30); memory.Observe(s, sites);
        Equal(FirstMatchDepositInfo.UnknownAmount, FirstMatchDepositInfo.Amount(s, mine, memory).full, at + "never in sight: no number");
        s.humanVisibility[cell] = 2; memory.Observe(s, sites);
        Equal("470 gold left", FirstMatchDepositInfo.Amount(s, mine, memory).full, at + "in sight: what is left");
        s.humanVisibility[cell] = 1; FirstMatchDeposits.Take(s, 0, x, y, 100); memory.Observe(s, sites);
        Equal("470 left when seen", FirstMatchDepositInfo.Amount(s, mine, memory).full, at + "out of sight: the remembered number, not the true one");
        s.humanVisibility[cell] = 2; FirstMatchDeposits.Take(s, 0, x, y, 1000);
        Equal(FirstMatchDepositInfo.Gone, FirstMatchDepositInfo.Amount(s, mine, memory).full, at + "emptied");
    }
}
