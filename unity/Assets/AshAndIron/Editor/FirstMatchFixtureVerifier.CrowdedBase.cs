using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-448 crowded_base: with the painted art buildings stay solid and no two see-through drawings stack; a unit behind a building or a tree has its
// outline and a tap on it selects it; a hidden enemy shows nothing. All five races.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyCrowdedBase(System.Text.StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var lines = new List<string>();
        try
        {
            FirstMatchAtlasArt.Force(true); FirstMatchRoofFade.CompareMode = 0; FirstMatchMotion.FixedFrame = 1f / 60f;
            foreach (var race in new[] { MatchSetup.Human, MatchSetup.Orc, "dwarf", "elf", "undead" }) CrowdedRace(race, race == MatchSetup.Human ? MatchSetup.Orc : MatchSetup.Human);
            CrowdedTrees(); CrowdedForestTap();
            foreach (var old in new[] { 1, 0, 1, 0 }) { FirstMatchRoofFade.CompareMode = old; lines.Add((old == 1 ? "before " : "after ") + CrowdedCost()); }
        }
        finally { FirstMatchAtlasArt.Force(was); FirstMatchRoofFade.CompareMode = -1; FirstMatchMotion.FixedFrame = 0f; FirstMatchCombatFx.ReducedMotion = false; Debug.unityLogger.logEnabled = logged; foreach (var l in lines) Debug.Log("ART448 " + l); }
        keys.Append(" crowded_base=1");
    }

    static bool CrowdOutline(TouchStage stage, int id)
    {
        var view = stage.P.Get<Dictionary<int, GameObject>>("views")[id];
        var outline = view.transform.Find("painted sprite/occlusion silhouette");
        return view.activeInHierarchy && outline != null && outline.gameObject.activeSelf;
    }

    // A screen point where the building is painted over the unit's own painted pixels.
    static Vector2 CrowdHidden(TouchStage stage, MatchUnit unit, MatchUnit building, string what)
    {
        var u = ViewSprite(stage, unit.id); var b = ViewSprite(stage, building.id); var area = FirstMatchTapPick.DrawnRect(stage.Cam, u);
        var best = new Vector2(-1, -1); var bd = float.MaxValue;
        for (var y = area.yMin + 1f; y < area.yMax; y += 2f) for (var x = area.xMin + 1f; x < area.xMax; x += 2f)
        {
            var p = new Vector2(x, y); var d = (p - area.center).sqrMagnitude;
            if (d < bd && ViewOpaque(stage, u, p) && ViewOpaque(stage, b, p)) { bd = d; best = p; }
        }
        True(bd < float.MaxValue, "crowded_base: " + what + " is behind the drawing");
        return best;
    }

    static void CrowdedRace(string race, string other)
    {
        var s = ArtMatch(race, other); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        var hall = ArtHall(s); Array.Fill(s.humanVisibility, 2);
        var tag = "crowded_base " + race + ": ";
        MatchUnit Man(Role role, int x, int y, int team) { var u = ViewUnit(s, FirstMatchRaces.Kind(team == 0 ? race : other, role), x, y, "Idle"); u.team = team; s.units.Add(u); return u; }
        MatchUnit House(Role role, int x, int y) { var b = ViewUnit(s, FirstMatchRaces.Kind(race, role), x, y, "Ready"); s.buildings.Add(b); return b; }

        // An idle worker behind the Headquarters, a Farm behind it too: the hall stays solid, the worker is outlined and tappable.
        var worker = Man(Role.Worker, hall.x, hall.y + 2, 0); var farm = House(Role.Farm, hall.x, hall.y + 1);
        using (var stage = new TouchStage(s))
        {
            float Alpha(MatchUnit b) => ViewSprite(stage, b.id).color.a;
            for (var i = 0; i < 20; i++) stage.Frame(hall, 14f);
            Equal(1f, Alpha(hall), tag + "the Headquarters is solid over an idle worker and a Farm");
            True(CrowdOutline(stage, worker.id), tag + "the worker has its outline");
            s.buildings.Remove(farm); stage.Frame(hall, 14f); stage.Frame(hall, 14f);
            var at = CrowdHidden(stage, worker, hall, "the worker"); stage.TapScreen(at);
            Equal(worker.id, stage.P.Selected, tag + "a tap on the outlined worker selects it");
            var beside = FirstMatchTapPick.DrawnRect(stage.Cam, ViewSprite(stage, worker.id)); beside.xMin -= 30; beside.xMax += 30; beside.yMin -= 30; beside.yMax += 30;
            var roof = FirstMatchTapPick.DrawnRect(stage.Cam, ViewSprite(stage, hall.id)); var bare = new Vector2(-1, -1);
            for (var i = 2; i < 10 && bare.x < 0; i++) for (var j = 2; j < 10 && bare.x < 0; j++)
            {
                var p = new Vector2(roof.x + roof.width * i / 12f, roof.y + roof.height * j / 12f);
                if (!beside.Contains(p) && ViewOpaque(stage, ViewSprite(stage, hall.id), p)) bare = p;
            }
            True(bare.x >= 0, tag + "the hall has a spot clear of the worker");
            stage.TapScreen(bare);
            Equal(hall.id, stage.P.Selected, tag + "a tap beside it on the hall selects the hall");
        }

        // Two Barracks behind one another, own soldiers behind both, enemies beside: only the front one fades, and it does not blink.
        s.units.Remove(worker);
        var front = House(Role.Barracks, hall.x + 11, hall.y); var back = House(Role.Barracks, hall.x + 11, hall.y + 2);
        var a = Man(Role.Blade, front.x, front.y + 1, 0); var b2 = Man(Role.Blade, back.x, back.y + 2, 0);
        var idle = House(Role.Barracks, hall.x + 2, hall.y + 10); var waiting = Man(Role.Blade, idle.x, idle.y + 2, 0);
        var enemy = Man(Role.Blade, front.x + 2, front.y + 1, 1); Man(Role.Blade, back.x + 2, back.y + 2, 1); // both soldiers are in contact
        var guard = Man(Role.Blade, idle.x - 1, idle.y + 2, 0); Man(Role.Blade, idle.x + 6, idle.y + 2, 1); // an enemy 7 cells off is no fight
        using (var stage = new TouchStage(s))
        {
            float Alpha(MatchUnit b) => ViewSprite(stage, b.id).color.a;
            var toggles = 0; var seen = false;
            for (var i = 0; i < 360; i++)
            {
                if (i % 20 == 0) a.x = front.x + (i / 20 % 3 == 2 ? 3 : i / 20 % 3 * -3); // walks in and out from under the roof; starts under it
                stage.Frame(front, 14f);
                if (i < 2) continue;
                True(Alpha(front) >= 1f || Alpha(back) >= 1f, tag + "never two see-through buildings in one stack, " + Alpha(front) + " " + Alpha(back));
                var now = Alpha(front) < 1f; if (now != seen) toggles++; seen = now;
                Equal(1f, Alpha(idle), tag + "a soldier with no enemy in contact fades nothing");
            }
            True(seen && toggles == 1, tag + "the front Barracks fades once and stays, toggles " + toggles);
            True(Mathf.Abs(Alpha(front) - FirstMatchRoofFade.Alpha) < .01f, tag + "see-through strength " + Alpha(front));
            a.x = front.x; stage.Frame(front, 14f);
            True(CrowdOutline(stage, waiting.id) && CrowdOutline(stage, b2.id) && CrowdOutline(stage, enemy.id), tag + "own and visible enemy units have their outline");
        }

        // A hidden enemy behind a building gives nothing away; an enemy in sight behind it does.
        var lurker = Man(Role.Blade, idle.x + 1, idle.y + 2, 1);
        using (var stage = new TouchStage(s))
        {
            stage.Frame(idle, 14f); stage.Frame(idle, 14f);
            True(CrowdOutline(stage, lurker.id), tag + "a visible enemy behind a building has its outline");
            Array.Fill(s.humanVisibility, 0); stage.Frame(idle, 14f);
            True(!CrowdOutline(stage, lurker.id), tag + "an enemy in unexplored land shows no outline");
            Array.Fill(s.humanVisibility, 1); stage.Frame(idle, 14f);
            True(!CrowdOutline(stage, lurker.id), tag + "nor one in remembered land");
        }

        // Reduced motion: the see-through building is there at once, without a fade.
        Array.Fill(s.humanVisibility, 2); FirstMatchCombatFx.ReducedMotion = true;
        using (var stage = new TouchStage(s))
        {
            a.x = front.x; stage.Frame(front, 14f); stage.Frame(front, 14f);
            True(Mathf.Abs(ViewSprite(stage, front.id).color.a - FirstMatchRoofFade.Alpha) < .01f, tag + "reduced motion snaps, " + ViewSprite(stage, front.id).color.a);
        }
        FirstMatchCombatFx.ReducedMotion = false;
    }

    static void CrowdedTrees()
    {
        var root = new GameObject("crowded_base trees"); var cam = root.AddComponent<Camera>();
        try
        {
            True(FirstMatchEnvArt.Available, "crowded_base: painted scenery");
            var env = new FirstMatchEnvArt(cam, root.transform); env.Add(FirstMatchEnvArt.Kind.Tree, 3, 3); env.Add(FirstMatchEnvArt.Kind.Rock, 5, 3);
            var hiding = 0; foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name == "OccluderSprite") hiding++;
            Equal(2, hiding, "crowded_base: a tree and a rock hide units, so units behind them are outlined");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // With AI-078 a tap on a forest tells what is left: a soldier standing just behind the trees still wins the tap on its drawing.
    static void CrowdedForestTap()
    {
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear(); Array.Fill(s.humanVisibility, 2);
        var sites = FirstMatchDepositInfo.Sites(s);
        var forest = sites.Find(p => p.Resource == 1 && !sites.Exists(q => q.X == p.X && q.Y == p.Y + 1));
        True(forest.Resource == 1, "crowded_base: a forest edge");
        var man = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), forest.X, forest.Y + 1, "Idle"); man.team = 0; s.units.Add(man);
        True(FirstMatchDepositInfo.TryPick(s, sites, man.x, man.y, out _), "crowded_base: the forest is in reach of the tap");
        using var stage = new TouchStage(s);
        stage.Frame(man, 14f); stage.Frame(man, 14f);
        var sr = ViewSprite(stage, man.id); var area = FirstMatchTapPick.DrawnRect(stage.Cam, sr); var at = area.center;
        for (var y = area.yMin + 1f; y < area.yMax && !ViewOpaque(stage, sr, at); y += 2f) at = new Vector2(area.center.x, y);
        stage.TapScreen(at);
        Equal(man.id, stage.P.Selected, "crowded_base: a unit at the trees wins over the forest");
        True(!stage.P.Get<bool>("DepositShown"), "crowded_base: and no forest card");
    }

    // A 100-unit fight in a full base: the time of one drawn frame, and what the roof rule itself allocates.
    static string CrowdedCost()
    {
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc); FirstMatchOrcShowcase.AddBase(s, 100); Array.Fill(s.humanVisibility, 2);
        var hall = ArtHall(s);
        using var stage = new TouchStage(s);
        for (var i = 0; i < 60; i++) stage.Frame(hall, 17.3f);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 200; i++) stage.Frame(hall, 17.3f);
        watch.Stop();
        var art = stage.P.Get<AshAndIronPresentation>("presentation");
        var roofs = (FirstMatchRoofFade)PilePrivate(art, "roofs"); var motion = (FirstMatchMotion)PilePrivate(art, "motion");
        var views = stage.P.Get<Dictionary<int, GameObject>>("views");
        var list = new List<(MatchUnit b, Transform t)>(); foreach (var b in s.buildings) list.Add((b, views[b.id].transform.Find("painted sprite"))); list.Add((hall, views[hall.id].transform.Find("painted sprite")));
        var faded = 0; foreach (var (b, t) in list) if (roofs.SeeThrough(b.id)) faded++;
        void Pass() { roofs.Frame(); foreach (var (b, t) in list) roofs.Paint(s, b, stage.Cam, t, motion.Fighting, motion.OwnFighting); }
        for (var i = 0; i < 10; i++) Pass();
        System.GC.Collect();
        var heap = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        var roofWatch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 1000; i++) Pass();
        roofWatch.Stop();
        var grown = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - heap;
        var c = System.Globalization.CultureInfo.InvariantCulture;
        return "units=" + s.units.Count + " buildings=" + list.Count + " see_through=" + faded + " frame_ms=" + (watch.Elapsed.TotalMilliseconds / 200).ToString("0.00", c)
            + " roof_pass_ms=" + (roofWatch.Elapsed.TotalMilliseconds / 1000).ToString("0.000", c) + " roof_heap_growth_per_1000_passes=" + grown;
    }
}
