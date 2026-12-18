using System;
using System.Collections.Generic;
using System.Text;

namespace Simulation.Cultures
{
    public enum DivineNature : byte { Animist, Ancestral, Polytheist, Henotheist, Monotheist, Pantheist, Dualist, NonTheist }
    public enum Afterlife : byte { None, Shadowland, AncestorsNear, Judgement, Rebirth, ReturnToWater, ReturnToSky, HallOfHeroes, Witnesses }
    public enum Clergy : byte { None, Elders, Shamans, Hereditary, TemplePriests }
    public enum RuleKind : byte { Favour, Require, Ban }

    /// <summary>The 41 divine domains (religion.md §2.2) with the lexicon concept that names them.</summary>
    public static class Domains
    {
        public static readonly string[] Name = { "sky", "sun", "moon", "stars", "storm", "rain", "wind", "sea", "rivers", "springs", "earth", "harvest",
            "herds", "horses", "the hunt", "forests", "mountains", "the depths", "fire", "the forge", "the hearth", "salt", "death", "the underworld",
            "the ancestors", "birth", "healing", "war", "oaths", "justice", "trade and roads", "wisdom", "craft", "fate", "dreams", "night", "winter",
            "sand", "wild beasts", "plenty", "trickery" };
        public static readonly string[] Concept = { "sky", "sun", "moon", "star", "storm", "rain", "wind", "sea", "river", "spring", "earth", "grain",
            "cattle", "horse", "hunt", "wood", "mountain", "dark", "fire", "iron", "fire", "salt", "death", "dark",
            "ancestor", "birth", "healing", "war", "oath", "law", "road", "wise", "smith", "fate", "dream", "night", "winter",
            "sand", "wolf", "feast", "dream" };
        public const int Count = 41;
        public const int Sky = 0, Sun = 1, Moon = 2, Stars = 3, Storm = 4, Rain = 5, Wind = 6, Sea = 7, Rivers = 8, Springs = 9, Earth = 10, Harvest = 11,
            Herds = 12, Horses = 13, Hunt = 14, Forests = 15, Mountains = 16, Depths = 17, Fire = 18, Forge = 19, Hearth = 20, Salt = 21, Death = 22,
            Underworld = 23, Ancestors = 24, Birth = 25, Healing = 26, War = 27, Oaths = 28, Justice = 29, Trade = 30, Wisdom = 31, Craft = 32, Fate = 33,
            Dreams = 34, Night = 35, Winter = 36, Sand = 37, Beasts = 38, Plenty = 39, Trickery = 40;
        /// <summary>Theme → domains (religion.md §2.2's 32-row table).</summary>
        public static int[] OfTheme(Theme t) => t switch
        {
            Theme.Wells => new[] { Springs }, Theme.River => new[] { Rivers }, Theme.Sea => new[] { Sea, Storm }, Theme.Rain => new[] { Rain, Harvest },
            Theme.Sun => new[] { Sun }, Theme.Stars => new[] { Stars, Fate }, Theme.Storm => new[] { Storm, Sky }, Theme.Ice => new[] { Winter },
            Theme.Hearth => new[] { Hearth, Fire }, Theme.Mountain => new[] { Mountains, Depths }, Theme.Grove => new[] { Forests }, Theme.Hunt => new[] { Hunt, Beasts },
            Theme.Horse => new[] { Horses }, Theme.Herd => new[] { Herds }, Theme.Grain => new[] { Harvest, Earth }, Theme.Salt => new[] { Salt },
            Theme.Forge => new[] { Forge, Depths }, Theme.Loom => new[] { Craft, Fate }, Theme.Clay => new[] { Craft, Earth }, Theme.Ancestors => new[] { Ancestors },
            Theme.Oath => new[] { Oaths, Justice }, Theme.Feast => new[] { Plenty }, Theme.Wall => new[] { War }, Theme.Blade => new[] { War },
            Theme.Road => new[] { Trade }, Theme.Scales => new[] { Trade, Justice }, Theme.Mask => new[] { Dreams, Trickery }, Theme.Song => new[] { Wisdom },
            Theme.Word => new[] { Wisdom }, Theme.Wings => new[] { Sky, Wind }, Theme.Serpent => new[] { Underworld, Healing }, Theme.Bone => new[] { Death },
            _ => Array.Empty<int>()
        };
        public static readonly (int a, int b)[] Affinity = { (Death, Ancestors), (Rain, Harvest), (Sun, Sky), (Sea, Storm), (War, Storm), (Forge, Fire),
            (Hearth, Fire), (Trade, Wisdom), (Moon, Night), (Death, Underworld), (Birth, Healing), (Earth, Harvest), (Oaths, Justice), (Hunt, Beasts),
            (Winter, Storm), (Springs, Healing), (Stars, Fate), (Herds, Plenty), (Sand, Sun), (Mountains, Depths) };
        public static bool Clash(int a, int b) => (a == Trickery && b == Justice) || (b == Trickery && a == Justice) || (a == Birth && b == Death) || (b == Birth && a == Death);
    }

