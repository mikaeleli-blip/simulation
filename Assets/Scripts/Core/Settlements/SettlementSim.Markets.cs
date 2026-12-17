using System;
using System.Collections.Generic;

namespace Simulation.Settlements
{
    /// <summary>
    /// Markets, towns and migration (review.md §5 step 6; settlements.md §3.1, §5, §7; population.md §9).
    /// A village becomes a market when ~1,000 people live within half a day's walk and no rival is closer than 10 km;
    /// the market makes craft and trade jobs, its non-farmers buy their grain from the villages that attend it, and
    /// its jobs pull the young from crowded villages. A market village of 500+ with a big enough hinterland and a
    /// quarter of its households off the land for five years running becomes a Town.
    /// </summary>
    public sealed partial class SettlementSim
    {
        readonly List<int> near = new List<int>();
        const float MarketFullKm = 10f, MarketRangeKm = 15f;     // w = 1 up to ⅓ day, 0 at ½ day
        const float WalkKmPerDay = 22f;
        const float Friction = 0.7f;                             // currency.md ExchangeFriction: barter (no coin yet)
        const float SellShare = 0.5f;
        public int FirstTownYear { get; private set; }

        bool HasMarket(int s) => (St.Inst[s] & Inst.Market) != 0;

        static float Reach(float d) => d <= MarketFullKm ? 1f : d >= MarketRangeKm ? 0f : (MarketRangeKm - d) / (MarketRangeKm - MarketFullKm);

        float SiteBonus(int s)
        {
            var f = Sites.Flags[St.Cell[s]];
            float b = 1f;
            if ((f & SiteFlags.Navigable) != 0) b *= 1.3f;
            else if ((f & SiteFlags.River) != 0) b *= 1.15f;      // a ford or crossing
            if ((f & SiteFlags.SeaNear) != 0) b *= 1.2f;          // a landing place
            return b;
        }

        float Dist(int a, int b) { float dx = St.X[a] - St.X[b], dz = St.Z[a] - St.Z[b]; return (float)Math.Sqrt(dx * dx + dz * dz); }

        int DaysToHarvest(int s, int doy) { int d = ((St.ExpectHarvestDoy[s] - doy) % 365 + 365) % 365; return d < 10 ? 10 : d; }

        /// <summary>Grain a place can spare this month: above its needs to the next harvest + 60 days (population.md §6.2).</summary>
        float SurplusAllowed(int s, int doy) => Math.Max(0f, St.FoodKg[s] - Pop.NeedKgDay[s] * (DaysToHarvest(s, doy) + 60));

        // ------------------------------------------------------------------ yearly: centrality, market, jobs

        void MarketReview(int s, int year)
        {
            float x = St.X[s], z = St.Z[s];
            Index.Within(St, x, z, MarketRangeKm, near);
            float c = 0f, bestD = float.MaxValue, rival = 0f;
            int best = -1;
            foreach (int j in near)
            {
                float d = j == s ? 0f : Dist(s, j);
                c += Pop.Pop[j] * Reach(d);
                if (j == s || !HasMarket(j)) continue;
                if (d < bestD || (Math.Abs(d - bestD) < 0.01f && best >= 0 && Pop.Pop[j] > Pop.Pop[best])) { bestD = d; best = j; }
                if (d < MarketFullKm) rival = Math.Max(rival, St.Centrality[j]);
            }
            c *= SiteBonus(s);
            St.Centrality[s] = c;

            if (!HasMarket(s))
            {
                bool mostCentral = true;
                foreach (int j in near) if (j != s && Dist(s, j) < MarketFullKm && St.Centrality[j] > c) { mostCentral = false; break; }
                if (St.Tier[s] >= Tier.Village && c >= 1000f && mostCentral && (rival <= 0f || c >= 1.5f * rival))
                {
                    St.Inst[s] |= Inst.Market; St.MarketYears[s] = 0; St.MarketLowYears[s] = 0;
                    cur.NewMarkets++; Version++;
                }
            }
            else
            {
                if (St.MarketYears[s] < short.MaxValue) St.MarketYears[s]++;
                if (St.Hinterland[s] < 500f) { if (++St.MarketLowYears[s] >= 10) { St.Inst[s] &= ~Inst.Market; St.MarketYears[s] = 0; Version++; } }
                else St.MarketLowYears[s] = 0;
            }
            St.MarketOf[s] = HasMarket(s) ? s : best;

            // jobs (settlements.md §3.1): a village keeps a smith, a miller and a carpenter; a market adds crafts and
            // trade for its hinterland and services for its own people
            float hh = Pop.Households[s];
            float jobs = St.Tier[s] >= Tier.Village ? 0.04f * hh : 0f;
            if (HasMarket(s)) jobs += 0.09f * Math.Max(0f, St.Hinterland[s] / 4.6f - hh) + 0.12f * hh + HubJobs(s) + (s < TradeJobsOf.Length ? TradeJobsOf[s] : 0f);
            St.JobSlots[s] = jobs;
            // local households take up jobs only slowly (most jobs go to newcomers, see LifeCycleMigration);
            // never more than 85 % of the place
            float target = Math.Min(jobs, 0.85f * hh);
            float nf = St.NonFarmHh[s];
            if (target > nf) nf += Math.Min(target - nf, 0.5f + 0.02f * hh);
            else nf = Math.Max(target, nf - (1f + 0.1f * nf));
            St.NonFarmHh[s] = Math.Max(0f, Math.Min(nf, hh));
        }

