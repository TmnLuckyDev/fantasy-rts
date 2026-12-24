using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using UnityEngine;

// AI-438 touch_size: in CSS px on a Web page of a dense phone, the thumb controls reach 44 px at 360 wide and 48 at 412, and the HUD covers no more
// height than the layout that ignores the pixel ratio. ART438 lines carry the shares (not pins).
public static partial class FirstMatchFixtureVerifier
{
    public static void RunTouchSize() { var k = new StringBuilder(); VerifyTouchSize(k); Debug.Log("AI438_TOUCH_SIZE_SUCCEEDED" + k); }

    static void VerifyTouchSize(StringBuilder keys)
    {
        foreach (var (w, h, r, meets) in new[] { (360f, 640f, 2f, true), (360f, 640f, 3f, true), (390f, 844f, 3f, true), (412f, 915f, 2f, true), (412f, 915f, 2.625f, true),
            (430f, 932f, 3f, true), (320f, 568f, 2f, false), (360f, 560f, 2f, false), (360f, 640f, 1f, true), (1280f, 720f, 2f, false) })
        {
            var full = new Rect(0, 0, w * r, h * r);
            var l = FirstMatchHud.Compute(w * r, h * r, full, r); var old = FirstMatchHud.Compute(w * r, h * r, full);
            float css = l.Scale / r, target = FirstMatchHud.TargetCssPx(w) - .05f; string at = " at " + w + "x" + h + " ratio " + r;
            var row = FirstMatchHud.AwarenessRow(l);
            var controls = new List<(string, Rect)> { ("MENU", l.Menu), ("BASE", l.Base), ("IDLE", l.Idle), ("SELECT", l.SelectMode), ("minimap", l.Minimap),
                ("DESELECT", l.Deselect), ("STOP BUILDING", l.Stop) };
            for (int i = 0; i < l.Card4.Length; i++) controls.Add(("card " + i, l.Card4[i]));
            for (int i = 0; i < l.Card3.Length; i++) controls.Add(("wide card " + i, l.Card3[i]));
            for (int i = 0; i < FirstMatchHud.GroupSlots; i++) controls.Add(("group " + (i + 1), FirstMatchHud.GroupSlot(row, i)));
            for (int i = 0; i < FirstMatchHud.AwarenessSlots; i++) controls.Add(("row slot " + i, FirstMatchHud.AwarenessSlot(row, i)));
            if (meets)
                foreach (var (name, c) in controls)
                    True(c.width * css >= target && c.height * css >= target, "touch_size: " + name + " is " + (c.width * css).ToString("0.0") + " x " + (c.height * css).ToString("0.0") + " CSS px, target " + target + at);
            True(l.ControlH >= old.ControlH - .001f, "touch_size: no control shrinks" + at);
            float line = FirstMatchHud.FontUnits(l.Scale) * 1.2f + .5f;
            True(l.Notice.height >= 2 * line - .01f && (l.ControlH == old.ControlH || l.Notice.height >= 2 * line + 2.9f), "touch_size: two notice lines are whole, " + l.Notice.height + at);

            // Covered height in device pixels: idle (top bar, bottom block, button row), a unit selected (DESELECT) and a producer selected (training strip).
            float Covered(HudLayout x, int rows) => (x.Top.height + x.Bottom.height + rows * (x.ControlH + FirstMatchHud.Gap)) * x.Scale;
            for (int rows = 1; rows <= 3; rows++)
                True(Covered(l, rows) <= Covered(old, rows) + .5f, "touch_size: the HUD covers no more land, " + Covered(l, rows) + " against " + Covered(old, rows) + " rows " + rows + at);
            Debug.Log("ART438" + at + " control_css=" + (l.ControlH * css).ToString("0.0") + " was=" + (old.ControlH * css).ToString("0.0")
                + " covered_idle=" + (Covered(l, 1) / (h * r)).ToString("0.0000") + " was=" + (Covered(old, 1) / (h * r)).ToString("0.0000")
                + " covered_selected=" + (Covered(l, 2) / (h * r)).ToString("0.0000") + " was=" + (Covered(old, 2) / (h * r)).ToString("0.0000")
                + " covered_training=" + (Covered(l, 3) / (h * r)).ToString("0.0000") + " was=" + (Covered(old, 3) / (h * r)).ToString("0.0000"));

            // Nothing overlaps, also on the narrowest and shortest pages.
            void Apart(params Rect[] rects)
            {
                for (int i = 0; i < rects.Length; i++) for (int j = i + 1; j < rects.Length; j++)
                    True(!rects[i].Overlaps(rects[j]), "touch_size: " + rects[i] + " overlaps " + rects[j] + at);
            }
            Apart(l.Menu, l.Base, l.Notice, l.Resources[0], l.Resources[1], l.Resources[2], l.Resources[3]);
            Apart(l.Idle, l.SelectMode, l.Selection, l.Minimap, l.Card4[0], l.Card4[1], l.Card4[2], l.Card4[3], l.Card4[4], l.Card4[5], l.Card4[6], l.Card4[7]);
            Apart(l.Deselect, row);
            var strip = FirstMatchHud.WithTrainStrip(l); Apart(strip.Deselect, FirstMatchHud.TrainStrip(l), row, strip.Toast, strip.AlertBtn);
            True(l.Selection.width > 0 && l.Card4[7].yMax <= l.Height - l.InsetB && FirstMatchHud.AwarenessSlot(row, 2).xMax <= FirstMatchHud.GroupSlot(row, 0).x, "touch_size: everything fits the page" + at);
        }
        keys.Append(" touch_size=1");
    }
}
