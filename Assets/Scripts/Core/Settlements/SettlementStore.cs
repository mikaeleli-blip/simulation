using System;

namespace Simulation.Settlements
{
    public enum FoundingCause : byte { Year1, LandPressure, Hunger, Fission, NomadsSettled, ClanEmerged, ClanSplit }
    public enum ClanKind : byte { None, Herders, HorseLords, CamelTribe, Hunters }
    public enum Disease : byte { None, Flux, Fever, Pox, Pestilence }
    public enum MoveType : byte { None, Local, NextValley, FrontierLeap }

    /// <summary>
    /// Every settlement as struct-of-arrays (settlements.md §9.2, first-slice subset). Slots are never reused, so an id
    /// is stable for history; abandoned places stay as ruins (not Alive) and are dropped from the map after 150 years.
    /// </summary>
    public sealed class SettlementStore
    {
        public int Count { get; private set; }
        public int Capacity { get; private set; }

        // identity and place
        public float[] X, Z;
        public int[] Cell, WCell;                // 2 km site cell, 16 km weather cell
        public ushort[] Culture;                 // main culture (culture.md §1.1); ushort.MaxValue before Year-1 seeding
        public ushort[] MinorCulture;            // one minority culture (ushort.MaxValue none) and its share
        public float[] MinorShare;
        public byte[] MinorYears;                // years the minority has held more than half
        public ushort[] Faith;                   // main faith (religion.md): the culture's folk faith for now
        public ushort[] SepYears;                // years far from the culture's heartland (culture.md §3.2)
        public byte[][] NamePh;                  // the name as sounds in its language (language.md: names follow sound changes later)
        public string[] NameGloss;               // what the name means
        public float[] TempleKg;                 // grain the shrine keeps back from offerings for hungry years (religion.md §4.3)
        public int[] Parent;                     // −1 for Year-1 places
        public int[] FoundedYear;
        public FoundingCause[] Cause; public MoveType[] Move;
        public string[] Name;
        // state
        public bool[] Alive;
        public Tier[] Tier; public CampKind[] Camp; public SFlags[] Flags; public Inst[] Inst;
        public int[] EndedYear;                  // year abandoned (ruins)
        // land
        public Rotation[] Rot; public bool[] WetPaddy;
        public float[] Radius, UsableHa, ArableHa, Soil, Capacity_, LandRatio, FoodPressure;
        // food
        public float[] FoodKg, SeedKg, Ration, LastHarvestKg, LastYieldRatio, OwnFoodShare;
        public int[] HarvestSeenYear; public short[] ExpectHarvestDoy, ReviewDoy;
        public long[] FoundedDay, LastReviewDay;
        public byte[] HungerBits, LowFoodYears, TierYears, Harvests;
        public float[] Peak;                     // decaying 20-year peak population
        // markets and towns (settlements.md §5)
        public int[] MarketOf;                   // the market this place attends (itself if it holds one), −1 none
        public float[] Centrality, Hinterland, JobSlots, NonFarmHh, Openings, JobOpenings, ImportShare;
        public float[] GrainPrice;               // market grain price as a multiple of the usual (1 = 0.3 d/kg), monthly
        public short[] DearYear;                 // last year grain was dear enough here to make the chronicle
        public float[] ImportKgYear, SoldKgYear, EatenKgYear, MigrantsInYear;
        public short[] MarketYears; public byte[] MarketLowYears, UpStreak, DownStreak;
        public bool[] FoodShortfall;
        // nomad clans (founding.md §8, resources.md §4.4)
        public ClanKind[] Clan; public float[] HerdSU, HerdCond, HomeX, HomeZ, RangeKm; public byte[] PoorYears;
        public int[] LastRaidYear; public int[] LastRaidedBy;
        // epidemics (population.md §8)
        public Disease[] Dis; public byte[] DisMonths; public float[] DisDeathShare, PoxS; public short[] FeverYear, PlagueWave, FamineYear, DisEndYear;
        // towns and cities: building projects, hubs (settlements.md §3.3, §6)
        public byte[] Project; public float[] ProjectWd; public byte[] Guilds; public int[] HubId; public byte[] HubTowns; public float[] RegionPop;
        // realms (polities.md): the lowest realm a place belongs to (−1 free), tributary of horse lords, raids won (decaying)
        public int[] Polity; public bool[] Tributary; public float[] RaidScore;

        public SettlementStore(int capacity = 4096) { Allocate(capacity); }

