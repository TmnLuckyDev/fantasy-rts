using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // Standard is represented by an empty code locally and by a null override in RuntimeConfig.
    public static class RoomHeroKits
    {
        public delegate bool Decoder(string race, int heroPick, string code, out int[] packed, out string error);

        // Bump the prefix for changes outside the table (approval list, effects, or wire format).
        static readonly string TableVersion = FirstMatchKits.Table.Hash().ToString("x8");
        static readonly string PreviousSavePrefix = "1-" + TableVersion + ":";
        public static readonly string RuleVersion = "2-" + TableVersion;
        const int EncodedBytes = 24; // Base64 length of the existing 16-byte HeroLoadout record
        // det-ok: Built once from fixed rules. The private set is never mutated after initialization.
        static readonly HashSet<int> ApprovedSkills = BuildApprovedSkills();

        public static int[] Choices(HeroDef hero) =>
            hero == null ? Array.Empty<int>() : Array.FindAll(hero.Pool, ApprovedSkills.Contains);

        static HashSet<int> BuildApprovedSkills()
        {
            var approved = new HashSet<int> { 22, 27, 28, 29, 35, 37, 38, 39 };
            foreach (var hero in FirstMatchKits.Table.Heroes)
                foreach (int id in HeroLoadoutRules.StandardKit(FirstMatchKits.Table, hero.Id).Skills)
                    if (id != 0 && id != hero.Signature) approved.Add(id);
            return approved;
        }

        public static HeroDef HeroFor(string race, int heroPick) =>
            FirstMatchKits.Table.Hero(race, (int)(heroPick == 1 ? Role.Pathfinder : Role.Vanguard));

        public static bool TryEncode(int heroId, HeroLoadout choice, out string code, out string error)
        {
            code = "";
            var hero = FirstMatchKits.Table.Hero(heroId);
            if (hero == null) { error = "unknown_hero"; return false; }
            error = "";
            if (choice == null) return true;
            if (!TryValidate(hero, choice, out var canonical, out error)) return false;
            if (!HeroLoadoutRules.TryPack(canonical, out var packed)) { error = "unpackable_kit"; return false; }
            code = RuleVersion + ":" + Convert.ToBase64String(packed);
            return true;
        }

        // The local save and wire code share a format. Only local reads may upgrade the old version.
        public static string Restore(string race, int heroPick, string stored)
        {
            if (stored == null || stored.Length > RuleVersion.Length + 1 + EncodedBytes) return "";
            if (stored.StartsWith(PreviousSavePrefix, StringComparison.Ordinal))
                stored = RuleVersion + ":" + stored.Substring(PreviousSavePrefix.Length);
            return TryDecode(race, heroPick, stored, out _, out _) ? stored : "";
        }

        public static bool TryDecode(string race, int heroPick, string code, out int[] packed, out string error)
        {
            packed = null;
            var hero = HeroFor(race, heroPick);
            if (hero == null || (heroPick != 0 && heroPick != 1)) { error = "unknown_hero"; return false; }
            error = "";
            if (code == "") return true;
            if (code == null || code.Length != RuleVersion.Length + 1 + EncodedBytes) { error = "malformed_kit"; return false; }
            if (!code.StartsWith(RuleVersion + ":", StringComparison.Ordinal)) { error = "different_hero_rules"; return false; }
            var bytes = new byte[HeroLoadoutRules.PackedBytes];
            var payload = code.Substring(RuleVersion.Length + 1);
            if (!Convert.TryFromBase64String(payload, bytes, out int count) || count != bytes.Length ||
                !HeroLoadoutRules.TryUnpack(bytes, out var choice)) { error = "malformed_kit"; return false; }
            if (!TryEncode(hero.Id, choice, out var canonical, out error)) return false;
            if (code != canonical) { error = "noncanonical_kit"; return false; }
            // The first eleven bytes are already in the WorldLoadout field order.
            packed = new int[11];
            for (int i = 0; i < packed.Length; i++) packed[i] = bytes[i];
            return true;
        }

        static bool TryValidate(HeroDef hero, HeroLoadout choice, out HeroLoadout canonical, out string error)
        {
            var result = HeroLoadoutRules.Validate(FirstMatchKits.Table, hero.Race, choice);
            canonical = result.Applied;
            error = !result.Legal ? HeroLoadoutRules.ReasonName(result.Reason) : "";
            if (!result.Legal) return false;
            if (canonical.Hero != hero.Id) { error = "wrong_starting_hero"; return false; }
            bool hasExtra = false;
            foreach (int id in canonical.Skills)
            {
                if (id == 0 || id == hero.Signature) continue;
                if (!ApprovedSkills.Contains(id)) { error = "unapproved_rank_one_skill"; return false; }
                hasExtra = true;
            }
            if (!hasExtra) { error = "no_kit_skills"; return false; }
            return true;
        }
    }
}
