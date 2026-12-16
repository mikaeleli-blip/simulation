using System;

namespace Simulation.Weather
{
    public enum CropRegime : byte { None, WinterGrain, SpringGrain, SummerGrain }
    public enum CropStage : byte { Fallow, Emergence, Vegetative, Dormant, Flowering, GrainFill, Ripening }
    public enum CropOutcome : byte { None, Good, Drought, Frost, Winterkill, Heat, Waterlogged, HarvestRain, ShortSeason, NotSown }

    /// <summary>
    /// A staple-grain field in every farmable 16 km cell, grown with medieval methods. Real phenology (growing degree
    /// days), real sowing windows, and real weather damage: drought (worst at flowering), frost (winterkill unless
    /// snow insulates, late spring frost at flowering), heat at flowering, waterlogging, and rain at harvest.
    /// Settlements will farm these cells; yields are in tonnes per hectare (medieval wheat ≈ 0.6–1.0 t/ha).
    /// </summary>
    public sealed class CropModel
    {
        public readonly int N;
        public readonly CropRegime[] Regime;
        public readonly byte[] Reason;          // why no crop: 1 too cold, 2 too dry
        public readonly float[] YieldPotential; // t/ha in an ideal year
        // season state
        public readonly bool[] Growing;
        public readonly CropStage[] Stage;
        public readonly float[] Gdd, Maturity, Condition, T7;
        public readonly short[] DaysSown;
        public readonly float[] LossDrought, LossFrost, LossHeat, LossWet, LossRain;
        public readonly bool[] Dormancy;
        public readonly byte[] SatDays;          // consecutive days of saturated soil
        // results
        public readonly float[] LastYield, NormalYield;
        public readonly CropOutcome[] LastOutcome;
        public readonly short[] LastHarvestDay;
        public readonly int[] LastHarvestYear;
        public readonly int[] Harvests;

        public static string RegimeName(CropRegime r) => r switch
        {
            CropRegime.WinterGrain => "winter grain (wheat, rye) sown in autumn",
            CropRegime.SpringGrain => "spring grain (barley, oats) sown in spring",
            CropRegime.SummerGrain => "monsoon grain (millet, rice) sown with the rains",
            _ => "no grain"
        };

        public static string StageName(CropStage s) => s switch
        {
            CropStage.Fallow => "fallow / waiting to sow",
            CropStage.Emergence => "sprouting",
            CropStage.Vegetative => "growing",
            CropStage.Dormant => "dormant under winter",
            CropStage.Flowering => "flowering",
            CropStage.GrainFill => "filling grain",
            CropStage.Ripening => "ripening",
            _ => s.ToString()
        };

        public static string OutcomeName(CropOutcome o) => o switch
        {
            CropOutcome.Good => "good season",
            CropOutcome.Drought => "hurt by drought",
            CropOutcome.Frost => "hurt by frost",
            CropOutcome.Winterkill => "winterkill",
            CropOutcome.Heat => "hurt by heat",
            CropOutcome.Waterlogged => "waterlogged fields",
            CropOutcome.HarvestRain => "rain at harvest",
            CropOutcome.ShortSeason => "season too short (frost before ripe)",
            CropOutcome.NotSown => "could not be sown",
            _ => "—"
        };

        public CropModel(int n)
        {
            N = n;
            Regime = new CropRegime[n]; Reason = new byte[n]; YieldPotential = new float[n];
            Growing = new bool[n]; Stage = new CropStage[n];
            Gdd = new float[n]; Maturity = new float[n]; Condition = new float[n]; T7 = new float[n];
            DaysSown = new short[n];
            LossDrought = new float[n]; LossFrost = new float[n]; LossHeat = new float[n]; LossWet = new float[n]; LossRain = new float[n];
            Dormancy = new bool[n]; SatDays = new byte[n];
            LastYield = new float[n]; NormalYield = new float[n]; LastOutcome = new CropOutcome[n];
            LastHarvestDay = new short[n]; LastHarvestYear = new int[n]; Harvests = new int[n];
        }

        static float BaseT(CropRegime r) => r == CropRegime.SummerGrain ? 10f : 3f;
        static float MaturityGdd(CropRegime r) => r switch { CropRegime.WinterGrain => 1700f, CropRegime.SpringGrain => 1250f, CropRegime.SummerGrain => 1400f, _ => 1e9f };
        static float BaseYield(CropRegime r) => r switch { CropRegime.WinterGrain => 0.95f, CropRegime.SpringGrain => 0.75f, CropRegime.SummerGrain => 0.9f, _ => 0f };

