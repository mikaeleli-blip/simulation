namespace WorldGen;

/// <summary>
/// Annual climate on a coarse grid: sea-level mean temperature, seasonal half-range, precipitation (mm/yr),
/// oceanicity. Cold north, warm south (67°N → 30°N), westerlies north of ~37°, easterly trades south of ~33°.
/// </summary>
public sealed class Climate
{
    public int W, H;
    public float Km;            // km per cell
    public Grid TSea;           // mean annual temperature reduced to sea level (°C)
    public Grid TAmp;           // seasonal half-range: summer = mean + amp, winter = mean - amp (°C)
    public Grid Precip;         // mm / year
    public Grid Ocean;          // 0..1 maritime influence
    public Grid Monsoon;        // 0..1 share of the rain brought by the summer monsoon
    public Grid MedWeight;      // 0..1 painted North-African/Mediterranean regime (winter rain)
    public Grid PCos, PSin;     // rainy season vector: rain factor = 1 + PCos·cos(2πd/365) + PSin·sin(2πd/365)

    public static Climate Build(Grid h, byte[] land8, int w, int hh, int seed, Grid desertMask = null)
    {
        var c = new Climate { W = w, H = hh, Km = (float)Cfg.W / w };
        float km = c.Km;
        int fac = Cfg.W / w;
        var nz = new Noise(seed + 55);
        // terrain + land mask at climate resolution
        var elev = h.Resample(w, hh);
        var isLand = new bool[w * hh];
        Parallel.For(0, hh, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int s = 0;
                for (int j = 0; j < fac; j++) for (int i = 0; i < fac; i++) s += land8[(y * fac + j) * Cfg.W + x * fac + i];
                isLand[y * w + x] = s * 2 >= fac * fac;
            }
        });
        var sea = new bool[w * hh];
        for (int i = 0; i < sea.Length; i++) sea[i] = !isLand[i];
        var distCoast = Edt.DistanceTo(sea, w, hh);

        // ---- wind-driven moisture + oceanicity sweep, row by row along the prevailing wind
        var P = new Grid(w, hh);
        var oc = new Grid(w, hh);
        var smooth = elev.GaussBlur(12f / km);       // orography seen by the weather (not every hill)
        // two sweeps: prevailing winds (westerlies / trades) and a summer monsoon blowing in from the east
        void Sweep(bool monsoon, Grid Pout, Grid ocOut)
        {
            Parallel.For(0, hh, y =>
            {
                float lat = Cfg.Latitude((y + 0.5f) * km);
                float wind = M.Smooth(33f, 39f, lat) * 2f - 1f;   // +1 from the west, -1 from the east
                bool fromWest = monsoon ? false : wind >= 0;
                float strength = MathF.Max(0.25f, MathF.Abs(wind));
                float tSea = SeaLevelT(lat);
                float qsat = MathF.Exp(0.06f * tSea);
                float q = qsat, o = 1f;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int k = 0; k < w; k++)
                    {
                        int x = fromWest ? k : w - 1 - k;
                        int xp = fromWest ? Math.Max(0, x - 1) : Math.Min(w - 1, x + 1);
                        int i = y * w + x;
                        if (!isLand[i])
                        {
                            q += (qsat - q) * 0.06f * km / 4f;
                            o += (1f - o) * 0.08f * km / 4f;
                            if (pass == 1) { Pout.D[i] = q * 0.5f; if (ocOut != null) ocOut.D[i] = o; }
                            continue;
                        }
                        float rise = MathF.Max(0f, smooth.D[i] - smooth.D[y * w + xp]) / km;
                        float rate = (0.0028f + 0.00012f * rise) * km / 4f;
                        rate = MathF.Min(rate, 0.6f);
                        float rain = q * rate;
                        q -= rain * 0.78f;
                        o *= MathF.Exp(-km / (650f * strength));
                        if (pass == 1) { Pout.D[i] = rain / (km / 4f) / 0.0056f; if (ocOut != null) ocOut.D[i] = o; }
                    }
                }
            });
        }
        Sweep(false, P, oc);
        var Pm = new Grid(w, hh);
        Sweep(true, Pm, null);
        for (int y = 0; y < hh; y++)
        {
            float lat = Cfg.Latitude((y + 0.5f) * km);
            float mw = 0.5f * M.Smooth(33f, 40f, lat) * (1f - M.Smooth(57f, 64f, lat));
            for (int x = 0; x < w; x++) P.D[y * w + x] += mw * Pm.D[y * w + x];
        }
        var mshare = new Grid(w, hh);
        for (int y = 0; y < hh; y++)
        {
            float lat = Cfg.Latitude((y + 0.5f) * km);
            float mw = 0.5f * M.Smooth(33f, 40f, lat) * (1f - M.Smooth(57f, 64f, lat));
            for (int x = 0; x < w; x++) { int i = y * w + x; mshare.D[i] = mw * Pm.D[i] / Math.Max(1e-4f, P.D[i]); }
        }
        c.Monsoon = mshare.GaussBlur(60f / km);
        c.MedWeight = new Grid(w, hh);
        // moisture also spreads north-south; every coast also gets some onshore (sea-breeze / monsoon) moisture
        P = P.GaussBlur(40f / km);
        for (int i = 0; i < P.D.Length; i++) if (isLand[i]) P.D[i] += 0.45f * MathF.Exp(-distCoast.D[i] * km / 250f);
        oc = oc.GaussBlur(60f / km);

        c.TSea = new Grid(w, hh); c.TAmp = new Grid(w, hh); c.Precip = new Grid(w, hh); c.Ocean = oc;
        Parallel.For(0, hh, y =>
        {
            float lat = Cfg.Latitude((y + 0.5f) * km);
            // storm track 42-60°N wetter, subtropical high 29-36°N dry
            float band = 1f + 0.35f * M.Smooth(40f, 48f, lat) * (1f - M.Smooth(58f, 66f, lat)) - 0.55f * (1f - M.Smooth(33f, 38.5f, lat));
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float X = x * km, Y = y * km;
                float o = oc.D[i];
                float cont = 1f - o;
                float t = SeaLevelT(lat);
                // maritime west coasts are mild (warm current), continental interiors colder at high latitude
                t += 2.4f * o * M.Smooth(42f, 60f, lat) - 2.2f * cont * M.Smooth(40f, 62f, lat) + 1.2f * cont * (1f - M.Smooth(32f, 40f, lat));
                t += 0.8f * nz.Fbm(X / 900f, Y / 900f, 3);
                c.TSea.D[i] = t;
                c.TAmp.D[i] = 3.5f + 0.16f * (lat - 30f) + 7.5f * cont;
                float p = P.D[i] * band * 820f;
                p *= 0.85f + 0.3f * M.Clamp01(0.5f + 0.5f * nz.Fbm(X / 600f + 9f, Y / 600f, 3));
                c.Precip.D[i] = MathF.Max(40f, p);
            }
        });
        if (desertMask != null) ApplyDesert(c, desertMask, isLand, distCoast);
        RainySeason(c);
        float pMax = 0, pSum = 0; int nl = 0;
        for (int i = 0; i < w * hh; i++) if (isLand[i]) { pSum += c.Precip.D[i]; nl++; pMax = MathF.Max(pMax, c.Precip.D[i]); }
        Log.Info($"Climate {w}x{hh}: land precip mean {pSum / nl:F0} mm, max {pMax:F0} mm");
        return c;
    }

    /// <summary>
    /// Sea-level annual mean by latitude. A mild world: 50°N feels like France/Poland (~12-14 °C before
    /// continentality), 56°N like northern China/Korea's edge (~10 °C), the far north (62-67°N) is frozen.
    /// </summary>
    public static float SeaLevelT(float lat)
    {
        float k = MathF.Max(0f, lat - 48f);
        return 21f - 0.36f * (lat - 30f) - 0.028f * k * k;
    }

    /// <summary>
    /// Hand-painted North-African-style desert (Tools/WorldGen/regions/desert.png): a dry, hot subtropical high
    /// sits over the region. Coasts get Tunis/Tripoli-like climate (~19 °C, 300-400 mm), the interior the
    /// Saharan extreme (~29 °C mean, ~10 mm). The great range to the north fences it off.
    /// </summary>
    /// <summary>
    /// When the rain falls. Mediterranean (and the painted desert's coasts): winter rain, dry summer. Continental
    /// interiors: summer thunderstorms. Monsoon coasts: a wet summer. Maritime west coasts: wettest in late autumn.
    /// </summary>
    static void RainySeason(Climate c)
    {
        int w = c.W, h = c.H; float km = c.Km;
        c.PCos = new Grid(w, h); c.PSin = new Grid(w, h);
        for (int y = 0; y < h; y++)
        {
            float lat = Cfg.Latitude((y + 0.5f) * km);
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float mon = c.Monsoon.D[i], oc = c.Ocean.D[i];
                float med = MathF.Max(c.MedWeight.D[i], M.Smooth(30f, 35f, lat) * (1f - M.Smooth(43f, 48f, lat)) * (1f - mon));
                float cont = (1f - oc) * M.Smooth(38f, 46f, lat) * (1f - med) * (1f - mon);
                float mar = oc * M.Smooth(42f, 52f, lat) * (1f - med) * (1f - mon);
                float vx = 0, vy = 0;
                void Add(float a, float peakDay) { double t = 2 * Math.PI * peakDay / 365.0; vx += a * (float)Math.Cos(t); vy += a * (float)Math.Sin(t); }
                Add(0.85f * med, 15f);      // mid-January
                Add(0.5f * cont, 190f);     // July thunderstorms
                Add(0.9f * mon, 200f);      // monsoon
                Add(0.25f * mar, 320f);     // November gales
                float amp = MathF.Sqrt(vx * vx + vy * vy);
                if (amp > 0.9f) { vx *= 0.9f / amp; vy *= 0.9f / amp; }
                c.PCos.D[i] = vx; c.PSin.D[i] = vy;
            }
        }
    }

    static void ApplyDesert(Climate c, Grid mask, bool[] isLand, Grid distCoast)
    {
        int w = c.W, h = c.H; float km = c.Km;
        var m = mask.Resample(w, h);
        var inside = new bool[w * h];
        var outside = new bool[w * h];
        for (int i = 0; i < w * h; i++) { inside[i] = m.D[i] > 0.5f && isLand[i]; outside[i] = !inside[i]; }
        var dIn = Edt.DistanceTo(outside, w, h);            // cells from the region edge / coast
        var soft = new Grid(w, h);
        for (int i = 0; i < w * h; i++) soft.D[i] = m.D[i] > 0.5f ? 1f : 0f;
        var wide = soft.GaussBlur(280f / km);                // the warm air mass reaches up to the great range
        soft = soft.GaussBlur(300f / km);                    // wide steppe / dry-woodland transition outside the line
        for (int i = 0; i < w * h; i++)
        {
            float rw = M.Smooth(0.02f, 0.5f, wide.D[i]);
            if (rw > 0)
            {
                if (c.TSea.D[i] < 15f) c.TSea.D[i] += (15f - c.TSea.D[i]) * 0.6f * rw;
                c.TAmp.D[i] = M.Lerp(c.TAmp.D[i], MathF.Min(c.TAmp.D[i], 9f), 0.6f * rw);
            }
            float r = M.Smooth(0.02f, 0.8f, soft.D[i]);
            if (r <= 0) continue;
            float core = M.Smooth(30f, 480f, dIn.D[i] * km);   // 0 at coasts/edge → 1 deep inside
            float pDes = M.Lerp(460f, 8f, MathF.Pow(core, 0.7f));
            float tDes = M.Lerp(19.5f, 29.5f, core);
            float aDes = M.Lerp(7.5f, 11.5f, core);
            c.Precip.D[i] = M.Lerp(c.Precip.D[i], pDes, r);
            c.TSea.D[i] = M.Lerp(c.TSea.D[i], tDes, r);
            c.TAmp.D[i] = M.Lerp(c.TAmp.D[i], aDes, r);
            c.Ocean.D[i] *= 1f - 0.6f * r * core;
            c.MedWeight.D[i] = r;
        }
        Log.Info("Climate: applied painted desert region");
    }
}
