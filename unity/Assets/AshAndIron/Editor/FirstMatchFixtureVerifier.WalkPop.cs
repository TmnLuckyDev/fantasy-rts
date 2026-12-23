using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-415 walk_pop: real matches drawn through the runtime's own RenderUnits, at 60 fps and at an uneven 16 to 50 ms frame time. For every drawn unit the
// step between two frames is held against the unit's normal walking step for that frame time. Reads only.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunWalkPop() { var k = new StringBuilder(); VerifyWalkPop(k); Debug.Log("AI415_WALK_POP_SUCCEEDED" + k); } // quick entry for this card alone

    const float PopLimit = 1.5f;

    sealed class PopStats
    {
        public int Frames, Samples, Over, Blocked, OwnBlocked, Moving, Slide, Behind, Turns;
        public float Ratio, Step, Lag, CellLag, Longest;
        public readonly SortedDictionary<string, int> Slides = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, (int n, float cells)> Causes = new SortedDictionary<string, (int, float)>(StringComparer.Ordinal);
        static string N(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        public override string ToString()
        {
            var t = new StringBuilder("frames=" + Frames + " unit_frames=" + Samples + " max_step_x_normal=" + N(Ratio) + " max_step_cells=" + N(Step) + " over_1_5=" + Over
                + " max_behind_interpolated_cells=" + N(Lag) + " max_from_cell=" + N(CellLag) + " in_blocked_cell=" + Blocked + " of_which_sim_route_free=" + OwnBlocked + " moving_frames=" + Moving + " moving_without_walk_clip=" + Slide + " behind_over_1_1_cells_share_pct=" + N(100f * Behind / Math.Max(1, Samples)) + " longest_behind_s=" + N(Longest) + " causes=");
            foreach (var c in Causes) t.Append("[" + c.Key + " n=" + c.Value.n + " max=" + N(c.Value.cells) + "]");
            foreach (var c in Slides) t.Append("{" + c.Key + " n=" + c.Value + "}");
            return t.ToString();
        }
    }

    static void VerifyWalkPop(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // runtime lines must not reach the pins
        var lines = new List<string>(); var all = new List<PopStats>();
        try
        {
            FirstMatchAtlasArt.Force(true);
            foreach (var uneven in new[] { false, true })
            {
                var total = new PopStats();
                foreach (var scene in new[] { "walk", "group", "chase", "blocked", "work" }) { var one = new PopStats(); PopRun(scene, uneven, one, total); lines.Add((uneven ? "uneven " : "60fps ") + scene + " " + one); }
                lines.Add((uneven ? "uneven " : "60fps ") + "all " + total); all.Add(total);
            }
            lines.Add(PopTeleports());
            lines.Add(PopCost());
            foreach (var total in all)
            {
                True(total.Samples > 3000, "walk_pop: real walking was drawn");
                True(total.Ratio <= PopLimit + .02f && total.Over == 0, "walk_pop: no drawn step over 1.5 walking steps, " + total);
                True(total.Lag < FirstMatchMotion.SnapCells && total.Behind <= total.Samples / 10, "walk_pop: the drawn unit stays near the simulation, " + total);
                True(total.Slide <= total.Moving / 20, "walk_pop: a moving unit walks, " + total);
            }
        }
        finally { FirstMatchMotion.FixedFrame = 0f; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; foreach (var line in lines) Debug.Log("ART415 " + line); }
        keys.Append(" walk_pop=1");
    }

    static MatchUnit PopPut(MatchState s, int team, Role role, int x, int y)
    {
        var race = team == 0 ? MatchSetup.Human : MatchSetup.Orc;
        for (var k = 0; k < 60 && (!FirstMatchTerrain.IsPassable(s, x, y) || s.units.Exists(o => o.x == x && o.y == y) || s.buildings.Exists(b => b.x == x && b.y == y)); k++) { x++; if (k % 6 == 5) { x -= 6; y++; } }
        var u = new MatchUnit { id = s.nextId++, team = team, kind = FirstMatchRaces.Kind(race, role), x = x, y = y, targetX = x, targetY = y, order = "Idle" };
        u.hp = FirstMatchCombatFx.MaxHp(u); s.units.Add(u); return u;
    }

    static void PopOrder(MatchState s, List<MatchUnit> group, string order, int x, int y)
    {
        var ids = group.FindAll(u => u.hp > 0).ConvertAll(u => u.id).ToArray();
        if (ids.Length == 1) FirstMatchSimulation.Issue(s, group[0].team, ids[0], order, x, y, 0);
        else if (ids.Length > 1) FirstMatchSimulation.IssueGroup(s, group[0].team, ids, order, x, y, out _);
    }

    // The nearest wide open ground to the home Hall (11 by 14 cells), the stage for the scripted walks.
    static void PopGround(MatchState s, out int cx, out int cy)
    {
        var hall = ArtHall(s); cx = 0; cy = 0; var best = int.MaxValue;
        for (var y = 6; y < 58; y++) for (var x = 8; x < 58; x++)
        {
            var d = Math.Abs(x - hall.x) + Math.Abs(y - hall.y);
            if (d >= best || d < 10 || !PileOpen(s, x, y)) continue;
            best = d; cx = x; cy = y;
        }
        True(best < int.MaxValue, "walk_pop: there is open ground");
    }

    // A scripted match: the setup, then orders at given ticks. The same every time.
    static (MatchState s, Action<int> orders, int ticks, int cx, int cy) PopScene(string scene)
    {
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        PopGround(s, out var cx, out var cy);
        var hall = ArtHall(s);
        if (scene == "walk")
        {   // single units of different paces: a walk, an order change halfway, a stop halfway, a walk back
            var units = new List<MatchUnit>(); var roles = new[] { Role.Worker, Role.Blade, Role.Polearm, Role.Ranged, Role.Scout, Role.Heavy };
            for (var i = 0; i < roles.Length; i++) units.Add(PopPut(s, 0, roles[i], cx - 5, cy - 3 + i));
            return (s, t =>
            {
                for (var i = 0; i < units.Count; i++)
                {
                    var one = new List<MatchUnit> { units[i] };
                    if (t == 1 || t == 160) PopOrder(s, one, "Move", cx + 6, cy + 3 - i);
                    if (t == 23 + i) PopOrder(s, one, "Move", cx - 4, cy - 3 + i); // turns around mid-step
                    if (t == 57 + i) PopOrder(s, one, "Move", cx + 3, cy + 3 - i);
                    if (t == 81 + i) PopOrder(s, one, "Stop", 0, 0);
                    if (t == 101 + i) PopOrder(s, one, "Move", cx, cy - 3);
                    if (t == 133 + i) PopOrder(s, one, "Advance", cx - 6, cy + 3);
                }
            }, 320, cx, cy);
        }
        if (scene == "group")
        {   // a group that turns, redirects, retreats and stops; the second half with Troop Speed research (faster strides)
            var units = new List<MatchUnit>();
            for (var i = 0; i < 18; i++) units.Add(PopPut(s, 0, i < 8 ? Role.Blade : i < 12 ? Role.Polearm : i < 16 ? Role.Ranged : Role.Scout, cx - 6 + i % 3, cy - 3 + i / 3));
            return (s, t =>
            {
                if (t == 1) PopOrder(s, units, "Move", cx + 6, cy);
                if (t == 45) PopOrder(s, units, "Move", cx, cy + 3);
                if (t == 90) PopOrder(s, units, "Retreat", hall.x, hall.y);
                if (t == 140)
                {
                    s.settings.progression = true; var p = FirstMatchProgression.Start(s); s.progression = p;
                    p.research[Array.IndexOf(FirstMatchProgression.LineIds, FirstMatchProgression.Speed)] = FirstMatchProgression.MaxResearchLevel;
                    PopOrder(s, units, "Move", cx + 6, cy + 2);
                }
                if (t == 230) PopOrder(s, units, "Stop", 0, 0);
                if (t == 240) PopOrder(s, units, "Advance", cx - 5, cy - 2);
            }, 340, cx, cy);
        }
        if (scene == "chase")
        {   // fighters chase enemies that run, turn and come back
            var ours = new List<MatchUnit>(); var theirs = new List<MatchUnit>();
            for (var i = 0; i < 8; i++) ours.Add(PopPut(s, 0, i < 4 ? Role.Blade : i < 6 ? Role.Ranged : Role.Scout, cx - 5, cy - 3 + i));
            for (var i = 0; i < 5; i++) theirs.Add(PopPut(s, 1, i < 3 ? Role.Blade : Role.Scout, cx - 1, cy - 2 + i));
            foreach (var u in theirs) u.hp = FirstMatchCombatFx.MaxHp(u) * 4;
            return (s, t =>
            {
                if (t == 1) for (var i = 0; i < ours.Count; i++) if (ours[i].hp > 0) FirstMatchSimulation.Issue(s, 0, ours[i].id, "Attack", 0, 0, theirs[i % theirs.Count].id);
                if (t == 4 || t == 90) PopOrder(s, theirs, "Move", cx + 6, cy + 3);
                if (t == 50 || t == 130) PopOrder(s, theirs, "Move", cx - 2, cy - 3);
                if (t == 70 || t == 150) PopOrder(s, ours, "Advance", cx + 6, cy);
                if (t == 180) PopOrder(s, theirs, "Advance", cx - 6, cy + 3);
            }, 320, cx, cy);
        }
        if (scene == "blocked")
        {   // a wall of buildings with one gap, a crowd through it, and a building raised on the way
            var race = MatchSetup.Human;
            for (var y = cy - 3; y <= cy + 3; y++) if (y != cy) { var b = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Farm), cx, y, "Ready"); s.buildings.Add(b); }
            var units = new List<MatchUnit>();
            for (var i = 0; i < 14; i++) units.Add(PopPut(s, 0, i < 10 ? Role.Blade : Role.Scout, cx - 6 + i % 3, cy - 3 + i / 3));
            return (s, t =>
            {
                if (t == 1) PopOrder(s, units, "Move", cx + 5, cy);
                if (t == 60) { var b = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Farm), cx + 2, cy, "Ready"); if (!s.units.Exists(u => u.x == b.x && u.y == b.y)) s.buildings.Add(b); }
                if (t == 120) PopOrder(s, units, "Move", cx - 5, cy + 1);
                if (t == 175) PopOrder(s, units, "Move", cx + 4, cy - 2);
            }, 300, cx, cy);
        }
        var workers = new List<MatchUnit>(); // workers go to work and back, are pulled off and sent back
        for (var i = 0; i < 6; i++) workers.Add(PopPut(s, 0, Role.Worker, hall.x - 3 + i, hall.y + 3));
        s.bank[0] = s.bank[1] = s.bank[2] = 900;
        return (s, t =>
        {
            if (t == 1 || t == 420) for (var i = 0; i < workers.Count; i++) FirstMatchSimulation.Issue(s, 0, workers[i].id, "Gather", i < 4 ? 0 : 1, 0, 0);
            if (t == 330) PopOrder(s, workers, "Move", cx, cy);
        }, 700, hall.x, hall.y);
    }

    // One frame of the runtime: whole ticks from the accumulator, then its own RenderUnits.
    static void PopRun(string scene, bool uneven, PopStats one, PopStats total)
    {
        var (s, orders, ticks, cx, cy) = PopScene(scene);
        var centre = new MatchUnit { x = cx, y = cy };
        var random = new System.Random(415);
        var last = new Dictionary<int, (Vector2 drawn, Vector2 spread, Vector2 next, int x, int y, bool walking, string order, int work)>();
        var lagging = new Dictionary<int, float>(); // seconds a unit has been drawn over 1.1 cells behind
        using (var stage = new TouchStage(s))
        {
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            var motion = (FirstMatchMotion)PilePrivate(art, "motion");
            var accumulator = 0f; var tick = 0; var frame = 0;
            while (tick < ticks)
            {
                var dt = uneven ? random.Next(16, 51) * .001f : 1f / 60f; frame++;
                if (uneven && frame % 90 == 0) dt = .15f; // a hitch: three ticks in one frame
                accumulator += dt;
                while (accumulator >= .05f) { accumulator -= .05f; orders(++tick); FirstMatchSimulation.Step(s, NoThink); }
                FirstMatchMotion.FixedFrame = dt; stage.P.Set("accumulator", accumulator); stage.Frame(centre, 17.3f);
                var views = stage.P.Get<Dictionary<int, GameObject>>("views");
                one.Frames++; total.Frames++;
                foreach (var u in s.units)
                {
                    if (FirstMatchSimulation.IsHeadquarters(u)) continue;
                    if (u.hp <= 0 || !views.TryGetValue(u.id, out var v) || !v.activeInHierarchy) { last.Remove(u.id); continue; }
                    var drawn = new Vector2(v.transform.position.x, v.transform.position.z);
                    var spread = motion.SpreadOf(u.id); var feet = drawn - spread;
                    var c = u.walking ? FirstMatchSimulation.NextCell(s, u) : new Cell(u.x, u.y); var next = new Vector2(c.x, c.y);
                    var progress = u.walking ? FirstMatchRuntime.StepProgress(u.movement, accumulator / .05f, FirstMatchSimulation.Pace(u), (int)stage.P.Ret("StepDebt", u)) : 0f;
                    var behind = (feet - Vector2.Lerp(new Vector2(u.x, u.y), next, progress)).magnitude;
                    var fromCell = (feet - new Vector2(u.x, u.y)).magnitude;
                    var blocked = FirstMatchRaces.IsShip(u.kind) ? false : PopBlocked(s, Mathf.RoundToInt(feet.x), Mathf.RoundToInt(feet.y));
                    var clip = ViewSprite(stage, u.id).sprite.name;
                    if (last.TryGetValue(u.id, out var was) && Math.Abs(u.x - was.x) < 3 && Math.Abs(u.y - was.y) < 3)
                    {
                        var moved = (drawn - was.drawn).magnitude;
                        var normal = 20f * (1f + .05f * FirstMatchProgression.Level(s, u.team, FirstMatchProgression.Speed)) / FirstMatchSimulation.Pace(u) * dt;
                        var ratio = moved / normal;
                        var mine = u.order == "Gather" && was.order == "Gather" && u.cargo == 0 && (u.work > 0 || was.work > 0) && !u.walking;
                        var moving = moved > .5f * dt; // half a cell a second or faster
                        var walkClip = clip.StartsWith("walk-", StringComparison.Ordinal); var painted = FirstMatchAtlasArt.Has(u.kind, FirstMatchRaces.RaceOf(s, u.team)); // classic art has no walk clip
                        lagging.TryGetValue(u.id, out var late); late = !mine && behind > 1.1f ? late + dt : 0f; lagging[u.id] = late;
                        var routeFree = !PopBlocked(s, u.x, u.y) && !PopBlocked(s, c.x, c.y);
                        foreach (var st in new[] { one, total })
                        {
                            st.Samples++; st.Ratio = Mathf.Max(st.Ratio, ratio); st.Step = Mathf.Max(st.Step, moved); st.Lag = Mathf.Max(st.Lag, mine ? 0f : behind); st.CellLag = Mathf.Max(st.CellLag, mine ? 0f : fromCell);
                            if (blocked) { st.Blocked++; if (routeFree) st.OwnBlocked++; }
                            if (late > 0f) st.Behind++; st.Longest = Mathf.Max(st.Longest, late);
                            if (painted && moving) { st.Moving++; if (!walkClip) { st.Slide++; var key = u.kind + "/" + u.order + (u.walking ? "/walking/" : "/standing/") + clip.Split('-')[0]; st.Slides.TryGetValue(key, out var had); st.Slides[key] = had + 1; } }
                        }
                        if (ratio > PopLimit + .02f)
                        {
                            var cause = (spread - was.spread).magnitude > .5f * normal ? "fan_out_offset" : mine || (was.order == "Gather" && was.work > 0 && was.work != u.work) ? "mine_swing"
                                : u.order != was.order && u.walking && was.walking ? "order_change_halfway" : was.walking && !u.walking ? "stopped_mid_step" : !was.walking && u.walking ? "start"
                                : u.x != was.x || u.y != was.y ? (dt > .06f ? "cell_step_after_slow_frame" : "cell_step") : next != was.next ? "path_cell_changed_mid_step" : "progress_jump";
                            foreach (var st in new[] { one, total }) { st.Over++; st.Causes.TryGetValue(cause, out var had); st.Causes[cause] = (had.n + 1, Mathf.Max(had.cells, moved)); }
                        }
                    }
                    last[u.id] = (drawn, spread, next, u.x, u.y, u.walking, u.order, u.work);
                }
            }
            FirstMatchMotion.FixedFrame = 0f;
        }
    }

    static bool PopBlocked(MatchState s, int x, int y) => !FirstMatchTerrain.IsPassable(s, x, y) || s.buildings.Exists(b => b.hp > 0 && b.x == x && b.y == y) || s.units.Exists(h => FirstMatchSimulation.IsHeadquarters(h) && h.x == x && h.y == y);

    // True teleports are placed at once: a new unit (spawn at the door, unload from a ship: its view is new), a loaded match, a unit back out of the fog.
    static string PopTeleports()
    {
        var (s, _, _, cx, cy) = PopScene("walk");
        var centre = new MatchUnit { x = cx, y = cy };
        var u = s.units.Find(o => !FirstMatchSimulation.IsHeadquarters(o));
        using (var stage = new TouchStage(s))
        {
            FirstMatchMotion.FixedFrame = 1f / 60f;
            Vector2 At() { stage.Frame(centre, 17.3f); var p = stage.P.Get<Dictionary<int, GameObject>>("views")[u.id].transform.position; return new Vector2(p.x, p.z); }
            void Placed(string label) => True((At() - new Vector2(u.x, u.y)).magnitude < .45f, "walk_pop: " + label + " is drawn at its cell at once");
            Placed("a first sight");
            s.units.Remove(u); stage.Frame(centre, 17.3f); u.x += 6; u.targetX = u.x; s.units.Add(u); Placed("an unload");
            u.x -= 6; u.targetX = u.x; Placed("a jump of six cells");
            u.y += 4; u.targetY = u.y; stage.P.Call("ResetPresentationViews"); Placed("a loaded match");
            // an online correction of a cell and a half is glided, not popped
            var from = At(); u.x += 1; u.y += 1; u.targetX = u.x; u.targetY = u.y; var step = (At() - from).magnitude;
            True(step <= 1.5f * 20f / FirstMatchSimulation.Pace(u) / 60f + .001f, "walk_pop: a small correction glides, step " + step);
            for (var i = 0; i < 90; i++) At();
            Placed("after the glide");
            FirstMatchMotion.FixedFrame = 0f;
        }
        return "teleports first_sight=1 unload=1 jump=1 load=1 small_correction_glides=1";
    }

    // The motion pass with 1,000 walking units.
    static string PopCost()
    {
        var motion = new FirstMatchMotion(); var frames = 200; var n = 1000;
        for (var i = 0; i < n; i++) motion.Sample(i + 1, new Vector2(i % 40, i / 40), new Vector2(i % 40 + 1, i / 40), 0f, true, true);
        FirstMatchMotion.FixedFrame = 1f / 60f;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var f = 1; f <= frames; f++) for (var i = 0; i < n; i++)
            PopSample(motion, i + 1, new Vector2(i % 40, i / 40), new Vector2(i % 40 + 1, i / 40), f % 27 / 27f);
        var ms = watch.Elapsed.TotalMilliseconds / frames;
        FirstMatchMotion.FixedFrame = 0f;
        return "cost units=1000 motion_ms_per_frame=" + ms.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    }

    static void PopSample(FirstMatchMotion motion, int id, Vector2 cell, Vector2 next, float progress) => motion.Glide(id, cell, motion.Sample(id, cell, next, progress, true, true), 20f / 9f, true);
}
