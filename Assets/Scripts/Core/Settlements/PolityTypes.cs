using System.Collections.Generic;

namespace Simulation.Settlements
{
    /// <summary>The kinds of realm in the first build (polities.md §2).</summary>
    public enum GovKind : byte { Chiefdom, Paramount, WarKing, Feudal, TempleCity, Commune, Oligarchy, CityLeague, ClanConfederacy, HorseLords }

    /// <summary>How the next ruler is chosen (polities.md §6).</summary>
    public enum SuccRule : byte { Eldest, Partible, Youngest, SisterSon, Tanistry, Rotation, Council, Elected, Acclaim, Omen, Contest }

    /// <summary>A realm's ruler and heir: the thin "notable people" layer (polities.md §0, §6).</summary>
    public sealed class Ruler
    {
        public string Name = ""; public bool Female; public int Born, Since, Dynasty = -1, Kids;
        public string HeirName = ""; public bool HeirFemale; public int HeirBorn = NoHeir;  // can be before Year 1 (negative)
        public const int NoHeir = int.MinValue;
        public bool HasHeir => HeirBorn != NoHeir;
    }

    /// <summary>
    /// A realm (polities.md §10). Places belong to the lowest realm that rules them (<c>St.Polity</c>); a realm may serve
    /// a liege (at most three tiers: realm → great vassal → lord). The top realm is the one with no liege.
    /// </summary>
    public sealed class Polity
    {
        public int Id, Seat, Culture, Faith, Liege = -1, Tier = 1;
        public GovKind Kind; public SuccRule Rule;
        public float Loyalty = 0.8f;                 // to its liege
        public bool Subjugated, Alive = true;
        public string Name = "";
        public int Founded, Ended, Successions, HereditarySuccessions, CrisisYear = -9999, LastBreakaway = -9999;
        public int CommuneYears, LowTempleYears;
        public readonly Ruler Ruler = new Ruler();
        public readonly List<int> Vassals = new List<int>();
        public int Places, People;                   // directly ruled (this realm's own places)
        public int RealmPlaces, RealmPeople;         // with all its vassals
        public float Hue, Sat = 0.55f, Val = 0.75f;  // map colour: each realm its own, away from the land's greens
    }
}
