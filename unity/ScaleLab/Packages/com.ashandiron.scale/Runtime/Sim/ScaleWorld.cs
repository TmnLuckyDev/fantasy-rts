using System;
using Unity.Collections;

namespace AshAndIron.Scale.Sim
{
    /// <summary>Unit stats borrowed from Phaser src/shared/units.ts (human blade and ranged; TILE 32 px = 1 cell = 1000 milli; px/s / 32 / 20 = milli per tick).
    /// Acquire radius = max(180 px, reach + 30 px) as in Phaser (ai-154 3). Damage = max(1, damage - armour).</summary>
    public struct ScaleUnitStats
    {
        public int Hp, Damage, Armor, Range, Speed, Cooldown, Radius, Acquire, HitFrame;
        public int Reach => Range + 2 * Radius;
    }

    /// <summary>Deterministic integer SoA simulation at 20 Hz (ai-150 2.6). No floats, no managed allocation per tick, no MonoBehaviour.
    /// Positions in milli-cells. Columns are dense (swap-remove); stable IDs are never reused within a match.</summary>
    public sealed class ScaleWorld : IDisposable
    {
        public const int StableCapacity = 1 << 16;
        public const int BattalionCapacity = 64;
        public const int MaxBattalionSize = 50;
        public const int OrderHold = 0, OrderMove = 1, OrderAttackMove = 2, OrderRetreat = 3;
        public const int StateIdle = 0, StateMoving = 1, StateEngaged = 2, StateRetreating = 3, StateRegrouping = 4;
        public const int FormLine = 0, FormCompact = 1, FormSpread = 2;
        public const int FlagRescan = 1, FlagSlot = 2, FlagReleased = 4;
        public const int ClipIdle = 0, ClipRun = 1, ClipAttack = 2;
        public const int EngageTicks = 40, RespawnTicks = 40, StuckTicks = 40;

        public static readonly ScaleUnitStats[] Stats =
        {
            new() { Hp = 96, Damage = 15, Armor = 3, Range = 750, Speed = 120, Cooldown = 12, Radius = 281, Acquire = 5625, HitFrame = 6 },   // blade (melee)
            new() { Hp = 66, Damage = 13, Armor = 1, Range = 3969, Speed = 114, Cooldown = 17, Radius = 281, Acquire = 5625, HitFrame = 6 },  // ranged
        };
        static readonly int[] FormGap = { 937, 687, 1343 };     // 30 / 22 / 43 px (Phaser formation gaps)
        static readonly int[] FormWidth = { 150, 80, 150 };     // column factor x100 (1.5, 0.8, 1.5)

        public readonly ScaleMap Map;
        public readonly ScaleSpatialHash Hash;
        public readonly ScaleFlowFields Fields;
        public readonly ScaleEventLog Log = new();
        public readonly int Capacity;
        public int Count, Tick, Seed;
        /// <summary>Large-battle ruleset flag, fixed at match start (AI-150a). The lab always runs with it on, at every size.</summary>
        public bool LargeBattle { get; private set; } = true;
        public bool Sustain = true;
        /// <summary>Target scan interval for standard soldiers in large-battle mode: scan when (tick + stableId) % ScanInterval == 0 (AI-154 5.1, AI-150a).</summary>
        public int ScanInterval = 4;
        public int SeparationCap = 24, ScanCap = 48;

        public NativeArray<int> PosX, PosY, PrevX, PrevY, HeadX, HeadY, Hp, Team, Kind, Bat, Slot, Target, Cooldown, StrikeTick, Flags, StableId,
            EventTarget, EventDamage, EngagedUntil, Clip, ClipStart, Stuck;
        public NativeArray<int> StableToIndex;
        readonly NativeArray<int>[] columns;
        public int NextStable;

        // Battalions.
        public int BatCount;
        public readonly int[] BTeam = new int[BattalionCapacity], BOrder = new int[BattalionCapacity], BGoalX = new int[BattalionCapacity], BGoalY = new int[BattalionCapacity],
            BField = new int[BattalionCapacity], BPrevField = new int[BattalionCapacity], BFieldGoal = new int[BattalionCapacity], BForm = new int[BattalionCapacity],
            BFaceX = new int[BattalionCapacity], BFaceY = new int[BattalionCapacity], BState = new int[BattalionCapacity], BCount = new int[BattalionCapacity],
            BSize = new int[BattalionCapacity], BAnchorX = new int[BattalionCapacity], BAnchorY = new int[BattalionCapacity], BCohesion = new int[BattalionCapacity],
            BSlotMode = new int[BattalionCapacity], BUseHome = new int[BattalionCapacity], BEngaged = new int[BattalionCapacity], BEngagedUntil = new int[BattalionCapacity],
            BRadius = new int[BattalionCapacity], BRegroupLogged = new int[BattalionCapacity], BOrderTick = new int[BattalionCapacity];
        public readonly int[] SlotHomeX = new int[BattalionCapacity * MaxBattalionSize], SlotHomeY = new int[BattalionCapacity * MaxBattalionSize], SlotKind = new int[BattalionCapacity * MaxBattalionSize];
        readonly long[] sumX = new long[BattalionCapacity], sumY = new long[BattalionCapacity];
        readonly int[] engagedMembers = new int[BattalionCapacity], cohesive = new int[BattalionCapacity];
        readonly bool[] fieldInUse = new bool[ScaleFlowFields.Slots];

