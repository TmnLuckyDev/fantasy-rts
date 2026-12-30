using UnityEngine;

namespace AshAndIron.Game
{
    // AI-521: an abandoned house for a campaign map, made of the Human Farm's damage pictures. Its painted parts wear weathered wood instead of a
    // seat's colour, so nobody takes it for a building of a side.
    public static partial class FirstMatchAtlasArt
    {
        static Material sceneryMaterial;

        public static bool SceneryHouse(string art, out Sprite sprite, out Material material, out float scale, out Sprite shadow)
        {
            sprite = null; material = null; scale = 1f; shadow = null;
            var a = Enabled ? GetBuilding("Farm", "human") : null;
            if (a == null) return false;
            var clip = Clip(a, art == "house_burnt" ? "d2" : art == "house_ruin" ? "rubble" : "d1");
            if (clip < 0) clip = Clip(a, "idle");
            sprite = BuildingSprite(a, clip, false);
            if (sceneryMaterial == null || sceneryMaterial.GetTexture("_MainTex") != a.colour)
            {
                sceneryMaterial = new Material(a.mats[0]) { name = "TeamSprite scenery house" };
                sceneryMaterial.SetColor("_Shadow", C("3A2E24")); sceneryMaterial.SetColor("_Base", C("6B5944")); sceneryMaterial.SetColor("_Light", C("A08C6C"));
                sceneryMaterial.SetFloat("_StencilRef", 1f);
            }
            material = sceneryMaterial;
            scale = BuildingSc("Farm", "human");
            shadow = ShadowOf(a);
            return true;
        }
    }
}
