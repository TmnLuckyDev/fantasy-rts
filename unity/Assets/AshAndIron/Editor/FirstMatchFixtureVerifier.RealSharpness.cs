using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using AshAndIron.Game;
using UnityEngine;

// AI-511: a real phone has two or three device pixels per CSS px. Every page must be the same size in CSS px there as at one. A layout is in units and
// the screen is always the same number of units wide, so equal units and equal CSS px per unit at every sharpness mean equal sizes on the glass.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyRealSharpness(System.Text.StringBuilder keys)
    {
        var large = FirstMatchComfort.LargeText; var had = PlayerPrefs.HasKey(FirstMatchComfort.TextKey); var was = PlayerPrefs.GetInt(FirstMatchComfort.TextKey, 0);
        try
        {
            var sizes = new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(375, 812), new Vector2(390, 844), new Vector2(412, 915), new Vector2(844, 390) };
            var pages = 0;
            foreach (var big in new[] { false, true })
            {
                FirstMatchComfort.LargeText = big;
                foreach (var css in sizes)
                {
                    var one = PagesAt(css, 1f);
                    foreach (var ratio in new[] { 2f, 2.625f, 3f })
                    {
                        var sharp = PagesAt(css, ratio);
                        for (var i = 0; i < one.Count; i++) SameSize(one[i].page, sharp[i].page, "real_sharpness: " + one[i].name + " at " + css.x + "x" + css.y + " x" + ratio + (big ? " large text" : ""));
                    }
                    pages = one.Count;
                }
                var narrow = FirstMatchHud.Compute(640, 1136, new Rect(0, 0, 640, 1136), 2f);
                True(narrow.ControlH * narrow.CssScale >= 47.99f && narrow.Menu.height * narrow.CssScale >= 47.99f, "real_sharpness: buttons are 48 CSS px on a sharp 320 wide phone");
            }
            SharpnessSource();
            keys.Append(" real_sharpness=" + pages);
        }
        finally { if (had) PlayerPrefs.SetInt(FirstMatchComfort.TextKey, was); else PlayerPrefs.DeleteKey(FirstMatchComfort.TextKey); FirstMatchComfort.Forget(); }
    }

    static List<(string name, object page)> PagesAt(Vector2 css, float ratio)
    {
        float w = css.x * ratio, t = css.y * ratio;
        var h = FirstMatchHud.Compute(w, t, new Rect(0, 24 * ratio, w, t - (24 + 40) * ratio), ratio); // with a home bar and a notch
        var list = new List<(string, object)>
        {
            ("hud", h), ("text", FirstMatchHud.FontUnits(h.CssScale)), ("css per unit", h.CssScale),
            ("hud with nothing selected", FirstMatchHud.Shrunk(h, false)), ("hud while placing", FirstMatchHud.Shrunk(h, true)), ("hud with map", FirstMatchHud.WithMapShape(h, 88, 40)),
            ("menu", FirstMatchSetupScreen.Compute(h, false, false, 5, true, true)), ("menu with save", FirstMatchSetupScreen.Compute(h, true, true, 5, true)),
            ("hero list", FirstMatchSetupScreen.ComputeHero(h)), ("how to play", FirstMatchSetupScreen.ComputeHow(h, true)), ("replace save", FirstMatchSetupScreen.ComputeConfirm(h)),
            ("settings", FirstMatchSettingsScreen.Compute(h)), ("comfort", FirstMatchComfortScreen.Compute(h)),
            ("map list", FirstMatchPick.Compute(h, PickKind.Map, 6, false)), ("opponent list", FirstMatchPick.Compute(h, PickKind.Opponent, 5, false, 2)),
            ("hero kit", FirstMatchKitScreen.Compute(h, 3)), ("medals", FirstMatchMedals.ComputeList(h)),
            ("online menu", FirstMatchOnlineMenu.Compute(h)), ("result", FirstMatchResultScreen.Compute(h)),
            ("campaign list", CampaignLayouts.List(h)), ("campaign brief", CampaignLayouts.Brief(h, 2, 4, true)), ("campaign skills", CampaignLayouts.Brief(h, 2, 4, false, 5)),
            ("campaign end", CampaignLayouts.End(h, 3, 1, true)),
            ("build list", FirstMatchSheet.Compute(h, SheetKind.Build)), ("hall sheet", FirstMatchSheet.Compute(h, SheetKind.Hall)), ("recruit", FirstMatchRecruit.Layout(h)),
        };
        foreach (OnlineStep step in System.Enum.GetValues(typeof(OnlineStep))) list.Add(("online " + step, FirstMatchOnlineScreen.Compute(h, step)));
        list.Add(("invite link", FirstMatchOnlineScreen.Compute(h, OnlineStep.Join, true)));
        return list;
    }

    static void SameSize(object a, object b, string at)
    {
        if (a == null || b == null) { True(a == null && b == null, at); return; }
        if (a is float f) { True(Mathf.Abs(f - (float)b) < .1f, at + ": " + f + " at sharpness 1, " + b); return; }
        if (a is Rect r) { var s = (Rect)b; SameSize(r.x, s.x, at + " x"); SameSize(r.y, s.y, at + " y"); SameSize(r.width, s.width, at + " width"); SameSize(r.height, s.height, at + " height"); return; }
        var type = a.GetType();
        if (type.IsPrimitive || type.IsEnum || a is string) { True(a.Equals(b), at + ": " + a + " at sharpness 1, " + b); return; }
        if (a is System.Array x) { var y = (System.Array)b; True(x.Length == y.Length, at + " count"); for (var i = 0; i < x.Length; i++) SameSize(x.GetValue(i), y.GetValue(i), at + "[" + i + "]"); return; }
        foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            if (!(a is HudLayout && (field.Name == "Scale" || field.Name == "PxPerCss"))) SameSize(field.GetValue(a), field.GetValue(b), at + " " + field.Name);
    }

    // Drawing code is not a layout, so it is read: a size never comes from Scale, which counts device pixels.
    static void SharpnessSource()
    {
        var bad = new Regex(@"(FontUnits|NormalFont|LargeFont|EnsureStyles|ApplyFont|OnlineStyles|ControlHeight)\([^;()]*(\(\))?\.Scale\)|SelectLabel\([^;]*\.Scale\)|DrawEmptyGroup\([^;]*\.Scale|\d+(\.\d+)?f? */ *h(ud)?\.Scale\b|\.Scale *(<|<=|>|>=) *[\dA-Z]|\.width *\* *h\.Scale");
        foreach (var path in Directory.GetFiles("Assets/AshAndIron/Runtime", "*.cs"))
        {
            var found = bad.Match(File.ReadAllText(path));
            True(!found.Success, "real_sharpness: " + Path.GetFileName(path) + " sizes by device pixels: " + found.Value);
        }
    }
}