        // Pending orders (applied at the start of the next tick, in battalion order).
        const int OrderCapacity = 256;
        readonly int[] poBat = new int[OrderCapacity], poKind = new int[OrderCapacity], poX = new int[OrderCapacity], poY = new int[OrderCapacity], poForm = new int[OrderCapacity];
        int poCount;

        // Respawn ring (sustain respawn, lab-only rule).
        const int RespawnCapacity = 2048;
        readonly int[] rTick = new int[RespawnCapacity], rBat = new int[RespawnCapacity], rSlot = new int[RespawnCapacity];
        int rHead, rCount;

        // Deaths this tick (for the renderer's corpses and FX). Cleared at the start of each tick.
        public const int DeathCapacity = 1024;
        public readonly int[] DeathX = new int[DeathCapacity], DeathY = new int[DeathCapacity], DeathHX = new int[DeathCapacity], DeathHY = new int[DeathCapacity],
            DeathKind = new int[DeathCapacity], DeathTeam = new int[DeathCapacity];
        public int DeathCount;
        readonly int[] deadSids = new int[DeathCapacity];

        // Strikes this tick (presentation FX only; never part of the hash).
        public readonly int[] StrikeAttacker = new int[2048], StrikeTarget = new int[2048];
        public int StrikeCount;

        public int Engaged, Deaths, Respawns, Strikes, Spawned;
        public uint LastHash;

        public ScaleWorld(ScaleMap map, int capacity)
        {
            Map = map; Capacity = capacity;
            Hash = new ScaleSpatialHash(map.Width, map.Height, capacity);
            Fields = new ScaleFlowFields(map, Log);
            NativeArray<int> C() => new(capacity, Allocator.Persistent);
            PosX = C(); PosY = C(); PrevX = C(); PrevY = C(); HeadX = C(); HeadY = C(); Hp = C(); Team = C(); Kind = C(); Bat = C(); Slot = C(); Target = C();
            Cooldown = C(); StrikeTick = C(); Flags = C(); StableId = C(); EventTarget = C(); EventDamage = C(); EngagedUntil = C(); Clip = C(); ClipStart = C(); Stuck = C();
            columns = new[] { PosX, PosY, PrevX, PrevY, HeadX, HeadY, Hp, Team, Kind, Bat, Slot, Target, Cooldown, StrikeTick, Flags, StableId, EventTarget, EventDamage, EngagedUntil, Clip, ClipStart, Stuck };
            StableToIndex = new NativeArray<int>(StableCapacity, Allocator.Persistent);
        }

        // ---------------------------------------------------------------- setup

        /// <summary>Fixed start: N units in total (N/2 per side) in battalions of 25 (16 at L64), 60 % melee in front, in the two deployment zones.</summary>
        public void InitEmpty(int seed, bool largeBattle = true)
        {
            Seed = seed; Tick = 0; Count = 0; NextStable = 0; BatCount = 0; poCount = 0; rHead = 0; rCount = 0; DeathCount = 0; StrikeCount = 0;
            Engaged = 0; Deaths = 0; Respawns = 0; Strikes = 0; Spawned = 0; LastHash = 0; Hash.CapHits = 0;
            LargeBattle = largeBattle;
            for (var i = 0; i < StableCapacity; i++) StableToIndex[i] = -1;
            Map.ResetBlockers();
            Log.Clear(); Fields.Reset();
        }

        /// <summary>Fixture helper: an empty battalion holding at its home slots.</summary>
        public int AddBattalion(int team, int size)
        {
            var b = BatCount++;
            BTeam[b] = team; BOrder[b] = OrderHold; BForm[b] = FormLine; BState[b] = StateIdle; BUseHome[b] = 1;
            BField[b] = -1; BPrevField[b] = -1; BFieldGoal[b] = -1; BSlotMode[b] = 0; BSize[b] = size; BCount[b] = 0;
            BFaceX[b] = 0; BFaceY[b] = team == 0 ? 1000 : -1000; BRadius[b] = FormationRadius(b);
            return b;
        }

        /// <summary>Fixture helper: spawn one unit at a position (milli) as slot <paramref name="slot"/> of battalion <paramref name="b"/>. Returns its stable ID.</summary>
        public int SpawnAt(int b, int slot, int kind, int x, int y)
        {
            var si = b * MaxBattalionSize + slot;
            SlotHomeX[si] = x; SlotHomeY[si] = y; SlotKind[si] = kind;
            Spawn(b, slot);
            return NextStable - 1;
        }

