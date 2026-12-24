using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-431: the colours of every minimap, one texel a cell. Land in sight wears its terrain colour, explored land the same colour dimmer,
    // unexplored land a slate mist that no terrain has. Pure; the fog grid is the seat's own, so nothing else can be read from the picture.
    public static class FirstMatchMiniMap
    {
        public const float OutOfSight = .62f;
        public static readonly Color32 Mist = new Color32(36, 40, 58, 255), MistFleck = new Color32(40, 44, 63, 255);

        public static Color32 Land(MapTile tile)
        {
            switch (tile)
            {
                case MapTile.Water: return new Color32(62, 130, 180, 255);
                case MapTile.Road: return new Color32(190, 160, 102, 255);
                case MapTile.Bridge: return new Color32(156, 110, 64, 255);
                case MapTile.Forest: return new Color32(52, 104, 46, 255);
                case MapTile.Rock: return new Color32(142, 136, 122, 255);
                case MapTile.Mine: case MapTile.Quarry: return new Color32(140, 126, 76, 255); // AI-439: dull, under the armies
                default: return new Color32(100, 148, 66, 255);
            }
        }

        // The terrain colours of the match's map, row 0 at the bottom like the texture and the fog grid.
        public static Color32[] Terrain(MatchState state, int width, int height)
        {
            var map = FirstMatchTerrain.Of(state)?.Map;
            var land = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                land[y * width + x] = Land(map != null ? map.TileAt(x, y) : FirstMatchTerrain.IsPassable(state, x, y) ? MapTile.Grass : MapTile.Rock);
            return land;
        }

        public static void Compose(Color32[] land, int[] fog, int width, Color32[] into)
        {
            bool known = fog != null && fog.Length == land.Length;
            for (int i = 0; i < land.Length; i++)
            {
                int seen = known ? fog[i] : 0; var c = land[i];
                if (seen == 2) into[i] = c;
                else if (seen == 1) into[i] = new Color32((byte)(c.r * OutOfSight), (byte)(c.g * OutOfSight), (byte)(c.b * OutOfSight), 255);
                else into[i] = ((i % width / 2 + i / width / 2 * 3) & 3) == 0 ? MistFleck : Mist;
            }
        }
    }
}
