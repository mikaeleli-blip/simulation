# Settlements: hamlets, villages, towns and cities

> **Build status: cities (Dec 18, 2026).**
>
> **Code:** `Core/Settlements/SettlementSim.Cities.cs` (central places, hub jobs, grain reach, city review) and
> `SettlementSim.Markets.cs` (jobs, town migration). The migration changes are listed in `population.md` §9, the
> grain reach and transit trade in `trade.md`.
>
> **Built:**
> - **Central places in two levels (§2.2).** Every market looks to the biggest town within 80 km as its regional town.
>   Every regional town looks to the biggest regional town within 250 km as its capital. A region counts everyone
>   linked to its markets.
> - **Hub jobs.** A regional town gets 5 % of its region's households as jobs. A capital gets the same for the other
>   regions of its territory. A fair or a harbour adds 30 %.
> - **Townsfolk services** grow with size, the urban economic base: 25 % of a town's non-farm households at 2,000
>   people, 50 % at 11,000.
> - **Town ⇄ City (§6.1)** as designed: 10,000 people and 3 of 6 functions for 5 reviews.
> - The map's hover text shows "Capital of a territory of N people", "Regional town for N" and "Looks to X as its
>   regional town".
>
> **Headless calibration (400 years, one seed):**
>
> | Year | People | Towns | Urban share | Biggest town | Cities |
> |---|---|---|---|---|---|
> | 50 | 320k | 6 | 1.3 % | ~970 | 0 |
> | 150 | 661k | 20 | 6.1 % | 3,900 | 0 |
> | 250 | 1.10M | 80 | 10.5 % | 7,600 | 0 |
> | 300 | 1.37M | 127 | 13 % | 10,150 | 0 |
> | 400 | 1.83M | 233 | 16 % | 11,700 | 3 |
>
> - **First city in Year 304**, the second in Year 335 and the third in Year 376 (each waits out 5 reviews at 10,000).
>   Each is the capital of its own territory of 70–85k people, more than 250 km from the next.
> - The pestilence waves knock the biggest towns back by 10–15 % each time.
> - **Against the targets:** the first city and the mature urban share (12–18 %) are on target. Two things are off:
>   - The urban share runs ahead early: 13 % at Year 300 against ~5–8 %.
>   - Cities stay small: ~1.8 % of people at Year 400 against 3–6 % at maturity.
> - **Why cities stay small:** no polity yet (§5.5 capital seat), and grain moves only from villages to markets. Rulers'
>   seats and merchant grain shipping by water should let the top cities pull ahead.


Part of the people/resources/settlements design set. Read `README.md` in this folder first: it fixes the shared
facts, vocabulary and units. This document owns **what each settlement tier is, how settlements are built
(households, land, institutions), how they run through the year, how they grow, change tier and die, the
per-settlement simulation loop and data layout, and how settlements show on the map.**

It leans on three sibling documents and does not re-design them:
- `population.md`: cohorts, births and deaths, food needs, labour (worker-days), migration, manpower.
- `resources.md`: resource ids, the farm system (rotation, seed, yield per hectare), production recipes, stocks,
  storage and spoilage, reference prices.
- `founding.md`: where and when new settlements appear, Year 1 start, nomadic clans (where they appear, where
  they migrate, when they settle).

---

## 1. Summary in plain words

- A **settlement** is a community that works the land around it. Most people live in **villages** of 15–100
  households (≈ 75–500 people) about 3 km apart, each farming the ring of fields within an easy walk.
  **Hamlets** are a handful of farms without their own temple. **Camps** are temporary or mobile: a founding
  party, herders, miners, or a **nomad clan** that moves with its herds.
- A **town** is not just a big village. It is a **market**: the place where the villages within a half-day's walk
  come once a week to sell grain and buy iron, cloth and salt. A quarter or more of its households do not farm,
  and it eats grain grown by others. Towns end up roughly 15–25 km apart.
- A **city** is a town that became a **regional hub**: 10,000+ people, long-distance trade, guilds, walls, a great
  temple, its own council. Feeding it takes the surplus of ~100 villages per 10,000 people, so big cities sit on navigable
  rivers or the sea. More people die in cities than are born there; they live on migrants from the countryside.
- When a village fills its land it clears woodland, farms harder, turns to crafts, and sends people away to
  found daughter villages or to move to towns. Villages that lose their people, land or safety decline and may be
  abandoned, leaving a ruin.
- Tiers change both ways, but slowly and only after conditions hold for years (hysteresis), so the map does not
  flicker. First towns appear after a generation or two; first cities after one to four centuries.
- Each settlement is one compact record (~205 bytes) updated cheaply: food daily, people and production
  monthly, decisions once a year (a month after its harvest). This scales to ~200,000 settlements.

---

## 2. The tiers: what each one is

Tier is decided by **function first, size second**. A 700-person farming village without a market is still a
Village; a 450-person place with a busy market and many craftsmen may already be a Town.

| Tier | What it does (function) | Typical size | Must have | Food |
|---|---|---|---|---|
| `Camp` | Temporary or mobile: founding party, nomad clan, herders' summer camp, miners, loggers, war camp. No fixed fields. | 5–2,000 people (one nomad clan record holds up to ~2,000, `founding.md` §8.2; a horde is several clan records sharing a `ClanId`) | nothing fixed | herds, hunting, carried stores, or supplied from outside |
| `Hamlet` | A few farms working their own fields. No temple, mill or market of its own; uses a nearby village for these. | 1–14 households (5–70 people) | well / water | self-sufficient |
| `Village` | A self-governing farming community: shared fields and commons, a headman, a shrine or temple. May have a mill, a smithy, even a weekly market. | 15–100 households (75–500 people); rarely up to ~1,000 | shrine or temple | self-sufficient, sells surplus |
| `Town` | A **central place**: the market of a hinterland of villages; crafts and services; ≥ 25 % of households not farming; imports food. "Market town" 500–3,000, "large town" 3,000–10,000. | 500–10,000 people | market (held ≥ 10 years) | imports 10–80 % |
| `City` | A **regional hub**: long-distance trade, guilds, walls, great temple, a council; feeds on the surplus of many towns' hinterlands, usually by water. | 10,000 – 100,000+ | 3 of the 6 city functions (§6.1) | imports ≥ 90 % |

### 2.1 Real sizes and shares (calibration targets)

