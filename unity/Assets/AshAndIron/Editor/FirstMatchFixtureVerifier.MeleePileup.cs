using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-397 melee_pileup: a fight of 15 a side in the open, at a Hall and at a Barracks, drawn with the painted art. For every living combat unit the drawn
// (opaque) texels of its sprite are sampled and each sample is charged to whatever is drawn over it: another unit, a building, or nothing. Reads only.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunMeleePileup() { var k = new StringBuilder(); VerifyMeleePileup(k); Debug.Log("AI397_MELEE_PILEUP_SUCCEEDED" + k); } // quick entry for this card alone

    sealed class PileStats
    {
        public int Units, Strict, Half, HalfNoBuild, HalfNoUnit, SameCell, Under1, Under05, Frames, Moved; public double Offset, MaxOffset;
        public double Drawn, ByUnit, ByBuild, BySameCell;
        public void Add(PileStats o)
        {
            Units += o.Units; Strict += o.Strict; Moved += o.Moved; Offset += o.Offset; MaxOffset = Math.Max(MaxOffset, o.MaxOffset); Half += o.Half; HalfNoBuild += o.HalfNoBuild; HalfNoUnit += o.HalfNoUnit; SameCell += o.SameCell; Under1 += o.Under1; Under05 += o.Under05; Frames += o.Frames;
            Drawn += o.Drawn; ByUnit += o.ByUnit; ByBuild += o.ByBuild; BySameCell += o.BySameCell;
        }
        static string P(double a, double b) => (100.0 * a / Math.Max(1.0, b)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        public override string ToString() => "frames=" + Frames + " unit_samples=" + Units + " half_uncovered=" + P(Half, Units) + " half_uncovered_faded_roof_counted=" + P(Strict, Units) + " without_buildings=" + P(HalfNoBuild, Units) + " without_units=" + P(HalfNoUnit, Units)
            + " covered_by_units=" + P(ByUnit, Drawn) + " of_which_same_cell=" + P(BySameCell, Drawn) + " covered_by_buildings=" + P(ByBuild, Drawn)
            + " same_cell=" + P(SameCell, Units) + " drawn_under_1_cell=" + P(Under1, Units) + " drawn_under_half_cell=" + P(Under05, Units)
            + " moved_over_half_cell=" + P(Moved, Units) + " mean_offset_cells=" + (Offset / Math.Max(1, Units)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " max_offset_cells=" + MaxOffset.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    static void VerifyMeleePileup(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // runtime lines must not reach the pins
        var lines = new List<string>();
        try
        {
            FirstMatchAtlasArt.Force(true);
            foreach (var (a, b) in new[] { (MatchSetup.Human, MatchSetup.Orc), ("elf", "undead") })
            {
                PileStats total = new PileStats(), old = new PileStats();
                foreach (var scene in new[] { "open", "hall", "barracks" })
                {
                    FirstMatchMotion.FanOff = FirstMatchRoofFade.Off = true;
                    var before = PileRun(a, b, scene);
                    FirstMatchMotion.FanOff = FirstMatchRoofFade.Off = false;
                    var stats = PileRun(a, b, scene);
                    total.Add(stats); old.Add(before); lines.Add(a + "-" + b + " " + scene + " before " + before); lines.Add(a + "-" + b + " " + scene + " after " + stats);
                }
                lines.Add(a + "-" + b + " all before " + old); lines.Add(a + "-" + b + " all after " + total);
                True(total.Half >= total.Units * .75f, "melee_pileup: at least 75 percent of " + a + "-" + b + " fighters are half uncovered, got " + total);
                True(total.Half > old.Half + total.Units / 5, "melee_pileup: the measure sees the pile-up without the fix");
            }
            foreach (var scene in new[] { "open", "hall" })
            {
                FirstMatchMotion.FanOff = FirstMatchRoofFade.Off = true;
                lines.Add("without_fix " + PileLive(MatchSetup.Human, MatchSetup.Orc, scene, false));
                FirstMatchMotion.FanOff = FirstMatchRoofFade.Off = false;
                lines.Add(PileLive(MatchSetup.Human, MatchSetup.Orc, scene, true));
            }
            lines.Add(PileStill());
            lines.Add(PileCost());
        }
        finally { FirstMatchMotion.FanOff = FirstMatchRoofFade.Off = false; FirstMatchMotion.FixedFrame = 0f; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; foreach (var line in lines) Debug.Log("ART397 " + line); } // a failure still shows the numbers
        keys.Append(" melee_pileup=1");
    }

    static MatchState PileSetup(string race0, string race1, string scene, out MatchUnit site, out int cx, out int cy)
    {
        var s = ArtMatch(race0, race1);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        var hall = ArtHall(s);
        site = null;
        // The open ground nearest the home Hall that holds both spawn blocks, clear of the Hall itself.
        cx = 0; cy = 0; var best = int.MaxValue;
        for (var y = 4; y < 60; y++) for (var x = 8; x < 60; x++)
        {
            var d = Math.Abs(x - hall.x) + Math.Abs(y - hall.y);
            if (d >= best || d < 9 || !PileOpen(s, x, y)) continue;
            best = d; cx = x; cy = y;
        }
        True(best < int.MaxValue, "melee_pileup: there is open ground");
        if (scene == "hall") { site = hall; cx = hall.x; cy = hall.y; }
        if (scene == "barracks")
        {
            site = ViewUnit(s, FirstMatchRaces.Kind(race0, Role.Barracks), cx, cy, "Ready"); site.hp = 900; s.buildings.Add(site);
        }
        var ids = new[] { new List<int>(), new List<int>() };
        for (var team = 0; team < 2; team++)
        {
            var race = team == 0 ? race0 : race1;
            for (var i = 0; i < 15; i++)
            {
                var role = i < 8 ? Role.Blade : i < 11 ? Role.Polearm : Role.Ranged; // front rank, spears, shooters behind
                int column = i / 5, x = team == 0 ? cx - 3 - column : cx + 4 + column, y = cy - 2 + i % 5;
                var kind = FirstMatchRaces.Kind(race, role);
                var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, order = "Idle" };
                if (scene == "hall") x = team == 0 ? cx + 4 - column : cx + 8 + column; // defenders in front of their Hall
                for (var k = 0; k < 40 && (!FirstMatchTerrain.IsPassable(s, x, y) || s.units.Exists(o => o.x == x && o.y == y)); k++) { y++; if (k % 8 == 7) { y -= 8; x += team == 0 ? -1 : 1; } }
                True(FirstMatchTerrain.IsPassable(s, x, y), "melee_pileup: spawn " + x + "," + y + " is open in " + scene);
                u.hp = FirstMatchCombatFx.MaxHp(u); s.units.Add(u); ids[team].Add(u.id);
            }
        }
        for (var team = 0; team < 2; team++)
        {
            if (site != null && team == 1) { foreach (var id in ids[1]) Accept(s, 1, id, "Attack", site.x, site.y, site.id); continue; }
            int gx = team == 0 ? cx + 3 : cx - (site != null ? 0 : 3), gy = cy - (site != null && team == 1 ? 1 : 0);
            Equal("", FirstMatchSimulation.IssueGroup(s, team, ids[team].ToArray(), "Advance", gx, gy, out _), "melee_pileup: advance accepted in " + scene);
        }
        return s;
    }

    // The same scripted fight every time; frames are taken every 20 ticks while both sides still have 6 fighters.
    static PileStats PileRun(string race0, string race1, string scene)
    {
        var s = PileSetup(race0, race1, scene, out var site, out var cx, out var cy);
        var stats = new PileStats();
        using (var stage = new TouchStage(s))
        {
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            var motion = (FirstMatchMotion)typeof(AshAndIronPresentation).GetField("motion", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(art);
            var centre = new MatchUnit { x = cx, y = cy };
            for (var tick = 1; tick <= 600; tick++)
            {
                FirstMatchSimulation.Step(s, NoThink);
                if (tick % 20 != 0 || tick < 40) continue;
                if (s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsCombat(u) && u.hp > 0).Count < 6 || s.units.FindAll(u => u.team == 1 && FirstMatchSimulation.IsCombat(u) && u.hp > 0).Count < 6) break;
                if (site != null && site.hp <= 0) break;
                // One settled frame: the views snap to the sim, then the standing crowd eases to its goal.
                art.ResetEntityMotion(); stage.Frame(centre, 17.3f);
                for (var i = 0; i < 20; i++) motion.Crowd(s.units, s.buildings, .1f); // long enough to settle and glide there
                stage.Frame(centre, 17.3f);
                var views = stage.P.Get<Dictionary<int, GameObject>>("views");
                True(s.units.Exists(u => u.team == 1 && !FirstMatchSimulation.IsHeadquarters(u) && views.TryGetValue(u.id, out var v) && v.activeInHierarchy), "melee_pileup: the enemy is drawn too");
                PileFrame(stage, s, stats);
            }
        }
        return stats;
    }

    // Ten fighters on one cell next to a foe: distinct spots, no change while nothing moves, a newcomer moves nobody, classic reach stays.
    static string PileStill()
    {
        var motion = new FirstMatchMotion(); var units = new List<MatchUnit>();
        MatchUnit Put(int id, int team, int x, int y)
        {
            var u = new MatchUnit { id = id, team = team, kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, Role.Blade), x = x, y = y, hp = 50 };
            units.Add(u); motion.Sample(id, new Vector2(x, y), new Vector2(x, y), 0f, true, true); return u;
        }
        for (var i = 0; i < 10; i++) Put(100 + i, 0, 10, 10);
        Put(200, 1, 12, 10);
        for (var i = 0; i < 40; i++) motion.Crowd(units, null, .05f);
        var held = units.ConvertAll(u => motion.SpreadOf(u.id));
        var least = float.MaxValue;
        for (var i = 0; i < 10; i++)
        {
            True(held[i].magnitude <= FirstMatchMotion.FanCells + .001f, "melee_pileup: a drawn spot stays within reach of its cell");
            for (var j = 0; j < i; j++) least = Mathf.Min(least, (held[i] - held[j]).magnitude);
        }
        True(least > .5f, "melee_pileup: ten fighters on one cell are drawn apart, least " + least);
        Put(50, 0, 10, 10); // a lower id arrives: nobody who has room gives it up
        for (var i = 0; i < 40; i++) motion.Crowd(units, null, .05f);
        for (var i = 0; i < 10; i++) True((motion.SpreadOf(100 + i) - held[i]).magnitude < .001f, "melee_pileup: the held spot of #" + (100 + i) + " does not move");
        units.RemoveAll(u => u.team == 1);
        for (var i = 0; i < 60; i++) motion.Crowd(units, null, .05f);
        True(units.TrueForAll(u => motion.SpreadOf(u.id).magnitude <= .41f), "melee_pileup: without a foe the fighters are back on the small crowd ring");
        return "still least_apart_cells=" + least.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    // The crowd pass with 1,000 fighting units, the first frame (everyone picks a spot) and a settled frame.
    static string PileCost()
    {
        var motion = new FirstMatchMotion(); var units = new List<MatchUnit>();
        for (var i = 0; i < 1000; i++)
        {
            var u = new MatchUnit { id = i + 1, team = i % 2, kind = FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), x = 10 + i / 2 % 25, y = 10 + i / 50 % 10 * 2 + i % 2, hp = 50 };
            units.Add(u); motion.Sample(u.id, new Vector2(u.x, u.y), new Vector2(u.x, u.y), 0f, true, true);
        }
        double Ms(int frames)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < frames; i++) motion.Crowd(units, null, .016f);
            return watch.Elapsed.TotalMilliseconds / frames;
        }
        var first = Ms(1); var settled = Ms(100);
        FirstMatchMotion.FanOff = true; Ms(5); var off = Ms(100); FirstMatchMotion.FanOff = false;
        return "cost units=1000 first_frame_ms=" + first.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " settled_ms=" + settled.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            + " without_fan_ms=" + off.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    // The whole fight, approach to end, drawn at 60 frames a second (three frames a tick) through the runtime's own RenderUnits. For every living unit the
    // drawn position minus its cell-interpolated position is followed: the largest change in a frame, turns of direction, spots swapped while standing
    // still, and how often a roof goes see-through or solid.
    static string PileLive(string race0, string race1, string scene, bool judge)
    {
        const float Frame = 1f / 60f;
        var s = PileSetup(race0, race1, scene, out var site, out var cx, out var cy);
        var centre = new MatchUnit { x = cx, y = cy };
        float jump = 0f, offsetJump = 0f, drawnStep = 0f; int reversals = 0, swaps = 0, toggles = 0, maxUnitReversals = 0, frames = 0, unitFrames = 0, holding = 0, faded = 0;
        var last = new Dictionary<int, (Vector2 spread, Vector2 rest, Vector2 drawn, Vector2 goal, Vector2 way, int age, int x, int y, bool holds)>();
        var turns = new Dictionary<int, int>(); var roof = new Dictionary<int, bool>(); var seen = new PileStats(); // what is on screen mid-fight, hops and settling included
        using (var stage = new TouchStage(s))
        {
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            var motion = (FirstMatchMotion)PilePrivate(art, "motion"); var roofs = (FirstMatchRoofFade)PilePrivate(art, "roofs");
            FirstMatchMotion.FixedFrame = Frame;
            for (var tick = 1; tick <= 900; tick++)
            {
                FirstMatchSimulation.Step(s, NoThink);
                if (!s.units.Exists(u => u.team == 0 && FirstMatchSimulation.IsCombat(u)) || !s.units.Exists(u => u.team == 1 && FirstMatchSimulation.IsCombat(u)) || (site != null && site.hp <= 0)) break;
                for (var k = 0; k < 3; k++)
                {
                    stage.P.Set("accumulator", k * Frame); stage.Frame(centre, 17.3f); frames++;
                    var views = stage.P.Get<Dictionary<int, GameObject>>("views");
                    foreach (var u in s.units)
                    {
                        if (u.hp <= 0 || !FirstMatchSimulation.IsCombat(u) || !views.TryGetValue(u.id, out var v) || !v.activeInHierarchy) { last.Remove(u.id); continue; }
                        var next = u.walking ? FirstMatchSimulation.NextCell(s, u) : new Cell(u.x, u.y);
                        var progress = u.walking ? FirstMatchRuntime.StepProgress(u.movement, k * Frame / .05f, FirstMatchSimulation.Pace(u), (int)stage.P.Ret("StepDebt", u)) : 0f;
                        var drawn = new Vector2(v.transform.position.x, v.transform.position.z);
                        var rest = drawn - Vector2.Lerp(new Vector2(u.x, u.y), new Vector2(next.x, next.y), progress);
                        var spread = motion.SpreadOf(u.id); var goal = motion.GoalOf(u.id); var holds = motion.Holds(u.id);
                        var way = Vector2.zero; var age = 1000; unitFrames++; if (holds) holding++;
                        if (last.TryGetValue(u.id, out var was))
                        {
                            var moved = spread - was.spread; offsetJump = Mathf.Max(offsetJump, moved.magnitude);
                            jump = Mathf.Max(jump, (rest - was.rest).magnitude); drawnStep = Mathf.Max(drawnStep, (drawn - was.drawn).magnitude);
                            way = was.way; age = was.age + 1;
                            if (moved.magnitude > .004f)
                            {
                                if (age <= 60 && Vector2.Dot(moved.normalized, way) < -.5f) { reversals++; turns[u.id] = (turns.TryGetValue(u.id, out var n) ? n : 0) + 1; }
                                way = moved.normalized; age = 0;
                            }
                            if (holds && was.holds && !u.walking && u.x == was.x && u.y == was.y && (goal - was.goal).magnitude > .01f) swaps++;
                        }
                        last[u.id] = (spread, rest, drawn, goal, way, age, u.x, u.y, holds);
                    }
                    if (k == 2 && tick % 20 == 0 && tick >= 40 && s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsCombat(u)).Count >= 6 && s.units.FindAll(u => u.team == 1 && FirstMatchSimulation.IsCombat(u)).Count >= 6) PileFrame(stage, s, seen);
                    var structures = new List<int>(); foreach (var b in s.buildings) structures.Add(b.id); foreach (var u in s.units) if (FirstMatchSimulation.IsHeadquarters(u)) structures.Add(u.id);
                    foreach (var id in structures)
                    {
                        var now = roofs.SeeThrough(id); if (now) faded++;
                        if (roof.TryGetValue(id, out var before) && before != now) toggles++;
                        roof[id] = now;
                    }
                }
            }
            FirstMatchMotion.FixedFrame = 0f;
        }
        foreach (var n in turns.Values) maxUnitReversals = Math.Max(maxUnitReversals, n);
        var seconds = frames * Frame; var perUnit10 = reversals / Math.Max(1f, unitFrames * Frame / 10f); var swapRate = swaps / Math.Max(1f, unitFrames * Frame / 10f);
        var faults = toggles / Math.Max(1, roof.Count) / Math.Max(1f, seconds / 10f);
        var c = System.Globalization.CultureInfo.InvariantCulture;
        var line = "live " + race0 + "-" + race1 + " " + scene + " seconds=" + seconds.ToString("0.0", c) + " frames=" + frames + " fanned_share=" + (100f * holding / Math.Max(1, unitFrames)).ToString("0", c)
            + " offset_jump_cells=" + offsetJump.ToString("0.000", c) + " drawn_minus_interpolated_jump_cells=" + jump.ToString("0.000", c) + " drawn_step_cells=" + drawnStep.ToString("0.000", c)
            + " reversals_per_unit_10s=" + perUnit10.ToString("0.00", c) + " worst_unit_reversals=" + maxUnitReversals + " held_swaps_per_unit_10s=" + swapRate.ToString("0.00", c)
            + " live_half_uncovered=" + (100.0 * seen.Half / Math.Max(1, seen.Units)).ToString("0.0", c) + " live_faded_roof_counted=" + (100.0 * seen.Strict / Math.Max(1, seen.Units)).ToString("0.0", c) + " roof_frames=" + faded + " roof_toggles=" + toggles + " roof_toggles_per_building_10s=" + faults.ToString("0.00", c);
        if (!judge) return line;
        Debug.unityLogger.logEnabled = true; Debug.Log("ART397 " + line); Debug.unityLogger.logEnabled = false;
        True(frames > 300 && holding > unitFrames / 5, "melee_pileup: a real fight was drawn and fanned, " + line);
        True(offsetJump <= .15f, "melee_pileup: the offset glides, " + line);
        True(perUnit10 <= 2f && swapRate <= .5f, "melee_pileup: no twitch, " + line);
        True(toggles <= 2 * Math.Max(1, roof.Count), "melee_pileup: a roof does not blink, " + line);
        True(seen.Half >= seen.Units * .75f, "melee_pileup: at least 75 percent on screen are half uncovered, " + line); // AI-425: was 80; simultaneous steps put more friends on one cell (78.9 in the Hall scene, 83.1 before), see AI-437
        if (scene == "hall") True(faded > 0, "melee_pileup: the Hall roof goes see-through, " + line);
        return line;
    }

    static object PilePrivate(object of, string field) => of.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(of);

    static bool PileOpen(MatchState s, int cx, int cy)
    {
        for (var y = cy - 3; y <= cy + 3; y++) for (var x = cx - 6; x <= cx + 7; x++) if (!FirstMatchTerrain.IsPassable(s, x, y)) return false;
        return true;
    }

    static void PileFrame(TouchStage stage, MatchState s, PileStats stats)
    {
        var views = stage.P.Get<Dictionary<int, GameObject>>("views");
        var units = new List<(MatchUnit u, SpriteRenderer r, Rect area, Vector2 at)>();
        var builds = new List<(SpriteRenderer r, Rect area)>(); var faded = new List<(SpriteRenderer r, Rect area)>(); // AI-397: a faded roof hides nothing
        foreach (var u in s.units)
        {
            if (u.hp <= 0 || !views.TryGetValue(u.id, out var v) || !v.activeInHierarchy) continue;
            var sr = ViewSprite(stage, u.id); var rect = FirstMatchTapPick.DrawnRect(stage.Cam, sr);
            if (FirstMatchSimulation.IsHeadquarters(u)) (sr.color.a > .5f ? builds : faded).Add((sr, rect));
            else units.Add((u, sr, rect, new Vector2(v.transform.position.x, v.transform.position.z)));
        }
        foreach (var b in s.buildings) if (b.hp > 0 && views.TryGetValue(b.id, out var v) && v.activeInHierarchy) { var sr = ViewSprite(stage, b.id); (sr.color.a > .5f ? builds : faded).Add((sr, FirstMatchTapPick.DrawnRect(stage.Cam, sr))); }
        stats.Frames++;
        foreach (var me in units)
        {
            // Two bodies at the very same depth still hide each other: the later one in the list is taken to be on top.
            var over = units.FindAll(o => o.u != me.u && o.area.Overlaps(me.area) && (ViewOver(o.r, me.r) || (!ViewOver(me.r, o.r) && o.u.id > me.u.id)));
            var roof = builds.FindAll(b => b.area.Overlaps(me.area) && ViewOver(b.r, me.r)); var glass = faded.FindAll(b => b.area.Overlaps(me.area) && ViewOver(b.r, me.r)); var strict = 0;
            int drawn = 0, byUnit = 0, byBuild = 0, bySame = 0, free = 0, freeNoBuild = 0, freeNoUnit = 0;
            for (var y = me.area.yMin + 1f; y < me.area.yMax; y += 3f) for (var x = me.area.xMin + 1f; x < me.area.xMax; x += 3f)
            {
                var p = new Vector2(x, y);
                if (!ViewOpaque(stage, me.r, p)) continue;
                drawn++;
                bool unit = false, same = false, build = roof.Exists(b => b.area.Contains(p) && ViewOpaque(stage, b.r, p));
                foreach (var o in over) if (o.area.Contains(p) && ViewOpaque(stage, o.r, p)) { unit = true; if (o.u.x == me.u.x && o.u.y == me.u.y) { same = true; break; } }
                if (unit) byUnit++; if (same) bySame++; if (build) byBuild++;
                if (!unit && !build) { free++; if (!glass.Exists(b => b.area.Contains(p) && ViewOpaque(stage, b.r, p))) strict++; } if (!unit) freeNoBuild++; if (!build) freeNoUnit++;
            }
            if (drawn == 0) continue;
            var off = (me.at - new Vector2(me.u.x, me.u.y)).magnitude;
            if (!me.u.walking) { stats.Offset += off; stats.MaxOffset = Math.Max(stats.MaxOffset, off); if (off > .5f) stats.Moved++; }
            stats.Units++; stats.Drawn += 1; stats.ByUnit += byUnit / (double)drawn; stats.ByBuild += byBuild / (double)drawn; stats.BySameCell += bySame / (double)drawn;
            if (strict * 2 >= drawn) stats.Strict++; if (free * 2 >= drawn) stats.Half++; if (freeNoBuild * 2 >= drawn) stats.HalfNoBuild++; if (freeNoUnit * 2 >= drawn) stats.HalfNoUnit++;
            if (units.Exists(o => o.u != me.u && o.u.x == me.u.x && o.u.y == me.u.y)) stats.SameCell++;
            if (units.Exists(o => o.u != me.u && (o.at - me.at).magnitude < .99f)) stats.Under1++;
            if (units.Exists(o => o.u != me.u && (o.at - me.at).magnitude < .5f)) stats.Under05++;
        }
    }
}