    public sealed class Deity
    {
        public byte[] Ph; public string Name;
        public int[] Domains; public int Gender;       // 0 male, 1 female, 2 neither
        public int Rank;                               // 0 chief, 1 great, 2 lesser
        public string Temper, Form;
        public string Title()
        {
            string who = Rank == 0 ? (Gender == 1 ? "mother" : Gender == 0 ? "father" : "lord") : Gender == 1 ? "lady" : Gender == 0 ? "lord" : "spirit";
            var sb = new StringBuilder(who).Append(" of ").Append(Cultures.Domains.Name[Domains[0]]);
            if (Domains.Length > 1) sb.Append(Domains.Length > 2 ? ", " : " and ").Append(Cultures.Domains.Name[Domains[1]]);
            if (Domains.Length > 2) sb.Append(" and ").Append(Cultures.Domains.Name[Domains[2]]);
            return sb.ToString();
        }
    }

    /// <summary>A faith (religion.md §2): the first build makes proto-faiths and folk faiths.</summary>
    public sealed class Faith
    {
        public int Id, FamilyId, ParentId = -1, CultureId, LanguageId; public bool Proto, Folk = true;
        public DivineNature Nature; public readonly List<Deity> Gods = new List<Deity>();
        public float Moralising; public Afterlife Afterlife; public string Creation; public Clergy Clergy;
        public bool Imagistic, AnimalSacrifice, Votive, Trance, OathRites, HumanSacrifice;
        public float Offering;                         // share of the net harvest given at the shrine
        public float Charity;                          // share of the offerings kept as a reserve for hungry years
        public readonly List<(int custom, RuleKind kind)> Rules = new List<(int, RuleKind)>();
        public readonly List<string> SacredPlaces = new List<string>();
        public byte[] NamePh; public string Name, Gloss;
        public float HearthX, HearthZ; public int Adherents;
        public float[] Axes = new float[16];           // its founders' values (the pull on adherents)

        public string NatureWord() => Nature switch
        {
            DivineNature.Animist => "spirits of the land and beasts", DivineNature.Ancestral => "the ancestors", DivineNature.Polytheist => $"a pantheon of {Gods.Count} gods",
            DivineNature.Henotheist => "a high god over lesser gods", DivineNature.Monotheist => "one god of their land and lineage", DivineNature.Pantheist => "the world itself as divine",
            DivineNature.Dualist => "two opposed powers", _ => "an impersonal law of the world"
        };
        public string AfterlifeWord() => Afterlife switch
        {
            Afterlife.None => "nothing follows death", Afterlife.Shadowland => "the dead go down to a land of shadows", Afterlife.AncestorsNear => "the dead stay near as ancestors",
            Afterlife.Judgement => "the dead are judged", Afterlife.Rebirth => "the dead are born again", Afterlife.ReturnToWater => "the dead return to the water",
            Afterlife.ReturnToSky => "the dead return to the wind and stars", Afterlife.HallOfHeroes => "the brave dead feast in a hall of heroes",
            _ => "the dead are kept as witnesses of every oath"
        };
        public string ClergyWord() => Clergy switch
        {
            Clergy.None => "every household keeps the rites", Clergy.Elders => "elders keep the rites", Clergy.Shamans => "shamans speak with the spirits",
            Clergy.Hereditary => "hereditary priests keep the rites", _ => "temple priests keep the rites"
        };
    }

    /// <summary>What a faith is built from (culture.md §8.1 FaithInputs, reduced).</summary>
    public struct FaithInputs
    {
        public float[] Axes; public Theme Primary, Secondary; public float[] Env; public Lifestyle Life;
        public int Burial, ComingOfAge; public List<int> Customs; public float[] Memory;
    }

