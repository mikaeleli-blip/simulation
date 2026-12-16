using System;
using System.Collections.Generic;

namespace Simulation.Weather
{
    public enum StormKind : byte { Cyclone, TradeWave, Monsoon, Convective, Shower }

    /// <summary>A moving weather system. Positions/velocities in km and km per day.</summary>
    public struct Storm
    {
        public StormKind Kind;
        public float X, Z, Vx, Vz;
        public float SigmaNS, SigmaEW;   // gaussian footprint radii (km)
        public float Age, Life;          // hours
        public float Peak;               // relative rain intensity at maturity
    }

    /// <summary>Small deterministic RNG (same results in Unity/Mono and .NET).</summary>
    public sealed class Rng
    {
        ulong s;
        public Rng(int seed) { s = (ulong)(seed * 2654435761L) ^ 0x9E3779B97F4A7C15UL; if (s == 0) s = 1; }
        public ulong Next() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return s; }
        public float Float() => (Next() >> 40) / 16777216f;                       // [0,1)
        public float Range(float a, float b) => a + (b - a) * Float();
        public float Normal() { float u = Math.Max(1e-6f, Float()), v = Float(); return (float)(Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v)); }
        public int Poisson(float mean)
        {
            if (mean <= 0) return 0;
            if (mean > 30) return Math.Max(0, (int)Math.Round(mean + Math.Sqrt(mean) * Normal()));
            double L = Math.Exp(-mean), p = 1; int k = 0;
            do { k++; p *= Float(); } while (p > L);
            return k - 1;
        }
    }

    /// <summary>
    /// The world's moving weather: mid-latitude cyclones riding the westerlies (further south in winter, bringing the
    /// Mediterranean its winter rain), easterly trade-wind waves in the south, summer monsoon depressions on monsoon
    /// coasts, afternoon thunderstorms over warm humid land, and scattered showers everywhere.
    /// The model only decides WHEN and WHERE it rains; how much (on average) comes from the climate, via
    /// <see cref="WeatherModel"/>'s calibration against the long-term mean of this field.
    /// </summary>
    public sealed class StormModel
    {
        readonly WeatherInputs inp;
        readonly Rng rng;
        public readonly List<Storm> Storms = new List<Storm>(512);
        public double TimeHours;

        public StormModel(WeatherInputs inputs, int seed) { inp = inputs; rng = new Rng(seed); }

        /// <summary>0 at the coldest point of the year, 1 at the warmest.</summary>
        public static float Summer(float dayOfYear) => 0.5f + 0.5f * WorldClock.SeasonalFactor(dayOfYear);

        float PrevailingVx(float z) => inp.Lat(z) >= 36f ? 450f : -350f;   // km/day

        public void Step(float dtHours, float dayOfYear)
        {
            float dtDays = dtHours / 24f;
            for (int i = Storms.Count - 1; i >= 0; i--)
            {
                var s = Storms[i];
                s.Age += dtHours;
                s.X += s.Vx * dtDays; s.Z += s.Vz * dtDays;
                if (s.Age >= s.Life || s.X < -1500 || s.X > inp.WidthKm + 1500 || s.Z < -800 || s.Z > inp.HeightKm + 800)
                    Storms.RemoveAt(i);
                else Storms[i] = s;
            }
            Spawn(dtDays, dayOfYear);
            TimeHours += dtHours;
        }

        void Spawn(float dtDays, float day)
        {
            float su = Summer(day);
            // ---- mid-latitude cyclones: storm track ~46°N in winter, ~54°N in summer; more and stronger in winter
            int n = rng.Poisson(3.4f * (1.3f - 0.55f * su) * dtDays);
            for (int k = 0; k < n; k++)
            {
                for (int tries = 0; tries < 8; tries++)
                {
                    float lat = 46f + 8f * su + 7f * rng.Normal();
                    if (lat < 33f || lat > 70f) continue;
                    float x = rng.Range(-600f, inp.WidthKm), z = inp.ZOfLat(lat);
                    float land = inp.Land.Sample(Math.Max(0, x), z);
                    if (rng.Float() > 1f - 0.45f * land) continue;          // most are born over the sea
                    Storms.Add(new Storm
                    {
                        Kind = StormKind.Cyclone, X = x, Z = z,
                        Vx = rng.Range(550f, 900f), Vz = rng.Range(0f, 160f),
                        SigmaNS = rng.Range(320f, 540f), SigmaEW = rng.Range(200f, 320f),
                        Life = rng.Range(72f, 144f), Peak = rng.Range(0.8f, 1.25f)
                    });
                    break;
                }
            }
            // ---- trade-wind waves in the far south, drifting west
            n = rng.Poisson(0.9f * (0.6f + 0.8f * su) * dtDays);
            for (int k = 0; k < n; k++)
            {
                float lat = rng.Range(29f, 38f);
                Storms.Add(new Storm
                {
                    Kind = StormKind.TradeWave, X = rng.Range(0f, inp.WidthKm + 600f), Z = inp.ZOfLat(lat),
                    Vx = rng.Range(-550f, -350f), Vz = rng.Range(-40f, 60f),
                    SigmaNS = rng.Range(220f, 360f), SigmaEW = rng.Range(260f, 400f),
                    Life = rng.Range(72f, 120f), Peak = rng.Range(0.6f, 1.0f)
                });
            }
            // ---- summer monsoon depressions on monsoon coasts, moving inland to the north-west
            float monsoonSeason = Smooth(0.55f, 0.85f, su);
            if (monsoonSeason > 0.01f && inp.Monsoon != null)
            {
                n = rng.Poisson(4.0f * monsoonSeason * dtDays);
                for (int k = 0; k < n; k++)
                {
                    for (int tries = 0; tries < 20; tries++)
                    {
                        float x = rng.Range(0f, inp.WidthKm), z = rng.Range(0f, inp.HeightKm);
                        if (rng.Float() * 0.6f > inp.Monsoon.Sample(x, z)) continue;
                        Storms.Add(new Storm
                        {
                            Kind = StormKind.Monsoon, X = x, Z = z,
                            Vx = rng.Range(-380f, -180f), Vz = rng.Range(20f, 140f),
                            SigmaNS = rng.Range(240f, 380f), SigmaEW = rng.Range(240f, 380f),
                            Life = rng.Range(96f, 168f), Peak = rng.Range(0.9f, 1.4f)
                        });
                        break;
                    }
                }
            }
            // ---- afternoon thunderstorms over warm, humid land (mostly summer)
            n = rng.Poisson(300f * su * su * dtDays);
            for (int k = 0; k < n; k++)
            {
                for (int tries = 0; tries < 6; tries++)
                {
                    float x = rng.Range(0f, inp.WidthKm), z = rng.Range(0f, inp.HeightKm);
                    if (inp.Land.Sample(x, z) < 0.5f) continue;
                    float tNow = inp.TSea.Sample(x, z) + inp.TAmp.Sample(x, z) * WorldClock.SeasonalFactor(day);
                    float p = inp.PAnnual.Sample(x, z);
                    float accept = Smooth(12f, 24f, tNow) * (p / (p + 450f));
                    if (rng.Float() > accept) continue;
                    Storms.Add(new Storm
                    {
                        Kind = StormKind.Convective, X = x, Z = z,
                        Vx = PrevailingVx(z) * rng.Range(0.4f, 0.9f), Vz = rng.Range(-60f, 60f),
                        SigmaNS = rng.Range(40f, 85f), SigmaEW = rng.Range(40f, 85f),
                        Life = rng.Range(6f, 18f), Peak = rng.Range(1.5f, 2.6f)
                    });
                    break;
                }
            }
            // ---- scattered showers everywhere on land (keeps every place's rain possible, even deserts)
            n = rng.Poisson(140f * dtDays);
            for (int k = 0; k < n; k++)
            {
                for (int tries = 0; tries < 6; tries++)
                {
                    float x = rng.Range(0f, inp.WidthKm), z = rng.Range(0f, inp.HeightKm);
                    if (inp.Land.Sample(x, z) < 0.5f) continue;
                    Storms.Add(new Storm
                    {
                        Kind = StormKind.Shower, X = x, Z = z,
                        Vx = PrevailingVx(z) * rng.Range(0.3f, 0.8f), Vz = rng.Range(-50f, 50f),
                        SigmaNS = rng.Range(50f, 90f), SigmaEW = rng.Range(50f, 90f),
                        Life = rng.Range(6f, 14f), Peak = rng.Range(0.3f, 0.6f)
                    });
                    break;
                }
            }
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }

        float[] rowW = new float[0], colW = new float[0];

        /// <summary>
        /// Rasterise the storms onto a grid (rows south-first). rain += relative rain intensity; warm += signed
        /// warm-sector (+) / cold-air (−) indicator from cyclones and trade waves. offsetHours extrapolates
        /// positions forward from the last Step (for smooth visuals between steps).
        /// </summary>
        public void Stamp(float[] rain, float[] warm, int gw, int gh, float offsetHours, float clockHour)
        {
            Array.Clear(rain, 0, rain.Length);
            if (warm != null) Array.Clear(warm, 0, warm.Length);
            float cw = inp.WidthKm / gw, ch = inp.HeightKm / gh;
            if (rowW.Length < gh) rowW = new float[gh];
            if (colW.Length < gw) colW = new float[gw];
            float od = offsetHours / 24f;
            foreach (var s0 in Storms)
            {
                float age = s0.Age + offsetHours;
                if (age >= s0.Life) continue;
                float x = s0.X + s0.Vx * od, z = s0.Z + s0.Vz * od;
                float life = age / s0.Life;
                float I = s0.Peak * (float)Math.Sin(Math.PI * Math.Max(0.02f, life));
                if (s0.Kind == StormKind.Convective)
                {
                    // thunderstorms peak in the afternoon (local solar time)
                    float lh = inp.LocalHour(x, clockHour + offsetHours);
                    I *= 0.3f + 0.7f * Math.Max(0f, (float)Math.Cos(2 * Math.PI * (lh - 16f) / 24f));
                }
                float rx = 2.6f * s0.SigmaEW, rz = 2.6f * s0.SigmaNS;
                int x0 = Math.Max(0, (int)((x - rx) / cw)), x1 = Math.Min(gw - 1, (int)((x + rx) / cw));
                int z0 = Math.Max(0, (int)((z - rz) / ch)), z1 = Math.Min(gh - 1, (int)((z + rz) / ch));
                if (x0 > x1 || z0 > z1) continue;
                for (int j = z0; j <= z1; j++) { float dz = ((j + 0.5f) * ch - z) / s0.SigmaNS; rowW[j] = (float)Math.Exp(-0.5f * dz * dz); }
                for (int i = x0; i <= x1; i++) { float dx = ((i + 0.5f) * cw - x) / s0.SigmaEW; colW[i] = (float)Math.Exp(-0.5f * dx * dx); }
                bool front = warm != null && (s0.Kind == StormKind.Cyclone || s0.Kind == StormKind.TradeWave);
                for (int j = z0; j <= z1; j++)
                {
                    float rj = I * rowW[j];
                    if (rj < 1e-4f) continue;
                    int row = j * gw;
                    for (int i = x0; i <= x1; i++) rain[row + i] += rj * colW[i];
                    if (front)
                        for (int i = x0; i <= x1; i++)
                        {
                            // east of the low: warm, moist air drawn up from the south; west: cold air behind the front
                            float dx = ((i + 0.5f) * cw - x) / s0.SigmaEW;
                            warm[row + i] += rj * colW[i] * Math.Max(-1.6f, Math.Min(1.6f, dx)) * 1.2f;
                        }
                }
            }
        }
    }
}
