using System;
using System.Collections.Generic;

namespace Simulation.Cultures
{
    /// <summary>The 16 value axes (culture.md §1.2), each −1…+1, 0 = ordinary for this world.</summary>
    public enum Axis : byte { Hierarchy, Kinship, Martial, Commerce, Tradition, Openness, Honour, Collective,
                              Piety, Mobility, Gender, Property, Display, Tightness, Wildness, Learning }

    /// <summary>Custom slots: 14 core (one custom each) and 7 flavour pools (culture.md §1.4).</summary>
    public enum Slot : byte { Descent, Residence, MarriageForm, MarriagePayment, MarriageRule, Household,
                              Inheritance, Tenure, Leadership, Law, War, Hospitality, Burial, ComingOfAge,
                              Festival, Feasting, Food, Taboo, Craft, Dress, Social }

    /// <summary>What a people's life, art and ritual turn around (culture.md §1.3).</summary>
    public enum Theme : byte { Wells, River, Sea, Rain, Sun, Stars, Storm, Ice, Hearth, Mountain, Grove, Hunt,
                               Horse, Herd, Grain, Salt, Forge, Loom, Clay, Ancestors, Oath, Feast, Wall, Blade,
                               Road, Scales, Mask, Song, Word, Wings, Serpent, Bone }

    public enum CultureOrigin : byte { Year1Root, Year1, Split, Branch, Hybrid, NomadEmergence }
    public enum Lifestyle : byte { Sedentary, PastoralNomad, ForagerBand }
    public enum Reason : byte { Founder, Environment, Parent, Event, Contact, Quirk, Faith, Revival }
    public enum MemoryKind : byte { Famine, Epidemic, Flood, Drought, HardWinter, Raided, RaidWon, Conquered,
                                    Plenty, TradeBoom, Isolation, Pioneering }

    /// <summary>Environment features of a hearth or a settlement, 0..1 (culture.md §2.1 EnvProfile).</summary>
    public enum Env : byte { Arid, Cold, WarmWet, Forest, Open, Mountain, Coast, River, Oasis, Floodplain, CropRisk,
                             Richness, Pastoral, Plough, Monsoon, Horses, SaltFlats, Ore, Vine, Isolation, Frontier,
                             Nomad, Forager, Count }

    /// <summary>What a custom's gate sees: the land, the culture's values so far, and the customs already chosen.</summary>
    public sealed class GateCtx
    {
        public float[] EnvF = new float[(int)Cultures.Env.Count];
        public float[] Axes = new float[16];
        public readonly HashSet<int> Chosen = new HashSet<int>();
        public float E(Env e) => EnvF[(int)e];
        public float A(Axis a) => Axes[(int)a];
        public bool Has(string key) => CustomTable.TryId(key, out int id) && Chosen.Contains(id);
        public bool Sedentary => E(Cultures.Env.Nomad) < 0.5f && E(Cultures.Env.Forager) < 0.5f;
        public bool Herds => E(Cultures.Env.Pastoral) >= 0.2f || E(Cultures.Env.Nomad) >= 0.5f;
        public bool Horses => E(Cultures.Env.Horses) >= 0.3f;
        public bool Coast => E(Cultures.Env.Coast) >= 0.2f;
        public bool Water => E(Cultures.Env.Coast) >= 0.15f || E(Cultures.Env.River) >= 0.2f;
        public bool Wood => E(Cultures.Env.Forest) >= 0.15f;
        public bool Rock => E(Cultures.Env.Mountain) >= 0.25f || E(Cultures.Env.Arid) >= 0.5f;
        public bool Cold => E(Cultures.Env.Cold) >= 0.3f;
    }

    /// <summary>One custom (a row of culture.md §1.4's data table).</summary>
    public sealed class CustomDef
    {
        public int Id; public string Key, Text; public Slot Slot; public float Base = 1f;
        public float[] Aff = new float[16];                 // weight × exp(Σ k·v)
        public (Env env, float mult)[] EnvW = Array.Empty<(Env, float)>();   // weight × (1 + (mult − 1)·strength)
        public Func<GateCtx, bool> Gate;                   // hard feasibility
        public Theme[] Themes = Array.Empty<Theme>();      // ×3 when the culture has the theme
        public string[] Requires = Array.Empty<string>();  // all of these keys must be held
        public string[] Excludes = Array.Empty<string>();  // none of these may be held
        public (string key, float mult)[] Syn = Array.Empty<(string, float)>();   // weight × mult if partner held
        public MemoryKind? Memory; public bool Dark;       // memory that opens it; darkest customs (world option)
        public string Param;                               // e.g. the animal of a food taboo
    }