    public static class FaithGen
    {
        static float Ax(in FaithInputs f, Axis a) => f.Axes[(int)a];
        static float En(in FaithInputs f, Env e) => f.Env[(int)e];

        static float[] DomainWeights(in FaithInputs f)
        {
            var w = new float[Domains.Count];
            for (int i = 0; i < w.Length; i++) w[i] = 1f;
            foreach (int d in Domains.OfTheme(f.Primary)) w[d] *= 3f;
            foreach (int d in Domains.OfTheme(f.Secondary)) w[d] *= 2f;
            if (En(f, Env.Arid) > 0.4f) { w[Domains.Springs] *= 2f; w[Domains.Sun] *= 2f; w[Domains.Sand] *= 2f; w[Domains.Stars] *= 1.5f; }
            if (En(f, Env.Open) > 0.5f && f.Life != Lifestyle.Sedentary) { w[Domains.Sky] *= 2f; w[Domains.Horses] *= 1.5f; w[Domains.Storm] *= 1.5f; }
            if (En(f, Env.Forest) > 0.5f) { w[Domains.Forests] *= 2f; w[Domains.Beasts] *= 2f; }
            if (En(f, Env.Coast) > 0.3f) { w[Domains.Sea] *= 2f; w[Domains.Storm] *= 1.5f; }
            if (En(f, Env.Mountain) > 0.4f) { w[Domains.Mountains] *= 2f; w[Domains.Depths] *= 1.5f; }
            if (En(f, Env.Monsoon) > 0.4f) { w[Domains.Rain] *= 2f; w[Domains.Harvest] *= 1.5f; }
            if (En(f, Env.Cold) > 0.4f) { w[Domains.Winter] *= 2f; w[Domains.Hearth] *= 2f; w[Domains.Sun] *= 1.5f; }
            if (En(f, Env.River) > 0.4f) { w[Domains.Rivers] *= 2f; w[Domains.Harvest] *= 1.3f; }
            if (f.Life == Lifestyle.Sedentary) { w[Domains.Harvest] *= 1.5f; w[Domains.Earth] *= 1.5f; } else { w[Domains.Harvest] *= 0.3f; }
            if (f.Life == Lifestyle.PastoralNomad) { w[Domains.Herds] *= 2f; w[Domains.Sky] *= 1.5f; }
            if (f.Life == Lifestyle.ForagerBand) w[Domains.Hunt] *= 2.5f;
            if (Ax(f, Axis.Martial) > 0.3f) w[Domains.War] *= 2f;
            if (Ax(f, Axis.Commerce) > 0.3f) w[Domains.Trade] *= 2f;
            if (Ax(f, Axis.Honour) > 0.3f) { w[Domains.Oaths] *= 2f; w[Domains.Justice] *= 1.5f; }
            if (Ax(f, Axis.Wildness) > 0.3f) w[Domains.Beasts] *= 2f;
            if (Ax(f, Axis.Kinship) > 0.3f) w[Domains.Ancestors] *= 2f;
            if (f.Memory != null)
            {
                w[Domains.Harvest] *= 1f + f.Memory[(int)MemoryKind.Famine]; w[Domains.Fate] *= 1f + 0.5f * f.Memory[(int)MemoryKind.Famine];
                w[Domains.Rain] *= 1f + 1.5f * f.Memory[(int)MemoryKind.Drought]; w[Domains.Rivers] *= 1f + f.Memory[(int)MemoryKind.Flood];
                w[Domains.Healing] *= 1f + 1.5f * f.Memory[(int)MemoryKind.Epidemic]; w[Domains.Hearth] *= 1f + f.Memory[(int)MemoryKind.HardWinter];
                w[Domains.War] *= 1f + f.Memory[(int)MemoryKind.Raided];
            }
            // domains the land cannot have
            if (En(f, Env.Coast) < 0.1f) w[Domains.Sea] *= 0.1f;
            if (En(f, Env.Arid) < 0.2f) w[Domains.Sand] *= 0.05f;
            if (En(f, Env.Horses) < 0.2f) w[Domains.Horses] *= 0.1f;
            if (En(f, Env.Cold) < 0.2f) w[Domains.Winter] *= 0.3f;
            return w;
        }

