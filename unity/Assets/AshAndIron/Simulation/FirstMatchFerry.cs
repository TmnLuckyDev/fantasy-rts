using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-163c (Phaser match.ts:28-29 transportCapacity 30 and boardingTimeout 180 s, board 594-639, embark 694-702, unload 641-688, updatePickups 704-720,
    // destroy 2022-2029): land units board an own Transport, ride hidden and inert, and land on free cells beside the ship; a sunk Transport takes its cargo down.
    // Embarked units leave MatchState.units (so nothing sees, targets, orders or counts them) and wait in MatchFerry beside the ship id.
    // The block is versioned and stays version 0 (empty) until the first embark. The computer never boards.
    [Serializable]
    public sealed class MatchFerry
    {
        public int version;                                       // FirstMatchFerry.Version = 1; 0 = unused or missing
        public List<MatchUnit> cargo = new List<MatchUnit>();     // embarked units, boarding order
        public List<int> ship = new List<int>();                  // the Transport id of each cargo entry
    }

    public static class FirstMatchFerry
    {
        public const int Version = 1, Capacity = 30, BoardTicks = 180 * 20, EmbarkReach = 2, UnloadReach2 = 49, SiteScan = 16, SiteTries = 10;
        public const string NotShip = "not_transport", Full = "transport_full", NoLanding = "no_landing", NoCargo = "no_cargo", NoRoom = "no_room", Ended = FirstMatchSimulation.GroupEnded;
        public const string PickupOrder = "Pickup", BoardOrder = "Board", UnloadOrder = "Unload";

        public static bool IsTransport(MatchUnit u) => u != null && FirstMatchRaces.RoleOf(u.kind) == Role.Transport;

        public static void Ensure(MatchState s)
        {
            if (s.ferry == null || s.ferry.cargo == null || s.ferry.ship == null) s.ferry = new MatchFerry();
            if ((s.ferry.version != Version && (s.ferry.version != 0 || s.ferry.cargo.Count > 0)) || s.ferry.cargo.Count != s.ferry.ship.Count) s.ferry = new MatchFerry();
        }

        public static int Aboard(MatchState s, int shipId)
        {
            int n = 0; if (s.ferry == null || s.ferry.ship == null) return 0;
            foreach (int id in s.ferry.ship) if (id == shipId) n++;
            return n;
        }

        // Population aboard (Phaser passengerPopulation).
        public static int Load(MatchState s, int shipId)
        {
            int n = 0; if (s.ferry == null || s.ferry.ship == null || s.ferry.cargo == null) return 0;
            for (int i = 0; i < s.ferry.ship.Count && i < s.ferry.cargo.Count; i++) if (s.ferry.ship[i] == shipId) n += FirstMatchTroops.Pop(s.ferry.cargo[i].kind);
            return n;
        }

        static int Cheb(int ax, int ay, int bx, int by) => Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));
        static int Sq(int ax, int ay, int bx, int by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);
        static bool Built(MatchState s, int x, int y) => s.buildings.Exists(b => b.hp > 0 && b.x == x && b.y == y);

        // The land cell beside sea cell (wx, wy) that `u` reaches soonest by path (ties lower y, then lower x), or false.
        static bool Landing(MatchState s, MatchUnit u, int wx, int wy, out int lx, out int ly)
        {
            lx = ly = 0; int best = int.MaxValue;
            for (int y = wy - 1; y <= wy + 1; y++)
            for (int x = wx - 1; x <= wx + 1; x++)
            {
                if ((x == wx && y == wy) || !FirstMatchTerrain.IsPassable(s, x, y) || Built(s, x, y)) continue;
                int d = FirstMatchTerrain.Distance(s, u.x, u.y, x, y);
                if (d >= 0 && d < best) { best = d; lx = x; ly = y; }
            }
            return best != int.MaxValue;
        }

        // The pickup water cell for `u` and `ship` (Phaser coast.meeting): shore water the ship can sail to and `u` can walk beside,
        // nearest by squared distance from both. Candidates are ranked, the first few are path-checked.
        static bool Site(MatchState s, MatchUnit u, MatchUnit ship, out int wx, out int wy)
        {
            wx = wy = 0; var found = new List<(int score, int x, int y)>();
            for (int y = u.y - SiteScan; y <= u.y + SiteScan; y++)
            for (int x = u.x - SiteScan; x <= u.x + SiteScan; x++)
            {
                if (!FirstMatchTerrain.IsWater(s, x, y)) continue;
                bool shore = false;
                for (int ny = y - 1; ny <= y + 1 && !shore; ny++) for (int nx = x - 1; nx <= x + 1; nx++) if (FirstMatchTerrain.IsPassable(s, nx, ny) && !Built(s, nx, ny)) { shore = true; break; }
                if (shore) found.Add((Sq(u.x, u.y, x, y) + Sq(ship.x, ship.y, x, y), x, y));
            }
            found.Sort((a, b) => a.score != b.score ? a.score.CompareTo(b.score) : a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            for (int i = 0; i < found.Count && i < SiteTries; i++)
                if (FirstMatchTerrain.ShipDistance(s, ship.x, ship.y, found[i].x, found[i].y) >= 0 && Landing(s, u, found[i].x, found[i].y, out _, out _)) { wx = found[i].x; wy = found[i].y; return true; }
            return false;
        }

        public static string TryBoard(MatchState s, int team, List<MatchUnit> group, int shipId, out string reason)
        {
            reason = "";
            var ship = FirstMatchSimulation.Find(s, shipId);
            if (ship == null || ship.team != team || ship.hp <= 0 || !IsTransport(ship)) { reason = NotShip; return "Choose one of your Transports."; }
            group = group.FindAll(g => !FirstMatchRaces.IsShip(g.kind)); // AI-198: ships are never boarded
            if (group.Count == 0) { reason = NotShip; return FirstMatchSimulation.ShipMixedNotice; }
            int remaining = Capacity - Load(s, ship.id);
            foreach (var v in s.units) if (v.hp > 0 && v.order == BoardOrder && v.work == ship.id && !group.Contains(v)) remaining -= FirstMatchTroops.Pop(v.kind);
            var order = new List<MatchUnit>(group); order.Sort((a, b) => a.id.CompareTo(b.id));
            bool full = false, accepted = false, pickup = ship.order == PickupOrder;
            int sx = pickup ? ship.targetX : 0, sy = pickup ? ship.targetY : 0;
            foreach (var u in order)
            {
                int size = FirstMatchTroops.Pop(u.kind);
                if (size > remaining) { full = true; continue; }
                if (Cheb(u.x, u.y, ship.x, ship.y) <= EmbarkReach && ship.order != PickupOrder) { remaining -= size; Embark(s, u, ship); accepted = true; continue; }
                if (!pickup)
                {
                    if (!Site(s, u, ship, out sx, out sy)) continue;
                    ship.order = PickupOrder; ship.targetX = sx; ship.targetY = sy; ship.work = 0; ship.queued = s.tick + BoardTicks; FirstMatchSimulation.ClearHold(ship); pickup = true;
                }
                if (!Landing(s, u, sx, sy, out int lx, out int ly)) continue;
                remaining -= size; accepted = true;
                u.order = BoardOrder; u.work = ship.id; u.targetX = lx; u.targetY = ly; FirstMatchSimulation.ClearHold(u);
            }
            if (accepted) { if (full) reason = Full; return ""; } // AI-198: a partial boarding says why the rest stay
            reason = full ? Full : NoLanding; return full ? "That Transport is full." : "No shore to board from. Move closer to the coast.";
        }

        internal static void Embark(MatchState s, MatchUnit u, MatchUnit ship)
        {
            s.units.Remove(u);
            if (s.ferry == null || s.ferry.version != Version) s.ferry = new MatchFerry { version = Version };
            u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; u.walking = false; u.selected = false; u.movement = 0;
            s.ferry.cargo.Add(u); s.ferry.ship.Add(ship.id);
        }

        // A boarder walks to its landing cell and embarks once the ship is at its pickup cell and adjacent.
        public static void BoardTick(MatchState s, MatchUnit u)
        {
            var ship = FirstMatchSimulation.Find(s, u.work);
            if (ship == null || ship.hp <= 0 || ship.order != PickupOrder) { u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; return; }
            if (ship.x == ship.targetX && ship.y == ship.targetY && Cheb(u.x, u.y, ship.x, ship.y) <= 1) { Embark(s, u, ship); return; }
            if (u.x != u.targetX || u.y != u.targetY) FirstMatchSimulation.Walk(s, u); else u.walking = false;
        }

        // The ship sails to its pickup cell, waits for its boarders, and stands down when none remain or the boarding window ends.
        public static void PickupTick(MatchState s, MatchUnit ship)
        {
            bool any = s.tick < ship.queued && s.units.Exists(v => v.hp > 0 && v.order == BoardOrder && v.work == ship.id);
            if (!any) { ship.order = "Idle"; ship.queued = 0; ship.targetX = ship.x; ship.targetY = ship.y; return; }
            if (ship.x != ship.targetX || ship.y != ship.targetY) FirstMatchSimulation.Walk(s, ship); else ship.walking = false;
        }

        // Unload: every selected Transport lands its cargo at once on the nearest free land cells within 7 cells (Phaser unload sites, nearest first).
        public static string TryUnload(MatchState s, int team, List<MatchUnit> ships, out string reason, bool targeted = false, int tx = 0, int ty = 0)
        {
            reason = "";
            foreach (var ship in ships) if (!IsTransport(ship) || ship.team != team) { reason = NotShip; return "Choose one of your Transports."; }
            bool any = false, loaded = false;
            foreach (var ship in ships)
            {
                if (Aboard(s, ship.id) == 0) continue; loaded = true;
                var sites = new List<(int d, int x, int y)>();
                for (int y = ship.y - 7; y <= ship.y + 7; y++)
                for (int x = ship.x - 7; x <= ship.x + 7; x++)
                {
                    int d = Sq(ship.x, ship.y, x, y);
                    if (d > UnloadReach2 || !FirstMatchTerrain.IsPassable(s, x, y) || Built(s, x, y)) continue;
                    if (targeted && (Math.Abs((long)tx - x) > 6 || Math.Abs((long)ty - y) > 6 || Sq(tx, ty, x, y) > 36 || (FirstMatchTerrain.IsPassable(s, tx, ty) && FirstMatchTerrain.Distance(s, tx, ty, x, y) < 0))) continue; // AI-198: within 6 cells of the tapped shore, same landmass (Phaser unload at)
                    if (s.units.Exists(v => v.hp > 0 && ((v.x == x && v.y == y) || ((v.order == "Move" || v.order == "Advance") && v.team == team && v.targetX == x && v.targetY == y)))) continue;
                    sites.Add((targeted ? Sq(tx, ty, x, y) : d, x, y));
                }
                sites.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
                int next = 0;
                for (int i = 0; i < s.ferry.cargo.Count && next < sites.Count;)
                {
                    if (s.ferry.ship[i] != ship.id) { i++; continue; }
                    var u = s.ferry.cargo[i]; s.ferry.cargo.RemoveAt(i); s.ferry.ship.RemoveAt(i);
                    u.x = sites[next].x; u.y = sites[next].y; u.targetX = u.x; u.targetY = u.y; u.order = "Idle"; u.work = 0; next++;
                    s.units.Add(u); any = true;
                }
                if (next > 0 && ship.order == PickupOrder) { ship.order = "Idle"; ship.queued = 0; ship.targetX = ship.x; ship.targetY = ship.y; }
            }
            if (any) return "";
            reason = loaded ? NoRoom : NoCargo; return loaded ? "No open land beside the ship. Sail next to the shore." : "That Transport carries nobody.";
        }

        // A sunk (or missing) Transport takes its cargo with it: population freed, counted lost (Phaser destroy cascades to passengers).
        public static void Sweep(MatchState s)
        {
            if (s.ferry == null || s.ferry.cargo == null || s.ferry.cargo.Count == 0) return;
            for (int i = s.ferry.cargo.Count - 1; i >= 0; i--)
            {
                var ship = FirstMatchSimulation.Find(s, s.ferry.ship[i]);
                if (ship != null && ship.hp > 0) continue;
                var u = s.ferry.cargo[i]; s.ferry.cargo.RemoveAt(i); s.ferry.ship.RemoveAt(i);
                FirstMatchHeroes.RecordFall(s, u);
                s.stats.unitsLost[u.team]++;
                if (FirstMatchSimulation.UsesMatchPopulation(s, u)) s.used[u.team] = Math.Max(0, s.used[u.team] - FirstMatchTroops.Pop(u.kind));
            }
        }
    }
}
