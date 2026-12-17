using System;

namespace Simulation.Settlements
{
    // Shared settlement vocabulary (docs/design/settlements.md §9). The full SettlementStore comes with the first
    // simulation slice; the map layer already uses these types.

    public enum Tier : byte { Camp, Hamlet, Village, Town, City }
    public enum Mobility : byte { Fixed, Seasonal, Roaming }
    public enum CampKind : byte { None, FoundingParty, NomadClan, Herders, HunterBand, Miners, Loggers, Fishers, Military }

    [Flags] public enum Site : ushort
    {
        None = 0, River = 1, Ford = 2, Confluence = 4, Navigable = 8, Coast = 16, NaturalHarbour = 32, Lake = 64,
        Spring = 128, RouteNode = 256, PassFoot = 512, Hill = 1024, Oasis = 2048
    }

    [Flags] public enum Inst : uint
    {
        None = 0, Well = 1 << 0, Shrine = 1 << 1, Temple = 1 << 2, Mill = 1 << 3, Smithy = 1 << 4, Granary = 1 << 5,
        Market = 1 << 6, Fair = 1 << 7, Inn = 1 << 8, Bridge = 1 << 9, Palisade = 1 << 10, StoneWall = 1 << 11,
        Keep = 1 << 12, Castle = 1 << 13, Guildhall = 1 << 14, GreatTemple = 1 << 15, Harbour = 1 << 16,
        Council = 1 << 17, Charter = 1 << 18, Capital = 1 << 19
    }

    [Flags] public enum SFlags : byte { None = 0, Ruin = 1, Walled = 2, Port = 4, Starving = 8, Besieged = 16 }

    /// <summary>House shapes of a culture's buildings (culture.md §5.4).</summary>
    public enum Silhouette : byte { Pitched, Flat, Dome, Round, Tent }

    /// <summary>Which picture in the settlement icon atlas (Tools/scripts/make_icons.py) a settlement uses.</summary>
    public enum MapIcon : byte
    {
        Hamlet, Village, VillageMarket, Town, TownWalled, CitySmall, City, CityGreat,
        Ruin, CampNomad, CampHunters, CampMiners, FoundingParty
    }

    public static class MapIcons
    {
        public const int Columns = 8, Rows = 6, Sections = 3;   // atlas: [halo | fill | ink], each 8 × 6 cells

        /// <summary>Atlas cell (column, row) of an icon for a culture's silhouette class.</summary>
        public static (int col, int row) Cell(MapIcon icon, Silhouette sil)
        {
            switch (icon)
            {
                case MapIcon.Ruin: return (0, 5);
                case MapIcon.CampNomad: return (1, 5);
                case MapIcon.CampHunters: return (2, 5);
                case MapIcon.CampMiners: return (3, 5);
                case MapIcon.FoundingParty: return (4, 5);
                default: return ((int)icon, (int)sil);
            }
        }

        /// <summary>The icon for a settlement, from its tier, size, institutions and kind (settlements.md §10).</summary>
        public static MapIcon For(Tier tier, int population, Inst inst, SFlags flags, CampKind camp)
        {
            if ((flags & SFlags.Ruin) != 0) return MapIcon.Ruin;
            switch (tier)
            {
                case Tier.Camp:
                    switch (camp)
                    {
                        case CampKind.HunterBand: return MapIcon.CampHunters;
                        case CampKind.Miners: case CampKind.Loggers: return MapIcon.CampMiners;
                        case CampKind.FoundingParty: case CampKind.Military: return MapIcon.FoundingParty;
                        default: return MapIcon.CampNomad;
                    }
                case Tier.Hamlet: return MapIcon.Hamlet;
                case Tier.Village: return (inst & Inst.Market) != 0 ? MapIcon.VillageMarket : MapIcon.Village;
                case Tier.Town:
                    return (inst & (Inst.StoneWall | Inst.Palisade)) != 0 || (flags & SFlags.Walled) != 0 ? MapIcon.TownWalled : MapIcon.Town;
                default:
                    return population >= 50000 ? MapIcon.CityGreat : population >= 25000 ? MapIcon.City : MapIcon.CitySmall;
            }
        }
    }
}
