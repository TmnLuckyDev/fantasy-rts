using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-481: the banner while this player is on the way back into the match, or the other one is.
    public sealed partial class FirstMatchRuntime
    {
        string rejoinBanner = "";

        bool Rejoining => roomMatch && session is IRejoinSession r && r.Rejoin != RejoinPhase.Playing;

        // AI-482: on the way back every order is dropped, so none can be started: what was half given is put away, the order controls are grey and a tap on
        // the land does nothing. Looking around, MENU and LEAVE MATCH keep working, and nothing has to be restored when play resumes.
        void LockOrders()
        {
            Disarm(); if (placing.Active) CancelPlacement(); CloseSheet(); economyOpen = buildOpen = surrenderAsk = recruitFinger = false; wallDrag.Reset(); ClearCardTouches();
        }
        static readonly Color LockedTint = new Color(.55f, .55f, .55f, 1f);
        // Around the drawing of an order control: grey and deaf while locked.
        void Locked(bool on) { GUI.enabled = !on; GUI.color = on ? LockedTint : Color.white; }

        bool DrawRejoinBanner(HudLayout h)
        {
            var text = "";
            if (roomMatch && session is IRejoinSession r && state.outcome.Length == 0)
                text = r.Rejoin == RejoinPhase.Syncing ? "SYNCING..." : r.Rejoin != RejoinPhase.Playing ? "RECONNECTING..." : r.PeerSecondsLeft >= 0 ? "Opponent reconnecting (" + r.PeerSecondsLeft + " s)" : "";
            var kind = text.Length == 0 ? "none" : text.StartsWith("Opponent") ? "opponent" : text.Substring(0, text.Length - 3).ToLowerInvariant();
            if (rejoinBanner != kind) { rejoinBanner = kind; Debug.Log("AI481_BANNER " + kind + (kind == "opponent" ? " " + text : "")); }
            if (text.Length == 0) return false;
            if (menuOpen || overviewOpen) return true;
            bool leave = Rejoining && stall.CanLeave;
            troubleStyle ??= new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Overflow, normal = { textColor = new Color(.98f, .86f, .5f) } };
            troubleStyle.fontSize = statusStyle.fontSize + 1;
            var rect = FirstMatchOnlineMenu.TroubleRect(h, leave);
            DrawPiece(rect); GUI.Label(rect, leave ? text + "\nOpen MENU to leave." : text, troubleStyle);
            return true;
        }
    }
}