        static int PickW(float[] w, ref Rng rng, HashSet<int> skip = null)
        {
            float sum = 0f;
            for (int i = 0; i < w.Length; i++) if (skip == null || !skip.Contains(i)) sum += w[i];
            float r = rng.Float() * sum;
            for (int i = 0; i < w.Length; i++) { if (skip != null && skip.Contains(i)) continue; r -= w[i]; if (r <= 0f) return i; }
            return 0;
        }

        /// <summary>A proto-faith or a lone people's folk faith, best of 4 candidates for uniqueness among nearby faiths of other families.</summary>
        public static Faith Make(int id, int family, in FaithInputs inp, Language lang, ulong seed, float x, float z, List<Faith> existing)
        {
            Faith best = null; float bestScore = -1f;
            for (int c = 0; c < 4; c++)
            {
                var rng = new Rng(seed, Stream.Faith, id, 100 + c);
                var f = Candidate(id, family, inp, lang, ref rng);
                f.HearthX = x; f.HearthZ = z;
                float maxSim = 0f;
                foreach (var o in existing)
                {
                    if (o.FamilyId == family) continue;
                    float dx = o.HearthX - x, dz = o.HearthZ - z;
                    if (dx * dx + dz * dz > 2500f * 2500f) continue;
                    maxSim = Math.Max(maxSim, Similarity(f, o));
                }
                float score = 1f - maxSim - (Echo(f) ? 0.8f : 0f);
                if (score > bestScore) { bestScore = score; best = f; }
            }
            return best;
        }

