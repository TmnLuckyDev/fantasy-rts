using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public static partial class MatchSaveStore
    {
        [Serializable]
        sealed class ArmyGroupsNote
        {
            public MatchArmyGroups armyGroups;
        }

        static string WriteArmyGroups(string json, MatchState state)
        {
            var groups = state.armyGroups;
            if (groups == null || !HasArmyGroups(groups)) return json;
            // A save can run before the next presentation frame has pruned casualties.
            if (!FilterArmyGroups(groups, state)) return json;
            groups.version = MatchArmyGroups.SaveVersion;
            return json.Substring(0, json.Length - 1) + "," +
                JsonUtility.ToJson(new ArmyGroupsNote { armyGroups = groups }).Substring(1);
        }

        static MatchArmyGroups ReadArmyGroups(string json, MatchState state)
        {
            var groups = JsonUtility.FromJson<ArmyGroupsNote>(json)?.armyGroups;
            if (groups?.version != MatchArmyGroups.SaveVersion) return new MatchArmyGroups();

            FilterArmyGroups(groups, state);
            return groups;
        }

        static bool HasArmyGroups(MatchArmyGroups groups)
        {
            for (int n = 1; n <= MatchArmyGroups.Count; n++)
                if (groups.Members(n).Count > 0) return true;
            return false;
        }

        static bool FilterArmyGroups(MatchArmyGroups groups, MatchState state)
        {
            var own = new HashSet<int>();
            AddLivingMembers(state.units, own);
            AddLivingMembers(state.ferry?.cargo, own);
            bool any = false;
            for (int n = 1; n <= MatchArmyGroups.Count; n++)
            {
                var ids = groups.Members(n);
                ids.RemoveAll(id => !own.Remove(id)); // also rejects duplicates within and across groups
                ids.Sort();
                any |= ids.Count > 0;
            }
            return any;
        }

        static void AddLivingMembers(List<MatchUnit> units, HashSet<int> own)
        {
            if (units == null) return;
            foreach (var unit in units)
                if (unit != null && unit.id > 0 && unit.hp > 0 && unit.team == FirstMatchRaces.PlayerTeam &&
                    FirstMatchRaces.Of(unit.kind).IsUnit)
                    own.Add(unit.id);
        }
    }
}
