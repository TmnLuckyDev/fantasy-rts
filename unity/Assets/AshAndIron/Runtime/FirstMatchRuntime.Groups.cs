using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum GroupSelectResult { None, Selected, Centre }

    public readonly struct ArmyGroupInfo
    {
        public readonly int Number, Count;
        public readonly string MainKind;
        public readonly bool IsSelected;

        internal ArmyGroupInfo(int number, int count = 0, string mainKind = null, bool isSelected = false)
        {
            Number = number;
            Count = count;
            MainKind = mainKind;
            IsSelected = isSelected;
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        public const int ArmyGroupCount = MatchArmyGroups.Count;

        readonly List<int> groupSelection = new List<int>();
        readonly Dictionary<string, int> groupKinds = new Dictionary<string, int>(StringComparer.Ordinal);

        // A value snapshot for one button. MainKind is the most numerous kind (ordinal name breaks ties).
        public ArmyGroupInfo Group(int number)
        {
            var members = GroupMembers(number);
            if (members == null || members.Count == 0) return new ArmyGroupInfo(number);

            groupKinds.Clear();
            int most = 0, onMap = 0;
            string main = null;
            bool matches = siteSel <= 0 && enemySel <= 0;
            bool multi = FirstMatchGroup.IsGroup(selectedGroup);
            var view = MatchView;
            foreach (int id in members)
            {
                string kind;
                if (TryGroupUnit(view, id, out var unit))
                {
                    kind = unit.Kind;
                    matches &= multi
                        ? onMap < selectedGroup.Count && selectedGroup[onMap] == id
                        : onMap == 0 && selected == id;
                    onMap++;
                }
                else kind = EmbarkedGroupKind(id);

                if (kind == null) continue;
                groupKinds.TryGetValue(kind, out int count);
                groupKinds[kind] = ++count;
                if (count > most || (count == most && string.CompareOrdinal(kind, main) < 0))
                {
                    most = count;
                    main = kind;
                }
            }

            return new ArmyGroupInfo(number, members.Count, main,
                matches && onMap > 0 && onMap == (multi ? selectedGroup.Count : 1));
        }

        // Replaces this slot with the current own mobile selection. An empty selection frees the slot.
        public bool Assign(int number)
        {
            if (!CanUseGroups) return false;
            var members = GroupMembers(number);
            if (members == null) return false;

            CollectGroupSelection(combatOnly: false);
            groupSelection.Sort();
            if (SameGroupMembers(members, groupSelection)) return false;
            MoveSelectedGroupMembers(number);
            members.Clear();
            members.AddRange(groupSelection);
            SaveGroups();
            return true;
        }

        // Adds live own army units to an occupied slot, retaining its surviving members and passengers.
        bool AddSelectedTroops(int number)
        {
            if (!CanUseGroups) return false;
            var members = GroupMembers(number);
            if (members == null || members.Count == 0) return false;

            CollectGroupSelection(combatOnly: true);
            groupSelection.RemoveAll(members.Contains);
            if (groupSelection.Count == 0) return false;

            MoveSelectedGroupMembers(number);
            members.AddRange(groupSelection);
            members.Sort();
            SaveGroups();
            return true;
        }

        void CollectGroupSelection(bool combatOnly)
        {
            var view = MatchView;
            groupSelection.Clear();
            foreach (int id in FirstMatchSelection.Current(selectedGroup, selected))
                if (TryGroupUnit(view, id, out var unit) &&
                    (!combatOnly || FirstMatchRaces.IsCombat(unit.Kind) || FirstMatchRaces.RoleOf(unit.Kind) == Role.Support) && // AI-485
                    !groupSelection.Contains(id))
                    groupSelection.Add(id);
        }

        // A unit belongs to one slot, as with assignment.
        void MoveSelectedGroupMembers(int number)
        {
            for (int n = 1; n <= ArmyGroupCount; n++)
            {
                if (n == number) continue;
                var other = state.armyGroups.Members(n);
                foreach (int id in groupSelection) other.Remove(id);
            }
        }

        // Selects the available members, or returns Centre for an exact match so the caller can move the camera.
        public GroupSelectResult Select(int number)
        {
            if (!CanUseGroups) return GroupSelectResult.None;
            var members = GroupMembers(number);
            if (members == null || members.Count == 0) return GroupSelectResult.None;
            if (Group(number).IsSelected)
            {
                FinishSelectGesture(1);
                return GroupSelectResult.Centre;
            }

            var view = MatchView;
            groupSelection.Clear();
            foreach (int id in members)
                if (TryGroupUnit(view, id, out _)) groupSelection.Add(id);
            if (groupSelection.Count == 0) return GroupSelectResult.None;

            CancelMouseGestures();
            Disarm();
            CloseUnitMenus();
            cardTab = "";
            siteSel = -1;
            enemySel = -1;
            FirstMatchSelection.Commit(groupSelection, ref selected, selectedGroup);
            FinishSelectGesture(groupSelection.Count);
            return GroupSelectResult.Selected;
        }

        // Frees a slot while keeping the current unit selection.
        public bool Clear(int number)
        {
            if (!CanUseGroups) return false;
            var members = GroupMembers(number);
            if (members == null || members.Count == 0) return false;
            members.Clear();
            SaveGroups();
            return true;
        }

        // Optional camera action for callers of Select. Uses the current centroid of the group's units on the map.
        public void CentreArmyGroup(int number)
        {
            if (gameCamera == null || !Group(number).IsSelected) return;
            var view = MatchView;
            float x = 0, y = 0;
            int count = 0;
            foreach (int id in state.armyGroups.Members(number))
            {
                if (!TryGroupUnit(view, id, out var unit)) continue;
                x += unit.Fx;
                y += unit.Fy;
                count++;
            }
            if (count == 0) return;
            var position = gameCamera.transform.position;
            gameCamera.transform.position = new Vector3(x / count, position.y, y / count - CameraGroundForward);
            ClampCamera();
        }

        bool CanUseGroups => state != null && !paused && !menuOpen && !placing.Active &&
            (flow == null || !flow.Blocking) && FirstMatchCombat.CanAcceptGameplay(state.outcome);

        static bool TryGroupUnit(IMatchView view, int id, out ViewUnit unit)
        {
            unit = default;
            return id > 0 && FirstMatchViewBridge.TryUnit(view, id, out unit) &&
                unit.Seat == FirstMatchRaces.PlayerTeam && unit.Hp > 0 && FirstMatchRaces.Of(unit.Kind).IsUnit;
        }

        // Passengers still belong to their groups while aboard. Like other match controls, recall can only select them ashore.
        string EmbarkedGroupKind(int id)
        {
            var cargo = state.ferry?.cargo;
            if (cargo == null) return null;
            foreach (var unit in cargo)
                if (unit != null && unit.id == id && unit.team == FirstMatchRaces.PlayerTeam && unit.hp > 0 &&
                    FirstMatchRaces.Of(unit.kind).IsUnit)
                    return unit.kind;
            return null;
        }

        List<int> GroupMembers(int number)
        {
            var members = state?.armyGroups.Members(number);
            if (members == null || members.Count == 0) return members;

            var view = MatchView; // RoomMatchView normalizes my seat to zero for both slots.
            for (int i = members.Count - 1; i >= 0; i--)
            {
                int id = members[i];
                if (!TryGroupUnit(view, id, out _) && EmbarkedGroupKind(id) == null) members.RemoveAt(i);
            }
            return members;
        }

        void PruneArmyGroups()
        {
            for (int n = 1; n <= ArmyGroupCount; n++) GroupMembers(n);
        }

        void SaveGroups()
        {
            // Group input changes no orders. If one is already queued, save after the normal drain.
            if (queue.Pending > 0 && session == null) saveDue = true;
            else Save();
        }

        static bool SameGroupMembers(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        void ArmyGroupKeyboard()
        {
            if (Application.isMobilePlatform || Input.touchCount > 0 || !CanUseGroups ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return;

            bool assign = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            for (int number = 1; number <= ArmyGroupCount; number++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha0 + number)) continue;
                if (assign) Assign(number);
                else if (Select(number) == GroupSelectResult.Centre) CentreArmyGroup(number);
            }
        }
    }
}
