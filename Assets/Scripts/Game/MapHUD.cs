using System.Collections.Generic;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>
    /// Map overlay (IMGUI): world clock, scale bar, terrain inspector under the cursor, and a ruler that measures
    /// real distances and travel times. Keys: M ruler · F1 help · P map mode · Space pause · 1-5 speed.
    /// </summary>
    public sealed class MapHUD : MonoBehaviour
    {
        MapCamera mapCam;
        WorldData world;
        GameClock clock;
        Texture2D white;
        GUIStyle panel, label, small, title, button, buttonOn;
        float ui = 1f;

        bool showHelp, showSettings;
        bool rulerOn;
        int rulerStage;              // 0 = waiting for start, 1 = start placed, 2 = finished
        Vector2 rulerA, rulerB;      // km
        readonly List<string> rulerLines = new List<string>();
        Vector2 lastComputedB = new Vector2(-1, -1);

        bool hoverValid; Vector3 hover;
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
            DrawToolbar();
            if (rulerOn) DrawRuler();
            if (showHelp) DrawHelp();
        }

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
        }

        void DrawToolbar()
        {
            var r = new Rect(Screen.width - 330 * ui, 6 * ui, 324 * ui, showSettings ? 170 * ui : 40 * ui);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            float x = r.x + 8 * ui, y = r.y + 7 * ui, bh = 26 * ui;
            if (GUI.Button(new Rect(x, y, 70 * ui, bh), "Ruler", rulerOn ? buttonOn : button)) ToggleRuler();
            string mode = mapCam != null ? mapCam.Mode.ToString() : "Auto";
            if (GUI.Button(new Rect(x + 76 * ui, y, 110 * ui, bh), "Map: " + mode, button) && mapCam != null)
                mapCam.Mode = (MapMode)(((int)mapCam.Mode + 1) % 3);
            if (GUI.Button(new Rect(x + 192 * ui, y, 50 * ui, bh), "View", showSettings ? buttonOn : button)) showSettings = !showSettings;
            if (GUI.Button(new Rect(x + 248 * ui, y, 60 * ui, bh), "Help", showHelp ? buttonOn : button)) showHelp = !showHelp;
            if (!showSettings) return;
            y += 36 * ui;
            GUI.Label(new Rect(x, y, 300 * ui, 22 * ui), $"Height exaggeration: {MapView.HeightScale:0.0}×", small);
            MapView.HeightScale = GUI.HorizontalSlider(new Rect(x, y + 24 * ui, 300 * ui, 18 * ui), MapView.HeightScale, 1f, 10f);
            y += 50 * ui;
            if (terrain == null) terrain = FindAnyObjectByType<TerrainRenderer>();
            var tr = terrain;
            if (tr != null) tr.CastShadows = GUI.Toggle(new Rect(x, y, 300 * ui, 22 * ui), tr.CastShadows, " Mountain shadows", small);
            y += 26 * ui;
            if (tr != null) GUI.Label(new Rect(x, y, 300 * ui, 22 * ui), $"Terrain patches drawn: {tr.PatchesDrawn}", small);
        }

        void DrawInspector()
        {
            if (!hoverValid) return;
            float x = hover.x, z = hover.z;
            float hM = world.HeightAt(x, z);
            float lake = world.LakeDepthAt(x, z);
            float lat = world.LatitudeAt(z);
            var sb = new System.Text.StringBuilder();
            sb.Append($"<b>{lat:0.0}°N</b>   {x:N0} km east, {z:N0} km north\n");
            if (hM < 0) sb.Append($"Sea, {-hM:N0} m deep\n");
            else if (lake > 0.5f) sb.Append($"Lake, surface {hM:N0} m, {lake:N0} m deep\n");
            else
            {
                sb.Append($"Elevation {hM:N0} m · slope {Mathf.Atan(world.SlopeAt(x, z)) * Mathf.Rad2Deg:0}°\n");
                sb.Append(BiomeInfo.Name(world.BiomeAt(x, z))).Append('\n');
            }
            float mean = world.MeanTemperatureAt(x, z), amp = world.SeasonalRangeAt(x, z);
            float now = clock != null ? world.TemperatureNow(x, z, clock.Clock.DayOfYearSmooth) : mean;
            sb.Append($"Now {now:0} °C · year average {mean:0} °C (winter {mean - amp:0}, summer {mean + amp:0})\n");
            if (hM >= 0) sb.Append($"Rainfall {world.PrecipitationAt(x, z):N0} mm a year");
            var content = new GUIContent(sb.ToString());
            float w = 430 * ui, h = small.CalcHeight(content, w - 24 * ui) + 18 * ui;
            var r = new Rect(Screen.width - w - 8 * ui, Screen.height - h - 8 * ui, w, h);
            GUI.Box(r, GUIContent.none, panel); Panel(r);
            GUI.Label(new Rect(r.x + 12 * ui, r.y + 8 * ui, w - 24 * ui, h), content, small);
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
            var r = new Rect(10 * ui, Screen.height - 70 * ui - h2, w2, h2);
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
                "<b>Ruler</b>   M, then click two points: distance and travel time on foot, horse, courier, wagon, army\n\n" +
                "The world is 8,192 × 4,096 km (1 km heightmap). Watch the snow line move with the seasons.";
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
