using System;
using System.Collections.Generic;
using Simulation.Cultures;

namespace Simulation.Settlements
{
    /// <summary>
    /// Nomad clans (review.md §5 step 7; founding.md §8; resources.md §4.3–4.4; population.md §10), first cut:
    /// herders, horse lords, camel tribes and hunter bands as mobile records with a herd in sheep-units (SU) and a
    /// herd condition. Each month a clan moves to the best grass in its range, its herd grows or dies with the real
    /// pasture and snow, it eats milk and meat, trades animals for grain with villages within a day's ride, and
    /// raids them when hungry. Once a year it may split, settle down as a village, or (rarely) a new clan appears.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public readonly List<int> Clans = new List<int>();
        byte[] rangeKind;          // per weather cell: the clan kind its land suits (0 none)
        float[] pastoral;          // per weather cell: 0..1 how good for herding (low where farming is better)
        int[] rangeCells;          // land cells with a range kind, for spawning
        const float RideKm = 50f;  // one day's ride
        const float KgGEPerSU = 9f, GrainKgPerSU = 37f;

        static float Graze(byte b) => (Biome)b switch
        {
            Biome.Grassland => 1.0f, Biome.Steppe => 0.85f, Biome.Alpine => 0.8f, Biome.Wetland => 0.8f, Biome.Savanna => 0.7f,
            Biome.Mediterranean => 0.6f, Biome.Beach => 0.4f, Biome.TemperateForest => 0.35f, Biome.TemperateRainforest => 0.3f,
            Biome.SubtropicalForest => 0.3f, Biome.Tundra => 0.3f, Biome.BorealForest => 0.2f, Biome.Desert => 0.08f, _ => 0f
        };