        public void Init(int size, int seed, bool largeBattle = true)
        {
            InitEmpty(seed, largeBattle);
            var perSide = size / 2;
            var batSize = size == 64 ? 16 : 25;
            for (var team = 0; team < 2; team++)
            {
                var zone = team == 0 ? Map.NorthZone : Map.SouthZone;
                var bats = (perSide + batSize - 1) / batSize;
                var gc = Math.Min(5, bats); var gr = (bats + gc - 1) / gc;
                var bw = zone.Width * 1000 / gc; var bd = zone.Height * 1000 / gr;
                var placed = 0;
                for (var bi = 0; bi < bats; bi++)
                {
                    var n = Math.Min(batSize, perSide - placed);
                    var b = BatCount++;
                    var melee = (n * 6 + 5) / 10;
                    var cols = 1; while ((long)cols * cols * bd < (long)n * bw) cols++;
                    var rows = (n + cols - 1) / cols;
                    var x0 = zone.X0 * 1000 + (bi % gc) * bw; var y0 = zone.Y0 * 1000 + (bi / gc) * bd;
                    BTeam[b] = team; BOrder[b] = OrderHold; BForm[b] = FormLine; BState[b] = StateIdle; BUseHome[b] = 1;
                    BField[b] = -1; BPrevField[b] = -1; BFieldGoal[b] = -1; BSlotMode[b] = 0; BSize[b] = n; BCount[b] = 0;
                    BFaceX[b] = 0; BFaceY[b] = team == 0 ? 1000 : -1000;
                    BGoalX[b] = x0 + bw / 2; BGoalY[b] = y0 + bd / 2; BRadius[b] = FormationRadius(b);
                    for (var k = 0; k < n; k++)
                    {
                        var row = k / cols; var col = k % cols;
                        var depthRow = team == 0 ? rows - 1 - row : row;
                        var h = Mix((uint)seed, (uint)(team * 4096 + b * 64 + k));
                        var jx = (int)(h % 201) - 100; var jy = (int)((h >> 8) % 201) - 100;
                        var si = b * MaxBattalionSize + k;
                        SlotHomeX[si] = x0 + (2 * col + 1) * bw / (2 * cols) + jx;
                        SlotHomeY[si] = y0 + (2 * depthRow + 1) * bd / (2 * rows) + jy;
                        SlotKind[si] = k < melee ? 0 : 1;
                        Spawn(b, k);
                    }
                    placed += n;
                }
            }
        }

        void Spawn(int b, int slot)
        {
            if (Count >= Capacity || NextStable >= StableCapacity) return;
            var i = Count++;
            var sid = NextStable++;
            var si = b * MaxBattalionSize + slot;
            var kind = SlotKind[si];
            PosX[i] = SlotHomeX[si]; PosY[i] = SlotHomeY[si];
            PrevX[i] = PosX[i]; PrevY[i] = PosY[i];   // spawn: prev = curr, nothing slides in
            HeadX[i] = BFaceX[b]; HeadY[i] = BFaceY[b];
            Hp[i] = Stats[kind].Hp; Team[i] = BTeam[b]; Kind[i] = kind; Bat[i] = b; Slot[i] = slot; Target[i] = -1; Cooldown[i] = 0; StrikeTick[i] = -1;
            Flags[i] = FlagRescan; StableId[i] = sid; EventTarget[i] = -1; EventDamage[i] = 0; EngagedUntil[i] = -1;
            Clip[i] = ClipIdle; ClipStart[i] = Tick - (int)(Mix((uint)Seed, (uint)sid) % 20); Stuck[i] = 0;
            StableToIndex[sid] = i;
            BCount[b]++; Spawned++;
        }

        // ---------------------------------------------------------------- orders

        /// <summary>Queue a battalion order; it is applied at the start of the next tick for every member regardless of scan phase.</summary>
        public void IssueOrder(int bat, int order, int goalX, int goalY, int formation = -1)
        {
            if (poCount >= OrderCapacity || bat < 0 || bat >= BatCount) return;
            poBat[poCount] = bat; poKind[poCount] = order; poX[poCount] = goalX; poY[poCount] = goalY; poForm[poCount] = formation; poCount++;
        }

        /// <summary>Change formation only (Line / Compact / Spread). Re-forms at once when Idle or Moving; stored when Engaged (ai-154 3).</summary>
        public void SetFormation(int bat, int formation) => IssueOrder(bat, -1, 0, 0, formation);

