using System.Collections.Generic;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyGroups(StringBuilder keys)
    {
        var root = new GameObject("AI-434 groups probe");
        root.SetActive(false);
        var logged = Debug.unityLogger.filterLogType;
        try
        {
            Debug.unityLogger.filterLogType = LogType.Warning;
            var runtime = root.AddComponent<FirstMatchRuntime>();
            var camera = root.AddComponent<Camera>();
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            void Set(string field, object value) => typeof(FirstMatchRuntime).GetField(field, fields).SetValue(runtime, value);
            var selection = (List<int>)typeof(FirstMatchRuntime).GetField("selectedGroup", fields).GetValue(runtime);
            void Mark(params int[] ids)
            {
                int selected = -1;
                FirstMatchSelection.Commit(new List<int>(ids), ref selected, selection);
                Set("selected", selected);
            }

            var s = CardArena();
            var hero = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Vanguard);
            FirstMatchSimulation.Add(s, 54, 0, hero, 12, 12, 100);
            Producer(s, 55, 0, FirstMatchRaces.Barracks, 14, 14);
            var view = new OracleMatchView(() => s);
            Set("state", s);
            Set("matchView", view);
            Set("density", true);
            Set("pausedState", false);
            Set("gameCamera", camera);

            string before = JsonUtility.ToJson(s);
            ulong hash = MatchHash.Compute(s);
            Mark(1, 2, 5, 6, 8, 54, 55); // Hall, worker, two soldiers, enemy, hero and Barracks
            True(runtime.Assign(1), "groups: assign mixed selection");
            var first = runtime.Group(1);
            True(first.Number == 1 && first.Count == 4 && first.MainKind == FirstMatchRaces.Footman &&
                !first.IsSelected, "groups: filter both structures and enemy, keep worker and hero, choose most numerous icon");

            Mark();
            Equal(GroupSelectResult.Selected, runtime.Select(1), "groups: first recall");
            Equal("2,5,6,54", string.Join(",", selection), "groups: recall only own mobiles");
            True(runtime.Group(1).IsSelected, "groups: exact selection lights the button");
            var position = camera.transform.position;
            Equal(GroupSelectResult.Centre, runtime.Select(1), "groups: repeat recall requests camera centre");
            Equal(position, camera.transform.position, "groups: Select leaves the camera to its caller");
            runtime.CentreArmyGroup(1);
            True(camera.transform.position != position, "groups: caller can centre the camera");

            Mark(5, 54);
            True(runtime.Assign(2), "groups: move selected members into slot 2");
            Equal(2, runtime.Group(1).Count, "groups: moved members leave slot 1");
            Mark(54);
            True(runtime.Assign(2), "groups: assignment replaces the target slot");
            Mark(53);
            True(runtime.Assign(3), "groups: slot 3");
            Mark(51);
            True(runtime.Assign(4), "groups: slot 4");
            True(runtime.Clear(4), "groups: clear frees slot 4");
            Equal(GroupSelectResult.None, runtime.Select(4), "groups: empty recall does nothing");
            True(runtime.Assign(4), "groups: clear kept the selected unit");
            Equal(before, JsonUtility.ToJson(s), "groups: raw state JSON remains byte-identical");
            Equal(hash, MatchHash.Compute(s), "groups: match hash remains identical");

            s.armyRally.on = true;
            s.armyRally.x = 13;
            var saved = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            Set("state", saved);
            Set("matchView", new OracleMatchView(() => saved));
            True(saved.armyRally.on && saved.armyRally.x == 13 && runtime.Group(1).Count == 2 &&
                runtime.Group(2).MainKind == hero && runtime.Group(3).Count == 1 && runtime.Group(4).Count == 1,
                "groups: all four slots round trip beside the army rally");
            var old = MatchSaveStore.Parse(before);
            Set("state", old);
            for (int n = 1; n <= FirstMatchRuntime.ArmyGroupCount; n++)
                Equal(0, runtime.Group(n).Count, "groups: older save starts empty");

            Set("state", s);
            Set("matchView", view);
            FirstMatchSimulation.Find(s, 6).hp = 0;
            FirstMatchSimulation.TryDismiss(s, 0, new List<int> { 2 }, out var refused);
            Equal("", refused, "groups: worker dismissed");
            FirstMatchSimulation.Add(s, 60, 0, FirstMatchRaces.Footman, 12, 14, 100);
            view.Invalidate();
            Equal(0, runtime.Group(1).Count, "groups: death and dismissal free the slot and the new soldier stays unassigned");
            Mark(60);
            True(runtime.Assign(1), "groups: freed slot can be reused");

            // The room presents both seats as local seat zero. Keep the shadow empty to exercise the view as the entity source.
            Set("state", new MatchState());
            for (int seat = 0; seat < 2; seat++)
            {
                int mine = seat == 0 ? 54 : 8;
                Set("matchView", new RoomMatchView(view, seat, () => false));
                Mark(8, 54);
                True(runtime.Assign(1), "groups: room assignment for seat " + seat);
                Mark();
                Equal(GroupSelectResult.Selected, runtime.Select(1), "groups: room recall for seat " + seat);
                Equal(mine, (int)typeof(FirstMatchRuntime).GetField("selected", fields).GetValue(runtime),
                    "groups: room recall selects the correct owner");
            }
        }
        finally
        {
            Debug.unityLogger.filterLogType = logged;
            Object.DestroyImmediate(root);
        }
        keys.Append(" army_groups=1");
    }
}
