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
            FxAbilities();
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        Debug.Log("FXCOST " + cost);
        keys.Append(" painted_fx=1 painted_fx_abilities=1 shots_read=1");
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
            (FirstMatchRaces.GuardTower, FxId.tower_stone), (FirstMatchRaces.WatchTower, FxId.tower_stone), (FirstMatchRaces.StoneBastion, FxId.tower_iron), (FirstMatchRaces.LivingWatchtower, FxId.tower_thorn),
            (FirstMatchRaces.BoneSpire, FxId.tower_skull) })
            Equal(id, FirstMatchFxArt.Projectile(kind), "painted_fx: the projectile of " + kind);
        Equal(FxId.hit_stone, FirstMatchFxArt.Impact(FxId.tower_stone), "painted_fx: a stone bursts as stone");
        Equal(FxId.hit_shell, FirstMatchFxArt.Impact(FxId.cannonball), "painted_fx: a ball bursts as a shell");
        Equal(FxId.hit_magic_elf, FirstMatchFxArt.Impact(FxId.bolt_elf), "painted_fx: a bolt bursts in its colour");
        Equal(FxId.hit_arrow, FirstMatchFxArt.Impact(FxId.spear), "painted_fx: a shaft bursts as an arrow");
        for (var id = FxId.arrow; id <= FxId.bolt_undead; id++) True(FirstMatchFxArt.HasSeat(id), "shots_read: " + id + " shows its shooter's seat colour"); // AI-442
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
            foreach (var (hp, flames) in new[] { (FirstMatchRaces.HallHitPoints, 0), (FirstMatchRaces.HallHitPoints * 36 / 100, 0), (FirstMatchRaces.HallHitPoints * 35 / 100 + 1, 0), (FirstMatchRaces.HallHitPoints * 35 / 100, 1), (FirstMatchRaces.HallHitPoints / 5 + 1, 1), (FirstMatchRaces.HallHitPoints / 5, 2), (60, 2) })
            {
                hall.hp = hp; fx.Reset(); fx.Observe(s, 0); fx.Update(.01f); Equal(flames, fx.ActiveFlames, "painted_fx: flames on a painted Hall at hp " + hp);
            }
            var defense = Arena();
            Unit(defense, 43, 1, FirstMatchRaces.Grunt, 5, 10, "Stop");
            int hallStrikes = 0;
            fx.Reset(); fx.Observe(defense, 0); FxStep(defense, fx, ref hallStrikes);
            Equal(1, fx.ActivePainted(FxId.arrow), "painted_fx: the hall's missile uses the arrow drawing path");
            // The Archer's arrow razes the enemy Hall.
            var raze = Arena(); Troop(raze, 40, 0, FirstMatchTroops.Archer, 26, 13); var enemy = raze.units.Find(u => u.id == 7); enemy.hp = 5;
            int strikes = 0; fx.Reset(); fx.Observe(raze, 0); for (int i = 0; i < 20 && raze.units.Contains(enemy); i++) FxStep(raze, fx, ref strikes);
            Equal(1, fx.ActivePainted(FxId.collapse_dust), "painted_fx: a destroyed building raises one dust cloud");
        }
        finally { DropFx(fx); }
    }

    // AI-045: every visible ability draws its ring, its marks or its effect on the units it reaches, and nothing for a caster in the fog.
    static void FxAbilities()
    {
        MatchUnit Put(MatchState s, int id, int team, string kind, int x, int y) { var u = Unit(s, id, team, kind, x, y, "Stop"); u.hp = FirstMatchRaces.SpawnHp(kind); return u; }
        void Play(Func<MatchState, FirstMatchCombatFx, Func<string>> set, Action<MatchState, FirstMatchCombatFx> check)
        {
            var fx = NewFx();
            try
            {
                var s = Arena(); s.nextId = 200; var cast = set(s, fx); Refog(s); fx.Observe(s, 0);
                Equal("", cast(), "painted_fx_abilities: the cast is accepted"); FirstMatchSimulation.Step(s, NoThink); fx.Observe(s, FxNow(s)); fx.Update(FxNow(s));
                check(s, fx);
            }
            finally { DropFx(fx); }
        }
        Func<string> Skill(MatchState s, int id) => () => { FirstMatchAbilities.TryCast(s, 0, id, out var reason); return reason; };
        Func<string> Hero(MatchState s, MatchUnit u) => () => { FirstMatchHeroes.TryCast(s, 0, u.id, u.x, u.y, out var reason); return reason; };

        Play((s, fx) => { Put(s, 40, 0, FirstMatchRaces.Druid, 10, 13); Put(s, 41, 0, "Footman", 11, 13).hp = 40; Put(s, 42, 0, "Footman", 9, 13); return Skill(s, 40); },
            (s, fx) => { True(fx.ActiveRings == 1 && fx.ActivePainted(FxId.heal) == 1, "painted_fx_abilities: Mend rings and marks the healed unit only"); });
        Play((s, fx) => { Put(s, 40, 0, FirstMatchRaces.Stoneguard, 10, 13); return Skill(s, 40); },
            (s, fx) =>
            {
                Equal(1, fx.ActiveMarks(FxId.mark_shield), "painted_fx_abilities: Shield Wall wears a shield");
                for (int i = 0; i < 110; i++) { FirstMatchSimulation.Step(s, NoThink); fx.Observe(s, FxNow(s)); }
                Equal(0, fx.ActiveMarks(FxId.mark_shield), "painted_fx_abilities: the mark leaves with the window");
            });
        Play((s, fx) => { Put(s, 40, 0, FirstMatchRaces.ForestSentinel, 10, 13); return Skill(s, 40); },
            (s, fx) => Equal(1, fx.ActiveMarks(FxId.mark_aim), "painted_fx_abilities: Steady Aim"));
        Play((s, fx) => Hero(s, Put(s, 40, 0, FirstMatchRaces.AldrenTheWarden, 10, 13)),
            (s, fx) => True(fx.ActiveRings == 1 && fx.ActiveMarks(FxId.mark_rage) == 1, "painted_fx_abilities: War Cry rings and rages"));
        Play((s, fx) => { var nera = Put(s, 40, 0, FirstMatchRaces.NeraThePathfinder, 10, 13); Put(s, 41, 1, "Grunt", 12, 13); Put(s, 42, 1, "Grunt", 12, 12); return Hero(s, nera); },
            (s, fx) => { True(fx.ActiveRings == 1 && fx.ActivePainted(FxId.hit_magic_human) == 2, "painted_fx_abilities: Arrow Storm bursts on both targets (" + fx.ActivePainted(FxId.hit_magic_human) + ")"); });
        Play((s, fx) => { Put(s, 40, 0, FirstMatchRaces.Malachar, 10, 13); Put(s, 41, 1, "Grunt", 12, 13); return Skill(s, 40); },
            (s, fx) => True(fx.ActivePainted(FxId.chill) == 1 && fx.ActiveRings == 1, "painted_fx_abilities: Grave Chill frosts its target"));
        Play((s, fx) =>
            {
                Put(s, 40, 0, FirstMatchRaces.Necromancer, 10, 13);
                s.corpses = new MatchCorpses { version = FirstMatchCorpses.Version }; s.corpses.list.Add(new MatchCorpse { id = 77, x = 12, y = 13, expiresAt = 500 });
                return Skill(s, 40);
            },
            (s, fx) => True(fx.ActivePainted(FxId.raise) == 1, "painted_fx_abilities: Raise shows on the raised skeleton"));
        Play((s, fx) => { Put(s, 40, 0, FirstMatchRaces.FaelarSwiftwind, 10, 13); Put(s, 41, 0, "Footman", 11, 13); Put(s, 42, 0, "Peasant", 9, 13); return Skill(s, 40); },
            (s, fx) =>
            {
                True(fx.ActiveMarks(FxId.mark_speed) == 2 && fx.ActiveMarks(FxId.ability_ring) == 1, "painted_fx_abilities: Windstride marks the hero and the troop, not the worker, with its ring");
                long bytes = 0;
                for (int i = 0; i < 40; i++)
                {
                    FirstMatchSimulation.Step(s, NoThink); var before = GC.GetAllocatedBytesForCurrentThread();
                    fx.Observe(s, FxNow(s)); fx.Update(FxNow(s)); if (i > 5) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }
                Equal(0L, bytes, "painted_fx_abilities: an open aura allocates nothing per tick");
            });
        // An enemy caster in the fog shows nothing.
        var hidden = NewFx();
        try
        {
            var s = Arena(); s.nextId = 200; Put(s, 40, 1, FirstMatchRaces.Stoneguard, 25, 3); Refog(s); hidden.Observe(s, 0);
            FirstMatchAbilities.TryCast(s, 1, 40, out var why); Equal("", why, "painted_fx_abilities: the hidden cast is accepted");
            FirstMatchSimulation.Step(s, NoThink); hidden.Observe(s, FxNow(s)); hidden.Update(FxNow(s));
            True(hidden.ActiveRings == 0 && hidden.ActiveMarks(FxId.mark_shield) == 0, "painted_fx_abilities: a hidden caster shows no ring or mark");
        }
        finally { DropFx(hidden); }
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
