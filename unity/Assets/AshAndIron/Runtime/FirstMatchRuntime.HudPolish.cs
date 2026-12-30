using System.Collections.Generic;
using System.Text.RegularExpressions;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-392: tap cover, camera bounds and small HUD fixes. Presentation, input and camera only; nothing here writes the match.
    public sealed partial class FirstMatchRuntime
    {
        MatchUnit tapCover; // the building painted under the current tap; only read while that tap is resolved

        // The front-most visible building (Halls included) with an opaque pixel under the point; null = none.
        Vector2 coverPoint; // AI-448: the tap CoverAt was asked about
        MatchUnit CoverAt(Vector2 screen)
        {
            coverPoint = screen;
            if (state == null || gameCamera == null || presentation == null) return null;
            MatchUnit best = null; SpriteRenderer front = null;
            void Try(MatchUnit b)
            {
                if (b.hp <= 0) return;
                if (b.team != 0 && !(FirstMatchSimulation.IsHeadquarters(b) ? FirstMatchSimulation.TeamSees(state, 0, b) : FirstMatchTerrain.Fog(state, b.x, b.y) == 2)) return;
                var sr = BodyRenderer(b.id);
                if (sr == null || !TexelAt(sr, screen, out int px, out int py) || !FirstMatchSpriteAlpha.Opaque(sr.sprite, px, py)) return;
                if (front != null && !DrawnOver(sr, front)) return;
                best = b; front = sr;
            }
            foreach (var b in state.buildings) Try(b);
            foreach (var u in state.units) if (FirstMatchSimulation.IsHeadquarters(u)) Try(u);
            return best;
        }

        SpriteRenderer BodyRenderer(int id)
        {
            if (!views.TryGetValue(id, out var v) || v == null || !v.activeInHierarchy) return null;
            var art = v.transform.Find("painted sprite"); var sr = art != null ? art.GetComponent<SpriteRenderer>() : null;
            return sr != null && sr.sprite != null ? sr : null;
        }

        // The draw order the camera uses: sorting order first, then (atlas y-sort, one shared order) the lower foot, which is the smaller z.
        static bool DrawnOver(SpriteRenderer a, SpriteRenderer b) => a.sortingOrder != b.sortingOrder ? a.sortingOrder > b.sortingOrder : a.transform.position.z < b.transform.position.z;

        // True when the tapped point of this unit is hidden by `cover`: it cannot win the tap, the building does.
        bool Covered(MatchUnit u, MatchUnit cover)
        {
            if (cover == null || FirstMatchRaces.Of(u.kind).IsStructure) return false;
            var unit = BodyRenderer(u.id); var building = BodyRenderer(cover.id);
            if (unit == null || building == null || building.color.a <= .5f || !DrawnOver(building, unit)) return false; // AI-397: a faded roof hides nobody
            return armed.Length > 0 || !OutlineAt(unit, coverPoint);
        }

        // AI-448: the unit's outline is what the player sees there, so a selecting tap on its drawing is not the building's. Armed orders keep AI-392.
        bool OutlineAt(SpriteRenderer unit, Vector2 screen)
        {
            if (!FirstMatchRoofFade.Calm) return false;
            var outline = unit.transform.Find("occlusion silhouette");
            return outline != null && outline.gameObject.activeSelf && TexelAt(unit, screen, out int px, out int py) && FirstMatchSpriteAlpha.Opaque(unit.sprite, px, py);
        }

        // The sprite texel under a screen point on the billboard plane; false = outside the sprite's frame.
        bool TexelAt(SpriteRenderer sr, Vector2 screen, out int px, out int py)
        {
            px = py = 0;
            var sp = sr.sprite; var t = sr.transform; var ray = gameCamera.ScreenPointToRay(screen); var plane = new Plane(t.forward, t.position);
            if (!plane.Raycast(ray, out var enter)) return false;
            var d = ray.GetPoint(enter) - t.position; var sc = t.lossyScale;
            float lx = Vector3.Dot(d, t.right) / Mathf.Max(sc.x, .0001f), ly = Vector3.Dot(d, t.up) / Mathf.Max(sc.y, .0001f); if (sr.flipX) lx = -lx;
            var r = sp.rect; px = Mathf.FloorToInt(r.x + sp.pivot.x + lx * sp.pixelsPerUnit); py = Mathf.FloorToInt(r.y + sp.pivot.y + ly * sp.pixelsPerUnit);
            return px >= r.x && py >= r.y && px < r.xMax && py < r.yMax;
        }

        // Camera position whose view of the land between the HUD bars stays on the map; an axis the map cannot fill is centred.
        public static Vector3 ClampToMap(Vector3 position, float pitch, float size, float screenW, float screenH, float bottomPx, float topPx, int mapW, int mapH)
        {
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), forward = position.y * Mathf.Cos(pitch * Mathf.Deg2Rad) / sin;
            float unit = 2f * size / Mathf.Max(1f, screenH), halfW = unit * screenW * .5f;
            float low = (bottomPx - screenH * .5f) * unit / sin, high = (screenH * .5f - topPx) * unit / sin;
            position.x = InMap(position.x, -halfW, halfW, mapW);
            position.z = InMap(position.z + forward, low, high, mapH) - forward;
            return position;
        }

        // AI-462: the land between the bars always holds an explored cell, at least ExploredInset cells inside it, so the camera cannot end up on
        // nothing but black. The smallest move that does it; only the explored cells count, so nothing unexplored steers the camera.
        public const float ExploredInset = 4f;
        public static Vector3 KeepExplored(Vector3 position, float pitch, float size, float screenW, float screenH, float bottomPx, float topPx, int[] fog, int mapW, int mapH)
        {
            if (fog == null || fog.Length != mapW * mapH) return position;
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), forward = position.y * Mathf.Cos(pitch * Mathf.Deg2Rad) / sin;
            float unit = 2f * size / Mathf.Max(1f, screenH), halfW = unit * screenW * .5f;
            float low = (bottomPx - screenH * .5f) * unit / sin, high = (screenH * .5f - topPx) * unit / sin;
            float ix = Mathf.Min(ExploredInset, halfW), iz = Mathf.Min(ExploredInset, (high - low) * .5f);
            float left = position.x - halfW + ix, right = position.x + halfW - ix, near = position.z + forward + low + iz, far = position.z + forward + high - iz;
            int cx = Mathf.RoundToInt((left + right) * .5f), cy = Mathf.RoundToInt((near + far) * .5f);
            if (cx >= 0 && cy >= 0 && cx < mapW && cy < mapH && cx >= left && cx <= right && cy >= near && cy <= far && fog[cy * mapW + cx] > 0) return position; // the usual case
            float best = float.MaxValue, mx = 0, mz = 0;
            for (int i = 0; i < fog.Length; i++)
            {
                if (fog[i] <= 0) continue;
                int x = i % mapW, y = i / mapW;
                float dx = x < left ? x - left : x > right ? x - right : 0, dz = y < near ? y - near : y > far ? y - far : 0, d = dx * dx + dz * dz;
                if (d >= best) continue;
                best = d; mx = dx; mz = dz;
                if (d == 0) break;
            }
            position.x += mx; position.z += mz;
            return position;
        }

        static float InMap(float centre, float low, float high, int cells)
        {
            float min = -.5f - low, max = cells - .5f - high;
            return min > max ? (min + max) * .5f : Mathf.Clamp(centre, min, max);
        }

        // Every new or loaded match opens on the player's own Hall at the default zoom.
        void CentreOnHome()
        {
            if (gameCamera == null || state == null) return;
            overviewOpen = false;
            gameCamera.orthographicSize = AwarenessMinZoom();
            var hall = state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            var terrain = FirstMatchTerrain.Of(state);
            if (hall == null && InMission && MissionHome() is { } home) // AI-525: without a base the camera starts at the hero
            {
                gameCamera.transform.position = new Vector3(home.x, gameCamera.transform.position.y, home.y - CameraGroundForward);
                ClampCamera();
                return;
            }
            if (hall == null && terrain == null) return;
            int x, y;
            if (hall != null) { x = hall.x; y = hall.y; } else terrain.Base(FirstMatchRaces.PlayerTeam, out x, out y);
            gameCamera.transform.position = new Vector3(x, gameCamera.transform.position.y, y - CameraGroundForward);
            ClampCamera();
            FrameStart(); // AI-478: a new match shows as much of the explored land as it can
            ClampCamera();
        }

        // The rally line and flag stay on the land: both ends are cut to the band between the top and bottom bars (screen pixels, y down).
        public static bool ClipToBand(ref Vector2 a, ref Vector2 b, float top, float bottom)
        {
            float t0 = 0f, t1 = 1f, dy = b.y - a.y;
            if (Mathf.Abs(dy) < .0001f) return a.y >= top && a.y <= bottom;
            float u = (top - a.y) / dy, v = (bottom - a.y) / dy;
            t0 = Mathf.Max(t0, Mathf.Min(u, v)); t1 = Mathf.Min(t1, Mathf.Max(u, v));
            if (t0 >= t1) return false;
            var from = a; var d = b - a;
            a = from + d * t0; b = from + d * t1;
            return true;
        }

        public static Rect ClipRectToBand(Rect r, float top, float bottom) =>
            r.yMax <= top || r.y >= bottom ? default : Rect.MinMaxRect(r.xMin, Mathf.Max(r.yMin, top), r.xMax, Mathf.Min(r.yMax, bottom));

        // STOP BUILDING on a three-wide row (walls): the kind icon has its own column, the label starts after it.
        public const float StopIconColumn = 38f;
        public static Rect StopIconRect(Rect slot, bool narrow) => narrow ? new Rect(slot.x + 6, slot.y + (slot.height - 28) * .5f, 28, 28) : new Rect(slot.x + 8, slot.y + (slot.height - 32) * .5f, 32, 32);
        GUIStyle stopIconStyle;
        GUIStyle StopIconStyle() => stopIconStyle ??= new GUIStyle(stopBuildingStyle) { padding = new RectOffset((int)StopIconColumn, 2, 0, 0) };
        bool NarrowStop(string id) => id == FirstMatchCommandCard.StopBuilding && placing.Active && card.LowerCols > 1;

        Rect lowChip; // AI-427: the chip under the header, while it is drawn there
        Rect attackWords; // AI-460: the attack words in the message place, while drawn
        public static Rect LowAttackChip(HudLayout h, bool wideMap, bool online) =>
            new Rect(h.Notice.x, wideMap ? h.MiniBig.yMax + FirstMatchHud.Gap : h.Top.yMax + FirstMatchHud.Gap + (online ? FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 6 : 0), Mathf.Max(124, FirstMatchHud.FontUnits(h.CssScale) * 9.5f), h.ControlH); // AI-488: LAST ATTACK was cut in large text

        // Nothing to jump to: no attack yet, the match is over, or the attacked spot is already on screen.
        bool ShowLastAttack(HudLayout h)
        {
            if (!attackAlert.HasLast || MatchView.Outcome != ViewOutcome.None) return false;
            if (gameCamera == null) return true;
            var sp = gameCamera.WorldToScreenPoint(new Vector3(attackAlert.LastX, .4f, attackAlert.LastY));
            return !(sp.z > 0 && FirstMatchAttackAlert.InLand(sp.x, sp.y, gameCamera.pixelWidth, gameCamera.pixelHeight, h.BottomPixels, h.TopPixels));
        }

        // The training strip has its own cancel and shows the queue, so the card's CANCEL (n) and "Queue n" are not repeated beside it.
        bool CardSlotHidden(string id) => MissionHides(id) || // AI-525
            id == FirstMatchCommandCard.Cancel && card != null && card.Producer > 0 && TrainStripVisible && MatchView.Supports((int)MatchCommandKind.CancelNewest);
        public static string HintWithoutQueue(string hint) => Regex.Replace(hint, @" Queue \d+\.( Now [^%]*%\.)?", "").Trim();
        string CardHint() => card.Producer > 0 && TrainStripVisible ? HintWithoutQueue(card.Hint) : card.Hint;
    }

    // Alpha of a sprite whose texture is not readable (the atlases): read back once per frame sprite, only when a tap lands on it.
    public static class FirstMatchSpriteAlpha
    {
        static readonly Dictionary<Sprite, byte[]> masks = new Dictionary<Sprite, byte[]>();
        public static void Forget() => masks.Clear(); // AI-407: released atlases take their sprites with them

        public static bool Opaque(Sprite sprite, int px, int py)
        {
            var texture = sprite.texture;
            if (texture == null) return true;
            if (texture.isReadable) return texture.GetPixel(px, py).a > .25f;
            if (!masks.TryGetValue(sprite, out var mask)) masks[sprite] = mask = Read(sprite);
            var r = sprite.rect;
            return mask == null || mask[(py - (int)r.y) * (int)r.width + px - (int)r.x] > 64;
        }

        static byte[] Read(Sprite sprite)
        {
            var source = (Texture2D)sprite.texture; var r = sprite.rect;
            int x = (int)r.x, y = (int)r.y, w = (int)r.width, h = (int)r.height;
            Color32[] pixels = null;
#if UNITY_EDITOR
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) // -nographics fixtures: decode the source file
            {
                var path = UnityEditor.AssetDatabase.GetAssetPath(source);
                if (string.IsNullOrEmpty(path)) return null;
                var file = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                file.LoadImage(System.IO.File.ReadAllBytes(path));
                if (file.width == source.width && file.height == source.height)
                {
                    var all = file.GetPixels32(); pixels = new Color32[w * h];
                    for (int row = 0; row < h; row++) System.Array.Copy(all, (y + row) * file.width + x, pixels, row * w, w);
                }
                Object.DestroyImmediate(file);
            }
            else
#endif
            {
                var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var previous = RenderTexture.active;
                Graphics.Blit(source, target); RenderTexture.active = target;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(x, y, w, h), 0, 0); pixels = copy.GetPixels32();
                RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target);
                if (Application.isPlaying) Object.Destroy(copy); else Object.DestroyImmediate(copy);
            }
            if (pixels == null) return null;
            var alpha = new byte[pixels.Length];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = pixels[i].a;
            return alpha;
        }
    }
}
