using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;

namespace WorldGen;

/// <summary>Row-major float grid. Row 0 is the NORTH edge of the world (image orientation).</summary>
public sealed class Grid
{
    public readonly int W, H;
    public readonly float[] D;

    public Grid(int w, int h) { W = w; H = h; D = new float[w * h]; }
    public Grid(int w, int h, float fill) : this(w, h) { Array.Fill(D, fill); }

    public float this[int x, int y]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] get => D[y * W + x];
        [MethodImpl(MethodImplOptions.AggressiveInlining)] set => D[y * W + x] = value;
    }

    public Grid Clone() { var g = new Grid(W, H); Array.Copy(D, g.D, D.Length); return g; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float At(int x, int y)
    {
        if (x < 0) x = 0; else if (x >= W) x = W - 1;
        if (y < 0) y = 0; else if (y >= H) y = H - 1;
        return D[y * W + x];
    }

    /// <summary>Bilinear sample in this grid's pixel space (pixel centres at integer + 0.5).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Bilinear(float px, float py)
    {
        px -= 0.5f; py -= 0.5f;
        int x0 = (int)MathF.Floor(px), y0 = (int)MathF.Floor(py);
        float fx = px - x0, fy = py - y0;
        float a = At(x0, y0), b = At(x0 + 1, y0), c = At(x0, y0 + 1), d = At(x0 + 1, y0 + 1);
        return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float Cubic(float p0, float p1, float p2, float p3, float t)
    {
        // Catmull-Rom
        return p1 + 0.5f * t * (p2 - p0 + t * (2f * p0 - 5f * p1 + 4f * p2 - p3 + t * (3f * (p1 - p2) + p3 - p0)));
    }

    /// <summary>Bicubic (Catmull-Rom) sample in pixel space.</summary>
    public float Bicubic(float px, float py)
    {
        px -= 0.5f; py -= 0.5f;
        int x0 = (int)MathF.Floor(px), y0 = (int)MathF.Floor(py);
        float fx = px - x0, fy = py - y0;
        Span<float> col = stackalloc float[4];
        for (int j = -1; j <= 2; j++)
            col[j + 1] = Cubic(At(x0 - 1, y0 + j), At(x0, y0 + j), At(x0 + 1, y0 + j), At(x0 + 2, y0 + j), fx);
        return Cubic(col[0], col[1], col[2], col[3], fy);
    }

    /// <summary>Resample to a new size (bilinear or bicubic). Same world extent.</summary>
    public Grid Resample(int nw, int nh, bool cubic = false)
    {
        var g = new Grid(nw, nh);
        float sx = (float)W / nw, sy = (float)H / nh;
        Parallel.For(0, nh, y =>
        {
            float py = (y + 0.5f) * sy;
            for (int x = 0; x < nw; x++)
            {
                float px = (x + 0.5f) * sx;
                g.D[y * nw + x] = cubic ? Bicubic(px, py) : Bilinear(px, py);
            }
        });
        return g;
    }

    /// <summary>Area-average downsample by an integer factor.</summary>
    public Grid Downsample(int f)
    {
        int nw = W / f, nh = H / f;
        var g = new Grid(nw, nh);
        float inv = 1f / (f * f);
        Parallel.For(0, nh, y =>
        {
            for (int x = 0; x < nw; x++)
            {
                float s = 0;
                for (int j = 0; j < f; j++)
                {
                    int row = (y * f + j) * W + x * f;
                    for (int i = 0; i < f; i++) s += D[row + i];
                }
                g.D[y * nw + x] = s * inv;
            }
        });
        return g;
    }

    public (float min, float max) MinMax()
    {
        float mn = float.MaxValue, mx = float.MinValue;
        foreach (var v in D) { if (v < mn) mn = v; if (v > mx) mx = v; }
        return (mn, mx);
    }

    /// <summary>Box blur with radius r (separable, clamped edges), repeated n times ≈ gaussian.</summary>
    public Grid Blur(int r, int passes = 3)
    {
        if (r <= 0) return Clone();
        var a = Clone();
        var tmp = new Grid(W, H);
        for (int p = 0; p < passes; p++)
        {
            BoxH(a, tmp, r);
            BoxV(tmp, a, r);
        }
        return a;
    }

    /// <summary>Gaussian-ish blur by sigma (pixels) using 3 box passes.</summary>
    public Grid GaussBlur(float sigma)
    {
        // radius for 3 passes: sigma^2 = passes * ((2r+1)^2 - 1) / 12
        int r = (int)MathF.Round((MathF.Sqrt(4f * sigma * sigma + 1f) - 1f) / 2f);
        return Blur(Math.Max(1, r), 3);
    }

    static void BoxH(Grid src, Grid dst, int r)
    {
        int W = src.W, H = src.H;
        float inv = 1f / (2 * r + 1);
        Parallel.For(0, H, y =>
        {
            int row = y * W;
            float s = 0;
            for (int i = -r; i <= r; i++) s += src.D[row + Math.Clamp(i, 0, W - 1)];
            for (int x = 0; x < W; x++)
            {
                dst.D[row + x] = s * inv;
                s += src.D[row + Math.Min(x + r + 1, W - 1)] - src.D[row + Math.Max(x - r, 0)];
            }
        });
    }

    static void BoxV(Grid src, Grid dst, int r)
    {
        int W = src.W, H = src.H;
        float inv = 1f / (2 * r + 1);
        Parallel.For(0, W, x =>
        {
            float s = 0;
            for (int i = -r; i <= r; i++) s += src.D[Math.Clamp(i, 0, H - 1) * W + x];
            for (int y = 0; y < H; y++)
            {
                dst.D[y * W + x] = s * inv;
                s += src.D[Math.Min(y + r + 1, H - 1) * W + x] - src.D[Math.Max(y - r, 0) * W + x];
            }
        });
    }
}

public static class Edt
{
    const float INF = 1e20f;

    /// <summary>Exact Euclidean distance (in pixels) from every pixel to the nearest pixel where mask==true.</summary>
    public static Grid DistanceTo(bool[] mask, int W, int H)
    {
        var f = new float[W * H];
        for (int i = 0; i < f.Length; i++) f[i] = mask[i] ? 0 : INF;
        // columns
        Parallel.For(0, W, () => (new float[H], new float[H], new int[H], new float[H + 1]), (x, _, buf) =>
        {
            var (col, outp, v, z) = buf;
            for (int y = 0; y < H; y++) col[y] = f[y * W + x];
            Dt1(col, H, outp, v, z);
            for (int y = 0; y < H; y++) f[y * W + x] = outp[y];
            return buf;
        }, _ => { });
        // rows
        Parallel.For(0, H, () => (new float[W], new float[W], new int[W], new float[W + 1]), (y, _, buf) =>
        {
            var (row, outp, v, z) = buf;
            Array.Copy(f, y * W, row, 0, W);
            Dt1(row, W, outp, v, z);
            for (int x = 0; x < W; x++) f[y * W + x] = MathF.Sqrt(outp[x]);
            return buf;
        }, _ => { });
        var g = new Grid(W, H);
        Array.Copy(f, g.D, f.Length);
        return g;
    }

    // Felzenszwalb & Huttenlocher 1D squared distance transform
    static void Dt1(float[] f, int n, float[] d, int[] v, float[] z)
    {
        int k = 0;
        v[0] = 0; z[0] = float.NegativeInfinity; z[1] = float.PositiveInfinity;
        for (int q = 1; q < n; q++)
        {
            int p = v[k];
            float s = ((f[q] + (float)q * q) - (f[p] + (float)p * p)) / (2f * q - 2f * p);
            while (s <= z[k])
            {
                k--;
                p = v[k];
                s = ((f[q] + (float)q * q) - (f[p] + (float)p * p)) / (2f * q - 2f * p);
            }
            k++;
            v[k] = q; z[k] = s; z[k + 1] = float.PositiveInfinity;
        }
        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (z[k + 1] < q) k++;
            float dq = q - v[k];
            d[q] = dq * dq + f[v[k]];
        }
    }

    /// <summary>Signed distance in pixels: positive inside mask, negative outside (boundary ≈ 0).</summary>
    public static Grid Signed(bool[] inside, int W, int H)
    {
        var outside = new bool[inside.Length];
        for (int i = 0; i < inside.Length; i++) outside[i] = !inside[i];
        var dIn = DistanceTo(outside, W, H);   // for inside pixels: distance to nearest outside
        var dOut = DistanceTo(inside, W, H);   // for outside pixels: distance to nearest inside
        var g = new Grid(W, H);
        for (int i = 0; i < g.D.Length; i++)
            g.D[i] = inside[i] ? dIn.D[i] - 0.5f : -(dOut.D[i] - 0.5f);
        return g;
    }
}

