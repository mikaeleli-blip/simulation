using System.Collections.Generic;
using Simulation.Weather;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>
    /// Map overlay (IMGUI): world clock, scale bar, terrain inspector under the cursor, and a ruler that measures
    /// real distances and travel times, weather layers and their legend.
    /// Keys: M ruler · O weather layers · C clouds · F1 help · P map mode · Space pause · 1-5 speed.
    /// </summary>
    public sealed class MapHUD : MonoBehaviour
    {
        MapCamera mapCam;
        WorldData world;
        GameClock clock;
        Texture2D white;
        GUIStyle panel, label, small, title, button, buttonOn, centered;
        float ui = 1f;

        bool showHelp, showSettings, showLayers, showHistory;
        bool rulerOn;
        int rulerStage;              // 0 = waiting for start, 1 = start placed, 2 = finished
        Vector2 rulerA, rulerB;      // km
        readonly List<string> rulerLines = new List<string>();
        Vector2 lastComputedB = new Vector2(-1, -1);

        bool hoverValid; Vector3 hover;
        float legendH;
        TerrainRenderer terrain;

        static readonly TravelMode[] Modes = { TravelMode.Foot, TravelMode.Horse, TravelMode.Courier, TravelMode.Wagon, TravelMode.Army };

        void Start()
        {
            world = WorldData.Current;
            mapCam = FindAnyObjectByType<MapCamera>();
            clock = GameClock.Instance;
            white = Texture2D.whiteTexture;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) showHelp = !showHelp;
            if (Input.GetKeyDown(KeyCode.H)) showHistory = !showHistory;
            if (Input.GetKeyDown(KeyCode.M)) ToggleRuler();
            if (Input.GetKeyDown(KeyCode.Escape)) { if (rulerOn) ToggleRuler(); else showHelp = false; }

            hoverValid = mapCam != null && mapCam.MouseGround(out hover) && world.InBounds(hover.x, hover.z);

            if (rulerOn && hoverValid && Input.GetMouseButtonDown(0) && !PointerOverHud(Input.mousePosition))
            {
                var p = new Vector2(hover.x, hover.z);
                if (rulerStage == 0 || rulerStage == 2) { rulerA = p; rulerB = p; rulerStage = 1; }
                else { rulerB = p; rulerStage = 2; Measure(); }
            }
            if (rulerOn && rulerStage == 1 && hoverValid)
            {
                rulerB = new Vector2(hover.x, hover.z);
                if ((rulerB - lastComputedB).sqrMagnitude > 0.25f) Measure();
            }
        }

        void ToggleRuler() { rulerOn = !rulerOn; rulerStage = 0; rulerLines.Clear(); }

        // ------------------------------------------------------------------ ruler

        void Measure()
        {
            lastComputedB = rulerB;
            rulerLines.Clear();
            float len = Vector2.Distance(rulerA, rulerB);
            if (len < 0.01f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(len), 1, 6000);
            float step = len / n;
            float waterKm = 0, climb = 0;
            var eff = new float[Modes.Length];
            float prevH = Mathf.Max(0, world.HeightAt(rulerA.x, rulerA.y));
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(rulerA, rulerB, (i + 0.5f) / n);
                if (world.IsWater(p.x, p.y)) { waterKm += step; continue; }
                float h = world.HeightAt(p.x, p.y);
                climb += Mathf.Max(0, h - prevH); prevH = h;
                var biome = world.BiomeAt(p.x, p.y);
                float slope = world.SlopeAt(p.x, p.y);
                for (int m = 0; m < Modes.Length; m++) eff[m] += step * Travel.TerrainCost(biome, slope, h, Modes[m]);
            }
            float landKm = len - waterKm;
            rulerLines.Add($"<b>{len:N0} km</b> straight line  ({len * 0.6214f:N0} miles)");
            if (landKm > 0) rulerLines.Add($"Over land {landKm:N0} km, climbing {climb:N0} m in total");
            if (waterKm > 0) rulerLines.Add($"Crosses {waterKm:N0} km of water: {Travel.FormatDays(waterKm / Travel.ShipKmPerDay, Travel.ShipHoursPerDay)} by ship");
            if (landKm > 0)
                for (int m = 0; m < Modes.Length; m++)
                    rulerLines.Add($"{Travel.Label(Modes[m])}: {Travel.FormatDays(eff[m] / Travel.KmPerDay(Modes[m]), Travel.HoursOnTheMove(Modes[m]))}");
            rulerLines.Add("<i>No roads yet; terrain, forest and climbing slow travel down.</i>");
        }

        // ------------------------------------------------------------------ drawing

        void Styles()
        {
            ui = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);
            if (panel != null && Mathf.Approximately(label.fontSize, Mathf.RoundToInt(15 * ui))) return;
            var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.06f, 0.82f)); bg.Apply();
            panel = new GUIStyle(GUI.skin.box) { normal = { background = bg }, padding = new RectOffset(12, 12, 8, 8), richText = true };
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * ui), richText = true, normal = { textColor = new Color(0.93f, 0.89f, 0.80f) } };
            small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(13 * ui) };
            centered = new GUIStyle(small) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(12 * ui) };
            title = new GUIStyle(label) { fontSize = Mathf.RoundToInt(19 * ui), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(13 * ui) };
            var on = new Texture2D(1, 1); on.SetPixel(0, 0, new Color(0.65f, 0.5f, 0.25f, 1f)); on.Apply();
            buttonOn = new GUIStyle(button) { normal = { background = on, textColor = Color.white } };
        }

        // panels drawn this frame (GUI coordinates), so the camera ignores clicks/scrolls over them
        static readonly List<Rect> panels = new List<Rect>();
        static int panelFrame = -1;

        static void Panel(Rect r)
        {
            if (panelFrame != Time.frameCount) { panels.Clear(); panelFrame = Time.frameCount; }
            panels.Add(r);
        }

        /// <summary>True if the screen position (pixels, origin bottom-left) is over a HUD panel.</summary>
        public static bool PointerOverHud(Vector2 screen)
        {
            var g = new Vector2(screen.x, Screen.height - screen.y);
            foreach (var r in panels) if (r.Contains(g)) return true;
            return false;
        }

        void OnGUI()
        {
            if (world == null) return;
            Styles();
            DrawClock();
            DrawScaleBar();
            DrawInspector();
            DrawLegend();
            DrawToolbar();
            if (rulerOn) DrawRuler();
            if (showHelp) DrawHelp();
            if (showHistory) DrawHistory();
        }

        /// <summary>The chronicle: the latest notable events of the world (H).</summary>
        void DrawHistory()
        {
            var ss = SettlementSystem.Instance;
            var list = ss != null && ss.Sim != null ? ss.Sim.Chronicle : null;
            int n = list == null ? 0 : Mathf.Min(16, list.Count);
            float lh = 19 * ui;
            var r = new Rect(6 * ui, 6 * ui, 520 * ui, 34 * ui + Mathf.Max(1, n) * lh);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 10 * ui, r.y + 6 * ui, r.width - 20 * ui, 22 * ui), "<b>Chronicle</b>  <i>(H to close)</i>", small);
            if (n == 0) { GUI.Label(new Rect(r.x + 10 * ui, r.y + 28 * ui, r.width - 20 * ui, lh), "<i>Nothing worth telling yet.</i>", small); return; }
            for (int i = 0; i < n; i++)
            {
                var c = list[list.Count - 1 - i];
                string col = c.Kind == 3 ? "#e07050" : c.Kind == 2 ? "#e0a060" : c.Kind == 4 ? "#f0e0a0" : c.Kind == 5 ? "#c0b0e0" : "#d8d0c0";
                GUI.Label(new Rect(r.x + 10 * ui, r.y + 28 * ui + i * lh, r.width - 20 * ui, lh), $"<color=#a09080>Year {c.Year}</color>  <color={col}>{c.Text}</color>", small);
            }
        }

        GUIStyle centeredSmall;

        void DrawClock()
        {
            if (clock == null) return;
            var c = clock.Clock;
            float w = 560 * ui, h = 62 * ui;
            var r = new Rect((Screen.width - w) * 0.5f, 6 * ui, w, h);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x, r.y + 2 * ui, r.width, 28 * ui), c.ToString(), title);
            float bw = 84 * ui, bx = r.x + (r.width - bw * 6 - 5 * 4 * ui) * 0.5f, by = r.y + 32 * ui;
            for (int s = 0; s < 6; s++)
            {
                string txt = s == 0 ? (c.Paused ? "Play" : "Pause") : WorldClock.SpeedLabels[s];
                bool active = s == 0 ? c.Paused : c.Speed == s;
                if (GUI.Button(new Rect(bx + s * (bw + 4 * ui), by, bw, 24 * ui), txt, active && s > 0 ? buttonOn : button))
                {
                    if (s == 0) c.TogglePause(); else c.SetSpeed(s);
                }
            }
            GUI.Label(new Rect(r.xMax + 8 * ui, r.y + 4 * ui, 200 * ui, 24 * ui), $"<b>{c.Season}</b>", label);
            var ws = WeatherSystem.Instance;
            var ss = SettlementSystem.Instance;
            string line = ws != null && !string.IsNullOrEmpty(ws.Status) ? $"<i>{ws.Status}</i>" : ss != null ? ss.Summary() : "";
            if (!string.IsNullOrEmpty(line))
                GUI.Label(new Rect(r.x - 100 * ui, r.yMax + 2 * ui, r.width + 200 * ui, 22 * ui), line, centeredSmall ??= new GUIStyle(small) { alignment = TextAnchor.UpperCenter });
        }

        void DrawToolbar()
        {
            var ws = WeatherSystem.Instance;
            int layerCount = WeatherSystem.OverlayNames.Length;
            float extra = showSettings ? 130 * ui : showLayers ? (layerCount * 28 + 112) * ui : 0f;
            var r = new Rect(Screen.width - 478 * ui, 6 * ui, 472 * ui, 40 * ui + extra);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            float x = r.x + 8 * ui, y = r.y + 7 * ui, bh = 26 * ui;
            if (GUI.Button(new Rect(x, y, 66 * ui, bh), "Ruler", rulerOn ? buttonOn : button)) ToggleRuler();
            string mode = mapCam != null ? mapCam.Mode.ToString() : "Auto";
            if (GUI.Button(new Rect(x + 72 * ui, y, 108 * ui, bh), "Map: " + mode, button) && mapCam != null)
                mapCam.Mode = (MapMode)(((int)mapCam.Mode + 1) % 3);
            if (GUI.Button(new Rect(x + 186 * ui, y, 70 * ui, bh), "Layers", showLayers ? buttonOn : button)) { showLayers = !showLayers; showSettings = false; }
            if (GUI.Button(new Rect(x + 262 * ui, y, 52 * ui, bh), "View", showSettings ? buttonOn : button)) { showSettings = !showSettings; showLayers = false; }
            if (GUI.Button(new Rect(x + 320 * ui, y, 62 * ui, bh), "Help", showHelp ? buttonOn : button)) showHelp = !showHelp;
            if (GUI.Button(new Rect(x + 388 * ui, y, 68 * ui, bh), "History", showHistory ? buttonOn : button)) showHistory = !showHistory;
            y += 36 * ui;
            if (showLayers)
            {
                bool ready = ws != null && ws.Ready;
                for (int i = 0; i < layerCount; i++)
                {
                    var o = (WeatherOverlay)i;
                    bool on = ws != null && ws.Overlay == o;
                    GUI.enabled = ready || i == 0;
                    if (GUI.Button(new Rect(x, y, 382 * ui, 24 * ui), WeatherSystem.OverlayNames[i], on ? buttonOn : button) && ws != null) ws.SetOverlay(o);
                    y += 28 * ui;
                }
                GUI.enabled = true;
                if (ws != null) ws.CloudsOn = GUI.Toggle(new Rect(x, y + 4 * ui, 300 * ui, 22 * ui), ws.CloudsOn, " Clouds and cloud shadows (C)", small);
                var sl = SettlementLayer.Instance;
                if (sl != null)
                {
                    sl.ShowIcons = GUI.Toggle(new Rect(x, y + 30 * ui, 300 * ui, 22 * ui), sl.ShowIcons, " Settlements", small);
                    sl.ShowNames = GUI.Toggle(new Rect(x, y + 56 * ui, 300 * ui, 22 * ui), sl.ShowNames, " Settlement names (L)", small);
                    RoadLayer.ShowRoads = GUI.Toggle(new Rect(x, y + 82 * ui, 300 * ui, 22 * ui), RoadLayer.ShowRoads, " Roads", small);
                }
                return;
            }
            if (!showSettings) return;
            GUI.Label(new Rect(x, y, 300 * ui, 22 * ui), $"Height exaggeration: {MapView.HeightScale:0.0}×", small);
            MapView.HeightScale = GUI.HorizontalSlider(new Rect(x, y + 24 * ui, 380 * ui, 18 * ui), MapView.HeightScale, 1f, 10f);
            y += 50 * ui;
            if (terrain == null) terrain = FindAnyObjectByType<TerrainRenderer>();
            var tr = terrain;
            if (tr != null) tr.CastShadows = GUI.Toggle(new Rect(x, y, 300 * ui, 22 * ui), tr.CastShadows, " Mountain shadows", small);
            y += 26 * ui;
            if (tr != null) GUI.Label(new Rect(x, y, 300 * ui, 22 * ui), $"Terrain patches drawn: {tr.PatchesDrawn}", small);
        }

        void DrawLegend()
        {
            legendH = 0f;
            var ws = WeatherSystem.Instance;
            if (ws == null || !ws.Ready || ws.Overlay == WeatherOverlay.None) return;
            var stops = WeatherSystem.Legend(ws.Overlay);
            if (stops == null) return;
            float w = 400 * ui, h = 70 * ui;
            legendH = h + 6 * ui;
            var r = new Rect(10 * ui, Screen.height - 70 * ui - h, w, h);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 4 * ui, w - 24 * ui, 22 * ui), "<b>" + WeatherSystem.LegendTitle(ws.Overlay) + "</b>  <color=#bbaa88>(O)</color>", small);
            float bx = r.x + 14 * ui, bw = w - 28 * ui, by = r.y + 28 * ui;
            const int N = 64;
            float v0 = stops[0].V, v1 = stops[stops.Length - 1].V;
            for (int i = 0; i < N; i++)
            {
                float v = Mathf.Lerp(v0, v1, (i + 0.5f) / N);
                Color c = stops[stops.Length - 1].C;
                for (int k = 1; k < stops.Length; k++)
                    if (v <= stops[k].V) { c = Color.Lerp(stops[k - 1].C, stops[k].C, (v - stops[k - 1].V) / (stops[k].V - stops[k - 1].V)); break; }
                c.a = Mathf.Max(c.a, 0.25f);
                GUI.color = c;
                GUI.DrawTexture(new Rect(bx + bw * i / N, by, bw / N + 1, 12 * ui), white);
            }
            GUI.color = Color.white;
            foreach (var st in stops)
            {
                float t = (st.V - v0) / (v1 - v0);
                GUI.Label(new Rect(bx + bw * t - 40 * ui, by + 13 * ui, 80 * ui, 20 * ui), st.Label, centered);
            }
        }

        void DrawInspector()
        {
            if (!hoverValid) return;
            float x = hover.x, z = hover.z;
            float hM = world.HeightAt(x, z);
            float lake = world.LakeDepthAt(x, z);
            float lat = world.LatitudeAt(z);
            var sb = new System.Text.StringBuilder();
            if (SettlementLayer.Hovered is MapSettlement hs) sb.Append(SettlementLayer.Describe(hs)).Append('\n');
            sb.Append($"<b>{lat:0.0}°N</b>   {x:N0} km east, {z:N0} km north\n");
            if (hM < 0) sb.Append($"Sea, {-hM:N0} m deep\n");
            else if (lake > 0.5f) sb.Append($"Lake, surface {hM:N0} m, {lake:N0} m deep\n");
            else
            {
                sb.Append($"Elevation {hM:N0} m · slope {Mathf.Atan(world.SlopeAt(x, z)) * Mathf.Rad2Deg:0}°\n");
                sb.Append(BiomeInfo.Name(world.BiomeAt(x, z))).Append('\n');
            }
            float mean = world.MeanTemperatureAt(x, z), amp = world.SeasonalRangeAt(x, z);
            var ws = WeatherSystem.Instance;
            if (ws != null && ws.Ready && clock != null) AppendWeather(sb, ws, x, z, hM >= 0 && lake <= 0.5f);
            else
            {
                float now = clock != null ? world.TemperatureNow(x, z, clock.Clock.DayOfYearSmooth) : mean;
                sb.Append($"Now {now:0} °C\n");
            }
            sb.Append($"<color=#bbaa88>Climate: year average {mean:0} °C (winter {mean - amp:0}, summer {mean + amp:0})");
            if (hM >= 0) sb.Append($", {world.PrecipitationAt(x, z):N0} mm of rain a year");
            sb.Append("</color>");
            var content = new GUIContent(sb.ToString());
            float w = 470 * ui, h = small.CalcHeight(content, w - 24 * ui) + 18 * ui;
            var r = new Rect(Screen.width - w - 8 * ui, Screen.height - h - 8 * ui, w, h);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 8 * ui, w - 24 * ui, h), content, small);
        }

        static string Compass(float fromDeg)
        {
            string[] n = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return n[Mathf.RoundToInt(((fromDeg % 360f) + 360f) % 360f / 45f) % 8];
        }

        static string Hour(float h) { int hh = (int)h, mm = (int)((h - hh) * 60f); return $"{hh:00}:{mm:00}"; }

        void AppendWeather(System.Text.StringBuilder sb, WeatherSystem ws, float x, float z, bool land)
        {
            var m = ws.Model;
            var c = clock.Clock;
            var now = m.WeatherNow(x, z, c.SmoothHour);
            string sky = now.Cloud < 0.15f ? "clear" : now.Cloud < 0.45f ? "some cloud" : now.Cloud < 0.8f ? "cloudy" : "overcast";
            string precip = "";
            if (now.RainRate >= 0.05f)
            {
                string kind = now.Snowing ? "snow" : "rain";
                string how = now.RainRate < 0.5f ? "light " : now.RainRate < 2.5f ? "" : now.RainRate < 8f ? "heavy " : "torrential ";
                precip = $", {how}{kind} ({now.RainRate:0.0} mm/h)";
            }
            sb.Append($"<b>Weather now:</b> {now.Temp:0} °C, {sky}{precip}, wind {Compass(now.WindDir)} {now.WindSpeed:0} km/h\n");
            sb.Append($"Local time {Hour(now.LocalHour)} · daylight {now.DayLength:0.0} h\n");
            if (!land) return;

            int k = m.CellAt(x, z);
            if (!m.IsLand[k]) return;
            float p30 = m.P30[k], norm = m.P30Normal[k];
            string vsNormal = norm >= 4f ? $" ({100f * p30 / norm:0}% of normal)" : " (dry season)";
            float soil = m.Soil[k] / Mathf.Max(1f, m.SoilCap[k]);
            string soilTxt = soil < 0.15f ? "parched" : soil < 0.35f ? "dry" : soil < 0.7f ? "moist" : soil < 0.95f ? "wet" : "waterlogged";
            sb.Append($"Last 30 days: {p30:N0} mm of rain{vsNormal} · soil {soilTxt} ({100f * soil:0}%)");
            float depth = WeatherSystem.SnowDepthCm(m.Snow[k]);
            if (depth >= 1f) sb.Append($" · snow {depth:0} cm");
            sb.Append('\n');

            var cr = m.Crops;
            var reg = cr.Regime[k];
            if (reg == CropRegime.None)
                sb.Append(cr.Reason[k] == 2 ? "Too dry to grow grain without irrigation\n" : "Too cold for grain to ripen\n");
            else
            {
                if (cr.Growing[k])
                    sb.Append($"Fields: {CropModel.RegimeName(reg)} — {CropModel.StageName(cr.Stage[k])}, " +
                              $"looking like {100f * ws.ExpectedVsNormal(k):0}% of a normal crop\n");
                else
                    sb.Append($"Fields: {CropModel.RegimeName(reg)} — fallow, waiting for sowing time\n");
                if (cr.Harvests[k] > 0)
                {
                    int yr = cr.LastHarvestYear[k];
                    string when = yr >= 1 ? $"Year {yr}" : "last year";
                    if (cr.LastOutcome[k] == CropOutcome.NotSown)
                        sb.Append($"Last season ({when}): could not be sown\n");
                    else
                        sb.Append($"Last harvest ({when}): {cr.LastYield[k]:0.00} t/ha, {100f * cr.LastYield[k] / Mathf.Max(0.01f, cr.NormalYield[k]):0}% of normal — {CropModel.OutcomeName(cr.LastOutcome[k])}\n");
                }
            }
            float g = m.Pasture[k];
            string graze = g < 0.08f ? "none" : g < 0.25f ? "poor" : g < 0.55f ? "fair" : g < 0.8f ? "good" : "lush";
            sb.Append($"Grazing: {graze}\n");
            var sys = SettlementSystem.Instance;
            if (sys != null && sys.Sim != null && sys.Sim.Res != null)
            {
                string here = sys.Sim.Res.Describe(k);
                if (here.Length > 0) sb.Append($"Resources: {here}\n");
            }
        }

        void DrawScaleBar()
        {
            var cam = mapCam != null ? mapCam.Cam : null;
            if (cam == null) return;
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.18f);
            if (!mapCam.ScreenGround(c - new Vector2(60, 0), out var a) || !mapCam.ScreenGround(c + new Vector2(60, 0), out var b)) return;
            float kmPerPx = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / 120f;
            if (kmPerPx <= 0) return;
            float target = 180f * ui * kmPerPx;
            float p10 = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(target)));
            float nice = target / p10 >= 5 ? 5 * p10 : target / p10 >= 2 ? 2 * p10 : p10;
            float px = nice / kmPerPx;
            var r = new Rect(10 * ui, Screen.height - 60 * ui, px + 24 * ui, 50 * ui);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            var bar = new Rect(r.x + 12 * ui, r.y + 30 * ui, px, 6 * ui);
            GUI.color = new Color(0.93f, 0.89f, 0.80f);
            GUI.DrawTexture(bar, white);
            GUI.DrawTexture(new Rect(bar.x, bar.y - 6 * ui, 2 * ui, 18 * ui), white);
            GUI.DrawTexture(new Rect(bar.xMax - 2 * ui, bar.y - 6 * ui, 2 * ui, 18 * ui), white);
            GUI.color = Color.white;
            string txt = nice >= 1 ? $"{nice:N0} km" : $"{nice * 1000:N0} m";
            float walk = nice / Travel.FootKmPerDay;
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 4 * ui, 400 * ui, 22 * ui), $"{txt}  <color=#bbaa88>(about {Travel.FormatDays(walk)} on foot)</color>", small);
        }

        void DrawRuler()
        {
            var cam = mapCam.Cam;
            if (rulerStage > 0)
            {
                // drape the line over the terrain
                const int N = 96;
                Vector2? prev = null;
                for (int i = 0; i <= N; i++)
                {
                    Vector2 p = Vector2.Lerp(rulerA, rulerB, i / (float)N);
                    Vector3 w = new Vector3(p.x, world.DisplayY(p.x, p.y) + 0.05f, p.y);
                    Vector3 s = cam.WorldToScreenPoint(w);
                    if (s.z <= 0) { prev = null; continue; }
                    var g = new Vector2(s.x, Screen.height - s.y);
                    if (prev.HasValue) Line(prev.Value, g, 3f * ui, new Color(0.98f, 0.82f, 0.35f, 0.95f));
                    prev = g;
                }
            }
            string head = rulerStage == 0 ? "Ruler: click a start point" : rulerStage == 1 ? "Ruler: click the end point" : "Ruler (click to measure again, M/Esc to close)";
            var lines = new List<string> { "<b>" + head + "</b>" };
            lines.AddRange(rulerLines);
            var content = new GUIContent(string.Join("\n", lines));
            float w2 = 380 * ui, h2 = small.CalcHeight(content, w2 - 24 * ui) + 18 * ui;
            var r = new Rect(10 * ui, Screen.height - 70 * ui - legendH - h2, w2, h2);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 8 * ui, w2 - 24 * ui, h2), content, small);
        }

        void DrawHelp()
        {
            string t =
                "<b>World map</b>\n\n" +
                "<b>Move</b>   WASD / arrow keys, or drag with the right mouse button (Shift = faster)\n" +
                "<b>Zoom</b>   Mouse wheel (zooms towards the cursor), + / -\n" +
                "<b>Rotate</b>   Q / E or drag with the middle mouse button · R = north up\n" +
                "<b>Whole world</b>   Home\n" +
                "<b>Map mode</b>   P cycles Auto (parchment when zoomed out) / Terrain / Parchment\n" +
                "<b>Time</b>   Space pause · 1-5 speed (1 hour/s … 1 month/s)\n" +
                "<b>Ruler</b>   M, then click two points: distance and travel time on foot, horse, courier, wagon, army\n" +
                "<b>Weather layers</b>   O cycles (Shift+O back): temperature, rain vs normal, soil moisture, snow, crops, last harvest, grazing\n" +
                "<b>Clouds</b>   C shows / hides clouds and their shadows\n" +
                "<b>Settlements</b>   icons by size and kind, tinted by people (red = hungry); L shows / hides names; hover one for its people, food and land\n" +
                "<b>Prices</b>   hover a market or village: grain in d a kg, goods in d for a household's year of it, and × the usual price (orange dear, green cheap)\n" +
                "<b>History</b>   H shows the chronicle: new towns and cities, famines, dear bread, epidemics, raids, roads, the pestilence\n\n" +
                "The world is 8,192 × 4,096 km (1 km heightmap). Weather runs hour by hour: storms bring rain and snow, " +
                "soils dry out between rains, and the grain in every field responds to drought, frost, heat and wet harvests. " +
                "Hover anywhere to see the weather and the state of the fields. Villages farm those fields: they eat, store grain, " +
                "grow, go hungry in bad years, clear land and send settlers to found new villages when land runs short.";
            var content = new GUIContent(t);
            float w = 640 * ui, h = small.CalcHeight(content, w - 24 * ui) + 24 * ui;
            var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 12 * ui, w - 24 * ui, h), content, small);
        }

        void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            var m = GUI.matrix;
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float len = Vector2.Distance(a, b);
            GUIUtility.RotateAroundPivot(ang, a);
            GUI.color = c;
            GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, len, width), white);
            GUI.color = Color.white;
            GUI.matrix = m;
        }
    }
}
