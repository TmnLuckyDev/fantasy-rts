using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-373: "Enemy force approaching from the east". Transient presentation state: reads the computer seat's Raid units once per tick, never serialized
    // or hashed. A notice fires when the computer's raiders go from none to some (a wave launched); a top-up of a live wave stays quiet.
    // North is +y (the minimap draws y upwards), east is +x. The direction is the wave's mean position seen from the player's HQ.
    public sealed class FirstMatchWaveNotice
    {
        MatchState owner; int lastTick = -1; bool live;

        // Eight compass names; the dominant-axis test is integer: an axis counts when it is at least 5/12 of the longer one (about 22.5 degrees).
        public static string Direction(int dx, int dy)
        {
            int ax = System.Math.Abs(dx), ay = System.Math.Abs(dy);
            if (ax == 0 && ay == 0) return "";
            bool sideways = ax * 12 >= ay * 5, upright = ay * 12 >= ax * 5;
            string ns = dy > 0 ? "north" : "south", ew = dx > 0 ? "east" : "west";
            return sideways && upright ? ns + ew : sideways ? ew : ns;
        }
        public static string Text(string direction) => direction.Length == 0 ? "Enemy force approaching" : "Enemy force approaching from the " + direction;

        public string Observe(MatchState s)
        {
            if (s == null) return null;
            if (!ReferenceEquals(s, owner) || s.tick < lastTick) { owner = s; live = false; }
            lastTick = s.tick;
            if (s.outcome.Length > 0 || FirstMatchTwoSeats.Human1(s)) return null; // online seat 1 is a person, not a computer wave
            long sx = 0, sy = 0; int n = 0;
            foreach (var u in s.units) if (u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && u.order == "Raid") { sx += u.x; sy += u.y; n++; }
            bool was = live; live = n > 0;
            if (!live || was) return null;
            var hq = s.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            return hq == null ? Text("") : Text(Direction((int)(sx / n) - hq.x, (int)(sy / n) - hq.y));
        }
    }
}
