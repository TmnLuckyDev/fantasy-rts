// AI-226 (Q-3): wall-clock cost of the sim Update per tick, read by the spike client and the editor bench. Measurement only: never read by the rules,
// so it cannot affect determinism (the one mutable static of the slice). Verified and predicted Updates are kept apart (a rollback re-runs Update).
namespace Quantum
{
    using System.Collections.Generic;

    public static class SliceMetrics
    {
        public static volatile bool Profile;
        static readonly object L = new object();
        static List<double> verified = new List<double>(), predicted = new List<double>();
        static readonly long[] prof = new long[8]; // by order: 0 Idle, 1 Move, 2 Attack, 3 Gather, 4 Build

        public static void Add(bool isVerified, double ms) { lock (L) { var l = isVerified ? verified : predicted; if (l.Count < 200000) l.Add(ms); } }
        public static void AddProf(int order, long ticks) { lock (L) { if (order >= 0 && order < 8) prof[order] += ticks; } }

        public static double[] Take(bool isVerified) { lock (L) { var l = isVerified ? verified : predicted; var a = l.ToArray(); l.Clear(); return a; } }
        public static long[] TakeProf() { lock (L) { var a = (long[])prof.Clone(); System.Array.Clear(prof, 0, prof.Length); return a; } }
    }
}
