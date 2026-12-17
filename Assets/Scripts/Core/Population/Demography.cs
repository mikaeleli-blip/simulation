using System;

namespace Simulation.Population
{
    /// <summary>The 18 age bands of population.md §1: 0, 1–4, 5–9 … 75–79, 80+.</summary>
    public static class Bands
    {
        public const int Count = 18;
        public static readonly byte[] Lower = { 0, 1, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80 };
        public static readonly byte[] Width = { 1, 4, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 0 };
        public const int FirstFertile = 4, LastFertile = 10;   // 15–19 … 45–49
    }

    /// <summary>
    /// Every settlement's people as age/sex cohorts plus married women and a 9-month pregnancy queue
    /// (population.md §1–§7). Struct-of-arrays over settlement slots; one monthly step per settlement.
    /// Mortality is Coale-Demeny West level 6 adjusted for season, hunger, town size and extra hazards;
    /// marriage follows land (the European marriage pattern), which is the brake on growth.
    /// </summary>
    public sealed class Demography
    {
        public const int B = Bands.Count, PipeSlots = 9;
        public int Capacity { get; private set; }

        public float[] F, M, MF;          // [s*B + b] women, men, married women
        public float[] Pipe;              // [s*9 + slot] conceptions in progress (live-birth equivalents)
        public float[] Nutrition;         // smoothed eaten/need (N)
        public float[] Pop, Households, NeedKgDay, WorkersPeak, Landless;
        public float[] ExtraMort; public byte[] ExtraMortMonths;
        public float[] Sanitation;        // settlements.md §5.4: −0.3 … 1, scales the urban penalty
        public float[] FertMult;          // population.md §10: nomads 0.85, hunter bands 0.75
        public float[] Fuel;              // 0..1 firewood and clothing against the cold (from trade); 1 = enough
        public float[] BirthsYear, DeathsYear, HungerDeathsYear;

        // ---- tables (population.md §3–§7)
        static readonly float[] BaseF = { 276.5f, 45.1f, 9.4f, 7.3f, 9.6f, 12.0f, 13.5f, 15.3f, 16.9f, 18.2f, 19.8f, 25.9f, 33.4f, 49.6f, 67.7f, 100.0f, 146.1f, 247.6f };
        static readonly float[] BaseM = { 331.6f, 45.1f, 8.8f, 6.3f, 8.6f, 12.3f, 13.8f, 16.0f, 18.8f, 22.9f, 26.9f, 34.4f, 42.7f, 58.9f, 79.8f, 111.6f, 163.1f, 265.3f };
        static readonly float[] HazF = new float[B], HazM = new float[B];         // per person-year, maternal part removed
        static readonly float[] KCold = new float[B], KHeat = new float[B], RefMean = new float[B];
        static readonly float[] WHunger = { 1.2f, 1.5f, 1.0f, 0.7f, 0.6f, 0.6f, 0.6f, 0.6f, 0.6f, 0.6f, 0.7f, 0.8f, 0.9f, 1.0f, 1.2f, 1.3f, 1.4f, 1.4f };
        static readonly float[] WUrban = new float[B];
        static readonly float[] MarHazard = { 0, 0, 0, 0, 0.05f, 0.17f, 0.24f, 0.18f, 0.12f, 0.07f, 0.04f, 0.02f, 0.01f, 0.005f, 0.002f, 0, 0, 0 };
        static readonly float[] Elasticity = { 0, 0, 0, 0, 2.2f, 1.6f, 1.0f, 0.7f, 0.6f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f };
        static readonly float[] MarFert = { 0, 0, 0, 0, 0.30f, 0.36f, 0.33f, 0.28f, 0.22f, 0.11f, 0.02f, 0, 0, 0, 0, 0, 0, 0 };
        static readonly float[] NonMarFert = { 0, 0, 0, 0, 0.010f, 0.012f, 0.010f, 0.006f, 0.004f, 0.002f, 0, 0, 0, 0, 0, 0, 0, 0 };
        static readonly float[] MarriageSeason = { 1.1f, 1.1f, 0.4f, 1.0f, 1.1f, 1.0f, 0.7f, 0.6f, 1.0f, 1.6f, 1.6f, 0.8f };
        static readonly float[] ConceptionSeason = { 0.98f, 0.98f, 1.02f, 1.10f, 1.12f, 1.10f, 1.05f, 0.88f, 0.90f, 0.92f, 0.95f, 1.00f };
        static readonly float[] KcalF = { 150, 1000, 1500, 2000, 2250, 2200, 2200, 2200, 2200, 2200, 2200, 2200, 2200, 1800, 1800, 1700, 1700, 1700 };
        static readonly float[] KcalM = { 150, 1100, 1600, 2300, 2900, 3000, 3000, 2950, 2950, 2950, 2950, 2950, 2950, 2250, 2250, 1950, 1950, 1950 };
        static readonly float[] PeakF = { 0, 0, 0.1f, 0.4f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.7f, 0.5f, 0.5f, 0.3f, 0.3f, 0.05f, 0.05f };
        static readonly float[] PeakM = { 0, 0, 0.1f, 0.5f, 0.9f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.75f, 0.75f, 0.4f, 0.4f, 0.1f, 0.1f };
        // stable age structure for new villages (per household), built once
        static readonly float[] TplF = new float[B], TplM = new float[B], TplMF = new float[B];
        static float tplPipePerSlot;
        const float MaternalDeathsPerBirth = 0.010f;

