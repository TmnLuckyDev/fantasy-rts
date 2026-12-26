using UnityEngine;

namespace AshAndIron.Game
{
    // AI-033: pure HUD geometry in layout units (screen pixels / scale). Presentation only, never serialized.
    // AI-087: the bottom block is a fixed strip (IDLE, selection panel with its X, minimap) over a constant 2 x 4 command card.
    // Its height never depends on the selection, so IsHud and the camera keep one boundary for the whole match.
    // AI-443: the strip has no minimap tile any more; the floating one (MiniBig) is the small map, and the selection panel takes the room.
    public struct HudLayout
    {
        public float Scale, Width, Height, InsetL, InsetR, InsetT, InsetB, ControlH, StripH;
        public Rect Top, Bottom, Menu, Base, Notice, Idle, SelectMode, Selection, SelEmpty, Deselect, Portrait, SelLine1, SelLine2, SelLine3, SelWide1, SelWide2, SelBar, Toast, UpperRow, LowerRow, SheetRect, AlertBtn, HqBar, MiniBig, Stop, StopRow;
        public Rect[] Resources;
        // Card4: upper slots 0-3 and lower slots 4-7. Card3: the lower row as three wide slots. Sheet: the MENU items.
        public Rect[] Card4, Card3, Sheet;
        public float TopPixels => Top.height * Scale;
        public float BottomPixels => Bottom.height * Scale;
        // Screen pixels, origin bottom-left (Unity input space).
        public bool IsHud(float pixelY, float screenHeight) => pixelY < BottomPixels || pixelY > screenHeight - TopPixels;
        public Rect ToPixels(Rect r) => new Rect(r.x * Scale, (Height - r.yMax) * Scale, r.width * Scale, r.height * Scale);
        // AI-127 (from Codex 964ab23): a world selection box clipped to the land between the bars, in screen pixels.
        public Rect ClipWorldBox(Rect box, float screenHeight) =>
            Rect.MinMaxRect(box.xMin, Mathf.Max(box.yMin, BottomPixels), box.xMax, Mathf.Min(box.yMax, screenHeight - TopPixels));
    }

    public static class FirstMatchHud
    {
        public const float TopBarH = 104f, Gap = 4f, Margin = 8f, MinFont = 14f, MinWidthDp = 48f, StripMin = 62f, BottomMargin = 8f,
            IdleW = 76f, SheetW = 168f, PortraitSize = 40f;
        // AI-127: PC wording. Touch keeps the AI-087 text.
        public const string DesktopMissNotice = "Outside the map. Click the land.";
        public static string EmptySelection(bool desktop, bool selectMode) =>
            selectMode ? (desktop ? "SELECT ON\nClick units" : "SELECT ON\nTap units") : desktop ? "NO UNIT\nClick a unit" : "NO UNIT\nTap a unit";
        // AI-110: the first notice names the touch scheme; Say turns it into the PC one.
        const string TouchCameraNotice = "Drag empty ground to pan. Pinch to zoom.";
        public const string StartNotice = "Tap a unit to select, or hold then drag a box. " + TouchCameraNotice; // AI-418
        const string DesktopStartNotice = "Click a unit or drag a box to select. Arrows pan, the wheel zooms.";
        // AI-110 (AI-127 finding 2): touch wording to PC wording at draw time. An unarmed order is a right click on PC; an armed
        // command, a card button and a selection are a left click. Logs keep the touch text.
        public static string Say(string text, bool desktop)
        {
            if (!desktop || string.IsNullOrEmpty(text)) return text;
            return text.Replace(StartNotice, DesktopStartNotice).Replace("lift to build", "release to build").Replace("hold then drag to box", "drag to box").Replace(TouchCameraNotice, "Arrows pan, the wheel zooms.").Replace("Drag cancels.", "Right-click cancels.")
                .Replace("Tap the ground to move the ", "Click the ground to move the ").Replace("Tap selects or orders", "Click selects, right-click orders")
                .Replace("Tap the ground to move", "Right-click the ground to move").Replace("then tap the ground", "then right-click the ground")
                .Replace("Tap ", "Click ").Replace("tap ", "click ");
        }
        // The MENU sheet counts as HUD while open, for MenuGrace after an item closed it, and (AI-110) for MenuGrace after a
        // press on MENU, so a second tap in the same frame cannot reach the land before the sheet is drawn.
        public static bool SheetGuard(bool open, float now, float shut, float press, float grace) => open || now - shut < grace || now - press < grace;
        public const int CardRows = 2, CardCols = 4, SheetItems = 5;
        public const string EndedNotice = "Match ended. Tap NEW to start another match.";
        // Text is 14 layout units, never below 14 CSS px: below scale 1 the layout size grows so the rendered size stays 14 px.
        public const float NarrowScale = .93f; // AI-273: font units grow below scale 1 (15 at .98, 17 at .857); "SELECT" no longer fits a 64 unit button from about font 16
        public static string SelectLabel(bool on, float scale) => scale < NarrowScale ? (on ? "SEL\nON" : "SEL") : (on ? "SELECT\nON" : "SELECT"); // AI-273
        public static int FontUnits(float scale) => scale >= 1f ? 14 : Mathf.CeilToInt(14f / Mathf.Max(.1f, scale));
        public const string MissNotice = "Outside the map. Tap the land.";
        public const float ToastSeconds = 1.2f;

