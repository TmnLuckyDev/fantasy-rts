using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-270: an online (room) match. MENU never pauses the shared match: it offers RESUME, SURRENDER with one confirmation and the clock.
    public sealed partial class FirstMatchRuntime
    {
        bool surrenderAsk, surrenderSent, roomMatch; // roomMatch: the session was adopted from the lobby (the local Quantum session is an IRoomSession too)
        GUIStyle identityStyle, troubleStyle;
        readonly FirstMatchStallWatch stall = new FirstMatchStallWatch(); // AI-470

        // Developer showcase for screenshots without the game servers: ?backend=quantum&olshow=menu shows the online menu over the local session,
        // olshow=won|left|lost|hall|mismatch ends it after 2 s with that reason, and olshow=stall acts a lost connection from then on (the session
        // plays on behind it). A real room match ignores it.
        static string onlineShow;
        static string OnlineShow
        {
            get
            {
                if (onlineShow != null) return onlineShow;
                onlineShow = "";
                var url = Application.absoluteURL; var q = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
                if (q >= 0) foreach (var kv in url.Substring(q + 1).Split('&')) if (kv.StartsWith("olshow=")) onlineShow = kv.Substring(7);
                return onlineShow;
            }
        }
        bool OnlineMatch => session != null && (roomMatch || OnlineShow.Length > 0);
        string menuLog = "";

        void OnlineShowcaseTick()
        {
            if (roomMatch || OnlineShow.Length == 0) return;
            if (flow != null) flow.OnlineMatch = true;
            if (MatchView.Tick < 40 || state.outcome.Length > 0) return;
            var reason = OnlineShow == "won" ? "surrender" : OnlineShow == "left" ? "opponent_left" : OnlineShow == "lost" ? "connection_lost" : OnlineShow == "hall" ? "headquarters" : OnlineShow == "mismatch" ? "mismatch" : "";
            if (reason.Length == 0) return;
            state.outcome = reason == "connection_lost" || reason == "mismatch" ? "Draw" : "Victory"; state.outcomeReason = reason; paused = true;
        }
        Rect MenuArea() => OnlineMatch ? FirstMatchOnlineMenu.Compute(Hud()).Panel : Hud().SheetRect;

        // 0 = the top button, 1 = the bottom button of the online menu.
        void OnlineMenuTap(int button)
        {
            menuShut = Time.unscaledTime;
            if (stall.CanLeave) { surrenderAsk = false; if (button == 0) menuOpen = false; else LeaveMatch(); return; } // AI-470
            if (surrenderSent) { menuOpen = false; return; }
            if (surrenderAsk)
            {
                surrenderAsk = false;
                if (button == 0) Surrender(); else menuOpen = false;
            }
            else if (button == 0) menuOpen = false;
            else surrenderAsk = !Rejoining; // AI-482: a surrender would be dropped
        }

        void Surrender()
        {
            if (!OnlineMatch || state.outcome.Length > 0) return;
            surrenderSent = true; Debug.Log("AI270_SURRENDER tick=" + MatchView.Tick);
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Surrender), (text, reason) =>
            {
                if (text.Length == 0) return;
                surrenderSent = false; toast.Show("Surrender was not sent. Try again.", Time.unscaledTime); // the session refused the command
            });
        }

        // AI-470: once a rendered frame of a session match. Only a room match is watched (and the olshow=stall showcase).
        void ConnectionFrame(float dt)
        {
            bool unresolved = state.outcome.Length == 0;
            if (Rejoining) { stall.Step(unresolved, -1, false, dt); return; } // AI-481: MENU offers LEAVE MATCH after a while
            if (!roomMatch && OnlineShow == "stall" && MatchView.Tick >= 40) { stall.Step(unresolved, 0, false, dt); return; }
            if (roomMatch && session is IRoomHealth health) stall.Step(unresolved, health.ConfirmedTick, health.Connected, dt);
            else stall.Reset();
        }

        // AI-470: the way out of a match that no longer moves. This client leaves the room at once and shows a match with no result.
        void LeaveMatch()
        {
            if (!OnlineMatch || state.outcome.Length > 0) return;
            state.outcome = "Draw"; state.outcomeReason = "left"; paused = true; menuOpen = false; surrenderAsk = false;
            notice = FirstMatchResultScreen.Reason(state);
            Debug.Log("AI470_LEAVE tick=" + MatchView.Tick);
            session.Stop(); stall.Reset();
        }

        // AI-470: the calm banner. It takes no tap.
        void DrawTrouble(HudLayout h)
        {
            if (DrawRejoinBanner(h)) return; // AI-481
            if (!stall.Show || state.outcome.Length > 0 || menuOpen || overviewOpen) return;
            troubleStyle ??= new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Overflow, normal = { textColor = new Color(.98f, .86f, .5f) } };
            troubleStyle.fontSize = statusStyle.fontSize + 1;
            var r = FirstMatchOnlineMenu.TroubleRect(h, stall.CanLeave);
            DrawPiece(r); GUI.Label(r, stall.CanLeave ? FirstMatchOnlineMenu.WaitingLeaveLine : FirstMatchOnlineMenu.WaitingLine, troubleStyle);
        }

        void DrawOnlineMenu(HudLayout h)
        {
            var l = FirstMatchOnlineMenu.Compute(h);
            var at = "top=" + Mathf.RoundToInt(l.Top.center.x * h.Scale) + "," + Mathf.RoundToInt(l.Top.center.y * h.Scale) + " bottom=" + Mathf.RoundToInt(l.Bottom.center.x * h.Scale) + "," + Mathf.RoundToInt(l.Bottom.center.y * h.Scale);
            if (menuLog != at) { menuLog = at; Debug.Log("AI270_MENU_UI " + at); } // screen pixels from the top left, for the two-client driver
            DrawFrame(l.Panel);
            if (stall.CanLeave) // AI-470: a surrender cannot reach the server now; leaving can
            {
                GUI.Label(l.Title, FirstMatchOnlineMenu.Title, titleStyle);
                GUI.Label(l.Clock, "Match time " + FirstMatchOnlineMenu.Clock(MatchView.Tick), hintStyle);
                GUI.Label(l.Body, FirstMatchOnlineMenu.LeaveBody, hintStyle);
                if (Btn(l.Top, FirstMatchOnlineMenu.ResumeLabel, p2Style)) OnlineMenuTap(0);
                else if (Btn(l.Bottom, FirstMatchOnlineMenu.LeaveLabel, stopButtonStyle)) OnlineMenuTap(1);
                return;
            }
            GUI.Label(l.Title, surrenderAsk ? FirstMatchOnlineMenu.ConfirmTitle : FirstMatchOnlineMenu.Title, titleStyle);
            GUI.Label(l.Clock, "Match time " + FirstMatchOnlineMenu.Clock(MatchView.Tick), hintStyle);
            GUI.Label(l.Body, surrenderSent ? FirstMatchOnlineMenu.SentBody : surrenderAsk ? FirstMatchOnlineMenu.ConfirmBody : FirstMatchOnlineMenu.Body, hintStyle);
            if (surrenderSent) { if (Btn(l.Top, FirstMatchOnlineMenu.ResumeLabel, p2Style)) OnlineMenuTap(0); return; }
            if (!surrenderAsk && Btn(l.Comfort, FirstMatchComfort.ButtonText, p2Style)) { flow?.OpenComfort(Time.unscaledTime); return; } // AI-473: the match keeps running
            if (Rejoining) // AI-482: RESUME works, SURRENDER is grey
            {
                if (Btn(l.Top, FirstMatchOnlineMenu.ResumeLabel, p2Style)) OnlineMenuTap(0);
                Locked(true); Btn(l.Bottom, FirstMatchOnlineMenu.SurrenderLabel, stopButtonStyle); Locked(false);
                return;
            }
            if (Btn(l.Top, surrenderAsk ? FirstMatchOnlineMenu.YesLabel : FirstMatchOnlineMenu.ResumeLabel, surrenderAsk ? stopButtonStyle : p2Style)) OnlineMenuTap(0);
            else if (Btn(l.Bottom, surrenderAsk ? FirstMatchOnlineMenu.KeepLabel : FirstMatchOnlineMenu.SurrenderLabel, surrenderAsk ? p2Style : stopButtonStyle)) OnlineMenuTap(1);
        }

        // The opponent's race, seat colour and the clock, in a small plate on the land under the top bar.
        void DrawOpponentLine(HudLayout h)
        {
            if (!OnlineMatch || menuOpen || sheet != SheetKind.None || overviewOpen) return;
            identityStyle ??= new GUIStyle(hintStyle) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            identityStyle.fontSize = hintStyle.fontSize;
            var text = FirstMatchOnlineMenu.Identity(FirstMatchRaces.RaceOf(state, FirstMatchRaces.ComputerTeam), MatchView.Tick, FirstMatchOnlineMenu.IdentityRoom(h), t => identityStyle.CalcSize(new GUIContent(t)).x); // AI-482
            var r = FirstMatchOnlineMenu.IdentityRect(h, identityStyle.CalcSize(new GUIContent(text)).x);
            var old = GUI.color; GUI.color = new Color(1, 1, 1, .7f); GUI.DrawTexture(r, blackTexture); GUI.color = old;
            FirstMatchSeatColour.Observe(state);
            GUI.DrawTexture(new Rect(r.x + 6, r.center.y - 5, 10, 10), SeatDot(FirstMatchSeatColour.Of(FirstMatchRaces.ComputerTeam)));
            GUI.Label(new Rect(r.x + 21, r.y, r.width - 21, r.height), text, identityStyle);
        }

        // The end of a session match, latched once. A room match's end carries its reason (surrender, opponent left, connection lost, headquarters).
        void LatchOutcome(IMatchView v)
        {
            if (v.Outcome == ViewOutcome.None || state.outcome.Length > 0) return;
            state.outcome = v.Outcome == ViewOutcome.Victory ? "Victory" : v.Outcome == ViewOutcome.Defeat ? "Defeat" : "Draw";
            state.outcomeReason = v.OutcomeReason ?? "";
            paused = true; menuOpen = false; surrenderAsk = false;
            notice = state.outcome + ". " + FirstMatchResultScreen.Reason(state);
            int resultTick = (session as IRematchSession)?.ResultTick ?? 0;
            Debug.Log("AI270_OUTCOME result=" + state.outcome + " reason=" + state.outcomeReason + " tick=" + (resultTick > 0 ? resultTick : v.Tick));
        }
    }
}