        void Allocate(int cap)
        {
            Array.Resize(ref X, cap); Array.Resize(ref Z, cap); Array.Resize(ref Cell, cap); Array.Resize(ref WCell, cap);
            Array.Resize(ref Culture, cap); Array.Resize(ref MinorCulture, cap); Array.Resize(ref MinorShare, cap); Array.Resize(ref MinorYears, cap); Array.Resize(ref Faith, cap); Array.Resize(ref SepYears, cap); Array.Resize(ref NamePh, cap); Array.Resize(ref NameGloss, cap); Array.Resize(ref TempleKg, cap); Array.Resize(ref Parent, cap); Array.Resize(ref FoundedYear, cap);
            Array.Resize(ref Cause, cap); Array.Resize(ref Move, cap); Array.Resize(ref Name, cap);
            Array.Resize(ref Alive, cap); Array.Resize(ref Tier, cap); Array.Resize(ref Camp, cap); Array.Resize(ref Flags, cap);
            Array.Resize(ref Inst, cap); Array.Resize(ref EndedYear, cap);
            Array.Resize(ref Rot, cap); Array.Resize(ref WetPaddy, cap);
            Array.Resize(ref Radius, cap); Array.Resize(ref UsableHa, cap); Array.Resize(ref ArableHa, cap); Array.Resize(ref Soil, cap);
            Array.Resize(ref Capacity_, cap); Array.Resize(ref LandRatio, cap); Array.Resize(ref FoodPressure, cap);
            Array.Resize(ref FoodKg, cap); Array.Resize(ref SeedKg, cap); Array.Resize(ref Ration, cap); Array.Resize(ref LastHarvestKg, cap);
            Array.Resize(ref LastYieldRatio, cap); Array.Resize(ref OwnFoodShare, cap);
            Array.Resize(ref HarvestSeenYear, cap); Array.Resize(ref ExpectHarvestDoy, cap); Array.Resize(ref ReviewDoy, cap);
            Array.Resize(ref FoundedDay, cap); Array.Resize(ref LastReviewDay, cap);
            Array.Resize(ref HungerBits, cap); Array.Resize(ref LowFoodYears, cap); Array.Resize(ref TierYears, cap); Array.Resize(ref Harvests, cap);
            Array.Resize(ref Peak, cap);
            Array.Resize(ref MarketOf, cap); Array.Resize(ref Centrality, cap); Array.Resize(ref Hinterland, cap); Array.Resize(ref JobSlots, cap);
            Array.Resize(ref NonFarmHh, cap); Array.Resize(ref Openings, cap); Array.Resize(ref JobOpenings, cap); Array.Resize(ref ImportShare, cap); Array.Resize(ref GrainPrice, cap); Array.Resize(ref DearYear, cap);
            Array.Resize(ref ImportKgYear, cap); Array.Resize(ref SoldKgYear, cap); Array.Resize(ref EatenKgYear, cap); Array.Resize(ref MigrantsInYear, cap);
            Array.Resize(ref MarketYears, cap); Array.Resize(ref MarketLowYears, cap); Array.Resize(ref UpStreak, cap); Array.Resize(ref DownStreak, cap);
            Array.Resize(ref FoodShortfall, cap);
            Array.Resize(ref Clan, cap); Array.Resize(ref HerdSU, cap); Array.Resize(ref HerdCond, cap); Array.Resize(ref HomeX, cap);
            Array.Resize(ref HomeZ, cap); Array.Resize(ref RangeKm, cap); Array.Resize(ref PoorYears, cap);
            Array.Resize(ref LastRaidYear, cap); Array.Resize(ref LastRaidedBy, cap);
            Array.Resize(ref Dis, cap); Array.Resize(ref DisMonths, cap); Array.Resize(ref DisDeathShare, cap); Array.Resize(ref PoxS, cap);
            Array.Resize(ref FeverYear, cap); Array.Resize(ref PlagueWave, cap); Array.Resize(ref FamineYear, cap); Array.Resize(ref DisEndYear, cap);
            Array.Resize(ref Project, cap); Array.Resize(ref ProjectWd, cap); Array.Resize(ref Guilds, cap); Array.Resize(ref HubId, cap);
            Array.Resize(ref HubTowns, cap); Array.Resize(ref RegionPop, cap);
            Array.Resize(ref Polity, cap); Array.Resize(ref Tributary, cap); Array.Resize(ref RaidScore, cap);
            Capacity = cap;
        }

        /// <summary>A new empty slot; returns its id.</summary>
        public int Add(float x, float z)
        {
            if (Count == Capacity) Allocate(Capacity * 2);
            int s = Count++;
            X[s] = x; Z[s] = z; Parent[s] = -1; Alive[s] = true; Tier[s] = Settlements.Tier.Hamlet; Camp[s] = CampKind.None;
            Flags[s] = SFlags.None; Inst[s] = Settlements.Inst.None; EndedYear[s] = 0; Soil[s] = 1f; Ration[s] = 1f;
            ReviewDoy[s] = -1; LastYieldRatio[s] = 1f; OwnFoodShare[s] = 1f; Name[s] = ""; NamePh[s] = null; NameGloss[s] = "";
            Culture[s] = ushort.MaxValue; MinorCulture[s] = ushort.MaxValue; MinorShare[s] = 0f; MinorYears[s] = 0; Faith[s] = ushort.MaxValue; SepYears[s] = 0; TempleKg[s] = 0f;
            HungerBits[s] = 0; LowFoodYears[s] = 0; TierYears[s] = 0; Harvests[s] = 0; Peak[s] = 0;
            MarketOf[s] = -1; Centrality[s] = Hinterland[s] = JobSlots[s] = NonFarmHh[s] = Openings[s] = JobOpenings[s] = ImportShare[s] = 0; GrainPrice[s] = 1f; DearYear[s] = 0;
            ImportKgYear[s] = SoldKgYear[s] = EatenKgYear[s] = MigrantsInYear[s] = 0;
            MarketYears[s] = 0; MarketLowYears[s] = 0; UpStreak[s] = 0; DownStreak[s] = 0; FoodShortfall[s] = false;
            Clan[s] = ClanKind.None; HerdSU[s] = HerdCond[s] = HomeX[s] = HomeZ[s] = RangeKm[s] = 0; PoorYears[s] = 0;
            LastRaidYear[s] = 0; LastRaidedBy[s] = -1;
            Dis[s] = Disease.None; DisMonths[s] = 0; DisDeathShare[s] = 0; PoxS[s] = 0.3f; FeverYear[s] = -100; PlagueWave[s] = 0; FamineYear[s] = -100; DisEndYear[s] = -100;
            Project[s] = 0; ProjectWd[s] = 0; Guilds[s] = 0; HubId[s] = -1; HubTowns[s] = 0; RegionPop[s] = 0;
            Polity[s] = -1; Tributary[s] = false; RaidScore[s] = 0f;
            return s;
        }
    }

