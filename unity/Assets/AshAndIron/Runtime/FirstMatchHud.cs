using UnityEngine;

namespace AshAndIron.Game
{
    public struct DialogueLayout
    {
        public Rect Panel, Picture, Name, Text, Hint, Menu, Skip;
    }

    public static class FirstMatchDialogueLayout
    {
        public static float SceneTop(HudLayout h) => h.InsetT + 60 * h.UnitsPerCss;
        public static float SceneFace(HudLayout h) => (h.Width < 340 * h.UnitsPerCss ? 64 : 76) * h.UnitsPerCss;

        public static DialogueLayout Scene(HudLayout h, float line, float twoLines)
        {
            float u = h.UnitsPerCss, left = h.InsetL + 8 * u, right = h.Width - h.InsetR - 8 * u;
            float face = SceneFace(h), width = Mathf.Min(right - left, 560 * u);
            float x = left + (right - left - width) * .5f, textX = x + face + 10 * u;
            float textWidth = x + width - textX;
            float body = Mathf.Max(face, line + twoLines + 6 * u);
            float barHeight = body + 44 * u + h.InsetB;
            float top = h.Height - barHeight, y = top + 14 * u;
            return new DialogueLayout
            {
                Panel = new Rect(0, top, h.Width, barHeight),
                Picture = new Rect(x, y, face, face),
                Name = new Rect(textX, y, textWidth, line),
                Text = new Rect(textX, y + line + 2 * u, textWidth, twoLines),
                Hint = new Rect(textX, y + body + 2 * u, textWidth, 22 * u),
                Menu = new Rect(left, h.InsetT + 6 * u, 84 * u, 48 * u),
                Skip = new Rect(right - 96 * u, h.InsetT + 6 * u, 96 * u, 48 * u)
            };
        }

        public static Rect MessageRow(HudLayout h)
        {
            float left = Mathf.Max(h.Menu.xMax, h.Base.xMax) + 6 * h.UnitsPerCss;
            float right = h.Width - h.InsetR - FirstMatchHud.Margin;
            return new Rect(left, h.Menu.y, Mathf.Max(0, right - left), Mathf.Min(h.Menu.height, h.Top.yMax - h.Menu.y));
        }

        // LayoutLab also calls this overload with the old land rectangles.
        public static DialogueLayout Talk(HudLayout h, float line, float twoLines, Rect message, float mapBottom, float goalBottom)
            => Talk(h, line, twoLines);

        public static DialogueLayout Talk(HudLayout h, float line, float twoLines)
        {
            var panel = MessageRow(h);
            float u = h.UnitsPerCss, pad = 3 * u;
            float speaker = Mathf.Min(64 * u, panel.width * .32f);
            float nameHeight = Mathf.Min(line, 16 * u);
            float face = Mathf.Min(Mathf.Min(24 * u, speaker * .42f), panel.height - nameHeight - 2 * pad);
            float textX = panel.x + speaker + 2 * pad;
            float textHeight = Mathf.Min(twoLines, panel.height - 2 * pad);
            return new DialogueLayout
            {
                Panel = panel,
                Picture = new Rect(panel.x + pad, panel.y + pad, face, face),
                Name = new Rect(panel.x + pad, panel.yMax - nameHeight - pad, speaker - pad, nameHeight),
                Text = new Rect(textX, panel.center.y - textHeight * .5f, panel.xMax - pad - textX, textHeight),
                Hint = new Rect(panel.x + face + 2 * pad, panel.y + pad, speaker - face - 2 * pad, face)
            };
        }
    }

