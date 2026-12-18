using System;
using System.Collections.Generic;
using Simulation.Economy;

namespace Simulation.Settlements
{
    public enum RoadQuality : byte { Path, Track, Road, Paved }

    /// <summary>A link between two market places: a road on land, or a sea or river lane.</summary>
    public sealed class RoadLink
    {
        public int A, B;
        public float Km, TerrainCost;
        public bool Water;
        public RoadQuality Quality;
        public float Traffic, YearTraffic;      // value of goods carried a year (d), smoothed / this year
        public byte UpYears, DownYears;
        public float[] Points;                  // x0, z0, x1, z1 … following the terrain (built roads only)
    }

    /// <summary>
    /// Resources, long-distance trade and roads (owner, Dec 2026: resources sit where they occur, what a place can
    /// reach must matter, trade needs roads and the towns build them). Each settlement reaches the resources within a
    /// day's walk; a market pools what its villages can reach. Once a year every market buys what its area lacks from
    /// the nearest markets with spare, over the network of paths, roads, rivers and sea lanes; the goods handled make
    /// merchants' and carters' work in the towns at both ends and making work where goods are exported, and the
    /// traffic on each stretch makes its towns upgrade it: path → track → road → paved road.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public ResourceMap Res { get; private set; }
        const int G = Goods.Count;
        byte[] access = new byte[0];                 // [s*G + g] best abundance within a day's walk, 0..255
        float[] met = new float[0];                  // [s*G + g] share of needs met (needs goods)
        public float[] TradeValue = new float[0];    // d handled a year at a market (smoothed)
        public float[] TradeJobsOf = new float[0];   // households living by trade and export work at a market
        public float[] Price = new float[0];         // [s*G + g] price at a market, d per unit (0: no market yet)
        public float[] Stock = new float[0];         // [s*G + g] merchants' stock at a market carried into next year
        public float[] OnHand = new float[0];        // [s*G + g] what the market had this year after trade (0: none to be had)
        /// <summary>World totals for the last year, per good: made, needed at the usual price, used.</summary>
        public readonly float[] WorldMade = new float[Goods.Count], WorldNeed = new float[Goods.Count], WorldUsed = new float[Goods.Count], WorldTraded = new float[Goods.Count];
        public readonly Dictionary<long, RoadLink> Roads = new Dictionary<long, RoadLink>();
        public int RoadVersion { get; private set; }
        float[] cellCost;                            // wagon terrain cost per weather cell (land), ∞ at sea

        public byte Access(int s, Good g) => s * G + (int)g < access.Length ? access[s * G + (int)g] : (byte)0;
        public float Met(int s, Good g) => s * G + (int)g < met.Length ? met[s * G + (int)g] : 1f;

        void EnsureTradeArrays()
        {
            if (access.Length >= St.Capacity * G) return;
            Array.Resize(ref access, St.Capacity * G); Array.Resize(ref met, St.Capacity * G);
            Array.Resize(ref TradeValue, St.Capacity); Array.Resize(ref TradeJobsOf, St.Capacity);
            Array.Resize(ref Price, St.Capacity * G); Array.Resize(ref Stock, St.Capacity * G); Array.Resize(ref OnHand, St.Capacity * G);
        }

        /// <summary>Price of a good at the market a place trades through (its own, the one it attends, or its pedlars'
        /// market); 0 if it has none. In d per unit.</summary>
        public float PriceAt(int s, Good g)
        {
            int m = MarketFor(s);
            return m >= 0 && m * G + (int)g < Price.Length ? Price[m * G + (int)g] : 0f;
        }

        /// <summary>The market a place trades through: itself, the one it attends, or the one its pedlars reach (−1 none).</summary>
        public int MarketFor(int s)
        {
            if (s < 0 || s >= St.Count) return -1;
            if (HasMarket(s)) return s;
            if (s < tradeNode.Length && tradeNode[s] >= 0 && tradeNode[s] < nodes.Count) return nodes[tradeNode[s]];
            int m = St.MarketOf[s];
            return m >= 0 && m < St.Count && HasMarket(m) ? m : -1;
        }

