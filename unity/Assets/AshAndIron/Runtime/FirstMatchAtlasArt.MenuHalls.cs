using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-452: the painted main hall on the lobby's race cards. Each hall is drawn once, in its race's own colour, into a small picture that is kept; its
    // atlas is let go again unless the match holds it, so the menu keeps five small pictures and no sheets. Nothing is read before a card first asks:
    // the first menu frame shows the old icons and the halls arrive one at a time in the background. Null (classic art, a missing file, not ready) = old icon.
    public static partial class FirstMatchAtlasArt
    {
        public const int MenuHallSize = 256; // mipmapped, so it stays smooth at 36 to 130 device pixels
        public const float SoldierWide = 1.15f;
        static readonly Dictionary<string, RenderTexture> menuHalls = new Dictionary<string, RenderTexture>();
        static readonly List<string> hallQueue = new List<string>();
        static readonly HashSet<string> hallFailed = new HashSet<string>();
        static ResourceRequest hallColour, hallMask;
        static string hallReading;

        // The card's picture of a race's hall; asking queues it.
        public static Texture MenuHall(string race)
        {
            if (!Enabled || race == null || hallFailed.Contains(race)) return null;
            if (menuHalls.TryGetValue(race, out var rt) && rt != null && rt.IsCreated()) return rt;
            if (!hallQueue.Contains(race)) hallQueue.Add(race);
            return null;
        }

        // AI-463: the race card shows the race's own basic soldier.
        public static Texture MenuRacePicture(string race) => race == null ? null : MenuHero(race, FirstMatchRaces.Kind(race, Role.Blade));

        // AI-459: the picture of a race's hero for the lobby, kept and let go like the hall's.
        public static Texture MenuHero(string race, string kind) => race == null || kind == null ? null : MenuHall(race + "|" + kind);

        // One step a frame, outside OnGUI: start reading the next hall's textures, or draw the picture once they are in.
        public static void PumpMenuHalls()
        {
            if (hallQueue.Count == 0 || !Enabled) return;
            var key = hallQueue[0]; int cut = key.IndexOf('|'); var race = cut < 0 ? key : key.Substring(0, cut);
            var kind = cut < 0 ? FirstMatchRaces.Kind(race, Role.Headquarters) : key.Substring(cut + 1);
            var name = cut < 0 ? BuildingPrefix(kind, race) : UnitPrefix(kind, race);
            var held = name != null && loaded.ContainsKey(name);
            if (name != null && !held && Application.isPlaying)
            {
                if (hallReading != name) { hallReading = name; hallColour = Resources.LoadAsync<Texture2D>(name + "_atlas"); hallMask = Resources.LoadAsync<Texture2D>(name + "_atlas_mask"); return; }
                if (!hallColour.isDone || !hallMask.isDone) return;
            }
            var a = name == null ? null : Load(name, name, cut < 0);
            if (a == null) hallFailed.Add(key); else menuHalls[key] = HallPicture(a, FirstMatchSeatColour.DefaultFor(race), key, menuHalls.TryGetValue(key, out var old) ? old : null, cut >= 0 && FirstMatchRaces.RoleOf(kind) == Role.Blade);
            if (name != null && !held) Drop(new List<string> { name }, true);
            hallQueue.RemoveAt(0); hallReading = null; hallColour = hallMask = null;
        }

        static RenderTexture HallPicture(Atlas a, int seat, string race, RenderTexture rt, bool soldier)
        {
            var sp = SpriteAt(a, Clip(a, "idle"), 0, 0); var r = sp.textureRect;
            const int n = MenuHallSize;
            if (rt == null) rt = new RenderTexture(n, n, 0, RenderTextureFormat.ARGB32) { name = "ai452-menu-hall " + race, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear };
            rt.Create();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            GL.Clear(false, true, new Color(0, 0, 0, 0));
            GL.PushMatrix(); GL.LoadPixelMatrix(0, n, n, 0);
            // AI-463: the race card's soldier fills its small square: a wide weapon or shield is cut at the sides, never the head or the feet.
            float from = 0f, wide = r.width, side = Mathf.Max(r.width, r.height);
            if (soldier && r.width > r.height * SoldierWide) { side = r.height * SoldierWide; from = Mathf.Clamp(sp.pivot.x - side * .5f, 0f, r.width - side); wide = side; }
            var k = (n - 2f) / side; var w = wide * k; var h = r.height * k;
            Graphics.DrawTexture(new Rect((n - w) * .5f, (n - h) * .5f, w, h), a.colour, new Rect((r.x + from) / a.colour.width, r.y / a.colour.height, wide / a.colour.width, r.height / a.colour.height), 0, 0, 0, 0, Color.white, a.mats[seat]);
            GL.PopMatrix(); RenderTexture.active = prev;
            return rt;
        }

        static void ForgetMenuHalls()
        {
            foreach (var rt in menuHalls.Values) if (rt != null) { rt.Release(); Kill(rt); }
            menuHalls.Clear(); hallQueue.Clear(); hallFailed.Clear(); hallColour = hallMask = null; hallReading = null;
        }
    }
}
