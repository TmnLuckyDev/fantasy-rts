using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-443: pure parts of the tidier phone HUD: the portrait tiles of a mixed selection, the "hold to save" hint and the
    // mark on ground nobody can reach. Presentation only: reads the match, never writes a rule or a saved field.
    public static class FirstMatchHudTidy
    {
        // ---- the mixed selection: one row of framed portraits with counts, the total beside it, "+N" for the kinds that do not fit ----
        public const float TileMin = 27f, TileMax = 34f, TileGap = 2f;
        public static float TotalWidth(int font) => Mathf.Max(40f, 2.7f * font); // the word "units"
        public struct Kind { public string Name; public int Count; public bool Combat; }
        public struct Tiles { public int Shown, Hidden; public bool More; public float Width, Height; public Rect Area, Total, Hint; }

        public static Tiles PlanTiles(HudLayout h, int kinds)
        {
            int font = FirstMatchHud.FontUnits(h.Scale);
            float line = font * 1.15f + 2.2f, totalW = TotalWidth(font);
            var t = new Tiles();
            t.Area = new Rect(h.Selection.x + 4, h.Selection.y + 3, h.Selection.width - 8, h.Selection.height - 4);
            t.Height = Mathf.Max(20f, t.Area.height - line);
            t.Hint = new Rect(t.Area.x + 2, t.Area.y + t.Height, t.Area.width - 4, t.Area.height - t.Height);
            float room = t.Area.width - totalW;
            int fit = Mathf.Max(1, Mathf.FloorToInt((room + TileGap) / (TileMin + TileGap)));
            t.More = kinds > fit;
            t.Shown = t.More ? fit - 1 : kinds;
            t.Hidden = kinds - t.Shown;
            int slots = Mathf.Max(1, t.Shown + (t.More ? 1 : 0));
            t.Width = Mathf.Min(TileMax, (room - (slots - 1) * TileGap) / slots);
            t.Total = new Rect(t.Area.x + slots * (t.Width + TileGap), t.Area.y, totalW, t.Height);
            return t;
        }

        public static Rect Tile(in Tiles t, int i) => new Rect(t.Area.x + i * (t.Width + TileGap), t.Area.y, t.Width, t.Height);

        // Combat kinds first, then by role, then by name, so a tile keeps its place while units die.
        public static int Order(Kind a, Kind b)
        {
            if (a.Combat != b.Combat) return a.Combat ? -1 : 1;
            int role = ((int?)FirstMatchRaces.Of(a.Name).Role ?? 99).CompareTo((int?)FirstMatchRaces.Of(b.Name).Role ?? 99);
            return role != 0 ? role : string.CompareOrdinal(a.Name, b.Name);
        }

        public static void Tally(MatchState s, List<int> ids, List<Kind> into)
        {
            into.Clear();
            foreach (var id in ids)
            {
                var u = FirstMatchSimulation.Find(s, id);
                if (u == null) continue;
                int at = into.FindIndex(k => k.Name == u.kind);
                if (at < 0) into.Add(new Kind { Name = u.kind, Count = 1, Combat = FirstMatchSimulation.IsCombat(u) });
                else { var k = into[at]; k.Count++; into[at] = k; }
            }
            into.Sort(Order);
        }

        // ---- the first-time hint over the group buttons ----
        public const float HintSeconds = 6f;
        public const string HintText = "Hold a number below\nto save this army.";
        public const string HintSeenKey = "ai443.holdhint";
        // In DESELECT's row, left of it: that row exists exactly while something is selected.
        public static Rect HintRect(HudLayout h) => Rect.MinMaxRect(h.InsetL + FirstMatchHud.Margin, h.Deselect.y, h.Deselect.x - FirstMatchHud.Gap, h.Deselect.yMax);

        // ---- ground nobody can reach ----
        public const float BlockedLife = .9f, BlockedSize = 30f;
        public const int BlockedTextureSize = 64;
        public const string NoRoom = "No room for the group there.", BadRally = "Choose a clear rally point on land.";
        // Only refusals about the spot itself; a pause or an empty selection keeps the old answer.
        public static bool SpotRefused(string message) => !string.IsNullOrEmpty(message) &&
            (message.StartsWith("That ground is blocked") || message.StartsWith(NoRoom) || message == BadRally ||
             message == FirstMatchSimulation.ShipWaterNotice || message == FirstMatchNav.NoPathNotice);

        // An accepted walk that no ordered unit can finish (open ground cut off by water, rock or forest).
        public static bool NobodyReaches(MatchState s, IReadOnlyList<int> ids, int x, int y)
        {
            bool any = false;
            for (int i = 0; i < ids.Count; i++)
            {
                var u = FirstMatchSimulation.Find(s, ids[i]);
                if (u == null) continue;
                any = true;
                if ((FirstMatchRaces.IsShip(u.kind) ? FirstMatchTerrain.ShipDistance(s, u.x, u.y, x, y) : FirstMatchTerrain.Distance(s, u.x, u.y, x, y)) >= 0) return false;
            }
            return any;
        }

        // An ember cross with a dark rim: no ring and no arrowheads, so it cannot be read as the move marker.
        public static Color32[] CrossPixels() => FirstMatchCombatHud.Raster(BlockedTextureSize, (dx, dy) =>
        {
            float along = Mathf.Abs(dx + dy) * .7071f, across = Mathf.Abs(dx - dy) * .7071f;
            float arm = Mathf.Min(along, across), end = Mathf.Max(along, across);
            if (end <= .40f && arm <= .085f) return arm <= .03f ? new Color32(255, 196, 120, 255) : new Color32(236, 92, 36, 255);
            return new Color32(34, 14, 6, (byte)(end <= .47f && arm <= .15f ? 255 : 0));
        });
    }
}
