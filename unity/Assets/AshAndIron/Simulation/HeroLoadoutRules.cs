using System;

namespace AshAndIron.Game.Rules
{
    // AI-301b: the loadout record and its pure validation. D-301-03: a player either sets a loadout up or takes the Auto kit; both produce the same
    // HeroLoadout, and Validate is the only gate. Integer-only, no dictionaries, no clock, no save access: the result depends on (table, race, input) alone.
    public sealed class HeroLoadout
    {
        public int Hero;                                  // HeroDef.Id, 0 = none
        public int[] Skills = new int[HeroTable.MaxSlots]; // skill ids, canonical = ascending, zero-padded
        public int[] Ranks = new int[HeroTable.MaxSlots];  // parallel to Skills, 0 for an empty slot
        public int Talent, Relic;                          // reserved (design section 4); no table defines any yet, so only 0 is legal

        public HeroLoadout() { }
        public HeroLoadout(int hero, int[] skills, int[] ranks, int talent = 0, int relic = 0) { Hero = hero; Skills = skills; Ranks = ranks; Talent = talent; Relic = relic; }
    }

    public readonly struct LoadoutResult
    {
        public readonly bool Legal;
        public readonly int Reason;         // HeroLoadoutRules.Ok or a reject code
        public readonly HeroLoadout Applied; // the canonical input when legal, else the race default (null only for an unknown race)
        public LoadoutResult(bool legal, int reason, HeroLoadout applied) { Legal = legal; Reason = reason; Applied = applied; }
    }

    public static class HeroLoadoutRules
    {
        public const int Ok = 0, UnknownHero = 1, WrongRace = 2, BadLength = 3, TooManySkills = 4, UnknownSkill = 5, NotInPool = 6, Duplicate = 7, MissingSignature = 8,
            RankInvalid = 9, PrereqMissing = 10, OverBudget = 11, BadTalent = 12, BadRelic = 13;
        public const int PackedBytes = 16;

        public static string ReasonName(int r)
        {
            switch (r)
            {
                case Ok: return "ok"; case UnknownHero: return "unknown_hero"; case WrongRace: return "wrong_race"; case BadLength: return "bad_length";
                case TooManySkills: return "too_many_skills"; case UnknownSkill: return "unknown_skill"; case NotInPool: return "not_in_pool"; case Duplicate: return "duplicate";
                case MissingSignature: return "missing_signature"; case RankInvalid: return "rank_invalid"; case PrereqMissing: return "prereq_missing";
                case OverBudget: return "over_budget"; case BadTalent: return "bad_talent"; case BadRelic: return "bad_relic"; default: return "unknown";
            }
        }

        // Standard kit = Auto kit (D-301-03): the signature plus the skills the hero row names as Standard (AI-301i), else the first pool skills that fit
        // the budget and the slots, all at rank 1. On the Live table this is the signature alone, i.e. exactly today's hero.
        public static HeroLoadout StandardKit(HeroTable table, int heroId)
        {
            var hero = table.Hero(heroId); var l = new HeroLoadout { Hero = heroId }; if (hero == null) { l.Hero = 0; return l; }
            var picked = new int[HeroTable.MaxSlots]; int n = 0, spent = 0; picked[n++] = hero.Signature; spent += table.Skill(hero.Signature).Cost;
            var from = hero.Standard.Length > 0 ? hero.Standard : hero.Pool;
            for (int i = 0; i < from.Length && n < HeroTable.MaxSlots; i++)
            {
                var s = table.Skill(from[i]); if (s == null || s.Prereq != 0 || spent + s.Cost > table.Budget) continue;
                picked[n++] = s.Id; spent += s.Cost;
            }
            Sort(picked, n); for (int i = 0; i < n; i++) { l.Skills[i] = picked[i]; l.Ranks[i] = 1; }
            return l;
        }
        public static HeroLoadout AutoKit(HeroTable table, int heroId) => StandardKit(table, heroId);

        // The loadout the sim applies for a seat of `race` when the input is illegal: that hero's Standard kit if the hero belongs to the race,
        // else the Standard kit of the race's Vanguard (lowest hero id of the race).
        public static HeroLoadout RaceDefault(HeroTable table, string race, int heroId)
        {
            var h = table.Hero(heroId); if (h != null && h.Race == race) return StandardKit(table, heroId);
            var v = table.Hero(race, (int)Role.Vanguard); return v == null ? null : StandardKit(table, v.Id);
        }

        public static LoadoutResult Validate(HeroTable table, string race, HeroLoadout input)
        {
            if (input == null) return Reject(table, race, 0, UnknownHero);
            int reason = Check(table, race, input, out var canon);
            return reason == Ok ? new LoadoutResult(true, Ok, canon) : Reject(table, race, input.Hero, reason);
        }

        static LoadoutResult Reject(HeroTable table, string race, int hero, int reason) => new LoadoutResult(false, reason, RaceDefault(table, race, hero));

