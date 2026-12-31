using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public interface ISetupStore { bool Has(string key); string Get(string key, string fallback); void Set(string key, string value); bool TrySet(string key, string value); }

    public sealed class PlayerPrefsSetupStore : ISetupStore
    {
        public bool Has(string key) { try { return PlayerPrefs.HasKey(key); } catch { return false; } }
        public string Get(string key, string fallback) { try { return PlayerPrefs.GetString(key, fallback); } catch { return fallback; } }
        public void Set(string key, string value) => TrySet(key, value);
        public bool TrySet(string key, string value)
        {
            string previous;
            try { previous = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null; }
            catch { return false; }
            try { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); return true; }
            catch
            {
                try { if (previous == null) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, previous); }
                catch { }
                return false;
            }
        }
    }

    public sealed class MemorySetupStore : ISetupStore
    {
        readonly System.Collections.Generic.Dictionary<string, string> map = new System.Collections.Generic.Dictionary<string, string>();
        public bool Has(string key) => map.ContainsKey(key);
        public string Get(string key, string fallback) => map.TryGetValue(key, out var v) ? v : fallback;
        public void Set(string key, string value) => map[key] = value;
        public bool TrySet(string key, string value) { Set(key, value); return true; }
    }

    // AI-092: what the menu may say about the stored solo save.
    // AI-093 step 4: Setup is the saved match's own setup (FirstMatchRaces.SetupOf), null when there is no readable save.
    // AI-106: Map is the save's own map name (FirstMatchSettings.MapName of SettingsOf), null when there is no readable save.
    public struct SaveInfo { internal bool FromPrevious; public bool Valid, Terminal, Corrupt; public int Tick; public long SavedAtTicks; public MatchSetup Setup; public string Map; }

    public interface ISaveProbe { SaveInfo Peek(); bool Preserve(); }

    public sealed class FileSaveProbe : ISaveProbe
    {
        readonly string path;
        public FileSaveProbe(string path) { this.path = path; }
        public SaveInfo Peek()
        {
            var i = new SaveInfo(); if (!MatchSaveStore.HasAny(path)) return i;
            if (MatchSaveStore.TryLoad(path, out var s, out var result, restorePrevious: false)) { i.Valid = true; i.FromPrevious = result == MatchSaveLoadResult.PreviousReadOnly; i.Terminal = s.outcome.Length > 0; i.Tick = s.tick; i.SavedAtTicks = MatchSaveStore.SavedAtTicks(path); i.Setup = FirstMatchRaces.SetupOf(s); i.Map = FirstMatchSettings.MapName(FirstMatchSettings.SettingsOf(s).map); }
            else i.Corrupt = true;
            return i;
        }
        public bool Preserve() => MatchSaveStore.PreserveRecovery(path);
        internal bool RestorePreviousForReplacement() =>
            MatchSaveStore.TryLoad(path, out _, out var result) && result != MatchSaveLoadResult.PreviousReadOnly;
    }

    // AI-092: pre-match choice adapter. The choice is the Architect's MatchSetup (AI-093A section 3); never serialized into MatchState.
    public static class FirstMatchSetup
    {
        public const string OrcSoonToast = "Playing as Orc arrives with AI-093", MirrorSoonToast = "Only Human vs Orc starts for now";
        // AI-093 step 4: an Orc player can build, train, gather and fight through the normal UI. Kept as a switch so the locked
        // path stays testable. Mirror matches stay hidden (D-093-04) until AI-095 makes them readable.
        public static bool OrcPlayable = true;
        public static bool MirrorPlayable = false;
        internal const string Key = "AshAndIron.Setup.MatchSetup";

        // AI-161p: the five races in Phaser's order. A race is offered on the lobby only while Selectable: its Define block is registered
        // (Dwarf, Elf and Undead stay hidden until AI-161a / b / c land their rows) and, for Orc, OrcPlayable.
        public const string RaceSoonToast = "That race arrives in a later update";
        public static System.Collections.Generic.IReadOnlyList<string> Choices => FirstMatchRaces.AllRaceIds;
        public static bool Soon(string race) => System.Array.IndexOf(FirstMatchRaces.AllRaceIds, race) >= 0 && !FirstMatchRaces.IsRace(race);
        public static bool Selectable(string race) => FirstMatchRaces.IsRace(race) && (race != MatchSetup.Orc || OrcPlayable);
        public static System.Collections.Generic.List<string> Offered() { var l = new System.Collections.Generic.List<string>(); foreach (var r in Choices) if (FirstMatchRaces.IsRace(r)) l.Add(r); return l; } // the lobby cards (a locked Orc still shows)

        public static string Name(string race) => race == MatchSetup.Orc ? "Orc" : race == FirstMatchRaces.Dwarf ? "Dwarf" : race == FirstMatchRaces.Elf ? "Elf" : race == FirstMatchRaces.Undead ? "Undead" : "Human";
        public static string Opposite(string race) => FirstMatchRaces.Opposite(race); // AI-161p: Human plays Orc, every other race plays Human (unchanged for the two)
        public static string Opponent(MatchSetup s) => s.opponentRace.Length > 0 ? s.opponentRace : Opposite(s.playerRace);

        // Empty when the simulation can start this setup today, otherwise the toast shown instead.
        public static string Support(MatchSetup s) => Soon(s.playerRace) || Soon(s.opponentRace) ? RaceSoonToast : // AI-161p: a Phaser race without rows yet never starts (other unknown ids resolve as before)
            s.playerRace == MatchSetup.Orc && !OrcPlayable ? OrcSoonToast : Opponent(s) == s.playerRace && !MirrorPlayable ? MirrorSoonToast : "";

        // The one place a match start passes through. AI-093 step 4: the Simulation starts the chosen setup (races and difficulty).
        // AI-106 (D-105-06): the settings travel as a separate argument; NewMatch stores Resolve(settings). Null = Defaults().
        public static MatchState Start(MatchSetup s, out string toast) => Start(s, null, out toast);
        public static MatchState Start(MatchSetup s, MatchSettings settings, out string toast)
        {
            s = FirstMatchOrcShowcase.SeatOverride(s); // AI-319: dev-only ?seat=
            toast = Support(s);
            s.standardKit = true; // AI-301i: every normal match carries the Standard kit
            return toast.Length > 0 ? null : FirstMatchSimulation.NewMatch(s, settings);
        }

        public static MatchState StartPractice() => FirstMatchSimulation.NewPractice();

        // AI-093 step 4: "Easy" | "Normal" | "Hard"; "Orc vs Human  ·  Hard" for the Resume line and the result screen.
        public static string DifficultyName(string d) => d == MatchSetup.Easy ? "Easy" : d == MatchSetup.Hard ? "Hard" : "Normal";
        public static string Matchup(MatchSetup s) => Name(s.playerRace) + " vs " + Name(Opponent(s)) + "  ·  " + DifficultyName(s.difficulty);

        // The menu choice that replays a started match: the default opponent is stored as "" (the AI-092 canonical form).
        public static MatchSetup ChoiceOf(MatchSetup started)
        {
            var r = FirstMatchRaces.Resolve(started);
            return new MatchSetup { playerRace = r.playerRace, opponentRace = r.opponentRace == Opposite(r.playerRace) ? MatchSetup.DefaultOpponent : r.opponentRace, difficulty = r.difficulty, computerStyle = r.computerStyle };
        }

        public static MatchSetup Load(ISetupStore store)
        {
            var s = new MatchSetup { difficulty = "" }; // AI-457: stays empty when nothing is stored
            try { JsonUtility.FromJsonOverwrite(store.Get(Key, "{}"), s); } catch { s = new MatchSetup { difficulty = "" }; }
            if (!FirstMatchRaces.IsRace(s.playerRace)) s.playerRace = MatchSetup.Human; // AI-161p: any registered race (Human and Orc until the race cards land)
            if (s.opponentRace != "" && !FirstMatchRaces.IsRace(s.opponentRace)) s.opponentRace = "";
            if (string.IsNullOrEmpty(s.difficulty)) s.difficulty = MatchSetup.Easy; // AI-457: a new player starts on Easy; a stored choice is kept
            else if (s.difficulty != MatchSetup.Easy && s.difficulty != MatchSetup.Normal && s.difficulty != MatchSetup.Hard) s.difficulty = MatchSetup.Normal;
            if (s.playerRace == MatchSetup.Orc && !OrcPlayable) s.playerRace = MatchSetup.Human;
            s.computerStyle = FirstMatchComputer.StyleId(FirstMatchComputer.StyleFrom(s.computerStyle)); // AI-136: unknown = Balanced
            if (s.opponentRace == s.playerRace && !MirrorPlayable) s.opponentRace = ""; // AI-208: a stored mirror falls back to the default opponent
            return s;
        }

        public static void Store(ISetupStore store, MatchSetup s) => store.Set(Key, JsonUtility.ToJson(s));

        // The preference stores the last saved form and the bank rows the player set explicitly.
        // Only the bank has map-dependent defaults. Match saves still store the resolved settings alone.
        public const string SettingsKey = "AshAndIron.Setup.MatchSettings", SettingsResetToast = "Saved settings were invalid and have been reset.";
        [System.Serializable]
        sealed class SettingsPreference
        {
            public MatchSettings settings;
            public int bankOverrides;
        }

        public static MatchSettings LoadSettings(ISetupStore store, out bool reset, out int bankOverrides)
        {
            reset = false; bankOverrides = 0; var raw = store.Get(SettingsKey, "");
            if (string.IsNullOrEmpty(raw)) return FirstMatchSettings.Defaults();
            MatchSettings m = null;
            SettingsPreference preference = null;
            try
            {
                // JsonUtility fills a missing nested object with an empty one, so an older flat preference is recognised by its text.
                if (raw.Contains("\"settings\"")) preference = JsonUtility.FromJson<SettingsPreference>(raw);
                m = preference?.settings;
                if (m == null)
                {
                    m = FirstMatchSettings.Defaults();
                    JsonUtility.FromJsonOverwrite(raw, m);
                }
            }
            catch { m = null; }
            reset = m == null || FirstMatchSettings.Validate(m, out _).Length > 0;
            var resolved = FirstMatchSettings.Resolve(m);
            bankOverrides = preference?.settings != null ? preference.bankOverrides & 7
                : BankOverrides(resolved, FirstMatchSettings.Defaults());
            // Legacy preferences pinned the map to First Land. MapKey owns the selected map.
            resolved.map = FirstMatchSettings.FirstLand;
            return resolved;
        }

        // The map choice is stored apart from the settings preference.
        public const string MapKey = "AshAndIron.Setup.Map", DefaultMap = FirstMatchSettings.AshfordOriginal;
        public static readonly string[] Maps = FirstMatchMaps.Selectable; // AI-162: the six selectable maps
        public static string ShortName(string map) => map == FirstMatchSettings.AshfordOriginal ? "Ashford Classic" : map == FirstMatchSettings.AshfordExpanded ? "Ashford Expanded" : FirstMatchSettings.MapName(map);
        // AI-270: First Land starts 2 soldiers against 1, so an online room never uses it.
        public static MatchSettings OnlineSettings(string mapId, MatchSettings chosen) => mapId == FirstMatchSettings.FirstLand ? SkirmishFor(DefaultMap) : chosen;
        public static MatchSettings SkirmishFor(string map) { var m = FirstMatchSettings.SkirmishDefaults(); m.map = map; return m; }
        public static string MapError(string map) => map == FirstMatchSettings.FirstLand ? "" : FirstMatchSettings.Validate(SkirmishFor(map), out _);
        public static string LoadMap(ISetupStore store)
        {
            // AI-381: the default map is Ashford Classic. First Land runs the old fixed AI-009 script (2-unit waves, 3 workers, no scout); only a skirmish map runs FirstMatchComputer (the AI-373 escalation).
            var id = store.Get(MapKey, DefaultMap);
            return System.Array.IndexOf(Maps, id) >= 0 && MapError(id).Length == 0 ? id : DefaultMap;
        }
        public static void StoreMap(ISetupStore store, string map) => store.Set(MapKey, map);

        public static MatchSettings DefaultsFor(string map) =>
            map == FirstMatchSettings.FirstLand ? FirstMatchSettings.Defaults() : SkirmishFor(map);

        public static MatchSettings SettingsForMap(string map, MatchSettings settings, int bankOverrides)
        {
            var result = DefaultsFor(map);
            result.populationCap = settings.populationCap;
            result.stock = (int[])settings.stock.Clone();
            result.workers = (int[])settings.workers.Clone();
            result.progression = settings.progression;
            for (int i = 0; i < result.starting.Length; i++)
                if ((bankOverrides & (1 << i)) != 0) result.starting[i] = settings.starting[i];
            return result;
        }

        public static int BankOverrides(MatchSettings settings, MatchSettings defaults)
        {
            int rows = 0;
            for (int i = 0; i < settings.starting.Length; i++)
                if (settings.starting[i] != defaults.starting[i]) rows |= 1 << i;
            return rows;
        }

        public static void StoreSettings(ISetupStore store, MatchSettings m, int bankOverrides)
        {
            var settings = FirstMatchSettings.Resolve(m);
            settings.map = FirstMatchSettings.FirstLand;
            store.Set(SettingsKey, JsonUtility.ToJson(new SettingsPreference { settings = settings, bankOverrides = bankOverrides }));
        }
    }
}
