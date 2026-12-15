using System;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-118 (Phaser settings.sources[r].stock / .workers, match.ts:1395-1434): finite deposits and active-worker limits.
    // Optional, versioned save block (the AI-091 pattern): `keys` are deposit cells as y * 1024 + x, `taken[i]` is the stock
    // already loaded into cargo from keys[i] (Phaser `extracted`, counted at pickup). A save without the block loads as version 0
    // and Ensure makes it empty: every deposit is untouched, which is what pre-AI-118 saves played under. Nothing is written for
    // unlimited stock. settings.stock[r] is the stock of EACH deposit of resource r (0 = unlimited); settings.workers[r] is how
    // many workers may harvest one deposit at a time (0 = unlimited). With both 0 for a resource none of this code runs.
    [Serializable]
    public sealed class MatchDeposits { public int version; public int[] keys = new int[0]; public int[] taken = new int[0]; }

    public static class FirstMatchDeposits
    {
        public const int Version = 1, Stride = 1024;

        public static MatchDeposits Ensure(MatchState s)
        {
            var d = s.deposits;
            if (d == null || d.version < Version) return s.deposits = new MatchDeposits { version = Version };
            if (d.keys == null || d.taken == null) { d.keys = new int[0]; d.taken = new int[0]; }
            else if (d.keys.Length != d.taken.Length) { int n = Math.Min(d.keys.Length, d.taken.Length); Array.Resize(ref d.keys, n); Array.Resize(ref d.taken, n); }
            return d;
        }

        public static int Stock(MatchState s, int resource) => Setting(s, resource, false);
        public static int Limit(MatchState s, int resource) => Setting(s, resource, true);
        public static bool Limited(MatchState s, int resource) => Stock(s, resource) > 0 || Limit(s, resource) > 0;

        static int Setting(MatchState s, int resource, bool workers)
        {
            var m = s?.settings; if (m == null || m.version < FirstMatchSettings.Version || resource < 0 || resource > 2) return 0;
            var a = workers ? m.workers : m.stock;
            return a == null || a.Length != 3 ? 0 : Math.Max(0, a[resource]);
        }

        public static int Key(int x, int y) => y * Stride + x;

        // Tapped-deposit order (maps only; a worker keeps it in its otherwise unused `cooldown` while it gathers, so MatchState gains no field): the order target is Key + 1 of a Mine, Forest or Quarry cell of that resource; 0 means the seat deposit.
        public static void Decode(int target, out int x, out int y) { x = (target - 1) % Stride; y = (target - 1) / Stride; }
        public static int TileResource(MatchState s, int x, int y)
        {
            var t = FirstMatchTerrain.Of(s); if (t == null || !t.Map.InBounds(x, y)) return -1;
            var tile = t.Map.TileAt(x, y);
            return tile == MapTile.Mine ? 0 : tile == MapTile.Forest ? 1 : tile == MapTile.Quarry ? 2 : -1;
        }
        public static bool Valid(MatchState s, int resource, int target)
        { if (target <= 0) return false; Decode(target, out int x, out int y); return TileResource(s, x, y) == resource; }
        // The worker's tapped deposit while it is valid and not exhausted.
        public static bool Tapped(MatchState s, MatchUnit u, out int gx, out int gy)
        {
            gx = gy = 0; if (u.cooldown <= 0 || !Valid(s, u.resource, u.cooldown)) return false;
            Decode(u.cooldown, out gx, out gy); return !Exhausted(s, u.resource, gx, gy);
        }

        static int Index(MatchState s, int key)
        {
            var d = s.deposits; if (d == null || d.keys == null || d.taken == null) return -1;
            int n = Math.Min(d.keys.Length, d.taken.Length);
            for (int i = 0; i < n; i++) if (d.keys[i] == key) return i;
            return -1;
        }

        public static int Taken(MatchState s, int x, int y) { int i = Index(s, Key(x, y)); return i < 0 ? 0 : s.deposits.taken[i]; }

        // Stock left in a deposit, or -1 when its resource has unlimited stock. Read-only; no visibility filter (see Inspect).
        public static int Remaining(MatchState s, int resource, int x, int y)
        { int stock = Stock(s, resource); return stock == 0 ? -1 : Math.Max(0, stock - Taken(s, x, y)); }

        // AI-113 hook: the stock left, only for a cell the seat-0 fog shows now (2). False for anything unseen or unlimited.
        public static bool Inspect(MatchState s, int resource, int x, int y, out int remaining)
        { remaining = Remaining(s, resource, x, y); return remaining >= 0 && FirstMatchTerrain.Fog(s, x, y) == 2; }

        public static bool Exhausted(MatchState s, int resource, int x, int y) => Stock(s, resource) > 0 && Remaining(s, resource, x, y) == 0;

        // Loads up to `want` from the deposit: returns the exact amount (the final partial load is whatever is left) and records it.
        public static int Take(MatchState s, int resource, int x, int y, int want)
        {
            int stock = Stock(s, resource); if (stock == 0) return want;
            var d = Ensure(s); int key = Key(x, y), i = Index(s, key);
            int amount = Math.Max(0, Math.Min(want, stock - (i < 0 ? 0 : d.taken[i])));
            if (amount == 0) return 0;
            if (i < 0) { i = d.keys.Length; Array.Resize(ref d.keys, i + 1); Array.Resize(ref d.taken, i + 1); d.keys[i] = key; }
            d.taken[i] += amount; return amount;
        }

        // The seat's candidate deposits for a resource, nearest first (cells as x,y pairs).
        static void Candidates(MatchState s, int team, int resource, out int[] xs, out int[] ys)
        {
            var terrain = FirstMatchTerrain.Of(s);
            var cells = terrain?.DepositCells(team, resource);
            if (cells != null && cells.Length > 0)
            {
                xs = new int[cells.Length]; ys = new int[cells.Length];
                for (int i = 0; i < cells.Length; i++) { xs[i] = cells[i] % terrain.Width; ys[i] = cells[i] / terrain.Width; }
                return;
            }
            FirstMatchSimulation.DepositFor(s, team, resource, out int gx, out int gy); xs = new[] { gx }; ys = new[] { gy };
        }

        static bool Adjacent(MatchUnit u, int x, int y) => Math.Abs(u.x - x) <= 1 && Math.Abs(u.y - y) <= 1;

        // Workers ahead of `u` at a deposit: harvesting ones (work > 0) first, then waiting ones beside it by lower id.
        // Derived from saved fields only, so a restored save ranks exactly as the uninterrupted run.
        public static int Rank(MatchState s, MatchUnit u, int x, int y)
        {
            int rank = 0;
            foreach (var w in s.units)
            {
                if (w == u || w.hp <= 0 || w.order != "Gather" || w.resource != u.resource || w.cargo != 0 || !Adjacent(w, x, y)) continue;
                if (w.work > 0 || (u.work == 0 && w.id < u.id)) rank++;
            }
            return rank;
        }

        // The deposit a worker with an empty cargo works: the nearest unexhausted one with a free slot (an alternative must be
        // explored by seat 0), else the nearest unexhausted one (wait for a slot). False when every deposit is exhausted.
        public static bool Choose(MatchState s, MatchUnit u, out int gx, out int gy)
        {
            Candidates(s, u.team, u.resource, out var xs, out var ys);
            int limit = Limit(s, u.resource), first = -1; gx = gy = 0;
            for (int i = 0; i < xs.Length; i++)
            {
                if (Exhausted(s, u.resource, xs[i], ys[i])) continue;
                if (first < 0) first = i;
                else if (FirstMatchTwoSeats.HumanSeat(s, u.team) && FirstMatchTerrain.Fog(s, u.team, xs[i], ys[i]) == 0) continue;
                if (limit == 0 || Rank(s, u, xs[i], ys[i]) < limit) { gx = xs[i]; gy = ys[i]; return true; }
            }
            if (first < 0) return false;
            gx = xs[first]; gy = ys[first]; return true;
        }
    }
}
