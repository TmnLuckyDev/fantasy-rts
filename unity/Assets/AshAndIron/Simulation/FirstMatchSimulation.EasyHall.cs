namespace AshAndIron.Game.Rules
{
    public static partial class FirstMatchSimulation
    {
        const int EasyHallGraceTicks = 8400; // 7:00 at 20 Hz
        const int EasyHallApproachCells = 4;
        const int EasyRaidReturning = -1; // Move normally leaves work at zero.

        // Leave the scheduler alone. The opening waves fight along the usual approach, then walk home
        // instead of closing on the hall. A returning cannon must not stop to take a shot at the hall.
        static bool EarlyEasyRaidRetreat(MatchState s, MatchUnit raider)
        {
            if (raider.team != FirstMatchRaces.ComputerTeam || s.seats?.difficulty != MatchSetup.Easy)
                return false;
            if (raider.order == "Move" && raider.work == EasyRaidReturning)
            {
                Walk(s, raider);
                if (raider.order != "Move") raider.work = 0;
                return true;
            }
            if (raider.order != "Raid" || s.tick >= EasyHallGraceTicks ||
                FirstMatchSettings.RulesetOf(s) != Ruleset.Skirmish || FirstMatchTwoSeats.Human1(s))
                return false;

            var terrain = FirstMatchTerrain.Of(s);
            if (terrain == null) return false;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int x, out int y);
            int dx = raider.x - x, dy = raider.y - y;
            if (dx * dx + dy * dy > EasyHallApproachCells * EasyHallApproachCells)
                return false;

            var hall = FirstMatchComputer.Hall(s);
            if (hall == null || !TrySpawnCell(s, hall, out var rally))
                return true;
            raider.fightTarget = 0;
            if (Issue(s, raider.team, raider.id, "Move", rally.x, rally.y, 0) == "")
                raider.work = EasyRaidReturning;
            return true;
        }
    }
}
