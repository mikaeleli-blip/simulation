namespace WorldGen;

public static class Cfg
{
    public const int W = 8192, H = 4096;       // world size in km; 1 heightmap pixel = 1 km
    public const float LatNorth = 67f;         // latitude of the top (north) edge
    public const float LatSouth = 30f;         // latitude of the bottom (south) edge
    public const float MinH = -6000f, MaxH = 7000f; // uint16 height encoding range (metres)
    public static float Latitude(float y) => LatNorth + (LatSouth - LatNorth) * (y / H);
}

/// <summary>High-resolution (8192 x 4096) coastline and lakes derived from the source map.</summary>
public sealed class Coast
{
    public Grid Sdf;       // km to coastline: + on land (lakes count as land), - at sea
    public byte[] Land;    // 1 = land or lake, 0 = ocean
    public byte[] Lake;    // lake id (0 = none)
    public int LakeCount;

    public static Coast Build(SourceMap s, int seed)
    {
        int W = Cfg.W, H = Cfg.H;
        float f = (float)s.W / W;                 // source px per km
        float kmPerSrc = (float)W / s.W;
        var nz = new Noise(seed + 101);

        int n = s.W * s.H;
        var landOrLake = new bool[n];
        var lakeIn = new bool[n];
        for (int i = 0; i < n; i++) { landOrLake[i] = s.Land[i] || s.LakeId[i] > 0; lakeIn[i] = s.LakeId[i] > 0; }
        var sdfSrc = Edt.Signed(landOrLake, s.W, s.H);
        var lakeSdfSrc = Edt.Signed(lakeIn, s.W, s.H);

        // lake ids spread a few pixels outward so every high-res lake pixel finds its id
        var idSpread = (int[])s.LakeId.Clone();
        for (int pass = 0; pass < 4; pass++)
        {
            var next = (int[])idSpread.Clone();
            for (int y = 1; y < s.H - 1; y++)
                for (int x = 1; x < s.W - 1; x++)
                {
                    int i = y * s.W + x;
                    if (next[i] != 0) continue;
                    int v = idSpread[i - 1] | 0;
                    if (v == 0) v = idSpread[i + 1]; if (v == 0) v = idSpread[i - s.W]; if (v == 0) v = idSpread[i + s.W];
                    next[i] = v;
                }
            idSpread = next;
        }

        var c = new Coast { Sdf = new Grid(W, H), Land = new byte[W * H], Lake = new byte[W * H], LakeCount = s.LakeCount };
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                // gentle domain warp + fractal offset adds coastline detail finer than the source pixels
                float wx = 2.2f * nz.Fbm(x / 45f, y / 45f, 3);
                float wy = 2.2f * nz.Fbm(x / 45f + 77.7f, y / 45f - 31.3f, 3);
                float sx = (x + 0.5f + wx) * f, sy = (y + 0.5f + wy) * f;
                float d = sdfSrc.Bilinear(sx, sy) * kmPerSrc;
                float detail = 1.6f * nz.Fbm(x / 11f, y / 11f, 4) + 0.55f * nz.Fbm(x / 2.7f + 5.1f, y / 2.7f, 3);
                // detail fades out far from the coast so it never creates mid-ocean or mid-continent artifacts
                float fade = 1f - M.Smooth(6f, 14f, MathF.Abs(d));
                d += detail * fade;
                int i = y * W + x;
                c.Sdf.D[i] = d;
                bool land = d > 0;
                c.Land[i] = (byte)(land ? 1 : 0);
                if (land)
                {
                    float ld = lakeSdfSrc.Bilinear(sx, sy) * kmPerSrc + 0.5f * detail * (1f - M.Smooth(4f, 10f, MathF.Abs(lakeSdfSrc.Bilinear(sx, sy) * kmPerSrc)));
                    if (ld > 0)
                    {
                        int si = Math.Clamp((int)sy, 0, s.H - 1) * s.W + Math.Clamp((int)sx, 0, s.W - 1);
                        int id = idSpread[si];
                        if (id > 0) c.Lake[i] = (byte)id;
                    }
                }
            }
        });
        int lakePx = 0, landPx = 0;
        for (int i = 0; i < W * H; i++) { if (c.Lake[i] != 0) lakePx++; if (c.Land[i] != 0) landPx++; }
        Log.Info($"Coast 8K: land {landPx / (float)(W * H) * 100:F1}% ({landPx:N0} km²), lakes {lakePx:N0} km²");
        return c;
    }
}
