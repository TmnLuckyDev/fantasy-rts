using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-476: a hero skill is seen at the moment it is used: a large sign on the ground, the same sign rising over the hero, and its name (drawn by
    // the HUD). The sign's shape tells what kind of skill it is, its colour is the ring's. Drawing only; the shapes are made once.
    public sealed partial class FirstMatchCombatFx
    {
        public const float CastSeconds = 1f, CastGrow = .25f, CastNameSeconds = 1.5f, CastGround = 5.2f, CastSign = 1.9f, CastRise = .8f;
        public enum Sign { Might, Ward, Gust, Volley, Bloom }
        public static Sign SignOf(string id)
        {
            switch (id)
            {
                case "war-cry": case "grave-might": case "siege-command": case "rallying-horn": case "blood-rush": case "fire-pot": return Sign.Might;
                case "shield-wall": case "stoneheart-aura": case "brace": case "banner-plant": case "caltrop-line": return Sign.Ward;
                case "windstride": case "pace-breaker": return Sign.Gust;
                case "arrow-storm": case "moonshot": case "steady-aim": case "quickdraw": case "hurled-axe": return Sign.Volley;
                default: return Sign.Bloom;
            }
        }

        // The last hero skill seen: the HUD writes its name over the hero until CastNameUntil.
        public string CastName { get; private set; }
        public int CastUnit { get; private set; }
        public bool CastEnemy { get; private set; }
        public float CastNameUntil { get; private set; }
        public Color CastColour { get; private set; }
        public int ActiveCastSigns => Count(CastMark);

        void Announce(Track caster, string id, string name, float now)
        {
            if (!FirstMatchRaces.IsHero(caster.kind)) return;
            var colour = RingColour(id);
            CastName = name; CastUnit = caster.id; CastEnemy = caster.team != FirstMatchRaces.PlayerTeam; CastNameUntil = now + CastNameSeconds; CastColour = colour;
            var sprite = SignArt(SignOf(id));
            var ground = Begin(items, ref cursor, CastMark, now, CastSeconds, sprite, 3);
            ground.flag = caster.id; ground.a = CastGround * (Crowded ? FirstMatchFightRead.CrowdImpact : 1f); ground.b = Crowded ? .6f : .95f; ground.color = colour; ground.p0 = World(caster, 0);
            var sign = Begin(items, ref cursor, CastMark, now, CastSeconds, sprite, AshAndIronPresentation.BarOrder + 5);
            sign.flag = caster.id; sign.v = 1; sign.a = CastSign; sign.b = 1f; sign.color = Color.Lerp(colour, Color.white, .25f); sign.p0 = World(caster, 0);
        }

        void UpdateCast(Item it, float age, float k, Quaternion camRot)
        {
            if (tracks.TryGetValue(it.flag, out var on)) it.p0 = World(on, 0);
            var grow = ReducedMotion ? 1f : Mathf.Clamp01(age / CastGrow); grow = 1f - (1f - grow) * (1f - grow);
            var fade = Mathf.Clamp01((1f - k) * 2.5f);
            var turn = ReducedMotion || it.sr.sprite != SignArt(Sign.Gust) ? 0f : -age * 300f;
            if (it.v == 0)
            {
                it.tr.position = new Vector3(it.p0.x, .09f, it.p0.z); it.tr.rotation = Quaternion.Euler(90f, 0f, turn);
                it.tr.localScale = Vector3.one * it.a * Mathf.Lerp(.3f, 1f, grow);
            }
            else
            {
                var up = camRot * Vector3.up;
                it.tr.position = it.p0 + up * (HeroMarkUp + 1f + (ReducedMotion ? 0f : CastRise * grow)); it.tr.rotation = camRot * Quaternion.Euler(0f, 0f, turn);
                it.tr.localScale = Vector3.one * it.a * Mathf.Lerp(.5f, 1f, grow);
            }
            it.sr.color = new Color(it.color.r, it.color.g, it.color.b, it.b * fade);
        }

        static readonly Sprite[] signs = new Sprite[5];
        static Sprite SignArt(Sign sign)
        {
            if (signs[(int)sign] != null) return signs[(int)sign];
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ai476-" + sign, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                float dx = (x - 47.5f) / 47.5f, dy = (y - 47.5f) / 47.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + .5f;
                float ink; // signed distance into the shape, in radius units: positive inside
                switch (sign)
                {
                    case Sign.Might: // eight long spikes: a shout going out
                        { var tri = Mathf.Abs(Mathf.Repeat(a * 8f, 1f) - .5f) * 2f; ink = Mathf.Min(.36f + .62f * tri * tri * tri - r, r - .24f); break; }
                    case Sign.Ward: // two nested hexagons: a wall of shields
                        { var side = Mathf.Repeat(a * 6f, 1f) - .5f; var hex = r * Mathf.Cos(side * Mathf.PI / 3f); ink = Mathf.Max(.09f - Mathf.Abs(hex - .78f), .06f - Mathf.Abs(hex - .48f)); break; }
                    case Sign.Gust: // three curved strokes
                        { var s = Mathf.Repeat(a * 3f + r * 1.1f, 1f); ink = Mathf.Min(Mathf.Min(.2f - Mathf.Abs(s - .5f), r - .25f), .96f - r); break; }
                    case Sign.Volley: // six heads pointing inward
                        { var off = Mathf.Abs(Mathf.Repeat(a * 6f, 1f) - .5f) * r; ink = Mathf.Max(Mathf.Min((r - .42f) * .55f - off, .82f - r), Mathf.Min(Mathf.Min(.1f - off, r - .75f), .98f - r)); break; }
                    default: // six round petals
                        ink = Mathf.Min(.55f + .38f * Mathf.Abs(Mathf.Cos(a * 6f * Mathf.PI)) - r, r - .34f); break;
                }
                var alpha = Mathf.Clamp01(ink * 30f + .5f);
                var edge = Mathf.Clamp01((ink + .06f) * 30f + .5f); // a dark rim so the sign reads on grass and on bodies
                var light = (byte)(255 * alpha);
                px[y * n + x] = new Color32(light, light, light, (byte)(255 * Mathf.Max(alpha, edge * .7f)));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return signs[(int)sign] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }
    }
}
