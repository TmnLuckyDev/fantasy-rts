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
        public const float TileMax = 60f, TileGap = 2f;
        public static float TotalWidth(int font) => Mathf.Max(40f, 2.7f * font); // the word "units"
        public struct Kind { public string Name; public int Count; public bool Combat; }
        public struct Tiles { public int Shown, Hidden; public bool More; public float Width, Height; public Rect Area, Total; }

        // AI-306: every portrait is a button, so it is at least a control wide and as high as the card (no hint line under it).
        // The total gives its column up before a kind is hidden; with still more kinds the last cell is "+N" and turns the page.
        public static Tiles PlanTiles(HudLayout h, int kinds)
        {
            float totalW = TotalWidth(FirstMatchHud.FontUnits(h.Scale));
            var t = new Tiles();
            t.Area = new Rect(h.Selection.x + 4, h.Selection.y + 2, h.Selection.width - 8, h.Selection.height - 4);
            t.Height = t.Area.height;
            float step = h.ControlH + TileGap;
            int withTotal = Mathf.FloorToInt((t.Area.width - totalW) / step), fit = Mathf.FloorToInt((t.Area.width + TileGap) / step);
            bool total = kinds <= withTotal;
            t.More = !total && kinds > fit;
            t.Shown = t.More ? Mathf.Max(1, fit - 1) : kinds;
            t.Hidden = kinds - t.Shown;
            int slots = Mathf.Max(1, t.Shown + (t.More ? 1 : 0));
            float room = total ? t.Area.width - totalW - TileGap : t.Area.width;
            t.Width = Mathf.Min(Mathf.Max(TileMax, h.ControlH), (room - (slots - 1) * TileGap) / slots); // a narrow page has wider buttons
            t.Total = total ? new Rect(t.Area.x + slots * (t.Width + TileGap), t.Area.y, totalW, t.Height) : Rect.zero;
            return t;
        }

        public static Rect Tile(in Tiles t, int i) => new Rect(t.Area.x + i * (t.Width + TileGap), t.Area.y, t.Width, t.Height);
        // The press area is the whole height of the card.
        public static Rect TileTarget(HudLayout h, in Tiles t, int i) { var r = Tile(t, i); r.height = Mathf.Max(h.Selection.height, h.ControlH); r.y = h.Selection.center.y - r.height * .5f; return r; } // AI-460: a thin panel, a full press
        public static int Pages(in Tiles t) => t.More ? (t.Shown + t.Hidden + t.Shown - 1) / t.Shown : 1;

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
        // In DESELECT's row, left of it: that row exists exactly while something is selected. AI-460: after SELECT ON while it is up.
        public static Rect HintRect(HudLayout h, bool selecting = false) => Rect.MinMaxRect(selecting ? h.SelectMode.xMax + FirstMatchHud.Gap : h.InsetL + FirstMatchHud.Margin, h.Deselect.y, h.Deselect.x - FirstMatchHud.Gap, h.Deselect.yMax);

        // ---- AI-460: a teaching line stops once the player has done the thing a few times ----
        public const int LearnedAfter = 3;
        public static string DidKey(string what) => "ai460.did." + what;
        public static bool Learned(string what) => PlayerPrefs.GetInt(DidKey(what), 0) >= LearnedAfter;
        public static void Did(string what) { int n = PlayerPrefs.GetInt(DidKey(what), 0); if (n < LearnedAfter) PlayerPrefs.SetInt(DidKey(what), n + 1); }

        // ---- AI-460: the training queue as at most two buttons: the unit in training and, with room, the newest one (a tap cancels it) ----
        public static int[] QueueButtons(int count, int free) => count <= 0 || free <= 0 ? new int[0] : free >= 2 && count > 1 ? new[] { 0, count - 1 } : new[] { 0 };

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
