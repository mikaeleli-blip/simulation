using System.Runtime.CompilerServices;

namespace WorldGen;

/// <summary>Seeded, non-repeating 2D gradient noise with derivatives, fBm, ridged and eroded variants.</summary>
public sealed class Noise
{
    readonly uint seed;
    static readonly float[] GX = new float[16], GY = new float[16];

    static Noise()
    {
        for (int i = 0; i < 16; i++)
        {
            float a = (i + 0.5f) * MathF.PI * 2f / 16f;
            GX[i] = MathF.Cos(a); GY[i] = MathF.Sin(a);
        }
    }

    public Noise(int seed) { this.seed = (uint)seed * 0x9E3779B9u + 0x7F4A7C15u; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    uint Hash(int x, int y)
    {
        uint h = seed ^ ((uint)x * 0x27D4EB2Du) ^ ((uint)y * 0x165667B1u);
        h = (h ^ (h >> 15)) * 0x85EBCA6Bu;
        h = (h ^ (h >> 13)) * 0xC2B2AE35u;
        return h ^ (h >> 16);
    }

    /// <summary>Hash to [0,1).</summary>
    public float Rand(int x, int y) => (Hash(x, y) & 0xFFFFFF) / 16777216f;

    /// <summary>Gradient noise in about [-1, 1].</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Perlin(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * xf * (xf * (xf * 6 - 15) + 10);
        float v = yf * yf * yf * (yf * (yf * 6 - 15) + 10);
        uint h00 = Hash(xi, yi) & 15, h10 = Hash(xi + 1, yi) & 15, h01 = Hash(xi, yi + 1) & 15, h11 = Hash(xi + 1, yi + 1) & 15;
        float a = GX[h00] * xf + GY[h00] * yf;
        float b = GX[h10] * (xf - 1) + GY[h10] * yf;
        float c = GX[h01] * xf + GY[h01] * (yf - 1);
        float d = GX[h11] * (xf - 1) + GY[h11] * (yf - 1);
        float r = a + u * (b - a) + v * (c - a) + u * v * (a - b - c + d);
        return r * 1.4142f;
    }

    /// <summary>Gradient noise with analytic derivatives (value, d/dx, d/dy).</summary>
    public (float n, float dx, float dy) PerlinD(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * xf * (xf * (xf * 6 - 15) + 10);
        float v = yf * yf * yf * (yf * (yf * 6 - 15) + 10);
        float du = 30f * xf * xf * (xf * (xf - 2) + 1);
        float dv = 30f * yf * yf * (yf * (yf - 2) + 1);
        uint h00 = Hash(xi, yi) & 15, h10 = Hash(xi + 1, yi) & 15, h01 = Hash(xi, yi + 1) & 15, h11 = Hash(xi + 1, yi + 1) & 15;
        float ga_x = GX[h00], ga_y = GY[h00], gb_x = GX[h10], gb_y = GY[h10];
        float gc_x = GX[h01], gc_y = GY[h01], gd_x = GX[h11], gd_y = GY[h11];
        float a = ga_x * xf + ga_y * yf;
        float b = gb_x * (xf - 1) + gb_y * yf;
        float c = gc_x * xf + gc_y * (yf - 1);
        float d = gd_x * (xf - 1) + gd_y * (yf - 1);
        float k = a - b - c + d;
        float n = a + u * (b - a) + v * (c - a) + u * v * k;
        float ndx = ga_x + u * (gb_x - ga_x) + v * (gc_x - ga_x) + u * v * (ga_x - gb_x - gc_x + gd_x) + du * ((b - a) + v * k);
        float ndy = ga_y + u * (gb_y - ga_y) + v * (gc_y - ga_y) + u * v * (ga_y - gb_y - gc_y + gd_y) + dv * ((c - a) + u * k);
        return (n * 1.4142f, ndx * 1.4142f, ndy * 1.4142f);
    }

    // per-octave rotation (~36.87 deg) hides lattice alignment
    const float RC = 0.8f, RS = 0.6f;

    public float Fbm(float x, float y, int oct, float lac = 2f, float gain = 0.5f)
    {
        float s = 0, a = 1, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            s += a * Perlin(x + i * 17.31f, y - i * 9.73f);
            norm += a; a *= gain;
            float nx = (RC * x - RS * y) * lac, ny = (RS * x + RC * y) * lac;
            x = nx; y = ny;
        }
        return s / norm;
    }

    /// <summary>Ridged multifractal in [0,1]: sharp crests, smooth valleys.</summary>
    public float Ridged(float x, float y, int oct, float lac = 2f, float gain = 0.5f, float sharp = 2f)
    {
        float s = 0, a = 1, w = 1, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            float n = 1f - MathF.Abs(Perlin(x + i * 23.1f, y + i * 5.7f));
            n = MathF.Pow(n, sharp) * w;
            w = M.Clamp01(n * 1.6f);
            s += n * a; norm += a; a *= gain;
            float nx = (RC * x - RS * y) * lac, ny = (RS * x + RC * y) * lac;
            x = nx; y = ny;
        }
        return s / norm;
    }

    /// <summary>"Eroded" fBm (derivative-damped): rough crests, smooth gullies and valley floors.</summary>
    public float Eroded(float x, float y, int oct, float gain = 0.5f, float damp = 1f)
    {
        float s = 0, a = 1, ddx = 0, ddy = 0, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            var (n, dx, dy) = PerlinD(x + i * 31.7f, y - i * 11.3f);
            ddx += dx; ddy += dy;
            s += a * n / (1f + damp * (ddx * ddx + ddy * ddy));
            norm += a; a *= gain;
            float nx = (RC * x - RS * y) * 2f, ny = (RS * x + RC * y) * 2f;
            x = nx; y = ny;
        }
        return s / norm;
    }
}
