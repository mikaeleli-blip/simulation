using System;

namespace Simulation.Settlements
{
    /// <summary>
    /// Zones of control (polities.md §9): who holds each 4 km cell of land. Every place reaches out over the land around
    /// it, as far as a few hours' walk by terrain (a village ~9 km of easy going, a town ~16, a city ~24; less across
    /// forest, marsh and mountain); the nearest place by travel cost wins the cell. A realm's zone is the land its places
    /// hold; land held by free villages is free; land nobody reaches is wild. Horse-lord clans hold the open grassland
    /// within a long ride. Rebuilt when realms change (and every decade as places grow).
    /// </summary>
    public sealed partial class SettlementSim
    {
        public int TerritoryW, TerritoryH; public float TerritoryKm;
        /// <summary>Per 4 km cell, rows south-first: the realm id holding it, −1 land held by free places, −2 nobody.</summary>
        public int[] Territory = new int[0];
        /// <summary>Bumped whenever <see cref="Territory"/> is rebuilt.</summary>
        public int TerritoryVersion;
        int territoryBuiltFor = -1;
        byte[] tCost; float[] tDist;

        struct TNode { public float D, Reach; public int Cell, Owner; public bool Open; }
        TNode[] heap = new TNode[1 << 16]; int heapN;

        void HeapPush(TNode n)
        {
            if (heapN == heap.Length) Array.Resize(ref heap, heap.Length * 2);
            int i = heapN++;
            while (i > 0) { int p = (i - 1) >> 1; if (heap[p].D <= n.D) break; heap[i] = heap[p]; i = p; }
            heap[i] = n;
        }

        TNode HeapPop()
        {
            var top = heap[0]; var last = heap[--heapN];
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1; if (l >= heapN) break;
                int r = l + 1, m = r < heapN && heap[r].D < heap[l].D ? r : l;
                if (heap[m].D >= last.D) break;
                heap[i] = heap[m]; i = m;
            }
            if (heapN > 0) heap[i] = last;
            return top;
        }

        void EnsureTerritoryGrid()
        {
            if (tCost != null) return;
            TerritoryW = Sites.W / 2; TerritoryH = Sites.H / 2; TerritoryKm = Sites.CellKm * 2f;
            int n = TerritoryW * TerritoryH;
            tCost = new byte[n]; Territory = new int[n]; tDist = new float[n];
            for (int j = 0; j < TerritoryH; j++)
                for (int i = 0; i < TerritoryW; i++)
                {
                    int water = 0, sum = 0, land = 0;
                    for (int b = 0; b < 2; b++)
                        for (int a = 0; a < 2; a++)
                        {
                            int c = (2 * j + b) * Sites.W + 2 * i + a;
                            if (Sites.Landmass[c] == 0 || Sites.Cost10[c] == 0) water++; else { sum += Sites.Cost10[c]; land++; }
                        }
                    tCost[j * TerritoryW + i] = water >= 3 || land == 0 ? (byte)0 : (byte)(sum / land);
                }
        }

        static float TierReach(Tier t) => t switch { Tier.Hamlet => 6f, Tier.Village => 9f, Tier.Town => 16f, Tier.City => 24f, _ => 0f };

        /// <summary>Multi-source Dijkstra over land by foot travel cost (Travel.TerrainCost); each place reaches its own range.</summary>
        void BuildTerritory()
        {
            EnsureTerritoryGrid();
            int W = TerritoryW, H = TerritoryH; float km = TerritoryKm;
            Array.Fill(Territory, -2); Array.Fill(tDist, float.MaxValue);
            heapN = 0;
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s] || (St.Tier[s] == Tier.Camp && St.Clan[s] == ClanKind.None)) continue;
                int i = (int)(St.X[s] / km), j = (int)(St.Z[s] / km);
                if (i < 0 || j < 0 || i >= W || j >= H) continue;
                int c = j * W + i;
                if (St.Clan[s] != ClanKind.None)
                {
                    if (St.Polity[s] < 0) continue;     // free clans hold no land of their own here
                    HeapPush(new TNode { D = 0f, Cell = c, Owner = St.Polity[s], Reach = 70f, Open = true });
                    continue;
                }
                float reach = TierReach(St.Tier[s]) + (HasMarket(s) ? 3f : 0f);
                int owner = St.Polity[s] >= 0 ? St.Polity[s] : -1;
                if (owner >= 0) reach *= 1.3f;
                if (tCost[c] == 0) { tCost[c] = 10; }   // a coastal place stands on its own cell
                HeapPush(new TNode { D = 0f, Cell = c, Owner = owner, Reach = reach });
            }
            float diag = km * 1.41421356f;
            while (heapN > 0)
            {
                var n = HeapPop();
                if (n.D >= tDist[n.Cell]) continue;
                tDist[n.Cell] = n.D; Territory[n.Cell] = n.Owner;
                int ci = n.Cell % W, cj = n.Cell / W;
                float own = tCost[n.Cell] * 0.1f;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = ci + di, nj = cj + dj;
                        if (ni < 0 || nj < 0 || ni >= W || nj >= H) continue;
                        int nc = nj * W + ni;
                        byte cost = tCost[nc];
                        if (cost == 0 || (n.Open && cost > 13)) continue;
                        float nd = n.D + (di != 0 && dj != 0 ? diag : km) * 0.5f * (own + cost * 0.1f);
                        if (nd > n.Reach || nd >= tDist[nc]) continue;
                        HeapPush(new TNode { D = nd, Cell = nc, Owner = n.Owner, Reach = n.Reach, Open = n.Open });
                    }
            }
            territoryBuiltFor = PolityVersion;
            TerritoryVersion++;
        }
    }
}
