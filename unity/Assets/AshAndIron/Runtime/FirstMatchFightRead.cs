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

        // AI-469: a unit's crowd density is 0 with at most one other fighter near it and 1 with DenseFull more.
        public const float NearX = 1.3f, NearZ = 1.5f, DenseFull = 4f, DenseSeconds = .5f;
        // AI-469 experiment switches (?x469=N), removed before the final build: 1 shrink, 2 rim, 4 bars, 8 effects, 16 enemy shade, 32 hero.
        static int flags = -1;
        public static int Flags
        {
            get
            {
                if (flags < 0) { var url = Application.absoluteURL ?? ""; var at = url.IndexOf("x469=", System.StringComparison.Ordinal); var n = 0; if (at >= 0) for (var i = at + 5; i < url.Length && char.IsDigit(url[i]); i++) n = n * 10 + (url[i] - '0'); flags = n; }
                return flags;
            }
            set => flags = value;
        }
        public const float SmallBody = .82f, EnemyShade = .76f, ThinBar = .65f, NarrowBar = .8f, HeroLift = 1f, DenseImpact = .5f, DenseGhost = .8f, DenseGhostAlpha = .7f;
    }
}
