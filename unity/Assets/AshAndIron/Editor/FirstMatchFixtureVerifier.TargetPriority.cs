using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-340 (target class ranking) and AI-341 (re-acquire after a kill, no overkill). Prints AI340_ and AI341_ lines (pins) and appends the two keys.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyTargetPriority(System.Text.StringBuilder keys)
    {
        // AI-340: 2 Footmen and a Peasant-class worker against an Archer and a Grunt: Archer (it can hit back), Grunt, then the worker, for both Footmen,
        // although the worker is nearest and the Grunt nearer than the Archer.
        {
            var s = Arena(); var f1 = Unit(s, 12, 0, "Footman", 10, 10); var f2 = Unit(s, 13, 0, "Footman", 10, 11);
            var arch = Unit(s, 14, 1, "Archer", 13, 10, "Stop"); var grunt = Unit(s, 15, 1, "Grunt", 12, 12, "Stop"); var peon = Unit(s, 16, 1, "Peon", 11, 10, "Stop");
            foreach (var f in new[] { f1, f2 })
            {
                True(FirstMatchSimulation.Outranks(s, f, arch, grunt) && FirstMatchSimulation.Outranks(s, f, grunt, peon) && FirstMatchSimulation.Outranks(s, f, arch, peon), "AI-340: Archer before Grunt before worker for Footman #" + f.id);
                True(!FirstMatchSimulation.Outranks(s, f, peon, grunt) && !FirstMatchSimulation.Outranks(s, f, grunt, arch), "AI-340: the ranking is strict");
            }
            Equal((0, 2, 3), (FirstMatchSimulation.TargetClass(s, f1, arch), FirstMatchSimulation.TargetClass(s, f1, grunt), FirstMatchSimulation.TargetClass(s, f1, peon)), "AI-340: classes hits-back, melee, worker");
            for (int i = 0; i < 8; i++) FirstMatchSimulation.Step(s, NoThink);
            Equal((arch.id, arch.id), (f1.fightTarget, f2.fightTarget), "AI-340: both Footmen acquire the Archer first");
            // separation, then lower hp, then id
            var t = Arena(); var fx = Unit(t, 12, 0, "Footman", 10, 10); var ga = Unit(t, 13, 1, "Grunt", 12, 10, "Stop"); var gb = Unit(t, 14, 1, "Grunt", 8, 10, "Stop");
            True(FirstMatchSimulation.Outranks(t, fx, ga, gb) && !FirstMatchSimulation.Outranks(t, fx, gb, ga), "AI-340: equal class, separation and hp: the lower id (#13) ranks first");
            gb.hp = 50; True(FirstMatchSimulation.Outranks(t, fx, gb, ga) && !FirstMatchSimulation.Outranks(t, fx, ga, gb), "AI-340: then the lower hp wins over the lower id");
            // Advance shares the ranking: the Archer (hits back) before the nearer Grunt.
            var v = Arena(); var fa = Unit(v, 12, 0, "Footman", 10, 10, "Advance"); fa.targetX = 20; fa.targetY = 10;
            var a2 = Unit(v, 14, 1, "Archer", 13, 10, "Stop"); var g2 = Unit(v, 15, 1, "Grunt", 12, 11, "Stop");
            Equal(a2.id, FirstMatchSimulation.AdvanceTarget(v, fa).id, "AI-340: Advance picks the Archer over the nearer Grunt");
            Debug.Log("AI340_TARGET_PRIORITY classes=0,2,3 first_target=" + f1.fightTarget + "," + f2.fightTarget + " advance_target=" + FirstMatchSimulation.AdvanceTarget(v, fa).id);
            keys.Append(" target_priority=1");
        }
    }

    // wasted arrows that will land (next Step) on a dead target or on one already killed by an earlier arrow of the same batch
    static int WastedNext(MatchState s)
    {
        var left = new Dictionary<int, int>(); int w = 0;
        foreach (var m in s.missiles.list)
        {
            if (m.arrives > s.tick + 1) continue;
            var b = FirstMatchSimulation.AttackTarget(s, m.target);
            if (b == null || b.hp <= 0) { w++; continue; }
            if (!left.TryGetValue(b.id, out int h)) h = b.hp;
            if (h <= 0) { w++; continue; }
            left[b.id] = h - FirstMatchSimulation.ArrowDamage(s, m, b);
        }
        return w;
    }

    static void VerifyReacquire(System.Text.StringBuilder keys)
    {
        // AI-341: an explicit Attack that kills hands the unit its next target in the same tick (no Idle wait for the 4-tick cadence).
        {
            var s = Arena(); var f = Unit(s, 12, 0, "Footman", 10, 10); var g1 = Unit(s, 13, 1, "Grunt", 11, 10, "Stop"); var g2 = Unit(s, 14, 1, "Grunt", 10, 12, "Stop");
            g1.hp = 5; Accept(s, 0, f.id, "Attack", 0, 0, g1.id);
            FirstMatchSimulation.Step(s, NoThink);
            True(g1.hp <= 0, "AI-341: the Footman killed the first Grunt");
            Equal(g2.id, f.fightTarget, "AI-341: the same tick it holds the next target");
        }
        // AI-341: two Archers and a Footman on a 5-HP Grunt: the first arrow already kills it, so the second Archer keeps its shot (one arrow, no cooldown spent).
        {
            var s = Arena(); var a1 = Troop(s, 40, 0, FirstMatchTroops.Archer, 10, 13); var a2 = Troop(s, 42, 0, FirstMatchTroops.Archer, 14, 9);
            var g = Unit(s, 41, 1, "Grunt", 14, 13, "Stop"); g.hp = 5; int launches = 0;
            FirstMatchSimulation.Step(s, NoThink, (id, t) => { if (id == 40 || id == 42) launches++; });
            Equal((1, 1), (launches, s.missiles.list.Count), "AI-341: one arrow covers the 5-HP Grunt, the second Archer holds its shot");
            True(a1.cooldown == 17 && a2.cooldown == 0, "AI-341: only the shooter spends its cooldown");
        }
        // 4 Archers against 3 Advancing Grunts (hp 24): wasted arrows with the guard off (the AI-320 behaviour) and on, and the longest stretch an Archer
        // that has fought stays without a target while a Grunt is inside its acquire radius.
        int wastedOn = 0, wastedOff = 0, gapOn = 0, killsOn = 0, endOn = 0, archersLeft = 0;
        foreach (bool guard in new[] { false, true })
        {
            var s = Arena(); s.fixtureNoArrowGuard = !guard; var archers = new List<MatchUnit>(); var grunts = new List<MatchUnit>();
            for (int i = 0; i < 4; i++) archers.Add(Unit(s, 12 + i, 0, "Archer", 11, 10 + i));
            for (int i = 0; i < 3; i++) { var g = Unit(s, 20 + i, 1, "Grunt", 17 + i, 11); g.hp = 24; grunts.Add(g); Accept(s, 1, g.id, "Advance", 11, 11, 0); }
            int wasted = 0, gap = 0, kills = 0; var run = new int[4]; var engaged = new bool[4]; var dead = new bool[3];
            for (int t = 0; t < 600 && grunts.Exists(g => g.hp > 0) && archers.Exists(a => a.hp > 0); t++)
            {
                wasted += WastedNext(s);
                FirstMatchSimulation.Step(s, NoThink);
                for (int i = 0; i < 4; i++)
                {
                    var a = archers[i]; if (a.hp <= 0) continue;
                    if (a.fightTarget != 0) { engaged[i] = true; run[i] = 0; continue; }
                    if ((engaged[i] || run[i] > 0) && grunts.Exists(g => g.hp > 0 && (g.x - a.x) * (g.x - a.x) + (g.y - a.y) * (g.y - a.y) <= 36)) gap = Math.Max(gap, ++run[i]); else run[i] = 0;
                    engaged[i] = false;
                }
                for (int i = 0; i < 3; i++) if (!dead[i] && grunts[i].hp <= 0) { dead[i] = true; kills++; }
            }
            Debug.Log("AI341_REACQUIRE guard=" + (guard ? 1 : 0) + " wasted_arrows=" + wasted + " max_idle_gap=" + gap + " kills=" + kills + " end_tick=" + s.tick + " archers_left=" + archers.FindAll(a => a.hp > 0).Count);
            if (guard) { wastedOn = wasted; gapOn = gap; killsOn = kills; endOn = s.tick; archersLeft = archers.FindAll(a => a.hp > 0).Count; } else wastedOff = wasted;
        }
        Equal(3, killsOn, "AI-341: all three Grunts die");
        True(wastedOn < wastedOff, "AI-341: fewer wasted arrows with the guard (" + wastedOn + " < " + wastedOff + ")");
        True(gapOn <= 1, "AI-341: no Idle gap longer than 1 tick between kills (" + gapOn + ")");
        keys.Append(" reacquire_no_overkill=1");
    }
}