    /// <summary>
    /// The custom catalogue: the 14 core slots in full (culture.md §1.4 A–N, 90 customs) and the flavour pools
    /// O–U (~110 customs). Texts are predicates for "They …". Innovations (scribal tradition, coin, written law,
    /// mutual-aid guilds) are not in the first build; the written code waits for them.
    /// </summary>
    public static class CustomTable
    {
        public static readonly List<CustomDef> All = new List<CustomDef>();
        static readonly Dictionary<string, int> byKey = new Dictionary<string, int>();
        public static readonly List<int>[] BySlot = new List<int>[21];
        public static bool TryId(string key, out int id) => byKey.TryGetValue(key, out id);
        public static int Id(string key) => byKey[key];
        public static CustomDef Get(int id) => All[id];
        public const int CoreSlots = 14;

        static CustomDef C(Slot slot, string key, string text, float b = 1f, string aff = "", string env = "",
                           Func<GateCtx, bool> gate = null, string themes = "", string req = "", string excl = "",
                           string syn = "", MemoryKind? mem = null, bool dark = false)
        {
            var d = new CustomDef { Id = All.Count, Key = key, Text = text, Slot = slot, Base = b, Gate = gate, Memory = mem, Dark = dark };
            foreach (var part in aff.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOfAny(new[] { '+', '-' });
                d.Aff[(int)(Axis)Enum.Parse(typeof(Axis), part.Substring(0, i))] = float.Parse(part.Substring(i), System.Globalization.CultureInfo.InvariantCulture);
            }
            var ew = new List<(Env, float)>();
            foreach (var part in env.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOf('*');
                ew.Add(((Env)Enum.Parse(typeof(Env), part.Substring(0, i)), float.Parse(part.Substring(i + 1), System.Globalization.CultureInfo.InvariantCulture)));
            }
            d.EnvW = ew.ToArray();
            var th = new List<Theme>();
            foreach (var t in themes.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) th.Add((Theme)Enum.Parse(typeof(Theme), t));
            d.Themes = th.ToArray();
            d.Requires = req.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            d.Excludes = excl.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var sy = new List<(string, float)>();
            foreach (var part in syn.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOf(':');
                sy.Add((part.Substring(0, i), float.Parse(part.Substring(i + 1), System.Globalization.CultureInfo.InvariantCulture)));
            }
            d.Syn = sy.ToArray();
            All.Add(d); byKey[key] = d.Id;
            (BySlot[(int)slot] ??= new List<int>()).Add(d.Id);
            return d;
        }

        static readonly string[] SacredAnimals = { "horses", "cattle", "pigs", "fish", "goats", "hares", "birds", "dogs", "deer", "eels" };
        public static string TabooAnimal(Theme t, int pick) => t switch
        {
            Theme.Horse => "horses", Theme.Herd => "cattle", Theme.Sea => "fish", Theme.River => "eels", Theme.Hunt => "deer",
            Theme.Wings => "birds", Theme.Serpent => "eels", _ => SacredAnimals[pick % SacredAnimals.Length]
        };