        /// <summary>Capacity, land ratio and openings after the territory and jobs are known.</summary>
        void UpdateCapacity(int s)
        {
            float hh = Pop.Households[s];
            float farmCap = St.UsableHa[s] / Farming.HaPerHousehold;
            St.Capacity_[s] = Math.Max(0.5f, farmCap + St.JobSlots[s]);
            St.LandRatio[s] = hh / St.Capacity_[s];
            float farmers = hh - St.NonFarmHh[s];
            float jobOpen = St.FoodShortfall[s] ? 0f : Math.Max(0f, St.JobSlots[s] - St.NonFarmHh[s]);
            St.Openings[s] = Math.Max(0f, farmCap - farmers) + jobOpen;
            St.JobOpenings[s] = jobOpen;
        }

        // ------------------------------------------------------------------ Village ⇄ Town (settlements.md §5.2, §7)

        void TownReview(int s, int year)
        {
            float pop = Pop.Pop[s], hh = Math.Max(1f, Pop.Households[s]);
            float nonFarm = St.NonFarmHh[s] / hh;
            if (St.Tier[s] == Tier.Village)
            {
                bool up = pop >= 500f && HasMarket(s) && St.MarketYears[s] >= 10 && St.Hinterland[s] >= 1500f && nonFarm >= 0.25f && St.ImportShare[s] >= 0.10f;
                St.UpStreak[s] = up ? (byte)Math.Min(255, St.UpStreak[s] + 1) : (byte)0;
                if (St.UpStreak[s] >= 5)
                {
                    St.Tier[s] = Tier.Town; St.UpStreak[s] = 0; St.DownStreak[s] = 0; Version++; cur.NewTowns++;
                    if (FirstTownYear == 0) FirstTownYear = year;
                    Log(year, FirstTownYear == year && cur.NewTowns == 1 && Chronicle.FindIndex(c => c.Kind == 4) < 0
                        ? $"{St.Name[s]} becomes the world's first town ({pop:N0} people)" : $"{St.Name[s]} has grown into a market town ({pop:N0} people)", s, 4);
                }
            }
            else if (St.Tier[s] == Tier.Town)
            {
                bool down = pop < 350f || nonFarm < 0.15f || !HasMarket(s);
                St.DownStreak[s] = down ? (byte)Math.Min(255, St.DownStreak[s] + 1) : (byte)0;
                if (pop < 200f || St.DownStreak[s] >= 10) { St.Tier[s] = Tier.Village; St.DownStreak[s] = 0; St.TierYears[s] = 0; Version++; Log(year, $"{St.Name[s]} is a village again", s, 4); }
            }
        }

        // ------------------------------------------------------------------ monthly market exchange (settlements.md §5.3)

        /// <summary>
        /// A market place's non-farmers buy their month's grain, and the place tops up a shortfall, from the surplus
        /// that attending villages bring (SurplusAllowed × SellShare × ExchangeFriction).
        /// </summary>
        void MarketBuy(int s, int doy, float needMonth, float other)
        {
            float hh = Math.Max(1f, Pop.Households[s]);
            float want = St.NonFarmHh[s] / hh * Math.Max(0f, needMonth - other);
            float cover = Pop.NeedKgDay[s] * (DaysToHarvest(s, doy) + 60) - St.FoodKg[s];
            if (cover > 0f) want += 0.25f * cover;
            if (want <= 1f) { St.FoodShortfall[s] = false; return; }
            // its own villages sell here first; a big town also draws on other markets' villages further out
            Index.Within(St, St.X[s], St.Z[s], SupplyKm(s), near);
            float offered = 0f;
            foreach (int j in near)
            {
                if (j == s || St.Tier[j] >= Tier.Town) continue;
                float share = St.MarketOf[j] == s ? SellShare : SellShare * 0.5f;
                offered += SurplusAllowed(j, doy) * share * Friction * Delivered(s, j);
            }
            float bought = Math.Min(want, offered);
            if (bought > 0f)
            {
                float k = bought / offered;
                foreach (int j in near)
                {
                    if (j == s || St.Tier[j] >= Tier.Town) continue;
                    float share = St.MarketOf[j] == s ? SellShare : SellShare * 0.5f;
                    float t = SurplusAllowed(j, doy) * share * Friction * k;   // leaves the village; part is lost on the road
                    St.FoodKg[j] -= t; St.SoldKgYear[j] += t;
                }
                St.FoodKg[s] += bought; St.ImportKgYear[s] += bought;
            }
            St.FoodShortfall[s] = bought < 0.8f * want;
        }

