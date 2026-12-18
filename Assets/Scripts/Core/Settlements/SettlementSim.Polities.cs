using System;
using System.Collections.Generic;
using Simulation.Cultures;

namespace Simulation.Settlements
{
    /// <summary>
    /// Realms, first build (polities.md). Realms grow out of the central places: a market's villages (tier 1), a regional
    /// town's region (tier 2), a capital's territory (tier 3), and horse-lord clans. Whether one forms depends on the
    /// situation (full land, raids, trade, temple wealth, a threat); which kind, on the culture × the situation. Each has
    /// a named ruler and heir; succession follows the culture's custom; crises let disloyal vassals break away. Kin join
    /// by agreement, others are subjugated (a strength comparison until armies exist). Rough land stays free.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public readonly List<Polity> Polities = new List<Polity>();
        public readonly List<string> Dynasties = new List<string>();
        /// <summary>Bumped whenever a realm forms, ends, gains or loses places or vassals (UI: redraw borders).</summary>
        public int PolityVersion;
        /// <summary>Diagnostics (headless): village-chief candidates tried, lost to a bigger village, too few people, score too low, formed.</summary>
        public readonly int[] ChiefTries = new int[5];
        public string ChiefWhy = "";

        public Polity PolityOf(int s) => s >= 0 && s < St.Count && St.Polity[s] >= 0 ? Polities[St.Polity[s]] : null;
        /// <summary>The top realm a place belongs to (null if free).</summary>
        public Polity RealmOf(int s) => TopOf(PolityOf(s));
        public Polity TopOf(Polity p) { int guard = 0; while (p != null && p.Liege >= 0 && guard++ < 8) p = Polities[p.Liege]; return p; }
        int DepthOf(Polity p) { int d = 0; while (p != null && p.Liege >= 0 && d < 8) { p = Polities[p.Liege]; d++; } return d; }

        const float StateFriction = 1.8f;   // terrain cost above which only a place's own people can take it in (§5)

        float FrictionAt(int s) => Sites.Cost10[St.Cell[s]] / 10f;
        int RegionSeat(int s) { int m = MarketFor(s); if (m < 0) return -1; return St.HubId[m] >= 0 ? St.HubId[m] : m; }
        int CapitalSeat(int r) => r >= 0 && r < CapitalOf.Length ? (CapitalOf[r] >= 0 ? CapitalOf[r] : r) : -1;
        bool SameGroup(int a, int b) { var x = CultureOf(a); var y = CultureOf(b); return x != null && y != null && (x == y || (x.GroupId >= 0 && x.GroupId == y.GroupId)); }

        // ================================================================ the yearly pass

