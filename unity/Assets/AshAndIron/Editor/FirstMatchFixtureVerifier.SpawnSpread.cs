using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-378 spawn_spread: a trained unit appears on the door cell (not on the building), walks to the default rally when none is set, and 8 units given one Move target end on 8 distinct cells.
// An Idle stack also spreads. Offline sim; the Quantum mirror (WorldSim.SettleMove, SeparateIdle, DefaultRally, SpawnCell) is held by world parity.
public static partial class FirstMatchFixtureVerifier
{
    // Idle, or an Idle unit that stepped off a shared cell (a Move to a cell within IdleRings, AI-378).
    static bool IdleOrSettling(MatchUnit u) => u.order == "Idle" || (u.order == "Move" && System.Math.Max(System.Math.Abs(u.targetX - u.x), System.Math.Abs(u.targetY - u.y)) <= FirstMatchSpread.IdleRings);

    static void VerifySpawnAndSpread(System.Text.StringBuilder keys)
    {
        // 1. The door cell and the default rally.
        var s = RallyScene(out var bar); int before = s.units.Count; FirstMatchSimulation.Step(s, NoThink);
        var made = s.units.Find(u => u.team == 0 && u.kind == "Footman" && u.id >= s.nextId - 1); True(s.units.Count == before + 1 && made != null, "spawn_spread: a Footman is trained");
        True(made.x == bar.x + 2 && made.y == bar.y, "spawn_spread: the Footman stands on the door cell 2 cells out, got " + made.x + "," + made.y);
        True(made.x != bar.x || made.y != bar.y, "spawn_spread: not inside the footprint");
        Equal("Move", made.order, "spawn_spread: with no rally the Footman walks"); True(made.targetX == bar.x + 1 && made.targetY == bar.y - 2, "spawn_spread: to the default rally in front of the Barracks (AI-497), got " + made.targetX + "," + made.targetY);
        for (int i = 0; i < 60; i++) FirstMatchSimulation.Step(s, NoThink);
        True(made.x == bar.x + 1 && made.y == bar.y - 2 && made.order == "Idle", "spawn_spread: it arrives and stands idle on the default rally");
        // an explicit rally still wins
        var r = RallyScene(out var rb); FirstMatchRally.TrySet(r, 0, rb.id, 14, 10, out _); FirstMatchSimulation.Step(r, NoThink);
        var rm = r.units.Find(u => u.team == 0 && u.kind == "Footman" && u.id >= r.nextId - 1); True(rm != null && rm.targetX == 14 && rm.targetY == 10, "spawn_spread: an explicit rally wins");

        // 2. Eight units given one Move target end on eight distinct cells next to it.
        var m = FirstMatchSimulation.NewMatch(); var ids = new List<int>(); int placed = 0;
        for (int y = 5; y < 22 && placed < 8; y++) for (int x = 8; x < 16 && placed < 8; x++)
            if (FirstMatchTerrain.IsPassable(m, x, y) && !m.units.Exists(v => v.x == x && v.y == y) && !m.buildings.Exists(v => v.x == x && v.y == y) && (x != 14 || y != 10)) { ids.Add(FirstMatchSimulation.Add(m, 200 + placed, 0, "Footman", x, y, 96).id); placed++; }
        Equal(8, placed, "spawn_spread: eight units placed");
        foreach (int id in ids) Equal("", FirstMatchSimulation.Issue(m, 0, id, "Move", 14, 10, 0), "spawn_spread: the Move is accepted");
        for (int t = 0; t < 400; t++) FirstMatchSimulation.Step(m, NoThink);
        var cells = new HashSet<int>(); foreach (int id in ids) { var u = FirstMatchSimulation.Find(m, id); cells.Add(u.y * 100 + u.x); True(u.order == "Idle" && System.Math.Max(System.Math.Abs(u.x - 14), System.Math.Abs(u.y - 10)) <= FirstMatchSpread.SettleRings, "spawn_spread: unit " + id + " settled near the target, " + u.order + " " + u.x + "," + u.y); }
        Equal(8, cells.Count, "spawn_spread: eight distinct end cells");

        // 3. An Idle stack spreads: two Footmen on one cell, the higher id steps off.
        var k = FirstMatchSimulation.NewMatch(); FirstMatchSimulation.Add(k, 300, 0, "Footman", 12, 18, 96); var top = FirstMatchSimulation.Add(k, 301, 0, "Footman", 12, 18, 96);
        for (int t = 0; t < 60; t++) FirstMatchSimulation.Step(k, NoThink);
        var low = FirstMatchSimulation.Find(k, 300); True(low.x == 12 && low.y == 18 && (top.x != 12 || top.y != 18) && top.order == "Idle", "spawn_spread: the higher id leaves an Idle stack, got " + top.x + "," + top.y);
        keys.Append(" spawn_spread=1");
        VerifySpawnPlace(keys);
    }

