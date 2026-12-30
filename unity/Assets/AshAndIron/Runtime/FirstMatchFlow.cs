using System;
using AshAndIron.Game.Rules;
using UnityEngine;
using AshAndIron.Game.View;

namespace AshAndIron.Game
{
    // AI-092: main menu (setup), replace-save confirmation and result screens, plus the choice they edit.
    // Presentation only; matches start through FirstMatchSetup.Start. Every transition takes an explicit `now` so a double
    // tap inside LockSeconds gives exactly one transition.
    public sealed partial class FirstMatchFlow
    {
        public const float ToastSeconds = 2.5f, LockSeconds = .35f;
        public static bool Enabled = true;
        public MatchSetup Choice;
        // PLAY uses the selected map and saved overrides. PLAY AGAIN uses the ended match's settings.
        public MatchSettings Settings;
        public readonly MatchSettingsForm Form = new MatchSettingsForm();
        MatchSettings againSettings;
        int bankOverrides;
        public string MapId = FirstMatchSetup.DefaultMap; // AI-381
        MatchSettings MenuSettings => FirstMatchSetup.SettingsForMap(MapId, Settings, bankOverrides);
        public MatchSettings StartSettings => againSettings ?? MenuSettings;
        public bool SetupVisible = true, ConfirmVisible, Launching, SettingsVisible, HowVisible, MatchHowVisible; // MatchHowVisible: HOW TO PLAY over a running match (AI-457)
        public string ToastText = "";
        public bool OnlineMatch; // AI-270: the ended match was online (set by the Runtime)
        readonly ISetupStore store; readonly ISaveProbe probe; readonly Action startNew, resume; readonly Func<MatchState> getState;
        SaveInfo info; bool dirty = true;
        float toastUntil, lockUntil = float.MinValue;

        public FirstMatchFlow(ISetupStore store, ISaveProbe probe, Action startNew, Action resume, Func<MatchState> getState, Func<bool> startPractice = null)
        {
            this.store = store; this.probe = probe; this.startNew = startNew; this.resume = resume; this.getState = getState;
            this.startPractice = startPractice;
            PracticeOffered = IsNewPlayer();
            Choice = FirstMatchSetup.Load(store);
            MapId = FirstMatchSetup.LoadMap(store);
            medals = FirstMatchMedals.Load(store); // AI-472: before any result can store a best time
            Settings = FirstMatchSetup.LoadSettings(store, out var reset, out bankOverrides);
            PollInviteAddress(); // AI-509: read the live WebGL address on load and on later updates
            if (reset) { Toast(FirstMatchSetup.SettingsResetToast); Debug.Log("AI106_SETTINGS action=pref-reset"); }
        }

        public SaveInfo Info { get { if (dirty) { info = probe.Peek(); dirty = false; } return info; } }
        // A valid, unfinished save: RESUME is offered and replacing it needs confirmation. A finished match is read-only and never resumable.
        public bool HasSave => Info.Valid && !Info.Terminal;
        public bool CanReturn { get { var s = getState(); return SetupVisible && s != null && !FirstMatchGoal.Practice.Applies(s) && !FirstMatchMissions.Is(s) && s.outcome.Length == 0; } } // AI-524: a mission is resumed from its page
        public bool ResultVisible { get { var s = getState(); return !SetupVisible && s != null && !FirstMatchGoal.Practice.Applies(s) && !FirstMatchMissions.Is(s) && s.outcome.Length > 0 && !FirstMatchTalkScenes.Shared.Holds(s, Time.unscaledTime); } }
        public bool Blocking => SetupVisible || PracticeCompleteVisible || ResultVisible || CampaignEndVisible || MatchHowVisible || ComfortVisible || Time.unscaledTime < lockUntil;
        // AI-489: only the double-tap lock holds the match: no menu or screen is in front of it.
        public bool OnlyTapLock => Blocking && !(SetupVisible || PracticeCompleteVisible || ResultVisible || CampaignEndVisible || MatchHowVisible || ComfortVisible);
        public bool ToastActive => ToastText.Length > 0 && Time.unscaledTime < toastUntil;

        public bool OpenMatchHow(float now) { if (SetupVisible || MatchHowVisible || !Accept(now)) return false; MatchHowVisible = true; return true; }
        public bool CloseMatchHow(float now) { if (!MatchHowVisible || !Accept(now)) return false; MatchHowVisible = false; return true; } // the lock keeps the closing tap off the land
        public void Show() { leaveCompletedPractice = null; SetupVisible = true; ConfirmVisible = false; SettingsVisible = false; HowVisible = false; MatchHowVisible = false; ComfortVisible = false; Pick = PickKind.None; HeroVisible = false; KitHero = NoKit; MedalsVisible = false; Form.Cancel(); ToastText = ""; dirty = true; campaignStale = true; CampaignPage = CampaignPageKind.None; if (FirstMatchMissions.Is(getState())) CampaignShowList(); } // AI-524: leaving a mission lands on its page
        // While OrcPlayable is off the Orc card only toasts. The computer race stays "Default opponent" (D-093-04).
        public bool SelectPlayer(string race)
        {
            if (race == MatchSetup.Orc && !FirstMatchSetup.OrcPlayable) { Toast(FirstMatchSetup.OrcSoonToast); return false; }
            if (FirstMatchSetup.Soon(race)) { Toast(FirstMatchSetup.RaceSoonToast); return false; } // AI-161p: a race whose rows have not landed
            if (!FirstMatchRaces.IsRace(race)) return false;
            Choice.playerRace = race; if (Choice.opponentRace == race && !FirstMatchSetup.MirrorPlayable) Choice.opponentRace = ""; FirstMatchSetup.Store(store, Choice); Debug.Log("AI093_SETUP action=player value=" + race); return true;
        }

        // AI-093 step 4 (AI-094): the difficulty row writes Choice.difficulty and stores it with the race.
        public bool SelectDifficulty(string difficulty)
        {
            if (!FirstMatchRaces.IsDifficulty(difficulty)) return false;
            Choice.difficulty = difficulty; FirstMatchSetup.Store(store, Choice); Debug.Log("AI093_SETUP action=difficulty value=" + difficulty); return true;
        }