        static Demography()
        {
            float[] refMarried = { 0, 0, 0, 0, 0.15f, 0.55f, 0.78f, 0.85f, 0.85f, 0.82f, 0.78f, 0.65f, 0.55f, 0.45f, 0.35f, 0.25f, 0.15f, 0.1f };
            for (int b = 0; b < B; b++)
            {
                HazM[b] = BaseM[b] / 1000f;
                HazF[b] = (BaseF[b] - 1000f * MaternalDeathsPerBirth * MarFert[b] * refMarried[b]) / 1000f;
                KCold[b] = b == 0 ? 0.25f : b == 1 ? 0.15f : b <= 10 ? 0.05f : b <= 13 ? 0.15f : 0.35f;
                KHeat[b] = b == 0 ? 0.5f : b == 1 ? 0.4f : 0.05f;
                WUrban[b] = b <= 1 ? 1.3f : b == 2 ? 1.0f : 0.8f;
                // reference temperate climate: Jan −1 °C, Jul 19 °C
                float sum = 0;
                for (int m = 0; m < 12; m++) sum += SeasonRaw(b, 9f + 10f * WorldClock.SeasonalFactor(m * 30.4f + 15f));
                RefMean[b] = sum / 12f;
            }
            // stable population at ~0.6 %/yr growth with level-6 survival
            const float r = 0.006f;
            float lf = 1f, lm = 1f, tot = 0;
            for (int b = 0; b < B; b++)
            {
                float wdt = Bands.Width[b] == 0 ? 8f : Bands.Width[b];
                float mid = Bands.Lower[b] + wdt * 0.5f;
                float disc = (float)Math.Exp(-r * mid);
                float sf = (float)Math.Exp(-HazF[b] * wdt * 0.5f), sm = (float)Math.Exp(-HazM[b] * wdt * 0.5f);
                TplF[b] = 0.488f * lf * sf * wdt * disc;
                TplM[b] = 0.512f * lm * sm * wdt * disc;
                TplMF[b] = TplF[b] * refMarried[b];
                lf *= (float)Math.Exp(-HazF[b] * wdt); lm *= (float)Math.Exp(-HazM[b] * wdt);
                tot += TplF[b] + TplM[b];
            }
            // scale to one household
            float hh = HouseholdsOf(TplF, TplM, TplMF, 0);
            for (int b = 0; b < B; b++) { TplF[b] /= hh; TplM[b] /= hh; TplMF[b] /= hh; }
            float conc = 0;
            for (int b = 0; b < B; b++) conc += TplMF[b] * MarFert[b] + (TplF[b] - TplMF[b]) * NonMarFert[b];
            tplPipePerSlot = conc / 12f;
        }

