"""Extract named presentation sections without copying their implementations."""
import pathlib
import sys

runtime = pathlib.Path(__file__).resolve().parents[2] / "Assets/AshAndIron/Runtime"


def section(filename, start, end):
    source = (runtime / (filename + ".cs")).read_text(encoding="utf-8-sig")
    return source[source.index(start):source.index(end, source.index(start))]


parts = [
    section("FirstMatchSheet", "    public enum SheetKind", "    // AI-130j: the Town")
    + "public static class FirstMatchSheet {"
    + section("FirstMatchSheet", "        public const int ResearchRows", "        public static readonly Role")
    + "public static int Tiles = BuildTiles;"
    + section("FirstMatchSheet", "        public static int BuildCols", "        public static string TileShort")
    + section("FirstMatchSheet", "        public static SheetLayout Compute", "\n    }\n") + "}",
    "public static class FirstMatchRecruit {"
    + section("FirstMatchRuntime.Recruit", "        public static SheetLayout Layout", "        public static int Lines") + "}",
    section("FirstMatchOnlineMenu", "    public struct OnlineMenuLayout", "        // AI-470: connection trouble.")
    + section("FirstMatchOnlineMenu", "        public static OnlineMenuLayout Compute", "        // Minutes and seconds")
    + "}",
    section("FirstMatchTalkScenes", "    public struct DialogueLayout", "    // AI-537: which line"),
    section("FirstMatchPick", "    public enum PickKind", "    public static class FirstMatchPick")
    + "public static class FirstMatchPick {"
    + section("FirstMatchPick", "        // A title row", "\n    }\n") + "}",
    "public static class FirstMatchMedals { public static string[] Play = new string[8];"
    + section("FirstMatchMedals", "        public struct ListLayout", "\n    }\n") + "}",
    "public static class FirstMatchEconomyInfo {"
    + section("FirstMatchEconomyInfo", "        public static Rect ResourceTarget", "        public static Rect Panel") + "}",
    section("FirstMatchFlow.Campaign", "    public struct CampaignListLayout", "    public enum CampaignPageKind"),
    section("FirstMatchOnlineScreen", "    public enum OnlineStep", '        // "K 7') + "    }",
    section("FirstMatchSettingsScreen", "    public struct SettingsLayout", "    // AI-106 (")
    + section("FirstMatchSettingsScreen", "    // AI-106: pure layout", "\n    }\n}") + "\n    }",
    "public static class FirstMatchKitScreen {"
    + section("FirstMatchFlow.Kit", "        public struct KitLayout", "\n    }\n") + "}",
    section("FirstMatchResultScreen", "    public struct ResultLayout", "    public static class FirstMatchResultScreen")
    + "public static class FirstMatchResultScreen {"
    + section("FirstMatchResultScreen", "        public static bool OffersRematch", "        // AI-472: the one line") + "}",
    "public static class FirstMatchSkills {"
    + section("FirstMatchSkills", "        public const float DeselectWidth", "        static long Px2") + "}",
]
pathlib.Path(sys.argv[1]).write_text(
    "using System; using UnityEngine; using AshAndIron.Game.View; using AshAndIron.Game.Rules; namespace AshAndIron.Game {\n"
    + "\n".join(parts) + "\n}\n", encoding="utf-8")




