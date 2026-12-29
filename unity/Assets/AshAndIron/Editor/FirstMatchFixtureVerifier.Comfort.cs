using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.View;
using UnityEngine;

// AI-473 comfort: the three saved choices, the layouts with large text at three phone sizes and the distances between the clear side colours.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyComfort(System.Text.StringBuilder keys)
    {
        var keys3 = new[] { FirstMatchComfort.TextKey, FirstMatchComfort.ColoursKey, FirstMatchComfort.CalmKey };
        var had = new bool[3]; var was = new int[3];
        for (var i = 0; i < 3; i++) { had[i] = PlayerPrefs.HasKey(keys3[i]); was[i] = PlayerPrefs.GetInt(keys3[i], 0); PlayerPrefs.DeleteKey(keys3[i]); }
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try { ComfortSaved(); ComfortLayouts(); PracticeOfferLayouts(); ComfortColours(); }
        finally
        {
            for (var i = 0; i < 3; i++) { if (had[i]) PlayerPrefs.SetInt(keys3[i], was[i]); else PlayerPrefs.DeleteKey(keys3[i]); }
            FirstMatchComfort.Forget(); Debug.unityLogger.logEnabled = logged;
        }
        keys.Append(" comfort=1");
    }

    static void ComfortSaved()
    {
        FirstMatchComfort.Forget();
        True(!FirstMatchComfort.LargeText && !FirstMatchComfort.ClearColours && !FirstMatchComfort.Calm, "comfort: everything is off on a new device");
        Equal(14, FirstMatchHud.FontUnits(1f), "comfort: the text size as before while off");
        FirstMatchComfort.LargeText = true; FirstMatchComfort.ClearColours = true; FirstMatchComfort.Calm = true;
        FirstMatchComfort.Forget();
        True(FirstMatchComfort.LargeText && FirstMatchComfort.ClearColours && FirstMatchComfort.Calm && FirstMatchCombatFx.ReducedMotion, "comfort: the choices are kept on the device");
        PlayerPrefs.SetString(FirstMatchComfort.TextKey, "yes"); PlayerPrefs.SetInt(FirstMatchComfort.ColoursKey, 7); PlayerPrefs.SetInt(FirstMatchComfort.CalmKey, -1);
        FirstMatchComfort.Forget();
        True(!FirstMatchComfort.LargeText && !FirstMatchComfort.ClearColours && !FirstMatchComfort.Calm && !FirstMatchCombatFx.ReducedMotion, "comfort: a damaged entry is off");
    }

    static void ComfortLayouts()
    {
        FirstMatchComfort.LargeText = true;
        foreach (var (css, smallest) in new[] { (new Vector2(320, 568), 13.6f), (new Vector2(360, 640), 15.3f), (new Vector2(412, 915), 17f) })
        {
            var h = FirstMatchHud.Compute(css.x * 2, css.y * 2, new Rect(0, 0, css.x * 2, css.y * 2), 2f);
            float font = FirstMatchHud.FontUnits(h.CssScale); string at = " at " + css;
            True(font * h.Scale / 2f >= smallest, "comfort: large text is " + font * h.Scale / 2f + " CSS px" + at);
            bool Inside(Rect r) => r.xMin >= -.01f && r.xMax <= h.Width + .01f && r.yMin >= -.01f && r.yMax <= h.Height + .01f;
            float line = Mathf.Max(17f, font * 1.15f);
            True(4 + 2 * line <= h.HqBar.y + .5f && h.HqBar.yMax <= h.Top.yMax, "comfort: resources, HQ bar and top bar do not overlap" + at);
            foreach (var r in h.Sheet) True(Inside(r) && r.yMax <= h.SheetRect.yMax && LabelFits("MAIN MENU", r, font), "comfort: the MENU buttons fit" + at);
            True(LabelFits("COMFORT", h.Sheet[1], font) && LabelFits("HOW TO PLAY", h.Sheet[2], font), "comfort: MENU words fit" + at);
            var c = FirstMatchComfortScreen.Compute(h);
            True(Inside(c.Panel) && c.Back.height * h.Scale / 2f >= 42f && c.Back.yMax <= c.Panel.yMax, "comfort: the page fits" + at);
            foreach (var r in c.Buttons) True(LabelFits("SIDE COLOURS: NORMAL", r, font), "comfort: the page's buttons hold their words" + at);
            for (var i = 0; i < c.Notes.Length; i++) True(TextW(FirstMatchComfort.Notes[i], font) <= 1.9f * c.Notes[i].width, "comfort: a note takes at most two lines, " + i + at);
            var s = FirstMatchSettingsScreen.Compute(h);
            True(Inside(s.Panel) && LabelFits("COMFORT", s.Sound, font), "comfort: match settings fit" + at);
            var on = FirstMatchOnlineMenu.Compute(h);
            True(Inside(on.Panel) && on.Comfort.yMax <= on.Panel.yMax && LabelFits("YES, SURRENDER", on.Top, font), "comfort: the online menu fits" + at);
            var how = FirstMatchSetupScreen.ComputeHow(h);
            True(Inside(how.Panel), "comfort: HOW TO PLAY fits" + at);
            var lobby = FirstMatchSetupScreen.Compute(h, true, false, 5, true);
            True(lobby.Bottom <= h.Height + .5f, "comfort: the lobby fits, bottom " + lobby.Bottom + " of " + h.Height + at);
            var result = FirstMatchResultScreen.Compute(h, false, RematchStatus.Unavailable, true);
            True(Inside(result.Easier) && Inside(result.PlayAgain), "comfort: the result screen fits" + at);
            var build = FirstMatchSheet.Compute(h, SheetKind.Build);
            foreach (var r in build.Rows) True(Inside(r) && r.height * h.Scale / 2f >= 42f, "comfort: build tiles fit" + at);
            True(Inside(build.Info) && build.Info.height >= 3 * font * 1.2f, "comfort: the build information keeps three lines" + at);
        }
        FirstMatchComfort.LargeText = false;
    }

    static void PracticeOfferLayouts()
    {
        foreach (bool large in new[] { false, true })
        {
            FirstMatchComfort.LargeText = large;
            foreach (var px in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            foreach (float density in new[] { 1f, 2f })
            {
                var h = FirstMatchHud.Compute(px.x * density, px.y * density, new Rect(0, 0, px.x * density, px.y * density), density);
                float font = FirstMatchHud.FontUnits(h.CssScale);
                string at = $" at {px}, large={large}, density={density}";
                bool Contains(Rect p, Rect r) => r.width > 0 && r.height > 0 && r.xMin >= p.xMin - .01f && r.xMax <= p.xMax + .01f &&
                    r.yMin >= p.yMin - .01f && r.yMax <= p.yMax + .01f;
                var screen = new Rect(0, 0, h.Width, h.Height);
                var how = FirstMatchSetupScreen.ComputeHow(h, true);
                True(Contains(screen, how.Panel) && Contains(how.Panel, how.Practice) && Contains(how.Panel, how.Back), "practice help fits" + at);
                True(!Meet(how.Practice, how.Back) && how.Lines[how.Lines.Length - 1].yMax <= how.Back.yMin &&
                    LabelFits(FirstMatchSetupScreen.PracticeLabel, how.Practice, font + 2), "practice help buttons fit without overlap" + at);
                foreach (bool save in new[] { false, true })
                {
                    var lobby = FirstMatchSetupScreen.Compute(h, save, false, 5, true, true);
                    var regular = FirstMatchSetupScreen.Compute(h, save, false, 5, true);
                    True(Contains(screen, lobby.Panel) && Contains(screen, lobby.Footer), "practice lobby fits" + at);
                    True(Mathf.Abs(lobby.Play.y - regular.Play.y) < .01f && lobby.Play.x == regular.Play.x &&
                        lobby.Play.size == regular.Play.size, "offer preserves PLAY position and size" + at);
                    if (save)
                        True(Contains(lobby.Panel, lobby.Resume) && Mathf.Abs(lobby.Resume.y - regular.Resume.y) < .01f &&
                            lobby.Resume.size == regular.Resume.size && !Meet(lobby.Play, lobby.Resume), "offer preserves RESUME" + at);
                    True(Contains(lobby.Panel, lobby.Practice) && Contains(lobby.Panel, lobby.Skip) && !Meet(lobby.Practice, lobby.Skip) &&
                        !Meet(lobby.Medals, lobby.Help) && lobby.Help.yMax <= lobby.Practice.yMin + .01f &&
                        lobby.Practice.yMax <= lobby.Cards[0].yMin + .01f, "offer fits between the header and cards" + at);
                    True(LabelFits(FirstMatchSetupScreen.PracticeLabel, lobby.Practice, font + 2) &&
                        LabelFits(FirstMatchSetupScreen.SkipLabel, lobby.Skip, font + 2), "offer labels fit" + at);
                    foreach (var card in lobby.Cards)
                        True(card.height >= 40f && card.yMax <= lobby.Play.yMin + .01f, $"race cards fit above PLAY (save={save}, h={card.height}, card bottom={card.yMax}, play={lobby.Play.yMin})" + at);
                }
            }
        }
        FirstMatchComfort.LargeText = false;
    }

    // Machado, Oliveira and Fernandes (2009), severity 1, on linear RGB.
    static readonly float[][] ColourSight =
    {
        new[] { 1f, 0, 0, 0, 1, 0, 0, 0, 1 },
        new[] { .152286f, 1.052583f, -.204868f, .114503f, .786281f, .099216f, -.003882f, -.048116f, 1.051998f }, // protanopia
        new[] { .367322f, .860646f, -.227968f, .280085f, .672501f, .047413f, -.01182f, .04294f, .968881f }, // deuteranopia
        new[] { 1.255528f, -.076749f, -.178779f, -.078411f, .930809f, .147602f, .004733f, .691367f, .3039f }, // tritanopia
    };

    static Vector3 Lab(Color c, float[] m)
    {
        float r = Mathf.GammaToLinearSpace(c.r), g = Mathf.GammaToLinearSpace(c.g), b = Mathf.GammaToLinearSpace(c.b);
        float sr = Mathf.Clamp01(m[0] * r + m[1] * g + m[2] * b), sg = Mathf.Clamp01(m[3] * r + m[4] * g + m[5] * b), sb = Mathf.Clamp01(m[6] * r + m[7] * g + m[8] * b);
        float F(float t) => t > .008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;
        float x = F((.4124f * sr + .3576f * sg + .1805f * sb) / .95047f), y = F(.2126f * sr + .7152f * sg + .0722f * sb), z = F((.0193f * sr + .1192f * sg + .9505f * sb) / 1.08883f);
        return new Vector3(116f * y - 16f, 500f * (x - y), 200f * (y - z));
    }

    static void ComfortColours()
    {
        FirstMatchComfort.ClearColours = false;
        var normal = FirstMatchSeatColour.Of(1);
        True(FirstMatchSeatColour.Of(0) < FirstMatchSeatColour.Count && normal < FirstMatchSeatColour.Count, "comfort: race colours while off");
        var red = AshAndIronPresentation.BarColour(true, 1f);
        FirstMatchComfort.ClearColours = true;
        True(FirstMatchSeatColour.Of(0) == FirstMatchSeatColour.ClearOwn && FirstMatchSeatColour.Of(1) == FirstMatchSeatColour.ClearEnemy, "comfort: the local side is light blue, the other dark orange, for any race");
        True(red != AshAndIronPresentation.BarColour(true, 1f), "comfort: the enemy bar follows");
        var pairs = new[]
        {
            (FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearOwn, 0), FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearEnemy, 0)),
            (FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearOwn, 1), FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearEnemy, 1)),
            (FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearOwn, 2), FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearEnemy, 2)),
            (AshAndIronPresentation.BarColour(false, 1f), AshAndIronPresentation.BarColour(true, 1f)),
        };
        for (var p = 0; p < pairs.Length; p++)
            for (var v = 0; v < ColourSight.Length; v++)
            {
                var a = Lab(pairs[p].Item1, ColourSight[v]); var b = Lab(pairs[p].Item2, ColourSight[v]);
                True((a - b).magnitude >= 40f, "comfort: pair " + p + " sight " + v + " differs by " + (a - b).magnitude);
                True(a.x - b.x >= 18f, "comfort: pair " + p + " sight " + v + " is lighter for the own side also in grey, by " + (a.x - b.x));
            }
        // The drawn body, not only the seat colour: pale bone times the enemy tint against the own light blue.
        int foe = FirstMatchRaces.PlayerTeam == 0 ? 1 : 0; var drawn = FirstMatchAtlasArt.BodyColour(foe, new Color(1f, 1f, 1f, .62f));
        True(drawn.a == .62f && FirstMatchAtlasArt.BodyColour(FirstMatchRaces.PlayerTeam, Color.white) == Color.white, "comfort: the tint keeps the fading and leaves your own units alone");
        var bone = new Color(.85f, .81f, .69f); var own = FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.ClearOwn, 1);
        for (var v = 0; v < ColourSight.Length; v++)
        {
            float gap = Lab(own, ColourSight[v]).x - Lab(new Color(bone.r * drawn.r, bone.g * drawn.g, bone.b * drawn.b), ColourSight[v]).x;
            True(gap >= 18f, "comfort: enemy bone sight " + v + " is darker than your blue, by " + gap);
        }
        FirstMatchComfort.ClearColours = false;
        True(FirstMatchAtlasArt.BodyColour(foe, Color.white) == Color.white, "comfort: no tint while off");
        Equal(normal, FirstMatchSeatColour.Of(1), "comfort: back to the race colour");
    }
}
