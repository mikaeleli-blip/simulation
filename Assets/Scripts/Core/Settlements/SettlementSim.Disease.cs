using System;
using System.Collections.Generic;
using Simulation.Cultures;

namespace Simulation.Settlements
{
    /// <summary>A line in the world's history.</summary>
    public struct ChronicleEntry { public int Year; public string Text; public float X, Z; public byte Kind; }

    /// <summary>
    /// Epidemics and the pestilence (review.md §5 step 8; population.md §8) and the chronicle of notable events.
    /// Outbreaks start by chance (more with hunger, season and crowding), kill a few percent over some months and
    /// hop to neighbours along the roads people walk, one day's walk a month. The pestilence is a rare world event
    /// once long-distance trade exists: a first wave that kills 30–50 %, then waves every 9–15 years for
    /// 150–300 years.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public readonly List<ChronicleEntry> Chronicle = new List<ChronicleEntry>();
        public bool PestilenceEnabled = true;
        public int PlagueWaveNo { get; private set; }
        int plagueNextYear, plagueEraEnd, eraWave;

        public void Log(int year, string text, int s, byte kind = 0)
        {
            Chronicle.Add(new ChronicleEntry { Year = year, Text = text, X = s >= 0 ? St.X[s] : 0, Z = s >= 0 ? St.Z[s] : 0, Kind = kind });
            if (Chronicle.Count > 600) Chronicle.RemoveRange(0, 100);
        }

        static readonly string[] DiseaseName = { "", "the flux", "a fever", "the pox", "the pestilence" };
        public static string DiseaseWord(Disease d) => DiseaseName[(int)d];

        /// <summary>Monthly, after the demography step: run an active outbreak, maybe start one, spread to neighbours.</summary>
        void EpidemicMonthly(int s, int month, int year, long day)
        {
            var rng = new Rng(Seed, Stream.Hazard, s, day * 3 + 1);
            float pop = Pop.Pop[s];
            int wc = St.WCell[s];
            float t = T30[wc];
            // pox susceptibles refill from births (~4 %/yr of people born)
            if (pop > 0) St.PoxS[s] = Math.Min(1f, St.PoxS[s] + Pop.Infants(s) / 12f / pop);

            if (St.Dis[s] != Disease.None)
            {
                var d = St.Dis[s];
                bool cold = d == Disease.Pestilence && t < 2f;      // winter halts the plague
                if (!cold)
                {
                    float died = Pop.DiseaseDeaths(s, St.DisDeathShare[s], d == Disease.Flux ? 0 : d == Disease.Fever ? 1 : d == Disease.Pox ? 2 : 3);
                    cur.EpidemicDeaths += died;
                    if (d == Disease.Pestilence) cur.PlagueDeaths += died;
                    Spread(s, d, year, ref rng);
                    if (--St.DisMonths[s] == 0)
                    {
                        if (d == Disease.Fever) St.FeverYear[s] = (short)year;
                        St.DisEndYear[s] = (short)year;
                        if (d == Disease.Pox) St.PoxS[s] *= 0.2f;
                        St.Dis[s] = Disease.None;
                    }
                }
                return;
            }

            // a new outbreak (population.md §8): base × (pop/500)^0.3 × hunger × season × crowding;
            // for two years after one, the survivors are mostly spared
            if (pop < 20f || year - St.DisEndYear[s] < 2) return;
            float size = (float)Math.Pow(pop / 500f, 0.3f);
            float n = Pop.Nutrition[s];
            bool famine = n < 0.85f;
            bool town = St.Tier[s] >= Tier.Town;
            float flux = 0.004f * size * (famine ? 3f : 1f) * (t > 18f ? 1.5f : 1f);
            float fever = year - St.FeverYear[s] < 5 ? 0f : 0.002f * size * (famine ? 4f : 1f) * (t < 5f ? 1.5f : 1f) * (town ? 1.5f : 1f);
            float pox = pop > 20000f && St.PoxS[s] > 0.25f ? 0.02f : 0f;
            float r = rng.Float();
            if (r < flux) Start(s, Disease.Flux, year, ref rng);
            else if (r < flux + fever) Start(s, Disease.Fever, year, ref rng);
            else if (r < flux + fever + pox) Start(s, Disease.Pox, year, ref rng);
        }

