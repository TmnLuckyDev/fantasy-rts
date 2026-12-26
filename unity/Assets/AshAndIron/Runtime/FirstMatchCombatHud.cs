using System;
using System.Collections.Generic;
using System.Globalization;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-305: pure, pooled combat feedback state. Damage numbers (at most Cap), the order marker and the
    // edge-arrow geometry for the AI-371 alert. Presentation only: reads view events, never writes a rule or a saved field.
    // Hit sparks and death puffs already live in FirstMatchCombatFx (pooled); this adds the part that was missing.
    public sealed class FirstMatchCombatHud
    {
        public const int Cap = 4, MarkCap = 1; // AI-439: few numbers, so a fight shows its soldiers; only the newest order marker is shown
        public const float NumberLife = .6f, MergeWindow = .3f, NumberRise = 10f;
        // AI-384: numbers sit above the HP bar; simultaneous hits in one melee take different slots (three columns, then a row up).
        public const float NumberWidth = 40f, NumberColumnDx = 20f, NumberGap = 3f;
        public const int NumberSlots = 9;
        public const float NominalCell = 30f; // one cell in layout units at the default zoom (412 wide), for the slot overlap test
        // AI-439: the order marker: a ground ring 36 layout units across and three iron arrowheads closing inward, drawn above the world.
        public const float MarkLife = .8f, MarkRadius = 18f, HeadFrom = 30f, HeadTo = 14f, HeadSize = 13f, GroundSquash = .927f; // sin(68 deg camera pitch)
        public const int Heads = 3, HeadTextureSize = 48;
        public const float ArrowExtra = 10f; // the edge arrow's side is ControlH (48 dp at reference width) plus this
        public const int ArrowTextureSize = 96, ArrowSteps = 32, RingTextureSize = 128;
        public struct Number { public string Text; public int X, Y, Id, Slot, Amount; public bool Own; public float Start, End; public bool Anchored; public Vector3 Anchor; public float BarW, BarH; }
        public struct Mark { public float X, Y; public bool Attack; public float Start, End; }

        public readonly Number[] Numbers = new Number[Cap];
        public readonly Mark[] Marks = new Mark[MarkCap];
        int nextNumber, nextMark, lastTick = -1;
        static readonly string[] Cached = BuildCache();
        static string[] BuildCache() { var t = new string[100]; for (int i = 0; i < t.Length; i++) t[i] = i.ToString(CultureInfo.InvariantCulture); return t; }
        static string Label(int amount) => amount >= 0 && amount < Cached.Length ? Cached[amount] : amount.ToString(CultureInfo.InvariantCulture);

        public int Limit = Cap; // AI-455: fewer numbers while many fight
        public void Reset() { Limit = Cap; Array.Clear(Numbers, 0, Cap); Array.Clear(Marks, 0, MarkCap); nextNumber = nextMark = 0; lastTick = -1; }

        // Takes the Hit events of the newest tick; visible(e) decides fog. Returns the hits that got or grew a number.
        // AI-439: one number per target (hits close together add up), at most Cap on screen; hits on the own side push out the others.
        public int Ingest(IReadOnlyList<ViewEvent> events, float now, Func<ViewEvent, bool> visible)
        {
            int spawned = 0, newest = lastTick;
            Trim(now);
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Kind != ViewEventKind.Hit || e.Amount <= 0 || e.Tick <= lastTick) continue;
                if (e.Tick > newest) newest = e.Tick;
                if (visible != null && !visible(e)) continue;
                bool own = e.Seat == Rules.FirstMatchRaces.PlayerTeam;
                int at = Place(e.Id, own, now);
                if (at < 0) continue;
                var old = Numbers[at];
                if (old.End > now && old.Id == e.Id && now - old.Start < MergeWindow)
                {
                    Numbers[at].Amount += e.Amount; Numbers[at].Text = Label(Numbers[at].Amount);
                }
                else
                {
                    Numbers[at].End = 0f;
                    Numbers[at] = new Number { Text = Label(e.Amount), Amount = e.Amount, Own = own, X = e.X, Y = e.Y, Id = e.Id, Slot = FreeSlot(e.X, e.Y, now), Start = now, End = now + NumberLife };
                    nextNumber++;
                }
                spawned++;
            }
            lastTick = newest;
            return spawned;
        }

        // AI-455: when the limit drops, the numbers over it go at once (the other side's and the oldest first): renewed ones would never expire.
        void Trim(float now)
        {
            while (ActiveNumbers(now) > Limit)
            {
                int drop = -1;
                for (int i = 0; i < Cap; i++)
                    if (Numbers[i].End > now && (drop < 0 || (Numbers[drop].Own && !Numbers[i].Own) || (Numbers[drop].Own == Numbers[i].Own && Numbers[i].Start < Numbers[drop].Start))) drop = i;
                Numbers[drop].End = 0f;
            }
        }

        // The target's live number, else a free place, else (own side only) the oldest number of the other side, then the oldest.
        int Place(int id, bool own, float now)
        {
            int free = -1, other = -1, oldest = -1;
            int live = 0;
            for (int i = 0; i < Cap; i++)
            {
                if (Numbers[i].End <= now) { if (free < 0) free = i; continue; }
                live++;
                if (Numbers[i].Id == id) return i;
                if (!Numbers[i].Own && (other < 0 || Numbers[i].Start < Numbers[other].Start)) other = i;
                if (oldest < 0 || Numbers[i].Start < Numbers[oldest].Start) oldest = i; // AI-455: never a dead slot, or the limit grows
            }
            return free >= 0 && live < Limit ? free : !own ? -1 : other >= 0 ? other : oldest;
        }

        // The first slot whose text would not cover a live number, counting the cells the two hits are apart.
        int FreeSlot(int x, int y, float now)
        {
            for (int slot = 0; slot < NumberSlots; slot++)
            {
                var at = SlotOffset(slot) + new Vector2(x, -y) * NominalCell;
                bool free = true;
                foreach (var n in Numbers)
                {
                    if (n.End <= now) continue;
                    var other = SlotOffset(n.Slot) + new Vector2(n.X, -n.Y) * NominalCell;
                    if (Mathf.Abs(at.x - other.x) < 18f && Mathf.Abs(at.y - other.y) < 13f) { free = false; break; }
                }
                if (free) return slot;
            }
            return nextNumber % NumberSlots;
        }

        // Three columns, then a row up (GUI space, y down).
        public static Vector2 SlotOffset(int slot) => new Vector2((slot % 3 == 0 ? 0 : slot % 3 == 1 ? -1 : 1) * NumberColumnDx, -(slot / 3) * 14.5f);

        // The number box in GUI units: always wholly above the bar rect, rising as it ages.
        public static Rect NumberRect(Rect bar, int slot, float age, float height)
        {
            var o = SlotOffset(slot);
            float bottom = bar.yMin - NumberGap + o.y - NumberRise * Mathf.Clamp01(age);
            return new Rect(bar.center.x + o.x - NumberWidth / 2, bottom - height, NumberWidth, height);
        }

        public static Rect MarkRect(Vector2 centre) => new Rect(centre.x - MarkRadius, centre.y - MarkRadius * GroundSquash, 2 * MarkRadius, 2 * MarkRadius * GroundSquash);
        // Arrowhead i of the three (GUI degrees: top, lower right, lower left), moving in toward the centre during the first half of its life.
        public static float HeadAngle(int i) => -90f + 120f * i;
        public static Rect HeadRect(Vector2 centre, int i, float age)
        {
            float k = Mathf.Clamp01(age * 2f), r = Mathf.Lerp(HeadFrom, HeadTo, 1 - (1 - k) * (1 - k)), a = HeadAngle(i) * Mathf.Deg2Rad;
            return new Rect(centre.x + Mathf.Cos(a) * r - HeadSize / 2, centre.y + Mathf.Sin(a) * r * GroundSquash - HeadSize / 2, HeadSize, HeadSize);
        }
        public static float MarkAlpha(float age) => Mathf.Clamp01((1 - age) * 3f);
        public static Color MarkColour(bool attack) => attack ? new Color(1f, .34f, .2f) : new Color(1f, .82f, .36f);
        // A white arrowhead with a dark iron rim, its tip toward the marker's centre; tinted at draw time (the rim stays dark).
        public static Color32[] HeadPixels(int i)
        {
            float a = (HeadAngle(i) + 180f) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            bool In(float dx, float dy, float grow)
            {
                float x = dx * c + dy * s, y = -dx * s + dy * c;
                return x >= -.28f - grow && x <= .34f + grow * 1.7f && Mathf.Abs(y) <= .42f * (.34f - x) + grow * 1.2f;
            }
            return Raster(HeadTextureSize, (dx, dy) => In(dx, dy, 0f) ? new Color32(255, 255, 255, 255) : new Color32(30, 18, 10, (byte)(In(dx, dy, .1f) ? 255 : 0)));
        }

        // The arrow on the edge of the free land: above the attack banner and button rows, and beside the big minimap.
        public static bool PlaceEdgeArrow(Vector2 point, HudLayout h, bool minimapShown, out Rect rect, out float angle)
        {
            var area = Rect.MinMaxRect(h.InsetL + 4, h.Top.yMax + 4, h.Width - h.InsetR - 4, h.AlertBtn.y - FirstMatchHud.Gap);
            if (!EdgeArrow(point, area, h.ControlH + ArrowExtra, out rect, out angle)) return false;
            if (minimapShown && rect.Overlaps(h.MiniBig))
            {
                var d = point - area.center;
                if (Mathf.Abs(d.y) > Mathf.Abs(d.x) && h.MiniBig.x - FirstMatchHud.Gap - rect.width >= area.xMin) rect.x = h.MiniBig.x - FirstMatchHud.Gap - rect.width;
                else rect.y = h.MiniBig.yMax + FirstMatchHud.Gap;
                var to = point - rect.center;
                angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            }
            return true;
        }

        // AI-405: the one off-screen alert is the arrow with its words beside it, inside the same band. The words go toward the middle of the
        // screen, or to the other side where there is no room; where neither side has room beside the big minimap the alert moves under it.
        public const float AlertLabelWidth = 136f, AlertLabelMin = 100f, AlertLabelGap = 2f;
        public static Rect AlertWithLabel(ref Rect arrow, HudLayout h, bool minimapShown, out Rect label)
        {
            float left = h.InsetL + 4, right = h.Width - h.InsetR - 4;
            bool beside = minimapShown && arrow.center.y - h.ControlH / 2 < h.MiniBig.yMax;
            float roomL = arrow.x - AlertLabelGap - left;
            float roomR = (beside ? Mathf.Min(right, h.MiniBig.x - FirstMatchHud.Gap) : right) - arrow.xMax - AlertLabelGap;
            if (beside && Mathf.Max(roomL, roomR) < AlertLabelMin)
            {
                arrow.y = h.MiniBig.yMax + FirstMatchHud.Gap; roomR = right - arrow.xMax - AlertLabelGap;
            }
            bool toRight = arrow.center.x < h.Width * .5f;
            float room = toRight ? roomR : roomL, other = toRight ? roomL : roomR;
            if (room < AlertLabelWidth && other > room) { toRight = !toRight; room = other; }
            float w = Mathf.Min(AlertLabelWidth, room);
            label = new Rect(toRight ? arrow.xMax + AlertLabelGap : arrow.x - AlertLabelGap - w, arrow.center.y - h.ControlH / 2, w, h.ControlH);
            return Rect.MinMaxRect(Mathf.Min(arrow.x, label.x), Mathf.Min(arrow.y, label.y), Mathf.Max(arrow.xMax, label.xMax), Mathf.Max(arrow.yMax, label.yMax));
        }

        // AI-405: a tap aimed at the alert that arrives just after it went away is dropped, so it never becomes a move order.
        public const float AlertGrace = .7f; // unscaled seconds
        public static bool LateAlertTap(Rect shown, float shownAt, float now, Vector2 point) => shownAt >= 0f && now - shownAt < AlertGrace && shown.Contains(point);

        // ---- generated art (texture pixels, row 0 at the bottom); no font glyph and no GUI rotation is involved ----
        public static int ArrowStep(float angle) => ((Mathf.RoundToInt(angle * ArrowSteps / 360f) % ArrowSteps) + ArrowSteps) % ArrowSteps;
        public static readonly Color32 ArrowFill = new Color32(255, 224, 112, 255);
        // x forward, y across, both in fractions of the side. Head tip .36 is the farthest point of the arrow from the centre.
        static bool InArrow(float x, float y) =>
            x >= -.02f && x <= .36f && Mathf.Abs(y) <= .28f * (.36f - x) / .38f || x >= -.30f && x < -.02f && Mathf.Abs(y) <= .11f;

        // angle in degrees, GUI space (0 right, 90 down), snapped to ArrowSteps.
        public static Color32[] ArrowPixels(float angle)
        {
            float a = ArrowStep(angle) * 2f * Mathf.PI / ArrowSteps, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return Raster(ArrowTextureSize, (dx, dy) =>
            {
                float x = dx * c + dy * s, y = -dx * s + dy * c, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (InArrow(x, y)) return ArrowFill;
                const float o = .035f;
                if (InArrow(x - o, y) || InArrow(x + o, y) || InArrow(x, y - o) || InArrow(x, y + o)) return new Color32(36, 14, 8, 255);
                if (r > .49f) return new Color32(36, 14, 8, 0);
                if (r > .455f) return new Color32(36, 14, 8, 255);
                if (r > .39f) return new Color32(232, 74, 44, 255);
                return new Color32(74, 24, 14, 235);
            });
        }

        // A white band between two dark edges with a faint fill; tinted at draw time.
        public static Color32[] RingPixels() => Raster(RingTextureSize, (dx, dy) =>
        {
            float r = 2f * Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 1f) return new Color32(30, 18, 10, 0);
            if (r > .93f || r > .73f && r <= .78f) return new Color32(30, 18, 10, 225);
            return r > .78f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 30);
        });

        // 3x3 supersampling; sample(dx, dy) takes offsets from the centre as fractions of the side, y down (GUI).
        public static Color32[] Raster(int n, Func<float, float, Color32> sample)
        {
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int v = 0; v < 3; v++)
                        for (int u = 0; u < 3; u++)
                        {
                            var q = sample((i + (u + .5f) / 3f) / n - .5f, .5f - (j + (v + .5f) / 3f) / n);
                            r += q.r * q.a; g += q.g * q.a; b += q.b * q.a; a += q.a;
                        }
                    if (a > 0) px[j * n + i] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / 9));
                }
            return px;
        }

        public static Texture2D MakeTexture(Color32[] pixels, int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(pixels); t.Apply(false, false);
            return t;
        }

        public void AddMark(float x, float y, bool attack, float now)
        {
            Marks[nextMark] = new Mark { X = x, Y = y, Attack = attack, Start = now, End = now + MarkLife };
            nextMark = (nextMark + 1) % MarkCap;
        }
        public void ClearMarks() => Array.Clear(Marks, 0, MarkCap);

        public int ActiveNumbers(float now) { int n = 0; foreach (var d in Numbers) if (d.End > now) n++; return n; }

        // The arrow sits on the border of the land rect, on the line from its centre to the off-screen point. angle in degrees (GUI space, y down).
        public static bool EdgeArrow(Vector2 point, Rect area, float size, out Rect rect, out float angle)
        {
            rect = default; angle = 0;
            if (area.width < size * 2 || area.height < size * 2 || area.Contains(point)) return false;
            var d = point - area.center;
            float sx = (area.width - size) / (2 * Mathf.Max(.001f, Mathf.Abs(d.x))), sy = (area.height - size) / (2 * Mathf.Max(.001f, Mathf.Abs(d.y)));
            var c = area.center + d * Mathf.Min(sx, sy);
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            rect = new Rect(c.x - size / 2, c.y - size / 2, size, size);
            return true;
        }
    }
}
