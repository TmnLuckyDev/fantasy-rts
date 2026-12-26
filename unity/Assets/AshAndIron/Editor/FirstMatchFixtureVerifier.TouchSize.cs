using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using UnityEngine;

// AI-438/460 touch_size: in CSS px on a Web page of a dense phone, every control that gives an order, trains, builds or picks a group
// reaches 48 px from 360 wide (42 at 320), MENU and BASE keep their 44, and nothing overlaps, both with a selection and without.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunTouchSize() { var k = new StringBuilder(); VerifyTouchSize(k); Debug.Log("AI438_TOUCH_SIZE_SUCCEEDED" + k); }

    static void VerifyTouchSize(StringBuilder keys)
    {
        foreach (var (w, h, r) in new[] { (360f, 640f, 2f), (360f, 640f, 3f), (390f, 844f, 3f), (412f, 915f, 2f), (412f, 915f, 2.625f),
            (430f, 932f, 3f), (320f, 568f, 2f), (360f, 560f, 2f), (360f, 640f, 1f), (1280f, 720f, 2f) })
        {
            var tall = FirstMatchHud.Compute(w * r, h * r, new Rect(0, 0, w * r, h * r), r); var bare = FirstMatchHud.Shrunk(tall, false);
            bool phone = h > w && h >= 600;
            float css = tall.Scale / r, target = (w >= 360 && h >= 640 && h > w ? 48f : 42f) - .05f; string at = " at " + w + "x" + h + " ratio " + r;
            var row = FirstMatchHud.AwarenessRow(tall);
            var controls = new List<(string, Rect)> { ("IDLE", bare.Idle), ("SELECT", bare.SelectMode), ("SELECT ON", tall.SelectMode), ("DESELECT", tall.Deselect), ("STOP BUILDING", tall.Stop) };
            for (int i = 0; i < tall.Card4.Length; i++) controls.Add(("card " + i, tall.Card4[i]));
            for (int i = 0; i < tall.Card3.Length; i++) { controls.Add(("wide card " + i, tall.Card3[i])); controls.Add(("card with nothing selected " + i, bare.Card3[i])); }
            for (int i = 0; i < FirstMatchHud.GroupSlots; i++) controls.Add(("group " + (i + 1), FirstMatchHud.GroupSlot(row, i)));
            for (int i = 0; i < FirstMatchHud.AwarenessSlots; i++) controls.Add(("row slot " + i, FirstMatchHud.AwarenessSlot(row, i)));
            if (phone || w >= 1000)
                foreach (var (name, c) in controls)
                    True(c.width * css >= target && c.height * css >= target, "touch_size: " + name + " is " + (c.width * css).ToString("0.0") + " x " + (c.height * css).ToString("0.0") + " CSS px, target " + target + at);
            if (phone && w >= 360) foreach (var c in new[] { tall.Menu, tall.Base }) True(c.width * css >= 43.9f && c.height * css >= 43.9f, "touch_size: MENU and BASE keep their size" + at);

            void Apart(string what, params Rect[] rects)
            {
                for (int i = 0; i < rects.Length; i++) for (int j = i + 1; j < rects.Length; j++)
                    True(!rects[i].Overlaps(rects[j]), "touch_size: " + what + ": " + rects[i] + " overlaps " + rects[j] + at);
            }
            Apart("top bar", tall.Menu, tall.Base, tall.Resources[0], tall.Resources[1], tall.Resources[2], tall.Resources[3]);
            Apart("selected", tall.Deselect, tall.SelectMode, tall.Toast, tall.AlertBtn, tall.Selection, tall.Card4[0], tall.Card4[1], tall.Card4[2], tall.Card4[3], tall.Card4[4], tall.Card4[5], tall.Card4[6], tall.Card4[7], row, tall.Top);
            Apart("nothing selected", bare.Toast, bare.AlertBtn, bare.Idle, bare.SelectMode, bare.Card3[0], bare.Card3[1], bare.Card3[2], row, bare.Top);
            True(row.yMax <= tall.Height - tall.InsetB && row.y >= tall.Bottom.y && FirstMatchHud.AwarenessSlot(row, FirstMatchHud.AwarenessSlots - 1).xMax <= FirstMatchHud.GroupSlot(row, 0).x, "touch_size: everything fits the page" + at);
        }
        keys.Append(" touch_size=1");
    }
}
