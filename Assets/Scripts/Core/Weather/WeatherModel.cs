using System;
using System.Threading.Tasks;

namespace Simulation.Weather
{
    /// <summary>
    /// Hour-by-hour weather and day-by-day land surface for the whole world.
    ///  * Storms (<see cref="StormModel"/>) move across the map; every 6 hours they are rasterised and turned into
    ///    rain using the local climate, calibrated so long-run totals and the rainy season match the climate.
    ///  * Temperature = climate + season + passing fronts + slow wobble + day/night cycle (local solar time).
    ///  * Each 16 km land cell keeps a snowpack, soil moisture (rain in, evaporation out, runoff when full),
    ///    30-day rain vs normal, pasture growth and a grain field (<see cref="CropModel"/>).
    /// </summary>
    public sealed class WeatherModel
    {
        public readonly WeatherInputs In;
        public readonly int GW, GH;            // land model grid (16 km cells)
        public readonly int SW, SH;            // storm raster grid (32 km cells), same as the calibration
        public readonly float CellW, CellH;
        readonly float[] sbar;                 // 12 × SW × SH long-term mean of (storm field)² per month
        /// <summary>
        /// Rain uses the storm field squared: light fringes of distant systems give nothing, storm cores give
        /// heavy rain. Calibrated against the long-term mean of S², so totals still match the climate.
        /// </summary>
        public const float Gamma = 2f;
        public readonly StormModel Storms;
        public readonly float[] StormRain, StormWarm;     // latest simulation raster (SW × SH)
        public readonly float[] VisRain, VisWarm;         // raster for "now" (visuals and queries)
        public double VisHour;

        // ---- per land-grid cell (GW × GH). Only cells with IsLand are simulated.
        public readonly bool[] IsLand;
        public readonly int[] Land;            // indices of land cells
        public readonly float[] Elev, TSea, TAmp, Ocean, PAnn, PCos, PSin, Monsoon, SoilCap, Aridity;
        public readonly byte[] BiomeId;
        public readonly float[] RowLat;
        readonly float[] sx, sz;               // storm-grid coordinates of each cell centre
        int[] li00; float[] lw00, lw10, lw01, lw11;   // bilinear taps into the storm grid, per land cell
        float[] cellSbar;                      // 12 × land cells: calibration at each land cell

        // ---- state
        public readonly float[] Snow;          // snow water equivalent, mm
        public readonly float[] Soil;          // plant-available soil water, mm
        public readonly float[] P30, P30Normal;// 30-day rain (exponentially weighted), mm
        public readonly float[] Pasture;       // 0..1 grass growth (≈ 2-week average)
        public readonly float[] Stress;        // 0..1 how thirsty the vegetation is (≈ 2-week average, growing season only)
        public readonly float[] DayTMean, DayTMin, DayTMax, DayRain, DaySnowfall, DayPet, DayAet;
        readonly float[] accRain, accWarm, accCloud;
        int accN;
        public readonly CropModel Crops;

        public long Hour { get; private set; }  // last processed clock hour
        double lastStormStep;                    // clock hour of the last storm step

        public static float SnowCover(float swe) => 1f - (float)Math.Exp(-swe / 12f);