    /// <summary>Settlements bucketed on the 16 km weather grid (settlements.md §9.3): "who is within r km" without scanning.</summary>
    public sealed class SettlementIndex
    {
        public readonly int GW, GH; public readonly float CellKm;
        readonly int[] head;
        int[] next = new int[4096];

        public SettlementIndex(int gw, int gh, float cellKm)
        {
            GW = gw; GH = gh; CellKm = cellKm;
            head = new int[gw * gh];
            for (int k = 0; k < head.Length; k++) head[k] = -1;
        }

        int Bucket(float x, float z) =>
            Math.Max(0, Math.Min(GH - 1, (int)(z / CellKm))) * GW + Math.Max(0, Math.Min(GW - 1, (int)(x / CellKm)));

        public void Add(int s, float x, float z)
        {
            if (s >= next.Length) Array.Resize(ref next, Math.Max(s + 1, next.Length * 2));
            int b = Bucket(x, z);
            next[s] = head[b]; head[b] = s;
        }

        public void Remove(int s, float x, float z)
        {
            int b = Bucket(x, z);
            if (head[b] == s) { head[b] = next[s]; return; }
            for (int k = head[b]; k >= 0; k = next[k])
                if (next[k] == s) { next[k] = next[s]; return; }
        }

        /// <summary>Nearest indexed settlement other than `except` within maxKm (−1 if none); dist in km.</summary>
        public int Nearest(SettlementStore st, float x, float z, float maxKm, int except, out float dist)
        {
            int i0 = Math.Max(0, (int)((x - maxKm) / CellKm)), i1 = Math.Min(GW - 1, (int)((x + maxKm) / CellKm));
            int j0 = Math.Max(0, (int)((z - maxKm) / CellKm)), j1 = Math.Min(GH - 1, (int)((z + maxKm) / CellKm));
            int best = -1; float bd = maxKm * maxKm;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    for (int k = head[j * GW + i]; k >= 0; k = next[k])
                    {
                        if (k == except) continue;
                        float dx = st.X[k] - x, dz = st.Z[k] - z, d2 = dx * dx + dz * dz;
                        if (d2 < bd) { bd = d2; best = k; }
                    }
            dist = best >= 0 ? (float)Math.Sqrt(bd) : float.PositiveInfinity;
            return best;
        }

        /// <summary>All indexed settlements within r km of (x, z), appended to `into` (cleared first).</summary>
        public void Within(SettlementStore st, float x, float z, float r, System.Collections.Generic.List<int> into)
        {
            into.Clear();
            int i0 = Math.Max(0, (int)((x - r) / CellKm)), i1 = Math.Min(GW - 1, (int)((x + r) / CellKm));
            int j0 = Math.Max(0, (int)((z - r) / CellKm)), j1 = Math.Min(GH - 1, (int)((z + r) / CellKm));
            float r2 = r * r;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    for (int k = head[j * GW + i]; k >= 0; k = next[k])
                    {
                        float dx = st.X[k] - x, dz = st.Z[k] - z;
                        if (dx * dx + dz * dz <= r2) into.Add(k);
                    }
            into.Sort();   // deterministic order
        }

        /// <summary>Is any indexed settlement within r km?</summary>
        public bool Any(SettlementStore st, float x, float z, float r, int except = -1) => Nearest(st, x, z, r, except, out _) >= 0;
    }

    /// <summary>The land ledger (founding.md §10.2): one owner per 2 km cell, 0 = free, else settlement id + 1.</summary>
    public sealed class LandClaims
    {
        public readonly int[] Owner;
        public LandClaims(int cells) { Owner = new int[cells]; }
        public bool IsFree(int c) => Owner[c] == 0;
        public bool IsOwnOrFree(int c, int s) => Owner[c] == 0 || Owner[c] == s + 1;
        public void Claim(int c, int s) { if (Owner[c] == 0) Owner[c] = s + 1; }
        public void Release(int c, int s) { if (Owner[c] == s + 1) Owner[c] = 0; }
    }
}
