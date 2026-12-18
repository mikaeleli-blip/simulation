using System;
using System.Collections.Generic;
using Simulation.Cultures;
using Simulation.Population;
using Simulation.Weather;

namespace Simulation.Settlements
{
    /// <summary>One year of the whole world, for the history chart and calibration (founding.md §9.2).</summary>
    public struct YearStats
    {
        public int Year, Settlements, Villages, Hamlets, Ruins, Foundings, FailedFoundings, Abandoned, Leaps;
        public int AbFew, AbDecline, AbHunger, AbHazard, AbDied;   // abandonment reasons
        public int Markets, Towns, NewMarkets, NewTowns, Clans, NewClans, ClansSettled, Raids;
        public float NomadPeople, NomadTradeKg, EpidemicDeaths, PlagueDeaths;
        public int Outbreaks, PlagueWaves, Cities, NewCities;
        public float UrbanPeople, LargestTown, Migrants, Refugees;
        public float People, Births, Deaths, HungerDeaths, MeanNutrition, MeanL;
        public float GrainPrice, SaltPrice, IronPrice, ClothPrice, TradeD;   // prices: × usual, weighted by buyers; trade in d
        public int DearMarketMonths;                                        // market-months with grain at ×4 or more
        public int Realms, TopRealms, Kingdoms, Republics, TempleCities, Confederacies, HorseLordRealms, Leagues;   // polities.md
        public float RealmPeople;                                           // people in a realm (any tier)
        public int Cultures, Families, Languages, Faiths, NewCultures;     // living peoples (branches count), families, tongues, faiths
    }

    /// <summary>
    /// The first playable slice (review.md §5 steps 1–5): farming villages and hamlets that eat, farm, grow, starve in
    /// bad years, split and spread over empty land. Runs on the game clock right after the weather's daily step:
    /// harvest events from each cell's crop model, a staggered monthly step (food, rationing, demography), and a yearly
    /// review 30 days after the harvest (territory, clearing, tier, abandonment, founding daughter villages).
    /// Engine-free and deterministic for a seed.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public readonly SiteMap Sites;
        public readonly WeatherModel Weather;
        public readonly SettlementStore St = new SettlementStore();
        public readonly Demography Pop = new Demography();
        public readonly SettlementIndex Index;
        public readonly LandClaims Claims;
        public readonly List<YearStats> History = new List<YearStats>();
        public readonly ulong Seed;
        public readonly float[] T30;            // 30-day mean temperature per weather cell
        public long Day { get; private set; } = -1;
        /// <summary>Bumped whenever settlements are added, removed or change tier (the map rebuilds its list).</summary>
        public int Version { get; private set; }
        public int AliveCount { get; private set; }
        public float TotalPeople { get; private set; }

        YearStats cur;
        const float AidRangeKm = 44f;            // two days' walk

        public SettlementSim(SiteMap sites, WeatherModel weather, ulong seed)
        {
            Sites = sites; Weather = weather; Seed = seed;
            Index = new SettlementIndex(weather.GW, weather.GH, weather.CellW);
            Claims = new LandClaims(sites.W * sites.H);
            T30 = new float[weather.GW * weather.GH];
            foreach (int k in weather.Land) T30[k] = weather.DayTMean[k];
            InitResources();
        }

        public static int YearOf(long day) => (int)(day / WorldClock.DaysPerYear) + 1;
        public static int DoyOf(long day) => (int)(day % WorldClock.DaysPerYear);

        static (int month, int dom) MonthOf(int doy)
        {
            for (int m = 0; m < 12; m++) { if (doy < WorldClock.DaysInMonth[m]) return (m, doy); doy -= WorldClock.DaysInMonth[m]; }
            return (11, 30);
        }

        // ================================================================ creating settlements

        /// <summary>A new farming place at (x, z) with no people yet. Claims its own 2 km cell.</summary>
        public int Create(float x, float z, int people, int parent, int year, long day, FoundingCause cause, MoveType move)
        {
            int s = St.Add(x, z);
            Pop.EnsureCapacity(St.Count);
            Pop.Clear(s);
            int c = Sites.Cell(x, z), wc = Sites.WeatherCellOf(c);
            St.Cell[s] = c; St.WCell[s] = wc; St.Culture[s] = (ushort)people; St.Parent[s] = parent;
            St.FoundedYear[s] = year; St.FoundedDay[s] = day; St.LastReviewDay[s] = day;
            St.Cause[s] = cause; St.Move[s] = move;
            var regime = Weather.Crops.Regime[wc];
            St.Rot[s] = Farming.RotationFor(regime, (Biome)Sites.BiomeId[c]);
            St.WetPaddy[s] = St.Rot[s] == Rotation.Annual && (Sites.BiomeId[c] == (byte)Biome.Wetland || Sites.BiomeId[c] == (byte)Biome.SubtropicalForest || Weather.PAnn[wc] > 1500f);
            St.HarvestSeenYear[s] = Weather.Crops.LastHarvestYear[wc];
            St.ExpectHarvestDoy[s] = (short)(Weather.Crops.Harvests[wc] > 0 ? Weather.Crops.LastHarvestDay[wc] : Farming.DefaultHarvestDoy(regime));
            Claims.Claim(c, s);
            Index.Add(s, x, z);
            Pop.Sanitation[s] = (Sites.Flags[c] & SiteFlags.Fresh) != 0 ? 0.15f : 0f;
            InitAccess(s);
            // its people, faith and name (Year-1 places are named after the peoples are seeded)
            if (CulturesReady)
            {
                if (parent >= 0) InheritCulture(s, parent, year);
                else { EnsureCultureArrays(); EnvOf(s, envS, s * EnvN); St.Faith[s] = (ushort)Math.Max(0, CultureList[Math.Min(people, CultureList.Count - 1)].FaithId); NamePlace(s, -1); }
            }
            Version++;
            return s;
        }