        static CustomTable()
        {
            const Slot De = Slot.Descent, Re = Slot.Residence, MF = Slot.MarriageForm, MP = Slot.MarriagePayment, MR = Slot.MarriageRule,
                       Ho = Slot.Household, In = Slot.Inheritance, Te = Slot.Tenure, Le = Slot.Leadership, La = Slot.Law, Wa = Slot.War,
                       Hs = Slot.Hospitality, Bu = Slot.Burial, Co = Slot.ComingOfAge, Fe = Slot.Festival, Fs = Slot.Feasting,
                       Fo = Slot.Food, Ta = Slot.Taboo, Cr = Slot.Craft, Dr = Slot.Dress, So = Slot.Social;
            // ---- A. Descent
            C(De, "father", "trace descent through the father's line", 1.2f, "Gender+1.5", "Pastoral*2 Plough*1.5");
            C(De, "mother", "trace descent through the mother's line", 0.8f, "Gender-1.5", "Coast*1.5 Pastoral*0.5");
            C(De, "both", "count kin through both parents", 0.9f, "Kinship-1 Commerce+1");
            C(De, "chosen", "let each person choose a parent's lineage", 0.4f, "Openness+1");
            // ---- B. Residence
            C(Re, "husbandKin", "bring brides to live with the husband's kin", 1f, "Kinship+0.5", syn: "father:4");
            C(Re, "wifeKin", "send grooms to live with the wife's kin", 0.6f, "", "Coast*2", syn: "mother:4");
            C(Re, "newHome", "set up a new household at marriage", 0.9f, "Property+1 Kinship-1");
            C(Re, "motherBrother", "settle with the mother's brother after marriage", 0.5f, "Kinship+0.5", req: "mother");
            C(Re, "eitherKin", "live with either family after marriage", 0.6f, "Openness+1 Mobility+1");
            // ---- C. Marriage form
            C(MF, "monogamy", "keep strict monogamy", 1.2f, "Tightness+0.5 Hierarchy-0.5");
            C(MF, "rankWives", "allow great men secondary wives", 0.5f, "Hierarchy+1.5");
            C(MF, "polygyny", "let wealthy men take several wives", 0.6f, "Hierarchy+1 Gender+1", "Pastoral*2");
            C(MF, "sororal", "let sisters marry one man", 0.2f, "Kinship+1.5");
            C(MF, "polyandry", "let brothers share one wife", 0.06f, "Property+1", gate: g => g.E(Env.Mountain) >= 0.3f || g.E(Env.Cold) >= 0.5f);
            C(MF, "easyDivorce", "allow easy divorce and trial marriage", 0.5f, "Kinship-1.5 Gender-1");
            // ---- D. Marriage payment
            C(MP, "bwLivestock", "pay bride-wealth in livestock", 1f, "Hierarchy+0.3", "Pastoral*3", gate: g => g.Herds, themes: "Herd Horse");
            C(MP, "bwGoods", "pay bride-wealth in goods or silver", 0.8f, "Commerce+1.5");
            C(MP, "brideService", "have grooms work for the bride's family", 0.6f, "Hierarchy-1", "Forest*2 Forager*3");
            C(MP, "dowry", "give daughters a dowry", 0.8f, "Property+1 Hierarchy+1", "Plough*2", excl: "polygyny polyandry sororal");
            C(MP, "giftExchange", "exchange gifts between the two families", 0.9f, "Collective+1.5");
            C(MP, "kinExchange", "exchange kinswomen between lineages", 0.35f, "Kinship+1.5");
            C(MP, "noPayment", "marry by free choice, without payment", 0.6f, "Openness+1 Kinship-1");
            // ---- E. Marriage rule
            C(MR, "cousins", "prefer marriage between cousins", 0.7f, "Kinship+2 Openness-0.5");
            C(MR, "outClan", "marry outside the clan", 1f, "Kinship+0.5 Openness+0.5");
            C(MR, "outVillage", "take brides from other villages", 1f, "");
            C(MR, "inRank", "marry within their rank", 0.6f, "Hierarchy+2");
            C(MR, "freeChoice", "choose their spouses freely", 0.7f, "Kinship-1.5 Openness+0.5");
            // ---- F. Household
            C(Ho, "nuclear", "keep one household per couple", 1f, "Property+1", gate: g => g.Has("newHome") || g.Has("eitherKin"));
            C(Ho, "stem", "keep one heir couple with the parents", 1f, "Tradition+0.5 Property+0.5", excl: "newHome");
            C(Ho, "joint", "keep brothers' families under one roof", 0.8f, "Kinship+1 Collective+0.5", excl: "newHome");
            C(Ho, "longhouse", "share a longhouse within the lineage", 0.4f, "Collective+1.5", "Forest*2 Cold*2", excl: "newHome");
            // ---- G. Inheritance of land
            C(In, "equalSons", "divide the land among the sons", 1f, "Gender+1");
            C(In, "equalAll", "divide the land among all children", 0.8f, "Gender-0.5 Property+1", syn: "both:2");
            C(In, "eldest", "leave all the land to the eldest", 0.8f, "Hierarchy+1 Property+0.5");
            C(In, "youngest", "leave the hearth to the youngest", 0.4f, "");
            C(In, "lineageHeld", "hold land by lineage, not by heir", 0.7f, "Kinship+1.5 Property-1", gate: g => g.A(Axis.Property) <= 0.2f, excl: "eldest youngest");
            C(In, "familyCouncil", "let a family council choose the heir", 0.4f, "Learning+0.5");
            C(In, "sisterSon", "pass land to the sister's son", 0.6f, "", req: "mother");
            // ---- H. Land tenure
            C(Te, "freehold", "hold land as household freehold", 1f, "Property+2");
            C(Te, "commons", "re-allot the common fields every few years", 0.8f, "Collective+1.5 Property-1.5");
            C(Te, "lineageLand", "hold land as lineage land", 0.9f, "Kinship+1.5");
            C(Te, "headmanLand", "hold their land from the headman", 0.8f, "Hierarchy+1.5");
            C(Te, "shrineLand", "hold land from the shrine", 0.3f, "Piety+2");
            C(Te, "byLot", "draw fields and water turns by lot", 0.6f, "Collective+1 Tightness+1", "Oasis*3 Monsoon*2", mem: MemoryKind.Drought);
            // ---- I. Leadership
            C(Le, "hereditary", "follow a hereditary headman", 1f, "Hierarchy+1.5 Kinship+0.5");
            C(Le, "elders", "are led by a council of elders", 1f, "Tradition+1 Kinship+0.5");
            C(Le, "elected", "elect their headman", 0.7f, "Hierarchy-1.5 Commerce+0.5");
            C(Le, "acclaimed", "follow a war leader acclaimed by the warriors", 0.6f, "Martial+1.5 Mobility+1", "Nomad*2");
            C(Le, "byLotLead", "choose their leaders by lot", 0.25f, "Hierarchy-1");
            C(Le, "omen", "choose their leaders by omen and the priests' word", 0.5f, "Piety+2");
            C(Le, "rotation", "rotate leadership among the lineages", 0.5f, "Kinship+1 Hierarchy-0.5");
            C(Le, "contest", "make leaders prove themselves by contest", 0.5f, "Honour+1.5");
            // ---- J. Law
            C(La, "bloodPrice", "settle wrongs with blood-price", 1.2f, "");
            C(La, "feud", "avenge wrongs by feud", 0.7f, "Honour+2", gate: g => g.A(Axis.Honour) >= 0.2f);
            C(La, "oathHelpers", "call oath-helpers to swear for the accused", 0.7f, "Honour+1 Kinship+0.5", themes: "Oath");
            C(La, "ordeal", "judge by ordeal", 0.6f, "Piety+1.5 Tightness+1");
            C(La, "assembly", "judge in the open assembly", 0.8f, "Hierarchy-1.5");
            C(La, "chiefJudge", "leave judgement to the chief", 0.8f, "Hierarchy+1.5");
            C(La, "shaming", "punish by shaming and exile", 0.7f, "Collective+1 Tightness+1");
            // ---- K. War
            C(Wa, "raiding", "raid for herds and plunder", 0.8f, "Martial+1.5 Honour+0.5", "Pastoral*2 Nomad*2");
            C(Wa, "champions", "settle wars by champions' duels", 0.5f, "Honour+2", mem: MemoryKind.RaidWon, themes: "Blade");
            C(Wa, "refuges", "build hill refuges and palisades", 0.8f, "Martial-0.5 Tightness+0.5", "Frontier*2 Mountain*1.5", mem: MemoryKind.Raided, themes: "Wall");
            C(Wa, "mountedArchery", "fight as mounted archers", 0.8f, "Mobility+1.5 Martial+1", "Nomad*3", gate: g => g.Horses, themes: "Horse");
            C(Wa, "shieldWall", "fight in shield-walls of farmers", 1f, "Collective+1", "Plough*1.5", gate: g => g.Sedentary);
            C(Wa, "ambush", "fight by ambush and skirmish", 0.8f, "", "Forest*2 Mountain*2");
            C(Wa, "captives", "take captives in war", 0.4f, "Hierarchy+1 Martial+1");
            C(Wa, "ageSetWar", "fight in age-set warrior bands", 0.6f, "Collective+0.5 Martial+1");
            C(Wa, "shipRaids", "raid from ships", 0.5f, "Martial+1 Mobility+0.5", "Coast*3", gate: g => g.Coast, themes: "Sea");
            // ---- L. Hospitality
            C(Hs, "guestRight", "hold the guest sacred", 1f, "Commerce+1 Openness+0.5", "Arid*2", themes: "Road Oath");
            C(Hs, "guestFriend", "keep lifelong guest-friendships", 0.8f, "Honour+1 Commerce+0.5");
            C(Hs, "vouched", "make strangers find someone to vouch for them", 0.8f, "Openness-2", mem: MemoryKind.Epidemic);
            C(Hs, "tolls", "charge strangers tolls at the gate", 0.5f, "Commerce+1 Hierarchy+1", themes: "Scales");
            C(Hs, "guestHouse", "keep a common guest-house", 0.7f, "Collective+1.5");
            // ---- M. Burial
            C(Bu, "earthGraves", "bury their dead in family graves", 1.2f, "");
            C(Bu, "mounds", "raise mounds over their great dead", 0.6f, "Hierarchy+1.5 Display+1");
            C(Bu, "cremation", "burn their dead", 0.7f, "", gate: g => g.Wood, mem: MemoryKind.Epidemic);
            C(Bu, "skyBurial", "give their dead to the sky", 0.5f, "Wildness+1.5", gate: g => (g.E(Env.Mountain) >= 0.3f || g.Cold || g.E(Env.Arid) >= 0.4f) && g.E(Env.Forest) < 0.3f, themes: "Sun Stars Wings");
            C(Bu, "waterBurial", "give their dead to the water", 0.5f, "", gate: g => g.Water, mem: MemoryKind.Flood, themes: "River Sea");
            C(Bu, "ancestorHouse", "keep their ancestors' bones in an ancestor house", 0.5f, "Kinship+2", themes: "Ancestors Bone");
            C(Bu, "rockTombs", "lay their dead in sealed rock tombs", 0.6f, "", gate: g => g.Rock, themes: "Mountain");
            C(Bu, "houseFloor", "bury their dead beneath the house floor", 0.4f, "Kinship+1", gate: g => g.Sedentary);
            C(Bu, "saltBurial", "lay their dead in the salt", 0.3f, "", gate: g => g.E(Env.SaltFlats) >= 0.2f, themes: "Salt");
            // ---- N. Coming of age
            C(Co, "endurance", "test the young by an ordeal of endurance", 0.8f, "Honour+1 Martial+0.5");
            C(Co, "huntTest", "test the young on the hunt or with the herds", 0.8f, "", "Forager*3 Pastoral*2 Forest*1.5");
            C(Co, "ageSetInit", "initiate the young into age-sets", 0.6f, "Collective+1");
            C(Co, "masterpiece", "make the young prove a craft masterpiece", 0.5f, "Commerce+1 Learning+0.5", gate: g => g.Sedentary);
            C(Co, "wandering", "send the young away for a wandering year", 0.5f, "Mobility+1.5 Openness+0.5");
            C(Co, "adultName", "give the young an adult name", 0.8f, "");
            C(Co, "vigil", "send the young to keep a vigil for an omen", 0.6f, "Piety+1.5");

            // ---- O. Festivals & calendar
            C(Fe, "firstSowing", "hold a first-sowing rite", 1f, "", "Plough*1.5", gate: g => g.Sedentary, themes: "Grain");
            C(Fe, "harvestHome", "celebrate the harvest home", 1f, "Display+0.5", "Richness*1.5", gate: g => g.Sedentary, themes: "Grain Feast");
            C(Fe, "midwinter", "light great fires at midwinter", 0.8f, "", "Cold*3", themes: "Hearth Ice");
            C(Fe, "sunReturn", "greet the return of the sun", 0.6f, "", "Cold*2 Open*1.5", themes: "Sun");
            C(Fe, "rains", "welcome the rains", 0.6f, "", "Monsoon*3 Arid*2", mem: MemoryKind.Drought, themes: "Rain Wells");
            C(Fe, "floodRite", "hold a rite for the flood", 0.5f, "", "Floodplain*3 River*2", gate: g => g.E(Env.River) >= 0.2f, mem: MemoryKind.Flood, themes: "River");
            C(Fe, "herdMoving", "feast when the herds move", 0.8f, "", "Pastoral*3 Nomad*2", gate: g => g.Herds, themes: "Herd Horse");
            C(Fe, "shearing", "hold a shearing feast", 0.5f, "", "Pastoral*2 Open*1.5", gate: g => g.Herds, themes: "Loom");
            C(Fe, "daysOfDead", "keep days of the dead", 0.8f, "Kinship+1", themes: "Ancestors Bone");
            C(Fe, "moon", "reckon their months by the moon", 0.7f, "");
            C(Fe, "stars", "reckon the year by the stars", 0.5f, "Learning+0.5", "Open*2 Arid*2", themes: "Stars");
            C(Fe, "renewal", "forgive debts in a year of renewal", 0.3f, "Collective+1 Commerce+0.5");
            C(Fe, "fairDays", "hold fair days", 0.5f, "Commerce+1.5", themes: "Road Scales");
            C(Fe, "games", "hold games of strength", 0.6f, "Martial+1 Honour+0.5", themes: "Blade");
            C(Fe, "leanFast", "fast in the lean month", 0.4f, "Piety+0.5", "CropRisk*2", mem: MemoryKind.Famine);
            C(Fe, "foundersDay", "keep a founders' day", 0.4f, "Tradition+0.5", mem: MemoryKind.Pioneering);
            // ---- P. Feasting & exchange
            C(Fs, "competeFeast", "hold competitive feasts", 0.6f, "Display+1.5 Hierarchy+0.5", mem: MemoryKind.Plenty, themes: "Feast");
            C(Fs, "greatGiving", "win standing by giving their wealth away", 0.5f, "Display+1.5 Collective+0.5", mem: MemoryKind.Plenty, themes: "Feast");
            C(Fs, "giftDebt", "bind each other with gift-debts", 0.6f, "Collective+1");
            C(Fs, "granaryFeast", "share a feast from the common granary", 0.6f, "Collective+1.5", mem: MemoryKind.Famine);
            C(Fs, "hoardShame", "shame those who hoard", 0.5f, "Collective+1 Display+0.5");
            C(Fs, "fullStore", "count a full store an honour", 0.7f, "Display-1.5", "CropRisk*2", mem: MemoryKind.Famine);
            C(Fs, "longWeddings", "hold wedding feasts of many days", 0.6f, "Display+1");
            // ---- Q. Food & drink
            C(Fo, "ale", "brew ale", 1f, "", "Plough*1.5 Cold*1.2", gate: g => g.Sedentary && g.E(Env.Arid) < 0.5f);
            C(Fo, "fruitWine", "make fruit wine", 0.8f, "Display+0.5", "Vine*3", gate: g => g.E(Env.Vine) >= 0.2f);
            C(Fo, "mead", "brew mead", 0.6f, "", "Forest*2");
            C(Fo, "fermentedMilk", "drink fermented milk", 0.8f, "", "Pastoral*2 Nomad*2", gate: g => g.Herds, themes: "Horse Herd");
            C(Fo, "cheese", "make cheese", 0.7f, "", "Pastoral*2", gate: g => g.Herds && g.Sedentary);
            C(Fo, "flatbread", "bake flatbread on the hearth", 0.7f, "", "Arid*2");
            C(Fo, "porridge", "live on porridge", 0.6f, "", "Cold*2");
            C(Fo, "smokedFish", "dry and smoke fish", 0.8f, "", "Coast*2 River*1.5", gate: g => g.Water, themes: "Sea River");
            C(Fo, "saltMeat", "cure meat in salt", 0.5f, "", "SaltFlats*2 Coast*1.2", themes: "Salt");
            C(Fo, "milkBlood", "live on milk and blood", 0.4f, "", "Nomad*3", gate: g => g.Herds);
            C(Fo, "spiced", "spice their food", 0.5f, "Commerce+0.5", "WarmWet*2");
            C(Fo, "meatless", "keep meatless days", 0.4f, "Piety+1.5");
            C(Fo, "communalBowl", "eat from a communal bowl", 0.5f, "Collective+1.5");
            C(Fo, "hunterMeat", "honour the hunter's share of the meat", 0.5f, "", "Forager*3 Forest*1.5", themes: "Hunt");
            C(Fo, "oilPress", "press oil", 0.5f, "", "Vine*3", gate: g => g.E(Env.Vine) >= 0.2f);
            C(Fo, "dates", "live on dates and dried fruit", 0.5f, "", "Oasis*4 Arid*2", gate: g => g.E(Env.Arid) >= 0.3f);
            // ---- R. Taboos
            C(Ta, "noEat", "never eat {0}", 0.8f, "Tightness+0.5 Piety+0.5");
            C(Ta, "seedSacred", "hold the seed grain sacred", 0.6f, "Tightness+0.5", "CropRisk*2", gate: g => g.Sedentary, mem: MemoryKind.Famine, themes: "Grain");
            C(Ta, "grove", "never cut the sacred grove", 0.6f, "Wildness+1.5", "Forest*2", gate: g => g.Wood, themes: "Grove");
            C(Ta, "pureWater", "never foul the water", 0.6f, "Tightness+1", "Arid*2 WarmWet*2", mem: MemoryKind.Epidemic, themes: "Wells River");
            C(Ta, "fireNeverDies", "never let the hearth fire die", 0.5f, "Tradition+0.5", "Cold*2", mem: MemoryKind.HardWinter, themes: "Hearth");
            C(Ta, "noIronRites", "keep iron out of their rites", 0.3f, "Tradition+1", excl: "metalwork");
            C(Ta, "deadUnnamed", "never speak the names of the dead", 0.4f, "Piety+0.5");
            C(Ta, "noNightTravel", "never travel at night", 0.4f, "Tightness+0.5");
            C(Ta, "twins", "hold twins sacred", 0.3f, "Piety+0.5");
            C(Ta, "strangersBarred", "bar strangers from the shrine", 0.4f, "Openness-1.5");
            C(Ta, "purifyWarriors", "purify warriors after battle", 0.4f, "Martial+1 Piety+0.5");
            C(Ta, "landNotSold", "never sell land", 0.5f, "Property-1.5 Kinship+0.5");
            C(Ta, "noInterest", "never lend at interest", 0.4f, "Collective+1 Piety+0.5 Commerce-0.5");
            // ---- S. Craft speciality
            C(Cr, "weaving", "weave patterned cloth", 0.8f, "Display+0.5", "Open*1.5 Pastoral*1.5", themes: "Loom");
            C(Cr, "dyeing", "are known for their dyes", 0.5f, "Display+1", "Coast*1.5", themes: "Sea Loom");
            C(Cr, "pottery", "paint their pottery", 0.8f, "", gate: g => g.Sedentary, themes: "Clay");
            C(Cr, "metalwork", "are fine metalworkers", 0.6f, "", "Ore*3", gate: g => g.E(Env.Ore) >= 0.15f, themes: "Forge");
            C(Cr, "woodcarving", "carve wood", 0.7f, "", "Forest*2", gate: g => g.Wood, themes: "Grove");
            C(Cr, "masonry", "build in dressed stone", 0.5f, "", "Mountain*2.5", gate: g => g.Sedentary && g.E(Env.Mountain) >= 0.2f, themes: "Mountain Wall");
            C(Cr, "leather", "work leather", 0.6f, "", "Pastoral*2");
            C(Cr, "felt", "make felt", 0.5f, "", "Nomad*3 Cold*1.5", gate: g => g.Herds);
            C(Cr, "horseBreeding", "breed fine horses", 0.6f, "", "Horses*3", gate: g => g.Horses, themes: "Horse");
            C(Cr, "boats", "build boats", 0.6f, "", "Coast*2 River*2", gate: g => g.Water, themes: "Sea River");
            C(Cr, "goldwork", "work gold and gems", 0.3f, "Display+1.5");
            C(Cr, "basketry", "weave baskets and mats", 0.5f, "", "Floodplain*2 River*1.5");
            C(Cr, "saltMaking", "make salt", 0.5f, "", "SaltFlats*3 Coast*1.5", gate: g => g.E(Env.SaltFlats) >= 0.2f || g.Coast, themes: "Salt");
            // ---- T. Dress & ornament
            C(Dr, "tattoos", "tattoo themselves", 0.6f, "Wildness+0.5");
            C(Dr, "bodyPaint", "paint their bodies for rites", 0.5f, "Piety+0.5", "WarmWet*1.5");
            C(Dr, "hairCodes", "wear their hair by age and rank", 0.6f, "Tightness+1");
            C(Dr, "headCover", "cover their heads", 0.6f, "Tightness+0.5", "Arid*2");
            C(Dr, "rankColours", "wear colours by rank", 0.5f, "Hierarchy+1.5");
            C(Dr, "jewellery", "wear heavy jewellery", 0.6f, "Display+1.5");
            C(Dr, "masks", "wear masks in their rites", 0.4f, "Piety+1", themes: "Mask");
            C(Dr, "feltCoats", "wear felt and hide coats", 0.5f, "", "Cold*2 Nomad*2");
            C(Dr, "wraps", "wear light wraps", 0.5f, "", "WarmWet*2");
            C(Dr, "furs", "wear furs", 0.5f, "", "Cold*3 Forest*1.5");
            C(Dr, "mantles", "wear clasped mantles", 0.6f, "");
            C(Dr, "embroidery", "embroider their sleeves", 0.5f, "Display+0.5");
            // ---- U. Social institutions
            C(So, "ageSets", "form age-sets", 0.5f, "Collective+1");
            C(So, "bloodBrothers", "swear blood-brotherhood", 0.5f, "Honour+1.5", themes: "Oath");
            C(So, "fostering", "foster their children with allies", 0.5f, "Kinship+1");
            C(So, "debtBondage", "hold debtors in bondage", 0.4f, "Hierarchy+1 Property+1");
            C(So, "slavery", "enslave their captives", 0.3f, "Hierarchy+1.5 Martial+0.5", syn: "captives:3");
            C(So, "castes", "keep hereditary craft castes", 0.3f, "Hierarchy+1 Tradition+1");
            C(So, "headTaking", "take heads as trophies", 0.12f, "Martial+1.5 Honour+1", dark: true);
            C(So, "retainerBurial", "bury servants with their great dead", 0.08f, "Hierarchy+2 Display+1", dark: true);
            C(So, "infantExposure", "expose unwanted infants in hungry years", 0.08f, "Collective-0.5", "CropRisk*2", dark: true);
            C(So, "womensCouncil", "have a women's council", 0.5f, "Gender-2");
            C(So, "lineageKeepers", "keep lineage-keepers who know every ancestor", 0.5f, "Kinship+1.5", themes: "Ancestors");
            C(So, "epics", "sing long oral epics", 0.7f, "Learning-1", themes: "Song");
            C(So, "ritualSport", "play ritual sports", 0.4f, "");
            C(So, "sacredKing", "hold their chief sacred", 0.3f, "Hierarchy+1.5 Piety+1", gate: g => g.A(Axis.Hierarchy) > -0.2f);
            C(So, "householdShrines", "keep household shrines", 0.7f, "Kinship+1 Piety+0.5", themes: "Ancestors Hearth");
            C(So, "oracles", "consult oracles", 0.6f, "Piety+1.5", themes: "Mask");
            C(So, "duels", "fight duels for honour", 0.4f, "Honour+2");
            C(So, "sanctuary", "give sanctuary in their shrines", 0.5f, "Piety+1 Openness+0.5");
            C(So, "guards", "hire out guard companies", 0.3f, "Commerce+1 Martial+1");
        }
    }