        void InitResources()
        {
            Res = new ResourceMap(Weather, Sites, Seed);
            var wm = Weather;
            cellCost = new float[wm.GW * wm.GH];
            for (int k = 0; k < cellCost.Length; k++) cellCost[k] = float.PositiveInfinity;
            foreach (int k in wm.Land)
            {
                int i = k % wm.GW, j = k / wm.GW;
                float e = wm.Elev[k], d = 0f;
                if (i + 1 < wm.GW && wm.IsLand[k + 1]) d = Math.Max(d, Math.Abs(wm.Elev[k + 1] - e));
                if (j + 1 < wm.GH && wm.IsLand[k + wm.GW]) d = Math.Max(d, Math.Abs(wm.Elev[k + wm.GW] - e));
                cellCost[k] = Travel.TerrainCost((Biome)wm.BiomeId[k], d / (wm.CellW * 1000f), e, TravelMode.Wagon);
            }
        }

        /// <summary>What a place can reach within a day's walk (called when a place is made or moves).</summary>
        void InitAccess(int s)
        {
            if (Res == null) return;
            EnsureTradeArrays();
            Res.Reach(St.X[s], St.Z[s], 22f, access, s * G);
            for (int g = 0; g < G; g++) met[s * G + g] = 1f;
        }

        // ------------------------------------------------------------------ yearly trade

        readonly List<int> nodes = new List<int>();
        int[] tradeNode = new int[0];
        int[] nodeOf = new int[0];
        float[] supply, demand;                     // [node*G + g] this year's making and needs at the usual price
        List<(int to, RoadLink link)>[] adj;
        float[] dist; int[] prev; RoadLink[] prevLink;
        readonly List<int> visitOrder = new List<int>();

        static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        static float RoadFactor(RoadQuality q) => q switch { RoadQuality.Track => 0.75f, RoadQuality.Road => 0.55f, RoadQuality.Paved => 0.45f, _ => 1f };
        static float LinkCost(RoadLink l) => l.Water ? l.Km / 6f + 20f : l.Km * l.TerrainCost * RoadFactor(l.Quality);

        bool Port(int s) => (Sites.Flags[St.Cell[s]] & SiteFlags.SeaNear) != 0;
        bool RiverPort(int s) => (Sites.Flags[St.Cell[s]] & SiteFlags.Navigable) != 0;

        float LineTerrain(float x0, float z0, float x1, float z1)
        {
            var wm = Weather; float sum = 0f; int n = 0;
            for (int t = 0; t <= 6; t++)
            {
                float f = t / 6f;
                int i = (int)((x0 + (x1 - x0) * f) / wm.CellW), j = (int)((z0 + (z1 - z0) * f) / wm.CellH);
                if (i < 0 || j < 0 || i >= wm.GW || j >= wm.GH) return float.PositiveInfinity;
                float c = cellCost[j * wm.GW + i];
                if (float.IsInfinity(c)) { if (t > 0 && t < 6) return float.PositiveInfinity; continue; }
                sum += c; n++;
            }
            return n > 0 ? sum / n * 1.25f : float.PositiveInfinity;   // ×1.25: roads wind
        }

        RoadLink Link(int a, int b, bool water)
        {
            long key = Key(a, b) * 2 + (water ? 1 : 0);
            if (Roads.TryGetValue(key, out var l)) return l;
            float km = Dist(a, b);
            float tc = water ? 1f : LineTerrain(St.X[a], St.Z[a], St.X[b], St.Z[b]);
            if (float.IsInfinity(tc)) return null;
            l = new RoadLink { A = Math.Min(a, b), B = Math.Max(a, b), Km = km, TerrainCost = tc, Water = water };
            if (!water) l.Points = TracePath(l.A, l.B);
            Roads[key] = l;
            RoadVersion++;
            return l;
        }