        // ================================================================ the daily tick

        /// <summary>Advance to the end of absolute day `day` (call right after the weather's daily step for that day).</summary>
        public void StepDay(long day)
        {
            Day = day;
            int year = YearOf(day), doy = DoyOf(day);
            var (month, dom) = MonthOf(doy);
            var crops = Weather.Crops;
            foreach (int k in Weather.Land) T30[k] = T30[k] * 0.9672f + Weather.DayTMean[k] * 0.0328f;

            int n = St.Count;
            for (int s = 0; s < n; s++)
            {
                if (!St.Alive[s]) continue;
                if (St.Clan[s] != ClanKind.None) { if (dom == s % 28) ClanMonthly(s, month, year, doy, day); continue; }
                int wc = St.WCell[s];
                if (crops.LastHarvestYear[wc] != St.HarvestSeenYear[s]) Harvest(s, year, doy, day);
                if (St.ReviewDoy[s] == doy || day - St.LastReviewDay[s] > 420) YearlyReview(s, year, day);
                if (!St.Alive[s]) continue;
                if (dom == s % 28) Monthly(s, month, year, doy, day);
            }
            if (doy == WorldClock.DaysPerYear - 1) CloseYear(year, day);
        }

        // ================================================================ food

        float AnnualNeed(int s) => Pop.NeedKgDay[s] * 365f;

        /// <summary>Non-grain food a month (dairy, meat, garden, fish: ~20 % of the diet), plus wild food for young places.</summary>
        float OtherFoodMonth(int s, int year)
        {
            float hh = Pop.Households[s];
            if (hh <= 0) return 0f;
            float nonArable = Math.Max(0f, St.UsableHa[s] - St.ArableHa[s]);
            float adequacy = Math.Max(0.3f, Math.Min(1.2f, nonArable / Math.Max(1f, hh) / 5f));
            float other = hh * 230f / 12f * adequacy;
            float age = year - St.FoundedYear[s];
            if (St.Parent[s] >= 0 && age < 15)
                other += Pop.NeedKgDay[s] * 30.4f * (0.06f + 0.10f * Sites.ForestShare(St.Cell[s])) * (1f - age / 15f);
            return other;
        }

        void Harvest(int s, int year, int doy, long day)
        {
            int wc = St.WCell[s];
            var crops = Weather.Crops;
            St.HarvestSeenYear[s] = crops.LastHarvestYear[wc];
            var rot = St.Rot[s];
            float share = Farming.SownShare(rot), seedRate = Farming.SeedKgPerHa(rot, St.WetPaddy[s]);
            float need = St.ArableHa[s] * share * seedRate;
            float sownFrac = need > 0 ? Math.Min(1f, St.SeedKg[s] / need) : 0f;
            // a place founded less than ~4 months ago had no time to sow this crop
            if (day - St.FoundedDay[s] < 120) sownFrac = 0f;
            float sown = St.ArableHa[s] * share * sownFrac;
            float reaped = Farming.ReapedShare(rot, sown, Pop.WorkersPeak[s]);
            float y = crops.LastYield[wc];
            float tools = 0.93f + 0.07f * Met(s, Economy.Good.Iron);                // iron for ploughshares and sickles
            float grain = sown * 1000f * y * Farming.CropFactor(rot, St.WetPaddy[s]) * St.Soil[s] * Farming.DistanceFactor(St.Radius[s]) * reaped * tools;
            float seedNext = St.ArableHa[s] * share * seedRate;
            St.SeedKg[s] = Math.Min(grain, seedNext);
            grain -= St.SeedKg[s];
            // offerings to the shrine (a folk faith's ~5 %; religion.md's tithe comes later) and oats for the plough
            // oxen (one ox per 9 ha of arable, 1.5 kg a working day: ~25 kg per arable ha)
            var faith = FaithOfPlace(s);
            float offering = grain * (faith != null ? faith.Offering : 0.05f);
            grain -= offering;
            St.TempleKg[s] += offering * (faith != null ? faith.Charity : 0.3f);   // kept back for hungry years
            grain = Math.Max(0f, grain - St.ArableHa[s] * 25f);
            St.FoodKg[s] += grain;
            St.LastHarvestKg[s] = grain;
            St.LastYieldRatio[s] = y / Math.Max(0.05f, crops.NormalYield[wc]);
            if (St.LastYieldRatio[s] < 0.5f && St.Harvests[s] > 0) CultureEvent(s, MemoryKind.Drought, St.LastYieldRatio[s] < 0.3f ? 0.85f : 0.5f, year);
            float annual = AnnualNeed(s);
            float own = annual > 0 ? (grain + OtherFoodMonth(s, year) * 12f) / annual : 1f;
            St.OwnFoodShare[s] = own;
            St.HungerBits[s] = (byte)(((St.HungerBits[s] << 1) | (own < 0.7f ? 1 : 0)) & 7);
            St.LowFoodYears[s] = own < 0.4f ? (byte)Math.Min(255, St.LowFoodYears[s] + 1) : (byte)0;
            if (crops.Harvests[wc] > 0) St.ExpectHarvestDoy[s] = (short)crops.LastHarvestDay[wc];
            St.ReviewDoy[s] = (short)((doy + 30) % WorldClock.DaysPerYear);
            if (St.Harvests[s] < 255) St.Harvests[s]++;
        }

