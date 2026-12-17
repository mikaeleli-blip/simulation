# Design: founding new settlements, and the world on day one

Part of the people/resources/settlements design set — read `README.md` first (shared facts, units, vocabulary).
This document owns **where people choose to settle, the world on 1 Month 4, Year 1 BE, why and how new
settlements are founded, how they get established or fail, nomadic clans, and the pace of expansion.**
It uses mechanics owned by `population.md` (cohorts, households, births/deaths, migration),
`resources.md` (catalogue, livestock, seed, tools, clearing labour) and `settlements.md` (tiers, land per
household, territory, capacity, spacing) by name, and lists what it needs from them in §11.

## Summary (plain language)
- **Where people settle** is scored from data the world already has: how much grain the land can grow, fresh
  water, slope and height, floods, a mix of woodland and open land, and access by river or sea. The world
  generator bakes this into a **2 km "site raster"**. While the game runs, a cheap **"taken land" map** records
  which settlement owns each 2 km cell and how much of it has been cleared of forest.
- **Day one (Year 1 BE):** about **3,000 small farming villages (30–200 people each, ~250,000 people)**; by
  `settlements.md`'s tier rule the smaller half of them are **Hamlets** (< 15 households). Most
  sit in a dozen or so **dense cores** on the best land (big fertile river valleys and coastal plains on every
  large continent, in different climates), each with a **dense heart** of ~2,500–3,000 people where the first
  market and town will grow; the rest are **scattered pockets** of a few villages. Between them is empty land. In addition about **12 nomadic clans (~8,000 people)** roam the dry grasslands at the edge of the
  great desert, the cold northern grasslands and the tundra.
- **Why villages split:** too many households for the land (the main reason), hunger, quarrels in big villages
  (a small chance that grows with size), and good special sites (a fishing cove, salt, ore, a ford, a river
  mouth). Later, lords will found planned villages and towns, and religious houses will found their own.
- **Who leaves:** 3–15 households, mostly young couples and younger sons, taking a year's food, seed, a share of
  the livestock and tools. Most go **3–15 km** (the next free good land), some 15–60 km ("the next valley"),
  and a few make a **frontier leap of 60–300 km**.
- **The first years are hard:** clearing forest takes ~6–10 years per farm; the first harvest is small; about
  1 in 10 new settlements fails (1 in 4 for far leaps). Survivors become a **Hamlet**, then a **Village**.
  Daughters stay linked to their mother village (kinship, aid, later tribute).
