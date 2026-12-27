using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-465: one landmark on every map, to recognise a place at once and steer by. Presentation only: a fixed table read by the map's id, so both
    // seats and every reload see the same picture, and nothing about the match can show through it. A standing piece has its foot only on cells that
    // are already impassable (water, rock, forest); a flat piece lies on the ground under the units. Pictures: the "landmarks" atlas, baked like the
    // other scenery (art/landmarks). Each piece is seen with its own cell, like a tree. ?art=classic never builds any of it.
    public static class FirstMatchLandmarks
    {
        public readonly struct Piece
        {
            public readonly string art;
            public readonly float x, z;          // where the picture's foot is, in cells
            public readonly RectInt foot;        // the cells a standing piece stands on; empty for a flat piece
            public readonly Vector2Int seen;     // the cell whose fog the piece follows
            public readonly bool mirror;
            public bool Flat => foot.width == 0;

            public Piece(string art, float x, float z, RectInt foot, bool mirror = false)
            { this.art = art; this.x = x; this.z = z; this.foot = foot; this.mirror = mirror; seen = new Vector2Int(Mathf.RoundToInt(x), Mathf.RoundToInt(z)); }
        }

        public sealed class Landmark
        {
            public readonly string name;
            public readonly Piece[] pieces;
            public readonly RectInt cleared;     // trees and ridge stones that would hide the foot are not drawn in these (impassable) cells
            public Landmark(string name, RectInt cleared, params Piece[] pieces) { this.name = name; this.cleared = cleared; this.pieces = pieces; }
        }

        static Piece Stand(string art, float x, float z, int fx, int fy, int w = 1, int h = 1, bool mirror = false) => new Piece(art, x, z, new RectInt(fx, fy, w, h), mirror);
        static Piece Lie(string art, float x, float z, bool mirror = false) => new Piece(art, x, z, default, mirror);

        static readonly Dictionary<string, Landmark> All = new Dictionary<string, Landmark>
        {
            // the middle of the river, halfway between the two crossings
            [FirstMatchSettings.AshfordOriginal] = new Landmark("The sunken mill wheel", default,
                Stand("wheel", 43.5f, 19.35f, 43, 19, 2, 2)),
            // the middle of the map is the river through the middle meadow: one stone still stands in the water, six lie flat on the banks
            [FirstMatchSettings.AshfordExpanded] = new Landmark("The seven stones", default,
                Stand("stone_up", 87.5f, 43.4f, 87, 43, 2, 2),
                Lie("slab_a", 84.2f, 42.2f), Lie("slab_b", 83.3f, 38.5f), Lie("slab_c", 85.6f, 35.6f),
                Lie("slab_c", 89.4f, 35.6f, true), Lie("slab_b", 91.7f, 38.5f, true), Lie("slab_a", 90.8f, 42.2f, true)),
            // deep in the wood that lies as far from one hall as from the other
            [FirstMatchSettings.PinewatchVale] = new Landmark("The white pine", new RectInt(50, 36, 3, 2),
                Stand("pine", 51f, 36.6f, 50, 36, 3, 2)),
            // across the side passage north-west of the middle, from the rock mass to the long ridge
            [FirstMatchSettings.IronbreakPass] = new Landmark("The broken chain", new RectInt(64, 49, 2, 2),
                Stand("chain_w", 64.7f, 49.7f, 64, 50, 2, 1), Stand("chain_e", 70.4f, 49.7f, 70, 50, 2, 1),
                Lie("chain_floor", 67.65f, 49.35f)),
            // in the north-west mere, near its east shore
            [FirstMatchSettings.TwinmereBasin] = new Landmark("The drowned bell tower", default,
                Stand("tower", 73f, 56.2f, 72, 56, 3, 2)),
            // a ruined gate: the broken arch stands seen from the front on the rock north of the middle pass, a low broken pier on the rock south
            // of it, and what fell lies flat on the track; nothing standing is drawn over walkable ground
            [FirstMatchSettings.FirstLand] = new Landmark("The broken arch", new RectInt(17, 8, 2, 2),
                Stand("arch_s", 17.5f, 8.8f, 17, 9, 2, 1), Stand("arch_n", 17.5f, 14.8f, 17, 15, 2, 1),
                Lie("arch_rubble", 17.6f, 12.3f)),
        };

        public static Landmark Of(string mapId) => All.TryGetValue(mapId ?? FirstMatchSettings.FirstLand, out var l) ? l : null;

        public static bool Clears(string mapId, int x, int y) { var l = Of(mapId); return l != null && l.cleared.Contains(new Vector2Int(x, y)); }
    }
}
