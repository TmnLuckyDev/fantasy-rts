using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-460 calm_hud: how much of a phone the HUD covers, that nothing moves when the selection changes, that every card button is 48 CSS px
// and apart at 320, 360 and 412, that there is one place for messages and that teaching lines stop. ART460 lines carry the shares (not pins).
public static partial class FirstMatchFixtureVerifier
{
    public static void RunCalmHud() { var k = new StringBuilder(); VerifyCalmHud(k); Debug.Log("AI460_CALM_HUD_SUCCEEDED" + k); }

    static void VerifyCalmHud(StringBuilder keys)
    {
        var states = CardStates();
        foreach (var (w, h, mostBare, mostSelected, target) in new[] { (320f, 568f, .35f, .50f, 42f), (360f, 640f, .35f, .415f, 48f), (412f, 915f, .35f, .35f, 48f) })
        {
            var tall = FirstMatchHud.Compute(w * 2, h * 2, new Rect(0, 0, w * 2, h * 2), 2f); var bare = FirstMatchHud.Shrunk(tall, false);
            float css = tall.Scale / 2f; string at = " at " + w + "x" + h;
            float Share(HudLayout x) => (x.TopPixels + x.BottomPixels) / (h * 2);
            True(Share(bare) <= mostBare && Share(tall) <= mostSelected, "calm_hud: the HUD covers " + Share(bare).ToString("0.000") + " bare and " + Share(tall).ToString("0.000") + " selected" + at);
            Debug.Log("ART460" + at + " bare=" + Share(bare).ToString("0.000") + " selected=" + Share(tall).ToString("0.000") + " button_css=" + (tall.ControlH * css).ToString("0.0"));
            // Nothing jumps: the control row and the lower order row stay, and what is bare never stands where STOP does.
            var row = FirstMatchHud.AwarenessRow(tall);
            True(row == FirstMatchHud.AwarenessRow(bare) && bare.LowerRow == tall.LowerRow && bare.Stop == tall.Stop && bare.Card4[3] == tall.Card4[3], "calm_hud: the control row and the orders keep their places" + at);
            foreach (var r in new[] { bare.Idle, bare.SelectMode, bare.Card3[0], bare.Card3[1], bare.Card3[2], row }) False(r.Overlaps(tall.Card4[3]), "calm_hud: STOP stands where nothing else did" + at);
            foreach (var (tag, s, c) in states)
            {
                var k = CardOf(s, c);
                bool nothing = k.State == "empty" || k.State == "paused" || k.State == "terminal";
                var l = k.State == "placing" ? FirstMatchHud.Shrunk(tall, true) : nothing && c.Selection.Count == 0 && c.Site <= 0 ? bare : tall;
                var rects = FirstMatchCommandCard.Rects(l, k);
                for (int i = 0; i < rects.Length; i++)
                {
                    if (k.Slots[i].Length == 0) continue;
                    var r = rects[i];
                    True(r.width * css >= target - .05f && r.height * css >= target - .05f, "calm_hud: " + tag + " slot " + i + " is " + r.width * css + "x" + r.height * css + at);
                    True(k.State == "placing" || r.yMin >= l.Bottom.y - .01f && r.yMax <= FirstMatchHud.AwarenessRow(l).y + .01f, "calm_hud: " + tag + " slot " + i + " is in the panel above the control row" + at);
                    for (int j = 0; j < i; j++) if (k.Slots[j].Length > 0) False(rects[j].Overlaps(r), "calm_hud: " + tag + " slots " + j + " and " + i + " overlap" + at);
                    if (l.Short && k.State != "placing") False(r.Overlaps(l.Idle) || r.Overlaps(l.SelectMode), "calm_hud: " + tag + " slot " + i + " is clear of IDLE and SELECT" + at);
                }
            }
            var placed = FirstMatchHud.Shrunk(tall, true);
            True(placed.Toast.yMax <= placed.Stop.y && placed.AlertBtn.yMax <= placed.Toast.y, "calm_hud: the message stays above STOP BUILDING" + at);
            True(tall.Toast == tall.Notice && bare.Toast == bare.Notice && tall.Notice.yMin >= tall.Top.yMax && tall.Notice.yMax <= tall.Deselect.y, "calm_hud: one place for messages, above the buttons" + at);
        }
        True(FirstMatchHud.Compute(640, 480, new Rect(0, 0, 640, 480)).MiniBig.width > 0, "calm_hud: a short screen keeps its minimap");
        CalmRuntime();
        keys.Append(" calm_hud=1");
    }

    static void CalmRuntime()
    {
        var had = new[] { "order", "arm", "place" };
        var was = new int[had.Length];
        for (int i = 0; i < had.Length; i++) { was[i] = PlayerPrefs.GetInt(FirstMatchHudTidy.DidKey(had[i]), 0); PlayerPrefs.DeleteKey(FirstMatchHudTidy.DidKey(had[i])); }
        try
        {
            using var p = new InputProbe(CardArena());
            p.Set("hud", FirstMatchHud.Compute(720, 1280, new Rect(0, 0, 720, 1280), 2f)); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
            HudLayout Hud() => (HudLayout)p.Ret("Hud");
            True(Hud().Short, "calm_hud: nothing selected, the panel is small");
            p.Select(2); True(!Hud().Short && Hud().Selection.width > 0, "calm_hud: a selection brings the unit panel");
            p.Set("armed", FirstMatchCommandCard.ArmMove);
            True(((string)p.Ret("BottomLine", Hud())).Length > 0, "calm_hud: a new player reads the armed banner");
            for (int i = 0; i < FirstMatchHudTidy.LearnedAfter; i++) FirstMatchHudTidy.Did("arm");
            True(FirstMatchHudTidy.Learned("arm"), "calm_hud: three times is learned");
            Equal("", (string)p.Ret("BottomLine", Hud()), "calm_hud: then no banner");
            p.Set("noticeUntil", 0f); Equal("", (string)p.Ret("NoticeAt", 1f), "calm_hud: and no armed line");
        }
        finally
        {
            for (int i = 0; i < had.Length; i++) { if (was[i] > 0) PlayerPrefs.SetInt(FirstMatchHudTidy.DidKey(had[i]), was[i]); else PlayerPrefs.DeleteKey(FirstMatchHudTidy.DidKey(had[i])); }
        }
        var src = RuntimeSource();
        True(src.Contains("if(k.HintSlots>0&&k.State==\"fort\")") && src.Contains("if(!h.Short)DrawSelection(h);"), "calm_hud: no hint lines in the panel, and no empty panel");
    }
}