        // MENU sheet items. A finished match shows NEW only; a running solo match is paused while the sheet is open and offers these five
        // (AI-457). NEW is drawn as MAIN MENU when there is a main menu to return to.
        public static string[] SystemButtons(bool terminal) => terminal ? new[] { "NEW" } : new[] { "RESUME", "SOUND", "HOW", "SAVE", "NEW" };
        public const string HowLabel = "HOW TO PLAY", MainMenuLabel = "MAIN MENU";
        public static string LoadedNotice(string outcome) => outcome.Length > 0 ? outcome + ". Headquarters destroyed. Tap NEW to start another match." : "Saved match ready. Tap Resume.";
        // One wide control over row slots a..b.
        public static Rect Span(Rect[] row, int a, int b) => new Rect(row[a].x, row[a].y, row[b].xMax - row[a].x, row[a].height);

        // Bottom block height in layout units without the inset: margin, strip, gap, two card rows with their gap, bottom margin.
        public static float BottomContent(float controlH) => Margin + Mathf.Max(StripMin, controlH) + Gap + CardRows * controlH + (CardRows - 1) * Gap + BottomMargin;

        // AI-438: on the Web the screen is measured in device pixels, so the 48 floor of ControlHeight is not 48 CSS px there (41 at 360 wide, DPR 2).
        // pxPerCss is the browser's pixels per CSS px (1 elsewhere, which changes nothing). Where it raises the controls the bottom block and the top bar
        // give the same height back, so the HUD covers no more land; MaxControlUnits is what that can pay for (a short or 320 wide page stays below target).
        public const float MaxControlUnits = 51.4f, DenseMargin = 4f, DenseBottomMargin = 3f, DenseStripMin = 60f, DenseTopBarH = 97f;
        public static float TargetCssPx(float cssWidth) => Mathf.Clamp(44f + (cssWidth - 360f) * (4f / 52f), 44f, 48f); // 44 at 360 wide, 48 from 412

