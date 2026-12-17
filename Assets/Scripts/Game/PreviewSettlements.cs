using System;
using System.Collections.Generic;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>One settlement as the map draws it.</summary>
    public struct MapSettlement
    {
        public float X, Z;
        public Tier Tier; public CampKind Camp; public SFlags Flags; public Inst Inst;
        public int Population;
        public string Name;
        public Color Hue;            // culture colour (placeholder: one per region)
        public Silhouette Sil;
        public MapIcon Icon;
        public bool Placeholder;
    }

    /// <summary>
    /// TEMPORARY icon preview: scatters plausible-looking settlements of every kind over the world (dense regions on
    /// the best farmland, a few towns and cities, nomad camps on the grasslands, hunters in the north, miners in the
    /// mountains, ruins) so the map icons and labels can be seen before the real Year-1 seeding (founding.md) exists.
    /// Names are throw-away syllables, not language.md names. Deterministic for a seed.
    /// </summary>
    public static class PreviewSettlements
    {
        const float Step = 4f;                 // km between score samples

        /// <summary>Points in 16 km buckets, for "anything within r km?" without scanning every point.</summary>
        sealed class Taken
        {
            const float Cell = 16f;
            readonly Dictionary<long, List<Vector2>> cells = new Dictionary<long, List<Vector2>>();
            static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;
            public void Add(Vector2 p)
            {
                long k = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));
                if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<Vector2>();
                l.Add(p);
            }
            public bool Any(Vector2 p, float r)
            {
                int i0 = Mathf.FloorToInt((p.x - r) / Cell), i1 = Mathf.FloorToInt((p.x + r) / Cell);
                int j0 = Mathf.FloorToInt((p.y - r) / Cell), j1 = Mathf.FloorToInt((p.y + r) / Cell);
                float r2 = r * r;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                        if (cells.TryGetValue(Key(i, j), out var l))
                            foreach (var q in l) if ((q - p).sqrMagnitude < r2) return true;
                return false;
            }
        }

        public static List<MapSettlement> Generate(WorldData w, int seed = 11)
        {
            var rng = new System.Random(seed);
            int gw = Mathf.CeilToInt(w.Width / Step), gh = Mathf.CeilToInt(w.Height / Step);
            var score = new float[gw * gh];
            var river = RiverMask(w, gw, gh);
            float best = 0f;
            for (int j = 0; j < gh; j++)
                for (int i = 0; i < gw; i++)
                {
                    float x = (i + 0.5f) * Step, z = (j + 0.5f) * Step;
                    float s = SiteScore(w, x, z, river[j * gw + i]);
                    score[j * gw + i] = s;
                    if (s > best) best = s;
                }
            if (best <= 0f) return new List<MapSettlement>();

            // regional averages on a 64 km grid pick the dense regions
            const int B = 16;                  // 16 samples × 4 km = 64 km blocks
            int bw = gw / B, bh = gh / B;
            var block = new float[bw * bh];
            for (int j = 0; j < bh * B && j < gh; j++)
                for (int i = 0; i < bw * B && i < gw; i++)
                    block[(j / B) * bw + i / B] += score[j * gw + i] / (B * B);
            float bestBlock = 0f;
            foreach (var v in block) bestBlock = Mathf.Max(bestBlock, v);
            var order = new List<int>();
            for (int k = 0; k < block.Length; k++) if (block[k] > 0.3f * bestBlock) order.Add(k);
            order.Sort((a, b) => block[b].CompareTo(block[a]));

            var cores = new List<Vector2>();
            foreach (int k in order)
            {
                var c = new Vector2((k % bw + 0.5f) * B * Step, (k / bw + 0.5f) * B * Step);
                bool far = true;
                foreach (var o in cores) if ((o - c).sqrMagnitude < 650f * 650f) { far = false; break; }
                if (far) cores.Add(c);
                if (cores.Count >= 14) break;
            }

            var list = new List<MapSettlement>();
            var taken = new Taken();
            float hueStep = 0.61803f, hue = (float)rng.NextDouble();

            // dense regions
            for (int ci = 0; ci < cores.Count; ci++)
            {
                hue = (hue + hueStep) % 1f;
                var region = Region(w, cores[ci], hue, rng);
                var placed = Scatter(w, score, gw, gh, best, cores[ci], 170f, 150 + rng.Next(80), 5f, taken, rng);
                AssignTiers(placed, cores[ci], ci < 4, region, list, rng);
            }
            // scattered pockets
            for (int p = 0, tries = 0; p < 28 && tries < 4000; tries++)
            {
                int k = rng.Next(score.Length);
                if (score[k] < 0.45f * best) continue;
                var c = new Vector2((k % gw + 0.5f) * Step, (k / gw + 0.5f) * Step);
                bool far = true;
                foreach (var o in cores) if ((o - c).sqrMagnitude < 300f * 300f) { far = false; break; }
                if (!far || taken.Any(c, 60f)) continue;
                hue = (hue + hueStep) % 1f;
                var region = Region(w, c, hue, rng);
                var placed = Scatter(w, score, gw, gh, best, c, 45f, 6 + rng.Next(14), 5f, taken, rng);
                AssignTiers(placed, c, false, region, list, rng, pocket: true);
                p++;
            }

            AddCamps(w, list, taken, rng, ref hue);
            return list;
        }

        // ---------------------------------------------------------------- scoring

        static float Fertility(Biome b) => b switch
        {
            Biome.Grassland => 1.15f, Biome.Steppe => 0.75f, Biome.TemperateForest => 1.0f, Biome.SubtropicalForest => 0.95f,
            Biome.Mediterranean => 0.9f, Biome.TemperateRainforest => 0.85f, Biome.Savanna => 0.7f, Biome.Wetland => 0.5f,
            Biome.BorealForest => 0.45f, Biome.Desert => 0.05f, Biome.Alpine => 0.15f, Biome.Tundra => 0.05f, Biome.Beach => 0.3f,
            _ => 0f
        };

        static float SiteScore(WorldData w, float x, float z, float river)
        {
            if (w.IsWater(x, z)) return 0f;
            var b = w.BiomeAt(x, z);
            float f = Fertility(b);
            if (f <= 0f) return 0f;
            float h = w.HeightAt(x, z);
            float alt = h > 2000f ? 0.05f : h > 1200f ? 0.4f : 1f;
            float slope = Mathf.Clamp01(1f - w.SlopeAt(x, z) * 6f);
            float p = w.PrecipitationAt(x, z);
            float wet = Mathf.Clamp01((p - 250f) / 350f);
            if (river > 0f) wet = Mathf.Max(wet, 0.6f);              // rivers water dry land
            float coast = 0f;
            for (int d = 0; d < 4; d++)
            {
                float a = d * Mathf.PI * 0.5f;
                if (w.IsWater(x + Mathf.Cos(a) * 6f, z + Mathf.Sin(a) * 6f)) { coast = 1f; break; }
            }
            return f * alt * slope * wet * (1f + 0.8f * river + 0.3f * coast);
        }

        static float[] RiverMask(WorldData w, int gw, int gh)
        {
            var m = new float[gw * gh];
            foreach (var r in w.Rivers)
            {
                if (r.Points == null) continue;
                for (int k = 0; k < r.Points.Length; k++)
                {
                    float q = r.Discharge != null && k < r.Discharge.Length ? r.Discharge[k] : 10f;
                    float v = Mathf.Clamp01(Mathf.Log10(1f + q) / 3f);
                    int i = (int)(r.Points[k].x / Step), j = (int)(r.Points[k].y / Step);
                    for (int dj = -1; dj <= 1; dj++)
                        for (int di = -1; di <= 1; di++)
                        {
                            int ii = i + di, jj = j + dj;
                            if (ii < 0 || jj < 0 || ii >= gw || jj >= gh) continue;
                            m[jj * gw + ii] = Mathf.Max(m[jj * gw + ii], v);
                        }
                }
            }
            return m;
        }

        // ---------------------------------------------------------------- placing

        struct RegionLook { public Color Hue; public Silhouette Sil; public string[] Onsets, Vowels, Codas; }

        static RegionLook Region(WorldData w, Vector2 c, float hue, System.Random rng)
        {
            var b = w.BiomeAt(c.x, c.y);
            Silhouette sil;
            double r = rng.NextDouble();
            switch (b)
            {
                case Biome.Mediterranean: case Biome.Desert: case Biome.Savanna: case Biome.SubtropicalForest:
                    sil = r < 0.5 ? Silhouette.Flat : Silhouette.Dome; break;
                case Biome.Steppe: sil = r < 0.7 ? Silhouette.Round : Silhouette.Pitched; break;
                case Biome.BorealForest: case Biome.Tundra: sil = r < 0.7 ? Silhouette.Pitched : Silhouette.Round; break;
                default: sil = r < 0.8 ? Silhouette.Pitched : Silhouette.Round; break;
            }
            // throw-away sound sets so neighbouring names feel related (real names come from language.md)
            string[][] onsets = { new[] { "b", "d", "g", "k", "l", "m", "n", "r", "s", "t", "v" }, new[] { "h", "k", "q", "s", "z", "t", "m", "n", "y" },
                                  new[] { "th", "f", "l", "r", "s", "w", "g", "b", "d" }, new[] { "ch", "k", "l", "m", "n", "p", "t", "y", "s" } };
            string[][] vowels = { new[] { "a", "e", "i", "o", "u" }, new[] { "a", "ai", "e", "i", "u" }, new[] { "a", "e", "o", "ea", "y" }, new[] { "a", "i", "o", "u", "ae" } };
            string[][] codas = { new[] { "", "", "n", "r", "l", "s" }, new[] { "", "", "", "m", "n", "r" }, new[] { "", "n", "rd", "th", "l", "s" }, new[] { "", "", "k", "n", "ng", "l" } };
            int set = rng.Next(onsets.Length);
            return new RegionLook
            {
                Hue = Color.HSVToRGB(hue, 0.45f + 0.15f * (float)rng.NextDouble(), 0.62f + 0.12f * (float)rng.NextDouble()),
                Sil = sil, Onsets = onsets[set], Vowels = vowels[set], Codas = codas[set]
            };
        }

        static string Name(RegionLook r, System.Random rng)
        {
            int syl = rng.NextDouble() < 0.55 ? 2 : (rng.NextDouble() < 0.7 ? 3 : 1);
            var s = new System.Text.StringBuilder();
            for (int k = 0; k < syl; k++)
            {
                s.Append(r.Onsets[rng.Next(r.Onsets.Length)]);
                s.Append(r.Vowels[rng.Next(r.Vowels.Length)]);
                if (k == syl - 1 || rng.NextDouble() < 0.25) s.Append(r.Codas[rng.Next(r.Codas.Length)]);
            }
            string n = s.ToString();
            if (n.Length < 3) n += r.Vowels[rng.Next(r.Vowels.Length)] + "n";
            return char.ToUpperInvariant(n[0]) + n.Substring(1);
        }

        static List<Vector2> Scatter(WorldData w, float[] score, int gw, int gh, float best, Vector2 c, float radius,
                                     int target, float minKm, Taken taken, System.Random rng)
        {
            var placed = new List<Vector2>();
            for (int tries = 0; tries < target * 40 && placed.Count < target; tries++)
            {
                // Gaussian-ish fall-off around the centre
                float rr = radius * Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-4f, (float)rng.NextDouble()))) * 0.5f;
                if (rr > radius) continue;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (!w.InBounds(p.x, p.y)) continue;
                int i = Mathf.Clamp((int)(p.x / Step), 0, gw - 1), j = Mathf.Clamp((int)(p.y / Step), 0, gh - 1);
                float s = score[j * gw + i] / best;
                if (s <= 0.05f || rng.NextDouble() > s) continue;
                if (taken.Any(p, minKm)) continue;
                placed.Add(p); taken.Add(p);
            }
            return placed;
        }

        static void AssignTiers(List<Vector2> placed, Vector2 centre, bool withCity, RegionLook look,
                                List<MapSettlement> list, System.Random rng, bool pocket = false)
        {
            placed.Sort((a, b) => (a - centre).sqrMagnitude.CompareTo((b - centre).sqrMagnitude));
            var towns = new List<Vector2>();
            for (int k = 0; k < placed.Count; k++)
            {
                var p = placed[k];
                var m = new MapSettlement { X = p.x, Z = p.y, Hue = look.Hue, Sil = look.Sil, Placeholder = true, Name = Name(look, rng) };
                bool farFromTowns = true;
                foreach (var t in towns) if ((t - p).sqrMagnitude < 28f * 28f) { farFromTowns = false; break; }
                if (k == 0 && withCity)
                {
                    m.Tier = Tier.City;
                    m.Population = 10000 + rng.Next(55000);
                    m.Inst = Inst.Market | Inst.StoneWall | Inst.Council | Inst.Temple | (m.Population > 25000 ? Inst.Castle : Inst.None);
                    m.Flags = SFlags.Walled;
                    towns.Add(p);
                }
                else if (!pocket && farFromTowns && towns.Count < 6 && rng.NextDouble() < 0.35)
                {
                    m.Tier = Tier.Town;
                    m.Population = 500 + rng.Next(4500);
                    m.Inst = Inst.Market | (rng.NextDouble() < 0.45 ? Inst.Palisade : Inst.None);
                    towns.Add(p);
                }
                else if (rng.NextDouble() < 0.58)
                {
                    m.Tier = Tier.Village;
                    m.Population = 80 + rng.Next(320);
                    m.Inst = Inst.Shrine | (rng.NextDouble() < 0.2 ? Inst.Market : Inst.None);
                }
                else
                {
                    m.Tier = Tier.Hamlet;
                    m.Population = 15 + rng.Next(55);
                }
                m.Icon = MapIcons.For(m.Tier, m.Population, m.Inst, m.Flags, m.Camp);
                list.Add(m);
            }
            // a ruin or two at the edge of big regions
            if (!pocket && placed.Count > 20)
            {
                var p = placed[placed.Count - 1 - rng.Next(10)] + new Vector2(6f, 4f);
                list.Add(new MapSettlement { X = p.x, Z = p.y, Tier = Tier.Hamlet, Flags = SFlags.Ruin, Hue = look.Hue, Sil = look.Sil,
                                             Name = Name(look, rng), Icon = MapIcon.Ruin, Placeholder = true });
            }
        }

        static void AddCamps(WorldData w, List<MapSettlement> list, Taken taken, System.Random rng, ref float hue)
        {
            int nomads = 0, hunters = 0, miners = 0, tries = 0;
            while ((nomads < 14 || hunters < 6 || miners < 5) && tries++ < 200000)
            {
                float x = (float)rng.NextDouble() * w.Width, z = (float)rng.NextDouble() * w.Height;
                if (w.IsWater(x, z)) continue;
                var b = w.BiomeAt(x, z);
                CampKind kind;
                float pr = w.PrecipitationAt(x, z);
                bool dryGrass = b == Biome.Steppe || b == Biome.Savanna || (b == Biome.Grassland && pr < 550f) || (b == Biome.Desert && pr > 120f);
                if (dryGrass && nomads < 14) kind = CampKind.NomadClan;
                else if ((b == Biome.BorealForest || b == Biome.Tundra) && hunters < 6) kind = CampKind.HunterBand;
                else if (b == Biome.Alpine && miners < 5) kind = CampKind.Miners;
                else continue;
                var p = new Vector2(x, z);
                if (taken.Any(p, 120f)) continue;
                taken.Add(p);
                hue = (hue + 0.61803f) % 1f;
                var look = Region(w, p, hue, rng);
                var m = new MapSettlement
                {
                    X = x, Z = z, Tier = Tier.Camp, Camp = kind, Hue = look.Hue, Sil = Silhouette.Tent, Name = Name(look, rng),
                    Population = kind == CampKind.NomadClan ? 200 + rng.Next(2400) : kind == CampKind.HunterBand ? 30 + rng.Next(90) : 20 + rng.Next(60),
                    Placeholder = true
                };
                m.Icon = MapIcons.For(m.Tier, m.Population, m.Inst, m.Flags, m.Camp);
                list.Add(m);
                if (kind == CampKind.NomadClan) nomads++; else if (kind == CampKind.HunterBand) hunters++; else miners++;
            }
        }
    }
}