        void Monthly(int s, int month, int year, int doy, long day)
        {
            int wc = St.WCell[s];
            float needDay = Pop.NeedKgDay[s];
            float days = WorldClock.DaysInMonth[month];
            float need = needDay * days;
            float other = OtherFoodMonth(s, year);
            int dth = DaysToHarvest(s, doy);
            if (HasMarket(s)) MarketBuy(s, doy, need, other);

            float ration = RationFor(s, needDay, other, dth);
            if (ration < 0.85f) { KinAid(s, needDay * dth * (1f - ration)); ration = RationFor(s, needDay, other, dth); }
            if (ration < 0.8f && St.TempleKg[s] > 1f)
            {
                // the shrine opens its store (religion.md §4.3 charity)
                float give = Math.Min(St.TempleKg[s], needDay * dth * (0.85f - ration));
                St.TempleKg[s] -= give; St.FoodKg[s] += give; ration = RationFor(s, needDay, other, dth);
            }
            if (ration < 0.70f) { float r = St.SeedKg[s] * 0.5f; St.SeedKg[s] -= r; St.FoodKg[s] += r; ration = RationFor(s, needDay, other, dth); }
            if (ration < 0.55f) { St.FoodKg[s] += St.SeedKg[s]; St.SeedKg[s] = 0; ration = RationFor(s, needDay, other, dth); }
            St.Ration[s] = ration;

            float eaten = Math.Min(St.FoodKg[s] + other, need * ration);
            float fromStock = Math.Max(0f, eaten - other);
            St.FoodKg[s] = Math.Max(0f, St.FoodKg[s] - fromStock);
            float eatenShare = need > 0 ? eaten / need : 1f;
            St.EatenKgYear[s] += eaten;
            // good years: with grain to two months past the next harvest, households brew ale (10 % of the diet, at
            // ~5 kg of barley per kg it supplies: resources.md §5.1); what is left above five months' carry-over is fed to
            // pigs, feasted and given away (population.md §6.2 SurplusAllowed) — there are no markets yet to sell it
            float surplus = St.FoodKg[s] - needDay * (dth + 60);
            if (ration >= 1f && surplus > 0f)
            {
                float brew = Math.Min(surplus, 0.4f * need);
                St.FoodKg[s] -= brew;
                float excess = St.FoodKg[s] - needDay * (dth + 150);
                if (excess > 0f) St.FoodKg[s] -= 0.25f * excess;
            }

            // storage losses (resources.md §6): 0.6 %/month at 10 °C, more when warm, damp or hoarded
            float t = T30[wc];
            byte b = Sites.BiomeId[St.Cell[s]];
            float humid = b == (byte)Biome.TemperateRainforest || b == (byte)Biome.SubtropicalForest || b == (byte)Biome.Wetland || St.Rot[s] == Rotation.Annual ? 1.3f : 1f;
            float heat = 1f + 0.06f * Math.Max(0f, t - 10f);
            float age = 1f + Math.Max(0f, St.FoodKg[s] / Math.Max(1f, AnnualNeed(s)) - 1f);
            float salt = 1f + 0.6f * (1f - Met(s, Economy.Good.Salt));              // without salt, meat and fish spoil
            St.FoodKg[s] *= 1f - Math.Min(0.2f, 0.006f * heat * humid * age * salt);
            St.SeedKg[s] *= 1f - 0.006f * heat;

            var rng = new Rng(Seed, Stream.Demography, s, day);
            long absMonth = (year - 1) * 12L + month;
            Pop.MonthlyStep(s, eatenShare, t, St.LandRatio[s], month, absMonth, ref rng);
            float hh = Pop.Households[s];
            St.LandRatio[s] = St.Capacity_[s] > 0 ? hh / St.Capacity_[s] : 1f;
            St.Peak[s] = Math.Max(Pop.Pop[s], St.Peak[s] * 0.99712f);   // ~20-year half-life

            if (St.Tier[s] == Tier.Camp && day - St.FoundedDay[s] >= 60) { St.Tier[s] = Tier.Hamlet; St.Camp[s] = CampKind.None; Version++; }
            if (Pop.Pop[s] < 0.5f) { cur.AbDied++; Abandon(s, year); return; }
            EpidemicMonthly(s, month, year, day);
            BuildingMonthly(s, year);
            if (Pop.Nutrition[s] < 0.75f && Pop.Pop[s] >= 300f && year - St.FamineYear[s] > 10)
            {
                St.FamineYear[s] = (short)Math.Min(short.MaxValue, year);
                Log(year, $"Famine in {St.Name[s]}", s, 2);
                CultureEvent(s, MemoryKind.Famine, Pop.Nutrition[s] < 0.65f ? 0.9f : 0.6f, year);
            }
            CrisisMigration(s);
        }

