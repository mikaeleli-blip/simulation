using System;
using System.Collections.Generic;
using System.Text;
using Simulation.Cultures;
using Simulation.Economy;

namespace Simulation.Settlements
{
    /// <summary>
    /// Cultures, languages and faiths in the simulation (culture.md, language.md, religion.md; first build, Dec 2026).
    /// Year 1: each dense core is one people of 2–5 regional branches under a hidden family root; pockets join a nearby
    /// branch, become a daughter people of a near core's family, or start families of their own; each nomad clan is its
    /// own culture. Every family has a proto-language and a proto-faith; its peoples speak daughter languages (sound
    /// changes, so names sound related) and keep folk faiths derived from the proto-faith (cognate gods). Every place is
    /// named in its people's tongue, with a meaning. Yearly: each place's values drift (shared regional noise, contact
    /// with neighbours, the pull of the heartland and of the land); events nudge them, fill the people's memory and
    /// make legends. Every ten years per culture: re-centre, aggregates, splits of long-separated groups into branches
    /// or daughter peoples (with dialects or daughter languages), customs opened by memory, extinction. Migrants make
    /// minorities that assimilate or take over.
    /// </summary>
    public sealed partial class SettlementSim
    {
        public readonly List<Culture> CultureList = new List<Culture>();
        public readonly List<Language> Languages = new List<Language>();
        public readonly List<Faith> Faiths = new List<Faith>();
        public bool CulturesReady { get; private set; }
        float[] dev = new float[0];                  // [s*16 + axis] local offset from the culture's values
        float[] envS = new float[0];                 // [s*EnvN + feature] the land around each place
        const int EnvN = (int)Env.Count;
        int families;
        readonly List<int> cNear = new List<int>();

        void EnsureCultureArrays()
        {
            if (dev.Length >= St.Capacity * 16) return;
            Array.Resize(ref dev, St.Capacity * 16); Array.Resize(ref envS, St.Capacity * EnvN);
        }

        public Culture CultureOf(int s) => s >= 0 && s < St.Count && St.Culture[s] < CultureList.Count ? CultureList[St.Culture[s]] : null;
        public Faith FaithOfPlace(int s) => s >= 0 && s < St.Count && St.Faith[s] < Faiths.Count ? Faiths[St.Faith[s]] : null;
        public Language LanguageOf(int s) { var c = CultureOf(s); return c != null && c.LanguageId >= 0 ? Languages[c.LanguageId] : null; }
        CultureEffects CE(int s) { var c = CultureOf(s); return c != null ? c.E : CultureEffects.Neutral; }
        public float Dev(int s, Axis a) => s * 16 + (int)a < dev.Length ? dev[s * 16 + (int)a] : 0f;


        // ------------------------------------------------------------------ the land around a place (culture.md §2.1)

        void EnvOf(int s, float[] into, int off)
        {
            var wm = Weather; int k = St.WCell[s], cell = St.Cell[s];
            var b = (Biome)Sites.BiomeId[cell]; var f = Sites.Flags[cell];
            float tMean = wm.TSea[k] - 0.0065f * wm.Elev[k], arid = wm.Aridity[k];
            float E(Good g) => Res != null ? Res.Get(g, k) : 0f;
            into[off + (int)Env.Arid] = Smooth(0.8f, 2.0f, arid);
            into[off + (int)Env.Cold] = Math.Max(0f, Math.Min(1f, (8f - tMean) / 10f));
            into[off + (int)Env.WarmWet] = Math.Max(0f, Math.Min(1f, (tMean - 17f) / 8f)) * Math.Max(0f, Math.Min(1f, (wm.PAnn[k] - 900f) / 900f));
            into[off + (int)Env.Forest] = E(Good.Timber);
            float open = b == Biome.Grassland || b == Biome.Steppe || b == Biome.Savanna || b == Biome.Desert || b == Biome.Tundra ? 1f : b == Biome.Mediterranean ? 0.5f : 0.1f;
            into[off + (int)Env.Open] = open;
            into[off + (int)Env.Mountain] = Math.Max(0f, Math.Min(1f, (E(Good.Stone) - 0.15f) / 0.6f));
            into[off + (int)Env.Coast] = (f & SiteFlags.SeaNear) != 0 ? 1f : 0f;
            into[off + (int)Env.River] = (f & SiteFlags.Navigable) != 0 ? 1f : (f & SiteFlags.River) != 0 ? 0.5f : (f & SiteFlags.LakeNear) != 0 ? 0.4f : 0f;
            into[off + (int)Env.Oasis] = into[off + (int)Env.Arid] >= 0.5f && (f & (SiteFlags.Fresh | SiteFlags.River)) != 0 ? 1f : 0f;
            into[off + (int)Env.Floodplain] = (f & SiteFlags.Floodplain) != 0 ? 1f : 0f;
            into[off + (int)Env.CropRisk] = Math.Min(1f, Smooth(0.7f, 1.3f, arid) * (1f - Smooth(1.8f, 2.6f, arid)) + 0.5f * Math.Max(0f, Math.Min(1f, (4f - tMean) / 6f)));
            into[off + (int)Env.Richness] = Sites.S(cell);
            float past = b == Biome.Steppe ? 0.7f : b == Biome.Grassland ? 0.6f : b == Biome.Savanna ? 0.45f : b == Biome.Tundra || b == Biome.Alpine ? 0.4f : b == Biome.Desert ? 0.3f : 0.1f;
            if (pastoral != null && k < pastoral.Length) past = Math.Max(past, pastoral[k]);
            into[off + (int)Env.Pastoral] = past;
            var reg = wm.Crops.Regime[k];
            bool clan = St.Clan[s] != ClanKind.None;
            into[off + (int)Env.Plough] = !clan && (reg == Simulation.Weather.CropRegime.WinterGrain || reg == Simulation.Weather.CropRegime.SpringGrain) ? 0.5f + 0.5f * open : 0f;
            into[off + (int)Env.Monsoon] = Math.Max(wm.Monsoon[k], reg == Simulation.Weather.CropRegime.SummerGrain ? 0.8f : 0f);
            into[off + (int)Env.Horses] = E(Good.Horses);
            into[off + (int)Env.SaltFlats] = E(Good.Salt) * (1f - into[off + (int)Env.Coast]);
            into[off + (int)Env.Ore] = E(Good.Iron);
            into[off + (int)Env.Vine] = E(Good.Wine);
            into[off + (int)Env.Isolation] = 0f; into[off + (int)Env.Frontier] = 0f;
            into[off + (int)Env.Nomad] = clan && St.Clan[s] != ClanKind.Hunters ? 1f : 0f;
            into[off + (int)Env.Forager] = St.Clan[s] == ClanKind.Hunters ? 1f : 0f;
        }

        float[] MeanEnv(List<int> members)
        {
            var m = new float[EnvN]; float w = 0f;
            foreach (int s in members) { float p = Math.Max(1f, Pop.Pop[s]); for (int e = 0; e < EnvN; e++) m[e] += envS[s * EnvN + e] * p; w += p; }
            if (w > 0f) for (int e = 0; e < EnvN; e++) m[e] /= w;
            return m;
        }

        (float x, float z) Centroid(List<int> members)
        {
            double x = 0, z = 0, w = 0;
            foreach (int s in members) { double p = Math.Max(1f, Pop.Pop[s]); x += St.X[s] * p; z += St.Z[s] * p; w += p; }
            return w > 0 ? ((float)(x / w), (float)(z / w)) : (0f, 0f);
        }

        // ------------------------------------------------------------------ making cultures, languages, faiths

        Culture Make(CultureGen.BirthArgs a, int family, int group, bool hidden)
        {
            a.Id = CultureList.Count; a.Seed = Seed; a.Living = CultureList;
            a.FamilyId = family; a.GroupId = group < 0 ? a.Id : group;
            var c = CultureGen.Birth(a);
            c.FamilyId = family; c.GroupId = a.GroupId; c.Hidden = hidden;
            CultureList.Add(c);
            CultureGen.Effects(c);
            return c;
        }

