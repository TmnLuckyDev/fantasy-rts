using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-499 weapons swing and soldiers fall: a short arc when a melee blow lands, a tip-over of the fallen body and a mark
    // in the side's colour where a soldier died. Drawing only. Both kinds have their own small pool, so a crowd cannot grow them.
    public sealed partial class FirstMatchCombatFx
    {
        public const int ArcSlots = 10, CrowdArcs = 6, FallMarks = 24;
        public const float ArcSeconds = .18f, ArcRadius = .78f, ArcOut = .22f, ArcSweep = 55f;
        public const float TipSeconds = .3f, TipDegrees = 72f;
        public const float FallMarkHold = 2.5f, FallMarkFade = 1.5f, FallMarkWide = .68f, FallMarkStrength = .8f;
        const int SwingArc = 16, FallMark = 17;
        readonly Item[] arcs = new Item[ArcSlots], fallen = new Item[FallMarks];
        int arcCursor, markCursor;

        public static float FallMarkAlpha(float age) => age < 0f || age >= FallMarkHold + FallMarkFade ? 0f : Mathf.Clamp01(1f - (age - FallMarkHold) / FallMarkFade);
        // Degrees the fallen body has tipped over, `age` seconds after the death. side: +1 falls to the right (clockwise), -1 to the left, 0 does not tip.
        public static float FallTilt(float age, float side) { var k = Mathf.Clamp01(age / TipSeconds); return -side * TipDegrees * k * k; }

        public int ActiveArcs => Live(arcs, false);
        public int ShownArcs => Live(arcs, true);
        public int ActiveFallMarks => Live(fallen, false);
        public int ShownFallMarks => Live(fallen, true);
        static int Live(Item[] pool, bool shown) { var n = 0; foreach (var i in pool) if (i != null && i.active && (!shown || i.sr.enabled)) n++; return n; }

        void SpawnArc(Track st, Track v, float t0)
        {
            var limit = Crowded ? CrowdArcs : ArcSlots;
            if (ActiveArcs >= limit) return; // enough blows are on screen; this one keeps its lean only
            var it = Begin(arcs, ref arcCursor, SwingArc, t0, ArcSeconds, ArcArt(), 23);
            it.flag = st.id; it.a = (FirstMatchRaces.IsHero(st.kind) ? 1.25f : 1f) * (Crowded ? .85f : 1f);
            var d = World(v, 0) - World(st, 0);
            if (d.x * d.x + d.z * d.z < .04f) d = new Vector3(st.sdx, 0f, st.sdz);
            it.rot = cam != null ? Mathf.Atan2(Vector3.Dot(d, cam.transform.up), Vector3.Dot(d, cam.transform.right)) * Mathf.Rad2Deg : Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
            it.color = Color.Lerp(Color.white, FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(st.team)), .2f);
            it.sr.flipY = Mathf.Cos(it.rot * Mathf.Deg2Rad) < 0f; // the bright end leads the sweep
        }

        void UpdateArc(Item it, float age, float k, Quaternion camRot)
        {
            if (ReducedMotion || !tracks.TryGetValue(it.flag, out var wielder) || !Visible(wielder)) { it.active = false; it.sr.enabled = false; return; }
            var rad = it.rot * Mathf.Deg2Rad; var side = Mathf.Cos(rad) < 0f ? -1f : 1f;
            var at = World(wielder, 0) + camRot * new Vector3(Mathf.Cos(rad) * ArcOut, PaintedHitUp + Mathf.Sin(rad) * ArcOut, 0f);
            it.tr.position = at;
            it.tr.rotation = camRot * Quaternion.Euler(0f, 0f, it.rot + side * ArcSweep * (1f - 2f * Mathf.Sqrt(k)));
            it.tr.localScale = Vector3.one * it.a * Mathf.Lerp(.85f, 1.1f, k);
            it.sr.color = new Color(it.color.r, it.color.g, it.color.b, Mathf.Clamp01((1f - k) * 2.5f));
            it.sr.enabled = Seen(at);
        }

        // The mark where a soldier fell: flat on the ground, under every unit and shadow.
        void SpawnFallMark(Track v, float t0)
        {
            var m = Begin(fallen, ref markCursor, FallMark, t0, FallMarkHold + FallMarkFade, MarkArt(), FirstMatchEnvArt.DecorOrder + 2);
            var at = World(v, 0); at.y = .1f;
            m.tr.position = at; m.tr.rotation = Quaternion.Euler(90f, 0f, 0f); m.tr.localScale = Vector3.one * FallMarkWide * (FirstMatchRaces.IsHero(v.kind) ? 1.35f : 1f);
            m.color = FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(v.team)); m.foe = v.team != 0;
        }

        void UpdateFallMark(Item it, float age)
        {
            it.sr.color = new Color(it.color.r, it.color.g, it.color.b, FallMarkAlpha(age) * FallMarkStrength * (ReducedMotion ? .7f : 1f));
            it.sr.enabled = !it.foe || Seen(it.tr.position); // the player's own loss is shown where the last of its sight died
        }

        static Sprite arcArt, markArt;

        // The trail of a blade facing +x: bright and widest at the leading (lower) end, thinning and fading behind it.
        static Sprite ArcArt()
        {
            if (arcArt != null) return arcArt;
            const float reach = 28f, spread = 80f * Mathf.Deg2Rad;
            return arcArt = Drawn("ai499-arc", 64, reach / ArcRadius, (dx, dy) =>
            {
                var a = Mathf.Atan2(dy, dx); if (Mathf.Abs(a) > spread) return default;
                var tail = (a + spread) / (2f * spread); // 0 at the blade, 1 at the end of the trail
                var half = Mathf.Lerp(3.6f, .6f, tail);
                var off = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - (reach - 4f)) - half;
                var fade = 1f - tail * tail;
                return off <= 0f ? new Color32(255, 255, 255, (byte)(255f * fade)) : off <= 1.5f ? new Color32(30, 20, 15, (byte)(150f * fade)) : default;
            });
        }

        // Two crossed strokes with a dark rim, tinted with the side's colour.
        static Sprite MarkArt()
        {
            if (markArt != null) return markArt;
            return markArt = Drawn("ai499-mark", 48, 48f, (dx, dy) =>
            {
                var u = Mathf.Abs(dx + dy) * .707f; var v = Mathf.Abs(dx - dy) * .707f;
                var off = Mathf.Min(Mathf.Max(u - 4f, v - 19f), Mathf.Max(v - 4f, u - 19f));
                return off <= 0f ? new Color32(255, 255, 255, 255) : off <= 2.5f ? new Color32(30, 20, 15, 220) : default;
            });
        }

        static Sprite Drawn(string name, int n, float ppu, System.Func<float, float, Color32> pixelAt)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n]; var mid = (n - 1) * .5f;
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) px[y * n + x] = pixelAt(x - mid, y - mid);
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), ppu);
        }
    }
}
