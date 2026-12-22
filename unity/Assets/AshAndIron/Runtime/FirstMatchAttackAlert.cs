using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-209: base-under-attack alert, mirroring src/server/attack-alerts.ts (6-cell regions, 8 s cooldown per region, 5 s lifetime,
    // at most 3 visible, army alerts need 3 distinct troops hit within 2 s, base > building > workers > army priority).
    // Transient presentation state: it only reads the MatchState (own hp that fell since the last tick), is never serialized
    // and never touches the pinned save hash.
    public sealed class FirstMatchAttackAlert
    {
        public const int Area = 6, Lifetime = 100, Cooldown = 160, Window = 40, MaxVisible = 3; // ticks at 20 Hz: 5 s, 8 s, 2 s
        public const string BaseText = "Base under attack!", BuildingText = "Building under attack!", WorkersText = "Workers under attack!", ArmyText = "Units under attack!", JumpLabel = "LAST ATTACK";
        public struct Entry { public int Id, X, Y, Until; public string Kind; }
        sealed class Region { public int X, Y, Tick, LastAlert = int.MinValue; public Entry? Alert; public Dictionary<int, int> Troops = new Dictionary<int, int>(); }

        readonly List<Entry> visible = new List<Entry>();
        readonly List<Region> regions = new List<Region>();
        readonly Dictionary<int, int> hp = new Dictionary<int, int>();
        MatchState owner; int lastTick = -1, nextId;
        public bool HasLast; public int LastX, LastY, LastTick;
        public IReadOnlyList<Entry> Visible => visible;

        static int Rank(string kind) => kind == "base" ? 3 : kind == "building" ? 2 : kind == "workers" ? 1 : 0;
        public static string Text(string kind) => kind == "base" ? BaseText : kind == "building" ? BuildingText : kind == "workers" ? WorkersText : ArmyText;
        public Entry? Top => visible.Count > 0 ? visible[0] : (Entry?)null;

        // AI-371: the thumb-reach button. It follows the live (5 s, 8 s per region) alerts, so it is throttled like them, and shows only
        // when the hit cell is outside the land view between the bars. Pure: the caller supplies the on-screen test.
        public const string ButtonSuffix = " TAP TO VIEW";
        public static Entry? OffScreen(IReadOnlyList<Entry> live, System.Func<int, int, bool> onScreen)
        {
            foreach (var a in live) if (!onScreen(a.X, a.Y)) return a;
            return null;
        }
        public static bool InLand(float px, float py, float screenW, float screenH, float bottomPx, float topPx) => px >= 0 && px <= screenW && py >= bottomPx && py <= screenH - topPx;
        // HQ HP in the top bar: below 75% of the maximum (integer, no rounding).
        public static bool HqLow(int hp, int max) => max > 0 && hp > 0 && hp * 4 < max * 3;

        // AI-371: the construction bar of a building under construction: own always, enemy only while visible. -1 = no bar (finished, dead, hidden).
        public static float BuildFraction(MatchUnit b, bool visible)
        {
            if (b == null || b.hp <= 0 || b.order != "Building" || !visible) return -1f;
            return System.Math.Max(.03f, System.Math.Min(1f, FirstMatchPlacement.Progress(b) / 100f));
        }

        public void Reset() { visible.Clear(); regions.Clear(); hp.Clear(); owner = null; lastTick = -1; HasLast = false; }

        // Call after each simulation step. A fresh or rewound state restarts the tracker.
        public void Observe(MatchState s)
        {
            if (!ReferenceEquals(owner, s) || s.tick < lastTick) { Reset(); owner = s; }
            if (s.tick == lastTick) return;
            lastTick = s.tick;
            visible.RemoveAll(a => a.Until <= s.tick);
            regions.RemoveAll(r => s.tick - r.Tick >= Cooldown);
            Scan(s, s.units); Scan(s, s.buildings);
        }

        void Scan(MatchState s, List<MatchUnit> list)
        {
            foreach (var u in list)
            {
                if (u.team != FirstMatchRaces.PlayerTeam) continue;
                if (hp.TryGetValue(u.id, out int before) && u.hp < before && before > 0) Hit(u, s.tick);
                hp[u.id] = u.hp;
            }
        }

        void Hit(MatchUnit target, int tick)
        {
            var race = FirstMatchRaces.Of(target.kind);
            string kind = race.Role == Role.Headquarters ? "base" : race.IsBuilding ? "building" : FirstMatchSimulation.IsWorker(target) ? "workers" : "army";
            var region = RegionAt(target.x, target.y, tick); region.Tick = tick;
            if (kind == "army")
            {
                var stale = new List<int>(); foreach (var p in region.Troops) if (tick - p.Value >= Window) stale.Add(p.Key);
                foreach (var id in stale) region.Troops.Remove(id);
                if (region.Troops.Count < 3 || region.Troops.ContainsKey(target.id)) region.Troops[target.id] = tick;
                if (region.Troops.Count < 3) return;
            }
            var previous = region.Alert;
            if (previous.HasValue && tick - region.LastAlert < Cooldown && Rank(kind) <= Rank(previous.Value.Kind)) return;
            var alert = new Entry { Id = ++nextId, Kind = kind, X = target.x, Y = target.y, Until = tick + Lifetime };
            if (previous.HasValue) visible.RemoveAll(a => a.Id == previous.Value.Id);
            visible.Add(alert);
            visible.Sort((a, b) => Rank(b.Kind) != Rank(a.Kind) ? Rank(b.Kind).CompareTo(Rank(a.Kind)) : b.Id.CompareTo(a.Id));
            if (visible.Count > MaxVisible) visible.RemoveRange(MaxVisible, visible.Count - MaxVisible);
            region.Alert = alert; region.LastAlert = tick;
            HasLast = true; LastX = alert.X; LastY = alert.Y; LastTick = tick;
        }

        Region RegionAt(int x, int y, int tick)
        {
            Region nearest = null; int range = Area * Area;
            foreach (var r in regions)
            {
                if (tick - r.Tick >= Cooldown) continue;
                int gap = (x - r.X) * (x - r.X) + (y - r.Y) * (y - r.Y);
                if (gap >= range) continue;
                nearest = r; range = gap;
            }
            if (nearest != null) return nearest;
            var made = new Region { X = x, Y = y, Tick = tick }; regions.Add(made); return made;
        }
    }
}
