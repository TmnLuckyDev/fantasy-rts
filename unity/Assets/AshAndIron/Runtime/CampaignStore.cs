using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-523: the campaign's progress record and the mission's own save slot.
    [Serializable]
    public sealed class CampaignHero
    {
        public int xp;
        public int[] skills = new int[0]; // learned SkillDef ids
    }

    [Serializable]
    public sealed class CampaignMissionRecord
    {
        public string id;
        public int stars;                                  // 1..3, best kept
        public CampaignHero[] heroes = new CampaignHero[0]; // at the end of the won mission: [0] Vanguard, [1] Pathfinder
    }

    [Serializable]
    public sealed class CampaignRecord
    {
        public int version = FirstMatchCampaign.Version;
        public List<CampaignMissionRecord> missions = new List<CampaignMissionRecord>(); // won missions only
        public CampaignMissionRecord Of(string id) => missions.Find(m => m.id == id);
        public int Stars(string id) => Of(id)?.stars ?? 0;
    }

    // `missions` is the campaign order; null = FirstMatchMissions.All.
    public static class FirstMatchCampaign
    {
        public const int Version = 1;
        public const bool CarryHeroes = true; // the one switch: false = every mission starts its heroes at its own level
        public const string Key = "AshAndIron.Campaign", CorruptKey = "AshAndIron.Campaign.corrupt";

        public static CampaignRecord Load(ISetupStore store) => new CampaignRecord();
        public static void Save(ISetupStore store, CampaignRecord r) { }
        public static int StarsFor(MatchState s) => 0;                    // 0..3 for this match
        public static int Record(CampaignRecord r, MatchState s) => 0;    // records a won mission; returns this play's stars
        public static string Next(CampaignRecord r, IReadOnlyList<MissionDef> missions = null) => null; // first without a star; null = all won
        public static bool Unlocked(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null) => true;
        public static CampaignHero[] StartHeroes(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null, bool carry = CarryHeroes) =>
            new[] { new CampaignHero(), new CampaignHero() };
        public static MatchState Start(CampaignRecord r, string id, IReadOnlyList<MissionDef> missions = null) => FirstMatchSimulation.NewMission(id);
    }

    public enum CampaignSaveState { None, Ready, Changed, Damaged }

    public readonly struct CampaignSaveInfo
    {
        public readonly CampaignSaveState State;
        public readonly string MissionId, Reason; // Reason: "" when None or Ready, else a line the menu can show
        public bool CanResume => State == CampaignSaveState.Ready;
        public CampaignSaveInfo(CampaignSaveState state, string missionId = "", string reason = "") { State = state; MissionId = missionId; Reason = reason; }
    }

    // Every method takes the skirmish save path (the runtime's SavePath). A running mission autosaves with
    // MatchSaveStore.Save(CampaignSave.PathFor(path), state), or Write.
    public static class CampaignSave
    {
        public static string PathFor(string skirmishPath) => skirmishPath + ".mission";
        public static void Write(string skirmishPath, MatchState state, Action beforeFlush = null) => MatchSaveStore.Save(PathFor(skirmishPath), state, beforeFlush);
        public static CampaignSaveInfo Read(string skirmishPath) => new CampaignSaveInfo(CampaignSaveState.None);
        public static bool TryLoad(string skirmishPath, out MatchState state, out CampaignSaveInfo info) { state = null; info = Read(skirmishPath); return false; }
        public static void Clear(string skirmishPath) { } // before a mission starts and after it ends
    }
}
