using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifySeatStrikes(System.Text.StringBuilder keys)
    {
        foreach (bool reversed in new[] { false, true })
        {
            var s = SeatStrikeArena(17, 18, 12, "Advance", out var west, out var east);
            west.hp = east.hp = 1;
            if (reversed) s.units.Reverse();
            FirstMatchSimulation.Step(s, NoThink);
            True(west.hp <= 0 && east.hp <= 0, "seat_strikes: both lethal strikes land");
            Equal(0, s.used.Sum(), "seat_strikes: both casualties release population once");

            // Both Blades claim the one free cell between them. The winner of the cell
            // gets into melee range on the next tick, regardless of actor traversal.
            foreach (int yOffset in new[] { 0, 2 })
            {
                s = SeatStrikeArena(16, 18, 12, "Advance", out west, out east);
                east.y += yOffset;
                west.targetX = east.x; west.targetY = east.y;
                east.targetX = west.x; east.targetY = west.y;
                west.hp = east.hp = 1;
                west.movement = east.movement = FirstMatchSimulation.Pace(west) - 1;
                if (reversed) s.units.Reverse();
                FirstMatchTerrain.RecomputeFog(s);
                FirstMatchSimulation.Step(s, NoThink);
                if (yOffset == 0) True((west.x == 17) != (east.x == 17), "seat_strikes: one Blade takes the contested cell");
                while (s.tick < 40 && west.hp > 0 && east.hp > 0) FirstMatchSimulation.Step(s, NoThink);
                True(west.hp <= 0 || east.hp <= 0, "seat_strikes: one-cell duel ends");
            }

            s = SeatStrikeArena(27, 8, 13, "Attack", out west, out east);
            var westHall = StartHall(s, 0);
            var eastHall = StartHall(s, 1);
            // Put each striker one step from its target; both Halls fall in this tick.
            west.x = eastHall.x - 1; west.y = eastHall.y; west.work = eastHall.id;
            east.x = westHall.x + 1; east.y = westHall.y; east.work = westHall.id;
            westHall.hp = eastHall.hp = 1;
            if (reversed) s.units.Reverse();
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchSimulation.Step(s, NoThink);
            Equal("Draw", s.outcome, "seat_strikes: both Halls fall on the same tick");
        }
        keys.Append(" seat_strikes=1");
    }

    static MatchState SeatStrikeArena(int westX, int eastX, int y, string order, out MatchUnit west, out MatchUnit east)
    {
        var s = SeatMatch(FirstMatchSettings.FirstLand);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
        string blade = FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade);
        west = FirstMatchSimulation.Add(s, s.nextId++, 0, blade, westX, y, FirstMatchRaces.MaxHp(blade));
        east = FirstMatchSimulation.Add(s, s.nextId++, 1, blade, eastX, y, FirstMatchRaces.MaxHp(blade));
        west.order = east.order = order;
        s.used = new[] { 1, 1 };
        FirstMatchTerrain.RecomputeFog(s);
        return s;
    }
}
