using System;
using System.Diagnostics;
using AshAndIron.NavCore;

// Scripted scale scenario (shared by the determinism test and the bench). Not part of the library: a stand-in for the Quantum
// systems that use the nav core. Integer only; the only inputs are the seed and the tick count. Time is measured with Stopwatch and is never read by the rules.
sealed class ScaleSim
{
    public const int W = 128, H = 128, Groups = 20;
    public readonly BlockerLayer Layer = new BlockerLayer(W, H);
    public readonly FlowFieldCache Cache;
    readonly TargetGrid grid = new TargetGrid(W, H, 2);
    readonly bool flushEveryTick;
    readonly int perTeam;
    uint rng = 12345;
    public int Tick;
    // Units (structure of arrays, slot index = creation order; ids ascend with the slot).
    int[] id = new int[4096], x = new int[4096], y = new int[4096], team = new int[4096], hp = new int[4096], gx = new int[4096], gy = new int[4096], cd = new int[4096], tgt = new int[4096];
    bool[] alive = new bool[4096], blade = new bool[4096];
    int n, nextId = 1;
    readonly int[] occ = new int[W * H]; // slot + 1
    NavTarget[] targets = new NavTarget[4096]; int[] targetSlot = new int[4096];
    readonly int[][] blocks = new int[3][]; int blockHead;
    public ulong Checksum; public int Alive;
    // measurement
    public long RouteTicks, ScanTicks, GridTicks, BuildTicks; public int Scans, Steps, Waits, Kills;

    public ScaleSim(int perTeam, bool flushEveryTick, int cacheCapacity, NavCosts costs)
    {
        this.perTeam = perTeam; this.flushEveryTick = flushEveryTick; Cache = new FlowFieldCache(cacheCapacity, costs);
        for (int i = 0; i < W * H; i++) { int cx = i % W, cy = i / W; Layer.SetPassable(cx, cy, 0, cx > 0 && cy > 0 && cx < W - 1 && cy < H - 1); }
        for (int r = 0; r < 70; r++)
        {
            int rw = 2 + (int)(Next() % 10), rh = 2 + (int)(Next() % 10), rx = 6 + (int)(Next() % (uint)(W - 12 - rw)), ry = 2 + (int)(Next() % (uint)(H - 4 - rh));
            for (int yy = ry; yy < ry + rh; yy++) for (int xx = rx; xx < rx + rw; xx++) if (xx < 14 || xx > W - 15) continue; else Layer.SetPassable(xx, yy, 0, false);
        }
        for (int i = 0; i < perTeam; i++) { Spawn(0); Spawn(1); }
        NewPhase();
    }

    uint Next() { rng = unchecked(rng * 1664525u + 1013904223u); return rng >> 8; }

    void Spawn(int t)
    {
        for (int tries = 0; tries < 400; tries++)
        {
            int sx = t == 0 ? 1 + (int)(Next() % 12) : W - 13 + (int)(Next() % 12), sy = 1 + (int)(Next() % (uint)(H - 2));
            if (occ[sy * W + sx] != 0 || !Layer.Passable(sx, sy, 0)) continue;
            if (n == id.Length) Grow();
            int s = n++; id[s] = nextId++; x[s] = sx; y[s] = sy; team[s] = t; hp[s] = 96; alive[s] = true; blade[s] = id[s] % 5 >= 2; tgt[s] = -1; gx[s] = sx; gy[s] = sy;
            occ[sy * W + sx] = s + 1; return;
        }
    }

    void Grow()
    {
        int m = id.Length * 2;
        Array.Resize(ref id, m); Array.Resize(ref x, m); Array.Resize(ref y, m); Array.Resize(ref team, m); Array.Resize(ref hp, m); Array.Resize(ref gx, m); Array.Resize(ref gy, m);
        Array.Resize(ref cd, m); Array.Resize(ref tgt, m); Array.Resize(ref alive, m); Array.Resize(ref blade, m); Array.Resize(ref targets, m); Array.Resize(ref targetSlot, m);
    }

    int[] goalX = new int[Groups * 2], goalY = new int[Groups * 2];
    void NewPhase()
    {
        for (int t = 0; t < 2; t++)
            for (int g = 0; g < Groups; g++)
            {
                for (int tries = 0; tries < 200; tries++)
                {
                    bool far = Next() % 10 < 8; int half = (W - 2) / 2;
                    int px = (t == 0) == far ? W / 2 + (int)(Next() % (uint)(half - 1)) : 1 + (int)(Next() % (uint)half), py = 1 + (int)(Next() % (uint)(H - 2));
                    if (!Layer.Passable(px, py, 0)) continue;
                    goalX[t * Groups + g] = px; goalY[t * Groups + g] = py; break;
                }
            }
    }

    struct Occupied : ICellFilter { public int[] occ; public int w; public bool Blocked(int cx, int cy) => occ[cy * w + cx] != 0; }
    struct Visible : ITargetFilter { public bool Accept(in NavTarget t) => true; }