    // AI-033: pure HUD geometry in layout units (screen pixels / scale). Presentation only, never serialized.
    // AI-087: the bottom block is a fixed strip (IDLE, selection panel with its X, minimap) over a constant 2 x 4 command card.
    // Its height never depends on the selection, so IsHud and the camera keep one boundary for the whole match.
    // AI-443: the strip has no minimap tile any more; the floating one (MiniBig) is the small map, and the selection panel takes the room.
    public struct HudLayout
    {
        public float Scale, Width, Height, InsetL, InsetR, InsetT, InsetB, ControlH, StripH;
        public float PxPerCss; // AI-479: the pxPerCss Compute was given
        public float GapX; public bool Short; // AI-460: nothing selected, the panel is only what is used
        public Rect Top, Bottom, Menu, Base, Notice, Idle, SelectMode, Selection, SelEmpty, Deselect, Portrait, SelLine1, SelLine2, SelLine3, SelWide1, SelWide2, SelBar, Toast, UpperRow, LowerRow, SheetRect, AlertBtn, HqBar, MiniBig, Stop, StopRow;
        public Rect[] Resources;
        // Card4: upper slots 0-3 and lower slots 4-7. Card3: the lower row as three wide slots. Sheet: the MENU items.
        public Rect[] Card4, Card3, Sheet;
        // AI-488: a short wide window is bound by its height, so a layout unit is under half a CSS px there and a 420 unit sheet is a narrow strip. Such
        // a sheet gets the same width in CSS px as on a phone held upright. Unchanged everywhere else.
        public float UnitsPerCss => Mathf.Max(1f, PxPerCss) / Scale;
        // AI-511: CSS px per layout unit. Every size decision (text, floors, thresholds) uses this, never Scale: Scale counts device pixels and is
        // two or three times as large on a real phone. Scale is for GUI.matrix and pixel positions only.
        public float CssScale => Scale / Mathf.Max(1f, PxPerCss);
        public bool ShortWide => Width > Height && UnitsPerCss > 1.25f;
        public float Wide(float normal) => ShortWide ? normal * UnitsPerCss : normal;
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
        // AI-460: Spread is the sideways gap between buttons (about 7 CSS px at 360 wide), VGap the one between rows. StripMin is the unit panel.
        public const float Gap = 4f, Spread = 8f, VGap = 6f, Margin = 8f, MinFont = 14f, MinWidthDp = 48f, StripMin = 52f, BottomMargin = 4f,
            SheetW = 168f, PortraitSize = 40f, MenuMaxH = 51.4f;
        // AI-127: PC wording. Touch keeps the AI-087 text.
        public const string DesktopMissNotice = "Outside the map. Click the land.";
        public static string EmptySelection(bool desktop, bool selectMode) =>
            selectMode ? (desktop ? "SELECT ON\nClick or drag" : "SELECT ON\nTap or drag") : desktop ? "NO UNIT\nClick a unit" : "NO UNIT\nTap a unit";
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
        public static int FontUnits(float scale) => FirstMatchComfort.LargeText ? FirstMatchComfort.LargeFont(scale) : NormalFont(scale); // AI-473
        public const float FullFontFrom = .98f; // AI-511: a 412 CSS px phone (0.981) keeps 14 units (13.7 px); 15 would cost its menu the title and the race blurbs
        public static int NormalFont(float scale) => scale >= FullFontFrom ? 14 : Mathf.CeilToInt(14f / Mathf.Max(.1f, scale));
        public const string MissNotice = "Outside the map. Tap the land.";
        public const float ToastSeconds = 1.2f;

        // MENU sheet items. A finished match shows NEW only; a running solo match is paused while the sheet is open and offers these five
        // (AI-457). NEW is drawn as MAIN MENU when there is a main menu to return to.
        public static string[] SystemButtons(bool terminal) => terminal ? new[] { "NEW" } : new[] { "RESUME", "COMFORT", "HOW", "SAVE", "NEW" }; // AI-473: SOUND is on the COMFORT page, a sixth button does not fit a 320x568 page
        public const string HowLabel = "HOW TO PLAY", MainMenuLabel = "MAIN MENU";
        public static string LoadedNotice(string outcome) => outcome.Length > 0 ? outcome + ". Headquarters destroyed. Tap NEW to start another match." : "Saved match ready. Tap Resume.";
        // One wide control over row slots a..b.
        public static Rect Span(Rect[] row, int a, int b) => new Rect(row[a].x, row[a].y, row[b].xMax - row[a].x, row[a].height);

        // AI-460: the bottom block from the screen edge up: the control row (SEND IDLE, MAP, groups), the two order rows, the unit panel.
        // The control row and the order rows never move; with nothing selected the block ends above the lower order row (Shrunk).
        public static float BottomContent(float controlH) => BottomMargin + 3 * controlH + 3 * VGap + StripMin + BottomMargin;

        // AI-438/460: on the Web the screen is measured in device pixels, so the 48 floor of ControlHeight is not 48 CSS px there.
        // pxPerCss is the browser's pixels per CSS px (1 elsewhere). MaxControlUnits keeps a short or 320 wide page from being all buttons.
        public const float MaxControlUnits = 56f, TargetCss = 48f;

