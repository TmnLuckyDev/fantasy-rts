using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-454: soldiers return to their order after a short chase. One key: chase_limit. Prints AI454_ lines (pins).
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyChaseLimit(System.Text.StringBuilder keys)
    {
        int leash = FirstMatchSimulation.LeashCells;
        // Attack-move: an enemy walks away behind the soldier. It follows only until the enemy is beyond the leash from where it left the route, then goes on to its destination.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 12); var g = Unit(s, 41, 1, "Grunt", 22, 12);
            Accept(s, 1, g.id, "Move", 3, 12, 0); Accept(s, 0, f.id, "Advance", 25, 12, 0);
            f.hp = 100000; g.hp = 100000; int west = 20, anchored = 0; MatchState mid = null;
            for (int i = 0; i < 500; i++)
            {
                FirstMatchSimulation.Step(s, NoThink); west = Math.Min(west, f.x);
                if (f.fightHome != 0) anchored++;
                if (mid == null && f.fightHome != 0 && f.x < 17) mid = Clone(s);
            }
            True(anchored > 0 && west >= 20 - leash - 1 && west <= 17, "attack-move follows, then gives up (" + (20 - west) + " cells back)");
            Equal((25, 12, "Idle", 0), (f.x, f.y, f.order, f.fightHome), "attack-move reaches its destination with no anchor left");
            // Save and load in the middle of the chase: the anchor is in the save and the loaded match plays the same way.
            True(mid != null && FirstMatchSimulation.Find(mid, 40).fightHome != 0, "a save during the chase keeps the anchor");
            var loaded = Clone(mid);
            for (int i = 0; i < 120; i++) { FirstMatchSimulation.Step(mid, NoThink); FirstMatchSimulation.Step(loaded, NoThink); }
            Equal(MatchHash.Compute(mid), MatchHash.Compute(loaded), "the loaded chase matches");
            // A new order forgets the anchor.
            var again = Clone(mid); var m = FirstMatchSimulation.Find(again, 40); m.fightHome = 12 * 64 + 20; m.fightTarget = 0; Accept(again, 0, 40, "Move", 25, 12, 0);
            Equal(0, m.fightHome, "a new order forgets the anchor");
            Debug.Log("AI454_ATTACK_MOVE cells_back=" + (20 - west) + " arrived=" + f.x + "," + f.y);
        }

        // Idle: soldiers answer a passing raider that hits back, and walk back to where they stood. Further hits no longer move the limit.
        {
            var s = Arena(); var a = Unit(s, 40, 0, "Footman", 20, 11); var b = Unit(s, 41, 0, "Footman", 20, 12); var g = Unit(s, 42, 1, "Grunt", 23, 12);
            Accept(s, 1, g.id, "Move", 3, 12, 0); a.hp = 100000; b.hp = 100000; g.hp = 100000; int west = 20; bool defended = false;
            for (int i = 0; i < 600; i++) { FirstMatchSimulation.Step(s, NoThink); west = Math.Min(west, Math.Min(a.x, b.x)); defended |= a.order == "Defend" || b.order == "Defend"; }
            True(defended && west >= 20 - FirstMatchSimulation.DefenseLeashCells - 1, "idle soldiers answer and stay near (" + (20 - west) + " cells)");
            Equal((20, 11, 20, 12, "Idle", "Idle"), (a.x, a.y, b.x, b.y, a.order, b.order), "both are back where they stood");
            Debug.Log("AI454_IDLE cells_away=" + (20 - west) + " home=1");
        }

        // A soldier on its way back answers a hit from inside the leash, and ignores one from outside it.
        foreach (var home in new[] { 24, 14 })
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 24, 8); var h = Unit(s, 41, 1, "Archer", 28, 8);
            f.order = "Move"; f.targetX = home; f.targetY = 8; f.fightHome = 8 * 64 + home + 1; Accept(s, 1, h.id, "Attack", 0, 0, f.id);
            int hp = f.hp; bool answered = false; for (int i = 0; i < 40 && f.hp == hp; i++) FirstMatchSimulation.Step(s, NoThink);
            True(f.hp < hp, "the Archer hits the returning soldier"); answered = f.order == "Defend";
            Equal(28 - home <= FirstMatchSimulation.DefenseLeashCells, answered, "returning soldier, archer " + (28 - home) + " cells from home");
            Debug.Log("AI454_RETURNING archer_from_home=" + (28 - home) + " order=" + f.order);
        }

        // The enemy flees the way the attack-move goes: one anchor, where the soldier left its route; it walks on without turning and reaches its destination.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 9, 12); var g = Unit(s, 41, 1, "Grunt", 12, 12); f.hp = 100000; g.hp = 100000;
            Accept(s, 1, g.id, "Move", 28, 12, 0); Accept(s, 0, f.id, "Advance", 25, 12, 0);
            var anchors = new System.Collections.Generic.List<int>(); int x = f.x; bool back = false;
            for (int i = 0; i < 600 && f.order == "Advance"; i++)
            { FirstMatchSimulation.Step(s, NoThink); back |= f.x < x; x = f.x; if (f.fightHome != 0 && !anchors.Contains(f.fightHome)) anchors.Add(f.fightHome); }
            Equal((1, 25, 12, "Idle", false), (anchors.Count, f.x, f.y, f.order, back), "attack-move after an enemy that flees ahead: anchors, end cell, order, stepped back");
            Debug.Log("AI454_AHEAD anchors=" + anchors.Count + " arrived=" + f.x + "," + f.y);
        }

        // The same for the computer's raid (its attack-move): a Footman that flees ahead of it does not move the anchor along.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 19, 13); var g = Unit(s, 41, 1, "Grunt", 22, 13, "Raid"); f.hp = 100000; g.hp = 100000;
            Accept(s, 0, f.id, "Move", 8, 13, 0); var anchors = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 600; i++) { FirstMatchSimulation.Step(s, NoThink); if (g.fightHome != 0 && !anchors.Contains(g.fightHome)) anchors.Add(g.fightHome); if (f.order != "Move") break; }
            Equal(1, anchors.Count, "a raid keeps one anchor while the enemy flees ahead");
            Debug.Log("AI454_RAID_AHEAD anchors=" + anchors.Count);
        }

        // A Defend runs out 7 cells from home: the Archer ranks first but is 10 cells from home, so the Grunt inside the leash is taken.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 12, "Defend"); Unit(s, 41, 1, "Archer", 23, 12, "Stop"); var g = Unit(s, 42, 1, "Grunt", 20, 14, "Stop");
            int home = 12 * 64 + 13 + 1; f.work = 0; f.cargo = 12 * 64 + 20; f.queued = 0; f.fightHome = home;
            FirstMatchSimulation.Step(s, NoThink);
            Equal((g.id, home, "Idle"), (f.fightTarget, f.fightHome, f.order), "after the answer: target, home, order");
            Debug.Log("AI454_NEXT target=" + f.fightTarget);
        }

        // AI-466: a one-tick gap in range, on a tick without a step, does not move the anchor; only a step of the route does. The Grunt is held three cells ahead.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 9, 12); var g = Unit(s, 41, 1, "Grunt", 12, 12, "Stop"); f.hp = 100000; g.hp = 100000;
            Accept(s, 0, f.id, "Advance", 28, 12, 0);
            var anchors = new System.Collections.Generic.List<int>(); int x = f.x, gaps = 0; bool stepped = false;
            for (int i = 0; i < 400 && f.x < 24; i++)
            {
                g.x = f.x + (stepped ? 4 : 3); g.y = 12; if (stepped) gaps++;
                FirstMatchSimulation.Step(s, NoThink); stepped = f.x != x; x = f.x;
                if (f.fightHome != 0 && !anchors.Contains(f.fightHome)) anchors.Add(f.fightHome);
            }
            Equal((1, true), (anchors.Count, gaps >= 5), "one-tick gaps in range: anchors, at least five gaps");
            Debug.Log("AI466_GAP anchors=" + anchors.Count + " gaps=" + gaps);
        }

        // AI-466: the same for the computer's raid.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 19, 13, "Stop"); var g = Unit(s, 41, 1, "Grunt", 22, 13, "Raid"); f.hp = 100000; g.hp = 100000;
            var anchors = new System.Collections.Generic.List<int>(); int x = g.x, gaps = 0; bool stepped = false;
            for (int i = 0; i < 400 && g.x > 11; i++)
            {
                f.x = g.x - (stepped ? 4 : 3); f.y = 13; if (stepped) gaps++;
                FirstMatchSimulation.Step(s, NoThink); stepped = g.x != x; x = g.x;
                if (g.fightHome != 0 && !anchors.Contains(g.fightHome)) anchors.Add(g.fightHome);
            }
            Equal((1, true), (anchors.Count, gaps >= 5), "raid, one-tick gaps in range: anchors, at least five gaps");
            Debug.Log("AI466_RAID_GAP anchors=" + anchors.Count + " gaps=" + gaps);
        }

        // AI-466: a Defend runs out 9 cells from home (inside the Defend leash, outside the idle one): no target is taken just to be dropped, the soldier walks home.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 12, "Defend"); Unit(s, 41, 1, "Archer", 23, 12, "Stop"); Unit(s, 42, 1, "Grunt", 18, 14, "Stop");
            f.work = 0; f.cargo = 12 * 64 + 20; f.queued = 0; f.fightHome = 12 * 64 + 11 + 1;
            FirstMatchSimulation.Step(s, NoThink);
            Equal((0, "Move", 11, 12), (f.fightTarget, f.order, f.targetX, f.targetY), "Defend over, 9 cells from home: target, order, walk-home goal");
            Debug.Log("AI466_FAR target=" + f.fightTarget + " order=" + f.order);
        }

        // AI-466: a direct Attack order forgets the attack-move anchor.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 9, 12); var g = Unit(s, 41, 1, "Grunt", 12, 12); f.hp = 100000; g.hp = 100000;
            Accept(s, 1, g.id, "Move", 28, 12, 0); Accept(s, 0, f.id, "Advance", 25, 12, 0);
            for (int i = 0; i < 100 && f.fightHome == 0; i++) FirstMatchSimulation.Step(s, NoThink);
            True(f.fightHome != 0, "the attack-move is chasing");
            int movement = f.movement; Accept(s, 0, f.id, "Attack", 0, 0, g.id);
            Equal((0, movement), (f.fightHome, f.movement), "after a direct attack: anchor, stride count");
            Debug.Log("AI466_ATTACK anchor=" + f.fightHome);
        }

        // A direct attack order keeps following.
        {
            var s = Arena(); var f = Unit(s, 40, 0, "Footman", 20, 12); var g = Unit(s, 41, 1, "Grunt", 22, 12);
            f.hp = 100000; g.hp = 100000; Accept(s, 0, f.id, "Attack", 0, 0, g.id); Accept(s, 1, g.id, "Move", 3, 12, 0); int west = 20;
            for (int i = 0; i < 500; i++) { FirstMatchSimulation.Step(s, NoThink); west = Math.Min(west, f.x); }
            True(20 - west > leash + 4, "an Attack order follows past the leash"); Equal("Attack", f.order, "and stays an Attack order");
            Debug.Log("AI454_ATTACK_ORDER cells_followed=" + (20 - west));
        }
        keys.Append(" chase_limit=1");
    }
}
