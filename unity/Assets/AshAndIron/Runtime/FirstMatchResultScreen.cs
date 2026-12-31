using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // Human and Orc are the seat columns: Human = seat 0 (the player), Orc = seat 1 (the computer), whatever their races.
    public struct ResultRow { public string Label; public int Human, Orc; }

    public struct ResultLayout
    {
        public Rect Title, Detail, Time, Header, Note, PlayAgain, Menu, Easier, Rematch, RematchNote, CancelRematch, RematchDead;
        public Rect[] Rows;
        public Rect Medal0, Medal1, Medal2, GoalLine, Art, Verdict; // AI-472
        public Rect Panel; // AI-488: the offline end screen's frame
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
            if (s.outcomeReason == MatchRejoin.Missed) return MatchRejoin.MissedText; // AI-482
            if (s.outcomeReason == MatchRejoin.Away) return MatchRejoin.AwayText;
            if (s.outcomeReason == "mismatch") return "The two games no longer match. This match has no result."; // AI-470
            if (s.outcomeReason == "left") return "You left the match. It has no result.";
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
        public static string Headline(MatchState s) => AwayTooLong(s) ? "MATCH MISSED" : s.outcomeReason == "connection_lost" || Untrusted(s) ? "NO RESULT" : s.outcome.ToUpperInvariant();
        // AI-470: an end that is not the game's: the two games differ, or this player left a match that had stopped. No rematch is offered.
        public static bool Untrusted(MatchState s) => s.outcomeReason == "mismatch" || s.outcomeReason == "left" || AwayTooLong(s);
        public static bool AwayTooLong(MatchState s) => s.outcomeReason == MatchRejoin.Missed || s.outcomeReason == MatchRejoin.Away; // AI-482: the seat was lost by staying away

        // The column header of a seat: its race name ("HUMAN" / "ORC").
        public static string Column(MatchState s, int team) => FirstMatchSetup.Name(FirstMatchRaces.RaceOf(s, team)).ToUpperInvariant();

        // AI-457: the match time as m:ss (20 ticks a second), the personal best and the easier level offered after a solo loss.
        public static string MatchTime(int ticks) { int s = Mathf.Max(0, ticks) / 20; return s / 60 + ":" + (s % 60).ToString("00"); }
        public static string EasierThan(string difficulty) => difficulty == MatchSetup.Hard ? MatchSetup.Normal : difficulty == MatchSetup.Normal ? MatchSetup.Easy : null;
        public static string EasierLabel(string difficulty) => "PLAY AGAIN ON " + FirstMatchSetup.DifficultyName(difficulty).ToUpperInvariant();

        // The fastest solo win in ticks per map and difficulty, on this device only. Missing or broken data reads as none (0).
        public static string BestKey(string map, string difficulty) => "AshAndIron.Best." + map + "." + difficulty;
        public static int Best(ISetupStore store, string map, string difficulty) => int.TryParse(store.Get(BestKey(map, difficulty), ""), out var t) && t > 0 ? t : 0;

        // The time line of an ended match. A solo win under standard match settings can set the best; changed settings show the time only.
        // True in `record` once the stored best is this match's time.
        public static string TimeLine(ISetupStore store, MatchState s, bool online, out bool record)
        {
            record = false; var line = "Time " + MatchTime(s.tick);
            if (online || FirstMatchGoal.Practice.Applies(s)) return line;
            var settings = FirstMatchSettings.SettingsOf(s);
            if (MatchSettingsForm.IsCustom(settings)) return line;
            var difficulty = FirstMatchRaces.SetupOf(s).difficulty;
            int best = Best(store, settings.map, difficulty);
            if (s.outcome == "Victory" && s.tick > 0 && (best == 0 || s.tick < best)) { store.Set(BestKey(settings.map, difficulty), s.tick.ToString()); record = true; return line + "  ·  New best!"; }
            return best > 0 ? line + "  ·  Best win " + MatchTime(best) : line;
        }

        public static bool OffersRematch(RematchStatus status) => status == RematchStatus.Ready || status == RematchStatus.Requested;

        public static string RematchText(RematchStatus status) => status switch
        {
            RematchStatus.Waiting => "Waiting for your opponent",
            RematchStatus.Requested => "Your opponent wants a rematch",
            RematchStatus.Starting => "Starting rematch…",
            RematchStatus.Failed => "Could not start the rematch",
            RematchStatus.OpponentLeft => "Your opponent left",
            RematchStatus.ConnectionLost => "Connection lost",
            _ => ""
        };
        public static ResultLayout Compute(HudLayout h, bool online = false, RematchStatus rematch = RematchStatus.Unavailable, bool easier = false,
            int medals = 0, bool goalLine = false, bool note = true)
        {
            if (!online)
            {
                var ending = Ending(h, easier, medals, goalLine, note); // AI-472
                if (ending.Panel.yMax <= h.Height - h.InsetB) return ending;
                if (h.Width - h.InsetL - h.InsetR >= 300 * h.UnitsPerCss)
                    return WideEnding(h, easier, medals, goalLine, note);
                float innerWidth = h.Width - h.InsetL - h.InsetR, compactWidth = Mathf.Min(innerWidth - 24, h.Wide(420));
                float compactControl = Mathf.Max(h.ControlH, 48 * h.UnitsPerCss);
                return CompactResult(h, h.InsetL + (innerWidth - compactWidth) * .5f, compactWidth,
                    FirstMatchHud.FontUnits(h.CssScale), compactControl, RematchStatus.Unavailable, false, easier);
            }
            var l = new ResultLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), rowH = Mathf.Max(28f, fu * 1.9f);
            float inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 24, h.Wide(460)), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + 12;
            l.Title = new Rect(x, y, w, fu * 2.6f); y = l.Title.yMax;
            l.Detail = new Rect(x, y, w, fu * 3.2f); y = l.Detail.yMax; // AI-093 step 4: two lines (matchup and difficulty, then the fallen hall)
            l.Time = new Rect(x, y, w, fu * 1.6f); y = l.Time.yMax + 8; // AI-457
            l.Header = new Rect(x, y, w, rowH); y = l.Header.yMax;
            l.Rows = new Rect[8];
            for (int i = 0; i < 8; i++) { l.Rows[i] = new Rect(x, y, w, rowH); y = l.Rows[i].yMax; }
            float control = Mathf.Max(h.ControlH, 48f * h.UnitsPerCss);
            bool waiting = rematch == RematchStatus.Waiting;
            bool dead = waiting || rematch == RematchStatus.Starting;
            y = l.Rows[7].yMax + 12;
            // AI-514: three slots that are the same in every state, so nothing moves under a second tap: REMATCH (dead while waiting),
            // then CANCEL or the note, then BACK TO MENU.
            float controlsHeight = 3 * control + 8;
            if (y + controlsHeight + 12 > h.Height - h.InsetB)
            {
                l.Header = Rect.zero;
                l.Rows = System.Array.Empty<Rect>();
                y = l.Time.yMax + 8;
                if (y + controlsHeight + 12 > h.Height - h.InsetB)
                    return CompactResult(h, x, w, fu, control, rematch, true);
            }
            var action = new Rect(x, y, w, control); var middle = new Rect(x, action.yMax + 4, w, control);
            if (OffersRematch(rematch)) l.Rematch = action; else if (dead) l.RematchDead = action;
            if (waiting) l.CancelRematch = middle; else if (!dead && RematchText(rematch).Length > 0) l.RematchNote = middle;
            l.Menu = new Rect(x, middle.yMax + 4, w, control);
            l.Bottom = l.Menu.yMax + 12;
            return l;
        }

        // A low window keeps the menu in the same place across all rematch states.
        static ResultLayout CompactResult(HudLayout h, float x, float width, float font, float control, RematchStatus status, bool online, bool easier = false)
        {
            float top = h.InsetT, room = Mathf.Max(0, h.Height - h.InsetB - top), gap = 4 * h.UnitsPerCss;
            float bottom = top + room;
            float height = Mathf.Min(control, room);
            float menuY = bottom - height;
            bool beside = online && width >= 360 * h.UnitsPerCss;
            float column = (width - 2 * gap) / 3;
            var l = new ResultLayout
            {
                Menu = beside ? new Rect(x + 2 * (column + gap), menuY, column, height) : new Rect(x, menuY, width, height),
                Rows = System.Array.Empty<Rect>(),
                Bottom = bottom
            };
            float contentBottom = menuY;
            if (!online && width >= 240 * h.UnitsPerCss)
            {
                float buttonWidth = (width - gap) / 2;
                l.PlayAgain = new Rect(x, menuY, buttonWidth, height);
                l.Menu = new Rect(l.PlayAgain.xMax + gap, menuY, buttonWidth, height);
            }
            if (!online && easier)
            {
                contentBottom = menuY - gap - control;
                l.Easier = new Rect(x, contentBottom, width, control);
            }
            if (online && room >= control && (beside || menuY - top >= control + gap))
            {
                float y = beside ? menuY : menuY - gap - control;
                float actionWidth = beside ? column : (width - gap) / 2;
                var action = new Rect(x, y, actionWidth, height);
                var middle = new Rect(action.xMax + gap, y, actionWidth, height);
                if (OffersRematch(status)) l.Rematch = action;
                else if (status == RematchStatus.Waiting || status == RematchStatus.Starting) l.RematchDead = action;
                if (status == RematchStatus.Waiting) l.CancelRematch = middle;
                else if (status != RematchStatus.Starting && RematchText(status).Length > 0) l.RematchNote = middle;
                contentBottom = y;
            }
            float textRoom = contentBottom - top - gap;
            if (textRoom >= font * 2.6f)
            {
                l.Title = new Rect(x, top, width, font * 2.6f);
                if (textRoom >= font * 5.8f) l.Detail = new Rect(x, l.Title.yMax, width, font * 3.2f);
                if (textRoom >= font * 7.4f) l.Time = new Rect(x, l.Detail.yMax, width, font * 1.6f);
            }
            l.Panel = new Rect(x, top, width, room);
            return l;
        }

        // AI-472: the offline end screen as an ending, centred: the word, the hero, what decided it, medals, the next goal, the buttons,
        // and under them a small table. The hero picture and the table rows give up height when the screen is short.
        static ResultLayout Ending(HudLayout h, bool third, int medals, bool goalLine, bool note)
        {
            var l = new ResultLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), control = Mathf.Max(h.ControlH, 48f * h.UnitsPerCss);
            float inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 24, h.Wide(420)), x = h.InsetL + (inner - w) * .5f, room = h.Height - h.InsetT - h.InsetB - 20;
            float titleH = fu * 2.55f, verdictH = fu * 2.6f + 1, smallH = fu * 1.45f, medalH = medals > 0 ? fu * 5f + 6 : 0, lineH = goalLine ? fu * 1.5f : 0;
            float buttonsH = 8 + control + (third ? 8 + control : 0), noteH = note ? fu * 2.6f : 0, rowFull = fu * 1.45f, rowLeast = fu * 1.15f, artLeast = 48, artMost = 150;
            float fixedH = titleH + verdictH + 2 * smallH + medalH + lineH + buttonsH + noteH + 10;
            float row = Mathf.Clamp((room - fixedH - artLeast) / 9f, rowLeast, rowFull), art = Mathf.Clamp(room - fixedH - 9 * row, artLeast, artMost);
            float total = fixedH + art + 9 * row, y = h.InsetT + 10 + Mathf.Max(0, (room - total) * .5f);
            l.Title = new Rect(x, y, w, titleH); y += titleH;
            l.Art = new Rect(x, y, w, art); y += art;
            l.Verdict = new Rect(x, y, w, verdictH); y += verdictH;
            l.Detail = new Rect(x, y, w, smallH); y += smallH;
            l.Time = new Rect(x, y, w, smallH); y += smallH;
            if (medals > 0)
            {
                float mw = (w - 16) / 3f, mx = x + (w - medals * mw - (medals - 1) * 8) * .5f; y += 4;
                l.Medal0 = new Rect(mx, y, mw, fu * 5f);
                if (medals > 1) l.Medal1 = new Rect(mx + mw + 8, y, mw, fu * 5f);
                if (medals > 2) l.Medal2 = new Rect(mx + 2 * (mw + 8), y, mw, fu * 5f);
                y += fu * 5f + 2;
            }
            if (goalLine) { l.GoalLine = new Rect(x, y, w, lineH); y += lineH; }
            y += 8; float bw = (w - 8) / 2f;
            l.PlayAgain = new Rect(x, y, bw, control); l.Menu = new Rect(x + bw + 8, y, bw, control); y += control;
            if (third) { y += 8; l.Easier = new Rect(x, y, w, control); y += control; }
            if (note) { l.Note = new Rect(x, y + 2, w, noteH - 2); y += noteH; }
            y += 10;
            l.Header = new Rect(x, y, w, row); y += row;
            l.Rows = new Rect[8];
            for (int i = 0; i < 8; i++) { l.Rows[i] = new Rect(x, y, w, row); y += row; }
            l.Bottom = y + 6;
            l.Panel = new Rect(x - 10, l.Title.y - 6, w + 20, l.Bottom - l.Title.y + 6);
            return h.ShortWide && l.Bottom > h.Height - h.InsetB ? WideEnding(h, third, medals, goalLine, note) : l;
        }

        // AI-488: the word, what decided it and the buttons at the left, the medals and the table at the right.
        static ResultLayout WideEnding(HudLayout h, bool third, int medals, bool goalLine, bool note)
        {
            var l = new ResultLayout();
            float u = h.UnitsPerCss, fu = FirstMatchHud.FontUnits(h.CssScale), control = Mathf.Max(h.ControlH, 48f * h.UnitsPerCss), inner = h.Width - h.InsetL - h.InsetR;
            float pw = Mathf.Min(inner - 36 * u, 700 * u), x = h.InsetL + (inner - pw) * .5f, g = 16 * u, col = (pw - g) * .5f, rx = x + col + g;
            float top = h.InsetT + 8 * u, bottom = h.Height - h.InsetB - 8 * u, room = bottom - top;
            float titleH = fu * 2.3f, verdictH = fu * 2.6f + 1, smallH = fu * 1.3f, buttonsH = control + (third ? vgap(u) + control : 0);
            float art = Mathf.Clamp(room - titleH - verdictH - 2 * smallH - buttonsH - vgap(u), 0, 90 * u);
            float y = top + Mathf.Max(0, (room - (titleH + art + verdictH + 2 * smallH + vgap(u) + buttonsH)) * .5f);
            l.Title = new Rect(x, y, col, titleH); y += titleH;
            l.Art = new Rect(x, y, col, art); y += art;
            l.Verdict = new Rect(x, y, col, verdictH); y += verdictH;
            l.Detail = new Rect(x, y, col, smallH); y += smallH;
            l.Time = new Rect(x, y, col, smallH); y += smallH + vgap(u);
            float bw = (col - 8) / 2f;
            l.PlayAgain = new Rect(x, y, bw, control); l.Menu = new Rect(x + bw + 8, y, bw, control);
            if (third) l.Easier = new Rect(x, y + control + vgap(u), col, control);
            float medalH = medals > 0 ? fu * 4.4f : 0, lineH = goalLine ? fu * 1.5f : 0, noteH = note ? fu * 2.6f : 0;
            float row = Mathf.Min(fu * 1.45f, (room - medalH - lineH - noteH) / 9f), ry = top + Mathf.Max(0, (room - medalH - lineH - noteH - 9 * row) * .5f);
            if (medals > 0)
            {
                float mw = (col - 16) / 3f, mx = rx + (col - medals * mw - (medals - 1) * 8) * .5f;
                l.Medal0 = new Rect(mx, ry, mw, medalH);
                if (medals > 1) l.Medal1 = new Rect(mx + mw + 8, ry, mw, medalH);
                if (medals > 2) l.Medal2 = new Rect(mx + 2 * (mw + 8), ry, mw, medalH);
                ry += medalH;
            }
            if (goalLine) { l.GoalLine = new Rect(rx, ry, col, lineH); ry += lineH; }
            l.Header = new Rect(rx, ry, col, row); ry += row;
            l.Rows = new Rect[8];
            for (int i = 0; i < 8; i++) { l.Rows[i] = new Rect(rx, ry, col, row); ry += row; }
            if (note) l.Note = new Rect(rx, ry + 2, col, noteH - 2);
            l.Bottom = bottom;
            l.Panel = new Rect(x - 10, top - 4 * u, pw + 20, room + 8 * u);
            return l;
        }
        static float vgap(float u) => 6 * u; // between the end screen's rows

        // AI-472: the one line on what decided the match, from the statistics and the units alive at the end.
        public static string Verdict(MatchState s)
        {
            if (s.outcomeReason.Length > 0 && (s.outcomeReason == "surrender" || s.outcomeReason == "connection_lost" || s.outcomeReason == "opponent_left")) return Reason(s);
            var mine = FirstMatchStats.Read(s, 0); var theirs = FirstMatchStats.Read(s, 1); string at = MatchTime(s.tick);
            bool won = s.outcome == "Victory";
            if (!won && s.outcome != "Defeat") return Reason(s);
            if (mine.SinceTick > 0) return Reason(s); // counted only from a later tick
            if (won)
            {
                if (mine.EnemiesKilled >= 5 && mine.EnemiesKilled >= 2 * mine.UnitsLost) return "You beat " + mine.EnemiesKilled + " of them and lost " + mine.UnitsLost + ".";
                if (mine.Army >= 4 && mine.Army >= 2 * theirs.Army) return "You had " + mine.Army + " soldiers, they had " + theirs.Army + ".";
                return "Your army destroyed the enemy base in " + at + ".";
            }
            if (theirs.Army >= 4 && theirs.Army >= 2 * mine.Army) return "They had " + theirs.Army + " soldiers, you had " + mine.Army + ".";
            if (mine.UnitsLost >= 5 && mine.UnitsLost >= 2 * mine.EnemiesKilled) return "You lost " + mine.UnitsLost + " units and beat " + mine.EnemiesKilled + ".";
            int got = mine.Gold + mine.Wood + mine.Stone, they = theirs.Gold + theirs.Wood + theirs.Stone;
            if (they >= 1000 && they >= 2 * got) return "They gathered twice as much as you.";
            return "Their army destroyed your base in " + at + ".";
        }
    }
}
