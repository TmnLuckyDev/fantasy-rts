using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-478: where a new match looks. The zoom is already the nearest one, so only the place is chosen: the explored land fills the view as far as it
    // can, with the Hall, the own units and the start mine and quarry above the panel. Presentation only; it reads the explored grid and nothing hidden.
    public sealed partial class FirstMatchRuntime
    {
        public const int StartFrameTicks = 100; // a match older than 5 s is being resumed: it opens on the Hall as before
        public const float StartReach = 10f, StartStep = .5f; // how far from the Hall the view may be placed, in cells

        // What has to be seen: a point on the ground and how much picture stands to its sides, above it and below it (cells on the ground).
        public struct StartMust { public float x, y, side, above, below, weight; }

        void FrameStart()
        {
            if (density || state.tick >= StartFrameTicks || state.humanVisibility == null || state.humanVisibility.Length != W * H) return;
            var must = new List<StartMust>();
            foreach (var u in state.units)
            {
                if (u.team != FirstMatchRaces.PlayerTeam || u.hp <= 0) continue;
                if (FirstMatchSimulation.IsHeadquarters(u)) must.Add(new StartMust { x = u.x, y = u.y, side = 2.4f, above = 3.4f, below = .8f, weight = 1000f });
                else must.Add(new StartMust { x = u.x, y = u.y, side = .6f, above = 1.7f, below = .3f, weight = 10f });
            }
            foreach (var site in FirstMatchKnownDeposits.StartSites(state)) must.Add(new StartMust { x = site.x, y = site.y, side = 1.4f, above = 2.2f, below = .8f, weight = 100f });
            var h = Hud();
            // the goal line and the small map hang over the top of the land
            float covered = h.MiniBig.width > 0 ? (h.MiniBig.yMax - h.Top.yMax) * h.Scale : 0f;
            gameCamera.transform.position = StartFrame(gameCamera.transform.position, gameCamera.transform.eulerAngles.x, gameCamera.orthographicSize,
                gameCamera.pixelWidth, gameCamera.pixelHeight, h.BottomPixels, h.TopPixels, covered, state.humanVisibility, W, H, must);
        }

        // The camera place within StartReach of `position` (kept on the map) that shows the most: first what must be seen, then explored cells, then the
        // explored land's middle. Cells under the covered strip at the top count for little.
        public static Vector3 StartFrame(Vector3 position, float pitch, float size, float screenW, float screenH, float bottomPx, float topPx, float coveredPx,
            int[] fog, int mapW, int mapH, IList<StartMust> must)
        {
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), forward = position.y * Mathf.Cos(pitch * Mathf.Deg2Rad) / sin;
            float unit = 2f * size / Mathf.Max(1f, screenH), halfW = unit * screenW * .5f;
            float low = (bottomPx - screenH * .5f) * unit / sin, high = (screenH * .5f - topPx) * unit / sin, clear = high - coveredPx * unit / sin;
            float sumX = 0, sumY = 0; int known = 0;
            for (int i = 0; i < fog.Length; i++) if (fog[i] > 0) { sumX += i % mapW; sumY += i / mapW; known++; }
            if (known == 0) return position;
            float midX = sumX / known, midY = sumY / known;
            var best = position; float bestScore = float.MinValue;
            int steps = Mathf.RoundToInt(StartReach / StartStep);
            for (int j = -steps; j <= steps; j++)
            for (int i = -steps; i <= steps; i++)
            {
                var p = ClampToMap(position + new Vector3(i * StartStep, 0, j * StartStep), pitch, size, screenW, screenH, bottomPx, topPx, mapW, mapH);
                float left = p.x - halfW, right = p.x + halfW, near = p.z + forward + low, far = p.z + forward + high, open = p.z + forward + clear;
                float score = 0;
                for (int n = 0; n < must.Count; n++)
                {
                    var m = must[n];
                    if (m.x - m.side >= left && m.x + m.side <= right && m.y - m.below >= near && m.y + m.above <= open) score += m.weight * 1000f;
                }
                int x0 = Mathf.Max(0, Mathf.CeilToInt(left)), x1 = Mathf.Min(mapW - 1, Mathf.FloorToInt(right));
                int y0 = Mathf.Max(0, Mathf.CeilToInt(near)), y1 = Mathf.Min(mapH - 1, Mathf.FloorToInt(far));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (fog[y * mapW + x] > 0) score += y > open ? .3f : 1f;
                float dx = (left + right) * .5f - midX, dz = (near + open) * .5f - midY;
                score -= .1f * Mathf.Sqrt(dx * dx + dz * dz);
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }
    }
}