        static FaithInputs Inputs(Culture c)
        {
            var list = new List<int>(c.AllCustoms());
            return new FaithInputs { Axes = c.Axes, Primary = c.Primary, Secondary = c.Secondary, Env = c.Env, Life = c.Life, Burial = c.Core[(int)Slot.Burial],
                                     ComingOfAge = c.Core[(int)Slot.ComingOfAge], Customs = list, Memory = c.Memory };
        }

        Language NewProto(int family, float x, float z)
        {
            var L = LanguageGen.Proto(Languages.Count, family, Seed, x, z, Languages);
            Languages.Add(L); return L;
        }

        Language NewDaughterLanguage(Language parent, int changes, float replace, bool dialect)
        {
            var L = LanguageGen.Daughter(parent, Languages.Count, changes, replace, Seed, dialect);
            Languages.Add(L); return L;
        }

        Faith NewFaith(Culture c, Language L, Faith proto)
        {
            var inp = Inputs(c);
            var f = proto == null ? FaithGen.Make(Faiths.Count, c.FamilyId, inp, L, Seed, c.HearthX, c.HearthZ, Faiths) : FaithGen.Derive(proto, Faiths.Count, inp, L, Seed);
            f.CultureId = c.Id; f.HearthX = c.HearthX; f.HearthZ = c.HearthZ; f.Proto = c.Hidden;
            Faiths.Add(f); return f;
        }

        void NameCulture(Culture c, Language L, ref Rng rng)
        {
            var founder = LanguageGen.GivenName(L, false, c.A(Axis.Display), ref rng);
            string feature = CultureGen.EnvClassConcept[CultureGen.EnvClass(c.Env)];
            var (ph, name, gloss) = LanguageGen.Autonym(L, Themes.All[(int)c.Primary].Concept, feature, founder.ph, founder.name, ref rng);
            for (int t = 0; t < 6 && Taken(name, c); t++)
            {
                var f2 = LanguageGen.GivenName(L, rng.Chance(0.5f), c.A(Axis.Display), ref rng);
                (ph, name, gloss) = LanguageGen.Autonym(L, Themes.All[(int)c.Secondary].Concept, feature, f2.ph, f2.name, ref rng);
            }
            c.NamePh = ph; c.Name = name; c.Gloss = gloss;
            if (L.Name == null) L.Name = name;
            NameLegends(c, L);
        }

        bool Taken(string name, Culture self) { foreach (var o in CultureList) if (o != self && o.Name == name) return true; return false; }

        /// <summary>A branch's regional name: the land's word joined to the people's name, in the branch's dialect.</summary>
        void NameBranch(Culture c, Culture people, Language L, ref Rng rng)
        {
            NameLegends(c, L);
            string feature = CultureGen.EnvClassConcept[CultureGen.EnvClass(c.Env)];
            var options = new[] { feature, "high", "low", "upper", "lower", "old", Themes.All[(int)c.Secondary].Concept };
            for (int t = 0; t < 10; t++)
            {
                string q = options[rng.Int(options.Length)];
                var ph = L.Compound(L.Word(q), L.Evolve(people.NamePh), 13);
                string name = L.Spell(ph);
                bool clash = false;
                foreach (var o in CultureList) if (!o.Hidden && o.Name == name) clash = true;
                if (name.Length <= 13 && !clash && LanguageGen.Acceptable(name)) { c.NamePh = ph; c.Name = name; c.Gloss = $"{q} {people.Name}"; c.PeopleOf = people.Id; return; }
            }
            c.NamePh = L.Evolve(people.NamePh); c.Name = L.Spell(c.NamePh); c.Gloss = people.Gloss; c.PeopleOf = people.Id;
        }

        static readonly (MemoryKind kind, string a, string b, string gloss)[] LegendWords =
        {
            (MemoryKind.Famine, "hunger", "year", "the Hunger Years"), (MemoryKind.Drought, "dry", "year", "the Dry Years"), (MemoryKind.Flood, "big", "flood", "the Great Flood"),
            (MemoryKind.HardWinter, "winter", "death", "the Killing Winter"), (MemoryKind.Raided, "red", "night", "the Red Night"), (MemoryKind.RaidWon, "battle", "gift", "the Gift of Battle"),
            (MemoryKind.Epidemic, "death", "year", "the Dying Time"), (MemoryKind.Pioneering, "first", "path", "the First Walk"), (MemoryKind.Plenty, "gold", "year", "the Golden Years"),
        };

        Legend MakeLegend(Culture c, MemoryKind kind, int year, float x, float z)
        {
            foreach (var (k, a, b, gloss) in LegendWords)
            {
                if (k != kind) continue;
                var lg = new Legend { Year = year, Kind = kind, Gloss = gloss, X = x, Z = z };
                c.Legends.Add(lg);
                if (c.LanguageId >= 0) NameLegend(lg, Languages[c.LanguageId]);
                return lg;
            }
            return null;
        }

        static void NameLegend(Legend lg, Language L)
        {
            foreach (var (k, a, b, gloss) in LegendWords)
                if (k == lg.Kind) { lg.Name = L.Spell(L.Compound(L.Word(a), L.Word(b), 13)); return; }
        }

        void NameLegends(Culture c, Language L) { foreach (var lg in c.Legends) if (lg.Name == null) NameLegend(lg, L); }

        void Year1Legends(Culture c, int year, ref Rng rng)
        {
            var w = new float[12];
            w[(int)MemoryKind.Famine] = 0.3f + c.Env[(int)Env.CropRisk]; w[(int)MemoryKind.Drought] = 0.1f + c.Env[(int)Env.Arid] + 0.5f * c.Env[(int)Env.CropRisk];
            w[(int)MemoryKind.Flood] = 0.6f * (c.Env[(int)Env.River] + c.Env[(int)Env.Floodplain]); w[(int)MemoryKind.HardWinter] = c.Env[(int)Env.Cold];
            w[(int)MemoryKind.Raided] = 0.2f + c.Env[(int)Env.Frontier]; w[(int)MemoryKind.Epidemic] = 0.2f + c.Env[(int)Env.WarmWet];
            w[(int)MemoryKind.Pioneering] = 0.3f; w[(int)MemoryKind.RaidWon] = 0.1f + 0.3f * Math.Max(0f, c.A(Axis.Martial));
            int n = 2 + rng.Int(4);
            for (int i = 0; i < n; i++)
            {
                float sum = 0f; foreach (var x in w) sum += x;
                float r = rng.Float() * sum; int k = 0;
                for (; k < 11; k++) { r -= w[k]; if (r <= 0f) break; }
                MakeLegend(c, (MemoryKind)k, year - 40 - rng.Int(600), c.HearthX, c.HearthZ);
                c.Memory[k] = Math.Min(1f, c.Memory[k] + 0.25f);
                w[k] = 0f;
            }
            c.Legends.Sort((a, b) => a.Year.CompareTo(b.Year));
        }

        // ------------------------------------------------------------------ Year 1 (culture.md §2.7)

