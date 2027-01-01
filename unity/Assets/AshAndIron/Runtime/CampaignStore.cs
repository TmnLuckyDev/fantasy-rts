using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-523: the campaign's progress record and the mission's own save slot.
    [Serializable]
    public sealed class CampaignHero
    {
        public int xp;
        public int[] skills = new int[0]; // learned SkillDef ids; AI-535: id + Rank2Order as well for a skill at rank 2
    }

    [Serializable]
    public sealed class CampaignMissionRecord
    {
        public string id;
        public int optionalGoals;                            // bit per completed optional objective
        public OrcCageChoice orcCages; // the latest completed Under the Hill route
        public int stars;                                  // 1..3, best kept
        public CampaignHero[] heroes = new CampaignHero[0]; // at the end of the won mission: [0] Vanguard, [1] Pathfinder
    }

    public enum OrcCageChoice { Unknown, LeftClosed, Opened }

    [Serializable]
    public sealed class CampaignRecord
    {
        [NonSerialized] public string CampaignId = FirstMatchCampaigns.HumanId;
        public int version = FirstMatchCampaign.Version;
        public List<CampaignMissionRecord> missions = new List<CampaignMissionRecord>(); // won missions only
        public CampaignMissionRecord Of(string id) => missions?.Find(m => m?.id == id);
        public int Stars(string id) => Of(id)?.stars ?? 0;
    }

    public static class FirstMatchCampaign
    {
        public const int Version = 1;
        public const bool CarryHeroes = true; // the one switch: false = every mission starts its heroes at its own level
        public const string Key = "AshAndIron.Campaign", CorruptKey = "AshAndIron.Campaign.corrupt";

        // Missing or damaged data reads as an empty record; damaged text is kept aside. A newer record is read as far as
        // possible and never written over.
        static string Scoped(string key, string campaignId) =>
            campaignId == FirstMatchCampaigns.HumanId ? key : key + "." + campaignId;

        static CampaignDef Definition(CampaignRecord record) => FirstMatchCampaigns.Get(record.CampaignId);

        static IReadOnlyList<MissionDef> Order(CampaignRecord record, IReadOnlyList<MissionDef> missions) =>
            missions ?? Definition(record)?.Missions ?? Array.Empty<MissionDef>();

        static bool Belongs(CampaignRecord record, string id)
        {
            var campaign = FirstMatchCampaigns.ForMission(id);
            if (campaign != null) return campaign.Id == record.CampaignId;
            return record.CampaignId == FirstMatchCampaigns.HumanId && FirstMatchMissions.Get(id) != null;
        }

        public static CampaignRecord Load(ISetupStore store, string campaignId = FirstMatchCampaigns.HumanId)
        {
            var raw = store.Get(Scoped(Key, campaignId), ""); CampaignRecord r = null;
            if (!string.IsNullOrEmpty(raw))
            {
                try { r = new CampaignRecord { version = 0 }; JsonUtility.FromJsonOverwrite(raw, r); } catch { r = null; }
                if (r == null || r.version < 1) { store.Set(Scoped(CorruptKey, campaignId), raw); r = null; }
            }
            if (r == null) return new CampaignRecord { CampaignId = campaignId };
            r.CampaignId = campaignId;
            var campaign = Definition(r);
            var clean = new List<CampaignMissionRecord>();
            if (r.missions != null)
                foreach (var m in r.missions)
                {
                    if (m == null || string.IsNullOrEmpty(m.id)) continue;
                    if (campaign?.Chapter(m.id) == null) { clean.Add(m); continue; }
                    if (m.stars < 1 || clean.Exists(x => x.id == m.id)) continue;
                    m.stars = Math.Min(m.stars, 3); m.heroes = Pair(m.heroes); clean.Add(m);
                }
            r.missions = clean;
            return r;
        }

        public static bool Save(ISetupStore store, CampaignRecord r) => r.version <= Version && Definition(r) != null && store.TrySet(Scoped(Key, r.CampaignId), JsonUtility.ToJson(r));

        // One for the win, one for the optional goal, one for both within the mission's target time.
        public static int StarsFor(MatchState s)
        {
            var d = FirstMatchMissions.Of(s);
            if (d == null || s.outcome != "Victory") return 0;
            int optional = 0, done = 0;
            for (int i = 0; i < d.goals.Length; i++)
                if (d.goals[i].optional) { optional++; if (s.mission.goals[i] == (int)MissionGoalState.Done) done++; }
            if (optional == 0 || done < optional) return 1;
            return d.targetTicks <= 0 || s.tick <= d.targetTicks ? 3 : 2;
        }

        public static int Record(CampaignRecord r, MatchState s, IReadOnlyList<MissionDef> missions = null)
        {
            if (!Belongs(r, s?.mission?.id)) return 0;
            int stars = StarsFor(s);
            if (stars == 0) return 0;
            var id = s.mission.id;
            var start = StartHeroes(r, id, missions);
            var entry = r.Of(id);
            if (entry == null) r.missions.Add(entry = new CampaignMissionRecord { id = id });
            entry.stars = Math.Max(entry.stars, stars);
            var definition = FirstMatchMissions.Of(s);
            for (int i = 0; i < definition.goals.Length; i++)
                if (definition.goals[i].optional && s.mission.goals[i] == (int)MissionGoalState.Done)
                    entry.optionalGoals |= 1 << i;
            var memory = Definition(r)?.Memory;
            if (memory.HasValue && id == memory.Value.Source)
                entry.orcCages = s.mission.goals[memory.Value.Goal] == (int)MissionGoalState.Done
                    ? OrcCageChoice.Opened : OrcCageChoice.LeftClosed;
            entry.heroes = Pair(entry.heroes);
            var kit = s.kits != null && s.kits.version != 0 ? FirstMatchKits.Table.Hero(s.kits.hero[0]) : null;
            for (int slot = 0; slot < 2; slot++)
            {
                // What the hero brought is never lost: a mission's level limit or an absent hero keeps it.
                var end = new CampaignHero { xp = Math.Max(start[slot].xp, s.heroes?.xp != null && slot < s.heroes.xp.Length ? s.heroes.xp[slot] : 0), skills = entry.heroes[slot].skills.Length > 0 ? entry.heroes[slot].skills : start[slot].skills };
                if (kit != null && slot == (kit.Role == (int)Role.Pathfinder ? 1 : 0))
                {
                    // A mission may use a smaller kit or a lower level cap. Keep the skills brought in.
                    var learned = new List<int>(start[slot].skills);
                    for (int i = 0; i < 2 * FirstMatchKits.Slots; i++) // AI-535: the upper bits are rank 2
                        if ((s.kits.learned[0] & 1 << i) != 0 && s.kits.skill[i % FirstMatchKits.Slots] != 0)
                        {
                            int skill = s.kits.skill[i % FirstMatchKits.Slots] + (i < FirstMatchKits.Slots ? 0 : FirstMatchKits.Rank2Order);
                            if (!learned.Contains(skill)) learned.Add(skill);
                        }
                    end.skills = learned.ToArray();
                }
                var best = entry.heroes[slot];
                if (end.xp < best.xp) continue;
                // Keep the recorded skill set if the replay chose a different kit. A replay can
                // improve that set by retaining all of it and learning more.
                foreach (int skill in best.skills)
                    if (Array.IndexOf(end.skills, skill) < 0) { end.skills = best.skills; break; }
                entry.heroes[slot] = end;
            }
            return stars;
        }

        public static int TotalStars(CampaignRecord r)
        {
            int stars = 0;
            foreach (var mission in Order(r, null)) stars += r.Stars(mission.id);
            return stars;
        }

        static bool DidOptional(CampaignRecord record, string id, int goal)
        {
            var entry = record.Of(id);
            // Two stars already means every optional goal was done in older campaign records.
            return entry != null && (entry.stars >= 2 || (entry.optionalGoals & (1 << goal)) != 0);
        }

        // Older victories already record the finds, even while keepsakes are disabled.
        public static int KeepsakesFor(CampaignRecord record, string missionId)
        {
            if (!CampaignKeepsakes.Enabled || !Belongs(record, missionId)) return 0;
            int allowed = CampaignKeepsakes.Allowed(missionId), earned = 0;
            foreach (var item in Definition(record)?.Keepsakes ?? Array.Empty<CampaignKeepsake>())
                if ((allowed & item.Bit) != 0 && DidOptional(record, item.MissionId, item.Goal))
                    earned |= item.Bit;
            return earned;
        }

        public static CampaignKeepsake KeepsakeFound(MatchState state)
        {
            if (!CampaignKeepsakes.Enabled || !FirstMatchMissions.Is(state) || state.outcome != "Victory") return null;
            var campaign = FirstMatchCampaigns.ForMission(state.mission.id);
            foreach (var item in campaign?.Keepsakes ?? Array.Empty<CampaignKeepsake>())
                if (state.mission.id == item.MissionId && state.mission.goals[item.Goal] == (int)MissionGoalState.Done)
                    return item;
            return null;
        }

        public static string[] BriefMemory(CampaignRecord r, string id)
        {
            var memory = Definition(r)?.Memory;
            if (!memory.HasValue || memory.Value.Target != id) return null;
            return r.Of(memory.Value.Source)?.orcCages switch
            {
                OrcCageChoice.Opened => memory.Value.Opened,
                OrcCageChoice.LeftClosed => memory.Value.Closed,
                _ => null
            };
        }

        public static string Next(CampaignRecord r, IReadOnlyList<MissionDef> missions = null)
        {
            foreach (var d in Order(r, missions)) if (r.Stars(d.id) == 0) return d.id;
            return null;
        }

        public static bool Unlocked(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null)
        {
            var list = Order(r, missions); int at = At(list, id);
            return at >= 0 && (at == 0 || r.Stars(id) > 0 || r.Stars(list[at - 1].id) > 0);
        }

        // What the heroes bring into a mission: the end of the nearest earlier mission that is won, never a sum and never
        // anything from this or a later mission. So replays cannot stack.
        public static CampaignHero[] StartHeroes(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null, bool carry = CarryHeroes)
        {
            var list = Order(r, missions);
            if (carry)
                for (int i = At(list, id) - 1; i >= 0; i--)
                {
                    var won = r.Of(list[i].id);
                    if (won != null) return Pair(won.heroes);
                }
            return Pair(null);
        }

        // `picks`: the kit skill ids chosen on the start page (FirstMatchMissions.KitChoices), null = the mission's default.
        // `difficulty`: null keeps the mission's own (AI-537: it decides which units are there, so it is given here, not set afterwards).
        public static MatchState Start(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null, int[] picks = null, string difficulty = null)
        {
            if (!Belongs(r, id)) return null;
            var heroes = StartHeroes(r, id, missions);
            var learned = new List<int>(heroes[0].skills); learned.AddRange(heroes[1].skills); // AI-528: ids are per hero
            var earlier = CampaignChoice.None;
            foreach (var choice in Definition(r)?.Choices ?? Array.Empty<(string Source, int Goal, string Target, CampaignChoice Choice)>())
                if (choice.Target == id && DidOptional(r, choice.Source, choice.Goal)) earlier |= choice.Choice;
            return FirstMatchSimulation.NewMission(id, new[] { heroes[0].xp, heroes[1].xp }, learned.ToArray(), picks, difficulty, earlier, KeepsakesFor(r, id));
        }

        // A resumed attempt can have different briefing choices from the current menu preferences.
        public static MatchState Restart(CampaignRecord r, MatchState previous, IReadOnlyList<MissionDef> missions = null)
        {
            if (!FirstMatchMissions.Is(previous)) return null;
            int[] picks = null;
            if (previous.kits?.version == FirstMatchKits.Version)
            {
                picks = new int[FirstMatchKits.Slots];
                Array.Copy(previous.kits.skill, picks, picks.Length);
            }
            return Start(r, previous.mission.id, missions, picks, previous.seats.difficulty);
        }

        static int At(IReadOnlyList<MissionDef> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].id == id) return i;
            return -1;
        }

        // A clean copy with exactly the two heroes.
        static CampaignHero[] Pair(CampaignHero[] from)
        {
            var two = new CampaignHero[2];
            for (int i = 0; i < 2; i++)
            {
                var h = from != null && i < from.Length ? from[i] : null;
                two[i] = new CampaignHero { xp = Math.Max(0, Math.Min(FirstMatchHeroes.MaxXp, h?.xp ?? 0)), skills = h?.skills == null ? new int[0] : (int[])h.skills.Clone() };
            }
            return two;
        }
    }

    public enum CampaignSaveState { None, Ready, Changed, Damaged, Unsupported }

    public readonly struct CampaignSaveInfo
    {
        public readonly CampaignSaveState State;
        public readonly string MissionId, Reason; // Reason: a line the menu can show when a save needs attention
        public readonly int Keepsakes;
        public bool CanResume => State == CampaignSaveState.Ready;
        public CampaignSaveInfo(CampaignSaveState state, string missionId = "", string reason = "", int keepsakes = 0)
        {
            State = state; MissionId = missionId; Reason = reason; Keepsakes = keepsakes;
        }
    }

    // Every method takes the skirmish save path (the runtime's SavePath). A running mission autosaves with
    // MatchSaveStore.Save(CampaignSave.PathFor(path), state), or Write.
    public static class CampaignSave
    {
        public const string ChangedReason = "This mission has changed since you saved. Start it again.",
            GoneReason = "The saved mission is no longer in the game.", DamagedReason = "The saved mission could not be read. Start it again.",
            NewReason = "The mission save is from a newer game version. Update the game to resume.",
            OldReason = "The mission save is from an older game version. Start the mission again.",
            RecoveryReason = "The latest save could not be read. You can resume an earlier save.";

        public static string IdForMission(string missionId) =>
            FirstMatchCampaigns.ForMission(missionId)?.Id ?? FirstMatchCampaigns.HumanId;

        public static string PathFor(string skirmishPath, string campaignId = FirstMatchCampaigns.HumanId)
        {
            if (campaignId == FirstMatchCampaigns.HumanId) return skirmishPath + MatchSaveStore.MissionSuffix;
            return skirmishPath + MatchSaveStore.CampaignSlotMarker + campaignId + MatchSaveStore.MissionSuffix;
        }

        public static void Write(string skirmishPath, MatchState state, Action beforeFlush = null)
        {
            if (!FirstMatchMissions.Is(state)) throw new System.IO.InvalidDataException("A mission and a skirmish have their own save slots.");
            var campaignId = IdForMission(state.mission.id);
            var path = PathFor(skirmishPath, campaignId);
            if (!PreserveUnavailable(path, campaignId)) throw new System.IO.IOException("Could not preserve the previous mission save.");
            MatchSaveStore.Save(path, state, beforeFlush);
        }

        public static CampaignSaveInfo Read(string skirmishPath, string campaignId = FirstMatchCampaigns.HumanId) =>
            ReadSlot(PathFor(skirmishPath, campaignId), campaignId, out _, out _);

        static CampaignSaveInfo ReadSlot(string path, string campaignId, out MatchState state, out bool recovered)
        {
            state = null; recovered = false;
            if (!MatchSaveStore.HasAny(path)) return new CampaignSaveInfo(CampaignSaveState.None);
            var current = Inspect(MatchSaveStore.Stored(path, false), campaignId, out state);
            if (current.State != CampaignSaveState.Damaged) return current;
            var previous = Inspect(MatchSaveStore.Stored(path, true), campaignId, out var backup);
            if (previous.State == CampaignSaveState.Damaged ||
                (current.MissionId.Length != 0 && current.MissionId != previous.MissionId)) return current;
            recovered = true;
            state = backup;
            return previous.CanResume ? new CampaignSaveInfo(previous.State, previous.MissionId, RecoveryReason, previous.Keepsakes) : previous;
        }

        static CampaignSaveInfo Inspect(string text, string campaignId, out MatchState state)
        {
            state = null;
            var damaged = new CampaignSaveInfo(CampaignSaveState.Damaged, "", DamagedReason);
            try
            {
                var s = string.IsNullOrEmpty(text) ? null : MatchSaveStore.Parse(text);
                if (string.IsNullOrEmpty(s?.mission?.id)) return damaged;
                var id = s.mission.id;
                damaged = new CampaignSaveInfo(CampaignSaveState.Damaged, id, DamagedReason);
                if (s.revision > MatchSaveStore.Revision || s.mission.version > FirstMatchMissions.Version)
                    return new CampaignSaveInfo(CampaignSaveState.Unsupported, id, NewReason);
                if (s.revision < MatchSaveStore.Revision || s.mission.version < FirstMatchMissions.Version)
                    return new CampaignSaveInfo(CampaignSaveState.Unsupported, id, OldReason);
                var definition = FirstMatchMissions.Get(id);
                if (definition == null || IdForMission(id) != campaignId) return new CampaignSaveInfo(CampaignSaveState.Changed, id, GoneReason);
                if (s.mission.revision != definition.revision)
                    return new CampaignSaveInfo(CampaignSaveState.Changed, id, ChangedReason);
                if (s.campaignKeepsakes != 0 && !CampaignKeepsakes.Enabled)
                    return new CampaignSaveInfo(CampaignSaveState.Changed, id, ChangedReason);
                if (!MatchSaveStore.IsValid(s)) return damaged;
                state = s;
                return new CampaignSaveInfo(CampaignSaveState.Ready, id, keepsakes: s.campaignKeepsakes);
            }
            catch { return damaged; }
        }

        public static bool TryLoad(string skirmishPath, out MatchState state, out CampaignSaveInfo info, string expectedMissionId = null,
            string campaignId = FirstMatchCampaigns.HumanId)
        {
            state = null;
            var path = PathFor(skirmishPath, campaignId);
            info = ReadSlot(path, campaignId, out var loaded, out bool recovered);
            if (!info.CanResume) return false;
            if (expectedMissionId != null && info.MissionId != expectedMissionId)
            {
                info = new CampaignSaveInfo(CampaignSaveState.Damaged, info.MissionId, "The save belongs to a different mission.");
                return false;
            }
            if (!recovered || MatchSaveStore.TryLoad(path, out loaded, out _, restorePrevious: true, missionId: info.MissionId))
            {
                state = loaded;
                return true;
            }
            info = new CampaignSaveInfo(CampaignSaveState.Damaged, info.MissionId, DamagedReason);
            return false;
        }

        // Before a mission starts (so no other mission's older generation stays) and after it ends.
        public static bool Clear(string skirmishPath, string campaignId = FirstMatchCampaigns.HumanId)
        {
            var path = PathFor(skirmishPath, campaignId);
            if (!PreserveUnavailable(path, campaignId)) return false;
            MatchSaveStore.DeleteMission(path);
            return true;
        }

        static bool PreserveUnavailable(string slot, string campaignId)
        {
            if (!MatchSaveStore.HasAny(slot)) return true;
            bool Unavailable(bool previous)
            {
                try
                {
                    var text = MatchSaveStore.Stored(slot, previous);
                    var saved = string.IsNullOrEmpty(text) ? null : MatchSaveStore.Parse(text);
                    string id = saved?.mission?.id;
                    return !string.IsNullOrEmpty(id) && (FirstMatchMissions.Get(id) == null || IdForMission(id) != campaignId ||
                        saved.revision > MatchSaveStore.Revision || saved.mission.version > FirstMatchMissions.Version);
                }
                catch { return false; }
            }
            return (!Unavailable(false) && !Unavailable(true)) || MatchSaveStore.PreserveRecovery(slot);
        }
    }
}
