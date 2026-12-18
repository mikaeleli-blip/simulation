using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Simulation.Settlements;
using UnityEngine;

namespace Simulation.Map
{
    /// <summary>One settlement as the map draws it.</summary>
    public struct MapSettlement
    {
        public int Id;
        public float X, Z;
        public Tier Tier; public CampKind Camp; public SFlags Flags; public Inst Inst;
        public int Population;
        public string Name;
        public Color Hue;            // people's colour (placeholder until culture.md)
        public Silhouette Sil;
        public MapIcon Icon;
    }

    /// <summary>
    /// Runs the settlement simulation (<see cref="SettlementSim"/>) on the game clock, right after the weather's daily
    /// step: Year-1 villages are placed once the weather is ready, then every day harvests, every month food and
    /// people, every year territory, clearing and new daughter villages. Feeds the map icons and the inspector.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class SettlementSystem : MonoBehaviour
    {
        public static SettlementSystem Instance { get; private set; }
        public SettlementSim Sim { get; private set; }
        public bool Ready { get; private set; }
        public string Status { get; private set; } = "Waiting for the weather…";
        public readonly List<MapSettlement> MapList = new List<MapSettlement>();

        WorldData world;
        GameClock clock;
        Task<SettlementSim> init;
        int builtVersion = -1;
        float nextRefresh;
        Color[] peopleColours = new Color[0];

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (clock != null && clock.Clock != null) clock.Clock.HourTick -= OnHour;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            world = WorldData.Current;
            clock = GameClock.Instance;
            if (world == null || clock == null) { Status = ""; enabled = false; }
        }

        void Update()
        {
            if (!Ready)
            {
                var ws = WeatherSystem.Instance;
                if (init == null && ws != null && ws.Ready)
                {
                    Status = "Settling the world…";
                    var w = world; var wm = ws.Model;
                    long day = clock.Clock.Hour / 24;
                    var inp = BuildInputs(w, wm);
                    init = Task.Run(() =>
                    {
                        var t0 = DateTime.UtcNow;
                        var sites = new SiteMap(inp);
                        var sim = new SettlementSim(sites, wm, 20260117UL);
                        var cores = WorldStart.Seed(sim, day);
                        sim.Totals(out int alive, out float people);
                        Debug.Log($"[Settlements] Year 1: {alive:N0} places, {people:N0} people in {cores.Count} core regions and scattered pockets ({(DateTime.UtcNow - t0).TotalSeconds:0.0} s)");
                        return sim;
                    });
                }
                if (init != null && init.IsCompleted)
                {
                    if (init.IsFaulted) { Debug.LogException(init.Exception); Status = "Settlements failed to start (see console)"; init = null; enabled = false; return; }
                    Sim = init.Result; init = null;
                    clock.Clock.HourTick += OnHour;
                    Ready = true; Status = "";
                }
                if (!Ready) return;
            }
            if (Time.unscaledTime >= nextRefresh || Sim.Version != builtVersion)
            {
                Refresh();
                nextRefresh = Time.unscaledTime + 0.25f;
            }
        }

        void OnHour(long hour)
        {
            if (hour % 24 != 0 || Sim == null) return;
            long day = hour / 24 - 1;
            if (day <= Sim.Day) return;
            Sim.StepDay(day);
        }

        static SiteInputs BuildInputs(WorldData w, Simulation.Weather.WeatherModel wm)
        {
            var rp = new float[w.Rivers.Length][]; var rq = new float[w.Rivers.Length][];
            for (int i = 0; i < w.Rivers.Length; i++)
            {
                var r = w.Rivers[i];
                var p = new float[r.Points.Length * 2];
                for (int k = 0; k < r.Points.Length; k++) { p[2 * k] = r.Points[k].x; p[2 * k + 1] = r.Points[k].y; }
                rp[i] = p; rq[i] = r.Discharge;
            }
            return new SiteInputs
            {
                WidthKm = w.Width, HeightKm = w.Height, Heights = w.Heights, HW = w.Width, HH = w.Height, MinH = w.MinH, MaxH = w.MaxH,
                Biome = w.Biomes, BW = w.BiomeW, BH = w.BiomeH, RiverPoints = rp, RiverQ = rq, Weather = wm
            };
        }

        // ---------------------------------------------------------------- the map's list

