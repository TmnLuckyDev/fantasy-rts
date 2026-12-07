using System;
using Unity.Collections;

namespace AshAndIron.Scale.Sim
{
    /// <summary>Uniform 2x2-cell bucket grid rebuilt every tick by counting sort (count, prefix sum, scatter in index order): O(n), stable, no allocation (ai-150 2.7).</summary>
    public sealed class ScaleSpatialHash : IDisposable
    {
        public const int BucketCells = 2;
        public const int BucketMilli = BucketCells * ScaleMap.CellMilli;
        public readonly int BucketsX, BucketsY, BucketCount;
        public NativeArray<int> Start;     // BucketCount + 1 prefix sums
        public NativeArray<int> Items;     // unit indices sorted by bucket, index order within a bucket
        NativeArray<int> count, bucketOf;
        public int MaxBucket, CapHits;

        // Fixed spiral visiting order: ring 0, then ring 1, ... ring R, each ring in a fixed clockwise order starting north-west.
        public readonly int[] SpiralDx, SpiralDy, RingEnd;
        public const int MaxRing = 4;

        public ScaleSpatialHash(int mapW, int mapH, int capacity)
        {
            BucketsX = (mapW + BucketCells - 1) / BucketCells; BucketsY = (mapH + BucketCells - 1) / BucketCells; BucketCount = BucketsX * BucketsY;
            Start = new NativeArray<int>(BucketCount + 1, Allocator.Persistent);
            count = new NativeArray<int>(BucketCount, Allocator.Persistent);
            Items = new NativeArray<int>(capacity, Allocator.Persistent);
            bucketOf = new NativeArray<int>(capacity, Allocator.Persistent);
            var n = (2 * MaxRing + 1) * (2 * MaxRing + 1);
            SpiralDx = new int[n]; SpiralDy = new int[n]; RingEnd = new int[MaxRing + 1];
            var k = 0;
            SpiralDx[k] = 0; SpiralDy[k] = 0; k++; RingEnd[0] = k;
            for (var r = 1; r <= MaxRing; r++)
            {
                for (var x = -r; x <= r; x++) { SpiralDx[k] = x; SpiralDy[k] = -r; k++; }          // north edge, west to east
                for (var y = -r + 1; y <= r; y++) { SpiralDx[k] = r; SpiralDy[k] = y; k++; }       // east edge, north to south
                for (var x = r - 1; x >= -r; x--) { SpiralDx[k] = x; SpiralDy[k] = r; k++; }       // south edge, east to west
                for (var y = r - 1; y >= -r + 1; y--) { SpiralDx[k] = -r; SpiralDy[k] = y; k++; }  // west edge, south to north
                RingEnd[r] = k;
            }
        }

        public int BucketAt(int mx, int my)
        {
            var bx = mx / BucketMilli; var by = my / BucketMilli;
            if (bx < 0) bx = 0; else if (bx >= BucketsX) bx = BucketsX - 1;
            if (by < 0) by = 0; else if (by >= BucketsY) by = BucketsY - 1;
            return by * BucketsX + bx;
        }

        public void Rebuild(NativeArray<int> posX, NativeArray<int> posY, int n)
        {
            for (var b = 0; b < BucketCount; b++) count[b] = 0;
            for (var i = 0; i < n; i++) { var b = BucketAt(posX[i], posY[i]); bucketOf[i] = b; count[b]++; }
            var run = 0; MaxBucket = 0;
            for (var b = 0; b < BucketCount; b++) { Start[b] = run; run += count[b]; if (count[b] > MaxBucket) MaxBucket = count[b]; count[b] = Start[b]; }
            Start[BucketCount] = run;
            for (var i = 0; i < n; i++) { var b = bucketOf[i]; Items[count[b]++] = i; }
        }

        public void Dispose()
        {
            if (Start.IsCreated) Start.Dispose(); if (count.IsCreated) count.Dispose();
            if (Items.IsCreated) Items.Dispose(); if (bucketOf.IsCreated) bucketOf.Dispose();
        }
    }
}
