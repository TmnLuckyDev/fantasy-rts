using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-397: a building whose drawing covers a fighting unit is drawn half transparent, so the fight behind the roof is seen. It stays faded for
    // HoldSeconds after the last covered fighter (no flicker as units walk under the eaves). Presentation only; taps still use the painted pixels.
    // AI-423: a building the player is attacking is the target, so it keeps most of its strength (AttackedAlpha). Painted fighters behind it are still
    // whole, because the faded material is never drawn over a pixel a painted unit drew.
    public sealed class FirstMatchRoofFade
    {
        public const float Alpha = .5f, ClassicAlpha = .4f, HoldSeconds = 1.5f, FadeSeconds = .2f;
        public const float BodyHeight = .6f; // the middle of a unit's body above its feet, world units
        public static bool Off; // fixtures measure the roofs without it
        // AI-448: with the painted art every unit behind a building or a tree has its own outline, so buildings stay solid as far as possible. A building
        // fades only for own fighters in contact with an enemy (never for an idle or selected unit, never a wall) or because it hides another building (never the Headquarters),
        // and never two buildings whose drawings overlap. ?art=classic has no outlines and keeps the AI-397/AI-427 rules. ?crowd448=0 (development
        // build) shows the old rules, outline and scenery for comparison.
        public static bool Calm => FirstMatchAtlasArt.Enabled && !Compare;
        public static int CompareMode = -1; // -1: read the URL once; fixtures set 0 or 1
        public static bool Compare { get { if (CompareMode < 0) CompareMode = FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("crowd448=0") ? 1 : 0; return CompareMode == 1; } }
        public const float StackShare = .12f; // of the smaller drawing: more than this and two buildings are one stack
        public const float AttackedDefault = .85f, AttackedSeconds = 3f; // the hold outlasts the gap between two blows
        public static float AttackedAlpha => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("roofhit=") ? devAlpha : AttackedDefault; // ?roofhit=40..100: compare strengths in a development build
        static float devAlpha => int.TryParse(Application.absoluteURL.Split(new[] { "roofhit=" }, System.StringSplitOptions.None)[1].Split('&')[0], out var percent) ? Mathf.Clamp(percent, 40, 100) / 100f : AttackedDefault;
        readonly Dictionary<int, (int hp, float hold)> struck = new Dictionary<int, (int, float)>();
        readonly Dictionary<int, (float alpha, float hold, Rect box, int frame)> roofs = new Dictionary<int, (float, float, Rect, int)>();
        readonly List<(float z, Rect box)> asking = new List<(float, Rect)>(), asked = new List<(float, Rect)>(); // buildings that could fade, this and last frame
        int frame;
        public bool SeeThrough(int id) => roofs.TryGetValue(id, out var r) && r.hold > 0f;

        // AI-427: a building that hides most of another building (a foundation or a finished one, or the placement ghost) behind it lets it through.
        // Walls count on neither side. The rule reads last frame's drawings, so nothing flickers.
        public const float HidingAlpha = .5f, HidingShare = .55f, BehindCells = .5f;
        List<(int id, float z, Rect box)> drawnLast = new List<(int, float, Rect)>(), drawnNow = new List<(int, float, Rect)>();
        (float z, Rect box)? ghost;

        public void Frame() { (drawnLast, drawnNow) = (drawnNow, drawnLast); drawnNow.Clear(); asked.Clear(); asked.AddRange(asking); asking.Clear(); frame++; }

        public static bool Stacked(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f && w * h > StackShare * Mathf.Min(a.width * a.height, b.width * b.height);
        }

        // A building that is not see-through yet may only become so when no building of its stack already is, and it yields to one in front that asks too.
        bool Blocked(int id, float z, Rect box)
        {
            if (roofs.TryGetValue(id, out var own) && own.hold > 0f) return false;
            foreach (var r in roofs) if (r.Key != id && r.Value.hold > 0f && r.Value.frame >= frame - 1 && Stacked(box, r.Value.box)) return true;
            asking.Add((z, box));
            foreach (var a in asked) if (a.z < z - .01f && Stacked(box, a.box)) return true;
            return false;
        }
        public void Ghost(Camera camera, Transform art, Sprite sprite) => ghost = (art.position.z, Box(camera, art.position, sprite.bounds, art.localScale));
        public void NoGhost() => ghost = null;

        // The drawing of a billboard in (map x, camera up) units.
        static Rect Box(Camera camera, Vector3 pivot, Bounds sprite, Vector3 scale)
        {
            float v = Vector3.Dot(pivot, camera.transform.up);
            return Rect.MinMaxRect(pivot.x + sprite.min.x * scale.x, v + sprite.min.y * scale.y, pivot.x + sprite.max.x * scale.x, v + sprite.max.y * scale.y);
        }

        public static bool Hides(Rect front, float frontZ, Rect back, float backZ)
        {
            if (backZ <= frontZ + BehindCells) return false;
            float w = Mathf.Min(front.xMax, back.xMax) - Mathf.Max(front.xMin, back.xMin), h = Mathf.Min(front.yMax, back.yMax) - Mathf.Max(front.yMin, back.yMin);
            return w > 0f && h > 0f && w * h >= HidingShare * back.width * back.height;
        }

        bool HidesAny(int id, float z, Rect box, bool ghostOnly)
        {
            if (ghost is (float gz, Rect gbox) && Hides(box, z, gbox, gz)) return true;
            if (ghostOnly) return false; // AI-448: the Headquarters stays solid in front of other buildings
            foreach (var b in drawnLast) if (b.id != id && Hides(box, z, b.box, b.z)) return true;
            return false;
        }

        // An enemy building that lost hit points within AttackedSeconds, or that one of the player's units was ordered to attack. Own buildings never count.
        public bool Attacked(MatchState state, MatchUnit building)
        {
            if (building.team == FirstMatchRaces.PlayerTeam) return false;
            var known = struck.TryGetValue(building.id, out var s);
            var hold = known && building.hp < s.hp ? AttackedSeconds : Mathf.Max(0f, s.hold - FirstMatchMotion.FrameSeconds);
            struck[building.id] = (building.hp, hold);
            if (hold > 0f) return true;
            if (state != null)
                foreach (var u in state.units)
                    if (u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && u.work == building.id && u.order == "Attack") return true;
            return false;
        }

        public void Paint(MatchState state, MatchUnit building, Camera camera, Transform art, List<Vector2> fighting, List<Vector2> ownFighting = null)
        {
            var calm = Calm; var full = calm ? Alpha : ClassicAlpha;
            var id = building.id; var attacked = Attacked(state, building); var weakest = attacked ? AttackedAlpha : full;
            var renderer = art.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return;
            var wall = FirstMatchRaces.IsWall(building.kind);
            var covers = !Off && !(calm && wall) && Covers(camera, art.position, renderer.sprite.bounds, art.localScale, calm && ownFighting != null ? ownFighting : fighting);
            var hides = false; var box = Box(camera, art.position, renderer.sprite.bounds, art.localScale);
            if (!wall)
            {
                drawnNow.Add((id, art.position.z, box));
                hides = !Off && HidesAny(id, art.position.z, box, calm && FirstMatchRaces.IsHeadquarters(building.kind));
            }
            if (hides && !covers && !attacked) weakest = HidingAlpha;
            if (!roofs.TryGetValue(id, out var roof)) roof = (1f, 0f, box, frame);
            var dt = FirstMatchMotion.FrameSeconds;
            var wants = !Off && (covers || hides) && !(calm && Blocked(id, art.position.z, box));
            roof.hold = Off ? 0f : wants ? HoldSeconds : Mathf.Max(0f, roof.hold - dt);
            var goal = roof.hold > 0f ? weakest : 1f;
            roof.alpha = FirstMatchMotion.Timed && !FirstMatchCombatFx.ReducedMotion ? Mathf.MoveTowards(roof.alpha, goal, dt * (1f - full) / FadeSeconds) : goal;
            roof.box = box; roof.frame = frame;
            roofs[id] = roof;
            renderer.sharedMaterial = FirstMatchAtlasArt.Roof(renderer.sharedMaterial, roof.hold > 0f || roof.alpha < 1f); // the see-through material also at full strength: fighters stay on top
            if (roof.alpha < 1f) { var c = renderer.color; c.a *= roof.alpha; renderer.color = c; }
        }

        // A fighter stands behind the building (farther from the camera) and the middle of its body is inside the drawing.
        static bool Covers(Camera camera, Vector3 pivot, Bounds sprite, Vector3 scale, List<Vector2> fighting)
        {
            var up = camera.transform.up;
            float x = pivot.x, v = Vector3.Dot(pivot, up);
            float left = x + sprite.min.x * scale.x, right = x + sprite.max.x * scale.x;
            float bottom = v + sprite.min.y * scale.y, top = v + sprite.max.y * scale.y;
            foreach (var feet in fighting)
            {
                if (feet.y <= pivot.z || feet.x < left || feet.x > right) continue;
                var body = .18f * up.y + feet.y * up.z + BodyHeight;
                if (body >= bottom && body <= top) return true;
            }
            return false;
        }

        public void Clear() { roofs.Clear(); struck.Clear(); drawnLast.Clear(); drawnNow.Clear(); asking.Clear(); asked.Clear(); ghost = null; }
    }
}