        float RationFor(int s, float needDay, float otherMonth, int daysToHarvest)
        {
            if (needDay <= 0) return 1f;
            float food = St.FoodKg[s] + otherMonth * daysToHarvest / 30.4f;
            return Math.Min(1f, food / (needDay * daysToHarvest));
        }

        /// <summary>A mother within two days' walk sends food in a bad year if she has more than a year's need (founding.md §6.5).</summary>
        void KinAid(int s, float wanted)
        {
            int p = St.Parent[s];
            if (p < 0 || !St.Alive[p] || wanted <= 0) return;
            float dx = St.X[p] - St.X[s], dz = St.Z[p] - St.Z[s];
            if (dx * dx + dz * dz > AidRangeKm * AidRangeKm) return;
            float surplus = St.FoodKg[p] - AnnualNeed(p);
            if (surplus <= 0) return;
            float give = Math.Min(wanted, CE(p).KinAidShare * surplus);
            St.FoodKg[p] -= give; St.FoodKg[s] += give;
        }

        // ================================================================ the yearly review

        void YearlyReview(int s, int year, long day)
        {
            St.LastReviewDay[s] = day; St.ReviewDoy[s] = -1;
            if (St.Tier[s] == Tier.Camp) return;
            float hh = Pop.Households[s];
            int wc = St.WCell[s], c = St.Cell[s];

            // ---- territory: start at min(2 km, ½ the distance to the nearest neighbour), widen to ≤ 3 km under pressure
            Index.Nearest(St, St.X[s], St.Z[s], 12f, s, out float nd);
            float rmax = Math.Min(3f, Math.Max(1f, 0.5f * nd));
            if (St.Radius[s] <= 0f) St.Radius[s] = Math.Min(2f, rmax);
            else if (St.LandRatio[s] > 0.85f) St.Radius[s] = Math.Min(rmax, St.Radius[s] + 0.25f);
            St.Radius[s] = Math.Min(St.Radius[s], rmax);
            ClaimTerritory(s);
            MarketReview(s, year);
            UpdateCapacity(s);

            // ---- clearing new arable inside the territory for the farming households (founding.md §6.2)
            float farmers = Math.Max(0f, hh - St.NonFarmHh[s]);
            float target = Math.Min(farmers * Farming.ArablePerHousehold, St.UsableHa[s] * Farming.MaxArableShare);
            if (St.ArableHa[s] < target)
            {
                float add = Math.Min(target - St.ArableHa[s], farmers * Sites.ClearRate(c) * CE(s).ClearingMult);
                St.Soil[s] = (St.Soil[s] * St.ArableHa[s] + 1.15f * add) / Math.Max(0.01f, St.ArableHa[s] + add);
                St.ArableHa[s] += add;
            }
            St.ArableHa[s] = Math.Min(St.ArableHa[s], St.UsableHa[s] * 0.7f);

            // ---- soil drifts toward a target set by manure (resources.md §4.2)
            float nonArable = Math.Max(0f, St.UsableHa[s] - St.ArableHa[s]);
            float adequacy = Math.Max(0.3f, Math.Min(1.2f, nonArable / Math.Max(1f, hh) / 5f));
            float lu = 3.4f * Math.Max(1f, farmers) * adequacy / Math.Max(1f, St.ArableHa[s]);
            St.Soil[s] += 0.1f * (Farming.SoilTarget(St.Rot[s], lu) - St.Soil[s]);

            // ---- how many the land feeds in a normal year (K) and the seed for next season
            var rot = St.Rot[s];
            float share = Farming.SownShare(rot), seedRate = Farming.SeedKgPerHa(rot, St.WetPaddy[s]);
            float net = share * (Weather.Crops.NormalYield[wc] * 1000f * Farming.CropFactor(rot, St.WetPaddy[s]) * St.Soil[s] * Farming.DistanceFactor(St.Radius[s]) - seedRate);
            float k = (St.ArableHa[s] * Math.Max(0f, net) + OtherFoodMonth(s, year) * 12f) / Farming.KgPerPersonYear;
            St.FoodPressure[s] = k > 0 ? Pop.Pop[s] / k : 9f;
            float seedNeed = St.ArableHa[s] * share * seedRate;
            if (St.SeedKg[s] < seedNeed && St.FoodKg[s] > 0.5f * AnnualNeed(s))
            {
                float top = Math.Min(seedNeed - St.SeedKg[s], St.FoodKg[s] - 0.5f * AnnualNeed(s));
                St.SeedKg[s] += top; St.FoodKg[s] -= top;
            }

            // ---- decline and abandonment (settlements.md §4.5, founding.md §6.4)
            int age = year - St.FoundedYear[s];
            bool pioneer = St.Parent[s] >= 0 && age <= 10;
            var hz = new Rng(Seed, Stream.Hazard, s, year);
            float hazard = !pioneer || age > 3 ? 0f : St.Move[s] == MoveType.FrontierLeap ? 0.07f : St.Move[s] == MoveType.NextValley ? 0.03f : 0.015f;
            int why = hh < 2f ? 1 : Pop.Pop[s] < 0.3f * St.Peak[s] && St.FoodPressure[s] > 1.2f ? 2 : pioneer && St.LowFoodYears[s] >= 2 ? 3 : hz.Chance(hazard) ? 4 : 0;
            if (why != 0)
            {
                if (why == 1) cur.AbFew++; else if (why == 2) cur.AbDecline++; else if (why == 3) cur.AbHunger++; else cur.AbHazard++;
                Abandon(s, year);
                return;
            }

            // ---- tier (settlements.md §7): Village at ≥ 15 households with a shrine, held 3 years; back below 10 for 5
            if ((St.Inst[s] & Inst.Shrine) == 0 && hh >= 6f) St.Inst[s] |= Inst.Shrine;
            if (St.Tier[s] == Tier.Hamlet)
            {
                St.TierYears[s] = hh >= 15f && (St.Inst[s] & Inst.Shrine) != 0 ? (byte)(St.TierYears[s] + 1) : (byte)0;
                if (St.TierYears[s] >= 3) { St.Tier[s] = Tier.Village; St.TierYears[s] = 0; Version++; }
            }
            else if (St.Tier[s] == Tier.Village)
            {
                St.TierYears[s] = hh < 10f ? (byte)(St.TierYears[s] + 1) : (byte)0;
                if (St.TierYears[s] >= 5) { St.Tier[s] = Tier.Hamlet; St.TierYears[s] = 0; Version++; }
            }
            TownReview(s, year);
            CityReview(s, year);
            BuildingReview(s, year);

            FoundingCheck(s, year, day);
            if (St.Alive[s]) LifeCycleMigration(s);
            if (St.Alive[s]) CultureYear(s, year);
        }

