using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-521: the scenery a campaign map names (MapProps): houses, the bell tower, fences, stores and small growth, all from art the game already
    // has. A piece is seen with its own cell, like a tree. Skirmish maps name none. ?art=classic draws none of it.
    public sealed partial class FirstMatchEnvArt
    {
        static bool Low(string art) => art.StartsWith("tuft") || art.StartsWith("flower") || art.StartsWith("slab") || art == "stones" || art == "arch_rubble" || art == "chain_floor";

        public void AddMapProps(FirstMatchMapData map)
        {
            for (var i = 0; i < map.PropCount; i++)
            {
                var piece = map.PropAt(i);
                if (!MapProps.TryGet(piece.Art, out var size)) continue;
                float x = piece.X + (size.Width - 1) * .5f, z = piece.Y + (size.Height - 1) * .3f;
                var p = new Prop { kind = Kind.Landmark, cx = piece.X + (size.Width - 1) / 2, cy = piece.Y, mirror = piece.Mirror };
                if (FarmHouse(piece.Art)) { AddHouse(p, piece.Art, x, z); continue; }
                if (!TryPicture(piece.Art, out p.sheet, out p.variant)) continue;
                var low = Low(piece.Art);
                Build(p, x, z, low ? DecorOrder : YOrder, !low);
                if (size.Blocks && size.Height > 1 && FirstMatchAtlasArt.OccluderMaterial != null) p.body.sharedMaterial = FirstMatchAtlasArt.OccluderMaterial;
            }
        }

        // AI-541: the three abandoned houses made of the Farm's pictures; every other name is a picture in one of the sheets.
        static bool FarmHouse(string art) => art == "house" || art == "house_burnt" || art == "house_ruin";

        static bool TryPicture(string art, out Sheet sheet, out int variant)
        {
            foreach (var name in PropSheets)
            {
                sheet = Load(name); variant = sheet == null ? -1 : sheet.Index(art);
                if (variant >= 0) return true;
            }
            sheet = null; variant = -1; return false;
        }
        static readonly string[] PropSheets = { "landmarks", "decor", "campaign" };

        public static bool HasMapProp(string art) => FarmHouse(art) ? FirstMatchAtlasArt.SceneryHouse(art, out _, out _, out _, out _) : TryPicture(art, out _, out _);

        void AddHouse(Prop p, string art, float x, float z)
        {
            if (!FirstMatchAtlasArt.SceneryHouse(art, out var sprite, out var material, out var scale, out var shadow)) return;
            var go = new GameObject(art + " env prop");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(x, GroundY, z), camera.transform.rotation);
            go.transform.localScale = Vector3.one * scale;
            p.body = go.AddComponent<SpriteRenderer>(); p.body.sprite = sprite; p.body.sharedMaterial = material; p.body.flipX = p.mirror; p.body.enabled = false;
            p.body.sortingOrder = art == "house_ruin" ? DecorOrder : YOrder; p.tint = .93f;
            if (FirstMatchAtlasArt.YSort) p.body.spriteSortPoint = SpriteSortPoint.Pivot;
            if (shadow != null && art != "house_ruin")
            {
                var sh = new GameObject("shadow"); sh.transform.SetParent(go.transform, false);
                p.shadow = sh.AddComponent<SpriteRenderer>(); p.shadow.sprite = shadow; p.shadow.sortingOrder = ShadowOrder; p.shadow.enabled = false;
            }
            props.Add(p);
        }
    }
}
