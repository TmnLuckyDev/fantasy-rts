using UnityEngine;

namespace AshAndIron.Game
{
    // AI-455 a fight you can follow: the numbers and pure timing of the painted fight drawing. Presentation only.
    public static class FirstMatchFightRead
    {
        // Cells the painted sprite moves: a melee strike goes at the target, a shot kicks back.
        public const float Reach = .42f, ShotKick = -.12f;
        // The struck unit is knocked away once and returns (no shaking).
        public const float RecoilCells = .2f, RecoilSeconds = .2f;
        public static float Recoil(float age) => age <= 0f || age >= RecoilSeconds ? 0f : Mathf.Sin(Mathf.Sqrt(age / RecoilSeconds) * Mathf.PI) * RecoilCells;

        // A fallen painted unit lies at full strength for GhostHold, then fades over GhostFade.
        public const float GhostHold = 1f, GhostFade = .8f, GhostShade = .7f;
        public static float GhostAlpha(float age) => age >= GhostHold + GhostFade ? 0f : Mathf.Clamp01(1f - (age - GhostHold) / GhostFade);

        // The share of the seat colour on an enemy's body; the own side keeps all of it.
        public const float EnemyPaint = .45f;

        // With this many units striking or struck, numbers and impacts get fewer and smaller.
        public const int CrowdAt = 12, CrowdNumbers = 2;
        public const float CrowdImpact = .65f, CrowdFont = .85f;
    }
}