        static Faith Candidate(int id, int family, in FaithInputs inp, Language L, ref Rng rng)
        {
            var f = new Faith { Id = id, FamilyId = family, LanguageId = L.Id, Folk = true };
            Array.Copy(inp.Axes, f.Axes, 16);
            float piety = Ax(inp, Axis.Piety), hier = Ax(inp, Axis.Hierarchy), wild = Ax(inp, Axis.Wildness), kin = Ax(inp, Axis.Kinship);
            float ancestorFocus = 0.5f * kin + (HasBurial(inp, "ancestorHouse") || HasBurial(inp, "houseFloor") ? 0.4f : 0f);
            // nature (religion.md §2.7 rule 1, owner: all kinds from Year 1, pantheons the most common)
            var nw = new[] { 0.18f * (1f + Math.Max(-0.6f, wild)) * (inp.Life == Lifestyle.ForagerBand ? 2f : 1f), 0.14f * (1f + Math.Max(-0.6f, ancestorFocus)),
                             0.34f * (1f + 0.3f * hier), 0.14f * (1f + Math.Max(-0.6f, hier)), 0.07f * (1f + 0.5f * piety + 0.5f * Ax(inp, Axis.Tightness)),
                             0.05f * (1f + 0.5f * wild), 0.05f * (1f + 0.5f * Ax(inp, Axis.Honour)), 0.03f * (1f + Ax(inp, Axis.Learning)) };
            for (int i = 0; i < nw.Length; i++) nw[i] = Math.Max(0.01f, nw[i]);
            f.Nature = (DivineNature)PickW(nw, ref rng);
            int count = f.Nature switch
            {
                DivineNature.Animist => 3 + rng.Int(4), DivineNature.Ancestral => 1 + rng.Int(3), DivineNature.Polytheist => 5 + rng.Int(5),
                DivineNature.Henotheist => 3 + rng.Int(4), DivineNature.Monotheist => 1, DivineNature.Pantheist => rng.Int(3),
                DivineNature.Dualist => 2, _ => 0
            };
            var dw = DomainWeights(inp);
            var used = new HashSet<int>();
            float gender = Ax(inp, Axis.Gender);
            for (int g = 0; g < count; g++)
            {
                int d0 = PickW(dw, ref rng, used); used.Add(d0);
                var doms = new List<int> { d0 };
                int extra = rng.Chance(0.55f) ? (rng.Chance(0.3f) ? 2 : 1) : 0;
                if (f.Nature == DivineNature.Monotheist || f.Nature == DivineNature.Henotheist && g == 0) extra = 2;
                for (int e = 0; e < extra; e++)
                {
                    int d = -1;
                    foreach (var (a, b) in Domains.Affinity) { if (a == d0 && !used.Contains(b) && rng.Chance(0.5f)) { d = b; break; } if (b == d0 && !used.Contains(a) && rng.Chance(0.5f)) { d = a; break; } }
                    if (d < 0) d = PickW(dw, ref rng, used);
                    bool clash = false; foreach (var x in doms) if (Domains.Clash(x, d)) clash = true;
                    if (clash) continue;
                    doms.Add(d); used.Add(d);
                }
                var god = new Deity { Domains = doms.ToArray(), Rank = g == 0 ? 0 : g <= 2 ? 1 : 2 };
                float pm = 0.5f + 0.35f * gender;
                god.Gender = f.Nature == DivineNature.Animist && rng.Chance(0.4f) ? 2 : rng.Chance(pm) ? 0 : 1;
                god.Form = f.Nature == DivineNature.Animist ? (rng.Chance(0.6f) ? "beast" : "element") : f.Nature == DivineNature.Ancestral ? "ancestor"
                         : rng.Chance(0.15f) ? "beast" : rng.Chance(0.1f) ? "hybrid" : "human";
                float stern = 0.3f + 0.4f * Math.Max(0f, Ax(inp, Axis.Honour)), feared = 0.2f + 0.4f * Math.Max(0f, Ax(inp, Axis.Martial)), kind = 0.3f + 0.3f * Math.Max(0f, Ax(inp, Axis.Display));
                god.Temper = PickW(new[] { kind, stern, 0.25f, feared }, ref rng) switch { 0 => "kind", 1 => "stern", 2 => "fickle", _ => "feared" };
                var (ph, nm) = LanguageGen.DeityName(L, Domains.Concept[d0], god.Gender, god.Rank, ref rng);
                god.Ph = ph; god.Name = nm;
                f.Gods.Add(god);
            }
            f.Moralising = Math.Max(0.15f, Math.Min(0.45f, 0.3f + 0.1f * Ax(inp, Axis.Tightness) + rng.Range(-0.12f, 0.12f)));
            f.Afterlife = FitAfterlife(inp, ancestorFocus, ref rng);
            f.Creation = Creation(inp, f.Nature, ref rng);
            f.Clergy = f.Nature == DivineNature.Animist ? (rng.Chance(0.7f) ? Clergy.Shamans : Clergy.Elders)
                     : f.Nature == DivineNature.Ancestral ? (hier > 0.2f ? Clergy.Hereditary : Clergy.Elders)
                     : hier > 0.3f ? Clergy.Hereditary : piety < -0.3f ? Clergy.None : rng.Chance(0.6f) ? Clergy.Elders : Clergy.Shamans;
            f.Imagistic = rng.Chance(0.5f + 0.3f * Math.Max(0f, piety) - 0.3f * Math.Max(0f, Ax(inp, Axis.Learning)));
            f.AnimalSacrifice = rng.Chance(inp.Life != Lifestyle.Sedentary || En(inp, Env.Pastoral) > 0.3f ? 0.7f : 0.35f);
            f.Votive = rng.Chance(0.3f + 0.4f * Math.Max(0f, Ax(inp, Axis.Display)));
            f.Trance = f.Clergy == Clergy.Shamans || rng.Chance(0.1f);
            f.OathRites = inp.Primary == Theme.Oath || inp.Secondary == Theme.Oath || Ax(inp, Axis.Honour) > 0.4f;
            f.HumanSacrifice = Ax(inp, Axis.Martial) > 0.4f && piety > 0.4f && inp.Customs.Contains(CustomTable.Id("captives")) && rng.Chance(0.25f);
            f.Offering = Math.Max(0.02f, Math.Min(0.07f, 0.04f + 0.025f * piety + 0.01f * Ax(inp, Axis.Display)));
            f.Charity = Math.Max(0.1f, Math.Min(0.6f, 0.3f + 0.25f * Ax(inp, Axis.Collective)));
            // folk faiths sanctify what the people already do: favour the burial and one or two festivals or taboos
            if (inp.Burial >= 0) f.Rules.Add((inp.Burial, RuleKind.Favour));
            int n = 0;
            foreach (int c in inp.Customs)
            {
                var s = CustomTable.Get(c).Slot;
                if ((s == Slot.Festival || s == Slot.Taboo) && n < 2 && rng.Chance(0.6f)) { f.Rules.Add((c, RuleKind.Favour)); n++; }
            }
            // sacred places from the land and themes
            if (inp.Primary == Theme.Wells || En(inp, Env.Oasis) > 0.3f) f.SacredPlaces.Add("a great spring");
            if (En(inp, Env.Mountain) > 0.3f) f.SacredPlaces.Add("a holy peak");
            if (En(inp, Env.Forest) > 0.4f || inp.Primary == Theme.Grove) f.SacredPlaces.Add("an old grove");
            if (En(inp, Env.River) > 0.3f) f.SacredPlaces.Add("a meeting of rivers");
            if (En(inp, Env.Coast) > 0.3f) f.SacredPlaces.Add("an island shrine");
            if (inp.Primary == Theme.Ancestors || f.Nature == DivineNature.Ancestral) f.SacredPlaces.Add("the founders' tombs");
            if (f.SacredPlaces.Count == 0) f.SacredPlaces.Add("a hill shrine");
            NameFaith(f, L, ref rng);
            return f;
        }

