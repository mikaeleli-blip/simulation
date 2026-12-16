using Simulation;
using Simulation.Weather;

namespace WorldGen;

/// <summary>
/// Runs the game's own storm model (shared source from Assets/Scripts/Core/Weather) for several years to learn the
/// long-term mean storm field per month, which the game uses to turn storms into the right amount of rain.
/// Also runs the full weather + crop model for a few years and prints a sanity report.
/// </summary>
public static class WeatherCalib
{
    public const int SW = 256, SH = 128;

    static float[] ReadF(string dir, string name, int n)
    {
        var b = File.ReadAllBytes(Path.Combine(dir, name));
        var f = new float[n];
        Buffer.BlockCopy(b, 0, f, 0, Math.Min(b.Length, n * 4));
        return f;
    }

    /// <summary>Weather inputs from the exported world (all rows south-first).</summary>
    public static WeatherInputs Inputs(string outDir)
    {
        string sa = Path.Combine(outDir, "StreamingAssets", "World");
        int cw = 1024, ch = 512;
        float W = Cfg.W, H = Cfg.H;
        var inp = new WeatherInputs { WidthKm = W, HeightKm = H, LatSouth = Cfg.LatSouth, LatNorth = Cfg.LatNorth };
        inp.PAnnual = new Field(cw, ch, W, H, ReadF(sa, "climate_precip.f32", cw * ch));
        inp.TSea = new Field(cw, ch, W, H, ReadF(sa, "climate_tsea.f32", cw * ch));
        inp.TAmp = new Field(cw, ch, W, H, ReadF(sa, "climate_tamp.f32", cw * ch));
        inp.Ocean = new Field(cw, ch, W, H, ReadF(sa, "climate_ocean.f32", cw * ch));
        inp.Monsoon = new Field(cw, ch, W, H, ReadF(sa, "climate_monsoon.f32", cw * ch));
        inp.PCos = new Field(cw, ch, W, H, ReadF(sa, "climate_pcos.f32", cw * ch));
        inp.PSin = new Field(cw, ch, W, H, ReadF(sa, "climate_psin.f32", cw * ch));
        // land fraction + mean land elevation from the 16-bit heightmap (same code as the game)
        var hts = new ushort[Cfg.W * Cfg.H];
        for (int b = 0; b < 4; b++)
        {
            var part = File.ReadAllBytes(Path.Combine(sa, $"height_{b}.r16"));
            Buffer.BlockCopy(part, 0, hts, b * part.Length, part.Length);
        }
        WorldGrids.LandAndElevation(hts, Cfg.W, Cfg.H, Cfg.MinH, Cfg.MaxH, null, cw, ch, out var land, out var elev);
        inp.Land = new Field(cw, ch, W, H, land);
        inp.Elev = new Field(cw, ch, W, H, elev);
        return inp;
    }