        // AI-144: the map choice (AI-479: from the MAP sheet). A map that Validate refuses only toasts its reason and keeps the choice.
        public bool SelectMap(string id)
        {
            if (System.Array.IndexOf(FirstMatchSetup.Maps, id) < 0) return false;
            var why = FirstMatchSetup.MapError(id);
            if (why.Length > 0) { Toast(why); return false; }
            MapId = id;
            if (SettingsVisible) Form.Open(FirstMatchSetup.SettingsForMap(id, Form.Draft, Form.BankOverrides), Form.BankOverrides);
            FirstMatchSetup.StoreMap(store, id); Debug.Log("AI144_SETUP action=map value=" + id); return true;
        }

        // PLAY AGAIN: the ended match's own setup (FirstMatchRaces.SetupOf) becomes the choice, then the PLAY path.
        public bool PlayAgain(float now)
        {
            var s = getState();
            if (s != null) { Choice = FirstMatchSetup.ChoiceOf(FirstMatchRaces.SetupOf(s)); FirstMatchSetup.Store(store, Choice); }
            againSettings = s != null ? FirstMatchSettings.SettingsOf(s) : null; // AI-106: the ended match's own settings, not the preference
            if (againSettings != null && Array.IndexOf(FirstMatchSetup.Maps, againSettings.map) >= 0 && FirstMatchSetup.MapError(againSettings.map).Length == 0) { MapId = againSettings.map; FirstMatchSetup.StoreMap(store, MapId); } // AI-144: the menu follows the replayed map
            try { return Play(now); } finally { againSettings = null; }
        }

        // AI-457: after a solo loss, the same match one difficulty easier. The tapped level becomes the stored choice.
        public string Easier
        {
            get
            {
                var s = getState();
                return OnlineMatch || s == null || s.outcome != "Defeat" ? null : FirstMatchResultScreen.EasierThan(FirstMatchRaces.SetupOf(s).difficulty);
            }
        }
        public bool PlayEasier(float now)
        {
            var easier = Easier; if (easier == null || now < lockUntil) return false;
            var s = getState();
            Choice = FirstMatchSetup.ChoiceOf(FirstMatchRaces.SetupOf(s)); Choice.difficulty = easier; FirstMatchSetup.Store(store, Choice);
            againSettings = FirstMatchSettings.SettingsOf(s);
            if (Array.IndexOf(FirstMatchSetup.Maps, againSettings.map) >= 0 && FirstMatchSetup.MapError(againSettings.map).Length == 0) { MapId = againSettings.map; FirstMatchSetup.StoreMap(store, MapId); }
            Debug.Log("AI457_EASIER difficulty=" + easier);
            try { return Play(now); } finally { againSettings = null; }
        }

        // AI-457: the time line is worked out (and a new best stored) once per ended match.
        MatchState timed; string timeText = "";
        public string TimeText(MatchState s)
        {
            if (!ReferenceEquals(timed, s)) { timed = s; timeText = FirstMatchResultScreen.TimeLine(store, s, OnlineMatch, out _); }
            return timeText;
        }

        // ---- AI-106: the match settings screen (D-105-05..07). Opening, SAVE, CLOSE and Back are transitions behind the
        // double-tap lock; while the lock runs every other settings input is ignored too, so a double tap never edits. ----
        public bool OpenSettings(float now)
        {
            if (!SetupVisible || ConfirmVisible || SettingsVisible || !Accept(now)) return false;
            Form.Open(MenuSettings, bankOverrides); SettingsVisible = true; ToastText = "";
            Debug.Log("AI106_SETTINGS action=open " + Describe(Form.Draft)); return true;
        }

        public bool SaveSettings(float now)
        {
            if (!SettingsVisible || !Accept(now)) return false;
            var why = FirstMatchSettings.Validate(Form.Draft, out var field);
            if (why.Length > 0) { Form.Message = why; Form.Field = field; Form.Row = field == "populationCap" ? 0 : -1; return false; }
            bankOverrides = Form.BankOverrides;
            Settings = FirstMatchSetup.SettingsForMap(FirstMatchSettings.FirstLand, Form.Draft, bankOverrides);
            FirstMatchSetup.StoreSettings(store, Settings, bankOverrides);
            Form.Cancel(); SettingsVisible = false; ToastText = "";
            Debug.Log("AI106_SETTINGS action=save " + Describe(MenuSettings)); return true;
        }

        public bool CloseSettings(float now)
        {
            if (!SettingsVisible || !Accept(now)) return false;
            Form.Cancel(); SettingsVisible = false; ToastText = "";
            Debug.Log("AI106_SETTINGS action=close " + Describe(MenuSettings)); return true;
        }

        public bool ResetSettings(float now)
        {
            if (!SettingsVisible || now < lockUntil) return false;
            Form.Reset(); ToastText = ""; Debug.Log("AI106_SETTINGS action=reset " + Describe(Form.Draft)); return true;
        }

        // AI-130j: the TOWN HALL TIERS toggle; behind the same lock as the other settings inputs. SAVE stores it with the preference.
        public bool ToggleTiers(float now)
        {
            if (!SettingsVisible || now < lockUntil) return false;
            ToastText = ""; Form.SetTiers(!Form.Tiers); return true;
        }

        public bool StepperDown(int row, int dir, float now) { if (!SettingsVisible || now < lockUntil) return false; ToastText = ""; Form.Press(row, dir, now); return true; }
        public void StepperUp(float now) { if (SettingsVisible) Form.Release(now); }
        public bool SettingsCustom => bankOverrides != 0 || MatchSettingsForm.IsCustom(MenuSettings);
        public void SelectSound(int level) { if (SettingsVisible) { FirstMatchSoundRules.Level = level; Debug.Log("AI054_SOUND level=" + FirstMatchSoundRules.Level); } }
        public static string Describe(MatchSettings m) => "cap=" + m.populationCap + " start=" + m.starting[0] + "," + m.starting[1] + "," + m.starting[2] + (m.progression ? " tiers=on" : "");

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
            var bad = againSettings == null ? FirstMatchSettings.Validate(StartSettings, out _) : ""; // D-105-07: an invalid setting only toasts
            if (bad.Length > 0) { Toast(bad); return false; }
            if (!Accept(now)) return false;
            if (SetupVisible && HasSave) { ConfirmVisible = true; return true; }
            return Launch();
        }