    // AI-497: a player's new soldiers each take a cell of their own in the open, also around a set rally (which the first one takes exactly).
    static void VerifySpawnPlace(System.Text.StringBuilder keys)
    {
        foreach (bool set in new[] { false, true })
        {
            var s = RallyScene(out var bar);
            var farm = new MatchUnit { id = 92, team = 0, kind = FirstMatchRaces.Farm, x = bar.x + 3, y = bar.y, hp = 100, order = "Ready" }; s.buildings.Add(farm);
            if (set) Equal("", FirstMatchRally.TrySet(s, 0, bar.id, 14, 10, out _), "spawn_place: the rally is set");
            var made = new List<MatchUnit>();
            for (int i = 0; i < 12; i++)
            {
                var u = FirstMatchSimulation.Add(s, 400 + i, 0, "Footman", bar.x + 2, bar.y, 96); FirstMatchRally.Apply(s, bar, u); made.Add(u);
            }
            var at = set ? "spawn_place: rally: " : "spawn_place: no rally: ";
            True(made[0].targetX == (set ? 14 : bar.x + 1) && made[0].targetY == (set ? 10 : bar.y - 2), at + "the first takes the point itself, got " + made[0].targetX + "," + made[0].targetY);
            foreach (var u in made)
            {
                True(!FirstMatchSpread.Hidden(s, u.targetX, u.targetY), at + "#" + u.id + " is not behind a building, " + u.targetX + "," + u.targetY);
                foreach (var v in made) True(u == v || System.Math.Abs(u.targetX - v.targetX) + System.Math.Abs(u.targetY - v.targetY) >= 2, at + "#" + u.id + " and #" + v.id + " share no cell or edge");
            }
        }
        keys.Append(" spawn_place=1");
        VerifyMusterSeen(keys);
    }

