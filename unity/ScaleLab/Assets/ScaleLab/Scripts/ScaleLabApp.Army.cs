using System.Text;
using AshAndIron.Scale.Render;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.ScaleLab
{
    /// <summary>Army integration: VAT bake, instanced renderer, self-test, the integer sim (ScaleWorld) with the scale-ford script, and interpolation
    /// into the display buffer that rendering, overlays and picking all read (ai-150 2.9).</summary>
    public sealed partial class ScaleLabApp
    {
        public const int UnitCapacity = 1250;   // 1,000 plus a 25 % reserve
        ScaleVat[] vats;
        ScaleArmyRenderer army;
        public ScaleWorld World { get; private set; }
        public ScaleDisplayUnits Display { get; private set; }
        ScaleArmyRenderer.SelfTestResult selfTest;
        bool selfTestDone;
        readonly float[] headingBySid = new float[ScaleWorld.StableCapacity];
        float lastRenderTime;

        void InitArmy()
        {
            vats = new[] { ScalePlaceholderSoldier.Bake(0), ScalePlaceholderSoldier.Bake(1) };
            army = new ScaleArmyRenderer(vats, Shader.Find("AshAndIron/Scale/VatUnit"), UnitCapacity, Map.Width, Map.Height);
            Display = new ScaleDisplayUnits(UnitCapacity);
            World = new ScaleWorld(Map, UnitCapacity);
            World.Init(Size, Seed);
            SeedHeadings();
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
            World.Init(Size, Seed);
            World.Sustain = Sustain = true;
            SeedHeadings();
        }

        void SeedHeadings()
        {
            for (var i = 0; i < World.Count; i++) headingBySid[World.StableId[i]] = Mathf.Atan2(World.HeadX[i], -World.HeadY[i]);
        }

        void StepSim()
        {
            if (Scripted) ScaleScenario.Apply(World, World.Tick);
            World.Step();
            CollectFx();
            var t = World.Tick * (float)TickStep;
            for (var d = 0; d < World.DeathCount; d++)
            {
                var w = ScaleCoords.MilliToWorld(World.DeathX[d], World.DeathY[d]);
                army.AddCorpse(w.x, w.z, Mathf.Atan2(World.DeathHX[d], -World.DeathHY[d]), (byte)World.DeathKind[d], (byte)World.DeathTeam[d], t);
            }
            if (World.Tick % 100 == 0 && HashCount < Hashes.Length)
            {
                HashTicks[HashCount] = World.Tick; Hashes[HashCount] = World.LastHash; HashCount++;
                HashText = "hash " + World.LastHash.ToString("x8") + "@" + World.Tick;
            }
            Alive = World.Count; Engaged = World.Engaged;
        }

        void RenderFrame(float alpha)
        {
            RunSelfTestOnce();
            var time = (float)((Tick + alpha) * TickStep);
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            army.ExpireCorpses(time);
            ScaleMarkers.Interp.Begin();
            var w = World; var d = Display;
            var n = Mathf.Min(w.Count, d.Capacity);
            var a = FreezeSim || !Running ? 1f : alpha;
            var turn = 14f * dt;
            for (var i = 0; i < n; i++)
            {
                // Positions lerp prev -> curr; heading turns along the shortest arc (keyed by stable ID so swap-removes do not mix units).
                var px = w.PrevX[i] + (w.PosX[i] - w.PrevX[i]) * a;
                var py = w.PrevY[i] + (w.PosY[i] - w.PrevY[i]) * a;
                d.X[i] = px * 0.001f; d.Z[i] = Map.Height - py * 0.001f;
                var sid = w.StableId[i];
                var target = Mathf.Atan2(w.HeadX[i], -w.HeadY[i]);
                var cur = headingBySid[sid];
                var delta = Mathf.Repeat(target - cur + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
                cur += Mathf.Clamp(delta, -turn, turn);
                headingBySid[sid] = cur;
                d.Heading[i] = cur;
                d.Kind[i] = (byte)w.Kind[i]; d.Team[i] = (byte)w.Team[i];
                d.Clip[i] = (byte)w.Clip[i]; d.ClipStart[i] = w.ClipStart[i] * (float)TickStep;
                d.HpFrac[i] = w.Hp[i] / (float)ScaleWorld.Stats[w.Kind[i]].Hp; d.StableId[i] = sid;
            }
            d.Count = n;
            ScaleMarkers.Interp.End();
            army.Render(d, Cam, time, HideArmy);
            RenderOverlays(time);
            Instances = army.Instances; Draws = army.Draws + 1 + OverlayDraws; Visible = army.Visible;
            Alive = w.Count;
            lastRenderTime = time;
        }

        /// <summary>Milestone-specific export sections. Writes a trailing comma.</summary>
        public void AppendExtraExport(StringBuilder sb)
        {
            var w = World;
            AppendLooksExport(sb);
            sb.Append("\"instances\":").Append(Instances).Append(",\"draws\":").Append(Draws).Append(',');
            sb.Append("\"selfTest\":{\"B\":").Append(selfTest.B).Append(",\"vtf\":").Append(selfTest.Vtf ? 1 : 0)
              .Append(",\"instanceIdReliable\":").Append(selfTest.InstanceIdReliable ? 1 : 0).Append(",\"ladder\":\"").Append(selfTest.Detail).Append("\"},");
            sb.Append("\"vat\":{\"format\":").Append(ScaleVat.FormatVersion).Append(",\"sampleRate\":").Append((int)ScaleVat.SampleRate)
              .Append(",\"meleeVerts\":").Append(vats[0].VertexCount).Append(",\"meleeTris\":").Append(vats[0].Triangles)
              .Append(",\"rangedVerts\":").Append(vats[1].VertexCount).Append(",\"rangedTris\":").Append(vats[1].Triangles)
              .Append(",\"frames\":").Append(vats[0].FrameCount).Append("},");
            sb.Append("\"sim\":{\"largeBattle\":").Append(w.LargeBattle ? 1 : 0).Append(",\"scanInterval\":").Append(w.ScanInterval)
              .Append(",\"battalions\":").Append(w.BatCount).Append(",\"strikes\":").Append(w.Strikes).Append(",\"deaths\":").Append(w.Deaths)
              .Append(",\"respawns\":").Append(w.Respawns).Append(",\"hashMaxBucket\":").Append(w.Hash.MaxBucket).Append(",\"hashCapHits\":").Append(w.Hash.CapHits)
              .Append(",\"ffBuilds\":").Append(w.Fields.Builds).Append(",\"ffInvalidations\":").Append(w.Fields.Invalidations).Append(",\"ffQueueLong\":").Append(w.Fields.QueueLong)
              .Append(",\"ffEvictions\":").Append(w.Fields.Evictions).Append(",\"mapRevision\":").Append(Map.Revision).Append("},");
            sb.Append("\"events\":[");
            var log = w.Log; var shown = 0;
            for (var i = 0; i < log.Count && shown < 120; i++)
            {
                if (log.Code[i] == ScaleEventLog.FfBuild || log.Code[i] == ScaleEventLog.Order) continue;
                if (shown++ > 0) sb.Append(',');
                sb.Append("\"").Append(log.Tick[i]).Append(' ').Append(ScaleEventLog.Name(log.Code[i])).Append(" a=").Append(log.A[i]).Append(" b=").Append(log.B[i]).Append('"');
            }
            sb.Append("],\"eventCounts\":{");
            for (var c = 1; c <= 9; c++) { if (c > 1) sb.Append(','); sb.Append('"').Append(ScaleEventLog.Name(c)).Append("\":").Append(log.CodeCounts[c]); }
            sb.Append("},");
        }

        void DisposeArmy()
        {
            army?.Dispose();
            World?.Dispose();
        }
    }
}
