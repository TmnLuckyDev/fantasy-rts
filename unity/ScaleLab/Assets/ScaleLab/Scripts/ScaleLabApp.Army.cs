using System.Text;
using AshAndIron.Scale.Render;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.ScaleLab
{
    /// <summary>Army integration: VAT bake, instanced renderer, instance ladder self-test and (S2) the render-only ladder layout.</summary>
    public sealed partial class ScaleLabApp
    {
        public const int UnitCapacity = 1250;   // 1,000 plus a 25 % reserve
        ScaleVat[] vats;
        ScaleArmyRenderer army;
        public ScaleDisplayUnits Display { get; private set; }
        ScaleArmyRenderer.SelfTestResult selfTest;
        bool selfTestDone;

        void InitArmy()
        {
            vats = new[] { ScalePlaceholderSoldier.Bake(0), ScalePlaceholderSoldier.Bake(1) };
            army = new ScaleArmyRenderer(vats, Shader.Find("AshAndIron/Scale/VatUnit"), UnitCapacity, Map.Width, Map.Height);
            Display = new ScaleDisplayUnits(UnitCapacity);
            Debug.Log($"AI151_VAT melee verts={vats[0].VertexCount} tris={vats[0].Triangles} frames={vats[0].FrameCount} ranged verts={vats[1].VertexCount} tris={vats[1].Triangles}");
        }

        void RunSelfTestOnce()
        {
            if (selfTestDone) return;
            selfTestDone = true;
            selfTest = army.RunSelfTest(Shader.Find("AshAndIron/Scale/SelfTest"));
            BatchSize = selfTest.B;
            Debug.Log($"AI151_SELFTEST B={selfTest.B} vtf={selfTest.Vtf} instanceIdReliable={selfTest.InstanceIdReliable} ladder={selfTest.Detail}");
            if (selfTest.B == 0) { army.BatchSize = 64; Status = "Self-test failed: instancing not verified (B=0), drawing in 64s"; }
        }

        void OnRunStarted()
        {
            army.ClearCorpses();
            LayoutRenderOnly();
        }

        void StepSim() { }

        /// <summary>S2 render-only ladder: N units in the two deployment zones, battalion blocks of 25 (16 at L64), 60 % melee in front, half idle and half run.</summary>
        void LayoutRenderOnly()
        {
            var d = Display;
            d.Count = 0;
            var perSide = Size / 2;
            var bat = Size == 64 ? 16 : 25;
            for (var team = 0; team < 2; team++)
            {
                var zone = team == 0 ? Map.NorthZone : Map.SouthZone;
                var bats = (perSide + bat - 1) / bat;
                var gc = Mathf.Min(5, bats); var gr = (bats + gc - 1) / gc;
                float bw = zone.Width / (float)gc, bd = zone.Height / (float)gr;
                var placed = 0;
                for (var b = 0; b < bats; b++)
                {
                    var n = Mathf.Min(bat, perSide - placed);
                    var cols = Mathf.CeilToInt(Mathf.Sqrt(n * bw / bd)); var rows = (n + cols - 1) / cols;
                    float x0 = zone.X0 + (b % gc) * bw, y0 = zone.Y0 + (b / gc) * bd;
                    var melee = Mathf.RoundToInt(n * 0.6f);
                    for (var k = 0; k < n; k++)
                    {
                        // North faces south: melee rows on the south edge of the block, and vice versa.
                        var row = k / cols; var col = k % cols;
                        var depthRow = team == 0 ? rows - 1 - row : row;
                        var i = d.Count++;
                        var jx = (ScaleTerrainMesh.Hash01(Seed + i, 7) - 0.5f) * 0.15f; var jy = (ScaleTerrainMesh.Hash01(i, Seed) - 0.5f) * 0.15f;
                        var w = ScaleCoords.CellToWorld(x0 + (col + 0.5f) * bw / cols + jx, y0 + (depthRow + 0.5f) * bd / rows + jy);
                        d.X[i] = w.x; d.Z[i] = w.z;
                        d.Heading[i] = team == 0 ? Mathf.PI : 0f;
                        d.Kind[i] = (byte)(k < melee ? 0 : 1);
                        d.Team[i] = (byte)team;
                        d.Clip[i] = (byte)((i & 1) == 0 ? ScaleVat.ClipIdle : ScaleVat.ClipRun);
                        d.ClipStart[i] = -ScaleTerrainMesh.Hash01(i, 3) * 2f;
                        d.HpFrac[i] = 1f; d.StableId[i] = i;
                    }
                    placed += n;
                }
            }
            Alive = d.Count;
        }

        void RenderFrame(float alpha)
        {
            RunSelfTestOnce();
            // Before the first run the army stands in its deployment (warms the shaders during W0 LOAD).
            if (!Running && !Done && Display.Count == 0) LayoutRenderOnly();
            var time = (float)((Tick + alpha) * TickStep);
            army.ExpireCorpses(time);
            ScaleMarkers.Interp.Begin();
            ScaleMarkers.Interp.End();
            army.Render(Display, Cam, time, HideArmy);
            Instances = army.Instances; Draws = army.Draws + 1; Visible = army.Visible;
        }

        /// <summary>Milestone-specific export sections. Writes a trailing comma.</summary>
        public void AppendExtraExport(StringBuilder sb)
        {
            sb.Append("\"instances\":").Append(Instances).Append(",\"draws\":").Append(Draws).Append(',');
            sb.Append("\"selfTest\":{\"B\":").Append(selfTest.B).Append(",\"vtf\":").Append(selfTest.Vtf ? 1 : 0)
              .Append(",\"instanceIdReliable\":").Append(selfTest.InstanceIdReliable ? 1 : 0).Append(",\"ladder\":\"").Append(selfTest.Detail).Append("\"},");
            sb.Append("\"vat\":{\"format\":").Append(ScaleVat.FormatVersion).Append(",\"sampleRate\":").Append((int)ScaleVat.SampleRate)
              .Append(",\"meleeVerts\":").Append(vats[0].VertexCount).Append(",\"meleeTris\":").Append(vats[0].Triangles)
              .Append(",\"rangedVerts\":").Append(vats[1].VertexCount).Append(",\"rangedTris\":").Append(vats[1].Triangles)
              .Append(",\"frames\":").Append(vats[0].FrameCount).Append("},");
        }

        void DisposeArmy() => army?.Dispose();
    }
}
