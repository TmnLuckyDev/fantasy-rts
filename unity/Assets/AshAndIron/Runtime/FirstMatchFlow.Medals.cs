using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-472: medals on the result screen, their marks on the race cards and the list opened from the lobby header.
    public sealed partial class FirstMatchFlow
    {
        public bool MedalsVisible;
        MedalRecord medals;
        MatchState medalled; MatchMedals matchMedals;
        public MedalRecord Medals => medals ?? (medals = FirstMatchMedals.Load(store));

        // Recorded once per ended match, however often the screen is drawn.
        public MatchMedals MedalsFor(MatchState s)
        {
            if (!ReferenceEquals(medalled, s))
            {
                medalled = s; matchMedals = FirstMatchMedals.Earn(Medals, s, OnlineMatch);
                if (!OnlineMatch && s != null && s.outcome == "Victory") FirstMatchMedals.Save(store, Medals);
                Debug.Log("AI472_MEDALS shown=" + matchMedals.Shown.Count + " total=" + Medals.Count);
            }
            return matchMedals;
        }

        // The goal button: standard rules on the goal's map, the goal's race and difficulty, then the PLAY path.
        public bool PlayGoal(float now)
        {
            var s = getState(); var goal = s == null ? null : MedalsFor(s).Goal;
            if (goal == null || goal.Button == null || now < lockUntil) return false;
            Choice = FirstMatchSetup.ChoiceOf(FirstMatchRaces.SetupOf(s)); Choice.playerRace = goal.Race; Choice.difficulty = FirstMatchMedals.DifficultyOf(goal.Level);
            if (Choice.opponentRace == Choice.playerRace && !FirstMatchSetup.MirrorPlayable) Choice.opponentRace = "";
            FirstMatchSetup.Store(store, Choice);
            MapId = goal.Map; FirstMatchSetup.StoreMap(store, MapId);
            againSettings = FirstMatchSetup.DefaultsFor(MapId);
            Debug.Log("AI472_GOAL race=" + goal.Race + " difficulty=" + Choice.difficulty + " map=" + MapId);
            try { return Play(now); } finally { againSettings = null; }
        }

        public bool OpenMedals(float now)
        {
            if (!SetupVisible || ConfirmVisible || MedalsVisible || !Accept(now)) return false;
            MedalsVisible = true; ToastText = ""; return true;
        }
        public bool CloseMedals(float now) { if (!MedalsVisible || !Accept(now)) return false; MedalsVisible = false; return true; }

        static void Icon(Rect r, string key) => GUI.DrawTexture(r, FirstMatchHudIcons.Get(key), ScaleMode.ScaleToFit);

        void DrawMedalMark(Rect raceIcon, string race)
        {
            int level = Medals.Level(race); if (level == 0) return;
            float size = raceIcon.width * .62f;
            Icon(new Rect(raceIcon.xMax - size * .6f, raceIcon.yMax - size * .7f, size, size), level == 1 ? "medal-1" : level == 2 ? "medal-2" : "medal-3");
        }

        static Texture2D medalFill, medalPlate;

        // The lobby header button that opens the list.
        bool MedalButton(Rect r)
        {
            if (medalFill == null) medalFill = Grad(DarkFill, "#1D282B");
            GUI.DrawTexture(r, medalFill, ScaleMode.StretchToFill); Outline(r, new Color(.91f, .74f, .46f), 1);
            float size = Mathf.Min(r.width, r.height) - 8; Icon(new Rect(r.center.x - size * .5f, r.center.y - size * .5f, size, size), "medal-3");
            return GUI.Button(r, GUIContent.none, plain);
        }

        void DrawResultMedals(ResultLayout l, MatchMedals m)
        {
            for (int i = 0; i < m.Shown.Count; i++)
            {
                var medal = m.Shown[i]; var cellRect = i == 0 ? l.Medal0 : i == 1 ? l.Medal1 : l.Medal2;
                float size = Mathf.Min(cellRect.width, cellRect.height * .5f);
                var icon = new Rect(cellRect.center.x - size * .5f, cellRect.y + 2, size, size);
                if (medal.New) { Tint(cellRect, new Color(.94f, .75f, .35f, .16f)); Outline(cellRect, new Color(.94f, .75f, .42f), 2); GUI.Label(new Rect(cellRect.x + 4, cellRect.y + 2, icon.x - cellRect.x - 2, size * .6f), "NEW", head); }
                Icon(icon, medal.Icon);
                GUI.Label(new Rect(cellRect.x + 2, icon.yMax, cellRect.width - 4, cellRect.yMax - icon.yMax), medal.Name, info2);
            }
            if (m.Line.Length > 0) GUI.Label(l.GoalLine, m.Line, info2);
        }

        // ---- the offline end screen ----
        public const float EndingSeconds = .45f;
        MatchState ended; float endedAt; string verdict, matchup; Texture endArt; float artAsk; GUIStyle endWord; int endWordSize = -1;

        void DrawEnding(HudLayout h, MatchState state, float now)
        {
            var won = MedalsFor(state); // before the time line, which stores a new best
            if (!ReferenceEquals(ended, state))
            {
                ended = state; endedAt = Time.unscaledTime; endArt = null; artAsk = 0;
                var setup = FirstMatchRaces.SetupOf(state); matchup = FirstMatchSetup.Matchup(setup); verdict = FirstMatchResultScreen.Verdict(state);
            }
            var easier = Easier; var partial = FirstMatchResultScreen.PartialNote(state);
            var l = FirstMatchResultScreen.Compute(h, false, default, easier != null || won.Button != null, won.Shown.Count, won.Line.Length > 0, ToastActive || partial.Length > 0);
            bool victory = state.outcome == "Victory", defeat = state.outcome == "Defeat";
            Frame(new Rect(l.Title.x - 10, l.Title.y - 6, l.Title.width + 20, l.Bottom - l.Title.y + 6), brassTex, panelFill);
            float t = FirstMatchCombatFx.ReducedMotion ? 1f : Mathf.Clamp01((Time.unscaledTime - endedAt) / EndingSeconds), rise = (1f - t) * (1f - t);
            if (endWord == null || endWordSize != styleUnits) { endWordSize = styleUnits; endWord = new GUIStyle(title) { fontSize = styleUnits + 26, clipping = TextClipping.Overflow }; }
            var old = GUI.color; GUI.color = new Color(1, 1, 1, .2f + .8f * t);
            endWord.normal.textColor = victory ? new Color(.97f, .82f, .36f) : defeat ? new Color(.9f, .42f, .32f) : new Color(.8f, .8f, .78f);
            GUI.Label(new Rect(l.Title.x, l.Title.y - 10 * rise, l.Title.width, l.Title.height), FirstMatchResultScreen.Headline(state), endWord);
            // The player's own hero as the match drew it; the painted picture arrives a frame or two later.
            float age = Time.unscaledTime - endedAt;
            if (!(endArt is RenderTexture) && age >= artAsk && age < 5f) // asked a few times a second, not every frame
            {
                artAsk = age + .2f;
                var heroes = state.settings?.heroes;
                var picture = HeroPicture(FirstMatchRaces.RaceOf(state, 0), heroes != null && heroes.Length == 2 ? heroes[0] : 0);
                if (picture != null) endArt = picture;
            }
            if (endArt != null)
            {
                GUI.color = defeat ? new Color(.62f, .58f, .58f, t) : new Color(1, 1, 1, t);
                GUI.DrawTexture(new Rect(l.Art.x, l.Art.y + 24 * rise, l.Art.width, l.Art.height), endArt, ScaleMode.ScaleToFit);
            }
            GUI.color = old;
            GUI.Label(l.Verdict, verdict, dialogTitleWrap);
            GUI.Label(l.Detail, matchup, info2);
            GUI.Label(l.Time, TimeText(state), info2);
            DrawResultMedals(l, won);
            var partialNote = l.Note;
            if (ToastActive) GUI.Box(partialNote, ToastText, toastStyle); else if (partial.Length > 0) GUI.Label(partialNote, partial, info2);
            if (GUI.Button(l.PlayAgain, "PLAY AGAIN", buttonOn)) { PlayAgain(now); return; }
            if (GUI.Button(l.Menu, "BACK TO MENU", button)) { BackToMenu(now); return; }
            if (easier != null) { if (GUI.Button(l.Easier, FirstMatchResultScreen.EasierLabel(easier), button)) { PlayEasier(now); return; } }
            else if (won.Button != null && GUI.Button(l.Easier, won.Button, button)) { PlayGoal(now); return; } // after a win this place offers the goal
            GUI.color = new Color(1, 1, 1, .78f); DrawResultTable(l, state, false); GUI.color = old; // the numbers are there, quietly
        }

        GUIStyle verdictStyle; int verdictSize = -1;
        GUIStyle dialogTitleWrap
        {
            get
            {
                if (verdictStyle == null || verdictSize != styleUnits) { verdictSize = styleUnits; verdictStyle = new GUIStyle(dialogTitle) { fontSize = styleUnits + 1, wordWrap = true, normal = { textColor = new Color(.96f, .9f, .76f) } }; }
                return verdictStyle;
            }
        }

        string medalCount; int medalCounted = -1;
        void DrawMedals(HudLayout h, float now)
        {
            Backdrop(h); var l = FirstMatchMedals.ComputeList(h); var p = l.Panel; var e = Event.current;
            if (e.type == EventType.MouseDown && !p.Contains(e.mousePosition)) { CloseMedals(now); e.Use(); return; }
            if (medalPlate == null) medalPlate = Grad("#263237", "#182326", .97f);
            GUI.DrawTexture(p, medalPlate, ScaleMode.StretchToFill); Outline(p, new Color(.78f, .61f, .41f), 1);
            var r = Medals;
            if (medalCounted != r.Count) { medalCounted = r.Count; medalCount = "Medals  " + medalCounted + "/" + FirstMatchMedals.Total; }
            GUI.Label(l.Title, medalCount, lobbyHeader);
            var first = l.Race(0);
            for (int c = 0; c < 3; c++) GUI.Label(new Rect(l.Column(first, c).x, l.Columns.y, l.Column(first, c).width, l.Columns.height), c == 0 ? "Easy" : c == 1 ? "Normal" : "Hard", lobbyTag);
            GUI.Label(l.Columns, "Win as", head);
            var races = FirstMatchRaces.AllRaceIds;
            for (int i = 0; i < races.Length; i++)
            {
                var row = l.Race(i);
                GUI.Label(row, FirstMatchSetup.Name(races[i]), cell);
                for (int c = 0; c < 3; c++) { var at = l.Column(row, c); Icon(at, r.Level(races[i]) <= c ? "medal-0" : c == 0 ? "medal-1" : c == 1 ? "medal-2" : "medal-3"); }
            }
            GUI.Label(l.Note, "In a won match", head);
            for (int i = 0; i < FirstMatchMedals.Play.Length; i++)
            {
                var row = l.Play(i); string id = FirstMatchMedals.Play[i]; bool has = r.Has(id);
                Icon(new Rect(row.x, row.y, row.height, row.height), has ? PlayIcon(i) : "medal-0");
                var old = GUI.color; if (!has) GUI.color = new Color(1, 1, 1, .6f);
                var text = new Rect(row.x + row.height + 6, row.y, row.width - row.height - 6, row.height);
                GUI.Label(text, FirstMatchMedals.Name(id), has ? head : cell); GUI.Label(text, FirstMatchMedals.Need(id), cellRight);
                GUI.color = old;
            }
            if (GUI.Button(l.Back, FirstMatchSetupScreen.HowBack, button)) CloseMedals(now);
        }

        static string[] playIcons;
        static string PlayIcon(int i)
        {
            if (playIcons == null) { playIcons = new string[FirstMatchMedals.Play.Length]; for (int k = 0; k < playIcons.Length; k++) playIcons[k] = "medal-" + FirstMatchMedals.Play[k]; }
            return playIcons[i];
        }
    }
}
