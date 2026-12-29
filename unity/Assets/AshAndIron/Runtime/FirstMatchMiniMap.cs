using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-431: the colours of every minimap, one texel a cell. Land in sight wears its terrain colour, explored land the same colour dimmer,
    // unexplored land a slate mist that no terrain has. Pure; the fog grid is the seat's own, so nothing else can be read from the picture.
    public static class FirstMatchMiniMap
    {
        public const float OutOfSight = .74f; // AI-462: was .62, too dark on a phone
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

        // AI-462: the small minimap shows the explored part larger. A window is a part of the map in cells (x, y of the lower left corner,
        // row 0 at the bottom) with the map's own shape, so the box never changes. It is made of the seat's explored cells and of marks the seat
        // already knows, never of anything else, so the crop says nothing about the enemy. A zero window means the whole map.
        public static readonly float[] Steps = { .3f, .35f, .4f, .5f, .6f, .7f, .8f, .9f, 1f };
        public const int MinCells = 20, Pad = 1;

        // The box around the explored cells and the known marks; width 0 when there is none.
        public static RectInt Known(int[] fog, int width, int height, IReadOnlyList<Vector2Int> marks = null)
        {
            int x0 = width, y0 = height, x1 = -1, y1 = -1;
            void Take(int x, int y) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (fog != null && fog.Length == width * height)
                for (int i = 0; i < fog.Length; i++) if (fog[i] > 0) Take(i % width, i / width);
            if (x1 < 0) return new RectInt(0, 0, 0, 0); // nothing explored yet (a session before its first frame)
            if (marks != null) foreach (var m in marks) Take(Mathf.Clamp(m.x, 0, width - 1), Mathf.Clamp(m.y, 0, height - 1));
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        // Calm steps: a window that is a part of the map never gets smaller, and it stays where it is while it still holds everything known.
        // AI-510: the whole map is the exception. When only a zoomed out camera made it whole, it closes in again as the camera does, so one
        // look from far out does not cost the larger explored part for the rest of the match. AI-496: `view` is the
        // part of the map on the screen, in the same cell-edge coordinates; it is held too. A window that must move, moves no farther than it has to.
        public static Rect Window(Rect previous, RectInt known, int width, int height, Rect view = default)
        {
            var whole = new Rect(0, 0, width, height);
            if (known.width <= 0 || known.height <= 0) return whole;
            float left = Mathf.Max(0, known.xMin - Pad), right = Mathf.Min(width, known.xMax + Pad);
            float low = Mathf.Max(0, known.yMin - Pad), high = Mathf.Min(height, known.yMax + Pad);
            if (view.width > 0 && view.height > 0)
            {
                left = Mathf.Min(left, Mathf.Clamp(view.xMin, 0, width)); right = Mathf.Max(right, Mathf.Clamp(view.xMax, 0, width));
                low = Mathf.Min(low, Mathf.Clamp(view.yMin, 0, height)); high = Mathf.Max(high, Mathf.Clamp(view.yMax, 0, height));
            }
            float before = previous.width > 0 && previous.width < width ? previous.width / width : 0f, scale = 1f;
            foreach (float s in Steps)
                if (s >= before - .001f && width * s >= right - left - .01f && height * s >= high - low - .01f && width * s >= MinCells && height * s >= MinCells) { scale = s; break; }
            float w = width * scale, h = height * scale;
            if (Mathf.Abs(previous.width - w) < .01f && previous.x <= left + .01f && previous.xMax >= right - .01f && previous.y <= low + .01f && previous.yMax >= high - .01f) return previous;
            // the first window is centred on the known part; later ones keep their middle and give way only as far as needed
            var middle = previous.width > 0 ? previous.center : new Vector2((left + right) * .5f, (low + high) * .5f);
            return new Rect(Mathf.Clamp(Mathf.Clamp(middle.x - w * .5f, right - w, left), 0, width - w), Mathf.Clamp(Mathf.Clamp(middle.y - h * .5f, high - h, low), 0, height - h), w, h);
        }

        // Cell (x, y) is centred on world (x, y) and covers half a cell to each side. map is the drawn rect in GUI coordinates (y down).
        public static Vector2 ToMap(Rect map, Rect window, float x, float y) =>
            new Vector2(map.x + (x + .5f - window.x) / window.width * map.width, map.y + (1 - (y + .5f - window.y) / window.height) * map.height);

        // The world point under a point of the drawn map; the frame around the map reads as its edge.
        public static Vector2 ToWorld(Rect map, Rect window, Vector2 p) => new Vector2(
            window.x + Mathf.Clamp01((p.x - map.x) / map.width) * window.width - .5f,
            window.y + Mathf.Clamp01(1 - (p.y - map.y) / map.height) * window.height - .5f);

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
