using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-216 (Q-P1): every player order as plain data. Apply routes one command to the existing rule entry point for its seat and
    // changes nothing else; a rejection returns the same notice and leaves the state as the direct call would. The runtime still calls the
    // entry points directly (Q-P4 moves it onto a tick-boundary queue). `tick` is only read by a recorder or replayer, never by Apply.
    public enum MatchCommandKind
    {
        Issue,          // ids[0], extra = order, x, y, target                     -> FirstMatchSimulation.Issue
        IssueGroup,     // ids, extra = order, x, y, target                        -> FirstMatchSimulation.IssueGroup (also Repair, Board, Unload, Return orders)
        Build,          // ids[0] = worker, extra = building kind, x, y            -> FirstMatchSimulation.TryBuild
        BuildWallLine,  // ids[0] = worker, x, y to x2, y2                         -> FirstMatchWalls.TryBuildWallLine
        QueueBuild,     // ids[0] = worker, ids[1..] = foundation ids              -> FirstMatchBuildQueue.TryQueue
        CancelFoundation, // ids[0] = foundation                                   -> FirstMatchSimulation.CancelFoundation
        Demolish,       // ids[0] = building                                       -> FirstMatchSimulation.TryDemolish
        Dismiss,        // ids                                                     -> FirstMatchSimulation.TryDismiss
        Train,          // ids[0] = producer, extra = unit kind                    -> FirstMatchTroops.Train
        CancelNewest,   // ids[0] = producer                                       -> FirstMatchTroops.CancelNewest
        ScoutTrain,     // (Town Hall of the seat)                                 -> FirstMatchScout.Train
        ScoutCancel,    //                                                         -> FirstMatchScout.CancelNewest
        UpgradeHall,    //                                                         -> FirstMatchProgression.UpgradeHall
        Research,       // ids[0] = building, extra = research line               -> FirstMatchProgression.StartResearch
        UpgradeStructure, // ids[0] = building                                     -> FirstMatchWalls.StartUpgrade
        UpgradeAll,     // target = (int)Role                                      -> FirstMatchWalls.StartBulkUpgrade
        RallySet,       // ids[0] = producer, x, y                                 -> FirstMatchRally.TrySet
        RallyClear,     // ids[0] = producer                                       -> FirstMatchRally.Clear
        HeroCast,       // ids[0] = hero, x, y                                     -> FirstMatchHeroes.TryCast
        AbilityCast,    // ids[0] = caster                                         -> FirstMatchAbilities.TryCast
        BuildQueued,    // ids[0] = worker, extra = building kind, x, y             -> FirstMatchBuildQueue.TryPlace
        Surrender,      // AI-270: (the seat itself)                               -> the step ends the match
        LearnSkill,     // AI-301c: target = skill id (for the seat)                   -> FirstMatchKits.TryLearn
        SkillCast,      // AI-301c: ids[0] = hero, target = skill id, x, y             -> FirstMatchKits.TryCast
        KeepTraining    // AI-502: extra = unit kind, target = 1 on / 0 off (for the seat) -> FirstMatchKeepTraining.Set
    }

    public struct MatchCommand
    {
        public int seat, tick;
        public MatchCommandKind kind;
        public int[] ids;
        public int x, y, x2, y2, target;
        public string extra;

        public MatchCommand(int seat, int tick, MatchCommandKind kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0)
        { this.seat = seat; this.tick = tick; this.kind = kind; this.ids = ids ?? new int[0]; this.x = x; this.y = y; this.x2 = x2; this.y2 = y2; this.target = target; this.extra = extra ?? ""; }
    }

    public static class FirstMatchCommands
    {
        public const string BadSeat = "That seat cannot give orders.", NoId = "Select a unit first.";

        public static string Apply(MatchState s, MatchCommand c) => Apply(s, c, out _);

        // Returns "" or the notice text of the called rule; `reason` is its stable code ("" when the rule has none).
        public static string Apply(MatchState s, MatchCommand c, out string reason)
        {
            reason = "";
            if (s == null || c.seat < 0 || c.seat > 1) return BadSeat;
            int team = c.seat, id = c.ids != null && c.ids.Length > 0 ? c.ids[0] : 0, x = c.x, y = c.y; string extra = c.extra ?? "";
            switch (c.kind)
            {
                case MatchCommandKind.Issue: return FirstMatchSimulation.Issue(s, team, id, extra, x, y, c.target);
                case MatchCommandKind.IssueGroup: return FirstMatchSimulation.IssueGroup(s, team, c.ids, extra, x, y, out reason, c.target);
                case MatchCommandKind.Build: return FirstMatchSimulation.TryBuild(s, team, id, extra, x, y, out reason);
                case MatchCommandKind.BuildQueued: return FirstMatchBuildQueue.TryPlace(s, team, id, extra, x, y, out reason);
                case MatchCommandKind.BuildWallLine: return FirstMatchWalls.TryBuildWallLine(s, team, id, x, y, c.x2, c.y2, out reason, out _);
                case MatchCommandKind.QueueBuild: { var sites = new List<int>(); for (int i = 1; c.ids != null && i < c.ids.Length; i++) sites.Add(c.ids[i]); return FirstMatchBuildQueue.TryQueue(s, team, id, sites, out reason); }
                case MatchCommandKind.CancelFoundation: return FirstMatchSimulation.CancelFoundation(s, team, id, out reason);
                case MatchCommandKind.Demolish: return FirstMatchSimulation.TryDemolish(s, team, id, out reason);
                case MatchCommandKind.Dismiss: return FirstMatchSimulation.TryDismiss(s, team, c.ids ?? new int[0], out reason);
                case MatchCommandKind.Train: return FirstMatchTroops.Train(s, team, id, extra, out reason);
                case MatchCommandKind.CancelNewest: return FirstMatchTroops.CancelNewest(s, team, id, out reason);
                case MatchCommandKind.ScoutTrain: return FirstMatchScout.Train(s, team);
                case MatchCommandKind.ScoutCancel: return FirstMatchScout.CancelNewest(s, team);
                case MatchCommandKind.UpgradeHall: return FirstMatchProgression.UpgradeHall(s, team, out reason);
                case MatchCommandKind.Research: return FirstMatchProgression.StartResearch(s, team, id, extra, out reason);
                case MatchCommandKind.UpgradeStructure: return FirstMatchWalls.StartUpgrade(s, team, id, out reason);
                case MatchCommandKind.UpgradeAll: return FirstMatchWalls.StartBulkUpgrade(s, team, (Role)c.target, out reason);
                case MatchCommandKind.RallySet: return FirstMatchRally.TrySet(s, team, id, x, y, out reason);
                case MatchCommandKind.RallyClear: return FirstMatchRally.Clear(s, team, id, out reason);
                case MatchCommandKind.HeroCast: return FirstMatchHeroes.TryCast(s, team, id, x, y, out reason);
                case MatchCommandKind.AbilityCast: return FirstMatchAbilities.TryCast(s, team, id, out reason);
                case MatchCommandKind.LearnSkill: return FirstMatchKits.TryLearn(s, team, c.target, out reason);
                case MatchCommandKind.SkillCast: return FirstMatchKits.TryCast(s, team, id, c.target, x, y, out reason);
                case MatchCommandKind.KeepTraining: return FirstMatchKeepTraining.Set(s, team, extra, c.target != 0, out reason);
                case MatchCommandKind.Surrender:
                    if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
                    s.surrendered |= 1 << team; return "";
                default: return NoId;
            }
        }
    }
}