        void ApplyOrders()
        {
            // Deterministic: sort pending orders by battalion (stable insertion sort).
            for (var a = 1; a < poCount; a++)
            {
                int kb = poBat[a], kk = poKind[a], kx = poX[a], ky = poY[a], kf = poForm[a]; var j = a - 1;
                while (j >= 0 && poBat[j] > kb) { poBat[j + 1] = poBat[j]; poKind[j + 1] = poKind[j]; poX[j + 1] = poX[j]; poY[j + 1] = poY[j]; poForm[j + 1] = poForm[j]; j--; }
                poBat[j + 1] = kb; poKind[j + 1] = kk; poX[j + 1] = kx; poY[j + 1] = ky; poForm[j + 1] = kf;
            }
            for (var s = 0; s < ScaleFlowFields.Slots; s++) fieldInUse[s] = false;
            for (var b = 0; b < BatCount; b++)
            {
                if (BOrder[b] == OrderHold) { BField[b] = -1; BPrevField[b] = -1; }                    // Hold never follows a field: release it
                else if (BPrevField[b] >= 0 && Fields.IsUsable(BField[b])) BPrevField[b] = -1;          // new field ready: the old one is no longer needed
                if (BField[b] >= 0) fieldInUse[BField[b]] = true; if (BPrevField[b] >= 0) fieldInUse[BPrevField[b]] = true;
            }
            // Queued requests (ai-150 2.7): a battalion whose request found no free slot retries every tick in battalion order;
            // meanwhile it keeps its previous field or holds. A wait of 10 ticks logs FF_QUEUE_LONG once.
            for (var b = 0; b < BatCount; b++)
            {
                if (BOrder[b] == OrderHold || BField[b] >= 0 || BFieldGoal[b] < 0) continue;
                var slot = Fields.Request(BFieldGoal[b], Tick, fieldInUse);
                if (slot >= 0) { BField[b] = slot; fieldInUse[slot] = true; }
                else if (Tick - BOrderTick[b] == 10) { Fields.QueueLong++; Log.Add(Tick, ScaleEventLog.FfQueueLong, BFieldGoal[b], b); }
            }
            for (var o = 0; o < poCount; o++)
            {
                var b = poBat[o];
                if (poForm[o] >= 0) { BForm[b] = poForm[o]; BRadius[b] = FormationRadius(b); }
                if (poKind[o] < 0) { Log.Add(Tick, ScaleEventLog.Order, b, 100 + poForm[o]); continue; }
                var order = poKind[o];
                BOrder[b] = order; BOrderTick[b] = Tick;
                var gx = Math.Clamp(poX[o], 0, Map.Width * 1000 - 1); var gy = Math.Clamp(poY[o], 0, Map.Height * 1000 - 1);
                if (order == OrderHold) { BState[b] = StateIdle; }
                else
                {
                    // Shared field key: the goal cell quantized to 4x4 blocks; a blocked goal resolves to the nearest open cell (BlockedDestination).
                    var qx = Math.Min(Map.Width - 1, ((gx / 1000) & ~3) + 2); var qy = Math.Min(Map.Height - 1, ((gy / 1000) & ~3) + 2);
                    var cell = Fields.NearestOpen(qx, qy);
                    var own = Fields.NearestOpen(gx / 1000, gy / 1000);
                    if (own != Map.Index(gx / 1000, gy / 1000))
                    {
                        Log.Add(Tick, ScaleEventLog.BlockedDestination, b, own);
                        gx = (own % Map.Width) * 1000 + 500; gy = (own / Map.Width) * 1000 + 500;
                    }
                    var prev = BField[b];
                    var slot = Fields.Request(cell, Tick, fieldInUse);
                    BPrevField[b] = prev; BField[b] = slot; BFieldGoal[b] = cell;
                    if (slot >= 0) fieldInUse[slot] = true;
                    var fx = gx - BAnchorX[b]; var fy = gy - BAnchorY[b];
                    var len = ISqrt((long)fx * fx + (long)fy * fy);
                    if (len > 0) { BFaceX[b] = (int)((long)fx * 1000 / len); BFaceY[b] = (int)((long)fy * 1000 / len); }
                    BState[b] = order == OrderRetreat ? StateRetreating : StateMoving;
                    BUseHome[b] = 0; BSlotMode[b] = 0; BRegroupLogged[b] = 0;
                }
                BGoalX[b] = gx; BGoalY[b] = gy;
                Log.Add(Tick, ScaleEventLog.Order, b, order);
                // Direct order: every member rescans next tick regardless of phase; retreat and move drop sticky targets.
                for (var i = 0; i < Count; i++)
                {
                    if (Bat[i] != b) continue;
                    Flags[i] = (Flags[i] & ~(FlagSlot | FlagReleased)) | FlagRescan;
                    Stuck[i] = 0;
                    if (order == OrderRetreat || order == OrderMove) Target[i] = -1;
                }
            }
            poCount = 0;
        }

        // ---------------------------------------------------------------- tick

        public void Step()
        {
            DeathCount = 0; StrikeCount = 0;
            ScaleMarkers.Orders.Begin(); ApplyOrders(); ScaleMarkers.Orders.End();
            ScaleMarkers.Grid.Begin(); Hash.Rebuild(PosX, PosY, Count); ScaleMarkers.Grid.End();
            ScaleMarkers.FlowBuild.Begin(); Fields.Service(Tick); ScaleMarkers.FlowBuild.End();
            ScaleMarkers.TargetScan.Begin(); ScanTargets(); ScaleMarkers.TargetScan.End();
            ScaleMarkers.Steer.Begin(); SteerAndMove(); ScaleMarkers.Steer.End();
            ScaleMarkers.Combat.Begin(); ResolveAttacks(); ScaleMarkers.Combat.End();
            ScaleMarkers.ApplyDamage.Begin(); ApplyDamage(); ResolveDeaths(); ScaleMarkers.ApplyDamage.End();
            ScaleMarkers.Battalion.Begin(); Battalions(); ScaleMarkers.Battalion.End();
            Tick++;
            if (Tick % 100 == 0) LastHash = StateHash();
        }

