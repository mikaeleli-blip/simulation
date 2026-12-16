namespace WorldGen;

public static class Debug
{
    /// <summary>Quick shaded-relief preview: hypsometric tint + NW hillshade. kmPerPx = cell size.</summary>
    public static void Hillshade(string path, Grid h, float kmPerPx, float exag = 1f)
    {
        int W = h.W, H = h.H;
        var pix = new byte[W * H * 3];
        Parallel.For(0, H, y =>
        {
            for (int x = 0; x < W; x++)
            {
                float z = h[x, y];
                float dzdx = (h.At(x + 1, y) - h.At(x - 1, y)) / (2000f * kmPerPx) * exag;
                float dzdy = (h.At(x, y + 1) - h.At(x, y - 1)) / (2000f * kmPerPx) * exag;
                // light from NW, 45 deg
                float nx = -dzdx, ny = -dzdy, nzv = 1f;
                float len = MathF.Sqrt(nx * nx + ny * ny + 1f);
                float lx = -0.5f, ly = -0.5f, lz = 0.7071f;
                float sh = M.Clamp01((nx * lx + ny * ly + nzv * lz) / len);
                float r, g, b;
                if (z <= 0) { float t = M.Clamp01(-z / 4000f); r = M.Lerp(90, 20, t); g = M.Lerp(150, 40, t); b = M.Lerp(170, 80, t); sh = 0.85f + 0.15f * sh; }
                else
                {
                    float t = M.Clamp01(z / 4500f);
                    if (t < 0.1f) { float u = t / 0.1f; r = M.Lerp(90, 150, u); g = M.Lerp(140, 165, u); b = M.Lerp(80, 95, u); }
                    else if (t < 0.4f) { float u = (t - 0.1f) / 0.3f; r = M.Lerp(150, 140, u); g = M.Lerp(165, 120, u); b = M.Lerp(95, 85, u); }
                    else if (t < 0.75f) { float u = (t - 0.4f) / 0.35f; r = M.Lerp(140, 150, u); g = M.Lerp(120, 140, u); b = M.Lerp(85, 135, u); }
                    else { float u = (t - 0.75f) / 0.25f; r = M.Lerp(150, 250, u); g = M.Lerp(140, 250, u); b = M.Lerp(135, 250, u); }
                    sh = 0.25f + 0.95f * sh;
                }
                int o = (y * W + x) * 3;
                pix[o] = (byte)Math.Clamp(r * sh, 0, 255); pix[o + 1] = (byte)Math.Clamp(g * sh, 0, 255); pix[o + 2] = (byte)Math.Clamp(b * sh, 0, 255);
            }
        });
        IO.WritePng(path, pix, W, H, 3, System.IO.Compression.CompressionLevel.Fastest);
    }
}