        /// <summary>Growing degree days available between two days of the year in an average year.</summary>
        static float SeasonGdd(float tMean, float tAmp, float baseT, int fromDoy, int toDoy)
        {
            float g = 0;
            for (int d = fromDoy; d != toDoy; d = (d + 1) % 365)
                g += Math.Max(0f, Math.Min(30f, tMean + tAmp * WorldClock.SeasonalFactor(d + 0.5f)) - baseT);
            return g;
        }

        /// <summary>Pick the grain that local farmers would grow, from the climate (only where it can ripen).</summary>
        /// <param name="summerRain">rain in mid-summer relative to the year's average day (1 = no rainy season)</param>
        public void Setup(int i, float tMean, float tAmp, float aridity, float monsoonShare, float summerRain, float annualRain, float fertility)
        {
            float tw = tMean + tAmp, tc = tMean - tAmp;
            CropRegime r;
            if (aridity < 0.12f) { r = CropRegime.None; Reason[i] = 2; }
            else if (monsoonShare > 0.3f && tw > 22f && (summerRain > 1.15f || annualRain > 1500f) && SeasonGdd(tMean, tAmp, 10f, 130, 290) > 1.05f * MaturityGdd(CropRegime.SummerGrain)) r = CropRegime.SummerGrain;
            else if (tc > -7f && SeasonGdd(tMean, tAmp, 3f, 275, 215) > 1.05f * MaturityGdd(CropRegime.WinterGrain)) r = CropRegime.WinterGrain;
            else if (SeasonGdd(tMean, tAmp, 3f, 120, 270) > 1.05f * MaturityGdd(CropRegime.SpringGrain)) r = CropRegime.SpringGrain;
            else { r = CropRegime.None; Reason[i] = 1; }
            Regime[i] = r;
            YieldPotential[i] = BaseYield(r) * fertility;
            Maturity[i] = MaturityGdd(r);
            NormalYield[i] = YieldPotential[i] * 0.8f;
            Condition[i] = 1f;
        }

        void Sow(int i, float penalty)
        {
            Growing[i] = true; Gdd[i] = 0; Condition[i] = penalty; DaysSown[i] = 0; Dormancy[i] = false;
            LossDrought[i] = LossFrost[i] = LossHeat[i] = LossWet[i] = LossRain[i] = 0;
            Stage[i] = CropStage.Emergence;
        }

        void Harvest(int i, int year, int doy, CropOutcome forced = CropOutcome.None)
        {
            float y = YieldPotential[i] * Condition[i];
            LastYield[i] = y;
            NormalYield[i] = Harvests[i] == 0 ? Math.Max(y, YieldPotential[i] * 0.6f) : NormalYield[i] * 0.85f + y * 0.15f;
            Harvests[i]++;
            LastHarvestDay[i] = (short)doy; LastHarvestYear[i] = year;
            CropOutcome o = forced;
            if (o == CropOutcome.None)
            {
                float worst = 0.06f; o = CropOutcome.Good;
                void Check(float v, CropOutcome c) { if (v > worst) { worst = v; o = c; } }
                Check(LossDrought[i], CropOutcome.Drought);
                Check(LossFrost[i], Dormancy[i] ? CropOutcome.Winterkill : CropOutcome.Frost);
                Check(LossHeat[i], CropOutcome.Heat);
                Check(LossWet[i], CropOutcome.Waterlogged);
                Check(LossRain[i], CropOutcome.HarvestRain);
            }
            LastOutcome[i] = o;
            Growing[i] = false; Stage[i] = CropStage.Fallow; Gdd[i] = 0;
        }

        void Lose(int i, float frac, float[] tally)
        {
            if (frac <= 0) return;
            frac = Math.Min(frac, 1f);
            tally[i] += Condition[i] * frac;
            Condition[i] *= 1f - frac;
        }