        static int Check(HeroTable table, string race, HeroLoadout l, out HeroLoadout canon)
        {
            canon = null; var hero = table.Hero(l.Hero);
            if (hero == null) return UnknownHero;
            if (hero.Race != race) return WrongRace;
            int len = l.Skills == null ? 0 : l.Skills.Length, rlen = l.Ranks == null ? 0 : l.Ranks.Length;
            if (len != rlen) return BadLength;
            if (len > HeroTable.MaxSlots) return TooManySkills;
            if (l.Talent != 0) return BadTalent;
            if (l.Relic != 0) return BadRelic;
            var ids = new int[HeroTable.MaxSlots]; var ranks = new int[HeroTable.MaxSlots]; int n = 0;
            for (int i = 0; i < len; i++)
            {
                int id = l.Skills[i], r = l.Ranks[i];
                if (id == 0) { if (r != 0) return RankInvalid; continue; } // an empty slot carries rank 0
                ids[n] = id; ranks[n] = r; n++;
            }
            for (int i = 1; i < n; i++) // canonical order: ascending id (insertion sort keeps the ranks parallel; ids are unique or rejected below)
            {
                int id = ids[i], r = ranks[i], j = i - 1;
                while (j >= 0 && ids[j] > id) { ids[j + 1] = ids[j]; ranks[j + 1] = ranks[j]; j--; }
                ids[j + 1] = id; ranks[j + 1] = r;
            }
            bool sig = false; int spent = 0;
            for (int i = 0; i < n; i++)
            {
                var s = table.Skill(ids[i]); if (s == null) return UnknownSkill;
                if (i > 0 && ids[i - 1] == ids[i]) return Duplicate;
                if (s.Id == hero.Signature) sig = true; else if (Array.IndexOf(hero.Pool, s.Id) < 0) return NotInPool;
                if (ranks[i] < 1 || ranks[i] > s.MaxRank) return RankInvalid;
                spent += s.Cost * ranks[i];
            }
            if (!sig) return MissingSignature;
            for (int i = 0; i < n; i++) { var s = table.Skill(ids[i]); if (s.Prereq != 0 && Array.IndexOf(ids, s.Prereq, 0, n) < 0) return PrereqMissing; }
            if (spent > table.Budget) return OverBudget;
            canon = new HeroLoadout { Hero = hero.Id }; Array.Copy(ids, canon.Skills, n); Array.Copy(ranks, canon.Ranks, n);
            return Ok;
        }

        static void Sort(int[] a, int n) { for (int i = 1; i < n; i++) { int v = a[i], j = i - 1; while (j >= 0 && a[j] > v) { a[j + 1] = a[j]; j--; } a[j + 1] = v; } }

        public static bool Same(HeroLoadout a, HeroLoadout b)
        {
            if (a == null || b == null) return a == b;
            if (a.Hero != b.Hero || a.Talent != b.Talent || a.Relic != b.Relic) return false;
            for (int i = 0; i < HeroTable.MaxSlots; i++) if (At(a.Skills, i) != At(b.Skills, i) || At(a.Ranks, i) != At(b.Ranks, i)) return false;
            return true;
        }
        static int At(int[] a, int i) => a != null && i < a.Length ? a[i] : 0;

        // 16-byte wire form for a RuntimePlayer: hero, 4 skills, 4 ranks, talent, relic, 5 zero bytes. Ids above 255 do not pack.
        public static bool TryPack(HeroLoadout l, out byte[] bytes)
        {
            bytes = new byte[PackedBytes];
            if (l == null || l.Hero < 0 || l.Hero > 255 || l.Talent < 0 || l.Talent > 255 || l.Relic < 0 || l.Relic > 255) return false;
            bytes[0] = (byte)l.Hero;
            for (int i = 0; i < HeroTable.MaxSlots; i++) { int s = At(l.Skills, i), r = At(l.Ranks, i); if (s < 0 || s > 255 || r < 0 || r > 255) return false; bytes[1 + i] = (byte)s; bytes[5 + i] = (byte)r; }
            bytes[9] = (byte)l.Talent; bytes[10] = (byte)l.Relic; return true;
        }

        public static bool TryUnpack(byte[] b, out HeroLoadout l)
        {
            l = null; if (b == null || b.Length != PackedBytes) return false;
            for (int i = 11; i < PackedBytes; i++) if (b[i] != 0) return false;
            l = new HeroLoadout { Hero = b[0], Talent = b[9], Relic = b[10] };
            for (int i = 0; i < HeroTable.MaxSlots; i++) { l.Skills[i] = b[1 + i]; l.Ranks[i] = b[5 + i]; }
            return true;
        }

        // Hash of the packed form: goes into the match checksum / handshake with the applied loadout.
        public static int Hash(HeroLoadout l)
        {
            if (!TryPack(l, out var b)) return 0; uint h = 2166136261;
            unchecked { for (int i = 0; i < b.Length; i++) { h ^= b[i]; h *= 16777619; } return (int)h; }
        }
    }
}
