using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public sealed class CampaignKeepsake
    {
        public readonly int Bit, Goal, Armour, Health, Damage, Sight;
        public readonly string MissionId, Name, Description, Effect, Icon;

        internal CampaignKeepsake(int bit, string missionId, int goal, string name, string description, string effect,
            string icon, int armour = 0, int health = 0, int damage = 0, int sight = 0)
        {
            Bit = bit; MissionId = missionId; Goal = goal; Name = name; Description = description;
            Effect = effect; Icon = icon; Armour = armour; Health = health; Damage = damage; Sight = sight;
        }
    }

    public static class CampaignKeepsakes
    {
        public static readonly bool Enabled = true; // AI-539: accepted 1 January 2027 (delegated by the user); every mission is winnable with none of them

        // det-ok: Fixed keepsake with read-only fields.
        static readonly CampaignKeepsake Buckler = new CampaignKeepsake(1, Mission01.Def.id, Mission01.ReeveChestGoal, "Reeve's Buckler",
            "A dented shield from the reeve's chest.", "+1 armour", "shield", armour: 1);
        // det-ok: Fixed keepsake with read-only fields.
        static readonly CampaignKeepsake Cloak = new CampaignKeepsake(2, Mission02.Def.id, Mission02.WatchStoneGoal, "Marsh Cloak",
            "A thick cloak for the wet road.", "+30 health", "heal", health: 30);
        // det-ok: Fixed keepsake with read-only fields.
        static readonly CampaignKeepsake Whetstone = new CampaignKeepsake(4, Mission04.Def.id, Mission04.StrandedWagonGoal, "Fenwick's Whetstone",
            "A pocket stone from Oda's tool roll.", "+3 attack damage", "attack", damage: 3);
        // det-ok: Fixed keepsake with read-only fields.
        static readonly CampaignKeepsake Lamp = new CampaignKeepsake(8, Mission07.Def.id, Mission07.BeaconGoalIndex, "Beacon Lamp",
            "A lamp kept burning at the crossing.", "+2 sight cells", "explore", sight: 2);
        // det-ok: Read-only list of fixed keepsakes.
        public static readonly IReadOnlyList<CampaignKeepsake> All = Array.AsReadOnly(new[] { Buckler, Cloak, Whetstone, Lamp });

        public static int Allowed(string missionId)
        {
            int earlier = 0;
            foreach (var mission in FirstMatchMissions.All)
            {
                if (mission.id == missionId) return earlier;
                foreach (var item in All)
                    if (item.MissionId == mission.id) earlier |= item.Bit;
            }
            return 0;
        }

        static int Active(MatchState state, int team, string kind)
        {
            return Enabled && state?.campaignKeepsakes > 0 && team == FirstMatchRaces.PlayerTeam &&
                FirstMatchMissions.Is(state) && FirstMatchRaces.IsHero(kind) ? state.campaignKeepsakes : 0;
        }

        internal static int Health(MatchState state, int team, string kind)
        {
            int mask = Active(state, team, kind);
            return (mask & Cloak.Bit) != 0 ? Cloak.Health : 0;
        }

        internal static int Attack(MatchState state, int team, string kind)
        {
            int mask = Active(state, team, kind);
            return (mask & Whetstone.Bit) != 0 ? Whetstone.Damage : 0;
        }

        internal static int Armour(MatchState state, MatchUnit target)
        {
            int mask = Active(state, target.team, target.kind);
            return (mask & Buckler.Bit) != 0 ? Buckler.Armour : 0;
        }

        internal static int MaxSightBonus => Lamp.Sight;

        internal static int Sight(MatchState state, MatchUnit unit)
        {
            int mask = Active(state, unit.team, unit.kind);
            return (mask & Lamp.Bit) != 0 ? Lamp.Sight : 0;
        }
    }

    // AI-527: what a mission has not opened yet, the player cannot build, train, research or upgrade. The computer seat is never
    // limited, and outside a mission everything is open. AI-528: the hero's kit in a mission.
    public static partial class FirstMatchMissions
    {
        public const string Locked = "campaign_locked", LockedNotice = "Opens later in the campaign.";
        public const string WallUpgrades = "wall-upgrades"; // an id of the research list: Wall and Guard Tower levels

        public static bool Open(MatchState s, int team, Func<MissionDef, string[]> list, string id) => team != FirstMatchRaces.PlayerTeam || Allows(s, list, id);
        public static bool BuildOpen(MatchState s, int team, string kind) => Open(s, team, d => d.buildings, kind);
        public static bool ResearchOpen(MatchState s, int team, string id) => Open(s, team, d => d.research, id);
        // The campaign chooses the hero: in a mission the player buys only that one back, and only where the mission allows it
        // (a base). No unit list and no hall level is asked then.
        public static bool TrainOpen(MatchState s, int team, string kind) =>
            Is(s) && team == FirstMatchRaces.PlayerTeam && FirstMatchRaces.IsHero(kind) ? HeroReturns(s, team, kind) : Open(s, team, d => d.units, kind);
        public static bool HeroReturns(MatchState s, int team, string kind)
        {
            var d = team == FirstMatchRaces.PlayerTeam ? Of(s) : null;
            return d != null && d.heroMayReturn && Hero(d)?.Kind == kind;
        }
        public static bool HallOpen(MatchState s, int team, int level)
        {
            var d = team == FirstMatchRaces.PlayerTeam ? Of(s) : null;
            return d == null || d.hallLimit <= 0 || level <= d.hallLimit || s.mission.opened.Contains(MissionScript.HallId(level));
        }

        // The one closed thing of a panel that is shown: what this mission opens next, else the first of the panel's ids that a
        // later mission has. null outside a mission or when nothing more is to come.
        public static string NextToOpen(MatchState s, Func<MissionDef, string[]> list, IList<string> panel, IReadOnlyList<MissionDef> missions = null)
        {
            var d = Of(s);
            if (d == null) return null;
            for (int i = 0; i < d.triggers.Length; i++)
            {
                if (s.mission.fired[i] >= 0) continue;
                foreach (var a in d.triggers[i].actions)
                    if (a.act == MissionDo.Open && panel.Contains(a.text) && !Allows(s, list, a.text)) return a.text;
            }
            var all = missions ?? All;
            bool later = false;
            foreach (var m in all)
            {
                if (!later) { later = m.id == d.id; continue; }
                var has = list(m);
                foreach (var id in panel)
                    if (!Allows(s, list, id) && (has == null || Array.IndexOf(has, id) >= 0)) return id;
            }
            return null;
        }

        // "" or the quiet notice for what was opened from entry `seen` of mission.opened on.
        public static string OpenedNotice(MatchState s, int seen)
        {
            if (!Is(s)) return "";
            var names = new List<string>();
            for (int i = Math.Max(0, seen); i < s.mission.opened.Count; i++) names.Add(OpenedName(s.mission.opened[i]));
            return names.Count == 0 ? "" : "New: " + string.Join(", ", names) + ".";
        }

        static string OpenedName(string id)
        {
            if (id == WallUpgrades) return "wall and tower upgrades";
            if (id.StartsWith("hall-", StringComparison.Ordinal)) return "Town Hall level " + id.Substring(5);
            if (Array.IndexOf(FirstMatchProgression.LineIds, id) >= 0 || id == FirstMatchProgression.Fortress) return FirstMatchProgression.Short(id) + " research";
            var skill = SkillByKey(id);
            return skill != null ? skill.Name : id;
        }

        // ---- the hero's kit (AI-528) ----

        static SkillDef SkillByKey(string key) => Array.Find(FirstMatchKits.Table.Skills, k => k.Key == key);

        // The player's mission hero: the first hero placed for seat 0, else the first one a trigger brings; null without one.
        public static HeroDef Hero(MissionDef d)
        {
            string kind = null;
            foreach (var p in d.place) if (kind == null && p.team == FirstMatchRaces.PlayerTeam && FirstMatchRaces.IsHero(p.kind)) kind = p.kind;
            foreach (var t in d.triggers)
                foreach (var a in t.actions)
                    if (kind == null && a.act == MissionDo.Spawn && a.team == FirstMatchRaces.PlayerTeam) kind = Array.Find(a.kinds, FirstMatchRaces.IsHero);
            return kind == null ? null : Array.Find(FirstMatchKits.Table.Heroes, h => h.Kind == kind);
        }

        // The kit skills (SkillDef ids, ascending) the mission allows its hero at the start; for the start page.
        public static int[] KitChoices(string missionId)
        {
            var d = Get(missionId); var hero = d == null ? null : Hero(d);
            if (hero == null) return new int[0];
            var open = Array.FindAll(hero.Pool, id => d.skills == null || Array.IndexOf(d.skills, FirstMatchKits.Table.Skill(id).Key) >= 0);
            Array.Sort(open);
            return open;
        }

        // What the hero takes into the mission: `picks` first, else the mission's defaultKit, else the Standard kit's order, filled up
        // to the slots and the skill budget from what is open. A pick that is not open is left out.
        public static int[] Kit(string missionId, int[] picks = null)
        {
            var open = KitChoices(missionId);
            if (open.Length == 0) return open;
            var d = Get(missionId); var hero = Hero(d);
            var want = new List<int>(picks ?? new int[0]);
            if (picks == null)
                foreach (var key in d.defaultKit ?? new string[0]) { var k = SkillByKey(key); if (k != null) want.Add(k.Id); }
            want.AddRange(hero.Standard); want.AddRange(open);
            var kit = new List<int>(); int spent = 0;
            foreach (var id in want)
            {
                if (kit.Count >= FirstMatchKits.Slots || kit.Contains(id) || Array.IndexOf(open, id) < 0) continue;
                int cost = FirstMatchKits.Table.Skill(id).Cost;
                if (spent + cost > FirstMatchKits.Table.Budget) continue;
                kit.Add(id); spent += cost;
            }
            kit.Sort();
            return kit.ToArray();
        }

        // Puts the kit on the player's seat. `learned`: skill ids the player learned before; they are known again as far as the
        // hero's level has points for them, in slot order.
        internal static void GiveKit(MatchState s, MissionDef d, int[] learned, int[] picks)
        {
            var hero = Hero(d); var ids = Kit(d.id, picks);
            if (hero == null || ids.Length == 0) return;
            var loadout = new HeroLoadout { Hero = hero.Id };
            loadout.Skills[0] = hero.Signature; loadout.Ranks[0] = 1;
            for (int i = 0; i < ids.Length; i++) { loadout.Skills[i + 1] = ids[i]; loadout.Ranks[i + 1] = 1; }
            FirstMatchKits.Apply(s, loadout, null);
            if (learned == null) return;
            foreach (var id in ids)
                if (Array.IndexOf(learned, id) >= 0) FirstMatchKits.TryLearn(s, FirstMatchRaces.PlayerTeam, id, out _);
            foreach (var id in ids) // AI-535: rank 2 after every skill has its point
                if (Array.IndexOf(learned, id + FirstMatchKits.Rank2Order) >= 0) FirstMatchKits.TryLearn(s, FirstMatchRaces.PlayerTeam, id + FirstMatchKits.Rank2Order, out _);
        }

        // A skill opened in the middle of the mission takes a free slot, if the hero has one.
        internal static void OpenSkill(MatchState s, MissionDef d, string key)
        {
            var hero = Hero(d); var skill = SkillByKey(key);
            if (hero == null || skill == null || Array.IndexOf(hero.Pool, skill.Id) < 0) return;
            const int team = FirstMatchRaces.PlayerTeam;
            if (s.kits == null || s.kits.version != FirstMatchKits.Version) { GiveKit(s, d, null, new[] { skill.Id }); return; }
            if (FirstMatchKits.SlotOf(s, team, skill.Id) >= 0) return;
            for (int i = 0; i < FirstMatchKits.Slots; i++)
                if (s.kits.skill[team * FirstMatchKits.Slots + i] == 0) { s.kits.skill[team * FirstMatchKits.Slots + i] = skill.Id; return; }
        }
    }
}
