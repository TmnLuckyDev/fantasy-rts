using UnityEngine;

namespace AshAndIron.Game
{
    // AI-489: where a match start spends its time, in the player log. Reads the clock and nothing else.
    // AI-510: a developer option (a development build, or ?startlog=1 on the web page); otherwise nothing is logged. It ends a few drawn frames after the start.
    public static class FirstMatchStartCost
    {
        const int Watched = 6, Limit = 600; // drawn frames after orders are taken; and at most, for a start that never takes them
        static long from, last;
        static int frames, left;
        static bool counting, watching; // a launch counts its frames only once it takes orders (the double-tap lock comes first)

        public static bool Asked; // the developer option, read at page load
        public static System.Action Watch; // the runtime's end-of-frame watch, started for each start and ended by Drawn
        public static bool Active => frames > 0;

        public static void ReadOption() => Asked = !Application.isEditor && (Debug.isDebugBuild || (Application.absoluteURL ?? "").Contains("startlog=1"));

        public static void Begin(string what)
        {
            if (!Asked) return;
            from = last = System.Diagnostics.Stopwatch.GetTimestamp(); frames = Watched; left = Limit; counting = what.StartsWith("boot");
            Debug.Log("AI489_T begin=" + what);
            if (!watching && Watch != null) { watching = true; Watch(); }
        }

        public static void Mark(string part)
        {
            if (frames <= 0) return;
            var now = System.Diagnostics.Stopwatch.GetTimestamp();
            Debug.Log("AI489_T " + part + " at=" + ((now - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("F1") + " d=" + ((now - last) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("F1"));
            last = now;
            if (part == "accepts_orders") counting = true;
        }

        // One drawn frame of the start; true while more are watched.
        public static bool Drawn()
        {
            if (frames > 0) { Mark("drawn"); if (counting) frames--; if (--left <= 0) frames = 0; }
            if (frames <= 0) watching = false;
            return frames > 0;
        }

        // A new page or runtime: no watch is running.
        public static void Reset() { frames = 0; watching = false; }
    }
}
