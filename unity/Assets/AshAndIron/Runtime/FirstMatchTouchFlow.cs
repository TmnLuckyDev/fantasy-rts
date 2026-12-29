using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-380 touch flow rules that need no camera, so a fixture can pin them: what a world tap does while a menu or sheet is open,
    // the double-tap window in real time and device-independent pixels, and which tap wins between a unit and a building (AI-389: a unit whose drawn body is
    // under the finger wins; the building wins only when the tap is in its hit area and misses every unit body).
    // Presentation only; nothing here writes the match.
    public enum MenuTap { Pass, Swallow, CloseAndSelect }

    public static class FirstMatchTouchFlow
    {
        public const float DoubleTapSeconds = .35f, DoubleTapDp = 40f, OrderGuardSeconds = .4f, MaxFrameSlack = .15f;

        // A world tap with a menu or sheet open only closes it; on an own unit it closes it and goes on to select that unit. Never an order.
        public static MenuTap Menu(bool menuOrSheetOpen, bool ownUnitUnderTap) => !menuOrSheetOpen ? MenuTap.Pass : ownUnitUnderTap ? MenuTap.CloseAndSelect : MenuTap.Swallow;

        // AI-301j: MENU puts every armed order down, so that the tap that closes it can never cast or order. The large map and the economy panel
        // do the same, except for MOVE and ATTACK MOVE, which are given on a map (`mapOrder`).
        public static bool Disarms(bool menu, bool page, bool mapOrder) => menu || page && !mapOrder;

        // 40 dp on screen, never below the old 24 px (Unity reports zero dpi when the density is unknown).
        public static float DoubleTapPixels(float dpi) => Mathf.Max(FirstMatchDoubleTap.Pixels, DoubleTapDp * (dpi >= 72f && dpi <= 1000f ? dpi : 160f) / 160f);

        // The time a tap is seen is the frame it was processed in, so the window grows by one frame (capped) at a low frame rate.
        public static float Slack(float frameSeconds) => Mathf.Clamp(frameSeconds, 0f, MaxFrameSlack);

        public static bool OrderAllowed(float now, float guardUntil) => now >= guardUntil;

        // AI-389: the margin around a unit's drawn body that still counts as the unit when a building contests the tap.
        public const float TouchMarginDp = 8f;
        public static float TouchMarginPixels(float dpi) => TouchMarginDp * (dpi >= 72f && dpi <= 1000f ? dpi : 160f) / 160f;

        // AI-413: with own units selected, bare ground beside a soldier is a move order. The wide foot radius (FirstMatchTapPick.FootRadiusCells) then
        // gives way to the soldier's drawing, its finger box (onBody) or its own cell. With nothing selected the radius stays.
        public const float OrderingFootRadiusCells = .75f;
        public static bool BesideIsGround(bool ownSelection, bool onBody, MatchUnit nearest, float cells) =>
            ownSelection && !onBody && nearest != null && nearest.team == 0 && !FirstMatchSimulation.IsHeadquarters(nearest) && cells >= OrderingFootRadiusCells;

        // The own building or Town Hall whose footprint covers the cell (nearest anchor); null = none. AI-389: the hit area when no camera
        // draws the building; the runtime otherwise asks BuildingBodyAt.
        public static MatchUnit BuildingAtCell(MatchState s, int x, int y)
        {
            MatchUnit best = null; float bd = float.MaxValue;
            void Try(MatchUnit b)
            {
                if (b.team != 0 || b.hp <= 0) return;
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