        public bool Confirm(float now) => ConfirmVisible && Accept(now) && (PracticeCompleteVisible ? LaunchPracticeEasy() : Launch());
        public void CancelConfirm() { if (ConfirmVisible) { Debug.Log("AI092_SETUP action=keep-save"); ConfirmVisible = false; } }

        bool Launch()
        {
            FirstMatchStartCost.Begin("launch");
            launchHero = PickForMe; // AI-459: PICK FOR ME rolls again for every new match
            return PrepareSoloReplacement() && StartPreparedMatch();
        }

        bool StartPreparedMatch()
        {
            var before = getState();
            Launching = true; try { startNew(); } finally { Launching = false; }
            FirstMatchStartCost.Mark("state_saved");
            var after = getState(); dirty = true; ConfirmVisible = false;
            if (after == null || ReferenceEquals(before, after)) { Toast("Could not start a new match."); return false; }
            SetupVisible = false; DismissPracticeOffer(); return true;
        }

        public bool Resume(float now)
        {
            if (!HasSave || !Accept(now)) return false;
            Debug.Log("AI092_SETUP action=resume");
            launchHero = PickForMe;
            Launching = true; try { resume(); } finally { Launching = false; }
            if (getState() != null) { SetupVisible = false; dirty = true; return true; }
            return false;
        }

        // AI-475: the lobby's one button back into a match. A match still open behind the menu is returned to; otherwise the save is loaded.
        public bool Continue(float now)
        {
            if (!CanReturn) return Resume(now);
            if (!Accept(now)) return false;
            SetupVisible = false; return true;
        }

        public bool BackToMenu(float now) { if (!Accept(now)) return false; Show(); return true; }

        // Back and Esc close the active dialog first and never reach the battlefield: confirm, then a menu opened over a match,
        // then the result screen (to the menu). On the first menu nothing is left to close.
        public bool Back(float now)
        {
            if (PickVisible) { ClosePick(now); return true; } // AI-479: over the lobby or the online menu
            if (OnlineVisible && !HeroVisible) { OnlineBack(); return true; } // AI-253a; AI-515: the hero page over the room closes first
            if (ComfortVisible) { CloseComfort(now); return true; } // AI-473
            if (MatchHowVisible) { CloseMatchHow(now); return true; }
            if (ConfirmVisible) { CancelConfirm(); return true; }
            if (SetupVisible && CampaignPage != CampaignPageKind.None) { CampaignBack(now); return true; } // AI-524
            if (CampaignEndVisible) { ToCampaign(now); return true; }
            if (PracticeCompleteVisible) return LeaveCompletedPractice(now);
            if (HowVisible) { HowVisible = false; return true; } // AI-182d
            if (KitVisible) { KitHero = NoKit; return true; } // AI-301g
            if (HeroVisible) { HeroVisible = false; return true; } // AI-459
            if (MedalsVisible) { MedalsVisible = false; return true; } // AI-472
            if (SettingsVisible) { CloseSettings(now); return true; } // AI-106: Back discards the edits, like CLOSE
            if (SetupVisible) { if (CanReturn) SetupVisible = false; return true; }
            if (ResultVisible) { Show(); return true; }
            return false;
        }