public static class M
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Smooth(float e0, float e1, float x)
    {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3 - 2 * t);
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float InvLerp(float a, float b, float v) => Clamp01((v - a) / (b - a));
}

public static class Log
{
    static readonly Stopwatch sw = Stopwatch.StartNew();
    public static void Info(string s) => Console.WriteLine($"[{sw.Elapsed.TotalSeconds,7:F1}s] {s}");
}

public static class IO
{
    public static void WriteFloats(string path, Grid g)
    {
        using var fs = File.Create(path);
        var bytes = new byte[g.D.Length * 4];
        Buffer.BlockCopy(g.D, 0, bytes, 0, bytes.Length);
        fs.Write(bytes);
    }

    public static Grid ReadFloats(string path, int w, int h)
    {
        var g = new Grid(w, h);
        var bytes = File.ReadAllBytes(path);
        Buffer.BlockCopy(bytes, 0, g.D, 0, bytes.Length);
        return g;
    }

    // ---------------------------------------------------------------- PNG writer (no dependencies)
    static readonly uint[] crcTable = MakeCrc();
    static uint[] MakeCrc()
    {
        var t = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[n] = c;
        }
        return t;
    }
    static uint Crc(byte[] buf, int off, int len, uint crc = 0xFFFFFFFFu)
    {
        for (int i = 0; i < len; i++) crc = crcTable[(crc ^ buf[off + i]) & 0xFF] ^ (crc >> 8);
        return crc;
    }
    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = BitConverter.GetBytes(data.Length); if (BitConverter.IsLittleEndian) Array.Reverse(len);
        s.Write(len);
        var td = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) td[i] = (byte)type[i];
        Array.Copy(data, 0, td, 4, data.Length);
        s.Write(td);
        var crc = BitConverter.GetBytes(Crc(td, 0, td.Length) ^ 0xFFFFFFFFu); if (BitConverter.IsLittleEndian) Array.Reverse(crc);
        s.Write(crc);
    }

    /// <summary>Write an 8-bit PNG. channels = 1 (gray), 3 (RGB) or 4 (RGBA). Rows top-down.</summary>
    public static void WritePng(string path, byte[] pix, int w, int h, int channels, CompressionLevel level = CompressionLevel.Optimal)
    {
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        void Be(int v, int o) { ihdr[o] = (byte)(v >> 24); ihdr[o + 1] = (byte)(v >> 16); ihdr[o + 2] = (byte)(v >> 8); ihdr[o + 3] = (byte)v; }
        Be(w, 0); Be(h, 4);
        ihdr[8] = 8;
        ihdr[9] = channels switch { 1 => 0, 3 => 2, 4 => 6, _ => throw new ArgumentException() };
        Chunk(fs, "IHDR", ihdr);
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, level, true))
        {
            int stride = w * channels;
            var line = new byte[stride + 1];
            var prev = new byte[stride];
            for (int y = 0; y < h; y++)
            {
                // filter: Up for smooth data compresses well; use Paeth-free "Up" (type 2)
                line[0] = 2;
                int o = y * stride;
                for (int i = 0; i < stride; i++) { byte c = pix[o + i]; line[i + 1] = (byte)(c - prev[i]); prev[i] = c; }
                z.Write(line);
            }
        }
        Chunk(fs, "IDAT", ms.ToArray());
        Chunk(fs, "IEND", Array.Empty<byte>());
    }

    public static byte[] ToGray8(Grid g, float lo, float hi)
    {
        var b = new byte[g.D.Length];
        float s = 255f / (hi - lo);
        Parallel.For(0, g.H, y =>
        {
            for (int x = 0; x < g.W; x++) { int i = y * g.W + x; b[i] = (byte)Math.Clamp((int)((g.D[i] - lo) * s + 0.5f), 0, 255); }
        });
        return b;
    }
}
