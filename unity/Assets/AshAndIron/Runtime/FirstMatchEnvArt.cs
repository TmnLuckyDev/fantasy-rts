using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-312d: the approved environment props (Art/Wave2/Env: trees, rocks, sites, decor) drawn only behind ?art=atlas. Presentation only: it reads the map and the
    // match state (exhausted deposits, building cells) and never writes logical cell coordinates. Plain colour atlases (no team mask), one baked shadow ellipse per
    // variant. Scale follows the buildings (BuildingScale times the JSON draw_scale); the pivot is the ground contact, placed on the cell centre.
    // Y-sort: atlas units, buildings and props share sorting order YOrder and sort along the camera axis by their foot pivot (FirstMatchAtlasArt.YSort).
    public sealed partial class FirstMatchEnvArt
    {
        public enum Kind { Tree, Rock, Mine, Quarry, Decor, Landmark }
        public const int YOrder = 10, ShadowOrder = 6, DecorOrder = 3, DecorShadowOrder = 2;
        public const float GroundY = .24f; // the unit foot height: root .18 plus FootY .06

        [Serializable] class FrameData { public int x, y, w, h, ox, oy; }
        [Serializable] class ShadowEllipse { public float rx_px, ry_px, dy_px; }
        [Serializable] class Variant { public string name; public FrameData[] frames; public int[] ms; public bool loop; public ShadowEllipse shadow; public bool default_set; }
        [Serializable] class SheetShadow { public int w, h; }
        [Serializable] class SheetData { public float draw_scale; public int[] pivot_px; public SheetShadow shadow; public Variant[] variants; }

        sealed class Sheet
        {
            public Texture2D colour, shadowTex; public SheetData data; public string[] names; public Sprite[][] sprites; public Sprite[] shadows; public List<int> defaults = new List<int>();
            public int Index(string n) { for (var i = 0; i < data.variants.Length; i++) if (data.variants[i].name == n) return i; return -1; }
        }

        sealed class Prop
        {
            public Kind kind; public int cx, cy, resource = -1, variant, frame; public Sheet sheet; public SpriteRenderer body, shadow; public bool depleted, blocked, hidden, mirror;
            public int stump; // decor stump variant shown on a felled tree
            public float tint = 1f; // AI-456: ridge stones differ a little in light
            public bool filler; public FirstMatchGroundDetail.Stone stone; public int seed; // AI-468: a stone's second cell and its shape as far as known
            public RectInt covers; // AI-468: a landmark piece: every cell its picture lies over
        }

        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        static bool tried, available;
        readonly List<Prop> props = new List<Prop>();
        readonly Camera camera;
        readonly Transform parent;
        int observeCount;
        public int Count => props.Count;

        public readonly HashSet<Vector2Int> known = new HashSet<Vector2Int>();
        public FirstMatchEnvArt(Camera camera, Transform parent) { this.camera = camera; this.parent = parent; }

        // True when the atlas art is on and the four env sheets loaded; a missing file keeps the default props.
        public static bool Available
        {
            get
            {
                if (!FirstMatchAtlasArt.Enabled) return false;
                if (tried) return available;
                tried = true;
                available = Load("trees") != null && Load("rocks") != null && Load("sites") != null && Load("decor") != null;
                if (!available) Debug.LogWarning("AI312D env atlas art unavailable; keeping the default props.");
                return available;
            }
        }

        static Sheet Load(string name)
        {
            if (sheets.TryGetValue(name, out var s)) return s;
            var colour = Resources.Load<Texture2D>(name + "_atlas"); var json = Resources.Load<TextAsset>(name + "_atlas"); var shadow = Resources.Load<Texture2D>(name + "_shadow");
            if (colour == null || json == null || shadow == null) return sheets[name] = null;
            s = new Sheet { colour = colour, shadowTex = shadow, data = JsonUtility.FromJson<SheetData>(json.text) };
            s.sprites = new Sprite[s.data.variants.Length][]; s.shadows = new Sprite[s.data.variants.Length];
            for (var i = 0; i < s.data.variants.Length; i++) { s.sprites[i] = new Sprite[s.data.variants[i].frames.Length]; if (s.data.variants[i].default_set) s.defaults.Add(i); }
            Debug.Log("AI312D_ENV_LOADED sheet=" + name + " atlas=" + colour.width + "x" + colour.height + " variants=" + s.data.variants.Length + " default=" + s.defaults.Count);
            return sheets[name] = s;
        }

        static float Upp(Sheet s) => FirstMatchAtlasArt.BuildingScale * (s.data.draw_scale > 0f ? s.data.draw_scale : 1f); // world scale of one sprite (the sprite is cut at 40 px per unit)

        static Sprite SpriteOf(Sheet s, int v, int f)
        {
            if (s.sprites[v][f] != null) return s.sprites[v][f];
            var fr = s.data.variants[v].frames[f]; var p = s.data.pivot_px;
            var rect = new Rect(fr.x, s.colour.height - fr.y - fr.h, fr.w, fr.h); // JSON y counts from the top
            var sp = Sprite.Create(s.colour, rect, new Vector2((p[0] - fr.ox) / (float)fr.w, (fr.h - (p[1] - fr.oy)) / (float)fr.h), FirstMatchAtlasArt.Ppu, 0, SpriteMeshType.FullRect);
            sp.name = s.data.variants[v].name + "-" + f;
            return s.sprites[v][f] = sp;
        }

        static Sprite ShadowOf(Sheet s, int v)
        {
            if (s.shadows[v] != null) return s.shadows[v];
            var t = s.shadowTex; return s.shadows[v] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), t.width); // one unit wide; scaled to the variant ellipse
        }

        // AI-537: the first frame of one piece of scenery, for a mission's finds. False without the painted art.
        public static bool Still(string sheet, string variant, out Sprite sprite, out float scale)
        {
            sprite = null; scale = 1f;
            var s = Available ? Load(sheet) : null; int v = s == null ? -1 : s.Index(variant);
            if (v < 0) return false;
            sprite = SpriteOf(s, v, 0); scale = Upp(s);
            return true;
        }

        // AI-078: the picture of a deposit for the selection panel: 0 gold mine, 1 tree, 2 quarry.
        public static bool Icon(int resource, out Texture texture, out Rect uv)
        {
            texture = null; uv = default;
            var s = Load(resource == 1 ? "trees" : "sites"); if (s == null) return false;
            int v = resource == 1 ? s.defaults[0] : s.Index(resource == 0 ? "mine_idle" : "quarry_idle"); if (v < 0) return false;
            var f = s.data.variants[v].frames[0]; texture = s.colour;
            uv = new Rect(f.x / (float)s.colour.width, (s.colour.height - f.y - f.h) / (float)s.colour.height, f.w / (float)s.colour.width, f.h / (float)s.colour.height);
            return true;
        }

        public static int Hash(int x, int y, int salt)
        {
            unchecked { var h = x * 73856093 ^ y * 19349663 ^ salt * 83492791; h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return h & 0x7fffffff; }
        }

        // Adds one prop on the cell centre (x, y may be fractional for the First Land forest clumps). Variant by a deterministic hash of the tile position.
        public void Add(Kind kind, float x, float y)
        {
            var cx = Mathf.RoundToInt(x); var cy = Mathf.RoundToInt(y); var hx = Mathf.RoundToInt(x * 8f); var hy = Mathf.RoundToInt(y * 8f);
            var p = new Prop { kind = kind, cx = cx, cy = cy };
            switch (kind)
            {
                case Kind.Tree: p.sheet = Load("trees"); p.variant = p.sheet.defaults[Hash(hx, hy, 1) % p.sheet.defaults.Count]; p.resource = 1; p.stump = Hash(hx, hy, 5) & 1; p.mirror = (Hash(hx, hy, 6) & 1) != 0; break; // tree_autumn is not in the default set
                case Kind.Rock: p.sheet = Load("rocks"); p.variant = Hash(hx, hy, 2) % p.sheet.data.variants.Length; break;
                case Kind.Mine: p.sheet = Load("sites"); p.variant = p.sheet.Index("mine_idle"); p.resource = 0; break;
                case Kind.Quarry: p.sheet = Load("sites"); p.variant = p.sheet.Index("quarry_idle"); p.resource = 2; break;
                default: p.sheet = Load("decor"); break; // the caller sets the variant through AddDecor
            }
            Build(p, x, y, kind == Kind.Decor ? DecorOrder : YOrder);
        }

        // AI-456: one stone of a ridge as FirstMatchGroundDetail.Ridge places it. It is seen with its own rock cell; a filler has no shadow.
        public void AddStone(FirstMatchGroundDetail.Stone stone, int seed = 0)
        {
            var sheet = Load("rocks");
            var p = new Prop { kind = Kind.Rock, cx = stone.cx, cy = stone.cy, sheet = sheet, variant = RockVariant(sheet, stone), tint = stone.tint, mirror = stone.mirror,
                filler = stone.filler, stone = stone, seed = seed };
            Build(p, stone.x, stone.z, YOrder, !stone.filler);
            Size(p, stone);
        }

        static int RockVariant(Sheet sheet, FirstMatchGroundDetail.Stone stone) => Mathf.Max(0, sheet.Index(stone.variant == 0 ? "rock_s" : stone.variant == 1 ? "rock_m" : "rock_l"));
        static void Size(Prop p, FirstMatchGroundDetail.Stone stone)
        {
            var scale = Upp(p.sheet);
            p.body.transform.localScale = new Vector3(scale * stone.width, scale * stone.height, scale);
        }

        // AI-468: a stone beside open land is drawn as if that land were rock until the seat has explored it.
        void Reshape(Prop p, int[] visibility, int w, int h)
        {
            var stone = FirstMatchGroundDetail.AsKnown(p.stone, p.seed, visibility, w, h); // AI-478: the grid goes down, no delegate per refresh
            var variant = RockVariant(p.sheet, stone);
            if (variant != p.variant) { p.variant = variant; p.body.sprite = SpriteOf(p.sheet, variant, 0); if (p.shadow != null) ApplyShadow(p); }
            p.body.transform.position = new Vector3(stone.x, GroundY, stone.z);
            Size(p, stone);
        }

        // AI-465: the map's landmark, when the atlas art has it. A standing piece sorts and hides units like a tree; a flat one lies under them.
        public void AddLandmark(FirstMatchLandmarks.Landmark landmark)
        {
            var sheet = Load("landmarks"); if (sheet == null || landmark == null) return;
            foreach (var piece in landmark.pieces)
            {
                var variant = sheet.Index(piece.art); if (variant < 0) continue;
                var p = new Prop { kind = Kind.Landmark, cx = piece.seen.x, cy = piece.seen.y, sheet = sheet, variant = variant, mirror = piece.mirror };
                Build(p, piece.x, piece.z, piece.Flat ? DecorOrder : YOrder, !piece.Flat);
                if (!piece.Flat && !FirstMatchRoofFade.Compare && FirstMatchAtlasArt.OccluderMaterial != null) p.body.sharedMaterial = FirstMatchAtlasArt.OccluderMaterial;
                p.covers = Covered(p.body, piece.x, piece.z);
            }
        }

        // AI-468: the cells that a picture's frame lies over on screen, as the camera (pitched PitchDegrees) shows the ground.
        const float PitchDegrees = 68f;
        public static RectInt Covered(SpriteRenderer body, float x, float z)
        {
            var sprite = body.sprite; var scale = body.transform.localScale.x; var sin = Mathf.Sin(PitchDegrees * Mathf.Deg2Rad);
            float left = -sprite.pivot.x / sprite.pixelsPerUnit * scale, right = (sprite.rect.width - sprite.pivot.x) / sprite.pixelsPerUnit * scale;
            if (body.flipX) (left, right) = (-right, -left);
            float low = -sprite.pivot.y / sprite.pixelsPerUnit * scale, high = (sprite.rect.height - sprite.pivot.y) / sprite.pixelsPerUnit * scale;
            int x0 = Mathf.FloorToInt(x + left + .5f), x1 = Mathf.FloorToInt(x + right + .5f), z0 = Mathf.FloorToInt(z + low / sin + .5f), z1 = Mathf.FloorToInt(z + high / sin + .5f);
            return new RectInt(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        }

        // Low decor on empty grass (never a fence, crate or barrel: those are not scatter). Weighted: bushes and tufts most, flowers some, stones rare.
        static readonly string[] DecorPick = { "bush_a", "bush_b", "tuft_a", "tuft_a", "tuft_b", "tuft_b", "tuft_b", "flower_cream", "flower_yellow", "flower_violet", "stones" };

        public void AddDecor(float x, float y, int h)
        {
            var sheet = Load("decor"); var p = new Prop { kind = Kind.Decor, cx = Mathf.RoundToInt(x), cy = Mathf.RoundToInt(y), sheet = sheet, variant = sheet.Index(DecorPick[(h >> 4) % DecorPick.Length]) };
            // AI-478: the spot was chosen by looking two cells round for rock, water and road, so it is drawn only once all of those are explored
            p.covers = new RectInt(p.cx - DecorLook, p.cy - DecorLook, 2 * DecorLook + 1, 2 * DecorLook + 1);
            Build(p, x, y, DecorOrder);
        }
        public const int DecorLook = 2; // as far as DecorSpots looks

        // AI-468: a prop with no shadow of its own gets none, instead of one that is made and destroyed at once; a map start makes thousands.
        void Build(Prop p, float x, float y, int order, bool shadowed = true)
        {
            var names = p.sheet.names ??= new string[p.sheet.data.variants.Length];
            var go = new GameObject(names[p.variant] ??= p.sheet.data.variants[p.variant].name + " env prop");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(x, GroundY, y), camera.transform.rotation);
            var sc = Upp(p.sheet); go.transform.localScale = Vector3.one * sc;
            p.body = go.AddComponent<SpriteRenderer>(); p.body.sprite = SpriteOf(p.sheet, p.variant, 0); p.body.sortingOrder = order; p.body.enabled = false; p.body.flipX = p.mirror;
            // AI-448: painted trees and rocks hide units, so they write the occlusion stencil like buildings do (AI-377b had removed it for the halo the
            // outline shader drew around units in front; that halo is gone). Mines, quarries and flat decor do not.
            if ((p.kind == Kind.Tree || p.kind == Kind.Rock) && !FirstMatchRoofFade.Compare && FirstMatchAtlasArt.OccluderMaterial != null) p.body.sharedMaterial = FirstMatchAtlasArt.OccluderMaterial;
            if (FirstMatchAtlasArt.YSort) p.body.spriteSortPoint = SpriteSortPoint.Pivot; // sort by the foot, not the sprite centre
            if (shadowed)
            {
                var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false);
                p.shadow = sh.AddComponent<SpriteRenderer>(); p.shadow.sortingOrder = order == YOrder ? ShadowOrder : DecorShadowOrder; p.shadow.enabled = false;
                ApplyShadow(p);
            }
            props.Add(p);
        }

        static void ApplyShadow(Prop p)
        {
            var v = p.sheet.data.variants[p.variant]; var e = v.shadow; var sh = p.shadow;
            sh.sprite = ShadowOf(p.sheet, p.variant);
            // The shadow sits on the pivot (dy_px down in image space), sized to the variant ellipse; the parent is already scaled by Upp, the sprite is 40 px per unit.
            sh.transform.localPosition = new Vector3(0, -e.dy_px / FirstMatchAtlasArt.Ppu, 0);
            sh.transform.localScale = new Vector3(2f * e.rx_px / FirstMatchAtlasArt.Ppu, 2f * e.ry_px / FirstMatchAtlasArt.Ppu, 1f);
        }

        // Fog and visibility: shown when the cell is explored (or the fog is off) and no building covers the decor; dimmed when only remembered.
        // AI-446: `known` cells (the own start mine and quarry) show their mine or quarry as remembered while still unexplored.
        public static readonly Color Remembered = new Color(.65f, .69f, .67f); // AI-462: props out of sight, as light as the fog over the ground
        public FirstMatchGroundDetail.Layer Ground; // AI-468: the flat detail follows the same fog

        public void Refresh(int[] visibility, int w, int h)
        {
            Ground?.Show(visibility, w, h, known);
            foreach (var p in props)
            {
                var s = visibility == null ? 2 : FirstMatchVisibility.At(visibility, w, h, p.cx, p.cy);
                if (s == 0 && (p.kind == Kind.Mine || p.kind == Kind.Quarry) && known.Contains(new Vector2Int(p.cx, p.cy))) s = 1;
                var on = s != 0 && !p.blocked;
                if (on && p.filler) on = FirstMatchGroundDetail.Explored(visibility, w, h, p.stone.ox, p.stone.oy); // AI-468: a joint shows that both cells are rock
                if (on && (p.kind == Kind.Landmark || p.kind == Kind.Decor))
                    for (var y = p.covers.yMin; y < p.covers.yMax && on; y++) for (var x = p.covers.xMin; x < p.covers.xMax && on; x++) on = FirstMatchGroundDetail.Explored(visibility, w, h, x, y);
                if (on && p.stone.open != 0) Reshape(p, visibility, w, h);
                var c = s == 2 ? Color.white : Remembered;
                p.body.enabled = on; p.body.color = new Color(c.r * p.tint, c.g * p.tint, c.b * p.tint, c.a);
                if (p.shadow != null) { p.shadow.enabled = on; p.shadow.color = c; }
            }
        }

        // Sim-tick hook (reads the state only): exhausted mines, quarries and trees take their depleted sprite; decor steps out of building footprints. Every 10th tick.
        // Returns true when any prop changed (the caller refreshes the fog tint).
        public bool Observe(MatchState s, bool seenOnly = false)
        {
            if (s == null || ++observeCount % 10 != 1) return false;
            var changed = false;
            foreach (var p in props)
            {
                if (p.resource >= 0)
                {
                    // AI-446: a mine or quarry emptied out of sight keeps its full look until the seat sees it again
                    var gone = FirstMatchDeposits.Exhausted(s, p.resource, p.cx, p.cy) && (p.depleted || p.kind == Kind.Tree || FirstMatchTerrain.Fog(s, p.cx, p.cy) == 2);
                    if (gone != p.depleted) { p.depleted = gone; Reskin(p); changed = true; }
                }
                else if (p.kind == Kind.Decor)
                {
                    var near = false;
                    foreach (var b in s.buildings) if (Mathf.Abs(b.x - p.cx) <= 3 && Mathf.Abs(b.y - p.cy) <= 3 && (!seenOnly || b.team == 0 || FirstMatchTerrain.Fog(s, b.x, b.y) == 2)) { near = true; break; } // AI-251
                    if (near != p.blocked) { p.blocked = near; changed = true; }
                }
            }
            return changed;
        }

        void Reskin(Prop p)
        {
            switch (p.kind)
            {
                case Kind.Mine: p.variant = p.sheet.Index(p.depleted ? "mine_depleted" : "mine_idle"); p.frame = 0; break;
                case Kind.Quarry: p.variant = p.sheet.Index(p.depleted ? "quarry_depleted" : "quarry_idle"); break;
                case Kind.Tree: // a felled tree leaves a stump (decor sheet); a regrown one (a new match on the same world) returns to its tree
                    p.sheet = Load(p.depleted ? "decor" : "trees");
                    p.variant = p.depleted ? p.sheet.Index(p.stump == 0 ? "stump_a" : "stump_b") : p.sheet.defaults[Hash(p.cx * 8, p.cy * 8, 1) % p.sheet.defaults.Count];
                    break;
            }
            p.body.sprite = SpriteOf(p.sheet, p.variant, 0); ApplyShadow(p);
            if (p.kind != Kind.Tree) return;
            p.body.sortingOrder = YOrder; p.body.transform.localScale = Vector3.one * Upp(p.sheet);
        }

        // Per frame: the mine's two-frame glow loop (400 ms each) at the bake's timings.
        public void Tick(float seconds)
        {
            foreach (var p in props)
            {
                if (p.kind != Kind.Mine || p.depleted || !p.body.enabled) continue;
                var v = p.sheet.data.variants[p.variant]; if (v.ms.Length < 2 || !v.loop) continue; // AI-325: the mine is one still frame now, no glow loop
                var total = 0; foreach (var ms in v.ms) total += ms;
                var t = ((int)(seconds * 1000f) + p.cx * 137) % total; var f = 0; while (f < v.ms.Length - 1 && t >= v.ms[f]) { t -= v.ms[f]; f++; }
                if (f != p.frame) { p.frame = f; p.body.sprite = SpriteOf(p.sheet, p.variant, f); }
            }
        }

        // Test and capture hooks: counts per kind and state.
        public string Summary()
        {
            int tree = 0, rock = 0, mine = 0, quarry = 0, decor = 0, stump = 0, depleted = 0;
            foreach (var p in props) { switch (p.kind) { case Kind.Tree: if (p.depleted) stump++; else tree++; break; case Kind.Rock: rock++; break; case Kind.Mine: mine++; break; case Kind.Quarry: quarry++; break; default: decor++; break; } if (p.depleted && p.kind != Kind.Tree) depleted++; }
            return "tree=" + tree + " stump=" + stump + " rock=" + rock + " mine=" + mine + " quarry=" + quarry + " depleted=" + depleted + " decor=" + decor;
        }
    }
}
