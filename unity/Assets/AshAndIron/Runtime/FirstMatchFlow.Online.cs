using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-253a: PLAY ONLINE. The lobby of the room-code match (D-256-01, unranked): create a room and share its code, or join with a code; both players READY; the match starts.
    // Logic and drawing only; the session is an IRoomSession from the registered "quantum" backend, so nothing here references Quantum or Photon.
    // Cancel works at every step (BACK, the CANCEL buttons and Esc): it leaves the room. The Runtime calls OnlineUpdate every frame and adopts the room through PendingRoom.
    public sealed partial class FirstMatchFlow
    {
        public const string OnlineBackend = "quantum";
        public bool OnlineVisible;
        public IRoomSession PendingRoom; // set only while a room match is being launched; FirstMatchRuntime.StartSessionIfRequested adopts it
        OnlineStep onlineStep;
        string joinCode = "", onlineNote = "";
        IRoomSession room;
        GUIStyle codeStyle, codeFrame; int codeUnits = -1;

        public static bool OnlineAvailable => MatchBackends.Has(OnlineBackend);
        public OnlineStep Step => onlineStep;
        public string JoinCode => joinCode;
        public IRoomSession Room => room;

        public bool OpenOnline(float now)
        {
            if (!OnlineAvailable || !SetupVisible || ConfirmVisible || SettingsVisible || !Accept(now)) return false;
            OnlineVisible = true; onlineStep = OnlineStep.Menu; joinCode = ""; onlineNote = ""; ToastText = ""; fromLink = false;
            Debug.Log("AI253A_LOBBY action=open"); return true;
        }

        // Back and Esc leave the room. A failed join returns to the keypad with the entered code.
        public void OnlineBack()
        {
            if (onlineStep == OnlineStep.Room)
            {
                bool editCode = CanEditFailedJoin;
                LeaveRoom();
                fromLink = false; // AI-509: from here on it is the ordinary online menu
                onlineStep = editCode ? OnlineStep.Join : OnlineStep.Menu;
                Debug.Log(editCode ? "AI253A_LOBBY action=edit-code" : "AI253A_LOBBY action=cancel-room");
            }
            else if (onlineStep == OnlineStep.Join && fromLink) CloseLinkPage();
            else if (onlineStep == OnlineStep.Join) { onlineStep = OnlineStep.Menu; joinCode = ""; onlineNote = ""; Debug.Log("AI253A_LOBBY action=cancel-join"); }
            else { OnlineVisible = false; onlineNote = ""; Debug.Log("AI253A_LOBBY action=close"); }
        }

        bool CanEditFailedJoin => room != null && !room.IsHost && room.Phase == RoomPhase.Failed;

        void LeaveRoom() { if (room != null) { try { room.Stop(); } catch (System.Exception e) { Debug.LogWarning("AI253A_LEAVE " + e.GetType().Name); } } room = null; onlineNote = ""; }

        bool OpenRoom(MatchSessionRequest req)
        {
            LeaveRoom();
            req.HeroKitRuleVersion = RoomHeroKits.RuleVersion;
            req.HeroKitFor = RoomHeroKitStore.ReadCode;
            req.DecodeHeroKit = RoomHeroKits.TryDecode;
            var s = MatchBackends.Create(OnlineBackend) as IRoomSession;
            if (s == null) { onlineNote = "Online matches are not available in this build."; return false; }
            if (!s.Start(req)) { onlineNote = s.Status.Length > 0 ? s.Status : "Could not open the room."; return false; }
            room = s; onlineStep = OnlineStep.Room; onlineNote = ""; roomRolls.Clear();
            Debug.Log("AI253A_ROOM_CODE tag=" + RoomCodes.LogTag(s.RoomCode) + " role=" + (s.IsHost ? "host" : "guest"));
            return true;
        }

        public bool CreateRoom(float now)
        {
            if (!Accept(now)) return false;
            var st = FirstMatchSetup.OnlineSettings(MapId, StartSettings); // AI-270: never First Land
            if (MapId == FirstMatchSettings.FirstLand) st = FirstMatchSetup.SettingsForMap(st.map, Settings, bankOverrides); // AI-428: the host's own bank and cap follow
            onlineNote = FirstMatchSettings.Validate(st, out _);
            if (onlineNote.Length > 0) return false;
            if (!OpenRoom(new MatchSessionRequest { Mode = MatchSessionMode.Room, RoomCode = "", Map = st.map, Race = Choice.playerRace, Opponent = FirstMatchSetup.Opponent(Choice), Difficulty = Choice.difficulty, PopulationCap = st.populationCap, Starting = st.starting, HeroFor = RoomHero })) return false;
            // The room plays the PvP ruleset (D-267): an offline choice of Hall tiers or deposit limits must not stop anyone from hosting.
            if (st.progression || System.Array.Exists(st.stock, n => n != 0) || System.Array.Exists(st.workers, n => n != 0))
                onlineNote = "Online has its own rules for Hall tiers and resource sites.";
            return true;
        }

        public bool JoinRoom(float now)
        {
            if (!RoomCodes.Valid(joinCode)) { onlineNote = "A room code has " + RoomCodes.Length + " characters."; return false; }
            if (!Accept(now)) return false;
            InviteLink.ClearAddress(); // AI-509: a reload must not try the link again
            return OpenRoom(new MatchSessionRequest { Mode = MatchSessionMode.Room, RoomCode = joinCode, Race = Choice.playerRace, HeroFor = RoomHero });
        }

        // AI-515: the room asks at each READY. A chosen hero is itself; PICK FOR ME keeps its roll per race while this room lasts.
        readonly System.Collections.Generic.Dictionary<string, int> roomRolls = new System.Collections.Generic.Dictionary<string, int>();
        public int RoomHero(string race)
        {
            if (HeroChoice(race) != PickForMe) return HeroChoice(race);
            if (!roomRolls.TryGetValue(race, out var roll)) roomRolls[race] = roll = ResolveHero(race);
            return roll;
        }
        // Race and hero can be changed on the room page until READY.
        public bool RoomChoiceOpen => OnlineVisible && onlineStep == OnlineStep.Room && room is IRoomChoice && !room.LocalReady &&
            (room.Phase == RoomPhase.Connecting || room.Phase == RoomPhase.Waiting || room.Phase == RoomPhase.Lobby);
        public bool OpenRoomRace(float now) => RoomChoiceOpen && OpenPick(PickKind.Player, true, now);
        public bool OpenRoomHero(float now) => RoomChoiceOpen && OpenHero(now);
        // The line under the code: the two races in seat order, the other one as far as it is known.
        public static string RoomSummary(IRoomSession r, RoomSetup s)
        {
            int seat = r.IsHost ? 0 : 1; var choice = r as IRoomChoice;
            string mine = choice?.LocalRace ?? s.RaceFor(seat), theirs = choice == null ? s.RaceFor(1 - seat) : choice.OpponentRace;
            string a = FirstMatchRaces.FactionName(mine), b = theirs != null && FirstMatchRaces.IsRace(theirs) ? FirstMatchRaces.FactionName(theirs) : "your friend";
            return (seat == 0 ? a + " vs " + b : b + " vs " + a) + "  ·  " + FirstMatchSetup.ShortName(s.Map) + "  ·  " + r.Players + "/2 in the room";
        }

        public void AddJoinChar(string s) { joinCode = RoomCodes.Normalize(joinCode + s); onlineNote = ""; }
        public void DelJoinChar() { if (joinCode.Length > 0) joinCode = joinCode.Substring(0, joinCode.Length - 1); onlineNote = ""; }

        // Every frame, before the lobby blocks the match: drive the session while we are in the lobby, and launch when it is running with a seat.
        public void OnlineUpdate(float dt)
        {
            PollInviteAddress();
            if (room == null || !OnlineVisible) return;
            room.Update(dt);
            if (room.Phase == RoomPhase.Running && room.Slot >= 0)
            {
                if (LaunchRoom(room)) { room = null; OnlineVisible = false; }
                else { LeaveRoom(); Toast("Could not start the online match."); }
                onlineStep = OnlineStep.Menu;
            }
        }

        public bool LaunchRoom(IRoomSession r)
        {
            var s = r.Setup; int slot = r.Slot;
            var m = FirstMatchSetup.DefaultsFor(s.Map);
            if (s.Cap > 0) m.populationCap = s.Cap;
            // The lobby always sends a positive cap and the full starting bank.
            if (s.Cap > 0 || s.Gold > 0 || s.Wood > 0 || s.Stone > 0) m.starting = new[] { s.Gold, s.Wood, s.Stone };
            var heroes = s.Heroes; // AI-459: both players' heroes, this seat's first
            roomRolls.Clear(); HeroVisible = false; KitHero = NoKit; Pick = PickKind.None; // AI-515: a picker left open goes with the lobby
            m.heroes = heroes != null && heroes.Length == 2 ? new[] { heroes[slot], heroes[1 - slot] } : new[] { 0, 0 };
            var oldChoice = Choice; bool oldMirror = FirstMatchSetup.MirrorPlayable;
            Choice = new MatchSetup { playerRace = s.RaceFor(slot), opponentRace = s.OtherRaceFor(slot), difficulty = oldChoice.difficulty, computerStyle = oldChoice.computerStyle }; // AI-136: online has no computer
            FirstMatchSetup.MirrorPlayable = true; againSettings = m; PendingRoom = r;
            bool ok;
            try { ok = Launch(); } finally { Choice = oldChoice; FirstMatchSetup.MirrorPlayable = oldMirror; againSettings = null; PendingRoom = null; }
            if (ok) DropInvite(); // AI-509: a match that started (a rejoined one too) spends the link
            Debug.Log("AI253A_LAUNCH slot=" + slot + " ok=" + (ok ? 1 : 0) + " player=" + s.RaceFor(slot) + " opponent=" + s.OtherRaceFor(slot) + " map=" + s.Map);
            return ok;
        }

        // ---- drawing ----
        void OnlineStyles(float scale)
        {
            if (codeStyle != null && codeUnits == styleUnits) return;
            codeUnits = styleUnits;
            codeStyle = new GUIStyle(lobbyTitle) { alignment = TextAnchor.MiddleCenter, richText = false, wordWrap = false, clipping = TextClipping.Overflow };
            codeStyle.normal.textColor = Hex("#EFBD71");
        }

        void DrawOnline(HudLayout h, float now)
        {
            Backdrop(h); OnlineStyles(h.CssScale);
            var l = FirstMatchOnlineScreen.Compute(h, onlineStep, LinkPage); var p = l.Panel; var e = Event.current;
            for (int i = 3; i >= 1; i--) Tint(new Rect(p.x - i * 5, p.y - i * 3, p.width + i * 10, p.height + i * 10), new Color(0, 0, 0, .12f));
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill);
            Outline(p, Hex("#C69B68"), 1); Outline(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), Hex("#19272B"), 1); Outline(new Rect(p.x + 5, p.y + 5, p.width - 10, p.height - 10), Hex("#64543C"), 1);
            if (onlineStep == OnlineStep.Menu)
            {
                GUI.Label(l.Title, FirstMatchOnlineScreen.MenuTitle, lobbyHeader);
                DrawOnlineInfo(l.Info, FirstMatchOnlineScreen.Info(MapId), cardBlurb);
                if (Btn(l.Primary, "CREATE ROOM", lobbyPrimary, true)) CreateRoom(now);
                else if (Btn(l.Secondary, "JOIN ROOM", lobbySecondary)) { onlineStep = OnlineStep.Join; joinCode = ""; onlineNote = ""; Debug.Log("AI253A_LOBBY action=join-open"); }
                else if (Btn(l.Tertiary, "BACK", lobbySecondary)) OnlineBack();
                else
                { // AI-479: the room's map, from the same sheet as the lobby's
                    int was = lobbySecondary.fontSize; var name = "MAP: " + FirstMatchSetup.ShortName(FirstMatchSetup.OnlineSettings(MapId, StartSettings).map).ToUpperInvariant();
                    float need = lobbySecondary.CalcSize(new GUIContent(name)).x; if (need > l.Map.width - 8) lobbySecondary.fontSize = Mathf.FloorToInt((was > 0 ? was : 14) * (l.Map.width - 8) / need);
                    bool tap = Btn(l.Map, name, lobbySecondary); lobbySecondary.fontSize = was; if (tap) OpenMapPick(now);
                }
            }
            else if (LinkPage) DrawLinkPage(l, now);
            else if (onlineStep == OnlineStep.Join)
            {
                var heading = Rect.MinMaxRect(l.Title.xMin, l.Title.yMin, l.Title.xMax, l.Code.yMin - 2);
                DrawOnlineInfo(heading, "Join a room", lobbyHeader);
                Frame(l.Code, brassTex, insetFill); codeStyle.fontSize = Mathf.RoundToInt(Mathf.Min(l.Code.height * .55f, 44)); GUI.Label(l.Code, FirstMatchOnlineScreen.Spaced(joinCode, RoomCodes.Length), codeStyle);
                for (int i = 0; i < l.Keys.Length; i++) if (Btn(l.Keys[i], FirstMatchOnlineScreen.Alphabet[i].ToString(), lobbyWrap, false, false)) AddJoinChar(FirstMatchOnlineScreen.Alphabet[i].ToString());
                if (Btn(l.Cancel, "CANCEL", lobbySecondary)) OnlineBack();
                else if (Btn(l.Del, "DEL", lobbySecondary)) DelJoinChar();
                else { bool full = joinCode.Length == RoomCodes.Length; bool go = Btn(l.Go, "JOIN", full ? lobbyPrimary : lobbyDisabled, full); if (go && full) JoinRoom(now); }
                if (e.type == EventType.KeyDown) // a desktop keyboard types the code too
                {
                    if (e.keyCode == KeyCode.Backspace) { DelJoinChar(); e.Use(); }
                    else if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && joinCode.Length == RoomCodes.Length) { JoinRoom(now); e.Use(); }
                    else if (e.character != 0) { AddJoinChar(e.character.ToString()); e.Use(); }
                }
            }
            else DrawRoom(l, now);
        }

        void DrawOnlineInfo(Rect rect, string info, GUIStyle normalStyle)
        {
            bool hasError = onlineNote.Length > 0;
            var style = hasError ? errorStyle : normalStyle;
            var text = hasError ? onlineNote : info;
            int font = ShrinkToHeight(rect, text, style);
            GUI.Label(rect, text, style);
            style.fontSize = font;
        }

        void DrawRoom(OnlineLayout l, float now)
        {
            var r = room;
            if (r == null) { onlineStep = OnlineStep.Menu; return; }
            bool host = r.IsHost, failed = r.Phase == RoomPhase.Failed;
            GUI.Label(l.Title, failed ? "Room unavailable" : host ? "Your room" : "Room joined", lobbyHeader);
            Frame(l.Code, brassTex, insetFill); codeStyle.fontSize = Mathf.RoundToInt(Mathf.Min(l.Code.height * .55f, 44)); Fit(new Rect(l.Code.x + 6, l.Code.y, l.Code.width - 12, l.Code.height), FirstMatchOnlineScreen.Spaced(r.RoomCode, RoomCodes.Length), codeStyle); // AI-515: inside its frame at 320 wide
            var link = host && !failed ? InviteLink.Build(Application.absoluteURL, r.RoomCode) : "";
            if (link.Length > 0) DrawShare(l.Copy, link, r.RoomCode, r.Phase == RoomPhase.Waiting); // AI-509: the host sends a link
            else if (Btn(l.Copy, copiedUntil > Time.unscaledTime ? "COPIED" : "COPY", lobbySecondary)) { Clipboard.Copy(r.RoomCode); copiedUntil = Time.unscaledTime + 2f; Debug.Log("AI253A_LOBBY action=copy"); }
            var s = r.Setup;
            if (s != null) { var line = RoomSummary(r, s); int was = ShrinkToHeight(l.Summary, line, info2); GUI.Label(l.Summary, line, info2); info2.fontSize = was; }
            GUI.Label(l.Status, FirstMatchOnlineScreen.StatusLine(r.Phase, host, r.Players, r.LocalReady, r.OpponentReady, r.Error), failed ? errorStyle : cardBlurb);
            bool canReady = r.Phase == RoomPhase.Lobby;
            if (!failed && r is IRoomChoice mine)
            {
                var race = mine.LocalRace ?? Choice.playerRace; bool open = RoomChoiceOpen; int pick = HeroChoice(race);
                if (ChoiceButton(l.Race, open ? "YOUR RACE" : "LOCKED", FirstMatchSetup.Name(race), open)) OpenRoomRace(now);
                if (ChoiceButton(l.Hero, open ? "HERO & SKILLS" : "LOCKED", pick == PickForMe ? "Pick for me" : FirstMatchSetupScreen.HeroShortName(race, pick), open)) OpenRoomHero(now);
            }
            if (failed && fromLink) { if (Btn(l.Primary, "MAIN MENU", lobbyPrimary, true) && Accept(now)) { CloseLinkPage(); return; } } // AI-509: a dead link is one tap from the menu
            else { bool tap = Btn(l.Primary, r.LocalReady ? "NOT READY" : "READY", canReady ? lobbyPrimary : lobbyDisabled, canReady); if (tap && canReady && Accept(now)) r.SetReady(!r.LocalReady); }
            if (Btn(l.Secondary, CanEditFailedJoin ? "EDIT CODE" : "CANCEL", lobbySecondary)) OnlineBack();
        }
        float copiedUntil;

        // A button with a small caption over the choice; dim and dead once READY has locked it.
        bool ChoiceButton(Rect r, string caption, string value, bool open)
        {
            GUI.DrawTexture(r, Grad(DarkFill, "#1D282B"), ScaleMode.StretchToFill); Outline(r, open ? Hex("#EFBD71") : Hex("#5A4C38"), 1);
            var old = GUI.color; if (!open) GUI.color = new Color(1, 1, 1, .55f);
            float half = (r.height - 4) * .5f;
            Fit(new Rect(r.x + 4, r.y + 2, r.width - 8, half), caption, cardState);
            var align = lobbySecondary.alignment; Fit(new Rect(r.x + 4, r.y + 2 + half, r.width - 8, half), value, lobbySecondary); lobbySecondary.alignment = align;
            GUI.color = old;
            return open && GUI.Button(r, GUIContent.none, plain);
        }
    }

    // COPY: the system clipboard. In the browser GUIUtility.systemCopyBuffer is unreliable, so a one-line jslib (Plugins/WebGL/AshClipboard.jslib) writes it inside the click.
    static class Clipboard
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AshClipboardWrite(string text);
        public static void Copy(string text) { try { AshClipboardWrite(text); } catch { GUIUtility.systemCopyBuffer = text; } }
#else
        public static void Copy(string text) { GUIUtility.systemCopyBuffer = text; }
#endif
    }
}