        static float SeasonRaw(int b, float t, float fuel = 1f) => 1f + KCold[b] * Math.Max(0f, 4f - t) / 10f * (1f - 0.5f * fuel) + KHeat[b] * Math.Max(0f, t - 16f) / 10f;

        static float HouseholdsOf(float[] f, float[] m, float[] mf, int o)
        {
            float married = 0, widows = 0, men25 = 0;
            for (int b = 0; b < B; b++)
            {
                married += mf[o + b];
                if (b >= 11) widows += f[o + b] - mf[o + b];
                if (b >= 6) men25 += m[o + b];
            }
            return married + 0.3f * widows + 0.2f * Math.Max(0f, men25 - 0.95f * married);
        }

        public Demography(int capacity = 4096) { Allocate(capacity); }

        void Allocate(int cap)
        {
            Array.Resize(ref F, cap * B); Array.Resize(ref M, cap * B); Array.Resize(ref MF, cap * B);
            Array.Resize(ref Pipe, cap * PipeSlots);
            Array.Resize(ref Nutrition, cap); Array.Resize(ref Pop, cap); Array.Resize(ref Households, cap);
            Array.Resize(ref NeedKgDay, cap); Array.Resize(ref WorkersPeak, cap); Array.Resize(ref Landless, cap);
            Array.Resize(ref ExtraMort, cap); Array.Resize(ref ExtraMortMonths, cap); Array.Resize(ref Sanitation, cap); Array.Resize(ref FertMult, cap); Array.Resize(ref Fuel, cap);
            Array.Resize(ref BirthsYear, cap); Array.Resize(ref DeathsYear, cap); Array.Resize(ref HungerDeathsYear, cap);
            Capacity = cap;
        }

        public void EnsureCapacity(int n) { if (n > Capacity) Allocate(Math.Max(n, Capacity * 2)); }

        /// <summary>Empty slot s (a new settlement before people arrive, or a ruin).</summary>
        public void Clear(int s)
        {
            Array.Clear(F, s * B, B); Array.Clear(M, s * B, B); Array.Clear(MF, s * B, B); Array.Clear(Pipe, s * PipeSlots, PipeSlots);
            Nutrition[s] = 1f; Pop[s] = 0; Households[s] = 0; NeedKgDay[s] = 0; WorkersPeak[s] = 0; Landless[s] = 0;
            ExtraMort[s] = 1f; ExtraMortMonths[s] = 0; Sanitation[s] = 0f; FertMult[s] = 1f; Fuel[s] = 1f; BirthsYear[s] = DeathsYear[s] = HungerDeathsYear[s] = 0;
        }

        /// <summary>Fill slot s with a stable age structure of the given number of households.</summary>
        public void InitStable(int s, float households)
        {
            Clear(s);
            int o = s * B;
            for (int b = 0; b < B; b++) { F[o + b] = TplF[b] * households; M[o + b] = TplM[b] * households; MF[o + b] = TplMF[b] * households; }
            for (int k = 0; k < PipeSlots; k++) Pipe[s * PipeSlots + k] = tplPipePerSlot * households;
            Derive(s);
        }

        /// <summary>Raise mortality by mult for a number of months (pioneers ×1.3 for 36 months, sieges…).</summary>
        public void AddMortality(int s, float mult, int months) { ExtraMort[s] = mult; ExtraMortMonths[s] = (byte)Math.Min(255, months); }

        public static float Clim(float L) => 0.35f + 1.15f / (1f + (float)Math.Exp((L - 0.95f) / 0.12f));
        const float ClimFrontier = 1.47f;

        static float HungerH(float n) => n >= 0.95f ? 1f : 1f + 8f * ((0.95f - n) / 0.45f) * ((0.95f - n) / 0.45f);

