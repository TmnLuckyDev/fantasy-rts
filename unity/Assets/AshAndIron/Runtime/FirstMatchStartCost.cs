using UnityEngine;

namespace AshAndIron.Game
{
    // AI-489: where a match start spends its time, in the player log only. Reads the clock and nothing else.
    internal static class FirstMatchStartCost
    {
        static long from, last;
        static int frames;
        static bool counting; // a launch counts its frames only once it takes orders (the double-tap lock comes first)

        public static void Begin(string what)
        {
            from = last = System.Diagnostics.Stopwatch.GetTimestamp(); frames = 6; counting = what.StartsWith("boot");
            if (!Application.isEditor) Debug.Log("AI489_T begin=" + what);
        }

        public static void Mark(string part)
        {
            if (frames <= 0 || Application.isEditor) return;
            var now = System.Diagnostics.Stopwatch.GetTimestamp();
            Debug.Log("AI489_T " + part + " at=" + ((now - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("F1") + " d=" + ((now - last) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("F1"));
            last = now;
            if (part == "accepts_orders") counting = true;
        }

        // One drawn frame of the start; true while more are watched.
        public static bool Drawn() { if (frames <= 0) return false; Mark("drawn"); if (counting) frames--; return frames > 0; }
    }
}
