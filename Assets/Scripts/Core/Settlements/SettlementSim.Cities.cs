using System;

namespace Simulation.Settlements
{
    /// <summary>
    /// Buildings, hubs and cities (review.md §5 step 9; settlements.md §3.3, §6), first cut. Villages build a
    /// temple; towns build palisades, harbours, guildhalls, stone walls and great temples with their slack labour,
    /// form a council and hold a fair. The biggest town within ~120 km of smaller ones becomes their hub and gains
    /// regional trade. Big towns buy grain from further away, at a cost that grows with distance (cheap by water).
    /// A town of 10,000+ with 3 of the 6 city functions for 5 years becomes a City.
    /// </summary>
    public sealed partial class SettlementSim
    {
        // projects: index into this table (0 = none)
        static readonly Inst[] ProjInst = { Inst.None, Inst.Temple, Inst.Palisade, Inst.Harbour, Inst.Guildhall, Inst.StoneWall, Inst.GreatTemple };
        static readonly string[] ProjName = { "", "a temple", "a palisade", "a harbour", "a guildhall", "stone walls", "a great temple" };
        public static string ProjectName(byte p) => p < ProjName.Length ? ProjName[p] : "";

        float ProjectCost(int s, int p)
        {
            float pop = Pop.Pop[s];
            // stone and timber within reach make building cheaper; carting them from afar up to 60 % dearer
            float stone = 1.6f - 0.6f * Access(s, Economy.Good.Stone) / 255f, timber = 1.6f - 0.6f * Access(s, Economy.Good.Timber) / 255f;
            return p switch { 1 => 1500f * timber, 2 => (3000f + 2f * pop) * timber, 3 => 8000f * timber, 4 => 3000f, 5 => (50000f + 20f * pop) * stone, 6 => (200000f + 20f * pop) * stone, _ => 0f };
        }

        bool Has(int s, Inst i) => (St.Inst[s] & i) != 0;

        /// <summary>Yearly: pick the next project (water → temple → defences → harbour → guilds → walls → prestige) and free rights.</summary>
        void BuildingReview(int s, int year)
        {
            float pop = Pop.Pop[s], hh = Pop.Households[s];
            bool town = St.Tier[s] >= Tier.Town;
            var f = Sites.Flags[St.Cell[s]];
            // rights and bodies cost no labour (settlements.md §3.3)
            if (town && !Has(s, Inst.Council) && pop >= 2000f && St.NonFarmHh[s] >= 0.5f * hh) { St.Inst[s] |= Inst.Council; Log(year, $"The burghers of {St.Name[s]} form a council", s, 1); }
            if (town && !Has(s, Inst.Fair) && St.MarketYears[s] >= 20 && St.HubTowns[s] >= 1) { St.Inst[s] |= Inst.Fair; Log(year, $"{St.Name[s]} holds its first yearly fair", s, 1); Version++; }
            if (St.Project[s] != 0 || Pop.Nutrition[s] < 0.9f) return;
            byte next = 0;
            bool wallsFirst = CE(s).PalisadeFirst && !Has(s, Inst.Palisade) && pop >= 150f;
            if (!wallsFirst && !Has(s, Inst.Temple) && hh >= 15f && Has(s, Inst.Shrine)) next = 1;
            else if (wallsFirst) next = 2;
            else if (!Has(s, Inst.Palisade) && (town || (pop >= 150f && year - St.LastRaidYear[s] < 20 && St.LastRaidYear[s] > 0))) next = 2;
            else if (town && !Has(s, Inst.Harbour) && (f & (SiteFlags.SeaNear | SiteFlags.Navigable)) != 0) next = 3;
            else if (town && pop >= 2000f && St.NonFarmHh[s] >= 150f && St.Guilds[s] < (pop >= 5000f ? 2 : 1)) next = 4;
            else if (town && pop >= 3000f && !Has(s, Inst.StoneWall)) next = 5;
            else if (town && pop >= 5000f && !Has(s, Inst.GreatTemple)) next = 6;
            if (next == 0) return;
            St.Project[s] = next; St.ProjectWd[s] = 0f;
        }

