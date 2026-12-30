using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-479 lists: MAP and OPPONENT open a sheet with every choice; one tap picks and closes, BACK / Esc close with no change,
    // the online menu leaves First Land out, the land picture shows no road, mine or quarry, and both sheets fit the phones.
    private static void VerifyLists(System.Text.StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var large = FirstMatchComfort.LargeText;
        try { ListPicks(); ListOnline(); ListWords(); ListPictures(); ListLayouts(); }
        finally { FirstMatchComfort.LargeText = large; Debug.unityLogger.logEnabled = logged; }
        keys.Append(" lists=1");
    }

    static void ListPicks()
    {
        var store = new MemorySetupStore(); var f = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null);
        Equal(FirstMatchSettings.AshfordOriginal + ":" + MatchSetup.Easy, f.MapId + ":" + f.Choice.difficulty, "lists: the defaults are unchanged");
        float t = 1f;
        True(f.OpenMapPick(t) && f.PickVisible && !f.OpenOpponentPick(t + 1f), "lists: MAP opens one sheet");
        Equal(string.Join(",", FirstMatchMaps.Selectable), string.Join(",", f.PickRows), "lists: solo offers every map");
        Equal(FirstMatchSettings.AshfordOriginal, f.PickCurrent, "lists: the current map is marked");
        True(!f.PickRow("no-such-map", t + 1f) && f.PickVisible, "lists: an unlisted row is refused");
        True(!f.PickRow(FirstMatchSettings.PinewatchVale, t + .1f) && f.PickVisible, "lists: the opening tap does not pick");
        foreach (var map in FirstMatchMaps.Selectable)
        {
            t += 1f; if (!f.PickVisible) True(f.OpenMapPick(t), "lists: the sheet opens again"); t += 1f;
            True(f.PickRow(map, t) && !f.PickVisible && f.SetupVisible, "lists: one tap picks and closes " + map);
            Equal(map + ":" + map, f.MapId + ":" + FirstMatchSetup.LoadMap(store), "lists: the pick is stored");
        }
        t += 1f; True(f.OpenMapPick(t) && f.ClosePick(t + 1f) && !f.PickVisible, "lists: BACK closes");
        t += 2f; True(f.OpenMapPick(t) && f.Back(t + 1f) && !f.PickVisible && f.SetupVisible, "lists: Esc and Android Back close");
        Equal(FirstMatchSettings.TwinmereBasin, f.MapId, "lists: closing changes nothing");

        t += 2f; True(f.OpenOpponentPick(t), "lists: OPPONENT opens");
        Equal(string.Join(",", FirstMatchSetup.Offered()), string.Join(",", f.PickRows), "lists: every race is listed");
        Equal(5, f.PickRows.Count, "lists: five races");
        Equal(MatchSetup.Orc, f.PickCurrent, "lists: the default opponent is marked");
        True(!f.PickAllowed(MatchSetup.Human) && !f.PickRow(MatchSetup.Human, t + 1f) && f.PickVisible, "lists: your own race cannot be the opponent");
        True(f.PickRow(FirstMatchRaces.Undead, t + 1f) && !f.PickVisible, "lists: one tap picks the race");
        Equal(FirstMatchRaces.Undead, FirstMatchSetup.Load(store).opponentRace, "lists: the race is stored");
        t += 3f; True(f.OpenOpponentPick(t) && f.PickRow(MatchSetup.Orc, t + 1f), "lists: back to the default race");
        Equal("", f.Choice.opponentRace, "lists: the default opponent stays stored as empty");
        t += 3f; True(f.OpenOpponentPick(t) && f.Back(t + 1f) && !f.PickVisible && f.Choice.opponentRace == "", "lists: Back keeps the opponent");
        t += 3f; True(f.OpenMapPick(t), "lists: open"); f.Show(); True(!f.PickVisible, "lists: the menu starts without a sheet");

        var saved = new FirstMatchFlow(new MemorySetupStore(), new FakeProbe { Info = new SaveInfo { Valid = true, Tick = 100 } }, () => { }, () => { }, () => null);
        True(saved.Play(1f) && saved.ConfirmVisible && !saved.OpenMapPick(3f) && !saved.OpenOpponentPick(5f), "lists: no sheet over the replace question");
    }

    static void ListOnline()
    {
        var store = new MemorySetupStore(); FirstMatchSetup.StoreMap(store, FirstMatchSettings.FirstLand);
        var f = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null); f.OnlineVisible = true;
        True(!f.OpenOpponentPick(1f) && f.OpenMapPick(1f), "lists: the online menu has the map sheet");
        Equal(5, f.PickRows.Count, "lists: online offers five maps");
        foreach (var map in f.PickRows) True(map != FirstMatchSettings.FirstLand, "lists: First Land is not offered online");
        Equal(FirstMatchSetup.DefaultMap, f.PickCurrent, "lists: online marks the map a room would use");
        True(!f.PickRow(FirstMatchSettings.FirstLand, 2f), "lists: First Land cannot be picked online");
        True(f.Back(3f) && !f.PickVisible && f.OnlineVisible && f.MapId == FirstMatchSettings.FirstLand, "lists: Back returns to the online menu with no change");
        True(f.OpenMapPick(4f) && f.PickRow(FirstMatchSettings.IronbreakPass, 5f) && f.OnlineVisible, "lists: an online pick");
        Equal(FirstMatchSettings.IronbreakPass, FirstMatchSetup.OnlineSettings(f.MapId, f.StartSettings).map, "lists: the room uses it");
    }

    static void ListWords()
    {
        foreach (var map in FirstMatchMaps.Selectable) True(FirstMatchPick.MapLine(map).Length > 10 && FirstMatchPick.SizeLine(map).Length > 0, "lists: words for " + map);
        Equal("Tiny, 36 x 26|Small, 88 x 40|Very large, 176 x 80|Medium, 112 x 64|Large, 144 x 72|Very large, 160 x 88",
            string.Join("|", Array.ConvertAll(FirstMatchMaps.Selectable, FirstMatchPick.SizeLine)), "lists: sizes from the map data");
        var lines = new HashSet<string>(); foreach (var race in FirstMatchSetup.Offered()) lines.Add(FirstMatchPick.RaceLine(race));
        Equal(5, lines.Count, "lists: a line of its own for each race");
    }

    static void ListPictures()
    {
        var allowed = new HashSet<Color32> { FirstMatchPick.Land, FirstMatchPick.Forest, FirstMatchPick.Water, FirstMatchPick.Rock };
        foreach (var map in FirstMatchMaps.Selectable)
        {
            var p = FirstMatchPick.Preview(map, out int w, out int h);
            True(p != null && p.Length == w * h && new Vector2Int(w, h) == FirstMatchPick.Size(map), "lists: a picture for " + map);
            foreach (var c in p) True(allowed.Contains(c), "lists: land, water, rock and forest only on " + map);
            if (map == FirstMatchSettings.FirstLand) continue;
            var data = FirstMatchMaps.Get(map).Map;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                var tile = data.TileAt(x, y);
                if (tile == MapTile.Bridge) True(p[y * w + x].Equals(FirstMatchPick.Land), "lists: a crossing shows as land on " + map);
                if (tile != MapTile.Mine && tile != MapTile.Quarry) continue;
                bool blends = false;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && data.InBounds(x + dx, y + dy) && p[(y + dy) * w + x + dx].Equals(p[y * w + x])) blends = true;
                True(blends, "lists: no lone dot at a deposit on " + map + " " + x + "," + y);
            }
        }
        var first = FirstMatchPick.Preview(FirstMatchSettings.FirstLand, out int fw, out _);
        True(first[9 * fw + 2].Equals(FirstMatchPick.Land) && first[9 * fw + 33].Equals(FirstMatchPick.Land) && first[0 * fw + 17].Equals(FirstMatchPick.Rock), "lists: First Land shows its ridge and no deposit");
    }

    static void ListLayouts()
    {
        foreach (var big in new[] { false, true })
        {
            FirstMatchComfort.LargeText = big;
            foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915), new Vector2(568, 320), new Vector2(640, 360), new Vector2(915, 412) })
            foreach (var ratio in new[] { 1f, 2f })
            foreach (var (kind, count, note) in new[] { (PickKind.Map, 6, false), (PickKind.Map, 5, false), (PickKind.Opponent, 5, false), (PickKind.Opponent, 5, true) })
            {
                var h = FirstMatchHud.Compute(size.x * ratio, size.y * ratio, new Rect(0, 0, size.x * ratio, size.y * ratio), ratio);
                var l = FirstMatchPick.Compute(h, kind, count, note); float fu = FirstMatchHud.FontUnits(h.CssScale), css = h.Scale / ratio;
                string at = "lists: " + size + " @" + ratio + " " + kind + count + (big ? " large " : " ") + (note ? "noted " : "");
                True(l.Panel.x >= -.01f && l.Panel.xMax <= h.Width + .01f && l.Panel.y >= -.01f && l.Panel.yMax <= h.Height + .01f, at + "the sheet is on the screen, " + l.Panel);
                True(l.Back.height * css >= 47.9f && l.Back.width * css >= 47.9f, at + "BACK is at least 48 dp, " + l.Back.size * css);
                for (int i = 0; i < count; i++)
                {
                    var r = l.Rows[i];
                    True(r.height * css >= 47.9f && r.width * css >= 47.9f, at + "a row is at least 48 dp, " + r.size * css);
                    True(r.x >= l.Panel.x && r.xMax <= l.Panel.xMax && r.y >= l.Back.yMax && r.yMax <= l.Panel.yMax + .01f && !r.Overlaps(l.Back) && (!note || !r.Overlaps(l.Note)), at + "a row is in its place " + i);
                    for (int j = i + 1; j < count; j++) True(!r.Overlaps(l.Rows[j]), at + "rows do not overlap");
                }
                // The texts, at the sizes the sheet draws them: every line of words has a line of room.
                float lines = kind == PickKind.Map ? 4f : 3f, lh = Mathf.Min(fu * 1.22f, (l.Rows[0].height - 6) / lines), row = l.Rows[0].width;
                True(lh >= fu * 1.1f, at + "the lines are not squeezed, " + lh + " at " + fu);
                if (kind == PickKind.Map) foreach (var map in FirstMatchMaps.Selectable) Equal(true, WrappedLines(FirstMatchPick.MapLine(map), row - 16, fu) <= 2, at + "two lines say " + map);
                else
                {
                    float ic = Mathf.Min(56, l.Rows[0].height - 12), w = row - ic - 22;
                    foreach (var race in FirstMatchSetup.Offered()) True(WrappedLines(FirstMatchPick.RaceLine(race), w, fu) <= 2, at + "two lines say " + race);
                }
                if (note) True(WrappedLines(FirstMatchPick.FirstLandNote, l.Note.width, fu) <= 2 && l.Note.yMax <= l.Panel.yMax, at + "the note fits");
            }
        }
    }
}
