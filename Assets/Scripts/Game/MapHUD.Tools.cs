using System.Collections.Generic;
using UnityEngine;

namespace Simulation.Map
{
    public sealed partial class MapHUD
    {
        int rulerStage;
        Vector2 rulerA, rulerB, lastComputedB;
        readonly List<string> rulerLines = new List<string>();
        static readonly TravelMode[] Modes = { TravelMode.Foot, TravelMode.Horse, TravelMode.Courier, TravelMode.Wagon, TravelMode.Army };

        bool Switch(Rect r, string name, bool on)
        {
            if (Hot(r)) Fill(r, Surface, 4);
            Label(new Rect(r.x + 4, r.y, r.width - 70, r.height), name, body, Paper);
            var track = new Rect(r.xMax - 52, r.center.y - 10, 46, 20);
            Fill(track, on ? Mint : Rule, 10);
            Fill(new Rect(track.x + (on ? 29 : 3), track.y + 3, 14, 14), on ? Deep : Paper, 7);
            return Hit(r) ? !on : on;
        }

        void DrawLayers(Rect r)
        {
            var ws = WeatherSystem.Instance;
            int count = WeatherSystem.OverlayNames.Length;
            float w = r.width - 20;
            scroll = GUI.BeginScrollView(r, scroll, new Rect(0, 0, w, 448));
            Label(new Rect(0,0,w,23), "WEATHER    /    O TO CYCLE", caption, Gold);
            GUI.enabled = ws != null && ws.Ready;
            for (int i = 0; i < count; i++)
            {
                var o = (WeatherOverlay)i;
                float half = (w - 6) / 2;
                var b = new Rect(i % 2 * (half + 6), 32 + i / 2 * 40, half, 34);
                if (Button(b, i == 0 ? "No overlay" : WeatherSystem.OverlayNames[i], ws != null && ws.Overlay == o))
                    ws.SetOverlay(o);
            }
            GUI.enabled = true;
            Label(new Rect(0,207,w,23), "MAP DETAILS", caption, Gold);
            var layer = SettlementLayer.Instance;
            if (layer != null)
            {
                layer.ShowIcons = Switch(new Rect(0,236,w,40), "Settlements", layer.ShowIcons);
                GUI.enabled = layer.ShowIcons;
                layer.ShowNames = Switch(new Rect(0,276,w,40), "Settlement names   ·   L", layer.ShowNames);
                GUI.enabled = true;
            }
            RoadLayer.ShowRoads = Switch(new Rect(0,316,w,40), "Roads and village lanes", RoadLayer.ShowRoads);
            RealmLayer.ShowRealms = Switch(new Rect(0,356,w,40), "Realms   ·   B", RealmLayer.ShowRealms);
            if (ws != null) ws.CloudsOn = Switch(new Rect(0,396,w,40), "Clouds and shadows   ·   C", ws.CloudsOn);
            GUI.EndScrollView();
        }

        void DrawView(Rect r)
        {
            float w = r.width - 20;
            scroll = GUI.BeginScrollView(r, scroll, new Rect(0, 0, w, 340));
            Label(new Rect(0,0,w,23), "MAP STYLE    /    P TO CYCLE", caption, Gold);
            for (int i = 0; i < 3; ++i)
            {
                float width = (w + 6) / 3;
                if (Button(new Rect(i * width, 31, width - 6, 35), ((MapMode)i).ToString(), mapCam.Mode == (MapMode)i))
                    mapCam.Mode = (MapMode)i;
            }
            Label(new Rect(0,76,w,44), "Auto switches to parchment as you zoom out.", paragraph, Mist);
            Label(new Rect(0,126,w,26), $"Mountain height   ·   {MapView.HeightScale:0.0}×", strong, Paper);
            MapView.HeightScale = GUI.HorizontalSlider(new Rect(0,160,w,19), MapView.HeightScale, 1, 10);
            if (terrain != null)
            {
                terrain.CastShadows = Switch(new Rect(0,186,w,38), "Mountain shadows", terrain.CastShadows);
                Label(new Rect(0,228,w,22), $"Terrain patches drawn   {terrain.PatchesDrawn:N0}", sub, Mist);
            }
            if (Button(new Rect(0,277,w/2-4,38), "North up   ·   R")) mapCam.Yaw = 0;
            if (Button(new Rect(w/2+4,277,w/2-4,38), "World   ·   Home")) mapCam.ShowWholeWorld();
            GUI.EndScrollView();
        }

