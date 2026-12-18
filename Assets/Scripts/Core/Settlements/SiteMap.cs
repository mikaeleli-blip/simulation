using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Simulation.Weather;

namespace Simulation.Settlements
{
    /// <summary>What the site map is built from (filled by the game or a headless run).</summary>
    public sealed class SiteInputs
    {
        public float WidthKm = 8192, HeightKm = 4096;
        public ushort[] Heights; public int HW, HH; public float MinH, MaxH;   // 1 km heightmap, rows south-first
        public byte[] Biome; public int BW, BH;                                // biome grid (2 km), rows south-first
        public float[][] RiverPoints;                                          // per river: x0, z0, x1, z1, … (km)
        public float[][] RiverQ;                                               // per river point: discharge m³/s
        public WeatherModel Weather;                                           // crop regimes and aridity (16 km)
    }

    [Flags] public enum SiteFlags : byte { None = 0, River = 1, Navigable = 2, SeaNear = 4, LakeNear = 8, Floodplain = 16, Fresh = 32, LakeShore = 64 }

    /// <summary>
    /// The 2 km site raster of founding.md §2.2: static suitability S for a farming village, usable share of the land,
    /// water and access flags, and landmass ids. Read-only after it is built (~1 s on a desktop).
    /// </summary>
    public sealed class SiteMap
    {
        public readonly int W, H;
        public readonly float CellKm;
        public readonly byte[] Score;          // S / 1.1 × 255
        public readonly byte[] Usable;         // usable share of the cell's 400 ha × 255
        public readonly byte[] BiomeId;
        public readonly SiteFlags[] Flags;
        public readonly ushort[] Landmass;     // 0 = water
        public readonly byte[] Cost10;         // foot travel cost × 10 (Travel.TerrainCost: 10 open flat land … 255), 0 water
        public float[] LandmassKm2;            // by landmass id
        readonly int[] wcCol, wcRow;
        readonly int weatherW;

        public float S(int c) => Score[c] * (1.1f / 255f);
        public float UsableHa(int c) => Usable[c] * (400f / 255f);
        public int Cell(float x, float z)
        {
            int i = Math.Max(0, Math.Min(W - 1, (int)(x / CellKm))), j = Math.Max(0, Math.Min(H - 1, (int)(z / CellKm)));
            return j * W + i;
        }
        public bool InBounds(float x, float z) => x >= 0 && z >= 0 && x < W * CellKm && z < H * CellKm;
        public float CentreX(int c) => (c % W + 0.5f) * CellKm;
        public float CentreZ(int c) => (c / W + 0.5f) * CellKm;
        public int WeatherCellOf(int c) => wcRow[c / W] * weatherW + wcCol[c % W];

        static bool IsForest(byte b) => b == (byte)Biome.TemperateForest || b == (byte)Biome.BorealForest ||
                                        b == (byte)Biome.TemperateRainforest || b == (byte)Biome.SubtropicalForest;

        /// <summary>Share of the cell under trees (for clearing speed and the founding Clear term).</summary>
        public float ForestShare(int c)
        {
            byte b = BiomeId[c];
            if (IsForest(b)) return 0.85f;
            return b switch { (byte)Biome.Mediterranean => 0.35f, (byte)Biome.Savanna => 0.25f, (byte)Biome.Wetland => 0.3f, _ => 0.05f };
        }

        /// <summary>Hectares a household clears in a year while also farming (founding.md §6.2).</summary>
        public float ClearRate(int c)
        {
            switch ((Biome)BiomeId[c])
            {
                case Biome.Grassland: case Biome.Steppe: case Biome.Savanna: return 3f;
                case Biome.Mediterranean: return 1.5f;
                case Biome.TemperateForest: case Biome.BorealForest: return 0.8f;
                case Biome.TemperateRainforest: case Biome.SubtropicalForest: return 0.6f;
                case Biome.Wetland: return 0.35f;
                default: return 1f;
            }
        }

