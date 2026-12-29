using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-302b phase 2: the baked Wave 2 atlases (Art/Wave2). AI-402: the painted art is the default in player builds; ?art=classic (WebGL URL) or
    // -art classic (desktop command line) draws the old art for comparison, ?art=atlas stays valid. Editor play mode follows the same rule (menu toggle
    // for classic); the Editor outside play mode (batch fixtures, tools) is classic unless a caller says otherwise through Force. A missing shader or
    // atlas keeps the classic art. Presentation only: it reads MatchUnit and the rendered positions and never writes logical cell coordinates. One material per seat (TeamSprite shader, mask recolour), so each seat batches.
    // Facing S/E/N from the movement or target direction on screen, W = E with flipX around the foot pivot. Clips at the bake's ms timings.
    public static partial class FirstMatchAtlasArt
    {
        public const string FootmanKind = "Footman";
        // AI-302c: the ten Human kinds and their atlas file prefixes (Resources/<prefix>_atlas[_mask|.json]). Infantry bakes use the 96 px cell (pivot 48,78),
        // heroes, cavalry and siege the 128 px cell (pivot 64,102); the cell and pivot are read from each JSON.
        static readonly Dictionary<string, string> Atlases = new Dictionary<string, string> {
            { "Footman", "human" }, { "Peasant", "peasant" }, { "Archer", "archer" }, { "Pikeman", "pikeman" }, { "Crossbowman", "crossbowman" }, { "Knight", "knight" },
            { "Aldren the Warden", "aldren" }, { "Nera the Pathfinder", "nera" },
            // AI-313e: the six approved Orc units and the two Orc heroes (Art/Wave2/Orc/Resources/orc_<name>_atlas*). The ids are Orc-only, so no race check.
            { "Peon", "orc_peon" }, { "Grunt", "orc_grunt" }, { "Spearman", "orc_spearman" }, { "Cleaver", "orc_cleaver" }, { "Axe Thrower", "orc_axethrower" }, { "Ogre", "orc_ogre" },
            { "Gorak Ironhand", "orc_gorak" }, { "Vesha Emberbow", "orc_vesha" }, // AI-313e: the Orc heroes (150 px cell, like Aldren and Nera)
            // AI-326: the six approved Dwarf units and the two Dwarf heroes (Art/Wave2/Dwarf/Resources/dw_<name>_atlas*). Dwarf ids are Dwarf-only. AI-400d adds Siege Cannon, Tunnel Pathfinder and the ships.
            { "Delver", "dw_delver" }, { "Ironbreaker", "dw_ironbreaker" }, { "Hammerguard", "dw_hammerguard" }, { "Thunderer", "dw_thunderer" }, { "Runebolt Gunner", "dw_gunner" }, { "Stoneguard", "dw_stoneguard" },
            { "Durgan Stoneheart", "dw_thorin" }, { "Bromm Thunderforge", "dw_bromm" },
            // AI-400d: the Dwarf siege and scout units and the warships whose kind id belongs to one race.
            { "Siege Cannon", "dw_cannon" }, { "Tunnel Pathfinder", "dw_pathfinder" }, { "Iron Warship", "dw_warship" }, { "Grove Warship", "el_warship" }, { "Dread Warship", "un_warship" },
            // AI-336: the nine approved Elf units and two Elf heroes (Art/Wave2/Elf/Resources/el_<name>_atlas*). Elf ids are Elf-only.
            { "Grove Tender", "el_tender" }, { "Bladedancer", "el_bladedancer" }, { "Thorn Guard", "el_thornguard" }, { "Sylvan Archer", "el_archer" }, { "Forest Sentinel", "el_sentinel" },
            { "Grove Warden", "el_warden" }, { "Druid", "el_druid" }, { "Woodland Scout", "el_scout" }, { "Thorn Ballista", "el_ballista" },
            { "Faelar Swiftwind", "el_faelar" }, { "Aelindra Dawnsong", "el_aelindra" },
            // AI-364: the nine approved Undead units and two Undead heroes (Art/Wave2/Undead/Resources/un_<name>_atlas*). Undead ids are Undead-only; Bone Catapult is the siege unit.
            { "Thrall", "un_thrall" }, { "Skeleton Warrior", "un_skeleton" }, { "Ghoul", "un_ghoul" }, { "Bone Archer", "un_archer" }, { "Grave Marksman", "un_marksman" }, { "Grave Wisp", "un_scout" },
            { "Necromancer", "un_necromancer" }, { "Bone Catapult", "un_catapult" }, { "Abomination", "un_abomination" }, { "Malachar the Lich", "un_malachar" }, { "Vorrak the Deathlord", "un_vorrak" } };
        // AI-400d: kind ids that more than one race uses; the owning seat's race picks the atlas.
        static readonly Dictionary<(string kind, string race), string> UnitByRace = new Dictionary<(string, string), string> {
            { ("Scout", "human"), "scout" }, { ("Scout", "orc"), "orc_scout" }, { ("Siege Engine", "human"), "siege" }, { ("Siege Engine", "orc"), "orc_siege" },
            { ("Warship", "human"), "hu_warship" }, { ("Warship", "orc"), "orc_warship" }, { ("Transport Ship", "human"), "hu_transport" }, { ("Transport Ship", "orc"), "orc_transport" },
            { ("Transport Ship", "dwarf"), "dw_transport" }, { ("Transport Ship", "elf"), "el_transport" }, { ("Transport Ship", "undead"), "un_transport" } };
        public static string UnitPrefix(string kind, string race) => kind == null ? null : Atlases.TryGetValue(kind, out var own) ? own : race != null && UnitByRace.TryGetValue((kind, race), out var n) ? n : null;
        public const float Ppu = 40f, Scale = 1.1f, FootY = .06f; // 40 px per metre like the bake; the foot pivot sits FootY above the unit root
        // Per-kind art scale (playtester decision D-302-07: 1.1 for every atlas class; later classes can differ here, the shared default-art 1.25 stays untouched).
        public static float ScaleFor(string kind, string race = "human") => ScaleOf(Get(kind, race));
        static float ScaleOf(Atlas a) => Scale * (a != null && a.data.draw_scale > 0f ? a.data.draw_scale : 1f) * (a != null && a.ship ? ShipScale : 1f); // draw_scale from the atlas JSON (1.0 when absent)
        public const float ShipScale = .65f; // AI-400d: a ship is about two cells wide at most, so it lies in the two-cell Ashford river
        public static float RingScale(string kind, string race = "human") { var a = Get(kind, race); return a != null && a.data.draw_scale > 0f ? a.data.draw_scale / .943f : 1f; } // ring was sized for the common 0.943
        // AI-400d: a ship's ring goes round the hull, flat on the water; world units.
        public const float ShipRingWidth = 2f, ShipRingDepth = 1.1f;
        public const float FxShrink = .6f; // atlas only: impact puffs and gold order chevrons are drawn 40 percent smaller
        // AI-312d: development builds and the editor only (never a release or networked match): ?ysort=0 restores the old layered order (units over every building) for before/after captures.
        public static bool DevBuild => Application.isEditor || Debug.isDebugBuild;
        public static bool YSort => !(DevBuild && (Application.absoluteURL ?? "").Contains("ysort=0")); // atlas mode: units, buildings and props share one sorting order and sort by the foot pivot
        public const int BehindOrder = 8, ShadowOrder = 7; // under the units (10) and the selection ring (9)
        const float StepSeconds = .05f, HeadingTau = .22f, HoldSeconds = .15f, ClearRatio = 1.25f, StartRamp = .1f, SettleSeconds = .1f, CycleCellsPerPace = 12f, GateSeconds = .25f, GateCells = .5f; // AI-311

        [Serializable] class FrameData { public int x, y, w, h, ox, oy; public int[] shift, body_bbox; }
        [Serializable] class Facings { public FrameData[] S, E, N; }
        [Serializable] class ClipData { public string name; public int[] ms; public bool loop; public int impact_frame; public Facings frames; }
        [Serializable] class ShadowData { public int w, h, ox, oy; }
        [Serializable] class AtlasData { public int cell; public float draw_scale; public int[] pivot_px; public ClipData[] clips; public ShadowData shadow; }

        const float GlideWalks = .5f, GlideTurns = 1f; // AI-415: cells a second
        sealed class Unit { public int facing = 0; public int lastCooldown; public Vector2 heading, lastRendered; public bool haveHeading, haveRendered, wasWalking, wasDir; public int gate = -1; public float gateT, gateDist; public float phase, walkTime, lastMove = -9f, cand = -1, candSince;  public float shrink = 1f, rest; public bool wasDead; public Transform shadow; public Atlas atlas; public string kind, race; }

        // One loaded atlas: texture pair, JSON, lazily cut sprites and one material per seat. Loaded on first use of a kind, only when the atlas art is on.
        sealed class Atlas
        {
            public string name; public Texture2D colour, mask; public AtlasData data; public Sprite[][][] sprites; public readonly Material[] mats = new Material[FirstMatchSeatColour.Slots];
            public readonly Material[] twins = new Material[FirstMatchSeatColour.Slots * 16]; // AI-455: unit materials with less paint and/or the hit flash
            public bool ship; public Sprite[] dry, walls; public Dictionary<(int clip, int cut), Sprite> cuts; public Dictionary<(Sprite, int, int, int, int), Sprite> slices; public int idle, walk, attack, death, gather = -1, gatherWood = -1, gatherMine = -1, build = -1, repair = -1; public Sprite shadowSprite; public Texture2D shadow;
        }

        static List<string> unitKeys; // the death ghost carries one number for the atlas it was drawn from
        static List<string> UnitKeys
        {
            get
            {
                if (unitKeys != null) return unitKeys;
                unitKeys = new List<string>(Atlases.Values); unitKeys.AddRange(UnitByRace.Values); return unitKeys;
            }
        }

        static bool FaceLog => (Application.absoluteURL ?? "").Contains("facelog=1"); // AI-311: ?facelog=1 logs every facing change to the console
        static bool inited, enabled, ready;
        static readonly Dictionary<string, Atlas> loaded = new Dictionary<string, Atlas>();
        static Shader shader;
        static readonly Dictionary<int, Unit> units = new Dictionary<int, Unit>();
        static float nextLog;
        static Sprite shadowSprite;

        // One shared soft ellipse (the bake has no ground shadow); built once, no per-frame allocation.
        static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int w = 32, h = 16; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "ai302b-shadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                var dx = (x + .5f - w * .5f) / (w * .5f); var dy = (y + .5f - h * .5f) / (h * .5f); var d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * w + x] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01((1f - d) / .6f) * 110f));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 32f); // 1 unit wide
        }

        static readonly Color[][] Seats = {
            new[] { C("1D3F9E"), C("2F6DE0"), C("78A8FF") }, new[] { C("9A2418"), C("D8432E"), C("FF8B6E") }, // Cobalt, Vermilion
            new[] { C("4E2A8C"), C("8A4FD0"), C("C39BFF") }, new[] { C("9E5A08"), C("EE9A1A"), C("FFD070") }, // Violet, Marigold (art bible section 4)
            new[] { C("0E5F40"), C("1FA86C"), C("86EBB8") }, new[] { C("0F6585"), C("22AAD2"), C("8EDCF6") },
            new[] { C("2770A6"), C("5CBCF5"), C("D4F0FF") }, new[] { C("5E1E00"), C("B23A00"), C("EE7A2A") } }; // AI-473: clear own (light blue) and enemy (dark orange)
        public static bool DarkSeat(int s) => s != 3; // only Marigold is a bright seat // AI-377: Teal value lifted (mid luminance 144 vs Cobalt 104) so Elf Teal reads apart from Human Cobalt; AI-319: Emerald (Elf default), Teal (spare for mirror seats); AI-334: Emerald hue 155 (was 142), Teal hue 194 (was 187); the order is FirstMatchSeatColour's
        static Color C(string hex) => new Color(Convert.ToInt32(hex.Substring(0, 2), 16) / 255f, Convert.ToInt32(hex.Substring(2, 2), 16) / 255f, Convert.ToInt32(hex.Substring(4, 2), 16) / 255f, 1f);

        // AI-402: the mode a player gets from the page URL and the command line. Only the exact query parameter art=classic (or the argument pair
        // -art classic) turns the painted art off; no parameter, art=atlas, any other value and unrelated parameters are painted.
        public static bool WantsPainted(string url, string[] args)
        {
            url = url ?? "";
            var hash = url.IndexOf('#'); if (hash >= 0) url = url.Substring(0, hash);
            var query = url.IndexOf('?');
            if (query >= 0) foreach (var part in url.Substring(query + 1).Split('&')) if (part.StartsWith("art=", StringComparison.Ordinal)) return part != "art=classic";
            if (args != null) for (var i = 0; i + 1 < args.Length; i++) if (args[i] == "-art") return args[i + 1] != "classic";
            return true;
        }

        static bool? forced;
        public static bool? Forced => forced;
        // Fixtures and tools state the mode here instead of relying on a URL or an editor preference; null returns to the rule above.
        public static void Force(bool? painted) { forced = painted; inited = false; preloaded0 = preloaded1 = null; demandState = null; demanded.Clear(); wanted.Clear(); reading = null; units.Clear(); buildingIds.Clear(); ForgetMenuHalls(); }
        // Where the team-colour shader comes from (the fixture replaces it to check the fallback).
        public static Func<Shader> ShaderSource = LoadShader;
        public static Shader LoadShader() => Resources.Load<Shader>("TeamSprite") ?? Shader.Find("AshAndIron/TeamSprite");

        static bool Wanted()
        {
            if (forced.HasValue) return forced.Value;
#if UNITY_EDITOR
            if (!Application.isPlaying || UnityEditor.EditorPrefs.GetBool(ClassicPref, false)) return false;
#endif
            return WantsPainted(Application.absoluteURL, Environment.GetCommandLineArgs());
        }
        public const string ClassicPref = "AshIron.ArtClassic";

        public static bool Enabled
        {
            get
            {
                if (inited) return enabled && ready;
                inited = true;
                enabled = Wanted();
                if (enabled)
                {
                    shader = ShaderSource();
                    ready = shader != null && (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null || shader.isSupported);
                    if (!ready) Debug.LogWarning("AI402 the team-colour shader is unavailable; keeping the classic art.");
                }
                return enabled && ready;
            }
        }

        // AI-402: every atlas of the match's two races (units, buildings, building shadows), read before the first view is drawn, so no kind that
        // first appears in the middle of a match stalls for its textures. AI-407: the atlases of races that are not in this match are released first,
        // so a phone only holds the two races it draws; a released race loads again the next time it is in a match.
        static string preloaded0, preloaded1;
        // AI-400d: harbours, ships and the Orc siege engine are left out; Demand reads them when the match needs them.
        public static void Preload(string race0, string race1)
        {
            if (!Enabled || (race0 == preloaded0 && race1 == preloaded1)) return;
            preloaded0 = race0; preloaded1 = race1;
            ReleaseAllBut(race0, race1);
            foreach (var race in new[] { race0, race1 })
                foreach (AshAndIron.Game.Rules.Role role in Enum.GetValues(typeof(AshAndIron.Game.Rules.Role)))
                {
                    Hold(race, role);
                }
            // The build list draws the player's harbour before there is one: make that picture now (the load frame) and let the atlas go again.
            var port = AshAndIron.Game.Rules.FirstMatchRaces.Kind(race0, AshAndIron.Game.Rules.Role.Port);
            var sheet = BuildingPrefix(port, race0);
            if (sheet == null || loaded.ContainsKey(sheet)) return;
            BuildingPortrait(port, race0, AshAndIron.Game.Rules.FirstMatchRaces.PlayerTeam);
            Drop(new List<string> { sheet }, true);
        }

        static void Hold(string race, AshAndIron.Game.Rules.Role role)
        {
            var kind = AshAndIron.Game.Rules.FirstMatchRaces.Kind(race, role);
            if (Deferred(UnitPrefix(kind, race) ?? BuildingPrefix(kind, race))) return;
            var unit = Has(kind, race) ? Get(kind, race) : null;
            if (unit == null && HasBuilding(kind, race)) ShadowOf(GetBuilding(kind, race));
        }

        // AI-489: Preload one atlas a call, for the frames behind the menu. The same atlases as Preload, so a match holds no more than before.
        static string stepping0, stepping1;
        static int step;
        public static void PreloadStep(string race0, string race1)
        {
            if (!Enabled || (race0 == preloaded0 && race1 == preloaded1)) return;
            if (race0 != stepping0 || race1 != stepping1) { stepping0 = race0; stepping1 = race1; step = 0; preloaded0 = preloaded1 = null; ReleaseAllBut(race0, race1); }
            var roles = (AshAndIron.Game.Rules.Role[])Enum.GetValues(typeof(AshAndIron.Game.Rules.Role));
            while (step < 2 * roles.Length)
            {
                var held = loaded.Count;
                Hold(step < roles.Length ? race0 : race1, roles[step % roles.Length]);
                step++;
                if (loaded.Count > held) return;
            }
            stepping0 = stepping1 = null;
            Preload(race0, race1);
        }

        static bool IsPortAtlas(string name) => name != null && name.EndsWith("harbor");
        static bool Deferred(string name) => name != null && (IsPortAtlas(name) || name.EndsWith("_transport") || name.EndsWith("_warship") || name == "orc_siege");

        // What a race reads when its first harbour or ship (sea), or its elite building or siege engine, is in the match.
        static readonly Dictionary<(string race, bool sea), (string name, bool building)[]> groups = new Dictionary<(string, bool), (string, bool)[]>();
        static (string name, bool building)[] Group(string race, bool sea)
        {
            if (groups.TryGetValue((race, sea), out var g)) return g;
            var list = new List<(string, bool)>();
            void Add(AshAndIron.Game.Rules.Role role)
            {
                var kind = AshAndIron.Game.Rules.FirstMatchRaces.Kind(race, role); var unit = UnitPrefix(kind, race); var name = unit ?? BuildingPrefix(kind, race);
                if (Deferred(name)) list.Add((name, unit == null));
            }
            if (sea) { Add(AshAndIron.Game.Rules.Role.Port); Add(AshAndIron.Game.Rules.Role.Transport); Add(AshAndIron.Game.Rules.Role.Warship); }
            else Add(AshAndIron.Game.Rules.Role.Siege);
            return groups[(race, sea)] = list.ToArray();
        }

        static object demandState;
        static readonly HashSet<string> demanded = new HashSet<string>();
        static readonly List<(string name, bool building)> wanted = new List<(string, bool)>();
        static string reading; static ResourceRequest readColour, readMask;

        // Queues a race's harbour and ships (or siege engine); Frame reads one atlas at a time in the background. Drawing never waits for the queue:
        // an atlas that is drawn before its turn is read there and then, so the classic art never shows.
        public static void Want(string race, bool sea = true)
        {
            if (!Enabled) return;
            foreach (var w in Group(race, sea)) if (demanded.Add(w.name) && !loaded.ContainsKey(w.name)) wanted.Add(w);
        }

        // Called before the views of every frame. A new or loaded match reads what it already holds at once (in its load frame) and drops the deferred
        // atlases it does not need; during a match the atlases are queued and stay.
        public static void Demand(MatchState state)
        {
            if (!Enabled || state == null) return;
            var fresh = !ReferenceEquals(state, demandState);
            if (fresh) { demandState = state; demanded.Clear(); wanted.Clear(); }
            foreach (var b in state.buildings)
            {
                if (b.hp <= 0) continue;
                var role = AshAndIron.Game.Rules.FirstMatchRaces.RoleOf(b.kind);
                if (role == AshAndIron.Game.Rules.Role.Port) Want(AshAndIron.Game.Rules.FirstMatchRaces.RaceOf(state, b.team));
                else if (role == AshAndIron.Game.Rules.Role.Elite) Want(AshAndIron.Game.Rules.FirstMatchRaces.RaceOf(state, b.team), false);
            }
            foreach (var u in state.units)
            {
                if (u.hp <= 0) continue;
                if (AshAndIron.Game.Rules.FirstMatchRaces.IsShip(u.kind)) Want(AshAndIron.Game.Rules.FirstMatchRaces.RaceOf(state, u.team));
                else if (AshAndIron.Game.Rules.FirstMatchRaces.RoleOf(u.kind) == AshAndIron.Game.Rules.Role.Siege) Want(AshAndIron.Game.Rules.FirstMatchRaces.RaceOf(state, u.team), false);
            }
            if (!fresh) return;
            var gone = new List<string>();
            foreach (var name in loaded.Keys) if (Deferred(name) && !demanded.Contains(name)) gone.Add(name);
            if (gone.Count > 0) Drop(gone, true);
            while (wanted.Count > 0) Read(false);
        }

        static void Read(bool background)
        {
            if (wanted.Count == 0) return;
            var w = wanted[0];
            if (!loaded.ContainsKey(w.name))
            {
                if (background && Application.isPlaying)
                {
                    if (reading != w.name) { reading = w.name; readColour = Resources.LoadAsync<Texture2D>(w.name + "_atlas"); readMask = Resources.LoadAsync<Texture2D>(w.name + "_atlas_mask"); return; }
                    if (!readColour.isDone || !readMask.isDone) return;
                }
                var a = Load(w.name, w.name, w.building);
                if (a != null && (a.ship || w.building)) ShadowOf(a);
            }
            wanted.RemoveAt(0); reading = null;
        }

        // AI-407: frees everything made from the other races' atlases. BeginViews calls this when the race pair changes, which is a new or loaded match:
        // its views and effects were destroyed or cleared with the old one. What is still cached by name or by sprite is dropped here.
        static void ReleaseAllBut(string race0, string race1)
        {
            var gone = new List<string>();
            foreach (var name in loaded.Keys) { var race = RaceOfPrefix(name); if (race != race0 && race != race1) gone.Add(name); }
            demanded.RemoveWhere(n => Other(n)); wanted.RemoveAll(w => Other(w.name));
            if (reading != null && Other(reading)) { Discard(readColour); Discard(readMask); reading = null; }
            var stale = new List<(string, int)>();
            foreach (var key in portraits.Keys) if (Other(key.Item1)) stale.Add(key); // pictures whose atlas was let go already
            if (gone.Count > 0) Drop(gone, false);
            foreach (var key in stale) if (portraits.TryGetValue(key, out var rt)) { portraits.Remove(key); if (rt != null) { rt.Release(); Kill(rt); } }
            bool Other(string name) { var race = RaceOfPrefix(name); return race != race0 && race != race1; }
            if (gone.Count > 0 && !Application.isEditor) Debug.Log("AI407_ATLAS_RELEASED count=" + gone.Count + " kept=" + loaded.Count);
        }

        static void Discard(ResourceRequest request) { request.completed += _ => { if (request.asset != null) Resources.UnloadAsset(request.asset); }; }

        static void Drop(List<string> gone, bool keepPortraits)
        {
            var dropped = new List<int>();
            foreach (var p in units) if (p.Value.atlas != null && gone.Contains(p.Value.atlas.name)) dropped.Add(p.Key);
            foreach (var id in dropped) units.Remove(id);
            dropped.Clear();
            foreach (var p in buildingIds) if (gone.Contains(BuildingPrefix(p.Value.kind, p.Value.race))) dropped.Add(p.Key);
            foreach (var id in dropped) buildingIds.Remove(id);
            foreach (var name in gone) { if (!loaded.TryGetValue(name, out var a)) continue; loaded.Remove(name); if (a != null) Unload(a, keepPortraits); } // the harbour icon may be cached, its sheet never read
            FirstMatchSpriteAlpha.Forget(); // the tap test's alpha copies are keyed by the destroyed sprites
        }

        static void Unload(Atlas a, bool keepPortraits)
        {
            if (a.dry != null) foreach (var sprite in a.dry) Kill(sprite);
            foreach (var pair in new List<KeyValuePair<Sprite, Sprite>>(plainWalls)) if (pair.Value == null || pair.Value.texture == a.colour) plainWalls.Remove(pair.Key);
            if (a.walls != null) foreach (var sprite in a.walls) Kill(sprite);
            if (a.cuts != null) foreach (var sprite in a.cuts.Values) Kill(sprite);
            if (a.slices != null) foreach (var sprite in a.slices.Values) Kill(sprite);
            foreach (var clip in a.sprites) if (clip != null) foreach (var set in clip) if (set != null) foreach (var sprite in set) { if (sprite != null) bodyBoxes.Remove(sprite.GetHashCode()); Kill(sprite); }
            Kill(a.shadowSprite);
            foreach (var m in a.twins) if (m != null) Kill(m); // AI-455
            for (var s = 0; s < a.mats.Length; s++)
            {
                if (faded.TryGetValue(a.mats[s], out var glass)) { faded.Remove(a.mats[s]); solid.Remove(glass); Kill(glass); }
                Kill(a.mats[s]);
                if (!keepPortraits && portraits.TryGetValue((a.name, s), out var rt)) { portraits.Remove((a.name, s)); if (rt != null) { rt.Release(); Kill(rt); } }
            }
            Resources.UnloadAsset(a.colour); Resources.UnloadAsset(a.mask); if (a.shadow != null) Resources.UnloadAsset(a.shadow);
        }

        // Destroy is deferred and not allowed outside play mode (the fixtures).
        static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

        // The atlas of a kind, loaded on first use; null when the kind has none or its files are missing (the default art stays).
        static Atlas Get(string kind, string race)
        {
            var name = UnitPrefix(kind, race); if (name == null) return null;
            return Load(name, kind, false);
        }

        // AI-400b: a building's atlas is chosen by (kind, race of the owning seat): Settlement is one kind for all five races and Wall is shared by Human and Orc.
        static Atlas GetBuilding(string kind, string race) { var name = BuildingPrefix(kind, race); return name == null ? null : Load(name, kind, true); }

        static Atlas Load(string name, string kind, bool occluder)
        {
            if (loaded.TryGetValue(name, out var a)) return a;
            var t0 = Time.realtimeSinceStartup;
            var colour = Resources.Load<Texture2D>(name + "_atlas"); var mask = Resources.Load<Texture2D>(name + "_atlas_mask"); var json = Resources.Load<TextAsset>(name + "_atlas");
            if (colour == null || mask == null || json == null) { Debug.LogWarning("AI302C atlas art unavailable for " + kind + "; keeping the default art."); return loaded[name] = null; }
            a = new Atlas { name = name, ship = name.EndsWith("_transport") || name.EndsWith("_warship"), colour = colour, mask = mask, data = JsonUtility.FromJson<AtlasData>(json.text) };
            Resources.UnloadAsset(json); // AI-407: parsed, the text is not needed again
            a.sprites = new Sprite[a.data.clips.Length][][];
            for (var i = 0; i < a.data.clips.Length; i++)
                switch (a.data.clips[i].name) { case "walk": a.walk = i; break; case "attack": a.attack = i; break; case "death": a.death = i; break; case "gather": a.gather = i; break; case "gather_wood": a.gatherWood = i; break; case "gather_mine": a.gatherMine = i; break; case "build": a.build = i; break; case "repair": a.repair = i; break; }
            // AI-319: buildings write stencil 1 (they hide units), units write 0 (they clear it where they stand in front)
            for (var s = 0; s < FirstMatchSeatColour.Slots; s++)
            {
                var m = new Material(shader) { name = "TeamSprite " + name + " seat " + s };
                m.SetTexture("_MainTex", colour); m.SetTexture("_MaskTex", mask);
                m.SetColor("_Shadow", Seats[s][0]); m.SetColor("_Base", Seats[s][1]); m.SetColor("_Light", Seats[s][2]); m.SetFloat("_Dark", DarkSeat(s) ? 1f : 0f); m.SetFloat("_StencilRef", occluder ? 1f : 2f); // AI-397: units mark their pixels 2, a faded roof leaves them alone
                a.mats[s] = m;
            }
            Debug.Log("AI302B_ATLAS_LOADED ms=" + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " kind=" + name + " atlas=" + colour.width + "x" + colour.height + " cell=" + a.data.cell + " filter=" + colour.filterMode);
            return loaded[name] = a;
        }

        // AI-455: the material of a painted unit: enemies keep most of their own colours, a struck unit flashes. Made once per atlas and seat.
        public const float FlashWhite = .36f, CrowdFlash = .1f; // AI-494: .25 still cut pale shapes out of a heap, and any crowd counts (not only the thick of it). AI-476: the seat's parts keep their colour (TeamSprite); .48 and .7 made pale cut-outs of the unmasked bodies
        // AI-473: with clear colours an enemy's whole body is darker and warmer, so pale races (Undead bone) stay apart from your light blue. Alpha is kept.
        public static Color BodyColour(int team, Color c) => FirstMatchComfort.ClearColours && team != AshAndIron.Game.Rules.FirstMatchRaces.PlayerTeam ? new Color(c.r * .62f, c.g * .5f, c.b * .4f, c.a) : c;

        static Material UnitMaterial(Atlas a, int team, bool flash, bool rim = false, bool calm = false)
        {
            var seat = FirstMatchSeatColour.Of(team);
            var enemy = team != AshAndIron.Game.Rules.FirstMatchRaces.PlayerTeam; var muted = enemy && !FirstMatchComfort.ClearColours; // AI-473: clear colours paint both sides fully
            rim &= !enemy; // AI-469
            if (!muted && !flash && !rim) return a.mats[seat];
            calm &= flash;
            var at = seat * 16 + (muted ? 1 : 0) + (flash ? 2 : 0) + (rim ? 4 : 0) + (calm ? 8 : 0);
            if (a.twins[at] == null)
            {
                var m = new Material(a.mats[seat]) { name = "TeamSprite " + a.name + (muted ? " muted" : "") + (flash ? " flash" : "") + (rim ? " rim" : "") + (calm ? " calm" : "") + " seat " + seat };
                m.SetFloat("_Paint", muted ? FirstMatchFightRead.EnemyPaint : 1f); m.SetFloat("_Flash", !flash ? 0f : calm ? CrowdFlash : FlashWhite); m.SetFloat("_Rim", rim ? 1f : 0f);
                a.twins[at] = m;
            }
            return a.twins[at];
        }

        // AI-397: the faded twin of a building material. It is not drawn where a unit already drew (stencil 2) and writes no stencil, so a unit behind a
        // see-through roof shows in its normal colours without the silhouette; unfaded buildings keep theirs.
        static readonly Dictionary<Material, Material> faded = new Dictionary<Material, Material>(), solid = new Dictionary<Material, Material>();
        public static Material Roof(Material current, bool seeThrough)
        {
            if (current == null) return current;
            var whole = solid.TryGetValue(current, out var w) ? w : current;
            if (!seeThrough) return whole;
            if (!whole.HasProperty("_StencilPass")) return whole;
            if (faded.TryGetValue(whole, out var glass) && glass != null) return glass;
            var seat = whole.name.IndexOf(" seat ", System.StringComparison.Ordinal);
            glass = new Material(whole) { name = seat < 0 ? whole.name + " faded" : whole.name.Insert(seat, " faded") };
            glass.SetFloat("_StencilRef", 2f); glass.SetFloat("_StencilComp", 6f); glass.SetFloat("_StencilPass", 0f);
            faded[whole] = glass; solid[glass] = whole; return glass;
        }

        // AI-319: occlusion silhouettes. Buildings (atlas and default-art structures) write stencil 1; AI-377b: trees, rocks, mines and quarries do not (OccluderSprite, TeamSprite _StencilRef 1), atlas units write 0 over their body,
        // and one extra sprite per unit (OcclusionSilhouette, order SilhouetteOrder) redraws the unit's shape in a flat seat colour wherever 1 is left, i.e. where something sorted
        // in front of it covers it. Every visible atlas unit of either seat gets it (WC3 shows enemies too; they are only drawn while visible anyway). Default-art units do not.
        public const int SilhouetteOrder = 30; public const float SilhouetteAlpha = .12f; // AI-498: only the outline marks the unit (AI-448: .65 shaded fill, read as a stain on roofs)
        public static bool OcclusionOn => Enabled && !(DevBuild && (Application.absoluteURL ?? "").Contains("occl=0"));
        public static Color SeatColour(int colour) => Seats[colour][1];
        public static Color SeatStep(int colour, int step) => Seats[colour][step]; // AI-400f: shadow, base, light for the painted effects
        public static Color PopSwatch(int team) => Color.Lerp(SeatColour(FirstMatchSeatColour.Of(team)), Color.white, .15f); // AI-377b: the POP swatch wears the seat colour
        static Material occluderMat; static Shader silShader; static readonly Material[] silMats = new Material[FirstMatchSeatColour.Slots];
        public static Material OccluderMaterial
        {
            get
            {
                if (!OcclusionOn) return null;
                if (occluderMat == null) { var sh = Resources.Load<Shader>("OccluderSprite"); if (sh != null) occluderMat = new Material(sh) { name = "OccluderSprite" }; }
                return occluderMat;
            }
        }

        static Material SilhouetteMaterial(int colour)
        {
            if (silMats[colour] != null) return silMats[colour];
            if (silShader == null) silShader = Resources.Load<Shader>("OcclusionSilhouette");
            if (silShader == null) return null;
            var m = new Material(silShader) { name = "OcclusionSilhouette " + FirstMatchSeatColour.Names[colour] };
            m.SetColor("_Colour", Seats[colour][1]); // AI-334: the saturated seat tone at .35 alpha (the lightened tone read as the Hall tan); AI-377: fill alpha .13 plus outline (shader)
            m.SetFloat("_Alpha", FirstMatchRoofFade.Compare ? .13f : SilhouetteAlpha); m.SetFloat("_Halo", FirstMatchRoofFade.Compare ? 1f : 0f);
            return silMats[colour] = m;
        }

        // Keeps the silhouette child of a unit's art in step with its sprite; show=false (hidden unit, inside a mine) switches it off.
        public static void Silhouette(Transform art, SpriteRenderer src, int team, bool show)
        {
            var t = art.Find("occlusion silhouette");
            if (!show || !OcclusionOn) { if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false); return; }
            SpriteRenderer sr;
            if (t == null)
            {
                var m = SilhouetteMaterial(FirstMatchSeatColour.Of(team)); if (m == null) return;
                var g = new GameObject("occlusion silhouette"); g.transform.SetParent(art, false);
                sr = g.AddComponent<SpriteRenderer>(); sr.sortingOrder = SilhouetteOrder; sr.sharedMaterial = m; t = g.transform;
            }
            else { if (!t.gameObject.activeSelf) t.gameObject.SetActive(true); sr = t.GetComponent<SpriteRenderer>(); }
            var mat = SilhouetteMaterial(FirstMatchSeatColour.Of(team)); if (sr.sharedMaterial != mat) sr.sharedMaterial = mat;
            sr.sprite = src.sprite; sr.flipX = src.flipX; sr.color = src.color;
        }

        // True when the atlas art is on and this unit's kind has a baked atlas (race decides the kinds that races share).
        public static bool Has(string kind, string race = "human") => Enabled && Get(kind, race) != null;

        static FrameData[] Frames(ClipData c, int facing) => facing == 0 ? c.frames.S : facing == 2 ? c.frames.N : c.frames.E;

        static Sprite SpriteAt(Atlas a, int clip, int facing, int i)
        {
            var data = a.data; var colour = a.colour; var sprites = a.sprites;
            var arr = sprites[clip] ??= new Sprite[3][];
            var set = arr[facing] ??= new Sprite[Frames(data.clips[clip], facing).Length];
            if (set[i] != null) return set[i];
            var f = Frames(data.clips[clip], facing)[i];
            // JSON y counts from the top; Unity rects from the bottom. The pivot is the cell pivot (feet) relative to the trimmed frame.
            var rect = new Rect(f.x, colour.height - f.y - f.h, f.w, f.h);
            var pivot = new Vector2((data.pivot_px[0] - f.ox) / (float)f.w, (f.h - (data.pivot_px[1] - f.oy)) / (float)f.h);
            var sp = Sprite.Create(colour, rect, pivot, Ppu, 0, SpriteMeshType.FullRect);
            sp.name = data.clips[clip].name + "-" + "SEN"[facing] + "-" + i;
            if (f.body_bbox != null && f.body_bbox.Length == 4 && f.shift != null && f.shift.Length == 2) // cell pixels, y from the top
                bodyBoxes[sp.GetHashCode()] = Rect.MinMaxRect((f.body_bbox[0] - f.shift[0] - data.pivot_px[0]) / Ppu, (data.pivot_px[1] - f.body_bbox[3] + f.shift[1]) / Ppu, (f.body_bbox[2] - f.shift[0] - data.pivot_px[0]) / Ppu, (data.pivot_px[1] - f.body_bbox[1] + f.shift[1]) / Ppu);
            return set[i] = sp;
        }

        // Frame of a clip at a time in seconds (loops or holds the last frame).
        static int FrameAt(ClipData c, float seconds)
        {
            var total = 0; foreach (var ms in c.ms) total += ms;
            var t = (int)(seconds * 1000f);
            if (c.loop) t = ((t % total) + total) % total; else if (t >= total) return c.ms.Length - 1; else if (t < 0) t = 0;
            for (var i = 0; i < c.ms.Length; i++) { if (t < c.ms[i]) return i; t -= c.ms[i]; }
            return c.ms.Length - 1;
        }

        static int StartMs(ClipData c, int frame) { var t = 0; for (var i = 0; i < frame; i++) t += c.ms[i]; return t; }

        // 0 S, 1 E, 2 N, 3 W from a ground direction (x, z) seen from the camera: screen right and screen up along the ground.
        // AI-311: hysteresis. The current axis (horizontal E/W or vertical S/N) is kept until the other axis wins the smoothed heading, and it switches at once
        // only when it wins by ClearRatio (about 25 degrees past the diagonal); a narrower win must hold HoldSeconds. Diagonals are ties and keep the facing.
        // AI-325: the gather clip by resource (0 gold, 1 wood, 2 stone): wood swings the axe, gold and stone the pickaxe. Without a known site the plain `gather` alias plays.
        public static string GatherClipName(int resource, bool siteKnown) => !siteKnown ? "gather" : resource == 1 ? "gather_wood" : "gather_mine";
        // AI-376: a constructing worker hammers (`build`), a repairing one plays `repair`; both fall back to the gather clip on an atlas without them.
        public static string WorkClipName(string order) => order == "Build" ? "build" : order == "Repair" ? "repair" : "gather";
        static int GatherClip(Atlas a, MatchUnit e)
        {
            var wood = e.order == "Gather" && e.harvestSite > 0 && e.resource == 1; var mine = e.order == "Gather" && e.harvestSite > 0;
            if (e.order == "Build" && a.build >= 0) return a.build;
            if (e.order == "Repair" && a.repair >= 0) return a.repair;
            var c = wood ? a.gatherWood : mine ? a.gatherMine : a.gather;
            return c >= 0 ? c : a.gather;
        }

        static int Facing(Camera cam, Vector2 d, Unit st, float now, bool instant)
        {
            if (d.sqrMagnitude < .0004f) return st.facing;
            var right = cam.transform.right; var fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize();
            var sx = d.x * right.x + d.y * right.z; var sy = d.x * fwd.x + d.y * fwd.z; var ax = Mathf.Abs(sx); var ay = Mathf.Abs(sy);
            var prev = st.facing; var horiz = prev == 1 || prev == 3;
            int want = prev; var clear = false;
            if (horiz) { if (ay > ax) { want = sy > 0 ? 2 : 0; clear = ay > ax * ClearRatio; } else if ((sx >= 0) != (prev == 1) && ax > ay) { want = sx >= 0 ? 1 : 3; clear = true; } }
            else if (ax > ay) { want = sx >= 0 ? 1 : 3; clear = ax > ay * ClearRatio; }
            else if (ay > ax && (sy > 0) != (prev == 2)) { want = sy > 0 ? 2 : 0; clear = true; }
            if (want == prev) { st.cand = -1; return prev; }
            if (instant || clear) { st.cand = -1; return want; }
            if (st.cand != want) { st.cand = want; st.candSince = now; return prev; }
            if (now - st.candSince >= HoldSeconds) { st.cand = -1; return want; }
            return prev;
        }

        // AI-477: a soldier with nothing to do turns to the camera, where shield, spear and bow show best. Drawing only; workers and heroes keep their facing.
        public const float RestSeconds = .5f;
        static bool Rests(MatchUnit e, bool walkShown) => !walkShown && !e.walking && e.cooldown == 0 && e.order != "Attack" && e.order != "Gather" && e.order != "Build" && e.order != "Repair"
            && !AshAndIron.Game.Rules.FirstMatchSimulation.IsWorker(e) && !AshAndIron.Game.Rules.FirstMatchRaces.IsHero(e.kind);

        static Unit State(int id, string kind, string race)
        {
            if (!units.TryGetValue(id, out var u) || u.kind != kind || u.race != race) units[id] = u = new Unit { kind = kind, race = race, atlas = Get(kind, race) };
            return u;
        }

        // Called by AshAndIronPresentation.UpdateEntity for a Footman after the default art and pose were applied.
        public static void Apply(Transform art, SpriteRenderer renderer, MatchUnit e, string race, Vector2 logical, Vector2 next, Vector2 rendered, Camera cam, CombatPose pose, float now)
        {
            var st = State(e.id, e.kind, race); var at = st.atlas; var data = at.data;
            if (cam.transparencySortMode != TransparencySortMode.CustomAxis) { cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = new Vector3(0, 0, 1); } // sort by foot Y: lower on screen = in front
            var sc = ScaleOf(at);
            if (YSort) renderer.spriteSortPoint = SpriteSortPoint.Pivot; // AI-312d: foot pivot, not the sprite centre, decides who is in front
            // AI-400d: a ship wears its own baked ripple and hull shade instead of the land ellipse, billboarded and flipped with the hull.
            if (st.shadow == null && at.ship && ShadowOf(at) != null)
            {
                var g = new GameObject("water shadow"); g.transform.SetParent(art, false);
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = ShadowOf(at); sr.sortingOrder = ShadowOrder; st.shadow = g.transform;
            }
            if (st.shadow == null)
            {
                var g = new GameObject("contact shadow"); g.transform.SetParent(art.parent, false);
                g.transform.localPosition = new Vector3(0, .03f - .18f + .18f, 0); g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = ShadowSprite(); sr.sortingOrder = ShadowOrder; st.shadow = g.transform;
            }
            if (!at.ship) st.shadow.localScale = new Vector3(.85f * sc, .85f * sc, 1f);
            // AI-311: distance actually rendered this frame (presentation positions only), for the walk phase and for holding a blocked unit still.
            var dt = Mathf.Clamp(FirstMatchMotion.FrameSeconds, 0f, .2f);
            var step = st.haveRendered ? rendered - st.lastRendered : Vector2.zero; var moved = step.magnitude;
            if (moved > 2f) moved = 0f; // teleport or reappearing unit
            st.lastRendered = rendered; st.haveRendered = true;
            var moving = moved > .003f;
            if (moving) st.lastMove = now;
            // AI-415: a unit that glides while it stands in the rules (stopped mid-step, takes a fan-out spot, walks to its work spot) walks too
            var glides = !e.walking && moved > GlideWalks * dt;
            var walkShown = (e.walking && moving) || glides || (!e.walking && st.wasWalking && now - st.lastMove < SettleSeconds);
            Vector2 dir = default; var walkDir = false;
            if (e.walking && (next - logical).sqrMagnitude > 1e-4f) { dir = next - logical; walkDir = true; }
            else if (!e.walking && moved > GlideTurns * dt) { dir = step; walkDir = true; } // AI-415: no sliding backwards
            else if (e.order == "Gather" && e.harvestSite > 0 && e.cargo == 0)
            {
                // AI-325: a working gatherer faces the tree, mine or quarry it works (the deposit cell); the target is fixed, so Facing's axis hysteresis is all it needs
                AshAndIron.Game.Rules.FirstMatchDeposits.Decode(e.harvestSite, out var gx, out var gy); dir = new Vector2(gx - logical.x, gy - logical.y);
            }
            else if ((e.order == "Build" || e.order == "Repair") && !e.walking) dir = new Vector2(e.targetX - logical.x, e.targetY - logical.y); // AI-376: face the foundation or the damaged building
            else if (e.order == "Attack" || e.cooldown > 0) dir = new Vector2(e.targetX - e.x, e.targetY - e.y);
            if (walkDir)
            {
                // heading low-pass over about HeadingTau seconds (a few cell steps); fresh heading when walking starts
                var n = dir.normalized;
                if (!st.haveHeading || !st.wasDir) st.heading = n; else st.heading = Vector2.Lerp(st.heading, n, 1f - Mathf.Exp(-dt / HeadingTau));
                st.haveHeading = true; dir = st.heading;
            }
            st.wasDir = walkDir;
            var prevFace = st.facing; var face = Facing(cam, dir, st, now, !walkDir);
            // AI-314a: a worker's short arrive/turn/depart moves at nodes and the Hall must not flip it: a new facing needs GateSeconds and GateCells of that heading first.
            if (face != prevFace && walkDir && (e.kind == "Peasant" || e.kind == "Peon" || e.kind == "Delver" || e.kind == "Grove Tender"))
            {
                if (st.gate != face) { st.gate = face; st.gateT = now; st.gateDist = 0f; }
                st.gateDist += moved;
                if (now - st.gateT < GateSeconds || st.gateDist < GateCells) face = prevFace;
            }
            else st.gate = -1;
            if (Rests(e, walkShown) && !at.ship) { st.rest += dt; if (st.rest >= RestSeconds + (e.id & 7) * .06f) face = 0; } else st.rest = 0f;
            st.facing = face;
            if (face != prevFace && FaceLog) Debug.Log("AI311_FACE id=" + e.id + " " + "SENW"[prevFace] + ">" + "SENW"[face] + " walk=" + (e.walking ? 1 : 0) + " t=" + Mathf.RoundToInt(now * 1000f));
            var side = face == 3 ? 1 : face == 1 ? 1 : face == 2 ? 2 : 0;
            int clip, frame;
            if (walkShown)
            {
                // phase advances with the distance rendered: one walk cycle is CycleCellsPerPace / Pace cells (the straight-step speed of the kind), eased in over StartRamp
                if (!st.wasWalking) { st.phase = 0f; st.walkTime = 0f; }
                st.walkTime += dt; var ramp = Mathf.Clamp01(.35f + .65f * st.walkTime / StartRamp);
                st.phase += moved * ramp / (CycleCellsPerPace / Mathf.Max(1, AshAndIron.Game.Rules.FirstMatchSimulation.Pace(e)));
                clip = at.walk; var wc = data.clips[clip]; var total = 0; foreach (var ms in wc.ms) total += ms;
                frame = FrameAt(wc, (st.phase - Mathf.Floor(st.phase)) * total / 1000f);
            }
            else if (e.walking) { clip = at.idle; frame = FrameAt(data.clips[clip], now + e.id * .21f); } // blocked in a queue: stand, do not march in place
            else if (at.gather >= 0 && (e.order == "Repair" ? at.repair >= 0 : (e.order == "Gather" || e.order == "Build") && e.cooldown == 0)) { clip = GatherClip(at, e); frame = FrameAt(data.clips[clip], now + e.id * .17f); }
            else if (e.cooldown > 0 || e.order == "Attack")
            {
                // The sim strike is the impact frame: cooldown jumps to the kind's cooldown on the hit and counts down. Clip time runs over that whole cooldown
                // (strike pose at the hit tick, recovery, then the wind-up of the next strike), so the impact frame lands on the sim strike for every kind.
                clip = at.attack; var c = data.clips[clip]; int impact = Mathf.Max(0, c.impact_frame);
                var cd = Mathf.Max(1, AshAndIron.Game.Rules.FirstMatchCombat.CooldownTicks(e.kind));
                var total = 0; foreach (var ms in c.ms) total += ms;
                var impactAt = (float)StartMs(c, impact);
                // Recovery frames after the impact stretch over the first 70 percent of the cooldown, the wind-up frames before it over the last 30 percent.
                var frac = Mathf.Clamp01((cd - e.cooldown) / (float)cd);
                var t = frac < .7f ? impactAt + (total - impactAt) * (frac / .7f) * .999f : impactAt * ((frac - .7f) / .3f) * .999f;
                frame = FrameAt(c, Mathf.Clamp(t, 0f, total - 1f) / 1000f);
            }
            else { clip = at.idle; frame = FrameAt(data.clips[clip], now + e.id * .21f); }
            st.wasWalking = walkShown;
            st.lastCooldown = e.cooldown;
            renderer.sprite = SpriteAt(at, clip, side, frame);
            renderer.sharedMaterial = UnitMaterial(at, e.team, pose.flash > 0f && !FirstMatchComfort.Calm, pose.rim, pose.dense > FirstMatchFightRead.RimOff);
            renderer.color = BodyColour(e.team, renderer.color); // AI-473
            renderer.flipX = face == 3;
            if (at.ship && st.shadow.parent == art) st.shadow.GetComponent<SpriteRenderer>().flipX = face == 3;
            art.localPosition = new Vector3(pose.dx, FootY + pose.dy, pose.dz);
            art.localScale = new Vector3(sc * pose.sx, sc * pose.sy, sc);
            if (pose.tilt != 0f) art.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, pose.tilt); // AI-476: round the foot pivot
        }

        // AI-309b: the six Human buildings (Resources/<prefix>_atlas*, <prefix>_shadow). One S frame per state: idle, c1-c3 (construction), d1/d2 (damage), rubble.
        // Footprint: the bake pivot is the centre of the ground contact (the shadow ellipse is centred on it), so it sits on the building's centre cell, FootY above the root.
        // BuildingScale (world units per 40 px, before the JSON draw_scale 0.943) is tuned so the Barracks (203 px) spans about 3.4 cells and the Hall (250 px) about 4.2.
        static readonly Dictionary<string, string> BuildingAtlases = new Dictionary<string, string> {
            { "Town Hall", "hall" }, { "Guard Tower", "tower" }, { "Barracks", "barracks" }, { "Blacksmith", "smithy" }, { "Archery Range", "range" }, { "Farm", "farm" },
            // AI-328: the seven approved Orc buildings (Art/Wave2/Orc/Buildings/Resources/orc_<name>_atlas*, orc_<name>_shadow). The ids are Orc-only.
            { "Great Hall", "orc_hall" }, { "Watch Tower", "orc_tower" }, { "War Barracks", "orc_barracks" }, { "War Forge", "orc_smithy" }, { "Hunting Grounds", "orc_range" }, { "Boar Farm", "orc_farm" }, { "Ogre Den", "orc_den" },
            // AI-332: the seven approved Dwarf buildings (Art/Wave2/Dwarf/Buildings/Resources/dwarf_<name>_atlas*). The ids are Dwarf-only.
            { "Mountain Hall", "dwarf_hall" }, { "Stone Bastion", "dwarf_bastion" }, { "Iron Barracks", "dwarf_barracks" }, { "Rune Forge", "dwarf_forge" }, { "Powder Hall", "dwarf_powder" }, { "Deep Mine", "dwarf_mine" }, { "Foundry", "dwarf_foundry" },
            // AI-339: the seven approved Elf buildings (Art/Wave2/Elf/Buildings/Resources/elf_<name>_atlas*). The ids are Elf-only.
            { "Elder Hall", "elf_hall" }, { "Blade Circle", "elf_circle" }, { "Seed Grove", "elf_tree" }, { "Living Watchtower", "elf_watch" }, { "Ranger Lodge", "elf_lodge" }, { "Leafweave Atelier", "elf_atelier" }, { "Dawn Sanctuary", "elf_sanctuary" },
            // AI-400d: the five harbours.
            { "Harbor", "harbor" }, { "War Port", "orc_harbor" }, { "Iron Dock", "dwarf_harbor" }, { "Willow Harbor", "elf_harbor" }, { "Drowned Pier", "undead_harbor" },
            // AI-364: the seven approved Undead buildings (Art/Wave2/Undead/Buildings/Resources/undead_<name>_atlas*). The ids are Undead-only.
            { "Necropolis", "undead_hall" }, { "Crypt", "undead_crypt" }, { "Graveyard", "undead_grave" }, { "Bone Spire", "undead_spire" }, { "Bone Arsenal", "undead_arsenal" }, { "Dark Sanctum", "undead_sanctum" }, { "Fleshworks", "undead_works" } };
        // AI-400b: the (race, kind) table. The entries above take their race from the prefix; the shared ids (Settlement, Wall) and Stables are listed per race.
        static readonly Dictionary<(string kind, string race), string> ByRace = BuildByRace();
        static Dictionary<(string kind, string race), string> BuildByRace()
        {
            var table = new Dictionary<(string, string), string>();
            foreach (var p in BuildingAtlases) table[(p.Key, RaceOfPrefix(p.Value))] = p.Value;
            foreach (var race in AshAndIron.Game.Rules.FirstMatchRaces.AllRaceIds)
            {
                var lead = race == "human" ? "" : race + "_";
                table[(AshAndIron.Game.Rules.FirstMatchRaces.Kind(race, AshAndIron.Game.Rules.Role.Settlement), race)] = lead + "settlement";
                table[(AshAndIron.Game.Rules.FirstMatchRaces.Kind(race, AshAndIron.Game.Rules.Role.Wall), race)] = lead + "wall";
            }
            table[("Stables", "human")] = "stables";
            return table;
        }
        // The race of an atlas file prefix: buildings are orc_, dwarf_, elf_, undead_; units orc_, dw_, el_, un_; everything else is Human.
        static string RaceOfPrefix(string n) => n.StartsWith("orc_") ? "orc" : n.StartsWith("dwarf_") || n.StartsWith("dw_") ? "dwarf" : n.StartsWith("elf_") || n.StartsWith("el_") ? "elf" : n.StartsWith("undead_") || n.StartsWith("un_") ? "undead" : "human";
        public static string BuildingPrefix(string kind, string race) => kind != null && race != null && ByRace.TryGetValue((kind, race), out var n) ? n : null;

        // AI-334: per-kind Dwarf draw scale (Deep Mine and Foundry keep BuildingScale); draw only, footprints and the sim are unchanged.
        static float DwarfScale(string kind) { switch (kind) { case "Mountain Hall": case "Iron Barracks": return .64f; case "Powder Hall": return .62f; case "Rune Forge": return .60f; case "Stone Bastion": return .62f; case "Deep Mine": return .56f; default: return ElfScale(kind); } }
        // AI-339: per-kind Elf draw scale (measured against the Human counterpart at the same camera; the Watchtower is about .8 of the Elder Hall's height and no narrower than the Guard Tower).
        static float ElfScale(string kind) { switch (kind) { case "Elder Hall": return .71f; case "Blade Circle": return .63f; case "Seed Grove": return .57f; case "Living Watchtower": return .51f; case "Ranger Lodge": return .62f; case "Leafweave Atelier": return .57f; case "Dawn Sanctuary": return .70f; default: return UndeadScale(kind); } }
        // AI-364: per-kind Undead draw scale vs the Human counterpart at BuildingScale (idle frame w x h before draw_scale): Necropolis .74 = 1.03w/.99h of the Town Hall; Crypt .68 = 1.14w/.96h of the Barracks; Graveyard .60 = 1.05w/1.43h of the Farm; Bone Spire .52 = 1.03w/1.08h of the Guard Tower; Bone Arsenal .66 = 1.13w/1.06h of the Archery Range; Dark Sanctum .62 = 1.13w/1.17h of the Blacksmith; Fleshworks .64 = 1.14w/1.16h of the Barracks.
        static float UndeadScale(string kind) { switch (kind) { case "Necropolis": return .68f; case "Crypt": return .68f; case "Graveyard": return .60f; case "Bone Spire": return .52f; case "Bone Arsenal": return .66f; case "Dark Sanctum": return .62f; case "Fleshworks": return .64f; default: return BuildingScale; } }
        // AI-377: HQ widths vs the Human Hall (250x262 at .71): Orc Great Hall 294x294 at .62 = 1.03w/.98h; Elf Elder Hall 251x277 at .71 = 1.00w/1.06h; Undead Necropolis 272x269 at .68 = 1.04w/.98h; Dwarf Hall 290x281 at .64 = 1.05w/.97h.
        public const float GreatHallScale = .62f, BuildingScale = .71f, DamageD1 = .7f, DamageD2 = .35f; // d1 below 70 percent HP, d2 below 35 percent
        static readonly Dictionary<int, (string kind, string race)> buildingIds = new Dictionary<int, (string, string)>();
        static List<(string kind, string race)> buildingKeys; // the death ghost carries one number for (kind, race)
        static List<(string kind, string race)> BuildingKeys => buildingKeys ??= new List<(string kind, string race)>(ByRace.Keys);

        // True when atlas art is on and this race's building of this kind has its atlas; otherwise (no entry or a missing file) the classic art is drawn.
        public static bool HasBuilding(string kind, string race) => Enabled && GetBuilding(kind, race) != null; // AI-328: Orc ids draw only for an Orc seat

        static int Clip(Atlas a, string name) { for (var i = 0; i < a.data.clips.Length; i++) if (a.data.clips[i].name == name) return i; return -1; }

        // Clip for the state: construction progress 0..1 while under construction (buildFrac >= 0), else the HP fraction.
        static int Stage(Atlas a, float buildFrac, float hpFrac)
        {
            var n = buildFrac >= 0f ? (buildFrac < .34f ? "c1" : buildFrac < .67f ? "c2" : "c3") : hpFrac < DamageD2 ? "d2" : hpFrac < DamageD1 ? "d1" : "idle";
            var i = Clip(a, n);
            if (i < 0 && n == "d2") i = Clip(a, "d1");
            return i < 0 ? Clip(a, "idle") : i;
        }

        public static float BuildingSc(string kind, string race) { var a = GetBuilding(kind, race); return (kind == "Great Hall" ? GreatHallScale : DwarfScale(kind)) * (a != null && a.data.draw_scale > 0f ? a.data.draw_scale : 1f); }

        // Top of the current state's sprite above the root, world units (for the structure bar).
        public static float BuildingTop(MatchUnit e, string race, float buildFrac, float hpFrac) { var a = GetBuilding(e.kind, race); var f = SpriteFrame(a, Stage(a, buildFrac, hpFrac)); return FootY + (a.data.pivot_px[1] - f.oy) / Ppu * BuildingSc(e.kind, race); }

        // AI-314: the idle sprite of a building kind for the placement ghost (null without an atlas); scale and height match ApplyBuilding.
        public static Sprite BuildingIdle(string kind, string race, bool dry = false) { var a = GetBuilding(kind, race); return a == null ? null : BuildingSprite(a, Clip(a, "idle"), dry); }

        // AI-400d: the harbour atlases carry a water strip toward the camera (cell rows 236 and down; 228 and down in the rubble). A harbour without
        // water on that side is cut above the strip, so no pool stands on grass. The camera looks north, so its side is y - 1.
        public const int StripRow = 236, RubbleStripRow = 228, DryIndex = 1000;
        public static bool DryPort(MatchState s, string kind, int x, int y) => AshAndIron.Game.Rules.FirstMatchRaces.RoleOf(kind) == AshAndIron.Game.Rules.Role.Port && !AshAndIron.Game.Rules.FirstMatchTerrain.IsWater(s, x, y - 1);
        static readonly HashSet<int> dryIds = new HashSet<int>();

        static Sprite BuildingSprite(Atlas a, int clip, bool dry)
        {
            if (!dry || !IsPortAtlas(a.name)) return SpriteAt(a, clip, 0, 0);
            a.dry ??= new Sprite[a.data.clips.Length];
            if (a.dry[clip] != null) return a.dry[clip];
            var f = a.data.clips[clip].frames.S[0];
            var h = Mathf.Min(f.h, (a.data.clips[clip].name == "rubble" ? RubbleStripRow : StripRow) - f.oy);
            var sp = Sprite.Create(a.colour, new Rect(f.x, a.colour.height - f.y - h, f.w, h), new Vector2((a.data.pivot_px[0] - f.ox) / (float)f.w, (h - (a.data.pivot_px[1] - f.oy)) / (float)h), Ppu, 0, SpriteMeshType.FullRect);
            sp.name = a.data.clips[clip].name + "-S-dry";
            return a.dry[clip] = sp;
        }
        public static Sprite UnitIdle(string kind, string race = "human") { var a = Get(kind, race); return a == null ? null : SpriteAt(a, a.idle, 0, 0); }
        public static float FootHeight => FootY;

        static FrameData SpriteFrame(Atlas a, int clip) => a.data.clips[clip].frames.S[0];

        // Fire placement for a drawn building: half width, half height and the centre height above the root, world units; false for a default-art building.
        public static bool BuildingExtent(int id, string kind, out float hw, out float hh, out float cy)
        {
            hw = hh = cy = 0f;
            if (!buildingIds.TryGetValue(id, out var k) || k.kind != kind) return false;
            var a = GetBuilding(kind, k.race); var f = SpriteFrame(a, Clip(a, "idle")); var sc = BuildingSc(kind, k.race) / Ppu;
            hw = f.w * .5f * sc; hh = f.h * .5f * sc; cy = FootY + (a.data.pivot_px[1] - f.oy - f.h * .5f) * sc;
            return true;
        }

        // Called by AshAndIronPresentation.UpdateEntity for a drawn Human building after the default art and pose were applied.
        public static void ApplyBuilding(Transform art, SpriteRenderer renderer, MatchUnit e, string race, float buildFrac, float hpFrac, Camera cam, CombatPose pose, bool dry = false)
        {
            var at = GetBuilding(e.kind, race); buildingIds[e.id] = (e.kind, race);
            if (dry) dryIds.Add(e.id); else dryIds.Remove(e.id);
            if (cam.transparencySortMode != TransparencySortMode.CustomAxis) { cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = new Vector3(0, 0, 1); }
            renderer.sprite = BuildingSprite(at, Stage(at, buildFrac, hpFrac), dry);
            renderer.sharedMaterial = at.mats[FirstMatchSeatColour.Of(e.team)]; renderer.flipX = false;
            if (YSort) { renderer.sortingOrder = FirstMatchEnvArt.YOrder; renderer.spriteSortPoint = SpriteSortPoint.Pivot; } // AI-312d: same order as units and trees, sorted by the foot
            var sc = BuildingSc(e.kind, race);
            // AI-400b: a wall's pivot is its cell centre, so a unit in the same row ties with it; a hair away from the camera lets the unit win.
            var back = AshAndIron.Game.Rules.FirstMatchRaces.IsWall(e.kind) ? .02f : 0f;
            art.localPosition = new Vector3(pose.dx, FootY + pose.dy, pose.dz + back);
            art.localScale = new Vector3(sc * pose.sx, sc * pose.sy, sc);
            var sh = art.Find("atlas building shadow");
            if (sh == null && at.data.shadow != null)
            {
                var g = new GameObject("atlas building shadow"); sh = g.transform; sh.SetParent(art, false);
                g.AddComponent<SpriteRenderer>().sprite = ShadowOf(at);
            }
            if (sh != null) sh.GetComponent<SpriteRenderer>().sortingOrder = YSort ? FirstMatchEnvArt.ShadowOrder - 1 : renderer.sortingOrder - 1;
            var old = art.parent.Find("structure contact shadow"); if (old != null && old.gameObject.activeSelf) old.gameObject.SetActive(false); // the default ground blob would double the baked shadow
            DressSite(art, renderer, e, at, FirstMatchSeatColour.Of(e.team), buildFrac, dry); // AI-440
            if (AshAndIron.Game.Rules.FirstMatchRaces.IsWall(e.kind)) DressWall(art, renderer, e, at, buildFrac, hpFrac); // AI-400g
        }

        // AI-400g: the piece for the neighbours, then cracks and darkening by health (never alpha: walls do not fade, AI-448).
        static readonly Dictionary<Sprite, Sprite> plainWalls = new Dictionary<Sprite, Sprite>();
        static void DressWall(Transform art, SpriteRenderer renderer, MatchUnit e, Atlas a, float buildFrac, float hpFrac)
        {
            var clip = Stage(a, buildFrac, hpFrac);
            var mask = FirstMatchWallPieces.Mask(e.team, e.x, e.y);
            if (buildFrac < 0f) renderer.sprite = WallSprite(a, clip, mask);
            else JoinWallSite(art, renderer, a, mask, SiteStage(buildFrac)); // AI-487, on top of the AI-440 dressing
            var level = buildFrac >= 0f ? 0 : FirstMatchWallPieces.DamageLevel(hpFrac);
            renderer.color *= FirstMatchWallPieces.DamageTint(level);
            var t = art.Find("wall cracks");
            if (t == null)
            {
                if (level == 0) return;
                t = new GameObject("wall cracks").transform; t.SetParent(art, false); t.localPosition = new Vector3(0, 0, -.005f);
                t.gameObject.AddComponent<SpriteRenderer>().spriteSortPoint = SpriteSortPoint.Pivot;
            }
            var sr = t.GetComponent<SpriteRenderer>(); sr.enabled = level > 0; sr.sprite = FirstMatchWallPieces.Cracks(level, Ppu); sr.sortingOrder = renderer.sortingOrder;
        }

        // The north-south curtain is its own baked clip; a post piece drops an arm by drawing less of the frame (36 px round the post, the pivot stays put).
        const int PostHalf = 18;
        static Sprite WallSprite(Atlas a, int clip, int mask)
        {
            var plain = SpriteAt(a, clip, 0, 0);
            var cut = (FirstMatchWallPieces.CutWest(mask) ? 1 : 0) | (FirstMatchWallPieces.CutEast(mask) ? 2 : 0);
            var ns = FirstMatchWallPieces.Curtain(mask) ? Clip(a, "ns_" + a.data.clips[clip].name) : -1;
            if (ns >= 0) { var curtain = SpriteAt(a, ns, 0, 0); plainWalls[curtain] = plain; return curtain; }
            if (cut == 0) return plain;
            a.cuts ??= new Dictionary<(int, int), Sprite>();
            if (!a.cuts.TryGetValue((clip, cut), out var sprite) || sprite == null)
            {
                var f = a.data.clips[clip].frames.S[0]; var centre = a.data.pivot_px[0] - f.ox;
                var x0 = (cut & 1) != 0 ? Mathf.Max(0, centre - PostHalf) : 0; var x1 = (cut & 2) != 0 ? Mathf.Min(f.w, centre + PostHalf) : f.w;
                sprite = Sprite.Create(a.colour, new Rect(f.x + x0, a.colour.height - f.y - f.h, x1 - x0, f.h), new Vector2((centre - x0) / (float)(x1 - x0), (f.h - (a.data.pivot_px[1] - f.oy)) / (float)f.h), Ppu, 0, SpriteMeshType.FullRect);
                sprite.name = a.data.clips[clip].name + "-S-cut" + cut;
                a.cuts[(clip, cut)] = sprite;
            }
            plainWalls[sprite] = plain; return sprite;
        }
        // AI-487: a site joins its neighbours too, so a line under construction reads as one low wall. Between a north and a south neighbour it is the
        // baked curtain made lower (its walk moved down, its end face cut by as much); any other site loses the arms that lead nowhere, and one with a
        // wall to the north also reaches up to it. Taps keep the area of the stage picture the site had before.
        static readonly float[] WallSiteHeight = { .2f, .45f, .72f }; // share of the finished wall height, per stage
        const int CurtainDepth = 57; // atlas rows one cell takes going north
        // Going north the height barely shows, so a low curtain alone would pass for a finished one: it is earth-dim, a timber tie lies across every cell,
        // and until the last stage only its two faces stand (the middle, TrenchHalf rows each side of the pivot column, is open ground).
        static readonly Color[] WallSiteTint = { new Color(.66f, .55f, .43f), new Color(.8f, .71f, .6f), new Color(.93f, .89f, .83f) };
        const int TrenchHalf = 8;
        public const string WallRailName = "wall rail", WallLinkRailName = "wall link rail", WallTieName = "wall tie";
        public const string WallFaceName = "wall face", WallLinkName = "wall link";
        // Rows r0..r1 of a frame (atlas cell rows), x0..x1 of its width, drawn `drop` rows lower with the pivot left on the cell.
        static Sprite Slice(Atlas a, Sprite whole, int pivotX, int pivotY, int ox, int oy, int r0, int r1, int drop, int x0, int x1)
        {
            var key = (whole, r0 * 1000 + r1, drop, x0, x1);
            a.slices ??= new Dictionary<(Sprite, int, int, int, int), Sprite>(); // on the atlas, so they go when it does
            if (a.slices.TryGetValue(key, out var made) && made != null) return made;
            var rect = whole.rect; // the frame inside the atlas, bottom-left origin
            made = Sprite.Create(whole.texture, new Rect(rect.x + x0, rect.y + rect.height - (r1 - oy), x1 - x0, r1 - r0),
                new Vector2((pivotX - ox - x0) / (float)(x1 - x0), (r1 + drop - pivotY) / (float)(r1 - r0)), Ppu, 0, SpriteMeshType.FullRect);
            made.name = whole.name + "-site" + r0 + "-" + drop;
            return a.slices[key] = made;
        }
        static void JoinWallSite(Transform art, SpriteRenderer renderer, Atlas a, int mask, int stage)
        {
            var root = art.Find(SiteName); if (root == null) return;
            var tap = PlainWall(renderer.sprite); var px = a.data.pivot_px[0]; var py = a.data.pivot_px[1];
            var outline = root.Find("outline").GetComponent<SpriteRenderer>();
            var idle = Clip(a, "idle"); var ns = Clip(a, "ns_idle");
            HidePart(root, WallFaceName); HidePart(root, WallLinkName); HidePart(root, WallRailName); HidePart(root, WallLinkRailName); HidePart(root, WallTieName);
            var tint = WallSiteTint[stage]; var cx = 0;
            Sprite curtain = null; var f = default(FrameData); var drop = 0;
            if (ns >= 0)
            {
                curtain = SpriteAt(a, ns, 0, 0); f = SpriteFrame(a, ns);
                drop = Mathf.RoundToInt((py - f.oy - CurtainDepth * .5f) * (1f - WallSiteHeight[stage]));
                cx = px - f.ox;
            }
            // rows r0..r0+rows of the walk, lowered: whole in the last stage, else its two edges with the middle open
            Sprite Walk(int rows, bool east) => stage == 2 ? Slice(a, curtain, px, py, f.ox, f.oy, f.oy, f.oy + rows, drop, 0, f.w)
                : Slice(a, curtain, px, py, f.ox, f.oy, f.oy, f.oy + rows, drop, east ? cx + TrenchHalf : 0, east ? f.w : cx - TrenchHalf);
            void Put(string name, Sprite sprite, float z) => SitePart(root, name, sprite, renderer.sharedMaterial, new Vector3(0, 0, z), Vector2.one, renderer).color = tint;
            if (curtain != null && FirstMatchWallPieces.Curtain(mask))
            {
                outline.sprite = curtain;
                renderer.sprite = Walk(CurtainDepth, false); renderer.color = tint;
                if (stage < 2) Put(WallRailName, Walk(CurtainDepth, true), 0f);
                Put(WallFaceName, Slice(a, curtain, px, py, f.ox, f.oy, f.oy + CurtainDepth + drop, f.oy + f.h, 0, 0, f.w), 0f);
                var kit = SiteKit();
                if (kit != null)
                {
                    var beam = SpriteAt(kit, Clip(kit, "beam"), 0, 0); var middle = (py - (f.oy + CurtainDepth * .5f + drop)) / Ppu;
                    SitePart(root, WallTieName, beam, kit.mats[0], new Vector3((f.w * .5f - cx) / Ppu, middle - beam.bounds.center.y, -.001f), new Vector2(f.w / Ppu / beam.bounds.size.x, 1f), renderer);
                }
                plainWalls[renderer.sprite] = tap;
                return;
            }
            outline.sprite = WallSprite(a, idle, mask);
            if (curtain != null && (mask & FirstMatchWallPieces.North) != 0) // the north half of the lowered walk, behind the post
            {
                Put(WallLinkName, Walk(CurtainDepth / 2, false), .002f);
                if (stage < 2) Put(WallLinkRailName, Walk(CurtainDepth / 2, true), .002f);
            }
            var cut = (FirstMatchWallPieces.CutWest(mask) ? 1 : 0) | (FirstMatchWallPieces.CutEast(mask) ? 2 : 0);
            if (cut == 0) return;
            var whole = renderer.sprite; var w = (int)whole.rect.width; var h = (int)whole.rect.height;
            // the stage picture and the lower part of the finished one share the frame's left edge; their pivot says where the cell is
            var centre = Mathf.RoundToInt(whole.pivot.x); var x0 = (cut & 1) != 0 ? Mathf.Max(0, centre - PostHalf) : 0; var x1 = (cut & 2) != 0 ? Mathf.Min(w, centre + PostHalf) : w;
            var top = py - (h - Mathf.RoundToInt(whole.pivot.y));
            renderer.sprite = Slice(a, whole, px, py, px - centre, top, top, top + h, 0, x0, x1);
            plainWalls[renderer.sprite] = tap;
        }

        // The whole piece behind a joined one: taps use it, so a wall's tap area does not change with its neighbours.
        public static Sprite PlainWall(Sprite drawn) => drawn != null && plainWalls.TryGetValue(drawn, out var p) && p != null ? p : drawn;
        // The placement ghost's piece for the line being drawn (null without an atlas).
        public static Sprite WallIdle(string kind, string race, int mask) { var a = GetBuilding(kind, race); return a == null ? null : WallSprite(a, Clip(a, "idle"), mask); }

        static Sprite ShadowOf(Atlas a)
        {
            if (a.shadowSprite != null) return a.shadowSprite;
            var s = a.data.shadow; if (s == null) return null; var tex = Resources.Load<Texture2D>(a.name + "_shadow"); if (tex == null) return null;
            a.shadow = tex;
            return a.shadowSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2((a.data.pivot_px[0] - s.ox) / (float)s.w, (s.h - (a.data.pivot_px[1] - s.oy)) / (float)s.h), Ppu, 0, SpriteMeshType.FullRect);
        }

        // Destroyed building: true when this id was drawn from an atlas (then the ghost shows the last damage state, then the rubble).
        public static bool TryBuildingDeath(int id, string kind, out int index, out float scale)
        {
            index = 0; scale = 1f;
            if (!Enabled || !buildingIds.TryGetValue(id, out var k) || k.kind != kind) return false;
            buildingIds.Remove(id); index = BuildingKeys.IndexOf(k) + (dryIds.Contains(id) ? DryIndex : 0); scale = BuildingSc(k.kind, k.race); return true;
        }

        public static void PaintBuildingGhost(SpriteRenderer sr, int index, int team, bool rubble)
        {
            var dry = index >= DryIndex; if (dry) index -= DryIndex;
            var key = BuildingKeys[Mathf.Clamp(index, 0, BuildingKeys.Count - 1)]; var a = GetBuilding(key.kind, key.race); var c = Clip(a, rubble ? "rubble" : "d2"); if (c < 0) c = Clip(a, "d1"); if (c < 0) c = Clip(a, "idle");
            sr.sprite = BuildingSprite(a, c, dry); sr.sharedMaterial = a.mats[FirstMatchSeatColour.Of(team)]; sr.flipX = false;
        }

        // AI-302f: HUD portrait = the idle south frame 0 drawn through the seat's mask material into a small cached render texture (whole figure, aspect kept).
        static readonly Dictionary<(string, int), RenderTexture> portraits = new Dictionary<(string, int), RenderTexture>();
        public static Texture Portrait(string kind, int team, string race = "human") => Portrait(Get(kind, race), team);
        public static Texture BuildingPortrait(string kind, string race, int team)
        {
            var name = BuildingPrefix(kind, race); // a picture made before is kept when the atlas is let go
            return name != null && portraits.TryGetValue((name, FirstMatchSeatColour.Of(team)), out var rt) && rt != null && rt.IsCreated() ? rt : Portrait(GetBuilding(kind, race), team);
        }
        static Texture Portrait(Atlas a, int team)
        {
            if (a == null) return null;
            var key = (a.name, FirstMatchSeatColour.Of(team));
            if (portraits.TryGetValue(key, out var rt) && rt != null && rt.IsCreated()) return rt;
            var sp = SpriteAt(a, a.idle, 0, 0); var r = sp.textureRect;
            r.height -= Mathf.Max(0, HeadTop(a) - a.data.clips[a.idle].frames.S[0].oy); // AI-477: a long weapon is cut off above the head, the soldier stays large in his picture
            const int N = 64;
            rt = new RenderTexture(N, N, 0, RenderTextureFormat.ARGB32) { name = "ai302f-portrait " + a.name, filterMode = FilterMode.Bilinear };
            var prev = RenderTexture.active; RenderTexture.active = rt;
            GL.Clear(false, true, new Color(0, 0, 0, 0));
            GL.PushMatrix(); GL.LoadPixelMatrix(0, N, N, 0);
            var k = Mathf.Min((N - 2f) / r.width, (N - 2f) / r.height); var w = r.width * k; var h = r.height * k;
            // GL.LoadPixelMatrix with a flipped y puts texture-up at screen-up for Graphics.DrawTexture; the source rect is normalised, origin bottom-left.
            Graphics.DrawTexture(new Rect((N - w) * .5f, (N - h) * .5f, w, h), a.colour, new Rect(r.x / a.colour.width, r.y / a.colour.height, r.width / a.colour.width, r.height / a.colour.height), 0, 0, 0, 0, Color.white, a.mats[FirstMatchSeatColour.Of(team)]);
            GL.PopMatrix(); RenderTexture.active = prev;
            return portraits[key] = rt;
        }

        // Top of the tallest idle frame above the foot pivot, world units at Scale (for the hit point bar).
        // The widest idle picture of a kind over its facings, in cells: a ship seen broadside.
        public static float IdleWidth(string kind, string race) { var a = Get(kind, race); if (a == null) return 0f; var f = a.data.clips[a.idle].frames; return Mathf.Max(f.S[0].w, f.E[0].w, f.N[0].w) / Ppu * ScaleOf(a); }
        public static float BarTop(string kind, string race = "human") { var a = Get(kind, race); return a == null ? 1.4f : (a.data.pivot_px[1] - HeadTop(a)) / Ppu * ScaleOf(a); }
        // AI-477: the body of a drawn frame without its weapon (the bake's body box, shield included), in the sprite's own units around the foot pivot.
        static readonly Dictionary<int, Rect> bodyBoxes = new Dictionary<int, Rect>(); // by number: a sprite as the key would keep a released atlas in memory
        public static bool BodyBox(Sprite sprite, out Rect box) { box = default; return sprite != null && bodyBoxes.TryGetValue(sprite.GetHashCode(), out box); }
        // AI-477: the top row of the idle picture, or just over the head when a weapon stands far above it (the body box of the bake leaves the weapon out).
        public const int LongWeaponPx = 24, OverHeadPx = 6;
        static int HeadTop(Atlas a)
        {
            var f = a.data.clips[a.idle].frames.S[0];
            if (f.body_bbox == null || f.body_bbox.Length != 4) return f.oy;
            var head = f.body_bbox[1] - (f.shift != null && f.shift.Length == 2 ? f.shift[1] : 0);
            return head - f.oy > LongWeaponPx ? head - OverHeadPx : f.oy;
        }

        // AI-469: a unit drawn smaller in a crowd falls at that size, it does not grow as it dies.
        public static void Shrunk(int id, float by) { if (units.TryGetValue(id, out var u)) u.shrink = by; }

        // Death ghost: the death clip on the same seat material. Returns false when the atlas is off or the unit has no state.
        public static bool TryDeath(int id, string kind, out int facing, out int index, out float scale)
        {
            facing = 0; index = 0; scale = 1f;
            if (!Enabled || !units.TryGetValue(id, out var u) || u.kind != kind) return false; // only units drawn with the atlas get its death clip
            facing = u.facing; index = UnitKeys.IndexOf(u.atlas.name); scale = ScaleOf(u.atlas) * u.shrink;
            units.Remove(id);
            return true;
        }

        public static void PaintDeath(SpriteRenderer sr, int index, int facing, int team, float seconds)
        {
            var name = UnitKeys[Mathf.Clamp(index, 0, UnitKeys.Count - 1)]; var a = Load(name, name, false); var c = a.data.clips[a.death];
            sr.sprite = SpriteAt(a, a.death, facing == 1 || facing == 3 ? 1 : facing == 2 ? 2 : 0, FrameAt(c, seconds));
            sr.sharedMaterial = UnitMaterial(a, team, false);
            sr.flipX = facing == 3;
        }

        // ?artstats=1 logs texture memory and frame counters every 5 s so an OFF and an ON run can be compared (browser reads the console).
        public static void Frame()
        {
            Read(true); // AI-400d: the queued harbour and ship atlases
            if (nextLog == 0) nextLog = (Application.absoluteURL ?? "").Contains("artstats=1") ? Time.realtimeSinceStartup + 5f : float.MaxValue;
            if (Time.realtimeSinceStartup < nextLog) return;
            nextLog = Time.realtimeSinceStartup + 5f;
            Debug.Log("AI302B_STATS t=" + Mathf.RoundToInt(Time.realtimeSinceStartup) + " texmem=" + Texture.currentTextureMemory + " texdesired=" + Texture.desiredTextureMemory
                + " gcmem=" + GC.GetTotalMemory(false) + " atlas=" + (enabled ? 1 : 0) + " units=" + units.Count);
        }
    }
}
