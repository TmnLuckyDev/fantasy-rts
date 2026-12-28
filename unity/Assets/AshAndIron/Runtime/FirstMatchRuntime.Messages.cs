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
        public const float HallAbove = 120f; // CSS px: how far the Hall of the opening view reaches above the middle of the screen

        Rect MessageRect(HudLayout h, float height)
        {
            if (MapWide && !menuOpen && !EconomyShown) // under the widened order map, where that still ends above the Hall
            {
                float top = h.MiniBig.yMax + 2, high = Mathf.Max(h.Toast.height, height);
                if (top + high <= h.Height * .5f - HallAbove * Mathf.Max(1f, PagePixelRatio()) / h.Scale) return new Rect(h.Toast.x, top, h.Toast.width, high);
            }
            if (MessageLow) { var r = h.Toast; r.yMin = r.yMax - Mathf.Max(r.height, height); return r; }
            float under = Mathf.Max(lowChip.width > 0 ? lowChip.yMax + 2 : 0, practiceLineBottom > 0 ? practiceLineBottom + 2 : 0); // AI-107e
            return FirstMatchGoal.Slot(h, BigMinimapShown(h), OnlineMatch, Mathf.Max(h.Toast.height, height), under);
        }

        // As high as the words need.
        Rect MessageRectFor(HudLayout h, string text, GUIStyle style) =>
            MessageRect(h, style.CalcHeight(new GUIContent(text), MessageRect(h, 0f).width));

        bool MessageUp(HudLayout h) => BottomLine(h).Length > 0 || OffScreenAlert().HasValue || HeaderText(h).Length > 0;
    }
}