        // ------------------------------------------------------------------ migration (population.md §9)

        /// <summary>Yearly life-cycle migration: the young leave crowded or hungry places for openings within ~1½ days.</summary>
        void LifeCycleMigration(int s)
        {
            float L = St.LandRatio[s];
            // leaving home for service and apprenticeship is a normal stage of life (push ≥ 1 toward town jobs);
            // crowding and hunger push harder (population.md §9)
            float push = 1f + 1.5f * Math.Max(0f, Math.Min(1f, (L - 0.7f) / 0.6f)) + (Pop.Nutrition[s] < 0.9f ? 1f : 0f);
            float outN = Pop.MigrantsAtPushOne(s) * push;
            if (outN < 0.05f) return;
            Index.Within(St, St.X[s], St.Z[s], 50f, near);
            Span<float> w = stackalloc float[Math.Min(near.Count, 256)];
            int n = Math.Min(near.Count, 256);
            float sum = 0f;
            for (int k = 0; k < n; k++)
            {
                int j = near[k]; w[k] = 0f;
                if (j == s || St.Tier[j] == Tier.Camp || St.Openings[j] <= 0.2f) continue;
                bool urban = St.Tier[j] >= Tier.Town || HasMarket(j);
                // towns pull with jobs; a village pulls only if it has clearly more land per household than home
                float attract = urban ? St.JobOpenings[j] / Math.Max(1f, Pop.Households[j]) + 0.2f
                                      : 0.5f * Math.Max(0f, L - St.LandRatio[j] - 0.2f);
                if (attract <= 0f) continue;
                float days = Dist(s, j) / WalkKmPerDay;
                w[k] = attract * (float)Math.Exp(-days / (urban ? 2f : 1f));
                sum += w[k];
            }
            if (sum <= 0f) return;
            for (int k = 0; k < n; k++)
            {
                if (w[k] <= 0f) continue;
                int j = near[k];
                float flow = Math.Min(outN * w[k] / (sum + 0.5f), St.Openings[j] * 2.2f);
                if (flow < 0.05f) continue;
                bool urban = St.Tier[j] >= Tier.Town || HasMarket(j);
                float moved = Pop.MoveMigrants(s, j, flow, urban ? 0.55f : 0.5f);
                St.Openings[j] = Math.Max(0f, St.Openings[j] - moved / 2.2f);
                if (urban)
                {
                    float taken = Math.Min(St.JobOpenings[j], moved / 2.2f);
                    St.JobOpenings[j] -= taken; St.NonFarmHh[j] += taken;
                }
                St.MigrantsInYear[j] += moved;
                cur.Migrants += moved;
            }
        }

        /// <summary>Monthly crisis flight (population.md §9): 0.5–3 % a month leave a hungry place for a fed one nearby.</summary>
        void CrisisMigration(int s)
        {
            float N = Pop.Nutrition[s];
            if (N >= 0.85f || Pop.Pop[s] < 5f) return;
            float r = Math.Min(0.03f, 0.005f + 0.025f * (0.85f - N) / 0.35f);
            Index.Within(St, St.X[s], St.Z[s], 33f, near);
            int best = -1; float bw = 0f;
            foreach (int j in near)
            {
                if (j == s || St.Tier[j] == Tier.Camp || Pop.Nutrition[j] < 0.95f || St.FoodShortfall[j]) continue;
                float w = Pop.Pop[j] * (float)Math.Exp(-Dist(s, j) / WalkKmPerDay) * (St.Tier[j] >= Tier.Town || HasMarket(j) ? 1.5f : 1f);
                if (w > bw) { bw = w; best = j; }
            }
            if (best < 0) return;
            cur.Refugees += Pop.MoveShare(s, best, r);
        }

        // ------------------------------------------------------------------ yearly world pass

        void YearMarkets()
        {
            for (int s = 0; s < St.Count; s++) St.Hinterland[s] = 0f;
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s]) continue;
                int m = St.MarketOf[s];
                if (m >= 0 && St.Alive[m] && HasMarket(m)) St.Hinterland[m] += Pop.Pop[s];
                float share = St.EatenKgYear[s] > 0f ? St.ImportKgYear[s] / St.EatenKgYear[s] : 0f;
                St.ImportShare[s] = 0.67f * St.ImportShare[s] + 0.33f * share;
                St.ImportKgYear[s] = St.SoldKgYear[s] = St.EatenKgYear[s] = St.MigrantsInYear[s] = 0f;
            }
        }
    }
}