        /// <summary>After Year-1 placement: peoples, branches, pockets and clans; their languages, faiths, legends and names.</summary>
        public void SeedCultures(List<WorldStart.Core> cores, long day)
        {
            EnsureCultureArrays();
            int year = YearOf(day);
            var rng = new Rng(Seed, Stream.Culture, 0, 0);
            for (int s = 0; s < St.Count; s++) EnvOf(s, envS, s * EnvN);
            int nc = cores.Count;
            var groups = new SortedDictionary<int, List<int>>(); var clans = new List<int>();
            for (int s = 0; s < St.Count; s++)
            {
                if (!St.Alive[s]) continue;
                if (St.Clan[s] != ClanKind.None) { clans.Add(s); continue; }
                int g = St.Culture[s];
                if (!groups.TryGetValue(g, out var list)) groups[g] = list = new List<int>();
                list.Add(s);
            }
            // frontier and isolation of each group (other groups within 100 / 300 km, clans within 150 km)
            var gcent = new Dictionary<int, (float x, float z)>();
            foreach (var kv in groups) gcent[kv.Key] = Centroid(kv.Value);
            float[] GroupEnv(int g)
            {
                var env = MeanEnv(groups[g]); var (x, z) = gcent[g];
                bool iso = true, front = false;
                foreach (var kv in gcent) { if (kv.Key == g) continue; float dx = kv.Value.x - x, dz = kv.Value.z - z, d2 = dx * dx + dz * dz; if (d2 < 300f * 300f) iso = false; if (d2 < 100f * 100f) front = true; }
                foreach (int cl in clans) { float dx = St.X[cl] - x, dz = St.Z[cl] - z; if (dx * dx + dz * dz < 150f * 150f) front = true; }
                env[(int)Env.Isolation] = iso ? 1f : 0f; env[(int)Env.Frontier] = front ? 1f : 0f;
                return env;
            }
            var assign = new int[St.Count]; for (int i = 0; i < assign.Length; i++) assign[i] = -1;
            var familyProto = new Dictionary<int, (Culture root, Language lang, Faith faith, float hue)>();
            var coreBranchOf = new List<(int s, int culture)>();   // every core village and its branch, for pockets nearby

            // ---- dense cores: one people of 2–5 regional branches under a hidden family root
            for (int gi = 0; gi < nc; gi++)
            {
                if (!groups.TryGetValue(gi, out var members) || members.Count == 0) continue;
                int fam = families++;
                float hue = (0.08f + fam * 0.61803f) % 1f;
                var env = GroupEnv(gi); var (cx, cz) = gcent[gi];
                var root = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1Root, Env = env, Life = Lifestyle.Sedentary, Sigma = 0.40f, X = cx, Z = cz }, fam, -1, true);
                Year1Legends(root, year, ref rng);
                var proto = NewProto(fam, cx, cz); root.LanguageId = proto.Id;
                var protoFaith = NewFaith(root, proto, null); root.FaithId = protoFaith.Id;
                familyProto[fam] = (root, proto, protoFaith, hue);
                // the people's own tongue (a daughter of the proto-language: 300–800 years of change) and folk faith
                var peopleLang = NewDaughterLanguage(proto, 3 + rng.Int(6), rng.Range(0.05f, 0.10f), false);
                var peopleFaith = NewFaith(root, peopleLang, protoFaith);
                NameCulture(root, peopleLang, ref rng);              // the hidden root carries the people's shared name
                peopleLang.Name = root.Name;
                // branches by k-means on position
                int k = Math.Max(2, Math.Min(5, (int)Math.Round(members.Count / 50f)));
                var cluster = KMeans(members, k, ref rng);
                for (int b = 0; b < k; b++)
                {
                    var part = new List<int>(); for (int i = 0; i < members.Count; i++) if (cluster[i] == b) part.Add(members[i]);
                    if (part.Count == 0) continue;
                    var benv = MeanEnv(part); benv[(int)Env.Isolation] = env[(int)Env.Isolation]; benv[(int)Env.Frontier] = env[(int)Env.Frontier];
                    var (bx, bz) = Centroid(part);
                    var br = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1, Parent = root, Env = benv, Life = Lifestyle.Sedentary, Sigma = 0.10f, X = bx, Z = bz, Branch = true, Memory = root.Memory }, fam, root.Id, false);
                    foreach (var lg in root.Legends) br.Legends.Add(lg);
                    var dial = NewDaughterLanguage(peopleLang, 1, 0.01f, true);
                    br.LanguageId = dial.Id; br.FaithId = peopleFaith.Id;
                    var r2 = new Rng(Seed, Stream.Culture, br.Id, 1);
                    NameBranch(br, root, dial, ref r2);
                    dial.Name = br.Name;
                    CultureGen.Style(br, hue, 0.03f, ref r2);
                    foreach (int s in part) { assign[s] = br.Id; coreBranchOf.Add((s, br.Id)); }
                }
            }

            // ---- pockets: join a branch within 120 km; within 300 km of a core a daughter people of its family; else families of their own
            var far = new List<int>();
            foreach (var kv in groups)
            {
                if (kv.Key < nc) continue;
                var (px, pz) = gcent[kv.Key];
                int bestS = -1; float bd = float.MaxValue;
                foreach (var (s, cul) in coreBranchOf) { float dx = St.X[s] - px, dz = St.Z[s] - pz, d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; bestS = s; } }
                float dist = (float)Math.Sqrt(bd);
                if (bestS >= 0 && dist <= 120f) { foreach (int s in kv.Value) assign[s] = assign[bestS]; continue; }
                if (bestS >= 0 && dist <= 300f)
                {
                    var near = CultureList[assign[bestS]];
                    var (root, proto, pfaith, hue) = familyProto[near.FamilyId];
                    var c = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1, Parent = root, Env = GroupEnv(kv.Key), Life = Lifestyle.Sedentary, Sigma = 0.20f, X = px, Z = pz, Sibling = true }, near.FamilyId, -1, false);
                    Year1Legends(c, year, ref rng);
                    var L = NewDaughterLanguage(proto, 3 + rng.Int(6), rng.Range(0.05f, 0.10f), false);
                    c.LanguageId = L.Id; c.FaithId = NewFaith(c, L, pfaith).Id;
                    NameCulture(c, L, ref rng); L.Name = c.Name;
                    CultureGen.Style(c, hue, 0.07f, ref rng);
                    foreach (int s in kv.Value) assign[s] = c.Id;
                    continue;
                }
                far.Add(kv.Key);
            }
            // far pockets within 150 km of each other share a family
            var famOf = new Dictionary<int, int>();
            foreach (int g in far)
            {
                if (famOf.ContainsKey(g)) continue;
                var queue = new Queue<int>(); queue.Enqueue(g); famOf[g] = g;
                var comp = new List<int>();
                while (queue.Count > 0)
                {
                    int a = queue.Dequeue(); comp.Add(a);
                    foreach (int o in far)
                    {
                        if (famOf.ContainsKey(o)) continue;
                        float dx = gcent[o].x - gcent[a].x, dz = gcent[o].z - gcent[a].z;
                        if (dx * dx + dz * dz <= 150f * 150f) { famOf[o] = g; queue.Enqueue(o); }
                    }
                }
                int fam = families++; float hue = (0.08f + fam * 0.61803f) % 1f;
                if (comp.Count == 1)
                {
                    var (px, pz) = gcent[g];
                    var c = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1Root, Env = GroupEnv(g), Life = Lifestyle.Sedentary, Sigma = 0.40f, X = px, Z = pz }, fam, -1, false);
                    Year1Legends(c, year, ref rng);
                    var L = NewProto(fam, px, pz); c.LanguageId = L.Id; c.FaithId = NewFaith(c, L, null).Id;
                    NameCulture(c, L, ref rng); L.Name = c.Name;
                    CultureGen.Style(c, hue, 0.02f, ref rng);
                    foreach (int s in groups[g]) assign[s] = c.Id;
                }
                else
                {
                    var all = new List<int>(); foreach (int a in comp) all.AddRange(groups[a]);
                    var (rx, rz) = Centroid(all);
                    var renv = MeanEnv(all);
                    var root = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1Root, Env = renv, Life = Lifestyle.Sedentary, Sigma = 0.40f, X = rx, Z = rz }, fam, -1, true);
                    Year1Legends(root, year, ref rng);
                    var proto = NewProto(fam, rx, rz); root.LanguageId = proto.Id;
                    var pfaith = NewFaith(root, proto, null); root.FaithId = pfaith.Id;
                    foreach (int a in comp)
                    {
                        var (px, pz) = gcent[a];
                        var c = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1, Parent = root, Env = GroupEnv(a), Life = Lifestyle.Sedentary, Sigma = 0.20f, X = px, Z = pz, Sibling = true, Memory = root.Memory }, fam, -1, false);
                        foreach (var lg in root.Legends) c.Legends.Add(lg);
                        var L = NewDaughterLanguage(proto, 3 + rng.Int(6), rng.Range(0.05f, 0.10f), false);
                        c.LanguageId = L.Id; c.FaithId = NewFaith(c, L, pfaith).Id;
                        NameCulture(c, L, ref rng); L.Name = c.Name;
                        CultureGen.Style(c, hue, 0.07f, ref rng);
                        foreach (int s in groups[a]) assign[s] = c.Id;
                    }
                }
            }

            // ---- nomad clans: clans of one kind within 700 km share a family; each clan is its own culture
            var clanFam = new Dictionary<int, int>();
            foreach (int cl in clans)
            {
                if (clanFam.ContainsKey(cl)) continue;
                var comp = new List<int> { cl }; clanFam[cl] = cl;
                foreach (int o in clans)
                {
                    if (clanFam.ContainsKey(o) || St.Clan[o] != St.Clan[cl]) continue;
                    float dx = St.X[o] - St.X[cl], dz = St.Z[o] - St.Z[cl];
                    if (dx * dx + dz * dz <= 700f * 700f) { clanFam[o] = cl; comp.Add(o); }
                }
                int fam = families++; float hue = (0.08f + fam * 0.61803f) % 1f;
                var life = St.Clan[cl] == ClanKind.Hunters ? Lifestyle.ForagerBand : Lifestyle.PastoralNomad;
                Culture root = null; Language proto = null; Faith pfaith = null;
                if (comp.Count > 1)
                {
                    var (rx, rz) = Centroid(comp);
                    root = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.Year1Root, Env = MeanEnv(comp), Life = life, Sigma = 0.40f, X = rx, Z = rz }, fam, -1, true);
                    Year1Legends(root, year, ref rng);
                    proto = NewProto(fam, rx, rz); root.LanguageId = proto.Id;
                    pfaith = NewFaith(root, proto, null); root.FaithId = pfaith.Id;
                }
                foreach (int s in comp)
                {
                    var one = new List<int> { s };
                    var c = Make(new CultureGen.BirthArgs { Year = year, Origin = root == null ? CultureOrigin.Year1Root : CultureOrigin.Year1, Parent = root, Env = MeanEnv(one), Life = life, Sigma = 0.35f, X = St.X[s], Z = St.Z[s], Sibling = root != null, Memory = root?.Memory }, fam, -1, false);
                    if (root != null) foreach (var lg in root.Legends) c.Legends.Add(lg); else Year1Legends(c, year, ref rng);
                    var L = root == null ? NewProto(fam, St.X[s], St.Z[s]) : NewDaughterLanguage(proto, 3 + rng.Int(6), rng.Range(0.05f, 0.10f), false);
                    c.LanguageId = L.Id; c.FaithId = NewFaith(c, L, pfaith).Id;
                    NameCulture(c, L, ref rng); L.Name = c.Name;
                    CultureGen.Style(c, hue, 0.06f, ref rng);
                    assign[s] = c.Id;
                }
            }

            // ---- settle every place into its culture, then name it in its people's tongue
            for (int s = 0; s < St.Count; s++)
            {
                int c = assign[s];
                if (c < 0) { c = NearestCulture(St.X[s], St.Z[s], assign); if (c < 0) c = 0; }
                St.Culture[s] = (ushort)c; St.Faith[s] = (ushort)Math.Max(0, CultureList[c].FaithId);
                var r = new Rng(Seed, Stream.CultureDrift, s, 0);
                for (int a = 0; a < 16; a++) dev[s * 16 + a] = 0.02f * r.Normal();
            }
            CulturesReady = true;
            for (int s = 0; s < St.Count; s++)
            {
                if (St.Clan[s] != ClanKind.None) NameClan(s, ref rng); else NamePlace(s, -1);
            }
            Aggregate(year);
            foreach (var c in CultureList) CultureGen.Effects(c);
            foreach (var L in Languages) L.Speakers = 0;
            foreach (var c in CultureList) if (!c.Hidden && c.LanguageId >= 0) Languages[c.LanguageId].Speakers++;
            for (int s = 0; s < St.Count; s++) Pop.Sanitation[s] += CE(s).Sanitation;
        }

        int NearestCulture(float x, float z, int[] assign)
        {
            int best = -1; float bd = float.MaxValue;
            for (int s = 0; s < St.Count; s++) { if (assign[s] < 0) continue; float dx = St.X[s] - x, dz = St.Z[s] - z, d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; best = assign[s]; } }
            return best;
        }

        int[] KMeans(List<int> members, int k, ref Rng rng)
        {
            int n = members.Count; var lab = new int[n];
            var cx = new float[k]; var cz = new float[k];
            // k-means++ seeding
            int first = rng.Int(n); cx[0] = St.X[members[first]]; cz[0] = St.Z[members[first]];
            var d2 = new float[n];
            for (int c = 1; c < k; c++)
            {
                float sum = 0f;
                for (int i = 0; i < n; i++)
                {
                    float best = float.MaxValue;
                    for (int j = 0; j < c; j++) { float dx = St.X[members[i]] - cx[j], dz = St.Z[members[i]] - cz[j]; best = Math.Min(best, dx * dx + dz * dz); }
                    d2[i] = best; sum += best;
                }
                float r = rng.Float() * sum; int pick = n - 1;
                for (int i = 0; i < n; i++) { r -= d2[i]; if (r <= 0f) { pick = i; break; } }
                cx[c] = St.X[members[pick]]; cz[c] = St.Z[members[pick]];
            }
            for (int it = 0; it < 12; it++)
            {
                for (int i = 0; i < n; i++)
                {
                    float best = float.MaxValue;
                    for (int j = 0; j < k; j++) { float dx = St.X[members[i]] - cx[j], dz = St.Z[members[i]] - cz[j], dd = dx * dx + dz * dz; if (dd < best) { best = dd; lab[i] = j; } }
                }
                var sx = new float[k]; var sz = new float[k]; var cnt = new int[k];
                for (int i = 0; i < n; i++) { sx[lab[i]] += St.X[members[i]]; sz[lab[i]] += St.Z[members[i]]; cnt[lab[i]]++; }
                for (int j = 0; j < k; j++) if (cnt[j] > 0) { cx[j] = sx[j] / cnt[j]; cz[j] = sz[j] / cnt[j]; }
            }
            return lab;
        }

        // ------------------------------------------------------------------ names of places and clans (language.md §4.2)

        void NamePlace(int s, int mother)
        {
            var c = CultureOf(s); if (c == null) return;
            var L = Languages[c.LanguageId];
            var rng = new Rng(Seed, Stream.Names, s, 1);
            var f = Sites.Flags[St.Cell[s]];
            float E(Env e) => envS[s * EnvN + (int)e];
            var site = new List<string>();
            if ((f & SiteFlags.Navigable) != 0) { site.Add("river"); site.Add("ford"); }
            else if ((f & SiteFlags.River) != 0) { site.Add("ford"); site.Add("river"); }
            if ((f & SiteFlags.SeaNear) != 0) { site.Add("shore"); site.Add("harbour"); }
            if ((f & SiteFlags.LakeNear) != 0) site.Add("shore");
            if ((f & SiteFlags.Fresh) != 0) { site.Add("spring"); site.Add("well"); }
            if (E(Env.Mountain) > 0.3f) { site.Add("hill"); site.Add("valley"); site.Add("pass"); }
            if (E(Env.Forest) > 0.6f) site.Add("wood");
            if ((f & SiteFlags.Floodplain) != 0) site.Add("marsh");
            if (E(Env.Arid) > 0.5f) site.Add("sand");
            site.Add("field"); site.Add("home"); site.Add("hill");
            var qual = new List<string> { "old", "big", "high", "low", "white", "red", "black", "green", "long", "bright", "cold", "warm", "sweet" };
            if (E(Env.Arid) > 0.4f) qual.Add("dry");
            if (E(Env.Mountain) > 0.3f) qual.Add("stone");
            if (E(Env.SaltFlats) > 0.2f || E(Env.Coast) > 0.5f) qual.Add("salt");
            if ((f & (SiteFlags.Fresh | SiteFlags.River)) != 0) qual.Add("deep");
            var animals = new List<string> { "eagle" };
            if (E(Env.Pastoral) > 0.3f || c.Life == Lifestyle.PastoralNomad) { animals.Add("cattle"); animals.Add("sheep"); animals.Add("goat"); }
            if (E(Env.Horses) > 0.3f) animals.Add("horse");
            if (E(Env.Forest) > 0.4f) { animals.Add("deer"); animals.Add("bear"); animals.Add("wolf"); animals.Add("tree"); }
            if (E(Env.Coast) > 0.5f || E(Env.River) > 0.4f) { animals.Add("fish"); animals.Add("reed"); }
            if (c.Sil != Silhouette.Tent && E(Env.Forest) < 0.6f) animals.Add("pig");
            var founder = LanguageGen.GivenName(L, rng.Chance(0.2f + 0.3f * Math.Max(0f, -c.A(Axis.Gender))), c.A(Axis.Display), ref rng);
            byte[] mph = null; string mname = null; bool sameRiver = false;
            if (mother >= 0 && St.NamePh[mother] != null)
            {
                float dx = St.X[mother] - St.X[s], dz = St.Z[mother] - St.Z[s];
                if (dx * dx + dz * dz <= 30f * 30f) { mph = St.NamePh[mother]; mname = St.Name[mother]; sameRiver = (f & SiteFlags.River) != 0 && (Sites.Flags[St.Cell[mother]] & SiteFlags.River) != 0; }
            }
            var ctx = new LanguageGen.PlaceCtx
            {
                SiteWords = site.ToArray(), Qualities = qual.ToArray(), Animals = animals.ToArray(),
                ThemeConcept = Themes.All[(int)(rng.Chance(0.65f) ? c.Primary : c.Secondary)].Concept,
                Founder = founder.ph, FounderName = founder.name, Mother = mph, MotherName = mname, SameRiver = sameRiver,
                Hierarchy = c.A(Axis.Hierarchy), Kinship = c.A(Axis.Kinship), Piety = c.A(Axis.Piety),
                Taken = name => NameFree(s, name)
            };
            var (ph, nm, gloss) = LanguageGen.PlaceName(L, ctx, ref rng);
            St.NamePh[s] = ph; St.Name[s] = nm; St.NameGloss[s] = gloss;
        }

        /// <summary>No duplicate within 150 km; within 30 km names must differ by at least two letters (language.md §3.3).</summary>
        bool NameFree(int s, string name)
        {
            Index.Within(St, St.X[s], St.Z[s], 150f, cNear);
            foreach (int j in cNear)
            {
                if (j == s || St.Name[j] == null || St.Name[j].Length == 0) continue;
                if (St.Name[j] == name) return false;
                float dx = St.X[j] - St.X[s], dz = St.Z[j] - St.Z[s];
                if (dx * dx + dz * dz <= 30f * 30f && Math.Abs(St.Name[j].Length - name.Length) <= 1 && LanguageGen.EditDistance(St.Name[j], name) < 2) return false;
            }
            return true;
        }

        void NameClan(int s, ref Rng rng)
        {
            var c = CultureOf(s); if (c == null) return;
            var L = Languages[c.LanguageId];
            var r = new Rng(Seed, Stream.Names, s, 2);
            for (int t = 0; t < 8; t++)
            {
                var founder = LanguageGen.GivenName(L, false, c.A(Axis.Display), ref r);
                var ph = L.PeopleOf(founder.ph);
                string nm = L.Spell(ph);
                if (nm.Length >= 4 && nm.Length <= 12 && LanguageGen.Acceptable(nm))
                {
                    St.NamePh[s] = ph; St.Name[s] = nm; St.NameGloss[s] = $"{founder.name}'s people";
                    return;
                }
            }
            St.NamePh[s] = c.NamePh; St.Name[s] = c.Name; St.NameGloss[s] = c.Gloss;
        }

        // ------------------------------------------------------------------ new places, clans and settling

        /// <summary>A daughter village: the mother's culture and faith, her values with a founders' jitter, a name in her tongue.</summary>
        void InheritCulture(int d, int mother, int year)
        {
            if (!CulturesReady) return;
            EnsureCultureArrays();
            EnvOf(d, envS, d * EnvN);
            St.Culture[d] = St.Culture[mother]; St.Faith[d] = St.Faith[mother];
            var r = new Rng(Seed, Stream.CultureDrift, d, year);
            float jit = 0.02f * (float)Math.Sqrt(10f / Math.Max(3f, Pop.Households[d] > 0 ? Pop.Households[d] : 5f));
            for (int a = 0; a < 16; a++) dev[d * 16 + a] = dev[mother * 16 + a] + jit * r.Normal();
            St.SepYears[d] = St.SepYears[mother];
            NamePlace(d, mother);
            Pop.Sanitation[d] += CE(d).Sanitation;
        }

        /// <summary>A clan that appears on open land after Year 1 (founding.md §8.5): a new people of its own.</summary>
        int NewClanCulture(float x, float z, ClanKind kind, int year)
        {
            int fam = families++; float hue = (0.08f + fam * 0.61803f) % 1f;
            var env = new float[EnvN];
            int k = Sites.InBounds(x, z) ? Sites.WeatherCellOf(Sites.Cell(x, z)) : -1;
            env[(int)Env.Open] = 1f; env[(int)Env.Pastoral] = pastoral != null && k >= 0 && k < pastoral.Length ? pastoral[k] : 0.6f;
            env[(int)Env.Nomad] = kind == ClanKind.Hunters ? 0f : 1f; env[(int)Env.Forager] = kind == ClanKind.Hunters ? 1f : 0f;
            if (k >= 0) { env[(int)Env.Horses] = Res.Get(Good.Horses, k); env[(int)Env.Cold] = Math.Max(0f, Math.Min(1f, (8f - (Weather.TSea[k] - 0.0065f * Weather.Elev[k])) / 10f)); env[(int)Env.Arid] = Smooth(0.8f, 2f, Weather.Aridity[k]); env[(int)Env.Forest] = Res.Get(Good.Timber, k); }
            var life = kind == ClanKind.Hunters ? Lifestyle.ForagerBand : Lifestyle.PastoralNomad;
            var c = Make(new CultureGen.BirthArgs { Year = year, Origin = CultureOrigin.NomadEmergence, Env = env, Life = life, Sigma = 0.35f, X = x, Z = z }, fam, -1, false);
            var rng = new Rng(Seed, Stream.Culture, c.Id, 5);
            Year1Legends(c, year, ref rng);
            var L = NewProto(fam, x, z); c.LanguageId = L.Id; c.FaithId = NewFaith(c, L, null).Id; L.Speakers = 1;
            NameCulture(c, L, ref rng); L.Name = c.Name;
            CultureGen.Style(c, hue, 0.05f, ref rng);
            CultureGen.Effects(c);
            return c.Id;
        }

        void ClanCreated(int s, int year)
        {
            if (!CulturesReady) return;
            EnsureCultureArrays();
            EnvOf(s, envS, s * EnvN);
            var c = CultureOf(s); if (c == null) return;
            St.Faith[s] = (ushort)Math.Max(0, c.FaithId);
            var r = new Rng(Seed, Stream.Names, s, 3);
            NameClan(s, ref r);
        }

        void ClanSettled(int s, int year)
        {
            if (!CulturesReady) return;
            EnvOf(s, envS, s * EnvN);
            var L = LanguageOf(s); if (L == null || St.NamePh[s] == null) return;
            string clan = St.Name[s];
            var ph = L.Compound(St.NamePh[s], L.Word("home"), 13);
            St.NamePh[s] = ph; St.Name[s] = L.Spell(ph); St.NameGloss[s] = $"home of the {clan} clan";
            dev[s * 16 + (int)Axis.Mobility] -= 0.15f;
        }

        // ------------------------------------------------------------------ yearly drift (culture.md §3.2)

        void CultureYear(int s, int year)
        {
            var c = CultureOf(s); if (c == null || c.Hidden) return;
            EnsureCultureArrays();
            int o = s * 16;
            float x = St.X[s], z = St.Z[s];
            // shared noise at three scales (province 256 km, region 64 km, place)
            var rp = new Rng(Seed, Stream.CultureDrift, c.Id * 100003L + (int)(x / 256f) * 1009 + (int)(z / 256f), year);
            var rr = new Rng(Seed, Stream.CultureDrift, c.Id * 100003L + 50000 + (int)(x / 64f) * 1009 + (int)(z / 64f), year);
            var rl = new Rng(Seed, Stream.CultureDrift, s, year * 3L + 1);
            // contact with same-culture neighbours within ~3 days
            float wsum = 0f; var pullN = new float[16];
            if (St.Clan[s] == ClanKind.None)
            {
                Index.Within(St, x, z, 60f, cNear);
                int used = 0;
                foreach (int j in cNear)
                {
                    if (j == s || St.Culture[j] != St.Culture[s] || used >= 12) continue;
                    float dx = St.X[j] - x, dz = St.Z[j] - z, days = (float)Math.Sqrt(dx * dx + dz * dz) / 22f;
                    float w = Pop.Pop[j] * (float)Math.Exp(-days);
                    for (int a = 0; a < 16; a++) pullN[a] += w * (dev[j * 16 + a] - dev[o + a]);
                    wsum += w; used++;
                }
            }
            // the heartland's pull
            float cdx = c.CentreX - x, cdz = c.CentreZ - z;
            float daysC = (float)Math.Sqrt(cdx * cdx + cdz * cdz) / 22f * (St.Clan[s] != ClanKind.None ? 0.5f : 1.2f);
            float reach = (float)Math.Exp(-daysC / 5f);
            var envPullS = new float[16]; var envPullC = new float[16];
            var envLocal = new float[EnvN]; Array.Copy(envS, s * EnvN, envLocal, 0, EnvN);
            CultureGen.EnvPull(envLocal, envPullS); CultureGen.EnvPull(c.Env, envPullC);
            var minor = St.MinorCulture[s] < CultureList.Count && St.MinorShare[s] >= 0.2f ? CultureList[St.MinorCulture[s]] : null;
            var faith = FaithOfPlace(s);
            for (int a = 0; a < 16; a++)
            {
                float d = dev[o + a];
                d += 0.018f * rp.Normal() + 0.008f * rr.Normal() + 0.006f * rl.Normal();
                if (wsum > 0f) d += 0.3f * pullN[a] / wsum;
                d -= 0.02f * reach * d;
                d += 0.003f * (envPullS[a] - envPullC[a] - d);
                if (minor != null) d += 0.01f * St.MinorShare[s] * (minor.Axes[a] - c.Axes[a] - d);
                if (faith != null) d += 0.002f * (faith.Axes[a] - c.Axes[a] - d);
                dev[o + a] = Math.Max(-0.95f - c.Axes[a], Math.Min(0.95f - c.Axes[a], d));
            }
            // years apart from the heartland
            if (reach < 0.25f) St.SepYears[s] = (ushort)Math.Min(ushort.MaxValue, St.SepYears[s] + 1);
            else if (reach >= 0.5f) St.SepYears[s] = (ushort)Math.Max(0, St.SepYears[s] - 2);
            // a minority fades or takes over (§3.5)
            if (St.MinorCulture[s] < CultureList.Count)
            {
                var m = CultureList[St.MinorCulture[s]];
                float sh = St.MinorShare[s];
                float size = sh < 0.1f ? 1.5f : sh <= 0.3f ? 1f : 0.5f;
                float urban = St.Tier[s] == Tier.City ? 1.6f : St.Tier[s] == Tier.Town ? 1.3f : 1f;
                float resist = Math.Max(0.3f, 1f - 0.4f * Math.Max(0f, m.A(Axis.Tradition)) - (m.Has("cousins") || m.Has("inRank") ? 0.3f : 0f));
                float sim = CultureGen.Similarity(c, m) * (c.GroupId == m.GroupId ? 1f : 0.85f) + (c.GroupId == m.GroupId ? 0.3f : 0f);
                float rate = 0.025f * (1f + 0.5f * c.A(Axis.Openness)) * (0.5f + 0.5f * Math.Min(1f, sim)) * size * urban * resist * (c.GroupId == m.GroupId ? 2f : 1f);
                St.MinorShare[s] = sh * (1f - Math.Max(0f, Math.Min(0.5f, rate)));
                if (St.MinorShare[s] > 0.5f) { if (++St.MinorYears[s] >= 10) Flip(s, year); }
                else St.MinorYears[s] = 0;
                if (St.MinorShare[s] < 0.01f) { St.MinorCulture[s] = ushort.MaxValue; St.MinorShare[s] = 0f; }
            }
            // the shrine's reserve slowly spoils
            St.TempleKg[s] *= 0.9f;
        }

        void Flip(int s, int year)
        {
            ushort main = St.Culture[s], minor = St.MinorCulture[s];
            float share = St.MinorShare[s];
            St.Culture[s] = minor; St.MinorCulture[s] = main; St.MinorShare[s] = 1f - share; St.MinorYears[s] = 0;
            var c = CultureList[minor];
            St.Faith[s] = (ushort)Math.Max(0, c.FaithId);
            for (int a = 0; a < 16; a++) dev[s * 16 + a] = 0f;
            Version++;
            if (St.Tier[s] >= Tier.Town) Log(year, $"{St.Name[s]} has become a town of the {PeopleName(c)}", s, 3);
        }

        /// <summary>Migrants or refugees arriving at dst from src (population.md flows): they bring src's culture (§3.5).</summary>
        void OnArrival(int dst, int src, float people)
        {
            if (!CulturesReady || people <= 0f || dst < 0 || src < 0) return;
            float pop = Math.Max(1f, Pop.Pop[dst]), before = Math.Max(0f, pop - people);
            ushort from = St.Culture[src];
            if (from == St.Culture[dst])
            {
                if (St.MinorCulture[dst] != ushort.MaxValue) St.MinorShare[dst] = St.MinorShare[dst] * before / pop;
                return;
            }
            if (from == St.MinorCulture[dst]) { St.MinorShare[dst] = (St.MinorShare[dst] * before + people) / pop; return; }
            float current = St.MinorCulture[dst] != ushort.MaxValue ? St.MinorShare[dst] * before : 0f;
            if (people >= current) { St.MinorCulture[dst] = from; St.MinorShare[dst] = people / pop; St.MinorYears[dst] = 0; }
            else St.MinorShare[dst] = St.MinorShare[dst] * before / pop;
        }

        // ------------------------------------------------------------------ events (§2.6)

        void CultureEvent(int s, MemoryKind kind, float severity, int year)
        {
            var c = CultureOf(s); if (c == null || c.Hidden) return;
            int o = s * 16;
            void N(Axis a, float v) => dev[o + (int)a] += v * severity;
            switch (kind)
            {
                case MemoryKind.Famine: N(Axis.Collective, 0.04f); N(Axis.Tightness, 0.03f); N(Axis.Display, -0.03f); N(Axis.Piety, 0.02f); break;
                case MemoryKind.Epidemic: N(Axis.Tightness, 0.04f); N(Axis.Openness, -0.04f); N(Axis.Piety, 0.03f); break;
                case MemoryKind.Drought: N(Axis.Collective, 0.03f); N(Axis.Piety, 0.02f); break;
                case MemoryKind.Raided: N(Axis.Martial, 0.04f); N(Axis.Openness, -0.04f); N(Axis.Tightness, 0.02f); N(Axis.Hierarchy, 0.02f); break;
                case MemoryKind.RaidWon: N(Axis.Martial, 0.03f); N(Axis.Honour, 0.02f); N(Axis.Display, 0.02f); break;
                case MemoryKind.Pioneering: N(Axis.Mobility, 0.03f); N(Axis.Hierarchy, -0.02f); N(Axis.Tradition, -0.02f); break;
            }
            // the people remember in proportion to how many of them lived through it
            float share = Math.Min(1f, Pop.Pop[s] / Math.Max(500f, c.Population));
            c.Memory[(int)kind] = Math.Min(1f, c.Memory[(int)kind] + severity * share);
            if (severity >= 0.8f && c.Population >= 1000)
            {
                foreach (var lg in c.Legends) if (lg.Kind == kind && year - lg.Year < 60) return;
                var l = MakeLegend(c, kind, year, St.X[s], St.Z[s]);
                if (l != null) Log(year, $"The {PeopleName(c)} will remember these years as {l.Name}, {l.Gloss.ToLowerInvariant()}", s, 7);
            }
        }

        public string PeopleName(Culture c) => c.PeopleOf >= 0 && c.PeopleOf < CultureList.Count ? c.Name : c.Name;

        // ------------------------------------------------------------------ the culture pass (yearly aggregates; every decade per culture)

        List<List<int>> members = new List<List<int>>();

        void Aggregate(int year)
        {
            while (members.Count < CultureList.Count) members.Add(new List<int>());
            foreach (var m in members) m.Clear();
            for (int s = 0; s < St.Count; s++) if (St.Alive[s] && St.Culture[s] < CultureList.Count) members[St.Culture[s]].Add(s);
            for (int i = 0; i < CultureList.Count; i++)
            {
                var c = CultureList[i]; var m = members[i];
                if (c.Hidden) continue;
                double pop = 0, urb = 0; int centre = -1; float big = 0f;
                foreach (int s in m) { pop += Pop.Pop[s]; if (St.Tier[s] >= Tier.Town) { urb += Pop.Pop[s]; if (Pop.Pop[s] > big) { big = Pop.Pop[s]; centre = s; } } }
                c.Population = (int)pop; c.UrbanPop = (float)urb; c.Settlements = m.Count;
                if (m.Count == 0) continue;
                var (cx, cz) = Centroid(m);
                if (centre < 0)
                {
                    float bd = float.MaxValue;
                    foreach (int s in m) { float dx = St.X[s] - cx, dz = St.Z[s] - cz, d2 = dx * dx + dz * dz; if (d2 < bd) { bd = d2; centre = s; } }
                }
                c.Centre = centre; c.CentreX = St.X[centre]; c.CentreZ = St.Z[centre];
            }
        }

        void CulturesYear(int year)
        {
            if (!CulturesReady) return;
            Aggregate(year);
            int n = CultureList.Count;
            for (int i = 0; i < n; i++)
            {
                var c = CultureList[i];
                if (c.Hidden || c.Dead || (i % 10) != (year % 10)) continue;
                var m = members[i];
                if (m.Count == 0)
                {
                    c.Dead = true; c.DeathYear = year;
                    if (c.Population == 0 && c.BirthYear < year - 20) Log(year, $"The last of the {c.Name} are gone; their name lives on in other peoples' places", -1, 3);
                    continue;
                }
                // re-centre values: the culture is its people's average
                var mean = new float[16]; double w = 0;
                foreach (int s in m) { float p = Math.Max(1f, Pop.Pop[s]); for (int a = 0; a < 16; a++) mean[a] += p * dev[s * 16 + a]; w += p; }
                for (int a = 0; a < 16; a++)
                {
                    mean[a] /= (float)w;
                    c.Axes[a] = Math.Max(-0.95f, Math.Min(0.95f, c.Axes[a] + mean[a]));
                }
                foreach (int s in m) for (int a = 0; a < 16; a++) dev[s * 16 + a] -= mean[a];
                var env = MeanEnv(m); for (int e = 0; e < EnvN; e++) if (e != (int)Env.Isolation && e != (int)Env.Frontier) c.Env[e] = env[e];
                for (int k = 0; k < 12; k++) c.Memory[k] *= 0.917f;           // half-life 80 years
                MemoryCustoms(c, year);
                if (year - c.LastSplitYear >= 10) TrySplit(c, m, year);
                CultureGen.Effects(c);
            }
            // adherents
            foreach (var f in Faiths) f.Adherents = 0;
            for (int s = 0; s < St.Count; s++) if (St.Alive[s] && St.Faith[s] < Faiths.Count) Faiths[St.Faith[s]].Adherents += (int)Pop.Pop[s];
        }

        /// <summary>Memory opens customs (§3.7 step 2): strong memories bring their customs at 15 % a decade; at most one core change.</summary>
        void MemoryCustoms(Culture c, int year)
        {
            var rng = new Rng(Seed, Stream.Culture, c.Id, year);
            var g = CultureGen.Ctx(c);
            bool coreChanged = false; int flavourChanged = 0;
            for (int k = 0; k < 12; k++)
            {
                if (c.Memory[k] < 0.5f) continue;
                foreach (var d in CustomTable.All)
                {
                    if (d.Memory != (MemoryKind)k || c.Has(d.Key) || !rng.Chance(0.12f)) continue;
                    if (CultureGen.Weight(d, c, g, null, null) <= 0f) continue;
                    bool core = (int)d.Slot < CustomTable.CoreSlots;
                    if (core)
                    {
                        if (coreChanged) continue;
                        int old = c.Core[(int)d.Slot];
                        c.Core[(int)d.Slot] = d.Id; c.CoreWhy[(int)d.Slot] = Reason.Event; coreChanged = true;
                        g.Chosen.Remove(old); g.Chosen.Add(d.Id);
                        if (c.Population >= 2000) Log(year, $"After {MemoryWords[k]}, the {c.Name} now {c.CustomText(d.Id)}", c.Centre, 7);
                    }
                    else
                    {
                        if (flavourChanged >= 2) continue;
                        int samePool = 0; foreach (var f in c.Flavour) if (CustomTable.Get(f).Slot == d.Slot) samePool++;
                        if (samePool >= 2 || c.Flavour.Count >= 8)
                        {
                            int drop = -1; foreach (var f in c.Flavour) if (CustomTable.Get(f).Slot == d.Slot || c.Flavour.Count >= 8) { drop = f; break; }
                            if (drop >= 0) { c.Flavour.Remove(drop); g.Chosen.Remove(drop); }
                        }
                        c.Flavour.Add(d.Id); g.Chosen.Add(d.Id); flavourChanged++;
                        if (c.Population >= 5000) Log(year, $"After {MemoryWords[k]}, the {c.Name} now {c.CustomText(d.Id)}", c.Centre, 7);
                    }
                    c.LastChangeYear = year;
                }
            }
        }

        static readonly string[] MemoryWords = { "the famines", "the epidemics", "the floods", "the droughts", "the hard winters", "the raids", "their victories",
                                                  "the conquest", "the years of plenty", "the trade boom", "the long isolation", "the pioneering years" };

        /// <summary>Splits (§3.3): a separated group far from the heartland for long, and grown apart, becomes a branch
        /// (still in contact) or a daughter people (cut off), with a dialect or a daughter language.</summary>
        void TrySplit(Culture c, List<int> m, int year)
        {
            if (m.Count < 2) return;
            // components: places linked within 60 km (3 days), clans within 200 km
            var comp = new int[m.Count]; for (int i = 0; i < comp.Length; i++) comp[i] = i;
            int Find(int a) { while (comp[a] != a) { comp[a] = comp[comp[a]]; a = comp[a]; } return a; }
            for (int i = 0; i < m.Count; i++)
                for (int j = i + 1; j < m.Count; j++)
                {
                    float lim = St.Clan[m[i]] != ClanKind.None || St.Clan[m[j]] != ClanKind.None ? 200f : 60f;
                    float dx = St.X[m[i]] - St.X[m[j]], dz = St.Z[m[i]] - St.Z[m[j]];
                    if (Math.Abs(dx) > lim || Math.Abs(dz) > lim || dx * dx + dz * dz > lim * lim) continue;
                    int a = Find(i), b = Find(j); if (a != b) comp[b] = a;
                }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < m.Count; i++) { int r = Find(i); if (!groups.TryGetValue(r, out var l)) groups[r] = l = new List<int>(); l.Add(m[i]); }
            if (groups.Count < 2) return;
            List<int> main = null; double mainPop = -1;
            foreach (var g in groups.Values) { double p = 0; foreach (int s in g) p += Pop.Pop[s]; if (p > mainPop) { mainPop = p; main = g; } }
            List<int> best = null; float bestScore = 0f; bool bestBranch = false;
            foreach (var g in groups.Values)
            {
                if (g == main) continue;
                double p = 0; int big = 0; foreach (int s in g) { p += Pop.Pop[s]; if (Pop.Pop[s] >= 150f) big++; }
                if (p < 250 && big < 2) continue;
                var mean = new float[16]; double sep = 0, w = 0;
                foreach (int s in g) { float q = Math.Max(1f, Pop.Pop[s]); for (int a = 0; a < 16; a++) mean[a] += q * dev[s * 16 + a]; sep += q * St.SepYears[s]; w += q; }
                float rms = 0f; for (int a = 0; a < 16; a++) { mean[a] /= (float)w; rms += mean[a] * mean[a]; }
                rms = (float)Math.Sqrt(rms / 16f); sep /= w;
                bool ruleA = rms >= 0.22f && sep >= 150, ruleB = sep >= 400 && rms >= 0.12f;
                if (!ruleA && !ruleB) continue;
                // in contact with the main body (within ~10 days) → a branch; far and cut off → a daughter people
                float dmin = float.MaxValue;
                foreach (int s in g) foreach (int t in main) { float dx = St.X[s] - St.X[t], dz = St.Z[s] - St.Z[t]; dmin = Math.Min(dmin, dx * dx + dz * dz); }
                bool branch = dmin <= 220f * 220f;
                float score = rms + (float)sep / 1000f;
                if (score > bestScore) { bestScore = score; best = g; bestBranch = branch; }
            }
            if (best == null) return;
            Split(c, best, bestBranch, year);
        }

        void Split(Culture parent, List<int> group, bool branch, int year)
        {
            var mean = new float[16]; double w = 0;
            foreach (int s in group) { float q = Math.Max(1f, Pop.Pop[s]); for (int a = 0; a < 16; a++) mean[a] += q * dev[s * 16 + a]; w += q; }
            for (int a = 0; a < 16; a++) mean[a] /= (float)w;
            var (gx, gz) = Centroid(group);
            // the daughter starts from the parent's values plus the group's drift; Birth adds the land and a little noise
            var proxy = new Culture { Id = parent.Id, FamilyId = parent.FamilyId, GroupId = parent.GroupId, Primary = parent.Primary, Secondary = parent.Secondary, Life = parent.Life };
            for (int a = 0; a < 16; a++) proxy.Axes[a] = Math.Max(-0.95f, Math.Min(0.95f, parent.Axes[a] + mean[a]));
            Array.Copy(parent.Env, proxy.Env, EnvN);
            Array.Copy(parent.Core, proxy.Core, CustomTable.CoreSlots); proxy.Flavour.AddRange(parent.Flavour);
            var env = MeanEnv(group);
            var c = Make(new CultureGen.BirthArgs { Year = year, Origin = branch ? CultureOrigin.Branch : CultureOrigin.Split, Parent = proxy, Env = env, Life = parent.Life,
                                                    Sigma = branch ? 0.03f : 0.05f, X = gx, Z = gz, Branch = branch, Sibling = !branch, Memory = parent.Memory }, parent.FamilyId, branch ? parent.GroupId : -1, false);
            c.ParentId = parent.Id;
            foreach (var lg in parent.Legends) c.Legends.Add(lg);
            var pl = Languages[parent.LanguageId];
            var L = NewDaughterLanguage(pl, branch ? 1 : 2 + (int)Math.Min(3, group.Count / 10), branch ? 0.01f : 0.04f, branch);
            c.LanguageId = L.Id; L.Speakers = 1;
            var rng = new Rng(Seed, Stream.Culture, c.Id, 9);
            var pf = parent.FaithId >= 0 ? Faiths[parent.FaithId] : null;
            if (!branch && pf != null && rng.Chance(0.5f)) { var f = NewFaith(c, L, pf); f.ParentId = pf.Id; c.FaithId = f.Id; }
            else c.FaithId = parent.FaithId;
            var people = parent.PeopleOf >= 0 ? CultureList[parent.PeopleOf] : parent;
            if (branch) NameBranch(c, people, L, ref rng);
            else
            {
                if (rng.Chance(0.5f)) { c.NamePh = L.Evolve(parent.NamePh); c.Name = L.Spell(c.NamePh); c.Gloss = parent.Gloss; }
                else NameCulture(c, L, ref rng);
                foreach (var o in CultureList) if (o != c && !o.Hidden && o.Name == c.Name) { NameCulture(c, L, ref rng); break; }
            }
            L.Name = c.Name;
            CultureGen.Style(c, parent.Hue, branch ? 0.03f : 0.09f, ref rng);
            foreach (int s in group)
            {
                St.Culture[s] = (ushort)c.Id;
                if (St.Faith[s] == parent.FaithId) St.Faith[s] = (ushort)c.FaithId;
                for (int a = 0; a < 16; a++) dev[s * 16 + a] -= mean[a];
                St.SepYears[s] = 0;
            }
            parent.LastSplitYear = year; c.LastSplitYear = year;
            CultureGen.Effects(c);
            Version++;
            string where = St.Name[group[0]];
            Log(year, branch ? $"The {parent.Name} around {where} have become a people of their own ways, the {c.Name} ({c.Gloss.ToLowerInvariant()})"
                             : $"Long cut off from their kin, the {parent.Name} around {where} have become a new people: the {c.Name}", group[0], 3);
        }

        // ------------------------------------------------------------------ words for the inspector

        public string CultureLine(int s)
        {
            var c = CultureOf(s); if (c == null) return "";
            var sb = new StringBuilder();
            sb.Append("People: the ").Append(c.Name);
            if (c.PeopleOf >= 0) sb.Append($" ({c.Gloss}, a branch of the {CultureList[c.PeopleOf].Name})");
            else if (!string.IsNullOrEmpty(c.Gloss)) sb.Append($" ({c.Gloss})");
            if (St.MinorCulture[s] < CultureList.Count && St.MinorShare[s] >= 0.02f)
                sb.Append($" {100f * (1f - St.MinorShare[s]):0}% · the {CultureList[St.MinorCulture[s]].Name} {100f * St.MinorShare[s]:0}%");
            return sb.ToString();
        }

        public string NameLine(int s)
        {
            var L = LanguageOf(s);
            if (string.IsNullOrEmpty(St.NameGloss[s]) || L == null) return "";
            return $"\"{St.NameGloss[s]}\" in {L.Name} speech";
        }

        public string FaithLine(int faith)
        {
            if (faith < 0 || faith >= Faiths.Count) return "";
            var f = Faiths[faith];
            var sb = new StringBuilder($"Faith: {f.Name} ({f.Gloss}): {f.NatureWord()}");
            if (f.Gods.Count > 0) sb.Append($"; chief: {f.Gods[0].Name}, {f.Gods[0].Title()}");
            sb.Append($". {Cap(f.AfterlifeWord())}; {f.ClergyWord()}.");
            return sb.ToString();
        }

        public string CultureSummary(int culture)
        {
            if (culture < 0 || culture >= CultureList.Count) return "";
            var c = CultureList[culture];
            return CultureGen.Summary(c, Languages[c.LanguageId]);
        }

        public string LegendLine(int culture)
        {
            var c = culture >= 0 && culture < CultureList.Count ? CultureList[culture] : null;
            if (c == null || c.Legends.Count == 0) return "";
            var parts = new List<string>();
            for (int i = Math.Max(0, c.Legends.Count - 3); i < c.Legends.Count; i++)
            {
                var l = c.Legends[i];
                parts.Add($"{l.Name} ({l.Gloss.ToLowerInvariant()}, {(l.Year < 1 ? "long before Year 1" : $"Year {l.Year}")})");
            }
            return "Remembered: " + string.Join("; ", parts);
        }

    }
}