        public WeatherModel(WeatherInputs inputs, byte[] biome, float[] sbarMonthly, int stormW, int stormH, int seed,
                            int gridW = 512, int gridH = 256)
        {
            In = inputs; GW = gridW; GH = gridH; SW = stormW; SH = stormH; sbar = sbarMonthly;
            CellW = In.WidthKm / GW; CellH = In.HeightKm / GH;
            Storms = new StormModel(In, seed);
            StormRain = new float[SW * SH]; StormWarm = new float[SW * SH];
            VisRain = new float[SW * SH]; VisWarm = new float[SW * SH];
            int n = GW * GH;
            IsLand = new bool[n];
            Elev = new float[n]; TSea = new float[n]; TAmp = new float[n]; Ocean = new float[n]; PAnn = new float[n];
            PCos = new float[n]; PSin = new float[n]; Monsoon = new float[n]; SoilCap = new float[n]; Aridity = new float[n];
            BiomeId = biome ?? new byte[n];
            RowLat = new float[GH];
            sx = new float[n]; sz = new float[n];
            Snow = new float[n]; Soil = new float[n]; P30 = new float[n]; P30Normal = new float[n]; Pasture = new float[n]; Stress = new float[n];
            DayTMean = new float[n]; DayTMin = new float[n]; DayTMax = new float[n]; DayRain = new float[n]; DaySnowfall = new float[n];
            DayPet = new float[n]; DayAet = new float[n];
            accRain = new float[n]; accWarm = new float[n]; accCloud = new float[n];
            Crops = new CropModel(n);

            int landCount = 0;
            for (int j = 0; j < GH; j++)
            {
                float z = (j + 0.5f) * CellH;
                RowLat[j] = In.Lat(z);
                for (int i = 0; i < GW; i++)
                {
                    int k = j * GW + i;
                    float x = (i + 0.5f) * CellW;
                    IsLand[k] = In.Land.Sample(x, z) >= 0.5f;
                    Elev[k] = Math.Max(0f, In.Elev.Sample(x, z));
                    TSea[k] = In.TSea.Sample(x, z);
                    TAmp[k] = In.TAmp.Sample(x, z);
                    Ocean[k] = In.Ocean != null ? In.Ocean.Sample(x, z) : 0.5f;
                    PAnn[k] = Math.Max(5f, In.PAnnual.Sample(x, z));
                    PCos[k] = In.PCos != null ? In.PCos.Sample(x, z) : 0f;
                    PSin[k] = In.PSin != null ? In.PSin.Sample(x, z) : 0f;
                    Monsoon[k] = In.Monsoon != null ? In.Monsoon.Sample(x, z) : 0f;
                    sx[k] = x / In.WidthKm * SW - 0.5f;
                    sz[k] = z / In.HeightKm * SH - 0.5f;
                    if (IsLand[k]) landCount++;
                }
            }
            Land = new int[landCount];
            int li = 0;
            for (int k = 0; k < n; k++)
            {
                if (!IsLand[k]) continue;
                Land[li++] = k;
                float tMean = TSea[k] - 0.0065f * Elev[k];
                Aridity[k] = PAnn[k] / Math.Max(160f, 360f + 42f * tMean);
                var b = (Biome)BiomeId[k];
                SoilCap[k] = SoilCapacity(b);
                double a200 = 2 * Math.PI * 200 / 365.0;
                float summerRain = 1f + PCos[k] * (float)Math.Cos(a200) + PSin[k] * (float)Math.Sin(a200);
                Crops.Setup(k, tMean, TAmp[k], Aridity[k], Monsoon[k], summerRain, PAnn[k], Fertility(b));
                Soil[k] = SoilCap[k] * 0.6f;
            }
            PrecomputeTaps();
        }

        void PrecomputeTaps()
        {
            int n = Land.Length;
            li00 = new int[n]; lw00 = new float[n]; lw10 = new float[n]; lw01 = new float[n]; lw11 = new float[n];
            cellSbar = new float[12 * n];
            for (int li = 0; li < n; li++)
            {
                int k = Land[li];
                float fx = Math.Max(0, Math.Min(SW - 1.001f, sx[k])), fz = Math.Max(0, Math.Min(SH - 1.001f, sz[k]));
                int x0 = Math.Min(SW - 2, (int)fx), z0 = Math.Min(SH - 2, (int)fz);
                float tx = fx - x0, tz = fz - z0;
                li00[li] = z0 * SW + x0;
                lw00[li] = (1 - tx) * (1 - tz); lw10[li] = tx * (1 - tz); lw01[li] = (1 - tx) * tz; lw11[li] = tx * tz;
                for (int m = 0; m < 12; m++)
                {
                    int o = m * SW * SH + li00[li];
                    cellSbar[m * n + li] = Math.Max(1e-5f, sbar[o] * lw00[li] + sbar[o + 1] * lw10[li] + sbar[o + SW] * lw01[li] + sbar[o + SW + 1] * lw11[li]);
                }
            }
        }

        float Tap(float[] f, int li) { int o = li00[li]; return f[o] * lw00[li] + f[o + 1] * lw10[li] + f[o + SW] * lw01[li] + f[o + SW + 1] * lw11[li]; }