        static bool HasBurial(in FaithInputs f, string key) => f.Burial >= 0 && CustomTable.Get(f.Burial).Key == key;

        static Afterlife FitAfterlife(in FaithInputs f, float ancestorFocus, ref Rng rng)
        {
            string b = f.Burial >= 0 ? CustomTable.Get(f.Burial).Key : "earthGraves";
            if (Ax(f, Axis.Martial) > 0.5f && rng.Chance(0.4f)) return Afterlife.HallOfHeroes;
            switch (b)
            {
                case "skyBurial": return Afterlife.ReturnToSky;
                case "waterBurial": return Afterlife.ReturnToWater;
                case "saltBurial": return Afterlife.Witnesses;
                case "cremation": return rng.Chance(0.4f) ? Afterlife.Rebirth : rng.Chance(0.5f) ? Afterlife.Shadowland : Afterlife.ReturnToSky;
                case "ancestorHouse": case "houseFloor": case "rockTombs": case "mounds": return Afterlife.AncestorsNear;
                default: return ancestorFocus > 0.4f ? Afterlife.AncestorsNear : rng.Chance(0.5f) ? Afterlife.Shadowland : rng.Chance(0.3f) ? Afterlife.None : Afterlife.AncestorsNear;
            }
        }

        static string Creation(in FaithInputs f, DivineNature n, ref Rng rng)
        {
            if (n == DivineNature.NonTheist) return "the world always was and turns in endless cycles";
            var opts = new List<string>();
            if (f.Primary == Theme.Wells || f.Primary == Theme.River || f.Primary == Theme.Sea || En(f, Env.Coast) > 0.3f) opts.Add("the land was raised from the waters");
            if (En(f, Env.Arid) > 0.4f) opts.Add("the world is slowly drying out since the first rains");
            if (En(f, Env.Cold) > 0.4f) opts.Add("the world was cut from ice and darkness by the first fire");
            if (f.Primary == Theme.Grain || f.Secondary == Theme.Grain) opts.Add("the world grew from a seed sown by the gods");
            if (f.Life != Lifestyle.Sedentary || f.Primary == Theme.Road) opts.Add("the world is a road the first riders travelled");
            if (f.Primary == Theme.Song || f.Primary == Theme.Word) opts.Add("the world was sung into being");
            if (f.Primary == Theme.Forge || f.Primary == Theme.Loom || f.Primary == Theme.Clay) opts.Add("a craftsman god shaped the world");
            if (f.Primary == Theme.Wings || f.Primary == Theme.Serpent) opts.Add("the world hatched from a great egg");
            if (f.Primary == Theme.Mountain) opts.Add("the first people climbed up from beneath the mountains");
            opts.Add("the world was shaped from the body of a first giant");
            opts.Add("the world fell from the sky");
            return opts[rng.Int(Math.Min(opts.Count, opts.Count > 2 ? opts.Count - 1 : opts.Count))];
        }

        static void NameFaith(Faith f, Language L, ref Rng rng)
        {
            if (f.Gods.Count > 0 && rng.Chance(0.6f))
            {
                var g = f.Gods[0];
                f.NamePh = L.Compound(g.Ph, L.Word("way"), 12); f.Gloss = $"the way of {g.Name}";
            }
            else
            {
                string c = f.Nature == DivineNature.Ancestral ? "ancestor" : f.Nature == DivineNature.Animist ? "spirit" : "god";
                f.NamePh = L.Compound(L.Word(c), L.Word("way"), 12); f.Gloss = f.Nature == DivineNature.Ancestral ? "the way of the ancestors" : f.Nature == DivineNature.Animist ? "the way of the spirits" : "the way of the gods";
            }
            f.Name = L.Spell(f.NamePh);
            if (!LanguageGen.Acceptable(f.Name)) { f.NamePh = L.Suffix(L.Word("god"), LanguageGen.Root(L, 2, ref rng)); f.Name = L.Spell(f.NamePh); }
        }

