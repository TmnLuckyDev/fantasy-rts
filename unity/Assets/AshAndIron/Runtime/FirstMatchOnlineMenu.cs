using System;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-270: the MENU of an online match and the small opponent line. Pure layout (HUD layout units) and words. The match keeps running under the menu.
    // Top button: RESUME, or YES, SURRENDER once asked. Bottom button: SURRENDER, or KEEP PLAYING once asked, so a double tap never surrenders.
    public struct OnlineMenuLayout { public Rect Panel, Title, Clock, Body, Top, Bottom, Comfort; }

    public static class FirstMatchOnlineMenu
    {
        public const string Title = "Menu", ConfirmTitle = "Surrender?", ResumeLabel = "RESUME", SurrenderLabel = "SURRENDER", YesLabel = "YES, SURRENDER", KeepLabel = "KEEP PLAYING",
            Body = "The match keeps running.", ConfirmBody = "You lose the match. This cannot be undone.", SentBody = "Surrendering...";
        // AI-470: connection trouble.
        public const string LeaveLabel = "LEAVE MATCH", LeaveBody = "Leaving ends your match with no result.", WaitingLine = "Waiting for the connection...", WaitingLeaveLine = "Waiting for the connection...\nOpen MENU to leave.";

        // The banner: on the land under the top bar, the opponent line and the floating minimap, never over the command block.
        public static Rect TroubleRect(HudLayout h, bool leave)
        {
            float fu = FirstMatchHud.FontUnits(h.CssScale) + 1, inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 2 * FirstMatchHud.Margin, 380);
            float height = (leave ? 2 : 1) * fu * 1.4f + 16;
            float y = FirstMatchGoal.SlotTop(h, true); if (h.MiniBig.height > 0) y = Mathf.Max(y, h.MiniBig.yMax);
            y = Mathf.Min(y + 8, h.Bottom.y - height - 4);
            return new Rect(h.InsetL + (inner - w) * .5f, y, w, height);
        }

        public static OnlineMenuLayout Compute(HudLayout h)
        {
            var l = new OnlineMenuLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, pad = 14, pw = Mathf.Min(inner - 32, 300), w = pw - 2 * pad;
            float titleH = fu * 2f, clockH = fu * 1.5f, bodyH = fu * 2.8f, button = Mathf.Max(52, h.ControlH), g = 10;
            float ph = pad + titleH + clockH + bodyH + g + button + g + button + g + button + pad; // AI-473: COMFORT under the other two
            float x = h.InsetL + (inner - pw) * .5f, y = Mathf.Max(h.Top.yMax + 4, (h.Top.yMax + h.Bottom.y - ph) * .5f);
            l.Panel = new Rect(x, y, pw, ph); y += pad;
            l.Title = new Rect(x + pad, y, w, titleH); y += titleH;
            l.Clock = new Rect(x + pad, y, w, clockH); y += clockH;
            l.Body = new Rect(x + pad, y, w, bodyH); y += bodyH + g;
            l.Top = new Rect(x + pad, y, w, button); y += button + g;
            l.Bottom = new Rect(x + pad, y, w, button); y += button + g;
            l.Comfort = new Rect(x + pad, y, w, button);
            return l;
        }

        // Minutes and seconds of the match tick (20 per second).
        public static string Clock(int tick) { int s = Mathf.Max(0, tick) / 20; return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

        // The line under the top bar: who you face (their seat colour is the swatch before it) and the match clock. The room has no player names.
        public static string Identity(string race, int tick) => "Opponent: " + FirstMatchSetup.Name(race) + "  ·  " + Clock(tick);
        // AI-482: the floating minimap stands to the right of the line. The label gets shorter until the clock is whole.
        public static string Identity(string race, int tick, float room, Func<string, float> width)
        {
            var text = Identity(race, tick);
            if (width(text) <= room) return text;
            text = "vs " + FirstMatchSetup.Name(race) + "  ·  " + Clock(tick);
            return width(text) <= room ? text : FirstMatchSetup.Name(race) + " " + Clock(tick);
        }
        // The widest text the plate can hold: up to the minimap where that shares its height, else up to the screen's edge.
        public static float IdentityRoom(HudLayout h)
        {
            var plate = IdentityRect(h, 0);
            float right = h.MiniBig.width > 0 && h.MiniBig.y < plate.yMax ? h.MiniBig.x - 4 : h.Width - h.InsetR - FirstMatchHud.Margin;
            return right - plate.xMax;
        }
        public static Rect IdentityRect(HudLayout h, float textWidth) { float t = FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 4; return new Rect(h.InsetL + FirstMatchHud.Margin, h.Top.yMax + 2, textWidth + 24, t); }
    }

    // AI-470: has an online match stopped getting ticks? Presentation only. Short hiccups never show: the banner needs ShowAfter seconds with no
    // new confirmed tick (StartShowAfter before the first one), and it goes the moment a tick arrives. One long frame counts as MaxStep.
    public sealed class FirstMatchStallWatch
    {
        public const float ShowAfter = 2f, StartShowAfter = 8f, LeaveAfter = 4f, MaxStep = .25f;
        float quiet; int tick = int.MinValue; bool moved;
        public bool Show { get; private set; }
        public bool CanLeave { get; private set; } // LeaveAfter seconds after the banner came

        public void Reset() { quiet = 0; tick = int.MinValue; moved = false; Show = CanLeave = false; }

        public void Step(bool unresolved, int confirmedTick, bool connected, float dt)
        {
            if (!unresolved) { Reset(); return; }
            if (confirmedTick > tick)
            {
                moved |= tick >= 0; tick = confirmedTick;
                if (connected) { quiet = 0; Show = CanLeave = false; return; }
            }
            quiet += Mathf.Clamp(dt, 0f, MaxStep);
            float after = moved ? ShowAfter : StartShowAfter;
            if (!connected) quiet = Mathf.Max(quiet, after);
            Show = quiet >= after; CanLeave = quiet >= after + LeaveAfter;
        }
    }
}
