using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    /// <summary>
    /// Presentation-only interpolation for fixed-tick entity positions. Logical cell
    /// coordinates remain authoritative and are never written by this class.
    /// </summary>
    public sealed class FirstMatchMotion
    {
        sealed class Track
        {
            public Vector2 rendered;
            public bool visible;
            public Vector2 spread, spreadGoal; public bool still, fanned; public float room; // AI-397: the free room the held spot had when taken
            public int cellX, cellY; // the cell the held spot belongs to
            public float stillFor, walkFor, fight; // AI-397: seconds standing, seconds walking, seconds of fight left after the last foe near
            public Vector2 offset, desired; // AI-311: decaying pop smoothing, presentation only
        }

        const float PopCells = .7f, SnapCells = 3f, EaseSeconds = .08f;
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();

        public Vector2 Sample(int entityId, Vector2 logicalPosition, Vector2 nextPosition, float stepProgress, bool visible, bool advance)
        {
            var desired = Vector2.Lerp(logicalPosition, nextPosition, Mathf.Clamp01(stepProgress));
            if (!tracks.TryGetValue(entityId, out var track))
            {
                track = new Track { rendered = desired, desired = desired, visible = visible };
                tracks.Add(entityId, track);
                return desired;
            }

            // Hidden actors follow their authoritative location without producing a
            // hidden transition. Reappearing actors snap once, so old last-seen
            // positions cannot create a stale or fog-visible ghost trail.
            if (!visible)
            {
                Snap(track, desired, false);
                return desired;
            }
            if (!track.visible)
            {
                Snap(track, desired, true);
                return desired;
            }

            if (advance)
            {
                // AI-311: when the step destination changes mid-step (chase target moved, blocker left the next cell) the desired point jumps by up to a cell.
                // A jump above PopCells is absorbed into an offset that decays in about EaseSeconds; an ordinary frame step is never that big.
                var jump = track.desired - desired; // how far the target point moved between two frames
                if (jump.sqrMagnitude >= SnapCells * SnapCells) track.offset = Vector2.zero;
                else if (jump.sqrMagnitude > PopCells * PopCells) track.offset += jump;
                else track.offset *= Mathf.Exp(-Mathf.Min(FrameSeconds, .1f) / (EaseSeconds * .33f));
                if (track.offset.sqrMagnitude < 1e-6f) track.offset = Vector2.zero;
                track.desired = desired;
                track.rendered = desired + track.offset;
            }
            track.visible = true;
            return track.rendered;
        }

        public void Remove(int entityId) => tracks.Remove(entityId);

        public bool TryGetRendered(int entityId, out Vector2 position)
        {
            if (tracks.TryGetValue(entityId, out var track) && track.visible)
            {
                position = track.rendered + track.spread; // AI-317: picks and fx see the drawn (spread) spot
                return true;
            }
            position = default;
            return false;
        }

        public Vector2 SpreadOf(int entityId) => tracks.TryGetValue(entityId, out var t) ? t.spread : Vector2.zero;

        // AI-317: presentation-only crowd spread. Standing units whose drawn spots lie within StackCells of another unit ease out onto a golden-angle ring
        // keyed on their id; walking units ease back to zero. Logical cells and the sampled motion are never touched. Uses last frame's positions (one frame stale is fine).
        const float StackCells = .35f, SpreadSeconds = .05f;
        readonly Dictionary<long, List<Track>> grid = new Dictionary<long, List<Track>>();
        readonly List<List<Track>> pool = new List<List<Track>>();
        public static bool Enabled => !(FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("spread=0"));

        // AI-397: fighting units share cells (the rules let attackers that reach a target from one cell stop there). A combat unit that stands with a
        // hostile near takes a free drawn spot around its cell instead of the small ring: a spot it already holds is kept while it stays free (no flicker,
        // no drift), newcomers take the nearest free one, at most FanCells away. Presentation only.
        public const float FanCells = 1.5f, FanX = 1f, FanZ = 1.35f, FanSeconds = .12f, FanBucket = 1.5f;
        public const int NewSpotsPerFrame = 48; // the rest wait a frame: 1,000 units never pick at once
        public const int FightCells = 5; // a hostile about 5 to 10 cells away (coarse blocks)
        public static bool FanOff; // fixtures measure the fight without it
        // A fighter takes a spot once it has stood SettleSeconds, keeps it through hops shorter than ReleaseSeconds and stays a fighter FightHold after
        // the last foe: no out-and-back twitch. An offset never moves faster than MaxGlide, so it glides.
        public const float SettleSeconds = .25f, ReleaseSeconds = .6f, FightHold = 1f, MaxGlide = 2.5f;
        public static float FixedFrame; // fixtures step frames of a known length
        public static float FrameSeconds => FixedFrame > 0f ? FixedFrame : Time.unscaledDeltaTime;
        public static bool Timed => FixedFrame > 0f || Application.isPlaying;
        public Vector2 GoalOf(int entityId) => tracks.TryGetValue(entityId, out var t) ? t.spreadGoal : Vector2.zero;
        public bool Holds(int entityId) => tracks.TryGetValue(entityId, out var t) && t.fanned;
        readonly List<Track> hopping = new List<Track>();
        readonly List<(MatchUnit u, Track t)> stepped = new List<(MatchUnit, Track)>();
        static readonly Vector2[] Spots = MakeSpots();
        static Vector2[] MakeSpots()
        {
            var list = new List<Vector2>();
            for (var j = -6; j <= 6; j++) for (var i = -7; i <= 7; i++)
            {
                var p = new Vector2(i * .23f, j * .28f);
                if (p.sqrMagnitude <= FanCells * FanCells) list.Add(p);
            }
            list.Sort((a, b) => { var c = a.sqrMagnitude.CompareTo(b.sqrMagnitude); if (c != 0) return c; c = a.y.CompareTo(b.y); return c != 0 ? c : a.x.CompareTo(b.x); });
            return list.ToArray();
        }

        // Drawn feet of the visible combat units with a hostile near, walking ones too (the roof fade reads them).
        public readonly List<Vector2> Fighting = new List<Vector2>();
        readonly List<(MatchUnit u, Track t)> fan = new List<(MatchUnit, Track)>();
        readonly List<Track> fighters = new List<Track>();
        readonly HashSet<int> foes = new HashSet<int>(); // (team, coarse block) of every visible living unit and building
        readonly Dictionary<int, List<Vector2>> taken = new Dictionary<int, List<Vector2>>();

        static int Block(int team, int x, int y) => ((x + FightCells) / FightCells) * 8192 + ((y + FightCells) / FightCells) * 8 + team;

        bool HostileNear(MatchUnit u)
        {
            for (var dx = -FightCells; dx <= FightCells; dx += FightCells) for (var dy = -FightCells; dy <= FightCells; dy += FightCells)
                for (var team = 0; team < 4; team++) if (team != u.team && foes.Contains(Block(team, u.x + dx, u.y + dy))) return true;
            return false;
        }

        public void Crowd(IList<MatchUnit> units, IList<MatchUnit> buildings, float dt)
        {
            foreach (var kv in grid) { kv.Value.Clear(); pool.Add(kv.Value); }
            grid.Clear(); foes.Clear(); fan.Clear(); hopping.Clear(); stepped.Clear(); fighters.Clear(); Fighting.Clear();
            foreach (var l in taken.Values) l.Clear();
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                t.still = !u.walking && u.hp > 0;
                if (!t.visible) continue;
                if (u.hp > 0) foes.Add(Block(u.team, u.x, u.y));
                if (!Enabled) continue;
                var k = Key(t.rendered);
                if (!grid.TryGetValue(k, out var l)) { l = pool.Count > 0 ? pool[pool.Count - 1] : new List<Track>(); if (pool.Count > 0) pool.RemoveAt(pool.Count - 1); grid[k] = l; }
                l.Add(t);
            }
            if (buildings != null) foreach (var b in buildings) if (b.hp > 0) foes.Add(Block(b.team, b.x, b.y));

            // Spots held from the last frame first, so a newcomer never moves a unit that already has room.
            var step = Mathf.Clamp(dt, 0f, .1f);
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                if (u.walking) { t.walkFor += step; t.stillFor = 0f; } else { t.stillFor += step; t.walkFor = 0f; }
                var fighter = Enabled && t.visible && u.hp > 0 && FirstMatchRaces.IsCombat(u.kind) && !FirstMatchRaces.IsShip(u.kind);
                t.fight = !fighter ? 0f : HostileNear(u) ? FightHold : Mathf.Max(0f, t.fight - step);
                if (t.fight > 0f)
                {
                    fighters.Add(t);
                    if (!FanOff)
                    {
                        if (t.fanned && t.still)
                        {
                            if (t.cellX != u.x || t.cellY != u.y) stepped.Add((u, t)); else Keep(u, t); // a unit that changed cell never pushes one that did not
                            continue;
                        }
                        if (t.fanned && t.walkFor < ReleaseSeconds) { hopping.Add(t); continue; } // a short hop keeps the offset
                        if (t.still && t.stillFor >= SettleSeconds) { fan.Add((u, t)); continue; }
                    }
                }
                t.fanned = false;
                var goal = Vector2.zero;
                if (t.visible && t.still && (t.fight <= 0f || FanOff) && Enabled && Crowded(t))
                {
                    var angle = u.id * 2.3999632f;
                    var radius = .25f + .15f * Mathf.Repeat(u.id * .618034f, 1f);
                    goal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                else if (t.fight > 0f && t.still && !FanOff) goal = t.spreadGoal; // waits to settle where it is
                t.spreadGoal = goal;
            }
            foreach (var (u, t) in stepped) Keep(u, t);
            foreach (var t in hopping) Take(t.rendered + t.spreadGoal);
            var picks = 0;
            foreach (var (u, t) in fan)
            {
                if (picks++ >= NewSpotsPerFrame) break;
                var best = Vector2.zero; var room = -1f;
                foreach (var spot in Spots)
                {
                    var r = Room(new Vector2(u.x, u.y) + spot, room); // the cell, not the sampled point: the answer does not wobble from frame to frame
                    if (r <= room) continue;
                    room = r; best = spot; if (r >= 1f) break;
                }
                t.fanned = true; t.spreadGoal = best; t.room = room; t.cellX = u.x; t.cellY = u.y; Take(new Vector2(u.x, u.y) + best);
            }
            var ringRate = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0f, .1f) / SpreadSeconds);
            var fanRate = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0f, .1f) / FanSeconds);
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                var glide = Vector2.Lerp(t.spread, t.spreadGoal, t.fanned || t.spread.sqrMagnitude > .2f ? fanRate : ringRate) - t.spread;
                t.spread += Vector2.ClampMagnitude(glide, MaxGlide * Mathf.Clamp(dt, 0f, .1f));
                if ((t.spread - t.spreadGoal).sqrMagnitude < 1e-6f) t.spread = t.spreadGoal;
            }
            foreach (var t in fighters) Fighting.Add(t.rendered + t.spread);
        }

        void Keep(MatchUnit u, Track t)
        {
            var at = new Vector2(u.x, u.y) + t.spreadGoal;
            if (Room(at, -1f) >= Mathf.Min(1f, t.room) - .001f) { t.cellX = u.x; t.cellY = u.y; Take(at); } else fan.Add((u, t));
        }

        // The smallest ellipse distance from a drawn spot to the spots already taken (1 or more = a free spot).
        float Room(Vector2 p, float beat) // gives up as soon as the spot cannot beat `beat`
        {
            var floor = beat < 0f ? -1f : beat * beat;
            var room = 4f; int cx = Mathf.FloorToInt(p.x / FanBucket), cy = Mathf.FloorToInt(p.y / FanBucket);
            for (var dx = -1; dx <= 1; dx++) for (var dy = -1; dy <= 1; dy++)
            {
                if (!taken.TryGetValue((cx + dx) * 4096 + cy + dy, out var l)) continue;
                foreach (var o in l) { float x = (o.x - p.x) / FanX, y = (o.y - p.y) / FanZ; room = Mathf.Min(room, x * x + y * y); if (room <= floor) return beat; }
            }
            return Mathf.Sqrt(room);
        }

        void Take(Vector2 p)
        {
            var k = Mathf.FloorToInt(p.x / FanBucket) * 4096 + Mathf.FloorToInt(p.y / FanBucket);
            if (!taken.TryGetValue(k, out var l)) taken[k] = l = new List<Vector2>();
            l.Add(p);
        }

        static long Key(Vector2 p) => ((long)Mathf.FloorToInt(p.x / StackCells) << 32) ^ (uint)Mathf.FloorToInt(p.y / StackCells);

        bool Crowded(Track t)
        {
            int cx = Mathf.FloorToInt(t.rendered.x / StackCells), cy = Mathf.FloorToInt(t.rendered.y / StackCells);
            for (var dx = -1; dx <= 1; dx++) for (var dy = -1; dy <= 1; dy++)
            {
                if (!grid.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cy + dy), out var l)) continue;
                foreach (var o in l) if (o != t && (o.rendered - t.rendered).sqrMagnitude < StackCells * StackCells) return true;
            }
            return false;
        }

        public void Reset() => tracks.Clear();

        static void Snap(Track track, Vector2 position, bool visible)
        {
            track.rendered = track.desired = position;
            track.offset = Vector2.zero;
            track.visible = visible;
        }
    }
}
