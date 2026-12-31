using System.Collections.Generic;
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
                AddMapProp(map.PropAt(i), false);
        }

        // AI-581: a mission dresses its battlefield with pictures only. These placements
        // are never map records, even when they use art sized for blocking map landmarks.
        public void AddMissionProps(string missionId, string mapId)
        {
            if (!MissionScenery.TryGetValue((missionId, mapId), out var pieces)) return;
            foreach (var piece in pieces) AddMapProp(piece, true);
        }

        static MapProp At(string art, int x, int y, bool mirror = false) => new MapProp(art, x, y, mirror);

        static readonly Dictionary<(string mission, string map), MapProp[]> MissionScenery =
            new Dictionary<(string mission, string map), MapProp[]>
        {
            // Fish racks and reeds, the sunken road camp, and the fire at the eastern post.
            [("c1-02", "c1-reedmarsh")] = new[]
            {
                At("fence_b", 8, 38), At("fence_b", 9, 38), At("barrel", 10, 39),
                At("tuft_b", 11, 40), At("tuft_b", 12, 39, true), At("tuft_a", 13, 40),
                At("tent_small", 29, 26), At("campfire", 30, 25), At("tuft_b", 32, 29),
                At("house_c", 33, 28), At("tent_large", 53, 38, true), At("campfire", 53, 36),
                At("crate", 57, 39)
            },
            // Bess's roadside stores, the toll shed and the raiders' gate camp.
            [("c1-03", FirstMatchSettings.AshfordOriginal)] = new[]
            {
                At("cart_closed", 38, 35), At("barrel", 39, 34),
                At("house_b", 38, 3), At("crate", 40, 5),
                At("tent_large", 63, 24), At("campfire", 66, 24),
                At("tent_small", 73, 24, true), At("pen_front", 76, 25), At("barrel", 77, 25)
            },
            // The late watch at the crossing and the wagon stranded on the south bank.
            [("c1-04", "twinmere-basin")] = new[]
            {
                At("tent_large", 63, 44), At("tent_small", 63, 42, true),
                At("campfire", 65, 43), At("barrel", 65, 46),
                At("cart_closed", 64, 34), At("crate", 65, 35)
            },
            // Empty bedrolls and the one pot left by the fire.
            [("c1-05", "pinewatch-vale")] = new[]
            {
                At("tent_large", 32, 19), At("tent_small", 35, 13, true), At("barrel", 36, 14),
                At("tent_small", 64, 33), At("tent_large", 70, 34, true),
                At("campfire", 65, 32), At("barrel", 66, 33)
            },
            // Side panels dress the cells and the lower cages. The mission owns the movable gates.
            [("c1-06", "c1-delve")] = new[]
            {
                At("pen_side", 4, 27), At("pen_side", 6, 27, true),
                At("pen_front", 5, 22), At("pen_side", 6, 22),
                At("pen_side", 48, 18), At("pen_front", 49, 21), At("pen_front", 50, 21),
                At("pen_side", 52, 19, true), At("pen_front", 53, 18)
            },
            // The ferry shed and ore stores beside the three target buildings.
            [("c1-07", "c1-narrows")] = new[]
            {
                At("house_b", 22, 23), At("barrel", 25, 23), At("crate", 25, 20),
                At("cart_closed", 67, 13), At("crate", 70, 16),
                At("barrel", 68, 24), At("crate", 69, 25),
                At("cart_closed", 66, 37, true), At("barrel", 67, 36)
            },
            // Supplies at Oda's bell, the shrine camp, and the approach to Corven's toll fort.
            [("c1-08", "ironbreak-pass")] = new[]
            {
                At("barrel", 23, 12), At("crate", 23, 11), At("fence_b", 20, 10),
                At("tent_small", 83, 51), At("campfire", 84, 50),
                At("house_c", 60, 17), At("barrel", 60, 19),
                At("arch_n", 136, 54), At("tent_leader", 126, 62),
                At("pen_front", 132, 62), At("crate", 138, 55)
            },
        };

        void AddMapProp(MapProp piece, bool mission)
        {
            if (!MapProps.TryGet(piece.Art, out var size)) return;
            float x = piece.X + (size.Width - 1) * .5f, z = piece.Y + (size.Height - 1) * .3f;
            var p = new Prop { kind = Kind.Landmark, cx = piece.X + (size.Width - 1) / 2, cy = piece.Y, mirror = piece.Mirror };
            if (FarmHouse(piece.Art))
            {
                AddHouse(p, piece.Art, x, z);
                if (mission && p.body != null) p.covers = Covered(p.body, x, z);
                return;
            }
            if (!TryPicture(piece.Art, out p.sheet, out p.variant)) return;
            var low = Low(piece.Art);
            Build(p, x, z, low ? DecorOrder : YOrder, !low);
            if (mission) p.covers = Covered(p.body, x, z);
            else if (size.Blocks && size.Height > 1 && FirstMatchAtlasArt.OccluderMaterial != null)
                p.body.sharedMaterial = FirstMatchAtlasArt.OccluderMaterial;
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
