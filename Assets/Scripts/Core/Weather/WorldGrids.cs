using System;

namespace Simulation.Weather
{
    /// <summary>Coarse grids the weather model needs, built from the full-resolution world (shared by game and generator).</summary>
    public static class WorldGrids
    {
        /// <summary>
        /// Land fraction (lakes count as water) and mean land elevation on a coarse grid, from the 16-bit heightmap
        /// (rows south-first). heightAt converts a raw sample to metres.
        /// </summary>
        public static void LandAndElevation(ushort[] heights, int w, int h, float minM, float maxM, byte[] lakeDepth,
                                            int gw, int gh, out float[] land, out float[] elev)
        {
            land = new float[gw * gh]; elev = new float[gw * gh];
            int fx = w / gw, fz = h / gh;
            float scale = (maxM - minM) / 65535f;
            var L = land; var E = elev;
            System.Threading.Tasks.Parallel.For(0, gh, z =>
            {
                for (int x = 0; x < gw; x++)
                {
                    int nl = 0; float se = 0;
                    for (int j = 0; j < fz; j++)
                    {
                        int row = (z * fz + j) * w + x * fx;
                        for (int i = 0; i < fx; i++)
                        {
                            float m = minM + heights[row + i] * scale;
                            if (m > 0 && (lakeDepth == null || lakeDepth[row + i] == 0)) { nl++; se += m; }
                        }
                    }
                    L[z * gw + x] = nl / (float)(fx * fz);
                    E[z * gw + x] = nl > 0 ? se / nl : 0f;
                }
            });
        }

        /// <summary>Most common land biome in each coarse cell (ocean / lake only if the cell has no land).</summary>
        public static byte[] BiomeMode(byte[] src, int bw, int bh, int gw, int gh)
        {
            var res = new byte[gw * gh];
            if (src == null || src.Length < bw * bh) return res;
            int fx = bw / gw, fz = bh / gh;
            System.Threading.Tasks.Parallel.For(0, gh, z =>
            {
                var counts = new int[16];
                for (int x = 0; x < gw; x++)
                {
                    Array.Clear(counts, 0, 16);
                    for (int j = 0; j < fz; j++)
                        for (int i = 0; i < fx; i++) counts[src[(z * fz + j) * bw + x * fx + i] & 15]++;
                    int best = -1, bestC = 0;
                    for (int b = 2; b < 16; b++) if (counts[b] > bestC) { best = b; bestC = counts[b]; }
                    if (best < 0) best = counts[1] > counts[0] ? 1 : 0;
                    res[z * gw + x] = (byte)best;
                }
            });
            return res;
        }
    }
}
