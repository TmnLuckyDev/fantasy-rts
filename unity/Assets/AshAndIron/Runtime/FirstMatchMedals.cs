using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-472: medals and the next goal. Presentation and local storage only: it reads an ended match and writes its own
    // versioned record on this device (never the match save, never the simulation). Medals are cosmetic.
    [System.Serializable]
    public sealed class MedalRecord
    {
        public int version = FirstMatchMedals.Version;
        public int[] races = new int[5];                 // by FirstMatchRaces.AllRaceIds: highest difficulty won, 0 none, 1 Easy, 2 Normal, 3 Hard
        public List<string> maps = new List<string>();   // maps with a win
        public List<string> won = new List<string>();    // play-style medal ids

        public bool Has(string id) => won.Contains(id);
        public int Level(string race) { int i = System.Array.IndexOf(FirstMatchRaces.AllRaceIds, race); return i < 0 || i >= races.Length ? 0 : races[i]; }
        public int Count { get { int n = 0; foreach (var level in races) n += level; foreach (var id in FirstMatchMedals.Play) if (won.Contains(id)) n++; return n; } }
    }

    public struct Medal { public string Icon, Name; public bool New; }

    // Text is the loss/no-button line; Button is set when one tap can set up the goal (Race + Level + Map).
    public sealed class NextGoal { public string Text, Button, Race, Map; public int Level; }

    // What the result screen shows for one ended match, worked out once.
    public sealed class MatchMedals
    {
        public readonly List<Medal> Shown = new List<Medal>();
        public string Line = "";   // under the medals: the goal, "+N more" or why there are none
        public NextGoal Goal;
        public string Button => Goal?.Button;
    }

    public static class FirstMatchMedals
    {
        public const int Version = 1, ShownMax = 3, SwiftTicks = 8 * 60 * 20, RazeNeed = 5, ArmyNeed = 30, TravellerNeed = 3;
        public const string Key = "AshAndIron.Medals", CorruptKey = "AshAndIron.Medals.corrupt";
        public const string First = "first", Swift = "swift", Hero = "hero", Unharmed = "unharmed", Razer = "razer", Army = "army", Traveller = "traveller", EveryMap = "everymap";
        public static readonly string[] Play = { First, Swift, Hero, Unharmed, Razer, Army, Traveller, EveryMap };
        public static int Total => FirstMatchRaces.AllRaceIds.Length * 3 + Play.Length;

        public const string CustomLine = "Changed match rules give no medals.", AllLine = "Every medal is yours.";

        public static string Name(string id) => id == First ? "First victory" : id == Swift ? "Swift victory" : id == Hero ? "Hero stands" : id == Unharmed ? "Nothing lost" :
            id == Razer ? "Razer" : id == Army ? "Great army" : id == Traveller ? "Wayfarer" : "Every land";
        public static string Need(string id) => id == First ? "any match" : id == Swift ? "under 8 minutes" : id == Hero ? "hero still alive" : id == Unharmed ? "no building lost" :
            id == Razer ? "raze 5 buildings" : id == Army ? "train 30 soldiers" : id == Traveller ? "3 maps won" : "every map won";

        public static int LevelOf(string difficulty) => difficulty == MatchSetup.Easy ? 1 : difficulty == MatchSetup.Hard ? 3 : 2;
        public static string DifficultyOf(int level) => level <= 1 ? MatchSetup.Easy : level >= 3 ? MatchSetup.Hard : MatchSetup.Normal;
        public static string RaceTitle(string race, int level) => FirstMatchSetup.Name(race) + ", " + FirstMatchSetup.DifficultyName(DifficultyOf(level));

        // Missing or damaged data reads as an empty record; damaged text is kept aside. A record from a newer version is left alone.
        public static MedalRecord Load(ISetupStore store)
        {
            var raw = store.Get(Key, ""); MedalRecord r = null;
            if (!string.IsNullOrEmpty(raw))
            {
                try { r = new MedalRecord { version = 0 }; JsonUtility.FromJsonOverwrite(raw, r); } catch { r = null; }
                if (r == null || r.version < 1) { store.Set(CorruptKey, raw); r = null; }
            }
            if (r == null) r = new MedalRecord();
            var races = new int[FirstMatchRaces.AllRaceIds.Length];
            for (int i = 0; i < races.Length; i++) races[i] = r.races != null && i < r.races.Length ? Mathf.Clamp(r.races[i], 0, 3) : 0;
            r.races = races; if (r.maps == null) r.maps = new List<string>(); if (r.won == null) r.won = new List<string>();
            FromBestTimes(store, r);
            return r;
        }

        public static void Save(ISetupStore store, MedalRecord r) { if (r.version <= Version) store.Set(Key, JsonUtility.ToJson(r)); }

        // AI-457's best times are per map and difficulty, so they prove a win on a map and maybe a fast one, never a race.
        static void FromBestTimes(ISetupStore store, MedalRecord r)
        {
            foreach (var map in FirstMatchSetup.Maps)
                foreach (var difficulty in FirstMatchSetupScreen.Difficulties)
                {
                    int best = FirstMatchResultScreen.Best(store, map, difficulty); if (best <= 0) continue;
                    Add(r.maps, map); Add(r.won, First); if (best < SwiftTicks) Add(r.won, Swift);
                }
            MapMedals(r);
        }

        static void Add(List<string> list, string id) { if (!list.Contains(id)) list.Add(id); }
        static int MapsWon(MedalRecord r) { int n = 0; foreach (var map in FirstMatchSetup.Maps) if (r.maps.Contains(map)) n++; return n; }
        static void MapMedals(MedalRecord r)
        {
            int n = MapsWon(r);
            if (n >= TravellerNeed) Add(r.won, Traveller);
            if (n >= FirstMatchSetup.Maps.Length) Add(r.won, EveryMap);
        }

        public static bool HeroAlive(MatchState s) => FirstMatchSettings.HeroStart(s) && s.units.Exists(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

        // Records an ended solo match and says what the result screen shows. Online matches give nothing.
        public static MatchMedals Earn(MedalRecord r, MatchState s, bool online)
        {
            var result = new MatchMedals();
            if (online || s == null || s.outcome.Length == 0 || FirstMatchGoal.Practice.Applies(s)) return result;
            var settings = FirstMatchSettings.SettingsOf(s);
            if (MatchSettingsForm.IsCustom(settings)) { result.Line = CustomLine; return result; }
            var setup = FirstMatchRaces.SetupOf(s); string race = setup.playerRace; int level = LevelOf(setup.difficulty);
            if (s.outcome != "Victory")
            {
                result.Goal = AfterLoss(r, race, level, settings.map); if (result.Goal == null) result.Line = AllLine; else result.Line = result.Goal.Text;
                return result;
            }
            var stats = FirstMatchStats.Read(s, 0); bool counted = stats.SinceTick == 0;
            var fresh = new List<Medal>(); var again = new List<Medal>();
            int at = System.Array.IndexOf(FirstMatchRaces.AllRaceIds, race);
            if (at >= 0)
            {
                bool isNew = r.races[at] < level; if (isNew) r.races[at] = level;
                (isNew ? fresh : again).Add(new Medal { Icon = "medal-" + level, Name = RaceTitle(race, level), New = isNew });
            }
            void Give(string id, bool earned, bool onlyWhenNew = false)
            {
                if (!earned) return;
                bool isNew = !r.Has(id); if (isNew) r.won.Add(id); else if (onlyWhenNew) return;
                (isNew ? fresh : again).Add(new Medal { Icon = "medal-" + id, Name = Name(id), New = isNew });
            }
            Add(r.maps, settings.map);
            Give(First, true, true);
            Give(EveryMap, MapsWon(r) >= FirstMatchSetup.Maps.Length, true);
            Give(Traveller, MapsWon(r) >= TravellerNeed, true);
            Give(Swift, s.tick > 0 && s.tick < SwiftTicks);
            Give(Hero, HeroAlive(s));
            Give(Unharmed, counted && stats.BuildingsLost == 0);
            Give(Razer, counted && stats.BuildingsRazed >= RazeNeed);
            Give(Army, counted && stats.TroopsTrained >= ArmyNeed);
            foreach (var m in fresh) if (result.Shown.Count < ShownMax) result.Shown.Add(m);
            foreach (var m in again) if (result.Shown.Count < ShownMax) result.Shown.Add(m);
            result.Goal = AfterWin(r, race, settings.map, level, fresh.Count > 0);
            int hidden = fresh.Count - ShownMax;
            if (hidden > 0) result.Line = "+" + hidden + " more new in Medals";
            else if (result.Goal == null) result.Line = AllLine;
            else if (result.Goal.Button == null) result.Line = result.Goal.Text;
            return result;
        }

        static NextGoal RaceGoal(string race, int level, string map, bool button)
        {
            string who = FirstMatchSetup.Name(race), how = FirstMatchSetup.DifficultyName(DifficultyOf(level));
            return new NextGoal { Race = race, Level = level, Map = map, Text = "Next: win as " + who + " on " + how, Button = button ? "NEXT: WIN AS " + who.ToUpperInvariant() + " ON " + how.ToUpperInvariant() : null };
        }

        // The honest aim after a loss: the level one step easier (the button the screen already has), or the next one not yet won.
        public static NextGoal AfterLoss(MedalRecord r, string race, int level, string map)
        {
            int have = r.Level(race), easier = Mathf.Max(1, level - 1);
            if (have >= 3) return AfterWin(r, race, map, level, false, false);
            return RaceGoal(race, have < easier ? easier : have + 1, map, false);
        }

        // After a win that brought something new: the same race one level up. After a repeat: something else still missing first.
        public static NextGoal AfterWin(MedalRecord r, string race, string map, int level, bool gotNew, bool buttons = true)
        {
            var step = r.Level(race) < 3 ? RaceGoal(race, r.Level(race) + 1, map, buttons) : null;
            if (step != null && gotNew) return step;
            var other = PlayGoal(r, race, level, buttons);
            if (step != null) return other ?? step;
            string next = null; int low = 3;
            foreach (var id in FirstMatchRaces.AllRaceIds) if (FirstMatchRaces.IsRace(id) && r.Level(id) < low) { next = id; low = r.Level(id); }
            return next != null ? RaceGoal(next, low + 1, map, buttons) : other;
        }

        static NextGoal PlayGoal(MedalRecord r, string race, int level, bool buttons)
        {
            NextGoal Line(string text) => new NextGoal { Text = "Next: " + text };
            if (!r.Has(Swift)) return Line("win under 8 minutes");
            if (!r.Has(Hero)) return Line("win with your hero alive");
            if (!r.Has(Unharmed)) return Line("win without losing a building");
            if (!r.Has(EveryMap))
                foreach (var map in FirstMatchSetup.Maps)
                    if (!r.maps.Contains(map) && FirstMatchSetup.MapError(map).Length == 0)
                    {
                        string name = FirstMatchSetup.ShortName(map);
                        return new NextGoal { Race = race, Level = level, Map = map, Text = "Next: win on " + name, Button = buttons ? "NEXT: WIN ON " + name.ToUpperInvariant() : null };
                    }
            if (!r.Has(Razer)) return Line("raze 5 buildings and win");
            if (!r.Has(Army)) return Line("train 30 soldiers and win");
            return null;
        }

        // ---- layout of the list screen (HUD layout units); no arrays, so drawing it allocates nothing ----
        public struct ListLayout
        {
            public Rect Panel, Title, Columns, Note, Back; public float RaceY, PlayY, Row, Bottom;
            public Rect Race(int i) => new Rect(Title.x, RaceY + i * Row, Title.width, Row);
            public Rect Play(int i) => new Rect(Title.x, PlayY + i * Row, Title.width, Row);
            // The three difficulty columns of a race row (0 Easy, 1 Normal, 2 Hard).
            public Rect Column(Rect row, int i) { float w = row.width * .22f; return new Rect(row.xMax - (3 - i) * w, row.y, w, row.height); }
        }

        public static ListLayout ComputeList(HudLayout h)
        {
            var l = new ListLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, pad = 12, g = 8;
            float ctl = Mathf.Max(h.ControlH, 48f * h.UnitsPerCss), pw = Mathf.Min(inner - 24, h.Wide(420)), x = h.InsetL + (inner - pw) * .5f, w = pw - 2 * pad;
            float room = h.Height - h.InsetT - h.InsetB - 16, titleH = fu * 2f, lineH = fu * 1.4f, rows = FirstMatchRaces.AllRaceIds.Length + FirstMatchMedals.Play.Length;
            float fixedH = pad + titleH + lineH + g + lineH + g + ctl + pad;
            l.Row = Mathf.Min(fu * 2f, (room - fixedH) / rows);
            float ph = fixedH + rows * l.Row, y = h.InsetT + 8 + Mathf.Max(0, (room - ph) * .5f), x0 = x + pad;
            l.Panel = new Rect(x, y, pw, ph); y += pad;
            l.Title = new Rect(x0, y, w, titleH); y += titleH;
            l.Columns = new Rect(x0, y, w, lineH); y += lineH;
            l.RaceY = y; y += FirstMatchRaces.AllRaceIds.Length * l.Row + g;
            l.Note = new Rect(x0, y, w, lineH); y += lineH;
            l.PlayY = y; y += FirstMatchMedals.Play.Length * l.Row + g;
            l.Back = new Rect(x0, y, w, ctl); l.Bottom = l.Panel.yMax;
            return l;
        }
    }
}
