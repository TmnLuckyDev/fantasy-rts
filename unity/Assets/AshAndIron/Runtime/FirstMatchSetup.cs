using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public interface ISetupStore { string Get(string key, string fallback); void Set(string key, string value); }

    public sealed class PlayerPrefsSetupStore : ISetupStore
    {
        public string Get(string key, string fallback) { try { return PlayerPrefs.GetString(key, fallback); } catch { return fallback; } }
        public void Set(string key, string value) { try { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); } catch { } }
    }

    public sealed class MemorySetupStore : ISetupStore
    {
        readonly System.Collections.Generic.Dictionary<string, string> map = new System.Collections.Generic.Dictionary<string, string>();
        public string Get(string key, string fallback) => map.TryGetValue(key, out var v) ? v : fallback;
        public void Set(string key, string value) => map[key] = value;
    }

    // AI-092: what the menu may say about the stored solo save.
    // AI-093 step 4: Setup is the saved match's own setup (FirstMatchRaces.SetupOf), null when there is no readable save.
    public struct SaveInfo { public bool Valid, Terminal, Corrupt; public int Tick; public long SavedAtTicks; public MatchSetup Setup; }

    public interface ISaveProbe { SaveInfo Peek(); bool Preserve(); }

    public sealed class FileSaveProbe : ISaveProbe
    {
        readonly string path;
        public FileSaveProbe(string path) { this.path = path; }
        public SaveInfo Peek()
        {
            var i = new SaveInfo(); if (!MatchSaveStore.HasAny(path)) return i;
            if (MatchSaveStore.TryLoad(path, out var s, out _)) { i.Valid = true; i.Terminal = s.outcome.Length > 0; i.Tick = s.tick; i.SavedAtTicks = MatchSaveStore.SavedAtTicks(path); i.Setup = FirstMatchRaces.SetupOf(s); }
            else i.Corrupt = true;
            return i;
        }
        public bool Preserve() => MatchSaveStore.PreserveRecovery(path);
    }

    // AI-092: pre-match choice adapter. The choice is the Architect's MatchSetup (AI-093A section 3); never serialized into MatchState.
    public static class FirstMatchSetup
    {
        public const string OrcSoonToast = "Playing as Orc arrives with AI-093", MirrorSoonToast = "Only Human vs Orc starts for now";
        // AI-093 step 4: an Orc player can build, train, gather and fight through the normal UI. Kept as a switch so the locked
        // path stays testable. Mirror matches stay hidden (D-093-04) until AI-095 makes them readable.
        public static bool OrcPlayable = true;
        public static bool MirrorPlayable = false;
        const string Key = "AshAndIron.Setup.MatchSetup";

        public static string Name(string race) => race == MatchSetup.Orc ? "Orc" : "Human";
        public static string Opposite(string race) => race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc;
        public static string Opponent(MatchSetup s) => s.opponentRace.Length > 0 ? s.opponentRace : Opposite(s.playerRace);

        // Empty when the simulation can start this setup today, otherwise the toast shown instead.
        public static string Support(MatchSetup s) => s.playerRace == MatchSetup.Orc && !OrcPlayable ? OrcSoonToast : Opponent(s) == s.playerRace && !MirrorPlayable ? MirrorSoonToast : "";

        // The one place a match start passes through. AI-093 step 4: the Simulation starts the chosen setup (races and difficulty).
        public static MatchState Start(MatchSetup s, out string toast)
        {
            toast = Support(s);
            return toast.Length > 0 ? null : FirstMatchSimulation.NewMatch(s);
        }

        // AI-093 step 4: "Easy" | "Normal" | "Hard"; "Orc vs Human  ·  Hard" for the Resume line and the result screen.
        public static string DifficultyName(string d) => d == MatchSetup.Easy ? "Easy" : d == MatchSetup.Hard ? "Hard" : "Normal";
        public static string Matchup(MatchSetup s) => Name(s.playerRace) + " vs " + Name(Opponent(s)) + "  ·  " + DifficultyName(s.difficulty);

        // The menu choice that replays a started match: the default opponent is stored as "" (the AI-092 canonical form).
        public static MatchSetup ChoiceOf(MatchSetup started)
        {
            var r = FirstMatchRaces.Resolve(started);
            return new MatchSetup { playerRace = r.playerRace, opponentRace = r.opponentRace == Opposite(r.playerRace) ? MatchSetup.DefaultOpponent : r.opponentRace, difficulty = r.difficulty };
        }

        public static MatchSetup Load(ISetupStore store)
        {
            var s = new MatchSetup();
            try { JsonUtility.FromJsonOverwrite(store.Get(Key, "{}"), s); } catch { s = new MatchSetup(); }
            if (s.playerRace != MatchSetup.Human && s.playerRace != MatchSetup.Orc) s.playerRace = MatchSetup.Human;
            if (s.opponentRace != "" && s.opponentRace != MatchSetup.Human && s.opponentRace != MatchSetup.Orc) s.opponentRace = "";
            if (s.difficulty != MatchSetup.Easy && s.difficulty != MatchSetup.Normal && s.difficulty != MatchSetup.Hard) s.difficulty = MatchSetup.Normal;
            if (s.playerRace == MatchSetup.Orc && !OrcPlayable) s.playerRace = MatchSetup.Human;
            return s;
        }

        public static void Store(ISetupStore store, MatchSetup s) => store.Set(Key, JsonUtility.ToJson(s));
    }
}