        // ---- drawing (OnGUI) ----
        static Texture2D white, brassTex, panelFill, insetFill, activeTex, redTex, humanTex, orcTex;
        GUIStyle title, label, info2, button, buttonOn, buttonDanger, lobbyTitle, lobbyShadow, lobbyTag, lobbyHeader, lobbyName, lobbyPrimary, lobbySecondary, lobbySelected, lobbyWrap, lobbyFoot, lobbyFootShadow, lobbyTagShadow, lobbyDisabled, toastStyle, cardName, cardBlurb, cardState, cell, cellRight, head, headRight, plain, dialogTitle, dialogBody, stepStyle, valueStyle, errorStyle;
        int styleUnits = -1;

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        void EnsureStyles(float scale)
        {
            if (white == null)
            {
                white = Solid(Color.white); brassTex = Solid(new Color(.67f, .43f, .18f)); panelFill = Solid(new Color(.05f, .09f, .1f, .95f)); insetFill = Solid(new Color(.09f, .17f, .18f, 1));
                activeTex = Solid(new Color(.8f, .55f, .2f)); redTex = Solid(new Color(.3f, .09f, .08f, .97f)); humanTex = Solid(new Color(.25f, .45f, .7f)); orcTex = Solid(new Color(.68f, .26f, .15f));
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
            // AI-182a lobby styles. No Cinzel in the repo: the title uses the OS serif (Georgia and friends) off the web, the default font in WebGL.
            lobbyTitle = L(fu + 24, FontStyle.Bold, Hex("#FFF0CC"), TextAnchor.MiddleCenter); lobbyTitle.richText = true; lobbyTitle.clipping = TextClipping.Overflow;
            lobbyShadow = new GUIStyle(lobbyTitle) { normal = { textColor = Hex("#223133") } };
            lobbyTag = L(fu, FontStyle.Bold, Hex("#F1CB8C"), TextAnchor.MiddleCenter);
            lobbyHeader = L(fu + 6, FontStyle.Bold, Hex("#FFF0CC"), TextAnchor.MiddleLeft);
            lobbyName = L(fu + 3, FontStyle.Bold, Hex("#FFF0CC"), TextAnchor.MiddleLeft, true);
            lobbyPrimary = L(fu + 4, FontStyle.Bold, Hex("#20190F"), TextAnchor.MiddleCenter);
            lobbyDisabled = new GUIStyle(lobbyPrimary) { normal = { textColor = Hex(DisabledInk) } }; // AI-453: a button that is off draws the dark fill, so its label is light
            lobbySecondary = L(fu + 2, FontStyle.Bold, Hex("#FCF0D3"), TextAnchor.MiddleCenter);
            lobbySelected = L(fu + 2, FontStyle.Bold, Hex("#EFBD71"), TextAnchor.MiddleCenter);
            lobbyWrap = L(fu + 2, FontStyle.Bold, Hex("#FCF0D3"), TextAnchor.MiddleCenter, true);
            lobbyFoot = L(fu, FontStyle.Normal, Hex("#E0CFB0"), TextAnchor.MiddleCenter); lobbyFootShadow = new GUIStyle(lobbyFoot) { normal = { textColor = new Color(0, 0, 0, .7f) } };
            lobbyTagShadow = new GUIStyle(lobbyTag) { normal = { textColor = new Color(0, 0, 0, .7f) } }; // AI-196: same weight as the tag, so the shadow no longer ghosts it
            cardBlurb.normal.textColor = Hex("#D4C7AF");
#if !UNITY_WEBGL || UNITY_EDITOR
            try { var serif2 = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman" }, fu + 6); if (serif2 != null) { lobbyHeader.font = serif2; lobbyName.font = serif2; lobbyTitle.font = serif2; lobbyShadow.font = serif2; } } catch { }
#endif
            // AI-106 settings screen: steppers, the value box and the inline error line.
            stepStyle = new GUIStyle(button) { fontSize = fu + 8 };
            valueStyle = L(fu + 2, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            errorStyle = L(fu, FontStyle.Bold, new Color(1f, .62f, .5f), TextAnchor.UpperCenter, true);
        }

        public bool Draw(HudLayout h, MatchState state, float now)
        {
            if (ResultVisible || CampaignEndVisible) MatchHowVisible = ComfortVisible = false;
            if (PracticeCompleteVisible) { DrawPracticeComplete(h, now); return true; }
            if (!(SetupVisible || ResultVisible || CampaignEndVisible || MatchHowVisible || ComfortVisible)) return false;
            var saved = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(h.Scale, h.Scale, 1)); EnsureStyles(h.CssScale);
            if (SetupVisible && OnlineAvailable) TakeInvite(); // AI-509
            if (ComfortVisible) DrawComfort(h, now); else if (MatchHowVisible && !SetupVisible) DrawHow(h, now); else if (SettingsVisible && SetupVisible) DrawSettings(h, now); else if (SetupVisible && RejoinShown) DrawRejoin(h, now); else if (SetupVisible && PickVisible) DrawPick(h, now); else if (SetupVisible && OnlineVisible && !HeroVisible) DrawOnline(h, now); else if (SetupVisible && HowVisible) DrawHow(h, now); else if (SetupVisible && HeroVisible) DrawHeroPick(h, now); else if (SetupVisible && MedalsVisible) DrawMedals(h, now); else if (SetupVisible && CampaignPage != CampaignPageKind.None) DrawCampaign(h, now); else if (SetupVisible) DrawSetup(h, now); else if (CampaignEndVisible) DrawCampaignEnd(h, state, now); else DrawResult(h, state, now);
            GUI.matrix = saved; return true;
        }

        void Tint(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }
        void Frame(Rect r, Texture2D edge, Texture2D fill) { GUI.DrawTexture(r, edge); GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), fill); }