        /// <summary>Monthly: slack-season labour goes into the project (~3 % of the peak workforce, 5 % in villages).</summary>
        void BuildingMonthly(int s, int year)
        {
            byte p = St.Project[s];
            if (p == 0 || Pop.Nutrition[s] < 0.9f) return;
            float share = St.Tier[s] >= Tier.Town ? 0.03f : 0.05f;
            St.ProjectWd[s] += share * Pop.WorkersPeak[s] * 22f;
            if (St.ProjectWd[s] < ProjectCost(s, p)) return;
            if (p == 4) St.Guilds[s]++;
            St.Inst[s] |= ProjInst[p];
            St.Project[s] = 0; St.ProjectWd[s] = 0f;
            Version++;
            if (p >= 3) Log(year, $"{St.Name[s]} finishes {ProjectName(p)}", s, 1);
        }

        public int CityFunctions(int s)
        {
            int n = 0;
            if (Has(s, Inst.StoneWall)) n++;
            if (St.Guilds[s] >= 2) n++;
            if (Has(s, Inst.Council) || Has(s, Inst.Capital)) n++;
            if (Has(s, Inst.GreatTemple)) n++;
            if (Has(s, Inst.Fair) || Has(s, Inst.Harbour)) n++;
            if (St.HubTowns[s] >= 3) n++;
            return n;
        }

        /// <summary>Town ⇄ City (settlements.md §6.1, §7).</summary>
        void CityReview(int s, int year)
        {
            float pop = Pop.Pop[s];
            int fn = CityFunctions(s);
            if (St.Tier[s] == Tier.Town)
            {
                bool up = pop >= 10000f && fn >= 3;
                St.UpStreak[s] = up ? (byte)Math.Min(255, St.UpStreak[s] + 1) : (byte)0;
                if (St.UpStreak[s] >= 5)
                {
                    St.Tier[s] = Tier.City; St.UpStreak[s] = 0; St.DownStreak[s] = 0; Version++; cur.NewCities++;
                    Log(year, $"{St.Name[s]} has become a city of {pop:N0} people", s, 4);
                }
            }
            else if (St.Tier[s] == Tier.City)
            {
                bool down = pop < 7000f || fn < 2;
                St.DownStreak[s] = down ? (byte)Math.Min(255, St.DownStreak[s] + 1) : (byte)0;
                if (pop < 4000f || St.DownStreak[s] >= 10)
                {
                    St.Tier[s] = Tier.Town; St.DownStreak[s] = 0; Version++;
                    Log(year, $"{St.Name[s]} has shrunk back to a town", s, 4);
                }
            }
        }

        readonly System.Collections.Generic.List<int> townList = new System.Collections.Generic.List<int>();
        readonly System.Collections.Generic.List<int> regionals = new System.Collections.Generic.List<int>();
        /// <summary>Level 2 of the central places: the regional town a regional town looks to (−1: it is a capital),
        /// and a capital's whole territory (its own region plus the regions that look to it).</summary>
        public int[] CapitalOf = new int[0];
        public float[] Region2Pop = new float[0];
        float[] marketPeople = new float[0];

        const float RegionKm = 80f, CapitalKm = 250f;