        /// <summary>
        /// One month for settlement s (population.md §2). eatenShare = food eaten ÷ need over the month just past;
        /// tMonth = mean temperature of the month at the settlement; L = land ratio; month 0–11; absMonth counts months
        /// since the start of time (drives the pregnancy queue).
        /// </summary>
        public void MonthlyStep(int s, float eatenShare, float tMonth, float L, int month, long absMonth, ref Rng rng)
        {
            int o = s * B, po = s * PipeSlots;
            float n = Nutrition[s] = 0.5f * Nutrition[s] + 0.5f * Math.Min(1.2f, Math.Max(0f, eatenShare));
            float pop = Pop[s];
            float hunger = HungerH(n);
            float urban = pop >= 2000f ? (Math.Min(1.75f, 1f + 0.15f * (float)Math.Log(pop / 2000f, 2)) - 1f) * (1f - 0.3f * Sanitation[s]) : 0f;
            float extra = ExtraMortMonths[s] > 0 ? ExtraMort[s] : 1f;
            if (ExtraMortMonths[s] > 0) ExtraMortMonths[s]--;

            // ---- deaths
            Span<float> pF = stackalloc float[B], pM = stackalloc float[B], dF = stackalloc float[B], dM = stackalloc float[B];
            float expected = 0, expectedHunger = 0;
            for (int b = 0; b < B; b++)
            {
                float season = SeasonRaw(b, tMonth, Fuel[s]) / RefMean[b];
                float hm = 1f + WHunger[b] * (hunger - 1f);
                float um = 1f + WUrban[b] * urban;
                float common = season * um * extra;
                float hf = HazF[b] * common * hm, hmn = HazM[b] * common * hm;
                pF[b] = Math.Min(0.9f, hf / 12f * (1f - hf / 24f));
                pM[b] = Math.Min(0.9f, hmn / 12f * (1f - hmn / 24f));
                dF[b] = F[o + b] * pF[b]; dM[b] = M[o + b] * pM[b];
                expected += dF[b] + dM[b];
                if (hm > 1f) expectedHunger += (dF[b] + dM[b]) * (1f - 1f / hm);
            }
            float scale = 1f;
            if (pop < 3000f && expected > 0f) scale = rng.Poisson(expected) / expected;
            float died = 0;
            for (int b = 0; b < B; b++)
            {
                float df = dF[b] * scale, dm = dM[b] * scale;
                float shareF = F[o + b] > 0 ? Math.Min(1f, df / F[o + b]) : 0f;
                F[o + b] = Math.Max(0f, F[o + b] - df);
                MF[o + b] = Math.Max(0f, MF[o + b] * (1f - shareF));
                M[o + b] = Math.Max(0f, M[o + b] - dm);
                died += df + dm;
            }
            // widowhood: husbands are about one band older
            for (int b = Bands.FirstFertile; b < B; b++) MF[o + b] *= 1f - pM[Math.Min(B - 1, b + 1)] * scale;

            // ---- births (conceived 9 months ago)
            int slot = (int)(absMonth % PipeSlots);
            float due = Pipe[po + slot] * (1f - 0.3f * Math.Max(0f, 0.8f - n));
            float births = pop < 3000f ? rng.Poisson(due) : due;
            F[o] += births * 0.488f; M[o] += births * 0.512f;
            // maternal deaths, from the fertile bands by their share of births
            if (births > 0)
            {
                float wsum = 0;
                for (int b = Bands.FirstFertile; b <= Bands.LastFertile; b++) wsum += MF[o + b] * MarFert[b];
                if (wsum > 0)
                {
                    float md = births * MaternalDeathsPerBirth;
                    for (int b = Bands.FirstFertile; b <= Bands.LastFertile; b++)
                    {
                        float d = Math.Min(MF[o + b], md * MF[o + b] * MarFert[b] / wsum);
                        F[o + b] -= d; MF[o + b] -= d; died += d;
                    }
                }
            }

            // ---- new conceptions
            float conc = 0;
            for (int b = Bands.FirstFertile; b <= Bands.LastFertile; b++) conc += MF[o + b] * MarFert[b] + (F[o + b] - MF[o + b]) * NonMarFert[b];
            float fert = n >= 0.95f ? 1f : Math.Max(0.3f, 1f - 1.6f * (0.95f - n));
            Pipe[po + slot] = conc / 12f * fert * FertMult[s] * ConceptionSeason[month] * (pop >= 2000f ? 0.92f : 1f);

            // ---- marriage: land sets the pace
            float clim = Clim(L) * (n >= 0.95f ? 1f : Math.Max(0.2f, 1f - 2.5f * (0.95f - n))) * MarriageSeason[month];
            float umMen = 0, umWomen = 0;
            for (int b = 5; b <= 10; b++) umMen += M[o + b];
            for (int b = 4; b <= 9; b++) { umMen -= MF[o + b]; umWomen += F[o + b] - MF[o + b]; }
            float men = umWomen > 0.01f ? Math.Min(1f, 1.2f * Math.Max(0f, umMen) / umWomen) : 1f;
            for (int b = Bands.FirstFertile; b < B; b++)
            {
                if (MarHazard[b] <= 0) continue;
                float rate = MarHazard[b] * (float)Math.Pow(clim * men, Elasticity[b]) / 12f;
                MF[o + b] += (F[o + b] - MF[o + b]) * Math.Min(1f, rate);
            }

            // ---- ageing
            for (int b = B - 2; b >= 0; b--)
            {
                float k = 1f / (12f * Bands.Width[b]);
                float of = F[o + b] * k, om = M[o + b] * k, omf = MF[o + b] * k;
                F[o + b] -= of; F[o + b + 1] += of;
                M[o + b] -= om; M[o + b + 1] += om;
                MF[o + b] -= omf; MF[o + b + 1] += omf;
            }
            for (int b = 0; b < B; b++)
            {
                if (F[o + b] < 0.05f) { F[o + b] = 0; MF[o + b] = 0; }
                if (M[o + b] < 0.05f) M[o + b] = 0;
                if (MF[o + b] > F[o + b]) MF[o + b] = F[o + b];
            }

            BirthsYear[s] += births; DeathsYear[s] += died; HungerDeathsYear[s] += expectedHunger * scale;
            Derive(s, L);
        }