        /// <summary>
        /// Claim free 2 km cells whose centre lies inside the territory, and measure the usable land inside the circle
        /// that is this settlement's or still free (a 48-point disc sample; settlements.md §3.2).
        /// </summary>
        void ClaimTerritory(int s)
        {
            float x = St.X[s], z = St.Z[s], r = St.Radius[s];
            float ck = Sites.CellKm;
            int i0 = (int)((x - r) / ck), i1 = (int)((x + r) / ck), j0 = (int)((z - r) / ck), j1 = (int)((z + r) / ck);
            for (int j = Math.Max(0, j0); j <= Math.Min(Sites.H - 1, j1); j++)
                for (int i = Math.Max(0, i0); i <= Math.Min(Sites.W - 1, i1); i++)
                {
                    float cx = (i + 0.5f) * ck - x, cz = (j + 0.5f) * ck - z;
                    if (cx * cx + cz * cz <= r * r) Claims.Claim(j * Sites.W + i, s);
                }
            const int N = 48;
            float usable = 0;
            for (int k = 0; k < N; k++)
            {
                float rr = r * (float)Math.Sqrt((k + 0.5f) / N), a = k * 2.39996323f;
                float px = x + rr * (float)Math.Cos(a), pz = z + rr * (float)Math.Sin(a);
                if (!Sites.InBounds(px, pz)) continue;
                int c = Sites.Cell(px, pz);
                if (Claims.IsOwnOrFree(c, s)) usable += Sites.Usable[c] / 255f;
            }
            St.UsableHa[s] = usable / N * (float)Math.PI * r * r * 100f;
        }

        /// <summary>Set a new place's territory radius from its nearest neighbour and claim its land.</summary>
        public void InitTerritory(int s)
        {
            Index.Nearest(St, St.X[s], St.Z[s], 12f, s, out float nd);
            St.Radius[s] = Math.Min(2f, Math.Max(1f, 0.5f * nd));
            ClaimTerritory(s);
            UpdateCapacity(s);
            Pop.Derive(s, St.LandRatio[s]);
        }

