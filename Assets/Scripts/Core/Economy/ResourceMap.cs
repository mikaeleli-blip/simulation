using System;
using System.Collections.Generic;
using Simulation.Weather;
using Simulation.Settlements;

namespace Simulation.Economy
{
    /// <summary>The traded goods of the first trade slice (resources.md §2, reduced; values in d from resources.md).</summary>
    public enum Good : byte { Salt, Iron, Timber, Stone, Cloth, Fish, Horses, Furs, Wine, Silver, Mithril, Adamantine, Ironwood }

    public static class Goods
    {
        public const int Count = 13;
        public static readonly string[] Name = { "salt", "iron", "timber", "stone", "cloth", "fish", "horses", "furs", "wine", "silver", "mithril", "adamantine", "ironwood" };
        /// <summary>Value of one unit in pennies (a unit ≈ one household's yearly need where there is one).</summary>
        public static readonly float[] Value = { 5f, 6f, 21f, 5f, 60f, 6f, 100f, 60f, 20f, 240f, 9000f, 4000f, 600f };
        /// <summary>How far a unit is worth carrying overland (km); by water six times as far (settlements.md §6.2).</summary>
        public static readonly float[] RangeKm = { 600f, 600f, 40f, 30f, 1500f, 250f, 1500f, 3000f, 800f, 5000f, 8000f, 8000f, 1000f };
        /// <summary>Need per household a year (everyone) and per non-farming household (burghers' extra basket).</summary>
        public static readonly float[] NeedHh = { 1f, 1f, 1f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f };
        public static readonly float[] NeedBurgher = { 0f, 0.5f, 0f, 0f, 0.5f, 0.6f, 0.05f, 0.1f, 0.5f, 0.03f, 0.0005f, 0.001f, 0.01f };
        /// <summary>Units a household with full access makes a year when it works the resource part-time.</summary>
        public static readonly float[] MakePerHh = { 6f, 3f, 3f, 0f, 1.6f, 2f, 0.15f, 0.3f, 1.5f, 0.05f, 0f, 0f, 0f };
        public static bool Luxury(int g) => NeedHh[g] == 0f;

        // ---- supply and demand (trade.md "Prices")
        /// <summary>Price elasticity of demand: how much less people buy when it is dear (salt hardly, wine a lot).</summary>
        public static readonly float[] Ed = { 0.3f, 0.4f, 0.5f, 0.7f, 0.6f, 0.8f, 1.0f, 1.2f, 1.2f, 1.0f, 0.8f, 0.8f, 1.0f };
        /// <summary>Price elasticity of supply: how much more is made the next year when it is dear (0: a finite lode).</summary>
        public static readonly float[] Es = { 0.6f, 0.5f, 0.8f, 0.8f, 0.6f, 0.6f, 0.3f, 0.5f, 0.4f, 0.3f, 0f, 0f, 0.3f };
        /// <summary>Share of a market's stock lost a year: fish rot, wine sours, horses age; salt, iron and silver keep.</summary>
        public static readonly float[] Decay = { 0.05f, 0.03f, 0.1f, 0f, 0.1f, 0.5f, 0.15f, 0.15f, 0.3f, 0f, 0f, 0f, 0.03f };
        /// <summary>Price bounds as a multiple of Value: a glut cannot push it below a quarter, a famine of it above six times.</summary>
        public const float PriceLo = 0.25f, PriceHi = 6f;
        /// <summary>Merchants hold a quarter-year's sales in store; they carry goods only for a tenth over cost and carriage.</summary>
        public const float StockShare = 0.25f, Margin = 1.1f;

        /// <summary>The price at which what is on hand (a) clears against what people would buy at the usual price (d).</summary>
        public static float ClearingPrice(int g, float d, float a)
        {
            if (d <= 0f) return Value[g] * PriceLo;
            if (a <= 0f) return Value[g] * PriceHi;
            float r = (float)Math.Pow((1f + StockShare) * d / a, 1.0 / Ed[g]);
            return Value[g] * Math.Max(PriceLo, Math.Min(PriceHi, r));
        }

        // ---- grain (bread corn), priced monthly at each market
        /// <summary>Usual price of grain, d per kg (resources.md: wheat 0.34, barley 0.31, rye 0.29).</summary>
        public const float GrainD = 0.3f;
        /// <summary>Gregory King's law for grain: demand elasticity 0.3 plus farmers' sales 0.1 → price ∝ (wanted / offered)^2.5,
        /// so a tenth short is ~+30 %, a third short ~×2.7, half short ~×5.7.</summary>
        public const float GrainEd = 0.3f, GrainEs = 0.1f, GrainLo = 0.5f, GrainHi = 8f;
    }

    /// <summary>A rare fantasy deposit (resources.md §3): finite metal that causes rushes.</summary>
    public sealed class Deposit { public Good Kind; public int Cell; public float X, Z, LeftKg; public bool Found; }