        /// <summary>One day of weather for cell i.</summary>
        public void Daily(int i, int year, int doy, float tMean, float tMin, float tMax, float rain, float pet, float aet,
                          float soilRel, float snowSwe)
        {
            var r = Regime[i];
            if (r == CropRegime.None) return;
            T7[i] = T7[i] * 0.857f + tMean * 0.143f;    // ~7-day mean
            if (!Growing[i])
            {
                switch (r)
                {
                    case CropRegime.WinterGrain:
                        if (doy >= 240 && doy <= 345)
                        {
                            if (T7[i] < 13f && soilRel > 0.25f) Sow(i, 1f);
                            else if (doy == 345) Sow(i, 0.8f);        // sown into dry ground at last
                        }
                        break;
                    case CropRegime.SpringGrain:
                        if (doy >= 60 && doy <= 170)
                        {
                            if (T7[i] > 7f && snowSwe < 5f && soilRel < 0.97f) Sow(i, 1f);
                            else if (doy == 170) { LastOutcome[i] = CropOutcome.NotSown; LastYield[i] = 0; LastHarvestYear[i] = year; }
                        }
                        break;
                    case CropRegime.SummerGrain:
                        if (doy >= 100 && doy <= 220)
                        {
                            if (T7[i] > 15f && soilRel > 0.38f) Sow(i, 1f);
                            else if (doy >= 200 && T7[i] > 15f && soilRel > 0.2f) Sow(i, 0.7f);   // late rains: sow anyway, poorer crop
                            else if (doy == 220) { LastOutcome[i] = CropOutcome.NotSown; LastYield[i] = 0; LastHarvestYear[i] = year; }
                        }
                        break;
                }
                return;
            }

            DaysSown[i]++;
            float baseT = BaseT(r);
            bool dormant = r == CropRegime.WinterGrain && T7[i] < 4f && Gdd[i] < 0.4f * Maturity[i];
            if (dormant) Dormancy[i] = true;
            else Gdd[i] += Math.Max(0f, Math.Min(tMean, 30f) - baseT);
            float f = Gdd[i] / Maturity[i];
            CropStage st = dormant ? CropStage.Dormant
                : f < 0.08f ? CropStage.Emergence
                : f < 0.45f ? CropStage.Vegetative
                : f < 0.58f ? CropStage.Flowering
                : f < 0.88f ? CropStage.GrainFill
                : CropStage.Ripening;
            Stage[i] = st;

            // ---- water stress (worst at flowering)
            if (!dormant)
            {
                float ws = pet > 0.5f ? Math.Min(1f, aet / pet) : 1f;
                if (soilRel < 0.08f) ws = 0f;
                float w = st switch { CropStage.Emergence => 0.012f, CropStage.Vegetative => 0.006f, CropStage.Flowering => 0.026f, CropStage.GrainFill => 0.015f, _ => 0.003f };
                Lose(i, (float)Math.Pow(1f - ws, 1.5f) * w, LossDrought);
            }
            // ---- frost (snow insulates winter grain)
            float tminEff = tMin + Math.Min(snowSwe, 50f) / 50f * 8f;
            float thr = st switch { CropStage.Dormant => -17f, CropStage.Emergence => -5f, CropStage.Vegetative => -7f, CropStage.Flowering => -1.5f, CropStage.GrainFill => -2.5f, _ => -4f };
            if (tminEff < thr)
            {
                float sens = st switch { CropStage.Dormant => 0.6f, CropStage.Emergence => 0.5f, CropStage.Vegetative => 0.35f, CropStage.Flowering => 0.9f, CropStage.GrainFill => 0.5f, _ => 0.15f };
                Lose(i, Math.Min(1f, (thr - tminEff) / 6f) * sens, LossFrost);
            }
            // ---- heat at flowering / grain fill
            if (st == CropStage.Flowering && tMax > 31f) Lose(i, 0.03f * (tMax - 31f), LossHeat);
            if (st == CropStage.GrainFill && tMax > 33f) Lose(i, 0.015f * (tMax - 33f), LossHeat);
            // ---- waterlogging (days on end of sodden fields; paddy/monsoon grain doesn't mind) and rain at harvest
            SatDays[i] = soilRel > 0.99f && rain > 2f ? (byte)Math.Min(250, SatDays[i] + 1) : (byte)0;
            if (!dormant && r != CropRegime.SummerGrain && SatDays[i] >= 4 && rain > 10f) Lose(i, 0.008f, LossWet);
            if (st == CropStage.Ripening && rain > 12f) Lose(i, 0.03f, LossRain);

            // ---- end of season
            if (f >= 1f) Harvest(i, year, doy);
            else if (r != CropRegime.WinterGrain && (doy >= 300 || (f > 0.45f && tMin < -4f)))
            {
                // killing frost / end of season before the grain ripened
                Condition[i] *= Math.Max(0.05f, (f - 0.45f) / 0.55f);
                Harvest(i, year, doy, CropOutcome.ShortSeason);
            }
            else if (r == CropRegime.WinterGrain && DaysSown[i] > 330)
                Harvest(i, year, doy, CropOutcome.ShortSeason);
        }
    }
}