        void ReleaseClaims(int s)
        {
            float x = St.X[s], z = St.Z[s], r = 3.5f, ck = Sites.CellKm;
            for (int j = Math.Max(0, (int)((z - r) / ck)); j <= Math.Min(Sites.H - 1, (int)((z + r) / ck)); j++)
                for (int i = Math.Max(0, (int)((x - r) / ck)); i <= Math.Min(Sites.W - 1, (int)((x + r) / ck)); i++)
                    Claims.Release(j * Sites.W + i, s);
        }

        void Abandon(int s, int year)
        {
            if (!St.Alive[s]) return;
            St.Alive[s] = false; St.Flags[s] |= SFlags.Ruin; St.EndedYear[s] = year;
            Index.Remove(s, St.X[s], St.Z[s]);
            ReleaseClaims(s);
            // survivors go to the mother within two days, else the nearest place within 50 km
            int to = St.Parent[s];
            if (to >= 0 && St.Alive[to])
            {
                float dx = St.X[to] - St.X[s], dz = St.Z[to] - St.Z[s];
                if (dx * dx + dz * dz > AidRangeKm * AidRangeKm) to = -1;
            }
            else to = -1;
            if (to < 0) to = Index.Nearest(St, St.X[s], St.Z[s], 50f, s, out _);
            if (to >= 0 && Pop.Pop[s] > 0) { Pop.MergeInto(s, to); St.FoodKg[to] += St.FoodKg[s] + St.SeedKg[s]; }
            else Pop.Clear(s);
            St.FoodKg[s] = 0; St.SeedKg[s] = 0;
            cur.Abandoned++;
            if (St.Parent[s] >= 0 && year - St.FoundedYear[s] <= 10) cur.FailedFoundings++;
            Version++;
        }

        // ================================================================ founding daughter villages (founding.md §4–§6)

        void FoundingCheck(int s, int year, long day)
        {
            float hh = Pop.Households[s], L = St.LandRatio[s];
            var rng = new Rng(Seed, Stream.Founding, s, year);
            float pLand = 0f;
            if (L >= 0.7f && Pop.Landless[s] >= 3f) pLand = L >= 1f ? 0.5f : 0.35f * (L - 0.7f) / 0.3f;
            var ce = CE(s);
            pLand *= ce.FoundingEager;
            int bad = (St.HungerBits[s] & 1) + ((St.HungerBits[s] >> 1) & 1) + ((St.HungerBits[s] >> 2) & 1);
            float pHunger = bad >= 2 && hh >= 8f ? 0.25f : 0f;
            float pFission = 0.002f * (float)Math.Pow(hh / 20f, 1.5f) * ce.FoundingEager * ce.FissionMult;
            // a town does not split like a big village, and while it has work waiting its landless take that instead
            if (St.Tier[s] >= Tier.Town) { pFission = 0f; if (St.JobOpenings[s] >= 1f) pLand = 0f; }
            float roll = rng.Float();
            FoundingCause cause;
            if (roll < pLand) cause = FoundingCause.LandPressure;
            else if (roll < pLand + pHunger) cause = FoundingCause.Hunger;
            else if (roll < pLand + pHunger + pFission) cause = FoundingCause.Fission;
            else return;

            float party = cause == FoundingCause.Fission ? hh * rng.Range(0.25f, 0.5f) : hh * rng.Range(0.12f, 0.30f);
            party = Math.Max(3f, Math.Min(15f, (float)Math.Round(party)));
            if (hh - party < 3f) return;

            // destination: local 70 %, next valley 25 %, frontier leap 5 %
            float m = rng.Float();
            float leap = 0.05f * ce.LeapMult;
            var move = m < 0.70f ? MoveType.Local : m < 1f - leap ? MoveType.NextValley : MoveType.FrontierLeap;
            if (!PickSite(s, move, party, ref rng, out float tx, out float tz, out float dist))
            {
                if (move == MoveType.FrontierLeap || !rng.Chance(0.2f)) return;
                move = MoveType.FrontierLeap;
                if (!PickSite(s, move, party, ref rng, out tx, out tz, out dist)) return;
            }
            Found(s, tx, tz, party, cause, move, year, day);
        }