        /// <summary>Recompute the cached totals of slot s (population.md §5–§7).</summary>
        public void Derive(int s, float L = 0.5f)
        {
            int o = s * B;
            float pop = 0, kcal = 0, work = 0, landless = 0;
            float clim = Clim(L) / ClimFrontier;
            float labour = 1f - 0.8f * Math.Max(0f, 0.95f - Nutrition[s]);
            for (int b = 0; b < B; b++)
            {
                float f = F[o + b], m = M[o + b];
                pop += f + m;
                kcal += f * KcalF[b] + m * KcalM[b];
                work += f * PeakF[b] + m * PeakM[b];
                // "landless households": women 15–34 who would have married on open land but wait for a holding
                if (b >= 4 && b <= 7 && clim < 1f) landless += (f - MF[o + b]) * (1f - (float)Math.Pow(clim, Elasticity[b]));
            }
            float preg = 0;
            for (int k = 0; k < PipeSlots; k++) preg += Pipe[s * PipeSlots + k];
            kcal += 285f * preg + 450f * (F[o] + M[o]);
            Pop[s] = pop;
            Households[s] = HouseholdsOf(F, M, MF, o);
            NeedKgDay[s] = kcal / 3300f;
            WorkersPeak[s] = work * labour;
            Landless[s] = landless;
        }