        void Refresh()
        {
            var st = Sim.St; var pop = Sim.Pop;
            if (peopleColours.Length != Sim.CultureList.Count)
            {
                peopleColours = new Color[Sim.CultureList.Count];
                for (int i = 0; i < peopleColours.Length; i++) { var c = Sim.CultureList[i]; peopleColours[i] = Color.HSVToRGB(c.Hue, c.Sat, c.Val); }
            }
            int year = clock.Clock.Year;
            MapList.Clear();
            for (int s = 0; s < st.Count; s++)
            {
                bool ruin = !st.Alive[s];
                if (ruin && (year - st.EndedYear[s] > 150 || st.Clan[s] != ClanKind.None)) continue;
                var m = new MapSettlement
                {
                    Id = s, X = st.X[s], Z = st.Z[s], Tier = st.Tier[s], Camp = st.Camp[s], Flags = st.Flags[s], Inst = st.Inst[s],
                    Population = ruin ? 0 : Mathf.RoundToInt(pop.Pop[s]), Name = st.Name[s],
                    Hue = st.Culture[s] < peopleColours.Length ? peopleColours[st.Culture[s]] : Color.gray,
                    Sil = st.Culture[s] < Sim.CultureList.Count ? Sim.CultureList[st.Culture[s]].Sil : Silhouette.Pitched
                };
                if (!ruin && pop.Nutrition[s] < 0.85f) m.Flags |= SFlags.Starving;
                m.Icon = MapIcons.For(m.Tier, m.Population, m.Inst, m.Flags, m.Camp);
                MapList.Add(m);
            }
            builtVersion = Sim.Version;
            var layer = SettlementLayer.Instance;
            if (layer != null) layer.SetSettlements(MapList);
        }

        // ---------------------------------------------------------------- text for the HUD

        /// <summary>One line of world totals under the clock.</summary>
        public string Summary()
        {
            if (!Ready) return Status;
            int alive = 0, villages = 0, hamlets = 0, towns = 0, cities = 0, markets = 0, clans = 0; double people = 0;
            var st = Sim.St;
            for (int s = 0; s < st.Count; s++)
            {
                if (!st.Alive[s]) continue;
                if (st.Clan[s] != ClanKind.None) { clans++; people += Sim.Pop.Pop[s]; continue; }
                alive++; people += Sim.Pop.Pop[s];
                if (st.Tier[s] == Tier.Village) villages++; else if (st.Tier[s] == Tier.Hamlet) hamlets++; else if (st.Tier[s] == Tier.Town) towns++; else if (st.Tier[s] == Tier.City) cities++;
                if ((st.Inst[s] & Inst.Market) != 0) markets++;
            }
            string t = (cities > 0 ? $"{cities} cit{(cities == 1 ? "y" : "ies")}, " : "") + (towns > 0 ? $"{towns} town{(towns == 1 ? "" : "s")}, " : "");
            return $"{people:N0} people · {t}{villages:N0} villages, {hamlets:N0} hamlets, {clans} nomad clans · {markets} markets · {Sim.FoundingsThisYear} new villages this year";
        }

        static string CauseWord(FoundingCause c) => c switch
        {
            FoundingCause.LandPressure => "short of land", FoundingCause.Hunger => "fleeing hunger", FoundingCause.Fission => "after a quarrel", _ => ""
        };

        static string MoveWord(MoveType m) => m switch
        {
            MoveType.Local => "nearby", MoveType.NextValley => "into the next valley", MoveType.FrontierLeap => "far into empty land", _ => ""
        };

        static string ClanWord(ClanKind k) => k switch
        {
            ClanKind.HorseLords => "horse lords of the cold steppe", ClanKind.Herders => "herders of sheep, goats and cattle",
            ClanKind.CamelTribe => "a camel tribe of the desert", ClanKind.Hunters => "a hunter band of the northern forest", _ => "nomads"
        };

