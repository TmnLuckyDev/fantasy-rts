using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public delegate bool FxPositionLookup(int id, out Vector2 position);

    // Per-entity combat pose applied by AshAndIronPresentation to the painted sprite only (never to the ring or the sim).
    public struct CombatPose
    {
        public float dx, dy, dz, sx, sy, flash, dark; // dark stays 0: Phaser draws no damaged building art
        public float tilt, dense; // AI-476: degrees the painted body leans round its feet; how crowded it fights
        public bool rim; // AI-469: the own side's light outline in a crowd
        public static CombatPose Identity => new CombatPose { sx = 1, sy = 1 };
    }

    /// <summary>
    /// AI-089: presentation-only combat feedback. It READS the match state once per sim tick (Observe) and never writes it.
    /// Strikes are derived from the sim's cooldown reset or explicit retaliation target, melee victims from the HP drop,
    /// deaths from a tracked entity leaving the lists. AI-091p: a ranged strike
    /// reads its arrow from s.missiles (target and arrival tick) and flies it for arrives - tick ticks; the flash, spark and
    /// push play when the entry leaves the list and its target lost HP. Effects are pooled; nothing allocates per frame.
    /// </summary>
    public sealed partial class FirstMatchCombatFx
    {
        public const float TickSeconds = .05f, ContactSeconds = .05f, StrikeSeconds = .3f, LungeHold = .12f, HitFlashSeconds = .1f, JiggleSeconds = .22f,
            FallSeconds = .18f /* Phaser: rotation 1.4 rad at age/130 ms */, GhostSeconds = .95f /* Phaser 'fallen' 950 ms */, CorpseSeconds = 34f /* Phaser corpseLifetime 34 s */;
        public static bool UndeadCorpses; // Phaser leaves corpses only for Undead; Human and Orc leave none (no Undead exists in Unity yet)
        public static bool ReducedMotion; // AI-473: set by FirstMatchComfort.Calm; drops swings, lunge, jiggle, shake, fall and smoke

        // AI-129: ?fxhold=1 runs every FX clock at 0.1x (Time.unscaledTime scaled), so a 0.5 s capture spans a whole lunge, swing,
        // spark and death ghost. Read once from the page URL here, so no runtime hook is needed. The simulation is untouched.
        public const float HoldScale = .1f;
        static float timeScale = -1f;
        public static float TimeScale
        {
            get { if (timeScale < 0f) timeScale = (Application.absoluteURL ?? "").Contains("fxhold=1") ? HoldScale : 1f; return timeScale; }
            set { timeScale = value; }
        }
        public static float Clock(float unscaledTime) => unscaledTime * TimeScale;

        // AI-129b: ?fxtick=N freezes the FIRST strike generation (and the first death) at strike tick + N, so one capture shows the
        // lunge, swing, flash, spark or ghost. Read here only (no runtime hook). 0 = off. Later strikes spawn nothing, so the frame stays clean.
        static int fxTick = -1;
        public static int FxTick
        {
            get
            {
                if (fxTick >= 0) return fxTick;
                fxTick = 0; var url = Application.absoluteURL ?? ""; var at = url.IndexOf("fxtick=");
                if (at >= 0) { var n = 0; var i = at + 7; while (i < url.Length && url[i] >= '0' && url[i] <= '9' && n < 1000) n = n * 10 + (url[i++] - '0'); fxTick = n; }
                return fxTick;
            }
            set { fxTick = value; }
        }
        // Age of an event that started `lead` ticks after the strike tick, held at strike tick + FxTick (no change when the freeze is off).
        public static float FrozenAge(float age, float eventAt, int lead)
        {
            if (FxTick <= 0 || eventAt < -50f) return age;
            return Mathf.Min(age, Mathf.Max(0f, (FxTick - lead) * TickSeconds));
        }
        float holdStrikeAt = float.NaN; bool holdDeath;

        // AI-129 building fire: flames of 10x14 texels at .05 u (about 14x20 px at the opening zoom), orange with a yellow core,
        // bobbing 2 px peak to peak at 4 Hz, each with a smoke pip. Two flames under 50% HP, three at 25% or less.
        public const int FlameW = 10, FlameH = 14, FlameSlots = 6;
        public const float FlameTexel = .05f, FlameHz = 4f, FlameBobPx = 2f;
        public static float FlameBob(float now, float phase) => ReducedMotion ? 0f : Mathf.Sin(now * FlameHz * 2f * Mathf.PI + phase) * FlameBobPx * .5f;
        public static int FlameCount(int dmg) => dmg >= 2 ? 3 : dmg == 1 ? 2 : 0;

        const int Arrow = 1, Flash = 2, Spark = 3, Ghost = 4, Puff = 5, CorpseBlob = 6, CorpseBar = 7, Ash = 8, MeleeSwing = 9,
            Impact = 10, Anim = 11, // AI-400f: painted one-shot hit (counts as a flash) and any other painted animation
            Ring = 12; // AI-045: an ability's radius ring at the cast
        const int CastMark = 15; // AI-476: a hero skill's sign
        const int DustRing = 13, LobShadow = 14; // AI-444: under a thrown stone, and where a siege shot lands
        const int Painted = 2; // AI-400f: Item.flag of a painted projectile
        const string Footman = "Footman";
        const string Grunt = "Grunt";
        const float FollowThroughSeconds = .15f;

        sealed class Track
        {
            public int id, team, hp, cooldown, x, y, seen, dhp, gain, dmg, landTick, combatTick;
            public string kind;
            public bool building, gone, claimed, raising, painted; // AI-400f: painted = a building drawn from a painted atlas
            public MatchUnit entity;
            public float strikeAt = -99, sdx, sdz, hitAt = -99, hdx, hdz, nextPuff, bigAt = -99;
            public float vx, vz, reach, kx, kz, nextAt = -99; public int foe; public bool wound, walking; // AI-476: drawn direction of its blow and of the blow it takes
            public Item[] flame = new Item[3], smoke = new Item[3]; // AI-129: pooled fire for a burning building
        }

        sealed class Item
        {
            public GameObject go; public Transform tr; public SpriteRenderer sr;
            public bool active, foe /* AI-499 */; public int kind, flag, v; // AI-400f: v = FxId of a painted item
            public float t0, dur, a, b, c, rot, kx, kz; // AI-476: kx, kz = the way a falling body is thrown
            public Vector3 p0, p1;
            public Color color; public Material mat0;
        }

        readonly Camera cam;
        readonly System.Func<MatchUnit, Sprite> spriteFor;
        readonly FxPositionLookup lookup;
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();
        readonly List<Track> buildingTracks = new List<Track>(), victims = new List<Track>(), strikers = new List<Track>(), gone = new List<Track>();
        readonly Stack<Track> free = new Stack<Track>();
        struct Flight { public int attacker, target, arrives; public bool siege; public FxId fx; }
        readonly List<Flight> flights = new List<Flight>(64); // AI-091p: s.missiles as of the last Observe
        readonly Item[] items = new Item[128], corpses = new Item[48];
        int cursor, corpseCursor, gen, lastTick, seed, stepped = 1; // stepped: ticks since the last Observe
        MatchState last;
        int[] vis; MatchState visState; // AI-144: the fog is sized by the match map
        GameObject root;
        Sprite boulder, blob, flashArt, sparkArt, arrow, pixel, sword, axe, flameArt;
        readonly Item[] flames = new Item[FlameSlots * 3], smokes = new Item[FlameSlots * 3]; // built up front so a fire starting mid-match allocates nothing

        public int ActiveFlames { get { var n = 0; foreach (var i in flames) if (i != null && i.active) n++; return n; } }
        public Sprite FlameSprite => flameArt;
        public Sprite SwordSprite => sword;
        public Sprite AxeSprite => axe;
        public int StrikesObserved { get; private set; }
        float LastClock; // the clock of the last Update, for effects started by a rebaseline
        float observedAt; // AI-476
        // AI-054: what a sound can hear: the cue and the map cell. Only for things the player can see (the same fog rule as the effects).
        public System.Action<SoundCue, int, int> Sound;
        // AI-424: the state is a shadow refilled from a session's view. Its ticks can skip a few (a slow frame) or go back (a predicted tick redone),
        // neither of which is a new match, and it lists hidden enemies, so a shot is drawn only between two cells the player sees.
        public bool ViewFed;
        public const int ViewTickGap = 10, SameShotTicks = 8; // half a second; no shooter fires twice within SameShotTicks
        readonly Dictionary<int, int> launched = new Dictionary<int, int>(), landed = new Dictionary<int, int>(); // shooter id -> the arrival tick of its last shot
        readonly List<int> expiredEventKeys = new List<int>();

        public int RecentCombatEvents => castSeen.Count + launched.Count + landed.Count;

        void ExpireObservedEvents(Dictionary<int, int> seen, int after = int.MaxValue)
        {
            // Keep enough history for a skipped observation and for shot deduplication in a predicted view.
            int before = lastTick - ViewTickGap - SameShotTicks;
            expiredEventKeys.Clear();
            foreach (var entry in seen)
                if (entry.Value < before || entry.Value > after) expiredEventKeys.Add(entry.Key);
            foreach (int key in expiredEventKeys) seen.Remove(key);
        }

        static bool Again(Dictionary<int, int> seen, int shooter, int arrives) { if (seen.TryGetValue(shooter, out var was) && Mathf.Abs(arrives - was) < SameShotTicks) return true; seen[shooter] = arrives; return false; }
        void Emit(SoundCue cue, Track t) { if (Sound != null && Visible(t)) Sound(cue, t.x, t.y); }
        public int PoolSize { get { int n = 0; foreach (var i in items) if (i != null) n++; foreach (var i in corpses) if (i != null) n++; return n; } }
        public int ActiveGhosts => Count(Ghost);
        public int ActiveCorpses => Count(CorpseBlob);
        public int ActiveArrows => Count(Arrow);
        public int ActiveFlashes => Count(Flash) + Count(Impact);
        // AI-400f: fixture views of the painted items.
        public int ActivePainted(FxId id) { var n = 0; foreach (var i in items) if (i != null && i.active && ((i.kind == Arrow && i.flag == Painted) || i.kind == Impact || i.kind == Anim) && i.v == (int)id) n++; return n; }
        public int VisiblePainted(FxId id) { var n = 0; foreach (var i in items) if (i != null && i.active && i.sr.enabled && ((i.kind == Arrow && i.flag == Painted) || i.kind == Impact || i.kind == Anim) && i.v == (int)id) n++; return n; }
        public int ActiveMeleeSwings => Count(MeleeSwing);

        public FirstMatchCombatFx(Camera camera, System.Func<MatchUnit, Sprite> spriteFor, FxPositionLookup lookup)
        {
            cam = camera; this.spriteFor = spriteFor; this.lookup = lookup;
            root = new GameObject("combat fx pool");
            blob = MakeBlob(); flashArt = MakeFlash(); sparkArt = MakeSpark(); arrow = MakeArrow(); boulder = MakeBoulder(); sword = MakeSword(); axe = MakeAxe(); flameArt = MakeFlame();
            for (var i = 0; i < flames.Length; i++)
            {
                flames[i] = Create(); flames[i].sr.sprite = flameArt; flames[i].sr.sortingOrder = 12;
                smokes[i] = Create(); smokes[i].sr.sprite = blob; smokes[i].sr.sortingOrder = 13;
            }
            var px = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var fill = new Color32[16]; for (var i = 0; i < 16; i++) fill[i] = new Color32(255, 255, 255, 255);
            px.SetPixels32(fill); px.Apply(false, true);
            pixel = Sprite.Create(px, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4f);
        }

        // ---- pure timing (fixture-verified) ----
        // AI-086 D-086-01: Phaser max(2, ceil(dist_px / 24)) ticks, i.e. the smallest n >= 2 with 9 n^2 >= 16 d2 (d2 in cells squared).
        public static int ArrowTicks(int d2) => FirstMatchCombat.FlightTicks(d2); // AI-091p: the simulation's own flight time

        // 0 at the strike tick, 1 at contact (one tick later), back to 0 by StrikeSeconds.
        public static float Lunge(float age)
        {
            if (age <= 0 || age >= StrikeSeconds) return 0;
            if (age <= ContactSeconds) return Mathf.Sin(age / ContactSeconds * Mathf.PI * .5f);
            if (age <= LungeHold) return 1; // AI-455: the blade stays at the target long enough to be seen
            var k = (age - LungeHold) / (StrikeSeconds - LungeHold);
            return 1 - k * k * (3 - 2 * k);
        }

        // The weapon crosses the target direction at the same instant as the hit flash.
        public static float MeleeSwingAngleOffset(float age)
        {
            if (age <= ContactSeconds) return Mathf.Lerp(96f, 0f, age / ContactSeconds);
            return Mathf.SmoothStep(0f, -72f, (age - ContactSeconds) / (FollowThroughSeconds - ContactSeconds));
        }

        static bool UsesMeleeSwing(string kind) => kind == Footman || kind == Grunt;

        public Sprite PixelSprite => pixel;

        // AI-129b: the Codex swing sprites were 56 texels at 46 ppu = 1.2 u (about 3 character heights). 100 ppu gives .56 u = 14 art px.
        public const float WeaponPpu = 100f, WeaponMaxArtPx = 14.5f;
        public const float MaxFlashMix = .25f; // AI-129d: was .6; a struck body kept under 40% of its team colour, which a hue count reads as no team colour at all
        // AI-129c/d: contact flash with a white core for the first two strike frames (HitFlashSeconds = 2 ticks). The glow around the core is
        // translucent and the sparks are diamonds that fly clear of the body, so the victim's team colour stays readable.
        // 1 art px = 1.25/32 u. Unit flash sprite .4 u * .9 start scale * .7 core = .25 u = 6.5 art px core; lead spark .235 u = 6 art px.
        public const float ArtPxU = 1.25f / 32f, FlashCoreFrac = .7f, UnitFlashSize = .4f, FlashStartScale = .9f, SparkBigU = .235f, SparkSmallU = .12f, SparkBigSeconds = .1f;
        public static float FlashCoreArtPx(float size, float k) => size * (FlashStartScale + .2f * k) * FlashCoreFrac / ArtPxU;
        public static float SparkSizeU(float age, bool lead) => lead && age < SparkBigSeconds ? SparkBigU : SparkSmallU; // only the lead spark is big, so a flash plus spark never hides the target's team colour
        public static readonly Color SparkA = new Color(1f, .78f, .25f), SparkB = new Color(1f, .62f, .16f); // R>240, G>150, B<120 in 8 bit
        public const float ActorSparkReach = .5f, GlowAlpha = 70f;
        public Sprite FlashSprite => flashArt;
        public Sprite SparkSprite => sparkArt;
        // Screen-up height of the hit flash above the unit's ground point: the sprite spans about -.38 to .98, so .1 is the lower third.
        public const float UnitHitUp = .1f;
        public static float HitFlash(float age) => age < 0 || age >= HitFlashSeconds ? 0 : 1 - age / HitFlashSeconds;

        public static Color Tint(Color baseColor, CombatPose p)
        {
            var k = 1 - p.dark;
            var c = new Color(baseColor.r * k, baseColor.g * k, baseColor.b * k, baseColor.a);
            // AI-129: at most 60% towards the hit tint, so the faction colour always shows through (at least 40% of it remains)
            return p.flash <= 0 ? c : Color.Lerp(c, new Color(1f, .5f, .4f, c.a), Mathf.Min(MaxFlashMix, Mathf.Clamp01(p.flash)));
        }

        public CombatPose Pose(int id, float now, bool baked = false, float dense = 0f) // AI-311: baked = atlas art, the clip carries the strike so no procedural lunge
        {
            var p = CombatPose.Identity;
            if (!tracks.TryGetValue(id, out var t)) return p;
            var hit = FrozenAge(now - t.hitAt, t.hitAt, 1);
            if (t.building)
            {
                                if (hit >= 0 && hit < JiggleSeconds)
                {
                    if (!ReducedMotion) p.dx = Mathf.Sin(hit * 80f) * .07f * (1 - hit / JiggleSeconds);
                    p.flash = .55f * HitFlash(hit);
                }
                return p;
            }
            var l = Lunge(FrozenAge(now - t.strikeAt, t.strikeAt, 0));
            if (baked) { PaintedPose(t, now, dense, ref p); return p; }
            if (l > 0 && !baked && !ReducedMotion && !UsesMeleeSwing(t.kind))
            {
                var reach = FirstMatchTroops.IsRanged(t.kind) ? -.12f : .38f;
                p.dx = t.sdx * reach * l; p.dz = t.sdz * reach * l; p.sx = 1 + .14f * l; p.sy = 1 - .1f * l;
            }
            if (hit >= 0 && hit < JiggleSeconds)
            {
                p.flash = HitFlash(hit);
                if (!ReducedMotion) { var push = .16f * (1 - hit / JiggleSeconds) * Mathf.Cos(hit * 38f); p.dx += t.hdx * push; p.dz += t.hdz * push; }
            }
            return p;
        }

        // AI-455 and AI-476: the painted body goes with its strike clip: drawn back, into the blow, leaning, thrown back when struck. Drawing only.
        void PaintedPose(Track t, float now, float dense, ref CombatPose p)
        {
            p.dense = dense;
            var age = FrozenAge(now - t.strikeAt, t.strikeAt, 0);
            var hit = FrozenAge(now - t.hitAt, t.hitAt, 1);
            p.flash = HitFlash(hit);
            if (ReducedMotion) return;
            var calm = FirstMatchFightRead.Calm(dense);
            var upright = FirstMatchRaces.RoleOf(t.kind) == Role.Siege || FirstMatchRaces.IsShip(t.kind); // machines and hulls do not lean
            float go = 0f, lean = 0f; // lean: positive toward the target
            if (FirstMatchTroops.IsRanged(t.kind))
            {
                var l = Lunge(age);
                go = FirstMatchFightRead.ShotKick * l; lean = -FirstMatchFightRead.LeanShot * l;
            }
            else
            {
                go = FirstMatchFightRead.Strike(age, t.reach, t.wound);
                lean = go >= 0f ? FirstMatchFightRead.LeanIn * go / Mathf.Max(.01f, t.reach) : FirstMatchFightRead.LeanWind * go / FirstMatchFightRead.WindBack;
                if ((age < 0f || age >= StrikeSeconds) && !t.walking && t.foe > 0 && tracks.ContainsKey(t.foe) && now - t.strikeAt < 3f)
                {
                    var w = FirstMatchFightRead.Windup(t.nextAt - now);
                    go = -FirstMatchFightRead.WindBack * w; lean = -FirstMatchFightRead.LeanWind * w;
                }
            }
            p.dx = t.vx * go * calm; p.dz = t.vz * go * calm;
            p.tilt = upright ? 0f : -t.vx * lean * calm; // positive is counterclockwise: the head goes left
            var from = FirstMatchFightRead.RecoilFrom(t.hitAt, t.strikeAt);
            var back = FirstMatchFightRead.Recoil(FrozenAge(now - from, from, 1));
            if (back <= 0f) return;
            p.dx += t.kx * back * calm; p.dz += t.kz * back * calm;
            if (!upright) p.tilt -= t.kx * FirstMatchFightRead.LeanStruck * back / FirstMatchFightRead.RecoilCells * calm;
        }

        // AI-476: the way from one drawn body to another (the rules' cells when they are drawn on one spot).
        void Aim(Track from, Track to, out float x, out float z, out float length)
        {
            var d = World(to, 0) - World(from, 0); x = d.x; z = d.z; length = Mathf.Sqrt(x * x + z * z);
            if (length < .2f) { x = to.x - from.x; z = to.y - from.y; var cells = Mathf.Sqrt(x * x + z * z); if (cells < .001f) { x = 1f; z = 0f; } else { x /= cells; z /= cells; } return; }
            x /= length; z /= length;
        }

        // AI-444: struck or was struck within the last two seconds. A cooldown is under a second, so a fight never flickers.
        public const int CombatHoldTicks = 40;
        public bool Crowded { get; private set; } // AI-455: many units fight: smaller impacts, fewer numbers
        public bool InCombat(int id) => tracks.TryGetValue(id, out var t) && lastTick - t.combatTick <= CombatHoldTicks;

        // ---- observation (once per sim tick) ----
        public void Observe(MatchState s, float now)
        {
            if (s == null) return;
            vis = s.humanVisibility; visState = s;
            var gap = ViewFed ? ViewTickGap : 1;
            if (ViewFed && ReferenceEquals(s, last) && s.tick <= lastTick && lastTick - s.tick <= gap) return; // AI-424: wait for the ticks already shown
            if (last == null || !ReferenceEquals(s, last) || s.tick <= lastTick || s.tick - lastTick > gap) { Rebaseline(s); return; }
            stepped = s.tick - lastTick; lastTick = s.tick; gen++; observedAt = now;
            victims.Clear(); strikers.Clear(); gone.Clear();
            Scan(s.units, false); Scan(s.buildings, true);
            foreach (var kv in tracks) if (kv.Value.seen != gen) gone.Add(kv.Value);
            for (var i = 0; i < gone.Count; i++) { var g = gone[i]; g.gone = true; g.claimed = false; g.dhp = g.hp; victims.Add(g); }
            Land(now);
            var missiles = s.missiles?.list;
            if (missiles != null)
                foreach (var m in missiles)
                    if (m != null && FirstMatchRaces.IsHeadquarters(m.kind) &&
                        !flights.Exists(f => f.attacker == m.attacker && f.arrives == m.arrives) &&
                        tracks.TryGetValue(m.attacker, out var hall))
                        strikers.Add(hall);
            for (var i = 0; i < strikers.Count; i++) Resolve(strikers[i], now);
            SpawnArcs();
            for (var i = 0; i < strikers.Count; i++) strikers[i].combatTick = lastTick; // AI-444
            for (var i = 0; i < victims.Count; i++) victims[i].combatTick = lastTick;
            var busy = 0; foreach (var kv in tracks) if (!kv.Value.building && lastTick - kv.Value.combatTick <= CombatHoldTicks && Visible(kv.Value)) busy++;
            Crowded = busy >= FirstMatchFightRead.CrowdAt; // AI-455
            ObserveAbilities(s, now); // AI-045
            Snapshot(s);
            ExpireObservedEvents(castSeen);
            ExpireObservedEvents(launched);
            ExpireObservedEvents(landed);
            for (var i = 0; i < gone.Count; i++)
            {
                var g = gone[i];
                if (!g.building && !g.claimed && Visible(g)) SpawnDeath(g, now, ContactSeconds, 0, 1);
                if (g.building && !g.claimed && g.entity != null && g.entity.hp <= 0) Emit(SoundCue.Collapse, g); // AI-054
                ReleaseFire(g); tracks.Remove(g.id); buildingTracks.Remove(g); g.entity = null; free.Push(g);
            }
        }

        void Rebaseline(MatchState s)
        {
            Clear();
            gen++; last = s; lastTick = s.tick;
            foreach (var u in s.units) Add(u, IsStructure(u.kind)); // AI-129: HQs live in the unit list; they were baselined as units, so they never burned
            foreach (var b in s.buildings) Add(b, true);
            ExpireObservedEvents(castSeen, lastTick);
            ObserveAbilities(s, LastClock); // AI-045: a loaded match shows its open windows at once
            Snapshot(s);
        }

        // AI-091p: remember the arrows in flight; an entry gone from the list next tick has landed (or was wasted).
        void Snapshot(MatchState s)
        {
            flights.Clear();
            var list = s.missiles?.list; if (list == null) return;
            var painted = FirstMatchFxArt.On;
            for (var i = 0; i < list.Count; i++) { var m = list[i]; if (m != null) flights.Add(new Flight { attacker = m.attacker, target = m.target, arrives = m.arrives, siege = m.kind != null && FirstMatchRaces.RoleOf(m.kind) == Role.Siege, fx = painted ? Shot(s, m.attacker, m.kind) : FxId.arrow }); }
        }

        // AI-400f: the painted projectile of a shooter; Aelindra's arrows are bolts while Moonshot is open.
        static FxId Shot(MatchState s, int attacker, string kind) =>
            kind == FirstMatchRaces.AelindraMoonwhisper && FirstMatchAbilities.ActiveById(s, attacker, kind) != null ? FxId.bolt_elf : FirstMatchFxArt.Projectile(kind);

        // AI-091p: an arrow due this tick whose target lost HP (or died) hits now: flash, spark and push, and the death if it killed.
        // A wasted arrow (target already gone or untouched) shows nothing. Held captures (FxTick) pre-spawn the hit at launch instead.
        void Land(float now)
        {
            if (FxTick > 0) return;
            for (var i = 0; i < flights.Count; i++)
            {
                var f = flights[i];
                // AI-129d L-2: the landing is tied to the missile entry, not to 'the target lost HP' (a melee hit the same tick made a wasted arrow look like a hit).
                // Step lands arrows before any unit acts and drops a dead target from the lists the same tick, so a target still tracked at the
                // last Observe was alive when the arrow was due and the arrow landed; a wasted arrow's target is no longer tracked.
                if (f.arrives > lastTick || !tracks.TryGetValue(f.target, out var t) || t.landTick == lastTick || (t.gone ? t.hp : t.hp + t.dhp) <= 0 || (ViewFed && Again(landed, f.attacker, f.arrives))) continue;
                t.landTick = lastTick; t.hitAt = now;
                if (Visible(t)) SpawnHit(t, now, FirstMatchFxArt.On ? FirstMatchFxArt.Impact(f.fx) : FxId.hit_arrow);
                if (f.siege && FirstMatchFxArt.On && Visible(t)) SpawnDustRing(t, now);
                Emit(f.siege ? SoundCue.Siege : SoundCue.ArrowHit, t); // AI-054
                if (t.gone && !t.claimed) { t.claimed = true; SpawnDeath(t, now, 0, t.hdx, 1); }
            }
        }

        void Add(MatchUnit e, bool building)
        {
            var t = free.Count > 0 ? free.Pop() : new Track();
            t.id = e.id; t.team = e.team; t.hp = e.hp; t.cooldown = e.cooldown; t.x = e.x; t.y = e.y; t.seen = gen; t.dhp = 0; t.gain = 0; t.dmg = 0;
            t.kind = e.kind; t.building = building; t.gone = false; t.claimed = false; t.entity = e;
            t.vx = t.vz = t.kx = t.kz = 0f; t.reach = 0f; t.foe = 0; t.wound = false; t.walking = false; t.nextAt = -99f;
            t.strikeAt = -99; t.hitAt = -99; t.nextPuff = 0; t.bigAt = -99; t.landTick = -1; t.combatTick = -1000;
            t.painted = building && FirstMatchFxArt.On && last != null && FirstMatchAtlasArt.HasBuilding(e.kind, FirstMatchRaces.RaceOf(last, e.team));
            t.raising = building && e.order == "Building";
            tracks[e.id] = t;
            if (building) { buildingTracks.Add(t); Damage(t, e); }
        }

        void Scan(List<MatchUnit> list, bool building)
        {
            for (var i = 0; i < list.Count; i++)
            {
                var e = list[i]; building = IsStructure(e.kind); // HQs live in the unit list
                if (!tracks.TryGetValue(e.id, out var t))
                {
                    Add(e, building); // AI-054: something of the player's appeared: a foundation was placed, or a unit walked out of its producer
                    if (e.team == 0 && e.hp > 0 && (!building || e.order == "Building")) Emit(building ? SoundCue.Place : SoundCue.Trained, tracks[e.id]);
                    continue;
                }
                t.seen = gen; t.entity = e; t.kind = e.kind; t.team = e.team; t.x = e.x; t.y = e.y; t.building = building;
                t.gain = e.hp > t.hp ? e.hp - t.hp : 0; // AI-045: what Mend healed
                t.dhp = e.hp < t.hp ? t.hp - e.hp : 0; t.gone = false; t.claimed = false;
                if (t.raising && e.order != "Building" && e.hp > 0) { t.raising = false; if (e.team == 0) Emit(SoundCue.Built, t); }
                bool struck = e.retaliationTarget > 0 || (FirstMatchCombat.BaseRange(e.kind) > 0 && !FirstMatchRaces.IsWorker(e.kind) && e.cooldown > t.cooldown && e.cooldown > FirstMatchCombat.CooldownTicks(e.kind) - stepped); // AI-424: stepped is 1 offline
                if ((!building || (FirstMatchRaces.RoleOf(e.kind) == Role.Tower && e.order == "Ready")) && e.hp > 0 && struck) strikers.Add(t); // AI-371: a tower's shot is its missile; it shows like a ranged unit's
                t.cooldown = e.cooldown; t.hp = e.hp; t.walking = e.walking;
                if (e.cooldown > 0) t.nextAt = observedAt + e.cooldown * TickSeconds; // AI-476: when it can strike again
                if (building) Damage(t, e);
                if (t.dhp > 0) victims.Add(t);
            }
        }

        static bool IsStructure(string kind) => FirstMatchRaces.Of(kind).IsStructure; // AI-095b: Hunting Grounds, Smithy and Tower included

        // AI-400f: a painted building shows its damage in its shape (d1 below 70 percent, d2 below 35), so it burns only when badly damaged.
        public const float PaintedBurn = .35f, PaintedBlaze = .2f;
        public static int PaintedFlames(int dmg) => dmg; // 1 small flame when badly damaged, 2 when nearly lost

        void Damage(Track t, MatchUnit e)
        {
            if (e.order == "Building") { t.dmg = 0; return; }
            if (t.painted) { var p = e.hp / (float)Mathf.Max(1, FirstMatchProgression.MaxHp(last, e)); t.dmg = p <= PaintedBlaze ? 2 : p <= PaintedBurn ? 1 : 0; return; }
            var f = e.hp / (float)MaxHp(e);
            t.dmg = f <= .25f ? 2 : f <= .5f ? 1 : 0;
        }

        public static int MaxHp(MatchUnit e)
        {
            var k = e.kind;
            if (k.Contains("Farm")) return FirstMatchTroops.BuildMaxHp("Farm");
            if (k.Contains("Barracks")) return FirstMatchTroops.BuildMaxHp("Barracks");
            if (k.Contains("Range")) return FirstMatchTroops.BuildMaxHp(FirstMatchTroops.Range);
            if (k == "Peasant" || k == "Peon") return 55;
            return FirstMatchRaces.SpawnHp(k); // AI-148: Hunting Grounds, Blacksmith, towers and the rest use their table HP, not 96
        }

        bool Visible(Track t) => t.team == 0 || vis == null || FirstMatchSimulation.TeamSees(visState, 0, t.entity);

        void Resolve(Track st, float now)
        {
            if (!st.building) StrikesObserved++; // AI-371: a tower shot is not a sim strike callback
            if (FxTick > 0) { if (float.IsNaN(holdStrikeAt)) holdStrikeAt = now; else if (now != holdStrikeAt) return; } // AI-129b: only the first strike generation shows
            if (FirstMatchTroops.IsRanged(st.kind) || st.building) { Launch(st, now); return; }
            Track best = null; long bestD2 = 0;
            if (st.entity.retaliationTarget > 0) tracks.TryGetValue(st.entity.retaliationTarget, out best);
            else for (var i = 0; i < victims.Count; i++)
            {
                var v = victims[i];
                if (v.team == st.team || !FirstMatchCombat.InReach(st.kind, st.x, st.y, v.kind, v.x, v.y)) continue;
                long d2 = FirstMatchCombat.Dist2(st.x, st.y, v.x, v.y); int c = best == null ? -1 : FirstMatchCombat.CompareSeparation(d2, v.kind, bestD2, best.kind); // AI-219: integer ranking
                if (c < 0 || (c == 0 && v.id < best.id)) { best = v; bestD2 = d2; }
            }
            if (best == null || (!Visible(st) && !Visible(best))) return;
            float dx = best.x - st.x, dz = best.y - st.y, len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < .001f) { dx = 0; dz = 1; len = 1; }
            dx /= len; dz /= len;
            var ranged = FirstMatchTroops.IsRanged(st.kind);
            var delay = ranged ? ArrowTicks((best.x - st.x) * (best.x - st.x) + (best.y - st.y) * (best.y - st.y)) * TickSeconds : ContactSeconds;
            Aim(st, best, out st.vx, out st.vz, out var apart);
            st.wound = st.foe == best.id && now - st.strikeAt < 3f; st.foe = best.id; // AI-476: only a second blow at the same foe was drawn back for
            st.reach = Mathf.Min(FirstMatchFightRead.Reach, Mathf.Max(.35f, apart * .46f));
            st.strikeAt = now; st.sdx = dx; st.sdz = dz;
            best.hitAt = now + delay; best.hdx = dx; best.hdz = dz; best.kx = st.vx; best.kz = st.vz;
            if (!ranged) Emit(SoundCue.Sword, Visible(best) ? best : st); // AI-054
            if (ranged) SpawnArrow(st, best, now, delay);
            if (UsesMeleeSwing(st.kind) && !ReducedMotion && Visible(st) && !FirstMatchAtlasArt.Has(st.kind)) // AI-311: the atlas clip swings the sword itself
            {
                var swing = Begin(items, ref cursor, MeleeSwing, now, StrikeSeconds, st.kind == Footman ? sword : axe, 22);
                swing.flag = st.id;
                swing.p1 = new Vector3(dx, 0, dz);
            }
            else if (!ranged && !ReducedMotion && Visible(st)) blows.Add(new Blow { from = st, to = best, t0 = now + delay }); // AI-499: the painted blow gets an arc (AI-513: chosen after all blows of the tick)
            if (!FirstMatchFxArt.On || Visible(best)) SpawnHit(best, now + delay, FxId.hit_spark); // AI-400f: no painted burst on a hidden victim
            if (best.gone && !best.claimed) { best.claimed = true; SpawnDeath(best, now, delay, dx, 1); }
        }

        // AI-091p: the striker's arrow is its entry in s.missiles (one per shooter: cooldown 17 > flight 7). It flies for
        // arrives - tick ticks; the target's predicted hit time drives Pose, and Land plays the flash and spark on arrival.
        void Launch(Track st, float now)
        {
            var list = last?.missiles?.list; MatchMissile m = null;
            if (list != null) for (var i = 0; i < list.Count; i++) if (list[i] != null && list[i].attacker == st.id && list[i].arrives > lastTick) m = list[i];
            if (m == null || !tracks.TryGetValue(m.target, out var best) || (!Visible(st) && !Visible(best)) || (ViewFed && Again(launched, st.id, m.arrives))) return;
            float dx = best.x - st.x, dz = best.y - st.y, len = Mathf.Sqrt(dx * dx + dz * dz);
            if (len < .001f) { dx = 0; dz = 1; len = 1; }
            dx /= len; dz /= len;
            var delay = (m.arrives - lastTick) * TickSeconds;
            st.strikeAt = now; st.sdx = dx; st.sdz = dz;
            Aim(st, best, out st.vx, out st.vz, out _); best.kx = st.vx; best.kz = st.vz; // AI-476
            if (best.landTick != lastTick) best.hitAt = now + delay; // AI-129d L-1: an arrow that just landed on this target keeps its body flash and push
            best.hdx = dx; best.hdz = dz;
            if (ShowProjectile(Visible(st), Visible(best), ViewFed)) SpawnArrow(st, best, now, delay);
            Emit(FirstMatchRaces.RoleOf(st.kind) == Role.Siege ? SoundCue.Siege : SoundCue.ArrowShot, st); // AI-054
            if (FxTick > 0) SpawnHit(best, now + delay, FirstMatchFxArt.On ? FirstMatchFxArt.Impact(Shot(last, st.id, st.kind)) : FxId.hit_arrow); // AI-129b held capture: the first generation's hit is spawned up front, as before
        }

        public static bool ShowProjectile(bool shooterVisible, bool targetVisible, bool viewFed) => shooterVisible && (!viewFed || targetVisible);

        // ---- AI-148 attack-target marker: red corner brackets flat on the ground at the target's footprint. Pulses for
        // PulseSeconds after the order is received, then stays as a faint ring while the selection keeps attacking it.
        // Presentation only: the Runtime names the target id (SetAttackTarget) and clears it; 8 pooled quads, no per-frame allocation.
        public const float PulseSeconds = 1f, MarkerFaint = .3f;
        readonly Item[] brackets = new Item[8];
        int markId; float markAt;
        public int MarkedTarget => markId;
        public void SetAttackTarget(int id, float now, bool restart = false) { if (id == markId && !restart) return; markId = id; markAt = now; }
        public void ClearAttackTarget() { markId = 0; }

        // Half-width of the footprint ring in cells: units about .6, buildings 1.2, a Hall 1.8.
        public static float MarkerHalf(MatchUnit t) => t == null ? .6f : FirstMatchSimulation.IsHeadquarters(t) ? 1.8f : FirstMatchRaces.Of(t.kind).IsBuilding ? 1.2f : .6f;
        // 1 = full strength at the order, pulsing for PulseSeconds, then the faint persistent level.
        public static float MarkerAlpha(float age) => age < 0f ? 0f : FirstMatchComfort.Calm ? (age < PulseSeconds ? .9f : MarkerFaint) : age < PulseSeconds ? .6f + .4f * Mathf.Sin(age * 18f) : MarkerFaint;

        void UpdateMarker(float now)
        {
            Track t = null;
            var show = markId > 0 && tracks.TryGetValue(markId, out t) && !t.gone && Visible(t);
            if (brackets[0] == null)
            {
                if (!show) return;
                for (var i = 0; i < brackets.Length; i++) { brackets[i] = Create(); brackets[i].sr.sprite = pixel; brackets[i].sr.sortingOrder = 3; }
            }
            if (!show) { for (var i = 0; i < brackets.Length; i++) brackets[i].sr.enabled = false; return; }
            var age = now - markAt; var half = MarkerHalf(t.entity) * (age < PulseSeconds && !FirstMatchComfort.Calm ? 1f + .12f * (1f - age / PulseSeconds) : 1f);
            var len = half * .45f; const float th = .09f;
            var p = World(t, 0); p.y = .06f;
            var a = MarkerAlpha(age); var col = new Color(.9f, .16f, .1f, a);
            var flat = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 4; i++)
            {
                float cx = (i & 1) == 0 ? -1 : 1, cz = (i & 2) == 0 ? -1 : 1;
                var h = brackets[i * 2]; var v = brackets[i * 2 + 1];
                h.sr.enabled = v.sr.enabled = true; h.sr.color = v.sr.color = col; h.tr.rotation = v.tr.rotation = flat;
                h.tr.position = p + new Vector3(cx * (half - len * .5f), 0, cz * half); h.tr.localScale = new Vector3(len, th, 1);
                v.tr.position = p + new Vector3(cx * half, 0, cz * (half - len * .5f)); v.tr.localScale = new Vector3(th, len, 1);
            }
        }

        // ---- per-frame ----
        public void Update(float now)
        {
            LastClock = now;
            UpdateMarker(now);
            var rot = cam != null ? cam.transform.rotation : Quaternion.identity;
            UpdateMarks(now, rot); // AI-045
            for (var i = 0; i < items.Length; i++) UpdateItem(items[i], now, rot);
            for (var i = 0; i < corpses.Length; i++) UpdateItem(corpses[i], now, rot);
            for (var i = 0; i < arcs.Length; i++) UpdateItem(arcs[i], now, rot); // AI-499
            for (var i = 0; i < fallen.Length; i++) UpdateItem(fallen[i], now, rot);
            for (var i = 0; i < buildingTracks.Count; i++) UpdateFire(buildingTracks[i], now, rot);
            if (ReducedMotion) return;
            for (var i = 0; i < buildingTracks.Count; i++)
            {
                var t = buildingTracks[i];
                if (t.dmg == 0 || (t.painted && FirstMatchFxArt.On) || now < t.nextPuff || !Visible(t) || ShapeDamage(t)) continue;
                t.nextPuff = now + (t.dmg == 2 ? .15f : .3f);
                seed++;
                SpawnPuff(new Vector3(t.x + ((seed * 7) % 5 - 2) * .12f, 1.3f, t.y + ((seed * 3) % 5 - 2) * .06f), now, t.dmg == 2 ? .6f : .45f);
            }
        }

        // ---- AI-129 building fire: flames stay on while the building is under half HP and visible; no allocation ----
        void ReleaseFire(Track t)
        {
            for (var i = 0; i < t.flame.Length; i++)
            {
                if (t.flame[i] != null) { t.flame[i].active = false; t.flame[i].sr.enabled = false; t.flame[i] = null; }
                if (t.smoke[i] != null) { t.smoke[i].active = false; t.smoke[i].sr.enabled = false; t.smoke[i] = null; }
            }
        }

        Item TakeFire(Item[] pool)
        {
            for (var i = 0; i < pool.Length; i++) if (!pool[i].active) { pool[i].active = true; return pool[i]; }
            return null;
        }

        // AI-400d: a painted harbour carries its damage in the drawing (holes, snapped crane), with no flames or fire puffs on top.
        static bool IsPort(Track t) => FirstMatchRaces.RoleOf(t.kind) == Role.Port;
        static bool ShapeDamage(Track t) => IsPort(t) && FirstMatchAtlasArt.BuildingExtent(t.id, t.kind, out _, out _, out _);

        // (dx in half-widths, dy in half-heights above the sprite centre): roof, door side, roof peak.
        static readonly float[] FlameX = { -.30f, .38f, .05f }, FlameY = { .50f, -.10f, .72f };

        void UpdateFire(Track t, float now, Quaternion camRot)
        {
            var painted = t.painted && FirstMatchFxArt.On;
            var want = !Visible(t) || ShapeDamage(t) ? 0 : painted ? PaintedFlames(t.dmg) : FlameCount(t.dmg);
            for (var i = 0; i < t.flame.Length; i++)
            {
                if (i >= want) { if (t.flame[i] != null) { t.flame[i].active = false; t.flame[i].sr.enabled = false; t.flame[i] = null; t.smoke[i].active = false; t.smoke[i].sr.enabled = false; t.smoke[i] = null; } continue; }
                if (t.flame[i] == null) { t.flame[i] = TakeFire(flames); t.smoke[i] = TakeFire(smokes); if (t.flame[i] == null) { if (t.smoke[i] != null) { t.smoke[i].active = false; t.smoke[i] = null; } continue; } }
                if (t.smoke[i] == null) continue;
                float hw = 1.9f, hh = 1.6f, s = t.kind.Contains("Hall") ? 1.8f : 1.55f;
                var sp = spriteFor != null && t.entity != null ? spriteFor(t.entity) : null;
                if (sp != null) { hw = sp.bounds.extents.x * s; hh = sp.bounds.extents.y * s; }
                var up = camRot * Vector3.up; var right = camRot * Vector3.right;
                var cy = 1.35f * up.y; // the art centre's screen height above the building's ground point
                if (FirstMatchAtlasArt.BuildingExtent(t.id, t.kind, out var bw, out var bh, out var bc)) { hw = bw; hh = bh; cy = bc; } // AI-309b: a baked building has its own size and pivot
                var phase = i * 2.1f;
                var bob = FlameBob(now, phase) * FlameTexel;
                var at = World(t, 0) + right * (FlameX[i] * hw) + up * (cy + FlameY[i] * hh + bob);
                var f = t.flame[i]; f.sr.enabled = true; f.tr.position = at; f.tr.rotation = camRot;
                var big = t.kind.Contains("Hall") ? 1.25f : 1f;
                if (painted)
                {
                    var size = FirstMatchFxArt.Scale * big;
                    f.sr.sprite = FirstMatchFxArt.Frame(FxId.fire_small, ReducedMotion ? 0f : now + i * .23f); f.tr.localScale = Vector3.one * size;
                    var rise = ReducedMotion ? .4f : Mathf.Repeat(now * .8f + i * .37f, 1f);
                    var puff = t.smoke[i]; puff.sr.enabled = true;
                    puff.sr.sprite = FirstMatchFxArt.Frame(FxId.smoke, ReducedMotion ? 0f : now + i * .31f);
                    puff.tr.position = at + up * (.45f * size + .6f * rise) + right * (.08f * Mathf.Sin(rise * 6f + phase)); puff.tr.rotation = camRot;
                    puff.tr.localScale = Vector3.one * size * (1.1f + .8f * rise);
                    puff.sr.color = new Color(1f, 1f, 1f, 1f - rise * rise);
                    continue;
                }
                f.sr.sprite = flameArt; t.smoke[i].sr.sprite = blob;
                f.tr.localScale = new Vector3(big, big * (ReducedMotion ? 1f : 1f + .06f * Mathf.Sin(now * 29f + phase)), 1);
                var k = ReducedMotion ? .4f : Mathf.Repeat(now * 1.1f + i * .37f, 1f);
                var m = t.smoke[i]; m.sr.enabled = true;
                m.tr.position = at + up * (FlameH * FlameTexel * big + .1f + .55f * k) + right * (.08f * Mathf.Sin(k * 6f + phase)); m.tr.rotation = camRot;
                m.tr.localScale = Vector3.one * (.26f + .16f * k);
                m.sr.color = new Color(.2f, .18f, .18f, .75f * (1f - k));
            }
        }

        void UpdateItem(Item it, float now, Quaternion camRot)
        {
            if (it == null || !it.active) return;
            var age = now - it.t0;
            if (FxTick > 0 && it.kind != Puff && it.kind != Ash && it.kind != CorpseBlob && it.kind != CorpseBar && age > 0) age = FrozenAge(age, it.t0, it.kind == Flash || it.kind == Spark || it.kind == Impact ? 1 : 0);
            if (age < 0) { it.sr.enabled = false; return; }
            if (age >= it.dur) { it.active = false; it.sr.enabled = false; return; }
            var k = age / it.dur; var tr = it.tr; var sr = it.sr; sr.enabled = true;
            if (FirstMatchComfort.Calm && (it.kind == Flash || it.kind == Spark || it.kind == Impact)) { sr.enabled = false; return; } // AI-473: no hit flashes
            switch (it.kind)
            {
                case Arrow:
                    tr.position = Vector3.Lerp(it.p0, it.p1, k) + new Vector3(0, Mathf.Sin(k * Mathf.PI) * it.a, 0);
                    tr.rotation = camRot * Quaternion.Euler(0, 0, it.flag == 1 ? it.rot + k * 540f : it.rot); // AI-185c: the boulder tumbles
                    if (it.flag == Painted)
                    {
                        if (cam != null) tr.rotation = camRot * Quaternion.Euler(0, 0, Heading(it, k)); // AI-442: the head leads and the trail follows, arcs included
                        sr.sprite = FirstMatchFxArt.Frame((FxId)it.v, age);
                        sr.enabled = Seen(tr.position); // AI-400f: a painted projectile is drawn only over cells the player sees now
                    }
                    break;
                case Impact:
                case Anim:
                    sr.sprite = FirstMatchFxArt.Frame((FxId)it.v, age); tr.position = it.p0; tr.rotation = camRot * Quaternion.Euler(0, 0, it.rot); tr.localScale = Vector3.one * it.a;
                    if (it.kind == Anim && it.flag > 0) // AI-045: a heal, raise or chill follows its unit and fades out
                    {
                        if (tracks.TryGetValue(it.flag, out var on)) tr.position = it.p0 = World(on, 0) + camRot * Vector3.up * PaintedHitUp;
                        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) * 3f));
                    }
                    break;
                case Ring:
                    if (tracks.TryGetValue(it.flag, out var centre)) it.p0 = World(centre, 0);
                    tr.position = new Vector3(it.p0.x, .08f, it.p0.z); tr.rotation = Quaternion.Euler(90f, 0f, 0f); tr.localScale = Vector3.one * it.a * Mathf.Lerp(.55f, 1f, Mathf.Clamp01(k * 4f));
                    sr.color = new Color(it.color.r, it.color.g, it.color.b, Mathf.Clamp01((1f - k) * 2f));
                    break;
                case CastMark:
                    UpdateCast(it, age, k, camRot);
                    break;
                case MeleeSwing:
                    UpdateMeleeSwing(it, age, camRot);
                    break;
                case Flash:
                    tr.position = it.p0; tr.rotation = camRot; tr.localScale = Vector3.one * it.a * (FlashStartScale + .2f * k);
                    sr.color = new Color(1, 1, 1, 1 - .5f * k); // white core, orange glow baked into the sprite
                    break;
                case Spark:
                    tr.position = it.p0 + it.p1 * (.9f + .6f * k) + new Vector3(0, .3f * k - .7f * k * k, 0); tr.rotation = camRot; tr.localScale = Vector3.one * SparkSizeU(age, it.flag == 0);
                    sr.color = new Color(it.color.r, it.color.g, it.color.b, 1 - k);
                    break;
                case LobShadow: // AI-444: the ground under the arc
                    tr.position = Vector3.Lerp(it.p0, it.p1, k); tr.position = new Vector3(tr.position.x, .2f, tr.position.z); tr.rotation = Quaternion.Euler(90f, 0f, 0f);
                    var wide = ShadowWidth * (1f - .3f * Mathf.Sin(k * Mathf.PI));
                    tr.localScale = new Vector3(wide, wide * .6f, 1f); sr.color = new Color(.04f, .03f, .02f, .75f); sr.enabled = Seen(tr.position);
                    break;
                case DustRing:
                    var late = !ReducedMotion && age >= DustStep;
                    var span = ReducedMotion ? DustBig : late ? DustBig : DustSmall;
                    tr.position = it.p0; tr.rotation = Quaternion.Euler(90f, 0f, 0f); tr.localScale = new Vector3(span, span * .7f, 1f);
                    sr.color = new Color(.93f, .84f, .64f, late ? .7f * (1f - k) + .2f : .95f); sr.enabled = Seen(tr.position);
                    break;
                case Puff:
                    tr.position = it.p0 + new Vector3(0, .5f * k, 0); tr.rotation = camRot; tr.localScale = Vector3.one * it.a * (1f - .5f * k);
                    sr.color = new Color(1f, .8f - .45f * k, .2f, .85f * (1 - k)); // fire, as Phaser paintFire under 50% HP
                    break;
                case Ghost:
                    var f = age - it.a; var c = it.c; var bld = it.flag == 1;
                    if (it.flag == 2) // AI-302b: the baked death clip plays, holds its last frame and fades like the default ghost
                    {
                        FirstMatchAtlasArt.PaintDeath(sr, (int)it.p1.y, (int)it.rot, (int)it.p1.x, Mathf.Max(0, f));
                        var thrown = ReducedMotion ? 0f : Mathf.Clamp01(f / FirstMatchFightRead.FallThrow); // AI-476: thrown off the blow
                        var slid = 1f - (1f - thrown) * (1f - thrown);
                        tr.position = it.p0 + new Vector3(it.kx, 0f, it.kz) * (FirstMatchFightRead.FallSlide * slid) + camRot * Vector3.up * (FirstMatchFightRead.FallHop * it.b * Mathf.Sin(thrown * Mathf.PI));
                        sr.sortingOrder = it.b > 0f && !ReducedMotion && f < FirstMatchFightRead.FallThrow * 1.5f ? 9 : FirstMatchAtlasArt.BehindOrder;
                        tr.rotation = camRot * Quaternion.Euler(0f, 0f, ReducedMotion ? 0f : FallTilt(f, it.p1.z)); tr.localScale = new Vector3(c, c, 1); // AI-499: it falls over
                        sr.enabled = !it.foe || Seen(tr.position);
                        sr.color = new Color(1, 1, 1, f <= 0 ? 1 : Mathf.Clamp01(1 - f / GhostSeconds));
                        if (it.v == 1) // AI-455: full strength, greyed once down, then gone
                        {
                            var shade = Mathf.Lerp(1f, FirstMatchFightRead.GhostShade, Mathf.Clamp01(f / .5f));
                            sr.color = new Color(shade, shade, shade, FirstMatchFightRead.GhostAlpha(Mathf.Max(0, f)));
                        }
                        sr.color = FirstMatchAtlasArt.BodyColour((int)it.p1.x, sr.color); // AI-473
                        break;
                    }
                    if (it.flag == 3) // AI-309b: a baked building holds its last damage state, then the rubble, and fades (no collapse squash)
                    {
                        FirstMatchAtlasArt.PaintBuildingGhost(sr, (int)it.p1.y, (int)it.p1.x, f > 0);
                        tr.position = it.p0; tr.rotation = camRot; tr.localScale = new Vector3(c, c, 1);
                        sr.color = new Color(1, 1, 1, f <= 0 ? 1 : Mathf.Clamp01(1 - f / GhostSeconds)); break;
                    }
                    var fall = f <= 0 ? 0 : Mathf.Clamp01(f / FallSeconds);
                    var alpha = f <= 0 ? 1 : Mathf.Clamp01(1 - f / GhostSeconds); // Phaser: fade linear over 950 ms
                    var pos = it.p0; float rz = 0, sy = 1;
                    if (!ReducedMotion)
                    {
                        if (bld) { sy = 1 - .75f * fall; pos.y -= .5f * c * .75f * fall; pos.x += Mathf.Sin(Mathf.Max(0, f) * 60f) * .05f * (1 - fall); }
                        else { rz = it.b * 80.2f * fall; /* 1.4 rad */ pos.y -= .35f * fall; }
                    }
                    tr.position = pos; tr.rotation = camRot * Quaternion.Euler(0, 0, rz); tr.localScale = new Vector3(c, c * sy, 1);
                    var g = 1 - .3f * fall; sr.color = new Color(g, g * .95f, g * .93f, alpha);
                    break;
                case SwingArc:
                    UpdateArc(it, age, k, camRot);
                    break;
                case FallMark:
                    UpdateFallMark(it, age);
                    break;
                case Ash:
                    sr.color = new Color(.21f, .15f, .13f, .62f * (1 - k));
                    break;
                case CorpseBlob:
                case CorpseBar:
                    var fade = Mathf.Min(1f, Mathf.Min(age / .3f, (it.dur - age) / 3f));
                    sr.color = new Color(it.color.r, it.color.g, it.color.b, it.color.a * fade);
                    break;
            }
        }

        void UpdateMeleeSwing(Item it, float age, Quaternion camRot)
        {
            if (ReducedMotion || !tracks.TryGetValue(it.flag, out var wielder) || !Visible(wielder))
            {
                it.active = false;
                it.sr.enabled = false;
                return;
            }

            var direction = Quaternion.Inverse(camRot) * it.p1;
            var side = direction.x < 0f ? -1f : 1f;
            var targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var angle = targetAngle + side * MeleeSwingAngleOffset(age);
            it.tr.position = World(wielder, .8f) + camRot * new Vector3(side * .24f, .10f, 0);
            it.tr.rotation = camRot * Quaternion.Euler(0, 0, angle);
            it.sr.flipY = side < 0f;
            it.sr.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(FollowThroughSeconds, StrikeSeconds, age));
        }

        // ---- spawns (all from pools) ----
        Item Take(Item[] arr, ref int cur)
        {
            for (var i = 0; i < arr.Length; i++)
            {
                var k = (cur + i) % arr.Length;
                var it = arr[k];
                if (it == null) { it = arr[k] = Create(); cur = k + 1; return it; }
                if (!it.active) { cur = k + 1; return it; }
            }
            var o = arr[cur % arr.Length]; cur++; return o;
        }

        Item Create()
        {
            var it = new Item { go = new GameObject("combat fx") };
            it.go.transform.SetParent(root.transform, false);
            it.tr = it.go.transform; it.sr = it.go.AddComponent<SpriteRenderer>(); it.sr.enabled = false; it.mat0 = it.sr.sharedMaterial;
            return it;
        }

        Item Begin(Item[] arr, ref int cur, int kind, float t0, float dur, Sprite sprite, int order)
        {
            var it = Take(arr, ref cur);
            it.active = true; it.kind = kind; it.t0 = t0; it.dur = dur; it.flag = 0; it.v = 0; it.a = it.b = it.c = it.rot = 0; it.foe = false;
            it.sr.sprite = sprite; it.sr.sortingOrder = order; it.sr.enabled = false; it.sr.color = Color.white; it.sr.flipY = false; it.sr.flipX = false; it.sr.sharedMaterial = it.mat0; // AI-302b: pooled items may have carried a seat material
            it.tr.localScale = Vector3.one; it.color = Color.white;
            return it;
        }

        Vector3 World(Track t, float height)
        {
            Vector2 p;
            if (lookup == null || !lookup(t.id, out p)) p = new Vector2(t.x, t.y);
            return new Vector3(p.x, .18f + height, p.y);
        }

        // AI-400f: fog of the local seat at a drawn position.
        bool Seen(Vector3 at) => vis == null || vis.Length == 0 || FirstMatchTerrain.Fog(visState, Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z)) == 2;

        // A one-shot painted animation at a fixed point.
        Item Paint(int kind, FxId id, float t0, float dur, Vector3 at, float scale, int order)
        {
            var it = Begin(items, ref cursor, kind, t0, dur, FirstMatchFxArt.Still(id), order);
            it.v = (int)id; it.p0 = at; it.a = scale;
            return it;
        }

        void SpawnPaintedShot(Track st, Track v, float now, float delay)
        {
            var id = Shot(last, st.id, st.kind);
            var it = Begin(items, ref cursor, Arrow, now, delay, FirstMatchFxArt.Still(id), 22);
            it.v = (int)id; it.flag = Painted;
            if (FirstMatchFxArt.HasSeat(id)) { var seat = FirstMatchFxArt.SeatMaterial(st.team); if (seat != null) it.sr.sharedMaterial = seat; }
            it.p0 = World(st, st.building ? PaintedTowerTop : 1.0f); it.p1 = World(v, v.building ? 1.0f : .8f);
            var d = it.p1 - it.p0; d.y = 0; var length = d.magnitude;
            var lob = id == FxId.rock || id == FxId.skull_shot;
            var flat = id == FxId.shot || id == FxId.cannonball || (id >= FxId.bolt_human && id <= FxId.bolt_undead);
            if (lob) { var shade = Begin(items, ref cursor, LobShadow, now, delay, blob, FirstMatchAtlasArt.ShadowOrder); shade.p0 = it.p0; shade.p1 = it.p1; }
            it.a = lob ? Mathf.Min(3.2f, .8f + .22f * length) : Mathf.Min(1.4f, .25f + .1f * length) * (flat ? .4f : 1f);
            if (cam != null) it.rot = Heading(it, 0f);
            it.tr.localScale = Vector3.one * FirstMatchFxArt.Scale * FirstMatchFxArt.ShotScale(id);
            var muzzle = st.building || st.kind == FirstMatchRaces.Thunderer || st.kind == FirstMatchRaces.SiegeCannon;
            if (st.building) MuzzleFlashes++;
            if (muzzle && !ReducedMotion && Visible(st))
            {
                var turn = cam != null ? Mathf.Atan2(Vector3.Dot(d, cam.transform.up), Vector3.Dot(d, cam.transform.right)) * Mathf.Rad2Deg : 0f;
                var ahead = length > .001f ? d / length * (st.building ? 0f : .35f) : Vector3.zero;
                Paint(Anim, FxId.muzzle, now, FirstMatchFxArt.Seconds(FxId.muzzle), it.p0 + ahead, FirstMatchFxArt.Scale, 23).rot = turn;
            }
        }

        // AI-444: a short ring of dust flat on the ground, in two steps. Reduced motion keeps one still ring.
        public const float DustSeconds = .34f, DustStep = .12f, DustSmall = .8f, DustBig = 1.35f, ShadowWidth = .7f;
        public int ActiveDustRings => Count(DustRing);
        public int ActiveLobShadows => Count(LobShadow);
        static Sprite dustArt;
        static Sprite DustArt()
        {
            if (dustArt != null) return dustArt;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ai444-dust", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy) / 31.5f;
                var lumps = .07f * Mathf.Sin(Mathf.Atan2(dy, dx) * 9f);
                var a = Mathf.Clamp01(1f - Mathf.Abs(r - (.76f + lumps)) / .2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a * 1.6f) * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return dustArt = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        void SpawnDustRing(Track v, float now)
        {
            var d = Begin(items, ref cursor, DustRing, now, DustSeconds, DustArt(), FirstMatchAtlasArt.BehindOrder);
            d.p0 = World(v, 0); d.p0.y = .12f;
        }

        // AI-442: the screen direction of a painted projectile at k of its flight (the lift of the arc included).
        float Heading(Item it, float k)
        {
            var v = it.p1 - it.p0; v.y += Mathf.PI * Mathf.Cos(k * Mathf.PI) * it.a;
            return Mathf.Atan2(Vector3.Dot(v, cam.transform.up), Vector3.Dot(v, cam.transform.right)) * Mathf.Rad2Deg;
        }

        void SpawnArrow(Track st, Track v, float now, float delay)
        {
            if (FirstMatchFxArt.On) { SpawnPaintedShot(st, v, now, delay); return; }
            bool siege = FirstMatchRaces.RoleOf(st.kind) == Role.Siege; // AI-185c: the Siege Engine throws a boulder in a high arc
            var it = Begin(items, ref cursor, Arrow, now, delay, siege ? boulder : arrow, 22);
            it.p0 = World(st, st.building ? TowerTop : 1.0f); it.p1 = World(v, v.building ? 1.0f : .8f);
            if (st.building) SpawnMuzzle(it.p0, now);
            var d = it.p1 - it.p0; d.y = 0;
            it.a = siege ? Mathf.Min(3.2f, .8f + .22f * d.magnitude) : Mathf.Min(1.4f, .25f + .1f * d.magnitude);
            if (siege) { it.flag = 1; it.tr.localScale = Vector3.one * 1.1f; return; }
            if (cam != null)
            {
                var sx = Vector3.Dot(d, cam.transform.right); var sy = Vector3.Dot(d, cam.transform.up);
                it.rot = Mathf.Atan2(sy, sx) * Mathf.Rad2Deg;
            }
            it.tr.localScale = new Vector3(1.1f, 1.1f, 1);
        }

        public const float TowerTop = 2.2f, PaintedTowerTop = 3.4f; // the painted shot starts at the embrasures (the 68 degree camera shows .37 of a height)
        public int MuzzleFlashes;
        // AI-371: a small flash at the tower top on each shot.
        void SpawnMuzzle(Vector3 at, float t0)
        {
            MuzzleFlashes++;
            var f = Begin(items, ref cursor, Flash, t0, HitFlashSeconds, flashArt, 22);
            f.p0 = at; f.a = .8f;
        }

        void SpawnHit(Track v, float t0, FxId impact)
        {
            if (FirstMatchFxArt.On) { SpawnPaintedHit(v, t0, impact); return; }
            // AI-129: on an actor the flash and sparks stay in the chest and legs (lower two thirds of the sprite), clear of the cap or brow
            var c = v.building ? World(v, 1.0f) : World(v, 0) + (cam != null ? cam.transform.up : Vector3.up) * UnitHitUp;
            seed++;
            if (v.bigAt == t0) return; // Several hits on the same actor in one tick share a single contact burst.
            v.bigAt = t0;
            var f = Begin(items, ref cursor, Flash, t0, HitFlashSeconds, flashArt, 21);
            f.p0 = c; f.a = v.building ? 1.0f : UnitFlashSize;
            var reach = v.building ? .55f : ActorSparkReach;
            for (var i = 0; i < (ReducedMotion ? 1 : 4); i++)
            {
                var s = Begin(items, ref cursor, Spark, t0, .23f, sparkArt, 22);
                var ang = (seed * 1.3f + i * 1.5708f);
                s.p0 = c; s.p1 = new Vector3(Mathf.Cos(ang) * reach, 0, Mathf.Sin(ang) * reach);
                if (i == 0 && !v.building && (v.hdx != 0f || v.hdz != 0f)) s.p1 = new Vector3(-v.hdx * reach, 0, -v.hdz * reach); // the big spark flies toward the attacker, off the victim's chest and face
                s.color = i % 2 == 0 ? SparkA : SparkB;
                s.flag = i; s.tr.localScale = Vector3.one * (i == 0 ? SparkBigU : SparkSmallU);
            }
        }

        // AI-400f: one painted impact replaces the flash and the sparks; still one burst per victim per tick.
        void SpawnPaintedHit(Track v, float t0, FxId id)
        {
            if (v.bigAt == t0) return;
            v.bigAt = t0;
            var at = v.building ? World(v, 1.0f) : World(v, 0) + (cam != null ? cam.transform.up : Vector3.up) * PaintedHitUp;
            var size = FirstMatchFxArt.Scale * (id == FxId.hit_spark ? FirstMatchFxArt.SparkScale * (v.building ? 1.5f : 1f) : (v.building ? 1.2f : 1f) * (id == FxId.hit_arrow || id >= FxId.hit_magic_human && id <= FxId.hit_magic_undead ? FirstMatchFxArt.ShaftHitScale : 1f));
            Paint(Impact, id, t0, FirstMatchFxArt.Seconds(id), at, Crowded && !v.building ? size * FirstMatchFightRead.CrowdImpact : size, 21);
        }

        public const float PaintedHitUp = .45f; // chest height of a painted unit above its foot point

        void SpawnPuff(Vector3 at, float t0, float size)
        {
            var atlas = FirstMatchAtlasArt.Enabled; // atlas only: 40 percent smaller and behind the units
            var p = Begin(items, ref cursor, Puff, t0, .55f, blob, atlas ? FirstMatchAtlasArt.BehindOrder : 23);
            p.p0 = at; p.a = atlas ? size * FirstMatchAtlasArt.FxShrink : size;
        }

        void SpawnDeath(Track v, float now, float delay, float dx, float side)
        {
            // AI-054: a kill is heard; a dismissed or embarked unit (still with hit points) is not
            if (v.claimed || v.entity == null || v.entity.hp <= 0) Emit(v.building ? SoundCue.Collapse : SoundCue.Death, v);
            if (!Visible(v)) return;
            if (FxTick > 0) { if (holdDeath) return; holdDeath = true; } // AI-129b: one ghost is held for the capture
            var bld = v.building;
            var g = Begin(items, ref cursor, Ghost, now, delay + GhostSeconds, spriteFor?.Invoke(v.entity), 9);
            g.flag = bld ? 1 : 0; g.a = delay; g.b = dx >= 0 ? 1 : -1; g.c = bld ? (v.kind.Contains("Hall") ? 1.8f : 1.55f) : 1.25f;
            g.p0 = World(v, bld ? 1.35f : .8f);
            if (!bld && FirstMatchAtlasArt.TryDeath(v.id, v.kind, out var face, out var drawnFrom, out var drawnScale)) { g.flag = 2; g.rot = face; g.p1 = new Vector3(v.team, drawnFrom, 0); g.p0.y += FirstMatchAtlasArt.FootY - .8f; g.c = drawnScale; } // AI-302b: death clip, no tip-over
            if (bld && FirstMatchAtlasArt.TryBuildingDeath(v.id, v.kind, out var built, out var builtScale)) { g.flag = 3; g.p1 = new Vector3(v.team, built, 0); g.p0 = World(v, 0); g.p0.y += FirstMatchAtlasArt.FootY; g.c = builtScale; }
            g.tr.localScale = new Vector3(g.c, g.c, 1);
            if (g.flag == 2)
            {
                g.dur = delay + FirstMatchFightRead.GhostHold + FirstMatchFightRead.GhostFade; g.v = 1; g.sr.sortingOrder = FirstMatchAtlasArt.BehindOrder; // AI-455: seen longer, under every living unit
                var calm = Crowded ? FirstMatchFightRead.CrowdMotion : 1f; g.kx = v.kx * calm; g.kz = v.kz * calm; g.b = Crowded ? 0f : 1f; // AI-476: in a crowd a small slide under the living, no hop
                var upright = FirstMatchRaces.RoleOf(v.kind) == Role.Siege || FirstMatchRaces.IsShip(v.kind); // AI-499: machines and hulls do not tip
                g.p1.z = upright ? 0f : v.kx < -.2f ? -1f : v.kx > .2f ? 1f : (v.id & 1) == 0 ? -1f : 1f; g.foe = v.team != 0;
            }
            if (bld)
            {
                var ash = Begin(corpses, ref corpseCursor, Ash, now + delay, GhostSeconds, blob, -1); // fire and ash on destruction
                var ap = World(v, 0); ap.y = .1f; ash.tr.position = ap; ash.tr.rotation = Quaternion.Euler(90, 0, 0); ash.tr.localScale = new Vector3(2.2f, 1.1f, 1);
                if (FirstMatchFxArt.On)
                {
                    if (g.flag == 3 && IsPort(v)) return; // AI-400d: a harbour collapse is in its own drawing
                    var dust = World(v, 0); dust.y = .2f;
                    Paint(Anim, FxId.collapse_dust, now + delay, FirstMatchFxArt.Seconds(FxId.collapse_dust), dust, FirstMatchFxArt.Scale * (v.kind.Contains("Hall") ? 1.9f : 1.35f), 12);
                    return;
                }
                for (var i = 0; i < 3 && !ReducedMotion && !(g.flag == 3 && IsPort(v)); i++) SpawnPuff(new Vector3(v.x + (i - 1) * .5f, 1.1f, v.y), now + delay + i * .12f, .8f);
                return;
            }
            if (!FirstMatchRaces.IsShip(v.kind)) SpawnFallMark(v, now + delay); // AI-499; a sunk ship leaves no mark on the water
            if (!UndeadCorpses || FirstMatchRaces.IsShip(v.kind)) return; // AI-400d: a sunk ship leaves no mark on the water
            var pos = World(v, 0); pos.y = .1f;
            var tint = FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(v.team)); // AI-319: the corpse bar wears the seat colour
            var b = Begin(corpses, ref corpseCursor, CorpseBlob, now + delay, CorpseSeconds, blob, -1);
            b.tr.position = pos; b.tr.rotation = Quaternion.Euler(90, 0, 0); b.tr.localScale = new Vector3(.95f, .5f, 1); b.color = new Color(.2f, .15f, .13f, .55f);
            var r = Begin(corpses, ref corpseCursor, CorpseBar, now + delay, CorpseSeconds, pixel, -1);
            r.tr.position = pos + new Vector3(0, .01f, 0); r.tr.rotation = Quaternion.Euler(90, 0, 0); r.tr.localScale = new Vector3(.5f, .14f, 1); r.color = new Color(tint.r, tint.g, tint.b, .6f);
        }

        // ---- housekeeping ----
        int Count(int kind)
        {
            var n = 0;
            foreach (var i in items) if (i != null && i.active && i.kind == kind) n++;
            foreach (var i in corpses) if (i != null && i.active && i.kind == kind) n++;
            return n;
        }

        void ClearItems()
        {
            foreach (var i in items) if (i != null) { i.active = false; i.sr.enabled = false; }
            foreach (var i in corpses) if (i != null) { i.active = false; i.sr.enabled = false; }
            foreach (var i in arcs) if (i != null) { i.active = false; i.sr.enabled = false; } // AI-499
            foreach (var i in fallen) if (i != null) { i.active = false; i.sr.enabled = false; }
        }

        public void Clear()
        {
            ClearItems();
            foreach (var t in tracks.Values) { ReleaseFire(t); t.entity = null; free.Push(t); }
            foreach (var i in flames) if (i != null) { i.active = false; i.sr.enabled = false; }
            foreach (var i in smokes) if (i != null) { i.active = false; i.sr.enabled = false; }
            Crowded = false; CastNameUntil = 0f;
            tracks.Clear(); buildingTracks.Clear(); flights.Clear(); launched.Clear(); landed.Clear();
            ClearAbilities();
        }

        // New match or loaded save: forget the old state; the next Observe only baselines.
        public void Reset() { Clear(); castSeen.Clear(); last = null; StrikesObserved = 0; holdStrikeAt = float.NaN; holdDeath = false; }

        public void Dispose()
        {
            if (root == null) return;
            DestroyGenerated(root);
            DestroyGenerated(sword.texture);
            DestroyGenerated(sword);
            DestroyGenerated(axe.texture);
            DestroyGenerated(axe);
            DestroyGenerated(flashArt.texture);
            DestroyGenerated(flashArt);
            DestroyGenerated(sparkArt.texture);
            DestroyGenerated(sparkArt);
            DestroyGenerated(flameArt.texture);
            DestroyGenerated(flameArt);
            root = null;
        }

        static void DestroyGenerated(Object resource)
        {
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }

        static Sprite MakeBlob()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                var r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 15.5f;
                var a = Mathf.Clamp01(1 - r); a = a * a * (3 - 2 * a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        // White core (radius 70%) on an orange glow fading to the edge; 32 texels, bilinear.
        static Sprite MakeFlash()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ai129c-flash", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                var r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)) / 15.5f;
                if (r >= 1f) continue;
                if (r <= FlashCoreFrac - .06f) px[y * n + x] = new Color32(255, 255, 255, 255);
                else if (r <= FlashCoreFrac) px[y * n + x] = new Color32(255, 235, 200, 255);
                else { var a = Mathf.Clamp01((1f - r) / (1f - FlashCoreFrac)); px[y * n + x] = new Color32(255, 150, 60, (byte)(a * GlowAlpha)); }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        // 9x9 diamond (impact star), point filtered; 9 texels at 9 ppu = 1 u, scaled by the spark size.
        static Sprite MakeSpark()
        {
            const int n = 9;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ai129d-spark", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) if (Mathf.Abs(x - 4) + Mathf.Abs(y - 4) <= 4) px[y * n + x] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        // AI-185c: a 12x12 pixel boulder (point filtered, dark outline, lit upper left, two cracks) for the Siege Engine.
        static Sprite MakeBoulder()
        {
            const int n = 12;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                var dx = x - 5.5f; var dy = y - 5.5f; var r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 5.8f) continue;
                Color32 c = r > 4.8f ? new Color32(28, 23, 34, 255) : dx + dy > 3f ? new Color32(88, 92, 108, 255) : dx + dy < -2f ? new Color32(180, 184, 192, 255) : new Color32(134, 138, 150, 255);
                if ((x == 6 && y >= 4 && y <= 7) || (y == 4 && x >= 3 && x <= 5)) c = new Color32(88, 92, 108, 255);
                px[y * n + x] = c;
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 16f);
        }

        static Sprite MakeArrow()
        {
            const int w = 32, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                var edge = y == 0 || y == h - 1;
                var alpha = Mathf.Clamp01(x / 14f);
                if (x >= 26)
                    px[y * w + x] = edge ? new Color32(71, 51, 35, 205) : new Color32(255, 240, 205, 255);
                else
                    px[y * w + x] = edge ? new Color32(48, 34, 24, (byte)(alpha * 165))
                        : new Color32(204, 158, 101, (byte)(alpha * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), w);
        }

        // 10x14 teardrop: orange #FF8A1F body, yellow core in the lower two thirds. Point filtered so the pixels stay crisp.
        static Sprite MakeFlame()
        {
            var tex = new Texture2D(FlameW, FlameH, TextureFormat.RGBA32, false) { name = "ai129-flame", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[FlameW * FlameH];
            for (var y = 0; y < FlameH; y++)
            {
                var hw = y <= 4 ? 2f + .65f * y : 4.6f * (1f - (y - 4) / 10f);
                for (var x = 0; x < FlameW; x++)
                {
                    var dx = Mathf.Abs(x - 4.5f);
                    if (dx > hw) continue;
                    px[y * FlameW + x] = dx <= hw * .45f && y >= 1 && y <= 8 ? new Color32(255, 220, 70, 255) : new Color32(255, 138, 31, 255);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false); // stays readable for the fixture
            return Sprite.Create(tex, new Rect(0, 0, FlameW, FlameH), new Vector2(.5f, 0f), 1f / FlameTexel);
        }

        static Sprite MakeSword()
        {
            const int width = 56, height = 16;
            const float gripCenter = 8f;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            var outline = new Color32(27, 38, 48, 255);
            var grip = new Color32(94, 58, 38, 255);
            var brass = new Color32(224, 172, 81, 255);
            var edge = new Color32(245, 251, 255, 255);
            var steel = new Color32(131, 175, 198, 255);
            for (var y = 0; y < height; y++)
            for (var x = 1; x < width - 1; x++)
            {
                var distance = Mathf.Abs(y - 7.5f);
                var halfWidth = x < 5 ? 2.5f : x < 11 ? 1.5f : x < 16 ? 6.5f : Mathf.Min(4.5f, (55 - x) * .52f);
                if (distance > halfWidth) continue;

                var color = outline;
                if (distance < halfWidth)
                {
                    if (x < 11) color = x < 5 || x == 8 ? brass : grip;
                    else if (x < 16) color = x == 11 ? outline : brass;
                    else color = y >= 8 ? edge : steel;
                }
                pixels[y * width + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(gripCenter / width, .5f), WeaponPpu);
        }

        static Sprite MakeAxe()
        {
            const int width = 56, height = 22;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            var outline = new Color32(42, 33, 31, 255);
            var oak = new Color32(145, 88, 52, 255);
            var iron = new Color32(141, 135, 125, 255);
            var edge = new Color32(248, 220, 178, 255);
            for (var y = 8; y <= 13; y++)
            for (var x = 1; x <= 51; x++)
            {
                pixels[y * width + x] = y == 8 || y == 13 || x == 1 || x == 51 ? outline : oak;
            }
            for (var x = 34; x <= 53; x++)
            {
                var top = 20 - Mathf.Abs(x - 44) / 2;
                var bottom = 9 + Mathf.Abs(x - 47) / 3;
                for (var y = bottom; y <= top; y++)
                {
                    var color = iron;
                    if (y == top || y == bottom || x == 34 || x == 53) color = outline;
                    else if (y >= top - 2) color = edge;
                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(8f / width, .5f), WeaponPpu);
        }
    }
}