        /// <summary>A sister people's folk faith derived from the family proto-faith (religion.md §3.1): each god kept with
        /// p = 0.6 under its cognate name, domains re-weighted to the sister's land and themes, a share of rites re-drawn.</summary>
        public static Faith Derive(Faith proto, int id, in FaithInputs inp, Language L, ulong seed)
        {
            var rng = new Rng(seed, Stream.Faith, id, 3);
            var f = Candidate(id, proto.FamilyId, inp, L, ref rng);
            f.ParentId = proto.Id;
            // keep cognates of the proto-faith's gods
            var kept = new List<Deity>();
            foreach (var g in proto.Gods)
            {
                if (!rng.Chance(0.6f)) continue;
                var ph = L.Evolve(g.Ph);
                kept.Add(new Deity { Ph = ph, Name = L.Spell(ph), Domains = g.Domains, Gender = g.Gender, Rank = g.Rank, Temper = rng.Chance(0.3f) ? f.Gods.Count > 0 ? f.Gods[0].Temper : g.Temper : g.Temper, Form = g.Form });
            }
            if (proto.Nature == DivineNature.Polytheist || proto.Nature == DivineNature.Henotheist || proto.Nature == DivineNature.Animist || proto.Nature == DivineNature.Ancestral)
            {
                if (rng.Chance(0.7f)) f.Nature = proto.Nature;
                // cognate gods first, then the sister's own (its themes and land), no duplicate chief domains
                var doms = new HashSet<int>(); foreach (var g in kept) doms.Add(g.Domains[0]);
                var own = f.Gods; var merged = new List<Deity>(kept);
                foreach (var g in own) if (!doms.Contains(g.Domains[0]) && merged.Count < Math.Max(kept.Count + 2, own.Count)) merged.Add(g);
                for (int i = 0; i < merged.Count; i++) merged[i].Rank = i == 0 ? 0 : i <= 2 ? 1 : 2;
                f.Gods.Clear(); f.Gods.AddRange(merged);
                if (f.Nature == DivineNature.Monotheist || f.Nature == DivineNature.Dualist) f.Nature = proto.Nature;
            }
            if (rng.Chance(0.7f)) f.Clergy = proto.Clergy;
            if (rng.Chance(0.7f)) f.Creation = proto.Creation;
            NameFaith(f, L, ref rng);
            return f;
        }

        /// <summary>Weighted overlap of two faiths (religion.md §2.8): nature, domains, afterlife, clergy.</summary>
        public static float Similarity(Faith a, Faith b)
        {
            float s = a.Nature == b.Nature ? 0.3f : 0f;
            var da = new HashSet<int>(); foreach (var g in a.Gods) foreach (var d in g.Domains) da.Add(d);
            var db = new HashSet<int>(); foreach (var g in b.Gods) foreach (var d in g.Domains) db.Add(d);
            int inter = 0; foreach (var d in da) if (db.Contains(d)) inter++;
            int uni = da.Count + db.Count - inter;
            s += 0.4f * (uni > 0 ? (float)inter / uni : 1f);
            if (a.Afterlife == b.Afterlife) s += 0.15f;
            if (a.Clergy == b.Clergy) s += 0.15f;
            return s;
        }

        /// <summary>Echo guard (religion.md §2.8): a thunder sky-father as chief, a wisdom god and a hall of slain heroes together.</summary>
        static bool Echo(Faith f)
        {
            if (f.Gods.Count == 0) return false;
            var c = f.Gods[0];
            bool skyFather = c.Gender == 0 && Array.IndexOf(c.Domains, Domains.Storm) >= 0 && Array.IndexOf(c.Domains, Domains.Sky) >= 0;
            bool wisdom = false; foreach (var g in f.Gods) if (Array.IndexOf(g.Domains, Domains.Wisdom) >= 0) wisdom = true;
            return skyFather && wisdom && f.Afterlife == Afterlife.HallOfHeroes;
        }
    }
}