    /// <summary>Themes (culture.md §1.3): land weights, value affinities, gates, and the concepts, gods and charges they bring.</summary>
    public static class Themes
    {
        public static readonly int Count = 32;
        public struct Def
        {
            public float Base; public (Env env, float mult)[] EnvW; public float[] Aff; public Func<GateCtx, bool> Gate;
            public MemoryKind? Memory; public string Concept, Charge, Phrase;
        }
        public static readonly Def[] All = new Def[32];

        static void T(Theme t, float b, string env, string aff, string concept, string charge, string phrase, Func<GateCtx, bool> gate = null, MemoryKind? mem = null)
        {
            var d = new Def { Base = b, Aff = new float[16], Gate = gate, Memory = mem, Concept = concept, Charge = charge, Phrase = phrase };
            var ew = new List<(Env, float)>();
            foreach (var part in env.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOf('*');
                ew.Add(((Env)Enum.Parse(typeof(Env), part.Substring(0, i)), float.Parse(part.Substring(i + 1), System.Globalization.CultureInfo.InvariantCulture)));
            }
            d.EnvW = ew.ToArray();
            foreach (var part in aff.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.IndexOfAny(new[] { '+', '-' });
                d.Aff[(int)(Axis)Enum.Parse(typeof(Axis), part.Substring(0, i))] = float.Parse(part.Substring(i), System.Globalization.CultureInfo.InvariantCulture);
            }
            All[(int)t] = d;
        }

