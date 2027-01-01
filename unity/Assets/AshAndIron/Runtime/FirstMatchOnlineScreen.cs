using UnityEngine;

namespace AshAndIron.Game
{
    // AI-253a: PLAY ONLINE (room-code match). Pure layout in HUD layout units, like FirstMatchSetupScreen: three steps in one war-table panel.
    //   Menu: CREATE ROOM, JOIN ROOM, MAP and BACK.   Join: the code, a keypad of the 31 code characters, CANCEL / DEL / JOIN.   Room: the code and COPY, the match line, the status, your race and hero, READY, CANCEL (two columns on a wide screen).
    // Every button is at least ControlH (48 dp) high and, on the keypad, wide. scripts/menu-geometry.mjs mirrors Compute (keep in sync).
    public enum OnlineStep { Menu = 0, Join = 1, Room = 2 }

    public struct OnlineLayout
    {
        public Rect Panel, Title, Info, Code, Copy, Summary, Status, Primary, Secondary, Map, Tertiary, Del, Go, Cancel; // AI-479: Map shares the BACK row
        public Rect Race, Hero; // AI-515: your own choice on the room page
        public Rect[] Keys;
        public int Cols;
        public float Bottom;
    }

    public static class FirstMatchOnlineScreen
    {
        public const string Alphabet = AshAndIron.Game.View.RoomCodes.Alphabet;
        public const string MenuTitle = "Play online", MenuInfo = "A friendly match against a friend, not ranked. Create a room and send its code, or join with a code you were sent.";
        public const string FirstLandInfo = "Create a room and send its code, or join with a code. First Land is offline only, so your room uses Ashford Classic.";
        public static string Info(string map) => map == AshAndIron.Game.Rules.FirstMatchSettings.FirstLand ? FirstLandInfo : MenuInfo;

        public const string LinkTitle = "Join your friend", LinkText = "Tap JOIN to enter your friend's room.";

