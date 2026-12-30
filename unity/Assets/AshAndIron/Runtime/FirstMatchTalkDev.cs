using AshAndIron.Game.Rules;
using UnityEngine;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game
{
    // AI-537: a developer test mission for talk scenes, named people, finds and difficulty; only in a development build and only
    // with ?mission537=1 (played: walk to the camp and beat it) or ?mission537=2 (the same talks on a clock, for pictures).
    // &difficulty=easy|hard changes how many stand in the camp. No menu leads here.
    public sealed class FirstMatchTalkDev : MonoBehaviour
    {
        public const string Played = "dev-537-talk", Timed = "dev-537-clock";
        string id, difficulty;
        int frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var url = Application.absoluteURL ?? "";
            if (!FirstMatchAtlasArt.DevBuild || !url.Contains("mission537=")) return;
            Install();
            var it = new GameObject("AI-537 test mission").AddComponent<FirstMatchTalkDev>();
            it.id = url.Contains("mission537=2") ? Timed : Played;
            it.difficulty = url.Contains("difficulty=easy") ? MatchSetup.Easy : url.Contains("difficulty=hard") ? MatchSetup.Hard : null;
        }

        // Also for the editor fixture. Other test missions installed before stay reachable.
        public static void Install()
        {
            var earlier = FirstMatchMissions.Extra;
            var played = Mission(Played, false); var timed = Mission(Timed, true);
            FirstMatchMissions.Extra = x => x == Played ? played : x == Timed ? timed : earlier?.Invoke(x);
        }

        void Update()
        {
            if (++frames < 5) return;
            var runtime = FindAnyObjectByType<FirstMatchRuntime>();
            if (runtime != null && runtime.ShowMission(FirstMatchSimulation.NewMission(id, difficulty: difficulty))) Destroy(gameObject);
        }

        static MissionDef Mission(string id, bool clock) => new MissionDef
        {
            id = id, map = FirstMatchMaps.Practice,
            place = new[]
            {
                Put(0, "Aldren the Warden", 8, 11), Put(0, "Footman", 7, 9, "hob").Named("Hob", health: 20), Put(0, "Footman", 7, 13),
                Put(0, "Peasant", 5, 11, "oda").Named("Oda", health: 50),
                Put(1, "Grunt", 25, 11, "camp"), Put(1, "Grunt", 26, 13, "camp").From(MatchSetup.Normal), Put(1, "Grunt", 26, 9, "camp").From(MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("bell", 11, 13, 3, 3).Shows("bell"), Area("chest", 11, 7, 3, 3).Shows("chest"), Area("shrine", 4, 14, 3, 3).Shows("shrine"),
                Area("cage", 4, 5, 3, 3).Shows("cage"), Area("camp", 21, 6, 9, 11), Area("road", 15, 8, 3, 7),
            },
            goals = new[] { Goal("Find the orcs' fire") },
            triggers = new[]
            {
                On(Time(0), Show(0), Reveal("bell"), Reveal("chest"), Reveal("shrine"), Reveal("cage"), Talk(
                    Tell("Oda", "Millbrook's bell never rang this morning.", "bell"),
                    Tell("Aldren", "Then somebody stopped it.", Hero),
                    Tell("Hob", "Orcs on the old stone, before breakfast, with their boots on.", "hob"),
                    Tell("Oda", "Go gently, Warden. I'll mind the cart.", "oda"))),
                On(clock ? Time(4 * Second) : Reach("road", Hero), Reveal("camp"), SetProp("chest", MissionPropState.Open), SetProp("shrine", MissionPropState.Lit),
                    Say("Hob", "Their supper's on. Smells better than ours."),
                    Spawn(0, "jory", 10, 8, MissionOrder.Hold, null, "Footman").Named("Jory"), Talk(
                    Tell("Jory", "I hid under the cart. Tactically.", "jory"),
                    Tell("Corven", "Spend my gold well. I shall be counting.", "camp"))),
                After(1, clock ? Time(5 * Second) : Dead("camp"), Done(0), Talk(
                    Tell("Aldren", "Look at this axe. Not one notch in it.", "camp"),
                    Tell("Nera", "New iron. Odd thing for a raider to carry."),
                    Tell("Aldren", "Then we follow them. Together.", Hero)), Win()),
            }
        };
    }
}
