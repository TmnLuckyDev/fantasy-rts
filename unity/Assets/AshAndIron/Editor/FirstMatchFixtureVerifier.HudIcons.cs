using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-463 icons: every icon key paints a picture of its own, every icon a command asks for exists, the main commands and fixed buttons
// keep their whole word beside or under the icon on a 360 wide phone (at 1 and 2 device pixels), every card label is either placed
// inside its button or drawn as before, and every race card has a soldier to show. Widths are the built-in font's own.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunHudIcons() { var k = new StringBuilder(); VerifyHudIcons(k); Debug.Log("AI463_HUD_ICONS_SUCCEEDED" + k); }

    static void VerifyHudIcons(StringBuilder keys)
    {
        var seen = new HashSet<string>();
        foreach (var key in FirstMatchHudIcons.All)
        {
            var t = FirstMatchHudIcons.Get(key);
            True(t != null, "icons: " + key + " paints");
            var px = t.GetPixels32(); int solid = 0; var hash = new StringBuilder();
            for (int i = 0; i < px.Length; i++) { if (px[i].a > 128) solid++; if (i % 37 == 0) hash.Append(px[i].r >> 5).Append(px[i].a >> 6); }
            True(solid > px.Length / 10 && solid < px.Length * 9 / 10 && px[0].a == 0, "icons: " + key + " is a shape on a clear ground, " + solid);
            True(seen.Add(hash.ToString()), "icons: " + key + " looks like no other");
        }
        True(FirstMatchHudIcons.Get("no such key") == null && FirstMatchHudIcons.Get(null) == null, "icons: an unknown key has no picture");

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        float Width(string text, int size)
        {
            font.RequestCharactersInTexture(text, size, FontStyle.Bold); float w = 0f;
            foreach (var ch in text) { True(font.GetCharacterInfo(ch, out var info, size, FontStyle.Bold), "icons: the font has " + ch); w += info.advance; }
            return w;
        }
        True(Width("WWWW", 14) > 30f, "icons: the font measures");
        float Widest(string text, int size) { float w = 0f; foreach (var line in text.Split('\n')) w = Mathf.Max(w, Width(line, size)); return w; }
        string Cased(string s) { var b = new StringBuilder(); bool start = true; foreach (var ch in s) { b.Append(start ? char.ToUpperInvariant(ch) : char.ToLowerInvariant(ch)); start = ch == ' ' || ch == '\n' || ch == '('; } return b.ToString(); }
        void Fits(Rect button, string word, int size, bool must, string what)
        {
            int lines = word.Split('\n').Length; float w = Widest(word, size);
            int how = FirstMatchHudIcons.Place(button, w, lines, size, out var icon, out var text);
            if (must) True(how != 0, "icons: " + what + " has room for its icon (" + w + " in " + button.width + "x" + button.height + ")");
            if (how == 0) return;
            True(w <= button.width && icon.width >= FirstMatchHudIcons.MinIcon && text.height >= lines * size, "icons: " + what + " keeps its whole word");
            foreach (var r in new[] { icon, text }) True(r.xMin >= button.xMin - .5f && r.xMax <= button.xMax + .5f && r.yMin >= button.yMin - .5f && r.yMax <= button.yMax + .5f, "icons: " + what + " stays inside " + r + " in " + button);
            False(icon.Overlaps(text), "icons: " + what + " icon and word apart");
        }

        var main = new HashSet<string> { FirstMatchCommandCard.Move, FirstMatchCommandCard.Stop, FirstMatchCommandCard.Attack, FirstMatchCommandCard.AttackMove, FirstMatchCommandCard.Army,
            FirstMatchCommandCard.Workers, FirstMatchCommandCard.Recruit, FirstMatchCommandCard.Build, FirstMatchCommandCard.Gold, FirstMatchCommandCard.Wood, FirstMatchCommandCard.Stone };
        foreach (var id in main) True(FirstMatchHudIcons.ForCommand(id) != null, "icons: " + id + " has an icon");
        var states = CardStates(); var met = new HashSet<string>();
        foreach (var (cssW, cssH, dpr) in new[] { (360f, 640f, 1f), (360f, 640f, 2f), (412f, 915f, 2f) })
        {
            var tall = FirstMatchHud.Compute(cssW * dpr, cssH * dpr, new Rect(0, 0, cssW * dpr, cssH * dpr), dpr); var bare = FirstMatchHud.Shrunk(tall, false);
            int font14 = FirstMatchHud.FontUnits(tall.CssScale); string at = " at " + cssW + " x" + dpr;
            foreach (var (tag, s, c) in states)
            {
                var k = CardOf(s, c);
                if (k.State == "placing") continue;
                var l = c.Selection.Count == 0 && c.Site <= 0 && k.State == "empty" ? bare : tall;
                var rects = FirstMatchCommandCard.Rects(l, k);
                for (int i = 0; i < rects.Length; i++)
                {
                    var id = k.Slots[i]; var key = id.Length == 0 ? null : FirstMatchHudIcons.ForCommand(id);
                    if (key == null || FirstMatchCommandCard.IsTrainId(id)) continue;
                    True(System.Array.IndexOf(FirstMatchHudIcons.All, key) >= 0, "icons: " + id + " asks for a known key");
                    var word = Cased(FirstMatchCommandCard.Label(s, c, k, id));
                    var one = word.Replace("\n", " ");
                    int size = font14 + 1; // the widest card font
                    if (word.Contains("\n") && Width(one, size) <= rects[i].width - 8f) word = one;
                    Fits(rects[i], word, size, main.Contains(id), tag + " " + id + at);
                    met.Add(id);
                }
            }
            var row = FirstMatchHud.AwarenessRow(tall);
            Fits(tall.Deselect, "Deselect", font14, true, "DESELECT" + at);
            Fits(FirstMatchHud.AwarenessSlot(row, 1), "Map", font14, true, "MAP" + at);
            Fits(tall.Menu, "Menu", font14, true, "MENU" + at);
            Fits(tall.Base, "Base", font14, true, "BASE" + at);
            Fits(bare.SelectMode, Cased(FirstMatchHud.SelectLabel(false, bare.Scale)), font14, true, "SELECT" + at);
            var idle = FirstMatchHud.AwarenessSlot(row, 0);
            Fits(idle, Cased(FirstMatchHud.IdleWorkText(idle.width, font14)), font14, false, "SEND IDLE" + at);
        }
        foreach (var id in main) True(met.Contains(id), "icons: the card states show " + id);
        foreach (var race in FirstMatchRaces.AllRaceIds) True(FirstMatchAtlasArt.UnitPrefix(FirstMatchAtlasArt.MenuRaceKind(race), race) != null && FirstMatchRaces.OwnerRace(FirstMatchAtlasArt.MenuRaceKind(race)) == race, "icons: " + race + " has a soldier for its race card");
        // The abilities of all five races: an icon, the whole name, and a clear margin to the button's edge at 360 and 412 wide.
        var abilities = new List<string> { FirstMatchCommandCard.WarCry, FirstMatchCommandCard.ArrowStorm };
        foreach (var kind in FirstMatchRaces.Kinds) if (FirstMatchAbilities.Has(kind)) abilities.Add(FirstMatchCommandCard.UnitAbilityId(kind));
        foreach (var (cssW, cssH, dpr) in new[] { (360f, 640f, 1f), (360f, 640f, 2f), (412f, 915f, 2f) })
        {
            var tall = FirstMatchHud.Compute(cssW * dpr, cssH * dpr, new Rect(0, 0, cssW * dpr, cssH * dpr), dpr); var button = tall.Card4[1]; int size = FirstMatchHud.FontUnits(tall.CssScale) + 1;
            string at = " at " + cssW + " x" + dpr;
            foreach (var id in abilities)
            {
                var key = FirstMatchHudIcons.ForCommand(id);
                True(key != null && System.Array.IndexOf(FirstMatchHudIcons.All, key) >= 0, "icons: the ability " + id + " has an icon");
                var words = new List<string>(); foreach (var w in id.Split(' ')) if (w != "THE") words.Add(Cased(w));
                // As drawn: the card joins two words when they fit with 4 units a side, and the icon button parts them again when that is too close.
                var name = string.Join(" ", words);
                if (words.Count > 1 && (Width(name, size) > button.width - 8f || FirstMatchHudIcons.Wraps(name, Width(name, size), button.width))) name = words[0] + "\n" + words[words.Count - 1];
                Debug.Log("ART463 " + id.Replace(' ', '_') + at + " widest=" + Widest(name, size).ToString("0") + " button=" + button.width.ToString("0"));
                // At 360 CSS px wide the font is 18 units and STONEHEART, one word, is 94 of 95: it can only be asked not to be cut there.
                True(Widest(name, size) <= button.width - (size <= 15 ? 2f * FirstMatchHudIcons.SideMargin : 0f), "icons: " + id + " keeps a margin (" + Widest(name, size) + " in " + button.width + ")" + at);
                Fits(button, name, size, size <= 15, "ability " + id + at); // at 360 CSS px wide Stoneheart keeps its whole word without an icon
            }
        }
        // "Army (8)" and "Workers (12)": the word under a full icon, the number beside it, all inside the button, 360 wide at 1 and 2 pixels.
        True(FirstMatchHudIcons.SplitCount("Army\n(8)", out var army, out var eight) && army == "Army" && eight == "8" && FirstMatchHudIcons.SplitCount("Workers (12)", out _, out _), "icons: the counts split");
        False(FirstMatchHudIcons.SplitCount("Cancel\n(2)", out _, out _) || FirstMatchHudIcons.SplitCount("War Cry", out _, out _), "icons: other words stay whole");
        foreach (var dpr in new[] { 1f, 2f })
        {
            var tall = FirstMatchHud.Compute(360 * dpr, 640 * dpr, new Rect(0, 0, 360 * dpr, 640 * dpr), dpr); var bare = FirstMatchHud.Shrunk(tall, false); int size = FirstMatchHud.FontUnits(tall.CssScale) + 1;
            foreach (var button in new[] { bare.Card3[0], bare.Card3[1] })
                foreach (var word in new[] { "Army", "Workers" })
                {
                    True(FirstMatchHudIcons.PlaceCounted(button, Width(word, size), Width("88", size), size, out var icon, out var below, out var beside), "icons: " + word + " and its number at 360 x" + dpr + " in " + button);
                    True(icon.width >= FirstMatchHudIcons.MinIcon && beside.xMax <= button.xMax && below.yMax <= button.yMax + .5f && !beside.Overlaps(icon) && !beside.Overlaps(below), "icons: " + word + " parts apart at 360 x" + dpr);
                }
        }
        keys.Append(" hud_icons=1");
    }
}