        static Themes()
        {
            T(Theme.Wells, 0.6f, "Arid*4 Oasis*4", "Collective+0.5", "well", "well", "the wells", g => g.E(Env.Arid) >= 0.25f || g.E(Env.Oasis) >= 0.2f, MemoryKind.Drought);
            T(Theme.River, 0.8f, "River*3 Floodplain*2", "", "river", "wavy band", "the river", g => g.E(Env.River) >= 0.2f, MemoryKind.Flood);
            T(Theme.Sea, 0.8f, "Coast*4", "Commerce+0.5", "sea", "ship", "the sea", g => g.Coast);
            T(Theme.Rain, 0.6f, "Monsoon*3 CropRisk*2", "Piety+0.5", "rain", "cloud", "the rains", null, MemoryKind.Drought);
            T(Theme.Sun, 0.6f, "Open*2 Arid*1.5 Cold*1.5", "", "sun", "sun", "the sun");
            T(Theme.Stars, 0.5f, "Open*2 Arid*2", "Learning+0.5", "star", "star", "the stars");
            T(Theme.Storm, 0.5f, "Open*2 Coast*1.5", "Martial+0.5", "storm", "lightning", "the storm");
            T(Theme.Ice, 0.5f, "Cold*4", "", "ice", "snowflake", "the ice", g => g.E(Env.Cold) >= 0.4f);
            T(Theme.Hearth, 0.6f, "Cold*3", "Collective+0.5", "fire", "flame", "the hearth", null, MemoryKind.HardWinter);
            T(Theme.Mountain, 0.7f, "Mountain*4", "Tradition+0.5", "mountain", "mountain", "the mountains", g => g.E(Env.Mountain) >= 0.25f);
            T(Theme.Grove, 0.7f, "Forest*3", "Wildness+1", "tree", "tree", "the sacred groves", g => g.Wood);
            T(Theme.Hunt, 0.5f, "Forager*4 Forest*1.5", "Wildness+0.5", "deer", "antler", "the hunt");
            T(Theme.Horse, 0.6f, "Horses*4 Pastoral*2 Nomad*2", "Mobility+1", "horse", "horse", "the horse", g => g.Horses);
            T(Theme.Herd, 0.7f, "Pastoral*4 Nomad*2", "", "cattle", "bull's head", "the herds", g => g.Herds);
            T(Theme.Grain, 0.8f, "Plough*2 Richness*2", "", "grain", "sheaf", "the grain", g => g.Sedentary);
            T(Theme.Salt, 0.4f, "SaltFlats*4 Coast*1.2", "Commerce+0.5", "salt", "salt crystal", "salt", g => g.E(Env.SaltFlats) >= 0.2f || g.E(Env.Coast) >= 0.4f);
            T(Theme.Forge, 0.5f, "Ore*4", "", "iron", "hammer", "the forge", g => g.E(Env.Ore) >= 0.2f);
            T(Theme.Loom, 0.6f, "Open*1.5 Pastoral*1.5", "Display+0.5", "cloth", "spindle", "the loom");
            T(Theme.Clay, 0.5f, "Floodplain*2", "", "clay", "pot", "the potter's clay", g => g.Sedentary);
            T(Theme.Ancestors, 0.7f, "", "Kinship+1.5 Tradition+0.5", "ancestor", "hand", "the ancestors");
            T(Theme.Oath, 0.5f, "", "Honour+1.5 Commerce+0.5", "oath", "clasped hands", "the sworn oath");
            T(Theme.Feast, 0.5f, "Richness*2", "Display+2", "feast", "cup", "the feast", null, MemoryKind.Plenty);
            T(Theme.Wall, 0.4f, "Frontier*3", "Martial+0.5 Tightness+0.5", "wall", "tower", "the wall", null, MemoryKind.Raided);
            T(Theme.Blade, 0.4f, "Frontier*1.5", "Martial+2", "blade", "sword", "the blade", null, MemoryKind.RaidWon);
            T(Theme.Road, 0.4f, "", "Mobility+1 Commerce+1", "road", "road", "the road");
            T(Theme.Scales, 0.4f, "Coast*1.3 River*1.3", "Commerce+2", "market", "scales", "the market");
            T(Theme.Mask, 0.4f, "", "Piety+1.5", "mask", "mask", "the masks");
            T(Theme.Song, 0.5f, "", "Learning-1", "song", "harp", "song");
            T(Theme.Word, 0.4f, "", "Learning+1.5", "word", "eye", "the spoken word");
            T(Theme.Wings, 0.35f, "Open*1.5", "Wildness+0.5", "eagle", "bird", "the birds");
            T(Theme.Serpent, 0.3f, "WarmWet*2", "Piety+0.5", "serpent", "serpent", "the serpent");
            T(Theme.Bone, 0.3f, "", "Kinship+0.5", "bone", "skull", "the bones of the dead");
        }
    }

    /// <summary>Words for describing a culture in a few words (culture.md §7 culture card).</summary>
    public static class AxisWords
    {
        public static readonly string[] Pos = { "ranked", "clannish", "warlike", "mercantile", "tradition-bound", "welcoming", "proud", "communal",
                                                "devout", "roving", "men-led", "property-minded", "lavish", "strict", "wild-revering", "lettered" };
        public static readonly string[] Neg = { "equal-minded", "civic-minded", "peaceable", "self-sufficient", "inventive", "wary", "law-abiding", "independent",
                                                "worldly", "rooted", "women-led", "sharing", "frugal", "easy-going", "land-taming", "unlettered" };
    }
}
