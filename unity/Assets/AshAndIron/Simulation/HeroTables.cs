using System;

namespace AshAndIron.Game.Rules
{
    // AI-301a: hero and skill DATA. Plain integers and ids, no Unity, no Quantum, no floats, ticks at 20 Hz, radius in Phaser px (32 px = 1 cell).
    // Location: Simulation/ (flat) is compiled by the Unity assembly and linked by the OracleRunner glob, and the Quantum generator reads the
    // heroes-export.json that HeroTableExport writes from these rows (same route as rules-export.json). Both sides therefore read ONE set of numbers.
    // Nothing here changes behaviour: the Live table restates what FirstMatchHeroes / the race files already do, and a fixture compares the two.
    // The sim never reads the player's saved profile; it only reads a HeroLoadout that HeroLoadoutRules.Validate accepted.
    public static class SkillKinds { public const int Active = 0, Passive = 1, Aura = 2; }

    public sealed class SkillDef
    {
        public readonly int Id;                  // 1..255 (a loadout packs it in one byte)
        public readonly string Key, Name;        // stable text id (the save stores Id, never a number from here), display name
        public readonly int Kind, Tier;          // SkillKinds; Tier 0 = signature / innate, 1 = pool
        public readonly int Prereq;              // skill id that must be in the same loadout, 0 = none
        public readonly int MaxRank, Cooldown, Duration, Radius, Power, Count; // ticks, px, a skill-specific amount, targets
        public readonly int Cost;                // loadout points per rank
        public readonly string Effect;           // rule id the sim interprets (a closed set); same ids as rules-export.json abilities/ruleId

        public SkillDef(int id, string key, string name, int kind, int tier, int prereq, int maxRank, int cooldown, int duration, int radius, int power, int count, int cost, string effect)
        { Id = id; Key = key; Name = name; Kind = kind; Tier = tier; Prereq = prereq; MaxRank = maxRank; Cooldown = cooldown; Duration = duration; Radius = radius; Power = power; Count = count; Cost = cost; Effect = effect; }
    }

    public sealed class HeroDef
    {
        public readonly int Id;                  // 1..255
        public readonly string Key, Race, Kind;  // Kind = the unit kind in FirstMatchRaces (e.g. "Aldren the Warden")
        public readonly int Role;                // (int)Role.Vanguard / Role.Pathfinder
        public readonly int Signature;           // skill id, always in the loadout, learned at level 1
        public readonly int[] Innate;            // passives the hero always has (cost 0, not part of the loadout), e.g. Iron Will
        public readonly int[] Pool;              // kit skill ids a player may add
        public readonly int[] Standard;          // AI-301i: the Standard kit's pool skills (approved 2026-12-28); empty = the first ones that fit

        public HeroDef(int id, string key, string race, string kind, int role, int signature, int[] innate, int[] pool, int[] standard = null)
        { Id = id; Key = key; Race = race; Kind = kind; Role = role; Signature = signature; Innate = innate ?? new int[0]; Pool = pool ?? new int[0]; Standard = standard ?? new int[0]; }
    }

    // One ruleset's tables. Lookups scan arrays in declaration order (no dictionaries), so nothing depends on hash or allocation order.
    public sealed class HeroTable
    {
        public const int MaxSlots = 4;           // signature + 3 kit skills; a loadout is fixed at this length
        public readonly string Name;
        public readonly int Budget;              // total Cost * rank a loadout may spend
        public readonly HeroDef[] Heroes;
        public readonly SkillDef[] Skills;

        public HeroTable(string name, int budget, HeroDef[] heroes, SkillDef[] skills) { Name = name; Budget = budget; Heroes = heroes; Skills = skills; }

        public HeroDef Hero(int id) { for (int i = 0; i < Heroes.Length; i++) if (Heroes[i].Id == id) return Heroes[i]; return null; }
        public SkillDef Skill(int id) { for (int i = 0; i < Skills.Length; i++) if (Skills[i].Id == id) return Skills[i]; return null; }
        public HeroDef Hero(string race, int role) { for (int i = 0; i < Heroes.Length; i++) if (Heroes[i].Race == race && Heroes[i].Role == role) return Heroes[i]; return null; }

