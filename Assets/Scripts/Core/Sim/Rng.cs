using System;

namespace Simulation
{
    /// <summary>Named random streams, so results never depend on update order or threads (founding.md §10.3).</summary>
    public enum Stream : uint { Start = 1, Demography = 2, Founding = 3, Hazard = 4, Names = 5, Harvest = 6, Culture = 7, CultureDrift = 8, Language = 9, Faith = 10 }

    /// <summary>
    /// Counter-based random numbers: a stream is a SplitMix64 hash of (world seed, stream, id, counter), so the same
    /// settlement in the same month always draws the same numbers.
    /// </summary>
    public struct Rng
    {
        ulong state;

        public Rng(ulong seed, Stream stream, long id, long counter)
        {
            state = Mix(seed ^ Mix((ulong)stream * 0x9E3779B97F4A7C15UL ^ Mix((ulong)id + 0x632BE59BD9B4E019UL) ^ Mix((ulong)counter * 0xD1B54A32D192ED03UL)));
        }

        public static ulong Mix(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public ulong NextULong() { state += 0x9E3779B97F4A7C15UL; return Mix(state); }

        /// <summary>Uniform in [0, 1).</summary>
        public float Float() => (NextULong() >> 40) * (1f / 16777216f);
        public double Double() => (NextULong() >> 11) * (1.0 / 9007199254740992.0);
        public float Range(float a, float b) => a + (b - a) * Float();
        public int Int(int n) => n <= 1 ? 0 : (int)((NextULong() >> 33) % (ulong)n);
        public bool Chance(float p) => Float() < p;

        /// <summary>Standard normal (Box–Muller).</summary>
        public float Normal()
        {
            double u = Math.Max(1e-12, Double()), v = Double();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v));
        }

        /// <summary>Poisson draw: exact below 30, normal approximation above.</summary>
        public int Poisson(float lambda)
        {
            if (lambda <= 0f) return 0;
            if (lambda < 30f)
            {
                double l = Math.Exp(-lambda), p = 1.0;
                int k = 0;
                do { k++; p *= Double(); } while (p > l && k < 200);
                return k - 1;
            }
            return Math.Max(0, (int)Math.Round(lambda + Math.Sqrt(lambda) * Normal()));
        }
    }
}
