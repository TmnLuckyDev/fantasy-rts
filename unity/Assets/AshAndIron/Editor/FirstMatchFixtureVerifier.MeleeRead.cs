using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;
using Debug = UnityEngine.Debug;

// AI-444: melee ownership and heavy hits. Presentation only.
public static partial class FirstMatchFixtureVerifier
{
    static string MeleeReadKeys()
    {
        var was = FirstMatchAtlasArt.Forced; bool logged = Debug.unityLogger.logEnabled; string cost;
        Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            FirstMatchAtlasArt.Force(true);
            FoeCollar(); SiteRopeBar(); HeavyHits();
            MeleeCost(true); // warm the atlases
            cost = "before " + MeleeCost(true) + " after " + MeleeCost(false);
            FirstMatchAtlasArt.Force(false); FoeCollar(); // ?art=classic: no ring
        }
        finally { FirstMatchAtlasArt.Force(was); AshAndIronPresentation.CollarOff = false; Debug.unityLogger.logEnabled = logged; }
        Debug.Log("COST444 " + cost);
        return " foe_collar=1 site_rope_bar=1 heavy_hits=1";
    }

    static void FoeCollar()
    {
        var art = NewArt(out var cam);
        try
        {
            var s = FxDuel();
            var views = new Dictionary<int, GameObject>();
            foreach (var u in s.units) if (!FirstMatchSimulation.IsHeadquarters(u)) views[u.id] = art.MakeEntity(u);
            void Frame() { art.ObserveCombat(s); foreach (var u in s.units) if (views.TryGetValue(u.id, out var v)) art.UpdateEntity(v, u, false, true, new Vector2(u.x, u.y), 0, false); }
            bool Collar(int team) => s.units.Exists(u => u.team == team && views.TryGetValue(u.id, out var v) && v.transform.Find(AshAndIronPresentation.CollarName) is Transform c && c.gameObject.activeSelf);
            Frame(); True(!Collar(1), "foe_collar: nothing before the fight");
            for (var i = 0; i < 3; i++) { FirstMatchSimulation.Step(s, NoThink); Frame(); }
            Equal(FirstMatchAtlasArt.Enabled, Collar(1), "foe_collar: a fighting enemy stands on the ring, painted art only");
            True(!Collar(0), "foe_collar: never under an own unit");
            if (FirstMatchAtlasArt.Enabled)
            {
                var foe = s.units.Find(u => u.team == 1 && views.ContainsKey(u.id));
                var sr = views[foe.id].transform.Find(AshAndIronPresentation.CollarName).GetComponent<SpriteRenderer>();
                True(sr.sortingOrder == FirstMatchAtlasArt.BehindOrder && sr.sprite == AshAndIronPresentation.CollarSprite(), "foe_collar: one shared sprite under the units");
                True(art.CombatFx.InCombat(foe.id), "foe_collar: it holds between strikes");
            }
            foreach (var u in s.units) if (views.ContainsKey(u.id)) { u.order = "Stop"; u.x = u.team == 0 ? 8 : 24; u.targetX = u.x; u.retaliationTarget = 0; u.fightTarget = 0; }
            Refog(s);
            for (var i = 0; i <= FirstMatchCombatFx.CombatHoldTicks + 20; i++) { FirstMatchSimulation.Step(s, NoThink); Frame(); }
            True(!Collar(1), "foe_collar: gone two seconds after the fight");
            foreach (var v in views.Values) UnityEngine.Object.DestroyImmediate(v);
        }
        finally { DropArt(art, cam); }
    }

    static void SiteRopeBar()
    {
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var site = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Human, Role.Barracks), hall.x + 9, hall.y, "Building"); site.work = FirstMatchTroops.BuildTicks(site.kind) / 2; s.buildings.Add(site);
        using (var stage = new TouchStage(s))
        {
            stage.Frame(site, 12.8f);
            var view = stage.P.Get<Dictionary<int, GameObject>>("views")[site.id];
            var rope = view.transform.Find("painted sprite").Find(FirstMatchAtlasArt.SiteName).Find("rope").GetComponent<SpriteRenderer>();
            var bar = view.transform.Find("hp bar"); var back = bar.GetChild(0);
            var up = stage.Cam.transform.up;
            var top = Vector3.Dot(back.position, up) + back.localScale.y * .5f;
            var cord = Vector3.Dot(rope.transform.position, up) + rope.sprite.bounds.min.y * rope.transform.lossyScale.y;
            True(Mathf.Abs(top - cord) < .02f, "site_rope_bar: the bar hangs on the rope, " + (top - cord).ToString("0.000"));
            Equal(AshAndIronPresentation.SiteBarColour(site.team), bar.GetChild(2).GetComponent<SpriteRenderer>().color, "site_rope_bar: in the seat colour");
            True(back.localScale.y * 29.5f >= 4.5f && back.localScale.y * 29.5f <= 5.5f, "site_rope_bar: about 5 CSS px high at 412x915");
        }
        for (var team = 0; team < 4; team++) { var c = AshAndIronPresentation.SiteBarColour(team); True(.2126f * c.r + .7152f * c.g + .0722f * c.b > .22f, "site_rope_bar: seat " + team + " shows on the dark track"); }
    }

    static void HeavyHits()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); s.fixtureNoArrowGuard = true; s.nextId = 100; Troop(s, 40, 0, FirstMatchRaces.SiegeEngine, 10, 13); Unit(s, 41, 1, "Grunt", 14, 13, "Stop").hp = 9000;
            int strikes = 0; fx.Observe(s, 0);
            for (var i = 0; i < 40 && fx.ActiveLobShadows == 0; i++) FxStep(s, fx, ref strikes);
            True(fx.ActiveLobShadows == 1 && fx.ActiveDustRings == 0, "heavy_hits: a thrown stone has its shadow");
            for (var i = 0; i < 20 && fx.ActiveDustRings == 0; i++) FxStep(s, fx, ref strikes);
            Equal(1, fx.ActiveDustRings, "heavy_hits: and raises a dust ring where it lands");
        }
        finally { DropFx(fx); }
        True(FirstMatchFxArt.ShotScale(FxId.rock) > 1f && FirstMatchFxArt.ShotScale(FxId.arrow) == 1f, "heavy_hits: only the stones grow");
    }

    // 50 against 50 footmen and grunts: the per-tick cost of the strike reading, every unit view and the effects. Reported, not asserted.
    static string MeleeCost(bool off)
    {
        AshAndIronPresentation.CollarOff = off;
        var art = NewArt(out var cam);
        try
        {
            var s = Arena(); s.nextId = 500;
            for (var i = 0; i < 50; i++) { Troop(s, 100 + i, 0, "Footman", 10 + i % 2, 1 + i / 2).hp = 90000; Unit(s, 200 + i, 1, "Grunt", 12 - i % 2, 1 + i / 2, "Stop").hp = 90000; }
            Refog(s);
            var list = s.units.FindAll(u => !FirstMatchSimulation.IsHeadquarters(u)); var views = new List<GameObject>();
            foreach (var u in list) views.Add(art.MakeEntity(u));
            var watch = new Stopwatch(); const int ticks = 120; var rings = 0;
            for (var t = 0; t < ticks; t++)
            {
                FirstMatchSimulation.Step(s, NoThink);
                watch.Start();
                art.ObserveCombat(s);
                for (var f = 0; f < 3; f++) { for (var i = 0; i < list.Count; i++) art.UpdateEntity(views[i], list[i], false, true, new Vector2(list[i].x, list[i].y), 0, false); art.CombatFx.Update(FirstMatchCombatFx.Clock(Time.unscaledTime)); }
                watch.Stop();
            }
            foreach (var v in views) { if (v.transform.Find(AshAndIronPresentation.CollarName) is Transform c && c.gameObject.activeSelf) rings++; UnityEngine.Object.DestroyImmediate(v); }
            return "ms_per_frame=" + (watch.Elapsed.TotalMilliseconds / (ticks * 3)).ToString("0.000") + " units=" + list.Count + " rings=" + rings;
        }
        finally { DropArt(art, cam); AshAndIronPresentation.CollarOff = false; }
    }
}