        public static HudLayout Compute(float screenW, float screenH, Rect safePx, float pxPerCss = 1f)
        {
            var l = new HudLayout();
            float scale = Mathf.Max(.1f, Mathf.Min(screenW / 420f, screenH / 740f));
            l.Scale = scale; l.PxPerCss = pxPerCss; l.Width = screenW / scale; l.Height = screenH / scale;
            l.InsetL = Mathf.Max(0, safePx.xMin) / scale; l.InsetR = Mathf.Max(0, screenW - safePx.xMax) / scale;
            l.InsetT = Mathf.Max(0, screenH - safePx.yMax) / scale; l.InsetB = Mathf.Max(0, safePx.yMin) / scale;
            float css = l.CssScale; // AI-511
            float floor = FirstMatchGesture.ControlHeight(css);
            l.ControlH = Mathf.Max(floor, Mathf.Min(MaxControlUnits, TargetCss * Mathf.Max(1f, pxPerCss) / scale));
            float font = FontUnits(css), t3 = font * 1.2f + .5f, lineH = Mathf.Max(19.5f, Mathf.Max(t3, font * 1.15f + 2.1f)); // AI-194: a text box holds the whole glyph (descenders) and the pitch is 19.5+
            float namePad = 4f / css;
            l.StripH = Mathf.Max(StripMin, namePad + 2 * lineH + 6f);
            float left = l.InsetL, right = l.Width - l.InsetR, inner = right - left;
            float ty = l.InsetT;
            float side = Mathf.Max(floor, Mathf.Min(l.ControlH, MenuMaxH)); // MENU and BASE keep their width: they give no order
            float menuH = Mathf.Max(side, TargetCss * Mathf.Max(1f, pxPerCss) / scale); // AI-475: at least 48 CSS px high
            l.Menu = new Rect(left + Margin, ty + 2, Mathf.Max(60f, side), menuH);
            l.Base = new Rect(l.Menu.xMax + 6, ty + 2, Mathf.Max(52f, side), menuH); // AI-212
            l.Resources = new Rect[4];
            float touch = TargetCss * l.UnitsPerCss;
            float rw = Mathf.Min(78 / Mathf.Min(1, css), (right - Margin + 2 - l.Base.xMax - Gap) / 4);
            bool badgeRow = rw - 2 < touch;
            if (badgeRow) rw = Mathf.Min(78 / Mathf.Min(1, css), (inner - 2 * Margin + 2) / 4);
            float badgesY = badgeRow ? menuH + 6 : 4;
            float rx = right - Margin - 4 * rw + 2;
            for (int i = 0; i < 4; i++) l.Resources[i] = new Rect(rx + i * rw, ty + badgesY, rw - 2, 34);
            bool large = FirstMatchComfort.LargeText; // AI-473: two taller text lines and the HQ bar under them
            float hqY = badgesY - 4 + (large ? Mathf.Max(48f, 4f + 2 * Mathf.Max(17f, font * 1.15f)) : 38f); // AI-511: under both text lines; large text on a 320 wide page needs more than 48
            l.Top = new Rect(0, 0, l.Width, ty + (large || badgeRow ? Mathf.Max(badgesY + touch, hqY + 18f) : menuH + 4)); // AI-460: no message lines in the top bar

            float cx = left + Margin, cw = inner - 2 * Margin;
            float rowY = l.Height - l.InsetB - BottomMargin - l.ControlH, ly = rowY - VGap - l.ControlH, uy = ly - VGap - l.ControlH, sy = uy - VGap - l.StripH;
            l.Bottom = new Rect(0, sy - BottomMargin, l.Width, l.Height - sy + BottomMargin);
            l.Selection = new Rect(cx, sy, cw, l.StripH);
            l.SelEmpty = new Rect(l.Selection.x + 8, sy + 4, l.Selection.width - 16, l.StripH - 8);
            // The portrait is drawn only where the text beside it still fits "PIKEMAN #99" (about 6.6 em) at the policy font.
            float textL = l.Selection.x + 6, textR = l.Selection.xMax - 6;
            bool portrait = textR - textL - PortraitSize - 6 >= 6.6f * font;
            l.Portrait = portrait ? new Rect(textL, sy + (l.StripH - PortraitSize) * .5f, PortraitSize, PortraitSize) : new Rect(textL, sy, 0, 0);
            float tx = portrait ? l.Portrait.xMax + 6 : textL, col = (textR - tx) * .46f;
            l.SelLine1 = new Rect(tx, sy + namePad, col, lineH);
            l.SelLine2 = new Rect(tx, sy + namePad + lineH, col, lineH);
            l.SelLine3 = new Rect(tx + col + 6, sy + namePad, textR - tx - col - 6, t3); // AI-460: beside the name, the panel is two lines high
            l.SelBar = new Rect(tx, sy + l.StripH - 5, Mathf.Max(20, textR - tx), 4);
            // A group drops the portrait and uses the full text width.
            l.SelWide1 = new Rect(textL, l.SelLine1.y, textR - textL, lineH); l.SelWide2 = new Rect(textL, l.SelLine2.y, textR - textL, lineH);

            l.GapX = NormalFont(css) > 17 ? Gap : Spread; // a 320 px page at one device pixel per CSS px has no room for wide gaps
            float w4 = (cw - (CardCols - 1) * l.GapX) / CardCols, w3 = (cw - 2 * l.GapX) / 3;
            l.Card4 = new Rect[CardRows * CardCols];
            for (int i = 0; i < CardCols; i++) { l.Card4[i] = new Rect(cx + i * (w4 + l.GapX), uy, w4, l.ControlH); l.Card4[CardCols + i] = new Rect(cx + i * (w4 + l.GapX), ly, w4, l.ControlH); }
            l.Card3 = new Rect[3];
            for (int i = 0; i < 3; i++) l.Card3[i] = new Rect(cx + i * (w3 + l.GapX), ly, w3, l.ControlH);
            l.UpperRow = new Rect(cx, uy, cw, l.ControlH); l.LowerRow = new Rect(cx, ly, cw, l.ControlH);

            float shy = l.Top.yMax + Gap;
            l.Sheet = new Rect[SheetItems];
            for (int i = 0; i < SheetItems; i++) l.Sheet[i] = new Rect(left + Margin + 6, shy + 6 + i * (l.ControlH + Gap), l.Wide(SheetW) - 12, l.ControlH);
            l.SheetRect = new Rect(left + Margin, shy, l.Wide(SheetW), 12 + SheetItems * l.ControlH + (SheetItems - 1) * Gap);

            // AI-433: DESELECT sits above the unit panel under the right thumb. AI-432: STOP BUILDING takes the same place; StopRow is the other tried position (the control row).
            float exitY = l.Bottom.y - VGap - l.ControlH, dw = Mathf.Min(150f, inner - 2 * Margin), stopW = Mathf.Min(Mathf.Max(220f, 16f * FontUnits(l.CssScale)), inner - 2 * Margin), rowW = Mathf.Min(280f, inner - 2 * Margin);
            l.Deselect = new Rect(right - Margin - dw, exitY, dw, l.ControlH);
            l.Stop = new Rect(right - Margin - stopW, exitY, stopW, l.ControlH);
            l.StopRow = new Rect(left + (inner - rowW) * .5f, rowY, rowW, l.ControlH);
            // AI-460: with something selected SELECT stands left of DESELECT, only while selecting by box is on.
            l.SelectMode = new Rect(cx, exitY, SelectWidth(l), l.ControlH);
            l.Idle = Rect.zero;
            // AI-460: the one place for messages, above DESELECT's row (Notice and Toast are the same rect).
            float tw2 = Mathf.Min(cw, 440), th = 2 * t3 + 8f;
            l.Toast = l.Notice = new Rect(left + (inner - tw2) * .5f, exitY - VGap - th, tw2, th);
            // AI-371/405: a slot above the message, kept free: the edge alert and the big minimap end above it.
            float aw = Mathf.Min(inner - 2 * Margin, 300);
            l.AlertBtn = new Rect(left + (inner - aw) * .5f, l.Toast.y - Gap - l.ControlH, aw, l.ControlH);
            // AI-371: the HQ HP bar under the resource tiles; wide layouts put it between BASE and the tiles.
            float hqW = 4 * rw - 2;
            bool wide = right - l.Base.xMax >= 438;
            l.HqBar = !wide ? new Rect(l.Resources[0].x, ty + hqY, hqW, 16)
                : (l.Resources[0].x - l.Base.xMax - 2 * Gap >= 90 ? new Rect(l.Base.xMax + Gap, ty + 4 + 8, l.Resources[0].x - l.Base.xMax - 2 * Gap, 17) : new Rect(l.Resources[0].x, ty + hqY, hqW, 4));
            // AI-376: a big minimap floats at the top right of the land, under the top bar: at least MiniBigPx screen pixels of map. Zero when it does not fit above the alert slot.
            float mb = Mathf.Ceil((MiniBigPx + 2 * MiniBigBorder) / Mathf.Min(1f, css));
            var big = new Rect(right - Margin - mb, l.Top.yMax + Gap, mb, mb);
            // AI-460: on a short screen the free alert slot gets lower instead of costing the minimap.
            float under = big.yMax + Gap;
            if (under > l.AlertBtn.y && under <= l.Toast.y - Gap) l.AlertBtn.yMin = under;
            l.MiniBig = under <= l.AlertBtn.y && big.x > l.SheetRect.xMax + Gap ? big : Rect.zero;
            return l;
        }
        static float SelectWidth(HudLayout h) => h.CssScale < NarrowScale ? h.ControlH : Mathf.Max(h.ControlH, 64f); // AI-273: 64 units fit the label SELECT

