using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-537: the finds of a mission (chest, cart, shrine, cage, bell) on their area's centre, with the campaign scenery
    // of AI-541 (a chest is still a crate and what spills from it). A gold mark floats over one that is still shut; lit ones glow. They do not block and are only drawn once explored.
    public sealed partial class FirstMatchRuntime
    {
        sealed class FindProp
        {
            public int area, cell, state = -1;
            public GameObject root;
            public SpriteRenderer mark, glow;
        }

        readonly List<FindProp> finds = new List<FindProp>();
        MatchState findsMatch;
        static Sprite findMark, findGlow;

        void MissionPropsFrame()
        {
            if (!ReferenceEquals(findsMatch, state) || !InMission) ClearFinds();
            if (!InMission || gameCamera == null) return;
            var d = FirstMatchMissions.Of(state);
            if (d == null) return;
            presentation?.SetCampaignGroundTint(state);
            if (findsMatch == null)
            {
                findsMatch = state;
                for (int i = 0; i < d.areas.Length; i++)
                    if (d.areas[i].prop != null)
                        finds.Add(new FindProp { area = i, cell = d.areas[i].CentreY * FirstMatchTerrain.Width(state) + d.areas[i].CentreX });
            }
            foreach (var f in finds)
            {
                var area = d.areas[f.area];
                int now = f.area < state.mission.props.Length ? state.mission.props[f.area] : 0;
                if (now == (int)MissionPropState.Lit && Scenes.BeforePropLight(state, area.name)) now = (int)MissionPropState.Closed;
                // The scripted discoveries can be scouted before the story puts
                // their props on the board. Leave them absent until that beat.
                bool hidden = d == Mission04.Def && area.name == "wagon" && !Mission04.WagonArrived(state)
                    || d == Mission05.Def && area.name == "chest" && !Mission05.ChestFound(state);
                if (hidden)
                {
                    if (f.root != null) f.root.SetActive(false);
                    continue;
                }
                bool explored = f.cell >= 0 && f.cell < state.humanVisibility.Length && state.humanVisibility[f.cell] > 0;
                bool opened = explored && f.root != null && f.root.activeSelf && f.state != now &&
                    now == (int)MissionPropState.Open && (d == Mission04.Def || d == Mission05.Def || d == Mission06.Def);
                if (f.root == null || f.state != now) BuildFind(f, area, (MissionPropState)now);
                f.root.SetActive(explored);
                if (opened) PlayWorld(SoundCue.Place, area.CentreX, area.CentreY);
                if (!explored) continue;
                float beat = FirstMatchComfort.Calm ? 0f : Mathf.Sin(Time.unscaledTime * 3f);
                if (f.mark != null) f.mark.transform.localPosition = new Vector3(0, 0, 0) + gameCamera.transform.up * (1.25f + .07f * beat);
                if (f.glow != null) f.glow.color = new Color(1f, .82f, .35f, .5f + .12f * beat);
            }
        }

        void ClearFinds()
        {
            foreach (var f in finds) if (f.root != null) Destroy(f.root);
            finds.Clear(); findsMatch = null;
        }

        void BuildFind(FindProp f, MissionArea area, MissionPropState now)
        {
            if (f.root != null) Destroy(f.root);
            f.mark = f.glow = null; f.state = (int)now;
            f.root = new GameObject("find " + area.prop);
            f.root.transform.position = new Vector3(area.CentreX, FirstMatchEnvArt.GroundY, area.CentreY);
            bool open = now == MissionPropState.Open, lit = now == MissionPropState.Lit;
            // the campaign's own scenery: a different picture for each state
            switch (area.prop)
            {
                case "chest": FindPart(f, "decor", "crate", 1.7f, default, open ? new Color(.6f, .56f, .5f) : Color.white); if (open) FindPart(f, "campaign", "loot", 1f, new Vector2(.5f, -.2f), Color.white); break;
                case "cart": FindPart(f, "campaign", open ? "cart_open" : "cart_closed", 1f, default, Color.white); break;
                case "shrine": FindPart(f, "campaign", lit ? "shrine_stone_lit" : "shrine_stone", 1f, default, Color.white); break;
                case "cage": FindPart(f, "campaign", open ? "pen_gate_open" : "pen_gate_closed", 1f, default, Color.white); break;
                default: FindPart(f, "campaign", open || lit ? "belfry_restored" : "belfry_silent", .8f, default, Color.white); break;
            }
            if (lit)
            {
                f.glow = FindSprite(f, "glow", findGlow != null ? findGlow : findGlow = Glow(), FirstMatchEnvArt.YOrder - 1, 2.6f);
                f.glow.transform.localPosition = gameCamera.transform.up * .4f;
            }
            if (now == MissionPropState.Closed) f.mark = FindSprite(f, "gold mark", findMark != null ? findMark : findMark = Mark(), 30, .42f);
        }

        void FindPart(FindProp f, string sheet, string variant, float size, Vector2 offset, Color tint)
        {
            if (!FirstMatchEnvArt.Still(sheet, variant, out var sprite, out float scale)) return;
            var r = FindSprite(f, variant, sprite, FirstMatchEnvArt.YOrder, scale * size);
            r.transform.localPosition = new Vector3(offset.x, 0, offset.y); r.color = tint;
        }

        SpriteRenderer FindSprite(FindProp f, string name, Sprite sprite, int order, float scale)
        {
            var go = new GameObject(name); go.transform.SetParent(f.root.transform, false);
            go.transform.rotation = gameCamera.transform.rotation; go.transform.localScale = Vector3.one * scale;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingOrder = order;
            return r;
        }

        static Sprite Mark()
        {
            const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(x + .5f - n / 2f) / (n * .36f) + Mathf.Abs(y + .5f - n / 2f) / (n * .48f);
                t.SetPixel(x, y, d > 1f ? Color.clear : d > .72f ? new Color(.25f, .16f, .04f) : x < n / 2 ? new Color(1f, .9f, .45f) : new Color(.93f, .68f, .18f));
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }

        static Sprite Glow()
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + .5f - n / 2f, y + .5f - n / 2f).magnitude / (n / 2f), a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
        }
    }
}