        void DrawLegend()
        {
            var ws = WeatherSystem.Instance;
            var stops = WeatherSystem.Legend(ws.Overlay);
            if (stops == null) return;
            var r = Legend;
            Panel(r);
            Label(new Rect(r.x + 15, r.y + 5, r.width - 62, 26), WeatherSystem.LegendTitle(ws.Overlay), sub, Paper);
            var close = new Rect(r.xMax - 36, r.y + 2, 32, 30);
            Icon(Glyph.Close, close.center.x, close.center.y, 18, Hot(close) ? Gold : Mist);
            float x = r.x + 38, w = r.width - 76;
            // Piecewise-linear key: labels at equal intervals keep adjacent snow thresholds readable.
            float step = w / (stops.Length - 1);
            for (int i = 0; i < stops.Length; i++)
            {
                float left = x + i * step;
                if (i + 1 < stops.Length)
                {
                    for (int j = 0; j < 12; ++j)
                    {
                        Color c = Color.Lerp(stops[i].C, stops[i + 1].C, j / 12f);
                        c.a = Mathf.Max(c.a, 0.25f);
                        Fill(new Rect(left + step * j / 12, r.y + 35, step / 12 + 1, 9), c);
                    }
                }
                Label(new Rect(left - 40, r.y + 47, 80, 24), stops[i].Label, center, Paper);
            }
            if (Hit(close, "Clear overlay")) ws.SetOverlay(WeatherOverlay.None);
        }

        void DrawScaleBar()
        {
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.18f);
            if (!mapCam.ScreenGround(c - new Vector2(60, 0), out var a) || !mapCam.ScreenGround(c + new Vector2(60, 0), out var b)) return;
            float kmPerUnit = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / 120 * Scale;
            if (kmPerUnit <= 0) return;
            float target = 142 * kmPerUnit;
            float p = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(target)));
            float nice = target / p >= 5 ? 5*p : target / p >= 2 ? 2*p : p;
            float width = nice / kmPerUnit;
            float y = (HasLegend ? Legend.y : Totals.y) - 40;
            if (y < Top) return;
            var r = new Rect(Pad, y, width + 204, 31);
            Fill(r, Ink, 5);
            float x = r.x + 10;
            Fill(new Rect(x,y+15,width,2), Gold);
            for (int i = 0; i < 3; i++) Fill(new Rect(x + width*i/2,y+11,1,10), Gold);
            float days = nice / Travel.FootKmPerDay;
            string duration = days >= 1 ? $"{days:0.#} d" : days >= 0.125f ? $"{days * 8:0.#} h" : $"{Mathf.Max(1, Mathf.RoundToInt(days * 480))} min";
            string txt = nice >= 1 ? $"{nice:N0} km" : $"{nice * 1000:N0} m";
            Label(new Rect(x + width + 12,y,180,31), $"{txt}   ·   {duration} on foot", sub, Paper);
        }

        void DrawHelp(Rect r)
        {
            ScrollText(r,
                "<b>Explore</b>\nClick an icon for its people and food, or click land for climate, crops and resources. Select Centre on map to return to the pin.\n\n" +
                "<b>F</b>     Find a place or culture. Choose Realms to visit a ruler’s seat. Enter jumps to the first result. Escape leaves search, then closes the panel.\n\n" +
                "<b>Move</b>     WASD, arrows or right-drag. Hold Shift for faster keys.\n<b>Zoom</b>     Wheel towards the pointer, or + / -\n<b>Rotate</b>     Q / E or middle-drag\n<b>R</b>     North up     ·     <b>Home</b>     Whole world\n\n" +
                "<b>Time</b>     Space pauses and resumes.\n1   One hour per second\n2   Six hours per second\n3   One day per second\n4   One week per second\n5   One month per second\n\n" +
                "<b>Prices</b>     Inspect a market or village. Grain is priced in pennies (d) per kg. Goods are priced per household’s yearly supply. Orange means dear, green means cheap. The multiplier compares with usual prices.\n\n" +
                "<b>H</b>     Visit towns, famines, costly bread, outbreaks, raids and roads in the chronicle\n<b>M</b>     Measure between two points\n<b>P</b>     Cycle terrain and parchment views\n<b>O</b>     Cycle weather, Shift + O goes back\n<b>C</b>     Toggle clouds and shadows\n<b>B</b>     Toggle realm colours and borders\n<b>L</b>     Toggle settlement names\n<b>F1</b>     Toggle help    ·    <b>Esc</b>     Close panel");
        }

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
            rulerLines.Add("<i>Terrain estimates exclude road bonuses.</i>");
        }

        void DrawRuler(Rect r)
        {
            string instruction = rulerStage == 0 ? "Choose a starting point on the map." : rulerStage == 1 ? "Choose an endpoint to finish." : "Choose a new start to measure again.";
            Label(new Rect(r.x, r.y, r.width, 46), instruction, paragraph, Gold);
            ScrollText(new Rect(r.x, r.y + 49, r.width, r.height - 49), string.Join("\n\n", rulerLines));
        }

        void DrawMeasurement()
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
                    var g = new Vector2(s.x, Screen.height - s.y) / Scale;
                    if (prev.HasValue) Line(prev.Value, g, 3f, new Color(0.98f, 0.82f, 0.35f, 0.95f));
                    prev = g;
                }
            }
        }

        void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            var m = GUI.matrix;
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float len = Vector2.Distance(a, b);
            GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, ang), Vector3.one);
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, -width * 0.5f, len, width), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.matrix = m;
        }
    }
}