        public static float SoilCapacity(Biome b) => b switch
        {
            Biome.Grassland => 160f, Biome.Steppe => 140f, Biome.TemperateForest => 150f, Biome.BorealForest => 110f,
            Biome.TemperateRainforest => 160f, Biome.Mediterranean => 110f, Biome.Desert => 50f, Biome.Savanna => 120f,
            Biome.SubtropicalForest => 150f, Biome.Wetland => 220f, Biome.Tundra => 80f, Biome.Alpine => 60f,
            Biome.Glacier => 20f, Biome.Beach => 40f, _ => 120f
        };

        public static float Fertility(Biome b) => b switch
        {
            Biome.Grassland => 1.15f, Biome.Steppe => 1.1f, Biome.TemperateForest => 1.0f, Biome.BorealForest => 0.7f,
            Biome.TemperateRainforest => 0.85f, Biome.Mediterranean => 0.9f, Biome.Desert => 0.45f, Biome.Savanna => 0.85f,
            Biome.SubtropicalForest => 0.95f, Biome.Wetland => 0.8f, Biome.Tundra => 0.3f, Biome.Alpine => 0.4f,
            Biome.Glacier => 0f, Biome.Beach => 0.4f, _ => 0.9f
        };

        // ================================================================= time

        public static int Year(long hour) => (int)(hour / WorldClock.HoursPerYear) + 1;
        public static int DayOfYear(long hour) => (int)(hour % WorldClock.HoursPerYear / 24);

        /// <summary>Prepare the model so the world starts in a natural state at startHour.</summary>
        public void Initialise(long startHour)
        {
            Hour = startHour;
            // one year of average weather settles snowpack, soil water and the growing crops
            long d0 = startHour / 24 - 365;
            for (long d = d0; d < startHour / 24; d++) DailyStep(d, climatological: true);
            // storms already on the map
            for (int k = 0; k < 40; k++) Storms.Step(6f, DayOfYear(startHour - (40 - k) * 6));
            lastStormStep = startHour - startHour % 6;
            Stamp(StormRain, StormWarm, 0f);
            Array.Copy(StormRain, VisRain, VisRain.Length); Array.Copy(StormWarm, VisWarm, VisWarm.Length);
            VisHour = startHour;
        }

        /// <summary>Advance by one clock hour (call for every hour, in order).</summary>
        public void StepHour(long newHour)
        {
            Hour = newHour;
            if (newHour % 6 == 0)
            {
                Storms.Step(6f, DayOfYear(newHour));
                lastStormStep = newHour;
                Stamp(StormRain, StormWarm, 0f);
                Accumulate(newHour);
            }
            if (newHour % 24 == 0) DailyStep(newHour / 24 - 1, climatological: false);
        }

        void Stamp(float[] rain, float[] warm, float offset) => Storms.Stamp(rain, warm, SW, SH, offset, (float)((lastStormStep + offset) % 24));

        /// <summary>Raster the storms for an in-between moment (for clouds and the inspector).</summary>
        public void StampVisual(double clockHour)
        {
            float off = (float)Math.Max(0, Math.Min(6, clockHour - lastStormStep));
            Storms.Stamp(VisRain, VisWarm, SW, SH, off, (float)(clockHour % 24));
            VisHour = clockHour;
        }

        // ================================================================= storm field → rain

        /// <summary>Calibration value (mean S²) at storm-grid coordinates for a day of the year.</summary>
        public float SbarAt(float fx, float fz, float dayOfYear)
        {
            float m = (dayOfYear - 15.2f) / 30.42f;
            int m0 = (int)Math.Floor(m); float t = m - m0;
            m0 = ((m0 % 12) + 12) % 12; int m1 = (m0 + 1) % 12;
            return Lerp(Bilinear(sbar, m0 * SW * SH, fx, fz), Bilinear(sbar, m1 * SW * SH, fx, fz), t);
        }

