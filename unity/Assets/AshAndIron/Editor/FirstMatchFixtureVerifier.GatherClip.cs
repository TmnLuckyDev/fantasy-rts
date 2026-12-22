using UnityEngine;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

public static partial class FirstMatchFixtureVerifier
{
    // AI-325: the gather clip follows the resource (wood axe, gold and stone pickaxe, `gather` alias without a site) and both worker atlases carry the three clips.
    private static void VerifyGatherClips()
    {
        Equal("gather_wood", FirstMatchAtlasArt.GatherClipName(1, true), "gather_clip: wood swings the axe");
        Equal("gather_mine", FirstMatchAtlasArt.GatherClipName(0, true), "gather_clip: gold swings the pickaxe");
        Equal("gather_mine", FirstMatchAtlasArt.GatherClipName(2, true), "gather_clip: stone swings the pickaxe");
        Equal("gather", FirstMatchAtlasArt.GatherClipName(1, false), "gather_clip: no known site plays the alias");
        Equal("build", FirstMatchAtlasArt.WorkClipName("Build"), "build_clip: a constructing worker hammers");
        Equal("repair", FirstMatchAtlasArt.WorkClipName("Repair"), "build_clip: a repairing worker plays repair");
        foreach (var f in new[] { "Human/Resources/peasant_atlas.json", "Orc/Resources/orc_peon_atlas.json", "Dwarf/Resources/dw_delver_atlas.json", "Elf/Resources/el_tender_atlas.json", "Undead/Resources/un_thrall_atlas.json" })
        {
            var b = File.ReadAllText("Assets/AshAndIron/Art/Wave2/" + f);
            foreach (var n in new[] { "build", "repair" }) True(b.Contains("\"name\": \"" + n + "\""), "build_clip: " + f + " has " + n);
        }
        foreach (var f in new[] { "Human/Resources/peasant_atlas.json", "Orc/Resources/orc_peon_atlas.json", "Dwarf/Resources/dw_delver_atlas.json", "Elf/Resources/el_tender_atlas.json" })
        {
            var t = File.ReadAllText("Assets/AshAndIron/Art/Wave2/" + f);
            foreach (var n in new[] { "gather_wood", "gather_mine", "gather" }) True(t.Contains("\"name\": \"" + n + "\""), "gather_clip: " + f + " has " + n);
        }
    }

    // AI-376: FAR shows at least 1.8x the NORMAL area on portrait phones, and the floating minimap holds 96 screen px of map without touching the top bar, toast, alert button, awareness row or command card.
    private static void VerifyZoomFar()
    {
        foreach (var (w, h) in new[] { (360f, 740f), (390f, 844f), (412f, 915f) })
        {
            float close = Mathf.Max(12.8f, 7f / (w / h)), normal = FirstMatchRuntime.ZoomNormal(close), far = FirstMatchRuntime.ZoomFar(close);
            True(FirstMatchRuntime.AreaRatio(far, normal) >= 1.8f, "zoom_far: FAR shows at least 1.8x the NORMAL area at " + w + "x" + h);
            True(close < normal && normal < far, "zoom_far: CLOSE < NORMAL < FAR at " + w + "x" + h);
            var l = FirstMatchHud.Compute(w, h, new Rect(0, 0, w, h));
            True(l.MiniBig.width > 0, "zoom_far: the big minimap fits at " + w + "x" + h);
            True((l.MiniBig.width - 2 * FirstMatchHud.MiniBigBorder) * l.Scale >= 96f - .01f, "zoom_far: minimap map is at least 96 px at " + w + "x" + h);
            True(l.MiniBig.y >= l.Top.yMax && l.MiniBig.yMax < l.AlertBtn.y && l.MiniBig.yMax < l.Toast.y && l.MiniBig.yMax < l.Bottom.y, "zoom_far: minimap clear of top bar, alert, toast, awareness row and command card at " + w + "x" + h);
            True(l.MiniBig.xMax <= w / l.Scale - l.InsetR && l.MiniBig.x >= 0, "zoom_far: minimap inside the width at " + w + "x" + h);
        }
        True(FirstMatchRuntime.MiniLandmarkShown(ResourceKind.Gold) && FirstMatchRuntime.MiniLandmarkShown(ResourceKind.Stone) && !FirstMatchRuntime.MiniLandmarkShown(ResourceKind.Wood), "zoom_far: overview marks mines and quarries, not trees");
    }

    // AI-327: a Quantum gatherer's view unit carries its resource and deposit cell through the shell, so wood plays gather_wood, gold gather_mine, and the facing cell decodes.
    private static void VerifyQuantumGatherView()
    {
        var wood = FirstMatchViewBridge.Shell(new ViewUnit { Id = 7, Order = "Gather", Resource = 1, Site = FirstMatchDeposits.Key(30, 12) + 1, X = 29, Y = 12 });
        var gold = FirstMatchViewBridge.Shell(new ViewUnit { Id = 8, Order = "Gather", Resource = 0, Site = FirstMatchDeposits.Key(5, 6) + 1, X = 5, Y = 8 });
        var none = FirstMatchViewBridge.Shell(new ViewUnit { Id = 9, Order = "Gather", Resource = 1 });
        Equal("gather_wood", FirstMatchAtlasArt.GatherClipName(wood.resource, wood.harvestSite > 0), "quantum_gather_view: wood gatherer swings the axe");
        Equal("gather_mine", FirstMatchAtlasArt.GatherClipName(gold.resource, gold.harvestSite > 0), "quantum_gather_view: gold gatherer swings the pickaxe");
        Equal("gather", FirstMatchAtlasArt.GatherClipName(none.resource, none.harvestSite > 0), "quantum_gather_view: no site keeps the alias");
        FirstMatchDeposits.Decode(wood.harvestSite, out var wx, out var wy);
        True(wx == 30 && wy == 12, "quantum_gather_view: site decodes to the tree cell");
    }
}