    /// <summary>
    /// Where resources are (the M3 "deposits, forests, fisheries" layer), on the 16 km weather grid: abundance 0..1 per
    /// good from geology-like rules on the generated world — relief, biome, climate, coast and rivers — with patchy
    /// value noise for ore bodies. Built once at start (~0.2 s).
    /// </summary>
    public sealed class ResourceMap
    {
        public readonly int W, H;
        public readonly byte[][] Abundance;           // [good][cell] 0..255
        public readonly List<Deposit> Deposits = new List<Deposit>();
        readonly WeatherModel wm;

        public float Get(Good g, int cell) => Abundance[(int)g][cell] / 255f;

        static float Smooth(float a, float b, float x) { float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

        /// <summary>Smooth value noise at a scale of `cells`, 0..1, deterministic for (seed, salt).</summary>
        static float Noise(int i, int j, float cells, ulong seed, uint salt)
        {
            float x = i / cells, y = j / cells;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            float H(int a, int b) => (Rng.Mix(seed ^ ((ulong)salt << 40) ^ ((ulong)(uint)a << 20) ^ (ulong)(uint)b) >> 40) / 16777216f;
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            float a0 = H(x0, y0) + (H(x0 + 1, y0) - H(x0, y0)) * sx;
            float a1 = H(x0, y0 + 1) + (H(x0 + 1, y0 + 1) - H(x0, y0 + 1)) * sx;
            return a0 + (a1 - a0) * sy;
        }

        public ResourceMap(WeatherModel weather, SiteMap sites, ulong seed)
        {
            wm = weather; W = wm.GW; H = wm.GH;
            int n = W * H;
            Abundance = new byte[Goods.Count][];
            for (int g = 0; g < Goods.Count; g++) Abundance[g] = new byte[n];
            // coast / river / lake shares from the 2 km site map
            var sea = new float[n]; var lake = new float[n]; var river = new float[n]; var nav = new float[n]; var cnt = new float[n];
            for (int c = 0; c < sites.W * sites.H; c++)
            {
                if (sites.Landmass[c] == 0) continue;
                int k = sites.WeatherCellOf(c); var f = sites.Flags[c];
                cnt[k]++;
                if ((f & SiteFlags.SeaNear) != 0) sea[k]++;
                if ((f & SiteFlags.LakeNear) != 0) lake[k]++;
                if ((f & SiteFlags.River) != 0) river[k]++;
                if ((f & SiteFlags.Navigable) != 0) nav[k]++;
            }
            foreach (int k in wm.Land)
            {
                int i = k % W, j = k / W;
                float e = wm.Elev[k], lo = e, hi = e;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= W || jj >= H || !wm.IsLand[jj * W + ii]) continue;
                        float v = wm.Elev[jj * W + ii]; lo = Math.Min(lo, v); hi = Math.Max(hi, v);
                    }
                float relief = hi - lo;
                var b = (Biome)wm.BiomeId[k];
                float tMean = wm.TSea[k] - 0.0065f * e;
                float c0 = Math.Max(1f, cnt[k]);
                float coast = Math.Min(1f, sea[k] / c0 * 3f), lakes = Math.Min(1f, lake[k] / c0 * 3f), rivers = Math.Min(1f, river[k] / c0 * 4f), navig = Math.Min(1f, nav[k] / c0 * 4f);
                bool forest = b == Biome.TemperateForest || b == Biome.BorealForest || b == Biome.TemperateRainforest || b == Biome.SubtropicalForest;
                float arid = wm.Aridity[k];

                // salt: sun-dried pans on warm, dry coasts; boiled brine on cool coasts; salt flats; rare brine springs / rock salt
                float solar = coast * Smooth(12f, 19f, tMean) * (1f - Smooth(0.6f, 1.4f, arid));
                float boiled = coast * 0.5f;
                float flats = b == Biome.Desert ? 0.5f * Noise(i, j, 6f, seed, 11) : 0f;
                float springs = Noise(i, j, 9f, seed, 12) > 0.80f ? 0.9f : 0f;   // brine springs and rock salt ("Hall" towns)
                Set(Good.Salt, k, Math.Max(Math.Max(solar, boiled), Math.Max(flats, springs)));
                // iron: rock ore in patches of hilly country; bog iron in wetland and northern forest; ironstone in patches of
                // lowland (most medieval iron came from small local bloomeries on bog ore and ironstone)
                float ore = Smooth(100f, 600f, relief) * Smooth(0.55f, 0.75f, Noise(i, j, 7f, seed, 21));
                float bog = (b == Biome.Wetland || b == Biome.BorealForest) ? 0.5f * Smooth(0.45f, 0.65f, Noise(i, j, 5f, seed, 22)) : 0f;
                bool lowland = b == Biome.TemperateForest || b == Biome.Grassland || b == Biome.Steppe || b == Biome.Mediterranean || b == Biome.TemperateRainforest;
                float stoneOre = lowland ? 0.4f * Smooth(0.55f, 0.72f, Noise(i, j, 6f, seed, 23)) : 0f;
                Set(Good.Iron, k, Math.Max(ore, Math.Max(bog, stoneOre)));
                // timber and stone
                float wood = forest ? 1f : b switch { Biome.Mediterranean => 0.45f, Biome.Savanna => 0.3f, Biome.Wetland => 0.4f, Biome.Grassland => 0.15f, Biome.Alpine => 0.2f, _ => 0.05f };
                Set(Good.Timber, k, wood);
                Set(Good.Stone, k, Math.Max(0.15f, Smooth(80f, 500f, relief)));
                // cloth from wool: open grazing land
                float wool = b switch { Biome.Grassland => 0.9f, Biome.Steppe => 0.8f, Biome.Mediterranean => 0.7f, Biome.Alpine => 0.6f, Biome.Savanna => 0.5f, Biome.TemperateForest => 0.35f, _ => 0.15f };
                Set(Good.Cloth, k, wool);
                Set(Good.Fish, k, Math.Max(coast, Math.Max(0.8f * lakes, Math.Max(0.6f * navig, 0.25f * rivers))));
                float horses = (b == Biome.Steppe || b == Biome.Grassland) ? (tMean < 12f ? 0.9f : 0.5f) : b == Biome.Savanna ? 0.3f : 0f;
                Set(Good.Horses, k, horses);
                float furs = b == Biome.BorealForest ? 1f : b == Biome.Tundra ? 0.7f : b == Biome.TemperateForest ? 0.25f : 0f;
                Set(Good.Furs, k, furs);
                float wine = b == Biome.Mediterranean ? 1f : (tMean > 11f && tMean < 18f && arid < 1.5f && arid > 0.5f && !forest) ? 0.4f : 0f;
                Set(Good.Wine, k, wine);
                float silver = Smooth(500f, 1500f, relief) * (Noise(i, j, 6f, seed, 31) > 0.82f ? 1f : 0f);
                Set(Good.Silver, k, silver);
                float iw = (b == Biome.TemperateRainforest || b == Biome.SubtropicalForest) ? 0.3f * Smooth(0.6f, 0.75f, Noise(i, j, 8f, seed, 41)) : 0f;
                Set(Good.Ironwood, k, iw);
            }
            // rare deposits: mithril in the highest ranges, adamantine along mountain belts
            var rng = new Rng(seed, Stream.Start, 77, 0);
            PlaceDeposits(Good.Mithril, 3 + rng.Int(6), k => wm.Elev[k] > 2000f, 50f, 500f, ref rng, sites);
            PlaceDeposits(Good.Adamantine, 5 + rng.Int(6), k => wm.Elev[k] > 1200f && Get(Good.Iron, k) > 0.3f, 200f, 2000f, ref rng, sites);
        }

