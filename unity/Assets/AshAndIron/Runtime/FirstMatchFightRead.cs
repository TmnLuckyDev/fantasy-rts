using UnityEngine;

namespace AshAndIron.Game
{
    // AI-455 a fight you can follow: the numbers and pure timing of the painted fight drawing. Presentation only.
    public static class FirstMatchFightRead
    {
        // Cells the painted sprite moves: a melee strike goes at the target, a shot kicks back.
        public const float Reach = .46f, ShotKick = -.26f;
        // AI-476: a melee fighter draws back just before its next blow, then steps into it: the whole travel is WindBack + Reach.
        public const float WindBack = .22f, WindSeconds = .22f, UnwindSeconds = .15f;
        // AI-476: degrees the body leans around its feet: into the blow, back while drawing, away when struck, back with a bow.
        public const float LeanIn = 16f, LeanWind = 9f, LeanStruck = 15f, LeanShot = 12f;
        // AI-476: at full crowd density every one of these movements is this much of its duel size.
        public const float CrowdMotion = .5f;
        public static float Calm(float dense) => Mathf.Lerp(1f, CrowdMotion, Mathf.Clamp01(dense));
        // 0 far from the next blow, 1 at the moment of it, back to 0 if the blow never comes. toNext in seconds.
        public static float Windup(float toNext)
        {
            if (toNext >= WindSeconds) return 0f;
            var k = toNext >= 0f ? 1f - toNext / WindSeconds : Mathf.Clamp01(1f + toNext / UnwindSeconds);
            return k * k * (3f - 2f * k);
        }
        // Forward cells of a melee blow: from where the wind-up left the body, to the target, held, and home.
        public static float Strike(float age, float reach, bool wound)
        {
            if (age < 0f || age >= FirstMatchCombatFx.StrikeSeconds) return 0f;
            if (age >= FirstMatchCombatFx.ContactSeconds) return reach * FirstMatchCombatFx.Lunge(age);
            return Mathf.Lerp(wound ? -WindBack : 0f, reach, Mathf.Sin(age / FirstMatchCombatFx.ContactSeconds * Mathf.PI * .5f));
        }
        // AI-476: a fighter that strikes as it is struck shows its own blow first and is thrown back after it, so the two never cancel.
        public static float RecoilFrom(float hitAt, float strikeAt) =>
            hitAt >= strikeAt - FirstMatchCombatFx.ContactSeconds && hitAt < strikeAt + FirstMatchCombatFx.LungeHold ? strikeAt + FirstMatchCombatFx.LungeHold + .02f : hitAt;
        // The struck unit is knocked away once and returns (no shaking).
        public const float RecoilCells = .3f, RecoilSeconds = .24f;
        // AI-476: a fallen painted unit is thrown FallSlide cells off the blow with a small hop, over FallThrow seconds, seen over the living for that long.
        public const float FallSlide = .55f, FallHop = .3f, FallThrow = .28f;
        public static float Recoil(float age) => age <= 0f || age >= RecoilSeconds ? 0f : Mathf.Sin(Mathf.Sqrt(age / RecoilSeconds) * Mathf.PI) * RecoilCells;

        // A fallen painted unit lies at full strength for GhostHold, then fades over GhostFade.
        public const float GhostHold = 1f, GhostFade = .8f, GhostShade = .7f;
        public static float GhostAlpha(float age) => age >= GhostHold + GhostFade ? 0f : Mathf.Clamp01(1f - (age - GhostHold) / GhostFade);

        // The share of the seat colour on an enemy's body; the own side keeps all of it.
        public const float EnemyPaint = .8f; // AI-477: .45 (AI-455) made red Orcs brown and green in a fight; shapes and the own side's rim now keep the heap readable

        // With this many units striking or struck, numbers and impacts get fewer and smaller.
        public const int CrowdAt = 12, CrowdNumbers = 2;
        public const float CrowdImpact = .65f, CrowdFont = .85f;

        // AI-469: a unit's crowd density is 0 with at most one other fighter near it and 1 with DenseFull more.
        public const float NearX = 1.3f, NearZ = 1.5f, DenseFull = 4f, DenseSeconds = .5f;
        // AI-469: what the crowd changes: bodies drawn smaller, enemy bodies a shade darker, the hero sorted HeroLift cells nearer.
        public const float SmallBody = .82f, SmallWide = .77f /* AI-477: the sword soldiers are the wide ones */, EnemyShade = .76f, HeroLift = 1f;
        // AI-469: the own side gets its light outline from this density on and keeps it down to the second value (no blinking).
        public const float RimOn = .3f, RimOff = .08f;
        // AI-494: at full density an enemy's whole body leans this far to its seat colour, so the heap reads as two colours and not as brown, bone and hide.
        public const float EnemyWash = .55f;
        public static Color Wash(Color seat, float dense)
        {
            var top = Mathf.Max(.01f, seat.maxColorComponent);
            return Color.Lerp(Color.white, new Color(seat.r / top, seat.g / top, seat.b / top), EnemyWash * Mathf.Clamp01(dense));
        }
    }
}