        bool PickSite(int s, MoveType move, float party, ref Rng rng, out float bx, out float bz, out float bdist)
        {
            bx = bz = bdist = 0f;
            int samples = move == MoveType.Local ? 16 : move == MoveType.NextValley ? 8 : 12;
            float tau = move == MoveType.Local ? 10f : move == MoveType.NextValley ? 40f : 100f;
            ushort land = Sites.Landmass[St.Cell[s]];
            float needHa = 3f * party * Farming.HaPerHousehold;
            Span<float> sc = stackalloc float[3]; Span<float> xs = stackalloc float[3]; Span<float> zs = stackalloc float[3]; Span<float> ds = stackalloc float[3];
            int found = 0;
            for (int k = 0; k < samples; k++)
            {
                float d = move == MoveType.Local ? Math.Min(15f, Math.Max(3.5f, 6f * (float)Math.Exp(0.5f * rng.Normal())))
                        : move == MoveType.NextValley ? rng.Range(15f, 60f) : rng.Range(60f, 300f);
                float a = rng.Float() * 6.2831853f;
                float x = St.X[s] + d * (float)Math.Cos(a), z = St.Z[s] + d * (float)Math.Sin(a);
                if (!Sites.InBounds(x, z)) continue;
                int c = Sites.Cell(x, z);
                if (Sites.Landmass[c] != land || !Claims.IsFree(c)) continue;
                float S = Sites.S(c);
                if (S < 0.25f) continue;
                x = Sites.CentreX(c); z = Sites.CentreZ(c);
                if (Index.Any(St, x, z, 3f)) continue;
                // room: free share of good land within ~4 km, and enough free usable land to grow into
                int good = 0, freeGood = 0; float freeHa = 0;
                int ci = c % Sites.W, cj = c / Sites.W;
                for (int dj = -2; dj <= 2; dj++)
                    for (int di = -2; di <= 2; di++)
                    {
                        if (Math.Abs(di) + Math.Abs(dj) > 3) continue;
                        int ii = ci + di, jj = cj + dj;
                        if (ii < 0 || jj < 0 || ii >= Sites.W || jj >= Sites.H) continue;
                        int cc = jj * Sites.W + ii;
                        bool free = Claims.IsFree(cc);
                        if (free) freeHa += Sites.UsableHa(cc);
                        if (Sites.S(cc) >= 0.35f) { good++; if (free) freeGood++; }
                    }
                if (good == 0 || freeHa < needHa) continue;
                float room = freeGood / (float)good;
                float clear = 1f - 0.45f * Sites.ForestShare(c);
                float risk = ((Sites.Flags[c] & SiteFlags.Floodplain) != 0 ? 0.9f : 1f) * (Index.Any(St, x, z, 40f) ? 1f : 0.8f);
                float score = S * room * room * room * clear * risk * (float)Math.Exp(-d / tau);
                // keep the best three
                int slot = found < 3 ? found++ : -1;
                if (slot < 0) { int worst = 0; for (int q = 1; q < 3; q++) if (sc[q] < sc[worst]) worst = q; if (score <= sc[worst]) continue; slot = worst; }
                sc[slot] = score; xs[slot] = x; zs[slot] = z; ds[slot] = d;
            }
            if (found == 0) return false;
            float tot = 0; for (int q = 0; q < found; q++) tot += sc[q] * sc[q];
            float pick = rng.Float() * tot;
            int chosen = found - 1;
            for (int q = 0; q < found; q++) { pick -= sc[q] * sc[q]; if (pick <= 0) { chosen = q; break; } }
            bx = xs[chosen]; bz = zs[chosen]; bdist = ds[chosen];
            return true;
        }

        void Found(int mother, float x, float z, float party, FoundingCause cause, MoveType move, int year, long day)
        {
            var rng = new Rng(Seed, Stream.Founding, mother, year * 7919L + 1);
            x += rng.Range(-0.7f, 0.7f); z += rng.Range(-0.7f, 0.7f);
            int d = Create(x, z, St.Culture[mother], mother, year, day, cause, move);
            St.Tier[d] = Tier.Camp; St.Camp[d] = CampKind.FoundingParty;
            float people = Pop.ExtractParty(mother, d, party);
            // what they take: ~6 months of food and seed for ~2 ha a household; the mother keeps half a year for herself
            float foodWant = 550f * people / 4.7f * (cause == FoundingCause.Hunger ? 0.5f : 1f);
            float spare = Math.Max(0f, St.FoodKg[mother] - 0.5f * AnnualNeed(mother));
            float food = Math.Min(foodWant, spare);
            St.FoodKg[mother] -= food; St.FoodKg[d] = food;
            var rot = St.Rot[d];
            float firstHa = party * (Sites.ForestShare(St.Cell[d]) > 0.5f ? 0.6f : 2f);
            St.ArableHa[d] = firstHa / Math.Max(0.5f, Farming.SownShare(rot));
            float seedWant = firstHa * Farming.SeedKgPerHa(rot, St.WetPaddy[d]);
            float seed = Math.Min(seedWant, Math.Max(0f, St.FoodKg[mother] - 0.25f * AnnualNeed(mother)) + 0.3f * St.SeedKg[mother]);
            float fromFood = Math.Min(seed, Math.Max(0f, St.FoodKg[mother] - 0.25f * AnnualNeed(mother)));
            St.FoodKg[mother] -= fromFood; St.SeedKg[mother] -= seed - fromFood; St.SeedKg[d] = seed;
            St.Soil[d] = 1.15f;
            Pop.AddMortality(d, 1.3f, 36);
            St.Peak[d] = Pop.Pop[d];
            InitTerritory(d);
            UpdateCapacity(mother);
            cur.Foundings++;
            if (move == MoveType.FrontierLeap) { cur.Leaps++; CultureEvent(d, MemoryKind.Pioneering, 0.5f, year); }
        }