        void Set(Good g, int k, float v) => Abundance[(int)g][k] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, v)) * 255f);

        void PlaceDeposits(Good g, int count, Func<int, bool> ok, float minKg, float maxKg, ref Rng rng, SiteMap sites)
        {
            var cands = new List<int>();
            foreach (int k in wm.Land) if (ok(k)) cands.Add(k);
            for (int t = 0; t < count && cands.Count > 0; t++)
            {
                int k = cands[rng.Int(cands.Count)];
                Deposits.Add(new Deposit { Kind = g, Cell = k, X = (k % W + 0.5f) * wm.CellW, Z = (k / W + 0.5f) * wm.CellH, LeftKg = rng.Range(minKg, maxKg) });
                Set(g, k, 1f);
            }
        }

        /// <summary>The best abundance of each good within `km` of (x, z), 0..255 each, into `into`.</summary>
        public void Reach(float x, float z, float km, byte[] into, int offset)
        {
            for (int g = 0; g < Goods.Count; g++) into[offset + g] = 0;
            int ci = (int)(x / wm.CellW), cj = (int)(z / wm.CellH);
            int r = Math.Max(1, (int)Math.Ceiling(km / wm.CellW));
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    int i = ci + di, j = cj + dj;
                    if (i < 0 || j < 0 || i >= W || j >= H) continue;
                    float dx = (i + 0.5f) * wm.CellW - x, dz = (j + 0.5f) * wm.CellH - z;
                    if (dx * dx + dz * dz > (km + 8f) * (km + 8f)) continue;
                    int k = j * W + i;
                    for (int g = 0; g < Goods.Count; g++) { byte v = Abundance[g][k]; if (v > into[offset + g]) into[offset + g] = v; }
                }
        }

        /// <summary>A short description of what lies at a weather cell, for the inspector.</summary>
        public string Describe(int k)
        {
            var parts = new List<string>();
            for (int g = 0; g < Goods.Count; g++)
            {
                float v = Abundance[g][k] / 255f;
                if (g == (int)Good.Stone && v < 0.4f) continue;
                if (g == (int)Good.Cloth) { if (v >= 0.6f) parts.Add(v >= 0.85f ? "rich wool pasture" : "wool pasture"); continue; }
                if (v < 0.3f) continue;
                string name = g switch { (int)Good.Iron => "iron ore", (int)Good.Silver => "silver", (int)Good.Mithril => "MITHRIL", (int)Good.Adamantine => "ADAMANTINE", (int)Good.Timber => "timber", _ => Goods.Name[g] };
                parts.Add(v >= 0.75f ? (g == (int)Good.Timber || g == (int)Good.Stone ? $"plenty of {name}" : $"rich {name}") : name);
            }
            return parts.Count == 0 ? "" : string.Join(", ", parts);
        }
    }
}