        void PolitiesYear(int year)
        {
            Recount();
            foreach (var p in Polities.ToArray()) if (p.Alive) RulerYear(p, year);
            foreach (var p in Polities) if (p.Alive && p.Liege >= 0) LoyaltyYear(p, year);
            // formation, staggered over the decade
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s] || St.Clan[s] != ClanKind.None || (s + year) % 10 != 0) continue;
                if (St.Polity[s] >= 0) continue;
                if (HasMarket(s)) TryForm1(s, year, false);
                else if (St.MarketOf[s] < 0 && St.Tier[s] >= Tier.Village && Pop.Pop[s] >= 150f) TryForm1(s, year, true);
            }
            foreach (int r in regionals.ToArray()) if ((r + year) % 10 == 3 && St.Alive[r]) TryForm2(r, year);
            foreach (int r in regionals.ToArray()) if ((r + year) % 10 == 6 && St.Alive[r] && IsCapital(r)) TryForm3(r, year);
            if (year % 10 == 5) TryHorseLords(year);
            foreach (var p in Polities.ToArray()) if (p.Alive && (p.Id + year) % 10 == 7 && p.Liege < 0) Grow(p, year);
            foreach (var p in Polities) if (p.Alive) Drift(p, year);
            if (year % 5 == 0) Tribute(year);
            Recount();
            if (PolityVersion != territoryBuiltFor || year % 10 == 0) BuildTerritory();
        }

        void Recount()
        {
            foreach (var p in Polities) { p.Places = p.People = 0; p.RealmPlaces = p.RealmPeople = 0; }
            for (int s = 0; s < St.Count; s++)
            {
                int id = St.Polity[s];
                if (id < 0) continue;
                if (!St.Alive[s] || !Polities[id].Alive) { St.Polity[s] = -1; St.Tributary[s] = false; continue; }
                var p = Polities[id]; p.Places++; p.People += (int)Pop.Pop[s];
            }
            foreach (var p in Polities)
            {
                if (!p.Alive) continue;
                p.Vassals.RemoveAll(v => !Polities[v].Alive || Polities[v].Liege != p.Id);
                if (p.Places == 0 && p.Vassals.Count == 0) { End(p, null); continue; }
                if (p.Places > 0 && (!St.Alive[p.Seat] || St.Polity[p.Seat] != p.Id) && !Reseat(p)) { End(p, null); continue; }
                if (p.Places == 0 && !St.Alive[p.Seat]) p.Seat = Polities[p.Vassals[0]].Seat;
            }
            foreach (var p in Polities) if (p.Alive) { var t = TopOf(p); t.RealmPlaces += p.Places; t.RealmPeople += p.People; }
        }

        /// <summary>Moves the seat to the realm's largest place; false if it has none left.</summary>
        bool Reseat(Polity p)
        {
            int best = -1; float bp = -1f;
            for (int s = 0; s < St.Count; s++) if (St.Alive[s] && St.Polity[s] == p.Id && Pop.Pop[s] > bp) { bp = Pop.Pop[s]; best = s; }
            if (best < 0) return false;
            p.Seat = best; PolityVersion++;
            return true;
        }

        void End(Polity p, string why)
        {
            if (!p.Alive) return;
            p.Alive = false; p.Ended = History.Count > 0 ? History[History.Count - 1].Year + 1 : 1;
            for (int s = 0; s < St.Count; s++) if (St.Polity[s] == p.Id) { St.Polity[s] = -1; St.Tributary[s] = false; }
            foreach (int v in p.Vassals) { var q = Polities[v]; if (q.Liege == p.Id) q.Liege = -1; }
            p.Vassals.Clear();
            if (p.Liege >= 0) Polities[p.Liege].Vassals.Remove(p.Id);
            p.Liege = -1;
            if (why != null) Log(p.Ended, why, p.Seat, 8);
            PolityVersion++;
        }

        // ================================================================ formation (§3, §4)

        struct Situ { public float People, Full, Raid, Trade, Temple, Threat, Old, Kin; }

        Situ Measure(int seat, List<int> pmembers, int year)
        {
            var m = new Situ();
            float hhAll = 0f, hhFull = 0f; int raided = 0;
            foreach (int j in pmembers)
            {
                float hh = Pop.Households[j]; hhAll += hh; m.People += Pop.Pop[j];
                hhFull += hh * Math.Max(0f, Math.Min(1f, (St.LandRatio[j] - 0.5f) / 0.4f));   // 50 % → 90 % of the land in use
                if (St.LastRaidYear[j] >= year - 20 && St.LastRaidYear[j] > 0) raided++;
                if (SameGroup(j, seat)) m.Kin += Pop.Pop[j];
            }
            m.Full = hhAll > 0f ? hhFull / hhAll : 0f;
            m.Raid = Math.Min(1f, raided / Math.Max(1f, pmembers.Count / 10f));
            m.Kin = m.People > 0f ? m.Kin / m.People : 0f;
            m.Trade = Math.Min(1f, (seat < TradeValue.Length ? TradeValue[seat] : 0f) / (500f * Math.Max(1f, Pop.Households[seat])));
            float temple = Has(seat, Inst.GreatTemple) ? 1f : Has(seat, Inst.Temple) ? 0.5f : 0f;
            m.Temple = temple * Math.Min(1f, St.TempleKg[seat] / (20f * Math.Max(1f, Pop.Pop[seat])));
            m.Old = Math.Min(1f, St.MarketYears[seat] / 30f);
            // a realm of another people nearby
            foreach (var q in Polities)
            {
                if (!q.Alive || q.Liege >= 0 || !St.Alive[q.Seat] || SameGroup(q.Seat, seat)) continue;
                float d = Dist(q.Seat, seat) / WalkKmPerDay;
                if (d <= 3f) { m.Threat = 1f; break; }
                if (d <= 6f) m.Threat = Math.Max(m.Threat, 0.5f);
            }
            return m;
        }

        /// <summary>The culture's leaning to a form (culture.md §4.2), rescaled so a typical culture scores 0.5–1.</summary>
        static float Lean(Culture c, GovKind k)
        {
            if (c == null) return 0.5f;
            float A(Axis a) => c.A(a);
            float H(string key) => c.Has(key) ? 1f : 0f;
            float raw = k switch
            {
                GovKind.Chiefdom or GovKind.Paramount => 1f + 0.3f * A(Axis.Hierarchy) + 0.3f * H("hereditary"),
                GovKind.WarKing or GovKind.Feudal => 0.6f * A(Axis.Hierarchy) + 0.3f * A(Axis.Kinship) + 0.2f * A(Axis.Martial) + 0.5f * H("hereditary") + 0.3f * H("eldest") + 0.1f * H("mounds") + 0.4f * H("acclaimed"),
                GovKind.Commune or GovKind.Oligarchy or GovKind.CityLeague => -0.5f * A(Axis.Hierarchy) + 0.5f * A(Axis.Commerce) - 0.3f * A(Axis.Kinship) + 0.2f * A(Axis.Learning) + 0.6f * H("elected") + 0.3f * H("assembly"),
                GovKind.TempleCity => 0.8f * A(Axis.Piety) + 0.3f * A(Axis.Tightness) + 0.2f * A(Axis.Hierarchy) + 0.6f * H("omen") + 0.3f * H("shrineLand") + 0.1f * H("ordeal"),
                GovKind.ClanConfederacy => 0.5f * A(Axis.Kinship) - 0.3f * A(Axis.Hierarchy) + 0.3f * A(Axis.Honour) + 0.5f * H("rotation") + 0.3f * H("elders") + 0.2f * H("feud"),
                GovKind.HorseLords => 0.5f * A(Axis.Mobility) + 0.4f * A(Axis.Martial) + 0.3f * A(Axis.Hierarchy) + 0.6f * H("acclaimed") + 0.4f * H("mountedArchery"),
                _ => 0.5f
            };
            return 0.5f + 0.5f * raw;   // chiefdoms: raw ≈ 1 for a typical culture, so ≈ 1.0; the rest ≈ 0.5–1
        }

        readonly List<int> pmembers = new List<int>();
        readonly List<(GovKind k, float s)> forms = new List<(GovKind, float)>();

        GovKind? Pick(int seat, int year)
        {
            if (forms.Count == 0) return null;
            forms.Sort((a, b) => b.s.CompareTo(a.s));
            if (forms[0].s < 0.6f) return null;
            if (forms.Count > 1 && forms[1].s >= 0.9f * forms[0].s)
            {
                var rng = new Rng(Seed, Stream.Culture, seat, year * 31L + 5);
                if (rng.Chance(forms[1].s / (forms[0].s + forms[1].s))) return forms[1].k;
            }
            return forms[0].k;
        }

        /// <summary>Tier 1: a market's villages become a chiefdom, a commune or a temple city. Away from any market
        /// (<paramref name="chief"/>), the biggest village within a day's walk can still make itself a chief's seat over the
        /// free villages within a day and a half (1,000 people at least): chiefdoms came before markets.</summary>
        void TryForm1(int seat, int year, bool chief)
        {
            pmembers.Clear();
            for (int j = 0; j < St.Count; j++)
            {
                if (!St.Alive[j] || St.Clan[j] != ClanKind.None || St.Polity[j] >= 0 || St.Tier[j] == Tier.Camp) continue;
                if (!chief) { if (j == seat || St.MarketOf[j] == seat) pmembers.Add(j); continue; }
                float d = Dist(j, seat);
                if (St.MarketOf[j] >= 0 || d > 1.5f * WalkKmPerDay) continue;                    // a chief's reach: a day and a half
                if (j != seat && d <= WalkKmPerDay && Pop.Pop[j] > Pop.Pop[seat]) { ChiefTries[1]++; return; }   // a bigger village within a day leads
                pmembers.Add(j);
            }
            var m = Measure(seat, pmembers, year);
            if (chief) m.Old = 0.5f;   // no market years to count; an old village's standing instead
            if (chief) ChiefTries[0]++;
            if (m.People < (chief ? 1000f : 1500f)) { if (chief) ChiefTries[2]++; return; }
            var c = CultureOf(seat);
            forms.Clear();
            forms.Add((GovKind.Chiefdom, Lean(c, GovKind.Chiefdom) * (0.4f + 0.3f * m.Full + 0.3f * m.Raid + 0.2f * m.Old + 0.2f * m.Threat)));
            if (!chief && St.Tier[seat] >= Tier.Town && Pop.Pop[seat] >= 2000f && !OverlordNear(seat, 8f))
                forms.Add((GovKind.Commune, Lean(c, GovKind.Commune) * (0.3f + 0.8f * m.Trade + 0.2f * m.Old - 0.3f * m.Raid)));
            if (m.Temple >= 0.3f && (Has(seat, Inst.GreatTemple) || !chief)) forms.Add((GovKind.TempleCity, Lean(c, GovKind.TempleCity) * (0.1f + 0.8f * m.Temple)));
            var k = Pick(seat, year);
            var rng = new Rng(Seed, Stream.Culture, seat, year * 31L + 7);
            if (chief && k == null) { ChiefTries[3]++; if (year > 20 && ChiefTries[3] % 40 == 1) ChiefWhy = $"Y{year} {St.Name[seat]}: people {m.People:0} full {m.Full:0.00} raid {m.Raid:0.00} threat {m.Threat:0.00} lean {Lean(c, GovKind.Chiefdom):0.00} best {(forms.Count > 0 ? forms[0].s : 0):0.00}"; }
            if (k == null || !rng.Chance(0.57f)) return;
            if (chief) ChiefTries[4]++;
            var p = NewPolity(seat, k.Value, 1, year);
            TakeIn(p, pmembers, year, 30f);
            Log(year, $"{RulerTitle(p)} {p.Ruler.Name} makes {St.Name[seat]} the seat of a {KindLabel(p)} of {p.Places} places ({p.People:N0} people)", seat, 8);
        }

        bool OverlordNear(int seat, float days)
        {
            foreach (var q in Polities)
                if (q.Alive && q.Liege < 0 && q.Tier >= 2 && St.Alive[q.Seat] && Dist(q.Seat, seat) / WalkKmPerDay <= days && q.Kind != GovKind.CityLeague) return true;
            return false;
        }

        /// <summary>Tier 2: a regional town's region becomes a paramount chiefdom, a war-king's realm, a clan confederacy
        /// or a temple city; the realms already in it become vassals (by agreement or subjugation).</summary>
        void TryForm2(int r, int year)
        {
            var own = PolityOf(r);
            if (own != null && (own.Tier >= 2 || own.Kind == GovKind.Commune || own.Kind == GovKind.Oligarchy)) return;
            if (own != null && own.Liege >= 0) return;
            pmembers.Clear();
            var realms = new List<Polity>();
            for (int j = 0; j < St.Count; j++)
            {
                if (!St.Alive[j] || St.Clan[j] != ClanKind.None || St.Tier[j] == Tier.Camp || RegionSeat(j) != r) continue;
                pmembers.Add(j);
                var q = RealmOf(j);
                if (q != null && q != own && !realms.Contains(q)) realms.Add(q);
            }
            var m = Measure(r, pmembers, year);
            if (m.People < 8000f) return;
            var c = CultureOf(r);
            int chiefdoms = realms.Count + (own != null ? 1 : 0);
            forms.Clear();
            if (chiefdoms >= 2) forms.Add((GovKind.Paramount, Lean(c, GovKind.Paramount) * (0.5f + 0.3f * m.Full + 0.3f * m.Raid + 0.2f * m.Threat)));
            if (c != null && c.A(Axis.Martial) >= 0f) forms.Add((GovKind.WarKing, Lean(c, GovKind.WarKing) * (0.3f + 0.6f * m.Raid + 0.4f * m.Full + 0.2f * m.Threat)));
            if (c != null && c.A(Axis.Kinship) >= 0.2f && c.A(Axis.Hierarchy) <= 0.2f) forms.Add((GovKind.ClanConfederacy, Lean(c, GovKind.ClanConfederacy) * (0.4f + 0.5f * m.Threat + 0.3f * m.Kin + 0.2f * m.Raid)));
            if (m.Temple >= 0.3f && (own == null || own.Kind == GovKind.TempleCity)) forms.Add((GovKind.TempleCity, Lean(c, GovKind.TempleCity) * (0.1f + 0.8f * m.Temple)));
            var k = Pick(r, year);
            var rng = new Rng(Seed, Stream.Culture, r, year * 31L + 11);
            if (k == null || !rng.Chance(0.57f)) return;
            Polity p;
            if (own != null) { p = own; p.Kind = k.Value; p.Tier = 2; p.Rule = RuleFor(p); }
            else p = NewPolity(r, k.Value, 2, year);
            int before = p.Places;
            TakeIn(p, pmembers.FindAll(j => St.Polity[j] < 0), year, 30f);
            int vassals = 0;
            foreach (var q in realms) if (Submit(q, p, year)) vassals++;
            Log(year, $"{RulerTitle(p)} {p.Ruler.Name} of {St.Name[r]} rules a {KindLabel(p)}" + (vassals > 0 ? $" with {vassals} lesser {(vassals == 1 ? "realm" : "realms")} under {(p.Ruler.Female ? "her" : "him")}" : "") + $" ({p.People:N0} people)", r, 8);
        }

        /// <summary>Tier 3: a capital's territory becomes a kingdom or a confederacy; or ≥ 3 self-governing towns in it form a league.</summary>
        void TryForm3(int cap, int year)
        {
            var own = PolityOf(cap);
            var realms = new List<Polity>();
            pmembers.Clear();
            for (int j = 0; j < St.Count; j++)
            {
                if (!St.Alive[j] || St.Clan[j] != ClanKind.None || St.Tier[j] == Tier.Camp) continue;
                int rs = RegionSeat(j);
                if (rs < 0 || CapitalSeat(rs) != cap) continue;
                pmembers.Add(j);
                var q = RealmOf(j);
                if (q != null && q != TopOf(own) && !realms.Contains(q)) realms.Add(q);
            }
            var m = Measure(cap, pmembers, year);
            if (m.People < 40000f) return;
            var c = CultureOf(cap);
            int towns = 0; foreach (var q in realms) if (q.Kind == GovKind.Commune || q.Kind == GovKind.Oligarchy) towns++;
            if (own != null && (own.Kind == GovKind.Commune || own.Kind == GovKind.Oligarchy)) towns++;
            forms.Clear();
            var rng = new Rng(Seed, Stream.Culture, cap, year * 31L + 13);
            if (towns >= 3)
            {
                float tr = 0f; int n = 0; foreach (var q in realms) if (q.Kind == GovKind.Commune || q.Kind == GovKind.Oligarchy) { tr += Measure(q.Seat, new List<int> { q.Seat }, year).Trade; n++; }
                float score = Lean(c, GovKind.CityLeague) * (0.3f + 0.7f * (n > 0 ? tr / n : 0f) + 0.3f * m.Raid);
                if (score >= 0.6f && rng.Chance(0.57f)) { FormLeague(cap, own, realms, year); return; }
            }
            if (own == null || own.Liege >= 0 || own.Tier < 2 || own.Kind == GovKind.Commune || own.Kind == GovKind.Oligarchy || own.Kind == GovKind.TempleCity) return;
            if (own.Kind == GovKind.ClanConfederacy) forms.Add((GovKind.ClanConfederacy, Lean(c, GovKind.ClanConfederacy) * (0.4f + 0.5f * m.Threat + 0.3f * m.Kin + 0.2f * m.Raid)));
            else forms.Add((GovKind.WarKing, Lean(c, GovKind.WarKing) * (0.4f + 0.3f * m.Full + 0.3f * m.Raid + 0.2f * m.Old)));
            var k = Pick(cap, year);
            if (k == null || !rng.Chance(0.57f)) return;
            own.Tier = 3; if (own.Kind != GovKind.Feudal) own.Kind = k.Value; own.Rule = RuleFor(own);
            TakeIn(own, pmembers.FindAll(j => St.Polity[j] < 0), year, 30f);
            int vassals = 0;
            foreach (var q in realms) if (Submit(q, own, year)) vassals++;
            Log(year, $"The {KindLabel(own)} of {St.Name[cap]} is proclaimed: {RulerTitle(own)} {own.Ruler.Name} over {Math.Max(own.RealmPeople, own.People):N0} people" + (vassals > 0 ? $" and {vassals} vassal {(vassals == 1 ? "realm" : "realms")}" : ""), cap, 8);
            PolityVersion++;
        }

        void FormLeague(int cap, Polity own, List<Polity> realms, int year)
        {
            var towns = realms.FindAll(q => q.Kind == GovKind.Commune || q.Kind == GovKind.Oligarchy);
            if (own != null && (own.Kind == GovKind.Commune || own.Kind == GovKind.Oligarchy) && own.Liege < 0) towns.Add(own);
            if (towns.Count < 3) return;
            towns.Sort((a, b) => Pop.Pop[b.Seat].CompareTo(Pop.Pop[a.Seat]));
            var head = towns[0];
            var p = NewPolity(head.Seat, GovKind.CityLeague, 3, year, place: false);
            foreach (var q in towns) { q.Liege = p.Id; q.Loyalty = 0.8f; p.Vassals.Add(q.Id); }
            Log(year, $"{towns.Count} towns, led by {St.Name[head.Seat]}, swear a league of trade and mutual defence", head.Seat, 8);
            PolityVersion++;
        }

        /// <summary>Horse lords: 3+ horse-lord clans within 400 km with raids won unite under one lord of the riders.</summary>
        void TryHorseLords(int year)
        {
            var clans = new List<int>();
            for (int s = 0; s < St.Count; s++) if (St.Alive[s] && St.Clan[s] == ClanKind.HorseLords && St.Polity[s] < 0) clans.Add(s);
            var used = new HashSet<int>();
            foreach (int a in clans)
            {
                if (used.Contains(a)) continue;
                var group = new List<int> { a }; float wins = St.RaidScore[a];
                foreach (int b in clans) if (b != a && !used.Contains(b) && Dist(a, b) <= 400f) { group.Add(b); wins += St.RaidScore[b]; }
                if (group.Count < 3 || wins < 2f) continue;
                group.Sort((x, y) => Pop.Pop[y].CompareTo(Pop.Pop[x]));
                int seat = group[0];
                float score = Lean(CultureOf(seat), GovKind.HorseLords) * (0.4f + 0.6f * Math.Min(1f, wins / 5f));
                var rng = new Rng(Seed, Stream.Culture, seat, year * 31L + 17);
                if (score < 0.6f || !rng.Chance(0.57f)) continue;
                var p = NewPolity(seat, GovKind.HorseLords, 2, year);
                foreach (int s in group) { St.Polity[s] = p.Id; used.Add(s); }
                Log(year, $"{group.Count} horse-lord clans hail {p.Ruler.Name} of the {St.Name[seat]} as {RulerTitle(p).ToLowerInvariant()}", seat, 8);
                PolityVersion++;
            }
        }

        /// <summary>Every five years: villages the confederacy's clans raided lately, on open land, become tributaries; they pay a tenth of their grain.</summary>
        void Tribute(int year)
        {
            foreach (var p in Polities)
            {
                if (!p.Alive || p.Kind != GovKind.HorseLords) continue;
                for (int j = 0; j < St.Count; j++)
                {
                    if (!St.Alive[j] || St.Clan[j] != ClanKind.None) continue;
                    if (St.Tributary[j] && St.Polity[j] == p.Id)
                    {
                        float pay = 0.1f * 5f * Math.Max(0f, St.LastHarvestKg[j] - St.SeedKg[j]) / 5f;
                        pay = Math.Min(pay, 0.3f * St.FoodKg[j]);
                        St.FoodKg[j] -= pay; St.FoodKg[p.Seat] += pay;
                        continue;
                    }
                    int by = St.LastRaidedBy[j];
                    if (St.Polity[j] >= 0 || by < 0 || by >= St.Count || St.Polity[by] != p.Id || St.LastRaidYear[j] < year - 10) continue;
                    if (FrictionAt(j) > 1.3f) continue;
                    St.Polity[j] = p.Id; St.Tributary[j] = true; PolityVersion++;
                }
            }
        }

        // ================================================================ joining (§3, §7)

        /// <summary>Takes free places into a realm: its own people by agreement, others by subjugation (§3).</summary>
        void TakeIn(Polity p, List<int> places, int year, float ownKm)
        {
            var c = CultureOf(p.Seat);
            float martial = c != null ? c.A(Axis.Martial) : 0f;
            float seatPeople = 0f, other = 0f;
            foreach (int j in places) if (SameGroup(j, p.Seat)) seatPeople += Pop.Pop[j]; else other += Pop.Pop[j];
            bool canSubdue = martial > -0.2f && seatPeople + p.People >= 2f * Math.Max(1f, other);
            foreach (int j in places)
            {
                if (St.Polity[j] >= 0) continue;
                bool kin = SameGroup(j, p.Seat);
                if (FrictionAt(j) > StateFriction && !(kin && Dist(j, p.Seat) <= ownKm) && j != p.Seat) continue;
                if (!kin && !canSubdue) continue;
                St.Polity[j] = p.Id;
                if (!kin) CultureEvent(j, MemoryKind.Conquered, 0.4f, year);
                p.Places++; p.People += (int)Pop.Pop[j];
            }
            PolityVersion++;
        }

        /// <summary>Realm q submits to p as a vassal: by agreement if kin, else by subjugation if p is 2× stronger and warlike enough.</summary>
        bool Submit(Polity q, Polity p, int year)
        {
            if (q == p || !q.Alive || q.Liege >= 0 || TopOf(p) == q) return false;
            bool kin = SameGroup(q.Seat, p.Seat);
            var c = CultureOf(p.Seat);
            int pr = Math.Max(TopOf(p).RealmPeople, p.People), qr = Math.Max(q.RealmPeople, q.People);
            if (!kin && !(c != null && c.A(Axis.Martial) > -0.2f && pr >= 2 * qr)) return false;
            if (kin && pr < qr) return false;
            q.Liege = p.Id; q.Loyalty = kin ? 0.8f : 0.4f; q.Subjugated = !kin; p.Vassals.Add(q.Id);
            if (!kin) CultureEvent(q.Seat, MemoryKind.Conquered, 0.5f, year);
            Fold(q, year);
            PolityVersion++;
            return true;
        }

        /// <summary>At most three tiers: anything deeper is folded into its liege (§7).</summary>
        void Fold(Polity p, int year)
        {
            foreach (int v in p.Vassals.ToArray())
            {
                var q = Polities[v];
                if (DepthOf(q) <= 2) { Fold(q, year); continue; }
                for (int s = 0; s < St.Count; s++) if (St.Polity[s] == q.Id) St.Polity[s] = p.Id;
                foreach (int w in q.Vassals) { Polities[w].Liege = p.Id; p.Vassals.Add(w); }
                q.Vassals.Clear(); p.Vassals.Remove(q.Id); q.Liege = -1; q.Alive = false; q.Ended = year;
            }
        }

        /// <summary>Each decade a top realm takes in free places in its markets' areas and may bring smaller neighbours under it.</summary>
        void Grow(Polity p, int year)
        {
            if (p.Kind == GovKind.HorseLords) return;
            var markets = new HashSet<int>();
            for (int s = 0; s < St.Count; s++) if (St.Polity[s] >= 0 && TopOf(Polities[St.Polity[s]]) == p && HasMarket(s)) markets.Add(s);
            pmembers.Clear();
            for (int j = 0; j < St.Count; j++)
                if (St.Alive[j] && St.Clan[j] == ClanKind.None && St.Polity[j] < 0 && St.Tier[j] != Tier.Camp && St.MarketOf[j] >= 0 && markets.Contains(St.MarketOf[j])) pmembers.Add(j);
            if (pmembers.Count > 0) TakeIn(p, pmembers, year, 30f);
            if (p.Tier < 2) return;
            var rng = new Rng(Seed, Stream.Culture, p.Id, year * 31L + 19);
            foreach (var q in Polities.ToArray())
            {
                if (!q.Alive || q == p || q.Liege >= 0 || q.Kind == GovKind.HorseLords || q.Kind == GovKind.CityLeague) continue;
                if (Dist(q.Seat, p.Seat) / WalkKmPerDay > 3f + p.Tier) continue;
                bool kin = SameGroup(q.Seat, p.Seat);
                var c = CultureOf(p.Seat);
                if (kin ? rng.Chance(0.15f) : (c != null && c.A(Axis.Martial) > 0f && p.RealmPeople >= 3 * q.RealmPeople && rng.Chance(0.2f)))
                    if (Submit(q, p, year))
                        Log(year, kin ? $"{St.Name[q.Seat]} accepts {RulerTitle(p).ToLowerInvariant()} {p.Ruler.Name} of {St.Name[p.Seat]} as its lord" : $"{St.Name[p.Seat]} subdues {St.Name[q.Seat]}, which now pays it tribute", q.Seat, 8);
            }
        }

        // ================================================================ rulers and succession (§6)

        Polity NewPolity(int seat, GovKind kind, int tier, int year, bool place = true)
        {
            var c = CultureOf(seat);
            var p = new Polity { Id = Polities.Count, Seat = seat, Kind = kind, Tier = tier, Founded = year, Culture = St.Culture[seat], Faith = St.Faith[seat] };
            p.Name = St.Name[seat];
            // map colour: each realm its own, spread round the wheel (golden ratio) so neighbours differ, and kept out of
            // the greens and olives of the land itself
            var rng = new Rng(Seed, Stream.Names, seat, year * 977L + 3);
            float h = (0.137f + p.Id * 0.618034f + rng.Range(-0.03f, 0.03f)) % 1f; if (h < 0f) h += 1f;
            h *= 0.78f; if (h >= 0.17f) h += 0.22f;                 // skip 0.17–0.39 (yellow-green to green)
            p.Hue = h % 1f;
            p.Sat = rng.Range(0.6f, 0.78f);
            p.Val = rng.Range(0.78f, 0.92f);
            Polities.Add(p);
            p.Rule = RuleFor(p);
            NewRuler(p, year, newLine: true, ref rng);
            if (place) { St.Polity[seat] = p.Id; p.Places = 1; p.People = (int)Pop.Pop[seat]; }
            PolityVersion++;
            return p;
        }

        SuccRule RuleFor(Polity p)
        {
            switch (p.Kind)
            {
                case GovKind.Commune: return SuccRule.Elected;
                case GovKind.Oligarchy: case GovKind.CityLeague: return SuccRule.Council;
                case GovKind.TempleCity: return SuccRule.Omen;
                case GovKind.HorseLords: return SuccRule.Acclaim;
            }
            var c = CultureList.Count > p.Culture ? CultureList[p.Culture] : null;
            if (c == null) return SuccRule.Eldest;
            if (p.Kind == GovKind.ClanConfederacy) return c.Has("elders") ? SuccRule.Council : SuccRule.Rotation;
            if (c.Has("hereditary") || p.Kind == GovKind.Feudal)
            {
                if (c.Has("equalSons") || c.Has("equalAll")) return SuccRule.Partible;
                if (c.Has("youngest")) return SuccRule.Youngest;
                if (c.Has("sisterSon")) return SuccRule.SisterSon;
                if (c.Has("familyCouncil") || c.Has("lineageHeld")) return SuccRule.Tanistry;
                return SuccRule.Eldest;
            }
            if (c.Has("elders")) return SuccRule.Council;
            if (c.Has("elected")) return SuccRule.Elected;
            if (c.Has("acclaimed")) return SuccRule.Acclaim;
            if (c.Has("omen") || c.Has("byLotLead")) return SuccRule.Omen;
            if (c.Has("rotation")) return SuccRule.Rotation;
            if (c.Has("contest")) return SuccRule.Contest;
            return SuccRule.Eldest;
        }

        static bool Hereditary(SuccRule r) => r == SuccRule.Eldest || r == SuccRule.Partible || r == SuccRule.Youngest || r == SuccRule.SisterSon || r == SuccRule.Tanistry;

        float FemaleChance(Polity p)
        {
            var c = CultureList.Count > p.Culture ? CultureList[p.Culture] : null;
            float g = c != null ? c.A(Axis.Gender) : 0f;
            return g >= 0.3f ? 0f : g <= -0.3f ? 0.8f : 0.5f - g;
        }

        void NewRuler(Polity p, int year, bool newLine, ref Rng rng, int born = Ruler.NoHeir, string name = null, bool female = false)
        {
            var L = LanguageOf(p.Seat);
            var c = CultureOf(p.Seat);
            var r = p.Ruler;
            if (name == null)
            {
                female = rng.Chance(FemaleChance(p));
                name = L != null ? LanguageGen.GivenName(L, female, c != null ? c.A(Axis.Display) : 0f, ref rng).name : "Unnamed";
            }
            r.Name = name; r.Female = female;
            r.Born = born != Ruler.NoHeir ? born : year - (int)rng.Range(20f, 45f);   // an heir may be born before Year 1
            r.Since = year;
            if (newLine || r.Dynasty < 0) { r.Dynasty = Hereditary(p.Rule) ? Dynasties.Count : -1; if (r.Dynasty >= 0) Dynasties.Add(name); }
            r.Kids = Hereditary(p.Rule) ? rng.Poisson(2f) : 0;
            r.HeirBorn = Ruler.NoHeir; r.HeirName = "";
            if (r.Kids > 0) PickHeir(p, ref rng);
        }

        void PickHeir(Polity p, ref Rng rng)
        {
            var r = p.Ruler; var L = LanguageOf(p.Seat); var c = CultureOf(p.Seat);
            float fc = FemaleChance(p);
            bool female = rng.Chance(fc);
            // tanistry: the kin name a grown kinsman (brother, cousin, nephew), not a child
            int born = p.Rule == SuccRule.Tanistry ? r.Born + (int)rng.Range(-8f, 14f)
                     : p.Rule == SuccRule.Youngest ? r.Born + (int)rng.Range(30f, 42f)
                     : p.Rule == SuccRule.SisterSon ? r.Born + (int)rng.Range(18f, 30f) : r.Born + (int)rng.Range(18f, 32f);
            r.HeirBorn = born; r.HeirFemale = female;
            r.HeirName = L != null ? LanguageGen.GivenName(L, female, c != null ? c.A(Axis.Display) : 0f, ref rng).name : "Unnamed";
        }

        void RulerYear(Polity p, int year)
        {
            var r = p.Ruler;
            var rng = new Rng(Seed, Stream.Demography, 1_000_000 + p.Id, year);
            int age = year - r.Born;
            // a born heir appears once the ruler has children
            if (!r.HasHeir && r.Kids > 0) PickHeir(p, ref rng);
            float q = 0.010f * (float)Math.Exp(0.075 * (age - 20));
            if (!rng.Chance(Math.Min(0.6f, q))) return;
            Succeed(p, year, ref rng);
        }

        static float CrisisChance(SuccRule r) => r switch
        {
            SuccRule.Eldest => 0.05f, SuccRule.Partible => 0.10f, SuccRule.Youngest => 0.08f, SuccRule.SisterSon => 0.08f,
            SuccRule.Tanistry => 0.15f, SuccRule.Rotation => 0.20f, SuccRule.Council => 0.08f, SuccRule.Elected => 0.03f,
            SuccRule.Acclaim => 0.30f, SuccRule.Omen => 0.04f, SuccRule.Contest => 0.15f, _ => 0.1f
        };

        void Succeed(Polity p, int year, ref Rng rng)
        {
            var r = p.Ruler; string dead = r.Name; int deadAge = year - r.Born;
            bool hered = Hereditary(p.Rule);
            bool hasHeir = hered && r.HasHeir && r.HeirBorn <= year;
            bool minor = hasHeir && year - r.HeirBorn < 16;
            float crisis = CrisisChance(p.Rule) + (minor ? 0.15f : 0f) + (hered && !hasHeir ? 0.25f : 0f);
            p.Successions++;
            // partible inheritance: the realm is divided among up to three heirs (§6)
            if (p.Rule == SuccRule.Partible && r.Kids >= 2 && p.Places >= 6)
            {
                int parts = Math.Min(3, r.Kids);
                Partition(p, parts, year, ref rng, dead);
            }
            if (hasHeir) { string hn = r.HeirName; bool hf = r.HeirFemale; int hb = r.HeirBorn; NewRuler(p, year, false, ref rng, hb, hn, hf); p.HereditarySuccessions++; }
            else NewRuler(p, year, hered, ref rng);
            bool isCrisis = rng.Chance(crisis);
            if (p.Rule == SuccRule.Acclaim && isCrisis && p.Places >= 6 && rng.Chance(0.3f)) Partition(p, 2, year, ref rng, dead);
            string title = RulerTitle(p);
            if (isCrisis)
            {
                p.CrisisYear = year;
                bool newHouse = rng.Chance(0.2f) && hered;
                if (newHouse) NewRuler(p, year, true, ref rng);
                int lost = 0;
                foreach (int v in p.Vassals.ToArray())
                {
                    var q = Polities[v]; q.Loyalty -= 0.2f;
                    if (q.Loyalty < 0.4f) { Breakaway(q, year, silent: true); lost++; }
                }
                Log(year, $"{dead} of {St.Name[p.Seat]} dies at {deadAge}; the succession is fought over" + (newHouse ? $" and {p.Ruler.Name} of a rival house takes the seat" : $"; {p.Ruler.Name} wins it") + (lost > 0 ? $"; {lost} {(lost == 1 ? "vassal breaks" : "vassals break")} away" : ""), p.Seat, 8);
            }
            else if (p.Tier >= 2 || p.Places >= 15)
                Log(year, $"{dead} of {St.Name[p.Seat]} dies at {deadAge}; {p.Ruler.Name} is the new {title.ToLowerInvariant()}" + (minor ? " (a child, under a regent)" : ""), p.Seat, 8);
        }

        void Breakaway(Polity q, int year, bool silent = false)
        {
            if (q.Liege < 0) return;
            var lord = Polities[q.Liege];
            lord.Vassals.Remove(q.Id); q.Liege = -1; q.Subjugated = false; q.LastBreakaway = year; q.Loyalty = 0.8f;
            if (!silent) Log(year, $"{St.Name[q.Seat]} breaks away from {St.Name[TopOf(lord).Seat]}", q.Seat, 8);
            PolityVersion++;
        }

        /// <summary>Divides a realm's own places among heirs: each new part goes to the place farthest from the existing seats.</summary>
        void Partition(Polity p, int parts, int year, ref Rng rng, string dead)
        {
            var own = new List<int>();
            for (int s = 0; s < St.Count; s++) if (St.Polity[s] == p.Id) own.Add(s);
            var seats = new List<int> { p.Seat };
            while (seats.Count < parts)
            {
                int far = -1; float fd = 0f;
                foreach (int s in own) { float d = float.MaxValue; foreach (int t in seats) d = Math.Min(d, Dist(s, t)); if (d > fd && Pop.Pop[s] > 150f) { fd = d; far = s; } }
                if (far < 0 || fd < 15f) break;
                seats.Add(far);
            }
            if (seats.Count < 2) return;
            var news = new List<Polity>();
            for (int k = 1; k < seats.Count; k++)
            {
                var q = NewPolity(seats[k], p.Kind == GovKind.Feudal ? GovKind.WarKing : p.Kind, 1, year);
                q.Ruler.Dynasty = p.Ruler.Dynasty; q.Hue = p.Hue; q.Sat = p.Sat; q.Val = Math.Max(0.5f, p.Val - 0.1f * k);
                news.Add(q);
            }
            foreach (int s in own)
            {
                int best = 0; float bd = Dist(s, seats[0]);
                for (int k = 1; k < seats.Count; k++) { float d = Dist(s, seats[k]); if (d < bd) { bd = d; best = k; } }
                if (best > 0) St.Polity[s] = news[best - 1].Id;
            }
            foreach (int v in p.Vassals.ToArray())
            {
                var q = Polities[v];
                int best = 0; float bd = Dist(q.Seat, seats[0]);
                for (int k = 1; k < seats.Count; k++) { float d = Dist(q.Seat, seats[k]); if (d < bd) { bd = d; best = k; } }
                if (best > 0) { p.Vassals.Remove(v); q.Liege = news[best - 1].Id; news[best - 1].Vassals.Add(v); }
            }
            Log(year, $"The realm of {dead} of {St.Name[p.Seat]} is divided among {seats.Count} heirs: " + string.Join(", ", seats.ConvertAll(s => St.Name[s])), p.Seat, 8);
            PolityVersion++;
        }

        void LoyaltyYear(Polity q, int year)
        {
            var lord = Polities[q.Liege];
            if (!lord.Alive) { q.Liege = -1; return; }
            float days = Dist(q.Seat, lord.Seat) / WalkKmPerDay;
            float target = 0.5f + (SameGroup(q.Seat, lord.Seat) ? 0.2f : 0f) + (St.Faith[q.Seat] == St.Faith[lord.Seat] ? 0.1f : 0f)
                         - 0.2f * days / 10f + Math.Min(0.2f, 0.01f * (year - lord.Ruler.Since))
                         - (year - lord.Ruler.Born < 16 ? 0.2f : 0f)
                         - (q.Subjugated ? 0.1f : 0f);
            q.Loyalty += 0.1f * (target - q.Loyalty);
            var rng = new Rng(Seed, Stream.Hazard, 2_000_000 + q.Id, year);
            if (q.Loyalty < 0.2f && rng.Chance(0.1f)) Breakaway(q, year);
        }

        void Drift(Polity p, int year)
        {
            var rng = new Rng(Seed, Stream.Culture, 3_000_000 + p.Id, year);
            switch (p.Kind)
            {
                case GovKind.WarKing:
                    if (p.Tier >= 3 && p.HereditarySuccessions >= 2)
                    { p.Kind = GovKind.Feudal; p.Rule = RuleFor(p); Log(year, $"The great families of {St.Name[p.Seat]} now hold their lands by inheritance: the kingdom becomes a realm of hereditary lords", p.Seat, 8); }
                    break;
                case GovKind.Commune:
                    p.CommuneYears++;
                    var m = Measure(p.Seat, new List<int> { p.Seat }, year);
                    if (p.CommuneYears >= 40 && m.Trade >= 0.6f && rng.Chance(0.02f))
                    { p.Kind = GovKind.Oligarchy; p.Rule = SuccRule.Council; Log(year, $"The great merchant families of {St.Name[p.Seat]} close the council to newcomers", p.Seat, 8); }
                    break;
                case GovKind.TempleCity:
                    var t = Measure(p.Seat, new List<int> { p.Seat }, year);
                    p.LowTempleYears = t.Temple < 0.2f ? p.LowTempleYears + 1 : 0;
                    if (p.LowTempleYears >= 20)
                    {
                        p.Kind = St.Tier[p.Seat] >= Tier.Town && Lean(CultureOf(p.Seat), GovKind.Commune) > 0.6f ? GovKind.Commune : GovKind.Chiefdom;
                        p.Rule = RuleFor(p); p.LowTempleYears = 0;
                        Log(year, $"The priests of {St.Name[p.Seat]}, grown poor, lose the rule of the town to a {KindLabel(p)}", p.Seat, 8);
                    }
                    break;
                case GovKind.ClanConfederacy:
                    float wins = 0f; for (int s = 0; s < St.Count; s++) if (St.Polity[s] == p.Id) wins += St.RaidScore[s];
                    if (wins >= 3f && rng.Chance(0.05f))
                    { p.Kind = GovKind.WarKing; p.Rule = RuleFor(p); Log(year, $"{p.Ruler.Name}, a war leader of the {St.Name[p.Seat]} clans, makes the council a king's court", p.Seat, 8); }
                    break;
            }
        }

        // ================================================================ display

        public string KindLabel(Polity p) => p.Kind switch
        {
            GovKind.Chiefdom => "chiefdom",
            GovKind.Paramount => "paramount chiefdom",
            GovKind.WarKing => p.Tier >= 3 ? "kingdom" : "war-king's realm",
            GovKind.Feudal => "kingdom",
            GovKind.TempleCity => "temple city",
            GovKind.Commune => "commune",
            GovKind.Oligarchy => "merchant republic",
            GovKind.CityLeague => "league of towns",
            GovKind.ClanConfederacy => "confederacy of clans",
            GovKind.HorseLords => "horse-lord confederacy",
            _ => "realm"
        };

        public string RulerTitle(Polity p)
        {
            bool f = p.Ruler.Female;
            return p.Kind switch
            {
                GovKind.Chiefdom => "Chief",
                GovKind.Paramount => "High chief",
                GovKind.WarKing => p.Tier >= 3 ? (f ? "Queen" : "King") : (f ? "War-queen" : "War-king"),
                GovKind.Feudal => f ? "Queen" : "King",
                GovKind.TempleCity => f ? "High priestess" : "High priest",
                GovKind.Commune => "First citizen",
                GovKind.Oligarchy => "Speaker",
                GovKind.CityLeague => "Speaker of the league",
                GovKind.ClanConfederacy => "Speaker of the clans",
                GovKind.HorseLords => "Lord of the riders",
                _ => "Ruler"
            };
        }

        public string RuleLabel(SuccRule r) => r switch
        {
            SuccRule.Eldest => "eldest child inherits", SuccRule.Partible => "divided among the children", SuccRule.Youngest => "youngest child inherits",
            SuccRule.SisterSon => "passes to the sister's son", SuccRule.Tanistry => "the kin choose the best", SuccRule.Rotation => "rotates among the lineages",
            SuccRule.Council => "chosen by the council", SuccRule.Elected => "elected", SuccRule.Acclaim => "acclaimed by the warriors",
            SuccRule.Omen => "chosen by omen", SuccRule.Contest => "won by contest", _ => ""
        };

        /// <summary>One or two lines for the hover text.</summary>
        public string RealmLines(int s, int year)
        {
            var p = PolityOf(s);
            if (p == null) return St.Clan[s] == ClanKind.None && St.Tier[s] != Tier.Camp ? "Free: answers to no lord" : "";
            var top = TopOf(p);
            var r = p.Ruler;
            string who = $"{RulerTitle(p)} {r.Name} ({year - r.Born})" + (r.HasHeir && r.HeirBorn <= year ? $", heir {r.HeirName} ({year - r.HeirBorn})" : "");
            string line;
            if (St.Tributary[s]) line = $"Pays tribute to the {KindLabel(p)} of {p.Name}";
            else if (p.Seat == s) line = $"Seat of the {KindLabel(p)} of {p.Name} · {who} · since Year {p.Founded}";
            else line = $"Part of the {KindLabel(p)} of {p.Name} · {who}";
            if (top != p) line += $"\nVassal of the {KindLabel(top)} of {top.Name} ({RulerTitle(top).ToLowerInvariant()} {top.Ruler.Name})";
            else if (p.Seat == s && p.Vassals.Count > 0) line += $"\n{p.Vassals.Count} vassal {(p.Vassals.Count == 1 ? "realm" : "realms")} · {p.RealmPeople:N0} people · succession: {RuleLabel(p.Rule)}";
            else if (p.Seat == s) line += $"\n{p.RealmPeople:N0} people · succession: {RuleLabel(p.Rule)}";
            return line;
        }
    }
}
