using System;
using System.Diagnostics;
using AshAndIron.Scale.Render;
using AshAndIron.Scale.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace AshAndIron.ScaleLab
{
    /// <summary>AI-151 scale lab entry point. Owns the 20 Hz tick clock, the camera, the run lifecycle and the HUD.</summary>
    public sealed partial class ScaleLabApp : MonoBehaviour
    {
        public const string LabVersion = "ai151-s5";
        public const int TickHz = 20;
        public const double TickStep = 1.0 / TickHz;
        public static readonly int[] Sizes = { 64, 200, 500, 1000 };
        public static readonly (string name, int start, int end)[] Windows =
        {
            ("W1 HOLD", 0, 600), ("W2 MASS-MOVE", 600, 1400), ("W3 CLASH", 1400, 2600), ("W4 RETREAT", 2600, 3200), ("W5 PAN", 3200, 3600)
        };

        // Settings (HUD and URL: ?size= &seed= &ticks= &auto=1 &autosend=1 &rs= &layer= &cam=)
        public int Size = 1000, Seed = 150, RunTicks = 3600;
        public float RenderScale = 1f;
        public bool FreezeSim, HideArmy, FreeCamera, AutoSend;
        public float CamDistance = 60f;
        public string Layer = "auto";
        public bool Scripted = true;

        // Run state.
        public bool Running, Done;
        public int Tick;
        double accumulator;
        public int Alive, Visible, Engaged, Instances, Draws, BatchSize;
        public string Status = "Pick a size, then START";
        public double LoadMs;
        public string SourceSha = "unknown", BuiltAt = "";
        public int Runs;
        public double LastPrepMs;
        public float TicksPerSecond;
        public int GcPerSecond;
        public string HashText = "hash -";
        public string LayerLabel = "editor";
        public bool Sustain;
        public readonly int[] HashTicks = new int[64];
        public readonly uint[] Hashes = new uint[64];
        public int HashCount;

        public ScaleLabMetrics Metrics { get; } = new();
        public ScaleMap Map { get; private set; }
        public Camera Cam { get; private set; }
        ScaleLabHud hud;
        bool firstFrame = true;
        double nextStatusPoll;
        Material terrainMaterial;
        Mesh terrainMesh;

        void Awake()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = true;
            ReadBuildInfo();
            ReadUrl();
            Map = ScaleMap.Parse(Resources.Load<TextAsset>("scale-ford.map").text);
            ScaleCoords.MapHeight = Map.Height;
            terrainMesh = ScaleTerrainMesh.Build(Map);
            terrainMaterial = new Material(Shader.Find("AshAndIron/Scale/Terrain"));
            var terrain = new GameObject("Terrain");
            terrain.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            var mr = terrain.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMaterial; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            Cam = Camera.main;
            if (Cam == null) { Cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); }
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.05f, 0.10f, 0.11f);
            Cam.nearClipPlane = 1f; Cam.farClipPlane = 400f;
            var data = Cam.GetUniversalAdditionalCameraData();
            data.renderShadows = false; data.requiresDepthTexture = false; data.requiresColorTexture = false;
            ApplyRenderScale(RenderScale);
            hud = new ScaleLabHud(this);
            LayerLabel = ResolveLayer();
            InitArmy();
            InitLooks();
            Debug.Log($"AI151_SCALELAB_BOOT version={LabVersion} sha={SourceSha} map={Map.Id} checksum={Map.Checksum:x8}");
        }

        void ReadBuildInfo()
        {
            var info = Resources.Load<TextAsset>("scalelab-build");
            if (info == null) return;
            foreach (var line in info.text.Split('\n'))
            {
                var kv = line.Trim().Split('=');
                if (kv.Length != 2) continue;
                if (kv[0] == "sha") SourceSha = kv[1];
                if (kv[0] == "built") BuiltAt = kv[1];
            }
        }

        bool autoStart;
        double autoStartAt;
        void ReadUrl()
        {
            var url = Application.absoluteURL ?? "";
            var q = url.IndexOf('?');
            if (q < 0) return;
            foreach (var pair in url.Substring(q + 1).Split('&'))
            {
                var kv = pair.Split('=');
                if (kv.Length != 2) continue;
                var v = Uri.UnescapeDataString(kv[1]);
                switch (kv[0])
                {
                    case "size": if (int.TryParse(v, out var s) && Array.IndexOf(Sizes, s) >= 0) Size = s; break;
                    case "seed": if (int.TryParse(v, out var sd)) Seed = sd; break;
                    case "ticks": if (int.TryParse(v, out var t) && t >= 100) RunTicks = Math.Min(t, 3600); break;
                    case "auto": autoStart = v == "1"; break;
                    case "autosend": AutoSend = v == "1"; break;
                    case "rs": if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rs)) RenderScale = Mathf.Clamp(rs, 0.25f, 1f); break;
                    case "layer": Layer = v; break;
                    case "cam": FreeCamera = v == "free"; break;
                    case "looks": Looks = v != "0"; break;
                }
            }
        }

        /// <summary>Evidence layer (ai-150 2.15). ?layer= wins; otherwise a mobile UA means phone-browser. Never upgraded later.</summary>
        string ResolveLayer()
        {
            if (Layer != "auto") return Layer;
            if (Application.isEditor) return "editor";
            var info = ScaleLabWeb.Info();
            return info.Contains("Android") || info.Contains("iPhone") || info.Contains("iPad") || info.Contains("Mobile") ? "phone-browser" : "desktop-browser";
        }

        public void ApplyRenderScale(float scale)
        {
            RenderScale = scale;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = scale;
        }

        public void StartRun()
        {
            Tick = 0; accumulator = 0; Done = false; Running = true; Runs++; HashCount = 0;
            Metrics.BeginRun(Time.realtimeSinceStartupAsDouble);
            OnRunStarted();
            hud.Compact();
            Status = $"Running L{Size} seed {Seed}";
            Debug.Log($"AI151_RUN_START size={Size} seed={Seed} ticks={RunTicks}");
        }

        void EndRun()
        {
            Running = false; Done = true; Metrics.Recording = false;
            Status = "DONE: press SEND (or COPY / SHOW / SAVE)";
            Debug.Log($"AI151_RUN_END size={Size} seed={Seed} tick={Tick} frames={Metrics.RunFrames}");
            if (AutoSend) ScaleLabWeb.Send(ScaleLabExport.Build(this));
        }


        void Update()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            Metrics.FrameStart(now, Tick);
            if (firstFrame)
            {
                firstFrame = false;
                LoadMs = ScaleLabWeb.NowMs();
                autoStartAt = now + 2.0; // W0 LOAD: let shader warm-up and the self-test finish before the measured run
            }
            if (autoStart && !Running && !Done && autoStartAt > 0 && now >= autoStartAt) { autoStartAt = 0; StartRun(); }
            if (now >= nextStatusPoll)
            {
                nextStatusPoll = now + 0.25;
                var s = ScaleLabWeb.TakeStatus();
                if (!string.IsNullOrEmpty(s)) Status = s;
            }

            if (Running)
            {
                if (!FreezeSim)
                {
                    accumulator += Math.Min(Time.unscaledDeltaTime, 0.2);
                    while (accumulator >= TickStep && Tick < RunTicks)
                    {
                        var t0 = Stopwatch.GetTimestamp();
                        ScaleMarkers.Tick.Begin();
                        StepSim();
                        ScaleMarkers.Tick.End();
                        Tick++;
                        Metrics.AddTickCost(Stopwatch.GetTimestamp() - t0, Tick);
                        accumulator -= TickStep;
                    }
                }
                if (Tick >= RunTicks) EndRun();
            }
            var alpha = (float)(accumulator / TickStep);
            var prep0 = Stopwatch.GetTimestamp();
            RenderFrame(alpha);
            LastPrepMs = (Stopwatch.GetTimestamp() - prep0) * 1000.0 / Stopwatch.Frequency;
            Metrics.RecordPrep(LastPrepMs);
            UpdateCamera();
            var seconds = Metrics.Seconds;
            Metrics.SampleSecond(now, Tick, Alive, Visible, Engaged);
            if (Metrics.Seconds != seconds) { TicksPerSecond = Metrics.SecTicks[seconds]; GcPerSecond = Metrics.SecGc[seconds]; }
            hud.Tick(now);
        }

        public string WindowName()
        {
            foreach (var w in Windows) if (Tick >= w.start && Tick < w.end) return w.name;
            return Tick >= RunTicks ? "END" : "-";
        }

        // CAM-BATTLE (ai-150 2.16): perspective, 55 degree tilt, centred on cell (24, 36); 30 cells across adjusted to 35 with a 30 degree vertical FOV.
        // On a landscape screen the distance also grows until rows 6..66 fit, so both deployment zones stay in view.
        public const float CamPitch = 55f, CamFov = 30f, CamCellsAcross = 35f; // AI-151 framing: 35 cells (+16.7 %, within the allowed 20 %) so the near zone is not clipped
        Vector3 freeOffset;
        Vector3 lastDrag; bool dragging;

        void UpdateCamera()
        {
            var aspect = Mathf.Max(0.2f, (float)Screen.width / Mathf.Max(1, Screen.height));
            Cam.fieldOfView = CamFov;
            var halfH = Mathf.Tan(CamFov * 0.5f * Mathf.Deg2Rad);
            var halfW = halfH * aspect;
            var dist = CamCellsAcross * 0.5f / halfW;
            // Ensure rows 6..66 are inside the vertical view (landscape screens).
            var needRows = 60f * 0.5f;
            var pitch = CamPitch * Mathf.Deg2Rad;
            for (var k = 0; k < 40; k++)
            {
                var h = dist * Mathf.Sin(pitch);
                var far = h / Mathf.Tan(pitch - CamFov * 0.5f * Mathf.Deg2Rad) - dist * Mathf.Cos(pitch);
                var near = dist * Mathf.Cos(pitch) - h / Mathf.Tan(Mathf.Min(89f * Mathf.Deg2Rad, pitch + CamFov * 0.5f * Mathf.Deg2Rad));
                if (far >= needRows && near >= needRows * 0.9f) break;
                dist *= 1.05f;
            }
            var focus = ScaleCoords.CellToWorld(24f, 36f) + PanOffset();
            if (FreeCamera) focus += FreeDrag();
            var rot = Quaternion.Euler(CamPitch, 0f, 0f);
            CamDistance = dist;
            Cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
        }

        /// <summary>W5 PAN: scripted pan across the map and back (ticks 3200..3600).</summary>
        Vector3 PanOffset()
        {
            if (FreeCamera || Tick < 3200 || Tick >= 3600) return Vector3.zero;
            var t = (Tick - 3200 + (float)(accumulator / TickStep)) / 400f;
            var s = Mathf.Sin(t * Mathf.PI * 2f);
            return new Vector3(s * 14f, 0f, Mathf.Sin(t * Mathf.PI) * 18f);
        }

        Vector3 FreeDrag()
        {
            if (hud.PointerOverHud) { dragging = false; return freeOffset; }
            if (Input.GetMouseButton(0))
            {
                var p = Input.mousePosition;
                if (dragging)
                {
                    var d = (p - lastDrag) * (40f / Mathf.Max(1, Screen.height));
                    freeOffset -= new Vector3(d.x, 0f, d.y);
                    freeOffset.x = Mathf.Clamp(freeOffset.x, -24f, 24f); freeOffset.z = Mathf.Clamp(freeOffset.z, -36f, 36f);
                }
                lastDrag = p; dragging = true;
            }
            else dragging = false;
            return freeOffset;
        }

        void OnGUI() => hud.Draw();

        void OnDestroy()
        {
            DisposeLooks();
            DisposeArmy();
            Map?.Dispose();
        }
    }
}
