using System;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-481: the unfinished online match. Where its record lives, and the panel a cold start shows over the main menu:
    // REJOIN MATCH or NO THANKS, then RECONNECTING / SYNCING until the lobby's usual launch takes over.
    public sealed partial class FirstMatchFlow
    {
        const string RejoinKey = "ash.rejoin";
        bool rejoinChecked, rejoinOffer, rejoining;
        string rejoinLog = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseRejoinStore()
        {
            RejoinStore.Load = () => PlayerPrefs.GetString(RejoinKey, "");
            RejoinStore.Save = text => { if (text.Length > 0) PlayerPrefs.SetString(RejoinKey, text); else PlayerPrefs.DeleteKey(RejoinKey); PlayerPrefs.Save(); };
        }

        // Looked at once, when the menu is first drawn.
        public bool RejoinShown
        {
            get
            {
                if (!rejoinChecked)
                {
                    rejoinChecked = true;
                    var action = MatchRejoin.Decide(RejoinPhase.Menu, UnfinishedMatch.Read(RejoinStore.Text, Application.version, DateTimeOffset.UtcNow, out _));
                    rejoinOffer = action == RejoinAction.OfferRejoin && OnlineAvailable;
                    if (action == RejoinAction.ClearAndShowMenu) RejoinStore.Clear();
                }
                rejoining &= OnlineVisible;
                return rejoinOffer || rejoining;
            }
        }

        void Rejoin(float now)
        {
            if (!Accept(now)) return;
            rejoinOffer = false;
            if (OpenRoom(new MatchSessionRequest { Mode = MatchSessionMode.Room, Rejoin = RejoinStore.Text, HeroFor = ResolveHero })) rejoining = OnlineVisible = true;
            else Toast("That match is over or no longer open.");
        }

        void DrawRejoin(HudLayout h, float now)
        {
            Backdrop(h);
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 32, 380), x = h.InsetL + (inner - w) * .5f, button = Mathf.Max(52, h.ControlH);
            float height = fu * 8 + button * 2 + 44, y = Mathf.Max(h.InsetT + 8, (h.Height - height) * .5f);
            var panel = new Rect(x, y, w, height);
            GUI.DrawTexture(panel, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill); Outline(panel, Hex("#C69B68"), 1);
            var title = new Rect(x + 16, y + 12, w - 32, fu * 2.4f);
            var body = new Rect(x + 16, title.yMax + 4, w - 32, fu * 4.6f);
            var top = new Rect(x + 16, body.yMax + 8, w - 32, button);
            var bottom = new Rect(x + 16, top.yMax + 10, w - 32, button);

            bool failed = !rejoinOffer && (room == null || room.Phase == RoomPhase.Failed);
            bool syncing = room is IRejoinSession s && s.Rejoin == RejoinPhase.Syncing;
            GUI.Label(title, rejoinOffer ? "Unfinished match" : failed ? (room?.Error == MatchRejoin.MissedText || room?.Error == MatchRejoin.AwayText ? "Match missed" : "No result") : syncing ? "SYNCING..." : "RECONNECTING...", lobbyHeader);
            GUI.Label(body, rejoinOffer ? "You were in an online match. Your place is held for a short time." : failed ? (room?.Error ?? "") : "Getting you back into your match.", cardBlurb);

            var at = "state=" + (rejoinOffer ? "offer" : failed ? "failed" : syncing ? "syncing" : "joining") + " top=" + Mathf.RoundToInt(top.center.x * h.Scale) + "," + Mathf.RoundToInt(top.center.y * h.Scale) + " bottom=" + Mathf.RoundToInt(bottom.center.x * h.Scale) + "," + Mathf.RoundToInt(bottom.center.y * h.Scale);
            if (rejoinLog != at) { rejoinLog = at; Debug.Log("AI481_REJOIN_UI " + at); } // screen pixels, for the two-browser driver

            if (rejoinOffer)
            {
                if (Btn(top, "REJOIN MATCH", lobbyPrimary, true)) Rejoin(now);
                else if (Btn(bottom, "NO THANKS", lobbySecondary) && Accept(now)) { rejoinOffer = false; RejoinStore.Clear(); Debug.Log("AI481_REJOIN_DECLINED"); }
            }
            else if (Btn(bottom, failed ? "BACK TO MENU" : "CANCEL", lobbySecondary) && Accept(now))
            {
                LeaveRoom(); rejoining = OnlineVisible = false; onlineStep = OnlineStep.Menu;
            }
        }
    }
}
