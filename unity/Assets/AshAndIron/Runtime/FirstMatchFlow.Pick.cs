using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-479: MAP and OPPONENT open a sheet with every choice; one tap picks and closes, BACK and Esc / Android Back close with no change.
    public sealed partial class FirstMatchFlow
    {
        public PickKind Pick;
        bool pickOnline; // opened from the online menu: First Land is not offered there
        public bool PickVisible => Pick != PickKind.None;

        public IReadOnlyList<string> PickRows
        {
            get
            {
                if (Pick == PickKind.Opponent || Pick == PickKind.Player) return FirstMatchSetup.Offered();
                if (Pick != PickKind.Map) return Array.Empty<string>();
                return pickOnline ? Array.FindAll(FirstMatchSetup.Maps, m => m != FirstMatchSettings.FirstLand) : FirstMatchSetup.Maps;
            }
        }
        // The marked row. Online, a stored First Land marks the map the room would really use.
        public string PickCurrent => Pick == PickKind.Player ? Choice.playerRace : Pick == PickKind.Opponent ? FirstMatchSetup.Opponent(Choice) : pickOnline && MapId == FirstMatchSettings.FirstLand ? FirstMatchSetup.DefaultMap : MapId;
        public bool PickAllowed(string id) => Pick != PickKind.Opponent || FirstMatchSetup.MirrorPlayable || id != Choice.playerRace;

        public bool OpenMapPick(float now) => OpenPick(PickKind.Map, OnlineVisible, now);
        public bool OpenOpponentPick(float now) => !OnlineVisible && OpenPick(PickKind.Opponent, false, now);
        bool OpenPick(PickKind kind, bool online, float now)
        {
            if (!SetupVisible || ConfirmVisible || SettingsVisible || PickVisible || !Accept(now)) return false;
            Pick = kind; pickOnline = online; ToastText = ""; return true;
        }

        public bool PickRow(string id, float now)
        {
            bool listed = false; foreach (var row in PickRows) if (row == id) listed = true;
            if (!listed || !PickAllowed(id) || !Accept(now)) return false;
            var kind = Pick; Pick = PickKind.None; lockUntil = now + .06f; // a quick PLAY NOW after the choice counts
            if (kind == PickKind.Player) { if (!(room is IRoomChoice choice) || room.LocalReady || !SelectPlayer(id)) return false; choice.SetRace(id); return true; } // AI-515
            return kind == PickKind.Map ? SelectMap(id) : SelectOpponent(id);
        }

        // AI-136: the styles this opponent sheet offers (none on First Land) and the marked one. A choice this difficulty does not offer is kept,
        // and Balanced is marked and played until the difficulty changes back.
        public IReadOnlyList<string> StyleRows
        {
            get
            {
                var rows = new List<string>();
                if (Pick == PickKind.Opponent)
                    foreach (ComputerStrategy style in Enum.GetValues(typeof(ComputerStrategy)))
                        if (FirstMatchComputer.Offers(style, Choice.difficulty, MapId)) rows.Add(FirstMatchComputer.StyleId(style));
                return rows.Count > 1 ? rows : (IReadOnlyList<string>)Array.Empty<string>();
            }
        }
        public string StyleCurrent => FirstMatchComputer.Offers(FirstMatchComputer.StyleFrom(Choice.computerStyle), Choice.difficulty, MapId) ? Choice.computerStyle : MatchSetup.Balanced;

        // The sheet stays open, so the line about the style can be read.
        public bool SelectStyle(string style, float now)
        {
            bool listed = false; foreach (var row in StyleRows) if (row == style) listed = true;
            if (!listed || !Accept(now)) return false;
            Choice.computerStyle = style; lockUntil = now + .06f;
            FirstMatchSetup.Store(store, Choice); Debug.Log("AI136_SETUP action=style value=" + FirstMatchPick.StyleName(style)); return true;
        }

        public bool ClosePick(float now) { if (!PickVisible || !Accept(now)) return false; Pick = PickKind.None; return true; }

        // The computer's race. The default opponent stays stored as "", so it follows the player's race.
        public bool SelectOpponent(string race)
        {
            if (!FirstMatchSetup.Offered().Contains(race) || (race == Choice.playerRace && !FirstMatchSetup.MirrorPlayable)) return false;
            Choice.opponentRace = race == FirstMatchSetup.Opposite(Choice.playerRace) ? MatchSetup.DefaultOpponent : race;
            FirstMatchSetup.Store(store, Choice); Debug.Log("AI208_SETUP action=opponent value=" + FirstMatchSetup.Opponent(Choice)); return true;
        }

        static readonly Dictionary<string, Texture2D> lands = new Dictionary<string, Texture2D>();
        static Texture2D LandPicture(string map)
        {
            if (lands.TryGetValue(map, out var t) && t != null) return t;
            var pixels = FirstMatchPick.Preview(map, out int w, out int h);
            if (pixels == null) return null;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(pixels); t.Apply(); return lands[map] = t;
        }

        // Wrapped words on a low card or button (320 px wide phones): a smaller letter until every line is whole. Returns the size to put back.
        static int ShrinkToHeight(Rect r, string text, GUIStyle style)
        {
            int was = style.fontSize; var content = new GUIContent(text);
            while (style.fontSize > 8 && style.CalcHeight(content, r.width) > r.height) style.fontSize--;
            return was;
        }

        // The label in one line, smaller when it would be cut.
        static void Fit(Rect r, string text, GUIStyle style)
        {
            int was = style.fontSize; var wrap = style.wordWrap; style.wordWrap = false;
            float need = style.CalcSize(new GUIContent(text)).x;
            if (need > r.width) style.fontSize = Mathf.Max(8, Mathf.FloorToInt(was * r.width / need));
            GUI.Label(r, text, style); style.fontSize = was; style.wordWrap = wrap;
        }

        // The style row in one text size: a long word gets a wider button, none is narrower than it is high (the touch size). Sets the size, returns the old one.
        static int StyleRow(Rect[] row, IReadOnlyList<string> styles, GUIStyle style)
        {
            int was = style.fontSize, n = row.Length; if (n == 0) return was;
            const float gap = 4, air = 10; var need = new float[n]; float x = row[0].x, room = row[n - 1].xMax - x - (n - 1) * gap, min = Mathf.Min(row[0].height, room / n);
            var wrap = style.wordWrap; style.wordWrap = false;
            for (int size = was; ; size--)
            {
                style.fontSize = size; float sum = 0;
                for (int i = 0; i < n; i++) { need[i] = Mathf.Max(min, style.CalcSize(new GUIContent(FirstMatchPick.StyleName(styles[i]))).x + air); sum += need[i]; }
                if (sum > room && size > 9) continue;
                float spare = (room - sum) / n; // below zero only at the smallest size; the label is then fitted by itself
                for (int i = 0; i < n; i++) { row[i] = new Rect(x, row[i].y, need[i] + spare, row[i].height); x += need[i] + spare + gap; }
                break;
            }
            style.wordWrap = wrap; return was;
        }

        void DrawPick(HudLayout h, float now)
        {
            Backdrop(h);
            var rows = PickRows; bool map = Pick == PickKind.Map, note = !map && MapId == FirstMatchSettings.FirstLand;
            var styles = StyleRows;
            var l = FirstMatchPick.Compute(h, Pick, rows.Count, note, styles.Count); var p = l.Panel; var e = Event.current;
            if (e.type == EventType.MouseDown && !p.Contains(e.mousePosition)) { ClosePick(now); e.Use(); return; }
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill); Outline(p, Hex("#C69B68"), 1);
            Fit(l.Title, map ? FirstMatchPick.MapTitle : Pick == PickKind.Player ? FirstMatchPick.RaceTitle : FirstMatchPick.OpponentTitle, lobbyHeader);
            string current = PickCurrent; float fu = FirstMatchHud.FontUnits(h.CssScale);
            for (int i = 0; i < rows.Count; i++)
            {
                var id = rows[i]; var r = l.Rows[i]; bool on = id == current, allowed = PickAllowed(id);
                GUI.DrawTexture(r, Grad(on ? "#2A3A3E" : DarkFill, "#1D282B"), ScaleMode.StretchToFill);
                Outline(r, on ? Hex("#EFBD71") : Hex("#886E4D"), on ? 2 : 1);
                var old = GUI.color; if (!allowed) GUI.color = new Color(1, 1, 1, .5f);
                // lines of the usual height, closer together on a screen where the rows are short
                float lines = map ? 4f : 3f, lh = Mathf.Min(fu * 1.22f, (r.height - 6) / lines), top = r.y + Mathf.Max(3, (r.height - lines * lh - 3) * .5f);
                float x = r.x + 8, w = r.width - 16;
                if (map)
                {
                    var land = LandPicture(id); float nameW = w;
                    if (land != null)
                    {
                        float ph = 2 * lh - 2, pw = Mathf.Min(ph * land.width / land.height, w * .3f); ph = pw * land.height / land.width;
                        var at = new Rect(r.xMax - 6 - pw, top + (2 * lh - ph) * .5f, pw, ph);
                        GUI.DrawTexture(at, land, ScaleMode.StretchToFill); Outline(at, Hex("#886E4D"), 1); nameW = at.x - x - 6;
                    }
                    Fit(new Rect(x, top - 2, nameW, lh * 1.4f), FirstMatchSetup.ShortName(id), lobbyName);
                    Fit(new Rect(x, top + lh - 2, nameW, lh * 1.4f), FirstMatchPick.SizeLine(id), label);
                    GUI.Label(new Rect(x, top + 2 * lh + 1, w, r.yMax - top - 2 * lh - 2), FirstMatchPick.MapLine(id), cardBlurb);
                }
                else
                {
                    float ic = Mathf.Min(56, r.height - 12); var icon = new Rect(x, r.center.y - ic * .5f, ic, ic);
                    var painted = FirstMatchAtlasArt.MenuRacePicture(id);
                    var art = painted != null ? null : RaceEmblem(id);
                    if (painted != null) GUI.DrawTexture(icon, painted, ScaleMode.ScaleToFit); else if (art != null) GUI.DrawTexture(icon, art, ScaleMode.ScaleToFit);
                    x = icon.xMax + 8; w = r.xMax - x - 6;
                    Fit(new Rect(x, top - 2, w, lh * 1.4f), FirstMatchSetup.Name(id) + "  ·  " + FirstMatchRaces.FactionName(id), lobbyName); // the button says the race, the cards say the faction
                    GUI.Label(new Rect(x, top + lh + 2, w, r.yMax - top - lh - 3), allowed ? FirstMatchPick.RaceLine(id) : FirstMatchPick.OwnRaceLine, cardBlurb);
                }
                GUI.color = old;
                if (on) Check(new Rect(r.xMax - 13, r.y - 4, 17, 17)); // on the corner, clear of the words
                if (GUI.Button(r, GUIContent.none, plain)) PickRow(id, now);
            }
            if (note) GUI.Label(l.Note, FirstMatchPick.FirstLandNote, info2);
            if (styles.Count > 0)
            {
                string style = StyleCurrent; // AI-136
                int full = StyleRow(l.Styles, styles, label);
                for (int i = 0; i < styles.Count; i++)
                {
                    var r = l.Styles[i]; bool on = styles[i] == style;
                    GUI.DrawTexture(r, Grad(on ? "#2A3A3E" : DarkFill, "#1D282B"), ScaleMode.StretchToFill);
                    Outline(r, on ? Hex("#EFBD71") : Hex("#886E4D"), on ? 2 : 1);
                    var align = label.alignment; label.alignment = TextAnchor.MiddleCenter;
                    Fit(new Rect(r.x + 2, r.y, r.width - 4, r.height), FirstMatchPick.StyleName(styles[i]), label); label.alignment = align;
                    if (GUI.Button(r, GUIContent.none, plain)) SelectStyle(styles[i], now);
                }
                label.fontSize = full;
                var line = FirstMatchPick.StyleLine(style); int was = ShrinkToHeight(l.StyleLine, line, info2);
                GUI.Label(l.StyleLine, line, info2); info2.fontSize = was;
            }
            if (Btn(l.Back, FirstMatchPick.Back, lobbySecondary)) ClosePick(now);
        }

        // The race's emblem as the card draws it while the painted soldier is not ready, and with ?art=classic.
        static Texture RaceEmblem(string race)
        {
            int ri = FirstMatchRaces.RaceIndex(race); var hall = FirstMatchSetupScreen.HallKind(race);
            var art = hall != null ? FirstMatchKindArt.Build(hall, ri, 0) : Resources.Load<Sprite>("AshAndIron/ReferenceArt/" + race + "-headquarters-0");
            return art != null ? art.texture : null;
        }
    }
}