        // AI-182a: lobby art. The project's own diorama (Resources/AshAndIron/Lobby), a top-to-bottom shade and a corner vignette.
        static Texture2D dioramaWide, dioramaTall, vignetteTex; static bool dioramaTried;
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> grads = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Color Hex(string hex, float a = 1f) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }
        static Texture2D Grad(string top, string bottom, float a = 1f)
        {
            var key = top + bottom + a; if (grads.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(1, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 16; i++) t.SetPixel(0, 15 - i, Color.Lerp(Hex(top, a), Hex(bottom, a), i / 15f));
            t.Apply(); return grads[key] = t;
        }
        static Texture2D shadeTex;
        static Texture2D Shade() // #142523 at alpha .04 (top) rising to .70 (bottom)
        {
            if (shadeTex != null) return shadeTex;
            shadeTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 64; i++) shadeTex.SetPixel(0, 63 - i, Hex("#142523", Mathf.Lerp(.04f, .70f, i / 63f)));
            shadeTex.Apply(); return shadeTex;
        }
        static Texture2D Vignette()
        {
            if (vignetteTex != null) return vignetteTex;
            const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var c = Hex("#142528");
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1, d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - .55f) / .9f); t.SetPixel(x, y, new Color(c.r, c.g, c.b, .58f * d * d)); }
            t.Apply(); return vignetteTex = t;
        }
        static void Outline(Rect r, Color c, float t)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), white); GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), white);
            GUI.DrawTexture(new Rect(r.x, r.y + t, t, r.height - 2 * t), white); GUI.DrawTexture(new Rect(r.xMax - t, r.y + t, t, r.height - 2 * t), white); GUI.color = old;
        }

        void Backdrop(HudLayout h)
        {
            if (!dioramaTried) { dioramaTried = true; dioramaWide = Resources.Load<Texture2D>("AshAndIron/Lobby/ashford-diorama"); dioramaTall = Resources.Load<Texture2D>("AshAndIron/Lobby/ashford-diorama-portrait"); }
            Tint(new Rect(0, 0, h.Width, h.Height), Hex("#344B39"));
            var tex = h.Height > h.Width && dioramaTall != null ? dioramaTall : dioramaWide;
            if (tex != null)
            {
                float s = Mathf.Max(h.Width / tex.width, h.Height / tex.height), w = tex.width * s, ih = tex.height * s, ay = h.Height > h.Width ? .5f : .42f;
                GUI.DrawTexture(new Rect((h.Width - w) * .5f, (h.Height - ih) * ay, w, ih), tex, ScaleMode.StretchToFill);
            }
            GUI.DrawTexture(new Rect(0, 0, h.Width, h.Height), Shade(), ScaleMode.StretchToFill);
            GUI.DrawTexture(new Rect(0, 0, h.Width, h.Height), Vignette(), ScaleMode.StretchToFill);
        }

        // A lobby button: gradient fill, 1 unit border (gold while pressed), invisible hit area. Returns true on tap.
        public const string DisabledInk = "#B8AC93", DarkFill = "#2A383C"; // AI-453: 5.3:1
        bool Btn(Rect r, string text, GUIStyle style, bool primary = false, bool selected = false)
        {
            var e = Event.current; bool down = e != null && e.type == EventType.Repaint && r.Contains(e.mousePosition) && Input.GetMouseButton(0);
            Color edge = down || selected ? Hex("#EFBD71") : primary ? Hex("#E8BD76") : Hex("#886E4D"); float bw = selected ? 2 : 1;
            GUI.DrawTexture(r, Grad(primary ? "#F8D894" : selected ? "#2A3A3E" : DarkFill, primary ? "#CE9452" : selected ? "#2A3A3E" : "#1D282B"), ScaleMode.StretchToFill);
            Outline(r, edge, bw);
            int was = style.wordWrap ? style.fontSize : Fitting(r.width - 4, text, style); // AI-488: a one-line word is never cut
            GUI.Label(r, text, style); style.fontSize = was;
            return GUI.Button(r, GUIContent.none, plain);
        }

        static Texture2D badgeTex;
        // AI-182c: a gold circle with a thick dark check, drawn once into a 48px texture.
        static Texture2D Badge()
        {
            if (badgeTex != null) return badgeTex;
            const int n = 48; badgeTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 p0 = new Vector2(.27f, .5f) * n, p1 = new Vector2(.43f, .33f) * n, p2 = new Vector2(.75f, .7f) * n; Color gold = Hex("#EFBD71"), dark = Hex("#182326");
            float Seg(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); return (p - (a + ab * t)).magnitude; }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x + .5f, y + .5f); float d = (p - new Vector2(n / 2f, n / 2f)).magnitude, a = Mathf.Clamp01(n / 2f - d), ck = Mathf.Clamp01(3.2f - Mathf.Min(Seg(p, p0, p1), Seg(p, p1, p2)) * 1f);
                var c = Color.Lerp(gold, dark, ck); c.a = a; badgeTex.SetPixel(x, y, c);
            }
            badgeTex.Apply(); return badgeTex;
        }
        void Check(Rect r) { GUI.DrawTexture(r, Badge(), ScaleMode.StretchToFill); }

        // AI-182d: HOW TO PLAY. A tap outside the panel or BACK closes it.
        void DrawHow(HudLayout h, float now)
        {
            Backdrop(h); var l = FirstMatchSetupScreen.ComputeHow(h, SetupVisible); var p = l.Panel; var e = Event.current;
            if (e.type == EventType.MouseDown && !p.Contains(e.mousePosition)) { CloseHow(now); e.Use(); return; }
            for (int i = 3; i >= 1; i--) Tint(new Rect(p.x - i * 5, p.y - i * 3, p.width + i * 10, p.height + i * 10), new Color(0, 0, 0, .12f));
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill);
            Outline(p, Hex("#C69B68"), 1); Outline(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), Hex("#19272B"), 1); Outline(new Rect(p.x + 5, p.y + 5, p.width - 10, p.height - 10), Hex("#64543C"), 1);
            GUI.Label(l.Title, FirstMatchSetupScreen.HowTitle, lobbyHeader);
            for (int i = 0; i < l.Lines.Length; i++) GUI.Label(l.Lines[i], FirstMatchSetupScreen.HowLines[i], cardBlurb);
            for (int i = 0; i < l.Pictures.Length; i++) { var picture = FirstMatchAtlasArt.Enabled ? FirstMatchHudIcons.Get(FirstMatchSetupScreen.StepPictures[i]) : null; if (picture != null) GUI.DrawTexture(l.Pictures[i], picture, ScaleMode.ScaleToFit); } // AI-498
            if (SetupVisible && Btn(l.Practice, FirstMatchSetupScreen.PracticeLabel, lobbySecondary) && EnterPractice(now)) return;
            if (Btn(l.Back, FirstMatchSetupScreen.HowBack, lobbySecondary)) CloseHow(now);
        }
        void CloseHow(float now) { if (MatchHowVisible) CloseMatchHow(now); else HowVisible = false; }

        void DrawSetup(HudLayout h, float now)
        {
            var offered = FirstMatchSetup.Offered(); // AI-161p: one card per registered race, Phaser order
            Backdrop(h); var l = FirstMatchSetupScreen.Compute(h, HasSave, CanReturn && !HasSave, offered.Count, OnlineAvailable, PracticeOffered);
            var en = GUI.enabled; if (ConfirmVisible) GUI.enabled = false;
            int tf = Mathf.RoundToInt(l.TitleFont); lobbyTitle.fontSize = tf; lobbyShadow.fontSize = tf;
            if (l.ShowTitle) // AI-203b: no title ghosting behind the panel when there is no room
            {
                GUI.Label(new Rect(l.Tag.x, l.Tag.y + 1, l.Tag.width, l.Tag.height), FirstMatchSetupScreen.Tag, lobbyTagShadow); GUI.Label(l.Tag, FirstMatchSetupScreen.Tag, lobbyTag);
                string amp = "<size=" + Mathf.RoundToInt(tf * .75f) + ">&</size>";
                foreach (var (r, a, b) in new[] { (l.TitleA, "Ash ", amp), (l.TitleB, "Iron", "") })
                {
                    var sh = new Rect(r.x, r.y + 3, r.width, r.height); GUI.Label(sh, a + b, lobbyShadow); GUI.Label(r, a + (b.Length > 0 ? "<color=#EFBD71>" + b + "</color>" : ""), lobbyTitle);
                }
                float oy = l.Ornament.center.y, cx = l.Ornament.center.x; Tint(new Rect(cx - 90, oy, 72, 1), Hex("#D2A963")); Tint(new Rect(cx + 18, oy, 72, 1), Hex("#D2A963"));
                { var sv = GUI.matrix; GUIUtility.RotateAroundPivot(45, sv.MultiplyPoint3x4(new Vector3(cx, oy, 0))); Tint(new Rect(cx - 4, oy - 4, 8, 8), Hex("#EFBD71")); GUI.matrix = sv; }
            }
            if (l.OneLine) { var r = l.TitleA; GUI.Label(new Rect(r.x, r.y + 2, r.width, r.height), "Ash & Iron", lobbyShadow); GUI.Label(r, "Ash <color=#EFBD71>&</color> Iron", lobbyTitle); } // AI-453
            // The war table.
            var p = l.Panel;
            for (int i = 3; i >= 1; i--) Tint(new Rect(p.x - i * 5, p.y - i * 3, p.width + i * 10, p.height + i * 10), new Color(0, 0, 0, .12f));
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill);
            Outline(p, Hex("#C69B68"), 1); Outline(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), Hex("#19272B"), 1); Outline(new Rect(p.x + 5, p.y + 5, p.width - 10, p.height - 10), Hex("#64543C"), 1);
            bool campaign = CampaignButton(h, l.Campaign); // AI-524: where the heading "Game lobby" stood
            bool how = Btn(l.Help, "HOW TO PLAY", lobbyWrap), list = MedalButton(l.Medals);
            if (PracticeOffered && Btn(l.Practice, FirstMatchSetupScreen.PracticeLabel, lobbySelected) && EnterPractice(now)) { GUI.enabled = en; return; }
            if (PracticeOffered && Btn(l.Skip, FirstMatchSetupScreen.SkipLabel, lobbySecondary)) SkipPractice();
            for (int i = 0; i < offered.Count; i++)
            {
                var r = l.Cards[i]; string race = offered[i]; int ri = FirstMatchRaces.RaceIndex(race); bool on = Choice.playerRace == race, locked = race == MatchSetup.Orc && !FirstMatchSetup.OrcPlayable;
                var old = GUI.color; GUI.color = new Color(1, 1, 1, on ? 1f : .75f);
                GUI.DrawTexture(r, ri == 0 ? Grad("#2D547B", "#232F41") : ri == 1 ? Grad("#713C36", "#362B31") : ri == 2 ? Grad("#6B5130", "#2F2A26") : ri == 3 ? Grad("#2F6347", "#22302A") : Grad("#4E3A6B", "#2A2533"), ScaleMode.StretchToFill);
                var art = Resources.Load<Sprite>("AshAndIron/ReferenceArt/" + race + "-headquarters-0"); // a race without the sprite draws no icon
                float ic = l.Icon > 0 ? l.Icon : l.Narrow ? 36 : 40; var icon = new Rect(r.x + 8, l.Compact ? r.center.y - ic * .5f : r.y + (l.Narrow ? 4 : 8), ic, ic); // AI-498: a narrow card starts higher, for its blurb
                var hk = FirstMatchSetupScreen.HallKind(race); if (hk != null) art = FirstMatchKindArt.Build(hk, ri, 0); // AI-203: Dwarf, Elf and Undead draw their Hall
                var painted = FirstMatchAtlasArt.MenuRacePicture(race); // AI-452, AI-463: the race's own soldier as the match draws it; the old icon until it is ready, and with ?art=classic
                if (painted != null) GUI.DrawTexture(new Rect(icon.x - 3, icon.y - 3, icon.width + 6, icon.height + 6), painted, ScaleMode.ScaleToFit); /* AI-463: a soldier is a smaller shape than a hall */ else if (art != null && !FirstMatchAtlasArt.MenuPictureComing(race)) /* AI-488: never a hall for a moment before the soldier */ GUI.DrawTexture(icon, art.texture, ScaleMode.ScaleToFit);
                DrawMedalMark(icon, race, l.Narrow && !l.Compact); // AI-472: the highest difficulty won with this race
                float fu = FirstMatchHud.FontUnits(h.CssScale), nameH = 2 * (fu + 3) * 1.15f, lh = fu * 1.2f;
                Rect nameR = l.Compact ? new Rect(icon.xMax + 4, r.y + 2, r.xMax - icon.xMax - 6, r.height - 4) : l.Narrow ? new Rect(r.x + 8, icon.yMax, r.width - 16, nameH) : new Rect(icon.xMax + 8, r.y + 8, r.width - ic - 40, Mathf.Max(ic, nameH));
                if (l.Narrow && !l.Compact) nameR.height = Mathf.Min(nameH, lobbyName.CalcHeight(new GUIContent(FirstMatchRaces.FactionName(race)), nameR.width)); // AI-498: the blurb follows the name, so a shorter card loses the empty line
                float ty = l.Narrow ? nameR.yMax : Mathf.Max(icon.yMax, nameR.yMax) + 4;
                { int was = ShrinkToHeight(nameR, FirstMatchRaces.FactionName(race), lobbyName); GUI.Label(nameR, FirstMatchRaces.FactionName(race), lobbyName); lobbyName.fontSize = was; }
                if (!l.Compact) GUI.Label(new Rect(r.x + 8, ty, r.width - 16, r.yMax - ty - (l.Narrow ? 1 : 4)), FirstMatchSetupScreen.Blurb(race, l.Narrow && l.Panel.width * h.CssScale <= 330), cardBlurb);
                GUI.color = old;
                if (on) { Outline(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Hex("#EFBD71"), 2); Check(l.Compact ? new Rect(r.x + 2, r.y + 2, 17, 17) : /* AI-488: on the icon's corner, never over the name */ new Rect(r.xMax - 28, r.y + 6, 22, 22)); }
                else Outline(r, Hex("#886E4D"), 1);
                if (locked) GUI.Label(new Rect(r.x, r.yMax - 22, r.width, 18), "LOCKED  ·  SOON", cardState);
                if (GUI.Button(r, GUIContent.none, plain)) SelectPlayer(race);
            }
            if (l.Hero.height > 0 && DrawHeroCard(l.Hero) && OpenHero(now)) { GUI.enabled = en; return; } // AI-459
            if (campaign && OpenCampaign(now)) { GUI.enabled = en; return; } // AI-524
            if (how && Accept(now)) { HowVisible = true; GUI.enabled = en; return; }
            if (list && OpenMedals(now)) { GUI.enabled = en; return; } // AI-472
            bool done = false;
            if (HasSave) { if (Btn(l.Resume, "RESUME", lobbyPrimary, true)) { Continue(now); done = true; } if (!done && Btn(l.Play, "NEW MATCH", lobbySecondary)) { Play(now); done = true; } }
            else if (Btn(l.Play, "PLAY NOW", lobbyPrimary, true)) { Play(now); done = true; }
            for (int i = 0; i < 3; i++)
            {
                int cur = Choice.difficulty == MatchSetup.Easy ? 0 : Choice.difficulty == MatchSetup.Hard ? 2 : 1;
                if (Btn(l.Difficulty[i], i == 0 ? "EASY" : i == 1 ? "NORMAL" : "HARD", cur == i ? lobbySelected : lobbySecondary, false, cur == i)) SelectDifficulty(FirstMatchSetupScreen.Difficulties[i]);
            }
            var mapText = "MAP: " + FirstMatchSetup.ShortName(MapId).ToUpperInvariant(); int mapFont = ShrinkToHeight(l.Map, mapText, lobbyWrap);
            bool mapTap = Btn(l.Map, mapText, lobbyWrap); lobbyWrap.fontSize = mapFont;
            if (mapTap && OpenMapPick(now)) { GUI.enabled = en; return; } // AI-479
            if (!done && Btn(l.Opponent, "OPPONENT: " + FirstMatchSetup.Name(FirstMatchSetup.Opponent(Choice)).ToUpperInvariant(), lobbyWrap) && OpenOpponentPick(now)) { GUI.enabled = en; return; }
            if (!done && Btn(l.Settings, FirstMatchSettingsScreen.MenuLabel(SettingsCustom, l.Settings.width < 300), lobbyWrap)) { OpenSettings(now); done = true; } // AI-106
            if (!done && OnlineAvailable && Btn(l.Online, "PLAY ONLINE", lobbySecondary)) { OpenOnline(now); done = true; } // AI-253a
            if (!done && !HasSave && CanReturn && Btn(l.Back, "BACK TO MATCH", lobbySecondary)) Back(now);
            if (ToastActive) GUI.Label(l.Info, ToastText, errorStyle); else if (HasSave) { var line = FirstMatchSetupScreen.InfoLine(Info, SaveMatchup); int was = ShrinkToHeight(l.Info, line, info2); GUI.Label(l.Info, line, info2); info2.fontSize = was; }
            string foot = "Solo vs " + FirstMatchSetup.Name(FirstMatchSetup.Opponent(Choice)) + " computer · " + FirstMatchSetup.ShortName(MapId) + (l.Footer.width < 400 ? "" : " · " + (SettingsCustom ? "Custom" : "Standard") + " match rules"); if (!(ToastActive && l.Info.y >= l.Footer.y)) { GUI.Label(new Rect(l.Footer.x, l.Footer.y + 1, l.Footer.width, l.Footer.height), foot, lobbyFootShadow);
            GUI.Label(l.Footer, foot, lobbyFoot); }
            GUI.enabled = en;
            if (ConfirmVisible && !done) DrawConfirm(h, now);
        }

        // AI-106: the settings screen. Steppers act on press (MouseDown) and release (MouseUp, or the button seen up); see MatchSettingsForm.
        void DrawSettings(HudLayout h, float now)
        {
            Backdrop(h); var l = FirstMatchSettingsScreen.Compute(h); var e = Event.current;
            Frame(l.Panel, brassTex, panelFill);
            GUI.Label(l.Title, FirstMatchSettingsScreen.Title, dialogTitle);
            for (int i = 0; i < MatchSettingsForm.Rows; i++)
            {
                label.wordWrap = true; GUI.Label(l.Labels[i], MatchSettingsForm.Names[i], label);
                Frame(l.Values[i], Form.Row == i ? redTex : brassTex, insetFill);
                GUI.Label(l.Values[i], MatchSettingsForm.ValueText(i, Form.Value(i)), valueStyle);
                Stepper(l.Minus[i], "-", i, -1, now, e); Stepper(l.Plus[i], "+", i, 1, now, e);
            }
            if (e.type == EventType.MouseUp && Form.Pressing) { StepperUp(now); e.Use(); }
            if (e.type == EventType.Repaint) Form.Hold(now, Input.GetMouseButton(0) || Input.touchCount > 0);
            if (GUI.Button(l.Tiers, Form.TiersLabel, Form.Tiers ? buttonOn : button)) ToggleTiers(now); // AI-130j
            if (ToastActive) GUI.Box(l.Message, ToastText, toastStyle);
            else if (Form.Message.Length > 0) GUI.Label(l.Message, Form.Message, errorStyle);
            else GUI.Label(l.Message, MatchSettingsForm.Hint, info2);
            if (Fitted(l.Sound, FirstMatchComfort.ButtonText, button)) { OpenComfort(now); return; } // AI-473: sound is on that page
            if (GUI.Button(l.Reset, "RESET", button)) { ResetSettings(now); return; }
            if (GUI.Button(l.Save, "SAVE", buttonOn)) { SaveSettings(now); return; }
            if (GUI.Button(l.Close, "CLOSE", button)) CloseSettings(now);
        }

        void Stepper(Rect r, string text, int row, int dir, float now, Event e)
        {
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { StepperDown(row, dir, now); e.Use(); }
            else if (e.type == EventType.Repaint) stepStyle.Draw(r, new GUIContent(text), r.Contains(e.mousePosition), Form.IsPressed(row, dir), false, false);
        }

        void DrawConfirm(HudLayout h, float now)
        {
            Tint(new Rect(0, 0, h.Width, h.Height), new Color(0, 0, 0, .6f));
            var c = FirstMatchSetupScreen.ComputeConfirm(h); Frame(c.Panel, brassTex, panelFill);
            GUI.Label(c.Title, FirstMatchSetupScreen.ConfirmTitle, dialogTitle); GUI.Label(c.Body, FirstMatchSetupScreen.ConfirmBody, dialogBody);
            if (GUI.Button(c.Keep, "KEEP SAVE", buttonOn)) { CancelConfirm(); return; }
            if (GUI.Button(c.Replace, "REPLACE", buttonDanger)) Confirm(now);
        }

        // AI-488: shrinks the style until the one-line text fits the width; returns the size to put back.
        static int Fitting(float width, string text, GUIStyle style)
        {
            int was = style.fontSize; if (was <= 0) return was;
            var content = new GUIContent(text);
            while (style.fontSize > 9 && style.CalcSize(content).x > width) style.fontSize--;
            return was;
        }
        static bool Fitted(Rect r, string text, GUIStyle style)
        {
            int was = Fitting(r.width - 4, text, style); bool hit = GUI.Button(r, text, style); style.fontSize = was; return hit;
        }

        void DrawCrest(Rect banner, bool isOrc)
        {
            float x = banner.x + 8, y = banner.y + 6, s = banner.height - 12; var cream = new Color(.95f, .86f, .65f);
            if (!isOrc) { Tint(new Rect(x + s * .4f, y, s * .2f, s), cream); Tint(new Rect(x, y + s * .3f, s, s * .2f), cream); }
            else for (int i = 0; i < 3; i++) Tint(new Rect(x + i * s * .36f, y + (i == 1 ? 0 : s * .35f), s * .22f, i == 1 ? s : s * .65f), cream);
        }

        IRematchSession rematchSession;
        public void SetRematchSession(IRematchSession session)
        {
            rematchSession = session;
            rematchUiLog = "";
        }
        GUIStyle rematchNoteStyle;
        string rematchUiLog = "";

        void DrawResult(HudLayout h, MatchState state, float now)
        {
            Backdrop(h);
            var rematch = OnlineMatch ? rematchSession?.RematchStatus ?? RematchStatus.Unavailable : RematchStatus.Unavailable;
            // AI-514: a departure or connection loss that caused the result is told under the headline like every reason, not again below.
            bool departureEndedMatch = rematch == RematchStatus.OpponentLeft && state.outcomeReason == "opponent_left";
            bool lossEndedMatch = rematch == RematchStatus.ConnectionLost && state.outcomeReason == "connection_lost";
            if (!OnlineMatch) { DrawEnding(h, state, now); return; } // AI-472
            bool untrusted = FirstMatchResultScreen.Untrusted(state); // AI-470: one sentence and BACK TO MENU
            if (untrusted) rematch = RematchStatus.Unavailable;
            var l = FirstMatchResultScreen.Compute(h, true, lossEndedMatch ? RematchStatus.Unavailable : rematch);
            string outcome = state.outcome;
            if (l.Title.height > 0)
            {
                Frame(new Rect(l.Title.x - 10, l.Title.y - 6, l.Title.width + 20, l.Bottom - l.Title.y), brassTex, panelFill);
                var tint = title.normal.textColor; title.normal.textColor = outcome == "Victory" ? new Color(.95f, .8f, .35f) : outcome == "Defeat" ? new Color(.9f, .42f, .32f) : new Color(.8f, .8f, .78f);
                GUI.Label(l.Title, FirstMatchResultScreen.Headline(state), title); title.normal.textColor = tint;
            }
            if (l.Detail.height > 0) GUI.Label(l.Detail, untrusted ? FirstMatchResultScreen.Reason(state) : FirstMatchResultScreen.Detail(state, true), info2);
            if (l.Time.height > 0) GUI.Label(l.Time, TimeText(state), info2);
            if (l.Rows.Length > 0) DrawResultTable(l, state);
            if (departureEndedMatch) l.RematchNote = Rect.zero;
            DrawRematch(h, l, rematch, now);
        }
        // AI-472: the buttons of the offline end screen.
        void DrawEndingButtons(ResultLayout l, string easier, MatchMedals won, float now)
        {
            if (l.PlayAgain.height > 0 && GUI.Button(l.PlayAgain, "PLAY AGAIN", buttonOn)) { PlayAgain(now); return; }
            if (GUI.Button(l.Menu, "BACK TO MENU", button)) { BackToMenu(now); return; }
            if (l.Easier.height <= 0) return;
            if (easier != null) { if (GUI.Button(l.Easier, FirstMatchResultScreen.EasierLabel(easier), button)) { PlayEasier(now); } }
            else if (won.Button != null && GUI.Button(l.Easier, won.Button, button)) PlayGoal(now); // after a win this place offers the goal
        }

        void DrawResultTable(ResultLayout l, MatchState state, bool framed = true)
        {
            var box = new Rect(l.Header.x, l.Header.y, l.Header.width, l.Rows[7].yMax - l.Header.y);
            if (framed) Frame(box, brassTex, insetFill); else GUI.DrawTexture(box, insetFill); // AI-472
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
        }

        void DrawRematch(HudLayout h, ResultLayout l, RematchStatus status, float now)
        {
            bool request = FirstMatchResultScreen.OffersRematch(status);
            bool cancel = status == RematchStatus.Waiting;
            var action = request ? l.Rematch : cancel ? l.CancelRematch : l.RematchDead;
            if (rematchSession != null)
            {
                string ScreenPoint(Rect rect) => Mathf.RoundToInt(rect.center.x * h.Scale) + "," + Mathf.RoundToInt(rect.center.y * h.Scale);
                var probe = "state=" + status + " action=" + ScreenPoint(action) + " menu=" + ScreenPoint(l.Menu);
                if (rematchUiLog != probe) { rematchUiLog = probe; Debug.Log("AI272_RESULT_UI " + probe); }
            }

            if (l.RematchNote.height > 0)
            {
                rematchNoteStyle ??= new GUIStyle(info2) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                rematchNoteStyle.fontSize = buttonOn.fontSize;
                GUI.Label(l.RematchNote, FirstMatchResultScreen.RematchText(status), rematchNoteStyle);
            }
            if (l.RematchDead.height > 0)
            {
                bool was = GUI.enabled; GUI.enabled = false;
                Fitted(l.RematchDead, FirstMatchResultScreen.RematchText(status), button); GUI.enabled = was;
            }
            if ((request || cancel) && action.height > 0 && GUI.Button(action, request ? "REMATCH" : "CANCEL", buttonOn) && Accept(now))
                rematchSession?.VoteRematch(request);
            if (GUI.Button(l.Menu, "BACK TO MENU", buttonOn)) BackToMenu(now);
        }
    }
}