        // AI-509: `link` is the join page an invite link opens: the code, one line, JOIN and MAIN MENU, no keypad (Keys stays null).
        public static OnlineLayout Compute(HudLayout h, OnlineStep step, bool link = false)
        {
            link &= step == OnlineStep.Join;
            var l = new OnlineLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, g = 10, pad = 16, prim = Mathf.Max(56, ctl + 8);
            bool columns = step == OnlineStep.Room && h.Width > h.Height; // AI-515: the choices stand beside the room's facts
            float pw = Mathf.Min(inner - 32, h.Wide(step == OnlineStep.Join && !link || columns ? 760 : 420)), x = h.InsetL + (inner - pw) * .5f, w0 = pw - 2 * pad, x0 = x + pad, titleH = fu * 2.2f;
            int cols = 0;
            float keyGap = 4;
            if (step == OnlineStep.Join && !link)
            {
                float room = h.Height - h.InsetT - h.InsetB - 16;
                cols = Mathf.Max(4, Mathf.FloorToInt((w0 + keyGap) / (ctl + keyGap)));
                int rows = (Alphabet.Length + cols - 1) / cols;
                if (2 * pad + titleH + 6 + Mathf.Max(56, ctl) + 2 * g + (rows + 1) * ctl + (rows - 1) * keyGap > room)
                {
                    float u = h.UnitsPerCss;
                    pad = 4 * u; g = 2 * u; keyGap = 2 * u; titleH = fu * 1.5f;
                    pw = Mathf.Min(inner - 8 * u, 760 * u); x = h.InsetL + (inner - pw) * .5f;
                    w0 = pw - 2 * pad; x0 = x + pad;
                    cols = Mathf.Max(4, Mathf.FloorToInt((w0 + keyGap) / (ctl + keyGap)));
                }
            }
            float y = pad; // relative to the panel top
            l.Title = new Rect(x0, y, w0, titleH); y += titleH + 6;
            if (step == OnlineStep.Menu)
            {
                l.Info = new Rect(x0, y, w0, fu * 3.9f); y += fu * 3.9f + g;
                l.Primary = new Rect(x0, y, w0, prim); y += prim + g;
                l.Secondary = new Rect(x0, y, w0, ctl); y += ctl + g;
                float mapW = (w0 - g) * .66f; l.Map = new Rect(x0, y, mapW, ctl); l.Tertiary = new Rect(x0 + mapW + g, y, w0 - mapW - g, ctl); y += ctl;
            }
            else if (link)
            {
                l.Code = new Rect(x0, y, w0, Mathf.Max(72, fu * 4.6f)); y += l.Code.height + g;
                l.Info = new Rect(x0, y, w0, fu * 2.6f); y += fu * 2.6f + g;
                float touch = Mathf.Max(ctl, 48f * Mathf.Max(1f, h.PxPerCss) / h.Scale); // 48 CSS px on the narrowest phones too
                l.Go = new Rect(x0, y, w0, Mathf.Max(prim, touch)); y += l.Go.height + g;
                l.Cancel = new Rect(x0, y, w0, touch); y += touch;
            }
            else if (step == OnlineStep.Join)
            {
                l.Code = new Rect(x0, y, w0, keyGap == 4 ? Mathf.Max(56, ctl) : Mathf.Max(38 * h.UnitsPerCss, fu * 1.8f)); y += l.Code.height + g;
                int n = Alphabet.Length, rows = (n + cols - 1) / cols; float kw = (w0 - (cols - 1) * keyGap) / cols;
                l.Cols = cols; l.Keys = new Rect[n];
                for (int i = 0; i < n; i++) l.Keys[i] = new Rect(x0 + (i % cols) * (kw + keyGap), y + (i / cols) * (ctl + keyGap), kw, ctl);
                y += rows * (ctl + keyGap) - keyGap + g;
                float bw = (w0 - 16) / 3f;
                l.Cancel = new Rect(x0, y, bw, ctl); l.Del = new Rect(x0 + bw + 8, y, bw, ctl); l.Go = new Rect(x0 + 2 * (bw + 8), y, bw, ctl); y += ctl;
            }
            else
            {
                float col = columns ? (w0 - g) * .5f : w0, x1 = columns ? x0 + col + g : x0, top0 = y;
                float codeH = Mathf.Max(72, fu * 4.6f), copyW = Mathf.Max(96, ctl * 2), touch = Mathf.Max(ctl, 48f * h.UnitsPerCss), side = Mathf.Max(touch, fu * 2.9f), half = (col - g) * .5f;
                l.Code = new Rect(x0, y, col - copyW - 8, codeH); l.Copy = new Rect(x0 + col - copyW, y, copyW, codeH); y += codeH + g;
                l.Summary = new Rect(x0, y, col, fu * 2.6f); y += fu * 2.6f + 4;
                l.Status = new Rect(x0, y, col, fu * 3.9f); y += fu * 3.9f;
                float left = y; y = columns ? top0 : y + g;
                l.Race = new Rect(x1, y, half, side); l.Hero = new Rect(x1 + half + g, y, col - half - g, side); y += side + g;
                l.Primary = new Rect(x1, y, col, prim); y += prim + g;
                l.Secondary = new Rect(x1, y, col, ctl); y = Mathf.Max(left, y + ctl);
            }
            float panelH = y + pad, top = h.InsetT + 8, bottom = h.Height - h.InsetB - 8, py = Mathf.Max(top, top + (bottom - top - panelH) * .5f);
            l.Panel = new Rect(x, py, pw, panelH);
            l.Title.y += py; l.Info.y += py; l.Code.y += py; l.Copy.y += py; l.Summary.y += py; l.Status.y += py; l.Primary.y += py; l.Secondary.y += py; l.Tertiary.y += py; l.Map.y += py; l.Del.y += py; l.Go.y += py; l.Cancel.y += py; l.Race.y += py; l.Hero.y += py;
            if (l.Keys != null) for (int i = 0; i < l.Keys.Length; i++) l.Keys[i].y += py;
            l.Bottom = l.Panel.yMax;
            return l;
        }

        // "K 7 M _ _": the typed characters, then a dash for each one still missing.
        public static string Spaced(string code, int length)
        {
            var b = new System.Text.StringBuilder();
            for (int i = 0; i < length; i++) { if (i > 0) b.Append(' '); b.Append(i < code.Length ? code[i] : '_'); }
            return b.ToString();
        }

        // The status line of the room step, from the session's facts. Pure so a fixture can pin the words.
        public static string StatusLine(AshAndIron.Game.View.RoomPhase phase, bool host, int players, bool localReady, bool opponentReady, string error)
        {
            switch (phase)
            {
                case AshAndIron.Game.View.RoomPhase.Connecting: return "Connecting to the game servers...";
                case AshAndIron.Game.View.RoomPhase.Failed: return error.Length > 0 ? error : "Something went wrong.";
                case AshAndIron.Game.View.RoomPhase.Waiting: return host ? "Waiting for your opponent. Send them the link or the code." : players < 2 ? AshAndIron.Game.View.RoomHost.Left : "Checking the room...";
                case AshAndIron.Game.View.RoomPhase.Lobby: return localReady ? "You are ready. Waiting for your opponent to be ready." : opponentReady ? "Your opponent is ready. Tap READY to start." : "Your opponent joined. Tap READY when you are.";
                case AshAndIron.Game.View.RoomPhase.Starting: return "Both ready. Starting the match...";
                case AshAndIron.Game.View.RoomPhase.Running: return "Starting the match...";
                default: return "";
            }
        }
    }
}