        void Start(int s, Disease d, int year, ref Rng rng, float plagueShare = 0f)
        {
            float sev = Math.Max(0.3f, Math.Min(2.5f, (float)Math.Exp(0.4f * rng.Normal())));
            int months; float total;
            switch (d)
            {
                case Disease.Flux: months = 2 + rng.Int(3); total = 0.02f * sev; break;
                case Disease.Fever: months = 3 + rng.Int(4); total = 0.035f * sev; break;
                case Disease.Pox: months = 4 + rng.Int(5); total = 0.04f * sev * Math.Min(1.5f, St.PoxS[s] / 0.3f); break;
                default: months = 6 + rng.Int(4); total = plagueShare * Math.Max(0.7f, Math.Min(1.3f, sev)); break;
            }
            // above ~2,000 people the common diseases are endemic childhood illnesses (in the urban penalty, population.md
            // §5.4), so a town's outbreaks kill a smaller share: ×(2,000/pop)^0.3, 0.69 at 7,000, 0.5 at 20,000
            if (d != Disease.Pestilence && Pop.Pop[s] > 2000f) total *= (float)Math.Pow(2000f / Pop.Pop[s], 0.3);
            St.Dis[s] = d; St.DisMonths[s] = (byte)months;
            St.DisDeathShare[s] = 1f - (float)Math.Pow(1f - Math.Min(0.8f, total), 1f / months);
            if (d == Disease.Pestilence) St.PlagueWave[s] = (short)PlagueWaveNo;
            cur.Outbreaks++;
            if (total >= 0.05f || d == Disease.Pestilence) CultureEvent(s, MemoryKind.Epidemic, Math.Min(1f, 0.3f + 4f * total), year);
            if (St.Tier[s] >= Tier.Town && d != Disease.Pestilence && total >= 0.02f) Log(year, $"{Cap(DiseaseWord(d))} breaks out in {St.Name[s]}", s, 2);
        }

        static string Cap(string t) => t.Length > 0 ? char.ToUpperInvariant(t[0]) + t.Substring(1) : t;

        /// <summary>
        /// One hop a month to places within a day's walk (p = 1 − exp(−β·√(Pi·Pj)/100·e^(−days/2))), to its market,
        /// and for the pestilence from a port to other ports within ~600 km by sea.
        /// </summary>
        void Spread(int s, Disease d, int year, ref Rng rng)
        {
            // calibrated so an outbreak seeds well under one more in a dense countryside (except the pestilence)
            float beta = d switch { Disease.Flux => 0.006f, Disease.Fever => 0.01f, Disease.Pox => 0.03f, _ => 0.5f };
            Index.Within(St, St.X[s], St.Z[s], 25f, near);
            float pi = Pop.Pop[s];
            foreach (int j in near)
            {
                if (j == s) continue;
                float days = Dist(s, j) / WalkKmPerDay;
                float flow = (float)Math.Sqrt(pi * Pop.Pop[j]) / 100f * (float)Math.Exp(-days / 2f);
                if (St.MarketOf[j] == s || St.MarketOf[s] == j) flow *= 2f;
                if (rng.Chance(1f - (float)Math.Exp(-beta * flow))) Infect(j, d, year, ref rng);
            }
            if (d == Disease.Pestilence && (Sites.Flags[St.Cell[s]] & (SiteFlags.SeaNear | SiteFlags.Navigable)) != 0 && St.Tier[s] >= Tier.Town)
                foreach (int j in Towns())
                    if (j != s && (Sites.Flags[St.Cell[j]] & (SiteFlags.SeaNear | SiteFlags.Navigable)) != 0 && Dist(s, j) < 1200f && rng.Chance(0.25f))
                        Infect(j, d, year, ref rng);
        }

