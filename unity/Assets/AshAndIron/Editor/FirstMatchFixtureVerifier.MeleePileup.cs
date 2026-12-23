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
        public int Units, Half, HalfNoBuild, HalfNoUnit, SameCell, Under1, Under05, Frames;
        public double Drawn, ByUnit, ByBuild, BySameCell;
        public void Add(PileStats o)
        {
            Units += o.Units; Half += o.Half; HalfNoBuild += o.HalfNoBuild; HalfNoUnit += o.HalfNoUnit; SameCell += o.SameCell; Under1 += o.Under1; Under05 += o.Under05; Frames += o.Frames;
            Drawn += o.Drawn; ByUnit += o.ByUnit; ByBuild += o.ByBuild; BySameCell += o.BySameCell;
        }
        static string P(double a, double b) => (100.0 * a / Math.Max(1.0, b)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        public override string ToString() => "frames=" + Frames + " unit_samples=" + Units + " half_uncovered=" + P(Half, Units) + " without_buildings=" + P(HalfNoBuild, Units) + " without_units=" + P(HalfNoUnit, Units)
            + " covered_by_units=" + P(ByUnit, Drawn) + " of_which_same_cell=" + P(BySameCell, Drawn) + " covered_by_buildings=" + P(ByBuild, Drawn)
            + " same_cell=" + P(SameCell, Units) + " drawn_under_1_cell=" + P(Under1, Units) + " drawn_under_half_cell=" + P(Under05, Units);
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
                var total = new PileStats();
                foreach (var scene in new[] { "open", "hall", "barracks" })
                {
                    var stats = PileRun(a, b, scene);
                    total.Add(stats); lines.Add(a + "-" + b + " " + scene + " " + stats);
                }
                lines.Add(a + "-" + b + " all " + total);
            }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        foreach (var line in lines) Debug.Log("ART397 " + line);
        keys.Append(" melee_pileup=1");
    }

    // The same scripted fight every time; frames are taken every 20 ticks while both sides still have 6 fighters.
    static PileStats PileRun(string race0, string race1, string scene)
    {
        var s = ArtMatch(race0, race1);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        var hall = ArtHall(s);
        MatchUnit site = null;
        // The open ground nearest the home Hall that holds both spawn blocks, clear of the Hall itself.
        int cx = 0, cy = 0, best = int.MaxValue;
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
                Refog(s);
                // One settled frame: the views snap to the sim, then the standing crowd eases to its goal.
                art.ResetEntityMotion(); stage.Frame(centre, 17.3f);
                for (var i = 0; i < 8; i++) motion.Crowd(s.units, .1f);
                stage.Frame(centre, 17.3f);
                PileFrame(stage, s, stats);
            }
        }
        return stats;
    }

    static bool PileOpen(MatchState s, int cx, int cy)
    {
        for (var y = cy - 3; y <= cy + 3; y++) for (var x = cx - 6; x <= cx + 7; x++) if (!FirstMatchTerrain.IsPassable(s, x, y)) return false;
        return true;
    }

    static void PileFrame(TouchStage stage, MatchState s, PileStats stats)
    {
        var views = stage.P.Get<Dictionary<int, GameObject>>("views");
        var units = new List<(MatchUnit u, SpriteRenderer r, Rect area, Vector2 at)>();
        var builds = new List<(SpriteRenderer r, Rect area)>();
        foreach (var u in s.units)
        {
            if (u.hp <= 0 || !views.TryGetValue(u.id, out var v) || !v.activeInHierarchy) continue;
            var sr = ViewSprite(stage, u.id); var rect = FirstMatchBuilderView.ScreenRect(stage.Cam, sr);
            if (FirstMatchSimulation.IsHeadquarters(u)) builds.Add((sr, rect));
            else units.Add((u, sr, rect, new Vector2(v.transform.position.x, v.transform.position.z)));
        }
        foreach (var b in s.buildings) if (b.hp > 0 && views.TryGetValue(b.id, out var v) && v.activeInHierarchy) { var sr = ViewSprite(stage, b.id); builds.Add((sr, FirstMatchBuilderView.ScreenRect(stage.Cam, sr))); }
        stats.Frames++;
        foreach (var me in units)
        {
            var over = units.FindAll(o => o.u != me.u && o.area.Overlaps(me.area) && ViewOver(o.r, me.r));
            var roof = builds.FindAll(b => b.area.Overlaps(me.area) && ViewOver(b.r, me.r));
            int drawn = 0, byUnit = 0, byBuild = 0, bySame = 0, free = 0, freeNoBuild = 0, freeNoUnit = 0;
            for (var y = me.area.yMin + 1f; y < me.area.yMax; y += 3f) for (var x = me.area.xMin + 1f; x < me.area.xMax; x += 3f)
            {
                var p = new Vector2(x, y);
                if (!ViewOpaque(stage, me.r, p)) continue;
                drawn++;
                bool unit = false, same = false, build = roof.Exists(b => b.area.Contains(p) && ViewOpaque(stage, b.r, p));
                foreach (var o in over) if (o.area.Contains(p) && ViewOpaque(stage, o.r, p)) { unit = true; if (o.u.x == me.u.x && o.u.y == me.u.y) { same = true; break; } }
                if (unit) byUnit++; if (same) bySame++; if (build) byBuild++;
                if (!unit && !build) free++; if (!unit) freeNoBuild++; if (!build) freeNoUnit++;
            }
            if (drawn == 0) continue;
            stats.Units++; stats.Drawn += 1; stats.ByUnit += byUnit / (double)drawn; stats.ByBuild += byBuild / (double)drawn; stats.BySameCell += bySame / (double)drawn;
            if (free * 2 >= drawn) stats.Half++; if (freeNoBuild * 2 >= drawn) stats.HalfNoBuild++; if (freeNoUnit * 2 >= drawn) stats.HalfNoUnit++;
            if (units.Exists(o => o.u != me.u && o.u.x == me.u.x && o.u.y == me.u.y)) stats.SameCell++;
            if (units.Exists(o => o.u != me.u && (o.at - me.at).magnitude < .99f)) stats.Under1++;
            if (units.Exists(o => o.u != me.u && (o.at - me.at).magnitude < .5f)) stats.Under05++;
        }
    }
}
