using AshAndIron.Game.Rules;
using UnityEngine;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game
{
    // AI-525: two tiny test missions for developers, only in a development build and only with ?mission525=1 (a hero party without a
    // base) or ?mission525=2 (a base appears after 8 s and there is a clock goal). No menu leads here and no player can reach one.
    public sealed class FirstMatchMissionDev : MonoBehaviour
    {
        const string Aldren = "Aldren the Warden", Footman = "Footman", Grunt = "Grunt", Peasant = "Peasant";
        public const string Party = "dev-525-party", Base = "dev-525-base";
        string id;
        int frames;

        static int Asked()
        {
            var url = Application.absoluteURL ?? "";
            if (!FirstMatchAtlasArt.DevBuild) return 0;
            return url.Contains("mission525=1") ? 1 : url.Contains("mission525=2") ? 2 : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            int asked = Asked();
            if (asked == 0) return;
            Install();
            new GameObject("AI-525 test mission").AddComponent<FirstMatchMissionDev>().id = asked == 1 ? Party : Base;
        }

        // Also for the editor fixture. Other test missions installed before stay reachable.
        public static void Install()
        {
            var earlier = FirstMatchMissions.Extra;
            var party = PartyMission(); var home = BaseMission();
            FirstMatchMissions.Extra = x => x == Party ? party : x == Base ? home : earlier?.Invoke(x);
        }

        void Update()
        {
            if (++frames < 5) return;
            var runtime = FindAnyObjectByType<FirstMatchRuntime>();
            if (runtime != null && runtime.StartMission(id)) Destroy(gameObject);
        }

        static MissionDef PartyMission() => new MissionDef
        {
            id = Party, map = FirstMatchMaps.Practice,
            place = new[] { Put(0, Aldren, 8, 11), Put(0, Footman, 7, 10), Put(0, Footman, 7, 12), Put(0, Footman, 9, 10), Put(0, Footman, 9, 12),
                Put(0, Peasant, 6, 11, "villager"), Put(1, Grunt, 24, 11, "camp"), Put(1, Grunt, 24, 13, "camp") },
            areas = new[] { Area("crossing", 11, 6, 3, 11) },
            goals = new[] { Goal("Reach the old crossing"), Goal("Beat the hunters' camp"), Optional("Free the villagers") },
            triggers = new[]
            {
                On(Time(0), Show(0), Show(2), Say("Oda", "Millbrook's bell did not ring this morning."), Say("Oda", "Take four men, Warden. Find out why.")),
                On(Reach("crossing", Hero), Done(0), Show(1), Say("Aldren", "These axes are too new."),
                    Say("Nera", "Then we follow whoever dropped them, and we do not stop until we have found every single one of the people who vanished from the village in the night.")),
                On(Lost("villager"), Fail(2)),
                On(Dead("camp"), Done(1), Say("Aldren", "The fire is out."), Win()),
            }
        };

        static MissionDef BaseMission() => new MissionDef
        {
            id = Base, map = FirstMatchMaps.Practice,
            place = new[] { Put(0, Aldren, 8, 11), Put(0, Footman, 7, 10), Put(0, Footman, 7, 12), Put(1, Grunt, 30, 11, "camp") },
            goals = new[] { Goal("Hold the crossing", clock: 1), Optional("Lose no man") },
            triggers = new[]
            {
                On(Time(0), Show(0), Say("Oda", "Stone holds what men cannot.")),
                On(Time(600 * Second), Win()),
                On(Time(8 * Second), Spawn(0, null, 5, 11, MissionOrder.Hold, null, "Town Hall", Peasant, Peasant, Peasant), Give(250, 150, 60),
                    Say("Oda", "A hall! Now we can build."), Show(1)),
            }
        };
    }

    public sealed partial class FirstMatchRuntime
    {
        // Starts a mission as the lesson is started: offline, on the old simulation, whatever the address asks for.
        public bool StartMission(string id)
        {
            if (flow == null || session != null || density) return false;
            var next = FirstMatchSimulation.NewMission(id);
            if (next == null) return false;
            ResetPracticeRuntime();
            state = next;
            AdoptPractice();
            ObserveIncome();
            CentreOnHome();
            flow.Show();
            flow.SetupVisible = false;
            paused = false;
            notice = "";
            return true;
        }
    }
}
