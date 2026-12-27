using UnityEngine;

namespace AshAndIron.Game
{
    // AI-475: one place for messages, under the top bar beside the small minimap, clear of the Hall and of the command area. The order of
    // who has it: an answer (toast, armed banner), the attack words, the notice, and only then the goal line.
    public sealed partial class FirstMatchRuntime
    {
        bool goalWaits; // the goal line's time does not run while a message has its place
        // Something else has the top of the screen: the menu, the resource panel or the widened order map. Then the message stays low.
        bool MessageLow => menuOpen || EconomyShown || MapWide;

        Rect MessageRect(HudLayout h, float height)
        {
            if (MessageLow) { var r = h.Toast; r.yMin = r.yMax - Mathf.Max(r.height, height); return r; }
            float under = lowChip.width > 0 ? lowChip.yMax + 2 : 0;
            return FirstMatchGoal.Slot(h, BigMinimapShown(h), OnlineMatch, Mathf.Max(h.Toast.height, height), under);
        }

        // As high as the words need.
        Rect MessageRectFor(HudLayout h, string text, GUIStyle style) =>
            MessageRect(h, style.CalcHeight(new GUIContent(text), MessageRect(h, 0f).width));

        bool MessageUp(HudLayout h) => BottomLine(h).Length > 0 || OffScreenAlert().HasValue || HeaderText(h).Length > 0;
    }
}