    // AI-510: where a player's new soldiers go never depends on what the seat cannot see, and a full muster area never sends one onto a taken cell.
    static void VerifyMusterSeen(System.Text.StringBuilder keys)
    {
        foreach (bool set in new[] { false, true })
        {
            string plain = MusterTargets(set, null);
            foreach (var hidden in set ? new[] { "unit", "walker", "building" } : new[] { "unit", "walker" }) // a building at the default rally stands beside the Barracks, always in sight
                Equal(plain, MusterTargets(set, hidden), "muster_seen: an unseen enemy " + hidden + (set ? " at the rally" : " walking to the default rally") + " changes nothing");
        }
        True(MusterTargets(true, "seen") != MusterTargets(true, null), "muster_seen: a seen enemy on the rally cell is stepped around");

        // A worker ordered onto an unseen enemy building keeps its target until it can see the building.
        var w = MusterScene(out _); w.buildings.Add(new MatchUnit { id = 700, team = 1, kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(w, 1), Role.Barracks), x = 22, y = 6, hp = 100, order = "Ready" });
        var peon = FirstMatchSimulation.Add(w, 702, 0, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(w, 0), Role.Worker), 12, 18, 40);
        Equal("", FirstMatchSimulation.Issue(w, 0, peon.id, "Move", 22, 6, 0), "muster_seen: the worker is sent out");
        for (int t = 0; t < 10; t++) FirstMatchSimulation.Step(w, NoThink);
        True(peon.targetX == 22 && peon.targetY == 6, "muster_seen: the worker's target is unchanged, got " + peon.targetX + "," + peon.targetY);

        // The whole muster area taken: the nearest free cell further out; the whole map taken: it stays by the door.
        foreach (bool all in new[] { false, true })
        {
            var s = MusterScene(out var bar); Equal("", FirstMatchRally.TrySet(s, 0, bar.id, 14, 10, out _), "muster_seen: the rally is set");
            var taken = new HashSet<int>(); int id = 1000;
            for (int y = 0; y < FirstMatchTerrain.Height(s); y++)
            for (int x = 0; x < FirstMatchTerrain.Width(s); x++)
                if (FirstMatchTerrain.IsPassable(s, x, y) && (all || System.Math.Max(System.Math.Abs(x - 14), System.Math.Abs(y - 10)) <= FirstMatchSpread.MusterReach))
                { FirstMatchSimulation.Add(s, id++, 0, "Footman", x, y, 96); taken.Add(y * 1000 + x); }
            var u = FirstMatchSimulation.Add(s, 400, 0, "Footman", bar.x + 2, bar.y, 96); FirstMatchRally.Apply(s, bar, u);
            if (all) Equal("Idle", u.order, "muster_seen: with no free cell it stays by the door");
            else True(u.order == "Move" && FirstMatchTerrain.IsPassable(s, u.targetX, u.targetY) && !taken.Contains(u.targetY * 1000 + u.targetX), "muster_seen: with the area full it takes a free cell further out, got " + u.targetX + "," + u.targetY);
        }
        keys.Append(" muster_seen=1");
    }

    static MatchState MusterScene(out MatchUnit bar)
    {
        var s = RallyScene(out bar); bar.queued = 0; s.reserved[0] = 0; FirstMatchSimulation.Step(s, NoThink); return s;
    }

    // The targets of three new soldiers. `enemy`: null, or one thing of the other seat at the muster point.
    static string MusterTargets(bool set, string enemy)
    {
        var s = MusterScene(out var bar);
        int px = set ? 22 : bar.x + FirstMatchSpread.MusterAhead, py = set ? 6 : bar.y - FirstMatchSpread.MusterBelow;
        if (set) Equal("", FirstMatchRally.TrySet(s, 0, bar.id, px, py, out _), "muster_seen: the rally is set");
        string race = FirstMatchRaces.RaceOf(s, 1), blade = FirstMatchRaces.Kind(race, Role.Blade);
        if (enemy == "building") s.buildings.Add(new MatchUnit { id = 600, team = 1, kind = FirstMatchRaces.Kind(race, Role.Barracks), x = px, y = py - 1, hp = 100, order = "Ready" });
        else if (enemy == "walker") { var e = FirstMatchSimulation.Add(s, 600, 1, blade, 30, 20, 96); e.order = "Move"; e.targetX = px; e.targetY = py; }
        else if (enemy == "unit" && set) FirstMatchSimulation.Add(s, 600, 1, blade, px, py, 96);
        else if (enemy == "unit") { var e = FirstMatchSimulation.Add(s, 600, 1, blade, 30, 20, 96); e.order = "Advance"; e.targetX = px; e.targetY = py; }
        else if (enemy == "seen") FirstMatchSimulation.Add(s, 600, 1, blade, px = bar.x + 1, py = bar.y - 2, 96);
        if (enemy == "seen") Equal("", FirstMatchRally.TrySet(s, 0, bar.id, px, py, out _), "muster_seen: the rally is set on the seen enemy");
        if (enemy != null)
        {
            var at = s.units.Find(v => v.id == 600) ?? s.buildings.Find(v => v.id == 600);
            Equal(enemy == "seen", FirstMatchSimulation.TeamSees(s, 0, at), "muster_seen: the " + enemy + " is seen");
        }
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < 3; i++)
        {
            var u = FirstMatchSimulation.Add(s, 400 + i, 0, "Footman", bar.x + 2, bar.y, 96); FirstMatchRally.Apply(s, bar, u);
            text.Append(u.order).Append(' ').Append(u.targetX).Append(',').Append(u.targetY).Append(';');
        }
        return text.ToString();
    }

    // AI-517: a player's route does not bend around an enemy wall the player has never seen; once seen it does, and the wall stays known out of sight.
    // The wall still stands in the way, and the computer keeps knowing every structure. Offline; the Quantum mirror is held by world parity (p1-walls-unseen).
    static void VerifyUnseenWalls(System.Text.StringBuilder keys)
    {
        MatchState plain = UnseenWallScene(false), walled = UnseenWallScene(true);
        var a = plain.units.Find(v => v.id == 5); var b = walled.units.Find(v => v.id == 5);
        Func<bool> seen = () => walled.buildings.Exists(w => FirstMatchTerrain.Fog(walled, w.x, w.y) == 2);
        Func<MatchState, bool> order = s => FirstMatchSimulation.Issue(s, 0, 5, "Move", 16, 12, 0) == "";
        True(order(plain) && order(walled) && !seen(), "unseen_walls: the soldier is sent past a wall its side cannot see");
        int unseenTicks = 0;
        while (!seen() && unseenTicks < 200)
        {
            FirstMatchSimulation.Step(plain, NoThink); FirstMatchSimulation.Step(walled, NoThink); unseenTicks++;
            True(a.x == b.x && a.y == b.y, "unseen_walls: an unseen wall does not bend the path, tick " + unseenTicks + " " + b.x + "," + b.y + " for " + a.x + "," + a.y);
        }
        True(seen() && unseenTicks >= 10, "unseen_walls: the wall comes into sight on the way");
        for (int t = 0; t < 600 && (b.x != 16 || b.y != 12); t++) FirstMatchSimulation.Step(walled, NoThink);
        True(b.x == 16 && b.y == 12, "unseen_walls: the soldier then goes round the wall and arrives, got " + b.x + "," + b.y);

        // Back home, out of sight: the next route goes round from the first step. A soldier of a side that never saw the wall walks straight.
        True(FirstMatchSimulation.Issue(walled, 0, 5, "Move", 6, 12, 0) == "", "unseen_walls: called home");
        for (int t = 0; t < 600; t++) FirstMatchSimulation.Step(walled, NoThink);
        True(b.x == 6 && b.y == 12 && !seen(), "unseen_walls: home again with the wall out of sight");
        var wall = walled.buildings.Find(w => w.y == 12);
        True(FirstMatchWalls.Known(walled, 0, wall), "unseen_walls: the wall is remembered");
        var loaded = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(walled));
        True(FirstMatchWalls.Known(loaded, 0, loaded.buildings.Find(w => w.id == wall.id)), "unseen_walls: a save keeps the memory");
        var fresh = UnseenWallScene(true); var view = FirstMatchWalls.View(walled, 0, false); var freshView = FirstMatchWalls.View(fresh, 0, false);
        True(view != null && !view.IsPassable(15, 12) && (freshView == null || freshView.IsPassable(15, 12)), "unseen_walls: only the side that has seen the wall plans around it");

        // The computer is not fogged: its routes close a player's wall it has no sight of.
        var mine = walled.buildings[0]; mine.team = 0;
        var computer = FirstMatchWalls.View(walled, 1, false);
        True(computer != null && !computer.IsPassable(mine.x, mine.y), "unseen_walls: the computer knows every wall");
        keys.Append(" unseen_walls=1");
    }

    // A new first-land match with, for `walls`, a line of enemy wall at x = 15 across the road east, beyond the player's sight.
    static MatchState UnseenWallScene(bool walls)
    {
        var s = FirstMatchSimulation.NewMatch();
        string kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 1), Role.Wall);
        for (int y = 6; walls && y <= 17; y++) s.buildings.Add(new MatchUnit { id = 800 + y, team = 1, kind = kind, x = 15, y = y, hp = 100, order = "Ready" });
        return s;
    }

    static void VerifyRememberedWalls(System.Text.StringBuilder keys)
    {
        const int x = 15, y = 12;
        for (int seat = 0; seat < 2; seat++)
        {
            var s = Arena();
            FirstMatchTwoSeats.Enable(s);
            var scout = Unit(s, 40, seat, seat == 0 ? "Footman" : "Grunt", x - 1, y);
            var wall = new MatchUnit { id = 41, team = 1 - seat, kind = FirstMatchRaces.RunestoneWall, x = x, y = y, hp = 100, order = "Ready" };
            s.buildings.Add(wall);
            FirstMatchTerrain.RecomputeFog(s);
            scout.x = seat == 0 ? 6 : 29;
            FirstMatchTerrain.RecomputeFog(s);
            Equal(1, FirstMatchTerrain.Fog(s, seat, x, y), "remembered wall is now in fog");

            var seenHash = MatchHash.Compute(s);
            wall.seen = 0;
            True(MatchHash.Compute(s) != seenHash, "live wall seen bits affect the hash");
            wall.seen = 1 << seat;
            var legacy = MatchSaveStore.Parse(JsonUtility.ToJson(s));
            Equal(seenHash, MatchHash.Compute(legacy), "old saves recover memory from a surviving seen wall");

            Equal("", FirstMatchSimulation.TryDemolish(s, 1 - seat, wall.id, out _), "wall is demolished out of sight");
            FirstMatchTerrain.RecomputeFog(s);
            var loaded = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            var ghostHash = MatchHash.Compute(s);
            Equal(ghostHash, MatchHash.Compute(loaded), "save round trip keeps the remembered cell and hash");
            foreach (bool worker in new[] { false, true })
            {
                var view = FirstMatchWalls.View(loaded, seat, worker);
                True(view != null && !view.IsPassable(x, y), "both route views close the remembered cell");
                var otherView = FirstMatchWalls.View(loaded, 1 - seat, worker);
                True(otherView == null || otherView.IsPassable(x, y), "memory belongs only to the observing seat");
            }

            loaded.rememberedWalls.Clear();
            True(MatchHash.Compute(loaded) != ghostHash, "the remembered cell alone affects the hash");
            scout.x = x - 1;
            FirstMatchTerrain.RecomputeFog(s);
            Equal(2, FirstMatchTerrain.Fog(s, seat, x, y), "the seat scouts the empty cell");
            var cleared = FirstMatchWalls.View(s, seat, false);
            True(cleared == null || cleared.IsPassable(x, y), "scouting an empty cell reopens the route");
        }
        keys.Append(" remembered_walls=1");
    }
}
