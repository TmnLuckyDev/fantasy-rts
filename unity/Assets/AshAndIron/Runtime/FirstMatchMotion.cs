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
            public float dense, wanted, body = 1f; public bool rim; // AI-469: how crowded the fight around this unit is, 0 to 1, eased
            public float stillFor, walkFor, fight; public bool own; // AI-397: seconds standing, seconds walking, seconds of fight left after the last foe near; AI-448: the player's unit
            public Vector2 drawn; public bool fresh = true; // AI-415: where the unit was last drawn; fresh = place it at once
            public Vector2 cell; public readonly List<Vector2> trail = new List<Vector2>(); // AI-415: cells entered that the drawing has not passed yet
        }

        // AI-415: the drawn unit follows the simulation at no more than CatchUp times its walking step for the frame. SnapCells or farther is a teleport.
        public const float CatchUp = 1.45f, SnapCells = 3f;
        const int TrailCells = 3;
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();

        public Vector2 Sample(int entityId, Vector2 logicalPosition, Vector2 nextPosition, float stepProgress, bool visible, bool advance)
        {
            var desired = Vector2.Lerp(logicalPosition, nextPosition, Mathf.Clamp01(stepProgress));
            if (!tracks.TryGetValue(entityId, out var track))
            {
                track = new Track { rendered = desired, visible = visible, cell = logicalPosition };
                tracks.Add(entityId, track);
                return desired;
            }

            // Hidden actors follow their authoritative location without producing a
            // hidden transition. Reappearing actors snap once, so old last-seen
            // positions cannot create a stale or fog-visible ghost trail.
            if (!visible || !track.visible)
            {
                Snap(track, desired, visible);
                track.cell = logicalPosition;
                return desired;
            }
            if (advance) track.rendered = desired; // Glide, when the caller uses it, moves this back to where the unit is drawn
            return track.rendered;
        }

        // AI-415: the last step of a unit's placement. `want` is where the unit should be drawn now (path point, crowd offset, work spot); the drawing
        // walks there, through the cells the unit has passed (never straight across a corner it walked around), at a bounded speed.
        // cellsPerSecond is the unit's normal walking speed. A new, reappearing or loaded unit and a jump of SnapCells are placed at once.
        public Vector2 Glide(int entityId, Vector2 cell, Vector2 want, float cellsPerSecond, bool advance)
        {
            if (!tracks.TryGetValue(entityId, out var t)) return want;
            // AI-427: a unit that jumps leaves its side step behind, or it would glide out of an offset it no longer has a reason for.
            if ((want - t.drawn).sqrMagnitude >= SnapCells * SnapCells) { want -= t.spread; t.spread = t.spreadGoal = Vector2.zero; }
            var spread = t.spread;
            if (!t.visible || t.fresh || !Timed || (want - t.drawn).sqrMagnitude >= SnapCells * SnapCells)
            {
                t.trail.Clear(); t.cell = cell; t.drawn = want; t.rendered = want - spread; t.fresh = !t.visible;
                return want;
            }
            if (!advance) return t.drawn;
            if (cell != t.cell)
            {
                if (t.trail.Count == TrailCells) t.trail.RemoveAt(0);
                t.trail.Add(cell); t.cell = cell;
            }
            var budget = CatchUp * cellsPerSecond * Mathf.Min(FrameSeconds, .2f);
            var at = t.drawn;
            while (t.trail.Count > 0)
            {
                var corner = t.trail[0] + spread;
                if ((want - at).sqrMagnitude <= (want - corner).sqrMagnitude) { t.trail.RemoveAt(0); continue; } // already as near as the corner is
                var far = (corner - at).magnitude;
                if (far > budget) { at = Vector2.MoveTowards(at, corner, budget); budget = 0f; break; }
                at = corner; budget -= far; t.trail.RemoveAt(0);
            }
            at = Vector2.MoveTowards(at, want, budget);
            t.drawn = at; t.rendered = at - spread;
            return at;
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
        public float DenseOf(int entityId) => tracks.TryGetValue(entityId, out var t) ? t.dense : 0f; // AI-469
        public float BodyOf(int entityId) => tracks.TryGetValue(entityId, out var t) ? t.body : 1f;
        public void SetBody(int entityId, float body) { if (tracks.TryGetValue(entityId, out var t)) t.body = body; }
        public bool RimOf(int entityId) => tracks.TryGetValue(entityId, out var t) && t.rim;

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
        public readonly List<Vector2> OwnFighting = new List<Vector2>(); // AI-448: the player's own among them in contact with an enemy; only they fade a painted building
        public const int ContactCells = 2; // a visible enemy this close (square) is a real fight
        readonly HashSet<int> enemyCells = new HashSet<int>();
        bool Contact(MatchUnit u)
        {
            for (var dx = -ContactCells; dx <= ContactCells; dx++) for (var dy = -ContactCells; dy <= ContactCells; dy++)
                if (enemyCells.Contains((u.x + dx) * 8192 + u.y + dy)) return true;
            return false;
        }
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
            grid.Clear(); foes.Clear(); fan.Clear(); hopping.Clear(); stepped.Clear(); fighters.Clear(); Fighting.Clear(); OwnFighting.Clear(); enemyCells.Clear(); idle.Clear();
            foreach (var l in taken.Values) l.Clear();
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                t.still = !u.walking && u.hp > 0;
                if (!t.visible) continue;
                if (u.hp > 0) { foes.Add(Block(u.team, u.x, u.y)); if (u.team != FirstMatchRaces.PlayerTeam) enemyCells.Add(u.x * 8192 + u.y); }
                if (!Enabled) continue;
                if (Idle(u)) idle.Add((u.team, u.kind, u.x, u.y));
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
                    fighters.Add(t); t.own = u.team == FirstMatchRaces.PlayerTeam && Contact(u);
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
                else if (t.visible && t.still && (t.fight <= 0f || FanOff) && Enabled && Stacked(u)) goal = new Vector2(Stagger(u.x, u.y), 0f); // AI-427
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
            foreach (var t in fighters) { Fighting.Add(t.rendered + t.spread); if (t.own) OwnFighting.Add(t.rendered + t.spread); }
            Density(units, Mathf.Clamp(dt, 0f, .1f));
        }

        // AI-469: eased, so a body never jumps in size when a neighbour arrives or falls. Drawing only.
        public const int DensityEvery = 4;
        int densityFrame;
        void Density(IList<MatchUnit> units, float dt)
        {
            var count = densityFrame++ % DensityEvery == 0; // the size eases over half a second, so the neighbours are counted now and then
            var rate = 1f - Mathf.Exp(-dt / FirstMatchFightRead.DenseSeconds);
            for (var n = 0; n < units.Count; n++) // no enumerator allocation
            {
                var u = units[n];
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                if (!(t.fight > 0f && t.visible && u.hp > 0)) t.wanted = 0f;
                else if (count)
                {
                    var at = t.rendered + t.spread; var near = 0; const int Enough = 2 + (int)FirstMatchFightRead.DenseFull;
                    for (var i = 0; i < Fighting.Count && near < Enough; i++)
                    {
                        float x = (Fighting[i].x - at.x) / FirstMatchFightRead.NearX, z = (Fighting[i].y - at.y) / FirstMatchFightRead.NearZ;
                        if (x * x + z * z < 1f) near++;
                    }
                    t.wanted = Mathf.Clamp01((near - 2) / FirstMatchFightRead.DenseFull); // itself and one foe are a duel, not a crowd
                }
                var target = t.wanted;
                t.dense = Mathf.Lerp(t.dense, target, rate);
                if (Mathf.Abs(t.dense - target) < .004f) t.dense = target;
                t.rim = t.dense > (t.rim ? FirstMatchFightRead.RimOff : FirstMatchFightRead.RimOn);
            }        }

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

        // AI-427: idle units of one kind on cells above each other are drawn almost on top of one another: they step sideways in turn. Drawing only.
        public const float StaggerCells = .3f;
        readonly HashSet<(int team, string kind, int x, int y)> idle = new HashSet<(int, string, int, int)>();
        static bool Idle(MatchUnit u) => u.hp > 0 && !u.walking && (u.order == "Idle" || u.order == "Ready") && !FirstMatchRaces.IsShip(u.kind) && !FirstMatchRaces.IsHeadquarters(u.kind);
        public static float Stagger(int x, int y) => ((x + y) & 1) == 0 ? StaggerCells : -StaggerCells;
        bool Stacked(MatchUnit u) => Idle(u) && (idle.Contains((u.team, u.kind, u.x, u.y - 1)) || idle.Contains((u.team, u.kind, u.x, u.y + 1)));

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
            track.rendered = position;
            track.trail.Clear();
            track.fresh = true;
            track.visible = visible;
        }
    }
}
