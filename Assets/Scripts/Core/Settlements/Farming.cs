using System;
using Simulation.Weather;

namespace Simulation.Settlements
{
    public enum Rotation : byte { None, ThreeField, TwoField, InfieldOutfield, Annual }

    /// <summary>Field systems and harvest rules of resources.md §4.2, reduced to what the first slice needs.</summary>
    public static class Farming
    {
        /// <summary>Middling holding per household, all uses (settlements.md §3.2): the unit of HouseholdCapacity.</summary>
        public const float HaPerHousehold = 12f;
        /// <summary>Arable a household works when land is free (between middling 6 ha and comfortable 8–10 ha).</summary>
        public const float ArablePerHousehold = 7f;
        /// <summary>At most this share of the usable land is ploughed; the rest stays meadow, pasture and woodland.</summary>
        public const float MaxArableShare = 0.55f;
        public const float KgPerPersonYear = 242f;

        public static Rotation RotationFor(CropRegime r, Biome b) => r switch
        {
            CropRegime.WinterGrain => b == Biome.Mediterranean ? Rotation.TwoField : Rotation.ThreeField,
            CropRegime.SpringGrain => Rotation.InfieldOutfield,
            CropRegime.SummerGrain => Rotation.Annual,
            _ => Rotation.None
        };

        public static float SownShare(Rotation r) => r switch
        {
            Rotation.ThreeField => 2f / 3f, Rotation.TwoField => 0.5f, Rotation.InfieldOutfield => 2f / 3f, Rotation.Annual => 1f, _ => 0f
        };

        /// <summary>Mean crop factor against the cell's LastYield (wheat 1.0, barley 0.95, oats 0.75, pulses 0.7 …).</summary>
        public static float CropFactor(Rotation r, bool wetPaddy) => r switch
        {
            Rotation.ThreeField => 0.925f, Rotation.TwoField => 1.0f, Rotation.InfieldOutfield => 0.88f,
            Rotation.Annual => wetPaddy ? 1.3f : 1.0f, _ => 0f
        };

        public static float SeedKgPerHa(Rotation r, bool wetPaddy) => r switch
        {
            Rotation.ThreeField => 180f, Rotation.TwoField => 170f, Rotation.InfieldOutfield => 195f,
            Rotation.Annual => wetPaddy ? 45f : 20f, _ => 0f
        };

        /// <summary>Usual harvest day before the first real harvest is seen.</summary>
        public static int DefaultHarvestDoy(CropRegime r) => r switch { CropRegime.WinterGrain => 215, CropRegime.SpringGrain => 245, _ => 285 };

        /// <summary>
        /// Share of the sown grain that is brought in: the 20-day reaping window per field (winter grain 8 worker-days/ha
        /// with the sickle, spring grain 6 with the scythe, monsoon grain 15), grain left standing loses 1 %/day.
        /// </summary>
        public static float ReapedShare(Rotation r, float sownHa, float workersPeak)
        {
            if (sownHa <= 0f) return 1f;
            float perWindow = workersPeak * 0.86f * 20f;           // worker-days in one reaping window
            switch (r)
            {
                case Rotation.ThreeField:
                    return 0.5f * Window(sownHa * 0.5f, 8f, perWindow, workersPeak) + 0.5f * Window(sownHa * 0.5f, 6f, perWindow, workersPeak);
                case Rotation.TwoField: return Window(sownHa, 8f, perWindow, workersPeak);
                case Rotation.InfieldOutfield: return Window(sownHa, 6f, perWindow, workersPeak);
                case Rotation.Annual: return Window(sownHa, 15f, perWindow, workersPeak);
                default: return 1f;
            }
        }

        static float Window(float ha, float wdPerHa, float available, float workers)
        {
            float needed = ha * wdPerHa;
            if (needed <= available) return 1f;
            float done = available / needed;
            float extraDays = (needed - available) / Math.Max(0.1f, workers * 0.86f);
            return done + (1f - done) * Math.Max(0f, 1f - 0.005f * extraDays);
        }

        /// <summary>Walking-distance factor on field work averaged over a territory of radius r km (settlements.md §3.2).</summary>
        public static float DistanceFactor(float r)
        {
            if (r <= 1.5f) return 1f;
            if (r <= 2f) return 1f - 0.02f * (r - 1.5f);
            if (r <= 3f) return 0.99f - 0.05f * (r - 2f);
            return Math.Max(0.8f, 0.94f - 0.06f * (r - 3f));
        }

        /// <summary>Soil target of resources.md §4.2 (manure, pulses, fallow).</summary>
        public static float SoilTarget(Rotation r, float livestockUnitsPerHa)
        {
            if (r == Rotation.Annual) return 1f;               // paddy and monsoon fields: renewed by flood silt
            float t = 0.8f + 0.15f * Math.Min(1f, livestockUnitsPerHa / 0.5f);
            if (r == Rotation.ThreeField || r == Rotation.InfieldOutfield) t += 0.05f;   // pulses in the spring field
            t += 0.05f;                                                                  // fallow ≥ ⅓
            return t;
        }
    }
}