- **Nomadic clans** (owner's clarification) are rare compared with villages: herders, steppe horse lords,
  desert camel tribes and forest hunter bands of 30–2,000 people. They move with the seasons between pastures
  (reading the weather model's grass and snow), trade with or raid villages, and end either by **settling down**
  into villages or by growing into a **horse-lord power** (hook for later politics).
- **Pace:** calibrated to medieval and colonial growth. In a test run of these rules on this world's real map:
  ~250k people in Year 1 → ~550k by Year 100 → ~1.2 M by Year 200 → ~2.7 M by Year 300, with roughly 11% → 29%
  of the good land within a morning's walk (10 km) of a settlement. Frontiers keep filling for 600–1,000 years.

---

## 1. What exists and what is new

**Existing data the founding system reads** (all rows south-first, Unity x east / z north in km):

| Source | Grid | Used for |
|---|---|---|
| Heightmap `height_*.r16` | 1 km (8192 × 4096) | slope, altitude, local relief (defence), valley floors |
| `biome.u8` | 2 km (4096 × 2048) | fertility, forest/open land, wetland, move cost |
| `climate_*.f32` (TSea, TAmp, Precip, Ocean, Monsoon, PCos, PSin) | 8 km (1024 × 512) | crop regime and yield potential (same maths as `CropModel.Setup`), aridity |
| `rivers.json` | polylines, discharge q ≥ 22 m³/s | rivers, navigability, fords, mouths, confluences |
| `water.png` / `lakedepth.png` | 1 km | coast and lake distance |
| Generator internals: macro drainage discharge (2 km), `Coast.Sdf`, lake ids | 2 km / 1 km | small streams (not exported today), coast distance |
| Weather model (runtime) | 16 km (512 × 256) | `Pasture`, `Snow`, `Stress`, crop `NormalYield`, `LastOutcome` |
| `Travel.TerrainCost` | per point | travel-days for distance decay |

**What the generator must bake for this design** — a site raster on the **same 2 km grid as `biome.u8`**
(cell (i, j) centre = ((i+0.5)·2, (j+0.5)·2) km; one 16 km weather cell = 8 × 8 site cells):

| Layer | Type | Meaning / how to compute |
|---|---|---|
| `site_score` | u8 (0..255 = 0..1.1) | static farming-village suitability S (§2.2) |
| `stream_q` | u8 (log scale) | discharge of the largest stream in the cell, **including small streams down to ~0.5 m³/s** from the macro drainage `Q` (sampled through the same domain warp the 8K relief used: world pixel → macro coords `(x+0.5+wx)/2`, max-filtered so thin streams are not lost). Today only q ≥ 22 m³/s rivers are exported, which misses the brooks every village actually sat on. |
| `fresh_km` | u8 (0.25 km steps) | distance to fresh water (stream ≥ 1 m³/s, lake) |
| `coast_km` | u8 (1 km steps, 255 = far) | distance to the sea (from `Coast.Sdf`) |
| `slope` / `relief` | u8 / u8 | mean slope; height above the 6 km mean (hilltops, spurs: defence, dry ground) |
| `flood` | u8 | floodplain index: valley floor within ~3 km of a river with q ≥ 200 and < ~8 m above it |
| `wood6` / `open6` | u8 / u8 | forest share and open grazing share within 6 km (Year-1 state) |
| `harbour` | u8 | shelter for boats: coast or lake cell enclosed by land within 10 km, river mouths |
| `features` | u16 bits | `SeaCoast, LakeShore, NavigableRiver (q ≥ 100), RiverMouth, Confluence, FordCandidate (river q 22–300, slope < 0.03, no wetland), Floodplain, Island, Oasis (desert/savanna cell with fresh water), SaltCoast (warm, dry, flat coast: evaporation pans), Wetland, Pass (saddle between basins, later)` |
| `region` / `basin` | u16 / u16 | landmass id (who can walk where) and drainage-basin id (culture regions, river travel) |
| `pastoral` | u8 | pastoral range quality for nomads and shielings (§8.1) |
| `crop_risk` (16 km) | u8 × 2 | mean yield ÷ potential and share of failed seasons (< 50% of normal) from running the crop model during the existing 8-year weather calibration (`WeatherCalib`) — the static score cannot see drought risk |

Storage: ~16 bytes per cell. Store **only 64 × 64-cell tiles that contain land** (land is ~32% of the world;
about 40% of tiles) → **~60 MB** on disk and in memory. A Year-1 seed file (the start placement, §3) is not
baked; it is generated at load from the world seed so the same world always starts the same.

---

## 2. Site suitability

### 2.1 Principles
Real farmers chose sites for **good soil, reliable water, dry ground above the floods, a sunny gentle slope,
wood and grazing within reach, and a way to move goods** (river, coast). Linear Pottery farmers, the first in
central Europe, sat on fertile loess terraces beside rivers; Waldhufen villages lined a stream with each farm's
strip running back into the forest it cleared, houses kept out of the flood plain ([LBK](https://en.wikipedia.org/wiki/Linear_Pottery_culture),
[Waldhufendorf](https://en.wikipedia.org/wiki/Waldhufendorf)). Mature landscapes were dense: Domesday England
names about 13,400 places for ~269,000 households ([Domesday Book](https://en.wikipedia.org/wiki/Domesday_Book)),
about **one place per ~9–10 km², ~3 km apart, ~20 households each** (my arithmetic over England's ~130,000 km²).

### 2.2 Static score S (baked, 0 … 1.1)
`S = F × Wt × T × A × M × X × D`, computed per 2 km cell:

| Term | Formula | Notes |
|---|---|---|
| **F** farm | `min(1.1, YieldPotential / 1.0 t/ha)` with the cell's crop regime from `CropModel.Setup` maths at 2 km (temperature lapse from the 1 km heights) | 0 where no grain ripens (`CropRegime.None`) → no farming village (special foundings still possible) |
| **Wt** water | `0.45 + 0.55·w`; `w` = 1.0 if `fresh_km ≤ 1`, 0.8 if ≤ 3, 0.9 on a lake shore, otherwise `0.25 + 0.5·smooth(aridity, 0.3, 0.8)` (wells/springs: easy in humid land, hard in dry) | aridity = PAnn ÷ max(160, 360 + 42·T), as in `WeatherModel` |
| **T** terrain | `(1 − smooth(slope, 0.04, 0.25)) × (1 − smooth(elev, 900, 2200 m)) × (0.5 if Wetland)` | |
| **A** alluvium | 1.10 on `Floodplain`, else 1.0 | fertile but flood-prone: the risk is a runtime term (§2.3) |
| **M** mix | `0.8 + 0.2·(1 − abs(wood6 − 0.4) / 0.6)` | best with ~40% woodland nearby (timber, fuel, pannage) and open land |
| **X** access | `1 + 0.15·max(1.0 navigable river ≤ 4 km, 0.8 sea ≤ 4 km, 0.5 lake ≤ 4 km)` | |
| **D** defence | `1 + 0.05·relief01` (hill spur, river bend, lake island) | small now; lords and towns weight it more later |

**Result on the current world** (computed for this document from the baked data, rivers ≥ 22 m³/s only):

| | Land | S ≥ 0.5 | S ≥ 0.7 | Grain ripens |
|---|---|---|---|---|
| Great continent | 5.95 M km² | 2.52 M | 0.85 M | 4.10 M |
| Western continent | 2.11 M | 1.22 M | 0.41 M | 1.57 M |
| South-western continent | 1.32 M | 1.29 M | 0.62 M | 1.32 M |
| Eastern continent | 0.82 M | 0.68 M | 0.37 M | 0.78 M |
| Mid-ocean isle | 0.11 M | 0.10 M | 0.04 M | 0.11 M |
| **World** | **10.85 M** | **6.21 M** | **2.45 M** | 8.31 M |

Grain regimes: winter grain 4.45 M km² (mean potential 0.88 t/ha), spring grain 2.42 M (0.72), monsoon grain
1.44 M (0.91), none 2.54 M (desert, tundra, ice, high mountains). Note for tuning: this world's grassland is
**humid** (median rain ~1,290 mm), so it scores highest — a prairie, not a dry steppe. There is **no large
river crossing the desert** (the largest stream in savanna carries ~60 m³/s; none in the desert), so there is
no Nile-style oasis valley; desert-edge farming is coastal (the Tunis-like coasts) or at small oases.

### 2.3 Runtime score for one candidate site
When a founding party from mother village *m* considers cell *c* at travel distance *d* (km on foot after
`TerrainCost`):

`Score(c) = S(c) × Room(c)^3 × Clear(c) × Dyn(c) × Kin(m, c) × Risk(c) × exp(−d / τ)`

| Term | Rule |
|---|---|
| **Room** | unclaimed share of good cells (S ≥ 0.35) within 4 km, from the claim map. The site is invalid unless the free land ≥ 3 × the party's needs (`households × settlements.md land-per-household`), so it has room to grow. The cube makes parties prefer open country over squeezing into gaps — without it, test runs only infilled and the frontier crept at ~0.1 km/yr. |
| **Clear** | `1 − 0.45·forestShare(c)` where forestShare uses the runtime cleared map: open land is ploughable this year, forest takes a decade (§6.2). Old abandoned fields count as open (×1.1). |
| **Dyn** | learned yields: `NormalYield ÷ YieldPotential` of the 16 km weather cell once it has ≥ 5 harvests (else `crop_risk`), × (1 + 0.1 if a market town within 1 day) × road access (M3) × danger (raids, war, active nomad pasture: 0.5–1). |
| **Kin** | 1 + 0.15·`KinBias` if a same-culture settlement is within 15 km; 1 − 0.15·`KinBias` if only other cultures within 15 km (`culture.md` §4.1 `KinBias` 0.8–1.4; 1.15 / 0.85 for an average culture). |
| **Risk** | 0.9 on `Floodplain` with no higher ground in the cell; 0.8 if > 40 km from any settlement (isolation). |
| **τ** | distance-decay scale of the move type (§5.3): 10 km local, 40 km next-valley, 100 km frontier leap. |

### 2.4 How suitability changes over time
- **Taken land:** each settlement claims its territory cells (from `settlements.md` territory area); Room falls.
- **Clearing:** cleared forest becomes open land (faster founding nearby); heavy clearing reduces `wood6`
  (fuel and timber scarcity later lowers M). Abandoned clearings regrow: cleared share −2.5%/yr (scrub in ~20
  years, forest in ~50).
- **Learned yields:** after a few harvests the weather model's `NormalYield` replaces the static potential.
- **Roads, markets, towns (M3):** access becomes travel time to the nearest market along the road network.
- **Danger:** raids and war mark 16 km cells with a danger value that decays (half-life ~10 years).
- **Soil exhaustion (hook):** long-farmed cells without manure lose yield; `resources.md`/`settlements.md`.

---

## 3. Year 1 BE: the world on day one

### 3.1 Totals and why
| | Default | Tunable range |
|---|---|---|
| Farming villages | **3,000** | 2,000–5,000 |
| People in villages | **~250,000** (median 15 households ≈ 75 people; mean ~80) | 150k–500k |
| Dense cores | **12–16** (11 chosen on the current map by the rule below) | 8–20 |
| Share of villages in cores / in scattered pockets | 80% / 20% | |
| Nomadic clans | **~12** clans, ~8,000 people (~3% of all people) | 8–20 |
| Towns | **0** (towns emerge in a generation or two, `settlements.md`) | |

**Why these numbers:**
- **Realistic pace.** Kingdoms after 1–3 centuries need regional populations of ~100k+. A core of ~200
  villages (~17k people) growing ~1%/yr reaches ~45k by Year 100 and ~120k by Year 200 — chiefdoms first,
  kingdoms in the 2nd–3rd century. A start of 1 M+ would make kingdoms appear at once; a start of 50k would
  leave the world almost empty for 300 years.
- **Room to grow.** Inside a core the start density is ~0.5 people/km² (~4/km² in its dense heart, §3.2);
  Domesday England had ~10/km² (1.2–1.6 M
  people, [Domesday Book](https://en.wikipedia.org/wiki/Domesday_Book)). The cores alone can grow ~20-fold
  before they are full, and only ~11% of the world's good land is within 10 km of a village on day one.
- **Performance.** 3,000 villages is trivial; the test run reaches ~35,000 settlements by Year 300, well inside
  the 200,000 limit.
- **Comparison.** Iceland was settled by an estimated 4,300–24,000 migrants over ~60 years, who claimed all
  usable land, recorded as ~1,500 farms ([Settlement of Iceland](https://en.wikipedia.org/wiki/Settlement_of_Iceland));
  the Wetterau (Germany) Neolithic began with ~14 settlements and ~320 people and grew to ~47 settlements over
  ~400 years ([LBK](https://en.wikipedia.org/wiki/Linear_Pottery_culture)). Our Year 1 is a "few centuries
  after first arrival" snapshot: established villages, mostly empty land.

### 3.2 Where: dense cores, scattered pockets, empty land
The owner's frame is **scattered small settled villages**; cores are only the light idea of *where villages are
densest*. They are not clans and do not drive the rules after Year 1.

**Core selection** (deterministic from the world seed):
1. `good = S ≥ 0.6`; regional score = Gaussian-blur(good, σ = 50 km) × Gaussian-blur(S, σ = 50 km).
2. Take local maxima of the regional score (500 km window) in descending order, accepting a peak only if it is
   ≥ 700 km from every accepted core, its landmass has fewer than 4 cores, and the landmass is ≥ 50,000 km².
3. **Climate diversity:** after 8 cores, prefer peaks whose crop regime is not yet represented (winter, spring,
   monsoon grain; Mediterranean coast) until each is present at least once.
4. Stop at 12–16 cores (or when no peak scores ≥ 0.3).

Result on the current map (first 11 by rule 2):

| Core (x, z km) | Lat. | Continent | Character |
|---|---|---|---|
| 2142, 1102 | 40°N | South-western | humid grassland plain, winter grain, river |
| 5912, 808 | 37°N | Great (south, beyond the desert) | warm grassland, winter grain |
| 5340, 2476 | 52°N | Great (heartland) | France→Poland-like plain, winter grain |
| 7150, 2014 | 48°N | Eastern | monsoon grain, wet (~1,900 mm) |
| 6268, 2074 | 49°N | Great (east) | very wet grassland, winter grain |
| 1756, 2812 | 55°N | Western | grassland, winter grain |
| 2968, 820 | 37°N | South-western (east) | warm plain, winter grain |
| 4644, 3286 | 60°N | Great (north) | cool plain, spring grain (barley/oats) |
| 6838, 922 | 38°N | Eastern (south) | warm, winter grain |
| 2624, 2524 | 53°N | Mid-ocean isle | wet grassland |
| 1378, 498 | 35°N | South-western island | Mediterranean coast |

Rule 3 would next add the Great continent's monsoon east (~6128, 2516; summer grain) and a Mediterranean coast
of the Great continent (~4116, 2538).

**Villages in cores:** each core gets an equal share of 80% of the villages, placed by sampling cells from a
Gaussian (σ = 70 km) around the core, accepted with probability S², S ≥ 0.45, at least **6 km apart** (sparser
than the mature 3 km). They cluster along rivers and coasts by themselves because S rewards water.

**Dense heart** (added in review, see `review.md`): the first **20 %** of each core's villages (≈ 30–40 villages,
≈ 2,500–3,000 people) are placed within **15 km** of the core's best cell at **≥ 3 km** spacing (the mature
spacing), the rest as above. Reason: `settlements.md` §5.1 forms a market at a centrality of 1,000 people within
a third of a day's walk; at the core's general density (~0.5 people/km²) the best spot scores only ~250, so the
first town would wait 150+ years against the owner's "first towns after a generation or two". A heart scores
~1,700–2,300 at once, so it holds a market within the first decade and a town in 25–60 years. The heart share is
the main knob for the date of the first towns (smaller → later).

**Scattered pockets:** the other 20% go into ~80–120 pockets of 3–10 villages each, centred on random cells
with S ≥ 0.65 anywhere on landmasses ≥ 50,000 km², spread with σ ≈ 12 km. This gives every large region a few
lonely villages — the "scattered" start — while most land stays empty.

**Empty at the start:** all islands < 50,000 km² (reached later by boat), land with S < 0.45, the cold north,
the desert, high mountains, and in practice most interior forest. A world option `EmptyLandmasses` can leave a
whole continent empty as an untouched frontier (open question 1).

### 3.3 What each village starts with
Day one is spring (Month 4 day 1 = day-of-year 90, 0-based as in `WeatherModel`). The weather model has warmed
up for a year, so **winter grain is already in the ground**. Each Year-1 village gets:
- **Households:** lognormal, median 15, σ 0.45, clamped 6–40 (≈ 30–200 people); cohorts from
  `population.md`'s stable age structure.
- **Tier:** every Year-1 place has a `Shrine` (an old community); its tier is set directly by `settlements.md`'s
  rule: ≥ 15 households → `Village`, otherwise `Hamlet` (about half the places, a third of the people).
- **Cleared arable land:** households × the middling arable per household (`resources.md`
  `Land.NeedPerHousehold`, ≈ 6 ha temperate, fallow included) × 1.2 (some spare cleared land), already sown
  with the cell's regime (winter grain sown last autumn; spring/monsoon grain to be sown this season).
- **Territory claim:** cells within the territory radius for its size (`settlements.md`).
- **Food stocks:** grain to the first harvest (~4–5 months for winter grain, longer for spring/monsoon grain)
  plus a 20% reserve; **seed** for this year's spring sowing.
- **Livestock, tools, buildings:** the "established village" kit, `resources.md` `Founding.EstablishedKit` (per
  household: 1 ox, 1 cow + young, 8 sheep, 2 pigs, 6 poultry, 0.15 horse; hand tools; houses, barns, a well).
- **Culture id** (§3.4), a **headman** (notable person), `ParentId = none`, founding cause `Year1`.

### 3.4 Peoples and cultures (a light seed, not a frame)
Names and later politics need "who is related to whom". **Replaced in review by `culture.md` §2.7:** after
placement this document calls `CultureSeeder.SeedYear1(villages, clans)`, which splits each dense core into 3–4
sister cultures along watersheds, joins or founds pocket cultures, gives every nomadic clan its own culture, and
yields ~100–150 cultures in ~40–60 families; `language.md` and `religion.md` then give each a language, a name
and a folk faith, and every Year-1 shrine belongs to its culture's folk faith. Daughters inherit the mother's
culture through `culture.md`'s `OnSettlementFounded(daughter, mother)` (culture and value offsets + founder
jitter). Drift and new peoples belong to `culture.md` and `language.md`; this document only stores `CultureId`,
parent culture and origin.

### 3.5 Nomadic clans on day one
~12 clans are placed in pastoral ranges (§8.2), at least 150 km from any Year-1 village core.

---

## 4. Founding triggers
Evaluated **once a year per settlement, ~30 days after its main harvest** (the grain is in; the community
knows whether it can feed everyone), as step 3 of `settlements.md`'s yearly review, which runs on the same day. At most one party per settlement per year (towns and cities send people
by `population.md` migration instead).

| Trigger | Rule (yearly chance) | Party |
|---|---|---|
| **Land pressure** (main) | `Pland` = `population.md`'s `LandRatio(s)` = Households ÷ `settlements.md` §4.3 `HouseholdCapacity` (usable land within the territory radius, owned or free, at the middling ~12 ha per household, plus non-farm job slots). First the village clears more of its own territory (assarting, §6.2). If `Pland < 0.7`: 0. 0.7–1.0: rises linearly to 0.35. > 1.0: 0.5. Also requires ≥ 3 **landless households** = `population.md`'s `HouseholdsWantingLand` (§5 there). | 3–15 households: the landless first |
| **Hunger / crowding** | ≥ 2 harvests in the last 3 years with own food < 70% of need: +0.25 (on top of land pressure) | larger, poorer (less seed and stock), longer moves; cause `Hunger` |
| **Fission** (quarrels, factions) | `0.002 × (households / 20)^1.5` per year (≈ 0.2% at 20 households, 0.6% at 40, 1.6% at 80), × `culture.md` `FissionMult` (0.5–2.0), × lord cohesion later | 25–50% of households, normal kit; cause `Fission`. Hutterite colonies split at about 130–150 members ([Encyclopedia of the Great Plains](https://plainshumanities.unl.edu/encyclopedia/doc/egp.rel.026.html)) — our village of 40 households is ~200 people. |
| **Opportunity** | a special site (§7) within 30 km with value above its threshold, found by prospecting or by traffic | 2–8 households; specialised kind |
| *Hooks (later):* lord-planned villages and towns, religious houses, war refugees, nomads settling | §7.7, §7.8, §8.5 | |

**Land pressure is the main engine.** Growth is `population.md`'s job; the founding system just turns
"households that cannot get land here" into new settlements.

**Culture (review addition, `culture.md` §4.1):** the land-pressure thresholds shift by the culture's
`PressureTolerance` (0.7 → 0.7 + tolerance; joint households and partible inheritance put up with more crowding
before anyone leaves), and the yearly land-pressure and hunger chances are × `FoundingEagerness` (0.6–1.6:
eldest-takes-all and roving peoples send out more daughters).

---

## 5. The founding party

### 5.1 Who and how many
- **Households:** `clamp(round(households × U(0.12, 0.30)), 3, 15)`; fission parties 25–50%.
- **Who:** landless households first — young married couples and younger sons with their wives; then households
  of the same kin group. `population.md` moves the matching **cohorts** with `ExtractGroup(FoundingParty)`
  (mostly ages 18–35 and their small children; few elderly; ≈ 3.9 people per party household). Fission parties
  use the `ClanSplit` profile (proportional by household).
- A **leader** (notable person: "founder") is created for the history record.

### 5.2 What they take (deducted from the mother's stocks)
| Item | Per household | Notes |
|---|---|---|
| Food | ~6 months carried (`resources.md` `Founding.Kit`: ≈ 550 kg GE per household of 4.7, scaled to the party's head count), plus 6–9 months drawn from the mother in the first year if she is within 2 days (§6.5); far leaps have only what they carry | `population.md` gives kg grain-equivalent per person (242 kg/yr); the mother keeps her reserve first |
| Seed | for ~2 ha of the first crop (winter grain if leaving after harvest in winter-grain country, else spring grain) | `resources.md` per-crop seed rates (wheat 160, rye 150, barley/oats 200 kg/ha) |
| Livestock | 1 cow, 3–6 sheep/goats, 1–2 pigs, poultry | plus a shared plough team (2–4 oxen) per 3–4 households (`resources.md` kit: 1 ox, 1 cow, 4 sheep, 1 pig, 4 hens per household is the canonical list) |
| Tools | axe, spade/hoe, sickle, knives | shared: plough share, cart(s), saw, adze |

If the mother cannot spare a full kit (bad year), the party leaves with less and its failure risk rises (§6.4).
A full kit is ~1–1.5 t per household: an ox-cart carries ~0.5–1 t, so short moves shuttle, long leaps travel
light and rely more on hunting, fishing and foraging (`resources.md` wild food).

### 5.3 Choosing the destination
Three move types, drawn per party:

| Move | Share (default) | Distance | τ (decay) | Sampled candidates |
|---|---|---|---|---|
| **Local** | ~70% | lognormal, median 6 km, cap 15 km | 10 km | 16 |
| **Next valley** | ~25% | uniform 15–60 km | 40 km | 8 |
| **Frontier leap** | ~5% (rises to 15–25% if the best local/next-valley score < 0.5 × the mother's own S) | 60–300 km overland; by sea 100–600 km for coastal villages with boats (hook) | 100 km | 12 |

The next-valley and leap shares are × the mother's culture's `LeapShareMult` (`culture.md` §4.1, 0.5–2.0;
seafaring and roving peoples leap more, traditional ones less), with the local share taking the rest.

Candidates are sampled at the drawn distance in random directions, plus **along the river** (up- and
downstream polyline points) and **along the coast** for waterside mothers — real colonisation ran along valleys
and shores. Each candidate is scored with §2.3; the party picks by weighted random among the best three
(weights ∝ Score²). If no candidate is valid, the party does not leave this year (pressure keeps building and
`population.md` can send individuals to kin villages or towns instead). A destination within ~2.5 km of an
existing centre does not make a new record: the households join that settlement as outlying farms
(`settlements.md` §12, record budget).

Travel: the party exists as a **Camp in transit** for `distance × TerrainCost ÷ 22 km/day` (wagon pace) days
— a 6 km move is a morning, a 200 km leap ~10–14 days.

**When they leave** (fits the `CropModel` sowing windows): winter-grain regions leave right after the decision
(late summer), clear a first patch and sow winter grain before the window closes (day ~345); spring-grain regions
leave in early spring (day ~60–120) and sow by day ~170; monsoon regions leave before the rains (day ~100–200).

### 5.4 Failure risk (summary; details §6.4)
Expected failure within 10 years: **~5% for local moves, ~10–15% next valley, 20–40% frontier leaps**.
Most of it is emergent (hunger, disease through `population.md`); a small explicit hazard covers what is not
simulated (accidents, wild animals, getting lost).

---

## 6. Establishment

### 6.1 Stages
| Stage | Tier | Ends when |
|---|---|---|
| **Arrival** (weeks–months) | `Camp` | shelters built and the first crop sown |
| **Pioneer years** (1–~10 years) | `Hamlet` | `settlements.md` §7 Village threshold (≥ 15 households and a `Shrine` or `Temple`, held 3 years) |
| **Established** | `Hamlet` or `Village` | — |

A founding is **counted a success** when it has taken **3 harvests**, has **≥ 3 households**, and its own food
covered **≥ 80% of need** averaged over the last 2 years. The founding event record is then closed as `Success`.

### 6.2 Clearing land (assarting)
Clearing rate per household per year, while also farming:

| Land | ha / household / year | Source of the figure |
|---|---|---|
| Open grassland, steppe, savanna (break the sod; needs a plough team) | 2.5–4 | design value |
| Scrub, light/Mediterranean woodland | 1–2 | design value |
| Temperate/boreal forest | 0.6–1.0 | 19th-century farm families with steel axes cleared ~5 acres (2 ha) a year at most besides their crops ([Primack 1962](https://econpapers.repec.org/RePEc:cup:jechis:v:22:y:1962:i:04:p:484-497_06)); medieval iron tools and stump-leaving reduce this |
| Rainforest, subtropical forest | 0.4–0.8 | design value |
| Wetland (drain) | 0.2–0.5 | later: needs a lord or community project |

So a household needing the middling ~6 ha of arable (`resources.md`) takes **2–3 years on open land but ~6–10
years in forest** (~10–15 years for a comfortable 10 ha). These rates are consistent with `resources.md`'s
`clear_land` labour (forest 80 wd/ha, scrub 30, sod 3 ploughings + 5 wd) out of a household's slack-season days. Medieval
assarting usually took small "bites" out of woodland by single farmers, groups or monasteries
([Assarting](https://en.wikipedia.org/wiki/Assarting)). Settlers were often exempt from dues for the first years
(Prenzlau's settlers: 3 tax-free years — [Ostsiedlung in Pomerania](https://en.wikipedia.org/wiki/Ostsiedlung_in_Pomerania));
this is a hook for the lord-planned founding later. Clearing writes the runtime **cleared map** and adds
arable hectares to the settlement's land use (`settlements.md`). Clearing labour comes out of the households'
worker-days (`population.md`/`resources.md`), so a pioneer community that clears hard farms less.

### 6.3 The first years: hunger gap and hardship
- First sowing: open land 1–3 ha per household in the first season; forest only a burnt patch of 0.3–1 ha.
- **Year 0–1 food** = carried food + first harvest + wild food (`resources.md`; frontier land is unhunted, so
  wild food covers 10–25% of need on forest/lake sites, less on open plains) + kin aid (§6.5).
- **Frontier hardship:** at founding this document calls `population.md`'s `AddMortality(s, 1.3, 36)` — a
  mortality multiplier ×1.3 for the first 3 years (exposure, disease, accidents) — and births are lower while
  food is short (its normal food-to-fertility link).

### 6.4 Failure and abandonment
Checked yearly after harvest in the first 10 years:
- **Abandon** if households < 2 (the same threshold `settlements.md` §4.5 uses for established places), or 2
  consecutive years with own food < 40% of need and no aid arrived, or a disaster (flood, raid) destroyed stores
  and houses.
- **Explicit hazard** (not otherwise simulated) per year in years 0–3: local 1.5%, next valley 3%, leap 7%.
- **Survivors** go back to the mother if within 2 days, else to the nearest same-culture settlement
  (`population.md` migration). Cleared land stays as "old fields" (attractive, regrowing, §2.4).
- In the test run ~11% of all foundings failed — in line with the design target.

Deserted villages were common in reality (more than 3,000 known in England alone, most abandoned in the 15th
century — [Deserted medieval village](https://en.wikipedia.org/wiki/Deserted_medieval_village)); established
villages can also be abandoned later (famine, plague, war), which `settlements.md` owns.

### 6.5 Mother–daughter link
- `ParentId` on the settlement, `KinLink` strength 1.0 at founding, half-life 40 years (renewed by marriages,
  which `population.md` can route preferentially between kin villages).
- **Aid:** in a bad year a mother within 2 days sends food if her own stocks exceed one year's need
  (up to `culture.md` `KinAidShare` of her surplus: 0.1–0.35, 0.2 for an average culture); same-faith charity
  (`religion.md` §4.2) comes on top.
- **Shared culture**, and later **tribute/obligation** (the mother as manor or parish centre, claims of a
  lineage) — hooks for politics.

---

## 7. Specialised foundings
Each is a founding with its own `SettlementKind`, site test and party. Most need trade or a farming neighbour
for grain; `resources.md` owns the resources, `settlements.md` how they work.

| Kind | Site (from the raster) | Trigger | Party | Notes |
|---|---|---|---|---|
| **7.1 Fishing hamlet** | `SeaCoast`/`LakeShore` with `harbour` ≥ 0.5; some arable within 3 km | coastal or lake village under land pressure (+30% chance to pick it); opportunity | 2–8 hh, boats and nets | lower S needed (farm term × 0.5 + fish term); grows into a port |
| **7.2 Shieling / transhumance camp** | `pastoral` ≥ 0.4 uplands or alpine pasture within 1–2 days of a village | village with many animals and short summer grazing | seasonal `Camp`, 1–4 hh, linked to the parent | may become a permanent upland hamlet under land pressure (shielings such as Old Scale, Cumberland, were seasonal upland settlements — [Historic England](https://historicengland.org.uk/images-books/publications/iha-medieval-settlements/heag210-medieval-settlements)) |
| **7.3 Mining camp** | a deposit (later geology/`resources.md` placement); found by prospecting: each settlement within 30 km of an undiscovered deposit finds it with ~0.5–2%/yr (higher in hills, for surface ores) | discovery | `Camp` of 10–50 workers, fed by purchase | becomes a village/town if the deposit is rich; **rare fantasy materials** (mithril, adamantine): deeper, much rarer (~0.05%/yr discovery), dangerous; hook |
| **7.4 Salt works** | `SaltCoast` (warm, dry, flat shore) or inland brine spring (`resources.md`) | opportunity (salt is needed for preserving food) | 3–10 hh | strong trade pull; salt towns later |
| **7.5 Ford / ferry / crossroads** | `FordCandidate`, `Confluence`; later road crossings | opportunity once traffic exists (M3); before that ordinary farming value | 2–6 hh | toll, inn; town candidate |
| **7.6 River port / river mouth** | `RiverMouth`, `NavigableRiver` + `harbour` | opportunity with trade (M3) | 3–10 hh | town candidate |
| **7.7 Lord's planned village or town** *(hook)* | chosen by a polity | a lord with land and need (revenue, border) | 20–60 hh recruited from pressured villages across the realm by a **locator** | The Ostsiedlung locator recruited settlers, organised transport and clearing, and supplied seed, draught animals and ploughs ([Lokator](https://en.wikipedia.org/wiki/Lokator)); holdings were laid out as equal hides (a Frankish Hufe ~24 ha; a Hagenhufe ~40 ha — [Waldhufendorf](https://en.wikipedia.org/wiki/Waldhufendorf), [Pomerania](https://en.wikipedia.org/wiki/Ostsiedlung_in_Pomerania)). Prenzlau's founders received 300 hides (~4,800 ha) between eight of them. Planted towns: about 700 bastides in south-west France in 150 years (1222–1372), grid plans around a market square, founded by contracts between lords ([Bastide](https://en.wikipedia.org/wiki/Bastide)). Bonus: tax-free years, planned layout, market charter. |
| **7.8 Religious house** *(hook)* | remote, good water, often "wilderness" | `religion.md` §4.3: faiths with celibate orders, yearly p = 0.02 × `Institution` × adherents/100,000 | 10–30 people + lay workers; granges | clears land itself (a research model: medieval monastic land clearing) |

---

## 8. Nomadic clans
Owner's clarification: the world is mostly settled villages; **now and then a nomadic clan appears** — herders,
steppe horse lords, desert camel tribes, forest hunter bands. They are rare compared with villages.

### 8.1 Where nomads live: pastoral ranges
Baked layer `pastoral` (0..1) = openness × forage × (1 − snow risk) × (1 − farming advantage):
openness = open-biome share within 6 km (Grassland, Steppe, Savanna, Tundra, Desert edge; low forest);
forage = smooth(rain, 150, 600 mm) × growing-season length; snow risk from winter snow depth; farming advantage
= S (where grain farming is good, villages out-compete herders over time).

On the current world (my analysis of the baked data):

| Range type | Area | Where | Who |
|---|---|---|---|
| **Dry belt** (savanna and dry open land, aridity 0.12–0.45, ~300–520 mm rain) | ~0.9 M km² | around the great southern desert (Great continent only) | horse riders and sheep/goat herders on the savanna; the contested edge with farmers (savanna still ripens winter grain, but drought-prone) |
| **Desert** | ~0.6 M km² | the Saharan core and its rim | camel tribes, oasis and caravan stops (`Oasis` flag) |
| **Cold open land** (tundra + grassland too cold for grain, mean < 2.5 °C) | ~1.0 M km² | the north of the Great continent (0.70 M) and of the Western continent (0.24 M) | horse and cattle herders (a Mongolia-like temperature regime, though wetter) — the **horse-lord** homeland; reindeer herders on the tundra (needs a `reindeer` species, `resources.md` open question 4; until then tundra clans are hunter bands) |
| **Boreal and deep forest** | 1.2 M km² boreal | far north | **hunter bands** (fur, game, fish) |

### 8.2 What a clan is
A clan is a **mobile settlement** in `settlements.md`'s record: `Tier = Camp`, `CampKind = NomadClan` (hunter
bands: `HunterBand`), `Mobility = Seasonal` (or `Roaming`).

| Field | Value |
|---|---|
| People | **100–2,000** (herders, horse lords, camel tribes; lognormal median ~500); hunter bands **30–150** |
| Households | ≈ 5 people each (`population.md` cohorts per clan, as for villages) |
| Herds | by species (`resources.md`): horses, cattle, sheep, goats, camels, reindeer. Full pastoral subsistence needs roughly 80 female goat-equivalents or 10 female camels per household ([ODI, after Dahl & Hjort](https://cdn.odi.org/media/documents/5333.pdf)); Mongolian herding households held ~64–76 animals per person ([FAO](https://www.fao.org/4/y4856e/y4856e08.htm)). Design default: `resources.md` §4.4's herds, ≈ 30 sheep-units per person in mixed herds (viable ≥ 10, rich ≥ 60), horses ~1–3 per adult man for horse lords; the herd lives in `resources.md`'s `Herds` slots. |
| Riders | men 15–49 with horses (`population.md` cohort bands 15–19 … 45–49; nomads mobilise more widely than villages' `MenOfFightingAge` 17–44) — military strength for raids; later armies |
| Leader | notable person (chief / war-leader; the title comes from the clan's language, `language.md` §4.1); succession can split the clan |
| Cohesion | 0..1 (Ibn Khaldun-style solidarity, *asabiyyah*): high in the steppe, decays after settling — a dynasty rarely outlasts **three generations of ~40 years** ([Asabiyyah](https://en.wikipedia.org/wiki/Asabiyyah)) |
| Range | 4–30 weather cells (16 km) with seasonal roles: winter camp(s), spring, summer pasture, autumn |
| Culture | own `CultureId` (or a farming culture's, if they came from settlers): Year-1 clans get one each from `culture.md` §2.7; emergent clans call `NewClanCulture(range)`; fission keeps the culture; pastoralised villages keep theirs (`culture.md` §3.8) |

**Range size from density.** Pastoral densities are low: Mongolia around 1206 held roughly 0.6–1 million people
([Seshat](https://seshat-db.com/core/polity/442)) on ~1.56 M km², ~0.4–0.65 per km². Hunter-gatherers are lower
still, ~0.03–0.1 per km² (my reading of [Hamilton et al. 2007](https://www.unm.edu/%7Erobwal/pnas.pdf)).
Design: herders 0.3–0.6/km² on good steppe, 0.05–0.2 on desert edge, hunters 0.03–0.1. So a 500-person herding
clan uses ~1,000–1,700 km² (a radius of ~20–25 km), a 500-person camel tribe 2,500–10,000 km², a 100-person
hunter band 1,000–3,000 km².

### 8.3 Seasonal migration (reading the weather)
Monthly decision per clan (cheap: a few dozen clans):
- For each cell in its range, value = `Pasture` (weather model, 0..1, ~2-week average) × (1 − `SnowCover(Snow)`)
  × water (stream/lake/oasis) × (1 − danger) × (0.5 if claimed farmland — they graze around, not on, fields).
- **Winter:** move to the winter camp (sheltered valley or forest edge, lowest snow; baked as part of
  `pastoral`). **Summer:** follow the best grass (higher, northern or wetter cells).
- Move only if the best cell beats the current one by > 20%, at **12–25 km/day** with herds. Mongolian herders
  travel ~90–180 km a year between seasonal camps, at ~12–25 km a day ([FAO](https://www.fao.org/4/y4856e/y4856e08.htm));
  camel nomads and long-range steppe clans: 300–600 km a year.
- **Herd losses:** deep snow or an ice crust (`Snow` SWE > ~40 mm with cold, a *dzud*) or months of drought
  (`Pasture` < 0.2, high `Stress`) kill 10–50% of the herds (`resources.md` owns herd growth and loss).
- **Range shifts:** if the range is poor for 2+ years, the clan extends its range toward free pasture
  (pushing into a neighbour's range or toward farmland → conflict).

### 8.4 How clans meet villages (hooks)
Contact when a clan is within one day's ride (~50 km) of a village's territory.
- **Trade** (default): animals, horses, wool, hides, dairy ↔ grain, iron tools, salt, cloth. Herders usually
  depend on some grain; exchange gets worse for them in droughts. Economy (M3) sets terms.
- **Raid:** monthly chance ∝ hunger (herd per person below need) × riders ÷ village defenders × (1 − trade or
  tribute relation) × the clan's culture's `RaidPropensity` (`culture.md` §4.1, 0.3–3.0); a raided village of a
  culture with high `Vengeance` may raid back. Outcome: grain and animals taken, deaths/captives, danger marked
  on the cells; repeated raids can make villages abandon (§6.4) and deter founders (Dyn term). Each raid is
  reported to `culture.md` `OnEvent` for both sides (`Raided`, `RaidWon`).
- **Tribute:** villages in reach that pay grain/goods regularly are not raided; a village accepts tribute × its
  culture's `TributeAcceptance`. A clan collecting tribute from ≥ 10 villages is a **horse-lord power**
  candidate (§8.5).
- **Land conflict:** farmers founding inside a clan's winter pastures raise the raid chance; clans whose ranges
  are being ploughed up lose pasture.

### 8.5 How clans begin and end
**Year 1:** ~12 clans (8–20) in pastoral ranges ≥ 150 km from any village core: ~5 in the cold north, ~5 in
the dry belt/desert edge, ~2 hunter bands in the boreal forest; one per ~100–200k km² of range.

**New clans appear** at about **6–12 per century world-wide** early on, falling as ranges fill:
- **Emergence (~60%):** a range region (precomputed clusters of ~100,000 km² of `pastoral` land) with no clan
  and free pasture spawns one with 0.5% chance per year (people of the empty lands organising into a clan big
  enough to matter). Size 100–800.
- **Fission (~25%):** clans > 2,000 people, or after a disputed succession, split in two.
- **Pastoralisation (~15%):** a farming settlement in the dry belt or cold margin whose grain failed in 3 of
  5 years and that owns many animals may take to the herds (0.5–2%/yr while conditions last).
- **Cap:** nomads stay within their ranges' carrying capacity; target **2–5% of the world's people**.

**Ending 1 — settling down** (becomes 1–N hamlets/villages at its winter camps, which are good sites with
water; keeps its culture, reported to `culture.md` as a `NomadsSettle` event; herds become village livestock;
flag `PastoralHeritage` → a livestock-heavy farming mix). Yearly chance, summed, then × the culture's
`SettleMult` (`culture.md` §4.1, 0.5–2.0):
- herds below 50% of need for 2+ years (pasture failure): 15%;
- more than half of its range claimed by farmers: 10%;
- it has conquered or absorbed farmers (it rules villages): 5% per decade of rule — the elite settles in a
  town (hook);
- long peace and trade beside rich villages: 0.5%.

**Ending 2 — horse-lord power** (hook for politics, M4): a clan or confederation with cohesion ≥ 0.6,
≥ 1,000 riders and tribute from ≥ 10 villages becomes a **polity** whose elite is nomadic and whose subjects are
farmers. After conquest, cohesion decays over ~3 generations (the Ibn Khaldun cycle), the rulers settle, and the
steppe can produce the next power.

**Ending 3 — dissolving:** below 50 people a clan merges into the nearest clan of its culture, or settles in a
village.

---

## 9. Expansion pace and calibration

### 9.1 Real rates
| Case | Rate | Source |
|---|---|---|
| England, Domesday 1086 → 1290 | 1.71 M → 4.75 M: **~0.5%/yr**, then near-stagnation to 1348 (4.81 M) | [Broadberry et al.](https://warwick.ac.uk/fac/soc/economics/seminars/seminars/conferences/venice3/programme/english_medieval_population.pdf) |
| Kingdom of Germany, 11th → 13th c. | ~4 → 12 M (~0.5%/yr); Silesia's cultivated area ~16% → 30% over five centuries | [Ostsiedlung](https://en.wikipedia.org/wiki/Ostsiedlung) |
| Pomeranian Ostsiedlung | 34 towns founded 1234–1299 | [Pomerania](https://en.wikipedia.org/wiki/Ostsiedlung_in_Pomerania) |
| French Canada (land abundant) | ~8,600 founding couples' descendants → ~70,000 by 1760: **~2%/yr** natural growth (my rough derivation) | [Canadian historical demography](https://opentextbc.ca/postconfederation/chapter/1-2-historical-demography-of-canada-1608-1921) |
| Iceland 874–930 | all usable land claimed in ~60 years by 4,300–24,000 migrants | [Settlement of Iceland](https://en.wikipedia.org/wiki/Settlement_of_Iceland) |
| Neolithic farming across Europe | **0.6–1.3 km/yr** average front speed | [Pinhasi et al. 2005](https://doaj.org/article/f8a131c290cf4139a63eb7ec37809a3e) |
| LBK, central Europe | ~1,500 km in ~360 years (~4 km/yr) | [LBK](https://en.wikipedia.org/wiki/Linear_Pottery_culture) |
| Bantu expansion | habitat changes (savanna → rainforest) delayed occupation by ~300 years on average | [Grollemund et al. 2015](https://centaur.reading.ac.uk/49362/) |
| Austronesian Pacific | expansion in pulses and pauses | [Gray et al. 2009](https://openresearch-repository.anu.edu.au/handle/1885/79771?mode=full) |

**Lessons for the rules:** growth is ~0.5%/yr when land is mostly taken and ~1–2%/yr when it is abundant;
frontiers move ~1 km/yr in good open land, stall for centuries at habitat barriers (dense forest, mountains,
desert), and jump in pulses (leaps, sea crossings). Infill (more villages between the old ones) and frontier
advance happen together.

### 9.2 Test run on this world
To check that the rules give a realistic pace, I ran a simplified version (Python, 2 km grid, the real S map of
this world): the Year-1 placement of §3 (core rules 1, 2 and 4), yearly growth of 1.7%/yr at low land pressure falling to 0 at full
capacity, 8% crisis years (−3%), the land-pressure and fission triggers of §4, the move mix and Room term of
§5.3/§2.3, clearing rates of §6.2, and failure risks of §6.4. It does not model towns, nomads or wars.

| Year | Settlements | People | Mean size | Good land (S ≥ 0.5) within ~10 km of a settlement |
|---|---|---|---|---|
| 1 | 3,100 | 251k | 80 | 11% |
| 50 | 4,700 | 375k | 79 | 13% |
| 100 | 7,300 | 553k | 75 | 16% |
| 150 | 11,300 | 823k | 73 | 18% |
| 200 | 16,600 | 1.24 M | 75 | 21% |
| 300 | 35,000 | 2.75 M | 79 | 29% |

~36,000 foundings in 300 years (~2,100 leaps), ~11% failed. Average growth ~0.8%/yr (ln of the totals) — between
England's 0.5% and French Canada's 2%, fitting a world with abundant land and medieval mortality.

**Note (review):** the test used a stand-in growth curve (1.7%/yr at low pressure, 8% crisis years at −3%). The
canonical curve is `population.md`'s (≈ 1.0%/yr on open land with normal crises, ≈ 0 when full, its §4.3 and
§11), which gives ~0.95%/yr in a cradle with room — the same order, so treat the people column as ±30%. With
`settlements.md` §4.3's capacity (land within ~2 km of the centre), Year-1 villages reach the 0.7 trigger only
after ~70–120 years, so early settlement counts (Years 50–100) will likely come out 20–30% below this table,
with growth happening in place instead; re-run the calibration once both are coded.

**Expected game timeline** (adds towns from `settlements.md` and nomads from §8; ranges, not promises):

| Year | Villages + hamlets | Towns | People | Nomadic clans | Good land reached |
|---|---|---|---|---|---|
| 1 | 3,000 | 0 | 250k | ~12 (8k) | ~11% |
| 50 | ~4,500 | ~10–20 (first market towns in the cores' hearts) | ~380k | ~15–20 | ~13% |
| 100 | ~7,000 | ~30–60 | ~550k | ~20–30 (25–40k) | ~16% |
| 200 | ~16,000 | ~60–120 | ~1.2 M | ~30–45 | ~21% |
| 300 | ~33,000 | ~150–300 | ~2.7 M | ~40–60 (80–150k) | ~29% |
| 600 (extrapolated) | ~100k | ~700–1,000 | ~10 M | | ~60% |

(Town counts revised in review to match `settlements.md` §2.1's urban share — < 3% of people at Year 50, ~5–8% by
Year 300 — at early town sizes of ~600–1,300; the original 400–800 towns at Year 300 would have put 20–40% of
people in towns.)

**Tuning knobs** (in order of effect): Year-1 population; `population.md` growth at low density; Room exponent
(higher → faster frontier, sparser infill); leap and next-valley shares; clearing rates (forest stalls
frontiers, as the Bantu rainforest did). A faster-filling world: 500k start and Room^4 roughly halves the time.

---

## 10. Algorithm, data structures and cost

### 10.1 Cadence
| What | When | Cost |
|---|---|---|
| Founding check per settlement | yearly, harvest day + 30 (spread over the year by each cell's harvest date) | O(1): compare pressure, hunger, roll fission |
| Destination search | only for triggered settlements (~3–5%/yr) | 16–24 candidate samples, each O(1) raster lookups + a 7 × 7 claim window |
| Party travel, establishment, failure checks | daily food (with the settlement's normal tick), yearly checks | settlement's normal cost |
| Claim updates | when a settlement's territory target changes (yearly) | ring growth/shrink of a few cells |
| Frontier table (16 km "free good ha") | updated incrementally by claim changes | 64 cells per 16 km cell |
| Nomad clans | monthly move decision, daily herd/food | dozens of clans × ~30 cells |

At 200,000 settlements: ~200k O(1) checks spread across the year (~550/day) and ≤ 10k searches/year
(~250k lookups) — negligible next to the daily production tick. **No search ever scans the world.**

### 10.2 Spatial structures
- **Site raster** (§1): tile-sparse arrays, O(1) lookup by (x, z).
- **Claim map:** `int[]` settlement id + 1 per land 2 km cell (0 = free; settlement ids start at 0), tile-sparse
  (~15 MB) + `byte[]` cleared share (~4 MB). This is the design's only land ledger (`settlements.md` §3.2 claims
  whole 2 km cells on it).
- **Settlement grid index:** `settlements.md` §9.3's index on the 16 km weather grid ("within 15 km" scans 3 × 3
  cells); no separate index here.
- **Frontier table:** per 16 km cell (512 × 256): free good hectares (S ≥ 0.5 and unclaimed). Frontier leaps
  sample target 16 km cells weighted by free good ha × exp(−d/100) within 300 km (on the same `region`, or
  coastal for sea leaps), then pick a 2 km cell inside.
- **River and coast walks:** per river polyline, cumulative km for sampling up/down stream; coast cells listed
  per `region` in coastline order.

### 10.3 Determinism
All randomness from counter-based streams: `Rng.For(worldSeed, Stream.Founding, settlementId, year)` (e.g. a
SplitMix64/PCG hash of the tuple) so results do not depend on update order or threads. Year-1 placement uses
`Stream.Start`; nomads `Stream.Nomad` with clan id and month.

### 10.4 C# sketches (engine-free, `Assets/Scripts/Core/Settlements`)
```csharp
// Economic kind of a settlement. Mobile groups are identified by settlements.md's CampKind/Mobility
// (Nomad ↔ CampKind.NomadClan, Hunters ↔ CampKind.HunterBand); the two values here are kept only for history records.
public enum SettlementKind : byte { Farming, Fishing, Herding, Mining, Salt, Ford, Port, Planned, Religious, Nomad, Hunters }
public enum FoundingCause : byte { Year1, LandPressure, Hunger, Fission, Opportunity, FrontierLeap, NomadSettling,
                                   Pastoralisation, Emergence, LordPlanned, Religious, Refugee }
public enum MoveType : byte { Local, NextValley, FrontierLeap, Sea }
public enum FoundingOutcome : byte { Pending, Success, Abandoned }

public sealed class SiteRaster            // baked, read-only
{
    public const int W = 4096, H = 2048; public const float CellKm = 2f;
    public byte Score(int i, int j); public byte FreshKm(int i, int j); public SiteFeatures Features(int i, int j);
    public ushort Region(int i, int j); public ushort Basin(int i, int j); public byte Pastoral(int i, int j);
    // ... wood6, open6, slope, relief, flood, harbour, streamQ: same pattern, tile-sparse storage
}

public sealed class LandClaims            // runtime
{
    public int Owner(int i, int j); public void Claim(int settlement, int i, int j); public void Release(int i, int j);
    public float Cleared(int i, int j);   // 0..1 share of the cell cleared of forest
    public float FreeGoodHa16(int ci, int cj);   // frontier table
    public float Room(int i, int j, int radiusCells = 2);
}

// Culture: superseded by culture.md §6's Culture record (review). The fields this sketch had map to it:
// Id, ParentId, OriginYear → BirthYear, OriginX/Z → HearthX/Z, People, NameSeed, Nomadic → Lifestyle.

public struct FoundingEvent              // permanent history record (~40 bytes; ~1 M over a long game)
{
    public int Year; public short Day; public int MotherId, DaughterId, CultureId, FounderNotableId;
    public FoundingCause Cause; public MoveType Move; public SettlementKind Kind;
    public byte Households; public float DistanceKm, TravelDays;
    public FoundingOutcome Outcome; public int OutcomeYear;
}

public sealed class NomadClan            // sparse side table of a Settlement with Tier = Camp, CampKind = NomadClan/HunterBand, Mobility != Fixed
{                                        // position, people and herd live in the settlement record, population.md and resources.md Herds
    public int SettlementId, LeaderNotableId, CultureId;
    public float Cohesion;               // 0..1
    public int[] RangeCells;             // 16 km weather cells
    public byte[] RangeSeason;           // bit per season: winter/spring/summer/autumn
    public int CurrentCell, TargetCell;  // X, Z are the settlement record's
    // herd: resources.md Herds slots of SettlementId (no copy here)
    public int Riders; public NomadState State;   // Roaming, Wintering, Moving, Raiding, Settling
    public int[] TributaryIds;           // villages paying tribute (hook)
}
```
Settlement additions needed from `settlements.md`: `Kind`, `ParentId`, `CultureId`, `FoundedYear`,
`FoundingCause`, `KinLink`, `Mobile`, `PastoralHeritage`, `Established` (bool), `TerritoryCells`. (Review:
`ParentId`, `Culture`, `FoundedYear` are in `SettlementCore`; `Kind`, `FoundingCause`, `KinLink`,
`PastoralHeritage`, `Established` are its `FoundingInfo` side array; `Mobile` = `Mobility != Fixed`; territory
cells are read from the claim map.)

---

## 11. Interfaces

**This document provides:**
- `SiteRaster` (static S, features, pastoral, region/basin) and `LandClaims` (owner, cleared, room, frontier
  table) to `settlements.md` (territory) and later economy/politics.
- `Founding.Evaluate(settlement)` yearly; `Founding.Create(...)` producing a `Camp` settlement + `FoundingEvent`.
- Year-1 placement: list of villages with position, households, culture, kit; ~12 nomad clans.
- Nomad clan movement, herd-loss triggers, raid/trade/tribute contact events (hooks), clan endings.
- Hooks for lords (planned foundings with a locator), religious houses, refugees, sea colonisation.
- To `culture.md` (review): calls `CultureSeeder.SeedYear1(villages, clans)` after Year-1 placement,
  `OnSettlementFounded(daughter, mother)` for every new record, `NewClanCulture(range)` for emergent clans, and
  reports events to `OnEvent`: raids (both sides), frontier leaps and first villages of a region (`Pioneering`),
  nomads settling, pastoralisation. To `language.md`: `Names.NameSettlement(id, ctx)` for each new record in the
  founding merge (site features, `SettlementKind`, `FoundingCause`, mother, founder notable).

**Needs from `culture.md`** (§4.1 effects of the mother's or clan's culture, review): `FoundingEagerness`,
`PressureTolerance` (§4), `FissionMult` (§4), `LeapShareMult` (§5.3), `KinBias` (§2.3), `KinAidShare` (§6.5),
`RaidPropensity`, `Vengeance`, `TributeAcceptance` (§8.4), `SettleMult` (§8.5). **From `religion.md`:** religious
house foundings (§7.8).

**Needs from `population.md`:**
- Cohort transfer for a party (pick landless households: young couples + children; few elderly), and for
  failed foundings returning.
- Household formation at marriage → **landless household count** per settlement (`HouseholdsWantingLand`) and
  `LandRatio` (= `Pland`).
- Growth that responds to land/food — canonical in `population.md`: ≈ 1.0%/yr on open land with normal crises
  (1.15% without), ≈ +0.65% at L ≈ 0.9, ≈ 0 when full, −0.5% crowded; crisis years.
- Frontier hardship: `AddMortality(s, 1.3, 36)` (×1.3 mortality, years 0–3) and the food → fertility link.
- Food needs per person (242 kg grain-equivalent a year) for the party's food.
- **Nomads:** cohorts per clan like a village; food from **milk and meat** plus traded grain (plant share per
  `resources.md` §5.1); mobile location; men 15–49 count as riders.

**Needs from `resources.md`:**
- Founding kit per household (food, seed rate, livestock, tools) and the Year-1 "established village" kit.
- Clearing labour per ha by land type (or confirm §6.2); wild food from unclaimed forest/lakes.
- **Nomads:** livestock species incl. **horses, camels, reindeer**; grazing need per animal; milk/meat yield;
  herd growth; losses to deep snow and drought; trade goods (wool, hides, horses).
- Deposits for mining camps (incl. rare fantasy materials), salt sources, fish.

**Needs from `settlements.md`:**
- Capacity: `HouseholdCapacity` (§4.3 there: usable land within the territory radius, owned or free, ÷ the
  middling ~12 ha per household of `resources.md`, + non-farm slots) → `Pland` via `population.md`'s L.
- Territory radius/area by size (for claims) and the minimum village spacing (~3 km mature).
- Tiers: `Camp` (incl. **mobile** camps for clans and seasonal shielings), `Hamlet`, `Village` thresholds; the
  "established" condition; abandonment of established settlements later.
- How a settlement uses its own unclaimed territory (assarting) before founding daughters.
- Towns: market function, so the timeline's town counts can be checked.

---

## 12. Assumptions and open questions

**Assumptions** (design values, tune in play): clearing rates other than forest; the move-type shares
(70/25/5); failure hazards; fission formula; the explicit numbers in §8 for clan spawn rates and endings; the
2–5% nomad share; the Year-1 total of 3,000 villages; the 80/20 core/pocket split; Room exponent 3; that
grassland in this world is humid prairie (S is high there).

**Open questions for the owner:**
1. **Empty continent?** Should one large landmass (e.g. the Eastern continent, 0.8 M km²) start completely
   empty as a true frontier, reached later by sea or overland? Default: every large landmass has villages.
2. **Speed:** the realistic pace gives ~2.7 M people and ~29% of good land reached by Year 300, and a full world
   only after ~800–1,000 years. Is that the intended feel, or should the world fill ~2× faster (500k start,
   stronger frontier pull)?
3. **Sea colonisation** from Year 1, or only after boats/ports exist (and how early)?
4. **Nomad share and danger:** 2–5% of people, rare clans — but how aggressive should raiding be by default?
5. **Hunter bands:** should forest hunters be simulated clans at all, or only a background "wild people"
   presence that can be absorbed by villages?
6. **Desert oases:** the world has no Nile-like river through the desert. Bake small oases (springs) so camel
   tribes and caravan stops have anchors? (Default: yes, a few dozen.)

**Engineering notes:** bake `stream_q` with small streams (the current export misses brooks); run the crop
model in the weather calibration to bake `crop_risk`; keep the site raster tile-sparse (~60 MB).

---

## Sources
- Broadberry, Campbell, van Leeuwen, *English medieval population* (Warwick) — England 1.71 M (1086), 4.75 M (1290), 4.81 M (1348): https://warwick.ac.uk/fac/soc/economics/seminars/seminars/conferences/venice3/programme/english_medieval_population.pdf
- Domesday Book (Wikipedia) — 13,418 places, 268,984 households: https://en.wikipedia.org/wiki/Domesday_Book
- Ostsiedlung (Wikipedia; read in part) — Germany 4→12 M, Silesia cultivated share, locators, early tax relief: https://en.wikipedia.org/wiki/Ostsiedlung
- Ostsiedlung in Pomerania (Wikipedia) — hide sizes, village sizes, Prenzlau grant, town foundations: https://en.wikipedia.org/wiki/Ostsiedlung_in_Pomerania
- Lokator (Wikipedia): https://en.wikipedia.org/wiki/Lokator
- Waldhufendorf (Wikipedia) — Frankish Hufe ~24 ha, layout along streams: https://en.wikipedia.org/wiki/Waldhufendorf
- Assarting (Wikipedia): https://en.wikipedia.org/wiki/Assarting
- Primack, M. L. (1962), "Land clearing under nineteenth-century techniques", *J. Econ. Hist.* 22(4) — ~5 acres/yr per farm family: https://econpapers.repec.org/RePEc:cup:jechis:v:22:y:1962:i:04:p:484-497_06
- Settlement of Iceland (Wikipedia): https://en.wikipedia.org/wiki/Settlement_of_Iceland
- Pinhasi, Fort, Ammerman (2005), "Tracing the origin and spread of agriculture in Europe", *PLoS Biology* — 0.6–1.3 km/yr: https://doaj.org/article/f8a131c290cf4139a63eb7ec37809a3e
- Linear Pottery culture (Wikipedia) — speed, village size, Wetterau, siting: https://en.wikipedia.org/wiki/Linear_Pottery_culture
- Grollemund et al. (2015), "Bantu expansion shows that habitat alters the route and pace of human dispersals", *PNAS*: https://centaur.reading.ac.uk/49362/
- Gray, Drummond, Greenhill (2009), "Language phylogenies reveal expansion pulses and pauses in Pacific settlement", *Science*: https://openresearch-repository.anu.edu.au/handle/1885/79771?mode=full
- Hutterites, Encyclopedia of the Great Plains — colonies split at ~130–150: https://plainshumanities.unl.edu/encyclopedia/doc/egp.rel.026.html
- Central place theory (Wikipedia) — K = 3 marketing principle: https://en.wikipedia.org/wiki/Central_place_theory
- Gazetteer of Markets and Fairs in England and Wales to 1516 (CMH) — 6⅔-mile "neighbouring market" rule: https://archives.history.ac.uk/gazetteer/fullintro.html
- Deserted medieval village (Wikipedia): https://en.wikipedia.org/wiki/Deserted_medieval_village
- Historic England, *Medieval Settlements* (introduction to heritage assets) — nucleated/dispersed, shielings: https://historicengland.org.uk/images-books/publications/iha-medieval-settlements/heag210-medieval-settlements
- Bastide (Wikipedia) — ~700 planted towns 1222–1372: https://en.wikipedia.org/wiki/Bastide
- Canadian historical demography 1608–1921 (open textbook) — founders, 1760 population: https://opentextbc.ca/postconfederation/chapter/1-2-historical-demography-of-canada-1608-1921
- FAO, Mongolian pastoral mobility case studies — annual and daily move distances, herd per person: https://www.fao.org/4/y4856e/y4856e08.htm
- Seshat, Mongols (polity 442) — Mongolia ~0.6–1 M people c. 1206: https://seshat-db.com/core/polity/442
- ODI pastoral development paper (citing Dahl & Hjort 1976) — herd needed for subsistence: https://cdn.odi.org/media/documents/5333.pdf
- Asabiyyah (Wikipedia) — Ibn Khaldun's three generations of ~40 years: https://en.wikipedia.org/wiki/Asabiyyah
- Hamilton, Milne, Walker, Brown (2007), "Nonlinear scaling of space use in human hunter–gatherers", *PNAS* (densities derived): https://www.unm.edu/%7Erobwal/pnas.pdf
- World analysis for §2.2, §3.2, §8.1 and the test run in §9.2: computed for this document from `Assets/StreamingAssets/World` (biome, heights, climate, rivers); scripts not kept in the repo.