        float Bilinear(float[] a, int off, float fx, float fz)
        {
            int x0 = (int)Math.Floor(fx), z0 = (int)Math.Floor(fz);
            float tx = fx - x0, tz = fz - z0;
            int x1 = Math.Min(SW - 1, Math.Max(0, x0 + 1)), z1 = Math.Min(SH - 1, Math.Max(0, z0 + 1));
            x0 = Math.Min(SW - 1, Math.Max(0, x0)); z0 = Math.Min(SH - 1, Math.Max(0, z0));
            float A = a[off + z0 * SW + x0], B = a[off + z0 * SW + x1], C = a[off + z1 * SW + x0], D = a[off + z1 * SW + x1];
            return Lerp(Lerp(A, B, tx), Lerp(C, D, tx), tz);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        float ClimateRainDay(int k, float doy)
        {
            double a = 2 * Math.PI * doy / 365.0;
            return PAnn[k] / 365f * Math.Max(0.05f, 1f + PCos[k] * (float)Math.Cos(a) + PSin[k] * (float)Math.Sin(a));
        }

        void Accumulate(long hour)
        {
            float doy = DayOfYear(hour) + (hour % 24) / 24f;
            double a = 2 * Math.PI * doy / 365.0;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
            float m = (doy - 15.2f) / 30.42f;
            int m0 = (int)Math.Floor(m); float mt = m - m0;
            m0 = ((m0 % 12) + 12) % 12; int m1 = (m0 + 1) % 12;
            int n = Land.Length;
            Parallel.For(0, n, li =>
            {
                int k = Land[li];
                float s = Tap(StormRain, li);
                float sb = cellSbar[m0 * n + li] + (cellSbar[m1 * n + li] - cellSbar[m0 * n + li]) * mt;
                float r = Math.Min(30f, s * s / sb);
                float clim = PAnn[k] / 365f * Math.Max(0.05f, 1f + PCos[k] * ca + PSin[k] * sa);
                accRain[k] += clim * 0.25f * r;
                accWarm[k] += Tap(StormWarm, li);
                accCloud[k] += 1f - (float)Math.Exp(-1.1f * (float)Math.Sqrt(r));
            });
            accN++;
        }

        // ================================================================= the day's weather on the land

        public float SummerFactor(float doy) => StormModel.Summer(doy);

        void DailyStep(long day, bool climatological)
        {
            int doy = (int)(((day % 365) + 365) % 365);
            int year = (int)Math.Floor(day / 365.0) + 1;
            float doyM = doy + 0.5f;
            float sf = WorldClock.SeasonalFactor(doyM);
            float su = 0.5f + 0.5f * sf;
            float synAmp = 2.2f + 2.3f * (1f - su);
            float n = Math.Max(1, accN);
            const float k30 = 0.9672f; // exp(-1/30)
            const float k14 = 0.9311f; // exp(-1/14)
            var ra = new float[GH];
            for (int j = 0; j < GH; j++) ra[j] = Solar.Ra(RowLat[j], doyM);
            Parallel.For(0, Land.Length, li =>
            {
                int k = Land[li];
                int row = k / GW, col = k % GW;
                float x = (col + 0.5f) * CellW, z = (row + 0.5f) * CellH;
                float pClim = ClimateRainDay(k, doyM);
                float rain, cloud, warm;
                if (climatological) { rain = pClim; cloud = 0.45f; warm = 0f; }
                else { rain = accRain[k]; cloud = accCloud[k] / n; warm = accWarm[k] / n; }
                accRain[k] = 0; accWarm[k] = 0; accCloud[k] = 0;

                float wobble = climatological ? 0f : 1.6f * Noise3.Value(x / 900f, z / 900f, day / 5f);
                float tMean = TSea[k] - 0.0065f * Elev[k] + TAmp[k] * sf + warm * synAmp + wobble;
                float dtr = (7f + 6f * (1f - Ocean[k]) + 6f * Clamp01(1f - Aridity[k])) * (1f - 0.5f * cloud);
                float tMax = tMean + dtr * 0.5f, tMin = tMean - dtr * 0.5f;

                // ---- precipitation: snow or rain
                float fs = Clamp01((1f - tMean) / 2.5f);
                float snowfall = rain * fs, liquid = rain - snowfall;
                float swe = Snow[k] + snowfall;
                float melt = 0f;
                if (swe > 0)
                {
                    var bk = (Biome)BiomeId[k];
                    float ddf = bk == Biome.BorealForest || bk == Biome.TemperateForest || bk == Biome.TemperateRainforest ? 2.2f : 3.2f; // mm/°C/day (shade slows melt)
                    melt = ddf * Math.Max(0f, 0.5f * (tMean + tMax)) + 0.0125f * liquid * Math.Max(0f, tMean);
                    melt = Math.Min(swe, melt + 0.15f);          // + a little sublimation
                    swe -= melt;
                }
                Snow[k] = swe;

                // ---- evaporation (Hargreaves), damped by snow cover and frozen ground
                float pet = Solar.Hargreaves(ra[row], tMean, tMax, tMin) * Smooth(-2f, 3f, tMean);
                if (swe > 3f) pet *= 0.15f;
                float cap = SoilCap[k];
                float w = Soil[k];
                float inflow = liquid + melt;
                float infil = tMean < -2f ? inflow * 0.3f : inflow;   // frozen soil sheds water
                float aet = pet * Math.Min(1f, w / (0.6f * cap));
                w = w + infil - aet;
                if (w > cap) w = cap;
                if (w < 0) w = 0;
                Soil[k] = w;

                P30[k] = P30[k] * k30 + rain;
                P30Normal[k] = P30Normal[k] * k30 + pClim;
                float water = pet > 0.5f ? Math.Min(1f, aet / pet) : Math.Min(1f, w / (0.5f * cap));
                float warmF = Smooth(2f, 10f, tMean);
                float growth = warmF * (1f - Smooth(30f, 38f, tMax)) * water;
                Pasture[k] = Pasture[k] * k14 + growth * (1f - k14);
                Stress[k] = Stress[k] * k14 + (1f - water) * warmF * (1f - k14);

                DayTMean[k] = tMean; DayTMin[k] = tMin; DayTMax[k] = tMax;
                DayRain[k] = rain; DaySnowfall[k] = snowfall; DayPet[k] = pet; DayAet[k] = aet;

                Crops.Daily(k, year, doy, tMean, tMin, tMax, rain, pet, aet, w / cap, swe);
            });
            accN = 0;
        }

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        // ================================================================= queries

        public int CellAt(float x, float z)
        {
            int i = Math.Max(0, Math.Min(GW - 1, (int)(x / CellW)));
            int j = Math.Max(0, Math.Min(GH - 1, (int)(z / CellH)));
            return j * GW + i;
        }

        public struct Now
        {
            public float Temp, RainRate, Cloud, WindSpeed, WindDir; public bool Snowing; public float LocalHour, DayLength;
        }

        /// <summary>Weather at a place right now (uses the latest visual raster).</summary>
        public Now WeatherNow(float x, float z, double clockHour)
        {
            int k = CellAt(x, z);
            float doy = (float)(clockHour % WorldClock.HoursPerYear / 24.0);
            float fx = x / In.WidthKm * SW - 0.5f, fz = z / In.HeightKm * SH - 0.5f;
            float s = Bilinear(VisRain, 0, fx, fz);
            float ratio = Math.Min(30f, s * s / Math.Max(1e-5f, SbarAt(fx, fz, doy)));
            float pa = In.PAnnual.Sample(x, z);
            double a = 2 * Math.PI * doy / 365.0;
            float pDay = pa / 365f * Math.Max(0.05f, 1f + In.PCos.Sample(x, z) * (float)Math.Cos(a) + In.PSin.Sample(x, z) * (float)Math.Sin(a));
            var w = new Now();
            w.RainRate = pDay / 24f * ratio;
            w.Cloud = Clamp01(1f - (float)Math.Exp(-1.1f * (float)Math.Sqrt(ratio)));
            float lh = In.LocalHour(x, (float)(clockHour % 24));
            w.LocalHour = lh;
            float lat = In.Lat(z);
            w.DayLength = Solar.DayLength(lat, doy);
            // temperature: today's mean (land) or climate (sea) + day/night swing
            float tMean, dtr;
            if (IsLand[k] && DayTMax[k] > DayTMin[k]) { tMean = DayTMean[k]; dtr = DayTMax[k] - DayTMin[k]; }
            else { tMean = In.TSea.Sample(x, z) + In.TAmp.Sample(x, z) * WorldClock.SeasonalFactor(doy); dtr = 4f; }
            float warmNow = Bilinear(VisWarm, 0, fx, fz);
            w.Temp = tMean + 0.5f * dtr * (float)Math.Cos(2 * Math.PI * (lh - 15f) / 24f) + 0.6f * warmNow;
            w.Snowing = w.RainRate > 0.05f && w.Temp < 0.8f;
            // wind: prevailing belt + a stronger blow under storms
            bool west = lat >= 36f;
            w.WindDir = west ? 270f : 90f;          // direction the wind comes FROM, degrees (270 = west)
            w.WindSpeed = 12f + 25f * Clamp01((float)Math.Sqrt(ratio) / 3f) + 6f * Ocean[k];
            return w;
        }
    }
}
