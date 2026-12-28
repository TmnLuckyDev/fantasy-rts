using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-045: hero and unit abilities are visible. Read from the state once per tick (timers, War Cry / Arrow Storm): a ring with the ability's
    // radius at the cast, the effect on the units it hit (heal, raise, chill, magic burst) and a mark over the head of every unit under an open
    // window. Painted art only. Only casters and targets the player sees now are drawn. No allocation once warm.
    public sealed partial class FirstMatchCombatFx
    {
        public const float RingSeconds = .9f, BurstSeconds = .9f, AuraAlpha = .45f, MarkUp = 1.5f, HeroMarkUp = 1.85f;
        public const int MarkSlots = 48, ShortRing = 32 /* Phaser px: a cast without a radius still shows a small ring */;

        // Marks and aura rings are rebuilt every tick and only positioned between ticks.
        struct Mark { public int unit; public FxId id; public float diameter; public Color color; }
        readonly Mark[] marks = new Mark[MarkSlots];
        readonly Item[] markItems = new Item[MarkSlots];
        int markCount;
        readonly Dictionary<int, int> castSeen = new Dictionary<int, int>(64); // unit id, or -1 - team for a classic hero ability, to the cast tick shown

        public int ActiveMarks(FxId id) { var n = 0; for (var i = 0; i < markCount; i++) if (marks[i].id == id) n++; return n; }
        public int ActiveRings => Count(Ring);

        static Color RingColour(string id)
        {
            switch (id)
            {
                case "mend": return new Color(.45f, 1f, .5f);
                case "raise": return new Color(.75f, .45f, 1f);
                case "grave-chill": return new Color(.6f, .9f, 1f);
                case "grave-might":
                case "war-cry":
                case "blood-rush":
                case "hurled-axe":
                case "fire-pot": return new Color(1f, .45f, .25f);
                case "siege-command": return new Color(1f, .62f, .2f);
                case "pace-breaker":
                case "windstride": return new Color(.4f, 1f, .85f);
                default: return new Color(1f, .85f, .35f); // shield, aim, Arrow Storm
            }
        }

        void ObserveAbilities(MatchState s, float now)
        {
            markCount = 0;
            if (!FirstMatchFxArt.On) { ClearKits(); return; }
            ObserveKits(s, now); // AI-301i
            var timers = s.abilities?.timers;
            if (timers != null)
                for (var i = 0; i < timers.Count; i++)
                {
                    var t = timers[i];
                    if (t == null || !tracks.TryGetValue(t.unit, out var caster) || caster.entity == null || caster.entity.hp <= 0) continue;
                    var a = FirstMatchAbilities.Of(caster.kind); if (a == null) continue;
                    var open = s.tick < t.activeUntil;
                    if (Fresh(s, t.unit, t.readyAt - a.Cooldown)) Cast(s, caster, a, now);
                    if (open && Visible(caster)) Window(s, caster, a);
                }
            var h = s.heroes;
            if (h == null || h.ready == null || h.cry == null || h.ready.Length != 2 || h.cry.Length != 2) return;
            for (var team = 0; team < 2; team++)
            {
                var cry = h.cry[team] - FirstMatchHeroes.WarCryTicks;
                var vanguard = ClassicHero(s, team, Role.Vanguard);
                if (vanguard != null)
                {
                    if (s.tick < h.cry[team] && Visible(vanguard)) AddMark(vanguard.id, FxId.mark_rage);
                    if (h.cry[team] > 0 && Fresh(s, -1 - team, cry) && Visible(vanguard)) { CastRing(vanguard, FirstMatchHeroes.WarCryRadius, RingColour("war-cry"), now); Announce(vanguard, "war-cry", "War Cry", now); }
                }
                // Arrow Storm writes only `ready`; a War Cry writes `ready` and `cry` with the same cast tick.
                var shot = h.ready[team] - FirstMatchHeroes.ArrowCooldown;
                if (h.ready[team] == 0 || h.ready[team] - FirstMatchHeroes.WarCryCooldown == cry) continue;
                var pathfinder = ClassicHero(s, team, Role.Pathfinder);
                if (pathfinder == null || !Fresh(s, -3 - team, shot)) continue;
                if (Visible(pathfinder)) { CastRing(pathfinder, FirstMatchHeroes.ArrowRadius, RingColour("arrow-storm"), now); Announce(pathfinder, "arrow-storm", "Arrow Storm", now); }
                var burst = FirstMatchFxArt.Magic(FirstMatchRaces.RaceOf(s, team));
                for (var i = 0; i < s.units.Count; i++)
                    if (Struck(s.units[i], pathfinder, FirstMatchHeroes.ArrowRadius, out var hit)) MagicBurst(hit, now, burst);
            }
        }

        // A cast is shown once, on the tick it happened (or the one after it: orders drain at the start of a tick; a view-fed state may skip ticks, AI-424).
        bool Fresh(MatchState s, int key, int cast)
        {
            if (cast < s.tick - stepped || cast > s.tick) return false;
            if (castSeen.TryGetValue(key, out var last) && last == cast) return false;
            castSeen[key] = cast; return true;
        }

        Track ClassicHero(MatchState s, int team, Role role)
        {
            for (var i = 0; i < s.units.Count; i++)
            {
                var u = s.units[i];
                if (u.team == team && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == role && !FirstMatchAbilities.Has(u.kind)) return tracks.TryGetValue(u.id, out var t) ? t : null;
            }
            return null;
        }

        static bool Near(Track a, Track b, int radius)
        {
            long dx = a.x - b.x, dy = a.y - b.y;
            return (dx * dx + dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell <= (long)radius * radius;
        }

        // An enemy of the caster that lost HP this tick inside the radius and is seen.
        bool Struck(MatchUnit u, Track caster, int radius, out Track t) =>
            tracks.TryGetValue(u.id, out t) && t.team != caster.team && t.dhp > 0 && Near(caster, t, radius) && Visible(t);

        void CastRing(Track caster, int radius, Color colour, float now)
        {
            var it = Paint(Ring, FxId.ability_ring, now, RingSeconds, World(caster, 0), RingScale(radius), 3);
            it.flag = caster.id; it.color = colour;
        }

        // The painted ring is 92 art px wide: scale it to a diameter of twice the radius (32 Phaser px per cell).
        static float RingScale(int radius) => 2f * radius / FirstMatchCombat.UnitsPerCell / (92f / FirstMatchAtlasArt.Ppu);

        void MagicBurst(Track t, float now, FxId id)
        {
            if (t.bigAt == now) return;
            t.bigAt = now;
            Paint(Impact, id, now, FirstMatchFxArt.Seconds(id), World(t, 0) + (cam != null ? cam.transform.up : Vector3.up) * PaintedHitUp, FirstMatchFxArt.Scale, 21);
        }

        // A looping effect on a unit (heal, raise, chill): it follows the unit and fades out.
        void Burst(Track t, float now, FxId id)
        {
            var it = Paint(Anim, id, now, BurstSeconds, World(t, 0), FirstMatchFxArt.Scale * 1.25f, 23);
            it.flag = t.id;
        }

        void Cast(MatchState s, Track caster, FirstMatchAbilities.Ability a, float now)
        {
            if (Visible(caster)) { CastRing(caster, a.Radius > 0 ? a.Radius : ShortRing, RingColour(a.Id), now); Announce(caster, a.Id, a.Name, now); }
            if (a.Id == "mend")
            {
                for (var i = 0; i < s.units.Count; i++)
                    if (tracks.TryGetValue(s.units[i].id, out var t) && t.team == caster.team && t.gain > 0 && Near(caster, t, a.Radius) && Visible(t)) Burst(t, now, FxId.heal);
            }
            else if (a.Id == "raise")
            {
                var raised = s.corpses?.summoned;
                if (raised != null && raised.Count > 0 && raised[raised.Count - 1] != null && tracks.TryGetValue(raised[raised.Count - 1].unit, out var t) && Visible(t)) Burst(t, now, FxId.raise);
            }
            else if (a.Id == "grave-chill")
            {
                for (var i = 0; i < s.units.Count; i++)
                    if (Struck(s.units[i], caster, a.Radius, out var t)) { Burst(t, now, FxId.chill); MagicBurst(t, now, FxId.hit_magic_undead); }
            }
        }

        // The marks and the aura ring of an open window.
        void Window(MatchState s, Track caster, FirstMatchAbilities.Ability a)
        {
            switch (a.Lasts)
            {
                case FirstMatchAbilities.LastsShield: AddMark(caster.id, FxId.mark_shield); break;
                case FirstMatchAbilities.LastsOwnHits:
                case FirstMatchAbilities.LastsOwnHitsReach: AddMark(caster.id, FxId.mark_aim); break;
                case FirstMatchAbilities.LastsOwnHitsKillHeal: AddMark(caster.id, FxId.mark_rage); break;
                case FirstMatchAbilities.LastsArmorAura: AuraMarks(s, caster, a, FxId.mark_shield, false); break;
                case FirstMatchAbilities.LastsSpeedAura: AuraMarks(s, caster, a, FxId.mark_speed, false); break;
                case FirstMatchAbilities.LastsSiegeAura: AddMark(caster.id, FxId.mark_rage); AuraMarks(s, caster, a, FxId.mark_rage, true); break;
            }
        }

        void AuraMarks(MatchState s, Track caster, FirstMatchAbilities.Ability a, FxId mark, bool siegeOnly)
        {
            var colour = RingColour(a.Id); colour.a = AuraAlpha;
            AddEntry(new Mark { unit = caster.id, id = FxId.ability_ring, diameter = RingScale(a.Radius), color = colour });
            for (var i = 0; i < s.units.Count; i++)
            {
                if (!tracks.TryGetValue(s.units[i].id, out var t) || t.team != caster.team || t.entity == null || t.entity.hp <= 0 || !Near(caster, t, a.Radius) || !Visible(t)) continue;
                var row = FirstMatchRaces.Of(t.kind);
                if (!row.IsUnit || row.Role == Role.Worker || FirstMatchRaces.IsShip(t.kind)) continue;
                if (siegeOnly && (row.Role != Role.Siege || t.id == caster.id)) continue;
                AddMark(t.id, mark);
            }
        }

        void AddMark(int unit, FxId id) => AddEntry(new Mark { unit = unit, id = id, color = Color.white });
        void AddEntry(Mark m) { if (markCount < MarkSlots) marks[markCount++] = m; }

        void UpdateMarks(float now, Quaternion camRot)
        {
            var up = camRot * Vector3.up;
            var on = FirstMatchFxArt.On;
            for (var i = 0; i < MarkSlots; i++)
            {
                var it = markItems[i];
                if (!on || i >= markCount || !tracks.TryGetValue(marks[i].unit, out var t)) { if (it != null) it.sr.enabled = false; continue; }
                if (it == null) it = markItems[i] = Create();
                var m = marks[i]; var sr = it.sr; sr.enabled = true; sr.sprite = FirstMatchFxArt.Still(m.id); sr.color = m.color;
                if (m.id == FxId.ability_ring)
                {
                    var at = World(t, 0); at.y = .08f; it.tr.position = at; it.tr.rotation = Quaternion.Euler(90f, 0f, 0f); it.tr.localScale = Vector3.one * m.diameter;
                    sr.sortingOrder = 3; sr.sharedMaterial = it.mat0;
                    continue;
                }
                var role = FirstMatchRaces.RoleOf(t.kind);
                var tall = role == Role.Vanguard || role == Role.Pathfinder || role == Role.Heavy || role == Role.Siege;
                var bob = ReducedMotion ? 0f : Mathf.Sin(now * 6f + t.id) * .04f;
                it.tr.position = World(t, 0) + up * ((tall ? HeroMarkUp : MarkUp) + bob); it.tr.rotation = camRot; it.tr.localScale = Vector3.one * FirstMatchFxArt.Scale;
                sr.sortingOrder = AshAndIronPresentation.BarOrder + 4;
                var seat = FirstMatchFxArt.HasSeat(m.id) ? FirstMatchFxArt.SeatMaterial(t.team) : null;
                sr.sharedMaterial = seat != null ? seat : it.mat0;
            }
        }

        void ClearAbilities()
        {
            markCount = 0; ClearKits();
            for (var i = 0; i < MarkSlots; i++) if (markItems[i] != null) markItems[i].sr.enabled = false;
        }
    }
}
