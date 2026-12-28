using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-301i: a kit skill is seen when it is used, for both seats: the hero skill's sign and name, the painted marks while its window is
    // open, and what it leaves on the land (a banner, spikes). Read from the state only; nothing here decides anything.
    public sealed partial class FirstMatchCombatFx
    {
        const int KitDecals = 2 * 5; // per seat: one banner and four spikes
        readonly SpriteRenderer[] kitDecals = new SpriteRenderer[KitDecals];
        static Sprite bannerArt, spikeArt;
        public int KitSignsShown { get; private set; }

        public int ActiveKitDecals { get { var n = 0; foreach (var d in kitDecals) if (d != null && d.enabled) n++; return n; } }

        void ClearKits() { foreach (var d in kitDecals) if (d != null) d.enabled = false; }

        void Decal(int i, Sprite art, Vector3 at, Quaternion turn, float scale, Color tint, int order)
        {
            var d = kitDecals[i];
            if (d == null)
            {
                if (root == null) return;
                var go = new GameObject("kit mark"); go.transform.SetParent(root.transform, false);
                d = kitDecals[i] = go.AddComponent<SpriteRenderer>();
            }
            d.sprite = art; d.color = tint; d.sortingOrder = order; d.enabled = true;
            d.transform.position = at; d.transform.rotation = turn; d.transform.localScale = Vector3.one * scale;
        }

        void ObserveKits(MatchState s, float now)
        {
            ClearKits();
            var k = s.kits; if (k == null || k.version != FirstMatchKits.Version) return;
            for (var team = 0; team < 2; team++)
            {
                var kit = FirstMatchKits.HeroOfSeat(s, team); if (kit == null) continue;
                Track hero = null;
                for (var i = 0; i < s.units.Count; i++)
                {
                    var u = s.units[i];
                    if (u.team == team && u.hp > 0 && u.kind == kit.Kind) { tracks.TryGetValue(u.id, out hero); break; }
                }
                if (hero == null) continue;
                for (var slot = 0; slot < FirstMatchKits.Slots; slot++)
                {
                    var at = team * FirstMatchKits.Slots + slot; var id = k.skill[at];
                    if (id == 0 || (k.learned[team] & (1 << slot)) == 0) continue;
                    var d = FirstMatchKits.Table.Skill(id);
                    if (id == FirstMatchKits.Scavenger)
                    {
                        // a kill's heal, not the slow one of a hero at rest
                        if (hero.gain >= d.Power && s.heroes?.recover != null && s.tick < s.heroes.recover[team] && Visible(hero)) Burst(hero, now, FxId.heal);
                        continue;
                    }
                    if (d.Kind == SkillKinds.Passive || k.ready[at] == 0) continue;
                    var open = s.tick < k.until[at];
                    if (Fresh(s, -10 - at, k.ready[at] - d.Cooldown)) KitCast(s, team, hero, slot, d, now);
                    if (open) KitWindow(s, team, hero, slot, d);
                }
            }
        }

        static Vector3 Land(int x, int y, float height) => new Vector3(x, height, y);

        void KitCast(MatchState s, int team, Track hero, int slot, SkillDef d, float now)
        {
            var at = team * FirstMatchKits.Slots + slot;
            if (Visible(hero))
            {
                KitSignsShown++;
                CastRing(hero, d.Id == FirstMatchKits.RallyingHorn || d.Id == FirstMatchKits.BannerPlant ? d.Radius : ShortRing, RingColour(d.Key), now);
                Announce(hero, d.Key, d.Name, now);
            }
            if (d.Id == FirstMatchKits.HurledAxe)
            {
                // the struck one: the enemy inside the throw that lost the most this tick
                Track hit = null;
                foreach (var t in tracks.Values) if (t.team != team && t.dhp > 0 && Near(hero, t, d.Radius) && (hit == null || t.dhp > hit.dhp)) hit = t;
                if (hit != null && (Visible(hero) || Visible(hit))) KitThrow(hero, hit, now);
            }
            else if (d.Id == FirstMatchKits.FirePot && s.kits.burn != null)
                for (var i = team * 4; i < team * 4 + 4; i++) { if (tracks.TryGetValue(s.kits.burn[i], out var t) && Visible(t)) MagicBurst(t, now, FxId.hit_magic_orc); }
            else if (d.Id == FirstMatchKits.SpottersFlare && team == FirstMatchRaces.PlayerTeam)
            {
                int cell = s.kits.data[at];
                Paint(Impact, FxId.hit_magic_human, now, BurstSeconds, Land(cell & 1023, cell >> 10, .6f), FirstMatchFxArt.Scale * 3f, 23);
                var ring = Paint(Ring, FxId.ability_ring, now, RingSeconds, Land(cell & 1023, cell >> 10, .18f), RingScale(FirstMatchSkills.FlareCells * FirstMatchCombat.UnitsPerCell), 3);
                ring.flag = -1; ring.color = RingColour(d.Key);
            }
        }

        void KitThrow(Track from, Track to, float now)
        {
            const float flight = .25f;
            var it = Begin(items, ref cursor, Arrow, now, flight, FirstMatchFxArt.Still(FxId.throwing_axe), 22);
            it.v = (int)FxId.throwing_axe; it.flag = Painted; it.p0 = World(from, 1f); it.p1 = World(to, .8f); it.a = 1f;
            if (cam != null) it.rot = Heading(it, 0f);
            it.tr.localScale = Vector3.one * FirstMatchFxArt.Scale * FirstMatchFxArt.ShotScale(FxId.throwing_axe) * 1.4f;
        }

        void KitWindow(MatchState s, int team, Track hero, int slot, SkillDef d)
        {
            var at = team * FirstMatchKits.Slots + slot; var data = s.kits.data[at];
            switch (d.Id)
            {
                case FirstMatchKits.Brace: if (Visible(hero)) AddMark(hero.id, FxId.mark_shield); break;
                case FirstMatchKits.Quickdraw: if (Visible(hero)) AddMark(hero.id, FxId.mark_aim); break;
                case FirstMatchKits.BloodRush: if (Visible(hero)) AddMark(hero.id, FxId.mark_rage); break;
                case FirstMatchKits.PaceBreaker: if (Visible(hero)) AddMark(hero.id, FxId.mark_speed); break;
                case FirstMatchKits.RallyingHorn: KitTroops(s, team, hero.x, hero.y, d.Radius, FxId.mark_speed); break;
                case FirstMatchKits.BannerPlant:
                {
                    int x = data & 0xFFFF, y = data >> 16;
                    if (team == FirstMatchRaces.PlayerTeam || Seen(Land(x, y, 0f)))
                        Decal(team * 5, BannerArt(), Land(x, y, .1f), cam != null ? cam.transform.rotation : Quaternion.identity, 1.9f, FirstMatchAtlasArt.SeatStep(FirstMatchSeatColour.Of(team), 1), 20);
                    KitTroops(s, team, x, y, d.Radius, FxId.mark_shield);
                    break;
                }
                case FirstMatchKits.CaltropLine:
                {
                    int cx = data & 1023, cy = data >> 10 & 1023, dx = (data >> 20 & 3) - 1, dy = (data >> 22 & 3) - 1;
                    for (var i = -1; i <= 2; i++)
                    {
                        var spot = Land(cx + dx * i, cy + dy * i, .08f);
                        if (team == FirstMatchRaces.PlayerTeam || Seen(spot)) Decal(team * 5 + 2 + i, SpikeArt(), spot, Quaternion.Euler(90f, 0f, 0f), 1f, Color.white, 3);
                    }
                    break;
                }
                case FirstMatchKits.FirePot:
                    if (s.kits.burn != null)
                        for (var i = team * 4; i < team * 4 + 4; i++) if (tracks.TryGetValue(s.kits.burn[i], out var t) && t.entity != null && t.entity.hp > 0 && Visible(t)) AddMark(t.id, FxId.fire_small);
                    break;
            }
        }

        void KitTroops(MatchState s, int team, int x, int y, int radius, FxId mark)
        {
            var centre = new MatchUnit { x = x, y = y };
            for (var i = 0; i < s.units.Count; i++)
            {
                var u = s.units[i];
                if (u.team == team && u.hp > 0 && FirstMatchAbilities.Troop(u) && FirstMatchAbilities.Px2(centre, u) <= (long)radius * radius &&
                    tracks.TryGetValue(u.id, out var t) && Visible(t)) AddMark(u.id, mark);
            }
        }

        // A pole with a swallow-tailed cloth; the cloth is light so the seat colour tints it.
        static Sprite BannerArt()
        {
            if (bannerArt != null) return bannerArt;
            const int n = 48;
            return bannerArt = Painted48("ai301i-banner", new Vector2(.3f, .05f), (x, y) =>
            {
                if (x >= 12 && x <= 16 && y >= 2 && y <= n - 3) return new Color32(92, 66, 40, 255);
                if (x > 16 && x <= 44 && y >= 24 && y <= 44)
                {
                    if (x > 30 && Mathf.Abs(y - 34) < (x - 30) * .7f) return default;
                    byte light = x < 19 || y > 41 || y < 27 ? (byte)170 : (byte)255;
                    return new Color32(light, light, light, 255);
                }
                if (x >= 11 && x <= 17 && y > n - 5) return new Color32(230, 190, 90, 255);
                return default;
            });
        }

        // Three iron spikes on the ground.
        static Sprite SpikeArt()
        {
            if (spikeArt != null) return spikeArt;
            return spikeArt = Painted48("ai301i-spikes", new Vector2(.5f, .5f), (x, y) =>
            {
                for (var i = 0; i < 3; i++)
                {
                    float cx = i == 0 ? 13 : i == 1 ? 34 : 24, cy = i == 0 ? 12 : i == 1 ? 16 : 30, up = y - cy, off = Mathf.Abs(x - cx);
                    if (up >= -2 && up <= 14 && off <= 6f * (1f - Mathf.Max(0f, up) / 14f) + 1.5f)
                        return off > 6f * (1f - Mathf.Max(0f, up) / 14f) || up < 0 ? new Color32(30, 30, 34, 230) : x < cx ? new Color32(222, 228, 236, 255) : new Color32(132, 140, 152, 255);
                }
                return default;
            });
        }

        static Sprite Painted48(string name, Vector2 pivot, System.Func<int, int, Color32> ink)
        {
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) px[y * n + x] = ink(x, y);
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), pivot, n);
        }
    }
}