        // Deterministic content hash (FNV-1a over every id, number and string, in declaration order): the future room handshake compares it.
        public int Hash()
        {
            uint h = 2166136261;
            h = Mix(h, Name); h = Mix(h, Budget); h = Mix(h, MaxSlots);
            for (int i = 0; i < Heroes.Length; i++)
            {
                var d = Heroes[i]; h = Mix(h, d.Id); h = Mix(h, d.Key); h = Mix(h, d.Race); h = Mix(h, d.Kind); h = Mix(h, d.Role); h = Mix(h, d.Signature);
                h = Mix(h, d.Innate.Length); for (int k = 0; k < d.Innate.Length; k++) h = Mix(h, d.Innate[k]);
                h = Mix(h, d.Pool.Length); for (int k = 0; k < d.Pool.Length; k++) h = Mix(h, d.Pool[k]);
                for (int k = 0; k < d.Standard.Length; k++) h = Mix(h, d.Standard[k]); // AI-301i
            }
            for (int i = 0; i < Skills.Length; i++)
            {
                var s = Skills[i]; h = Mix(h, s.Id); h = Mix(h, s.Key); h = Mix(h, s.Name); h = Mix(h, s.Kind); h = Mix(h, s.Tier); h = Mix(h, s.Prereq); h = Mix(h, s.MaxRank);
                h = Mix(h, s.Cooldown); h = Mix(h, s.Duration); h = Mix(h, s.Radius); h = Mix(h, s.Power); h = Mix(h, s.Count); h = Mix(h, s.Cost); h = Mix(h, s.Effect);
            }
            return unchecked((int)h);
        }
        static uint Mix(uint h, int v) { unchecked { for (int i = 0; i < 4; i++) { h ^= (uint)((v >> (8 * i)) & 0xFF); h *= 16777619; } } return h; }
        static uint Mix(uint h, string s) { h = Mix(h, s.Length); unchecked { for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; } } return h; }
    }

    public static class HeroTables
    {
        public const string Human = "human", Orc = "orc", Dwarf = "dwarf", Elf = "elf", Undead = "undead";
        // Skill ids of the existing signatures and innate passives (Live) and of the first-pass pool (Draft).
        public const int WarCry = 1, ArrowStorm = 2, StoneheartAura = 3, SiegeCommand = 4, Windstride = 5, Moonshot = 6, GraveMight = 7, GraveChill = 8, IronWill = 9, Deadeye = 10;
        const int V = (int)Role.Vanguard, P = (int)Role.Pathfinder;

        static SkillDef Sig(int id, string key, string name, int cd, int dur, int radius, int power, int count, string effect, int maxRank) =>
            new SkillDef(id, key, name, SkillKinds.Active, 0, 0, maxRank, cd, dur, radius, power, count, 0, effect);

        // The ten existing signatures and two innate passives. Numbers restate FirstMatchHeroes (War Cry, Arrow Storm, Iron Will, Deadeye) and the
        // Register calls in FirstMatchRaces.Dwarf/Elf/Undead; HeroData fixtures compare every field with the live code.
        static SkillDef[] Signatures(int maxRank) => new[]
        {
            Sig(WarCry, "war-cry", "War Cry", 260, 120, 112, 8, 0, "war-cry", maxRank),
            Sig(ArrowStorm, "arrow-storm", "Arrow Storm", 220, 0, 108, 24, 6, "arrow-storm", maxRank),
            Sig(StoneheartAura, "stoneheart-aura", "Stoneheart Aura", 300, 120, 128, 3, 0, "armor-aura", maxRank),
            Sig(SiegeCommand, "siege-command", "Siege Command", 320, 140, 152, 12, 0, "siege-aura", maxRank),
            Sig(Windstride, "windstride", "Windstride", 280, 100, 128, 20, 0, "speed-aura", maxRank),
            Sig(Moonshot, "moonshot", "Moonshot", 300, 120, 0, 5, 0, "own-hits-reach", maxRank),
            Sig(GraveMight, "grave-might", "Grave Might", 280, 100, 0, 5, 0, "own-hits-kill-heal", maxRank),
            Sig(GraveChill, "grave-chill", "Grave Chill", 260, 0, 115, 28, 3, "grave-chill", maxRank),
            new SkillDef(IronWill, "iron-will", "Iron Will", SkillKinds.Passive, 0, 0, 1, 0, 0, 0, 2, 0, 0, "iron-will"),
            new SkillDef(Deadeye, "deadeye", "Deadeye", SkillKinds.Passive, 0, 0, 1, 0, 0, 0, 5, 0, 0, "deadeye"),
        };

        static HeroDef[] Heroes(bool draft) => new[]
        {
            new HeroDef(1, "human-vanguard", Human, FirstMatchRaces.AldrenTheWarden, V, WarCry, new[] { IronWill }, draft ? new[] { 20, 21, 22, 23, 24 } : null, draft ? new[] { 20, 21, 23 } : null),
            new HeroDef(2, "human-pathfinder", Human, FirstMatchRaces.NeraThePathfinder, P, ArrowStorm, new[] { Deadeye }, draft ? new[] { 25, 26, 27, 28, 29 } : null, draft ? new[] { 26, 27, 28 } : null),
            new HeroDef(3, "orc-vanguard", Orc, FirstMatchRaces.GorakIronhand, V, WarCry, new[] { IronWill }, draft ? new[] { 30, 31, 32, 33, 34 } : null, draft ? new[] { 30, 32, 34 } : null),
            new HeroDef(4, "orc-pathfinder", Orc, FirstMatchRaces.VeshaEmberbow, P, ArrowStorm, new[] { Deadeye }, draft ? new[] { 35, 36, 37, 38, 39 } : null, draft ? new[] { 35, 36, 37 } : null),
            new HeroDef(5, "dwarf-vanguard", Dwarf, FirstMatchRaces.ThorinStoneheart, V, StoneheartAura, null, null),
            new HeroDef(6, "dwarf-pathfinder", Dwarf, FirstMatchRaces.BrommThunderforge, P, SiegeCommand, null, null),
            new HeroDef(7, "elf-vanguard", Elf, FirstMatchRaces.FaelarSwiftwind, V, Windstride, null, null),
            new HeroDef(8, "elf-pathfinder", Elf, FirstMatchRaces.AelindraMoonwhisper, P, Moonshot, null, null),
            new HeroDef(9, "undead-vanguard", Undead, FirstMatchRaces.Vorrak, V, GraveMight, null, null),
            new HeroDef(10, "undead-pathfinder", Undead, FirstMatchRaces.Malachar, P, GraveChill, null, null),
        };

        // Today's game: every hero has its signature and nothing else to choose. Budget 0 because the signature is free.
        // det-ok: built once, read-only afterwards (arrays are never written by the rules).
        public static readonly HeroTable Live = new HeroTable("live-1", 0, Heroes(false), Signatures(1));

        static SkillDef Pool(int id, string key, string name, int kind, int cd, int dur, int radius, int power, int count) =>
            new SkillDef(id, key, name, kind, 1, 0, 2, cd, dur, radius, power, count, 1, key);

        // AI-301a DRAFT: the first-pass kit pools of the Human and Orc archetypes from ai-301-hero-customisation-design.md section 7, as data only.
        // Not wired into any sim rule and not the ruleset in use; it lets the loadout rules and fixtures run against a real pick-3-of-5 pool. Budget 3,
        // every pool skill costs 1, rank 2 doubles the cost. Numbers are the design's rough first pass and will move in 301m.
        static SkillDef[] DraftSkills()
        {
            var sig = Signatures(2);
            var pool = new[]
            {
                Pool(20, "rallying-horn", "Rallying Horn", SkillKinds.Active, 320, 100, 112, 15, 0), Pool(21, "brace", "Brace", SkillKinds.Active, 280, 80, 0, 30, 0),
                Pool(22, "shoulder-charge", "Shoulder Charge", SkillKinds.Active, 240, 20, 128, 20, 1), Pool(23, "banner-plant", "Banner Plant", SkillKinds.Aura, 500, 100, 96, 2, 0),
                Pool(24, "last-stand", "Last Stand", SkillKinds.Passive, 900, 80, 0, 20, 0),
                Pool(25, "pinning-shot", "Pinning Shot", SkillKinds.Active, 180, 40, 224, 18, 1), Pool(26, "quickdraw", "Quickdraw", SkillKinds.Active, 300, 100, 0, 25, 0),
                Pool(27, "spotters-flare", "Spotter's Flare", SkillKinds.Active, 400, 120, 256, 0, 0), Pool(28, "caltrop-line", "Caltrop Line", SkillKinds.Aura, 360, 120, 128, 30, 0),
                Pool(29, "marked-quarry", "Marked Quarry", SkillKinds.Active, 280, 120, 0, 4, 1),
                Pool(30, "blood-rush", "Blood Rush", SkillKinds.Active, 280, 80, 0, 20, 0), Pool(31, "cleaving-swing", "Cleaving Swing", SkillKinds.Passive, 0, 0, 0, 30, 0),
                Pool(32, "thick-hide", "Thick Hide", SkillKinds.Passive, 0, 0, 0, 2, 0), Pool(33, "intimidating-roar", "Intimidating Roar", SkillKinds.Active, 320, 80, 112, 3, 0),
                Pool(34, "hurled-axe", "Hurled Axe", SkillKinds.Active, 200, 0, 224, 22, 1),
                Pool(35, "fire-pot", "Fire Pot", SkillKinds.Active, 280, 60, 128, 14, 4), Pool(36, "scavenger", "Scavenger", SkillKinds.Passive, 0, 0, 0, 6, 0),
                Pool(37, "pace-breaker", "Pace Breaker", SkillKinds.Active, 240, 80, 0, 30, 0), Pool(38, "raiders-mark", "Raider's Mark", SkillKinds.Active, 320, 120, 0, 25, 1),
                Pool(39, "hamstring-dart", "Hamstring Dart", SkillKinds.Active, 160, 40, 0, 12, 1),
            };
            var all = new SkillDef[sig.Length + pool.Length]; Array.Copy(sig, all, sig.Length); Array.Copy(pool, 0, all, sig.Length, pool.Length); return all;
        }

        // det-ok: built once, read-only afterwards.
        public static readonly HeroTable Draft = new HeroTable("draft-human-orc-pools", 3, Heroes(true), DraftSkills());
    }
}
