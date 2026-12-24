using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // Human and Orc are the seat columns: Human = seat 0 (the player), Orc = seat 1 (the computer), whatever their races.
    public struct ResultRow { public string Label; public int Human, Orc; }

    public struct ResultLayout
    {
        public Rect Title, Detail, Header, Note, PlayAgain, Menu;
        public Rect[] Rows;
        public float Bottom;
    }

    // AI-092: end-of-match screen. Rows come straight from FirstMatchStats.Read (AI-080); one column per side.
    public static class FirstMatchResultScreen
    {
        public static ResultRow[] Rows(MatchState s)
        {
            var a = FirstMatchStats.Read(s, 0); var b = FirstMatchStats.Read(s, 1);
            return new[]
            {
                new ResultRow { Label = "Gold gathered", Human = a.Gold, Orc = b.Gold },
                new ResultRow { Label = "Wood gathered", Human = a.Wood, Orc = b.Wood },
                new ResultRow { Label = "Stone gathered", Human = a.Stone, Orc = b.Stone },
                new ResultRow { Label = "Units trained", Human = a.UnitsTrained, Orc = b.UnitsTrained },
                new ResultRow { Label = "Kills", Human = a.EnemiesKilled, Orc = b.EnemiesKilled },
                new ResultRow { Label = "Losses", Human = a.UnitsLost, Orc = b.UnitsLost },
                new ResultRow { Label = "Buildings built", Human = a.BuildingsBuilt, Orc = b.BuildingsBuilt },
                new ResultRow { Label = "Buildings razed", Human = a.BuildingsRazed, Orc = b.BuildingsRazed },
            };
        }

        // Empty when counting started at tick 0; otherwise the stats cover only the part of the match after that tick.
        public static string PartialNote(MatchState s)
        {
            int since = FirstMatchStats.Read(s, 0).SinceTick;
            return since > 0 ? "Partial: counted from tick " + since + " (older save)." : "";
        }

        public static string Detail(string outcome) => outcome == "Victory" ? "The Orc Hall has fallen." : outcome == "Defeat" ? "Your Town Hall has fallen." : "Both headquarters fell.";

        // AI-093 step 4: two lines from the ended match itself. "Orc vs Human  ·  Hard" and the fallen headquarters by race
        // ("The Town Hall has fallen." / "Your Great Hall has fallen.").
        // AI-270: an online match has no difficulty.
        public static string Detail(MatchState s, bool online = false)
        {
            var setup = FirstMatchRaces.SetupOf(s);
            return (online ? FirstMatchSetup.Name(setup.playerRace) + " vs " + FirstMatchSetup.Name(setup.opponentRace) : FirstMatchSetup.Matchup(setup)) + "\n" + Reason(s);
        }

        // AI-270: why the match ended, in plain words.
        public static string Reason(MatchState s)
        {
            var setup = FirstMatchRaces.SetupOf(s); string o = s.outcome;
            if (s.outcomeReason == "opponent_left") return "Your opponent left the match.";
            if (s.outcomeReason == "connection_lost") return "Connection lost. The match has no result.";
            if (s.outcomeReason == "surrender")
            {
                if (o == "Victory") return "Your opponent surrendered.";
                if (o == "Defeat") return "You surrendered.";
                bool both = s.units.Exists(u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u)) && s.units.Exists(u => u.team == 1 && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
                return both ? "Both players surrendered." : "One side surrendered as the other's headquarters fell.";
            }
            return o == "Victory" ? "The " + FirstMatchRaces.Kind(setup.opponentRace, Role.Headquarters) + " has fallen." : o == "Defeat" ? "Your " + FirstMatchRaces.Kind(setup.playerRace, Role.Headquarters) + " has fallen." : Detail(o);
        }

        // The headline: a lost connection is no result, not a draw.
        public static string Headline(MatchState s) => s.outcomeReason == "connection_lost" ? "NO RESULT" : s.outcome.ToUpperInvariant();

        // The column header of a seat: its race name ("HUMAN" / "ORC").
        public static string Column(MatchState s, int team) => FirstMatchSetup.Name(FirstMatchRaces.RaceOf(s, team)).ToUpperInvariant();

        // AI-270: online has one wide BACK TO MENU. AI-429: the statistics table stands above it, except on a screen too low for both.
        public static ResultLayout Compute(HudLayout h, bool online = false)
        {
            var l = new ResultLayout();
            float fu = FirstMatchHud.FontUnits(h.Scale), rowH = Mathf.Max(28f, fu * 1.9f);
            float inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 24, 460), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + 12;
            l.Title = new Rect(x, y, w, fu * 2.6f); y = l.Title.yMax;
            l.Detail = new Rect(x, y, w, fu * 3.2f); y = l.Detail.yMax + 8; // AI-093 step 4: two lines (matchup and difficulty, then the fallen hall)
            l.Header = new Rect(x, y, w, rowH); y = l.Header.yMax;
            l.Rows = new Rect[8];
            for (int i = 0; i < 8; i++) { l.Rows[i] = new Rect(x, y, w, rowH); y = l.Rows[i].yMax; }
            l.Note = new Rect(x, y + 4, w, fu * 2.6f); y = l.Note.yMax + 8;
            float bw = (w - 8) / 2f;
            l.PlayAgain = new Rect(x, y, bw, h.ControlH); l.Menu = new Rect(x + bw + 8, y, bw, h.ControlH);
            if (online)
            {
                l.Note = l.PlayAgain = Rect.zero; l.Menu = new Rect(x, l.Rows[7].yMax + 12, w, h.ControlH);
                if (l.Menu.yMax + 12 > h.Height - h.InsetB) { l.Header = Rect.zero; l.Rows = new Rect[0]; l.Menu.y = l.Detail.yMax + 16; }
            }
            l.Bottom = l.Menu.yMax + 12;
            return l;
        }
    }
}
