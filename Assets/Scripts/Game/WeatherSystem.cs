using System;
using System.Threading.Tasks;
using Simulation.Weather;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>What the map colours the land by (O cycles through them).</summary>
    public enum WeatherOverlay { None, Temperature, Rain, Soil, Snow, Crops, Harvest, Grazing }

    /// <summary>
    /// Runs the world's weather (<see cref="WeatherModel"/>) on the game clock and shows it: drifting clouds and their
    /// shadows, real snow cover, drought-browned grass, and map overlays (temperature, rain vs normal, soil water,
    /// snow, crops, last harvest, grazing). The model warms up on a background thread while the map loads.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance { get; private set; }

        public WeatherModel Model { get; private set; }
        public bool Ready { get; private set; }
        public string Status { get; private set; } = "Preparing the weather…";
        public bool CloudsOn = true;
        public WeatherOverlay Overlay { get; private set; } = WeatherOverlay.None;

        public static readonly string[] OverlayNames =
            { "None", "Temperature", "Rain (30 days)", "Soil moisture", "Snow", "Crops", "Last harvest", "Grazing" };

        const int GW = 512, GH = 256;            // land grid (16 km)
        const int SW = 256, SH = 128;            // storm grid (32 km)
        const float CloudBaseKm = 3f;            // real cloud height above sea level

        WorldData world;
        GameClock clock;
        Task<WeatherModel> init;

        Texture2D stateTex, elevTex, cloudA, cloudB, overlayTex;
        Color32[] statePx, overlayPx, cloudPx;
        int[] show;                              // grid cell → land cell whose values it shows (itself or nearest land)
        double cloudTimeA, cloudTimeB;
        bool stateDirty = true, overlayDirty = true;
        float sRef = 1f;
        // per storm cell: climate for the cloud colours
        float[] sPAnn, sPCos, sPSin, sT, sAmp;

        void Awake() { Instance = this; }

        void Start()
        {
            world = WorldData.Current;
            clock = GameClock.Instance;
            if (world == null || clock == null) { Status = "Weather off (no world)"; enabled = false; return; }
            if (world.StormCalibration == null || world.PCos == null)
            {
                Status = "Weather off: rebuild the world (Tools/build_world.py) to get weather data";
                Debug.LogWarning("[Weather] " + Status);
                return;
            }
            Shader.SetGlobalFloat("_WeatherOn", 0f);
            long start = clock.Clock.Hour;
            var w = world;
            int seed = 1009;
            init = Task.Run(() =>
            {
                var t0 = DateTime.UtcNow;
                var inp = BuildInputs(w);
                byte[] biome = WorldGrids.BiomeMode(w.Biomes, w.BiomeW, w.BiomeH, GW, GH);
                var m = new WeatherModel(inp, biome, w.StormCalibration, SW, SH, seed, GW, GH);
                m.Initialise(start);
                UnityEngine.Debug.Log($"[Weather] {m.Land.Length:N0} land cells ready in {(DateTime.UtcNow - t0).TotalSeconds:0.0} s");
                return m;
            });
        }

        static WeatherInputs BuildInputs(WorldData w)
        {
            float W = w.Width, H = w.Height;
            int cw = w.ClimW, ch = w.ClimH;
            WorldGrids.LandAndElevation(w.Heights, w.Width, w.Height, w.MinH, w.MaxH, w.LakeDepth, cw, ch, out var land, out var elev);
            return new WeatherInputs
            {
                WidthKm = W, HeightKm = H, LatSouth = w.LatSouth, LatNorth = w.LatNorth,
                Land = new Field(cw, ch, W, H, land),
                Elev = new Field(cw, ch, W, H, elev),
                PAnnual = new Field(cw, ch, W, H, w.Precip),
                TSea = new Field(cw, ch, W, H, w.TSea),
                TAmp = new Field(cw, ch, W, H, w.TAmp),
                Ocean = new Field(cw, ch, W, H, w.Ocean),
                Monsoon = new Field(cw, ch, W, H, w.Monsoon),
                PCos = new Field(cw, ch, W, H, w.PCos),
                PSin = new Field(cw, ch, W, H, w.PSin),
            };
        }

        void OnDestroy()
        {
            if (clock != null && clock.Clock != null) clock.Clock.HourTick -= OnHour;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ start-up

        void FinishInit()
        {
            if (init.IsFaulted)
            {
                Status = "Weather failed to start (see console)";
                Debug.LogException(init.Exception);
                init = null;
                return;
            }
            Model = init.Result;
            init = null;
            // catch up with any hours that passed while the model was warming up
            for (long h = Model.Hour + 1; h <= clock.Clock.Hour; h++) Model.StepHour(h);
            clock.Clock.HourTick += OnHour;

            BuildFillMap();
            BuildStormCellClimate();
            stateTex = NewTex(GW, GH, "WeatherState", TextureFormat.RGBA32);
            overlayTex = NewTex(GW, GH, "WeatherOverlay", TextureFormat.RGBA32);
            cloudA = NewTex(SW, SH, "WeatherCloudA", TextureFormat.RGBA32);
            cloudB = NewTex(SW, SH, "WeatherCloudB", TextureFormat.RGBA32);
            statePx = new Color32[GW * GH]; overlayPx = new Color32[GW * GH]; cloudPx = new Color32[SW * SH];
            elevTex = new Texture2D(GW, GH, TextureFormat.RFloat, false, true) { name = "WeatherElev", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var el = new float[GW * GH];
            for (int k = 0; k < el.Length; k++) el[k] = show[k] >= 0 ? Model.Elev[show[k]] : 0f;
            elevTex.SetPixelData(el, 0);
            elevTex.Apply(false, true);

            Shader.SetGlobalTexture("_WeatherState", stateTex);
            Shader.SetGlobalTexture("_WeatherElev", elevTex);
            Shader.SetGlobalTexture("_WeatherCloudA", cloudA);
            Shader.SetGlobalTexture("_WeatherCloudB", cloudB);
            Shader.SetGlobalTexture("_WeatherOverlay", overlayTex);
            Shader.SetGlobalVector("_WorldLat", new Vector4(world.LatSouth, world.LatNorth, 0, 0));

            double now = clock.Clock.SmoothHour;
            StampClouds(cloudA, now); cloudTimeA = now;
            StampClouds(cloudB, now + 0.25); cloudTimeB = now + 0.25;
            stateDirty = overlayDirty = true;
            Ready = true;
            Status = "";
            Shader.SetGlobalFloat("_WeatherOn", 1f);
        }

        static Texture2D NewTex(int w, int h, string name, TextureFormat f) =>
            new Texture2D(w, h, f, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        /// <summary>Sea cells show their nearest land cell, so coasts don't fade to "no snow" in the bilinear blend.</summary>
        void BuildFillMap()
        {
            int n = GW * GH;
            show = new int[n];
            var q = new int[n];
            int head = 0, tail = 0;
            for (int k = 0; k < n; k++)
            {
                if (Model.IsLand[k]) { show[k] = k; q[tail++] = k; }
                else show[k] = -1;
            }
            while (head < tail)
            {
                int k = q[head++];
                int x = k % GW, z = k / GW;
                void Try(int nx, int nz)
                {
                    if (nx < 0 || nz < 0 || nx >= GW || nz >= GH) return;
                    int nk = nz * GW + nx;
                    if (show[nk] >= 0) return;
                    show[nk] = show[k]; q[tail++] = nk;
                }
                Try(x - 1, z); Try(x + 1, z); Try(x, z - 1); Try(x, z + 1);
            }
        }

        void BuildStormCellClimate()
        {
            int n = SW * SH;
            sPAnn = new float[n]; sPCos = new float[n]; sPSin = new float[n]; sT = new float[n]; sAmp = new float[n];
            var inp = Model.In;
            for (int j = 0; j < SH; j++)
                for (int i = 0; i < SW; i++)
                {
                    float x = (i + 0.5f) * inp.WidthKm / SW, z = (j + 0.5f) * inp.HeightKm / SH;
                    int k = j * SW + i;
                    sPAnn[k] = inp.PAnnual.Sample(x, z);
                    sPCos[k] = inp.PCos.Sample(x, z);
                    sPSin[k] = inp.PSin.Sample(x, z);
                    sT[k] = inp.TSea.Sample(x, z) - 0.0065f * Mathf.Max(0f, inp.Elev.Sample(x, z)) * inp.Land.Sample(x, z);
                    sAmp[k] = inp.TAmp.Sample(x, z);
                }
            // typical storm strength, so cloud cover means the same thing everywhere
            var tmp = new float[12 * n];
            Array.Copy(world.StormCalibration, tmp, Math.Min(tmp.Length, world.StormCalibration.Length));
            Array.Sort(tmp);
            sRef = Mathf.Sqrt(Mathf.Max(1e-5f, tmp[(int)(tmp.Length * 0.6f)]));
        }

        // ------------------------------------------------------------------ running

        void OnHour(long hour)
        {
            if (Model == null) return;
            for (long h = Model.Hour + 1; h <= hour; h++) Model.StepHour(h);
            if (hour % 24 == 0) { stateDirty = true; overlayDirty = true; }
        }

        void Update()
        {
            if (!Ready)
            {
                if (init != null && init.IsCompleted) FinishInit();
                if (!Ready) return;
            }

            if (!MapHUD.Typing && Input.GetKeyDown(KeyCode.O))
            {
                int dir = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
                int count = Enum.GetValues(typeof(WeatherOverlay)).Length;
                SetOverlay((WeatherOverlay)(((int)Overlay + dir + count) % count));
            }
            if (!MapHUD.Typing && Input.GetKeyDown(KeyCode.C)) CloudsOn = !CloudsOn;

            // clouds: two rasters a short time apart, blended in the shader
            var c = clock.Clock;
            double now = c.SmoothHour;
            if (now >= cloudTimeB || now < cloudTimeA)
            {
                double step = Math.Max(0.25, Math.Min(6.0, WorldClock.SpeedHoursPerSecond[c.Speed] * 0.2));
                (cloudA, cloudB) = (cloudB, cloudA);
                cloudTimeA = cloudTimeB;
                if (now < cloudTimeA || now - cloudTimeA > step) { StampClouds(cloudA, now); cloudTimeA = now; }
                cloudTimeB = cloudTimeA + step;
                StampClouds(cloudB, cloudTimeB);
                Shader.SetGlobalTexture("_WeatherCloudA", cloudA);
                Shader.SetGlobalTexture("_WeatherCloudB", cloudB);
            }
            float lerp = (float)((now - cloudTimeA) / Math.Max(1e-6, cloudTimeB - cloudTimeA));
            Shader.SetGlobalFloat("_WeatherCloudLerp", Mathf.Clamp01(lerp));

            // cloud detail drifts with the winds: westerlies in the north, trade winds in the south (noise units of 90 km)
            const float P = 289f;
            double hrs = now % (24.0 * 365.0 * 40.0);
            Shader.SetGlobalVector("_CloudDrift", new Vector4(
                (float)(-(hrs * 38.0 / 90.0) % P), (float)((hrs * 22.0 / 90.0) % P),
                (float)(-(hrs * 21.0 / 90.0) % P), (float)((hrs * 12.0 / 90.0) % P)));

            float parch = MapView.Parchment;
            Shader.SetGlobalFloat("_CloudHeight", CloudBaseKm * MapView.HeightScale * (1f - parch));
            float camD = MapCamera.CurrentDistance;
            float layer = CloudsOn ? 0.8f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(140f, 480f, camD)) * (1f - parch) : 0f;
            Shader.SetGlobalFloat("_CloudLayer", layer);
            Shader.SetGlobalFloat("_CloudShadows", CloudsOn ? 1f : 0f);

            if (stateDirty) { UploadState(); stateDirty = false; }
            if (overlayDirty) { UploadOverlay(); overlayDirty = false; }
            Shader.SetGlobalFloat("_OverlayStrength", Overlay == WeatherOverlay.None ? 0f : 0.78f);
        }

        public void SetOverlay(WeatherOverlay o) { Overlay = o; overlayDirty = true; }

        // ------------------------------------------------------------------ textures

        void StampClouds(Texture2D tex, double hour)
        {
            Model.StampVisual(hour);
            float doy = (float)(hour % WorldClock.HoursPerYear / 24.0);
            double a = 2 * Math.PI * doy / 365.0;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            float sf = WorldClock.SeasonalFactor(doy);
            var vis = Model.VisRain;
            for (int j = 0; j < SH; j++)
                for (int i = 0; i < SW; i++)
                {
                    int k = j * SW + i;
                    float s = Mathf.Max(0f, vis[k]);
                    float cover = 1f - Mathf.Exp(-0.8f * s / sRef);
                    float sb = Mathf.Max(1e-5f, Model.SbarAt(i, j, doy));
                    float ratio = Mathf.Min(30f, s * s / sb);
                    float pDay = sPAnn[k] / 365f * Mathf.Max(0.05f, 1f + sPCos[k] * ca + sPSin[k] * sa);
                    float rainMmH = pDay * ratio / 24f;
                    float temp = sT[k] + sAmp[k] * sf;
                    cloudPx[k] = new Color32(
                        (byte)(Mathf.Clamp01(cover) * 255f),
                        (byte)(Mathf.Clamp01(rainMmH / 3f) * 255f),
                        (byte)(Mathf.Clamp01((1.5f - temp) / 4f) * 255f),
                        255);
                }
            tex.SetPixels32(cloudPx);
            tex.Apply(false, false);
        }

        void UploadState()
        {
            var m = Model;
            for (int k = 0; k < statePx.Length; k++)
            {
                int s = show[k];
                if (s < 0) { statePx[k] = new Color32(0, 0, 0, 0); continue; }
                float snow = WeatherModel.SnowCover(m.Snow[s]);
                float soil = m.Soil[s] / Mathf.Max(1f, m.SoilCap[s]);
                // thirsty vegetation browns; recent rain greens it again
                float brown = Mathf.Clamp01((m.Stress[s] - 0.15f) / 0.6f);
                statePx[k] = new Color32((byte)(snow * 255f), (byte)(Mathf.Clamp01(soil) * 255f), (byte)(brown * 255f), (byte)(m.IsLand[k] ? 255 : 0));
            }
            stateTex.SetPixels32(statePx);
            stateTex.Apply(false, false);
        }

        void UploadOverlay()
        {
            if (Overlay == WeatherOverlay.None) return;
            for (int k = 0; k < overlayPx.Length; k++)
            {
                int s = show[k];
                overlayPx[k] = s < 0 ? new Color32(0, 0, 0, 0) : OverlayColor(Overlay, s);
            }
            overlayTex.SetPixels32(overlayPx);
            overlayTex.Apply(false, false);
        }

        // ------------------------------------------------------------------ overlay colours and legends

        public struct Stop { public float V; public Color C; public string Label; public Stop(float v, Color c, string l) { V = v; C = c; Label = l; } }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static readonly Stop[] TempRamp =
        {
            new Stop(-30, Hex("#5b3a8e"), "-30°"), new Stop(-15, Hex("#3a6fc4"), "-15°"), new Stop(0, Hex("#cfe6f2"), "0°"),
            new Stop(10, Hex("#a7d27a"), "10°"), new Stop(20, Hex("#f3c454"), "20°"), new Stop(30, Hex("#e0592f"), "30°"), new Stop(40, Hex("#8e1d22"), "40°")
        };
        static readonly Stop[] RainRamp =
        {
            new Stop(0f, Hex("#7a4a1e"), "0%"), new Stop(0.5f, Hex("#d9b06a"), "50%"), new Stop(1f, Hex("#f1efe4"), "normal"),
            new Stop(1.6f, Hex("#7fb5d8"), "160%"), new Stop(2.5f, Hex("#2c5fa8"), "250%")
        };
        static readonly Stop[] SoilRamp =
        {
            new Stop(0f, Hex("#8a5a2b"), "dust dry"), new Stop(0.3f, Hex("#d6b65e"), "dry"), new Stop(0.6f, Hex("#8fbf62"), "moist"), new Stop(1f, Hex("#2f7f8a"), "soaked")
        };
        static readonly Stop[] SnowRamp =
        {
            new Stop(0f, new Color(1, 1, 1, 0), "none"), new Stop(2f, Hex("#e8f1f7"), "2 cm"), new Stop(20f, Hex("#9fc3e3"), "20 cm"),
            new Stop(60f, Hex("#5a83c4"), "60 cm"), new Stop(150f, Hex("#4b2f8f"), "1.5 m")
        };
        static readonly Stop[] YieldRamp =
        {
            new Stop(0f, Hex("#7d1d1d"), "failed"), new Stop(0.5f, Hex("#d0582c"), "50%"), new Stop(0.8f, Hex("#ecc94b"), "80%"),
            new Stop(1f, Hex("#8cc05a"), "normal"), new Stop(1.25f, Hex("#2f7d3a"), "125%")
        };
        static readonly Stop[] GrazeRamp =
        {
            new Stop(0f, Hex("#9a7445"), "none"), new Stop(0.25f, Hex("#d2bd6e"), "poor"), new Stop(0.55f, Hex("#9cc760"), "good"), new Stop(0.85f, Hex("#3f8f3c"), "lush")
        };

        public static Stop[] Legend(WeatherOverlay o) => o switch
        {
            WeatherOverlay.Temperature => TempRamp,
            WeatherOverlay.Rain => RainRamp,
            WeatherOverlay.Soil => SoilRamp,
            WeatherOverlay.Snow => SnowRamp,
            WeatherOverlay.Crops => YieldRamp,
            WeatherOverlay.Harvest => YieldRamp,
            WeatherOverlay.Grazing => GrazeRamp,
            _ => null
        };

        public static string LegendTitle(WeatherOverlay o) => o switch
        {
            WeatherOverlay.Temperature => "Temperature today (daily mean, °C)",
            WeatherOverlay.Rain => "Rain in the last 30 days vs normal",
            WeatherOverlay.Soil => "Soil moisture",
            WeatherOverlay.Snow => "Snow depth",
            WeatherOverlay.Crops => "Grain in the fields: expected crop vs normal (grey: fallow)",
            WeatherOverlay.Harvest => "Last harvest vs normal",
            WeatherOverlay.Grazing => "Grazing (grass growth)",
            _ => ""
        };

        static Color Ramp(Stop[] r, float v)
        {
            if (v <= r[0].V) return r[0].C;
            for (int i = 1; i < r.Length; i++)
                if (v <= r[i].V) return Color.Lerp(r[i - 1].C, r[i].C, (v - r[i - 1].V) / (r[i].V - r[i - 1].V));
            return r[r.Length - 1].C;
        }

        static readonly Color32 NoData = new Color32(150, 150, 150, 110);

        Color32 OverlayColor(WeatherOverlay o, int k)
        {
            var m = Model;
            var cr = m.Crops;
            Color c;
            switch (o)
            {
                case WeatherOverlay.Temperature: c = Ramp(TempRamp, m.DayTMean[k]); break;
                case WeatherOverlay.Rain:
                    if (m.P30Normal[k] < 4f) return NoData;          // dry season: nothing to compare
                    c = Ramp(RainRamp, m.P30[k] / m.P30Normal[k]); break;
                case WeatherOverlay.Soil: c = Ramp(SoilRamp, m.Soil[k] / Mathf.Max(1f, m.SoilCap[k])); break;
                case WeatherOverlay.Snow: c = Ramp(SnowRamp, SnowDepthCm(m.Snow[k])); break;
                case WeatherOverlay.Crops:
                    if (cr.Regime[k] == CropRegime.None) return NoData;
                    if (!cr.Growing[k]) return new Color32(205, 200, 185, 150);
                    c = Ramp(YieldRamp, ExpectedVsNormal(k)); break;
                case WeatherOverlay.Harvest:
                    if (cr.Regime[k] == CropRegime.None || cr.Harvests[k] == 0) return NoData;
                    c = Ramp(YieldRamp, cr.LastYield[k] / Mathf.Max(0.01f, cr.NormalYield[k])); break;
                case WeatherOverlay.Grazing:
                    if (m.Aridity[k] < 0.03f) return NoData;
                    c = Ramp(GrazeRamp, m.Pasture[k]); break;
                default: return new Color32(0, 0, 0, 0);
            }
            return c;
        }

        /// <summary>Settled snow is roughly a third water: depth in cm ≈ water equivalent (mm) / 3.</summary>
        public static float SnowDepthCm(float swe) => swe / 3f;

        /// <summary>The crop now in the field, as a fraction of a normal harvest here.</summary>
        public float ExpectedVsNormal(int k)
        {
            var cr = Model.Crops;
            return cr.YieldPotential[k] * cr.Condition[k] / Mathf.Max(0.01f, cr.NormalYield[k]);
        }
    }
}
