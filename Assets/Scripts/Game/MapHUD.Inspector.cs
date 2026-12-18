using System.Text;
using Simulation.Weather;
using Simulation.Economy;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    public sealed partial class MapHUD
    {
        MapSettlement? selection;
        Vector2 location;
        enum Detail { Overview, People, Prices, Land }
        static readonly string[] DetailNames = { "Overview", "People", "Prices", "Land" };
        Detail detail;
        string notes;
        float readAt;

        void Inspect(MapSettlement s, bool centre)
        {
            StartInspect();
            selection = s;
            location = new Vector2(s.X, s.Z);
            readAt = 0;
            detail = Detail.Overview;
            if (centre) mapCam.LookAt(location, 44);
        }

        void InspectLand(Vector2 p)
        {
            StartInspect();
            selection = null;
            location = p;
            readAt = 0;
            detail = Detail.Land;
        }

        string TerrainName(float x, float z)
        {
            if (world.HeightAt(x, z) < 0) return "Sea";
            if (world.LakeDepthAt(x, z) > 0.5f) return "Lake";
            return BiomeInfo.Name(world.BiomeAt(x, z));
        }

        string SelectedTitle() => selection?.Name ?? TerrainName(location.x, location.y);

        void DrawHover()
        {
            if (!FitsLeft || W < 920) return;
            var r = new Rect(W - Pad - 380, H - Pad - 62, 380, 62);
            string line, info;
            if (underPointer is MapSettlement s)
            {
                line = s.Name + "   ·   " + SettlementLayer.TierWord(s);
                info = $"{s.Population:N0} people   /   Click to inspect";
            }
            else if (hoverValid)
            {
                float x = hover.x, z = hover.z;
                var ws = WeatherSystem.Instance;
                float temp = ws != null && ws.Ready ? ws.Model.WeatherNow(x, z, clock.Clock.SmoothHour).Temp : world.MeanTemperatureAt(x,z);
                line = $"{TerrainName(x,z)}   ·   {temp:0} °C";
                info = $"{world.LatitudeAt(z):0.0}°N   ·   {world.HeightAt(x,z):N0} m   /   Click to inspect";
            }
            else
            {
                line = "Explore the world";
                info = "Select a place on the map or press F to find one.";
            }
            // The readout never captures map clicks. Move it away from the cursor.
            if (r.Contains(Event.current.mousePosition)) r.y -= r.height + 8;
            Panel(r);
            Icon(Glyph.Pin, r.x + 27, r.center.y, 22, Gold);
            Label(new Rect(r.x + 50, r.y + 8, 320, 24), line, strong, Paper);
            Label(new Rect(r.x + 50, r.y + 31, 320, 22), info, sub, Mist);
        }

        void DrawMarker()
        {
            Vector3 s = mapCam.Cam.WorldToScreenPoint(new Vector3(location.x, world.DisplayY(location.x, location.y), location.y));
            if (s.z <= 0) return;
            var p = new Vector2(s.x, Screen.height - s.y) / Scale;
            float y = p.y - (selection.HasValue ? 12 : 0);
            float halfHeight = selection.HasValue ? 14 : 20;
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                Vector2 a = new Vector2(p.x + 20 * i, y + halfHeight * j);
                Vector2 b = a - new Vector2(8 * i, 0), c = a - new Vector2(0, 8 * j);
                Line(a, b, 5, Deep); Line(a, c, 5, Deep);
                Line(a, b, 3, Gold); Line(a, c, 3, Gold);
            }
        }

        // MapList is sorted by persistent settlement ID and excludes expired ruins.
        void RefreshSelection()
        {
            var list = SettlementSystem.Instance?.MapList;
            if (!(selection is MapSettlement old) || list == null) return;
            int lo = 0, hi = list.Count - 1;
            while (lo <= hi)
            {
                int index = (lo + hi) / 2;
                var s = list[index];
                if (s.Id < old.Id) lo = index + 1;
                else if (s.Id > old.Id) hi = index - 1;
                else { selection = s; location = new Vector2(s.X, s.Z); return; }
            }
            selection = null;
            detail = Detail.Land;
        }

        void DrawInspector(Rect r)
        {
            if (Time.unscaledTime >= readAt)
            {
                RefreshSelection();
                if (!selection.HasValue || detail == Detail.Land)
                    notes = DescribeLand(location.x, location.y).Trim().Replace("\n","\n\n");
                else if (detail == Detail.People) notes = DescribePeople(selection.Value);
                else if (detail == Detail.Overview)
                {
                    var placeInfo = selection.Value;
                    string record = SettlementLayer.Describe(placeInfo).Trim();
                    string realm = SettlementSystem.Instance.Sim.RealmLines(placeInfo.Id, clock.Clock.Year);
                    // Surface the political record before the longer cultural history.
                    if (realm.Length > 0 && record.Contains(realm))
                        record = "<color=#f4cb7f>" + realm + "</color>\n" + record.Replace(realm, "").Replace("\n\n", "\n").Trim();
                    notes = record.Replace("\n", "\n\n");
                }
                readAt = Time.unscaledTime + 0.25f;
            }
            float y = r.y;
            bool back = returnTo != Pane.None;
            if (back && Button(new Rect(r.x,y,138,32), returnTo == Pane.Places ? "Back to places" : "Back to history"))
            {
                Back();
                return;
            }
            if (Button(new Rect(r.x + (back ? 146 : 0), y, r.width - (back ? 146 : 0), 32), "Centre on map"))
                mapCam.LookAt(location, selection.HasValue ? 44 : 120);
            y += 44;
            if (selection is MapSettlement place)
            {
                float w = (r.width + 4) / DetailNames.Length;
                for (int i = 0; i < DetailNames.Length; i++)
                {
                    if (!Button(new Rect(r.x + w * i,y,w - 4,34), DetailNames[i], (int)detail == i)) continue;
                    detail = (Detail)i;
                    readAt = 0;
                    scroll = Vector2.zero;
                    return;
                }
                y += 47;
                if (detail == Detail.Prices)
                {
                    DrawPrices(new Rect(r.x, y, r.width, r.yMax - y), place);
                    return;
                }
                if (detail == Detail.Overview)
                {
                    bool hungry = (place.Flags & Simulation.Settlements.SFlags.Starving) != 0;
                    Label(new Rect(r.x, y, r.width, 22), Role(place).ToUpperInvariant() + (hungry ? "    /    FOOD SHORTAGE" : ""), caption, hungry ? Warning : Gold);
                    y += 29;
                    if ((place.Flags & SFlags.Ruin) == 0 && place.Camp != CampKind.NomadClan && r.yMax - y > 210)
                    {
                        var sim = SettlementSystem.Instance.Sim;
                        int id = place.Id;
                        float need = sim.Pop.NeedKgDay[id] * 30.4f;
                        float width = r.width / 3;
                        Fill(new Rect(r.x, y, r.width, 55), Surface, 5);
                        void Stat(int i, string name, string value)
                        {
                            float x = r.x + width * i + 10;
                            Label(new Rect(x, y + 5, width - 10, 18), name, caption, Mist);
                            Label(new Rect(x, y + 22, width - 10, 26), value, strong, Paper);
                        }
                        Stat(0, "PEOPLE", $"{sim.Pop.Pop[id]:N0}");
                        Stat(1, "GRAIN", need > 0 ? $"{sim.St.FoodKg[id] / need:0.0} mo" : "—");
                        Stat(2, "LAND TAKEN", $"{100 * sim.St.LandRatio[id]:0}%");
                        y += 68;
                    }
                }
            }
            ScrollText(new Rect(r.x, y, r.width, r.yMax - y), notes);
        }

        static string Role(MapSettlement place)
        {
            var sim = SettlementSystem.Instance?.Sim;
            if (sim != null && (place.Flags & SFlags.Ruin) == 0 && sim.IsCapital(place.Id))
                return SettlementLayer.TierWord(place) + "   ·   Capital";
            return SettlementLayer.TierWord(place);
        }

        string DescribePeople(MapSettlement place)
        {
            var sim = SettlementSystem.Instance.Sim;
            int id = place.Id;
            var people = sim.CultureOf(id);
            if (!sim.CulturesReady || people == null || people.Hidden) return "No cultural record for this place.";
            var b = new StringBuilder();
            void Section(string title, string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                if (b.Length > 0) b.Append("\n\n");
                b.Append("<color=#f4cb7f><b>").Append(title).Append("</b></color>\n").Append(value);
            }
            Section(people.Name, sim.CultureLine(id) + "\n" + sim.CultureSummary(people.Id));
            var language = sim.LanguageOf(id);
            if (language != null) Section("Language", language.Name + "\n" + sim.NameLine(id));
            Section("Banner", people.Banner);
            Section("Beliefs", sim.FaithLine(sim.St.Faith[id]));
            var customs = new StringBuilder();
            foreach (int custom in people.AllCustoms())
            {
                if (customs.Length > 0) customs.Append("\n");
                customs.Append("• ").Append(people.CustomText(custom));
            }
            Section("Customs", customs.ToString());
            Section("Legends", sim.LegendLine(people.Id));
            return b.ToString();
        }

        void DrawPrices(Rect view, MapSettlement s)
        {
            var sim = SettlementSystem.Instance.Sim;
            int m = sim.MarketFor(s.Id);
            if (m < 0 || !sim.St.Alive[s.Id] || !sim.St.Alive[m] || s.Camp == CampKind.NomadClan)
            {
                ScrollText(view, "No current market prices for this place.");
                return;
            }
            float width = view.width - 20;
            float y = 76;
            void Row(string name, float price, float multiple, bool available)
            {
                Fill(new Rect(0, y, width, 1), Rule);
                Label(new Rect(2, y, 115, 34), name, body, Paper);
                if (available)
                {
                    Label(new Rect(120, y, 100, 34), $"{price:N2} d", body, Paper);
                    var colour = multiple >= 1.5f ? Warning : multiple <= 0.67f ? Mint : Mist;
                    Label(new Rect(width - 78, y, 78, 34), $"×{multiple:0.00}", strong, colour);
                }
                else Label(new Rect(120, y, width-120, 34), "Unavailable", body, Warning);
                y += 34;
            }

            int rows = 1;
            for (int g = 0; g < Goods.Count; g++)
                if (sim.PriceAt(m,(Good)g) > 0) rows++;
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, width, 76 + rows * 34 + 102));
            Label(new Rect(0, 0, width, 32), "Market   /   " + sim.St.Name[m], strong, Gold);
            Label(new Rect(2, 42, 110, 26), "GOODS", caption, Mist);
            Label(new Rect(120, 42, 100, 26), "PRICE", caption, Mist);
            Label(new Rect(width - 78, 42, 78, 26), "VS USUAL", caption, Mist);
            float grain = sim.St.GrainPrice[m] > 0 ? sim.St.GrainPrice[m] : 1;
            Row("Grain / kg", grain * Goods.GrainD, grain, true);
            for (int g = 0; g < Goods.Count; g++)
            {
                float price = sim.PriceAt(m, (Good)g);
                if (price <= 0) continue;
                int index = m * Goods.Count + g;
                Row(Goods.Name[g], price, price / Goods.Value[g], index < sim.OnHand.Length && sim.OnHand[index] >= 0.5f);
            }
            Label(new Rect(0, y + 10, width, 90), "Prices in pennies (d). Grain is sold by the kilogram. Other prices cover one household’s annual supply. ×1.00 is the usual price.", paragraph, Mist);
            GUI.EndScrollView();
        }

        void ScrollText(Rect view, string text)
        {
            float w = view.width - 20;
            float height = paragraph.CalcHeight(new GUIContent(text), w) + 8;
            var content = new Rect(0, 0, w, height);
            scroll = GUI.BeginScrollView(view, scroll, content);
            Label(content, text, paragraph, Paper);
            GUI.EndScrollView();
        }

        string DescribeLand(float x, float z)
        {
            float hM = world.HeightAt(x, z);
            float lake = world.LakeDepthAt(x, z);
            float lat = world.LatitudeAt(z);
            var sb = new StringBuilder();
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
            sb.Append($"<color=#e1c791>Climate: year average {mean:0} °C (winter {mean - amp:0}, summer {mean + amp:0})");
            if (hM >= 0) sb.Append($", {world.PrecipitationAt(x, z):N0} mm of rain a year");
            sb.Append("</color>");
            return sb.ToString();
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
    }
}
