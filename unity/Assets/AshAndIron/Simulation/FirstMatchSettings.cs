using System;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-105 (D-105-04..07, D-130-03, D-133-01/04): the match settings. Optional, versioned save block (the AI-080 pattern):
    // a save without it loads with version 0 and FirstMatchSettings.Ensure makes it Defaults(), the rules every pre-AI-105
    // save played under. Resources are gold, wood, stone (the bank order). JsonUtility cannot store null, so 0 means
    // unlimited or none for `minutes`, `stock` and `workers`. Only the first-land values start today; the rest are LATER.
    [Serializable]
    public sealed class MatchSettings
    {
        public int version;                      // FirstMatchSettings.Version = 1; 0 = missing (pre-AI-105 save)
        public string mode = "classic";          // "classic" | "control" (control: AI-121)
        public string map = "first-land";        // "first-land" or "ashford-original" (AI-143); later Phaser MapId strings
        public bool randomStarts;                // false: first-land seats are fixed (D-093-01); AI-117
        public int populationCap = 500;          // 10..2000, ceiling on housing (match.ts:1154)
        public int[] starting = { 180, 110, 60 }; // both seats' gold, wood, stone; 0..100000 (AI-211, D-211-01: was 45/55/20)
        public int minutes;                      // 0 = no limit; 1..720 later (AI-121)
        public int[] sites = { 1, 1, 1 };        // per side; fixed by first-land (AI-117); 0..24
        public int[] stock = { 0, 0, 0 };        // 0 = unlimited; 1..1000000 later (AI-118)
        public int[] workers = { 0, 0, 0 };      // active workers per site; 0 = unlimited; 1..100 later (AI-118)
        public bool progression;                 // D-130-03: Town Hall tiers; forced false until AI-130j
        // AI-459: the starting heroes by seat: 0 = the race's first hero, 1 = its second (any other value reads as 0). Empty = no starting hero,
        // the start of every match before AI-459 (old saves, replays and the Phaser reference). Every match the game itself starts has two entries.
        public int[] heroes = new int[0];
    }

    // D-133-01: the ruleset follows from settings.map; no stored field.
    public enum Ruleset { FirstLand, Skirmish }

    public static class FirstMatchSettings
    {
        public const int Version = 1;
        public const string Classic = "classic", Control = "control", FirstLand = "first-land", AshfordOriginal = "ashford-original",
            AshfordExpanded = "ashford-expanded", PinewatchVale = "pinewatch-vale", IronbreakPass = "ironbreak-pass", TwinmereBasin = "twinmere-basin"; // AI-162
        public const int PopCapMin = 10, PopCapMax = 2000, PopCapDefault = 500, StartMax = 100000, MinutesMax = 720,
            SitesMax = 24, StockMax = 1000000, WorkersMax = 100;
        public const string Damaged = "Settings were damaged and have been reset.";
        // det-ok: Fixed display names keyed by resource index.
        static readonly string[] ResourceNames = { "gold", "wood", "stone" };

        // AI-459: a side with a starting hero starts at this population limit (10 before): 9 starting units (4 to 5 on First Land) + the hero leave 4 free.
        public const int HeroStartPopulation = 14;
        public static bool HeroStart(MatchState s) => s?.settings?.heroes != null && s.settings.heroes.Length == 2;
        static int[] HeroPair(int[] h) => h == null || h.Length == 0 ? new int[0] : new[] { h[0] == 1 ? 1 : 0, h.Length > 1 && h[1] == 1 ? 1 : 0 };

        // The first-land defaults (D-105-05 first-land column), a new instance each call.
        public static MatchSettings Defaults() => new MatchSettings { version = Version };

        // D-133-01/02: skirmish v1 on Ashford Crossing Classic, fixed starts, 300/180/120, cap 500, tiers off.
        // AI-143: Validate accepts its map and NewMatch starts the Phaser skirmish roster on it.
        public static MatchSettings SkirmishDefaults() => new MatchSettings { version = Version, map = AshfordOriginal, starting = new[] { 300, 180, 120 } };

        // Normalises s.settings. Pure, never throws; touches only `s.settings`. A missing (version 0 or null) block becomes
        // Defaults(); in a version 1+ block each damaged field (null string, null or wrong-length array) is reset to its
        // default and every well-formed field is kept. Range is not repaired here: Cap reads an invalid cap as the default.
        public static MatchSettings Ensure(MatchState s)
        {
            if (s == null) return Defaults();
            var m = s.settings;
            if (m == null || m.version < Version) return s.settings = Defaults();
            if (!WellFormed(m)) Repair(m);
            return m;
        }

        // "" when the settings can start today; else the first failing field's message (D-105-07 order).
        public static string Validate(MatchSettings m, out string field)
        {
            field = "settings";
            if (m == null) return Damaged;
            field = "mode";
            if (m.mode != Classic && m.mode != Control) return "Choose Classic or Control Points.";
            if (m.mode == Control) return "Control Points arrives in a later update.";
            field = "map";
            if (m.map != FirstLand) { var why = FirstMatchMaps.StartError(m.map); if (why != "") return why; } // AI-143: a map with two start bases
            field = "randomStarts";
            if (m.randomStarts) return "Random starts arrive with more maps.";
            field = "populationCap";
            if (m.populationCap < PopCapMin) return "Population cap must be at least " + PopCapMin + ".";
            if (m.populationCap > PopCapMax) return "Population cap can be at most " + PopCapMax + ".";
            field = "starting";
            if (!Ok(m.starting)) return Damaged;
            for (int i = 0; i < 3; i++) if (m.starting[i] < 0 || m.starting[i] > StartMax) return "Starting " + ResourceNames[i] + " must be 0 to " + StartMax + ".";
            field = "minutes";
            if (m.minutes != 0) return "Time limit arrives in a later update.";
            field = "sites";
            if (!Ok(m.sites)) return Damaged;
            if (m.sites[0] != 1 || m.sites[1] != 1 || m.sites[2] != 1) return "Site count is fixed on First Land.";
            field = "stock";
            if (!Ok(m.stock)) return Damaged;
            for (int i = 0; i < 3; i++) if (m.stock[i] < 0 || m.stock[i] > StockMax) return "Stock of " + ResourceNames[i] + " must be 0 (unlimited) to " + StockMax + ".";
            field = "workers";
            if (!Ok(m.workers)) return Damaged;
            for (int i = 0; i < 3; i++) if (m.workers[i] < 0 || m.workers[i] > WorkersMax) return "Workers on " + ResourceNames[i] + " must be 0 (unlimited) to " + WorkersMax + ".";
            field = "";
            return "";
        }

        // What NewMatch starts: a new version-1 block; null -> Defaults(); each invalid or unsupported field -> its default.
        // Today only populationCap, starting, stock, workers and a known map can differ from Defaults(). Never edits `m`. A known map that
        // fails to load is reset to first-land by NewMatch (Resolve reads no files).
        public static MatchSettings Resolve(MatchSettings m)
        {
            var r = Defaults();
            if (m == null) return r;
            if (FirstMatchMaps.Known(m.map)) r.map = m.map; // AI-143
            if (m.populationCap >= PopCapMin && m.populationCap <= PopCapMax) r.populationCap = m.populationCap;
            if (Ok(m.starting) && InRange(m.starting, StartMax)) r.starting = (int[])m.starting.Clone();
            if (Ok(m.stock) && InRange(m.stock, StockMax)) r.stock = (int[])m.stock.Clone(); // AI-118: finite deposits
            if (Ok(m.workers) && InRange(m.workers, WorkersMax)) r.workers = (int[])m.workers.Clone(); // AI-118: active workers per deposit
            r.heroes = HeroPair(m.heroes); // AI-459
            r.progression = m.progression; // AI-130j: the Town Hall tiers flag is a supported toggle (D-130-03)
            return r; // mode classic, map first-land unless a known map, no time limit, fixed sites
        }

        // AI-130 (D-130-10): what NewMatch starts. Resolve, plus the tiers flag as given: the Simulation honours progression now, while
        // Validate, Supported and Resolve keep the menu row LATER until AI-130j turns it into a toggle.
        public static MatchSettings ResolveForStart(MatchSettings m) => Resolve(m); // AI-130j: Resolve keeps the tiers flag now

        // The match's settings as Ensure would make them, as a deep copy; never writes the state (F-093-06 read rule).
        // For PLAY AGAIN and the Resume card.
        public static MatchSettings SettingsOf(MatchState s)
        {
            var m = s?.settings;
            if (m == null || m.version < Version) return Defaults();
            var c = new MatchSettings
            {
                version = m.version, mode = m.mode, map = m.map, randomStarts = m.randomStarts, populationCap = m.populationCap,
                starting = Copy(m.starting), minutes = m.minutes, sites = Copy(m.sites), stock = Copy(m.stock), workers = Copy(m.workers), progression = m.progression, heroes = HeroPair(m.heroes)
            };
            Repair(c);
            return c;
        }

        // Read-only: the population cap, or PopCapDefault when the block is missing or the value is out of range.
        public static int Cap(MatchState s)
        {
            var m = s?.settings;
            return m != null && m.version >= Version && m.populationCap >= PopCapMin && m.populationCap <= PopCapMax ? m.populationCap : PopCapDefault;
        }

        // D-133-01: read-only, equal to SettingsOf(s).map == FirstLand without the copy.
        public static Ruleset RulesetOf(MatchState s)
        {
            var m = s?.settings;
            return m == null || m.version < Version ? Ruleset.FirstLand : RulesetOf(m);
        }

        public static Ruleset RulesetOf(MatchSettings m) => m == null || m.map == null || m.map == FirstLand ? Ruleset.FirstLand : Ruleset.Skirmish;

        // The tick-0 bank by team * 3 + resource: both seats get `starting` (D-211-01 drops the first-land +30 gold computer head
        // start of D-105-01 / D-133-04). A damaged `starting` reads as the default.
        public static int[] StartBank(MatchSettings m)
        {
            var start = m != null && Ok(m.starting) ? m.starting : Defaults().starting;
            return new[] { start[0], start[1], start[2], start[0], start[1], start[2] };
        }

        // D-105-05: false today for mode=control ("control"), map, randomStarts, minutes and sites. AI-130j: tiers on/off; AI-130j: stock and workers have settings-screen rows.
        public static bool Supported(string field) => field == "mode" || field == Classic || field == "populationCap" || field == "starting" || field == "progression" || field == "stock" || field == "workers";

        public static string MapName(string map) => map == null || map == FirstLand ? "First Land" : map == AshfordOriginal ? "Ashford Crossing Classic" : FirstMatchMaps.Name(map) ?? map;

        static bool WellFormed(MatchSettings m) => m.mode != null && m.map != null && Ok(m.starting) && Ok(m.sites) && Ok(m.stock) && Ok(m.workers);

        static void Repair(MatchSettings m)
        {
            var d = Defaults();
            if (m.mode == null) m.mode = d.mode;
            if (m.map == null) m.map = d.map;
            if (!Ok(m.starting)) m.starting = d.starting;
            if (!Ok(m.sites)) m.sites = d.sites;
            if (!Ok(m.stock)) m.stock = d.stock;
            if (!Ok(m.workers)) m.workers = d.workers;
        }

        static bool Ok(int[] a) => a != null && a.Length == 3;
        static bool InRange(int[] a, int max) { foreach (var v in a) if (v < 0 || v > max) return false; return true; }
        static int[] Copy(int[] a) => a == null ? null : (int[])a.Clone();
    }
}