        // ================================================================ statistics

        void CloseYear(int year, long day)
        {
            YearMarkets();
            YearHubs();
            TradeYear(year);
            CulturesYear(year);
            PolitiesYear(year);
            for (int s = 0; s < St.Count; s++)
                if (St.Alive[s] && St.Clan[s] == ClanKind.None)   // straw, dung and peat stand in for firewood; homespun flax for wool
                    Pop.Fuel[s] = 0.6f * Math.Max(0.6f, Met(s, Economy.Good.Timber)) + 0.4f * Math.Max(0.5f, Met(s, Economy.Good.Cloth));
            YearPestilence(year);
            var y = cur;
            y.Year = year;
            int alive = 0, villages = 0, hamlets = 0, ruins = 0; double people = 0, births = 0, deaths = 0, hunger = 0, nSum = 0, lSum = 0;
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s]) { if (year - St.EndedYear[s] <= 150 && St.Clan[s] == ClanKind.None) ruins++; continue; }
                if (St.Clan[s] != ClanKind.None)
                {
                    y.Clans++; y.NomadPeople += Pop.Pop[s]; people += Pop.Pop[s];
                    births += Pop.BirthsYear[s]; deaths += Pop.DeathsYear[s];
                    Pop.BirthsYear[s] = Pop.DeathsYear[s] = Pop.HungerDeathsYear[s] = 0;
                    continue;
                }
                alive++;
                if (St.Tier[s] == Tier.Village) villages++; else if (St.Tier[s] == Tier.Hamlet) hamlets++;
                if (HasMarket(s)) y.Markets++;
                if (St.Tier[s] == Tier.City) y.Cities++;
                if (St.Tier[s] >= Tier.Town) { y.Towns++; y.UrbanPeople += Pop.Pop[s]; y.LargestTown = Math.Max(y.LargestTown, Pop.Pop[s]); }
                float p = Pop.Pop[s];
                people += p; births += Pop.BirthsYear[s]; deaths += Pop.DeathsYear[s]; hunger += Pop.HungerDeathsYear[s];
                nSum += Pop.Nutrition[s] * p; lSum += St.LandRatio[s] * p;
                Pop.BirthsYear[s] = Pop.DeathsYear[s] = Pop.HungerDeathsYear[s] = 0;
            }
            y.Settlements = alive; y.Villages = villages; y.Hamlets = hamlets; y.Ruins = ruins;
            y.People = (float)people; y.Births = (float)births; y.Deaths = (float)deaths; y.HungerDeaths = (float)hunger;
            y.MeanNutrition = people > 0 ? (float)(nSum / people) : 0f; y.MeanL = people > 0 ? (float)(lSum / people) : 0f;
            y.GrainPrice = grainW > 0f ? grainIdx / grainW : 1f; grainIdx = grainW = 0f;
            {
                var fams = new HashSet<int>(); var langs = new HashSet<int>(); var fts = new HashSet<int>();
                foreach (var cu in CultureList) if (!cu.Hidden && !cu.Dead) { y.Cultures++; fams.Add(cu.FamilyId); langs.Add(cu.LanguageId); fts.Add(cu.FaithId); if (cu.BirthYear == year && cu.Origin != Cultures.CultureOrigin.Year1 && cu.Origin != Cultures.CultureOrigin.Year1Root) y.NewCultures++; }
                y.Families = fams.Count; y.Languages = langs.Count; y.Faiths = fts.Count;
            }
            foreach (var p in Polities)
            {
                if (!p.Alive) continue;
                y.Realms++; y.RealmPeople += p.People;
                if (p.Liege >= 0) continue;
                y.TopRealms++;
                switch (p.Kind)
                {
                    case GovKind.WarKing: case GovKind.Feudal: if (p.Tier >= 3) y.Kingdoms++; break;
                    case GovKind.Commune: case GovKind.Oligarchy: y.Republics++; break;
                    case GovKind.TempleCity: y.TempleCities++; break;
                    case GovKind.ClanConfederacy: y.Confederacies++; break;
                    case GovKind.HorseLords: y.HorseLordRealms++; break;
                    case GovKind.CityLeague: y.Leagues++; break;
                }
            }
            History.Add(y);
            YearClans(year, day, (float)people);
            AliveCount = alive; TotalPeople = (float)people;
            cur = default;
        }

        /// <summary>Totals right now (cheap enough for the HUD a few times a second).</summary>
        public void Totals(out int alive, out float people)
        {
            alive = 0; double p = 0;
            for (int s = 0; s < St.Count; s++) if (St.Alive[s]) { alive++; p += Pop.Pop[s]; }
            people = (float)p;
            AliveCount = alive; TotalPeople = people;
        }

        public int FoundingsThisYear => cur.Foundings;
    }
}