        string DescribeClan(int s)
        {
            var st = Sim.St; var pop = Sim.Pop;
            var sb = new StringBuilder();
            sb.Append($"<b>{st.Name[s]}</b> — nomad clan, {pop.Pop[s]:N0} people: {ClanWord(st.Clan[s])}\n");
            AppendPeople(sb, s);
            { string realm = Sim.RealmLines(s, clock != null && clock.Clock != null ? clock.Clock.Year : 1); if (realm.Length > 0) sb.Append(realm).Append('\n'); }
            if (st.Clan[s] != ClanKind.Hunters)
            {
                float perHead = st.HerdSU[s] / Mathf.Max(1f, pop.Pop[s]);
                float c = st.HerdCond[s];
                string cond = c >= 0.6f ? "fat" : c >= 0.4f ? "in fair shape" : c >= 0.25f ? "<color=#e0a060>thin</color>" : "<color=#e07050>starving</color>";
                string wealth = perHead >= 60f ? "rich" : perHead >= 30f ? "enough to live on" : perHead >= 15f ? "<color=#e0a060>poor</color>" : "<color=#e07050>too few to live on</color>";
                sb.Append($"Herds: {st.HerdSU[s]:N0} sheep-units ({perHead:0} a head, {wealth}), animals {cond}\n");
                sb.Append($"Riders: {pop.MenOfFightingAge(s):N0} · moves with the seasons within ~{st.RangeKm[s]:0} km of its home pastures");
            }
            else sb.Append($"Lives by hunting, fishing and gathering within ~{st.RangeKm[s]:0} km");
            float n = pop.Nutrition[s];
            sb.Append(n >= 0.95f ? " · well fed" : n >= 0.85f ? " · lean" : " · <color=#e07050>hungry</color>");
            if (st.LastRaidYear[s] > 0) sb.Append($"\nLast raided the farmers in Year {st.LastRaidYear[s]}");
            return sb.ToString();
        }

        /// <summary>The name's meaning, the people, a few words about them, their faith (culture.md §7, language.md §7, religion.md §6).</summary>
        void AppendPeople(StringBuilder sb, int s)
        {
            if (!Sim.CulturesReady) return;
            string meaning = Sim.NameLine(s);
            if (meaning.Length > 0) sb.Append("<i>").Append(meaning).Append("</i>\n");
            sb.Append(Sim.CultureLine(s)).Append('\n');
            int c = Sim.St.Culture[s];
            sb.Append("<i>").Append(Sim.CultureSummary(c)).Append("</i>\n");
            string legends = Sim.LegendLine(c);
            if (legends.Length > 0) sb.Append(legends).Append('\n');
            sb.Append(Sim.FaithLine(Sim.St.Faith[s])).Append('\n');
        }

        /// <summary>Several lines about one settlement for the inspector.</summary>
        static string Times(float r)
        {
            string t = r >= 1.95f ? $"×{r:0.#}" : $"×{r:0.00}";
            return r >= 1.5f ? $"<color=#e0a060>{t}</color>" : r <= 0.67f ? $"<color=#9fd08a>{t}</color>" : t;
        }

        /// <summary>Grain and the goods people need, as d and as a multiple of the usual price; luxuries only where wanted.</summary>
        string PriceLine(int m)
        {
            var parts = new List<string>();
            float gr = Sim.St.GrainPrice[m] > 0f ? Sim.St.GrainPrice[m] : 1f;
            parts.Add($"grain {gr * Simulation.Economy.Goods.GrainD:0.00} d a kg ({Times(gr)})");
            for (int g = 0; g < Simulation.Economy.Goods.Count; g++)
            {
                float p = Sim.PriceAt(m, (Simulation.Economy.Good)g);
                if (p <= 0f) continue;
                float r = p / Simulation.Economy.Goods.Value[g];
                bool needed = Simulation.Economy.Goods.NeedHh[g] > 0f;
                bool none = m * Simulation.Economy.Goods.Count + g < Sim.OnHand.Length && Sim.OnHand[m * Simulation.Economy.Goods.Count + g] < 0.5f;
                if (none) { if (needed) parts.Add($"<color=#e07050>{Simulation.Economy.Goods.Name[g]}: none to be had</color>"); continue; }
                if (!needed && r < 0.3f) continue;                       // nobody here buys it
                parts.Add($"{Simulation.Economy.Goods.Name[g]} {p:0.#} d ({Times(r)})");
            }
            return string.Join(" · ", parts);
        }