        /// <summary>
        /// Move a founding party of about `households` households from src to dst (population.md §5):
        /// young couples first (wife 20–29, husband 25–34), ~1.6 children under 10 each, ~0.3 single young men per
        /// couple; missing couples are formed from unmarried 20–29-year-olds. Returns people moved.
        /// </summary>
        public float ExtractParty(int src, int dst, float households)
        {
            int so = src * B, d = dst * B;
            float couples = households;
            float moved = 0;
            // wives: married women 20–29, then 30–34 and 15–19
            float need = couples;
            foreach (int b in new[] { 5, 6, 7, 4, 8 })
            {
                if (need <= 0) break;
                float take = Math.Min(need, MF[so + b] * 0.6f);
                MF[so + b] -= take; F[so + b] -= take; MF[d + b] += take; F[d + b] += take; need -= take; moved += take;
            }
            // marry on the spot: unmarried women 15–29
            foreach (int b in new[] { 5, 4, 6 })
            {
                if (need <= 0) break;
                float take = Math.Min(need, (F[so + b] - MF[so + b]) * 0.6f);
                F[so + b] -= take; MF[d + b] += take; F[d + b] += take; need -= take; moved += take;
            }
            float wives = couples - Math.Max(0f, need);
            // husbands: men 25–34, then 20–24 and 35–39
            float men = wives * 1.3f;   // + ~0.3 single young men per couple
            foreach (int b in new[] { 6, 7, 5, 8, 4 })
            {
                if (men <= 0) break;
                float take = Math.Min(men, M[so + b] * 0.55f);
                M[so + b] -= take; M[d + b] += take; men -= take; moved += take;
            }
            // children under 10
            float kids = wives * 1.6f, pool = 0;
            for (int b = 0; b <= 2; b++) pool += F[so + b] + M[so + b];
            if (pool > 0)
            {
                float share = Math.Min(0.6f, kids / pool);
                for (int b = 0; b <= 2; b++)
                {
                    float tf = F[so + b] * share, tm = M[so + b] * share;
                    F[so + b] -= tf; M[so + b] -= tm; F[d + b] += tf; M[d + b] += tm; moved += tf + tm;
                }
            }
            // pregnancies follow the wives
            float mfSrc = 0;
            for (int b = 0; b < B; b++) mfSrc += MF[so + b];
            float pShare = mfSrc + wives > 0 ? wives / (mfSrc + wives) : 0f;
            for (int k = 0; k < PipeSlots; k++)
            {
                float t = Pipe[src * PipeSlots + k] * pShare;
                Pipe[src * PipeSlots + k] -= t; Pipe[dst * PipeSlots + k] += t;
            }
            Nutrition[dst] = Nutrition[src];
            Derive(src); Derive(dst);
            return moved;
        }

        static readonly float[] MigBase = { 0, 0, 0, 0.005f, 0.03f, 0.03f, 0.015f, 0.005f, 0.005f, 0.005f, 0, 0, 0, 0, 0, 0, 0, 0 };

        /// <summary>Young people of slot s ready to leave this year at push 1 (population.md §9 base rates).</summary>
        public float MigrantsAtPushOne(int s)
        {
            int o = s * B; float n = 0;
            for (int b = 3; b <= 9; b++) n += (F[o + b] + M[o + b]) * MigBase[b];
            return n;
        }

        /// <summary>
        /// Life-cycle migrants: `people` young adults (10–44, mostly 15–24) from src to dst. Unmarried go first;
        /// womenShare of them are women (0.55 to towns, 0.5 to villages). Returns people moved.
        /// </summary>
        public float MoveMigrants(int src, int dst, float people, float womenShare)
        {
            int so = src * B, d = dst * B;
            float wF = 0, wM = 0;
            for (int b = 3; b <= 9; b++) { wF += (F[so + b] - MF[so + b]) * MigBase[b]; wM += M[so + b] * MigBase[b]; }
            float moved = 0;
            if (wF > 0)
            {
                float k = Math.Min(0.5f, people * womenShare / wF);
                for (int b = 3; b <= 9; b++) { float t = (F[so + b] - MF[so + b]) * MigBase[b] * k; F[so + b] -= t; F[d + b] += t; moved += t; }
            }
            if (wM > 0)
            {
                float k = Math.Min(0.5f, people * (1f - womenShare) / wM);
                for (int b = 3; b <= 9; b++) { float t = M[so + b] * MigBase[b] * k; M[so + b] -= t; M[d + b] += t; moved += t; }
            }
            Derive(src); Derive(dst);
            return moved;
        }