    public void Step()
    {
        Tick++;
        if (flushEveryTick) Cache.Flush();
        if (Tick % 100 == 0) NewPhase();
        if (Tick % 150 == 0) MoveBlocks();
        if (Tick % 200 == 0) { int a0 = 0, a1 = 0; for (int s = 0; s < n; s++) if (alive[s]) { if (team[s] == 0) a0++; else a1++; } for (; a0 < perTeam; a0++) Spawn(0); for (; a1 < perTeam; a1++) Spawn(1); }
        long t0 = Stopwatch.GetTimestamp();
        int count = 0;
        for (int s = 0; s < n; s++) if (alive[s]) { targets[count] = new NavTarget { Id = id[s], X = x[s], Y = y[s], Team = team[s], Radius = blade[s] ? 9 : 8 }; targetSlot[count] = s; count++; }
        grid.Rebuild(targets, count);
        long t1 = Stopwatch.GetTimestamp(); GridTicks += t1 - t0;
        // Scan: blades that have no live target within 10 cells look for the nearest enemy within 8 cells (sticky target otherwise).
        for (int s = 0; s < n; s++)
        {
            if (!alive[s] || !blade[s]) continue;
            int t = tgt[s];
            if (t >= 0 && alive[t]) { long dx = x[t] - x[s], dy = y[t] - y[s]; if (dx * dx + dy * dy <= 100) continue; }
            tgt[s] = -1; Scans++;
            if (grid.FindBest(x[s], y[s], team[s], default(Visible), 64, out int idx)) tgt[s] = targetSlot[idx];
        }
        long t2 = Stopwatch.GetTimestamp(); ScanTicks += t2 - t1;
        // Route and strike, in slot (= id) order. One step per unit every 3 ticks; a blocked step waits.
        var filter = new Occupied { occ = occ, w = W };
        for (int s = 0; s < n; s++)
        {
            if (!alive[s]) continue;
            if (cd[s] > 0) cd[s]--;
            int t = tgt[s];
            if (t >= 0 && alive[t])
            {
                int dx = x[t] - x[s], dy = y[t] - y[s];
                if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
                {
                    if (cd[s] == 0) { cd[s] = 12; hp[t] -= 8; if (hp[t] <= 0) { alive[t] = false; occ[y[t] * W + x[t]] = 0; Kills++; } }
                    continue;
                }
                if (((Tick + s) % 3) != 0) continue;
                // Close: direct step toward the target (no field), otherwise follow the group field.
                if (dx * dx + dy * dy <= 36) { TryMove(s, x[s] + Math.Sign(dx), y[s] + Math.Sign(dy)); continue; }
            }
            int g = team[s] * Groups + (id[s] * 7) % Groups;
            int goalXs = goalX[g], goalYs = goalY[g];
            if (((Tick + s) % 3) != 0 || (x[s] == goalXs && y[s] == goalYs)) continue;
            long a = Stopwatch.GetTimestamp(); int before = Cache.Builds;
            var field = Cache.Get(Layer, goalXs, goalYs, 0);
            if (Cache.Builds != before) BuildTicks += Stopwatch.GetTimestamp() - a;
            field.NextStep(Layer, x[s], y[s], filter, out int nx, out int ny);
            if (nx == x[s] && ny == y[s]) { Waits++; continue; }
            Steps++; TryMove(s, nx, ny);
        }
        RouteTicks += Stopwatch.GetTimestamp() - t2;
        ulong h = 1469598103934665603UL; int alv = 0;
        unchecked
        {
            for (int s = 0; s < n; s++) if (alive[s]) { alv++; h = (h ^ (ulong)id[s]) * 1099511628211UL; h = (h ^ (ulong)(x[s] * 131 + y[s])) * 1099511628211UL; h = (h ^ (ulong)hp[s]) * 1099511628211UL; }
            Checksum = (Checksum ^ h) * 1099511628211UL;
        }
        Alive = alv;
    }

    void TryMove(int s, int nx, int ny)
    {
        if (!Layer.Passable(nx, ny, 0) || occ[ny * W + nx] != 0) return;
        occ[y[s] * W + x[s]] = 0; x[s] = nx; y[s] = ny; occ[ny * W + nx] = s + 1;
    }

    // A 4x4 building appears every 150 ticks on an empty spot and the one placed three times ago is removed: the layer content (and NavHash) changes.
    void MoveBlocks()
    {
        var old = blocks[blockHead % 3];
        if (old != null) for (int yy = 0; yy < 4; yy++) for (int xx = 0; xx < 4; xx++) Layer.SetPassable(old[0] + xx, old[1] + yy, 0, true);
        for (int tries = 0; tries < 100; tries++)
        {
            int bx = 16 + (int)(Next() % (uint)(W - 36)), by = 2 + (int)(Next() % (uint)(H - 8)); bool free = true;
            for (int yy = 0; yy < 4 && free; yy++) for (int xx = 0; xx < 4; xx++) if (!Layer.Passable(bx + xx, by + yy, 0) || occ[(by + yy) * W + bx + xx] != 0) { free = false; break; }
            if (!free) continue;
            for (int yy = 0; yy < 4; yy++) for (int xx = 0; xx < 4; xx++) Layer.SetPassable(bx + xx, by + yy, 0, false);
            blocks[blockHead % 3] = new[] { bx, by }; blockHead++; return;
        }
        blocks[blockHead % 3] = null; blockHead++;
    }
}
