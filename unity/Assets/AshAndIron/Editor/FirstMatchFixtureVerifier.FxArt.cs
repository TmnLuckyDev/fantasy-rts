using System;
using System.Diagnostics;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;
using Debug = UnityEngine.Debug;

// AI-400f painted_fx: with the painted art every shooter throws its own projectile, a landed hit is one painted burst, towers throw visible stones,
// painted buildings burn only when badly damaged, a destroyed building raises one dust cloud, and nothing is drawn over cells the player does not see.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunFxArt() { var k = new StringBuilder(); VerifyFxArt(k); Debug.Log("AI400F_FX_ART_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyFxArt(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; bool logged = Debug.unityLogger.logEnabled; string cost = "";
        Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            FirstMatchAtlasArt.Force(false); True(!FirstMatchFxArt.On, "painted_fx: ?art=classic keeps the classic effects");
            var classic = FxCost();
            FirstMatchAtlasArt.Force(true); True(FirstMatchFxArt.On, "painted_fx: the effects atlas loads with every variant");
            FxProjectileTable();
            FxShotsAndHits();
            FxBurnAndCollapse();
            cost = "classic " + classic + " painted " + FxCost();
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        Debug.Log("FXCOST " + cost);
        keys.Append(" painted_fx=1");
    }

    static void FxProjectileTable()
    {
        foreach (var (kind, id) in new[] {
            (FirstMatchTroops.Archer, FxId.arrow), (FirstMatchRaces.NeraThePathfinder, FxId.arrow), (FirstMatchRaces.Spearman, FxId.spear), (FirstMatchRaces.Crossbowman, FxId.quarrel),
            (FirstMatchRaces.AxeThrower, FxId.throwing_axe), (FirstMatchRaces.Thunderer, FxId.shot), (FirstMatchRaces.RuneboltGunner, FxId.bolt_dwarf), (FirstMatchRaces.BrommThunderforge, FxId.bolt_dwarf),
            (FirstMatchRaces.VeshaEmberbow, FxId.bolt_orc), (FirstMatchRaces.Malachar, FxId.bolt_undead), (FirstMatchRaces.SylvanArcher, FxId.arrow_leaf), (FirstMatchRaces.ForestSentinel, FxId.arrow_leaf),
            (FirstMatchRaces.AelindraMoonwhisper, FxId.arrow_leaf), (FirstMatchRaces.BoneArcher, FxId.arrow_bone), (FirstMatchRaces.GraveMarksman, FxId.arrow_bone),
            (FirstMatchRaces.SiegeEngine, FxId.rock), (FirstMatchRaces.SiegeCannon, FxId.cannonball), (FirstMatchRaces.ThornBallista, FxId.thorn_bolt), (FirstMatchRaces.BoneCatapult, FxId.skull_shot),
            (FirstMatchRaces.WarshipKind, FxId.cannonball), (FirstMatchRaces.IronWarship, FxId.cannonball), (FirstMatchRaces.DreadWarship, FxId.cannonball), (FirstMatchRaces.GroveWarship, FxId.thorn_bolt),
            (FirstMatchRaces.GuardTower, FxId.tower_stone), (FirstMatchRaces.WatchTower, FxId.tower_stone), (FirstMatchRaces.StoneBastion, FxId.tower_stone), (FirstMatchRaces.LivingWatchtower, FxId.tower_stone),
            (FirstMatchRaces.BoneSpire, FxId.tower_stone) })
            Equal(id, FirstMatchFxArt.Projectile(kind), "painted_fx: the projectile of " + kind);
        Equal(FxId.hit_stone, FirstMatchFxArt.Impact(FxId.tower_stone), "painted_fx: a stone bursts as stone");
        Equal(FxId.hit_shell, FirstMatchFxArt.Impact(FxId.cannonball), "painted_fx: a ball bursts as a shell");
        Equal(FxId.hit_magic_elf, FirstMatchFxArt.Impact(FxId.bolt_elf), "painted_fx: a bolt bursts in its colour");
        Equal(FxId.hit_arrow, FirstMatchFxArt.Impact(FxId.spear), "painted_fx: a shaft bursts as an arrow");
    }

    static void FxShotsAndHits()
    {
        var fx = NewFx();
        try
        {
            var s = MissileDuel(out _, out _); int strikes = 0; fx.Observe(s, 0);
            FxStep(s, fx, ref strikes); Equal(1, fx.ActivePainted(FxId.arrow), "painted_fx: the Archer's painted arrow flies"); Equal(0, fx.ActivePainted(FxId.muzzle), "painted_fx: a bow has no muzzle flash");
            fx.Update(FxNow(s) + .02f); Equal(1, fx.VisiblePainted(FxId.arrow), "painted_fx: drawn over seen cells");
            Array.Clear(s.humanVisibility, 0, s.humanVisibility.Length); fx.Update(FxNow(s) + .03f); Equal(0, fx.VisiblePainted(FxId.arrow), "painted_fx: not drawn over fog");
            Refog(s);
            while (s.tick < 7) FxStep(s, fx, ref strikes);
            Equal(1, fx.ActiveFlashes, "painted_fx: one burst on landing"); Equal(1, fx.ActivePainted(FxId.hit_arrow), "painted_fx: and it is the arrow burst");
        }
        finally { DropFx(fx); }
        var two = NewFx();
        try
        {
            var s = Arena(); s.fixtureNoArrowGuard = true; s.nextId = 100; Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); Troop(s, 42, 0, FirstMatchTroops.Archer, 14, 9);
            Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); int strikes = 0; two.Observe(s, 0);
            for (int i = 0; i < 7; i++) FxStep(s, two, ref strikes);
            Equal(1, two.ActiveFlashes, "painted_fx: two arrows on one victim in one tick burst once");
        }
        finally { DropFx(two); }
        var melee = NewFx();
        try
        {
            var s = FxDuel(); int strikes = 0; melee.Observe(s, 0); FxStep(s, melee, ref strikes);
            Equal(1, melee.ActivePainted(FxId.hit_spark), "painted_fx: a melee hit is the painted spark"); Equal(1, melee.ActiveFlashes, "painted_fx: and only that");
        }
        finally { DropFx(melee); }
        var tower = NewFx();
        try
        {
            var s = Arena(); s.buildings.Add(new MatchUnit { id = 91, team = 0, kind = FirstMatchRaces.GuardTower, x = 10, y = 13, hp = 400, order = "Ready", targetX = 10, targetY = 13 }); Unit(s, 41, 1, "Grunt", 13, 13, "Stop");
            int strikes = 0; tower.Observe(s, 0); for (int i = 0; i < 3 && tower.MuzzleFlashes == 0; i++) FxStep(s, tower, ref strikes);
            True(tower.MuzzleFlashes == 1 && tower.ActivePainted(FxId.tower_stone) == 1 && tower.ActivePainted(FxId.muzzle) == 1, "painted_fx: a tower shot is a muzzle puff and a stone");
        }
        finally { DropFx(tower); }
    }

    static void FxBurnAndCollapse()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); var hall = s.units.Find(u => u.id == 1);
            foreach (var (hp, flames) in new[] { (1500, 0), (700, 0), (560, 0), (520, 1), (320, 1), (300, 2), (60, 2) })
            {
                hall.hp = hp; fx.Reset(); fx.Observe(s, 0); fx.Update(.01f); Equal(flames, fx.ActiveFlames, "painted_fx: flames on a painted Hall at hp " + hp);
            }
            hall.hp = 1500; fx.Reset(); fx.Observe(s, 0); s.units.Remove(hall); s.tick++; fx.Observe(s, .05f); fx.Update(.06f);
            Equal(1, fx.ActivePainted(FxId.collapse_dust), "painted_fx: a destroyed building raises one dust cloud");
        }
        finally { DropFx(fx); }
    }

    // Cost of Observe plus Update in a crowded ranged fight (40 archers against 40 grunts), for the report; not an assertion.
    static string FxCost()
    {
        var fx = NewFx();
        try
        {
            var s = Arena(); s.fixtureNoArrowGuard = true; s.nextId = 500;
            for (int i = 0; i < 40; i++) { Troop(s, 100 + i, 0, FirstMatchTroops.Archer, 10 + i % 2, 3 + i / 2); var g = Unit(s, 200 + i, 1, "Grunt", 14 + i % 2, 3 + i / 2, "Stop"); g.hp = 90000; }
            fx.Observe(s, 0); var watch = new Stopwatch(); int ticks = 200, strikes = 0, peak = 0;
            for (int i = 0; i < ticks; i++)
            {
                FirstMatchSimulation.Step(s, NoThink, (id, t) => strikes++);
                watch.Start(); fx.Observe(s, FxNow(s)); for (int f = 0; f < 3; f++) fx.Update(FxNow(s) + f / 60f); watch.Stop();
                peak = Math.Max(peak, fx.ActiveArrows);
            }
            return "us_per_tick=" + (watch.Elapsed.TotalMilliseconds * 1000.0 / ticks).ToString("0") + " strikes=" + strikes + " peak_projectiles=" + peak + " pool=" + fx.PoolSize;
        }
        finally { DropFx(fx); }
    }
}
