using System;

namespace Simulation
{
    /// <summary>Biome ids baked by the world generator (Tools/WorldGen/Bake.cs). Keep in sync.</summary>
    public enum Biome : byte
    {
        Ocean = 0, Lake = 1, Glacier = 2, Tundra = 3, BorealForest = 4, TemperateForest = 5, TemperateRainforest = 6,
        Grassland = 7, Steppe = 8, Mediterranean = 9, Desert = 10, SubtropicalForest = 11, Savanna = 12, Wetland = 13,
        Alpine = 14, Beach = 15
    }

    public static class BiomeInfo
    {
        public static string Name(Biome b) => b switch
        {
            Biome.Ocean => "Ocean",
            Biome.Lake => "Lake",
            Biome.Glacier => "Glacier / permanent snow",
            Biome.Tundra => "Tundra",
            Biome.BorealForest => "Boreal forest (taiga)",
            Biome.TemperateForest => "Temperate forest",
            Biome.TemperateRainforest => "Temperate rainforest",
            Biome.Grassland => "Grassland",
            Biome.Steppe => "Steppe",
            Biome.Mediterranean => "Mediterranean scrub & woodland",
            Biome.Desert => "Desert",
            Biome.SubtropicalForest => "Subtropical forest",
            Biome.Savanna => "Dry savanna",
            Biome.Wetland => "Wetland / marsh",
            Biome.Alpine => "Alpine",
            Biome.Beach => "Coast / beach",
            _ => "Unknown"
        };

        /// <summary>How much harder than open flat ground it is to move through (1 = open grassland).</summary>
        public static float MoveCost(Biome b) => b switch
        {
            Biome.Grassland => 1.0f,
            Biome.Steppe => 1.0f,
            Biome.Beach => 1.1f,
            Biome.Savanna => 1.1f,
            Biome.Mediterranean => 1.25f,
            Biome.Desert => 1.35f,
            Biome.Tundra => 1.35f,
            Biome.TemperateForest => 1.5f,
            Biome.BorealForest => 1.6f,
            Biome.SubtropicalForest => 1.8f,
            Biome.TemperateRainforest => 1.9f,
            Biome.Alpine => 2.0f,
            Biome.Wetland => 2.5f,
            Biome.Glacier => 3.5f,
            _ => 1.0f
        };
    }

    public enum TravelMode { Foot, Horse, Courier, Wagon, Army }

    /// <summary>
    /// Realistic pre-modern travel. Speeds are sustained daily distances on open, flat ground without roads
    /// (roads will multiply these up later). Terrain multiplies distance via <see cref="TerrainCost"/>.
    /// </summary>
    public static class Travel
    {
        // km per day over many days, open flat country, no road
        public const float FootKmPerDay = 30f;      // ~8 h walking at ~4 km/h
        public const float HorseKmPerDay = 50f;     // one horse, rested daily (a horse cannot sustain more)
        public const float CourierKmPerDay = 120f;  // relay riders changing horses at stations
        public const float WagonKmPerDay = 22f;     // ox/horse cart with load
        public const float ArmyKmPerDay = 18f;      // marching army with baggage train, rest days averaged in
        public const float ShipKmPerDay = 120f;     // sailing vessel, fair conditions (~5 km/h day and night)

        public static float KmPerDay(TravelMode m) => m switch
        {
            TravelMode.Foot => FootKmPerDay,
            TravelMode.Horse => HorseKmPerDay,
            TravelMode.Courier => CourierKmPerDay,
            TravelMode.Wagon => WagonKmPerDay,
            TravelMode.Army => ArmyKmPerDay,
            _ => FootKmPerDay
        };

        public static string Label(TravelMode m) => m switch
        {
            TravelMode.Foot => "On foot",
            TravelMode.Horse => "On horseback",
            TravelMode.Courier => "Relay courier",
            TravelMode.Wagon => "Wagon",
            TravelMode.Army => "Marching army",
            _ => m.ToString()
        };

        /// <summary>
        /// Effective-distance multiplier for 1 km of travel. slope = rise/run, elevationM = metres above sea.
        /// Wagons suffer most in rough terrain; armies a little more than walkers.
        /// </summary>
        public static float TerrainCost(Biome biome, float slope, float elevationM, TravelMode mode = TravelMode.Foot)
        {
            float c = BiomeInfo.MoveCost(biome);
            // climbing: Tobler-like penalty, steep ground becomes very slow
            c *= 1f + 6f * slope + 25f * Math.Max(0f, slope - 0.15f);
            // thin air & weather high up
            if (elevationM > 2500f) c *= 1f + (elevationM - 2500f) / 2500f;
            if (mode == TravelMode.Wagon) c = 1f + (c - 1f) * 1.8f;
            if (mode == TravelMode.Army) c = 1f + (c - 1f) * 1.2f;
            return c;
        }

        /// <summary>Hours actually spent moving in one travel day (the rest is rest, camp, feeding animals).</summary>
        public static float HoursOnTheMove(TravelMode m) => m == TravelMode.Courier ? 16f : 8f;
        public const float ShipHoursPerDay = 24f;

        /// <summary>Readable duration. Under a day it is shown as hours on the move (hoursPerDay of travel per day).</summary>
        public static string FormatDays(float days, float hoursPerDay = 8f)
        {
            if (days < 1f) return $"{Math.Max(1f, days * hoursPerDay):0} hours";
            if (days < 14f) return $"{days:0.0} days";
            if (days < 60f) return $"{days / 7f:0.0} weeks ({days:0} days)";
            return $"{days / 30.4f:0.0} months ({days:0} days)";
        }
    }
}
