using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Scale.Render
{
    /// <summary>Placeholder procedural soldiers (original, rigid boxes) for the S2 render path. AI-152 replaces them with authored meshes in the same VAT format.
    /// Kind 0 = melee (sword and shield), kind 1 = ranged (bow and quiver). About 0.75 cells tall, pivot at the feet, facing +Z.</summary>
    public static class ScalePlaceholderSoldier
    {
        public static readonly (int frames, bool loop, int hit)[] Clips = { (20, true, 0), (12, true, 0), (12, false, 6), (16, false, 15) };

        const int Root = 0, Body = 1, Head = 2, LegL = 3, LegR = 4, ArmL = 5, ArmR = 6, Weapon = 7, Extra = 8;

        static readonly Color Tunic = new(0.92f, 0.92f, 0.90f, 1f);    // a = team mask
        static readonly Color Skin = new(0.86f, 0.66f, 0.50f, 0f);
        static readonly Color Steel = new(0.62f, 0.64f, 0.68f, 0f);
        static readonly Color Leather = new(0.38f, 0.26f, 0.15f, 0f);
        static readonly Color Cloth = new(0.24f, 0.21f, 0.19f, 0f);
        static readonly Color Wood = new(0.52f, 0.36f, 0.20f, 0f);
        static readonly Color Crest = new(0.95f, 0.95f, 0.95f, 1f);

        public static ScaleVat Bake(int kind)
        {
            var parts = new List<RigPart>
            {
                new() { Name = "root", Pivot = Vector3.zero },
                new() { Name = "body", Pivot = new Vector3(0, 0.38f, 0), Parent = Root },
                new() { Name = "head", Pivot = new Vector3(0, 0.64f, 0), Parent = Body },
                new() { Name = "legL", Pivot = new Vector3(-0.065f, 0.38f, 0), Parent = Root },
                new() { Name = "legR", Pivot = new Vector3(0.065f, 0.38f, 0), Parent = Root },
                new() { Name = "armL", Pivot = new Vector3(-0.165f, 0.60f, 0), Parent = Body },
                new() { Name = "armR", Pivot = new Vector3(0.165f, 0.60f, 0), Parent = Body },
                new() { Name = "weapon", Pivot = kind == 0 ? new Vector3(0.165f, 0.36f, 0.03f) : new Vector3(-0.165f, 0.36f, 0.05f), Parent = kind == 0 ? ArmR : ArmL },
                new() { Name = "extra", Pivot = kind == 0 ? new Vector3(-0.2f, 0.44f, 0.04f) : new Vector3(0.04f, 0.52f, -0.09f), Parent = kind == 0 ? ArmL : Body },
            };
            parts[Body].Box(new Vector3(0, 0.12f, 0), new Vector3(0.25f, 0.25f, 0.15f), Tunic, 1.08f)
                       .Box(new Vector3(0, 0.0f, 0), new Vector3(0.26f, 0.05f, 0.16f), Leather);
            parts[Head].Box(new Vector3(0, 0.06f, 0.005f), new Vector3(0.12f, 0.12f, 0.12f), Skin)
                       .Box(new Vector3(0, 0.12f, 0), new Vector3(0.15f, 0.06f, 0.15f), Steel, 0.8f)
                       .Box(new Vector3(0, 0.17f, -0.01f), new Vector3(0.03f, 0.05f, 0.13f), Crest);
            foreach (var leg in new[] { LegL, LegR })
                parts[leg].Box(new Vector3(0, -0.17f, 0), new Vector3(0.085f, 0.34f, 0.095f), Cloth)
                          .Box(new Vector3(0, -0.35f, 0.02f), new Vector3(0.09f, 0.05f, 0.13f), Leather);
            foreach (var arm in new[] { ArmL, ArmR })
                parts[arm].Box(new Vector3(0, -0.11f, 0), new Vector3(0.07f, 0.22f, 0.075f), Tunic)
                          .Box(new Vector3(0, -0.24f, 0), new Vector3(0.06f, 0.05f, 0.06f), Skin);
            if (kind == 0)
            {
                parts[Weapon].Box(new Vector3(0, 0, 0.21f), new Vector3(0.025f, 0.03f, 0.38f), Steel)
                             .Box(new Vector3(0, 0, 0.03f), new Vector3(0.1f, 0.025f, 0.025f), Leather);
                parts[Extra].Box(new Vector3(-0.02f, 0, 0.02f), new Vector3(0.035f, 0.24f, 0.2f), Tunic)
                            .Box(new Vector3(-0.045f, 0, 0.02f), new Vector3(0.012f, 0.07f, 0.07f), Steel);
            }
            else
            {
                parts[Weapon].Box(new Vector3(0, 0.0f, 0.02f), new Vector3(0.022f, 0.5f, 0.025f), Wood, 0.6f);
                parts[Extra].Box(new Vector3(0, 0, 0), new Vector3(0.06f, 0.22f, 0.06f), Leather)
                            .Box(new Vector3(0, 0.13f, 0), new Vector3(0.05f, 0.05f, 0.05f), Crest);
            }

            return ScaleVatBaker.Bake(kind == 0 ? "PlaceholderMelee" : "PlaceholderRanged", parts, Clips, (clip, f, n, rot, off) => Pose(kind, clip, f, n, rot, off));
        }

        static Quaternion X(float deg) => Quaternion.Euler(deg, 0, 0);

        static void Pose(int kind, int clip, int f, int n, Quaternion[] rot, Vector3[] off)
        {
            var t = f / (float)n;
            var s = Mathf.Sin(t * Mathf.PI * 2f);
            var restL = kind == 1 ? -70f : -15f;   // ranged holds the bow forward
            switch (clip)
            {
                case ScaleVat.ClipIdle:
                    off[Body] = new Vector3(0, 0.008f * s, 0);
                    rot[ArmL] = X(restL + 3f * s); rot[ArmR] = X(-8f - 3f * s);
                    break;
                case ScaleVat.ClipRun:
                    rot[LegL] = X(38f * s); rot[LegR] = X(-38f * s);
                    rot[ArmL] = kind == 1 ? X(-55f) : X(-15f - 30f * s); rot[ArmR] = X(-15f + 30f * s);
                    rot[Body] = X(9f);
                    off[Body] = new Vector3(0, 0.025f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)), 0);
                    break;
                case ScaleVat.ClipAttack:
                    if (kind == 0)
                    {
                        // Raise overhead, strike on frame 6 (hit), recover.
                        var a = f < 6 ? Mathf.Lerp(-20f, -165f, f / 5f) : f == 6 ? -45f : Mathf.Lerp(-45f, -20f, (f - 6) / 5f);
                        rot[ArmR] = X(a);
                        rot[Body] = Quaternion.Euler(f == 6 ? 12f : 0f, f < 6 ? -14f : 10f, 0);
                        rot[ArmL] = X(-35f);
                    }
                    else
                    {
                        // Draw the string back, release on frame 6.
                        rot[ArmL] = X(-88f);
                        var draw = f < 6 ? f / 5f : Mathf.Max(0f, 1f - (f - 6) / 3f);
                        rot[ArmR] = Quaternion.Euler(-88f, -60f * draw, 0);
                        rot[Body] = Quaternion.Euler(0, 25f, 0);
                    }
                    break;
                case ScaleVat.ClipDeath:
                    var k = Mathf.Clamp01(f / 9f);
                    k = k * k * (3f - 2f * k);
                    rot[Root] = X(-86f * k);
                    off[Root] = new Vector3(0, 0.02f * Mathf.Sin(k * Mathf.PI), -0.08f * k);
                    rot[ArmL] = X(-15f - 70f * k); rot[ArmR] = X(-15f - 90f * k);
                    rot[LegL] = X(10f * k); rot[LegR] = X(-6f * k);
                    break;
            }
        }
    }
}
