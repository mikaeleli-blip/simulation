namespace WorldGen;

/// <summary>Builds the elevation model: tectonic uplift → stream-power erosion (coarse to fine) → 8K detail.</summary>
public static class Relief
{
    /// <summary>Uplift (U) and erodibility (K) fields at a given resolution.</summary>
    public static (Grid U, Grid K, bool[] outlet) Fields(int w, int h, Coast coast, SourceMap src, int seed)
    {
        float km = (float)Cfg.W / w;               // km per cell
        var nz = new Noise(seed + 7);
        int fac = Cfg.W / w;
        // land fraction at this resolution
        var landF = new Grid(w, h);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int s = 0;
                for (int j = 0; j < fac; j++) for (int i = 0; i < fac; i++) s += coast.Land[(y * fac + j) * Cfg.W + x * fac + i];
                landF.D[y * w + x] = s / (float)(fac * fac);
            }
        });
        var outlet = new bool[w * h];
        var landB = new bool[w * h];
        for (int i = 0; i < w * h; i++) { landB[i] = landF.D[i] >= 0.5f; outlet[i] = !landB[i]; }
        // land on the map border drains off the edge of the known world
        for (int x = 0; x < w; x++) { outlet[x] = true; outlet[(h - 1) * w + x] = true; }
        for (int y = 0; y < h; y++) { outlet[y * w] = true; outlet[y * w + w - 1] = true; }

        var sea = new bool[w * h];
        for (int i = 0; i < w * h; i++) sea[i] = !landB[i];
        var distCoast = Edt.DistanceTo(sea, w, h);   // cells

        // inked mountain ranges from the source map → broad uplift envelope
        var glyph = src.Glyph.Resample(w, h).GaussBlur(MathF.Max(1f, 9f / km));
        float gmax = 0; foreach (var v in glyph.D) gmax = MathF.Max(gmax, v);
        var broad = src.Glyph.Resample(w, h).GaussBlur(60f / km);   // foothills around the drawn ranges
        float bmax = 0; foreach (var v in broad.D) bmax = MathF.Max(bmax, v);
        var U = new Grid(w, h);
        var K = new Grid(w, h);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float X = (x + 0.5f) * km, Y = (y + 0.5f) * km;   // km
                float dc = distCoast.D[i] * km;
                // base continental uplift: low plains, gently varying
                float u = 0.016f * (0.5f + 1.0f * M.Clamp01(0.5f + 0.5f * nz.Fbm(X / 900f, Y / 900f, 3)));
                // uplands / plateaus
                // scattered uplands (Massif Central / Mittelgebirge-like), not whole plateaus
                float hl = M.Smooth(0.25f, 0.6f, nz.Fbm(X / 900f + 40f, Y / 900f - 13f, 4));
                u += 0.085f * hl;
                // the drawn ranges
                // the drawn ranges: narrow chains (Alps-like), only a light skirt of foothills
                float g = M.Clamp01(glyph.D[i] / (gmax * 0.55f));
                g = MathF.Pow(g, 1.5f);
                u += 0.85f * g;
                u += 0.05f * M.Clamp01(broad.D[i] / (bmax * 0.5f));
                // procedural major ranges: sinuous belts where a low-frequency field crosses zero
                float wx = 180f * nz.Fbm(X / 1500f + 3f, Y / 1500f, 3), wy = 180f * nz.Fbm(X / 1500f - 9f, Y / 1500f + 4f, 3);
                float n1 = nz.Fbm((X + wx) / 2600f + 11f, (Y + wy) / 2600f - 7f, 4);
                float belt1 = 1f - M.Smooth(0.0f, 0.05f, MathF.Abs(n1));
                float act1 = M.Smooth(-0.05f, 0.35f, nz.Fbm(X / 1700f + 100f, Y / 1700f + 50f, 3));
                float n2 = nz.Fbm((X - wy) / 1100f - 21f, (Y + wx) / 1100f + 5f, 4);
                float belt2 = 1f - M.Smooth(0.0f, 0.045f, MathF.Abs(n2));
                float act2 = M.Smooth(0.0f, 0.4f, nz.Fbm(X / 1200f - 70f, Y / 1200f + 20f, 3));
                u += 0.36f * belt1 * act1 * (1f - 0.8f * g) + 0.12f * belt2 * act2 * (1f - 0.8f * g);
                // coastal ranges on some coasts (active margins)
                float cb = M.Smooth(30f, 110f, dc) * (1f - M.Smooth(140f, 320f, dc));
                float cact = M.Smooth(0.15f, 0.45f, nz.Fbm(X / 1900f + 300f, Y / 1900f - 200f, 3));
                u += 0.28f * cb * cact;
                // coasts themselves stay low
                u *= 0.35f + 0.65f * M.Smooth(0f, 70f, dc);
                U.D[i] = outlet[i] ? 0 : u;
                // rock hardness varies (harder rock → steeper, higher relief)
                K.D[i] = (1f / 1500f) * (0.55f + 0.9f * M.Clamp01(0.5f + 0.5f * nz.Fbm(X / 350f - 50f, Y / 350f + 80f, 4)));
            }
        });
        return (U, K, outlet);
    }

    /// <summary>Multi-resolution stream power. Returns the finest height grid (metres) and its drainage.</summary>
    public static (Grid h, Drainage d, bool[] outlet) Macro(Coast coast, SourceMap src, int seed, int finest = 4096)
    {
        var nz = new Noise(seed + 3);
        Grid h = null;
        Drainage d = null;
        bool[] outlet = null;
        int[] levels = finest >= 4096 ? new[] { 1024, 2048, 4096 } : new[] { 1024, 2048 };
        int[] iters = finest >= 4096 ? new[] { 24, 10, 5 } : new[] { 24, 10 };
        float[] jitter = { 14f, 8f, 4f };
        for (int li = 0; li < levels.Length; li++)
        {
            int w = levels[li], hh = w / 2;
            float km = (float)Cfg.W / w;
            var (U, K, outl) = Fields(w, hh, coast, src, seed);
            outlet = outl;
            if (h == null)
            {
                h = new Grid(w, hh);
                for (int y = 0; y < hh; y++)
                    for (int x = 0; x < w; x++)
                        h[x, y] = outl[y * w + x] ? 0 : 30f + 25f * nz.Fbm(x * km / 120f, y * km / 120f, 4);
            }
            else
            {
                h = h.Resample(w, hh, cubic: true);
                for (int i = 0; i < h.D.Length; i++) if (outl[i]) h.D[i] = 0;
            }
            Log.Info($"Stream power {w}x{hh} ({km:F0} km cells), {iters[li]} iterations");
            d = StreamPower.Solve(h, U, K, outl, km, iters[li], 0.45f, 1e6f, 800f, jitter[li]);
            var (mn, mx) = h.MinMax();
            Log.Info($"  height range {mn:F0} .. {mx:F0} m");
        }
        // compress the highest relief (stream power over-builds big massifs): ~5 km for the great ranges, ~6 km max
        for (int i = 0; i < h.D.Length; i++) if (h.D[i] > 0) h.D[i] = 2000f * MathF.Asinh(h.D[i] / 2000f);
        var (a, b) = h.MinMax();
        Log.Info($"  compressed range {a:F0} .. {b:F0} m");
        return (h, d, outlet);
    }
}