        void Infect(int j, Disease d, int year, ref Rng rng)
        {
            if (!St.Alive[j] || St.Dis[j] != Disease.None || St.Clan[j] != ClanKind.None) return;
            if (d == Disease.Fever && year - St.FeverYear[j] < 5) return;
            if (d != Disease.Pestilence && year - St.DisEndYear[j] < 2) return;
            if (d == Disease.Pox && St.PoxS[j] < 0.25f) return;
            if (d == Disease.Pestilence)
            {
                if (St.PlagueWave[j] == PlagueWaveNo) return;
                Start(j, d, year, ref rng, PlagueShare(eraWave, ref rng));
                return;
            }
            Start(j, d, year, ref rng);
        }

        IEnumerable<int> Towns() { for (int s = 0; s < St.Count; s++) if (St.Alive[s] && St.Tier[s] >= Tier.Town) yield return s; }

        static float PlagueShare(int wave, ref Rng rng) => wave switch
        {
            1 => rng.Range(0.30f, 0.50f), 2 => 0.15f, 3 => 0.12f, 4 => 0.10f, _ => rng.Range(0.05f, 0.08f)
        };

        /// <summary>
        /// Yearly: the pestilence (owner: on once long-distance trade exists; ~1 per 400 years; then waves every
        /// 9–15 years for 150–300 years). Long-distance trade = a city, or a town with a harbour or a fair.
        /// </summary>
        void YearPestilence(int year)
        {
            if (!PestilenceEnabled) return;
            var rng = new Rng(Seed, Stream.Hazard, -7, year);
            bool era = PlagueWaveNo > 0 && year <= plagueEraEnd;
            if (!era)
            {
                bool longTrade = false;
                foreach (int s in Towns()) if (St.Tier[s] == Tier.City || (St.Inst[s] & (Inst.Harbour | Inst.Fair)) != 0) { longTrade = true; break; }
                if (!longTrade || !rng.Chance(1f / 400f)) return;
                PlagueWaveNo = PlagueWaveNo + 1;   // a new pestilence starts a new era (wave numbering continues)
                eraWave = 1;
                plagueEraEnd = year + 150 + rng.Int(151);
                plagueNextYear = year + 9 + rng.Int(7);
                StartPlagueWave(year, firstOfEra: true, ref rng);
                return;
            }
            if (year >= plagueNextYear)
            {
                PlagueWaveNo++; eraWave++;
                plagueNextYear = year + 9 + rng.Int(7);
                StartPlagueWave(year, firstOfEra: false, ref rng);
            }
        }

        /// <summary>Start a plague wave in a port town (or the biggest town). Public so a debug key or test can force one.</summary>
        public void StartPlagueWave(int year, bool firstOfEra, ref Rng rng)
        {
            int origin = -1; float best = 0f;
            foreach (int s in Towns())
            {
                float w = Pop.Pop[s] * ((Sites.Flags[St.Cell[s]] & SiteFlags.SeaNear) != 0 ? 3f : 1f) * rng.Range(0.5f, 1.5f);
                if (w > best) { best = w; origin = s; }
            }
            if (origin < 0) return;
            if (firstOfEra && (PlagueWaveNo == 0 || year > plagueEraEnd)) { PlagueWaveNo++; eraWave = 1; plagueEraEnd = year + 150 + rng.Int(151); plagueNextYear = year + 9 + rng.Int(7); }
            St.Dis[origin] = Disease.None;
            Start(origin, Disease.Pestilence, year, ref rng, PlagueShare(eraWave, ref rng));
            cur.PlagueWaves++;
            Log(year, firstOfEra ? $"The pestilence comes ashore at {St.Name[origin]}. It will spread along every road."
                                 : $"The pestilence returns, breaking out in {St.Name[origin]}", origin, 3);
        }
    }
}
