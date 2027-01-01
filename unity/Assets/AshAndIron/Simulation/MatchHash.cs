using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-217 (Q-P2): a stable 64-bit state hash for lockstep and replay proofs. FNV-1a 64 over explicit fields, integers only, fixed order.
    // No JsonUtility and no reflection. A string (kind, order, race, map ...) enters as Code(string): FNV-1a 32 over its UTF-16 chars, so
    // the value depends only on the text, never on a table or on process state. Every list is prefixed by its length; null = empty.
    //
    // Field list, in hash order:
    //   state    revision, tick, nextId, bank[6], used[2], reserved[2], humanVisibility[] (length + cells), Code(outcome), Code(outcomeReason)
    //   units    count, then each: id team hp x y targetX targetY cargo cargoType work cooldown movement queued resource hero Code(kind) Code(order)
    //   buildings  same list and same fields as units
    //   walls (AI-555)  nonzero seen on live walls, then the sorted per-seat remembered cells when present
    //   keep     (AI-502, only when not empty) -502, then every entry in turn order
    //   AI-261  Elf ambush kinds also hash ambushRevealedUntil and ambushWalking directly after Code(order).
    //   stats    version sinceTick gathered[6] unitsTrained[2] troopsTrained[2] buildingsBuilt[2] buildingsRazed[2] enemiesKilled[2] unitsLost[2] buildingsLost[2]
    //   seats    version Code(races[0]) Code(races[1]) Code(difficulty) [Code(computerStyle), AI-136, only when not Balanced]
    //   settings version Code(mode) Code(map) randomStarts populationCap starting[3] minutes sites[3] stock[3] workers[3] progression
    //   missiles version, count, each: attacker team target arrives Code(kind)
    //   progression version hall[2] hallLeft[2] hallTotal[2] research[12], jobs count, each: building Code(kind) left total
    //   deposits version keys[] taken[] (length + values)
    //   fort     version, levels count (building level), jobs count (building left total)
    //   buildQueue version, entries count, each: worker active, sites count + ids
    //   rally    version, entries count, each: building x y
    //   heroes   version xp[4] recover[2] ready[2] cry[2]
    //   kits     (AI-301c, only when version != 0, after corpses) version hero[2] skill[6] learned[2] ready[6] until[6] data[6]
    //   ferry    version, cargo count, each unit as above, ship count + ids
    //   abilities version, timers count (unit readyAt activeUntil), fortress
    //   corpses  version, list count (id x y expiresAt), summoned count (unit until)
    //   twoSeats (AI-222, only when seat 1 is a human: otherwise nothing is added, so every earlier hash is unchanged)  version, humanSeat1, fog1[] (length + cells)
    //   surrendered (AI-270, only when != 0, directly after outcomeReason)
    //   computerMemory (AI-353b, only when version != 0, after twoSeats)  version, sectors[] (length + cells), scoutId, scoutAt (AI-353e)
    //   mission  (AI-522, only when version != 0, last) version Code(id) revision fired[] goals[], tagged count (id Code(tag) hero order ax ay bx by), opened codes, said; AI-537: name/portrait/health of a tagged entry that has one, then each changed prop (area, state)
    // Left out on purpose (presentation or transient, never serialized): MatchUnit.selected, walking, retaliationTarget, harvestSite.
    public static class MatchHash
    {
        const ulong Offset = 14695981039346656037UL, Prime = 1099511628211UL;

        public static ulong Compute(MatchState s)
        {
            ulong h = Offset;
            if (s == null) return Add(h, -1);
            h = Add(h, s.revision); h = Add(h, s.tick); h = Add(h, s.nextId);
            h = Ints(h, s.bank); h = Ints(h, s.used); h = Ints(h, s.reserved); h = Ints(h, s.humanVisibility);
            h = Add(h, Code(s.outcome)); h = Add(h, Code(s.outcomeReason));
            if (s.surrendered != 0) h = Add(h, s.surrendered); // AI-270: every earlier hash is unchanged
            h = Units(h, s.units); h = Units(h, s.buildings);
            if (s.rememberedWalls?.Count > 0)
            {
                h = Add(h, -555); h = Add(h, s.rememberedWalls.Count);
                foreach (int cell in s.rememberedWalls) h = Add(h, cell);
            }
            if (s.keep != null && s.keep.Count > 0) { h = Add(h, -502); foreach (var v in s.keep) h = Add(h, v); } // AI-502: only while a soldier is on
            var st = s.stats;
            if (st == null) h = Add(h, -1);
            else
            {
                h = Add(h, st.version); h = Add(h, st.sinceTick); h = Ints(h, st.gathered, false);
                foreach (var a in new[] { st.unitsTrained, st.troopsTrained, st.buildingsBuilt, st.buildingsRazed, st.enemiesKilled, st.unitsLost, st.buildingsLost }) h = Ints(h, a, false);
            }
            var se = s.seats;
            if (se == null) h = Add(h, -1);
            else { h = Add(h, se.version); h = Add(h, se.races != null && se.races.Length > 0 ? Code(se.races[0]) : 0); h = Add(h, se.races != null && se.races.Length > 1 ? Code(se.races[1]) : 0); h = Add(h, Code(se.difficulty)); if (!string.IsNullOrEmpty(se.computerStyle)) h = Add(h, Code(se.computerStyle)); } // AI-136: the default adds nothing
            var g = s.settings;
            if (g == null) h = Add(h, -1);
            else
            {
                h = Add(h, g.version); h = Add(h, Code(g.mode)); h = Add(h, Code(g.map)); h = Add(h, g.randomStarts ? 1 : 0); h = Add(h, g.populationCap);
                h = Ints(h, g.starting, false); h = Add(h, g.minutes); h = Ints(h, g.sites, false); h = Ints(h, g.stock, false); h = Ints(h, g.workers, false); h = Add(h, g.progression ? 1 : 0);
                if (g.heroes != null && g.heroes.Length > 0) h = Ints(h, g.heroes, false); // AI-459: every earlier hash is unchanged
            }
            var m = s.missiles; h = Add(h, m == null ? -1 : m.version); h = Add(h, m?.list == null ? 0 : m.list.Count);
            if (m?.list != null) foreach (var x in m.list) { h = Add(h, x.attacker); h = Add(h, x.team); h = Add(h, x.target); h = Add(h, x.arrives); h = Add(h, Code(x.kind)); }
            var p = s.progression;
            if (p == null) h = Add(h, -1);
            else
            {
                h = Add(h, p.version); h = Ints(h, p.hall, false); h = Ints(h, p.hallLeft, false); h = Ints(h, p.hallTotal, false); h = Ints(h, p.research, false);
                h = Add(h, p.jobs == null ? 0 : p.jobs.Count);
                if (p.jobs != null) foreach (var j in p.jobs) { h = Add(h, j.building); h = Add(h, Code(j.kind)); h = Add(h, j.left); h = Add(h, j.total); }
            }
            var d = s.deposits; h = Add(h, d == null ? -1 : d.version); h = Ints(h, d?.keys); h = Ints(h, d?.taken);
            var f = s.fort; h = Add(h, f == null ? -1 : f.version); h = Add(h, f?.levels == null ? 0 : f.levels.Count);
            if (f?.levels != null) foreach (var x in f.levels) { h = Add(h, x.building); h = Add(h, x.level); }
            h = Add(h, f?.jobs == null ? 0 : f.jobs.Count);
            if (f?.jobs != null) foreach (var x in f.jobs) { h = Add(h, x.building); h = Add(h, x.left); h = Add(h, x.total); }
            var q = s.buildQueue; h = Add(h, q == null ? -1 : q.version); h = Add(h, q?.entries == null ? 0 : q.entries.Count);
            if (q?.entries != null) foreach (var x in q.entries) { h = Add(h, x.worker); h = Add(h, x.active); h = Ints(h, x.sites?.ToArray()); }
            var r = s.rally; h = Add(h, r == null ? -1 : r.version); h = Add(h, r?.entries == null ? 0 : r.entries.Count);
            if (r?.entries != null) foreach (var x in r.entries) { h = Add(h, x.building); h = Add(h, x.x); h = Add(h, x.y); }
            var e = s.heroes;
            if (e == null) h = Add(h, -1);
            else { h = Add(h, e.version); h = Ints(h, e.xp, false); h = Ints(h, e.recover, false); h = Ints(h, e.ready, false); h = Ints(h, e.cry, false); }
            if (e != null && e.fallen != 0) { h = Add(h, -586); h = Add(h, e.fallen); }
            var fe = s.ferry; h = Add(h, fe == null ? -1 : fe.version); h = Units(h, fe?.cargo); h = Ints(h, fe?.ship?.ToArray());
            var ab = s.abilities; h = Add(h, ab == null ? -1 : ab.version); h = Add(h, ab?.timers == null ? 0 : ab.timers.Count);
            if (ab?.timers != null) foreach (var x in ab.timers) { h = Add(h, x.unit); h = Add(h, x.readyAt); h = Add(h, x.activeUntil); }
            h = Add(h, ab == null ? 0 : ab.fortress);
            var c = s.corpses; h = Add(h, c == null ? -1 : c.version); h = Add(h, c?.list == null ? 0 : c.list.Count);
            if (c?.list != null) foreach (var x in c.list) { h = Add(h, x.id); h = Add(h, x.x); h = Add(h, x.y); h = Add(h, x.expiresAt); }
            h = Add(h, c?.summoned == null ? 0 : c.summoned.Count);
            if (c?.summoned != null) foreach (var x in c.summoned) { h = Add(h, x.unit); h = Add(h, x.until); }
            var k = s.kits; if (k != null && k.version != 0) { h = Add(h, k.version); h = Ints(h, k.hero); h = Ints(h, k.skill); h = Ints(h, k.learned); h = Ints(h, k.ready); h = Ints(h, k.until); h = Ints(h, k.data); if (k.burn != null) h = Ints(h, k.burn); } // AI-301c: only with a loadout
            if (FirstMatchTwoSeats.Human1(s)) { h = Add(h, s.twoSeats.version); h = Add(h, s.twoSeats.humanSeat1); h = Ints(h, s.twoSeats.fog1); } // AI-222: only in no-computer mode
            var cm = s.computerMemory; if (cm != null && cm.version != 0) { h = Add(h, cm.version); h = Ints(h, cm.sectors); h = Add(h, cm.scoutId); h = Add(h, cm.scoutAt); } // AI-353b: only when written
            var mi = s.mission; if (mi != null && mi.version != 0) // AI-522: only in a mission
            {
                h = Add(h, mi.version); h = Add(h, Code(mi.id)); h = Add(h, mi.revision); h = Ints(h, mi.fired); h = Ints(h, mi.goals);
                h = Add(h, mi.tagged.Count); foreach (var x in mi.tagged) { h = Add(h, x.id); h = Add(h, Code(x.tag)); h = Add(h, x.hero ? 1 : 0); h = Add(h, x.order); h = Add(h, x.ax); h = Add(h, x.ay); h = Add(h, x.bx); h = Add(h, x.by);
                    if (x.health != 0 || !string.IsNullOrEmpty(x.name) || !string.IsNullOrEmpty(x.portrait)) { h = Add(h, -537); h = Add(h, Code(x.name)); h = Add(h, Code(x.portrait)); h = Add(h, x.health); } }
                if (mi.lostEnemyBuildings?.Count > 0)
                { h = Add(h, mi.lostEnemyBuildings.Count); foreach (var kind in mi.lostEnemyBuildings) h = Add(h, Code(kind)); }
                h = Add(h, mi.opened.Count); foreach (var x in mi.opened) h = Add(h, Code(x));
                if (s.campaignKeepsakes != 0) { h = Add(h, -588); h = Add(h, s.campaignKeepsakes); }
                h = Add(h, mi.said.Count); foreach (var x in mi.said) h = Add(h, x);
                if (mi.props != null) for (int i = 0; i < mi.props.Length; i++) if (mi.props[i] != 0) { h = Add(h, -538); h = Add(h, i); h = Add(h, mi.props[i]); } // AI-537
            }
            return h;
        }

        // Stable code of a kind/order/race/map string: FNV-1a 32 over the UTF-16 chars; null and "" both 0.
        public static int Code(string t)
        {
            if (string.IsNullOrEmpty(t)) return 0;
            uint c = 2166136261u;
            for (int i = 0; i < t.Length; i++) { c = (c ^ (t[i] & 0xFFu)) * 16777619u; c = (c ^ ((uint)t[i] >> 8)) * 16777619u; }
            return unchecked((int)c);
        }

        static ulong Add(ulong h, int v)
        {
            uint u = unchecked((uint)v);
            for (int i = 0; i < 4; i++) { h ^= (u >> (8 * i)) & 0xFFu; h *= Prime; }
            return h;
        }

        static ulong Ints(ulong h, int[] a, bool prefix = true)
        {
            if (prefix) h = Add(h, a == null ? 0 : a.Length);
            if (a != null) for (int i = 0; i < a.Length; i++) h = Add(h, a[i]);
            return h;
        }

        static ulong Units(ulong h, List<MatchUnit> list)
        {
            h = Add(h, list == null ? 0 : list.Count);
            if (list == null) return h;
            foreach (var u in list)
            {
                h = Add(h, u.id); h = Add(h, u.team); h = Add(h, u.hp); h = Add(h, u.x); h = Add(h, u.y); h = Add(h, u.targetX); h = Add(h, u.targetY);
                h = Add(h, u.cargo); h = Add(h, u.cargoType); h = Add(h, u.work); h = Add(h, u.cooldown); h = Add(h, u.movement); h = Add(h, u.queued); h = Add(h, u.resource);
                h = Add(h, u.hero); h = Add(h, Code(u.kind)); h = Add(h, Code(u.order));
                if (u.hp > 0 && u.seen != 0 && FirstMatchWalls.IsWall(u.kind)) { h = Add(h, -555); h = Add(h, u.seen); }
                if (u.fightTarget != 0) { h = Add(h, u.fightTarget); h = Add(h, u.fightHome); h = Add(h, u.fightUntil); } // AI-320: added only while a fight overlay exists, so every earlier hash is unchanged
                else if (FirstMatchRaces.IsHeadquarters(u.kind) && u.fightUntil != 0) h = Add(h, u.fightUntil);
                else if (u.fightHome != 0) { h = Add(h, -1); h = Add(h, u.fightHome); } // AI-454: a chase anchor without a target
                if (FirstMatchRaces.HasElfAmbush(u.kind)) { h = Add(h, u.ambushRevealedUntil); h = Add(h, u.ambushWalking ? 1 : 0); }
            }
            return h;
        }
    }
}
