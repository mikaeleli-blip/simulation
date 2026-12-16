using System.Globalization;
using System.Text;

namespace WorldGen;

public sealed class World
{
    public Grid Height;              // 8K metres: land terrain, ocean seabed (<0), lakes = flat lake surface
    public Grid LakeDepth;           // 8K metres of water in lakes (0 elsewhere)
    public float[] LakeLevel;        // per lake id
    public Coast Coast;
    public Climate Climate;
    public List<River> RiverList;
    public Grid RiverCover;
    public Grid Sand;                // 8K 0..1 sand-sea (erg) cover, shared by relief and colour
    public Grid Macro;

    public static World Build(SourceMap src, Coast coast, Grid macro, int seed, string outDir, Grid desertMask = null)
    {
        var w = new World { Coast = coast, Macro = macro };
        int W = Cfg.W, H = Cfg.H;
        var nz = new Noise(seed + 900);

        // ---------------------------------------------------------------- 8K elevation
        Log.Info("Upsampling macro relief to 8K (domain-warped) and adding detail");
        var mS = macro.GaussBlur(3f);                      // ~6 km smoothed, drives detail strength
        var hU = new Grid(W, H); var hS = new Grid(W, H);
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                var (wx, wy) = Warp(x + 0.5f, y + 0.5f);
                float mx = (x + 0.5f + wx) / 2f, my = (y + 0.5f + wy) / 2f;   // macro grid is 2 km per cell
                hU.D[y * W + x] = macro.Bicubic(mx, my);
                hS.D[y * W + x] = mS.Bilinear(mx, my);
            }
        });
        // land fraction within ~150 km: big continents get wide shelves, small islands narrow ones
        var lf = new Grid(1024, 512);
        for (int y = 0; y < 512; y++) for (int x = 0; x < 1024; x++)
            { int s = 0; for (int j = 0; j < 8; j++) for (int i = 0; i < 8; i++) s += coast.Land[(y * 8 + j) * W + x * 8 + i]; lf.D[y * 1024 + x] = s / 64f; }
        lf = lf.GaussBlur(150f / 8f);
        var h = new Grid(W, H);
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float sdf = coast.Sdf.D[i];
                if (sdf > 0)
                {
                    float base_ = MathF.Max(hU.D[i], 0f);
                    float s = hS.D[i];
                    float mtn = M.Smooth(300f, 2400f, s);
                    float hill = M.Smooth(120f, 800f, s);
                    float amp = 8f + 50f * hill + 230f * mtn;
                    float e = nz.Eroded(x / 9f, y / 9f, 5, 0.5f, 1.4f);
                    float r = nz.Ridged(x / 6.5f + 50f, y / 6.5f - 20f, 4, 2f, 0.5f, 2f) - 0.42f;
                    float roll = nz.Fbm(x / 38f - 3f, y / 38f + 8f, 3);               // broad rolling plains
                    float detail = amp * (e + 0.7f * mtn * r) + (18f + 40f * hill) * roll * (1f - mtn);
                    float coastFade = M.Smooth(0.5f, 9f, sdf);
                    float v = base_ + detail * coastFade;
                    // beaches/coastal lowland: never below sea level on land
                    v = MathF.Max(v, 0.6f + 2.5f * M.Smooth(0f, 4f, sdf));
                    h.D[i] = v;
                }
                else
                {
                    float d = -sdf;
                    float shelf = (0.25f + 0.95f * M.Smooth(0.03f, 0.3f, lf.Bilinear(x / 8f, y / 8f)))
                                  * (0.7f + 0.6f * M.Clamp01(0.5f + 0.5f * nz.Fbm(x / 700f + 4f, y / 700f, 3)));
                    float dd = d / shelf;
                    float depth = 3f + 42f * M.Smooth(0f, 18f, dd) + 100f * M.Smooth(10f, 90f, dd) + 1600f * M.Smooth(80f, 300f, dd) + 2300f * M.Smooth(260f, 900f, dd);
                    depth += 120f * nz.Fbm(x / 60f, y / 60f, 4) * M.Smooth(15f, 120f, d);
                    depth += 500f * nz.Fbm(x / 420f - 7f, y / 420f + 2f, 4) * M.Smooth(200f, 700f, d);
                    h.D[i] = -MathF.Max(1.5f, depth);
                }
            }
        });

        // ---------------------------------------------------------------- climate (coarse) & rivers
        w.Climate = Climate.Build(h, coast.Land, 2048, 1024, seed, desertMask);
        w.Sand = Desertify(h, coast, w.Climate, seed);
        var drain = RebuildDrainage(macro, coast);
        var (rivers, _) = Rivers.Extract(macro, drain.d, drain.outlet, w.Climate, coast);
        Rivers.ToWorld(rivers, coast);
        w.RiverList = rivers;
        Log.Info("Carving river valleys");
        w.RiverCover = Rivers.Carve(h, rivers, coast.Lake);

        // ---------------------------------------------------------------- lakes: flat surfaces at the spill level
        Log.Info("Filling lakes");
        w.LakeLevel = new float[coast.LakeCount + 1];
        var ringMin = new float[coast.LakeCount + 1];
        Array.Fill(ringMin, float.MaxValue);
        var lakeArea = new int[coast.LakeCount + 1];
        for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = y * W + x;
                int id = coast.Lake[i];
                if (id == 0) continue;
                lakeArea[id]++;
                void Ring(int j) { if (coast.Lake[j] == 0) ringMin[id] = MathF.Min(ringMin[id], coast.Land[j] != 0 ? h.D[j] : 0f); }
                Ring(i - 1); Ring(i + 1); Ring(i - W); Ring(i + W);
            }
        var lakeMask = new bool[W * H];
        for (int i = 0; i < W * H; i++) lakeMask[i] = coast.Lake[i] == 0;
        var distIn = Edt.DistanceTo(lakeMask, W, H);   // km to shore for lake pixels
        w.LakeDepth = new Grid(W, H);
        for (int id = 1; id <= coast.LakeCount; id++) w.LakeLevel[id] = ringMin[id] == float.MaxValue ? 1f : MathF.Max(0.5f, ringMin[id] - 0.5f);
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                int id = coast.Lake[i];
                if (id == 0) continue;
                float maxDepth = 25f + 110f * MathF.Log10(1f + lakeArea[id] / 300f);
                float dep = MathF.Min(maxDepth, 2f + 9f * distIn.D[i]) * (0.8f + 0.4f * M.Clamp01(0.5f + 0.5f * nz.Fbm(x / 30f, y / 30f, 3)));
                h.D[i] = w.LakeLevel[id];
                w.LakeDepth.D[i] = dep;
            }
        });
        w.Height = h;
        var (mn, mx) = h.MinMax();
        Log.Info($"Final 8K height range {mn:F0} .. {mx:F0} m");
        return w;
    }

    /// <summary>
    /// Arid landscapes are not rain-carved: flatten them into plateaus with escarpments, keep big massifs,
    /// and raise linear megadunes (draa) in the sand seas, aligned with the NE trade winds.
    /// </summary>
    static Grid Desertify(Grid h, Coast coast, Climate cl, int seed)
    {
        int W = Cfg.W, H = Cfg.H;
        var landH = h.Clone();
        for (int i = 0; i < landH.D.Length; i++) if (landH.D[i] < 0) landH.D[i] = 0;
        var hb = landH.GaussBlur(25f);
        var hbig = landH.Downsample(8).GaussBlur(110f / 8f);   // continental-scale basins
        var h3 = landH.GaussBlur(2.5f);
        var nz = new Noise(seed + 515);
        var sandG = new Grid(W, H);
        int touched = 0;
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float sdf = coast.Sdf.D[i];
                if (sdf <= 0 || coast.Lake[i] != 0) continue;
                float cx = (x + 0.5f) / cl.Km, cy = (y + 0.5f) / cl.Km;
                float z = h.D[i];
                float T = cl.TSea.Bilinear(cx, cy) - 0.0065f * z;
                float P = cl.Precip.Bilinear(cx, cy);
                float AI = P / MathF.Max(160f, 360f + 42f * T);
                float dw = M.Smooth(0.45f, 0.16f, AI) * M.Smooth(2f, 18f, sdf);
                if (dw <= 0) continue;
                float b = hb.D[i];
                // sand seas gather in the basins of the driest, hottest country
                float basin = M.Clamp01(0.5f + (hbig.Bilinear(x / 8f, y / 8f) - b) / 140f);
                float ergN = 0.5f + 0.5f * nz.Fbm(x / 230f + 50f, y / 230f - 9f, 3);
                float erg = M.Smooth(0.42f, 0.62f, 0.45f * basin + 0.55f * ergN) * M.Smooth(0.2f, 0.07f, AI) * (1f - M.Smooth(500f, 1100f, b));
                sandG.D[i] = erg;
                // plateaus: wide flat steps with short steep risers (escarpments)
                float step = 110f + 70f * M.Clamp01(0.5f + 0.5f * nz.Fbm(x / 300f, y / 300f, 2));
                float v = (b + 25f * nz.Fbm(x / 20f, y / 20f, 3)) / step;
                float terr = (MathF.Floor(v) + M.Smooth(0.72f, 0.95f, v - MathF.Floor(v))) * step;
                float plain = M.Lerp(b, terr, 0.6f * (1f - erg));
                float rough = (z - h3.D[i]) * 0.3f + (h3.D[i] - b) * 0.22f;
                // dunes: mostly NE→SW linear ridges, with spacing and direction drifting across the erg
                const float ang = 0.785f;   // trade winds from the NE (a position-dependent angle makes moiré whorls)
                float u = x * MathF.Cos(ang) + y * MathF.Sin(ang);
                float ph = u / 7.0f * 6.2832f + 2.4f * nz.Fbm(x / 90f + 7f, y / 90f, 3) + 0.6f * nz.Fbm(x / 18f, y / 18f, 2);
                float prof = MathF.Pow(0.5f + 0.5f * MathF.Sin(ph), 2.2f);
                float dunes = erg * (18f + 26f * M.Clamp01(0.5f + nz.Fbm(x / 90f - 3f, y / 90f, 2))) * prof;
                float nh = MathF.Max(0.8f, plain + rough + dunes);
                // big massifs keep their shape (they would be bare rock mountains)
                float keep = M.Smooth(700f, 1600f, b);
                float wgt = dw * (1f - keep);
                h.D[i] = M.Lerp(z, nh, wgt) + dunes * dw * keep * 0.3f;
                if (wgt > 0.5f) Interlocked.Increment(ref touched);
            }
        });
        Log.Info($"Desert relief: {touched:N0} km² reshaped");
        return sandG;
    }

    static readonly Noise warpNoise = new Noise(31337);

    /// <summary>
    /// Smooth domain warp applied when the 2 km macro relief is resampled to 8K. It bends the straight
    /// grid-aligned valleys of the erosion model into natural curves (rivers are warped identically).
    /// </summary>
    public static (float wx, float wy) Warp(float x, float y)
    {
        float wx = 7f * warpNoise.Fbm(x / 60f, y / 60f, 3) + 3.4f * warpNoise.Fbm(x / 13f + 3.3f, y / 13f, 2) + 1.1f * warpNoise.Perlin(x / 4.5f + 1.7f, y / 4.5f);
        float wy = 7f * warpNoise.Fbm(x / 60f - 41.7f, y / 60f + 12.9f, 3) + 3.4f * warpNoise.Fbm(x / 13f - 8.1f, y / 13f + 5.5f, 2) + 1.1f * warpNoise.Perlin(x / 4.5f - 9.2f, y / 4.5f + 4.4f);
        return (wx, wy);
    }

    /// <summary>The macro drainage (same tree the stream-power used) for river tracing.</summary>
    static (Drainage d, bool[] outlet) RebuildDrainage(Grid macro, Coast coast)
    {
        int w = macro.W, hh = macro.H, fac = Cfg.W / w;
        var outlet = new bool[w * hh];
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
            {
                int s = 0;
                for (int j = 0; j < fac; j++) for (int i = 0; i < fac; i++) s += coast.Land[(y * fac + j) * Cfg.W + x * fac + i];
                outlet[y * w + x] = s * 2 < fac * fac;
            }
        for (int x = 0; x < w; x++) { outlet[x] = true; outlet[(hh - 1) * w + x] = true; }
        for (int y = 0; y < hh; y++) { outlet[y * w] = true; outlet[y * w + w - 1] = true; }
        return (Drainage.Build(macro.D, outlet, w, hh), outlet);
    }

    // ==================================================================== export

    public void Export(string outDir, int seed)
    {
        int W = Cfg.W, H = Cfg.H;
        string sa = Path.Combine(outDir, "StreamingAssets", "World");
        string tex = Path.Combine(outDir, "Textures");
        Directory.CreateDirectory(sa); Directory.CreateDirectory(tex);

        // height: uint16, rows SOUTH-first (Unity texture order), split in 4 bands of 1024 rows
        Log.Info("Writing heightmap");
        var bytes = new byte[W * H * 2];
        float scale = 65535f / (Cfg.MaxH - Cfg.MinH);
        Parallel.For(0, H, y =>
        {
            int dstRow = H - 1 - y;
            for (int x = 0; x < W; x++)
            {
                int v = (int)MathF.Round((Height.D[y * W + x] - Cfg.MinH) * scale);
                v = Math.Clamp(v, 0, 65535);
                int o = (dstRow * W + x) * 2;
                bytes[o] = (byte)v; bytes[o + 1] = (byte)(v >> 8);
            }
        });
        int bandBytes = W * 1024 * 2;
        for (int b = 0; b < H / 1024; b++)
            File.WriteAllBytes(Path.Combine(sa, $"height_{b}.r16"), bytes[(b * bandBytes)..((b + 1) * bandBytes)]);

        // lake depth (8-bit, 2 m steps) as PNG, top-down
        var ld = new byte[W * H];
        for (int i = 0; i < W * H; i++) ld[i] = (byte)Math.Clamp((int)MathF.Ceiling(LakeDepth.D[i] / 2f), 0, 255);
        IO.WritePng(Path.Combine(tex, "lakedepth.png"), ld, W, H, 1);

        // shoreline distance fields (smooth coasts at any zoom): R = coast (+land), G = lakes (+inside), 0.1 km steps around 128
        {
            var lakeIn = new bool[W * H];
            for (int i = 0; i < W * H; i++) lakeIn[i] = Coast.Lake[i] != 0;
            var lsdf = Edt.Signed(lakeIn, W, H);
            var wpx = new byte[W * H * 3];
            Parallel.For(0, H, y =>
            {
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    wpx[i * 3] = (byte)Math.Clamp((int)MathF.Round(128f + Coast.Sdf.D[i] * 10f), 0, 255);
                    wpx[i * 3 + 1] = (byte)Math.Clamp((int)MathF.Round(128f + lsdf.D[i] * 10f), 0, 255);
                }
            });
            IO.WritePng(Path.Combine(tex, "water.png"), wpx, W, H, 3);
        }

        Rivers.WriteJson(Path.Combine(sa, "rivers.json"), RiverList);

        // climate for the simulation (1024 x 512, 8 km cells), float32 rows SOUTH-first
        void WriteClim(string name, Grid g)
        {
            var c = g.Resample(1024, 512);
            var fl = new float[c.D.Length];
            for (int y = 0; y < 512; y++) Array.Copy(c.D, y * 1024, fl, (511 - y) * 1024, 1024);
            var bb = new byte[fl.Length * 4];
            Buffer.BlockCopy(fl, 0, bb, 0, bb.Length);
            File.WriteAllBytes(Path.Combine(sa, name), bb);
        }
        WriteClim("climate_tsea.f32", Climate.TSea);
        WriteClim("climate_tamp.f32", Climate.TAmp);
        WriteClim("climate_precip.f32", Climate.Precip);
        WriteClim("climate_ocean.f32", Climate.Ocean);
        WriteClim("climate_monsoon.f32", Climate.Monsoon);
        WriteClim("climate_pcos.f32", Climate.PCos);
        WriteClim("climate_psin.f32", Climate.PSin);

        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append($"  \"widthKm\": {W}, \"heightKm\": {H},\n");
        sb.Append($"  \"heightmap\": {{ \"width\": {W}, \"height\": {H}, \"bands\": {H / 1024}, \"minMetres\": {Cfg.MinH.ToString(ci)}, \"maxMetres\": {Cfg.MaxH.ToString(ci)}, \"rowOrder\": \"south-first\" }},\n");
        sb.Append($"  \"latitudeNorth\": {Cfg.LatNorth.ToString(ci)}, \"latitudeSouth\": {Cfg.LatSouth.ToString(ci)},\n");
        sb.Append($"  \"seaLevel\": 0, \"seed\": {seed},\n");
        sb.Append($"  \"climateGrid\": {{ \"width\": 1024, \"height\": 512, \"rowOrder\": \"south-first\" }},\n");
        sb.Append("  \"lakes\": [");
        for (int i = 1; i < LakeLevel.Length; i++) { if (i > 1) sb.Append(','); sb.Append(LakeLevel[i].ToString("F1", ci)); }
        sb.Append("]\n}\n");
        File.WriteAllText(Path.Combine(sa, "world.json"), sb.ToString());
    }
}