    public static void Run(string outDir, int seed, int years = 8)
    {
        var inp = Inputs(outDir);
        Log.Info($"Weather calibration: {years} years of storms on a {SW}×{SH} grid");
        var storms = new StormModel(inp, seed + 77);
        var rain = new float[SW * SH];
        var sum = new double[12 * SW * SH];
        var cnt = new int[12];
        for (int k = 0; k < 80; k++) storms.Step(6f, (k * 6f / 24f) % 365f);
        long steps = years * 365L * 4;
        for (long s = 0; s < steps; s++)
        {
            long hour = s * 6;
            float doy = (hour / 24f) % 365f;
            storms.Step(6f, doy);
            storms.Stamp(rain, null, SW, SH, 0f, hour % 24);
            int m = Math.Min(11, (int)(doy / 30.42f));
            int off = m * SW * SH;
            for (int i = 0; i < rain.Length; i++) sum[off + i] += rain[i] * rain[i];   // mean of S² (WeatherModel.Gamma = 2)
            cnt[m]++;
        }
        var sbar = new float[12 * SW * SH];
        for (int m = 0; m < 12; m++)
        {
            var g = new Grid(SW, SH);
            for (int i = 0; i < SW * SH; i++) g.D[i] = (float)(sum[m * SW * SH + i] / Math.Max(1, cnt[m]));
            g = g.GaussBlur(1.5f);                          // remove sampling noise
            for (int i = 0; i < SW * SH; i++) sbar[m * SW * SH + i] = MathF.Max(1e-5f, g.D[i]);
        }
        var bytes = new byte[sbar.Length * 4];
        Buffer.BlockCopy(sbar, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(Path.Combine(outDir, "StreamingAssets", "World", "weather_sbar.f32"), bytes);
        Log.Info("  wrote weather_sbar.f32");
    }

    static byte[] BiomeGrid(string outDir, int gw, int gh) =>
        WorldGrids.BiomeMode(File.ReadAllBytes(Path.Combine(outDir, "StreamingAssets", "World", "biome.u8")), 4096, 2048, gw, gh);

    /// <summary>Run the full weather + land + crop model for a few years and print what it does.</summary>
    public static void Validate(string outDir, int seed, int years = 6)
    {
        var inp = Inputs(outDir);
        var sb = File.ReadAllBytes(Path.Combine(outDir, "StreamingAssets", "World", "weather_sbar.f32"));
        var sbar = new float[sb.Length / 4]; Buffer.BlockCopy(sb, 0, sbar, 0, sb.Length);
        var biome = BiomeGrid(outDir, 512, 256);
        var wm = new WeatherModel(inp, biome, sbar, SW, SH, seed);
        long start = (31 + 28 + 31) * 24 + 6;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        wm.Initialise(start);
        Log.Info($"Validation: {wm.Land.Length:N0} land cells; init {sw.ElapsedMilliseconds} ms");

        // sample places: (name, x, z)
        var places = new (string name, float x, float z)[]
        {
            ("Europe west (France-like)", 3800, 3000), ("Europe east (Poland-like)", 5200, 3100),
            ("Asia east (monsoon)", 6600, 2900), ("Far north", 5000, 3950),
            ("Desert edge (Tunis-like)", 4220, 2000), ("Sahara core", 4900, 1900),
            ("West continent", 1300, 2600), ("SW continent", 2153, 839)
        };
        int np = places.Length;
        var idx = places.Select(p => wm.CellAt(p.x, p.z)).ToArray();
        var monthRain = new double[np, 12]; var monthT = new double[np, 12]; var wetDays = new int[np]; var snowDays = new int[np];
        var maxSnow = new float[np];
        double landRain = 0; long hours = years * 365L * 24;
        sw.Restart();
        var yields = new List<(int year, float y, float pot, CropOutcome o, CropRegime r)>();
        var lastYear = new int[wm.Land.Length];
        for (long h = 1; h <= hours; h++)
        {
            wm.StepHour(start + h);
            if ((start + h) % 24 == 0)
            {
                int doy = WeatherModel.DayOfYear(start + h - 1);
                int m = Math.Min(11, (int)(doy / 30.42f));
                for (int p = 0; p < np; p++)
                {
                    int k = idx[p];
                    monthRain[p, m] += wm.DayRain[k]; monthT[p, m] += wm.DayTMean[k];
                    if (wm.DayRain[k] >= 1f) wetDays[p]++;
                    if (wm.Snow[k] > 10f) snowDays[p]++;
                    maxSnow[p] = Math.Max(maxSnow[p], wm.Snow[k]);
                }
                double s = 0; foreach (int k in wm.Land) s += wm.DayRain[k]; landRain += s / wm.Land.Length;
                for (int li = 0; li < wm.Land.Length; li++)
                {
                    int k = wm.Land[li];
                    if (wm.Crops.LastHarvestYear[k] != lastYear[li] && wm.Crops.LastHarvestYear[k] > 0)
                    {
                        lastYear[li] = wm.Crops.LastHarvestYear[k];
                        yields.Add((lastYear[li], wm.Crops.LastYield[k], wm.Crops.YieldPotential[k], wm.Crops.LastOutcome[k], wm.Crops.Regime[k]));
                    }
                }
            }
        }
        double secs = sw.Elapsed.TotalSeconds;
        Log.Info($"  simulated {years} years in {secs:F1} s ({years * 365 / secs:F0} days/s)");
        double climLand = 0; foreach (int k in wm.Land) climLand += wm.PAnn[k]; climLand /= wm.Land.Length;
        Log.Info($"  land rain: simulated {landRain / years:F0} mm/yr vs climate {climLand:F0} mm/yr");
        for (int p = 0; p < np; p++)
        {
            int k = idx[p];
            string ms = string.Join(" ", Enumerable.Range(0, 12).Select(m => $"{monthRain[p, m] / years,4:F0}"));
            string ts = string.Join(" ", Enumerable.Range(0, 12).Select(m => $"{monthT[p, m] / years / 30.4,4:F0}"));
            Log.Info($"  {places[p].name,-28} land={wm.IsLand[k]} clim {wm.PAnn[k],5:F0} mm | sim {Enumerable.Range(0, 12).Sum(m => monthRain[p, m]) / years,5:F0} mm, wet days {wetDays[p] / (float)years,3:F0}, snow days {snowDays[p] / (float)years,3:F0}, max SWE {maxSnow[p],4:F0}");
            Log.Info($"      rain/month {ms}");
            Log.Info($"      temp/month {ts}   crop: {CropModel.RegimeName(wm.Crops.Regime[k])}, normal {wm.Crops.NormalYield[k]:F2} t/ha");
        }
        foreach (var r in new[] { CropRegime.WinterGrain, CropRegime.SpringGrain, CropRegime.SummerGrain })
        {
            var ys = yields.Where(v => v.r == r && v.year > 1).ToList();
            if (ys.Count == 0) continue;
            var rel = ys.Select(v => v.y / Math.Max(0.01f, v.pot)).OrderBy(v => v).ToList();
            string outcomes = string.Join(", ", ys.GroupBy(v => v.o).OrderByDescending(g => g.Count()).Take(5).Select(g => $"{CropModel.OutcomeName(g.Key)} {100.0 * g.Count() / ys.Count:F0}%"));
            Log.Info($"  {r}: {ys.Count} harvests, mean {ys.Average(v => v.y):F2} t/ha, of potential p10 {rel[rel.Count / 10]:P0} median {rel[rel.Count / 2]:P0} p90 {rel[rel.Count * 9 / 10]:P0}");
            Log.Info($"      {outcomes}");
        }
    }
}
