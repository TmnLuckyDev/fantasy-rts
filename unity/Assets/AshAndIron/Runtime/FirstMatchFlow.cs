using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-092: main menu (setup), replace-save confirmation and result screens, plus the choice they edit.
    // Presentation only; matches start through FirstMatchSetup.Start. Every transition takes an explicit `now` so a double
    // tap inside LockSeconds gives exactly one transition.
    public sealed class FirstMatchFlow
    {
        public const float ToastSeconds = 2.5f, LockSeconds = .35f;
        public static bool Enabled = true;
        public MatchSetup Choice;
        public bool SetupVisible = true, ConfirmVisible, Launching;
        public string ToastText = "";
        readonly ISetupStore store; readonly ISaveProbe probe; readonly Action startNew, resume; readonly Func<MatchState> getState;
        SaveInfo info; bool dirty = true;
        float toastUntil, lockUntil = float.MinValue;

        public FirstMatchFlow(ISetupStore store, ISaveProbe probe, Action startNew, Action resume, Func<MatchState> getState)
        {
            this.store = store; this.probe = probe; this.startNew = startNew; this.resume = resume; this.getState = getState;
            Choice = FirstMatchSetup.Load(store);
        }

        public SaveInfo Info { get { if (dirty) { info = probe.Peek(); dirty = false; } return info; } }
        // A valid, unfinished save: RESUME is offered and replacing it needs confirmation. A finished match is read-only and never resumable.
        public bool HasSave => Info.Valid && !Info.Terminal;
        public bool CanReturn { get { var s = getState(); return SetupVisible && s != null && s.outcome.Length == 0; } }
        public bool ResultVisible { get { var s = getState(); return !SetupVisible && s != null && s.outcome.Length > 0; } }
        public bool Blocking => SetupVisible || ResultVisible || Time.unscaledTime < lockUntil;
        public bool ToastActive => ToastText.Length > 0 && Time.unscaledTime < toastUntil;

        public void Show() { SetupVisible = true; ConfirmVisible = false; ToastText = ""; dirty = true; }
        // While OrcPlayable is off the Orc card only toasts. The computer race stays "Default opponent" (D-093-04).
        public bool SelectPlayer(string race)
        {
            if (race == MatchSetup.Orc && !FirstMatchSetup.OrcPlayable) { Toast(FirstMatchSetup.OrcSoonToast); return false; }
            if (race != MatchSetup.Human && race != MatchSetup.Orc) return false;
            Choice.playerRace = race; FirstMatchSetup.Store(store, Choice); Debug.Log("AI093_SETUP action=player value=" + race); return true;
        }

        // AI-093 step 4 (AI-094): the difficulty row writes Choice.difficulty and stores it with the race.
        public bool SelectDifficulty(string difficulty)
        {
            if (!FirstMatchRaces.IsDifficulty(difficulty)) return false;
            Choice.difficulty = difficulty; FirstMatchSetup.Store(store, Choice); Debug.Log("AI093_SETUP action=difficulty value=" + difficulty); return true;
        }

        // PLAY AGAIN: the ended match's own setup (FirstMatchRaces.SetupOf) becomes the choice, then the PLAY path.
        public bool PlayAgain(float now)
        {
            var s = getState();
            if (s != null) { Choice = FirstMatchSetup.ChoiceOf(FirstMatchRaces.SetupOf(s)); FirstMatchSetup.Store(store, Choice); }
            return Play(now);
        }

        // The Resume line's matchup: the save's own setup when the probe read it, else the current choice.
        public string SaveMatchup => FirstMatchSetup.Matchup(Info.Setup ?? Choice);
        void Toast(string text) { ToastText = text; toastUntil = Time.unscaledTime + ToastSeconds; }
        bool Accept(float now) { if (now < lockUntil) return false; lockUntil = now + LockSeconds; return true; }

        // PLAY and PLAY AGAIN: same setup, one path. Unsupported setups only toast; an unfinished save asks first.
        public bool Play(float now)
        {
            var why = FirstMatchSetup.Support(Choice);
            Debug.Log("AI092_SETUP action=play player=" + Choice.playerRace + " opponent=" + FirstMatchSetup.Opponent(Choice) + " difficulty=" + Choice.difficulty + " supported=" + (why.Length == 0 ? 1 : 0));
            if (why.Length > 0) { Toast(why); return false; }
            if (!Accept(now)) return false;
            if (SetupVisible && HasSave) { ConfirmVisible = true; return true; }
            return Launch();
        }

        public bool Confirm(float now) => ConfirmVisible && Accept(now) && Launch();
        public void CancelConfirm() { if (ConfirmVisible) { Debug.Log("AI092_SETUP action=keep-save"); ConfirmVisible = false; } }

        bool Launch()
        {
            if (Info.Corrupt && !probe.Preserve()) { Toast("Could not preserve invalid saves."); ConfirmVisible = false; return false; }
            var before = getState();
            Launching = true; try { startNew(); } finally { Launching = false; }
            var after = getState(); dirty = true; ConfirmVisible = false;
            if (after == null || ReferenceEquals(before, after)) { Toast("Could not start a new match."); return false; }
            SetupVisible = false; return true;
        }

        public bool Resume(float now)
        {
            if (!HasSave || !Accept(now)) return false;
            Debug.Log("AI092_SETUP action=resume");
            Launching = true; try { resume(); } finally { Launching = false; }
            if (getState() != null) { SetupVisible = false; dirty = true; return true; }
            return false;
        }

        public bool BackToMenu(float now) { if (!Accept(now)) return false; Show(); return true; }

        // Back and Esc close the active dialog first and never reach the battlefield: confirm, then a menu opened over a match,
        // then the result screen (to the menu). On the first menu nothing is left to close.
        public bool Back(float now)
        {
            if (ConfirmVisible) { CancelConfirm(); return true; }
            if (SetupVisible) { if (CanReturn) SetupVisible = false; return true; }
            if (ResultVisible) { Show(); return true; }
            return false;
        }

        // ---- drawing (OnGUI) ----
        static Texture2D white, brassTex, panelFill, insetFill, activeTex, redTex, humanTex, orcTex, darkTex;
        GUIStyle title, label, info2, button, buttonOn, buttonDanger, toastStyle, cardName, cardBlurb, cardState, cell, cellRight, head, headRight, plain, dialogTitle, dialogBody;
        int styleUnits = -1;

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        void EnsureStyles(float scale)
        {
            if (white == null)
            {
                white = Solid(Color.white); brassTex = Solid(new Color(.67f, .43f, .18f)); panelFill = Solid(new Color(.05f, .09f, .1f, .95f)); insetFill = Solid(new Color(.09f, .17f, .18f, 1));
                activeTex = Solid(new Color(.8f, .55f, .2f)); redTex = Solid(new Color(.3f, .09f, .08f, .97f)); humanTex = Solid(new Color(.25f, .45f, .7f)); orcTex = Solid(new Color(.68f, .26f, .15f)); darkTex = Solid(new Color(.07f, .12f, .13f));
            }
            int fu = FirstMatchHud.FontUnits(scale);
            if (title != null && fu == styleUnits) return;
            styleUnits = fu;
            var gold = new Color(.94f, .78f, .48f); var cream = new Color(.96f, .86f, .68f); var pale = new Color(.88f, .92f, .86f);
            GUIStyle L(int size, FontStyle f, Color c, TextAnchor a, bool wrap = false) => new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = f, alignment = a, wordWrap = wrap, clipping = TextClipping.Clip, normal = { textColor = c } };
            title = L(fu + 16, FontStyle.Bold, gold, TextAnchor.MiddleCenter);
#if !UNITY_WEBGL || UNITY_EDITOR
            try { var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman" }, fu + 16); if (serif != null) title.font = serif; } catch { }
#endif
            label = L(fu, FontStyle.Bold, gold, TextAnchor.MiddleLeft); info2 = L(fu, FontStyle.Normal, pale, TextAnchor.UpperCenter, true);
            cardName = L(fu + 4, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter); cardBlurb = L(fu, FontStyle.Normal, cream, TextAnchor.UpperLeft, true); cardState = L(fu, FontStyle.Bold, gold, TextAnchor.MiddleCenter);
            cell = L(fu, FontStyle.Normal, cream, TextAnchor.MiddleLeft); cellRight = L(fu, FontStyle.Bold, cream, TextAnchor.MiddleRight);
            head = L(fu, FontStyle.Bold, gold, TextAnchor.MiddleLeft); headRight = L(fu, FontStyle.Bold, gold, TextAnchor.MiddleRight);
            dialogTitle = L(fu + 4, FontStyle.Bold, gold, TextAnchor.MiddleCenter); dialogBody = L(fu, FontStyle.Normal, pale, TextAnchor.UpperCenter, true);
            button = new GUIStyle(GUI.skin.button) { fontSize = fu, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, padding = new RectOffset(2, 2, 0, 0), normal = { background = Solid(new Color(.12f, .21f, .22f)), textColor = cream }, hover = { background = Solid(new Color(.19f, .31f, .31f)), textColor = Color.white }, active = { background = activeTex, textColor = Color.white } };
            buttonOn = new GUIStyle(button) { fontSize = fu + 2, normal = { background = activeTex, textColor = new Color(.1f, .06f, .02f) }, hover = { background = Solid(new Color(.9f, .64f, .26f)), textColor = Color.black } };
            buttonDanger = new GUIStyle(button) { normal = { background = Solid(new Color(.45f, .14f, .1f)), textColor = Color.white }, hover = { background = Solid(new Color(.6f, .2f, .14f)), textColor = Color.white } };
            toastStyle = new GUIStyle(GUI.skin.box) { fontSize = fu, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { background = redTex, textColor = Color.white } };
            plain = new GUIStyle(GUI.skin.label);
        }

        public bool Draw(HudLayout h, MatchState state, float now)
        {
            var e = Event.current;
            if (e != null && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && Back(now)) e.Use();
            if (!(SetupVisible || ResultVisible)) return false;
            var saved = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(h.Scale, h.Scale, 1)); EnsureStyles(h.Scale);
            if (SetupVisible) DrawSetup(h, now); else DrawResult(h, state, now);
            GUI.matrix = saved; return true;
        }

        void Tint(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }
        void Frame(Rect r, Texture2D edge, Texture2D fill) { GUI.DrawTexture(r, edge); GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), fill); }

        // Original backdrop: dusk sky bands, two ridge silhouettes and a blue and a red banner on the ridge line.
        void Backdrop(HudLayout h)
        {
            int bands = 16;
            for (int i = 0; i < bands; i++) Tint(new Rect(0, h.Height * i / bands, h.Width, h.Height / bands + 1), Color.Lerp(new Color(.04f, .07f, .09f), new Color(.24f, .13f, .09f), Mathf.Pow(i / (float)(bands - 1), 1.6f)));
            Ridge(h, h.Height * .74f, 64, 1.3f, new Color(.07f, .1f, .09f)); Ridge(h, h.Height * .86f, 46, 4.1f, new Color(.04f, .06f, .06f));
            float bx = h.Width * .16f, by = h.Height * .74f;
            Tint(new Rect(bx, by - 54, 3, 54), new Color(.3f, .24f, .18f)); Tint(new Rect(bx + 3, by - 54, 22, 14), new Color(.25f, .45f, .7f));
            bx = h.Width * .84f; Tint(new Rect(bx, by - 54, 3, 54), new Color(.3f, .24f, .18f)); Tint(new Rect(bx - 22, by - 54, 22, 14), new Color(.68f, .26f, .15f));
        }

        void Ridge(HudLayout h, float baseY, float amp, float seed, Color c)
        {
            for (float x = 0; x < h.Width; x += 12)
            {
                float k = x / 12f, top = baseY - amp * (.5f + .5f * Mathf.Sin(k * .7f + seed) * Mathf.Sin(k * .23f + seed * 2));
                Tint(new Rect(x, top, 13, h.Height - top), c);
            }
        }

        void DrawSetup(HudLayout h, float now)
        {
            Backdrop(h); var l = FirstMatchSetupScreen.Compute(h, HasSave, CanReturn);
            Frame(l.Panel, brassTex, panelFill);
            var en = GUI.enabled; if (ConfirmVisible) GUI.enabled = false;
            Tint(new Rect(l.Title.x + 30, l.Title.y + 1, l.Title.width - 60, 2), new Color(.67f, .43f, .18f));
            GUI.Label(l.Title, "ASH & IRON", title);
            GUI.Label(l.PlayerLabel, "YOUR RACE", label);
            for (int i = 0; i < 2; i++)
            {
                var r = l.Cards[i]; string race = i == 0 ? MatchSetup.Human : MatchSetup.Orc; bool on = Choice.playerRace == race, locked = race == MatchSetup.Orc && !FirstMatchSetup.OrcPlayable;
                Frame(r, on ? activeTex : brassTex, insetFill);
                var banner = new Rect(r.x + 3, r.y + 3, r.width - 6, 36); GUI.DrawTexture(banner, race == MatchSetup.Human ? humanTex : orcTex);
                DrawCrest(banner, race == MatchSetup.Orc);
                GUI.Label(banner, FirstMatchSetup.Name(race).ToUpperInvariant(), cardName);
                GUI.Label(new Rect(r.x + 10, banner.yMax + 6, r.width - 20, r.height - 36 - 6 - 6 - 28), FirstMatchSetupScreen.Blurbs[i], cardBlurb);
                GUI.Label(new Rect(r.x + 3, r.yMax - 28, r.width - 6, 24), on ? "SELECTED" : locked ? "LOCKED  ·  SOON" : "TAP TO SELECT", cardState);
                if (GUI.Button(r, GUIContent.none, plain)) SelectPlayer(race);
            }
            GUI.Label(l.ComputerLabel, "COMPUTER RACE", label);
            var en0 = GUI.enabled; GUI.enabled = false;
            GUI.Button(l.Computer, "DEFAULT OPPONENT (" + FirstMatchSetup.Name(FirstMatchSetup.Opponent(Choice)).ToUpperInvariant() + ")", button);
            GUI.enabled = en0;
            GUI.Label(l.DifficultyLabel, "DIFFICULTY", label); // AI-093 step 4: the row is live (AI-094)
            for (int i = 0; i < 3; i++) if (GUI.Button(l.Difficulty[i], i == 0 ? "EASY" : i == 1 ? "NORMAL" : "HARD", (Choice.difficulty == MatchSetup.Easy ? 0 : Choice.difficulty == MatchSetup.Hard ? 2 : 1) == i ? buttonOn : button)) SelectDifficulty(FirstMatchSetupScreen.Difficulties[i]);
            if (ToastActive) GUI.Box(l.Info, ToastText, toastStyle); else if (HasSave) GUI.Label(l.Info, FirstMatchSetupScreen.InfoLine(Info, SaveMatchup), info2);
            bool done = false;
            if (HasSave) { if (GUI.Button(l.Resume, "RESUME", buttonOn)) { Resume(now); done = true; } if (!done && GUI.Button(l.Play, "NEW MATCH", button)) { Play(now); done = true; } }
            else if (GUI.Button(l.Play, "PLAY", buttonOn)) { Play(now); done = true; }
            if (!done && CanReturn && GUI.Button(l.Back, "BACK TO MATCH", button)) Back(now);
            GUI.enabled = en;
            if (ConfirmVisible && !done) DrawConfirm(h, now);
        }

        void DrawConfirm(HudLayout h, float now)
        {
            Tint(new Rect(0, 0, h.Width, h.Height), new Color(0, 0, 0, .6f));
            var c = FirstMatchSetupScreen.ComputeConfirm(h); Frame(c.Panel, brassTex, panelFill);
            GUI.Label(c.Title, FirstMatchSetupScreen.ConfirmTitle, dialogTitle); GUI.Label(c.Body, FirstMatchSetupScreen.ConfirmBody, dialogBody);
            if (GUI.Button(c.Keep, "KEEP SAVE", buttonOn)) { CancelConfirm(); return; }
            if (GUI.Button(c.Replace, "REPLACE", buttonDanger)) Confirm(now);
        }

        void DrawCrest(Rect banner, bool isOrc)
        {
            float x = banner.x + 8, y = banner.y + 6, s = banner.height - 12; var cream = new Color(.95f, .86f, .65f);
            if (!isOrc) { Tint(new Rect(x + s * .4f, y, s * .2f, s), cream); Tint(new Rect(x, y + s * .3f, s, s * .2f), cream); }
            else for (int i = 0; i < 3; i++) Tint(new Rect(x + i * s * .36f, y + (i == 1 ? 0 : s * .35f), s * .22f, i == 1 ? s : s * .65f), cream);
        }

        void DrawResult(HudLayout h, MatchState state, float now)
        {
            Backdrop(h); var l = FirstMatchResultScreen.Compute(h); string outcome = state.outcome;
            Frame(new Rect(l.Title.x - 10, l.Title.y - 6, l.Title.width + 20, l.Bottom - l.Title.y), brassTex, panelFill);
            var tint = title.normal.textColor; title.normal.textColor = outcome == "Victory" ? new Color(.95f, .8f, .35f) : outcome == "Defeat" ? new Color(.9f, .42f, .32f) : new Color(.8f, .8f, .78f);
            GUI.Label(l.Title, outcome.ToUpperInvariant(), title); title.normal.textColor = tint;
            GUI.Label(l.Detail, FirstMatchResultScreen.Detail(state), info2);
            Frame(new Rect(l.Header.x, l.Header.y, l.Header.width, l.Rows[7].yMax - l.Header.y), brassTex, insetFill);
            float w = l.Header.width, c2 = w * .22f;
            GUI.Label(new Rect(l.Header.x + 10, l.Header.y, w * .4f, l.Header.height), "MATCH", head);
            GUI.Label(new Rect(l.Header.xMax - 2 * c2 - 6, l.Header.y, c2, l.Header.height), FirstMatchResultScreen.Column(state, 0), headRight); GUI.Label(new Rect(l.Header.xMax - c2 - 6, l.Header.y, c2, l.Header.height), FirstMatchResultScreen.Column(state, 1), headRight);
            var rows = FirstMatchResultScreen.Rows(state);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = l.Rows[i];
                GUI.Label(new Rect(r.x + 10, r.y, w - 2 * c2 - 20, r.height), rows[i].Label, cell);
                GUI.Label(new Rect(r.xMax - 2 * c2 - 6, r.y, c2, r.height), rows[i].Human.ToString(), cellRight); GUI.Label(new Rect(r.xMax - c2 - 6, r.y, c2, r.height), rows[i].Orc.ToString(), cellRight);
            }
            var partial = FirstMatchResultScreen.PartialNote(state);
            if (ToastActive) GUI.Box(l.Note, ToastText, toastStyle); else if (partial.Length > 0) GUI.Label(l.Note, partial, info2);
            if (GUI.Button(l.PlayAgain, "PLAY AGAIN", buttonOn)) { PlayAgain(now); return; }
            if (GUI.Button(l.Menu, "BACK TO MENU", button)) BackToMenu(now);
        }
    }
}
