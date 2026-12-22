using System.IO;
using AshAndIron.Game;

public static partial class FirstMatchFixtureVerifier
{
    // AI-325: the gather clip follows the resource (wood axe, gold and stone pickaxe, `gather` alias without a site) and both worker atlases carry the three clips.
    private static void VerifyGatherClips()
    {
        Equal("gather_wood", FirstMatchAtlasArt.GatherClipName(1, true), "gather_clip: wood swings the axe");
        Equal("gather_mine", FirstMatchAtlasArt.GatherClipName(0, true), "gather_clip: gold swings the pickaxe");
        Equal("gather_mine", FirstMatchAtlasArt.GatherClipName(2, true), "gather_clip: stone swings the pickaxe");
        Equal("gather", FirstMatchAtlasArt.GatherClipName(1, false), "gather_clip: no known site plays the alias");
        foreach (var f in new[] { "Human/Resources/peasant_atlas.json", "Orc/Resources/orc_peon_atlas.json" })
        {
            var t = File.ReadAllText("Assets/AshAndIron/Art/Wave2/" + f);
            foreach (var n in new[] { "gather_wood", "gather_mine", "gather" }) True(t.Contains("\"name\": \"" + n + "\""), "gather_clip: " + f + " has " + n);
        }
    }
}