        /// <summary>A share of everyone (a family profile: refugees) moves from src to dst. Returns people moved.</summary>
        public float MoveShare(int src, int dst, float share)
        {
            share = Math.Max(0f, Math.Min(1f, share));
            int so = src * B, d = dst * B; float moved = 0;
            for (int b = 0; b < B; b++)
            {
                float f = F[so + b] * share, m = M[so + b] * share, mf = MF[so + b] * share;
                F[so + b] -= f; M[so + b] -= m; MF[so + b] -= mf;
                F[d + b] += f; M[d + b] += m; MF[d + b] += mf; moved += f + m;
            }
            for (int k = 0; k < PipeSlots; k++) { float t = Pipe[src * PipeSlots + k] * share; Pipe[src * PipeSlots + k] -= t; Pipe[dst * PipeSlots + k] += t; }
            Derive(src); Derive(dst);
            return moved;
        }

        /// <summary>Men 15–44 of slot s (riders for a clan, defenders for a village).</summary>
        public float MenOfFightingAge(int s) { int o = s * B; float m = 0; for (int b = 4; b <= 9; b++) m += M[o + b]; return m; }

        /// <summary>Violent deaths: a share of the men 15–44 (and half that of everyone else) die. Returns deaths.</summary>
        public float KillShare(int s, float share)
        {
            int o = s * B; float died = 0;
            for (int b = 0; b < B; b++)
            {
                float pm = b >= 4 && b <= 9 ? share : share * 0.5f, pf = share * 0.5f;
                float dm = M[o + b] * pm, df = F[o + b] * pf;
                M[o + b] -= dm; F[o + b] -= df; MF[o + b] *= 1f - pf; died += dm + df;
            }
            DeathsYear[s] += died;
            Derive(s);
            return died;
        }

        /// <summary>
        /// Epidemic deaths (population.md §8): `share` of the people die this month, spread over ages by the disease's
        /// profile: 0 flux (infants ×2, old ×1.5), 1 fever (adults ×1.5), 2 pox (under 15 ×4), 3 plague (all ages).
        /// Returns deaths.
        /// </summary>
        public float DiseaseDeaths(int s, float share, int profile)
        {
            int o = s * B;
            float wsum = 0, pop = 0;
            Span<float> w = stackalloc float[B];
            for (int b = 0; b < B; b++)
            {
                float k = 1f;
                if (profile == 0) k = b == 0 ? 2f : b >= 13 ? 1.5f : 1f;
                else if (profile == 1) k = b >= 4 && b <= 12 ? 1.5f : 1f;
                else if (profile == 2) k = b <= 3 ? 4f : 0.3f;
                w[b] = k; float n = F[o + b] + M[o + b]; wsum += k * n; pop += n;
            }
            if (wsum <= 0) return 0;
            float scale = Math.Min(0.9f, share) * pop / wsum, died = 0;
            for (int b = 0; b < B; b++)
            {
                float p = Math.Min(0.9f, w[b] * scale);
                float df = F[o + b] * p, dm = M[o + b] * p;
                F[o + b] -= df; M[o + b] -= dm; MF[o + b] *= 1f - p; died += df + dm;
            }
            DeathsYear[s] += died;
            Derive(s);
            return died;
        }

        /// <summary>Births in slot s over the last month (the newest band-0 people), for refilling pox susceptibles.</summary>
        public float Infants(int s) => F[s * B] + M[s * B];

        /// <summary>Everyone in src moves to dst (survivors of an abandoned place).</summary>
        public void MergeInto(int src, int dst)
        {
            int so = src * B, d = dst * B;
            for (int b = 0; b < B; b++) { F[d + b] += F[so + b]; M[d + b] += M[so + b]; MF[d + b] += MF[so + b]; }
            for (int k = 0; k < PipeSlots; k++) Pipe[dst * PipeSlots + k] += Pipe[src * PipeSlots + k];
            Clear(src);
            Derive(dst);
        }

        /// <summary>Mean age at which women of slot s are married, roughly (for the inspector).</summary>
        public float MarriedShare(int s, int band) => F[s * B + band] > 0 ? MF[s * B + band] / F[s * B + band] : 0f;
    }
}