        static float Smooth(float a, float b, float x) { float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

        /// <summary>Pastoral ranges (founding.md §8.1) on the 16 km weather grid.</summary>
        void InitRanges()
        {
            var wm = Weather;
            int n = wm.GW * wm.GH;
            rangeKind = new byte[n]; pastoral = new float[n];
            // farming advantage: mean S over the 2 km cells of each weather cell
            var sSum = new float[n]; var sCnt = new int[n];
            for (int c = 0; c < Sites.W * Sites.H; c++)
            {
                if (Sites.Landmass[c] == 0) continue;
                int k = Sites.WeatherCellOf(c);
                sSum[k] += Sites.S(c); sCnt[k]++;
            }
            var cells = new List<int>();
            foreach (int k in wm.Land)
            {
                byte b = wm.BiomeId[k];
                float tMean = wm.TSea[k] - 0.0065f * wm.Elev[k];
                float farm = sCnt[k] > 0 ? sSum[k] / sCnt[k] : 0f;
                float forage = Smooth(150f, 600f, wm.PAnn[k]);
                ClanKind kind = ClanKind.None;
                var bio = (Biome)b;
                if (bio == Biome.BorealForest || bio == Biome.Tundra) kind = ClanKind.Hunters;   // tundra: hunters until reindeer
                else if (bio == Biome.Desert || wm.Aridity[k] < 0.12f) { kind = ClanKind.CamelTribe; forage = Math.Max(forage, 0.25f); }
                else if ((bio == Biome.Grassland || bio == Biome.Steppe) && tMean < 2.5f) kind = ClanKind.HorseLords;
                else if ((bio == Biome.Savanna || bio == Biome.Steppe || bio == Biome.Grassland) && wm.Aridity[k] < 0.45f) kind = ClanKind.Herders;
                if (kind == ClanKind.None) continue;
                float g = kind == ClanKind.Hunters ? 0.6f : kind == ClanKind.CamelTribe ? 0.5f : Graze(b);
                float p = g * forage * (1f - Math.Min(1f, farm * 1.3f));
                if (p < 0.08f) continue;
                rangeKind[k] = (byte)kind; pastoral[k] = p;
                cells.Add(k);
            }
            rangeCells = cells.ToArray();
        }

        bool IsClan(int s) => St.Clan[s] != ClanKind.None;

        static float BaseRange(ClanKind k) => k == ClanKind.CamelTribe ? 70f : k == ClanKind.Hunters ? 30f : k == ClanKind.HorseLords ? 35f : 28f;

        /// <summary>A range big enough for the clan: ~50 SU a head at ~15 SU per km² (founding.md §8.2).</summary>
        void SizeRange(int s)
        {
            if (St.Clan[s] == ClanKind.Hunters) { St.RangeKm[s] = Math.Max(30f, Math.Min(60f, (float)Math.Sqrt(Pop.Pop[s] / (0.06f * Math.PI)))); return; }
            float need = (float)Math.Sqrt(Pop.Pop[s] * 50f / (15f * Math.PI));
            St.RangeKm[s] = Math.Max(BaseRange(St.Clan[s]), Math.Min(90f, need));
        }

        int NewClan(float x, float z, ClanKind kind, float people, int peopleId, int year, long day, FoundingCause cause, int parent)
        {
            int s = St.Add(x, z);
            Pop.EnsureCapacity(St.Count);
            Pop.Clear(s);
            int c = Sites.Cell(x, z);
            St.Cell[s] = c; St.WCell[s] = Sites.WeatherCellOf(c);
            St.Culture[s] = (ushort)peopleId; St.Parent[s] = parent; St.FoundedYear[s] = year; St.FoundedDay[s] = day; St.LastReviewDay[s] = day;
            St.Cause[s] = cause; St.Move[s] = MoveType.None;
            St.Tier[s] = Tier.Camp; St.Clan[s] = kind;
            St.Camp[s] = kind == ClanKind.Hunters ? CampKind.HunterBand : CampKind.NomadClan;
            St.HomeX[s] = x; St.HomeZ[s] = z;
            St.RangeKm[s] = BaseRange(kind);
            var rng = new Rng(Seed, Stream.Names, s, 0);
            Pop.InitStable(s, people / 4.6f);
            Pop.FertMult[s] = kind == ClanKind.Hunters ? 0.75f : 0.85f;
            // far from farmers a clan needs ~50–60 SU a head to live on milk and meat alone (resources.md §4.4)
            St.HerdSU[s] = kind == ClanKind.Hunters ? 0f : Pop.Pop[s] * 55f * rng.Range(0.85f, 1.15f);
            St.HerdCond[s] = 0.7f;
            St.FoodKg[s] = Pop.NeedKgDay[s] * 45f;
            St.Peak[s] = Pop.Pop[s];
            SizeRange(s);
            Clans.Add(s);
            ClanCreated(s, year);
            Version++;
            return s;
        }

        /// <summary>Year 1: ~12 clans in their ranges, ≥ 150 km from any village and ≥ 300 km apart (founding.md §8.5).</summary>
        public void SeedClans(long day)
        {
            if (rangeKind == null) InitRanges();
            var rng = new Rng(Seed, Stream.Start, 1, 0);
            int year = YearOf(day);
            (ClanKind kind, int count)[] plan = { (ClanKind.HorseLords, 5), (ClanKind.Herders, 3), (ClanKind.CamelTribe, 2), (ClanKind.Hunters, 2) };
            foreach (var (kind, count) in plan)
            {
                int placed = 0;
                for (int tries = 0; placed < count && tries < 4000; tries++)
                {
                    if (TrySpawn(kind, 150f, 300f, year, day, FoundingCause.Year1, ref rng)) placed++;
                }
            }
        }

        bool TrySpawn(ClanKind kind, float villageGapKm, float clanGapKm, int year, long day, FoundingCause cause, ref Rng rng)
        {
            if (rangeCells.Length == 0) return false;
            int k = rangeCells[rng.Int(rangeCells.Length)];
            if (kind != ClanKind.None && rangeKind[k] != (byte)kind) return false;
            if (pastoral[k] < 0.12f || !rng.Chance(Math.Min(1f, pastoral[k] * 1.5f))) return false;
            var wm = Weather;
            float x = (k % wm.GW + rng.Range(0.2f, 0.8f)) * wm.CellW, z = (k / wm.GW + rng.Range(0.2f, 0.8f)) * wm.CellH;
            if (!Sites.InBounds(x, z) || Sites.Landmass[Sites.Cell(x, z)] == 0) return false;
            if (Index.Any(St, x, z, villageGapKm)) return false;
            foreach (int c in Clans) { float dx = St.X[c] - x, dz = St.Z[c] - z; if (dx * dx + dz * dz < clanGapKm * clanGapKm) return false; }
            var ck = (ClanKind)rangeKind[k];
            float people = ck == ClanKind.Hunters ? Math.Max(30f, Math.Min(150f, 80f * (float)Math.Exp(0.4f * rng.Normal())))
                         : Math.Max(100f, Math.Min(cause == FoundingCause.Year1 ? 2000f : 800f, (cause == FoundingCause.Year1 ? 500f : 300f) * (float)Math.Exp(0.5f * rng.Normal())));
            int culture = CulturesReady ? NewClanCulture(x, z, ck, year) : 0;
            int ns = NewClan(x, z, ck, people, culture, year, day, cause, -1);
            if (CulturesReady && cause != FoundingCause.Year1 && Pop.Pop[ns] >= 150f) Log(year, $"A new clan appears on the open land: the {St.Name[ns]}, {CultureList[culture].Name} by tongue", ns, 3);
            if (cause != FoundingCause.Year1) cur.NewClans++;
            return true;
        }

        // ------------------------------------------------------------------ monthly

        float ForageValue(int k, float sinceGrowth)
        {
            var wm = Weather;
            float g = Graze(wm.BiomeId[k]);
            float snow = wm.Snow[k];
            // horses paw through snow and the sheep graze behind them (resources.md §4.3)
            float access = Math.Max(0.2f, Math.Min(1f, 1f - (snow - 60f) / 250f));
            // growing season: fresh growth; otherwise standing dry grass (most of a summer's growth)
            float growth = wm.Pasture[k];
            float v = growth >= 0.1f ? Math.Min(1.5f, growth * g / 0.4f) : 0.85f * g / 0.7f;
            return Math.Min(1.5f, v) * access;
        }

        void ClanMonthly(int s, int month, int year, int doy, long day)
        {
            var wm = Weather;
            var kind = St.Clan[s];
            int here = St.WCell[s];
            float days = WorldClock.DaysInMonth[month];
            var rng = new Rng(Seed, Stream.Founding, s, day);

            // ---- move to the best grass within the range (founding.md §8.3)
            float r = St.RangeKm[s];
            int ci = (int)(St.HomeX[s] / wm.CellW), cj = (int)(St.HomeZ[s] / wm.CellH);
            int rc = Math.Max(1, (int)Math.Ceiling(r / wm.CellW));
            int best = here; float bv = ForageValue(here, 0f) * (rangeKind[here] != 0 ? 1f : 0.7f);
            float cur0 = bv;
            for (int dj = -rc; dj <= rc; dj++)
                for (int di = -rc; di <= rc; di++)
                {
                    int i = ci + di, j = cj + dj;
                    if (i < 0 || j < 0 || i >= wm.GW || j >= wm.GH) continue;
                    int k = j * wm.GW + i;
                    if (!wm.IsLand[k] || (di * di + dj * dj) * wm.CellW * wm.CellW > r * r * 1.2f) continue;
                    float v = ForageValue(k, 0f) * (rangeKind[k] != 0 ? 1f : 0.7f);
                    if (kind == ClanKind.Hunters) v = 0.5f + 0.5f * pastoral[k] + 0.1f * rng.Float();
                    if (v > bv) { bv = v; best = k; }
                }
            if (best != here && bv > cur0 * 1.2f)
            {
                float nx = (best % wm.GW + rng.Range(0.25f, 0.75f)) * wm.CellW, nz = (best / wm.GW + rng.Range(0.25f, 0.75f)) * wm.CellH;
                if (Sites.InBounds(nx, nz) && Sites.Landmass[Sites.Cell(nx, nz)] != 0)
                {
                    St.X[s] = nx; St.Z[s] = nz; St.Cell[s] = Sites.Cell(nx, nz); St.WCell[s] = best; here = best;
                }
            }

            // ---- herd: condition from forage, spring births, deaths when thin or under deep snow (resources.md §4.3)
            float pop = Math.Max(1f, Pop.Pop[s]);
            float su = St.HerdSU[s];
            if (kind != ClanKind.Hunters)
            {
                float rangeKm2 = (float)Math.PI * r * r;
                // whole-range stocking ~15 SU/km² on good steppe (0.3–0.6 people/km² × 30 SU, founding.md §8.2)
                int home = Sites.WeatherCellOf(Sites.Cell(St.HomeX[s], St.HomeZ[s]));
                float cap = rangeKm2 * 15f * Math.Max(0.6f, Math.Min(1.2f, pastoral[home] * 2.5f));
                float forage = ForageValue(here, 0f);
                if (kind == ClanKind.CamelTribe) forage = Math.Max(forage, 0.9f);    // camels browse and go without water
                float intake = forage * Math.Min(1f, cap / Math.Max(1f, su));
                // condition follows forage with a lag of a few months: a dry season thins the herd, a dzud or a
                // drought year (forage well under need for months) starves it
                float cond = St.HerdCond[s] + 0.25f * (Math.Min(1f, intake * 0.85f) - St.HerdCond[s]);
                cond = St.HerdCond[s] = Math.Max(0f, Math.Min(1f, cond));
                // ~24 %/yr born in spring, ~3.6 %/yr old age, starvation when thin (a dzud or a drought)
                float births = month >= 2 && month <= 5 ? 0.06f * Math.Min(1f, cond / 0.4f) * Math.Max(0f, 1f - su / (1.2f * cap)) : 0f;
                float deaths = 0.003f + (cond < 0.3f ? 0.10f * (1f - cond / 0.3f) : 0f);
                su *= 1f + births - deaths;
            }

            // ---- food: milk and meat, grain bought with animals, slaughter in need (resources.md §4.4)
            float needMonth = Pop.NeedKgDay[s] * days;
            float fromHerd, grainWanted;
            if (kind == ClanKind.Hunters)
            {
                float capPeople = (float)Math.PI * r * r * 0.06f;
                fromHerd = needMonth * 0.95f * Math.Min(1f, capPeople / pop);    // game, fish, gathered food
                grainWanted = needMonth * 0.10f;
            }
            else
            {
                // milk and meat: ~55 SU a head in good condition feeds a person; 30 SU gives about half (the rest is
                // bought grain, resources.md §4.4); 5 % hunted or gathered
                float perHead = su / pop;
                fromHerd = needMonth * (Math.Min(0.95f, perHead / 55f * (0.6f + 0.4f * St.HerdCond[s])) + 0.05f);
                su -= fromHerd * 0.22f / KgGEPerSU;                  // the meat part is slaughtered
                grainWanted = needMonth - fromHerd;
            }
            float bought = BuyGrainNearby(s, grainWanted, doy, kind == ClanKind.Hunters ? float.MaxValue : su - 10f * pop);
            if (kind != ClanKind.Hunters) su -= bought / GrainKgPerSU;
            float eaten = fromHerd + bought;
            float shortfall = needMonth - eaten;
            if (shortfall > 0f)
            {
                float fromStore = Math.Min(St.FoodKg[s], shortfall);
                St.FoodKg[s] -= fromStore; eaten += fromStore; shortfall -= fromStore;
            }
            if (shortfall > 0f && kind != ClanKind.Hunters && su > 12f * pop && Pop.Nutrition[s] < 0.85f)
            {
                float extra = Math.Min(0.5f * shortfall / KgGEPerSU, su - 12f * pop);
                su -= extra; eaten += extra * KgGEPerSU;
            }
            St.HerdSU[s] = Math.Max(0f, su);
            float eatenShare = needMonth > 0f ? eaten / needMonth : 1f;
            St.Ration[s] = Math.Min(1f, eatenShare);

            // ---- raid when hungry (founding.md §8.4)
            if (kind != ClanKind.Hunters && year - St.LastRaidYear[s] >= 1)
            {
                float hunger = Math.Max(0f, Math.Min(1f, (35f - St.HerdSU[s] / pop) / 20f)) + (Pop.Nutrition[s] < 0.9f ? 0.5f : 0f);
                float chance = (0.004f + 0.12f * hunger * (kind == ClanKind.HorseLords ? 1.5f : 1f)) * CE(s).RaidMult;
                if (rng.Chance(chance)) Raid(s, year, ref rng);
            }

            // ---- people
            float hh = Math.Max(1f, Pop.Households[s]);
            float capHh = kind == ClanKind.Hunters ? (float)Math.PI * r * r * 0.06f / 4.6f : St.HerdSU[s] / 230f;   // ~50 SU a head
            St.Capacity_[s] = Math.Max(0.5f, capHh);
            St.LandRatio[s] = hh / St.Capacity_[s];
            var drng = new Rng(Seed, Stream.Demography, s, day);
            long absMonth = (year - 1) * 12L + month;
            Pop.MonthlyStep(s, eatenShare, T30[here], St.LandRatio[s], month, absMonth, ref drng);
            St.Peak[s] = Math.Max(Pop.Pop[s], St.Peak[s] * 0.99712f);
            if (Pop.Pop[s] < 0.5f) { EndClan(s, year); return; }
            // a starving clan breaks up: families leave for the nearest village or kin within ~4 days
            if (Pop.Nutrition[s] < 0.7f)
            {
                int to = Index.Nearest(St, St.X[s], St.Z[s], 200f, s, out _);
                if (to < 0)
                    foreach (int c in Clans)
                    {
                        if (c == s || Pop.Nutrition[c] < 0.9f) continue;
                        float dx = St.X[c] - St.X[s], dz = St.Z[c] - St.Z[s];
                        if (dx * dx + dz * dz < 400f * 400f) { to = c; break; }
                    }
                if (to >= 0) { float fled = Pop.MoveShare(s, to, 0.04f); OnArrival(to, s, fled); cur.Refugees += fled; }
            }
            if (month == 9) { ClanYearly(s, year, day); if (St.Alive[s]) CultureYear(s, year); }
        }

        /// <summary>Grain from villages within a day's ride, paid in animals (8 sheep ≈ 300 kg). Returns kg bought.</summary>
        float BuyGrainNearby(int s, float want, int doy, float suToSpare)
        {
            if (want <= 1f || suToSpare <= 0f) return 0f;
            want = Math.Min(want, suToSpare * GrainKgPerSU);
            Index.Within(St, St.X[s], St.Z[s], RideKm, near);
            float offered = 0f;
            foreach (int j in near) offered += SurplusAllowed(j, doy) * SellShare * Friction;
            float bought = Math.Min(want, offered);
            if (bought <= 0f) return 0f;
            float k = bought / offered;
            foreach (int j in near)
            {
                float t = SurplusAllowed(j, doy) * SellShare * Friction * k;
                St.FoodKg[j] -= t; St.SoldKgYear[j] += t;
            }
            cur.NomadTradeKg += bought;
            return bought;
        }

        void Raid(int s, int year, ref Rng rng)
        {
            Index.Within(St, St.X[s], St.Z[s], RideKm, near);
            int target = -1; float bestFood = 0f;
            bool ownTribute = St.Polity[s] >= 0 && rng.Chance(0.75f);   // a confederacy's tributaries pay instead (polities.md §8)
            foreach (int j in near)
                if (St.FoodKg[j] > bestFood && St.Tier[j] != Tier.Camp && !(ownTribute && St.Tributary[j] && St.Polity[j] == St.Polity[s])) { bestFood = St.FoodKg[j]; target = j; }
            if (target < 0) return;
            float riders = Pop.MenOfFightingAge(s) * (St.Clan[s] == ClanKind.HorseLords ? 1.2f : 1f);
            float defenders = Pop.MenOfFightingAge(target) * (St.Tier[target] >= Tier.Town ? 1.5f : 1f);
            float odds = riders / Math.Max(1f, riders + defenders);
            St.LastRaidYear[s] = year;
            St.LastRaidYear[target] = year; St.LastRaidedBy[target] = s;
            cur.Raids++;
            if (rng.Chance(odds))
            {
                float take = Math.Min(St.FoodKg[target] * 0.35f, riders * 80f);
                St.FoodKg[target] -= take; St.FoodKg[s] += take;
                float dead = Pop.KillShare(target, 0.02f + 0.04f * odds);
                if (Pop.Pop[target] >= 150f) Log(year, $"Riders of the {St.Name[s]} clan raid {St.Name[target]}, carrying off grain; {dead:0} dead", target, 5);
                Pop.KillShare(s, 0.005f);
                CultureEvent(target, MemoryKind.Raided, Math.Min(1f, 0.5f + 0.1f * dead / Math.Max(1f, Pop.Pop[target]) * 20f), year);
                CultureEvent(s, MemoryKind.RaidWon, 0.5f, year);
                St.RaidScore[s] += 1f;
            }
            else
            {
                Pop.KillShare(s, 0.02f);
                Pop.KillShare(target, 0.005f);
            }
        }

        // ------------------------------------------------------------------ yearly: split, settle, dissolve

        void ClanYearly(int s, int year, long day)
        {
            var kind = St.Clan[s];
            float pop = Pop.Pop[s];
            var rng = new Rng(Seed, Stream.Hazard, s, year);
            St.RaidScore[s] *= 0.9f;
            float perHead = kind == ClanKind.Hunters ? 30f : St.HerdSU[s] / Math.Max(1f, pop);
            St.PoorYears[s] = perHead < 25f || Pop.Nutrition[s] < 0.8f ? (byte)Math.Min(255, St.PoorYears[s] + 1) : (byte)0;
            SizeRange(s);

            if (pop < 50f)
            {
                int to = Index.Nearest(St, St.X[s], St.Z[s], 80f, s, out _);
                if (to >= 0) Pop.MergeInto(s, to);
                EndClan(s, year);
                return;
            }
            // settling down (founding.md §8.5)
            Index.Within(St, St.X[s], St.Z[s], RideKm, near);
            float pSettle = (St.PoorYears[s] >= 2 ? 0.15f : 0f) + (near.Count >= 8 ? 0.10f : near.Count > 0 ? 0.005f : 0f);
            if (rng.Chance(pSettle) && Settle(s, year, day, ref rng)) return;
            // a poor range: shift the home toward better pasture of the same kind (founding.md §8.3)
            if (St.PoorYears[s] >= 2) ShiftRange(s, ref rng);
            // fission of big clans
            if (pop > 2000f) SplitClan(s, year, day, ref rng);
        }

        bool Settle(int s, int year, long day, ref Rng rng)
        {
            // a good free site near the home range
            int bestC = -1; float bs = 0f;
            for (int t = 0; t < 40; t++)
            {
                float d = rng.Range(0f, 45f), a = rng.Float() * 6.2831853f;
                float x = St.HomeX[s] + d * (float)Math.Cos(a), z = St.HomeZ[s] + d * (float)Math.Sin(a);
                if (!Sites.InBounds(x, z)) continue;
                int c = Sites.Cell(x, z);
                float S = Sites.S(c);
                if (S < 0.3f || !Claims.IsFree(c) || Index.Any(St, Sites.CentreX(c), Sites.CentreZ(c), 3f)) continue;
                if (S > bs) { bs = S; bestC = c; }
            }
            if (bestC < 0) return false;
            float nx = Sites.CentreX(bestC), nz = Sites.CentreZ(bestC);
            Clans.Remove(s);
            St.X[s] = nx; St.Z[s] = nz; St.Cell[s] = bestC; int wc = St.WCell[s] = Sites.WeatherCellOf(bestC);
            float food = St.HerdSU[s] * 0.6f * KgGEPerSU;               // most of the herd is eaten or sold; the rest joins the village
            St.Clan[s] = ClanKind.None; St.Camp[s] = CampKind.None; St.HerdSU[s] = 0f;
            St.Cause[s] = FoundingCause.NomadsSettled; St.FoundedYear[s] = year; St.FoundedDay[s] = day; St.LastReviewDay[s] = day;
            float hh = Pop.Households[s];
            St.Tier[s] = hh >= 15f ? Tier.Village : Tier.Hamlet; St.Inst[s] = Inst.Shrine;
            var regime = Weather.Crops.Regime[wc];
            St.Rot[s] = Farming.RotationFor(regime, (Biome)Sites.BiomeId[bestC]);
            St.HarvestSeenYear[s] = Weather.Crops.LastHarvestYear[wc];
            St.ExpectHarvestDoy[s] = (short)(Weather.Crops.Harvests[wc] > 0 ? Weather.Crops.LastHarvestDay[wc] : Farming.DefaultHarvestDoy(regime));
            St.ArableHa[s] = hh * 2f / Math.Max(0.5f, Farming.SownShare(St.Rot[s]));
            St.SeedKg[s] = St.ArableHa[s] * Farming.SownShare(St.Rot[s]) * Farming.SeedKgPerHa(St.Rot[s], St.WetPaddy[s]);
            St.FoodKg[s] += food;
            St.Soil[s] = 1.15f;
            Pop.FertMult[s] = 1f;
            Pop.Sanitation[s] = (Sites.Flags[bestC] & SiteFlags.Fresh) != 0 ? 0.15f : 0f;
            Claims.Claim(bestC, s);
            Index.Add(s, nx, nz);
            InitAccess(s);
            InitTerritory(s);
            cur.ClansSettled++;
            ClanSettled(s, year);
            Version++;
            Log(year, $"The {St.Name[s]} clan gives up the wandering life and settles down to farm", s, 5);
            return true;
        }

        void ShiftRange(int s, ref Rng rng)
        {
            var wm = Weather;
            int home = Sites.WeatherCellOf(Sites.Cell(St.HomeX[s], St.HomeZ[s]));
            float bestP = pastoral[home]; float bx = St.HomeX[s], bz = St.HomeZ[s];
            for (int t = 0; t < 24; t++)
            {
                float d = rng.Range(40f, 160f), a = rng.Float() * 6.2831853f;
                float x = St.HomeX[s] + d * (float)Math.Cos(a), z = St.HomeZ[s] + d * (float)Math.Sin(a);
                if (!Sites.InBounds(x, z) || Sites.Landmass[Sites.Cell(x, z)] != Sites.Landmass[St.Cell[s]]) continue;
                int k = Sites.WeatherCellOf(Sites.Cell(x, z));
                if (rangeKind[k] != (byte)St.Clan[s] || pastoral[k] <= bestP * 1.15f) continue;
                bestP = pastoral[k]; bx = x; bz = z;
            }
            St.HomeX[s] = bx; St.HomeZ[s] = bz;
        }

        void SplitClan(int s, int year, long day, ref Rng rng)
        {
            var wm = Weather;
            for (int t = 0; t < 30; t++)
            {
                float d = rng.Range(80f, 200f), a = rng.Float() * 6.2831853f;
                float x = St.HomeX[s] + d * (float)Math.Cos(a), z = St.HomeZ[s] + d * (float)Math.Sin(a);
                if (!Sites.InBounds(x, z) || Sites.Landmass[Sites.Cell(x, z)] == 0) continue;
                int k = Sites.WeatherCellOf(Sites.Cell(x, z));
                if (rangeKind[k] == 0 || Index.Any(St, x, z, 60f)) continue;
                bool clash = false;
                foreach (int c in Clans) { float dx = St.X[c] - x, dz = St.Z[c] - z; if (c != s && dx * dx + dz * dz < 120f * 120f) { clash = true; break; } }
                if (clash) continue;
                int n = NewClan(x, z, St.Clan[s], 10f, St.Culture[s], year, day, FoundingCause.ClanSplit, s);
                Pop.Clear(n);
                Pop.MoveShare(s, n, 0.5f);
                Pop.FertMult[n] = Pop.FertMult[s];
                St.HerdSU[n] = St.HerdSU[s] * 0.5f; St.HerdSU[s] *= 0.5f; St.HerdCond[n] = St.HerdCond[s];
                St.FoodKg[n] = St.FoodKg[s] * 0.5f; St.FoodKg[s] *= 0.5f;
                St.Peak[n] = Pop.Pop[n];
                cur.NewClans++;
                return;
            }
        }

        void EndClan(int s, int year)
        {
            Clans.Remove(s);
            St.Alive[s] = false; St.EndedYear[s] = year; St.Flags[s] |= SFlags.Ruin;
            Pop.Clear(s);
            Version++;
        }

        /// <summary>New clans now and then (founding.md §8.5): ~6–12 a century while nomads are under 5 % of the world.</summary>
        void YearClans(int year, long day, float worldPeople)
        {
            float nomads = 0f;
            foreach (int c in Clans) nomads += Pop.Pop[c];
            if (nomads > 0.05f * worldPeople) return;
            var rng = new Rng(Seed, Stream.Start, 2, year);
            if (!rng.Chance(0.09f)) return;
            for (int t = 0; t < 400; t++)
                if (TrySpawn(ClanKind.None, 80f, 300f, year, day, FoundingCause.ClanEmerged, ref rng)) return;
        }
    }
}
