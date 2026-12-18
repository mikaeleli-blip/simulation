using System;
using System.Collections.Generic;
using Simulation.Cultures;
using Simulation.Economy;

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
        float grainIdx, grainW;                                  // this year's grain price, weighted by townsfolk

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
        /// <summary>The part of a village's store between its needs to the harvest and its two-month (+ custom) margin.</summary>
        float Margin(int s, int doy) => Math.Max(0f, St.FoodKg[s] - Pop.NeedKgDay[s] * DaysToHarvest(s, doy)) - SurplusAllowed(s, doy);
        /// <summary>Share of that margin farmers will sell at price p: none at ×1.2, all of it by ×4.</summary>
        static float MarginShare(float p) => Math.Max(0f, Math.Min(1f, (p - 1.2f) / 2.8f));
        /// <summary>Wanted minus offered at price p (King's elasticities, plus margin sales when dear).</summary>
        static float Excess(float p, float wantH, float offered, float margin) =>
            wantH * (float)Math.Pow(p, -Goods.GrainEd) - offered * (float)Math.Pow(p, Goods.GrainEs) - margin * MarginShare(p);
        float SurplusAllowed(int s, int doy) => Math.Max(0f, St.FoodKg[s] - Pop.NeedKgDay[s] * (DaysToHarvest(s, doy) + 60 + 30f * CE(s).ReserveMonths));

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
            // townsfolk need bakers, brewers, builders, carters and servants of their own (settlements.md §3.1); the bigger
            // the town, the more of its work serves its own people (the urban economic base: a quarter at 2,000 people,
            // half at 11,000+)
            if (St.Tier[s] >= Tier.Town) jobs += ServiceShare(s) * St.NonFarmHh[s];
            St.JobSlots[s] = jobs;
            // local households take up jobs only slowly (most jobs go to newcomers, see LifeCycleMigration);
            // never more than 85 % of the place
            float target = Math.Min(jobs, 0.85f * hh);
            float nf = St.NonFarmHh[s];
            if (target > nf) nf += Math.Min(target - nf, 0.5f + 0.02f * hh);
            else nf = Math.Max(target, nf - (1f + 0.1f * nf));
            St.NonFarmHh[s] = Math.Max(0f, Math.Min(nf, hh));
        }

        float ServiceShare(int s) => Math.Max(0.25f, Math.Min(0.5f, 0.25f + 0.1f * (float)Math.Log(Math.Max(1f, Pop.Pop[s]) / 2000f, 2)));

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
        /// The monthly grain market (supply and demand). The townsfolk want their month's grain (and a top-up when the
        /// place's own store is short); the attending villages offer what they can spare (SurplusAllowed × SellShare ×
        /// ExchangeFriction, less what is lost on the road). The price settles where the two meet: when more is wanted
        /// than offered it rises — fewer buy, and farmers sell a little more of their store — and when grain is plentiful
        /// it falls and farmers keep it back. With Gregory King's elasticities a tenth short raises it ~30 %, half short
        /// ~×5.7. The price moves 40 % of the way to that level each month, so it climbs through a hungry spring and
        /// drops after the harvest. What is bought at that price is what the townsfolk eat.
        /// </summary>
        void MarketBuy(int s, int doy, float needMonth, float other)
        {
            float hh = Math.Max(1f, Pop.Households[s]);
            float want = St.NonFarmHh[s] / hh * Math.Max(0f, needMonth - other);
            float cover = Pop.NeedKgDay[s] * (DaysToHarvest(s, doy) + 60) - St.FoodKg[s];
            if (cover > 0f) want += 0.25f * cover;
            // its own villages sell here first; a big town also draws on other markets' villages further out
            Index.Within(St, St.X[s], St.Z[s], SupplyKm(s), near);
            float offered = 0f, most = 0f, margin = 0f;
            foreach (int j in near)
            {
                if (j == s || St.Tier[j] >= Tier.Town) continue;
                float sh = St.MarketOf[j] == s ? SellShare : SellShare * 0.5f;
                float k = Friction * Delivered(s, j) * CE(j).SellMult;
                float spare = SurplusAllowed(j, doy) * k;
                offered += spare * sh;
                most += spare * 0.9f;
                margin += Margin(j, doy) * k * sh;
            }
            // the price where wanted meets offered: the villages' spare stock (above their own needs to two months past
            // the harvest) against what the townsfolk need over the same stretch. When bread gets dear, farmers also sell
            // part of that two-month margin (none at ×1.2, all of their share by ×4), so a thin market before the harvest
            // climbs only as far as the real shortage, not to the ceiling. Then 40 % of the way there this month.
            float horizon = (DaysToHarvest(s, doy) + 60) / 30.4f;
            float wantH = St.NonFarmHh[s] / hh * Math.Max(0f, needMonth - other) * horizon + Math.Max(0f, cover);
            float target;
            if (wantH <= 1f) target = offered > 1f ? Goods.GrainLo : 1f;
            else
            {
                float lo = Goods.GrainLo, hi = Goods.GrainHi;
                if (Excess(hi, wantH, offered, margin) > 0f) target = hi;
                else if (Excess(lo, wantH, offered, margin) < 0f) target = lo;
                else
                {
                    for (int it = 0; it < 24; it++) { float mid = 0.5f * (lo + hi); if (Excess(mid, wantH, offered, margin) > 0f) lo = mid; else hi = mid; }
                    target = 0.5f * (lo + hi);
                }
            }
            float p0 = St.GrainPrice[s] > 0f ? St.GrainPrice[s] : 1f;
            float r = St.GrainPrice[s] = p0 + 0.4f * (target - p0);
            float mShare = MarginShare(r);
            if (r >= 4f) cur.DearMarketMonths++;
            most += margin * mShare * 0.9f;
            grainIdx += r * St.NonFarmHh[s]; grainW += St.NonFarmHh[s];
            if (want <= 1f) { St.FoodShortfall[s] = false; return; }
            // at that price: townsfolk buy less when dear; farmers sell more when dear and hold back when cheap
            float demand = want * (float)Math.Pow(r, -Goods.GrainEd);
            float supply = Math.Min(most, offered * (float)Math.Pow(r, r >= 1f ? Goods.GrainEs : 1.0) + margin * mShare);
            float bought = Math.Min(demand, supply);
            float pool = offered + margin * mShare;
            if (bought > 0f && pool > 0f)
            {
                float k = bought / pool, got = 0f;
                foreach (int j in near)
                {
                    if (j == s || St.Tier[j] >= Tier.Town) continue;
                    float share = Math.Min(0.9f, (St.MarketOf[j] == s ? SellShare : SellShare * 0.5f) * k);
                    float t = (SurplusAllowed(j, doy) + mShare * Margin(j, doy)) * Friction * CE(j).SellMult * share;   // leaves the village; part is lost on the road
                    St.FoodKg[j] -= t; St.SoldKgYear[j] += t;
                    got += t * Delivered(s, j);
                }
                bought = got;
                St.FoodKg[s] += bought; St.ImportKgYear[s] += bought;
            }
            St.FoodShortfall[s] = bought < 0.8f * want;
            if (r >= 3f && St.Tier[s] >= Tier.Town && Pop.Pop[s] >= 500f)
            {
                int year = YearOf(Day);
                if (year - St.DearYear[s] >= 10)
                {
                    St.DearYear[s] = (short)Math.Min(short.MaxValue, year);
                    Log(year, $"Bread is dear in {St.Name[s]}: grain at {r:0.#} times the usual price", s, 2);
                }
            }
        }

        // ------------------------------------------------------------------ migration (population.md §9)

        /// <summary>Yearly life-cycle migration: the young leave crowded or hungry places for openings within ~1½ days.</summary>
        void LifeCycleMigration(int s)
        {
            float L = St.LandRatio[s];
            // leaving home for service and apprenticeship is a normal stage of life (push ≥ 1 toward town jobs);
            // crowding and hunger push harder (population.md §9)
            // (a town's crowding is a want of work: none while it has jobs waiting)
            float crowd = St.Tier[s] >= Tier.Town && St.JobOpenings[s] >= 1f ? 0f : 1.5f * Math.Max(0f, Math.Min(1f, (L - 0.7f) / 0.6f));
            float push = (1f + crowd + (Pop.Nutrition[s] < 0.9f ? 1f : 0f)) * CE(s).MigrationMult;
            float outN = Pop.MigrantsAtPushOne(s) * push;
            if (outN < 0.05f) return;
            Index.Within(St, St.X[s], St.Z[s], 50f, near);
            int n = Math.Min(near.Count, 256), nt = townList.Count;
            // townsfolk move only up the hierarchy, to bigger towns (Ravenstein's step migration toward the great
            // centres of commerce), or to a village with land to spare
            bool fromTown = St.Tier[s] >= Tier.Town;
            if (wMig.Length < n + nt) wMig = new float[n + nt + 64];
            float sum = 0f;
            for (int k = 0; k < n; k++)
            {
                int j = near[k]; wMig[k] = 0f;
                // towns are weighed below, with migration fields that grow with the town
                if (j == s || St.Tier[j] == Tier.Camp || St.Tier[j] >= Tier.Town || St.Openings[j] <= 0.2f) continue;
                bool urban = HasMarket(j);
                if (urban && fromTown) continue;
                // a market village pulls with its jobs; a village pulls only if it has clearly more land per household than home
                float attract = urban ? St.JobOpenings[j] / Math.Max(1f, Pop.Households[j]) + 0.2f
                                      : 0.5f * Math.Max(0f, L - St.LandRatio[j] - 0.2f);
                if (attract <= 0f) continue;
                float days = Dist(s, j) / WalkKmPerDay;
                wMig[k] = attract * (float)Math.Exp(-days / (urban ? 2f : 1f));
                sum += wMig[k];
            }
            // towns pull with the work waiting there (unfilled jobs mean good wages: twice the village rate) and harder and
            // from further the bigger they are (a gravity model: more and more varied work, and word of it travels):
            // pull ×(pop/1,000)^0.75 (×1 at 1,000 people, ×3.4 at 5,000, ×6 at 11,000+) and reach D = 2 days ×√(pop/1,000),
            // up to 6 days at 9,000+ (a city's migration field reaches 100–250 km: population.md §9 "nearest City ≤ 10
            // days", settlements.md §6.3)
            for (int k = 0; k < nt; k++)
            {
                int j = townList[k]; wMig[n + k] = 0f;
                if (j == s || !St.Alive[j] || St.Tier[j] < Tier.Town || St.Openings[j] <= 0.2f) continue;
                if (fromTown && Pop.Pop[j] <= Pop.Pop[s]) continue;
                float size = TownPull(j);
                float D = 2f * Math.Max(1f, Math.Min(3f, (float)Math.Sqrt(Pop.Pop[j] / 1000f)));
                float days = Dist(s, j) / WalkKmPerDay;
                if (days > 3f * D) continue;
                wMig[n + k] = size * (2f * St.JobOpenings[j] / Math.Max(1f, Pop.Households[j]) + 0.2f) * (float)Math.Exp(-days / D);
                sum += wMig[n + k];
            }
            if (sum <= 0f) return;
            // StayWeight 0.5; the young of a town with work waiting mostly take it at home
            float stay = 0.5f;
            if (St.Tier[s] >= Tier.Town) stay += TownPull(s) * (2f * St.JobOpenings[s] / Math.Max(1f, Pop.Households[s]) + 0.2f);
            for (int k = 0; k < n + nt; k++)
            {
                float wk = wMig[k];
                if (wk <= 0f) continue;
                int j = k < n ? near[k] : townList[k - n];
                float flow = Math.Min(outN * wk / (sum + stay), St.Openings[j] * 2.2f);
                if (flow < 0.05f) continue;
                bool urban = St.Tier[j] >= Tier.Town || HasMarket(j);
                float moved = Pop.MoveMigrants(s, j, flow, urban ? 0.55f : 0.5f);
                OnArrival(j, s, moved);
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
        float[] wMig = new float[512];
        float TownPull(int j) => Math.Max(1f, Math.Min(6f, (float)Math.Pow(Math.Max(1f, Pop.Pop[j]) / 1000f, 0.75)));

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
            float fled = Pop.MoveShare(s, best, r);
            OnArrival(best, s, fled);
            cur.Refugees += fled;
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