        static float Smooth(float a, float b, float x) { float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

        public SiteMap(SiteInputs inp)
        {
            W = inp.BW; H = inp.BH; CellKm = inp.WidthKm / W;
            int n = W * H;
            Score = new byte[n]; Usable = new byte[n]; BiomeId = inp.Biome; Flags = new SiteFlags[n]; Landmass = new ushort[n]; Cost10 = new byte[n];
            var wm = inp.Weather;
            weatherW = wm.GW;
            wcCol = new int[W]; wcRow = new int[H];
            for (int i = 0; i < W; i++) wcCol[i] = Math.Min(wm.GW - 1, (int)((i + 0.5f) * CellKm / wm.CellW));
            for (int j = 0; j < H; j++) wcRow[j] = Math.Min(wm.GH - 1, (int)((j + 0.5f) * CellKm / wm.CellH));

            // ---- elevation and land share per 2 km cell from the 1 km heightmap
            var elev = new float[n]; var land = new float[n];
            int fx = Math.Max(1, inp.HW / W), fz = Math.Max(1, inp.HH / H);
            float hs = (inp.MaxH - inp.MinH) / 65535f;
            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    float se = 0; int nl = 0;
                    for (int b = 0; b < fz; b++)
                    {
                        int row = (j * fz + b) * inp.HW + i * fx;
                        for (int a = 0; a < fx; a++) { float m = inp.MinH + inp.Heights[row + a] * hs; if (m > 0) { se += m; nl++; } }
                    }
                    int c = j * W + i;
                    land[c] = nl / (float)(fx * fz);
                    elev[c] = nl > 0 ? se / nl : 0f;
                }
            });

            // ---- rivers rasterised at 2 km (largest discharge in the cell)
            var riverQ = new float[n];
            if (inp.RiverPoints != null)
                for (int r = 0; r < inp.RiverPoints.Length; r++)
                {
                    var p = inp.RiverPoints[r]; var q = inp.RiverQ != null && r < inp.RiverQ.Length ? inp.RiverQ[r] : null;
                    int np = p.Length / 2;
                    for (int k = 0; k + 1 < np; k++)
                    {
                        float x0 = p[2 * k], z0 = p[2 * k + 1], x1 = p[2 * k + 2], z1 = p[2 * k + 3];
                        float qq = q != null && k < q.Length ? q[k] : 5f;
                        float len = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
                        int steps = Math.Max(1, (int)(len / (CellKm * 0.5f)));
                        for (int s = 0; s <= steps; s++)
                        {
                            float t = s / (float)steps;
                            int c = Cell(x0 + (x1 - x0) * t, z0 + (z1 - z0) * t);
                            if (qq > riverQ[c]) riverQ[c] = qq;
                        }
                    }
                }

            // ---- distances (in cells, capped) to fresh water, sea, lakes and big rivers
            bool IsWaterB(int c) => BiomeId[c] <= (byte)Biome.Lake || land[c] < 0.5f;
            var fresh = Distance(n, c => riverQ[c] >= 3f || (BiomeId[c] == (byte)Biome.Lake), 3);
            var sea = Distance(n, c => BiomeId[c] == (byte)Biome.Ocean, 2);
            var lake = Distance(n, c => BiomeId[c] == (byte)Biome.Lake, 2);
            var nav = Distance(n, c => riverQ[c] >= 150f, 2);

            // ---- woodland share within ~6 km (7 × 7 cells) from a summed-area table
            var sat = new int[(W + 1) * (H + 1)];
            for (int j = 0; j < H; j++)
            {
                int run = 0;
                for (int i = 0; i < W; i++)
                {
                    run += IsForest(BiomeId[j * W + i]) ? 1 : 0;
                    sat[(j + 1) * (W + 1) + i + 1] = sat[j * (W + 1) + i + 1] + run;
                }
            }

