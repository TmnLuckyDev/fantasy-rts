using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-122 (producer part): a rally cell on an own finished producer (Phaser match.ts rally order and the trained-unit move at spawn).
    // A unit trained there gets a Move order to the cell (Phaser sets assigned + move, no auto-gather). Army Group rallies are AI-139.
    // The block is versioned and stays version 0 (empty) until the first rally is set. The computer never writes it.
    [Serializable] public sealed class RallyEntry { public int building, x, y; }

    [Serializable]
    public sealed class MatchRally
    {
        public int version;                                        // FirstMatchRally.Version = 1; 0 = unused or missing
        public List<RallyEntry> entries = new List<RallyEntry>();  // ascending building id
    }

    // AI-420: one rally cell for every military building. The HUD turns it into ordinary RallySet orders (also for a building finished later);
    // no rule reads this block. `seen`: buildings already given their rally; `own`: those the player then set on their own.
    [Serializable]
    public sealed class MatchArmyRally
    {
        public bool on;
        public int x, y;
        public List<int> seen = new List<int>(), own = new List<int>();
        [NonSerialized] HashSet<int> living;
        [NonSerialized] HashSet<int> unique;

        public void Prune(MatchState state)
        {
            seen ??= new List<int>();
            own ??= new List<int>();
            if (!on) { seen.Clear(); own.Clear(); return; }
            if (seen.Count == 0 && own.Count == 0) return;

            (living ??= new HashSet<int>()).Clear();
            AddLiving(state.units, living);
            AddLiving(state.buildings, living);
            AddLiving(state.ferry?.cargo, living);
            RemoveStale(seen);
            RemoveStale(own);
        }

        static void AddLiving(List<MatchUnit> units, HashSet<int> living)
        {
            if (units == null) return;
            foreach (var u in units)
                if (u != null && u.team == FirstMatchRaces.PlayerTeam && u.hp > 0) living.Add(u.id);
        }

        void RemoveStale(List<int> ids)
        {
            (unique ??= new HashSet<int>()).Clear();
            ids.RemoveAll(id => !living.Contains(id) || !unique.Add(id));
        }
    }

    public static class FirstMatchRally
    {
        public const int Version = 1;
        public const string NotProducer = "rally_not_producer", Blocked = "rally_blocked", Ended = FirstMatchSimulation.GroupEnded;

        static MatchUnit Producer(MatchState s, int team, int id)
        {
            var p = s.units.Find(v => v.id == id && v.hp > 0 && FirstMatchSimulation.IsHeadquarters(v)) ?? s.buildings.Find(v => v.id == id && v.hp > 0 && v.order == "Ready");
            if (p == null || p.team != team) return null;
            var role = FirstMatchRaces.RoleOf(p.kind);
            return role == Role.Headquarters || role == Role.Barracks || role == Role.Range || role == Role.Elite || role == Role.Port ? p : null; // AI-195: a Port rallies its ships on water
        }

        // The rally cell of a living producer, or false.
        public static bool TryGet(MatchState s, int buildingId, out int x, out int y)
        {
            x = y = 0; var q = s.rally; if (q == null || q.version != Version || q.entries == null) return false;
            var e = q.entries.Find(v => v.building == buildingId); if (e == null) return false;
            if (!s.units.Exists(v => v.id == buildingId && v.hp > 0) && !s.buildings.Exists(v => v.id == buildingId && v.hp > 0)) return false;
            x = e.x; y = e.y; return true;
        }

        public static string TrySet(MatchState s, int team, int buildingId, int x, int y, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = Ended; return "Match ended. Tap NEW to start another match."; }
            var p = Producer(s, team, buildingId);
            if (p == null) { reason = NotProducer; return "Select one of your finished producers."; }
            if (FirstMatchRaces.RoleOf(p.kind) == Role.Port) { if (!FirstMatchTerrain.IsWater(s, x, y)) { reason = Blocked; return FirstMatchSimulation.ShipWaterNotice; } }
            else if (!FirstMatchTerrain.IsPassable(s, x, y) && FirstMatchWorkers.ResourceAt(s, team, x, y, out _) < 0) { reason = Blocked; return "Choose a clear rally point on land."; }
            if (s.rally == null || s.rally.version != Version || s.rally.entries == null) s.rally = new MatchRally { version = Version };
            Remove(s, buildingId);
            s.rally.entries.Add(new RallyEntry { building = buildingId, x = x, y = y }); s.rally.entries.Sort((a, b) => a.building.CompareTo(b.building));
            return "";
        }

        public static string Clear(MatchState s, int team, int buildingId, out string reason)
        {
            reason = "";
            if (Producer(s, team, buildingId) == null) { reason = NotProducer; return "Select one of your finished producers."; }
            Remove(s, buildingId);
            return "";
        }

        internal static void Remove(MatchState s, int buildingId)
        {
            s.rally?.entries?.RemoveAll(e => e == null || e.building == buildingId);
        }

        public static void Restore(MatchState s)
        {
            // Older saves could keep a producer's rally after it was destroyed.
            s.rally?.entries?.RemoveAll(e => e == null || !(FirstMatchSimulation.AttackTarget(s, e.building)?.hp > 0));
        }

        // Called where a producer spawns a unit: the new unit walks to the rally cell. AI-378: with no rally set, a non-worker land unit walks to the default rally in front of the door.
        public static void Apply(MatchState s, MatchUnit producer, MatchUnit trained)
        {
            bool set = TryGet(s, producer.id, out int x, out int y);
            if (!set)
            {
                if (FirstMatchRaces.IsWorker(trained.kind) || FirstMatchScout.IsScout(trained) || FirstMatchRaces.IsShip(trained.kind) || !FirstMatchSpread.DefaultRally(s, producer, out x, out y)) return;
            }
            else
            {
                if (FirstMatchWorkers.GatherRally(s, trained, x, y)) return; // AI-369: a worker rallied on a resource gathers it
                if (!FirstMatchTerrain.IsPassable(s, x, y) && FirstMatchWorkers.ResourceAt(s, trained.team, x, y, out _) >= 0) return; // AI-369: a deposit cell cannot be walked to; a non-worker stays where it spawned (a ship's water cell still moves)
            }
            // AI-497: a player's soldier takes a cell of its own near the point; the computer's army is as it was
            if (FirstMatchTwoSeats.HumanSeat(s, trained.team) && !FirstMatchRaces.IsWorker(trained.kind) && !FirstMatchScout.IsScout(trained) && !FirstMatchRaces.IsShip(trained.kind)
                && !FirstMatchSpread.Muster(s, trained, set, ref x, ref y)) return; // AI-510: nowhere free: it stays by the door
            trained.order = "Move"; trained.targetX = x; trained.targetY = y; trained.work = 0;
        }
    }
}
