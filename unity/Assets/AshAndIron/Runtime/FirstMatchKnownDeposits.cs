using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-446 (user decision 2026-12-24): a gold mine or quarry is unknown until this seat has explored its cell; its own start mine and
    // quarry it knows from the first frame. Pure and presentation-only: the maps, the land, the taps and the orders the HUD sends ask here.
    // The local seat is team 0 of the state, offline and in a session's shadow; its corner of the map is SeatOf.
    public static class FirstMatchKnownDeposits
    {
        public const string Unexplored = "Explore there first.", NoGold = "No known gold mine. Explore to find one.", NoStone = "No known quarry. Explore to find one.",
            NoWood = "No known forest. Explore to find one.";
        public static string NoneKnown(int resource) => resource == 0 ? NoGold : resource == 1 ? NoWood : NoStone;

        public static bool Explored(MatchState s, int x, int y) => FirstMatchTerrain.Fog(s, x, y) > 0;

        // The map corner of the local seat: 0, except for the second player of a room (noted when the room is adopted; never saved).
        static readonly ConditionalWeakTable<MatchState, object> seats = new ConditionalWeakTable<MatchState, object>();
        public static void SetSeat(MatchState s, int seat) { seats.Remove(s); seats.Add(s, seat); }
        public static int SeatOf(MatchState s) => seats.TryGetValue(s, out var seat) ? (int)seat : FirstMatchRaces.PlayerTeam;

        public static bool Known(MatchState s, int x, int y) => FirstMatchWorkers.Knows(s, FirstMatchRaces.PlayerTeam, SeatOf(s), x, y);

        // The cells of the own start mine and quarry: drawn on the land although they may be unexplored.
        public static List<Vector2Int> StartSites(MatchState s)
        {
            var sites = new List<Vector2Int>(2);
            if (NoStart(s)) return sites;
            foreach (int r in new[] { 0, 2 }) if (FirstMatchWorkers.StartDeposit(s, SeatOf(s), r, out int x, out int y)) sites.Add(new Vector2Int(x, y));
            return sites;
        }

        // AI-525: in a mission without an own headquarters there is no start mine or quarry to know.
        static bool NoStart(MatchState s) => FirstMatchMissions.Is(s) && !s.units.Exists(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));

        // 0 gold or 2 stone for a mine or quarry cell, else -1 (the sites a seat can know unexplored). First Land has its four fixed cells.
        public static int SiteAt(MatchState s, int x, int y)
        {
            if (FirstMatchTerrain.Of(s) == null) return (x == 2 || x == 33) && y == 9 ? 0 : (x == 9 || x == 26) && y == 18 ? 2 : -1;
            int r = FirstMatchDeposits.TileResource(s, x, y); return r == 0 || r == 2 ? r : -1;
        }

        // AI-078 (user decision 2026-12-25): a forest is unknown until explored, like any other deposit.
        public static bool Forest(MatchState s, int x, int y) =>
            FirstMatchTerrain.Of(s) == null ? (x == 2 || x == 33) && y == 17 : FirstMatchDeposits.TileResource(s, x, y) == 1;

        public static bool Hidden(MatchState s, int x, int y) => (SiteAt(s, x, y) >= 0 || Forest(s, x, y)) && !Known(s, x, y);

        // Unexplored ground that a walk order would be refused on (a forest, rock, water, a hidden mine or quarry): it must answer
        // like open ground. The known start mine and quarry are drawn, so they keep their own answer.
        public static bool Blank(MatchState s, int x, int y) =>
            x >= 0 && y >= 0 && x < FirstMatchTerrain.Width(s) && y < FirstMatchTerrain.Height(s) &&
            (Hidden(s, x, y) || !Explored(s, x, y) && !FirstMatchTerrain.IsPassable(s, x, y) && !(SiteAt(s, x, y) >= 0 && Known(s, x, y)));

        // What both minimaps draw.
        public static List<MapDeposit> MapMarks(MatchState s)
        {
            var marks = new List<MapDeposit>(); var t = FirstMatchTerrain.Of(s);
            void Add(ResourceKind r, int x, int y) { if (NoStart(s) ? Explored(s, x, y) : Known(s, x, y)) marks.Add(new MapDeposit(r, x, y)); }
            if (t == null)
            {   // the fixed props of AshAndIronPresentation
                Add(ResourceKind.Gold, 2, 9); Add(ResourceKind.Gold, 33, 9); Add(ResourceKind.Stone, 9, 18); Add(ResourceKind.Stone, 26, 18);
            }
            else for (int i = 0; i < t.Map.DepositCount; i++) { var d = t.Map.DepositAt(i); if (d.Resource != ResourceKind.Wood) Add(d.Resource, d.X, d.Y); }
            return marks;
        }

        // A walk tapped onto unexplored blocked ground must answer like one onto open ground, but the rules refuse the cell itself:
        // the order goes to the nearest open cell (one the first unit reaches, if any). The marker stays on the tapped spot.
        public static void Walk(MatchState s, IReadOnlyList<int> ids, ref int x, ref int y)
        {
            if (!Blank(s, x, y)) return;
            var first = ids.Count > 0 ? FirstMatchSimulation.Find(s, ids[0]) : null;
            if (first != null && FirstMatchRaces.IsShip(first.kind)) return; // ships sail on water only
            int best = int.MaxValue, bx = x, by = y, reach = Mathf.Max(FirstMatchTerrain.Width(s), FirstMatchTerrain.Height(s));
            for (int ring = 1; ring <= reach && best > (ring - 1) * (ring - 1); ring++) // rings until no nearer cell can follow
            for (int dy = -ring; dy <= ring; dy++)
            for (int dx = -ring; dx <= ring; dx++)
            {
                int cx = x + dx, cy = y + dy;
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring || !FirstMatchTerrain.IsPassable(s, cx, cy)) continue;
                int d = dx * dx + dy * dy;
                if (d < best && (first == null || FirstMatchTerrain.Distance(s, first.x, first.y, cx, cy) >= 0)) { best = d; bx = cx; by = cy; }
            }
            x = bx; y = by;
        }

        // The Hall's rally makes a trained worker gather a deposit at or beside the cell, known or not. So it is taken only for a deposit
        // the seat knows, or where the cell and all around it are explored; the answer never depends on what lies in the unexplored.
        public static bool WorkerRallyRefused(MatchState s, int x, int y)
        {
            int r = FirstMatchWorkers.ResourceAt(s, SeatOf(s), x, y, out int target);
            if (r >= 0)
            {
                int gx = x, gy = y; if (target > 0) FirstMatchDeposits.Decode(target, out gx, out gy);
                if (Known(s, gx, gy)) return false;
            }
            int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
            for (int cy = Mathf.Max(0, y - 1); cy <= Mathf.Min(h - 1, y + 1); cy++)
            for (int cx = Mathf.Max(0, x - 1); cx <= Mathf.Min(w - 1, x + 1); cx++)
                if (!Explored(s, cx, cy)) return true;
            return false;
        }

        // Would the rules send an empty-handed worker of this resource, told only the resource, to a deposit the seat has not explored?
        // `u` ranks it against a worker limit.
        public static bool Blind(MatchState s, int resource, MatchUnit u = null)
        {
            if (resource < 0 || resource > 2) return false;
            int seat = SeatOf(s);
            FirstMatchSimulation.DepositFor(s, seat, resource, out int x, out int y);
            var t = FirstMatchTerrain.Of(s); var cells = t?.DepositCells(seat, resource);
            if (!FirstMatchDeposits.Limited(s, resource) || cells == null || cells.Length == 0)
                return !Known(s, x, y) && !FirstMatchDeposits.Exhausted(s, resource, x, y);
            // FirstMatchDeposits.Choose: the first deposit with stock left, explored or not, then only explored ones with a free slot
            int limit = FirstMatchDeposits.Limit(s, resource), first = -1;
            foreach (int c in cells)
            {
                int cx = c % t.Width, cy = c / t.Width;
                if (FirstMatchDeposits.Exhausted(s, resource, cx, cy)) continue;
                bool free = limit == 0 || u == null || FirstMatchDeposits.Rank(s, u, cx, cy) < limit;
                if (first < 0)
                {
                    first = c;
                    if (Known(s, cx, cy)) return false;
                    if (limit == 0 || free) return true;
                }
                else if (Known(s, cx, cy) && free) return false;
            }
            return first >= 0;
        }

        // The own gatherers the rules are about to send into the unexplored (a worked-out mine, SPLIT on a map whose start mine is
        // still unexplored); the HUD stops them with an ordinary Stop order.
        public static List<int> Strays(MatchState s)
        {
            var strays = new List<int>();
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || u.team != FirstMatchRaces.PlayerTeam || u.order != "Gather" || u.cargo != 0) continue;
                if (FirstMatchDeposits.Tapped(s, u, out _, out _)) continue;
                if (Blind(s, u.resource, u)) strays.Add(u.id);
            }
            return strays;
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        readonly HashSet<int> strayStopped = new HashSet<int>();

        void StopStrayGatherers()
        {
            if (state == null || state.outcome.Length > 0) return;
            var strays = FirstMatchKnownDeposits.Strays(state);
            strayStopped.RemoveWhere(id => !strays.Contains(id)); // a session takes a few ticks to apply the Stop; send it once
            foreach (var id in strays)
            {
                if (!strayStopped.Add(id)) continue;
                var u = Find(id);
                toast.Show(FirstMatchKnownDeposits.NoneKnown(u.resource), Time.unscaledTime);
                Debug.Log("AI446_STOP unit=" + id + " tick=" + state.tick);
                Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { id }, u.x, u.y, 0, "Stop"), (text, reason) => { });
            }
        }
    }
}
