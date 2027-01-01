using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public sealed class CampaignKeepsake
    {
        public readonly int Bit, Goal, Armour, Health, Damage, Sight;
        public readonly string MissionId, Name, Description, Effect, Icon;

        public CampaignKeepsake(int bit, string missionId, int goal, string name, string description, string effect,
            string icon, int armour = 0, int health = 0, int damage = 0, int sight = 0)
        {
            Bit = bit; MissionId = missionId; Goal = goal; Name = name; Description = description;
            Effect = effect; Icon = icon; Armour = armour; Health = health; Damage = damage; Sight = sight;
        }
    }

    public static class CampaignKeepsakes
    {
        public static readonly bool Enabled = true; // AI-539: accepted 1 January 2027 (delegated by the user); every mission is winnable with none of them

        public static IReadOnlyList<CampaignKeepsake> All => FirstMatchCampaigns.Human.Keepsakes;

        public static int Allowed(string missionId)
        {
            int earlier = 0;
            var campaign = FirstMatchCampaigns.ForMission(missionId);
            if (campaign == null) return 0;
            foreach (var mission in campaign.Missions)
            {
                if (mission.id == missionId) return earlier;
                foreach (var item in campaign.Keepsakes)
                    if (item.MissionId == mission.id) earlier |= item.Bit;
            }
            return 0;
        }

        static int Active(MatchState state, int team, string kind)
        {
            return Enabled && state?.campaignKeepsakes > 0 && team == FirstMatchRaces.PlayerTeam &&
                FirstMatchMissions.Is(state) && FirstMatchRaces.IsHero(kind) ? state.campaignKeepsakes : 0;
        }

        static int Bonus(MatchState state, int team, string kind, Func<CampaignKeepsake, int> value)
        {
            int mask = Active(state, team, kind);
            if (mask == 0) return 0;
            var campaign = FirstMatchCampaigns.ForMission(state.mission.id);
            if (campaign == null) return 0;
            int bonus = 0;
            foreach (var item in campaign.Keepsakes)
                if ((mask & item.Bit) != 0) bonus += value(item);
            return bonus;
        }

        internal static int Health(MatchState state, int team, string kind) => Bonus(state, team, kind, item => item.Health);
        internal static int Attack(MatchState state, int team, string kind) => Bonus(state, team, kind, item => item.Damage);
        internal static int Armour(MatchState state, MatchUnit target) => Bonus(state, target.team, target.kind, item => item.Armour);
        internal static int Sight(MatchState state, MatchUnit unit) => Bonus(state, unit.team, unit.kind, item => item.Sight);

        internal static int MaxSightBonus
        {
            get
            {
                int largest = 0;
                foreach (var campaign in FirstMatchCampaigns.All())
                {
                    int total = 0;
                    foreach (var item in campaign.Keepsakes) total += item.Sight;
                    largest = Math.Max(largest, total);
                }
                return largest;
            }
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
            var all = missions ?? FirstMatchCampaigns.ForMission(d.id)?.Missions ?? Array.Empty<MissionDef>();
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
            for (int i = Math.Max(0, seen); i < s.mission.opened.Count; i++) names.Add(OpenedName(s, s.mission.opened[i]));
            return names.Count == 0 ? "" : "New: " + string.Join(", ", names) + ".";
        }

        static string OpenedName(MatchState s, string id)
        {
            if (id == WallUpgrades) return "wall and tower upgrades";
            if (id.StartsWith("hall-", StringComparison.Ordinal)) return FirstMatchRaces.Trained(s, FirstMatchRaces.PlayerTeam, Role.Headquarters) + " level " + id.Substring(5);
            if (Array.IndexOf(FirstMatchProgression.LineIds, id) >= 0 || id == FirstMatchProgression.Fortress) return FirstMatchProgression.Short(id) + " research";
            var skill = SkillByKey(id);
            return skill != null ? skill.Name : id;
        }

        // ---- the hero's kit (AI-528) ----

        static SkillDef SkillByKey(string key) => Array.Find(FirstMatchKits.Table.Skills, k => k.Key == key);

        // The player's mission hero: the first hero placed for seat 0, else the first one a trigger brings; null without one.
        public static HeroDef Hero(MissionDef d)
        {
            var campaign = FirstMatchCampaigns.ForMission(d.id);
            HeroDef Find(string kind)
            {
                if (!FirstMatchRaces.IsHero(kind)) return null;
                var hero = Array.Find(FirstMatchKits.Table.Heroes, h => h.Kind == kind);
                if (campaign == null) return hero;
                if (hero?.Race != campaign.Race) return null;
                foreach (var entry in campaign.Heroes)
                    if (entry.Kind == kind) return hero;
                return null;
            }

            foreach (var p in d.place)
                if (p.team == FirstMatchRaces.PlayerTeam && Find(p.kind) is { } placed) return placed;
            foreach (var t in d.triggers)
                foreach (var a in t.actions)
                    if (a.act == MissionDo.Spawn && a.team == FirstMatchRaces.PlayerTeam)
                        foreach (var kind in a.kinds)
                            if (Find(kind) is { } spawned) return spawned;
            return null;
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