        // AI-460: nothing selected. One order row (IDLE, SELECT, ARMY, WORKERS, RECRUIT) over the control row, no unit panel; the message and the
        // free alert slot come down with it. While placing only the control row stays. Nothing that stays moves.
        public static HudLayout Shrunk(HudLayout h, bool placing)
        {
            var row = AwarenessRow(h);
            float top = (placing ? row.y : h.LowerRow.y) - BottomMargin, down = top - h.Bottom.y;
            h.Bottom = new Rect(0, top, h.Width, h.Height - top);
            h.Short = true;
            h.SelectMode = Rect.zero;
            if (placing) return h; // the message and the alert slot stay above STOP BUILDING
            h.Toast.y += down; h.Notice.y += down; h.AlertBtn.y += down;
            float x = h.InsetL + Margin, y = h.LowerRow.y;
            h.Idle = new Rect(x, y, h.ControlH, h.ControlH);
            h.SelectMode = new Rect(h.Idle.xMax + h.GapX, y, SelectWidth(h), h.ControlH);
            float touch = TargetCss * h.UnitsPerCss;
            float gap = Mathf.Clamp((h.LowerRow.width - h.Idle.width - touch * 4) / 4, 0, h.GapX);
            h.SelectMode.x = h.Idle.xMax + gap;
            h.SelectMode.width = Mathf.Min(h.SelectMode.width, h.LowerRow.width - h.Idle.width - 3 * touch - 4 * gap);
            float from = h.SelectMode.xMax + gap, w = (h.LowerRow.xMax - from - 2 * gap) / 3;
            var three = new Rect[3];
            for (int i = 0; i < 3; i++) three[i] = new Rect(from + i * (w + gap), y, w, h.ControlH);
            h.Card3 = three;
            return h;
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
        // AI-303/460: the training queue lives in the upper order row of a producer's card, so it costs no land.
        public static Rect TrainStrip(HudLayout h) => h.UpperRow;
        // AI-304/460: the control row at the screen's bottom edge: SEND IDLE (while a worker is idle), MAP and the four army groups (AI-434).
        public const string IdleWorkLabel = "ALL IDLE\nTO WORK", IdleWorkShortLabel = "SEND\nIDLE", IdleWorkTinyLabel = "IDLE"; // AI-433: "WORK" does not fit the slot beside the group buttons
        public static string IdleWorkText(float slotWidth, float font) => slotWidth >= 4.85f * font + 4f ? IdleWorkLabel : slotWidth >= 2.8f * font + 4f ? IdleWorkShortLabel : IdleWorkTinyLabel; // "TO WORK" is 4.83 em; it does not fit a 360 px wide screen
        public const int AwarenessSlots = 2, GroupSlots = 4; // AI-460: ZOOM is in the MAP view
        public const float GroupGap = Spread;
        public static Rect AwarenessRow(HudLayout h) => new Rect(h.InsetL + Margin, h.Height - h.InsetB - BottomMargin - h.ControlH, h.Width - h.InsetL - h.InsetR - 2 * Margin, h.ControlH);
        static float AwarenessGap(Rect row) => Mathf.Clamp((row.width - (GroupSlots + AwarenessSlots) * row.height) / (GroupSlots + AwarenessSlots - 1), 0, GroupGap);
        public static Rect AwarenessSlot(Rect row, int n)
        {
            float gap = AwarenessGap(row);
            float w = (GroupSlot(row, 0).x - gap - row.x - (AwarenessSlots - 1) * gap) / AwarenessSlots;
            return new Rect(row.x + n * (w + gap), row.y, w, row.height);
        }
        // A square of the row height (at least 48 dp) per group, flush with the right end.
        public static Rect GroupSlot(Rect row, int i) => new Rect(row.xMax - (GroupSlots - i) * row.height - (GroupSlots - 1 - i) * AwarenessGap(row), row.y, row.height, row.height);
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