        public string Describe(in MapSettlement m)
        {
            if (Sim == null || m.Id < 0 || m.Id >= Sim.St.Count) return $"<b>{m.Name}</b>";
            var st = Sim.St; var pop = Sim.Pop; int s = m.Id;
            var sb = new StringBuilder();
            string tier = (m.Flags & SFlags.Ruin) != 0 ? "Ruin" : m.Tier == Tier.Camp ? "Founding party" : m.Tier.ToString();
            if (!st.Alive[s])
            {
                sb.Append($"<b>{st.Name[s]}</b> — ruin, abandoned in Year {st.EndedYear[s]}");
                return sb.ToString();
            }
            if (st.Clan[s] != ClanKind.None) return DescribeClan(s);
            sb.Append($"<b>{st.Name[s]}</b> — {tier}, {pop.Pop[s]:N0} people in {pop.Households[s]:0} households\n");
            AppendPeople(sb, s);
            { string realm = Sim.RealmLines(s, clock != null && clock.Clock != null ? clock.Clock.Year : 1); if (realm.Length > 0) sb.Append(realm).Append('\n'); }
            int par = st.Parent[s];
            if (st.Cause[s] == FoundingCause.NomadsSettled) sb.Append($"Settled by a nomad clan in Year {st.FoundedYear[s]}\n");
            else if (par < 0) sb.Append("An old place, settled before Year 1\n");
            else
                sb.Append($"Founded Year {st.FoundedYear[s]} by settlers from {st.Name[par]}{(st.Alive[par] ? "" : " (now a ruin)")}, {CauseWord(st.Cause[s])}, {MoveWord(st.Move[s])}\n");
            float needMonth = pop.NeedKgDay[s] * 30.4f;
            float months = needMonth > 0 ? st.FoodKg[s] / needMonth : 0f;
            float n = pop.Nutrition[s];
            string eating = n >= 0.95f ? "well fed" : n >= 0.85f ? "tightening belts" : n >= 0.75f ? "<color=#e0a060>hungry</color>" : "<color=#e07050>famine</color>";
            sb.Append($"Food: {months:0.0} months of grain in store, {eating}");
            if (st.Harvests[s] > 0) sb.Append($" · last harvest {100f * st.LastYieldRatio[s]:0}% of normal");
            sb.Append('\n');
            string land = st.LandRatio[s] < 0.6f ? "plenty of land" : st.LandRatio[s] < 0.85f ? "land filling up" : st.LandRatio[s] < 1.0f ? "land nearly full" : "<color=#e0a060>crowded</color>";
            sb.Append($"Fields {st.ArableHa[s]:N0} ha of {st.UsableHa[s]:N0} ha usable within {st.Radius[s]:0.0} km · {land} ({100f * st.LandRatio[s]:0}% of holdings taken)");
            if (pop.Landless[s] >= 1f) sb.Append($" · {pop.Landless[s]:0} couples waiting for land");
            float hh = Mathf.Max(1f, pop.Households[s]);
            if ((st.Inst[s] & Inst.Market) != 0)
            {
                sb.Append($"\nMarket for {st.Hinterland[s]:N0} people within half a day, held {st.MarketYears[s]} years · {100f * st.NonFarmHh[s] / hh:0}% of households live by crafts and trade · buys {100f * st.ImportShare[s]:0}% of its food");
                if (st.FoodShortfall[s]) sb.Append(" · <color=#e0a060>short of grain</color>");
                if (st.Tier[s] == Tier.Village && st.UpStreak[s] > 0) sb.Append($" · on its way to becoming a town ({st.UpStreak[s]}/5 years)");
            }
            // resources within a day, what is short, trade
            var reach = new List<string>(); var lacking = new List<string>();
            for (int g = 0; g < Simulation.Economy.Goods.Count; g++)
            {
                var good = (Simulation.Economy.Good)g;
                if (Sim.Access(s, good) >= 77 && good != Simulation.Economy.Good.Stone || (good == Simulation.Economy.Good.Stone && Sim.Access(s, good) >= 128))
                    reach.Add(good == Simulation.Economy.Good.Cloth ? "wool" : Simulation.Economy.Goods.Name[g]);
                if (Simulation.Economy.Goods.NeedHh[g] > 0f && Sim.Met(s, good) < 0.9f)
                    lacking.Add($"{Simulation.Economy.Goods.Name[g]} ({100f * Sim.Met(s, good):0}% of needs)");
            }
            if (reach.Count > 0) sb.Append("\nWithin a day's walk: " + string.Join(", ", reach));
            if (lacking.Count > 0) sb.Append("\n<color=#e0a060>Short of " + string.Join(", ", lacking) + "</color>");
            if ((st.Inst[s] & Inst.Market) != 0 && s < Sim.TradeValue.Length && Sim.TradeValue[s] > 50f)
                sb.Append($"\nTrade: {Sim.TradeValue[s]:N0} d of goods a year · {Sim.TradeJobsOf[s]:0} households live by trade and export work");
            {
                int mk = Sim.MarketFor(s);
                if (mk >= 0) sb.Append(mk == s ? "\nPrices here: " : $"\nPrices at {st.Name[mk]}: ").Append(PriceLine(mk));
            }
            if (st.Dis[s] != Disease.None)
                sb.Append($"\n<color=#e07050>{char.ToUpperInvariant(SettlementSim.DiseaseWord(st.Dis[s])[0])}{SettlementSim.DiseaseWord(st.Dis[s]).Substring(1)} is raging here</color>");
            var built = new List<string>();
            if ((st.Inst[s] & Inst.Temple) != 0) built.Add("temple"); else if ((st.Inst[s] & Inst.Shrine) != 0) built.Add("shrine");
            if ((st.Inst[s] & Inst.Palisade) != 0 && (st.Inst[s] & Inst.StoneWall) == 0) built.Add("palisade");
            if ((st.Inst[s] & Inst.StoneWall) != 0) built.Add("stone walls");
            if ((st.Inst[s] & Inst.Harbour) != 0) built.Add("harbour");
            if (st.Guilds[s] > 0) built.Add(st.Guilds[s] == 1 ? "a guildhall" : $"{st.Guilds[s]} guildhalls");
            if ((st.Inst[s] & Inst.GreatTemple) != 0) built.Add("great temple");
            if ((st.Inst[s] & Inst.Council) != 0) built.Add("council");
            if ((st.Inst[s] & Inst.Fair) != 0) built.Add("yearly fair");
            if (built.Count > 0 || st.Project[s] != 0)
            {
                sb.Append("\nHas: " + (built.Count > 0 ? string.Join(", ", built) : "—"));
                if (st.Project[s] != 0) sb.Append($" · building {SettlementSim.ProjectName(st.Project[s])}");
            }
            if (st.Tier[s] >= Tier.Town)
            {
                if (Sim.IsCapital(s)) sb.Append($"\nCapital of a territory of {Sim.Region2Pop[s]:N0} people; regional town for {st.RegionPop[s]:N0} ({st.HubTowns[s]} town{(st.HubTowns[s] == 1 ? "" : "s")} look to it)");
                else if (st.HubId[s] < 0 && st.RegionPop[s] > st.Hinterland[s] + 1f)
                {
                    sb.Append($"\nRegional town for {st.RegionPop[s]:N0} people ({st.HubTowns[s]} town{(st.HubTowns[s] == 1 ? "" : "s")} look to it)");
                    if (s < Sim.CapitalOf.Length && Sim.CapitalOf[s] >= 0) sb.Append($" · looks to {st.Name[Sim.CapitalOf[s]]} as its capital");
                }
                else if (st.HubId[s] >= 0) sb.Append($"\nLooks to {st.Name[st.HubId[s]]} as its regional town");
                if (st.Tier[s] == Tier.Town && pop.Pop[s] >= 5000f) sb.Append($" · city functions {Sim.CityFunctions(s)}/6 (needs 3 and 10,000 people)");
            }
            if (st.LastRaidYear[s] > 0 && st.LastRaidedBy[s] >= 0)
                sb.Append($"\n<color=#e0a060>Raided by the {st.Name[st.LastRaidedBy[s]]} clan in Year {st.LastRaidYear[s]}</color>");
            if ((st.Inst[s] & Inst.Market) != 0) { }
            else if (st.MarketOf[s] >= 0 && st.MarketOf[s] < st.Count)
            {
                int mk = st.MarketOf[s];
                float dx = st.X[mk] - st.X[s], dz = st.Z[mk] - st.Z[s];
                sb.Append($"\nGoes to market at {st.Name[mk]} ({Mathf.Sqrt(dx * dx + dz * dz):0} km)");
            }
            return sb.ToString();
        }
    }
}