- **Domesday England (1086)** names 13,418 places and 268,984 households, about 1.2–1.6 million people
  (Darby's estimate). That is about **20 households (~100 people) per named place** on average. ([Domesday Book])
- **England c.1290** had 4–4½ million people, **under 20 % in towns of every size**; London had fewer than
  75,000 people and nearly every other town fewer than 20,000. ([Campbell])
- **1377 poll tax** (post-plague) estimates: London ~35,000, York ~10,900, Bristol ~9,500, Coventry ~7,200;
  the 10th town ~4,400, the 20th ~2,900, the 40th ~1,350. So only three English towns were near 10,000. ([English towns by historical population])
- **Europe c.1300–1400**: a handful of giants (Paris 200,000+; Milan, Venice, Genoa, Bruges, Granada around
  100,000 by 1400), far more cities of 10,000–30,000, and most towns well under that.
  ([Largest European cities], [Urbanization in Europe])

**Game targets at maturity (several centuries in, a settled region):**

| Tier | Share of people | Share of settlement records | Average size |
|---|---|---|---|
| Camp (incl. nomads) | 1–3 % (2–5 % in the early centuries, `founding.md` §8.5) | ~3 % | 150 |
| Hamlet | 4–8 % | 35–40 % | 35 |
| Village | 65–75 % | 55–60 % | 250–350 (incl. outlying farms) |
| Town | 8–12 % | ~2 % | 1,500 |
| City | 3–6 % | < 0.1 % | 20,000 |

Urban share (Town + City) therefore lands at **12–18 %**, matching England c.1290. Early on it is far lower
(< 3 % at year 50, ~5–8 % by year 300). At 40 million people this gives ~160,000 records, inside the budget.

### 2.2 Spacing (central places)

| Level | Spacing between centres | Where the number comes from |
|---|---|---|
| Village / hamlet | **3–3.5 km** at full density | 13,418 Domesday places over England's ~130,000 km² ≈ one per 9.7 km², i.e. ~3.3 km apart on a hexagonal pattern |
| Place with a market | **~8–11 km** | Bracton's rule: a reasonable day's journey is 20 miles, divided into three parts (morning to get there, then trading, and by the usual reading the rest to get home), so a new market within 6⅔ miles (~10.7 km) of an old one harmed it ([Bracton], [Gazetteer]). 2,393 places with markets or fairs in England and Wales ([Gazetteer]) is ≈ one per 63 km², ~8.5 km apart. Skinner's Chinese standard markets: ~18 villages, ~7,000 people, ~50 km², farthest walk ~4.5 km, markets ~7.8 km apart ([Skinner]). |
| Town | **~15–25 km** | Christaller's marketing principle (K = 3): each higher-order centre's spacing is √3 × the level below ([Central place theory]). 8.5 × 1.73 ≈ 15 km; × 1.73 again ≈ 25 km. |
| Regional city | **~130–250 km** | Further K = 3 steps (44 → 76 → 132 → 228 km). England 1377: London–Bristol ~170 km, London–York ~300 km. |

These are not imposed. They emerge from the rules below (market range, competition between markets, supply
costs); the table is what calibration should reproduce in a mature region.

---

## 3. Settlement anatomy

### 3.1 Households by occupation

`population.md` owns people (cohorts) and households (≈ 5 people). This document **assigns households to
occupations** each yearly review, from land, institutions and market demand. Ten classes:

| Class | Who | Lives from |
|---|---|---|
| `Farmer` | holding ≥ ~3 ha arable (`resources.md`'s small, middling and full farmers) | own fields; sells surplus |
| `Smallholder` | cottar, < ~3 ha | own garden/plot + wage work at harvest + by-crafts |
| `Herder` | shepherds, cattle and horse herders | animals on pasture/commons |
| `Fisher` | lake, river, sea | catch (needs `Site.Coast/Lake/River`) |
| `Craft` | smith, miller, carpenter, potter, weaver, tanner, baker, brewer, mason… | recipes in `resources.md` |
| `Trade` | merchants, carters, innkeepers, boatmen; money changers and lenders where coin circulates (`currency.md` §5.4, §7) | margins on goods moved; changing fees, interest |
| `Clergy` | priests, temple servants | tithe |
| `Warrior` | lord/chief and retainers, garrison | tribute and rents |
| `Labourer` | landless wage workers | wages (in grain or coin; coin share from `currency.md` `PayInCoinShare`) |
| `Poor` | widows, sick, beggars | alms, kin |

Typical mix (design estimates; tune in calibration):

| Class | Hamlet | Village | Market town | Large town | City |
|---|---|---|---|---|---|
| Farmer + Smallholder | 90 % | 75–85 % | 20–40 % | 10–20 % | < 5 % |
| Herder / Fisher | 5–10 % | 3–10 % | 2–5 % | 2 % | 1–2 % |
| Craft | 0–3 % | 4–10 % | 30–40 % | 35–45 % | 40–45 % |
| Trade | 0 | 0–2 % | 8–12 % | 10–15 % | 15–20 % |
| Clergy | 0 | ~1 hh per 50–100 hh | 2–3 % | 3–4 % | 4–6 % |
| Warrior | 0 | 0–2 % | 1–3 % | 2–3 % | 2–4 % |
| Labourer + Poor | 0–5 % | 3–8 % | 10–20 % | 15–25 % | 20–30 % |

Allocation rule (yearly): farmers fill the land (§3.2); each institution needs its staff (a mill needs 1 miller
household, a smithy 1 smith, clergy as `religion.md` §3.3 `ClergyWanted(s)` asks — 1 per temple village, ~2–3 %
in towns, more with a great temple, × `culture.md` `ClergyShareMult`; warriors × `WarriorShareMult`; a market
supports traders ∝ its hinterland); remaining craft and
trade slots follow **market demand** from the settlement plus its hinterland (`resources.md` recipes say which
craft makes what). Households that find no slot become `Labourer`, then `Poor`, and push emigration.
Non-farm share = 1 − (Farmer + Smallholder + Herder + Fisher) / total.

### 3.2 Land around a settlement

Land uses (hectares): `Arable` (includes the fallow part of the rotation), `Meadow` (hay), `Pasture` (permanent
grass and commons), `Woodland` (fuel, timber, pannage), `Garden` (tofts, crofts, orchards), `Built`.
The farm system in `resources.md` turns these hectares and the weather cell's crop into harvests; this document
owns **how much land a settlement holds and of what kind**.

**Sizing the holding.** Using the shared crop model and the canonical needs of `population.md` and seed rates of
`resources.md`:

- Food need ≈ 242 kg grain-equivalent per person-year (≈ 2,190 kcal/day); a household of ≈ 4.7 ≈ 1.15 t.
- Plus tithe (0–10 % by faith, `religion.md` `TitheShare`; ~10 % for organised faiths), storage loss ~5–10 %,
  some feed grain for draught animals → **~1.5 t net per household**
  (more if the household brews: ale costs ~5 kg of barley per kg GE it supplies, `resources.md` §5.1).
- Normal gross yield 0.6–1.0 t/ha (crop model), minus seed (per crop, `resources.md` §4.2: wheat 160 kg/ha,
  barley/oats 200, pulses 180) and with lower factors for oats and pulses → `Farming.NetKcalPerArableHa`.
- Sown share of arable: 0.5 under a two-field rotation, 0.67 under three-field (one third fallow each year
  ([Manorial economy])) → **≈ 0.35 t net per arable hectare** (three-field, temperate forest soil,
  `resources.md`; ~0.3–0.42 across cells).
- **Subsistence arable ≈ 4–5 ha per household.** A real half-virgate was ~15 acres (6 ha) and a virgate ~30
  acres (12 ha) — the land one plough-share could till in a year ([Virgate]); actual virgates ran 12–40 acres
  ([Milton Abbas]).

**Land budget per farming household** (the default the settlement claims):

| Use | Frontier ("comfortable") | Full land ("squeezed") | Why |
|---|---|---|---|
| Arable | **8–10 ha** (≈ 2 × subsistence) | **4–5 ha** (1.0–1.1 × subsistence) | food, seed, surplus, bad-year buffer |
| Meadow | 0.75 ha (× winter factor) | 0.4 ha | hay for oxen over winter; winter factor 0.3 (Mediterranean) to 1.5 (boreal), from snow-cover days |
| Pasture / commons | 4 ha | 2 ha | oxen share, cows, sheep, pigs |
| Woodland | 2–3 ha | 1 ha | firewood, timber, pannage |
| Garden + built | 0.3 ha | 0.25 ha | vegetables, house, yard |
| **Total** | **~15–18 ha** | **~8 ha** | |

Between the two columns sits `resources.md`'s **middling** household (`Land.NeedPerHousehold`: 6 ha arable, 1 ha
meadow, 3 ha pasture, 2 ha woodland, 0.2 ha garden ≈ 12 ha in the temperate heartland, scaled by climate). The
middling total is the unit of `HouseholdCapacity` (§4.3): at L = 1 every farm household has a middling holding;
at L ≈ 0.6 the comfortable one; at L ≈ 1.5 the squeezed one.

Non-farming households need only garden + built land (0.05 ha in towns, ≈ 200 households/km² of built area for a
dense walled town). Herder households need pasture: 10–30 ha each depending on the cell's `Pasture` growth.

Check against reality: England c.1300 had ~850,000 households on ~13 million ha, i.e. ~15 ha of land each
including uplands, waste and towns, consistent with the "squeezed" budget on usable land. Domesday 1086 land
use was roughly 35 % arable, 25 % pasture and meadow, 15 % woodland, 25 % other ([Domesday life]).

**Territory and walking distance.** People walk to their fields. Most cultivated land lies within 1–2 km of a
pre-modern settlement, with an outer limit around 5 km; one hour's travel is a practical maximum
([Cucuteni-Trypillia catchment]). The game models a territory as a circle of radius `r` around the centre:

- `UsableHa = π r² × 100 × UsableFrac` where `UsableFrac` removes water, glacier, bare rock and slopes
  > 25 % (read from `founding.md`'s 2 km site raster, which has slope, water and biome per 2 km cell).
- **Distance factor** on field work and yield: 1.0 up to 1.5 km, then −10 % per further km; averaged over the
  territory's area: `r = 2 km → 0.99, 3 km → 0.94, 4 km → 0.88`.
- **Max radius 3 km** for Hamlet/Village; Towns/Cities also farm up to 3 km ("town fields") and import the rest.
  Wider than that, founding a daughter settlement is cheaper than walking (pressure → `founding.md`).
- **Neighbours split the land**: `r ≤ 0.5 × NeighbourKm` (distance to the nearest other settlement centre).
  With villages 3.3 km apart, each gets ~1.65 km and ~850 ha, like Domesday England.
- The **land ledger** is `founding.md`'s 2 km claim map (`LandClaims`, one owner per 2 km cell of 400 ha): a
  settlement claims the nearest free 2 km cells, within r, until it holds its target usable hectares; a cell owned
  by another settlement cannot be claimed (this enforces the neighbour split). There is no second, per-16 km
  ledger; `founding.md`'s frontier table (free good ha per 16 km cell) is the same data summed.

Natural village size then falls out: a 2 km territory (~1,000 usable ha) holds ~65 comfortable or ~125 squeezed
farming households; a 3 km territory 150–280. That is why villages top out around 100–500 people.

### 3.3 Buildings and institutions

Institutions are flags plus a build project. Costs are in worker-days (wd, from `population.md` labour) and
`resources.md` ids in its units (`timber` in m³, `stone` in t, `iron` in kg or t, `lime` in kg; millstones are
`stone`). Where `resources.md` §5.3 has a `BuildingBill` (mill, granary) its bill is used; the other costs are
design estimates to tune, not sourced figures.

| Institution | Min tier | Needs | Cost (approx.) | Does |
|---|---|---|---|---|
| `Well` | Hamlet | groundwater or spring/stream | 30 wd | water; lowers town disease (§5.4) |
| `Shrine` | Hamlet | — | 40 wd, 3 m³ timber | gathers a community; promotes Hamlet → Village |
| `Temple` (parish) | Village | ≥ 15 hh | 1,500 wd (timber) / 6,000 wd + 300 t stone (stone) | priest household, tithe, records, festival; small attractiveness bonus |
| `Mill` | Village | stream or river (`Site.River`), later wind | `resources.md` watermill bill: 500 wd (200 skilled), 15 m³ timber, 200 kg iron, 2 t `stone` (millstones) | grinds grain, saves household labour (+ ~5 % labour); 1 miller hh. Domesday: 5,624 mills for 268,984 households ≈ one per ~48 households ([Domesday Book]) |
| `Smithy` | Village | iron supply (trade or local) | 100 wd, 4 m³ timber, 200 kg iron | tools/plough shares: removes a yield penalty (−5 %) for villages without access to a smith within 1 day |
| `Granary` | Village | — | `resources.md` granary/barn bill: 80 wd, 10 m³ timber, 4 t straw, 5 kg iron | raises storable food, cuts spoilage (`resources.md` rates) |
| `Market` | Village | central place test (§5.1) | 80 wd (square, cross, stalls) | weekly market; links hinterland; trade households; tolls |
| `Fair` | Town | market ≥ 20 yr, hub links | 0 (a right/date) | yearly fair, draws traders from 3–10 days away (economy hook) |
| `Inn` | Village (on a route) | traffic | 300 wd | lodging; Trade household; boosts traffic score |
| `Bridge` | Village | `Site.Ford` or river ≤ 2,000 m³/s | timber 1,000–5,000 wd; stone 10,000–60,000 wd (scales with width ≈ 5·√Q m) | route node: big centrality bonus; tolls |
| `Palisade` | Village | — | ~3 wd per metre of circuit (bank, ditch, stakes) | defence ×1.5 vs raids |
| `StoneWall` | Town | stone, lime | ~60–100 wd per metre (a 2 km circuit ≈ 150,000 wd, built over decades) | defence ×4; city function; slight crowding penalty |
| `Keep` (motte/timber) | Village | a `Warrior` household (lord) | 10,000–25,000 wd | lord's seat; refuge; politics hook |
| `Castle` (stone) | Town | lord + stone | 100,000–300,000 wd | strong defence; seat of power |
| `Guildhall` | Town | ≥ 30 hh in one craft family | 3,000 wd | a guild: craft quality/price control; city function |
| `GreatTemple` | Town | ≥ 5,000 people | 200,000 wd – 1,000,000+ wd, decades | city function; big attractiveness bonus |
| `Harbour` (quay) | Village | `Site.Coast/Navigable` | 2,000–20,000 wd | water transport links (§6.2); Fisher/Trade households |
| `Council` | Town | ≥ 2,000 people, Trade ≥ 8 % | — (a body) | self-government; city function; politics hook |
| `Charter` | Town | granted by a lord (later politics) | — | protected market, lower tolls, town rights |

**Build decisions** (yearly review): a settlement starts at most one project per year from a priority list
(water → shrine/temple → mill → granary → smithy → market → defences → prestige; each candidate's priority ×
`culture.md` `BuildBias` — temple, granary, market, palisade, guildhall — so a devout people builds its temple
before its mill and a raided one its palisade first), only if it has spare
worker-days in the slack seasons (winter, after sowing) and the materials in stock or within reach of its market.
Projects advance monthly with the labour actually spent; a famine or raid pauses them. Burned or abandoned
institutions decay: timber after ~30 years without upkeep, stone after ~150. Houses are not a project: each new
household (marriage, arrival) costs one `resources.md` peasant-house bill (6 m³ timber, 3 t straw, 3 kg iron,
60 wd), paid from stock and slack-season labour at the yearly review.

---

## 4. How a village works through the year

### 4.1 The yearly round

Events key off the **crop model's own stages and harvest day for the settlement's cell**, not fixed dates, so a
northern spring-grain village harvests weeks after a southern winter-wheat one. Example for a temperate
winter-grain cell (Month 4 day 1 = day 90, the game's start):

| Months (days) | Fields | Animals | Village life (labour) |
|---|---|---|---|
| 1–3 (0–89) | winter grain dormant | stalled, on hay | threshing, crafts, wood-cutting, clearing (assarting), building |
| 4–5 (90–150) | spring ploughing and sowing (three-field) | lambing, calving; out to pasture | stores fall: start of the **hungry gap** |
| 6–7 (151–211) | weeding; **haymaking** (meadow → hay) | full pasture | hungry gap peaks just before harvest |
| 8 (212–242) | **harvest** (crop-model event) | stubble grazing after | all hands; towns send labourers out; labour bottleneck |
| 9–10 (243–303) | autumn ploughing, **sowing winter grain** | fattening | tithe and dues paid; fairs; trade with the market town |
| 11–12 (304–364) | — | **slaughter** what the hay cannot carry | salting; pigs to woodland pannage; building, assarting |

### 4.2 What the simulation does

- **Daily**: nothing of this document's own. The food ledger is `resources.md`'s (§8: pantry, eaten vs need,
  `ReportEaten`); spoilage is monthly there. When food will not last to the next harvest + 60 days, the
  settlement buys at the market or rations (`population.md` §6.2).
- **Harvest event** (the day the cell's `CropModel` sets `LastHarvestDay`): `resources.md` computes the harvest
  (sown ha × `LastYield` × crop factor × `Soil` × this document's distance factor × reaped share) and sets aside
  seed; then this document books tithe (`religion.md` `TitheShare(s)`, into the temple reserve, §4.3 there) and
  tribute (`TributeShare`); the rest is stored. Hay and grazing follow the cell's `Pasture`.
- **Monthly**: demography, craft production, construction, market exchange (§5.3).
- **Yearly review** (harvest + 30 days, §9.1): occupations, land, pressure, founding check, buildings, tier,
  market link (§9.4).

### 4.3 Carrying capacity and pressure

Two numbers, with different jobs:

```
// 1. Land: how many households can get a holding (population.md marriage, founding.md daughters, §4.4 responses)
HouseholdCapacity = FarmHoldings + NonFarmSlots
  FarmHoldings  = AvailableUsableHa / Land.NeedPerHousehold(cell, tier, diet).Total    // middling ≈ 12 ha temperate
  AvailableUsableHa = usable ha within the current territory radius r that this settlement owns or that is
                  still free on the claim map (§3.2); r starts at min(2 km, ½·NeighbourKm) and widens to ≤ 3 km
                  under pressure (§4.4)
  NonFarmSlots  = Craft + Trade + Clergy + Warrior + Fisher + Herder slots from the yearly occupation
                  allocation (§3.1): jobs, never "anyone who comes" (population.md §3.4)
  Nomad camps:    HouseholdCapacity = Herds.SheepUnits(s) / 150      (resources.md §4.4: 30 SU per person)
LandRatio L     = Households / HouseholdCapacity     (computed by population.md; stored here as Pressure)
Openings        = max(0, HouseholdCapacity − Households), split into free holdings and unfilled non-farm
                  slots; 0 while FoodShortfall is set. Read by population.md §9 migration.

// 2. Food: how many people the land feeds in a normal year (abandonment, famine diagnostics, UI)
NetPerArableHa = Farming.NetKcalPerArableHa(cell, rotation, Soil) × DistanceFactor(r) × (1 − tithe − loss)
                 // resources.md: SownShare × Σ crops (NormalYield × factor − seed)
K (people)     = (ArableHa × NetPerArableHa + AnimalFood(PastureHa, MeadowHa)) / NeedPerPerson
FoodPressure   = Population / K
```

`NormalYield` is the crop model's running average for the cell (not last year), so K is stable; bad years hit
stocks, not K. `AnimalFood` (milk, meat as grain-equivalent) comes from the farm system. With villages ~3.3 km
apart (r ≈ 1.65 km) `HouseholdCapacity` is ~57 farm households (~270 people at L = 1); a free-standing village
with r = 2 km has ~84.

### 4.4 When land runs out

Responses, in the order a real village would try them (yearly review):

| Land ratio L | Response |
|---|---|
| L < 0.6 | Comfortable. Large holdings, long fallows, surplus sold. Growth limited by people, not land. |
| 0.6 – 0.85 | **Expand arable inside the territory**: convert pasture or woodland using slack-season labour at `resources.md`'s `clear_land` costs (break grassland sod: 3 heavy ploughings + 5 wd/ha; scrub ~30 wd/ha; **assarting** forest ~80 wd/ha; wetland drainage 150+ wd/ha, this document's estimate). Keep ≥ 1.5 ha pasture/commons and ≥ 0.5 ha woodland per household or the village loses draught animals and fuel. Daughter founding is already possible from L = 0.7 (`founding.md` §4). |
| 0.85 – 1.0 | **Widen the territory** up to the max radius / neighbour split. **Intensify**: higher sown share if the climate allows (two-field → three-field), more labour per ha (+5–10 % yield). Holdings shrink; more Smallholders. **Crafts and wage work** grow if a market is in reach. **Emigration** becomes common: `EmigrantsReady` (= `population.md`'s `HouseholdsWantingLand`) households are offered to `founding.md` (daughter hamlet/village) and to `population.md` migration (to towns). |
| > 1.0 | Holdings below middling; with `FoodPressure` > 1 every bad harvest is a famine (`population.md`). Out-migration accelerates; marriage is delayed (`population.md`). |

**Soil**: the per-settlement `Soil` multiplier is stored here (§9.2) but its rule is `resources.md` §4.2's
(range 0.6–1.15, new land 1.15, drifting each year toward a target set by manure, pulses and fallow; marling +0.1).

### 4.5 Decline and abandonment

Causes (from real deserted villages: more than 3,000 in England, mostly abandoned in the 15th century; floods,
sand, erosion, plague hastening an earlier decline from exhausted soils, and later conversion of fields to sheep
pasture and lords' parks ([Deserted medieval village])):

| Cause | Mechanism |
|---|---|
| Famine | repeated shortfalls (stock < 0 two years in a row): deaths and flight (`population.md`) |
| Plague / epidemic | `population.md` mortality; denser places hit harder (§5.4) |
| Exhausted land | `Soil` < 0.8 with `FoodPressure` > 1 → yield falls, emigration |
| Raids / war | stocks taken, institutions burned, people killed or flee; defence from palisade/walls/keep |
| Pull of better land or towns | migration out (`population.md`) when another place is much more attractive |
| Flood / river change | later weather events (roadmap) |
| Land-use change | a lord turns arable to pasture (politics, later) |

**Abandonment rule** (yearly): if households < 2 (the same threshold as `founding.md` §6.4's pioneer rule, so
2-household fishing or ford hamlets can exist), or population < 30 % of its 20-year peak *and* `FoodPressure` > 1.2, the
remaining people move to the parent settlement or the nearest village within a day (`population.md` moves
them), the record becomes a **ruin**: institutions decay, arable reverts to pasture over ~10 years and to woodland
over ~40–60 years (unless a neighbour claims it). Ruins stay as records for 150 years (history and map) and are
attractive sites for refounding (`founding.md`).

---

## 5. How towns work

### 5.1 The market comes first

A town is born as a **market**. The `Market` institution appears at a Village or Town when:

1. **Central place test.** `Centrality = Σ pop_j × w(t_j)` over all settlements j (including itself) where
   `t_j` is the one-way foot travel time; `w = 1` up to 1/3 day (10 km effective: walk in the morning, trade at
   midday, walk home, as in Bracton's rule), falling linearly to 0 at 1/2 day (15 km). Multiply by **site
   bonuses**: ford or bridge ×1.3, river confluence ×1.2, natural crossroads/route node ×1.2 (pass foot,
   valley junction; later: emerging roads), navigable river ×1.3, harbour ×1.5. Market forms when
   **Centrality ≥ 1,000 people**.
2. **No rival market within 10 km effective** (Bracton's 6⅔). If there is one, the new market may form only if
   its centrality is ≥ 1.5 × the rival's; then the two compete (below).
3. The place is the **most central** of the candidates around it (highest centrality within 10 km), with
   seeded-random tie-breaking.

Markets are weekly: medieval grants fixed one weekday for the market and a few days a year for a fair, and tolls
were charged on goods brought to sell, with stall fees on top ([Mediaeval markets and fairs]). In the game the
weekly market is when the monthly exchange (§5.3) is booked; the fair is a yearly long-distance trade event.

**Competition**: each settlement attends the market with the lowest travel time (tie → bigger market). A market
whose attending hinterland stays < 500 people for 10 years closes. Later, a lord's **charter** protects a market
(rivals within 10 km cannot form) — this is the politics hook; it is not required for a market to exist.

### 5.2 Village → Town

Checked at the yearly review; all must hold for **5 consecutive reviews**:

| Condition | Threshold |
|---|---|
| Population | ≥ 500 |
| Market | held ≥ 10 years |
| Hinterland (people attending its market) | ≥ 1,500 |
| Non-farming households | ≥ 25 % |
| Food imported via its market | ≥ 10 % of its consumption over the last 3 years |

Why these produce towns at a "generation or two": a market village draws craftsmen and the surplus young people
of its hinterland (it has jobs: `Attractiveness` below), so it grows several times faster than the villages around
it. Each Year-1 core has a **dense heart** of ~2,500–3,000 people within ~15 km (`founding.md` §3.2), which
passes the market test within the first decade and reaches a town in **25–60 years** (the market village must
still grow to 500 and the hinterland to 1,500 attending). Without such hearts the cores' start density
(~0.5 people/km²) gives a centrality of only ~250 and no town for 150+ years. Calibration target: in ≥ 80 % of
seeds the first Town appears between Year 25 and Year 60 BE.

### 5.3 Town economy

- **Market exchange** (monthly, before the economy milestone replaces it with prices): each linked settlement
  offers its grain surplus above (needs until next harvest + 60-day carry-over, i.e. `population.md`'s
  `SurplusAllowed`) × `SellShare` (default 0.5) × `currency.md` `ExchangeFriction` (0.7 barter … 1.05 coin + credit), and
  asks for goods it lacks (iron, salt, cloth, tools). The town buys food for its deficit and sells craft goods,
  at `resources.md` reference prices. Unmet town demand raises a `FoodShortfall` signal → migration stops,
  `population.md` hunger. Real small towns traded mostly locally: about half the places their traders dealt with
  lay within 10 km, and Wiltshire manors sold grain within ~17 km ([Market towns and the countryside]).
- **Crafts** follow demand from the town plus its hinterland, using `resources.md` recipes. Each craft has a
  threshold (Christaller's "threshold": the smallest market that supports it ([Central place theory])): e.g. a
  smith ~150 households, a tanner or potter ~400, a goldsmith or bookbinder ~5,000 (design numbers;
  `resources.md` may refine).
- **Town fields**: towns still farm up to 3 km around them; in small market towns many households are part-time
  farmers.
- **Attractiveness** (for `population.md` migration): the pull is computed by `population.md` §9 from this
  document's `Openings(s)` (unfilled holdings and craft/trade/labour slots, §4.3; zero while `FoodShortfall` is
  set) plus its town bonus. Towns pull the young and the landless from villages under pressure. The stored
  `Attractiveness` field is that value cached for the UI.

### 5.4 Town health: towns are population sinks

Before modern sanitation, cities usually had more deaths than births and needed a steady stream of migrants just
to hold their size ([Cities, demographic history]). Even in Victorian England, life expectancy at birth was 5–10
years lower in large towns than small ones, and 5–10 years lower again in small towns than in the countryside
(same source).

The urban mortality penalty is `population.md` §3.4's `UrbanMult` (by size: ×1.00 at 2,000 people, 1.15 at
4,000, 1.30 at 8,000, 1.45 at 16,000, 1.60 at 32,000, 1.75 at 64,000+, × (1 − 0.3·`Sanitation`)). This document
supplies only **`Sanitation(s)`** (−0.3 … 1):

| Condition | Sanitation |
|---|---|
| Base | 0 |
| `Well` or a clean water source (spring, river upstream of the town) | +0.15 |
| Walled and crowded (> 150 hh/km² built) | −0.15 |
| Culture: a water-purity taboo (`culture.md` `SanitationMod`) | +0.1 |
| Drains, conduits, public fountains (later institutions) | up to +0.5 more |

Result (from `population.md`): natural change ≈ 0 at ~3,000 people, −0.1 %/yr at 4,000, −0.8 % at 16,000 and
−1.4 % at 64,000+, so towns of ~4,000+ and all cities grow only by immigration. Epidemics spread faster with size
and trade links (`population.md` §8).

### 5.5 Town governance (hook)

A Town has a **headman/reeve** (notable). At ≥ 2,000 people with ≥ 8 % Trade households a `Council` of leading
burghers forms. Once polities exist, a lord may grant a `Charter` (protected market, lower tolls, self-government)
in exchange for a yearly payment: that is the politics milestone's decision; the settlement exposes the flags.

---

## 6. How cities work

### 6.1 Town → City

All must hold for **5 consecutive reviews**: population **≥ 10,000**, and at least **3 of 6 city functions**:

1. **Walls**: `StoneWall` complete.
2. **Guilds**: ≥ 2 `Guildhall`s (organised crafts).
3. **Self-government**: `Council` (and later a `Charter`), or the seat of a ruler (capital).
4. **Great temple**: `GreatTemple` complete.
5. **Long-distance trade**: a `Fair`, or ≥ 20 % of its trade value with places > 5 days away, or a `Harbour`.
6. **Regional hub**: ≥ 3 Towns whose `HubId` is this settlement.

Calibration target: first City between Year ~150 and ~400; a mature region with a few million people has one
City per ~130–250 km.

### 6.2 The supply problem

**Food.** A city of 10,000 eats ~2,400 t of grain-equivalent a year (242 kg per head, `population.md`), plus ale,
horses' oats and seed for its own fields: call it ~3,000 t. Villages sell perhaps 20–30 % of their harvest. With
~0.35 t net per arable hectare (`resources.md`):

| City | Grain needed | Arable in the supplying villages (25 % marketed) | Rural people in those villages (6 ha arable per hh of 4.7) | Radius if land on all sides, arable ≈ 35–40 % of land |
|---|---|---|---|---|
| 10,000 | ~3,000 t/yr | ~34,000 ha | ~27,000 | ~17 km (under a day by wagon) |
| 50,000 | ~15,000 t/yr | ~171,000 ha | ~134,000 | ~38 km (1½–2 days) |
| 100,000 | ~30,000 t/yr | ~343,000 ha | ~270,000 | ~54 km (2–3 days) — needs water transport |

So a city of 10,000 lives off roughly a hundred villages. London (60,000–100,000 people c.1300) drew its grain
mainly from the Thames valley and estuary, and up the east coast in dear years ([London's hinterland]).

**Transport cost** (until the economy milestone sets real prices, use this as the cost of moving bulk food, in
grain-equivalent, so that the supply radius is physical):

- **Overland by wagon: ~0.33 % of the load's value per effective km** (terrain-weighted with
  `Travel.TerrainCost(…, TravelMode.Wagon)`): 100 km costs about a third of the grain. Derivation: one cart
  (~0.6 t), two horses and a carter cost ~20–25 kg of grain-equivalent a day in fodder, keep and wages; 22 km a
  day; empty return. That is close to the Roman figure (carting wheat 100 Roman miles ≈ 148 km cost about 55 %
  of its value, against ~1.3 % by sea ([Roman transport costs])) and probably on the dear side for 14th-century
  England, where Masschaele's cost series suggested road carriage was comparatively cheap ([Masschaele],
  [Low Countries transport]). Tune down if cities grow too slowly.
- **River**: downstream 1/6 of the land rate, upstream 1/3. **Sea / coast**: 1/15 of the land rate, plus ~2 %
  per transshipment (loading, harbour). These ratios are design values. For scale: around 1300, carrying a
  quarter of wheat to London cost ~3d from a Thames-side manor near the head of navigation but ~9d from Witney,
  further from navigable water ([Galloway]).

Consequences the rules must reproduce: cities above ~30,000–40,000 grow only on navigable rivers or coasts;
land-locked cities stall where the cost of the marginal grain makes them unattractive (`FoodShortfall`); a bad
harvest in the hinterland hits the city first (it buys last and dearest).

**Fuel and fodder.** The von Thünen pattern: around a city, perishables (vegetables, milk) and heavy, bulky
goods are produced closest; firewood is heavy, so woodland sits in the second ring, grain further out, and
livestock, which walk to market, outermost ([von Thünen]). Around London, firewood was worth carting overland
only ~18–20 km ([London's hinterland]). Settlements expose their demand; `resources.md` and the economy decide
where supply comes from.

**Specialisation.** Villages near a city shift land use: market gardens and dairy inside ~5 km, managed
woodland in the next ring, cash grain beyond. Implement as a land-use bias on villages whose `HubId` is a City,
by travel time (yearly review).

### 6.3 City mortality sink

Cities take `population.md`'s urban penalty (§5.4). A city of 20,000 with natural decrease of ~0.9 %/year needs
~180 net immigrants a year just to stay level; those come from `population.md` migration drawn by `Attractiveness`.
This is the brake that keeps cities from growing without a rich countryside behind them.

---

## 7. Tier changes, hysteresis and pace

| Change | Up when (all) | Held for | Down when (any) | Held for | Immediate drop |
|---|---|---|---|---|---|
| Camp → Hamlet | `Mobility = Fixed` and arable > 0 and ≥ 1 household built | 1 sowing season | — | — | — |
| Hamlet → Village | ≥ 15 hh and a `Shrine` or `Temple` | 3 yr | < 10 hh | 5 yr | — |
| Village → Town | §5.2 | 5 yr | pop < 350, or non-farm < 15 %, or market closed | 10 yr | pop < 200 |
| Town → City | §6.1 | 5 yr | pop < 7,000, or < 2 city functions | 10 yr | pop < 4,000 |
| any → ruin | §4.5 | — | — | — | — |

- **Hysteresis**: up-thresholds above down-thresholds (500/350, 10,000/7,000), and "held for" counters
  (`UpStreak`, `DownStreak` bytes) reset when a condition fails once. A plague that halves a city costs it the
  tier only if it has not recovered after 10 years.
- **Display ranks inside tiers** (labels only, no rules): Town "large" ≥ 3,000; City "great" ≥ 50,000.
- **Pace targets** (owner: realistic pace): first markets in the cores' dense hearts within the first decade
  (elsewhere 10–30 yr); first Town 25–60 yr; Towns in every cradle by
  ~100–150 yr; first City ~150–400 yr; first kingdoms after 1–3 centuries (politics milestone, using the hooks
  below). If calibration runs fast, raise the town hinterland threshold first; if slow, lower the market
  threshold.

### 7.1 Hooks for politics (exposed only)

Chiefdoms, kingdoms and republics are a later milestone. Each settlement exposes:

| Field | Meaning |
|---|---|
| `LeaderId` | notable: headman (Village), reeve/mayor (Town), lord/chief if a `Warrior` household leads |
| `OverlordId` | settlement (or later polity) it pays tribute to; −1 = free |
| `TributeShare` | share of the harvest surplus paid upward (0–0.3), booked at the harvest event |
| `Manpower` | `population.md`'s `MenOfFightingAge(s)` (men 17–44) |
| `LevyShare` | share raisable without wrecking the harvest: ~10 % in summer, ~25 % in winter for villages (design) |
| `Defence` | 1 + palisade 0.5 + walls 3 + keep/castle 1–3 (multiplies raid resistance and siege time) |
| `Institutions` | walls, keep, castle, council, charter, great temple: what makes a seat of power |
| `Wealth` | accumulated value in d (reference prices) |

---

## 8. Nomad clans and other camps

Nomadic clans (herders, steppe horse lords, desert camel tribes, hunter bands) are designed in `founding.md`
(where they appear, how they move, when they settle). The record supports them like this:

- `Tier = Camp`, `CampKind = NomadClan` (or `Herders`, `HunterBand`), `Mobility = Seasonal` (a round of 2–4
  known grounds, e.g. summer and winter pasture) or `Roaming` (no fixed round).
- **No fixed land**: no arable, no land-ledger charge. Territory = a grazing radius (default 10 km) around its
  current position; food from herds (`resources.md` animals) on the cell's `Pasture`, hunting, trade or raids.
- **Moves** at most monthly by `founding.md` §8.3's rule; the sparse mobile state is `founding.md`'s `NomadClan`
  side table (range cells with seasonal roles, current and target cell, cohesion, riders), and the herd is
  `resources.md`'s `Herds` slots. The grid index re-buckets the record when it changes cell. Camps of one lineage
  share a `ClanId`; a horde is several camps with one `ClanId` and one leader.
- **Settling**: `founding.md` sets `Mobility = Fixed`; the record claims land (§3.2) and becomes a Hamlet or
  Village by the normal rules, keeping id, clan, culture and history (a big clan may split into several records
  with `ParentId` = the clan).
- Within a day of villages it may trade (animals, wool, hides for grain, iron) or raid (war later); villages
  expose stocks, `Defence`, `Wealth`.
- Other camps (`FoundingParty`, `Miners`, `Loggers`, `Fishers`, `Military`) have a supplying `ParentId`; a
  founding party becomes a Hamlet when its first fields are sown; the others dissolve when the job ends.

---

## 9. The per-settlement simulation loop

### 9.1 Cadence and cost

At the top speed (1 month per real second) and the target of ~30 game days per real second with up to 200,000
settlements, the budget is ~6 million settlement-days per real second, so daily work must cost ~10 ns
each.

| When | What | Cost per settlement | Total at 200k |
|---|---|---|---|
| Hourly | nothing (visuals only) | 0 | 0 |
| Daily | nothing of its own: the food/fuel ledger is `resources.md` §8's (~40–60 ops per settlement, its cost is counted there and in `review.md`) | 0 | 0 |
| Daily, event-driven | harvest for settlements in cells that harvested today (from the crop model's daily step, via the cell-bucketed grid index); hay; market day bookings | ~200 ns, only for settlements with an event | small |
| Monthly | `population.md` demography (O(cohorts)), production by recipe (O(resources)), construction, market exchange, mobile camps move | ~1–3 µs | 0.2–0.6 s CPU per game month, ~50–100 ms on 8 threads |
| Yearly (harvest + 30 days in the settlement's cell, the same day as `founding.md`'s check, which runs inside it; settlements without a harvest — camps, `CropRegime.None` cells — on day `id mod 365`) | occupations, land, capacity and pressure, founding check, buildings, tier check, market link | ~5–20 µs (neighbour queries) | ~1–4 s CPU per game year; bunched into the weeks after the harvests (peaks ~4–6× the average, still < 25 % of 8 cores at top speed) |

Determinism: every random draw uses a counter-based RNG seeded with `hash(worldSeed, settlementId, year, month,
purpose)` (e.g. SplitMix64 on the hash), so results do not depend on thread order. Parallel passes only write to
their own settlement; cross-settlement effects (market exchange, migration, founding) are collected into
per-thread lists and applied in a single-threaded merge sorted by settlement id.

### 9.2 Data layout

Engine-free C# in `Assets/Scripts/Core/Settlements`. Storage is **structure-of-arrays** in a
`SettlementStore` (one array per field, grown by doubling; ids are array indices and are never reused, ruins
included). Shown here as a struct for readability:

```csharp
namespace Simulation.Settlements
{
    public enum Tier : byte { Camp, Hamlet, Village, Town, City }
    public enum Mobility : byte { Fixed, Seasonal, Roaming }
    public enum CampKind : byte { None, FoundingParty, NomadClan, Herders, HunterBand, Miners, Loggers, Fishers, Military }
    public enum Occ : byte { Farmer, Smallholder, Herder, Fisher, Craft, Trade, Clergy, Warrior, Labourer, Poor }  // 10
    public enum LandUse : byte { Arable, Meadow, Pasture, Woodland, Garden, Built }                                // 6; the land ledger (resources.md's recipe FieldUse maps into it)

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

    public unsafe struct SettlementCore     // ≈ 209 bytes; stored as SoA in SettlementStore
    {
        // identity and place
        public float X, Z;                  // km
        public int Cell;                    // 16 km weather cell = spatial bucket
        public Tier Tier; public Mobility Mobility; public CampKind Camp; public SFlags Flags;
        public byte People;                 // race id (humans = 0) → per-people parameters in population.md
        public ushort Culture; public int ClanId;
        // README: main faith + one minority culture and faith with shares (culture.md / religion.md own the rules;
        // this is the only copy: CultureStore and ReligionState do not duplicate them)
        public ushort Faith, MinorCulture, MinorFaith; public byte MinorCultureShare, MinorFaithShare;
        public int NameId;                  // language.md §4.2 place name (review addition, 4 B)
        public int ParentId, MarketId, HubId;   // −1 = none
        public short FoundedYear, TierSinceYear;
        public byte UpStreak, DownStreak;
        public Site Site; public Inst Inst;
        public int LeaderId;                // notable (headman/lord); −1 none

        // people (population.md owns the cohort block; totals cached here after the monthly step)
        public int CohortOffset;            // index into population.md's cohort buffer
        public int Population;
        public ushort Households;
        public fixed ushort HhByOcc[10];

        // land (this doc)
        public fixed float LandHa[6];      // by LandUse
        public float TerritoryKm, NeighbourKm;
        public byte UsableFrac;             // 0..255 → 0..1 (copied from cell)
        public byte Soil;                   // 0..255 → 0.5..1.2; the only copy, rule in resources.md §4.2
        public byte SownShare;              // 0..255 → 0..1 (rotation, from resources.md farm system)
        public byte OutlyingHamlets;        // small farms folded into this record (display only)

        // economy (resources.md owns the full stock block)
        public int StockOffset;
        public float FoodKg, FoodDailyNeed, FuelT;  // monthly mirrors of resources.md's ledger (display, decisions); not a second ledger
        public float Wealth;                // d
        public float ImportShare;           // share of food bought, 3-yr average

        // derived each yearly review
        public float K, Pressure, Attractiveness, Sanitation;  // Pressure = LandRatio L (§4.3); FoodPressure = Population / K on the fly
        public float HouseholdCapacity;     // §4.3; Openings = max(0, HouseholdCapacity − Households)
        public int HinterlandPop;           // people attending its market (if it has one)
        public ushort EmigrantsReady;       // = population.md HouseholdsWantingLand, cached at the yearly review
        public int NearestCity;             // −1 none; refreshed yearly (≤ 10 foot-days), read by population.md migration

        // politics hooks
        public int OverlordId; public byte TributeShare; public byte Defence; public int PolityId;
    }
}
```

Dense side arrays (every settlement):
- `NeighbourList`: up to 12 nearest settlements within 3 foot-days with their travel-days (id 4 B + days 2 B,
  ≈ 72 B), refreshed at the yearly review and for the neighbours of a new record; read by `population.md`
  migration and disease spread.
- `FoundingInfo` (`founding.md` §10.4, ≈ 8 B): `SettlementKind`, `FoundingCause`, `KinLink`, flags
  `PastoralHeritage` and `Established`. `Mobile` is `Mobility != Fixed`; territory cells come from the claim map.
- `CultureStore` (`culture.md` §6, 36 B, review addition): the local value offset `Dev` (16 × 2 B), `SepYears`,
  `MixDecades`, `Reach`.
- `ReligionState` (`religion.md` §5, ≈ 15 B, review addition): temple faith, temple-land share, tension, last
  conversion year, temple reserve (`TempleStockKg`) and the five merged monthly calendar bytes.
- `NameStore` (`language.md` §6, ~35 B per name): the place name `NameId` points to.

Sparse side tables (keyed by settlement id, only for the few that need them):
- Mobile camps: `founding.md`'s `NomadClan` table (range cells and seasonal roles, current and target cell,
  cohesion, riders, tributaries); founding parties in transit keep only a target and arrival day.
- `TownState` (Towns and Cities, ~2 %): craft mix (16 byte shares), guild count, market weekday, fair month
  (set from `religion.md` `FairMonth(town)`: the main faith's chief holy day, else the culture's *fair days*
  month), linked settlement count, import/export tallies (t and d), wall circuit length and progress. A town's
  up to 4 culture shares are `culture.md`'s `CultureStore.TownMix`, not stored here.
- `Construction` (active projects): settlement id, institution, worker-days left, materials outstanding.
- `Notables` (shared with `population.md`/politics): name, role, birth year, settlement.

Memory at 200,000 settlements: core ≈ 42 MB (≈ 209 B with the culture/faith, name and capacity fields) +
neighbour lists ≈ 14 MB + founding info ≈ 2 MB + culture 7 MB + religion 3 MB + names 7 MB, plus
`population.md` cohorts and `resources.md` stocks in their own buffers (whole-design budget in `review.md`).

### 9.3 Spatial index and links

- **Grid index = the 16 km weather grid** (512 × 256): ids sorted by cell with `CellStart/CellCount`, updated
  when settlements are added, move (camps) or become ruins. A 15 km query scans 3 × 3 cells, 50 km 7 × 7. The same
  index gives the settlements in the cells the crop model harvested today.
- **Travel time** for links: straight-line distance × mean `Travel.TerrainCost` at 5 sample points ÷ the mode's
  km/day; water legs via `Site.Navigable/Coast` at ship speed. Cached per link; recomputed when an end changes
  tier or builds a bridge. Roads (M3) replace this with path costs.
- **`MarketId`**: the market (Village with `Market`, Town or City) with the shortest foot time, ≤ 1/2 day one way;
  −1 if none (self-sufficient, trades only at fairs).
- **`HubId`** (Towns): the City, or a bigger Town with a `Fair`/`Harbour`, with the lowest transport cost within
  3 days by wagon or 6 days by water.
- `NeighbourKm` is refreshed for a new settlement and its neighbours within 6 km.
- This is the design's one settlement index; `founding.md` uses it (it does not keep its own 32 km buckets).

### 9.4 Yearly review (order)

```
1. Totals from population.md (people, households, workers by season, manpower, HouseholdsWantingLand).
2. Land: target holding from pressure → desired arable; assart/expand within r_max on the claim map.
3. HouseholdCapacity, L (= Pressure), Openings, K and FoodPressure (Soil is updated by resources.md at harvest);
   EmigrantsReady = HouseholdsWantingLand → founding.md check (Founding.Evaluate) / population.md.
4. Occupations: farmers fill land; institution staff; craft/trade slots by demand; rest → labourer/poor.
5. Market link (and hub link for towns); market formation/closure test.
6. Build decision (one project max).
7. Tier test with streak counters; raise TierChanged event.
8. Abandonment test.
9. Culture: Dev update and minority shares (culture.md §3.1–3.2; reads neighbours' last-year Dev).
10. Religion: spread and conversion, tension and persecution, temple data (religion.md §3.6, §3.11).
```
Events `Created`/`Founded`, `Abandoned` and `TierChanged` are also passed to `culture.md`
(`OnSettlementCreated/Abandoned/TierChanged`); a founding party's record gets its `NameId` from `language.md` in
the founding merge.

---

## 10. What the map shows

Settlements show as **icons and labels first** (owner's choice). Zoom bands use `MapCamera.CurrentDistance`
(km from focus; parchment from 2,300 km).

| Camera distance | Shown | Labels |
|---|---|---|
| > 2,300 km (parchment) | Cities; large nomad hordes (≥ 2,000 people) | Cities only, serif small caps, 18–22 px; great cities (≥ 50k) bold |
| 800 – 2,300 km | + Towns ≥ 3,000 | Towns 14 px |
| 250 – 800 km | + all Towns; villages with a market as small dots; nomad clans ≥ 500 | Towns 13 px; no village labels |
| 60 – 250 km | + all Villages, camps | Villages 11 px, priority by population (decluttered) |
| < 60 km | everything: Hamlets, outlying farms, ruins, nomad routes | Hamlets 9 px italic; ruins grey italic |

Icons (one atlas, parchment ink style; colour by culture now, polity later; house shapes by the culture's
silhouette class — flat roof, pitched roof, dome/vault, round/conical, tent — `culture.md` §5.4): **Camp** tent
(nomads: pole standard, camel or bow by kind; pick/axe for miners/loggers); **Hamlet** one house dot; **Village** house with a
spire, + market cross, + palisade ring; **Town** cluster of roofs, + ring wall, + anchor for a harbour, bigger at
3,000; **City** walled with towers in three sizes (10k, 25k, 50k+), + keep/castle; **Ruin** grey broken wall.
Nomad icons glide between monthly positions; below 60 km a dotted loop shows their seasonal round.

Labels are placed by a screen-space declutter pass (higher tier and population win). Field territories may be
shown later as a faint ring or field-pattern decal at < 30 km (open question).

---

## 11. Interfaces

### 11.1 This document provides (others read)

| Who | Reads |
|---|---|
| `population.md` | `HouseholdCapacity(s)` (§4.3), `Openings(s)`, `Sanitation(s)` (§5.4), `NeighbourList(s)`, `MarketId`, `NearestCity(s)`, `HhByOcc` (labour demand by occupation and season; farm share), `CampKind`/`Mobility` (→ its `Lifestyle`), `K`, shortfall flags, `Defence`, tier |
| `resources.md` | `LandHa` by use, `SownShare`, `Soil` (storage only), distance factor, `TributeShare` and tithe (booked after its harvest step), institutions (mill, smithy, granary, harbour), households by occupation (who can run which recipe), the weather cell, `TownState` craft mix |
| `founding.md` | spacing rules (`NeighbourKm`, max radius 3 km), `HouseholdCapacity` (its `Pland` is `population.md`'s L), `EmigrantsReady`, ruins as sites, `Site` flags and centrality, the yearly review as the place its check runs, Year-1 tier rule (≥ 15 households + Shrine → Village, else Hamlet), nomad record shape (`Camp`, `CampKind`, `Mobility`, settle → Hamlet/Village) |
| Economy (M3) | `MarketId`, `HubId`, market weekday, fairs, travel-time cache, demand/supply per settlement, transport cost rule (§6.2) |
| Politics (M4) | §7.1 hooks, `Inst` (walls, keep, castle, council, charter, capital), `LeaderId`, `Manpower` |
| `culture.md`, `religion.md`, `language.md` | the culture/faith id fields of `SettlementCore` (the only copy), `NameId`, `Site` flags, `NeighbourList`, `MarketId`/`HubId`, tier, `Inst` (shrine, temple, great temple), `HhByOcc` (clergy), `Wealth`, yearly-review steps 9–10 (§9.4), `Created/Abandoned/TierChanged` events |
| Map/UI | tier, rank, position, name (`NameId`, `language.md`), icons, `TierChanged`/`Founded`/`Abandoned`/`InstitutionBuilt` events for the history log |

API sketch: `SettlementStore.Create(...)`, `QueryRadius(x, z, km, List<int>)`, `CellSettlements(cell)`,
`TravelDays(a, b, mode)`, `Neighbours(id, km)`, `NeighbourList(id)`, `HouseholdCapacity(id)`, `Openings(id)`,
`Sanitation(id)`, `NearestCity(id)`, events `TierChanged(id, from, to, year)`, `Founded`, `Abandoned`.

### 11.2 This document needs

| From | What |
|---|---|
| `population.md` | daily food need per settlement (kg grain-eq, by cohort), worker-days available by month, households count, `LandRatio`, `HouseholdsWantingLand`, `SurplusAllowed`, manpower (`MenOfFightingAge`, men 17–44), urban mortality (`UrbanMult`), migration that moves people between records, rationing and famine response, per-people parameters |
| `resources.md` | resource ids and units for building materials and goods (`BuildingBill`); farm system: rotations allowed per climate/regime (`SownShare`), seed per ha, the harvest computation, `NetKcalPerArableHa`, `Land.NeedPerHousehold` (middling holding = capacity unit), soil rule, clearing costs (`clear_land`), animal food from pasture/meadow, labour per ha; recipes and craft thresholds; storage/spoilage and the daily food ledger; herds and `SheepUnits`; reference prices in d |
| `founding.md` | creation of records (Year 1 villages, daughter settlements, nomad clans) with position, people, culture, parent; the 2 km site raster (site flags `Ford`, `Confluence`, `RouteNode`, `Navigable`…, usable share) and the 2 km claim map (the land ledger); nomad movement (`NomadClan`) and settling decisions |
| `culture.md` (§4.1 effects of the main culture) | `BuildBias`, `ClergyShareMult`, `WarriorShareMult`, `SellShareMult` (× `SellShare`), `LevyShareMult` (× `LevyShare`), `HerdBias` (pasture share, Herder households), `ClearingMult` and sacred-grove woodland (assarting, §4.4), `SanitationMod` (§5.4); `CultureStyle` silhouette class (icons) |
| `religion.md` | `TitheShare(s)` (booked at harvest), `ClergyWanted(s)`, `FairMonth(town)`, `TempleFaith(s)`; pilgrims (attractiveness, `Inn` demand) |
| `language.md` | `Names.NameSettlement` at founding → `NameId`; renaming events |
| Weather (exists) | per cell: `CropModel.Regime`, `LastYield`, `NormalYield`, `LastHarvestDay/Year`, `LastOutcome`; `Pasture`; snow-cover days (meadow winter factor); `BiomeId` |
| World (exists) | `Travel.TerrainCost`, `Travel` speeds, `WorldData` slope/elevation/biome, `Rivers` (discharge for mills, fords, bridges, navigability), coastline/lakes |

---

## 12. Assumptions and open questions

**Assumptions (to calibrate):**
- Food need (242 kg GE per person-year, `population.md`), seed rates and rotation sown shares (`resources.md`)
  are now fixed by their owners (see `review.md`); land budgets scale with them automatically.
- Occupation mixes, institution costs not covered by a `resources.md` bill, craft thresholds, `Sanitation`
  values and transport cost rates are design estimates, not sourced data.
- To stay within ~200,000 records, a daughter farm founded within ~2.5 km of an existing centre is folded into
  that settlement (`OutlyingHamlets`, display only) rather than made a new record (`founding.md` §5.3 applies
  this when it picks a destination). Separate Hamlet records exist
  on frontiers and in dispersed landscapes.
- Natural route nodes (crossroads) are guessed from geography until roads emerge (M3).
- Navigability: rivers ≥ ~50 m³/s for barges (estimate); fords on rivers ~5–200 m³/s on low slopes.

**Open questions for the owner:**
1. Is 500 people (with a market and non-farming quarter) right for the first Towns, and 10,000 for Cities? Lower
   thresholds make towns appear sooner and more often.
2. Should a lord's **charter** later be *required* for a Town (more political), or only protect and boost it
   (proposed)?
3. Keep **ruins** on the map (proposed: 150 years, visible below 60 km)?
4. Show village **field territories** at close zoom (a faint ring or field decal)?
5. How visible should **nomad hordes** be at continental zoom (proposed: ≥ 2,000 people)?
6. Are folded "outlying hamlets" acceptable (budget), or should every hamlet be its own record at the cost of a
   lower end-state population?

---

## 13. Sources

- [Domesday Book] Wikipedia, *Domesday Book* (places, households, mills, population estimate). https://en.wikipedia.org/wiki/Domesday_Book
- [Domesday life] *Life in Domesday England* (land-use shares, density). https://mail.domesdaybook.co.uk/life.html
- [Campbell] B. M. S. Campbell, GEHN conference paper (England c.1290 population, urban share, London). https://www.lse.ac.uk/Economic-History/Assets/Documents/Research/GEHN/GEHNConferences/conf6/Conf6-BCampbell.pdf
- [English towns by historical population] Wikipedia, *List of towns and cities in England by historical population* (1086, 1377). https://en.wikipedia.org/wiki/List_of_towns_and_cities_in_England_by_historical_population
- [Largest European cities] Wikipedia, *List of largest European cities in history*. https://en.wikipedia.org/wiki/List_of_largest_European_cities_in_history
- [Urbanization in Europe] D. Luebke, *Urbanization in Europe, 1100–present*. https://pages.uoregon.edu/dluebke/WesternCiv102/Stadtenstehung.html
- [Bracton] Bracton, *On the Laws and Customs of England*, vol. 3 (Harvard Ames Foundation), the market-distance rule. https://amesfoundation.law.harvard.edu/Bracton/Unframed/English/v3/198.htm
- [Gazetteer] S. Letters, *Gazetteer of Markets and Fairs in England and Wales to 1516*, introduction. https://archives.history.ac.uk/gazetteer/fullintro.html
- [Mediaeval markets and fairs] *Extracts Relating to Mediaeval Markets and Fairs in England* (Project Gutenberg). https://gutenberg.org/cache/epub/43667/pg43667-images.html
- [Skinner] G. W. Skinner, *Marketing and Social Structure in Rural China* (Spanish edition, CIESAS). https://www.ciesas.edu.mx/publicaciones/clasicos/Articulos_CCA/021_SKINNER_Sistema_de_mercados.pdf
- [Central place theory] Wikipedia, *Central place theory* (Christaller, K = 3, threshold and range). https://en.wikipedia.org/wiki/Central_place_theory
- [von Thünen] Wikipedia, *Johann Heinrich von Thünen* (Isolated State rings). https://en.wikipedia.org/wiki/Johann_Heinrich_von_Th%C3%BCnen
- [Market towns and the countryside] Medievalists.net, *Market Towns and the Countryside in Late Medieval England*. https://www.medievalists.net/?p=3833
- [London's hinterland] *Metropolitan market networks: London's economic hinterland in the later Middle Ages*, Transactions of the London and Middlesex Archaeological Society 50 (London c.1300 60–100k; firewood radius). https://archaeologydataservice.ac.uk/catalogue/adsdata/arch-4072-1/dissemination/pdf/LAMAS_Vol50_91-97_MetropolitanMarketNetworksLondonEconomicHinterlandLaterMiddleAges.pdf
- [Galloway] Galloway, Centre for Metropolitan History paper on London and the grain trade (carriage costs to London c.1300). https://sas-space.sas.ac.uk/42/1/galloway.pdf
- [Masschaele] J. Masschaele, "Transport costs in medieval England", *Economic History Review* 46 (1993). https://ideas.repec.org/a/bla/ehsrev/v46y1993i2p266-279.html
- [Low Countries transport] University of Antwerp paper on road transport costs in Brabant (summarises Masschaele's findings). https://repository.uantwerpen.be/docman/irua/c0831b/152247.pdf
- [Roman transport costs] T. Watkins, *The Economy of the Roman Empire* (after Duncan-Jones). https://sjsu.edu/faculty/watkins/rome.htm
- [Virgate] Wikipedia, *Virgate*. https://en.wikipedia.org/wiki/Virgate
- [Milton Abbas] Milton Abbas History Group, *Medieval peasant life: landholding*. https://miltonabbashistorygroup.com/medieval-peasant-life-in-milton-abbas-landholding/
- [Manorial economy] J. Munro, lecture notes on the manorial economy (three-field rotation, demesnes). https://www.economics.utoronto.ca/munro5/06manorial.pdf
- [Cucuteni-Trypillia catchment] *Productivity of pre-modern agriculture in the Cucuteni-Trypillia area* (field distances, catchment). https://arxiv.org/pdf/1505.05121
- [Cities, demographic history] Encyclopedia.com, *Cities, Demographic History of* (urban mortality, migration). https://www.encyclopedia.com/social-sciences/encyclopedias-almanacs-transcripts-and-maps/cities-demographic-history
- [Deserted medieval village] Wikipedia, *Deserted medieval village*. https://en.wikipedia.org/wiki/Deserted_medieval_village
- Also consulted: C. Dyer, Centre for Metropolitan History paper (Norwich's ~20-mile hinterland), https://sas-space.sas.ac.uk/40/1/dyer.pdf

<!-- link references -->
[Domesday Book]: https://en.wikipedia.org/wiki/Domesday_Book
[Domesday life]: https://mail.domesdaybook.co.uk/life.html
[Campbell]: https://www.lse.ac.uk/Economic-History/Assets/Documents/Research/GEHN/GEHNConferences/conf6/Conf6-BCampbell.pdf
[English towns by historical population]: https://en.wikipedia.org/wiki/List_of_towns_and_cities_in_England_by_historical_population
[Largest European cities]: https://en.wikipedia.org/wiki/List_of_largest_European_cities_in_history
[Urbanization in Europe]: https://pages.uoregon.edu/dluebke/WesternCiv102/Stadtenstehung.html
[Bracton]: https://amesfoundation.law.harvard.edu/Bracton/Unframed/English/v3/198.htm
[Gazetteer]: https://archives.history.ac.uk/gazetteer/fullintro.html
[Mediaeval markets and fairs]: https://gutenberg.org/cache/epub/43667/pg43667-images.html
[Skinner]: https://www.ciesas.edu.mx/publicaciones/clasicos/Articulos_CCA/021_SKINNER_Sistema_de_mercados.pdf
[Central place theory]: https://en.wikipedia.org/wiki/Central_place_theory
[von Thünen]: https://en.wikipedia.org/wiki/Johann_Heinrich_von_Th%C3%BCnen
[Market towns and the countryside]: https://www.medievalists.net/?p=3833
[London's hinterland]: https://archaeologydataservice.ac.uk/catalogue/adsdata/arch-4072-1/dissemination/pdf/LAMAS_Vol50_91-97_MetropolitanMarketNetworksLondonEconomicHinterlandLaterMiddleAges.pdf
[Galloway]: https://sas-space.sas.ac.uk/42/1/galloway.pdf
[Masschaele]: https://ideas.repec.org/a/bla/ehsrev/v46y1993i2p266-279.html
[Low Countries transport]: https://repository.uantwerpen.be/docman/irua/c0831b/152247.pdf
[Roman transport costs]: https://sjsu.edu/faculty/watkins/rome.htm
[Virgate]: https://en.wikipedia.org/wiki/Virgate
[Milton Abbas]: https://miltonabbashistorygroup.com/medieval-peasant-life-in-milton-abbas-landholding/
[Manorial economy]: https://www.economics.utoronto.ca/munro5/06manorial.pdf
[Cucuteni-Trypillia catchment]: https://arxiv.org/pdf/1505.05121
[Cities, demographic history]: https://www.encyclopedia.com/social-sciences/encyclopedias-almanacs-transcripts-and-maps/cities-demographic-history
[Deserted medieval village]: https://en.wikipedia.org/wiki/Deserted_medieval_village