        /// <summary>
        /// Central places in two levels (settlements.md §2.2, §6.1; Christaller's K = 3 steps): every market place looks
        /// to the biggest town within 80 km (~3 days) as its regional town, and every regional town to the biggest
        /// regional town within 250 km as its capital — one per 130–250 km, as the design's city spacing. A region
        /// counts everyone linked to its markets (attending them, or reached by their pedlars).
        /// </summary>
        void YearHubs()
        {
            if (CapitalOf.Length < St.Capacity) { Array.Resize(ref CapitalOf, St.Capacity); Array.Resize(ref Region2Pop, St.Capacity); Array.Resize(ref marketPeople, St.Capacity); }
            townList.Clear(); regionals.Clear();
            for (int s = 0; s < St.Count; s++)
            {
                St.HubTowns[s] = 0; St.RegionPop[s] = 0f; St.HubId[s] = -1; CapitalOf[s] = -1; Region2Pop[s] = 0f; marketPeople[s] = 0f;
                if (!St.Alive[s] || St.Tier[s] < Tier.Town) continue;
                townList.Add(s);
            }
            // everyone linked to a market
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s] || St.Clan[s] != ClanKind.None) continue;
                int m = MarketFor(s);
                if (m >= 0) marketPeople[m] += Pop.Pop[s];
            }
            // level 1: markets → regional town
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s] || !HasMarket(s)) continue;
                int best = -1; float bp = St.Tier[s] >= Tier.Town ? Pop.Pop[s] : 0f;
                foreach (int t in townList)
                {
                    if (t == s || Pop.Pop[t] <= bp) continue;
                    float dx = St.X[t] - St.X[s], dz = St.Z[t] - St.Z[s];
                    if (dx * dx + dz * dz > RegionKm * RegionKm) continue;
                    bp = Pop.Pop[t]; best = t;
                }
                St.HubId[s] = best;
                int h = best >= 0 ? best : s;
                St.RegionPop[h] += Math.Max(marketPeople[s], St.Hinterland[s]);
                if (best >= 0 && St.Tier[s] >= Tier.Town) St.HubTowns[best] = (byte)Math.Min(255, St.HubTowns[best] + 1);
            }
            // level 2: regional towns → capital
            foreach (int t in townList) if (St.HubId[t] < 0) regionals.Add(t);
            foreach (int r in regionals)
            {
                int best = -1; float bp = Pop.Pop[r];
                foreach (int o in regionals)
                {
                    if (o == r || Pop.Pop[o] <= bp) continue;
                    float dx = St.X[o] - St.X[r], dz = St.Z[o] - St.Z[r];
                    if (dx * dx + dz * dz > CapitalKm * CapitalKm) continue;
                    bp = Pop.Pop[o]; best = o;
                }
                CapitalOf[r] = best;
            }
            foreach (int r in regionals)
            {
                int c = CapitalOf[r] >= 0 ? CapitalOf[r] : r;
                Region2Pop[c] += St.RegionPop[r];
                if (CapitalOf[r] >= 0) St.HubTowns[c] = (byte)Math.Min(255, St.HubTowns[c] + 1);
            }
        }

        /// <summary>Jobs at a central place for the places that look to it: regional crafts and trade for its region
        /// (5 % of the region's households), and for a capital the same for the other regions of its territory (their
        /// higher-order trade, crafts, law and services); a harbour or a fair adds 30 %.</summary>
        float HubJobs(int s)
        {
            if (St.Tier[s] < Tier.Town || St.HubId[s] >= 0) return 0f;
            float longTrade = Has(s, Inst.Harbour) || Has(s, Inst.Fair) ? 1.3f : 1f;
            float own = Math.Max(St.Hinterland[s], s < marketPeople.Length ? marketPeople[s] : 0f);
            float jobs = 0.05f * Math.Max(0f, St.RegionPop[s] - own) / 4.6f;
            if (s < CapitalOf.Length && CapitalOf[s] < 0) jobs += 0.05f * Math.Max(0f, Region2Pop[s] - St.RegionPop[s]) / 4.6f;
            return jobs * longTrade;
        }

        public bool IsCapital(int s) => s < CapitalOf.Length && St.Tier[s] >= Tier.Town && St.HubId[s] < 0 && CapitalOf[s] < 0 && Region2Pop[s] > St.RegionPop[s] + 1f;

        /// <summary>
        /// How far a market place buys grain (settlements.md §6.2): 15 km for a village market; for a town, what its
        /// cornmongers reach as it grows (20 km at 500 people, 30 at 2,000, 70 at 10,000) or, when bread is dear, as far
        /// as the price pays for the cartage (von Thünen): at ~0.33 % of the load per km, grain at 1.5× is worth fetching
        /// from ~110 km, at 2× from ~160 km (at most 200). Twice as far for a port or river town (at most 300).
        /// </summary>
        float SupplyKm(int s)
        {
            float pop = Pop.Pop[s];
            if (St.Tier[s] < Tier.Town) return MarketRangeKm;
            float r = Math.Max(MarketRangeKm, 17.5f + pop / 200f);
            float p = St.GrainPrice[s];
            if (p > 1.05f) r = Math.Max(r, 10f + (1f - 1f / p) / 0.0033f);
            r = Math.Min(200f, r);
            if ((Sites.Flags[St.Cell[s]] & (SiteFlags.SeaNear | SiteFlags.Navigable)) != 0) r = Math.Min(300f, r * 2f);
            return r;
        }

        /// <summary>Share of the grain that arrives: ~0.33 % lost per km overland beyond the first 10, 1/6 of that by water.</summary>
        float Delivered(int s, int j)
        {
            float d = Math.Max(0f, Dist(s, j) - 10f);
            bool water = (Sites.Flags[St.Cell[s]] & (SiteFlags.SeaNear | SiteFlags.Navigable)) != 0 && (Sites.Flags[St.Cell[j]] & (SiteFlags.SeaNear | SiteFlags.Navigable | SiteFlags.River)) != 0;
            return Math.Max(0.2f, 1f - 0.0033f * d / (water ? 6f : 1f));
        }
    }
}