        void ScanTargets()
        {
            for (var i = 0; i < Count; i++)
            {
                var t = Target[i];
                if (t >= 0)
                {
                    var ti = StableToIndex[t];
                    if (ti < 0) { Target[i] = -1; Flags[i] |= FlagRescan; }    // target died: immediate rescan
                    else
                    {
                        long dx = PosX[ti] - PosX[i], dy = PosY[ti] - PosY[i];
                        long keep = Stats[Kind[i]].Acquire + 2000;
                        if (dx * dx + dy * dy > keep * keep) { Target[i] = -1; Flags[i] |= FlagRescan; }
                    }
                }
                if (Target[i] >= 0) continue;
                var due = (Flags[i] & FlagRescan) != 0 || !LargeBattle || ScanInterval <= 1 || (Tick + StableId[i]) % ScanInterval == 0;
                if (!due) continue;
                Flags[i] &= ~FlagRescan;
                Target[i] = FindTarget(i);
            }
        }

        /// <summary>Nearest enemy within acquire radius by distance, ties by smaller stable ID. Buckets in fixed spiral order; the own bucket is always
        /// visited fully, then the scan stops after ScanCap candidates (AI-154 5.1). Melee only accepts targets with an open straight line.</summary>
        public int FindTarget(int i)
        {
            var st = Stats[Kind[i]];
            long best = (long)st.Acquire * st.Acquire; var bestSid = int.MaxValue; var bestIdx = -1;
            var bx = PosX[i] / ScaleSpatialHash.BucketMilli; var by = PosY[i] / ScaleSpatialHash.BucketMilli;
            var rings = Math.Min(ScaleSpatialHash.MaxRing, st.Acquire / ScaleSpatialHash.BucketMilli + 1);
            var visited = 0; var team = Team[i];
            var end = Hash.RingEnd[rings];
            for (var k = 0; k < end; k++)
            {
                if (k >= Hash.RingEnd[0] && visited >= ScanCap) { Hash.CapHits++; break; }
                var x = bx + Hash.SpiralDx[k]; var y = by + Hash.SpiralDy[k];
                if (x < 0 || y < 0 || x >= Hash.BucketsX || y >= Hash.BucketsY) continue;
                var bucket = y * Hash.BucketsX + x;
                for (var p = Hash.Start[bucket]; p < Hash.Start[bucket + 1]; p++)
                {
                    var j = Hash.Items[p];
                    visited++;
                    if (Team[j] == team || Hp[j] <= 0) continue;
                    long dx = PosX[j] - PosX[i], dy = PosY[j] - PosY[i];
                    var d2 = dx * dx + dy * dy;
                    if (d2 > best || (d2 == best && StableId[j] >= bestSid)) continue;
                    if (Kind[i] == 0 && !LineClear(PosX[i], PosY[i], PosX[j], PosY[j])) continue;
                    best = d2; bestSid = StableId[j]; bestIdx = j;
                }
            }
            return bestIdx < 0 ? -1 : StableId[bestIdx];
        }

