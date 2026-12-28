using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-440: what a painted construction site shows besides its stage art, so the player can tell whose building it is and what it will be.
    // The finished picture stands faintly behind the site, from the second stage its lower part stands solid (the low walls), and a timber scaffold
    // as high as the finished building carries a flag and a rope of pennons in the seat colour. The same kit (Resources/sitekit_atlas, baked by
    // art/site/build_sitekit.py) serves every race and footprint: only the post and beam are stretched. Presentation only; no extra building art.
    public static partial class FirstMatchAtlasArt
    {
        public const string SiteName = "site dressing", SiteSuffix = "-site";
        public const float SiteGhostAlpha = .34f, SiteBackZ = .004f, SiteFrontZ = -.003f;
        static readonly float[] WallsUpTo = { 0f, .42f, .68f };   // share of the finished height that stands solid, per stage
        static readonly float[] PostsUpTo = { .4f, .68f, 1f };    // scaffold height as a share of the finished height, per stage
        const float PostInset = 7f, FlagScale = 1.2f, WallFlagScale = .55f;

        static Atlas siteKit;
        static Atlas SiteKit()
        {
            if (siteKit != null && siteKit.colour != null && siteKit.mats[0] != null) return siteKit;
            var colour = Resources.Load<Texture2D>("sitekit_atlas"); var mask = Resources.Load<Texture2D>("sitekit_atlas_mask"); var json = Resources.Load<TextAsset>("sitekit_atlas");
            if (colour == null || mask == null || json == null) return null;
            var a = new Atlas { name = "sitekit", colour = colour, mask = mask, data = JsonUtility.FromJson<AtlasData>(json.text) };
            a.sprites = new Sprite[a.data.clips.Length][][];
            for (var s = 0; s < FirstMatchSeatColour.Slots; s++)
            {
                var m = new Material(shader) { name = "TeamSprite sitekit seat " + s };
                m.SetTexture("_MainTex", colour); m.SetTexture("_MaskTex", mask);
                m.SetColor("_Shadow", Seats[s][0]); m.SetColor("_Base", Seats[s][1]); m.SetColor("_Light", Seats[s][2]); m.SetFloat("_Dark", DarkSeat(s) ? 1f : 0f); m.SetFloat("_StencilRef", 1f);
                a.mats[s] = m;
            }
            return siteKit = a;
        }

        // 0, 1, 2 for the clips c1, c2, c3.
        static int SiteStage(float buildFrac) => buildFrac < .34f ? 0 : buildFrac < .67f ? 1 : 2;

        // The finished picture's lower part, up to WallsUpTo of its height; null in the first stage (the footing art stands there).
        static Sprite SiteWalls(Atlas a, int stage, bool dry)
        {
            if (stage <= 0) return null;
            dry &= IsPortAtlas(a.name);
            a.walls ??= new Sprite[4];
            var slot = (stage - 1) * 2 + (dry ? 1 : 0);
            if (a.walls[slot] != null) return a.walls[slot];
            var idle = Clip(a, "idle"); var f = SpriteFrame(a, idle); var pivot = a.data.pivot_px;
            var bottom = dry ? Mathf.Min(f.oy + f.h, StripRow) : f.oy + f.h;
            var top = Mathf.Max(f.oy, pivot[1] - Mathf.RoundToInt((pivot[1] - f.oy) * WallsUpTo[stage]));
            var h = Mathf.Max(1, bottom - top);
            var rect = new Rect(f.x, a.colour.height - f.y - (bottom - f.oy), f.w, h);
            var sp = Sprite.Create(a.colour, rect, new Vector2((pivot[0] - f.ox) / (float)f.w, (bottom - pivot[1]) / (float)h), Ppu, 0, SpriteMeshType.FullRect);
            sp.name = "c" + (stage + 1) + "-S" + SiteSuffix;
            return a.walls[slot] = sp;
        }

        static SpriteRenderer SitePart(Transform root, string name, Sprite sprite, Material material, Vector3 at, Vector2 scale, SpriteRenderer like)
        {
            var t = root.Find(name);
            if (t == null) { var g = new GameObject(name); t = g.transform; t.SetParent(root, false); g.AddComponent<SpriteRenderer>(); }
            var r = t.GetComponent<SpriteRenderer>();
            r.sprite = sprite; r.sharedMaterial = material; r.sortingOrder = like.sortingOrder; r.spriteSortPoint = like.spriteSortPoint; r.color = Color.white;
            t.localPosition = at; t.localScale = new Vector3(scale.x, scale.y, 1f);
            t.gameObject.SetActive(true);
            return r;
        }

        static void HidePart(Transform root, string name) { var t = root.Find(name); if (t != null) t.gameObject.SetActive(false); }

        // Called by ApplyBuilding: dresses a site (buildFrac >= 0) and hides the dressing on anything else.
        static void DressSite(Transform art, SpriteRenderer renderer, MatchUnit e, Atlas a, int seat, float buildFrac, bool dry)
        {
            var root = art.Find(SiteName);
            var kit = buildFrac >= 0f ? SiteKit() : null;
            if (kit == null) { if (root != null) root.gameObject.SetActive(false); return; }
            if (root == null) { root = new GameObject(SiteName).transform; root.SetParent(art, false); }
            root.gameObject.SetActive(true);

            var stage = SiteStage(buildFrac);
            var walls = SiteWalls(a, stage, dry); if (walls != null) renderer.sprite = walls;
            var idle = Clip(a, "idle"); var f = SpriteFrame(a, idle); var pivot = a.data.pivot_px;
            SitePart(root, "outline", BuildingSprite(a, idle, dry), Roof(a.mats[seat], true), new Vector3(0, 0, SiteBackZ), Vector2.one, renderer).color = new Color(1, 1, 1, SiteGhostAlpha);

            float height = (pivot[1] - f.oy) / Ppu, left = (f.ox - pivot[0] + PostInset) / Ppu, right = (f.ox + f.w - pivot[0] - PostInset) / Ppu;
            float width = right - left, mid = (left + right) * .5f;
            var mat = kit.mats[seat];
            Sprite Piece(string clip) => SpriteAt(kit, Clip(kit, clip), 0, 0);
            var wall = AshAndIron.Game.Rules.FirstMatchRaces.IsWall(e.kind);
            var flag = Piece("flag");
            if (wall)
            {   // a wall line is many small sites side by side: only the segment being worked carries a flag
                HidePart(root, "post left"); HidePart(root, "post right"); HidePart(root, "beam"); HidePart(root, "rail"); HidePart(root, "rope");
                if (e.work > 0) SitePart(root, "flag", flag, mat, new Vector3(left, 0, SiteFrontZ), Vector2.one * WallFlagScale, renderer); else HidePart(root, "flag");
                return;
            }
            var post = Piece("post"); var beam = Piece("beam"); var rope = Piece("bunting");
            var postHeight = height * PostsUpTo[stage];
            var stretch = new Vector2(1f, postHeight / post.bounds.max.y);
            SitePart(root, "post left", post, mat, new Vector3(left, 0, SiteFrontZ), stretch, renderer);
            SitePart(root, "post right", post, mat, new Vector3(right, 0, SiteFrontZ), stretch, renderer);
            var deck = new Vector2((width + 2f * PostInset / Ppu) / beam.bounds.size.x, 1f);
            if (stage > 0) SitePart(root, "beam", beam, mat, new Vector3(mid, height * WallsUpTo[stage], SiteFrontZ * 1.1f), deck, renderer); else HidePart(root, "beam");
            if (stage == 2) SitePart(root, "rail", beam, mat, new Vector3(mid, postHeight - beam.bounds.size.y, SiteFrontZ * 1.1f), deck, renderer); else HidePart(root, "rail");
            var size = Mathf.Min(FlagScale, Mathf.Min(height / flag.bounds.max.y, width * .5f / flag.bounds.size.x));   // a narrow tower gets a smaller one
            SitePart(root, "flag", flag, mat, new Vector3(left, Mathf.Max(0f, postHeight - flag.bounds.max.y * size), SiteFrontZ * 1.2f), Vector2.one * size, renderer);
            var front = Mathf.Min(0f, (pivot[1] - Mathf.Min(f.oy + f.h, dry ? StripRow : f.oy + f.h)) / Ppu);
            SitePart(root, "rope", rope, mat, new Vector3(mid, front, SiteFrontZ * 1.3f), new Vector2(width / rope.bounds.size.x, 1f), renderer);
        }
    }
}
