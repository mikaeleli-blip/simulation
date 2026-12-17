using System;
using System.Collections.Generic;
using Simulation.Weather;

namespace Simulation.Settlements
{
    /// <summary>
    /// Year 1 BE (founding.md §3): ~3,000 farming places, 80 % in 12–16 dense cores (each with a dense heart of
    /// ~20 % of its villages within 15 km of its best spot) and 20 % in ~100 scattered pockets; most land empty.
    /// </summary>
    public static class WorldStart
    {
        public struct Core { public float X, Z, Score; public int Best; public CropRegime Regime; public bool Med; public int People; }

        public static List<Core> Seed(SettlementSim sim, long day, int villages = 3000, int maxCores = 14)
        {
            var sites = sim.Sites; var wm = sim.Weather;
            var rng = new Rng(sim.Seed, Stream.Start, 0, 0);
            int year = SettlementSim.YearOf(day);

            // ---- regional score on 16 km blocks: blur(good) × blur(S), σ ≈ 50 km
            const int Bk = 8;                                    // 8 × 2 km = 16 km
            int bw = sites.W / Bk, bh = sites.H / Bk;
            var meanS = new float[bw * bh]; var good = new float[bw * bh]; var land = new ushort[bw * bh];
            for (int j = 0; j < bh; j++)
                for (int i = 0; i < bw; i++)
                {
                    float sum = 0, g = 0; int best = -1; float bs = -1;
                    for (int b = 0; b < Bk; b++)
                        for (int a = 0; a < Bk; a++)
                        {
                            int c = (j * Bk + b) * sites.W + i * Bk + a;
                            float s = sites.S(c);
                            sum += s; if (s >= 0.6f) g++;
                            if (sites.Landmass[c] != 0 && s > bs) { bs = s; best = c; }
                        }
                    meanS[j * bw + i] = sum / (Bk * Bk); good[j * bw + i] = g / (Bk * Bk);
                    land[j * bw + i] = best >= 0 ? sites.Landmass[best] : (ushort)0;
                }
            var bS = Blur(meanS, bw, bh, 3.1f); var bG = Blur(good, bw, bh, 3.1f);
            var reg = new float[bw * bh];
            for (int k = 0; k < reg.Length; k++) reg[k] = bS[k] * bG[k];

            // ---- peaks in a 500 km window, best first
            var peaks = new List<int>();
            const int Win = 15;
            for (int j = 0; j < bh; j++)
                for (int i = 0; i < bw; i++)
                {
                    int k = j * bw + i;
                    if (reg[k] <= 0f || land[k] == 0) continue;
                    bool max = true;
                    for (int b = Math.Max(0, j - Win); b <= Math.Min(bh - 1, j + Win) && max; b++)
                        for (int a = Math.Max(0, i - Win); a <= Math.Min(bw - 1, i + Win); a++)
                            if (reg[b * bw + a] > reg[k]) { max = false; break; }
                    if (max) peaks.Add(k);
                }
            peaks.Sort((a, b) => reg[b].CompareTo(reg[a]));
            float top = peaks.Count > 0 ? reg[peaks[0]] : 0f;

            var cores = new List<Core>();
            var perLand = new Dictionary<ushort, int>();
            bool Accept(int k)
            {
                float x = (k % bw + 0.5f) * Bk * sites.CellKm, z = (k / bw + 0.5f) * Bk * sites.CellKm;
                ushort lm = land[k];
                if (sites.LandmassKm2[lm] < 50000f) return false;
                if (perLand.TryGetValue(lm, out int nc) && nc >= 4) return false;
                foreach (var o in cores) if ((o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z) < 700f * 700f) return false;
                // best 2 km cell within ~30 km
                int best = -1; float bs = -1;
                int ci = (int)(x / sites.CellKm), cj = (int)(z / sites.CellKm);
                for (int b = -15; b <= 15; b++)
                    for (int a = -15; a <= 15; a++)
                    {
                        int ii = ci + a, jj = cj + b;
                        if (ii < 0 || jj < 0 || ii >= sites.W || jj >= sites.H) continue;
                        int c = jj * sites.W + ii;
                        if (sites.Landmass[c] != lm) continue;
                        float s = sites.S(c);
                        if (s > bs) { bs = s; best = c; }
                    }
                if (best < 0 || bs < 0.5f) return false;
                int wc = sites.WeatherCellOf(best);
                cores.Add(new Core { X = x, Z = z, Score = reg[k], Best = best, Regime = wm.Crops.Regime[wc], Med = sites.BiomeId[best] == (byte)Biome.Mediterranean });
                perLand[lm] = nc + 1;
                return true;
            }
            var used = new HashSet<int>();
            foreach (int k in peaks)
            {
                if (cores.Count >= 8) break;
                if (reg[k] < 0.15f * top) break;
                if (Accept(k)) used.Add(k);
            }
            // climate diversity: winter, spring, monsoon grain and a Mediterranean coast each at least once
            bool Has(Func<Core, bool> f) { foreach (var c in cores) if (f(c)) return true; return false; }
            Func<Core, bool>[] wants = { c => c.Regime == CropRegime.SpringGrain, c => c.Regime == CropRegime.SummerGrain, c => c.Med };
            foreach (var want in wants)
            {
                if (cores.Count >= maxCores || Has(want)) continue;
                foreach (int k in peaks)
                {
                    if (used.Contains(k) || reg[k] < 0.05f * top) continue;
                    int n0 = cores.Count;
                    if (!Accept(k)) continue;
                    if (want(cores[cores.Count - 1])) { used.Add(k); break; }
                    cores.RemoveAt(cores.Count - 1);
                    var lm = land[k]; perLand[lm]--;
                }
            }
            foreach (int k in peaks)
            {
                if (cores.Count >= maxCores) break;
                if (used.Contains(k) || reg[k] < 0.15f * top) continue;
                if (Accept(k)) used.Add(k);
            }

            // ---- peoples (placeholder for culture.md): one per core
            for (int ci = 0; ci < cores.Count; ci++)
            {
                var c = cores[ci];
                var p = PlaceNames.NewPeople(sim.Peoples, c.X, c.Z, c.Regime, (Biome)sites.BiomeId[c.Best], ref rng);
                c.People = p.Id; cores[ci] = c;
            }

            // ---- villages in cores
            int inCores = (int)(villages * 0.8f);
            int total = 0;
            for (int ci = 0; ci < cores.Count; ci++)
            {
                var c = cores[ci];
                int quota = inCores / Math.Max(1, cores.Count);
                int heart = quota / 5;
                float bx = sites.CentreX(c.Best), bz = sites.CentreZ(c.Best);
                int got = Scatter(sim, bx, bz, 7.5f, 15f, heart, 3f, c.People, day, ref rng);
                total += got + Scatter(sim, bx, bz, 70f, 260f, quota - got, 6f, c.People, day, ref rng);
            }

            // ---- scattered pockets of 3–10 villages
            int pocketVillages = villages - total;
            var pockets = new List<(float x, float z)>();
            for (int tries = 0; pocketVillages > 0 && tries < 200000; tries++)
            {
                int c = rng.Int(sites.W * sites.H);
                if (sites.Landmass[c] == 0 || sites.S(c) < 0.65f || sites.LandmassKm2[sites.Landmass[c]] < 50000f) continue;
                float x = sites.CentreX(c), z = sites.CentreZ(c);
                bool ok = true;
                foreach (var o in cores) if ((o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z) < 100f * 100f) { ok = false; break; }
                if (ok) foreach (var o in pockets) if ((o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < 40f * 40f) { ok = false; break; }
                if (!ok) continue;
                pockets.Add((x, z));
                // a pocket near a core belongs to that core's people, a far one is its own
                int people = -1; float bd = 250f * 250f;
                foreach (var o in cores) { float d2 = (o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z); if (d2 < bd) { bd = d2; people = o.People; } }
                if (people < 0) people = PlaceNames.NewPeople(sim.Peoples, x, z, wm.Crops.Regime[sites.WeatherCellOf(c)], (Biome)sites.BiomeId[c], ref rng).Id;
                int n = Math.Min(pocketVillages, 3 + rng.Int(8));
                pocketVillages -= Scatter(sim, x, z, 12f, 40f, n, 6f, people, day, ref rng);
            }

            // territories after everyone has their home cell
            for (int s = 0; s < sim.St.Count; s++) sim.InitTerritory(s);
            // and a dozen nomad clans in the empty grasslands, deserts and northern forests
            sim.SeedClans(day);
            sim.UpdateLanes();
            return cores;
        }

        /// <summary>Place up to n villages around (cx, cz) (Gaussian σ, cut at maxR), accepted with probability S².</summary>
        static int Scatter(SettlementSim sim, float cx, float cz, float sigma, float maxR, int n, float minKm, int people, long day, ref Rng rng)
        {
            var sites = sim.Sites;
            int got = 0;
            for (int tries = 0; got < n && tries < n * 200; tries++)
            {
                float dx = sigma * rng.Normal(), dz = sigma * rng.Normal();
                if (dx * dx + dz * dz > maxR * maxR) continue;
                float x = cx + dx, z = cz + dz;
                if (!sites.InBounds(x, z)) continue;
                int c = sites.Cell(x, z);
                float s = sites.S(c);
                if (s < 0.45f || rng.Float() > s * s) continue;
                if (!sim.Claims.IsFree(c) || sim.Index.Any(sim.St, x, z, minKm)) continue;
                NewVillage(sim, x, z, people, day, ref rng);
                got++;
            }
            return got;
        }

        /// <summary>An established Year-1 place: households lognormal (median 15, σ 0.45, 6–40), a shrine, cleared fields, food to the harvest.</summary>
        static void NewVillage(SettlementSim sim, float x, float z, int people, long day, ref Rng rng)
        {
            int year = SettlementSim.YearOf(day);
            int s = sim.Create(x, z, people, -1, year - 50, day - 50 * 365, FoundingCause.Year1, MoveType.None);
            float hh = Math.Max(6f, Math.Min(40f, 15f * (float)Math.Exp(0.45f * rng.Normal())));
            sim.Pop.InitStable(s, hh);
            var st = sim.St;
            st.LastReviewDay[s] = day;
            st.Tier[s] = hh >= 15f ? Tier.Village : Tier.Hamlet;
            st.Inst[s] = Inst.Shrine;
            st.ArableHa[s] = hh * 6f * 1.2f;
            st.Soil[s] = 1f;
            st.Peak[s] = sim.Pop.Pop[s];
            var rot = st.Rot[s];
            st.SeedKg[s] = st.ArableHa[s] * Farming.SownShare(rot) * Farming.SeedKgPerHa(rot, st.WetPaddy[s]);
            int doy = SettlementSim.DoyOf(day);
            int dth = ((st.ExpectHarvestDoy[s] - doy) % 365 + 365) % 365;
            st.FoodKg[s] = sim.Pop.NeedKgDay[s] * dth * 0.85f * 1.2f;   // ~15 % of the diet comes from animals and gardens
        }

        static float[] Blur(float[] src, int w, int h, float sigma)
        {
            int r = (int)Math.Ceiling(sigma * 3);
            var k = new float[2 * r + 1]; float ks = 0;
            for (int i = -r; i <= r; i++) { k[i + r] = (float)Math.Exp(-0.5 * i * i / (sigma * sigma)); ks += k[i + r]; }
            for (int i = 0; i < k.Length; i++) k[i] /= ks;
            var tmp = new float[w * h]; var dst = new float[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float s = 0;
                    for (int t = -r; t <= r; t++) s += src[j * w + Math.Max(0, Math.Min(w - 1, i + t))] * k[t + r];
                    tmp[j * w + i] = s;
                }
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float s = 0;
                    for (int t = -r; t <= r; t++) s += tmp[Math.Max(0, Math.Min(h - 1, j + t)) * w + i] * k[t + r];
                    dst[j * w + i] = s;
                }
            return dst;
        }
    }
}
