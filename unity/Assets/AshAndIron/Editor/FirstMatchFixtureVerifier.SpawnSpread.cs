using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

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
    }
}