        void BuildGraph()
        {
            int n = nodes.Count;
            if (adj == null || adj.Length < n) adj = new List<(int, RoadLink)>[Math.Max(n, 16) * 2];
            for (int i = 0; i < n; i++) { if (adj[i] == null) adj[i] = new List<(int, RoadLink)>(); else adj[i].Clear(); }
            // land: paths to the 6 nearest markets within 250 km; a market with fewer than 2 of those also keeps a caravan
            // route to its 2 nearest within 600 km, so lone market regions are not cut off from salt and iron
            var near6 = new List<(float d, int b)>();
            for (int i = 0; i < n; i++)
            {
                int a = nodes[i];
                near6.Clear();
                foreach (int b in nodes)
                {
                    if (b == a || Math.Abs(St.X[b] - St.X[a]) > 600f || Math.Abs(St.Z[b] - St.Z[a]) > 600f) continue;
                    float d = Dist(a, b);
                    if (d <= 600f) near6.Add((d, b));
                }
                near6.Sort((x, y) => x.d != y.d ? x.d.CompareTo(y.d) : x.b.CompareTo(y.b));
                int close = 0; foreach (var c in near6) if (c.d <= 250f) close++;
                int take = Math.Min(near6.Count, close >= 2 ? Math.Min(6, close) : Math.Max(close, 2));
                for (int q = 0; q < take; q++)
                {
                    var l = Link(a, near6[q].b, false);
                    if (l == null) continue;
                    AddEdge(nodeOf[a], nodeOf[near6[q].b], l);
                }
            }
            // sea lanes between ports within 800 km, river lanes between river ports within 250 km
            for (int i = 0; i < n; i++)
            {
                int a = nodes[i];
                bool pa = Port(a), ra = RiverPort(a);
                if (!pa && !ra) continue;
                for (int k = i + 1; k < n; k++)
                {
                    int b = nodes[k];
                    float d = Dist(a, b);
                    if ((pa && Port(b) && d < 800f) || (ra && RiverPort(b) && d < 250f))
                    {
                        var l = Link(a, b, true);
                        AddEdge(i, k, l);
                    }
                }
            }
        }

        void AddEdge(int i, int k, RoadLink l)
        {
            foreach (var e in adj[i]) if (e.link == l) return;
            adj[i].Add((k, l)); adj[k].Add((i, l));
        }

        /// <summary>Cheapest effective distance from node src to all nodes (up to maxCost), recording the visit order.</summary>
        void Dijkstra(int src, float maxCost)
        {
            int n = nodes.Count;
            if (dist == null || dist.Length < n) { dist = new float[n * 2]; prev = new int[n * 2]; prevLink = new RoadLink[n * 2]; }
            for (int i = 0; i < n; i++) { dist[i] = float.PositiveInfinity; prev[i] = -1; prevLink[i] = null; }
            visitOrder.Clear();
            var pq = new SortedSet<(float d, int i)>();
            dist[src] = 0f; pq.Add((0f, src));
            while (pq.Count > 0)
            {
                var (d, u) = pq.Min; pq.Remove(pq.Min);
                if (d > dist[u]) continue;
                visitOrder.Add(u);
                foreach (var (v, l) in adj[u])
                {
                    float nd = d + LinkCost(l);
                    if (nd >= dist[v] || nd > maxCost) continue;
                    if (!float.IsInfinity(dist[v])) pq.Remove((dist[v], v));
                    dist[v] = nd; prev[v] = u; prevLink[v] = l; pq.Add((nd, v));
                }
            }
        }

        float Production(int s, int g)
        {
            float a = access[s * G + g] / 255f;
            if (a < 0.1f) return 0f;
            float hh = Pop.Households[s];
            if (g == (int)Good.Mithril || g == (int)Good.Adamantine)
            {
                // a mining rush: a small yearly take from a finite deposit within reach
                foreach (var dep in Res.Deposits)
                {
                    if ((int)dep.Kind != g || dep.LeftKg <= 0f) continue;
                    float dx = dep.X - St.X[s], dz = dep.Z - St.Z[s];
                    if (dx * dx + dz * dz > 30f * 30f) continue;
                    float take = Math.Min(dep.LeftKg, 0.02f * hh);
                    dep.LeftKg -= take;
                    if (!dep.Found) { dep.Found = true; Log(SettlementSim.YearOf(Day), $"{Goods.Name[g].ToUpperInvariant()} is found near {St.Name[s]}! Miners flock to it.", s, 1); }
                    return take;
                }
                return 0f;
            }
            return hh * a * Goods.MakePerHh[g] * Effort(s, g);
        }

