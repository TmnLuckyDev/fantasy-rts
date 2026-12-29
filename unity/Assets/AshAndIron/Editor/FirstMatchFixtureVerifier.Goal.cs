using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-419: goal_419
{
    // The goal line, its arrow (only toward what the minimap marks), the enemy headquarters bar under fog, and an attack mark that is not a square.
    static void VerifyGoal(System.Text.StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        var logged = Debug.unityLogger.filterLogType; // the matches and orders of this stage are not new pins
        try { Debug.unityLogger.filterLogType = LogType.Warning; FirstMatchAtlasArt.Force(true); GoalDirection(); GoalTimeAndHits(); GoalInTheRuntime(); }
        finally { Debug.unityLogger.filterLogType = logged; FirstMatchAtlasArt.Force(was); }
        keys.Append(" goal_419=1");
    }

    // The arrow's cell is the enemy headquarters' own cell on every map, from either start (an online guest sits at the second one).
    static void GoalDirection()
    {
        foreach (var map in FirstMatchMaps.Selectable)
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup(), map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map));
            for (int seat = 0; seat < 2; seat++)
            {
                var hall = FirstMatchGoal.EnemyHall(s);
                True(FirstMatchGoal.EnemyStart(s, FirstMatchTerrain.Of(s)?.Map.Width ?? 36, out int x, out int y), "goal_419: the enemy start is known on " + map);
                True(Mathf.Abs(x - hall.x) <= 1 && Mathf.Abs(y - hall.y) <= 1, "goal_419: " + map + " seat " + seat + " points at " + x + "," + y + ", the headquarters is at " + hall.x + "," + hall.y);
                foreach (var u in s.units) u.team = 1 - u.team;
            }
        }
        Equal("Destroy the Great Hall", FirstMatchGoal.Line(FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings())), "goal_419: the goal names the enemy headquarters");
        Equal("Destroy the Necropolis", FirstMatchGoal.Line(FirstMatchSimulation.NewMatchOnMap(new MatchSetup { opponentRace = "undead" }, ClassicSettings())), "goal_419: by race");
        var mirror = FirstMatchSimulation.NewMatchOnMap(new MatchSetup { opponentRace = MatchSetup.Human }, ClassicSettings());
        Equal("Destroy the enemy Town Hall", FirstMatchGoal.Line(mirror), "goal_419: a mirror match says whose");
        True(System.Array.IndexOf(FirstMatchSetupScreen.HowLines, FirstMatchGoal.HowLine) >= 0, "goal_419: HOW TO PLAY states the goal");
    }

    static void GoalRun(FirstMatchGoal g, MatchState s, float seconds, bool counting = true) { for (float t = 0; t < seconds; t += .1f) g.Frame(s, .1f, counting); }

    static void GoalTimeAndHits()
    {
        var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        var g = new FirstMatchGoal();
        g.Frame(s, 0f, true); Equal(1f, g.Alpha, "goal_419: shown at match start");
        GoalRun(g, s, 30f, false); Equal(1f, g.Alpha, "goal_419: a menu or a pause holds it");
        GoalRun(g, s, FirstMatchGoal.ShowSeconds + 1f); Equal(0f, g.Alpha, "goal_419: it fades after a few seconds");
        var loaded = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s));
        g.Frame(loaded, 0f, true); Equal(1f, g.Alpha, "goal_419: a match resumed from a save shows it again");
        g.Ordered(loaded); GoalRun(g, loaded, FirstMatchGoal.FadeSeconds + .2f); Equal(0f, g.Alpha, "goal_419: the first order ends it");
        g.Frame(loaded, .1f, true); Equal(0f, g.Alpha, "goal_419: once");

        var hall = FirstMatchGoal.EnemyHall(s); g = new FirstMatchGoal();

        void Fog(int v) { for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = v; }
        Fog(0); g.Frame(s, 0f, true); hall.hp -= 5; g.Frame(s, 0f, true);
        True(!g.Hitting(s), "goal_419: no bar for a headquarters in the fog");
        Fog(2); g.Frame(s, 0f, true); True(!g.Hitting(s), "goal_419: a loss that happened out of sight is no hit");
        s.tick++; hall.hp -= 5; g.Frame(s, 0f, true); True(g.Hitting(s), "goal_419: a seen hit shows the bar");
        s.tick += FirstMatchGoal.HitLinger - 1; g.Frame(s, 0f, true); True(g.Hitting(s), "goal_419: it stays a few seconds");
        Fog(1); g.Frame(s, 0f, true); True(!g.Hitting(s), "goal_419: explored but not seen now hides it at once");
        Fog(2); g.Frame(s, 0f, true); True(g.Hitting(s), "goal_419: back in sight within the time");
        s.tick++; g.Frame(s, 0f, true); True(!g.Hitting(s), "goal_419: gone a few seconds after the last hit");

        var ring = FirstMatchGoal.MarkPixels(); int n = FirstMatchGoal.MarkTextureSize;
        True(ring[n / 2 * n + n / 2].a == 0 && ring[n / 2 * n + n - 4].a > 200 && ring[0].a == 0, "goal_419: the attack mark is a hollow ring, not a square");
        foreach (var p in FirstMatchGoal.ChevronPixels(0f)) True(p.a == 0 || p.r <= p.b + 1, "goal_419: the goal arrow has no red of the attack arrow");
    }

    static void GoalInTheRuntime()
    {
        foreach (var px in new[] { new Vector2(320, 693), new Vector2(360, 640), new Vector2(412, 915) })
        {
            var l = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
            foreach (var online in new[] { false, true })
            {
                var slot = FirstMatchGoal.Slot(l, true, online, FirstMatchHud.FontUnits(l.CssScale) * 1.35f + 20);
                True(slot.width >= 200 && slot.xMin >= 0 && slot.xMax <= l.Width && slot.yMin >= l.Top.yMax && !slot.Overlaps(l.MiniBig), "goal_419: the line and the bar fit under the top bar at " + px + ": " + slot);
            }
        }
        var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        using var stage = new TouchStage(s);
        var p = stage.P; var h = FirstMatchHud.Compute(824, 1678, new Rect(0, 0, 824, 1678));
        p.Set("hud", h); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
        float close = Mathf.Max(12.8f, 7f / stage.Cam.aspect);
        var goal = p.Get<FirstMatchGoal>("goal"); goal.Frame(s, 0f, true);

        stage.Frame(hall, close);
        var args = new object[] { h, null, null, null, null };
        p.Call("GoalLayout", args);
        var line = (Rect)args[1]; var arrow = (Rect)args[2];
        True(line.width > 0 && arrow.width == 0, "goal_419: AI-431 no arrow to a base that has not been found: " + line + " " + arrow);
        var theirs = FirstMatchGoal.EnemyHall(s); s.humanVisibility[theirs.y * FirstMatchTerrain.Width(s) + theirs.x] = 1;
        goal.Frame(s, 0f, true); args = new object[] { h, null, null, null, null }; p.Call("GoalLayout", args);
        line = (Rect)args[1]; arrow = (Rect)args[2];
        True(line.width > 0 && arrow.width > 0 && !arrow.Overlaps(line) && !arrow.Overlaps(h.MiniBig) && !arrow.Overlaps(h.Bottom), "goal_419: the line and the arrow at match start: " + line + " " + arrow);

        stage.Cam.transform.position += new Vector3(0, 0, -60);
        args = new object[] { h, null, null, null, null }; p.Call("GoalLayout", args);
        True(((Rect)args[2]).width > 0, "goal_419: the arrow with the base off screen");
        var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
        alert.Observe(s); s.tick++; hall.hp -= 5; alert.Observe(s);
        args = new object[] { h, null, null, null, null }; p.Call("GoalLayout", args);
        True(((Rect)args[1]).width > 0 && ((Rect)args[2]).width == 0, "goal_419: the goal arrow gives way to the attack alert");

        p.Call("SendIdleToWork");
        GoalRun(goal, s, FirstMatchGoal.FadeSeconds + .2f);
        Equal(0f, goal.Alpha, "goal_419: an order given in the runtime ends the goal line");
    }
}
