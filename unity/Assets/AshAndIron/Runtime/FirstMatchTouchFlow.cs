using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-380 touch flow rules that need no camera, so a fixture can pin them: what a world tap does while a menu or sheet is open,
    // the double-tap window in real time and device-independent pixels, and which tap wins between an idle unit and a building.
    // Presentation only; nothing here writes the match.
    public enum MenuTap { Pass, Swallow, CloseAndSelect }

    public static class FirstMatchTouchFlow
    {
        public const float DoubleTapSeconds = .35f, DoubleTapDp = 40f, OrderGuardSeconds = .4f, MaxFrameSlack = .15f;

        // A world tap with a menu or sheet open only closes it; on an own unit it closes it and goes on to select that unit. Never an order.
        public static MenuTap Menu(bool menuOrSheetOpen, bool ownUnitUnderTap) => !menuOrSheetOpen ? MenuTap.Pass : ownUnitUnderTap ? MenuTap.CloseAndSelect : MenuTap.Swallow;

        // 40 dp on screen, never below the old 24 px (Unity reports zero dpi when the density is unknown).
        public static float DoubleTapPixels(float dpi) => Mathf.Max(FirstMatchDoubleTap.Pixels, DoubleTapDp * (dpi >= 72f && dpi <= 1000f ? dpi : 160f) / 160f);

        // The time a tap is seen is the frame it was processed in, so the window grows by one frame (capped) at a low frame rate.
        public static float Slack(float frameSeconds) => Mathf.Clamp(frameSeconds, 0f, MaxFrameSlack);

        public static bool OrderAllowed(float now, float guardUntil) => now >= guardUntil;

        public static bool IsIdle(MatchUnit u) => u.hp > 0 && (u.order == "Idle" || u.order == "Stop");

        // The own building or Town Hall whose footprint covers the tapped cell while the nearest unit is idle; null keeps the unit.
        public static MatchUnit BuildingOverIdleUnit(MatchState s, MatchUnit unit, int x, int y)
        {
            if (unit == null || unit.team != 0 || !IsIdle(unit)) return null;
            MatchUnit best = null; float bd = float.MaxValue;
            void Try(MatchUnit b)
            {
                if (b.team != 0 || b.hp <= 0 || b.id == unit.id) return;
                float h = FirstMatchTapPick.FootHalf(b.kind);
                if (Mathf.Abs(b.x - x) > h || Mathf.Abs(b.y - y) > h) return;
                float d = (b.x - x) * (b.x - x) + (b.y - y) * (b.y - y);
                if (d < bd) { bd = d; best = b; }
            }
            foreach (var b in s.buildings) Try(b);
            foreach (var u in s.units) if (FirstMatchSimulation.IsHeadquarters(u)) Try(u);
            return best;
        }
    }
}