        /// <summary>Supply response: when a good sold dear at the place's market last year more households take up the
        /// work this year, and fewer when it was cheap — (price / usual)^Es, 0.3–2.5.</summary>
        float Effort(int s, int g)
        {
            int i = s < tradeNode.Length ? tradeNode[s] : -1;
            if (i < 0 || Goods.Es[g] <= 0f) return 1f;
            float p = Price[nodes[i] * G + g];
            if (p <= 0f) return 1f;
            return Math.Max(0.3f, Math.Min(2.5f, (float)Math.Pow(p / Goods.Value[g], Goods.Es[g])));
        }

        float Need(int s, int g) => Pop.Households[s] * Goods.NeedHh[g] + St.NonFarmHh[s] * Goods.NeedBurgher[g];

        void TradeYear(int year)
        {
            if (Res == null) return;
            EnsureTradeArrays();
            // ---- nodes: market places; each pools what its attending villages make and need
            nodes.Clear();
            if (nodeOf.Length < St.Count) nodeOf = new int[St.Capacity];
            for (int s = 0; s < St.Count; s++) nodeOf[s] = -1;
            for (int s = 0; s < St.Count; s++)
                if (St.Alive[s] && St.Clan[s] == ClanKind.None && HasMarket(s)) { nodeOf[s] = nodes.Count; nodes.Add(s); }
            int n = nodes.Count;
            supply = new float[n * G]; demand = new float[n * G];
            if (tradeNode.Length < St.Count) tradeNode = new int[St.Capacity];
            for (int s = 0; s < St.Count; s++)
            {
                tradeNode[s] = -1;
                if (!St.Alive[s] || St.Clan[s] != ClanKind.None) continue;
                int m = St.MarketOf[s];
                int node = m >= 0 && m < St.Count && nodeOf[m] >= 0 ? nodeOf[m] : -1;
                if (node < 0)
                {
                    // no market within half a day: pedlars link it to the nearest market within ~5 days (they carry the
                    // salt, iron and wool of out-of-the-way places to market and bring back what those places lack)
                    float bd2 = 120f * 120f;
                    for (int i = 0; i < n; i++)
                    {
                        int q = nodes[i]; float dx = St.X[q] - St.X[s], dz = St.Z[q] - St.Z[s], d2 = dx * dx + dz * dz;
                        if (d2 < bd2) { bd2 = d2; node = i; }
                    }
                }
                tradeNode[s] = node;
                for (int g = 0; g < G; g++)
                {
                    float p = Production(s, g), d = Need(s, g);
                    if (node >= 0) { supply[node * G + g] += p; demand[node * G + g] += d; }
                    else if (Goods.NeedHh[g] > 0f) met[s * G + g] = d > 0f ? Math.Min(1f, p / d) : 1f;   // on its own
                }
            }
            // ---- what each market has on hand: this year's making plus last year's stock, and the price that would clear it
            var have = new float[n * G]; var price = new float[n * G];
            for (int i = 0; i < n; i++)
                for (int g = 0; g < G; g++)
                {
                    int k = i * G + g;
                    have[k] = supply[k] + Stock[nodes[i] * G + g];
                    price[k] = Goods.ClearingPrice(g, demand[k], have[k]);
                }
            var tradeVal = new float[n]; var exportVal = new float[n];
            foreach (var l in Roads.Values) l.YearTraffic = 0f;

            // ---- merchants: buy where it is cheap and carry it where it is dear, while the dear price still beats the
            // cheap one plus carriage (half the goods' worth lost at the good's range, three quarters at twice it) and a tenth
            BuildGraph();
            Array.Clear(WorldTraded, 0, G);
            var cands = new List<(float cost, int e, float keep)>();
            for (int i = 0; i < n; i++)
            {
                bool dear = false;
                for (int g = 0; g < G; g++) if (demand[i * G + g] > 0f && price[i * G + g] > Goods.Value[g] * 0.8f) { dear = true; break; }
                if (!dear) continue;
                Dijkstra(i, 3000f);
                for (int g = 0; g < G; g++)
                {
                    int ki = i * G + g;
                    if (demand[ki] <= 0f) continue;
                    float range = Goods.RangeKm[g];
                    cands.Clear();
                    foreach (int e in visitOrder)
                    {
                        if (e == i) continue;
                        float c = dist[e];
                        if (c > 3.6f * range) break;                      // under 8 % would arrive
                        int ke = e * G + g;
                        if (have[ke] <= 0.5f) continue;
                        float keep = (float)Math.Exp(-0.693f * c / range);  // share that arrives: half at the good's range
                        cands.Add((price[ke] / keep * Goods.Margin, e, keep));
                    }
                    cands.Sort((x, y) => x.cost.CompareTo(y.cost));
                    foreach (var (_, e, keep) in cands)
                    {
                        int ke = e * G + g;
                        if (price[ki] <= price[ke] / keep * Goods.Margin) break;   // no gain left (cheapest first)
                        float q = Carry(g, demand[ki], have[ki], demand[ke], have[ke], keep);
                        if (q <= 0.01f) continue;
                        have[ke] -= q; have[ki] += q * keep;
                        price[ke] = Goods.ClearingPrice(g, demand[ke], have[ke]);
                        price[ki] = Goods.ClearingPrice(g, demand[ki], have[ki]);
                        float v = q * price[ke];
                        WorldTraded[g] += v;
                        tradeVal[i] += v * Goods.Margin; tradeVal[e] += v; exportVal[e] += v;
                        for (int u = e; prev[u] >= 0; u = prev[u])
                        {
                            prevLink[u].YearTraffic += v;
                            if (prev[u] != i) tradeVal[prev[u]] += 0.5f * v;      // transit: carters, inns and dealers on the way
                        }
                    }
                }
            }

            // ---- the year's prices (half way from last year's), what people use at them, and what is left in store
            float saltW = 0f, saltP = 0f, ironW = 0f, ironP = 0f, clothW = 0f, clothP = 0f, total = 0f;
            var use = new float[n * G];
            Array.Clear(WorldMade, 0, G); Array.Clear(WorldNeed, 0, G); Array.Clear(WorldUsed, 0, G);
            for (int i = 0; i < n; i++)
            {
                int m = nodes[i];
                for (int g = 0; g < G; g++)
                {
                    int k = i * G + g, km = m * G + g;
                    float clear = Goods.ClearingPrice(g, demand[k], have[k]);
                    float p = Price[km] > 0f ? 0.5f * (Price[km] + clear) : clear;
                    Price[km] = p;
                    // demand falls as the price rises (Ed); with less on hand than people would buy, they go short
                    float q = Math.Min(have[k], demand[k] * (float)Math.Pow(p / Goods.Value[g], -Goods.Ed[g]));
                    use[k] = q; OnHand[km] = have[k];
                    WorldMade[g] += supply[k]; WorldNeed[g] += demand[k]; WorldUsed[g] += q;
                    float cap = Math.Max(demand[k], 0.5f * supply[k]);
                    Stock[km] = Math.Min(cap, (have[k] - q) * (1f - Goods.Decay[g]));
                }
                if (demand[i * G + (int)Good.Salt] > 0f) { saltW += demand[i * G]; saltP += Price[m * G] / Goods.Value[0] * demand[i * G]; }
                int ki2 = i * G + (int)Good.Iron; if (demand[ki2] > 0f) { ironW += demand[ki2]; ironP += Price[m * G + (int)Good.Iron] / Goods.Value[(int)Good.Iron] * demand[ki2]; }
                int kc = i * G + (int)Good.Cloth; if (demand[kc] > 0f) { clothW += demand[kc]; clothP += Price[m * G + (int)Good.Cloth] / Goods.Value[(int)Good.Cloth] * demand[kc]; }
                total += tradeVal[i];
            }
            cur.SaltPrice = saltW > 0f ? saltP / saltW : 1f; cur.IronPrice = ironW > 0f ? ironP / ironW : 1f;
            cur.ClothPrice = clothW > 0f ? clothP / clothW : 1f; cur.TradeD = total * 0.5f;

            // ---- jobs, and needs met
            for (int i = 0; i < n; i++)
            {
                int s = nodes[i];
                TradeValue[s] = 0.6f * TradeValue[s] + 0.4f * tradeVal[i];
                // a merchant or carter household per ~3,000 d handled; a making household per ~2,000 d exported
                TradeJobsOf[s] = TradeValue[s] / 3000f + exportVal[i] / 2000f;
            }
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s] || St.Clan[s] != ClanKind.None) continue;
                int i = tradeNode[s];
                if (i < 0) continue;
                for (int g = 0; g < G; g++)
                    if (Goods.NeedHh[g] > 0f) met[s * G + g] = demand[i * G + g] > 0f ? Math.Min(1f, use[i * G + g] / demand[i * G + g]) : 1f;
            }
            RoadYear(year);
            UpdateLanes();
        }

        /// <summary>How much a merchant carries from a cheap market (de, ae) to a dear one (di, ai) when a share `keep`
        /// arrives: enough that the dear price falls to the cheap price plus carriage and margin (bisection).</summary>
        static float Carry(int g, float di, float ai, float de, float ae, float keep)
        {
            float lo = 0f, hi = 0.9f * ae;
            float Gap(float q) => Goods.ClearingPrice(g, di, ai + q * keep) - Goods.ClearingPrice(g, de, ae - q) / keep * Goods.Margin;
            if (Gap(hi) > 0f) return hi;
            for (int it = 0; it < 22; it++)
            {
                float mid = 0.5f * (lo + hi);
                if (Gap(mid) > 0f) lo = mid; else hi = mid;
            }
            return lo;
        }

        // ------------------------------------------------------------------ lanes

        /// <summary>Local lanes: each place keeps a footpath to the market it attends, or, with no market, to its nearest
        /// bigger neighbour within a day's walk (so the lanes form trees, never loops). A lane from a village of 60+
        /// households to its market is worn into a cart track. Index by settlement id; −1 none.</summary>
        public int[] LaneTo = new int[0];
        public byte[] LaneQ = new byte[0];
        readonly List<int> laneNear = new List<int>();

        public void UpdateLanes()
        {
            if (LaneTo.Length < St.Capacity)
            {
                int old = LaneTo.Length;
                Array.Resize(ref LaneTo, St.Capacity); Array.Resize(ref LaneQ, St.Capacity);
                for (int s = old; s < LaneTo.Length; s++) LaneTo[s] = -1;
            }
            bool changed = false;
            for (int s = 0; s < St.Count; s++)
            {
                int to = -1; byte q = 0;
                if (St.Alive[s] && St.Clan[s] == ClanKind.None)
                {
                    int m = St.MarketOf[s];
                    if (m >= 0 && m != s && m < St.Count && St.Alive[m]) { to = m; if (Pop.Households[s] >= 60f) q = 1; }
                    else if (m != s)
                    {
                        Index.Within(St, St.X[s], St.Z[s], 25f, laneNear);
                        float bd = float.MaxValue, ps = Pop.Pop[s];
                        foreach (int k in laneNear)
                        {
                            if (k == s || !St.Alive[k] || St.Clan[k] != ClanKind.None) continue;
                            float pk = Pop.Pop[k];
                            if (pk < ps || (pk == ps && k > s)) continue;
                            float dx = St.X[k] - St.X[s], dz = St.Z[k] - St.Z[s], d2 = dx * dx + dz * dz;
                            if (d2 < bd) { bd = d2; to = k; }
                        }
                    }
                }
                if (to != LaneTo[s] || q != LaneQ[s]) { LaneTo[s] = to; LaneQ[s] = q; changed = true; }
            }
            if (changed) RoadVersion++;
        }

        // ------------------------------------------------------------------ roads

        static readonly float[] UpAt = { 1500f, 15000f, 150000f };       // d a year to build a track, a road, a paved road

        void RoadYear(int year)
        {
            foreach (var l in Roads.Values)
            {
                l.Traffic = 0.7f * l.Traffic + 0.3f * l.YearTraffic;
                if (l.Water) continue;
                int q = (int)l.Quality;
                bool aliveEnds = St.Alive[l.A] && St.Alive[l.B];
                if (q < 3 && aliveEnds && l.Traffic >= UpAt[q] && (q < 2 || CanPave(l)))
                {
                    if (++l.UpYears >= 3)
                    {
                        l.Quality = (RoadQuality)(q + 1); l.UpYears = 0; l.DownYears = 0;
                        if (l.Points == null) l.Points = TracePath(l.A, l.B);
                        RoadVersion++;
                        if (l.Quality == RoadQuality.Road && St.Tier[l.A] >= Tier.Town && St.Tier[l.B] >= Tier.Town)
                            Log(year, $"{St.Name[l.A]} and {St.Name[l.B]} build a road between them ({l.Km:0} km)", l.A, 6);
                        if (l.Quality == RoadQuality.Paved)
                            Log(year, $"The road from {St.Name[l.A]} to {St.Name[l.B]} is paved with stone", l.A, 6);
                    }
                }
                else l.UpYears = 0;
                if (q > 0 && (l.Traffic < UpAt[q - 1] * 0.2f || !aliveEnds))
                {
                    if (++l.DownYears >= 20) { l.Quality = (RoadQuality)(q - 1); l.DownYears = 0; RoadVersion++; }
                }
                else l.DownYears = 0;
            }
        }

        bool CanPave(RoadLink l) => (St.Tier[l.A] >= Tier.Town || St.Tier[l.B] >= Tier.Town)
                                    && Math.Max(Access(l.A, Good.Stone), Access(l.B, Good.Stone)) >= 100;

        /// <summary>A* on the 16 km grid (wagon terrain cost) so a built road follows the land, not a straight line.</summary>
        float[] TracePath(int a, int b)
        {
            var wm = Weather;
            int ka = St.WCell[a], kb = St.WCell[b];
            int ai = ka % wm.GW, aj = ka / wm.GW, bi = kb % wm.GW, bj = kb / wm.GW;
            int i0 = Math.Max(0, Math.Min(ai, bi) - 4), i1 = Math.Min(wm.GW - 1, Math.Max(ai, bi) + 4);
            int j0 = Math.Max(0, Math.Min(aj, bj) - 4), j1 = Math.Min(wm.GH - 1, Math.Max(aj, bj) + 4);
            int w = i1 - i0 + 1, h = j1 - j0 + 1;
            var g = new float[w * h]; var from = new int[w * h];
            for (int t = 0; t < g.Length; t++) { g[t] = float.PositiveInfinity; from[t] = -1; }
            int L(int i, int j) => (j - j0) * w + (i - i0);
            var open = new SortedSet<(float f, int c)>();
            g[L(ai, aj)] = 0f; open.Add((0f, L(ai, aj)));
            int goal = L(bi, bj);
            while (open.Count > 0)
            {
                var cur0 = open.Min; open.Remove(cur0);
                int c = cur0.c;
                if (c == goal) break;
                int ci = c % w + i0, cj = c / w + j0;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = ci + di, nj = cj + dj;
                        if (ni < i0 || nj < j0 || ni > i1 || nj > j1) continue;
                        float cc = cellCost[nj * wm.GW + ni];
                        if (float.IsInfinity(cc)) continue;
                        int nc = L(ni, nj);
                        float step = (di != 0 && dj != 0 ? 1.414f : 1f) * cc;
                        float ng = g[c] + step;
                        if (ng >= g[nc]) continue;
                        if (!float.IsInfinity(g[nc])) open.Remove((g[nc] + Heur(ni, nj), nc));
                        g[nc] = ng; from[nc] = c; open.Add((ng + Heur(ni, nj), nc));
                    }
            }
            float Heur(int i, int j) => (float)Math.Sqrt((i - bi) * (i - bi) + (j - bj) * (j - bj));
            var pts = new List<float> { St.X[b], St.Z[b] };
            if (from[goal] >= 0)
                for (int c = from[goal]; c >= 0 && c != L(ai, aj); c = from[c]) { pts.Add((c % w + i0 + 0.5f) * wm.CellW); pts.Add((c / w + j0 + 0.5f) * wm.CellH); }
            pts.Add(St.X[a]); pts.Add(St.Z[a]);
            return pts.ToArray();
        }
    }
}