        /// <summary>Integer DDA over cells: true when every cell on the straight line is standable.</summary>
        public bool LineClear(int ax, int ay, int bx, int by)
        {
            int x0 = ax / 1000, y0 = ay / 1000, x1 = bx / 1000, y1 = by / 1000;
            int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                if (Map.IsBlocked(x0, y0)) return false;
                if (x0 == x1 && y0 == y1) return true;
                var e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        void SteerAndMove()
        {
            for (var i = 0; i < Count; i++) { PrevX[i] = PosX[i]; PrevY[i] = PosY[i]; }
            var maxX = Map.Width * 1000 - 1; var maxY = Map.Height * 1000 - 1;
            for (var i = 0; i < Count; i++)
            {
                var b = Bat[i]; var st = Stats[Kind[i]]; var order = BOrder[b];
                int dvx = 0, dvy = 0;
                var decided = false; var facingTarget = false;
                var ti = Target[i] >= 0 ? StableToIndex[Target[i]] : -1;
                if (ti >= 0)
                {
                    long tx = PosX[ti] - PosX[i], ty = PosY[ti] - PosY[i];
                    var d2 = tx * tx + ty * ty; long reach = st.Reach;
                    var chase = order == OrderHold || order == OrderAttackMove;
                    if (d2 <= reach * reach) { facingTarget = true; if (chase) decided = true; }
                    else if (chase && (Kind[i] == 1 ? d2 <= (long)st.Acquire * st.Acquire : true))
                    {
                        var len = ISqrt(d2);
                        if (len > 0) { dvx = (int)(tx * st.Speed / len); dvy = (int)(ty * st.Speed / len); }
                        decided = true; facingTarget = true;
                    }
                    if (facingTarget) { HeadX[i] = (int)tx; HeadY[i] = (int)ty; }
                }
                if (!decided)
                {
                    var cell = Map.Index(PosX[i] / 1000, PosY[i] / 1000);
                    var slotMode = order == OrderHold || (Flags[i] & FlagSlot) != 0;
                    if (!slotMode && BSlotMode[b] == 1)
                    {
                        long gx = BGoalX[b] - PosX[i], gy = BGoalY[b] - PosY[i];
                        if (gx * gx + gy * gy <= 6000L * 6000L) { Flags[i] |= FlagSlot; slotMode = true; }
                    }
                    if (!slotMode)
                    {
                        var f = Fields.IsUsable(BField[b]) ? BField[b] : Fields.IsUsable(BPrevField[b]) ? BPrevField[b] : -1;
                        if (f >= 0)
                        {
                            var dir = Fields.DirAt(f, cell);
                            if (dir != ScaleFlowFields.NoDir) { dvx = ScaleFlowFields.VecX[dir] * st.Speed / 1000; dvy = ScaleFlowFields.VecY[dir] * st.Speed / 1000; }
                            else if (Fields.CostAt(f, cell) == 0) { Flags[i] |= FlagSlot; slotMode = true; }
                            else slotMode = true; // unreached cell (inside a fresh wall or cut off): straight to the slot, blocked moves still refused
                        }
                        // else: field pending and no previous field -> hold position
                    }
                    if (slotMode)
                    {
                        SlotTarget(i, out var sx, out var sy);
                        long ex = sx - PosX[i], ey = sy - PosY[i];
                        var len = ISqrt(ex * ex + ey * ey);
                        if (len > 120)
                        {
                            var sp = Math.Min(st.Speed, (int)len);
                            dvx = (int)(ex * sp / len); dvy = (int)(ey * sp / len);
                        }
                    }
                }
                // Separation from up to 6 neighbours within two radii, own bucket first, capped visits.
                Separate(i, ref dvx, ref dvy);
                var vlen = ISqrt((long)dvx * dvx + (long)dvy * dvy);
                if (vlen > st.Speed) { dvx = (int)((long)dvx * st.Speed / vlen); dvy = (int)((long)dvy * st.Speed / vlen); }
                // Move with the hard blocked-cell check: never enter a blocked cell; try x, then y, then stay.
                int ox = PosX[i], oy = PosY[i];
                var nx = Math.Clamp(ox + dvx, 0, maxX); var ny = Math.Clamp(oy + dvy, 0, maxY);
                var inBlocked = Map.IsBlocked(ox / 1000, oy / 1000);
                if (inBlocked || !Map.IsBlocked(nx / 1000, ny / 1000)) { PosX[i] = nx; PosY[i] = ny; }
                else if (!Map.IsBlocked(nx / 1000, oy / 1000)) PosX[i] = nx;
                else if (!Map.IsBlocked(ox / 1000, ny / 1000)) PosY[i] = ny;
                long mx = PosX[i] - ox, my = PosY[i] - oy;
                var moved = mx * mx + my * my;
                if (!facingTarget && moved > 0) { HeadX[i] = (int)mx; HeadY[i] = (int)my; }
                // Stuck detection: wanted to move but made no progress.
                if (vlen > 30 && moved < 100) { if (++Stuck[i] == StuckTicks) { Log.Add(Tick, ScaleEventLog.BatStuck, b, StableId[i]); Flags[i] |= FlagReleased; } }
                else Stuck[i] = 0;
                // Animation clip (presentation reads it; an attack clip runs to completion).
                if (Clip[i] == ClipAttack && Tick < ClipStart[i] + 12) continue;
                var want = moved > 400 ? ClipRun : ClipIdle;
                if (Clip[i] != want) { Clip[i] = want; ClipStart[i] = Tick; }
            }
        }

        void Separate(int i, ref int dvx, ref int dvy)
        {
            const int R = 560;
            var bx = PosX[i] / ScaleSpatialHash.BucketMilli; var by = PosY[i] / ScaleSpatialHash.BucketMilli;
            int px = 0, py = 0, found = 0, visited = 0;
            for (var k = 0; k < Hash.RingEnd[1] && found < 6 && visited < SeparationCap; k++)
            {
                var x = bx + Hash.SpiralDx[k]; var y = by + Hash.SpiralDy[k];
                if (x < 0 || y < 0 || x >= Hash.BucketsX || y >= Hash.BucketsY) continue;
                var bucket = y * Hash.BucketsX + x;
                for (var p = Hash.Start[bucket]; p < Hash.Start[bucket + 1] && found < 6 && visited < SeparationCap; p++)
                {
                    var j = Hash.Items[p];
                    if (j == i) continue;
                    visited++;
                    int dx = PosX[i] - PosX[j], dy = PosY[i] - PosY[j];
                    if (dx > R || dx < -R || dy > R || dy < -R) continue;
                    var d = ISqrt((long)dx * dx + (long)dy * dy);
                    if (d >= R) continue;
                    found++;
                    if (d == 0) { var s = StableId[i] > StableId[j] ? 1 : -1; px += 60 * s; py += 30 * s; continue; }
                    px += dx * (R - d) / d; py += dy * (R - d) / d;
                }
            }
            dvx += px / 2; dvy += py / 2;
        }

        /// <summary>Slot position: home slot while the battalion holds its deployment, otherwise the formation slot around the goal facing BFace.
        /// Phaser slot geometry: columns ceil(sqrt(n) * width), melee rows in front (slots are assigned melee first).</summary>
        public void SlotTarget(int i, out int x, out int y)
        {
            var b = Bat[i]; var s = Slot[i];
            if (BUseHome[b] == 1) { x = SlotHomeX[b * MaxBattalionSize + s]; y = SlotHomeY[b * MaxBattalionSize + s]; return; }
            FormationSlot(b, s, out x, out y);
            if (Map.IsBlocked(x / 1000, y / 1000)) { var c = Fields.NearestOpen(x / 1000, y / 1000); x = (c % Map.Width) * 1000 + 500; y = (c / Map.Width) * 1000 + 500; }
        }

        public void FormationSlot(int b, int s, out int x, out int y)
        {
            Columns(b, out var cols, out _);
            var gap = FormGap[BForm[b]];
            var row = s / cols; var col = s % cols;
            var lateral = (2 * col - (cols - 1)) * gap / 2; var back = row * gap;
            int fx = BFaceX[b], fy = BFaceY[b], rx = -fy, ry = fx;
            x = BGoalX[b] + (rx * lateral - fx * back) / 1000;
            y = BGoalY[b] + (ry * lateral - fy * back) / 1000;
        }

        void Columns(int b, out int cols, out int rows)
        {
            var n = Math.Max(1, BSize[b]); var w = FormWidth[BForm[b]];
            long target = (long)n * w * w;
            cols = 1; while ((long)cols * cols * 10000 < target) cols++;
            rows = (n + cols - 1) / cols;
        }

        int FormationRadius(int b)
        {
            Columns(b, out var cols, out var rows);
            long half = (cols - 1) * FormGap[BForm[b]] / 2, depth = (rows - 1) * FormGap[BForm[b]];
            return ISqrt(half * half + depth * depth);
        }

        void ResolveAttacks()
        {
            for (var i = 0; i < Count; i++)
            {
                EventTarget[i] = -1;
                if (Cooldown[i] > 0) Cooldown[i]--;
                var ti = Target[i] >= 0 ? StableToIndex[Target[i]] : -1;
                if (ti < 0) continue;
                var st = Stats[Kind[i]];
                long dx = PosX[ti] - PosX[i], dy = PosY[ti] - PosY[i]; long reach = st.Reach;
                if (dx * dx + dy * dy > reach * reach) continue;
                // Phase the attack clip so its hit frame lands on the strike tick.
                if (Cooldown[i] <= st.HitFrame && (Clip[i] != ClipAttack || Tick >= ClipStart[i] + 12)) { Clip[i] = ClipAttack; ClipStart[i] = Tick + Cooldown[i] - st.HitFrame; }
                if (Cooldown[i] > 0) continue;
                EventTarget[i] = ti;
                EventDamage[i] = Math.Max(1, st.Damage - Stats[Kind[ti]].Armor);
                Cooldown[i] = st.Cooldown; StrikeTick[i] = Tick; EngagedUntil[i] = Tick + EngageTicks;
                Strikes++;
                if (StrikeCount < StrikeAttacker.Length) { StrikeAttacker[StrikeCount] = i; StrikeTarget[StrikeCount] = ti; StrikeCount++; }
            }
        }

        /// <summary>Damage in attacker-index order; deaths are resolved only after all damage (two killers of one target both count, one death).</summary>
        void ApplyDamage()
        {
            for (var i = 0; i < Count; i++)
            {
                var t = EventTarget[i];
                if (t < 0) continue;
                Hp[t] -= EventDamage[i];
                EngagedUntil[t] = Tick + EngageTicks;
                if (Target[t] < 0) Flags[t] |= FlagRescan;   // hit: immediate rescan
            }
        }

        void ResolveDeaths()
        {
            var n = 0;
            for (var i = 0; i < Count && n < DeathCapacity; i++) if (Hp[i] <= 0) deadSids[n++] = StableId[i];
            for (var a = 1; a < n; a++) { var k = deadSids[a]; var j = a - 1; while (j >= 0 && deadSids[j] > k) { deadSids[j + 1] = deadSids[j]; j--; } deadSids[j + 1] = k; }
            for (var d = 0; d < n; d++)
            {
                var idx = StableToIndex[deadSids[d]];
                if (idx < 0) continue;
                if (DeathCount < DeathCapacity)
                {
                    DeathX[DeathCount] = PosX[idx]; DeathY[DeathCount] = PosY[idx]; DeathHX[DeathCount] = HeadX[idx]; DeathHY[DeathCount] = HeadY[idx];
                    DeathKind[DeathCount] = Kind[idx]; DeathTeam[DeathCount] = Team[idx]; DeathCount++;
                }
                if (Sustain && rCount < RespawnCapacity)
                {
                    var r = (rHead + rCount) % RespawnCapacity;
                    rTick[r] = Tick + RespawnTicks; rBat[r] = Bat[idx]; rSlot[r] = Slot[idx]; rCount++;
                }
                BCount[Bat[idx]]--; Deaths++;
                RemoveAt(idx);
            }
            while (rCount > 0 && rTick[rHead] <= Tick)
            {
                Spawn(rBat[rHead], rSlot[rHead]); Respawns++;
                rHead = (rHead + 1) % RespawnCapacity; rCount--;
            }
        }

        /// <summary>Kill a unit by stable ID (lab fixtures: mid-fight removals). It dies in the next deaths phase like any other.</summary>
        public void Kill(int stableId) { var i = StableToIndex[stableId]; if (i >= 0) Hp[i] = 0; }

        void RemoveAt(int idx)
        {
            var last = Count - 1;
            StableToIndex[StableId[idx]] = -1;
            if (idx != last)
            {
                for (var c = 0; c < columns.Length; c++) { var col = columns[c]; col[idx] = col[last]; }
                StableToIndex[StableId[idx]] = idx;
            }
            Count--;
        }

        void Battalions()
        {
            for (var b = 0; b < BatCount; b++) { sumX[b] = 0; sumY[b] = 0; engagedMembers[b] = 0; cohesive[b] = 0; }
            Engaged = 0;
            for (var i = 0; i < Count; i++)
            {
                var b = Bat[i]; sumX[b] += PosX[i]; sumY[b] += PosY[i];
                if (EngagedUntil[i] >= Tick) { engagedMembers[b]++; Engaged++; }
            }
            for (var b = 0; b < BatCount; b++)
                if (BCount[b] > 0) { BAnchorX[b] = (int)(sumX[b] / BCount[b]); BAnchorY[b] = (int)(sumY[b] / BCount[b]); }
            for (var i = 0; i < Count; i++)
            {
                var b = Bat[i];
                long dx = PosX[i] - BAnchorX[b], dy = PosY[i] - BAnchorY[b]; long r = BRadius[b] * 3L / 2 + 500;
                if (dx * dx + dy * dy <= r * r) cohesive[b]++;
            }
            for (var b = 0; b < BatCount; b++)
            {
                var n = Math.Max(1, BCount[b]);
                BCohesion[b] = cohesive[b] * 1000 / n;
                BEngaged[b] = engagedMembers[b];
                if (engagedMembers[b] >= Math.Max(3, n / 10)) BEngagedUntil[b] = Tick + 20;   // 20-tick hysteresis
                var order = BOrder[b];
                long gx = BGoalX[b] - BAnchorX[b], gy = BGoalY[b] - BAnchorY[b];
                var nearGoal = gx * gx + gy * gy <= 6000L * 6000L;
                if (order != OrderHold && BSlotMode[b] == 0 && nearGoal && LineClear(BAnchorX[b], BAnchorY[b], BGoalX[b], BGoalY[b]))
                {
                    BSlotMode[b] = 1; Log.Add(Tick, ScaleEventLog.FfToSlot, b, BFieldGoal[b]);
                }
                if (order == OrderRetreat && gx * gx + gy * gy <= 2000L * 2000L) { BOrder[b] = OrderHold; order = OrderHold; }
                // Display state priority: Retreating, Engaged, Regrouping, Moving, Idle (ai-154 1).
                int state;
                if (order == OrderRetreat) state = StateRetreating;
                else if (BEngagedUntil[b] >= Tick) state = StateEngaged;
                else if (order != OrderHold && BSlotMode[b] == 1 && BCohesion[b] < 800) state = StateRegrouping;
                else if (order != OrderHold && !(BSlotMode[b] == 1 && BCohesion[b] >= 800)) state = StateMoving;
                else state = StateIdle;
                if (BState[b] == StateRegrouping && state != StateRegrouping && BCohesion[b] >= 800 && BRegroupLogged[b] == 0) { BRegroupLogged[b] = 1; Log.Add(Tick, ScaleEventLog.CohesionReformed, b, BCohesion[b]); }
                BState[b] = state;
            }
        }

        // ---------------------------------------------------------------- hash and helpers

        /// <summary>FNV-1a over tick, count and the authoritative columns in index order. Presentation (clips, FX) is excluded.</summary>
        public uint StateHash()
        {
            uint h = 0x811c9dc5;
            h = Fnv(h, Tick); h = Fnv(h, Count);
            for (var i = 0; i < Count; i++)
            {
                h = Fnv(h, StableId[i]); h = Fnv(h, PosX[i]); h = Fnv(h, PosY[i]); h = Fnv(h, Hp[i]); h = Fnv(h, Target[i]); h = Fnv(h, Cooldown[i]);
            }
            for (var b = 0; b < BatCount; b++) { h = Fnv(h, BOrder[b]); h = Fnv(h, BGoalX[b]); h = Fnv(h, BGoalY[b]); h = Fnv(h, BForm[b]); }
            return h;
        }

        static uint Fnv(uint h, int v)
        {
            unchecked
            {
                h = (h ^ (uint)(v & 0xff)) * 0x01000193; h = (h ^ (uint)((v >> 8) & 0xff)) * 0x01000193;
                h = (h ^ (uint)((v >> 16) & 0xff)) * 0x01000193; h = (h ^ (uint)((v >> 24) & 0xff)) * 0x01000193;
                return h;
            }
        }

        public static uint Mix(uint a, uint b)
        {
            unchecked
            {
                var h = a * 0x9E3779B1u ^ (b + 0x7F4A7C15u + (a << 6) + (a >> 2));
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return h;
            }
        }

        public static int ISqrt(long v)
        {
            if (v <= 0) return 0;
            long r = (long)Math.Sqrt(v); // exact for v < 2^52; corrected below so the result is the integer floor on every platform
            while (r * r > v) r--;
            while ((r + 1) * (r + 1) <= v) r++;
            return (int)r;
        }

        public int CountTeam(int team) { var n = 0; for (var i = 0; i < Count; i++) if (Team[i] == team) n++; return n; }

        public void Dispose()
        {
            foreach (var c in columns) if (c.IsCreated) c.Dispose();
            if (StableToIndex.IsCreated) StableToIndex.Dispose();
            Hash.Dispose(); Fields.Dispose();
        }
    }
}
