using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyEconomyInfo(StringBuilder autoKeys)
    {
        VerifyEconomyWorkers();
        VerifyEconomyIncome();
        VerifyEconomyRepair();
        VerifyEconomyLayout();
        autoKeys.Append(" economy_info=1");
    }

    static void VerifyEconomyWorkers()
    {
        var state = new MatchState();
        string[] orders = { "Gather", "Gather", "Gather", "Build", FirstMatchSimulation.RepairOrder, "Idle", "Stop", "Move" };
        for (int i = 0; i < orders.Length; i++)
            state.units.Add(new MatchUnit { id = i + 1, team = 0, hp = 20, kind = FirstMatchRaces.Peasant, resource = i, order = orders[i] });
        state.units.Add(new MatchUnit { id = 9, team = 0, hp = 0, kind = FirstMatchRaces.Peasant, order = "Idle" });
        state.units.Add(new MatchUnit { id = 10, team = 0, hp = 20, kind = FirstMatchRaces.Footman, order = "Idle" });
        state.units.Add(new MatchUnit { id = 11, team = 1, hp = 20, kind = FirstMatchRaces.Peon, order = "Gather", resource = 2 });
        var count = FirstMatchEconomyInfo.CountWorkers(state);
        True(count.Gold == 1 && count.Wood == 1 && count.Stone == 1 && count.Building == 1 && count.Repairing == 1 && count.Idle == 2,
            "economy info counts only living own workers and keeps moving workers out of idle");

        var room = new RoomMatchView(new OracleMatchView(() => state), 1, () => false);
        var shadow = new MatchState();
        FirstMatchRuntime.FillShadow(shadow, room);
        count = FirstMatchEconomyInfo.CountWorkers(shadow);
        True(count.Gold == 0 && count.Wood == 0 && count.Stone == 1 && count.Building == 0 && count.Repairing == 0 && count.Idle == 0,
            "economy info follows the local seat in seat 1");
        var totals = FirstMatchEconomyInfo.Deliveries.From(new RoomMatchView(new ResultStatsView(), 1, () => false));
        True(totals.Gold == 11 && totals.Wood == 12 && totals.Stone == 13, "economy income reads all three own delivery counters in seat 1");
    }

    static void VerifyEconomyIncome()
    {
        var state = FirstMatchSimulation.NewMatch();
        var window = new FirstMatchEconomyInfo.IncomeWindow();
        window.Observe(state.tick, FirstMatchEconomyInfo.Deliveries.From(state));
        Accept(state, 0, 2, "Gather", 0, 0, 0);
        for (int i = 0; i < 500 && state.stats.gathered[0] == 0; i++)
        {
            FirstMatchSimulation.Step(state, NoThink);
            window.Observe(state.tick, FirstMatchEconomyInfo.Deliveries.From(state));
        }
        int deliveryTick = state.tick, delivered = state.stats.gathered[0];
        True(delivered > 0, "economy income observed a real worker delivery");
        Accept(state, 0, 2, "Stop", 0, 0, 0);
        state.bank[0] -= delivered;
        state.stats.gathered[3] += delivered;
        for (int i = 0; i < 30; i++)
        {
            FirstMatchSimulation.Step(state, NoThink);
            window.Observe(state.tick, FirstMatchEconomyInfo.Deliveries.From(state));
        }
        True(window.TryIncome(out var income) && income.Gold == delivered && income.Wood == 0 && income.Stone == 0,
            "economy income ignores spending and the opponent");

        const long saveStamp = 1234;
        string save = MatchSaveStore.Text(state);
        string cache = window.ToCache(saveStamp);
        var resumed = MatchSaveStore.Parse(save);
        var resumedWindow = new FirstMatchEconomyInfo.IncomeWindow();
        var savedTotals = FirstMatchEconomyInfo.Deliveries.From(resumed);
        True(!resumedWindow.RestoreCache(cache, saveStamp + 1, resumed.tick, savedTotals), "economy income refuses a stale HUD cache");
        True(resumedWindow.RestoreCache(cache, saveStamp, resumed.tick, savedTotals), "economy income restores the rolling history");
        True(resumedWindow.TryIncome(out income) && income.Gold == delivered, "economy income survives a mid-window save and resume");
        Equal(save, MatchSaveStore.Text(state), "economy cache serialization leaves match save text unchanged");

        int expiry = deliveryTick + FirstMatchEconomyInfo.WindowTicks;
        resumedWindow.Observe(expiry - 1, savedTotals);
        True(resumedWindow.TryIncome(out income) && income.Gold == delivered, "delivery stays through the last tick of the window");
        resumedWindow.Observe(expiry, savedTotals);
        True(resumedWindow.TryIncome(out income) && income.Gold == 0, "delivery expires at the 60-second boundary");
    }

    static void VerifyEconomyRepair()
    {
        var state = RepairArena(400, 20, 20);
        var building = RepairSite(state);
        var estimate = FirstMatchEconomyInfo.EstimateRepair(state, building);
        Equal(FirstMatchSimulation.RepairMaxHp(state, building), estimate.MaxHp, "economy repair uses the building health table");
        Accept(state, 0, 41, FirstMatchSimulation.RepairOrder, 0, 0, building.id);
        RepairSteps(state, 1);
        var inProgress = FirstMatchEconomyInfo.EstimateRepair(state, building);
        Equal(estimate.Ticks - 1, inProgress.Ticks, "economy repair includes the current pulse's progress");
        RepairSteps(state, inProgress.Ticks - 1);
        True(building.hp < estimate.MaxHp, "economy repair still needs its last step");
        RepairSteps(state, 1);
        Equal(estimate.MaxHp, building.hp, "economy repair ETA matches the actual repair");
        Equal(estimate.Wood, 20 - state.bank[1], "economy repair matches wood spent");
        Equal(estimate.Stone, 20 - state.bank[2], "economy repair matches stone spent");

        state = RepairArena(100, 20, 20);
        building = RepairSite(state);
        building.kind = FirstMatchRaces.Wall;
        state.abilities.fortress |= 1;
        int pulse = FirstMatchWalls.RepairPulse(state, building);
        building.hp = FirstMatchSimulation.RepairMaxHp(state, building) - pulse - 1;
        var wall = FirstMatchEconomyInfo.EstimateRepair(state, building);
        True(wall.Wood == 0 && wall.Stone == 2 * FirstMatchSimulation.RepairStoneCost &&
            wall.Ticks == 2 * FirstMatchSimulation.RepairTicks, "economy repair uses fortified pulse size and stone-only wall rules");
        building.team = 1;
        Equal(0, FirstMatchEconomyInfo.EstimateRepair(state, building).Ticks, "economy repair hides enemy information");
        building.team = 0;
        building.order = "Building";
        Equal(0, FirstMatchEconomyInfo.EstimateRepair(state, building).Ticks, "economy repair skips unfinished buildings");
    }

    static void VerifyEconomyLayout()
    {
        foreach (var (w, h) in new[] { (360f, 640f), (412f, 915f) })
        foreach (float dpr in new[] { 1f, 2f, 3f })
        {
            var safe = new Rect(0, 0, w * dpr, h * dpr);
            var hud = FirstMatchHud.Compute(safe.width, safe.height, safe, dpr);
            float css = hud.Scale / dpr;
            for (int i = 0; i < hud.Resources.Length; i++)
            {
                var target = FirstMatchEconomyInfo.ResourceTarget(hud, i);
                True(target.width * css >= 43.99f && target.height * css >= 43.99f, "economy resource target is at least 44 CSS px");
                True(!target.Overlaps(hud.Base) && !target.Overlaps(hud.Menu) && !target.Overlaps(hud.Notice), "economy resource targets leave adjacent controls clear");
            }
            foreach (var layout in new[] { hud, FirstMatchHud.Shrunk(hud, false), FirstMatchHud.Shrunk(hud, true) })
            foreach (bool online in new[] { false, true })
            {
                var panel = FirstMatchEconomyInfo.Panel(layout, online);
                True(panel.height >= FirstMatchEconomyInfo.ContentHeight(layout) - .01f && panel.xMax <= layout.Width - layout.InsetR,
                    "economy info fits six lines and stays on screen");
                True(!panel.Overlaps(layout.Deselect) && !panel.Overlaps(layout.Stop) && !panel.Overlaps(layout.StopRow) &&
                    !panel.Overlaps(layout.UpperRow) && !panel.Overlaps(layout.LowerRow), "economy info leaves DESELECT, STOP and the command card clear");
                True(FirstMatchHud.FontUnits(layout.CssScale) * Mathf.Min(1, layout.Scale) >= 13.7f, "economy info respects the HUD font floor");
            }
        }
    }
}
