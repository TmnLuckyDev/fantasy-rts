using AshAndIron.Scale.Render;
using AshAndIron.Scale.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AshAndIron.ScaleLab
{
    /// <summary>S5 cheap good looks (ai-150 2.12): painted splat terrain, VAT rim term, team mask colours, instanced blob shadows, HP bars and banners,
    /// hit flashes with caps, and one colour-grading LUT in a URP volume. Toggle with the HUD "looks" button or ?looks=0 for A/B cost.</summary>
    public sealed partial class ScaleLabApp
    {
        public bool Looks = true;
        ScaleOverlayRenderer overlay;
        Volume volume;
        Texture2D detailTex, lutTex;
        public float UnitPx;
        public int OverlayDraws;
        static readonly Color NorthTeam = new(0.96f, 0.80f, 0.42f);   // light ochre: high value
        static readonly Color SouthTeam = new(0.22f, 0.30f, 0.62f);   // deep slate blue: low value (grayscale-readable ownership)
        static readonly Vector3 LightTowards = new(-0.45f, 0.85f, 0.35f);

        void InitLooks()
        {
            overlay = new ScaleOverlayRenderer(Shader.Find("AshAndIron/Scale/Overlay"), 3000);
            overlay.SetTeamColours(NorthTeam, SouthTeam);
            army.SetTeamColours(NorthTeam, SouthTeam);
            detailTex = ScaleLooks.BuildDetail();
            lutTex = ScaleLooks.BuildLut();
            terrainMaterial.SetTexture("_Detail", detailTex);
            var l = LightTowards.normalized;
            terrainMaterial.SetVector("_LightDir", new Vector4(l.x, l.y, l.z, 0.45f));
            var go = new GameObject("GradeVolume");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var lut = profile.Add<ColorLookup>(true);
            lut.texture.Override(lutTex);
            lut.contribution.Override(1f);
            volume.sharedProfile = profile;
            ApplyLooks(Looks);
        }

        public void ApplyLooks(bool on)
        {
            Looks = on;
            if (on) terrainMaterial.EnableKeyword("SCALE_LOOKS"); else terrainMaterial.DisableKeyword("SCALE_LOOKS");
            army.SetLooks(on, new Color(1f, 0.93f, 0.78f), 0.45f);
            var data = Cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = on;
            if (volume != null) volume.enabled = on;
        }

        /// <summary>Visual-only FX from this tick's strikes (never part of the hash).</summary>
        void CollectFx()
        {
            var w = World; var t = w.Tick * (float)TickStep;
            for (var s = 0; s < w.StrikeCount; s++)
            {
                var ti = w.StrikeTarget[s];
                if (ti < 0 || ti >= w.Count) continue;
                var p = ScaleCoords.MilliToWorld(w.PosX[ti], w.PosY[ti]);
                overlay.AddFlash(p.x, p.z, (byte)w.Team[w.StrikeAttacker[s]], t);
            }
        }

        void RenderOverlays(float time)
        {
            // Projected unit height in CSS pixels at the focus (Unity Web reports dpi = 96 * devicePixelRatio).
            var dpr = Application.isEditor ? 1f : Mathf.Max(1f, Screen.dpi / 96f);
            var unitWorld = 0.75f * 1.25f;
            UnitPx = unitWorld / (2f * CamDistance * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * Screen.height / dpr;
            overlay.Render(Display, World, Cam, time, Looks, UnitPx, Mathf.Max(64, BatchSize), HideArmy);
            OverlayDraws = overlay.Draws;
        }

        void AppendLooksExport(System.Text.StringBuilder sb)
        {
            sb.Append("\"looks\":{\"on\":").Append(Looks ? 1 : 0).Append(",\"overlayDraws\":").Append(OverlayDraws).Append(",\"overlayInstances\":").Append(overlay.Instances)
              .Append(",\"flashDrops\":").Append(overlay.FlashDrops).Append(",\"flashesShownLast\":").Append(overlay.FlashesShown)
              .Append(",\"hpBarsShown\":").Append(overlay.ShowHpBars ? 1 : 0).Append(",\"unitPx\":").Append(UnitPx.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append("},");
        }

        void DisposeLooks()
        {
            overlay?.Dispose();
            if (detailTex != null) Destroy(detailTex);
            if (lutTex != null) Destroy(lutTex);
        }
    }
}
