using System.Globalization;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-521: developer only (editor and development builds): ?c1map=<id> opens a campaign map to look at it, with a few units standing at its
    // places and the clock stopped. &at=x,y puts the camera there, &seen=all lifts the fog. No mission runs and nothing is saved on purpose.
    public sealed partial class FirstMatchRuntime
    {
        bool mapLooked;

        static string LookOption(string name)
        {
            var url = Application.absoluteURL ?? ""; var q = url.IndexOf('?');
            if (q >= 0) foreach (var part in url.Substring(q + 1).Split('&')) if (part.StartsWith(name + "=")) return part.Substring(name.Length + 1);
            return null;
        }

        void MapLookHook()
        {
            if (mapLooked || !FirstMatchAtlasArt.DevBuild || flow == null || !flow.SetupVisible || session != null) return;
            var id = LookOption("c1map");
            if (!FirstMatchMaps.IsCampaign(id)) { mapLooked = true; return; }
            var terrain = FirstMatchMaps.Get(id);
            mapLooked = true;
            if (terrain == null) { Debug.LogWarning("AI521 " + FirstMatchMaps.LastError); return; }
            var s = MapLookState(terrain.Map);
            ResetPracticeRuntime();
            state = s;
            AdoptPractice();
            CentreOnHome();
            flow.Show();
            flow.SetupVisible = false;
            paused = true;
            if (LookOption("seen") == "all") for (var i = 0; i < state.humanVisibility.Length; i++) state.humanVisibility[i] = 2;
            var at = (LookOption("at") ?? "").Split(',');
            SyncWorld();
            if (at.Length == 2 && int.TryParse(at[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) && int.TryParse(at[1], out var y))
                gameCamera.transform.position = new Vector3(x, gameCamera.transform.position.y, y - CameraGroundForward);
            Debug.Log("AI521_MAP_LOOK id=" + id);
        }

        static MatchState MapLookState(FirstMatchMapData map)
        {
            var s = new MatchState { seats = FirstMatchRaces.SeatsFor(new MatchSetup { computerSeat1 = false }) };
            s.units.Clear(); s.buildings.Clear();
            s.settings = FirstMatchSettings.Defaults();
            s.settings.map = map.Id;
            void Add(int team, Role role, int x, int y)
            {
                var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role);
                if (map.Walkable(x, y)) s.units.Add(new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, hp = FirstMatchRaces.SpawnHp(kind), order = "Idle" });
            }
            Add(0, Role.Vanguard, map.HumanX + 1, map.HumanY);
            for (var i = 0; i < 4; i++) Add(0, Role.Blade, map.HumanX - 1 + i / 2 * 1, map.HumanY - 1 + i % 2 * 2);
            foreach (var group in new[] { ("shrine_foes", 2), ("village_foes", 3), ("camp_foes", 4) })
                if (map.TryPlace(group.Item1, out var at)) for (var i = 0; i < group.Item2; i++) Add(1, Role.Blade, at.X + i % 2, at.Y - i / 2);
            if (map.TryPlace("villagers", out var pen)) { Add(0, Role.Worker, pen.X, pen.Y); Add(0, Role.Worker, pen.X + 1, pen.Y); }
            FirstMatchTwoSeats.Enable(s);
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s);
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s);
            FirstMatchProgression.Start(s);
            FirstMatchDeposits.Ensure(s);
            return s;
        }
    }
}
