using System;

namespace Simulation.Weather
{
    /// <summary>
    /// A world-aligned grid of floats. Rows are SOUTH-first (row 0 touches z = 0), x east, z north, in km.
    /// </summary>
    public sealed class Field
    {
        public readonly int W, H;
        public readonly float WidthKm, HeightKm;
        public readonly float[] D;

        public Field(int w, int h, float widthKm, float heightKm, float[] data = null)
        {
            W = w; H = h; WidthKm = widthKm; HeightKm = heightKm;
            D = data ?? new float[w * h];
            if (D.Length != w * h) throw new ArgumentException("field size mismatch");
        }

        public float CellW => WidthKm / W;
        public float CellH => HeightKm / H;

        /// <summary>Bilinear sample at a world position (km).</summary>
        public float Sample(float x, float z)
        {
            float px = x / WidthKm * W - 0.5f, pz = z / HeightKm * H - 0.5f;
            int x0 = (int)Math.Floor(px), z0 = (int)Math.Floor(pz);
            float fx = px - x0, fz = pz - z0;
            int x1 = x0 + 1, z1 = z0 + 1;
            x0 = Clamp(x0, W); x1 = Clamp(x1, W); z0 = Clamp(z0, H); z1 = Clamp(z1, H);
            float a = D[z0 * W + x0], b = D[z0 * W + x1], c = D[z1 * W + x0], d = D[z1 * W + x1];
            return (a + (b - a) * fx) * (1 - fz) + (c + (d - c) * fx) * fz;
        }

        static int Clamp(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        /// <summary>Area-average (or bilinear when upsampling) to a new grid size.</summary>
        public Field Resample(int w, int h)
        {
            var f = new Field(w, h, WidthKm, HeightKm);
            if (w <= W && h <= H && W % w == 0 && H % h == 0)
            {
                int fx = W / w, fz = H / h;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                    {
                        float s = 0;
                        for (int j = 0; j < fz; j++)
                            for (int i = 0; i < fx; i++) s += D[(z * fz + j) * W + x * fx + i];
                        f.D[z * w + x] = s / (fx * fz);
                    }
                return f;
            }
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    f.D[z * w + x] = Sample((x + 0.5f) * WidthKm / w, (z + 0.5f) * HeightKm / h);
            return f;
        }
    }

    /// <summary>Everything the weather model needs to know about the world's climate.</summary>
    public sealed class WeatherInputs
    {
        public float WidthKm = 8192, HeightKm = 4096;
        public float LatSouth = 30, LatNorth = 67;
        /// <summary>Longitude span of the map in degrees (sets local solar time across the map).</summary>
        public float LongitudeSpan = 110f;

        public Field Land;      // 0..1 land fraction (lakes count as water)
        public Field Elev;      // mean land elevation, metres
        public Field PAnnual;   // mm / year
        public Field TSea;      // annual mean temperature reduced to sea level, °C
        public Field TAmp;      // seasonal half-range, °C
        public Field Ocean;     // 0..1 maritime influence
        public Field Monsoon;   // 0..1 share of rain brought by the summer monsoon
        // rainy season as a vector (so it interpolates smoothly across the new year):
        // rain factor = 1 + PCos·cos(2π d/365) + PSin·sin(2π d/365), |(PCos,PSin)| ≤ 0.9
        public Field PCos;
        public Field PSin;

        public float Lat(float z) => LatSouth + (LatNorth - LatSouth) * (z / HeightKm);
        public float ZOfLat(float lat) => (lat - LatSouth) / (LatNorth - LatSouth) * HeightKm;

        /// <summary>Local solar hour at longitude x for a given world clock hour (clock = middle of the map).</summary>
        public float LocalHour(float x, float clockHour)
        {
            float h = clockHour + (x / WidthKm - 0.5f) * LongitudeSpan / 15f;
            h %= 24f; if (h < 0) h += 24f;
            return h;
        }

        /// <summary>Climatological rainfall for a day of the year, mm/day.</summary>
        public float ClimatePrecipDay(float x, float z, float dayOfYear)
        {
            float pa = PAnnual.Sample(x, z);
            double a = 2 * Math.PI * dayOfYear / 365.0;
            float c = PCos != null ? PCos.Sample(x, z) : 0f, s = PSin != null ? PSin.Sample(x, z) : 0f;
            return pa / 365f * Math.Max(0.05f, 1f + c * (float)Math.Cos(a) + s * (float)Math.Sin(a));
        }
    }
}