            Parallel.For(0, H, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    int c = j * W + i;
                    byte b = BiomeId[c];
                    if (IsWaterB(c)) continue;
                    // slope at 2 km scale
                    float eL = elev[j * W + Math.Max(0, i - 1)], eR = elev[j * W + Math.Min(W - 1, i + 1)];
                    float eD = elev[Math.Max(0, j - 1) * W + i], eU = elev[Math.Min(H - 1, j + 1) * W + i];
                    float slope = (float)Math.Sqrt((eR - eL) * (eR - eL) + (eU - eD) * (eU - eD)) / (2f * CellKm * 1000f);
                    Cost10[c] = (byte)Math.Max(10, Math.Min(255, (int)Math.Round(10f * Travel.TerrainCost((Biome)b, slope, elev[c]))));

                    var f = SiteFlags.None;
                    if (riverQ[c] >= 3f) f |= SiteFlags.River;
                    if (nav[c] <= 2) f |= SiteFlags.Navigable;
                    if (sea[c] <= 2) f |= SiteFlags.SeaNear;
                    if (lake[c] <= 2) f |= SiteFlags.LakeNear;
                    if (lake[c] == 1) f |= SiteFlags.LakeShore;
                    if (fresh[c] <= 1) f |= SiteFlags.Fresh;
                    if (riverQ[c] >= 22f && slope < 0.01f) f |= SiteFlags.Floodplain;
                    Flags[c] = f;

                    // usable share: land, not too steep, not ice or bare rock
                    float bu = b switch
                    {
                        (byte)Biome.Glacier => 0f, (byte)Biome.Alpine => 0.35f, (byte)Biome.Tundra => 0.5f, (byte)Biome.Desert => 0.15f,
                        (byte)Biome.Beach => 0.5f, (byte)Biome.Wetland => 0.6f, _ => 1f
                    };
                    float usable = land[c] * bu * (1f - Smooth(0.12f, 0.3f, slope));
                    Usable[c] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, usable)) * 255f);

                    // ---- static score S (founding.md §2.2)
                    int wc = wcRow[j] * weatherW + wcCol[i];
                    var regime = wm.Crops.Regime[wc];
                    if (regime == CropRegime.None) continue;
                    float baseY = regime == CropRegime.WinterGrain ? 0.95f : regime == CropRegime.SpringGrain ? 0.75f : 0.9f;
                    float F = Math.Min(1.1f, baseY * WeatherModel.Fertility((Biome)b));
                    float aridity = wm.Aridity[wc];
                    float w = fresh[c] == 0 ? 1f : (f & SiteFlags.LakeShore) != 0 ? 0.9f : fresh[c] == 1 ? 0.8f : 0.25f + 0.5f * Smooth(0.3f, 0.8f, aridity);
                    float Wt = 0.45f + 0.55f * w;
                    float T = (1f - Smooth(0.04f, 0.25f, slope)) * (1f - Smooth(900f, 2200f, elev[c])) * (b == (byte)Biome.Wetland ? 0.5f : 1f);
                    float A = (f & SiteFlags.Floodplain) != 0 ? 1.1f : 1f;
                    int i0 = Math.Max(0, i - 3), i1 = Math.Min(W, i + 4), j0 = Math.Max(0, j - 3), j1 = Math.Min(H, j + 4);
                    float wood6 = (sat[j1 * (W + 1) + i1] - sat[j0 * (W + 1) + i1] - sat[j1 * (W + 1) + i0] + sat[j0 * (W + 1) + i0]) / (float)((i1 - i0) * (j1 - j0));
                    float M = 0.8f + 0.2f * (1f - Math.Abs(wood6 - 0.4f) / 0.6f);
                    float acc = Math.Max((f & SiteFlags.Navigable) != 0 ? 1f : 0f, Math.Max((f & SiteFlags.SeaNear) != 0 ? 0.8f : 0f, (f & SiteFlags.LakeNear) != 0 ? 0.5f : 0f));
                    float X = 1f + 0.15f * acc;
                    float S = F * Wt * T * A * M * X * Math.Min(1f, usable * 1.4f);
                    Score[c] = (byte)Math.Round(Math.Max(0f, Math.Min(1.1f, S)) / 1.1f * 255f);
                }
            });

            // ---- landmasses (4-connected land)
            var areas = new List<float> { 0f };
            var queue = new int[n];
            for (int c0 = 0; c0 < n; c0++)
            {
                if (Landmass[c0] != 0 || IsWaterB(c0)) continue;
                if (areas.Count >= ushort.MaxValue) break;
                ushort id = (ushort)areas.Count;
                int head = 0, tail = 0; queue[tail++] = c0; Landmass[c0] = id; int count = 0;
                while (head < tail)
                {
                    int c = queue[head++]; count++;
                    int x = c % W, z = c / W;
                    if (x > 0) Visit(c - 1); if (x < W - 1) Visit(c + 1); if (z > 0) Visit(c - W); if (z < H - 1) Visit(c + W);
                }
                areas.Add(count * CellKm * CellKm);
                void Visit(int k) { if (Landmass[k] == 0 && !IsWaterB(k)) { Landmass[k] = id; queue[tail++] = k; } }
            }
            LandmassKm2 = areas.ToArray();
        }

        /// <summary>Multi-source breadth-first distance in cells (4-connected), capped at max + 1.</summary>
        byte[] Distance(int n, Func<int, bool> source, int max)
        {
            var d = new byte[n];
            for (int k = 0; k < n; k++) d[k] = 255;
            var q = new List<int>();
            for (int k = 0; k < n; k++) if (source(k)) { d[k] = 0; q.Add(k); }
            for (int step = 1; step <= max; step++)
            {
                var next = new List<int>();
                foreach (int c in q)
                {
                    int x = c % W, z = c / W;
                    void T(int k) { if (d[k] == 255) { d[k] = (byte)step; next.Add(k); } }
                    if (x > 0) T(c - 1); if (x < W - 1) T(c + 1); if (z > 0) T(c - W); if (z < H - 1) T(c + W);
                }
                q = next;
            }
            return d;
        }
    }
}