        public static HudLayout Compute(float screenW, float screenH, Rect safePx, float pxPerCss = 1f)
        {
            var l = new HudLayout();
            float scale = Mathf.Max(.1f, Mathf.Min(screenW / 420f, screenH / 740f));
            l.Scale = scale; l.Width = screenW / scale; l.Height = screenH / scale;
            l.InsetL = Mathf.Max(0, safePx.xMin) / scale; l.InsetR = Mathf.Max(0, screenW - safePx.xMax) / scale;
            l.InsetT = Mathf.Max(0, screenH - safePx.yMax) / scale; l.InsetB = Mathf.Max(0, safePx.yMin) / scale;
            l.ControlH = FirstMatchGesture.ControlHeight(scale);
            pxPerCss = Mathf.Max(1f, pxPerCss);
            float want = Mathf.Min(MaxControlUnits, TargetCssPx(screenW / pxPerCss) * pxPerCss / scale);
            bool raised = want > l.ControlH + .01f; if (raised) l.ControlH = want;
            float top = raised ? DenseMargin : Margin, under = raised ? DenseBottomMargin : BottomMargin, stripMin = raised ? DenseStripMin : StripMin;
            float font = FontUnits(scale), t3 = font * 1.2f + .5f, lineH = Mathf.Max(19.5f, Mathf.Max(t3, font * 1.15f + 2.1f)); // AI-194: a text box holds the whole glyph (descenders) and the pitch is 19.5+
            float namePad = 4f / scale;
            float statusRows = 2 * lineH + t3 + 1f;
            float baseStrip = Mathf.Max(stripMin, Mathf.Max(l.ControlH, statusRows));
            l.StripH = Mathf.Max(baseStrip, namePad + statusRows);
            float left = l.InsetL, right = l.Width - l.InsetR, inner = right - left;
            float ty = l.InsetT;
            l.Menu = new Rect(left + Margin, ty + 6, raised ? Mathf.Max(60f, l.ControlH) : l.ControlH + 12, l.ControlH);
            l.Base = new Rect(l.Menu.xMax + 6, ty + 6, raised ? Mathf.Max(52f, l.ControlH) : l.ControlH + 4, l.ControlH); // AI-212
            l.Resources = new Rect[4];
            float rw = Mathf.Min(78 / Mathf.Min(1, scale), (right - Margin + 2 - l.Base.xMax - Gap) / 4);
            float rx = right - Margin - 4 * rw + 2;
            for (int i = 0; i < 4; i++) l.Resources[i] = new Rect(rx + i * rw, ty + 6, rw - 2, 34);
            bool wideNotice = right - l.Base.xMax >= 438;
            float nx = wideNotice ? l.Base.xMax + Margin : left + Margin;
            float ny = wideNotice ? ty + 42 : l.Base.yMax + (raised ? 1f : Gap); // AI-438: the shorter bar starts its notice higher, so both lines stay whole
            float topEnd = Mathf.Max(ty + (raised ? DenseTopBarH : TopBarH), ny + 2 * t3 + (raised ? 5f : 2f)); // AI-259: two notice lines, no spare band (the Build info strip needs the room)
            l.Top = new Rect(0, 0, l.Width, topEnd);
            l.Notice = new Rect(nx, ny, right - Margin - nx, topEnd - ny - 2);

            // Borrow the portrait text inset from the internal margin, outside the device safe inset.
            float contentH = BottomContent(l.ControlH) + baseStrip - Mathf.Max(StripMin, l.ControlH)
                + Mathf.Max(0, l.StripH - baseStrip - BottomMargin)
                - (Margin - top) - (BottomMargin - under);
            l.Bottom = new Rect(0, l.Height - contentH - l.InsetB, l.Width, contentH + l.InsetB);
            float sy = l.Bottom.y + top;
            l.Idle = new Rect(left + Margin, sy, l.ControlH, l.StripH);
            l.SelectMode = new Rect(l.Idle.xMax + Gap, sy, scale < NarrowScale ? l.ControlH : Mathf.Max(l.ControlH, 64f), l.ControlH); // AI-273: 64 layout units fit the label SELECT (live check: 64f / scale clipped it at Unity scale 1.86); at 320 px wide it would starve the counts lines, so it shrinks to the 48 dp target with a short label
            l.Selection = Rect.MinMaxRect(l.SelectMode.xMax + Gap, sy, right - Margin, sy + l.StripH);
            l.SelEmpty = new Rect(l.Selection.x + 8, sy + 4, l.Selection.width - 16, l.StripH - 8);
            // The portrait is drawn only where the text beside it still fits "PIKEMAN #99" (about 6.6 em) at the policy font.
            float textL = l.Selection.x + 6, textR = l.Selection.xMax - 6; // AI-433: the X left the panel; DESELECT is its own button // AI-191: 18.15 px lines (14 px text) so a third line (DMG / ARM / cargo) fits the strip
            bool portrait = textR - textL - PortraitSize - 6 >= 6.6f * font;
            l.Portrait = portrait ? new Rect(textL, sy + (l.StripH - PortraitSize) * .5f, PortraitSize, PortraitSize) : new Rect(textL, sy, 0, 0);
            float tx = portrait ? l.Portrait.xMax + 6 : textL;
            float pad = namePad;
            l.SelLine1 = new Rect(tx, sy + pad, textR - tx, lineH);
            l.SelLine2 = new Rect(tx, sy + pad + lineH, textR - tx, lineH);
            l.SelBar = new Rect(tx, sy + l.StripH - 5, Mathf.Max(20, textR - tx), 4);
            l.SelLine3 = new Rect(tx, l.SelLine2.yMax, textR - tx, t3); // AI-191: the HP bar overlays the last 4 px of this row (below the glyphs)
            // A group drops the portrait and uses the full text width.
            l.SelWide1 = new Rect(textL, l.SelLine1.y, textR - textL, lineH); l.SelWide2 = new Rect(textL, l.SelLine2.y, textR - textL, lineH);

            float uy = sy + l.StripH + Gap, ly = uy + l.ControlH + Gap, cx = left + Margin, cw = inner - 2 * Margin;
            float w4 = (cw - (CardCols - 1) * Gap) / CardCols, w3 = (cw - 2 * Gap) / 3;
            l.Card4 = new Rect[CardRows * CardCols];
            for (int i = 0; i < CardCols; i++) { l.Card4[i] = new Rect(cx + i * (w4 + Gap), uy, w4, l.ControlH); l.Card4[CardCols + i] = new Rect(cx + i * (w4 + Gap), ly, w4, l.ControlH); }
            l.Card3 = new Rect[3];
            for (int i = 0; i < 3; i++) l.Card3[i] = new Rect(cx + i * (w3 + Gap), ly, w3, l.ControlH);
            l.UpperRow = new Rect(cx, uy, cw, l.ControlH); l.LowerRow = new Rect(cx, ly, cw, l.ControlH);

            float shy = l.Top.yMax + Gap;
            l.Sheet = new Rect[SheetItems];
            for (int i = 0; i < SheetItems; i++) l.Sheet[i] = new Rect(left + Margin + 6, shy + 6 + i * (l.ControlH + Gap), SheetW - 12, l.ControlH);
            l.SheetRect = new Rect(left + Margin, shy, SheetW, 12 + SheetItems * l.ControlH + (SheetItems - 1) * Gap);

            // AI-433: DESELECT sits above the awareness row under the right thumb. AI-432: STOP BUILDING takes the same place; StopRow is the other tried position (in the awareness row).
            float exitY = l.Bottom.y - 2 * (l.ControlH + Gap), dw = Mathf.Min(150f, inner - 2 * Margin), stopW = Mathf.Min(Mathf.Max(220f, 16f * FontUnits(l.Scale)), inner - 2 * Margin), rowW = Mathf.Min(280f, inner - 2 * Margin);
            l.Deselect = new Rect(right - Margin - dw, exitY, dw, l.ControlH);
            l.Stop = new Rect(right - Margin - stopW, exitY, stopW, l.ControlH);
            l.StopRow = new Rect(left + (inner - rowW) * .5f, l.Bottom.y - l.ControlH - Gap, rowW, l.ControlH);
            float tw2 = Mathf.Min(inner - 2 * Margin, 440);
            l.Toast = new Rect(left + (inner - tw2) * .5f, l.Bottom.y - l.ControlH - 2 * Gap - 34, tw2, 34); // AI-366: above the awareness button row
            // AI-371/405: a 48 dp slot above the toast, kept free: the edge alert and the big minimap end above it (the button that stood here is gone).
            float aw = Mathf.Min(inner - 2 * Margin, 300);
            l.AlertBtn = new Rect(left + (inner - aw) * .5f, l.Toast.y - Gap - l.ControlH, aw, l.ControlH);
            // AI-371: the HQ HP bar under the resource tiles (phone width: the 14 unit slot between tile row and notice); wide layouts put it between BASE and the tiles.
            float hqW = 4 * rw - 2;
            l.HqBar = !wideNotice ? new Rect(l.Resources[0].x, ty + 40, hqW, 17)
                : (l.Resources[0].x - l.Base.xMax - 2 * Gap >= 90 ? new Rect(l.Base.xMax + Gap, ty + 6 + 8, l.Resources[0].x - l.Base.xMax - 2 * Gap, 17) : new Rect(l.Resources[0].x, ty + 38, hqW, 4));
            // AI-376: a big minimap floats at the top right of the land, under the top bar: at least MiniBigPx screen pixels of map. Zero when it does not fit above the alert button.
            float mb = Mathf.Ceil((MiniBigPx + 2 * MiniBigBorder) / Mathf.Min(1f, scale));
            var big = new Rect(right - Margin - mb, l.Top.yMax + Gap, mb, mb);
            l.MiniBig = big.yMax + Gap <= l.AlertBtn.y && big.x > l.SheetRect.xMax + Gap ? big : Rect.zero;
            return l;
        }
        public const float MiniBigPx = 96f, MiniBigBorder = 3f;
        // AI-443: the floating minimap wears the map's own shape, with no empty bands: a little wider than the old square (so a wide map
        // stays a touch target) and never higher than it. The top right corner stays where it was.
        public const float MiniWide = 1.34f;
        public static HudLayout WithMapShape(HudLayout h, int mapWidth, int mapHeight)
        {
            if (h.MiniBig.width <= 0 || mapWidth <= 0 || mapHeight <= 0) return h;
            float b = 2 * MiniBigBorder, side = h.MiniBig.width, right = h.MiniBig.xMax;
            float w = Mathf.Max(side, Mathf.Min(Mathf.Round(side * MiniWide), right - h.SheetRect.xMax - Gap));
            float height = (w - b) * mapHeight / mapWidth + b;
            if (height > side) { height = side; w = (height - b) * mapWidth / mapHeight + b; }
            h.MiniBig = new Rect(right - w, h.MiniBig.y, w, height);
            return h;
        }
        // AI-427: while Move or Attack Move is armed the floating minimap widens to the land's width in the map's aspect, so a cell can be aimed at.
        // top: below the header (and an online match's opponent line). Never past the alert slot, and at most OrderMapMaxH high.
        public const float OrderMapMaxH = 180f;
        public static HudLayout WithOrderMap(HudLayout h, int mapWidth, int mapHeight, float top)
        {
            if (h.MiniBig.width <= 0 || mapWidth <= 0 || mapHeight <= 0) return h;
            float right = h.Width - h.InsetR - Margin, w = right - h.InsetL - Margin, b = 2 * MiniBigBorder;
            float height = (w - b) * mapHeight / mapWidth + b, most = Mathf.Min(OrderMapMaxH, h.AlertBtn.y - Gap - top);
            if (height > most) { height = most; w = (height - b) * mapWidth / mapHeight + b; }
            if (w > h.MiniBig.width) h.MiniBig = new Rect(right - w, top, w, height);
            return h;
        }
        // AI-303: the training strip sits above the awareness row while a producer is selected; the toast and the attack button move up by its height.
        public static Rect TrainStrip(HudLayout h) { var row = AwarenessRow(h); row.y -= h.ControlH + Gap; return row; }
        public static HudLayout WithTrainStrip(HudLayout h) { float up = h.ControlH + Gap; h.Deselect.y -= up; h.Toast.y -= up; h.AlertBtn.y -= up; return WithExitRow(h); } // AI-433: two rows, the strip and DESELECT above it
        // AI-432/433: DESELECT or STOP BUILDING takes one more row over the land, so the toast and the free alert slot move up.
        public static HudLayout WithExitRow(HudLayout h)
        {
            h.Toast.y -= h.ControlH + Gap; h.AlertBtn.y -= h.ControlH + Gap;
            if (h.MiniBig.width > 0 && h.AlertBtn.Overlaps(h.MiniBig)) // narrow screens: the attack button makes room for the big minimap
            {
                float left = h.InsetL + Margin, right = h.MiniBig.x - Gap;
                h.AlertBtn.width = Mathf.Min(h.AlertBtn.width, right - left); h.AlertBtn.x = Mathf.Min(h.AlertBtn.x, right - h.AlertBtn.width);
            }
            return h;
        }
        // AI-304: the awareness row has five equal slots; the first holds ALL IDLE TO WORK while a worker is idle.
        public const string IdleWorkLabel = "ALL IDLE\nTO WORK", IdleWorkShortLabel = "SEND\nIDLE", IdleWorkTinyLabel = "IDLE"; // AI-433: "WORK" does not fit the slot beside the group buttons
        public static string IdleWorkText(float slotWidth, float font) => slotWidth >= 4.85f * font + 4f ? IdleWorkLabel : slotWidth >= 2.8f * font + 4f ? IdleWorkShortLabel : IdleWorkTinyLabel; // "TO WORK" is 4.83 em; it does not fit a 360 px wide screen
        public const int AwarenessSlots = 3, GroupSlots = 4; // AI-433: FOLLOW and CENTRE are gone; the right end of the row is reserved for the four army groups (AI-434)
        public const float GroupGap = 2f;
        public static Rect AwarenessRow(HudLayout h) => new Rect(h.InsetL + Margin, h.Bottom.y - h.ControlH - Gap, h.Width - h.InsetL - h.InsetR - 2 * Margin, h.ControlH);
        public static Rect AwarenessSlot(Rect row, int n) { float w = (GroupSlot(row, 0).x - GroupGap - row.x - (AwarenessSlots - 1) * GroupGap) / AwarenessSlots; return new Rect(row.x + n * (w + GroupGap), row.y, w, row.height); }
        // A square of the row height (at least 48 dp) per group, flush with the right end. Nothing is drawn or caught here until AI-434.
        public static Rect GroupSlot(Rect row, int i) => new Rect(row.xMax - (GroupSlots - i) * row.height - (GroupSlots - 1 - i) * GroupGap, row.y, row.height, row.height);
        public static bool ShowIdleWork(int idle, bool live) => live && idle > 0;
    }

    // Transient reject toast, unscaled seconds.
    public sealed class HudToast
    {
        string text = ""; float until;
        public bool Bad { get; private set; } // AI-392: red for a refusal, neutral for information
        public string Done { get; private set; } = ""; // AI-405: a message that reports both keeps what worked here (neutral) ...
        public string Refused { get; private set; } = ""; // ... and what did not here (red); Text stays the whole message
        public void Show(string message, float now) { text = message; Done = Refused = ""; Bad = true; until = now + FirstMatchHud.ToastSeconds; }
        public void Mixed(string message, string done, string refused, float now) { Show(message, now); Done = done; Refused = refused; }
        public void Info(string message, float now) { Show(message, now); Bad = false; }
        public void Ask(string message, float end) { Info(message, 0f); until = end; } // AI-451: a question stays until its own deadline
        public void Clear() { text = Done = Refused = ""; until = 0f; }
        public bool Active(float now) => text.Length > 0 && now < until;
        public string Text => text;
    }
}
