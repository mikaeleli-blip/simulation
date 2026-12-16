using System;

namespace Simulation.Weather
{
    /// <summary>Sun geometry (FAO-56). dayOfYear is 0-based (0 = first day of Month 1).</summary>
    public static class Solar
    {
        static double Decl(double doy) => 0.409 * Math.Sin(2 * Math.PI * (doy + 1) / 365.0 - 1.39);

        /// <summary>Extraterrestrial radiation, MJ m⁻² day⁻¹.</summary>
        public static float Ra(float latDeg, float dayOfYear)
        {
            double phi = latDeg * Math.PI / 180.0;
            double dr = 1 + 0.033 * Math.Cos(2 * Math.PI * (dayOfYear + 1) / 365.0);
            double d = Decl(dayOfYear);
            double x = -Math.Tan(phi) * Math.Tan(d);
            double ws = x <= -1 ? Math.PI : x >= 1 ? 0 : Math.Acos(x);
            double ra = 24 * 60 / Math.PI * 0.0820 * dr * (ws * Math.Sin(phi) * Math.Sin(d) + Math.Cos(phi) * Math.Cos(d) * Math.Sin(ws));
            return (float)Math.Max(0, ra);
        }

        /// <summary>Hours of daylight.</summary>
        public static float DayLength(float latDeg, float dayOfYear)
        {
            double phi = latDeg * Math.PI / 180.0;
            double x = -Math.Tan(phi) * Math.Tan(Decl(dayOfYear));
            double ws = x <= -1 ? Math.PI : x >= 1 ? 0 : Math.Acos(x);
            return (float)(24 / Math.PI * ws);
        }

        /// <summary>Hargreaves reference evapotranspiration, mm/day.</summary>
        public static float Hargreaves(float raMJ, float tMean, float tMax, float tMin)
        {
            float range = Math.Max(0f, tMax - tMin);
            return Math.Max(0f, 0.0023f * 0.408f * raMJ * (tMean + 17.8f) * (float)Math.Sqrt(range));
        }
    }

    /// <summary>Cheap smooth 3D value noise in about [-1, 1] (for slow weather wobble).</summary>
    public static class Noise3
    {
        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 8388608f - 1f;
            }
        }

        static float S(float t) => t * t * (3 - 2 * t);

        public static float Value(float x, float y, float z)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y), zi = (int)Math.Floor(z);
            float fx = S(x - xi), fy = S(y - yi), fz = S(z - zi);
            float Lerp(float a, float b, float t) => a + (b - a) * t;
            float c00 = Lerp(Hash(xi, yi, zi), Hash(xi + 1, yi, zi), fx);
            float c10 = Lerp(Hash(xi, yi + 1, zi), Hash(xi + 1, yi + 1, zi), fx);
            float c01 = Lerp(Hash(xi, yi, zi + 1), Hash(xi + 1, yi, zi + 1), fx);
            float c11 = Lerp(Hash(xi, yi + 1, zi + 1), Hash(xi + 1, yi + 1, zi + 1), fx);
            return Lerp(Lerp(c00, c10, fy), Lerp(c01, c11, fy), fz);
        }
    }
}
